---
layout: article-en
title: "C# Operators and Initialization Syntax by Version"
seo_title: "C# ??=, init and required on .NET Framework: What Compiles"
date: 2026-06-22
category: C#
image: /images/articles/csharp-operators-initialization-syntax-by-version/csharp-net-framework-matrix.svg
excerpt: "On .NET Framework, ??= fails with CS8370 and init with CS0518. C# 8 to 12 syntax compiled against net48: what needs only LangVersion, what needs BCL types."
---

This article deals with `??=` and `init` failing to compile in projects that target .NET Framework.
The operators and initialization syntax sugar added in C# 8.0 through 12 are compiled against `net48` and split into those that need only a higher `LangVersion` and those that need BCL types supplied by hand.
Syntax up to C# 7.3, such as `??`, `?.`, `nameof`, and `is` patterns, is within the default language version on .NET Framework (C# 7.3), so it is out of scope.

---

## Problem

Writing `??=` (null-coalescing assignment) as follows in a project that targets .NET Framework causes a compile error.

```csharp
private List<int> _numbers;

public void AddNumber(int val)
{
    _numbers ??= new List<int>(); // CS8370 with the net48 default (C# 7.3)
    _numbers.Add(val);
}
```

Building it for `net48` produces this error.

```text
error CS8370: Feature 'coalescing assignment' is not available in C# 7.3. Please use language version 8.0 or greater.
```

Raising `LangVersion` as the message says makes `??=` compile.
But an `init` accessor in the same project fails with a different error, even with `LangVersion` set to `latest`.

```csharp
public class B { public string Name { get; init; } }
```

Building this class produces this error.

```text
error CS0518: Predefined type 'System.Runtime.CompilerServices.IsExternalInit' is not defined or imported
```

Both are the output of building for `net48` with .NET SDK 10.0.402.

The first happens because `??=` is C# 8.0 syntax while the project compiles as C# 7.3.
The second is not about the language version at all: the compiler asks for a type that .NET Framework does not have.
Which construct falls into which group cannot be told from how the syntax looks.

---

## Cause / Background

C# language version support is independent of the target framework.
Feature availability depends mainly on two factors:

1. The compiler and `LangVersion`.
2. Runtime-side requirements such as BCL types or attributes.

As a result, even when targeting .NET Framework, language features such as `??=` and `!` can be used once `LangVersion` is set to 8.0 or later; a newer compiler alone keeps the .NET Framework default of C# 7.3 (see †1).

The following table summarizes the operators and syntax covered in this article and the C# version in which they were introduced.
Plotted over time, they line up as follows.
The figure also includes syntax up to C# 7.3 for comparison, but what this article measured starts at C# 8.0.

<figure class="article-figure article-figure--wide">
  <img src="/images/articles/csharp-operators-initialization-syntax-by-version/csharp-operator-timeline.svg" alt="A timeline from C# 1.0 to 12.0 with the operators and syntax added in each version. The chips for ^, .., init, with, and required are shaded to mark that they need a BCL type or attribute." width="900" height="300" loading="lazy">
  <figcaption>The C# version that introduced each construct. The shaded chips need more than a higher <code>LangVersion</code>: they depend on a BCL type or attribute. <code>??=</code> sits at C# 8.0. The shading matches the compilation results in the next section.</figcaption>
</figure>

| Operator / Syntax | C# Version | .NET Version | .NET Framework Support |
| --- | --- | --- | --- |
| `??=` (null-coalescing assignment) | C# 8.0 | .NET Core 3.0 / .NET 5 | ✅ Language feature only (†1) |
| `!` (null-forgiving) | C# 8.0 | .NET Core 3.0 / .NET 5 | ✅ Language feature only (†1) |
| `^` (index from end) | C# 8.0 | .NET Core 3.0 / .NET 5 | ⚠️ Requires BCL type (†2) |
| `..` (range) | C# 8.0 | .NET Core 3.0 / .NET 5 | ⚠️ Requires BCL type (†2) |
| `init` accessor | C# 9.0 | .NET 5 | ⚠️ Requires BCL type (†3) |
| `with` (record class) | C# 9.0 | .NET 5 | ⚠️ Requires a BCL type (†3) |
| `with` (mutable struct / positional record struct) | C# 10.0 | .NET 6 | ✅ Language feature only (†1, †5) |
| Target-typed `new` | C# 9.0 | .NET 5 | ✅ Language feature only (†1) |
| `required` property | C# 11.0 | .NET 7 | ⚠️ Requires BCL attributes (†4) |
| Collection expressions | C# 12.0 | .NET 8 | ✅ Language feature only for arrays and `List<T>` (†1); span targets need `System.Memory` |
| Primary constructors | C# 12.0 | .NET 8 | ✅ Language feature only (†1) |

- **†1**: Pure language features. These can be used on .NET Framework once `LangVersion` is set to the corresponding C# version. **Updating the SDK or Visual Studio is not enough on its own:** a project targeting .NET Framework defaults to C# 7.3 and does not move off it when the tooling is updated, so `LangVersion` has to be set explicitly in the `.csproj`.
- **†2**: Requires `System.Index` / `System.Range`, added in .NET Core 3.0+. Array slicing with `a[1..3]` additionally requires `System.Runtime.CompilerServices.RuntimeHelpers.GetSubArray`.
- **†3**: Requires `System.Runtime.CompilerServices.IsExternalInit`, added in .NET 5+. Whether a `with` expression needs it depends on **whether the target type has `init` accessors**. A `record` class and a `readonly record struct` generate them and therefore need it; a mutable `struct` and a positional `record struct` do not.
- **†4**: Paired with `init`, it needs `CompilerFeatureRequiredAttribute` and `IsExternalInit` on top of `RequiredMemberAttribute` (all in `System.Runtime.CompilerServices`). Paired with `set`, `IsExternalInit` is not involved and the first two suffice. Holding it on a `record`, or setting it from a constructor marked `[SetsRequiredMembers]`, additionally needs `System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute`.
- **†5**: A mutable `struct` and a positional `record struct` do not generate `init`, so `IsExternalInit` is not required. The `with` expression itself is C# 10.0 or later, however: leaving `LangVersion` at 9.0 fails with `CS8773`.

**Classifying `init` as †1 (language feature only) is incorrect.**
A `with` expression whose target has `init` accessors carries the same constraint: it does not compile on .NET Framework, where `IsExternalInit` does not exist, no matter how high `LangVersion` is set.
The next section shows this classification as actual compiler output.

### Compilation Results Against .NET Framework 4.8

The table below records the result of compiling each construct against `net48` with `LangVersion=latest`.
Whether defining the missing type makes it compile was checked the same way.

{% include tables/articles/csharp-operators-initialization-syntax-by-version/csharp-net-framework-matrix.en.md %}

Compiled with .NET SDK 10.0.302 against <code>net48</code> at <code>LangVersion=latest</code>. <code>missing type</code> is the type the compiler reported as absent; when several are missing, the first is named along with the count of the rest. <code>+ polyfill</code> is the result of recompiling after defining those types locally.
{: .table-caption}

Four things follow from the table.

**1. `??=` and `!` work on .NET Framework by raising `LangVersion` alone.**
The same holds for target-typed `new`, primary constructors, and collection expressions that create arrays or `List<T>`.
For the problem this article opens with — `??=` being unavailable — raising `LangVersion` is sufficient.

**2. `init`, and `with` on a type that has `init`, do not compile even at the highest `LangVersion`.**
`System.Runtime.CompilerServices.IsExternalInit` does not exist on .NET Framework.
What decides this is not the `with` syntax but **whether the target type has `init` accessors**.
As the table shows, `with` on a mutable `struct` and on a positional `record struct` compiles on `net48` as-is, because those generate ordinary setters.
A `record` class and a `readonly record struct` generate `init` and therefore need `IsExternalInit`.

**3. What `required` needs depends on whether it is paired with `init`.**
`required` can be declared alongside either `init` or `set`.
Paired with `init` it needs all three of `RequiredMemberAttribute`, `CompilerFeatureRequiredAttribute`, and `IsExternalInit`.
Paired with `set` it needs only the first two — `IsExternalInit` is not involved, as the differing count of missing types on the two rows shows.
Either way, defining `RequiredMemberAttribute` alone does not resolve it.

**A `record` holding a `required` member needs `System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute` on top of those.**
The compiler marks the generated copy constructor with it, so the three alone produce `CS0656`.
The same applies to setting `required` members from a constructor explicitly marked `[SetsRequiredMembers]`. The four corresponding rows of the table measure exactly that.

**4. The C# version that allows `with` depends on the shape of the target type.**
A `record` class works from C# 9.0, but a `struct` and a `record struct` require C# 10.0.
Writing `with` against a `struct` at `LangVersion` 9.0 fails with `CS8773`.

The table below records the lowest `LangVersion` that compiles for each construct.

{% include tables/articles/csharp-operators-initialization-syntax-by-version/csharp-langversion-matrix.en.md %}

Measured with .NET SDK 10.0.302 against <code>net48</code>, raising <code>LangVersion</code> from 7.3 upward and recording the first value that compiles. Constructs needing BCL types were measured with their polyfill applied.
{: .table-caption}

**Note that every row fails in the column with no `LangVersion` set.** A project targeting .NET Framework stays on C# 7.3 by default and does not move off it when the SDK or Visual Studio is updated.
`LangVersion` has to be stated explicitly in the `.csproj`.

In every case, defining the missing types locally makes the code compile. The definitions appear under "Option 3: Supply the missing types yourself" below.

Compiling each construct surfaced **points that documentation alone does not reveal**:
`init` is not a pure language feature, whether `with` needs a BCL type depends on the target type, and `required` needs different attributes with `init` and with `set`.
They are explained in footnotes †3 to †5 of the first table.

---

## Three Ways to Deal with It

When a compile error occurs because of new C# syntax, there are three main approaches.

### Option 1: Raise `LangVersion` or update the build environment

The C# version used by a project can be controlled by specifying `<LangVersion>` in the project file (`.csproj`).

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net481</TargetFramework>
    <LangVersion>8.0</LangVersion>  <!-- Enables ??= and ! -->
  </PropertyGroup>
</Project>
```

Updating Visual Studio or the .NET SDK can also make a newer compiler available.

### Option 2: Rewrite to older syntax

When the build environment cannot be changed, or when required BCL types are missing, equivalent older syntax can be used instead.

```csharp
// When ??= cannot be used
_numbers = _numbers ?? new List<int>();

// When ^ cannot be used because System.Index is unavailable
int last = array[array.Length - 1];

// When .. cannot be used because System.Range is unavailable
int[] sliced = array.Skip(1).Take(3).ToArray();
```

These examples preserve the same meaning while using older syntax. The LINQ example requires `using System.Linq;`.

### Option 3: Supply the Missing Types Yourself

When only a BCL type is missing, defining that type in your own project makes the code compile.
The compiler looks for a type with a matching namespace and shape; which assembly provides it is irrelevant.

The definitions below were compiled against `net48` and confirmed to work.

For `init` and `with`, define `IsExternalInit`.

```csharp
namespace System.Runtime.CompilerServices
{
    // Marker type required by init accessors and records. No members are needed.
    internal static class IsExternalInit { }
}
```

For `required`, two more attributes are needed.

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

That last `SetsRequiredMembersAttribute` is needed for a `record` holding a `required` member, and for setting one from a constructor marked `[SetsRequiredMembers]`.
Note that its namespace differs from the other three. Writing `required` on a plain `class` compiles without it, but including it costs nothing.

For `^` and `..`, define `System.Index` and `System.Range`, plus the `RuntimeHelpers.GetSubArray` method that array slicing compiles down to.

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

            // Without these checks a[3..1] yields a negative length. The real System.Range
            // throws ArgumentOutOfRangeException, so match that.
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
    // The compiler rewrites a[1..3] on an array into a call to this method.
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

Running a `net48` console application that includes these definitions returns the same values as .NET 5 and later.
For `int[] a = { 10, 20, 30, 40, 50 }`, `a[^1]` returned `50` and `a[1..3]` returned `[20, 30]` on actual .NET Framework.

#### A Caveat About NuGet Packages

`IndexRange` is a package that supplies `Index` and `Range`.
**There is no NuGet package named `System.Index`** — nuget.org returns 404 for it.

`IndexRange` is deprecated for projects targeting `netstandard2.0` or .NET Framework 4.6.2 and later, though; [its package description](https://www.nuget.org/packages/IndexRange) directs those to `Microsoft.Bcl.Memory` instead.
The `net48` target this article uses falls under that, so `Microsoft.Bcl.Memory` is the choice for a new project. What follows is measured for projects that already reference `IndexRange`.

Referencing `IndexRange` 1.1.1 from `net48` makes `a[^1]` and the `Index` / `Range` types available, but **array slicing with `a[1..3]` still fails to compile**.
The error is as follows.

```text
error CS0656: Missing compiler required member
'System.Runtime.CompilerServices.RuntimeHelpers.GetSubArray'
```

The package does not include `GetSubArray`.
Array slicing therefore still requires defining `RuntimeHelpers` as shown above.

#### Notes on Defining These Yourself

- `RuntimeHelpers` also exists in `mscorlib`. Defining it locally makes the local type win inside that project. The other `RuntimeHelpers` members are lost not only where they are called explicitly but also where compiler-generated code calls them: with this local type, `fixed (char* p = "abc")` failed on `net48` with `CS0656`, because the compiler calls `RuntimeHelpers.OffsetToStringData` for a string in `fixed`. Implement every member that the project needs on the local type. **Writing the fully qualified name does not reach the BCL type** — `System.Runtime.CompilerServices.RuntimeHelpers.InitializeArray` still resolves to the local type and fails with `CS0117` (verified on `net48`). If adding those members is undesirable, avoid the array-slicing polyfill and use `Skip` / `Take` instead.
- Declare all of these as `internal`. Making them `public` can collide with the types of assemblies that reference yours.
- Remove the definitions after retargeting to .NET 5 or later. Duplicating a BCL type means the local definition wins, which can produce unintended behavior.

---

## Build Environment, the `!` Operator, BCL Type Dependencies, and the Two Meanings of `..`

- Even when targeting .NET Framework, language features such as `??=` and `!` can be used if the compiler and `LangVersion` support them.
- `!` suppresses compile-time warnings only and does not perform a runtime null check.
  If `null` is actually passed to the marked location, a `NullReferenceException` can still occur.
- Target-typed `new`, primary constructors, and collection expressions that create arrays or `List<T>` are pure language features and work on .NET Framework once `LangVersion` is raised (confirmed against `net48`). A collection expression for `ReadOnlySpan<T>` failed on `net48` with `CS0246`, because the type itself is missing without the `System.Memory` package.
  **`init` is not a pure language feature**, and neither is `with` when its target has `init` accessors. Both require `IsExternalInit`, so raising `LangVersion` alone does not make them compile on .NET Framework. A `with` expression on a mutable `struct` or a positional `record struct` does compile, because those generate ordinary setters rather than `init`.
  `required` additionally requires `RequiredMemberAttribute` and `CompilerFeatureRequiredAttribute`.
- `with` produces a shallow copy: every instance field is duplicated, private ones included (a private field of a record kept its value through `with` on `net48`), and reference-type members keep pointing at the same objects.
- The `..` spread operator in collection expressions uses the same symbol as the C# 8.0 range operator, but the purpose is different.
  In collection expressions, it expands elements within the collection literal.

---

## Comparing the Approaches

The following table compares the approaches for handling compile errors caused by new C# syntax.
The three approaches above are split into six rows, one per decision point.

| Approach | Pros | Cons | Best suited for |
| --- | --- | --- | --- |
| Raise `LangVersion` | New syntax can be used directly. Code remains concise. | Requires updates to the build environment such as Visual Studio or the SDK. | Projects where compiler settings can be changed. |
| Update the build environment | Provides the latest language features (together with a raised `LangVersion`) and tooling support. | May have a wider impact on existing projects. | New development or environments that can be updated. |
| Rewrite to older syntax | Works without changing the environment. | Code becomes more verbose and newer features cannot be used. | Legacy environments where updates are not allowed. |
| Define the missing types yourself | Enables `^`, `..`, `init`, `with`, and `required` on .NET Framework. No extra package needed. | The definitions need maintaining and must be removed when retargeting to .NET 5+. `RuntimeHelpers` shadows the BCL type of the same name. | Projects that need BCL-dependent syntax but must stay on .NET Framework. |
| Reference `Microsoft.Bcl.Memory` | Supplies `Index` / `Range`. This is the package recommended from .NET Framework 4.6.2 onward. | How it handles the `GetSubArray` that array slicing `a[1..3]` needs has to be checked separately. | Filling the gap from NuGet in a new project. |
| Reference the `IndexRange` package | Supplies `Index` / `Range` and makes `a[^1]` work. | Does not cover array slicing `a[1..3]`, since it omits `GetSubArray`; that still needs a local definition. Deprecated from 4.6.2 onward. | Projects that already reference it. |

---

## Syntax Available per Environment, and How to Tell Whether Missing Types Must Be Supplied

C# operators and initialization syntax have been added gradually across language versions.
Whether a feature can be used depends mainly on the compiler configuration (`LangVersion`) and on any runtime-side types or attributes the feature requires.

The following selection criteria are practical guidelines.

- **.NET Framework without compiler updates**: `??` (C# 2.0), `?.` (C# 6.0), `nameof` (C# 6.0), and `is` pattern matching (C# 7.0), that is, syntax up to C# 7.3, are the upper baseline.
- **.NET Framework with `LangVersion` raised**: `??=`, `!`, target-typed `new`, collection expressions for arrays and `List<T>`, primary constructors, and `with` on a mutable `struct` or a positional `record struct` become available (confirmed against `net48`). `^`, `..`, `init`, `with` on a type with `init` accessors (a `record` class or a `readonly record struct`), and `required` remain unusable until the missing BCL types are defined.
- **.NET 5 to 6 (C# 9 to 10)**: the C# 9 to 10 features covered in this article are available, including the supporting BCL types they need.
- **.NET 7 (C# 11) and later**: `required` properties are available.
- **.NET 8 (C# 12) and later**: collection expressions and primary constructors are available.

Compiling against `net48` showed that **whether a construct is a pure language feature cannot be inferred from how it looks**.
`with` reads like an operator yet requires `IsExternalInit` on a type with `init` accessors, while larger additions such as primary constructors and collection expressions require no BCL type at all.

The reliable way to tell whether raising `LangVersion` is enough, or whether types must be supplied, is to **compile against the target framework and see**.
The compiler names the missing types in `CS0518` / `CS0656`, which can then be defined directly.

---

## Environment tested

- Tested on: .NET SDK 10.0.302 / .NET Framework 4.8.9337.0 / Windows 11
- Target control / feature: C# 8.0 to 12 operators (`??=`, `!`, `^`, `..`, `with`) and initialization syntax sugar (`init`, target-typed `new`, `required`, collection expressions, primary constructors)
- How it was measured: the two compatibility tables were measured with the `CSharpFrameworkMatrixScene` scene in `tools/screenshot-capture`.
  The tables in this article record **what actually compiled**.
  Each construct was compiled against `net48` with `LangVersion` raised step by step from 7.3 to find the minimum the compiler accepts, and with `LangVersion=latest` to determine whether the BCL supplies the types it needs.
  For `^` and `..`, the compiled output was also executed on .NET Framework to confirm the returned values.
  The error messages at the top were confirmed by building for `net48` with .NET SDK 10.0.402.
