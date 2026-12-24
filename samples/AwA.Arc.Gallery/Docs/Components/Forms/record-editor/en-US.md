---
title: "Record editor"
summary: "Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle."
---

<Demo name="Master-detail invoice editor" />

## When to use

`RecordEditor` — Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.

- Use when you need master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.
- **Validated entity editors**: coordinate labeled inputs, required markers, hints, and error summaries consistently.
- **Master-detail business documents**: edit headers alongside calculated line items with dirty tracking and async save lifecycles.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `columnheader`, `gridcell`.
- **ARIA attributes**: `aria-busy`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `RecordEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowModeToggle` | `bool` | `true` | Shows an Edit / View toggle button in the action bar (default true). |
| `CanNavigateNext` | `bool` | `false` | Enables Next record navigation button. |
| `CanNavigatePrev` | `bool` | `false` | Enables Prev/Next record navigation buttons. |
| `DefaultMode` | `RecordEditorMode` | `RecordEditorMode.Edit` | Initial mode when uncontrolled (default Edit). |
| `DetailTitle` | `string` | `"Line Items"` | Optional title for the detail lines section. |
| `Document` | `RecordDocument?` | `null` | Master-detail document backing header and line records. |
| `HeaderCalculations` | `CalculatedFieldsEngine?` | `null` | Optional dependency-ordered calculation engine run against the header on edit. |
| `HeaderColumns` | `int` | `2` | Number of grid columns for header fields (1..4, default 2). |
| `LineCalculations` | `CalculatedFieldsEngine?` | `null` | Dependency-ordered calculated field engine for lines. |
| `Mode` | `RecordEditorMode?` | `null` | Controlled editor mode (Create, Edit, View). |
| `ShowCloseButton` | `bool` | `true` | Shows the Close button in the action bar (default true). |
| `ShowDetailSection` | `bool` | `true` | Shows the Detail lines section (default true when columns or template are supplied). |
| `Subtitle` | `string?` | `null` | Optional subtitle or document code shown beside the title. |
| `Title` | `string?` | `null` | Title displayed in the editor header bar. |
| `DetailColumns` | `IReadOnlyList<RecordDetailColumnDefinition>` | `[]` | Editable detail grid columns. |
| `HeaderFields` | `IReadOnlyList<RecordFieldDefinition>` | `[]` | Editable header field definitions. |
| `Totals` | `IReadOnlyList<RecordTotalDefinition>` | `[]` | Summary rows with optional currency and Chinese uppercase output. |
| `ActionBarTemplate` | `Func<RecordEditorActionsContext, Node>?` | `null` | Optional custom action bar template. |
| `DetailTemplate` | `Func<RecordEditorDetailContext, Node>?` | `null` | Optional custom detail lines template. |
| `HeaderTemplate` | `Func<RecordDocument, RecordEditorMode, Node>?` | `null` | Optional custom header fields template. |
| `LineCloner` | `Func<IRecordData, IRecordData>?` | `null` | Cloner invoked when duplicating an existing detail line. |
| `LineFactory` | `Func<IRecordData>?` | `null` | Factory invoked when inserting a new detail line. |
| `ModeChanged` | `Action<RecordEditorMode>?` | `null` | Callback invoked when editor mode changes. |
| `OnAfterSave` | `Action<RecordDocument, RecordSaveResult>?` | `null` | Lifecycle hook invoked after a save completes successfully. |
| `OnBeforeSave` | `Func<RecordDocument, CancellationToken, Task<bool>>?` | `null` | Optional guard callback invoked before OnSaveAsync; returning false cancels saving. |
| `OnCancel` | `Action?` | `null` | Optional callback invoked after Cancel passes the unsaved-changes guard. |
| `OnClose` | `Action?` | `null` | Optional callback invoked after Close passes the unsaved-changes guard. |
| `OnDirtyChanged` | `Action<bool>?` | `null` | Lifecycle hook invoked when dirty state toggles. |
| `OnLineDeleted` | `Action<int, IRecordData>?` | `null` | Lifecycle hook invoked when a line is deleted (index, line). |
| `OnLineDuplicated` | `Action<int, IRecordData>?` | `null` | Lifecycle hook invoked when a line is duplicated (newIndex, copy). |
| `OnLineInserted` | `Action<int, IRecordData>?` | `null` | Lifecycle hook invoked when a new line is inserted (index, line). |
| `OnLineLookupSelected` | `Action<IRecordData, int, string, LookupItem>?` | `null` | Lifecycle hook invoked when a lookup item is chosen for a detail line. |
| `OnNavigateNext` | `Action?` | `null` | Optional callback invoked after Next navigation passes the unsaved-changes guard. |
| `OnNavigatePrev` | `Action?` | `null` | Optional callback invoked after Prev navigation passes the unsaved-changes guard. |
| `OnReady` | `Action<RecordEditor>?` | `null` | Optional callback invoked once mounted and ready. |
| `OnRecalculate` | `Action<RecordDocument>?` | `null` | Optional custom recalculation callback invoked after any header/line mutation. |
| `OnSaveAsync` | `Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>?` | `null` | Async persistence handler. |
| `StatusBarTemplate` | `Func<RecordEditorStatusContext, Node>?` | `null` | Optional custom status bar template. |
| `TotalsTemplate` | `Func<RecordEditorTotalsContext, Node>?` | `null` | Optional custom totals summary template. |
| `ValidateRecord` | `Func<RecordDocument, IReadOnlyList<RecordValidationError>>?` | `null` | Optional document-level validation callback returning additional errors. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Errors` | `IReadOnlyList<RecordValidationError>` | `not extracted` | Read-only errors state exposed by the component. |
| `IsDirty` | `bool` | `not extracted` | Read-only is dirty state exposed by the component. |
| `IsUnsavedPromptOpen` | `bool` | `not extracted` | Read-only is unsaved prompt open state exposed by the component. |
| `SaveState` | `RecordSaveState` | `not extracted` | Read-only save state state exposed by the component. |

## Supporting types

### `LookupColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Header` | `string` | `—` | Text data supplied by the consuming application. |
| `Width` | `string?` | `—` | Text data supplied by the consuming application. |
| `AlignEnd` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ValueAccessor` | `Func<LookupItem, string>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `LookupItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Code` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mnemonic` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Fields` | `IReadOnlyDictionary<string, string>?` | `—` | Collection data supplied by the consuming application. |

### `RecordDetailCellContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Column` | `RecordDetailColumnDefinition` | `—` | Structured data supplied by the consuming application. |
| `Line` | `IRecordData` | `—` | Structured data supplied by the consuming application. |
| `LineIndex` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Document` | `RecordDocument` | `—` | Structured data supplied by the consuming application. |
| `Mode` | `RecordEditorMode` | `—` | Structured data supplied by the consuming application. |
| `IsReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Error` | `string?` | `—` | Text data supplied by the consuming application. |
| `SetValue` | `Action<object>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordDetailColumnDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Header` | `string` | `—` | Header / master record data. |
| `Type` | `RecordFieldType` | `—` | Structured data supplied by the consuming application. |
| `Width` | `string?` | `—` | Text data supplied by the consuming application. |
| `AlignEnd` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Required` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `DefaultValue` | `object?` | `—` | Structured data supplied by the consuming application. |
| `Options` | `IReadOnlyList<SelectOption>?` | `—` | Collection data supplied by the consuming application. |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `—` | Collection data supplied by the consuming application. |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `—` | Collection data supplied by the consuming application. |
| `LookupLoader` | `LookupAsyncLoader?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Currency` | `string` | `—` | Text data supplied by the consuming application. |
| `DisplayDigits` | `int?` | `—` | Structured data supplied by the consuming application. |
| `StorageDigits` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Precision` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Min` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Max` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Step` | `double` | `—` | Numeric value supplied by the consuming application. |

### `RecordDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | Optional logical record identifier. |
| `Header` | `IRecordData` | `—` | Header / master record data. |
| `Lines` | `List<IRecordData>` | `—` | Ordered detail line records. |

### `RecordEditorActionsContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `—` | Structured data supplied by the consuming application. |
| `IsDirty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SaveState` | `RecordSaveState` | `—` | Structured data supplied by the consuming application. |
| `CanPrev` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanNext` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Save` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Revert` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Cancel` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Close` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Prev` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Next` | `Action` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SetMode` | `Action<RecordEditorMode>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordEditorDetailContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `—` | Structured data supplied by the consuming application. |
| `Mode` | `RecordEditorMode` | `—` | Structured data supplied by the consuming application. |
| `IsReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `InsertLine` | `Action<int?>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DeleteLine` | `Action<int>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DuplicateLine` | `Action<int>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordEditorMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Create` | `0` |  |
| `Edit` | `1` |  |
| `View` | `2` |  |

### `RecordEditorStatusContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `—` | Structured data supplied by the consuming application. |
| `IsDirty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `SaveState` | `RecordSaveState` | `—` | Structured data supplied by the consuming application. |
| `SaveMessage` | `string?` | `—` | Text data supplied by the consuming application. |
| `LineCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ErrorCount` | `int` | `—` | Numeric value supplied by the consuming application. |

### `RecordEditorTotalsContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `—` | Structured data supplied by the consuming application. |
| `Values` | `IReadOnlyList<ValueTuple<RecordTotalDefinition, decimal>>` | `—` | Collection data supplied by the consuming application. |

### `RecordFieldContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Field` | `RecordFieldDefinition` | `—` | Structured data supplied by the consuming application. |
| `Header` | `IRecordData` | `—` | Header / master record data. |
| `Document` | `RecordDocument` | `—` | Structured data supplied by the consuming application. |
| `Mode` | `RecordEditorMode` | `—` | Structured data supplied by the consuming application. |
| `IsReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Error` | `string?` | `—` | Text data supplied by the consuming application. |
| `SetValue` | `Action<object>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `RecordFieldDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Type` | `RecordFieldType` | `—` | Structured data supplied by the consuming application. |
| `Placeholder` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Required` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ReadOnly` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Span` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Options` | `IReadOnlyList<SelectOption>?` | `—` | Collection data supplied by the consuming application. |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `—` | Collection data supplied by the consuming application. |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `—` | Collection data supplied by the consuming application. |
| `LookupLoader` | `LookupAsyncLoader?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Currency` | `string` | `—` | Text data supplied by the consuming application. |
| `DisplayDigits` | `int?` | `—` | Structured data supplied by the consuming application. |
| `StorageDigits` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Precision` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Min` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Max` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Step` | `double` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Form & item](/arc/form): Structured form container and FormItem wrapper with labels, required markers and validation errors.

## Source

- `src/AwA.Arc.Primitives/Forms/RecordEditor.cs`
- NuGet package: `AwAUI.Arc`
