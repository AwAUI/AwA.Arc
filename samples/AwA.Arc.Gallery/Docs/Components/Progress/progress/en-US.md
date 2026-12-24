---
title: "Progress"
summary: "Determinate and indeterminate linear progress track with semantic tone colors."
---

<Demo name="Preview" />

## When to use

`Progress` — Determinate and indeterminate linear progress track with semantic tone colors.

- Use when you need determinate and indeterminate linear progress track with semantic tone colors.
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

<Progress Label="Uploading 4 files" Value="64" Max="100" ShowLabel="true" />
```

## Examples

### Counted Value

Advance, complete, or toggle indeterminate mode interactively to see smooth fill transitions.

<Demo name="Counted Value" />

### Tones, Sizes & Indeterminate

Choose from Accent, Success, Warning, and Danger tones, three track heights, or Indeterminate shimmer.

<Demo name="Tones, Sizes & Indeterminate" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Checked / Indeterminate**: tracks toggled or mixed states with crisp visual transitions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Accessibility and keyboard

- **ARIA attributes**: `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Progress`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Indeterminate` | `bool` | `false` | Displays an animated shimmer bar when total duration is unknown. |
| `Label` | `string?` | `null` | Optional descriptive label displayed above the track. |
| `Max` | `double` | `100` | Maximum progress value (default 100). |
| `ShowLabel` | `bool` | `false` | When true, shows a header row with percentage readout (and Label if provided). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Track thickness preset (Small, Medium, Large). |
| `Tone` | `ProgressTone` | `ProgressTone.Accent` | Fill color tone: Accent, Success, Warning, or Danger. |
| `Value` | `double` | `0` | Current progress value between 0 and Max. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `ProgressTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Accent` | `0` |  |
| `Success` | `1` |  |
| `Warning` | `2` |  |
| `Danger` | `3` |  |

## Related

- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source

- `src/AwA.Arc.Primitives/Progress/Progress.cs`
- NuGet package: `AwAUI.Arc`
