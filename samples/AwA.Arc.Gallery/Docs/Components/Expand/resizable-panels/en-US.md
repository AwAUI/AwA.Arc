---
title: "Resizable panels"
summary: "Draggable two-pane split layout with keyboard-accessible Arc grip handle."
---

<Demo name="Default" />

## When to use

`ResizablePanels` — Draggable two-pane split layout with keyboard-accessible Arc grip handle.

- Use when you need draggable two-pane split layout with keyboard-accessible Arc grip handle.
- **Progressive disclosure**: keep long FAQs, inspector panels, or verbose copy concise until the user requests details.
- **Split workspace layouts**: let power users resize sidebars, previews, and code panes to fit their screen.
- **Bounded scrolling regions**: contain tall lists or logs inside fixed-height panels without breaking outer page layout.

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

## Examples

### Vertical

Set Vertical = true to stack panes top-to-bottom with a horizontal resize handle.

<Demo name="Vertical" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Draggable two-pane split layout with keyboard-accessible Arc grip handle.
- Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.
- **ARIA attributes**: `aria-hidden`, `aria-orientation`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Draggable two-pane split layout with keyboard-accessible Arc grip handle.
- **Responsive**: Two panes separated by an interactive draggable Arc grip handle supporting zero-rebuild pointer drag, smooth spring double-click reset, and keyboard resizing.

## API reference

Public properties and callbacks on `ResizablePanels`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `InitialRatio` | `double` | `0.5` | Starting split ratio (0..1) and double-click reset target. |
| `MaxRatio` | `double` | `0.85` | Controls the max ratio setting. |
| `MinRatio` | `double` | `0.15` | Controls the min ratio setting. |
| `Ratio` | `double?` | `null` | Controls the ratio setting. |
| `Vertical` | `bool` | `false` | Stacks panes top-to-bottom when true, or side-by-side when false. |
| `First` | `Node?` | `null` | Content slot for first. |
| `Second` | `Node?` | `null` | Content slot for second. |
| `RatioChanged` | `Action<double>?` | `null` | Invoked after ratio changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.

## Source

- `src/AwA.Arc.Primitives/Expand/ResizablePanels.cs`
- NuGet package: `AwAUI.Arc`
