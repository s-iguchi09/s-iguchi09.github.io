using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ScreenshotCapture.Scenes.TextBoxPlaceholder;
using static ScreenshotCapture.Scenes.DemoProbe;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// 記事「WPF の TextBox にプレースホルダーを出す 3 つの方法」の検証。
///
/// 重ねた TextBlock・ControlTemplate・添付プロパティ（Adorner）の 3 つを同じ条件で動かし、
/// IME の変換中に消えるか、文字の位置が合うか、テーマの外観が残るか、隠れるべきときに隠れるかを測る。
/// 変換中の状態は、日本語 IME をオンにして実際のキー（SendInput）を打って作る。
/// </summary>
internal sealed class TextBoxPlaceholderScene : IScene
{
    private const string PlaceholderText = "Customer name";
    private const ushort VkK = 0x4B;
    private const ushort VkA = 0x41;
    private const ushort VkEnter = 0x0D;
    private const ushort VkEscape = 0x1B;

    public IReadOnlyList<string> Verifies =>
    [
        "日本語 IME をオンにして実際のキーで「か」と打つと、変換中の TextBox.Text は「か」になるが、UpdateSourceTrigger=PropertyChanged でバインドした Keyword は空のままで、Enter で確定すると「か」になること",
        "重ねた TextBlock は、Keyword を見る DataTrigger では変換中も表示されたまま（Keyword が null のときは表示されない）で、TextBox.Text を見る DataTrigger では変換中に消え、Esc で取り消すと戻り、確定した後は消え、Keyword が null でも表示されること。ControlTemplate・記事の添付プロパティ・Microsoft Learn のサンプルも後者と同じであること",
        "プレースホルダーと、同じ TextBox に入れた文字の 1 文字目の左上のずれ（既定のテーマと ThemeMode=Light の Fluent テーマ）。Margin=3,1,0,0 の TextBlock は Fluent でずれ、記事の添付プロパティはどちらでもずれないこと",
        "既定のテーマでフォーカスしたときに枠の色が変わるかと、Fluent テーマのテンプレートにクリアボタン（DeleteButton）があるか。記事の ControlTemplate ではどちらも失われること",
        "プレースホルダーの文字の上を実際のマウスでクリックしたときに TextBox にフォーカスが入るか。IsHitTestVisible=False の無い TextBlock と Microsoft Learn のサンプルでは入らないこと",
        "TextBox を Collapsed にしたとき・不透明なパネルを重ねたとき・Popup の中・タブを切り替えて戻ったとき・DataContext を XAML で設定し Keyword に文字が入った状態で開いたときに、各方法のプレースホルダーが出るか。最後の条件では Microsoft Learn のサンプルだけが文字に重なること。不透明なパネルの下では、AdornerDecorator で囲んだ場合も測る",
        "記事の添付プロパティは、文字を入れて消した後（既定のテーマと Fluent テーマ）・IME の変換を Esc で取り消した後・Keyword を null にした後・タブを切り替えて戻った後も、文字の位置に揃うこと。表示中に TextBox の大きさを変えずに Padding・FontWeight・FontStretch・FontSize・VerticalContentAlignment を変えても、文字の位置に追従し、FontStretch が案内文にも反映されること。TextAlignment=Center では、プレースホルダーが TextBox の中央から始まること。入力欄より長いプレースホルダーは、省略記号を付けて入力欄の幅に収まり、右端で切り取られないこと",
    ];

    public string Slug => "wpf-textbox-placeholder-attached-property";

    private static Loc T(string en, string ja) => Loc.Of(en, ja);

    private static Loc YesNo(bool value) => value ? T("yes", "はい") : T("no", "いいえ");

    private static Loc Shown(bool value) => value ? T("shown", "表示") : T("hidden", "非表示");

    // 記事に載せる XAML。{0} は DataTrigger のバインド、{1} は IsHitTestVisible の指定。
    private const string OverlayXaml = """
        <Grid>
            <TextBox x:Name="KeywordBox" Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
            <TextBlock Text="Customer name" Margin="3,1,0,0" Opacity="0.6" [HIT]>
                <TextBlock.Style>
                    <Style TargetType="TextBlock">
                        <Setter Property="Visibility" Value="Collapsed" />
                        <Style.Triggers>
                            <DataTrigger Binding="[TRIGGER]" Value="">
                                <Setter Property="Visibility" Value="Visible" />
                            </DataTrigger>
                        </Style.Triggers>
                    </Style>
                </TextBlock.Style>
            </TextBlock>
        </Grid>
        """;

    private const string TemplateXaml = """
        <Grid>
            <Grid.Resources>
                <Style x:Key="PlaceholderTextBox" TargetType="TextBox">
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="TextBox">
                                <Border Background="{TemplateBinding Background}"
                                        BorderBrush="{TemplateBinding BorderBrush}"
                                        BorderThickness="{TemplateBinding BorderThickness}">
                                    <Grid>
                                        <ScrollViewer x:Name="PART_ContentHost" />
                                        <TextBlock x:Name="PlaceholderLabel" Text="{TemplateBinding Tag}"
                                                   Margin="2,0,0,0" Opacity="0.6"
                                                   IsHitTestVisible="False" Visibility="Collapsed" />
                                    </Grid>
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property="Text" Value="">
                                        <Setter TargetName="PlaceholderLabel" Property="Visibility" Value="Visible" />
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </Grid.Resources>
            <TextBox Style="{StaticResource PlaceholderTextBox}" Tag="Customer name"
                     Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
        </Grid>
        """;

    private const string AttachedXaml = """
        <Grid>
            <TextBox local:Placeholder.Text="Customer name"
                     Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
        </Grid>
        """;

    private sealed record Method(Loc Name, string Xaml);

    private static string Overlay(string trigger, bool hitTestVisible = false) => OverlayXaml
        .Replace("[TRIGGER]", trigger)
        .Replace("[HIT]", hitTestVisible ? "" : "IsHitTestVisible=\"False\"");

    private static readonly Method OverlayByViewModel = new(
        T("TextBlock, trigger on Keyword", "TextBlock、Keyword で判定"), Overlay("{Binding Keyword}"));

    private static readonly Method OverlayByText = new(
        T("TextBlock, trigger on TextBox.Text", "TextBlock、TextBox.Text で判定"), Overlay("{Binding Text, ElementName=KeywordBox}"));

    private static readonly Method OverlayHitTestable = new(
        T("TextBlock without IsHitTestVisible=False", "IsHitTestVisible=False の無い TextBlock"),
        Overlay("{Binding Text, ElementName=KeywordBox}", hitTestVisible: true));

    private static readonly Method Template = new("ControlTemplate", TemplateXaml);

    private static readonly Method Attached = new(T("attached property (Adorner)", "添付プロパティ（Adorner）"), AttachedXaml);

    private static readonly Method Learn = new(
        T("Microsoft Learn sample (Adorner)", "Microsoft Learn のサンプル（Adorner）"),
        AttachedXaml.Replace("local:Placeholder.Text", "local:TextBoxHelper.Placeholder"));

    private static readonly Method[] Main = [OverlayByText, Template, Attached, Learn];

    public async Task CaptureAsync(SceneContext context)
    {
        FluentThemeMeasurements.EnsureNotHighContrast();
        using IDisposable cursor = RealMouse.Preserve();

        await context.SaveTableAsync(
            "placeholder while a Japanese IME is composing",
            [T("method", "方法"), T("composing: TextBox.Text", "変換中の TextBox.Text"), T("composing: Keyword", "変換中の Keyword"),
             T("placeholder: composing", "プレースホルダー: 変換中"), T("cancelled with Esc", "Esc で取り消した後"), T("committed with Enter", "Enter で確定した後"), T("Keyword is null", "Keyword が null")],
            await ImeAsync(context),
            "placeholder-ime.svg");

        await context.SaveTableAsync(
            "position and theme",
            [T("method", "方法"), T("offset from typed text, default theme", "入力文字とのずれ（既定のテーマ）"),
             T("offset, Fluent theme", "ずれ（Fluent テーマ）"), T("BorderBrush changes on focus", "フォーカスで枠の色が変わるか"),
             T("Fluent clear button", "Fluent のクリアボタン"), T("click on the placeholder focuses the TextBox", "プレースホルダーの上のクリックでフォーカスが入るか")],
            await AppearanceAsync(),
            "placeholder-appearance.svg");

        await context.SaveTableAsync(
            "where the placeholder is shown or hidden",
            [T("method", "方法"), T("TextBox.Visibility=Collapsed", "TextBox.Visibility=Collapsed"), T("under an opaque panel", "不透明なパネルの下"),
             T("under an opaque panel, in an AdornerDecorator", "AdornerDecorator で囲んで不透明なパネルの下"),
             T("inside a Popup", "Popup の中"), T("after switching tabs and back", "タブを切り替えて戻った後"), T("opened with text in Keyword", "Keyword に文字が入った状態で開く")],
            await PlacementAsync(),
            "placeholder-placement.svg");

        await CheckLimitsAsync();
    }

    /// <summary>記事に書いた添付プロパティの制限（中央揃え）と、表示中の変更への追従、長い案内文の収まり方を確かめる。違えば例外にする。</summary>
    private static async Task CheckLimitsAsync()
    {
        FrameworkElement content = Load(Attached, new SearchViewModel());
        await ShowAsync(content, async () =>
        {
            Window window = Window.GetWindow(content)!;
            TextBox box = BoxOf(window);
            await ClearAndCheckAsync(window);

            // 大きさを固定し、AdornerLayer が大きさの変化で測り直す経路を除いて確かめる。
            box.Height = 60;
            await Capture.SettleAsync(window);
            RequireAtCaret(Attached, window, box);
            foreach (Action change in new Action[]
            {
                () => box.Padding = new Thickness(20, 4, 0, 0),
                () => box.FontWeight = FontWeights.Bold,
                () => box.FontStretch = FontStretches.Condensed,
                () => box.FontSize = 20,
                () => box.VerticalContentAlignment = VerticalAlignment.Center,
            })
            {
                change();
                await Capture.SettleAsync(window);
                RequireAtCaret(Attached, window, box);
                Require(((TextBlock)Label(window)!).FontStretch == box.FontStretch, "FontStretch が案内文に反映されていない");
                Require(box.ActualHeight == 60, $"TextBox の大きさが変わった（{box.ActualHeight}）");
            }
        });

        await ShowFluentAsync(Load(Attached, new SearchViewModel()), ClearAndCheckAsync);

        FrameworkElement longText = Load(Attached, new SearchViewModel());
        Placeholder.SetText(BoxOfLogical(longText), string.Concat(Enumerable.Repeat("Customer name ", 10)));
        await ShowAsync(longText, async () =>
        {
            BoxOfLogical(longText).Text = "x";
            await Capture.SettleAsync(Window.GetWindow(longText)!);
            BoxOfLogical(longText).Text = "";
            await Capture.SettleAsync(Window.GetWindow(longText)!);
            TextBlock label = Descendants(Window.GetWindow(longText)!).OfType<TextBlock>().Single(t => t.Text.StartsWith(PlaceholderText, StringComparison.Ordinal));
            Require(label.TextTrimming == TextTrimming.CharacterEllipsis && label.DesiredSize.Width < 220 && System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(label) is null,
                $"長いプレースホルダーの右端が切り取られている（{label.DesiredSize.Width}）");
        });

        FrameworkElement centered = Load(Attached, new SearchViewModel());
        BoxOfLogical(centered).TextAlignment = TextAlignment.Center;
        await ShowAsync(centered, () =>
        {
            Window window = Window.GetWindow(centered)!;
            TextBox box = BoxOf(window);
            double start = TextOrigin(Label(window)!, box, window).X - box.TransformToVisual(window).Transform(new Point()).X;
            Require(Math.Abs(start - box.ActualWidth / 2) < 3, $"中央揃えのときの開始位置が中央ではない（{start}）");
            return Task.CompletedTask;
        });
    }

    /// <summary>文字を入れて消した後も、記事の添付プロパティの案内文が文字の位置に出ることを確かめる。</summary>
    private static async Task ClearAndCheckAsync(Window window)
    {
        TextBox box = BoxOf(window);
        box.Text = "x";
        await Capture.SettleAsync(window);
        Require(Label(window) is null, "文字を入れてもプレースホルダーが残っている");
        box.Text = "";
        await Capture.SettleAsync(window);
        RequireAtCaret(Attached, window, box);
    }

    /// <summary>記事の添付プロパティの案内文が、1 文字目の入る位置に描かれているか。ほかの方法は対象にしない。</summary>
    private static void RequireAtCaret(Method method, Window window, TextBox box)
    {
        if (method != Attached)
        {
            return;
        }

        FrameworkElement label = Label(window) ?? throw new InvalidOperationException("プレースホルダーが出ていない。");
        Vector offset = TextOrigin(label, box, window) - box.TransformToVisual(window).Transform(box.GetRectFromCharacterIndex(0).TopLeft);
        Require(label.ActualWidth > 0 && offset.Length < 0.5, $"プレースホルダーが文字の位置からずれている（{offset}、幅 {label.ActualWidth}）");
    }

    /// <summary>表示する前の（ビジュアルツリーがまだ無い）内容から TextBox を取り出す。</summary>
    private static TextBox BoxOfLogical(FrameworkElement content) => ((Grid)content).Children.OfType<TextBox>().Single();

    private static FrameworkElement Load(Method method, SearchViewModel? viewModel)
    {
        var root = SceneContext.LoadXaml<Grid>(
            method.Xaml, ("local", "clr-namespace:ScreenshotCapture.Scenes.TextBoxPlaceholder;assembly=ScreenshotCapture"));
        if (viewModel is not null)
        {
            root.DataContext = viewModel;
        }

        root.Width = 220;
        root.Margin = new Thickness(24);
        return root;
    }

    /// <summary>DataContext を XAML の先頭で設定し、読み込みの途中で Keyword の文字が TextBox に入る形で読む。</summary>
    private static FrameworkElement LoadFilled(Method method)
    {
        const string rootTag = "<Grid>";
        string xaml = method.Xaml.Insert(method.Xaml.IndexOf(rootTag, StringComparison.Ordinal) + rootTag.Length,
            "<Grid.DataContext><local:SearchViewModel Keyword=\"Smith\" /></Grid.DataContext>");
        FrameworkElement content = Load(method with { Xaml = xaml }, viewModel: null);
        Require(content.DataContext is SearchViewModel { Keyword: "Smith" }, "DataContext が XAML のものではない");
        return content;
    }

    private static TextBox BoxOf(DependencyObject root) => Descendants(root).OfType<TextBox>().Single();

    /// <summary>表示されているプレースホルダー。Adorner はウィンドウの AdornerLayer にあるため、起点は木の根にする。</summary>
    private static FrameworkElement? Label(DependencyObject root) => Descendants(root).OfType<FrameworkElement>()
        .SingleOrDefault(e => e.IsVisible && e is TextBlock { Text: PlaceholderText } or TextBoxHelper.PlaceholderAdorner { IsVisible: true });

    /// <summary>プレースホルダーの文字の左上（ウィンドウ座標）。サンプルの Adorner は OnRender で描くので、描いた字形から求める。</summary>
    private static Point TextOrigin(FrameworkElement label, TextBox box, Window window)
    {
        Point local = default;
        if (label is TextBoxHelper.PlaceholderAdorner)
        {
            Point baseline = Glyphs(VisualTreeHelper.GetDrawing(label)).First().GlyphRun.BaselineOrigin;
            local = new Point(baseline.X, baseline.Y - box.FontSize * box.FontFamily.Baseline);
        }

        return label.TransformToVisual(window).Transform(local);
    }

    private static IEnumerable<GlyphRunDrawing> Glyphs(Drawing drawing) => drawing switch
    {
        GlyphRunDrawing glyphs => [glyphs],
        DrawingGroup group => group.Children.SelectMany(Glyphs),
        _ => [],
    };

    private static async Task<List<IReadOnlyList<Loc>>> ImeAsync(SceneContext context)
    {
        var rows = new List<IReadOnlyList<Loc>>();
        foreach (Method method in new[] { OverlayByViewModel, OverlayByText, Template, Attached, Learn })
        {
            var viewModel = new SearchViewModel();
            FrameworkElement content = Load(method, viewModel);
            await ShowAsync(content, async () =>
            {
                Window window = await FrontCenteredAsync(content);
                window.Title = "Placeholder";
                TextBox box = BoxOf(window);
                await FocusAsync(box);
                Require(Label(window) is not null, "空のときにプレースホルダーが出ていない");

                InputMethod input = InputMethod.Current;
                InputMethodState oldState = input.ImeState;
                ImeConversionModeValues oldMode = input.ImeConversionMode;
                try
                {
                    input.ImeState = InputMethodState.On;
                    input.ImeConversionMode = ImeConversionModeValues.Native | ImeConversionModeValues.FullShape | ImeConversionModeValues.Roman;
                    await Capture.SettleAsync(window);

                    await RealKeyboard.PressAsync(window, VkK);
                    await RealKeyboard.PressAsync(window, VkA);
                    await Capture.SettleAsync(window);
                    Require(box.Text == "か", $"変換中の文字が想定と違う（Text = \"{box.Text}\"）");
                    string text = box.Text;
                    string? keyword = viewModel.Keyword;
                    bool composing = Label(window) is not null;
                    if (method == OverlayByViewModel)
                    {
                        await context.SaveShownWindowAsync(window, "placeholder-ime-overlap.png");
                    }

                    for (int i = 0; i < 3 && box.Text.Length > 0; i++)
                    {
                        await RealKeyboard.PressAsync(window, VkEscape);
                    }

                    await Capture.SettleAsync(window);
                    Require(box.Text.Length == 0, $"Esc で変換を取り消せていない（Text = \"{box.Text}\"）");
                    bool cancelled = Label(window) is not null;
                    RequireAtCaret(method, window, box);

                    await RealKeyboard.PressAsync(window, VkK);
                    await RealKeyboard.PressAsync(window, VkA);
                    await RealKeyboard.PressAsync(window, VkEnter);
                    await Capture.SettleAsync(window);
                    Require(viewModel.Keyword == "か", $"確定した文字がソースに届いていない（Keyword = \"{viewModel.Keyword}\"）");
                    bool committed = Label(window) is not null;

                    viewModel.Keyword = null;
                    await Capture.SettleAsync(window);
                    Require(box.Text.Length == 0, "Keyword を null にしても TextBox が空にならない");
                    bool whenNull = Label(window) is not null;
                    RequireAtCaret(method, window, box);

                    rows.Add([method.Name, $"\"{text}\"", $"\"{keyword}\"", Shown(composing), Shown(cancelled), Shown(committed), Shown(whenNull)]);
                }
                finally
                {
                    input.ImeConversionMode = oldMode;
                    input.ImeState = oldState;
                }
            }, activate: true);
        }

        return rows;
    }

    private static async Task<List<IReadOnlyList<Loc>>> AppearanceAsync()
    {
        var rows = new List<IReadOnlyList<Loc>>();
        foreach (Method method in new[] { OverlayByText, OverlayHitTestable, Template, Attached, Learn })
        {
            string standard = await OffsetAsync(method, fluent: false);
            string fluent = await OffsetAsync(method, fluent: true);
            bool borderChanges = false;
            bool clicked = false;
            bool clearButton = false;

            FrameworkElement content = Load(method, new SearchViewModel());
            var other = new Button { Content = "Other", Margin = new Thickness(24, 0, 24, 24) };
            var panel = new StackPanel { Children = { content, other } };
            await ShowAsync(panel, async () =>
            {
                Window window = await FrontCenteredAsync(panel);
                TextBox box = BoxOf(window);
                await FocusAsync(other);
                Border border = Descendants(box).OfType<Border>().First();
                Color before = ((SolidColorBrush)border.BorderBrush).Color;
                Point onText = Label(window) is { } label ? TextOrigin(label, box, window) : throw new InvalidOperationException("プレースホルダーが出ていない。");
                Point origin = box.TransformToVisual(window).Transform(new Point());
                await RealMouse.MoveToAsync(box, new Point(onText.X - origin.X + 20, box.ActualHeight / 2), window);
                await RealMouse.LeftDownAsync(window);
                await RealMouse.LeftUpAsync(window);
                clicked = box.IsKeyboardFocused;
                await FocusAsync(box);
                await RealMouse.MoveToAsync(other, null, window);
                await Task.Delay(500);
                borderChanges = ((SolidColorBrush)border.BorderBrush).Color != before;
            }, activate: true);

            FrameworkElement fluentContent = Load(method, new SearchViewModel());
            await ShowFluentAsync(fluentContent, window =>
            {
                TextBox box = BoxOf(window);
                clearButton = box.Template.FindName("DeleteButton", box) is not null;
                return Task.CompletedTask;
            });

            rows.Add([method.Name, standard, fluent, YesNo(borderChanges), clearButton ? T("present", "ある") : T("absent", "無い"), YesNo(clicked)]);
        }

        return rows;
    }

    /// <summary>プレースホルダーの左上と、同じ TextBox に文字を入れたときの 1 文字目の左上の差（x, y）。</summary>
    private static async Task<string> OffsetAsync(Method method, bool fluent)
    {
        string result = "";
        FrameworkElement content = Load(method, new SearchViewModel());
        async Task Measure(Window window)
        {
            TextBox box = BoxOf(window);
            FrameworkElement label = Label(window) ?? throw new InvalidOperationException("プレースホルダーが出ていない。");
            Point shown = TextOrigin(label, box, window);
            box.Text = PlaceholderText;
            await Capture.SettleAsync(window);
            Point typed = box.TransformToVisual(window).Transform(box.GetRectFromCharacterIndex(0).TopLeft);
            result = $"({D(Math.Round(shown.X - typed.X, 2))}, {D(Math.Round(shown.Y - typed.Y, 2))})";
        }

        if (fluent)
        {
            await ShowFluentAsync(content, Measure);
        }
        else
        {
            await ShowAsync(content, () => Measure(Window.GetWindow(content)!));
        }

        return result;
    }

    private static async Task ShowFluentAsync(FrameworkElement content, Func<Window, Task> act)
    {
#pragma warning disable WPF0001 // ThemeMode は実験的 API として公開されている。
        var window = new Window { Content = content, SizeToContent = SizeToContent.WidthAndHeight, ThemeMode = ThemeMode.Light };
#pragma warning restore WPF0001
        try
        {
            await Capture.ShowAndSettleAsync(window);
            await act(window);
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task<List<IReadOnlyList<Loc>>> PlacementAsync()
    {
        var rows = new List<IReadOnlyList<Loc>>();
        foreach (Method method in Main)
        {
            bool collapsed = false;
            FrameworkElement content = Load(method, new SearchViewModel());
            await ShowAsync(content, async () =>
            {
                Window window = Window.GetWindow(content)!;
                BoxOf(window).Visibility = Visibility.Collapsed;
                await Capture.SettleAsync(window);
                collapsed = Label(window) is not null;
            });

            bool covered = await CoveredAsync(method, decorated: false);
            bool coveredDecorated = await CoveredAsync(method, decorated: true);
            bool popup = await InPopupAsync(method);

            bool returned = false;
            var tabs = new TabControl
            {
                Items =
                {
                    new TabItem { Header = "A", Content = Load(method, new SearchViewModel()) },
                    new TabItem { Header = "B", Content = new TextBlock { Text = "other" } },
                },
            };
            await ShowAsync(tabs, async () =>
            {
                Window window = Window.GetWindow(tabs)!;
                Require(Label(window) is not null, "タブの中でプレースホルダーが出ていない");
                tabs.SelectedIndex = 1;
                await Capture.SettleAsync(window);
                Require(Label(window) is null, "別のタブでもプレースホルダーが残っている");
                tabs.SelectedIndex = 0;
                await Capture.SettleAsync(window);
                returned = Label(window) is not null;
                RequireAtCaret(method, window, BoxOf(window));
            });

            bool prefilled = false;
            FrameworkElement filled = LoadFilled(method);
            await ShowAsync(filled, () =>
            {
                Window window = Window.GetWindow(filled)!;
                Require(BoxOf(window).Text == "Smith", "初期値が TextBox に入っていない");
                prefilled = Label(window) is not null;
                return Task.CompletedTask;
            });

            rows.Add([method.Name, Shown(collapsed), Through(covered), Through(coveredDecorated), Shown(popup), Shown(returned), Shown(prefilled)]);
        }

        return rows;
    }

    private static Loc Through(bool visible) => visible ? T("drawn over the panel", "パネルの上に出る") : T("hidden", "非表示");

    /// <summary>白い不透明なパネルを上に重ね、描画した結果のパネルの範囲に白以外の画素が残るか。</summary>
    private static async Task<bool> CoveredAsync(Method method, bool decorated)
    {
        bool visible = false;
        var cover = new Border { Background = Brushes.White };
        FrameworkElement content = Load(method, new SearchViewModel());
        UIElement page = decorated ? new System.Windows.Documents.AdornerDecorator { Child = content } : content;
        var host = new Grid { Children = { page, cover } };
        await ShowAsync(host, async () =>
        {
            Window window = Window.GetWindow(host)!;
            await Capture.SettleAsync(window);
            var root = (FrameworkElement)VisualTreeHelper.GetChild(window, 0);
            var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            Rect area = Bounds(cover, root);
            int left = (int)area.X + 2, top = (int)area.Y + 2, width = (int)area.Width - 4, height = (int)area.Height - 4;
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(new Int32Rect(left, top, width, height), pixels, width * 4, 0);
            visible = pixels.Any(p => p != 0xFF);
        });
        return visible;
    }

    private static async Task<bool> InPopupAsync(Method method)
    {
        bool shown = false;
        var owner = new Button { Content = "Open", Width = 200 };
        FrameworkElement child = Load(method, new SearchViewModel());
        var popup = new Popup { PlacementTarget = owner, Child = child, StaysOpen = true };
        await ShowAsync(owner, async () =>
        {
            Window window = Window.GetWindow(owner)!;
            popup.IsOpen = true;
            await Capture.SettleAsync(window);
            Require(BoxOf(child).IsVisible, "Popup の中の TextBox が表示されていない");

            // AdornerLayer は Child の外側（PopupRoot の中）にあるため、Child ではなく Popup の木の根から探す。
            shown = Label(PresentationSource.FromVisual(child)!.RootVisual) is not null;
            popup.IsOpen = false;
        });
        return shown;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
