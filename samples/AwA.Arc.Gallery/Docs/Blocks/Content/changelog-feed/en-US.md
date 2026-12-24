---
title: "Changelog feed"
summary: "Release notes you can filter, open in place and scroll through month by month."
---

<Demo name="Changelog feed" />

## When to use

`ChangelogFeed` renders a structured product changelog grouped chronologically by month. Visitors can filter entries by change type (`All`, `Feature`, `Improvement`, `Fix`), search across version numbers, titles, and summaries with a live `SearchField`, and expand individual release cards in place to inspect checkmark-listed highlights.

- **Product release note pages** grouped by month with semantic badges for new features, performance improvements, and fixes.
- **Developer platform changelogs** where users search directly for a version tag (such as `v2.7.4`) or keyword.
- **In-app "What's new" feeds** highlighting the latest release pre-expanded while keeping older entries compact until clicked.

## When not to use

- **Unversioned event or audit histories without search**: use [Timeline](/arc/timeline) for lightweight chronological activity streams.
- **Long-form narrative essays or engineering posts**: use [Blog grid](/arc/blog-grid) when articles have excerpts, authors, and a dedicated reader view.
- **Undated question-and-answer lists**: use [FAQ section](/arc/faq-section) or [Accordion](/arc/accordion).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<ChangelogFeed Class="max-w-4xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var feed = new ChangelogFeed
{
    Entries =
    [
        new(
            Id: "v3-1",
            Version: "v3.1.0",
            Month: "November 2026",
            Date: "Nov 08",
            Category: "Feature",
            Title: "Live workspace collaboration & cursor presence",
            Summary: "See teammate selections and inline review comments in real time.",
            Highlights:
            [
                "Sub-50ms presence sync over WebSockets",
                "Keyboard shortcut to jump to active collaborators",
            ]),
        new(
            Id: "v3-0-2",
            Version: "v3.0.2",
            Month: "October 2026",
            Date: "Oct 29",
            Category: "Fix",
            Title: "Preserve scroll offset when collapsing release cards",
            Summary: "Eliminates unexpected layout jumps on long changelog pages.",
            Highlights:
            [
                "Locks container anchor height during detail toggles",
            ]),
    ],
};
```

### Anatomy and states

1. **Header bar**: Displays a sparkles icon, `"Changelog"` title, subtitle, and an outline count badge (`"{count} releases"`).
2. **Filter & search toolbar**: Combines four category `PillButton` toggles (`All`, `Feature`, `Improvement`, `Fix`) with a compact `SearchField` (`"Filter releases..."`) that filters entries across `Title`, `Summary`, and `Version`.
3. **Month groups**: Preserves unique `Month` headers in entry order, pairing a calendar icon and uppercase month heading with a left-bordered vertical rail (`border-l border-border-subtle`) holding the month's release cards.
4. **Release cards**: Each card shows a tone-coded category `Badge` (`Accent` for `Feature`, `Success` for `Improvement`, `Warning` for `Fix`), monospace `Version`, `Date`, `Title`, `Summary`, and a `"Details"` / `"Hide"` toggle button. Expanding reveals `Highlights` with `ArcIcons.Check` icons (`v2-8` is expanded initially by default).
5. **Empty state**: Displays a dashed-border `"No release notes matched your filter."` panel when no entries match the active category and query.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## Motion

- Expanding or collapsing release highlights, toggling category pills, and typing in `SearchField` rebuild reactively and inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**) from `Badge`, `SearchField`, and button transitions.
- Under **Reduced** motion, interactive transitions degrade to quick opacity fades; under **Off**, all state changes apply immediately.

## Accessibility and keyboard

- **Descriptive category badges & toggles**: Category types pair color with explicit text labels (`Feature`, `Improvement`, `Fix`), and each card's toggle button updates its label between `"Details"` and `"Hide"` alongside `ChevronDown` / `ChevronUp`.
- **Searchable filtering**: `SearchField` provides a clear placeholder (`"Filter releases..."`) and built-in clear button, updating the header `"N releases"` badge immediately as results change.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the category filter pills, `SearchField`, and each release card's `"Details"` / `"Hide"` button; `Enter` or `Space` toggles the focused pill or expands/collapses the entry.

## API reference

Public properties on `ChangelogFeed` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Entries` | `IReadOnlyList<ChangelogEntry>?` | `null` | Release entries grouped by `Month`; falls back to five built-in sample releases when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ChangelogEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique entry key used to track expanded highlight panels. |
| `Version` | `string` | `—` | Monospace version tag (for example `"v2.8.0"`) included in search matching. |
| `Month` | `string` | `—` | Month group label (for example `"October 2026"`) used to cluster consecutive entries. |
| `Date` | `string` | `—` | Short release date text (for example `"Oct 19"`) displayed next to `Version`. |
| `Category` | `string` | `—` | Change kind (`"Feature"`, `"Improvement"`, or `"Fix"`) mapped to pill filtering and badge colors. |
| `Title` | `string` | `—` | Release headline displayed on the card and matched during search. |
| `Summary` | `string` | `—` | Concise release summary displayed beneath `Title` and matched during search. |
| `Highlights` | `IReadOnlyList<string>` | `—` | Bullet list revealed with checkmarks when the entry's `"Details"` toggle is expanded. |

## Related

- [Timeline](/arc/timeline): Lightweight chronological stream for undated or non-versioned events.
- [Blog grid](/arc/blog-grid): Editorial post index with featured card, pagination, and in-place reader.
- [FAQ section](/arc/faq-section): Searchable and filterable Q&A block with layout switching.
- [Accordion](/arc/accordion): General-purpose collapsible list for undated sections.
- [Contact section](/arc/contact-section): Validated support form paired with channels and studio hours.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ChangelogFeed.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
