---
title: "Help center"
summary: "A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question."
---

<Demo name="Help center" />

## When to use

`HelpCenter` — A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.

- Use when you need a help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`HelpCenter` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Full-page Knowledge Base & Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring & publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page Knowledge Base & Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring & publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-disabled`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Performance**: Full-page Knowledge Base & Help Center screen (1:1 port of official `uiarc.dev/components/screens/help-center`): Features the complete Fernway Help Center workspace across 4 views (Articles studio, customer-facing Help site preview, Search insights analytics, and Reader feedback inbox), 6 color-coded collections, 21 full articles with structured sections and numbered steps, Quarterly review tracker, a single retained 60fps DrawingSurface rendering interactive status/review health bars and the selected article's 14-day views sparkline with spring-animated transitions, inline article authoring & publish/unpublish with Undo toast, collection/visibility/review metadata editing, keyboard shortcuts (`/`, `N`, `ArrowUp/Down`, `Alt+ArrowUp/Down` reorder, `Escape`), and isolated leaf components achieving zero root Build rebuilds across all interactions.

## API reference

Public properties and callbacks on `HelpCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Brand` | `string` | `"Fernway"` | Text value controlling the component's brand content. |
| `DefaultArticleId` | `string?` | `null` | Text value controlling the component's default article id content. |
| `DefaultPage` | `string` | `"articles"` | Text value controlling the component's default page content. |
| `Heading` | `string` | `"How can we help?"` | Primary heading displayed by the component. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `SiteUrl` | `string` | `"https://help.fernway.app/articles"` | Text value controlling the component's site url content. |
| `Title` | `string` | `"Help center"` | Primary title displayed by the component. |
| `OnArticleChange` | `Action<HelpCenterArticle>?` | `null` | Invoked after article changes; inspect the delegate signature for the updated value or event payload. |
| `OnArticleOpen` | `Action<HelpCenterArticle>?` | `null` | Invoked when the article open event occurs; inspect the delegate signature for its event payload. |
| `OnContact` | `Action?` | `null` | Invoked when the contact event occurs; inspect the delegate signature for its event payload. |
| `OnFeedback` | `Action<string, bool, string>?` | `null` | Invoked when the feedback event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<HelpCenter>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnReorder` | `Action<string, IReadOnlyList<string>>?` | `null` | Invoked when the reorder event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCollectionId` | `string?` | `not extracted` | Read-only active collection id state exposed by the component. |
| `ActivePage` | `string` | `not extracted` | Read-only active page state exposed by the component. |
| `ActiveSectionId` | `string?` | `not extracted` | Read-only active section id state exposed by the component. |
| `Articles` | `IReadOnlyList<HelpCenterArticle>` | `not extracted` | Read-only articles state exposed by the component. |
| `Categories` | `IReadOnlyList<HelpCenterCategory>` | `not extracted` | Read-only categories state exposed by the component. |
| `DraftCount` | `int` | `not extracted` | Read-only draft count state exposed by the component. |
| `FeedbackFilter` | `string` | `not extracted` | Read-only feedback filter state exposed by the component. |
| `FeedbackItems` | `IReadOnlyList<HelpCenterFeedbackItem>` | `not extracted` | Read-only feedback items state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only has undo toast state exposed by the component. |
| `InReviewCount` | `int` | `not extracted` | Read-only in review count state exposed by the component. |
| `InsightsRange` | `string` | `not extracted` | Read-only insights range state exposed by the component. |
| `IsInsightsPanelOpen` | `bool` | `not extracted` | Read-only is insights panel open state exposed by the component. |
| `IsLinkCopied` | `bool` | `not extracted` | Read-only is link copied state exposed by the component. |
| `IsNarrowInsightsOpen` | `bool` | `not extracted` | Read-only is narrow insights open state exposed by the component. |
| `IsNarrowListOpen` | `bool` | `not extracted` | Read-only is narrow list open state exposed by the component. |
| `IsSupportRequestSent` | `bool` | `not extracted` | Read-only is support request sent state exposed by the component. |
| `MissedSearches` | `IReadOnlyList<HelpCenterMissedSearch>` | `not extracted` | Read-only missed searches state exposed by the component. |
| `OnlyMine` | `bool` | `not extracted` | Read-only only mine state exposed by the component. |
| `OnlyUnreviewed` | `bool` | `not extracted` | Read-only only unreviewed state exposed by the component. |
| `OpenFeedbackCount` | `int` | `not extracted` | Read-only open feedback count state exposed by the component. |
| `PublishedCount` | `int` | `not extracted` | Read-only published count state exposed by the component. |
| `ReviewedThisQuarterCount` | `int` | `not extracted` | Read-only reviewed this quarter count state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `Searches` | `IReadOnlyList<HelpCenterSearchQuery>` | `not extracted` | Read-only searches state exposed by the component. |
| `SelectedArticle` | `HelpCenterArticle` | `not extracted` | Read-only selected article state exposed by the component. |
| `SelectedArticleId` | `string` | `not extracted` | Read-only selected article id state exposed by the component. |
| `SiteSearchQuery` | `string` | `not extracted` | Read-only site search query state exposed by the component. |
| `SiteViewKind` | `string` | `not extracted` | Read-only site view kind state exposed by the component. |
| `SiteViewTargetId` | `string?` | `not extracted` | Read-only site view target id state exposed by the component. |
| `SortBy` | `string` | `not extracted` | Read-only sort by state exposed by the component. |
| `StatusFilter` | `string` | `not extracted` | Read-only status filter state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | Read-only toast message state exposed by the component. |
| `UnreviewedLiveCount` | `int` | `not extracted` | Read-only unreviewed live count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `HelpCenterArticle` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `CategoryId` | `string` | `—` | Text data supplied by the consuming application. |
| `Summary` | `string` | `—` | Text data supplied by the consuming application. |
| `Updated` | `string` | `—` | Text data supplied by the consuming application. |
| `Minutes` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Status` | `HelpCenterArticleStatus` | `—` | Structured data supplied by the consuming application. |
| `Views` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Votes` | `HelpCenterVotes` | `—` | Structured data supplied by the consuming application. |
| `Author` | `HelpCenterAuthor` | `—` | Structured data supplied by the consuming application. |
| `Sections` | `IReadOnlyList<HelpCenterArticleSection>` | `—` | Collection data supplied by the consuming application. |
| `Popular` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Reviewed` | `string?` | `—` | Text data supplied by the consuming application. |
| `Brand` | `string?` | `—` | Text data supplied by the consuming application. |
| `Visibility` | `HelpCenterVisibility` | `—` | Structured data supplied by the consuming application. |
| `Editable` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Body` | `string?` | `—` | Text data supplied by the consuming application. |

### `HelpCenterArticleSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Heading` | `string` | `—` | Text data supplied by the consuming application. |
| `Paragraphs` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Steps` | `IReadOnlyList<string>?` | `—` | Collection data supplied by the consuming application. |

### `HelpCenterArticleStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Published` | `0` |  |
| `Draft` | `1` |  |
| `Review` | `2` |  |

### `HelpCenterAuthor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Initials` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |
| `Email` | `string?` | `—` | Text data supplied by the consuming application. |

### `HelpCenterCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Icon` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |

### `HelpCenterFeedbackItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `ArticleId` | `string` | `—` | Text data supplied by the consuming application. |
| `Helpful` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Comment` | `string` | `—` | Text data supplied by the consuming application. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Company` | `string` | `—` | Text data supplied by the consuming application. |
| `Initials` | `string` | `—` | Text data supplied by the consuming application. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |
| `Date` | `string` | `—` | Text data supplied by the consuming application. |
| `Resolved` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `HelpCenterMissedSearch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Query` | `string` | `—` | Text data supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Last` | `string` | `—` | Text data supplied by the consuming application. |

### `HelpCenterSearchQuery` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Query` | `string` | `—` | Text data supplied by the consuming application. |
| `Count` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ClickRate` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ArticleId` | `string?` | `—` | Text data supplied by the consuming application. |

### `HelpCenterVisibility` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Public` | `0` |  |
| `Customers` | `1` |  |

### `HelpCenterVotes` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Up` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Down` | `int` | `—` | Numeric value supplied by the consuming application. |

## Related

- [Inbox triage](/arc/inbox-triage): An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
- [Support conversation](/arc/support-conversation): A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- [Docs site](/arc/docs-site): A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/HelpCenter.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
