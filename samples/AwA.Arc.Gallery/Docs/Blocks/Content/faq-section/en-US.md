---
title: "FAQ section"
summary: "FAQs as an accordion, a topic rail, or a searchable list that highlights matches."
---

<Demo name="FAQ section" />

## When to use

`FaqSection` turns a list of `FaqEntry` questions and answers into an interactive self-service section with a live search bar and three switchable layouts (`Accordion`, `Topic Rail`, and `Searchable List`). Users can collapse and expand answers one at a time, filter by topic with per-topic item counts, or search across questions, answers, and topic labels simultaneously while seeing a live match count badge.

- **Pricing and product landing pages** answering licensing, deployment, and billing questions before visitors contact sales.
- **Categorized help hubs** using `TopicRail` to group questions by subject (`Licensing`, `Architecture`, `Motion`, `Support`).
- **Search-first Q&A lists** using `SearchableList` so users scan expanded two-column answer cards immediately as they type.

## When not to use

- **General collapsible UI panels that are not Q&A items**: use [Accordion](/arc/accordion) directly.
- **Full multi-article help centers with rich markdown, code blocks, and nested navigation**: use [Knowledge base](/arc/knowledge-base).
- **Direct support inquiries when questions remain unanswered**: link visitors to [Contact section](/arc/contact-section).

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

<FaqSection Heading="Questions about billing"
            Subheading="Plans, invoices, team seats, and cancellation terms." />
```

### C#

```csharp
using AwA.Arc.Blocks;

var faq = new FaqSection
{
    Heading = "Platform FAQ",
    Subheading = "Answers about NativeAOT builds, theming, and enterprise support.",
    Items =
    [
        new("q1", "Billing", "Can I switch between monthly and annual billing?", "Yes. Upgrades and billing-cadence changes prorate automatically on your next invoice."),
        new("q2", "Billing", "Do you offer academic or open-source discounts?", "Verified open-source maintainers and university labs receive 50% off team plans."),
        new("q3", "Security", "Where is workspace data stored?", "All tenant data is encrypted at rest in your chosen US or EU region."),
    ],
};
```

### Anatomy and layout modes

1. **Header bar**: Displays `ArcIcons.CircleHelp`, `Heading`, `Subheading`, and three layout mode `PillButton` toggles (`Accordion`, `Topic Rail`, `Searchable List`).
2. **Search & match counter row**: Pairs a `SearchField` (`"Search questions or topics..."`) with a live `Badge` showing `"{count} matching"` (switching to `BadgeVariant.Accent` whenever a query is active).
3. **Three presentation modes (`FaqLayoutMode`)**:
   - **`Accordion`**: Single-column collapsible `Accordion` (`Collapsible = true`) pre-opening `"q1"`, showing each entry's `Question` and `Topic` subtitle.
   - **`TopicRail`**: Adds a vertical/wrapping rail of topic pills with per-topic counts beside the `Accordion` (when a search query is typed, matches are searched across all topics).
   - **`SearchableList`**: Renders all matching entries expanded inside a responsive `grid-cols-1 md:grid-cols-2` grid of cards with outline topic badges.
4. **Empty state**: Shows a dashed-border message (`"No FAQ entries matched \"{query}\"."`) when zero items match.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Accordion expansion, layout pill switching, and `SearchField` interactions inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**) from `Accordion`, `SearchField`, and `Badge`.
- Under **Reduced** motion, panel and button transitions degrade to short fades without spatial movement; under **Off**, state changes snap immediately.

## Accessibility and keyboard

- **Real search input & live count**: `SearchField` provides a focusable search box with clear action, while the adjacent `Badge` updates the matching item count on every keystroke.
- **Accessible accordion headers**: Each question inside `Accordion` and `TopicRail` modes exposes semantic button and expanded state semantics via `AccordionItem`.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves across the header layout pills, `SearchField`, optional topic rail pills, and `Accordion` headers; `Enter` or `Space` switches modes, selects a topic, or toggles the focused answer.

## API reference

Public properties on `FaqSection` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Frequently asked questions"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Everything you need to know about licensing, NativeAOT, theming, and support."` | Secondary description displayed beneath `Heading`. |
| `Items` | `IReadOnlyList<FaqEntry>?` | `null` | Question-and-answer items rendered by the block; falls back to six built-in sample FAQs when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `FaqLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accordion` | `0` | Single-column collapsible accordion displaying questions with expandable answers. |
| `TopicRail` | `1` | Side rail of topic filter pills with item counts paired beside the accordion. |
| `SearchableList` | `2` | Two-column grid of expanded question-and-answer cards optimized for rapid scan filtering. |

### `FaqEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used as the `AccordionItem.Value` key to preserve open state. |
| `Topic` | `string` | `—` | Category label displayed in badges, accordion subtitles, and `TopicRail` pills. |
| `Question` | `string` | `—` | Question heading matched during search and displayed on every item. |
| `Answer` | `string` | `—` | Plain-text answer matched during search and revealed when expanded or in `SearchableList` mode. |

## Related

- [Accordion](/arc/accordion): Standalone collapsible disclosure primitive for non-FAQ content.
- [Search field](/arc/search-field): Reusable search input with clear trigger used above the FAQ list.
- [Knowledge base](/arc/knowledge-base): Multi-article help center when answers require structured guides.
- [Contact section](/arc/contact-section): Validated contact form and support channels for unanswered questions.
- [Changelog feed](/arc/changelog-feed): Filterable, searchable release notes feed grouped by month.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/FaqSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
