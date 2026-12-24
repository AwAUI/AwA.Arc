---
title: "Button group"
summary: "Joins related buttons along a horizontal or vertical seam with merged corner radii, a stationary group frame, and a gliding hover highlight."
---

<Demo name="Document actions" />

## When to use

`ButtonGroup` joins two to five related [Button](/arc/button) actions on a single object inside one unified container. When `Attached` is `true` (default), segments share a single rounded border and surface while a zero-rebuild gliding highlight tracks the pointer across buttons; when `Attached` is `false`, buttons space out cleanly with `gap-2` in a row or column.

- **Document and file headers**: group "Share", "Duplicate", and "Archive" in the top-right header of a deck or report so actions read as operating on that document together.
- **Zoom and viewport controls**: join "Zoom out", a live percentage reset button ("100%"), and "Zoom in" so the value sits directly between the controls that adjust it.
- **Reply and triage bars**: place "Reply", "Reply all", and "Forward" together at the foot of a support ticket or thread as one cohesive action strip.
- **Compact formatting or insert rails**: stack icon-only or labelled buttons vertically (`Orientation="Orientation.Vertical"`) beside a canvas or rich-text editor.

## When not to use

- **Options that stay selected, such as a view mode or billing period**: use [Segmented control](/arc/segmented-control) or [Toggle group](/arc/toggle-group); segments in a `ButtonGroup` trigger actions rather than holding persistent selection state.
- **One default action paired with secondary alternatives in a dropdown**: use [Split button](/arc/split-button), which emphasizes the primary action and tucks less common options into a menu.
- **Switching between panels or views**: use [Tabs](/arc/tabs), which renders an active indicator tied to visible tab panels.
- **Icon-only trays that float over a canvas with shortcut tooltips**: use [Floating button group](/arc/floating-button-group) or [Expanding button group](/arc/expanding-button-group) when you want hover-revealed labels or a translucent overlay tray.
- **A long list of commands**: use [Dropdown menu](/arc/dropdown-menu) instead of crowding six or more segments into one horizontal bar.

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

<ButtonGroup Attached="true" Orientation="Orientation.Horizontal" aria-label="Document actions">
    <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="_ => Share()">Share</Button>
    <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="_ => Duplicate()">Duplicate</Button>
    <Button Variant="ButtonVariant.Ghost" Size="ControlSize.Small" OnClick="_ => Archive()">Archive</Button>
</ButtonGroup>
```

### Programmatic C# usage

```csharp
var group = new ButtonGroup
{
    Orientation = Orientation.Horizontal,
    Attached = true,
    Children =
    [
        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new Text("Share")] },
        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new Text("Duplicate")] },
        new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new Text("Archive")] },
    ],
};
```

## Examples

### Vertical & Detached

Switch `Orientation` to `Orientation.Vertical` to stack buttons in a column, or set `Attached="false"` for spaced clusters with `gap-2`.

<Demo name="Vertical & Detached" />

## Anatomy and states

### Anatomy

1. **Group container**: renders a `role="group"` container (`div`) with `rounded-control`, `border-border`, `bg-surface`, and `shadow-resting` when `Attached` is `true`, or a `gap-2` flex container when `Attached` is `false`.
2. **Gliding highlight (`data-slot="arc-button-group-highlight"`)**: when `Attached` is `true`, a pointer-transparent `Span` (`rounded-[14px] bg-surface-muted`) sits `3px` inside the hovered segment and updates its `transform`, `width`, `height`, and `opacity` imperatively on `OnPointerMove` without rebuilding the component tree.
3. **Segment children**: standard Arc [Button](/arc/button) instances (typically `Ghost` or `Secondary` at `Small` or `Medium` size) arranged with `flex-row` or `flex-col`, elevating focused segments (`focus-visible:z-20`) above neighbors.

### Orientation and attachment modes

- **`Attached="true"`** (default): merges touching buttons inside a single framed surface (`overflow-hidden rounded-control border`) and enables the gliding hover highlight.
- **`Attached="false"`**: renders separate buttons spaced by `gap-2` (`8px`) without a shared outer border or gliding overlay.
- **`Orientation`**: `Orientation.Horizontal` lays children out in a row (`flex-row`); `Orientation.Vertical` stacks children in a column (`flex-col`).

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the container, `Rest` forwards unmatched attributes (including `aria-label`), and `Children` accepts any `NodeList` of buttons.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Zero-rebuild gliding highlight**: in `Attached` mode, moving the pointer across child buttons repositions the `3px`-inset highlight directly via element style overrides without incrementing `BuildCount` or triggering DOM re-renders; leaving the container fades its `opacity` back to `0`.
- **Stationary frame**: inner buttons handle their own press feedback while the shared outer group frame stays still.

## Accessibility and keyboard

- Sets `role="group"` by default (unless overridden via `Rest`) along with `data-orientation` and `data-attached`.
- Always provide a descriptive `aria-label` (for example `aria-label="Document actions"`) on the `ButtonGroup` so screen readers announce the group context before reading individual buttons.
- The gliding highlight element carries `aria-hidden="true"` so it is ignored by assistive technology.
- Every child [Button](/arc/button) remains in the `Tab` order and responds to `Enter` / `Space` activation with its own `focus-visible` ring.

## API reference

Public properties and callbacks on `ButtonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Attached` | `bool` | `true` | Joins child buttons inside a shared bordered surface with a gliding hover highlight when `true`, or spaces them with `gap-2` when `false`. |
| `Orientation` | `Orientation` | `Orientation.Horizontal` | Arranges grouped buttons horizontally (`Horizontal`) or vertically (`Vertical`). |
| `Children` | `NodeList?` | `null` | Button elements placed inside the group. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes (such as `aria-label`) forwarded to the rendered root element. |

## Supporting types

### `Orientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Horizontal` | `0` | Arranges child buttons side by side in a horizontal row. |
| `Vertical` | `1` | Stacks child buttons vertically in a column. |

## Related

- [Button](/arc/button): Primary, secondary, ghost, danger, and text actions with spring press scale and loading state.
- [Floating button group](/arc/floating-button-group): Quiet floating toolbar tray with one shared morphing highlight and shortcut tooltips.
- [Expanding button group](/arc/expanding-button-group): Compact icon pill where the hovered or focused action expands its label in place.
- [Split button](/arc/split-button): Pairs a primary action with a secondary chevron menu for alternate commands.
- [Segmented control](/arc/segmented-control): Mutually exclusive option selector with an active sliding pill indicator.
- [Toggle group](/arc/toggle-group): Single or multi-select toggle buttons sharing a connected toolbar surface.

## Source

- `src/AwA.Arc.Primitives/Buttons/ButtonGroup.cs`
- NuGet package: `AwAUI.Arc`
