---
title: "Property grid"
summary: "Categorized NativeAOT-safe property inspector with typed inline editors, instant search, validation badges, draggable column splitter, and live description bar."
---

<Demo name="Interactive PropertyGrid" />

## When to use

`PropertyGrid` inspects and edits structured object or configuration properties in a two-column label/editor grid with zero runtime reflection. Properties can be supplied declaratively via `Items` (`PropertyGridItem` descriptors) or bound directly to domain objects using `IPropertyGridSource` / `PropertyGridObjectBinding<T>`, complete with category grouping, alphabetical sorting, instant search filtering, nested child hierarchies, validation feedback, and a live description bar.

- **Designers, CAD palettes, and scene inspectors**: inspect position, alignment, padding, radius, color tint, flags, and nested sub-objects with typed inline editors (`Text`, `Number`, `Boolean`, `Choice`, `SearchableChoice`, `Color`, `Slider`, `Date`, `DateTime`, `Flags`, `FilePath`, `List`, and `ReadOnly`).
- **Workspace and runtime configuration editors**: group settings under collapsible categories with per-property modified indicator dots, single-row reset-to-default, and a toolbar **Reset All** button (`ShowResetAll`).
- **Compact telemetry and diagnostics panels**: set `Density = PropertyGridDensity.Compact` (30 px rows) and `ReadOnly = true` to display live runtime metrics cleanly without allocating a full data grid.
- **Domain-specific inline controls**: plug in `CustomEditor` (`Func<PropertyGridEditorContext, Node?>`) matched by `EditorKey` or item metadata to render quick-preset bars or bespoke widgets inside specific rows.

## When not to use

- **Single-pass user forms such as sign-up, onboarding, or checkout**: compose dedicated [Form](/arc/form), [Input](/arc/input), [Select](/arc/select), and [Checkbox](/arc/checkbox) fields with explicit validation layouts.
- **Multi-row datasets comparing the same schema across many records**: use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Hierarchical file or tree browsers without inline property editors**: use [Tree view](/arc/tree-view) or [Tree table](/arc/tree-table).
- **General collapsible content sections**: use [Accordion](/arc/accordion).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<PropertyGrid Title="Surface Inspector"
              Items="@_items"
              SortMode="PropertyGridSortMode.Categorized"
              ShowSearch="true"
              ShowDescription="true"
              PropertyChanged="@ApplyProperty" />
```

### Imperative C# usage with `PropertyGridItem`

```csharp
using AwA.Arc;

var inspector = new PropertyGrid
{
    Title = "Surface Inspector",
    Items =
    [
        new("title", "Title", PropertyGridKind.Text, "Arc Surface Card", "General",
            "Heading displayed inside the preview card.", DefaultValue: "Arc Surface Card"),
        new("visible", "Visible", PropertyGridKind.Boolean, true, "General",
            "Controls whether the preview card is shown.", DefaultValue: true),
        new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout",
            "Horizontal alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
        new("padding", "Padding", PropertyGridKind.Slider, 20.0, "Layout",
            "Inner spacing in logical pixels.", DefaultValue: 20.0, Min: 8, Max: 36, Step: 2, Unit: "px"),
        new("accent", "Accent tint", PropertyGridKind.Color, "#2F6BFF", "Appearance",
            "Hex color applied to the accent bar.", DefaultValue: "#2F6BFF"),
    ],
    PropertyChanged = (key, value) => Apply(key, value),
};
```

### Custom editor factory & compact telemetry

Supply `CustomEditor` to intercept rows (for example by `context.Item.EditorKey`) and return domain-specific inline editors such as a quick-preset pill bar, or switch `Density` to `PropertyGridDensity.Compact` with `ReadOnly = true` for dense runtime telemetry views.

<Demo name="Custom editor factory & compact telemetry" />

### Reflection-free object binding (`IPropertyGridSource`)

For strongly typed view models or `INotifyPropertyChanged` objects without reflection (100% NativeAOT-safe), use `PropertyGridObjectBinding<T>` and pass it to `Source`:

```csharp
var binding = new PropertyGridObjectBinding<CanvasSettings>(settings,
[
    new()
    {
        Key = "width",
        Label = "Width",
        Kind = PropertyGridKind.Number,
        Category = "Layout",
        DefaultValue = 800.0,
        Getter = s => s.Width,
        Setter = (s, v) => s.Width = Convert.ToDouble(v),
    },
]);

var grid = new PropertyGrid { Source = binding };
```

### Anatomy and layout behavior

1. **Toolbar**: optional `Title`, validation error summary badge (`ErrorCount`), **Categorized / Alphabetical** sort toggle (`ShowSortToggle`), Expand/Collapse All action, and **Reset All** (`ShowResetAll`).
2. **Search bar** (`ShowSearch`): instant filtering with match counter (`TotalMatchedCount`) and clear action.
3. **Rows & draggable splitter**: two-column grid (`DefaultLabelWidth` 140 px, `MinLabelWidth` 64 px, `MinEditorWidth` 96 px). Dragging the column splitter updates widths imperatively with zero DOM rebuilds (`BuildCount` remains constant).
4. **Validation & modified indicators**: per-item `Validate` and global `Validator` surface inline danger styling and feed `ValidationErrors` / `ErrorCount`; edited values differing from `DefaultValue` show a modified indicator dot.
5. **Description bar** (`ShowDescription`): shows the selected property's label, `TypeName` badge, and `Description` help text.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Category and nested-row chevrons rotate smoothly on expand/collapse, and switch/hover states transition cleanly while respecting `ArcThemeManager.MotionLevel` and `MotionLevelOverride` (**Full**, **Reduced**, or **Off**).
- Dragging the column splitter updates column widths imperatively at frame rate with zero `Build()` re-executions.

## Accessibility and keyboard

- **Semantic roles**: `alert` (validation error summary).
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`, `aria-orientation`, `aria-pressed`, `aria-valuemin`, `aria-valuenow`.
- Every row exposes its label, expansion state, and validation status; invalid rows report both danger styling and descriptive error text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves row selection to the next or previous visible entry or category header. |
| `Home` / `End` | Jumps to the first or last visible row. |
| `ArrowRight` | Expands a collapsed category or nested parent row. |
| `ArrowLeft` | Collapses an expanded category or nested parent row. |
| `Enter` / `Space` | Activates the focused category header or inline editor control. |

## API reference

Public properties and callbacks on `PropertyGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Categorized` | `bool` | `true` | Groups properties under collapsible category headers when `SortMode` is null. |
| `DefaultExpandNested` | `bool` | `false` | When true, nested `Children` start expanded. |
| `DefaultLabelWidth` | `double` | `140` | Initial label column width in logical pixels. |
| `Density` | `PropertyGridDensity?` | `null` | `Regular` (40 px rows) or `Compact` (30 px rows); follows `ArcThemeManager` density when null. |
| `EmptyText` | `string` | `"No matching properties."` | Message shown when no properties exist or match the filter. |
| `FilterText` | `string?` | `null` | Controlled search filter text; managed internally when null. |
| `LabelWidth` | `double?` | `null` | Controlled label column width in logical pixels. |
| `MinEditorWidth` | `double` | `96` | Minimum editor column width in logical pixels. |
| `MinLabelWidth` | `double` | `64` | Minimum label column width in logical pixels. |
| `MiscCategoryText` | `string` | `"General"` | Category name assigned to items with an empty `Category`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, or `Off`). |
| `ReadOnly` | `bool` | `false` | Disables all inline editors and reset actions. |
| `SearchPlaceholder` | `string` | `"Search properties..."` | Placeholder text for the search input. |
| `SelectedKey` | `string?` | `null` | Controlled selected property key. |
| `ShowDescription` | `bool` | `true` | Displays the bottom description bar for the selected property. |
| `ShowResetAll` | `bool` | `true` | Shows the Reset All button in the toolbar. |
| `ShowSearch` | `bool` | `true` | Displays the instant search filter bar with match count. |
| `ShowSortToggle` | `bool` | `true` | Displays the Categorized / Alphabetical segmented toggle and Expand/Collapse All button. |
| `SortMode` | `PropertyGridSortMode?` | `null` | Controlled `Categorized` or `Alphabetical` ordering. |
| `Source` | `IPropertyGridSource?` | `null` | Reflection-free `IPropertyGridSource` adapter (takes precedence over `Items`). |
| `Title` | `string?` | `null` | Optional inspector header title. |
| `Items` | `IReadOnlyList<PropertyGridItem>` | `[]` | AOT-safe property descriptors used when `Source` is null. |
| `CustomEditor` | `Func<PropertyGridEditorContext, Node?>?` | `null` | Optional custom inline editor factory invoked before built-in editors. |
| `FilterTextChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `LabelWidthChanged` | `Action<double>?` | `null` | Invoked when the user finishes dragging or resets the column splitter. |
| `OnBrowseFile` | `Action<PropertyGridItem, Action<string>>?` | `null` | Optional browse handler for `FilePath` rows without an item-level `OnBrowse`. |
| `OnReady` | `Action<PropertyGrid>?` | `null` | Invoked once after mounting for programmatic control or inspection. |
| `PropertyChanged` | `Action<string, object?>?` | `null` | Invoked when any property value is edited or reset to its `DefaultValue`. |
| `SelectedKeyChanged` | `Action<string>?` | `null` | Invoked when a property row is selected. |
| `SortModeChanged` | `Action<PropertyGridSortMode>?` | `null` | Invoked when the sort mode changes. |
| `Validator` | `Func<PropertyGridItem, object?, string?>?` | `null` | Optional global validation callback invoked in addition to item `Validate`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSelectedKey` | `string?` | `read-only` | Currently active selected property key. |
| `ActiveSortMode` | `PropertyGridSortMode` | `read-only` | Effective sort mode (`Categorized` or `Alphabetical`). |
| `BuildCount` | `int` | `read-only` | Number of `Build` executions (constant during imperative splitter drags). |
| `CurrentLabelWidth` | `double` | `read-only` | Current label column width in logical pixels. |
| `ErrorCount` | `int` | `read-only` | Count of active validation errors across properties. |
| `ProjectionCount` | `int` | `read-only` | Number of category/search/sort projection passes executed. |
| `RealizedRowCount` | `int` | `read-only` | Count of realized DOM property rows (excludes collapsed rows). |
| `TotalMatchedCount` | `int` | `read-only` | Total properties matching the active filter (including collapsed rows). |
| `ValidationErrors` | `IReadOnlyDictionary<string, string>` | `read-only` | Snapshot of active validation error messages keyed by property `Key`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial springs. |
| `Off` | `2` | Instant transitions with animations disabled. |

### `PropertyGridDensity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Regular` | `0` | Standard row density (40 px row height). |
| `Compact` | `1` | Dense telemetry row density (30 px row height). |

### `PropertyGridEditorContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Item` | `PropertyGridItem` | `—` | Descriptor of the row currently being built. |
| `Value` | `object?` | `—` | Current effective value of the property. |
| `IsReadOnly` | `bool` | `—` | True when either the grid or the item is read-only. |
| `IsModified` | `bool` | `—` | True when the current value differs from `Item.DefaultValue`. |
| `SetValue` | `Action<object>` | `—` | Callback to commit a new value for this row. |
| `ResetValue` | `Action` | `—` | Callback to restore `Item.DefaultValue` for this row. |

### `PropertyGridItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique property identifier passed to callbacks and validation maps. |
| `Label` | `string` | `—` | Human-readable label displayed in the left column. |
| `Kind` | `PropertyGridKind` | `—` | Built-in inline editor kind rendered in the right column. |
| `Value` | `object?` | `null` | Initial or current value for the property. |
| `Category` | `string` | `"General"` | Category header name used when `SortMode` is `Categorized`. |
| `Description` | `string?` | `null` | Help copy shown in the bottom description bar when selected. |
| `DefaultValue` | `object?` | `null` | Baseline value used for modified-dot detection and Reset actions. |
| `Choices` | `IReadOnlyList<string>?` | `null` | Option list for `Choice`, `SearchableChoice`, and `Flags` editors. |
| `Min` | `double` | `0` | Minimum numeric bound for `Number` and `Slider` editors. |
| `Max` | `double` | `100` | Maximum numeric bound for `Number` and `Slider` editors. |
| `Step` | `double` | `1` | Step increment for `Number` and `Slider` editors. |
| `Unit` | `string?` | `null` | Optional unit suffix displayed next to numeric/slider values (e.g. `"px"`). |
| `ReadOnly` | `bool` | `false` | Disables editing for this individual row. |
| `TypeName` | `string?` | `null` | Optional explicit type badge displayed in the bottom description bar. |
| `EditorKey` | `string?` | `null` | Optional custom editor key inspected inside `CustomEditor`. |
| `Order` | `int` | `0` | Optional sort order within a category (0 preserves declaration order). |
| `Children` | `IReadOnlyList<PropertyGridItem>?` | `null` | Optional nested child property descriptors for sub-objects or collections. |
| `DefaultExpanded` | `bool` | `false` | When true, nested `Children` start expanded. |
| `Validate` | `Func<object?, string?>?` | `null` | Optional validation callback returning an error message or null when valid. |
| `FileFilter` | `string?` | `null` | Optional file filter hint used by `PropertyGridKind.FilePath`. |

### `PropertyGridKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Text` | `0` | Single-line text input editor. |
| `Number` | `1` | Numeric input with optional bounds, step, and unit suffix. |
| `Boolean` | `2` | Toggle switch editor. |
| `Choice` | `3` | Dropdown select editor over `Choices`. |
| `Color` | `4` | Color swatch and hex color picker editor. |
| `Slider` | `5` | Range slider paired with numeric readout. |
| `ReadOnly` | `6` | Non-editable formatted text display. |
| `SearchableChoice` | `7` | Filterable combobox/select editor for long `Choices` lists. |
| `Date` | `8` | Date picker editor. |
| `DateTime` | `9` | Combined date and time editor. |
| `Flags` | `10` | Multi-select bitmask/flag chip editor over `Choices`. |
| `FilePath` | `11` | File path input paired with an `OnBrowse` / `OnBrowseFile` trigger button. |
| `List` | `12` | Expandable list/collection editor with item rows. |

### `PropertyGridSortMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Categorized` | `0` | Groups rows beneath collapsible category headers. |
| `Alphabetical` | `1` | Displays all matching properties in a flat alphabetical list. |

## Related

- [Input](/arc/input), [Number field](/arc/number-field), [Switch](/arc/switch), [Select](/arc/select), [Color picker](/arc/color-picker), and [Date picker](/arc/date-picker): Individual form primitives for hand-crafted forms.
- [Table](/arc/table) and [Data grid](/arc/data-grid): Multi-row tabular comparisons across records.
- [Tree view](/arc/tree-view) and [Tree table](/arc/tree-table): Hierarchical navigation and multi-column trees.
- [Accordion](/arc/accordion): Collapsible grouped content panels.

## Source

- `src/AwA.Arc.Extras/Editors/PropertyGrid.cs`
- `src/AwA.Arc.Extras/Editors/PropertyGrid/PropertyGridAdapter.cs`
- NuGet package: `AwAUI.Arc`
