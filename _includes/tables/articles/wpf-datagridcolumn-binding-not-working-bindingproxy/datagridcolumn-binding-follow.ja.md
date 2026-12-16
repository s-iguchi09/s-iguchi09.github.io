| バインドの書き方 | PriceHeader を変えた後の Header | DataContext を差し替えた後の Header |
|---|---|---|
| 素の &#123;Binding&#125; | null | null |
| RelativeSource AncestorType=DataGrid | null | null |
| ElementName=Grid | null | null |
| BindingProxy（Freezable） | \"Price (USD)\" | \"Unit price\" |
| DependencyObject を継承したプロキシ | null | null |
| x:Reference で DataGrid の手前の要素を参照 | \"Price (USD)\" | \"Unit price\" |
| x:Reference で DataGrid 自身を参照 | - | - |
| コードビハインドで Source に ViewModel | \"Price (USD)\" | \"Price (USD)\" |
| Header に TextBlock を置き、その中で &#123;Binding&#125; | TextBlock.Text=\"\" | TextBlock.Text=\"\" |
