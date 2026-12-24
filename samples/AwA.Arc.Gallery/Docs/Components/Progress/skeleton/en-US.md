---
title: "Skeleton"
summary: "Shimmering surface placeholders in rectangle, circle, and multi-line text shapes with blur-swap reveal when loaded."
---

<Demo name="Into Content" />

## When to use

`Skeleton` reserves the visual footprint of a block of content—avatars, headings, multi-line text paragraphs, or media cards—while its data loads asynchronously. Because the placeholder matches the target layout proportions, real content swaps in without shifting surrounding rows or jumping the scroll position.

- **Profile headers and account cards**: pair a `SkeletonShape.Circle` (`Width="44px"`) beside two `SkeletonShape.Text` blocks while user details load.
- **Activity feeds and comment threads**: stack several avatar-and-lines groups to preview feed structure without implying an exact record count.
- **Order summaries and dashboard cards**: hold fixed heights for invoice totals, charts, or KPI cards while secondary queries finish.
- **In-place loading-to-loaded transitions**: wrap your loaded `Children` inside `<Skeleton IsLoading="@_loading">` so setting `IsLoading = false` reveals the live content with smooth blur-swap motion.

## When not to use

- **Work with measurable progress**: use [Progress](/arc/progress) or [Progress ring](/arc/progress-ring) when you can report exact completion percentages (such as file uploads or batch imports).
- **Loaded states with zero records**: use [Empty state](/arc/empty-state) once loading completes and there is no data to render.
- **Inline AI thinking or single-line status text**: use [Text shimmer](/arc/text-shimmer) for short active phrases such as `"Summarizing invoice..."` rather than geometric block placeholders.
- **Morphing between specific wireframe shapes**: use [Skeleton morph](/arc/skeleton-morph) when transitioning continuously between distinct layout templates.
- **Single button busy state**: disable or show a spinner directly on [Button](/arc/button) rather than replacing a form action with a skeleton block.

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

<div class="flex flex-col gap-4 rounded-panel border border-border bg-surface p-5">
    <div class="flex items-center gap-3">
        <Skeleton Shape="@SkeletonShape.Circle" Width="44px" />
        <div class="flex flex-1 flex-col gap-2">
            <Skeleton Shape="@SkeletonShape.Text" Width="45%" />
            <Skeleton Shape="@SkeletonShape.Text" Width="30%" Height="10px" />
        </div>
    </div>
    <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var cardBody = new Skeleton
{
    Shape = SkeletonShape.Text,
    Lines = 3,
    IsLoading = isLoading,
    Children =
    [
        new Text(loadedSummary) { Class = "text-sm leading-relaxed text-foreground" },
    ],
};
```

### Lines & Shapes

Built-in `SkeletonShape.Rectangle` (`rounded-control h-12 w-full`), `SkeletonShape.Circle` (`rounded-pill size-10 shrink-0`), and `SkeletonShape.Text` (`rounded-pill h-3.5 w-full`) presets cover avatars, thumbnails, banners, and multi-line copy blocks. When `Shape` is `SkeletonShape.Text` and `Lines > 1`, the final line automatically shortens to `w-3/4` (`75%`) for natural paragraph rhythm.

<Demo name="Lines & Shapes" />

### Anatomy and states

1. **Placeholder shapes**: rendered on `bg-surface-muted` (`--arc-surface-muted`). For `SkeletonShape.Circle`, setting only `Width` or only `Height` automatically mirrors both dimensions so the circle stays symmetric.
2. **Sheen overlay (`arc-skeleton-sheen`)**: a subtle linear-gradient sweep (`pointer-events-none absolute inset-0`) tuned separately for Light and Dark appearances (`0.48` vs `0.09` peak white alpha).
3. **Loaded reveal (`IsLoading == false`)**: when `IsLoading` flips to `false` and `Children` are provided, `Skeleton` renders `Children` wrapped in `animate-arc-blur-swap` (when motion is enabled); when `Children` is empty, it collapses to an empty `Fragment`.

### Best practices

- **Match loaded dimensions**: configure `Lines`, `Width`, and `Height` to approximate the real content height so swapping `IsLoading` to `false` causes minimal layout shift.
- **Keep `Skeleton` scoped per independent region**: give slow widgets their own `Skeleton` wrappers instead of blocking fast sections of the page.
- **Always handle load failures**: if a fetch fails, set `IsLoading = false` and render an error [Alert](/arc/alert) or retry control in `Children` rather than leaving placeholders spinning forever.

## Motion

- **Compositor sheen sweep**: while `IsLoading` is `true` and `ArcThemeManager.MotionLevel != ArcMotionLevel.Off`, each placeholder row attaches `ArcAmbientMotion` (`ArcAmbientEffect.SkeletonWave`) so the highlight wave sweeps smoothly on the compositor.
- **Blur-swap content reveal**: when `IsLoading` transitions to `false` with `Children`, the `animate-arc-blur-swap` animation gently reveals the real content; under `ArcMotionLevel.Off`, sheen overlays are omitted and content swaps immediately.

## Accessibility and keyboard

- **Decorative hiding**: every placeholder block and sheen overlay carries `aria-hidden="true"` so screen readers skip decorative loading rectangles.
- **Announcing busy regions**: wrap loading regions in a container with `aria-busy="true"` or pair with a polite `role="status"` message when assistive technology needs to announce that a section is fetching data.
- **Focus preservation**: `Skeleton` is non-focusable and never steals focus when placeholders clear and real `Children` mount.

## API reference

Public properties on `Skeleton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Shape` | `SkeletonShape` | `SkeletonShape.Rectangle` | Preset placeholder geometry: `Rectangle`, `Circle`, or `Text`. |
| `Width` | `string?` | `null` | Optional CSS width override (for example `"120px"` or `"60%"`). Mirrors to height on `Circle` if height is omitted. |
| `Height` | `string?` | `null` | Optional CSS height override (for example `"40px"`). Mirrors to width on `Circle` if width is omitted. |
| `Lines` | `int` | `1` | Number of stacked lines rendered when `Shape` is `SkeletonShape.Text`; the last line narrows to `75%` (`w-3/4`). |
| `IsLoading` | `bool` | `true` | Shows placeholder shapes when `true`; reveals `Children` (or nothing if empty) when `false`. |
| `Children` | `NodeList?` | `null` | Content revealed with blur-swap motion once `IsLoading` becomes `false`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SkeletonShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rectangle` | `0` | Rounded rectangular block (`rounded-control h-12 w-full`) for cards, media, and inputs. |
| `Circle` | `1` | Circular placeholder (`rounded-pill size-10 shrink-0`) for avatars and status icons. |
| `Text` | `2` | Pill-rounded text line (`rounded-pill h-3.5 w-full`), supporting multi-line stacks via `Lines`. |

## Related

- [Skeleton morph](/arc/skeleton-morph): Smoothly morphs between skeleton wireframes and loaded layout structures.
- [Progress](/arc/progress): Determinate and indeterminate linear progress track when work completion is measurable.
- [Progress ring](/arc/progress-ring): Circular spinner and determinate progress indicator.
- [Text shimmer](/arc/text-shimmer): Shimmering inline status text for active processing or AI thinking states.
- [Empty state](/arc/empty-state): Guidance block shown once loading completes with zero results.
- [Avatar](/arc/avatar): Loaded user or workspace identity element that pairs with `SkeletonShape.Circle`.

## Source

- `src/AwA.Arc.Primitives/Progress/Skeleton.cs`
- NuGet package: `AwAUI.Arc`
