---
title: "Selection & wheels"
summary: "10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker."
---

<Demo name="Selection & Wheel Pickers (10 controls)" />

## When to use

`Mobile.Selection` — 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

- Use this family overview to choose among the individual Selection & wheels controls listed in Children items.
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

- **Responsive**: 10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

## API reference

This mobile showcase page documents the following touch-native controls in `AwAUI.Arc.Mobile`:

### `Mobile checkbox`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controls the checked setting. |
| `DefaultChecked` | `bool` | `false` | Controls the default checked behavior or state. |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `CheckedChanged` | `Action<bool>?` | `null` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile switch`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controls the checked setting. |
| `DefaultChecked` | `bool` | `false` | Controls the default checked behavior or state. |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `CheckedChanged` | `Action<bool>?` | `null` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile radio`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controls the checked setting. |
| `DefaultChecked` | `bool` | `false` | Controls the default checked behavior or state. |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Description` | `string?` | `null` | Descriptive text explaining the content, state, or purpose of the component. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<RadioOption>?` | `null` | Selectable options rendered by the component. |
| `CheckedChanged` | `Action<bool>?` | `null` | Invoked after checked changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile radio cards`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Columns` | `int` | `2` | Controls the columns setting. |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<MobileRadioCardOption>?` | `null` | Selectable options rendered by the component. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile segmented control`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `FullWidth` | `bool` | `true` | Expands the control to fill the available horizontal space. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Items` | `IReadOnlyList<SegmentedItem>?` | `null` | Items rendered or managed by the component. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile touch slider`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Max` | `double` | `100` | Maximum value accepted by the control. |
| `Min` | `double` | `0` | Minimum value accepted by the control. |
| `ShowValue` | `bool` | `false` | Controls whether the value is visible. |
| `Step` | `double` | `1` | Controls the step setting. |
| `Value` | `double?` | `null` | Current value controlled by the component. |
| `ValueChanged` | `Action<double>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile number stepper`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `double?` | `null` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Max` | `double` | `100` | Maximum value accepted by the control. |
| `Min` | `double` | `0` | Minimum value accepted by the control. |
| `Step` | `double` | `1` | Controls the step setting. |
| `Value` | `double?` | `null` | Current value controlled by the component. |
| `ValueChanged` | `Action<double>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile wheel picker`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `DefaultSelectedIndex` | `int` | `0` | Controls the default selected index setting. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `SelectedIndex` | `int?` | `null` | Controls the selected index setting. |
| `VisibleCount` | `int` | `5` | Controls the visible count setting. |
| `Items` | `IReadOnlyList<string>?` | `null` | Items rendered or managed by the component. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Invoked after selected index changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile date wheel picker`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultValue` | `DateOnly?` | `null` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `MaxDate` | `DateOnly` | `DateOnly` | Controls the max date setting. |
| `MinDate` | `DateOnly` | `DateOnly` | Controls the min date setting. |
| `Value` | `DateOnly?` | `null` | Current value controlled by the component. |
| `ValueChanged` | `Action<DateOnly>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile picker`

10 mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker and Picker.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | Text used for the cancel label. |
| `DefaultValue` | `string?` | `null` | Initial value used before the host application or user changes it. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `DoneLabel` | `string` | `"Done"` | Text used for the done label. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Placeholder` | `string` | `"Select…"` | Placeholder text displayed while the input value is empty. |
| `SheetTitle` | `string?` | `null` | Text value controlling the component's sheet title content. |
| `Value` | `string?` | `null` | Current value controlled by the component. |
| `Options` | `IReadOnlyList<PickerOption>?` | `null` | Selectable options rendered by the component. |
| `SelectionChanged` | `Action<PickerChangedEventArgs>?` | `null` | Invoked after selection changes; inspect the delegate signature for the updated value or event payload. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked after value changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
