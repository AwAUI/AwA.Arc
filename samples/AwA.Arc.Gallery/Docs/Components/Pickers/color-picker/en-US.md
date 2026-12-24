---
title: "Color picker"
summary: "Interactive 2D color pad, Hue and Alpha rails, HEX/RGB/HSL/OKLCH formats, WCAG contrast readout, and saved swatches."
---

<Demo name="Interactive ColorPicker" />

## When to use

`ColorPicker` provides a complete visual and numeric color editor in a compact `304px` panel. It pairs a 2D saturation/brightness pad, spectrum Hue and optional Alpha/Opacity sliders, a multi-format text field (`HEX`, `RGB`, `HSL`, `OKLCH`) with copy feedback, a live WCAG 2.1 contrast ratio readout, curated preset swatches, optional user-saved swatches, and an OKLCH numeric strip. Use it whenever users need to author, tune, or verify real color tokens rather than pick from a short fixed list.

- **Theme and design token editors**: designers and developers adjust surface, border, and accent colors—including translucent overlays—while inspecting exact `OKLCH` lightness (`L`), chroma (`C`), and hue (`H`).
- **Multi-tenant brand customization**: workspace administrators configure brand primary colors for portals, emails, and invoices, pasting hex or CSS colors directly from a style guide.
- **Accessible text and surface verification**: editors test foreground colors against a Light/Dark toggle or an explicit `ContrastBackground` to verify `AAA`, `AA`, `AA large`, or `Fails` compliance before publishing.
- **Reusable campaign and chart palettes**: product teams keep up to `MaxSwatches` saved colors (`7` by default) in newest-first order, reordering or pruning them as the palette evolves.

## When not to use

- **A small set of fixed theme or status choices**: use [Segmented control](/arc/segmented-control) or [Radio group](/arc/radio-group) when users choose among named options like Light, Dark, or preset status badges instead of tuning channels.
- **Filter tags or preset color pills**: use [Chip group](/arc/chip-group) when color names act as list filters or tags.
- **A raw hex string that users only paste or inspect**: use [Input](/arc/input) when visual pads, sliders, and contrast checks add unnecessary chrome.
- **A single numeric channel or date value**: use [Slider](/arc/slider) for standalone opacity/percentage tuning, or [Date picker](/arc/date-picker) for calendar values.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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

<ColorPicker Label="Accent"
             Color="@_accent.Value"
             ColorChanged="@(c => _accent.Value = c)"
             AllowSaveSwatches="true" />

@code {
    readonly State<Color> _accent = new(Color.Parse("#2F6BFF"));
}
```

### C# usage

```csharp
using AwA.Arc;
using UiColor = AwAUI.Color;

var picker = new ColorPicker
{
    Label = "Accent",
    DefaultColor = UiColor.Parse("#2F6BFF"),
    DefaultFormat = ColorPickerFormat.Oklch,
    AllowSaveSwatches = true,
    ContrastBackground = UiColor.Parse("#0F172A"),
    AgainstBackgroundText = "on Slate 900",
    ColorChanged = color => ApplyAccent(color),
};
```

### Anatomy

1. **Live preview header** (`data-slot="arc-color-header"`): a `32px` circular chip rendered over a crisp `5px` checkerboard when translucent, paired with the optional `Label` and live uppercase CSS `HexValue` (`#RRGGBB` or `#RRGGBBAA`).
2. **2D saturation/brightness pad** (`data-slot="arc-color-pad"`): a `164px`-tall rounded surface (`AreaRadius = 16px`) where saturation runs horizontally and brightness runs vertically, driven by a spring-following crosshair thumb with rubber-band edge stretch.
3. **Hue & Alpha rails** (`data-slot="arc-color-hue"`, `data-slot="arc-color-alpha"`): `14px` spectrum and opacity tracks inside `22px` hit targets. The alpha rail renders the active hue over a checkerboard backdrop and can be hidden with `ShowAlpha="false"`.
4. **Format switcher, value field & copy button** (`data-slot="arc-color-field"`): a `40px` input row cycling through `HEX`, `RGB`, `HSL`, and `OKLCH`, a tolerant text parser with validation alert (`InvalidColorText`), and an optional Copy → Check button (`ShowCopyButton`).
5. **WCAG 2.1 contrast row** (`data-slot="arc-color-contrast"`): a `36 × 28px` sample badge, live contrast ratio (`1..21`), grade pill (`AAA`, `AA`, `AA large`, `Fails`), and `AgainstBackgroundText`. When `ContrastBackground` is `null`, a Light/Dark surface toggle button appears beside it.
6. **Curated & saved swatch rows** (`data-slot="arc-color-swatches"`, `data-slot="arc-color-saved-row"`): 8 default Arc accent presets (customizable via `Swatches`) plus an optional saved-swatches strip with a dashed `+` Save button (`AllowSaveSwatches="true"` or `SavedSwatches` provided).
7. **OKLCH strip** (`data-slot="arc-color-oklch"`): optional numeric readout of perceptual lightness (`L`), chroma (`C`), and hue angle (`H°`) controlled by `ShowOklchInfo`.

### Formats and tolerant parsing

`ColorPicker` supports four CSS notations via `ColorPickerFormat` (`Format` / `DefaultFormat` / `FormatChanged`). Clicking the format button cycles through them without mutating the underlying color, and `HexValue` / `FormattedValue` expose the formatted strings in code:

| Format | Example output | Notes |
| --- | --- | --- |
| `Hex` | `#2F6BFF` | Default CSS hex order; translucent colors append alpha (`#2F6BFF80`). |
| `Rgb` | `rgb(47 107 255)` | Space-separated channels; adds `/ 50%` when alpha &lt; 1. |
| `Hsl` | `hsl(223 100% 59%)` | Hue in degrees, saturation and lightness in percent. |
| `Oklch` | `oklch(56.2% 0.214 263.5)` | Perceptual lightness, chroma, and hue angle. |

Typing into the value field updates the preview live whenever a valid color is parsed. Submitting an invalid string (via `Enter` or blur) displays `InvalidColorText` with `role="alert"`; pressing `Escape` discards the pending draft and restores the last valid value.

### Saved swatches

Enable `AllowSaveSwatches="true"` (or bind `SavedSwatches` and `SavedSwatchesChanged`) to let users pin the current color via the dashed `+` button. Saved swatches are stored newest-first up to `MaxSwatches` (`7` by default), using `ColorSwatch.Create(color)` to preserve stable `Id`s across reordering. Focused saved swatches can be reordered with `Alt + ArrowLeft` / `Alt + ArrowRight` and removed with `Delete` or `Backspace`.

### WCAG contrast readout

When `ShowContrast` is `true`, `ColorPicker` composites the current color (including alpha) over `_effectiveContrastBg`—either your explicit `ContrastBackground` or the built-in Light/Dark toggle—and computes `ContrastRatio` and `ContrastGrade`:

- `≥ 7.0`: **`AAA`** (body text at any size)
- `≥ 4.5`: **`AA`** (normal body text)
- `≥ 3.0`: **`AA large`** (large text and UI graphics)
- `< 3.0`: **`Fails`** (avoid for text)

## Examples

### Live theme accent studio

Drag the 2D pad or Hue rail and apply the picked color directly as the live OKLCH accent seed for the entire gallery.

<Demo name="Live theme accent studio" />

### Custom editorial palette & dark contrast

Supply a curated `Swatches` list and an explicit dark `ContrastBackground` to verify `AAA`/`AA` legibility for dark-surface tokens.

<Demo name="Custom editorial palette & dark contrast" />

### Best practices

- **Debounce server saves during drags**: `ColorChanged` fires continuously as the pointer moves across the 2D pad or sliders; persist on an explicit Save button or debounce handler rather than sending an API call on every move.
- **Pass the real surface to `ContrastBackground`**: contrast grades are only meaningful relative to the surface behind the color—set `ContrastBackground` explicitly for dark cards, sidebars, or tinted banners.
- **Prefer `HexValue` for CSS serialization**: `HexValue` always formats in CSS `#RRGGBB` / `#RRGGBBAA` order, keeping alpha consistent with web and design token pipelines.

## Motion

- **2D pad & slider springs**: clicking, keyboard stepping, or changing `Color` animates the crosshair thumb and slider handles with `ColorPickerTokens.ThumbSpring` (`0.26s`, bounce `0.22`). During active pointer drags, `DragSpring` (`0.10s`, zero bounce) keeps the handle glued to the pointer, while dragging past track bounds applies `RubberBand` stretch (`10px`). Stepping against a min/max edge with arrow keys triggers `KickSpring` (`0.32s`, bounce `0.28`).
- **Motion levels**: respects `ArcThemeManager.MotionLevel` and per-instance `MotionLevelOverride` (`Full`, `Reduced`, or `Off`). Under `Reduced` or `Off`, handles snap directly to target values without spring overshoot.
- **Zero per-frame DOM rebuilds**: continuous surfaces (`DrawingSurface`) repaint on `UIClock.ScheduleFrame` only while springs are active and stop all timers immediately upon settling or unmount.

## Accessibility and keyboard

- **ARIA roles & values**: the 2D pad, Hue rail, and Alpha rail use `role="slider"` with `TabIndex="0"`; the 2D pad updates `aria-valuetext` (`"Saturation X%, brightness Y%"`), while Hue (`0–360`) and Opacity (`0–100`) expose `aria-valuemin`, `aria-valuemax`, and `aria-valuenow`. Validation errors use `role="alert"`, the live header and contrast surfaces use `role="img"` with descriptive `aria-label` summaries, and swatch rows expose `role="group"`.

| Key | Where | Action |
| --- | --- | --- |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | 2D color pad | Adjusts saturation and brightness by `1%` (`10%` with `Shift`). |
| `PageUp` / `PageDown` | 2D color pad | Steps saturation by `10%`. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Hue or Alpha rail | Steps Hue by `1°` (`10°` with `Shift`, `PageUp`/`PageDown`) or Opacity by `1%` (`10%` with `Shift`). |
| `Home` / `End` | Hue or Alpha rail | Jumps to minimum (`0°` / `0%`) or maximum (`359.9°` / `100%`). |
| `Enter` / `Escape` | Value input | `Enter` commits the typed color (or shows `InvalidColorText`); `Escape` discards the draft. |
| `Alt + ArrowLeft` / `Alt + ArrowRight` | Saved swatch | Moves the focused saved swatch left or right in the list. |
| `Delete` / `Backspace` | Saved swatch | Removes the focused saved swatch. |

## Responsive and performance notes

- **Retained drawing pipeline**: header preview, 2D pad, Hue rail, Alpha rail, and WCAG contrast row render on retained `DrawingSurface` canvases with cached gradients and pre-shaped text layouts—achieving zero per-frame DOM rebuilds during 60/120Hz drags and zero idle timers once settled.

## API reference

Public properties, callbacks, and read-only inspection properties on `ColorPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Color` | `Color?` | `null` | Controlled selected color. Leave `null` for uncontrolled mode. |
| `DefaultColor` | `Color?` | `Arc Blue` | Initial color when uncontrolled. |
| `ColorChanged` | `Action<Color>?` | `null` | Callback invoked when the selected color changes. |
| `Format` | `ColorPickerFormat?` | `null` | Controlled value field format (`Hex`, `Rgb`, `Hsl`, `Oklch`). |
| `DefaultFormat` | `ColorPickerFormat` | `ColorPickerFormat.Hex` | Initial value field format when uncontrolled. |
| `FormatChanged` | `Action<ColorPickerFormat>?` | `null` | Callback invoked when the active format cycles. |
| `Label` | `string?` | `null` | Optional label displayed above the live hex readout in the header. |
| `ShowAlpha` | `bool` | `true` | Shows or hides the Alpha/Opacity slider with checkerboard backdrop. |
| `ShowContrast` | `bool` | `true` | Shows or hides the live WCAG 2.1 contrast sample, ratio counter, and grade pill. |
| `ContrastBackground` | `Color?` | `null` | Explicit background color for WCAG contrast; when `null`, provides a Light/Dark toggle. |
| `AgainstBackgroundText` | `string` | `"against background"` | Helper text next to the WCAG contrast ratio. |
| `ShowCopyButton` | `bool` | `true` | Shows or hides the Copy → Check button next to the value input. |
| `OnCopy` | `Action<string>?` | `null` | Optional callback invoked with the formatted color text when copied. |
| `ShowOklchInfo` | `bool` | `true` | Displays the live OKLCH (`L`, `C`, `H`) numeric readout strip. |
| `InvalidColorText` | `string` | `"Enter a hex, RGB, HSL, or OKLCH color"` | Validation error text shown when an invalid color string is submitted. |
| `Swatches` | `IReadOnlyList<Color>?` | `8 Arc accents` | Curated preset swatches displayed with active ring. |
| `AllowSaveSwatches` | `bool` | `false` | Enables the dashed `+` save-swatch button and reorderable/removable saved swatches row. |
| `SavedSwatches` | `IReadOnlyList<ColorSwatch>?` | `null` | Controlled saved swatches list (newest first). |
| `SavedSwatchesChanged` | `Action<IReadOnlyList<ColorSwatch>>?` | `null` | Callback invoked when saved swatches are added, reordered, or removed. |
| `MaxSwatches` | `int` | `7` | Maximum saved swatches retained (newest first). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides global motion level (`Full`, `Reduced`, `Off`). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Additional HTML/ARIA attributes merged onto the root container. |
| `HexValue` | `string` | Read-only | Current color as uppercase CSS hex (`#RRGGBB` or `#RRGGBBAA`). |
| `FormattedValue` | `string` | Read-only | Current color formatted in the active `ColorPickerFormat`. |
| `ContrastRatio` | `double` | Read-only | WCAG 2.1 contrast ratio (`1..21`) against the effective contrast background. |
| `ContrastGrade` | `string` | Read-only | WCAG grade (`"AAA"`, `"AA"`, `"AA large"`, or `"Fails"`). |
| `IsInputInvalid` | `bool` | Read-only | Whether the value input currently displays an invalid draft error. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, rubber-band edge stretch, and smooth transitions. |
| `Reduced` | `1` | Reduced motion: snaps spring handles without overshoot while preserving quick fades. |
| `Off` | `2` | Motion disabled: all state and visual updates snap immediately. |

### `ColorPickerFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Hex` | `0` | CSS hex format (`#RRGGBB`, or `#RRGGBBAA` when translucent). |
| `Rgb` | `1` | Space-separated CSS RGB format (`rgb(47 107 255 / 80%)`). |
| `Hsl` | `2` | CSS HSL format (`hsl(223 100% 59%)`). |
| `Oklch` | `3` | Perceptual CSS OKLCH format (`oklch(56.2% 0.214 263.5)`). |

### `ColorSwatch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier preserved when saved swatches are reordered (generated by `ColorSwatch.Create`). |
| `Color` | `Color` | `—` | The `AwAUI.Color` value stored in the saved swatch slot. |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight, and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating `Calendar` popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview, and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Source

- `src/AwA.Arc.Primitives/Pickers/ColorPicker.cs`
- NuGet package: `AwAUI.Arc`
