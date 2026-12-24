---
title: "Text morph"
summary: "Smoothly glides shared characters or words into their new layout while entering and exiting tokens blur and settle."
---

<Demo name="Kinetic status morph" />

## When to use

`TextMorph` transitions a changing label in place so the update reads as the same element evolving rather than swapping out. Shared letters or whole words glide along `ArcSpring.Morph` to their new X/Y coordinates while removed tokens blur, shrink, and lift away and newly inserted tokens stagger-rise and sharpen in.

- **Deployment and job pipeline badges**: Transition a status pill through `"Deploy"` → `"Deploying"` → `"Deployed"` or `"Rolled back"` while keeping shared characters anchored and container width springing smoothly.
- **Invoice and record status headers**: Update `"Draft"`, `"Sent"`, or `"Paid"` beside an invoice ID so state transitions register immediately without a modal or toast.
- **Billing cadence and plan pricing**: Pair `Matching="TextMorphMatching.PrefixSuffix"` with amounts such as `"$12 / month"` → `"$120 / year"` so shared currency prefixes and billing units glide cleanly while only the changed center morphs.
- **Multi-line diff summaries**: Set `Matching="TextMorphMatching.Word"` and `Wrap="true"` when short sentences update, gliding unchanged words across wrapped lines as container height springs to fit.

## When not to use

- **Interactive controls with click or focus behavior**: Use [Button](/arc/button) for clickable triggers; `TextMorph` is a non-interactive display span.
- **Copy confirmation triggers**: Use [Copy button](/arc/copy-button), which manages clipboard feedback and confirmation timing directly.
- **Ongoing background progress**: Use [Text shimmer](/arc/text-shimmer) when communicating active work (`"Generating summary"`) that loops continuously until finished.
- **Numeric telemetry ticking every frame**: Use [Animated counter](/arc/animated-counter) or [Progress](/arc/progress) when values update continuously every second.
- **Full-sentence notifications**: Use [Toast](/arc/toast) when users need a full explanatory message with dismissal or actions.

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
    <TextMorph Text="@_statuses[_index.Value]"
               Matching="TextMorphMatching.Occurrence"
               Spring="ArcSpring.Morph"
               Class="text-2xl font-semibold tracking-tight" />
    <Button Variant="ButtonVariant.Primary"
            Size="ControlSize.Small"
            OnClick="@NextStatus">
        Next status
    </Button>
</div>

@code {
    static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
    readonly State<int> _index = new(0);
    void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Motion;

var statusLabel = new TextMorph
{
    Text = "Deploy",
    Matching = TextMorphMatching.Occurrence,
    Spring = ArcSpring.Morph,
    BlurRadius = 4.0,
    Class = "text-xl font-semibold",
};

// Morph imperatively without triggering a component Build:
statusLabel.SetText("Deploying");
```

### Anatomy

1. **Accessible diff bridge** (`data-part="sr-text"`): An `sr-only` text or segmented diff container paired with `aria-label` on the root `Span`, keeping `TextContent` synchronized with the target text.
2. **Retained morph surface** (`data-part="morph-surface"`): A `DrawingSurface` with `aria-hidden="true"` that caches per-token `TextLayout` instances and quantized blur filters for zero per-frame DOM rebuilds.
3. **Spring-driven bounds**: Container width (and height when `Wrap="true"`) interpolates via damped harmonic oscillator `SpringSolver` tracks (`CurrentWidth`, `CurrentHeight` toward `TargetWidth`, `TargetHeight`), preserving velocity if retargeted mid-flight.
4. **Enter and exit trajectories**: Newly inserted tokens rise `EnterRiseEm` (`0.14em` default) from 80% scale and sharpen from `BlurRadius` (`4.0px`); departing tokens lift `ExitLiftEm` (`0.10em`), shrink slightly, and fade out.

### Choosing a matching strategy

`Matching` (`TextMorphMatching`) selects how tokens pair across updates:

- `Occurrence` (default): Pairs characters by occurrence order (the second `"i"` pairs with the second `"i"`). Ideal for single-line status words and short labels.
- `PrefixSuffix`: Pins shared leading and trailing runs of at least 2 characters while replacing only the differing middle. Ideal for prices, quantities, and unit-suffixed badges.
- `Word`: Pairs whole words by occurrence across single-line or wrapped multi-line layouts (`Wrap="true"`), gliding shared words smoothly across both X and Y coordinates.

### Multi-line wrapping

Unlike single-line-only labels, `TextMorph` supports multi-line kinetic reflow when `Wrap="true"`. Pair `Wrap="true"` with `Matching="TextMorphMatching.Word"` and optional `Leading` overrides so wrapped lines reposition cleanly and container height springs smoothly without snapping.

### Composition, shell properties, and design tokens

`TextMorph` inherits foreground color via `text-current` and accepts `Class` (merged onto the root `Span`), `Rest` for unmatched attributes, and `SetText(string)` for zero-rebuild programmatic updates.

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Keep single-line status labels to 1–3 words or give the parent container a fixed minimum width so neighboring controls do not shift excessively as width springs.
- Use `PrefixSuffix` for currency or unit-bearing labels so stationary affixes stay anchored.
- Trigger `Text` updates only on real state transitions; updating every animation tick prevents tokens from ever settling.
- Wrap changing status badges in an `aria-live` container when screen readers should announce state transitions automatically.

## Examples

### Prefix and suffix pricing

Pin shared leading and trailing runs (`>= 2` chars) with `Matching="TextMorphMatching.PrefixSuffix"` so currency signs and billing units glide smoothly while only the changed digits morph.

<Demo name="Prefix and suffix pricing" />

### Word-level multi-line morph

With `Matching="TextMorphMatching.Word"` and `Wrap="true"`, shared words spring smoothly across X and Y coordinates while exiting words fade and blur out, entering words rise and sharpen in, and container height springs cleanly.

<Demo name="Word-level multi-line morph" />

## Motion

- Shared tokens glide on the configured `Spring` (`ArcSpring.Morph` by default) via analytical `SpringSolver` tracks that preserve velocity during mid-flight retargets.
- Entering tokens stagger in (`50ms` initial delay, `32ms` per token up to 8 tokens) over `280ms`, rising `EnterRiseEm` (`0.14em`) from `0.80` scale while clearing `BlurRadius` (`4.0px`); exiting tokens lift `ExitLiftEm` (`0.10em`) and fade out.
- The initial render lands immediately without motion; subsequent changes to `Text` or calls to `SetText()` animate on `UIClock`.
- Honors `ArcThemeManager.MotionLevel`: under **Reduced** or **Off** motion, `SettleAll()` snaps positions, container size, and text immediately without blur or glide and stops `UIClock`.

## Accessibility and keyboard

- **ARIA attributes**: Sets `aria-label` on the root `Span` and keeps an `sr-only` text bridge (`data-part="sr-text"`) synchronized with the target string (including `WordDiff` segments while morphing), while hiding the `DrawingSurface` with `aria-hidden="true"`.
- **State attributes**: Exposes `data-matching` (`"occurrence"`, `"prefix-suffix"`, or `"word"`) and `data-morphing` (`"true"` / `"false"`) on the root element.
- **Keyboard interaction**: Non-interactive display component with no focus stop; place inside an `aria-live="polite"` parent region if state updates must be announced automatically.

## Responsive and performance notes

- **Single-line vs. wrapped**: Defaults to `whitespace-nowrap` inline-flex; set `Wrap="true"` to enable `max-w-full` multi-line wrapping with smooth height spring interpolation.
- **Zero-rebuild rendering**: `TextMorphRenderer` caches per-token `TextLayout` instances and quantized Gaussian blur filters on `DrawingSurface`, keeping `BuildCount` constant across all animation frames and stopping `UIClock` immediately upon settle or `OnUnmount`.

## API reference

Public properties, methods, and diagnostics on `TextMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlurRadius` | `double` | `4.0` | Peak blur radius in px for entering and exiting tokens (`0` disables blur). |
| `EnterRiseEm` | `double` | `0.14` | Vertical rise distance for entering tokens in `em` (`TextMorphToken.EnterRiseEm`). |
| `ExitLiftEm` | `double` | `0.10` | Vertical lift distance for exiting tokens in `em` (`TextMorphToken.ExitLiftEm`). |
| `Matching` | `TextMorphMatching` | `Occurrence` | Token pairing strategy: `Occurrence`, `PrefixSuffix`, or `Word`. |
| `Spring` | `ArcSpring` | `Morph` | Spring preset driving token glide and container size transitions. |
| `Text` | `string` | `""` | Target string morphed smoothly from the previous value. |
| `Wrap` | `bool` | `false` | Enables multi-line wrapping with smooth container width and height spring interpolation. |
| `Leading` | `double` | `0` | Optional explicit line-height multiplier (`0` uses inherited font metrics). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGlyphCount` | `int` | `0` (read-only) | Number of live (non-leaving) glyphs or words currently laid out. |
| `BuildCount` | `int` | `0` (read-only) | Number of times `Build` executed (stays constant across all animation frames). |
| `CurrentHeight` | `double` | `0` (read-only) | Current spring-interpolated container height in logical pixels. |
| `CurrentWidth` | `double` | `0` (read-only) | Current spring-interpolated container width in logical pixels. |
| `DisplayText` | `string` | `""` (read-only) | Current target text string. |
| `IsAnimating` | `bool` | `false` (read-only) | `true` while any glide, enter/exit transition, or size spring is running. |
| `LeavingGlyphCount` | `int` | `0` (read-only) | Number of departing glyphs or words currently fading and blurring out. |
| `MeasureCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` measured its intrinsic size. |
| `PaintCount` | `int` | `0` (read-only) | Number of times the retained `DrawingSurface` painted. |
| `TargetHeight` | `double` | `0` (read-only) | Target settled container height in logical pixels. |
| `TargetWidth` | `double` | `0` (read-only) | Target settled container width in logical pixels. |

Programmatic method: `SetText(string nextText)` for zero-rebuild high-frequency updates.

## Supporting types

### `TextMorphMatching` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Occurrence` | `0` | Pairs characters by occurrence order (default; second `"i"` pairs with second `"i"`). |
| `PrefixSuffix` | `1` | Keeps shared leading and trailing runs (`>= 2` chars) pinned and replaces only the middle. |
| `Word` | `2` | Pairs whole words by occurrence so shared words glide smoothly across single or wrapped lines. |

### `ArcSpring` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` | Critically damped smooth settle (`visualDuration = 0.4s`, `bounce = 0`). |
| `Snappy` | `1` | Brisk interactive spring with slight overshoot (`visualDuration = 0.26s`, `bounce = 0.12`). |
| `Morph` | `2` | Default layout and token glide spring (`visualDuration = 0.42s`, `bounce = 0.16`). |
| `Responsive` | `3` | High-stiffness immediate spring (`stiffness = 520`, `damping = 38`). |
| `Gentle` | `4` | Soft low-stiffness spring (`stiffness = 340`, `damping = 34`). |
| `Quick` | `5` | Fast critically damped spring (`visualDuration = 0.25s`, `bounce = 0`). |
| `Settle` | `6` | Calm critically damped settle (`visualDuration = 0.33s`, `bounce = 0`). |

## Related

- [Button](/arc/button): Clickable trigger controls with built-in focus, press, and loading states.
- [Copy button](/arc/copy-button): Clipboard copy action with built-in confirmation feedback.
- [Text shimmer](/arc/text-shimmer): Angled light sweep for ongoing background status lines.
- [Text reveal](/arc/text-reveal): One-shot staggered entrance for hero headlines and onboarding leads.
- [Slot text](/arc/slot-text): Mechanical odometer / slot-machine rolling glyph readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover and physics variants.

## Source

- `src/AwA.Arc.Primitives/TextEffects/TextMorph.cs`
- NuGet package: `AwAUI.Arc`
