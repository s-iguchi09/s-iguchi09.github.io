using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace ScreenshotCapture.Scenes.PanelLayoutSize;

/// <summary>
/// 記事「WPF の Grid・StackPanel・DockPanel で要素が伸びない原因を LayoutSlot で切り分ける」の
/// 切り分けに使う添付プロパティ。記事に載せるコードと同じもの（名前空間だけが違う）。
///
/// <c>LayoutTrace.IsEnabled="True"</c> を付けた要素が Loaded になったとき、その要素からウィンドウまでの
/// 祖先をたどり、各要素の ActualWidth / ActualHeight と、親が割り当てた領域（LayoutInformation.GetLayoutSlot）、
/// HorizontalAlignment、Width を Trace に 1 行ずつ書く。
/// Debug ではなく Trace に書くのは、Release ビルドでも消えないようにするためである。
/// </summary>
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

    /// <summary>要素からウィンドウまでの祖先を 1 行ずつ書き出す。</summary>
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

/// <summary>
/// 記事の実装例の XAML に結ぶビューモデル。計測では値を表示するだけなので、変更通知は持たない。
/// </summary>
public sealed class CustomerFormViewModel
{
    public string Name { get; set; } = "Contoso Ltd.";

    public string ContractFile { get; set; } = @"C:\contracts\contoso.pdf";

    public string Note { get; set; } = "Enter the customer name exactly as it is written on the contract.";

    public System.Windows.Input.ICommand? BrowseCommand { get; set; }
}
