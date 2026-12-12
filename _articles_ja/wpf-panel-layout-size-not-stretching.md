---
layout: article-ja
title: "WPF の Grid・StackPanel・DockPanel で要素が伸びない原因を LayoutSlot で切り分ける"
date: 2026-12-04
category: WPF
image: /images/articles/wpf-panel-layout-size-not-stretching/symptoms.png
excerpt: "TextBox が伸びない、文字が折り返さずにはみ出す症状は、要素自身の設定か親パネルが割り当てる領域で起きる。ActualWidth と LayoutSlot を比べて原因の側を決める手順と、Auto 列・StackPanel・DockPanel の順序の直し方を実測で示す。"
---

WPF で入力画面を組むと、`TextBox` が横いっぱいに伸びない、`TextWrapping="Wrap"` を付けた文字が折り返さずに枠の外へ切れる、`*` の列に置いた `TextBox` が消える、といった症状が出ることがある。
親が割り当てる領域が狭いままなら、`HorizontalAlignment="Stretch"` を書き足しても変わらない。
`Stretch` は親が割り当てた領域を埋めるだけで、領域そのものを広げないためである。

本記事では、症状の出る構成を幅 320 の領域で実測し、要素の `ActualWidth` と、親が割り当てた領域の 2 つの値から原因の側を切り分ける手順と、原因別の直し方を示す。
対象は WPF（.NET 10）で、.NET Framework 4.8 では測っていない。

---

## 問題

次の 4 つの構成は、それぞれ別の枠に置くもので、どれも XAML にエラーが無い。

```xml
<!-- 1. 横向きの StackPanel -->
<StackPanel Orientation="Horizontal">
  <TextBlock Text="Name:" Margin="0,0,8,0" />
  <TextBox x:Name="Target" Text="Name" />
</StackPanel>

<!-- 2. TextBox を先に書いた DockPanel -->
<DockPanel>
  <TextBox x:Name="Target" Text="Name" />
  <Button x:Name="BrowseButton" Content="Browse..." DockPanel.Dock="Right" />
</DockPanel>

<!-- 3. Auto 列に長い文字を置いた Grid -->
<Grid>
  <Grid.ColumnDefinitions>
    <ColumnDefinition Width="Auto" />
    <ColumnDefinition Width="*" />
  </Grid.ColumnDefinitions>
  <TextBlock x:Name="Label" Text="Enter the customer name exactly as it is written on the contract." />
  <TextBox x:Name="Target" Grid.Column="1" Text="Name" />
</Grid>

<!-- 4. 横向きの StackPanel に置いた TextWrapping="Wrap" の TextBlock -->
<StackPanel Orientation="Horizontal">
  <TextBlock x:Name="Target" TextWrapping="Wrap"
             Text="Enter the customer name exactly as it is written on the contract." />
</StackPanel>
```

`x:Name` は計測で要素を探すために付けたもので、表示には関係しない。
4 つを内側の幅が 320 の枠に 1 つずつ入れて実行すると、次のように表示される。

<figure class="article-figure">
  <img src="/images/articles/wpf-panel-layout-size-not-stretching/symptoms.png" alt="内側の幅が 320 の 4 つの枠。横向きの StackPanel の TextBox は文字の幅しかなく、DockPanel では TextBox が狭く Button が残りを埋め、Auto 列に長い文字を置いた Grid では右の TextBox が見えず、横向きの StackPanel の TextBlock は折り返さずに右端で切れている" width="461" height="283" loading="lazy">
  <figcaption>上の XAML の 4 つの構成を、上から順に内側の幅が 320 の枠に入れたもの（.NET 10 / Windows 11、既定のテーマ、表示スケール 100%）。</figcaption>
</figure>

- 横向きの `StackPanel` に置いた `TextBox` は、入っている文字の幅しかない
- `DockPanel` で `TextBox` の後ろに `Button`（`DockPanel.Dock="Right"`）を書くと、`TextBox` が狭く、`Button` が残りの幅をすべて埋める
- `Grid` の `Auto` 列に長い文字を置くと、隣の `*` 列の `TextBox` が見えなくなる
- 横向きの `StackPanel` に置いた `TextWrapping="Wrap"` の `TextBlock` は折り返さず、枠の右端で切れる

どの構成にも、要素の `HorizontalAlignment` は書いていない。
既定の `Stretch` のまま、横に伸びていない。

---

## 症状から絞り込めること

要素の大きさは、要素自身の設定（`HorizontalAlignment`・`Width` など）と、親のパネルが割り当てる領域の 2 段で決まる。
どちらで狭くなっているかは、要素の `ActualWidth` と、親が割り当てた領域（`LayoutInformation.GetLayoutSlot` が返すレイアウトスロット）を比べれば決まる。

WPF のレイアウトは 2 段で進む。
親はまず子を測り（Measure）、子が求める大きさ（`DesiredSize`）を受け取る。
次に親は子へ領域を割り当て（Arrange）、子はその領域の中で `HorizontalAlignment` と `Margin` に従って自分の大きさと位置を決める。
2 段目で親が割り当てた領域がレイアウトスロットで、`LayoutInformation.GetLayoutSlot` で読める（[レイアウト](https://learn.microsoft.com/ja-jp/dotnet/desktop/wpf/advanced/layout)）。

親がどれだけの領域を割り当てるかは、パネルの種類と方向で違う。
[StackPanel と DockPanel の選び方](https://learn.microsoft.com/ja-jp/dotnet/desktop/wpf/controls/how-to-choose-between-stackpanel-and-dockpanel)は、`StackPanel` が積む方向に無限大（`Double.PositiveInfinity`）で子を測ると書いている。
[Grid クラス](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.controls.grid)の解説は、`Width` が `Auto` の列に置いた子は制限なしで測られると書いている。

実測では、症状と原因の候補が次のように対応した。

| 症状 | 原因の候補 |
|---|---|
| 横に伸びない | 要素の `HorizontalAlignment`・`Width`・`MaxWidth`（`HorizontalAlignment` は暗黙のスタイルからの設定でも同じ）、`Auto` 列、横向きの `StackPanel`、`DockPanel` で最後ではない子、親の `Grid` 自体が伸びていない |
| 縦に伸びない | 縦向きの `StackPanel`（既定の向き） |
| `*` 列の要素の幅が 0 になる | 同じ `Grid` の `Auto` 列が幅を使い切っている |
| `TextWrapping="Wrap"` でも折り返さない | 横向きの `StackPanel`、`HorizontalScrollBarVisibility="Auto"` の `ScrollViewer`、`Auto` 列 |

折り返しの症状は、`TextBlock` が見えている幅より広い幅で測られたことを示している。
`TextBlock` は測られた幅を超えたところで折り返すため、その幅が表示される幅より広ければ、表示される幅では折り返さない。

---

## 切り分けの手順

### ActualWidth と LayoutSlot を比べる

幅 320・高さ 160 の領域に各構成を置き、名前を付けた要素の値を読んだ。
`DesiredSize` は Measure で子が求めた大きさ、`LayoutSlot` は Arrange で親が割り当てた領域である。

{% include tables/articles/wpf-panel-layout-size-not-stretching/size-by-layout.ja.md %}

幅 320・高さ 160 の `Border` の中に各構成を置いて読んだ値（.NET 10 / Windows 11、既定のテーマ、表示スケール 100%、Release ビルド）。`TextBox` の文字は `Name` と `Address line`、`TextBlock` の文字は 65 字の英文である。
{: .table-caption}

幅が減るのは、各段の次の 2 か所である。

- **親の `ActualWidth` → 子の `LayoutSlot`。**
  親が子に割り当てる幅で、パネルの種類と配置で決まる。
  `Auto` 列・横向きの `StackPanel`・`DockPanel` で最後ではない子は、ここで内容の幅になった（`LayoutSlot` も 37.7）。
- **子の `LayoutSlot` → 子の `ActualWidth`。**
  子が自分で縮む幅で、子自身の `HorizontalAlignment`・`Width`・`MaxWidth`・`Margin` で決まる。
  `HorizontalAlignment=Left`（直接書いたものと、暗黙のスタイルが設定したもの）・`Width=100`・`MaxWidth=100` の行は、`LayoutSlot` が 320 のまま、`ActualWidth` だけが狭くなった。

要素からウィンドウまでの各段をこの 2 か所で見ていき、**祖先の側から見て、意図せずに最初に幅が減った箇所**を直す。
ウィンドウの枠、`*` 列どうしの比率による分け合い、`Margin` のように、意図した減り方は除く。
本記事の例では、最初に幅が減った箇所より下の減り方は、その結果だった。
たとえば「`StackPanel Horizontal > Grid * | *`」の行では、`Grid` の `LayoutSlot` が 108.4 に減っており、その中の 2 つの `*` 列の `TextBox` は 37.7 と 70.7 になった。
`*` 列が狭いのは `Grid` が狭いためで、直す箇所は `Grid` に 108.4 しか割り当てていない `StackPanel` である。
同じ `Grid` に `HorizontalAlignment="Left"` を付けた行では、`Grid` の `LayoutSlot` は 320 のまま `ActualWidth` が 108.4 になっており、直す箇所は `Grid` 自身の設定である。
なお、`Auto` 列が幅を使ったせいで `*` 列が減った場合は、比率による分け合いではないので、除かずに原因として扱う。

`ActualWidth` が `LayoutSlot` より大きい行（表の「同上、Auto 列に MaxWidth=120」の `TextBlock`）は、幅が減った箇所ではないので、この判定には使わない。

`DesiredSize` は、この判定に使わない。
`Grid` に置いた `TextBox` は `DesiredSize` が 37.7 x 18 のまま、`ActualWidth` は 320 になった。
`DesiredSize` は子が求めた大きさで、割り当てられた後の大きさではない。

### 祖先を順にたどる LayoutTrace

要素からウィンドウまでの値を 1 つずつ調べるのは手間がかかる。
そこで、要素からウィンドウまでの祖先をたどり、各要素の `ActualWidth`・`LayoutSlot`・`HorizontalAlignment`・`Width` を 1 行ずつ書き出す添付プロパティを作る。
ビューのコードビハインドを使わずに、XAML への追記だけで調べられる。

```csharp
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MyApp.Diagnostics;

public static class LayoutTrace
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(LayoutTrace),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element) => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value) => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element)
        {
            element.Loaded -= OnLoaded;
            if ((bool)e.NewValue)
            {
                element.Loaded += OnLoaded;
            }
        }
    }

    private static void OnLoaded(object sender, RoutedEventArgs e)
    {
        foreach (string line in Describe((FrameworkElement)sender))
        {
            Trace.WriteLine(line);
        }
    }

    // 要素からウィンドウまでの祖先を 1 行ずつ書き出す。
    public static IEnumerable<string> Describe(FrameworkElement element)
    {
        for (DependencyObject? current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is not FrameworkElement fe)
            {
                continue;
            }

            Rect slot = LayoutInformation.GetLayoutSlot(fe);
            string name = string.IsNullOrEmpty(fe.Name) ? fe.GetType().Name : $"{fe.GetType().Name} {fe.Name}";
            yield return string.Create(
                CultureInfo.InvariantCulture,
                $"{name}: Actual={fe.ActualWidth:0.#}x{fe.ActualHeight:0.#}, Slot={slot.Width:0.#}x{slot.Height:0.#}, HorizontalAlignment={fe.HorizontalAlignment}, Width={(double.IsNaN(fe.Width) ? "Auto" : fe.Width.ToString("0.#", CultureInfo.InvariantCulture))}");

            if (fe is Window)
            {
                yield break;
            }
        }
    }
}
```

`IsEnabled` を `False` に戻したときは `Loaded` のハンドラーを外す。
`Debug.WriteLine` ではなく `Trace.WriteLine` を使うのは、Release ビルドでも出力を消さないためである。
`Debug.WriteLine` には `[Conditional("DEBUG")]` が付いており、`DEBUG` シンボルを定義しないビルドでは呼び出しごと消える（[Debug.WriteLine](https://learn.microsoft.com/ja-jp/dotnet/api/system.diagnostics.debug.writeline)）。
`Trace` の出力は、既定では `DefaultTraceListener` に書かれる（[Trace クラス](https://learn.microsoft.com/ja-jp/dotnet/api/system.diagnostics.trace)）。
本記事の計測では、`Trace.Listeners` にリスナーを足して、Release ビルドで書かれた行を読み取った。

`Window` の開始タグに `xmlns:diag="clr-namespace:MyApp.Diagnostics"` を足し、調べたい要素に `diag:LayoutTrace.IsEnabled="True"` を付ける。
次の XAML は `Window` の中身で、表の「`StackPanel Horizontal > Grid * | *`」と同じ構成である。

```xml
<StackPanel Orientation="Horizontal">
  <Grid>
    <Grid.ColumnDefinitions>
      <ColumnDefinition Width="*" />
      <ColumnDefinition Width="*" />
    </Grid.ColumnDefinitions>
    <TextBox x:Name="NameBox" Text="Name"
             diag:LayoutTrace.IsEnabled="True" />
    <TextBox Grid.Column="1" Text="Address line" />
  </Grid>
</StackPanel>
```

`Loaded` が発生した時点で、`NameBox` から `Window` までの各要素が出力される。
計測では、この時点の値が、レイアウトが落ち着いてから読み直した値と一致した。

{% include tables/articles/wpf-panel-layout-size-not-stretching/layout-trace-star-in-stackpanel.ja.md %}

上の XAML を幅 320・高さ 160 の `Border` に置き、`Loaded` で `Trace` に書かれた行を区切って並べたもの（.NET 10 / Windows 11、既定のテーマ、表示スケール 100%、Release ビルド）。表の 1 行目が `NameBox` で、下の行ほど祖先である。`Width` が 320 の `Border` が計測の領域で、それより下の行は計測用のウィンドウの要素である。
{: .table-caption}

祖先の側（表の下）から見ていくと、`Window` の 336 から `Border` の 320 への差はウィンドウの枠の分で、原因ではない。
計測の領域の `Border` から `StackPanel` までは幅 320 で、次の `Grid` で `Slot` が 108.4 に減っている。
これが意図せずに最初に幅が減った箇所で、親の `StackPanel` が `Grid` に 108.4 しか割り当てていない。
`NameBox` が 37.7 なのはその結果なので、直す箇所は `NameBox` でも `Grid` でもなく、`Grid` を囲む横向きの `StackPanel` である。

---

## 原因別の対処

### 要素自身の HorizontalAlignment・Width・MaxWidth

`ActualWidth` が `LayoutSlot` より狭いときは、要素の `HorizontalAlignment`・`Width`・`MaxWidth` を見る。
`HorizontalAlignment` は、XAML に書いていなくても、暗黙のスタイル（`TargetType` だけを指定した `Style`）が設定していることがある。
表の「暗黙のスタイルで `HorizontalAlignment=Left`」の行は、要素に何も書かずに、直接書いた行と同じ 37.7 になった。
`LayoutTrace` が書く `HorizontalAlignment` は実際の値なので、この構成で走らせると `Left` と出た。
値がスタイルから来たのか、要素に直接書いたのかは、`LayoutTrace` の出力では区別できない。

### Grid の Auto 列

`Auto` 列は、列の中の要素が求める幅だけを割り当てる。
横に伸ばしたい要素は `*` 列に置き、`Auto` 列にはラベルのように幅が内容で決まる要素だけを置く。
表の「`Grid Auto | *`（Auto 列にラベル `Name:`）、`TextBox` は `*` 列」の行では、ラベルの残りの 277.7 が `TextBox` に割り当てられた。

### 横向きの StackPanel

横向きの `StackPanel` は、子に内容の幅しか割り当てない。
ラベルと入力欄を横に並べて入力欄を伸ばしたいときは、`StackPanel` ではなく `Auto` と `*` の列を持つ `Grid` を使う。
縦向き（既定）の `StackPanel` では逆に、幅は 320 に伸び、高さが内容の 18 になった。
縦向きの `StackPanel` に置いた `ScrollViewer` がスクロールしない問題も同じ仕組みで起きる（[WPF で ScrollViewer がスクロールしない原因と解決方法](/ja/articles/wpf-scrollviewer-not-scrolling/)）。

### DockPanel の子の順序

`DockPanel` は、`LastChildFill`（既定は `True`）のとき最後の子に残りの領域を割り当てる（[DockPanel.LastChildFill](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.controls.dockpanel.lastchildfill)）。
`TextBox` の後ろに `Button`（`Dock="Right"`）を書くと、`TextBox` は内容の幅（37.7）になり、最後の子の `Button` が残りの 282.3 を埋めた。
残りを埋めたい要素は最後に書く。
`Button` を先に書くと、`TextBox` が 270.1 に伸びた。

### 親の Grid が伸びていない

`Grid` が横向きの `StackPanel` の中にあるか、`Grid` に `HorizontalAlignment="Left"` が付いていると、`Grid` の `ActualWidth` は 108.4 で、2 つの `*` 列の `TextBox` は 37.7 と 70.7 になった。
`*` 列どうしで等分されず、それぞれ内容の幅になっている。
同じ `Grid` を直接置いた行では、`Grid` が 320 になり、2 つの `*` 列の `TextBox` は 160 ずつになった。
`Grid` を囲む `StackPanel` を外すか、`Grid` の `HorizontalAlignment` を既定の `Stretch` に戻す。

### Auto 列が `*` 列を押しつぶす

`Auto` 列は、要素が求める幅を、`Grid` の幅を超えてでも割り当てる。
長い文字を置くと、`Auto` 列の `TextBlock` の `LayoutSlot` は 335.7 になって `Grid` の幅 320 を超え、`*` 列の `TextBox` の `ActualWidth` は 0 になった。
ラベルの長さが決まらない列には、`ColumnDefinition` に `MaxWidth` を付けて上限を決める。
`MaxWidth="120"` を付けると、`TextBlock` の `LayoutSlot` が 120 になり、残りの 200 が `*` 列に渡った。
このとき `TextBlock`（`TextWrapping` は既定の `NoWrap`）の `ActualWidth` は 335.7 のままで、`LayoutSlot` の 120 より広い。

### TextWrapping が効かない

横向きの `StackPanel`、`HorizontalScrollBarVisibility="Auto"` の `ScrollViewer`、`Grid` の `Auto` 列の中では、`TextBlock` の幅が 320 を超えて 335.7 になり、`DesiredSize` の高さは 1 行分の 16 だった。
`Grid` に直接置くと幅 320 で折り返し、`DesiredSize` の高さは 2 行分の 31.9 になった。
折り返したい `TextBlock` は、`Grid` に直接置くか、実装例のように列をまたがせて、幅の決まる場所に置く。

---

## 実装例

ラベル・入力欄・参照ボタン・説明文を持つ入力欄を、ここまでの対処を組み合わせて組む。
ビューモデルは `Name`・`ContractFile`・`Note` の文字列と `BrowseCommand` を持つものとし、ビューは XAML のバインドだけで動かす。

```xml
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
```

ラベルは `Auto` 列に置き、`MaxWidth` で上限を決めた。
入力欄は `*` 列に置き、参照ボタンを持つ行は `DockPanel` で `Button` を先に書いた。
説明文は 2 列にまたがせて、`Grid` の幅で折り返させる。
`x:Name` は計測で要素を探すために付けたもので、動作には要らない。

{% include tables/articles/wpf-panel-layout-size-not-stretching/example-form.ja.md %}

上の XAML を幅 320・高さ 160 の `Border` に置いて読んだ値（.NET 10 / Windows 11、既定のテーマ、表示スケール 100%、Release ビルド）。`Note` は 65 字の英文、`Name` は `Contoso Ltd.`、`ContractFile` は `C:\contracts\contoso.pdf` である。`DesiredSize` と `LayoutSlot` には `Margin` が含まれる。
{: .table-caption}

`NameBox` は、`Margin` を除いた幅 296 からラベルの列を引いた 242.8 に伸びた。
`FileBox` は、そこから `Button` と間隔を除いた 188.9 になった。
`NoteText` は幅 296 で 2 行に折り返した。

---

## LayoutTrace の扱い、Margin による差、測っていないパネル

- `LayoutTrace` は切り分けのための道具で、調べ終わったら XAML から外す。書くのは `Loaded` の時点の値だけで、ウィンドウの大きさを変えた後の値は書かない。`Loaded` はシステムのテーマの変更などで再び発生することがあり（[FrameworkElement.Loaded](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.frameworkelement.loaded)）、そのたびに同じ要素の行が書かれる。
- `LayoutTrace` がたどるのはビジュアルツリーなので、`Window` の既定のテンプレートの `Border` や `AdornerDecorator` など、XAML に書いていない要素も出力される。
- `Margin` も `LayoutSlot` から `ActualWidth` までの間で幅を減らす。実装例の表では、`BrowseButton` の `ActualWidth` が `LayoutSlot` の幅より左の `Margin` の 4 だけ狭く、`NameBox` の `ActualHeight` が `LayoutSlot` の高さより下の `Margin` の 6 だけ低かった。この差は原因ではない。
- 本記事で測ったのは `Grid`・`StackPanel`・`DockPanel`・`ScrollViewer` だけである。`Canvas`・`WrapPanel`・`UniformGrid` では測っていない。

---

## ActualWidth と LayoutSlot を比べて、直す側を決める

要素が伸びないときは、`HorizontalAlignment="Stretch"` を書き足す前に、要素からウィンドウまでの `ActualWidth` と `LayoutSlot` を比べ、ウィンドウの枠・`*` 列どうしの比率による分け合い・`Margin` を除いて、祖先の側から見て最初に幅が減った箇所を探す。
`Auto` 列が幅を使ったせいで `*` 列が減った場合は、原因として扱う。
親の `ActualWidth` から子の `LayoutSlot` で減っていれば親のパネルを、子の `LayoutSlot` から `ActualWidth` で減っていれば子自身の `HorizontalAlignment`・`Width`・`MaxWidth` を直す。
入力画面の行は、横向きの `StackPanel` ではなく `Auto` と `*` の列を持つ `Grid` で組み、長さの決まらない `Auto` 列には `MaxWidth` を付ける。
`DockPanel` では残りを埋めたい要素を最後に書き、折り返したい `TextBlock` は幅の決まる場所に置く。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11
- 対象コントロール・機能: `Grid`・`StackPanel`・`DockPanel`・`ScrollViewer` と、その中に置いた `TextBox`・`TextBlock`・`Button`
- アーキテクチャ: XAML だけで組む。
  切り分けに使う `LayoutTrace` は添付プロパティで、ビューのコードビハインドには `InitializeComponent` 以外を書かない。
- 計測の方法: 計測は `tools/screenshot-capture` の `PanelLayoutSizeScene` で行い、本文と同じ XAML を表示して値を読んだ。
  本文に XAML を載せていない構成は、表の「レイアウト」の列に構成を書いた。
  XAML はシーン（`tools/screenshot-capture/Scenes/PanelLayoutSizeScene.cs`）にある。
  幅 320・高さ 160 の `Border` の中に各構成を置き、テーマは既定（Fluent テーマは使わない）、表示スケールは 100%。
  計測は Release ビルドで行った。
  計測したのは上記の検証環境だけで、.NET Framework 4.8 では測っていない。

---

## 関連記事

- [WPF で ScrollViewer がスクロールしない原因と解決方法](/ja/articles/wpf-scrollviewer-not-scrolling/)
- [Grid（WPF 標準コントロールデモアプリ）](/ja/apps/wpf-standard-control-demo/panels.html#grid)
- [StackPanel（WPF 標準コントロールデモアプリ）](/ja/apps/wpf-standard-control-demo/panels.html#stackpanel)
- [DockPanel（WPF 標準コントロールデモアプリ）](/ja/apps/wpf-standard-control-demo/panels.html#dockpanel)
