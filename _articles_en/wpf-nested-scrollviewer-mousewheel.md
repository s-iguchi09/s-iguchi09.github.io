---
layout: article-en
title: "WPF ScrollViewer: Mouse Wheel Not Working over a ListBox"
date: 2026-12-19
category: WPF
excerpt: "The inner ScrollViewer of a ListBox or DataGrid marks MouseWheel as handled even when it cannot move. An attached property forwards the wheel only at the edge."
image: /images/articles/wpf-nested-scrollviewer-mousewheel/nested-wheel.png
---

When a whole page such as a settings screen is wrapped in a `ScrollViewer` and contains a `ListBox` or a `DataGrid`, the mouse wheel stops working while the cursor is over the list.
This happens even when every item is visible and the list itself has nothing to scroll.
The cause is that the `ScrollViewer` in the list's template marks `MouseWheel` as handled whether or not it moved.
Forwarding `PreviewMouseWheel` to the outside only when the inner one cannot move any further in that direction fixes this while keeping the inner scrolling.
The target is WPF on .NET, measured on .NET 10 (not measured on .NET Framework 4.8).

---

## Problem: the page does not scroll while the cursor is over the list

> **Author's note:**
> TreePaste, the author's own app, handles `PreviewMouseWheel` on a `TreeView` and raises `MouseWheel` again on the outer `ScrollViewer` (the "always forward" form described later).

The example is a tall settings page with options below a list of folders.

```xml
<ScrollViewer VerticalScrollBarVisibility="Auto">
    <StackPanel Margin="8">
        <TextBlock Text="Folders" FontWeight="Bold" />
        <ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name" />
        <TextBlock Text="Options" FontWeight="Bold" />
        <CheckBox Content="Option 1" />
        <!-- more options follow -->
    </StackPanel>
</ScrollViewer>
```

The `ListBox` has no height, so all items are shown and no scroll bar appears inside the list.
Turning the wheel over the list still does not move the page.
The left side of the figure below is this state, and the right side has the attached property described later on its `ListBox`.

<figure class="article-figure">
  <img src="/images/articles/wpf-nested-scrollviewer-mousewheel/nested-wheel.png" alt="A window with the same settings page on the left and right. After turning the wheel over the ListBox, the left page still shows the Folders heading at the top, while the right page has scrolled down and shows Option 1 to Option 3." width="546" height="269" loading="lazy">
  <figcaption>The pages after placing the cursor on Item 3 of each ListBox and turning a real mouse wheel down by one notch. Left: a plain ListBox. Right: a ListBox with NestedWheel.ForwardAtEdge. For readability, the outer ScrollViewer was given a height, and margins and a border were added. Captured on .NET 10 / Windows 11.</figcaption>
</figure>

---

## Cause: the inner ScrollViewer marks MouseWheel as handled even when it cannot move

`ListBox`, `ListView`, `DataGrid`, and `TreeView` have a `ScrollViewer` of their own in the default template.
`MouseWheel` is a bubbling event that travels from the element under the cursor toward its parents, so it reaches this inner `ScrollViewer` before the outer one.

In the WPF source, `ScrollViewer.OnMouseWheel` works in the following order (the relevant parts of [ScrollViewer.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ScrollViewer.cs)).

```csharp
protected override void OnMouseWheel(MouseWheelEventArgs e)
{
    if (e.Handled) { return; }
    // (omitted: the ScrollViewer inside a TextBox returns here without processing the wheel)
    if (ScrollInfo != null)
    {
        if (e.Delta < 0) { ScrollInfo.MouseWheelDown(); }
        else { ScrollInfo.MouseWheelUp(); }
    }

    e.Handled = true;
}
```

Nothing before `e.Handled = true` checks whether the scroll actually happened.
For an event that is already handled, `OnMouseWheel` of the outer `ScrollViewer` is not called, so the outer one does not move ([UIElement.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Generated/UIElement.cs) registers the handler so that it does not receive handled events).

The table records the result of turning the wheel down by one notch over different controls.

{% include tables/articles/wpf-nested-scrollviewer-mousewheel/wheel-without-forwarding.en.md %}

Result of placing the cursor over each control inside an outer ScrollViewer with Height=180 and turning a real mouse wheel by one notch.
The outer change is in pixels.
The inner change and ScrollableHeight are in items for ListBox, ListView, and DataGrid, and in pixels for TreeView, TextBox, and ScrollViewer.
Controls without Height in their label were given no height.
The templates are the defaults, and the Windows setting for lines per notch is 3.
.NET 10 / Windows 11.
{: .table-caption}

For the four list controls, `Handled` becomes `True` and the outer one stays still even when `ScrollableHeight` is 0, that is, when there is no room to move.
The `ListBox` with `Height=90` does not pass the wheel on after reaching the bottom either.
Over an `ItemsControl`, whose template has no `ScrollViewer`, the outer one moves.

A multi-line `TextBox` has an inner `ScrollViewer`, yet the outer one moves when the text cannot scroll.
`TextBox` does not let its inner `ScrollViewer` process the wheel, and its own `OnMouseWheel` checks whether it can move and marks the event as handled only then ([TextBoxBase.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TextBoxBase.cs)).

---

## Solution: pass the wheel on only when the inner one cannot move

The list controls are given the same behavior as `TextBox`: process the wheel only when they can move.
The inner `ScrollViewer` processes `MouseWheel` first, so the list control handles `PreviewMouseWheel`, the tunneling event raised before it.
If any `ScrollViewer` between the element under the cursor and the list control can still move in that direction, nothing is done.
Otherwise `PreviewMouseWheel` is marked as handled, and a `MouseWheel` with the same `Delta` is raised from the parent of the list control.
An event raised from the parent reaches the outer `ScrollViewer` without passing through the inner one.
When the wheel is forwarded, the elements inside the list items do not receive `MouseWheel`.

---

## Implementation: an attached property that forwards only at the edge

An attached property lets any list use this from XAML alone.
Forwarding the wheel concerns only the view, so nothing is added to the view model.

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

    // True when no ScrollViewer between the element under the cursor and "element" can still move that way.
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

        // "element" is not reached from inside a popup such as a ComboBox drop-down. Leave it to the popup.
        return false;
    }

    private static bool CanScroll(ScrollViewer viewer, int delta) =>
        delta < 0
            ? viewer.VerticalOffset < viewer.ScrollableHeight
            : viewer.VerticalOffset > 0;

    // Text elements such as Run are not Visuals, so their parent comes from the logical tree.
    private static DependencyObject? GetParent(DependencyObject node) =>
        node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
}
```

`Delta` is negative when the wheel turns down and positive when it turns up.
`CanScroll` checks that the bottom has not been reached for the downward direction, and that the top has not been reached for the upward direction.

On the using side, the property is set on the list control placed inside the `ScrollViewer`.
`local` is the `xmlns:local` prefix for the namespace that contains `NestedWheel`.

```xml
<ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name"
         local:NestedWheel.ForwardAtEdge="True" />
```

With a list whose items are all visible, the outer one moves; with a list whose items do not fit, the inner one moves first, and the outer one moves from the next notch after the edge is reached.
The property goes on the list control, not on the outer `ScrollViewer`.

---

## Always forwarding stops the inner control from scrolling with the wheel

Another approach handles `PreviewMouseWheel` and passes it to the outside unconditionally.
It corresponds to removing the `IsAtEdge` condition from `OnPreviewMouseWheel` above.
The table compares no forwarding, always forwarding, and forwarding only at the edge under the same conditions.

{% include tables/articles/wpf-nested-scrollviewer-mousewheel/wheel-forwarding-comparison.en.md %}

Change in VerticalOffset of the inner and outer ScrollViewer for one wheel notch.
The inner value was read from the control itself in the TextBox and RichTextBox rows, and from the ScrollViewer of the drop-down in the ComboBox rows.
The inner change is in pixels in the TreeView, TextBox, and RichTextBox rows and in items in the other rows.
For the upward rows, the outer one was first scrolled down by 20 pixels, so it moves only the 20 pixels back to the top.
The method and environment are the same as for the previous table.
{: .table-caption}

When the wheel is always forwarded, a `ListBox` or `DataGrid` with `Height=90` does not move with the wheel even where it could scroll.
A multi-line `TextBox` inside an item and the open drop-down of a `ComboBox` stop moving as well.
The drop-down is shown in a separate window, but its `PreviewMouseWheel` also reaches the list control.

With `ForwardAtEdge`, these move on the inside just as they do without forwarding.
The outer one stays still even after the drop-down has reached its bottom.

However, as the table shows, a `RichTextBox` inside an item does not move even where it could scroll, and the outer one moves instead.
The event originates from a `Run` or the `FlowDocument`, and following its parents in the logical tree does not pass through the `ScrollViewer` in the template.
This attached property should not be set on a list whose items contain a `RichTextBox`.

---

## Setting VerticalScrollBarVisibility to Disabled does not pass the wheel on

Disabling scrolling on the list might be expected to let the outer one move.

```xml
<ListBox ItemsSource="{Binding Entries}" DisplayMemberPath="Name"
         ScrollViewer.VerticalScrollBarVisibility="Disabled" />
```

As the first table shows, however, `Handled` is still `True` over this `ListBox`, and the outer one does not move.
The `ScrollViewer` in the template remains even with `Disabled`.
Combined with `Height=90`, the inner one moved with the wheel while showing no scroll bar (the `VerticalScrollBarVisibility=Disabled` row of the comparison table).
A `ScrollViewer` that contains only a `Border` does not move with the wheel when set to `Disabled`, but `Handled` is `True` and the outer one does not move either (the first table).

---

## Alternatives: switching to ItemsControl and always forwarding

| Approach | Wheel inside the list | Extra code | Suitable when |
|---|---|---|---|
| `NestedWheel.ForwardAtEdge` | Scrolls; the outer one moves at the edge | Attached property | The list has a height limit, or its items contain a `TextBox` or a `ComboBox` (but not a `RichTextBox`) |
| Always forward | Does not scroll | `PreviewMouseWheel` handler | The list shows all of its items, and no item contains a part that scrolls |
| Switch to `ItemsControl` | Not applicable (no `ScrollViewer`) | None | A `ListBox` only displays items, and they do not need to be selected |

If the whole page does not need to be wrapped in a `ScrollViewer`, placing the list in a `*` row of a `Grid` and scrolling only the list is the better layout.
Putting a `ListBox` without a height inside an outer `ScrollViewer` also turns off item virtualization.
Both points are covered in [Why a WPF ScrollViewer Does Not Scroll and How to Fix It](/articles/wpf-scrollviewer-not-scrolling/).

---

## ForwardAtEdge is the first choice for nested scrolling

A `ListBox` that only displays items and needs no selection is switched to `ItemsControl`, and any other list gets `NestedWheel.ForwardAtEdge`, unless its items contain a `RichTextBox`.
With the always-forward approach, adding a height limit to the list or a `ComboBox` to its items later stops that part from scrolling with the wheel.
`ForwardAtEdge` is written the same way whether or not the list has a height limit.

This article covers vertical wheel input over standard controls with their default templates.
It does not cover another list or `ScrollViewer` placed inside an item, or changing the selection of a closed `ComboBox` with the wheel.
Horizontal scrolling, touchpad input, and touch input were not measured.

---

## Environment tested

- Tested on: .NET 10 / Windows 11
- Target control / feature: `ItemsControl`, `ListBox`, `ListView`, `DataGrid`, `TreeView`, multi-line `TextBox`, and `ScrollViewer` placed inside a `ScrollViewer`, plus `TextBox`, `RichTextBox`, and `ComboBox` inside `ListBox` items
- Architecture: MVVM, with the wheel forwarding in an attached property and a view model that only supplies the items
- How it was measured: the `NestedScrollViewerWheelScene` scene in `tools/screenshot-capture` showed a window for each condition, moved the cursor, and turned the wheel by one notch with `SendInput`.
  It recorded the inner and outer `VerticalOffset` before and after, and the `Handled` of the `MouseWheel` that reached the `StackPanel` directly inside the outer `ScrollViewer`.

---

<!-- Related articles -->
- [Why a WPF ScrollViewer Does Not Scroll and How to Fix It](/articles/wpf-scrollviewer-not-scrolling/): why no scroll bar appears at all, and the layout with a `*` row of a `Grid`
- [Finding What Turns Off UI Virtualization in WPF](/articles/wpf-ui-virtualization-lost-conditions/): the conditions under which a list inside a `ScrollViewer` creates every item
