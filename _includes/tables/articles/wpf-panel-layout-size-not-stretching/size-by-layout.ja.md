| レイアウト | 測った要素 | ActualWidth | ActualHeight | DesiredSize（幅 x 高さ） | LayoutSlot（幅 x 高さ） |
|---|---|---|---|---|---|
| Grid | TextBox | 320 | 160 | 37.7 x 18 | 320 x 160 |
| Grid、TextBox に HorizontalAlignment=Left | TextBox | 37.7 | 160 | 37.7 x 18 | 320 x 160 |
| Grid、暗黙のスタイルで HorizontalAlignment=Left | TextBox | 37.7 | 160 | 37.7 x 18 | 320 x 160 |
| Grid、TextBox に Width=100 | TextBox | 100 | 160 | 100 x 18 | 320 x 160 |
| Grid、TextBox に MaxWidth=100 | TextBox | 100 | 160 | 37.7 x 18 | 320 x 160 |
| Grid、列が Width=Auto | TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| StackPanel Orientation=Horizontal | TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| Grid Auto \| \*（Auto 列にラベル Name:）、TextBox は \* 列 | TextBox | 277.7 | 160 | 37.7 x 18 | 277.7 x 160 |
| StackPanel（Vertical） | TextBox | 320 | 18 | 37.7 x 18 | 320 x 18 |
| DockPanel: TextBox、次に Button Dock=Right | TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| DockPanel: TextBox、次に Button Dock=Right | Button | 282.3 | 160 | 49.9 x 20 | 282.3 x 160 |
| DockPanel: Button Dock=Right、次に TextBox | TextBox | 270.1 | 160 | 37.7 x 18 | 270.1 x 160 |
| StackPanel Horizontal &gt; Grid \* \| \* | Grid | 108.4 | 160 | 108.4 x 18 | 108.4 x 160 |
| StackPanel Horizontal &gt; Grid \* \| \* | 1 列目の TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| StackPanel Horizontal &gt; Grid \* \| \* | 2 列目の TextBox | 70.7 | 160 | 70.7 x 18 | 70.7 x 160 |
| Grid に HorizontalAlignment=Left、\* \| \* | Grid | 108.4 | 160 | 108.4 x 18 | 320 x 160 |
| Grid に HorizontalAlignment=Left、\* \| \* | 1 列目の TextBox | 37.7 | 160 | 37.7 x 18 | 37.7 x 160 |
| Grid に HorizontalAlignment=Left、\* \| \* | 2 列目の TextBox | 70.7 | 160 | 70.7 x 18 | 70.7 x 160 |
| Grid \* \| \* | Grid | 320 | 160 | 108.4 x 18 | 320 x 160 |
| Grid \* \| \* | 1 列目の TextBox | 160 | 160 | 37.7 x 18 | 160 x 160 |
| Grid \* \| \* | 2 列目の TextBox | 160 | 160 | 70.7 x 18 | 160 x 160 |
| StackPanel Horizontal、TextWrapping=Wrap | TextBlock | 335.7 | 160 | 335.7 x 16 | 335.7 x 160 |
| ScrollViewer HorizontalScrollBarVisibility=Auto、TextWrapping=Wrap | TextBlock | 335.7 | 143 | 335.7 x 16 | 335.7 x 143 |
| Grid Auto \| \*、Auto 列で TextWrapping=Wrap | TextBlock | 335.7 | 160 | 335.7 x 16 | 335.7 x 160 |
| Grid、TextWrapping=Wrap | TextBlock | 320 | 160 | 286.5 x 31.9 | 320 x 160 |
| Grid Auto \| \*、Auto 列に長い TextBlock | Auto 列の TextBlock | 335.7 | 160 | 335.7 x 16 | 335.7 x 160 |
| Grid Auto \| \*、Auto 列に長い TextBlock | \* 列の TextBox | 0 | 160 | 0 x 18 | 0 x 160 |
| 同上、Auto 列に MaxWidth=120 | Auto 列の TextBlock | 335.7 | 160 | 335.7 x 16 | 120 x 160 |
| 同上、Auto 列に MaxWidth=120 | \* 列の TextBox | 200 | 160 | 37.7 x 18 | 200 x 160 |
