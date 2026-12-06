---
layout: article-ja
title: "WPF DataGrid の並び替えを実装する方法"
date: 2026-04-20
category: WPF
excerpt: "WPF DataGrid の列ヘッダーによる標準のソートに加え、コードからのソート制御と ListCollectionView.CustomSort による独自ロジックの並び替えを実装例とともに解説し、用途ごとに使う仕組みを一覧にまとめる。"
image: /images/articles/wpf-datagrid-sorting/datagrid-sort-glyph-sync.png
---

WPF の `DataGrid` は、列ヘッダーのクリックで行を昇順・降順に並べ替える機能を標準で備えており、既定の設定のままなら、`SortMemberPath` を解決できる列に追加のコードは要らない。
コードから `Items.SortDescriptions` で並べ替えるときは、列の `SortDirection` も更新しないと、ヘッダーの矢印が行の並びと食い違う。
`SortDescription` で表せない比較規則には `ListCollectionView.CustomSort` を使うが、`CustomSort` と `SortDescriptions` は後から設定したほうだけが残る。
対象は .NET 6 以降（C# 10 以降）の WPF である。

---

## 基本の使い方: 列ヘッダーのクリックで並べ替える

並べ替えの要件ごとに使う仕組みは次のとおりで、本記事は表の上から順に扱う。

| シナリオ               | 使う仕組み                                 |
| ---------------------- | ------------------------------------------ |
| 単純な列ソート         | `CanUserSortColumns="True"`(デフォルト)  |
| コードからのソート     | `SortDescriptions` ＋ `SortDirection` 更新 |
| カスタムソートロジック | `ListCollectionView.CustomSort`            |

`CustomSort` を使うのは、`SortDescription` で表せない比較規則が要るときである。

以降の例では、`Name` と `Price` プロパティを持つ `Product` 型を要素とする `ObservableCollection<Product>` に `DataGrid` がバインドされていることを前提とする。

`DataGrid` の各列は、`SortMemberPath` がバインド先のデータソースに対して解決できる限り、標準で並び替え可能になる。

```xml
<DataGrid ItemsSource="{Binding Products}"
          AutoGenerateColumns="False"
          CanUserSortColumns="True">
  <DataGrid.Columns>
    <DataGridTextColumn Header="商品名"  Binding="{Binding Name}"  SortMemberPath="Name" />
    <DataGridTextColumn Header="価格"   Binding="{Binding Price}" SortMemberPath="Price" />
  </DataGrid.Columns>
</DataGrid>
```

列ヘッダーを 1 回クリックで昇順、もう 1 回で降順に切り替わる。
標準機能では未ソート状態への復帰は行われないため、解除が必要な場合はコードで明示的に制御する。
未ソート状態へ戻す実装については [WPFのDataGridのソートを初期化する方法](/ja/articles/wpf-datagrid-sort-reset/) を参照する。

列の作り方を変えて、`SortMemberPath` と `CanUserSort` に何が入るかを測った結果が次の表である。

{% include tables/articles/wpf-datagrid-sorting/datagrid-sortability.ja.md %}

.NET 10 / Windows 11 で、列の宣言だけを変えて測った結果。「見出しをクリックした後の並び順」は、その列のヘッダーのクリックで走るのと同じ並べ替えを実行した後の並びである。元の並びは carol, alice, bob。
{: .table-caption}

**`SortMemberPath` を書かなくても、`Binding` のパスが自動で入る。** 上の XAML で `SortMemberPath` を明示しているのは意図を明確にするためであり、省いても同じ結果になる。

注目すべきは 4 行目である。
`Binding` を持たない `DataGridTemplateColumn` では `SortMemberPath` が空になり、**`CanUserSort` も `False` になる**。
`CanUserSortColumns` を `True` にしていても、並び替えの対象にならない。
テンプレート列を並び替え可能にするには `SortMemberPath` を明示する。
最終行の、`SortMemberPath="Name"` を明示したテンプレート列は名前順に並んだ。

---

## コードでソートを制御する

`DataGrid.Items.SortDescriptions` を直接操作することで、ユーザー操作を介さずプログラムからソートをかけられる。
この節は `DataGrid` の並べ替えの API そのものを示すため、例のコードは `DataGrid` を直接操作する。

```csharp
using System.ComponentModel;

dataGrid.Items.SortDescriptions.Clear();
dataGrid.Items.SortDescriptions.Add(
    new SortDescription(nameof(Product.Price), ListSortDirection.Descending));
```

ビューは `SortDescription` を足した時点で並べ替えられるため、`Items.Refresh()` を呼ぶ必要はない。

このとき、列ヘッダーに表示されるソートグリフ(矢印)も同期させる。

```csharp
foreach (var col in dataGrid.Columns)
    col.SortDirection = null;

var priceCol = dataGrid.Columns.First(c => c.SortMemberPath == nameof(Product.Price));
priceCol.SortDirection = ListSortDirection.Descending;
```

グリフを更新しないと、行は正しく並んでいるのにヘッダーの矢印が以前の列を指したままになり、ソート状態がユーザーには不整合に見える。

<figure class="article-figure">
  <img src="/images/articles/wpf-datagrid-sorting/datagrid-sort-glyph-sync.png" alt="2 つの DataGrid を並べた画面。左は行が Price の降順に並んでいるのに Name 列に昇順の矢印が残っている。右は Price 列に降順の矢印が付いており、行の並びと一致している。" width="460" height="171" loading="lazy">
  <figcaption>いずれも <code>Name</code> の昇順で表示していた状態から、<code>SortDescriptions</code> を <code>Price</code> の降順へ差し替えた直後。左は <code>SortDescriptions</code> だけを更新したため、行は <code>Price</code> の降順になっているのに矢印が <code>Name</code> 列に残る。右は <code>SortDirection</code> も更新しており、矢印が <code>Price</code> 列の降順を指している。</figcaption>
</figure>

---

## ListCollectionView によるカスタムソート

カルチャに依存しない序数比較の文字列ソート（`SortDescription` はカルチャの規則で文字列を比べる）や、public プロパティとして公開されていない式による並び替えなど、標準の `SortDescription` では表現できない比較規則が必要なケースでは `ListCollectionView.CustomSort` を使う（`SortDescription` は getter が値を計算する public プロパティなら並び替えできるが、プロパティとして公開されていない比較には対応できない）。
なお、複数キーによる多段ソートは `SortDescriptions` に複数の `SortDescription` を追加すれば表現できるため、`CustomSort` は不要である。
ここで注意が必要なのは戻り値の型である。
`CollectionViewSource.GetDefaultView` が返すのは `ICollectionView` であり、この型は `CustomSort` を公開していない。
`List<T>` や `ObservableCollection<T>` のような通常のリストでは具象型が `ListCollectionView` になるが、`DataView` をソースとするビューは `BindingListCollectionView` で、ソースの種類によっては別の型になる（[`CollectionView` のリファレンス](https://learn.microsoft.com/dotnet/api/system.windows.data.collectionview)の備考）。
そのため、例外を投げうる無条件のキャストではなく、パターンマッチで型を絞り込む。
この節も `DataGrid` が並べ替えに使うビューそのものを示すため、例のコードは `dataGrid.ItemsSource` から既定のビューを取り出す。

```csharp
if (CollectionViewSource.GetDefaultView(dataGrid.ItemsSource) is ListCollectionView view)
{
    view.CustomSort = Comparer<Product>.Create((a, b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
}
```

`CustomSort` と `SortDescriptions` は重ならず、後から設定したほうだけが残る。`CustomSort` を設定すると `SortDescriptions` は消え、その後に `SortDescription` を足すと `CustomSort` は `null` に戻った。[`ListCollectionView.CustomSort` のリファレンス](https://learn.microsoft.com/dotnet/api/system.windows.data.listcollectionview.customsort)には、前半（このプロパティを設定すると `SortDescriptions` が消えること）が書かれている。そのため、`SortDescriptions` に戻すのに特別な手順は要らない。

{% include tables/articles/wpf-datagrid-sorting/datagrid-customsort-refresh.ja.md %}

.NET 10 / Windows 11 で、3 件のコレクションの既定のビューと、それにバインドした <code>DataGrid</code>（最終行）で測った結果。
{: .table-caption}

---

## 制約と境界

- `SortMemberPath` が必須になるのは、列の `Binding` パスと並び替えキーが異なる場合と、テンプレート列（`DataGridTemplateColumn` は `Binding` を持たないため、`SortMemberPath` が自動では入らない）の場合である。
  単純なプロパティにバインドした `DataGridTextColumn` では省略してもソートは機能するが、バインドパスが複雑な場合は明示しておくと予期しない挙動を避けられる。
- `Items.Refresh()` はビューを再構築するが、`SortDescriptions` を変えた後に呼ぶ必要はない。上の計測では、行を選択した状態で `Refresh` を呼んでも `SelectedItem` と `CurrentCell` は残った。
- `CustomSort` は `ListCollectionView` のプロパティで、`List<T>` や `ObservableCollection<T>` の既定のビューは `ListCollectionView` になる。
  `DataView` に対して返される `BindingListCollectionView` などは `ListCollectionView` ではなく `CustomSort` を持たないため、上記のパターンマッチはこれをスキップする。
  この種のソースでは、`SortDescriptions` やデータソース側での並び替えなど別の手段で順序を決める。
- ソートが変えるのは表示上の順序だけであり、元のコレクションの並びは変わらない。バインド先のコレクションを直接反復するコードは元の順序のままを見る。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11
- 対象コントロール・機能: WPF `DataGrid`（`System.Windows.Controls`）
- アーキテクチャ: コードビハインド（例のコードは `DataGrid` を直接操作する）
- 計測の方法: 2 つの計測の表と図は `tools/screenshot-capture` の `DataGridSortingScene` で取得した。
  列の宣言だけを変えた `DataGrid` で、`SortMemberPath`・`CanUserSort`・並べ替えた後の順序を読み取った。
  `ListCollectionView` で、操作ごとに `SortDescriptions` の件数と並び順を読み取り、`CustomSort` を設定した後に `SortDescription` を足すと `CustomSort` が `null` に戻るかを読み取った。
  同じコレクションにバインドした `DataGrid` で行を選び、現在のセルを設定してから `Items.Refresh()` を呼び、`SelectedItem` と `CurrentCell` を読み取った。

---

<!-- 関連記事 -->
- [DataGrid（WPF 標準コントロールデモアプリ）](/ja/apps/wpf-standard-control-demo/datagrid.html)：見出しのクリックで並ぶ順序と、セルの編集中にコードから並べ替えると失敗する理由を実測したページ
