---
title: "Comparison table"
summary: "An us versus them table with a pinned header, a highlighted column and a stacked phone view."
---

<Demo name="Comparison table" />

## When to use

`ComparisonTable` renders an us-versus-them feature comparison matrix on a pricing, architecture, or alternatives page. It highlights the `AwA.Arc` column against `Legacy Kit` and `Hand-rolled` baselines, groups capabilities by category, and lets readers switch between a dense **Table** matrix and a **Stacked** card layout:

- **Product vs. alternatives pages.** Compare architectural guarantees (`NativeAOT & IL trimming compatible`, `Compile-time Tailwind CSS v4 tokens`), motion quality, and accessibility readiness side by side.
- **Category-filtered feature audits.** Automatically derives category filter pills (`All`, `Architecture`, `Craft & Motion`, `Accessibility`) from your `Rows` collection so buyers can isolate what matters most.
- **Desktop matrix to compact stacked cards.** Readers can toggle between **Table** and **Stacked** views in the header bar to inspect each capability in full-width cards on narrower screens.

## When not to use

- **Comparing your own pricing tiers.** Use [Plan comparison](/arc/plan-comparison) when contrasting Starter, Pro, and Enterprise plans of the same product.
- **Interactive seat or usage estimation.** Use [Pricing calculator](/arc/pricing-calculator) when numbers update dynamically with sliders or seat counts.
- **Large sortable datasets.** For dozens of columns or server-sorted records, use [Table](/arc/table) or [Data grid](/arc/data-grid).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and Marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl p-6">
    <ComparisonTable Heading="Why teams switch to AwA.Arc"
                     Subheading="Compare production readiness across architecture, motion, and accessibility."
                     Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class AlternativesPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new ComparisonTable
            {
                Heading = "Why teams standardize on AwA.Arc",
                Subheading = "Production guarantees compared across three implementation approaches.",
                Rows =
                [
                    new ComparisonRow("Architecture", "NativeAOT & IL trimming", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Partial, "Zero runtime reflection"),
                    new ComparisonRow("Craft & Motion", "Critically damped springs", ComparisonCellKind.Included, ComparisonCellKind.Partial, ComparisonCellKind.Missing),
                    new ComparisonRow("Accessibility", "ARIA roles & live announcer", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Missing),
                ],
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and view modes

- **Header bar**: Displays the `Table` icon, `Heading`, `Subheading`, and the **Table** / **Stacked** pill switcher.
- **Category filter strip**: Automatically extracts unique `Category` values from `Rows` (falling back to the built-in 7-row benchmark set when `Rows` is null or empty) and prefixes an `All` pill.
- **Table view**: A 12-column grid (`Capability`, `AwA.Arc`, `Legacy Kit`, `Hand-rolled`) with uppercase category section dividers, optional `Note` subtitles beneath each feature name, an accent-tinted `AwA.Arc` column, and semantic `Badge` cells (`Yes`, `Partial`, `No`).
- **Stacked view**: Renders a responsive 1–2 column grid (`grid-cols-1 md:grid-cols-2`) where each `ComparisonRow` becomes a card with a category `Badge` and three side-by-side comparison tiles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Pill selection transitions between **Table** / **Stacked** modes and category filters follow `ArcThemeManager.MotionLevel`: **Full** applies standard control transitions, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Meaning never depends on color alone: every cell pairs distinct icons (`Check`, `Minus`, `X`) with explicit text labels (`Yes`, `Partial`, `No`).
- Keyboard users can **Tab** across the **Table** / **Stacked** view toggles and every category filter pill, activating any option with **Enter** or **Space**.

## API reference

Public properties on `ComparisonTable`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `"Why teams switch to AwA.Arc"` | Primary heading displayed in the block header bar. |
| `Subheading` | `string` | `"Compare production readiness across architecture, motion, and accessibility."` | Secondary heading displayed beneath the primary heading. |
| `Rows` | `IReadOnlyList<ComparisonRow>?` | `null` | Custom comparison rows; when null or empty, renders the built-in 7-row benchmark set. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ComparisonCellKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Included` | `0` | Capability is fully supported out of the box (rendered with a `Check` icon and `Yes` badge). |
| `Partial` | `1` | Capability is partially supported or requires extra configuration (rendered with a `Minus` icon and `Partial` badge). |
| `Missing` | `2` | Capability is not provided (rendered with an `X` icon and `No` badge). |

### `ComparisonRow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Category` | `string` | `—` | Group heading used both for table section dividers and category filter pills. |
| `Feature` | `string` | `—` | Name of the capability or requirement being compared. |
| `Arc` | `ComparisonCellKind` | `—` | Support level for the highlighted `AwA.Arc` column. |
| `LegacyKit` | `ComparisonCellKind` | `—` | Support level for the `Legacy Kit` baseline column. |
| `HandRolled` | `ComparisonCellKind` | `—` | Support level for the `Hand-rolled` baseline column. |
| `Note` | `string?` | `null` | Optional explanatory subtitle rendered beneath `Feature` in Table mode. |

## Related

- [Scroll story](/arc/scroll-story): A story told as the page scrolls: steps of text pass a reading line while a pinned stage beside them changes its picture to the current step.
- [Spotlight grid](/arc/spotlight-grid): Feature cards lit by one soft light that follows the pointer or the keyboard focus across the grid, warming the faces and lighting the borders it passes.
- [Feature bento](/arc/feature-bento): A bento grid of features in cards of different sizes, each with a small live drawing that moves only while on screen.
- [Zoom into UI](/arc/zoom-into-ui): A scroll section that flies smoothly into a live product dashboard from the whole workspace down to a single data point, with captions and callouts at every zoom level.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Features/ComparisonTable.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
