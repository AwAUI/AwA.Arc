---
title: "Expandable text"
summary: "Long copy preview with inline Show more / Show less expansion."
---

<Demo name="Default" />

## When to use

`ExpandableText` clamps a long paragraph to a set number of visible lines and lets readers expand the full copy in place. It keeps card grids and list rows aligned even when entry lengths vary dramatically, and only displays the toggle when the copy actually overflows.

- **Customer reviews and comments**: show two or three lines per review in a storefront or support queue so readers scan quickly and expand only the detailed entries.
- **Profile and team bios**: keep directory cards uniform in height while allowing colleagues to reveal a person's full background on demand.
- **Product descriptions in a catalog**: clamp verbose copy beneath a title so pricing and primary call-to-action buttons remain above the fold.
- **Release notes and incident summaries**: display the opening summary lines in an activity feed while keeping multi-paragraph explanations tucked cleanly behind a toggle.

## When not to use

- **Required text that users must read** (such as legal terms, refund notices, or actionable error instructions): never hide mandatory copy behind a clamp—render it in full.
- **Rich UI subtrees or selectable formatted blocks** (lists, badges, or mixed nodes): use [Expandable content](/arc/expandable-content), which wraps arbitrary `Content` or `Children` with `ExpandableClamp`.
- **Titled collapsible sections** where each block has its own heading: use [Accordion](/arc/accordion).
- **Summary cards with headers, descriptions, and badges**: use [Expandable card](/arc/expandable-card).
- **Logs or transcripts that need a fixed-height scrollable box**: use [Scroll area](/arc/scroll-area).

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

<ExpandableText Lines="3"
                PreviewLength="150"
                MoreLabel="Show more"
                LessLabel="Show less"
                Text="AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, and accessible primitives into a cohesive cross-platform UI kit."
                class="max-w-lg" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc

var bioOpen = new State<bool>(false);

new ExpandableText
{
    Lines = 2,
    PreviewLength = 120,
    MoreLabel = "Show full bio",
    LessLabel = "Show less",
    Expanded = bioOpen.Value,
    ExpandedChanged = next => bioOpen.Value = next,
    Text = "We moved our entire design engineering team onto the unified AwAUI workspace in a single afternoon, preserving every token preset and keyboard shortcut.",
    Class = "max-w-lg",
};
```

## Examples

### Custom Toggle Labels

Customize `MoreLabel` and `LessLabel` to name what expands—such as `"Show full bio"` or `"Read full changelog"`—and adjust `Lines` or `PreviewLength` for denser cards.

<Demo name="Custom Toggle Labels" />

## Anatomy and states

### Anatomy

1. **Text viewport** (`data-slot="arc-expandable-text-viewport"`): an `overflow-hidden` container holding a wrapping `Text` block (`text-sm leading-relaxed text-foreground`, `22.75 px` per line). When collapsed, `max-height` clamps to `Math.Max(1, Lines) × 22.75 px`.
2. **Fade mask** (`data-slot="arc-expandable-text-fade"`): an `h-8` (`32 px`) soft gradient blending from transparent to `var(--arc-surface)` while collapsed and `IsFadeEnabled` is `true`.
3. **Toggle button** (`data-slot="arc-expandable-text-toggle"`): an accent-tinted `<button type="button">` rendered only when `canExpand` is true, displaying `ArcBlurSwap` text (`MoreLabel` / `LessLabel`) and a 14 px `ChevronDown` glyph (`arc-chevron`).

### Overflow detection and state

- **Dual overflow check**: `ExpandableText` compares measured full text height against `Lines × 22.75 + 2 px` once mounted, falling back to `PreviewLength` (`Text.Length > PreviewLength`) before layout measurement settles. Short copy that fits shows neither fade nor toggle.
- **Controlled / uncontrolled**: pass `Expanded` + `ExpandedChanged` for state ownership, or `DefaultExpanded` for self-managed state.

### Best practices

- Put the most informative sentence first so collapsed previews stand on their own before the toggle.
- Keep `Lines` consistent across sibling cards in a list so rows align predictably when toggles are absent.
- Place `ExpandableText` on a `--arc-surface` surface when `IsFadeEnabled="true"` so the bottom fade dissolves seamlessly into the card background.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- On toggle under `ArcMotionLevel.Full`, `ExpandableText` measures the full text height and animates the viewport height imperatively via `MotionValue` and `ArcSpring.Smooth`, allowing mid-flight click reversals without rebuilding DOM nodes.
- The bottom fade transitions opacity over `240 ms`, the toggle label swaps with `ArcBlurSwap` (`ArcSwapMode.BlurSwap`), and the chevron rotates 180°.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring height motion and blur-swap label transitions, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- The full `Text` string remains in the DOM even when visually clamped, so screen readers can read the entire paragraph without toggling.
- The toggle button renders as `<button type="button">` with `aria-expanded` (`"true"` / `"false"`), and the fade overlay sets `aria-hidden="true"`.
- Write clear, self-contained `MoreLabel` and `LessLabel` verbs (or supply `aria-label` via `Rest`) so assistive technology announces the action cleanly.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the Show more / Show less toggle button when overflow exists |
| `Enter` / `Space` | Expands or collapses the clamped paragraph |

## API reference

Public properties and callbacks on `ExpandableText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `false` | Initial expanded state when uncontrolled. |
| `Expanded` | `bool?` | `null` | Controlled expanded state; pair with `ExpandedChanged`. |
| `IsFadeEnabled` | `bool` | `true` | Applies a soft bottom gradient mask (`--arc-surface`) while collapsed. |
| `LessLabel` | `string` | `"Show less"` | Toggle label displayed while expanded. |
| `Lines` | `int` | `3` | Number of visible lines when collapsed (clamped to at least `1`). |
| `MoreLabel` | `string` | `"Show more"` | Toggle label displayed while collapsed. |
| `PreviewLength` | `int` | `160` | Character count threshold used as an overflow fallback before layout measurement. |
| `Text` | `string` | `""` | Full plain-text copy displayed and clamped by the control. |
| `ExpandedChanged` | `Action<bool>?` | `null` | Callback invoked with the next boolean state whenever expansion toggles. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Expandable content](/arc/expandable-content): Rich-content disclosure clamp (`ExpandableClamp`) for arbitrary UI subtrees.
- [Expandable card](/arc/expandable-card): Arc surface card whose detail body toggles cleanly on header click.
- [Accordion](/arc/accordion): Single or multi-open disclosure sections with rotating chevrons and clean dividers.
- [Scroll area](/arc/scroll-area): Bounded overflow scroll viewport for vertical, horizontal, or dual-axis content.
- [Resizable panels](/arc/resizable-panels): Draggable two-pane split layout with keyboard-accessible Arc grip handle.

## Source

- `src/AwA.Arc.Primitives/Expand/ExpandableText.cs`
- NuGet package: `AwAUI.Arc`
