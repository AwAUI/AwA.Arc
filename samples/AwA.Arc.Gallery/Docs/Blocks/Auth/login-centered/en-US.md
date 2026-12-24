---
title: "Login centered"
summary: "Centered sign-in card layout with social OAuth providers and magic link fallback."
---

<Demo name="Login centered" />

## When to use

`LoginCentered` — Centered sign-in card layout with social OAuth providers and magic link fallback.

- Use when you need centered sign-in card layout with social OAuth providers and magic link fallback.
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

## Responsive and performance notes

- **Responsive**: Centered sign-in card layout with social OAuth providers and magic link fallback.

## API reference

Public properties and callbacks on `LoginCentered`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandName` | `string` | `"Arc Cloud"` | Product or brand name rendered by the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Login](/arc/login): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](/arc/onboarding-illustration): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](/arc/otp-input): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](/arc/multi-step-form): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Two-factor setup](/arc/two-factor-setup): Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/LoginCentered.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
