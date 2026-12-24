---
title: "Form & item"
summary: "Structured form container and FormItem wrapper with labels, required markers and validation errors."
---

<Demo name="Preview" />

## When to use

`Form` and `FormItem` provide a lightweight, structured form layout for grouping related inputs, selects, textareas, and action buttons under consistent labels, required markers, helper descriptions, and validation alerts. `Form` handles `<button type="submit">` clicks and `Enter` key presses inside inputs to dispatch `OnSubmit` in one place.

- **Account sign-up and profile forms**: collect name, email, role, and bio fields with consistent vertical rhythm (`gap-5`), clear `*` required markers, and inline danger validation messages.
- **Checkout, billing, and workspace settings**: pair `FormItem.For` with input `Id`s so clicking any label focuses its control and `role="alert"` surfaces field-level server or client validation errors immediately.
- **Dialogs and drawers**: embed compact forms inside modal overlays where pressing `Enter` in a text input or clicking a primary submit button triggers validation and submission cleanly.

## When not to use

- **A single standalone input** that needs automatic `aria-describedby` wiring, live character counting (`MaxLength`), or positive `Success` feedback: use [Form field](/arc/form-field) (or [Field](/arc/field)).
- **Master-detail business documents** with header fields, editable detail lines, calculated totals, and dirty tracking: use [Record editor](/arc/record-editor).
- **Inspecting or editing an object's properties key-by-key**: use [Property grid](/arc/property-grid).
- **Multi-stage flows split across sequential steps**: use [Multi-step form](/arc/multi-step-form).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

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

<Form OnSubmit="HandleSubmit" class="w-full max-w-md">
    <FormItem Label="Full name" For="demo-name" Required="true" Error="@_nameError.Value">
        <Input Id="demo-name"
               Value="@_name.Value"
               Invalid="@(!string.IsNullOrEmpty(_nameError.Value))"
               ValueChanged="v => { _name.Value = v; _nameError.Value = null; }" />
    </FormItem>

    <FormItem Label="Work email"
              For="demo-email"
              Required="true"
              Description="Used for build notifications and release digests."
              Error="@_emailError.Value">
        <Input Id="demo-email"
               Value="@_email.Value"
               Invalid="@(!string.IsNullOrEmpty(_emailError.Value))"
               ValueChanged="v => { _email.Value = v; _emailError.Value = null; }" />
    </FormItem>

    <div class="flex items-center gap-2.5 pt-1">
        <Button Variant="ButtonVariant.Primary" type="submit">Save profile</Button>
        <Button Variant="ButtonVariant.Secondary" OnClick="_ => Reset()">Clear</Button>
    </div>
</Form>
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var name = new State<string>("Alex Rivera");
var nameError = new State<string?>((string?)null);

void HandleSubmit()
{
    nameError.Value = string.IsNullOrWhiteSpace(name.Value) ? "Full name is required." : null;
}

new Form
{
    Class = "w-full max-w-md",
    OnSubmit = HandleSubmit,
    Children =
    [
        new FormItem
        {
            Label = "Full name",
            For = "profile-name",
            Required = true,
            Error = nameError.Value,
            Children =
            [
                new Input
                {
                    Id = "profile-name",
                    Value = name.Value,
                    Invalid = !string.IsNullOrEmpty(nameError.Value),
                    ValueChanged = v => { name.Value = v; nameError.Value = null; },
                },
            ],
        },
        new Div
        {
            Class = "flex items-center gap-2.5 pt-1",
            Children =
            [
                new Button { Variant = ButtonVariant.Primary, Rest = new() { ["type"] = "submit" }, Children = [new Text("Save")] },
            ],
        },
    ],
};
```

## Anatomy and states

### Anatomy

1. **Form element** (`arc-form`): renders a native `<form>` element with `flex w-full flex-col gap-5`. Intercepts clicks on descendant `<button type="submit">` controls and `Enter` key presses inside `<input>` elements (when no modifier keys are held) to invoke `OnSubmit` while calling `PreventDefault()`.
2. **Form item** (`arc-form-item`): a `flex w-full flex-col gap-1.5` container that sets `data-invalid="true"` whenever `Error` is non-empty.
3. **Label** (`data-slot="arc-form-label"`): a `<label for="{For}">` in `text-sm font-medium` (switching from `text-foreground` to `text-danger` on error), paired with an `aria-hidden="true"` red `*` marker when `Required` is `true`.
4. **Control slot**: renders `FormItem.Children` directly inside the item stack (e.g., [Input](/arc/input), [Select](/arc/select), [Textarea](/arc/textarea), or [Checkbox](/arc/checkbox)).
5. **Helper description** (`data-slot="arc-form-description"`): muted `text-xs text-secondary` guidance displayed beneath the control when `Description` is non-empty.
6. **Error alert** (`data-slot="arc-form-error"`, `role="alert"`): renders a `CircleAlert` icon alongside the `Error` string in `text-xs font-medium text-danger`.

### Validation and submission patterns

- **Synchronize `For` and `Id`**: always match `FormItem.For` to the child control's `Id` so clicking the label moves focus to the editor.
- **Clear errors on edit**: clear `FormItem.Error` (and any `Invalid` flag on the child input) inside `ValueChanged` as soon as the user corrects the field.
- **Submit triggers**: set `type="submit"` on your primary submit button (via `.awaui` attributes or `Rest`) or wire `OnClick` alongside `Form.OnSubmit`.

### Best practices

- Keep `Label` concise in sentence case and avoid ending labels with colons.
- Use `Description` for formatting rules or privacy context before the user submits, and reserve `Error` for actionable recovery instructions (such as `"Enter a work email like alex@company.com."`).
- Group related fields with spacing or headings rather than stacking more than 8–10 inputs into a single unbroken column.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- `Form` and `FormItem` apply immediate state updates without spatial layout animation, keeping error alerts instantaneous when validation runs on submit or input correction.

## Accessibility and keyboard

- `Form` renders a native `<form>` landmark element; supply `aria-label` or `aria-labelledby` via `Rest` when multiple forms appear on the same view.
- `FormItem` binds `<label for="{For}">` to its child control, marks the decorative `*` asterisk `aria-hidden="true"`, and renders validation feedback inside a `role="alert"` container so screen readers announce errors immediately.
- Pair child inputs with `aria-invalid="true"` or `Invalid="true"` when `Error` is non-empty.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus sequentially through form controls and buttons |
| `Enter` | Submits the form (`OnSubmit`) when pressed inside an `<input>` with no modifier keys, or when activating a focused `<button type="submit">` |

## API reference

Public properties and callbacks on `Form`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `OnSubmit` | `Action?` | `null` | Invoked when a descendant `<button type="submit">` is clicked or `Enter` is pressed inside an `<input>`. |
| `Children` | `NodeList?` | `null` | `FormItem` fields, layout containers, and action buttons inside the form. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the `<form>` root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered `<form>` element. |

Public properties on `FormItem`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `null` | Field label rendered above the control slot. |
| `For` | `string?` | `null` | Control `Id` linked to the `<label for="...">` attribute. |
| `Description` | `string?` | `null` | Helper text rendered below the control slot. |
| `Error` | `string?` | `null` | Validation error text; marks the item `data-invalid="true"` and renders a `role="alert"` row. |
| `Required` | `bool` | `false` | Displays a decorative `*` required indicator beside `Label`. |
| `Children` | `NodeList?` | `null` | Input or selection control rendered inside the item. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the item container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the item root element. |

## Related

- [Form field](/arc/form-field): Single-field wrapper with automatic `aria-describedby` wiring, soft character counts, and success states.
- [Record editor](/arc/record-editor): Master-detail record editor with object binding, editable detail lines, calculated totals, dirty tracking, and async save lifecycle.
- [Property grid](/arc/property-grid): Edit structured object properties key by key without building a custom form layout.
- [Multi-step form](/arc/multi-step-form): Split long onboarding or configuration flows into validated sequential steps.

## Source

- `src/AwA.Arc.Primitives/Forms/Form.cs`
- NuGet package: `AwAUI.Arc`
