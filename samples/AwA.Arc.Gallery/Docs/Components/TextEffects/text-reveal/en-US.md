---
title: "Text reveal"
summary: "Staggered word-by-word or character-by-character headline reveal timed by UIClock with feathered blur-rise motion."
---

<Demo name="Feathered blur-rise headline reveal" />

## When to use

`TextReveal` gives top-of-screen headlines and short onboarding paragraphs a deliberate, legible entrance. Each word (or character when `RevealBy="TextRevealUnit.Character"`) rises `0.62em` out of a feathered bottom clip mask over `760ms` while fading in over `440ms` and sharpening from Gaussian blur over `580ms`. Lines balance evenly within `MaxWidthInChars` (`24ch` default) using CJK punctuation-aware wrapping, and total stagger stays capped under `480ms` so longer headlines finish promptly.

- **Onboarding welcome headlines**: Open a setup screen with `"Set up billing in 3 steps."` so the title establishes hierarchy immediately while the form below stays interactive from frame zero.
- **Product and pricing hero banners**: Pair an `H1` or `H2` display headline with a `TextLevel.Paragraph` lead-in using softer `4px` blur and `1.4` leading.
- **Changelog and release announcements**: Use explicit `\n` line breaks to preserve intentional phrasing across desktop and mobile widths.
- **Workspace home greetings**: Reveal a concise greeting once on initial screen load (`"Good morning, Priya"`) and keep it calm while the user works below.

## When not to use

- **Section headings scrolled into view down a long page**: Use [In-view title](/arc/in-view-title), which is built for scroll-triggered section entrances with `InView` arming and optional `IsReplayEnabled`.
- **Ongoing background status indicators**: Use [Text shimmer](/arc/text-shimmer) when the copy represents active work (`"Reading 14 files..."`) rather than a one-time entrance.
- **In-place changing status labels**: Use [Text morph](/arc/text-morph) when words transition between states such as `"Draft"` and `"Sent"`.
- **Long body paragraphs or dense articles**: Use plain `Text` (`AwAUI.UI.Text`), because waiting for per-word reveals across long prose slows down scanning.
- **Urgent alerts and form validation errors**: Use [Alert](/arc/alert) so critical notices appear immediately without reveal delay.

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

<div class="flex flex-col items-start gap-4">
    <TextReveal Text="Interfaces that feel considered from the first frame"
                Level="TextLevel.H2"
                MaxWidthInChars="24"
                BalanceLines="true"
                ReplayKey="@_replay.Value" />
    <TextReveal Text="Connect your account, confirm tax settings, and issue your first invoice in minutes."
                Level="TextLevel.Paragraph"
                MaxWidthInChars="44"
                DelayMs="120" />
    <Button Variant="ButtonVariant.Secondary"
            Size="ControlSize.Small"
            OnClick="@(_ => _replay.Update(v => v + 1))">
        Replay
    </Button>
</div>

@code {
    readonly State<int> _replay = new(0);
}
```

### Programmatic C# usage

```csharp
using System;
using AwA.Arc;

var hero = new TextReveal
{
    Text = "Set up billing in 3 steps.\nThen send your first invoice.",
    Level = TextLevel.H1,
    RevealBy = TextRevealUnit.Word,
    MaxWidthInChars = 28,
    IsTriggered = false,
};

// Trigger or replay imperatively with zero DOM rebuilds:
hero.Trigger();
hero.Replay();
```

### Anatomy

1. **Accessible text bridge** (`data-part="text"`): An isolated `sr-only` span keeping full `Text` synchronized without rebuilding the parent `TextReveal`.
2. **Retained reveal surface** (`data-part="reveal-surface"`): A `DrawingSurface` with `aria-hidden="true"` that caches per-word or per-character `TextLayout` instances and quantized Gaussian blur filters.
3. **Typography level** (`Level`): `H1` (`text-4xl`), `H2` (`text-3xl`, default), and `H3` (`text-2xl`) set `role="heading"` and `aria-level`, defaulting to `-0.03em` tracking, `1.1` leading, and `8px` starting blur; `Paragraph` (`text-lg`) omits heading semantics and uses `-0.01em` tracking, `1.4` leading, and `4px` blur.
4. **Balanced measure** (`MaxWidthInChars`, `BalanceLines`): Wraps within `24` `"0"` glyph widths by default and equalizes line lengths while preserving explicit `\n` breaks and CJK punctuation attachment.

### Reveal granularity, delay, and stagger

By default `RevealBy="TextRevealUnit.Word"` steps `40ms` per word (`StaggerMs`), shortened automatically when `CapTotalStagger="true"` so total stagger never exceeds `480ms`. Switch to `RevealBy="TextRevealUnit.Character"` for `16ms` kerning-accurate character stagger (`CharStaggerMs`). Set `Delay` or `DelayMs` under `500ms` when waiting for an element above the headline to settle first.

### Triggering and replay

Keep `IsTriggered="true"` for immediate mount entrances, or set `IsTriggered="false"` to hold the headline hidden with `UIClock` stopped until `IsTriggered` becomes `true` or `Trigger()` is called. Increment `ReplayKey` or call `Replay()` to restart from frame 0 with zero DOM rebuilds.

### Composition, shell properties, and design tokens

`TextReveal` supports `Class` (merged onto the root `Div`) and `Rest` for unmatched attributes.

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Limit each screen to one primary `TextReveal` headline (and optionally one `Paragraph` lead-in) so entrances establish hierarchy rather than competing.
- Keep `CapTotalStagger="true"` on longer headlines so the entire reveal completes promptly within ~1.2 seconds.
- Test explicit `\n` breaks on narrow widths (~360px) and set `MaxWidthInChars="0"` only when full container-width wrapping is desired for headings.

## Examples

### Word-by-word vs. character-by-character

Switch between AwA.Arc's default word stagger (`40ms` capped under `480ms`) and kerning-accurate character stagger (`16ms`).

<Demo name="Word-by-word vs. character-by-character" />

### Typography levels & CJK balanced wrapping

Headings (`H1`–`H3`) use tight display tracking, `1.1` leading, and `8px` blur; `Paragraph` switches to body type, `1.4` leading, and a softer `4px` blur. CJK runs break per character while keeping opening and closing punctuation glued cleanly.

<Demo name="Typography levels & CJK balanced wrapping" />

## Motion

- Each unit runs three staggered tracks on `UIClock`: `0.62em` vertical rise out of a feathered clip mask over `RiseDurationMs` (`760ms`, `Enter` cubic-bezier `(0.16, 1, 0.3, 1)`), opacity fade over `FadeDurationMs` (`440ms`, `Standard` cubic-bezier `(0.22, 1, 0.36, 1)`), and Gaussian blur sharpen over `FocusDurationMs` (`580ms`, `Enter`).
- Forced `\n` line breaks add one stagger step before the next line begins.
- Honors `ArcThemeManager.MotionLevel`: under **Full** motion all three tracks run; under **Reduced** motion units stagger-fade cleanly without vertical rise, clip masks, or blur; under **Off** motion text renders immediately at rest (`SettleImmediately()`), stopping `UIClock`.

## Accessibility and keyboard

- **ARIA attributes**: Sets `aria-label` (`AccessibleName`, with line breaks collapsed to spaces) on the root `Div`, sets `role="heading"` and `aria-level` (`1`–`3`) when `Level` is `H1`–`H3`, and hides the `DrawingSurface` with `aria-hidden="true"`.
- **State attributes**: Exposes `data-level`, `data-reveal-by`, `data-revealing`, and `data-waiting` on the root element.
- **Keyboard interaction**: Non-interactive display component with no focus target or tab stop.

## Responsive and performance notes

- **Balanced wrapping**: Measures line width against `Math.Min(AvailableWidth, MaxWidthInChars * zeroWidth)` and balances lines evenly unless `MaxWidthInChars` is `0` or `BalanceLines` is `false`.
- **Zero-rebuild rendering**: `TextRevealRenderer` caches per-word and per-letter `TextLayout` instances and quantized blur filters on `DrawingSurface`, keeping `BuildCount` constant across animation frames and `Replay()` calls while stopping `UIClock` immediately when settled, untriggered, under `Off` motion, or unmounted.

## API reference

Public properties, methods, and diagnostics on `TextReveal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BalanceLines` | `bool` | `true` | Balances wrapped line widths evenly with CJK punctuation rules. |
| `BlurRadius` | `double?` | `null` | Starting Gaussian blur radius in px (`8px` for headings, `4px` for `Paragraph` when `null`). |
| `CapTotalStagger` | `bool` | `true` | Shortens per-unit stagger so total stagger stays under `480ms`. |
| `CharStaggerMs` | `int?` | `null` | Optional explicit per-character stagger in ms when `RevealBy` is `Character` (defaults to `16ms`). |
| `Delay` | `TimeSpan?` | `null` | Optional `TimeSpan` initial delay overriding `DelayMs`. |
| `DelayMs` | `int` | `0` | Initial wait in milliseconds before the first unit rises. |
| `FadeDurationMs` | `int` | `440` | Opacity fade-in duration in ms (`Standard` cubic-bezier). |
| `FocusDurationMs` | `int` | `580` | Blur-to-crisp sharpen duration in ms (`Enter` cubic-bezier). |
| `IsTriggered` | `bool` | `true` | When `false`, waits hidden with `UIClock` stopped until set `true` or `Trigger()` is called. |
| `Level` | `TextLevel` | `H2` | Typography and heading level (`H1`–`H3` set `role="heading"` and `aria-level`, `Paragraph` uses body style). |
| `MaxWidthInChars` | `double` | `24` | Line length limit in `"0"` glyph widths (`0` disables the limit). |
| `ReplayKey` | `int` | `0` | Changing this key restarts the staggered entrance from frame 0. |
| `RevealBy` | `TextRevealUnit` | `Word` | Stagger granularity: `Word` (`40ms`) or `Character` (`16ms`, kerning-preserved). |
| `RiseDurationMs` | `int` | `760` | Vertical `0.62em` rise duration in ms (`Enter` cubic-bezier). |
| `StaggerMs` | `int` | `40` | Per-word stagger in ms (capped under `480ms` when `CapTotalStagger` is `true`). |
| `Text` | `string` | `""` | Headline or paragraph text; use `\n` for deliberate line breaks. |
| `Tracking` | `double?` | `null` | Optional letter spacing in `em` (`-0.03` for headings, `-0.01` for `Paragraph` when `null`). |
| `Leading` | `double?` | `null` | Optional line height multiplier (`1.1` for headings, `1.4` for `Paragraph` when `null`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `""` (read-only) | Accessible name with line breaks normalized to spaces. |
| `BuildCount` | `int` | `0` (read-only) | Number of times `Build` executed (stays strictly constant across animation frames). |
| `ElapsedSeconds` | `double` | `0.0` (read-only) | Current animation elapsed time in seconds. |
| `HeadingLevel` | `int` | `2` (read-only) | Resolved heading level (`1`–`3` for `H1`–`H3`, `0` for `Paragraph`). |
| `IsAnimating` | `bool` | `false` (read-only) | `true` while the `UIClock` animation loop is scheduled. |
| `IsRevealing` | `bool` | `false` (read-only) | `true` while the staggered reveal timeline is active. |
| `IsWaiting` | `bool` | `false` (read-only) | `true` while waiting hidden for `IsTriggered` or `Trigger()`. |
| `LineCount` | `int` | `0` (read-only) | Number of laid-out visual lines after balanced wrapping. |
| `MeasureCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` measured its intrinsic size. |
| `PaintCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` painted. |
| `TotalDurationSeconds` | `double` | `0.0` (read-only) | Total duration of the active reveal timeline in seconds. |
| `TotalUnits` | `int` | `0` (read-only) | Total number of staggered units (`Word` or `Character`) in the text. |
| `VisibleUnitCount` | `int` | `0` (read-only) | Number of units that have begun appearing. |

Programmatic methods: `Trigger()`, `Replay()`, `InspectUnit(int unitIndex)`, plus static helpers `StepFor(...)`, `ComputeDelays(...)`, and `SplitWords(string)`.

## Supporting types

### `TextLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `H1` | `0` | Display H1 heading (`role="heading"`, `aria-level="1"`, `8px` blur, `1.1` leading). |
| `H2` | `1` | Display H2 heading (`role="heading"`, `aria-level="2"`, `8px` blur, `1.1` leading, default). |
| `H3` | `2` | Display H3 heading (`role="heading"`, `aria-level="3"`, `8px` blur, `1.1` leading). |
| `Paragraph` | `3` | Body paragraph scale (`1.4` leading, `-0.01em` tracking, softer `4px` blur, no heading role). |

### `TextRevealUnit` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Word` | `0` | Staggered word-by-word reveal (default). |
| `Character` | `1` | Staggered character-by-character reveal with exact kerning offsets. |

## Related

- [In-view title](/arc/in-view-title): Five-variant reveal choreography for scroll-triggered section headings.
- [Text shimmer](/arc/text-shimmer): Angled light sweep indicating ongoing background work.
- [Text morph](/arc/text-morph): Smoothly transitions changed letters or words across status updates.
- [Slot text](/arc/slot-text): Mechanical odometer / slot-machine rolling glyph readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover and physics variants.
- [Alert](/arc/alert): Immediate status callout when urgent feedback cannot wait for an entrance reveal.

## Source

- `src/AwA.Arc.Primitives/TextEffects/TextReveal.cs`
- NuGet package: `AwAUI.Arc`
