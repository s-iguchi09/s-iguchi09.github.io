using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using ScreenshotCapture.Scenes;
using ScreenshotCapture.Scenes.BookA;

namespace ScreenshotCapture;

/// <summary>
/// 記事に載せるスクリーンショットを、実際に WPF アプリを起動して取得するツール。
/// 出力先は各シーンの <see cref="IScene.ImageDirectory"/>（既定は <c>images/articles/&lt;slug&gt;/</c>）である。
///
/// 使い方:
///   dotnet run --project tools/screenshot-capture              … 全シーンを取得する
///   dotnet run --project tools/screenshot-capture -- &lt;slug&gt;   … 指定した slug のみ取得する
/// </summary>
internal static class Program
{
    /// <summary>取得対象のシーン。記事を追加したらここへ登録する。</summary>
    private static readonly IScene[] AllScenes =
    [
        new LabelUnderscoreScene(),
        new MessageBoxSampleCreatorScene(),
        new FluentClearButtonScene(),
        new DataGridSortingScene(),
        new DataGridSortResetScene(),
        new DataGridEditingTemplateScene(),
        new BindingStringFormatScene(),
        new UpdateSourceTriggerScene(),
        new SelectableReadOnlyTextScene(),
        new ScrollViewerNotScrollingScene(),
        new DatePickerFormatScene(),
        new LabelVsTextBlockScene(),
        new ListBoxSelectionSyncScene(),
        new ComboBoxItemsSourceScene(),
        new FluentSystemColorsScene(),
        new FluentCustomStyleScene(),
        new RelayCommandCanExecuteScene(),
        new MvvmLibraryCommandRequeryScene(),
        new ObservableValidatorStartupScene(),
        new AsyncRelayCommandExceptionScene(),
        new BindingNonInpcLeakScene(),
        new StaticVsDynamicResourceScene(),
        new StyleTriggerLocalValueScene(),
        new TrayContextMenuScene(),
        new DataTemplateParentBindingScene(),
        new DataGridColumnBindingScene(),
        new TreeViewSelectItemScene(),
        new ValidationErrorNotDisplayedScene(),
        new UserControlDependencyPropertyScene(),
        new RadioButtonEnumBindingScene(),
        new NaturalSortScene(),
        new InputLimitsFromCodeScene(),
        new VirtualizationLostConditionsScene(),
        new BindingModeOmittedScene(),
        new DataGridEditNotCommittedScene(),
        new KeyBindingFocusScene(),
        new CollectionViewFilterRefreshScene(),
        new LinqBackportNet5Scene(),
        new LinqBackportNet6Scene(),
        new LinqBackportNet7Scene(),
        new LinqBackportNet8Scene(),
        new LinqBackportNet9Scene(),
        new LinqBackportNet10Scene(),
        new CSharpFrameworkMatrixScene(),
        new BitmapImageFileLockScene(),
        new ShutdownLifetimeScene(),
        new CollectionCrossThreadScene(),
        new BindingErrorTraceScene(),
        new UpdateSourcePitfallScene(),
        new ExtensionReceiverMatrixScene(),
        new FluentThemeModeSwitchScene(),
        new UnhandledExceptionRoutesScene(),
        new TaskResultDeadlockScene(),
        new WindowClosingAsyncScene(),
        new PasswordBoxBindingScene(),
        new MvvmDialogServiceScene(),
        new MasterDetailEditCancelScene(),
        new DataGridRowDoubleClickScene(),
        new ValueConverterScene(),
        new LoginStartupExitScene(),
        new UnsavedChangesScene(),
        new PanelLayoutSizeScene(),
        new NestedScrollViewerWheelScene(),
        new TextBoxPlaceholderScene(),

        // コントロール別デモページ（apps/wpf-standard-control-demo/）の記述の検証。
        new GridDemoScene(),
        new GridSplitterDemoScene(),
        new SliderDemoScene(),
        new TabItemDemoScene(),
        new DatePickerDemoScene(),
        new TextBoxDemoScene(),
        new ListBoxDemoScene(),
        new PasswordBoxDemoScene(),
        new TreeViewDemoScene(),
        new DataGridDemoScene(),
        new CheckBoxDemoScene(),
        new ToolBarDemoScene(),
        new ToggleButtonDemoScene(),
        new ButtonDemoScene(),
        new RepeatButtonDemoScene(),
        new RadioButtonDemoScene(),
        new ProgressBarDemoScene(),
        new ScrollViewerDemoScene(),
        new PopupDemoScene(),
        new ExpanderDemoScene(),
        new GroupBoxDemoScene(),
        new StackPanelDemoScene(),
        new WrapPanelDemoScene(),
        new DockPanelDemoScene(),
        new CanvasDemoScene(),
        new UniformGridDemoScene(),
        new ViewboxDemoScene(),
        new LabelDemoScene(),
        new TextBlockDemoScene(),
        new ToolTipDemoScene(),
        new TabControlDemoScene(),
        new ComboBoxDemoScene(),
        new MenuDemoScene(),
        new ImageDemoScene(),
        new InkCanvasDemoScene(),
        new ListViewDemoScene(),

        // 本の付録サンプル（samples/book-a/）が、記事の実測と同じ結果になることの検証。
        new BookACh01BindingModeOmittedScene(),
        new BookACh02InputLimitsScene(),
        new BookACh03DataGridCommitOnSaveScene(),
        new BookACh04CanExecuteScene(),
        new BookACh05ValidationScene(),
        new BookACh06StyleTriggerScene(),
        new BookACh07DataTemplateParentScene(),
        new BookACh08UserControlScene(),
        new BookACh09StaticResourceScene(),
        new BookACh10UnhandledExceptionScene(),
        new BookACh11TaskResultScene(),
        new BookACh12ProcessNotExitingScene(),
        new BookALibrariesScene(),
    ];

    [STAThread]
    private static int Main(string[] args)
    {
        // 付録サンプルの検証で、固まる・終わらない挙動を子プロセスで測るときの入口（Scenes/BookA/BookAChildProcess.cs）。
        if (args.Length == 2 && args[0] == BookAChildProcess.Flag)
        {
            return BookAChildProcess.Run(args[1]);
        }

        int exitCode = 0;

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            try
            {
                await RunAsync(args);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                exitCode = 1;
            }
            finally
            {
                app.Shutdown();
            }
        };

        app.Run();
        return exitCode;
    }

    private static async Task RunAsync(string[] args)
    {
        string repositoryRoot = FindRepositoryRoot();

        // 知らない slug が 1 つでもあれば、どのシーンも動かさずに失敗にする（取っていない図や測っていない検証を、取ったと見誤らないため）。
        var unknown = args.Where(arg => !AllScenes.Any(scene => string.Equals(scene.Slug, arg, StringComparison.OrdinalIgnoreCase))).ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidOperationException(
                $"登録されていない slug: {string.Join(", ", unknown)}。登録済み slug: {string.Join(", ", AllScenes.Select(s => s.Slug))}");
        }

        IEnumerable<IScene> scenes = args.Length == 0
            ? AllScenes
            : AllScenes.Where(scene => args.Contains(scene.Slug, StringComparer.OrdinalIgnoreCase));

        var targets = scenes.ToList();
        if (targets.Count == 0)
        {
            throw new InvalidOperationException(
                $"該当するシーンが無い。登録済み slug: {string.Join(", ", AllScenes.Select(s => s.Slug))}");
        }

        foreach (IScene scene in targets)
        {
            string outputDirectory = Path.Combine(repositoryRoot, scene.ImageDirectory);
            Directory.CreateDirectory(outputDirectory);

            // Markdown の表は _includes/tables/ の下に、images/ 以下と同じ階層で置く。
            string imageRelative = Path.GetRelativePath("images", scene.ImageDirectory);
            if (imageRelative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(imageRelative))
            {
                throw new InvalidOperationException($"ImageDirectory が images/ の下に無い: {scene.ImageDirectory}");
            }

            string tableDirectory = Path.Combine(repositoryRoot, "_includes", "tables", imageRelative);
            var context = new SceneContext(scene.Slug, outputDirectory, tableDirectory);
            await scene.CaptureAsync(context);

            foreach (string file in context.SavedFiles.Concat(context.SavedTables))
            {
                Console.WriteLine(Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/'));
            }

            string? record = WriteVerificationRecord(repositoryRoot, scene, context);
            if (record is not null)
            {
                Console.WriteLine(Path.GetRelativePath(repositoryRoot, record).Replace('\\', '/'));
            }
        }
    }

    /// <summary>
    /// シーンが宣言した検証内容を <c>docs/verification/&lt;slug&gt;.yml</c> へ書き出す。
    ///
    /// 手で書かず実行のたびに更新することで、「その記事が実測で確かめられているか」を
    /// 記事の書式から推測せずに判定できる。<c>docs</c> は <c>_config.yml</c> の
    /// <c>exclude</c> に入っているため、サイトには出力されない。
    /// 何も検証していないシーン（図を描くだけ）は記録を作らない。
    /// 以前に記録があってシーンから Verifies が消えた場合は、その記録を削除する。
    /// 残しておくと、未検証の記事を検証済みとして数えてしまうためである。
    /// </summary>
    private static string? WriteVerificationRecord(string repositoryRoot, IScene scene, SceneContext context)
    {
        string directory = Path.Combine(repositoryRoot, "docs", "verification");
        string path = Path.Combine(directory, scene.Slug + ".yml");

        IReadOnlyList<string> claims = scene.Verifies;
        if (claims.Count == 0)
        {
            // 何も検証しなくなったシーンの記録は消す。
            // 残しておくと、未検証の記事を検証済みとして数えてしまう。
            if (File.Exists(path))
            {
                File.Delete(path);
                Console.WriteLine(
                    "removed " + Path.GetRelativePath(repositoryRoot, path).Replace('\\', '/'));
            }

            return null;
        }

        Directory.CreateDirectory(directory);

        var builder = new StringBuilder();
        builder.AppendLine("# tools/screenshot-capture が実行時に自動生成する。手で編集しない。");
        builder.AppendLine("# 再生成: dotnet run --project tools/screenshot-capture -c Release -- " + scene.Slug);
        builder.AppendLine($"slug: {Yaml(scene.Slug)}");
        builder.AppendLine($"scene: {Yaml(scene.GetType().Name)}");
        builder.AppendLine("environment:");
        builder.AppendLine($"  runtime: {Yaml(RuntimeInformation.FrameworkDescription)}");
        builder.AppendLine($"  os: {Yaml(RuntimeInformation.OSDescription)}");
        builder.AppendLine("verifies:");
        foreach (string claim in claims)
        {
            builder.AppendLine($"  - {Yaml(claim)}");
        }

        builder.AppendLine("images:");
        foreach (string file in context.SavedFiles)
        {
            builder.AppendLine($"  - {Yaml(Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/'))}");
        }

        // 表を書き出したシーンだけ、記事に include する Markdown の表を記録する。
        if (context.SavedTables.Count > 0)
        {
            builder.AppendLine("tables:");
            foreach (string file in context.SavedTables)
            {
                builder.AppendLine($"  - {Yaml(Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/'))}");
            }
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(false));
        return path;
    }

    /// <summary>YAML のスカラーとして安全な形に引用する。</summary>
    private static string Yaml(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>
    /// 実行ディレクトリから上位をたどり、<c>_config.yml</c> のあるリポジトリルートを探す。
    /// </summary>
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "_config.yml")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("_config.yml が見つからず、リポジトリルートを特定できない。");
    }
}
