---
title: "Arc window"
summary: "Desktop window shell combining TitleBar, sidebar, viewport body and status bar."
---

<Demo name="Complete desktop application window chrome" />

## When to use

`ArcWindow` — Desktop window shell combining TitleBar, sidebar, viewport body and status bar.

- Use when you need desktop window shell combining TitleBar, sidebar, viewport body and status bar.
- **Custom desktop window chrome**: build native-feeling desktop apps with integrated title bars, sidebars, and status strips.
- **Platform-native caption controls**: render crisp minimize, maximize/restore, and close buttons matching macOS or Windows conventions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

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

## Examples

### Minimal macOS document window

Omit Sidebar for clean single-document editors or preview windows.

<Demo name="Minimal macOS document window" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Framed Arc desktop application window shell combining TitleBar, optional sidebar, scrollable content body, and optional status bar footer with minimize/maximize/close state transitions.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Desktop window shell combining TitleBar, sidebar, viewport body and status bar.

## API reference

Public properties and callbacks on `ArcWindow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | Windows icons or macOS traffic lights. |
| `DefaultWindowState` | `ArcWindowState` | `ArcWindowState.Normal` | Initial uncontrolled window state (default Normal). |
| `Icon` | `SvgDocument?` | `null` | Optional icon displayed in the title bar. |
| `ShowTitleBar` | `bool` | `true` | Shows the built-in TitleBar (default true). |
| `Subtitle` | `string?` | `null` | Optional subtitle shown beside the title. |
| `Title` | `string` | `"Arc Window"` | Window title displayed in the title bar. |
| `WindowState` | `ArcWindowState?` | `Normal` | Normal, Maximized, Minimized, or Closed. |
| `Sidebar` | `Node?` | `null` | Optional left navigation sidebar slot. |
| `StatusBar` | `Node?` | `null` | Optional bottom status bar slot. |
| `TitleBarActions` | `NodeList?` | `null` | Optional custom title bar actions rendered in the header. |
| `TitleBarCenter` | `Node?` | `null` | Optional title bar center content. |
| `WindowStateChanged` | `Action<ArcWindowState>?` | `null` | Invoked when the window state changes (minimize, maximize/restore, close). |
| `Children` | `NodeList?` | `null` | Main window content nodes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer window frame. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcWindowState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Normal` | `0` |  |
| `Maximized` | `1` |  |
| `Minimized` | `2` |  |
| `Closed` | `3` |  |

### `WindowCaptionStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Windows` | `0` |  |
| `MacOS` | `1` |  |

## Related

- [Title bar](/arc/title-bar): Custom window header bar with icon, subtitle, actions and caption buttons.
- [Window caption buttons](/arc/window-caption-buttons): Minimize, maximize/restore and close controls in Windows or macOS style.

## Source

- `src/AwA.Arc.Primitives/Content/ArcWindow.cs`
- NuGet package: `AwAUI.Arc`
