---
title: "Field & frame"
summary: "Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts."
---

<Demo name="Playground" />

## When to use

`Field` — Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.

- Use when you need shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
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

## Examples

### Horizontal label alignment

Set LabelPlacement to Left with a shared LabelWidth for compact inspector and settings forms.

<Demo name="Horizontal label alignment" />

### FieldFrame variants, sizes & states

FieldFrame supports Outline and Ghost variants, Small/Medium/Large heights, ReadOnly, Invalid, and Disabled styling.

<Demo name="FieldFrame variants, sizes & states" />

## Anatomy and states

Use Field to provide consistent spacing, required indicators, descriptions, and validation alerts around any custom editor. Wrap bare inputs inside FieldFrame when you need leading/trailing affixes.

### Variants and sizes

- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Shared Arc Field layout and FieldFrame shell with top/left labels, prefix/suffix slots and validation alerts.
- **Responsive**: Arc field layout around any editor: a visible (or screen-reader-only) Label, the editor content, and helper Description / ErrorMessage rows.

## API reference

Public properties and callbacks on `Field`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | Helper text shown below the editor. |
| `ErrorMessage` | `string?` | `null` | Error copy; non-empty implies Invalid. |
| `For` | `string?` | `null` | Optional target input id associated with the label. |
| `Invalid` | `bool` | `false` | Marks the field invalid even when ErrorMessage is empty. |
| `Label` | `string?` | `null` | Visible label (and accessible name) for the field. |
| `LabelPlacement` | `FieldLabelPlacement` | `Top` | Top or Left column label layout. |
| `LabelVisible` | `bool` | `true` | When false, hides the label visually while retaining it for assistive technology. |
| `LabelWidth` | `double?` | `null` | Fixed label column width in px when LabelPlacement is Left. |
| `Required` | `bool` | `false` | Shows a required indicator next to the label. |
| `Size` | `ControlSize` | `Medium` | Control sizing for Field and FieldFrame. |
| `Children` | `NodeList?` | `null` | Editor control(s) hosted by the field. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the field container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `FieldLabelPlacement` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Top` | `0` | Label sits above the editor (default). |
| `Left` | `1` | Label sits in a column to the left of the editor, with description and error below the editor. |

## Related

- [Form field](/arc/form-field): Wraps any control with a label, required or optional marker, hint and live character count; errors swap in on a reserved line so the form never shifts.
- [Input](/arc/input): Single-line text field with outline or ghost chrome, size scale, validation ring and leading/trailing slots.
- [Textarea](/arc/textarea): Multi-line text editor with optional max-length clamping and live character counter.
- [Password field](/arc/password-field): Masked credential input with an inline show/hide eye toggle.
- [Password strength](/arc/password-strength): Four-segment strength meter that scores complexity live with semantic status colors.

## Source

- `src/AwA.Arc.Primitives/TextFields/Field.cs`
- NuGet package: `AwAUI.Arc`
