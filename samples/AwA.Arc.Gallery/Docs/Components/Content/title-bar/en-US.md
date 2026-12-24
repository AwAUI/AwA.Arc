---
title: "Title bar"
summary: "Custom window header bar with icon, subtitle, actions and caption buttons."
---

<Demo name="Windows & macOS application title bars" />

## When to use

`TitleBar` — Custom window header bar with icon, subtitle, actions and caption buttons.

- Use when you need custom window header bar with icon, subtitle, actions and caption buttons.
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

### Maximized & borderless tool headers

Toggle IsMaximized to switch the maximize glyph to restore, or hide caption buttons for embedded panels.

<Demo name="Maximized & borderless tool headers" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `TitleBar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CaptionStyle` | `WindowCaptionStyle` | `Windows` | Windows or MacOS button styling. |
| `Compact` | `bool` | `false` | Compact height variant (36px vs 44px). |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon glyph. |
| `IsMaximized` | `bool` | `false` | Whether the host window is currently maximized. |
| `ShowCaptionButtons` | `bool` | `true` | Shows the window caption buttons (default true). |
| `Subtitle` | `string?` | `null` | Optional secondary subtitle or document path. |
| `Title` | `string` | `""` | Primary window title. |
| `Actions` | `NodeList?` | `null` | Optional trailing action nodes rendered before right-side caption buttons. |
| `CenterContent` | `Node?` | `null` | Optional center slot (e.g. search trigger or tab strip). |
| `Leading` | `Node?` | `null` | Optional custom leading slot rendered before the title. |
| `OnClose` | `Action?` | `null` | Invoked when Close is clicked. |
| `OnMaximizeRestore` | `Action?` | `null` | Invoked when Maximize or Restore is clicked. |
| `OnMinimize` | `Action?` | `null` | Invoked when Minimize is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the title bar. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WindowCaptionStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Windows` | `0` |  |
| `MacOS` | `1` |  |

## Related

- [Arc window](/arc/arc-window): Desktop window shell combining TitleBar, sidebar, viewport body and status bar.
- [Window caption buttons](/arc/window-caption-buttons): Minimize, maximize/restore and close controls in Windows or macOS style.

## Source

- `src/AwA.Arc.Primitives/Content/TitleBar.cs`
- NuGet package: `AwAUI.Arc`
