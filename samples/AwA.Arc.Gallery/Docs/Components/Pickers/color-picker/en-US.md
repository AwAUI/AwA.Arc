---
title: "Color picker"
summary: "Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout."
---

<Demo name="Interactive ColorPicker" />

## When to use

`ColorPicker` — Arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.

- Use when you need arc accent swatches, custom hex input, live preview and OKLCH (L, C, H) readout.
- **Scheduling and reporting ranges**: choose exact dates, fiscal periods, or multi-day windows with presets and draft confirmation.
- **Time and color configuration**: pick meeting times, theme accents, or visual swatch tokens with live preview readouts.
- **Expressive reactions and composers**: insert curated emoji or structured values quickly from a searchable popover.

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
<ColorPicker Label="Accent" DefaultColor="@Color.Parse(&quot;#2F6BFF&quot;)" AllowSaveSwatches="true" />
```

## Examples

### Live theme accent studio

Drag the 2D pad or Hue rail and apply the picked color directly as the live OKLCH accent seed for the entire gallery.

<Demo name="Live theme accent studio" />

### Custom editorial palette & dark contrast

Supply a curated Swatches list and an explicit dark ContrastBackground to verify AAA/AA legibility for dark-surface tokens.

<Demo name="Custom editorial palette & dark contrast" />

## Anatomy and states

`ColorPicker` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Features a 2D Saturation/Value color pad with spring-following draggable crosshair thumb, rubber-band edge stretch, and keyboard arrow stepping (`Shift` for 10× coarse steps); spectrum Hue and optional Alpha/Opacity sliders with crisp 5px checkerboard backdrop; `HEX`/`RGB`/`HSL`/`OKLCH` format switcher with tolerant parser and Copy → Check button; live WCAG 2.1 contrast ratio readout (`ColorPickerRatioText` + `AAA`/`AA`/`AA large`/`Fails` pill) against Light/Dark or custom backgrounds; curated preset swatch row with active ring; optional saved swatches with reorder/delete; and live OKLCH (L, C, H) readout.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Features a 2D Saturation/Value color pad with spring-following draggable crosshair thumb, rubber-band edge stretch, and keyboard arrow stepping (`Shift` for 10× coarse steps); spectrum Hue and optional Alpha/Opacity sliders with crisp 5px checkerboard backdrop; `HEX`/`RGB`/`HSL`/`OKLCH` format switcher with tolerant parser and Copy → Check button; live WCAG 2.1 contrast ratio readout (`ColorPickerRatioText` + `AAA`/`AA`/`AA large`/`Fails` pill) against Light/Dark or custom backgrounds; curated preset swatch row with active ring; optional saved swatches with reorder/delete; and live OKLCH (L, C, H) readout.
- **Semantic roles**: `alert`.
- **ARIA attributes**: `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: All continuous visual surfaces (live preview chip/hex, 2D pad, Hue rail, Alpha rail, WCAG contrast row) render on retained DrawingSurfaces with cached gradients and pre-shaped glyph TextLayouts — strictly 0 per-frame DOM rebuilds during 60/120Hz drags and 0 idle timers once settled or unmounted.
- **Performance**: All continuous visual surfaces (live preview chip/hex, 2D pad, Hue rail, Alpha rail, WCAG contrast row) render on retained DrawingSurfaces with cached gradients and pre-shaped glyph TextLayouts — strictly 0 per-frame DOM rebuilds during 60/120Hz drags and 0 idle timers once settled or unmounted.

## API reference

Public properties and callbacks on `ColorPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AgainstBackgroundText` | `string` | `"against background"` | Helper text next to the WCAG contrast ratio (default `"against background"`). |
| `AllowSaveSwatches` | `bool` | `false` | Enables the dashed '+' save-swatch button and reorderable/removable saved swatches row. |
| `Color` | `Color?` | `null` | Controlled selected color. Leave null for uncontrolled mode. |
| `ContrastBackground` | `Color?` | `null` | Explicit background for WCAG contrast; when null, provides a Light/Dark toggle. |
| `DefaultColor` | `Color?` | `Arc Blue` | Initial color when uncontrolled. |
| `DefaultFormat` | `ColorPickerFormat` | `Hex` | Initial value field format when uncontrolled. |
| `Format` | `ColorPickerFormat?` | `null` | Controlled value field format (Hex, Rgb, Hsl, Oklch). |
| `InvalidColorText` | `string` | `"Enter a hex, RGB, HSL, or OKLCH color"` | Validation error text shown when an invalid color string is submitted. |
| `Label` | `string?` | `null` | Optional label displayed above the live hex readout in the header. |
| `MaxSwatches` | `int` | `7` | Maximum saved swatches retained (newest first). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides global motion level (Full, Reduced, Off). |
| `ShowAlpha` | `bool` | `true` | Shows or hides the Alpha/Opacity slider with checkerboard backdrop. |
| `ShowContrast` | `bool` | `true` | Shows or hides the live WCAG 2.1 contrast sample, ratio counter, and grade pill. |
| `ShowCopyButton` | `bool` | `true` | Shows or hides the Copy → Check button next to the value input. |
| `ShowOklchInfo` | `bool` | `true` | Displays the live OKLCH (L, C, H) numeric readout strip. |
| `SavedSwatches` | `IReadOnlyList<ColorSwatch>?` | `null` | Controlled saved swatches list (newest first). |
| `Swatches` | `IReadOnlyList<Color>?` | `8 Arc accents` | Curated preset swatches displayed with active ring. |
| `ColorChanged` | `Action<Color>?` | `null` | Callback invoked when the selected color changes. |
| `FormatChanged` | `Action<ColorPickerFormat>?` | `null` | Callback invoked when the active format cycles. |
| `OnCopy` | `Action<string>?` | `null` | Optional callback invoked with the formatted color text when copied. |
| `SavedSwatchesChanged` | `Action<IReadOnlyList<ColorSwatch>>?` | `null` | Callback invoked when saved swatches are added, reordered, or removed. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Additional HTML/ARIA attributes merged onto the root container. |
| `ContrastGrade` | `string` | `not extracted` | Read-only contrast grade state exposed by the component. |
| `ContrastRatio` | `double` | `not extracted` | Read-only contrast ratio state exposed by the component. |
| `FormattedValue` | `string` | `not extracted` | Read-only formatted value state exposed by the component. |
| `HexValue` | `string` | `not extracted` | Read-only hex value state exposed by the component. |
| `IsInputInvalid` | `bool` | `not extracted` | Read-only is input invalid state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ColorPickerFormat` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Hex` | `0` | #RRGGBB, or #RRGGBBAA when translucent (CSS order). |
| `Rgb` | `1` | rgb(47 107 255 / 80%). |
| `Hsl` | `2` | hsl(223 100% 59%). |
| `Oklch` | `3` | oklch(56.2% 0.214 263.5). |

### `ColorSwatch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Color` | `Color` | `—` | Structured data supplied by the consuming application. |

## Related

- [Calendar](/arc/calendar): Interactive month grid with month navigation, today highlight and accent selection pill.
- [Date picker](/arc/date-picker): Formatted date trigger paired with a floating Calendar popover.
- [Date range picker](/arc/date-range-picker): Dual-month calendar range picker with presets, hover preview and Apply/Cancel draft workflow.
- [Date period picker](/arc/date-period-picker): Month, Quarter, and Fiscal Year selector with presets, fiscal year start month, and closed accounting period indicators.
- [Time picker](/arc/time-picker): 12h/24h time selector supporting step-list and multi-column Hour/Minute/Second layouts.

## Source

- `src/AwA.Arc.Primitives/Pickers/ColorPicker.cs`
- NuGet package: `AwAUI.Arc`
