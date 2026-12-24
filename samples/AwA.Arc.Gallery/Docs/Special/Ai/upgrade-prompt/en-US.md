---
title: "Upgrade prompt"
summary: "Contextual plan upgrade card unlocking higher AI quotas."
---

<Demo name="Interactive Playground" />

## When to use

`UpgradePrompt` — Contextual plan upgrade card unlocking higher AI quotas.

- Use when you need contextual plan upgrade card unlocking higher AI quotas.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Async UpgradeHandler & Error Recovery

Demonstrates a real async UpgradeHandler: toggle simulated payment failure to see the Danger CircleAlert message appear in the reserved billing-note slot without shifting card height, then retry cleanly.

<Demo name="Async UpgradeHandler & Error Recovery" />

## Anatomy and states

`UpgradePrompt` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Retained DrawingSurface usage quota meter with 8 px clipped pill bar animating on `FillSpring (0.5 s, bounce 0)` so the rounded end never stretches, settling to the new plan limit in `Success` green upon upgrade.
- Retained DrawingSurface rolling price odometer (`PriceRoll = Spring(0.28 s, bounce 0)`) with tabular numerals and per-digit vertical reel clip, paired with a bounce-free spring gliding Monthly ↔ Yearly billing toggle and automatic savings badge.
- Async UpgradeHandler with rotating `LoaderCircle` spinner, cancellation on unmount/reset, error recovery (`Try again`) in the reserved billing-note slot, deterministic UIClock simulation, Light/Dark OKLCH parity, and `Full`/`Reduced`/`Off` motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `img`, `list`, `listitem`, `progressbar`, `region`, `status`.
- **ARIA attributes**: `aria-busy`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Contextual SaaS quota-limit upgrade card engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers: Retained DrawingSurface header (36 px tinted badge with pop-swapped glyph, 18/24 semibold title, 2-line 14/20 description crossfading in place).

## API reference

Public properties and callbacks on `UpgradePrompt`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ContainerWidthOverride` | `double?` | `null` | Optional explicit width override (in px) for deterministic narrow-breakpoint testing (< 420 px). |
| `Description` | `string?` | `null` | Replaces the line under the offer's title. Null writes it from the plan and reset date. |
| `Interval` | `UpgradePromptInterval` | `Yearly` | Active billing cadence (Monthly or Yearly) driving the gliding pill and rolling price odometer. |
| `KeepSuccessOnContinue` | `bool` | `false` | When true, clicking Continue invokes OnContinue without resetting back to Offer. |
| `Labels` | `UpgradePromptLabels` | `Default` | Complete localization table for all copy, notes, buttons, and polite screen-reader announcements. |
| `Limit` | `double` | `500` | The current plan's limit (default 500). At or over it the meter reads Limit reached. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Plan` | `UpgradePromptPlan?` | `Default Pro plan` | Offered plan with monthly/yearly prices, currency, unlocks, and new limits. Set explicitly to null for the empty state. |
| `ResetsOn` | `string` | `"Nov 1"` | When the current limit resets ("Nov 1"). |
| `SimulatedDuration` | `TimeSpan` | `1100 ms` | Duration of the built-in simulated upgrade when UpgradeHandler is null. |
| `Title` | `string?` | `null` | Replaces the limit title of the offer. Null writes it from the usage. |
| `Unit` | `string` | `"AI credits"` | What is counted, plural ("AI credits", "seats", "generations"). |
| `Used` | `double` | `480` | How much of the limit is used (default 480). |
| `OnContinue` | `Action?` | `null` | Raised by Continue on the success state (resets to offer unless KeepSuccessOnContinue is true). |
| `OnDismiss` | `Action?` | `null` | Raised by Maybe later when entering Reminder. |
| `OnIntervalChanged` | `Action<UpgradePromptInterval>?` | `null` | Raised when the billing interval button is clicked. |
| `OnReady` | `Action<UpgradePrompt>?` | `null` | Optional callback invoked after mount with this instance (useful for imperative control & tests). |
| `OnUpgrade` | `Action<UpgradePromptPlan, UpgradePromptInterval>?` | `null` | Backward-compatible callback invoked when an upgrade starts. |
| `OnUpgradeFailed` | `Action<UpgradePromptSelection, Exception>?` | `null` | Raised when UpgradeHandler throws. |
| `OnUpgraded` | `Action<UpgradePromptSelection>?` | `null` | Raised once the upgrade succeeds, after entering Success. |
| `UpgradeHandler` | `Func<UpgradePromptSelection, CancellationToken, Task>?` | `null (simulated)` | Async upgrade handler; throwing displays the error in the reserved billing-note slot with Try again. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelection` | `UpgradePromptSelection` | `not extracted` | What Upgrade would start now: the plan, interval, today's charge, and ISO currency code. |
| `ErrorMessage` | `string?` | `not extracted` | Read-only error message state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `ShownPlan` | `UpgradePromptPlan` | `not extracted` | Read-only shown plan state exposed by the component. |
| `State` | `UpgradePromptState` | `not extracted` | Read-only state state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `UpgradePromptFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `UpgradePromptInterval` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Monthly` | `0` | Billed every month at the monthly price. |
| `Yearly` | `1` | Billed once a year at the yearly per-month price times twelve. |

### `UpgradePromptLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `Func<string, string>` | `—` | The accessible name of the card; the argument is the plan. |
| `TitleAtLimit` | `Func<string, string, string>` | `—` | The title at or over the limit; the arguments are the limit and the unit. |
| `TitleBelowLimit` | `Func<string, string, string>` | `—` | The title below the limit; the arguments are what is left and the unit. |
| `Description` | `Func<string, string, string, string, string>` | `—` | The line under the title in the offer; the arguments are the plan, its limit, the unit and the reset date. |
| `EmptyTitle` | `string` | `—` | The title of the empty card (no plan to offer). |
| `EmptyUpgrade` | `string` | `—` | The disabled Upgrade button of the empty card. |
| `SuccessTitle` | `Func<string, string>` | `—` | The title once the upgrade succeeded; the argument is the plan. |
| `SuccessDescription` | `string` | `—` | The line under the success title. |
| `ReminderTitle` | `string` | `—` | The title of the reminder after Maybe later. |
| `ReminderDescription` | `Func<string, string, string>` | `—` | The line under the reminder title; the arguments are the unit and the reset date. |
| `MeterLabel` | `Func<string, string>` | `—` | The label over the usage meter; the argument is the unit ("AI credits"). |
| `MeterCount` | `Func<string, string, string>` | `—` | The counts beside the meter label; the arguments are the used amount and the limit. |
| `MeterValue` | `Func<string, string, string, string>` | `—` | The meter's accessible value; the arguments are the used amount, the limit and the unit. |
| `LimitReached` | `string` | `—` | The meter status at or over the limit. |
| `Left` | `Func<string, string, string>` | `—` | The meter status below the limit; the arguments are what is left and the unit. |
| `ResetsOn` | `Func<string, string>` | `—` | The meter note at the limit; the argument is the reset date. |
| `PlanLimit` | `Func<string, string>` | `—` | The meter note after the upgrade; the argument is the plan. |
| `PerMonth` | `string` | `—` | The period after the rolling price. |
| `BilledYearly` | `Func<string, string>` | `—` | The note under a yearly price; the argument is the yearly charge ("$192"). |
| `BilledMonthly` | `string` | `—` | The note under a monthly price. |

### `UpgradePromptLimit` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `UpgradePromptPlan` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `MonthlyPrice` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `YearlyPrice` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `NewLimit` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Features` | `IReadOnlyList<UpgradePromptFeature>` | `—` | Collection data supplied by the consuming application. |
| `CurrencySymbol` | `string` | `—` | Text data supplied by the consuming application. |
| `Limits` | `IReadOnlyList<UpgradePromptLimit>?` | `—` | Collection data supplied by the consuming application. |
| `Currency` | `string?` | `—` | Text data supplied by the consuming application. |
| `Limit` | `double` | `—` | Numeric value supplied by the consuming application. |
| `EffectiveCurrency` | `string` | `—` | Text data supplied by the consuming application. |

### `UpgradePromptSelection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Plan` | `UpgradePromptPlan` | `—` | Structured data supplied by the consuming application. |
| `Interval` | `UpgradePromptInterval` | `—` | Structured data supplied by the consuming application. |
| `Amount` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `Currency` | `string` | `—` | Text data supplied by the consuming application. |

### `UpgradePromptState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Offer` | `0` | The offer: the limit, the price with the billing toggle, the unlocks, Maybe later and Upgrade. |
| `Processing` | `1` | The upgrade is running: Upgrade shows a spinner and stays focusable; the toggle and Maybe later are off. |
| `Error` | `2` | The upgrade failed: the message shows under the price and Upgrade reads Try again. |
| `Success` | `3` | The plan is active: the meter settles to the new limit and the new limits are listed with Continue. |
| `Reminder` | `4` | After Maybe later: a calm reminder of when the limit resets, with See Pro again. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/UpgradePrompt.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
