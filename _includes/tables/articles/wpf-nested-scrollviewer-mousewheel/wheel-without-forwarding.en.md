| control under the cursor | ScrollableHeight of the inner ScrollViewer | wheel | Handled after leaving the control | inner offset change | outer offset change |
|---|---|---|---|---|---|
| ItemsControl | - | down | False | - | 48 |
| ListBox, 3 items | 0 | down | True | 0 | 0 |
| ListView, 3 items | 0 | down | True | 0 | 0 |
| DataGrid, 3 rows | 0 | down | True | 0 | 0 |
| TreeView, 3 nodes | 0 | down | True | 0 | 0 |
| ListBox, 3 items, VerticalScrollBarVisibility=Disabled | 0 | down | True | 0 | 0 |
| ScrollViewer Height=90 around a tall Border, VerticalScrollBarVisibility=Disabled | 0 | down | True | 0 | 0 |
| ListBox Height=90, 20 items, at the top | 16 | down | True | 3 | 0 |
| ListBox Height=90, 20 items, at the bottom | 16 | down | True | 0 | 0 |
| multi-line TextBox, 2 lines | 0 | down | False | 0 | 48 |
| multi-line TextBox Height=90, 20 lines, at the top | 231.2 | down | True | 48 | 0 |
| multi-line TextBox Height=90, 20 lines, at the bottom | 231.2 | down | False | 0 | 48 |
