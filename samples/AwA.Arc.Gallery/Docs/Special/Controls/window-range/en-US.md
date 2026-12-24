---
title: "Window range"
summary: "Sliding time-window range selector with live area chart."
---

<Demo name="WindowRange" />

## When to use

`WindowRange` — Sliding time-window range selector with live area chart.

- Use when you need sliding time-window range selector with live area chart.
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

## Anatomy and states

`WindowRange` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).
- **Semantic roles**: `group`, `slider`.
- **ARIA attributes**: `aria-disabled`, `aria-label`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Drag either edge handle to resize, drag inside the frame to pan and flick to coast with momentum, click outside to glide the window there, scroll the wheel to zoom/pan, or use the three keyboard-accessible slider handles (start, window, end).

## API reference

Public properties and callbacks on `WindowRange`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Optional single override color for both frame and chart line. |
| `ChartHeight` | `float` | `112` | Height of the chart plot in pixels, clamped to [64, 240] (default 112). |
| `Disabled` | `bool` | `false` | Disables pointer and keyboard interaction and dims the control. |
| `End` | `double?` | `null` | End of the window in domain units; null defaults to the end of the domain. |
| `IsLive` | `bool` | `false` | Pulses a dot on the latest data point to indicate live updates. |
| `Label` | `string` | `"Date range"` | Names the group and prefixes the names of the start, window, and end sliders. |
| `LargeStep` | `double?` | `null` | Distance moved by PageUp/PageDown and Shift+Arrow; null defaults to a tenth of the domain. |
| `MaxSpan` | `double?` | `null` | Widest allowed window (`end - start`); null defaults to the whole domain. |
| `Maximum` | `double?` | `null` | End of the domain; null defaults to `Minimum + Math.Max(count - 1, 0)`. |
| `MinSpan` | `double?` | `null` | Narrowest allowed window (`end - start`); null defaults to one Step. |
| `Minimum` | `double` | `0` | Start of the domain (default 0). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to active ArcThemeManager setting). |
| `ShowSpan` | `bool` | `true` | Shows the middle length readout between start and end. |
| `Start` | `double?` | `null` | Start of the window in domain units; null defaults to the start of the last quarter. |
| `Step` | `double` | `1` | Both ends snap to multiples of this counted from Minimum. |
| `Data` | `IReadOnlyList<double>?` | `null` | Series values spread evenly from Minimum to Maximum. |
| `Ticks` | `IEnumerable<WindowRangeTick>?` | `null` | Axis tick labels under the chart. |
| `OnReady` | `Action<WindowRange>?` | `null` | Called on mount with this component instance so hosts can invoke SetRange or SetData. |
| `OnValueChanged` | `Action<double, double>?` | `null` | Raised on every change of the window (during drag, coast, keys, wheel, or code). |
| `OnValueCommitted` | `Action<double, double>?` | `null` | Raised once the window settles after a drag, flick coast, wheel zoom, or key press. |
| `SpanFormatter` | `Func<double, string>?` | `null` | Formats the middle span readout from `end - start`. |
| `ValueFormatter` | `Func<double, string>?` | `null` | Formats the start and end readouts and assistive descriptions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `WindowEnd` | `double` | `not extracted` | Read-only window end state exposed by the component. |
| `WindowStart` | `double` | `not extracted` | Read-only window start state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `WindowRangeTick` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Names the group and prefixes the names of the start, window, and end sliders. |

## Related

- [Undo toast](/arc/undo-toast): Actionable countdown undo toast bar with vector ring sweep.
- [ToC progress](/arc/toc-progress): Scroll-linked reading progress table-of-contents rail.
- [Confirm popover](/arc/confirm-popover): Compact anchored destructive confirmation popover.

## Source

- `src/AwA.Arc.Special.Visuals/Sliders/WindowRange.cs`
- NuGet package: `AwAUI.Arc.Special`
