---
title: "Input"
summary: "Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots."
---

<Demo name="Playground" />

## When to use

`Input` — Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.

- Use for single-line text, email, password, search-like, or numeric text entry.
- Use inside Field or FormField when the input needs a visible label, hint, or validation message.
- **Structured data-entry forms**: collect names, emails, descriptions, and settings with clear labels, hints, and inline validation feedback.
- **Filter and lookup bars**: let users narrow tables, logs, or directories instantaneously from a compact header field.

## When not to use

- Use textarea for multiline prose, search-box for submit-oriented search, number-input for numeric stepping, and token-text-editor for structured mention/token input.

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

<FormItem Label="Email">
    <Input Placeholder="you@example.com" />
</FormItem>
```

## Examples

### Sizes

Small (36px), Medium (44px, default), and Large (50px) field heights.

<Demo name="Sizes" />

### Variants & Slots

Leading icons, trailing keycaps, and borderless Ghost chrome that appears on hover or focus.

<Demo name="Variants & Slots" />

### Validation & States

Invalid danger ring paired with an alert message, read-only text selection, and disabled chrome.

<Demo name="Validation & States" />

## Anatomy and states

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-invalid`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Input`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables interaction and dims opacity. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `InputType` | `string?` | `null` | Text value controlling the component's input type content. |
| `Invalid` | `bool` | `false` | Applies danger border/focus ring and aria-invalid='true'. |
| `Placeholder` | `string?` | `null` | Muted hint text displayed when empty. |
| `ReadOnly` | `bool` | `false` | Allows focus and copying while preventing edits. |
| `Size` | `ControlSize` | `Medium` | Control height and padding: Small, Medium, or Large. |
| `Value` | `string?` | `null` | Current text value of the input. |
| `Variant` | `FieldVariant` | `Outline` | Outline bordered chrome or borderless Ghost chrome. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `OnChange` | `Action<InputEvent>?` | `null` | Invoked when the change event occurs; inspect the delegate signature for its event payload. |
| `OnInput` | `Action<InputEvent>?` | `null` | Invoked when the input event occurs; inspect the delegate signature for its event payload. |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | Invoked when the user submits the current value. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked on every input event with the latest text. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `FieldVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Outline` | `0` |  |
| `Ghost` | `1` |  |

## Related

- [Field & frame](/arc/field): Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.
- [Password strength](/arc/password-strength): Four-segment strength meter that scores complexity live with semantic status colors.

## Source

- `src/AwA.Arc.Primitives/TextFields/Input.cs`
- NuGet package: `AwAUI.Arc`
