---
title: "Sign in"
summary: "Standalone single-column sign-in card with email/password validation, remember-me toggle, forgot-password flow, and signed-in confirmation."
---

<Demo name="Sign in" />

## When to use

`SignIn` is a compact (`max-w-sm`) single-column authentication card built inside `BlockParts.Shell`. It handles email and password validation, provides a `"Remember me"` checkbox and an inline `"Forgot password?"` reset flow, invokes `OnSignedIn` with the trimmed email on success, and transitions to a `"Signed in"` confirmation card with a `"Sign out"` reset action that invokes `OnSignedOut`.

- **Dialogs, popovers, and side panels**: embed a lightweight credential form without extra stage padding or split-screen chrome.
- **Composable auth layouts**: use `SignIn` as the form core inside multi-column layouts (as [Login split](/arc/login-split) does) or inside tab/card switchers (as [Login](/arc/login) does).
- **Credential-only sign-in routes**: when you do not need OAuth buttons or magic-link toggles, keep the focus strictly on email, password, and self-service password reset.

## When not to use

- **OAuth provider buttons alongside email/password**: use [Login centered](/arc/login-centered) or [Glass split sign in](/arc/glass-split-signin).
- **Full-bleed atmospheric backdrop with Passkey trigger**: use [Login immersive](/arc/login-immersive).
- **Passwordless email-link or 6-digit code flows**: use [Magic link sign-in](/arc/magic-link-sign-in) or [OTP input](/arc/otp-input).
- **New account registration**: use [Sign up form](/arc/signup-form).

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

<SignIn Title="Sign in to Northwind"
        Subtitle="Enter your work email and password to continue."
        OnSignedIn="@HandleSignedIn"
        OnSignedOut="@HandleSignedOut" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var signIn = new SignIn
{
    Title = "Sign in to Northwind",
    Subtitle = "Enter your workspace credentials to continue.",
    OnSignedIn = email => sessionService.StartSession(email),
    OnSignedOut = () => sessionService.EndSession(),
};
```

### Anatomy and states

1. **Form view**: renders `Title`, `Subtitle`, `"Email"` `Input` (`maya@acme.dev` default, `InputType = "email"`), `"Password"` `PasswordField` (`ArcDesign2026!` default), a `"Remember me"` `Checkbox` (`true` by default), a `"Forgot password?"` text button, and a full-width `"Sign in"` primary button.
2. **Client validation**: clicking `"Sign in"` checks that the trimmed email is non-empty and contains `@` (`"Please enter a valid work email address."`) and that the password has at least 6 characters (`"Password must be at least 6 characters."`), marking invalid fields with `Invalid = true` and showing an `AlertTone.Danger` banner.
3. **Forgot-password view**: clicking `"Forgot password?"` switches in place to `"Reset your password"`, validates the email address, displays an `AlertTone.Success` `"Reset link sent"` confirmation on submit, and offers `"Back to sign in"`.
4. **Signed-in view**: once valid credentials are submitted, invokes `OnSignedIn(email)` and shows `"Signed in"`, `"Welcome back, {email}."`, and a `"Sign out"` button that resets the signed-in state and invokes `OnSignedOut`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Transitions between the sign-in form, forgot-password screen, validation alerts, and signed-in confirmation use AwAUI reactive rebuilds and inherit focus-ring and button feedback from `AwA.Arc` primitives according to `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Invalid field state**: failed validation sets `Invalid = true` on the offending `Input` or `PasswordField` and renders a visible danger `Alert`.
- **Live announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces validation errors and `"Signed in as {email}"` upon completion.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves across Email, Password, the reveal toggle, `"Remember me"`, `"Forgot password?"`, and `"Sign in"`; `Enter` or `Space` activates focused buttons and toggles the checkbox.

## API reference

Public properties and callbacks on `SignIn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Enter your workspace credentials to continue."` | Secondary descriptive text displayed beneath `Title`. |
| `Title` | `string` | `"Sign in to your account"` | Primary heading displayed at the top of the sign-in card. |
| `OnSignedIn` | `Action<string>?` | `null` | Invoked with the trimmed email string when sign-in validation succeeds. |
| `OnSignedOut` | `Action?` | `null` | Invoked when the user clicks `"Sign out"` from the signed-in confirmation view. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login split](/arc/login-split): Embeds `SignIn` beside product highlights and a customer testimonial.
- [Login centered](/arc/login-centered): Centered card adding GitHub/Google SSO buttons and a magic-link toggle.
- [Glass split sign in](/arc/glass-split-signin): Split-screen glass artwork sign-in card with async `OnSignIn` and `OnProvider` handlers.
- [Sign up form](/arc/signup-form): Companion registration card with password strength meter and terms checkbox.
- [Login](/arc/login): Interactive auth showcase switching across Compact, Centered, Split, and Immersive modes.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/SignIn.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
