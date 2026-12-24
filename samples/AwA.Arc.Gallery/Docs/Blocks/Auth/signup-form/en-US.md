---
title: "Sign up form"
summary: "Account creation form with full name, work email, password strength meter, terms acceptance checkbox, validation, and created confirmation."
---

<Demo name="Sign up form" />

## When to use

`SignupForm` provides a self-contained (`max-w-sm`) account registration card inside `BlockParts.Shell`. It collects full name, work email, and password alongside a live `PasswordStrength` meter, enforces terms acceptance via a `Checkbox`, validates all fields before firing `OnAccountCreated(fullName, email)`, and transitions into an `"Account created"` welcome card.

- **Self-serve SaaS trial sign-ups**: customize `Title` and `Subtitle` (defaulting to a 14-day Pro trial callout) and hook `OnAccountCreated` to provision the user's account.
- **Registration flows needing upfront password guidance**: embed `PasswordStrength` (`ShowLabel = true`) directly beneath `PasswordField` so users see password quality as they type.
- **Compact onboarding inside modals or layout switchers**: drop into a centered stage (as [Login](/arc/login) does in `Sign up` mode) or a standalone `/signup` view.

## When not to use

- **Returning user authentication**: use [Sign in](/arc/sign-in), [Login centered](/arc/login-centered), or [Glass split sign in](/arc/glass-split-signin).
- **Multi-step workspace provisioning**: use [Multi-step form](/arc/multi-step-form) when onboarding collects workspace slugs, team sizes, and security preferences across multiple steps.
- **Password input inside a custom form layout**: use [Password strength](/arc/password-strength) or [Password field](/arc/password-field) directly.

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

<SignupForm Title="Create your Northwind account"
            Subtitle="Start with a 14-day team trial. No credit card required."
            OnAccountCreated="@HandleAccountCreated" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var signup = new SignupForm
{
    Title = "Create your workspace account",
    Subtitle = "Start with a 14-day Pro trial. No credit card required.",
    OnAccountCreated = (fullName, email) => authService.RegisterAsync(fullName, email),
};
```

### Anatomy and validation

1. **Header**: renders `Title` and `Subtitle`.
2. **Fields**:
   - `"Full name"` `Input` (prefilled `"Jordan Rivera"`).
   - `"Work email"` `Input` (`InputType = "email"`, prefilled `"jordan@northstar.dev"`).
   - `"Password"` `PasswordField` (prefilled `"N0rthstar!2026"`) paired with a live `PasswordStrength` (`ShowLabel = true`) indicator.
   - `"I agree to the Terms of Service and Privacy Policy"` `Checkbox` (`true` by default).
3. **Validation rules**: clicking `"Create account"` checks in order:
   - Non-empty full name (`"Please enter your name."`).
   - Non-empty email containing `@` (`"Please enter a valid work email."`).
   - Password length of at least 8 characters (`"Password must be at least 8 characters."`).
   - Accepted terms checkbox (`"You must accept the terms to continue."`).
4. **Created state**: on success, invokes `OnAccountCreated(trimmedName, trimmedEmail)` and renders `"Account created"`, `"Welcome aboard, {fullName}! Verification sent to {email}."`, and `"Create another"` to reset back to the form.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Password strength segments update dynamically on every keystroke, while validation alerts and the `"Account created"` confirmation transition inherit `ArcThemeManager.MotionLevel` from `PasswordStrength`, `Checkbox`, `Alert`, and `Button`.

## Accessibility and keyboard

- **Live status announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces validation errors and account creation (`"Account created for {fullName}"`).
- **Labeled controls**: every input carries an explicit field label, the email field specifies `InputType = "email"`, and the terms `Checkbox` exposes its label directly for click and screen-reader activation.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves sequentially through Full name, Work email, Password, the password visibility button, Terms checkbox, and `"Create account"`; `Space` toggles the checkbox and `Enter` or `Space` activates buttons.

## API reference

Public properties and callbacks on `SignupForm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Start with a 14-day Pro trial. No credit card required."` | Secondary descriptive text displayed beneath `Title`. |
| `Title` | `string` | `"Create your workspace account"` | Primary heading displayed at the top of the registration card. |
| `OnAccountCreated` | `Action<string, string>?` | `null` | Invoked with `(fullName, email)` after all registration checks pass. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Password strength](/arc/password-strength): Live strength meter primitive embedded under the password input.
- [Sign in](/arc/sign-in): Companion single-column sign-in card with remember-me and forgot-password flow.
- [Multi-step form](/arc/multi-step-form): Four-step workspace setup wizard for post-signup provisioning.
- [Login](/arc/login): Interactive auth showcase featuring `SignupForm` in `Sign up` mode.
- [Two-factor setup](/arc/two-factor-setup): Post-registration 2FA security enrollment flow.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/SignupForm.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
