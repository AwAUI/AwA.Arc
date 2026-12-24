---
title: "Password strength"
summary: "Four-segment strength meter that scores complexity live with semantic status colors."
---

<Demo name="Preview" />

## When to use

`PasswordStrength` — Four-segment strength meter that scores complexity live with semantic status colors.

- Use when you need four-segment strength meter that scores complexity live with semantic status colors.
- **Structured data-entry forms**: collect names, emails, descriptions, and settings with clear labels, hints, and inline validation feedback.
- **Filter and lookup bars**: let users narrow tables, logs, or directories instantaneously from a compact header field.
- **Inline editing and collaboration**: edit titles in place or compose rich mentions without opening a full modal dialog.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Password strength meter scoring 0..4 with 4 animated Arc pill bars and strength label.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PasswordStrength`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Password` | `string?` | `null` | Password string scored on length, case mix, digits, and symbols (0..4). |
| `ShowLabel` | `bool` | `true` | Displays the semantic status label (Weak, Fair, Good, Strong). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the container. |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.

## Source

- `src/AwA.Arc.Primitives/TextFields/PasswordStrength.cs`
- NuGet package: `AwAUI.Arc`
