| where the binding is written | Header | Visibility | IsReadOnly | System.Windows.Data trace |
|---|---|---|---|---|
| plain &#123;Binding&#125; | null | Visible | False | Error 2 ×3 (DataGridTextColumn) |
| RelativeSource AncestorType=DataGrid | null | Visible | False | Error 4 ×3 (DataGridTextColumn) |
| ElementName to an element outside the DataGrid | null | Visible | False | Error 2 ×3 (DataGridTextColumn) |
| ElementName=Grid | null | Visible | False | Error 2 ×3 (DataGridTextColumn) |
| BindingProxy (Freezable) | \"Price (JPY)\" | Collapsed | True | (none) |
| BindingProxy placed in DataGrid.Resources | \"Price (JPY)\" | Collapsed | True | (none) |
| proxy derived from DependencyObject | null | Visible | False | Error 2 (PlainDependencyObjectProxy) |
| x:Reference to an element before the DataGrid | \"Price (JPY)\" | Collapsed | True | (none) |
| x:Reference to an element after the DataGrid | \"Price (JPY)\" | Collapsed | True | (none) |
| x:Reference to the parent StackPanel | XamlParseException on load (cyclical dependency in MarkupExtension.ProvideValue) | - | - | (none) |
| x:Reference to the DataGrid itself | XamlParseException on load (cyclical dependency in MarkupExtension.ProvideValue) | - | - | (none) |
| code-behind, Source = ViewModel | \"Price (JPY)\" | Collapsed | True | (none) |
| TextBlock placed in Header, &#123;Binding&#125; inside | TextBlock.Text=\"\" | - | - | Error 40 (TextBlock) |
| TextBlock placed in Header, RelativeSource AncestorType=DataGrid inside | TextBlock.Text=\"Price (JPY)\" | - | - | (none) |
