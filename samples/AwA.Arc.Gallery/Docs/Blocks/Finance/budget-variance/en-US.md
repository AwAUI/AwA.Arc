---
title: "Budget variance"
summary: "Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row."
---

<Demo name="Budget variance" />

## When to use

`BudgetVariance` — Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.

- Use when you need budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`BudgetVariance` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.
- Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row.
- Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Finance budget vs actual variance block (1:1 port of official `uiarc.dev/components/blocks/budget-variance`): Features aligned ratio bullet charts on one shared cross-period scale with 3 qualitative range bands, split foreground/danger over-budget bars, protruding 100% target ticks, compact signed variances, Month / Quarter / Year-to-date period switcher, top "Total operating spend" summary row, 7 departments with deterministic OKLCH owner avatars, smooth single-open accordion line items, keyboard navigation, responsive wide/narrow container layout, and a single retained DrawingSurface delivering 60Hz spring animations with zero per-frame VDOM rebuilds and zero idle timers.

## API reference

Public properties and callbacks on `BudgetVariance`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Currency` | `string` | `"$"` | Currency symbol prefix (default `"$"`). |
| `DefaultExpanded` | `string?` | `"engineering"` | Initial expanded department ID (single-open accordion). Defaults to `"engineering"`. |
| `DefaultPeriod` | `string?` | `null` | Initial reporting period ID. Falls back to the first item in Periods. |
| `Description` | `string?` | `null` | Optional subtitle override; when null, shows the active period's description. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Ranges` | `ValueTuple<double, double>` | `ValueTuple`2` | Controls the ranges setting. |
| `Title` | `string` | `"Budget vs actual"` | Block heading title. |
| `Departments` | `IReadOnlyList<BudgetDepartment>` | `7 items` | Departments and their nested budget line items. |
| `Periods` | `IReadOnlyList<BudgetPeriod>` | `3 items` | Selectable reporting periods rendered in the header segmented switch. |
| `OnDepartmentToggle` | `Action<string, bool>?` | `null` | Invoked when a department row expands or collapses (`(departmentId, isOpen)`). |
| `OnPeriodChange` | `Action<string>?` | `null` | Invoked when the active reporting period changes. |
| `OnPlanThreshold` | `double` | `0.005` | Absolute fractional variance below which a row is classified as on plan (default 0.005 = 0.5%). |
| `OnReady` | `Action<BudgetVariance>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer card root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePeriod` | `string` | `not extracted` | Read-only active period state exposed by the component. |
| `ExpandedDepartmentId` | `string?` | `not extracted` | Read-only expanded department id state exposed by the component. |
| `ScaleMax` | `double` | `not extracted` | Read-only scale max state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `BudgetDepartment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Owner` | `BudgetOwner` | `—` | Structured data supplied by the consuming application. |
| `Lines` | `IReadOnlyList<BudgetLineItem>` | `—` | Collection data supplied by the consuming application. |

### `BudgetLineItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Budget` | `IReadOnlyDictionary<string, double>` | `—` | Collection data supplied by the consuming application. |
| `Actual` | `IReadOnlyDictionary<string, double>` | `—` | Collection data supplied by the consuming application. |

### `BudgetOwner` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Avatar` | `string?` | `—` | Text data supplied by the consuming application. |

### `BudgetPeriod` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string` | `—` | Optional subtitle override; when null, shows the active period's description. |
| `Phrase` | `string` | `—` | Text data supplied by the consuming application. |

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Finance/BudgetVariance.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
