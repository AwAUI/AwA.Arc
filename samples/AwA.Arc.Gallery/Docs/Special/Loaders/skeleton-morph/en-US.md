---
title: "Skeleton morph"
summary: "Loading placeholders that breathe in phase and stretch smoothly into real content block by block in reading order, while the enclosing card eases to its new height."
---

<Demo name="SkeletonMorph" />

## When to use

`SkeletonMorph` replaces the abrupt pop from gray placeholder boxes to loaded UI. Wrap each visible piece of your layout in a `MorphBlock`. While `IsLoading` is `true`, each block draws an exact size-matched skeleton—a circular avatar, a pill button, or one rounded bar per line of text—breathing together on one synchronized clock. When loading ends, blocks resolve in reading order (`Stagger`, `40 ms` default): each skeleton stretches on `ArcSpring.Smooth` from its placeholder box to the measured content box and fades out, while the mounted content sharpens out of a `4 px` blur underneath. The enclosing shell eases its height smoothly on the same spring and clips only while moving so card borders never jump and focus rings stay whole at rest.

- **Profile cards, feeds, and summary tiles that load within a few seconds**: the layout silhouette is steady from frame zero and settles without a flash.
- **Dashboards whose structure is known ahead of data**: cards preserve their positions while their insides resolve smoothly.
- **Surfaces where text length varies by a line or two**: the card eases cleanly to its new height instead of snapping.

## When not to use

- **Hundreds of repeating virtualized rows**: each `MorphBlock` measures and animates on resolve; use [Skeleton](/arc/skeleton) inside a virtualized list instead.
- **Long-running jobs taking many seconds**: show determinate progress with [Progress](/arc/progress) or [Dot matrix loader](/arc/dot-matrix-loader).
- **Unknown layouts before data arrives**: if the skeleton shape cannot match the loaded structure, use [Skeleton](/arc/skeleton) or [Empty state](/arc/empty-state).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Place your loaded layout inside `<SkeletonMorph>` (setting `Card="true"` or `Class="card"` for card chrome) and wrap each visible element in `<MorphBlock>`. Match `Lines` and `LineHeight` to your real typography and set `SkeletonWidth` near typical content width. Leave `IsLoading` as `null` for uncontrolled mode (with `DefaultLoading` and `ShowToggle`) or bind `IsLoading` directly to your async request flag.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<SkeletonMorph Card="true"
               IsLoading="@_isLoading"
               LoadingLabel="Loading profile"
               OnResolved="@HandleProfileResolved">
    <div class="flex flex-col gap-4">
        <div class="flex items-center gap-3">
            <MorphBlock IsCircle="true" SkeletonWidth="40">
                <Avatar DisplayName="@_name" />
            </MorphBlock>
            <MorphBlock SkeletonWidth="124" Lines="1" LineHeight="20">
                <span class="text-base font-medium leading-5">@_name</span>
            </MorphBlock>
        </div>
        <MorphBlock Lines="3" LineHeight="20">
            <p class="text-sm leading-5 text-secondary">@_bio</p>
        </MorphBlock>
    </div>
</SkeletonMorph>
```

### Programmatic C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var profileRegion = new SkeletonMorph
{
    Card = true,
    IsLoading = _isLoading.Value,
    LoadingLabel = "Loading profile",
    Stagger = TimeSpan.FromMilliseconds(40),
    OnResolved = () => Log("All profile blocks settled"),
    Content = new Div
    {
        Class = "flex flex-col gap-4",
        Children =
        [
            new MorphBlock
            {
                IsCircle = true,
                SkeletonWidth = 40,
                Content = new AwA.Arc.Avatar { DisplayName = _name },
            },
            new MorphBlock
            {
                Lines = 3,
                LineHeight = 20,
                Content = new Text(_bio) { Class = "text-sm leading-5 text-secondary" },
            },
        ],
    },
};
```

### Skeleton shapes and stagger order

- **Filled shapes (`Lines = 0`, default)**: set `SkeletonWidth` and `SkeletonHeight` in logical pixels with `SkeletonRadius` (`6 px` default). Set `IsCircle = true` for round avatars or pills (when `SkeletonHeight` is `NaN`, a circle uses `SkeletonWidth` as its diameter).
- **Text bars (`Lines > 0`)**: draws one pill bar per line centered in a `LineHeight` box (`20 px` default). Bars are `12 px` tall (`BarMaxHeight`, or `LineHeight - BarInset` for compact lines), and the final bar of multi-line text uses `LastLineRatio` (`0.62`, 62%).
- **Flexible widths**: omit `SkeletonWidth` (`double.NaN`) to fill available container width, or set `SkeletonWidthRatio` (e.g., `0.6`) for a proportional bar while still allowing full width once loaded.
- **Stagger**: `SkeletonMorph` walks the visual subtree in reading order (skipping nested `SkeletonMorph` regions) and resolves blocks `Stagger` apart (`40 ms` default, or `0` for simultaneous resolution).

### Anatomy and states

1. **Region (`SkeletonMorph`)**: manages `IsLoading`, synchronized pulse clock, shell height spring, and `OnResolved`.
2. **Shell**: wraps content, locking and easing `height` on `ArcSpring.Smooth` with `overflow: hidden` only while moving.
3. **Status region**: hidden `role="status"` / `aria-live="polite"` node announcing `LoadingLabel` while loading.
4. **Block (`MorphBlock`)**: holds unmounted/hidden content (`display: none`, `aria-hidden="true"`) while loading, then reveals it over a `DrawingSurface` placeholder that stretches and fades away.

| State | Region | Blocks |
| --- | --- | --- |
| Loading | `aria-busy="true"`, `data-loading="true"` | Skeletons render at target sizes, pulsing together; content is hidden |
| Resolving | `data-resolving="true"`, `IsResolving = true` | Blocks mount in reading order; placeholders stretch and fade while content sharpens |
| Loaded | `aria-busy="false"`, `data-resolving="false"` | Content only; `OnResolved` fires after the final block settles |
| Reloading | `data-loading="true"` again | All blocks snap back to skeletons in one frame while shell height eases |

### Best practices

- Put card styling (`Card = true` or `Class="card"`) on `SkeletonMorph` so the border tracks the eased shell height cleanly.
- Wrap every visible child inside `SkeletonMorph` in a `MorphBlock`; unwrapped elements pop in immediately before neighboring blocks resolve.
- Reload by setting `IsLoading` back to `true` (or calling `SetLoading(true)` in uncontrolled mode) without disabling the reload button so keyboard focus remains intact.

## Motion

- Synchronized breathing pulses all loading skeletons in phase between `1.0` and `PulseMinOpacity` (`0.55`) over `1.4 s` ease-in-out.
- On resolve, each block mounts at its staggered time, sharpens content out of `RevealBlur` (`4 px`) over `330 ms`, stretches the `DrawingSurface` skeleton to the measured content box on `ArcSpring.Smooth`, and fades the skeleton over `380 ms` after a `50 ms` hold.
- The shell height eases on `ArcSpring.Smooth` simultaneously and clears inline `height` and `overflow` overrides once settled.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevel`): **Full** runs synchronized pulse, staggered blur reveal, skeleton stretch, and shell height spring; **Reduced** keeps the opacity pulse while loading, skips stretch/blur, and crossfades all blocks simultaneously over `120 ms` with instant height; **Off** disables pulsing and resolves immediately.

## Accessibility and keyboard

- Region exposes `aria-busy="true"` while loading and updates a hidden `role="status"` / `aria-live="polite"` node with `LoadingLabel`, clearing both once loaded.
- While a `MorphBlock` is loading, its content container sets `display: none` and `aria-hidden="true"` so screen readers and `Tab` navigation never land on unloaded or half-loaded controls.
- Blocks resolve in DOM pre-order so keyboard focus order remains identical before and after loading.

## Responsive and performance notes

- Filling blocks (`SkeletonWidth = NaN`) track live container width automatically; `SkeletonWidthRatio` scales proportionally across breakpoints.
- All animations run via `DrawingSurfaceElement.InvalidatePaint()` and imperative `SetStyleOverride` with zero per-frame DOM rebuilds, stopping both pulse and shell timers once resolved or unmounted.

## API reference

### `SkeletonMorph` properties and callbacks

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsLoading` | `bool?` | `null` | Controlled loading flag; `null` uses internal state starting from `DefaultLoading`. |
| `DefaultLoading` | `bool` | `true` | Initial loading state when `IsLoading` is `null`. |
| `LoadingLabel` | `string` | `"Loading"` | Status text announced to assistive technologies while loading. |
| `Stagger` | `TimeSpan?` | `null` | Delay between consecutive blocks in reading order (`null` uses `StaggerMs`). |
| `StaggerMs` | `int` | `40` | Stagger interval in milliseconds when `Stagger` is `null`. |
| `ShowToggle` | `bool` | `true` | Displays the built-in toggle header in uncontrolled mode (`IsLoading == null`). |
| `Card` | `bool` | `false` | Applies Arc card chrome (`Surface` background, 1 px border, 26 px radius, 20 px padding). |
| `PulseMinOpacity` | `double` | `0.55` | Minimum opacity of the synchronized breathing pulse (`0.55..1.0`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional region-level motion override (most restrictive of theme and override applies). |
| `Content` | `Node?` | `null` | Single child content node (typically containing `MorphBlock` elements). |
| `Children` | `NodeList?` | `null` | Multiple child nodes (alternative to `Content`). |
| `OnResolved` | `Action?` | `null` | Invoked once every block finishes resolving after loading ends. |
| `OnLoadingChanged` | `Action<bool>?` | `null` | Invoked when uncontrolled loading state toggles via `SetLoading()` or header button. |
| `OnReady` | `Action<SkeletonMorph>?` | `null` | Invoked on mount with this region instance. |
| `Class` | `string?` | `null` | Additional CSS/Tailwind classes on the root (`card` token also enables card chrome). |
| `Style` | `string?` | `null` | Additional inline CSS styles on the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsResolving` | `bool` | `false` | Read-only flag: `true` from loading end until all blocks finish resolving. |

### `MorphBlock` properties and callbacks

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `SkeletonWidth` | `double` | `double.NaN` | Fixed skeleton width in pixels; `NaN` fills available container width. |
| `SkeletonWidthRatio` | `double` | `1.0` | Fraction of available width drawn by a filling skeleton (`0..1`). |
| `SkeletonHeight` | `double` | `double.NaN` | Fixed skeleton height in pixels; `NaN` computes from `Lines × LineHeight`, `SkeletonWidth` (circle), or `12`. |
| `SkeletonRadius` | `double` | `6.0` | Corner radius of filled shape skeletons in pixels. |
| `IsCircle` | `bool` | `false` | Renders a circular/pill skeleton whose corner radius is half its short side. |
| `Lines` | `int` | `0` | Number of text skeleton bars (`0` draws a solid shape; `>= 1` draws rounded text bars). |
| `LineHeight` | `double` | `20.0` | Line box height in pixels matching the loaded text's line height. |
| `RevealBlur` | `double` | `4.0` | Initial blur radius in pixels that resolving content sharpens out of. |
| `BarMaxHeight` | `double` | `12.0` | Maximum thickness of each text skeleton bar in pixels. |
| `BarInset` | `double` | `6.0` | Vertical inset subtracted from `LineHeight` on short lines. |
| `LastLineRatio` | `double` | `0.62` | Width ratio of the final line in multi-line text skeletons. |
| `Content` | `Node?` | `null` | Single child content node revealed upon resolution. |
| `Children` | `NodeList?` | `null` | Multiple child nodes revealed upon resolution. |
| `OnReady` | `Action<MorphBlock>?` | `null` | Invoked on mount with this block instance. |
| `Class` | `string?` | `null` | Additional CSS/Tailwind classes on the block container. |
| `Style` | `string?` | `null` | Additional inline CSS styles on the block container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the block root element. |
| `IsResolved` | `bool` | `false` | Read-only flag indicating whether this block's content is currently mounted. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Synchronized pulse, staggered blur reveal, smooth skeleton stretch, and height-easing card shell. |
| `Reduced` | `1` | Reduced motion: keeps skeleton pulse while loading, then crossfades all blocks together in 120 ms. |
| `Off` | `2` | Disables motion: static skeletons without pulsing and instant content swap. |

## Related

- [Skeleton](/arc/skeleton): Lightweight placeholder bars for virtualized lists or simple loading states.
- [Morph loader](/arc/morph-loader): Compact 16–32 px inline stroke loader that folds into a check or cross.
- [Empty state](/arc/empty-state): Helpful fallback view when loaded data is empty.
- [Progress](/arc/progress): Linear determinate bar for long-running loads.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/SkeletonMorph.cs`
- NuGet package: `AwAUI.Arc.Special`
