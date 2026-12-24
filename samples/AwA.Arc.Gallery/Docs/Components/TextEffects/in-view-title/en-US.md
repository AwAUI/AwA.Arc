---
title: "In-view title"
summary: "Staggered word-by-word kinetic display title reveal that sharpens and settles as sections enter view."
---

<Demo name="Kinetic display title reveal" />

## When to use

`InViewTitle` is a display heading built for long-form pages, product tours, and structured overviews. It remains armed and hidden when `InView` is `false` and reveals through one of five choreographed styles when `InView` becomes `true` (corresponding to the `Threshold = 0.45` visibility rule). Opacity leads, blur clears next, and spatial displacement settles last so the headline is readable before it finishes arriving.

- **Long-form billing or product overviews**: Introduce sections such as "Invoices and payment terms", "Tax and VAT", and "Failed payments" down a feature page so each chapter paces itself naturally without custom per-section timelines.
- **Quarterly reviews and editorial reports**: Open major chapters with the default `Blur` variant (8px Gaussian focus pull and 0.2em lift) for a calm, considered entrance.
- **Multi-step onboarding or help guides**: Enable `IsReplayEnabled` on key anchor headings so a reader scrolling back to an earlier step sees the heading conceal in 180ms and replay cleanly on re-entry.
- **Fixed-break comparison headlines**: Pair the `Line` variant with explicit `Lines` (for example `"Pay for the seats you use."` and `"Add more when your team grows."`) to preserve deliberate typographic breaks at every width.

## When not to use

- **Top-of-page hero headlines that play immediately on first mount**: Use [Text reveal](/arc/text-reveal), which is tuned for initial page-load entrances with feathered clip rises and `MaxWidthInChars` line balancing.
- **Live background status lines**: Use [Text shimmer](/arc/text-shimmer) when communicating ongoing work such as `"Reading 14 files..."` that loops while a task runs.
- **In-place status pills or changing labels**: Use [Text morph](/arc/text-morph) when the wording changes dynamically (such as `"Draft"` to `"Sent"`) and shared tokens should glide between states.
- **Immediate warnings or validation messages**: Use [Alert](/arc/alert) or plain `Text` when critical copy must be visible without waiting for a reveal.
- **Interactive expandable section headers**: Use [Accordion](/arc/accordion) when the heading itself toggles collapsible content beneath it.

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
    <InViewTitle Text="Crafted for physical motion"
                 Variant="InViewTitleVariant.Blur"
                 Level="1"
                 IsReplayEnabled="true"
                 InView="@_inView.Value"
                 ReplayKey="@_replay.Value" />
    <div class="flex gap-2">
        <Button Variant="ButtonVariant.Primary"
                Size="ControlSize.Small"
                OnClick="@(_ => _replay.Update(v => v + 1))">
            Replay
        </Button>
        <Button Variant="ButtonVariant.Secondary"
                Size="ControlSize.Small"
                OnClick="@(_ => _inView.Update(v => !v))">
            Toggle InView
        </Button>
    </div>
</div>

@code {
    readonly State<bool> _inView = new(true);
    readonly State<int> _replay = new(0);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var heading = new InViewTitle
{
    Text = "Invoices and payment terms",
    Variant = InViewTitleVariant.Blur,
    Level = 2,
    Balance = true,
    IsReplayEnabled = true,
    InView = true,
};

// Trigger replay or conceal imperatively with zero DOM rebuilds:
heading.Conceal(animated: true);
heading.Reveal();
heading.Replay();
```

### Anatomy

1. **Accessible text bridge** (`data-part="sr-text"`): An `sr-only` text node paired with `role="heading"`, `aria-level`, and `aria-label` on the root `Div`, keeping screen-reader structure intact independently of animated glyphs.
2. **Retained drawing surface** (`data-part="title-surface"`): A single `DrawingSurface` with `aria-hidden="true"` that caches per-word `TextLayout` instances and quantized blur filters so animation frames perform zero DOM rebuilds.
3. **Typography level** (`Level`): Clamped to `1`–`4` (`1` = H1 `text-4xl`, `2` = H2 `text-3xl` default, `3` = H3 `text-xl`, `4` = paragraph/compact `text-base`).
4. **Line box and tracking** (`Leading`, `Tracking`): Defaults to `Leading = 1.1` and `Tracking = -0.025em` to match display headings.
5. **Blur parameters** (`BlurRadius`, `SoftBlurRadius`): Starting Gaussian blur radii (`8.0` px for `Blur`, `4.0` px for `Tracking`).

### Choosing a variant

| Variant | Motion choreography | Unit stagger | Settle time | Best suited for |
| --- | --- | --- | --- | --- |
| `Blur` (default) | Words sharpen from `BlurRadius` (`8px`) and lift `0.2em` | `60ms` (capped to `400ms` total) | `0.8s` | Editorial and product section headings |
| `Word` | Each word rises `0.9em` out of its own clip | `60ms` (capped to `400ms` total) | `0.8s` | Crisp clipped entrances without blur |
| `Line` | Explicit `Lines` rise out of individual line clips | `80ms` per line | `0.86s` | Multi-line headlines with fixed breaks |
| `Tracking` | Tight letter spacing opens while clearing `SoftBlurRadius` (`4px`) | `32ms` per unit | `0.9s` | Short, large hero openers |
| `Wipe` | A soft-edged 90° gradient mask sweeps left to right | Single block unit | `0.9s` | Short divider phrases used sparingly |

### Explicit lines and balanced wrapping

When using `InViewTitleVariant.Line`, pass `Lines` to fix line breaks without automatic reflow. For natural multi-line `Text`, set `Balance="true"` to equalize line widths across wrapped lines (including CJK punctuation-aware tokenization).

```xml
@using AwA.Arc

<InViewTitle Variant="InViewTitleVariant.Line"
             Level="2"
             Lines="@(new[] { "Pay for the seats you use.", "Add more when your team grows." })" />
```

### Composition, shell properties, and design tokens

`InViewTitle` exposes standard AwAUI composition hooks: `Class` merges utility classes onto the root heading `Div`, `Rest` forwards unmatched attributes, and `InView` / `ReplayKey` drive declarative visibility and replay state.

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Pick one primary `Variant` (usually `Blur`) per page so section headings share a consistent rhythm.
- Choose `Level` (`1`–`4`) from document hierarchy rather than visual size alone; override visual sizing with `Class` when needed.
- Keep `IsReplayEnabled` off for everyday headings so scrolling back up does not repeatedly fade and re-animate content the user already read.
- Verify every entry in `Lines` at narrow viewport widths (~360px), because `Line` disables automatic word wrapping.

## Examples

### All five reveal variants

Compare `Blur` (8px focus pull), `Word` (0.9em baseline clip rise), `Line` (explicit lines 80ms apart), `Tracking` (center-out letter spread), and `Wipe` (soft-edged 90° gradient mask) in sync.

<Demo name="All five reveal variants" />

### Editorial hierarchy & CJK balanced wrapping

Heading scales H1 through H4 share the same stagger cadence, with automatic CJK tokenization and optional `Balance="true"` line-width equalization.

<Demo name="Editorial hierarchy & CJK balanced wrapping" />

## Motion

- Uses `InViewTitleEngine` and `UIClock` to evaluate staggered opacity, blur, and translation tracks on a single retained `DrawingSurface`.
- Changing `Text`, `Variant`, `Lines`, `StaggerMs`, incrementing `ReplayKey`, or toggling `InView` from `false` to `true` restarts the reveal sequence; calling `Reveal()`, `Conceal()`, or `Replay()` runs imperatively with zero DOM rebuilds.
- When `IsReplayEnabled` is `true`, transitioning `InView` to `false` plays a 180ms conceal fade before arming for re-entry.
- Honors `ArcThemeManager.MotionLevel`: under **Full** motion all reveal and conceal animations play on `UIClock`; under **Reduced** or **Off** motion the title settles instantaneously (`ShowInstantly()`) without blur, spatial movement, or masks, and stops the clock immediately.

## Accessibility and keyboard

- **ARIA attributes**: Sets `role="heading"`, `aria-level` (`1`–`4`), and `aria-label` (equal to `Text` or joined `Lines`) on the root `Div`, while marking the `DrawingSurface` with `aria-hidden="true"` and keeping full text in an `sr-only` element.
- **State attributes**: Exposes `data-in-view`, `data-revealed`, `data-revealed-count`, and `data-variant` on the root for deterministic styling and testing.
- **Keyboard interaction**: Display-only heading with no interactive focus target or tab stop; keyboard navigation flows naturally across surrounding interactive controls.

## Responsive and performance notes

- **Responsive wrapping**: `Blur`, `Word`, and `Tracking` wrap naturally within `AvailableWidth` and support CJK tokenization plus `Balance="true"` width equalization; `Line` honors explicit `Lines` verbatim.
- **Zero-rebuild rendering**: `TextLayout` instances per unit and quantized Gaussian blur filters are cached on the retained `DrawingSurface`, keeping `BuildCount` constant across all animation frames and stopping `UIClock` immediately on settle or `OnUnmount`.

## API reference

Public properties, methods, and diagnostics on `InViewTitle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Balance` | `bool` | `false` | Equalizes multi-line wrapping widths when `true`. |
| `BlurRadius` | `double` | `8.0` | Starting blur radius in px for the `Blur` variant. |
| `InView` | `bool` | `true` | Controls visibility trigger; set `false` to arm hidden and `true` to reveal. |
| `IsReplayEnabled` | `bool` | `false` | Plays a 180ms conceal fade when leaving view and replays on re-entry. |
| `Level` | `int` | `2` | Heading typography scale (`1` = H1, `2` = H2, `3` = H3, `4` = paragraph/compact). |
| `ReplayKey` | `int` | `0` | Increment or change to restart the reveal sequence cleanly. |
| `SoftBlurRadius` | `double` | `4.0` | Starting blur radius in px for the `Tracking` variant. |
| `StaggerMs` | `int` | `60` | Base stagger delay between word units in ms (capped to 400ms total). |
| `Text` | `string` | `""` | Title text to reveal (also sets `aria-label` and `sr-only` content). |
| `Tracking` | `double` | `-0.025` | Display letter spacing in `em`. |
| `Variant` | `InViewTitleVariant` | `Blur` | Reveal choreography: `Blur`, `Word`, `Line`, `Tracking`, or `Wipe`. |
| `Lines` | `IReadOnlyList<string>?` | `null` | Explicit lines for the `Line` variant without automatic reflow. |
| `Leading` | `double` | `1.1` | Line height multiplier (`InViewTitleToken.TitleLeading`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the heading container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` (read-only) | Number of times `Build` executed (stays constant across all animation frames). |
| `CurrentProgress` | `double` | `0.0` (read-only) | Normalized reveal progress in `[0, 1]`. |
| `IsAnimating` | `bool` | `false` (read-only) | `true` while the `UIClock` animation loop is running. |
| `IsRevealed` | `bool` | `false` (read-only) | `true` once the title is revealed or actively revealing. |
| `LineCount` | `int` | `0` (read-only) | Number of wrapped lines in the current layout. |
| `MeasureCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` measured its intrinsic size. |
| `PaintCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` painted. |
| `RevealedCount` | `int` | `0` (read-only) | Number of word, line, or block units currently revealed. |
| `UnitCount` | `int` | `0` (read-only) | Total number of reveal units (words, explicit lines, or `1` for `Wipe`). |

Programmatic methods: `Reveal()`, `Conceal(bool animated = true)`, `Replay()`, plus static helpers `SettleFor(InViewTitleVariant)`, `WordStep(int)`, and `DelayFor(InViewTitleVariant, int, int)`.

## Supporting types

### `InViewTitleVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Word` | `0` | Each word rises `0.9em` out of its own clip. |
| `Line` | `1` | Each line (from `Lines`) rises out of its clip, `80ms` apart. |
| `Blur` | `2` | Words sharpen from an `8px` blur while lifting `0.2em` (default; suits most headings). |
| `Tracking` | `3` | Tight letter spacing opens up while each word clears a soft blur. |
| `Wipe` | `4` | A soft-edged mask uncovers the title from left to right. |

## Related

- [Text reveal](/arc/text-reveal): One-shot feathered blur-rise entrance for top-of-screen hero headlines.
- [Text shimmer](/arc/text-shimmer): Angled light band sweeping across short live status lines.
- [Text morph](/arc/text-morph): Smoothly glides shared letters or words when status copy updates.
- [Slot text](/arc/slot-text): Mechanical odometer / slot-machine rolling glyph readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover and physics variants.
- [Accordion](/arc/accordion): Interactive collapsible section headings with stateful panel disclosure.

## Source

- `src/AwA.Arc.Primitives/TextEffects/InViewTitle.cs`
- NuGet package: `AwAUI.Arc`
