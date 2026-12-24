---
title: "Alert"
summary: "Semantic status banner supporting Neutral, Info, Success, Warning and Danger tones."
---

<Demo name="Dismiss" />

## When to use

An alert is an inline notice that remains visible in the flow of a page or form next to the content it describes until the situation is resolved or the user explicitly dismisses it. Unlike transient notifications that disappear on a timer, an alert ensures critical warnings, billing failures, and quota notices stay readable while the user acts on them.

- **Billing and plan warnings**: display a failed card charge or an upcoming plan renewal directly above the payment method card so the user sees why action is needed.
- **Quota and capacity thresholds**: warn when a workspace approaches its seat or storage limit right above the Invite or Upload controls.
- **Domain and integration verification**: show inline confirmation when a DNS record or webhook endpoint verifies, or surface actionable errors when verification fails.
- **Dismissible maintenance or guidance tips**: surface non-blocking configuration hints inside settings panels with `Dismissible = true` so users can clear them once read.

## When not to use

- **Brief confirmations of completed actions** (such as "Changes saved"): use [Toast & stack](/arc/toast) or [Toast](/arc/toast-card), which auto-dismiss without crowding the layout.
- **Blocking decisions that require immediate confirmation**: use [Dialog](/arc/dialog) so the user answers before continuing.
- **Site-wide release or maintenance strips pinned across the top of every view**: use [Announcement bar](/arc/announcement-bar).
- **Single-field validation errors**: attach validation feedback directly to the control inside [Field](/arc/field) or [Input](/arc/input).
- **Empty lists or zero-data views**: use [Empty state](/arc/empty-state).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Alert Tone="@AlertTone.Success"
       Title="Domain verified"
       Description="Emails from acme.dev will now be delivered."
       Dismissible="true"
       OnDismiss="OnDismiss" />
```

### C# composition

```csharp
new Alert
{
    Tone = AlertTone.Warning,
    Title = "You're close to your storage limit",
    Description = "8.9 GB of 10 GB used. Free up space or upgrade before uploads pause.",
    Dismissible = true,
    OnDismiss = () => SaveDismissedState(),
    Children =
    [
        new Button
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Children = [new Text("Upgrade plan")],
        },
    ],
};
```

## Examples

### Tones

Five semantic tones (`Neutral`, `Info`, `Success`, `Warning`, and `Danger`) automatically map to an appropriate Lucide glyph and semantic icon color while keeping a calm surface container.

<Demo name="Tones" />

```xml
@using AwA.Arc

<div class="flex w-full max-w-xl flex-col gap-3">
    <Alert Tone="@AlertTone.Neutral" Title="Your card expires next month" Description="Update your payment method to keep your plan active." />
    <Alert Tone="@AlertTone.Info" Title="Keyboard navigation active" Description="Use Tab, Arrow keys, and Escape to traverse floating surfaces." />
    <Alert Tone="@AlertTone.Success" Title="Domain verified" Description="Emails from acme.dev will now be delivered." />
    <Alert Tone="@AlertTone.Warning" Title="You're close to your storage limit" Description="Free up space or upgrade before uploads pause." />
    <Alert Tone="@AlertTone.Danger" Title="Payment failed" Description="We couldn't charge the card ending in 4242." />
</div>
```

## Anatomy and states

1. **Tone icon**: `18px` Lucide glyph (`Icon` overrides the default per-tone icon) aligned with the title's first line and tinted by `AlertTone` (`text-secondary`, `text-accent`, `text-success`, `text-warning`, or `text-danger`).
2. **Title** (`Title`): `font-medium leading-snug text-foreground` heading that wraps naturally without truncation.
3. **Description** (`Description`): optional `text-xs text-secondary leading-relaxed` supporting copy rendered beneath `Title`.
4. **Custom body** (`Children`): optional slot rendered below `Description` for concise inline actions such as a retry or reload button.
5. **Dismiss button** (`Dismissible`): when `true`, renders a `28px` (`size-7`) pill close button (`aria-label="Dismiss alert"`) in the top-right corner that hides the alert and invokes `OnDismiss`.

### Content guidelines and best practices

- Keep **one alert per situation** and update its `Tone`, `Title`, and `Description` in place as state evolves instead of stacking duplicate banners.
- Reserve `AlertTone.Danger` for failures requiring user intervention; overusing danger styling dulls urgency.
- Make only non-critical tips `Dismissible = true`—keep unresolved billing failures or security blocks visible until fixed.
- Write `Title` as a concise sentence-case statement without a trailing period, and put the actionable next step in `Description`.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root (`data-tone="<tone>"`), `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-border`, `--arc-danger`, `--arc-foreground`, `--arc-secondary`, `--arc-success`, `--arc-surface`, `--arc-warning`.

## Motion

- Honors `ArcThemeManager.MotionLevel`: transitions color shifts smoothly (`transition-colors`) and applies subtle `arc-press-96` feedback on the dismiss icon button without disruptive layout jumps.

## Accessibility and keyboard

- **ARIA role**: the root renders with `Role.Alert` (`role="alert"`) and `data-tone` reflecting the active `AlertTone`.
- **Keyboard**: when `Dismissible` is `true`, `Tab` focuses the close button (`aria-label="Dismiss alert"`) and `Enter` or `Space` activates it to hide the alert and fire `OnDismiss`.
- Never rely on icon color alone—ensure `Title` clearly communicates the status or required action.

## API reference

Public properties and callbacks on `Alert`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Tone` | `AlertTone` | `AlertTone.Neutral` | Semantic visual tone determining default glyph and icon tint. |
| `Title` | `string?` | `null` | Optional bold heading displayed at the top of the alert. |
| `Description` | `string?` | `null` | Optional supporting message beneath the title. |
| `Icon` | `SvgDocument?` | `null` | Optional custom Lucide glyph overriding the tone's default icon. |
| `Dismissible` | `bool` | `false` | When `true`, renders a trailing dismiss button that hides the alert when clicked. |
| `OnDismiss` | `Action?` | `null` | Callback invoked after the user clicks the dismiss button. |
| `Children` | `NodeList?` | `null` | Optional custom body content (such as an action button) rendered beneath `Description`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AlertTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Default neutral notice using the Info icon with secondary tint (`text-secondary`). |
| `Info` | `1` | Informational notice using the Info icon with accent tint (`text-accent`). |
| `Success` | `2` | Confirmation banner using the CircleCheck icon with success tint (`text-success`). |
| `Warning` | `3` | Cautionary banner using the TriangleAlert icon with warning tint (`text-warning`). |
| `Danger` | `4` | Critical error banner using the CircleAlert icon with danger tint (`text-danger`). |

## Related

- [Toast & stack](/arc/toast): FIFO reactive notification queue with auto-dismiss clock, tones, and inline action buttons.
- [Toast](/arc/toast-card): Standalone presentational and dismissible Arc toast notification card.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with accent pill badge, action link, and dismiss control.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional, and granular category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/Alert.cs`
- NuGet package: `AwAUI.Arc`
