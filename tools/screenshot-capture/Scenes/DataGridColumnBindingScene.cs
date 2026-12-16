using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using ScreenshotCapture.Scenes.DataGridColumnBinding;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// 記事「DataGridColumn の Header・Visibility を ViewModel にバインドしても効かない」の図と表。
///
/// DataGridColumn の Header・Visibility・IsReadOnly に、書き方を変えたバインドを置き、
/// 実際に列へ入った値と System.Windows.Data のトレースを記録する。
/// 書き方は記事の本文と同じ XAML を使う（素の Binding・RelativeSource・ElementName・
/// Freezable の BindingProxy・DependencyObject のプロキシ・x:Reference・コードビハインド）。
/// さらに、ViewModel のプロパティを変えたときと、DataContext を別の ViewModel に差し替えたときに、
/// 列が追従するかを確かめる。
/// </summary>
internal sealed class DataGridColumnBindingScene : IScene
{
    private const string LocalNamespace = "clr-namespace:ScreenshotCapture.Scenes.DataGridColumnBinding;assembly=ScreenshotCapture";

    /// <summary>
    /// 計測に使うウィンドウ。{HEADER}・{VISIBILITY}・{READONLY} を書き方ごとのバインドに置き換える。
    /// プロキシは既定でウィンドウのリソースに置く（{GRIDRESOURCES} で DataGrid のリソースにも置ける）。
    /// x:Reference の参照先として、DataGrid の手前（Anchor）と後ろ（After）に TextBlock を置き、親の StackPanel を Root と名付ける。
    /// </summary>
    private const string MeasureXaml =
        """
        <Window>
          <Window.Resources>
            <BooleanToVisibilityConverter x:Key="BoolToVisibility" />
            <local:BindingProxy x:Key="Proxy" Data="{Binding}" />
            {RESOURCES}
          </Window.Resources>
          <StackPanel x:Name="Root">
            <TextBlock x:Name="Anchor" Text="anchor" />
            <DataGrid x:Name="Grid" ItemsSource="{Binding Items}" AutoGenerateColumns="False">
              <DataGrid.Resources>
                {GRIDRESOURCES}
              </DataGrid.Resources>
              <DataGrid.Columns>
                <DataGridTextColumn Header="Name" Binding="{Binding Name}" />
                <DataGridTextColumn Binding="{Binding Price}"
                                    {HEADER}
                                    IsReadOnly="{READONLY}">{HEADERCHILD}</DataGridTextColumn>
                <DataGridTextColumn Header="Cost" Binding="{Binding Cost}"
                                    Visibility="{VISIBILITY}" />
              </DataGrid.Columns>
            </DataGrid>
            <TextBlock x:Name="After" Text="after" />
          </StackPanel>
        </Window>
        """;

    /// <summary>
    /// スクリーンショット用のウィンドウ。上の DataGrid は素の Binding、下の DataGrid は BindingProxy で、
    /// Price 列の Header と Cost 列の Visibility をバインドする。
    /// </summary>
    private const string ShotXaml =
        """
        <Window>
          <Window.Resources>
            <BooleanToVisibilityConverter x:Key="BoolToVisibility" />
            <local:BindingProxy x:Key="Proxy" Data="{Binding}" />
            <Style TargetType="TextBlock">
              <Setter Property="FontFamily" Value="Consolas, Courier New" />
              <Setter Property="FontSize" Value="12" />
              <Setter Property="Foreground" Value="#333D4D" />
              <Setter Property="Margin" Value="0,10,0,4" />
            </Style>
          </Window.Resources>
          <StackPanel Margin="14,4,14,14" Width="440">
            <TextBlock Text="{}{Binding PriceHeader}" />
            <DataGrid ItemsSource="{Binding Items}" AutoGenerateColumns="False" IsReadOnly="True" HeadersVisibility="Column">
              <DataGrid.Columns>
                <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="*" />
                <DataGridTextColumn Header="{Binding PriceHeader}" Binding="{Binding Price}" Width="*" />
                <DataGridTextColumn Header="Cost" Binding="{Binding Cost}" Width="*"
                                    Visibility="{Binding IsCostVisible, Converter={StaticResource BoolToVisibility}}" />
              </DataGrid.Columns>
            </DataGrid>
            <TextBlock Text="{}{Binding Data.PriceHeader, Source={StaticResource Proxy}}" />
            <DataGrid ItemsSource="{Binding Items}" AutoGenerateColumns="False" IsReadOnly="True" HeadersVisibility="Column">
              <DataGrid.Columns>
                <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="*" />
                <DataGridTextColumn Header="{Binding Data.PriceHeader, Source={StaticResource Proxy}}" Binding="{Binding Price}" Width="*" />
                <DataGridTextColumn Header="Cost" Binding="{Binding Cost}" Width="*"
                                    Visibility="{Binding Data.IsCostVisible, Source={StaticResource Proxy}, Converter={StaticResource BoolToVisibility}}" />
              </DataGrid.Columns>
            </DataGrid>
          </StackPanel>
        </Window>
        """;

    public IReadOnlyList<string> Verifies =>
    [
        "DataGridColumn の Header・Visibility・IsReadOnly に書いた素の {Binding} は ViewModel の値にならず、DataGridTextColumn を対象に System.Windows.Data Error 2（Cannot find governing FrameworkElement or FrameworkContentElement）がバインド式ごとに 1 行（3 つで 3 行）記録されること",
        "RelativeSource AncestorType=DataGrid（Error 4）と、ElementName（DataGrid 自身・DataGrid の外の要素のどちらも Error 2）でも DataGridColumn からは解決されないこと",
        "Freezable を継承した BindingProxy を Window.Resources か DataGrid.Resources に置くと、Header・Visibility・IsReadOnly に ViewModel の値が入ること",
        "Freezable ではなく DependencyObject を継承しただけのプロキシでは、プロキシ自身の Data のバインドが Error 2 になり、列に値が入らないこと",
        "x:Reference で DataGrid の手前・後ろの要素を参照すると解決され、列を含む DataGrid 自身や親の StackPanel を参照すると読み込みで XamlParseException（MarkupExtension.ProvideValue の循環する依存関係）になること。そのときの例外のメッセージ",
        "コードビハインドで Source に ViewModel を渡したバインドは、プロパティの変更には追従するが、DataContext の差し替えには追従しないこと",
        "BindingProxy と x:Reference は、プロパティの変更と DataContext の差し替えの両方に追従すること",
        "ビルド時にコンパイルされる XAML（BAML）でも、素の Binding・BindingProxy・x:Reference（手前の要素と DataGrid 自身）の Header の結果が、XamlReader で読み込んだ場合と同じになること",
        "Header に TextBlock を置いてその中で {Binding PriceHeader} と書くと、Text は空のままで、TextBlock 自身を対象にした Error 40（PriceHeader が TextBlock に無い）が記録されること",
        "Header に置いた TextBlock の中で RelativeSource AncestorType=DataGrid を使うと、ViewModel の値が入り、プロパティの変更と DataContext の差し替えに追従すること",
    ];

    public string Slug => "wpf-datagridcolumn-binding-not-working-bindingproxy";

    public async Task CaptureAsync(SceneContext context)
    {
        await ShootAsync(context);

        var listener = new CollectingListener();
        SourceLevels previous = PresentationTraceSources.DataBindingSource.Switch.Level;
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);

        var results = new List<(Loc Label, Outcome Outcome)>();
        var messages = new List<TraceRecord>();
        var exceptions = new List<(Loc Label, Loc Message)>();
        try
        {
            foreach (Case item in Cases)
            {
                results.Add((item.Label, Measure(item, listener, messages, exceptions)));
            }
        }
        finally
        {
            PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
            PresentationTraceSources.DataBindingSource.Switch.Level = previous;
        }

        await context.SaveTableAsync(
            "DataGridColumn bindings right after loading",
            [
                T("where the binding is written", "バインドの書き方"),
                "Header",
                "Visibility",
                "IsReadOnly",
                T("System.Windows.Data trace", "System.Windows.Data のトレース"),
            ],
            results.Select(result => (IReadOnlyList<Loc>)
            [
                result.Label,
                result.Outcome.Header,
                result.Outcome.Visibility,
                result.Outcome.IsReadOnly,
                result.Outcome.Trace,
            ]),
            "datagridcolumn-binding-matrix.svg");

        await context.SaveTableAsync(
            "Does the column follow the ViewModel?",
            [
                T("where the binding is written", "バインドの書き方"),
                T("Header after PriceHeader changes", "PriceHeader を変えた後の Header"),
                T("Header after DataContext is replaced", "DataContext を差し替えた後の Header"),
            ],
            results.Select(result => (IReadOnlyList<Loc>)
            [
                result.Label,
                result.Outcome.AfterPropertyChange,
                result.Outcome.AfterDataContextChange,
            ]),
            "datagridcolumn-binding-follow.svg");

        await context.SaveTableAsync(
            "The same bindings in compiled XAML (BAML)",
            [T("where the binding is written", "バインドの書き方"), T("Header right after loading", "読み込んだ直後の Header"), T("Header after DataContext is replaced", "DataContext を差し替えた後の Header")],
            MeasureCompiled(),
            "datagridcolumn-binding-compiled.svg");

        // 読み込みで例外になった書き方と、その例外のメッセージ（先頭 2 文）。
        await context.SaveTableAsync(
            "Exception message when x:Reference forms a cycle",
            [T("where the binding is written", "バインドの書き方"), T("message of the innermost exception (first two sentences)", "いちばん内側の例外のメッセージ（先頭 2 文）")],
            exceptions.Select(entry => (IReadOnlyList<Loc>)[entry.Label, entry.Message]),
            "datagridcolumn-binding-exception.svg");

        // 表 1 のトレースの列に出た番号ごとに、出力ウィンドウに出るメッセージの先頭を並べる。
        await context.SaveTableAsync(
            "System.Windows.Data trace messages",
            [T("reported as", "記録された番号"), T("target element", "対象の要素"), T("message (up to BindingExpression)", "メッセージ（BindingExpression の手前まで）")],
            messages.Distinct().Select(record => (IReadOnlyList<string>)[record.Number, record.Element, record.Message]),
            "datagridcolumn-binding-trace.svg");
    }

    /// <summary>
    /// ビルド時にコンパイルされる XAML（CompiledColumnsView・CompiledSelfReferenceView）で、
    /// 素の Binding・BindingProxy・x:Reference の結果が XamlReader で読み込んだ場合と同じかを確かめる。
    /// </summary>
    private static IEnumerable<IReadOnlyList<Loc>> MeasureCompiled()
    {
        var view = new CompiledColumnsView();
        var window = new Window
        {
            Content = view,
            DataContext = new ProductListViewModel("Price (JPY)", isCostVisible: false, isPriceLocked: true),
            Width = 360,
            Height = 200,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        List<Loc> loaded;
        List<Loc> replaced;
        try
        {
            window.Show();
            Settle(window);
            DataGrid grid = view.Grid;
            loaded = grid.Columns.Select(column => Value(column.Header)).ToList();
            window.DataContext = new ProductListViewModel("Unit price", isCostVisible: true, isPriceLocked: false);
            Settle(window);
            replaced = grid.Columns.Select(column => Value(column.Header)).ToList();
        }
        finally
        {
            window.Close();
            Settle(window);
        }

        Loc[] labels =
        [
            T("plain {Binding}", "素の {Binding}"),
            T("BindingProxy (Freezable)", "BindingProxy（Freezable）"),
            T("x:Reference to an element before the DataGrid", "x:Reference で DataGrid の手前の要素を参照"),
        ];
        for (int i = 0; i < labels.Length; i++)
        {
            yield return [labels[i], loaded[i], replaced[i]];
        }

        Loc selfReference;
        try
        {
            _ = new CompiledSelfReferenceView();
            selfReference = T("loads without an exception", "例外なく読み込める");
        }
        catch (XamlParseException ex)
        {
            bool cycle = ex.ToString().Contains("ThrowProvideValueCycle", StringComparison.Ordinal);
            selfReference = cycle
                ? Loc.Of("XamlParseException on load (cyclical dependency in MarkupExtension.ProvideValue)", "読み込みで XamlParseException（MarkupExtension.ProvideValue の循環する依存関係）")
                : Loc.Of($"XamlParseException on load ({Describe(ex)})", $"読み込みで XamlParseException（{Describe(ex)}）");
        }

        yield return [T("x:Reference to the DataGrid itself", "x:Reference で DataGrid 自身を参照"), selfReference, "-"];
    }

    /// <summary>
    /// 読み込みで例外になる XAML を、UI の言語を指定して読み込み直し、いちばん内側の例外のメッセージの先頭 2 文を返す。
    /// 英語の表には英語の、日本語の表には日本語のメッセージを載せるため。
    /// </summary>
    private static string LoadMessage(string xaml, string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            _ = SceneContext.LoadXaml<Window>(xaml, ("local", LocalNamespace));
            return "-";
        }
        catch (Exception ex)
        {
            Exception root = ex;
            while (root.InnerException is not null)
            {
                root = root.InnerException;
            }

            string message = root.Message.ReplaceLineEndings(" ");
            string[] sentences = Regex.Split(message, @"(?<=。)|(?<=\.)\s+").Where(text => text.Length > 0).ToArray();
            return string.Join(culture.StartsWith("ja", StringComparison.Ordinal) ? string.Empty : " ", sentences.Take(2)).Trim();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>トレースの 1 件。番号・失敗した要素の型・メッセージの先頭。</summary>
    private sealed record TraceRecord(string Number, string Element, string Message);

    /// <summary>素の Binding と BindingProxy を上下に並べた実際のウィンドウを撮る。</summary>
    private static async Task ShootAsync(SceneContext context)
    {
        var window = SceneContext.LoadXaml<Window>(ShotXaml, ("local", LocalNamespace));
        window.Title = "DataGridColumn bindings";
        window.DataContext = new ProductListViewModel("Price (JPY)", isCostVisible: false, isPriceLocked: true);
        window.SizeToContent = SizeToContent.WidthAndHeight;
        window.ResizeMode = ResizeMode.CanMinimize;
        window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        window.Background = Brushes.White;
        await context.ShootAsync(window, "datagridcolumn-binding.png");
    }

    /// <summary>計測する書き方。Header・Visibility・IsReadOnly に入れるバインドの式と、コードで付けるかどうか。</summary>
    private sealed record Case(
        Loc Label,
        string Header,
        string Visibility,
        string ReadOnly,
        bool FromCode = false,
        string Resources = "",
        string? HeaderElement = null,
        string GridResources = "");

    private static readonly Case[] Cases =
    [
        new(
            T("plain {Binding}", "素の {Binding}"),
            "{Binding PriceHeader}",
            "{Binding IsCostVisible, Converter={StaticResource BoolToVisibility}}",
            "{Binding IsPriceLocked}"),
        new(
            "RelativeSource AncestorType=DataGrid",
            "{Binding DataContext.PriceHeader, RelativeSource={RelativeSource AncestorType=DataGrid}}",
            "{Binding DataContext.IsCostVisible, RelativeSource={RelativeSource AncestorType=DataGrid}, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, RelativeSource={RelativeSource AncestorType=DataGrid}}"),
        new(
            T("ElementName to an element outside the DataGrid", "ElementName で DataGrid の外の要素を指す"),
            "{Binding DataContext.PriceHeader, ElementName=Anchor}",
            "{Binding DataContext.IsCostVisible, ElementName=Anchor, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, ElementName=Anchor}"),
        new(
            "ElementName=Grid",
            "{Binding DataContext.PriceHeader, ElementName=Grid}",
            "{Binding DataContext.IsCostVisible, ElementName=Grid, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, ElementName=Grid}"),
        new(
            T("BindingProxy (Freezable)", "BindingProxy（Freezable）"),
            "{Binding Data.PriceHeader, Source={StaticResource Proxy}}",
            "{Binding Data.IsCostVisible, Source={StaticResource Proxy}, Converter={StaticResource BoolToVisibility}}",
            "{Binding Data.IsPriceLocked, Source={StaticResource Proxy}}"),
        new(
            T("BindingProxy placed in DataGrid.Resources", "BindingProxy を DataGrid.Resources に置く"),
            "{Binding Data.PriceHeader, Source={StaticResource GridProxy}}",
            "{Binding Data.IsCostVisible, Source={StaticResource GridProxy}, Converter={StaticResource BoolToVisibility}}",
            "{Binding Data.IsPriceLocked, Source={StaticResource GridProxy}}",
            GridResources: """<local:BindingProxy x:Key="GridProxy" Data="{Binding}" />"""),
        new(
            T("proxy derived from DependencyObject", "DependencyObject を継承したプロキシ"),
            "{Binding Data.PriceHeader, Source={StaticResource PlainProxy}}",
            "{Binding Data.IsCostVisible, Source={StaticResource PlainProxy}, Converter={StaticResource BoolToVisibility}}",
            "{Binding Data.IsPriceLocked, Source={StaticResource PlainProxy}}",
            Resources: """<local:PlainDependencyObjectProxy x:Key="PlainProxy" Data="{Binding}" />"""),
        new(
            T("x:Reference to an element before the DataGrid", "x:Reference で DataGrid の手前の要素を参照"),
            "{Binding DataContext.PriceHeader, Source={x:Reference Anchor}}",
            "{Binding DataContext.IsCostVisible, Source={x:Reference Anchor}, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, Source={x:Reference Anchor}}"),
        new(
            T("x:Reference to an element after the DataGrid", "x:Reference で DataGrid の後ろの要素を参照"),
            "{Binding DataContext.PriceHeader, Source={x:Reference After}}",
            "{Binding DataContext.IsCostVisible, Source={x:Reference After}, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, Source={x:Reference After}}"),
        new(
            T("x:Reference to the parent StackPanel", "x:Reference で親の StackPanel を参照"),
            "{Binding DataContext.PriceHeader, Source={x:Reference Root}}",
            "{Binding DataContext.IsCostVisible, Source={x:Reference Root}, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, Source={x:Reference Root}}"),
        new(
            T("x:Reference to the DataGrid itself", "x:Reference で DataGrid 自身を参照"),
            "{Binding DataContext.PriceHeader, Source={x:Reference Grid}}",
            "{Binding DataContext.IsCostVisible, Source={x:Reference Grid}, Converter={StaticResource BoolToVisibility}}",
            "{Binding DataContext.IsPriceLocked, Source={x:Reference Grid}}"),
        new(
            T("code-behind, Source = ViewModel", "コードビハインドで Source に ViewModel"),
            "Price",
            "Visible",
            "False",
            FromCode: true),
        // Header に要素を置き、その中でバインドする書き方。Header 以外には使えないので、Visibility と IsReadOnly は測らない。
        new(
            T("TextBlock placed in Header, {Binding} inside", "Header に TextBlock を置き、その中で {Binding}"),
            "",
            "Visible",
            "False",
            HeaderElement: """<DataGridTextColumn.Header><TextBlock Text="{Binding PriceHeader}" /></DataGridTextColumn.Header>"""),
        new(
            T("TextBlock placed in Header, RelativeSource AncestorType=DataGrid inside", "Header に TextBlock を置き、その中で RelativeSource AncestorType=DataGrid"),
            "",
            "Visible",
            "False",
            HeaderElement: """<DataGridTextColumn.Header><TextBlock Text="{Binding DataContext.PriceHeader, RelativeSource={RelativeSource AncestorType=DataGrid}}" /></DataGridTextColumn.Header>"""),
    ];

    /// <summary>測った結果。表のセルの文字にしてある。</summary>
    private sealed record Outcome(
        Loc Header,
        Loc Visibility,
        Loc IsReadOnly,
        Loc Trace,
        Loc AfterPropertyChange,
        Loc AfterDataContextChange);

    /// <summary>
    /// 1 つの書き方を実際にウィンドウへ載せ、列に入った値とトレースを記録する。
    /// 最初の ViewModel は Header="Price (JPY)"・IsCostVisible=false・IsPriceLocked=true で、
    /// 既定値（Header=null・Visible・False）とは違う値にしてあるため、解決できたかが値で分かる。
    /// </summary>
    private static Outcome Measure(Case item, CollectingListener listener, List<TraceRecord> messages, List<(Loc Label, Loc Message)> exceptions)
    {
        listener.Clear();
        var first = new ProductListViewModel("Price (JPY)", isCostVisible: false, isPriceLocked: true);

        string xaml = MeasureXaml
                    .Replace("{HEADER}", item.HeaderElement is null ? $"Header=\"{item.Header}\"" : string.Empty, StringComparison.Ordinal)
                    .Replace("{HEADERCHILD}", item.HeaderElement ?? string.Empty, StringComparison.Ordinal)
                    .Replace("{VISIBILITY}", item.Visibility, StringComparison.Ordinal)
                    .Replace("{READONLY}", item.ReadOnly, StringComparison.Ordinal)
                    .Replace("{RESOURCES}", item.Resources, StringComparison.Ordinal)
                    .Replace("{GRIDRESOURCES}", item.GridResources, StringComparison.Ordinal);

        Window window;
        try
        {
            window = SceneContext.LoadXaml<Window>(xaml, ("local", LocalNamespace));
        }
        catch (XamlParseException ex)
        {
            // メッセージは UI の言語で変わるため、循環参照かどうかは、例外を投げた箇所
            // （NameFixupGraph.ThrowProvideValueCycle）がスタックトレースにあるかで判定する。
            bool cycle = ex.ToString().Contains("ThrowProvideValueCycle", StringComparison.Ordinal);
            // トレースは、メッセージを取るための読み直しより前に読む（読み直しで出た記録を混ぜないため）。
            Loc loadTrace = Trace(listener, messages);
            exceptions.Add((item.Label, Loc.Of(LoadMessage(xaml, "en-US"), LoadMessage(xaml, "ja-JP"))));
            Loc failed = cycle
                ? Loc.Of("XamlParseException on load (cyclical dependency in MarkupExtension.ProvideValue)", "読み込みで XamlParseException（MarkupExtension.ProvideValue の循環する依存関係）")
                : Loc.Of($"XamlParseException on load ({Describe(ex)})", $"読み込みで XamlParseException（{Describe(ex)}）");
            return new Outcome(failed, "-", "-", loadTrace, "-", "-");
        }

        window.DataContext = first;
        window.Width = 360;
        window.Height = 200;
        window.ShowInTaskbar = false;
        window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        window.Background = Brushes.White;

        try
        {
            return MeasureShown(item, window, first, listener, messages);
        }
        finally
        {
            window.Close();
            Settle(window);
        }
    }

    /// <summary>読み込んだウィンドウを表示し、列の値とトレースを記録する。ウィンドウを閉じるのは呼び出し側。</summary>
    private static Outcome MeasureShown(Case item, Window window, ProductListViewModel first, CollectingListener listener, List<TraceRecord> messages)
    {
        var grid = (DataGrid)window.FindName("Grid");
        DataGridColumn price = grid.Columns[1];
        DataGridColumn cost = grid.Columns[2];

        if (item.FromCode)
        {
            // 記事のコードビハインドの例と同じく、DataContext の ViewModel を Source に渡してバインドを付ける。
            var vm = (ProductListViewModel)window.DataContext;
            BindingOperations.SetBinding(price, DataGridColumn.HeaderProperty, new Binding(nameof(ProductListViewModel.PriceHeader)) { Source = vm });
            BindingOperations.SetBinding(price, DataGridColumn.IsReadOnlyProperty, new Binding(nameof(ProductListViewModel.IsPriceLocked)) { Source = vm });
            BindingOperations.SetBinding(cost, DataGridColumn.VisibilityProperty, new Binding(nameof(ProductListViewModel.IsCostVisible))
            {
                Source = vm,
                Converter = new BooleanToVisibilityConverter(),
            });
        }

        window.Show();
        Settle(window);

        Loc header = Value(price.Header);
        // Header に要素を置く書き方は Visibility と IsReadOnly に使えないため、値を出さない。
        Loc visibility = item.HeaderElement is null ? cost.Visibility.ToString() : "-";
        Loc isReadOnly = item.HeaderElement is null ? price.IsReadOnly.ToString() : "-";
        Loc trace = Trace(listener, messages);

        first.PriceHeader = "Price (USD)";
        Settle(window);
        Loc afterProperty = Value(price.Header);

        window.DataContext = new ProductListViewModel("Unit price", isCostVisible: true, isPriceLocked: false);
        Settle(window);
        Loc afterDataContext = Value(price.Header);

        return new Outcome(header, visibility, isReadOnly, trace, afterProperty, afterDataContext);
    }

    /// <summary>Header の値を表のセルにする。null は既定値のまま（解決できていない）であることを示す。</summary>
    private static Loc Value(object? value) => value switch
    {
        null => "null",
        TextBlock text => $"TextBlock.Text=\"{text.Text}\"",
        _ => $"\"{value}\"",
    };

    /// <summary>
    /// 記録されたトレースを「番号 (失敗した要素の型)」の形で、重複を除いて並べる。何も無ければ（なし）。
    /// 失敗した要素はメッセージの target element から取る。どの要素のバインドが失敗したかを区別するため。
    /// </summary>
    private static Loc Trace(CollectingListener listener, List<TraceRecord> messages)
    {
        var records = Regex.Matches(
                listener.Text,
                @"System\.Windows\.Data (Error|Warning): (\d+) : (?<body>.*?)(?=System\.Windows\.Data |\z)",
                RegexOptions.Singleline)
            .Select(match =>
            {
                string body = match.Groups["body"].Value;
                Match target = Regex.Match(body, @"target element is '(\w+)'");
                Match head = Regex.Match(body, @"^(?<head>.*?)\s*BindingExpression:", RegexOptions.Singleline);
                string number = $"{match.Groups[1].Value} {match.Groups[2].Value}";
                string element = target.Success ? target.Groups[1].Value : "-";
                messages.Add(new TraceRecord(number, element, head.Success ? head.Groups["head"].Value.Trim() : "-"));
                return (Number: number, Element: element);
            })
            // 同じ番号と要素の記録は 1 つにまとめ、何行出たかを ×N で書く（バインド式ごとに 1 行出るため）。
            .GroupBy(record => record)
            .Select(group =>
            {
                string count = group.Count() > 1 ? $" ×{group.Count()}" : string.Empty;
                return group.Key.Element == "-" ? $"{group.Key.Number}{count}" : $"{group.Key.Number}{count} ({group.Key.Element})";
            })
            .ToList();
        return records.Count == 0 ? "(none)" : string.Join(", ", records);
    }

    /// <summary>想定外の読み込みの失敗を、いちばん内側の例外の型名で表す。</summary>
    private static string Describe(Exception ex)
    {
        Exception root = ex;
        while (root.InnerException is not null)
        {
            root = root.InnerException;
        }

        return root.GetType().Name;
    }

    private static Loc T(string en, string ja) => Loc.Of(en, ja);

    /// <summary>トレース出力を蓄えるだけのリスナー。</summary>
    private sealed class CollectingListener : TraceListener
    {
        private readonly StringBuilder _buffer = new();

        public string Text => _buffer.ToString();

        public void Clear() => _buffer.Clear();

        public override void Write(string? message) => _buffer.Append(message);

        public override void WriteLine(string? message) => _buffer.AppendLine(message);
    }

    private static void Settle(Window window)
    {
        window.UpdateLayout();
        for (int i = 0; i < 4; i++)
        {
            var frame = new DispatcherFrame();
            window.Dispatcher.BeginInvoke(
                DispatcherPriority.ContextIdle,
                new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }
    }
}
