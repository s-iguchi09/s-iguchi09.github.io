| where the binding is written | Header | Visibility | IsReadOnly | System.Windows.Data trace |
|---|---|---|---|---|
| plain &#123;Binding&#125; | null | Visible | False | Error 2 (DataGridTextColumn) |
| RelativeSource AncestorType=DataGrid | null | Visible | False | Error 4 (DataGridTextColumn) |
| ElementName=Grid | null | Visible | False | Error 2 (DataGridTextColumn) |
| BindingProxy (Freezable) | \"Price (JPY)\" | Collapsed | True | (none) |
| proxy derived from DependencyObject | null | Visible | False | Error 2 (PlainDependencyObjectProxy) |
| x:Reference to an element before the DataGrid | \"Price (JPY)\" | Collapsed | True | (none) |
| x:Reference to the DataGrid itself | XamlParseException on load (cyclical dependency in MarkupExtension.ProvideValue) | - | - | (none) |
| code-behind, Source = ViewModel | \"Price (JPY)\" | Collapsed | True | (none) |
| TextBlock placed in Header, &#123;Binding&#125; inside | TextBlock.Text=\"\" | - | - | Error 40 (TextBlock) |
