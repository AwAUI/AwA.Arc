---
title: "Lead scoring"
summary: "AI-ranked sales lead scoring workbench with stage tabs, search filtering, Hot/Warm/Cold score band badges, Fit/Engagement/Intent breakdown bars, and single or bulk stage moves."
---

<Demo name="Lead scoring" />

## When to use

`LeadScoring` gives revenue and sales-ops teams a transparent ranking of incoming accounts rather than an opaque score. Accounts sort automatically by descending score inside a filterable list (`All`, `Qualified`, `Nurture`, `Disqualified`) paired with account/contact search, row selection checkboxes for bulk stage moves, score band badges (`Hot` >= 80, `Warm` >= 55, `Cold` < 55), and a side breakdown panel displaying `ICP Fit`, `Product Engagement`, and `Buying Intent` progress bars alongside the key AI signal.

- **Daily SDR and AE triage**: focus immediately on `Hot` accounts (`Northwind Bio · 94`, `Harbor Logistics · 87`), inspect their buying intent signals, and move qualified leads forward.
- **Explainable score reviews**: show managers why an account ranks at a given tier across Fit, Engagement, and Intent dimensions.
- **Bulk stage cleanup**: check multiple rows and use the bulk action bar (**Move to Qualified** / **Move to Nurture**) to update pipeline stages together.

## When not to use

- **Drag-and-drop column boards**: use [Kanban board](/arc/kanban-board) when managing cards across visual swimlane columns.
- **Existing customer health and renewal risk**: use [Account health](/arc/account-health) for post-sale retention metrics.
- **Full CRM record directory**: use [CRM contacts](/arc/crm-contacts) or [Table](/arc/table) when you need multi-column tabular contact directories rather than an AI score breakdown.

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl">
    <LeadScoring Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var leadScoring = new LeadScoring
{
    Class = "max-w-5xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("LeadScoring");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the chart-bar glyph, `"Lead scoring"` title, subtitle, and a live success `Badge` (`"<N> qualified"`).
- **Stage filter & search toolbar**: combines `BlockParts.PillButton` tabs (`All`, `Qualified`, `Nurture`, `Disqualified`) with live counts and a `SearchField` matching company and contact names.
- **Ranked lead list (`lg:col-span-3`)**: sorts matching leads by score descending; each row offers a selection checkbox button, company and contact lines, current stage `Badge`, and score-band `Badge` (`Hot`, `Warm`, or `Cold`). Selecting one or more checkboxes reveals a contextual bulk action bar (**Move to Qualified**, **Move to Nurture**).
- **Score breakdown panel (`lg:col-span-2`)**: displays the selected lead's header and overall `<Score>/100` band badge, three `BlockParts.ProgressBar` rows (`ICP Fit`, `Product Engagement`, `Buying Intent`), a `"Key AI signal"` evidence card, and single-lead stage actions (**Qualify**, **Nurture**, **Disqualify**).

### Composition and shell properties

`LeadScoring` wraps `BlockParts.Shell("arc-block-lead-scoring", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Lead cards use `.arc-ai-card` (`160ms` border, background, and shadow transitions); stage filter pills use `.arc-block-pill` (`150ms`); factor progress bars use `.arc-block-bar` (`320ms` smooth width transitions).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to `120ms` opacity fades without transforms, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce single and bulk stage moves (`"Moved N lead(s) to Qualified."`).
- **Pressed state & numeric alignment**: stage pills expose `type="button"` and `aria-pressed="true|false"`; score figures use `tabular-nums`; score bands include explicit text labels (`Hot`, `Warm`, `Cold`) alongside semantic badge colors.
- **Keyboard flow**: `Tab` moves across stage filter pills, `SearchField`, bulk bar actions (when visible), row checkboxes, and the breakdown panel's **Qualify** / **Nurture** / **Disqualify** buttons.

## Responsive behavior

- Uses `grid-cols-1 lg:grid-cols-5`: below `1024px` (`lg`), the score breakdown panel stacks beneath the ranked lead list; on wide viewports they sit side by side (`3:2` column split).
- Stage tabs, search input, bulk bar controls, and action buttons use `flex-wrap` and `truncate` so company and contact labels stay tidy on compact viewports.

## API reference

Public properties and callbacks on `LeadScoring`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Call insights](/arc/call-insights): Sales call analyzer with sentiment timeline, synchronized transcript, and action checklist.
- [Account health](/arc/account-health): Post-sale account health score, risks, and recovery recommendations.
- [CRM contacts](/arc/crm-contacts): Full-page CRM contact directory screen.
- [Kanban board](/arc/kanban-board): Drag-and-drop stage columns for visual pipeline management.
- [Table](/arc/table): General data table primitive when custom sorting and column rendering are needed.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/LeadScoring.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
