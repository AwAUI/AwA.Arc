---
title: "Mega menu morph"
summary: "Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections."
---

<Demo name="Preview" />

## When to use

`MegaMenuMorph` — Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.

- Use when you need top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.
- **Section switching inside a page**: split settings, detail views, or analytics reports into scannable tabs without losing context.
- **Hierarchy and orientation**: show the user's current path inside nested folders, catalogs, or documentation trees.
- **Paged collections**: navigate large query results cleanly with predictable page controls and compact ellipsis.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Pro` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Pro
```

```csharp
ArcTheme.Register();
AwA.Arc.Pro.ArcProControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Pro

<MegaMenuMorph BrandName="Tally"
               CurrentSectionId="products"
               Sections="@_sections"
               PlainLinks="@_plainLinks"
               OnLinkSelect="link => Navigate(link.Title)" />
```

## Examples

### Standalone pill bar

Without BrandName or Actions, MegaMenuMorph renders a compact pill trigger bar matching AwA.Arc directly. Sweep across Product (300 px), Teams (620 px with featured card), and Resources (460 px with status footer) to inspect asymmetric spring morphing and viewport edge clamping.

<Demo name="Standalone pill bar" />

### Click-only & keyboard navigation

Set OpensOnHover = false for explicit click/tap or keyboard operation. Use ArrowLeft / ArrowRight / Home / End to move across triggers (carrying an open panel along), ArrowDown to enter the panel, Up / Down / Tab to walk links, and Escape to close and return focus.

<Demo name="Click-only & keyboard navigation" />

## Anatomy and states

Use MegaMenuMorph for top-level site navigation with 2–5 rich sections of varying column counts. Keep links scannable with short 1-line descriptions, reserve featured cards for key announcements, and leave OpenDelay (80 ms) and CloseDelay (220 ms) at their defaults so diagonal pointer movement never feels jittery.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.
- Arc Pro site navigation bar whose dropdowns share one floating morphing surface: hovering a trigger glides a pill highlight on Snappy, opens after a hover-intent delay (OpenDelay = 80 ms), morphs `(X, Width, Height)` and the caret on `SpringSpec.FromVisual(0.38, 0)` when moving between neighbours, crossfade-slides leaving and entering pages 36 px from the travel direction, and fades/lifts cleanly on open and close.
- All 60 fps continuous motion runs via direct SetStyleOverrides mutations on retained handles with zero per-frame component rebuilds.
- Use MegaMenuMorph for top-level site navigation with 2–5 rich sections of varying column counts.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `region`.
- **ARIA attributes**: `aria-current`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: Top navigation bar with gliding highlight pill and a shared floating viewport that morphs across sections.
- **Responsive**: Arc Pro site navigation bar whose dropdowns share one floating morphing surface: hovering a trigger glides a pill highlight on Snappy, opens after a hover-intent delay (OpenDelay = 80 ms), morphs `(X, Width, Height)` and the caret on `SpringSpec.FromVisual(0.38, 0)` when moving between neighbours, crossfade-slides leaving and entering pages 36 px from the travel direction, and fades/lifts cleanly on open and close.
- **Responsive**: Keep links scannable with short 1-line descriptions, reserve featured cards for key announcements, and leave OpenDelay (80 ms) and CloseDelay (220 ms) at their defaults so diagonal pointer movement never feels jittery.
- **Performance**: All 60 fps continuous motion runs via direct SetStyleOverrides mutations on retained handles with zero per-frame component rebuilds.

## API reference

Public properties and callbacks on `MegaMenuMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandName` | `string?` | `null` | Optional brand mark and wordmark rendered at the leading edge of the bar. |
| `CloseDelay` | `TimeSpan` | `220 ms` | Grace delay before closing after the pointer leaves both bar and panel. |
| `CurrentSectionId` | `string?` | `null` | Marks the active section with full foreground text and a bottom accent indicator. |
| `DefaultOpenIndex` | `int?` | `null` | Optional section index to open immediately on initial mount. |
| `Label` | `string` | `"Main"` | Accessible aria-label for the navigation landmark. |
| `MaxPanelWidth` | `double` | `760` | Upper clamp for floating panel width in pixels. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-control motion override (Full, Reduced, or Off). |
| `OpenDelay` | `TimeSpan` | `80 ms` | Hover-intent delay before opening from closed; switches between open panels are instant. |
| `OpensOnHover` | `bool` | `true` | When false, hover only glides the highlight pill and panels open on click or keyboard. |
| `ShowSafeArea` | `bool` | `false` | Displays a badge when hover-intent protection is active. |
| `Actions` | `IReadOnlyList<MegaMenuAction>?` | `null` | Trailing header action buttons (e.g. Sign in, Start now). |
| `PlainLinks` | `IReadOnlyList<string>?` | `null` | Top-level plain link labels without a dropdown panel (e.g. Pricing). |
| `Sections` | `IReadOnlyList<MegaMenuSection>` | `[]` | Top-level sections with column count, target panel width, optional featured card, group heading, and footer band. |
| `OnLinkSelect` | `Action<MegaMenuLink>?` | `null` | Invoked when a link inside an open panel is clicked or activated. |
| `OnNavigate` | `Action<string>?` | `null` | Invoked with the destination label for links, featured cards, plain links, brand, or actions. |
| `OnReady` | `Action<MegaMenuMorph>?` | `null` | Optional callback invoked after mount with this component instance. |
| `Class` | `string?` | `null` | Additional CSS classes applied to the root navigation container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `CurrentCaretX` | `double` | `not extracted` | Read-only current caret x state exposed by the component. |
| `CurrentHighlightOpacity` | `double` | `not extracted` | Read-only current highlight opacity state exposed by the component. |
| `CurrentHighlightRect` | `Rect` | `not extracted` | Read-only current highlight rect state exposed by the component. |
| `CurrentIncomingOpacity` | `double` | `not extracted` | Read-only current incoming opacity state exposed by the component. |
| `CurrentIncomingShiftX` | `double` | `not extracted` | Read-only current incoming shift x state exposed by the component. |
| `CurrentOutgoingOpacity` | `double` | `not extracted` | Read-only current outgoing opacity state exposed by the component. |
| `CurrentOutgoingShiftX` | `double` | `not extracted` | Read-only current outgoing shift x state exposed by the component. |
| `CurrentPanelRect` | `Rect` | `not extracted` | Read-only current panel rect state exposed by the component. |
| `CurrentPresence` | `double` | `not extracted` | Read-only current presence state exposed by the component. |
| `HasActiveTimers` | `bool` | `not extracted` | Read-only has active timers state exposed by the component. |
| `IsAnimating` | `bool` | `not extracted` | Read-only is animating state exposed by the component. |
| `IsClosePending` | `bool` | `not extracted` | Read-only is close pending state exposed by the component. |
| `IsOpen` | `bool` | `not extracted` | Read-only is open state exposed by the component. |
| `IsOpenPending` | `bool` | `not extracted` | Read-only is open pending state exposed by the component. |
| `LeavingSectionIndex` | `int` | `not extracted` | Read-only leaving section index state exposed by the component. |
| `OpenIndex` | `int` | `not extracted` | Read-only open index state exposed by the component. |
| `TargetPanelRect` | `Rect` | `not extracted` | Read-only target panel rect state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `MegaMenuAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Accessible name for the navigation landmark (`aria-label`). |
| `Primary` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |

### `MegaMenuLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |

### `MegaMenuSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Accessible name for the navigation landmark (`aria-label`). |
| `Links` | `IReadOnlyList<MegaMenuLink>` | `—` | Collection data supplied by the consuming application. |
| `Columns` | `int` | `—` | Numeric value supplied by the consuming application. |
| `PanelWidth` | `double` | `—` | Numeric value supplied by the consuming application. |
| `FeaturedTitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `FeaturedDescription` | `string?` | `—` | Text data supplied by the consuming application. |
| `GroupHeading` | `string?` | `—` | Text data supplied by the consuming application. |
| `FeaturedCta` | `string?` | `—` | Text data supplied by the consuming application. |
| `FooterText` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Tabs](/arc/tabs): Pill and Line tab strips coordinating active triggers and tab panels.
- [Fluid tab control](/arc/fluid-tab-control): Fluid pill and underline tab strip with BlurSwap panels and keyboard navigation.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path trail with chevron separators and current-page emphasis.
- [Pagination](/arc/pagination): Smart page selector with ellipsis collapsing and prev/next navigation.

## Source

- `src/AwA.Arc.Pro/Navigation/MegaMenuMorph.cs`
- NuGet package: `AwAUI.Arc.Pro`
