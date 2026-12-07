| 構成 | シンボル | ビルドの結果 |
|---|---|---|
| namespace System.Linq、暗黙定義あり | NETCOREAPP が定義される | ビルド成功 |
| namespace System.Linq + &lt;DisableImplicitFrameworkDefines&gt;true | NETCOREAPP が定義されない | CS0121（呼び出しがあいまい） |
| namespace MyPolyfills、using を残す | NETCOREAPP が定義される | CS0246（名前空間が見つからない） |
| namespace Company.Polyfills（Company は残る）、using を残す | NETCOREAPP が定義される | CS0234（親の名前空間に存在しない） |
| namespace MyPolyfills、using を消す | NETCOREAPP が定義される | ビルド成功 |
