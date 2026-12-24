---
title: "Budget variance"
summary: "Budget against actual spend by department as bullet charts on one shared scale, with signed variances, a period switch that springs every bar, budget lines that open in place and a total row."
---

<Demo name="Budget variance" />

## When to use

`BudgetVariance` answers one financial question at a glance: which departments spent more than planned, which spent less, and by how much. Every row renders an aligned bullet chart on a single shared cross-period ratio scale (`ScaleMax`) so 100% budget target ticks line up vertically down the entire table and overruns stand out immediately:

- **Month-end and quarterly budget reviews.** Compare planned vs. actual operating spend across departments (`Engineering`, `Sales`, `Marketing`, `Customer success`, `Product and design`, `Finance and legal`, `People`), then expand any department row to inspect its nested budget line items.
- **Controller and finance leadership dashboards.** Switch between `Month`, `Quarter`, and `Year to date` via the header `SegmentedControl`; every bar, over-budget danger segment, and tabular figure springs smoothly to the new reporting window.
- **Tolerance-based spend tracking.** Highlight rows within `OnPlanThreshold` (`0.5%` by default) as neutral `"on plan"`, favorable savings in green (`under`), and overruns past the target tick in red (`over`), backed by three qualitative range bands (`Ranges`).

## When not to use

- **Explaining sequential bridge movements from start MRR to end MRR.** Use [MRR waterfall](/arc/mrr-waterfall) when stepping through positive and negative contributors to a single total.
- **Multi-period time-series trends.** `BudgetVariance` compares one reporting window at a time; use [Line chart](/arc/line-chart) or [Bar chart](/arc/bar-chart) for historical curves across many months.
- **Revenue targets where higher is favorable.** Figures are evaluated as expenses (under budget is favorable, over budget is unfavorable).
- **Dozens of sortable cost centers.** When column sorting, multi-filter queries, or export workflows matter more than visual alignment, use [Table](/arc/table) or [Data grid](/arc/data-grid).

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and Analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-6xl p-6">
    <BudgetVariance Title="Operating budget vs actual"
                    Currency="$"
                    DefaultPeriod="month"
                    DefaultExpanded="engineering"
                    OnPlanThreshold="0.005"
                    Class="shadow-resting" />
</div>
```

### C#

```csharp
using System.Collections.Generic;
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class FinanceVarianceView : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-6xl p-6",
        Children =
        [
            new BudgetVariance
            {
                Title = "Budget vs actual",
                Currency = "$",
                DefaultPeriod = "quarter",
                DefaultExpanded = "eng",
                Ranges = (0.90, 1.10),
                OnPlanThreshold = 0.005,
                Periods =
                [
                    new BudgetPeriod("month", "Month", "September 2026", "in September"),
                    new BudgetPeriod("quarter", "Quarter", "Q3 2026, July to September", "in the third quarter"),
                ],
                Departments =
                [
                    new BudgetDepartment(
                        "eng",
                        "Engineering",
                        new BudgetOwner("Nathan Cole"),
                        [
                            new BudgetLineItem(
                                "cloud",
                                "Cloud infrastructure",
                                new Dictionary<string, double> { ["month"] = 182_000, ["quarter"] = 546_000 },
                                new Dictionary<string, double> { ["month"] = 216_600, ["quarter"] = 631_500 }),
                            new BudgetLineItem(
                                "tools",
                                "Software and tools",
                                new Dictionary<string, double> { ["month"] = 48_000, ["quarter"] = 144_000 },
                                new Dictionary<string, double> { ["month"] = 50_880, ["quarter"] = 150_240 }),
                        ]),
                ],
                OnPeriodChange = periodId => System.Console.WriteLine($"Period: {periodId}"),
                OnDepartmentToggle = (deptId, isOpen) => System.Console.WriteLine($"{deptId}: {isOpen}"),
            },
        ],
    };
}
```

### Anatomy and bullet chart semantics

`BudgetVariance` renders its entire chart table on a single retained `DrawingSurface` with cached `TextLayout` instances and zero per-frame VDOM rebuilds:

- **Header**: Displays `Title`, the active period's `Description` (or custom `Description` override), and a `SegmentedControl` (`PeriodSwitchLeaf`) when `Periods` has more than one entry.
- **Axis & column header**: Renders `0%`, `50%`, and `100%` tick labels aligned above the shared ratio scale, paired with `Department`, `Actual`, `Budget`, and `Variance` column labels in wide mode (`>= 720 px`).
- **Total summary row**: Sums all department budgets and actuals for `"Total operating spend"` with the department count subtitle and a thin hairline divider below.
- **Department rows & single-open accordion**: Each department renders a deterministic OKLCH initials avatar, department and owner names, a bullet chart, compact tabular amounts (`$1.35M`, `$240.0k`), signed variance (`+2.4% over`, `−4.1% under`, `0.2% on plan`), and a rotating chevron. Expanding a department collapses any previously open department and reveals its `BudgetLineItem` rows.
- **Qualitative bands & over-budget split**: Three translucent background bands (`0` to `Ranges.Lower`, `Ranges.Lower` to `Ranges.Upper`, and beyond `Ranges.Upper`) sit behind the actual spend bar, while any spend past the protruding `100%` budget target tick renders in danger color. A wrapping legend at the bottom explains every swatch.

### Responsive layout and programmatic control

- **Wide (`>= 720 px`)**: Displays the 6-column aligned table (`Department`, bullet chart, `Actual`, `Budget`, `Variance`, chevron).
- **Stacked (`< 720 px`)**: Stacks department name, `"Actual of Budget"` summary, and variance above the full-width bullet chart so bars never squeeze; below `528 px` (`CompactBreakpoint`), side padding tightens from `12 px` to `8 px`, and below `420 px` the legend wraps onto two lines.
- Call `SetPeriod(periodId)` or `ToggleDepartment(departmentId)` programmatically, or use `BudgetVariance.FormatCompactMoney` and `BudgetVariance.FormatVarianceShare` to match the component's exact formatting elsewhere.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root card (`max-w-[1100px]`), and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Runs a 60Hz `DrawingSurface` animation loop driven by `ArcMotionPresets.Smooth` springs whenever periods change, departments expand, or rows hover/focus, and cleanly stops the timer when settled.
- Closing an expanded department uses a fast 200 ms ease-out cubic collapse while opening springs smoothly without VDOM churn; every transition can be interrupted mid-flight.
- Honors `ArcThemeManager.MotionLevel` (and optional per-instance `MotionLevel` override): **Full** runs spring physics on bars, numbers, colors, and accordion height, while **Reduced** and **Off** snap targets immediately.

## Accessibility and keyboard

- The `DrawingSurface` carries `Role.Region`, `TabIndex = 0`, and `AriaLabel = Title`, drawing a keyboard-only focus ring (`BlockFocusModality`) around the active department row.
- Switching periods or toggling a department updates a polite live-region `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) with full sentence summaries (`"Showing Q3 2026, July to September. Total operating spend: ..."` or `"Expanded Engineering budget lines."`).
- Variances never rely on color alone: amounts include explicit `+` or Unicode minus (`−`) signs and shares end with `"over"`, `"under"`, or `"on plan"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves focus between the header period `SegmentedControl` and the department `DrawingSurface`. |
| `ArrowDown` | Moves keyboard focus to the next department row. |
| `ArrowUp` | Moves keyboard focus to the previous department row. |
| `Home` | Jumps keyboard focus to the first department row. |
| `End` | Jumps keyboard focus to the last department row. |
| `Enter` / `Space` | Expands or collapses the currently focused department row. |

## API reference

Public properties and read-only state on `BudgetVariance`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Currency` | `string` | `"$"` | Currency symbol prefix prepended to formatted amounts. |
| `DefaultExpanded` | `string?` | `"engineering"` | Initial expanded department ID (single-open accordion). |
| `DefaultPeriod` | `string?` | `null` | Initial reporting period ID; falls back to the first item in `Periods`. |
| `Description` | `string?` | `null` | Optional subtitle override; when null, shows the active period's `Description`. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override for testing or local control. |
| `Ranges` | `(double Lower, double Upper)` | `(0.9, 1.1)` | Qualitative band boundaries as fractions of budget (`0.9` and `1.1`). |
| `Title` | `string` | `"Budget vs actual"` | Block heading title displayed in the header bar. |
| `Departments` | `IReadOnlyList<BudgetDepartment>` | `7 items` | Departments and their nested budget line items. |
| `Periods` | `IReadOnlyList<BudgetPeriod>` | `3 items` | Selectable reporting periods rendered in the header segmented switch. |
| `OnDepartmentToggle` | `Action<string, bool>?` | `null` | Invoked when a department row expands or collapses (`(departmentId, isOpen)`). |
| `OnPeriodChange` | `Action<string>?` | `null` | Invoked when the active reporting period changes. |
| `OnPlanThreshold` | `double` | `0.005` | Absolute fractional variance below which a row is classified as on plan (`0.005` = `0.5%`). |
| `OnReady` | `Action<BudgetVariance>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer card root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePeriod` | `string` | `read-only` | Currently active reporting period ID. |
| `ExpandedDepartmentId` | `string?` | `read-only` | Currently expanded department ID, or `null` if all departments are collapsed. |
| `ScaleMax` | `double` | `read-only` | Shared upper ratio bound computed across all line items and reporting periods. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and smooth animated transitions. |
| `Reduced` | `1` | Reduced motion: avoids spatial spring travel and snaps animated bars immediately. |
| `Off` | `2` | Disables all animations and transitions so every update snaps instantaneously. |

### `BudgetVarianceTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Plan` | `0` | Variance falls within `OnPlanThreshold` and renders in neutral secondary text. |
| `Over` | `1` | Actual spend exceeds budget beyond `OnPlanThreshold` and renders in danger color. |
| `Under` | `2` | Actual spend is below budget beyond `OnPlanThreshold` and renders in success color. |

### `BudgetDepartment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the department row. |
| `Name` | `string` | `—` | Department display name shown in the row and focus summaries. |
| `Owner` | `BudgetOwner` | `—` | Department owner metadata used for the name subtitle and initials avatar. |
| `Lines` | `IReadOnlyList<BudgetLineItem>` | `—` | Nested budget line items summed for the department total and shown when expanded. |

### `BudgetLineItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the nested budget line item. |
| `Name` | `string` | `—` | Display name of the expense line (for example `Cloud infrastructure`). |
| `Budget` | `IReadOnlyDictionary<string, double>` | `—` | Planned budget amounts keyed by `BudgetPeriod.Id`. |
| `Actual` | `IReadOnlyDictionary<string, double>` | `—` | Actual spend amounts keyed by `BudgetPeriod.Id`. |

### `BudgetOwner` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Full name of the department owner used for display and deterministic avatar hue/initials. |
| `Avatar` | `string?` | `null` | Optional avatar URL or identifier override. |

### `BudgetPeriod` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Period identifier matched against `BudgetLineItem.Budget` and `Actual` keys. |
| `Label` | `string` | `—` | Short label rendered in the header `SegmentedControl` (for example `Month`). |
| `Description` | `string` | `—` | Period subtitle shown beneath the block title when `BudgetVariance.Description` is null. |
| `Phrase` | `string` | `—` | Natural-language period phrase used in screen-reader live announcements. |

## Related

- [Market terminal](/arc/market-terminal): Live trading and financial telemetry workspace block.
- [MRR waterfall](/arc/mrr-waterfall): Monthly recurring revenue bridge breakdown from starting to ending MRR.
- [Segmented control](/arc/segmented-control): Period switcher control used in the header.
- [Progress](/arc/progress): Single-bar progress indicator against a target value.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Finance/BudgetVariance.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
