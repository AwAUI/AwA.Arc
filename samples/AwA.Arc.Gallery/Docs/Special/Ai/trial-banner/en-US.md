---
title: "Trial banner"
summary: "Free trial remaining days & credits callout banner."
---

<Demo name="Interactive Playground" />

## When to use

`TrialBanner` — Free trial remaining days & credits callout banner.

- Use when you need free trial remaining days & credits callout banner.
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

### Four Lifecycle Stages

Active uses Accent, Warning shifts surface to WarningSubtle and names the end day, Expired swaps the ring mark to a Lock and pauses features, and Upgraded fills the ring in Success with a Check.

<Demo name="Four Lifecycle Stages" />

### Async Checkout & Error Recovery

Provide AddPaymentHandler to wire real Stripe/billing checkout. Returning upgrades the banner; throwing enters the Failed phase with Try again recovery and a polite live-region announcement.

<Demo name="Async Checkout & Error Recovery" />

### Pill Variant & Popover Card

Compact 30 px header capsule with an 18 px countdown ring; clicking opens the 300 px feature card in a popover directly below.

<Demo name="Pill Variant & Popover Card" />

## Anatomy and states

`TrialBanner` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Features a critically damped countdown ring (`0.24 s`, zero bounce), crossfading copy & center marks (`100 ms` out / `160 ms` in + `2 px` rise), bounce-free `0.33 s` stage surface morph between Banner, Card, and Pill faces, responsive `< 600 px` compact row layout, calendar-aware TimeProvider days & snooze menu, async AddPaymentHandler checkout with busy spinner & error recovery, and Light/Dark OKLCH palette compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `menu`, `menuitem`, `region`, `status`.
- **ARIA attributes**: `aria-busy`, `aria-expanded`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Features a critically damped countdown ring (`0.24 s`, zero bounce), crossfading copy & center marks (`100 ms` out / `160 ms` in + `2 px` rise), bounce-free `0.33 s` stage surface morph between Banner, Card, and Pill faces, responsive `< 600 px` compact row layout, calendar-aware TimeProvider days & snooze menu, async AddPaymentHandler checkout with busy spinner & error recovery, and Light/Dark OKLCH palette compliance.

## API reference

Public properties and callbacks on `TrialBanner`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CollapseTo` | `TrialBannerCollapse` | `TrialBannerCollapse.Pill` | After a dismiss or snooze: fold into the trial pill, or render nothing. |
| `CompactWidthOverride` | `double?` | `null` | Optional width override for responsive `CompactBelow` (600 px) layout testing. |
| `DaysLeft` | `int?` | `4` | Whole days left from your billing provider; 0 or less shows Expired. Null counts from EndsAt (or empty trial if both null). |
| `EndsAt` | `DateTimeOffset?` | `null` | When the trial ends (used for date copy, and days left when DaysLeft is null). |
| `IsCollapsed` | `bool` | `false` | Initial folded state after a dismiss or snooze. |
| `IsDismissible` | `bool` | `true` | Shows the dismiss button. |
| `IsSnoozable` | `bool` | `true` | Shows the snooze menu button. |
| `IsUpgraded` | `bool` | `false` | Initial upgraded state (whether a payment method is already on file). |
| `Labels` | `TrialBannerLabels` | `TrialBannerLabels` | Label and localization strings consumed by the component. |
| `LossSummary` | `string` | `""` | Short loss phrase for the banner's second line (e.g. "SAML SSO and 14 seats"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `NoteDuration` | `TimeSpan` | `TimeSpan` | How long a simulated note stays visible before auto-clearing (default 2400 ms). |
| `Plan` | `string` | `"Pro"` | The plan being trialed (e.g. "Pro"). |
| `SimulatedBillingDuration` | `TimeSpan` | `TimeSpan` | How long simulated checkout takes when AddPaymentHandler is null (default 900 ms). |
| `TimeProvider` | `TimeProvider` | `SystemTimeProvider` | Clock used for local calendar days from EndsAt and snooze dates. |
| `TrialDays` | `int` | `14` | The trial's total length in days. The ring shows DaysLeft of this total. |
| `Variant` | `TrialBannerVariant` | `Card` | Presentation face: Banner (slim row), Card (sidebar card with features), or Pill (header capsule + popover). |
| `WarnAt` | `int` | `5` | The last N days switch to the warning tone and name the end day. |
| `Workspace` | `string` | `"Arc Studio"` | The workspace name shown in expired and upgraded copy. |
| `Features` | `IReadOnlyList<TrialFeature>?` | `DefaultFeatures` | Feature rows listed in Card variant; marks turn to Lock when Expired and Success when Upgraded. |
| `AddPaymentHandler` | `Func<CancellationToken, Task>?` | `null (900 ms sim)` | Async checkout handler. Return to enter Upgraded; throw to show checkout error + Try again. |
| `OnAddPayment` | `Action?` | `null` | Invoked when the user triggers Add payment. |
| `OnComparePlans` | `Action?` | `null` | Invoked when the user clicks Compare plans. When null, a short simulated note is shown. |
| `OnDismiss` | `Action?` | `null` | Invoked when the user dismisses the banner. |
| `OnManageBilling` | `Action?` | `null` | Invoked when Manage billing is clicked in the Upgraded state. When null, a simulated note is shown. |
| `OnReady` | `Action<TrialBanner>?` | `null` | Invoked once mounted with this component instance. |
| `OnSnoozeDays` | `Action<int>?` | `null` | Invoked with the number of snoozed days (1, 3, or days until warning). |
| `OnSnoozed` | `Action<TrialSnoozedEventArgs>?` | `null` | Invoked when a snooze option is chosen, with the option and local-midnight end instant. |
| `OnUpgraded` | `Action?` | `null` | Invoked when the trial transitions into Upgraded. |
| `Class` | `string?` | `null` | Optional extra CSS classes on the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | Read-only announcement state exposed by the component. |
| `HasTrial` | `bool` | `not extracted` | Read-only has trial state exposed by the component. |
| `IsPopoverOpen` | `bool` | `not extracted` | Read-only is popover open state exposed by the component. |
| `IsSnoozeMenuOpen` | `bool` | `not extracted` | Read-only is snooze menu open state exposed by the component. |
| `Status` | `TrialStatus` | `not extracted` | Read-only status state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TrialBannerCollapse` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pill` | `0` | A compact header pill that opens the card in a popover. |
| `None` | `1` | It renders nothing. |

### `TrialBannerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Days` | `Func<int, string>` | `—` | A number of days: "1 day", "9 days". |
| `Date` | `Func<DateOnly, string>` | `—` | A date in the copy: "Nov 5". |
| `Weekday` | `Func<DateOnly, string>` | `—` | The end day in the warning copy, for an end two to six days away: "Thursday". |
| `EndsToday` | `string` | `—` | The end day in the warning copy when the trial ends today. |
| `EndsTomorrow` | `string` | `—` | The end day in the warning copy when the trial ends tomorrow. |
| `Region` | `Func<string, string>` | `—` | The name of the banner and card region, from the plan: "Pro trial". |
| `EmptyTitle` | `string` | `—` | The title, card heading and accessible name when there is no trial to show (no days and no end date). |
| `EmptyPill` | `string` | `—` | The pill's label when there is no trial to show. |
| `DefaultWorkspace` | `string` | `—` | The workspace in the copy when Workspace is empty. |
| `ActiveTitle` | `Func<string, string, string>` | `—` | The banner's first line while days are left, from the days and the plan: "9 days left in your Pro trial". |
| `ActiveDetail` | `Func<string, string, string>` | `—` | The banner's second line while days are left, from what is lost and the end date. |
| `WarningTitle` | `Func<string, string, string>` | `—` | The banner's first line in the last days, from the plan and the end day: "Your Pro trial ends Thursday". |
| `WarningDetail` | `Func<int, string, string>` | `—` | The banner's second line in the last days, from the days left (0 = less than a day) and what is lost. |
| `ExpiredTitle` | `Func<string, string>` | `—` | The banner's first line once the trial has ended, from the plan. |
| `ExpiredDetail` | `Func<string, string, string>` | `—` | The banner's second line once the trial has ended, from the workspace and what was lost. |
| `UpgradedTitle` | `Func<string, string>` | `—` | The banner's first line once a payment method is on file, from the plan. |
| `UpgradedDetail` | `Func<string, string, string>` | `—` | The banner's second line once a payment method is on file, from the workspace and what it keeps. |
| `CardActive` | `Func<string, string, string>` | `—` | The card's subtitle while days are left, from the days and the end date: "9 days left · ends Nov 5". |
| `CardWarning` | `Func<string, string, string>` | `—` | The card's subtitle in the last days, from the end day and date: "Ends Thursday, Nov 5". |
| `CardExpired` | `Func<string, string>` | `—` | The card's subtitle once the trial has ended, from the end date. |

### `TrialBannerVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Banner` | `0` | A slim row for the top of an app: the ring, two lines of copy and the actions. |
| `Card` | `1` | A sidebar card (up to 340 px wide) with the list of what the workspace loses. |
| `Pill` | `2` | A compact header pill that opens the card in a popover. |

### `TrialFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |
| `Id` | `string?` | `—` | Stable identifier for the model instance. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |

### `TrialSnoozeOption` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Tomorrow` | `0` | Until the start of tomorrow. |
| `ThreeDays` | `1` | Until the start of the day three days from today (offered while more than three days are left). |
| `UntilWarning` | `2` | Until the first day of the warning (offered while the warning has not started). |

### `TrialSnoozedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Option` | `TrialSnoozeOption` | `—` | Structured data supplied by the consuming application. |
| `Until` | `DateTimeOffset` | `—` | Structured data supplied by the consuming application. |

### `TrialStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Active` | `0` | Days left before the warning starts: the accent ring and the days in the copy. |
| `Warning` | `1` | The last days (WarnAt): the warning tone, and the copy names the end day. |
| `Expired` | `2` | The trial has ended: a lock in place of the ring, and the copy says what the workspace lost. |
| `Upgraded` | `3` | A payment method is on file: a check in a full ring and a Manage billing action. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/TrialBanner.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
