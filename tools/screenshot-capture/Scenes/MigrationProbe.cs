using System.Text;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// .NET 5 以降へ移行したときに、<c>#if !NETCOREAPP</c> の移行ガードと
/// ポリフィルの置き場所がビルドの結果をどう変えるかを実測する部品。
///
/// 移行先の <c>net10.0</c> で、同じポリフィルを構成を変えてビルドする。
/// <list type="bullet">
/// <item><c>NETCOREAPP</c> は SDK の暗黙定義であり、<c>DisableImplicitFrameworkDefines</c> で
/// 切るとガードが働かず、ポリフィルが本家と衝突すること。</item>
/// <item>ポリフィルだけを置いた独自名前空間は移行後に無くなり、その <c>using</c> が
/// コンパイルエラーになること。診断は親の名前空間が残るかどうかで変わる。</item>
/// </list>
/// </summary>
internal static class MigrationProbe
{
    private const string TargetFramework = "net10.0";

    /// <summary>移行先でのビルドの結果を、構成ごとに 1 行にして返す。</summary>
    public static async Task<List<IReadOnlyList<Loc>>> MeasureAsync()
    {
        string root = Path.Combine(Path.GetTempPath(), "migration-probe-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            return
            [
                await MeasureAsync(root, "system-linq",
                    Loc.Of("namespace System.Linq, implicit definitions on", "namespace System.Linq、暗黙定義あり"),
                    SystemLinqSource, disableImplicitDefines: false),

                await MeasureAsync(root, "system-linq-disabled",
                    Loc.Of("namespace System.Linq + <DisableImplicitFrameworkDefines>true", "namespace System.Linq + <DisableImplicitFrameworkDefines>true"),
                    SystemLinqSource, disableImplicitDefines: true),

                await MeasureAsync(root, "custom-single",
                    Loc.Of("namespace MyPolyfills, using left in place", "namespace MyPolyfills、using を残す"),
                    CustomNamespaceSource(declareParent: false, keepUsing: true), disableImplicitDefines: false),

                // 親の名前空間が別の宣言で残ると、診断が CS0246 ではなく CS0234 になる。
                await MeasureAsync(root, "custom-nested",
                    Loc.Of("namespace Company.Polyfills (Company remains), using left in place", "namespace Company.Polyfills（Company は残る）、using を残す"),
                    CustomNamespaceSource(declareParent: true, keepUsing: true), disableImplicitDefines: false),

                await MeasureAsync(root, "custom-removed",
                    Loc.Of("namespace MyPolyfills, using removed", "namespace MyPolyfills、using を消す"),
                    CustomNamespaceSource(declareParent: false, keepUsing: false), disableImplicitDefines: false),
            ];
        }
        finally
        {
            ProjectFormatProbe.TryDelete(root);
        }
    }

    private static async Task<IReadOnlyList<Loc>> MeasureAsync(
        string root, string variant, Loc label, string source, bool disableImplicitDefines)
    {
        string workspace = Path.Combine(root, variant);
        Directory.CreateDirectory(workspace);

        string disableElement = disableImplicitDefines
            ? $"{Environment.NewLine}    <DisableImplicitFrameworkDefines>true</DisableImplicitFrameworkDefines>"
            : string.Empty;

        var utf8 = new UTF8Encoding(true);
        File.WriteAllText(Path.Combine(workspace, "Program.cs"), source, utf8);
        File.WriteAllText(
            Path.Combine(workspace, "probe.csproj"),
            $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>{{TargetFramework}}</TargetFramework>
                <ImplicitUsings>disable</ImplicitUsings>
                <Nullable>disable</Nullable>
                <AssemblyName>probe</AssemblyName>
                <RootNamespace>probe</RootNamespace>{{disableElement}}
              </PropertyGroup>
            </Project>
            """,
            utf8);

        (int exitCode, string output) = await ProjectFormatProbe.RunAsync("dotnet", "build -c Release -v m --nologo", workspace);
        return [label, Symbol(output), BuildResult(exitCode, output)];
    }

    /// <summary>
    /// <c>NETCOREAPP</c> が定義されたかを、ソースに置いた <c>#warning</c> がどちらの分岐から出たかで判定する。
    /// ビルドの成否からは推し量らない。
    /// </summary>
    private static Loc Symbol(string output)
    {
        bool defined = output.Contains("PROBE_SYMBOL_DEFINED", StringComparison.Ordinal);
        bool notDefined = output.Contains("PROBE_SYMBOL_NOT_DEFINED", StringComparison.Ordinal);

        if (defined == notDefined)
        {
            throw new InvalidOperationException($"NETCOREAPP の定義状況を判定できない。{Environment.NewLine}{output}");
        }

        return defined ? Loc.Of("NETCOREAPP defined", "NETCOREAPP が定義される") : Loc.Of("NETCOREAPP not defined", "NETCOREAPP が定義されない");
    }

    /// <summary>ビルドの結果。想定した診断（CS0121・CS0246・CS0234）のどれも出ない失敗は例外にする。</summary>
    private static Loc BuildResult(int exitCode, string output)
    {
        if (exitCode == 0)
        {
            return Loc.Of("build succeeded", "ビルド成功");
        }

        foreach ((string code, Loc result) in new[]
        {
            ("CS0121", Loc.Of("CS0121 (ambiguous call)", "CS0121（呼び出しがあいまい）")),
            ("CS0246", Loc.Of("CS0246 (namespace not found)", "CS0246（名前空間が見つからない）")),
            ("CS0234", Loc.Of("CS0234 (not in the parent namespace)", "CS0234（親の名前空間に存在しない）")),
        })
        {
            if (output.Contains(code, StringComparison.Ordinal))
            {
                return result;
            }
        }

        throw new InvalidOperationException($"想定しないビルド失敗。{Environment.NewLine}{output}");
    }

    /// <summary><c>NETCOREAPP</c> の判定用の <c>#warning</c>。どのソースにも置く。</summary>
    private const string SymbolMarker =
        """
        #if NETCOREAPP
        #warning PROBE_SYMBOL_DEFINED
        #else
        #warning PROBE_SYMBOL_NOT_DEFINED
        #endif
        """;

    /// <summary>記事と同じく、ポリフィルを <c>System.Linq</c> に置いて <c>#if !NETCOREAPP</c> で包む。</summary>
    private static readonly string SystemLinqSource =
        $$"""
        using System;
        using System.Collections.Generic;
        using System.Linq;

        {{SymbolMarker}}

        #if !NETCOREAPP
        namespace System.Linq
        {
            public static class LinqExtensions
            {
                public static IEnumerable<TSource> TakeLast<TSource>(this IEnumerable<TSource> source, int count)
                {
                    return source;
                }
            }
        }
        #endif

        internal static class Program
        {
            private static void Main()
            {
                Console.WriteLine(string.Join(",", new[] { 1, 2, 3 }.TakeLast(2)));
            }
        }
        """;

    /// <summary>
    /// ポリフィルだけを独自名前空間に置き、<c>#if !NETCOREAPP</c> で包む。
    /// <paramref name="declareParent"/> が真なら、入れ子の名前空間にして親を別の型で残す。
    /// </summary>
    private static string CustomNamespaceSource(bool declareParent, bool keepUsing)
    {
        string ns = declareParent ? "Company.Polyfills" : "MyPolyfills";
        string parent = declareParent
            ? """
              namespace Company
              {
                  internal static class Other
                  {
                  }
              }
              """
            : string.Empty;
        string usingLine = keepUsing ? $"using {ns};" : string.Empty;

        return
            $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            {{usingLine}}

            {{SymbolMarker}}

            {{parent}}

            #if !NETCOREAPP
            namespace {{ns}}
            {
                public static class LinqExtensions
                {
                    public static IEnumerable<TSource> TakeLast<TSource>(this IEnumerable<TSource> source, int count)
                    {
                        return source;
                    }
                }
            }
            #endif

            internal static class Program
            {
                private static void Main()
                {
                    Console.WriteLine(string.Join(",", new[] { 1, 2, 3 }.TakeLast(2)));
                }
            }
            """;
    }
}
