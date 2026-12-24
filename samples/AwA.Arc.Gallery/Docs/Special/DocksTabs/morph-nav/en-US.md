---
title: "Morph nav"
summary: "A single-surface morphing website header where navigation sections, link panels, folded mobile menu, and 4-tier ranked inline search share one reshaping rounded bar, slimming down when scrolled."
---

<Demo name="MorphNav" />

## When to use

`MorphNav` heads a product or marketing site with a brand mark, three to five top-level sections, inline search, and a primary call to action inside one continuous pill surface (`56 px` tall, or `46 px` when `IsCompact` is true). Hovering or activating a section with `Links`, `Feature`, or `FeatureNode` stretches the same rounded surface downward into a multi-column link panel; moving to a neighboring section glides the bar highlight and crossfades the panel sideways within the single reshaping container. Opening search converts the bar itself into a search input with 4-tier ranked results (`SearchEntries`), and narrowing the viewport below `CollapseBelow` (`720 px`) folds the sections into a single Menu item.

- **Marketing and product site headers**: top navigation bars with grouped link panels and a featured story card (`MorphNavStory`).
- **Integrated header search**: quick site-wide filtering inside the nav surface instead of launching a separate modal dialog.
- **Scroll-reactive top bars**: toggle `IsCompact` on page scroll to slim the bar from `56 px` to `46 px` and tuck away `BrandName`.

## When not to use

- **In-page view switching**: use [Tabs](/arc/tabs) when views sit side by side inside the page body.
- **Top-level mobile/desktop app sections**: use [Liquid tab bar](/arc/liquid-tab-bar) for icon-led app destinations.
- **Action commands rather than destinations**: use [Dropdown menu](/arc/dropdown-menu) for executing commands.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<MorphNav BrandName="Arc Studio"
          ActionLabel="Get started"
          Current="product"
          Items="@(new MorphNavItem[]
          {
              new()
              {
                  Value = "product",
                  Label = "Product",
                  Links =
                  [
                      new() { Label = "Design Tokens", Description = "OKLCH palettes & motion curves", Icon = ArcIcons.Palette, Href = "/tokens" },
                      new() { Label = "Components", Description = "Accessible primitives & special controls", Icon = ArcIcons.LayoutGrid, Href = "/components" }
                  ],
                  Feature = new MorphNavStory { Title = "Arc Special v2", Description = "Fluid metaballs and glass optics.", Href = "/release-notes", SceneIndex = 1 }
              },
              new() { Value = "pricing", Label = "Pricing", Href = "/pricing" }
          })"
          SearchEntries="@(new MorphNavSearchEntry[]
          {
              new() { Label = "GlassCard", Group = "Glass", Description = "Frosted glass panel", Href = "/glass-card", Keywords = "frosted tilt sheen" }
          })" />
```

### C#

```csharp
using AwA.Arc.Special;

var nav = new MorphNav
{
    BrandName = "Lantern",
    ActionLabel = "Get started",
    Current = _currentSection,
    IsCompact = _scrolledPastHeader,
    OnNavigate = e =>
    {
        _currentSection = e.Section;
        Console.WriteLine($"Navigate to {e.Label} ({e.Href})");
    },
    OnActionInvoked = () => Console.WriteLine("Primary CTA clicked"),
};
```

### Navigation, search, compact scroll, and responsive collapse

- **Navigation & active section**: choosing any link, story card, search result, plain item, or brand mark fires `OnNavigate` with `MorphNavNavigateEvent` (`Label`, `Href`, `Section`, `Destination`); set `Current` to highlight the active section and expose `aria-current="page"`.
- **Inline 4-tier search**: whenever `SearchEntries` is non-empty, the search button transforms the bar into an input listing up to five suggestions while empty, then ranks up to six matches by label prefix, word start, substring, and description/group/keywords.
- **Compact & collapsed modes**: toggle `IsCompact` when scrolling down to shrink bar height from `56 px` to `46 px` and fold away `BrandName`; below `CollapseBelow` (`720 px`), sections fold automatically into one Menu panel (`IsCollapsed`). Imperative helpers `Open(value)`, `OpenMenu()`, `ClosePanel()`, `OpenSearch()`, and `CloseSearch()` are also available.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- One persistent surface morphs width, height, corner radius, and floating shadow elevation via `DrawingSurface` and `SetStyleOverride` with zero per-frame DOM rebuilds (`0.44 s` with `0.06` bounce on expand, `0.35 s` critically damped on collapse).
- Hovering a trigger waits `60 ms` before opening (eliminating accidental flickers), switches immediately between neighbors with directional sideways blur-slide crossfades, and lingers `180 ms` after pointer exit before closing.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`): **Full** drives all surface springs, directional face slides, highlight glides, and compact transitions; **Reduced** crossfades faces and snaps geometry; **Off** swaps immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Surface size & corners | Morph springs (`0.44 s` / `0.35 s`) | Jumps to target size | Jumps immediately |
| Panels & inline search | Directional slide + blur crossfade | Short opacity fade | Instant swap |
| Item highlight pill | Glides along the track | Jumps to item | Jumps to item |
| Compact mode (`IsCompact`) | Springs height & folds brand name | Jumps height, name fades | Jumps immediately |

## Accessibility and keyboard

- The root renders as `role="navigation"` named by `Label` (`"Primary navigation"` by default), marking the active route with `aria-current="page"`, panel triggers with `aria-expanded`, and open panels as labeled regions.
- Inline search exposes `role="listbox"` / `role="option"` with `aria-selected` and announces result counts (`SuggestedLabel`, `SingleResultLabel`, `ResultsFormat`, `NoResultsFormat`) in a polite live region (`aria-live="polite"`).
- Outside clicks (`CloseOnOutsideClick`) and focus leaving the nav dismiss open panels and search cleanly.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Steps across nav triggers (wrapping at ends) and switches open panels automatically. |
| `Home` / `End` | Jumps to the first or last nav item. |
| `ArrowDown` / `Enter` / `Space` (on panel trigger) | Opens the item's panel and moves focus to its first link. |
| `ArrowUp` / `ArrowDown` (inside panel or search) | Steps through panel links or search results (`ArrowUp` from top link returns to the trigger). |
| `Enter` (in search) | Navigates to the currently highlighted search result. |
| `Escape` | Closes the open panel or inline search and restores focus to the trigger. |

## Responsive behavior

- The root reserves only the top bar height (`56 px`, or `46 px` compact) in flow so expanding panels float cleanly over page content without pushing the page down.
- Panels cap at `700 px` wide and inline search caps at `544 px` (both bounded to `containerWidth - 16 px`). Below `CollapseBelow` (`720 px`), sections consolidate into one grouped Menu trigger with brand mark only; below `420 px`, panels render single-column without link icons.

## API reference

Public properties, callbacks, and methods on `MorphNav`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MorphNavItem>?` | `null` | Top-level navigation items; defaults to a 3-item sample set when null or empty. |
| `SearchEntries` | `IReadOnlyList<MorphNavSearchEntry>?` | `null` | Searchable entries for inline search; an empty list hides the search button. |
| `BrandName` | `string?` | `"Arc Studio"` | Brand title shown on the leading brand button. |
| `BrandMark` | `Node?` | `null` | Custom brand mark node rendered beside `BrandName`. |
| `BrandHref` | `string?` | `"/"` | Destination URL passed to `OnNavigate` when clicking the brand button. |
| `ActionLabel` | `string?` | `"Get started"` | Label for the trailing call-to-action pill button; null or empty hides it. |
| `ActionIcon` | `SvgDocument?` | `null` | Optional icon displayed on the trailing call-to-action button. |
| `Current` | `string?` | `null` | `Value` of the currently active route section (`aria-current="page"`). |
| `IsCompact` | `bool` | `false` | Slims bar height from `56 px` to `46 px` and folds away `BrandName`. |
| `CollapseBelow` | `double` | `720` | Container width threshold in logical pixels below which sections fold into `MenuLabel`. |
| `ViewportWidth` | `double?` | `null` | Optional explicit width override used for responsive collapse breakpoints and previews. |
| `Label` | `string` | `"Primary navigation"` | Accessible landmark name for the navigation bar. |
| `SearchPlaceholder` | `string` | `"Search components, tokens, guides..."` | Placeholder shown in the inline search input. |
| `SearchLabel` | `string` | `"Search"` | Accessible label for the search icon button. |
| `CloseSearchLabel` | `string` | `"Close search"` | Accessible label for the button that closes inline search. |
| `SearchResultsLabel` | `string` | `"Search results"` | Accessible name of the search results listbox. |
| `MenuLabel` | `string` | `"Menu"` | Trigger label shown when collapsed below `CollapseBelow`. |
| `SuggestedLabel` | `string` | `"Suggested"` | Header shown above search suggestions when the query is empty. |
| `SingleResultLabel` | `string` | `"1 result"` | Status text announced when exactly one search result matches. |
| `ResultsFormat` | `string` | `"{0} results"` | Format string announced for multiple search matches. |
| `NoResultsFormat` | `string` | `"No results for “{0}”"` | Format string shown when a search query returns no matches. |
| `ReduceTransparency` | `bool` | `false` | Disables backdrop translucency in favor of solid raised surface fills. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the nav closes an open panel or search view. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnNavigate` | `Action<MorphNavNavigateEvent>?` | `null` | Invoked when any link, section, story card, search result, or brand button is activated. |
| `OnActionInvoked` | `Action?` | `null` | Invoked when the trailing primary call-to-action button is clicked. |
| `OnReady` | `Action<MorphNav>?` | `null` | Invoked on mount with the component instance. |
| `OpenValue` | `string?` | `—` | Read-only `Value` of the currently open section panel (`null` if closed or showing folded menu). |
| `IsSearchOpen` | `bool` | `—` | Read-only flag indicating whether inline search is currently open. |
| `IsCollapsed` | `bool` | `—` | Read-only flag indicating whether the bar is currently folded into the Menu item. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MorphNavItem` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | Unique section key matched against `Current` and `Open(string)`. |
| `Label` | `string` | `""` | Section label shown on the navigation bar trigger. |
| `Href` | `string?` | `null` | Navigation URL used when the item has no dropdown panel. |
| `Links` | `IReadOnlyList<MorphNavLink>` | `[]` | Destination links rendered inside the item's dropdown panel. |
| `Columns` | `int` | `0` | Panel link columns (`1` or `2`; `0` auto-selects `2` columns for more than 3 links). |
| `Feature` | `MorphNavStory?` | `null` | Optional featured story card rendered beside the links. |
| `FeatureNode` | `Node?` | `null` | Optional custom AwAUI node rendered beside the links when `Feature` is null. |
| `FooterText` | `string?` | `null` | Optional secondary footer text displayed beneath a hairline divider. |
| `FooterLink` | `MorphNavLink?` | `null` | Optional footer link with arrow icon beneath a hairline divider. |
| `FooterNode` | `Node?` | `null` | Optional custom AwAUI footer node beneath a hairline divider. |
| `HasPanel` | `bool` | `—` | Computed flag indicating whether the item opens a panel (`Links`, `Feature`, or `FeatureNode` present). |

### `MorphNavLink` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `""` | Primary link title inside the panel or footer. |
| `Description` | `string?` | `null` | Optional explanatory subtitle beneath `Label`. |
| `Icon` | `SvgDocument?` | `null` | Optional vector icon displayed beside the link. |
| `Href` | `string?` | `null` | Target route URL passed to `MorphNavNavigateEvent`. |

### `MorphNavStory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `""` | Headline shown on the featured story card. |
| `Description` | `string?` | `null` | Supporting caption beneath `Title`. |
| `Href` | `string?` | `null` | Target route URL when clicking the story card. |
| `AccentColor` | `Color?` | `null` | Optional accent tint for the story card preview. |
| `Image` | `Bitmap?` | `null` | Optional 16:10 artwork bitmap rendered at the top of the card. |
| `SceneIndex` | `int?` | `null` | Optional procedural landscape scene index (`0..11`) used when `Image` is null. |

### `MorphNavSearchEntry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `""` | Primary entry title indexed by inline search. |
| `Description` | `string?` | `null` | Optional descriptive subtitle matched during search ranking. |
| `Group` | `string?` | `null` | Category badge displayed at the trailing edge of each search result. |
| `Icon` | `SvgDocument?` | `null` | Optional vector icon rendered beside the search result. |
| `Href` | `string?` | `null` | Target route URL passed to `MorphNavNavigateEvent`. |
| `Keywords` | `string?` | `null` | Extra hidden search keywords matched in tier-4 ranking. |

### `MorphNavNavigateEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display label of the activated destination. |
| `Href` | `string?` | `—` | Target URL of the activated destination. |
| `Section` | `string?` | `—` | Parent section `Value`, if applicable. |
| `Destination` | `object?` | `—` | Underlying object (`MorphNavItem`, `MorphNavLink`, `MorphNavStory`, `MorphNavSearchEntry`), or `null` for brand. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full surface morph springs, hover-intent transitions, blur crossfades, and gliding highlight. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial travel, blur, or spring overshoot. |
| `Off` | `2` | Snaps immediately between panels, search, and compact states. |

## Related

- [Liquid tab bar](/arc/liquid-tab-bar): Icon-led bottom or top section switcher for applications.
- [Tabs](/arc/tabs): In-page tabbed views with content panels.
- [Dropdown menu](/arc/dropdown-menu): Command and action menu triggered by a single button.
- [Site header](/arc/site-header): Full-width marketing header block.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MorphNav.cs`
- NuGet package: `AwAUI.Arc.Special`
