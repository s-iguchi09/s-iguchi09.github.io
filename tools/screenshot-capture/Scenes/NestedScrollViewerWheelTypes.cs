using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

// 記事「wpf-nested-scrollviewer-mousewheel」のシーン（NestedScrollViewerWheelScene）が XAML から参照する型。
// XamlReader で読むため public にし、ほかのシーンの型と名前がぶつからないよう名前空間を分ける。
namespace ScreenshotCapture.Scenes.NestedScrollViewerWheel;

/// <summary>一覧に並ぶ項目。TreeView のために子の一覧も持つ。</summary>
public sealed class Entry(string name)
{
    public string Name { get; } = name;

    public IReadOnlyList<Entry> Children { get; } = [];

    /// <summary>複数行の TextBox と ComboBox の項目に使う 12 行。</summary>
    public IReadOnlyList<string> Lines { get; } = [.. Enumerable.Range(1, 12).Select(i => $"Line {i}")];

    public string LongText => string.Join("\n", Lines);
}

/// <summary>記事のビューモデル。</summary>
public sealed class SettingsViewModel(int count)
{
    public IReadOnlyList<Entry> Entries { get; } = [.. Enumerable.Range(1, count).Select(i => new Entry($"Item {i}"))];

    public string ShortText => "Line 1\nLine 2";

    public string LongText => string.Join("\n", Enumerable.Range(1, 20).Select(i => $"Line {i}"));
}

/// <summary>
/// 記事の添付プロパティ。内側のコントロールに付けると、内側がその向きにもうスクロールできないときだけ、
/// ホイールの操作を親の要素へ渡す。
/// </summary>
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

    /// <summary>カーソルの下の要素から element までの間に、その向きへまだ動ける ScrollViewer が無ければ true。</summary>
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

        // element にたどり着かないのは、ComboBox のドロップダウンなどポップアップの中である。内側に任せる。
        return false;
    }

    private static bool CanScroll(ScrollViewer viewer, int delta) =>
        delta < 0
            ? viewer.VerticalOffset < viewer.ScrollableHeight
            : viewer.VerticalOffset > 0;

    // Run などの文字の要素は Visual ではないため、論理ツリーで親を取る。
    private static DependencyObject? GetParent(DependencyObject node) =>
        node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
}

/// <summary>比較のための添付プロパティ。内側の状態を見ずに、ホイールの操作を常に親の要素へ渡す。</summary>
public static class AlwaysForwardWheel
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(AlwaysForwardWheel),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject d) => (bool)d.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject d, bool value) => d.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is UIElement element && (bool)e.NewValue)
        {
            element.PreviewMouseWheel += OnPreviewMouseWheel;
        }
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled || VisualTreeHelper.GetParent((UIElement)sender) is not UIElement parent)
        {
            return;
        }

        e.Handled = true;
        parent.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
        });
    }
}
