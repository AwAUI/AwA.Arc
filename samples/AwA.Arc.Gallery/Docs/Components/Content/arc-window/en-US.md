---
title: "Arc window"
summary: "Framed desktop application window shell combining TitleBar, optional sidebar, scrollable viewport body, and status bar."
---

<Demo name="Complete desktop application window chrome" />

## When to use

`ArcWindow` is a framed desktop application window shell that assembles a built-in [Title bar](/arc/title-bar), an optional fixed-width `Sidebar`, a scrollable `Children` viewport, and an optional bottom `StatusBar` inside a single theme-aware container. It manages `Normal`, `Maximized`, `Minimized`, and `Closed` transitions through a controllable `ArcWindowState` lifecycle.

- **Desktop IDE and studio workbenches**: pair `Sidebar` (for file trees or workspace navigation) with `TitleBarCenter` (for a command bar or branch pill) and `StatusBar` (for build status, cursor telemetry, or encoding) on one cohesive surface.
- **Single-document editors and previews**: omit `Sidebar` while keeping `Icon`, `Title`, `Subtitle`, `TitleBarActions`, and `StatusBar` for clean Markdown, code, or media preview windows.
- **Multi-window workspaces and embedded OS shells**: render interactive, stateful window frames inside multi-pane canvases, desktop simulators, or documentation previews using `WindowState` and `WindowStateChanged`.
- **Cross-platform Windows and macOS chrome parity**: toggle `CaptionStyle` between `WindowCaptionStyle.Windows` (right-aligned icon cluster) and `WindowCaptionStyle.MacOS` (left-aligned traffic lights) without changing your layout tree.

## When not to use

- **Custom window header without a window body**: use [Title bar](/arc/title-bar) when you only need the top header strip inside your own layout container or want direct `OnMinimize`, `OnMaximizeRestore`, and `OnClose` callbacks.
- **Full-bleed sidebars or top-edge tab bars**: use [Window caption buttons](/arc/window-caption-buttons) inside a custom header when application content must extend all the way to the top edge without `TitleBar`.
- **Modal interruptions inside an existing workspace**: use [Dialog](/arc/dialog), [Drawer](/arc/drawer), or [Bottom sheet](/arc/bottom-sheet) for confirmations, forms, and slide-over detail panels.
- **Resizable multi-pane IDE docking**: use [Dock layout](/arc/dock-layout) inside `ArcWindow`'s main body when users need splitters and tabbed tool panels.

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

<ArcWindow Title="AwA.Arc Studio"
           Subtitle="MainWorkspace.slnx"
           Icon="@ArcIcons.Layers"
           CaptionStyle="WindowCaptionStyle.MacOS"
           WindowState="@_windowState.Value"
           WindowStateChanged="@(s => _windowState.Value = s)"
           Sidebar="@_sidebarNode"
           StatusBar="@_statusNode">
    <Div Class="flex flex-col gap-2">
        <Text Class="text-sm font-semibold text-foreground">Workspace Viewport</Text>
        <Text Class="text-xs text-secondary">Main content scrolls independently between the title bar and status bar.</Text>
    </Div>
</ArcWindow>
```

### C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

new ArcWindow
{
    Title = "AwA.Arc Studio",
    Subtitle = "MainWorkspace.slnx",
    Icon = ArcIcons.Layers,
    CaptionStyle = WindowCaptionStyle.Windows,
    DefaultWindowState = ArcWindowState.Normal,
    TitleBarCenter = commandPill,
    TitleBarActions = [syncButton],
    Sidebar = sidebarNode,
    StatusBar = statusNode,
    Children = [workspaceView],
};
```

## Examples

### Minimal macOS document window

Omit `Sidebar` for focused single-document editors or preview windows, keeping `CaptionStyle="WindowCaptionStyle.MacOS"` and an optional `StatusBar` footer.

<Demo name="Minimal macOS document window" />

## Anatomy and states

### Shell slots

`ArcWindow` composes up to four structural bands inside its outer border and surface shadow:

- **Header (`TitleBar`)**: rendered when `ShowTitleBar` is `true` (default), forwarding `Title`, `Subtitle`, `Icon`, `CaptionStyle`, `TitleBarCenter`, and `TitleBarActions`, and wiring caption buttons to `ArcWindowState` transitions.
- **Sidebar (`Sidebar`)**: optional left column (`w-52 shrink-0`) separated by a subtle right border when provided.
- **Viewport (`Children`)**: flexible scrollable body (`min-w-0 min-h-0 flex-1 overflow-auto p-4`) that fills the remaining space.
- **Status bar (`StatusBar`)**: optional `28px` (`h-7`) bottom footer marked with `data-slot="arc-window-status-bar"`.

### Window states

`ArcWindow` supports both controlled (`WindowState` + `WindowStateChanged`) and uncontrolled (`DefaultWindowState`) state management:

- **`Normal`**: rounded outer frame (`rounded-surface`, `min-h-[220px]`) displaying the title bar, body, and status bar.
- **`Maximized`**: expands to flush square corners (`rounded-none`, `min-h-[280px]`) and switches the maximize glyph to restore.
- **`Minimized`**: collapses the sidebar, main viewport, and status bar into a compact `"Window minimized"` strip beneath the title bar; clicking minimize again restores `Normal`.
- **`Closed`**: unmounts the frame by returning an empty `Fragment`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, and `Children` accepts a `NodeList`. The outer element carries the `arc-window` part class and `data-window-state` (`"normal"`, `"maximized"`, or `"minimized"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Caption controls smoothly transition their hover backgrounds and danger close highlight while `ArcWindowState` transitions (`Normal`, `Maximized`, `Minimized`, `Closed`) apply crisp layout changes without idle timers.
- Respects `ArcThemeManager.MotionLevel`: **Full** plays standard control transitions, **Reduced** minimizes transition curves, and **Off** snaps visual changes immediately.

## Accessibility and keyboard

- The window root declares `Role.Region`, `aria-label` synced to `Title`, and `data-window-state` reflecting the active state for assistive-technology landmark navigation.
- Built-in caption buttons render as native `<button type="button">` elements with localized `aria-label` text (`"Minimize window"`, `"Maximize window"` / `"Restore window"`, `"Close window"`), full `Tab` order reachability, `Enter`/`Space` activation, and visible `focus-visible:ring-2` rings.
- Always provide a clear `Title` and supply descriptive `aria-label` attributes on any icon-only controls placed inside `TitleBarActions`.

## API reference

Public properties and callbacks on `ArcWindow`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | Windows icons or macOS traffic lights. |
| `DefaultWindowState` | `ArcWindowState` | `ArcWindowState.Normal` | Initial uncontrolled window state. |
| `Icon` | `SvgDocument?` | `null` | Optional icon displayed in the title bar. |
| `ShowTitleBar` | `bool` | `true` | Shows the built-in TitleBar. |
| `Subtitle` | `string?` | `null` | Optional subtitle shown beside the title. |
| `Title` | `string` | `"Arc Window"` | Window title displayed in the title bar and used as the region `aria-label`. |
| `WindowState` | `ArcWindowState?` | `null` | Controlled window state; falls back to `DefaultWindowState` when omitted. |
| `Sidebar` | `Node?` | `null` | Optional left navigation sidebar slot. |
| `StatusBar` | `Node?` | `null` | Optional bottom status bar slot. |
| `TitleBarActions` | `NodeList?` | `null` | Optional custom title bar actions rendered in the header. |
| `TitleBarCenter` | `Node?` | `null` | Optional title bar center content. |
| `WindowStateChanged` | `Action<ArcWindowState>?` | `null` | Invoked when the window state changes (minimize, maximize/restore, close). |
| `Children` | `NodeList?` | `null` | Main window content nodes inside the scrollable viewport. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer window frame. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcWindowState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Normal` | `0` | Standard framed window showing title bar, body, and optional status bar with rounded corners. |
| `Maximized` | `1` | Expanded state with square corners (`rounded-none`) and restore glyph in the caption cluster. |
| `Minimized` | `2` | Collapsed state hiding the body and status bar behind a compact minimized strip. |
| `Closed` | `3` | Dismissed state rendering an empty `Fragment`. |

### `WindowCaptionStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Windows` | `0` | Right-aligned Windows icon buttons (Minimize, Maximize/Restore, Close). |
| `MacOS` | `1` | Left-aligned macOS circular traffic-light dots (Close, Minimize, Maximize/Restore). |

## Related

- [Title bar](/arc/title-bar): Custom window header bar with icon, subtitle, actions, and caption buttons.
- [Window caption buttons](/arc/window-caption-buttons): Standalone minimize, maximize/restore, and close controls in Windows or macOS style.
- [Dock layout](/arc/dock-layout): Multi-pane split and tabbed workspace layout for IDE-style interiors.
- [Dialog](/arc/dialog): Centered modal surface for interrupting confirmations and short forms.

## Source

- `src/AwA.Arc.Primitives/Content/ArcWindow.cs`
- NuGet package: `AwAUI.Arc`
