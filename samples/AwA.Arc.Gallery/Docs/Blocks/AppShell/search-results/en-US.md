---
title: "Search results"
summary: "A workspace search page with a suggestions popup, filters whose counts follow the query, a date range, sorting, removable filter chips, highlighted results and a detail sheet."
---

<Demo name="Search results" />

## When to use

`SearchResults` is a complete workspace search surface combining a live `SearchField`, clickable query suggestions, date-range and sort selectors, category facet pills whose counts update from the current query and date window, removable filter chips, highlighted result cards, and a side-by-side detail inspector with a `CopyButton`.

- **Workspace knowledge bases and documentation hubs**: search across `Docs`, `Code`, `API`, and `Tasks` with live query highlighting (`AppBlockHelpers.HighlightText`) across titles and snippets.
- **Engineering and security consoles**: filter hits by time window (`Past 7 days`, `Past 30 days`, `Any time`) and sort by `Best match`, `Most recent`, or `Title A-Z` while inspecting file paths and relevance scores in the right pane.
- **Multi-facet triage views**: show live category counts alongside removable `Type:`, `Date:`, and `Query:` chips so users see active constraints at a glance and can clear individual filters in one click.

## When not to use

- **Global command execution or quick route jumping from anywhere**: use [Command palette](/arc/command-palette), which prioritizes verb-driven actions and shortcut badges over multi-column inspection.
- **A compact header search trigger**: use [Expanding search](/arc/expanding-search) or [Search field](/arc/search-field) when only an inline text box is needed.
- **Column-aligned tabular records with cell editing or sorting headers**: use [Table](/arc/table) paired with [Filter toolbar](/arc/filter-toolbar) or [Data grid](/arc/data-grid).
- **Picking a single value inside a form**: use [Select](/arc/select) or [Combobox](/arc/combobox).

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<SearchResults Items="@_hits"
               Suggestions="@_suggestions" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<SearchResults.SearchHit> hits =
[
    new("s1", "Auth token rotation runbook",
        "Step-by-step guide for rotating OAuth signing keys and refresh tokens without downtime.",
        "Docs", "Alex Rivera", DaysAgo: 2, RelevanceScore: 98,
        "docs/security/tokens.md", ArcIcons.BookOpen),
    new("s2", "Webhook signing secret header spec",
        "Every webhook event is signed with HMAC-SHA256 using the endpoint token in X-Arc-Signature.",
        "API", "Sam Okafor", DaysAgo: 9, RelevanceScore: 84,
        "api/webhooks/signing", ArcIcons.Zap),
];

var searchResults = new SearchResults
{
    Items = hits,
    Suggestions = ["token", "webhook", "release", "billing"],
};
```

## Anatomy and states

### Anatomy

1. **Search & controls header**: pairs a flexible `SearchField` (`"Search docs, code, APIs, and tasks..."`) with two small `Select` dropdowns for date window (`7d`, `30d`, `all`) and sort order (`relevance`, `newest`, `title`), followed by a `"Try:"` row of clickable `Suggestions` pills.
2. **Facet & active chips strip**: displays `BlockParts.PillButton` category toggles (`All`, `Docs`, `Code`, `API`, `Tasks`) with live counts computed against query and date filters, paired with removable chips (`Type: ...`, `Date: ...`, `Query: ...`) carrying an `X` dismiss button.
3. **Results column** (`lg:col-span-3`): lists matching `SearchHit` cards showing icon, match-highlighted `Title`, `Category` badge, match-highlighted `Snippet`, `Author`, age (`"2d ago"`), and monospaced `Location`. When zero items match, renders an `EmptyState` with a `"Reset filters"` button.
4. **Detail inspector** (`lg:col-span-2`): displays the selected hit's `Category` badge, `<RelevanceScore>% match`, `Title`, `Snippet`, structured metadata (`Author`, `Path`, `Updated`), and a `"Copy path"` `CopyButton` (or a dashed prompt when no result is available).

### Matching, sorting, and filtering behavior

- **Substring matching**: trims the query and checks `Title`, `Snippet`, `Category`, and `Author` with `StringComparison.OrdinalIgnoreCase`.
- **Facet counts**: category pill counts reflect `Items` filtered by the current query and `DaysAgo <= maxDays` window before category selection, so switching between `Docs` and `API` keeps accurate sibling counts visible.
- **Sorting**: supports descending `RelevanceScore` (`"relevance"`), ascending `DaysAgo` (`"newest"`), and case-insensitive `Title` (`"title"`).

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-search-results` card shell, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Result cards animate border and background hover/selection transitions over `140ms` (`--ease-arc-standard`) via `.arc-app-row`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades, and **Off** snaps immediately with `transition: none`.

## Accessibility and keyboard

- Category facet pills expose `aria-pressed="true" | "false"`, and result cards, removable chips, and suggestion pills render as native `<button type="button">` elements in standard `Tab` order.
- Provide a descriptive `aria-label` (via `Rest` or button attributes) when customizing icon-only controls such as removable filter chips.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the `SearchField`, date/sort `Select` controls, suggestion pills, facet pills, removable chips, result cards, and inspector `CopyButton`. |
| `Enter` / `Space` | Selects the focused suggestion, category facet, result card, or copies the inspected `Location` path. |

## API reference

Public properties and callbacks on `SearchResults`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<SearchHit>` | `6 items` | Searchable corpus of `SearchHit` entries filtered by query, category, and date window. |
| `Suggestions` | `IReadOnlyList<string>` | `5 items` | Quick-fill query terms rendered as clickable `"Try:"` pills beneath the search input (`["token", "webhook", "release", "billing", "onboarding"]` by default). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SearchHit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track the currently inspected result. |
| `Title` | `string` | `—` | Result heading searched, highlighted on match, and used for A–Z sorting. |
| `Snippet` | `string` | `—` | Excerpt text searched, highlighted on match, and shown in both the card and inspector. |
| `Category` | `string` | `—` | Facet category matched against the category filter pills (`"Docs"`, `"Code"`, `"API"`, `"Tasks"`). |
| `Author` | `string` | `—` | Creator or maintainer name included in search matching and inspector metadata. |
| `DaysAgo` | `int` | `—` | Age in days used by the `7d` / `30d` / `all` date window filter and `Most recent` sort. |
| `RelevanceScore` | `int` | `—` | Numeric match score (`0–100`) used for `Best match` sorting and displayed in the inspector. |
| `Location` | `string` | `—` | Repository path, document route, or resource URI displayed in monospace and copied by `CopyButton`. |
| `Icon` | `SvgDocument` | `—` | `16px` leading icon displayed beside the result title. |

## Related

- [Command palette](/arc/command-palette): Keyboard-driven command and navigation palette with shortcut badges.
- [Search field](/arc/search-field): Standalone search input primitive with clear trigger and shortcut hint.
- [Expanding search](/arc/expanding-search): Compact header search button that expands into an inline input.
- [Filter toolbar](/arc/filter-toolbar): Filter strip for pairing structured filters with tables or lists.
- [Empty state](/arc/empty-state): Standalone empty-state view shown when filters yield no results.
- [Copy button](/arc/copy-button): One-click clipboard button used in the inspector panel to copy `Location`.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/SearchResults.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
