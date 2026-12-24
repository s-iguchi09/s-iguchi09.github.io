---
layout: article-en
title: "WPF TextBox Placeholder: Three Ways and Their Pitfalls"
date: 2026-12-24
category: WPF
excerpt: "Three ways to show a placeholder in an empty WPF TextBox, measured: text overlap during IME input, Fluent theme alignment, overlaid panels, and tabs."
image: /images/articles/wpf-textbox-placeholder-attached-property/placeholder-ime-overlap.png
---

The WPF `TextBox` has no property that shows a hint while it is empty, so a placeholder has to be drawn on top of it.
Whichever way is used, the condition for showing it should be `TextBox.Text`, not the value in the view model.
With the view model value, the placeholder stays visible while a Japanese IME is composing and overlaps the text being entered.
For one or two input fields that keep the default theme, overlaying a `TextBlock` is suitable; for many fields, an attached property that uses an `Adorner` is suitable.
The target is a single-line `TextBox` in WPF on .NET 8 or later (.NET 9 or later for the Fluent theme), measured on .NET 10.

---

## What to choose: where the hint is drawn over an empty TextBox

> **Author's note:**
> FlatFileList, the author's own app, shows the expected input format as a placeholder in its date-time filter fields, using an attached property with an `Adorner`.

The example is a search field for a customer name.
`Keyword` is a string property of a view model that raises change notifications.

```xml
<TextBox Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
```

"Customer name" is shown only while this `TextBox` is empty.
The ways differ in where the hint is placed.
The three places compared are the same `Grid` cell as the `TextBox`, inside its template, and in the `AdornerLayer`.

---

## Three ways to show a placeholder

### Overlay a TextBlock

A `TextBlock` is placed in the same `Grid` cell and shown only while the `TextBox` is empty.
This needs only XAML and does not touch the template of the `TextBox`.

```xml
<Grid>
    <TextBox x:Name="KeywordBox" Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
    <TextBlock Text="Customer name" Margin="3,1,0,0" Opacity="0.6" IsHitTestVisible="False">
        <TextBlock.Style>
            <Style TargetType="TextBlock">
                <Setter Property="Visibility" Value="Collapsed" />
                <Style.Triggers>
                    <DataTrigger Binding="{Binding Text, ElementName=KeywordBox}" Value="">
                        <Setter Property="Visibility" Value="Visible" />
                    </DataTrigger>
                </Style.Triggers>
            </Style>
        </TextBlock.Style>
    </TextBlock>
</Grid>
```

`IsHitTestVisible="False"` is required so that a click on the hint reaches the `TextBox`.
The `Margin` matches the position where text starts in a `TextBox` with the default theme.

### Build it into the ControlTemplate

The template of the `TextBox` is replaced, and a `TextBlock` is laid over `PART_ContentHost`, the area that displays the text.
The hint is passed through `Tag`.

```xml
<Style x:Key="PlaceholderTextBox" TargetType="TextBox">
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="TextBox">
                <Border Background="{TemplateBinding Background}"
                        BorderBrush="{TemplateBinding BorderBrush}"
                        BorderThickness="{TemplateBinding BorderThickness}">
                    <Grid>
                        <ScrollViewer x:Name="PART_ContentHost" />
                        <TextBlock x:Name="PlaceholderLabel" Text="{TemplateBinding Tag}"
                                   Margin="2,0,0,0" Opacity="0.6"
                                   IsHitTestVisible="False" Visibility="Collapsed" />
                    </Grid>
                </Border>
                <ControlTemplate.Triggers>
                    <Trigger Property="Text" Value="">
                        <Setter TargetName="PlaceholderLabel" Property="Visibility" Value="Visible" />
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

The using side specifies the style and the hint.

```xml
<TextBox Style="{StaticResource PlaceholderTextBox}" Tag="Customer name"
         Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
```

Because the whole template is replaced, behavior of the original template, such as the border color on focus, has to be written again.

### Attach an Adorner through an attached property

An `Adorner` is a decoration drawn in a layer (`AdornerLayer`) separate from the element it decorates.
The following attached property adds an `Adorner` only while the `TextBox` is empty and visible on the screen.

```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

public static class Placeholder
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.RegisterAttached("Text", typeof(string), typeof(Placeholder),
            new PropertyMetadata(null, OnTextPropertyChanged));

    public static string? GetText(DependencyObject d) => (string?)d.GetValue(TextProperty);

    public static void SetText(DependencyObject d, string? value) => d.SetValue(TextProperty, value);

    private static void OnTextPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox box)
        {
            return;
        }

        box.Loaded -= OnLoaded;
        box.TextChanged -= OnTextChanged;
        box.IsVisibleChanged -= OnIsVisibleChanged;
        if (!string.IsNullOrEmpty((string?)e.NewValue))
        {
            box.Loaded += OnLoaded;
            box.TextChanged += OnTextChanged;
            box.IsVisibleChanged += OnIsVisibleChanged;
        }

        Update(box);
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) => Update((TextBox)sender);

    private static void OnTextChanged(object sender, TextChangedEventArgs e) => Update((TextBox)sender);

    private static void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e) => Update((TextBox)sender);

    private static void Update(TextBox box)
    {
        if (AdornerLayer.GetAdornerLayer(box) is not { } layer)
        {
            return;
        }

        foreach (Adorner old in layer.GetAdorners(box) ?? [])
        {
            if (old is PlaceholderAdorner)
            {
                layer.Remove(old);
            }
        }

        string? text = GetText(box);
        if (!string.IsNullOrEmpty(text) && box.IsVisible && box.Text.Length == 0)
        {
            layer.Add(new PlaceholderAdorner(box, text));
        }
    }

    private sealed class PlaceholderAdorner : Adorner
    {
        private readonly TextBox _box;
        private readonly TextBlock _label;
        private Rect _area;

        public PlaceholderAdorner(TextBox box, string text) : base(box)
        {
            _box = box;
            IsHitTestVisible = false;
            _label = new TextBlock { Text = text, Opacity = 0.6, TextTrimming = TextTrimming.CharacterEllipsis };
            foreach (DependencyProperty property in new[]
            {
                TextBlock.ForegroundProperty, TextBlock.FontFamilyProperty, TextBlock.FontSizeProperty,
                TextBlock.FontStyleProperty, TextBlock.FontWeightProperty, TextBlock.FontStretchProperty,
            })
            {
                _label.SetBinding(property, new Binding(property.Name) { Source = box });
            }

            AddVisualChild(_label);

            // After the text is cleared or the font changes, the text position is decided later, so measure again when it changes.
            LayoutUpdated += (_, _) =>
            {
                if (LabelArea() != _area)
                {
                    InvalidateMeasure();
                }
            };
        }

        protected override int VisualChildrenCount => 1;

        protected override Visual GetVisualChild(int index) => _label;

        protected override Size MeasureOverride(Size constraint)
        {
            _area = LabelArea();
            _label.Measure(_area.Size);
            return _box.RenderSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _label.Arrange(new Rect(_area.X, _area.Y, _area.Width, _label.DesiredSize.Height));
            return finalSize;
        }

        private Rect LabelArea()
        {
            // Even for an empty TextBox, this returns the position of the first character (the caret rectangle).
            Rect caret = _box.GetRectFromCharacterIndex(0);
            Point start = caret.IsEmpty ? new Point() : caret.TopLeft;
            return new Rect(start, new Size(Math.Max(0, _box.RenderSize.Width - start.X), _box.RenderSize.Height));
        }
    }
}
```

`GetRectFromCharacterIndex(0)` returns the position of the first character even for an empty `TextBox`.
No margin value has to be written, and the hint lines up with the text in both the default theme and the Fluent theme.
`LayoutUpdated` is used to detect a change of the position, so the hint also follows a change of the font size, font weight, or `Padding` while it is shown.
A hint longer than the field ends with an ellipsis so that it fits within the right edge.
The `Loaded` subscription is kept and `IsVisibleChanged` is handled as well, so the adorner is attached again after a tab switch or a change of `Visibility`.

The using side adds one attribute.
`local` is the `xmlns:local` prefix for the namespace that contains `Placeholder`.

```xml
<TextBox local:Placeholder.Text="Customer name"
         Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
```

Microsoft Learn also has a [sample](https://learn.microsoft.com/dotnet/desktop/wpf/controls/how-to-add-a-watermark-to-a-textbox) of an attached property that uses an `Adorner`.
The tables below include that sample, measured under the same conditions.

---

## Criteria: IME composition, look and operation, and placement

Three points separate the ways.

- **Whether it disappears during IME composition:** decided by the value used for the condition
- **Whether the look and operation of the `TextBox` are kept:** text position, the border on focus, focusing by a click, and the clear button of the Fluent theme
- **Whether it is shown correctly where it is placed:** a `Popup`, a tab, a panel on top, a hidden `TextBox`, and a field that opens with text in it

---

## Results for each criterion

### IME composition: a condition on the view model value causes an overlap

With an overlaid `TextBlock`, the `DataTrigger` can also be bound to `{Binding Keyword}`.
Text being composed does not reach the view model, however, so the hint does not disappear.

<figure class="article-figure">
  <img src="/images/articles/wpf-textbox-placeholder-attached-property/placeholder-ime-overlap.png" alt="An input field for a customer name. The placeholder Customer name is drawn over the Japanese character being composed." width="270" height="98" loading="lazy">
  <figcaption>The field with its <code>DataTrigger</code> bound to <code>{Binding Keyword}</code>, after typing one Japanese character with the IME and before committing it. A width and a margin were added for readability. Default theme, captured on .NET 10 / Windows 11.</figcaption>
</figure>

{% include tables/articles/wpf-textbox-placeholder-attached-property/placeholder-ime.en.md %}

Whether the placeholder was visible while composing, after cancelling with `Esc`, and after committing with `Enter`, when one Japanese character was typed by real key input with the Japanese IME turned on.
The last column is the state after setting `Keyword` to `null`.
Default theme, .NET 10 / Windows 11.
{: .table-caption}

During composition, `TextBox.Text` already holds the character, but `Keyword` is still empty.
Even with `UpdateSourceTrigger=PropertyChanged`, a WPF binding defers the source update until the IME composition completes (`ProcessDirty` in [BindingExpressionBase.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpressionBase.cs)).
Every way that uses `TextBox.Text` hides the hint during composition.

The results also differ when `Keyword` is `null`.
A `DataTrigger` with `Value=""` does not match `null`, so the hint is not shown.
`TextBox.Text` is an empty string even when the source is `null`.

### Look and operation: replacing the template loses the original behavior

{% include tables/articles/wpf-textbox-placeholder-attached-property/placeholder-appearance.en.md %}

The offset is the top left of the placeholder minus the top left of the first character entered in the same `TextBox` (x, y, in WPF device-independent pixels).
The border color and the click were checked with the default theme, and the clear button by whether the template of the Fluent theme (`ThemeMode=Light`) contains `DeleteButton`.
The click is the result of pressing a real mouse button over the hint.
.NET 10 / Windows 11.
{: .table-caption}

The overlaid `TextBlock` has a `Margin` chosen for the default theme, so it shifts to the upper left with the Fluent theme.
An app that switches themes has to change the `Margin` for each theme as well.
The `ControlTemplate` lines up, but it loses the border color on focus and the clear button of the Fluent theme.
The attached property keeps both the position and the behavior of the original template.

Without `IsHitTestVisible="False"`, clicking the hint of the `TextBlock` does not focus the `TextBox`.
The Microsoft Learn sample gives the same result; it does not specify `IsHitTestVisible` on its `Adorner`.
The hint of the sample starts 2 device-independent pixels to the left of the entered text.

### Placement: an Adorner depends on where the AdornerLayer is

{% include tables/articles/wpf-textbox-placeholder-attached-property/placeholder-placement.en.md %}

Whether the placeholder was visible under each condition.
"Under an opaque panel" was judged by rendering a white `Border` over the field in the same `Grid` cell and checking for pixels other than white in its area.
The last column is the result of setting `DataContext` in XAML and opening with text as the initial value of `Keyword`.
Default theme, .NET 10 / Windows 11.
{: .table-caption}

With every way, the hint is shown inside a `Popup`.
The differences appear when the `TextBox` is hidden, when a panel is laid over it, after switching tabs and back, and when the field opens with text in it.

---

## An Adorner in the window's layer is drawn over panels laid on top

`AdornerLayer.GetAdornerLayer` walks up the parents and returns the layer of the first `AdornerDecorator` or `ScrollContentPresenter` it finds ([AdornerLayer.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/AdornerLayer.cs)).
An `Adorner` in the layer of the window is drawn in front of a panel laid over the field in the same window.
When a loading indicator or a custom dialog is overlaid inside the window, the hint alone floats on top of it.

Wrapping the part that contains the input field in an `AdornerDecorator` hides the hint under the panel.

```xml
<AdornerDecorator>
    <TextBox local:Placeholder.Text="Customer name"
             Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
</AdornerDecorator>
```

It goes around the input fields, not around the overlaid panel.

---

## An overlaid TextBlock remains when only the TextBox is hidden

The overlaid `TextBlock` remains when the `TextBox` is set to `Collapsed`.
This is because its condition looks only at `Text`.
To hide the field, the `Visibility` of the outer `Grid` is changed instead of that of the `TextBox`.

With the Microsoft Learn sample too, the hint remains when the `TextBox` is hidden, and it disappears after switching to another tab and back.
The sample does not watch `Visibility`, and it removes its `Loaded` handler after the first call.
Also, when `DataContext` is set in XAML and the field opens with text in it, the hint of the sample overlaps the text.
This is because the sample adds its `Adorner` on `Loaded` without checking `Text`.
The attached property in this article keeps handling `IsVisibleChanged` and `Loaded` and checks `Text` each time it adds the adorner, so none of these occurs.

---

## Choose by the number of fields and whether a template exists

| Situation | Way |
|---|---|
| One or two input fields that keep the default theme | Overlay a `TextBlock` with a condition on `TextBox.Text` |
| Many input fields, or the Fluent theme is used | The `Placeholder.Text` attached property |
| The `TextBox` already has a custom template | Add a `TextBlock` to that template |

Replacing the template only for a placeholder has little benefit.
If a screen that uses the attached property has an overlaid panel, the input fields are wrapped in an `AdornerDecorator`.

The measured tables are for a left-aligned, single-line `TextBox` with no `Padding` or `VerticalContentAlignment` specified.
The attached property places the text from the caret position of the empty `TextBox`, so with `TextAlignment` set to `Center` the hint starts from the center.

---

## Environment tested

- Tested on: .NET 10 / Windows 11, Microsoft IME (Japanese)
- Target control / feature: `TextBox`, `DataTrigger`, `ControlTemplate`, `Adorner`, and `AdornerLayer`
- Architecture: MVVM, with the attached property as reusable control code and a view model that holds only `Keyword`
- How it was measured: the `TextBoxPlaceholderScene` scene in `tools/screenshot-capture` showed a window for each way.
  IME input and clicks were sent with `SendInput`, and the other conditions were switched from code.
  The Microsoft Learn sample was used as of December 24, 2026, with only nullable annotations added.

---

<!-- Related articles -->
- [Controlling When TextBox Input Reaches the Source with UpdateSourceTrigger in WPF](/articles/wpf-textbox-updatesourcetrigger-binding-timing/): when the value is passed with `PropertyChanged` and with `LostFocus`
- [Hiding the Clear Button on a Fluent-Themed WPF TextBox](/articles/wpf-fluent-textbox-hide-clear-button/): handling the named parts in the `TextBox` template of the Fluent theme
