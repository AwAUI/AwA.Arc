---
title: "Journey flow"
summary: "User journey Sankey flow from acquisition through activation to outcome: filter across All Users, Organic, Paid, and Enterprise segments, click any Sankey node or step chip, and inspect ranked incoming sources and outgoing next steps."
---

<Demo name="Journey flow" />

## When to use

`JourneyFlow` combines AwA.Arc's interactive `SankeyFlow` diagram with a segment switcher, three funnel summary KPIs, and a step-level flow inspector. Users can trace how acquisition channels (`Organic Search`, `Paid Ads`, `Partner Referral`) flow through activation (`Workspace Signup`, `Guided Demo`) into final outcomes (`Paid Plan`, `Free Tier`, `Dropped Off`), and click any node to inspect exact incoming and outgoing shares.

- **Multi-channel funnel attribution**: Compare how `All Users`, `Organic`, `Paid`, and `Enterprise` segments distribute volume across stages and convert to `Paid Plan`.
- **Step-by-step drop-off diagnostics**: Select `Workspace Signup` or `Guided Demo`—either directly on the `SankeyFlow` canvas or via the `Inspect step:` pill chips—to inspect upstream sources and downstream conversion/drop-off percentages side by side.
- **Interactive stakeholder walkthroughs**: Enable animated particle flow (`Particles = true` with `ShowParticleToggle = true`) inside the Sankey diagram to highlight relative traffic weight across ribbons.

## When not to use

- **Single-stage linear conversion percentages**: Use [Funnel chart](/arc/funnel-chart) when steps form a strict linear drop-off list without branching acquisition sources or multiple end outcomes.
- **Custom arbitrary node-link graphs**: Use [Sankey flow](/arc/sankey-flow) directly when you need custom columns, non-funnel topologies, or domain-specific node schemas without the KPI tiles and inspector panel.
- **Time-based retention after signup**: Use [Cohort retention](/arc/cohort-retention) when tracking how starting cohorts remain active month over month.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<JourneyFlow Title="Trial to paid conversion flow"
             Subtitle="Compare acquisition segments and click any step to inspect incoming and outgoing user share."
             Class="w-full" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var journey = new JourneyFlow
{
    Title = "Trial to paid conversion flow",
    Subtitle = "Compare acquisition segments and click any step to inspect incoming and outgoing user share.",
    Class = "w-full",
};
```

## Anatomy and states

### Segment switcher, Sankey diagram, and inspector panel

1. **Header bar**: Displays `Title`, `Subtitle`, and a `SegmentedControl` with four segment presets (`All Users`, `Organic`, `Paid`, `Enterprise`).
2. **Summary KPI strip**: Three `KpiTile` cards dynamically compute:
   - `Cohort volume`: Total root acquisition users entering column 0.
   - `Converted to paid`: Users reaching `paid-plan` along with end-to-end conversion percentage (marked positive at `>= 18%`).
   - `Selected step`: Currently inspected node label and total users touching that step (`Math.Max(inTotal, outTotal)`).
3. **Interactive `SankeyFlow` canvas**: Configured with three columns (`Acquisition`, `Activation`, `Outcome`), `Unit = "users"`, `Height = 270f`, `Particles = true`, `ShowParticleToggle = true`, and `OnNodeClick` wired to update `_selectedNodeId`.
4. **Step selector chips & two-column inspector**: Eight pill buttons mirror every Sankey node so users can switch focus by keyboard or click, updating the two-column inspector (`Incoming to <Step>` and `Outgoing from <Step>`) with sorted `ProgressBar` rows and percentage shares—or clear empty-state messages at entry and terminal stages.

### Composition and shell properties

`JourneyFlow` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-series-1`, `--arc-series-2`, `--arc-series-3`, `--arc-series-4`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- `SankeyFlow` renders live particle flow along ribbons (toggleable via `ShowParticleToggle`) and smoothly updates flow geometry when switching segments; inspector progress bars and pill chips follow `.arc-block-pill` transitions.
- Honors `ArcThemeManager.MotionLevel`: **Full** runs Sankey particle and layout transitions; **Reduced** limits CSS transitions to `120ms` fades; **Off** snaps immediately.

## Accessibility and keyboard

- Every step pill chip under `Inspect step:` is a native `<button type="button">` with `aria-pressed` and `focus-visible:ring-2 focus-visible:ring-focus-ring`, giving keyboard users full access to the same node inspection triggered by clicking inside `SankeyFlow`.
- The header `SegmentedControl` supports left/right arrow selection across all four user segments.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces segment switches and selected journey node changes.

## API reference

Public properties on `JourneyFlow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"User journey flow"` | Primary title displayed in the header bar. |
| `Subtitle` | `string` | `"Trace cohorts from acquisition through activation to revenue. Select any step to inspect incoming and outgoing flows."` | Secondary descriptive text displayed beneath the title. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Sankey flow](/arc/sankey-flow): Standalone multi-column Sankey diagram primitive supporting custom node/link schemas and particle toggles.
- [Funnel chart](/arc/funnel-chart): Linear stage-by-stage conversion funnel chart for single-path drop-off analysis.
- [Cohort retention](/arc/cohort-retention): Cohort heatmap and retention curves comparing monthly active retention across segments.
- [KPI drilldown](/arc/kpi-drilldown): Headline KPI cards that expand into trend charts and dimension breakdowns.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/JourneyFlow.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
