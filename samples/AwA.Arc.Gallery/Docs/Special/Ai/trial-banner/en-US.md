---
title: "Trial banner"
summary: "Trial status banner, sidebar card, or header pill with a countdown ring, loss summary, snooze menu, and async AddPaymentHandler checkout."
---

<Demo name="Interactive Playground" />

## When to use

`TrialBanner` communicates how many days remain in a workspace's free trial, what features will be lost when the trial expires, and a one-click path to add a payment method. A critically damped countdown ring (`0.24 s`, zero bounce) tracks remaining days across `Banner`, `Card`, and `Pill` variants, shifting smoothly through `Active`, `Warning` (last `WarnAt` days), `Expired` (lock icon), and `Upgraded` (success check) stages.

- **SaaS workspace trial nudges**: Keep a calm, always-accessible upgrade callout at the top of an app shell (`Banner`) or bottom of a sidebar (`Card`).
- **Highlighting expiring value**: Pair `LossSummary` or `Features` (`TrialFeature` list) with `WarnAt` so teams understand what locks on expiry.
- **Dense header status**: Collapse or mount directly as a `30 px` `Pill` capsule that opens the full feature card inside a popover on click.

## When not to use

- **Hard feature paywall blocking an action**: Use [Upgrade prompt](/arc/upgrade-prompt) or [Dialog](/arc/dialog) instead.
- **Generic product announcements or notices**: Use [Alert](/arc/alert) or [Toast](/arc/toast).
- **Credit, token, or seat allowance tracking**: Use [Usage meter](/arc/usage-meter) or [Context window](/arc/context-window).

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

Pass `Plan`, `Workspace`, `DaysLeft` (or `EndsAt`), `TrialDays`, `WarnAt`, and `LossSummary` directly in `.awaui` markup:

```xml
@using AwA.Arc.Special.Ai

<TrialBanner
    Variant="TrialBannerVariant.Banner"
    Plan="Pro"
    Workspace="Northwind"
    DaysLeft="4"
    TrialDays="14"
    WarnAt="5"
    LossSummary="SAML SSO and 14 seats"
    IsSnoozable="true"
    IsDismissible="true" />
```

### Programmatic C# usage

Wire `AddPaymentHandler` to open your billing checkout flow; returning transitions the banner to `TrialStatus.Upgraded`, while throwing enters `Failed` with an inline **Try again** recovery path:

```csharp
using AwA.Arc.Special.Ai;

var banner = new TrialBanner
{
    Variant = TrialBannerVariant.Card,
    Plan = "Pro",
    Workspace = "Northwind",
    DaysLeft = trial.DaysLeft,
    EndsAt = trial.EndsAt,
    TrialDays = 14,
    WarnAt = 5,
    AddPaymentHandler = async ct =>
    {
        await billingService.AddPaymentMethodAsync(ct);
    },
    OnComparePlans = () => navigation.GoTo("/pricing"),
    OnSnoozed = args => preferences.SetSnoozeUntil(args.Until),
    OnDismiss = () => preferences.DismissTrialBanner(),
    OnUpgraded = () => workspaceStore.RefreshSubscription(),
};
```

## Examples

### Four Lifecycle Stages

Inspect all four trial phases side by side: `Active` uses Accent, `Warning` (within `WarnAt` days) shifts to `WarningSubtle` and names the end day, `Expired` (`DaysLeft <= 0`) replaces the ring with a lock icon and pauses trial features, and `Upgraded` fills the ring in `Success` green with a check mark and **Manage billing**.

<Demo name="Four Lifecycle Stages" />

### Async Checkout & Error Recovery

Wire `AddPaymentHandler` to drive real billing checkout. While running, the button displays a spinner and `"Opening checkout…"`; returning completes the upgrade, while throwing surfaces an error message with **Try again** and a polite live-region announcement.

<Demo name="Async Checkout & Error Recovery" />

### Pill Variant & Popover Card

Render a compact `30 px` header capsule (`TrialBannerVariant.Pill`) containing an `18 px` countdown ring; clicking opens the `300 px` feature card inside an anchored popover directly below.

<Demo name="Pill Variant & Popover Card" />

## Anatomy and states

1. **Countdown ring**: `32 px` (`Banner`), `44 px` (`Card`), or `18 px` (`Pill`) retained `DrawingSurface` ring showing `DaysLeft / TrialDays` (or Lock when `Expired`, Check when `Upgraded`).
2. **Copy & feature list**: Crossfading title and detail lines (`Banner`), or header subtitle + `TrialFeature` rows (`Card` / `Pill` popover) whose icons adapt to Lock on expiry and Success Check on upgrade.
3. **Actions & tools**: **Compare plans** (`OnComparePlans`) and **Add payment method** / **Manage billing** / **Try again** primary button, plus **Snooze** (`Tomorrow`, `3 days`, `Until warning`) and **Dismiss** icon buttons (`IsSnoozable`, `IsDismissible`).
4. **Collapse behavior**: Dismissing or snoozing folds `Banner` or `Card` into the header `Pill` (`CollapseTo.Pill`) or hides it completely (`CollapseTo.None`).

### Days, dates, and `TimeProvider`

When `DaysLeft` is set, it takes precedence over `EndsAt` so the banner mirrors your billing provider verbatim (`<= 0` enters `Expired`). Leaving `DaysLeft` as `null` while setting `EndsAt` computes local calendar days dynamically using `TimeProvider` (call `NotifyMidnight()` at local midnight if needed). Setting both `DaysLeft` and `EndsAt` to `null` (when not upgraded) renders `"No trial in progress"` with an empty ring and no actions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single `UIClock` loop with zero idle timers and zero per-frame DOM rebuilds, respecting `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Countdown ring arc & tone | `0.24 s` critically damped arc spring; `160 ms` tone color transition | Immediate | Immediate |
| Copy & center glyph swap | `100 ms` fade-out, `160 ms` fade-in + `2 px` rise | Immediate swap | Immediate |
| Dismiss / snooze / reopen | `0.33 s` bounce-free surface morph between Banner/Card and Pill | Immediate swap | Immediate |
| Primary CTA & Pill width | Smooth width spring to measured label bounds | Immediate resize | Immediate |

## Accessibility and keyboard

- The banner and card expose `role="region"` named by `Labels.Region(Plan)` (e.g. `"Pro trial"`), while decorative rings are kept out of the tab order and remaining days are always spoken in text.
- The snooze dropdown exposes `role="menu"` and `role="menuitem"` options, and the primary checkout button sets `aria-busy="true"` while `AddPaymentHandler` runs.
- Status never relies on color alone: `Warning` names the end day in copy, `Expired` shows a lock glyph, and `Upgraded` shows a check glyph.
- A polite live region (`role="status"`, `aria-live="polite"`) announces billing results, snooze dates, dismissals, and simulated actions.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across **Compare plans**, **Add payment method** / **Manage billing**, **Snooze**, **Dismiss**, or the collapsed **Pill** trigger. |
| `Enter` / `Space` | Activates the focused action, opens the Snooze menu, or toggles the Pill popover card. |
| `ArrowUp` / `ArrowDown` | Navigates options inside the open Snooze menu. |
| `Escape` | Closes the open Snooze menu or Pill popover card. |

## Responsive and performance notes

- **Responsive breakpoints**: `Banner` watches its own width (`CompactWidthOverride` for deterministic testing). Below `600 px` (`CompactBelow`), action buttons wrap cleanly below the copy aligned to its left edge and reserve space for two-line details without vertical jump. `Card` caps at `340 px` wide and `Pill` maintains a `30 px` height at all widths.
- **Zero idle timers**: When settled or unmounted, no clock loops run; only active checkout simulations or temporary `NoteDuration` messages schedule timed completion.

## API reference

Public properties and callbacks on `TrialBanner`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CollapseTo` | `TrialBannerCollapse` | `Pill` | Behavior after dismissing or snoozing: fold into `Pill` or render nothing (`None`). |
| `CompactWidthOverride` | `double?` | `null` | Optional explicit width (px) for testing the `< 600 px` compact banner layout. |
| `DaysLeft` | `int?` | `4` | Whole days remaining (`<= 0` shows `Expired`); `null` calculates from `EndsAt`. |
| `EndsAt` | `DateTimeOffset?` | `null` | Trial expiration timestamp used for date copy and day calculation when `DaysLeft` is `null`. |
| `IsCollapsed` | `bool` | `false` | Initial collapsed state after a dismiss or snooze. |
| `IsDismissible` | `bool` | `true` | Shows the Dismiss button on Banner and Card faces. |
| `IsSnoozable` | `bool` | `true` | Shows the Snooze menu button on Banner and Card faces. |
| `IsUpgraded` | `bool` | `false` | Initial upgraded state indicating a payment method is already on file. |
| `Labels` | `TrialBannerLabels` | `Default` | Localization table for copy, dates, snooze options, and live announcements. |
| `LossSummary` | `string` | `""` | Concise loss summary appended to the banner detail line (e.g. `"SAML SSO and 14 seats"`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `NoteDuration` | `TimeSpan` | `2400 ms` | Duration before simulated Compare plans / Manage billing notes auto-clear. |
| `Plan` | `string` | `"Pro"` | Plan name being trialed (shown in copy and accessible region name). |
| `SimulatedBillingDuration` | `TimeSpan` | `900 ms` | Simulated checkout duration when `AddPaymentHandler` is `null`. |
| `TimeProvider` | `TimeProvider` | `TimeProvider.System` | Clock used to compute local calendar days from `EndsAt` and snooze dates. |
| `TrialDays` | `int` | `14` | Total trial length in days used as the denominator for the countdown ring. |
| `Variant` | `TrialBannerVariant` | `Card` | Visual presentation face (`Banner`, `Card`, or `Pill`). |
| `WarnAt` | `int` | `5` | Remaining-day threshold at which the banner switches to `Warning` tone. |
| `Workspace` | `string` | `"Arc Studio"` | Workspace name referenced in `Expired` and `Upgraded` copy. |
| `Features` | `IReadOnlyList<TrialFeature>?` | `DefaultFeatures` | Feature rows listed in `Card` and `Pill` popover faces. |
| `AddPaymentHandler` | `Func<CancellationToken, Task>?` | `null` | Async checkout handler; return to enter `Upgraded`, throw to show error + Try again. |
| `OnAddPayment` | `Action?` | `null` | Invoked when the user triggers **Add payment method**. |
| `OnComparePlans` | `Action?` | `null` | Invoked when **Compare plans** is clicked; `null` displays a brief simulated note. |
| `OnDismiss` | `Action?` | `null` | Invoked when the user dismisses the banner. |
| `OnManageBilling` | `Action?` | `null` | Invoked when **Manage billing** is clicked in `Upgraded` state. |
| `OnReady` | `Action<TrialBanner>?` | `null` | Invoked once on mount with the live `TrialBanner` instance. |
| `OnSnoozeDays` | `Action<int>?` | `null` | Invoked with the chosen snooze duration in days (`1`, `3`, or days until warning). |
| `OnSnoozed` | `Action<TrialSnoozedEventArgs>?` | `null` | Invoked with the selected `TrialSnoozeOption` and resolved local-midnight `Until` timestamp. |
| `OnUpgraded` | `Action?` | `null` | Invoked once the trial transitions into `TrialStatus.Upgraded`. |
| `Class` | `string?` | `null` | Additional CSS utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `null` | Read-only latest polite live-region announcement text. |
| `HasTrial` | `bool` | `true` | Read-only flag indicating whether `DaysLeft`, `EndsAt`, or `IsUpgraded` is present. |
| `IsPopoverOpen` | `bool` | `false` | Read-only flag indicating whether the `Pill` variant's card popover is open. |
| `IsSnoozeMenuOpen` | `bool` | `false` | Read-only flag indicating whether the Snooze dropdown menu is open. |
| `Status` | `TrialStatus` | `Warning` | Read-only resolved lifecycle status (`Active`, `Warning`, `Expired`, `Upgraded`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full countdown ring spring, copy crossfade, and `0.33 s` stage morph. |
| `Reduced` | `1` | Reduced motion: immediate updates without springs or spatial movement. |
| `Off` | `2` | Motion disabled: all state and face transitions snap immediately. |

### `TrialBannerCollapse` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pill` | `0` | Collapses into a compact `30 px` header capsule that opens the card in a popover. |
| `None` | `1` | Hides the component completely after dismiss or snooze. |

### `TrialBannerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Days` | `Func<int, string>` | `—` | Formats day counts (`"1 day"`, `"9 days"`). |
| `Date` | `Func<DateOnly, string>` | `—` | Formats end dates (`"Nov 5"`). |
| `Weekday` | `Func<DateOnly, string>` | `—` | Formats weekday names 2–6 days out (`"Thursday"`). |
| `EndsToday` | `string` | `"today"` | End-day phrase used in warning copy when expiring today. |
| `EndsTomorrow` | `string` | `"tomorrow"` | End-day phrase used in warning copy when expiring tomorrow. |
| `Region` | `Func<string, string>` | `—` | Formats the accessible `role="region"` label from `Plan`. |
| `EmptyTitle` | `string` | `"No trial in progress"` | Title and accessible name when neither `DaysLeft` nor `EndsAt` is set. |
| `EmptyPill` | `string` | `"No trial"` | Pill caption when no trial is active. |
| `DefaultWorkspace` | `string` | `"your workspace"` | Fallback workspace phrase when `Workspace` is empty. |
| `ActiveTitle` | `Func<string, string, string>` | `—` | First banner line during `Active` state (`"9 days left in your Pro trial"`). |
| `ActiveDetail` | `Func<string, string, string>` | `—` | Second banner line during `Active` state with loss summary and end date. |
| `WarningTitle` | `Func<string, string, string>` | `—` | First banner line during `Warning` state (`"Your Pro trial ends Thursday"`). |
| `WarningDetail` | `Func<int, string, string>` | `—` | Second banner line during `Warning` state (`0` = less than a day). |
| `ExpiredTitle` | `Func<string, string>` | `—` | First banner line once `Expired`. |
| `ExpiredDetail` | `Func<string, string, string>` | `—` | Second banner line once `Expired` naming `Workspace` and lost features. |
| `UpgradedTitle` | `Func<string, string>` | `—` | First banner line once `Upgraded`. |
| `UpgradedDetail` | `Func<string, string, string>` | `—` | Second banner line once `Upgraded` naming `Workspace` and retained plan. |
| `CardActive` | `Func<string, string, string>` | `—` | Card subtitle during `Active` state (`"9 days left · ends Nov 5"`). |
| `CardWarning` | `Func<string, string, string>` | `—` | Card subtitle during `Warning` state (`"Ends Thursday, Nov 5"`). |
| `CardExpired` | `Func<string, string>` | `—` | Card subtitle once `Expired`. |

### `TrialBannerVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Banner` | `0` | Slim horizontal row for top-of-app banners with ring, two lines of copy, and actions. |
| `Card` | `1` | Sidebar card (up to `340 px` wide) displaying the expiring `Features` list. |
| `Pill` | `2` | Compact `30 px` header capsule that opens the `Card` inside an anchored popover. |

### `TrialFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Feature headline displayed in the Card / Popover list. |
| `Detail` | `string?` | `null` | Optional muted secondary detail beside `Label`. |
| `Id` | `string?` | `null` | Optional stable identifier for the feature row. |
| `Icon` | `SvgDocument?` | `null` | Optional `14 px` icon shown before `Label`. |

### `TrialSnoozeOption` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Tomorrow` | `0` | Snoozes until the start of tomorrow in local time. |
| `ThreeDays` | `1` | Snoozes for three days (offered when more than 3 days remain). |
| `UntilWarning` | `2` | Snoozes until the first day of the warning window (offered while `Active`). |

### `TrialSnoozedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Option` | `TrialSnoozeOption` | `—` | Selected snooze option from the menu. |
| `Until` | `DateTimeOffset` | `—` | Local-midnight expiration timestamp for persisting the snooze. |

### `TrialStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Active` | `0` | Trial has more than `WarnAt` days left; Accent countdown ring and day count. |
| `Warning` | `1` | Within the final `WarnAt` days; warning tint and explicit end-day copy. |
| `Expired` | `2` | Trial ended (`DaysLeft <= 0`); lock glyph and summary of paused features. |
| `Upgraded` | `3` | Payment method added; Success check ring and **Manage billing** action. |

## Related

- [Upgrade prompt](/arc/upgrade-prompt): Contextual limit-reached upgrade modal/card with billing cadence toggle.
- [Usage meter](/arc/usage-meter): Credit, seat, and quota allowance indicator.
- [Context window](/arc/context-window): Model token budget utilization bar.
- [Agent status](/arc/agent-status): Compact header pill for live agent run telemetry.
- [Billing toggle](/arc/billing-toggle): Monthly/yearly cadence switch for pricing pages.

## Source

- `src/AwA.Arc.Special.Growth/Ai/TrialBanner.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
