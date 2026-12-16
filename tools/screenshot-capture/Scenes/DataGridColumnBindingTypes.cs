using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace ScreenshotCapture.Scenes.DataGridColumnBinding;

/// <summary>
/// 記事「DataGridColumn の Header・Visibility を ViewModel にバインドしても効かない」で使う、
/// Freezable を継承したプロキシ。Window.Resources・DataGrid.Resources に置くと、ウィンドウの DataContext を
/// <see cref="Data"/> に受け取り（計測した範囲）、要素ツリーに無い DataGridColumn からも Data 経由で ViewModel に届く。
/// 記事に載せるコードと同じ形にしている。
/// </summary>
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

/// <summary>
/// 比較用に、Freezable ではなく DependencyObject を直接継承しただけのプロキシ。
/// Freezable であることが要るのかを確かめるために置く。記事の推奨ではない。
/// </summary>
public sealed class PlainDependencyObjectProxy : DependencyObject
{
    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(object), typeof(PlainDependencyObjectProxy), new PropertyMetadata(null));

    public object? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }
}

/// <summary>一覧の 1 行。</summary>
public sealed record Product(string Name, int Price, int Cost);

/// <summary>画面の ViewModel。列の見出し・表示・編集可否を持つ。</summary>
public sealed class ProductListViewModel : INotifyPropertyChanged
{
    private string _priceHeader;
    private bool _isCostVisible;
    private bool _isPriceLocked;

    public ProductListViewModel(string priceHeader, bool isCostVisible, bool isPriceLocked)
    {
        _priceHeader = priceHeader;
        _isCostVisible = isCostVisible;
        _isPriceLocked = isPriceLocked;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<Product> Items { get; } =
    [
        new Product("Apple", 120, 80),
        new Product("Banana", 90, 50),
        new Product("Cherry", 450, 300),
    ];

    public string PriceHeader
    {
        get => _priceHeader;
        set => SetProperty(ref _priceHeader, value);
    }

    public bool IsCostVisible
    {
        get => _isCostVisible;
        set => SetProperty(ref _isCostVisible, value);
    }

    public bool IsPriceLocked
    {
        get => _isPriceLocked;
        set => SetProperty(ref _isPriceLocked, value);
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
