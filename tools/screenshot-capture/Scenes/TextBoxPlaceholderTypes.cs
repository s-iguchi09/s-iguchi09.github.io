using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;

// 記事「wpf-textbox-placeholder-attached-property」のシーン（TextBoxPlaceholderScene）が XAML から参照する型。
// XamlReader で読むため public にし、ほかのシーンの型と名前がぶつからないよう名前空間を分ける。
namespace ScreenshotCapture.Scenes.TextBoxPlaceholder;

/// <summary>記事のビューモデル。</summary>
public sealed class SearchViewModel : INotifyPropertyChanged
{
    private string? _keyword = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public string? Keyword
    {
        get => _keyword;
        set
        {
            if (_keyword == value)
            {
                return;
            }

            _keyword = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>記事の添付プロパティ。TextBox が空のあいだだけ、装飾（Adorner）でプレースホルダーを重ねる。</summary>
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

            // 文字を消した直後やフォントの変更では、文字の位置が後から決まるため、変わったら測り直す。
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
            // 空の TextBox でも、1 文字目が入る位置（キャレットの矩形）が返る。
            Rect caret = _box.GetRectFromCharacterIndex(0);
            Point start = caret.IsEmpty ? new Point() : caret.TopLeft;
            return new Rect(start, new Size(Math.Max(0, _box.RenderSize.Width - start.X), _box.RenderSize.Height));
        }
    }
}

/// <summary>
/// 比較のための Microsoft Learn のサンプル（Add a placeholder to a TextBox の Complete example）。
/// 挙動を変えないため、処理は写したままにする（null 許容の注釈だけを足した）。
/// https://learn.microsoft.com/dotnet/desktop/wpf/controls/how-to-add-a-watermark-to-a-textbox
/// </summary>
public static class TextBoxHelper
{
    public static string? GetPlaceholder(DependencyObject obj) =>
        (string?)obj.GetValue(PlaceholderProperty);

    public static void SetPlaceholder(DependencyObject obj, string? value) =>
        obj.SetValue(PlaceholderProperty, value);

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached(
            "Placeholder",
            typeof(string),
            typeof(TextBoxHelper),
            new FrameworkPropertyMetadata(
                defaultValue: null,
                propertyChangedCallback: OnPlaceholderChanged));

    private static void OnPlaceholderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBox textBoxControl)
        {
            if (!textBoxControl.IsLoaded)
            {
                textBoxControl.Loaded -= TextBoxControl_Loaded;
                textBoxControl.Loaded += TextBoxControl_Loaded;
            }

            textBoxControl.TextChanged -= TextBoxControl_TextChanged;
            textBoxControl.TextChanged += TextBoxControl_TextChanged;

            if (GetOrCreateAdorner(textBoxControl, out PlaceholderAdorner? adorner))
                adorner!.InvalidateVisual();
        }
    }

    private static void TextBoxControl_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBoxControl)
        {
            textBoxControl.Loaded -= TextBoxControl_Loaded;
            GetOrCreateAdorner(textBoxControl, out _);
        }
    }

    private static void TextBoxControl_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox textBoxControl
            && GetOrCreateAdorner(textBoxControl, out PlaceholderAdorner? adorner))
        {
            if (textBoxControl.Text.Length > 0)
                adorner!.Visibility = Visibility.Hidden;
            else
                adorner!.Visibility = Visibility.Visible;
        }
    }

    private static bool GetOrCreateAdorner(TextBox textBoxControl, out PlaceholderAdorner? adorner)
    {
        AdornerLayer? layer = AdornerLayer.GetAdornerLayer(textBoxControl);
        if (layer == null)
        {
            adorner = null;
            return false;
        }

        adorner = layer.GetAdorners(textBoxControl)?.OfType<PlaceholderAdorner>().FirstOrDefault();
        if (adorner == null)
        {
            adorner = new PlaceholderAdorner(textBoxControl);
            layer.Add(adorner);
        }

        return true;
    }

    public class PlaceholderAdorner : Adorner
    {
        public PlaceholderAdorner(TextBox textBox) : base(textBox) { }

        protected override void OnRender(DrawingContext drawingContext)
        {
            TextBox textBoxControl = (TextBox)AdornedElement;

            string? placeholderValue = TextBoxHelper.GetPlaceholder(textBoxControl);

            if (string.IsNullOrEmpty(placeholderValue))
                return;

            FormattedText text = new FormattedText(
                                        placeholderValue,
                                        System.Globalization.CultureInfo.CurrentCulture,
                                        textBoxControl.FlowDirection,
                                        new Typeface(textBoxControl.FontFamily,
                                                     textBoxControl.FontStyle,
                                                     textBoxControl.FontWeight,
                                                     textBoxControl.FontStretch),
                                        textBoxControl.FontSize,
                                        SystemColors.InactiveCaptionBrush,
                                        VisualTreeHelper.GetDpi(textBoxControl).PixelsPerDip);

            text.MaxTextWidth = System.Math.Max(textBoxControl.ActualWidth - textBoxControl.Padding.Left - textBoxControl.Padding.Right, 10);
            text.MaxTextHeight = System.Math.Max(textBoxControl.ActualHeight, 10);

            Point renderingOffset = new Point(textBoxControl.Padding.Left, textBoxControl.Padding.Top);

            if (textBoxControl.Template.FindName("PART_ContentHost", textBoxControl) is FrameworkElement part)
            {
                Point partPosition = part.TransformToAncestor(textBoxControl).Transform(new Point(0, 0));
                renderingOffset.X += partPosition.X;
                renderingOffset.Y += partPosition.Y;

                text.MaxTextWidth = System.Math.Max(part.ActualWidth - renderingOffset.X, 10);
                text.MaxTextHeight = System.Math.Max(part.ActualHeight, 10);
            }

            drawingContext.DrawText(text, renderingOffset);
        }
    }
}
