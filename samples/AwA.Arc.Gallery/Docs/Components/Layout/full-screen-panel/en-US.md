---
title: "Full screen panel"
summary: "Container that expands into a full-viewport portal overlay with Escape exit."
---

<Demo name="FLIP morph expandable analytics stage" />

## When to use

`FullScreenPanel` wraps a telemetry canvas, SQL inspector, code viewer, or dashboard card so users can expand it smoothly into a full-viewport portal overlay and return seamlessly to the inline layout. While expanded, a dashed placeholder preserves the panel's original footprint (with a quick **Restore** button) so surrounding content never shifts, and pressing `Escape` exits full screen automatically.

- **Dense analytics charts and telemetry stages**: let analysts inspect fine-grained series or multi-column tables at full viewport size without leaving the dashboard route.
- **Query inspectors and diff/code previews**: wrap SQL or JSON payloads with `Mode="FullScreenMode.Viewport"` to focus inside a framed surface over a blurred scrim.
- **Custom header toolbars**: pass extra filters or export actions into `HeaderActions` so they stay pinned beside the built-in toggle button in both inline and expanded states.

## When not to use

- **Separate modal confirmations or forms**: use [Dialog](/arc/dialog) or [Drawer](/arc/drawer) for transient tasks that do not originate from an inline panel.
- **Whole-window application chrome**: use [Arc window](/arc/arc-window) or [Title bar](/arc/title-bar) to toggle native OS full-screen mode for the entire application window.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

`FullScreenPanel` works uncontrolled with `DefaultFullScreen` or controlled via `IsFullScreen` + `FullScreenChanged`. You can also drive it imperatively via `EnterFullScreen()`, `ExitFullScreen()`, and `ToggleFullScreen()`.

```xml
@using AwA.Arc

<FullScreenPanel Title="Cluster Telemetry Canvas"
                 Mode="FullScreenMode.Overlay"
                 ExitOnEscape="true"
                 ShowToggleButton="true"
                 ShowEscapeHint="true">
    @* Inline content that expands into the portal overlay *@
</FullScreenPanel>
```

```csharp
bool expanded = false;

var panel = new FullScreenPanel
{
    Title = "Cluster Telemetry Canvas",
    Mode = FullScreenMode.Overlay,
    IsFullScreen = expanded,
    FullScreenChanged = v => expanded = v,
    ExitOnEscape = true,
    Children = [canvasContent],
};
```

### Viewport mode container

Choose between `FullScreenMode.Overlay` (default edge-to-edge `fixed inset-0` full-screen surface) and `FullScreenMode.Viewport` (a framed `rounded-surface` card padded `p-4 sm:p-6` over a blurred `bg-scrim` backdrop with `backdrop-filter: blur(6px)`).

<Demo name="Viewport mode container" />

### Anatomy and placeholder preservation

1. **Header bar** (`data-slot="arc-fullscreen-header"`): displays `Title` (truncated cleanly), `HeaderActions`, an optional `"Press Esc to exit"` hint while expanded (`ShowEscapeHint`), and the built-in `"Full screen"` / `"Exit full screen"` toggle button (`ShowToggleButton`).
2. **Scrollable body** (`data-slot="arc-fullscreen-body"`): uses `flex-auto` inline so auto-height panels preserve their intrinsic height without collapsing, and `min-h-0 flex-1 overflow-auto` when expanded inside the fixed viewport.
3. **Footprint-preserving placeholder** (`data-slot="arc-fullscreen-placeholder"`): while expanded into the `Portal` (`OverlayZOrder.Toast - 10`) wrapped in a `DismissableLayer`, an inline dashed box maintains `_savedInlineHeight` (`>= 96` px) and offers a **Restore** button.

### Composition and shell properties

`FullScreenPanel` supports `Class` (merged onto the inline container and its placeholder), `FullScreenClass` (merged onto the expanded surface inside the portal), `Rest` (forwarded unmatched attributes), `HeaderActions`, and `Children`.

### Design tokens

Tokens referenced by this component:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **FLIP spring morph**: before entering full screen, `CaptureInlineGeometry()` records the inline card's `BoundingRect`. On mount inside the portal, `FullScreenPanel` computes bounded translation/scale deltas (`scale = 0.975 → 1.0`, clamped X/Y offsets) and animates a single `MotionValue` (`ArcSpring.Smooth`) on `SetVisualOverride` with zero DOM rebuilds.
- **Reduced / Off**: skips the FLIP spring morph (`_morphProgress.Jump(1.0)`) and mounts the portal surface immediately.

## Accessibility and keyboard

- Toggle button sets `type="button"` and `aria-pressed="true"` / `"false"` reflecting the current state.
- `DismissableLayer` intercepts `Escape` globally when `ExitOnEscape="true"` (and the surface itself handles `Escape` via `OnKeyDown`), restoring the inline layout reliably.
- **Keyboard interaction**:

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus among header actions, toggle button, and panel body controls. |
| `Enter` / `Space` | Activates the focused **Full screen**, **Exit full screen**, or **Restore** button. |
| `Escape` | Exits full-screen mode when `ExitOnEscape="true"`. |

## API reference

Public properties, callbacks, and methods on `FullScreenPanel`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | Optional panel header label displayed beside the toggle button. |
| `Mode` | `FullScreenMode` | `Overlay` | Expanded presentation style (`Overlay` edge-to-edge or `Viewport` framed card over scrim). |
| `IsFullScreen` | `bool?` | `null` | Controlled full-screen expansion state. |
| `DefaultFullScreen` | `bool` | `false` | Initial uncontrolled expansion state. |
| `FullScreenChanged` | `Action<bool>?` | `null` | Invoked when full-screen mode enters or exits. |
| `ShowToggleButton` | `bool` | `true` | Shows the built-in Enter/Exit full-screen toggle button in the header. |
| `ExitOnEscape` | `bool` | `true` | Restores inline layout when pressing `Escape`. |
| `ShowEscapeHint` | `bool` | `true` | Shows the `Press Esc to exit` badge beside the toggle button while expanded. |
| `HeaderActions` | `NodeList?` | `null` | Extra action nodes rendered beside the toggle button in the header bar. |
| `Children` | `NodeList?` | `null` | Content rendered inside the panel body. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the inline panel and its placeholder. |
| `FullScreenClass` | `string?` | `null` | Optional Tailwind classes merged onto the expanded portal surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the panel surface root. |
| `EnterFullScreen()` / `ExitFullScreen()` / `ToggleFullScreen()` | `methods` | `—` | Imperatively enter, exit, or toggle full-screen mode. |

## Supporting types

### `FullScreenMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Overlay` | `0` | Expands the panel edge-to-edge across the entire viewport (`fixed inset-0`). |
| `Viewport` | `1` | Expands into a framed surface padded from viewport edges over a blurred scrim backdrop. |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Sticky](/arc/sticky): Sticky edge-pinning wrapper with configurable offset, z-index, and stuck elevation.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/FullScreenPanel.cs`
- NuGet package: `AwAUI.Arc`
