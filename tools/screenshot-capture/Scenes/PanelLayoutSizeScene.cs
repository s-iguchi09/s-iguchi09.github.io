using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using ScreenshotCapture.Scenes.PanelLayoutSize;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// 記事「WPF の Grid・StackPanel・DockPanel で要素が伸びない原因を LayoutSlot で切り分ける」の計測。
///
/// 1. 幅 320・高さ 160 の領域に、記事と同じ XAML のパネルを置き、名前を付けた要素の
///    ActualWidth / ActualHeight / DesiredSize と、親が割り当てた領域（LayoutInformation.GetLayoutSlot）を読む。
/// 2. 記事の LayoutTrace を付けた XAML を表示し、Loaded で Trace に書かれた行を読み取って表にする。
///    Loaded の時点の値が、レイアウトが落ち着いた後の値と同じことも確かめる。
///    暗黙のスタイルで HorizontalAlignment=Left にした TextBox でも LayoutTrace を走らせ、行に Left と出ることを確かめる。
/// 3. 症状の出る 4 つの構成を並べたウィンドウを撮る。
/// </summary>
internal sealed partial class PanelLayoutSizeScene : IScene
{
    private const string LocalNamespace = "clr-namespace:ScreenshotCapture.Scenes.PanelLayoutSize;assembly=ScreenshotCapture";

    private const double RegionWidth = 320;

    private const double RegionHeight = 160;


    public string Slug => "wpf-panel-layout-size-not-stretching";

    public IReadOnlyList<string> Verifies =>
    [
        "Release ビルドで実行し、幅 320・高さ 160 の領域に記事と同じ XAML を置いて、要素の ActualWidth・ActualHeight・DesiredSize・LayoutSlot を読む",
        "Grid に置いた TextBox は幅 320 に伸び、HorizontalAlignment=Left（直接、または暗黙のスタイル）・Width=100・MaxWidth=100 では LayoutSlot の幅が 320 のまま ActualWidth だけが狭くなること",
        "Grid の Auto 列、Orientation=Horizontal の StackPanel、DockPanel で最後ではない子では、LayoutSlot の幅そのものが内容の幅になること",
        "Orientation が既定（Vertical）の StackPanel では、TextBox の幅は 320 に伸び、高さは LayoutSlot ごと内容の高さになること",
        "DockPanel で TextBox を Button（DockPanel.Dock=Right）より前に置くと、TextBox は内容の幅になり、最後の子の Button が残りを埋めること。順序を入れ替えると TextBox が残りを埋めること",
        "列が * | * の Grid を Orientation=Horizontal の StackPanel に入れるか、Grid に HorizontalAlignment=Left を付けると、Grid の ActualWidth が内容の幅（108.4）になり、2 つの * 列の TextBox はどちらも内容の幅（37.7 と 70.7）で等分されないこと。HorizontalAlignment=Left の Grid は LayoutSlot の幅が 320 のまま ActualWidth だけが内容の幅になり、StackPanel の中の Grid は LayoutSlot の幅も内容の幅になること。Grid を直接置くと 2 つの TextBox が 160 ずつになること",
        "TextWrapping=Wrap の TextBlock は、Orientation=Horizontal の StackPanel、HorizontalScrollBarVisibility=Auto の ScrollViewer、Grid の Auto 列の中では折り返さずに幅 320 を超え（DesiredSize の高さが 1 行分）、Grid に直接置くと幅 320 で折り返すこと（DesiredSize の高さが 2 行分）",
        "Auto 列に長い TextBlock を置くと、TextBlock の LayoutSlot が Grid の幅 320 を超え、* 列の TextBox の ActualWidth が 0 になること。Auto 列の ColumnDefinition に MaxWidth=120 を付けると、TextBlock の LayoutSlot の幅が 120 になり（ActualWidth と DesiredSize は 335.7 のまま）、残りの 200 が * 列に渡ること",
        "LayoutTrace を付けた要素の Loaded で Trace に書かれた祖先の値が、レイアウトが落ち着いた後に読んだ値と一致すること（* | * の Grid を横向きの StackPanel に入れた構成）",
        "暗黙のスタイルで HorizontalAlignment=Left にした TextBox に LayoutTrace を付けると、その行の HorizontalAlignment が Left と書かれること",
        "実装例の XAML（Auto 列に MaxWidth=120、* 列に TextBox、DockPanel で Button を先に置く、ColumnSpan の TextBlock）で、TextBox が * 列の残りの幅に、DockPanel の TextBox が Button を除いた残りの幅に伸び、TextBlock が Grid の幅で 2 行に折り返すこと。Button の ActualWidth が LayoutSlot の幅より左の Margin の 4 だけ狭く、NameBox の ActualHeight が LayoutSlot の高さより下の Margin の 6 だけ低いこと",
    ];

    public async Task CaptureAsync(SceneContext context)
    {
#if DEBUG
        throw new InvalidOperationException("このシーンは Release ビルドで Trace が書かれることを確かめるため、-c Release で実行する");
#else
        await context.SaveTableAsync(
            "Measured elements in a 320 x 160 region",
            [
                T("layout", "レイアウト"),
                T("measured element", "測った要素"),
                "ActualWidth",
                "ActualHeight",
                T("DesiredSize (width x height)", "DesiredSize（幅 x 高さ）"),
                T("LayoutSlot (width x height)", "LayoutSlot（幅 x 高さ）"),
            ],
            await MeasureCasesAsync(),
            "size-by-layout.svg");

        await context.SaveTableAsync(
            "LayoutTrace output: Grid with * columns inside a horizontal StackPanel",
            [
                T("element", "要素"),
                "Actual",
                "Slot",
                "HorizontalAlignment",
                "Width",
            ],
            (await TraceAsync(TraceStarInStackPanelXaml, "NameBox")).Select(ParseTraceLine).ToList(),
            "layout-trace-star-in-stackpanel.svg");

        // スタイルが設定した値も、LayoutTrace の行には実際の値（Left）として出ることを確かめる。表にはしない。
        List<string> styled = await TraceAsync(TraceStyledXaml, "NameBox");
        if (!styled[0].Contains("HorizontalAlignment=Left", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"スタイルで Left にした TextBox の行が Left になっていない: {styled[0]}");
        }

        await context.SaveTableAsync(
            "Implementation example in a 320 x 160 region",
            [
                T("element", "要素"),
                "ActualWidth",
                "ActualHeight",
                T("DesiredSize (width x height)", "DesiredSize（幅 x 高さ）"),
                T("LayoutSlot (width x height)", "LayoutSlot（幅 x 高さ）"),
            ],
            await ExampleRowsAsync(),
            "example-form.svg");

        await context.ShootAsync(BuildSymptomWindow(), "symptoms.png");
#endif
    }

    private static Loc T(string en, string ja) => Loc.Of(en, ja);

    // 記事の「問題」に載せる 4 つの構成。図と表の両方で使う。
    private const string HorizontalStackXaml = """
        <StackPanel Orientation="Horizontal">
          <TextBlock Text="Name:" Margin="0,0,8,0" />
          <TextBox x:Name="Target" Text="Name" />
        </StackPanel>
        """;

    private const string DockTextBoxFirstXaml = """
        <DockPanel>
          <TextBox x:Name="Target" Text="Name" />
          <Button x:Name="BrowseButton" Content="Browse..." DockPanel.Dock="Right" />
        </DockPanel>
        """;

    private const string AutoColumnLongLabelXaml = """
        <Grid>
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width="Auto" />
            <ColumnDefinition Width="*" />
          </Grid.ColumnDefinitions>
          <TextBlock x:Name="Label" Text="Enter the customer name exactly as it is written on the contract." />
          <TextBox x:Name="Target" Grid.Column="1" Text="Name" />
        </Grid>
        """;

    private const string HorizontalStackWrapXaml = """
        <StackPanel Orientation="Horizontal">
          <TextBlock x:Name="Target" TextWrapping="Wrap"
                     Text="Enter the customer name exactly as it is written on the contract." />
        </StackPanel>
        """;

    private const string TraceStarInStackPanelXaml = """
        <StackPanel Orientation="Horizontal">
          <Grid>
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width="*" />
              <ColumnDefinition Width="*" />
            </Grid.ColumnDefinitions>
            <TextBox x:Name="NameBox" Text="Name"
                     local:LayoutTrace.IsEnabled="True" />
            <TextBox Grid.Column="1" Text="Address line" />
          </Grid>
        </StackPanel>
        """;

    private const string TraceStyledXaml = """
        <Grid>
          <Grid.Resources>
            <Style TargetType="TextBox">
              <Setter Property="HorizontalAlignment" Value="Left" />
            </Style>
          </Grid.Resources>
          <TextBox x:Name="NameBox" Text="Name"
                   local:LayoutTrace.IsEnabled="True" />
        </Grid>
        """;

    /// <summary>1 つの構成。<paramref name="Targets"/> の名前の要素を、その表示名で 1 行ずつ測る。</summary>
    private sealed record Case(Loc Layout, string Xaml, params (string Name, Loc Label)[] Targets);

    private static readonly (string Name, Loc Label) TextBoxTarget = ("Target", "TextBox");

    private static readonly (string Name, Loc Label) TextBlockTarget = ("Target", "TextBlock");

    private static IEnumerable<Case> Cases()
    {
        yield return new(T("Grid", "Grid"), """
            <Grid>
              <TextBox x:Name="Target" Text="Name" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("Grid, TextBox HorizontalAlignment=Left", "Grid、TextBox に HorizontalAlignment=Left"), """
            <Grid>
              <TextBox x:Name="Target" Text="Name" HorizontalAlignment="Left" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("Grid, implicit Style sets HorizontalAlignment=Left", "Grid、暗黙のスタイルで HorizontalAlignment=Left"), """
            <Grid>
              <Grid.Resources>
                <Style TargetType="TextBox">
                  <Setter Property="HorizontalAlignment" Value="Left" />
                </Style>
              </Grid.Resources>
              <TextBox x:Name="Target" Text="Name" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("Grid, TextBox Width=100", "Grid、TextBox に Width=100"), """
            <Grid>
              <TextBox x:Name="Target" Text="Name" Width="100" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("Grid, TextBox MaxWidth=100", "Grid、TextBox に MaxWidth=100"), """
            <Grid>
              <TextBox x:Name="Target" Text="Name" MaxWidth="100" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("Grid, column Width=Auto", "Grid、列が Width=Auto"), """
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto" />
                <ColumnDefinition Width="*" />
              </Grid.ColumnDefinitions>
              <TextBox x:Name="Target" Text="Name" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("StackPanel Orientation=Horizontal", "StackPanel Orientation=Horizontal"), HorizontalStackXaml, TextBoxTarget);
        yield return new(T("Grid Auto | * (label Name: in the Auto column), TextBox in the * column", "Grid Auto | *（Auto 列にラベル Name:）、TextBox は * 列"), """
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto" />
                <ColumnDefinition Width="*" />
              </Grid.ColumnDefinitions>
              <TextBlock Text="Name:" Margin="0,0,8,0" />
              <TextBox x:Name="Target" Grid.Column="1" Text="Name" />
            </Grid>
            """, TextBoxTarget);
        yield return new(T("StackPanel (Vertical)", "StackPanel（Vertical）"), """
            <StackPanel>
              <TextBox x:Name="Target" Text="Name" />
            </StackPanel>
            """, TextBoxTarget);
        yield return new(T("DockPanel: TextBox, then Button Dock=Right", "DockPanel: TextBox、次に Button Dock=Right"), DockTextBoxFirstXaml,
            TextBoxTarget, ("BrowseButton", "Button"));
        yield return new(T("DockPanel: Button Dock=Right, then TextBox", "DockPanel: Button Dock=Right、次に TextBox"), """
            <DockPanel>
              <Button Content="Browse..." DockPanel.Dock="Right" />
              <TextBox x:Name="Target" Text="Name" />
            </DockPanel>
            """, TextBoxTarget);

        (string, Loc)[] starTargets =
        [
            ("Columns", "Grid"),
            ("Target", T("TextBox in column 1", "1 列目の TextBox")),
            ("Second", T("TextBox in column 2", "2 列目の TextBox")),
        ];
        yield return new(T("StackPanel Horizontal > Grid * | *", "StackPanel Horizontal > Grid * | *"), $"""
            <StackPanel Orientation="Horizontal">
            {StarGrid(string.Empty)}
            </StackPanel>
            """, starTargets);
        yield return new(T("Grid HorizontalAlignment=Left, * | *", "Grid に HorizontalAlignment=Left、* | *"), StarGrid(" HorizontalAlignment=\"Left\""), starTargets);
        yield return new(T("Grid * | *", "Grid * | *"), StarGrid(string.Empty), starTargets);

        yield return new(T("StackPanel Horizontal, TextWrapping=Wrap", "StackPanel Horizontal、TextWrapping=Wrap"), HorizontalStackWrapXaml, TextBlockTarget);
        yield return new(T("ScrollViewer HorizontalScrollBarVisibility=Auto, TextWrapping=Wrap", "ScrollViewer HorizontalScrollBarVisibility=Auto、TextWrapping=Wrap"), """
            <ScrollViewer HorizontalScrollBarVisibility="Auto">
              <TextBlock x:Name="Target" TextWrapping="Wrap"
                         Text="Enter the customer name exactly as it is written on the contract." />
            </ScrollViewer>
            """, TextBlockTarget);
        yield return new(T("Grid Auto | *, TextWrapping=Wrap in the Auto column", "Grid Auto | *、Auto 列で TextWrapping=Wrap"), """
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto" />
                <ColumnDefinition Width="*" />
              </Grid.ColumnDefinitions>
              <TextBlock x:Name="Target" TextWrapping="Wrap"
                         Text="Enter the customer name exactly as it is written on the contract." />
            </Grid>
            """, TextBlockTarget);
        yield return new(T("Grid, TextWrapping=Wrap", "Grid、TextWrapping=Wrap"), """
            <Grid>
              <TextBlock x:Name="Target" TextWrapping="Wrap"
                         Text="Enter the customer name exactly as it is written on the contract." />
            </Grid>
            """, TextBlockTarget);

        (string, Loc)[] labelTargets =
        [
            ("Label", T("TextBlock in the Auto column", "Auto 列の TextBlock")),
            ("Target", T("TextBox in the * column", "* 列の TextBox")),
        ];
        yield return new(T("Grid Auto | *, long TextBlock in the Auto column", "Grid Auto | *、Auto 列に長い TextBlock"), AutoColumnLongLabelXaml, labelTargets);
        yield return new(T("same, Auto column MaxWidth=120", "同上、Auto 列に MaxWidth=120"),
            ReplaceOnce(AutoColumnLongLabelXaml, "<ColumnDefinition Width=\"Auto\" />", "<ColumnDefinition Width=\"Auto\" MaxWidth=\"120\" />"),
            labelTargets);

        // 置き換え先が見つからずに元の XAML のまま測ることがないよう、置き換えられたことを確かめる。
        static string ReplaceOnce(string text, string oldValue, string newValue)
        {
            string replaced = text.Replace(oldValue, newValue, StringComparison.Ordinal);
            return replaced != text ? replaced : throw new InvalidOperationException($"置き換え先が見つからない: {oldValue}");
        }

        static string StarGrid(string gridAttributes) => $"""
            <Grid x:Name="Columns"{gridAttributes}>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="*" />
                <ColumnDefinition Width="*" />
              </Grid.ColumnDefinitions>
              <TextBox x:Name="Target" Text="Name" />
              <TextBox x:Name="Second" Grid.Column="1" Text="Address line" />
            </Grid>
            """;
    }

    private static async Task<List<IReadOnlyList<Loc>>> MeasureCasesAsync()
    {
        var rows = new List<IReadOnlyList<Loc>>();
        foreach (Case probe in Cases())
        {
            FrameworkElement root = SceneContext.LoadXaml<FrameworkElement>(probe.Xaml);
            Window window = BuildRegionWindow(probe.Layout.En, root);
            try
            {
                await Capture.ShowAndSettleAsync(window);
                foreach ((string name, Loc label) in probe.Targets)
                {
                    FrameworkElement element = root.FindName(name) as FrameworkElement
                        ?? throw new InvalidOperationException($"{name} が見つからない: {probe.Layout.En}");
                    Rect slot = LayoutInformation.GetLayoutSlot(element);
                    rows.Add(
                    [
                        probe.Layout,
                        label,
                        Format(element.ActualWidth),
                        Format(element.ActualHeight),
                        $"{Format(element.DesiredSize.Width)} x {Format(element.DesiredSize.Height)}",
                        $"{Format(slot.Width)} x {Format(slot.Height)}",
                    ]);
                }
            }
            finally
            {
                window.Close();
            }
        }

        return rows;
    }

    /// <summary>
    /// 記事の LayoutTrace を付けた XAML を表示し、Loaded で Trace に書かれた行を返す。
    /// 同じ要素を、レイアウトが落ち着いた後に Describe で読み直し、Loaded の時点の値と一致することを確かめる。
    /// </summary>
    private static async Task<List<string>> TraceAsync(string xaml, string targetName)
    {
        var listener = new CollectingListener();
        Trace.Listeners.Add(listener);
        List<string> traced;
        List<string> settled;
        try
        {
            FrameworkElement root = SceneContext.LoadXaml<FrameworkElement>(xaml, ("local", LocalNamespace));
            var target = FindElement(root, targetName);
            Window window = BuildRegionWindow("LayoutTrace", root);
            try
            {
                await Capture.ShowAndSettleAsync(window);
                settled = LayoutTrace.Describe(target).ToList();
            }
            finally
            {
                window.Close();
            }

            traced = listener.Lines.ToList();
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        if (traced.Count == 0)
        {
            throw new InvalidOperationException("Loaded で LayoutTrace の行が書かれなかった");
        }

        if (!traced.SequenceEqual(settled))
        {
            throw new InvalidOperationException(
                "Loaded の時点の値と、レイアウトが落ち着いた後の値が違う:\n" + string.Join("\n", traced) + "\n---\n" + string.Join("\n", settled));
        }

        return traced;
    }

    /// <summary>記事の実装例と同じ XAML。</summary>
    private const string ExampleXaml = """
        <Grid Margin="12">
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width="Auto" MaxWidth="120" />
            <ColumnDefinition Width="*" />
          </Grid.ColumnDefinitions>
          <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
          </Grid.RowDefinitions>

          <TextBlock Text="Name" Margin="0,0,8,6" />
          <TextBox x:Name="NameBox" Grid.Column="1" Text="{Binding Name}" Margin="0,0,0,6" />

          <TextBlock Grid.Row="1" Text="Contract" Margin="0,0,8,6" />
          <DockPanel Grid.Row="1" Grid.Column="1" Margin="0,0,0,6">
            <Button x:Name="BrowseButton" Content="Browse..." DockPanel.Dock="Right"
                    Command="{Binding BrowseCommand}" Margin="4,0,0,0" />
            <TextBox x:Name="FileBox" Text="{Binding ContractFile}" />
          </DockPanel>

          <TextBlock x:Name="NoteText" Grid.Row="2" Grid.ColumnSpan="2"
                     Text="{Binding Note}" TextWrapping="Wrap" />
        </Grid>
        """;

    private static async Task<List<IReadOnlyList<Loc>>> ExampleRowsAsync()
    {
        var root = SceneContext.LoadXaml<FrameworkElement>(ExampleXaml);
        root.DataContext = new CustomerFormViewModel();
        Window window = BuildRegionWindow("Example", root);
        try
        {
            await Capture.ShowAndSettleAsync(window);
            return new[] { "NameBox", "FileBox", "BrowseButton", "NoteText" }
                .Select(name => FindElement(root, name))
                .Select(element => (IReadOnlyList<Loc>)
                [
                    $"{element.GetType().Name} {element.Name}",
                    Format(element.ActualWidth),
                    Format(element.ActualHeight),
                    $"{Format(element.DesiredSize.Width)} x {Format(element.DesiredSize.Height)}",
                    $"{Format(LayoutInformation.GetLayoutSlot(element).Width)} x {Format(LayoutInformation.GetLayoutSlot(element).Height)}",
                ])
                .ToList();
        }
        finally
        {
            window.Close();
        }
    }

    [GeneratedRegex(@"^(?<name>.+?): Actual=(?<actual>\S+), Slot=(?<slot>\S+), HorizontalAlignment=(?<align>\w+), Width=(?<width>\S+)$")]
    private static partial Regex TraceLinePattern();

    private static IReadOnlyList<Loc> ParseTraceLine(string line)
    {
        Match match = TraceLinePattern().Match(line);
        if (!match.Success)
        {
            throw new InvalidOperationException($"LayoutTrace の行の形が想定と違う: {line}");
        }

        return
        [
            match.Groups["name"].Value,
            match.Groups["actual"].Value,
            match.Groups["slot"].Value,
            match.Groups["align"].Value,
            match.Groups["width"].Value,
        ];
    }

    private sealed class CollectingListener : TraceListener
    {
        public List<string> Lines { get; } = [];

        private string _pending = string.Empty;

        public override void Write(string? message) => _pending += message;

        public override void WriteLine(string? message)
        {
            Lines.Add(_pending + message);
            _pending = string.Empty;
        }
    }

    /// <summary>幅 320・高さ 160 の領域に XAML の要素を置いたウィンドウ。ウィンドウは領域に合わせる。</summary>
    private static Window BuildRegionWindow(string title, FrameworkElement content) => new()
    {
        Title = title,
        SizeToContent = SizeToContent.WidthAndHeight,
        ResizeMode = ResizeMode.NoResize,
        ShowActivated = false,
        Content = new Border
        {
            Width = RegionWidth,
            Height = RegionHeight,
            Child = content,
        },
    };

    private static FrameworkElement FindElement(FrameworkElement root, string name) =>
        root.FindName(name) as FrameworkElement ?? throw new InvalidOperationException($"{name} が見つからない");

    private static string Format(double value) => value.ToString("0.#", CultureInfo.InvariantCulture);

    /// <summary>症状の出る 4 つの構成（記事の「問題」の XAML）を、幅 320 の枠に並べる。</summary>
    private static Window BuildSymptomWindow()
    {
        return DemoLayout.BuildPanelWindow(
            "Elements that do not stretch",
            [
                Panel("<StackPanel Orientation=\"Horizontal\">", HorizontalStackXaml),
                Panel("<DockPanel> TextBox, Button DockPanel.Dock=\"Right\"", DockTextBoxFirstXaml),
                Panel("<ColumnDefinition Width=\"Auto\" /> <ColumnDefinition Width=\"*\" />", AutoColumnLongLabelXaml),
                Panel("<StackPanel Orientation=\"Horizontal\"> TextWrapping=\"Wrap\"", HorizontalStackWrapXaml),
            ],
            Orientation.Vertical);

        // 枠線（1）の内側が、表の計測と同じ幅 320 になるようにする。
        static DemoLayout.Panel Panel(string caption, string xaml) => new(caption, new Border
        {
            Width = RegionWidth + 2,
            BorderBrush = Brushes.Gainsboro,
            BorderThickness = new Thickness(1),
            ClipToBounds = true,
            Child = SceneContext.LoadXaml<FrameworkElement>(xaml),
        });
    }
}
