---
title: "Docs site"
summary: "A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline."
---

<Demo name="Docs site" />

## When to use

`DocsSite` — A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

- Use when you need a developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.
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

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `DocsSite`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultLanguage` | `string` | `"curl"` | Text value controlling the component's default language content. |
| `DefaultPage` | `string?` | `null` | Text value controlling the component's default page content. |
| `DefaultVersion` | `string?` | `null` | Text value controlling the component's default version content. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `Product` | `DocsProduct?` | `null` | Controls the product setting. |
| `Sections` | `IReadOnlyList<DocsSection>?` | `null` | Collection or structured sections data consumed by the component. |
| `Versions` | `IReadOnlyList<DocsVersion>?` | `null` | Collection or structured versions data consumed by the component. |
| `OnCopy` | `Action<string, string>?` | `null` | Invoked when the copy event occurs; inspect the delegate signature for its event payload. |
| `OnFeedback` | `Action<DocsFeedback>?` | `null` | Invoked when the feedback event occurs; inspect the delegate signature for its event payload. |
| `OnLanguageChange` | `Action<string>?` | `null` | Invoked after language changes; inspect the delegate signature for the updated value or event payload. |
| `OnPageChange` | `Action<string, DocsPage>?` | `null` | Invoked after page changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<DocsSite>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSearch` | `Action<string>?` | `null` | Invoked when the search event occurs; inspect the delegate signature for its event payload. |
| `OnVersionChange` | `Action<string>?` | `null` | Invoked after version changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveArea` | `string` | `not extracted` | Read-only active area state exposed by the component. |
| `ActiveLanguage` | `string` | `not extracted` | Read-only active language state exposed by the component. |
| `ActiveOutlineHeadingId` | `string?` | `not extracted` | Read-only active outline heading id state exposed by the component. |
| `ActivePage` | `DocsPage?` | `not extracted` | Read-only active page state exposed by the component. |
| `ActivePageId` | `string` | `not extracted` | Read-only active page id state exposed by the component. |
| `ActiveVersionId` | `string` | `not extracted` | Read-only active version id state exposed by the component. |
| `ActiveVersionIndex` | `int` | `not extracted` | Read-only active version index state exposed by the component. |
| `EffectiveProduct` | `DocsProduct` | `not extracted` | Read-only effective product state exposed by the component. |
| `EffectiveSourceSections` | `IReadOnlyList<DocsSection>` | `not extracted` | Read-only effective source sections state exposed by the component. |
| `EffectiveVersions` | `IReadOnlyList<DocsVersion>` | `not extracted` | Read-only effective versions state exposed by the component. |
| `HasApiReferenceArea` | `bool` | `not extracted` | Read-only has api reference area state exposed by the component. |
| `HasDocsArea` | `bool` | `not extracted` | Read-only has docs area state exposed by the component. |
| `IsLatestVersion` | `bool` | `not extracted` | Read-only is latest version state exposed by the component. |
| `IsMobileNavOpen` | `bool` | `not extracted` | Read-only is mobile nav open state exposed by the component. |
| `IsOutlineSheetOpen` | `bool` | `not extracted` | Read-only is outline sheet open state exposed by the component. |
| `IsPageCopied` | `bool` | `not extracted` | Read-only is page copied state exposed by the component. |
| `IsSearchOpen` | `bool` | `not extracted` | Read-only is search open state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `VisibleSections` | `IReadOnlyList<DocsSection>` | `not extracted` | Read-only visible sections state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DocsFeedback` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PageId` | `string` | `—` | Text data supplied by the consuming application. |
| `Helpful` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Comment` | `string?` | `—` | Text data supplied by the consuming application. |

### `DocsPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Updated` | `string` | `—` | Text data supplied by the consuming application. |
| `Blocks` | `IReadOnlyList<DocsBlock>` | `—` | Collection data supplied by the consuming application. |
| `NavLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `UpdatedBy` | `string?` | `—` | Text data supplied by the consuming application. |
| `Endpoint` | `DocsEndpoint?` | `—` | Structured data supplied by the consuming application. |
| `AddedIn` | `string?` | `—` | Text data supplied by the consuming application. |
| `Source` | `string?` | `—` | Text data supplied by the consuming application. |
| `Children` | `IReadOnlyList<DocsPage>?` | `—` | Collection data supplied by the consuming application. |

### `DocsProduct` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `BaseUrl` | `string` | `—` | Text data supplied by the consuming application. |
| `Repo` | `string?` | `—` | Text data supplied by the consuming application. |
| `StatusText` | `string?` | `—` | Text data supplied by the consuming application. |

### `DocsSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Pages` | `IReadOnlyList<DocsPage>` | `—` | Collection data supplied by the consuming application. |

### `DocsVersion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Inbox triage](/arc/inbox-triage): An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
- [Support conversation](/arc/support-conversation): A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- [Help center](/arc/help-center): A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/DocsSite.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
