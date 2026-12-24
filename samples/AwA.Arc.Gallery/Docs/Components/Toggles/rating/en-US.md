---
title: "Rating"
summary: "Interactive star rating control with hover preview and keyboard arrow stepping."
---

<Demo name="Preview" />

## When to use

`Rating` captures an integer score on a compact star scale (`1` to `Max`) with zero-rebuild pointer hover preview and keyboard arrow stepping, or displays a locked score in `ReadOnly` mode.

- **Review and post-interaction feedback**: Capture a 1-to-5 star satisfaction score in a review dialog, support survey, or AI response rating card.
- **Read-only product or listing summaries**: Render an existing rating (`ReadOnly="true"`) inside a product card, search result row, or testimonial block without allowing edits.
- **Custom scale ranges**: Set `Max` to `3`, `5`, or `10` when your feedback rubric uses fewer or more steps than five stars.
- **Compact or prominent placement**: Switch `Size` between `Small` (`16px`), `Medium` (`20px`), and `Large` (`24px`) to match dense tables or spacious feedback modals.

## When not to use

- **Continuous or fine-grained numeric values**: Use [Slider](/arc/slider) when the user picks across a continuous range or percentages rather than discrete star steps.
- **Quick emoji or thumbs reactions**: Use [Reactions](/arc/reactions) or [Response feedback](/arc/response-feedback) for lightweight multi-user emoji counts or binary up/down feedback.
- **Named qualitative options**: Use [Radio group](/arc/radio-group) when each choice needs its own label and description rather than a numeric star scale.
- **View or filter switching**: Use [Segmented control](/arc/segmented-control) for switching views beside content.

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

<div class="flex items-center gap-3">
    <Rating Value="@_score.Value"
            ValueChanged="v => _score.Value = v"
            Max="5"
            Size="ControlSize.Large" />
    <Badge>@_score.Value / 5</Badge>
</div>

@code {
    readonly State<int> _score = new(4);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var score = new State<int>(4);

new Rating
{
    Value = score.Value,
    ValueChanged = v => score.Value = v,
    Max = 5,
    Size = ControlSize.Large,
};
```

## Examples

### Sizes & Read-only

Compare `ControlSize.Small`, `ControlSize.Medium`, and `ControlSize.Large` star scales alongside a non-interactive `ReadOnly="true"` display.

<Demo name="Sizes & Read-only" />

## Anatomy and states

### Anatomy

1. **Group container (`arc-rating`)**: Inline flex row (`inline-flex w-fit items-center gap-1`) that resets hover previews on pointer leave.
2. **Star buttons (`arc-rating-star`)**: `Max` (minimum `1`) `Role.Radio` buttons rendering `ArcIcons.Star`, each toggling `data-filled="true"|"false"` for active and previewed stars.

### Variants and sizes

- **`ControlSize.Small`**: `16px` (`size-4`) star glyphs for compact table cells or inline metadata rows.
- **`ControlSize.Medium`** (default): `20px` (`size-5`) star glyphs for standard forms and cards.
- **`ControlSize.Large`**: `24px` (`size-6`) star glyphs for feedback prompts and touch-friendly layouts.

### Interaction states

- **Interactive hover preview**: Moving the pointer across stars updates `data-filled` directly on the mounted star elements via `SetAttributeOverride` without triggering a component rebuild.
- **Read-only (`ReadOnly`)**: Renders filled stars (`data-readonly="true"`) with `cursor-default` while suppressing hover preview, click changes, and arrow-key stepping.
- **Disabled (`Disabled`)**: Disables all star buttons (`disabled:opacity-45 disabled:pointer-events-none`) and marks the root with `data-disabled`.
- **Controlled / Uncontrolled**: Pass `Value` + `ValueChanged` for external state ownership, or `DefaultValue` for self-managed state (clamped to `0..Max`).

### Composition and shell properties

`Rating` accepts `Class` (merged onto the root container) and `Rest` (forwarding unmatched attributes such as a custom `aria-label` to the `radiogroup` root).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-focus-ring`, `--ease-arc-snappy`

## Motion

- **Zero-rebuild hover & snappy scale**: Interactive star buttons animate scale and color over `467ms` using `--ease-arc-snappy`, growing subtly on hover (`hover:scale-[1.12]`) and compressing on press (`active:scale-[0.86]`).
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays the snappy hover/press scale and fill transitions, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Root sets `role="radiogroup"` with default `aria-label="Rating"` (override via `Rest`), and each star renders as a `Role.Radio` button.
- **ARIA attributes**: Each star button exposes `aria-checked="true"|"false"` for the selected score and `aria-label="{star} of {max}"` (for example, `"4 of 5"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between star buttons (shows `focus-visible:ring-2 focus-visible:ring-focus-ring`). |
| `ArrowRight` / `ArrowUp` | Increments the rating by `1` star up to `Max` (no-op when `ReadOnly` or `Disabled`). |
| `ArrowLeft` / `ArrowDown` | Decrements the rating by `1` star down to `1` (no-op when `ReadOnly` or `Disabled`). |
| `Space` / `Enter` | Activates and commits the currently focused star value. |

## API reference

Public properties and callbacks on `Rating`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `int` | `0` | Initial rating when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables user interaction and dims the stars. |
| `Max` | `int` | `5` | Total number of stars rendered (clamped to `>= 1`). |
| `ReadOnly` | `bool` | `false` | Displays filled stars without hover preview, click, or keyboard edits. |
| `Size` | `ControlSize` | `Medium` | Star glyph size (`Small`, `Medium`, or `Large`). |
| `Value` | `int?` | `null` | Controlled star rating clamped between `0` and `Max`. |
| `ValueChanged` | `Action<int>?` | `null` | Callback fired when a star is clicked or stepped via keyboard. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `16px` (`size-4`) star glyphs. |
| `Medium` | `1` | Default `20px` (`size-5`) star glyphs. |
| `Large` | `2` | Large `24px` (`size-6`) star glyphs for prominent prompts and touch targets. |

## Related

- [Slider](/arc/slider): Continuous numeric range slider for granular values.
- [Reactions](/arc/reactions): Emoji reaction bar with counts for posts and messages.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Switch](/arc/switch): Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch.

## Source

- `src/AwA.Arc.Primitives/Toggles/Rating.cs`
- NuGet package: `AwAUI.Arc`
