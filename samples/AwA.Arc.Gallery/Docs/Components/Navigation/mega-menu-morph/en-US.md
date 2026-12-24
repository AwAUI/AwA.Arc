---
title: "Mega menu morph"
summary: "Top navigation bar with a gliding highlight pill and one shared floating viewport that spring-morphs across sections."
---

<Demo name="Preview" />

## When to use

`MegaMenuMorph` is the top navigation bar for marketing sites and multi-product applications with grouped destinations. Instead of closing one dropdown and opening another, every top-level section shares a single floating surface: as the pointer or keyboard focus moves from one trigger to its neighbor, the floating panel springs smoothly to the target section's width, height, caret position, and horizontal offset while outgoing and incoming link grids crossfade-slide in the direction of travel.

- **Site headers with grouped destinations**: organize Products, Solutions, Developers, and Company menus with multi-column link cards, icons, badges, featured announcements, and status footers.
- **Panels of asymmetric sizes**: move seamlessly between a narrow `340 px` list, a `660 px` two-column grid with a featured card, and a `480 px` documentation panel without jarring pop-in.
- **Mixed dropdown sections and plain links**: pair expandable `Sections` alongside direct top-level `PlainLinks` (such as `Pricing`) and trailing `Actions` (`Sign in`, `Start now`).
- **Standalone pill navigation bars**: omit `BrandName` and `Actions` to render a compact centered pill trigger bar.

## When not to use

- **In-app sidebar or workspace navigation**: use [Sidebar](/arc/sidebar) or [Tabs](/arc/tabs); hover-triggered dropdowns slow down repeated in-app workflows.
- **A compact menu of actions under one button**: use [Dropdown menu](/arc/dropdown-menu).
- **Multi-level nested trees**: mega menus show one grouped panel per top-level section; use [Tree view](/arc/tree-view) for deep hierarchies.
- **Mobile-first touch screens**: use [Mobile shell](/arc/mobile-shell) or [Drawer](/arc/drawer) for narrow touch viewports where hover is unavailable.

## Usage

Install `AwAUI.Arc.Pro` and register Arc theme tokens and Pro controls once during application startup:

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
               Actions="@_actions"
               OnLinkSelect="link => Navigate(link.Title)" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Pro;

var nav = new MegaMenuMorph
{
    BrandName = "Tally",
    CurrentSectionId = "products",
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    Actions = [new("Sign in"), new("Start now", Primary: true)],
    OnLinkSelect = link => Navigate(link.Title),
    OnNavigate = dest => HandleNavigation(dest),
};
```

### Anatomy

1. **Header bar**: optional leading `BrandName` mark, horizontal trigger pill bar (`Sections` + `PlainLinks`), and optional trailing `Actions` buttons.
2. **Gliding highlight pill**: a subtle pill that tracks the hovered, focused, or active trigger via `ArcMotionPresets.Snappy`.
3. **Trigger & chevron**: each `MegaMenuSection` trigger rotates its chevron smoothly when open; `CurrentSectionId` highlights the active page section with full foreground text and a bottom accent indicator.
4. **Shared floating viewport & caret**: one floating raised surface clamped within `MaxPanelWidth` (`760 px` default) and viewport edges, anchored beneath its trigger by a spring-tracking caret.
5. **Section content**: multi-column `MegaMenuLink` cards (`Icon`, `Title`, `Description`, optional `Badge`), optional `GroupHeading`, featured announcement panel (`FeaturedTitle`, `FeaturedDescription`, `FeaturedCta`), and optional `FooterText` status bar.

### Timing and hover intent

`OpenDelay` (`80 ms` default) prevents brief pointer sweeps across the bar from flashing a closed panel open, while switching between sections once a panel is open is instantaneous. `CloseDelay` (`220 ms` default) provides a grace period when moving diagonally from the trigger bar into the floating viewport; enable `ShowSafeArea = true` to surface a subtle protection indicator while active.

## Examples

### Standalone pill bar

Without `BrandName` or `Actions`, `MegaMenuMorph` renders a compact pill trigger bar. Sweeping across `Product` (`300 px`), `Teams` (`620 px` with featured card), and `Resources` (`460 px` with status footer) demonstrates asymmetric spring morphing and viewport edge clamping.

<Demo name="Standalone pill bar" />

```csharp
new MegaMenuMorph
{
    Label = "Workspace",
    Sections = standaloneSections,
    PlainLinks = ["Pricing"],
    OnLinkSelect = link => Navigate(link.Title),
};
```

### Click-only & keyboard navigation

Set `OpensOnHover = false` for explicit click, tap, or keyboard activation. Hovering still glides the pill highlight, while panels open on click or keyboard input. Use `ArrowLeft` / `ArrowRight` / `Home` / `End` to move across triggers (carrying an open panel along), `ArrowDown` to enter the panel, `ArrowUp` / `ArrowDown` / `Tab` to walk links, and `Escape` to close and return focus.

<Demo name="Click-only & keyboard navigation" />

```csharp
new MegaMenuMorph
{
    BrandName = "Tally",
    OpensOnHover = false,
    Sections = tallySections,
    PlainLinks = ["Pricing"],
    OnLinkSelect = link => Navigate(link.Title),
};
```

## Motion

- **Zero-rebuild 60 fps animation engine**: all continuous springs and tweens run inside `MegaMenuMorphAnimator` and write directly to retained element refs via `SetStyleOverrides` (`BuildCount` stays constant during animation frames).
- **Panel & caret morphing**: hovering a trigger glides the highlight pill on `ArcMotionPresets.Snappy`, opens after `OpenDelay`, morphs `(X, Width, Height)` and the caret on `SpringSpec.FromVisual(0.38, 0)` between neighbors, and crossfade-slides leaving and entering pages `36 px` along the travel direction.
- Honors `ArcThemeManager.MotionLevel` (and optional per-instance `MotionLevel`): **Full** plays full spring physics and directional slides, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic landmarks & states**: the root navigation landmark is named by `Label` (default `"Main"`), expandable triggers expose `aria-expanded` and `aria-haspopup`, active sections expose `aria-current`, and the open panel exposes `role="region"` with `aria-label`.
- **Keyboard focus**: keyboard focus moves through triggers and links cleanly; `Escape` closes the open panel and returns focus to its owning trigger.
- **Icon-only controls**: provide a descriptive `aria-label` via `Rest` or `Label` whenever custom navigation landmarks appear alongside other nav regions.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across header triggers, panel links, plain links, and trailing actions. |
| `ArrowLeft` / `ArrowRight` | Moves focus to the previous or next header trigger; if a panel is open, morphs it to the newly focused section. |
| `Home` / `End` | Jumps focus to the first or last header trigger. |
| `Enter` / `Space` | Toggles the focused section panel or activates the focused link/action. |
| `ArrowDown` | Opens the focused section panel and moves focus into its first link, or steps down inside an open panel. |
| `ArrowUp` | Moves focus to the previous link inside an open panel. |
| `Escape` | Closes the open panel and returns focus to its trigger. |

## API reference

Public properties, methods, and callbacks on `MegaMenuMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `BrandName` | `string?` | `null` | Optional brand mark and wordmark rendered at the leading edge of the bar. |
| `Sections` | `IReadOnlyList<MegaMenuSection>` | `[]` | Top-level sections with column count, target panel width, optional featured card, group heading, and footer band. |
| `PlainLinks` | `IReadOnlyList<string>?` | `null` | Top-level plain link labels without a dropdown panel (e.g. `"Pricing"`). |
| `Actions` | `IReadOnlyList<MegaMenuAction>?` | `null` | Trailing header action buttons (e.g. `"Sign in"`, `"Start now"`). |
| `CurrentSectionId` | `string?` | `null` | Marks the active section with full foreground text and a bottom accent indicator. |
| `OpenDelay` | `TimeSpan` | `80 ms` | Hover-intent delay before opening from closed; switches between open panels are instant. |
| `CloseDelay` | `TimeSpan` | `220 ms` | Grace delay before closing after the pointer leaves both bar and panel. |
| `MaxPanelWidth` | `double` | `760` | Upper clamp for floating panel width in pixels. |
| `OpensOnHover` | `bool` | `true` | When `false`, hover only glides the highlight pill and panels open on click or keyboard. |
| `Label` | `string` | `"Main"` | Accessible `aria-label` for the navigation landmark. |
| `DefaultOpenIndex` | `int?` | `null` | Optional section index to open immediately on initial mount. |
| `ShowSafeArea` | `bool` | `false` | Displays a badge when diagonal hover-intent protection is active. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-control motion override (`Full`, `Reduced`, or `Off`). |
| `OnLinkSelect` | `Action<MegaMenuLink>?` | `null` | Invoked when a link inside an open panel is clicked or activated. |
| `OnNavigate` | `Action<string>?` | `null` | Invoked with the destination label for links, featured cards, plain links, brand, or actions. |
| `OnReady` | `Action<MegaMenuMorph>?` | `null` | Optional callback invoked after mount with this component instance. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes applied to the root navigation container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `OpenIndex` | `int` | `-1` | Read-only currently open section index, or `-1` when closed. |
| `IsOpen` | `bool` | `false` | Read-only boolean indicating whether a section panel is currently open. |
| `BuildCount` | `int` | `0` | Read-only total number of `Build()` executions (remains unchanged during 60 fps spring frames). |
| `IsAnimating` | `bool` | `false` | Read-only indicator of active spring or tween motion. |
| `HasActiveTimers` | `bool` | `false` | Read-only indicator of any active open/close intent or animation loop timer. |
| `IsOpenPending` | `bool` | `false` | Read-only indicator of a pending `OpenDelay` timer. |
| `IsClosePending` | `bool` | `false` | Read-only indicator of a pending `CloseDelay` timer. |
| `CurrentPanelRect` | `Rect` | `Rect` | Read-only animated floating panel rectangle in menu coordinates. |
| `TargetPanelRect` | `Rect` | `Rect` | Read-only target floating panel rectangle once the active spring settles. |
| `CurrentCaretX` | `double` | `0` | Read-only animated caret X anchor in menu coordinates. |
| `CurrentPresence` | `double` | `0` | Read-only animated panel presence (`0..1`). |
| `CurrentHighlightRect` | `Rect` | `Rect` | Read-only animated trigger highlight pill rectangle in trigger-bar coordinates. |
| `CurrentHighlightOpacity` | `double` | `0` | Read-only animated trigger highlight pill opacity (`0..1`). |
| `LeavingSectionIndex` | `int` | `-1` | Read-only index of the outgoing section during a swap, or `-1` when idle. |
| `CurrentIncomingShiftX` | `double` | `0` | Read-only horizontal slide offset in pixels of the incoming page. |
| `CurrentOutgoingShiftX` | `double` | `0` | Read-only horizontal slide offset in pixels of the outgoing page. |
| `CurrentIncomingOpacity` | `double` | `0` | Read-only opacity (`0..1`) of the incoming page. |
| `CurrentOutgoingOpacity` | `double` | `0` | Read-only opacity (`0..1`) of the outgoing page. |

Imperative methods: `Open(int index, bool focusPanel = false)` opens a section panel programmatically; `Close()` closes any active panel.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, directional slide transitions, and caret/panel morphing. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial scale or slide springs. |
| `Off` | `2` | No motion: panel, highlight pill, and content switch immediately without animation. |

### `MegaMenuAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Visible button label rendered in the trailing header action group. |
| `Primary` | `bool` | `false` | Renders the action as a primary accent pill button when `true`. |
| `OnClick` | `Action?` | `null` | Callback invoked when the header action button is activated. |

### `MegaMenuLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Primary link heading displayed inside the section card. |
| `Description` | `string` | `—` | Concise 1-line summary describing the destination. |
| `Icon` | `SvgDocument?` | `null` | Optional icon displayed in the link's leading tile. |
| `Badge` | `string?` | `null` | Optional status badge rendered beside the link title (e.g. `"New"`). |
| `OnClick` | `Action?` | `null` | Callback invoked when this link card is activated. |

### `MegaMenuSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable section identifier matched against `CurrentSectionId`. |
| `Label` | `string` | `—` | Top-level trigger label displayed in the header bar. |
| `Links` | `IReadOnlyList<MegaMenuLink>` | `—` | Navigation link cards displayed inside this section's panel. |
| `Columns` | `int` | `2` | Number of grid columns used to arrange `Links` inside the panel. |
| `PanelWidth` | `double` | `520` | Target floating panel width in pixels (clamped by `MaxPanelWidth` and viewport bounds). |
| `FeaturedTitle` | `string?` | `null` | Optional title for the section's highlighted featured card. |
| `FeaturedDescription` | `string?` | `null` | Optional description text inside the featured card. |
| `GroupHeading` | `string?` | `null` | Optional heading rendered above the link grid inside the panel. |
| `FeaturedCta` | `string?` | `null` | Optional call-to-action label on the featured card. |
| `FooterText` | `string?` | `null` | Optional status or summary caption rendered along the bottom band of the panel. |

## Related

- [Site header](/arc/site-header): Complete marketing header block combining logo, navigation, and actions.
- [Dropdown menu](/arc/dropdown-menu): Compact floating action menu anchored to a single trigger button.
- [Tabs](/arc/tabs): Pill and Line tab strips coordinating peer views inside a page.
- [Drawer](/arc/drawer): Slide-over navigation panel suited to compact or mobile viewports.

## Source

- `src/AwA.Arc.Pro/Navigation/MegaMenuMorph.cs`
- NuGet package: `AwAUI.Arc.Pro`
