| where the input was typed | closed by | PendingEdits.Commit before the check | Name in the view model at the check | IsDirty at the check | keyboard focus when Closing was raised | confirmations | window |
|---|---|---|---|---|---|---|---|
| nothing typed | SC\_CLOSE (same as ×) | no | \"Sato\" | False | detail TextBox | 0 | closed |
| detail TextBox (default binding), typed \"Satox\" | SC\_CLOSE (same as ×) | no | \"Sato\" | False | detail TextBox | 0 | closed |
| detail TextBox (default binding), typed \"Satox\" | Alt+F4 (SendInput) | no | \"Sato\" | False | detail TextBox | 0 | closed |
| detail TextBox (UpdateSourceTrigger=PropertyChanged), typed \"Satox\" | SC\_CLOSE (same as ×) | no | \"Satox\" | True | detail TextBox | 1 | stayed open |
| DataGrid cell being edited (default binding), typed \"tanaka\" | SC\_CLOSE (same as ×) | no | \"Sato\" | False | TextBox in the DataGrid cell | 0 | closed |
| DataGrid cell being edited (UpdateSourceTrigger=PropertyChanged on the column), typed \"tanaka\" | SC\_CLOSE (same as ×) | no | \"tanaka\" | True | TextBox in the DataGrid cell | 1 | stayed open |
| DataGrid cell being edited (default binding), typed \"tanaka\" | Alt+F4 (SendInput) | no | \"Sato\" | False | TextBox in the DataGrid cell | 0 | closed |
| nothing typed | SC\_CLOSE (same as ×) | yes | \"Sato\" | False | detail TextBox | 0 | closed |
| detail TextBox (default binding), typed \"Satox\" | SC\_CLOSE (same as ×) | yes | \"Satox\" | True | detail TextBox | 1 | stayed open |
| detail TextBox (default binding), typed \"Satox\" | Alt+F4 (SendInput) | yes | \"Satox\" | True | detail TextBox | 1 | stayed open |
| DataGrid cell being edited (default binding), typed \"tanaka\" | SC\_CLOSE (same as ×) | yes | \"tanaka\" | True | TextBox in the DataGrid cell | 1 | stayed open |
| DataGrid cell being edited (default binding), typed \"tanaka\" | Alt+F4 (SendInput) | yes | \"tanaka\" | True | TextBox in the DataGrid cell | 1 | stayed open |
| detail TextBox (default binding), typed \"Satox\" | SC\_CLOSE while another window of the same app is active | no | \"Sato\" | False | another window | 0 | closed |
| detail TextBox (default binding), typed \"Satox\" | SC\_CLOSE while another window of the same app is active | yes | \"Satox\" | True | another window | 1 | stayed open |
| DataGrid cell being edited (default binding), typed \"tanaka\" | SC\_CLOSE while another window of the same app is active | no | \"Sato\" | False | another window | 0 | closed |
| DataGrid cell being edited (default binding), typed \"tanaka\" | SC\_CLOSE while another window of the same app is active | yes | \"tanaka\" | True | another window | 1 | stayed open |
| detail TextBox (UpdateSourceTrigger=Explicit), typed \"Satox\" | SC\_CLOSE (same as ×) | yes | \"Satox\" | True | detail TextBox | 1 | stayed open |
