---
layout: article-ja
title: "WPF の ScrollViewer が ListBox・DataGrid の上でマウスホイールに反応しない原因と転送の実装"
date: 2026-12-19
category: WPF
excerpt: "ScrollViewer の中の ListBox や DataGrid の上でホイールを回しても画面が動かないのは、内側の ScrollViewer が動けないときも MouseWheel を処理済みにするためである。端に来たときだけ外側へ渡す添付プロパティを実測とともに示す。"
image: /images/articles/wpf-nested-scrollviewer-mousewheel/nested-wheel.png
---

設定画面のように全体を `ScrollViewer` で囲み、その中に `ListBox` や `DataGrid` を置くと、カーソルが一覧の上にあるあいだだけマウスホイールが効かなくなる。
一覧の項目がすべて見えていて、一覧自身にスクロールする余地が無くても同じである。
原因は、一覧のテンプレートに含まれる `ScrollViewer` が、動けたかどうかにかかわらず `MouseWheel` を処理済みにすることにある。
内側がその向きにもう動けないときだけ `PreviewMouseWheel` を外側へ渡せば、内側のスクロールを残したまま解消できる。
対象は .NET の WPF で、.NET 10 で実測した（.NET Framework 4.8 では測っていない）。

---

## 問題: 一覧の上にカーソルがあると画面全体がスクロールしない

> **筆者のメモ：**
> 自作の TreePaste では、`TreeView` の `PreviewMouseWheel` を受けて、外側の `ScrollViewer` へ `MouseWheel` を送り直している（後述の「常に転送」の形）。

フォルダーの一覧の下にオプションを並べた、縦に長い設定画面を例にする。

```xml
<ScrollViewer VerticalScrollBarVisibility="Auto">
    <StackPanel Margin="8">
        <TextBlock Text="Folders" FontWeight="Bold" />
        <ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name" />
        <TextBlock Text="Options" FontWeight="Bold" />
        <CheckBox Content="Option 1" />
        <!-- 以下、オプションが続く -->
    </StackPanel>
</ScrollViewer>
```

`ListBox` には高さを指定していないので、項目はすべて表示され、一覧の中にスクロールバーは出ない。
それでも一覧の上でホイールを回すと、画面は動かない。
下の図の左がこの状態で、右は後述の添付プロパティを `ListBox` に付けたものである。

<figure class="article-figure">
  <img src="/images/articles/wpf-nested-scrollviewer-mousewheel/nested-wheel.png" alt="同じ設定画面を左右に並べたウィンドウ。左は ListBox の上でホイールを回した後も先頭の Folders が見えたままで、右は画面全体が下へスクロールして Option 1 から Option 3 が見えている。" width="546" height="269" loading="lazy">
  <figcaption>それぞれの ListBox の Item 3 にカーソルを置き、実際のマウスホイールを下へ 1 目盛り回した後の画面。左は素の ListBox、右は NestedWheel.ForwardAtEdge を付けた ListBox。見やすさのため、外側の ScrollViewer に高さを指定し、余白と枠を足した。.NET 10 / Windows 11 で撮影。</figcaption>
</figure>

---

## 原因: 内側の ScrollViewer は動けないときも MouseWheel を処理済みにする

`ListBox`・`ListView`・`DataGrid`・`TreeView` は、既定のテンプレートの中に自分用の `ScrollViewer` を持つ。
`MouseWheel` はカーソルの下の要素から親へ向かって伝わるバブルイベントなので、外側の `ScrollViewer` より先に、この内側の `ScrollViewer` に届く。

WPF のソースでは、`ScrollViewer.OnMouseWheel` は次の順に処理している（[ScrollViewer.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs) から、処理に関わる部分を抜粋）。

```csharp
protected override void OnMouseWheel(MouseWheelEventArgs e)
{
    if (e.Handled) { return; }
    // （中略。TextBox の中の ScrollViewer は、ここで処理せずに戻る）
    if (ScrollInfo != null)
    {
        if (e.Delta < 0) { ScrollInfo.MouseWheelDown(); }
        else { ScrollInfo.MouseWheelUp(); }
    }

    e.Handled = true;
}
```

`e.Handled = true` の前に、スクロールできたかどうかの判定は無い。
処理済みのイベントでは、外側の `ScrollViewer` の `OnMouseWheel` は呼ばれないため、外側は動かない（[UIElement.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Generated/UIElement.cs) が、処理済みのイベントを受け取らない形でハンドラーを登録している）。

コントロールを替えて、ホイールを下へ 1 目盛り回した結果を記録した。

{% include tables/articles/wpf-nested-scrollviewer-mousewheel/wheel-without-forwarding.ja.md %}

Height=180 の外側の ScrollViewer の中で、各コントロールの上にカーソルを置き、実際のマウスホイールを 1 目盛り回した結果。
外側の変化の単位はピクセルである。
内側の変化と ScrollableHeight の単位は、ListBox・ListView・DataGrid では項目、TreeView・TextBox・ScrollViewer ではピクセルである。
括弧に Height が無いコントロールには高さを指定していない。
テンプレートは既定のもので、Windows の「一度にスクロールする行数」は 3 行。
.NET 10 / Windows 11。
{: .table-caption}

4 つの一覧コントロールは、`ScrollableHeight` が 0、すなわち動く余地が無くても `Handled` が `True` になり、外側は動かない。
`Height=90` の `ListBox` は、下端まで来た後に回しても外側へ渡らない。
一方、テンプレートに `ScrollViewer` を持たない `ItemsControl` の上では外側が動く。

複数行の `TextBox` は、内側に `ScrollViewer` を持つのに、動けないときは外側が動く。
`TextBox` は内側の `ScrollViewer` にホイールを処理させず、自分の `OnMouseWheel` で動けるかどうかを確かめ、動けるときだけ処理済みにするためである（[TextBoxBase.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TextBoxBase.cs)）。

---

## 解決方法: 内側が動けないときだけ外側へ渡す

一覧コントロールにも、`TextBox` と同じ「動けるときだけ処理する」動きをさせる。
`MouseWheel` は内側の `ScrollViewer` が先に処理してしまうので、その前に発生するトンネルイベントの `PreviewMouseWheel` を一覧コントロールで受ける。
カーソルの下の要素から一覧コントロールまでの間に、その向きへまだ動ける `ScrollViewer` があれば何もしない。
無ければ `PreviewMouseWheel` を処理済みにし、同じ `Delta` の `MouseWheel` を一覧コントロールの親から発生させる。
親から発生させたイベントは内側を通らずに、外側の `ScrollViewer` へ届く。
転送したときは、一覧の項目の中の要素に `MouseWheel` は届かない。

---

## 実装例: 端に来たときだけ転送する添付プロパティ

どの一覧にも XAML だけで付けられるよう、添付プロパティにまとめる。
ホイールの転送は表示だけに関わる処理なので、ビューモデルには何も足さない。

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

public static class NestedWheel
{
    public static readonly DependencyProperty ForwardAtEdgeProperty =
        DependencyProperty.RegisterAttached("ForwardAtEdge", typeof(bool), typeof(NestedWheel),
            new PropertyMetadata(false, OnForwardAtEdgeChanged));

    public static bool GetForwardAtEdge(DependencyObject d) => (bool)d.GetValue(ForwardAtEdgeProperty);

    public static void SetForwardAtEdge(DependencyObject d, bool value) => d.SetValue(ForwardAtEdgeProperty, value);

    private static void OnForwardAtEdgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        element.PreviewMouseWheel -= OnPreviewMouseWheel;
        if ((bool)e.NewValue)
        {
            element.PreviewMouseWheel += OnPreviewMouseWheel;
        }
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var element = (UIElement)sender;
        if (e.Handled
            || !IsAtEdge(e.OriginalSource as DependencyObject, element, e.Delta)
            || VisualTreeHelper.GetParent(element) is not UIElement parent)
        {
            return;
        }

        e.Handled = true;
        parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
        });
    }

    // カーソルの下の要素から element までの間に、その向きへまだ動ける ScrollViewer が無ければ true。
    private static bool IsAtEdge(DependencyObject? source, UIElement element, int delta)
    {
        for (DependencyObject? node = source; node is not null; node = GetParent(node))
        {
            if (node == element)
            {
                return true;
            }

            if (node is ScrollViewer viewer && CanScroll(viewer, delta))
            {
                return false;
            }
        }

        // element にたどり着かないのは、ComboBox のドロップダウンなどポップアップの中である。内側に任せる。
        return false;
    }

    private static bool CanScroll(ScrollViewer viewer, int delta) =>
        delta < 0
            ? viewer.VerticalOffset < viewer.ScrollableHeight
            : viewer.VerticalOffset > 0;

    // Run などの文字の要素は Visual ではないため、論理ツリーで親を取る。
    private static DependencyObject? GetParent(DependencyObject node) =>
        node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
}
```

`Delta` は下へ回すと負、上へ回すと正になる。
`CanScroll` は、下向きなら下端に達していないか、上向きなら上端に達していないかを見ている。

使う側は、`ScrollViewer` の中に置いた一覧コントロールに付けるだけでよい。
`local` は、`NestedWheel` を置いた名前空間を指す `xmlns:local` の接頭辞である。

```xml
<ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name"
         local:NestedWheel.ForwardAtEdge="True" />
```

すべての項目が見えている一覧では外側が動き、項目が収まらない一覧では内側が先に動いて、端に来た次の目盛りから外側が動く。
付ける相手は一覧コントロールであり、外側の `ScrollViewer` ではない。

---

## 常に転送すると内側がホイールで動かなくなる

`PreviewMouseWheel` を受けて無条件に外側へ渡す書き方もある。
上の `OnPreviewMouseWheel` から `IsAtEdge` の条件を外したものに当たる。
転送なし・常に転送・端だけ転送の 3 つを、同じ条件で比べた。

{% include tables/articles/wpf-nested-scrollviewer-mousewheel/wheel-forwarding-comparison.ja.md %}

ホイールを 1 目盛り回したときの、内側と外側の VerticalOffset の変化。
内側は、TextBox と RichTextBox の行ではそのコントロール、ComboBox の行ではドロップダウンの ScrollViewer を読んだ。
内側の変化の単位は、TreeView・TextBox・RichTextBox の行ではピクセル、ほかの行では項目である。
上向きの行は、外側を先に 20 ピクセル下げてから回したため、外側は上端までの 20 だけ動いている。
計測の方法と環境は前の表と同じ。
{: .table-caption}

常に転送すると、`Height=90` の `ListBox` や `DataGrid` は、スクロールできる位置にいてもホイールで動かない。
項目の中に置いた複数行の `TextBox` と、`ComboBox` の開いたドロップダウンも動かなくなる。
ドロップダウンは別ウィンドウに表示されるが、`PreviewMouseWheel` は一覧コントロールにも届くためである。

`ForwardAtEdge` では、これらは転送なしのときと同じく内側が動く。
ドロップダウンを下端まで動かした後も、外側は動かない。

ただし、項目の中に置いた `RichTextBox` は、表のとおり、スクロールできる位置にいても動かず、外側が動く。
イベントの発生元が `Run` や `FlowDocument` になり、論理ツリーで親をたどると、テンプレートの中の `ScrollViewer` を通らないためである。
項目の中に `RichTextBox` を置く一覧には、この添付プロパティを付けない。

---

## VerticalScrollBarVisibility を Disabled にしても外側へは渡らない

一覧の側のスクロールを無効にすれば外側が動く、とも考えられる。

```xml
<ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name"
         ScrollViewer.VerticalScrollBarVisibility="Disabled" />
```

しかし最初の表のとおり、この `ListBox` の上でも `Handled` は `True` になり、外側は動かない。
`Disabled` にしても、テンプレートの中の `ScrollViewer` は残るためである。
さらに、`Height=90` と組み合わせると、スクロールバーが出ないままホイールで内側が動いた（比較の表の `VerticalScrollBarVisibility=Disabled` の行）。
`Border` を入れただけの `ScrollViewer` は、`Disabled` ではホイールで動かないが、`Handled` は `True` で、外側も動かない（最初の表）。

---

## 代替案・比較: ItemsControl への変更と常に転送

| 方法 | 一覧の中のホイール | 追加のコード | 適するケース |
|---|---|---|---|
| `NestedWheel.ForwardAtEdge` | 動く。端に来ると外側が動く | 添付プロパティ | 一覧に高さの上限がある、または項目の中に `TextBox` や `ComboBox` がある（`RichTextBox` は除く） |
| 常に転送 | 動かない | `PreviewMouseWheel` のハンドラー | 一覧がすべての項目を表示していて、項目の中にもスクロールする部品が無い |
| `ItemsControl` に替える | 対象外（`ScrollViewer` を持たない） | 不要 | `ListBox` に並べているだけで、項目を選択する必要が無い |

画面全体を `ScrollViewer` で囲む必要が無ければ、一覧を `Grid` の `*` 行に置いて一覧だけをスクロールさせるほうがよい。
高さを指定しない `ListBox` を外側の `ScrollViewer` に入れると、項目の仮想化も働かなくなる。
この 2 点は [WPF で ScrollViewer がスクロールしない原因と解決方法](/ja/articles/wpf-scrollviewer-not-scrolling/) で扱っている。

---

## 入れ子のスクロールには ForwardAtEdge を第一候補にする

`ListBox` に並べているだけで選択が要らない一覧なら `ItemsControl` に替え、それ以外の一覧には、項目の中に `RichTextBox` が無ければ `NestedWheel.ForwardAtEdge` を付ける。
常に転送する書き方は、後から一覧に高さの上限を付けたり、項目に `ComboBox` を足したりした時点で、その中がホイールで動かなくなる。
`ForwardAtEdge` は一覧に高さの上限があってもなくても同じ書き方で済む。

本記事で扱ったのは、縦方向のホイールと既定のテンプレートの標準コントロールである。
項目の中に別の一覧や `ScrollViewer` を置く構成と、閉じた `ComboBox` の選択をホイールで切り替える操作は扱っていない。
横方向のスクロールと、タッチパッドやタッチの操作は測っていない。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11
- 対象コントロール・機能: `ScrollViewer` の中に置いた `ItemsControl`・`ListBox`・`ListView`・`DataGrid`・`TreeView`・複数行の `TextBox`・`ScrollViewer` と、`ListBox` の項目の中に置いた `TextBox`・`RichTextBox`・`ComboBox`
- アーキテクチャ: MVVM。ホイールの転送は添付プロパティに置き、ビューモデルは項目を渡すだけにした
- 計測の方法: `tools/screenshot-capture` の `NestedScrollViewerWheelScene` で、条件ごとにウィンドウを表示し、カーソルを動かして `SendInput` でホイールを 1 目盛り回した。
  その前後の内側と外側の `VerticalOffset` と、外側の `ScrollViewer` の直下の `StackPanel` に届いた `MouseWheel` の `Handled` を記録した。

---

<!-- 関連記事 -->
- [WPF で ScrollViewer がスクロールしない原因と解決方法](/ja/articles/wpf-scrollviewer-not-scrolling/)：スクロールバーそのものが出ない場合の原因と、`Grid` の `*` 行に置く構成
- [WPF で UI 仮想化が効かなくなる条件と切り分け方](/ja/articles/wpf-ui-virtualization-lost-conditions/)：`ScrollViewer` の中に一覧を置くと項目がすべて生成される条件
