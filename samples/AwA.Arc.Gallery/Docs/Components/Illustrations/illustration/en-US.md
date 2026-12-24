---
title: "Illustration"
summary: "Reusable retained DrawingSurface host for animated Arc architectural illustrations."
---

<Demo name="Arc retained DrawingSurface host" />

## When to use

`Illustration` — Reusable retained DrawingSurface host for animated Arc architectural illustrations.

- Use when you need reusable retained DrawingSurface host for animated Arc architectural illustrations.
- **Technical landing pages and empty states**: explain architecture, routing, or data pipelines visually using theme-reactive motion.
- **Interactive docs walkthroughs**: let readers inspect state transitions and packet flows directly inside documentation.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Custom OnPaint scene

Supply an OnPaint delegate to draw any bespoke architectural diagram with live phase [0..1) and active IllustrationPalette tokens.

<Demo name="Custom OnPaint scene" />

### Reduced motion poster frame

Under Reduced or Off motion, Illustration immediately stops its clock and renders a calm static poster frame.

<Demo name="Reduced motion poster frame" />

## Anatomy and states

Use Illustration directly for custom architectural diagrams, or pick one of the four official Arc scenes: DataFlow, MultiRegionFailover, PaymentFlow, or VectorSearch.

`Illustration` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- Shared framed host and retained scene-graph engine for animated Arc technical illustrations (DataFlow, MultiRegionFailover, PaymentFlow, VectorSearch).
- Can also be used directly with OnPaint for custom animated architecture diagrams.
- Renders onto a retained two-layer DrawingSurface (cached static DisplayList + zero-allocation motion layer) with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-description`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Performance**: Renders onto a retained two-layer DrawingSurface (cached static DisplayList + zero-allocation motion layer) with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `Illustration`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | Optional accent color override for animated trails and marks. |
| `Badge` | `string?` | `null` | Optional badge pill rendered next to the title. |
| `CanvasHeight` | `float` | `220` | Canvas height in logical pixels (default 220 for base host; auto-scaled for built-in scenes unless explicitly set). |
| `CanvasWidth` | `float` | `560` | Canvas width in logical pixels (default 560). |
| `Caption` | `string?` | `null` | The caption of the step. |
| `DefaultPlaying` | `bool` | `true` | Initial uncontrolled playback state (default true). |
| `IsCaptionVisible` | `bool` | `true` | Shows the caption line under the diagram (default true, matching AwA.Arc). |
| `IsPlaybackButtonVisible` | `bool` | `true` | Shows the play / pause button (default true, matching AwA.Arc). |
| `IsPlaying` | `bool?` | `null` | Controlled playback state. |
| `Label` | `string?` | `Per-scene` | Accessible region description for screen readers. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (Full, Reduced, or Off). |
| `Paused` | `bool?` | `null` | Official Arc alias for pausing playback (`paused`). |
| `ShowControls` | `bool` | `true` | Shows playback controls (play/pause, replay, speed) when true (default true). |
| `Speed` | `double` | `1` | Playback speed multiplier (clamped to 0.25–4, default 1). |
| `Title` | `string?` | `null` | Header title displayed above the illustration canvas (optional). |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback pauses or resumes. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Custom retained DrawingSurface paint callback. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Callback invoked when the story moves to another step. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Total number of times Build executed (must stay constant across animation frames). |
| `CurrentCaption` | `string` | `not extracted` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | Packets currently alive in the fixed 64-slot pool. |
| `PaintCount` | `int` | `not extracted` | Total number of times the stage DrawingSurface painted. |
| `SceneNodeCount` | `int` | `not extracted` | Nodes in the scene graph (including hidden anchors). |
| `StaticLayerRebuildCount` | `int` | `not extracted` | Total number of times the cached static layer DisplayList was re-recorded. |
| `Step` | `int` | `not extracted` | The step now shown (0-based). |
| `StepCount` | `int` | `not extracted` | Read-only step count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `IllustrationPalette` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Surface` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SurfaceMuted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Border` | `Color` | `—` | Structured data supplied by the consuming application. |
| `BorderStrong` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Ink` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Secondary` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Muted` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Accent` | `Color` | `—` | Structured data supplied by the consuming application. |
| `AccentSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Success` | `Color` | `—` | Structured data supplied by the consuming application. |
| `SuccessSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Warning` | `Color` | `—` | Structured data supplied by the consuming application. |
| `WarningSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Danger` | `Color` | `—` | Structured data supplied by the consuming application. |
| `DangerSubtle` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series1` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series2` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series3` | `Color` | `—` | Structured data supplied by the consuming application. |
| `Series4` | `Color` | `—` | Structured data supplied by the consuming application. |

## Related

- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source

- `src/AwA.Arc.Extras/Illustrations/Illustration.cs`
- NuGet package: `AwAUI.Arc`
