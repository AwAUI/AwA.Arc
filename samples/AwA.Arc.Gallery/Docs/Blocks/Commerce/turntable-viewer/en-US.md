---
title: "Turntable viewer"
summary: "A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes."
---

<Demo name="Turntable viewer" />

## When to use

`TurntableViewer` — A product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.

- Use when you need a product card for a glass speaker on a machined aluminium base: drag, swipe or use the arrow keys to turn a 48-frame turntable with fractional blending and crossfading glass finishes.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`TurntableViewer` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-control`, `--arc-radius-surface`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side & angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side & angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.
- **Semantic roles**: `img`, `radio`, `radiogroup`, `slider`.
- **ARIA attributes**: `aria-checked`, `aria-describedby`, `aria-hidden`, `aria-label`, `aria-orientation`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: Interactive 48-frame 360° product turntable card matching official Arc UI (`uiarc.dev/components/blocks/turntable-viewer`): features the Halden One hand-blown glass speaker on a machined aluminium base with micro-perforated grille, pointer/touch/keyboard rotation with continuous fractional frame blending and ~340 ms exponential coasting, live side & angle readout crossfading in-place from the initial drag hint, Frosted / Clear / Smoked glass finish switcher with ghost-layer crossfade at the exact same angle and self-drawn glass-pane swatches, optional 2.4 s intro spin, 3-column specs row, and per-finish Add to bag feedback.

## API reference

Public properties and callbacks on `TurntableViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultMaterial` | `string?` | `null` | Initial finish ID when uncontrolled (defaults to the first material). |
| `Intro` | `bool` | `true` | Plays one smooth 2.4 s intro revolution on first mount unless reduced motion is active or the user interacts. |
| `Material` | `string?` | `null` | Controlled active finish ID. |
| `Product` | `TurntableProduct` | `TurntableProduct` | Product title, price, description, and up to three specifications. |
| `Materials` | `IReadOnlyList<TurntableMaterial>` | `3 items` | Selectable material finishes and their frame sequences. |
| `OnAddToBag` | `Action<string>?` | `null` | Raised with the active material ID when Add to bag is clicked. |
| `OnMaterialChange` | `Action<string>?` | `null` | Raised when the user selects a finish. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer centering wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TurntableFrameSet` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Light` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Dark` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `LightBitmaps` | `IReadOnlyList<Bitmap>?` | `—` | Optional pre-decoded light-theme frame bitmaps (blended directly on the stage when provided). |
| `DarkBitmaps` | `IReadOnlyList<Bitmap>?` | `—` | Optional pre-decoded dark-theme frame bitmaps (blended directly on the stage when provided). |

### `TurntableMaterial` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Alt` | `string` | `—` | Text data supplied by the consuming application. |
| `Frames` | `TurntableFrameSet?` | `—` | Structured data supplied by the consuming application. |
| `Swatch` | `TurntableSwatch?` | `—` | Structured data supplied by the consuming application. |

### `TurntableProduct` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Price` | `string` | `—` | Text data supplied by the consuming application. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Specs` | `IReadOnlyList<TurntableSpec>?` | `—` | Collection data supplied by the consuming application. |

### `TurntableSpec` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `string` | `—` | Primary value carried by the model. |

### `TurntableSwatch` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Light` | `string` | `—` | Text data supplied by the consuming application. |
| `Dark` | `string` | `—` | Text data supplied by the consuming application. |
| `LightBitmap` | `Bitmap?` | `—` | Optional pre-decoded light-theme swatch bitmap. |
| `DarkBitmap` | `Bitmap?` | `—` | Optional pre-decoded dark-theme swatch bitmap. |

## Related

- [Wallet card](/arc/wallet-card): A payment card as it sits in a wallet: a drawn card face with an invented network mark, the balance and the month's spending against its limit, recent transactions, a freeze that frosts the card and details that reveal and copy the number.
- [Delivery tracker](/arc/delivery-tracker): Where an order is: the estimated arrival, five status steps from ordered to delivered, a drawn route with the van on it, and the history of scans, newest first.
- [Seat map](/arc/seat-map): Choose seats on a map of a venue or a cabin: sections colored by price tier, taken seats, a legend with prices, keyboard and pointer picking up to a limit, and a summary with fees and a total.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Commerce/TurntableViewer.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
