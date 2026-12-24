---
title: "Selection & wheels"
summary: "Ten touch-first mobile selection controls: Checkbox, Switch, Radio, RadioCards, Segmented, TouchSlider, NumberStepper, WheelPicker, DateWheelPicker, and Picker."
---

<Demo name="Selection & Wheel Pickers (10 controls)" />

## When to use

The `Mobile.Selection` family equips touch interfaces with ten `44 px+` minimum hit-target controls spanning binary toggles (`Checkbox`, `Switch`), single-choice selectors (`Radio`, `RadioCards`, `Segmented`), bounded numeric adjusters (`TouchSlider`, `NumberStepper`), and cylindrical scroll drums (`WheelPicker`, `DateWheelPicker`, `Picker`). Every control triggers `Haptics` selection or boundary cues and respects `ArcThemeManager.MotionLevel`.

- **Mobile preference toggles & checklists**: pair `Switch` (iOS-proportioned `51 × 31` track with gliding `27 px` thumb) and `Checkbox` (`22 × 22` visual box inside a `44 × 44` hit target) for settings rows and confirmation checklists.
- **Exclusive plan or tier choices**: use `Radio` for vertical option lists, `RadioCards` (`Columns = 1 | 2 | 3`) for rich plan cards with badges and descriptions, and `Segmented` for 2–4 compact top-of-screen modes backed by `SelectionGlider`.
- **Numeric adjustments by drag or tap**: use `TouchSlider` (`44 px` tall interactive rail with `28 px` thumb and keyboard `PageUp` / `PageDown`) for continuous levels, and `NumberStepper` for discrete counts like seat quantities.
- **Scroll-wheel drum & sheet selection**: embed `WheelPicker` or three-column `DateWheelPicker` directly, or use `Picker` to present a `44 px` trigger row that opens a `WheelPicker` inside a bottom `Sheet` with Cancel / Done confirmation.

## When not to use

- **Desktop-density form checkboxes, switches, radios, or sliders**: use [Checkbox](/arc/checkbox), [Switch](/arc/switch), [Radio group](/arc/radio-group), [Radio cards](/arc/radio-cards), [Segmented control](/arc/segmented-control), or [Slider](/arc/slider) from `AwAUI.Arc`.
- **Calendar grid date selection**: use [Date picker](/arc/date-picker) or [Date reel](/arc/date-reel).
- **Searchable dropdowns with large option sets**: use [Select](/arc/select) or [Combobox](/arc/combobox).
- **Multi-step wizard flows**: use [Stepper](/arc/stepper).

## Usage

Install `AwAUI.Arc.Mobile` and register Arc theme tokens and mobile controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Mobile
```

```csharp
ArcTheme.Register();
AwA.Arc.Mobile.ArcMobileControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Mobile

<div class="flex flex-col gap-4">
    <Segmented DefaultValue="week" Items="@_periods" />
    <Switch Label="Haptic feedback" DefaultChecked="true" />
    <TouchSlider Label="Brightness" DefaultValue="65" Min="0" Max="100" Step="5" ShowValue="true" />
    <NumberStepper Label="Seats" DefaultValue="3" Min="1" Max="12" Step="1" />
    <Picker Label="Region" DefaultValue="us" Options="@_regions" />
    <DateWheelPicker DefaultValue="@(new DateOnly(2026, 6, 15))" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Mobile;
using MobileSwitch = AwA.Arc.Mobile.Switch;
using MobileRadioCards = AwA.Arc.Mobile.RadioCards;

var notifications = new MobileSwitch
{
    Label = "Push notifications",
    DefaultChecked = true,
    CheckedChanged = enabled => SavePref(enabled),
};

var plans = new MobileRadioCards
{
    Columns = 2,
    DefaultValue = "pro",
    Options =
    [
        new MobileRadioCardOption("starter", "Starter", "$9/mo"),
        new MobileRadioCardOption("pro", "Pro", "$29/mo", Badge: "Popular"),
    ],
};

var wheel = new WheelPicker
{
    Items = ["Compact", "Balanced", "Spacious"],
    DefaultSelectedIndex = 1,
    AriaLabel = "Density",
};
```

### Anatomy and behavior highlights

- **`Checkbox` & `Switch`**: expose `Role.CheckBox` / `Role.Switch` with `aria-checked`, optional `Label` and `Description`, and `44 px` minimum touch height.
- **`Radio` & `RadioCards`**: `Radio` works either as a standalone checkable radio button (`Label` / `Checked`) or as a `role="radiogroup"` when `Options` is provided. `RadioCards` arranges `RadioCard` tiles in a `1`, `2`, or `3`-column responsive grid.
- **`Segmented`**: coordinates a gliding elevated pill (`SelectionGlider`) across equal-width (`FullWidth = true`) or intrinsic segments (`min-h-[50px]` track, `min-h-[44px]` items).
- **`TouchSlider`**: snaps drags and keyboard steps to `Step`, fires `HapticKind.Light` at `Min` / `Max` endpoints (`HapticKind.Selection` at intermediate steps), and uses zero-rebuild `SetStyleOverride` mutations when uncontrolled without `ShowValue`.
- **`NumberStepper`**: pairs `44 × 44` decrement/increment buttons (`aria-label="Decrease"` / `"Increase"`) around a `tabular-nums` live readout (`aria-live="polite"`).
- **`WheelPicker` & `DateWheelPicker`**: `WheelPicker` renders an odd `VisibleCount` (`>= 3`, default `5`) of `44 px` rows around a centered highlight band, supports vertical pointer dragging with `RubberBand` overscroll, `MomentumProjector` fling steps, direct row clicks, and `SelectPrevious()` / `SelectNext()` / `SelectIndex(int)`. `DateWheelPicker` composes Year, Month, and Day drums and automatically clamps day counts across leap years and `[MinDate, MaxDate]`.
- **`Picker`**: renders a `44 px` `aria-haspopup="listbox"` trigger row that opens a `Sheet` containing a `WheelPicker` and `CancelLabel` / `DoneLabel` toolbar; changes commit only on `Done`, raising `ValueChanged` and `SelectionChanged`.

## Motion

- **Gliding pill & thumb motion**: `Segmented` tracks transitions via `SelectionGlider` (glides when `ArcThemeManager.MotionLevel == ArcMotionLevel.Full`, sets `transition: none` under Reduced or Off motion); `Switch` translates its `27 px` thumb smoothly across its pill track.
- **Spring drum inertia**: `WheelPicker` animates remainder drag offsets back to `0` on `ArcSpring.Snappy` using `MotionValue` and disables spring settle when `MobileParts.IsReducedMotion` is `true`.

## Accessibility and keyboard

- **Roles & checked states**: `Checkbox` (`role="checkbox"`), `Switch` (`role="switch"`), `Radio` / `RadioCards` / `Segmented` (`role="radiogroup"` + `role="radio"` with `aria-checked`), `TouchSlider` (`role="slider"` with `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, `aria-orientation="horizontal"`), and `WheelPicker` (`role="listbox"` + `role="option"` with `aria-selected`).
- **Accessible labels**: `NumberStepper` exposes `"Decrease"`, `"Increase"`, and `aria-live="polite"` on the value; `DateWheelPicker` labels its columns `"Year"`, `"Month"`, and `"Day"` inside a `"Date picker"` group.

### Keyboard interaction

| Key | Control | Action |
| --- | --- | --- |
| `Tab` / `Shift+Tab` | All | Moves focus across enabled selection controls, stepper buttons, slider rails, and wheel drums. |
| `Enter` / `Space` | `Checkbox`, `Switch`, `Radio`, `RadioCards`, `Segmented`, `Picker` | Toggles or selects the focused option, or opens the `Picker` sheet. |
| `ArrowLeft` / `ArrowRight` | `TouchSlider` | Decrements or increments value by `Step`. |
| `ArrowUp` / `ArrowDown` | `TouchSlider`, `WheelPicker` | `TouchSlider` steps by `Step`; `WheelPicker` moves one item up or down. |
| `PageUp` / `PageDown` | `TouchSlider` | Steps by `10%` of `[Min, Max]` (minimum `Step`). |
| `Home` / `End` | `TouchSlider`, `WheelPicker` | Jumps to `Min` / `Max` on slider or first / last item on wheel. |

## API reference

### `AwA.Arc.Mobile.Checkbox` & `AwA.Arc.Mobile.Switch`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controlled checked state. |
| `DefaultChecked` | `bool` | `false` | Initial checked state when uncontrolled. |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback invoked when the checked state toggles. |
| `Label` | `string?` | `null` | Primary label text displayed beside the indicator (`Switch` expands `w-full` when set). |
| `Description` | `string?` | `null` | Secondary descriptive caption beneath `Label`. |
| `Disabled` | `bool` | `false` | Disables toggling and lowers opacity to `45%`. |
| `Id` | `string?` | `null` | Optional element ID forwarded to the underlying button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the control root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `AwA.Arc.Mobile.Radio`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<RadioOption>?` | `null` | When non-empty, renders a `radiogroup` of options; when null, renders a standalone radio item. |
| `Value` | `string?` | `null` | Controlled selected option value (group mode). |
| `DefaultValue` | `string` | `""` | Initial selected option value when uncontrolled (group mode). |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the selected option value changes. |
| `Checked` | `bool?` | `null` | Controlled checked state (standalone mode). |
| `DefaultChecked` | `bool` | `false` | Initial checked state (standalone mode). |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback invoked when standalone radio becomes checked. |
| `Label` | `string?` | `null` | Label text for standalone mode. |
| `Description` | `string?` | `null` | Secondary description for standalone mode. |
| `Disabled` | `bool` | `false` | Disables all options or the standalone item. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `AwA.Arc.Mobile.RadioCards`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<MobileRadioCardOption>?` | `null` | Card options rendered in the grid. |
| `Value` | `string?` | `null` | Controlled selected card value. |
| `DefaultValue` | `string` | `""` | Initial selected card value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the selected card changes. |
| `Columns` | `int` | `2` | Grid column count (`1`, `2`, or `3`). |
| `Disabled` | `bool` | `false` | Disables all cards in the group. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the grid container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Segmented`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<SegmentedItem>?` | `null` | Segment definitions displayed inside the pill track. |
| `Value` | `string?` | `null` | Controlled active segment value. |
| `DefaultValue` | `string` | `""` | Initial segment value (falls back to first item's `Value`). |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the active segment changes. |
| `FullWidth` | `bool` | `true` | Stretches segments equally across the full width when `true`. |
| `Disabled` | `bool` | `false` | Disables all segments. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the track root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `TouchSlider`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | Controlled numeric value clamped to `[Min, Max]`. |
| `DefaultValue` | `double?` | `null` | Initial value when uncontrolled (defaults to `Min`). |
| `ValueChanged` | `Action<double>?` | `null` | Callback invoked when value changes. |
| `Min` | `double` | `0` | Minimum allowed slider value. |
| `Max` | `double` | `100` | Maximum allowed slider value. |
| `Step` | `double` | `1` | Step increment used for drag and keyboard snapping. |
| `Label` | `string?` | `null` | Optional label displayed above the rail and forwarded as `aria-label`. |
| `ShowValue` | `bool` | `false` | Displays a formatted numeric readout beside `Label`. |
| `Disabled` | `bool` | `false` | Disables dragging and keyboard stepping. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the slider wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `NumberStepper`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `double?` | `null` | Controlled numeric value clamped to `[Min, Max]`. |
| `DefaultValue` | `double?` | `null` | Initial value when uncontrolled (defaults to `Min`). |
| `ValueChanged` | `Action<double>?` | `null` | Callback invoked when incremented or decremented. |
| `Min` | `double` | `0` | Minimum allowed value (disables decrement button when reached). |
| `Max` | `double` | `100` | Maximum allowed value (disables increment button when reached). |
| `Step` | `double` | `1` | Amount added or subtracted per tap. |
| `Label` | `string?` | `null` | Optional row label placed opposite the stepper pill. |
| `Disabled` | `bool` | `false` | Disables both stepper buttons and dims the pill. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `WheelPicker`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<string>?` | `null` | String items rendered inside the cylindrical drum. |
| `SelectedIndex` | `int?` | `null` | Controlled zero-based selected index. |
| `DefaultSelectedIndex` | `int` | `0` | Initial zero-based selected index when uncontrolled. |
| `SelectedIndexChanged` | `Action<int>?` | `null` | Callback invoked when the selected index changes. |
| `VisibleCount` | `int` | `5` | Number of visible rows in the drum (normalized to an odd count `>= 3`). |
| `AriaLabel` | `string?` | `null` | Accessible name applied to the `role="listbox"` drum. |
| `Disabled` | `bool` | `false` | Disables pointer dragging, row clicks, and keyboard navigation. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the drum root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Imperative methods: `SelectPrevious()`, `SelectNext()`, `SelectIndex(int index)`.

### `DateWheelPicker`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `DateOnly?` | `null` | Controlled `DateOnly` selection clamped to `[MinDate, MaxDate]`. |
| `DefaultValue` | `DateOnly?` | `null` | Initial `DateOnly` when uncontrolled (defaults to `DateOnly.FromDateTime(DateTime.Today)`). |
| `ValueChanged` | `Action<DateOnly>?` | `null` | Callback invoked when year, month, or day selection changes. |
| `MinDate` | `DateOnly` | `1900-01-01` | Minimum selectable date bound. |
| `MaxDate` | `DateOnly` | `2100-12-31` | Maximum selectable date bound. |
| `Disabled` | `bool` | `false` | Disables all three `WheelPicker` columns. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the group container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Picker`

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Options` | `IReadOnlyList<PickerOption>?` | `null` | Selectable value/label pairs presented in the bottom sheet wheel. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `DefaultValue` | `string?` | `null` | Initial selected option value when uncontrolled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback invoked when the user taps `Done` with a changed value. |
| `SelectionChanged` | `Action<PickerChangedEventArgs>?` | `null` | Callback receiving `OldValue`, `NewValue`, `OldIndex`, and `NewIndex` on commit. |
| `Label` | `string?` | `null` | Row label displayed on the leading side of the trigger. |
| `Placeholder` | `string` | `"Select…"` | Muted text shown before an option is selected. |
| `SheetTitle` | `string?` | `null` | Header title shown inside the bottom `Sheet` toolbar (falls back to `Label`). |
| `CancelLabel` | `string` | `"Cancel"` | Cancel button text in the picker sheet toolbar. |
| `DoneLabel` | `string` | `"Done"` | Confirm button text in the picker sheet toolbar. |
| `Disabled` | `bool` | `false` | Disables opening the picker sheet. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `RadioOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Option identifier committed to `Radio.Value`. |
| `Label` | `string` | `—` | Primary option text. |
| `Description` | `string?` | `null` | Optional secondary caption below `Label`. |
| `Disabled` | `bool` | `false` | Disables selection for this option. |

### `MobileRadioCardOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Option identifier committed to `RadioCards.Value`. |
| `Title` | `string` | `—` | Card heading text. |
| `Description` | `string?` | `null` | Optional summary beneath the header row. |
| `Badge` | `string?` | `null` | Optional pill badge rendered next to `Title`. |
| `Icon` | `SvgDocument?` | `null` | Optional `18 px` icon beside `Title`. |
| `Disabled` | `bool` | `false` | Disables this card option. |

### `SegmentedItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Segment identifier committed to `Segmented.Value`. |
| `Label` | `string` | `—` | Visible segment label. |
| `Icon` | `SvgDocument?` | `null` | Optional `16 px` icon rendered before `Label`. |
| `Disabled` | `bool` | `false` | Disables tapping this segment. |

### `PickerOption` & `PickerChangedEventArgs`

| Type / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PickerOption.Value` | `string` | `—` | Underlying option value committed by `Picker`. |
| `PickerOption.Label` | `string` | `—` | Human-readable label shown in the trigger and `WheelPicker`. |
| `PickerChangedEventArgs.OldValue` | `string?` | `null` | Previously committed option value (null if none was selected). |
| `PickerChangedEventArgs.NewValue` | `string?` | `null` | Newly committed option value. |
| `PickerChangedEventArgs.OldIndex` | `int` | `-1` | Zero-based index of the previous option (`-1` if none). |
| `PickerChangedEventArgs.NewIndex` | `int` | `—` | Zero-based index of the newly committed option. |

## Related

- [Overlays & sheets](/arc/mobile-overlays): `Sheet` component used internally by `Picker`.
- [Lists & gestures](/arc/mobile-lists): `ListGroup` and `ListCell` rows commonly paired with `Switch` and `Picker`.
- [Mobile text fields](/arc/mobile-text-fields): Touch-friendly text inputs, search bars, and PIN boxes.
- [Date reel](/arc/date-reel): Wheel-style date control in `AwAUI.Arc.Special`.

## Source

- `src/AwA.Arc.Mobile/Selection/Checkbox.cs`
- `src/AwA.Arc.Mobile/Selection/Switch.cs`
- `src/AwA.Arc.Mobile/Selection/Radio.cs`
- `src/AwA.Arc.Mobile/Selection/RadioCards.cs`
- `src/AwA.Arc.Mobile/Selection/Segmented.cs`
- `src/AwA.Arc.Mobile/Selection/TouchSlider.cs`
- `src/AwA.Arc.Mobile/Selection/NumberStepper.cs`
- `src/AwA.Arc.Mobile/Selection/WheelPicker.cs`
- `src/AwA.Arc.Mobile/Selection/DateWheelPicker.cs`
- `src/AwA.Arc.Mobile/Selection/Picker.cs`
- `src/AwA.Arc.Mobile/_Shared/SelectionGlider.cs`
- NuGet package: `AwAUI.Arc.Mobile`
