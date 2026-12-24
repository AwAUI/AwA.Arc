---
title: "Password field"
summary: "Masked credential input with an inline show/hide eye toggle."
---

<Demo name="Preview" />

## When to use

`PasswordField` — Masked credential input with an inline show/hide eye toggle.

- Use when you need masked credential input with an inline show/hide eye toggle.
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

<PasswordField Value="@_password.Value"
               ValueChanged="v => _password.Value = v"
               Placeholder="Enter password..." />

@code {
    readonly State<string> _password = new("ArcSpring#2026");
}
```

## Examples

### Sizes & States

Compact Small height, Invalid ring, and Disabled state.

<Demo name="Sizes & States" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PasswordField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables both the text input and reveal toggle button. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Invalid` | `bool` | `false` | Applies danger border and aria-invalid attribute. |
| `Placeholder` | `string?` | `null` | Hint text shown when empty. |
| `Size` | `ControlSize` | `Medium` | Control height scale: Small, Medium, or Large. |
| `Value` | `string?` | `null` | Current password string. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired when the password changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password strength](/arc/password-strength): Four-segment strength meter that scores complexity live with semantic status colors.

## Source

- `src/AwA.Arc.Primitives/TextFields/PasswordField.cs`
- NuGet package: `AwAUI.Arc`
