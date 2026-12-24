---
title: "Filter toolbar"
summary: "Active filter chips paired with a two-step FilterMenu, search input and Clear all."
---

<Demo name="Live issue table powered by FilterToolbar" />

## When to use

`FilterToolbar` — Active filter chips paired with a two-step FilterMenu, search input and Clear all.

- Use when you need active filter chips paired with a two-step FilterMenu, search input and Clear all.
- **Structured record browsers**: present logs, invoices, users, or hierarchical trees with sortable columns and row selection.
- **Filtered exploration bars**: combine search inputs with typed text/numeric operator pills and removable filter chips.
- **Developer and inspector views**: display formatted code blocks, collapsible JSON payloads, or reorderable priority lists.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Custom actions & standalone FilterMenu

Append export/view actions to the toolbar strip, or hide the search input for chip-only filtering.

<Demo name="Custom actions & standalone FilterMenu" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-haspopup`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `FilterToolbar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AddFilterLabel` | `string` | `"Add filter"` | Label for the Add filter trigger. |
| `ClearAllLabel` | `string` | `"Clear all"` | Label for the Clear all button. |
| `Disabled` | `bool` | `false` | Disables the trigger button. |
| `SearchPlaceholder` | `string` | `"Search..."` | Placeholder for the search input. |
| `SearchQuery` | `string?` | `null` | Controlled search text. |
| `ShowSearch` | `bool` | `true` | Shows the inline search input when true (default true). |
| `ActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | Currently applied filter chips (highlighted with check indicators). |
| `DefaultActiveFilters` | `IReadOnlyList<FilterChip>?` | `null` | Initial active filter chips in uncontrolled mode. |
| `Fields` | `IReadOnlyList<FilterField>` | `[]` | Filterable fields available inside the two-step Add filter menu. |
| `Actions` | `NodeList?` | `null` | Trailing toolbar action buttons. |
| `FiltersChanged` | `Action<IReadOnlyList<FilterChip>>?` | `null` | Raised when chips are added, removed, or cleared. |
| `SearchQueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FilterChip` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `string?` | `—` | Primary value carried by the model. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |

### `FilterField` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Options` | `IReadOnlyList<FilterOption>` | `—` | Collection data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |

### `FilterOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Hint` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source

- `src/AwA.Arc.Tables/Tables/FilterToolbar.cs`
- NuGet package: `AwAUI.Arc`
