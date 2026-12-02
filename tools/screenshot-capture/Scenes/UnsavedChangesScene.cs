using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ScreenshotCapture.Scenes.UnsavedChanges;
using static ScreenshotCapture.Scenes.DemoProbe;

namespace ScreenshotCapture.Scenes;

/// <summary>
/// 記事「WPF で保存していない変更を検出して閉じる前に確認する」の計測。
///
/// 1. IsDirty の実装（フラグ方式 2 通りと、保存時の値と比べる方式）に同じ操作をして、判定を読む。
/// 2. 記事と同じ XAML のウィンドウ（詳細の TextBox と DataGrid）に入力したまま、× ボタンと同じ WM_SYSCOMMAND（SC_CLOSE）、
///    SendInput で送る Alt+F4、同じアプリの別のウィンドウをアクティブにしてからの SC_CLOSE のいずれかで閉じる。
///    バインドに UpdateSourceTrigger（PropertyChanged・Explicit）を書いたケースも測る。
///    ClosingGuard が判定した時点のビューモデルの値と IsDirty、確認の回数、閉じたかを読む。
///    確認ダイアログは偽物で、回数を数えて「破棄しない」（false）を返す。
/// 文字の入力は <see cref="DemoProbe.TypeInto"/>（InputManager 経由）で行う。
/// </summary>
internal sealed class UnsavedChangesScene : IScene
{
    private const string LocalNamespace = "clr-namespace:ScreenshotCapture.Scenes.UnsavedChanges;assembly=ScreenshotCapture";

    private const int WmSysCommand = 0x0112;
    private const int ScClose = 0xF060;
    private const ushort VkF4 = 0x73;
    private const ushort VkMenu = 0x12;

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    public string Slug => "wpf-unsaved-changes-isdirty-close-confirm";

    public IReadOnlyList<string> Verifies =>
    [
        "フラグ方式（CollectionChanged と、読み込んだ行の PropertyChanged で立てる）は 3 行を読み込んだだけで IsDirty が True になり、読み込み後に false に戻す版と、保存時の値と比べる方式は False であること",
        "フラグ方式は 2 通りとも、名前を変えて元に戻しても True のままで、保存時の値と比べる方式は False に戻ること",
        "フラグ方式は 2 通りとも、行を追加して保存した後に追加した行の名前を変えても False のままで、保存時の値と比べる方式は True になること",
        "名前の変更・行の追加・行の削除・先頭の行を末尾へ移す Move・保存した後の読み込んだ行の変更では、3 つの実装とも True になること",
        "既定のバインドの詳細の TextBox、または DataGrid の編集中のセルに入力したまま、WM_SYSCOMMAND（SC_CLOSE）か SendInput で送る Alt+F4 で閉じると、ClosingGuard の判定の時点でビューモデルの Name は元の値で IsDirty は False であり、確認は出ずにウィンドウが閉じること。Closing の発生時のキーボードフォーカスは、入力した TextBox（詳細の TextBox、または DataGrid のセルの TextBox）のままであること",
        "詳細の TextBox のバインドを UpdateSourceTrigger=PropertyChanged にすると、SC_CLOSE で閉じた判定の時点で入力がビューモデルに届いて IsDirty が True になり、確認が 1 回出て、破棄しないを選ぶとウィンドウが開いたまま残ること",
        "判定の前に PendingEdits.Commit を呼ぶと、既定のバインドの詳細の TextBox と DataGrid の編集中のセルのどちらの入力も、SC_CLOSE と Alt+F4 のどちらで閉じても判定の時点でビューモデルに届き、IsDirty が True になって確認が 1 回出ること",
        "何も入力せずに閉じると、PendingEdits.Commit の有無によらず IsDirty は False で、確認は出ずにウィンドウが閉じること",
        "DataGrid の Name 列のバインドに UpdateSourceTrigger=PropertyChanged を書くと、セルの編集中のまま SC_CLOSE で閉じても判定の時点で入力がビューモデルに届き、確認が 1 回出ること",
        "同じアプリの別のウィンドウをアクティブにしてから SC_CLOSE を送ると、Closing の発生時のキーボードフォーカスは別のウィンドウにあり、PendingEdits.Commit が無ければ既定のバインドの詳細の TextBox と DataGrid の編集中のセルのどちらの入力も届かずに確認なしで閉じ、PendingEdits.Commit（論理フォーカスで TextBox を探し、DataGrid は CommitEdit で確定する）があればどちらの入力も届いて確認が 1 回出ること",
        "DataGrid の無いウィンドウで、int のプロパティに既定のバインド（ValidatesOnExceptions も ValidationRule も無い）で結んだ TextBox に、変換できない文字 abc を入れたまま、閉じる操作はせずに PendingEdits.Commit を呼ぶと、ソースの値は元のまま変わらず、Validation.GetHasError は呼ぶ前の False から、Commit から戻った直後（待たずに読んだ時点）で True になり、Commit は true を返すこと",
        "詳細の TextBox のバインドを UpdateSourceTrigger=Explicit にしても、判定の前に PendingEdits.Commit を呼べば SC_CLOSE で閉じた判定の時点で入力がビューモデルに届き、確認が 1 回出ること",
    ];

    public async Task CaptureAsync(SceneContext context)
    {
        await context.SaveTableAsync(
            "IsDirty after each operation (3 rows loaded)",
            [
                T("operation", "操作"),
                T("flag", "フラグ"),
                T("flag, reset to false after loading", "フラグ（読み込み後に false に戻す）"),
                T("compare with saved values", "保存時の値と比べる"),
            ],
            DirtyCases(),
            "isdirty-by-implementation.svg");

        await context.SaveTableAsync(
            "What the closing check saw when the window was closed with input pending",
            [
                T("where the input was typed", "入力した場所"),
                T("closed by", "閉じ方"),
                T("PendingEdits.Commit before the check", "判定の前の PendingEdits.Commit"),
                T("Name in the view model at the check", "判定時のビューモデルの Name"),
                T("IsDirty at the check", "判定時の IsDirty"),
                T("keyboard focus when Closing was raised", "Closing 発生時のキーボードフォーカス"),
                T("confirmations", "確認の回数"),
                T("window", "ウィンドウ"),
            ],
            await CloseCasesAsync(context),
            "close-with-pending-input.svg");

        await MeasureConversionFailureAsync();
    }

    // ---------------------------------------------------------------- 変換できない入力

    /// <summary>int のプロパティに既定のバインドで結んだ TextBox。</summary>
    private const string CountXaml = """
        <Window Title="Count" Width="240" Height="120">
          <TextBox x:Name="countBox" Text="{Binding Count}" Margin="8" VerticalAlignment="Top" />
        </Window>
        """;

    private sealed class CountHolder : ObservableObject
    {
        private int _count = 3;

        public int Count
        {
            get => _count;
            set => SetProperty(ref _count, value);
        }
    }

    /// <summary>
    /// int のプロパティに既定のバインド（ValidatesOnExceptions も ValidationRule も無い）で結んだ TextBox に
    /// 変換できない文字を入れたまま PendingEdits.Commit を呼び、ソースの値・Validation.GetHasError・戻り値を読む。
    /// 記事の注意点の主張と違えば例外で止める。
    /// </summary>
    private static async Task MeasureConversionFailureAsync()
    {
        var holder = new CountHolder();
        var window = SceneContext.LoadXaml<Window>(CountXaml);
        window.DataContext = holder;
        var box = (TextBox)window.FindName("countBox");
        try
        {
            await Capture.ShowAndSettleAsync(window);
            await FocusAsync(box);
            box.SelectAll();
            TypeInto(box, "abc");
            await Capture.SettleAsync(window, 100);

            // Commit が UpdateSource を呼ぶ相手（論理フォーカス）がこの TextBox であることを確かめる。
            bool focused = ReferenceEquals(FocusManager.GetFocusedElement(window), box);
            bool hasErrorBefore = Validation.GetHasError(box);
            bool committed = PendingEdits.Commit(window);
            // Commit に足す判定は Commit の中で同期に読むので、待たずに読んだ値も確かめる。
            bool hasErrorSync = Validation.GetHasError(box);
            await Capture.SettleAsync(window, 100);
            bool hasErrorAfter = Validation.GetHasError(box);

            Console.WriteLine($"  変換できない入力: Focused={focused} Text=\"{box.Text}\" Count={holder.Count} HasError(前)={hasErrorBefore} HasError(直後)={hasErrorSync} HasError(後)={hasErrorAfter} Commit={committed}");
            if (!focused || box.Text != "abc" || holder.Count != 3 || hasErrorBefore || !hasErrorSync || !hasErrorAfter || !committed)
            {
                throw new InvalidOperationException("変換できない入力の計測結果が記事の注意点と違う。");
            }
        }
        finally
        {
            window.Close();
        }
    }

    // ---------------------------------------------------------------- 実装ごとの IsDirty

    private static readonly CustomerState[] Loaded =
    [
        new("Sato", "sato@example.com"),
        new("Suzuki", "suzuki@example.com"),
        new("Takahashi", "takahashi@example.com"),
    ];

    /// <summary>3 つの実装に共通の操作。行の一覧と保存の処理を受け取る。</summary>
    private sealed record Operation(Loc Label, Action<IList<Customer>, Action> Act);

    private static readonly Operation[] Operations =
    [
        new(T("load only", "読み込んだだけ"), (_, _) => { }),
        new(T("change a name", "名前を変える"), (c, _) => c[0].Name = "Tanaka"),
        new(T("change a name, then change it back", "名前を変えて元に戻す"), (c, _) =>
        {
            c[0].Name = "Tanaka";
            c[0].Name = "Sato";
        }),
        new(T("add a row", "行を追加する"), (c, _) => c.Add(new Customer { Name = "Ito", Email = "ito@example.com" })),
        new(T("remove a row", "行を削除する"), (c, _) => c.RemoveAt(2)),
        new(T("move the first row to the end", "先頭の行を末尾へ移す"), (c, _) => ((ObservableCollection<Customer>)c).Move(0, 2)),
        new(T("save, then change a loaded row", "保存した後、読み込んだ行の名前を変える"), (c, save) =>
        {
            save();
            c[0].Name = "Tanaka";
        }),
        new(T("add a row and save, then change the added row", "行を追加して保存した後、追加した行の名前を変える"), (c, save) =>
        {
            var added = new Customer { Name = "Ito", Email = "ito@example.com" };
            c.Add(added);
            save();
            added.Name = "Watanabe";
        }),
    ];

    private static List<IReadOnlyList<Loc>> DirtyCases()
    {
        var rows = new List<IReadOnlyList<Loc>>();
        foreach (Operation operation in Operations)
        {
            var flag = new FlagLedgerViewModel();
            flag.Load(Loaded);
            operation.Act(flag.Customers, flag.Save);

            var flagReset = new FlagLedgerViewModel(resetAfterLoad: true);
            flagReset.Load(Loaded);
            operation.Act(flagReset.Customers, flagReset.Save);

            var snapshot = new CustomerLedgerViewModel(new CountingDialog());
            snapshot.Load(Loaded);
            operation.Act(snapshot.Customers, snapshot.Save);

            rows.Add([operation.Label, Bool(flag.IsDirty), Bool(flagReset.IsDirty), Bool(snapshot.IsDirty)]);
        }

        return rows;
    }

    // ---------------------------------------------------------------- 入力を残したまま閉じる

    private enum Input
    {
        None,
        DetailTextBox,
        DataGridCell,
    }

    private enum CloseBy
    {
        SysClose,
        AltF4,
        /// <summary>同じアプリの別の WPF ウィンドウをアクティブにしてから SC_CLOSE を送る（非アクティブのまま閉じる）。</summary>
        InactiveSysClose,
    }

    /// <summary>記事に載せる XAML。{0} に詳細の TextBox の、{1} に DataGrid の Name 列のバインドの追加の設定が入る（記事のものはどちらも空）。</summary>
    private const string WindowXaml = """
        <Window Title="Customers" Width="420" Height="220"
                local:ClosingGuard.IsEnabled="True">
          <DockPanel Margin="8">
            <DockPanel DockPanel.Dock="Top" Margin="0,0,0,8">
              <TextBlock Text="Name" Width="50" VerticalAlignment="Center" />
              <TextBox x:Name="nameBox" Text="{{Binding SelectedCustomer.Name{0}}}" />
            </DockPanel>
            <DataGrid x:Name="grid" ItemsSource="{{Binding Customers}}"
                      SelectedItem="{{Binding SelectedCustomer}}"
                      AutoGenerateColumns="False" CanUserAddRows="False">
              <DataGrid.Columns>
                <DataGridTextColumn Header="Name" Binding="{{Binding Name{1}}}" Width="*" />
                <DataGridTextColumn Header="Email" Binding="{{Binding Email}}" Width="2*" />
              </DataGrid.Columns>
            </DataGrid>
          </DockPanel>
        </Window>
        """;

    private static async Task<List<IReadOnlyList<Loc>>> CloseCasesAsync(SceneContext context)
    {
        var rows = new List<IReadOnlyList<Loc>>();
        (Input Input, string Trigger, CloseBy CloseBy, bool Commit, bool Shoot)[] cases =
        [
            (Input.None, "", CloseBy.SysClose, false, false),
            (Input.DetailTextBox, "", CloseBy.SysClose, false, false),
            (Input.DetailTextBox, "", CloseBy.AltF4, false, false),
            (Input.DetailTextBox, ", UpdateSourceTrigger=PropertyChanged", CloseBy.SysClose, false, false),
            (Input.DataGridCell, "", CloseBy.SysClose, false, true),
            (Input.DataGridCell, ", UpdateSourceTrigger=PropertyChanged", CloseBy.SysClose, false, false),
            (Input.DataGridCell, "", CloseBy.AltF4, false, false),
            (Input.None, "", CloseBy.SysClose, true, false),
            (Input.DetailTextBox, "", CloseBy.SysClose, true, false),
            (Input.DetailTextBox, "", CloseBy.AltF4, true, false),
            (Input.DataGridCell, "", CloseBy.SysClose, true, false),
            (Input.DataGridCell, "", CloseBy.AltF4, true, false),
            (Input.DetailTextBox, "", CloseBy.InactiveSysClose, false, false),
            (Input.DetailTextBox, "", CloseBy.InactiveSysClose, true, false),
            (Input.DataGridCell, "", CloseBy.InactiveSysClose, false, false),
            (Input.DataGridCell, "", CloseBy.InactiveSysClose, true, false),
            (Input.DetailTextBox, ", UpdateSourceTrigger=Explicit", CloseBy.SysClose, true, false),
        ];

        try
        {
            foreach (var c in cases)
            {
                rows.Add(await CloseCaseAsync(context, c.Input, c.Trigger, c.CloseBy, c.Commit, c.Shoot));
            }
        }
        finally
        {
            ClosingGuard.CommitBeforeCheck = true;
        }

        return rows;
    }

    private static async Task<IReadOnlyList<Loc>> CloseCaseAsync(
        SceneContext context, Input input, string trigger, CloseBy closeBy, bool commit, bool shoot)
    {
        ClosingGuard.CommitBeforeCheck = commit;
        var dialog = new CountingDialog();
        var viewModel = new CustomerLedgerViewModel(dialog);
        viewModel.Load(Loaded);
        Customer first = viewModel.Customers[0];

        var window = SceneContext.LoadXaml<Window>(string.Format(WindowXaml, input == Input.DetailTextBox ? trigger : "", input == Input.DataGridCell ? trigger : ""), ("local", LocalNamespace));
        window.DataContext = viewModel;
        var nameBox = (TextBox)window.FindName("nameBox");
        var grid = (DataGrid)window.FindName("grid");

        string? nameAtCheck = null;
        bool? dirtyAtCheck = null;
        Loc focusAtClosing = "";
        bool closed = false;
        Window? otherWindow = null;
        // 閉じる操作が届いた時点（ClosingGuard の確定より前）のキーボードフォーカスを読むため、
        // ClosingGuard の購読をいったん外し、このハンドラーを先に購読してから付け直す。
        ClosingGuard.SetIsEnabled(window, false);
        window.Closing += (_, _) =>
        {
            if (nameAtCheck is null)
            {
                focusAtClosing = DescribeFocus(window, nameBox);
            }
        };
        ClosingGuard.SetIsEnabled(window, true);

        // ClosingGuard は上で購読しているので、ここで購読したハンドラーはその後に呼ばれる。
        // 判定（CanCloseAsync）は同期的に完了するため、ここで読む値は判定に使われた値と同じである。
        window.Closing += (_, _) =>
        {
            if (nameAtCheck is null)
            {
                nameAtCheck = first.Name;
                dirtyAtCheck = viewModel.IsDirty;
            }
        };
        window.Closed += (_, _) => closed = true;

        try
        {
            await Capture.ShowAndSettleAsync(window);
            await FrontCenteredAsync((FrameworkElement)window.Content);

            switch (input)
            {
                case Input.DetailTextBox:
                    await FocusAsync(nameBox);
                    nameBox.CaretIndex = nameBox.Text.Length;
                    TypeInto(nameBox, "x");
                    break;
                case Input.DataGridCell:
                    await TypeInFirstCellAsync(window, grid, "tanaka");
                    break;
                case Input.None:
                    await FocusAsync(nameBox);
                    break;
            }

            await Capture.SettleAsync(window, 100);
            string typed = input switch
            {
                Input.DetailTextBox => $"\"{nameBox.Text}\"",
                Input.DataGridCell => $"\"{((TextBox)Keyboard.FocusedElement).Text}\"",
                _ => "-",
            };

            if (shoot)
            {
                await context.SaveShownWindowAsync(window, "datagrid-editing-before-close.png");
            }

            switch (closeBy)
            {
                case CloseBy.SysClose:
                    PostMessage(new WindowInteropHelper(window).Handle, WmSysCommand, ScClose, IntPtr.Zero);
                    break;
                case CloseBy.AltF4:
                    await RealKeyboard.PressAsync(window, VkF4, VkMenu);
                    break;
                case CloseBy.InactiveSysClose:
                    otherWindow = new Window { Title = "Other", Width = 240, Height = 120, Topmost = true };
                    otherWindow.Show();
                    otherWindow.Activate();
                    await Capture.SettleAsync(otherWindow, 150);
                    if (window.IsActive || !otherWindow.IsActive)
                    {
                        throw new InvalidOperationException("別のウィンドウをアクティブにできない。");
                    }

                    PostMessage(new WindowInteropHelper(window).Handle, WmSysCommand, ScClose, IntPtr.Zero);
                    break;
            }

            await Task.Delay(700);
            if (nameAtCheck is null)
            {
                throw new InvalidOperationException($"Closing が発生しなかった（{input} / {closeBy}）。");
            }

            Loc inputLabel = input switch
            {
                Input.None => T("nothing typed", "入力なし"),
                Input.DetailTextBox => trigger.Length == 0
                    ? T($"detail TextBox (default binding), typed {typed}", $"詳細の TextBox（既定のバインド）に {typed}")
                    : T($"detail TextBox ({trigger.TrimStart(',', ' ')}), typed {typed}", $"詳細の TextBox（{trigger.TrimStart(',', ' ')}）に {typed}"),
                _ => trigger.Length == 0
                    ? T($"DataGrid cell being edited (default binding), typed {typed}", $"DataGrid の編集中のセル（既定のバインド）に {typed}")
                    : T($"DataGrid cell being edited (UpdateSourceTrigger=PropertyChanged on the column), typed {typed}", $"DataGrid の編集中のセル（列に UpdateSourceTrigger=PropertyChanged）に {typed}"),
            };

            return
            [
                inputLabel,
                closeBy switch
                {
                    CloseBy.SysClose => T("SC_CLOSE (same as ×)", "SC_CLOSE（× と同じ）"),
                    CloseBy.AltF4 => T("Alt+F4 (SendInput)", "Alt+F4（SendInput）"),
                    _ => T("SC_CLOSE while another window of the same app is active", "同じアプリの別のウィンドウがアクティブなまま SC_CLOSE"),
                },
                commit ? T("yes", "あり") : T("no", "なし"),
                $"\"{nameAtCheck}\"",
                Bool(dirtyAtCheck!.Value),
                focusAtClosing,
                dialog.Count.ToString(),
                closed ? T("closed", "閉じた") : T("stayed open", "開いたまま"),
            ];
        }
        finally
        {
            otherWindow?.Close();
            if (!closed)
            {
                ClosingGuard.SetIsEnabled(window, false);
                window.Close();
            }
        }
    }

    /// <summary>1 行目の Name のセルを編集状態にし、文字をすべて置き換えて打ち込む。</summary>
    private static async Task TypeInFirstCellAsync(Window window, DataGrid grid, string letters)
    {
        await FocusAsync(grid);
        grid.CurrentCell = new DataGridCellInfo(grid.Items[0], grid.Columns[0]);
        if (!grid.BeginEdit())
        {
            throw new InvalidOperationException("セルを編集状態にできない。");
        }

        await Capture.SettleAsync(window, 100);
        if (Keyboard.FocusedElement is not TextBox box || !IsInside<DataGridCell>(box))
        {
            throw new InvalidOperationException($"編集中のセルの TextBox にフォーカスが無い（{Keyboard.FocusedElement?.GetType().Name ?? "なし"}）。");
        }

        box.SelectAll();
        TypeInto(box, letters);
    }

    private static Loc DescribeFocus(Window window, TextBox nameBox) => Keyboard.FocusedElement switch
    {
        DependencyObject element when Window.GetWindow(element) != window => T("another window", "別のウィンドウ"),
        TextBox box when box == nameBox => T("detail TextBox", "詳細の TextBox"),
        TextBox box when IsInside<DataGridCell>(box) => T("TextBox in the DataGrid cell", "DataGrid のセルの TextBox"),
        null => T("(none)", "（なし）"),
        var other => other.GetType().Name,
    };

    private static bool IsInside<T>(DependencyObject element) where T : DependencyObject
    {
        for (DependencyObject? node = element; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is T)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>確認の回数を数え、「破棄しない」を返す確認ダイアログ。</summary>
    private sealed class CountingDialog : IDialogService
    {
        public int Count { get; private set; }

        public bool Confirm(object ownerViewModel, string message, string caption)
        {
            Count++;
            return false;
        }
    }

    private static Loc Bool(bool value) => value ? "True" : "False";

    private static Loc T(string en, string ja) => Loc.Of(en, ja);
}
