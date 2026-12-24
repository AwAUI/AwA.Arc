---
title: "Upgrade prompt"
summary: "Constant-height contextual upgrade card with a quota usage meter, rolling monthly/yearly price odometer, three plan unlocks, and async UpgradeHandler checkout."
---

<Demo name="Interactive Playground" />

## When to use

`UpgradePrompt` appears the moment a user hits a plan quota or feature limit in an AI product. Inside a fixed-height container (`max 440 px` wide) whose overlapping grid cell never shifts layout across states, it displays current consumption on a clipped `8 px` usage meter, a rolling tabular price odometer with a Monthly ↔ Yearly billing toggle and automatic savings badge, three concrete plan unlocks, and a calm **Maybe later** → `Reminder` fallback.

- **Blocked AI actions**: Anchor inside a dialog or popover (or inline in place of a blocked result) when credits, generations, or seats run out.
- **Single next-tier paywall**: Present one clear upgrade tier with both monthly and yearly billing cadences where annual savings reinforce conversion.
- **Respectful conversion nudges**: **Maybe later** transitions smoothly to a quiet `Reminder` showing when quotas reset and a **See Pro again** path back.

## When not to use

- **Side-by-side multi-tier plan comparison**: Use [Plan comparison](/arc/plan-comparison) instead; `UpgradePrompt` pitches exactly one next plan.
- **Prepaid credit top-ups without changing tiers**: Use [Credit topup](/arc/credit-topup).
- **Passive usage reporting on billing settings pages**: Use [Usage meter](/arc/usage-meter) or [Progress](/arc/progress).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and growth controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

When `Plan` is omitted, `UpgradePrompt` defaults to a curated Pro plan (`$24/mo` or `$19/mo` billed yearly, `2,000` AI credits). Assign `Plan` explicitly to `null` to render the `"No plan to offer"` empty state, or pass your own plan and usage values:

```xml
@using AwA.Arc.Special.Ai

<UpgradePrompt
    Used="480"
    Limit="500"
    Unit="AI credits"
    ResetsOn="Nov 1"
    Interval="UpgradePromptInterval.Yearly" />
```

### Programmatic C# usage

Pass an `UpgradePromptPlan` and wire `UpgradeHandler` to process the subscription upgrade asynchronously. Completing enters `UpgradePromptState.Success`, settles the meter to the new plan limit in `Success` green, and displays `Limits`; throwing enters `Error` with **Try again** in the reserved billing-note slot:

```csharp
using AwA.Arc.Special.Ai;

var prompt = new UpgradePrompt
{
    Used = 50,
    Limit = 50,
    Unit = "AI credits",
    ResetsOn = "Nov 1",
    Plan = new UpgradePromptPlan(
        Name: "Pro",
        MonthlyPrice: 20m,
        YearlyPrice: 16m,
        NewLimit: 2000,
        Features:
        [
            new("f-1", "2,000 AI credits every month", ArcIcons.Zap),
            new("f-2", "Frontier reasoning models", ArcIcons.Sparkles),
            new("f-3", "Priority execution queue", ArcIcons.Gauge),
        ],
        CurrencySymbol: "$",
        Limits:
        [
            new("AI credits", "2,000 / month"),
            new("Reasoning models", "Frontier"),
            new("Queue", "Priority"),
        ]),
    KeepSuccessOnContinue = true,
    UpgradeHandler = async (selection, ct) =>
    {
        await billingApi.UpgradeAsync(selection.Plan.Name, selection.Interval, ct);
    },
    OnUpgraded = selection => workspace.RefreshPlan(),
    OnDismiss = () => nudges.Snooze("upgrade"),
    OnContinue = () => dialog.CloseAndRetryBlockedAction(),
};
```

## Examples

### Async UpgradeHandler & Error Recovery

Toggle simulated payment failure to see a `Danger` `CircleAlert` message appear inside the reserved billing-note slot without shifting card height, keep **Try again** focusable, and complete cleanly on retry.

<Demo name="Async UpgradeHandler & Error Recovery" />

## Anatomy and states

1. **Header**: Retained `36 px` tinted badge with pop-swapped glyph (bolt in `Offer`, check in `Success`, clock in `Reminder`), `18/24 px` semibold title, and 2-line `14/20 px` description crossfading in place.
2. **Usage meter**: Clipped `8 px` pill bar animating on `FillSpring (0.5 s, bounce 0)` so rounded caps never stretch, paired with usage counts (`"480 / 500"`), status icon + label (`"20 AI credits left"` or `"Limit reached"`), and reset date or new plan limit.
3. **Price & billing toggle**: Rolling `PriceRoll` odometer (`0.28 s` spring) in tabular figures alongside a spring-gliding **Monthly / Yearly** toggle with automatic `"Save N%"` badge and a reserved billing-note / error slot underneath.
4. **Unlocks / Limits / Reminder body**: Overlapping grid cell crossfading between three `UpgradePromptFeature` rows (`Offer`), three `UpgradePromptLimit` rows (`Success`), and a quiet reset reminder (`Reminder`) so total card height never changes.
5. **Footer**: **Maybe later** + **Upgrade** (`Offer`), busy spinner (`Processing`), **Try again** (`Error`), **Continue** (`Success`), and **See Pro again** (`Reminder`).

### Lifecycle states

| State | Body & meter | Footer actions |
| --- | --- | --- |
| `Offer` | Current usage meter, rolling price + billing toggle, and 3 unlocks | **Maybe later**, **Upgrade to Pro** |
| `Processing` | Billing toggle disabled; billing note unchanged | **Maybe later** (disabled), **Upgrading…** with spinner |
| `Error` | Danger error message inside the reserved billing-note slot | **Maybe later**, **Try again** |
| `Success` | Meter settles to `Plan.NewLimit` in Success green; shows new `Limits` | **Continue** |
| `Reminder` | Calm reminder noting `ResetsOn` date | **See Pro again** |

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single `UIClock` loop with zero idle timers and zero per-frame DOM rebuilds, respecting `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Usage meter bar | `0.5 s` bounce-free spring fill (clipped translation so pill cap never stretches) | Jumps to value | Immediate |
| Price odometer | Per-digit vertical reel roll on a `0.28 s` bounce-free spring | Jumps to price | Immediate |
| Billing toggle pill | Gliding pill spring; `"Save N%"` badge acquires accent/success tint | Snaps to option | Immediate |
| Copy & panel swaps | `100 ms` exit, `160 ms` enter with `2 px` (text) or `4 px` (panels) rise | Opacity fade | Immediate |

## Accessibility and keyboard

- The usage meter exposes `role="progressbar"` with `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and spoken status; the price summary exposes a plain-text `aria-label` (e.g., `"$19 per month, $228 billed yearly"`) while hiding animated digit reels from screen readers.
- Inactive overlapping panels are marked `aria-hidden="true"` and `pointer-events: none`, and focus stays on the Upgrade button while `Processing` (`aria-busy="true"`).
- A polite live region (`role="status"`, `aria-live="polite"`) announces upgrading, simulated status, success, errors, and reminders.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between **Monthly** / **Yearly** toggle buttons, **Maybe later**, **Upgrade** / **Try again**, **Continue**, or **See Pro again**. |
| `Enter` / `Space` | Switches billing interval on the toggle or activates the focused footer action button. |

## Responsive and performance notes

- **Responsive breakpoint**: Card stretches fluidly up to `440 px`. Below `420 px` (`IsNarrow`, testable via `ContainerWidthOverride`), card padding steps down cleanly and the billing toggle wraps beneath the price odometer if both no longer fit side by side; single-line feature rows truncate with ellipsis while footer actions remain side by side.
- **Constant height & zero DOM rebuilds**: All five lifecycle states share a single CSS grid cell (`grid-column: 1; grid-row: 1`), preventing surrounding layout shifts while `DrawingSurface` engines drive every animation frame at `BuildCount == 1`.

## API reference

Public properties and callbacks on `UpgradePrompt`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ContainerWidthOverride` | `double?` | `null` | Optional explicit width (px) for testing the `< 420 px` narrow layout. |
| `Description` | `string?` | `null` | Overrides the two-line offer description; `null` formats from `Plan` and `ResetsOn`. |
| `Interval` | `UpgradePromptInterval` | `Yearly` | Active billing cadence (`Monthly` or `Yearly`) driving the toggle and price odometer. |
| `KeepSuccessOnContinue` | `bool` | `false` | When `true`, clicking **Continue** invokes `OnContinue` without resetting to `Offer`. |
| `Labels` | `UpgradePromptLabels` | `Default` | Localization table for titles, meter copy, prices, buttons, and announcements. |
| `Limit` | `double` | `500` | Current plan quota limit; reaching or exceeding it displays `LimitReached`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `Plan` | `UpgradePromptPlan?` | `Default Pro plan` | Offered plan with monthly/yearly prices, currency, unlocks, and new limits; set explicitly to `null` for empty state. |
| `ResetsOn` | `string` | `"Nov 1"` | Quota reset date string shown in descriptions and `Reminder` state. |
| `SimulatedDuration` | `TimeSpan` | `1100 ms` | Duration of built-in simulated upgrade when `UpgradeHandler` is `null`. |
| `Title` | `string?` | `null` | Overrides the offer headline; `null` computes from `Used` and `Limit`. |
| `Unit` | `string` | `"AI credits"` | Pluralized unit label (e.g. `"AI credits"`, `"seats"`, `"generations"`). |
| `Used` | `double` | `480` | Current consumed quota amount. |
| `OnContinue` | `Action?` | `null` | Invoked when **Continue** is clicked in `Success` state. |
| `OnDismiss` | `Action?` | `null` | Invoked when **Maybe later** transitions to `Reminder`. |
| `OnIntervalChanged` | `Action<UpgradePromptInterval>?` | `null` | Invoked when the user switches between `Monthly` and `Yearly`. |
| `OnReady` | `Action<UpgradePrompt>?` | `null` | Invoked once on mount with the live `UpgradePrompt` instance. |
| `OnUpgrade` | `Action<UpgradePromptPlan, UpgradePromptInterval>?` | `null` | Backward-compatible callback invoked when an upgrade starts. |
| `OnUpgradeFailed` | `Action<UpgradePromptSelection, Exception>?` | `null` | Invoked when `UpgradeHandler` throws an exception. |
| `OnUpgraded` | `Action<UpgradePromptSelection>?` | `null` | Invoked once the upgrade settles into `Success`. |
| `UpgradeHandler` | `Func<UpgradePromptSelection, CancellationToken, Task>?` | `null` | Async upgrade handler; throwing displays the error in the reserved billing-note slot with **Try again**. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `CurrentSelection` | `UpgradePromptSelection` | `—` | Read-only active plan, interval, charge amount, and ISO currency code. |
| `ErrorMessage` | `string?` | `null` | Read-only exception message while in `Error` state. |
| `IsEmpty` | `bool` | `false` | Read-only flag indicating `Plan` was explicitly set to `null`. |
| `IsNarrow` | `bool` | `false` | Read-only flag indicating `< 420 px` narrow layout mode. |
| `ShownPlan` | `UpgradePromptPlan` | `—` | Read-only resolved plan rendered on screen. |
| `State` | `UpgradePromptState` | `Offer` | Read-only current lifecycle state (`Offer`, `Processing`, `Error`, `Success`, `Reminder`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full `0.5 s` meter spring, `0.28 s` rolling price odometer, and `2/4 px` crossfades. |
| `Reduced` | `1` | Reduced motion: opacity fades without rolling reels or springs. |
| `Off` | `2` | Motion disabled: meter, price, and state panels snap immediately. |

### `UpgradePromptFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the unlocked feature item. |
| `Label` | `string` | `—` | Single-line feature benefit label shown in the `Offer` unlocks list. |
| `Mark` | `SvgDocument?` | `null` | Optional `24 × 24` stroked icon rendered inside the tinted square tile; `null` uses Check. |
| `MarkColor` | `Color?` | `null` | Optional explicit icon tint color. |

### `UpgradePromptInterval` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Monthly` | `0` | Billed monthly at `Plan.MonthlyPrice`. |
| `Yearly` | `1` | Billed annually (`Plan.YearlyPrice * 12`) with automatic savings badge. |

### `UpgradePromptLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `Func<string, string>` | `—` | Accessible region name formatted from `Plan.Name`. |
| `TitleAtLimit` | `Func<string, string, string>` | `—` | Offer headline when `Used >= Limit` given formatted limit and `Unit`. |
| `TitleBelowLimit` | `Func<string, string, string>` | `—` | Offer headline below limit given remaining allowance and `Unit`. |
| `Description` | `Func<string, string, string, string, string>` | `—` | Offer subtitle formatted from plan, new limit, `Unit`, and `ResetsOn`. |
| `EmptyTitle` | `string` | `"No plan to offer"` | Header title when `Plan` is explicitly `null`. |
| `EmptyUpgrade` | `string` | `"Upgrade"` | Disabled CTA label in the empty card state. |
| `SuccessTitle` | `Func<string, string>` | `—` | Header title once upgraded (`"You're on Pro"`). |
| `SuccessDescription` | `string` | `—` | Header subtitle shown in `Success` state. |
| `ReminderTitle` | `string` | `"No problem"` | Header title after clicking **Maybe later**. |
| `ReminderDescription` | `Func<string, string, string>` | `—` | Header subtitle in `Reminder` state from `Unit` and `ResetsOn`. |
| `MeterLabel` | `Func<string, string>` | `—` | Meter header label formatted from `Unit` (`"AI credits this month"`). |
| `MeterCount` | `Func<string, string, string>` | `—` | Formatted `Used / Limit` readout beside the meter label. |
| `MeterValue` | `Func<string, string, string, string>` | `—` | Accessible `aria-valuetext` string for the progress bar. |
| `LimitReached` | `string` | `"Limit reached"` | Status label under the meter when `Used >= Limit`. |
| `Left` | `Func<string, string, string>` | `—` | Status label under the meter when below limit (`"20 AI credits left"`). |
| `ResetsOn` | `Func<string, string>` | `—` | Right-side meter note showing the reset date. |
| `PlanLimit` | `Func<string, string>` | `—` | Right-side meter note after upgrading to `Plan`. |
| `PerMonth` | `string` | `"/ month"` | Period suffix beside the rolling price odometer. |
| `BilledYearly` | `Func<string, string>` | `—` | Billing note under yearly pricing (`"$228 billed yearly"`). |
| `BilledMonthly` | `string` | `"Billed monthly"` | Billing note under monthly pricing. |

### `UpgradePromptLimit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Resource limit label displayed in the `Success` limits list. |
| `Value` | `string` | `—` | Tabular new allowance value (e.g. `"2,000 / month"`). |
| `Mark` | `SvgDocument?` | `null` | Optional `24 × 24` stroked icon beside `Value`. |
| `MarkColor` | `Color?` | `null` | Optional explicit icon color override. |

### `UpgradePromptPlan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Tier display name (e.g. `"Pro"`, `"Team"`). |
| `MonthlyPrice` | `decimal` | `—` | Monthly rate per month. |
| `YearlyPrice` | `decimal` | `—` | Monthly-equivalent rate when billed annually. |
| `NewLimit` | `double` | `—` | New quota limit unlocked by upgrading to this plan. |
| `Features` | `IReadOnlyList<UpgradePromptFeature>` | `—` | Up to three concrete feature unlocks shown in `Offer`. |
| `CurrencySymbol` | `string` | `"$"` | Currency glyph prefix rendered on the odometer. |
| `Limits` | `IReadOnlyList<UpgradePromptLimit>?` | `null` | New limits listed in `Success` (auto-derived if `null`). |
| `Currency` | `string?` | `null` | Optional ISO currency code (e.g. `"USD"`). |
| `Limit` | `double` | `—` | Alias exposing `NewLimit`. |
| `EffectiveCurrency` | `string` | `"USD"` | Resolved ISO currency code derived from `Currency` or `CurrencySymbol`. |

### `UpgradePromptSelection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Plan` | `UpgradePromptPlan` | `—` | Selected `UpgradePromptPlan`. |
| `Interval` | `UpgradePromptInterval` | `—` | Active billing cadence (`Monthly` or `Yearly`). |
| `Amount` | `decimal` | `—` | Total charge amount for the selected cadence (for confirmation copy; compute authoritatively server-side). |
| `Currency` | `string` | `—` | Resolved ISO 4217 currency code. |

### `UpgradePromptState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Offer` | `0` | Initial offer presenting quota limit, price/interval toggle, unlocks, and Upgrade CTA. |
| `Processing` | `1` | Async upgrade in flight: Upgrade shows a spinner while toggle and Maybe later lock. |
| `Error` | `2` | `UpgradeHandler` failed: error message appears in the billing-note slot with **Try again**. |
| `Success` | `3` | Plan active: meter settles to `NewLimit` in Success green with new limits and **Continue**. |
| `Reminder` | `4` | Dismissed state after **Maybe later**, showing reset date and **See Pro again**. |

## Related

- [Trial banner](/arc/trial-banner): Persistent countdown banner, sidebar card, and header pill for active trials.
- [Billing toggle](/arc/billing-toggle): Standalone monthly/yearly billing cadence switch.
- [Billing price](/arc/billing-price): Animated price readout with period formatting.
- [Usage meter](/arc/usage-meter): Passive credit and quota consumption bar.
- [Plan comparison](/arc/plan-comparison): Multi-tier comparison matrix for pricing pages.

## Source

- `src/AwA.Arc.Special.Growth/Ai/UpgradePrompt.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
