---
title: "Form & item"
summary: "Structured form container and FormItem wrapper with labels, required markers and validation errors."
---

<Demo name="Preview" />

## When to use

`Form` — Structured form container and FormItem wrapper with labels, required markers and validation errors.

- Use when you need structured form container and FormItem wrapper with labels, required markers and validation errors.
- **Validated entity editors**: coordinate labeled inputs, required markers, hints, and error summaries consistently.
- **Master-detail business documents**: edit headers alongside calculated line items with dirty tracking and async save lifecycles.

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

<Form OnSubmit="HandleSubmit">
    <FormItem Label="Full name" For="demo-name" Required="true" Error="@_nameError.Value">
        <Input Id="demo-name" Value="@_name.Value" ValueChanged="v => _name.Value = v" />
    </FormItem>

    <FormItem Label="Work email"
              For="demo-email"
              Required="true"
              Description="Used for build notifications and release digests."
              Error="@_emailError.Value">
        <Input Id="demo-email" Value="@_email.Value" ValueChanged="v => _email.Value = v" />
    </FormItem>

    <div class="flex items-center gap-2.5 pt-1">
        <Button Variant="ButtonVariant.Primary" OnClick="_ => HandleSubmit()">Save profile</Button>
        <Button Variant="ButtonVariant.Secondary" OnClick="_ => Reset()">Clear</Button>
    </div>
</Form>
```

## Anatomy and states

Pair FormItem.For with the child control's Id and clear FormItem.Error as soon as the user corrects an invalid field.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## API reference

Public properties and callbacks on `Form`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `OnSubmit` | `Action?` | `null` | Invoked when the user submits the current value. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Record editor](/arc/record-editor): Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking and async save lifecycle.

## Source

- `src/AwA.Arc.Primitives/Forms/Form.cs`
- NuGet package: `AwAUI.Arc`
