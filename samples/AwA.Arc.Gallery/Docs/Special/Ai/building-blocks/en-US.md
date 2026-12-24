---
title: "Building blocks"
summary: "Animated modular AI capability stack illustration."
---

<Demo name="Interactive build lifecycle & phase controls" />

## When to use

`BuildingBlocks` — Animated modular AI capability stack illustration.

- Use when you need animated modular AI capability stack illustration.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Preset sizes & proportional scaling

Small (280 px, narrow 12 px status label), Medium (400 px reference width), and Large (560 px). Frame radii, block radii, strokes, charts, and portraits all scale smoothly with width while never overflowing the container.

<Demo name="Preset sizes & proportional scaling" />

### Semantic tones & custom OKLCH brand Tint

Switch between Accent, Neutral (Monochrome), or any explicit Tint color. Button foreground ink automatically chooses white or black by WCAG contrast ratio against custom tints.

<Demo name="Semantic tones & custom OKLCH brand Tint" />

### Custom wording & Replay action

Supply a BuildingBlocksLabels instance to localize every phase or describe the artifact being generated, paired with AllowsReplay on Ready.

<Demo name="Custom wording & Replay action" />

### Motion levels (Full, Reduced, Off)

Full runs staggered bounce-free flights, chart draw-in, sliding toggle, and the 300 ms running mark light. Reduced plays once with calm 240 ms crossfades and no travel. Off settles immediately with zero active timers.

<Demo name="Motion levels (Full, Reduced, Off)" />

## Anatomy and states

Bind Status to your generation request (Idle before submit, Building while streaming, Done when the artifact is ready) so BuildingBlocks fast-forwards cleanly without jarring cuts. Leave Status null for documentation previews and landing-page illustrations.

`BuildingBlocks` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated modular AI capability stack illustration.
- An animated "AI is building your app" visual ported 1:1 from official `AwA.Arc.BuildingBlocks` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.
- Six rounded blocks (nav bar, hero card with generated gradient photo, sparkline chart, avatar row with generated portraits, settings row with sliding switch, and pill CTA button) fly in on a bounce-free critically damped spring (0.52 s, 40 ms stagger), land as tinted placeholders, crossfade into neutral content while bars and chart lines draw in, and pick up the semantic tint in a styling pass — while the status line steps through Laying out, Adding components, Styling, and Ready.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-description`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: An animated "AI is building your app" visual ported 1:1 from official `AwA.Arc.BuildingBlocks` onto retained DrawingSurfaces driven by a single UIClock loop with zero per-frame DOM rebuilds and zero per-frame heap allocations.

## API reference

Public properties and callbacks on `BuildingBlocks`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsReplay` | `bool` | `false` | Shows the Replay button on Ready for app-driven builds (non-looping simulated builds always show Replay on Ready). |
| `Duration` | `TimeSpan?` | `null` | Optional TimeSpan duration override (takes precedence over DurationSeconds when set). |
| `DurationSeconds` | `double` | `4.8` | One build duration in seconds (split evenly over the three phases; clamped to at least 2.4 s). |
| `IsLabelVisible` | `bool` | `true` | Shows the status line under the stage: status mark, crossfading phase label, and Replay button. |
| `IsLooping` | `bool` | `true` | Replays simulated builds after a 1.6 s Ready hold, or re-assembles Building runs while active (Reduced/Off always play once). |
| `IsPaused` | `bool` | `false` | Freezes the build clock and transitions cleanly with zero active timers. |
| `Labels` | `BuildingBlocksLabels` | `Default` | Custom wording for Idle, Layout, Components, Styling, Ready, Replay, and simulated accessible description. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to active MotionLevel). |
| `Size` | `BuildingBlocksSize` | `BuildingBlocksSize.Medium` | Preset width the frame grows to: Small 280 px, Medium 400 px, Large 560 px (never past the container). |
| `StageWidth` | `float?` | `null` | Explicit stage width in pixels overriding Size when finite and positive. |
| `Status` | `BuildingBlocksStatus?` | `null` | Idle (dashed slots), Building (phased build), Done (fast-forward to Ready), or null for the simulated loop. |
| `Tint` | `Color?` | `null` | Explicit brand/product tint color overriding Tone. |
| `Tone` | `BuildingBlocksTone` | `BuildingBlocksTone.Accent` | Tint source when Tint is unset: Accent or Neutral (Monochrome). |
| `OnPhaseChanged` | `Action<BuildingBlocksPhase>?` | `null` | Callback invoked whenever the visible Phase changes. |
| `OnReady` | `Action<BuildingBlocks>?` | `null` | Invoked on mount with this component instance. |
| `OnReplay` | `Action?` | `null` | Callback invoked when the user activates Replay. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `DisplayedLabel` | `string` | `not extracted` | Read-only displayed label state exposed by the component. |
| `EffectiveDurationSeconds` | `double` | `not extracted` | Read-only effective duration seconds state exposed by the component. |
| `EffectiveLabels` | `BuildingBlocksLabels` | `not extracted` | Read-only effective labels state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `Phase` | `BuildingBlocksPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `ShowsReplay` | `bool` | `not extracted` | Read-only shows replay state exposed by the component. |
| `TargetWidth` | `float` | `not extracted` | Target width the frame grows to before container clamping (Small 280, Medium 400, Large 560, or explicit StageWidth). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `BuildingBlocksLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | The label of an empty frame, before the first prompt. |
| `Layout` | `string` | `—` | The label while the blocks fly in. |
| `Components` | `string` | `—` | The label while the placeholders fill with content. |
| `Styling` | `string` | `—` | The label of the styling pass. |
| `Ready` | `string` | `—` | The label once the app is built. |
| `Replay` | `string` | `—` | The Replay button on Ready. |
| `Simulated` | `string` | `—` | What assistive technology hears about the built-in sample: nothing was really generated. |

### `BuildingBlocksPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing is being built yet: the frame shows its dashed slots and the idle label. |
| `Layout` | `1` | The blocks fly in and land as tinted placeholders ("Laying out"). |
| `Components` | `2` | The placeholders fill with neutral content ("Adding components"). |
| `Styling` | `3` | The tint, the photos and the switch arrive ("Styling"). |
| `Ready` | `4` | The app is built ("Ready"). |

### `BuildingBlocksSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | 280px. |
| `Medium` | `1` | 400px. |
| `Large` | `2` | 560px. |

### `BuildingBlocksStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing is being built yet: the frame shows its dashed slots and the idle label. |
| `Building` | `1` | The request runs: the phases play over the configured duration and re-assemble while looping. |
| `Done` | `2` | The result has arrived: the remaining phases fast forward and the stage settles on Ready. |

### `BuildingBlocksTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` | The theme's accent. |
| `Neutral` | `1` | The foreground color, for a monochrome build. |
| `Monochrome` | `1` | Backward-compatible alias for Neutral. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/BuildingBlocks.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
