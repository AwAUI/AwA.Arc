---
title: "Skeleton"
summary: "Shimmering loading placeholders in rectangle, circle and multi-line text shapes."
---

<Demo name="Into Content" />

## When to use

`Skeleton` — Shimmering loading placeholders in rectangle, circle and multi-line text shapes.

- Use when you need shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- **Short and long-running jobs**: communicate upload, import, build, or sync status with deterministic or indeterminate progress.
- **Multi-step workflows**: guide users through onboarding, checkout, or setup sequences with clear completion checkpoints.
- **Quotas and loading placeholders**: show plan usage thresholds or preserve layout geometry with skeletons while data loads.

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

## Examples

### Lines & Shapes

Built-in Rectangle, Circle, and multi-line Text presets cover avatars, thumbnails, and copy blocks.

<Demo name="Lines & Shapes" />

## Anatomy and states

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- When IsLoading is false and Children are provided, reveals content with blur-swap motion.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Skeleton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Height` | `string?` | `null` | Optional CSS height override (for example `"40px"`). |
| `IsLoading` | `bool` | `true` | Whether the skeleton placeholder is loading (default true). When false, reveals Children. |
| `Lines` | `int` | `1` | Number of text lines rendered when Shape is SkeletonShape.Text. |
| `Shape` | `SkeletonShape` | `Rectangle` | Preset geometry: Rectangle, Circle, or Text. |
| `Width` | `string?` | `null` | Optional CSS width override (for example `"120px"` or `"60%"`). |
| `Children` | `NodeList?` | `null` | Optional content revealed with blur-swap motion once IsLoading becomes false. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the placeholder root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SkeletonShape` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Rectangle` | `0` |  |
| `Circle` | `1` |  |
| `Text` | `2` |  |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source

- `src/AwA.Arc.Primitives/Progress/Skeleton.cs`
- NuGet package: `AwAUI.Arc`
