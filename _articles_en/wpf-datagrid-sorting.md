---
layout: article-en
title: "How to Implement DataGrid Sorting in WPF"
date: 2026-04-20
category: WPF
excerpt: "Covers built-in column-header sorting in the WPF DataGrid, sorting from code-behind, and custom sort logic with ListCollectionView.CustomSort."
image: /images/articles/wpf-datagrid-sorting/datagrid-sort-glyph-sync.png
---

The WPF `DataGrid` sorts its rows ascending or descending when a column header is clicked, and with the default settings a column whose `SortMemberPath` resolves needs no extra code.
Sorting from code through `Items.SortDescriptions` must update each column's `SortDirection` as well; otherwise the header arrow disagrees with the row order.
Comparison rules that a `SortDescription` cannot express go through `ListCollectionView.CustomSort`, but `CustomSort` and `SortDescriptions` do not stack: only the one set last remains.
This applies to WPF on .NET 6 or later (C# 10 or later), and to both code-behind and MVVM.

---

## Basic usage: column-header sorting, and choosing a mechanism per use case

| Scenario              | Recommended approach                        |
| --------------------- | ------------------------------------------- |
| Simple column sorting | `CanUserSortColumns="True"` (default)       |
| Programmatic sort     | `SortDescriptions` + update `SortDirection` |
| Custom sort logic     | `ListCollectionView.CustomSort`             |

For most line-of-business apps the default mechanism covers the common cases.
Reach for `CustomSort` only when the data requires special ordering that `SortDescription` cannot express.

The examples assume the grid is bound to an observable collection of a `Product` type that exposes `Name` and `Price` properties.

By default, every column in a `DataGrid` is sortable as long as its `SortMemberPath` can be resolved against the bound data source:

```xml
<DataGrid ItemsSource="{Binding Products}"
          AutoGenerateColumns="False"
          CanUserSortColumns="True">
  <DataGrid.Columns>
    <DataGridTextColumn Header="Name"  Binding="{Binding Name}"  SortMemberPath="Name" />
    <DataGridTextColumn Header="Price" Binding="{Binding Price}" SortMemberPath="Price" />
  </DataGrid.Columns>
</DataGrid>
```

Clicking the **Name** header once sorts ascending, and clicking again reverses to descending.  
The default behavior does not return to an unsorted state, so clear logic must be implemented explicitly when needed — see [How to Reset DataGrid Sorting in WPF](/articles/wpf-datagrid-sort-reset/) for that pattern.  

The table below records what lands in `SortMemberPath` and `CanUserSort` for each way of declaring a column.

{% include tables/articles/wpf-datagrid-sorting/datagrid-sortability.en.md %}

Measured on .NET 10 / Windows 11, varying only the column declaration. <code>order after a header click</code> is the order after running the same sort that a click on that column's header runs; the original order is carol, alice, bob.
{: .table-caption}

**`SortMemberPath` is filled in from the `Binding` path even when it is not written.** Stating it in the XAML above makes the intent explicit; omitting it produces the same result.

The fourth row is the one to note.
A `DataGridTemplateColumn` with neither a `Binding` nor an explicit `SortMemberPath` ends up with an empty `SortMemberPath`, and **`CanUserSort` becomes `False`** as well.
It stays out of sorting even with `CanUserSortColumns` set to `True`.
Making a template column sortable requires stating `SortMemberPath` explicitly; the last row, a template column with `SortMemberPath="Name"`, sorted by name.

---

## Controlling Sorting from Code

Sorting can be triggered programmatically by manipulating `DataGrid.Items.SortDescriptions`:

```csharp
using System.ComponentModel;

dataGrid.Items.SortDescriptions.Clear();
dataGrid.Items.SortDescriptions.Add(
    new SortDescription(nameof(Product.Price), ListSortDirection.Descending));
```

The view re-sorts as soon as a `SortDescription` is added, so no `Items.Refresh()` call is needed.

Reset the column-header sort glyph too so the UI stays in sync:

```csharp
foreach (var col in dataGrid.Columns)
    col.SortDirection = null;

var priceCol = dataGrid.Columns.First(c => c.SortMemberPath == nameof(Product.Price));
priceCol.SortDirection = ListSortDirection.Descending;
```

Without this glyph update the header arrow still points at the previous column, even though the rows are ordered correctly, which makes the sorted state look inconsistent to the user.  

<figure class="article-figure">
  <img src="/images/articles/wpf-datagrid-sorting/datagrid-sort-glyph-sync.png" alt="Two DataGrid controls side by side. In the left one the rows are ordered by Price descending while an ascending arrow remains on the Name column. In the right one the descending arrow is on the Price column and matches the row order." width="460" height="171" loading="lazy">
  <figcaption>Both grids started from a state sorted by <code>Name</code> ascending, and then had their <code>SortDescriptions</code> replaced with <code>Price</code> descending. The left grid updated only <code>SortDescriptions</code>, so the rows follow <code>Price</code> descending while the arrow stays on the <code>Name</code> column. The right grid also updated <code>SortDirection</code>, so the arrow points at <code>Price</code> descending.</figcaption>
</figure>

---

## Custom Sort Logic with ListCollectionView

For comparison rules that `SortDescriptions` cannot express — such as an ordinal, culture-independent string comparison (a `SortDescription` compares strings with culture-aware rules) or sorting by an expression not exposed as a public property — use `ListCollectionView.CustomSort`. (`SortDescriptions` can still sort by a public property whose getter computes a value; the limit is comparisons not exposed as a property.) Multi-level sorting does not need it: add several `SortDescription` entries instead.  
`CollectionViewSource.GetDefaultView` returns an `ICollectionView`, which does not expose `CustomSort`.
Unless the source is itself a view, the type of the default view is decided by the source's type in the following order (per [`ViewManager`](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/ViewManager.cs) in WPF for .NET 10).
A source that implements `ICollectionViewFactory` gets the view it creates (as a `CompositeCollection` does).
Otherwise, if the source (or, for an `IListSource`, the list returned by `GetList()`) implements `IBindingList`, the view is a `BindingListCollectionView`, and if it implements `IList`, a `ListCollectionView`.
A `List<T>` or an `ObservableCollection<T>` gets a `ListCollectionView`, and a `DataView` gets a `BindingListCollectionView`.
So narrow the type with a pattern match rather than an unconditional cast that could throw `InvalidCastException`:

```csharp
if (CollectionViewSource.GetDefaultView(dataGrid.ItemsSource) is ListCollectionView view)
{
    view.CustomSort = Comparer<Product>.Create((a, b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name));
}
```

`CustomSort` and `SortDescriptions` do not stack; the one set last replaces the other. Setting `CustomSort` cleared `SortDescriptions`, and adding a `SortDescription` afterward reset `CustomSort` to `null`. The reference for [`ListCollectionView.CustomSort`](https://learn.microsoft.com/dotnet/api/system.windows.data.listcollectionview.customsort) states the first half: setting the property clears `SortDescriptions`. Switching back to `SortDescriptions` therefore needs no extra step.

{% include tables/articles/wpf-datagrid-sorting/datagrid-customsort-refresh.en.md %}

Measured on .NET 10 / Windows 11 on the default view of a three-item collection, and on a <code>DataGrid</code> bound to it for the last row.
{: .table-caption}

---

## Constraints and boundaries

- `SortMemberPath` is required when it differs from the column's `Binding` path, and for a template column that has no `Binding` (the fourth row of the table above).
  For a plain `DataGridTextColumn` bound to a simple property, sorting works without it, but specifying it explicitly avoids surprises when the binding path is complex.
- `Items.Refresh()` rebuilds the view, but it is not needed after changing `SortDescriptions`. In the measurement above, a `Refresh` with a row selected kept both `SelectedItem` and `CurrentCell`.  
- `CustomSort` is a property of `ListCollectionView`.
  A view over another source — such as the `BindingListCollectionView` returned for a `DataView` — is not a `ListCollectionView` and offers no `CustomSort`, which is why the pattern match above skips it.
  For those sources the ordering must come from another mechanism, such as `SortDescriptions` or sorting at the data source.
- Sorting changes only the display order, not the underlying collection. Code that iterates the bound collection directly still sees the original order.  

---

## Environment tested

- Tested on: .NET 10 / Windows 11
- Target control / feature: WPF `DataGrid` (`System.Windows.Controls`)
- How it was measured: the two measured tables and the figure come from `DataGridSortingScene` in `tools/screenshot-capture`.
  It reads `SortMemberPath`, `CanUserSort`, and the order after sorting from `DataGrid` instances that differ only in their column declarations.
  From a `ListCollectionView` it reads the number of `SortDescriptions` and the order after each operation, and whether `CustomSort` goes back to `null` when a `SortDescription` is added after setting `CustomSort`.
  It selects a row and sets the current cell in a `DataGrid` bound to the same collection, calls `Items.Refresh()`, and then reads `SelectedItem` and `CurrentCell`.

---

<!-- Related articles -->
- [DataGrid (WPF Standard Control Demo App)](/apps/wpf-standard-control-demo/datagrid.html): measures the order produced by header clicks and why sorting from code fails while a cell is being edited
