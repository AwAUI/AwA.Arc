---
title: "Login"
summary: "Interactive authentication showcase switching between Compact, Centered, Split, and Immersive compositions in Sign in or Sign up mode."
---

<Demo name="Login" />

## When to use

`Login` is a composite authentication showcase block that pairs a header bar and two `SegmentedControl` switches with a live preview stage. Users and designers can flip between four layout compositions (`Compact`, `Centered`, `Split`, and `Immersive`) and toggle between `Sign in` and `Sign up` flows without leaving the surface.

- **Design system and gallery previews**: demonstrate all four AwA.Arc authentication page compositions side by side in a single interactive shell.
- **Internal portals and template pickers**: allow workspace admins to preview which sign-in layout fits their organization branding before selecting an individual block.
- **Side-by-side sign-in vs. sign-up evaluation**: inspect how [Sign in](/arc/sign-in) and [Sign up form](/arc/signup-form) behave in both compact and centered stages.

## When not to use

- **Production application login route**: pick the specific block your route needs—[Sign in](/arc/sign-in), [Login centered](/arc/login-centered), [Login split](/arc/login-split), [Login immersive](/arc/login-immersive), or [Glass split sign in](/arc/glass-split-signin)—so users do not see a layout switcher chrome around your auth screen.
- **Account registration only**: embed [Sign up form](/arc/signup-form) directly when you only want new-user onboarding.
- **Passwordless inbox links or OTP codes**: use [Magic link sign-in](/arc/magic-link-sign-in) or [OTP input](/arc/otp-input).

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

<Login Class="max-w-5xl mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var showcase = new Login
{
    Class = "w-full max-w-5xl mx-auto",
};
```

### Anatomy and layout mapping

`Login` renders a `BlockParts.Shell` container (`arc-block-login`) composed of:

1. **Header bar**: displays the lock icon, `"Authentication layouts"` title, subtitle, and two small `SegmentedControl` switches for layout (`Compact`, `Centered`, `Split`, `Immersive`) and mode (`Sign in`, `Sign up`).
2. **Stage container (`p-5 bg-surface-muted/20`)**: renders the active block based on the `(layout, mode)` pair:

| Layout | Mode | Rendered component |
| --- | --- | --- |
| `compact` | `signin` | Centered `SignIn` card |
| `compact` | `signup` | Centered `SignupForm` card |
| `centered` | `signin` | `LoginCentered` |
| `centered` | `signup` | `SignupForm` inside a muted centered stage |
| `split` | `signin` / `signup` | `LoginSplit` |
| `immersive` | `signin` / `signup` | `LoginImmersive` |

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Layout and mode switching triggers a reactive `Component` rebuild; the `SegmentedControl` indicators and child auth blocks inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- **Controls**: both header switches use `SegmentedControl` with keyboard arrow navigation and `Tab` focus rings.
- **Delegated semantics**: each active stage (`SignIn`, `SignupForm`, `LoginCentered`, `LoginSplit`, `LoginImmersive`) provides its own `BlockAnnouncer` live region, field labels, and validation alerts.

## API reference

Public properties on `Login`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login centered](/arc/login-centered): Centered sign-in card with SSO providers, email/password fields, and magic-link toggle.
- [Login split](/arc/login-split): Two-column split sign-in layout with product highlights and testimonial.
- [Login immersive](/arc/login-immersive): Full-bleed atmospheric sign-in layout with translucent glass card.
- [Sign in](/arc/sign-in): Standalone email and password sign-in form with forgot-password view.
- [Sign up form](/arc/signup-form): Account creation form with password strength meter and terms checkbox.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/Login.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
