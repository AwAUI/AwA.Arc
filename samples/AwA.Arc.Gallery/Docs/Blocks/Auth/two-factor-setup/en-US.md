---
title: "Two-factor setup"
summary: "Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes."
---

<Demo name="Two-factor setup" />

## When to use

`TwoFactorSetup` — Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

- Use when you need turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.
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

Public properties and callbacks on `TwoFactorSetup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccountEmail` | `string` | `"maya@acme.dev"` | Text value controlling the component's account email content. |
| `Issuer` | `string` | `"ArcCloud"` | Text value controlling the component's issuer content. |
| `TotpSecret` | `string` | `"JBSW Y3DP EHPK 3PXP"` | Text value controlling the component's totp secret content. |
| `RecoveryCodes` | `IReadOnlyList<string>` | `8 items` | Collection or structured recovery codes data consumed by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login](/arc/login): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](/arc/onboarding-illustration): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](/arc/otp-input): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](/arc/multi-step-form): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Magic link sign-in](/arc/magic-link-sign-in): Passwordless sign-in by email link: enter an address, check your inbox with a resend countdown, and send a fresh link when one has expired.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/TwoFactorSetup.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
