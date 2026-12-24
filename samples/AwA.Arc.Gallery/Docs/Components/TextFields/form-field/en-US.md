---
title: "Form field"
summary: "Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts."
---

<Demo name="Workspace name" />

## When to use

`FormField` — Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.

- Use when you need wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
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

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- The message line under the control is always reserved, so an error, a success note or the hint swap in place without moving the form below; a message that wraps opens its extra line on a spring.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Ids, `aria-describedby`, `aria-invalid` and `aria-required` are wired for you.
- **ARIA attributes**: `aria-atomic`, `aria-describedby`, `aria-disabled`, `aria-haspopup`, `aria-hidden`, `aria-invalid`, `aria-labelledby`, `aria-live`, `aria-required`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `FormField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | Override the observed length for a custom control. |
| `Disabled` | `bool` | `false` | Disables the control and mutes the label. |
| `Error` | `string?` | `null` | Validation message. Any value marks the control `aria-invalid` and turns its border to the danger color. |
| `Hint` | `string?` | `null` | Helper copy under the control. An error or success message takes its place on the same line; it returns when the message clears. |
| `Id` | `string?` | `null` | Control id. An id on the child itself wins; otherwise one is generated. |
| `Label` | `string?` | `null` | Visible label text, tied to the control with `for`. Required (or LabelNode). |
| `MaxLength` | `int?` | `null` | Show a counter and flag overflow without truncating input. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the theme's motion level). |
| `Optional` | `bool` | `false` | Shows a quiet Optional marker instead (read as part of the label). Use either marker consistently across a form. |
| `Required` | `bool` | `false` | Adds `aria-required` to the control and a quiet Required marker beside the label. Does not add the native `required` attribute, so no platform validation bubble ever appears. |
| `Success` | `string?` | `null` | Positive confirmation such as an available username. Shown with a check; ignored while there is an error. |
| `Child` | `Node?` | `null` | Control associated with the label and message. |
| `ErrorNode` | `Node?` | `null` | Custom error content (counts as an error when set). |
| `HintNode` | `Node?` | `null` | Custom hint content. |
| `LabelNode` | `Node?` | `null` | Custom label content when the label is not plain text. |
| `SuccessNode` | `Node?` | `null` | Custom success content. |
| `ControlBuilder` | `Func<FormFieldControlProps, Node>?` | `null` | Render prop: receives the control props to place yourself, e.g. on an input nested in an input group. |
| `Children` | `NodeList?` | `null` | Alternative to Child for markup-style content; should hold one control. |
| `Class` | `string?` | `null` | Classes merged onto the wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Inline styles on the wrapper. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `FormFieldControlProps` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Control id. An id on the child itself wins; otherwise one is generated. |
| `AriaDescribedBy` | `string?` | `—` | Text data supplied by the consuming application. |
| `AriaInvalid` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `AriaRequired` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Disables the control and mutes the label. |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.
- [Password strength](/arc/password-strength): Four-segment strength meter that scores complexity live with semantic status colors.

## Source

- `src/AwA.Arc.Primitives/Forms/FormField.cs`
- NuGet package: `AwAUI.Arc`
