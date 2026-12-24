---
title: "Form field"
summary: "Wraps any control with a label, Required/Optional marker, reserved message line, live soft character count, and automatic ARIA wiring."
---

<Demo name="Workspace name" />

## When to use

`FormField` wraps a single input, textarea, select, or custom control with a `<label>`, a quiet `Required` or `Optional` marker, a reserved footer line for `Hint`, `Success`, or `Error` messages, and an optional `MaxLength` counter. Because the message line always reserves `min-h-5`, switching between hint, success, and error never pushes form controls below it down, and wrapping lines open smoothly on `ArcSpring.Smooth`.

- **Single-field validation with live availability or format checks**: swap seamlessly from a neutral `Hint` to a green `Success` confirmation (`"Name looks good."`) or a red `Error` alert without any vertical layout jump.
- **Soft character limits on bios, descriptions, and workspace names**: display a rolling `AnimatedCounter` (`42/160`) that turns `text-danger` and flags `aria-invalid="true"` if the user types past `MaxLength` without silently truncating pasted text.
- **Accessible wrappers for custom or nested controls**: pass a native `AwAUI.UI.Input`/`TextArea` for automatic Arc styling, pass an Arc control like `Select` to mirror `aria-describedby` / `aria-invalid` / `aria-required` onto its control element, or use `ControlBuilder` (and `TryUse<FormFieldControlProps>`) for nested input groups.

## When not to use

- **Full multi-field `<form>` submit orchestration**: use [Form & item](/arc/form) (`Form` + `FormItem`) when you need `<form>` submit interception on `Enter` and `<button type="submit">`.
- **Horizontal left-aligned label columns or `Prefix`/`Suffix` chrome**: use [Field & frame](/arc/field), which provides `FieldLabelPlacement.Left` and `FieldFrame` slots.
- **Multi-line prose with built-in hard `MaxLength` clamping and `Rows` sizing**: use [Textarea](/arc/textarea), or place a native `TextArea` inside `FormField` when you want soft overflow feedback instead of truncation.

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
@using UIInput = AwAUI.UI.Input

<FormField Label="Workspace name"
           Required="true"
           MaxLength="24"
           Count="@_name.Value.Length"
           Hint="Use 3 to 24 characters."
           Error="@(_name.Value.Length is 1 or 2 ? "Name is too short." : null)"
           Success="@(_name.Value.Length is >= 3 and <= 24 ? "Name looks good." : null)"
           Class="w-full max-w-sm">
    <UIInput Placeholder="Northwind"
             Value="@_name.Value"
             OnInput="e => _name.Value = e.Value" />
</FormField>

@code {
    readonly State<string> _name = new("");
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var name = new State<string>("");

new FormField
{
    Class = "w-full max-w-sm",
    Label = "Workspace name",
    Required = true,
    MaxLength = 24,
    Count = name.Value.Length,
    Hint = "Use 3 to 24 characters.",
    Error = name.Value.Length is 1 or 2 ? "Name is too short." : null,
    Success = name.Value.Length is >= 3 and <= 24 ? "Name looks good." : null,
    Child = new AwAUI.UI.Input
    {
        Placeholder = "Northwind",
        Value = name.Value,
        OnInput = e => name.Value = e.Value,
    },
};
```

### Using `ControlBuilder` for nested controls

When the focusable input sits inside a wrapper (such as an input group with an icon or button), use `ControlBuilder` and call `props.ApplyTo(...)` directly on the inner element so `Id`, `aria-describedby`, `aria-invalid`, `aria-required`, and `Disabled` land on the right node:

```csharp
new FormField
{
    Label = "Webhook endpoint",
    Hint = "Must start with https://",
    ControlBuilder = props => new Div
    {
        Class = "flex items-center gap-2",
        Children =
        [
            props.ApplyTo(new AwAUI.UI.Input
            {
                Class = "h-[var(--arc-control-md)] flex-1 rounded-control border border-border-strong bg-surface px-3.5 text-sm",
                Placeholder = "https://api.example.com/hook",
            }),
        ],
    },
};
```

## Anatomy and states

### Anatomy

1. **Label row** (`data-slot="arc-form-field-label"`): a `<label for="{controlId}">` rendering `Label` or `LabelNode`. Shows a quiet `"Required"` marker (`aria-hidden="true"`, since `aria-required` conveys it) when `Required="true"`, or a readable `"Optional"` marker when `Optional="true"`.
2. **Control slot** (`data-slot="arc-form-field-control"`): renders `ControlBuilder(controlProps)`, `Child`, or `Children`. Native `AwAUI.UI.Input` and `TextArea` nodes automatically receive Arc's `rounded-control`, border, focus-ring, and invalid styling; custom components receive mirrored ARIA attributes on their inner control element and `--arc-danger` on their border host.
3. **Reserved message line** (`data-slot="arc-form-field-message-line"`, `aria-live="polite"`, `aria-atomic="true"`): displays `Error`/`ErrorNode` (highest priority, `CircleAlert` icon, `text-danger`), `Success`/`SuccessNode` (`CircleCheck` icon, `text-success`), or `Hint`/`HintNode` (`text-secondary`).
4. **Live character count** (`data-slot="arc-form-field-count"`): shown on the trailing edge of the footer whenever `MaxLength > 0`. Uses `AnimatedCounter` with tabular numerals and includes a screen-reader-only description (`"42 of 160 characters"`, adding remaining/over count within the final 10%).

### Interaction states

- **Soft overflow**: when `Count` (or the observed input length) exceeds `MaxLength`, `FormField` marks `aria-invalid="true"`, `data-invalid="true"`, and `data-over-limit="true"` without truncating the user's text.
- **Disabled** (`Disabled`): mutes the label, disables native inputs/buttons via `ApplyTo`, and sets `inert` + `pointer-events-none opacity-60` on custom control wrappers.
- **Priority**: `Error` / `ErrorNode` always takes precedence over `Success` / `SuccessNode`, which takes precedence over `Hint` / `HintNode`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## Motion

- `FormFieldMessageLine` keeps at least one line (`min-h-5`) reserved so swapping between hint, error, and success never shifts controls below.
- Under `ArcMotionLevel.Full`, an incoming message rises 4 px and unblurs (`animate-arc-blur-swap`) while the outgoing message drops 3 px and fades out over 120 ms; wrapping lines open their extra height on `ArcSpring.Smooth`, and `AnimatedCounter` rolls digits on `ArcSpring.Snappy`.
- Under `ArcMotionLevel.Reduced`, messages crossfade without vertical travel or blur, height updates immediately, and counter digits update instantly. Under `ArcMotionLevel.Off`, all swaps are immediate. You can override the theme setting per field via `MotionLevelOverride`.

## Accessibility and keyboard

- Automatically wires `id`, `for`, `aria-describedby` (combining message and count IDs), `aria-invalid`, and `aria-required` (without adding the native HTML `required` attribute, preventing browser validation bubbles).
- `Required` marks its visual `"Required"` text `aria-hidden="true"` to avoid duplicate announcements alongside `aria-required="true"`, whereas `Optional` remains readable as part of the `<label>`.
- Clicking the label focuses the target control and even dispatches a click to `aria-haspopup` triggers (such as `Select`) to open their menu.
- The message container uses `aria-live="polite"` and `aria-atomic="true"` so new errors or confirmations announce without stealing focus.

## API reference

Public properties and callbacks on `FormField`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | Overrides the observed character count for custom controls. |
| `Disabled` | `bool` | `false` | Disables the control (`inert` on custom children) and mutes the label. |
| `Error` | `string?` | `null` | Validation error text; sets `aria-invalid="true"` and danger border styling. |
| `Hint` | `string?` | `null` | Helper copy displayed when neither `Error` nor `Success` is active. |
| `Id` | `string?` | `null` | Control ID; an ID already set on the child wins, otherwise one is generated. |
| `Label` | `string?` | `null` | Visible label text linked to the control via `for`. |
| `MaxLength` | `int?` | `null` | Enables the live character counter and flags overflow without truncating input. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `Optional` | `bool` | `false` | Displays a quiet `"Optional"` marker read as part of the label. |
| `Required` | `bool` | `false` | Adds `aria-required="true"` to the control and a quiet `"Required"` marker beside the label. |
| `Success` | `string?` | `null` | Positive confirmation text with a check icon; ignored while an error is active. |
| `Child` | `Node?` | `null` | Single control associated with the label and message row. |
| `ErrorNode` | `Node?` | `null` | Custom error node (counts as an error when set). |
| `HintNode` | `Node?` | `null` | Custom hint node. |
| `LabelNode` | `Node?` | `null` | Custom label node when the label is not plain text. |
| `SuccessNode` | `Node?` | `null` | Custom success node. |
| `ControlBuilder` | `Func<FormFieldControlProps, Node>?` | `null` | Render prop receiving `FormFieldControlProps` for nested or composite controls. |
| `Children` | `NodeList?` | `null` | Markup-style alternative to `Child`; should hold one control. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer wrapper. |
| `Style` | `string?` | `null` | Inline CSS styles applied to the outer wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the outer wrapper element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, blur-swap message transitions, and rolling counter digits. |
| `Reduced` | `1` | Reduced motion: quick crossfades without vertical travel, blur, or height springs. |
| `Off` | `2` | Immediate updates with all animations disabled. |

### `FormFieldControlProps` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Resolved control ID passed to the target element (or via `ApplyTo<T>`). |
| `AriaDescribedBy` | `string?` | `null` | Space-separated IDs of active message and counter elements. |
| `AriaInvalid` | `bool` | `false` | `true` when `Error` / `ErrorNode` is present or length exceeds `MaxLength`. |
| `AriaRequired` | `bool` | `false` | `true` when `Required` is enabled. |
| `Disabled` | `bool` | `false` | `true` when the field is disabled. |

## Related

- [Field & frame](/arc/field): Shared layout and `FieldFrame` chrome with `Top`/`Left` label placement and `Prefix`/`Suffix` slots.
- [Form & item](/arc/form): Form-wide submit orchestration (`Form`) and field wrappers (`FormItem`).
- [Input](/arc/input): Standalone single-line input with `Outline`/`Ghost` variants and `Leading`/`Trailing` slots.
- [Textarea](/arc/textarea): Multi-line editor with built-in hard `MaxLength` truncation and `ShowCount`.

## Source

- `src/AwA.Arc.Primitives/Forms/FormField.cs`
- NuGet package: `AwAUI.Arc`
