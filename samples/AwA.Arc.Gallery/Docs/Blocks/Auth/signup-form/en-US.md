---
title: "Sign up form"
summary: "Account creation form with password strength meter and terms acceptance."
---

<Demo name="Sign up form" />

## When to use

`SignupForm` — Account creation form with password strength meter and terms acceptance.

- Use when you need account creation form with password strength meter and terms acceptance.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.App` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `SignupForm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Subtitle` | `string` | `"Start with a 14-day Pro trial. No credit card required."` | Secondary descriptive text displayed beneath or beside the title. |
| `Title` | `string` | `"Create your workspace account"` | Primary title displayed by the component. |
| `OnAccountCreated` | `Action<string, string>?` | `null` | Invoked when the account created event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login](/arc/login): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](/arc/onboarding-illustration): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](/arc/otp-input): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](/arc/multi-step-form): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Two-factor setup](/arc/two-factor-setup): Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/SignupForm.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
