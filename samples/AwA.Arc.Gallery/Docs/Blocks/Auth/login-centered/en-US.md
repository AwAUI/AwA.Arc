---
title: "Login centered"
summary: "Centered sign-in card layout with GitHub and Google SSO buttons, email/password fields, and a magic-link mode toggle."
---

<Demo name="Login centered" />

## When to use

`LoginCentered` presents a focused `max-w-sm` authentication card centered inside a muted surface stage (`bg-surface-muted/40`). It combines a brand mark and heading, two side-by-side SSO buttons (`GitHub` and `Google`), an email/password form, and an inline toggle that switches between password entry and passwordless magic-link dispatch.

- **Single-page SaaS and cloud portals**: drop a centered, self-contained login card onto a dedicated `/login` route with `BrandName` customized to your product.
- **Workspaces offering SSO plus password or magic link**: give users one-click `GitHub` and `Google` buttons alongside a standard email form that adapts between password and magic-link submission.
- **Responsive embedded auth panels**: the `max-w-sm` card stays centered and readable inside full-screen pages, split containers, or wide tabs without extra layout scaffolding.

## When not to use

- **Two-column brand or testimonial layouts**: use [Glass split sign in](/arc/glass-split-signin) or [Login split](/arc/login-split) when pairing the form with glass artwork, product highlights, or customer quotes.
- **Full-bleed atmospheric backdrops**: use [Login immersive](/arc/login-immersive) when the card should float over a blurred gradient backdrop with a passkey trigger.
- **Standalone form without an outer stage frame**: use [Sign in](/arc/sign-in) when you want a bare card with `"Remember me"` and a multi-step `"Forgot password?"` screen.
- **Dedicated multi-stage magic link inbox flow**: use [Magic link sign-in](/arc/magic-link-sign-in) when you need the `"Check your inbox"`, resend cooldown, and expired-link states.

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

<LoginCentered BrandName="Northwind Cloud" Class="min-h-[520px]" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var centeredLogin = new LoginCentered
{
    BrandName = "Northwind Cloud",
    Class = "min-h-[520px] w-full",
};
```

### Anatomy and states

1. **Outer stage (`arc-block-login-centered`)**: centered flex container with a subtle muted background (`bg-surface-muted/40`), `rounded-surface`, border, and `p-8` padding.
2. **Card header**: `size-10` rounded-panel brand badge (`ArcIcons.Sparkles`), `"Sign in to {BrandName}"` heading, and `"Continue with SSO or your workspace email."` subtitle.
3. **SSO provider grid**: `grid-cols-2` row with `GitHub` and `Google` secondary buttons; clicking either sets an immediate success status (`"Signed in with GitHub SSO"` or `"Signed in with Google Workspace"`).
4. **Divider and credential fields**: `"or continue with email"` rule, `"Email address"` `Input` (prefilled `"maya@acme.dev"`), and `"Password"` `PasswordField` (prefilled `"ArcDesign2026!"`, hidden when magic-link mode is active).
5. **Primary action and mode toggle**: full-width primary button (`"Continue"` or `"Email magic link"`) followed by a ghost toggle button (`"Sign in with a magic link instead"` / `"Use password instead"`).
6. **Feedback banner**: submitting an empty or malformed email renders an `Alert` with `AlertTone.Danger` (`"Enter a valid email address first."`); valid submission displays an `AlertTone.Success` banner confirming sign-in or magic-link dispatch.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- State transitions between password mode, magic-link mode, and feedback alerts follow standard AwAUI reactive updates and inherit transition timing from `Button`, `Input`, `PasswordField`, and `Alert` according to `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Status announcements**: pairs visual `Alert` feedback with a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) so validation errors and sign-in confirmations are announced automatically.
- **Form semantics**: the email field sets `InputType = "email"`, and `PasswordField` manages masked input and visibility toggling with keyboard focus rings across all interactive buttons.
- **Keyboard flow**: `Tab` / `Shift+Tab` navigates across `GitHub`, `Google`, email, password (when visible), the primary action button, and the magic-link mode toggle; `Enter` or `Space` activates focused buttons.

## API reference

Public properties on `LoginCentered`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Cloud"` | Product or brand name rendered in the card heading (`"Sign in to {BrandName}"`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login](/arc/login): Interactive auth layout showcase across Compact, Centered, Split, and Immersive modes.
- [Login immersive](/arc/login-immersive): Translucent glass sign-in card over a full-bleed atmospheric backdrop.
- [Sign in](/arc/sign-in): Standalone email/password sign-in card with `"Remember me"` and `"Forgot password?"`.
- [Magic link sign-in](/arc/magic-link-sign-in): Multi-stage passwordless email link flow with resend countdown and expired state.
- [Glass split sign in](/arc/glass-split-signin): Split-screen glass artwork and testimonial sign-in card.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginCentered.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
