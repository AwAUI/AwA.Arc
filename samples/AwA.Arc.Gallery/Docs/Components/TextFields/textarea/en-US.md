---
title: "Textarea"
summary: "Multi-line text editor with optional max-length clamping and live character counter."
---

<Demo name="Preview" />

## When to use

`Textarea` — Multi-line text editor with optional max-length clamping and live character counter.

- Use for multiline free-form text such as descriptions, comments, and messages.
- **Structured data-entry forms**: collect names, emails, descriptions, and settings with clear labels, hints, and inline validation feedback.
- **Filter and lookup bars**: let users narrow tables, logs, or directories instantaneously from a compact header field.
- **Inline editing and collaboration**: edit titles in place or compose rich mentions without opening a full modal dialog.

## When not to use

- Use input for one-line values, markdown for rendered Markdown, and rich-text-editor when formatting/editing rich document structure is required.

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

<Textarea Value="@_notes.Value"
          ValueChanged="v => _notes.Value = v"
          Placeholder="Write release notes..."
          Rows="4"
          MaxLength="200"
          ShowCount="true" />

@code {
    readonly State<string> _notes = new("AwA.Arc brings tactile spring physics and OKLCH design tokens to AwAUI.");
}
```

## Examples

### States

Invalid validation styling and disabled state.

<Demo name="States" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-invalid`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Textarea`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Invalid` | `bool` | `false` | Highlights the border with the danger semantic color. |
| `MaxLength` | `int?` | `null` | Optional maximum character count enforced on input. |
| `Placeholder` | `string?` | `null` | Placeholder text displayed while the input value is empty. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `Rows` | `int` | `4` | Visible minimum line count determining initial height. |
| `ShowCount` | `bool` | `false` | Renders a live character count (or 'n / MaxLength') below the editor. |
| `Value` | `string?` | `null` | Controlled multi-line text value. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired as the user edits text. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.
- [Password strength](/arc/password-strength): Four-segment strength meter that scores complexity live with semantic status colors.

## Source

- `src/AwA.Arc.Primitives/TextFields/Textarea.cs`
- NuGet package: `AwAUI.Arc`
