---
layout: article-ja
title: "WPF の DataGridColumn で Header・Visibility のバインドが効かない原因と BindingProxy"
seo_title: "WPF DataGridColumn の Header・Visibility が効かない原因と BindingProxy"
date: 2026-12-16
category: WPF
excerpt: "DataGridColumn の Header・Visibility・IsReadOnly のバインドが効かないのは、列が要素ツリーに無く DataContext を受け継がないためである。BindingProxy・x:Reference・コードビハインドを実測で比べる。"
image: /images/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding.png
---

`DataGrid` の列の見出しを ViewModel の文字列に合わせたい、権限によって列を隠したい、という場面で、`DataGridTextColumn` の `Header` や `Visibility` に `{Binding}` を書いても値が入らない。
例外は出ず、出力ウィンドウにバインドごとに `System.Windows.Data Error: 2` が 1 行ずつ出るだけである。
原因は、列（`DataGridColumn`）が要素ツリーに無く、`DataContext` を受け継がないことにある。
本記事では、素の `Binding`・`RelativeSource`・`ElementName` が届かないことと、`Freezable` を継承した `BindingProxy`・`x:Reference`・コードビハインドの 3 つの書き方を実測で比べ、`BindingProxy` を第一候補にする理由を示す。
対象は MVVM で列の設定を ViewModel に持たせる WPF の画面で、.NET 10 で実測した（.NET Framework 4.8 では測っていない）。

---

## 問題: Header・Visibility・IsReadOnly のバインドが列に入らない

> **筆者のメモ：**
> 自作の FlatFileList では、フォルダーの階層を表す 20 本の `DataGridTemplateColumn` の `Visibility` を、ウィンドウのリソースに置いた `BindingProxy` 経由で ViewModel のフラグ（`IsDirectory1Exists` など）にバインドしている。

一覧の ViewModel が、価格の列の見出し（`PriceHeader`）、原価の列を出すか（`IsCostVisible`）、価格を編集させないか（`IsPriceLocked`）を持つとする。
セルの `Binding` と同じ感覚で、列のプロパティにも `{Binding}` を書く。

```xml
<Window.Resources>
    <BooleanToVisibilityConverter x:Key="BoolToVisibility" />
</Window.Resources>
<DataGrid ItemsSource="{Binding Items}" AutoGenerateColumns="False">
    <DataGrid.Columns>
        <DataGridTextColumn Header="Name" Binding="{Binding Name}" />
        <DataGridTextColumn Binding="{Binding Price}"
                            Header="{Binding PriceHeader}"
                            IsReadOnly="{Binding IsPriceLocked}" />
        <DataGridTextColumn Header="Cost" Binding="{Binding Cost}"
                            Visibility="{Binding IsCostVisible, Converter={StaticResource BoolToVisibility}}" />
    </DataGrid.Columns>
</DataGrid>
```

`PriceHeader` を `"Price (JPY)"`、`IsCostVisible` を `false` にした ViewModel を `DataContext` に渡すと、見出しは空になり、原価の列は表示されたままになる。
下の図の上段は、この XAML の `Header` と `Visibility` のバインドをそのまま使ったもので、下段は後述の `BindingProxy` に書き換えたものである。

<figure class="article-figure">
  <img src="/images/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding.png" alt="2 つの DataGrid を上下に並べたウィンドウ。上段の素の Binding では Price 列の見出しが空で、Cost 列が表示されている。下段の BindingProxy では見出しが Price (JPY) になり、Cost 列が隠れている。" width="470" height="272" loading="lazy">
  <figcaption>同じ ViewModel（PriceHeader="Price (JPY)"、IsCostVisible=false）を渡した 2 つの DataGrid。上段は素の {Binding}、下段は BindingProxy 経由。見やすさのため列幅を揃えて行の編集を止め、各 DataGrid の上に Header のバインド式を表示した。.NET 10 / Windows 11 で撮影。</figcaption>
</figure>

セルの値（120 や 80）は上段でも表示されている。
列の `Binding` プロパティに書いたバインドは列そのものではなく、生成された各セルの要素（`TextBlock` など）に付けられるため、行のデータに解決される。
届かないのは、`Header`・`Visibility`・`IsReadOnly` のように列そのものが持つプロパティへのバインドである。

---

## 原因: DataGridColumn は要素ツリーに無く DataContext を受け継がない

`DataGridColumn` は `DependencyObject` から直接派生したクラスで、`FrameworkElement` ではない（[DataGridColumn クラス](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.controls.datagridcolumn)）。
`DataContext` は `FrameworkElement`（と `FrameworkContentElement`）の親から子へ受け継がれるプロパティなので、要素ツリーに入っていない列には届かない。
ソースを指定しないバインドは、対象の要素の `DataContext` を起点にするため、列に書いた `{Binding PriceHeader}` は起点そのものを見つけられない。

書き方を変えて、列に実際に入った値と、`System.Windows.Data` のトレースを記録した。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-matrix.ja.md %}

ViewModel は PriceHeader="Price (JPY)"・IsCostVisible=false・IsPriceLocked=true で、列の既定値（null・Visible・False）とは違う値にしてある。
プロキシは Window.Resources に置いた（DataGrid.Resources の行を除く）。
x:Reference の参照先は、DataGrid の手前の TextBlock・後ろの TextBlock・親の StackPanel・DataGrid 自身である。
ElementName の参照先は、手前の TextBlock と DataGrid 自身である。
コードビハインドのバインドは表示する前に付けた。
×3 は、番号と対象の要素が同じ記録が 3 行出たことを表す。
tools/screenshot-capture の DataGridColumnBindingScene で、XamlReader で読み込んだ XAML を表示して計測した。
.NET 10 / Windows 11。
{: .table-caption}

素の `{Binding}` と `ElementName` は `Error 2`、`RelativeSource` は `Error 4` になり、どれも列は既定値のままである。
3 つのバインド式から 1 行ずつ、合わせて 3 行が出る。
`RelativeSource` は要素ツリーを親へたどって `DataGrid` を探すが、列はツリーの中に無いので見つからない。
`ElementName` は、`DataGrid` 自身を指しても、手前の `TextBlock`（表の「ElementName で DataGrid の外の要素を指す」の行）を指しても `Error 2` になる。
トレースの番号ごとのメッセージは次のとおりである。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-trace.ja.md %}

最初の表の計測で記録されたトレースのメッセージ。
BindingExpression: から後ろ（パスや HashCode）は省いた。
{: .table-caption}

列のバインドの失敗（`Error 2`・`Error 4`）は、どれも対象の要素が `DataGridTextColumn` である。
出力ウィンドウに `Cannot find governing FrameworkElement` が出たら、バインドの対象が要素ツリーの外にあることを示している。
列のほかに、リソースに置いた `DependencyObject` のプロキシでも同じメッセージが出た（最初の表の「DependencyObject を継承したプロキシ」の行）。
`Error 40` は、後の節で扱う `Header` の `TextBlock` の記録である。

---

## 列から ViewModel へ届く 3 つの書き方

最初の表で列の 3 つのプロパティすべてに値が入ったのは、`BindingProxy`、`x:Reference`（列を含まない要素を参照した場合）、コードビハインドの 3 つである。

### BindingProxy（Freezable）をリソースに置く

`Freezable` を継承し、`object` 型の依存関係プロパティを 1 つだけ持つクラスを作る。
`CreateInstanceCore` は `Freezable` の抽象メソッドで、自分の型の新しいインスタンスを返せばよい。

```csharp
public sealed class BindingProxy : Freezable
{
    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(object), typeof(BindingProxy), new PropertyMetadata(null));

    public object? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new BindingProxy();
}
```

このクラスはバインドを中継する部品であり、画面の処理は持たない。
ウィンドウのリソースに置いて `Data` に `{Binding}`（ウィンドウの `DataContext`）を渡し、列からは `Source={StaticResource Proxy}` で参照する。

```xml
<Window.Resources>
    <BooleanToVisibilityConverter x:Key="BoolToVisibility" />
    <local:BindingProxy x:Key="Proxy" Data="{Binding}" />
</Window.Resources>
<DataGrid ItemsSource="{Binding Items}" AutoGenerateColumns="False">
    <DataGrid.Columns>
        <DataGridTextColumn Header="Name" Binding="{Binding Name}" />
        <DataGridTextColumn Binding="{Binding Price}"
                            Header="{Binding Data.PriceHeader, Source={StaticResource Proxy}}"
                            IsReadOnly="{Binding Data.IsPriceLocked, Source={StaticResource Proxy}}" />
        <DataGridTextColumn Header="Cost" Binding="{Binding Cost}"
                            Visibility="{Binding Data.IsCostVisible, Source={StaticResource Proxy}, Converter={StaticResource BoolToVisibility}}" />
    </DataGrid.Columns>
</DataGrid>
```

列のバインドは `Source` を明示しているので、`DataContext` を探しに行かない。
代わりに `BindingProxy` の `Data` が `DataContext` を受け取っている必要がある。
実測では、`Window.Resources`・`DataGrid.Resources` に置いた `Freezable` のプロキシは、ウィンドウの `DataContext`（`DataGrid` にも受け継がれている）を `Data` に受け取った。
`DependencyObject` を継承しただけのプロキシは、`Window.Resources` に置くと `Error 2` になった。

### x:Reference で列を含まない要素を参照する

`x:Reference` は、名前を付けた要素を XAML の読み込み時に直接参照する。
要素ツリーをたどらないので、列からでも参照先の `DataContext` を読める。

```xml
<StackPanel>
    <TextBlock x:Name="Anchor" Text="Products" />
    <DataGrid ItemsSource="{Binding Items}" AutoGenerateColumns="False">
        <DataGrid.Columns>
            <DataGridTextColumn Binding="{Binding Price}"
                                Header="{Binding DataContext.PriceHeader, Source={x:Reference Anchor}}" />
        </DataGrid.Columns>
    </DataGrid>
</StackPanel>
```

追加の型は要らないが、参照先には列を含まない要素を選ぶ必要がある。
`DataGrid` の手前と後ろの要素は解決され、`DataGrid` 自身と親の `StackPanel` は読み込みで例外になった（後述）。
なお、公式ドキュメントは、WPF でコンパイルされる XAML（BAML）は XAML 2009 の機能に対応していないとし、多くの場合は `ElementName` を使うよう案内している（[x:Reference マークアップ拡張](https://learn.microsoft.com/ja-jp/dotnet/desktop/xaml-services/xreference-markup-extension)）。
本記事の計測では、.NET 10 でコンパイルした XAML でも `x:Reference` の `Header` は解決された（後述の、ビルド時にコンパイルされる XAML の表）。

### コードビハインドで Source に ViewModel を渡す

コードビハインドで、列に `Source` を明示したバインドを付ける。
`DataGrid` には `x:Name="ProductGrid"` を付けておき、2 列目（価格の列）を `Columns` から取り出す。
ViewModel はコンストラクターで受け取る形にした（DI などで生成する）。
本記事の MVVM の書き方ではコードビハインドに `InitializeComponent` 以外を書かないため、比較のために挙げる書き方である。

```csharp
public MainWindow(ProductListViewModel viewModel)
{
    InitializeComponent();
    DataContext = viewModel;
    BindingOperations.SetBinding(
        ProductGrid.Columns[1],
        DataGridColumn.HeaderProperty,
        new Binding(nameof(ProductListViewModel.PriceHeader)) { Source = viewModel });
}
```

`Source` に渡したのは、この時点の ViewModel のインスタンスである。
`IsReadOnly` も同じ形で、`Visibility` は `Converter` に `BooleanToVisibilityConverter` を指定して付けられ、最初の表のとおり 3 つとも値が入る。

---

## 判断の軸: 差し替えへの追従・コードビハインド・参照先

3 つとも読み込んだ直後の値は同じなので、違いは次の点に出る。

- **ウィンドウの `DataContext` を差し替えたときに追従するか**
  画面を開いたまま別の ViewModel に切り替える構成では、列が古い ViewModel を見続けると表示が食い違う。
- **コードビハインドが要るか**
  MVVM でビューを XAML とバインドだけで書くなら、コードビハインドの書き方は採れない。
- **参照先や置き場所に条件があるか**
  `x:Reference` は参照先を名前で指し、`BindingProxy` はリソースとして置くため、それぞれ書ける場所に条件がある。

---

## 軸ごとの結論: 差し替えに追従しないのはコードビハインドだけ

ViewModel のプロパティを変えたときと、`DataContext` を別の ViewModel に差し替えたときの `Header` を記録した。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-follow.ja.md %}

最初の ViewModel（INotifyPropertyChanged で変更を通知する）の PriceHeader を "Price (USD)" に変えた後と、PriceHeader="Unit price" の別の ViewModel をウィンドウの DataContext に代入した後の Header。
計測の条件は最初の表と同じ。
{: .table-caption}

コードビハインドの書き方だけが、差し替えた後も最初の ViewModel の `"Price (USD)"` を表示し続ける。
`Source` に特定のインスタンスを渡したため、`DataContext` が変わってもバインドの起点は変わらない。
`BindingProxy` と `x:Reference` は、どちらもウィンドウの `DataContext` を経由して ViewModel を読むので、ウィンドウの `DataContext` の差し替えに追従する。

| 書き方 | DataContext の差し替え | コードビハインド | 参照先・置き場所の条件 |
|---|---|---|---|
| `BindingProxy` | 追従する | 不要 | リソースに置く（`Window.Resources`・`DataGrid.Resources`、コンパイルされる XAML では `UserControl.Resources` で確かめた） |
| `x:Reference` | 追従する | 不要 | 列を含む要素（`DataGrid` 自身や親）は指せない |
| コードビハインド | 追従しない | 要る | `DataGrid` に `x:Name` を付け、列を番号で取り出す |

ビルド時にコンパイルされる XAML（BAML）でも、素の `Binding`・`BindingProxy`・`x:Reference` の `Header` は、`XamlReader` で読み込んだ場合と同じ結果だった。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-compiled.ja.md %}

x:Class を持つ UserControl をビルドし、InitializeComponent で読み込んで Window に載せた結果。
プロキシは UserControl.Resources に置き、DataContext は Window に設定した。
最初の ViewModel は最初の表、差し替え後の ViewModel は DataContext の差し替えの表と同じ。
.NET 10 / Windows 11。
{: .table-caption}

---

## DependencyObject を継承しただけのプロキシは列に届かない

`BindingProxy` の基底クラスを `DependencyObject` にし、`CreateInstanceCore` の override を除いても、コンパイルは通り、例外も出ない。
しかし最初の表のとおり、`Data` のバインドが `Error 2` になり、列には何も入らない。
基底クラスの違いだけで症状が戻るので、プロキシの基底クラスは `Freezable` に固定する。

---

## x:Reference で列を含む要素を指すと読み込みで例外になる

`x:Reference` で列を含む `DataGrid` 自身や親の `StackPanel` を参照すると、XAML の読み込みで `XamlParseException` が出る。
いちばん内側の例外のメッセージは次のとおりである。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-exception.ja.md %}

最初の表の 2 行を読み込んだときの例外。
UI の言語を日本語にして読み込み直し、メッセージの先頭 2 文を記録した。
.NET 10 / Windows 11。
{: .table-caption}

メッセージのとおり、`MarkupExtension`（この記事の式では `Binding`）のプロパティ（`Source`）から、その結果を参照するオブジェクトは参照できない。
`DataGrid` も親の `StackPanel` も、たどると列を含み、列の `Header` はその `Binding` の結果である。
`ElementName` で届かなかった式を、`x:Reference` で `DataGrid` の名前を指す形に書き換えると、この例外で止まる。

---

## Header に置いた TextBlock の素の Binding は TextBlock 自身を指す

見出しだけなら、`Header` に `TextBlock` を置き、その中でバインドする書き方も考えられる。

```xml
<DataGridTextColumn Binding="{Binding Price}">
    <DataGridTextColumn.Header>
        <TextBlock Text="{Binding PriceHeader}" />
    </DataGridTextColumn.Header>
</DataGridTextColumn>
```

実測では `Text` は空のままで、`TextBlock` を対象に `Error 40`（`'PriceHeader' property not found on 'object' ''TextBlock' (Name='')'`）が記録された。
メッセージのとおり、`{Binding PriceHeader}` の起点は ViewModel ではなく `TextBlock` 自身になっている。
同じ `TextBlock` の中で `{Binding DataContext.PriceHeader, RelativeSource={RelativeSource AncestorType=DataGrid}}` と書くと、値が入り、プロパティの変更と `DataContext` の差し替えにも追従した（最初の表と、`DataContext` の差し替えの表の最後の行）。
ただしこの書き方は `Header` にしか使えず、`Visibility` や `IsReadOnly` には使えない。

---

## 列のバインドは BindingProxy を第一候補にする

列の `Header`・`Visibility`・`IsReadOnly` を ViewModel に結びつけるなら、`Freezable` を継承した `BindingProxy` をウィンドウのリソースに置き、`Source={StaticResource Proxy}` で参照する。
ウィンドウの `DataContext` の差し替えに追従し、コードビハインドも要らず、参照する要素を名前で選ぶ必要も無い。
型を 1 つ足したくない場合は、`DataGrid` の手前や後ろの要素を `x:Reference` で参照してもよいが、`DataGrid` 自身や親を指すと読み込みで例外になる。
コードビハインドで `Source` に ViewModel を渡す書き方は、`DataContext` を差し替える画面では使わない。

列ではなくテンプレートや `ContextMenu` の中から親の ViewModel へ届かせる方法は、[WPF の DataTemplate 内から親の DataContext にバインドできない原因と RelativeSource の使い分け](/ja/articles/wpf-datatemplate-parent-datacontext-binding/) で扱っている。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11
- 対象コントロール・機能: `DataGrid` の `DataGridTextColumn`（`Header`・`Visibility`・`IsReadOnly`）
- アーキテクチャ: MVVM（列の見出し・表示・編集可否を ViewModel が持つ構成）。コードビハインドの書き方は比較のためだけに測った
- 計測の方法: `tools/screenshot-capture` の `DataGridColumnBindingScene` で、書き方ごとに XAML を `XamlReader` で読み込んでウィンドウに表示し、列のプロパティの値と `System.Windows.Data` のトレースを記録した。
  続けて ViewModel のプロパティを変えた後と `DataContext` を差し替えた後の `Header` を記録した。
  読み込みで例外になった書き方は、UI の言語を英語と日本語にして読み込み直し、例外のメッセージを記録した。
  ビルド時にコンパイルされる XAML は、`x:Class` を持つ `UserControl` 2 つで `Header` を測った。
  .NET Framework 4.8 では測っていない。

---

<!-- 関連記事 -->
- [WPF の DataTemplate 内から親の DataContext にバインドできない原因と RelativeSource の使い分け](/ja/articles/wpf-datatemplate-parent-datacontext-binding/)：セルのテンプレートや `ContextMenu` の中から親の ViewModel へ届かせる方法
