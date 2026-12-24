---
title: "Password strength"
summary: "Four-segment strength meter that evaluates password complexity (0–4) live with semantic color bars and an optional status label."
---

<Demo name="Preview" />

## When to use

`PasswordStrength` gives users real-time visual feedback while creating or rotating a password—such as workspace sign-up, account password changes, or password reset screens. Pair it directly beneath a [Password field](/arc/password-field) (or inside a [Form field](/arc/form-field)) to display four animated pill segments and a semantic status label (`Weak`, `Fair`, `Good`, `Strong`) driven by `EvaluateScore(string?)`.

- **Account sign-up and workspace onboarding**: help new owners choose a resilient passphrase before submitting the form, reducing failed validation round-trips.
- **Change-password and reset flows**: show immediate progress from `Weak` to `Strong` as the user satisfies length, mixed-case, numeric, and symbol criteria.
- **Pre-submit client validation helpers**: call the pure static `PasswordStrength.EvaluateScore(password)` helper in submit handlers or view models to enforce a minimum score threshold (e.g., `>= 3`).

## When not to use

- **Signing in to an existing account**: use [Password field](/arc/password-field) alone. Existing passwords should never be scored at sign-in, as older valid passwords could look weak and scoring leaks policy hints.
- **Generic progress or quota bars**: use [Progress](/arc/progress) for uploads, exports, or storage usage rather than a password-specific meter.
- **System-generated API keys or one-time secrets**: display read-only [Input](/arc/input) paired with [Copy button](/arc/copy-button), since users do not compose generated tokens.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<div class="flex flex-col gap-2.5 max-w-sm">
    <PasswordField Value="@_password.Value"
                   ValueChanged="v => _password.Value = v"
                   Placeholder="Create a strong password" />
    <PasswordStrength Password="@_password.Value" ShowLabel="true" />
</div>

@code {
    readonly State<string> _password = new("Arc2026!");
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var pw = new State<string>("Arc2026!");

new Div
{
    Class = "flex flex-col gap-2.5 max-w-sm",
    Children =
    [
        new PasswordField
        {
            Value = pw.Value,
            ValueChanged = v => pw.Value = v,
            Placeholder = "Create a strong password",
        },
        new PasswordStrength
        {
            Password = pw.Value,
            ShowLabel = true,
        },
    ],
};
```

## Anatomy and states

### Anatomy

1. **Root status container** (`data-slot="arc-password-strength"`, `role="status"`): wraps the bar track and optional caption, exposing `data-score="0"` through `"4"`.
2. **Four pill segments** (`data-slot="arc-password-strength-bars"`, `aria-hidden="true"`): four equal-width `h-1.5 rounded-pill bg-control-track` tracks whose inner fill bars expand smoothly to `w-full` when `index < score`.
3. **Semantic status caption** (`data-slot="arc-password-strength-label"`): rendered beneath the bars when `ShowLabel="true"` and `score > 0`, matching the active tier color.

### Scoring rules (`EvaluateScore`)

`PasswordStrength.EvaluateScore(string? password)` computes a `0..4` integer deterministically on the client:

| Score | Label | Bar & text tone | Criteria & clamping |
| --- | --- | --- | --- |
| `0` | *(hidden)* | Track only (`bg-control-track`) | `password` is `null` or empty (`""`). |
| `1` | `Weak` | Danger (`bg-danger` / `text-danger`) | Non-empty password meeting 0 or 1 criteria (length `>= 8`, mixed upper+lower, digit, symbol). |
| `2` | `Fair` | Warning (`bg-warning` / `text-warning`) | Meets 2 criteria, or length `< 6` (capped at `2` regardless of character variety). |
| `3` | `Good` | Success (`bg-success` / `text-success`) | Meets 3 criteria and length `>= 6`. |
| `4` | `Strong` | Success (`bg-success` / `text-success`) | Length `>= 8`, mixed upper+lower case, at least one digit, and at least one symbol. |

### Best practices

- Never disable the submit button solely because `EvaluateScore` is below `4`; instead, validate your server/account policy on submit and surface actionable messages via [Form & item](/arc/form) (`FormItem.Error`) or [Form field](/arc/form-field).
- Keep `ShowLabel="true"` in user-facing forms so color is always paired with explicit text (`Weak`, `Fair`, `Good`, `Strong`).
- Pair client scoring with server-side breach and policy checks when persisting new credentials.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-track`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-warning`

## Motion

- Each segment fill transitions both `width` and `background-color` over `300ms` (`transition-[width,background-color] duration-300`), while the caption text transitions color smoothly as the score changes.

## Accessibility and keyboard

- The root element uses `role="status"` so assistive technology is informed of live strength updates without stealing keyboard focus from the paired `PasswordField`.
- The decorative segment track carries `aria-hidden="true"` so screen readers announce the meaningful text label (`Weak`, `Fair`, `Good`, `Strong`) instead of four unlabeled divs.
- `PasswordStrength` is non-interactive and introduces no extra tab stops.

## API reference

Public properties and methods on `PasswordStrength`:

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Password` | `string?` | `null` | Password string evaluated on length, case mix, digits, and symbols (`0..4`). |
| `ShowLabel` | `bool` | `true` | Displays the semantic status label (`Weak`, `Fair`, `Good`, `Strong`) when `score > 0`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the `role="status"` container. |
| `EvaluateScore(string?)` | `static int` | `0..4` | Pure static helper returning the `0..4` strength score for custom validation logic. |

## Related

- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.
- [Input](/arc/input): Single-line text input for non-secret values.
- [Progress](/arc/progress): General-purpose progress indicator for uploads, exports, and multi-step completion.
- [Form field](/arc/form-field): Single-field wrapper with reserved validation message lines and live counters.

## Source

- `src/AwA.Arc.Primitives/TextFields/PasswordStrength.cs`
- NuGet package: `AwAUI.Arc`
