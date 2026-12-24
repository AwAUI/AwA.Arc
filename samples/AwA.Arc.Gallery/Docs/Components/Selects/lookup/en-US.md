---
title: "Lookup"
summary: "Multi-column dropdown and modal table picker with code, name, and mnemonic search, pagination, recent items, favorites, and quick-create."
---

<Demo name="Dropdown multi-column lookup" />

## When to use

`Lookup` is an enterprise-grade record picker built for structured master data where a single label string is not enough to disambiguate items. Users can scan aligned columns (`Code`, `Name`, `Mnemonic`, or custom fields), filter locally or asynchronously across pages, switch between `All`, `Recent`, and `Favorites` tabs, and expand the dropdown into a full modal table dialog when inspecting dense rows.

- **Chart-of-accounts, ledger, and cost-center pickers**: accountants search by account code (`6100`), display name, or mnemonic initials (`OPEX`) with tabular-aligned columns.
- **Organization, warehouse, and branch selectors**: operators filter regional sites by code or region column, star frequently used branches, and jump back to recent picks.
- **Large remote ERP or CRM catalogs**: connect `LoadAsync` for debounced, cancellable server-side paging (`LookupQuery` / `LookupPageResult`) with built-in loading spinners and error retry banners.
- **Batch assignment dialogs**: set `Mode="LookupMode.Modal"` and `SelectionMode="LookupSelectionMode.Multiple"` to stage multi-row selections as a draft until the user clicks **Confirm**.
- **On-the-fly record creation**: provide `OnQuickCreate` or `QuickCreateSlot` so users can create a missing record directly from their current search query.

## When not to use

- **Short, single-column lists**: use [Select](/arc/select) when 3–10 options need only a title and optional description.
- **Lightweight single-column search**: use [Combobox](/arc/combobox) for flat searchable option lists without multi-column grids or pagination.
- **Multi-select chips over a small fixed list**: use [Multi select](/arc/multi-select) when you do not need tabular columns, recents, or modal draft confirmation.
- **Read-only tabular browsing**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when users inspect and sort records on the page rather than picking a form value.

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

### Declarative `.awaui`

```xml
@using AwA.Arc

<Lookup Items="_branches"
        Columns="_columns"
        PageSize="5"
        Value="@_selectedKey.Value"
        ValueChanged="v => _selectedKey.Value = v"
        Placeholder="Select branch..."
        SearchPlaceholder="Search code, name, or initials..." />

@code {
    readonly State<string> _selectedKey = new("bj");
    readonly LookupColumn[] _columns =
    [
        new("code", "Code", Width: "100px"),
        new("name", "Name"),
        new("region", "Region", Width: "96px"),
    ];
    readonly LookupItem[] _branches =
    [
        new("bj", "ORG-001", "Beijing HQ", "BJHQ", Fields: new Dictionary<string, string?> { ["region"] = "North" }),
        new("sh", "ORG-002", "Shanghai R&D", "SHRD", Fields: new Dictionary<string, string?> { ["region"] = "East" }),
    ];
}
```

### Programmatic C#

```csharp
var lookup = new Lookup
{
    Items = branches,
    Columns =
    [
        new("code", "Code", Width: "100px"),
        new("name", "Name"),
        new("mnemonic", "Mnemonic", Width: "96px"),
    ],
    PageSize = 8,
    DebounceMs = 150,
    MnemonicMatcher = (item, query) =>
        item.Mnemonic?.Contains(query, StringComparison.OrdinalIgnoreCase) == true,
    OnQuickCreate = query => OpenCreateBranchDialog(query),
    ItemSelected = item => Console.WriteLine(item?.Name ?? "Cleared"),
};
```

### Anatomy

1. **Trigger**: A `role="combobox"` button showing either `"{Code} · {Name}"` in single mode or removable chips + `"+N"` overflow badge (`MaxVisibleChips`) in multiple mode, along with an optional clear button (`IsClearable`) and mode icon (`ChevronDown` or `Search`).
2. **Search & expand bar**: Auto-focused search input with `aria-autocomplete="list"`, live loading spinner during async fetches, a clear-search button, and an optional maximize button (`AllowExpandToModal`) that promotes an open dropdown into the modal dialog.
3. **Scope tabs** (`ShowRecent`, `ShowFavorites`): Tab strip toggling between `All`, `Recent (N)`, and `Favorites (N)` with automatic tracking up to `MaxRecentItems`.
4. **Multi-column grid**: Header and scrollable rows (`role="grid"`, `role="columnheader"`, `role="gridcell"`) with optional multi-select checkboxes and per-row favorite star toggles.
5. **Footer & modal actions**: Displays total item count or `QuickCreateSlot`/`OnQuickCreate`, pagination controls when `totalPages > 1`, and **Cancel** / **Confirm** draft buttons when open as a modal.

### Modal multi-select

Set `Mode = LookupMode.Modal` and `SelectionMode = LookupSelectionMode.Multiple` to open a centered dialog (`max-w-[min(780px,calc(100%-2rem))]`, `max-h-[85vh]`). Selections made inside the modal are staged in a draft buffer until the user clicks **Confirm**, while **Cancel** or `Escape` discards draft edits without mutating `Value` or `Values`. Even when `Mode` defaults to `Dropdown`, users can click the header maximize icon (`AllowExpandToModal = true`) to switch seamlessly to the modal surface.

<Demo name="Modal multi-select" />

### Async remote loading and mnemonic matching

- Assign `LoadAsync` (`LookupAsyncLoader`) to query remote pages using `LookupQuery(SearchText, PageIndex, PageSize)` and return `LookupPageResult(Items, TotalCount)`.
- Built-in debounce (`DebounceMs`, default `150` ms) and `CancellationToken` cancellation supersede stale in-flight requests automatically; failed loads display an inline `role="alert"` error banner with a **Retry** button.
- Provide `MnemonicMatcher` to add custom initial, pinyin, or fuzzy matching alongside the built-in case-insensitive substring check across `Code`, `Name`, `Mnemonic`, `Description`, and `Fields`.

## Motion

- The dropdown popover enters and exits via `animate-arc-menu-in` and `animate-arc-menu-out`, while the modal backdrop and dialog panel use `animate-arc-backdrop-in` and `animate-arc-dialog-in`.
- Row highlights, checkbox indicators, and favorite star toggles transition smoothly between hover, active, and selected states.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays popover and dialog entrance transitions, **Reduced** falls back to short fades, and **Off** opens and closes immediately.

## Accessibility and keyboard

- **Semantic roles**: `combobox` on the trigger, `tablist`/`tab` on scope filters, `grid`/`columnheader`/`row`/`gridcell` on the table, `alert` on async errors, and `status` (`aria-live="polite"`) for result-count announcements.
- **ARIA attributes**: `aria-expanded`, `aria-haspopup` (`"grid"` or `"dialog"`), `aria-controls`, `aria-activedescendant`, `aria-autocomplete`, `aria-multiselectable`, `aria-rowindex`, `aria-colindex`, `aria-checked`, `aria-selected`, and `aria-pressed`.
- Programmatic methods `Open(LookupMode?)` and `Close()` let host controls manage surface state while canceling pending timers and token sources cleanly.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` / `Enter` / `Space` (trigger) | Opens the lookup in its configured `Mode` and focuses the search input. |
| `ArrowDown` / `ArrowUp` (open) | Moves the active row highlight down or up within the current page. |
| `Home` / `End` (open) | Jumps to the first or last row on the current page. |
| `PageDown` / `PageUp` (open) | Advances or rewinds by one page when paginated. |
| `Enter` (open) | Picks the active row (commits immediately in single dropdown mode; toggles or confirms in modal/multiple modes). |
| `Escape` (open) | Clears non-empty search text first; when empty, closes the lookup and restores focus to the trigger. |

## API reference

Public properties, read-only state, methods, and callbacks on `Lookup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<LookupItem>` | `[]` | Local record collection used for filtering, recents, and favorites. |
| `Columns` | `IReadOnlyList<LookupColumn>?` | `Code/Name/Mnemonic` | Column definitions rendered in the dropdown or modal grid. |
| `LoadAsync` | `LookupAsyncLoader?` | `null` | Optional debounced, cancellable async page loader delegate. |
| `MnemonicMatcher` | `Func<LookupItem, string, bool>?` | `null` | Custom initial/pinyin matching predicate OR'd with default matching. |
| `Mode` | `LookupMode` | `LookupMode.Dropdown` | Presentation surface mode (`Dropdown` or `Modal`). |
| `AllowExpandToModal` | `bool` | `true` | Shows an expand button in dropdown mode to switch into the modal dialog. |
| `SelectionMode` | `LookupSelectionMode` | `LookupSelectionMode.Single` | Single-row or multi-row selection mode. |
| `Value` | `string?` | `null` | Controlled selected item key in `Single` mode. |
| `DefaultValue` | `string` | `""` | Default selected item key when uncontrolled in `Single` mode. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when single selection changes. |
| `ItemSelected` | `Action<LookupItem?>?` | `null` | Callback invoked with the selected `LookupItem` (or `null` when cleared) in `Single` mode. |
| `Values` | `IReadOnlyList<string>?` | `null` | Controlled selected item keys in `Multiple` mode. |
| `DefaultValues` | `IReadOnlyList<string>?` | `null` | Default selected item keys when uncontrolled in `Multiple` mode. |
| `ValuesChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when multi-selection changes. |
| `RecentKeys` | `IReadOnlyList<string>?` | `null` | Controlled recent item keys. |
| `DefaultRecentKeys` | `IReadOnlyList<string>?` | `null` | Initial recent item keys when uncontrolled. |
| `RecentKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when the recent keys list updates. |
| `MaxRecentItems` | `int` | `5` | Maximum number of recent item keys retained. |
| `ShowRecent` | `bool` | `true` | Displays the **Recent** filter tab in the picker header. |
| `FavoriteKeys` | `IReadOnlyList<string>?` | `null` | Controlled favorite item keys. |
| `DefaultFavoriteKeys` | `IReadOnlyList<string>?` | `null` | Initial favorite item keys when uncontrolled. |
| `FavoriteKeysChanged` | `Action<IReadOnlyList<string>>?` | `null` | Callback invoked when favorite stars are toggled. |
| `ShowFavorites` | `bool` | `true` | Displays per-row star toggles and the **Favorites** filter tab. |
| `DebounceMs` | `int` | `150` | Debounce delay in milliseconds before firing `LoadAsync` (`0` runs immediately). |
| `PageSize` | `int` | `10` | Rows per page for local or remote pagination (`<= 0` disables local paging). |
| `MaxVisibleChips` | `int` | `2` | Maximum chips shown in the `Multiple` trigger before folding into `+N`. |
| `IsClearable` | `bool` | `true` | Shows a clear button in the trigger while a selection exists. |
| `QuickCreateLabel` | `string` | `"Create new"` | Label used on the built-in quick-create footer button when `OnQuickCreate` is set. |
| `OnQuickCreate` | `Action<string>?` | `null` | Optional quick-create callback receiving the current search query. |
| `QuickCreateSlot` | `Func<string, Node>?` | `null` | Optional custom quick-create node factory receiving the current search query. |
| `Placeholder` | `string` | `"Select record..."` | Placeholder text shown in the empty trigger. |
| `SearchPlaceholder` | `string` | `"Search code, name, mnemonic..."` | Placeholder text shown in the picker search input. |
| `EmptyText` | `string` | `"No matching records."` | Empty-state copy displayed when no rows match. |
| `ModalTitle` | `string` | `"Select Record"` | Header title displayed when open in `Modal` mode. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Trigger height preset (`Small`, `Medium`, `Large`). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the trigger. |
| `OnReady` | `Action<Lookup>?` | `null` | Invoked once after initial mount with the `Lookup` component instance. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the trigger. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsOpen` | `bool` | `false` (read-only) | Returns `true` while the dropdown or modal picker is open. |
| `IsLoading` | `bool` | `false` (read-only) | Returns `true` while an async `LoadAsync` request is in flight. |
| `ActiveSurface` | `LookupMode` | `LookupMode.Dropdown` (read-only) | Currently active surface mode (`Dropdown` or `Modal`). |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact trigger height (`--arc-control-sm`) for dense toolbars. |
| `Medium` | `1` | Standard form trigger height (`--arc-control-md`). |
| `Large` | `2` | Prominent trigger height (`--arc-control-lg`). |

### `LookupMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dropdown` | `0` | Anchored multi-column dropdown table popover beneath the trigger. |
| `Modal` | `1` | Centered modal dialog table picker with **Cancel** / **Confirm** draft workflow. |

### `LookupSelectionMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Single` | `0` | Selects a single row and synchronizes `Value` / `ItemSelected`. |
| `Multiple` | `1` | Adds a checkbox column and synchronizes `Values` with trigger chips. |

### `LookupColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Field key resolved against `LookupItem.GetField(Key)` unless `ValueAccessor` is provided. |
| `Header` | `string` | `—` | Column header title rendered at the top of the grid. |
| `Width` | `string?` | `null` | Optional CSS width (e.g. `"100px"`); `null` stretches flexibly (`flex-1`). |
| `AlignEnd` | `bool` | `false` | Right-aligns header and cell text with `tabular-nums` for numeric columns. |
| `ValueAccessor` | `Func<LookupItem, string>?` | `null` | Optional delegate returning formatted cell text without reflection. |

### `LookupItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Unique row key stored in `Value` or `Values`. |
| `Code` | `string` | `—` | Short record code (shown in the trigger alongside `Name` and matched by `"code"`). |
| `Name` | `string` | `—` | Primary human-readable name (matched by `"name"`). |
| `Mnemonic` | `string?` | `null` | Optional initials, shortcut code, or pinyin string (matched by `"mnemonic"`). |
| `Description` | `string?` | `null` | Optional secondary description included in default search matching. |
| `IsEnabled` | `bool` | `true` | Enables or disables selecting this row. |
| `Fields` | `IReadOnlyDictionary<string, string?>?` | `null` | Additional column values keyed by `LookupColumn.Key`. |

### `LookupQuery` & `LookupPageResult` (records)

| Type | Signature | Description |
| --- | --- | --- |
| `LookupQuery` | `record LookupQuery(string SearchText, int PageIndex, int PageSize)` | Trimmed search query and zero-based pagination request passed to `LoadAsync`. |
| `LookupPageResult` | `record LookupPageResult(IReadOnlyList<LookupItem> Items, int TotalCount)` | Current page of items and total matching record count returned by `LoadAsync`. |
| `LookupAsyncLoader` | `delegate Task<LookupPageResult>(LookupQuery query, CancellationToken cancellationToken)` | Cancellable async page loader delegate invoked after `DebounceMs`. |

## Related

- [Combobox](/arc/combobox): Lightweight single-column searchable dropdown for flat option lists.
- [Select](/arc/select): Compact dropdown picker for short, fixed lists without search.
- [Multi select](/arc/multi-select): Single-line multi-select with removable chips and optional live search.
- [Data grid](/arc/data-grid): Full-page sortable and filterable table for inspecting records inline.
- [Tree select](/arc/tree-select): Hierarchical dropdown picker with cascading checkboxes.

## Source

- `src/AwA.Arc.Primitives/Selects/Lookup.cs`
- `src/AwA.Arc.Primitives/Selects/LookupModels.cs`
- NuGet package: `AwAUI.Arc`
