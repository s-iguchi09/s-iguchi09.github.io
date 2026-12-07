---
layout: article-ja
title: "遅延評価を壊さない LINQ ポリフィルの設計原則 — Append・Prepend・TakeLast・SkipLast の実装"
seo_title: "遅延評価を壊さない LINQ ポリフィル — Append・Prepend・TakeLast・SkipLast"
date: 2026-07-10
category: C#
excerpt: "LINQ ポリフィル自作時の 3 つの設計原則（引数検証とイテレータの分離・バッファリングの最小化・条件付きコンパイルによる移行ガード）を、.NET Core 期に追加された Append・Prepend・TakeLast・SkipLast の実装を題材に解説する。"
image: /images/articles/linq-backport-netframework-to-net5/linq-append-prepend-takelast-skiplast.png
---

.NET Framework 4.8 には `TakeLast`・`SkipLast` が無く、最後の版である 4.8（2019 年）と 4.8.1（2022 年）にも新しい LINQ の演算子は加わっていないため、拡張メソッド（ポリフィル）で補うことになるが、標準 LINQ と同じ使用感を再現するにはシグネチャを揃えるだけでは足りない。
**ただし .NET Core で追加されたメソッドがすべて .NET Framework に無いわけではなく、実測すると `Append` と `Prepend` は .NET Framework 4.7.1 以降で使える。**
本記事は、.NET Core 1.0〜2.0 期に追加されたこの 4 メソッド（`Append`・`Prepend`・`TakeLast`・`SkipLast`）を実装し、遅延評価と例外の出る時点を本家と同じにしつつ、`TakeLast`・`SkipLast` が保持する要素を多くても `count` 個に抑え、フレームワークを更新したら本家の実装へ切り替わるようにするための設計上の判断を示す。
これらの設計上の判断は本記事の 4 メソッドに限らず、.NET 6 以降で追加されたメソッド群のバックポート（文末の関連記事）にも共通して適用できる。
対象は .NET Framework 4.8 で、SDK の暗黙のシンボル定義が有効なまま .NET 5 以降へ移行すると、コードを書き換えずに本家の実装へ切り替わる。

---

## 課題: .NET Core 期に追加された 4 つの演算子と、.NET Framework での有無

.NET Framework 4.8 から .NET 5 に至る期間（.NET Core 2.0〜3.1）の LINQ は、内部実装の書き直しによる性能改善が中心で、メソッドの大量追加は行われていない。
この期間に追加されたメソッドには `ToHashSet`（.NET Core 2.0）なども含まれるが、本記事で題材として扱うのは以下の 4 つである。

| メソッド名 | 追加されたバージョン | 概要 |
| --- | --- | --- |
| `Append<T>` | .NET Core 1.0 / .NET Standard 1.6 | シーケンスの末尾に要素を 1 つ追加する |
| `Prepend<T>` | .NET Core 1.0 / .NET Standard 1.6 | シーケンスの先頭に要素を 1 つ追加する |
| `TakeLast<T>` | .NET Core 2.0 / .NET Standard 2.1 | シーケンスの末尾から指定数の要素を取得する |
| `SkipLast<T>` | .NET Core 2.0 / .NET Standard 2.1 | シーケンスの末尾から指定数の要素を除外する |

これら 4 つが .NET Framework 側の BCL に存在するかを、ターゲットフレームワークを変えて実際にコンパイルして調べた結果が次の表である。

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-bcl-availability.ja.md %}

ポリフィルを足さずに各メソッドを呼ぶコードをコンパイルし、通ったかどうかを記録した結果。
「使える」はその TFM の BCL にメソッドが存在することを示す。
.NET SDK 10.0.402 で測定した。
{: .table-caption}

**`Append` と `Prepend` は .NET Framework 4.7.1 以降で使える。** [`Enumerable.Append`](https://learn.microsoft.com/dotnet/api/system.linq.enumerable.append) の「適用対象」には .NET Framework 4.7.1 以降が挙がっており、この版からフレームワーク自身に含まれている。
したがって、4.8 を対象にしながらこの 2 つをポリフィルとして無条件に定義すると、BCL 側の定義と衝突して `CS0121`（あいまいな呼び出し）でコンパイルできない。
後述の実装コードでは、この 2 つを `#if !NET471_OR_GREATER` で追加ガードしている。

**ただし、このガードは SDK による暗黙定義が効いている場合しか働かない。** `NET471_OR_GREATER` は SDK 形式のプロジェクトで `TargetFramework` から暗黙に定義されるシンボルであり、
`TargetFrameworkVersion` で対象を指定する従来形式のプロジェクトでは定義されない。同じソースを構成を変えてビルドして確かめた結果が次の表である。

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-project-format.ja.md %}

ポリフィルを記事と同じく <code>namespace System.Linq</code> に置き、<code>Append</code> を呼ぶコードを 4 通りの構成でビルドした結果。「シンボル」の列はビルドの成否からの推定ではなく、ソースに置いた <code>#warning</code> がどちらの分岐から出たかで判定している。
{: .table-caption}

従来形式では `NET471_OR_GREATER` が定義されず、ガードが常に成立してポリフィルが取り込まれ、BCL 側の `Append` と衝突して `CS0121` になる。
2 行目のとおり、SDK 形式であっても `DisableImplicitFrameworkDefines` を立てて暗黙定義を切れば同じ結果になる。
このシンボルはプロジェクト形式そのものではなく、SDK による暗黙定義に依存している。

**従来形式のプロジェクトで使う場合は、シンボルを自分で定義する必要がある。**

```xml
<PropertyGroup>
  <DefineConstants>$(DefineConstants);NET471_OR_GREATER</DefineConstants>
</PropertyGroup>
```

表の 4 行目がこの指定を加えた場合で、SDK 形式と同じ結果になっている。

ただし、この指定は対象が .NET Framework 4.7.1 以降である場合に限る。
4.7 以前を対象にしたプロジェクトで定義すると、BCL に `Append` / `Prepend` が無いのにポリフィルの側が無効化され、今度は呼び出し先が見つからずコンパイルできない。

一方、`TakeLast` と `SkipLast` は .NET Framework のどのバージョンにも存在しない。ポリフィルが要るのはこちらである。
これらが無いと、`TakeLast` の代わりに `Count` を先に数えて `Skip` したりする回避コードを書き続けることになる。
意図が読み取りにくく、不要な割り当てや二重列挙の温床になる。

なお、`Chunk` や `MaxBy` などのメソッド群が追加されたのは .NET 6 からであり、この時点では存在しない。
それらの実装は[別記事](/ja/articles/linq-backport-netframework-to-net6/)で扱う。

<figure class="article-figure">
  <img src="/images/articles/linq-backport-netframework-to-net5/linq-append-prepend-takelast-skiplast.png" alt="4 つのメソッドを同じ入力に適用した結果。Append は末尾に 6 が加わり、Prepend は先頭に 0 が加わり、TakeLast(2) は 4 と 5、SkipLast(2) は 1 から 3 になっている。" width="386" height="218" loading="lazy">
  <figcaption>同じ入力 <code>1..5</code> に対して 4 つのメソッドを実際に評価した結果。末尾側を扱う <code>TakeLast</code> / <code>SkipLast</code> は、要素を 1 つ足すだけの <code>Append</code> / <code>Prepend</code> と違い、末尾を知るために列挙の進み方まで考える必要がある。</figcaption>
</figure>

---

## 実装コード

自作の拡張メソッドは、あえて本家と同じ `System.Linq` 名前空間に定義する。
既存のソースファイルには `using System.Linq;` がすでに書かれているため、独自名前空間を追加で `using` する必要がなく、コードを 1 行も書き換えずに不足メソッドが使えるようになる。

この配置は「将来フレームワークを更新したとき、呼び出し側を修正せずに本家実装へ切り替える」という後述の移行ガード（設計原則 3）とセットで機能する。
ポリフィルだけを置いた独自名前空間にした場合、移行してポリフィルが除かれるとその名前空間も無くなるので、その名前空間の `using` をすべて洗い出して削除する作業が発生し（残すと、名前空間を解決できずにコンパイルエラーになる）、透過的な切り替えが成立しない。

以下は 4 メソッドを .NET Framework 環境でも同一の使用感で利用できるようにするポリフィルの全体である。
`LinqExtensions.Net5.cs` などの名前でプロジェクトにそのままコピーして利用できる。ただし、対象が .NET Framework だけのプロジェクトを前提にしており、`#if` の条件もその場合に合わせてある。

```csharp
using System;
using System.Collections.Generic;

#if !NETCOREAPP // .NET Core / .NET 5 以降ではない環境（.NET Framework など）のみ有効化

namespace System.Linq
{
    /// <summary>
    /// .NET Framework 環境に .NET 5 相当の LINQ メソッドをバックポートする拡張クラス
    /// </summary>
    public static partial class LinqExtensions
    {
        // Append と Prepend は .NET Framework 4.7.1 以降の BCL に存在する。
        // 無条件に定義すると CS0121（あいまいな呼び出し）になるため、さらにガードする。
#if !NET471_OR_GREATER

        // ==========================================
        // 1. Append
        // ==========================================
        public static IEnumerable<TSource> Append<TSource>(this IEnumerable<TSource> source, TSource element)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return AppendIterator(source, element);
        }

        private static IEnumerable<TSource> AppendIterator<TSource>(IEnumerable<TSource> source, TSource element)
        {
            foreach (var item in source)
            {
                yield return item;
            }
            yield return element;
        }

        // ==========================================
        // 2. Prepend
        // ==========================================
        public static IEnumerable<TSource> Prepend<TSource>(this IEnumerable<TSource> source, TSource element)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return PrependIterator(source, element);
        }

        private static IEnumerable<TSource> PrependIterator<TSource>(IEnumerable<TSource> source, TSource element)
        {
            yield return element;
            foreach (var item in source)
            {
                yield return item;
            }
        }

#endif

        // ==========================================
        // 3. TakeLast
        // ==========================================
        public static IEnumerable<TSource> TakeLast<TSource>(this IEnumerable<TSource> source, int count)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (count <= 0) return Enumerable.Empty<TSource>();

            return TakeLastIterator(source, count);
        }

        private static IEnumerable<TSource> TakeLastIterator<TSource>(IEnumerable<TSource> source, int count)
        {
            var queue = new Queue<TSource>();
            foreach (var item in source)
            {
                if (queue.Count == count)
                {
                    queue.Dequeue();
                }
                queue.Enqueue(item);
            }

            foreach (var item in queue)
            {
                yield return item;
            }
        }

        // ==========================================
        // 4. SkipLast
        // ==========================================
        public static IEnumerable<TSource> SkipLast<TSource>(this IEnumerable<TSource> source, int count)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            // 空でない配列に対する本家と同じく、0 でも新しいイテレーターを返す。元のコレクションそのものを返すと、
            // 呼び出し側がキャストして元のコレクションを書き換えられてしまう。
            if (count <= 0) return source.Skip(0);

            return SkipLastIterator(source, count);
        }

        private static IEnumerable<TSource> SkipLastIterator<TSource>(IEnumerable<TSource> source, int count)
        {
            var queue = new Queue<TSource>();
            foreach (var item in source)
            {
                if (queue.Count == count)
                {
                    yield return queue.Dequeue();
                }
                queue.Enqueue(item);
            }
        }
    }
}

#endif
```

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-polyfill-parity.ja.md %}

<code>1..5</code> に 4 メソッドを、空の並びに <code>TakeLast</code> を適用し、<code>net48</code>（<code>TakeLast</code> / <code>SkipLast</code> はポリフィル、<code>Append</code> / <code>Prepend</code> は BCL 版）と <code>net10.0</code> の組み込みの結果を同じドライバーで並べた。
<code>SkipLast(0)</code> が元の並びそのもの（同じインスタンス）を返すかも比べている。
<code>0</code>・要素数（5）を超える <code>10</code>・負数の指定も含めて一致している。
最終行は、<code>&#123; 1, 2, 3 &#125;</code> の <code>TakeLast(2)</code> で 1 件目を読んだ後に配列の末尾を <code>9</code> に書き換えた場合で、この行だけ結果が異なる。
.NET SDK 10.0.402 で測定した。
{: .table-caption}

列挙の途中でソースを書き換えた最終行を除き、境界値を含めて一致することが、この表の要点である。
`TakeLast(-1)` が空を返し、`SkipLast(-1)` が全件を返すといった挙動は、シグネチャを揃えるだけでは自動的には揃わない。

すべてのメソッドが「引数検証を行う public メソッド」と「`yield return` を含む private イテレータ」の 2 段構えになっている点、および `TakeLast` / `SkipLast` が `Queue<T>` を使っている点が、以降で説明する設計原則の実体である。

---

## 設計原則 1: 引数検証とイテレータの分離

public メソッドと private な `~Iterator` メソッドは、1 つにまとめたほうが一見シンプルである。
それでも分離するのは、C# の遅延評価（Lazy Evaluation）に関わる例外発生タイミングの問題があるためである。

### `yield return` が持つ特殊な性質

`yield return`（イテレータブロック）を使用したメソッドは、**呼び出された瞬間には内部のコードが 1 行も実行されない**。
実際にデータが必要になり、`foreach` で反復されたり `.ToList()` が呼ばれたりした瞬間に初めて動き出す。

引数チェックとループ処理を 1 つのメソッドにまとめた場合、以下の問題が発生する。

```csharp
// 悪い設計の例（1 つにまとめた場合）
public static IEnumerable<TSource> Append<TSource>(this IEnumerable<TSource> source, TSource element)
{
    if (source == null) throw new ArgumentNullException(nameof(source)); // ①

    foreach (var item in source)
    {
        yield return item;
    }
    yield return element;
}
```

この実装に `null` を渡して呼び出した場合の挙動は次のようになる。

```csharp
IEnumerable<int> numbers = null;

var result = numbers.Append(5); // ここではエラーが起きない

Console.WriteLine("後続のロジックが走る...");

foreach (var item in result) // ここで初めて ArgumentNullException が発生する
{
}
```

メソッドを呼び出した時点では ① の null チェックすら実行されない。
そして遥か後方で `foreach` が実行された瞬間にクラッシュする。
バグの原因（null を渡した操作）は数行前、あるいは別クラスにあるのに、無関係に見える `foreach` の位置で例外が起きるため、原因究明が難しくなる。

### 分離による即時検証

`yield return` を使わない通常のメソッドは、呼び出された瞬間に実行される。
そこで引数チェックだけを通常メソッドに置き、チェック通過後にイテレータメソッドを呼び出す構成にすると、遅延評価のメリットを維持しつつ、例外を発生源の直近で検知できる。
この 2 段構えは標準 LINQ の内部実装でも一貫して採用されているパターンであり、ポリフィルが本家と同じ例外タイミングを再現するための必須条件である。

---

## 設計原則 2: バッファリングの最小化

4 メソッドはいずれも `IEnumerable<T>` を入力とするため、「シーケンスの長さは最後まで列挙しないとわからない」という制約の下でアルゴリズムを選ぶ必要がある。
その戦略は 2 種類に分かれる。

### パススルー型: Append・Prepend

`Append` は元のデータをそのまま通過させ、尽きたところで末尾要素を 1 つ流す。

```csharp
foreach (var item in source)
{
    yield return item; // 元のデータをそのまま通過させる
}
yield return element; // 元データが尽きたら末尾に追加する
```

`Prepend` はその逆で、先頭要素を流してから元データを追いかける。

```csharp
yield return element; // 最初に追加したい要素を流す

foreach (var item in source)
{
    yield return item; // その後、元のデータを追いかける
}
```

どちらも要素をどこにも保存しないため、空間計算量は O(1) である。
`Concat(new[] { element })` のように要素 1 つのために配列を確保する回避コードと違い、要素 1 つ分の配列割り当ては発生しない（遅延列挙のためのイテレータオブジェクト自体は生成される）。

```csharp
var appended = new[] { 1, 2, 3 }.Append(4);   // 1, 2, 3, 4
var prepended = new[] { 1, 2, 3 }.Prepend(0); // 0, 1, 2, 3
```

### スライディングウィンドウ型: TakeLast・SkipLast

「末尾から N 個」を扱う 2 メソッドは、パススルーでは実装できない。
現在の要素が末尾から N 個以内かどうかは、後続の要素が来るまで確定しないためである。
そこで、直近 `count` 個だけを保持する `Queue<T>` のスライディングウィンドウを使う。

`TakeLast` は、満杯になったら古いものを捨てながらキューを更新し、元データが尽きた時点でキューに残った「最後の N 個」を出力する。

```csharp
var queue = new Queue<TSource>();

foreach (var item in source)
{
    if (queue.Count == count)
    {
        queue.Dequeue(); // 最も古いデータを押し出す
    }
    queue.Enqueue(item);
}

foreach (var item in queue)
{
    yield return item; // 残っているのが「最後の N 個」
}
```

`SkipLast` は同じウィンドウを逆向きに使う。
キューが満杯の状態で次の要素が来たとき、押し出される先頭要素は「末尾から N 個以内ではない」ことが確定しているので、そのタイミングで出力する。

```csharp
var queue = new Queue<TSource>();

foreach (var item in source)
{
    if (queue.Count == count)
    {
        yield return queue.Dequeue(); // 末尾 N 個以内でないことが確定した要素を流す
    }
    queue.Enqueue(item);
}
// ループ終了時にキューへ残った「最後の N 個」は出力されずに終わる（= スキップ）
```

出力が常に `count` 個分遅れて進む点が要点である。
元データの総数に関係なく、保持するのは多くても `count` 個なので、空間計算量は O(count) に抑えられる。
キューは初期容量を指定せずに作る。
`Count()` を先に数えてから `Skip` / `Take` する回避コードのような二重列挙も発生しない。

```csharp
var taken = new[] { 1, 2, 3, 4, 5 }.TakeLast(3);  // 3, 4, 5
var skipped = new[] { 1, 2, 3, 4, 5 }.SkipLast(2); // 1, 2, 3
```

---

## 設計原則 3: 条件付きコンパイルによる移行ガード

`System.Linq` 名前空間に自作メソッドを置いたままプロジェクトを .NET 5 以降へアップグレードすると、本家の同名メソッドと衝突して「曖昧な呼び出しです（CS0121）」のコンパイルエラーが発生する。
これを防ぐのが、ファイル全体を包む条件付きコンパイルである。

```csharp
#if !NETCOREAPP
namespace System.Linq
{
    // 拡張メソッドの実装...
}
#endif
```

`NETCOREAPP` シンボルは、SDK 形式のプロジェクトで .NET Core と .NET 5 以降を対象にビルドするとき、SDK が暗黙に定義する（[プリプロセッサ シンボル](https://learn.microsoft.com/dotnet/standard/frameworks#preprocessor-symbols)）。
`NET471_OR_GREATER` と同じく、`DisableImplicitFrameworkDefines` で暗黙定義を切ると定義されず、移行後もポリフィルが残る。
移行先の `net10.0` で、ポリフィルの置き場所・その `using` の有無・暗黙定義の有無を変えてビルドした結果が次の表である。

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-migration.ja.md %}

ポリフィル（<code>TakeLast</code>）を <code>#if !NETCOREAPP</code> で包み、置く名前空間・その <code>using</code> の有無・<code>DisableImplicitFrameworkDefines</code> の有無を変えた 5 つの構成を、<code>net10.0</code> でビルドした結果。
「シンボル」の列は、ソースに置いた <code>#warning</code> がどちらの分岐から出たかで判定した。
.NET SDK 10.0.402 で測定した。
{: .table-caption}

暗黙定義を切ると、`System.Linq` に置いたポリフィルが本家と衝突して `CS0121` になる（2 行目）。
独自名前空間に置いた場合は、その `using` を残すと、単一階層なら `CS0246`、親の名前空間が残る入れ子なら `CS0234` になる（3・4 行目）。

| ビルド環境 | `#if !NETCOREAPP` の結果 | 動作 |
| --- | --- | --- |
| .NET Framework | 条件成立 | ポリフィルがコンパイルされ、不足が補われる |
| .NET 5 / .NET 6 以降 | 条件不成立 | ファイルの中身は空として扱われ、本家 LINQ が使われる |

暗黙定義が有効なら、フレームワークを更新した際、ファイルの削除もコードの修正も行うことなく、自動的に本家実装へ切り替わる。
これが、`実装コード` の冒頭で述べた `System.Linq` 名前空間への配置と対になる移行ガードである。

なお、`!NETCOREAPP` が使えるのは「バックポート対象が .NET Core 1.0〜2.0 で追加されたメソッド」だからである。
.NET 6 以降で追加されたメソッドをこの条件でガードすると、.NET 5 環境でポリフィルが無効化されてコンパイルエラーになる。
バージョン別シンボル（`NET6_0_OR_GREATER` など）の使い分けは[.NET 6 メソッドのバックポート記事](/ja/articles/linq-backport-netframework-to-net6/)で詳しく扱う。

---

## ポリフィルと本家の違いと、使い方の制約

- **`TakeLast` / `SkipLast` が保持する要素は最大で `count` 個**: スライディングウィンドウが保持する要素は、`count` 個と元データの件数のうち少ないほうまでである。元データが長く `count` も大きいと、その分のメモリを使う。全件保持が前提になるような使い方では効果がない。
- **`count <= 0` の扱い**: `TakeLast` は空シーケンスを、`SkipLast` はすべての要素を返す。例外にはならず、本家 .NET の挙動と一致する。空でない配列に対しては、`SkipLast(0)` は本家と同じく元のオブジェクトではなく新しいイテレーターを返す（表の「SkipLast(0) が元のシーケンスそのものか」の行。5 要素の配列で計測）。空のシーケンスについては、この点を測っていない。
- **列挙のたびに再実行される**: 4 メソッドとも遅延評価であるため、同じクエリを複数回列挙するとソースの走査も毎回やり直される。結果を再利用する場合は `.ToList()` などで実体化する。
- **性能の最適化は本家より簡素である**: 本家 .NET の実装はソースが `IList<T>` の場合の特殊化などを持つが、本ポリフィルは汎用実装のみである。
  コレクション型によっては本家より遅くなる余地がある。
  返す結果は、突き合わせの表の最終行を除いて一致した。
  ただし、列挙の途中でソースを書き換えると結果が異なる。
  `{ 1, 2, 3 }` の配列の `TakeLast(2)` で 1 件目を読んだ後に末尾を `9` にすると、本家は次の要素を取得するときに配列から読むので `2, 9` を、ポリフィルは先に読み終えた `2, 3` を返した。

---

## 3 原則の整理と、ポリフィルを自作する条件

`Append`・`Prepend`・`TakeLast`・`SkipLast` の 4 メソッドを題材に、LINQ ポリフィルの 3 つの設計原則を解説した。

| 設計原則 | 目的 |
| --- | --- |
| 引数検証とイテレータの分離 | 遅延評価を保ちつつ、例外を呼び出し時点で発生させる |
| バッファリングの最小化 | パススルー型は O(1)、末尾基準の操作は O(count) に抑える |
| 条件付きコンパイルによる移行ガード | フレームワーク更新時にコード無修正で本家へ切り替える |

| メソッド | 空間計算量 | アルゴリズム |
| --- | --- | --- |
| `Append` / `Prepend` | O(1) | パススルー |
| `TakeLast` / `SkipLast` | O(count) | `Queue<T>` によるスライディングウィンドウ |

バックポート対象がこの 4 メソッドに限られるなら、外部ライブラリを導入するより本記事のポリフィルのほうが依存を増やさずに済む。
.NET 6 以降で追加されたメソッドも必要な場合は、同じ原則の上にバージョン別のガードを重ねていく（関連記事参照）。

---

## 検証した環境

- 検証環境: .NET 10 / Windows 11（.NET SDK 10.0.402）
- 対象コントロール・機能: LINQ の 4 メソッド（`Append` / `Prepend` / `TakeLast` / `SkipLast`）
- 計測の方法: BCL にあるかの表、プロジェクト形式の表、ポリフィルと本家の突き合わせの表、移行先でのビルドの表、図は `tools/screenshot-capture` の `LinqBackportNet5Scene` で取得した。
  `net48` でビルドした結果（`TakeLast` / `SkipLast` はポリフィル、`Append` / `Prepend` は .NET Framework 4.7.1 以降にある BCL 版）を、`net10.0` の本家と同じ入力で突き合わせた。
  `TakeLast` / `SkipLast` は件数指定の端の扱いを自作の実装で誤りやすいため、0・要素数（5）を超える件数（10）・負数を重点的に比べている。
  あわせて、4 メソッドがそれぞれどのターゲット（`net46`・`net47`・`net471`・`net48`・`net10.0`）の BCL にあるかと、プロジェクト形式（`net48` の SDK 形式と従来形式の `v4.8`）によるシンボル定義の違いも、実際にビルドして調べた。
  従来形式の構成は、`dotnet build` ではなく Visual Studio に付属する MSBuild でビルドした。
  移行先でのビルドの表は、`net10.0` を対象に、ポリフィルの置き場所・その `using` の有無・`DisableImplicitFrameworkDefines` の有無を変えた構成を `dotnet build` でビルドした。

---

## 関連記事

- [GroupBy と全件ソートによる回避コードをなくす — Chunk・MaxBy・MinBy・DistinctBy の実装](/ja/articles/linq-backport-netframework-to-net6/)
- [委譲だけで作る Order・OrderDescending — IOrderedEnumerable 互換の最小ポリフィル](/ja/articles/linq-backport-netframework-to-net7/)
- [セレクタなし ToDictionary の実現 — オーバーロード解決と notnull 制約の設計](/ja/articles/linq-backport-netframework-to-net8/)
- [GroupBy を経由しないキー集計 — CountBy・AggregateBy・Index の辞書ベース実装](/ja/articles/linq-backport-netframework-to-net9/)
- [SQL の外部結合を LINQ で表現する — LeftJoin・RightJoin・Shuffle の実装](/ja/articles/linq-backport-netframework-to-net10/)
