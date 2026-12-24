---
title: "Docs site"
summary: "A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline."
---

<Demo name="Docs site" />

## When to use

`DocsSite` is a full-page developer documentation and API reference shell modelled after modern SDK and REST portals (shipping with the Ferry Payments API sample dataset by default). It brings together a top area switcher (`Docs` / `API reference`), version selector (`{{version}}` substitution plus `AddedIn` page filtering), a quiet folding navigation tree with monospace HTTP method badges, `⌘K` / `/` search over pages and headings, language-synced tabbed code blocks with line highlights, parameter lists, helpfulness feedback, and a scroll-synced "On this page" outline with "Copy page as Markdown".

- **Product and REST API developer portals**: serve conceptual guides and endpoint references from a single `Sections` tree with automatic `Docs` vs. `API reference` area separation and version filtering.
- **Versioned SDK documentation**: keep multi-language snippets (`curl`, `node`, `python`, `go`, etc.) synchronized across every code block via `DefaultLanguage` / `OnLanguageChange`, while interpolating `{{version}}` tokens live when switching `Versions`.
- **Interactive documentation previews inside desktop or web apps**: provide full-text modal search, depth-first Previous/Next pagination, scroll restoration per page, and copy/feedback telemetry hooks (`OnCopy`, `OnFeedback`, `OnSearch`).

## When not to use

- **Customer-facing help articles and ticket deflection**: use [Help center](/arc/help-center) when you need collections, quarterly content review tracking, search insights, and reader feedback triage.
- **Sidebar navigation shell only**: use [Docs sidebar](/arc/docs-sidebar) when composing your own outer page layout.
- **Rendering a single standalone Markdown article**: use [Markdown](/arc/markdown) paired with [Toc progress](/arc/toc-progress) for a single-page reader without multi-version routing.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and support screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<DocsSite DefaultLanguage="curl"
          DefaultVersion="2026-10-01"
          Product="@(new DocsProduct("Ferry API", "https://api.ferrypay.dev"))" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var docs = new DocsSite
{
    Product = new DocsProduct("Acme Payments", "https://api.acme.dev", Repo: "acme/docs", StatusText: "All systems operational"),
    DefaultLanguage = "curl",
    OnPageChange = (id, page) => Console.WriteLine($"Navigated to {id}: {page.Title}"),
    OnFeedback = fb => Console.WriteLine($"Feedback on {fb.PageId}: helpful={fb.Helpful}, comment={fb.Comment}"),
};
```

### Anatomy and states

1. **Top navigation bar**: Displays `EffectiveProduct` brand mark and name, gliding `Docs` / `API reference` area tabs (automatically shown when both areas exist in `VisibleSections`), version switcher pill (`SelectVersion`), `⌘K` search trigger, and compact mobile triggers for the navigation drawer and outline sheet.
2. **Folding left navigation tree**: Groups `VisibleSections` and nested `DocsPage.Children` under hairline guide lines, tagging endpoint pages with monospace HTTP method badges (`GET`, `POST`, `DELETE`, etc.) and remembering expanded ancestor groups.
3. **Centered `720 px` reading column**: Renders breadcrumbs, page title, description, copyable endpoint bar (`CopyActiveEndpoint`), structured `DocsBlock` content (prose, semantic callouts, stacked parameter lists, and language-synced tabbed code samples with line highlights), `"Was this page helpful?"` feedback stage (`ask` -> optional `comment` -> `thanks`), and depth-first Previous / Next footer links.
4. **Scroll-synced right outline**: Tracks article scroll position (`_articleScroller`), highlights the active `On this page` heading (`JumpToHeading`), and provides `"Copy page as Markdown"` (`CopyActivePageAsMarkdown`) with 1.8 s confirmation state plus `"Edit on GitHub"` when `DocsProduct.Repo` is set.
5. **Search modal and responsive sheets**: `OpenSearch` presents live-ranked results across page titles, summaries, endpoints, and section headings, preserving per-page scroll offsets when jumping between pages.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Top-bar area tabs, tabbed code-sample language selectors, and the right outline indicator support smooth gliding transitions (`_areaGliderUseGlide`, `_codeGliderUseGlide`, `_outlineGliderUseGlide`) when triggered interactively under **Full** motion.
- Honors `ArcThemeManager.MotionLevel` (and the optional `MotionLevel` override reflected via `data-arc-motion`): **Full** enables gliding indicators and page/overlay transitions, **Reduced** falls back to crisp fades without spatial glides, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Announces page navigation, version switches, language changes, search result counts, Markdown/code copy confirmations, and submitted feedback through a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Heading focus management**: Clicking or jumping to an outline heading scrolls the reading column and moves focus cleanly to the target heading once layout commits, while closing the search modal returns focus to the search trigger button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Cmd+K` / `Ctrl+K` | Opens or closes the site-wide search modal. |
| `/` | Opens the search modal when focus is outside text inputs. |
| `ArrowUp` / `ArrowDown` | Steps through search results while the search modal is open. |
| `Enter` | Navigates to the highlighted search result and closes the modal. |
| `Escape` | Clears a non-empty search query first, then closes the search modal, mobile navigation drawer, or outline sheet. |

## API reference

Public properties and callbacks on `DocsSite`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Product` | `DocsProduct?` | `null` | Product metadata (`Name`, `BaseUrl`, `Repo`, `StatusText`); defaults to `DocsSiteDemoData.DefaultProduct`. |
| `Sections` | `IReadOnlyList<DocsSection>?` | `null` | Documentation sections and nested pages; defaults to `DocsSiteDemoData.DefaultSections`. |
| `Versions` | `IReadOnlyList<DocsVersion>?` | `null` | Available API versions ordered newest first; defaults to `DocsSiteDemoData.DefaultVersions`. |
| `DefaultPage` | `string?` | `null` | Initial page ID opened on mount. |
| `DefaultVersion` | `string?` | `null` | Initial version ID selected on mount (defaults to the first entry in `EffectiveVersions`). |
| `DefaultLanguage` | `string` | `"curl"` | Initial code sample language tab selected across all tabbed code blocks. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion intensity override for testing or local control. |
| `OnPageChange` | `Action<string, DocsPage>?` | `null` | Invoked when navigating to a different documentation page (`(pageId, page)`). |
| `OnVersionChange` | `Action<string>?` | `null` | Invoked when the active API version changes. |
| `OnLanguageChange` | `Action<string>?` | `null` | Invoked when the active code sample language changes. |
| `OnFeedback` | `Action<DocsFeedback>?` | `null` | Invoked when helpfulness feedback (and optional comment) is submitted. |
| `OnSearch` | `Action<string>?` | `null` | Invoked as the search modal query updates. |
| `OnCopy` | `Action<string, string>?` | `null` | Invoked when copying `"page"`, `"endpoint"`, or `"code"` (`(kind, pageId)`). |
| `OnReady` | `Action<DocsSite>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveArea` | `string` | `not extracted` | Read-only active top-bar area (`"docs"` or `"api"`). |
| `ActiveLanguage` | `string` | `not extracted` | Read-only active code sample language ID. |
| `ActiveOutlineHeadingId` | `string?` | `not extracted` | Read-only heading ID highlighted in the right outline rail, or `null`. |
| `ActivePage` | `DocsPage?` | `not extracted` | Read-only currently displayed `DocsPage` record. |
| `ActivePageId` | `string` | `not extracted` | Read-only ID of the currently displayed page. |
| `ActiveVersionId` | `string` | `not extracted` | Read-only active version identifier. |
| `ActiveVersionIndex` | `int` | `not extracted` | Read-only zero-based index of `ActiveVersionId` in `EffectiveVersions`. |
| `EffectiveProduct` | `DocsProduct` | `not extracted` | Read-only resolved product metadata (supplied `Product` or default sample). |
| `EffectiveSourceSections` | `IReadOnlyList<DocsSection>` | `not extracted` | Read-only full unfiltered section list before version filtering. |
| `EffectiveVersions` | `IReadOnlyList<DocsVersion>` | `not extracted` | Read-only resolved version list. |
| `HasApiReferenceArea` | `bool` | `not extracted` | Read-only flag indicating whether `VisibleSections` contains API endpoint pages. |
| `HasDocsArea` | `bool` | `not extracted` | Read-only flag indicating whether `VisibleSections` contains conceptual guide pages. |
| `IsLatestVersion` | `bool` | `not extracted` | Read-only flag indicating whether `ActiveVersionIndex == 0`. |
| `IsMobileNavOpen` | `bool` | `not extracted` | Read-only flag indicating whether the narrow-viewport navigation drawer is open. |
| `IsOutlineSheetOpen` | `bool` | `not extracted` | Read-only flag indicating whether the narrow-viewport outline sheet is open. |
| `IsPageCopied` | `bool` | `not extracted` | Read-only flag indicating whether `"Copy page as Markdown"` confirmation is active. |
| `IsSearchOpen` | `bool` | `not extracted` | Read-only flag indicating whether the `⌘K` search modal is open. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only latest status message written to the polite live region. |
| `SearchQuery` | `string` | `not extracted` | Read-only current search modal query string. |
| `VisibleSections` | `IReadOnlyList<DocsSection>` | `not extracted` | Read-only sections visible under the currently selected `ActiveVersionId`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `DocsFeedback` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageId` | `string` | `—` | Identifier of the page being rated. |
| `Helpful` | `bool` | `—` | Whether the reader clicked `"Yes"` (`true`) or `"No"` (`false`). |
| `Comment` | `string?` | `null` | Optional follow-up explanation entered after clicking `"No"`. |

### `DocsPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used for routing, scroll memory, and feedback tracking. |
| `Title` | `string` | `—` | Page heading displayed in breadcrumbs, article header, and search results. |
| `Description` | `string` | `—` | Lead summary paragraph under the page title. |
| `Updated` | `string` | `—` | Last-updated label displayed in page metadata. |
| `Blocks` | `IReadOnlyList<DocsBlock>` | `—` | Ordered content blocks (prose, callouts, parameters, code samples) rendered in the article column. |
| `NavLabel` | `string?` | `null` | Optional shorter label used in the left navigation tree. |
| `UpdatedBy` | `string?` | `null` | Optional author or maintainer attribution string. |
| `Endpoint` | `DocsEndpoint?` | `null` | Optional HTTP method and path metadata that classifies the page into `API reference`. |
| `AddedIn` | `string?` | `null` | Optional version ID gating visibility when browsing older API versions. |
| `Source` | `string?` | `null` | Optional source path used to build `"Edit on GitHub"` links. |
| `Children` | `IReadOnlyList<DocsPage>?` | `null` | Optional nested child pages rendered as a collapsible navigation group. |

### `DocsProduct` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Product or API name rendered in the top bar and exported Markdown front matter. |
| `BaseUrl` | `string` | `—` | Base API origin prefixed to `DocsEndpoint.Path` when copying endpoint URLs. |
| `Repo` | `string?` | `null` | Optional `owner/repo` slug enabling `"Edit on GitHub"` links in the outline rail. |
| `StatusText` | `string?` | `null` | Optional operational status badge label shown in the chrome. |

### `DocsSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable section group identifier. |
| `Label` | `string` | `—` | Uppercase or section heading displayed in the left navigation sidebar. |
| `Pages` | `IReadOnlyList<DocsPage>` | `—` | Top-level `DocsPage` entries belonging to this section. |

### `DocsVersion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Version identifier used for `{{version}}` substitution and `AddedIn` filtering. |
| `Label` | `string` | `—` | Display label shown inside the top-bar version switcher pill. |
| `Detail` | `string?` | `null` | Optional release note or status detail shown alongside the version label. |

## Related

- [Help center](/arc/help-center): Customer knowledge base studio with collection management, search insights, and reader feedback.
- [Docs sidebar](/arc/docs-sidebar): Standalone collapsible documentation navigation sidebar.
- [Markdown](/arc/markdown): Standalone Markdown document renderer.
- [Toc progress](/arc/toc-progress): Scroll-linked table of contents indicator.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/DocsSite.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
