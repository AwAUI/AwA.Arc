---
title: "Account health"
summary: "One customer account's health on a single card: a radial score gauge with health band and 12-week trend sparkline, renewal countdown, open tickets, usage meters, active risk flags, and toggleable recovery actions that project the score they win back."
---

<Demo name="Account health" />

## When to use

`AccountHealth` brings everything an account owner needs before a renewal or escalation onto one structured card. A top summary pairs a radial `Gauge` and a 12-week `Sparkline` with three operational tiles—renewal countdown, open ticket load, and recovery plan progress—while the lower sections display metric utilization bars, severity-coded risk flags, and interactive playbook checkboxes that dynamically project the recovered health score.

- **Renewal preparation**: Review the 12-week health trajectory, days left to renewal, urgent P1 tickets, and active risk flags in one place before stepping onto a customer call.
- **Weekly customer success reviews**: Inspect standardized account cards across an enterprise portfolio where every account surfaces usage limits, 30-day deltas, and risk severity consistently.
- **Save-plan simulation**: Toggle recommended recovery playbooks on or off to see how much projected score lift each action wins back and whether the account crosses from `At risk` or `Watch` back into `Healthy`.
- **Executive escalation briefs**: Pair ARR, tier metadata, and executive-sponsor risk flags with concrete owner-assigned actions and effort estimates.

## When not to use

- **Scanning dozens of accounts in a single list**: Use [Table](/arc/table) or [Data grid](/arc/data-grid) to compare and sort an entire book of business, then open `AccountHealth` for an individual customer.
- **Portfolio-wide SaaS KPIs and multi-metric trends**: Use [Metric explorer](/arc/metric-explorer) or [Metrics dashboard](/arc/metrics-dashboard) when tracking aggregate product metrics rather than a single customer's renewal health.
- **Multi-stage revenue or retention breakdowns**: Use [MRR waterfall](/arc/mrr-waterfall) or [Cohort retention](/arc/cohort-retention) to analyze aggregate expansion, churn, or cohort behavior across segments.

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

<AccountHealth AccountName="Copperleaf Hotels"
               Tier="Scale · Annual"
               Arr="96000"
               BaseScore="68"
               RenewalDate="Dec 14, 2026"
               DaysToRenewal="54"
               OpenTickets="2"
               UrgentTickets="0"
               WeeklyScores="@_scores"
               UsageMetrics="@_usage"
               Risks="@_risks"
               Actions="@_actions" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var card = new AccountHealth
{
    AccountName = "Copperleaf Hotels",
    Tier = "Scale · Annual",
    Arr = 96_000,
    BaseScore = 68,
    RenewalDate = "Dec 14, 2026",
    DaysToRenewal = 54,
    OpenTickets = 2,
    UrgentTickets = 0,
    WeeklyScores = [78, 76, 75, 73, 72, 70, 69, 68, 68, 67, 68, 68],
    UsageMetrics =
    [
        new AccountUsageMetric("Active Seats", 88, 100, "seats", 6.2),
        new AccountUsageMetric("API Requests", 4.1, 5.0, "M / mo", -3.4),
    ],
    Risks =
    [
        new AccountRiskFlag("onboarding-stall", "EMEA rollout delayed", "Only 2 of 6 regional properties completed SSO setup.", BlockStatusTone.Warning),
    ],
    Actions =
    [
        new AccountRecommendedAction("sso-session", "Run regional SSO pairing workshop", "SE · Maya Patel", 12, "1h"),
    ],
};
```

## Anatomy and states

### Score bands, gauge, and recovery projection

`AccountHealth` clamps `BaseScore` to `0–100`, sums `ProjectedLift` from every toggled action in `Actions`, and clamps the resulting `projectedScore` to `0–100`. Both the radial `Gauge` (`Size = 148f`, `StrokeWidth = 12f`) and the health band `Badge` update live:

| Projected score | Band label | Status tone | Gauge & badge color |
| --- | --- | --- | --- |
| `80 – 100` | `Healthy` | `BlockStatusTone.Success` | `--arc-success` |
| `60 – 79` | `Watch` | `BlockStatusTone.Warning` | `--arc-warning` |
| `0 – 59` | `At risk` | `BlockStatusTone.Danger` | `--arc-danger` |

When no recovery actions are selected, the trajectory readout reports the point change across `WeeklyScores` (`trend[^1] - trend[0]`); once one or more actions are toggled, the readout switches to show the lift from `BaseScore` (`from {BaseScore} (+{ProjectedLift} pts)`) and updates the `Recovery plan` tile.

### Utilization bars and risk flags

- **Usage by metric**: Each `AccountUsageMetric` computes `Used / Limit` (clamped `0–1`) and colors the progress bar `--arc-warning` when utilization reaches `85%` or higher, `--arc-danger` when `DeltaPercent < -5`, and `--arc-accent` otherwise.
- **Active risk flags**: Each `AccountRiskFlag` renders a severity indicator dot mapped from `BlockStatusTone` alongside its `Title` and `Detail`, paired with a header `Badge` showing the total flagged count.
- **Recommended recovery actions**: Each `AccountRecommendedAction` renders as a toggleable card button showing owner, estimated effort, and `+{ProjectedLift} pts` badge, with a `Select all` / `Clear plan` pill control in the section header.

### Composition and shell properties

`AccountHealth` supports standard AwA.Arc composition hooks: `Class` merges Tailwind/Arc utility classes onto the outer card shell, and `Rest` forwards unmatched HTML/ARIA attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Interactive action cards use `.arc-analytics-surface` transitions for border, background, and transform feedback when toggled.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates surface transitions and `Gauge` / `Sparkline` updates, **Reduced** simplifies transitions to `120ms` opacity fades with `transform: none`, and **Off** snaps immediately.

## Accessibility and keyboard

- Each recommended action card renders as a native `<button type="button">` with `aria-pressed="true"` or `"false"` and visible keyboard focus rings (`focus-visible:ring-2 focus-visible:ring-focus-ring`).
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces when individual actions are added or removed, as well as `Select all` and `Clear plan` bulk actions.
- Health bands, ticket urgency, and renewal urgency pair color with explicit text labels (`Healthy`, `Watch`, `At risk`, `{N} P1 urgent`, `{N}d left`).

## API reference

Public properties on `AccountHealth`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccountName` | `string` | `"Northwind Logistics"` | Customer account name displayed in the header bar. |
| `Tier` | `string` | `"Enterprise · Annual"` | Plan tier and billing cadence subtitle shown below `AccountName`. |
| `Arr` | `double` | `184000` | Annual recurring revenue formatted into the header ARR outline badge. |
| `BaseScore` | `int` | `64` | Baseline customer health score (`0–100`) before simulated recovery actions. |
| `RenewalDate` | `string` | `"Nov 18, 2026"` | Formatted contract renewal date displayed on the Renewal KPI tile. |
| `DaysToRenewal` | `int` | `42` | Days remaining until renewal; styled warning/negative below `30` days and positive above `60` days. |
| `OpenTickets` | `int` | `4` | Count of currently open support tickets displayed on the Open tickets tile. |
| `UrgentTickets` | `int` | `1` | Number of P1 urgent tickets highlighted inside the Open tickets tile. |
| `WeeklyScores` | `IReadOnlyList<double>` | `12 items` | Weekly health score history rendered in the 12-week `Sparkline` and point-delta readout. |
| `UsageMetrics` | `IReadOnlyList<AccountUsageMetric>` | `4 items` | Metric utilization bars showing current usage, plan limit, unit, and 30-day percent change. |
| `Risks` | `IReadOnlyList<AccountRiskFlag>` | `3 items` | Severity-coded customer risk signals listed in the Active risk flags panel. |
| `Actions` | `IReadOnlyList<AccountRecommendedAction>` | `4 items` | Toggleable recovery playbook items that add `ProjectedLift` to the displayed health score. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AccountRecommendedAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier tracked in the selected recovery plan set. |
| `Title` | `string` | `—` | Playbook action title displayed on the toggleable card. |
| `Owner` | `string` | `—` | Responsible team member or role (for example, `"CSM · Hannah Park"`). |
| `ProjectedLift` | `int` | `—` | Health score points added to `BaseScore` when this action is toggled on. |
| `Effort` | `string` | `—` | Estimated execution time or urgency (for example, `"1h"` or `"Today"`). |

### `AccountRiskFlag` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the risk flag record. |
| `Title` | `string` | `—` | Short risk summary headline shown next to the severity dot. |
| `Detail` | `string` | `—` | Supporting context explaining the risk signal and affected scope. |
| `Severity` | `BlockStatusTone` | `—` | Semantic tone controlling the risk indicator dot color. |

### `AccountUsageMetric` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Metric label (for example, `"Active Seats"` or `"API Requests"`). |
| `Used` | `double` | `—` | Current consumption quantity in the metric's unit. |
| `Limit` | `double` | `—` | Contracted quota or ceiling used to calculate utilization percentage. |
| `Unit` | `string` | `—` | Unit suffix rendered next to the used/limit ratio. |
| `DeltaPercent` | `double` | `—` | Signed 30-day usage change percentage; values below `-5` highlight the bar as danger. |

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Default neutral styling using muted border and secondary text tokens. |
| `Accent` | `1` | Highlighted informational state using the primary accent token. |
| `Success` | `2` | Healthy or positive state mapped to `--arc-success`. |
| `Warning` | `3` | Watch or caution state mapped to `--arc-warning`. |
| `Danger` | `4` | At-risk or critical state mapped to `--arc-danger`. |

## Related

- [KPI drilldown](/arc/kpi-drilldown): KPI cards with sparklines and period changes that expand into a trend chart, prior-period comparison, and dimension breakdown.
- [Metric explorer](/arc/metric-explorer): Selectable KPI cards paired with metric tabs, range presets, prior-period overlays, and a day scrubber.
- [Revenue explorer](/arc/revenue-explorer): Monthly recurring revenue broken into stacked New, Expansion, and Churn layers with prior-period benchmark.
- [MRR waterfall](/arc/mrr-waterfall): Recurring revenue bridge from starting to ending MRR with clickable floating bars and contributing account breakdown.
- [Cohort retention](/arc/cohort-retention): Cohort retention triangle heatmap and retention curves with segment filtering and cell cursor readout.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Analytics/AccountHealth.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
