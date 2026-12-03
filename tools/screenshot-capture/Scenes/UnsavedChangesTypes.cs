using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

// 記事「wpf-unsaved-changes-isdirty-close-confirm」のコード例と同じ型。
// 記事に載せたコードを、そのままここで動かして測る（UnsavedChangesScene）。
namespace ScreenshotCapture.Scenes.UnsavedChanges;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}

public sealed class Customer : ObservableObject
{
    private string _name = "";
    private string _email = "";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }
}

/// <summary>保存した時点の 1 行分の値。record なので値どうしで比べられる。</summary>
public sealed record CustomerState(string Name, string Email);

// ---- 第一・第二の壁: フラグ方式（記事で「よくある書き方」として示すもの） ----

public sealed class FlagLedgerViewModel : ObservableObject
{
    private readonly bool _resetAfterLoad;
    private bool _isDirty;

    public FlagLedgerViewModel(bool resetAfterLoad = false)
    {
        _resetAfterLoad = resetAfterLoad;
        // 行の追加・削除で立てる。
        Customers.CollectionChanged += (_, _) => IsDirty = true;
    }

    public ObservableCollection<Customer> Customers { get; } = [];

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public void Load(IEnumerable<CustomerState> states)
    {
        foreach (CustomerState state in states)
        {
            var customer = new Customer { Name = state.Name, Email = state.Email };
            // 読み込んだ行の変更で立てる。
            customer.PropertyChanged += (_, _) => IsDirty = true;
            Customers.Add(customer);
        }

        if (_resetAfterLoad)
        {
            IsDirty = false; // 記事の表の「読み込み後に false に戻す」列
        }
    }

    public void Save() => IsDirty = false;
}

// ---- 記事の実装例（ここから） ----

/// <summary>
/// 確認ダイアログ。記事「WPF MVVM でダイアログを出す」の IDialogService のうち、この記事で使う Confirm だけを置く。
/// </summary>
public interface IDialogService
{
    bool Confirm(object ownerViewModel, string message, string caption);
}

public interface IClosingGuard
{
    // 閉じてよければ true を返す。保存や確認ダイアログはここで行う。
    Task<bool> CanCloseAsync();
}

public sealed class CustomerLedgerViewModel : ObservableObject, IClosingGuard
{
    private readonly IDialogService _dialogService;
    private IReadOnlyList<CustomerState> _saved = [];
    private Customer? _selectedCustomer;

    public CustomerLedgerViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    public ObservableCollection<Customer> Customers { get; } = [];

    public Customer? SelectedCustomer
    {
        get => _selectedCustomer;
        set => SetProperty(ref _selectedCustomer, value);
    }

    // 保存した時点の値と、いまの値を比べる。
    public bool IsDirty => !TakeSnapshot().SequenceEqual(_saved);

    public void Load(IEnumerable<CustomerState> states)
    {
        Customers.Clear();
        foreach (CustomerState state in states)
        {
            Customers.Add(new Customer { Name = state.Name, Email = state.Email });
        }

        _saved = TakeSnapshot();
        SelectedCustomer = Customers.FirstOrDefault();
    }

    public void Save()
    {
        // ここでファイルなどへ書き込む。
        _saved = TakeSnapshot();
    }

    public Task<bool> CanCloseAsync()
    {
        bool canClose = !IsDirty
            || _dialogService.Confirm(this, "保存していない変更を破棄して閉じますか。", "顧客台帳");
        return Task.FromResult(canClose);
    }

    private List<CustomerState> TakeSnapshot() =>
        Customers.Select(c => new CustomerState(c.Name, c.Email)).ToList();
}

public static class PendingEdits
{
    /// <summary>
    /// ビューに残っている入力を、ソース（ビューモデル）へ確定する。
    /// 確定できない行が DataGrid にあれば false を返す。
    /// </summary>
    public static bool Commit(Window window)
    {
        // × や Alt+F4 ではフォーカスが動かないので、LostFocus のバインドはここで送る。
        // ウィンドウが非アクティブでも残っている論理フォーカスで探す。
        if (FocusManager.GetFocusedElement(window) is TextBox box)
        {
            BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
        }

        // 編集中の DataGrid の行を確定する。失敗しても残りの DataGrid は確定する。
        bool committed = true;
        foreach (DataGrid grid in FindDescendants<DataGrid>(window))
        {
            committed &= grid.CommitEdit(DataGridEditingUnit.Row, true);
        }

        return committed;
    }

    private static IEnumerable<T> FindDescendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (T descendant in FindDescendants<T>(child))
            {
                yield return descendant;
            }
        }
    }
}

/// <summary>
/// 記事「WPF の Window.Closing で await すると e.Cancel が効かない理由と、先に止めて閉じ直す実装」の ClosingGuard に、
/// 判定の前に <see cref="PendingEdits.Commit"/> を呼ぶ if 文（記事で示す差分）を足したもの。
/// </summary>
public static class ClosingGuard
{
    /// <summary>
    /// 計測専用。false にすると、記事で足す if 文を通らない（足す前の ClosingGuard と同じになる）。
    /// 記事のコードには無い。
    /// </summary>
    internal static bool CommitBeforeCheck { get; set; } = true;

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled", typeof(bool), typeof(ClosingGuard),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(Window window) => (bool)window.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Window window, bool value) => window.SetValue(IsEnabledProperty, value);

    private enum State { Idle, Checking, Approved }

    private static readonly DependencyProperty StateProperty =
        DependencyProperty.RegisterAttached(
            "State", typeof(State), typeof(ClosingGuard),
            new PropertyMetadata(State.Idle));

    private static readonly CommandBinding CloseBinding =
        new(ApplicationCommands.Close, (sender, _) => ((Window)sender).Close());

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (Window)d;
        window.Closing -= OnClosing;
        window.CommandBindings.Remove(CloseBinding);

        if ((bool)e.NewValue)
        {
            window.Closing += OnClosing;
            window.CommandBindings.Add(CloseBinding);
        }
    }

    private static async void OnClosing(object? sender, CancelEventArgs e)
    {
        var window = (Window)sender!;
        var state = (State)window.GetValue(StateProperty);

        if (state == State.Approved)
        {
            return;
        }

        if (state == State.Checking)
        {
            e.Cancel = true;
            return;
        }

        if (window.DataContext is not IClosingGuard guard)
        {
            return;
        }

        e.Cancel = true; // 最初の await より前に止める

        // 記事で足す if 文: 判定の前に、ビューに残っている入力を確定する。確定できなければ閉じない。
        if (CommitBeforeCheck && !PendingEdits.Commit(window))
        {
            return;
        }

        bool? dialogResult = window.DialogResult;
        window.SetValue(StateProperty, State.Checking);
        bool canClose = false;
        try
        {
            canClose = await guard.CanCloseAsync();
        }
        finally
        {
            if (!canClose)
            {
                window.SetValue(StateProperty, State.Idle);
            }
        }

        if (!canClose)
        {
            return;
        }

        _ = window.Dispatcher.BeginInvoke(() =>
        {
            window.SetValue(StateProperty, State.Approved);
            if (dialogResult is bool result)
            {
                window.DialogResult = result;
            }
            else
            {
                window.Close();
            }
        });
    }
}

// ---- 記事の実装例（ここまで） ----
