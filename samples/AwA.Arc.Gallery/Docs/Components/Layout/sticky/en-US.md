---
title: "Sticky"
summary: "Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation."
---

<Demo name="Live scrollable pinned section headers" />

## When to use

`Sticky` — Sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.

- Use when you need sticky edge-pinning wrapper with configurable offset, z-index and stuck elevation.
- **Dashboard and gallery grids**: organize heterogeneous cards into balanced bento tiles or variable-height masonry columns.
- **Long-scroll navigation helpers**: pin contextual headers or offer quick return-to-top actions on tall pages.
- **Immersive focus views**: expand complex charts, code, or previews into full-viewport overlays with Escape dismissal.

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

### Bottom sticky save bar

Pin form save/discard actions to the bottom edge using StickyEdge.Bottom.

<Demo name="Bottom sticky save bar" />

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

Public properties and callbacks on `Sticky`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoObserveScroll` | `bool` | `true` | Automatically observes the nearest scrollable ancestor when ScrollController is null (default true). |
| `Edge` | `StickyEdge` | `Top` | Edge to stick against: Top or Bottom. |
| `ElevateWhenStuck` | `bool` | `true` | Adds subtle frosted surface backdrop and shadow when stuck (default true). |
| `Enabled` | `bool` | `true` | Temporarily disables sticky behavior when false. |
| `IsStuck` | `bool` | `false` | External stuck override controlling elevated styling (OR'd with automatic scroll detection). |
| `Offset` | `float` | `0` | Pin offset in logical pixels. |
| `ScrollController` | `ScrollController?` | `null` | Optional scroll container controller to observe directly for automatic stuck detection. |
| `ZIndex` | `int` | `20` | Stacking z-index applied while sticky (default 20). |
| `StuckChanged` | `Action<bool>?` | `null` | Raised when automatic stuck state flips. |
| `Children` | `NodeList?` | `null` | Content rendered inside the sticky wrapper. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the wrapper. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `StickyEdge` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Top` | `0` |  |
| `Bottom` | `1` |  |

## Related

- [Back to top](/arc/back-to-top): Floating return-to-top trigger that appears once scroll offset passes a threshold.
- [Cyclic panel](/arc/cyclic-panel): Seamless looping panel cycling items end-to-end across fixed viewport slots.
- [Full screen panel](/arc/full-screen-panel): Container that expands into a full-viewport portal overlay with Escape exit.
- [Tile panel](/arc/tile-panel): Bento dashboard grid supporting per-tile column and row spans.
- [Waterfall panel](/arc/waterfall-panel): Multi-column masonry layout placing variable-height items into the shortest column.

## Source

- `src/AwA.Arc.Primitives/Layout/Sticky.cs`
- NuGet package: `AwAUI.Arc`
