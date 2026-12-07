---
layout: article-en
title: "Designing LINQ Polyfills That Preserve Lazy Evaluation — Implementing Append, Prepend, TakeLast and SkipLast"
seo_title: "Lazy LINQ Polyfills: Append, Prepend, TakeLast, SkipLast"
date: 2026-07-10
category: C#
excerpt: "Three design principles for hand-rolled LINQ polyfills, demonstrated through the Append, Prepend, TakeLast and SkipLast implementations."
image: /images/articles/linq-backport-netframework-to-net5/linq-append-prepend-takelast-skiplast.png
---

.NET Framework 4.8 has no `TakeLast` or `SkipLast`, and its last versions, 4.8 (2019) and 4.8.1 (2022), gained no new LINQ operators, so the gap is filled with extension methods (polyfills); reproducing the exact feel of standard LINQ, however, takes more than matching signatures.
**Not everything added in .NET Core is missing from .NET Framework, though: measured, `Append` and `Prepend` are available from .NET Framework 4.7.1.**
This article implements these four methods (`Append`, `Prepend`, `TakeLast`, `SkipLast`), added during the .NET Core 1.0–2.0 era, and shows the design decisions that keep lazy evaluation and the point at which exceptions are thrown the same as the built-in versions, keep `TakeLast` and `SkipLast` holding at most `count` elements, and switch over to the built-in implementations on a framework upgrade.
These design decisions apply beyond the four methods covered here: every backport of the methods added in .NET 6 and later (see the related articles at the end) builds on them.
The target is .NET Framework 4.8, and moving to .NET 5 or later with the SDK's implicit symbol definitions left on switches to the built-in implementation without touching code.

---

## The problem: four operators added in the .NET Core era, and which ones .NET Framework has

Between .NET Framework 4.8 and .NET 5 (.NET Core 2.0–3.1), LINQ development focused on rewriting internals for performance rather than adding operators.
The additions from that window include `ToHashSet` (.NET Core 2.0) among others, but the four this article uses as its subject are the following.

| Method | Added in | Description |
| --- | --- | --- |
| `Append<T>` | .NET Core 1.0 / .NET Standard 1.6 | Appends one element to the end of a sequence |
| `Prepend<T>` | .NET Core 1.0 / .NET Standard 1.6 | Prepends one element to the beginning of a sequence |
| `TakeLast<T>` | .NET Core 2.0 / .NET Standard 2.1 | Returns the last N elements of a sequence |
| `SkipLast<T>` | .NET Core 2.0 / .NET Standard 2.1 | Returns all elements except the last N |

Whether these four exist in the .NET Framework BCL is settled by compiling against each target framework in turn.

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-bcl-availability.en.md %}

Code calling each method without a polyfill, compiled and recorded as to whether it built.
<code>yes</code> means the method exists in the BCL of that TFM.
Measured with .NET SDK 10.0.402.
{: .table-caption}

**`Append` and `Prepend` are available from .NET Framework 4.7.1 onward**: the "Applies to" list of [`Enumerable.Append`](https://learn.microsoft.com/dotnet/api/system.linq.enumerable.append) names .NET Framework 4.7.1 and later, where the methods are part of the framework itself.
Defining them unconditionally as a polyfill while targeting 4.8 therefore collides with the BCL definitions and fails to compile with `CS0121` (ambiguous call).
The implementation below guards those two with an extra `#if !NET471_OR_GREATER`.

**That guard only works while the SDK's implicit defines are in effect, though.** `NET471_OR_GREATER` is a symbol an SDK-style project defines implicitly from `TargetFramework`, and a legacy-format project — one specifying `TargetFrameworkVersion` — does not define it.
The table below builds the same source in several configurations.

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-project-format.en.md %}

The polyfill placed in <code>namespace System.Linq</code> as the article does, with a call to <code>Append</code>, built in four configurations. The <code>symbol</code> column is not inferred from whether the build succeeded: it comes from which branch of a <code>#warning</code> placed in the source fired.
{: .table-caption}

In the legacy format `NET471_OR_GREATER` is undefined, so the guard always holds, the polyfill is compiled in, and it collides with the BCL `Append` as `CS0121`.
As the second row shows, an SDK-style project reaches the same result once `DisableImplicitFrameworkDefines` switches the implicit defines off.
What the symbol depends on is the SDK's implicit definition, not the project format as such.

**A legacy-format project has to define the symbol itself.**

```xml
<PropertyGroup>
  <DefineConstants>$(DefineConstants);NET471_OR_GREATER</DefineConstants>
</PropertyGroup>
```

The fourth row of the table adds exactly that, and lands on the same result as the SDK-style project.

That definition belongs only in a project targeting .NET Framework 4.7.1 or later, though.
Defining it while targeting 4.7 or earlier switches the polyfill off where the BCL has no `Append` / `Prepend` either, and the call then fails to resolve.

`TakeLast` and `SkipLast`, by contrast, exist in no version of .NET Framework. Those are the ones that need a polyfill.

Without them, .NET Framework code keeps resorting to workarounds: allocating an array for `Concat(new[] { element })` instead of `Append`, or counting the sequence first and subtracting to simulate `TakeLast`.
Both obscure intent and invite unnecessary allocations or double enumeration.

Note that methods such as `Chunk` and `MaxBy` arrived in .NET 6, not in this window.
Their implementation is covered in a [separate article](/articles/linq-backport-netframework-to-net6/).

<figure class="article-figure">
  <img src="/images/articles/linq-backport-netframework-to-net5/linq-append-prepend-takelast-skiplast.png" alt="The four methods applied to the same input. Append adds 6 at the end, Prepend adds 0 at the front, TakeLast(2) yields 4 and 5, and SkipLast(2) yields 1 through 3." width="386" height="218" loading="lazy">
  <figcaption>The four methods evaluated against the same input <code>1..5</code>. Unlike <code>Append</code> and <code>Prepend</code>, which only add one element, the tail-oriented <code>TakeLast</code> and <code>SkipLast</code> have to reason about how far enumeration has progressed in order to know the end.</figcaption>
</figure>

---

## Implementation

The hand-rolled extension methods are deliberately defined in the same `System.Linq` namespace as the originals.
Existing source files already contain `using System.Linq;`, so no additional `using` directive is needed and the missing methods become available without changing a single line of calling code.

This placement works in tandem with the migration guard described later (principle 3): when the project is eventually upgraded, the built-in implementation takes over without any edits at call sites.
Had the methods lived in a custom namespace holding only the polyfill, that namespace would disappear along with the polyfill after migration, so every `using` directive for it would have to be hunted down and deleted (leaving one is a compile error, since the namespace no longer resolves), and the transparent switch would not hold.

The following code makes all four methods available in a .NET Framework project with the same call syntax as the originals. It assumes a project that targets .NET Framework only; the `#if` guards are written for that case.
Copy it into a file such as `LinqExtensions.Net5.cs`.

```csharp
using System;
using System.Collections.Generic;

#if !NETCOREAPP // Active only outside .NET Core / .NET 5+ (e.g. .NET Framework)

namespace System.Linq
{
    /// <summary>
    /// Backports .NET 5-equivalent LINQ methods to .NET Framework environments.
    /// </summary>
    public static partial class LinqExtensions
    {
        // Append and Prepend exist in the BCL from .NET Framework 4.7.1 onward.
        // Defining them unconditionally causes CS0121 (ambiguous call), so guard them further.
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
            // Return a new iterator even for 0, as the built-in does for a non-empty array, so that callers cannot cast the
            // result back to the source collection and modify it.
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

Two structural traits carry the design principles explained below: every method is split into a validating public method and a private iterator containing `yield return`, and `TakeLast` / `SkipLast` are built on a `Queue<T>`.

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-polyfill-parity.en.md %}

The four methods applied to <code>1..5</code>, and <code>TakeLast</code> to an empty sequence, with <code>net48</code> (polyfill for <code>TakeLast</code> / <code>SkipLast</code>, BCL for <code>Append</code> / <code>Prepend</code>) and the <code>net10.0</code> built-in run through the same driver.
Whether <code>SkipLast(0)</code> returns the original sequence itself (the same instance) was compared too.
They agree including counts of <code>0</code>, <code>10</code> (beyond the element count of 5), and negative.
The last row rewrites the last element of the array to <code>9</code> after reading the first item of <code>TakeLast(2)</code> on <code>&#123; 1, 2, 3 &#125;</code>, and only that row differs.
Measured with .NET SDK 10.0.402.
{: .table-caption}

Agreement including the edge cases, except for the last row that rewrites the source mid-enumeration, is the point of this table.
Behaviors such as `TakeLast(-1)` returning an empty sequence and `SkipLast(-1)` returning everything do not follow automatically from matching the signatures.

---

## Principle 1: Split Argument Validation from the Iterator

Merging the public method and the private `~Iterator` method into one looks simpler.
The split exists because of how lazy evaluation changes the timing of exceptions in C#.

### The Special Behavior of `yield return`

A method containing `yield return` (an iterator block) executes **none of its body at call time**.
The code only starts running when the data is actually needed — when the result is iterated with `foreach` or materialized with `.ToList()`.

Combining the argument check and the loop in one method causes the following problem.

```csharp
// Anti-pattern: validation and iteration in one method
public static IEnumerable<TSource> Append<TSource>(this IEnumerable<TSource> source, TSource element)
{
    if (source == null) throw new ArgumentNullException(nameof(source)); // (1)

    foreach (var item in source)
    {
        yield return item;
    }
    yield return element;
}
```

Calling this implementation with `null` behaves as follows.

```csharp
IEnumerable<int> numbers = null;

var result = numbers.Append(5); // No error here

Console.WriteLine("Subsequent logic runs...");

foreach (var item in result) // ArgumentNullException is finally thrown here
{
}
```

At the call site, even the null check at (1) never runs.
The crash happens much later, at the `foreach`.
The root cause (passing `null`) sits several lines earlier — possibly in another class — while the exception surfaces at a seemingly unrelated loop, making diagnosis difficult.

### Immediate Validation Through Separation

A regular method without `yield return` executes immediately when called.
Placing the argument checks in a regular method and delegating to the iterator afterwards keeps the benefits of lazy evaluation while raising exceptions right at the source of the bug.
Standard LINQ uses this two-stage pattern consistently, and a polyfill must follow it to reproduce the same exception timing as the originals.

---

## Principle 2: Minimize Buffering

All four methods accept `IEnumerable<T>`, so the algorithm must work under the constraint that the sequence length is unknown until fully enumerated.
Two strategies emerge.

### Pass-Through: Append and Prepend

`Append` streams the source through unchanged and emits the extra element once the source is exhausted.

```csharp
foreach (var item in source)
{
    yield return item; // Pass the original data through
}
yield return element; // Emit the appended element at the end
```

`Prepend` is the mirror image: emit the new element first, then follow with the source.

```csharp
yield return element; // Emit the prepended element first

foreach (var item in source)
{
    yield return item; // Then pass the original data through
}
```

Neither stores anything, so space complexity is O(1).
Compared with the `Concat(new[] { element })` workaround, no array is allocated for a single element.

```csharp
var appended = new[] { 1, 2, 3 }.Append(4);   // 1, 2, 3, 4
var prepended = new[] { 1, 2, 3 }.Prepend(0); // 0, 1, 2, 3
```

### Sliding Window: TakeLast and SkipLast

The two tail-based methods cannot be implemented as pass-throughs.
Whether the current element belongs to the last N cannot be decided until later elements arrive.
Both therefore use a `Queue<T>` as a sliding window holding only the most recent `count` elements.

`TakeLast` keeps updating the queue, evicting the oldest element when full; whatever remains after the source ends is exactly the last N.

```csharp
var queue = new Queue<TSource>();

foreach (var item in source)
{
    if (queue.Count == count)
    {
        queue.Dequeue(); // Push out the oldest element
    }
    queue.Enqueue(item);
}

foreach (var item in queue)
{
    yield return item; // What remains is the last N elements
}
```

`SkipLast` runs the same window in reverse.
When the queue is full and a new element arrives, the evicted front element is guaranteed *not* to be among the last N — so that is the moment to emit it.

```csharp
var queue = new Queue<TSource>();

foreach (var item in source)
{
    if (queue.Count == count)
    {
        yield return queue.Dequeue(); // Confirmed not among the last N — emit it
    }
    queue.Enqueue(item);
}
// The last N elements left in the queue are never emitted (= skipped)
```

The output always trails the input by `count` elements — that is the crux.
Regardless of the source size, at most `count` elements are held at any time, keeping space complexity at O(count).
The queue is created without an initial capacity.
The double enumeration of the `Count()`-then-`Skip`/`Take` workaround also disappears.

```csharp
var taken = new[] { 1, 2, 3, 4, 5 }.TakeLast(3);   // 3, 4, 5
var skipped = new[] { 1, 2, 3, 4, 5 }.SkipLast(2); // 1, 2, 3
```

---

## Principle 3: Guard Migration with Conditional Compilation

Leaving hand-rolled methods in `System.Linq` and then upgrading the project to .NET 5 or later produces the compile error "The call is ambiguous (CS0121)" because the built-in methods now collide with the polyfill.
The conditional compilation wrapper around the file prevents this.

```csharp
#if !NETCOREAPP
namespace System.Linq
{
    // Extension method implementations...
}
#endif
```

In an SDK-style project, the SDK defines the `NETCOREAPP` symbol implicitly when building for .NET Core or .NET 5+ ([preprocessor symbols](https://learn.microsoft.com/dotnet/standard/frameworks#preprocessor-symbols)).
As with `NET471_OR_GREATER`, turning the implicit definitions off with `DisableImplicitFrameworkDefines` leaves it undefined, so the polyfill stays after migration.
The following table shows the results of building on the target `net10.0` with the polyfill's namespace, whether its `using` remains, and the implicit definitions varied.

{% include tables/articles/linq-backport-netframework-to-net5/linq-net5-migration.en.md %}

The polyfill (<code>TakeLast</code>) wrapped in <code>#if !NETCOREAPP</code>, built for <code>net10.0</code> in five configurations that vary its namespace, whether the <code>using</code> for it remains, and <code>DisableImplicitFrameworkDefines</code>.
The "symbol" column is judged from which branch the <code>#warning</code> placed in the source came from.
Measured with .NET SDK 10.0.402.
{: .table-caption}

With the implicit definitions off, the polyfill in `System.Linq` collides with the built-in method and fails with `CS0121` (row 2).
With the polyfill in a custom namespace, leaving its `using` in place fails with `CS0246` for a single-level namespace and with `CS0234` for a nested one whose parent remains (rows 3 and 4).

| Build environment | Result of `#if !NETCOREAPP` | Behavior |
| --- | --- | --- |
| .NET Framework | Condition holds | The polyfill compiles and fills the gap |
| .NET 5 / .NET 6+ | Condition fails | The file is treated as empty; built-in LINQ is used |

With the implicit definitions left on, when the framework is upgraded, the switch to the built-in implementation happens automatically — no file deletion, no code edits.
This is the migration guard that pairs with placing the polyfill in the `System.Linq` namespace, described at the start of Implementation.

Note that `!NETCOREAPP` is only correct because the methods here were added in .NET Core 1.0–2.0.
Guarding methods added in .NET 6 or later with this condition would disable the polyfill on .NET 5 and break the build.
The choice of version-specific symbols (`NET6_0_OR_GREATER` and friends) is covered in the [.NET 6 backport article](/articles/linq-backport-netframework-to-net6/).

---

## Where the polyfill differs from the built-in, and limits on its use

- **`TakeLast` / `SkipLast` hold up to `count` elements**: the sliding window holds no more elements than the smaller of `count` and the number of source elements. A long source with a large `count` uses memory accordingly. The approach brings no benefit when the window effectively spans the whole sequence.
- **Behavior for `count <= 0`**: `TakeLast` returns an empty sequence and `SkipLast` returns every element. No exception is thrown, matching the built-in behavior. For a non-empty array, `SkipLast(0)` returns a new iterator rather than the source object, as the built-in does (the `SkipLast(0) is source` row of the table, measured on a five-element array). An empty source was not measured for this.
- **Re-execution on every enumeration**: all four methods are lazy, so enumerating the same query twice walks the source twice. Materialize with `.ToList()` when the result is reused.
- **Performance optimizations are simpler than the originals**: the built-in implementations special-case `IList<T>` sources and more.
  This polyfill is generic-only.
  Certain collection types may run slower than on modern .NET.
  The results matched for the inputs in the polyfill-versus-built-in table, except for its last row.
  Rewriting the source in the middle of enumeration, however, gives different results.
  With `TakeLast(2)` on the array `{ 1, 2, 3 }`, setting the last element to `9` after reading the first item made the built-in method, which reads each element from the array when it fetches it, return `2, 9`, while the polyfill returned the `2, 3` it had already read.

---

## The three principles at a glance, and when to hand-roll the polyfill

Using `Append`, `Prepend`, `TakeLast` and `SkipLast` as the subject, this article established three design principles for LINQ polyfills.

| Principle | Purpose |
| --- | --- |
| Split validation from the iterator | Keep lazy evaluation while throwing at call time |
| Minimize buffering | O(1) for pass-through, O(count) for tail-based operations |
| Guard migration with conditional compilation | Switch to built-in LINQ on upgrade without code changes |

| Method | Space complexity | Algorithm |
| --- | --- | --- |
| `Append` / `Prepend` | O(1) | Pass-through |
| `TakeLast` / `SkipLast` | O(count) | Sliding window over a `Queue<T>` |

If these four methods are all that is missing, a hand-rolled polyfill avoids adding an external dependency.
When methods from .NET 6 and later are also needed, the same principles carry over with version-specific guards layered on top (see the related articles).

---

## Environment tested

- Tested on: .NET 10 / Windows 11 (.NET SDK 10.0.402)
- Target control / feature: LINQ `Append`, `Prepend`, `TakeLast`, `SkipLast`
- How it was measured: the BCL availability table, the project format table, the polyfill-versus-built-in table, the post-migration build table, and the figure come from `LinqBackportNet5Scene` in `tools/screenshot-capture`.
  A `net48` build (the polyfill for `TakeLast` / `SkipLast`, and the BCL versions of `Append` / `Prepend`, which exist from .NET Framework 4.7.1) was run on the same input as a `net10.0` build, and the results compared.
  Edge counts are easy to get wrong in a hand-written `TakeLast` / `SkipLast`, so 0, a count (10) beyond the element count (5), and negative counts were compared in particular.
  Which targets (`net46`, `net47`, `net471`, `net48`, `net10.0`) have the four methods in the BCL, and how the project format (`net48` as an SDK-style project and as a legacy-format `v4.8` project) affects symbol definitions, were also checked by actually building.
  The legacy-format configurations were built with the MSBuild that ships with Visual Studio, not with `dotnet build`.
  The post-migration build table builds configurations targeting `net10.0`, varying the polyfill's namespace, whether the `using` for it remains, and `DisableImplicitFrameworkDefines`, with `dotnet build`.

---

## Related Articles

- [Replacing GroupBy and Full-Sort Workarounds — Implementing Chunk, MaxBy, MinBy and DistinctBy](/articles/linq-backport-netframework-to-net6/)
- [Order and OrderDescending by Pure Delegation — A Minimal Polyfill with IOrderedEnumerable Compatibility](/articles/linq-backport-netframework-to-net7/)
- [Selector-Free ToDictionary — Designing for Overload Resolution and the notnull Constraint](/articles/linq-backport-netframework-to-net8/)
- [Key-Based Aggregation Without GroupBy — Dictionary-Backed CountBy, AggregateBy and Index](/articles/linq-backport-netframework-to-net9/)
- [Expressing SQL Outer Joins in LINQ — Implementing LeftJoin, RightJoin and Shuffle](/articles/linq-backport-netframework-to-net10/)
