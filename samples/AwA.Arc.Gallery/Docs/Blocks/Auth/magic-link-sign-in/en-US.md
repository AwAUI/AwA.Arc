---
title: "Magic link sign-in"
summary: "Passwordless sign-in by email link: enter an address, check your inbox with a resend cooldown, and refresh an expired link."
---

<Demo name="Magic link sign-in" />

## When to use

`MagicLinkSignIn` implements a compact (`max-w-sm`) passwordless email-link authentication flow inside `BlockParts.Shell`. Users enter their work email, advance to a `"Check your inbox"` state with resend-cooldown tracking and email switching, preview or recover from an `"expired"` link state with `"Send fresh link"`, and finish on a `"Signed in via magic link"` confirmation screen.

- **Low-frequency consumer or B2B portals**: eliminate forgotten-password friction by letting users authenticate via a single-use 15-minute inbox link.
- **Invitations and first-time onboarding**: confirm ownership of a work email address while keeping the UI focused on a single input and primary CTA.
- **Interactive state-machine prototyping**: walk through `enter`, `sent`, `expired`, and `verified` stages out of the box using the built-in `"Simulate link click"` and `"Simulate expired"` triggers.

## When not to use

- **High-frequency daily apps where users prefer instant credentials**: use [Sign in](/arc/sign-in) or [Glass split sign in](/arc/glass-split-signin) for email/password and OAuth sign-in.
- **Six-digit verification codes typed back into the app**: use [OTP input](/arc/otp-input).
- **Centered card toggling between password and magic link**: use [Login centered](/arc/login-centered).
- **Multi-step account setup or registration**: use [Multi-step form](/arc/multi-step-form) or [Sign up form](/arc/signup-form).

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

<MagicLinkSignIn Class="mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var magicLink = new MagicLinkSignIn
{
    Class = "mx-auto",
};
```

### Anatomy and stages

`MagicLinkSignIn` manages four internal stages inside a `max-w-sm w-full` `BlockParts.Shell` (`arc-block-magic-link-sign-in`):

1. **`enter`**: renders an accent mail badge, `"Sign in with a magic link"` heading, `"Work email"` `Input` (prefilled `"maya@acme.dev"`), and a full-width `"Send magic link"` primary button. Submitting an empty string or an address without `@` displays `"Enter a valid email address."` beneath the field.
2. **`sent`**: renders an inbox icon pill, `"Check your inbox"` copy referencing the submitted address and 15-minute expiry, demo actions (`"Simulate link click"` and `"Simulate expired"`), and a footer bar with `"Use different email"` and `"Resend email"` (clicking resend increments `_resendCount`, sets `_cooldownSec` to `30`, disables the button, and changes its label to `"Resent (30s)"`).
3. **`expired`**: renders a warning icon pill, `"That sign-in link expired"` copy explaining single-use 15-minute expiry, and a full-width `"Send fresh link"` button that resets cooldown and returns to `sent`.
4. **`verified`**: renders a success icon pill, `"Signed in via magic link"`, confirmation for the authenticated address, and a `"Start over"` button to return to `enter`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Stage transitions (`enter`, `sent`, `expired`, `verified`) update through standard AwAUI reactive rebuilds, inheriting button press and focus transitions from `AwA.Arc` primitives according to `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Live stage announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces stage transitions (`"Magic link sign-in step: enter"`, `"sent"`, `"expired"`, `"verified"`).
- **Resend cooldown state**: when the resend cooldown is active, the resend `Button` sets `Disabled = true` and exposes the remaining seconds directly in its visible label (`"Resent (30s)"`).
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the email field (`InputType = "email"`) and stage action buttons; `Enter` or `Space` activates focused buttons.

## API reference

Public properties on `MagicLinkSignIn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [OTP input](/arc/otp-input): Six-digit verification code flow with auto-advance, paste support, and resend counter.
- [Login centered](/arc/login-centered): Centered sign-in card with SSO buttons and a magic-link mode toggle.
- [Sign in](/arc/sign-in): Standalone email and password sign-in card with forgot-password flow.
- [Two-factor setup](/arc/two-factor-setup): Step-by-step 2FA enrollment with QR code, code confirmation, and recovery codes.
- [Login](/arc/login): Interactive auth layout showcase across Compact, Centered, Split, and Immersive modes.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/MagicLinkSignIn.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
