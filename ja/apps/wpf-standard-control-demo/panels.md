---
layout: control-demo
permalink: /ja/apps/wpf-standard-control-demo/panels.html
title: "レイアウトのパネル"
seo_title: "WPF Grid・StackPanel・DockPanel・WrapPanel・UniformGrid・Canvas の選び方"
badge: "Layout"
lead: "WPF の子を並べるパネル 6 種（Grid・StackPanel・DockPanel・WrapPanel・UniformGrid・Canvas）を、子に渡す大きさと、収まらない子の扱いで比べます。各パネルの挙動は、測っていないと明記した箇所を除き、.NET 10 で実際に動かして確かめたものです。"
description: "WPF の Grid・StackPanel・DockPanel・WrapPanel・UniformGrid・Canvas を .NET 10 で実測して比較。子に渡す大きさ、収まらない子の扱い、空いた場所のクリック、ZIndex を並べ、用途に合うパネルの選び方を示します。"
---

## どのパネルを選ぶか

パネルの違いは、子にどれだけの大きさを渡すかと、子が収まらないときにどうするかに出ます。6 つのパネルで測った結果と、そこから言える向く用途を並べると、次のようになります。

| パネル | 子に渡す大きさ | 収まらない子・範囲外の指定 | 向く用途 |
|---|---|---|---|
| [Grid](#grid) | 行と列の大きさ。`*` の列は、横向きの StackPanel の中のように Grid が内容の幅で置かれると比率が崩れる | 範囲外の行・列の番号は、最後の行・列に丸められる | 画面の骨組み、ラベルと入力欄の表 |
| [StackPanel](#stackpanel) | 並べる方向には無限 | 折り返さず、パネルの端で切れる | 数個のボタンなどの短い並び |
| [DockPanel](#dockpanel) | 先に書いた子が残した領域 | 収まらない場合は測っていない。子は書いた順に端を取り、最後の子が残りを埋める | ツールバー・ステータスバー・サイドペインの外枠 |
| [WrapPanel](#wrappanel) | 子自身の大きさ。`VerticalAlignment` が `Stretch` の子は、行で最も高い子の高さまで伸びる（`ItemWidth`・`ItemHeight` で枠をそろえられる） | 次の行へ折り返す。枠より大きい子は切れる | タグや短いボタンの並び |
| [UniformGrid](#uniformgrid) | すべて同じ大きさのセル | `Rows` と `Columns` の両方を決めると、余った子はグリッドの外に置かれる | 同じ大きさのボタンの盤面、カレンダー |
| [Canvas](#canvas) | 無限（子は自分の大きさのまま） | 既定では切れず、Canvas の外の部分もヒットテストに当たる（`ClipToBounds` の既定値は `False`） | 座標で置く図形、隅に置くバッジ |

子を領域いっぱいに伸ばしたいときは、Grid のセル、DockPanel の最後の子、UniformGrid のセルに置きます。StackPanel は並べる方向には伸ばさず、Canvas はどちらの方向にも伸ばしません。300 × 200 の Canvas では、`HorizontalAlignment="Stretch"` の Border は文字の幅のまま、`VerticalAlignment="Stretch"` の Border は高さ 15.96 のままでした。

スクロールさせる一覧は、縦の StackPanel の中に入れません。縦の StackPanel に入れた 1000 項目の ListBox は高さが 19964 になってスクロールせず、1000 個すべての項目を作りました。一覧の高さは Grid の行などで限ります。長い一覧の `ItemsPanel` を WrapPanel にすることも避けます。WrapPanel は仮想化しないので、ListBox の `ItemsPanel` にすると 1000 項目すべてが作られました。

要素が思った大きさにならないときに、要素自身の設定と親パネルの割り当てのどちらが原因かを切り分ける手順は、記事「[WPF の Grid・StackPanel・DockPanel で要素が伸びない原因を LayoutSlot で切り分ける](/ja/articles/wpf-panel-layout-size-not-stretching/)」にまとめています。

## 6 つのパネルに共通すること

### 空いた場所はクリックに反応しない

パネルの `Background` の既定値は `null` です。このとき、子の無い場所はヒットテストに当たらず、クリックはパネルの後ろの要素に届きます。`Transparent` を設定すると、同じ場所でパネルが当たりました。StackPanel と DockPanel では色（`AliceBlue`）でも測り、同じ結果でした。色を塗らずに領域全体でクリックを受けたい場合は `Transparent` を設定します。6 つすべてで測りました。

| パネル | 調べた場所 | `Background` が `null` | `Transparent` |
|---|---|---|---|
| Grid | 空いている部分 | 背後の要素 | Grid |
| StackPanel | 高さ 30 の空のパネルの中央 | （なし） | パネル |
| DockPanel | `LastChildFill="False"` で残った場所 | （なし） | パネル |
| WrapPanel | 2 つのラベルの間 | （なし） | パネル |
| UniformGrid | 2 列に 1 つだけ置いたときの空いたセル | （なし） | グリッド |
| Canvas | (0, 0) に子を置いた 200 × 100 の Canvas の、子の無い (150, 50) | （なし） | Canvas |

Grid だけは、Grid の後ろに別の要素を置いて測ったので、`null` のときにその要素に当たりました。ほかのパネルは後ろに要素を置かずに測ったので、何も当たっていません。

### ZIndex は同じパネルの子どうしでだけ効く

子が重なったときは、`Panel.ZIndex` の大きい子が上に描かれます。6 つのパネルすべてで同じでした。同じ値なら後に書いた子が上になることは、Grid と Canvas で確かめました。StackPanel・DockPanel・WrapPanel・UniformGrid では、2 つのラベルを重ね、`ZIndex` が 1 つ目 1・2 つ目 2 なら 2 つ目が、1 つ目 3・2 つ目 2 なら 1 つ目が上になりました。Canvas では、`ZIndex` 0 の四角形 A と 1 の B は B が上、A を 2 にすると A が上、両方 0 では後に書いた B が上でした。Grid では、先の子に `ZIndex="1"` を設定すると手前に来ました。

比べられるのは同じパネルの子どうしだけです。入れ子の Grid の中の要素に `ZIndex="100"` を設定しても、入れ子の Grid の後にある兄弟要素より手前には出ず、入れ子の Grid 自体の `ZIndex` を上げると手前に出ました。StackPanel でも、内側のパネルの子に `ZIndex="100"` を付けても、内側のパネルの兄弟（`ZIndex` 0）より下のままでした。読み込み中の表示を内容と同じ Grid のセルに重ねるオーバーレイは、このしくみで作ります。

## Grid {#grid}

Grid は子要素を行と列に並べるパネルです。行の高さと列の幅は、固定値、内容に合わせる <code>Auto</code>、残りのスペースを比率で分ける <code>*</code> のいずれかで決めます。

### 3 種類のサイズ指定が幅を分け合うしくみ

Grid は行を `RowDefinition`、列を `ColumnDefinition` で定義し、子要素は添付プロパティ `Grid.Row` と `Grid.Column`（0 始まり）でセルを選びます。3 種類のサイズ指定は組み合わせて使えます。幅 440 の Grid に `Auto` \| `80` \| `1*` \| `2*` の 4 列を定義し、各列に幅 60 の内容を置くと、列幅は 60 / 80 / 100 / 200 になりました。`*` の 2 列は、残りの 300 を 1:2 で分けています。同じ Grid を幅 740 に広げると、変わったのは `*` の 2 列だけで、200 / 400 になりました。

`MinWidth` と `MaxWidth` は、固定値の列だけでなく `Auto` 列にも効きます。内容の幅が 60 の `Auto` 列に `MaxWidth="30"` を設定すると、列幅は 30 になりました。`Width` が `MinWidth` を下回ると `MinWidth` まで広がり、デモアプリの初期値 `Width="25" MinWidth="30" MaxWidth="100"` では列幅は 30 になりました。`MinWidth` と `MaxWidth` が矛盾するときは `MinWidth` が優先され、`MinWidth="100" MaxWidth="50"` では 100 になりました。行の高さも同じ規則で決まります。デモアプリの初期値（`Height="20" MinHeight="10" MaxHeight="100"`）では高さ 20、`Height="5" MinHeight="10"` では 10、内容の高さが 40 の `Auto` 行に `MaxHeight="15"` を設定すると 15 になりました。

`Auto` と `*` が交差すると、子要素が測り直されることがあります。列が `Auto`, `*`、行が `*`, `Auto` の 2 × 2 の Grid では、`Auto` 列と `*` 行が交わるセルの子要素が初回レイアウトで 2 回測られました。固定値だけ、`Auto` だけ、`*` だけの場合は、どの子要素も 1 回でした。測るのに時間のかかる子要素を置くときに影響します。

### 子要素がどのセルに置かれるか

`Grid.Row` と `Grid.Column` の既定値はどちらも 0 なので、指定しなかった子要素はすべて最初のセルに置かれて重なります。範囲外の値を指定してもエラーにはなりません。

- 定義した数を超える番号は、最後の列・行に置かれます。2 × 2 の Grid で `Grid.Column="5" Grid.Row="5"` とすると、右下のセルに置かれました。デモアプリでも、2 × 2 の Grid で列番号に 2 を選べますが、文字は右の列にとどまります。
- 残りの列・行より大きい Span は、定義された範囲で打ち切られます。3 列の Grid で `Grid.Column="1" Grid.ColumnSpan="5"` とすると、列番号 1 と 2（0 から数えるので 2 列目と 3 列目）にまたがり、2 行の Grid で `RowSpan="5"` とすると 2 行にまたがりました。
- 定義のない Grid は 1 つのセルです。すべての子要素がその 1 つのセルに置かれて重なり、`Grid.Column="1"` を指定した子要素も、その 1 つのセルに置かれました。

例外になるのは不正な数値だけで、負の番号と 0 の Span は `ArgumentException` になります。それ以外は警告なしに丸められます。`Grid.Column` は `ColumnDefinition` への参照ではなく番号なので、定義を削除しても子要素の番号はそのままです。削除後にその番号を持つ列に置かれ、番号が新しい最後の列を超えていれば、上で見た丸めのとおり警告なしに最後の列へ置かれます。定義を削除したときは子要素を確認します（削除そのものは測っていません）。

{% include tables/wpf-standard-control-demo/verification/grid/grid-placement.ja.md %}

300 &times; 200 の Grid で子要素が置かれた位置（x, y, 幅, 高さ）。.NET 10 / Windows 11 で計測。
{: .table-caption}

### `*` 列の比率が崩れる条件

`*` 列の比率が崩れるのは、Grid が周りの幅ではなく内容の幅で置かれたときです。`StackPanel` や `ScrollViewer` の中でも `*` 列が 0 に潰れることはありませんが、比率が崩れることがあります。

- 幅 60 と 30 の内容を持つ `1*` \| `2*` の列は、横向きの `StackPanel` の中では内容の幅どおりの 60 / 30 になりました。
- 縦向きの `StackPanel` は幅を子に渡すので、比率は保たれました（133.33 / 266.67）。
- 内容より狭い `ScrollViewer` の中では、横スクロールの設定で結果が分かれました。横スクロールを許すと列は内容の幅になり、スクロールバーが出ました。横スクロールを無効にすると 1:2 の比率（20 / 40）が保たれ、幅 60 の内容は切れました。

`*` 行も 0 には潰れませんでした。高さ 300 の ScrollViewer では、高さ 20 の内容を持つ `1*` \| `1*` の行が 150 / 150 になりました。`ScrollViewer` の中で `Auto` 行を使うのは問題ありません。高さ 120 の ScrollViewer に、高さ 100 の `Auto` 行を 3 つ持つ Grid を入れると、Grid の高さは 300 になり、縦のスクロールバーが表示されました。

{% include tables/wpf-standard-control-demo/verification/grid/grid-unbounded.ja.md %}

親要素ごとの <code>*</code> 列・<code>*</code> 行の大きさ。どの場合も 0 には潰れない。.NET 10 / Windows 11 で計測。
{: .table-caption}

### 別々の Grid の列をそろえる

`SharedSizeGroup` を使うと、同じグループ名を付けた列（または行）の幅を、別々の Grid の間でそろえられます。フォームの各行を個別の Grid で組むときや、`ItemsControl` の各項目がそれぞれ Grid を持つときに、ラベル列の幅をそろえる方法です。共通の親要素に `Grid.IsSharedSizeScope="True"` を設定します。内容の幅が 50 と 120 の場合、2 つの `Auto` 列はスコープなしで 50 / 120、スコープありで 120 / 120 になりました。

共有グループに入れた `*` 列は `Auto` と同じ扱いになり、残りのスペースを埋めずに 120 / 120 になりました。デモアプリでは、チェックボックスでスコープを切り替え、テキストボックスで各 Grid の内容を変えられます。

### グリッド線と入れ子

`ShowGridLines` は行と列の境界に線を引き、セルの大きさを確かめやすくします。線は内部の専用のビジュアル（`GridLinesRenderer`）が描き、Grid の公開プロパティのうち線に関係するのは `ShowGridLines` だけです。線の色・太さ・種類は変えられないので、デザインとして見せる罫線には `Border` を使います。

Grid の入れ子自体のコストは小さいものでした。500 個の TextBlock を並べる場合、行ごとに Grid を入れ子にしても、初回レイアウトの時間は平坦な Grid と比べて、繰り返し測って 5% 以内の差に収まりました。すべての TextBlock を 3 重の Grid で包み、Grid を 1,500 個増やすと、1 割弱〜2.5 割長くなりました。列を `*` から `Auto` に変えても差は出ませんでした。構造は読みやすさで選んで構いません。

### デモアプリの Grid のページ

![デモアプリの Grid のページ。左にコントロールの一覧、右に最初の節の Column / Row](/images/wpf-standard-control-demo/grid.png){: .screenshot-img}

デモアプリの Grid のページには、上で扱った各プロパティに専用の欄があり、入力欄で値を変えると結果がその場で変わります。欄ごとの「Show Code」リンクで、その欄の XAML も表示できます。次の XAML は `ColumnSpan` / `RowSpan` の欄（`GridUsageControl.xaml`）から、スタイルと周囲の GroupBox を省き、名前空間の宣言を加えたものです。コンボボックスで選んだ値が、1 つ目と 2 つ目の TextBlock の Span にバインドされます。

```xml
<StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <ComboBox x:Name="ColumnSpanComboBox" SelectedIndex="0" SelectedValuePath="Content">
    <ComboBoxItem Content="1" />
    <ComboBoxItem Content="2" />
  </ComboBox>
  <ComboBox x:Name="RowSpanComboBox" SelectedIndex="0" SelectedValuePath="Content">
    <ComboBoxItem Content="1" />
    <ComboBoxItem Content="2" />
  </ComboBox>

  <Grid x:Name="ColumnSpanRowSpanResultGrid">
    <Grid.ColumnDefinitions>
      <ColumnDefinition />
      <ColumnDefinition />
      <ColumnDefinition />
    </Grid.ColumnDefinitions>
    <Grid.RowDefinitions>
      <RowDefinition />
      <RowDefinition />
    </Grid.RowDefinitions>
    <TextBlock Grid.Row="0" Grid.Column="0"
               Grid.ColumnSpan="{Binding SelectedValue, ElementName=ColumnSpanComboBox}"
               Background="CadetBlue" Text="1x1,ColumnSpanSetting" />
    <TextBlock Grid.Row="0" Grid.Column="2"
               Grid.RowSpan="{Binding SelectedValue, ElementName=RowSpanComboBox}"
               Background="SteelBlue" Text="1x3,RowSpanSetting" />
    <TextBlock Grid.Row="1" Grid.Column="0" Background="CornflowerBlue" Text="2x1" />
    <TextBlock Grid.Row="1" Grid.Column="1" Background="LightBlue" Text="2x2" />
  </Grid>
</StackPanel>
```

## StackPanel {#stackpanel}

StackPanel は、子を 1 列または 1 行に順に並べるパネルです。最も単純なパネルですが、大きさの決まり方で最もつまずきやすいパネルでもあります。

### 並べる方向には無限の大きさを渡す

**StackPanel** は、並べる方向には子に無限の大きさを渡します。200 × 100 の縦の StackPanel では子は 200 × Infinity で、横の StackPanel では Infinity × 100 で測られました。もう一方の方向では子は引き伸ばされ、40 × 20 を望んだ子は、縦のパネルでは幅 200、横のパネルでは高さ 100 に配置されました。

### 縦の StackPanel の中の一覧がスクロールしない理由

無限の大きさのため、縦の StackPanel の中の一覧は高さが限られません。高さ 200 の領域に置いた 1000 項目の ListBox は、高さ 200 で 991 スクロールでき、項目を 10 個作りました。同じ領域で縦の StackPanel に入れると、高さが 19964 になってスクロールできず、1000 個すべての項目を作りました。ScrollViewer でも同じことを、記事「WPF で ScrollViewer がスクロールしない原因と解決方法」（このページ末尾の関連記事）で示しています。スクロールさせたい一覧は、Grid の行などで高さを限ります。

StackPanel 自体も仮想化しません。高さ 200 の ScrollViewer の中の StackPanel に 1000 個の子を置くと、1000 個すべてが測られました。一方、高さを限った ListBox は、表示する分の項目だけを作りました。長い一覧には StackPanel ではなく ListBox を使います。

### 子は折り返さず、はみ出した部分は切れる

`Orientation` の既定値は `Vertical` で、子は折り返しません。デモアプリの 3 つのラベルを幅 80 の横の StackPanel に並べると、3 つ目のラベルは 94.69 から始まり、パネルの端を越えました。越えた部分は切れます。`ClipToBounds` は `False` でしたが、WPF のレイアウトによる切り抜きでパネルは 80 に限られ、端の外の 3 つ目のラベルをヒットテストしても何も当たりませんでした。折り返すには WrapPanel を使います。また、`Spacing` プロパティはないので、子の間隔は子の `Margin` で空けます。

### StackPanel の計測値

{% include tables/wpf-standard-control-demo/verification/stackpanel/stackpanel-behavior.ja.md %}

子に渡す大きさ、はみ出し、背景、<code>ZIndex</code>。.NET 10 / Windows 11 で計測。
{: .table-caption}

### デモアプリの StackPanel のページ

![デモアプリの StackPanel のページ。左にコントロールの一覧、右に最初の節の Orientation](/images/wpf-standard-control-demo/stackpanel.png){: .screenshot-img}

デモアプリの StackPanel のページには、`Orientation`、`Background`、`ZIndex` の 3 つの欄があります。各欄の下の「Show Code」リンクで、その欄の XAML を表示できます。次の XAML は、`ZIndex` の欄（`StackPanelUsageControl.xaml`）から、スタイルと周囲の GroupBox を省き、名前空間の宣言を加えたものです。

```xml
<StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TextBox x:Name="ZIndexItem1Text" Text="1" />
  <TextBox x:Name="ZIndexItem2Text" Text="2" />

  <StackPanel x:Name="ZIndexStackPanel">
    <Label VerticalAlignment="Top"
           Panel.ZIndex="{Binding Text, ElementName=ZIndexItem1Text}"
           Background="LightBlue" BorderBrush="Black" BorderThickness="1"
           Content="Item1" />
    <Label Margin="0,-15,0,0" VerticalAlignment="Top"
           Panel.ZIndex="{Binding Text, ElementName=ZIndexItem2Text}"
           Background="SkyBlue" BorderBrush="Black" BorderThickness="1"
           Content="Item2" />
  </StackPanel>
</StackPanel>
```

## DockPanel {#dockpanel}

DockPanel は、子を順に自分の端に沿って置き、既定では最後の子に残りの領域を与えるパネルです。

### 子は書いた順に端を取る

**DockPanel** の子は、添付プロパティ `DockPanel.Dock` で置く端を決めます。設定しない子は `Left` に置かれます。子は書いた順に、それまでの子が残した領域から自分の端を取ります。300 × 100 のパネルに上・下・左・内容の順で子を置くと、左の子は上と下の間の高さ 44.08 になりました。同じ左の子を最初に書くと、高さ 100 をすべて使いました。そのため、子は領域を取らせたい順に書きます。上下のバーより先に書いた横のペインは、ウィンドウの高さいっぱいに伸びます。

どの端に置くかで、子が自分の大きさを保つ向きが決まります。300 × 100 のパネルでは、`Left` と `Right` でラベルは自分の幅と全体の高さになり、x=0 と x=257.66 に置かれました。`Top` と `Bottom` では全体の幅と自分の高さ 27.96 になり、y=0 と y=72.04 に置かれました。

### LastChildFill が最後の子に与える影響

`LastChildFill` の既定値は `True` です。このとき最後の子は残りを埋め、その子の `Dock` は無視されます。`Dock="Top"` を設定した最後の子も、1 つ目の子の横の残り 257.66 × 100 を埋めました。この場合、最後の子に `Dock` を書いても効きません。

すべての子を端に置くなら `LastChildFill="False"` にします。残りの領域は空いたままになります。幅 300 のパネルに 2 つのラベルを置くと、`False` では 2 つ目のラベルは自分の幅の 42.34 のままで、`True` では 257.66 に伸びて残りを埋めました。デモアプリはチェックの外れたチェックボックスにバインドしているので、既定値の `True` ではなく `False` で始まります。

### DockPanel の計測値

{% include tables/wpf-standard-control-demo/verification/dockpanel/dockpanel-behavior.ja.md %}

端への配置、<code>LastChildFill</code>、子の順序、背景、<code>ZIndex</code>。.NET 10 / Windows 11 で計測。
{: .table-caption}

### デモアプリの DockPanel のページ

![デモアプリの DockPanel のページ。左にコントロールの一覧、右に最初の節の LastChildFill](/images/wpf-standard-control-demo/dockpanel.png){: .screenshot-img}

デモアプリの DockPanel のページには、`LastChildFill`、`Dock`、`Background`、`ZIndex` の欄があります。各欄の下の「Show Code」リンクで、その欄の XAML を表示できます。
次の XAML は、`Dock` の欄（`DockPanelUsageControl.xaml`）から、スタイルと周囲の GroupBox を省き、名前空間の宣言を加えたものです。`markupextensions` はデモアプリ独自のマークアップ拡張の接頭辞です。

```xml
<StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
            xmlns:markupextensions="clr-namespace:WPFStandardControlDemoApp.Common.MarkupExtensions">
  <ComboBox x:Name="DockComboBox"
            DisplayMemberPath="Name"
            ItemsSource="{markupextensions:EnumBindingSource EnumType=Dock}"
            SelectedValuePath="Value"
            SelectedIndex="0" />

  <DockPanel x:Name="DockUsageDockPanel" Height="100" LastChildFill="False">
    <Label Background="LightBlue" BorderBrush="Black" BorderThickness="1"
           Content="Item1"
           DockPanel.Dock="{Binding SelectedValue, ElementName=DockComboBox}" />
  </DockPanel>
</StackPanel>
```

## WrapPanel {#wrappanel}

WrapPanel は、子を順に並べ、今の行（列）がいっぱいになると次の行（列）へ折り返すパネルです。

### どこで折り返し、行の高さはどう決まるか

**WrapPanel** の既定値は `Horizontal` で、`ItemWidth` と `ItemHeight` は `NaN` なので、各子は自分の大きさのままです。幅 150 のパネルでは、デモアプリの 5 つのラベルが 3 つと 2 つの 2 行になりました。`Orientation="Vertical"` で高さ 60 のときは、余白を含めて高さ約 32（ラベル自体は 27.96）の同じ 5 つのラベルが、1 つずつの 5 列になりました。

行の高さは、その行で最も高い子に合わせられます。高さ 40 の子の隣の高さ 20 の子は、`VerticalAlignment` が `Stretch` なら 40 に引き伸ばされ、`Top` なら 20 のままでした。

### ItemWidth と ItemHeight で枠をそろえる

`ItemWidth` と `ItemHeight` は、すべての子の枠を同じ大きさにします。デモアプリの初期値はどちらも 100 です。`ItemHeight` が 100 ではラベルが 96（100 から余白を引いた値）に引き伸ばされ、2 行目は 100 から始まり、その先頭のラベルは余白 2 の分だけ下の 102 に置かれました。`ItemWidth` が 100 では、ラベルが 96 に引き伸ばされました。

枠より大きい子は、縮まずに切れます。幅 150 の子には 100 が割り当てられてそこで切れ、レイアウトの切り抜きの幅は 100、その 20 先のヒットテストでは何も当たりませんでした。`ItemWidth` と `ItemHeight` は、最も大きい子より大きくします。

### ScrollViewer の中で折り返さなくなる理由

折り返すには幅が限られている必要があります。横スクロールが無効（既定）の ScrollViewer の中では、5 つのラベルは 2・2・1 の 3 行になりました。既定の ScrollViewer は縦のスクロールバーが `Visible` で、パネルの幅は 150 から 133 に減っていました。`HorizontalScrollBarVisibility="Auto"` にするとパネルの幅が無限になり、5 つすべてが 1 行に並びました。横の WrapPanel を囲む ScrollViewer では、横スクロールを無効のままにします。

仮想化もしません。300 × 200 の ListBox の `ItemsPanel` を WrapPanel にすると、1000 項目のうち 1000 個すべてが作られました。WrapPanel に置く一覧は短くします。

### WrapPanel の計測値

{% include tables/wpf-standard-control-demo/verification/wrappanel/wrappanel-behavior.ja.md %}

折り返し、行の大きさ、<code>ItemWidth</code> と <code>ItemHeight</code>。.NET 10 / Windows 11 で計測。
{: .table-caption}

### デモアプリの WrapPanel のページ

![デモアプリの WrapPanel のページ。左にコントロールの一覧、右に最初の節の Orientation](/images/wpf-standard-control-demo/wrappanel.png){: .screenshot-img}

デモアプリの WrapPanel のページには、`Orientation`、`ItemHeight`、`ItemWidth`、`Background`、`ZIndex` の欄があります。各欄の下の「Show Code」リンクで、その欄の XAML を表示できます。次の XAML は、`ItemWidth` の欄（`WrapPanelUsageControl.xaml`）から、スタイル、周囲の GroupBox、テキストボックスの入力制限のビヘイビアを省き、名前空間の宣言を加えたものです。

```xml
<StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TextBox x:Name="ItemWidthText" Text="100" />

  <WrapPanel x:Name="ItemWidthWrapPanel" ItemWidth="{Binding Text, ElementName=ItemWidthText}">
    <Label Margin="2" BorderBrush="Black" BorderThickness="1" Content="Item1" />
    <Label Margin="2" BorderBrush="Black" BorderThickness="1" Content="Item2" />
    <Label Margin="2" BorderBrush="Black" BorderThickness="1" Content="Item3" />
  </WrapPanel>
</StackPanel>
```

## UniformGrid {#uniformgrid}

UniformGrid は、子を同じ大きさのセルに、行ごとに左から右へ並べるパネルです。指定するのは行数か列数だけで、行や列の定義はありません。

### 行と列がいくつになるか

**UniformGrid** は `System.Windows.Controls.Primitives` 名前空間にあります。`Rows`・`Columns`・`FirstColumn` の既定値は 0 です。`Rows` と `Columns` の 0 は「自動で決める」という意味で、どちらも設定しないと、UniformGrid は正方形の配置を作ります。デモアプリの 5 つのラベルでは 3 行 3 列（300 × 200 のグリッドで 100 × 66.67 のセル）になり、ラベルは上の 2 行に入って 3 行目は空きました。一方を設定するとその数が固定され、もう一方は必要なだけ増えます。300 × 200 のグリッドで、5 つのラベルは `Columns="1"` で 300 × 40 のセルの 5 行に、`Columns="2"` で 150 × 66.67 のセルの 3 行になりました。`Rows="1"` では 5 列の 1 行に、`Rows="2"` では 2 行 3 列になりました。

`Collapsed` の子はセルを使いません。5 つのうち 2 つ目を折りたたんで `Columns="2"` にすると、3 つ目のラベルが 2 つ目のセルに入り、行数は 3 から 2 に減りました。グリッドから外したい子は折りたたみます。

### 収まらない子はどこへ置かれるか

`Rows` と `Columns` は、どちらか一方だけを設定します。両方を設定して子が収まらなくても、余った子は捨てられず、グリッドの外に置かれます。`Rows="2"`・`Columns="2"` で 5 つのラベルを置くと、5 つ目は 4 つのセルの下の (0, 200)、高さ 200 のグリッドの外に置かれました。

### FirstColumn が 0 に戻される条件

`FirstColumn` は、最初の子の前に空けるセルの数です。カレンダーで、月の 1 日をその曜日の位置から始めるときに使います。デモアプリの初期値は `Columns="3"`・9 つのラベルで 1 です。1 つ目のラベルは 2 つ目のセルの (100, 0) に置かれ、3 つ目のラベルが 2 行目の先頭になり、グリッドは 4 行になりました。

`FirstColumn` は `Columns` より小さくします。`FirstColumn` が 3 や 4 と `Columns` 以上のときは、グリッドが 0 に戻しました。レイアウト後の値は 0 で、1 つ目のラベルは (0, 0)、グリッドは 3 行でした。0 に戻すとバインドも外れます。デモアプリと同じくテキストボックスにバインドした場合、4 を入力すると 0 になってバインドが外れ、その後 1 を入力しても 0 のままでした。

### セルの大きさの決まり方

セルはすべて同じ大きさです。幅 300 に広げた 3 列のグリッドでは、幅 150 の子があってもセルの幅は 100 でした。大きさを内容に合わせる場合は、最も幅の広い子がすべてのセルの大きさを決めます。同じグリッドを横の StackPanel に入れると、セルの幅は 150 になりました。1 つだけ大きい子があると、すべてのセルがその大きさになります。

### UniformGrid の計測値

{% include tables/wpf-standard-control-demo/verification/uniformgrid/uniformgrid-behavior.ja.md %}

行、列、<code>FirstColumn</code>、セルの大きさ。.NET 10 / Windows 11 で計測。
{: .table-caption}

### デモアプリの UniformGrid のページ

![デモアプリの UniformGrid のページ。左にコントロールの一覧、右に最初の節の Columns](/images/wpf-standard-control-demo/uniformgrid.png){: .screenshot-img}

デモアプリの UniformGrid のページには、`Columns`、`Rows`、`FirstColumn`、`Background`、`ZIndex` の欄があります。各欄の下の「Show Code」リンクで、その欄の XAML を表示できます。次の XAML は、`FirstColumn` の欄（`UniformGridUsageControl.xaml`）から、スタイル、周囲の GroupBox、テキストボックスの入力制限のビヘイビア、9 つのうち 6 つのラベルを省き、名前空間の宣言を加えたものです。

```xml
<StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
            xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TextBox x:Name="FirstColumnTextBox" Text="1" />
  <TextBox x:Name="ColumnsForFirstColumnTextBox" Text="3" />

  <UniformGrid x:Name="FirstColumnUniformGrid"
               Columns="{Binding Text, ElementName=ColumnsForFirstColumnTextBox}"
               FirstColumn="{Binding Text, ElementName=FirstColumnTextBox}">
    <Label BorderBrush="Black" BorderThickness="1" Content="Item1" />
    <Label BorderBrush="Black" BorderThickness="1" Content="Item2" />
    <Label BorderBrush="Black" BorderThickness="1" Content="Item3" />
  </UniformGrid>
</StackPanel>
```

## Canvas {#canvas}

Canvas は、添付プロパティ Canvas.Left・Top・Right・Bottom で指定した座標に、子をその子自身の大きさで置くパネルです。

### 子は自分の大きさのまま置かれる

**Canvas** は子を測りますが、渡す大きさは無限で、子は Infinity × Infinity で測られました。そのため子は自分の大きさのままです。幅 300 の Canvas で、TextBlock は幅 60.23、`HorizontalAlignment="Stretch"` の Border も文字の幅の 37.29 のままでした。Canvas の中では配置の指定で子は伸びないので、何かを埋めたい子には大きさを明示します。

### Left と Right のどちらが優先されるか

位置を指定しない子は (0, 0) に置かれます。デモアプリの初期値の `Canvas.Top` 20・`Canvas.Left` 20 では、四角形 A は (20, 20) に 100 × 100 で置かれ、-30 のような負の `Canvas.Left` では一部が Canvas の左外に出ました。

`Canvas.Right` と `Canvas.Bottom` は、`Left` と `Top` に負けます。4 つとも 20 にしても、四角形は (20, 20) の 100 × 100 のままで、動きも伸びもしませんでした。`Left` と `Right` はどちらか一方だけを設定します。デモアプリは `FallbackValue` を NaN にしてバインドしているので、空のテキストボックスでは未設定（NaN）になり、「30」では 30 になります。

### Right と Bottom の基準

`Right` と `Bottom` の基準は Canvas の実際の大きさなので、Canvas に `Width` は要りません。`Right` 20・`Bottom` 20 だけを設定すると、300 × 200 に広がった Canvas では四角形は (180, 80) に置かれました。隅から決まった距離にバッジを置くときに使えます。大きさ 0 の Canvas では、同じ四角形が (-120, -120) に置かれました。

### 大きさ 0 の Canvas でも子が表示される理由

Canvas 自身は大きさを求めません。(20, 20) に四角形を置いた Canvas を横の StackPanel に入れると、`DesiredSize` は 0 × 0 でした。大きさを子に合わせる親の中では領域を得られないので、Canvas の大きさは親か自分の `Width`・`Height` で決めます。それでも子が表示されるのは、`ClipToBounds` の既定値が `False` だからです。幅 200 の Canvas で 150〜250 に置いた四角形は、Canvas の外の x=230 でもヒットテストに当たりました。デモアプリが設定している `ClipToBounds="True"` では、そこでは何も当たりませんでした。子を中に収めるなら設定します。

### Canvas の計測値

{% include tables/wpf-standard-control-demo/verification/canvas/canvas-behavior.ja.md %}

大きさ、位置、切り抜き、背景、<code>ZIndex</code>。.NET 10 / Windows 11 で計測。
{: .table-caption}

### デモアプリの Canvas のページ

![デモアプリの Canvas のページ。左にコントロールの一覧、右に最初の節の Top / Left / Right / Bottom / ZIndex(Panel)](/images/wpf-standard-control-demo/canvas.png){: .screenshot-img}

デモアプリの Canvas のページには 1 つの欄があり、100 × 100 の 2 つの四角形があります。四角形 A は `Top`・`Left`・`Right`・`Bottom`・`ZIndex` をテキストボックスにバインドし、四角形 B は (50, 50) にあって自分の `ZIndex` を持っています。欄の下の「Show Code」リンクで、その XAML を表示できます。次の XAML は、結果の部分（`CanvasUsageControl.xaml`）に、四角形がバインドしているテキストボックスと名前空間の宣言を加えたものです。バインドの `TargetNullValue` と `FallbackValue`、スタイル、テキストボックスの入力制限のビヘイビア、GroupBox は省き、周囲のレイアウトは高さ 300 の `DockPanel` に置き換えています。

```xml
<DockPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
           xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
           Height="300">
  <UniformGrid DockPanel.Dock="Top" Columns="6">
    <TextBox x:Name="TopTextBox" Text="20" />
    <TextBox x:Name="LeftTextBox" Text="20" />
    <TextBox x:Name="RightTextBox" Text="" />
    <TextBox x:Name="BottomTextBox" Text="" />
    <TextBox x:Name="ZIndexTextBox" Text="0" />
    <TextBox x:Name="ZIndexTextBoxRed" Text="1" />
  </UniformGrid>

  <Canvas Background="#F0F0F0" ClipToBounds="True">
    <Rectangle x:Name="TargetRect"
               Canvas.Left="{Binding Text, ElementName=LeftTextBox}"
               Canvas.Top="{Binding Text, ElementName=TopTextBox}"
               Canvas.Right="{Binding Text, ElementName=RightTextBox}"
               Canvas.Bottom="{Binding Text, ElementName=BottomTextBox}"
               Width="100" Height="100"
               Panel.ZIndex="{Binding Text, ElementName=ZIndexTextBox}"
               Fill="SkyBlue" Stroke="DodgerBlue" StrokeThickness="2" />
    <Rectangle Canvas.Left="50" Canvas.Top="50"
               Width="100" Height="100"
               Panel.ZIndex="{Binding Text, ElementName=ZIndexTextBoxRed}"
               Fill="LightCoral" Stroke="IndianRed" StrokeThickness="2" />
  </Canvas>
</DockPanel>
```

## 関連するコントロールと記事

- [GridSplitter](/ja/apps/wpf-standard-control-demo/gridsplitter.html) — Grid の行・列の境界をドラッグして大きさを変えられるようにします。
- [ScrollViewer](/ja/apps/wpf-standard-control-demo/scrollviewer.html) — 中のパネルに渡す幅と高さが限られるかどうかを決めます。
- [Viewbox](/ja/apps/wpf-standard-control-demo/viewbox.html) — 決まった大きさの Canvas などの内容を、拡大縮小して収めます。
- [InkCanvas](/ja/apps/wpf-standard-control-demo/inkcanvas.html) — マウスやペンで描くための面です。
- [Menu](/ja/apps/wpf-standard-control-demo/menu.html) — DockPanel でウィンドウの上端によく置かれます。
- [WPF の Grid・StackPanel・DockPanel で要素が伸びない原因を LayoutSlot で切り分ける](/ja/articles/wpf-panel-layout-size-not-stretching/) — 要素自身の設定と親パネルの割り当てのどちらが原因かを決める手順を扱います。
- [WPF で ScrollViewer がスクロールしない原因と解決方法](/ja/articles/wpf-scrollviewer-not-scrolling/) — 縦の StackPanel の中の ScrollViewer は有限の高さを受け取れないためスクロールしない、という原因と、Grid に置き換える解決方法を扱います。

## ソースコードと計測の方法

このページの挙動の記述は、測っていないと明記した箇所を除き、すべて .NET 10 / Windows 11 で実際に動かして確かめたものです。計測には、このサイトのスクリーンショット生成ツールのシーンを、パネルごとに 1 つずつ使いました。デモアプリと同じラベルや四角形を置き、パネルは `Measure` と `Arrange` でレイアウトし、上にある要素は指定した位置のヒットテストで調べました。大きさは、計測したマシンでの値です。

| パネル | 計測したシーン | デモアプリのソースコード |
|---|---|---|
| Grid | [`GridDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/GridDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [GridUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/GridUsage){: target="_blank" rel="noopener noreferrer"} |
| StackPanel | [`StackPanelDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/StackPanelDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [StackPanelUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/StackPanelUsage){: target="_blank" rel="noopener noreferrer"} |
| DockPanel | [`DockPanelDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/DockPanelDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [DockPanelUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/DockPanelUsage){: target="_blank" rel="noopener noreferrer"} |
| WrapPanel | [`WrapPanelDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/WrapPanelDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [WrapPanelUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/WrapPanelUsage){: target="_blank" rel="noopener noreferrer"} |
| UniformGrid | [`UniformGridDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/UniformGridDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [UniformGridUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/UniformGridUsage){: target="_blank" rel="noopener noreferrer"} |
| Canvas | [`CanvasDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/CanvasDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [CanvasUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/CanvasUsage){: target="_blank" rel="noopener noreferrer"} |
