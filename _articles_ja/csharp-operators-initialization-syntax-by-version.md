---
layout: article-ja
title: "C# バージョン別 演算子と初期化構文シンタックスシュガー一覧"
seo_title: "C# の ??=・init・required を .NET Framework で使う：LangVersion と不足する型"
date: 2026-06-22
image: /images/articles/csharp-operators-initialization-syntax-by-version/csharp-net-framework-matrix.svg
category: C#
excerpt: ".NET Framework では ??= が CS8370、init が CS0518 になる。C# 8〜12 の演算子と初期化構文を net48 へ実際にコンパイルし、LangVersion を上げれば使えるものと、BCL の型を自前で補うものに分け、補い方も示す。"
---

本記事では、.NET Framework をターゲットにしたプロジェクトで `??=` や `init` がコンパイルエラーになる問題を扱う。
C# 8.0〜12 で追加された演算子と初期化の糖衣構文（シンタックスシュガー）を `net48` へ実際にコンパイルし、`LangVersion` を上げるだけで使えるものと、BCL の型を自前で補う必要があるものに分ける。
`??`、`?.`、`nameof`、`is` パターンといった C# 7.3 までの構文は、.NET Framework の既定の言語バージョン（C# 7.3）の範囲内のため、対象から外している。

---

## 問題

.NET Framework をターゲットにしたプロジェクトで `??=`（ヌル合体割り当て演算子）を次のように書くと、コンパイルエラーになる。

```csharp
private List<int> _numbers;

public void AddNumber(int val)
{
    _numbers ??= new List<int>(); // net48 の既定（C# 7.3）では CS8370
    _numbers.Add(val);
}
```

`net48` を対象にビルドすると、次のエラーが出る。

```text
error CS8370: 機能 '合体代入' は C# 7.3 では使用できません。8.0 以上の言語バージョンをお使いください。
```

エラーの指示どおり `LangVersion` を上げると `??=` は通る。
ところが同じプロジェクトで `init` アクセサを書くと、`LangVersion` を `latest` にしていても別のエラーになる。

```csharp
public class B { public string Name { get; init; } }
```

このクラスをビルドすると、次のエラーが出る。

```text
error CS0518: 定義済みの型 'System.Runtime.CompilerServices.IsExternalInit' は定義、またはインポートされていません
```

どちらも .NET SDK 10.0.402 で `net48` を対象にビルドしたときの出力である。

1 つ目は、`??=` が C# 8.0 の構文なのに、プロジェクトが C# 7.3 としてコンパイルされているために起きる。
2 つ目は言語のバージョンではなく、.NET Framework に無い型をコンパイラが求めているために起きる。
どの構文がどちらに当たるかは、構文の見た目からは分からない。

---

## 原因・背景

C# の言語バージョンはターゲットフレームワークとは独立しており、利用可否は主に (1) コンパイラ／`LangVersion` と、(2) 機能が要求するランタイム側の型・API の有無で決まる。
そのため .NET Framework をターゲットとしていても、`LangVersion` を 8.0 以上に設定すれば `??=` や `!` のような言語機能は使用できる。コンパイラを新しくするだけでは、.NET Framework の既定の C# 7.3 のままである（†1 を参照）。

以下に、本記事で取り上げる演算子・構文と導入された C# バージョンの対応表を示す。
導入時期を時系列で見ると次のようになる。
図には比較のため C# 7.3 以前の構文も入れているが、本記事で実測した対象は C# 8.0 以降である。

<figure class="article-figure article-figure--wide">
  <img src="/images/articles/csharp-operators-initialization-syntax-by-version/csharp-operator-timeline.svg" alt="C# 1.0 から 12.0 までの時系列に、各バージョンで追加された演算子と構文を配置した図。^ と ..、init、with、required が BCL 側の型や属性を必要とすることが色分けされている。" width="900" height="300" loading="lazy">
  <figcaption>各構文が追加された C# のバージョン。枠が色付きのものは <code>LangVersion</code> を上げるだけでは足りず、BCL 側の型や属性を必要とする。<code>??=</code> は C# 8.0 の位置にある。色分けは次節のコンパイル結果に対応する。</figcaption>
</figure>

| 演算子 / 構文 | C# バージョン | .NET バージョン | .NET Framework 対応 |
| --- | --- | --- | --- |
| `??=`（ヌル合体割り当て） | C# 8.0 | .NET Core 3.0 / .NET 5 | ✅ 言語機能のみ（†1） |
| `!`（null 免除） | C# 8.0 | .NET Core 3.0 / .NET 5 | ✅ 言語機能のみ（†1） |
| `^`（末尾インデックス） | C# 8.0 | .NET Core 3.0 / .NET 5 | ⚠️ BCL 型が必要（†2） |
| `..`（範囲） | C# 8.0 | .NET Core 3.0 / .NET 5 | ⚠️ BCL 型が必要（†2） |
| `init` アクセサ | C# 9.0 | .NET 5 | ⚠️ BCL 型が必要（†3） |
| `with`（record クラス） | C# 9.0 | .NET 5 | ⚠️ BCL 型が必要（†3） |
| `with`（可変な struct / 位置指定の record struct） | C# 10.0 | .NET 6 | ✅ 言語機能のみ（†1・†5） |
| Target-typed `new` | C# 9.0 | .NET 5 | ✅ 言語機能のみ（†1） |
| `required` プロパティ | C# 11.0 | .NET 7 | ⚠️ BCL 属性が必要（†4） |
| コレクション式 | C# 12.0 | .NET 8 | ✅ 配列と `List<T>` は言語機能のみ（†1）。Span 系は `System.Memory` が必要 |
| プライマリコンストラクタ | C# 12.0 | .NET 8 | ✅ 言語機能のみ（†1） |

- **†1**: 純粋な言語機能。`LangVersion` を対応する C# バージョンに設定すれば .NET Framework 上でも使用できる。**SDK や Visual Studio を更新するだけでは足りない。** .NET Framework をターゲットにしたプロジェクトの既定は C# 7.3 のままであり、更新によって自動的に上がることはない（`.csproj` の `LangVersion` を明示する）。
- **†2**: `System.Index` / `System.Range`（.NET Core 3.0+ で追加された BCL 型）が必要。配列のスライス `a[1..3]` はさらに `System.Runtime.CompilerServices.RuntimeHelpers.GetSubArray` を要求する。
- **†3**: `System.Runtime.CompilerServices.IsExternalInit`（.NET 5+ で追加された BCL 型）が必要。`with` 式が要求するかどうかは**対象の型が `init` アクセサを持つか**で決まる。`record` クラスと `readonly record struct` は `init` を生成するため必要になる。一方、可変な `struct` と positional の `record struct` は `init` を生成しないため不要である。
- **†4**: `init` と併用する場合は `RequiredMemberAttribute` に加えて `CompilerFeatureRequiredAttribute` と `IsExternalInit`（いずれも `System.Runtime.CompilerServices`）が必要。`set` と併用する場合は `IsExternalInit` が不要で、前の 2 つだけでよい。`record` に持たせる場合と、`[SetsRequiredMembers]` を付けたコンストラクターで設定する場合は、さらに `System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute` も要る。
- **†5**: 可変な `struct` と positional の `record struct` は `init` を生成しないため `IsExternalInit` を要さない。ただし `with` 自体が C# 10.0 以降であり、`LangVersion` を 9.0 に留めると `CS8773` になる。

**`init` を †1（言語機能のみ）に分類している解説は誤りである。**
`init` アクセサを持つ型に対する `with` 式も同じ制約を受ける。`IsExternalInit` が存在しない .NET Framework では `LangVersion` を上げてもコンパイルできない。
次節に、この分類を実際のコンパイル結果で示す。

### .NET Framework 4.8 に対するコンパイル結果

各構文を `net48` へ `LangVersion=latest` でコンパイルした結果が次の表である。
不足する型を自前定義した場合に通るようになるかも、同じ手順で確かめている。

{% include tables/articles/csharp-operators-initialization-syntax-by-version/csharp-net-framework-matrix.ja.md %}

.NET SDK 10.0.302 で <code>net48</code> を対象に <code>LangVersion=latest</code> でコンパイルした結果。「不足する型」はコンパイラが不足を報告した型で、複数ある場合は先頭 1 件と残りの件数を示す。「ポリフィルを足すと」はその型を自前定義したうえで再コンパイルした結果である。
{: .table-caption}

読み取れることは 4 点ある。

**1. `??=` や `!` は `LangVersion` を上げるだけで .NET Framework でも使える。**
Target-typed `new`、プライマリコンストラクタ、配列や `List<T>` を作るコレクション式も同様である。
これらは記事冒頭の問題（`??=` が使えない）に対して、`LangVersion` の引き上げだけで解決できることを意味する。

**2. `init` と、`init` を持つ型への `with` は `LangVersion` を上げても通らない。**
`System.Runtime.CompilerServices.IsExternalInit` が .NET Framework に存在しないためである。
ここで分かれ目になるのは `with` という構文ではなく、**対象の型が `init` アクセサを持つかどうか**である。
表のとおり、可変な `struct` と positional の `record struct` への `with` は `net48` でもそのまま通る。これらは `init` ではなく通常のセッターを生成するためである。
一方、`record` クラスと `readonly record struct` は `init` を生成するため `IsExternalInit` を要する。

**3. `required` が要求する型は、`init` と併用するかで変わる。**
`required` は `init` とも `set` とも組み合わせて宣言できる。
`init` と併用した場合は `RequiredMemberAttribute`・`CompilerFeatureRequiredAttribute`・`IsExternalInit` の 3 つが必要になる。
`set` と併用した場合に必要なのは前の 2 つだけで、`IsExternalInit` は要らない（表の 2 行を見比べると、不足する型の数が違う）。
いずれの場合も `RequiredMemberAttribute` だけを自前定義しても解決しない。

**`record` に `required` を持たせる場合は、これらに加えて `System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute` が要る。**
コンパイラが生成するコピーコンストラクターにこの属性を付けるためであり、3 つだけでは `CS0656` になる。
`[SetsRequiredMembers]` を明示的に付けたコンストラクターで `required` メンバーを設定する場合も同じである。表の該当する 4 行がその実測にあたる。

**4. `with` が使える C# のバージョンは、対象の型の形で違う。**
`record` クラスは C# 9.0 から使えるが、`struct` と `record struct` は C# 10.0 からである。
`LangVersion` を 9.0 に設定して `struct` へ `with` を書くと `CS8773` になる。

構文ごとに、通る最小の `LangVersion` を求めた結果が次の表である。

{% include tables/articles/csharp-operators-initialization-syntax-by-version/csharp-langversion-matrix.ja.md %}

.NET SDK 10.0.302 で <code>net48</code> を対象に、<code>LangVersion</code> を 7.3 から順に上げながらコンパイルし、最初に通った値を記録した結果。BCL 型が要る構文にはポリフィルを適用したうえで測っている。
{: .table-caption}

**`LangVersion` を指定しない列がすべて NG である点に注意する。** .NET Framework をターゲットにしたプロジェクトの既定は C# 7.3 のままであり、SDK や Visual Studio を更新しても自動的には上がらない。
`.csproj` に `LangVersion` を明示する必要がある。

いずれも、不足する型を自前定義すればコンパイルは通る。具体的な定義は後掲の「不足する型を自前で補う」に示す。

実際にコンパイルして確かめた結果、**ドキュメントの記述だけでは分からない点が見つかっている**。
`init` が純粋な言語機能ではないこと、`with` が BCL の型を要するかが対象の型で決まること、`required` が `init` と `set` で要る属性が異なることである。
いずれも冒頭の対応表の注記 †3〜†5 で説明する。

---

## 3 つの対処

C# の新構文でコンパイルエラーが発生した場合の対処は、主に以下の 3 つである。

### 方法1：`LangVersion` を引き上げる（またはビルド環境を更新する）

プロジェクトファイル（`.csproj`）に `<LangVersion>` を明示的に指定することで、使用する C# バージョンを制御できる。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net481</TargetFramework>
    <LangVersion>8.0</LangVersion>  <!-- ??= や ! が使用可能になる -->
  </PropertyGroup>
</Project>
```

Visual Studio または .NET SDK を最新バージョンに更新することでも、対応する C# バージョンのコンパイラが利用可能になる。

### 方法2：旧構文に書き換える

ビルド環境を変更できない場合や、BCL 型が不足している場合（`System.Index` / `System.Range` など）は、同等の意味を持つ古い構文で代替する。

```csharp
// ??= が使えない場合
_numbers = _numbers ?? new List<int>();

// ^ が使えない場合（System.Index が不足）
int last = array[array.Length - 1];

// .. が使えない場合（System.Range が不足）
int[] sliced = array.Skip(1).Take(3).ToArray();
```

上記はいずれも意味を保ったまま旧構文で表現した例である（LINQ 例は `using System.Linq;` が必要）。

### 方法3：不足する型を自前で補う

BCL 側の型が足りないだけであれば、その型を自分のプロジェクトに定義すればコンパイルは通る。
コンパイラは名前空間と形が一致する型を探すだけであり、それがどのアセンブリにあるかは問わない。

以下は `net48` に対して実際にコンパイルし、通ることを確認した定義である。

`init` と `with` を使う場合は、`IsExternalInit` を定義する。

```csharp
namespace System.Runtime.CompilerServices
{
    // init アクセサと record が要求するマーカー型。中身は不要である。
    internal static class IsExternalInit { }
}
```

`required` を使う場合は、さらに 2 つの属性が必要になる。

```csharp
using System;

namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct
        | AttributeTargets.Field | AttributeTargets.Property, Inherited = false)]
    internal sealed class RequiredMemberAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
    internal sealed class CompilerFeatureRequiredAttribute : Attribute
    {
        public CompilerFeatureRequiredAttribute(string featureName) => FeatureName = featureName;

        public string FeatureName { get; }
    }
}

namespace System.Diagnostics.CodeAnalysis
{
    [AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
    internal sealed class SetsRequiredMembersAttribute : Attribute { }
}
```

最後の `SetsRequiredMembersAttribute` は、`record` に `required` を持たせる場合と、`[SetsRequiredMembers]` を付けたコンストラクターで設定する場合に要る。
他の 3 つと名前空間が違う点に注意する。`class` に `required` を書くだけなら無くても通るが、含めておいて困ることはない。

`^` と `..` については、`System.Index` と `System.Range` に加え、配列のスライスで呼ばれる `RuntimeHelpers.GetSubArray` も定義する必要がある。

```csharp
using System;

namespace System
{
    internal readonly struct Index
    {
        private readonly int _value;

        public Index(int value, bool fromEnd = false) => _value = fromEnd ? ~value : value;

        public int Value => _value < 0 ? ~_value : _value;

        public bool IsFromEnd => _value < 0;

        public int GetOffset(int length) => IsFromEnd ? length - Value : Value;

        public static implicit operator Index(int value) => new Index(value);
    }

    internal readonly struct Range
    {
        public Range(Index start, Index end) { Start = start; End = end; }

        public Index Start { get; }

        public Index End { get; }

        public (int Offset, int Length) GetOffsetAndLength(int length)
        {
            int start = Start.GetOffset(length);
            int end = End.GetOffset(length);

            // 検査を省くと a[3..1] が負の長さを返す。標準の System.Range は
            // ArgumentOutOfRangeException を送出するため、そこへ揃える。
            if ((uint)end > (uint)length || (uint)start > (uint)end)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            return (start, end - start);
        }
    }
}

namespace System.Runtime.CompilerServices
{
    // 配列に対する a[1..3] は、コンパイラがこのメソッドへ変換する。
    internal static class RuntimeHelpers
    {
        public static T[] GetSubArray<T>(T[] array, Range range)
        {
            (int offset, int length) = range.GetOffsetAndLength(array.Length);
            var result = new T[length];
            Array.Copy(array, offset, result, 0, length);
            return result;
        }
    }
}
```

この定義を含む `net48` のコンソールアプリを実行すると、`a[^1]` と `a[1..3]` はいずれも .NET 5 以降と同じ値を返す。
`int[] a = { 10, 20, 30, 40, 50 }` に対して `a[^1]` は `50`、`a[1..3]` は `[20, 30]` となることを実機で確認した。

#### NuGet パッケージを使う場合の注意

`Index` / `Range` を提供する NuGet パッケージとしては `IndexRange` がある。
**`System.Index` という名前の NuGet パッケージは存在しない**（`nuget.org` は 404 を返す）。

ただし `IndexRange` は、`netstandard2.0` または .NET Framework 4.6.2 以降を対象にする場合は非推奨とされており、[パッケージの説明](https://www.nuget.org/packages/IndexRange)は代わりに `Microsoft.Bcl.Memory` を使うよう案内している。
本記事が対象とする `net48` はこの条件に当てはまるため、新規に導入するなら `Microsoft.Bcl.Memory` を選ぶ。以下は既存プロジェクトで `IndexRange` を参照している場合に備えた実測である。

`IndexRange` 1.1.1 を `net48` に参照させて確かめたところ、`a[^1]` と `Index` / `Range` 型は使えるようになるが、**配列のスライス `a[1..3]` は依然としてコンパイルできない**。
そのときのエラーは次のとおりである。

```text
error CS0656: コンパイラが必要とするメンバー
'System.Runtime.CompilerServices.RuntimeHelpers.GetSubArray' がありません
```

このパッケージは `GetSubArray` を含まないためである。
配列のスライスまで使うのであれば、上の `RuntimeHelpers` を自前で定義する必要がある。

#### 自前定義の注意点

- `RuntimeHelpers` は `mscorlib` にも同名の型が存在する。自プロジェクトで定義すると、そのプロジェクト内ではこちらが優先される。`RuntimeHelpers` の他のメンバーは、自分で呼ぶ場合だけでなく、コンパイラが生成するコードが呼ぶ場合にも失われる。この型を置いた `net48` のプロジェクトでは、`fixed (char* p = "abc")` が `CS0656` になった。文字列の `fixed` にはコンパイラが `RuntimeHelpers.OffsetToStringData` を呼ぶためである。プロジェクトが必要とするメンバーは、すべて自前の型へ実装する必要がある。**完全修飾名で書いても BCL 側は呼べない**（`System.Runtime.CompilerServices.RuntimeHelpers.InitializeArray` と書いてもローカル型が優先され、`CS0117` になる。`net48` で確認した）。実装を足したくない場合は、配列スライスのポリフィルを使わず `Skip` / `Take` などで代替する。
- いずれの型も `internal` で定義する。`public` にすると、そのアセンブリを参照する側と型が衝突しうる。
- ターゲットを .NET 5 以降へ移行した際は、これらの定義を削除する。BCL 側の型と重複すると、自プロジェクトの定義が優先されて意図しない挙動になりうる。

---

## ビルド環境・`!` 演算子・BCL の型への依存・`..` の 2 つの意味

- .NET Framework をターゲットにする場合でも、`??=` や `!` のような言語機能はビルド環境（コンパイラ／`LangVersion`）が対応していれば使用できる。一方 `^` / `..`（Index / Range）は必要な型・API（`System.Index` / `System.Range` など）の有無に依存するため、追加参照／ポリフィルが必要になるか、利用できない場合がある。
- `!`（null 免除演算子）はコンパイル時の警告を抑制するだけであり、実行時の `null` チェックを行わない。
  使用した箇所に実際に `null` が渡されると、後でその値を参照したときに `NullReferenceException` が発生し得るため、使用箇所を最小限に抑える。
- Target-typed `new`、プライマリコンストラクタ、配列や `List<T>` を作るコレクション式は純粋な言語機能であり、`LangVersion` を対応バージョンに設定すれば .NET Framework 上でも使用できる（`net48` で確認済み）。`ReadOnlySpan<T>` へのコレクション式は、`System.Memory` パッケージが無いと型そのものが無いため、`net48` では `CS0246` になった。一方 **`init` は純粋な言語機能ではない**。`init` を持つ型への `with` も同様である。`IsExternalInit` を必要とするため、`LangVersion` を上げただけでは .NET Framework でコンパイルできない。可変な `struct` と positional の `record struct` への `with` は、通常のセッターを生成するためそのまま通る。`required` はさらに `RequiredMemberAttribute` と `CompilerFeatureRequiredAttribute` を要する。
- `with` が作るのは浅いコピーであり、private も含めたすべてのインスタンスフィールドが複製され（`net48` で、record の private フィールドの値が `with` の後も保たれた）、参照型のメンバーは参照先を共有する。
- コレクション式の `..` スプレッド演算子は、C# 8.0 の範囲演算子 `..` と同じ記号を使用するが、用途が異なる（コレクション式の中での要素展開）。

---

## 対処の比較

C# 新構文でコンパイルエラーが発生した場合の対処を比較する。
上の 3 つの方法を、選択の分かれ目ごとに 6 行へ分けている。

| 方法 | メリット | デメリット | 適するケース |
| --- | --- | --- | --- |
| `LangVersion` を引き上げる | 新構文をそのまま使用できる。コードの簡潔さが維持される。 | ビルド環境（VS / SDK）のアップデートが必要。 | 開発環境を更新できる場合。長期的に保守するプロジェクト。 |
| ビルド環境（VS / .NET SDK）を更新する | 最新の言語機能（`LangVersion` の引き上げと併せて）・ツールサポートを得られる。 | 既存プロジェクトへの影響範囲が広い場合がある。 | 新規または移行可能なプロジェクト。 |
| 旧構文に書き換える | 環境を一切変更せずに対応できる。 | コードが冗長になる。新機能の恩恵を受けられない。 | レガシー環境で環境変更が許可されない場合。 |
| 不足する型を自前で定義する | `^` / `..` / `init` / `with` / `required` を .NET Framework で使用できる。追加パッケージが要らない。 | 定義の管理が必要。.NET 5 以降へ移行する際は削除する。`RuntimeHelpers` は BCL の同名型を隠す。 | BCL 型が不足する構文を .NET Framework で利用したい場合。 |
| `Microsoft.Bcl.Memory` を参照する | `Index` / `Range` 型が使えるようになる。.NET Framework 4.6.2 以降で推奨されるパッケージである。 | 配列のスライス `a[1..3]` に必要な `GetSubArray` の扱いは別途確かめる必要がある。 | 新規に NuGet で補う場合。 |
| `IndexRange` パッケージを参照する | `Index` / `Range` 型と `a[^1]` が使えるようになる。 | 配列のスライス `a[1..3]` には対応しない（`GetSubArray` を含まないため、別途自前定義が必要）。4.6.2 以降では非推奨。 | 既存プロジェクトで既に参照している場合。 |

---

## 環境ごとに使える構文と、型を補う必要があるかの見分け方

C# の演算子と初期化構文は言語バージョンとともに段階的に追加されており、使用可能かどうかは主にコンパイラ（`LangVersion`）と、機能が要求するランタイム側の型・API の有無に依存する。

環境ごとの選択基準は以下のとおりである。

- **.NET Framework 環境（コンパイラを更新しない場合）**：`??`（C# 2.0）、`?.`（C# 6.0）、`nameof`（C# 6.0）、`is` パターンマッチング（C# 7.0）といった、C# 7.3 までの構文が上限の目安となる。
  `^1` は `array[array.Length - 1]` に、`..` は LINQ に置き換えて対処する。
- **.NET Framework 環境（LangVersion を引き上げた場合）**：`??=`、`!`、Target-typed `new`、配列や `List<T>` を作るコレクション式、プライマリコンストラクタ、可変な `struct` と位置指定の `record struct` への `with` が追加で利用可能になる（`net48` で確認済み）。一方 `^` / `..` / `init` / `init` を持つ型（`record` クラスや `readonly record struct`）への `with` / `required` は BCL 側の型が不足するため、自前定義するまで使えない。
- **.NET 5〜6（C# 9〜10）**：本記事で扱う C# 9〜10 の機能は、必要な BCL 型も含めて使用可能になる。
- **.NET 7（C# 11）以降**：`required` プロパティが利用可能になる。
- **.NET 8（C# 12）以降**：コレクション式、プライマリコンストラクタが利用可能になる。

実際に `net48` へコンパイルして確かめたところ、**「純粋な言語機能かどうか」は構文の見た目からは判断できない**ことが分かった。
`with` は演算子のように見えるが、`init` を持つ型に対しては `IsExternalInit` を要し、逆にプライマリコンストラクタやコレクション式のような大きな構文追加が BCL 型を要さない。

したがって、`LangVersion` を上げれば済むのか、型を補う必要があるのかは、**対象フレームワークへ実際にコンパイルして確認する**のが確実である。
不足する型はコンパイラが `CS0518` / `CS0656` で名指しするため、そのまま自前定義すればよい。

---

## 検証した環境

- 検証環境: .NET SDK 10.0.302 / .NET Framework 4.8.9337.0 / Windows 11
- 対象コントロール・機能: C# 8.0〜12 の演算子（`??=`・`!`・`^`・`..`・`with`）と初期化の糖衣構文（`init`・Target-typed `new`・`required`・コレクション式・プライマリコンストラクタ）
- 計測の方法: 2 つの対応表は、`tools/screenshot-capture` の `CSharpFrameworkMatrixScene` で計測した。
  本記事の対応表は、各構文を**実際にコンパイルして確かめた結果**である。
  `net48` を対象に `LangVersion` を 7.3 から順に上げながらコンパイルして構文が受け付けられる下限を求め、`LangVersion=latest` でコンパイルして BCL 側の型が足りるかどうかを確かめている。
  `^` と `..` については、`net48` 上で実行して戻り値も確認した。
  冒頭のエラーの文言は、.NET SDK 10.0.402 で `net48` を対象にビルドして確かめた。

---

<!-- 関連記事 -->
