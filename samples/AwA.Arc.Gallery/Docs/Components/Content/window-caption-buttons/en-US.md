---
title: "Window caption buttons"
summary: "Minimize, maximize/restore and close controls in Windows or macOS style."
---

<Demo name="Interactive Windows & macOS caption clusters" />

## When to use

`WindowCaptionButtons` — Minimize, maximize/restore and close controls in Windows or macOS style.

- Use when you need minimize, maximize/restore and close controls in Windows or macOS style.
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

### Dialog & utility capability flags

Hide or disable individual buttons with CanMinimize, CanMaximize, and CanClose.

<Demo name="Dialog & utility capability flags" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `WindowCaptionButtons`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CanClose` | `bool` | `true` | Shows the close button when true (default true). |
| `CanMaximize` | `bool` | `true` | Shows the maximize/restore button when true (default true). |
| `CanMinimize` | `bool` | `true` | Shows the minimize button when true (default true). |
| `IsMaximized` | `bool` | `false` | Switches the maximize glyph to restore. |
| `StyleMode` | `WindowCaptionStyle` | `Windows` | Windows icons or macOS traffic-light dots. |
| `OnClose` | `Action?` | `null` | Invoked when Close is clicked. |
| `OnMaximizeRestore` | `Action?` | `null` | Invoked when Maximize or Restore is clicked. |
| `OnMinimize` | `Action?` | `null` | Invoked when Minimize is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the cluster container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `WindowCaptionStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Windows` | `0` |  |
| `MacOS` | `1` |  |

## Related

- [Arc window](/arc/arc-window): Desktop window shell combining TitleBar, sidebar, viewport body and status bar.
- [Title bar](/arc/title-bar): Custom window header bar with icon, subtitle, actions and caption buttons.

## Source

- `src/AwA.Arc.Primitives/Content/WindowCaptionButtons.cs`
- NuGet package: `AwAUI.Arc`
