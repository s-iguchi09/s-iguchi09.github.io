| バインドの書き方 | PriceHeader を変えた後の Header | DataContext を差し替えた後の Header |
|---|---|---|
| 素の &#123;Binding&#125; | null | null |
| RelativeSource AncestorType=DataGrid | null | null |
| ElementName で DataGrid の外の要素を指す | null | null |
| ElementName=Grid | null | null |
| BindingProxy（Freezable） | \"Price (USD)\" | \"Unit price\" |
| BindingProxy を DataGrid.Resources に置く | \"Price (USD)\" | \"Unit price\" |
| DependencyObject を継承したプロキシ | null | null |
| x:Reference で DataGrid の手前の要素を参照 | \"Price (USD)\" | \"Unit price\" |
| x:Reference で DataGrid の後ろの要素を参照 | \"Price (USD)\" | \"Unit price\" |
| x:Reference で親の StackPanel を参照 | - | - |
| x:Reference で DataGrid 自身を参照 | - | - |
| コードビハインドで Source に ViewModel | \"Price (USD)\" | \"Price (USD)\" |
| Header に TextBlock を置き、その中で &#123;Binding&#125; | TextBlock.Text=\"\" | TextBlock.Text=\"\" |
| Header に TextBlock を置き、その中で RelativeSource AncestorType=DataGrid | TextBlock.Text=\"Price (USD)\" | TextBlock.Text=\"Unit price\" |
