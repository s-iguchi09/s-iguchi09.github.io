using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ScreenshotCapture.Scenes.NestedScrollViewerWheel;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// 記事「外側の ScrollViewer がマウスホイールでスクロールしない原因」の計測。
///
/// 高さを固定した外側の ScrollViewer の中に内側のコントロールを置き、その上で実際のマウスホイール（<see cref="RealMouse"/>）を
/// 1 目盛り回して、外側と内側の VerticalOffset の変化と、内側を抜けた MouseWheel の Handled を記録する。
/// </summary>
internal sealed class NestedScrollViewerWheelScene : IScene
{
    private const string LocalNamespace = "clr-namespace:ScreenshotCapture.Scenes.NestedScrollViewerWheel;assembly=ScreenshotCapture";

    private const int Down = -120;
    private const int Up = 120;

    public string Slug => "wpf-nested-scrollviewer-mousewheel";

    public IReadOnlyList<string> Verifies =>
    [
        "外側の ScrollViewer（Height=180）の中に高さを指定しない ListBox・ListView・DataGrid・TreeView（3 項目、内側の ScrollableHeight は 0）を置き、その上で実際のマウスホイールを下へ 1 目盛り回すと、コントロールを抜けた MouseWheel の Handled が True で、外側の VerticalOffset が変わらないこと。ItemsControl（ScrollViewer を持たない）では Handled が False で、外側が動くこと",
        "ListBox に ScrollViewer.VerticalScrollBarVisibility=Disabled を付けても、高さを指定しなければ外側が動かず、Height=90 で項目が収まらなければホイールで内側が動くこと。高さ 300 の Border を入れた素の ScrollViewer（Height=90、Disabled）では、内側も外側も動かず Handled が True であること",
        "Height=90 の ListBox（20 項目）を下端までスクロールしてから下へ回しても、Handled が True で外側が動かないこと。複数行の TextBox は、全体が収まっているときと下端にいるときに Handled が False で外側が動き、上端では内側が動くこと",
        "常に転送する添付プロパティでは、Height=90 の ListBox・DataGrid、項目の中のスクロールできる TextBox・RichTextBox、項目の中の ComboBox の開いたドロップダウンが、ホイールでスクロールせず外側が動くこと",
        "NestedWheel.ForwardAtEdge では、内側がその向きに動けるあいだは内側だけが、動けないときは外側だけが動くこと（ListBox の上下の向き、DataGrid、項目の中のスクロールできる TextBox。3 項目の ListBox・ListView・DataGrid・TreeView では外側が動く）。項目の中のスクロールできる RichTextBox では、上端でも内側が動かず外側が動くこと。項目の中の ComboBox の開いたドロップダウンでは、下端でも外側が動かないこと",
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        // 記事の表の説明に「3 行」と書いているため、設定が違う環境では測らない。
        if (SystemParameters.WheelScrollLines != 3)
        {
            throw new InvalidOperationException($"Windows の「一度にスクロールする行数」が 3 ではない（{SystemParameters.WheelScrollLines}）。");
        }

        using IDisposable cursor = RealMouse.Preserve();

        var measured = new Dictionary<string, Result>();
        var plain = new List<IReadOnlyList<Loc>>();
        foreach (Case item in PlainCases)
        {
            Result result = await MeasureAsync(item, string.Empty, measured);
            plain.Add([item.Name, Number(result.ScrollableHeight), item.Delta < 0 ? T("down", "下") : T("up", "上"), Handled(result), Number(result.InnerDelta), Number(result.OuterDelta)]);
        }

        await context.SaveTableAsync(
            "One wheel notch over a control inside an outer ScrollViewer",
            [
                T("control under the cursor", "カーソルの下のコントロール"),
                T("ScrollableHeight of the inner ScrollViewer", "内側の ScrollViewer の ScrollableHeight"),
                T("wheel", "ホイールの向き"),
                T("Handled after leaving the control", "コントロールを抜けた MouseWheel の Handled"),
                T("inner offset change", "内側の VerticalOffset の変化"),
                T("outer offset change", "外側の VerticalOffset の変化"),
            ],
            plain,
            "wheel-without-forwarding.svg");

        var compared = new List<IReadOnlyList<Loc>>();
        foreach (Case item in ForwardCases)
        {
            var row = new List<Loc> { item.Name, item.Delta < 0 ? T("down", "下") : T("up", "上") };
            foreach (string attribute in new[] { string.Empty, "local:AlwaysForwardWheel.IsEnabled=\"True\"", "local:NestedWheel.ForwardAtEdge=\"True\"" })
            {
                Result result = await MeasureAsync(item, attribute, measured);
                row.Add(Loc.Of($"inner {Number(result.InnerDelta)} / outer {Number(result.OuterDelta)}", $"内側 {Number(result.InnerDelta)} / 外側 {Number(result.OuterDelta)}"));
            }

            compared.Add(row);
        }

        await context.SaveTableAsync(
            "What one wheel notch scrolls, by forwarding method",
            [
                T("control under the cursor", "カーソルの下のコントロール"),
                T("wheel", "ホイールの向き"),
                T("no forwarding", "転送なし"),
                T("always forward", "常に転送"),
                T("NestedWheel.ForwardAtEdge", "NestedWheel.ForwardAtEdge"),
            ],
            compared,
            "wheel-forwarding-comparison.svg");

        await ShootAsync(context);
    }

    private static Loc T(string en, string ja) => Loc.Of(en, ja);

    private static string Number(double? value) => value is double v ? (v == 0 ? "0" : v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)) : "-";

    private static string Handled(Result result) => result.Handled.ToString();

    // ---------------------------------------------------------------- 内側のコントロール

    /// <summary>内側の始めのスクロール位置。</summary>
    private enum Start
    {
        Top,
        Bottom,
    }

    /// <param name="Xaml">内側のコントロール。{Forward} に転送の添付プロパティが入る。カーソルを載せる要素の型は <paramref name="Over"/>。</param>
    private sealed record Case(Loc Name, string Xaml, int Count, int Delta = Down, Start Start = Start.Top, Type? Over = null, Position Position = Position.Inner);

    /// <summary>どの ScrollViewer を内側として読むか。</summary>
    private enum Position
    {
        /// <summary>内側のコントロールの ScrollViewer。</summary>
        Inner,

        /// <summary>項目のテンプレートに置いた TextBox・RichTextBox の ScrollViewer。</summary>
        NestedTextBox,

        /// <summary>項目のテンプレートに置いた ComboBox のドロップダウンの ScrollViewer。</summary>
        DropDown,
    }

    private sealed record Result(double? ScrollableHeight, bool Handled, double? InnerDelta, double OuterDelta);

    private const string ListBoxXaml = """<ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name" {Forward} />""";
    private const string FixedListBoxXaml = """<ListBox Height="90" ItemsSource="{Binding Entries}" DisplayMemberPath="Name" {Forward} />""";
    private const string DisabledListBoxXaml = """<ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name" ScrollViewer.VerticalScrollBarVisibility="Disabled" {Forward} />""";
    private const string FixedDisabledListBoxXaml = """<ListBox Height="90" ItemsSource="{Binding Entries}" DisplayMemberPath="Name" ScrollViewer.VerticalScrollBarVisibility="Disabled" {Forward} />""";
    private const string DisabledScrollViewerXaml = """<ScrollViewer Height="90" VerticalScrollBarVisibility="Disabled" {Forward}><Border Height="300" Background="White" /></ScrollViewer>""";
    private const string ListViewXaml = """
        <ListView ItemsSource="{Binding Entries}" {Forward}>
          <ListView.View>
            <GridView><GridViewColumn Header="Name" DisplayMemberBinding="{Binding Name}" Width="120" /></GridView>
          </ListView.View>
        </ListView>
        """;
    private const string DataGridXaml = """
        <DataGrid ItemsSource="{Binding Entries}" AutoGenerateColumns="False" IsReadOnly="True" {Forward}>
          <DataGrid.Columns><DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="120" /></DataGrid.Columns>
        </DataGrid>
        """;
    private const string FixedDataGridXaml = """
        <DataGrid Height="90" ItemsSource="{Binding Entries}" AutoGenerateColumns="False" IsReadOnly="True" {Forward}>
          <DataGrid.Columns><DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="120" /></DataGrid.Columns>
        </DataGrid>
        """;
    private const string TreeViewXaml = """
        <TreeView ItemsSource="{Binding Entries}" {Forward}>
          <TreeView.ItemTemplate>
            <HierarchicalDataTemplate ItemsSource="{Binding Children}"><TextBlock Text="{Binding Name}" /></HierarchicalDataTemplate>
          </TreeView.ItemTemplate>
        </TreeView>
        """;
    private const string ItemsControlXaml = """<ItemsControl ItemsSource="{Binding Entries}" DisplayMemberPath="Name" {Forward} />""";
    private const string ShortTextBoxXaml = """<TextBox AcceptsReturn="True" Text="{Binding ShortText, Mode=OneWay}" {Forward} />""";
    private const string FixedTextBoxXaml = """<TextBox Height="90" AcceptsReturn="True" VerticalScrollBarVisibility="Auto" Text="{Binding LongText, Mode=OneWay}" {Forward} />""";
    private const string NestedTextBoxXaml = """
        <ListBox ItemsSource="{Binding Entries}" {Forward}>
          <ListBox.ItemTemplate>
            <DataTemplate>
              <TextBox Width="120" Height="50" AcceptsReturn="True" VerticalScrollBarVisibility="Auto" Text="{Binding LongText, Mode=OneWay}" />
            </DataTemplate>
          </ListBox.ItemTemplate>
        </ListBox>
        """;
    private const string NestedRichTextBoxXaml = """
        <ListBox ItemsSource="{Binding Entries}" {Forward}>
          <ListBox.ItemTemplate>
            <DataTemplate>
              <RichTextBox Width="120" Height="50" VerticalScrollBarVisibility="Auto">
                <FlowDocument>
                  <Paragraph>Line 1<LineBreak />Line 2<LineBreak />Line 3<LineBreak />Line 4<LineBreak />Line 5<LineBreak />Line 6<LineBreak />Line 7<LineBreak />Line 8<LineBreak />Line 9<LineBreak />Line 10</Paragraph>
                </FlowDocument>
              </RichTextBox>
            </DataTemplate>
          </ListBox.ItemTemplate>
        </ListBox>
        """;
    private const string DropDownXaml = """
        <ListBox ItemsSource="{Binding Entries}" {Forward}>
          <ListBox.ItemTemplate>
            <DataTemplate>
              <ComboBox Width="120" MaxDropDownHeight="70" ItemsSource="{Binding Lines}" SelectedIndex="0" />
            </DataTemplate>
          </ListBox.ItemTemplate>
        </ListBox>
        """;

    private static readonly Case[] PlainCases =
    [
        new("ItemsControl", ItemsControlXaml, 3, Over: typeof(TextBlock)),
        new(T("ListBox, 3 items", "ListBox（3 項目）"), ListBoxXaml, 3),
        new(T("ListView, 3 items", "ListView（3 項目）"), ListViewXaml, 3),
        new(T("DataGrid, 3 rows", "DataGrid（3 行）"), DataGridXaml, 3, Over: typeof(DataGridCell)),
        new(T("TreeView, 3 nodes", "TreeView（3 ノード）"), TreeViewXaml, 3, Over: typeof(TreeViewItem)),
        new(T("ListBox, 3 items, VerticalScrollBarVisibility=Disabled", "ListBox（3 項目、VerticalScrollBarVisibility=Disabled）"), DisabledListBoxXaml, 3),
        new(T("ScrollViewer Height=90 around a tall Border, VerticalScrollBarVisibility=Disabled", "高さ 300 の Border を入れた ScrollViewer（Height=90、VerticalScrollBarVisibility=Disabled）"), DisabledScrollViewerXaml, 1, Over: typeof(ScrollViewer)),
        new(T("ListBox Height=90, 20 items, at the top", "ListBox（Height=90、20 項目、上端）"), FixedListBoxXaml, 20),
        new(T("ListBox Height=90, 20 items, at the bottom", "ListBox（Height=90、20 項目、下端）"), FixedListBoxXaml, 20, Start: Start.Bottom),
        new(T("multi-line TextBox, 2 lines", "複数行の TextBox（2 行）"), ShortTextBoxXaml, 1, Over: typeof(TextBox)),
        new(T("multi-line TextBox Height=90, 20 lines, at the top", "複数行の TextBox（Height=90、20 行、上端）"), FixedTextBoxXaml, 1, Over: typeof(TextBox)),
        new(T("multi-line TextBox Height=90, 20 lines, at the bottom", "複数行の TextBox（Height=90、20 行、下端）"), FixedTextBoxXaml, 1, Start: Start.Bottom, Over: typeof(TextBox)),
    ];

    private static readonly Case[] ForwardCases =
    [
        new(T("ListBox, 3 items", "ListBox（3 項目）"), ListBoxXaml, 3),
        new(T("ListView, 3 items", "ListView（3 項目）"), ListViewXaml, 3),
        new(T("DataGrid, 3 rows", "DataGrid（3 行）"), DataGridXaml, 3, Over: typeof(DataGridCell)),
        new(T("TreeView, 3 nodes", "TreeView（3 ノード）"), TreeViewXaml, 3, Over: typeof(TreeViewItem)),
        new(T("ListBox Height=90, at the top", "ListBox（Height=90、上端）"), FixedListBoxXaml, 20),
        new(T("ListBox Height=90, at the bottom", "ListBox（Height=90、下端）"), FixedListBoxXaml, 20, Start: Start.Bottom),
        new(T("ListBox Height=90, at the bottom", "ListBox（Height=90、下端）"), FixedListBoxXaml, 20, Up, Start.Bottom),
        new(T("ListBox Height=90, at the top", "ListBox（Height=90、上端）"), FixedListBoxXaml, 20, Up),
        new(T("DataGrid Height=90, at the top", "DataGrid（Height=90、上端）"), FixedDataGridXaml, 20, Over: typeof(DataGridCell)),
        new(T("DataGrid Height=90, at the bottom", "DataGrid（Height=90、下端）"), FixedDataGridXaml, 20, Start: Start.Bottom, Over: typeof(DataGridCell)),
        new(T("ListBox Height=90, VerticalScrollBarVisibility=Disabled", "ListBox（Height=90、VerticalScrollBarVisibility=Disabled）"), FixedDisabledListBoxXaml, 20),
        new(T("scrollable TextBox in a ListBox item, at the top", "ListBox の項目の中のスクロールできる TextBox（上端）"), NestedTextBoxXaml, 2, Over: typeof(TextBox), Position: Position.NestedTextBox),
        new(T("scrollable TextBox in a ListBox item, at the bottom", "ListBox の項目の中のスクロールできる TextBox（下端）"), NestedTextBoxXaml, 2, Start: Start.Bottom, Over: typeof(TextBox), Position: Position.NestedTextBox),
        new(T("scrollable RichTextBox in a ListBox item, at the top", "ListBox の項目の中のスクロールできる RichTextBox（上端）"), NestedRichTextBoxXaml, 2, Over: typeof(RichTextBox), Position: Position.NestedTextBox),
        new(T("open ComboBox drop-down in a ListBox item, at the top", "ListBox の項目の中の ComboBox の開いたドロップダウン（上端）"), DropDownXaml, 2, Position: Position.DropDown),
        new(T("open ComboBox drop-down in a ListBox item, at the bottom", "ListBox の項目の中の ComboBox の開いたドロップダウン（下端）"), DropDownXaml, 2, Start: Start.Bottom, Position: Position.DropDown),
    ];

    // ---------------------------------------------------------------- 計測

    private static string OuterXaml(string inner, string forward) =>
        $$"""
        <ScrollViewer x:Name="outer" Width="240" Height="180" VerticalScrollBarVisibility="Auto">
          <StackPanel x:Name="content">
            <TextBlock Text="Settings" Margin="4" />
            {{inner.Replace("{Forward}", forward)}}
            <Border Height="400" />
          </StackPanel>
        </ScrollViewer>
        """;

    /// <summary>
    /// 1 目盛り回した前後の差を読む。上向きに回すときは、外側が上へ動けるよう、先に外側を 20 だけ下げておく。
    /// </summary>
    private static async Task<Result> MeasureAsync(Case item, string forward, Dictionary<string, Result> measured)
    {
        // 2 つの表に出る同じ条件は 1 回だけ測り、表どうしで値が食い違わないようにする。
        string key = $"{item.Xaml}|{item.Count}|{item.Delta}|{item.Start}|{item.Position}|{forward}";
        if (measured.TryGetValue(key, out Result? known))
        {
            return known;
        }

        var outer = SceneContext.LoadXaml<ScrollViewer>(OuterXaml(item.Xaml, forward), ("local", LocalNamespace));
        outer.DataContext = new SettingsViewModel(item.Count);
        var content = (StackPanel)outer.Content;
        var inner = (FrameworkElement)content.Children[1];

        Result? result = null;
        var window = new Window { Content = outer, SizeToContent = SizeToContent.WidthAndHeight, ShowInTaskbar = false };
        try
        {
            await Capture.ShowAndSettleAsync(window, 50);
            await DemoProbe.FrontCenteredAsync(outer);
            if (item.Delta > 0)
            {
                outer.ScrollToVerticalOffset(20);
                await Capture.SettleAsync(window, 50);
            }

            FrameworkElement over;
            ScrollViewer? viewer;
            if (item.Position == Position.DropDown)
            {
                ComboBox combo = DemoProbe.Descendants(inner).OfType<ComboBox>().First();
                combo.IsDropDownOpen = true;
                await Capture.SettleAsync(window, 300);
                var popup = (Popup)combo.Template.FindName("PART_Popup", combo);
                viewer = DemoProbe.Descendants(popup.Child).OfType<ScrollViewer>().First();
                over = viewer;
            }
            else
            {
                viewer = item.Position == Position.NestedTextBox
                    ? DemoProbe.Descendants(DemoProbe.Descendants(inner).OfType<TextBoxBase>().First()).OfType<ScrollViewer>().First()
                    : inner as ScrollViewer ?? DemoProbe.Descendants(inner).OfType<ScrollViewer>().FirstOrDefault();
                Type type = item.Over ?? typeof(ListBoxItem);
                over = inner.GetType() == type ? inner : (FrameworkElement)DemoProbe.Descendants(inner).First(d => d.GetType() == type || (type == typeof(ListBoxItem) && d is ListBoxItem));
            }

            if (item.Start == Start.Bottom)
            {
                viewer!.ScrollToBottom();
                await Capture.SettleAsync(window, 50);

                // 仮想化で実体化される項目が変わるため、見えている範囲の中央にカーソルを載せる。
                over = viewer;
            }

            int arrived = 0;
            bool handled = false;
            content.AddHandler(UIElement.MouseWheelEvent, new MouseWheelEventHandler((_, e) =>
            {
                arrived++;
                handled = e.Handled;
            }), handledEventsToo: true);
            int previewed = 0;
            window.PreviewMouseWheel += (_, e) => previewed += e.Delta == item.Delta ? 1 : 100;

            await RealMouse.MoveToAsync(over, null, window);
            double outerBefore = outer.VerticalOffset;
            double? innerBefore = viewer?.VerticalOffset;
            await RealMouse.WheelAsync(window, over, item.Delta);

            if (previewed != 1)
            {
                throw new InvalidOperationException($"{item.Name.En}: ホイールの入力が 1 回として届かなかった（{previewed}）。");
            }

            if (forward.Length == 0 && arrived != 1)
            {
                throw new InvalidOperationException($"{item.Name.En}: StackPanel に MouseWheel が 1 回届くはずが {arrived} 回だった。");
            }

            result = new Result(viewer?.ScrollableHeight, handled, viewer?.VerticalOffset - innerBefore, outer.VerticalOffset - outerBefore);
        }
        finally
        {
            window.Close();
        }

        Console.WriteLine($"{item.Name.Ja} [{forward}] {result}");
        measured.Add(key, result);
        return result;
    }

    // ---------------------------------------------------------------- 図

    private const string FigureXaml = """
        <UniformGrid Rows="1" Margin="12" Width="520">
          <DockPanel Margin="0,0,12,0">
            <TextBlock DockPanel.Dock="Top" Text="ListBox" FontFamily="Consolas" Margin="0,0,0,6" />
            {Pane0}
          </DockPanel>
          <DockPanel>
            <TextBlock DockPanel.Dock="Top" Text="NestedWheel.ForwardAtEdge=&quot;True&quot;" FontFamily="Consolas" Margin="0,0,0,6" />
            {Pane1}
          </DockPanel>
        </UniformGrid>
        """;

    private const string PaneXaml = """
        <Border BorderBrush="#BBBBBB" BorderThickness="1">
          <ScrollViewer Height="190" VerticalScrollBarVisibility="Auto">
            <StackPanel Margin="8">
              <TextBlock Text="Folders" FontWeight="Bold" Margin="0,0,0,4" />
              <ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name" {Forward} />
              <TextBlock Text="Options" FontWeight="Bold" Margin="0,12,0,4" />
              <CheckBox Content="Option 1" Margin="0,4" />
              <CheckBox Content="Option 2" Margin="0,4" />
              <CheckBox Content="Option 3" Margin="0,4" />
              <CheckBox Content="Option 4" Margin="0,4" />
              <CheckBox Content="Option 5" Margin="0,4" />
            </StackPanel>
          </ScrollViewer>
        </Border>
        """;

    /// <summary>転送なしと転送ありを並べ、それぞれの ListBox の上で 1 目盛りずつ下へ回した後を撮る。</summary>
    private static async Task ShootAsync(SceneContext context)
    {
        string xaml = FigureXaml
            .Replace("{Pane0}", PaneXaml.Replace("{Forward}", string.Empty))
            .Replace("{Pane1}", PaneXaml.Replace("{Forward}", "local:NestedWheel.ForwardAtEdge=\"True\""));
        var root = SceneContext.LoadXaml<UniformGrid>(xaml, ("local", LocalNamespace));
        root.DataContext = new SettingsViewModel(5);
        var window = new Window
        {
            Title = "Settings",
            Content = root,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true,
        };
        await context.ShootAsync(window, "nested-wheel.png", async shown =>
        {
            foreach (ListBox list in DemoProbe.Descendants(root).OfType<ListBox>().ToList())
            {
                var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(2);
                await RealMouse.MoveToAsync(item, null, shown);
                await RealMouse.WheelAsync(shown, item, Down);
            }
        });
    }
}
