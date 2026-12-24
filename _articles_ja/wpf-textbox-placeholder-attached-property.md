---
layout: article-ja
title: "WPF TextBox にプレースホルダーを出す 3 つの方法と、IME の変換中に文字が重なる原因"
date: 2026-12-24
category: WPF
excerpt: "TextBox が空のときの案内文を、重ねた TextBlock・ControlTemplate・添付プロパティの 3 つで実装し、IME の変換中の重なり、Fluent テーマでの文字のずれ、重ねたパネルやタブでの表示を実測で比べる。方法ごとの使い分けも示す。"
image: /images/articles/wpf-textbox-placeholder-attached-property/placeholder-ime-overlap.png
---

WPF の `TextBox` には、空のときに案内文を出すプロパティが無いため、プレースホルダーは自分で重ねる必要がある。
どの方法でも、表示の判定にはビューモデルの値ではなく `TextBox.Text` を使う。
ビューモデルの値で判定すると、日本語 IME の変換中にプレースホルダーが残り、入力中の文字と重なる。
既定のテーマのまま使う入力欄が 1 つか 2 つなら `TextBlock` を重ね、多くの入力欄に付けるなら `Adorner` を使う添付プロパティが適する。
対象は .NET 8 以降の WPF の単一行の `TextBox`（Fluent テーマは .NET 9 以降）で、.NET 10 で実測した。

---

## 選ぶ対象: 空の TextBox に案内文を重ねる場所

> **筆者のメモ：**
> 自作の FlatFileList では、日時で絞り込む入力欄に、入力の形式を `Adorner` を使う添付プロパティでプレースホルダーとして出している。

例は、顧客名で検索する入力欄である。
`Keyword` は、変更を通知するビューモデルの文字列プロパティとする。

```xml
<TextBox Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
```

この `TextBox` が空のあいだだけ「Customer name」と表示する。
方法の違いは、案内文を置く場所にある。
`TextBox` と同じ `Grid` のセルに重ねるか、テンプレートの中に置くか、`AdornerLayer` に置くかの 3 つを比べる。

---

## プレースホルダーを出す 3 つの方法

### TextBlock を重ねる

`Grid` の同じセルに `TextBlock` を置き、`TextBox` が空のときだけ表示する。
XAML だけで済み、`TextBox` のテンプレートには触らない。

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

`IsHitTestVisible="False"` は、案内文の上のクリックを `TextBox` に通すために要る。
`Margin` は、既定のテーマの `TextBox` で文字が始まる位置に合わせた値である。

### ControlTemplate に組み込む

`TextBox` のテンプレートを差し替え、文字の表示域 `PART_ContentHost` に `TextBlock` を重ねる。
案内文は `Tag` で渡す。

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

使う側では、スタイルと案内文を指定する。

```xml
<TextBox Style="{StaticResource PlaceholderTextBox}" Tag="Customer name"
         Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
```

テンプレートを丸ごと置き換えるので、フォーカスしたときの枠の色など、元のテンプレートにあった動きは自分で書き足す必要がある。

### 添付プロパティで Adorner を付ける

`Adorner` は、対象の要素とは別の層（`AdornerLayer`）に描く装飾である。
次の添付プロパティは、`TextBox` が空で、かつ画面に見えているあいだだけ `Adorner` を付ける。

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
```

`GetRectFromCharacterIndex(0)` は、空の `TextBox` でも 1 文字目が入る位置を返す。
余白の数値を書かずに済み、既定のテーマと Fluent テーマのどちらでも文字の位置に揃う。
`LayoutUpdated` で位置の変化を調べるので、表示中に文字の大きさ・太さや `Padding` を変えても追従する。
入力欄より長い案内文は、右端に収まるよう末尾を省略記号にする。
`Loaded` は購読したままにし、`IsVisibleChanged` も受けて、タブの切り替えや `Visibility` の変更のたびに付け直す。

使う側は、属性を 1 つ足すだけである。
`local` は、`Placeholder` を置いた名前空間の `xmlns:local` である。

```xml
<TextBox local:Placeholder.Text="Customer name"
         Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
```

Microsoft Learn にも、`Adorner` を使う添付プロパティの[サンプル](https://learn.microsoft.com/dotnet/desktop/wpf/controls/how-to-add-a-watermark-to-a-textbox)がある。
以降の表では、このサンプルも同じ条件で測った結果を並べる。

---

## 判断の軸: 変換中の表示・外観と操作・置く場所

方法を分けるのは、次の 3 つである。

- **IME の変換中に消えるか:** 判定に使う値で決まる
- **`TextBox` の外観と操作を保つか:** 文字の位置、フォーカスの枠、クリックでのフォーカス、Fluent テーマのクリアボタン
- **置く場所で表示が崩れないか:** `Popup`、タブ、上に重ねたパネル、`TextBox` を隠したとき、文字が入った状態で開いたとき

---

## 軸ごとの結論

### IME の変換中: ビューモデルの値で判定すると重なる

`TextBlock` を重ねる方法では、`DataTrigger` を `{Binding Keyword}` につなぐ書き方もできる。
しかし、変換中の文字はビューモデルに届かないため、案内文が消えない。

<figure class="article-figure">
  <img src="/images/articles/wpf-textbox-placeholder-attached-property/placeholder-ime-overlap.png" alt="顧客名の入力欄。変換中の「か」の上に、プレースホルダーの Customer name が重なって表示されている。" width="270" height="98" loading="lazy">
  <figcaption><code>DataTrigger</code> を <code>{Binding Keyword}</code> につなぎ、日本語 IME で「か」と打って確定する前の画面。見やすさのため、幅と余白を足した。既定のテーマ、.NET 10 / Windows 11 で撮影。</figcaption>
</figure>

{% include tables/articles/wpf-textbox-placeholder-attached-property/placeholder-ime.ja.md %}

日本語 IME をオンにし、実際のキー入力で「か」と打って、変換中・`Esc` での取り消し後・`Enter` での確定後に、プレースホルダーが見えているかを調べた結果。
最後の列は、`Keyword` に `null` を入れた後の状態である。
既定のテーマ、.NET 10 / Windows 11。
{: .table-caption}

変換中の `TextBox.Text` は「か」だが、`Keyword` は空のままである。
WPF のバインドは、`UpdateSourceTrigger=PropertyChanged` でも、IME の変換中はソースの更新を確定まで遅らせる（[BindingExpressionBase.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpressionBase.cs) の `ProcessDirty`）。
`TextBox.Text` で判定する方法は、どれも変換中に消える。

`Keyword` が `null` のときも結果が分かれる。
`Value=""` の `DataTrigger` は `null` に一致しないので、案内文が出ない。
`TextBox.Text` は、ソースが `null` でも空の文字列になる。

### 外観と操作: テンプレートの差し替えは元の動きを失う

{% include tables/articles/wpf-textbox-placeholder-attached-property/placeholder-appearance.ja.md %}

ずれは、プレースホルダーの左上から、同じ `TextBox` に入れた文字の 1 文字目の左上を引いた値（x, y の順で、単位は WPF の論理ピクセル）。
枠の色とクリックは既定のテーマで、クリアボタンは `ThemeMode=Light` の Fluent テーマのテンプレートに `DeleteButton` があるかで調べた。
クリックは、案内文の上を実際のマウスで押した結果である。
.NET 10 / Windows 11。
{: .table-caption}

重ねた `TextBlock` は、`Margin` を既定のテーマに合わせたので、Fluent テーマでは左上にずれる。
テーマを切り替えるアプリでは、`Margin` もテーマごとに変える必要がある。
`ControlTemplate` は位置こそ合うが、フォーカスの枠の色と、Fluent テーマのクリアボタンが無くなる。
添付プロパティは、位置も元のテンプレートの動きも保つ。

`IsHitTestVisible="False"` を付けない `TextBlock` では、案内文の上をクリックしてもフォーカスが入らない。
Microsoft Learn のサンプルも同じ結果で、`Adorner` に `IsHitTestVisible` を指定していない。
サンプルの案内文は、入力した文字より 2 論理ピクセル左から始まる。

### 置く場所: Adorner は AdornerLayer の位置に左右される

{% include tables/articles/wpf-textbox-placeholder-attached-property/placeholder-placement.ja.md %}

各条件で、プレースホルダーが見えているかを調べた結果。
「不透明なパネルの下」は、同じ `Grid` のセルに白い `Border` を重ねて描画し、その範囲に白以外の画素が残るかで判定した。
最後の列は、`DataContext` を XAML で設定し、`Keyword` の初期値に文字を入れて開いた結果である。
既定のテーマ、.NET 10 / Windows 11。
{: .table-caption}

どの方法も、`Popup` の中では表示される。
差が出るのは、`TextBox` を隠したとき、パネルを重ねたとき、タブを切り替えて戻ったとき、文字が入った状態で開いたときである。

---

## ウィンドウの層の Adorner は、上に重ねたパネルを突き抜ける

`AdornerLayer.GetAdornerLayer` は、親をたどって最初に見つけた `AdornerDecorator` か `ScrollContentPresenter` の層を返す（[AdornerLayer.cs](https://github.com/dotnet/wpf/blob/release/10.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/AdornerLayer.cs)）。
ウィンドウの層に付いた `Adorner` は、同じウィンドウの中で上に重ねたパネルよりも手前に描かれる。
読み込み中の表示や自前のダイアログをウィンドウの中に重ねると、その上に案内文だけが浮く。

入力欄のある部分を `AdornerDecorator` で囲むと、案内文はパネルの下に隠れる。

```xml
<AdornerDecorator>
    <TextBox local:Placeholder.Text="Customer name"
             Text="{Binding Keyword, UpdateSourceTrigger=PropertyChanged}" />
</AdornerDecorator>
```

囲むのは、重ねるパネルではなく入力欄の側である。

---

## 重ねた TextBlock は、TextBox だけを隠すと残る

重ねた `TextBlock` は、`TextBox` を `Collapsed` にしても残る。
判定しているのが `Text` だけだからである。
隠すときは、`TextBox` ではなく外側の `Grid` の `Visibility` を変える。

Microsoft Learn のサンプルでも、`TextBox` を隠すと案内文が残り、タブを切り替えて戻ると案内文が消える。
サンプルは `Visibility` の変化を見ておらず、`Loaded` の購読を最初の 1 回で外すためである。
また、`DataContext` を XAML で設定して文字が入った状態で開くと、案内文が文字に重なる。
`Loaded` で `Text` を見ずに `Adorner` を付けるためである。
記事の添付プロパティは、`IsVisibleChanged` と `Loaded` を受け続け、付けるたびに `Text` を見るので、どれも起きない。

---

## 入力欄の数とテンプレートの有無で選ぶ

| 状況 | 方法 |
|---|---|
| 入力欄が 1 つか 2 つで、既定のテーマのまま使う | `TextBlock` を重ね、`TextBox.Text` で判定する |
| 多くの入力欄に付ける、または Fluent テーマを使う | `Placeholder.Text` の添付プロパティ |
| `TextBox` のテンプレートをすでに自作している | そのテンプレートに `TextBlock` を足す |

プレースホルダーのためだけにテンプレートを差し替える利点は小さい。
添付プロパティを使う画面に重ねるパネルがあれば、入力欄の側を `AdornerDecorator` で囲む。

実測の表は、左揃えで単一行、`Padding` と `VerticalContentAlignment` を指定しない `TextBox` のものである。
添付プロパティは空の `TextBox` のキャレットの位置から文字を並べるので、`TextAlignment` が `Center` の入力欄では、案内文が中央から始まる。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11、Microsoft IME（日本語）
- 対象コントロール・機能: `TextBox`、`DataTrigger`、`ControlTemplate`、`Adorner`、`AdornerLayer`
- アーキテクチャ: MVVM（添付プロパティは部品のコードとし、ビューモデルは `Keyword` だけを持つ）
- 計測の方法: `tools/screenshot-capture` の `TextBoxPlaceholderScene` で、方法ごとにウィンドウを表示した。
  IME の入力とクリックは `SendInput` で送り、それ以外の条件はコードから切り替えた。
  Microsoft Learn のサンプルは、2026 年 12 月 24 日時点のコードに null 許容の注釈だけを足して使った。

---

<!-- 関連記事 -->
- [WPF TextBox の UpdateSourceTrigger で入力がソースへ反映されるタイミングを制御する](/ja/articles/wpf-textbox-updatesourcetrigger-binding-timing/)：`PropertyChanged` と `LostFocus` で値が渡る時点の違い
- [WPF Fluent テーマの TextBox でクリアボタンを非表示にする方法](/ja/articles/wpf-fluent-textbox-hide-clear-button/)：Fluent テーマの `TextBox` のテンプレートにある名前付きパーツの扱い
