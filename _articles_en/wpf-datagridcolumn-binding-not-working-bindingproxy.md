---
layout: article-en
title: "WPF DataGridColumn Header and Visibility Bindings Not Working: Cause and the BindingProxy Fix"
seo_title: "WPF DataGridColumn Binding Not Working: BindingProxy Fix"
date: 2026-12-16
category: WPF
excerpt: "DataGridColumn Header, Visibility, and IsReadOnly bindings fail as the column is outside the element tree. Measured: BindingProxy, x:Reference, and code-behind."
image: /images/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding.png
---

A common need in a `DataGrid` is a column header that follows a view model string, or a column that is hidden depending on permissions, yet writing `{Binding}` on the `Header` or `Visibility` of a `DataGridTextColumn` puts no value there.
No exception is thrown, and the only sign is one `System.Windows.Data Error: 2` line per binding in the Output window.
The cause is that the column (`DataGridColumn`) is not part of the element tree and does not inherit a `DataContext`.
This article shows by measurement that a plain `Binding`, `RelativeSource`, and `ElementName` all fail to reach the view model, compares three approaches that do reach it (a `BindingProxy` derived from `Freezable`, `x:Reference`, and code-behind), and shows why `BindingProxy` is the first choice.
The target is a WPF screen whose view model owns the column settings under MVVM, measured on .NET 10 (not measured on .NET Framework 4.8).

---

## Problem: Header, Visibility, and IsReadOnly bindings do not reach the column

> **Author's note:**
> FlatFileList, the author's own app, binds the `Visibility` of 20 `DataGridTemplateColumn` columns, one per folder level, to view model flags (`IsDirectory1Exists` and so on) through a `BindingProxy` placed in the window resources.

Suppose the list's view model holds the price column header (`PriceHeader`), whether the cost column is shown (`IsCostVisible`), and whether the price is locked against editing (`IsPriceLocked`).
Following the same habit as the cell `Binding`, `{Binding}` is written on the column properties as well.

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

When a view model with `PriceHeader` set to `"Price (JPY)"` and `IsCostVisible` set to `false` is given as the `DataContext`, the header stays empty and the cost column remains visible.
The upper half of the figure below uses the `Header` and `Visibility` bindings of this XAML as they are, and the lower half rewrites them with the `BindingProxy` described later.

<figure class="article-figure">
  <img src="/images/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding.png" alt="A window with two DataGrids stacked vertically. In the upper one, which uses a plain Binding, the Price column header is empty and the Cost column is shown. In the lower one, which uses BindingProxy, the header reads Price (JPY) and the Cost column is hidden." width="470" height="272" loading="lazy">
  <figcaption>Two DataGrids given the same view model (PriceHeader="Price (JPY)", IsCostVisible=false). The upper one uses a plain {Binding}; the lower one goes through BindingProxy. For readability, the column widths are equalized, row editing is disabled, and the Header binding expression is shown above each DataGrid. Captured on .NET 10 / Windows 11.</figcaption>
</figure>

The cell values (120, 80, and so on) are shown even in the upper grid.
A binding written on the column's `Binding` property is applied to the element generated in each cell (such as a `TextBlock`) rather than to the column itself, so it resolves against the row data.
What fails is a binding on a property that the column itself owns, such as `Header`, `Visibility`, or `IsReadOnly`.

---

## Cause: DataGridColumn is outside the element tree and inherits no DataContext

`DataGridColumn` derives directly from `DependencyObject` and is not a `FrameworkElement` ([DataGridColumn class](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.datagridcolumn)).
`DataContext` is a property inherited from parent to child `FrameworkElement` (and `FrameworkContentElement`), so it never reaches a column that is not in the element tree.
A binding without an explicit source starts from the `DataContext` of its target, so `{Binding PriceHeader}` written on a column cannot find a starting point at all.

The values that actually ended up on the column, along with the `System.Windows.Data` trace, were recorded for each way of writing the binding.

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-matrix.en.md %}

The view model is PriceHeader="Price (JPY)", IsCostVisible=false, IsPriceLocked=true, all different from the column defaults (null, Visible, False).
The proxy is placed in Window.Resources (except in the DataGrid.Resources row).
The targets of x:Reference are the TextBlock before the DataGrid, the TextBlock after it, the parent StackPanel, and the DataGrid itself.
The targets of ElementName are the TextBlock before the DataGrid and the DataGrid itself.
The code-behind bindings are attached before the window is shown.
×3 means three lines with the same number and target element.
Measured by DataGridColumnBindingScene in tools/screenshot-capture, showing XAML loaded with XamlReader.
.NET 10 / Windows 11.
{: .table-caption}

A plain `{Binding}` and `ElementName` produce `Error 2`, `RelativeSource` produces `Error 4`, and in every case the column keeps its default values.
Each of the three binding expressions writes one line, for three lines in total.
`RelativeSource` walks up the element tree looking for a `DataGrid`, but the column is not in the tree, so nothing is found.
`ElementName` produces `Error 2` whether it names the `DataGrid` itself or the `TextBlock` before it (the "ElementName to an element outside the DataGrid" row of the table).
The message for each trace number is shown below.

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-trace.en.md %}

Trace messages recorded during the measurement in the first table.
The part from BindingExpression: onward (path, HashCode) is omitted.
{: .table-caption}

For the failed column bindings (`Error 2` and `Error 4`), the target element is always `DataGridTextColumn`.
When `Cannot find governing FrameworkElement` shows up in the Output window, the binding target is outside the element tree.
Besides the column, the same message appeared for a proxy placed in the resources that derives only from `DependencyObject` (the "proxy derived from DependencyObject" row of the first table).
`Error 40` is the record for the `TextBlock` in `Header`, covered in a later section.

---

## Three approaches that reach the view model from a column

In the first table, all three column properties received their values with three approaches: `BindingProxy`, `x:Reference` (when it refers to an element that does not contain the column), and code-behind.

### Put a BindingProxy (Freezable) in the resources

Create a class that derives from `Freezable` and has a single dependency property of type `object`.
`CreateInstanceCore` is an abstract method of `Freezable`, and it only needs to return a new instance of its own type.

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

This class is a component that relays a binding and contains no screen logic.
Place it in the window resources, give its `Data` a `{Binding}` (the window's `DataContext`), and reference it from the columns with `Source={StaticResource Proxy}`.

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

The column bindings name their `Source` explicitly, so they do not go looking for a `DataContext`.
Instead, the `Data` of `BindingProxy` must receive the `DataContext`.
In the measurement, a `Freezable` proxy placed in `Window.Resources` or `DataGrid.Resources` received the window's `DataContext` (also inherited by the `DataGrid`) in its `Data`.
A proxy derived only from `DependencyObject` produced `Error 2` when placed in `Window.Resources`.

### Use x:Reference to an element that does not contain the column

`x:Reference` refers directly to a named element while the XAML is loaded.
It does not walk the element tree, so even a column can read the `DataContext` of the referenced element.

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

No extra type is needed, but the reference target must be an element that does not contain the column.
Elements before and after the `DataGrid` resolved, while the `DataGrid` itself and the parent `StackPanel` failed on load (see below).
Note that the official documentation states that WPF markup-compiled XAML (BAML) does not support XAML 2009 features, and recommends `ElementName` for most scenarios ([x:Reference Markup Extension](https://learn.microsoft.com/en-us/dotnet/desktop/xaml-services/xreference-markup-extension)).
In this article's measurement, the `Header` bound through `x:Reference` still resolved in XAML compiled on .NET 10 (see the table for XAML compiled at build time below).

### Pass the view model as Source in code-behind

Code-behind attaches a binding with an explicit `Source` to the column.
The `DataGrid` is given `x:Name="ProductGrid"`, and the second column (the price column) is taken from `Columns`.
The view model is received through the constructor (created through DI or similar).
In the MVVM style used here, the code-behind contains nothing but `InitializeComponent`, so this approach is listed only for comparison.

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

The object passed as `Source` is the view model instance at that moment.
`IsReadOnly` can be bound the same way, and `Visibility` with `BooleanToVisibilityConverter` set as the `Converter`; as the first table shows, all three receive their values.

---

## Decision criteria: following replacement, code-behind, and reference targets

All three give the same values right after loading, so the differences show up in the following points.

- **Whether it follows a replaced window `DataContext`.**
  On a screen that switches to another view model while open, a column that keeps looking at the old view model shows inconsistent data.
- **Whether code-behind is required.**
  If views are written with XAML and bindings only under MVVM, the code-behind approach is not an option.
- **Whether the reference target or placement has conditions.**
  `x:Reference` names its target, and `BindingProxy` is placed as a resource, so each has conditions on where it can be written.

---

## Results per criterion: only code-behind does not follow replacement

The `Header` was recorded after changing a view model property and after replacing the `DataContext` with another view model.

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-follow.en.md %}

Header after changing PriceHeader of the first view model (which raises INotifyPropertyChanged) to "Price (USD)", and after assigning another view model with PriceHeader="Unit price" to the window's DataContext.
Other conditions are the same as in the first table.
{: .table-caption}

Only the code-behind approach keeps showing `"Price (USD)"` from the first view model after the replacement.
Because a specific instance was passed as `Source`, the binding's starting point does not change when the `DataContext` does.
`BindingProxy` and `x:Reference` both read the view model through the window's `DataContext`, so they follow a replacement of the window's `DataContext`.

| Approach | DataContext replacement | Code-behind | Conditions on target or placement |
|---|---|---|---|
| `BindingProxy` | Followed | Not needed | Placed in resources (confirmed with `Window.Resources` and `DataGrid.Resources`, and with `UserControl.Resources` in compiled XAML) |
| `x:Reference` | Followed | Not needed | Cannot point to an element that contains the column (the `DataGrid` itself or a parent) |
| Code-behind | Not followed | Needed | The `DataGrid` needs an `x:Name`, and the column is taken by index |

With XAML compiled at build time (BAML), the `Header` of the plain `Binding`, `BindingProxy`, and `x:Reference` gave the same results as XAML loaded with `XamlReader`.

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-compiled.en.md %}

Results of building a UserControl with x:Class, loading it through InitializeComponent, and placing it in a Window.
The proxy is in UserControl.Resources, and the DataContext is set on the Window.
The first view model is the same as in the first table, and the replacement view model is the same as in the DataContext replacement table.
.NET 10 / Windows 11.
{: .table-caption}

---

## A proxy derived only from DependencyObject does not reach the column

Deriving `BindingProxy` from `DependencyObject` and dropping the `CreateInstanceCore` override still compiles and throws no exception.
As the first table shows, however, the `Data` binding fails with `Error 2`, and nothing reaches the column.
The base class alone brings the symptom back, so the proxy's base class should stay `Freezable`.

---

## x:Reference to an element that contains the column fails on load

Referencing the `DataGrid` that contains the column, or the parent `StackPanel`, with `x:Reference` raises a `XamlParseException` while the XAML is loaded.
The message of the innermost exception is as follows.

{% include tables/articles/wpf-datagridcolumn-binding-not-working-bindingproxy/datagridcolumn-binding-exception.en.md %}

Exceptions raised when loading those two rows of the first table.
The XAML was loaded again with the UI language set to English, and the first two sentences of the message were recorded.
.NET 10 / Windows 11.
{: .table-caption}

As the message says, a property of a `MarkupExtension` (here, `Source` of `Binding`) cannot reference an object that references the result of that extension.
Both the `DataGrid` and the parent `StackPanel` contain the column, and the column's `Header` is the result of that `Binding`.
Rewriting the failing `ElementName` expression to name the `DataGrid` with `x:Reference` instead runs into this exception.

---

## A plain Binding in a TextBlock placed in Header points to the TextBlock itself

For the header alone, another option is to put a `TextBlock` in `Header` and bind inside it.

```xml
<DataGridTextColumn Binding="{Binding Price}">
    <DataGridTextColumn.Header>
        <TextBlock Text="{Binding PriceHeader}" />
    </DataGridTextColumn.Header>
</DataGridTextColumn>
```

In the measurement, `Text` stayed empty and `Error 40` (`'PriceHeader' property not found on 'object' ''TextBlock' (Name='')'`) was recorded with the `TextBlock` as its target.
As the message says, the starting point of `{Binding PriceHeader}` is the `TextBlock` itself, not the view model.
Writing `{Binding DataContext.PriceHeader, RelativeSource={RelativeSource AncestorType=DataGrid}}` in the same `TextBlock` delivered the value and followed both a property change and a `DataContext` replacement (the last rows of the first table and of the `DataContext` replacement table).
This form works only for `Header`, however, and cannot be used for `Visibility` or `IsReadOnly`.

---

## Use BindingProxy first for column bindings

To tie a column's `Header`, `Visibility`, or `IsReadOnly` to the view model, place a `BindingProxy` derived from `Freezable` in the window resources and reference it with `Source={StaticResource Proxy}`.
It follows a replaced window `DataContext`, needs no code-behind, and does not require choosing an element by name.
If adding a type is undesirable, `x:Reference` to an element before or after the `DataGrid` also works, but pointing it at the `DataGrid` itself or a parent fails on load.
Passing the view model as `Source` in code-behind should not be used on screens that replace the `DataContext`.

Reaching the parent view model from inside a template or a `ContextMenu`, rather than from a column, is covered in [Binding to the Parent DataContext from Inside a WPF DataTemplate](/articles/wpf-datatemplate-parent-datacontext-binding/).

---

## Environment tested

- Tested on: .NET 10 / Windows 11
- Target control / feature: `DataGridTextColumn` of `DataGrid` (`Header`, `Visibility`, `IsReadOnly`)
- Architecture: MVVM, where the view model owns the column header, visibility, and read-only state.
  The code-behind approach was measured only for comparison.
- How it was measured: the `DataGridColumnBindingScene` scene in `tools/screenshot-capture` loaded the XAML for each approach with `XamlReader`, showed it in a window, and recorded the column property values and the `System.Windows.Data` trace.
  It then recorded the `Header` after changing a view model property and after replacing the `DataContext`.
  For approaches that failed on load, the XAML was loaded again with the UI language set to English and to Japanese, and the exception messages were recorded.
  For XAML compiled at build time, the `Header` was measured with two `UserControl` classes that have `x:Class`.
  Not measured on .NET Framework 4.8.

---

<!-- Related articles -->
- [Binding to the Parent DataContext from Inside a WPF DataTemplate](/articles/wpf-datatemplate-parent-datacontext-binding/): how to reach the parent view model from inside item templates and a `ContextMenu`
