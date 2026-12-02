---
layout: article-en
title: "WPF IsDirty: Detect Unsaved Changes Before Closing a Window"
date: 2026-12-02
category: WPF
image: /images/articles/wpf-unsaved-changes-isdirty-close-confirm/datagrid-editing-before-close.png
excerpt: "A change-flag IsDirty rises on load, stays set after a revert, and misses edits to saved added rows; × and Alt+F4 skip pending input. Commit it, then compare."
---

## Overview

A screen that edits a list should ask "Discard unsaved changes and close?" when the user tries to close the window without saving.
A common way to do this is to put an `IsDirty` property on the view model and set it to `true` whenever something changes.

That approach hides two kinds of mistakes.
The first is that `IsDirty` ends up meaning "a change notification arrived" rather than "the data differs from what was saved".
This is why it becomes `true` after merely loading, stays `true` after a value is changed back, and does not become `true` after editing a row that was added and then saved.
The second is that when the window is closed with the × button or Alt+F4, the user's input has not yet reached the view model.
Input that has not arrived is not reflected in `IsDirty`, so if nothing else has changed, the window closes without asking and the input is lost.

This article measures both problems, then implements, in MVVM, an `IsDirty` that compares against the values at the time of the last save and a step that commits pending input before the closing check.

---

## Prerequisites and Environment

- Framework: WPF on .NET 8 or later is assumed (.NET 8 and 9 reached end of support by November 2026, so use .NET 10 or later for new projects; [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)). The behavior was measured only in the environment below; .NET 8, .NET 9, and .NET Framework 4.8 were not measured
- Language: C# 12 or later (the code uses collection expressions `[]`; C# 12 is the default language version for .NET 8), with nullable reference types enabled
- Architecture: MVVM. The view model base class `ObservableObject` (whose `SetProperty` raises `PropertyChanged` only when the value changes) is a minimal hand-written implementation with no external library. The view's code-behind contains only `InitializeComponent`
- Closing check: the `IClosingGuard` interface and the `ClosingGuard` attached property from [WPF Window.Closing: Why e.Cancel Has No Effect After await, and How to Close Again Safely](/articles/wpf-window-closing-async-cancel/). The confirmation dialog is shown through `IDialogService.Confirm` from [WPF MVVM Dialogs: A Minimal IDialogService and the Owner and Result Pitfalls](/articles/wpf-mvvm-dialog-service/)
- Verified on: .NET 10 / Windows 11. Measurements were taken with a scene in `tools/screenshot-capture` that runs the same types as the code in this article

---

## Problem

The example is a screen that edits a list of customers in a `DataGrid` and also lets the user edit the selected row's name in a `TextBox` above it.
A commonly seen `IsDirty` subscribes to the collection's `CollectionChanged` and to each row's `PropertyChanged`, and sets itself to `true` when a notification arrives.

```csharp
public sealed class FlagLedgerViewModel : ObservableObject
{
    private bool _isDirty;

    public FlagLedgerViewModel()
    {
        // Raised when a row is added or removed.
        Customers.CollectionChanged += (_, _) => IsDirty = true;
    }

    public ObservableCollection<Customer> Customers { get; } = [];

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public void Load(IEnumerable<CustomerState> states)
    {
        foreach (CustomerState state in states)
        {
            var customer = new Customer { Name = state.Name, Email = state.Email };
            // Raised when a loaded row changes.
            customer.PropertyChanged += (_, _) => IsDirty = true;
            Customers.Add(customer);
        }
    }

    public void Save() => IsDirty = false;
}
```

`Customer` is an `ObservableObject` with `Name` and `Email`, defined in the complete implementation.
`CustomerState` is a pair of values (a `record`) used for loading and saving, defined in the first obstacle.

This `IsDirty` becomes `true` before the user has done anything, yet can stay `false` after the user edits a row that was added and then saved.
On top of that, with no other changes pending, editing a name cell and pressing × while the cell is still in edit mode leaves `IsDirty` `false`, so the window closes without a prompt and the input is lost.
The figure below shows the screen just before × is pressed.

<figure class="article-figure">
  <img src="/images/articles/wpf-unsaved-changes-isdirty-close-confirm/datagrid-editing-before-close.png" alt="The Customers window. The Name cell in the first DataGrid row is in edit mode with tanaka typed in it, while the Name TextBox above still shows Sato" width="406" height="213" loading="lazy">
  <figcaption>The Name cell of the first DataGrid row in edit mode with tanaka typed. The TextBox above, bound to the same row, still shows Sato because the input has not reached the view model. The screen uses the XAML from the complete implementation and the CustomerLedgerViewModel that compares with the saved values. Captured on .NET 10 / Windows 11.</figcaption>
</figure>

Two mistakes overlap in this symptom: what `IsDirty` means, and when input reaches the view model.
The sections below deal with them in order.

---

## First Obstacle: A Flag Records That a Notification Arrived, Not That the Data Differs From the Save

The `FlagLedgerViewModel` above, a variant that adds `IsDirty = false;` at the end of `Load`, and a variant that compares against the values at the time of the last save (shown later) were each loaded with three rows, given the same operation, and then had `IsDirty` read.

{% include tables/articles/wpf-unsaved-changes-isdirty-close-confirm/isdirty-by-implementation.en.md %}

Each row is the result of applying only that operation to a fresh view model that has just loaded three rows. The third column was measured with the `CustomerLedgerViewModel` from the complete implementation (its `IsDirty` is the same as the code below). Measured on .NET 10 / Windows 11.
{: .table-caption}

The flag approach has three faults.

- **Loading raises it.** In the "load only" row, the flag was `True`. Rows are loaded with `Customers.Add` after the subscription, so loading itself raises `CollectionChanged`. Resetting the flag to `false` at the end of loading fixes this row (second column)
- **Changing a value back does not lower it.** In the "change a name, then change it back" row, both flag variants stayed `True`. The flag only counts change notifications; it never checks whether the values match the last save
- **Edits to added rows are missed.** In the last row, both flag variants were `False`. Only the rows loaded in `Load` are subscribed to `PropertyChanged`; a row added later with `Add` is not. The addition itself raises the flag through `CollectionChanged`, but once saving lowers it, nothing watches the added row

Closing the third gap with subscriptions means subscribing to added rows inside `CollectionChanged`, unsubscribing removed rows, and handling `Reset` replacements and nested objects inside a row, so the number of paths keeps growing.
Instead of tracking paths, keep a copy of the values at the time of the last save and compare it with the current values on every check.
The third column of the table is that implementation: every operation in the table was judged by its difference from the save, changing a value back gave `False`, and editing an added row gave `True`.

```csharp
public sealed record CustomerState(string Name, string Email);

public sealed class CustomerLedgerViewModel : ObservableObject
{
    private IReadOnlyList<CustomerState> _saved = [];

    public ObservableCollection<Customer> Customers { get; } = [];

    // Compare the current values with the values at the last save.
    public bool IsDirty => !TakeSnapshot().SequenceEqual(_saved);

    public void Load(IEnumerable<CustomerState> states)
    {
        Customers.Clear();
        foreach (CustomerState state in states)
        {
            Customers.Add(new Customer { Name = state.Name, Email = state.Email });
        }

        _saved = TakeSnapshot();
    }

    public void Save()
    {
        // Write to a file or other storage here.
        _saved = TakeSnapshot();
    }

    private List<CustomerState> TakeSnapshot() =>
        Customers.Select(c => new CustomerState(c.Name, c.Email)).ToList();
}
```

Because `CustomerState` is a `record`, `SequenceEqual` compares each row's `Name` and `Email` by value.
The current values are captured at the end of both loading and saving, so "load only" gives `False`.
`SequenceEqual` also compares order, so, as the "move the first row to the end" row (`Customers.Move(0, 2)`) shows, reordering rows within the collection also counts as a change.
This code is an excerpt of the `CustomerLedgerViewModel` in the complete implementation; putting both in one project duplicates the types.

Only values included in `CustomerState` are compared.
A record's equality compares each member with that member type's `Equals` and does not descend into nested objects ([value equality of records](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/records#value-equality); per the reference, not measured in this article).
A `List<T>` or array in `CustomerState` is compared by reference, so make nested values `record`s or split them into strings and numbers.

---

## Second Obstacle: With × and Alt+F4, the Input Has Not Reached the View Model

Even with the `IsDirty` from the first obstacle used in the closing check, pressing × in the state shown in the problem figure produces no prompt.
The default `UpdateSourceTrigger` of a `TextBox.Text` binding is `LostFocus`, so the input is sent to the source when focus leaves the box ([UpdateSourceTrigger reference](https://learn.microsoft.com/en-us/dotnet/api/system.windows.data.binding.updatesourcetrigger), [Controlling When TextBox Input Reaches the Source with UpdateSourceTrigger in WPF](/articles/wpf-textbox-updatesourcetrigger-binding-timing/)).
With the default binding, a `DataGrid` cell in edit mode also does not update its source until the cell and row edits are committed ([Why a WPF DataGrid Edit Does Not Reach the ViewModel When Save Is Clicked, and How to Use CommitEdit](/articles/wpf-datagrid-edit-not-committed-on-save/)).

The window from this article was closed with input still pending, and the values were read at the moment `ClosingGuard` asked the view model to decide.
The × button was reproduced by sending the same `WM_SYSCOMMAND` (`SC_CLOSE`) that the window receives when the button is pressed ([WM_SYSCOMMAND reference](https://learn.microsoft.com/en-us/windows/win32/menurc/wm-syscommand)).
Closing while the window is inactive was reproduced by activating another window of the same app and then sending the same message.
The confirmation dialog was a fake that counts calls and answers "do not discard" (`false`).

{% include tables/articles/wpf-unsaved-changes-isdirty-close-confirm/close-with-pending-input.en.md %}

The view model uses the `IsDirty` that compares with the saved values, and input was typed with the first row (`Name` = `"Sato"`) selected. The cell was put into edit mode with `DataGrid.BeginEdit`, and characters were typed through the InputManager (no IME). Only Alt+F4 was pressed through OS input (`SendInput`). The "other window" was a WPF window of the same app, made `Topmost` and activated. Values "at the check" were read by a handler called after `ClosingGuard`'s `Closing` handler, and the focus "when Closing was raised" by a handler called before it. Measured on .NET 10 / Windows 11.
{: .table-caption}

In the rows where `PendingEdits.Commit` before the check is "no", typing `"Satox"` into the `TextBox` with the default binding, or `"tanaka"` into the `DataGrid` cell, still left the view model's `Name` as `"Sato"` at the check, and `IsDirty` was `False`.
No prompt appeared, and the window closed.
As the "keyboard focus when Closing was raised" column shows, with × and Alt+F4, focus was still in the `TextBox` that received the input when `Closing` was raised.
With these two ways of closing, neither the `LostFocus` update nor the `DataGrid` row commit (the update of the source) happened.
In the rows closed while another window of the same app was active, keyboard focus had moved to the other window, yet neither the detail `TextBox` input nor the `DataGrid` cell input had arrived.
Keyboard focus merely leaving the window did not send the input to the source (the relation to logical focus was not measured).

Writing `UpdateSourceTrigger=PropertyChanged` on a binding updates the source on every keystroke, so the input reached the view model by the check and the prompt appeared.
This held for both the detail `TextBox` and the `DataGrid` column binding.
However, the setting must be written on every binding, and every new input field is another place to forget it.
It also does not end the `DataGrid` row edit (see the caveats of the DataGrid article).

The approach taken here is to commit all input left in the view immediately before the closing check.
For the focused `TextBox`, call `UpdateSource` on its binding; for each `DataGrid`, call `CommitEdit(DataGridEditingUnit.Row, true)` to commit through the row.

```csharp
public static class PendingEdits
{
    /// <summary>
    /// Commits input left in the view to the source (the view model).
    /// Returns false if a DataGrid has a row that cannot be committed.
    /// </summary>
    public static bool Commit(Window window)
    {
        // × and Alt+F4 do not move focus, so push the LostFocus binding here.
        // Look up logical focus, which remains even when the window is inactive.
        if (FocusManager.GetFocusedElement(window) is TextBox box)
        {
            BindingOperations.GetBindingExpression(box, TextBox.TextProperty)?.UpdateSource();
        }

        // Commit the rows being edited. Keep committing the other DataGrids even if one fails.
        bool committed = true;
        foreach (DataGrid grid in FindDescendants<DataGrid>(window))
        {
            committed &= grid.CommitEdit(DataGridEditingUnit.Row, true);
        }

        return committed;
    }

    private static IEnumerable<T> FindDescendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);
            if (child is T found)
            {
                yield return found;
            }

            foreach (T descendant in FindDescendants<T>(child))
            {
                yield return descendant;
            }
        }
    }
}
```

The `TextBox` is found through the logical focus kept in the window's focus scope (`FocusManager.GetFocusedElement`), not through keyboard focus (`Keyboard.FocusedElement`).
Only one element on the entire desktop has keyboard focus, and it leaves the window when the window becomes inactive, but logical focus remains ([Focus overview](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/focus-overview)).
As the "yes" rows for "SC_CLOSE while another window of the same app is active" show, this lookup delivered the detail `TextBox` input even when the window was closed while inactive (the `DataGrid` cell is also covered by the `CommitEdit` that follows).
While a `DataGrid` cell is being edited, logical focus is on the cell's editing `TextBox`, so both its `UpdateSource` and `CommitEdit` are called.
Which of the two delivered the value was not isolated, but the DataGrid article measured that `CommitEdit(DataGridEditingUnit.Row, true)` alone updates the source.
The `&=` keeps committing the remaining `DataGrid`s even when one cannot be committed.

`PendingEdits` is a view-side component that touches controls directly, and the view model never calls it.
It is called from `ClosingGuard.OnClosing`: add the following `if` statement right after the `e.Cancel = true;` commented `// stop before the first await` (the line before `bool? dialogResult = …`).

```csharp
        e.Cancel = true; // stop before the first await

        // Before the check, commit input left in the view. Do not close if it cannot be committed.
        if (!PendingEdits.Commit(window))
        {
            return;
        }
```

The commit is placed inside `ClosingGuard` instead of a separate `Closing` handler to guarantee that it finishes before the check.
As the "yes" rows of the table show, input in both the default-binding detail `TextBox` and the `DataGrid` cell reached the view model by the check with each of the three measured ways of closing; `IsDirty` became `True` and the prompt appeared.
With nothing typed, `IsDirty` stayed `False` even with the commit added, and the window closed without a prompt.

---

## Complete Implementation

The view model is the `CustomerLedgerViewModel` from the first obstacle, now implementing `IClosingGuard` so that it shows the confirmation dialog only when there are changes.
`ObservableObject` and `Customer` are defined here as well.

```csharp
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}

public sealed class Customer : ObservableObject
{
    private string _name = "";
    private string _email = "";

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }
}

public sealed record CustomerState(string Name, string Email);

public sealed class CustomerLedgerViewModel : ObservableObject, IClosingGuard
{
    private readonly IDialogService _dialogService;
    private IReadOnlyList<CustomerState> _saved = [];
    private Customer? _selectedCustomer;

    public CustomerLedgerViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
    }

    public ObservableCollection<Customer> Customers { get; } = [];

    public Customer? SelectedCustomer
    {
        get => _selectedCustomer;
        set => SetProperty(ref _selectedCustomer, value);
    }

    // Compare the current values with the values at the last save.
    public bool IsDirty => !TakeSnapshot().SequenceEqual(_saved);

    public void Load(IEnumerable<CustomerState> states)
    {
        Customers.Clear();
        foreach (CustomerState state in states)
        {
            Customers.Add(new Customer { Name = state.Name, Email = state.Email });
        }

        _saved = TakeSnapshot();
        SelectedCustomer = Customers.FirstOrDefault();
    }

    public void Save()
    {
        // Write to a file or other storage here.
        _saved = TakeSnapshot();
    }

    public Task<bool> CanCloseAsync()
    {
        bool canClose = !IsDirty
            || _dialogService.Confirm(this, "Discard unsaved changes and close?", "Customers");
        return Task.FromResult(canClose);
    }

    private List<CustomerState> TakeSnapshot() =>
        Customers.Select(c => new CustomerState(c.Name, c.Email)).ToList();
}
```

`CanCloseAsync` returns `true` without asking when there are no changes, and otherwise returns the answer from the confirmation dialog.
The confirmation finishes synchronously, so the result is returned with `Task.FromResult`.
The confirmation dialog in the measurements was a fake that returns `false` immediately.
Whether the window closes again when OK is chosen in a real `IDialogService` that shows a `MessageBox` was not measured.

The view sets `ClosingGuard.IsEnabled` to `True` and binds both the detail `TextBox` and the `DataGrid` to the same view model.
`local` is the namespace that contains `ClosingGuard`.

```xml
<Window x:Class="Sample.CustomerLedgerWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:local="clr-namespace:Sample"
        Title="Customers" Width="420" Height="220"
        local:ClosingGuard.IsEnabled="True">
  <DockPanel Margin="8">
    <DockPanel DockPanel.Dock="Top" Margin="0,0,0,8">
      <TextBlock Text="Name" Width="50" VerticalAlignment="Center" />
      <TextBox x:Name="nameBox" Text="{Binding SelectedCustomer.Name}" />
    </DockPanel>
    <DataGrid x:Name="grid" ItemsSource="{Binding Customers}"
              SelectedItem="{Binding SelectedCustomer}"
              AutoGenerateColumns="False" CanUserAddRows="False">
      <DataGrid.Columns>
        <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="*" />
        <DataGridTextColumn Header="Email" Binding="{Binding Email}" Width="2*" />
      </DataGrid.Columns>
    </DataGrid>
  </DockPanel>
</Window>
```

The measurements loaded the same XAML without `x:Class` and the namespace declarations through `XamlReader`, and set the `DataContext` to a `CustomerLedgerViewModel`.
In an application, `App.OnStartup` creates the view model, calls `Load`, sets it as the window's `DataContext`, and then calls `Show`.
The code-behind needs only `InitializeComponent`.

---

## Caveats

- **The comparison copies every row on each call.** Each read of `IsDirty` builds a `CustomerState` for every row, so the cost grows with the row count. Reading it only for the closing check or when a Save button is pressed means few calls, but the cost of reading it on every keystroke (for example, to show `*` in the title) was not measured
- **`IsDirty` does not raise change notifications.** It is a computed property, so `PropertyChanged` is never raised for it. To bind it to a title or to a Save button's enabled state, raise the `IsDirty` change from each row's `PropertyChanged` and from the collection's `CollectionChanged`, and also when `Load` and `Save` retake the saved values (`Load` raises `CollectionChanged` before the saved values are retaken, and `Save` changes neither the rows nor the collection, so row and collection notifications alone leave the display stale after a load or a save; this follows from the code and was not measured in this article). Forgetting to subscribe to added rows then misses a notification, but the comparison itself still checks against the saved values, so the result of the closing check does not change
- **Only the `Binding` on `Text` of the `TextBox` with logical focus and the `DataGrid` rows are committed.** A `TextBox` with a `MultiBinding` is not committed (`GetBindingExpression` returns only a `BindingExpression`, and `null` for a `MultiBinding`; [BindingOperations.GetBindingExpression](https://learn.microsoft.com/en-us/dotnet/api/system.windows.data.bindingoperations.getbindingexpression); per the reference, not measured in this article). Closing with input left in other fields, such as the text of an `IsEditable` `ComboBox` or the text field of a `DatePicker`, was not measured. A binding with `UpdateSourceTrigger=Explicit` was sent to the source, because `UpdateSource` is called (the last row of the table). For a field that uses `Explicit` to decide when to send, the input stays written to the view model even when the close is cancelled at the prompt (the last row of the table, where the prompt answered "do not discard"). Screens with more than one `DataGrid` were not measured
- **`TextBox` input that fails to commit, or is never committed, is not detected.** If `Commit` is called by the closing check while a `TextBox` outside the `DataGrid` (such as the detail `TextBox`) bound to a numeric property holds text that cannot be converted, `UpdateSource` cannot update the source, yet `Commit` returns `true` (the return value depends only on the `DataGrid`'s `CommitEdit` results). Also, `ToolBar` is a focus scope by default ([FocusManager class](https://learn.microsoft.com/en-us/dotnet/api/system.windows.input.focusmanager)), so a `TextBox` inside a `ToolBar` is not returned as the window's logical focus and is left out of the commit. The conversion case was checked in the measurement scene, in a window without a `DataGrid`, by typing `abc` into a `TextBox` bound with the default binding to an `int` property and calling only `Commit`, without closing: the source kept its value, `Commit` returned `true`, and `Validation.GetHasError` was already `True` right after `Commit` returned, with neither `ValidatesOnExceptions` nor a `ValidationRule`. The `ToolBar` case follows from the code and the reference and was not measured in this article. To stop the close when a conversion fails, `Commit` needs a check, after `UpdateSource` is called, that returns `false` when `Validation.GetHasError` is `true` for any element in the window (a `TextBox` that focus left after a failed conversion has no logical focus, so checking only the `TextBox` on which `UpdateSource` was called misses it). This check catches only failures that became validation errors; a custom converter whose `ConvertBack` returns `Binding.DoNothing` neither updates the source nor creates a validation error, so it is not caught ([BindingExpression.cs](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs); neither case was measured in this article). For a binding without an `UpdateSourceExceptionFilter`, turning an exception thrown by a setter into a validation error requires `ValidatesOnExceptions=True` on the binding (or an `ExceptionValidationRule` in `ValidationRules`) when the binding is not part of a `BindingGroup` ([Binding.ValidatesOnExceptions](https://learn.microsoft.com/en-us/dotnet/api/system.windows.data.binding.validatesonexceptions); one that is part of a `BindingGroup` gets the validation error without either, per [BindingExpression.cs in the WPF source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpression.cs); not measured in this article). Input left in a `TextBox` inside a `ToolBar` is never sent by `UpdateSource` and never validated, so this check does not detect it either
- **The ways of closing measured are three: × (`SC_CLOSE`), Alt+F4, and `SC_CLOSE` while another window of the same app is active.** Closing through a `Close` command assigned to a `Menu` or `ToolBar` (the path where `ClosingGuard`'s `CommandBinding` calls `Close`), closing while another app is active, and closing from the taskbar were not measured
- **When a row cannot be committed, `Commit` returns `false` and the close is stopped.** `CommitEdit` returns `false` for a row with input that cannot be converted to the property type (measured in the third obstacle of the [DataGrid article](/articles/wpf-datagrid-edit-not-committed-on-save/)). The columns in this article are all strings, so this case was not measured on this screen. Whether to show a message explaining why the window did not close depends on the screen
- **Closes that do not raise `Closing`, or that ignore its cancellation, are not covered.** The [Window.Closing article](/articles/wpf-window-closing-async-cancel/) measured that closing the `Owner` window does not raise `Closing` on the owned window, and that the check has no effect under `Application.Shutdown` (including the shutdown that closes the remaining windows when `ShutdownMode` is `OnMainWindowClose`). The reference states that `Closing` is not raised when the user logs off or shuts down Windows ([Window.Closing event](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.closing); not measured in this article)

---

## Summary

The confirmation fails to appear for two reasons: `IsDirty` means "a change notification arrived" rather than "the data differs from the last save", and when the window is closed with × or Alt+F4, the input has not yet reached the view model.
The flag approach was raised by loading, stayed raised after a value was changed back, and missed edits to a row that was added and saved.
Both the default-binding `TextBox` and the `DataGrid` cell in edit mode still held the original value at the check with every way of closing that was measured.

Compute `IsDirty` by keeping the values at load and save time as a list of `record`s and comparing them with the current values on each check.
For the closing check, call `PendingEdits.Commit` inside `ClosingGuard` immediately before the check to commit the `TextBox` with logical focus and the `DataGrid` rows.
With both in place, input left in the detail `TextBox` or a `DataGrid` cell produced a prompt exactly when there were changes, whether the window was closed with ×, Alt+F4, or `SC_CLOSE` while another window of the same app was active.

---

## Related Articles

- [WPF Window.Closing: Why e.Cancel Has No Effect After await, and How to Close Again Safely](/articles/wpf-window-closing-async-cancel/)
- [WPF MVVM Dialogs: A Minimal IDialogService and the Owner and Result Pitfalls](/articles/wpf-mvvm-dialog-service/)
- [Why a WPF DataGrid Edit Does Not Reach the ViewModel When Save Is Clicked, and How to Use CommitEdit](/articles/wpf-datagrid-edit-not-committed-on-save/)
- [Controlling When TextBox Input Reaches the Source with UpdateSourceTrigger in WPF](/articles/wpf-textbox-updatesourcetrigger-binding-timing/)
- [WPF SelectedItem Master-Detail: Canceling Edits with a Copy or IEditableObject](/articles/wpf-master-detail-edit-cancel-selecteditem/)
