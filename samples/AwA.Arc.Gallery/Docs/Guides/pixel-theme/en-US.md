---
title: "Pixel theme"
summary: "Retro Sweetie-16 light/dark pixel palettes, square corners, zero-blur hard shadows, and crisp pixel rendering via AwA.Arc.Themes.Pixel."
---

<Demo name="Preview" />

## Installation

```bash
dotnet add package AwAUI.Arc.Themes.Pixel
dotnet add package AwAUI.Arc.Fonts.Pixel
```

## Enabling the Pixel theme

Register the embedded pixel fonts (`Silkscreen` and `VT323`, OFL) and activate the Sweetie-16 palette together with `ArcPixelRendering.Apply`:

```csharp
using AwA.Arc;
using AwA.Arc.Fonts;
using AwA.Arc.Themes.Pixel;

// Inside OnMount():
root.UseArcPixelFonts();
ArcTheme.Apply(t => t.Pixel().UseArcPixelFonts(root.TextEngine?.Fonts));
ArcPixelRendering.Apply(root, enabled: true);

// To return to standard Arc appearance:
ArcTheme.Apply(t => t.ClearPixel().UseArcFonts(root.TextEngine?.Fonts));
ArcPixelRendering.Apply(root, enabled: false);
```

## What changes in Pixel mode

- **Palette**: Sweetie-16 calibrated light and dark tokens replacing soft neutral ramps.
- **Corners**: all radii lock to `0px` (`Square`).
- **Elevation**: diffused drop shadows become crisp zero-blur hard offset shadows.
- **Typography**: body and display stacks switch to Silkscreen / VT323 pixel faces.
