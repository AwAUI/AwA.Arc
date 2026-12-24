---
title: "Expandable content"
summary: "Rich-content disclosure clamp (ExpandableClamp) with fade mask and Read more toggle."
---

<Demo name="Release changelog disclosure with soft fade" />

## When to use

`ExpandableContent` extends `ExpandableClamp` to clamp arbitrary UI subtrees—bulleted changelogs, formatted callouts, selectable text, or technical logs—to a compact `Lines × LineHeight` preview (or explicit `CollapsedHeight`) with an optional bottom fade mask and a Read more / Show less toggle.

- **Release changelogs and patch notes**: show the headline summary and first couple of bullet points inside a card while letting readers expand the full list of changes in place.
- **Selectable messages and support transcripts**: wrap formatted paragraphs, inline badges, or selectable text blocks that plain `ExpandableText` cannot host directly.
- **Technical diagnostics and build logs**: disable the bottom fade (`IsFadeEnabled="false"`) and use domain-specific labels such as `"Show full specification"` / `"Collapse specification"` for crisp, hard-clipped log previews.
- **Editorial callouts and feature summaries**: cap mixed rich nodes (headings, lists, and code chips) at a uniform preview height across cards in a grid.

## When not to use

- **Plain unstyled text strings** that only need line clamping on a single string property: use [Expandable text](/arc/expandable-text), which takes `Text` directly without extra wrapper nodes.
- **Titled collapsible sections** where readers scan headings before opening answers: use [Accordion](/arc/accordion).
- **A summary card with its own header, badge, and bordered surface**: use [Expandable card](/arc/expandable-card).
- **Fixed-height regions that must scroll internally** instead of growing the page: use [Scroll area](/arc/scroll-area).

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

<ExpandableContent Lines="3"
                   MoreLabel="Read more"
                   LessLabel="Show less"
                   class="w-full max-w-xl">
    <div class="flex flex-col gap-2 text-sm text-secondary">
        <text class="font-medium text-foreground">AwA.Arc v2.4 release notes</text>
        <text>• Unified OKLCH design tokens with light, dark, and Pixel presets.</text>
        <text>• Zero-reflection NativeAOT compilation across pickers and grids.</text>
        <text>• Spring-damped physical motion curves pre-baked into CSS tokens.</text>
    </div>
</ExpandableContent>
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var expanded = new State<bool>(false);

new ExpandableContent
{
    Lines = 3,
    LineHeight = 24,
    Expanded = expanded.Value,
    ExpandedChanged = next => expanded.Value = next,
    Content = new Div
    {
        Class = "flex flex-col gap-2 text-sm text-secondary",
        Children =
        [
            new Text("AwA.Arc v2.4 release notes") { Class = "font-medium text-foreground" },
            new Text("• Unified OKLCH design tokens with light, dark, and Pixel presets."),
            new Text("• Zero-reflection NativeAOT compilation across pickers and grids."),
            new Text("• Spring-damped physical motion curves pre-baked into CSS tokens."),
        ],
    },
};
```

## Examples

### Custom labels & fade disabled

Customize `MoreLabel` and `LessLabel` to describe the exact payload being revealed, or set `IsFadeEnabled="false"` for hard-clipped technical logs and monospace output.

<Demo name="Custom labels & fade disabled" />

## Anatomy and states

### Anatomy

1. **Viewport** (`data-slot="arc-expandable-content-viewport"`): an `overflow-hidden` relative container constrained to `max-height: {collapsedH}px` when collapsed (computed from `CollapsedHeight` when set, otherwise `Math.Max(1, Lines) × Math.Max(12, LineHeight)`).
2. **Rich body**: renders `Content` when non-null, falling back to `Children` (`w-full text-sm leading-relaxed text-foreground`). After layout, `ExpandableClamp` measures the natural bounding height to detect overflow.
3. **Fade mask** (`data-slot="arc-expandable-content-fade"`): an `h-8` (`32 px`) bottom gradient (`transparent` to `var(--arc-surface)`) shown when `IsFadeEnabled` is `true` and collapsed; fades out smoothly over `240 ms` when expanded.
4. **Toggle button** (`data-slot="arc-expandable-content-toggle"`): an accent-tinted `<button type="button">` below the viewport displaying `ArcBlurSwap` text (`MoreLabel` / `LessLabel`) alongside a 14 px `ChevronDown` glyph (`arc-chevron`).

### Controlled, uncontrolled, and overflow detection

- Pass `Expanded` + `ExpandedChanged` for controlled ownership, or `DefaultExpanded="true"` for uncontrolled initial expansion.
- `AlwaysShowToggle` defaults to `true` so the toggle renders immediately before the post-layout measurement pass; set `AlwaysShowToggle="false"` to hide the toggle whenever measured content fits within `collapsedH + 2 px`.
- When both `Content` and `Children` are supplied, `Content` takes precedence.

### Best practices

- Choose `LineHeight` (default `24`) or `CollapsedHeight` to match the typography and vertical spacing inside your rich subtree so the clamp lands cleanly between lines rather than slicing a row in half.
- Place `ExpandableContent` on a `--arc-surface` background (such as a card or panel) when `IsFadeEnabled="true"` because the gradient blends to `var(--arc-surface)`.
- Keep required warnings, legal terms, or interactive submit buttons outside the clamped region so users never miss mandatory actions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- On toggle under `ArcMotionLevel.Full`, `ExpandableClamp` measures the full body height and animates the viewport height imperatively via `MotionValue` and `ArcSpring.Smooth` (interruptible mid-flight without rebuilding child DOM).
- The bottom fade mask transitions opacity over `240 ms`, the toggle label swaps with `ArcBlurSwap` (`ArcSwapMode.BlurSwap`), and the 14 px chevron rotates 180°.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring height motion and blur-swap label transitions, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- The toggle button renders as `<button type="button">` with `aria-expanded` (`"true"` / `"false"`), and the decorative fade overlay carries `aria-hidden="true"`.
- Full rich content remains in the DOM when collapsed so assistive technology can still read the full section; avoid hiding interactive buttons below the clamp edge without expanding first.
- Provide a descriptive `aria-label` (via `Rest` or explicit toggle copy such as `"Show full specification"`) so screen reader users hear what expands.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the Read more / Show less toggle button |
| `Enter` / `Space` | Expands or collapses the rich content viewport |

## API reference

Public properties and callbacks on `ExpandableContent` (inheriting `ExpandableClamp`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AlwaysShowToggle` | `bool` | `true` | Always displays the toggle button even when layout height has not been measured yet or does not overflow. |
| `CollapsedHeight` | `double?` | `null` | Optional explicit collapsed height override in logical pixels (takes precedence over `Lines × LineHeight`). |
| `DefaultExpanded` | `bool` | `false` | Initial expanded state when uncontrolled. |
| `Expanded` | `bool?` | `null` | Controlled expanded state; pair with `ExpandedChanged`. |
| `IsFadeEnabled` | `bool` | `true` | Applies a soft bottom gradient mask (`--arc-surface`) while collapsed. |
| `LessLabel` | `string` | `"Show less"` | Toggle label displayed while expanded. |
| `LineHeight` | `double` | `24` | Height of one line in logical pixels (clamped to a minimum of `12`). |
| `Lines` | `int` | `3` | Number of visible lines when collapsed (clamped to a minimum of `1`). |
| `MoreLabel` | `string` | `"Read more"` | Toggle label displayed while collapsed. |
| `Content` | `Node?` | `null` | Single rich content node to clamp (takes precedence over `Children` when set). |
| `ExpandedChanged` | `Action<bool>?` | `null` | Invoked with the next boolean state when expanded state toggles. |
| `Children` | `NodeList?` | `null` | Arbitrary child nodes to clamp when `Content` is not set. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Expandable text](/arc/expandable-text): Long plain-text copy preview with inline Show more / Show less expansion.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal, or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ExpandableClamp.cs`
- NuGet package: `AwAUI.Arc`
