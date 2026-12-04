| layout | measured element | ActualWidth | ActualHeight | DesiredSize (width x height) | LayoutSlot (width x height) |
|---|---|---|---|---|---|
| Grid | TextBox | 320 | 160 | 37.7 x 18 | 320 x 160 |
| Grid, TextBox HorizontalAlignment=Left | TextBox | 37.7 | 160 | 37.7 x 18 | 320 x 160 |
| Grid, implicit Style sets HorizontalAlignment=Left | TextBox | 37.7 | 160 | 37.7 x 18 | 320 x 160 |
| Grid, TextBox Width=100 | TextBox | 100 | 160 | 100 x 18 | 320 x 160 |
| Grid, TextBox MaxWidth=100 | TextBox | 100 | 160 | 37.7 x 18 | 320 x 160 |
| Grid, column Width=Auto | TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| StackPanel Orientation=Horizontal | TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| Grid Auto \| \* (label Name: in the Auto column), TextBox in the \* column | TextBox | 277.7 | 160 | 37.7 x 18 | 277.7 x 160 |
| StackPanel (Vertical) | TextBox | 320 | 18 | 37.7 x 18 | 320 x 18 |
| DockPanel: TextBox, then Button Dock=Right | TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| DockPanel: TextBox, then Button Dock=Right | Button | 282.3 | 160 | 49.9 x 20 | 282.3 x 160 |
| DockPanel: Button Dock=Right, then TextBox | TextBox | 270.1 | 160 | 37.7 x 18 | 270.1 x 160 |
| StackPanel Horizontal &gt; Grid \* \| \* | Grid | 108.4 | 160 | 108.4 x 18 | 108.4 x 160 |
| StackPanel Horizontal &gt; Grid \* \| \* | TextBox in column 1 | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| StackPanel Horizontal &gt; Grid \* \| \* | TextBox in column 2 | 70.7 | 160 | 70.7 x 18 | 70.7 x 160 |
| Grid HorizontalAlignment=Left, \* \| \* | Grid | 108.4 | 160 | 108.4 x 18 | 320 x 160 |
| Grid HorizontalAlignment=Left, \* \| \* | TextBox in column 1 | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| Grid HorizontalAlignment=Left, \* \| \* | TextBox in column 2 | 70.7 | 160 | 70.7 x 18 | 70.7 x 160 |
| Grid \* \| \* | Grid | 320 | 160 | 108.4 x 18 | 320 x 160 |
| Grid \* \| \* | TextBox in column 1 | 160 | 160 | 37.7 x 18 | 160 x 160 |
| Grid \* \| \* | TextBox in column 2 | 160 | 160 | 70.7 x 18 | 160 x 160 |
| StackPanel Horizontal, TextWrapping=Wrap | TextBlock | 335.7 | 160 | 335.7 x 16 | 335.7 x 160 |
| ScrollViewer HorizontalScrollBarVisibility=Auto, TextWrapping=Wrap | TextBlock | 335.7 | 143 | 335.7 x 16 | 335.7 x 143 |
| Grid Auto \| \*, TextWrapping=Wrap in the Auto column | TextBlock | 335.7 | 160 | 335.7 x 16 | 335.7 x 160 |
| Grid, TextWrapping=Wrap | TextBlock | 320 | 160 | 286.5 x 31.9 | 320 x 160 |
| Grid Auto \| \*, long TextBlock in the Auto column | TextBlock in the Auto column | 335.7 | 160 | 335.7 x 16 | 335.7 x 160 |
| Grid Auto \| \*, long TextBlock in the Auto column | TextBox in the \* column | 0 | 160 | 0 x 18 | 0 x 160 |
| same, Auto column MaxWidth=120 | TextBlock in the Auto column | 335.7 | 160 | 335.7 x 16 | 120 x 160 |
| same, Auto column MaxWidth=120 | TextBox in the \* column | 200 | 160 | 37.7 x 18 | 200 x 160 |
