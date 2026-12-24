---
title: "Expandable card"
summary: "Arc surface card whose detail body toggles cleanly on header click."
---

<Demo name="Default" />

## When to use

`ExpandableCard` — Arc surface card whose detail body toggles cleanly on header click.

- Use when you need arc surface card whose detail body toggles cleanly on header click.
- **Progressive disclosure**: keep long FAQs, inspector panels, or verbose copy concise until the user requests details.
- **Split workspace layouts**: let power users resize sidebars, previews, and code panes to fit their screen.
- **Bounded scrolling regions**: contain tall lists or logs inside fixed-height panels without breaking outer page layout.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-controls`, `aria-expanded`, `aria-hidden`, `aria-labelledby`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ExpandableCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Badge` | `string?` | `null` | Optional compact pill badge positioned beside the title. |
| `DefaultExpanded` | `bool` | `false` | Controls the default expanded behavior or state. |
| `Description` | `string?` | `null` | Optional muted summary shown beneath the title. |
| `Expanded` | `bool?` | `null` | Controls the expanded setting. |
| `Title` | `string` | `""` | Primary header title rendered inside the clickable header bar. |
| `ExpandedChanged` | `Action<bool>?` | `null` | Callback fired whenever the card expands or collapses. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ExpandableCard.cs`
- NuGet package: `AwAUI.Arc`
