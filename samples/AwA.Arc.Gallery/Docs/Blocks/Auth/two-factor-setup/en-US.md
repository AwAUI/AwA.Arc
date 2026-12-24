---
title: "Two-factor setup"
summary: "Three-step 2FA enrollment flow: choose Authenticator app or SMS, scan a real otpauth QR code or copy the manual key, verify a 6-digit code, and save recovery codes."
---

<Demo name="Two-factor setup" />

## When to use

`TwoFactorSetup` guides users through enabling two-factor authentication inside a `max-w-xl` `BlockParts.Shell` wizard with a three-step `Stepper` (**Method**, **Confirm**, **Backup codes**). In Authenticator app mode it generates and renders a real `otpauth://totp/{Issuer}:{AccountEmail}?secret={secret}&issuer={Issuer}` `QrCode` alongside a one-click `CopyButton` for the manual `TotpSecret`; in SMS mode it collects a mobile phone number before verifying a 6-digit confirmation code and presenting single-use `RecoveryCodes`.

- **Account security settings**: launch directly from a user's security console when turning on TOTP or SMS 2FA.
- **Mandatory workspace security onboarding**: enforce second-factor enrollment right after account creation or SSO sign-in.
- **Admin security compliance flows**: pair a scannable `QrCode` with manual-entry fallback, demo quick-fill (`"Fill demo code"`), and downloadable/copyable recovery codes (`"Copy all"`).

## When not to use

- **Prompting for a 6-digit code during sign-in**: use [OTP input](/arc/otp-input).
- **Overview toggle panel showing whether 2FA and sessions are enabled**: use [Security settings](/arc/security-settings).
- **Passwordless email-link sign-in**: use [Magic link sign-in](/arc/magic-link-sign-in).
- **Standalone QR code rendering without the enrollment flow**: use [QR code](/arc/qr-code).

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once at application startup:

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

<TwoFactorSetup Issuer="Northwind"
                AccountEmail="robin@northwind.dev"
                TotpSecret="JBSW Y3DP EHPK 3PXP"
                OnDone="@HandleEnrollmentDone" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var twoFactor = new TwoFactorSetup
{
    Issuer = "Northwind",
    AccountEmail = user.Email,
    TotpSecret = "JBSW Y3DP EHPK 3PXP",
    RecoveryCodes =
    [
        "NW42-81KD", "NW73-19MX", "NW29-55QT", "NW91-10PL",
        "NW64-72VN", "NW18-44RW", "NW85-63ZB", "NW50-29HY",
    ],
    OnDone = () => securityService.CompleteTwoFactorSetup(),
};
```

### Anatomy and steps

1. **Header and stepper**: renders `ArcIcons.ShieldCheck`, `"Two-factor authentication"`, `"Protect {AccountEmail} with a second verification factor"`, a status `Badge` (`"Setup"` switching to `BadgeVariant.Success` `"2FA Enabled"` on step 2), and a three-step `Stepper` (`Method`, `Confirm`, `Backup codes`).
2. **Step 0 — Method**:
   - `SegmentedControl` switches between `"Authenticator app"` (`totp`) and `"SMS message"` (`sms`).
   - **Authenticator app**: two-column responsive panel (`grid-cols-1 sm:grid-cols-2`) pairing a `156px` `QrCode` (encoding `otpauth://totp/{Issuer}:{AccountEmail}?secret={secretNoSpaces}&issuer={Issuer}`) with the manual `TotpSecret` and a `CopyButton` (copying the space-stripped secret).
   - **SMS message**: `"Mobile phone number"` `Input` (`+1 (415) 555-0192` default) with SMS delivery hint.
   - `"Continue to verify"` advances to step 1.
3. **Step 1 — Confirm**: `"Verification code"` monospace `Input`, `"Back"` ghost button, `"Fill demo code"` helper button (populates `"654321"`), and `"Verify & enable"` primary button (requires a trimmed 6-digit ASCII numeric code verified via `char.IsAsciiDigit`, otherwise displaying `"Enter a 6-digit confirmation code."`).
4. **Step 2 — Backup codes**: `AlertTone.Success` banner (`"Two-factor authentication is active"`), responsive `grid-cols-2 sm:grid-cols-4` grid of monospace `RecoveryCodes`, `"I have saved my recovery codes"` `Checkbox`, `"Copy all"` `CopyButton` (joining codes with `\n`), `"Reconfigure"` reset button (returns to step 0 and clears code, saved, and done states), and a `"Done"` primary button (disabled until the recovery-codes checkbox is checked; clicking it invokes `OnDone` and updates the label to `"All set"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Switching between `totp` and `sms` methods, advancing across the three `Stepper` stages, and copying secrets or recovery codes update via AwAUI reactive rebuilds and inherit transitions from `SegmentedControl`, `Stepper`, `CopyButton`, `Checkbox`, and `Button` according to `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **QR code description**: the rendered `QrCode` sets `AccessibleLabel = "Authenticator app QR code for {AccountEmail}"`, while the manual key block right beside it exposes selectable text and a keyboard-accessible `CopyButton`.
- **Live announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces validation errors (`"Enter a 6-digit confirmation code."`) and completion (`"Two-factor authentication enabled"`).
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the `SegmentedControl` method switch, `CopyButton` / phone input, step navigation buttons, confirmation code input, recovery-code checkbox, `"Copy all"`, `"Reconfigure"`, and `"Done"`.

## API reference

Public properties on `TwoFactorSetup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccountEmail` | `string` | `"maya@acme.dev"` | Account email embedded into the header subtitle, `otpauth://` QR URI, and QR accessible label. |
| `Issuer` | `string` | `"ArcCloud"` | Service issuer name embedded into the `otpauth://totp/{Issuer}:{AccountEmail}` URI. |
| `TotpSecret` | `string` | `"JBSW Y3DP EHPK 3PXP"` | Base32 manual setup secret shown in monospace (spaces are stripped in the `otpauth://` URI and `CopyButton` payload). |
| `RecoveryCodes` | `IReadOnlyList<string>` | 8 default codes (`"ARC4-91KD"` … `"ARC5-29HY"`) | Single-use backup recovery codes rendered on the final step and copied by `"Copy all"`. |
| `OnDone` | `Action?` | `null` | Invoked when `"Done"` is clicked after confirming `"I have saved my recovery codes"`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [OTP input](/arc/otp-input): Six-digit verification code card for sign-in challenges.
- [Security settings](/arc/security-settings): Account security management page with 2FA status and session controls.
- [QR code](/arc/qr-code): Underlying QR matrix primitive used to render the `otpauth://` URI.
- [Copy button](/arc/copy-button): One-click clipboard button used for the manual secret and recovery codes.
- [Multi-step form](/arc/multi-step-form): Four-step workspace configuration wizard using `Stepper`.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/TwoFactorSetup.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
