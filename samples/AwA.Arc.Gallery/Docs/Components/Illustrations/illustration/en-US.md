---
title: "Illustration"
summary: "Reusable retained DrawingSurface host for animated Arc architectural illustrations."
---

<Demo name="Arc retained DrawingSurface host" />

## When to use

`Illustration` is the shared framed host and retained scene-graph engine behind Arc's animated architectural diagrams ([Data flow](/arc/data-flow), [Multi-region failover](/arc/multi-region-failover), [Payment flow](/arc/payment-flow), and [Vector search](/arc/vector-search)). Use it directly whenever you want to draw a bespoke animated diagram via `OnPaint` while reusing Arc's `UIClock` scheduling, two-layer retained `DrawingSurface` caching, playback controls, keyboard shortcuts, and automatic reduced-motion poster handling.

- **Bespoke architecture diagrams**: draw custom edge PoP → gateway → cache → primary store topologies using `OnPaint` and theme-reactive `IllustrationPalette` tokens.
- **Documentation hero frames and empty states**: embed lightweight vector animations that adapt automatically to Light/Dark appearances and DPI changes without rebuilding UI nodes per frame.
- **Deterministic animation testing**: drive frames explicitly in tests or steppers via `Advance(double seconds)`, `Restart()`, `Play()`, and `Pause()`.

## When not to use

- **Built-in domain stories**: prefer [Data flow](/arc/data-flow), [Multi-region failover](/arc/multi-region-failover), [Payment flow](/arc/payment-flow), or [Vector search](/arc/vector-search) instead of redrawing those scenes manually.
- **Real quantitative metrics or charts**: use [Line chart](/arc/line-chart), [Bar chart](/arc/bar-chart), or [Gauge](/arc/gauge) when displaying live user or system measurements.
- **Static spot graphics or raster media**: a standard `Card` or image element is simpler when no continuous vector clock or step script is needed.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once at startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Without an `OnPaint` callback, `Illustration` renders a minimalist two-source → rotating core → two-destination pipeline. Supply `OnPaint` to take over stage rendering with `(DrawingContext dc, Rect bounds, float phase, IllustrationPalette palette)`.

```xml
@using AwA.Arc

<Illustration Title="Custom Pipeline Illustration"
              Badge="60fps retained"
              Caption="Raw packets enter as hollow dots, transform in the core, and fan out as solid accent squares."
              DefaultPlaying="true"
              ShowControls="true"
              IsCaptionVisible="true"
              Speed="1" />
```

```csharp
var diagram = new Illustration
{
    Title = "Edge Request Lifecycle",
    Badge = "Custom OnPaint",
    Caption = "Edge PoP → API Gateway → Redis Cache → Primary Store.",
    CanvasHeight = 200f,
    OnPaint = (dc, bounds, phase, pal) =>
    {
        float cy = bounds.Center.Y;
        var p0 = new Point(bounds.X + 40f, cy);
        var p1 = new Point(bounds.Right - 40f, cy);
        dc.DrawLine(p0, p1, pal.BorderStrong, new Stroke(1.5f, StrokeCap.Round));

        float px = p0.X + (p1.X - p0.X) * phase;
        dc.FillRoundRect(new RoundRect(new Rect(px - 4.5f, cy - 4.5f, 9f, 9f), 2.2f), pal.Accent);
    },
};
```

### Custom OnPaint scene

The `OnPaint` delegate receives the active `DrawingContext`, the canvas `Rect` bounds, a normalized `phase` in `[0, 1)`, and an `IllustrationPalette` snapshot derived from `ArcThemeManager.Tokens`. Because `Illustration` repaints only the `DrawingSurface` on each tick, `BuildCount` remains constant across animation frames.

<Demo name="Custom OnPaint scene" />

### Reduced motion poster frame

When `ArcThemeManager.MotionLevel` is `Reduced` or `Off`—or when `MotionLevelOverride` is set per instance—`Illustration` stops its `UIClock` timer immediately, sets `IsPoster = true`, hides playback buttons (`play`, `speed`, `replay`), and renders a calm static snapshot.

<Demo name="Reduced motion poster frame" />

### Anatomy and playback controls

1. **Header bar** (when using the standard host chrome): optional `Title`, optional `Badge` pill, and speed (`0.5×` / `1×` / `2×`) + replay buttons when `ShowControls` and `IsPlaybackButtonVisible` are true.
2. **Retained `DrawingSurface` stage**: renders the dotted 16 px backdrop (`ShowDottedBackdrop`), cached static `DisplayList` layer (when subclassing with the scene graph), and zero-allocation motion layer.
3. **Footer bar**: `IsCaptionVisible` draws `CurrentCaption` (crossfading smoothly on step transitions) alongside the round Play/Pause toggle button (`IsPlaybackButtonVisible`).

### Composition and shell properties

`Illustration` supports `Class` (merged onto the outer card), `Rest` (forwarded unmatched attributes), and `Ref`. Playback can be controlled declaratively (`IsPlaying`, `Paused`, `DefaultPlaying`, `Speed`) or imperatively (`Play()`, `Pause()`, `TogglePlay()`, `SetSpeed(double)`, `Restart()`, `Advance(double)`).

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Two-layer retained rendering**: static geometry is recorded once into a `DisplayList` (`StaticLayerRebuildCount` increments only on theme, scale, or text changes), while moving packets, busy rings, and `OnPaint` scenes paint directly onto the motion layer at 60 fps (`16ms` interval on `UIClock`).
- **Deterministic clock**: `Advance(double seconds)` lets tests and host controllers step exact durations without real-time wall-clock jitter.
- **Honor `ArcThemeManager.MotionLevel`**: `Full` runs `UIClock` continuously while mounted and playing; `Reduced` and `Off` switch directly to the static poster frame (`_livePhase = 0` or subclass poster state) and cancel timers.

## Accessibility and keyboard

- Root container sets `role="region"`, `tabindex="0"`, `aria-label` (via `Label`, defaulting to `"System illustration"`), and `aria-description` bound to `CurrentCaption`.
- Interactive header/footer controls (`Cycle playback speed`, `Restart illustration`, `Play illustration` / `Pause illustration`) include explicit `aria-label` attributes and `focus-visible` focus rings.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the illustration region and its control buttons. |
| `Enter` / `Space` | Toggles playback (`Play` / `Pause`) when the illustration region is focused, or activates a focused control button. |
| `R` | Restarts the scene from phase/step `0`. |

## API reference

Public properties, events, and methods on `Illustration`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Optional header title displayed above the canvas. |
| `Badge` | `string?` | `null` | Optional badge pill rendered next to `Title`. |
| `Caption` | `string?` | `null` | Optional static caption override replacing step captions. |
| `Label` | `string?` | `"System illustration"` | Accessible region name (`aria-label`) for screen readers. |
| `CanvasWidth` | `float` | `560` | Logical canvas width (`>= 260`). |
| `CanvasHeight` | `float` | `220` | Logical canvas height (`>= 140`; auto-scaled for built-in scenes unless set). |
| `DefaultPlaying` | `bool` | `true` | Initial uncontrolled playback state. |
| `IsPlaying` | `bool?` | `null` | Controlled playback state. |
| `Paused` | `bool?` | `null` | Controlled pause alias (`true` pauses playback). |
| `Speed` | `double` | `1` | Playback speed multiplier clamped to `0.25`–`4.0`. |
| `ShowControls` | `bool` | `true` | Shows playback controls (play/pause, replay, speed). |
| `IsCaptionVisible` | `bool` | `true` | Shows the caption line below the canvas. |
| `IsPlaybackButtonVisible` | `bool` | `true` | Shows the play/pause button and speed/replay buttons. |
| `AccentColor` | `Color?` | `Theme Accent` | Optional accent color override passed to scenes. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance override (`Full`, `Reduced`, or `Off`). |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Custom vector scene paint callback `(dc, bounds, phase, palette)`. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked when playback pauses or resumes. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Callback invoked when the active step changes. |
| `StepChanged` | `event EventHandler<IllustrationStepChangedEventArgs>?` | `—` | Event raised when the story advances to another step. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the root element. |
| `Step` / `StepCount` | `int` | `0 / 1` | Current 0-based step and total steps in the loop. |
| `CurrentCaption` | `string` | `read-only` | Active caption text (`Caption` override or live step caption). |
| `IsPoster` / `CurrentlyPlaying` / `IsAnimating` | `bool` | `read-only` | Poster mode, effective playing state, and active clock status. |
| `HoveredNodeId` | `string?` | `read-only` | Identifier of the currently hovered scene node, or `null`. |
| `BuildCount` / `PaintCount` / `StaticLayerRebuildCount` | `int` | `read-only` | Diagnostic counters for DOM builds, stage paints, and static `DisplayList` rebuilds. |
| `SceneNodeCount` / `PacketCount` | `int` | `read-only` | Node count and active packet slots in the fixed 64-slot pool. |
| `Play()` / `Pause()` / `TogglePlay()` | `methods` | `—` | Imperatively control playback state. |
| `SetSpeed(double)` / `Restart()` / `Advance(double)` | `methods` | `—` | Set speed, rewind to step 0, or advance deterministically by seconds. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, `UIClock` playback, and transitions. |
| `Reduced` | `1` | Reduced motion: stops animation timers and displays the static poster frame. |
| `Off` | `2` | Motion disabled: snaps immediately to the static poster frame with controls hidden. |

### `IllustrationPalette` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Background` | `Color` | `—` | Page canvas background token (`ArcDesignTokens.Background`). |
| `Surface` | `Color` | `—` | Card and node surface token (`ArcDesignTokens.Surface`). |
| `SurfaceMuted` | `Color` | `—` | Subtle muted surface fill (`ArcDesignTokens.SurfaceMuted`). |
| `Border` | `Color` | `—` | Standard hairlines and dividers (`ArcDesignTokens.Border`). |
| `BorderStrong` | `Color` | `—` | Emphasized connector and card strokes (`ArcDesignTokens.BorderStrong`). |
| `Ink` | `Color` | `—` | Primary foreground text and crisp vector ink (`ArcDesignTokens.Foreground`). |
| `Secondary` | `Color` | `—` | Secondary labels and icon strokes (`ArcDesignTokens.TextSecondary`). |
| `Muted` | `Color` | `—` | Muted annotations and captions (`ArcDesignTokens.TextMuted`). |
| `Accent` | `Color` | `—` | Active theme accent color (`ArcDesignTokens.Accent`). |
| `AccentSubtle` | `Color` | `—` | Soft tinted accent backdrop (`ArcDesignTokens.AccentSubtle`). |
| `Success` / `SuccessSubtle` | `Color` | `—` | Positive approval/healthy tone and subtle fill. |
| `Warning` / `WarningSubtle` | `Color` | `—` | Degraded/caution tone and subtle fill. |
| `Danger` / `DangerSubtle` | `Color` | `—` | Error/decline tone and subtle fill. |
| `Series1` / `Series2` / `Series3` / `Series4` | `Color` | `—` | Categorical series palette colors from active theme tokens. |

### `IllustrationStepChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Step` | `int` | `—` | Zero-based index of the active step. |
| `Caption` | `string` | `—` | Caption text associated with the new step. |

## Related

- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source

- `src/AwA.Arc.Extras/Illustrations/Illustration.cs`
- NuGet package: `AwAUI.Arc`
