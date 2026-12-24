---
title: "Expandable card"
summary: "Arc surface card whose detail body toggles cleanly on header click."
---

<Demo name="Default" />

## When to use

`ExpandableCard` is an Arc surface card whose full-width header acts as a toggle trigger for a collapsible detail body below it. Because the title, optional pill badge, and muted description stay visible while collapsed, a stack of cards remains easy to scan while letting users inspect individual payloads or logs on demand.

- **Deployment and webhook logs**: show the event name, endpoint summary, and HTTP status `Badge` in the header, and keep timing details, headers, or error stack traces collapsed until clicked.
- **Environment and security settings**: list production secret groups or key policies as compact cards that open to reveal individual variable previews or audit notes.
- **Order and shipment summaries**: display order ID, carrier status badge, and delivery estimate in the header, with itemized contents tucked inside the body.
- **Plan and subscription breakdowns**: summarize tier pricing in the header and reveal included seat quotas, rate limits, and billing notes on click.

## When not to use

- **Multiple mutually exclusive sections** laid out as a single ruled FAQ list: use [Accordion](/arc/accordion), which coordinates single-open or multi-open state across rows without separate card shadows.
- **Static cards with no hidden details**: use [Card](/arc/card) when all information should stay visible at once.
- **Browsing and triaging cards one at a time** with Pass/Keep gestures: use [Card stack](/arc/card-stack).
- **Editing records with validation and action bars**: use [Drawer](/arc/drawer), [Dialog](/arc/dialog), or [Record editor](/arc/record-editor) instead of burying a full form inside a collapsible card.
- **Plain paragraphs or rich blocks that only need a line clamp**: use [Expandable text](/arc/expandable-text) or [Expandable content](/arc/expandable-content).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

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

<div class="flex w-full max-w-xl flex-col gap-3">
    <ExpandableCard Title="Webhook delivery log"
                    Description="POST https://api.arc.design/v1/hooks/deploy"
                    Badge="200 OK"
                    DefaultExpanded="true">
        <text class="text-sm text-secondary">Delivered in 118 ms to eu-west-1 with HMAC-SHA256 signature verified.</text>
    </ExpandableCard>
    <ExpandableCard Title="Environment secrets"
                    Description="4 encrypted variables scoped to production"
                    Badge="Protected">
        <text class="text-sm text-secondary">Secrets are injected at container startup and masked in build logs.</text>
    </ExpandableCard>
</div>
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var detailsOpen = new State<bool>(false);

new ExpandableCard
{
    Title = "Pro plan",
    Description = "$24 per month · billed yearly",
    Badge = "Active",
    Expanded = detailsOpen.Value,
    ExpandedChanged = open => detailsOpen.Value = open,
    Class = "w-full max-w-xl",
    Children =
    [
        new Div
        {
            Class = "flex flex-col gap-1.5 text-sm text-secondary",
            Children =
            [
                new Text("Unlimited projects and collaborators."),
                new Text("Full-year version history and priority 4-hour support."),
            ],
        },
    ],
};
```

## Anatomy and states

### Anatomy

1. **Card surface**: renders `rounded-surface border border-border bg-surface shadow-resting` with `overflow-hidden` so header hover backgrounds clip cleanly to the card corners.
2. **Header button** (`<button type="button">`): spans the full width (`px-5 py-4`), transitions to `bg-surface-muted/60` on hover, and shows a keyboard `focus-visible` ring.
3. **Title and badge row**: renders `Title` (`text-sm font-semibold text-foreground`) beside an optional `Badge` pill (`rounded-pill bg-surface-muted px-2.5 py-0.5 text-xs font-medium text-secondary`), with `Description` (`text-xs leading-relaxed text-secondary`) stacked beneath when non-empty.
4. **Chevron**: an 18 px `ChevronDown` glyph (`arc-chevron`) that switches from muted to foreground ink and rotates 180° when open.
5. **Detail body** (`ArcSpringDisclosure`): renders `Children` inside a `role="region"` container separated by `border-t border-border-subtle px-5 py-4`.

### Controlled and uncontrolled state

- Pass `Expanded` + `ExpandedChanged` when an external toolbar button, list filter, or view model owns the open state.
- Pass `DefaultExpanded="true"` for self-managed cards—useful when a failed deployment or active alert should start open so its diagnostics are immediately visible.

### Best practices

- Keep `Title` and `Description` concise so every card in a vertical list scans at a glance; use `Badge` for short status tags such as `"200 OK"`, `"Failed"`, or `"Protected"`.
- Keep `Description` consistent across sibling cards in the same list so header heights align cleanly.
- Avoid putting critical required actions exclusively inside a collapsed card body where users might overlook them.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Body expansion runs inside `ArcSpringDisclosure` with `ArcSpring.Smooth`, keeping mid-toggle reversals smooth while rotating the 18 px chevron 180°.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- The header trigger is a native `<button type="button">` exposing `aria-expanded` (`"true"` / `"false"`) and `aria-controls` pointing to the body region ID.
- The detail body carries `role="region"`, `aria-labelledby` pointing to the header button, `aria-hidden="true"` when collapsed, and `pointer-events-none` while closed so hidden descendants cannot receive clicks.
- Provide a descriptive `aria-label` (via `Rest`) if the header title is supplemented or replaced with icon-only content.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the card header button and into focusable controls inside the body when expanded |
| `Enter` / `Space` | Expands or collapses the card when focus is on the header button |

## API reference

Public properties and callbacks on `ExpandableCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Badge` | `string?` | `null` | Optional compact pill badge positioned beside `Title`. |
| `DefaultExpanded` | `bool` | `false` | Initial expanded state when uncontrolled. |
| `Description` | `string?` | `null` | Optional muted summary line shown beneath `Title`. |
| `Expanded` | `bool?` | `null` | Controlled expanded state; pair with `ExpandedChanged`. |
| `Title` | `string` | `""` | Primary heading rendered inside the clickable header bar. |
| `ExpandedChanged` | `Action<bool>?` | `null` | Callback invoked with the next boolean state whenever the card toggles. |
| `Children` | `NodeList?` | `null` | Detail content rendered inside the collapsible card body. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the card root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Card](/arc/card): Static surface container when details do not need to collapse.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (`ExpandableClamp`) with fade mask and Read more toggle.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal, or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ExpandableCard.cs`
- NuGet package: `AwAUI.Arc`
