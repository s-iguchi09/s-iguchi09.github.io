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
例外は出ず、出力ウィンドウに `System.Windows.Data Error: 2` が 1 行出るだけである。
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
下の図の上段がこの XAML で、下段は後述の `BindingProxy` に書き換えたものである。

<figure class="article-figure">
  <img src="/images/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding.png" alt="2 つの DataGrid を上下に並べたウィンドウ。上段の素の Binding では Price 列の見出しが空で、Cost 列が表示されている。下段の BindingProxy では見出しが Price (JPY) になり、Cost 列が隠れている。" width="470" height="272" loading="lazy">
  <figcaption>同じ ViewModel（PriceHeader="Price (JPY)"、IsCostVisible=false）を渡した 2 つの DataGrid。上段は素の {Binding}、下段は BindingProxy 経由。.NET 10 / Windows 11 で撮影。</figcaption>
</figure>

セルの値（120 や 80）は上段でも表示されている。
列の `Binding` プロパティに書いたバインドは列そのものではなく、生成された各セルに付けられるため、行のデータに解決される。
届かないのは、`Header`・`Visibility`・`IsReadOnly` のように列そのものが持つプロパティへのバインドである。

---

## 原因: DataGridColumn は要素ツリーに無く DataContext を受け継がない

`DataGridColumn` は `DependencyObject` から直接派生したクラスで、`FrameworkElement` ではない（[DataGridColumn クラス](https://learn.microsoft.com/ja-jp/dotnet/api/system.windows.controls.datagridcolumn)）。
`DataContext` は `FrameworkElement` の親から子へ受け継がれるプロパティなので、要素ツリーに入っていない列には届かない。
ソースを指定しないバインドは、対象の要素の `DataContext` を起点にするため、列に書いた `{Binding PriceHeader}` は起点そのものを見つけられない。

書き方を変えて、列に実際に入った値と、`System.Windows.Data` のトレースを記録した。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-matrix.ja.md %}

ViewModel は Header="Price (JPY)"・IsCostVisible=false・IsPriceLocked=true で、列の既定値（null・Visible・False）とは違う値にしてある。`tools/screenshot-capture` の DataGridColumnBindingScene で、XamlReader で読み込んだ XAML を表示して計測した。.NET 10 / Windows 11。
{: .table-caption}

素の `{Binding}` と `ElementName` は `Error 2`、`RelativeSource` は `Error 4` になり、3 つとも列は既定値のままである。
`RelativeSource` は要素ツリーを親へたどって `DataGrid` を探すが、列はツリーの中に無いので見つからない。
`ElementName` も、名前を探す起点になる要素が列には無いため解決されない。
トレースの番号ごとのメッセージは次のとおりで、どれも対象の要素は `DataGridTextColumn` である。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-trace.ja.md %}

前の表の計測で記録されたトレースのメッセージ。BindingExpression: から後ろ（パスや HashCode）は省いた。
{: .table-caption}

出力ウィンドウに `Cannot find governing FrameworkElement` が出たら、バインドの対象が要素ツリーの外にあることを示している。
列のほかに、リソースに置いた `DependencyObject` のプロキシでも同じメッセージが出た（表の `PlainDependencyObjectProxy` の行）。

---

## 列から ViewModel へ届く 3 つの書き方

前の表で値が入ったのは、`BindingProxy`、DataGrid の手前の要素を参照する `x:Reference`、コードビハインドの 3 つである。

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
代わりに `BindingProxy` の `Data` が `DataContext` を受け取っている必要があり、`Freezable` はリソースに置かれると、そのリソースを持つ要素の `DataContext` で自分のバインドを解決する。
前の表で `Freezable` のプロキシだけが解決され、`DependencyObject` を継承しただけのプロキシは `Error 2` になったのは、この違いによる。

### x:Reference で DataGrid の手前の要素を参照する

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

追加の型は要らないが、参照先は列を含まない要素に限られる（後述）。
本記事で測った参照先は、`DataGrid` の手前に書いた要素である。

### コードビハインドで Source に ViewModel を渡す

コードビハインドで、列に `Source` を明示したバインドを付ける。
`DataGrid` には `x:Name="ProductGrid"` を付けておき、2 列目（価格の列）を `Columns` から取り出す。
MVVM ではコードビハインドに `InitializeComponent` 以外を書かないため、比較のために挙げる書き方である。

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
`Visibility` と `IsReadOnly` も同じ形で付けられ、前の表のとおり 3 つとも値が入る。

---

## 判断の軸

3 つとも読み込んだ直後の値は同じなので、違いは次の点に出る。

- **`DataContext` を差し替えたときに追従するか。** 画面を開いたまま別の ViewModel に切り替える構成では、列が古い ViewModel を見続けると表示が食い違う。
- **コードビハインドが要るか。** MVVM でビューを XAML とバインドだけで書くなら、コードビハインドの書き方は採れない。
- **参照先に制約があるか。** `x:Reference` は参照先を名前で指すため、指せる要素に条件がある。

---

## 軸ごとの結論

ViewModel のプロパティを変えたときと、`DataContext` を別の ViewModel に差し替えたときの `Header` を記録した。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-follow.ja.md %}

最初の ViewModel の PriceHeader を "Price (USD)" に変えた後と、PriceHeader="Unit price" の別の ViewModel をウィンドウの DataContext に代入した後の Header。計測の条件は前の表と同じ。
{: .table-caption}

コードビハインドの書き方だけが、差し替えた後も最初の ViewModel の `"Price (USD)"` を表示し続ける。
`Source` に特定のインスタンスを渡したため、`DataContext` が変わってもバインドの起点は変わらない。
`BindingProxy` と `x:Reference` は、どちらも `DataContext` を経由して ViewModel を読むので追従する。

| 書き方 | DataContext の差し替え | コードビハインド | 参照先の制約 |
|---|---|---|---|
| `BindingProxy` | 追従する | 不要 | 無い（リソースを持つ要素の `DataContext` を使う） |
| `x:Reference` | 追従する | 不要 | 列を含む `DataGrid` 自身は指せない |
| コードビハインド | 追従しない | 要る | 無い |

ビルド時にコンパイルされる XAML（BAML）でも、素の `Binding`・`BindingProxy`・`x:Reference` の結果は同じだった。

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-compiled.ja.md %}

x:Class を持つ UserControl の XAML をビルドし、コンストラクターの InitializeComponent で読み込んだ結果。ViewModel と差し替え後の値は前の表と同じ。
{: .table-caption}

---

## プロキシは Freezable でなければ届かない

`BindingProxy` を `DependencyObject` から派生させても、コンパイルは通り、例外も出ない。
しかし最初の表のとおり、`Data` のバインドが `Error 2` になり、列には何も入らない。
リソースに置いたオブジェクトが `DataContext` で自分のバインドを解決するのは `Freezable` の場合で、ただの `DependencyObject` は列と同じく起点を持たない。
基底クラスを変えるだけで症状が戻るので、プロキシの基底クラスは `Freezable` に固定する。

---

## x:Reference で DataGrid 自身を指すと読み込みで例外になる

`x:Reference` で列を含む `DataGrid` 自身を参照すると、XAML の読み込みで `XamlParseException`（`MarkupExtension.ProvideValue` を呼び出せない循環する依存関係）が出る。
例外のメッセージは、`MarkupExtension` のプロパティから、その `MarkupExtension` の結果を参照するオブジェクトを参照できないと説明している。
`DataGrid` は `Columns` を通して列を持ち、列の `Header` はその `Binding` の結果なので、`Source` に `DataGrid` 自身を置くと循環になる。
`ElementName` で届かなかった式を、`ElementName` の代わりに `x:Reference` で `DataGrid` の名前を指す形に書き換えると、ここで止まる。

---

## Header に TextBlock を置いても ViewModel には届かない

見出しだけなら、`Header` に `TextBlock` を置き、その中でバインドする書き方も試したくなる。

```xml
<DataGridTextColumn Binding="{Binding Price}">
    <DataGridTextColumn.Header>
        <TextBlock Text="{Binding PriceHeader}" />
    </DataGridTextColumn.Header>
</DataGridTextColumn>
```

実測では `Text` は空のままで、`TextBlock` を対象に `Error 40`（`'PriceHeader' property not found on 'object' ''TextBlock''`）が記録された。
メッセージのとおり、`{Binding PriceHeader}` の起点は ViewModel ではなく `TextBlock` 自身になっている。
この書き方は `Visibility` や `IsReadOnly` には使えないこともあり、列のプロパティは `BindingProxy` に揃えるほうが把握しやすい。

---

## 列のバインドは BindingProxy を第一候補にする

列の `Header`・`Visibility`・`IsReadOnly` を ViewModel に結びつけるなら、`Freezable` を継承した `BindingProxy` をウィンドウのリソースに置き、`Source={StaticResource Proxy}` で参照する。
`DataContext` の差し替えに追従し、コードビハインドも要らず、参照先の制約も無い。
型を 1 つ足したくない場合は `x:Reference` で `DataGrid` の外の要素を参照してもよいが、`DataGrid` 自身を指すと読み込みで例外になる。
コードビハインドで `Source` に ViewModel を渡す書き方は、`DataContext` を差し替える画面では使わない。

列ではなくテンプレートや `ContextMenu` の中から親の ViewModel へ届かせる方法は、[WPF の DataTemplate 内から親の DataContext にバインドできない原因と RelativeSource の使い分け](/ja/articles/wpf-datatemplate-parent-datacontext-binding/) で扱っている。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11
- 対象コントロール・機能: `DataGrid` の `DataGridTextColumn`（`Header`・`Visibility`・`IsReadOnly`）
- アーキテクチャ: MVVM（列の見出し・表示・編集可否を ViewModel が持つ構成）。コードビハインドの書き方は比較のためだけに測った
- 計測の方法: `tools/screenshot-capture` の `DataGridColumnBindingScene` で、書き方ごとに XAML を `XamlReader` で読み込んでウィンドウに表示し、列のプロパティの値と `System.Windows.Data` のトレースを記録した。続けて ViewModel のプロパティを変えた後と `DataContext` を差し替えた後の `Header` を記録した。ビルド時にコンパイルされる XAML は、`x:Class` を持つ `UserControl` 2 つで同じ書き方を測った。.NET Framework 4.8 では測っていない

---

<!-- 関連記事 -->
- [WPF の DataTemplate 内から親の DataContext にバインドできない原因と RelativeSource の使い分け](/ja/articles/wpf-datatemplate-parent-datacontext-binding/)：セルのテンプレートや `ContextMenu` の中から親の ViewModel へ届かせる方法
