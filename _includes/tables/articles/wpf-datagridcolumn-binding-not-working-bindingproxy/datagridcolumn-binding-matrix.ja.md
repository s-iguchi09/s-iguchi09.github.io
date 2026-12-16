| バインドの書き方 | Header | Visibility | IsReadOnly | System.Windows.Data のトレース |
|---|---|---|---|---|
| 素の &#123;Binding&#125; | null | Visible | False | Error 2 ×3 (DataGridTextColumn) |
| RelativeSource AncestorType=DataGrid | null | Visible | False | Error 4 ×3 (DataGridTextColumn) |
| ElementName で DataGrid の外の要素を指す | null | Visible | False | Error 2 ×3 (DataGridTextColumn) |
| ElementName=Grid | null | Visible | False | Error 2 ×3 (DataGridTextColumn) |
| BindingProxy（Freezable） | \"Price (JPY)\" | Collapsed | True | （なし） |
| BindingProxy を DataGrid.Resources に置く | \"Price (JPY)\" | Collapsed | True | （なし） |
| DependencyObject を継承したプロキシ | null | Visible | False | Error 2 (PlainDependencyObjectProxy) |
| x:Reference で DataGrid の手前の要素を参照 | \"Price (JPY)\" | Collapsed | True | （なし） |
| x:Reference で DataGrid の後ろの要素を参照 | \"Price (JPY)\" | Collapsed | True | （なし） |
| x:Reference で親の StackPanel を参照 | 読み込みで XamlParseException（MarkupExtension.ProvideValue の循環する依存関係） | - | - | （なし） |
| x:Reference で DataGrid 自身を参照 | 読み込みで XamlParseException（MarkupExtension.ProvideValue の循環する依存関係） | - | - | （なし） |
| コードビハインドで Source に ViewModel | \"Price (JPY)\" | Collapsed | True | （なし） |
| Header に TextBlock を置き、その中で &#123;Binding&#125; | TextBlock.Text=\"\" | - | - | Error 40 (TextBlock) |
| Header に TextBlock を置き、その中で RelativeSource AncestorType=DataGrid | TextBlock.Text=\"Price (JPY)\" | - | - | （なし） |
