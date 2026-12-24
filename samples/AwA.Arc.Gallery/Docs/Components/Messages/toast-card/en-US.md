---
title: "Toast"
summary: "Standalone presentational and dismissible Arc toast notification card."
---

<Demo name="Playground" />

## When to use

`Toast` is the standalone, presentational, and dismissible notification card used directly inside page layouts, inline previews, or custom notification hosts independently of `ToastStack`. When you want full control over placement, lifetime, or controlled visibility (`Open`) without mounting a global `ToastStore` queue, use `Toast` directly.

- **Page-owned form save confirmations**: render a single confirmation card anchored inside a form footer or card corner and toggle it with `Open`.
- **Notification feed previews and settings demos**: preview how `Default`, `Info`, `Success`, `Warning`, `Danger`, or `Loading` notifications look inside theme or notification preference pages.
- **Custom overlay or drawer notification hosts**: embed `Toast` cards inside your own layout container with custom `ActionLabel` / `OnAction` and `OnDismiss` callbacks.

## When not to use

- **App-wide queued notifications from anywhere in the app**: use [Toast & stack](/arc/toast) (`ToastStack` + `ToastStore`), which manages FIFO stacking, `UIClock` auto-dismiss timers, hover expansion, and swipe-to-dismiss.
- **Persistent inline status banners inside document flow** (such as failed billing or quota warnings): use [Alert](/arc/alert).
- **Blocking decisions requiring user acknowledgement**: use [Dialog](/arc/dialog).
- **Top-of-page release or maintenance strips**: use [Announcement bar](/arc/announcement-bar).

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

<Toast Title="Deployment succeeded"
       Description="v2.4.0 is live across 3 edge regions."
       Tone="@ToastTone.Success"
       ActionLabel="View logs"
       OnAction="OpenLogs"
       Dismissible="true"
       OnDismiss="HandleDismiss" />
```

### C# composition

```csharp
new Toast
{
    Title = "Deployment succeeded",
    Description = "v2.4.0 is live across 3 edge regions.",
    Tone = ToastTone.Success,
    ActionLabel = "View logs",
    OnAction = () => OpenDeploymentLogs(),
    Dismissible = true,
    OnDismiss = () => status = "Notification dismissed",
};
```

## Examples

### All five semantic tones

Compare `Default`, `Info`, `Success`, `Warning`, and `Danger` cards stacked in a notification feed (`ToastTone.Loading` is also supported to render an animated `ArcSpinner`).

<Demo name="All five semantic tones" />

```xml
@using AwA.Arc

<div class="flex w-full max-w-[420px] flex-col gap-2.5">
    <Toast Title="Draft saved" Description="Synced to local storage." Tone="@ToastTone.Default" />
    <Toast Title="New release available" Description="AwA.Arc 2.4.1 includes 12 polish fixes." Tone="@ToastTone.Info" ActionLabel="Changelog" />
    <Toast Title="Build succeeded" Description="0 warnings, 0 errors in 2.8s." Tone="@ToastTone.Success" />
    <Toast Title="Quota at 85%" Description="Consider upgrading before end of month." Tone="@ToastTone.Warning" />
    <Toast Title="Webhook delivery failed" Description="Endpoint returned HTTP 503." Tone="@ToastTone.Danger" ActionLabel="Retry" />
</div>
```

## Anatomy and states

1. **Card surface**: `max-w-[380px]` `rounded-panel` container (`border-border bg-surface-raised py-3 pr-3 pl-4 shadow-floating`) with `data-tone="<tone>"`.
2. **Tone glyph**: `18px` Lucide icon tinted by `Tone` (or an animated `ArcSpinner` for `ToastTone.Loading`, and omitted for `ToastTone.Default` unless `Icon` is supplied).
3. **Copy stack**: `Title` (`text-sm font-medium leading-snug text-foreground`) and optional `Description` (`text-xs leading-relaxed text-secondary`).
4. **Inline action pill** (`ActionLabel` / `OnAction`): optional `28px` (`h-7`) `rounded-pill` button (`data-slot="arc-toast-action"`) below the copy.
5. **Close button** (`Dismissible` / `OnDismiss`): when `true` (default), renders a `28px` (`size-7`) icon button (`aria-label="Dismiss notification"`, `data-slot="arc-toast-dismiss"`).

### Interaction states and controlled mode

- **Uncontrolled**: leave `Open` as `null`; clicking the dismiss button hides the card via internal state and invokes `OnDismiss`.
- **Controlled**: pass `Open = true/false` to override visibility from parent state; clicking the dismiss button still invokes `OnDismiss` so your parent state can set `Open` to `false`.

### Content guidelines and best practices

- Keep `Title` short enough to scan at a glance (`"Build succeeded"`, `"Draft saved"`), and use `Description` for concise context (`"0 warnings, 0 errors in 2.8s."`).
- Keep `ActionLabel` to one or two verbs (`"View logs"`, `"Retry"`, `"Undo"`), never `"Close"` when `Dismissible` is already enabled.
- Remember that standalone `Toast` has no built-in auto-dismiss timer—use [Toast & stack](/arc/toast) when timed expiration or queuing is required.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the card root, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

Tokens referenced by this component: `--arc-accent`, `--arc-border`, `--arc-border-strong`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-secondary`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`.

## Motion

- Honors `ArcThemeManager.MotionLevel`: action and close buttons apply subtle `arc-press-96` press feedback, and `ToastTone.Loading` spins smoothly via `ArcSpinner` driven by AwAUI's `UIClock`.

## Accessibility and keyboard

- **ARIA role**: automatically assigns `Role.Alert` for `ToastTone.Warning` and `ToastTone.Danger`, and `Role.Status` for `Default`, `Info`, `Success`, and `Loading`.
- **Keyboard**: `Tab` / `Shift+Tab` reaches the optional `ActionLabel` button and the close button (`aria-label="Dismiss notification"`); `Enter` or `Space` activates the focused button.

## API reference

Public properties and callbacks on `Toast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Primary toast heading text. |
| `Description` | `string?` | `null` | Optional supporting message beneath `Title`. |
| `Tone` | `ToastTone` | `ToastTone.Default` | Visual tone (`Default`, `Info`, `Success`, `Warning`, `Danger`, or `Loading`). |
| `Icon` | `SvgDocument?` | `null` | Optional custom Lucide glyph overriding the tone's default icon. |
| `ActionLabel` | `string?` | `null` | Optional inline action button label rendered beneath the copy. |
| `OnAction` | `Action?` | `null` | Callback invoked when the inline action button is clicked. |
| `Dismissible` | `bool` | `true` | Shows a trailing close button when `true`. |
| `OnDismiss` | `Action?` | `null` | Callback invoked when the user clicks the dismiss button. |
| `Open` | `bool?` | `null` | Controlled visibility override (`null` uses internal dismiss state). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the toast card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered card root element. |

## Supporting types

### `ToastTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Neutral card without a default icon (`Role.Status`). |
| `Success` | `1` | Confirmation card with a `CircleCheck` icon in `text-success`. |
| `Warning` | `2` | Cautionary card with a `TriangleAlert` icon in `text-warning` (`Role.Alert`). |
| `Danger` | `3` | Error card with a `CircleAlert` icon in `text-danger` (`Role.Alert`). |
| `Info` | `4` | Informational card with an `Info` icon in `text-accent`. |
| `Loading` | `5` | In-progress card rendering an animated `ArcSpinner` (`LoaderCircle`). |

## Related

- [Toast & stack](/arc/toast): FIFO reactive notification queue with `ToastStore`, `UIClock` auto-dismiss, and hover fan-out.
- [Alert](/arc/alert): Semantic inline status banner for persistent page-level notices.
- [Announcement bar](/arc/announcement-bar): Top-level release banner with badge, CTA link, and dismiss control.
- [Cookie consent](/arc/cookie-consent): Privacy consent banner with Accept all, Reject optional, and category toggles.

## Source

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- NuGet package: `AwAUI.Arc`
