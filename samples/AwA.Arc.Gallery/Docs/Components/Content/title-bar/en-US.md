---
title: "Title bar"
summary: "Custom window header bar with leading icon or slot, title, subtitle, center slot, trailing actions, and platform caption buttons."
---

<Demo name="Windows & macOS application title bars" />

## When to use

`TitleBar` is a dedicated desktop window header bar that arranges a leading identity block (`Leading`, `Icon`, `Title`, and `Subtitle`), an optional `CenterContent` slot, trailing `Actions`, and integrated [Window caption buttons](/arc/window-caption-buttons). It automatically adapts button placement to match Windows or macOS conventions.

- **Custom desktop window frames**: assemble your own window shell around `TitleBar` while wiring `OnMinimize`, `OnMaximizeRestore`, and `OnClose` directly to your window host or workspace controller.
- **Command-first or tab-first application headers**: place a search trigger, workspace switcher, or compact tab strip inside `CenterContent` between the document title and right-side actions.
- **Compact floating toolbars and inspectors**: set `Compact="true"` (`36px` height instead of `44px`) and optionally `ShowCaptionButtons="false"` for docked palettes, inspector panes, or embedded sub-views.
- **Cross-platform branding consistency**: switch `CaptionStyle` between `WindowCaptionStyle.Windows` and `WindowCaptionStyle.MacOS` so traffic lights move to the leading edge while trailing `Actions` stay pinned on the right.

## When not to use

- **Full window shell with sidebar and status bar**: use [Arc window](/arc/arc-window) when you want `TitleBar`, `Sidebar`, scrollable `Children`, `StatusBar`, and `ArcWindowState` transitions wired together automatically.
- **Caption buttons inside a bespoke top-edge layout**: use [Window caption buttons](/arc/window-caption-buttons) directly when your own header structure already manages custom tabs or full-bleed sidebars.
- **In-page content headings and breadcrumbs**: use [Page header](/arc/page-header) for scrollable page headers inside an application view rather than window chrome.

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

<TitleBar Title="AwA.Arc Workbench"
          Subtitle="main · synced"
          Icon="@ArcIcons.Layers"
          CaptionStyle="WindowCaptionStyle.Windows"
          IsMaximized="@_isMaximized.Value"
          OnMinimize="@(() => HandleMinimize())"
          OnMaximizeRestore="@(() => _isMaximized.Value = !_isMaximized.Value)"
          OnClose="@(() => HandleClose())">
</TitleBar>
```

### C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

new TitleBar
{
    Title = "AwA.Arc Workbench",
    Subtitle = "main · synced",
    Icon = ArcIcons.Layers,
    CaptionStyle = WindowCaptionStyle.Windows,
    CenterContent = new Div
    {
        Class = "rounded-full border border-border-subtle bg-surface-muted px-3 py-1 text-[11px] text-muted",
        Children = [new Text("Search commands… ⌘K")],
    },
    Actions = [syncButton],
    OnMinimize = HandleMinimize,
    OnMaximizeRestore = ToggleMaximize,
    OnClose = HandleClose,
};
```

## Examples

### Maximized & borderless tool headers

Toggle `IsMaximized` to switch the maximize glyph to restore, or set `ShowCaptionButtons="false"` with `Compact="true"` for embedded inspector panels and borderless tool headers.

<Demo name="Maximized & borderless tool headers" />

## Anatomy and states

### Layout slots and platform ordering

`TitleBar` divides the horizontal strip into three flex zones (`select-none`, `border-b border-border bg-surface-muted/50 px-3`):

- **Left zone (`flex-1 min-w-0`)**: renders `Leading` (if set), `Icon` (`size-4`), and the `Title` + `Subtitle` baseline stack with `truncate` overflow protection. When `ShowCaptionButtons` is `true` and `CaptionStyle` is `WindowCaptionStyle.MacOS`, the macOS traffic lights are prepended at the very start of this zone.
- **Center zone (`CenterContent`)**: optional `shrink-0` slot centered between the left and right zones for command triggers, search pills, or tabs.
- **Right zone (`shrink-0`)**: renders `Actions` (`gap-1.5`) followed by right-aligned Windows caption buttons when `ShowCaptionButtons` is `true` and `CaptionStyle` is `WindowCaptionStyle.Windows`.

### Density and state variants

- **Standard vs. compact height (`Compact`)**: defaults to `44px` (`h-11`); setting `Compact="true"` reduces height to `36px` (`h-9`) and sets `data-compact="true"`.
- **Maximized state (`IsMaximized`)**: switches the caption cluster's maximize icon to the restore glyph and updates its accessible label.
- **Borderless panels (`ShowCaptionButtons`)**: setting `ShowCaptionButtons="false"` omits the caption button cluster entirely so `TitleBar` acts as a clean panel header.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root and `Rest` forwards unmatched attributes. The root element carries the `arc-title-bar` part class and `data-compact` (`"true"` or `"false"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Hover and focus-ring transitions on the embedded caption controls and trailing `Actions` buttons follow `ArcThemeManager.MotionLevel`: **Full** plays standard color transitions, **Reduced** minimizes motion, and **Off** snaps state changes immediately.

## Accessibility and keyboard

- The root element sets `Role.Region` and `aria-label` (matching `Title` when non-empty, or `"Title bar"` as a fallback) so assistive technologies can identify the header landmark.
- Embedded `WindowCaptionButtons` render as native `<button type="button">` elements with descriptive `aria-label` text (`"Minimize window"`, `"Maximize window"` / `"Restore window"`, `"Close window"`), `Tab` focus navigation, and `Enter`/`Space` activation.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) for any icon-only trigger placed inside `Leading`, `CenterContent`, or `Actions`.

## API reference

Public properties and callbacks on `TitleBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | Platform chrome styling (`Windows` right-aligned icons or `MacOS` left-aligned traffic lights). |
| `Compact` | `bool` | `false` | Compact height variant (`36px` vs default `44px`). |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon glyph. |
| `IsMaximized` | `bool` | `false` | Whether the host window is currently maximized (switches maximize glyph to restore). |
| `ShowCaptionButtons` | `bool` | `true` | Shows the integrated window caption buttons. |
| `Subtitle` | `string?` | `null` | Optional secondary subtitle or document path shown inline beside the title. |
| `Title` | `string` | `""` | Primary window title. |
| `Actions` | `NodeList?` | `null` | Optional trailing action nodes rendered before right-side caption buttons. |
| `CenterContent` | `Node?` | `null` | Optional center slot (for example a search trigger or tab strip). |
| `Leading` | `Node?` | `null` | Optional custom leading slot rendered before the icon and title. |
| `OnClose` | `Action?` | `null` | Invoked when Close is clicked. |
| `OnMaximizeRestore` | `Action?` | `null` | Invoked when Maximize or Restore is clicked. |
| `OnMinimize` | `Action?` | `null` | Invoked when Minimize is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the title bar. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WindowCaptionStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Windows` | `0` | Places Windows icon caption controls at the trailing right edge of the title bar. |
| `MacOS` | `1` | Places macOS circular traffic-light dots at the leading left edge before `Leading` and `Title`. |

## Related

- [Arc window](/arc/arc-window): Desktop window shell combining `TitleBar`, sidebar, viewport body, and status bar.
- [Window caption buttons](/arc/window-caption-buttons): Standalone minimize, maximize/restore, and close controls in Windows or macOS style.
- [Page header](/arc/page-header): In-page header block with breadcrumbs, title, and action bar.
- [Tabs](/arc/tabs): Tab strip suitable for embedding inside `CenterContent`.

## Source

- `src/AwA.Arc.Primitives/Content/TitleBar.cs`
- NuGet package: `AwAUI.Arc`
