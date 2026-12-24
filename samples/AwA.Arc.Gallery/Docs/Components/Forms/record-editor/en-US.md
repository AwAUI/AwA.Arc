---
title: "Record editor"
summary: "Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle."
---

<Demo name="Master-detail invoice editor" />

## When to use

`RecordEditor` is a complete master-detail business document workspace. It binds to typed C# objects or dictionaries without reflection (`RecordDocument`), renders configurable header fields and an editable line-item grid, executes dependency-ordered `CalculatedFieldsEngine` rollups, tracks dirty state against a clean snapshot, guards navigation with an unsaved-changes confirmation dialog, and manages async validation and persistence.

- **Invoices, purchase orders, and sales quotes**: edit customer/document headers alongside SKU, quantity, unit price, and read-only computed amounts with currency and Chinese uppercase grand totals.
- **Expense claims and journal vouchers**: insert, duplicate, or delete detail lines with live subtotal recalculation, line-level validation errors, and jump-to-first-error focus.
- **Master-detail record review consoles**: toggle between `Edit`, `Create`, and `View` modes (`AllowModeToggle`), step across records with `CanNavigatePrev` / `CanNavigateNext`, and guard unsaved edits automatically.
- **Lookup-driven ERP forms**: connect `RecordFieldType.Lookup` columns to searchable `LookupItem` datasets and populate dependent line prices or descriptions in `OnLineLookupSelected`.

## When not to use

- **Simple flat forms** (sign-up, profile settings, or contact dialogs without line items): use [Form & item](/arc/form) or [Form field](/arc/form-field).
- **Single-object key/value inspection** without detail rows or save lifecycles: use [Property grid](/arc/property-grid).
- **Read-only multi-row tabular browsing** with sorting, filtering, and pagination: use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Wizard-style sequential onboarding** across separate steps: use [Multi-step form](/arc/multi-step-form).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<RecordEditor Title="Sales Invoice"
              Subtitle="INV-2026-0042"
              Document="@_doc"
              HeaderFields="@_headerFields"
              DetailColumns="@_detailColumns"
              Totals="@_totals"
              LineCalculations="@_lineCalc"
              OnRecalculate="@RecalculateTotals"
              OnSaveAsync="@SaveInvoiceAsync"
              class="w-full" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var headerSchema = new RecordSchemaBuilder<InvoiceHeader>()
    .Field("number", h => h.Number, (h, v) => h.Number = v)
    .Field("customer", h => h.Customer, (h, v) => h.Customer = v)
    .Field("grandTotal", h => h.GrandTotal, (h, v) => h.GrandTotal = v)
    .Build();

var lineSchema = new RecordSchemaBuilder<InvoiceLine>()
    .Field("sku", l => l.Sku, (l, v) => l.Sku = v)
    .Field("qty", l => l.Qty, (l, v) => l.Qty = v)
    .Field("unitPrice", l => l.UnitPrice, (l, v) => l.UnitPrice = v)
    .Field("amount", l => l.Amount, (l, v) => l.Amount = v)
    .Build();

var doc = RecordDocument.ForObject(header, headerSchema, lines, lineSchema, id: "inv-2026-0042");
var lineCalc = new CalculatedFieldsEngine()
    .AddRule(CalculatedFieldRule.Decimal(
        "amount", ["qty", "unitPrice"],
        d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"),
        precision: 2));

new RecordEditor
{
    Title = "Sales Invoice",
    Subtitle = "INV-2026-0042",
    Document = doc,
    LineCalculations = lineCalc,
    HeaderFields =
    [
        new("number", "Number") { Required = true },
        new("customer", "Customer") { Required = true },
    ],
    DetailColumns =
    [
        new("sku", "SKU") { Required = true, Width = "130px" },
        new("qty", "Qty", RecordFieldType.Number) { Min = 0.01, Width = "90px" },
        new("unitPrice", "Unit Price", RecordFieldType.Money) { Width = "120px" },
        new("amount", "Amount", RecordFieldType.Number) { ReadOnly = true, Width = "110px" },
    ],
    Totals =
    [
        new("grand", "Grand Total", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"),
            Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
    ],
    OnSaveAsync = async (d, ct) => new RecordSaveResult(true, SavedTimestamp: DateTime.Now.ToString("HH:mm:ss")),
};
```

## Anatomy and states

### Anatomy

1. **Header & action bar**: displays `Title`, optional `Subtitle`, record Prev/Next buttons (when enabled), optional `Edit` / `View` toggle (`AllowModeToggle`), `Save`, `Revert`, and `Close` actions, or a custom `ActionBarTemplate`.
2. **Header fields grid**: arranges `HeaderFields` across `HeaderColumns` (`1..4`, default `2`), rendering the appropriate editor for each `RecordFieldType` (`Text`, `Multiline`, `Number`, `Money`, `Date`, `Select`, `Boolean`, `Lookup`, or `Custom`) unless replaced by `HeaderTemplate`.
3. **Detail lines grid** (`data-slot="arc-record-editor-details"`): renders a `role="grid"` table (`DetailTitle`, default `"Line Items"`) with column headers, inline cell editors, and per-row Insert below, Duplicate, and Delete icon buttons when editable (or custom `DetailTemplate`).
4. **Totals summary** (`data-slot="arc-record-editor-totals"`): evaluates `Totals` rows with currency formatting (`MoneyCurrencies.Format`), custom numeric format strings, grand-total emphasis (`IsGrandTotal`), and optional `ChineseCurrencyDisplay` uppercase RMB lines (`ShowChineseUppercase`).
5. **Status bar** (`data-slot="arc-record-editor-status"`, `role="status"`): reports current mode, dirty state (`"Unsaved changes"` vs `"All changes saved"`), line count, and live `SaveState` feedback (`Idle`, `Saving`, `Saved`, `Error`).
6. **Unsaved-changes guard dialog**: opens a modal `Dialog` whenever `RequestNavigatePrev()`, `RequestNavigateNext()`, `RequestClose()`, `RequestCancel()`, or `RequestSwitchRecord()` is called while `IsDirty` is `true`, offering **Keep editing**, **Discard**, and **Save & continue**.

### Modes, calculations, and lifecycle

- **Modes** (`RecordEditorMode`): `Create`, `Edit` (default uncontrolled), and `View` (all fields and line actions become read-only).
- **Calculations**: `SetHeaderValue`, `SetLineValue`, `InsertLine`, `DeleteLine`, and `DuplicateLine` run `LineCalculations` / `HeaderCalculations` and `OnRecalculate` automatically, then diff against the clean snapshot to update `IsDirty`.
- **Save pipeline** (`SaveAsync`): recalculates all lines and header, runs `Validate()`, guards with `OnBeforeSave`, invokes `OnSaveAsync`, captures a fresh clean baseline on success, and fires `OnAfterSave`.

### Best practices

- Provide both `LineFactory` and `LineCloner` when binding typed objects via `RecordDocument.ForObject` so inserting or duplicating rows produces properly typed `ObjectRecordData<TLine>` entries.
- Keep `OnBeforeSave` lightweight and respect the `CancellationToken` passed into `OnSaveAsync`, since re-triggering saves or unmounting cancels in-flight requests cleanly.
- Call `FocusError()` from a validation summary click or after `SaveAsync()` returns `false` to move keyboard focus directly to the first invalid header field or detail cell.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- `RecordEditor` updates fields, calculated totals, and dirty indicators immediately without blocking animations, while its modal unsaved-changes guard dialog follows Arc's standard dialog motion and `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- The detail lines table uses semantic `role="grid"`, `role="row"`, `role="columnheader"`, and `role="gridcell"` attributes, while the status bar exposes `role="status"` and `aria-live="polite"` so save progress and errors are announced unobtrusively.
- Validation errors record stable `FocusKey` targets (`header:{Key}` or `line:{Index}:{ColumnKey}`) so `FocusError()` moves keyboard focus directly to the offending field.
- Provide a descriptive `aria-label` (via `Rest`) when embedding multiple `RecordEditor` instances in split or tabbed views.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across header fields, detail line cells, row action buttons, and toolbar actions |
| `Escape` | Dismisses the unsaved-changes confirmation dialog (when not currently saving) |

## API reference

Public properties and callbacks on `RecordEditor`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowModeToggle` | `bool` | `true` | Shows an Edit / View toggle button in the action bar. |
| `CanNavigateNext` | `bool` | `false` | Enables the Next record navigation button. |
| `CanNavigatePrev` | `bool` | `false` | Enables the Previous record navigation button. |
| `DefaultMode` | `RecordEditorMode` | `RecordEditorMode.Edit` | Initial mode when uncontrolled. |
| `DetailTitle` | `string` | `"Line Items"` | Heading displayed above the detail lines grid. |
| `Document` | `RecordDocument?` | `null` | Master-detail document backing header and line records. |
| `HeaderCalculations` | `CalculatedFieldsEngine?` | `null` | Dependency-ordered calculation engine run against the header on edit. |
| `HeaderColumns` | `int` | `2` | Number of grid columns for header fields (`1..4`). |
| `LineCalculations` | `CalculatedFieldsEngine?` | `null` | Dependency-ordered calculated field engine run for detail lines. |
| `Mode` | `RecordEditorMode?` | `null` | Controlled editor mode (`Create`, `Edit`, `View`). |
| `ShowCloseButton` | `bool` | `true` | Shows the Close button in the action bar. |
| `ShowDetailSection` | `bool` | `true` | Shows the Detail lines section when columns or template are supplied. |
| `Subtitle` | `string?` | `null` | Optional subtitle or document code shown beside `Title`. |
| `Title` | `string?` | `null` | Title displayed in the editor header bar. |
| `DetailColumns` | `IReadOnlyList<RecordDetailColumnDefinition>` | `[]` | Editable detail grid column definitions. |
| `HeaderFields` | `IReadOnlyList<RecordFieldDefinition>` | `[]` | Editable header field definitions. |
| `Totals` | `IReadOnlyList<RecordTotalDefinition>` | `[]` | Summary rows with optional currency and Chinese uppercase output. |
| `ActionBarTemplate` | `Func<RecordEditorActionsContext, Node>?` | `null` | Optional custom action bar template. |
| `DetailTemplate` | `Func<RecordEditorDetailContext, Node>?` | `null` | Optional custom detail lines template. |
| `HeaderTemplate` | `Func<RecordDocument, RecordEditorMode, Node>?` | `null` | Optional custom header fields template. |
| `LineCloner` | `Func<IRecordData, IRecordData>?` | `null` | Cloner invoked when duplicating an existing detail line. |
| `LineFactory` | `Func<IRecordData>?` | `null` | Factory invoked when inserting a new detail line. |
| `ModeChanged` | `Action<RecordEditorMode>?` | `null` | Callback invoked when editor mode changes. |
| `OnAfterSave` | `Action<RecordDocument, RecordSaveResult>?` | `null` | Lifecycle hook invoked after a save completes successfully. |
| `OnBeforeSave` | `Func<RecordDocument, CancellationToken, Task<bool>>?` | `null` | Optional guard callback invoked before `OnSaveAsync`; returning `false` cancels saving. |
| `OnCancel` | `Action?` | `null` | Callback invoked after Cancel passes the unsaved-changes guard. |
| `OnClose` | `Action?` | `null` | Callback invoked after Close passes the unsaved-changes guard. |
| `OnDirtyChanged` | `Action<bool>?` | `null` | Lifecycle hook invoked when `IsDirty` toggles. |
| `OnLineDeleted` | `Action<int, IRecordData>?` | `null` | Lifecycle hook invoked when a line is deleted (`index`, `line`). |
| `OnLineDuplicated` | `Action<int, IRecordData>?` | `null` | Lifecycle hook invoked when a line is duplicated (`newIndex`, `copy`). |
| `OnLineInserted` | `Action<int, IRecordData>?` | `null` | Lifecycle hook invoked when a new line is inserted (`index`, `line`). |
| `OnLineLookupSelected` | `Action<IRecordData, int, string, LookupItem>?` | `null` | Lifecycle hook invoked when a lookup item is chosen for a detail line. |
| `OnNavigateNext` | `Action?` | `null` | Callback invoked after Next navigation passes the unsaved-changes guard. |
| `OnNavigatePrev` | `Action?` | `null` | Callback invoked after Previous navigation passes the unsaved-changes guard. |
| `OnReady` | `Action<RecordEditor>?` | `null` | Optional callback invoked once mounted and ready. |
| `OnRecalculate` | `Action<RecordDocument>?` | `null` | Custom recalculation callback invoked after any header or line mutation. |
| `OnSaveAsync` | `Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>?` | `null` | Async persistence handler invoked on Save. |
| `StatusBarTemplate` | `Func<RecordEditorStatusContext, Node>?` | `null` | Optional custom status bar template. |
| `TotalsTemplate` | `Func<RecordEditorTotalsContext, Node>?` | `null` | Optional custom totals summary template. |
| `ValidateRecord` | `Func<RecordDocument, IReadOnlyList<RecordValidationError>>?` | `null` | Optional document-level validation callback returning additional errors. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Errors` | `IReadOnlyList<RecordValidationError>` | `[]` | Read-only list of the most recently computed validation errors. |
| `IsDirty` | `bool` | `false` | Read-only dirty state comparing the current document to its clean snapshot. |
| `IsUnsavedPromptOpen` | `bool` | `false` | Read-only flag indicating whether the unsaved-changes confirmation dialog is open. |
| `SaveState` | `RecordSaveState` | `RecordSaveState.Idle` | Read-only current async save feedback state (`Idle`, `Saving`, `Saved`, `Error`). |

## Supporting types

### `LookupColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Field key extracted from each `LookupItem`. |
| `Header` | `string` | `—` | Column header label shown inside the lookup modal table. |
| `Width` | `string?` | `null` | Optional CSS column width. |
| `AlignEnd` | `bool` | `false` | Aligns column cells to the trailing edge when `true`. |
| `ValueAccessor` | `Func<LookupItem, string>?` | `null` | Optional custom formatter reading display text from a `LookupItem`. |

### `LookupItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique identifier stored as the field or cell value. |
| `Code` | `string` | `—` | Short business code displayed alongside `Name`. |
| `Name` | `string` | `—` | Primary display label shown in the lookup table and selected control. |
| `Mnemonic` | `string?` | `null` | Optional quick-search mnemonic string. |
| `Description` | `string?` | `null` | Optional secondary description text. |
| `IsEnabled` | `bool` | `true` | Enables selection of this lookup item when `true`. |
| `Fields` | `IReadOnlyDictionary<string, string>?` | `null` | Extra key/value columns rendered by `LookupColumn` definitions. |

### `RecordDetailCellContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Column` | `RecordDetailColumnDefinition` | `—` | Column schema definition for the current cell. |
| `Line` | `IRecordData` | `—` | Detail line record backing this row. |
| `LineIndex` | `int` | `—` | Zero-based row index in `Document.Lines`. |
| `Document` | `RecordDocument` | `—` | Parent master-detail document. |
| `Mode` | `RecordEditorMode` | `—` | Active editor mode (`Create`, `Edit`, or `View`). |
| `IsReadOnly` | `bool` | `—` | Effective read-only state combining editor mode and column `ReadOnly`. |
| `Error` | `string?` | `null` | Current validation error for this cell, if any. |
| `SetValue` | `Action<object?>` | `—` | Callback updating the cell value and triggering recalculation. |

### `RecordDetailColumnDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Field key read/written on each detail `IRecordData`. |
| `Header` | `string` | `—` | Column header label displayed in the detail grid. |
| `Type` | `RecordFieldType` | `RecordFieldType.Text` | Editor control type rendered for cells in this column. |
| `Width` | `string?` | `null` | Optional explicit CSS width (e.g., `"130px"`); `null` shares remaining space. |
| `AlignEnd` | `bool` | `false` | Right-aligns numeric or currency headers and values when `true`. |
| `Required` | `bool` | `false` | Marks non-empty values required during `Validate()`. |
| `ReadOnly` | `bool` | `false` | Locks the column against editing (useful for calculated amounts). |
| `DefaultValue` | `object?` | `null` | Initial value populated on newly inserted detail lines. |
| `Options` | `IReadOnlyList<SelectOption>?` | `null` | Option list used when `Type` is `RecordFieldType.Select`. |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `null` | Static lookup rows used when `Type` is `RecordFieldType.Lookup`. |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `null` | Column layout for the lookup modal. |
| `LookupLoader` | `LookupAsyncLoader?` | `null` | Async loader callback for remote or filtered lookup queries. |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `null` | Per-column callback invoked with the row record and chosen `LookupItem`. |
| `Currency` | `string` | `"USD"` | ISO currency code used when `Type` is `RecordFieldType.Money`. |
| `DisplayDigits` | `int?` | `null` | Decimal places shown when formatting `Money` values. |
| `StorageDigits` | `int?` | `null` | Decimal places retained when storing `Money` values. |
| `Precision` | `int?` | `null` | Decimal precision used for `Number` inputs. |
| `Min` | `double?` | `null` | Minimum numeric bound enforced by the editor and `Validate()`. |
| `Max` | `double?` | `null` | Maximum numeric bound enforced by the editor and `Validate()`. |
| `Step` | `double` | `1` | Step increment for numeric editors. |

### `RecordDocument` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional logical document identifier. |
| `Header` | `IRecordData` | `—` | Reflection-free header record backing master fields. |
| `Lines` | `List<IRecordData>` | `—` | Ordered list of detail line records. |

### `RecordEditorActionsContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `—` | Active editor mode (`Create`, `Edit`, or `View`). |
| `IsDirty` | `bool` | `—` | True when unsaved changes exist relative to the clean snapshot. |
| `SaveState` | `RecordSaveState` | `—` | Current async save state (`Idle`, `Saving`, `Saved`, `Error`). |
| `CanPrev` | `bool` | `—` | Whether previous-record navigation is enabled. |
| `CanNext` | `bool` | `—` | Whether next-record navigation is enabled. |
| `Save` | `Action` | `—` | Triggers `SaveAsync()`. |
| `Revert` | `Action` | `—` | Restores header and lines to the last clean snapshot. |
| `Cancel` | `Action` | `—` | Triggers `RequestCancel()` with unsaved-changes guard. |
| `Close` | `Action` | `—` | Triggers `RequestClose()` with unsaved-changes guard. |
| `Prev` | `Action` | `—` | Triggers `RequestNavigatePrev()` with unsaved-changes guard. |
| `Next` | `Action` | `—` | Triggers `RequestNavigateNext()` with unsaved-changes guard. |
| `SetMode` | `Action<RecordEditorMode>` | `—` | Switches the editor mode when `Mode` is uncontrolled or notifies `ModeChanged`. |

### `RecordEditorDetailContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `—` | Master-detail document being edited. |
| `Mode` | `RecordEditorMode` | `—` | Active editor mode. |
| `IsReadOnly` | `bool` | `—` | True when `Mode == RecordEditorMode.View`. |
| `InsertLine` | `Action<int?>` | `—` | Inserts a new line at the given index (or appends when `null`). |
| `DeleteLine` | `Action<int>` | `—` | Deletes the detail line at the given zero-based index. |
| `DuplicateLine` | `Action<int>` | `—` | Clones the detail line at the given index immediately below it. |

### `RecordEditorMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Create` | `0` | Authoring a brand-new record with editable header and detail lines. |
| `Edit` | `1` | Modifying an existing record (default uncontrolled mode). |
| `View` | `2` | Read-only inspection mode disabling header inputs, line editors, and row mutations. |

### `RecordEditorStatusContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Mode` | `RecordEditorMode` | `—` | Active editor mode. |
| `IsDirty` | `bool` | `—` | True when unsaved edits exist. |
| `SaveState` | `RecordSaveState` | `—` | Current async save status. |
| `SaveMessage` | `string?` | `null` | Human-readable status or error message from the last save attempt. |
| `LineCount` | `int` | `—` | Total number of detail lines currently in `Document.Lines`. |
| `ErrorCount` | `int` | `—` | Count of validation errors from the most recent `Validate()` run. |

### `RecordEditorTotalsContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `RecordDocument` | `—` | Master-detail document used to compute totals. |
| `Values` | `IReadOnlyList<ValueTuple<RecordTotalDefinition, decimal>>` | `—` | Computed `(Definition, Value)` pairs for every entry in `Totals`. |

### `RecordFieldContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Field` | `RecordFieldDefinition` | `—` | Schema definition for the header field. |
| `Header` | `IRecordData` | `—` | Header record backing the editor. |
| `Document` | `RecordDocument` | `—` | Parent master-detail document. |
| `Mode` | `RecordEditorMode` | `—` | Active editor mode. |
| `IsReadOnly` | `bool` | `—` | Effective read-only flag combining mode and `Field.ReadOnly`. |
| `Error` | `string?` | `null` | Validation error message for this header field, if any. |
| `SetValue` | `Action<object?>` | `—` | Callback updating the header field and running recalculation. |

### `RecordFieldDefinition` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Field key read/written on `Document.Header`. |
| `Label` | `string` | `—` | Display label shown above the header input. |
| `Type` | `RecordFieldType` | `RecordFieldType.Text` | Editor control type rendered for this header field. |
| `Placeholder` | `string?` | `null` | Optional input placeholder text. |
| `Description` | `string?` | `null` | Optional helper description beneath the header field. |
| `Required` | `bool` | `false` | Marks non-empty values required during `Validate()`. |
| `ReadOnly` | `bool` | `false` | Locks the header field against user edits. |
| `Span` | `int` | `1` | Number of grid columns spanned inside `HeaderColumns`. |
| `Options` | `IReadOnlyList<SelectOption>?` | `null` | Option list used when `Type` is `RecordFieldType.Select`. |
| `LookupItems` | `IReadOnlyList<LookupItem>?` | `null` | Static lookup rows used when `Type` is `RecordFieldType.Lookup`. |
| `LookupColumns` | `IReadOnlyList<LookupColumn>?` | `null` | Column layout for the lookup modal. |
| `LookupLoader` | `LookupAsyncLoader?` | `null` | Async loader callback for remote or filtered lookup queries. |
| `OnLookupSelected` | `Action<IRecordData, LookupItem>?` | `null` | Callback invoked when a lookup item is selected for this header field. |
| `Currency` | `string` | `"USD"` | ISO currency code used when `Type` is `RecordFieldType.Money`. |
| `DisplayDigits` | `int?` | `null` | Decimal places displayed for `Money` values. |
| `StorageDigits` | `int?` | `null` | Decimal places stored for `Money` values. |
| `Precision` | `int?` | `null` | Decimal precision used for `Number` inputs. |
| `Min` | `double?` | `null` | Minimum numeric bound enforced by `Validate()`. |
| `Max` | `double?` | `null` | Maximum numeric bound enforced by `Validate()`. |
| `Step` | `double` | `1` | Step increment for numeric editors. |

## Related

- [Form & item](/arc/form): Structured form container and `FormItem` wrapper with labels, required markers, and validation errors.
- [Form field](/arc/form-field): Single-control wrapper with automatic ARIA wiring, character counts, and success states.
- [Property grid](/arc/property-grid): Key/value property editor for structured configuration objects.
- [Table](/arc/table): Read-only tabular presentation for browsing and sorting records.

## Source

- `src/AwA.Arc.Primitives/Forms/RecordEditor.cs`
- NuGet package: `AwAUI.Arc`
