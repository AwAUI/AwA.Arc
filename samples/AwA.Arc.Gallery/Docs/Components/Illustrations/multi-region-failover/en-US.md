---
title: "Multi-region failover"
summary: "2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber."
---

<Demo name="2.5D isometric failover stage" />

## When to use

`MultiRegionFailover` — 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.

- Use when you need 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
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

### Custom regions & reduced-motion failover frame

Customize Hostname, region codes/names, and baseline traffic; under Reduced motion the stage shows the settled failover state and the step bar switches between settled frames.

<Demo name="Custom regions & reduced-motion failover frame" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Official Arc animated Multi-Region Failover illustration on a layered 2.5D isometric stage: worldwide users stream requests along parabolic 3D arcs with floor shadows through a global load balancer (circular weight dial + split bar) to two six-instance isometric region platforms.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `MultiRegionFailover`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Controls the accent color setting. |
| `Badge` | `string?` | `null` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | Caption text rendered with the component. |
| `Controls` | `bool` | `true` | Shows the 6-step scrubber bar and Pause button below the stage (default true). |
| `DefaultPlaying` | `bool` | `true` | Controls the default playing behavior or state. |
| `Hostname` | `string` | `"api.acme.dev"` | Hostname displayed beneath the load balancer pedestal. |
| `IsAutomatic` | `bool` | `true` | When true (default), loops automatically through all 6 failover stages; when false, stays balanced until FailRegion or step click. |
| `IsCaptionVisible` | `bool` | `true` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | Controls the is playing setting. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Labels` | `MultiRegionFailoverLabels` | `MultiRegionFailoverLabels` | Label and localization strings consumed by the component. |
| `LatencyMs` | `double` | `38` | Baseline p50 latency in ms of the primary region at 50/50 split (default 38 ms). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | Controls the paused setting. |
| `PrimaryRegionLabel` | `string?` | `null` | Optional display name for the primary region (defaults to friendly name derived from region code, e.g. `"US East"`). |
| `RequestsPerSecond` | `double` | `12000` | Total requests per second emitted by worldwide users (default 12,000). |
| `SecondaryRegionLabel` | `string?` | `null` | Optional display name for the secondary region (defaults to friendly name derived from region code, e.g. `"EU West"`). |
| `ShowControls` | `bool` | `true` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | Controls the speed setting. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Regions` | `IReadOnlyList<string>?` | `us-east-1, eu-west-1` | Region codes displayed above/below the two 6-instance slabs. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `PrimaryRegionChanged` | `Action<string>?` | `null` | Callback invoked with the promoted region code. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePrimaryName` | `string` | `not extracted` | Read-only active primary name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | Read-only currently playing state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Read-only paint count state exposed by the component. |
| `PrimaryRegion` | `int` | `not extracted` | Read-only primary region state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | Read-only step count state exposed by the component. |
| `TrafficRegion` | `int` | `not extracted` | Read-only traffic region state exposed by the component. |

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

### `MultiRegionFailoverLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Users` | `string` | `—` | Text data supplied by the consuming application. |
| `UsersDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `UsersHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Balancer` | `string` | `—` | Text data supplied by the consuming application. |
| `BalancerDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `BalancerHover` | `string` | `—` | Text data supplied by the consuming application. |
| `PrimaryHover` | `string` | `—` | Text data supplied by the consuming application. |
| `SecondaryHover` | `string` | `—` | Text data supplied by the consuming application. |
| `Healthy` | `string` | `—` | Text data supplied by the consuming application. |
| `NoErrors` | `string` | `—` | Text data supplied by the consuming application. |
| `OutOfRotation` | `string` | `—` | Text data supplied by the consuming application. |
| `Recovering` | `string` | `—` | Text data supplied by the consuming application. |
| `StepBalanced` | `string` | `—` | Text data supplied by the consuming application. |
| `StepDegrade` | `string` | `—` | Text data supplied by the consuming application. |
| `StepFailOver` | `string` | `—` | Text data supplied by the consuming application. |
| `StepOneRegion` | `string` | `—` | Text data supplied by the consuming application. |
| `StepRecover` | `string` | `—` | Text data supplied by the consuming application. |
| `StepRebalance` | `string` | `—` | Text data supplied by the consuming application. |
| `BalancedCaption` | `Func<string, string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DegradeCaption` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

## Related

- [Illustration](/arc/illustration): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Data flow](/arc/data-flow): Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source

- `src/AwA.Arc.Extras/Illustrations/MultiRegionFailover.cs`
- NuGet package: `AwAUI.Arc`
