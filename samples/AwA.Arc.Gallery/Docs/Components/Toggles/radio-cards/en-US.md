---
title: "Radio cards"
summary: "Rich selectable option cards with titles, descriptions, badges and active accent rings."
---

<Demo name="Preview" />

## When to use

`RadioCards` presents mutually exclusive choices as structured bordered cards when a plain radio label is not enough to make the decision. Each `RadioCardOption` can carry an icon, title, pill badge, and multi-line description inside a responsive CSS grid, making options easy to scan and compare side by side.

- **Subscription tier selection**: Compare Starter, Pro, and Enterprise plans with icons, `"Popular"` badges, and feature summaries.
- **Shipping and fulfillment methods**: Let checkout users compare Standard, Express, and Overnight delivery speeds and caveats in structured cards.
- **Deployment region or model tier pickers**: Present compute regions or AI model tiers where each choice needs a badge (`"Low latency"`) and capability summary.
- **Gated or unavailable options**: Keep an Enterprise or higher-tier card visible with `IsEnabled: false` on its `RadioCardOption` so users know the option exists without being able to select it.

## When not to use

- **Compact text-only radio choices**: Use [Radio group](/arc/radio-group) when options only need a short label and optional single-line note.
- **View or mode switching above content**: Use [Segmented control](/arc/segmented-control) for inline tabs that immediately swap a chart, list, or panel view.
- **Multi-select add-ons**: Use [Checkbox](/arc/checkbox) when users can enable more than one option simultaneously.
- **Long lists of choices (>6 items)**: Use [Select](/arc/select) or [Combobox](/arc/combobox) instead of rendering dozens of full cards.
- **Monthly vs. annual billing switches**: Use [Billing toggle](/arc/billing-toggle) for cadence switches paired with [Billing price](/arc/billing-price).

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

<RadioCards Columns="3"
            Options="_plans"
            Value="@_plan.Value"
            ValueChanged="v => _plan.Value = v" />

@code {
    readonly State<string> _plan = new("pro");
    readonly RadioCardOption[] _plans =
    [
        new("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck),
    ];
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var plan = new State<string>("pro");

new RadioCards
{
    Columns = 3,
    Value = plan.Value,
    ValueChanged = v => plan.Value = v,
    Options =
    [
        new RadioCardOption("starter", "Starter", "Core primitives, OKLCH palette, and light/dark appearance.", Icon: ArcIcons.Zap),
        new RadioCardOption("pro", "Pro", "All 67 Arc components, interactive charts, and corner presets.", Badge: "Popular", Icon: ArcIcons.Sparkles),
        new RadioCardOption("enterprise", "Enterprise", "Custom design-token pipelines and priority engineering support.", Icon: ArcIcons.ShieldCheck, IsEnabled: false),
    ],
};
```

### Content guidelines

- **Title**: Keep titles concise (`"Starter"`, `"Pro"`, `"Express"`) so they stay on one line beside the badge and radio indicator.
- **Badge**: Reserve `Badge` for one short qualifier such as `"Popular"` or `"Recommended"`.
- **Description**: Keep descriptions to one or two short sentences so cards across the same row maintain balanced heights.

## Anatomy and states

### Anatomy

1. **Grid container (`arc-radio-cards`)**: Responsive CSS Grid (`grid w-full gap-3`) using `grid-cols-1` through `grid-cols-4` (or `grid-template-columns: repeat(n, minmax(0, 1fr))` when `Columns > 4`).
2. **Card button (`arc-radio-card`)**: `Role.Radio` button with `rounded-[20px] border border-border bg-surface p-4` and `arc-press-97` press feedback.
3. **Header row**: Left-aligned `16px` optional `Icon`, truncated `Title`, and optional pill `Badge`, paired with a right-aligned `18px` circular radio indicator.
4. **Radio dot**: Fills with `border-control-on bg-control-on` when selected and pops a `6px` inner `bg-control-glyph` dot via `animate-arc-dot-pop`.
5. **Description**: Optional `13px` secondary text block (`text-secondary leading-snug`) rendered below the header row.

### Interaction states

- **Selected (`data-state="checked"`)**: Highlights the card with `border-control-on bg-control-on-subtle ring-1 ring-control-on` and fills the indicator dot.
- **Unselected (`data-state="unchecked"`)**: Strengthens the border on hover (`hover:border-border-strong`) and subtly tints on active press (`active:bg-surface-muted`).
- **Disabled (`Disabled` or `option.IsEnabled == false`)**: Dims the card (`opacity-50 cursor-not-allowed`), sets `data-disabled`, and blocks click activation.
- **Controlled / Uncontrolled**: Pass `Value` + `ValueChanged` (or `OnValueChange`) for controlled selection, or `DefaultValue` for self-managed state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the grid root, and `Rest` forwards unmatched attributes (such as `aria-label`) to the `radiogroup` container.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-glyph`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-border-strong`, `--arc-foreground`, `--arc-secondary`, `--arc-focus-ring`, `--arc-background`

## Motion

- **Indicator dot pop**: Selecting a card animates the inner `6px` radio dot with `animate-arc-dot-pop`.
- **Tactile press**: `arc-press-97` compresses the pressed card slightly on pointer down and springs back on release.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays the dot pop and press feedback, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: Root exposes `role="radiogroup"`; each card renders as a `Role.Radio` `<button>`.
- **ARIA attributes**: Each card exposes `aria-checked="true"|"false"` and `data-state="checked"|"unchecked"`; the visual radio dot carries `aria-hidden="true"`. Set an accessible group label via `Rest` (for example `aria-label="Subscription plan"`) when no visible heading labels the group.
- **Keyboard interaction**: Move focus across cards with `Tab` / `Shift+Tab` (renders `focus-visible:ring-2 focus-visible:ring-focus-ring`) and select the focused card with `Space` or `Enter`.

## API reference

Public properties and callbacks on `RadioCards`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `2` | Number of grid columns used to lay out the cards (clamped to `>= 1`). |
| `DefaultValue` | `string` | `""` | Initial active card value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables all cards in the group. |
| `Value` | `string?` | `null` | Controlled active card value. |
| `Options` | `IReadOnlyList<RadioCardOption>?` | `null` | Card option records (`Value`, `Title`, `Description`, `Badge`, `Icon`, `IsEnabled`). |
| `OnValueChange` | `Action<string>?` | `null` | Alias callback invoked after the active card value changes. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked when a different card is selected. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `RadioCardOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Unique identifier value returned when this card is selected. |
| `Title` | `string` | `—` | Primary card heading displayed in the header row. |
| `Description` | `string?` | `null` | Optional secondary description text displayed below the header. |
| `Badge` | `string?` | `null` | Optional pill badge displayed next to the title (e.g. `"Popular"`). |
| `Icon` | `SvgDocument?` | `null` | Optional `16px` icon rendered at the start of the header row. |
| `IsEnabled` | `bool` | `true` | Whether this individual card can be selected. |

## Related

- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Billing toggle](/arc/billing-toggle): Monthly vs. annual pricing switcher with an inline savings badge.
- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/RadioCards.cs`
- NuGet package: `AwAUI.Arc`
