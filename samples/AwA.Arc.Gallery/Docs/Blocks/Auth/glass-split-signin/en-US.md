---
title: "Glass split sign in"
summary: "A split sign in card with fanned clear glass panes over soft blue-violet, coral and amber fields, a testimonial and a complete email, password and provider form."
---

<Demo name="Glass split sign in" />

## When to use

`GlassSplitSignIn` — A split sign in card with fanned clear glass panes over soft blue-violet, coral and amber fields, a testimonial and a complete email, password and provider form.

- Use when you need a split sign in card with fanned clear glass panes over soft blue-violet, coral and amber fields, a testimonial and a complete email, password and provider form.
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

`GlassSplitSignIn` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-control`, `--arc-radius-surface`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-controls`, `aria-describedby`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Official Arc UI split sign-in card pairing a Cycles-inspired fanned clear glass panes visual (rendered procedurally on DrawingSurface or via custom light/dark image override) and calm lower-left testimonial beside a complete email, password, and OAuth sign-in form.

## API reference

Public properties and callbacks on `GlassSplitSignIn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Author` | `GlassSplitAuthor?` | `GlassSplitAuthor` | Author attribution displayed beneath Quote. |
| `Brand` | `string` | `"Halden"` | Product name shown beside the mark, in the footnote, and in signed-in confirmation. |
| `DefaultEmail` | `string` | `"maya@northwind.com"` | Initial prefilled email for a returning user. Pass an empty string for a blank field. |
| `Description` | `string?` | `"Welcome back. Pick up where your team left off."` | Concise subtitle displayed beneath the heading; null or empty hides it. |
| `Image` | `GlassSplitImage?` | `null` | Optional custom light/dark portrait image override. When null, renders procedural Cycles-inspired glass panes. |
| `Quote` | `string?` | `"We moved four teams onto Halden in a week. Reviews that took days now close before lunch."` | Testimonial displayed over the calm lower-left of the glass panel from 760px; null or empty hides it. |
| `ShowQuote` | `bool` | `true` | Controls whether the testimonial overlay is shown on wide viewports. |
| `Title` | `string` | `"Sign in to Halden"` | Primary form heading (28px display scale). |
| `Providers` | `IReadOnlyList<string>` | `2 items` | Ordered provider identifiers (e.g. `google`, `github`). Pass an empty list to hide providers and divider. |
| `Logo` | `Node?` | `null` | Optional custom brand mark. Defaults to the Halden layered-panes SVG mark. |
| `OnCreateAccount` | `Action?` | `null` | Invoked when the user clicks `Create an account` in the footnote. |
| `OnForgotPassword` | `Action?` | `null` | Invoked when the user clicks `Forgot password?`; the polite footnote confirms a reset link was sent. |
| `OnProvider` | `Func<string, Task>?` | `null` | Async OAuth provider callback. Throw an exception to display its message under Password. When null, simulates a brief provider sign-in flow showing a spinner on the active button while disabling sibling actions. |
| `OnSignIn` | `Func<GlassSplitCredentials, Task>?` | `null` | Async sign-in callback invoked after client validation passes. Throw an exception to display its message under Password. When null, simulates a 0.9s request rejecting `"password"` and accepting any 8+ character password. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root section. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GlassSplitAuthor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `Avatar` | `string?` | `—` | Text data supplied by the consuming application. |

### `GlassSplitCredentials` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Password` | `string` | `—` | Text data supplied by the consuming application. |

### `GlassSplitImage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Light` | `string` | `—` | Text data supplied by the consuming application. |
| `Dark` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Login](/arc/login): Sign in and sign up pages, from a compact code card to full screen split and immersive layouts.
- [Onboarding illustration](/arc/onboarding-illustration): A compact first-run card whose line drawing morphs from an empty box to files, a team and a badge as people step through it.
- [OTP input](/arc/otp-input): A six digit verification flow with paste support and keyboard navigation.
- [Multi-step form](/arc/multi-step-form): A short form asked one step at a time in a card, with a progress list, Back and Continue, checks before each step, and a success state at the end.
- [Two-factor setup](/arc/two-factor-setup): Turn on two-factor sign-in: choose an authenticator app or text messages, scan a real QR code, confirm a six-digit code and save backup codes.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
