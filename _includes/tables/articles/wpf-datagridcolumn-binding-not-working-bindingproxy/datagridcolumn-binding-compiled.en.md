| where the binding is written | Header right after loading | Header after DataContext is replaced |
|---|---|---|
| plain &#123;Binding&#125; | null | null |
| BindingProxy (Freezable) | \"Price (JPY)\" | \"Unit price\" |
| x:Reference to an element before the DataGrid | \"Price (JPY)\" | \"Unit price\" |
| x:Reference to the DataGrid itself | XamlParseException on load (cyclical dependency in MarkupExtension.ProvideValue) | - |
