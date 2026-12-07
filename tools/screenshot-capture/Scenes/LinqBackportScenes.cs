using System.Windows;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// LINQ バックポート記事群の図。
/// いずれも .NET 10 上で実際にメソッドを評価し、その結果をそのまま描画する。
/// シリーズで図が重複しないよう、各記事が扱うメソッドだけを対象にする。
/// </summary>
internal static class LinqSample
{
    public static readonly int[] Numbers = [1, 2, 3, 4, 5];

    public static readonly string[] Words = ["pear", "apple", "fig", "apple", "pear", "apple"];

    /// <summary>並びの各要素を 1 セルとして描画するための文字列化。</summary>
    public static IReadOnlyList<string> Cells<T>(IEnumerable<T> source) =>
        source.Select(value => value?.ToString() ?? "null").ToList();
}

/// <summary>.NET 5 相当（Append / Prepend / TakeLast / SkipLast）。</summary>
internal sealed class LinqBackportNet5Scene : IScene
{
    public IReadOnlyList<string> Verifies =>
    [
        "4 メソッドが BCL 側に存在するターゲットフレームワークを、実際にコンパイルして調べる",
        "Append / Prepend が .NET Framework 4.7.1 以降で使えること（ポリフィルは衝突を起こす）",
        "記事本文のポリフィル実装をそのまま net48 と net10.0 でビルドし、出力が一致するかを確かめる",
        "TakeLast / SkipLast に 0・要素数超過・負数を渡したときの挙動",
        "空の並びに対する TakeLast",
        "SkipLast(0) が元の配列そのものを返すか（本家は別のイテレーターを返す）",
        "NET471_OR_GREATER が SDK 形式の暗黙定義に依存しており、それを切った場合と従来形式では同じソースが CS0121 になること、および DefineConstants で明示すれば通ること",
        "列挙の途中でソースの配列を書き換えたときの TakeLast の結果が、本家とポリフィルで異なること",
        "net10.0 で、NETCOREAPP が SDK の暗黙定義であり、DisableImplicitFrameworkDefines で切ると System.Linq に置いたポリフィルが本家と衝突すること",
        "net10.0 で、ポリフィルだけを置いた独自名前空間の using を残すと、単一階層では CS0246、親の名前空間が残る入れ子では CS0234 になり、using を消せば通ること",
    ];

    private static readonly string[] Frameworks = ["net46", "net47", "net471", "net48", "net10.0"];

    private static readonly LinqBackportParity.Probe[] BclProbes =
    [
        new("Append", "source.Append(1)"),
        new("Prepend", "source.Prepend(0)"),
        new("TakeLast", "source.TakeLast(2)"),
        new("SkipLast", "source.SkipLast(2)"),
    ];

    public string Slug => "linq-backport-netframework-to-net5";

    private const string Sample = """
            private static readonly int[] Numbers = { 1, 2, 3, 4, 5 };

            // 1 件目を読んだ後に配列の末尾を書き換え、残りを読む。
            // 本家は要素を取得するときに配列から読み、ポリフィルは先に読み終えた値を返す。
            private static List<int> TakeLastWithMutation()
            {
                var array = new[] { 1, 2, 3 };
                var result = new List<int>();
                using (var e = array.TakeLast(2).GetEnumerator())
                {
                    e.MoveNext();
                    result.Add(e.Current);
                    array[2] = 9;
                    while (e.MoveNext())
                    {
                        result.Add(e.Current);
                    }
                }

                return result;
            }
        """;

    private static readonly LinqBackportParity.Probe[] Probes =
    [
        new("Numbers.Append(6)", "Numbers.Append(6)"),
        new("Numbers.Prepend(0)", "Numbers.Prepend(0)"),
        new("Numbers.TakeLast(2)", "Numbers.TakeLast(2)"),
        new("Numbers.TakeLast(0)", "Numbers.TakeLast(0)"),
        new("Numbers.TakeLast(10)", "Numbers.TakeLast(10)"),
        new("Numbers.TakeLast(-1)", "Numbers.TakeLast(-1)"),
        new("Numbers.SkipLast(2)", "Numbers.SkipLast(2)"),
        new("Numbers.SkipLast(0)", "Numbers.SkipLast(0)"),
        new("Numbers.SkipLast(10)", "Numbers.SkipLast(10)"),
        new("Numbers.SkipLast(-1)", "Numbers.SkipLast(-1)"),
        new("empty.TakeLast(2)", "new int[0].TakeLast(2)"),
        // 本家は 0 でも別のイテレーターを返す（入力は空でない Numbers。空の配列はこのプローブの対象外）。
        // 元の配列そのものを返すと、キャストして書き換えられてしまう。
        new(Loc.Of("SkipLast(0) is source", "SkipLast(0) が元のシーケンスそのものか"), "ReferenceEquals(Numbers.SkipLast(0), Numbers)"),
        new(Loc.Of("{ 1, 2, 3 }.TakeLast(2), last element set to 9 after the first item", "{ 1, 2, 3 }.TakeLast(2)、1 件目の後に末尾を 9 に変更"), "TakeLastWithMutation()"),
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        int[] source = LinqSample.Numbers;

        Window window = DemoLayout.BuildSequenceWindow("Append / Prepend / TakeLast / SkipLast",
        [
            new DemoLayout.Sequence("source", LinqSample.Cells(source)),
            new DemoLayout.Sequence("source.Append(6)", LinqSample.Cells(source.Append(6))),
            new DemoLayout.Sequence("source.Prepend(0)", LinqSample.Cells(source.Prepend(0))),
            new DemoLayout.Sequence("source.TakeLast(2)", LinqSample.Cells(source.TakeLast(2))),
            new DemoLayout.Sequence("source.SkipLast(2)", LinqSample.Cells(source.SkipLast(2))),
        ]);

        await context.ShootAsync(window, "linq-append-prepend-takelast-skiplast.png");

        await context.SaveTableAsync(
            "available in the BCL without a polyfill? (compiled per target framework)",
            [Loc.Of("method", "メソッド"), .. Frameworks.Select(f => (Loc)f)],
            await LinqBackportParity.MeasureAvailabilityAsync(Slug, Frameworks, BclProbes),
            "linq-net5-bcl-availability.svg");

        await context.SaveTableAsync(
            "polyfill on net48 vs built-in on net10.0 — same source, same driver",
            [Loc.Of("expression", "式"), Loc.Of("net10.0 (built-in)", "net10.0（組み込み）"), Loc.Of("net48 (polyfill)", "net48（ポリフィル）"), ""],
            await LinqBackportParity.MeasureAsync(Slug, Probes, Sample),
            "linq-net5-polyfill-parity.svg");

        await context.SaveTableAsync(
            "is NET471_OR_GREATER defined? (same source, four project configurations)",
            [Loc.Of("project format", "プロジェクトの形式"), Loc.Of("symbol", "シンボル"), Loc.Of("polyfill", "ポリフィル"), Loc.Of("build result", "ビルドの結果")],
            await ProjectFormatProbe.SymbolAvailabilityAsync(),
            "linq-net5-project-format.svg");

        await context.SaveTableAsync(
            "after migrating to net10.0: the guard symbol and where the polyfill lives",
            [Loc.Of("configuration", "構成"), Loc.Of("symbol", "シンボル"), Loc.Of("build result", "ビルドの結果")],
            await MigrationProbe.MeasureAsync(),
            "linq-net5-migration.svg");
    }
}

/// <summary>.NET 6 相当（Chunk / MaxBy / MinBy / DistinctBy）。</summary>
internal sealed class LinqBackportNet6Scene : IScene
{
    public IReadOnlyList<string> Verifies =>
    [
        "記事本文のポリフィル実装をそのまま net48 と net10.0 でビルドし、出力が一致するかを確かめる",
        "Chunk の端数・ちょうど・source より大きい size（int.MaxValue を含む）・不正な size での挙動",
        "MaxBy / MinBy が空の並びに対して返すもの（値型と参照型で異なる）",
        "DistinctBy が残す要素と、その順序",
    ];

    public string Slug => "linq-backport-netframework-to-net6";

    /// <summary>ドライバー側で使う標本。記事の実装例と同じ形の型を用意する。</summary>
    private const string Sample = """
            private sealed class Item
            {
                public string Name;
                public int Price;
                public string Category;

                public override string ToString()
                {
                    return Name;
                }
            }

            private static readonly int[] Numbers = { 1, 2, 3, 4, 5 };

            private static readonly string[] Words = { "pear", "apple", "fig", "apple", "pear" };

            private static readonly Item[] Items =
            {
                new Item { Name = "pen", Price = 120, Category = "stationery" },
                new Item { Name = "mug", Price = 980, Category = "kitchen" },
                new Item { Name = "pad", Price = 340, Category = "stationery" },
                new Item { Name = "cup", Price = 210, Category = "kitchen" },
            };
        """;

    private static readonly LinqBackportParity.Probe[] Probes =
    [
        new("Numbers.Chunk(2)", "Numbers.Chunk(2)"),
        new("Numbers.Chunk(5)", "Numbers.Chunk(5)"),
        new("Numbers.Chunk(10)", "Numbers.Chunk(10)"),
        // size を事前に確保する実装は、短い入力でも size が大きいだけで OutOfMemoryException になる。
        new("Chunk(int.MaxValue)", "new[] { 1, 2, 3 }.Chunk(int.MaxValue)"),
        new("Numbers.Chunk(0)", "Numbers.Chunk(0).ToArray()"),
        new("Items.MaxBy(Price)", "Items.MaxBy(x => x.Price)"),
        new("Items.MinBy(Price)", "Items.MinBy(x => x.Price)"),
        new(Loc.Of("empty int[].MaxBy", "空の int[] の MaxBy"), "new int[0].MaxBy(x => x)"),
        new(Loc.Of("empty Item[].MaxBy", "空の Item[] の MaxBy"), "new Item[0].MaxBy(x => x.Price)"),
        new("Items.DistinctBy(Category)", "Items.DistinctBy(x => x.Category)"),
        new("Words.DistinctBy(Length)", "Words.DistinctBy(w => w.Length)"),
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        Product[] products = [.. SampleData.Products()];

        Window window = DemoLayout.BuildSequenceWindow("Chunk / MaxBy / MinBy / DistinctBy",
        [
            new DemoLayout.Sequence("source", LinqSample.Cells(products.Select(p => p.Name))),
            new DemoLayout.Sequence("source.Chunk(2)",
                products.Chunk(2).Select(chunk => string.Join(", ", chunk.Select(p => p.Name))).ToList()),
            new DemoLayout.Sequence("source.MaxBy(p => p.Price)", [products.MaxBy(p => p.Price)!.Name]),
            new DemoLayout.Sequence("source.MinBy(p => p.Price)", [products.MinBy(p => p.Price)!.Name]),
            new DemoLayout.Sequence("source.DistinctBy(p => p.Category)",
                LinqSample.Cells(products.DistinctBy(p => p.Category).Select(p => p.Name))),
        ]);

        await context.ShootAsync(window, "linq-chunk-maxby-minby-distinctby.png");

        await context.SaveTableAsync(
            "polyfill on net48 vs built-in on net10.0 — same source, same driver",
            [Loc.Of("expression", "式"), Loc.Of("net10.0 (built-in)", "net10.0（組み込み）"), Loc.Of("net48 (polyfill)", "net48（ポリフィル）"), ""],
            await LinqBackportParity.MeasureAsync(Slug, Probes, Sample),
            "linq-net6-polyfill-parity.svg");
    }
}

/// <summary>.NET 7 相当（Order / OrderDescending）。</summary>
internal sealed class LinqBackportNet7Scene : IScene
{
    public IReadOnlyList<string> Verifies =>
    [
        "記事本文のポリフィル実装をそのまま net48 と net10.0 でビルドし、出力が一致するかを確かめる",
        "戻り値が IOrderedEnumerable であり、ThenBy を連結できること",
        "比較子で等しくなる要素どうしの順序が保たれること（安定ソート）",
        "実際に使われた比較エンジン（NLS か ICU か）を、ドキュメントの SortVersion による方法で記録する",
        "ja-JP のカルチャ依存の比較で、ハイフンとアンダースコアを含む文字列の並びが net48（NLS）と net10.0（ICU）で変わること",
        "比較できない要素で、Order().ToList() と Order().First() が投げる例外の型（net10.0 では全体を並べる場合だけ InvalidOperationException に包まれる）",
    ];

    public string Slug => "linq-backport-netframework-to-net7";

    private const string Sample = """
            private sealed class ByLength : IComparer<string>
            {
                public int Compare(string x, string y)
                {
                    return x.Length.CompareTo(y.Length);
                }
            }

            private static readonly string[] Words = { "pear", "apple", "fig", "kiwi", "date" };
        """;

    private static readonly LinqBackportParity.Probe[] Probes =
    [
        new("Words.Order()", "Words.Order()"),
        new("Words.OrderDescending()", "Words.OrderDescending()"),
        new("Order(OrdinalIgnoreCase)", "Words.Order(StringComparer.OrdinalIgnoreCase)"),
        new("OrderDescending(ByLength)", "Words.OrderDescending(new ByLength())"),
        new(Loc.Of("Order(ByLength), stability", "Order(ByLength)、安定性"), "Words.Order(new ByLength())"),
        new("Order().ThenByDescending(len)", "Words.Order().ThenByDescending(w => w.Length)"),
        new("empty.Order()", "new string[0].Order()"),
        // カルチャ依存の比較は、比較エンジンが NLS か ICU かで結果が変わりうる。.NET 5 以降の既定は Windows の
        // バージョンによって異なり（Windows Server 2019 で ICU が既定になったのは .NET 7 から）、設定で NLS にもできるので、
        // ja-JP の指定だけではエンジンは決まらない。実際に使われたエンジンを記録する（計測は Windows 11 の .NET 10 と net48）。
        // 判定は .NET のドキュメント（"Determine if your app is using ICU"）の方法で、SortVersion から見る。
        new(Loc.Of("comparison engine (NLS or ICU)", "比較エンジン（NLS か ICU か）"),
            "(System.Globalization.CultureInfo.InvariantCulture.CompareInfo.Version.FullVersion != 0 && System.Globalization.CultureInfo.InvariantCulture.CompareInfo.Version.FullVersion == BitConverter.ToInt32(System.Globalization.CultureInfo.InvariantCulture.CompareInfo.Version.SortId.ToByteArray(), 0)) ? \"ICU\" : \"NLS\""),
        // ja-JP を明示して、既定のカルチャの違いには左右されないようにする（エンジンの違いは上の行で見る）。
        new(Loc.Of("Order(ja-JP comparer), hyphen and underscore", "Order(ja-JP の比較子)、ハイフンとアンダースコア"),
            "new[] { \"coop\", \"co-op\", \"Co-op\", \"co_op\" }.Order(StringComparer.Create(new System.Globalization.CultureInfo(\"ja-JP\"), false))"),
        // 比較できない要素。全体を並べる ToList と、全体を並べない First で例外の型が分かれるかを見る。
        new(Loc.Of("non-comparable items: Order().ToList()", "比較できない要素: Order().ToList()"), "new[] { new object(), new object() }.Order().ToList()"),
        new(Loc.Of("non-comparable items: Order().First()", "比較できない要素: Order().First()"), "new[] { new object(), new object() }.Order().First()"),
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        string[] source = ["pear", "apple", "fig"];

        Window window = DemoLayout.BuildSequenceWindow("Order / OrderDescending",
        [
            new DemoLayout.Sequence("source", LinqSample.Cells(source)),
            new DemoLayout.Sequence("source.OrderBy(x => x)", LinqSample.Cells(source.OrderBy(x => x))),
            new DemoLayout.Sequence("source.Order()", LinqSample.Cells(source.Order())),
            new DemoLayout.Sequence("source.OrderDescending()", LinqSample.Cells(source.OrderDescending())),
        ]);

        await context.ShootAsync(window, "linq-order-orderdescending.png");

        await context.SaveTableAsync(
            "polyfill on net48 vs built-in on net10.0 — same source, same driver",
            [Loc.Of("expression", "式"), Loc.Of("net10.0 (built-in)", "net10.0（組み込み）"), Loc.Of("net48 (polyfill)", "net48（ポリフィル）"), ""],
            await LinqBackportParity.MeasureAsync(Slug, Probes, Sample),
            "linq-net7-polyfill-parity.svg");
    }
}

/// <summary>.NET 8 相当（セレクタ不要の ToDictionary）。</summary>
internal sealed class LinqBackportNet8Scene : IScene
{
    public IReadOnlyList<string> Verifies =>
    [
        "記事本文のポリフィル実装をそのまま net48 と net10.0 でビルドし、出力が一致するかを確かめる",
        "KeyValuePair 版とタプル版の両方、および IEqualityComparer オーバーロード",
        "キーが重複したときに送出される例外の型",
    ];

    public string Slug => "linq-backport-netframework-to-net8";

    // Dictionary の列挙順は規定されないため、比較の前にキーで整列する。
    private const string Sample = """
            private static readonly KeyValuePair<string, int>[] Pairs =
            {
                new KeyValuePair<string, int>("pear", 1),
                new KeyValuePair<string, int>("apple", 2),
                new KeyValuePair<string, int>("fig", 3),
            };

            private static readonly (string Key, int Value)[] Tuples =
            {
                ("pear", 1),
                ("apple", 2),
                ("fig", 3),
            };

            private static readonly KeyValuePair<string, int>[] Duplicated =
            {
                new KeyValuePair<string, int>("pear", 1),
                new KeyValuePair<string, int>("pear", 2),
            };

            private static readonly KeyValuePair<string, int>[] CaseVariants =
            {
                new KeyValuePair<string, int>("pear", 1),
                new KeyValuePair<string, int>("PEAR", 2),
            };
        """;

    private static readonly LinqBackportParity.Probe[] Probes =
    [
        new("Pairs.ToDictionary()", "Pairs.ToDictionary().OrderBy(kv => kv.Key)"),
        new("Tuples.ToDictionary()", "Tuples.ToDictionary().OrderBy(kv => kv.Key)"),
        new("Pairs.ToDictionary(cmp)", "Pairs.ToDictionary(StringComparer.OrdinalIgnoreCase).OrderBy(kv => kv.Key)"),
        new("Tuples.ToDictionary(cmp)", "Tuples.ToDictionary(StringComparer.OrdinalIgnoreCase).OrderBy(kv => kv.Key)"),
        new(Loc.Of("duplicate key", "キーの重複"), "Duplicated.ToDictionary().OrderBy(kv => kv.Key)"),
        new(Loc.Of("case variants, ordinal", "大文字小文字だけ違うキー、序数比較"), "CaseVariants.ToDictionary().OrderBy(kv => kv.Key)"),
        new(Loc.Of("case variants, ignore case", "大文字小文字だけ違うキー、大文字小文字を区別しない"), "CaseVariants.ToDictionary(StringComparer.OrdinalIgnoreCase).OrderBy(kv => kv.Key)"),
        new("empty.ToDictionary()", "new KeyValuePair<string, int>[0].ToDictionary().OrderBy(kv => kv.Key)"),
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        KeyValuePair<string, int>[] pairs = [new("a", 1), new("b", 2)];
        (string Key, int Value)[] tuples = [("a", 1), ("b", 2)];

        Window window = DemoLayout.BuildSequenceWindow("ToDictionary without selectors",
        [
            new DemoLayout.Sequence("KeyValuePair<string,int>[]",
                pairs.Select(p => $"[{p.Key}, {p.Value}]").ToList()),
            new DemoLayout.Sequence(".ToDictionary()",
                pairs.ToDictionary().Select(p => $"{p.Key} => {p.Value}").ToList()),
            new DemoLayout.Sequence("(string, int)[]",
                tuples.Select(t => $"({t.Key}, {t.Value})").ToList()),
            new DemoLayout.Sequence(".ToDictionary()",
                tuples.ToDictionary().Select(p => $"{p.Key} => {p.Value}").ToList()),
        ]);

        await context.ShootAsync(window, "linq-todictionary-without-selectors.png");

        await context.SaveTableAsync(
            "polyfill on net48 vs built-in on net10.0 — same source, same driver",
            [Loc.Of("expression", "式"), Loc.Of("net10.0 (built-in)", "net10.0（組み込み）"), Loc.Of("net48 (polyfill)", "net48（ポリフィル）"), ""],
            await LinqBackportParity.MeasureAsync(Slug, Probes, Sample),
            "linq-net8-polyfill-parity.svg");
    }
}

/// <summary>.NET 9 相当（CountBy / AggregateBy / Index）。</summary>
internal sealed class LinqBackportNet9Scene : IScene
{
    public IReadOnlyList<string> Verifies =>
    [
        "記事本文のポリフィル実装をそのまま net48 と net10.0 でビルドし、出力が一致するかを確かめる",
        "CountBy / AggregateBy が返すキーの順序（最初に現れた順か）",
        "Index が返すタプルの中身と、空の並びに対する結果",
        "キーに null を含む並びに対する CountBy / AggregateBy の結果（例外の型）",
    ];

    public string Slug => "linq-backport-netframework-to-net9";

    private const string Sample = """
            private static readonly string[] Words = { "pear", "fig", "pear", "PEAR" };
            private static readonly string[] WithNull = { "a", null, "a" };
        """;

    private static readonly LinqBackportParity.Probe[] Probes =
    [
        new("CountBy(w => w)", "Words.CountBy(w => w)"),
        new("CountBy(w => w.Length)", "Words.CountBy(w => w.Length)"),
        new(Loc.Of("CountBy(w => w, ignore case)", "CountBy(w => w)、大文字小文字を区別しない"), "Words.CountBy(w => w, StringComparer.OrdinalIgnoreCase)"),
        new("AggregateBy(len, 0, +1)", "Words.AggregateBy(w => w.Length, 0, (acc, w) => acc + 1)"),
        new("AggregateBy(w, \"\", concat)", "Words.AggregateBy(w => w.Length, string.Empty, (acc, w) => acc + w[0])"),
        new("Index()", "Words.Index()"),
        new("empty.Index()", "new string[0].Index()"),
        new("empty.CountBy()", "new string[0].CountBy(w => w)"),
        new(Loc.Of("CountBy, a null key", "CountBy、null のキー"), "WithNull.CountBy(w => w)"),
        new(Loc.Of("AggregateBy, a null key", "AggregateBy、null のキー"), "WithNull.AggregateBy(w => w, 0, (acc, w) => acc + 1)"),
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        string[] source = LinqSample.Words;

        Window window = DemoLayout.BuildSequenceWindow("CountBy / AggregateBy / Index",
        [
            new DemoLayout.Sequence("source", LinqSample.Cells(source)),
            new DemoLayout.Sequence("source.CountBy(x => x)",
                source.CountBy(x => x).Select(p => $"{p.Key} => {p.Value}").ToList()),
            new DemoLayout.Sequence("source.AggregateBy(x => x, 0, (a, x) => a + x.Length)",
                source.AggregateBy(x => x, 0, (acc, item) => acc + item.Length)
                      .Select(p => $"{p.Key} => {p.Value}").ToList()),
            new DemoLayout.Sequence("source.Index()",
                source.Index().Take(3).Select(p => $"({p.Index}, {p.Item})").ToList()),
        ]);

        await context.ShootAsync(window, "linq-countby-aggregateby-index.png");

        await context.SaveTableAsync(
            "polyfill on net48 vs built-in on net10.0 — same source, same driver",
            [Loc.Of("expression", "式"), Loc.Of("net10.0 (built-in)", "net10.0（組み込み）"), Loc.Of("net48 (polyfill)", "net48（ポリフィル）"), ""],
            await LinqBackportParity.MeasureAsync(Slug, Probes, Sample),
            "linq-net9-polyfill-parity.svg");
    }
}

/// <summary>.NET 10 相当（LeftJoin / RightJoin / Shuffle）。</summary>
internal sealed class LinqBackportNet10Scene : IScene
{
    public IReadOnlyList<string> Verifies =>
    [
        "記事本文のポリフィル実装をそのまま net48 と net10.0 でビルドし、出力が一致するかを確かめる",
        "相手が居ない行に対して LeftJoin / RightJoin が渡す既定値",
        "Shuffle が元の並びの並べ替えになっていること（乱数のため整列して比較する）",
        "同時に始めた 8 スレッドで Shuffle したときに、異なる並びがいくつ出るか（.NET Framework の new Random() は時刻から種を作るため、種を分けないと同じ並びになる）",
    ];

    public string Slug => "linq-backport-netframework-to-net10";

    private const string Sample = """
            private static readonly (int Id, string Name)[] Left =
            {
                (1, "pear"),
                (2, "apple"),
                (3, "fig"),
            };

            private static readonly (int Id, string Note)[] Right =
            {
                (2, "ripe"),
                (3, "dry"),
                (4, "unknown"),
            };

            // 8 スレッドを同時に始めて 1〜10 を Shuffle し、異なる並びの数を返す。
            private static int ShuffleAcrossThreads()
            {
                var results = new string[8];
                using (var start = new System.Threading.ManualResetEventSlim(false))
                {
                    var threads = new System.Threading.Thread[8];
                    for (int k = 0; k < threads.Length; k++)
                    {
                        int index = k;
                        threads[k] = new System.Threading.Thread(() =>
                        {
                            start.Wait();
                            results[index] = string.Join(",", Enumerable.Range(1, 10).Shuffle());
                        });
                        threads[k].Start();
                    }

                    System.Threading.Thread.Sleep(100);
                    start.Set();
                    foreach (var thread in threads)
                    {
                        thread.Join();
                    }
                }

                return results.Distinct().Count();
            }
        """;

    private static readonly LinqBackportParity.Probe[] Probes =
    [
        new(
            "LeftJoin",
            "Left.LeftJoin(Right, l => l.Id, r => r.Id, (l, r) => l.Name + \":\" + (r.Note ?? \"-\"))"),
        new(
            "RightJoin",
            "Left.RightJoin(Right, l => l.Id, r => r.Id, (l, r) => (l.Name ?? \"-\") + \":\" + r.Note)"),
        new(
            Loc.Of("LeftJoin, no match at all", "LeftJoin、一致が 1 件も無い"),
            "Left.LeftJoin(new (int Id, string Note)[0], l => l.Id, r => r.Id, (l, r) => l.Name + \":\" + (r.Note ?? \"-\"))"),
        new(
            Loc.Of("RightJoin, empty right", "RightJoin、右側が空"),
            "Left.RightJoin(new (int Id, string Note)[0], l => l.Id, r => r.Id, (l, r) => (l.Name ?? \"-\") + \":\" + r.Note)"),
        new(Loc.Of("Shuffle, sorted back", "Shuffle、並べ直した結果"), "Left.Select(l => l.Name).Shuffle().OrderBy(n => n)"),
        new(Loc.Of("Shuffle, count", "Shuffle、要素数"), "Left.Shuffle().Count()"),
        new("empty.Shuffle()", "new int[0].Shuffle()"),
        new(Loc.Of("Shuffle, 8 threads started together: distinct orders", "Shuffle、8 スレッドを同時に開始: 異なる順序の数"), "ShuffleAcrossThreads()"),
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        (int Id, string Name)[] left = [(1, "a"), (2, "b"), (3, "c")];
        (int Id, string Tag)[] right = [(2, "x"), (3, "y"), (4, "z")];

        var leftJoin = left
            .LeftJoin(right, l => l.Id, r => r.Id, (l, r) => $"{l.Name}-{(r == default ? "null" : r.Tag)}")
            .ToList();

        var rightJoin = left
            .RightJoin(right, l => l.Id, r => r.Id, (l, r) => $"{(l == default ? "null" : l.Name)}-{r.Tag}")
            .ToList();

        Window window = DemoLayout.BuildSequenceWindow("LeftJoin / RightJoin / Shuffle",
        [
            new DemoLayout.Sequence("left", left.Select(l => $"({l.Id}, {l.Name})").ToList()),
            new DemoLayout.Sequence("right", right.Select(r => $"({r.Id}, {r.Tag})").ToList()),
            new DemoLayout.Sequence("left.LeftJoin(right, ...)", leftJoin),
            new DemoLayout.Sequence("left.RightJoin(right, ...)", rightJoin),
            new DemoLayout.Sequence("source.Shuffle()", LinqSample.Cells(LinqSample.Numbers.Shuffle())),
        ]);

        await context.ShootAsync(window, "linq-leftjoin-rightjoin-shuffle.png");

        await context.SaveTableAsync(
            "polyfill on net48 vs built-in on net10.0 — same source, same driver",
            [Loc.Of("expression", "式"), Loc.Of("net10.0 (built-in)", "net10.0（組み込み）"), Loc.Of("net48 (polyfill)", "net48（ポリフィル）"), ""],
            await LinqBackportParity.MeasureAsync(Slug, Probes, Sample),
            "linq-net10-polyfill-parity.svg");
    }
}
