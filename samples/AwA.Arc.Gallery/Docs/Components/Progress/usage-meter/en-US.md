---
title: "Usage meter"
summary: "Quota bar that shifts automatically through normal, warning and danger thresholds."
---

<Demo name="Storage" />

## When to use

`UsageMeter` — Quota bar that shifts automatically through normal, warning and danger thresholds.

- Use when you need quota bar that shifts automatically through normal, warning and danger thresholds.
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

<UsageMeter Label="Cloud storage"
            Used="@(62L * 1024 * 1024 * 1024)"
            Total="@(100L * 1024 * 1024 * 1024)"
            FormatBytes="true" />
```

## Examples

### Threshold Tiers

Compare normal, warning (almost full), and danger (near limit) states side by side with unit and byte formatting.

<Demo name="Threshold Tiers" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `UsageMeter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DangerThreshold` | `double` | `0.9` | Utilization ratio (0..1) at or above which the bar turns danger-colored (default 0.9). |
| `FormatBytes` | `bool` | `false` | Formats Used and Total via ArcFormatting.Bytes (KB, MB, GB). |
| `Label` | `string?` | `null` | Resource name shown at the top-left of the meter. |
| `Total` | `double` | `100` | Total available capacity (default 100). |
| `Unit` | `string?` | `null` | Suffix appended when FormatBytes is false (e.g. "req", "min"). |
| `Used` | `double` | `0` | Current amount consumed. |
| `WarningThreshold` | `double` | `0.75` | Utilization ratio (0..1) at or above which the bar turns warning-colored (default 0.75). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Source

- `src/AwA.Arc.Primitives/Progress/UsageMeter.cs`
- NuGet package: `AwAUI.Arc`
