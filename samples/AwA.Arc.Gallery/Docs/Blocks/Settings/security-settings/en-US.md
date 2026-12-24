---
title: "Security settings"
summary: "A security checkup, password change, two-step verification and signed-in sessions, each handled in place."
---

<Demo name="Security settings" />

## When to use

`SecuritySettings` gathers an account's core security controls into one cohesive `BlockParts.Shell` panel (`arc-block-security-settings`). It computes a live protection score (`0`–`100`) displayed in both a header `Badge` and a checkup `Progress` bar, then pairs inline password updates (complete with `PasswordStrength`), a two-factor authentication `Switch`, and an interactive signed-in devices list so users can harden their account without navigating across separate pages.

- **SaaS or developer account security section**: embed directly inside a [Settings page](/arc/settings-page) or standalone security route so users can inspect their posture score, toggle TOTP 2FA, rotate their password, and sign out old laptops or phones in place.
- **Live security posture feedback**: the protection score reacts immediately as users enable 2FA (`+35`), update their password (`+10` vs. `+5`), or prune active sessions down to two or fewer (`+10` vs. `+5`), shifting the checkup `Progress` bar and badge between `Warning` and `Success` (`>= 85`).
- **Inline password rotation**: clicking `"Change password"` expands an inline `PasswordField` paired with `PasswordStrength` (`ShowLabel = true`) and enables `"Save new password"` once at least 8 characters are entered.
- **Active session triage**: lists current and secondary `SessionEntry` items with device-appropriate glyphs (`ArcIcons.Laptop` / `ArcIcons.Smartphone`), a `"Current"` badge, per-session `"Sign out"` buttons, and a bulk `"Sign out others"` action.

## When not to use

- **Initial two-factor enrollment with QR code and recovery codes**: use [Two-factor setup](/arc/two-factor-setup) for the three-step `otpauth://` QR scan, verification code, and backup-code flow.
- **Unauthenticated sign-in or account registration**: use [Sign in](/arc/sign-in), [Login](/arc/login), or [Signup form](/arc/signup-form).
- **A standalone password input in another form**: use [Password field](/arc/password-field) and [Password strength](/arc/password-strength) directly.
- **Workspace-wide RBAC permissions or audit event logs**: use [Roles and permissions](/arc/roles-permissions) for role capabilities or [Timeline](/arc/timeline) / [Activity feed](/arc/activity-feed) for chronological audit history.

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

<SecuritySettings Class="max-w-3xl mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var security = new SecuritySettings
{
    Class = "max-w-3xl",
};
```

### Anatomy and interactive states

1. **Header bar (`BlockParts.HeaderBar`)**: displays `ArcIcons.ShieldCheck`, `"Security settings"`, subtitle `"Review account posture, credentials, and active device sessions"`, and a live score `Badge` (`"Score {score}/100"`, `BadgeVariant.Success` when `score >= 85`, otherwise `BadgeVariant.Warning`).
2. **Checkup score bar**: renders an `AwA.Arc.Progress` (`Max = 100`, `ShowLabel = true`) displaying `"Strong account protection"` at `>= 85` or `"Enable 2FA to reach recommended security"` below that threshold.
3. **Password section**: shows `"Password"` and `"Last changed 64 days ago"` (updating to `"Updated just now"` after saving) alongside a `"Change password"` / `"Close"` button. Expanding reveals a `PasswordField`, `PasswordStrength` (`ShowLabel = true`), and `"Save new password"` (disabled until `_newPassword.Value.Length >= 8`).
4. **Two-factor authentication row**: pairs `"Two-factor authentication"` and an `"Enabled"` / `"Off"` badge with a `Switch` that updates the score and posts a status notice immediately.
5. **Signed-in sessions list**: shows `"Signed-in sessions ({count})"` and `"Sign out others"` (visible when `sessions.Count > 1`), followed by rows for each `SessionEntry` (`MacBook Pro · macOS 15` marked `"Current"`, `iPhone 16 Pro · Arc Mobile`, `Linux Workstation · Firefox`), where non-current devices expose a `"Sign out"` button.
6. **Status footer & announcer**: displays the latest confirmation notice and passes it to `BlockAnnouncer`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- `SecuritySettings` responds to `ArcThemeManager.MotionLevel` via its embedded `Progress`, `PasswordStrength`, `Switch`, `Badge`, and `Button` controls: **Full** animates progress bar fills, strength meters, and switch slides; **Reduced** collapses transitions to short opacity fades; **Off** updates scores, panels, and session rows immediately.

## Accessibility and keyboard

- **Polite status announcements**: `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces password updates, 2FA toggle changes, single-device sign-outs, and bulk `"Signed out of all other devices"` actions.
- **Explicit status labels & disabled guard**: security posture and 2FA states are conveyed through both semantic badge tones and explicit text labels (`"Score {score}/100"`, `"Enabled"` / `"Off"`, `"Current"`), while `"Save new password"` stays disabled until the minimum 8-character length is met.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through `"Change password"`, the inline `PasswordField` and `"Save new password"` when open, the 2FA `Switch`, `"Sign out others"`, and individual `"Sign out"` buttons; `Space` or `Enter` toggles the switch or activates focused buttons.

## API reference

Public properties on `SecuritySettings` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SecuritySettings.SessionEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique session identifier used for row keys and removal filtering. |
| `Device` | `string` | `—` | Device and platform label shown on the session row (for example `"MacBook Pro · macOS 15"`). |
| `Location` | `string` | `—` | City and region string displayed beneath the device name. |
| `LastSeen` | `string` | `—` | Relative activity timestamp such as `"Active now"` or `"18m ago"`. |
| `Current` | `bool` | `—` | Marks the active session with a `"Current"` badge and hides its `"Sign out"` button. |

## Related

- [Two-factor setup](/arc/two-factor-setup): Three-step TOTP QR code and SMS 2FA enrollment wizard with recovery codes.
- [Password field](/arc/password-field): Masked password input with reveal toggle.
- [Password strength](/arc/password-strength): Live password strength meter used inside the inline password form.
- [Settings page](/arc/settings-page): Multi-section settings shell with navigation rail and save/reset bar.
- [Billing overview](/arc/billing-overview): Plan card, payment method editor, and downloadable invoice history.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SecuritySettings.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
