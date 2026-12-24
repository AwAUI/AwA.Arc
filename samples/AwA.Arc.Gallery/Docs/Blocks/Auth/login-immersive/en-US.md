---
title: "Login immersive"
summary: "Full-bleed atmospheric backdrop sign-in layout featuring a translucent frosted glass card, operational status badge, credentials form, and passkey trigger."
---

<Demo name="Login immersive" />

## When to use

`LoginImmersive` frames authentication inside a full-bleed atmospheric backdrop (`.arc-app-immersive-bg`) with a centered translucent glass card (`bg-surface/90`, `backdrop-blur-md`, `shadow-floating`). It pairs brand identity and a live operational badge with an email/password form and a one-click Passkey action.

- **Consumer-facing or creative studio apps**: set an expressive mood on the sign-in route using `BrandName` and `Headline` while keeping credentials centered and legible.
- **Workspaces offering Passkey alongside password sign-in**: expose a secondary `Passkey` button (`ArcIcons.Fingerprint`) directly next to the primary `Sign in` button.
- **Status-transparent cloud consoles**: surface the built-in `"All systems operational"` status badge inside the card header so users see service health before signing in.

## When not to use

- **Editorial split layouts with a customer testimonial**: use [Glass split sign in](/arc/glass-split-signin) or [Login split](/arc/login-split) when pairing the form with an adjacent artwork or highlights column.
- **Minimal OAuth + magic-link toggle card**: use [Login centered](/arc/login-centered) when you need GitHub/Google SSO buttons instead of a Passkey button.
- **Compact embedded card without atmospheric chrome**: use [Sign in](/arc/sign-in) for a lightweight card with `"Remember me"` and `"Forgot password?"`.
- **Passwordless email-only authentication**: use [Magic link sign-in](/arc/magic-link-sign-in) or [OTP input](/arc/otp-input).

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

<LoginImmersive BrandName="Northwind Studio"
                Headline="Welcome back to your workspace"
                Class="min-h-[540px]" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var immersiveLogin = new LoginImmersive
{
    BrandName = "Northwind Studio",
    Headline = "Step back into your workspace",
    Class = "min-h-[540px] w-full",
};
```

### Anatomy and states

1. **Backdrop container (`arc-block-login-immersive`)**: renders `.arc-app-immersive-bg` with `min-h-[440px]`, `p-10`, rounded surface corners, and a 1 px border.
2. **Translucent glass card**: constrained to `max-w-md` with `bg-surface/90`, `backdrop-blur-md`, `border-border/80`, and `shadow-floating`.
3. **Brand and status row**: left-aligned `ArcIcons.Sparkles` glyph and uppercase `BrandName` label beside a `BadgeVariant.Success` dot badge (`"All systems operational"`).
4. **Heading and credentials**: renders `Headline` (`text-xl font-semibold`), `"Passkey, SSO, or email credentials supported."` subtitle, `"Email"` `Input` (`maya@acme.dev` default), and `"Password"` `PasswordField` (`ArcDesign2026!` default).
5. **Action row and feedback**: side-by-side `"Sign in"` primary button and `"Passkey"` secondary button. Submitting checks that the email contains `@` and the password is at least 6 characters, showing an `AlertTone.Danger` or `AlertTone.Success` banner below the buttons.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Form feedback banners and button hover/press transitions follow standard AwAUI reactive rebuilds and inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**) from `Button`, `Input`, `PasswordField`, and `Alert`.

## Accessibility and keyboard

- **Status live region**: validation failures, authenticated session notices, and Touch ID passkey verifications are routed to a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) in sync with the visible `Alert`.
- **Field semantics**: email input sets `InputType = "email"`, and `PasswordField` supports keyboard-accessible masking and reveal controls with high-contrast OKLCH focus rings.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves across Email, Password, the password visibility button, `Sign in`, and `Passkey`; `Enter` or `Space` activates the focused button.

## API reference

Public properties on `LoginImmersive`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Studio"` | Product or brand name rendered in uppercase inside the glass card header. |
| `Headline` | `string` | `"Step back into your workspace"` | Primary headline copy displayed above the credential fields. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login](/arc/login): Interactive auth layout showcase across Compact, Centered, Split, and Immersive modes.
- [Login centered](/arc/login-centered): Centered card layout with GitHub/Google SSO buttons and magic-link toggle.
- [Glass split sign in](/arc/glass-split-signin): Split-screen glass artwork and testimonial sign-in card.
- [Login split](/arc/login-split): Two-column split sign-in layout with product highlights and customer quote.
- [Sign in](/arc/sign-in): Standalone email and password sign-in card with forgot-password mode.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginImmersive.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
