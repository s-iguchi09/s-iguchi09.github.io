---
layout: article-en
title: "WPF Grid, StackPanel, and DockPanel: Finding Why an Element Does Not Stretch with LayoutSlot"
seo_title: "WPF Grid, StackPanel, DockPanel: Element Not Stretching"
date: 2026-12-04
category: WPF
image: /images/articles/wpf-panel-layout-size-not-stretching/symptoms.png
excerpt: "A TextBox that will not stretch or text that will not wrap stems from the element or its parent. ActualWidth vs. LayoutSlot shows which; fixes are measured."
---

When building an input form in WPF, a `TextBox` may not fill the row, a `TextBlock` with `TextWrapping="Wrap"` may run past the edge instead of wrapping, or a `TextBox` in a `*` column may disappear.
As long as the area the parent assigns stays narrow, adding `HorizontalAlignment="Stretch"` changes nothing.
`Stretch` only fills the area the parent assigned; it does not make that area any larger.

This article measures the configurations that produce these symptoms in a region 320 wide, shows how the element's `ActualWidth` and the area its parent assigns identify the side that causes the problem, and gives the fix for each cause.
It targets WPF on .NET 10; .NET Framework 4.8 was not measured.

---

## Problem

The four configurations below are each meant for a separate frame, and none of them contains XAML errors.

```xml
<!-- 1. A horizontal StackPanel -->
<StackPanel Orientation="Horizontal">
  <TextBlock Text="Name:" Margin="0,0,8,0" />
  <TextBox x:Name="Target" Text="Name" />
</StackPanel>

<!-- 2. A DockPanel with the TextBox written first -->
<DockPanel>
  <TextBox x:Name="Target" Text="Name" />
  <Button x:Name="BrowseButton" Content="Browse..." DockPanel.Dock="Right" />
</DockPanel>

<!-- 3. A Grid with long text in the Auto column -->
<Grid>
  <Grid.ColumnDefinitions>
    <ColumnDefinition Width="Auto" />
    <ColumnDefinition Width="*" />
  </Grid.ColumnDefinitions>
  <TextBlock x:Name="Label" Text="Enter the customer name exactly as it is written on the contract." />
  <TextBox x:Name="Target" Grid.Column="1" Text="Name" />
</Grid>

<!-- 4. A TextBlock with TextWrapping="Wrap" in a horizontal StackPanel -->
<StackPanel Orientation="Horizontal">
  <TextBlock x:Name="Target" TextWrapping="Wrap"
             Text="Enter the customer name exactly as it is written on the contract." />
</StackPanel>
```

The `x:Name` attributes exist only so that the measurement can find the elements; they do not affect the display.
With each placed in its own frame whose inner width is 320, they look like this at run time.

<figure class="article-figure">
  <img src="/images/articles/wpf-panel-layout-size-not-stretching/symptoms.png" alt="Four frames with an inner width of 320. The TextBox in a horizontal StackPanel is only as wide as its text; in the DockPanel the TextBox is narrow and the Button fills the rest; in the Grid with long text in the Auto column the TextBox on the right is not visible; the TextBlock in a horizontal StackPanel does not wrap and is cut off at the right edge" width="461" height="283" loading="lazy">
  <figcaption>The four configurations from the XAML above, from top to bottom, each in a frame whose inner width is 320 (.NET 10 / Windows 11, default theme, 100% display scaling).</figcaption>
</figure>

- A `TextBox` in a horizontal `StackPanel` is only as wide as its text.
- In a `DockPanel`, when a `Button` (`DockPanel.Dock="Right"`) is written after the `TextBox`, the `TextBox` is narrow and the `Button` fills all the remaining width.
- When long text is placed in a `Grid` column sized `Auto`, the `TextBox` in the neighboring `*` column disappears.
- A `TextBlock` with `TextWrapping="Wrap"` in a horizontal `StackPanel` does not wrap and is cut off at the right edge of the frame.

None of these configurations sets `HorizontalAlignment` on the element.
The elements keep the default `Stretch` and still do not stretch horizontally.

---

## What the Symptoms Narrow Down

An element's size is decided in two steps: by the element's own settings (`HorizontalAlignment`, `Width`, and so on) and by the area its parent panel assigns.
Which step makes it narrow can be decided by comparing the element's `ActualWidth` with the area the parent assigned, the layout slot returned by `LayoutInformation.GetLayoutSlot`.

WPF layout runs in two passes.
The parent first measures each child (Measure) and receives the size the child wants (`DesiredSize`).
The parent then assigns an area to each child (Arrange), and the child decides its own size and position within that area according to its `HorizontalAlignment` and `Margin`.
The area the parent assigns in the second pass is the layout slot, which `LayoutInformation.GetLayoutSlot` returns ([Layout](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/layout)).

How much area a parent assigns depends on the kind of panel and the direction.
[How to: Choose between StackPanel and DockPanel](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/how-to-choose-between-stackpanel-and-dockpanel) states that `StackPanel` measures in the direction of stacking at infinity (`Double.PositiveInfinity`).
The remarks of the [Grid class](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.grid) state that a child placed in a column whose `Width` is `Auto` is measured without restrictions.

In the measurements, symptoms and candidate causes lined up as follows.

| Symptom | Candidate causes |
|---|---|
| Does not stretch horizontally | The element's `HorizontalAlignment`, `Width`, or `MaxWidth` (`HorizontalAlignment` behaves the same when set by an implicit style), an `Auto` column, a horizontal `StackPanel`, a child of a `DockPanel` that is not the last child, a parent `Grid` that is not stretched itself |
| Does not stretch vertically | A vertical `StackPanel` (the default orientation) |
| An element in a `*` column has a width of 0 | An `Auto` column in the same `Grid` uses up all the width |
| Does not wrap even with `TextWrapping="Wrap"` | A horizontal `StackPanel`, a `ScrollViewer` with `HorizontalScrollBarVisibility="Auto"`, an `Auto` column |

The wrapping symptom shows that the `TextBlock` was measured with a width larger than the visible width.
A `TextBlock` wraps where the text exceeds the width it was measured with, so when that width is larger than the visible width, the text does not wrap at the visible width.

---

## Diagnosis Steps

### Comparing ActualWidth with LayoutSlot

Each configuration was placed in a region 320 wide and 160 high, and the values of the named elements were read.
`DesiredSize` is the size the child wanted in Measure, and `LayoutSlot` is the area the parent assigned in Arrange.

{% include tables/articles/wpf-panel-layout-size-not-stretching/size-by-layout.en.md %}

Values read with each configuration inside a `Border` 320 wide and 160 high (.NET 10 / Windows 11, default theme, 100% display scaling, Release build). The `TextBox` texts are `Name` and `Address line`, and the `TextBlock` text is a 65-character English sentence.
{: .table-caption}

At each level, the width can shrink in two places.

- **From the parent's `ActualWidth` to the child's `LayoutSlot`.**
  This is the width the parent assigns, decided by the kind of panel and the placement.
  The `Auto` column, the horizontal `StackPanel`, and a child of a `DockPanel` that is not the last child shrank to the content width here (`LayoutSlot` is also 37.7).
- **From the child's `LayoutSlot` to the child's `ActualWidth`.**
  This is the width the child gives up by itself, decided by its own `HorizontalAlignment`, `Width`, `MaxWidth`, and `Margin`.
  In the rows with `HorizontalAlignment=Left` (set directly, and set by an implicit style), `Width=100`, and `MaxWidth=100`, `LayoutSlot` stayed at 320 and only `ActualWidth` became narrower.

When these two places are checked at every level from the element up to the window, the fix belongs at **the first unintended place where the width shrinks, seen from the ancestor side**.
Intended reductions, such as the window frame, the proportional split among `*` columns, and `Margin`, are excluded.
In this article's examples, the shrinking below that first place was a consequence of it.
In the row "`StackPanel Horizontal > Grid * | *`", for example, the `LayoutSlot` of the `Grid` shrinks to 108.4, and the two `TextBox` elements in its `*` columns became 37.7 and 70.7.
The `*` columns are narrow because the `Grid` is narrow, so the place to fix is the `StackPanel` that assigns only 108.4 to the `Grid`.
In the row with `HorizontalAlignment="Left"` on the same `Grid`, the `LayoutSlot` of the `Grid` stays at 320 while its `ActualWidth` is 108.4, so the place to fix is the `Grid`'s own setting.
A `*` column that shrinks because an `Auto` column used up the width is not a proportional split, so it is not excluded; it is treated as a cause.

A row whose `ActualWidth` is larger than its `LayoutSlot` (the `TextBlock` in the row "same, Auto column MaxWidth=120") is not a place where the width shrinks, so it plays no part in this decision.

`DesiredSize` plays no part in this decision.
The `TextBox` placed in a `Grid` kept a `DesiredSize` of 37.7 x 18 while its `ActualWidth` became 320.
`DesiredSize` is the size the child asked for, not the size after the area is assigned.

### LayoutTrace: Walking Up the Ancestors

Checking the values one level at a time from the element up to the window takes effort.
The following attached property walks from the element up to the window and writes one line per ancestor with its `ActualWidth`, `LayoutSlot`, `HorizontalAlignment`, and `Width`.
It requires no view code-behind; additions to the XAML are enough.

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

    // Writes one line for each ancestor from the element up to the window.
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

Setting `IsEnabled` back to `False` removes the `Loaded` handler.
The helper uses `Trace.WriteLine` rather than `Debug.WriteLine` so that the output survives in Release builds.
`Debug.WriteLine` carries `[Conditional("DEBUG")]`, so the call itself is removed from builds that do not define the `DEBUG` symbol ([Debug.WriteLine](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.debug.writeline)).
By default, `Trace` output goes to `DefaultTraceListener` ([Trace class](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.trace)).
For the measurements in this article, a listener was added to `Trace.Listeners` to read the lines written by a Release build.

Add `xmlns:diag="clr-namespace:MyApp.Diagnostics"` to the `Window` start tag, and put the attribute `diag:LayoutTrace.IsEnabled="True"` on the element under investigation.
The following XAML is the content of the `Window` and is the same configuration as the table row "`StackPanel Horizontal > Grid * | *`".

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

When `Loaded` is raised, every element from `NameBox` up to `Window` is written out.
In the measurement, the values at that point matched the values read again after layout had settled.

{% include tables/articles/wpf-panel-layout-size-not-stretching/layout-trace-star-in-stackpanel.en.md %}

The lines written to `Trace` in `Loaded`, split into columns, with the XAML above placed in a `Border` 320 wide and 160 high (.NET 10 / Windows 11, default theme, 100% display scaling, Release build). The first row is `NameBox`, and each row below it is an ancestor of the row above. The `Border` whose `Width` is 320 is the measurement region; the rows below it belong to the measurement window.
{: .table-caption}

Reading from the ancestor side (the bottom of the table), the difference from 336 for `Window` to 320 for the `Border` is the window frame and is not a cause.
The width is 320 from the measurement region's `Border` up to the `StackPanel`, and the `Slot` of the next element, the `Grid`, shrinks to 108.4.
That is the first unintended place where the width shrinks: the parent `StackPanel` assigns only 108.4 to the `Grid`.
`NameBox` is 37.7 as a consequence, so the place to fix is neither `NameBox` nor the `Grid`, but the horizontal `StackPanel` around the `Grid`.

---

## Fixes by Cause

### The Element's Own HorizontalAlignment, Width, or MaxWidth

When `ActualWidth` is narrower than `LayoutSlot`, the element's `HorizontalAlignment`, `Width`, and `MaxWidth` are the place to look.
Even if the XAML does not set `HorizontalAlignment`, an implicit style (a `Style` with only `TargetType`) may.
In the row "implicit Style sets `HorizontalAlignment=Left`", nothing was written on the element, and it became 37.7, the same as the row that sets the value directly.
The `HorizontalAlignment` that `LayoutTrace` writes is the actual value, so running it on this configuration printed `Left`.
Whether the value came from a style or was set on the element cannot be told from the `LayoutTrace` output.

### An Auto Column in a Grid

An `Auto` column assigns only the width the elements in it ask for.
Elements that should stretch belong in a `*` column, and the `Auto` column is for elements whose width is decided by their content, such as labels.
In the row "`Grid Auto | *` (label `Name:` in the Auto column), `TextBox` in the `*` column", the remaining 277.7 after the label was assigned to the `TextBox`.

### A Horizontal StackPanel

A horizontal `StackPanel` assigns each child only the width of its content.
To place a label and an input box side by side with the input box stretched, a `Grid` with `Auto` and `*` columns is the right container rather than a `StackPanel`.
In a vertical `StackPanel` (the default), the reverse happens: the width stretched to 320, and the height became the content height of 18.
A `ScrollViewer` that does not scroll inside a vertical `StackPanel` comes from the same mechanism ([Why a WPF ScrollViewer Does Not Scroll and How to Fix It](/articles/wpf-scrollviewer-not-scrolling/)).

### The Order of Children in a DockPanel

When `LastChildFill` is `True` (the default), a `DockPanel` assigns the remaining area to its last child ([DockPanel.LastChildFill](https://learn.microsoft.com/en-us/dotnet/api/system.windows.controls.dockpanel.lastchildfill)).
With a `Button` (`Dock="Right"`) written after the `TextBox`, the `TextBox` took its content width (37.7), and the last child, the `Button`, filled the remaining 282.3.
The element that should fill the remaining space has to be written last.
With the `Button` written first, the `TextBox` stretched to 270.1.

### The Parent Grid Is Not Stretched

When the `Grid` is inside a horizontal `StackPanel`, or the `Grid` has `HorizontalAlignment="Left"`, the `ActualWidth` of the `Grid` was 108.4, and the `TextBox` elements in its two `*` columns became 37.7 and 70.7.
The `*` columns did not share the width equally; each took its content width.
In the row with the same `Grid` placed directly, the `Grid` became 320 and the two `TextBox` elements became 160 each.
The fix is to remove the `StackPanel` around the `Grid`, or to set the `Grid`'s `HorizontalAlignment` back to the default `Stretch`.

### An Auto Column Crushing a `*` Column

An `Auto` column assigns the width its element asks for, even beyond the width of the `Grid`.
With long text, the `LayoutSlot` of the `TextBlock` in the `Auto` column became 335.7, wider than the `Grid`'s 320, and the `ActualWidth` of the `TextBox` in the `*` column became 0.
For a column whose label length is not fixed, `MaxWidth` on the `ColumnDefinition` caps it.
With `MaxWidth="120"`, the `LayoutSlot` of the `TextBlock` became 120, and the remaining 200 went to the `*` column.
The `ActualWidth` of the `TextBlock` (whose `TextWrapping` is the default `NoWrap`) stayed at 335.7, wider than its `LayoutSlot` of 120.

### TextWrapping Has No Effect

In a horizontal `StackPanel`, a `ScrollViewer` with `HorizontalScrollBarVisibility="Auto"`, and an `Auto` column of a `Grid`, the `TextBlock` grew past 320 to 335.7, and the height of its `DesiredSize` was 16, one line.
Placed directly in a `Grid`, it wrapped at a width of 320, and the height of its `DesiredSize` became 31.9, two lines.
A `TextBlock` that should wrap belongs where its width is fixed: directly in a `Grid`, or spanning the columns as in the implementation example.

---

## Implementation Example

The following form row combines the fixes above: a label, an input box, a browse button, and a description.
The view model is assumed to expose the strings `Name`, `ContractFile`, and `Note` and a `BrowseCommand`, and the view works through XAML bindings only.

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

The labels sit in the `Auto` column, capped by `MaxWidth`.
The input boxes sit in the `*` column, and in the row with the browse button, the `DockPanel` lists the `Button` first.
The description spans both columns so that it wraps at the width of the `Grid`.
The `x:Name` attributes exist only so that the measurement can find the elements; the layout does not need them.

{% include tables/articles/wpf-panel-layout-size-not-stretching/example-form.en.md %}

Values read with the XAML above in a `Border` 320 wide and 160 high (.NET 10 / Windows 11, default theme, 100% display scaling, Release build). `Note` is a 65-character English sentence, `Name` is `Contoso Ltd.`, and `ContractFile` is `C:\contracts\contoso.pdf`. `DesiredSize` and `LayoutSlot` include `Margin`.
{: .table-caption}

`NameBox` stretched to 242.8, the width of 296 inside the `Margin` minus the label column.
`FileBox` became 188.9, that width minus the `Button` and its spacing.
`NoteText` wrapped onto two lines at a width of 296.

---

## Handling LayoutTrace, the gap from Margin, and panels not measured

- `LayoutTrace` is a diagnostic tool and belongs out of the XAML once the investigation is done. It writes only the values at `Loaded`, so values after the window is resized are not written. `Loaded` can be raised again, for example after a system theme change ([FrameworkElement.Loaded](https://learn.microsoft.com/en-us/dotnet/api/system.windows.frameworkelement.loaded)), and the same element's lines are written each time.
- `LayoutTrace` walks the visual tree, so elements not written in the XAML, such as the `Border` and `AdornerDecorator` from the default `Window` template, also appear in the output.
- `Margin` also takes width between `LayoutSlot` and `ActualWidth`. In the implementation example table, the `ActualWidth` of `BrowseButton` was narrower than its `LayoutSlot` width by its left `Margin` of 4, and the `ActualHeight` of `NameBox` was lower than its `LayoutSlot` height by its bottom `Margin` of 6. That difference is not a cause.
- This article measured only `Grid`, `StackPanel`, `DockPanel`, and `ScrollViewer`. `Canvas`, `WrapPanel`, and `UniformGrid` were not measured.

---

## Compare ActualWidth with LayoutSlot to decide which side to fix

When an element does not stretch, the first step, before adding `HorizontalAlignment="Stretch"`, is to compare `ActualWidth` and `LayoutSlot` from the element up to the window and find the first place where the width shrinks, seen from the ancestor side, excluding the window frame, the proportional split among `*` columns, and `Margin`.
A `*` column that shrinks because an `Auto` column used up the width counts as a cause.
If the width shrinks from the parent's `ActualWidth` to the child's `LayoutSlot`, the parent panel is the place to fix; if it shrinks from the child's `LayoutSlot` to its `ActualWidth`, the child's own `HorizontalAlignment`, `Width`, or `MaxWidth` is.
Form rows work best as a `Grid` with `Auto` and `*` columns rather than a horizontal `StackPanel`, with `MaxWidth` on an `Auto` column whose content length is not fixed.
In a `DockPanel`, the element that should fill the rest goes last, and a `TextBlock` that should wrap belongs where its width is fixed.

---

## Environment tested

- Tested on: .NET 10 / Windows 11
- Target control / feature: `Grid`, `StackPanel`, `DockPanel`, and `ScrollViewer`, with `TextBox`, `TextBlock`, and `Button` placed inside them.
- Architecture: the views are XAML only.
  The `LayoutTrace` helper used for diagnosis is an attached property, and the view's code-behind contains nothing but `InitializeComponent`.
- How it was measured: the measurements were taken by the `PanelLayoutSizeScene` scene in `tools/screenshot-capture` that displays the same XAML as this article and reads the values.
  For configurations whose XAML is not printed in the article, the "layout" column of the table describes the configuration; the XAML is in the scene (`tools/screenshot-capture/Scenes/PanelLayoutSizeScene.cs`).
  Each configuration is placed in a `Border` 320 wide and 160 high, with the default theme (no Fluent theme) and 100% display scaling.
  The measurements were taken from a Release build.
  Only the environment above was measured; .NET Framework 4.8 was not.

---

## Related Articles

- [Why a WPF ScrollViewer Does Not Scroll and How to Fix It](/articles/wpf-scrollviewer-not-scrolling/)
- [Grid (WPF Standard Control Demo App)](/apps/wpf-standard-control-demo/panels.html#grid)
- [StackPanel (WPF Standard Control Demo App)](/apps/wpf-standard-control-demo/panels.html#stackpanel)
- [DockPanel (WPF Standard Control Demo App)](/apps/wpf-standard-control-demo/panels.html#dockpanel)
