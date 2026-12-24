---
title: "Expanding search"
summary: "Compact icon button that springs open into a search field with suggestions and ranked, grouped results."
---

<Demo name="Console header search" />

## When to use

`ExpandingSearch` keeps search unobtrusive in crowded application headers and navigation bars. At rest it occupies only a 44 px circular icon button (`--arc-control-md`). When activated, the shell springs smoothly into a search field via `ArcSpring.Morph` and opens an anchored results panel below without displacing surrounding header controls or rebuilding the VDOM per frame.

- **Workspace and project jump in SaaS console headers**: dock the icon beside a workspace switcher, notification bell, and avatar so users can jump straight to a project, dashboard, or doc in two keystrokes.
- **Recent destinations before typing**: supply `Suggestions` to surface recent or pinned items under `SuggestionsLabel` (default `"Recent"`) the moment the field expands, making search useful before the first character is typed.
- **Dashboard and report switching in analytics toolbars**: match titles, `Meta` subtitles, and hidden `Keywords` across dozens of dashboards without adding a second toolbar row.
- **Support and operations record lookup**: distinguish similarly named tickets, customers, or orders by displaying a concise `Meta` line alongside an optional `Icon` and `Group` heading.

## When not to use

- **Filtering an already visible table, list, or grid in place**: use [Search field](/arc/search-field), which keeps the current filter query visible above the data instead of tucking it behind an icon click.
- **Custom dropdown panels with tabs, filters, or arbitrary controls**: use [Search box](/arc/search-box), which pairs an always-visible search frame with arbitrary `PopupContent` while keeping focus in the input.
- **Global action dispatch with keyboard shortcuts**: use [Command palette](/arc/command-palette) for application commands; `ExpandingSearch` is designed for finding and opening records or views.
- **Selecting and persisting a form value**: use [Combobox](/arc/combobox) or [Select](/arc/select), which retain the chosen value and integrate with form validation.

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

<ExpandingSearch Label="Search projects and docs"
                 Placeholder="Jump to project, doc, or dashboard..."
                 Anchor="ExpandingSearchAnchor.End"
                 ExpandedWidth="360"
                 MaxResults="6"
                 SuggestionsLabel="Recent"
                 Suggestions="@_recentItems"
                 Items="@_allItems"
                 OnSelect="item => NavigateTo(item.Id)" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var items = new List<ExpandingSearchItem>
{
    new("atlas", "Atlas redesign", "Project · 12 open tasks", "Projects", ArcIcons.Folder, ["roadmap", "design"]),
    new("q3", "Quarterly report", "Doc · Updated 2h ago", "Docs", ArcIcons.FileText),
    new("latency", "Edge P99 latency", "Dashboard · Live 5s", "Dashboards", ArcIcons.Activity),
};

new ExpandingSearch
{
    Label = "Search projects and docs",
    Anchor = ExpandingSearchAnchor.End,
    ExpandedWidth = 340,
    MaxResults = 6,
    SuggestionsLabel = "Recent",
    Suggestions = [items[0], items[1]],
    Items = items,
    OnSelect = item => OpenItem(item),
};
```

### Anchored at start

Pin the collapsed circle to the leading edge with `Anchor="ExpandingSearchAnchor.Start"` so the shell expands rightward into available toolbar space. Keep the control in a lane wide enough for `ExpandedWidth`; the field constrains itself to `max-w-full` and never overflows its container.

<Demo name="Anchored at start" />

### Controlled query & disabled state

Bind `Expanded` + `ExpandedChanged` and `Query` + `QueryChanged` to drive search state from a parent component or keyboard shortcut, or set `Disabled="true"` while an index is rebuilding or permissions are loading.

<Demo name="Controlled query & disabled state" />

## Anatomy and states

### Anatomy

1. **Collapsed trigger button** (`data-slot="arc-expanding-search-trigger"`): a circular 44 px (`--arc-control-md`) button displaying the `Search` icon with `AriaLabel` set to `Label`.
2. **Morphing shell** (`data-slot="arc-expanding-search-shell"` / `arc-expanding-search-field`): smoothly interpolates width and corner radius from `rounded-pill` to `rounded-control`, showing a `Search` glyph, the `<input type="search">`, and a trailing action button (`Clear search` when text is non-empty, `Close search` when empty).
3. **Anchored results panel** (`data-slot="arc-expanding-search-panel"`): a floating popover (`rounded-[20px]`, `shadow-floating`) aligned to `Start` or `End` matching `Anchor`, featuring a gliding `ArcListHighlight` indicator across rows.
4. **Group headings & result rows** (`data-slot="arc-expanding-search-group"`, `arc-expanding-search-item`): uppercase muted group headings and option rows showing an optional `Icon`, matched-span-highlighted `Title`, and optional `Meta` subtitle.
5. **Empty state** (`data-slot="arc-expanding-search-empty"`): displays `No matches for "{query}"` paired with `EmptyHint` when a non-empty query yields zero matches.

### Ranking and grouping

On each query change, `ExpandingSearch` trims the query and ranks `Items` case-insensitively across four tiers, preserving original list order within each tier:

| Tier | Match rule | Example for `"report"` |
| --- | --- | --- |
| 0 | Start of `Title` | `"Report automation"` |
| 1 | Word boundary in `Title` (after non-alphanumeric character) | `"Quarterly report"` |
| 2 | Substring inside `Title` | `"Subreport tools"` |
| 3 | Substring in `Meta` or any entry in `Keywords` | `"Revenue"` with `Meta = "Monthly report"` |

Results are truncated to `MaxResults` (default `6`) after ranking, then grouped by `Group` in the order each group first appears among the top matches.

### Interaction states

- **Controlled / uncontrolled expansion**: use `Expanded` + `ExpandedChanged` for external control, or `DefaultExpanded` for self-managed state.
- **Controlled / uncontrolled query**: use `Query` + `QueryChanged`, or `DefaultQuery` for local state.
- **Disabled** (`Disabled`): prevents expansion, dims the trigger (`opacity-50`), and blocks pointer and keyboard activation.

### Content guidelines and best practices

- Name `Label` after what the control searches (e.g., `"Search projects and docs"`) because it acts as the accessible name for both the icon button and the expanded input, as well as the fallback `Placeholder`.
- Supply `Suggestions` whenever possible so opening the search immediately surfaces useful destinations instead of an empty bar.
- Keep `MaxResults` compact (`5`–`8`) and pre-filter large catalogs before passing `Items`, since ranking runs in memory on every keystroke.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the outer alignment lane (`arc-expanding-search`), and `Rest` forwards unmatched attributes to the lane container.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Expanding and collapsing animate the shell's width directly via `MotionValue` and `ArcSpring.Morph` without per-frame VDOM rebuilds.
- The results panel opens with `animate-arc-menu-in` / `animate-arc-menu-out`, and the active row indicator glides smoothly via `ArcListHighlight`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the spring morph and glider motion; **Reduced** and **Off** jump the width immediately while keeping crisp state transitions.

## Accessibility and keyboard

- The collapsed trigger button carries `aria-label="{Label}"` and receives a `focus-visible` ring on keyboard focus.
- The expanded input carries `aria-label="{Label}"` and `type="search"`.
- Result rows render with `role="option"` and `aria-selected="true"` / `"false"` tracking the active keyboard or pointer highlight.
- Opening the popover prevents automatic focus stealing away from the input (`OnOpenAutoFocus` / `OnCloseAutoFocus` prevented).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Expands the search field and moves focus into the input. |
| `ArrowDown` | Moves highlight to the next suggestion or match, wrapping to the first item. |
| `ArrowUp` | Moves highlight to the previous suggestion or match, wrapping to the last item. |
| `Enter` (in input) | Selects the currently highlighted item, collapses the field, clears the query, and fires `OnSelect`. |
| `Escape` | Clears the query and collapses the field back to the circular icon button. |

## API reference

Public properties and callbacks on `ExpandingSearch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Anchor` | `ExpandingSearchAnchor` | `End` | Edge where the collapsed icon button rests (`Start` or `End`). |
| `DefaultExpanded` | `bool` | `false` | Initial expanded state when uncontrolled. |
| `DefaultQuery` | `string` | `""` | Initial query text when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables trigger activation and collapses any open state. |
| `EmptyHint` | `string` | `"Try a shorter word or check the spelling."` | Helper copy shown beneath the empty state heading. |
| `Expanded` | `bool?` | `null` | Controlled expanded state. |
| `ExpandedWidth` | `double` | `340` | Target expanded search field width in logical pixels (must be > 140). |
| `Label` | `string` | `"Search"` | Accessible name of the trigger button and search input; fallback for `Placeholder`. |
| `MaxResults` | `int` | `6` | Maximum number of ranked results shown (minimum 1). |
| `Placeholder` | `string?` | `null` | Placeholder inside the expanded search field; defaults to `Label`. |
| `Query` | `string?` | `null` | Controlled query text. |
| `SuggestionsLabel` | `string` | `"Recent"` | Heading shown above `Suggestions` before the user types. |
| `Items` | `IReadOnlyList<ExpandingSearchItem>` | `[]` | Searchable entries ranked by match quality and grouped by `Group`. |
| `Suggestions` | `IReadOnlyList<ExpandingSearchItem>?` | `null` | Recent or suggested entries shown when expanded and query is empty. |
| `ExpandedChanged` | `Action<bool>?` | `null` | Callback invoked when expanded state changes. |
| `OnSelect` | `Action<ExpandingSearchItem>?` | `null` | Invoked when a suggestion or match is activated via click or `Enter`. |
| `QueryChanged` | `Action<string>?` | `null` | Callback invoked when query text changes. |
| `Class` | `string?` | `null` | Additional classes merged onto the outer lane container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the outer lane element. |

## Supporting types

### `ExpandingSearchAnchor` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Pins the collapsed icon button to the leading edge and expands rightward. |
| `End` | `1` | Pins the collapsed icon button to the trailing edge and expands leftward (default). |

### `ExpandingSearchItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier used as row key and returned on selection. |
| `Title` | `string` | `—` | Primary display title shown in the result row and matched with highest weight. |
| `Meta` | `string?` | `null` | Optional secondary line (type, status, owner) rendered beneath the title and searchable. |
| `Group` | `string?` | `null` | Optional group heading under which matching items are clustered. |
| `Icon` | `SvgDocument?` | `null` | Optional 16 px SVG icon displayed at the start of the result row. |
| `Keywords` | `IReadOnlyList<string>?` | `null` | Hidden search keywords matched in tier 3 without appearing in the UI. |
| `Tag` | `object?` | `null` | Arbitrary application payload attached to the item for navigation or action handling. |

## Related

- [Search field](/arc/search-field): Always-visible search bar for in-place list and table filtering.
- [Search box](/arc/search-box): Search input paired with a non-focus-stealing custom popup surface.
- [Command palette](/arc/command-palette): Keyboard-first modal command runner for global actions and shortcuts.
- [Combobox](/arc/combobox): Searchable dropdown selector that stores a chosen value in a form.

## Source

- `src/AwA.Arc.Primitives/TextFields/ExpandingSearch.cs`
- NuGet package: `AwAUI.Arc`
