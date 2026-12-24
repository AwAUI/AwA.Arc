---
title: "Password field"
summary: "Masked credential input built on Input with an inline eye toggle button, aria-pressed state, and ControlSize presets."
---

<Demo name="Preview" />

## When to use

`PasswordField` collects an existing password, passphrase, or secret credential that a user types or pastes—such as sign-in forms, re-authentication prompts before sensitive account changes, and database or SMTP credential fields in admin settings. It composes `Input` with `InputType="password"` by default and places an accessible eye toggle button in the `Trailing` slot so users can inspect what they typed before submitting.

- **Account sign-in and billing portals**: stack an email [Input](/arc/input) and a `PasswordField` inside [Form & item](/arc/form) (`FormItem`), allowing mobile or long-passphrase users to verify characters before pressing Enter.
- **Re-authentication for sensitive operations**: verify the user's current password before changing payout accounts, rotating API keys, or deleting a workspace.
- **Admin credential settings**: mask SMTP passwords, webhook secrets, or proxy credentials on screen while letting operators reveal them briefly to verify a paste.
- **Confirming a password in a change flow**: pair a second `PasswordField` beneath [Password strength](/arc/password-strength) to confirm the chosen secret.

## When not to use

- **Choosing a new password with complexity feedback**: pair `PasswordField` with [Password strength](/arc/password-strength) so users see real-time 0–4 complexity scoring as they type.
- **Non-secret text such as usernames, emails, or workspace IDs**: use [Input](/arc/input), which keeps characters visible by default.
- **Generated tokens or recovery keys that users copy out**: use [Input](/arc/input) with `ReadOnly="true"` and [Copy button](/arc/copy-button); masked fields hinder verification and copying.
- **One-time verification codes from an authenticator or SMS**: use [OTP input](/arc/otp-input) or [Input](/arc/input).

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

<FormItem Label="Password" For="signin-password" Required="true" Error="@_error.Value">
    <PasswordField Id="signin-password"
                   Value="@_password.Value"
                   Invalid="@(!string.IsNullOrEmpty(_error.Value))"
                   ValueChanged="v => { _password.Value = v; _error.Value = null; }"
                   Placeholder="Enter password..." />
</FormItem>

@code {
    readonly State<string> _password = new("ArcSpring#2026");
    readonly State<string?> _error = new((string?)null);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var secret = new State<string>("");

new PasswordField
{
    Id = "signin-password",
    Value = secret.Value,
    ValueChanged = v => secret.Value = v,
    Placeholder = "Enter password...",
    Size = ControlSize.Medium,
};
```

### Sizes & States

`PasswordField` forwards `Size` (`Small` 36 px, `Medium` 44 px default, `Large` 50 px), `Invalid`, and `Disabled` directly to the underlying `Input` and disables the trailing reveal toggle alongside the text box when `Disabled="true"`.

<Demo name="Sizes & States" />

## Anatomy and states

### Anatomy

1. **Inner `Input` shell** (`arc-input`): renders the standard `FieldVariant.Outline` chrome sized by `Size` (`ControlSize.Small`, `Medium`, or `Large`) and forwards `Id` and `Rest` attributes to the underlying `<input>`.
2. **Masked / revealed input**: toggles `InputType` between `"password"` (default) and `"text"` when the user activates the reveal button.
3. **Reveal toggle button** (`data-slot="arc-password-toggle"`): a compact `size-7 -mr-1` icon button placed in `Input.Trailing` displaying `ArcIcons.Eye` when masked (`aria-pressed="false"`) and `ArcIcons.EyeOff` when revealed (`aria-pressed="true"`).

### Interaction states

- **Masked vs. revealed**: controlled internally via `State<bool>`; defaults to masked (`false`) on mount so credentials stay hidden on shared or recorded screens.
- **Invalid** (`Invalid`): applies `--arc-danger` border styling and sets `aria-invalid="true"` on the inner input.
- **Disabled** (`Disabled`): disables both the text input and the reveal toggle button while dimming the frame (`opacity-50`).

### Content guidelines and best practices

- On sign-in screens, return a generic error message (`"The email or password is incorrect."`) rather than hinting which field was wrong, and avoid enforcing new-password complexity rules during sign-in.
- Clear the password `State<string>` from memory as soon as the sign-in request finishes.
- Wrap `PasswordField` in [Form & item](/arc/form) (`FormItem`) or [Form field](/arc/form-field) so `<label for="...">` and error alerts are linked accessibly.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Border, hover, and focus transitions inherit `Input`'s smooth `border-color` and `box-shadow` transitions.
- Toggling visibility switches the icon (`Eye` / `EyeOff`) and input masking immediately for predictable feedback.

## Accessibility and keyboard

- The reveal toggle button sets `aria-label` to `"Show password"` when masked and `"Hide password"` when revealed, paired with `aria-pressed="true"` / `"false"`.
- `Invalid="true"` sets `aria-invalid="true"` on the inner `<input>`.
- Provide `Id` paired with `FormItem.For` / `Field.For` (or pass `aria-label` via `Rest`) so screen readers announce the field's purpose clearly.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the password input, the trailing reveal toggle button, and adjacent controls. |
| `Enter` / `Space` (on reveal toggle) | Toggles password visibility between masked and plain text and updates `aria-pressed`. |
| Text & clipboard keys | Standard masked input editing, selection, and paste shortcuts (skipped when `Disabled` is `true`). |

## API reference

Public properties and callbacks on `PasswordField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables both the text input and the trailing reveal toggle button. |
| `Id` | `string?` | `null` | Element ID forwarded to the inner `<input>` for label association. |
| `Invalid` | `bool` | `false` | Applies danger border styling and sets `aria-invalid="true"`. |
| `Placeholder` | `string?` | `null` | Muted hint text shown when the field is empty. |
| `Size` | `ControlSize` | `Medium` | Control height preset (`Small`, `Medium`, or `Large`). |
| `Value` | `string?` | `null` | Current password string. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked on input events with the latest password string. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the underlying `Input` shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the inner `<input>` element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px height (`--arc-control-sm`) with 13 px text. |
| `Medium` | `1` | Default 44 px height (`--arc-control-md`) with 14 px text. |
| `Large` | `2` | Prominent 50 px height (`--arc-control-lg`) with 15 px text. |

## Related

- [Password strength](/arc/password-strength): Four-segment meter that scores password complexity live (`0..4`).
- [Input](/arc/input): General single-line text field for non-secret values.
- [OTP input](/arc/otp-input): Segmented verification code input for 2FA and email confirmation codes.
- [Form & item](/arc/form): Form wrapper providing `<label>` association, required indicators, and submit orchestration.

## Source

- `src/AwA.Arc.Primitives/TextFields/PasswordField.cs`
- NuGet package: `AwAUI.Arc`
