---
title: "Input"
summary: "Single-line text field with Outline or Ghost chrome, three height presets, validation ring, and Leading/Trailing slots."
---

<Demo name="Playground" />

## When to use

`Input` is the standard single-line text control for collecting short, free-form values inside forms, toolbars, and settings panels. It wraps a native `AwAUI.UI.Input` inside a `Cva<FieldVariant, ControlSize>` chrome shell, forwards `Rest` attributes, and pairs naturally with [Form & item](/arc/form) (`FormItem`), [Form field](/arc/form-field), or [Field & frame](/arc/field) whenever you need labels, helper descriptions, or validation messages.

- **Identity, contact, and billing forms**: capture names, work emails (`InputType="email"`), company names, and billing addresses inside `FormItem` or `FormField`.
- **Developer and admin settings**: collect slugs, webhook URLs, or API key names with `Leading` icons or text prefixes and `Trailing` keycaps or action buttons.
- **Read-only copyable identifiers**: display workspace IDs, tenant keys, or webhook tokens with `ReadOnly="true"` so users can focus, select, and copy without mutating the value.
- **Inline borderless table or card cells**: switch `Variant` to `FieldVariant.Ghost` so the input blends into surrounding surfaces until hovered or focused.

## When not to use

- **Multi-line notes, comments, or descriptions**: use [Textarea](/arc/textarea), which wraps text, sizes by `Rows`, and offers a built-in character counter.
- **Passwords or masked secrets**: use [Password field](/arc/password-field) (inline show/hide eye toggle) or pair it with [Password strength](/arc/password-strength) when creating new passwords.
- **Search bars with clear button or results popups**: use [Search field](/arc/search-field) for in-place filtering, [Search box](/arc/search-box) for custom non-focus-stealing dropdown panels, or [Expanding search](/arc/expanding-search) in compact headers.
- **Parsed numbers, currency, or phone numbers**: use [Number field](/arc/number-field), [Scrub input](/arc/scrub-input), [Money input](/arc/money-input), or [Phone input](/arc/phone-input).
- **Selecting from a fixed set of choices**: use [Select](/arc/select) or [Combobox](/arc/combobox); for click-to-edit headings, use [Inline edit](/arc/inline-edit).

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

<FormItem Label="Work email" For="work-email" Required="true" Error="@_emailError.Value">
    <Input Id="work-email"
           InputType="email"
           Placeholder="you@company.com"
           Value="@_email.Value"
           Invalid="@(!string.IsNullOrEmpty(_emailError.Value))"
           ValueChanged="v => { _email.Value = v; _emailError.Value = null; }" />
</FormItem>

@code {
    readonly State<string> _email = new("");
    readonly State<string?> _emailError = new((string?)null);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var email = new State<string>("");

new Input
{
    Value = email.Value,
    ValueChanged = v => email.Value = v,
    Placeholder = "you@company.com",
    InputType = "email",
    Leading = new AwAUI.UI.Svg(ArcIcons.Mail) { Class = "size-4 text-muted" },
    Trailing = new Kbd { Text = "@" },
};
```

### Sizes

`ControlSize` scales the wrapper height, horizontal padding, gap, and font size across three presets: `Small` (36 px, `--arc-control-sm`), `Medium` (44 px, `--arc-control-md`, default), and `Large` (50 px, `--arc-control-lg`).

<Demo name="Sizes" />

### Variants & Slots

Choose `FieldVariant.Outline` (bordered `bg-surface` shell, default) or `FieldVariant.Ghost` (transparent shell that reveals `bg-surface-muted` on hover and a border on focus). Populate `Leading` and `Trailing` with icons, unit text, `Kbd` badges, or interactive icon buttons. Clicking anywhere on the outer wrapper (except `<button>` children) automatically focuses the inner input.

<Demo name="Variants & Slots" />

### Validation & States

Combine `Invalid="true"` with `FormItem` or `FormField` to display `--arc-danger` borders and `aria-invalid="true"`. Use `ReadOnly="true"` for selectable non-editable IDs, or `Disabled="true"` to dim opacity (`opacity-50`) and block pointer/keyboard interaction.

<Demo name="Validation & States" />

## Anatomy and states

### Anatomy

1. **Outer shell** (`data-slot="arc-input"`): a `div` carrying `data-variant` (`"outline"` or `"ghost"`), `data-size` (`"sm"`, `"md"`, or `"lg"`), and optional `data-invalid` / `data-disabled` attributes.
2. **Leading slot** (`data-slot="arc-input-leading"`): optional non-shrinking flex container (`text-secondary`) rendered before the text box.
3. **Inner input** (`data-slot="arc-input-control"`): borderless `AwAUI.UI.Input` stretching (`flex-1 min-w-0`) inside the shell, receiving `Id`, `InputType`, `Placeholder`, `Value`, `Disabled`, `ReadOnly`, `Ref`, `Rest` attributes, and `aria-invalid="true"` when `Invalid` is `true`.
4. **Trailing slot** (`data-slot="arc-input-trailing"`): optional non-shrinking flex container (`text-secondary`) rendered after the text box.

### Best practices

- Always pair `Input` with a visible `<label>` via [Form & item](/arc/form) (`FormItem`), [Form field](/arc/form-field), or [Field & frame](/arc/field)—or supply `aria-label` via `Rest` when space omits a visible label.
- Clear `Invalid` inside `ValueChanged` as soon as the user begins correcting an error rather than clearing it on focus.
- Keep `Leading` and `Trailing` compact so the editable text area remains generous on narrow viewports.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the outer `arc-input` wrapper, `Ref` forwards to the inner `AwAUI.UI.Input` element (so `.Current?.Focus()` focuses the text box directly), and `Rest` merges unmatched attributes onto the inner input element.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Transitions `border-color`, `background-color`, and `box-shadow` smoothly across rest, hover, `focus-within`, and invalid states without changing geometry or shifting adjacent form controls.

## Accessibility and keyboard

- Sets `aria-invalid="true"` on the inner `<input>` whenever `Invalid="true"`.
- Clicking the outer shell (including `Leading` or `Trailing` padding, excluding `<button>` controls) moves focus directly into the inner input via `Ref`.
- `ReadOnly="true"` keeps the field in the `Tab` order and allows text selection and copying; `Disabled="true"` disables pointer events and excludes the input from keyboard interaction.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus into or out of the input (skipped when `Disabled` is `true`). |
| `Enter` | Invokes `OnSubmit` (or submits an enclosing `<Form>` when `OnSubmit` is wired). |
| Text editing & clipboard keys | Standard native text input selection, caret navigation, undo/redo, and clipboard shortcuts. |

## API reference

Public properties and callbacks on `Input`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables the inner input, dims opacity (`opacity-50`), and blocks pointer events. |
| `Id` | `string?` | `null` | Element ID assigned to the inner `<input>` (for `<label for="...">` pairing). |
| `InputType` | `string?` | `null` | Native input type (e.g., `"text"`, `"email"`, `"url"`, `"search"`). |
| `Invalid` | `bool` | `false` | Applies danger border styling (`border-danger`) and sets `aria-invalid="true"`. |
| `Placeholder` | `string?` | `null` | Muted hint text shown when `Value` is empty. |
| `ReadOnly` | `bool` | `false` | Allows focus, selection, and copying while preventing edits. |
| `Size` | `ControlSize` | `Medium` | Height and typography preset (`Small`, `Medium`, or `Large`). |
| `Value` | `string?` | `null` | Current text value of the input. |
| `Variant` | `FieldVariant` | `Outline` | Visual chrome variant (`Outline` or `Ghost`). |
| `Leading` | `Node?` | `null` | Optional content node rendered before the inner input. |
| `Trailing` | `Node?` | `null` | Optional content node rendered after the inner input. |
| `OnChange` | `Action<InputEvent>?` | `null` | Native change event callback fired when a committed value changes. |
| `OnInput` | `Action<InputEvent>?` | `null` | Native input event callback fired on every edit. |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | Callback invoked when the user submits the input. |
| `ValueChanged` | `Action<string>?` | `null` | Convenience callback invoked on every `OnInput` event with `e.Value`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer wrapper. |
| `Ref` | `Ref<Element>?` | `null` | Element reference forwarded to the inner `AwAUI.UI.Input` element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes merged onto the inner `AwAUI.UI.Input` element. |

## Supporting types

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact 36 px height (`--arc-control-sm`) with 13 px text. |
| `Medium` | `1` | Default 44 px height (`--arc-control-md`) with 14 px text. |
| `Large` | `2` | Prominent 50 px height (`--arc-control-lg`) with 15 px text. |

### `FieldVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Outline` | `0` | Bordered `bg-surface` input shell with hover and focus border emphasis. |
| `Ghost` | `1` | Transparent borderless shell that shows a muted background on hover and a border on focus. |

## Related

- [Field & frame](/arc/field): Shared layout and `FieldFrame` chrome with `Top`/`Left` label placement and `Prefix`/`Suffix` slots.
- [Form field](/arc/form-field): Single-field wrapper with reserved message swap line, `Success` state, and live soft `MaxLength` count.
- [Textarea](/arc/textarea): Multi-line editor with row sizing, max-length clamping, and character counter.
- [Password field](/arc/password-field): Masked credential input built on `Input` with an eye visibility toggle.
- [Search field](/arc/search-field): Search input built on `Input` with a magnifying glass, shortcut badge, and clear button.

## Source

- `src/AwA.Arc.Primitives/TextFields/Input.cs`
- NuGet package: `AwAUI.Arc`
