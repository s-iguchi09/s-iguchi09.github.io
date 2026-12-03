| 入力した場所 | 閉じ方 | 判定の前の PendingEdits.Commit | 判定時のビューモデルの Name | 判定時の IsDirty | Closing 発生時のキーボードフォーカス | 確認の回数 | ウィンドウ |
|---|---|---|---|---|---|---|---|
| 入力なし | SC\_CLOSE（× と同じ） | なし | \"Sato\" | False | 詳細の TextBox | 0 | 閉じた |
| 詳細の TextBox（既定のバインド）に \"Satox\" | SC\_CLOSE（× と同じ） | なし | \"Sato\" | False | 詳細の TextBox | 0 | 閉じた |
| 詳細の TextBox（既定のバインド）に \"Satox\" | Alt+F4（SendInput） | なし | \"Sato\" | False | 詳細の TextBox | 0 | 閉じた |
| 詳細の TextBox（UpdateSourceTrigger=PropertyChanged）に \"Satox\" | SC\_CLOSE（× と同じ） | なし | \"Satox\" | True | 詳細の TextBox | 1 | 開いたまま |
| DataGrid の編集中のセル（既定のバインド）に \"tanaka\" | SC\_CLOSE（× と同じ） | なし | \"Sato\" | False | DataGrid のセルの TextBox | 0 | 閉じた |
| DataGrid の編集中のセル（列に UpdateSourceTrigger=PropertyChanged）に \"tanaka\" | SC\_CLOSE（× と同じ） | なし | \"tanaka\" | True | DataGrid のセルの TextBox | 1 | 開いたまま |
| DataGrid の編集中のセル（既定のバインド）に \"tanaka\" | Alt+F4（SendInput） | なし | \"Sato\" | False | DataGrid のセルの TextBox | 0 | 閉じた |
| 入力なし | SC\_CLOSE（× と同じ） | あり | \"Sato\" | False | 詳細の TextBox | 0 | 閉じた |
| 詳細の TextBox（既定のバインド）に \"Satox\" | SC\_CLOSE（× と同じ） | あり | \"Satox\" | True | 詳細の TextBox | 1 | 開いたまま |
| 詳細の TextBox（既定のバインド）に \"Satox\" | Alt+F4（SendInput） | あり | \"Satox\" | True | 詳細の TextBox | 1 | 開いたまま |
| DataGrid の編集中のセル（既定のバインド）に \"tanaka\" | SC\_CLOSE（× と同じ） | あり | \"tanaka\" | True | DataGrid のセルの TextBox | 1 | 開いたまま |
| DataGrid の編集中のセル（既定のバインド）に \"tanaka\" | Alt+F4（SendInput） | あり | \"tanaka\" | True | DataGrid のセルの TextBox | 1 | 開いたまま |
| 詳細の TextBox（既定のバインド）に \"Satox\" | 同じアプリの別のウィンドウがアクティブなまま SC\_CLOSE | なし | \"Sato\" | False | 別のウィンドウ | 0 | 閉じた |
| 詳細の TextBox（既定のバインド）に \"Satox\" | 同じアプリの別のウィンドウがアクティブなまま SC\_CLOSE | あり | \"Satox\" | True | 別のウィンドウ | 1 | 開いたまま |
| DataGrid の編集中のセル（既定のバインド）に \"tanaka\" | 同じアプリの別のウィンドウがアクティブなまま SC\_CLOSE | なし | \"Sato\" | False | 別のウィンドウ | 0 | 閉じた |
| DataGrid の編集中のセル（既定のバインド）に \"tanaka\" | 同じアプリの別のウィンドウがアクティブなまま SC\_CLOSE | あり | \"tanaka\" | True | 別のウィンドウ | 1 | 開いたまま |
| 詳細の TextBox（UpdateSourceTrigger=Explicit）に \"Satox\" | SC\_CLOSE（× と同じ） | あり | \"Satox\" | True | 詳細の TextBox | 1 | 開いたまま |
