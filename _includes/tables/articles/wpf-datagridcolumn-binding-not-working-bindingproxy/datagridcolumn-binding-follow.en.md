| where the binding is written | Header after PriceHeader changes | Header after DataContext is replaced |
|---|---|---|
| plain &#123;Binding&#125; | null | null |
| RelativeSource AncestorType=DataGrid | null | null |
| ElementName to an element outside the DataGrid | null | null |
| ElementName=Grid | null | null |
| BindingProxy (Freezable) | \"Price (USD)\" | \"Unit price\" |
| BindingProxy placed in DataGrid.Resources | \"Price (USD)\" | \"Unit price\" |
| proxy derived from DependencyObject | null | null |
| x:Reference to an element before the DataGrid | \"Price (USD)\" | \"Unit price\" |
| x:Reference to an element after the DataGrid | \"Price (USD)\" | \"Unit price\" |
| x:Reference to the parent StackPanel | - | - |
| x:Reference to the DataGrid itself | - | - |
| code-behind, Source = ViewModel | \"Price (USD)\" | \"Price (USD)\" |
| TextBlock placed in Header, &#123;Binding&#125; inside | TextBlock.Text=\"\" | TextBlock.Text=\"\" |
| TextBlock placed in Header, RelativeSource AncestorType=DataGrid inside | TextBlock.Text=\"Price (USD)\" | TextBlock.Text=\"Unit price\" |
