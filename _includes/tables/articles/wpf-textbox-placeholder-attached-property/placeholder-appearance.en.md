| method | offset from typed text, default theme | offset, Fluent theme | BorderBrush changes on focus | Fluent clear button | click on the placeholder focuses the TextBox |
|---|---|---|---|---|---|
| TextBlock, trigger on TextBox.Text | (0, 0) | (-10, -5) | yes | present | yes |
| TextBlock without IsHitTestVisible=False | (0, 0) | (-10, -5) | yes | present | no |
| ControlTemplate | (0, 0) | (0, 0) | no | absent | yes |
| attached property (Adorner) | (0, 0) | (0, 0) | yes | present | yes |
| Microsoft Learn sample (Adorner) | (-2, 0) | (-2, 0) | yes | present | no |
