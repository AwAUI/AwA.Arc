---
title: "Expandable content"
summary: "Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle."
---

<Demo name="Release changelog disclosure with soft fade" />

## When to use

`ExpandableContent` — Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.

- Use when you need rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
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

## Examples

### Custom labels & fade disabled

Customize MoreLabel and LessLabel or turn off IsFadeEnabled for hard-clipped technical logs.

<Demo name="Custom labels & fade disabled" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle.
- Rich-content expandable container wrapping arbitrary UI Content or Children with ExpandableClamp's line clamping, bottom fade mask, and Read more / Show less toggle.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ExpandableContent`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AlwaysShowToggle` | `bool` | `true` | Always displays the toggle button even when layout height has not been measured yet (default true). |
| `CollapsedHeight` | `double?` | `null` | Optional explicit collapsed height override in logical pixels. |
| `DefaultExpanded` | `bool` | `false` | Initial uncontrolled expanded state. |
| `Expanded` | `bool?` | `null` | Controlled expanded state. |
| `IsFadeEnabled` | `bool` | `true` | Applies a soft bottom gradient mask while collapsed. |
| `LessLabel` | `string` | `"Show less"` | Toggle label when expanded. |
| `LineHeight` | `double` | `24` | Height of one line in logical pixels (default 24). |
| `Lines` | `int` | `3` | Number of visible lines when collapsed (default 3). |
| `MoreLabel` | `string` | `"Read more"` | Toggle label when collapsed. |
| `Content` | `Node?` | `null` | Single rich content node to clamp (takes precedence over Children when set). |
| `ExpandedChanged` | `Action<bool>?` | `null` | Invoked when expanded state toggles. |
| `Children` | `NodeList?` | `null` | Arbitrary child nodes to clamp. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Expandable text](/arc/expandable-text): Long copy preview with inline Show more / Show less expansion.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ExpandableClamp.cs`
- NuGet package: `AwAUI.Arc`
