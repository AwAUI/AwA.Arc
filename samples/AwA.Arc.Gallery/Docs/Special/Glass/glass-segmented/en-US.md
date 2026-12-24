---
title: "Glass segmented"
summary: "Frosted-glass segmented switcher with an independently springing liquid selection lens, press swell, and pointer drag scrubbing."
---

<Demo name="GlassSegmented" />

## When to use

`GlassSegmented` switches between two to five closely related views or modes along a frosted-glass pill track that blurs whatever sits behind it (`DrawBackdrop`) with a 1px directional specular rim and pointer sheen. The active option sits inside a brighter refractive lens whose leading and trailing edges run on independent springs (`LeadSpring` and `TrailSpring`), stretching smoothly toward its destination and drawing together as it lands. Pressing the active segment swells the lens; dragging past `DragSlop` (`4 px`) scrubs cleanly across variable-width segments and commits the nearest enabled segment on release.

- **Time-range switchers over charts or maps**: Day, Week, Month, Year.
- **View mode toggles on media headers**: Photos vs. Albums, Grid vs. List vs. Board.
- **Appearance or speed selectors on glass toolbars**: Light, Dark, Screen, or `0.5×`–`2×` playback controls.

## When not to use

- **Plain opaque pages**: when there is no colorful or textured backdrop to blur, use [Segmented control](/arc/segmented-control).
- **More than five options or long labels**: use [Tabs](/arc/tabs) or [Select](/arc/select) so options never crowd or wrap.
- **Single binary toggle**: use [Switch](/arc/switch) for simple on/off settings.
- **Top-level mobile app navigation**: use [Glass tab bar](/arc/glass-tab-bar) for primary app-shell destinations.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special surfaces controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<GlassSegmented Label="Time range"
                DefaultSelectedIndex="1"
                Segments="@timeSegments"
                OnSelect="HandleRangeChanged" />
```

### C#

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var segments = new[]
{
    new GlassSegment { Value = "light", Label = "Light", Icon = ArcIcons.Sun },
    new GlassSegment { Value = "dark", Label = "Dark", Icon = ArcIcons.Moon },
    new GlassSegment { Value = "auto", Label = "Auto", Icon = ArcIcons.SunMoon, IsEnabled = false },
    new GlassSegment { Value = "screen", Label = "Screen", Icon = ArcIcons.Monitor },
};

var segmented = new GlassSegmented
{
    Label = "Appearance mode",
    DefaultSelectedIndex = 0,
    Segments = segments,
    OnSelect = (index, seg) => Console.WriteLine($"Selected {index}: {seg.Value}"),
};
```

### Segments, icons, and convenience items

Supply `Segments` (`IReadOnlyList<GlassSegment>`) when you need distinct `Value` identifiers, `Icon` SVGs (`ArcIcons`), or per-segment `IsEnabled = false` states—disabled segments are skipped by both keyboard arrows and drag release snapping. For text-only options, pass `Items` (`IReadOnlyList<string>`). Use `SelectedIndex` for controlled state or `DefaultSelectedIndex` for uncontrolled selection.

### Optical fallback modes

- **Frosted (default)**: blurs the underlying layer with `BlurRadius` (`22` px) and adds directional specular light and pointer sheen (`IsFrosted == true`).
- **NoBackdrop (`NoBackdrop = true`)**: disables compositor blur and paints a higher-opacity translucent fallback tint so background colors show through sharp.
- **ReduceTransparency (`ReduceTransparency = true`)**: renders an opaque track and opaque selection lens with plain 1px borders and no blur or sheen (`IsSolid == true`).

### Best practices

- Keep segment labels to one short word of roughly similar length.
- Include icons on every segment or on none so vertical alignment stays balanced.
- Position the track over calmer regions of the backdrop so high-frequency details underneath do not compete with label legibility.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-pill`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- **Dual-edge stretching lens**: The leading edge springs faster (`LeadSpring`) than the trailing edge (`TrailSpring`), causing the selection lens to stretch toward the target segment and settle cleanly to its width with zero per-frame DOM rebuilds.
- **Press swell & drag scrubbing**: Pressing the active segment swells the lens outward by `LensSwell` (`2 px` per side); dragging past `DragSlop` (`4 px`) scrubs continuously across variable-width segments.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel` — **Full** plays dual-spring lens stretching, press swell, and pointer sheen; **Reduced** crossfades the lens at the new segment without stretching or swell; **Off** snaps immediately.

## Accessibility and keyboard

- The track exposes `aria-label` (from `Label`) and `aria-disabled`, while each segment button exposes `role="tab"`, `aria-selected`, `aria-disabled`, and roving `TabIndex` (`0` on the active segment, `-1` on others).
- Arrow keys and `Home`/`End` wrap around and automatically skip disabled segments (`IsEnabled = false`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves keyboard focus into the active segment or out of the control. |
| `ArrowRight` / `ArrowDown` | Selects and focuses the next enabled segment (wrapping around). |
| `ArrowLeft` / `ArrowUp` | Selects and focuses the previous enabled segment (wrapping around). |
| `Home` / `End` | Selects the first or last enabled segment. |

## API reference

Public properties and callbacks on `GlassSegmented`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Segments` | `IReadOnlyList<GlassSegment>?` | `null` | Explicit segment definitions (`Value`, `Label`, `Icon`, `IsEnabled`); defaults to `Day / Week / Month / Year` when null. |
| `Items` | `IReadOnlyList<string>?` | `null` | Convenience string items used when `Segments` is not supplied. |
| `SelectedIndex` | `int?` | `null` | Controlled selected segment index; animates smoothly when changed externally. |
| `DefaultSelectedIndex` | `int` | `0` | Initial selected segment index when uncontrolled. |
| `Label` | `string` | `"Glass segmented control"` | Accessible name (`aria-label`) for the segmented track. |
| `Disabled` | `bool` | `false` | Disables the entire control (dims to `0.5` opacity and blocks interaction). |
| `LensSwell` | `double` | `2` | Outward swell on all sides in px while the active lens is pressed or dragged. |
| `BlurRadius` | `double` | `22` | Compositor backdrop blur radius in px. |
| `SheenIntensity` | `double` | `1` | Strength of pointer sheen and localized rim glow (`0..1`). |
| `NoBackdrop` | `bool` | `false` | Disables backdrop blur and renders a higher-opacity translucent fallback tint. |
| `ReduceTransparency` | `bool` | `false` | Renders an opaque track and lens with plain 1px borders and no blur or sheen. |
| `OnSelect` | `Action<int, GlassSegment>?` | `null` | Invoked when an enabled segment is selected via click, drag release, or keyboard. |
| `ActiveSelectedIndex` | `int` | `0` | Read-only active selected segment index. |
| `UnderLensIndex` | `int` | `0` | Read-only segment index currently under the selection lens during drag or selection. |
| `IsDragging` / `IsFrosted` / `IsSolid` | `bool` | `—` | Read-only drag state and optical rendering mode indicators. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root track element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GlassSegment` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Stable programmatic value associated with the segment. |
| `Label` | `string` | `""` | Visible text label and accessible tab name. |
| `Icon` | `SvgDocument?` | `null` | Optional vector icon displayed alongside `Label` (such as `ArcIcons.Sun`). |
| `IsEnabled` | `bool` | `true` | Whether this segment can be selected by pointer, drag, or keyboard. |

## Related

- [Segmented control](/arc/segmented-control): Standard segmented switcher for plain opaque surfaces.
- [Glass tab bar](/arc/glass-tab-bar): Floating frosted-glass bottom navigation bar with draggable lens.
- [Glass card](/arc/glass-card): Frosted-glass content card with 1px specular rim and pointer tilt.
- [Glass menu](/arc/glass-menu): Frosted-glass command menu with spring-gliding highlight pill.
- [Tabs](/arc/tabs): Full-featured tab navigation for more than five views or longer labels.

## Source

- `src/AwA.Arc.Special.Surfaces/Glass/GlassSegmented.cs`
- NuGet package: `AwAUI.Arc.Special`
