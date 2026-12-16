| バインドの書き方 | 読み込んだ直後の Header | DataContext を差し替えた後の Header |
|---|---|---|
| 素の &#123;Binding&#125; | null | null |
| BindingProxy（Freezable） | \"Price (JPY)\" | \"Unit price\" |
| x:Reference で DataGrid の手前の要素を参照 | \"Price (JPY)\" | \"Unit price\" |
| x:Reference で DataGrid 自身を参照 | 読み込みで XamlParseException（MarkupExtension.ProvideValue の循環する依存関係） | - |
