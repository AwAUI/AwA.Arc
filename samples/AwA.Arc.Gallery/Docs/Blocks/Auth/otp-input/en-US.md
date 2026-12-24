---
title: "OTP input"
summary: "A six-digit verification code flow with individual digit cells, auto-advance, numeric paste distribution, resend counter, and verified state."
---

<Demo name="OTP input" />

## When to use

`OtpInput` provides a self-contained six-digit one-time passcode verification card inside a `max-w-sm` `BlockParts.Shell`. Six monospace cells grouped `3–3` accept numeric digits, auto-advance focus as each digit is entered, distribute pasted full or partial codes cleanly, support full keyboard navigation (`ArrowLeft`, `ArrowRight`, `Home`, `End`, `Backspace`, `Enter`), validate length before invoking `OnVerify`, and transition into a `"Code verified"` confirmation screen.

- **Email or SMS verification codes**: confirm ownership of `Destination` right after sending a 6-digit code.
- **Two-factor login challenges**: collect a 6-digit authenticator code in a clean centered card with a `"Resend code"` counter.
- **Quick QA and preview demos**: use the built-in `"Paste {DemoCode}"` button (`"482916"` by default) to populate all six slots in one click.

## When not to use

- **Passwords or passphrases typed from memory**: use [Password field](/arc/password-field).
- **Passwordless confirmation links opened in an inbox**: use [Magic link sign-in](/arc/magic-link-sign-in).
- **Enrolling a new 2FA device with QR setup and backup codes**: use [Two-factor setup](/arc/two-factor-setup).
- **General single-line text input**: use [Input](/arc/input).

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

<OtpInput Destination="robin@northwind.dev"
          DemoCode="482916"
          OnVerify="@HandleCodeVerified" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var otp = new OtpInput
{
    Destination = "robin@northwind.dev",
    DemoCode = "482916",
    OnVerify = code => authService.VerifyOtpAsync(code),
};
```

### Anatomy and input behavior

1. **Header**: `"Enter verification code"` title and `"We sent a 6-digit code to {Destination}."` subtitle.
2. **Six-digit cell row**: six `size-11` (`44px`, `min-w-0 shrink-0`) monospace `Input` cells split into two groups of three by an en-dash (`–`). Each cell sets `inputmode="numeric"` and `maxlength="7"` (one extra character so typing or pasting into an already-filled cell is never truncated), filtering out non-digit characters on input.
3. **Auto-advance, replacement, and multi-digit paste**: entering a single digit into cell `i` (`0..4`) moves focus to cell `i + 1` and replaces any existing digit in that cell cleanly. Pasting or autofilling a full 6-digit code (`>= 6` digits) populates all cells from `0..5` regardless of which cell is focused; pasting a partial 2–5 digit sequence fills starting at the focused cell `idx` and moves focus to `min(idx + length, 5)`. Every input edit clears any active error.
4. **Actions and validation**: pressing `Enter` in any cell or clicking `"Verify code"` with fewer than 6 digits highlights all cells with `border-danger` and displays `"Enter all 6 digits to verify."` in a danger `Alert`. Clicking `"Paste {DemoCode}"` fills the cells with `DemoCode`; clicking `"Resend code"` increments the resend counter (`"Resent ({n})"`).
5. **Verified state**: once all 6 digits are verified, `OnVerify` is invoked with the 6-digit string and the card transitions to `"Code verified"` with a `"Try another code"` reset button.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Cell focus highlights, validation alerts, and transitions between the entry form and the `"Code verified"` state update via AwAUI reactive rebuilds and inherit focus-ring and button transitions from `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Cell labeling**: each digit cell assigns `aria-label="Digit 1"` through `"Digit 6"` and requests numeric touch keyboards via `inputmode="numeric"`.
- **Live announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces validation errors (`"Enter all 6 digits to verify."`) and verification success (`"Verification code accepted"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `0`–`9` | Enters or replaces a digit in the focused cell and advances focus to the next cell (`0`–`4`). |
| `Backspace` | On a filled cell, deletes its digit; on an empty cell (`1`–`5`), clears the preceding cell's digit and moves focus back to that cell. |
| `ArrowLeft` / `ArrowRight` | Moves focus to the previous (`idx - 1`) or next (`idx + 1`) digit cell within `0..5`. |
| `Home` / `End` | Moves focus directly to the first (`Digit 1`) or last (`Digit 6`) cell. |
| `Enter` | Submits and validates the current 6-digit code, equivalent to clicking `"Verify code"`. |
| `Ctrl+V` / `Cmd+V` | Fills all six cells (`0..5`) when pasting 6+ digits from any cell, or fills sequentially from the focused cell when pasting 2–5 digits. |
| `Tab` / `Shift+Tab` | Navigates across the six digit cells, `"Verify code"`, `"Paste {DemoCode}"`, and `"Resend code"`. |

## API reference

Public properties and callbacks on `OtpInput`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DemoCode` | `string` | `"482916"` | Six-digit sample code populated into the cells when clicking the `"Paste {DemoCode}"` helper button. |
| `Destination` | `string` | `"maya@acme.dev"` | Email address or destination label shown in the subtitle and verified confirmation message. |
| `OnVerify` | `Action<string>?` | `null` | Invoked with the 6-digit string when `"Verify code"` succeeds. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Two-factor setup](/arc/two-factor-setup): Full 2FA enrollment flow with QR code, manual secret copy, 6-digit confirmation, and recovery codes.
- [Magic link sign-in](/arc/magic-link-sign-in): Passwordless email-link sign-in flow with resend cooldown and expired state.
- [Sign in](/arc/sign-in): Email and password sign-in card with forgot-password view.
- [Password field](/arc/password-field): Masked credential input with visibility toggle for passwords.
- [Input](/arc/input): General-purpose single-line text input primitive.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OtpInput.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
