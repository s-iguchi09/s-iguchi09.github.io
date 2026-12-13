---
layout: article-ja
title: "WPF で StaticResource を変更しても画面が更新されない原因と解決方法"
seo_title: "WPF の StaticResource と DynamicResource の違い｜変更が反映されない原因"
date: 2026-06-11
category: WPF
excerpt: "StaticResource は XAML ロード時に参照先を確定するため、実行時にリソースを差し替えても参照側に反映されない。差し替えに追随させるには DynamicResource を使う。両者の評価タイミングの違いと、OS 設定との連動を含む使い分けの基準を解説する。"
image: /images/articles/wpf-staticresource-vs-dynamicresource/staticresource-vs-dynamicresource.png
---

WPF のリソース参照には `StaticResource` と `DynamicResource` の2種類がある。
`StaticResource` で参照したリソースを、コードから別のオブジェクトに差し替えても画面が更新されない場合、その原因はリソースを評価するタイミングの違いにある。
本記事では、両者の内部動作の違いを解説し、用途に応じた選択基準を整理する。
対象は .NET 6 以降の WPF（C#）で、MVVM とコードビハインドのどちらにも適用できる。

---

## 問題

> **筆者のメモ：**
> 自作の FlatFileList では、テーマで変わる文字色や背景色を、`TextFillColorPrimaryBrush` などの Fluent のキーで `DynamicResource` 参照している。

アプリ実行中に `ResourceDictionary` のエントリを変更したにもかかわらず、コントロールの外観が変わらないケースがある。

たとえば、以下のように `Window.Resources` に定義した `SolidColorBrush` をコードから差し替えても、ボタンの背景色は変化しない。

```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Window.Resources>
        <SolidColorBrush x:Key="ThemeColor" Color="SkyBlue" />
    </Window.Resources>

    <Button Background="{StaticResource ThemeColor}" Content="ボタン" />
</Window>
```

```csharp
// 実行中に色を変更しようとする
Resources["ThemeColor"] = new SolidColorBrush(Colors.OrangeRed);
```

上記のコードを実行しても、ボタンの背景色は `SkyBlue` のまま変わらない。

<figure class="article-figure">
  <img src="/images/articles/wpf-staticresource-vs-dynamicresource/staticresource-vs-dynamicresource.png" alt="同じキーのブラシを参照する 2 つのボタン。StaticResource で参照したボタンは水色のまま、DynamicResource で参照したボタンは差し替え後のオレンジ色になっている。" width="340" height="136" loading="lazy">
  <figcaption>同じ <code>ThemeColor</code> を参照する 2 つのボタンに対し、実行中にリソースを <code>OrangeRed</code> へ差し替えた直後の状態。<code>StaticResource</code> 側は読み込み時に確定した <code>SkyBlue</code> のまま変わらない。</figcaption>
</figure>

---

## 原因: リソースを評価するタイミングの違い

`StaticResource` と `DynamicResource` の決定的な違いは、**リソースを検索・確定するタイミング**にある。

### StaticResource の動作

`StaticResource` は XAML が解析（ロード）される瞬間に一度だけリソースを検索し、見つかった値をコントロールのプロパティに直接セットする。
値のセット後はリソースのキーとの関係が残らないため、リソースディクショナリのエントリを別のオブジェクトに差し替えても、WPF はそれを検知せず、プロパティは変化しない。
ただし、プロパティにセットされたのはブラシなどのオブジェクトそのものである。Freeze されていない同じブラシの `Color` を書き換えた場合は、`StaticResource` 側の表示も変わる（下の表の最後の 2 行）。

また、XAML は上から順番に解析されるため、`StaticResource` で参照するリソースは参照元より**前**の行で定義されている必要がある。
定義順が守られていない場合、`XamlParseException` が発生する。

### DynamicResource の動作

`DynamicResource` は、画面ロード時にプロパティとリソースキーの紐付け（ディクショナリキーの保持）だけを行う。
アプリ実行中にそのキーに対応するリソースが変更されると、WPF はそれを検知し、対象プロパティを自動的に再評価して画面を更新する。

| 比較項目 | StaticResource | DynamicResource |
| --- | --- | --- |
| 評価タイミング | XAML ロード時（一度のみ） | ロード時 ＋ 変更検知のたびに再評価 |
| 実行時にエントリを差し替える | 反映されない | 即座に反映される |
| 実行時に同じブラシ（Freeze していない）を変更する | 反映される | 反映される |
| リソースの定義順 | 参照元より前に定義が必要 | 前後どちらでも可 |
| パフォーマンス | 高速 | 監視オーバーヘッドあり |

---

この違いは、実行中にリソースを差し替えてプロパティを読めば確かめられる。

{% include tables/articles/wpf-staticresource-vs-dynamicresource/static-vs-dynamic-resource-update.ja.md %}

.NET 10 / Windows 11 で、同じキー <code>PanelBrush</code> のエントリを実行中に白から赤のブラシへ差し替えた場合と、エントリを差し替えずに同じブラシの <code>Color</code> を赤に書き換えた場合に、<code>Border.Background</code> を読んだ結果。参照の書き方と変え方以外の条件は同一である。
{: .table-caption}

差し替え前は両者とも同じ値である。差が出るのは差し替えた後だけであり、`StaticResource` 側は白のまま変わらない。

---

## 解決方法

実行時にリソースの変更を画面に反映させるには、`StaticResource` を `DynamicResource` に置き換える。

---

## 実装例

### DynamicResource による動的テーマ切り替え

以下の例では、ボタンのクリック時にリソースディクショナリのブラシを差し替え、対象ボタンの背景色を切り替える。

```xml
<Window x:Class="SampleApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Window.Resources>
        <SolidColorBrush x:Key="ThemeColor" Color="SkyBlue" />
    </Window.Resources>

    <StackPanel>
        <Button Background="{DynamicResource ThemeColor}" Content="対象ボタン" />
        <Button Content="テーマ切り替え" Click="OnThemeToggleClick" />
    </StackPanel>
</Window>
```

```csharp
private bool _isDark = false;

private void OnThemeToggleClick(object sender, RoutedEventArgs e)
{
    _isDark = !_isDark;
    Resources["ThemeColor"] = _isDark
        ? new SolidColorBrush(Colors.DarkSlateGray)
        : new SolidColorBrush(Colors.SkyBlue);
}
```

`DynamicResource` を使用することで、`Resources["ThemeColor"]` への代入が即座に `Background` プロパティへ反映される。

### ResourceDictionary の丸ごと差し替え

アプリ全体のテーマをライト／ダーク間で切り替える場合は、テーマ定義ファイルを分けておき、`MergedDictionaries` を差し替える方法が一般的である。

テーマファイルの例（`Themes/Light.xaml`）：

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <SolidColorBrush x:Key="Background" Color="White" />
    <SolidColorBrush x:Key="Foreground" Color="Black" />
</ResourceDictionary>
```

テーマファイルの例（`Themes/Dark.xaml`）：

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <SolidColorBrush x:Key="Background" Color="#1E1E1E" />
    <SolidColorBrush x:Key="Foreground" Color="White" />
</ResourceDictionary>
```

差し替えコード：

```csharp
private void SwitchTheme(string themeName)
{
    var uri = new Uri($"Themes/{themeName}.xaml", UriKind.Relative);
    var dict = new ResourceDictionary { Source = uri };

    Application.Current.Resources.MergedDictionaries.Clear();
    Application.Current.Resources.MergedDictionaries.Add(dict);
}
```

テーマ対象のすべてのリソースを `DynamicResource` で参照しておくことで、上記の差し替え操作だけで画面全体の外観が切り替わる。

---

## Freeze・性能・値の優先順位・書ける場所の制約

- **本記事のテーマ切り替えで `Freeze` が問題になるのは、既存 `Freezable` インスタンスを変更する場合である:** たとえば `((SolidColorBrush)Resources["ThemeColor"]).Color = ...` のように既存の `SolidColorBrush` を直接変更する場合、`Freeze()` 済みなら変更できない。
一方、今回のように `Resources["ThemeColor"]` に新しい `SolidColorBrush` を代入して差し替えるだけなら、通常は `IsFrozen` の確認は不要である。
なお `Freeze` にはこのほかにも、スレッドをまたいだアクセスが可能になる、アニメーションの対象にすると複製されるといった影響がある。
- **`DynamicResource` の乱用はパフォーマンスに影響する:** `DynamicResource` は値を実行時に検索し、リソースが変わるたびに再評価する遅延式として動作するため、すべてのリソース参照を `DynamicResource` にすると描画速度やメモリ使用量に影響が出る場合がある。
変更が不要なリソースには `StaticResource` を維持する。
- **リソースが解決されていても外観が変わらないことがある:** 対象プロパティにローカル値が設定されていると、スタイルのトリガーが指定した値は実効値にならない。
この場合の原因は評価タイミングではなく依存関係プロパティの値優先順位にある（[WPF で Style の Trigger・DataTrigger が効かない原因と依存関係プロパティの値優先順位](/ja/articles/wpf-style-trigger-not-working-local-value/)）。
- **`DynamicResource` を書ける場所は値の種類によって決まる:** `Style` や `ControlTemplate` のトリガーであっても、`Setter` の `Value`（依存関係プロパティへ与える値）には `DynamicResource` を使用できる。
使用できないのは、依存関係プロパティでない値、`Trigger` / `DataTrigger` の `Value`（比較値）、および `Storyboard` やアニメーションのプロパティ値である。
コンパイル時ではなく実行時にエラーが発生することがあるため、事前に動作確認が必要である。

---

## 代替案・比較

| 方法 | メリット | デメリット | 適するケース |
| --- | --- | --- | --- |
| `DynamicResource` への切り替え | 実装がシンプル・変更が即反映 | 監視コストがある | テーマ切り替えやシステムカラー連動 |
| `MergedDictionaries` の差し替え | テーマを一括管理できる | ファイル分割の設計が必要 | ライト／ダークモードなどの全体テーマ切り替え |
| `INotifyPropertyChanged` ＋ バインディング | ViewModel の値変更で UI が更新される | リソースディクショナリを使わない設計になる | 単一コントロールの動的スタイルではなく、データ駆動の表示切り替え |

---

## 既定は StaticResource、実行中に変えるものだけ DynamicResource

`StaticResource` は XAML ロード時に値を確定するため、実行後にリソースのエントリを差し替えても画面に反映されない。
実行中に変更を反映させる必要がある場合は `DynamicResource` を使用する。

選択の基準は次のとおりである。

- **変更が不要なリソース（固定カラー、固定フォントサイズなど）:** `StaticResource` を使用する。
パフォーマンスへの影響が少ない。
ただし定義順を満たしていても、キー名が一致しない場合や参照元から到達できないスコープに定義した場合は解決に失敗するため、定義順・キー名・スコープの 3 点を確認する。
- **実行中に変更が必要なリソース（テーマカラー、OS 設定連動など）:** `DynamicResource` を使用する。
`SystemColors` や `SystemParameters` などの OS 設定と連動させる場合も `DynamicResource` が必要となる。

原則として `StaticResource` を基本とし、動的な変更が求められる箇所にのみ `DynamicResource` を適用する設計が、保守性とパフォーマンスのバランスとして適切である。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11
- 追検証: .NET Framework 4.8.1（4.8.9363）/ Windows 11（.NET Framework 4.8 向けのビルド）
  記事の条件を再現した MVVM のサンプルで、「原因」の節の実測の表のうち、`StaticResource` と `DynamicResource` の差し替え前と差し替え後の 4 行（サンプルは記事と別の色を使う）を確かめ、.NET 10 と同じ結果を得た。
  `brush.Color` を変更する 2 行は .NET Framework では測っていない。
- 計測の方法: 図と「原因」の節の実測の表は、`tools/screenshot-capture` の `StaticVsDynamicResourceScene` で、同じリソースを `StaticResource` と `DynamicResource` の両方から参照した画面を実際に表示し、実行中にリソースを差し替えて得たものである。
  この環境で確認しているのは次の点である。
  - 差し替える前は、両者とも同じ値になる。
  - 差し替えると、`StaticResource` で参照した側の値は変わらない。
  - 差し替えると、`DynamicResource` で参照した側の値は追随する。

---

## 関連記事

- [WPF Fluent テーマでカスタム Style を持つコントロールだけ旧外観に戻る問題](/ja/articles/wpf-fluent-theme-custom-style-not-applied/)
- [WPF の ThemeMode を実行時に切り替えても一部だけ Light のまま残る原因の切り分け](/ja/articles/wpf-fluent-thememode-runtime-switch/)
