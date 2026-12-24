---
title: "Help center"
summary: "A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question."
---

<Demo name="Help center" />

## When to use

`HelpCenter` is a full-page knowledge base studio and customer help portal (loaded with the 21-article Fernway dataset across 6 color-coded collections by default). It unites four connected views—**Articles** authoring studio, customer-facing **Help site** preview, **Search insights** analytics, and **Reader feedback** inbox—with a single retained 60fps `DrawingSurface` displaying live status/review health bars and each article's 14-day view sparkline, plus inline authoring, publish/unpublish with Undo, and quarterly review tracking.

- **Customer knowledge base and documentation operations**: author, edit, reorder (`Alt+ArrowUp/Down` or drag), review quarterly, and toggle `Public` vs. `Customers` visibility from one studio, while previewing the live customer-facing help site in place.
- **Content performance and search-gap triage**: inspect top queries, zero-result missed searches (`Dark mode`, `Zapier`, `Audit log`), and per-article 14-day view trends alongside helpfulness ratings.
- **Reader feedback resolution**: triage open vs. resolved reader comments linked directly back to the source article (`OnFeedback`, `OnArticleChange`).

## When not to use

- **Developer SDK and REST API reference portals**: use [Docs site](/arc/docs-site) for versioned endpoints, HTTP method badges, and multi-language code sample tabs.
- **Floating corner help widget inside another app**: use [Support widget](/arc/support-widget) for compact contextual lookup without a full workspace shell.
- **Rendering a single Markdown document**: use [Markdown](/arc/markdown) when no multi-collection studio or analytics panels are needed.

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

<HelpCenter Brand="Fernway"
            Heading="How can we help?"
            DefaultPage="articles"
            DefaultArticleId="sso" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var helpCenter = new HelpCenter
{
    Brand = "Fernway",
    Heading = "How can we help?",
    SiteUrl = "https://help.fernway.app/articles",
    DefaultPage = "articles",
    OnArticleOpen = article => Console.WriteLine($"Opened: {article.Title}"),
    OnFeedback = (articleId, helpful, comment) =>
        Console.WriteLine($"Feedback for {articleId}: helpful={helpful} ({comment})"),
};
```

### Anatomy and states

1. **Workspace sidebar**: Switches between `Articles`, `Help site`, `Search insights`, `Feedback` (with live open count), and the 6 color-coded collections, alongside a `Quarterly review` progress tracker (`StartQuarterlyReview`).
2. **Articles studio & insights `DrawingSurface`**: Filters by publication status (`All`, `Published`, `Draft`, `Review`), `OnlyUnreviewed`, `OnlyMine`, live search, and 4 sort modes (`Site order`, `Last updated`, `Most viewed`, `Least helpful`). The retained `DrawingSurface` paints spring-animated status/review distribution segments and a hover-inspectable 14-day view sparkline for the selected article.
3. **Inline editor & metadata panel**: Edit drafts, publish or unpublish with an Undo toast, adjust collection/visibility/review date, copy shareable article links, or reorder articles inside `Site order` mode.
4. **Customer-facing Help site preview**: Provides hero search with weighted keyword ranking (`SearchArticles`), suggestion chips, collection browsing, article breadcrumbs, numbered steps, related articles, and an interactive helpfulness prompt.
5. **Search insights and Feedback views**: Track `7d`/`30d`/`90d` search click-through rates, missed zero-result queries, and filterable (`open`/`resolved`/`all`) customer feedback items.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The analytics `DrawingSurface` interpolates status/review proportion bars (`_animFractions`) and 14-day article view sparklines (`_animSpark`) on smooth 60fps springs whenever articles or selection change, stopping the frame loop once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** animates bar and sparkline springs, **Reduced** falls back to quick transitions without spatial motion, and **Off** snaps values immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Navigation items expose `aria-current`, filter/toggle pills expose `aria-pressed`, disabled controls set `aria-disabled`, and navigation, article selection, sorting, creation, and feedback updates announce via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Publication states (`Published`, `Draft`, `Review`), visibility scopes (`Public`, `Customers`), and helpfulness percentages pair color badges with explicit text labels.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `/` | Switches to `Articles` (if needed) and focuses the studio search field. |
| `N` | Creates a new draft article and opens it for editing. |
| `ArrowUp` / `ArrowDown` | Moves selection to the previous or next visible article in `Articles` view. |
| `Alt+ArrowUp` / `Alt+ArrowDown` | Reorders the selected article within its collection when sorted by `Site order`. |
| `Escape` | Closes open workspace menus or narrow drawers, dismisses the Undo toast, or clears the active search query. |

## API reference

Public properties and callbacks on `HelpCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Help center"` | Primary title and root workspace label. |
| `Brand` | `string` | `"Fernway"` | Brand name shown in the sidebar and customer Help site preview. |
| `Heading` | `string` | `"How can we help?"` | Hero heading rendered on the customer-facing Help site home view. |
| `SiteUrl` | `string` | `"https://help.fernway.app/articles"` | Base URL used when copying article links. |
| `DefaultPage` | `string` | `"articles"` | Initial view (`"articles"`, `"site"`, `"insights"`, `"feedback"`, or `"col:<id>"`). |
| `DefaultArticleId` | `string?` | `null` | Initial selected article ID on mount (defaults to `"sso"` when `null`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnReady` | `Action<HelpCenter>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnArticleOpen` | `Action<HelpCenterArticle>?` | `null` | Invoked when a different article is selected. |
| `OnArticleChange` | `Action<HelpCenterArticle>?` | `null` | Invoked when an article's content, status, or metadata changes. |
| `OnReorder` | `Action<string, IReadOnlyList<string>>?` | `null` | Invoked when articles are reordered (`(categoryId, orderedArticleIds)`). |
| `OnFeedback` | `Action<string, bool, string?>?` | `null` | Invoked when reader helpfulness feedback is submitted (`(articleId, helpful, comment)`). |
| `OnContact` | `Action?` | `null` | Invoked when the Help site contact support action is submitted. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCollectionId` | `string?` | `not extracted` | Read-only active collection ID when scoped via `"col:<id>"`, or `null`. |
| `ActivePage` | `string` | `not extracted` | Read-only active workspace view (`"articles"`, `"site"`, `"insights"`, or `"feedback"`). |
| `ActiveSectionId` | `string?` | `not extracted` | Read-only ID of the active section inside the selected article. |
| `Articles` | `IReadOnlyList<HelpCenterArticle>` | `not extracted` | Read-only current list of help center articles. |
| `Categories` | `IReadOnlyList<HelpCenterCategory>` | `not extracted` | Read-only list of help center collections. |
| `DraftCount` | `int` | `not extracted` | Read-only count of articles in `Draft` status. |
| `FeedbackFilter` | `string` | `not extracted` | Read-only active feedback inbox filter (`"open"`, `"resolved"`, or `"all"`). |
| `FeedbackItems` | `IReadOnlyList<HelpCenterFeedbackItem>` | `not extracted` | Read-only list of reader feedback items. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only flag indicating whether the active toast offers an Undo action. |
| `InReviewCount` | `int` | `not extracted` | Read-only count of articles in `Review` status. |
| `InsightsRange` | `string` | `not extracted` | Read-only active range in Search insights (`"7d"`, `"30d"`, or `"90d"`). |
| `IsInsightsPanelOpen` | `bool` | `not extracted` | Read-only flag indicating whether the right Article Insights panel is open. |
| `IsLinkCopied` | `bool` | `not extracted` | Read-only flag indicating whether the article share link was recently copied. |
| `IsNarrowInsightsOpen` | `bool` | `not extracted` | Read-only flag indicating whether the compact insights drawer is open. |
| `IsNarrowListOpen` | `bool` | `not extracted` | Read-only flag indicating whether the compact article list drawer is open. |
| `IsSupportRequestSent` | `bool` | `not extracted` | Read-only flag indicating whether a support contact request was sent from the Help site. |
| `MissedSearches` | `IReadOnlyList<HelpCenterMissedSearch>` | `not extracted` | Read-only list of zero-result search queries. |
| `OnlyMine` | `bool` | `not extracted` | Read-only flag filtering articles to the signed-in author. |
| `OnlyUnreviewed` | `bool` | `not extracted` | Read-only flag filtering published articles not reviewed this quarter. |
| `OpenFeedbackCount` | `int` | `not extracted` | Read-only count of unresolved reader feedback items. |
| `PublishedCount` | `int` | `not extracted` | Read-only count of articles in `Published` status. |
| `ReviewedThisQuarterCount` | `int` | `not extracted` | Read-only count of published articles reviewed in the current quarter. |
| `SearchQuery` | `string` | `not extracted` | Read-only studio article search query. |
| `Searches` | `IReadOnlyList<HelpCenterSearchQuery>` | `not extracted` | Read-only list of top search queries tracked in Search insights. |
| `SelectedArticle` | `HelpCenterArticle` | `not extracted` | Read-only currently selected article record. |
| `SelectedArticleId` | `string` | `not extracted` | Read-only ID of the currently selected article. |
| `SiteSearchQuery` | `string` | `not extracted` | Read-only search query inside the customer-facing Help site preview. |
| `SiteViewKind` | `string` | `not extracted` | Read-only sub-view inside the Help site preview (`"home"`, `"category"`, or `"article"`). |
| `SiteViewTargetId` | `string?` | `not extracted` | Read-only category or article ID opened inside the Help site preview. |
| `SortBy` | `string` | `not extracted` | Read-only sort mode (`"order"`, `"updated"`, `"views"`, or `"rating"`). |
| `StatusFilter` | `string` | `not extracted` | Read-only status filter (`"all"`, `"published"`, `"draft"`, or `"review"`). |
| `ToastMessage` | `string?` | `not extracted` | Read-only active toast message, or `null`. |
| `UnreviewedLiveCount` | `int` | `not extracted` | Read-only count of published articles awaiting quarterly review. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `HelpCenterArticle` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the article. |
| `Title` | `string` | `—` | Article title displayed in the studio list, reader, and Help site. |
| `CategoryId` | `string` | `—` | Identifier referencing the parent `HelpCenterCategory`. |
| `Summary` | `string` | `—` | Short article summary shown under the title and in search results. |
| `Updated` | `string` | `—` | Last-updated date label (for example `"Nov 12, 2026"`). |
| `Minutes` | `int` | `—` | Estimated reading time in minutes. |
| `Status` | `HelpCenterArticleStatus` | `—` | Publication workflow state (`Published`, `Draft`, or `Review`). |
| `Views` | `int` | `—` | Monthly view count driving sparklines and `Most viewed` sorting. |
| `Votes` | `HelpCenterVotes` | `—` | Helpful and unhelpful vote counts for rating calculations. |
| `Author` | `HelpCenterAuthor` | `—` | Author metadata (`Name`, `Initials`, `Tone`, `Email`). |
| `Sections` | `IReadOnlyList<HelpCenterArticleSection>` | `—` | Structured content sections and optional numbered steps. |
| `Popular` | `bool` | `false` | Highlights the article on the customer Help site home page. |
| `Reviewed` | `string?` | `null` | Optional last quarterly review date label. |
| `Brand` | `string?` | `null` | Optional integration brand mark key (such as Slack, GitHub, Google, Microsoft). |
| `Visibility` | `HelpCenterVisibility` | `HelpCenterVisibility.Public` | Reader visibility scope (`Public` or `Customers`). |
| `Editable` | `bool` | `false` | Enables inline body/title editing inside the studio editor. |
| `Body` | `string?` | `null` | Optional raw Markdown/text body for editable draft articles. |

### `HelpCenterArticleSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Anchor identifier for section navigation. |
| `Heading` | `string` | `—` | Section heading rendered in the article body and outline. |
| `Paragraphs` | `IReadOnlyList<string>` | `—` | Body paragraphs displayed in this section. |
| `Steps` | `IReadOnlyList<string>?` | `null` | Optional ordered procedural steps rendered as a numbered list. |

### `HelpCenterArticleStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Published` | `0` | Live and visible on the customer-facing Help site. |
| `Draft` | `1` | Work-in-progress article editable in the studio, hidden from customers. |
| `Review` | `2` | Pending editorial or technical review prior to publishing. |

### `HelpCenterAuthor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Author's full display name. |
| `Initials` | `string` | `—` | Two-letter initials rendered in the author avatar badge. |
| `Tone` | `string` | `—` | Semantic color tone applied to the author avatar. |
| `Email` | `string?` | `null` | Optional author email address. |

### `HelpCenterCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable collection identifier. |
| `Name` | `string` | `—` | Display title of the collection. |
| `Description` | `string` | `—` | Concise summary shown on collection cards in the Help site home view. |
| `Icon` | `string` | `—` | Icon key mapped to collection icons in the sidebar and home grid. |
| `Tone` | `string` | `—` | Semantic color tone assigned to the collection badge. |

### `HelpCenterFeedbackItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the feedback entry. |
| `ArticleId` | `string` | `—` | Identifier of the `HelpCenterArticle` the comment applies to. |
| `Helpful` | `bool` | `—` | Whether the reader marked the article helpful (`true`) or not (`false`). |
| `Comment` | `string` | `—` | Reader's submitted comment text. |
| `Name` | `string` | `—` | Reader display name. |
| `Company` | `string` | `—` | Reader's organization or workspace name. |
| `Initials` | `string` | `—` | Two-letter avatar initials for the reader. |
| `Tone` | `string` | `—` | Semantic color tone for the reader's avatar. |
| `Date` | `string` | `—` | Relative or formatted submission timestamp. |
| `Resolved` | `bool` | `false` | Whether the feedback item has been marked resolved in the inbox. |

### `HelpCenterMissedSearch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Query` | `string` | `—` | Search phrase that returned zero matching articles. |
| `Count` | `int` | `—` | Number of times readers ran this zero-result query. |
| `Last` | `string` | `—` | Relative timestamp of the most recent occurrence. |

### `HelpCenterSearchQuery` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Query` | `string` | `—` | Search phrase entered by help center visitors. |
| `Count` | `int` | `—` | Total query volume within the selected insights range. |
| `ClickRate` | `double` | `—` | Fraction (`0.0`–`1.0`) of searches that resulted in an article click. |
| `ArticleId` | `string?` | `null` | Top clicked `HelpCenterArticle` ID associated with the query, or `null`. |

### `HelpCenterVisibility` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Public` | `0` | Accessible to anyone visiting the public Help site. |
| `Customers` | `1` | Restricted to signed-in workspace customers only. |

### `HelpCenterVotes` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Up` | `int` | `—` | Count of positive (`"Yes"`) helpfulness votes. |
| `Down` | `int` | `—` | Count of negative (`"No"`) helpfulness votes. |

## Related

- [Docs site](/arc/docs-site): Developer API documentation portal with HTTP tags, version switcher, and `⌘K` search.
- [Inbox triage](/arc/inbox-triage): High-speed support inbox queue with keyboard triage and undo.
- [Support conversation](/arc/support-conversation): Single-ticket agent conversation thread with internal notes and customer context.
- [Support widget](/arc/support-widget): Compact floating help widget for in-page assistance.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/HelpCenter.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
