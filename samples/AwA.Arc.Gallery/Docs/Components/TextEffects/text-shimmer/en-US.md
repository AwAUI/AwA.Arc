---
title: "Text shimmer"
summary: "Calm angled light band sweeping continuously across short live status lines without spinner clutter."
---

<Demo name="Interactive shimmer & agent status" />

## When to use

`TextShimmer` signals active, open-ended background work on a single status line without resorting to spinning loaders. A 7-stop bell-shaped linear-gradient highlight band (`BandSpreadEm = 2.2em`, `BandAngleDeg = 15°`) glides across an OKLab-mixed muted base (`BaseMix = 12%`), pauses briefly between passes, and smoothly glides off into solid foreground text when `IsActive` becomes `false`.

- **AI agent reasoning and generation**: Display `"Thinking..."`, `"Reading 14 files..."`, or `"Synthesizing summary..."` while streaming or synthesis is underway.
- **Background imports and sync jobs**: Show `"Importing 2,340 orders"` during an open-ended batch job, then switch `Text` to `"Import complete"` with `IsActive="false"` so the settled result stays calmly in place.
- **Multi-step pipelines without percentages**: Step cleanly through `"Reading files"`, `"Drafting a plan"`, and `"Writing summary"`, triggering a blur-rise label swap and `ArcSpring.Morph` width spring on each update.
- **Build and deployment headers**: Indicate `"Compiling 212 modules"` in a compact top bar without layout shifts when compilation finishes.

## When not to use

- **Content shape placeholders while data loads**: Use [Skeleton](/arc/skeleton) to reserve layout geometry for cards, tables, or avatars before content arrives.
- **Determinate progress with known percentage or step count**: Use [Progress](/arc/progress) or [Stepper](/arc/stepper) when completion ratio or step position is known.
- **Short labels that transition between discrete states without ongoing work**: Use [Text morph](/arc/text-morph) when text updates (`"Draft"` → `"Paid"`) represent resting states rather than active work.
- **Errors or failed jobs requiring user action**: Use [Alert](/arc/alert) and stop the shimmer (`IsActive="false"`); leaving a sweep running on a failed task misleads users into waiting.
- **Multi-line paragraphs or static headings**: `TextShimmer` renders a single line; use [Text reveal](/arc/text-reveal) or plain `Text` for multi-line copy.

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

<div class="inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface px-4 py-2">
    <TextShimmer Text="@_status.Value"
                 IsActive="@_isBusy.Value"
                 IsPaused="@_isPaused.Value"
                 SweepDurationMs="1800"
                 BandAngleDeg="15"
                 Class="text-base font-medium tracking-tight" />
</div>

@code {
    readonly State<string> _status = new("Reading 14 files...");
    readonly State<bool> _isBusy = new(true);
    readonly State<bool> _isPaused = new(false);
}
```

### Programmatic C# usage

```csharp
using System;
using AwA.Arc;

var agentStatus = new TextShimmer
{
    Text = "Drafting a plan...",
    IsActive = true,
    SweepDuration = TimeSpan.FromMilliseconds(1800),
    BandSpreadEm = 2.2,
    BandAngleDeg = 15.0,
    HighlightIntensity = 1.0,
};

// Imperative controls execute with zero DOM rebuilds:
agentStatus.SetText("Writing summary...");
agentStatus.Pause();
agentStatus.Play();
agentStatus.SetActive(false);
```

### Anatomy

1. **Accessible status bridge** (`data-part="text"`): A visually hidden `sr-only` span preserving DOM `TextContent` and sampling the leading shimmer color for visual parity checks.
2. **Retained shimmer surface** (`data-part="shimmer-surface"`): A `DrawingSurface` with `aria-hidden="true"` that caches `TextLayout` instances and renders the 7-stop linear-gradient band with zero per-frame DOM rebuilds.
3. **OKLab muted resting base** (`BaseColor`, `BaseMix`): When `BaseColor` is `null`, mixes `BaseMix` (`12%` default) of the highlight color into `TextMuted` in OKLab so the resting base keeps harmonious contrast in both Light and Dark themes.
4. **Angled bell highlight band** (`BandSpreadEm`, `BandAngleDeg`, `HighlightColor`, `HighlightIntensity`): A smooth bell falloff (`BellStrength`) sweeping at `15°` by default (`0°` for strictly vertical).

### Active, paused, and settled states

- **Active** (`IsActive="true"`, `IsPaused="false"`): The highlight band sweeps left-to-right over `SweepDurationMs` (`1800ms`), pauses for 32% of the sweep duration between passes, and sets `data-status="busy"`.
- **Paused** (`IsPaused="true"`, or `Pause()`): Freezes `Sweep` at its exact current phase and stops `UIClock` immediately; `Play()` resumes smoothly from the frozen position.
- **Settled** (`IsActive="false"`, or `SetActive(false)`): Any band in flight glides smoothly off the end of the line and `Settle` transitions to `1`, leaving crisp solid foreground text with the clock stopped.

### Text swaps and cadence

Changing `Text` (or calling `SetText(...)`) while mounted triggers a blur-rise swap for the incoming label paired with an `ArcSpring.Morph` container width spring so status transitions never snap abruptly. Adjust `SweepDuration` (`TimeSpan`) or `SweepDurationMs` (`1800` default) to match task pace—slower (`2600`–`3200ms`) for long-running background syncs, brisk (`1100`–`1800ms`) for interactive AI turns.

### Composition, shell properties, and design tokens

`TextShimmer` supports `Class` (merged onto the root `Span`) and `Rest` for unmatched attributes.

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Write concrete present-participle copy (`"Reading 14 files..."`, `"Compiling 212 modules"`) so the status remains meaningful under `Reduced` or `Off` motion.
- Keep shimmer lines concise (one line, ideally under ~40 characters) and limit each view to one or two active shimmer indicators at a time.
- Call `SetActive(false)` or set `IsActive="false"` immediately when work finishes or fails rather than unmounting abruptly, letting the highlight glide off naturally.

## Examples

### Band angle, spread & cadence

Compare vertical sweep (`0°`), refined angled sheen (`15°`), wide diffused highlight (`3.4em`), and brisk cadence (`1100ms`).

<Demo name="Band angle, spread & cadence" />

### Typography & contrast scale

OKLab `12%` foreground-to-muted base mixing maintains calm legibility and crisp highlight contrast across Light and Dark themes at every size.

<Demo name="Typography & contrast scale" />

## Motion

- Uses a 7-stop bell linear-gradient sweep (`BandSpreadEm = 2.2em`, `BandAngleDeg = 15°`) across `SweepDurationMs` (`1800ms`) plus a 32% rest pause between sweeps.
- Updating `Text` while mounted triggers a blur-rise swap with an `ArcSpring.Morph` container width spring; turning `IsActive` to `false` glides any in-flight highlight off cleanly before settling to solid text.
- Honors `ArcThemeManager.MotionLevel`: under **Full** motion the sweep and swaps animate on `UIClock`; under **Reduced** or **Off** motion the sweep stops, labels swap immediately or with a minimal settle, and `UIClock` is stopped.

## Accessibility and keyboard

- **ARIA attributes**: Sets `aria-label` to the current `Text` on the root `Span`, maintains an `sr-only` text element (`data-part="text"`), and hides the `DrawingSurface` with `aria-hidden="true"` so the decorative highlight band is never read character-by-character.
- **State attributes**: Exposes `data-active`, `data-paused`, and `data-status="busy"` (when `IsActive` is `true`, empty string when settled) on the root element. Wrap in an `aria-live="polite"` parent container when step changes or completion should be announced automatically.
- **Keyboard interaction**: Non-interactive status indicator with no focus target or tab stop.

## Responsive and performance notes

- **Single-line sizing**: Renders as an `inline-flex items-baseline` span that measures to its text width; keep status copy brief so narrow mobile headers or status bars never clip.
- **Zero-rebuild rendering**: `TextShimmerRenderer` caches `TextLayout` instances on `DrawingSurface`, keeping `BuildCount` strictly constant across frames and stopping `UIClock` immediately when paused, settled, under `Reduced`/`Off` motion, or unmounted.

## API reference

Public properties, methods, and diagnostics on `TextShimmer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BandAngleDeg` | `double` | `15` | Tilt angle of the linear-gradient light band in degrees (`0°` = strictly vertical). |
| `BandSpreadEm` | `double` | `2.2` | Half-width of the 7-stop bell highlight band in `em`. |
| `BaseColor` | `Color?` | `null` | Optional explicit resting base color overriding the OKLab `BaseMix` calculation. |
| `BaseMix` | `double` | `0.12` | OKLab mix ratio of highlight color into `TextMuted` for the resting base. |
| `HighlightColor` | `Color?` | `null` | Optional explicit peak highlight color overriding inherited foreground. |
| `HighlightIntensity` | `double` | `1.0` | Peak highlight intensity multiplier in `[0, 1]`. |
| `IsActive` | `bool` | `true` | Sweeps continuously while active; turning `false` glides any in-flight band off and settles to solid text. |
| `IsPaused` | `bool` | `false` | Pauses the sweep in place without resetting `Sweep` and stops `UIClock` immediately. |
| `SweepDuration` | `TimeSpan?` | `null` | Optional `TimeSpan` sweep duration overriding `SweepDurationMs`. |
| `SweepDurationMs` | `int` | `1800` | Duration of one left-to-right light pass in ms (followed by a 32% rest pause). |
| `Text` | `string` | `""` | Status text to display; changing while mounted plays a blur-rise swap with `Morph` width spring. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` (read-only) | Number of times `Build` executed (stays strictly constant across animation frames). |
| `EffectiveSweepDurationSeconds` | `double` | `1.8` (read-only) | Effective sweep duration in seconds. |
| `IsAnimating` | `bool` | `false` (read-only) | `true` while `UIClock` is scheduled for sweep, glide-off, settle, or swap motion. |
| `IsSweeping` | `bool` | `false` (read-only) | `true` when the continuous highlight sweep is actively running. |
| `MeasureCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` measured its intrinsic size. |
| `PaintCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` painted. |
| `Settle` | `double` | `0.0` (read-only) | Settle factor (`0` = shimmering base, `1` = solid foreground text). |
| `Sweep` | `double` | `0.0` (read-only) | Normalized sweep position (`0` left of text, `1` right of text). |

Programmatic methods: `Pause()`, `Play()`, `SetActive(bool active)`, `SetText(string text)`, plus static helpers `BandCenter(...)` and `BellStrength(double)`.

## Related

- [Skeleton](/arc/skeleton): Layout-matched placeholder geometry while content has not yet loaded.
- [Progress](/arc/progress): Determinate progress bar or indicator when completion ratio is known.
- [Stepper](/arc/stepper): Multi-step workflow indicator with named stages.
- [Text morph](/arc/text-morph): Smooth letter/word transitions for discrete status label updates.
- [Text reveal](/arc/text-reveal): One-shot feathered blur-rise entrance for hero headlines.
- [Alert](/arc/alert): Immediate error or action-required callout when work fails.

## Source

- `src/AwA.Arc.Primitives/TextEffects/TextShimmer.cs`
- NuGet package: `AwAUI.Arc`
