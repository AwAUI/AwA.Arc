---
title: "Data flow"
summary: "Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations."
---

<Demo name="Sources → Transform core → Destinations" />

## When to use

`DataFlow` — Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.

- Use when you need sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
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

### Custom pipeline & reduced-motion poster

Configure domain Sources, Destinations (with per-destination Share thinning), and Core metadata. Reduced motion renders a still frame with raw dots on incoming paths and solid squares on outgoing paths.

<Demo name="Custom pipeline & reduced-motion poster" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Sources feed hollow dots into a Transform core where they morph into solid accent squares and fan out to destinations.
- Official Arc animated Data Flow illustration: sources (App, Database, Events) on the left, a central Transform processing core with a rotating dashed ring, ripple pulse, and live processed counter, and destinations (Warehouse, Dashboard, Alerts with `share: 0.34`) on the right.
- Raw records leave as hollow dots with curved trails, morph inside the core into solid accent squares, and fan out smoothly; hovering any node slows the flow on a spring, highlights its path, and displays its detail tag.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Raw records leave as hollow dots with curved trails, morph inside the core into solid accent squares, and fan out smoothly; hovering any node slows the flow on a spring, highlights its path, and displays its detail tag.

## API reference

Public properties and callbacks on `DataFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `Theme Accent` | Color of processed squares, outgoing trails, and active highlights. |
| `Badge` | `string?` | `null` | Short badge text rendered by the component. |
| `CanvasHeight` | `float` | `220` | Controls the canvas height setting. |
| `CanvasWidth` | `float` | `560` | Controls the canvas width setting. |
| `Caption` | `string?` | `null` | Caption text rendered with the component. |
| `Core` | `DataFlowCore` | `Transform / 12,480 processed` | Central processing core label, hover tag, count word, and starting count. |
| `DefaultPlaying` | `bool` | `true` | Controls the default playing behavior or state. |
| `EventsPerSecond` | `double` | `18` | Event rate multiplier hint (clamped to 1–60; default 18 matches 1× pace). |
| `FilterRatio` | `double` | `0.14` | Fraction of records thinned out on partial destinations when custom destinations are not supplied (0–0.5; default 0.14). |
| `IsCaptionVisible` | `bool` | `true` | Controls whether the component is in the caption visible state. |
| `IsPlaybackButtonVisible` | `bool` | `true` | Controls whether the component is in the playback button visible state. |
| `IsPlaying` | `bool?` | `null` | Controls the is playing setting. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Labels` | `DataFlowLabels` | `DataFlowLabels` | Label and localization strings consumed by the component. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-component override for Arc motion intensity. |
| `Paused` | `bool?` | `null` | Controls the paused setting. |
| `ShowControls` | `bool` | `true` | Controls whether the controls is visible. |
| `Speed` | `double` | `1` | Controls the speed setting. |
| `Title` | `string?` | `null` | Primary title displayed by the component. |
| `Destinations` | `IReadOnlyList<DataFlowDestination>?` | `Warehouse, Dashboard, Alerts` | Right-column consumers with Share (0–1) thinning (Alerts defaults to 0.34). |
| `Sources` | `IReadOnlyList<DataFlowSource>?` | `App, Database, Events` | Left-column producers with label, meta, hover detail, and brand mark. |
| `IsPlayingChanged` | `Action<bool>?` | `null` | Invoked after is playing changes; inspect the delegate signature for the updated value or event payload. |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | Invoked when the paint event occurs; inspect the delegate signature for its event payload. |
| `OnStepChanged` | `Action<int, string>?` | `null` | Invoked after step changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentCaption` | `string` | `not extracted` | Read-only current caption state exposed by the component. |
| `CurrentlyPlaying` | `bool` | `not extracted` | Read-only currently playing state exposed by the component. |
| `DashboardUpdates` | `long` | `not extracted` | Read-only dashboard updates state exposed by the component. |
| `EventsFiltered` | `long` | `not extracted` | Read-only events filtered state exposed by the component. |
| `HoveredNodeId` | `string?` | `not extracted` | Read-only hovered node id state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsPoster` | `bool` | `not extracted` | Read-only is poster state exposed by the component. |
| `PacketCount` | `int` | `not extracted` | Read-only packet count state exposed by the component. |
| `PaintCount` | `int` | `not extracted` | Read-only paint count state exposed by the component. |
| `ProcessedCount` | `long` | `not extracted` | Read-only processed count state exposed by the component. |
| `RowsStored` | `long` | `not extracted` | Read-only rows stored state exposed by the component. |
| `SceneNodeCount` | `int` | `not extracted` | Read-only scene node count state exposed by the component. |
| `StaticLayerRebuildCount` | `int` | `not extracted` | Read-only static layer rebuild count state exposed by the component. |
| `Step` | `int` | `not extracted` | Read-only step state exposed by the component. |
| `StepCount` | `int` | `not extracted` | Read-only step count state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `DataFlowCore` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `HoverDetail` | `string?` | `—` | Text data supplied by the consuming application. |
| `CountLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `CountStart` | `long` | `—` | Numeric value supplied by the consuming application. |

### `DataFlowDestination` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |
| `HoverDetail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Share` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Mark` | `IllustrationBrandMark` | `—` | Structured data supplied by the consuming application. |

### `DataFlowLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Stream` | `string` | `—` | Text data supplied by the consuming application. |
| `StreamDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `Transform` | `string` | `—` | Text data supplied by the consuming application. |
| `TransformDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `Warehouse` | `string` | `—` | Text data supplied by the consuming application. |
| `WarehouseDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `Realtime` | `string` | `—` | Text data supplied by the consuming application. |
| `RealtimeDetail` | `string` | `—` | Text data supplied by the consuming application. |
| `ProcessedWord` | `string` | `—` | Text data supplied by the consuming application. |
| `EventsPerSecond` | `Func<int, string>` | `—` | Event rate multiplier hint (clamped to 1–60; default 18 matches 1× pace). |
| `Rows` | `Func<long, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Updates` | `Func<long, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Ingest` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TransformStep` | `string` | `—` | Text data supplied by the consuming application. |
| `StoreStep` | `string` | `—` | Text data supplied by the consuming application. |
| `Summary` | `string` | `—` | Text data supplied by the consuming application. |

### `DataFlowSource` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `HoverDetail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Mark` | `IllustrationBrandMark` | `—` | Structured data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |

### `IllustrationBrandMark` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `AppWindow` | `1` |  |
| `Supabase` | `2` |  |
| `Stripe` | `3` |  |
| `Warehouse` | `4` |  |
| `Dashboard` | `5` |  |
| `Slack` | `6` |  |
| `Mastercard` | `7` |  |
| `Bank` | `8` |  |
| `Store` | `9` |  |
| `NfcTap` | `10` |  |
| `Cloudflare` | `11` |  |
| `GitHub` | `12` |  |
| `Notion` | `13` |  |
| `Linear` | `14` |  |
| `Database` | `15` |  |
| `Webhook` | `16` |  |
| `Server` | `17` |  |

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

- [Illustration](/arc/illustration): Reusable retained DrawingSurface host for animated Arc architectural illustrations.
- [Multi-region failover](/arc/multi-region-failover): 2.5D isometric global load balancer with 6-instance regions, parabolic request arcs, health checks, and 6-step scrubber.
- [Payment flow](/arc/payment-flow): Two-rail card authorization and next-business-day settlement with chips slipping under cards and live fee deduction.
- [Vector search](/arc/vector-search): Tilted 2.5D embedding plane where documents cluster by topic, link neighbors, hop graph paths, and rank Top-K matches.

## Source

- `src/AwA.Arc.Extras/Illustrations/DataFlow.cs`
- NuGet package: `AwAUI.Arc`
