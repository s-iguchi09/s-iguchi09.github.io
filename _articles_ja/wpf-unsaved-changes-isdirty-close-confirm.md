---
layout: article-ja
title: "WPF の IsDirty で保存していない変更を検出する: 閉じる前の確認が出ない 2 つの原因"
date: 2026-12-02
category: WPF
image: /images/articles/wpf-unsaved-changes-isdirty-close-confirm/datagrid-editing-before-close.png
excerpt: "変更のたびに立てる IsDirty フラグは、読み込んだだけで立ち、元に戻しても下りず、追加して保存した行の変更を拾わない。× や Alt+F4 で閉じた時点では TextBox と DataGrid の入力も届いていない。保存時の値と比べる実装と、判定前の確定の方法を示す。"
---

## 概要

一覧を編集する画面では、保存せずにウィンドウを閉じようとしたときに「保存していない変更を破棄して閉じますか」と確認したい。
そのために、ビューモデルに `IsDirty` を置き、変更があったら `true` にしておく書き方がよく使われる。

この形には 2 種類の誤りが潜んでいる。
1 つは、`IsDirty` が「保存した時点と違うか」ではなく「変更の通知が来たか」を表していることである。
読み込んだだけで `true` になる、元の値に戻しても `true` のまま、追加して保存した行を直しても `true` にならない、といった食い違いはここから生じる。
もう 1 つは、× ボタンや Alt+F4 で閉じた時点では、入力がまだビューモデルに届いていないことである。
届いていない入力は `IsDirty` に反映されないため、ほかに変更が無ければ、確認なしに閉じて入力が失われる。

本記事では、この 2 つを実測で確かめ、保存した時点の値と比べる `IsDirty` と、判定の前に入力を確定する処理を MVVM で実装する。

---

## 前提・対象環境

- フレームワーク: .NET 8 以降の WPF を想定している（.NET 8・9 は 2026 年 11 月までにサポートが終了しているため、新しく作るなら .NET 10 以降を使う。[.NET のサポート ポリシー](https://dotnet.microsoft.com/ja-jp/platform/support/policy/dotnet-core)）。挙動を測ったのは下記の検証環境だけで、.NET 8・9 と .NET Framework 4.8 では測っていない
- 言語: C# 12 以降（コレクション式 `[]` を使う。.NET 8 の既定の言語バージョン）。null 許容参照型を有効にしている
- アーキテクチャ: MVVM。ビューモデルの基底クラス `ObservableObject`（値が変わったときだけ `PropertyChanged` を発生させる `SetProperty` を持つ）は自前の最小実装で、外部のライブラリは使わない。ビューのコードビハインドは `InitializeComponent` だけにする
- 閉じる前の判定: [WPF の Window.Closing で await すると e.Cancel が効かない理由と、先に止めて閉じ直す実装](/ja/articles/wpf-window-closing-async-cancel/)の `IClosingGuard` と添付プロパティ `ClosingGuard` を使う。確認ダイアログは [WPF MVVM でダイアログを出す: IDialogService の最小実装と Owner・戻り値の落とし穴](/ja/articles/wpf-mvvm-dialog-service/)の `IDialogService.Confirm` で出す
- 検証環境: .NET 10 / Windows 11。計測は `tools/screenshot-capture` のシーンで行い、本文のコードと同じ型を動かした

---

## 問題

顧客の一覧を `DataGrid` で編集し、選んだ行の名前を上の `TextBox` でも直せる画面を例にする。
よく見かける `IsDirty` は、コレクションの `CollectionChanged` と各行の `PropertyChanged` を購読し、通知が来たら `true` にする形である。

```csharp
public sealed class FlagLedgerViewModel : ObservableObject
{
    private bool _isDirty;

    public FlagLedgerViewModel()
    {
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
    }

    public void Save() => IsDirty = false;
}
```

`Customer` は `Name` と `Email` を持つ `ObservableObject` で、「全体の実装」で定義する。
`CustomerState` は読み込みと保存に使う値の組（`record`）で、第一の壁で定義する。

この `IsDirty` は、開いて何もしないうちから `true` になる一方、追加して保存した行を直しても `true` にならないことがある。
さらに、ほかに変更の無い状態で名前のセルを直し、編集中のまま × を押すと、`IsDirty` が `false` のまま確認が出ずにウィンドウが閉じ、入力が失われる。
次の図は、× を押す直前の画面である。

<figure class="article-figure">
  <img src="/images/articles/wpf-unsaved-changes-isdirty-close-confirm/datagrid-editing-before-close.png" alt="Customers ウィンドウ。DataGrid の 1 行目の Name セルが編集中で tanaka と入力されているが、上の Name の TextBox は Sato のまま" width="406" height="213" loading="lazy">
  <figcaption>DataGrid の 1 行目の Name セルに tanaka と入力した編集中の状態。同じ行にバインドした上の TextBox は Sato のままで、入力はまだビューモデルに届いていない。画面は「全体の実装」の XAML と、保存時の値と比べる CustomerLedgerViewModel で表示した。.NET 10 / Windows 11 で撮影。</figcaption>
</figure>

この症状には、`IsDirty` の意味の誤りと、入力が届く時機の誤りの 2 つが重なっている。
以下で順に越える。

---

## 第一の壁: フラグは「通知が来たか」であって「保存時と違うか」ではない

上の `FlagLedgerViewModel` と、読み込みの最後に `IsDirty = false;` を足した版、保存した時点の値と比べる版（後述）の 3 つに、3 行を読み込んでから同じ操作をして `IsDirty` を読んだ。

{% include tables/articles/wpf-unsaved-changes-isdirty-close-confirm/isdirty-by-implementation.ja.md %}

各行は、3 行を読み込んだ直後の新しいビューモデルに、その操作だけを行った結果である。3 列目は「全体の実装」の `CustomerLedgerViewModel`（`IsDirty` の部分は下のコードと同じ）で測った。.NET 10 / Windows 11 で計測。
{: .table-caption}

フラグ方式の誤りは 3 つある。

- **読み込んだだけで立つ。** 「読み込んだだけ」の行で、フラグは `True` になった。購読した後に `Customers.Add` で読み込むため、読み込み自体が `CollectionChanged` を発生させる。読み込みの最後に `false` に戻せばこの行は直る（2 列目）
- **元に戻しても下りない。** 「名前を変えて元に戻す」の行で、フラグは 2 通りとも `True` のままだった。フラグは変更の通知を数えるだけで、値が保存した時点と同じかどうかを見ていない
- **追加した行の変更を拾わない。** 最後の行で、フラグは 2 通りとも `False` だった。`PropertyChanged` を購読しているのは `Load` で読み込んだ行だけで、後から `Add` した行は購読していない。追加そのものは `CollectionChanged` で立つが、保存で下ろした後の変更は誰も見ていない

3 つ目を通知の購読で埋めるには、`CollectionChanged` の中で追加された行を購読し、削除された行の購読を外し、`Reset` での入れ替えや行の中の入れ子のオブジェクトにも対応する必要があり、追う経路が増えていく。
経路を追うのをやめ、保存した時点の値を控えておき、判定のたびにいまの値と比べる。
表の 3 列目がその実装で、表のどの操作でも保存時との違いのとおりに判定され、元に戻した操作は `False`、追加した行の変更は `True` になった。

```csharp
public sealed record CustomerState(string Name, string Email);

public sealed class CustomerLedgerViewModel : ObservableObject
{
    private IReadOnlyList<CustomerState> _saved = [];

    public ObservableCollection<Customer> Customers { get; } = [];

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
    }

    public void Save()
    {
        // ここでファイルなどへ書き込む。
        _saved = TakeSnapshot();
    }

    private List<CustomerState> TakeSnapshot() =>
        Customers.Select(c => new CustomerState(c.Name, c.Email)).ToList();
}
```

`CustomerState` を `record` にしているため、`SequenceEqual` は各行の `Name` と `Email` を値で比べる。
読み込みと保存の最後にいまの値を控えるので、「読み込んだだけ」は `False` になる。
`SequenceEqual` は順序も比べるため、「先頭の行を末尾へ移す」（`Customers.Move(0, 2)`）の行のとおり、コレクションの中で行を入れ替えた場合も変更として数える。
このコードは「全体の実装」の `CustomerLedgerViewModel` の一部を抜き出したもので、両方を同じプロジェクトに置くと型が重複する。

判定できるのは `CustomerState` に含めた値だけである。
`record` の等価は各メンバーをその型の `Equals` で比べ、入れ子の中までは比べない（[レコードの値の等価](https://learn.microsoft.com/ja-jp/dotnet/csharp/fundamentals/types/records#value-equality)。リファレンスによる。本記事では測っていない）。
`List<T>` や配列を `CustomerState` に入れると参照で比べるため、入れ子の値は `record` にするか、文字列や数値に分けて含める。

---

## 第二の壁: × と Alt+F4 では入力がビューモデルに届いていない

第一の壁を越えた `IsDirty` を閉じる前の判定に使っても、問題の図の状態で × を押すと確認が出ない。
`TextBox.Text` のバインドの既定の `UpdateSourceTrigger` は `LostFocus` で、入力はフォーカスが離れたときにソースへ送られる（[UpdateSourceTrigger のリファレンス](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.data.binding.updatesourcetrigger)、[WPF TextBox の UpdateSourceTrigger で入力がソースへ反映されるタイミングを制御する](/ja/articles/wpf-textbox-updatesourcetrigger-binding-timing/)）。
既定のバインドでは、`DataGrid` の編集中のセルも、セルと行の編集を確定するまでソースを更新しない（[WPF の DataGrid で編集中の値が保存ボタンで ViewModel に届かない原因と CommitEdit の使い方](/ja/articles/wpf-datagrid-edit-not-committed-on-save/)）。

記事と同じウィンドウに入力したまま閉じ、`ClosingGuard` がビューモデルに判定を求めた時点の値を読んだ。
× ボタンは、ボタンを押したときにウィンドウへ届くのと同じ `WM_SYSCOMMAND`（`SC_CLOSE`）を送って再現した（[WM_SYSCOMMAND のリファレンス](https://learn.microsoft.com/ja-jp/windows/win32/menurc/wm-syscommand)）。
ウィンドウが非アクティブのまま閉じる経路は、同じアプリの別のウィンドウをアクティブにしてから同じメッセージを送って再現した。
確認ダイアログは回数を数えて「破棄しない」（`false`）を返す偽物にした。

{% include tables/articles/wpf-unsaved-changes-isdirty-close-confirm/close-with-pending-input.ja.md %}

ビューモデルは保存時の値と比べる `IsDirty` を使い、1 行目（`Name` が `"Sato"`）を選んだ状態で入力した。セルは `DataGrid.BeginEdit` で編集状態にし、文字は InputManager 経由で入力した（IME は使っていない）。Alt+F4 だけは OS の入力（`SendInput`）で押した。「別のウィンドウ」は同じアプリの WPF のウィンドウで、`Topmost` にしてアクティブにした。「判定時」の値は `ClosingGuard` の `Closing` ハンドラーの後に、「Closing 発生時」のフォーカスはその前に呼ばれるハンドラーで読んだ。.NET 10 / Windows 11 で計測。
{: .table-caption}

判定の前の `PendingEdits.Commit` が「なし」の行では、既定のバインドの `TextBox` に `"Satox"` と打っても、`DataGrid` のセルに `"tanaka"` と打っても、判定の時点のビューモデルの `Name` は `"Sato"` のままで、`IsDirty` は `False` だった。
確認は 1 回も出ず、ウィンドウはそのまま閉じた。
「Closing 発生時のキーボードフォーカス」の列のとおり、× と Alt+F4 では、`Closing` が発生した時点のフォーカスは入力した `TextBox` に残っていた。
この 2 つの閉じ方では、`LostFocus` での更新も、`DataGrid` の行の確定（ソースへの反映）も起きなかった。
同じアプリの別のウィンドウがアクティブなまま閉じた行では、キーボードフォーカスは別のウィンドウに移っていたが、詳細の `TextBox` と `DataGrid` のセルのどちらの入力も届いていなかった。
キーボードフォーカスがウィンドウから外れるだけでは、入力はソースへ送られなかった（論理フォーカスとの関係は測っていない）。

バインドに `UpdateSourceTrigger=PropertyChanged` を書くと、入力のたびにソースが更新され、判定の時点で入力が届いて確認が出た。
詳細の `TextBox` と `DataGrid` の列のバインドのどちらでも同じだった。
ただし設定はバインドごとに書く必要があり、入力欄が増えるたびに書き忘れの余地が残る。
`DataGrid` の行の編集もこの設定では終わらない（DataGrid の記事の注意点）。

そこで、閉じる前の判定の直前に、ビューに残っている入力をまとめて確定する。
フォーカスのある `TextBox` はバインドの `UpdateSource` を呼び、`DataGrid` は `CommitEdit(DataGridEditingUnit.Row, true)` で行まで確定する。

```csharp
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
```

`TextBox` は、キーボードフォーカス（`Keyboard.FocusedElement`）ではなく、ウィンドウのフォーカス スコープに残る論理フォーカス（`FocusManager.GetFocusedElement`）で探す。
キーボードフォーカスはデスクトップ全体で 1 つの要素だけが持ち、ウィンドウが非アクティブになるとそのウィンドウから外れるが、論理フォーカスは残る（[フォーカスの概要](https://learn.microsoft.com/ja-jp/dotnet/desktop/wpf/advanced/focus-overview)）。
表の「同じアプリの別のウィンドウがアクティブなまま SC_CLOSE」で「あり」の行のとおり、詳細の `TextBox` はこの探し方で非アクティブのまま閉じても入力が届いた（`DataGrid` のセルは、続く `CommitEdit` で確定する対象にも入る）。
`DataGrid` のセルを編集中のときは、論理フォーカスがセルの編集用の `TextBox` にあるため、その `UpdateSource` と `CommitEdit` の両方が呼ばれる。
どちらが値を届けたかは切り分けていないが、`CommitEdit(DataGridEditingUnit.Row, true)` だけでソースが更新されることは DataGrid の記事で実測している。
`&=` で続けるのは、確定できない `DataGrid` があっても残りの `DataGrid` を確定するためである。

`PendingEdits` はコントロールを直接触るビュー側の部品で、ビューモデルからは呼ばない。
呼ぶ場所は `ClosingGuard` の `OnClosing` で、`// 最初の await より前に止める` と書いた `e.Cancel = true;`（`bool? dialogResult = …` の前の行）の直後に、次の `if` 文を足す。

```csharp
        e.Cancel = true; // 最初の await より前に止める

        // 判定の前に、ビューに残っている入力を確定する。確定できなければ閉じない。
        if (!PendingEdits.Commit(window))
        {
            return;
        }
```

確定を別の `Closing` のハンドラーに分けず `ClosingGuard` の中に置くのは、判定より前に確定が終わる順序を保証するためである。
表の「あり」の行のとおり、既定のバインドの詳細の `TextBox` と `DataGrid` の編集中のセルのどちらでも、測った 3 つの閉じ方のどれでも、判定の時点で入力がビューモデルに届き、`IsDirty` が `True` になって確認が出た。
何も入力していないときは、確定を足しても `IsDirty` は `False` のままで、確認なしに閉じた。

---

## 全体の実装

ビューモデルは、第一の壁の `CustomerLedgerViewModel` に `IClosingGuard` を実装させ、変更があるときだけ確認ダイアログを出す。
`ObservableObject` と `Customer` もここで定義する。

```csharp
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

public sealed record CustomerState(string Name, string Email);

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
```

`CanCloseAsync` は、変更が無ければ確認せずに `true` を返し、変更があれば確認ダイアログの答えをそのまま返す。
確認は同期的に終わるので `Task.FromResult` で返している。
計測の確認ダイアログは、すぐに `false` を返す偽物である。
`MessageBox` を出す本物の `IDialogService` で、OK を選んだときに閉じ直せるかは測っていない。

ビューは `ClosingGuard.IsEnabled` を `True` にし、詳細の `TextBox` と `DataGrid` を同じビューモデルにバインドする。
`local` は `ClosingGuard` を置いた名前空間である。

```xml
<Window x:Class="Sample.CustomerLedgerWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:Sample"
        Title="Customers" Width="420" Height="220"
        local:ClosingGuard.IsEnabled="True">
  <DockPanel Margin="8">
    <DockPanel DockPanel.Dock="Top" Margin="0,0,0,8">
      <TextBlock Text="Name" Width="50" VerticalAlignment="Center" />
      <TextBox x:Name="nameBox" Text="{Binding SelectedCustomer.Name}" />
    </DockPanel>
    <DataGrid x:Name="grid" ItemsSource="{Binding Customers}"
              SelectedItem="{Binding SelectedCustomer}"
              AutoGenerateColumns="False" CanUserAddRows="False">
      <DataGrid.Columns>
        <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="*" />
        <DataGridTextColumn Header="Email" Binding="{Binding Email}" Width="2*" />
      </DataGrid.Columns>
    </DataGrid>
  </DockPanel>
</Window>
```

計測では、`x:Class` と名前空間の宣言を除いた同じ XAML を `XamlReader` で読み込み、`DataContext` に `CustomerLedgerViewModel` を設定した。
アプリでは、`App` の `OnStartup` でビューモデルを作って `Load` し、ウィンドウの `DataContext` に設定してから `Show` する。
コードビハインドは `InitializeComponent` だけでよい。

---

## 注意点

- **比べる処理は呼ぶたびに全行を写す。** `IsDirty` を読むたびに全行の `CustomerState` を作るため、手間は行数に比例する。閉じる前の判定や保存ボタンを押したときに読むだけなら呼ぶ回数は少ないが、入力のたびに読む用途（タイトルの `*` 表示など）でどの程度の時間がかかるかは測っていない
- **`IsDirty` は変更を通知しない。** 計算で求めるプロパティなので、`PropertyChanged` は発生しない。タイトルの表示や保存ボタンの有効・無効にバインドするなら、行の `PropertyChanged` とコレクションの `CollectionChanged` に加えて、`Load` と `Save` で保存時の値を控え直したときにも `IsDirty` の変更を通知する（`Load` の `CollectionChanged` は控え直す前に起き、`Save` は行もコレクションも変えないので、行とコレクションの通知だけでは読み込みや保存の後に表示が戻らない。コードから決まる動作で、本記事では測っていない）。このとき追加した行の購読を忘れると通知は漏れるが、比べる処理そのものは保存時の値と比べるので、閉じる前の判定の結果は変わらない
- **確定するのは、論理フォーカスのある `TextBox` の `Text` の `Binding` と、`DataGrid` の行だけである。** `MultiBinding` の `TextBox` は確定しない（`GetBindingExpression` は `BindingExpression` だけを返し、`MultiBinding` では `null` になる。[BindingOperations.GetBindingExpression](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.data.bindingoperations.getbindingexpression)。リファレンスによる。本記事では測っていない）。`IsEditable` の `ComboBox` の文字、`DatePicker` の文字欄など、ほかの入力欄に入力したまま閉じた場合は測っていない。`UpdateSourceTrigger=Explicit` のバインドは、`UpdateSource` を呼ぶのでソースへ送られた（表の最後の行）。送る時機を `Explicit` で決めている入力欄では、確認で閉じるのをやめても（表の最後の行。確認は「破棄しない」を返した）、入力はビューモデルへ書き込まれたまま残る。`DataGrid` が複数ある画面は測っていない
- **確定できない、または確定の対象にならない `TextBox` の入力は検出しない。** `DataGrid` の外の `TextBox`（詳細の `TextBox` など）を数値のプロパティにバインドし、変換できない文字を入れたまま、閉じる前の判定で `Commit` を呼ぶと、`UpdateSource` はソースを更新できないが、`Commit` は `true` を返す（戻り値は `DataGrid` の `CommitEdit` の結果だけで決まる）。また `ToolBar` は既定で独自のフォーカス スコープなので（[FocusManager クラス](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.input.focusmanager)）、`ToolBar` の中の `TextBox` はウィンドウの論理フォーカスとして返らず、確定の対象から外れる。変換できない文字のほうは、計測シーンの `DataGrid` の無いウィンドウで、`int` のプロパティに既定のバインドで結んだ `TextBox` に `abc` を入れ、閉じる操作はせずに `Commit` だけを呼んで確かめた。ソースの値は元のままで、`Commit` は `true` を返し、`Validation.GetHasError` は `ValidatesOnExceptions` も `ValidationRule` も無いまま、`Commit` から戻った直後に `True` になっていた。`ToolBar` の件はコードとリファレンスから決まる動作で、本記事では測っていない。変換に失敗した入力があるときに閉じるのを止めるなら、`UpdateSource` を呼んだ後に、ウィンドウ内の要素のどれかで `Validation.GetHasError` が `true` なら `false` を返す判定を `Commit` に足す（変換に失敗したまま別の欄へ移った `TextBox` は、論理フォーカスが無いので `UpdateSource` を呼んだ `TextBox` だけを見ると漏れる）。この判定が拾うのは検証エラーになった失敗だけで、独自のコンバーターの `ConvertBack` が `Binding.DoNothing` を返す失敗はソースを更新せず検証エラーも作らないので拾わない（[BindingExpression.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs) による。どちらも本記事では測っていない）。`UpdateSourceExceptionFilter` を設定していないバインドで、セッターが投げる例外を検証エラーにするには、`BindingGroup` に参加しないなら `ValidatesOnExceptions=True`（または `ValidationRules` の `ExceptionValidationRule`）が要る（[Binding.ValidatesOnExceptions](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.data.binding.validatesonexceptions)。`BindingGroup` に参加するなら、どちらが無くても検証エラーになる。[WPF のソースの BindingExpression.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs) による。本記事では測っていない）。`ToolBar` の中の `TextBox` に入力したまま閉じた場合は、`UpdateSource` が呼ばれず検証も走らないので、この判定でも検出できない
- **測った閉じ方は、×（`SC_CLOSE`）・Alt+F4・同じアプリの別のウィンドウがアクティブなままの `SC_CLOSE` の 3 つである。** `Menu` や `ToolBar` に割り当てた `Close` コマンドで閉じる経路（`ClosingGuard` の `CommandBinding` が `Close` を呼ぶ経路）、別のアプリがアクティブなまま閉じる経路、タスクバーから閉じる経路は測っていない
- **確定できない行があると、`Commit` は `false` を返し、閉じるのを止める。** 型に変換できない入力がある行は `CommitEdit` が `false` を返す（[DataGrid の記事](/ja/articles/wpf-datagrid-edit-not-committed-on-save/)の第三の壁で実測）。本記事の列は文字列だけで、本記事の画面ではこの場合を測っていない。閉じられない理由を知らせるメッセージを出すかは画面の作りに合わせて決める
- **`Closing` が発生しない、またはキャンセルが無視される閉じ方には効かない。** 所有者（`Owner`）のウィンドウを閉じたときに、所有されたウィンドウの `Closing` が発生しないことと、`Application.Shutdown`（`ShutdownMode` が `OnMainWindowClose` のときに残ったウィンドウを閉じる処理を含む）では判定が効かないことは、[Window.Closing の記事](/ja/articles/wpf-window-closing-async-cancel/)で実測している。OS のサインアウトやシャットダウンでは `Closing` が発生しないとリファレンスに書かれている（[Window.Closing イベント](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.window.closing)。本記事では測っていない）

---

## まとめ

閉じる前の確認が出ないのは、`IsDirty` が「保存した時点と違うか」ではなく「変更の通知が来たか」を表していることと、× や Alt+F4 で閉じた時点で入力がまだビューモデルに届いていないことの 2 つが原因である。
フラグ方式は、読み込んだだけで立ち、元に戻しても下りず、追加して保存した行の変更を拾わなかった。
既定のバインドの `TextBox` と `DataGrid` の編集中のセルは、測ったどの閉じ方でも判定の時点で元の値のままだった。

`IsDirty` は、保存と読み込みの時点の値を `record` の一覧として控え、判定のたびにいまの値と比べて求める。
閉じる前の判定では、`ClosingGuard` の中で判定の直前に `PendingEdits.Commit` を呼び、論理フォーカスのある `TextBox` と `DataGrid` の入力を確定する。
この 2 つをそろえると、詳細の `TextBox` と `DataGrid` のセルに入力したまま、×・Alt+F4・同じアプリの別のウィンドウがアクティブなままの `SC_CLOSE` のどれで閉じても、変更があるときだけ確認が出た。

---

## 関連記事

- [WPF の Window.Closing で await すると e.Cancel が効かない理由と、先に止めて閉じ直す実装](/ja/articles/wpf-window-closing-async-cancel/)
- [WPF MVVM でダイアログを出す: IDialogService の最小実装と Owner・戻り値の落とし穴](/ja/articles/wpf-mvvm-dialog-service/)
- [WPF の DataGrid で編集中の値が保存ボタンで ViewModel に届かない原因と CommitEdit の使い方](/ja/articles/wpf-datagrid-edit-not-committed-on-save/)
- [WPF TextBox の UpdateSourceTrigger で入力がソースへ反映されるタイミングを制御する](/ja/articles/wpf-textbox-updatesourcetrigger-binding-timing/)
- [WPF マスター詳細で SelectedItem に直接バインドすると編集を取り消せない: 編集用コピーと IEditableObject](/ja/articles/wpf-master-detail-edit-cancel-selecteditem/)
