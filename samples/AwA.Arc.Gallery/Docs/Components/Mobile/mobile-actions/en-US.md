---
title: "Touch actions"
summary: "2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton."
---

<Demo name="Touch Actions (2 controls)" />

## When to use

`Mobile.Actions` — 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

- Use this family overview to choose among the individual Touch actions controls listed in Children items.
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

- **Responsive**: 2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

## API reference

This mobile showcase page documents the following touch-native controls in `AwAUI.Arc.Mobile`:

### `Mobile button`

2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Destructive` | `bool` | `false` | Applies destructive-action styling and interaction semantics. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `FullWidth` | `bool` | `false` | Expands the control to fill the available horizontal space. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `IsLoading` | `bool` | `false` | Shows the component's loading state and suppresses normal activation while loading. |
| `Label` | `string?` | `null` | Visible label text rendered by the control. |
| `Variant` | `ButtonVariant` | `ButtonVariant.Filled` | Selects the visual or behavioral variant exposed by the component. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### `Mobile icon button`

2 44px-minimum touch-target action controls with haptics: Mobile Button and IconButton.

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible name exposed to assistive technology when visible text is insufficient. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Variant` | `IconButtonVariant` | `IconButtonVariant.Plain` | Selects the visual or behavioral variant exposed by the component. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Children` | `NodeList?` | `null` | Child content rendered inside the component. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
