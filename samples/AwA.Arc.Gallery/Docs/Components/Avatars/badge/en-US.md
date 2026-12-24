---
title: "Badge"
summary: "Compact pill label supporting seven CVA semantic variants (Default, Accent, Secondary, Outline, Success, Warning, Danger) and an optional tone-matched leading status dot."
---

<Demo name="Tones" />

## When to use

`Badge` is a concise pill label (`min-h-[24px]`, `rounded-pill`) for surfacing a status, category, environment, or count beside a heading or inside a table cell. Its semantic tokens communicate meaning at a glance while keeping text concise enough not to wrap or push neighboring cells.

- **Invoice, build, and deployment statuses**: mark rows as `Paid` (`Success`), `Pending` (`Warning`), `Failed` (`Danger`), `Beta` (`Secondary`), or `Queued` (`Default`).
- **Environment and release markers**: pair `Accent` or `Outline` badges with version headers (`v2.4.0`, `Production`, `Preview`).
- **Compact status indicators with a leading dot**: set `ShowDot="true"` to prepend a 6 px tone-matched circular indicator (`Operational`, `Degraded`, `Outage`).
- **Inline metadata tags**: highlight plan tiers, regions, or category labels inside cards without interactive button chrome.

## When not to use

- **Full-sentence feedback or multi-line notices**: use [Alert](/arc/alert) for persistent inline callouts or [Toast](/arc/toast) for transient notifications.
- **Interactive filter chips or selectable tags**: use [Chip group](/arc/chip-group) when users toggle or dismiss selections.
- **KPI numbers with trends and captions**: use [Metric card](/arc/metric-card) when highlighting headline metrics.
- **Person availability on an avatar**: use `Status` on [Avatar](/arc/avatar) or [Status dot](/arc/status-dot) for morphing service health marks.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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

<div class="flex flex-wrap items-center gap-2.5">
    <Badge Variant="@BadgeVariant.Default">Default</Badge>
    <Badge Variant="@BadgeVariant.Accent">Accent</Badge>
    <Badge Variant="@BadgeVariant.Secondary">Secondary</Badge>
    <Badge Variant="@BadgeVariant.Outline">Outline</Badge>
    <Badge Variant="@BadgeVariant.Success" ShowDot="true">Operational</Badge>
    <Badge Variant="@BadgeVariant.Warning" ShowDot="true">Degraded</Badge>
    <Badge Variant="@BadgeVariant.Danger" ShowDot="true">Outage</Badge>
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var operational = new Badge
{
    Variant = BadgeVariant.Success,
    ShowDot = true,
    Children = ["Operational"],
};

var beta = new Badge
{
    Variant = BadgeVariant.Secondary,
    Children = ["Beta"],
};
```

## Examples

### Status Dots

Set `ShowDot = true` to prepend a 6 px tone-matched circular indicator (`aria-hidden="true"`) before `Children` for live operational statuses.

<Demo name="Status Dots" />

## Anatomy and states

1. **Pill container** (`data-variant`): `inline-flex min-h-[24px] items-center gap-1.5 rounded-pill border px-2.5 py-0.5 text-xs font-medium leading-tight whitespace-nowrap`.
2. **Optional status dot** (`ShowDot`): 6 px (`size-1.5`) rounded indicator colored to match the active `BadgeVariant` and hidden from assistive technology.
3. **Content slot** (`Children`): concise text label or inline icon + text.

### Variants and sizes

| Variant | Background / Border | Text color | Typical use |
| --- | --- | --- | --- |
| `BadgeVariant.Default` | `bg-surface-muted border-border` | `text-secondary` | Neutral metadata, drafts, counts |
| `BadgeVariant.Accent` | `bg-accent border-transparent` | `text-accent-foreground` | High-emphasis primary highlights |
| `BadgeVariant.Secondary` | `bg-accent-subtle border-accent/25` | `text-accent` | Beta tags, syncing, accent emphasis |
| `BadgeVariant.Outline` | `bg-transparent border-border-strong` | `text-foreground` | Subtle bordered tags and versions |
| `BadgeVariant.Success` | `bg-success-subtle border-success/25` | `text-success` | Paid, operational, passing |
| `BadgeVariant.Warning` | `bg-warning-subtle border-warning/25` | `text-warning` | Pending, degraded, expiring |
| `BadgeVariant.Danger` | `bg-danger-subtle border-danger/25` | `text-danger` | Failed, outage, blocked |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root pill, `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`, and `Children` accepts a `NodeList`.

### Design tokens

Tokens referenced by this component and its CVA variants:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- `Badge` renders inline text inside the natural reading flow; keep labels explicit (for example `"Failed"` rather than relying on red coloring alone).
- When `ShowDot` is enabled, the decorative dot carries `aria-hidden="true"` so screen readers read only the label text.
- `Badge` is non-focusable and carries no click interaction; use a [Button](/arc/button) when an indicator must act as a trigger.

## Responsive and performance notes

- `Badge` enforces `whitespace-nowrap` so status pills stay single-line; keep badge text to 1–2 short words inside narrow table cells.

## API reference

Public properties and callbacks on `Badge`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ShowDot` | `bool` | `false` | Prepends a small tone-matched indicator dot before `Children`. |
| `Variant` | `BadgeVariant` | `BadgeVariant.Default` | Semantic style: `Default`, `Accent`, `Secondary`, `Outline`, `Success`, `Warning`, or `Danger`. |
| `Children` | `NodeList?` | `null` | Badge text or inline icon + text content. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the pill. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BadgeVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Neutral muted surface pill for general metadata and counts. |
| `Accent` | `1` | Solid brand accent pill for high-emphasis labels. |
| `Secondary` | `2` | Subtle tinted accent pill suited for tags such as Beta or New. |
| `Outline` | `3` | Transparent bordered pill with strong border contrast. |
| `Success` | `4` | Semantic positive pill for healthy, paid, or passing states. |
| `Warning` | `5` | Semantic caution pill for pending, degraded, or expiring states. |
| `Danger` | `6` | Semantic error pill for failed, blocked, or outage states. |

## Related

- [Status dot](/arc/status-dot): Standalone status mark with distinct geometric shapes, halo pulse, and label morphing.
- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback, and presence dot.
- [Chip group](/arc/chip-group): Interactive selectable or dismissible pills for filters and tags.
- [Alert](/arc/alert): Multi-line inline feedback banner for explanations and actions.
- [Metric card](/arc/metric-card): Structured KPI display with trend deltas and context.

## Source

- `src/AwA.Arc.Primitives/Avatars/Badge.cs`
- NuGet package: `AwAUI.Arc`
