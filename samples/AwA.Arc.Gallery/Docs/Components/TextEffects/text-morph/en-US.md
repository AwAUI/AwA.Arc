---
title: "Text morph"
summary: "Highlights and smoothly transitions changed words using WordDiff."
---

<Demo name="Kinetic status morph" />

## When to use

`TextMorph` — Highlights and smoothly transitions changed words using WordDiff.

- Use when you need highlights and smoothly transitions changed words using WordDiff.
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
    <TextMorph Text="@_statuses[_index.Value]" Class="text-2xl font-semibold tracking-tight" />
    <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@NextStatus">Next status</Button>
</div>

@code {
    static readonly string[] _statuses = ["Deploy", "Deploying", "Deployed", "Rolled back"];
    readonly State<int> _index = new(0);
    void NextStatus(PointerEvent _) => _index.Update(v => (v + 1) % _statuses.Length);
}
```

## Examples

### Prefix and suffix pricing

Pin shared leading and trailing runs (>= 2 chars) with Matching = PrefixSuffix so currency signs and billing units glide smoothly while only the changed digits morph.

<Demo name="Prefix and suffix pricing" />

### Word-level multi-line morph

With Matching = Word and Wrap = true, shared words spring smoothly across X and Y coordinates while exiting words fade+blur out, entering words rise+sharpen in, and container height springs cleanly.

<Demo name="Word-level multi-line morph" />

## Anatomy and states

Use TextMorph for concise status pills, button labels, plan prices, and morphing subheadlines. Inherits foreground color via text-current and animates with zero per-frame DOM rebuilds.

`TextMorph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Highlights and smoothly transitions changed words using WordDiff.
- Kinetic text morphing component ported 1:1 from official `AwA.Arc/TextEffects/TextMorph` (Arc P4): shared letters or words smoothly glide on Morph to their new X/Y positions while removed tokens blur, shrink, and lift away and newly inserted tokens stagger-rise and sharpen in with smooth spring-interpolated container width and height.
- Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.
- Use TextMorph for concise status pills, button labels, plan prices, and morphing subheadlines.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.
- **Performance**: Rendered on a retained DrawingSurface with cached per-token TextLayouts and quantized blur filters, paired with visually hidden accessible text so `TextContent` stays in exact sync while animation frames execute zero DOM rebuilds.

## API reference

Public properties and callbacks on `TextMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BlurRadius` | `double` | `4.0` | Peak blur radius in px for entering and exiting tokens (0 disables blur). |
| `EnterRiseEm` | `double` | `0.14` | Vertical rise distance for entering tokens in em (TextMorphToken.EnterRiseEm). |
| `ExitLiftEm` | `double` | `0.10` | Vertical lift distance for exiting tokens in em (TextMorphToken.ExitLiftEm). |
| `Matching` | `TextMorphMatching` | `Occurrence` | Token pairing strategy: Occurrence (per-char), PrefixSuffix (pinned ends), or Word (word-level X/Y glide). |
| `Spring` | `ArcSpring` | `Morph` | Spring preset driving token glide and container size transitions. |
| `Text` | `string` | `""` | Target string morphed smoothly from the previous value. |
| `Wrap` | `bool` | `false` | Enables multi-line wrapping with smooth container width and height spring interpolation. |
| `Leading` | `double` | `0` | Optional explicit line-height multiplier (0 uses inherited font metrics). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGlyphCount` | `int` | `not extracted` | Read-only active glyph count state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Number of times Build executed (stays strictly constant across all animation frames). |
| `CurrentHeight` | `double` | `not extracted` | Read-only current height state exposed by the component. |
| `CurrentWidth` | `double` | `not extracted` | Read-only current width state exposed by the component. |
| `DisplayText` | `string` | `not extracted` | Read-only display text state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `LeavingGlyphCount` | `int` | `not extracted` | Read-only leaving glyph count state exposed by the component. |
| `MeasureCount` | `int` | `not extracted` | Number of times the retained DrawingSurface measured its intrinsic size. |
| `PaintCount` | `int` | `not extracted` | Number of times the retained DrawingSurface painted. |
| `TargetHeight` | `double` | `not extracted` | Read-only target height state exposed by the component. |
| `TargetWidth` | `double` | `not extracted` | Read-only target width state exposed by the component. |

## Supporting types

### `ArcSpring` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Smooth` | `0` |  |
| `Snappy` | `1` |  |
| `Morph` | `2` |  |
| `Responsive` | `3` |  |
| `Gentle` | `4` |  |
| `Quick` | `5` |  |
| `Settle` | `6` |  |

### `TextMorphMatching` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Occurrence` | `0` | By character and occurrence: the second "i" pairs with the second "i" (official Arc TextMorph default). |
| `PrefixSuffix` | `1` | Shared leading and trailing runs (>= 2 characters) keep their identity; the middle is replaced (official Arc CopyButton / ActionButton). |
| `Word` | `2` | Word-level occurrence matching: shared words smoothly glide to their new X/Y positions across single or wrapped lines. |

## Related

- [Text shimmer](/arc/text-shimmer): Subtle animated shimmer treatment for AI status and loading headlines.
- [Text reveal](/arc/text-reveal): Staggered word-by-word reveal timed by UIClock and honoring MotionLevel.
- [In-view title](/arc/in-view-title): Staggered word-by-word kinetic display title reveal.
- [Slot text](/arc/slot-text): Odometer / slot-machine rolling glyph text readout.
- [Wave text](/arc/wave-text): Interactive sine-wave kinetic typography with hover boost.

## Source

- `src/AwA.Arc.Primitives/TextEffects/TextMorph.cs`
- NuGet package: `AwAUI.Arc`
