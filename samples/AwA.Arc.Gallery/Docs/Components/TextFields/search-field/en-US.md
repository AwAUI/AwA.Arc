---
title: "Search field"
summary: "Search input built on Input with a leading magnifying glass, optional empty-state shortcut badge, and one-click clear button."
---

<Demo name="Filter list" />

## When to use

`SearchField` is the standard always-visible search input for filtering tables, lists, logs, or settings views already on screen. Built directly on [Input](/arc/input) with `InputType="search"`, it pairs a leading `Search` icon with a trailing `Kbd` badge (`ShortcutHint`) while empty and swaps seamlessly to an accessible `Clear search` icon button as soon as text is entered—refocusing the input automatically when cleared.

- **In-place table, list, or catalog filtering**: place above a [Table](/arc/table) or [Data grid](/arc/data-grid) and filter rows reactively inside `ValueChanged`.
- **Submit-triggered lookup by ID or keyword**: handle `OnSubmit` to navigate or query a backend API when the user presses `Enter` (e.g., jumping to invoice `inv_2026_0412`).
- **Toolbars with global keyboard shortcut hints**: pass `ShortcutHint="⌘K"` or `"/"` so users discover the keyboard shortcut while the field is empty without cluttering active queries.

## When not to use

- **Compact header icon that expands on click**: use [Expanding search](/arc/expanding-search), which stays a 44 px circle until activated and renders ranked, grouped results.
- **Search paired with a custom non-focus-stealing dropdown panel**: use [Search box](/arc/search-box), which attaches an anchored `PopupContent` popover.
- **Selecting a persisted value from a fixed list**: use [Combobox](/arc/combobox) or [Select](/arc/select).
- **Plain form fields that are saved rather than searched**: use [Input](/arc/input) (or [Textarea](/arc/textarea) for multi-line text), which do not treat input as a search query with a clear button.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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

<SearchField Value="@_query.Value"
             ValueChanged="v => _query.Value = v"
             OnSubmit="RunSearch"
             Placeholder="Filter components..."
             ShortcutHint="⌘K" />

@code {
    readonly State<string> _query = new("");
    void RunSearch(string term) => Console.WriteLine(term);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var query = new State<string>("");

new SearchField
{
    Value = query.Value,
    ValueChanged = v => query.Value = v,
    OnSubmit = term => RunSearch(term),
    Placeholder = "Filter components...",
    ShortcutHint = "⌘K",
    Size = ControlSize.Medium,
};
```

### Sizes

Scale the search bar across `ControlSize.Small` (36 px) for dense filter toolbars, `ControlSize.Medium` (44 px, default) for standard views, and `ControlSize.Large` (50 px) for prominent directory or help-center pages.

<Demo name="Sizes" />

## Anatomy and states

### Anatomy

1. **Underlying `Input` shell** (`data-slot="arc-search-field"`): renders `Input` with `InputType="search"` and `FieldVariant.Outline` chrome sized by `Size`.
2. **Leading search glyph**: a non-shrinking 16 px `ArcIcons.Search` icon in `text-muted` (`pointer-events-none`).
3. **Trailing slot**: dynamically renders a compact `Clear search` icon button (`data-slot="arc-search-clear"`, `size-6 -mr-1 rounded-pill`) whenever `Value` is non-empty and `Disabled` is `false`, or renders `<Kbd Text="@ShortcutHint" />` when the query is empty and `ShortcutHint` is provided.

### Interaction states

- **Controlled / uncontrolled** (`Value` vs. internal `ControllableState<string>`): pass `Value` + `ValueChanged` for external state ownership, or omit `Value` and listen to `ValueChanged` / `OnSubmit`.
- **Disabled** (`Disabled`): suppresses the clear button, dims the input shell (`opacity-50`), and blocks pointer and keyboard input.

### Best practices

- Debounce `ValueChanged` (or rely on `OnSubmit`) when querying remote APIs so fast typing does not flood the backend with out-of-order requests.
- Keep `Placeholder` descriptive of what is being filtered (e.g., `"Filter customers by name or ID..."`) and pair with a visible result count when filtering tables or lists.
- Wrap with [Field & frame](/arc/field) (`Field`) or pass `aria-label` via `Rest` when the field has no visible label nearby.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Border hover and focus transitions inherit `Input`'s smooth `border-color` and `box-shadow` transitions without altering surrounding toolbar layout.

## Accessibility and keyboard

- Renders `<input type="search">` inside `Input` and forwards `Rest` attributes (such as `aria-label` or `id`) to the input element.
- The trailing `Clear search` button sets `aria-label="Clear search"` and returns keyboard focus directly to the `<input>` when clicked.
- The decorative leading `Search` icon is non-interactive (`pointer-events-none`) so it never steals focus or tab stops.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the search input, the clear button (when visible), and adjacent controls. |
| `Enter` | Invokes `OnSubmit` with the current search query string. |
| `Enter` / `Space` (on clear button) | Clears the query, calls `ValueChanged("")`, and refocuses the search input. |

## API reference

Public properties and callbacks on `SearchField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables the search input and hides the clear button. |
| `Placeholder` | `string?` | `"Search..."` | Hint text displayed when the search query is empty. |
| `ShortcutHint` | `string?` | `null` | Optional `Kbd` shortcut badge displayed in the trailing slot while the query is empty. |
| `Size` | `ControlSize` | `Medium` | Control height preset (`Small`, `Medium`, or `Large`). |
| `Value` | `string?` | `null` | Controlled search query string. |
| `OnSubmit` | `Action<string>?` | `null` | Callback invoked when the user presses `Enter` to submit the query. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked as the query changes or is cleared. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the underlying `Input` shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the inner input element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px height (`--arc-control-sm`) for dense toolbars and filter bars. |
| `Medium` | `1` | Default 44 px height (`--arc-control-md`) for standard list and table search. |
| `Large` | `2` | Prominent 50 px height (`--arc-control-lg`) for primary search pages. |

## Related

- [Search box](/arc/search-box): Search input paired with a non-focus-stealing custom popup surface.
- [Expanding search](/arc/expanding-search): Compact icon trigger that springs open into a ranked, grouped search field.
- [Filter toolbar](/arc/filter-toolbar): Composite toolbar combining search, facets, and sort controls.
- [Input](/arc/input): General single-line text input without search-specific chrome.

## Source

- `src/AwA.Arc.Primitives/TextFields/SearchField.cs`
- NuGet package: `AwAUI.Arc`
