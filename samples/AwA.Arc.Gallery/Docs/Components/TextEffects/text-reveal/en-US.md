---
title: "Text reveal"
summary: "Staggered word-by-word reveal timed by UIClock and honoring MotionLevel."
---

<Demo name="Feathered blur-rise headline reveal" />

## When to use

`TextReveal` — Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.

- Use when you need staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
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

<TextReveal Text="Interfaces that feel considered from the first frame"
            Level="TextLevel.H2"
            MaxWidthInChars="24"
            ReplayKey="@_replay.Value" />
```

## Examples

### Word-by-word vs. character-by-character

Switch between AwA.Arc's default word stagger (40ms capped under 480ms) and kerning-accurate character stagger (16ms).

<Demo name="Word-by-word vs. character-by-character" />

### Typography levels & CJK balanced wrapping

Headings (H1–H3) use tight display tracking, 1.1 leading, and 8px blur; Paragraph switches to body type, 1.4 leading, and a softer 4px blur. CJK runs break per character while keeping punctuation glued cleanly.

<Demo name="Typography levels & CJK balanced wrapping" />

## Anatomy and states

Reserve TextReveal for hero headlines and onboarding leads that enter once. Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.

`TextReveal` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- Each word (or character when RevealBy is Character) rises `0.62em` out of a feathered bottom clip mask over `760ms` (`Enter` cubic-bezier) while fading in over `440ms` (`Standard`) and sharpening from Gaussian blur (`8px` headings, `4px` paragraphs) over `580ms` (`Enter`).
- Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.
- Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-level`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.
- **Performance**: Rendered on a retained DrawingSurface with cached TextLayouts so animation frames perform zero DOM rebuilds on TextReveal (BuildCount strictly constant across 60+ frames and across Replay) and stop the UIClock immediately upon settle, under Off, when untriggered, or on unmount.
- **Performance**: Under Reduced motion, words stagger-fade cleanly without lift or blur; under Off motion, text renders immediately at rest.

## API reference

Public properties and callbacks on `TextReveal`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BalanceLines` | `bool` | `true` | Balances wrapped line widths evenly (CSS text-wrap: balance) with CJK punctuation rules. |
| `BlurRadius` | `double?` | `null` | Starting Gaussian blur radius in px (defaults to 8px for headings, 4px for Paragraph). |
| `CapTotalStagger` | `bool` | `true` | When true (default, 1:1 AwA.Arc), shortens per-unit stagger so total stagger stays under 480ms. |
| `CharStaggerMs` | `int?` | `null` | Optional explicit per-character stagger in milliseconds when RevealBy is Character. |
| `Delay` | `TimeSpan?` | `null` | Optional TimeSpan initial delay overriding DelayMs (1:1 AwA.Arc). |
| `DelayMs` | `int` | `0` | Initial wait in milliseconds before the first unit rises. |
| `FadeDurationMs` | `int` | `440` | Opacity fade-in duration in milliseconds on Standard cubic-bezier. |
| `FocusDurationMs` | `int` | `580` | Blur-to-crisp sharpen duration in milliseconds on Enter cubic-bezier. |
| `IsTriggered` | `bool` | `true` | When false, waits hidden with clock stopped until set true or Trigger() is called. |
| `Level` | `TextLevel` | `H2` | Heading level (H1–H3 set role='heading' & aria-level 1–3, 8px blur, 1.1 leading; Paragraph uses 4px blur, 1.4 leading). |
| `MaxWidthInChars` | `double` | `24` | Line length limit in '0' glyph widths (0 disables the limit). |
| `ReplayKey` | `int` | `0` | Changing this key restarts the staggered entrance from frame 0. |
| `RevealBy` | `TextRevealUnit` | `Word` | Stagger granularity: Word (default, 40ms) or Character (16ms, kerning-preserved). |
| `RiseDurationMs` | `int` | `760` | Vertical 0.62em rise duration in milliseconds on Enter cubic-bezier. |
| `StaggerMs` | `int` | `40` | Per-word stagger in milliseconds (automatically capped under 480ms when CapTotalStagger is true). |
| `Text` | `string` | `""` | Headline or paragraph text; use \n for deliberate line breaks. |
| `Tracking` | `double?` | `null` | Optional letter spacing in `em` (defaults to `-0.03` for headings, `-0.01` for paragraphs). |
| `Leading` | `double?` | `null` | Optional line height multiplier (defaults to `1.1` for headings, `1.4` for paragraphs). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AccessibleName` | `string` | `not extracted` | Read-only accessible name state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays strictly constant across animation frames). |
| `ElapsedSeconds` | `double` | `not extracted` | Read-only elapsed seconds state exposed by the component. |
| `HeadingLevel` | `int` | `not extracted` | Read-only heading level state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsRevealing` | `bool` | `not extracted` | Read-only is revealing state exposed by the component. |
| `IsWaiting` | `bool` | `not extracted` | Read-only is waiting state exposed by the component. |
| `LineCount` | `int` | `not extracted` | Read-only line count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |
| `TotalDurationSeconds` | `double` | `not extracted` | Read-only total duration seconds state exposed by the component. |
| `TotalUnits` | `int` | `not extracted` | Read-only total units state exposed by the component. |
| `VisibleUnitCount` | `int` | `not extracted` | Read-only visible unit count state exposed by the component. |

## Supporting types

### `TextLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `H1` | `0` |  |
| `H2` | `1` |  |
| `H3` | `2` |  |
| `Paragraph` | `3` | A paragraph: body type, 1.4 leading, and softer 4px blur. |

### `TextRevealUnit` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Word` | `0` | Staggered word-by-word reveal (official AwA.Arc default). |
| `Character` | `1` | Staggered character-by-character reveal with exact kerning offsets. |

## Related

- [Text shimmer](/arc/text-shimmer): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text morph](/arc/text-morph): Highlights and smoothly transitions changed words using WordDiff.
- [In-view title](/arc/in-view-title): Staggered word-by-word kinetic display title reveal.
- [Slot text](/arc/slot-text): Odometer / slot-machine rolling glyph text readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover boost.

## Source

- `src/AwA.Arc.Primitives/TextEffects/TextReveal.cs`
- NuGet package: `AwAUI.Arc`
