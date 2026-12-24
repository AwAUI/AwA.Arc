---
title: "Slot text"
summary: "Odometer / slot-machine rolling glyph text readout."
---

<Demo name="Mechanical slot-machine reel text" />

## When to use

`SlotText` — Odometer / slot-machine rolling glyph text readout.

- Use when you need odometer / slot-machine rolling glyph text readout.
- **AI generation and loading status**: signal active synthesis or streaming progress subtly without jarring spinners.
- **Editorial and hero moments**: add crisp typographic reveals or rolling odometer numbers to key announcements and metrics.
- **Live diff communication**: morph changed words cleanly when status summaries or live values update.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-col items-center gap-4">
    <SlotText Value="@_amount.Value"
              Format="@(n => $"${n:#,##0.00}")"
              Class="text-4xl font-bold tracking-tight text-foreground" />
    <div class="flex flex-wrap items-center justify-center gap-2">
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Primary" OnClick="@(_ => _amount.Update(v => v + 345.25))">+$345.25</Button>
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 999.00)">$999.00</Button>
        <Button Size="ControlSize.Small" Variant="ButtonVariant.Secondary" OnClick="@(_ => _amount.Value = 1000.00)">$1,000.00</Button>
    </div>
</div>

@code {
    readonly State<double> _amount = new(14_820.50);
}
```

## Examples

### Alphabetic shuffle & length morphing

Text values match reels from the start, shuffle letters deterministically through their own case, and spring-shrink departing reels cleanly.

<Demo name="Alphabetic shuffle & length morphing" />

### Hover replay & tabular KPI strip

Enable ReplayOnHover for tactile metric cards, and keep Tabular = true so numeric readouts never jitter horizontally.

<Demo name="Hover replay & tabular KPI strip" />

## Anatomy and states

Use SlotText for high-impact metric reveals, prices, release tags, and status transitions. Digits turn directionally through the wheel while letters shuffle deterministically — all painted directly on DrawingSurface with zero per-frame DOM rebuilds.

`SlotText` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.
- Use SlotText for high-impact metric reveals, prices, release tags, and status transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.
- **Performance**: Rendered on a retained DrawingSurface with cached single-glyph TextLayout instances, edge-fade clipping, and speed-proportional motion blur — achieving zero per-frame DOM rebuilds and stopping UIClock immediately on settle or unmount.

## API reference

Public properties and callbacks on `SlotText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Align` | `SlotTextAlign?` | `null` | End matches reels from the last char (numbers); Start matches from the first (text). |
| `Announce` | `bool` | `false` | Sets aria-live="polite" to announce updated values to screen readers. |
| `CellPitchEm` | `double` | `1.6` | Distance between two cells of a reel in `em` (AwA.Arc `SlotTextToken.CellPitchEm = 1.6`). |
| `Duration` | `TimeSpan` | `0.9s` | Spin duration for the first reel; later reels add Stagger each. |
| `EdgeFadeEm` | `double` | `0.24` | Height over which moving glyphs fade at the window's top and bottom edges in `em` (AwA.Arc `0.24`). |
| `LineHeightEm` | `double` | `1.15` | Height of the text line in `em` (AwA.Arc `SlotTextToken.LineHeightEm = 1.15`). |
| `ReplayKey` | `int` | `0` | Incrementing or changing this key triggers a reel replay under Full motion. |
| `ReplayOnHover` | `bool` | `false` | Replays a slot spin across all reels on pointer enter with zero DOM rebuilds. |
| `RollSteps` | `int` | `6` | Legacy roll step count (default `6`). When customized without changing Duration, derives spin duration as `RollSteps * StepDurationMs`. |
| `Spins` | `int` | `1` | Extra full turns a digit reel makes before landing (0 rolls straight to target). |
| `Stagger` | `TimeSpan` | `0.07s` | Delay between reels stopping left-to-right. |
| `StepDurationMs` | `int` | `40` | Legacy milliseconds per roll tick (default `40`). When customized without changing Duration, scales spin duration. |
| `Tabular` | `bool` | `true` | Enables tabular numeral font features (tnum) for zero horizontal jitter. |
| `Text` | `string` | `""` | Target string readout when Value is null. |
| `Value` | `object?` | `null` | Number or text to display. Numbers go through Format (default en-US grouping); takes precedence over Text when non-null. |
| `WindowInsetXEm` | `double` | `0.08` | How far a reel's clip window reaches past the slot horizontally in `em` (AwA.Arc `0.08`). |
| `WindowInsetYEm` | `double` | `0.22` | How far a reel's clip window reaches past the line at the top and bottom in `em` (AwA.Arc `0.22`). |
| `Format` | `Func<double, string>?` | `null` | Custom formatter for numeric Value (null uses en-US #,##0.###). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays constant across all animation frames). |
| `DisplayText` | `string` | `not extracted` | Read-only display text state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsSettled` | `bool` | `not extracted` | Read-only is settled state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |

## Supporting types

### `SlotTextAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Reels are matched from the first character; new ones grow on the right. |
| `End` | `1` | Reels are matched from the last character; new ones grow on the left, so 999 to 1,000 keeps the ones. |

## Related

- [Text shimmer](/arc/text-shimmer): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](/arc/text-reveal): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [Text morph](/arc/text-morph): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](/arc/in-view-title): Staggered word-by-word kinetic display title reveal.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover boost.

## Source

- `src/AwA.Arc.Primitives/TextEffects/SlotText.cs`
- NuGet package: `AwAUI.Arc`
