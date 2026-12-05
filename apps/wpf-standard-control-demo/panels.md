---
layout: control-demo
permalink: /apps/wpf-standard-control-demo/panels.html
title: "Layout Panels"
seo_title: "WPF Grid, StackPanel, DockPanel, WrapPanel, UniformGrid, Canvas Compared"
badge: "Layout"
lead: "Six WPF panels that arrange children (Grid, StackPanel, DockPanel, WrapPanel, UniformGrid, and Canvas), compared by the size they give their children and by what they do with children that do not fit. Except where stated as not measured, every behavior was measured by running it on .NET 10."
description: "WPF Grid, StackPanel, DockPanel, WrapPanel, UniformGrid and Canvas measured on .NET 10: child sizes, overflow, empty-space clicks, ZIndex, and which to choose."
---

## Which panel to choose

Panels differ in how much space they give their children and in what they do when the children do not fit. The measurements on the six panels, and the uses they suggest, compare as follows:

| Panel | Size given to children | Children that do not fit, out-of-range settings | Good for |
|---|---|---|---|
| [Grid](#grid) | The size of their row and column. Star columns lose their ratio when the Grid is sized to its content, as in a horizontal StackPanel | Row and column indexes out of range are clamped to the last row or column | The frame of a window, tables of labels and fields |
| [StackPanel](#stackpanel) | Unlimited in the stacking direction | No wrapping; cut off at the panel's edge | Short rows of a few buttons |
| [DockPanel](#dockpanel) | The space the earlier children left | Not measured for children that do not fit. Children take their edge in the order written, and the last one fills the rest | A frame of tool bars, status bars, and side panes |
| [WrapPanel](#wrappanel) | The child's own size. A child with `VerticalAlignment` `Stretch` grows to the tallest child in its row (`ItemWidth` and `ItemHeight` give fixed slots) | Wraps to the next line; a child larger than its slot is cut off | Tags and rows of short buttons |
| [UniformGrid](#uniformgrid) | Cells of the same size | With both `Rows` and `Columns` set, extra children are placed outside the grid | Boards of equal buttons, calendars |
| [Canvas](#canvas) | Unlimited (children keep their own size) | Not clipped by default; the part outside the Canvas still receives hit tests (`ClipToBounds` defaults to `False`) | Shapes placed by coordinates, badges in a corner |

To stretch a child over an area, put it in a Grid cell, as the last child of a DockPanel, or in a UniformGrid cell. A StackPanel does not stretch children in its stacking direction, and a Canvas stretches them in neither direction: in a Canvas 300 × 200, a Border with `HorizontalAlignment="Stretch"` stayed as wide as its text, and one with `VerticalAlignment="Stretch"` stayed 15.96 high.

Do not put a list that should scroll inside a vertical StackPanel. A ListBox of 1000 items in a vertical StackPanel grew to 19964 high, could not scroll, and created all 1000 items. Limit the height of a list with a Grid row or similar. Avoid a WrapPanel as the `ItemsPanel` of a long list too: it does not virtualize, and as the `ItemsPanel` of a ListBox it created all 1000 items.

When an element does not get the size you expect, the article [WPF Grid, StackPanel, and DockPanel: Finding Why an Element Does Not Stretch with LayoutSlot](/articles/wpf-panel-layout-size-not-stretching/) shows how to tell whether the element's own settings or the space its parent panel gives it are the cause.

## What the six panels have in common

### Empty space does not receive clicks

The default `Background` of a panel is `null`. A hit test where there is no child then finds nothing in the panel, and the click goes to the element behind it. With `Transparent`, the same hit test found the panel; StackPanel and DockPanel were also measured with a color (`AliceBlue`), with the same result. Set `Transparent` when the whole area should react to clicks without painting a color. This was measured on all six panels.

| Panel | Point tested | `Background` is `null` | `Transparent` |
|---|---|---|---|
| Grid | An empty part | The element behind | Grid |
| StackPanel | The middle of an empty panel 30 high | (nothing) | The panel |
| DockPanel | The space left with `LastChildFill="False"` | (nothing) | The panel |
| WrapPanel | Between two labels | (nothing) | The panel |
| UniformGrid | The empty cell of two columns with one label | (nothing) | The grid |
| Canvas | (150, 50), where there is no child, in a Canvas 200 × 100 with a child at (0, 0) | (nothing) | Canvas |

Only the Grid was measured with another element behind it, so with `null` the hit test found that element. The other panels had nothing behind them, so the hit test found nothing.

### ZIndex only orders children of the same panel

Where children overlap, the child with the larger `Panel.ZIndex` is drawn on top. All six panels behaved the same way. That the later child is on top when the values are equal was checked on Grid and Canvas. In StackPanel, DockPanel, WrapPanel, and UniformGrid, two overlapping labels put the second on top with `ZIndex` 1 on the first and 2 on the second, and the first on top with 3 on the first and 2 on the second. In Canvas, rectangle B at `ZIndex` 1 was on top of rectangle A at 0, A at 2 was on top of B, and with both at 0 B, the later child, was on top. In Grid, `ZIndex="1"` on the earlier child brought it to the front.

`ZIndex` only compares children of the same panel. An element with `ZIndex="100"` inside a nested Grid stayed behind a later sibling of that nested Grid, and came to the front only after the nested Grid itself was given a higher `ZIndex`. In StackPanel too, a child of an inner panel with `ZIndex="100"` stayed under a sibling of that inner panel whose `ZIndex` was 0. This is the mechanism behind an overlay such as a loading indicator placed in the same Grid cell as the content.

## Grid {#grid}

Grid arranges its children in rows and columns. Each row and column is sized by a fixed value, by <code>Auto</code> (the size of its content), or by a star (<code>*</code>) share of the space that remains.

### How the three sizing modes share the width

A **Grid** defines its rows with `RowDefinition` and its columns with `ColumnDefinition`, and each child picks a cell with the attached properties `Grid.Row` and `Grid.Column` (zero-based). The three sizing modes work together: in a Grid 440 wide with the columns `Auto` \| `80` \| `1*` \| `2*` and 60-wide content in each column, the columns measured 60 / 80 / 100 / 200. The star columns split the remaining 300 in a 1:2 ratio. Widening the same Grid to 740 changed only the star columns, to 200 / 400.

`MinWidth` and `MaxWidth` limit `Auto` columns as well as fixed ones: `MaxWidth="30"` on an `Auto` column with 60-wide content kept the column at 30. A `Width` below `MinWidth` is raised to it: the demo app starts with `Width="25" MinWidth="30" MaxWidth="100"`, and the column is 30 wide. When `MinWidth` and `MaxWidth` conflict, `MinWidth` wins: `MinWidth="100" MaxWidth="50"` gave 100. Rows follow the same rules. With the demo app's starting values (`Height="20" MinHeight="10" MaxHeight="100"`) the row is 20 high, `Height="5" MinHeight="10"` gave 10, and an `Auto` row with `MaxHeight="15"` and 40-high content was 15 high.

Mixing `Auto` and star definitions can make Grid measure a child twice. In a 2 × 2 Grid whose columns are `Auto`, `*` and rows are `*`, `Auto`, the child in the `Auto`\-column/star-row cell was measured twice on the first layout; with only fixed, only `Auto`, or only star definitions, every child was measured once. This matters for children whose measurement is expensive.

### Where a child ends up

The default of `Grid.Row` and `Grid.Column` is 0, so children that omit them all land in the first cell and overlap. Out-of-range values do not raise an error:

- An index beyond the defined columns or rows places the child in the last one. In a 2 × 2 Grid, `Grid.Column="5" Grid.Row="5"` put the child in the bottom-right cell. The demo app shows this, because its 2 × 2 Grid lets you choose column 2, and the text then stays in the right-hand column.
- A span longer than the remaining columns or rows is cut short. In a three-column Grid, `Grid.Column="1" Grid.ColumnSpan="5"` covered columns 1 and 2 (numbered from 0, so the second and third columns); `RowSpan="5"` in a two-row Grid covered both rows.
- A Grid without any definitions is one cell. Every child is placed in that cell, so they overlap, and a child with `Grid.Column="1"` was still placed in that single cell.

Only invalid numbers are rejected: a negative index or a span of 0 throws `ArgumentException`. Everything else is clamped silently. `Grid.Column` is a number, not a reference to a `ColumnDefinition`, so after a definition is removed a child keeps its number: it then sits in whichever column now has that number, or, if the number is past the new last column, in the last column without any warning (as the clamping above shows). Check the children after removing a definition; the removal itself was not measured.

{% include tables/wpf-standard-control-demo/verification/grid/grid-placement.en.md %}

Where children end up in a 300 &times; 200 Grid (x, y, width, height). Measured on .NET 10 / Windows 11.
{: .table-caption}

### When star columns lose their ratio

Star columns lose their ratio when the Grid is sized to its content instead of the width around it. They do not collapse to zero inside a `StackPanel` or `ScrollViewer`, but they can lose the ratio:

- In a horizontal `StackPanel`, `1*` \| `2*` columns holding 60-wide and 30-wide content became 60 / 30, their content widths.
- A vertical `StackPanel` passes its width down, and the ratio held (133.33 / 266.67).
- In a `ScrollViewer` narrower than the content, the result depends on horizontal scrolling. With it enabled, the columns took their content widths and a scroll bar appeared. With it disabled, the columns kept the 1:2 ratio (20 / 40), which cut off the 60-wide content.

`*` rows did not collapse either: in a ScrollViewer 300 high, `1*` \| `1*` rows with content 20 high were 150 / 150. Putting `Auto` rows inside a `ScrollViewer` is not a problem: three 100-high `Auto` rows in a 120-high ScrollViewer made the Grid 300 high, and the vertical scroll bar appeared.

{% include tables/wpf-standard-control-demo/verification/grid/grid-unbounded.en.md %}

Star columns and rows by container. None of them collapse to zero. Measured on .NET 10 / Windows 11.
{: .table-caption}

### Aligning columns across separate Grids

`SharedSizeGroup` keeps columns (or rows) that share a group name at the same width across separate Grids. This is how form rows built as individual Grids, or items of an `ItemsControl` that each have their own Grid, keep their label columns aligned. Set `Grid.IsSharedSizeScope="True"` on a common ancestor. With 50-wide and 120-wide content, the two `Auto` columns measured 50 / 120 without the scope and 120 / 120 with it.

A star column in a shared group behaves like `Auto`: it also measured 120 / 120 instead of filling the remaining space. In the demo app, the check box switches the scope on and off, and the text boxes change the content of each Grid.

### Grid lines and nesting

`ShowGridLines` draws lines along the row and column boundaries, which helps you check how cells are sized. The lines are drawn by an extra internal visual (`GridLinesRenderer`), and `ShowGridLines` is the only public property of Grid that concerns them. Their color, thickness, and style cannot be set, so use `Border` elements for lines that are part of the design.

Nesting Grids costs little by itself. For 500 TextBlocks, putting each row in its own nested Grid kept the first layout within 5% of a flat Grid over repeated runs. Wrapping every TextBlock in three extra Grids, 1,500 in all, cost 8–25% more. `Auto` columns instead of `*` made no measurable difference. Choose the structure that is easiest to read.

### The Grid page of the demo app

![The Grid page of the demo app, with the control list on the left and the first section, Column / Row](/images/wpf-standard-control-demo/grid.png){: .screenshot-img}

The Grid page of the demo app has a section for each property above, with input controls that change the value while the result is displayed, and a "Show Code" link that shows the XAML of that section. The following XAML is the `ColumnSpan` / `RowSpan` section (`GridUsageControl.xaml`), with the styles and the surrounding GroupBoxes left out and the namespace declarations added. The combo boxes are bound to the spans of the first and second text blocks:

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

StackPanel places its children one after another in a single row or column. It is the simplest panel, and the one whose sizing most often surprises.

### Unlimited space in the stacking direction

A **StackPanel** gives each child unlimited space in the stacking direction. In a vertical panel 200 × 100, a child was measured with 200 × Infinity; in a horizontal one, with Infinity × 100. In the other direction the child is stretched: a child that wanted 40 × 20 was arranged 200 wide in the vertical panel and 100 high in the horizontal one.

### Why a list in a vertical StackPanel stops scrolling

Because of the unlimited space, a list in a vertical StackPanel does not get a limited height. A ListBox of 1000 items in an area 200 high was 200 high, could scroll by 991, and created 10 items. Put inside a vertical StackPanel in the same area, it grew to 19964 high, could not scroll, and created all 1000 items. The article "Why a WPF ScrollViewer Does Not Scroll and How to Fix It" (in the related articles at the end of this page) shows the same for a ScrollViewer. Give a list that should scroll a limited height instead, for example a Grid row.

A StackPanel itself does not virtualize either. With 1000 children in a StackPanel inside a ScrollViewer 200 high, all 1000 were measured, while a ListBox with a limited height created only the items it showed. Use a ListBox rather than a StackPanel for long lists.

### Children never wrap, and the overflow is cut off

The default `Orientation` is `Vertical`, and children never wrap. With the demo app's three labels in a horizontal StackPanel 80 wide, the third label started at 94.69, past the panel's edge. The part beyond the edge is cut off: `ClipToBounds` was `False`, but WPF's layout clip limited the panel to its 80, and a hit test on the third label beyond that edge found nothing. Use WrapPanel to wrap. There is also no `Spacing` property; space children with their `Margin`.

### Measured values for StackPanel

{% include tables/wpf-standard-control-demo/verification/stackpanel/stackpanel-behavior.en.md %}

Sizes given to children, overflow, background, and <code>ZIndex</code>. Measured on .NET 10 / Windows 11.
{: .table-caption}

### The StackPanel page of the demo app

![The StackPanel page of the demo app, with the control list on the left and the first section, Orientation](/images/wpf-standard-control-demo/stackpanel.png){: .screenshot-img}

The StackPanel page of the demo app has three sections: `Orientation`, `Background`, and `ZIndex`. The "Show Code" link under each section displays its XAML. The following XAML is the `ZIndex` section (`StackPanelUsageControl.xaml`), with the styles and the surrounding GroupBoxes left out and the namespace declarations added:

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

DockPanel places each child along one of its edges, in order, and by default gives the last child the space that is left.

### Children take their edge in the order they are written

In a **DockPanel**, each child sets the attached `DockPanel.Dock`; a child without it is docked `Left`. Children take their edge in the order they are written, from the space the earlier children left. In a panel 300 × 100 with a top, a bottom, a left, and a content child, the left child was 44.08 high, between the top and the bottom. Written first, the same left child took the full 100 of the height. So write the children in the order they should take space: a side pane written before the top and bottom bars runs the full height of the window.

The edge decides which dimension a child keeps. In a panel 300 × 100, `Left` and `Right` gave a label its own width and the full height, at x=0 and x=257.66. `Top` and `Bottom` gave it the full width and its own height, 27.96, at y=0 and y=72.04.

### What LastChildFill does to the last child

`LastChildFill` is `True` by default. The last child then fills the rest, and its own `Dock` is ignored: a last child with `Dock="Top"` still filled the remaining 257.66 × 100 beside the first child. Leave `Dock` off the last child in that case, since it has no effect.

Set `LastChildFill="False"` to dock every child to an edge; the remaining space then stays empty. With two labels in a panel 300 wide, `False` left the second label at its own width, 42.34, and `True` stretched it to 257.66. The demo app binds `LastChildFill` to a check box that starts unchecked, so the demo starts at `False`, not at the default `True`.

### Measured values for DockPanel

{% include tables/wpf-standard-control-demo/verification/dockpanel/dockpanel-behavior.en.md %}

Docking, <code>LastChildFill</code>, the order of children, background, and <code>ZIndex</code>. Measured on .NET 10 / Windows 11.
{: .table-caption}

### The DockPanel page of the demo app

![The DockPanel page of the demo app, with the control list on the left and the first section, LastChildFill](/images/wpf-standard-control-demo/dockpanel.png){: .screenshot-img}

The DockPanel page of the demo app has sections for `LastChildFill`, `Dock`, `Background`, and `ZIndex`. The "Show Code" link under each section displays its XAML. The following XAML is the `Dock` section (`DockPanelUsageControl.xaml`), with the styles and the surrounding GroupBoxes left out and the namespace declarations added. `markupextensions` is the prefix for the demo app's own markup extensions:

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

WrapPanel places its children one after another and moves to a new row (or column) when the current one is full.

### Where the items wrap, and how high a row is

By default a **WrapPanel** is `Horizontal`, and `ItemWidth` and `ItemHeight` are `NaN`, so each child keeps its own size. In a panel 150 wide, the demo app's five labels went into two rows of 3 and 2. With `Orientation="Vertical"` and a height of 60, the same five labels, each about 32 high including the margin (27.96 without it), went into five columns of one.

A row is as high as its tallest child. A child 20 high next to one 40 high was stretched to 40 when its `VerticalAlignment` was `Stretch`, and stayed 20 with `Top`.

### Fixed slots with ItemWidth and ItemHeight

`ItemWidth` and `ItemHeight` give every child a slot of the same size; the demo app starts both at 100. With `ItemHeight` 100, the labels were stretched to 96 (100 minus their margin), and the second row started at 100, with its first label at 102 because of the label's margin of 2. With `ItemWidth` 100, a label was stretched to 96.

A child larger than its slot is not shrunk but cut off. A child 150 wide was given 100: its layout clip was 100 wide, and a hit test 20 past it found nothing. Choose `ItemWidth` and `ItemHeight` larger than the largest child.

### Why it stops wrapping in a ScrollViewer

WrapPanel needs a limited width to wrap. In a ScrollViewer whose horizontal scrolling is disabled, the default, the five labels went into 3 rows of 2, 2, and 1: a default ScrollViewer shows its vertical scroll bar (`Visible`), and the panel got 133 of the 150. With `HorizontalScrollBarVisibility="Auto"`, the panel got unlimited width and put all five in one row. Keep horizontal scrolling disabled around a horizontal WrapPanel.

It does not virtualize either. A ListBox 300 × 200 with a WrapPanel as its `ItemsPanel` created all 1000 of its 1000 items, so keep lists in a WrapPanel short.

### Measured values for WrapPanel

{% include tables/wpf-standard-control-demo/verification/wrappanel/wrappanel-behavior.en.md %}

Wrapping, line sizes, <code>ItemWidth</code> and <code>ItemHeight</code>. Measured on .NET 10 / Windows 11.
{: .table-caption}

### The WrapPanel page of the demo app

![The WrapPanel page of the demo app, with the control list on the left and the first section, Orientation](/images/wpf-standard-control-demo/wrappanel.png){: .screenshot-img}

The WrapPanel page of the demo app has sections for `Orientation`, `ItemHeight`, `ItemWidth`, `Background`, and `ZIndex`. The "Show Code" link under each section displays its XAML. The following XAML is the `ItemWidth` section (`WrapPanelUsageControl.xaml`), with the styles, the surrounding GroupBoxes, and the input behavior of the text box left out and the namespace declarations added:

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

UniformGrid places its children in cells of the same size, filling rows from left to right. Only the number of rows or columns is set; there are no row or column definitions.

### How many rows and columns it makes

**UniformGrid** is in the `System.Windows.Controls.Primitives` namespace. `Rows`, `Columns`, and `FirstColumn` are 0 by default. For `Rows` and `Columns`, 0 means "work it out": with neither set, UniformGrid made a square arrangement: for the demo app's five labels it was 3 rows of 3 columns (cells 100 × 66.67 in a 300 × 200 grid), and the labels filled the first 2 rows, leaving the third row empty. Setting one of them fixes that dimension and adds the other as needed. In a grid 300 × 200, the five labels went into 5 rows of cells 300 × 40 with `Columns="1"`, and 3 rows of cells 150 × 66.67 with `Columns="2"`. With `Rows="1"` they went into one row of 5 columns, and with `Rows="2"` into 2 rows of 3 columns.

A `Collapsed` child takes no cell: with the second of five labels collapsed and `Columns="2"`, the third label moved into the second cell, and the grid needed 2 rows instead of 3. Collapse a child to remove it from the grid.

### What happens to children that do not fit

Set only one of `Rows` and `Columns`. When both are set and the children do not fit, the extra children are not dropped but placed outside the grid. With `Rows="2"`, `Columns="2"`, and five labels, the fifth was placed at (0, 200), below the four cells and outside the grid's 200.

### When FirstColumn is reset to 0

`FirstColumn` is the number of empty cells before the first child, which is how a calendar starts the first day of the month on its weekday. The demo app starts at 1 with `Columns="3"` and nine labels: the first label was in the second cell, (100, 0), the third label started the second row, and the grid had 4 rows.

Keep `FirstColumn` below `Columns`. With `FirstColumn` 3 or 4, not less than `Columns`, the grid reset it to 0: after layout the property read 0, the first label was at (0, 0), and the grid had 3 rows. The reset also removes a binding. With `FirstColumn` bound to a text box as in the demo app, typing 4 set it to 0 and removed the binding, and typing 1 afterwards left it at 0.

### How large each cell is

Every cell has the same size. Stretched to 300 wide with three columns, the cells were 100 wide even with a child 150 wide in one of them. When the grid is sized to its content, the widest child sets the size of all cells: the same grid in a horizontal StackPanel had cells 150 wide. One large child therefore makes every cell as large.

### Measured values for UniformGrid

{% include tables/wpf-standard-control-demo/verification/uniformgrid/uniformgrid-behavior.en.md %}

Rows, columns, <code>FirstColumn</code>, and cell size. Measured on .NET 10 / Windows 11.
{: .table-caption}

### The UniformGrid page of the demo app

![The UniformGrid page of the demo app, with the control list on the left and the first section, Columns](/images/wpf-standard-control-demo/uniformgrid.png){: .screenshot-img}

The UniformGrid page of the demo app has sections for `Columns`, `Rows`, `FirstColumn`, `Background`, and `ZIndex`. The "Show Code" link under each section displays its XAML. The following XAML is the `FirstColumn` section (`UniformGridUsageControl.xaml`), with the styles, the surrounding GroupBoxes, the input behavior of the text boxes, and six of the nine labels left out and the namespace declarations added:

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

Canvas places each child at the coordinates given by the attached properties Canvas.Left, Top, Right, and Bottom, at the child's own size.

### Children keep their own size

A **Canvas** measures its children, but with unlimited space: a child was measured with Infinity × Infinity. Each child therefore keeps its own size. In a Canvas 300 wide, a TextBlock was 60.23 wide, and a Border with `HorizontalAlignment="Stretch"` was only as wide as its text, 37.29. Alignment does not stretch a child in a Canvas, so give a child an explicit size if it should fill something.

### Which of Left and Right wins

A child with no position was placed at (0, 0). With the demo app's initial `Canvas.Top` 20 and `Canvas.Left` 20, rectangle A was at (20, 20), 100 × 100, and a negative `Canvas.Left` such as -30 put a child partly left of the Canvas.

`Canvas.Right` and `Canvas.Bottom` lose to `Left` and `Top`: with all four set to 20, the rectangle stayed at (20, 20) and 100 × 100, neither moved nor stretched. Set either `Left` or `Right`, not both. The demo app binds them with `FallbackValue` NaN, so an empty text box leaves them unset (NaN), and "30" sets 30.

### Where Right and Bottom measure from

`Right` and `Bottom` measure from the Canvas's actual size, so the Canvas needs no `Width` for them. With only `Right` 20 and `Bottom` 20, in a Canvas stretched to 300 × 200, the rectangle was at (180, 80), which keeps a badge at a fixed distance from a corner. In a Canvas of size 0, the same rectangle was at (-120, -120).

### Why a Canvas of size 0 still shows its children

The Canvas itself asks for no space. With a rectangle at (20, 20) inside it, a Canvas in a horizontal StackPanel had a `DesiredSize` of 0 × 0, so an auto-sized parent gives it no space; size a Canvas from its parent or with its own `Width` and `Height`. Its children are still shown, because `ClipToBounds` is `False` by default. In a Canvas 200 wide, a rectangle from 150 to 250 was hit at x=230, outside the Canvas. With `ClipToBounds="True"`, which the demo app sets, nothing was hit there. Set it to keep children inside.

### Measured values for Canvas

{% include tables/wpf-standard-control-demo/verification/canvas/canvas-behavior.en.md %}

Sizes, positions, clipping, background, and <code>ZIndex</code>. Measured on .NET 10 / Windows 11.
{: .table-caption}

### The Canvas page of the demo app

![The Canvas page of the demo app, with the control list on the left and the first section, Top / Left / Right / Bottom / ZIndex(Panel)](/images/wpf-standard-control-demo/canvas.png){: .screenshot-img}

The Canvas page of the demo app has one section with two rectangles 100 × 100: rectangle A, whose `Top`, `Left`, `Right`, `Bottom`, and `ZIndex` are bound to text boxes, and rectangle B at (50, 50) with its own `ZIndex`. The "Show Code" link under the section displays its XAML. The following XAML is the result area (`CanvasUsageControl.xaml`), with the text boxes the rectangles are bound to, and the namespace declarations added. The `TargetNullValue` and `FallbackValue` of the bindings, the styles, the input behavior of the text boxes, and the GroupBoxes are left out, and the surrounding layout is replaced by a `DockPanel` 300 high:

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

## Related controls and articles

- [GridSplitter](/apps/wpf-standard-control-demo/gridsplitter.html) — lets the user resize Grid rows or columns by dragging.
- [ScrollViewer](/apps/wpf-standard-control-demo/scrollviewer.html) — decides whether the panel inside it gets a limited width and height.
- [Viewbox](/apps/wpf-standard-control-demo/viewbox.html) — scales content of a fixed size, such as a Canvas, to fit.
- [InkCanvas](/apps/wpf-standard-control-demo/inkcanvas.html) — a surface for drawing with the mouse or a pen.
- [Menu](/apps/wpf-standard-control-demo/menu.html) — often docked at the top of a window with a DockPanel.
- [WPF Grid, StackPanel, and DockPanel: Finding Why an Element Does Not Stretch with LayoutSlot](/articles/wpf-panel-layout-size-not-stretching/) — how to tell whether the element's own settings or its parent panel are the cause.
- [Why a WPF ScrollViewer Does Not Scroll and How to Fix It](/articles/wpf-scrollviewer-not-scrolling/) — a ScrollViewer inside a vertical StackPanel never gets a finite height, so it cannot scroll; replacing the StackPanel with a Grid fixes it.

## Source code and how it was measured

Except where stated as not measured, every behavior on this page was measured by running it on .NET 10 / Windows 11, with one scene per panel in this site's screenshot tool. The scenes use labels and rectangles like the demo app's; the panels were laid out with `Measure` and `Arrange`, and the element on top was found by a hit test at the given point. Sizes are the values on the measuring machine.

| Panel | Measuring scene | Demo app source code |
|---|---|---|
| Grid | [`GridDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/GridDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [GridUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/GridUsage){: target="_blank" rel="noopener noreferrer"} |
| StackPanel | [`StackPanelDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/StackPanelDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [StackPanelUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/StackPanelUsage){: target="_blank" rel="noopener noreferrer"} |
| DockPanel | [`DockPanelDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/DockPanelDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [DockPanelUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/DockPanelUsage){: target="_blank" rel="noopener noreferrer"} |
| WrapPanel | [`WrapPanelDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/WrapPanelDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [WrapPanelUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/WrapPanelUsage){: target="_blank" rel="noopener noreferrer"} |
| UniformGrid | [`UniformGridDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/UniformGridDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [UniformGridUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/UniformGridUsage){: target="_blank" rel="noopener noreferrer"} |
| Canvas | [`CanvasDemoScene`](https://github.com/s-iguchi09/s-iguchi09.github.io/blob/main/tools/screenshot-capture/Scenes/CanvasDemoScene.cs){: target="_blank" rel="noopener noreferrer"} | [CanvasUsage](https://github.com/s-iguchi09/WPFStandardControlDemoApp/tree/main/src/WPFStandardControlDemoApp/Features/CanvasUsage){: target="_blank" rel="noopener noreferrer"} |
