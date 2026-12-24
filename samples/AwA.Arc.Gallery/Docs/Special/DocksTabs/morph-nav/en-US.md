---
title: "Morph nav"
summary: "Navigation capsule morphing cleanly between active routes."
---

<Demo name="MorphNav" />

## When to use

`MorphNav` — Navigation capsule morphing cleanly between active routes.

- Use when you need navigation capsule morphing cleanly between active routes.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`MorphNav` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Navigation capsule morphing cleanly between active routes.
- Single-surface morphing site navigation bar matching official Arc `MorphNav` 1:1: a centered pill bar (56 px, or 46 px in IsCompact mode with the brand name smoothly folding away) featuring a spring-gliding item highlight, hover-intent (60 ms open / immediate neighbour switch / 180 ms close), a single rounded surface springing between panels (grow 0.44/0.06, shrink 0.35/0) with overlapping directional slide + blur crossfades, responsive folding into a grouped menu below CollapseBelow (720 px), and an inline 4-tier ranked search view inside the same surface.
- All continuous motion runs via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `listbox`, `navigation`, `option`, `region`.
- **ARIA attributes**: `aria-current`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Single-surface morphing site navigation bar matching official Arc `MorphNav` 1:1: a centered pill bar (56 px, or 46 px in IsCompact mode with the brand name smoothly folding away) featuring a spring-gliding item highlight, hover-intent (60 ms open / immediate neighbour switch / 180 ms close), a single rounded surface springing between panels (grow 0.44/0.06, shrink 0.35/0) with overlapping directional slide + blur crossfades, responsive folding into a grouped menu below CollapseBelow (720 px), and an inline 4-tier ranked search view inside the same surface.

## API reference

Public properties and callbacks on `MorphNav`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActionIcon` | `SvgDocument?` | `null` | Controls the action icon setting. |
| `ActionLabel` | `string?` | `"Get started"` | Text used for the action label. |
| `BrandHref` | `string?` | `"/"` | Text value controlling the component's brand href content. |
| `BrandName` | `string?` | `"Arc Studio"` | Product or brand name rendered by the component. |
| `CloseOnOutsideClick` | `bool` | `true` | Controls the close on outside click behavior or state. |
| `CloseSearchLabel` | `string` | `"Close search"` | Text used for the close search label. |
| `CollapseBelow` | `double` | `720` | Controls the collapse below setting. |
| `Current` | `string?` | `null` | Text value controlling the component's current content. |
| `IsCompact` | `bool` | `false` | Controls whether the component is in the compact state. |
| `Label` | `string` | `"Primary navigation"` | Visible label text rendered by the control. |
| `MenuLabel` | `string` | `"Menu"` | Text used for the menu label. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides or selects the Arc motion intensity used by this component. |
| `NoResultsFormat` | `string` | `"No results for “{0}”"` | Text value controlling the component's no results format content. |
| `ReduceTransparency` | `bool` | `false` | Controls the reduce transparency behavior or state. |
| `ResultsFormat` | `string` | `"{0} results"` | Text value controlling the component's results format content. |
| `SearchLabel` | `string` | `"Search"` | Text used for the search label. |
| `SearchPlaceholder` | `string` | `"Search components, tokens, guides..."` | Placeholder text displayed in the search input. |
| `SearchResultsLabel` | `string` | `"Search results"` | Text used for the search results label. |
| `SingleResultLabel` | `string` | `"1 result"` | Text used for the single result label. |
| `SuggestedLabel` | `string` | `"Suggested"` | Text used for the suggested label. |
| `ViewportWidth` | `double?` | `null` | Controls the viewport width setting. |
| `Items` | `IReadOnlyList<MorphNavItem>?` | `null` | Items rendered or managed by the component. |
| `SearchEntries` | `IReadOnlyList<MorphNavSearchEntry>?` | `null` | Collection or structured search entries data consumed by the component. |
| `BrandMark` | `Node?` | `null` | Content slot for brand mark. |
| `OnActionInvoked` | `Action?` | `null` | Invoked when the action invoked event occurs; inspect the delegate signature for its event payload. |
| `OnNavigate` | `Action<MorphNavNavigateEvent>?` | `null` | Invoked when the navigate event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<MorphNav>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsCollapsed` | `bool` | `not extracted` | Read-only is collapsed state exposed by the component. |
| `IsSearchOpen` | `bool` | `not extracted` | Read-only is search open state exposed by the component. |
| `OpenValue` | `string?` | `not extracted` | Read-only open value state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MorphNavItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `Links` | `IReadOnlyList<MorphNavLink>` | `—` | Collection data supplied by the consuming application. |
| `Columns` | `int` | `—` | Link columns in the panel: 1 or 2. 0 (default) uses 2 columns for more than 3 links and 1 otherwise. |
| `Feature` | `MorphNavStory?` | `—` | Structured data supplied by the consuming application. |
| `FeatureNode` | `Node?` | `—` | Optional custom feature node beside the links (used when Feature is null). |
| `FooterText` | `string?` | `—` | Optional secondary footer text under the links behind a hairline. |
| `FooterLink` | `MorphNavLink?` | `—` | Optional footer link with right arrow under the links behind a hairline. |
| `FooterNode` | `Node?` | `—` | Optional custom footer node under the links behind a hairline. |
| `HasPanel` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `MorphNavLink` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |

### `MorphNavNavigateEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `Section` | `string?` | `—` | Text data supplied by the consuming application. |
| `Destination` | `object?` | `—` | The chosen object (MorphNavItem, MorphNavLink, MorphNavStory, or MorphNavSearchEntry), or null for the brand. |

### `MorphNavSearchEntry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Group` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `Keywords` | `string?` | `—` | Text data supplied by the consuming application. |

### `MorphNavStory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Href` | `string?` | `—` | Text data supplied by the consuming application. |
| `AccentColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Image` | `Bitmap?` | `—` | Optional bitmap cropped to 16:10 (`UniformToFill`) at the top of the card. |
| `SceneIndex` | `int?` | `—` | Optional procedural `PhotosDemoArt` landscape scene index (0..11) when Image is null. |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Orbit menu](/arc/orbit-menu): Radial orbital command wheel with spring-deployed actions.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MorphNav.cs`
- NuGet package: `AwAUI.Arc.Special`
