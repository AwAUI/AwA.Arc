---
title: "Lookup"
summary: "Multi-column dropdown and modal table picker with code/name/mnemonic search, pagination, recent items, favorites and quick-create."
---

<Demo name="Dropdown multi-column lookup" />

## When to use

`Lookup` — Multi-column dropdown and modal table picker with code/name/mnemonic search, pagination, recent items, favorites and quick-create.

- Use when you need multi-column dropdown and modal table picker with code/name/mnemonic search, pagination, recent items, favorites and quick-create.
- **Constrained option lists**: choose from known categories, roles, statuses, or hierarchical taxonomies without free-text typos.
- **Multi-value filtering**: combine tags, teams, or attributes in a compact single-line trigger or dual-pane shuttle control.
- **Large searchable catalogs**: locate records rapidly across long or multi-column lists with live keyboard filtering.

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

## Examples

### Modal multi-select

Open a modal picker that drafts multi-selection until explicitly confirmed.

<Demo name="Modal multi-select" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.
- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.
- **Controlled / Uncontrolled** (`Value` vs. `DefaultValue`): pass `Value` + `ValueChanged` for state ownership, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Reusable multi-column lookup control supporting both dropdown and modal table pickers, search across code/name/mnemonic (with custom pinyin/initial matcher callback), debounced cancellable async loading, local and remote pagination, single/multi-select, recent items, favorites toggle, optional quick-create action/slot, and full keyboard/ARIA support.
- **Semantic roles**: `columnheader`, `gridcell`, `status`.
- **ARIA attributes**: `aria-activedescendant`, `aria-autocomplete`, `aria-checked`, `aria-colindex`, `aria-controls`, `aria-expanded`, `aria-haspopup`, `aria-label`, `aria-live`, `aria-multiselectable`, `aria-pressed`, `aria-rowindex`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## API reference

Public properties and callbacks on `Lookup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowExpandToModal` | `bool` | `true` | When in Dropdown mode, shows a button allowing the user to expand the picker into a Modal dialog. |
| `DebounceMs` | `int` | `150` | Debounce delay in milliseconds for async searches (default 150ms; 0 runs immediately). |
| `DefaultValue` | `string` | `""` | Default selected item key when uncontrolled (Single mode). |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `EmptyText` | `string` | `"No matching records."` | Text value controlling the component's empty text content. |
| `IsClearable` | `bool` | `true` | Shows clear button when a selection exists. |
| `MaxRecentItems` | `int` | `5` | Maximum number of recent items tracked (default 5). |
| `MaxVisibleChips` | `int` | `2` | Maximum chips shown in Multiple mode trigger before folding into "+N". |
| `ModalTitle` | `string` | `"Select Record"` | Text value controlling the component's modal title content. |
| `Mode` | `LookupMode` | `Dropdown` | Dropdown popover table or Modal picker with draft confirmation. |
| `PageSize` | `int` | `10` | Rows per page for local or remote pagination. |
| `Placeholder` | `string` | `"Select record..."` | Placeholder text displayed while the input value is empty. |
| `QuickCreateLabel` | `string` | `"Create new"` | Optional quick-create button label (displayed when OnQuickCreate is set). |
| `SearchPlaceholder` | `string` | `"Search code, name, mnemonic..."` | Placeholder text displayed in the search input. |
| `SelectionMode` | `LookupSelectionMode` | `Single` | Single or Multiple selection mode. |
| `ShowFavorites` | `bool` | `true` | Shows star toggles and the Favorites filter tab (default true). |
| `ShowRecent` | `bool` | `true` | Shows the Recent filter tab (default true). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Selects the component size and spacing scale. |
| `Value` | `string?` | `null` | Controlled selected item key (Single mode). |
| `Columns` | `IReadOnlyList<LookupColumn>?` | `Code/Name/Mnemonic` | Table columns rendered inside the dropdown or modal grid. |
| `DefaultFavoriteKeys` | `IReadOnlyList<string>?` | `null` | Initial favorite item keys when uncontrolled. |
| `DefaultRecentKeys` | `IReadOnlyList<string>?` | `null` | Initial recent item keys when uncontrolled. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Default selected keys when uncontrolled (Multiple mode). |
| `FavoriteKeys` | `IReadOnlyList<string>?` | `null` | Controlled favorite item keys. |
| `Items` | `IReadOnlyList<LookupItem>` | `[]` | Local item collection for filtering, recents, and favorites. |
| `RecentKeys` | `IReadOnlyList<string>?` | `null` | Controlled recent item keys. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled selected keys (Multiple mode). |
| `FavoriteKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when favorite items toggle. |
| `ItemSelected` | `Action<LookupItem>?` | `null` | Callback invoked with the selected LookupItem (or null when cleared) in Single mode. |
| `LoadAsync` | `LookupAsyncLoader?` | `null` | Optional debounced, cancellable async query handler. |
| `MnemonicMatcher` | `Func<LookupItem, string, bool>?` | `null` | Custom initial/pinyin matching predicate. |
| `OnQuickCreate` | `Action<string>?` | `null` | Optional quick-create callback receiving the search query. |
| `OnReady` | `Action<Lookup>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `QuickCreateSlot` | `Func<string, Node>?` | `null` | Optional custom quick-create node factory receiving the current search query. |
| `RecentKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when recent items update. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when single selection changes. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when multi-selection changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSurface` | `LookupMode` | `not extracted` | Read-only active surface state exposed by the component. |
| `IsLoading` | `bool` | `not extracted` | Shows the component's loading state and suppresses normal activation while loading. |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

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

### `LookupMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dropdown` | `0` | Anchored multi-column dropdown table. |
| `Modal` | `1` | Centered modal dialog with multi-column table picker. |

### `LookupSelectionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` |  |
| `Multiple` | `1` |  |

## Related

- [Select](/arc/select): Popover option picker with outline/ghost trigger chrome, descriptions and check indicators.
- [Combobox](/arc/combobox): Searchable dropdown picker with live filtering and keyboard selection.
- [Chip group](/arc/chip-group): Single or multi-select Arc pill filter chips with active accent fill.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips, +N overflow folding and optional live search.
- [Tree select](/arc/tree-select): Dropdown tree picker with single/multiple modes, cascading checkboxes and ancestor-preserving search.

## Source

- `src/AwA.Arc.Primitives/Selects/Lookup.cs`
- NuGet package: `AwAUI.Arc`
