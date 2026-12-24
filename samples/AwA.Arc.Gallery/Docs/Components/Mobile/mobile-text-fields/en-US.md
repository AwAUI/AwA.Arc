---
title: "Mobile text fields"
summary: "5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu."
---

<Demo name="Mobile Text Inputs (5 controls)" />

## When to use

`Mobile.TextFields` — 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

- Use this family overview to choose among the individual Mobile text fields controls listed in Children items.
- **Touch-first mobile layouts**: build 44 px minimum tap-target flows framed cleanly for iOS and Android ergonomics.
- **Native mobile navigation**: combine navbars, tabbars, stacks, side drawers, sheets, and wheel pickers with smooth gestures.

## When not to use

- Do not instantiate this family overview as a component; choose one of its child mobile controls.

## Usage

Install `AwAUI.Arc.Mobile` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: 5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

## API reference

This mobile showcase page documents the following touch-native controls in `AwAUI.Arc.Mobile`:

### `Mobile text field`

5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Clearable` | `bool` | `false` | Controls the clearable behavior or state. |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `ErrorText` | `string?` | `null` | Text value controlling the component's error text content. |
| `HelperText` | `string?` | `null` | Text value controlling the component's helper text content. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `InputType` | `string?` | `null` | Text value controlling the component's input type content. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Placeholder` | `string?` | `null` | Placeholder text displayed while the input value is empty. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | Invoked when the user submits the current value. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile text area`

5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `ErrorText` | `string?` | `null` | Text value controlling the component's error text content. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `MaxLength` | `int?` | `null` | Controls the max length setting. |
| `Placeholder` | `string?` | `null` | Placeholder text displayed while the input value is empty. |
| `ReadOnly` | `bool` | `false` | Prevents editing while preserving normal readability and selection behavior. |
| `Rows` | `int` | `4` | Controls the rows setting. |
| `ShowCount` | `bool` | `false` | Controls whether the count is visible. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile searchbar`

5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | Text used for the cancel label. |
| `Clearable` | `bool` | `true` | Controls the clearable behavior or state. |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Placeholder` | `string` | `"Search"` | Placeholder text displayed while the input value is empty. |
| `ShowCancelButton` | `bool` | `false` | Controls whether the cancel button is visible. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `OnCancel` | `Action?` | `null` | Invoked when the cancel event occurs; inspect the delegate signature for its event payload. |
| `OnSubmit` | `Action<string>?` | `null` | Invoked when the user submits the current value. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile PIN input`

5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Invalid` | `bool` | `false` | Controls the invalid behavior or state. |
| `Length` | `int` | `6` | Controls the length setting. |
| `Masked` | `bool` | `false` | Controls the masked behavior or state. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `OnComplete` | `Action<string>?` | `null` | Invoked when the complete event occurs; inspect the delegate signature for its event payload. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile text edit menu`

5 touch-friendly inputs: TextField, TextArea, Searchbar, PinInput and TextEditMenu.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CanCopy` | `bool` | `true` | Controls the can copy behavior or state. |
| `CanCut` | `bool` | `true` | Controls the can cut behavior or state. |
| `CanPaste` | `bool` | `true` | Controls the can paste behavior or state. |
| `CanSelectAll` | `bool` | `true` | Controls the can select all behavior or state. |
| `DefaultOpen` | `bool` | `false` | Initial open state used before user interaction changes it. |
| `Open` | `bool?` | `null` | Controlled open state; combine with the corresponding change callback to keep state synchronized. |
| `X` | `double` | `0` | Controls the x setting. |
| `Y` | `double` | `0` | Controls the y setting. |
| `OnAction` | `Action<TextEditMenuAction>?` | `null` | Invoked when the control's primary action is triggered. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the open state changes; the callback receives the new state when exposed by the delegate signature. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
