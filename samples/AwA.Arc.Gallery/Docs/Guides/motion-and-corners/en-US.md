---
title: "Motion & corners"
summary: "Physical damped-harmonic springs, CSS linear() curves, Full/Reduced/Off levels, and AwA.Arc.Themes.Corners."
---

<Demo name="Preview" />

## Motion system

`AwA.Arc` drives interactive motion with damped-harmonic springs (`ArcSpring`) and CSS `linear()` easing curves (`--ease-arc-snappy`, `--ease-arc-smooth`, `--ease-arc-morph`, `--ease-arc-settle`). Every animation respects `ArcThemeManager.MotionLevel`:

| Level | Behavior |
| --- | --- |
| `ArcMotionLevel.Full` | Default. Plays full spring physics, scale presses, blur swaps, and gliding indicators. |
| `ArcMotionLevel.Reduced` | Removes spatial slides, scales, and bounces; keeps brief opacity crossfades and breathing indicators. |
| `ArcMotionLevel.Off` | Snaps state changes immediately with zero animation duration. |

```csharp
ArcTheme.Apply(t => t.Motion(ArcMotionLevel.Reduced));
```

## Corner radius styles

Install `AwAUI.Arc.Themes.Corners` to switch your entire application between Arc's default rounded geometry, half-radius softened corners, or crisp square corners:

```bash
dotnet add package AwAUI.Arc.Themes.Corners
```

```csharp
using AwA.Arc.Themes.Corners;

ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Half));
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Square));
ArcTheme.Apply(t => t.Corners(ArcCornerStyle.Default));
```

All Arc radii derive proportionally from `--arc-radius-control` and `--arc-radius-panel`, so dialogs, popovers, inputs, badges, and buttons stay optically nested at every corner setting.
