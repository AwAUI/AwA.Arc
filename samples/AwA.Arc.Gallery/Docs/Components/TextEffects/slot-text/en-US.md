---
title: "Slot text"
summary: "Odometer and slot-machine rolling glyph text readout with directional digit wheels and deterministic letter shuffles."
---

<Demo name="Mechanical slot-machine reel text" />

## When to use

`SlotText` turns value changes into a tactile mechanical beat. Every character becomes its own spinning reel: digits roll directionally through `0`–`9` based on whether a number increased or decreased, letters shuffle deterministically through their own case, and reels land left-to-right on a soft cubic-bezier curve that never overshoots the target.

- **Pricing and billing calculators**: Display a subscription total that rolls when the user switches billing cadence or adjusts seat counts, giving the updated price clear emphasis.
- **Hero KPI callouts**: Highlight infrequent headline metrics on an executive summary or release landing page without jittering adjacent text.
- **Launch statuses and release tags**: Animate short status words, version tags, or countdown milestones as a deployment goes live.
- **Tactile hover cards**: Enable `ReplayOnHover="true"` on compact metric badges so hovering replays the mechanical spin with zero DOM rebuilds.

## When not to use

- **High-frequency live tickers**: Use [Animated counter](/arc/animated-counter) for metrics that update every second, where rapid rolling settles faster without multi-turn slot spins.
- **In-place status labels**: Use [Text morph](/arc/text-morph) when changing words should glide shared characters or words horizontally instead of spinning vertically.
- **First-appearance headlines and reading copy**: Use [Text reveal](/arc/text-reveal) for multi-word headlines that should remain immediately readable as they enter.
- **Long sentences or paragraphs**: Every character is rendered as a reel, so keep `SlotText` values to short numbers, currencies, codes, or 1–3 word labels.

## Usage

Install `AwAUI.Arc` and ensure Arc theme tokens and controls are registered once at startup:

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
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Primary"
                OnClick="@(_ => _amount.Update(v => v + 345.25))">
            +$345.25
        </Button>
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _amount.Value = 999.00)">
            $999.00
        </Button>
        <Button Size="ControlSize.Small"
                Variant="ButtonVariant.Secondary"
                OnClick="@(_ => _amount.Value = 1000.00)">
            $1,000.00
        </Button>
    </div>
</div>

@code {
    readonly State<double> _amount = new(14_820.50);
}
```

### Programmatic C# usage

```csharp
using System;
using AwA.Arc;

var ticker = new SlotText
{
    Value = 14_820.50,
    Format = n => $"${n:#,##0.00}",
    Duration = TimeSpan.FromMilliseconds(900),
    Stagger = TimeSpan.FromMilliseconds(70),
    Spins = 1,
    Tabular = true,
    Announce = true,
};

// Update or replay imperatively with zero DOM rebuilds:
ticker.SetValue(15_165.75);
ticker.Replay();
```

### Anatomy

1. **Accessible value bridge** (`data-part="value"`): An `sr-only` text node paired with `aria-label` on the root `Div`, exposing the complete formatted string rather than individual reel glyphs.
2. **Retained reel surface** (`data-part="slot-reels"`): A `DrawingSurface` with `aria-hidden="true"` that caches single-glyph `TextLayout` instances and clips each reel inside an edge-faded window (`WindowInsetXEm`, `WindowInsetYEm`, `EdgeFadeEm`).
3. **Directional digit reels**: Numeric values use `Format` (defaulting to `en-US` `#,##0.###`), match reels from the end (`SlotTextAlign.End`), preserve leading currency or sign prefixes, and spin in the direction the number moved.
4. **Deterministic letter reels**: String values match from the start (`SlotTextAlign.Start`), shuffle letters through their own case via an LCG sequence, swap punctuation in one step, and spring-shrink departing reels.

### Alignment and length morphing

By default (`Align = null`), numbers align from `SlotTextAlign.End` so transitioning from `999` to `1,000` keeps the trailing digits anchored while a new reel springs open on the left. Text values align from `SlotTextAlign.Start`, anchoring the prefix while new reels expand on the right. Set `Align` explicitly to override either default.

### Timing, spins, and legacy compatibility

`Duration` (`0.9s` default) controls how long the first reel spins, `Stagger` (`0.07s` default) delays each subsequent reel left-to-right, and `Spins` (`1` default) adds extra full wheel revolutions before landing (`0` rolls straight to the target glyph). If `RollSteps` or `StepDurationMs` are customized without overriding `Duration`, `SlotText` automatically scales timing to match.

### Composition, shell properties, and design tokens

`SlotText` accepts `Class` (merged onto the root alongside `tabular-nums` when `Tabular` is `true`), `Rest` for unmatched attributes, and `ReplayKey` / `ReplayOnHover` for replay control.

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep `Tabular="true"` for numeric counters and prices so digits share uniform horizontal advance widths and neighboring labels never shift.
- Set `Announce="true"` on infrequent, high-value milestones (like a confirmed checkout total), and leave it `false` on rapidly changing numbers to avoid overwhelming screen readers.
- Leave slight vertical breathing room around large display `SlotText` instances since spinning glyphs extend slightly past the baseline (`WindowInsetYEm = 0.22`).

## Examples

### Alphabetic shuffle & length morphing

Text values match reels from the start, shuffle letters deterministically through their own case, and spring-shrink departing reels cleanly.

<Demo name="Alphabetic shuffle & length morphing" />

### Hover replay & tabular KPI strip

Enable `ReplayOnHover="true"` for tactile metric cards, and keep `Tabular="true"` so numeric readouts never jitter horizontally.

<Demo name="Hover replay & tabular KPI strip" />

## Motion

- Each reel follows a `(0.12, 0.8, 0.16, 1)` landing cubic-bezier over `Duration + index * Stagger` with speed-proportional vertical motion blur (`0.05px` per cell/s, capped at `2.4px`) and soft top/bottom window edge fades (`EdgeFadeEm = 0.24`).
- Slot widths interpolate smoothly using closed-form damped springs (`SpringSpec`, up to `0.6s` growth and `0.35s` exit shrink) so changing character counts never snap abruptly.
- The very first mount settles immediately without motion; subsequent `Value`, `Text`, `ReplayKey`, `SetValue()`, or `Replay()` triggers animate smoothly on `UIClock`.
- Honors `ArcThemeManager.MotionLevel`: under **Reduced** or **Off** motion, `SettleAll()` snaps all reels and widths immediately and stops `UIClock`.

## Accessibility and keyboard

- **ARIA attributes**: Exposes `aria-label` on the root `Div` and full formatted text inside an `sr-only` node, while hiding the `DrawingSurface` with `aria-hidden="true"` so screen readers never read intermediate spinning glyphs.
- **Polite announcements**: Set `Announce="true"` to attach `aria-live="polite"` for important value updates.
- **State attributes**: Sets `data-settled` (`"true"` / `"false"`) and `data-text` on the root element.
- **Keyboard interaction**: Readout-only component with no focus target or tab stop; `ReplayOnHover` is a supplementary pointer affordance and is not required to read the value.

## Responsive and performance notes

- **Single-line layout**: `SlotText` renders as an `inline-flex items-baseline` readout on one line (`LineHeightEm = 1.15`); keep values concise so they fit comfortably within narrow columns.
- **Zero-rebuild rendering**: Single-glyph `TextLayout` instances and glyph widths are cached inside `SlotTextRenderer`, performing zero DOM rebuilds across animation frames (`BuildCount` stays constant) and stopping `UIClock` immediately when settled or unmounted.

## API reference

Public properties, methods, and diagnostics on `SlotText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Align` | `SlotTextAlign?` | `null` | `End` matches reels from the last character (numbers); `Start` matches from the first (text). |
| `Announce` | `bool` | `false` | Sets `aria-live="polite"` to announce updated values to screen readers. |
| `CellPitchEm` | `double` | `1.6` | Vertical distance between two cells of a reel in `em` (`SlotTextToken.CellPitchEm`). |
| `Duration` | `TimeSpan` | `0.9s` | Spin duration for the first reel; later reels add `Stagger` each. |
| `EdgeFadeEm` | `double` | `0.24` | Height over which moving glyphs fade at the window's top and bottom edges in `em`. |
| `LineHeightEm` | `double` | `1.15` | Height of the text line in `em` (`SlotTextToken.LineHeightEm`). |
| `ReplayKey` | `int` | `0` | Incrementing or changing this key triggers a reel replay under `Full` motion. |
| `ReplayOnHover` | `bool` | `false` | Replays a slot spin across all reels on pointer enter with zero DOM rebuilds. |
| `RollSteps` | `int` | `6` | Legacy roll step count; when customized without changing `Duration`, derives spin duration as `RollSteps * StepDurationMs`. |
| `Spins` | `int` | `1` | Extra full turns a digit reel makes before landing (`0` rolls straight to target). |
| `Stagger` | `TimeSpan` | `0.07s` | Delay between reels stopping left-to-right. |
| `StepDurationMs` | `int` | `40` | Legacy milliseconds per roll tick; when customized without changing `Duration`, scales spin duration. |
| `Tabular` | `bool` | `true` | Enables tabular numeral font features (`tnum`) for zero horizontal jitter. |
| `Text` | `string` | `""` | Target string readout when `Value` is `null`. |
| `Value` | `object?` | `null` | Number or text to display; numbers pass through `Format` (`en-US` grouping by default) and take precedence over `Text`. |
| `WindowInsetXEm` | `double` | `0.08` | Horizontal extension of a reel's clip window past the slot in `em`. |
| `WindowInsetYEm` | `double` | `0.22` | Vertical extension of a reel's clip window past the line at top and bottom in `em`. |
| `Format` | `Func<double, string>?` | `null` | Custom formatter for numeric `Value` (`null` uses `en-US` `#,##0.###`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` (read-only) | Number of times `Build` executed (stays constant across all animation frames). |
| `DisplayText` | `string` | `""` (read-only) | Formatted text currently displayed. |
| `IsAnimating` | `bool` | `false` (read-only) | `true` while any reel is spinning or morphing width. |
| `IsSettled` | `bool` | `true` (read-only) | `true` when all reels have landed at rest. |
| `MeasureCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` measured its intrinsic size. |
| `PaintCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` painted. |

Programmatic methods: `SetValue(object? nextValue)` and `Replay()`.

## Supporting types

### `SlotTextAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Reels are matched from the first character; new ones grow on the right. |
| `End` | `1` | Reels are matched from the last character; new ones grow on the left, so `999` to `1,000` keeps the ones place anchored. |

## Related

- [Animated counter](/arc/animated-counter): Fast-settling rolling numbers tailored for live telemetry feeds.
- [Text morph](/arc/text-morph): Smoothly transitions shared characters or words across state changes.
- [Text reveal](/arc/text-reveal): Staggered word-by-word headline entrance timed by `UIClock`.
- [Text shimmer](/arc/text-shimmer): Angled light sweep indicating ongoing background work.
- [In-view title](/arc/in-view-title): Staggered kinetic display title reveal for scroll sections.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with physics variants.

## Source

- `src/AwA.Arc.Primitives/TextEffects/SlotText.cs`
- NuGet package: `AwAUI.Arc`
