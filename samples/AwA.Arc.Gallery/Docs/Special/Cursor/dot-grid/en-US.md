---
title: "Dot grid"
summary: "A field of dots that bulges away from the pointer like an optical lens on underdamped springs and radiates shockwave ripples on every click or tap."
---

<Demo name="DotGrid" />

## When to use

`DotGrid` fills a container with a calm geometric dot lattice that responds to pointer motion. Around the pointer, dots swell outward like a lens and shift from the resting border color to the active accent; clicking or tapping sends a Gaussian circular ripple outward at 620 px/s. Foreground content placed in `Children` or `Child` sits above the field and remains fully interactive while the dot canvas listens passively across the entire surface.

- **Landing page heroes**: give a centered headline and primary action subtle kinetic depth without video or heavy illustrations.
- **Sign-in panels, empty states, and countdowns**: provide a lightweight interactive surface people can poke at while waiting.
- **Section dividers**: add a tactile band between major sections of a long showcase page.

## When not to use

- **Behind dense tables, charts, or long body copy**: moving dots compete with reading legibility; reserve it for headlines and a few actions.
- **Static decorative backgrounds**: a non-interactive pattern costs zero simulation frames.
- **Multiple instances on one screen**: keep to one reactive background field per view.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special

<DotGrid Height="420" Gap="22" Radius="150" Strength="16" Class="w-full">
    <div class="flex flex-col items-center gap-3 text-center">
        <text class="text-2xl font-semibold">Built to be poked at</text>
        <Button Variant="ButtonVariant.Primary">Get started</Button>
    </div>
</DotGrid>
```

### Programmatic C# usage and triggering ripples

Call `Ripple(Point)` in local coordinates to trigger a wave programmatically—for example, from the center of the surface when an action succeeds.

```csharp
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;

var grid = new DotGrid
{
    Height = 320f,
    Gap = 18.0,
    DotSize = 1.6,
    Radius = 200.0,
    Strength = 24.0,
    IsFadeEnabled = true,
    IsRippleEnabled = true,
    Class = "w-full",
    Child = new Text("Move pointer or click to ripple")
    {
        Class = "text-lg font-medium text-foreground",
    },
};

// Trigger a ripple from the center programmatically:
grid.Ripple(new Point(210f, 160f));
```

### Density, lens geometry, and colors

- **Density (`Gap` & `DotSize`)**: `Gap` sets center-to-center spacing (default 22 px, clamped ≥ 6 px); `DotSize` sets resting radius (default 1.4 px). Lower gaps raise dot count quadratically—use 26–32 px on full-width hero banners for lightweight rendering.
- **Lens (`Radius` & `Strength`)**: `Radius` (default 150 px) sets the reach of the lens; `Strength` (default 16 px) sets peak radial displacement at one-third of `Radius`. Avoid `Strength` much larger than `Gap` so neighboring dots do not cross over each other.
- **Edges & colors**: `IsFadeEnabled` (default `true`) applies an elliptical radial falloff so dots fade smoothly near borders; `DotColor` defaults to `BorderStrong` and `ActiveDotColor` defaults to theme `Accent`.

## Anatomy and states

1. **Dot canvas** (`DrawingSurface`): non-hit-testable (`pointer-events-none`, `aria-hidden="true"`) field rendering resting dots in pass 1 and glowing/growing dots in pass 2.
2. **Foreground overlay** (`Children` / `Child` / `Content`): centered above the canvas (`z-10`), retaining full pointer and keyboard interactivity.
3. **Root container**: listens with capture pointer handlers (`OnPointerMoveCapture`, `OnPointerDownCapture`) so buttons inside never block the lens or click ripples.

### Content guidelines

Keep foreground overlay content short and centered—a headline, one supporting line, and one or two buttons—so the reactive lattice has breathing room around it.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Underdamped dot springs**: each dot settles toward the combined lens + ripple offset on its own spring, creating a subtle elastic wake on quick sweeps.
- **Shockwave ripples**: clicks and taps spawn up to 6 overlapping rings traveling at 620 px/s and fading over 1.5 s (a seventh replaces the oldest). On touch screens, the lens activates only while a finger is pressed so page scrolling stays undisturbed.
- Honors `ArcThemeManager.MotionLevel`: **Full** pushes dots on springs and expands click ripples; **Reduced** keeps every dot stationary and only lights dots near the pointer without ripples; **Off** stops the frame loop and renders static resting dots. Zero per-frame DOM rebuilds occur.

## Accessibility and keyboard

- When `Label` is `null` or whitespace (default), the dot field acts purely as background decoration while `Children` keep their own semantics, focus order, and screen-reader roles.
- Providing a non-empty `Label` sets `role="group"` and `aria-label` on the outer container when the entire panel represents a named region.

## API reference

Public properties and methods on `DotGrid`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDotColor` | `Color?` | `null` | Lit dot color under the pointer lens and ripple crests; defaults to theme `Accent`. |
| `DotColor` | `Color?` | `null` | Resting dot color; defaults to `BorderStrong`. |
| `DotSize` | `double` | `1.4` | Resting dot radius in logical pixels. |
| `Gap` | `double` | `22` | Spacing between dot centers in logical pixels (clamped to at least 6). |
| `Height` | `float?` | `null` | Optional fixed height in logical pixels; `null` sizes via `MinHeight` and content. |
| `IsFadeEnabled` | `bool` | `true` | Smoothly fades dots toward container edges via an elliptical falloff mask. |
| `IsRippleEnabled` | `bool` | `true` | Radiates a 620 px/s shockwave ripple on click, tap, or `Ripple()`. |
| `Label` | `string?` | `null` | Optional accessible group name; when `null` or whitespace, the field is pure decoration. |
| `MaxWidth` | `float?` | `null` | Optional maximum width in logical pixels. |
| `MinHeight` | `float?` | `240` | Minimum height in logical pixels. |
| `Radius` | `double` | `150` | Reach radius of the pointer lens in logical pixels. |
| `Strength` | `double` | `16` | Peak radial displacement at one-third of `Radius` in logical pixels. |
| `Width` | `float?` | `null` | Optional fixed width in logical pixels; `null` fills available width. |
| `Child` | `Node?` | `null` | Single foreground overlay child rendered when `Children` is empty. |
| `Content` | `Node?` | `null` | Alias for `Child`. |
| `Children` | `NodeList?` | `null` | Foreground overlay children rendered above the dot field. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root container. |

Imperative method:

- `void Ripple(Point origin)`: emits a shockwave ripple from `origin` (local coordinates) when `IsRippleEnabled` is `true` and motion level is `Full`.

## Related

- [Gravity well](/arc/gravity-well): Orbital tile grid that bends and ripples around the pointer.
- [Ink fluid](/arc/ink-fluid): Soft watercolor/ink fluid simulation stirred by pointer motion.
- [Image trail](/arc/image-trail): Kinetic stack of preview frames trailing behind cursor movement.
- [Cursor trail draw](/arc/cursor-trail-draw): Interactive freehand sketching board with laser pointer and shape snapping.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/DotGrid.cs`
- NuGet package: `AwAUI.Arc.Special`
