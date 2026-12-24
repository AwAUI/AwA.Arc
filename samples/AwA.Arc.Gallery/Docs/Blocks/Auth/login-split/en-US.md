---
title: "Login split"
summary: "Two-column split sign-in layout pairing high-contrast product highlights and a customer quote beside the embedded SignIn form."
---

<Demo name="Login split" />

## When to use

`LoginSplit` pairs a high-contrast dark brand column (`bg-foreground text-background`) on the left with an embedded [Sign in](/arc/sign-in) surface on the right inside a responsive two-column `BlockParts.Shell`. The brand column presents your product name, three trust/capability highlights, and a customer testimonial card (`Quote`, `QuoteAuthor`, `QuoteRole`), while the right column tracks active sign-in confirmation via a live session badge.

- **B2B SaaS and developer platform login pages**: reinforce enterprise readiness (SOC 2, edge latency, RBAC) and customer proof right beside the credential form.
- **Full-width desktop auth portals**: automatically splits `50/50` from the `md` breakpoint (`grid-cols-1 md:grid-cols-2`, `min-h-[440px]`) and stacks cleanly on narrow viewports.
- **Composable sign-in integration**: reuses `SignIn` inside the right column and hooks `OnSignedIn` and `OnSignedOut` to show `"Session active: {email}"` feedback immediately and clear it on sign-out.

## When not to use

- **Procedural optical glass artwork beside the form**: use [Glass split sign in](/arc/glass-split-signin) when you want fanned `DrawingSurface` glass panes, OAuth provider buttons, and async `OnSignIn` / `OnProvider` callbacks.
- **Single-column centered auth cards**: use [Login centered](/arc/login-centered) or [Sign in](/arc/sign-in) when there is no room for a brand/proof column.
- **Atmospheric full-bleed backdrop**: use [Login immersive](/arc/login-immersive) for a single frosted glass card over a backdrop.
- **New account registration**: use [Sign up form](/arc/signup-form) for sign-up fields and password strength rules.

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

<LoginSplit BrandName="Northwind Cloud"
            Quote="Switching our developer console to Northwind cut onboarding from three days to fifteen minutes."
            QuoteAuthor="Elena Vance"
            QuoteRole="VP of Engineering, Northstar" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var splitLogin = new LoginSplit
{
    BrandName = "Northwind Cloud",
    Quote = "\"Onboarding dropped from three days to fifteen minutes after migrating to Arc.\"",
    QuoteAuthor = "Elena Vance",
    QuoteRole = "VP of Engineering, Northstar",
    Class = "max-w-4xl mx-auto",
};
```

### Anatomy and responsive layout

1. **Shell container (`arc-block-login-split`)**: wraps a `grid-cols-1 md:grid-cols-2 min-h-[440px]` grid inside `BlockParts.Shell`.
2. **Left brand and proof column**: uses `bg-foreground text-background` with `p-7` padding and three stacked regions:
   - Brand lockup (`ArcIcons.Sparkles` inside a `bg-accent` badge + `BrandName`).
   - Value proposition headline (`"Ship reliable interfaces faster with built-in telemetry and auth."`) and three icon highlight rows (`ShieldCheck`, `Zap`, `Users`).
   - Bordered quote panel (`border-background/15 bg-background/5`) rendering `Quote`, a small `Avatar` derived from `QuoteAuthor`, `QuoteAuthor`, and `QuoteRole`.
3. **Right form column**: centers an embedded `SignIn` instance (`Title = "Welcome back"`, `Subtitle = "Sign in to manage projects, keys, and deployments."`, borderless styling), displays a `BadgeVariant.Success` `"Session active: {email}"` indicator when `OnSignedIn` fires, and clears it when `OnSignedOut` fires.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Column stacking at the `md` breakpoint is CSS-driven; form interactions, forgot-password transitions, and badge updates delegate to the embedded `SignIn` and `Badge` primitives under `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Contrast**: the left column pairs `bg-foreground` and `text-background` tokens to maintain readable contrast in both Light and Dark appearances.
- **Delegated form accessibility**: all input labels, invalid field states, `Remember me` checkbox semantics, `"Forgot password?"` toggling, and `BlockAnnouncer` live announcements are handled by the embedded `SignIn` block.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves directly through the right-hand `SignIn` email, password, `"Remember me"`, `"Forgot password?"`, and `"Sign in"` controls.

## API reference

Public properties on `LoginSplit`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Platform"` | Product or brand name rendered beside the brand mark in the left column. |
| `Quote` | `string` | `"\"Switching our developer console to Arc cut our onboarding setup time from three days to fifteen minutes.\""` | Customer testimonial copy rendered inside the left-column proof card. |
| `QuoteAuthor` | `string` | `"Elena Vance"` | Author name displayed beside the small `Avatar` beneath the quote. |
| `QuoteRole` | `string` | `"VP of Engineering, Northstar"` | Author role or company line displayed beneath `QuoteAuthor`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Glass split sign in](/arc/glass-split-signin): Split sign-in card with procedural glass artwork, OAuth providers, and async callbacks.
- [Sign in](/arc/sign-in): Standalone email and password form embedded inside the right column of `LoginSplit`.
- [Login](/arc/login): Interactive auth layout showcase across Compact, Centered, Split, and Immersive modes.
- [Login centered](/arc/login-centered): Centered sign-in card with SSO buttons and magic-link toggle.
- [Login immersive](/arc/login-immersive): Full-bleed atmospheric backdrop sign-in card.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginSplit.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
