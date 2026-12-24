---
title: "Resizable panels"
summary: "Draggable two-pane split layout with keyboard-accessible Arc grip handle."
---

<Demo name="Default" />

## When to use

`ResizablePanels` divides a container into two interactive panes (`First` and `Second`) separated by a draggable Arc divider handle. Users can adjust the split ratio smoothly by dragging, double-clicking to reset to `InitialRatio`, or stepping with keyboard arrows, making it ideal for dense desktop workspaces that need a definite width or height.

- **Mail and inbox workspaces**: pair a message list (`First`) with a reading pane (`Second`) so readers can widen long threads on demand.
- **Admin triage consoles**: keep a ticket queue beside a detail inspector so agents shrink the list during deep investigations.
- **Query and code studios**: place an SQL or template editor above a results table (`Vertical="true"`) or beside a schema browser.
- **Dashboards with an inspector drawer**: balance a primary chart canvas against a side filter or token configuration panel.

## When not to use

- **An overlay panel that covers page content temporarily**: use [Drawer](/arc/drawer) when the secondary view should slide over and dismiss.
- **Mutually exclusive views** where users only inspect one panel at a time: use [Tabs](/arc/tabs).
- **Vertically stacked sections that collapse in place**: use [Accordion](/arc/accordion).
- **Phone-width viewports** where side-by-side panes become too cramped to read: switch to `Vertical="true"` or [Tabs](/arc/tabs) on compact layouts.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ResizablePanels InitialRatio="0.36"
                 MinRatio="0.2"
                 MaxRatio="0.8"
                 Ratio="@_ratio.Value"
                 RatioChanged="r => _ratio.Value = r"
                 First="@foldersPane"
                 Second="@readingPane"
                 class="h-48 w-full" />

@code {
    readonly State<double> _ratio = new(0.36);
}
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var ratio = new State<double>(0.4);

new ResizablePanels
{
    InitialRatio = 0.4,
    MinRatio = 0.2,
    MaxRatio = 0.8,
    Ratio = ratio.Value,
    RatioChanged = next => ratio.Value = next,
    Class = "h-64 w-full",
    First = new Div { Class = "p-4 text-sm text-secondary", Children = [new Text("Navigation tree")] },
    Second = new Div { Class = "p-4 text-sm text-foreground", Children = [new Text("Document preview")] },
};
```

## Examples

### Vertical

Set `Vertical="true"` to stack `First` above `Second` with a horizontal resize handle, ideal for editors above terminal output or charts above data tables.

<Demo name="Vertical" />

## Anatomy and states

### Anatomy

1. **Container** (`arc-resizable-panels`): a bordered `rounded-panel border-border bg-surface` flex container (`flex-row` when horizontal, `flex-col` when `Vertical` is `true`) with `data-orientation="horizontal" | "vertical"`.
2. **First pane** (`data-slot="arc-resizable-pane"`): sizes via `flex: 0 0 {ratio}%` with `min-w-0 min-h-0 overflow-auto`, clamped between `MinRatio` and `MaxRatio` (internally constrained within `0.05..0.95`).
3. **Divider handle** (`role="separator"`, `tabindex="0"`, `data-slot="arc-resizable-handle"`): a `1 px` hairline rule (`w-px` or `h-px`) flanked by an invisible `12 px` extended grab hit area (`-left-1.5 -right-1.5` or `-top-1.5 -bottom-1.5`), a centered rounded grip pill (`data-slot="arc-resizable-grip"`), and `GripVertical` / `GripHorizontal` icon.
4. **Second pane** (`data-slot="arc-resizable-pane"`): fills remaining space with `flex: 1 1 0%` and `overflow-auto`.

### Controlled and uncontrolled state

- Pass `Ratio` + `RatioChanged` to persist split ratios (for instance in user settings) or coordinate resets from an external toolbar button.
- Leave `Ratio` `null` and set `InitialRatio` (default `0.5`) for self-managed state; double-clicking the grip handle always animates back to `InitialRatio`.
- Nest a second `ResizablePanels` inside `First` or `Second` (e.g., a vertical split inside a horizontal split) to compose three-pane IDE layouts.

### Best practices

- Always give `ResizablePanels` a definite height (such as `h-64` or a `flex-1` parent container) because both panes rely on bounded flex dimensions to scroll internally.
- Choose `MinRatio` and `MaxRatio` so neither pane ever narrows below legible content width—pairing a pane with [Scroll area](/arc/scroll-area) keeps long inner lists tidy.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Pointer dragging updates the first pane's `flex` basis and `aria-valuenow` imperatively via `SetStyleOverride` / `SetAttributeOverride` with zero per-frame DOM rebuilds.
- Double-clicking the handle within `400 ms` and `4 px` smoothly resets to `InitialRatio` using `ArcSpring.Smooth`.
- Honors `ArcThemeManager.MotionLevel`: **Full** animates double-click resets on a smooth spring, while **Reduced** and **Off** snap immediately to `InitialRatio`.

## Accessibility and keyboard

- The divider handle renders with `role="separator"`, `tabindex="0"`, `aria-label="Resize panels"`, `aria-orientation` (`"vertical"` for side-by-side panes, `"horizontal"` for stacked panes), `aria-valuemin`, `aria-valuemax`, and live `aria-valuenow` (percentage `0..100`).
- Provide a custom `aria-label` via `Rest` if multiple `ResizablePanels` groups appear on the same screen so screen reader users can distinguish inner and outer dividers.

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Resizes side-by-side panes by `2%` (`0.02`) per step |
| `ArrowUp` / `ArrowDown` | Resizes vertically stacked panes (`Vertical="true"`) by `2%` (`0.02`) per step |
| `Shift` + Arrow key | Resizes by a larger `10%` (`0.1`) step |
| `Home` | Moves the divider to `MinRatio` |
| `End` | Moves the divider to `MaxRatio` |

## API reference

Public properties and callbacks on `ResizablePanels`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `InitialRatio` | `double` | `0.5` | Initial split ratio (`0..1`) when uncontrolled and target ratio for double-click reset. |
| `MaxRatio` | `double` | `0.85` | Maximum allowed split ratio for the first pane (clamped up to `0.95`). |
| `MinRatio` | `double` | `0.15` | Minimum allowed split ratio for the first pane (clamped down to `0.05`). |
| `Ratio` | `double?` | `null` | Controlled split ratio (`0..1`); pair with `RatioChanged`. |
| `Vertical` | `bool` | `false` | Stacks `First` above `Second` when `true`, or side-by-side when `false`. |
| `First` | `Node?` | `null` | Content rendered inside the primary (left or top) pane. |
| `Second` | `Node?` | `null` | Content rendered inside the secondary (right or bottom) pane. |
| `RatioChanged` | `Action<double>?` | `null` | Invoked with the updated ratio during controlled drags and on drag settle or keyboard steps. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal, or dual-axis content.
- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Tabs](/arc/tabs): Switch between sibling views when only one panel needs to be visible at a time.
- [Drawer](/arc/drawer): Overlay sheet sliding over page content for temporary tasks.

## Source

- `src/AwA.Arc.Primitives/Expand/ResizablePanels.cs`
- NuGet package: `AwAUI.Arc`
