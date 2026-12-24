---
title: "Spend alert"
summary: "A budget with spending alerts: what was spent against the budget and the period's pace, a meter with a tick for every alert, an editor for the budget and the alerts, and a banner when spending crosses one."
---

<Demo name="Spend alert" />

## When to use

`SpendAlert` turns monthly budget monitoring into an interactive control panel inside a `BlockParts.Shell` card (`arc-block-spend-alert`). It pairs three live KPI tiles (**Current spend**, **Monthly budget**, **Projected cycle**) with a threshold-marked progress bar, a live budget `Slider` (`$500`–`$3,000`), an automatic warning `Alert` banner whenever current spend crosses an enabled rule, and an inline threshold editor to toggle, add, or remove `AlertRule` rows.

- **Cloud or API monthly budget guardrails**: let workspace owners adjust the monthly budget slider and watch threshold dollar equivalents, meter fill tone (`bg-accent`, `bg-warning`, `bg-danger`), and projected pace indicator (`"+18% pace"`) update live.
- **Multi-tier notification routing**: maintain distinct percentage thresholds (`50%` Email, `80%` Email + Slack, `100%` Email + Slack + Webhook) with individual enable/disable switches and `"Triggered"` warning badges.
- **Custom threshold creation**: let finance or ops admins type a whole percentage (`5%`–`100%`) and press `Enter` or click `"Add threshold"` to insert new alert ticks directly onto the meter, with inline validation for out-of-range or duplicate percentages.

## When not to use

- **Full metered usage breakdown with daily bar chart and per-meter overage**: use [Usage billing](/arc/usage-billing) when showing individual API/storage/bandwidth meters alongside daily spend.
- **Comparing budgets across multiple departments or cost centers**: use [Budget variance](/arc/budget-variance) instead of a single-budget alert card.
- **Time-series usage forecast curve across a billing cycle**: use [Usage forecast](/arc/usage-forecast).
- **One-off static status messages or transient notifications**: use [Alert](/arc/alert) or [Toast](/arc/toast) directly.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` example

```xml
@using AwA.Arc.Blocks

<SpendAlert Class="max-w-3xl mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var spendAlert = new SpendAlert
{
    Class = "max-w-3xl",
};
```

### Anatomy and interactive states

1. **Header bar (`BlockParts.HeaderBar`)**: renders `ArcIcons.Bell`, `"Monthly spend alert"`, subtitle `"Track metered usage against your monthly budget and trigger alerts"`, and a percentage `Badge` (`"{spendPct}% of budget"`, `BadgeVariant.Warning` when an enabled threshold is crossed, otherwise `BadgeVariant.Success`).
2. **KPI summary row (`grid-cols-1 sm:grid-cols-3`)**:
   - **Current spend**: formatted spend (`$820` default).
   - **Monthly budget**: current budget controlled by the slider (`$1,000` default).
   - **Projected cycle**: `spend * 1.18` with `"+18% pace"` delta colored `text-success` while within budget and `text-danger` when projected spend exceeds `budget`.
3. **Threshold meter & budget slider**:
   - `h-3` rounded pill track showing the fill bar (`bg-danger` at `>= 95%`, `bg-warning` when any enabled rule is crossed, otherwise `bg-accent`) plus vertical tick markers positioned at `Math.Clamp(r.Percent, 1, 99)%` for every enabled `AlertRule`.
   - `Slider` (`Min = 500`, `Max = 3000`, `Step = 100`, `ShowValue = true`) updates the monthly budget in real time.
4. **Crossed-threshold banner (`Alert`)**: automatically appears with `AlertTone.Warning` (`"Spend crossed your {Percent}% threshold"`) whenever `spendPct >= rule.Percent` for the highest enabled crossed rule.
5. **Alert thresholds editor & adder**: renders sorted `AlertRule` rows with an enable/disable `Switch` (`aria-label="Toggle {Percent}% alert"`), computed dollar threshold (`"{Percent}% ({amount})"`), delivery channel text, `"Triggered"` badge when active, and delete button (`ArcIcons.X`, `aria-label="Remove {Percent}% alert"`), followed by a numeric `Input` (`"Threshold % (5–100)"`, `OnSubmit` support) and `"Add threshold"` button. Entering a non-integer, a value outside `5`–`100`, or an already-configured percentage marks the input `Invalid` and displays an inline error (`"Enter a whole percentage between 5 and 100."` or `"An alert at {pct}% already exists."`), which clears on input edit.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- `SpendAlert` animates meter bar width changes through `.arc-block-bar` (`320ms var(--ease-arc-smooth)` in `arc-blocks.css`) and inherits `Slider` and `Switch` transitions according to `ArcThemeManager.MotionLevel`: **Full** animates meter fills and slider/switch movement; **Reduced** simplifies bar transitions to `120ms` opacity fades; **Off** snaps values immediately.

## Accessibility and keyboard

- **Live announcements**: `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces validation errors when adding a threshold (taking priority while an error is active) or `"Budget alert threshold crossed"` whenever current spend equals or exceeds an enabled alert threshold.
- **Redundant non-color indicators & labels**: threshold status is communicated via text badges (`"{spendPct}% of budget"`, `"Triggered"`), the warning `Alert` title/description, and computed dollar amounts rather than bar color alone, while each rule's `Switch` and remove button expose descriptive `aria-label` attributes.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the budget `Slider`, each rule's `Switch` and remove `Button`, the `"Threshold % (5–100)"` `Input`, and `"Add threshold"`; `ArrowLeft` / `ArrowRight` adjusts the focused `Slider` by `$100` steps, `Enter` submits the threshold `Input`, and `Space` / `Enter` toggles switches or triggers buttons.

## API reference

Public properties on `SpendAlert` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SpendAlert.AlertRule` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique rule identifier used for row keys, toggling, and deletion. |
| `Percent` | `int` | `—` | Budget percentage threshold (validated to whole numbers `5`–`100` when added via the inline editor). |
| `Channel` | `string` | `—` | Notification target summary displayed beside the threshold (for example `"Email + Slack"`). |
| `Enabled` | `bool` | `—` | Controls whether the rule renders a meter tick and participates in threshold evaluation. |

## Related

- [Usage billing](/arc/usage-billing): Metered billing cycle summary with daily spend `BarChart`, per-meter `UsageMeter` bars, and editable cap.
- [Billing overview](/arc/billing-overview): Subscription plan card, payment card editor, and downloadable invoice history.
- [Budget variance](/arc/budget-variance): Multi-department budget vs. actual variance comparison block.
- [Usage forecast](/arc/usage-forecast): Projected usage trend chart across a billing cycle.
- [Alert](/arc/alert): Inline alert banner primitive displayed when spending crosses an enabled rule.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SpendAlert.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
