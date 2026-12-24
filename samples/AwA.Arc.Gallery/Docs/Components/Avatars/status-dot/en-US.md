---
title: "Status dot"
summary: "Shape-coded live status mark for online, busy, away, degraded, offline, or custom states with in-place DrawingSurface morphing, synchronized 2.8 s halo pulse, and width-springing label transitions."
---

<Demo name="Live status morphing" />

## When to use

`StatusDot` communicates live operational or user availability without relying on color alone. Every built-in preset pairs a distinct geometric shape (`Dot`, `Bar`, `Moon`, `Diamond`, `Ring`) with a semantic tone and spoken label. When `Status` or `Label` changes, the mark continuously morphs in place on a single `DrawingSurface` with zero per-frame DOM rebuilds, while `ArcSpringWidth` crossfades the label inside a width-springing slot so adjacent content never jumps.

- **System status headers and uptime banners**: keep `Pulse="true"` (default for `"online"`) and `Announce="true"` on the summary indicator while turning `Pulse="false"` on individual region rows so lists remain calm.
- **Live job, worker, and agent state indicators**: morph smoothly between `"online"` (Operational), `"degraded"` (Warning diamond), `"busy"` (Danger bar), `"away"` (Warning crescent), and `"offline"` (Neutral ring) in real time.
- **Compact avatar corner marks**: set `ShowLabel="false"` to display only the geometric mark on an avatar badge while keeping the status word in an `sr-only` span for assistive technology.
- **Custom statuses**: pass any custom `Status` key alongside explicit `Label`, `Tone`, `Shape`, and `Color` overrides (such as `"maintenance"` with `StatusDotTone.Info` and `StatusDotShape.Ring`).

## When not to use

- **Categorical tags or multi-word metadata pills**: use [Badge](/arc/badge) for pill-enclosed labels such as `Beta`, `Paid`, or `v2.4`.
- **Multi-day historical service uptime bars**: use [Uptime status](/arc/uptime-status) for 30/90-day incident history strips.
- **Complete user identity cards with initials or photos**: use [Avatar](/arc/avatar) with `PresenceStatus` or [Presence stack](/arc/presence-stack) for live collaborative viewers.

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

<div class="flex flex-wrap items-center gap-4">
    <StatusDot Status="online" Announce="true" />
    <StatusDot Status="busy" />
    <StatusDot Status="away" />
    <StatusDot Status="degraded" />
    <StatusDot Status="offline" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var summary = new StatusDot
{
    Status = "online",
    Label = "All systems operational",
    Size = StatusDotSize.Lg,
    Announce = true,
};

var maintenance = new StatusDot
{
    Status = "maintenance",
    Label = "Scheduled maintenance",
    Tone = StatusDotTone.Info,
    Shape = StatusDotShape.Ring,
    Size = StatusDotSize.Sm,
    Pulse = false,
};
```

## Examples

### Service health list

Keep `Pulse` active on the top summary indicator and set `Pulse="false"` on individual service rows so multi-row status tables stay visually calm.

<Demo name="Service health list" />

### Presence on avatars, sizes & custom status

Set `ShowLabel="false"` when pairing `StatusDot` with an avatar or dense cell: the geometric mark renders alone while the spoken label stays inside an `sr-only` element.

<Demo name="Presence on avatars, sizes & custom status" />

## Anatomy and states

1. **Vector mark surface** (`data-slot="arc-status-dot-mark"`): single `DrawingSurface` (`8×8`, `10×10`, or `12×12` px) painting the shape-coded geometry, optional cutout (`CutoutColor` for non-surface backgrounds), and synchronized 2.8 s live halo pulse (`PulseCycleSeconds`).
2. **Width-springing label slot** (`data-slot="arc-status-dot-label"`): wraps `ArcSpringWidth` (`ArcSpring.Morph`) around the label text (`12 px` at `Sm`, `14 px` at `Md`/`Lg`) so neighboring UI elements slide smoothly rather than snapping when `Label` changes.
3. **Screen-reader fallback** (`data-slot="arc-status-dot-sr-label"`): when `ShowLabel` is `false`, renders the resolved status label inside an `sr-only` `<span>`.

### Built-in presets & shapes

| Preset `Status` | Default `Label` | Default `Tone` | Default `Shape` | Default `Pulse` |
| --- | --- | --- | --- | --- |
| `"online"` | `"Online"` | `StatusDotTone.Success` | `StatusDotShape.Dot` | `true` |
| `"busy"` | `"Busy"` | `StatusDotTone.Danger` | `StatusDotShape.Bar` | `false` |
| `"away"` | `"Away"` | `StatusDotTone.Warning` | `StatusDotShape.Moon` | `false` |
| `"degraded"` | `"Degraded"` | `StatusDotTone.Warning` | `StatusDotShape.Diamond` | `false` |
| `"offline"` | `"Offline"` | `StatusDotTone.Neutral` | `StatusDotShape.Ring` | `false` |
| Custom key (e.g. `"maintenance"`) | Capitalized `Status` | `StatusDotTone.Neutral` | `StatusDotShape.Dot` | `false` |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc classes onto the root `<span>` (`inline-flex items-center whitespace-nowrap align-middle`), and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its mark painting:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

Changing `Status` interpolates corner radius, 45° diamond rotation, ring hole ratio, horizontal bar cutout, and crescent moon cutout via spring scalars (`stiffness: 310`, `damping: 26`, settling over ~380–460 ms) alongside a `240 ms` color crossfade and `ArcSpringWidth` label slot transition. When `Pulse` resolves to `true`, a `2.8 s` synchronized halo breathes around the mark. Honors `ArcThemeManager.MotionLevel` (and `MotionLevelOverride`): **Reduced** jumps geometry immediately and shortens color fades to `120 ms` without pulsing; **Off** disables all springs, width animations, and pulse timers.

## Accessibility and keyboard

- **Color-independent recognition**: every built-in status pairs its semantic color with a distinct geometric shape (`Dot`, `Bar`, `Moon`, `Diamond`, `Ring`) and an explicit spoken label (visible or `sr-only`).
- **Live status announcements**: setting `Announce="true"` adds `role="status"` and `aria-live="polite"` to the root `<span>` so transitions announce unobtrusively to assistive technology.
- **Non-focusable status primitive**: `StatusDot` is display-only and takes no keyboard focus.

## Responsive and performance notes

- **Zero per-frame DOM rebuilds**: spring morphs, color transitions, and pulse halo ticks mutate internal scalars and call `DrawingSurface` repaint directly without triggering component `Build()` cycles.

## API reference

Public properties and callbacks on `StatusDot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Announce` | `bool` | `false` | Adds `role="status"` and `aria-live="polite"` for live status updates. |
| `Color` | `string?` | `null` | Optional custom hex/CSS color override replacing the semantic `Tone` color. |
| `CutoutColor` | `string?` | `null` | Optional cutout background color (hex) when the dot sits over a non-surface background. |
| `Label` | `string?` | `Preset / Capitalized` | Custom visible and spoken label (e.g. `"Operational"` or `"Busy until 3 pm"`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override for demos and deterministic testing. |
| `Pulse` | `bool?` | `true` for `"online"` | Synchronized 2.8 s live halo pulse (`null` enables pulsing only for `"online"`). |
| `Shape` | `StatusDotShape?` | `From preset` | Geometric mark shape override (`Dot`, `Ring`, `Bar`, `Moon`, or `Diamond`). |
| `ShowLabel` | `bool` | `true` | Shows the label beside the mark; when `false`, preserves it inside an `sr-only` span. |
| `Size` | `StatusDotSize` | `StatusDotSize.Md` | Mark size (`Sm` 8 px, `Md` 10 px, `Lg` 12 px) and label size (`12 px` at `Sm`, `14 px` otherwise). |
| `Status` | `string` | `"online"` | Preset key (`"online"`, `"busy"`, `"away"`, `"degraded"`, `"offline"`) or custom status key. |
| `Tone` | `StatusDotTone?` | `From preset` | Semantic color role override (`Success`, `Info`, `Warning`, `Danger`, or `Neutral`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring morphing, 2.8 s halo pulse, and width-springing label transitions. |
| `Reduced` | `1` | Jumps mark geometry immediately, disables halo pulse, and shortens color fades to 120 ms. |
| `Off` | `2` | Disables all morph, width-spring, and pulse timers; updates snap immediately. |

### `StatusDotShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dot` | `0` | Solid filled dot (default for `online`). |
| `Ring` | `1` | Hollow circular ring (default for `offline`). |
| `Bar` | `2` | Filled dot with centered horizontal minus cutout (default for `busy`). |
| `Moon` | `3` | Crescent moon with top-left cutout (default for `away`). |
| `Diamond` | `4` | 45°-rotated rounded square diamond (default for `degraded`). |

### `StatusDotSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Sm` | `0` | Small 8 px mark with 12 px label and 6 px gap (`gap-1.5`). |
| `Md` | `1` | Medium 10 px mark with 14 px label and 8 px gap (`gap-2`, default). |
| `Lg` | `2` | Large 12 px mark with 14 px label and 8 px gap (`gap-2`). |

### `StatusDotTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Success` | `0` | Positive operational green tone (default for `online`). |
| `Info` | `1` | Brand/informational accent tone suited for custom states such as maintenance. |
| `Warning` | `2` | Caution amber tone (default for `away` and `degraded`). |
| `Danger` | `3` | Critical/unavailable red tone (default for `busy`). |
| `Neutral` | `4` | Muted neutral tone (default for `offline` and unrecognized custom keys). |

## Related

- [Badge](/arc/badge): Compact pill label supporting 7 semantic variants and optional live status dots.
- [Avatar](/arc/avatar): Circular identity badge with deterministic OKLCH tint, initials fallback, and presence dot.
- [Uptime status](/arc/uptime-status): Multi-interval service availability timeline strip.
- [Presence stack](/arc/presence-stack): Live collaborative avatar stack with activity rings and expandable roster popover.

## Source

- `src/AwA.Arc.Primitives/Avatars/StatusDot.cs`
- NuGet package: `AwAUI.Arc`
