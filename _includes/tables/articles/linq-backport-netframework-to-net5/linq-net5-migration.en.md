| configuration | symbol | build result |
|---|---|---|
| namespace System.Linq, implicit definitions on | NETCOREAPP defined | build succeeded |
| namespace System.Linq + &lt;DisableImplicitFrameworkDefines&gt;true | NETCOREAPP not defined | CS0121 (ambiguous call) |
| namespace MyPolyfills, using left in place | NETCOREAPP defined | CS0246 (namespace not found) |
| namespace Company.Polyfills (Company remains), using left in place | NETCOREAPP defined | CS0234 (not in the parent namespace) |
| namespace MyPolyfills, using removed | NETCOREAPP defined | build succeeded |
