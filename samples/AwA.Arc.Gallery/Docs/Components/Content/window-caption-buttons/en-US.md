---
title: "Window caption buttons"
summary: "Standalone minimize, maximize/restore, and close button cluster in Windows icon or macOS traffic-light style."
---

<Demo name="Interactive Windows & macOS caption clusters" />

## When to use

`WindowCaptionButtons` is the standalone minimize, maximize/restore, and close control cluster used internally by [Title bar](/arc/title-bar) and available as a building block whenever an application renders its own top-edge header.

- **Full-bleed sidebars and top-edge tab strips**: drop `WindowCaptionButtons` into the corner of a custom browser-tab bar or full-height sidebar layout where a separate `TitleBar` row would waste vertical space.
- **Modal dialogs and fixed-size utility windows**: set `CanMinimize="false"` and `CanMaximize="false"` for a Close-only cluster, or keep `CanMaximize="false"` for non-resizable tool palettes.
- **Simulated desktop frames and theme switchers**: present live Windows 11 and macOS traffic-light controls side by side with `StyleMode` and direct `OnMinimize`, `OnMaximizeRestore`, and `OnClose` callbacks.
- **Controlled host window adapters**: bind `IsMaximized` to your window manager state so the Windows maximize glyph switches from `Maximize2` to `Minimize2` (restore) and updates its accessible label automatically.

## When not to use

- **Standard header with icon, title, and actions**: use [Title bar](/arc/title-bar) so platform alignment, truncation, and compact height are handled for you.
- **Complete desktop window shell**: use [Arc window](/arc/arc-window) when you want `TitleBar`, `Sidebar`, scrollable viewport body, `StatusBar`, and `ArcWindowState` wired out of the box.
- **Closing an in-page modal, drawer, or card**: use the built-in close action of [Dialog](/arc/dialog) or [Drawer](/arc/drawer), or a standard icon [Button](/arc/button).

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

<WindowCaptionButtons StyleMode="WindowCaptionStyle.MacOS"
                      IsMaximized="@_maximized.Value"
                      OnMinimize="@(() => HandleMinimize())"
                      OnMaximizeRestore="@(() => _maximized.Value = !_maximized.Value)"
                      OnClose="@(() => HandleClose())" />
```

### C# usage

```csharp
using AwA.Arc;

new WindowCaptionButtons
{
    StyleMode = WindowCaptionStyle.Windows,
    IsMaximized = _maximized,
    CanMinimize = true,
    CanMaximize = true,
    CanClose = true,
    OnMinimize = HandleMinimize,
    OnMaximizeRestore = () => _maximized = !_maximized,
    OnClose = HandleClose,
};
```

## Examples

### Dialog & utility capability flags

Toggle `CanMinimize`, `CanMaximize`, and `CanClose` to omit unsupported window actions—for example showing only Close on modal dialogs or hiding Maximize on fixed-size tool windows.

<Demo name="Dialog & utility capability flags" />

## Anatomy and states

### Platform styles

- **`WindowCaptionStyle.Windows`** (default): renders Minimize (`ArcIcons.Minus`), Maximize/Restore (`ArcIcons.Maximize2` / `ArcIcons.Minimize2`), and Close (`ArcIcons.X`) in `32×36px` (`h-8 w-9`) `rounded-control` buttons with `gap-0.5`. Close transitions to `hover:bg-danger hover:text-accent-foreground` on pointer hover.
- **`WindowCaptionStyle.MacOS`**: renders Close (`#FF5F57`), Minimize (`#FEBC2E`), and Maximize/Restore (`#28C840`) in `12×12px` (`size-3`) circular traffic-light dots (`rounded-pill border border-black/15`) spaced `8px` (`gap-2`) apart in authentic macOS left-to-right order.

### Capability flags and maximized state

- **`CanMinimize` / `CanMaximize` / `CanClose`**: when set to `false`, the corresponding button is omitted from the DOM so remaining buttons collapse cleanly without leaving empty gaps.
- **`IsMaximized`**: switches the Windows maximize glyph between `Maximize2` and `Minimize2` and updates the accessible label on both platforms between `"Maximize window"` and `"Restore window"`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the cluster container and `Rest` forwards unmatched attributes. The root carries the `arc-window-caption-buttons` part class and `data-caption-style` (`"windows"` or `"macos"`), while each button emits `data-slot` (`"arc-caption-minimize"`, `"arc-caption-maximize"`, or `"arc-caption-close"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Windows buttons animate hover background and danger close color shifts with `transition-colors`, while macOS traffic-light dots apply `transition-all` brightness feedback under the pointer.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard CSS transitions, **Reduced** minimizes visual shifts, and **Off** snaps hover and focus states immediately.

## Accessibility and keyboard

- The cluster container uses `Role.Group` with `aria-label="Window controls"`.
- Every visible button renders as a native `<button type="button">` with an explicit `aria-label` (`"Minimize window"`, `"Maximize window"` or `"Restore window"`, and `"Close window"`).
- All visible buttons are keyboard-focusable via `Tab`, activate on `Enter` or `Space`, and display `focus-visible:ring-2 focus-visible:ring-focus-ring`.

## API reference

Public properties and callbacks on `WindowCaptionButtons`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CanClose` | `bool` | `true` | Shows the close button when true. |
| `CanMaximize` | `bool` | `true` | Shows the maximize/restore button when true. |
| `CanMinimize` | `bool` | `true` | Shows the minimize button when true. |
| `IsMaximized` | `bool` | `false` | Switches the Windows maximize glyph to restore and updates the button label. |
| `StyleMode` | `WindowCaptionStyle` | `Windows` | Windows icon buttons or macOS traffic-light dots. |
| `OnClose` | `Action?` | `null` | Invoked when Close is clicked. |
| `OnMaximizeRestore` | `Action?` | `null` | Invoked when Maximize or Restore is clicked. |
| `OnMinimize` | `Action?` | `null` | Invoked when Minimize is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the cluster container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WindowCaptionStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Windows` | `0` | Minimize, Maximize/Restore, and Close icon buttons with Windows hover and danger-close styling. |
| `MacOS` | `1` | Circular red, yellow, and green macOS traffic-light dots in Close, Minimize, Maximize/Restore order. |

## Related

- [Arc window](/arc/arc-window): Complete desktop window shell combining `TitleBar`, sidebar, viewport body, and status bar.
- [Title bar](/arc/title-bar): Custom window header bar with icon, subtitle, center slot, actions, and integrated caption buttons.
- [Page header](/arc/page-header): Page-level header block with breadcrumbs, title, and action controls.
- [Button](/arc/button): Standard action button for closing in-page cards, dialogs, or panels.

## Source

- `src/AwA.Arc.Primitives/Content/WindowCaptionButtons.cs`
- NuGet package: `AwAUI.Arc`
