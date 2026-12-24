---
title: "Theme switcher"
summary: "Toggles light and dark appearance via ArcThemeManager with an animated sun/moon icon and four full-viewport snapshot reveal transitions."
---

<Demo name="Variants" />

## When to use

`ThemeSwitcher` is a single chrome control—for an app header, toolbar, or settings bar—that flips the entire application between light and dark appearance via `ArcThemeManager.Apply(t => t.Dark(nextDark))` in one press. It reacts automatically to `ArcThemeManager.Appearance`, rotates smoothly between `ArcIcons.Sun` and `ArcIcons.Moon`, updates its `aria-label` and `aria-pressed` state for assistive technology, and plays one of four full-viewport snapshot reveal transitions (`Reveal`, `Eclipse`, `Split`, or `Rise`).

- **Console and workspace headers**: place an icon-only `ThemeSwitcher` (`IsIconOnly="true"`, `Transition="ThemeSwitcherVariant.Rise"`) in the top-right corner beside navigation or user controls for a quiet, predictable toggle.
- **Showcases and release pages**: use `ThemeSwitcherVariant.Eclipse` or `ThemeSwitcherVariant.Reveal` (expanding from the trigger's center) when switching appearance is an intentional visual highlight.
- **Centered navigation bars**: choose `ThemeSwitcherVariant.Split`, which opens cleanly from a vertical center seam regardless of where the button sits in the bar.
- **Synchronizing user preferences**: handle `OnToggle` (`Action<bool>`) to persist the selected dark-mode flag to local storage or user settings whenever the theme flips.

## When not to use

- **Choosing between Light, Dark, and System inside an account dropdown**: use [User menu](/arc/user-menu).
- **Visible multi-option theme selectors in a settings page** (Light / Dark / System): use [Segmented control](/arc/segmented-control) or [Radio cards](/arc/radio-cards) so all three choices remain visible.
- **A boolean setting that affects only one panel or option** (such as "Compact sidebar"): use [Switch](/arc/switch).
- **Two-state icons unrelated to appearance**, such as Play/Pause or Menu/Close: use [Icon morph](/arc/icon-morph).
- **Plain actions that do not change appearance**: use [Button](/arc/button).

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

<div class="flex flex-wrap items-center gap-3">
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" Text="" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" IsIconOnly="true" Size="ControlSize.Small" />
</div>
```

### Programmatic C# usage

```csharp
var switcher = new ThemeSwitcher
{
    Transition = ThemeSwitcherVariant.Rise,
    Variant = ButtonVariant.Secondary,
    Size = ControlSize.Medium,
    IsIconOnly = true,
    OnToggle = isDark => SaveAppearancePreference(isDark),
};
```

## Examples

### Handling the toggle

Subscribe to `OnToggle` (receiving `true` when switching to Dark and `false` for Light) to persist user preferences or synchronize external application state.

<Demo name="Handling the toggle" />

## Anatomy and states

### Anatomy

1. **Button shell**: wraps Arc [Button](/arc/button) (defaulting to `ButtonVariant.Secondary` and `ControlSize.Medium`); when `IsIconOnly` is `true` and `ShowLabel` is `false`, renders a compact square (`38×38px` at `Medium`, `--arc-control-sm` at `Small`, `--arc-control-lg` at `Large`) with `hover:shadow-none`.
2. **Icon swap (`data-slot="arc-theme-icon-wrap"`)**: renders `ArcIcons.Sun` in light mode and `ArcIcons.Moon` in dark mode inside `ArcBlurSwap`, rotating clockwise (`ThemeCw`) to Dark and counter-clockwise (`ThemeCcw`) to Light.
3. **Label text (`Text`)**: displays `Text` (`"Switch theme"` by default); setting `Text=""` switches dynamically between `"Light"` and `"Dark"`. Set `ShowLabel="true"` to keep the label visible even when `IsIconOnly` is `true`.
4. **Viewport transition portal (`data-slot="arc-theme-transition"`)**: captures a single unmanaged snapshot (`Root.CaptureSnapshot()`) under `ArcMotionLevel.Full`, applies the new theme underneath immediately, and clips the overlay snapshot cleanly on a `DrawingSurface` portal.

### Page transition variants

| Variant | Reveal geometry | Choose it when |
| --- | --- | --- |
| `Reveal` (default) | Expands radially as a circle from the button's center (`GetBoundingClientRect().Center`) to the farthest corner. | The switcher sits in a corner and the reveal should originate from the click. |
| `Eclipse` | Sweeps a diagonal-sized disc across the viewport toward the trigger. | Marketing, showcase, or release pages where the transition is part of the presentation. |
| `Split` | Opens symmetrically outward from a vertical center seam. | Centered top bars where the trigger position is symmetric. |
| `Rise` | Sweeps upward from the bottom edge of the viewport to the top. | Dense dashboards and work consoles where the quietest full-page transition works best. |

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-on`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Sun / Moon rotation & nudge**: `ArcBlurSwap` transitions between `ArcIcons.Sun` and `ArcIcons.Moon` using `ArcSwapMode.ThemeCw` (into Dark) and `ArcSwapMode.ThemeCcw` (into Light).
- **Snapshot reveal duration**: runs on `ArcMotionPresets.Considered` with `CubicBezierInOut` (`cubic-bezier(0.65, 0, 0.35, 1)`) via `UIClock.ScheduleFrame`, disposing the prior snapshot bitmap before capturing a new one so peak memory stays bounded.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays the sun/moon rotation and viewport snapshot reveal; **Reduced** and **Off** skip the snapshot capture and apply `ArcThemeManager.Apply(...)` immediately.

## Accessibility and keyboard

- Renders as a toggle `<button type="button">` via Arc [Button](/arc/button) with `aria-pressed` (`"true"` in Dark mode, `"false"` in Light mode) and `data-theme` (`dark` / `light`).
- Automatically assigns `aria-label` to `"Switch to light mode"` when dark and `"Switch to dark mode"` when light (unless overridden via `Rest`).
- Decorative `arc-theme-icon-wrap` and `arc-theme-transition` overlay carry `aria-hidden="true"`.
- Supports `Tab` focus navigation, `focus-visible` ring styling, and `Enter` / `Space` activation.

## API reference

Public properties and callbacks on `ThemeSwitcher`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | Renders a compact square icon-only sun/moon button when `true` and `ShowLabel` is `false`. |
| `ShowLabel` | `bool` | `false` | Forces the label text to stay visible even when `IsIconOnly` is `true`. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Control height and icon size scale (`Small`, `Medium`, `Large`). |
| `Text` | `string` | `"Switch theme"` | Button label text; set to `""` to show dynamic `"Light"` / `"Dark"` text. |
| `Transition` | `ThemeSwitcherVariant` | `ThemeSwitcherVariant.Reveal` | Full-viewport snapshot transition style (`Reveal`, `Eclipse`, `Split`, `Rise`). |
| `Variant` | `ButtonVariant` | `ButtonVariant.Secondary` | Underlying Arc [Button](/arc/button) visual variant. |
| `OnToggle` | `Action<bool>?` | `null` | Callback invoked after theme toggles, receiving `true` for Dark and `false` for Light. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the button root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference exposing the rendered button element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered button element. |

## Supporting types

### `ThemeSwitcherVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Reveal` | `0` | Circular radial reveal expanding from the button's center to the farthest viewport corner. |
| `Eclipse` | `1` | Large sweeping circular disc entering across the viewport toward the trigger. |
| `Split` | `2` | Symmetrical curtain opening outward from the horizontal center of the viewport. |
| `Rise` | `3` | Quiet bottom-to-top wipe sweeping across the viewport. |

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | High-contrast filled surface for prominent theme triggers. |
| `Secondary` | `1` | Default bordered surface with subtle strong-border hover. |
| `Ghost` | `2` | Borderless transparent surface suited to minimal app headers. |
| `Danger` | `3` | Danger-tinted bordered surface. |
| `Text` | `4` | Unpadded inline trigger without frame or minimum height. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | `36px` square (`--arc-control-sm`) and `16px` icon box. |
| `Medium` | `1` | `38px` square when icon-only (`44px` with label) and `18px` icon box. |
| `Large` | `2` | `50px` square (`--arc-control-lg`) and `20px` icon box. |

## Related

- [Button](/arc/button): General-purpose trigger used as the underlying shell for `ThemeSwitcher`.
- [Icon morph](/arc/icon-morph): Vector path morphing icon toggle for non-theme icon pairs such as Play/Pause or Menu/Close.
- [User menu](/arc/user-menu): Account menu hosting Light / Dark / System theme choices alongside profile actions.
- [Segmented control](/arc/segmented-control): Visible multi-option selector for Light, Dark, and System settings.
- [Switch](/arc/switch): Boolean toggle for individual settings rather than global window appearance.

## Source

- `src/AwA.Arc.Primitives/Buttons/ThemeSwitcher.cs`
- NuGet package: `AwAUI.Arc`
