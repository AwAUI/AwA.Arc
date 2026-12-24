---
title: "Glass split sign in"
summary: "A split sign-in card pairing procedural Cycles-inspired glass panes and a customer testimonial with a complete email, password, and OAuth form."
---

<Demo name="Glass split sign in" />

## When to use

`GlassSplitSignIn` delivers a production-ready split-screen authentication card that pairs an optical glass artwork panel and optional customer testimonial on the left with a full email, password, and OAuth sign-in flow on the right. Out of the box it renders procedural fanned glass panes on a `DrawingSurface`, validates email and password inputs with spring-disclosed error messages, and simulates async authentication until you attach your own backend handlers.

- **SaaS and developer tool entry pages**: present a high-craft branded welcome surface alongside social proof from a customer quote and an immediately interactive login form.
- **Products supporting both SSO and credentials**: configure ordered OAuth providers (`google`, `github`, or custom provider keys) above a classic email-and-password form with a show/hide toggle and forgot-password flow.
- **Custom brand imagery with dark-mode parity**: override the procedural glass artwork with light and dark portrait assets via `Image` (`GlassSplitImage`) while keeping the calm lower-left testimonial zone intact.
- **Prototype-to-production authentication flows**: test validation, loading spinners, inline error states, and the animated signed-in checkmark immediately using the built-in simulated delays, then plug in `OnSignIn` and `OnProvider`.

## When not to use

- **Compact modal or embedded card without a media panel**: use [Sign in](/arc/sign-in) or [Login centered](/arc/login-centered) when you only need a single-column form card.
- **Passwordless email-only flows**: use [Magic link sign-in](/arc/magic-link-sign-in) for one-time inbox links or [OTP input](/arc/otp-input) for six-digit verification codes.
- **New account registration**: use [Sign up form](/arc/signup-form) when collecting full name, password strength feedback, and terms acceptance.
- **Feature highlights alongside login**: use [Login split](/arc/login-split) when the left column should showcase product bullet points rather than glass artwork.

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

<GlassSplitSignIn Brand="Northwind"
                  Title="Sign in to Northwind"
                  Description="Pick up where your team left off."
                  DefaultEmail="maya@northwind.com"
                  Providers='@(["google", "github"])'
                  Quote="We moved four teams onto Northwind in a week. Reviews that took days now close before lunch."
                  Author='@(new GlassSplitAuthor("Sofia Ramirez", "Head of Product, Northwind"))'
                  OnSignIn="@HandleSignInAsync"
                  OnProvider="@HandleProviderAsync" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var signIn = new GlassSplitSignIn
{
    Brand = "Northwind",
    Title = "Sign in to Northwind",
    Description = "Welcome back. Pick up where your team left off.",
    DefaultEmail = "maya@northwind.com",
    Providers = ["google", "github"],
    OnSignIn = async credentials =>
    {
        await authService.SignInWithPasswordAsync(credentials.Email, credentials.Password);
    },
    OnProvider = async provider =>
    {
        await authService.StartOAuthAsync(provider);
    },
    OnForgotPassword = () => emailService.TriggerResetToast(),
    OnCreateAccount = () => router.Navigate("/signup"),
};
```

### Anatomy

1. **Media panel (`arc-glass-split-media`)**: renders either custom light/dark artwork from `Image` or four fanned bevelled clear glass panes over luminous blue-violet, coral, and amber color fields via `DrawingSurface`.
2. **Testimonial overlay (`arc-glass-split-quote`)**: anchored to the lower-left of the media panel (`max-w-[264px]`) on viewports `760px` and wider when `ShowQuote` is `true` and `Quote` is non-empty, paired with `Author` avatar/initials, name, and role.
3. **Brand header (`arc-glass-split-brand`)**: renders `Logo` (or the default Halden layered-panes SVG mark) alongside `Brand`.
4. **Provider row (`arc-glass-split-providers`)**: renders a 1- or 2-column grid of secondary OAuth buttons (`Google` and `GitHub` carry built-in CC0 marks; any custom provider string formats as a capitalized label) above an `"or continue with email"` divider. Setting `Providers` to an empty list hides both the grid and divider.
5. **Credential form (`arc-glass-split-form`)**: email input, password input with `"Forgot password?"` link and show/hide toggle (`ArcBlurSwap` icon), spring-animated inline error slots (`ArcSpringDisclosure`), and a full-width primary `Sign in` button.
6. **Live footnote and legal notice**: `aria-live="polite"` footnote switches smoothly via `ArcBlurSwap` between `"New to {Brand}? Create an account"` and reset-link confirmation; legal terms appear at the bottom of the form column.
7. **Signed-in confirmation (`arc-glass-split-signed-in`)**: displays a `48x48` `DrawingSurface` hairline-ring checkmark, `"You're signed in"`, the authenticated email or provider label, and a `"Sign out / Try again"` reset button.

### Validation, simulation, and states

- **Client validation**: submitting checks for a non-empty valid email (`"Enter your email address."` / `"Enter a valid email address."`) and an 8+ character password (`"Enter your password."` / `"Password must be at least 8 characters."`), focusing the first invalid field and clearing errors as the user edits.
- **Busy state**: while `OnSignIn` or `OnProvider` is awaiting, the active button shows its loading spinner and sibling inputs/buttons are disabled so duplicate submissions cannot occur.
- **Error propagation**: throwing an `Exception` from `OnSignIn` or `OnProvider` displays `ex.Message` in the inline disclosure under the password field.
- **Built-in preview simulation**: when `OnSignIn` is `null`, submitting simulates a `900ms` request that rejects `"password"` (`"That email and password don't match."`) and accepts any other 8+ character password. When `OnProvider` is `null`, clicking a provider simulates a `650ms` redirect into the signed-in state.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-radius-control`, `--arc-radius-surface`, `--arc-scrim`, `--arc-surface`

### Responsive behavior

- Uses Tailwind container queries (`@container` on the root) so layout adapts to the host container width rather than the viewport.
- At `760px` and above (`@[760px]`), renders a two-column `grid-cols-2` shell (`max-w-[1200px]`, `min-h-[720px]`) with full-height glass artwork and the lower-left testimonial; at `1080px` and above, side padding expands to `px-16`.
- Below `760px` (`@max-[759px]`), collapses to a single column with a `112px` top artwork strip and hides the testimonial overlay to keep the form above the fold.

## Motion

- **Stage crossfade**: transitioning between the form and signed-in stages triggers an outgoing exit (`170ms` on **Full**, `135ms` on **Reduced**) paired with an incoming stage animation, or snaps immediately when `ArcThemeManager.MotionLevel` is **Off**.
- **Checkmark ring draw**: entering the signed-in state waits `90ms` and then drives a `DrawingSurface` ring-and-tick stroke animation over `UIClock` using `ArcMotionPresets.Smooth`; under **Reduced** or **Off**, the completed checkmark renders immediately.
- **Micro-interactions**: inline validation errors expand and collapse via `ArcSpringDisclosure` (`ArcSpring.Smooth` / `ArcSpring.Quick`), while the password visibility glyph and footnote confirmation swap via `ArcBlurSwap`.

## Accessibility and keyboard

- **Landmarks and live regions**: the root uses `Role.Region` with `aria-label` set to `Title` (falling back to `"Sign in"`). A `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces sign-in completion, validation errors, and reset-link confirmation.
- **Field semantics**: email and password labels bind explicitly to their inputs via `For`, and invalid fields set `aria-invalid="true"` and `aria-describedby` pointing to the inline error slot.
- **Password toggle**: the reveal button exposes `aria-pressed`, `aria-controls` pointing to the password input ID, and switches `aria-label` between `"Show password"` and `"Hide password"`.
- **Keyboard support**: `Tab` / `Shift+Tab` moves through providers, email, `"Forgot password?"`, password, reveal toggle, `Sign in`, and `"Create an account"`; pressing `Enter` in the email or password input submits the form.

## API reference

Public properties and callbacks on `GlassSplitSignIn`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Author` | `GlassSplitAuthor?` | `GlassSplitAuthor` (`"Sofia Ramirez"`, `"Head of Product, Northwind"`) | Author attribution displayed beneath `Quote`. |
| `Brand` | `string` | `"Halden"` | Product name shown beside the brand mark, in the footnote, and in the signed-in confirmation. |
| `DefaultEmail` | `string` | `"maya@northwind.com"` | Initial prefilled email for a returning user. Pass an empty string for a blank field. |
| `Description` | `string?` | `"Welcome back. Pick up where your team left off."` | Concise subtitle displayed beneath the heading; `null` or empty hides it. |
| `Image` | `GlassSplitImage?` | `null` | Optional custom light/dark portrait image override. When `null`, renders procedural Cycles-inspired glass panes. |
| `Quote` | `string?` | `"We moved four teams onto Halden in a week. Reviews that took days now close before lunch."` | Testimonial displayed over the lower-left of the glass panel from `760px`; `null` or empty hides it. |
| `ShowQuote` | `bool` | `true` | Controls whether the testimonial overlay is shown on wide viewports. |
| `Title` | `string` | `"Sign in to Halden"` | Primary form heading (`28px` display scale) and region accessible name. |
| `Providers` | `IReadOnlyList<string>` | `["google", "github"]` | Ordered provider identifiers. Pass an empty list to hide the provider buttons and divider. |
| `Logo` | `Node?` | `null` | Optional custom brand mark. Defaults to the Halden layered-panes SVG mark. |
| `OnCreateAccount` | `Action?` | `null` | Invoked when the user clicks `Create an account` in the footnote. |
| `OnForgotPassword` | `Action?` | `null` | Invoked when the user clicks `Forgot password?`; the footnote confirms a reset link was sent. |
| `OnProvider` | `Func<string, Task>?` | `null` | Async OAuth provider callback. Throw an exception to display its message under Password; `null` simulates a `650ms` flow. |
| `OnSignIn` | `Func<GlassSplitCredentials, Task>?` | `null` | Async sign-in callback invoked after client validation passes. Throw an exception to display its message under Password; `null` simulates a `900ms` flow. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root section. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GlassSplitAuthor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Full display name of the testimonial author. |
| `Role` | `string` | `—` | Job title and company shown beneath the author's name. |
| `Avatar` | `string?` | `null` | Optional image URL (`http://`, `https://`, `/`, `data:`) or short initials override; defaults to derived initials. |

### `GlassSplitCredentials` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Email` | `string` | `—` | Trimmed email address entered by the user. |
| `Password` | `string` | `—` | Password string entered by the user. |

### `GlassSplitImage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Light` | `string` | `—` | Image source path or URL used when the active appearance is Light. |
| `Dark` | `string` | `—` | Image source path or URL used when the active appearance is Dark (falls back to `Light` if blank). |

## Related

- [Login](/arc/login): Interactive auth layout showcase switching across Compact, Centered, Split, and Immersive compositions.
- [Login split](/arc/login-split): Two-column split sign-in layout pairing product highlights and customer proof beside the form.
- [Login immersive](/arc/login-immersive): Full-bleed atmospheric backdrop sign-in card with translucent glass styling.
- [Sign in](/arc/sign-in): Standalone single-column email and password sign-in card with forgot-password flow.
- [Sign up form](/arc/signup-form): Account registration card with password strength meter and terms acceptance.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn/GlassSplitArtworkPainter.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/GlassSplitSignIn/GlassSplitMarks.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
