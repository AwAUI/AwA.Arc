---
title: "Observability trace"
summary: "Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map."
---

<Demo name="Checkout request" />

## When to use

`ObservabilityTrace` — Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.

- Use when you need distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Compact waterfall

A paused request with a custom span tree and no service map.

<Demo name="Compact waterfall" />

## Anatomy and states

`ObservabilityTrace` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- An animated distributed trace illustration.
- The loop runs only while something moves: it stops when paused (after easing to rest), at speed 0, off screen, while the window is hidden, and under reduced motion (which shows the finished trace).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `figure`, `img`.
- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Hovering a span or a service highlights both and shows a short tag (mouse only).

## API reference

Public properties and callbacks on `ObservabilityTrace`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Color of the playhead, running spans, packets, and the slow span. Defaults to the accent token; errors stay on the danger token. |
| `Caption` | `string?` | `null` | Optional visible caption under the diagram. |
| `HideMap` | `bool` | `false` | Show the waterfall alone. |
| `Label` | `string?` | `null` | Accessible description of the diagram. Built from the spans, the slow span, and the failures when left out. |
| `Labels` | `ObservabilityTraceLabels` | `ObservabilityTraceLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (otherwise the theme's motion level). |
| `Paused` | `bool` | `false` | Hold the diagram still. |
| `Speed` | `double` | `1` | Scale playback speed. |
| `Title` | `string?` | `null` | Name of the traced request in the header. Defaults to the root span name. |
| `Services` | `IReadOnlyList<TraceService>?` | `null` | Name the services referenced by spans. |
| `Spans` | `IReadOnlyList<TraceSpan>?` | `null` | Supply operations with start and duration in milliseconds. |
| `CaptionContent` | `Node?` | `null` | Optional rich caption content under the diagram (used instead of Caption when set). |
| `Class` | `string?` | `null` | Extra classes on the root figure. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Inline styles on the root figure. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ObservabilityTraceLabels` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Slow` | `string` | `—` | Text data supplied by the consuming application. |
| `Error` | `string` | `—` | Text data supplied by the consuming application. |
| `Spans` | `string` | `—` | The spans of one trace. Defaults to a 7 span checkout trace. |
| `Services` | `string` | `—` | Names and marks for the service map. Defaults to Gateway, Auth, Checkout, Inventory, Postgres, Payments, Email. A service without an entry is named after its id. |

### `TraceService` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible description of the diagram. Built from the spans, the slow span, and the failures when left out. |
| `Icon` | `string?` | `—` | Text data supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `IconContent` | `Node?` | `—` | Any node used as the mark instead of Icon (rendered at 16 by 16 over the node). |

### `TraceSpan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Service` | `string` | `—` | Text data supplied by the consuming application. |
| `StartMs` | `double` | `—` | Numeric value supplied by the consuming application. |
| `DurationMs` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ParentId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Error` | `string?` | `—` | Text data supplied by the consuming application. |
| `Slow` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Failed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsFailed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.
- [Model training](/arc/model-training): Live loss curve & gradient descent step training diagram.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/ObservabilityTrace.cs`
- NuGet package: `AwAUI.Arc.Special`
