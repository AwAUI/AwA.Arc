---
title: "Blog grid"
summary: "A blog index with a featured post, a category filter, post cards, pagination and an in-place reader."
---

<Demo name="Blog grid" />

## When to use

`BlogGrid` provides a complete editorial index for product blogs, engineering journals, and release roundups. When `"All"` is selected, it promotes the featured story into an elevated hero card above a two-column post grid, derives category filter pills directly from `Posts`, paginates long lists with `Pagination`, and opens any clicked article in an in-place reader view with a `"Back to articles"` header action.

- **Product and engineering blogs** with several editorial categories (`Design`, `Engineering`, `Accessibility`, `Product`) and a lead story.
- **News and resource hubs** where readers filter by topic, browse multi-page archives, and read short-to-medium essays without route transitions.
- **Embedded editorial feeds** inside documentation sites or marketing landing pages.

## When not to use

- **Dated product release notes grouped by month**: use [Changelog feed](/arc/changelog-feed) for versioned updates with bulleted highlights and search.
- **Dense sortable or filterable article catalogs**: use [Table](/arc/table) or [Data grid](/arc/data-grid) when rows need column sorting or bulk actions.
- **Standalone long-form markdown documents**: use [Markdown](/arc/markdown) when rendering a single article outside an index view.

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

<BlogGrid PageSize="4" Class="max-w-5xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var blog = new BlogGrid
{
    PageSize = 4,
    Posts =
    [
        new(
            Id: "v3-launch",
            Title: "Introducing our NativeAOT desktop runtime",
            Excerpt: "Sub-40ms startup and zero-reflection Tailwind sheets across macOS, Windows, and Linux.",
            Category: "Engineering",
            Author: "Devon Brooks",
            Date: "Oct 22, 2026",
            ReadTime: "6 min read",
            Body: "First paragraph of the launch essay.\n\nSecond paragraph explaining the architecture.",
            Featured: true),
        new(
            Id: "token-audit",
            Title: "Designing semantic surface tokens",
            Excerpt: "Mapping background, surface-raised, and border-subtle tokens for effortless dark mode.",
            Category: "Design",
            Author: "Maya Lin",
            Date: "Oct 15, 2026",
            ReadTime: "5 min read",
            Body: "Why elevation tokens outperform fixed gray scales."),
    ],
};
```

### Anatomy and states

1. **Header bar**: Displays a book icon, `"Journal & Engineering Blog"` title, and subtitle in index mode; switches to `"Article reader"`, `{Category} · {ReadTime}`, and a `"Back to articles"` secondary button when an article is open.
2. **Category filter & count bar**: Renders `"All"` followed by each unique `Category` found in `Posts` as interactive `PillButton` toggles alongside the matching article count. Picking any filter resets the active page to `1`.
3. **Featured hero card (on `"All"`)**: Highlights the first post with `Featured = true` (falling back to `Posts[0]`) using `BadgeVariant.Accent`, category badge, date/read-time metadata, author `Avatar`, and a `"Read article"` prompt.
4. **Two-column post grid & pagination**: Remaining posts render in a `grid-cols-1 md:grid-cols-2` layout sliced by `PageSize`, with a centered `Pagination` control whenever `totalPages > 1`.
5. **In-place reader**: Clicking any featured or grid card opens the full article inside a `max-w-3xl` reading column, splitting `Body` on `"\n\n"` into comfortably spaced paragraphs (`leading-7`).

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Post cards and the featured hero card use `.arc-mkt-card` (`180ms` border/shadow transitions and `220ms var(--ease-arc-snappy)` transforms).
- Filter pills and `Pagination` controls inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**); under **Reduced**, `.arc-mkt-card` collapses to `120ms` opacity transitions, and **Off** disables transitions completely.

## Accessibility and keyboard

- **Semantic hierarchy & contrast**: Maintains readable foreground/secondary contrast across Light and Dark appearances via OKLCH surface tokens and displays clear `:focus-visible` outlines on filter pills, pagination buttons, and `"Back to articles"`.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the category filter pills, pagination controls, and reader `"Back to articles"` button; `Enter` or `Space` activates the focused button or pill.
- **Author identification**: Author names appear alongside `Avatar` initials so no identity relies solely on graphics.

## API reference

Public properties on `BlogGrid` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Posts` | `IReadOnlyList<BlogPostItem>?` | `null` | Editorial items rendered in the grid; falls back to seven built-in sample posts when `null` or empty. |
| `PageSize` | `int` | `4` | Maximum number of non-featured post cards shown per page (clamped to at least `1`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlogPostItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track the currently open article in the reader view. |
| `Title` | `string` | `—` | Headline rendered on the index card and at the top of the reader view. |
| `Excerpt` | `string` | `—` | Short summary snippet shown beneath `Title` in the index view. |
| `Category` | `string` | `—` | Category label used for card badges and automatic filter pill generation. |
| `Author` | `string` | `—` | Author display name paired with an automatically generated `Avatar`. |
| `Date` | `string` | `—` | Formatted publication date string shown on cards and in the reader header. |
| `ReadTime` | `string` | `—` | Estimated reading duration label (for example `"6 min read"`). |
| `Body` | `string` | `—` | Full article copy split on double newlines (`"\n\n"`) into paragraphs inside the reader. |
| `Featured` | `bool` | `false` | Marks the post as the featured hero card when the `"All"` filter is active. |

## Related

- [Changelog feed](/arc/changelog-feed): Dated product release notes with category pills, search, and expandable highlights.
- [Pagination](/arc/pagination): Standalone page navigation control used beneath the blog grid.
- [Markdown](/arc/markdown): Full markdown renderer for rich long-form articles with headings, tables, and code blocks.
- [FAQ section](/arc/faq-section): Expandable Q&A showcase with Accordion, Topic Rail, and Searchable List modes.
- [Team showcase](/arc/team-showcase): Department-filtered team grid with expandable bios.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/BlogGrid.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
