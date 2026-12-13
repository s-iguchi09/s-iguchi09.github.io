---
layout: article-ja
title: "WPF で ObservableCollection をバックグラウンドスレッドから更新するとクロススレッド例外が発生する問題の解決方法"
seo_title: "WPF の ObservableCollection 更新でクロススレッド例外が出る問題の解決方法"
date: 2026-07-20
category: WPF
excerpt: "バインド中の ObservableCollection を別スレッドから変更すると NotSupportedException が発生する。原因のスレッドアフィニティと、EnableCollectionSynchronization・Dispatcher による解決策を整理する。"
---

WPF で `ItemsControl` にバインドした `ObservableCollection<T>` を、UI スレッド以外のスレッドから変更すると、既定では `NotSupportedException` が発生する（後述の `BindingOperations.EnableCollectionSynchronization` を登録するとこの制約は解除される）。
メッセージは「この種類の `CollectionView` では、`Dispatcher` スレッドと異なるスレッドからの `SourceCollection` への変更はサポートされていません」といった内容になる（文言は .NET のバージョンやロケールで多少異なる）。
本記事では、この例外がコレクション自体ではなく `CollectionView` のスレッドアフィニティに起因することを説明し、`BindingOperations.EnableCollectionSynchronization` と `Dispatcher` を使った解決方法、および両者の使い分けの基準を整理する。
対象は .NET 6 以降の WPF（.NET Framework 4.5 以降でも同様）で、バックグラウンドスレッド（`Task.Run` やワーカースレッド）でコレクションを更新する構成である。

---

## 問題

> **筆者のメモ：**
> 自作の FlatFileList では、バックグラウンドで集めたファイルの情報をある程度ためてから、`Dispatcher.Invoke` で UI スレッドのコレクションへまとめて追加している。

バインド済みのコレクションを、バックグラウンドスレッドから直接変更すると例外が送出される。
以下は、`Task.Run` で開始した処理の中から `ObservableCollection<T>` に要素を追加する例である。
データ供給元には `System.IO` の `File.ReadLines` を用いており、ファイルの各行を遅延列挙する。
本記事のスニペットは、後述の `RangeObservableCollection<T>` を除き `ViewModel` クラスのメンバーであり、名前空間 `System.Collections.ObjectModel` / `System.IO` / `System.Threading.Tasks` / `System.Windows` / `System.Windows.Data` を前提とする。

```csharp
public ObservableCollection<string> Items { get; } = new();

private async Task LoadAsync(string path)
{
    await Task.Run(() =>
    {
        foreach (var line in File.ReadLines(path))
        {
            // UI スレッド以外からの Add で NotSupportedException が発生する
            Items.Add(line);
        }
    });
}
```

`Items` が `ItemsControl.ItemsSource` にバインドされている場合、`Add` の呼び出しは `CollectionChanged` 通知を通じて `CollectionView` に伝わる。
この通知が UI スレッド以外から届くため、`CollectionView` が例外を送出する。

<figure class="article-figure article-figure--wide">
  <img src="/images/articles/wpf-observablecollection-cross-thread-update/collectionview-thread-affinity.svg" alt="スレッド間のデータの流れを 3 段で比較した図。1 段目はバックグラウンドスレッドからの CollectionChanged 通知が CollectionView に直接届いて例外になる。2 段目は EnableCollectionSynchronization を登録した場合で、変更はバックグラウンドスレッドのまま行われ、通知はキューされて UI スレッドの shadow copy に非同期で反映される。3 段目は Dispatcher でコレクション操作自体を UI スレッドへ移す。" width="900" height="556" loading="lazy">
  <figcaption>例外が起きるのはコレクションを触った瞬間ではなく、変更通知が <code>CollectionView</code> に届いた時点である。2 つの解決策は仕組みが異なる。<code>EnableCollectionSynchronization</code> はコレクションへのアクセスを同じ同期機構に参加させたうえで、<code>CollectionView</code> が持つ shadow copy へ通知を非同期に反映する（変更操作はバックグラウンドスレッドのままでよい）。<code>Dispatcher</code> はコレクション操作そのものを UI スレッドへマーシャリングする。</figcaption>
</figure>

---

## 原因・背景

`ObservableCollection<T>` 自体はスレッドセーフではないが、それとは別の話として、この `NotSupportedException` の直接原因は WPF がコレクションを表示する際に経由する `CollectionView` にある。
公式ドキュメントは、`ItemsControl` と `CollectionView` の両方が「`ItemsControl` を生成したスレッドへのアフィニティ（親和性）を持ち、異なるスレッドからの使用は禁止され、例外が送出される」と明記している。
この制約は事実上、バインド対象のコレクションにも及ぶ。

WPF のオブジェクトの多くは `DispatcherObject` から派生し、生成元スレッド（通常は UI スレッド）へのスレッドアフィニティを持つ。
`CollectionView` も `DispatcherObject` から派生し、既定ではバインド対象コレクションが別スレッドから変更されることを許可しない。
そのため、`CollectionChanged` 通知が UI スレッド以外から届くと、`CollectionView` はクロススレッドの変更を許可しないものとして `NotSupportedException` を送出する。
問題の本質は「コレクションを別スレッドで触ったこと」ではなく、「別スレッドからの変更通知を UI スレッド専有の `CollectionView` が受け取れないこと」にある。

### 実測: バインドの有無で結果が変わる

この違いは、バインドしていない `ObservableCollection<T>` を同じ手順で操作してみると確認できる。
バインドの有無と対処の有無を変えて、バックグラウンドスレッドから `Add` を呼んだ結果が次の表である。

{% include tables/articles/wpf-observablecollection-cross-thread-update/collection-cross-thread-matrix.ja.md %}

.NET 10 / Windows 11 で、<code>Task.Run</code> の中から <code>ObservableCollection&lt;string&gt;.Add</code> を呼んだ結果。1 行目はどこにもバインドしていないコレクション、2 行目以降は <code>ItemsControl.ItemsSource</code> にバインドしたうえでウィンドウに表示したコレクションである。最終列は、<code>Add</code> のあとのコレクションの <code>Count</code>、<code>ItemsControl</code> の <code>Items.Count</code>、ビュー（<code>Items</code>）が受け取った <code>CollectionChanged</code> の通知の数である。
{: .table-caption}

**バインドしていないコレクションは、バックグラウンドスレッドから変更しても例外にならない。**
`ObservableCollection<T>` 自体がスレッドアフィニティを持つのであれば、この行も例外になるはずである。
例外が出るのは `ItemsControl.ItemsSource` にバインドして `CollectionView` が介在したときだけであり、原因が `CollectionView` の側にあることがここで確認できる。

なお、バインドしていないコレクションで例外が出ないことは、**スレッドセーフであることを意味しない**。
`ObservableCollection<T>` は複数スレッドからの同時アクセスに対する保護を持たないため、競合する更新を行えば別の形で壊れる。
ここで確認できるのは、あくまで「`NotSupportedException` の発生源はバインド先である」という点だけである。

最終列は、`Add` のあとのコレクションの件数、`ItemsControl` の `Items.Count`、ビューが受け取った変更通知の数である。
1 件の `Add` では、2 つの件数はどの行も 1 だった。ただし `Items.Count` が一致しても、変更がビューに届いたことにはならない。同期のないビューは、件数を元のリストから読むことがあるためである。`NotSupportedException` になった行ではビューは通知を 1 つも受け取っておらず、`Dispatcher.Invoke` と `EnableCollectionSynchronization` では 1 つ受け取った。
`EnableCollectionSynchronization` の行は、アプリケーション側が登録したのと同じロックで `Add` を囲んだ構成で測っている。登録するだけで `Add` がロックの中に入るわけではない。`Add` を同じロックで囲むのはアプリケーション側の責務である。

---

## 2 つの基本方式

アプローチは 2 つある。

- **`Dispatcher` で UI スレッドへマーシャリングする** — コレクションの変更操作自体を UI スレッド上で実行する。実装が単純で、既存コードにも適用しやすい。
- **`BindingOperations.EnableCollectionSynchronization` を使う** — アプリ側でロックを用意し、そのロックを WPF に登録することで、バックグラウンドスレッドからの直接変更を許可する。変更通知は UI スレッドで非同期にビューへ反映されるので、変更はその反映を待たない。ただしコレクションへのアクセスは登録したロックで直列化されるため、UI スレッドがロックを持っている間は、バックグラウンド側がロックの取得を待つことがある。

前者は「変更を UI スレッドへ寄せる」方法、後者は「別スレッドでの変更を WPF に安全に取り込ませる」方法である。

### Dispatcher で UI スレッドへマーシャリングする

コレクションの変更を `Dispatcher.Invoke`（または `InvokeAsync`）で UI スレッドへ移す。
`Application.Current.Dispatcher` を用いれば、ViewModel からも UI スレッドの `Dispatcher` を取得できる。
これは単一 UI スレッド構成を前提とする。複数の UI スレッドを持つアプリでは、`Application.Current.Dispatcher` はメインスレッドを指し、バインド先の `CollectionView` を所有するとは限らないため、バインド先の `ItemsControl`(またはその `CollectionView`)に紐づく `Dispatcher` を取得して使う。

```csharp
private async Task LoadAsync(string path)
{
    var dispatcher = Application.Current.Dispatcher;
    await Task.Run(() =>
    {
        foreach (var line in File.ReadLines(path))
        {
            // Add を UI スレッド上で実行するため例外は起きない
            dispatcher.Invoke(() => Items.Add(line));
        }
    });
}
```

変更操作が UI スレッドで実行されるため、`CollectionView` のアフィニティ違反は発生しない。
ただし要素ごとに `Invoke` すると UI スレッドへの往復が多発するため、まとめて追加できる場合は 1 回の `Invoke` 内で複数要素を処理するのが適切である。
なお、UI スレッドの 1 回の処理（`Invoke` ではなく `DispatcherTimer` の `Tick` で測った）の中でも、50,000 件を 1 件ずつ `Add` すると、描画フレームの最長間隔は中央値で更新しないときの 5 倍を超えた。
`Reset` 通知 1 回にまとめると、中央値で 1 件ずつ `Add` の 3 分の 1 以下に抑えられた（後述の「実測: 一度に大量に届いたときの描画の止まり方」で扱う）。

### EnableCollectionSynchronization でロックを共有する

ロックオブジェクトを用意し、UI スレッド上で `EnableCollectionSynchronization` を呼んで WPF に登録する。
以降はアプリ側の変更も、その同じロックで保護する。

```csharp
private readonly object _lock = new();
public ObservableCollection<string> Items { get; } = new();

public ViewModel()
{
    // 呼び出しは UI スレッドで、かつコレクションを別スレッドで使う前に行う
    BindingOperations.EnableCollectionSynchronization(Items, _lock);
}

private async Task LoadAsync(string path)
{
    await Task.Run(() =>
    {
        foreach (var line in File.ReadLines(path))
        {
            lock (_lock)
            {
                Items.Add(line);
            }
        }
    });
}
```

`EnableCollectionSynchronization` を呼ぶと、`CollectionView` は登録されたロックを使ってコレクションへアクセスし、UI スレッド用の「シャドウコピー」を保持する。
変更通知は到着順にキューされ、UI スレッドが処理可能なときに反映される。
これによりバックグラウンドスレッドから直接 `Add` できる。
公式ドキュメントの要件どおり、呼び出しは UI スレッドで行い、コレクションを別スレッドで使い始めるときと、コントロールへ結び付けるときのうち、遅いほうより前に行う必要がある。

---

## 選択の分岐点

基本となる方式は上の 2 つで、派生と回避策を含めると 4 通りある。どれを使うかは更新の量と頻度で決まる。

**更新が散発的で件数が少ないなら `Dispatcher`。**
追加設定が要らず、既存コードの変更箇所も小さい。要素ごとに UI スレッドへ往復するコストは、件数が少なければ問題にならない。

**別スレッドで大量・高頻度に更新するなら `EnableCollectionSynchronization`。**
要素単位の同期 `Invoke` は、1 件ごとに UI スレッドでの実行を待つ。ロックを共有すれば、バックグラウンドから直接変更でき、その往復が発生しない。ただし、UI スレッドがロックを持っている間は、バックグラウンド側が待つ。
5,000 件を 1 件ずつ `Add` すると、`Dispatcher.Invoke` ではループに 992 ms かかった。
`EnableCollectionSynchronization` ではループが 6 ms で終わり、ビューが全件分の通知を受け取るまでで 64 ms だった。
ただし、ループのあと UI スレッドへ戻った時点でビューが受け取っていた通知は 746 件で、残りは後から UI スレッドで反映された。この値は `await` のあとに読んだもので、ループを抜けた瞬間の値ではない。その間にも UI スレッドは通知を処理できる。反映そのものは UI スレッドの仕事として残る。

{% include tables/articles/wpf-observablecollection-cross-thread-update/collection-cross-thread-bulk.ja.md %}

.NET 10 / Windows 11 で、仮想化した <code>ListBox</code> にバインドしたコレクションへ、<code>Task.Run</code> の中から 5,000 件を 1 件ずつ <code>Add</code> した結果。3 列目は、ループのあと UI スレッドへ戻った時点でビューが受け取っていた <code>CollectionChanged</code> の通知の数、右端の列は、<code>Task.Run</code> を呼ぶ直前（タスクが始まるまでの待ちを含む）から、ビューが 5,000 件分の通知を受け取るまでの時間である。
{: .table-caption}

**セマフォなど独自の同期機構が既にあるなら、コールバック版のオーバーロード。**
ロック以外の同期機構を WPF 側の待ちに使わせられる。実装は最も複雑になる。

**収集後に一括で反映できる処理なら、UI スレッドでまとめて反映する。**
そもそもスレッドをまたいだ変更を発生させない選択である。バックグラウンドで処理を進める利点は薄れるが、同期の設計を持ち込まずに済む。
ただし、50,000 件をまとめて反映しても、1 件ずつ `Add` すると描画が止まった。次の節で測っている。

| 方法 | メリット | デメリット | 適するケース |
| --- | --- | --- | --- |
| `Dispatcher.Invoke` / `InvokeAsync` | 追加設定が不要で単純。既存コードに適用しやすい | 同期の `Invoke` では要素ごとに UI スレッドでの実行を待つため、大量だと反映が遅い（`Invoke` で 50,000 件を測ると、中央値で `EnableCollectionSynchronization` の 10 倍以上） | 更新頻度・件数が少ない。散発的な追加・削除 |
| `EnableCollectionSynchronization`（単純ロック） | バックグラウンドから直接変更でき、変更通知は UI スレッドで非同期に反映される（アクセスは共有したロックを待つ） | ロックの一貫運用が必要。設計がやや複雑 | 大量・高頻度の更新を別スレッドで行う |
| `EnableCollectionSynchronization`（コールバック版） | セマフォ等、ロック以外の同期機構を使える | 実装が最も複雑 | 独自の同期機構が既にある構成 |
| UI スレッドでまとめて反映 | スレッド問題を回避できる。`Reset` 通知 1 回にまとめると、50,000 件でも描画の最長間隔は中央値で 1 件ずつ `Add` の 3 分の 1 以下だった | バックグラウンドの利点が薄れる。50,000 件を 1 件ずつ `Add` すると、反映の間は描画が止まった。空でないコレクションに `Reset` 通知で足すと、足した後に実体化したコンテナはすべて新しく生成され、足す前のインスタンスは使われなかった（仮想化した `ListBox` で測った範囲） | 収集後に一括反映できる処理 |

### 実測: 一度に大量に届いたときの描画の止まり方

一度に大量に届いたときに描画が止まるかを確かめるため、バックグラウンドで 50,000 件を一気に発生させ、反映の仕方ごとに描画フレームの最長間隔を測った。

{% include tables/articles/wpf-observablecollection-cross-thread-update/collection-cross-thread-stall.ja.md %}

.NET 10 / Windows 11 で、仮想化した <code>ListBox</code> にバインドしたコレクションへ、<code>Task.Run</code> の中から 50,000 件を一気に発生させた結果。方法を 1 回ずつ巡回し、暖機の 1 巡のあとに 5 巡測った（巡ごとに順番をずらし、各回の前に GC を済ませた）。中央値と各回の最小〜最大を示す。フレームの間隔は <code>CompositionTarget.Rendering</code> が呼ばれた時刻の差で、計測区間は発生の開始から、全件の反映の 100 ms 後と開始の 1,000 ms 後の遅いほうまで（基準は発生させずに同じ 1,000 ms を測った）。計測区間の長さは、反映にかかる時間に応じて方法ごとに異なる。「1 件ごとに Dispatcher.Invoke」と「EnableCollectionSynchronization + lock」の行では、生産側が UI スレッドでの実行やロックを待つので、発生そのものにも時間がかかる。キューの 2 行は、既定の <code>DispatcherTimer</code> で 100 ms ごとにキューを空にし、UI スレッドで反映した。要素はすべて同じ短い文字列で、ウィンドウは 240×160 である。「すべて反映されるまで」は、発生の開始からビューに 50,000 件が反映されるまでの時間で、キューの 2 行は最初のタイマーまでの最大 100 ms の待ちを含む。反映の完了は <code>Task.Delay(1)</code> ごとに UI スレッドで判定した。「タイマー 1 回で反映した最大件数」は、各回でタイマー 1 回に反映した件数の最大で、5 巡で同じ値なら 1 つ、異なれば範囲で示す。
{: .table-caption}

最も長く描画が止まったのは、キューにためて UI スレッドで 1 件ずつ `Add` した場合だった。
最長間隔の中央値は、更新しない基準の 5 倍を超えた。
5 巡のどの回でも、ほかの方法より長かった。
ほかの 3 方法の最長間隔は、5 巡のどの回も、1 件ずつ `Add` のどの回の半分にも届かなかった。

- **キューにためる方法は、1 件ずつ `Add` では最も長く止まり、`Reset` 通知 1 回にまとめて初めてほかの方法と同程度になった。** タイマーは 5 巡とも 1 回の処理で 50,000 件すべてを反映した。1 件ずつ `Add` すると、その 1 回の処理の中で 50,000 件分の通知を UI スレッドが続けて処理し、その間は描画できない。`Reset` 通知 1 回にまとめると、最長間隔は中央値で 1 件ずつ `Add` の 3 分の 1 以下になり、反映までの時間も最も短かった。
- **`EnableCollectionSynchronization` の最長間隔は、中央値で 1 件ずつ `Add` の 3 分の 1 以下だった。** WPF は別スレッドからの変更をいったん変更ログにため、UI スレッドで `ContextIdle` 優先度の処理として反映する。1 回の処理は一定の時間で打ち切られ、残りは `ContextIdle` の処理として出し直される（[`CollectionView` の `ProcessChangeLog`](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/CollectionView.cs)、[`DataBindEngine` の `Marshal`](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/DataBindEngine.cs)）。そのすき間に、優先度の高い描画が先に実行される。
- **`Dispatcher.Invoke` は描画を長くは止めなかったが、反映には中央値で `EnableCollectionSynchronization` の 10 倍以上の時間がかかった。** 1 件ごとに UI スレッドでの実行を待つため、バックグラウンド側が先へ進めない。

`Reset` 通知 1 回にまとめるには、`ObservableCollection<T>` を継承して、通知を出さずに要素を足すメソッドを用意する。
計測では、配列へ写す行を除いて同じクラスを使った（計測で渡したのはいずれも、対象とは別で、ほかのスレッドからも変更されないシーケンスなので、列挙の途中で変わることはない）。

```csharp
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

public sealed class RangeObservableCollection<T> : ObservableCollection<T>
{
    public void AddRange(IEnumerable<T> source)
    {
        CheckReentrancy();
        // 追加先と同じコレクションを渡された場合に備えて、先に配列へ写す。
        // ほかのスレッドが source を変える場合は、写す処理も source を変えるスレッドと同じロックで守る。
        T[] snapshot = source.ToArray();
        foreach (T item in snapshot)
        {
            Items.Add(item); // Items への追加は通知を出さない
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
```

`AddRange` は UI スレッドで呼ぶ。計測でも `DispatcherTimer` の `Tick` から呼んだ。
足す要素が無くても `Reset` を出すので、空のときは呼ばない（計測でも、キューが空なら呼んでいない）。
計測は、空のコレクションへ 50,000 件を 1 回で足した場合である。

空でないコレクションに `Reset` 通知で足したときの影響も測った。
1,000 件入った `ListBox` でインデックス 500 の項目（item 500）を選択してスクロールしたあと、末尾に 1,000 件を足した。

{% include tables/articles/wpf-observablecollection-cross-thread-update/collection-cross-thread-reset-effects.ja.md %}

.NET 10 / Windows 11 で、仮想化した <code>ListBox</code> に 1,000 件を並べ、インデックス 500 の項目を選択して <code>ScrollIntoView</code> したあと、UI スレッドで末尾に 1,000 件を足した結果。<code>VirtualizationMode</code> は既定の <code>Standard</code> と <code>Recycling</code> で測った。ウィンドウは 240×240 である。矢印の列は足す前と足した後の値で、縦のスクロール位置は既定の <code>ScrollUnit</code>（<code>Item</code>）なので項目単位である。「足す前に実体化していたインデックス」は、足す前に実体化していた各インデックスについて、足した後のコンテナが同じインスタンスだった数、別のインスタンスだった数、実体化されていなかった数である。「足した後に実体化していたコンテナ」は、足した後に実体化していた全コンテナを、足す前に生成済みだったもの（使い回し用に取っておかれたものを含む）と、足した後に生成したものに分けた数で、生成は <code>GetContainerForItemOverride</code> をオーバーライドして記録した。「選択した項目のコンテナに入れた Tag」は、足す前にインデックス 500 の <code>ListBoxItem</code> へ直接入れた値が、足した後のインデックス 500 のコンテナに残っていたかどうかである。「ビューへの通知の数」は、<code>ListBox.Items</code> が受け取った <code>CollectionChanged</code> の数である。各条件 1 回の計測である。
{: .table-caption}

`SelectedIndex`・`SelectedItem`・縦のスクロール位置は、どちらの足し方でも、どちらの仮想化モードでも保たれた。
一方、`Reset` 通知では、どちらの仮想化モードでも、足す前に実体化していたインデックスに同じインスタンスで残ったコンテナは無かった。
足した後に実体化していたコンテナは、どちらのモードでもすべて足した後に生成したもので、使い回しは無かった。
選択した項目のコンテナに直接入れた `Tag` は、足した後のコンテナには残らなかった。
表示中の項目の状態は、`Reset` 通知 1 回にまとめる前に、データ側（ViewModel）に持たせてバインドで戻すようにする。
この結果は、仮想化した `ListBox` に文字列を並べた場合のものである。

---

## ロックの共有・通知の原子性・登録と解除のスレッド・UI 要素・ワーカーの終了

- **アプリ側の全アクセスを同じロックで保護する:** `EnableCollectionSynchronization` に渡したロックは、WPF だけでなくアプリのすべての読み書きで使わなければならない。片方でもロックを外すと、`CollectionView` のアクセスと競合し得る。
- **変更と通知の原子性:** 変更（`Add` 等）とその `CollectionChanged` 通知が原子的である必要がある。`ObservableCollection<T>` は、すべての変更を同じ同期で保護していればこれを保証する。
- **登録のタイミングと解除:** `EnableCollectionSynchronization` と `DisableCollectionSynchronization` はいずれも UI スレッドで呼ぶ。複数の UI スレッドで同じコレクションを使う場合は、各 UI スレッドで個別に登録する。
- **UI 要素自体は依然 UI スレッド専有:** この解決策が緩めるのはバインド対象コレクションへのアクセスのみである。`DependencyObject`（コントロール等）を別スレッドから直接操作することは引き続き不可である。
- **`new Thread` で起こしたワーカーはプロセスを残す:** `Task.Run` と異なり既定でフォアグラウンドスレッドになるため、コレクションを更新し続けるワーカーを止め忘れると、ウィンドウを閉じてもプロセスが終了しない。切り分けと対処は[WPF でウィンドウを閉じてもプロセスが終了しない原因の切り分けと ShutdownMode・フォアグラウンドスレッドの扱い](/ja/articles/wpf-application-not-exiting-shutdownmode-threads/)で扱っている。

---

## 散発的なら Dispatcher、大量・高頻度なら EnableCollectionSynchronization

バインド中の `ObservableCollection<T>` を別スレッドから変更したときの例外は、コレクションではなく `CollectionView` のスレッドアフィニティに起因する。

分岐点は更新の量と頻度にある。散発的なら `Dispatcher` で UI スレッドへ寄せ、大量・高頻度なら `EnableCollectionSynchronization` でロックを共有する。
一度に大量に届いた分を UI スレッドでまとめて反映するなら、1 件ずつ `Add` せず `Reset` 通知 1 回にまとめる（空のコレクションへ 50,000 件を一度に足した計測では、描画の最長間隔が中央値で 1 件ずつ `Add` の 3 分の 1 以下になった）。
空でないコレクションに `Reset` 通知で足すと、仮想化した `ListBox` で測った範囲では、足した後のコンテナはすべて新しく生成され、足す前のインスタンスは使われなかったので、項目の状態はデータ側に持たせてバインドで戻す。
いずれの場合も、UI 要素そのものは UI スレッド専有のままである。緩めるのはコレクションアクセスに限る、という前提で設計する。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11（本文の実測結果はこの環境で取得した）
- 対象コントロール・機能: `ObservableCollection<T>`、`ItemsControl`（`ListBox`・`DataGrid`・`ListView` 等を含む）、`CollectionView`
  言語は C# / XAML で、本文のコード例は target-typed new（`= new();`、C# 9 以降）を用いており、C# 8 以前では `= new ObservableCollection<string>();` のように明示型で記述する。
- アーキテクチャ: MVVM・コードビハインドのいずれにも適用可能
- 計測の方法: 4 つの実測の表は、`tools/screenshot-capture` の `CollectionCrossThreadScene` で計測した。

---

<!-- 関連記事 -->
- [WPF ComboBox の ItemsSource バインドパターンと選択値の取得方法](/ja/articles/wpf-combobox-itemssource-patterns/)
- [WPF ListBox 仮想化環境での SelectedItems が消えたように見える問題とその解決法](/ja/articles/wpf-listbox-virtualization-selecteditems/)
- [WPF の BitmapImage で表示した画像ファイルが削除・上書きできなくなる問題の解決方法](/ja/articles/wpf-bitmapimage-file-lock-cacheoption/)
- [WPF のバインドで INotifyPropertyChanged の無いソースがメモリに残る仕組み](/ja/articles/wpf-memory-leak-binding-non-inpc-source/)
