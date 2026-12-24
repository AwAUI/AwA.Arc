---
title: "Switch"
summary: "Arc 42x24 / 34x20 pill toggle with spring thumb glide and tactile press stretch."
---

<Demo name="Playground" />

## When to use

`Switch` toggles a single boolean setting on or off where the effect takes place immediately without requiring a separate form submit or save step. Its pill track and gliding thumb communicate state at a glance inside settings lists, notification preferences, and inspector rows.

- **Instant notification and preference rows**: Toggle `"Auto-save drafts every 30s"`, `"Desktop release notifications"`, or `"Email notifications"` with immediate persistence.
- **Feature flags and workspace modes**: Turn capabilities such as `"Beta reports"`, `"Show archived projects"`, or `"Reduce motion springs"` on or off in place.
- **Privacy and operational controls**: Expose clear on/off toggles for telemetry sharing or deployment pauses, using `Disabled="true"` when a setting is locked by organization policy.
- **Compact row layouts**: Omit `Label` and pass `aria-label` via `Rest` when placing the switch on the trailing edge of a custom settings row.

## When not to use

- **Form choices saved on submit**: Use [Checkbox](/arc/checkbox) when the choice waits for a Save/Submit button (such as `"Accept terms and conditions"`).
- **Mixed or parent-child selection**: Use [Checkbox](/arc/checkbox) when you need an `Indeterminate` state across nested items.
- **Mutually exclusive named choices**: Use [Segmented control](/arc/segmented-control) for short view modes, [Billing toggle](/arc/billing-toggle) for Monthly vs. Annual billing, or [Radio group](/arc/radio-group) for options with descriptions.
- **Immediate one-shot actions**: Use [Button](/arc/button) for actions like `"Restart service"` or `"Send test email"` rather than a persistent on/off state.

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

<div class="flex flex-col gap-3.5">
    <Switch Label="Auto-save drafts every 30s"
            Checked="@_autoSave.Value"
            CheckedChanged="v => _autoSave.Value = v" />
    <Switch Label="Desktop release notifications"
            Checked="@_notifications.Value"
            CheckedChanged="v => _notifications.Value = v" />
    <Switch Label="Reduce motion springs"
            Checked="@_reducedMotion.Value"
            CheckedChanged="v => _reducedMotion.Value = v" />
</div>

@code {
    readonly State<bool> _autoSave = new(true);
    readonly State<bool> _notifications = new(true);
    readonly State<bool> _reducedMotion = new(false);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var emailNotifications = new State<bool>(true);

new Switch
{
    Label = "Email notifications",
    Checked = emailNotifications.Value,
    CheckedChanged = v => emailNotifications.Value = v,
};
```

### Content guidelines

- **Name the setting, not the action**: Prefer `"Weekly revenue digest"` over `"Send me a weekly digest"` so the label reads naturally in both on and off states.
- **Explain disabled locks nearby**: When setting `Disabled="true"`, place a brief helper note nearby explaining why (for example, `"Managed by organization policy"`).

## Examples

### Preferences group

Multiple controlled switches updating live summary state.

<Demo name="Preferences group" />

### States

Unchecked, checked, and disabled switch states.

<Demo name="States" />

## Anatomy and states

### Anatomy

1. **Track (`arc-switch`)**: `Role.Switch` pill button (`42×24 px` default / `34×20 px` compact in `arc.css`) transitioning smoothly between off track and `--arc-control-on` fills.
2. **Thumb (`arc-switch-thumb`)**: Circular knob inside the track (`aria-hidden="true"`) that glides across on state change and stretches slightly while pressed.
3. **Interactive label**: Optional `text-sm` label rendered in an `arc-switch-field` wrapper (`gap-3`); clicking the label toggles the switch when enabled.

### Interaction states

- **Checked / Unchecked**: Exposed via `data-state="checked"|"unchecked"` and `aria-checked="true"|"false"` on both the switch button and its thumb/wrapper.
- **Disabled (`Disabled`)**: Prevents toggling, dims opacity (`disabled:opacity-50`), shows `cursor-not-allowed`, and switches the label text to `text-muted`.
- **Controlled / Uncontrolled**: Pass `Checked` + `CheckedChanged` (or `OnCheckedChange`) for external state ownership, or `DefaultChecked` for uncontrolled state.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the outer `arc-switch-field` wrapper when `Label` is set (or directly onto the switch button when `Label` is `null`), `Rest` forwards unmatched attributes to the button, `Ref` exposes the mounted button `Element`, and `Id` assigns a stable DOM id.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-surface-muted`, `--arc-border-strong`, `--arc-foreground`, `--arc-muted`, `--arc-focus-ring`, `--arc-background`

## Motion

- **Spring thumb glide**: Styled in `arc.css` with spring-like thumb translation across the pill track when toggling between `unchecked` and `checked`.
- **Tactile press stretch**: Holding pointer or key press widens the thumb slightly toward the opposite side before snapping across on release.
- **Motion levels**: Honors `ArcThemeManager.MotionLevel`: **Full** plays spring thumb glide and press stretch, **Reduced** falls back to subtle transitions without spatial stretch, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic role**: Uses `Role.Switch` on the `<button>` element.
- **ARIA attributes**: Maintains `aria-checked="true"|"false"` while marking the decorative thumb `aria-hidden="true"`. Always pass a descriptive `aria-label` via `Rest` when omitting `Label` (such as on the right side of a settings row).
- **Keyboard interaction**: Focus with `Tab` / `Shift+Tab` (draws `focus-visible:ring-2 focus-visible:ring-focus-ring`) and toggle with `Space` or `Enter`.

## API reference

Public properties and callbacks on `Switch`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controlled checked state; omit for uncontrolled behavior. |
| `DefaultChecked` | `bool` | `false` | Initial state when uncontrolled. |
| `Disabled` | `bool` | `false` | Prevents toggling and dims the control and label. |
| `Id` | `string?` | `null` | Stable identifier applied to the switch button element. |
| `Label` | `string?` | `null` | Optional interactive label placed next to the switch. |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback fired whenever the switch toggles. |
| `OnCheckedChange` | `Action<bool>?` | `null` | Alias callback composed with `CheckedChanged`. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the switch button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the switch button. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the switch button element. |

## Related

- [Checkbox](/arc/checkbox): Rounded checkbox supporting checked, unchecked and indeterminate mixed states.
- [Segmented control](/arc/segmented-control): Compact pill/rounded mode selector with an elevated active thumb.
- [Billing toggle](/arc/billing-toggle): Monthly vs. annual pricing switcher with an inline savings badge.
- [Radio group](/arc/radio-group): Mutually exclusive option list with crisp accent indicator dots.
- [Toggle group](/arc/toggle-group): Flat toggle row supporting single-selection gliding fill and multi-selection fused pills.

## Source

- `src/AwA.Arc.Primitives/Toggles/Switch.cs`
- NuGet package: `AwAUI.Arc`
