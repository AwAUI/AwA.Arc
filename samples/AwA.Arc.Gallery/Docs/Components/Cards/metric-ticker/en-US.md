---
title: "Metric ticker"
summary: "Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation."
---

<Demo name="Interactive KPI telemetry strip" />

## When to use

`MetricTicker` — Horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.

- Use when you need horizontal KPI telemetry strip with colored delta pills and optional auto-rotation.
- **Structured content grouping**: frame settings sections, summaries, and entity previews with consistent padding and elevation.
- **KPI and telemetry rows**: surface headline metrics, trend deltas, and live strips at the top of dashboards.
- **Helpful zero-data states**: turn empty tables or search misses into clear next steps with a focused call to action.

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

## Examples

### Custom delta labels

Override ChangeText when showing absolute point or basis-point deltas.

<Demo name="Custom delta labels" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Horizontal KPI / telemetry ticker strip displaying live values and colored trend deltas, with optional UIClock-driven auto-rotation, smooth zero-rebuild FLIP transitions, and hover pause.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Horizontal KPI / telemetry ticker strip displaying live values and colored trend deltas, with optional UIClock-driven auto-rotation, smooth zero-rebuild FLIP transitions, and hover pause.

## API reference

Public properties and callbacks on `MetricTicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoRotate` | `bool` | `false` | Rotates the ticker automatically via UIClock when true. |
| `IntervalMs` | `int` | `3000` | Rotation interval in milliseconds when AutoRotate is enabled (default 3000). |
| `PauseOnHover` | `bool` | `true` | Pauses rotation when hovered. |
| `Items` | `IReadOnlyList<MetricTickerItem>` | `[]` | KPI cells with Label, Value, Change, and optional ChangeText. |
| `OnItemClick` | `Action<MetricTickerItem>?` | `null` | Invoked when a metric cell is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the ticker container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MetricTickerItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Change` | `double` | `—` | Numeric value supplied by the consuming application. |
| `ChangeText` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Card](/arc/card): Modular Arc surface container with Header, Title, Description, Content and Footer slots.
- [Metric card](/arc/metric-card): KPI showcase tile with display metric, trend delta pill and optional sparkline footer.
- [Empty state](/arc/empty-state): Centered zero-data placeholder with muted icon badge, guidance and primary CTA.

## Source

- `src/AwA.Arc.Primitives/Cards/MetricTicker.cs`
- NuGet package: `AwAUI.Arc`
