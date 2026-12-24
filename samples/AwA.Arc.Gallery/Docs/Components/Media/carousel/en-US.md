---
title: "Carousel"
summary: "Slide deck viewport with spring-driven horizontal track, pointer drag-to-swipe, circular prev/next arrows, keyboard navigation, and morphing dot indicators."
---

<Demo name="Slides" />

## When to use

`Carousel` displays a short, ordered row of peer slides inside a clipped viewport, letting users browse one slide at a time by dragging, clicking floating arrows, pressing indicator pills, or stepping with keyboard arrow keys. Behind the scenes it drives a continuous horizontal spring track (`ArcSpring.Smooth`) with zero-rebuild `translate3d` updates and `RubberBand` overscroll at the edges.

- **Featured product collections or room galleries**: showcase three to six seasonal collections, hotel suites, or showcase cards so visitors swipe through peers without scrolling a long page.
- **Release highlights and onboarding tips**: walk users through key product capabilities step by step while letting them move at their own pace.
- **Customer quotes and case study decks**: present concise cards with consistent framing where each slide stands alone.
- **Compact visual card switchers**: hide the floating chevrons (`ShowArrows="false"`) for tight cards that rely on swipe gestures, keyboard arrows, and dot indicators.

## When not to use

- **Sequential keep-or-pass card triage**: use [Card stack](/arc/card-stack) when each card requires a swipe decision rather than passive browsing.
- **Before-and-after comparison of two aligned visuals**: use [Image compare](/arc/image-compare) to overlay both states under a draggable split handle.
- **Long multi-column records people scan or sort**: use [Table](/arc/table) so readers can compare fields across rows simultaneously.
- **Switchable sections with distinct content**: use [Tabs](/arc/tabs) when panels represent named destinations rather than peer slides.
- **Critical announcements or terms that must remain visible**: use [Alert](/arc/alert), [Announcement bar](/arc/announcement-bar), or [Accordion](/arc/accordion).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and extra controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Pass a `NodeList` of peer slide elements to `Slides`, and optionally bind `CurrentIndex` and `CurrentIndexChanged` for controlled navigation:

```xml
@using AwA.Arc

<Carousel ShowArrows="true"
          ShowDots="true"
          CurrentIndex="@_index.Value"
          CurrentIndexChanged="@(i => _index.Value = i)"
          Slides="@_slides" />

@code {
    readonly State<int> _index = new(0);
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwAUI.UI;

var carousel = new Carousel
{
    ShowArrows = true,
    ShowDots = true,
    DefaultIndex = 0,
    Slides =
    [
        SlideCard("OKLCH Color Engine", "Perceptually uniform accent ramps."),
        SlideCard("Harmonic Springs", "Physical motion curves that settle naturally."),
        SlideCard("Corner System", "Switch between Default, Half, and Square radii."),
    ],
    CurrentIndexChanged = idx => Console.WriteLine($"Active slide: {idx}"),
};
```

## Examples

### Dot-only slide switcher

Set `ShowArrows="false"` for a cleaner card deck navigated via pointer drag, dot pills, or keyboard arrow keys.

<Demo name="Dot-only slide switcher" />

```xml
@using AwA.Arc

<Carousel ShowArrows="false" ShowDots="true" Slides="@_slides" />
```

## Anatomy and states

1. **Viewport (`arc-carousel-viewport`)**: overflow-hidden rounded panel (`rounded-panel`, `border-border`, `bg-surface`, `shadow-resting`) that captures pointer drags once horizontal travel exceeds `5 px`.
2. **Spring track (`arc-carousel-track`)**: horizontal flex row of full-width slide hosts translated via imperative `translate3d(...)` style overrides so dragging and spring settling incur zero component rebuilds.
3. **Previous and next arrows**: circular floating chevron buttons rendered when `ShowArrows` is `true` and `Slides` contains more than one item; clicking wraps circularly across the ends.
4. **Dot indicator bar (`arc-carousel-dots`)**: centered row of interactive pill buttons beneath the viewport; the active dot expands from `8 px` (`w-2`) to `24 px` (`w-6`) in `bg-control-on`.

Keep each slide self-contained and focusable without nested horizontal scroll areas so `ArrowLeft`/`ArrowRight` navigation and drag gestures remain predictable.

### Composition and shell properties

`Carousel` supports `Class` (merged onto the root container via `ArcParts.Style`) and `Rest` (forwarded as unmatched attributes onto the root element). Inactive slides automatically receive `aria-hidden="true"` and `data-active="false"`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- **Continuous spring glides**: slide transitions animate the horizontal track using `ArcSpring.Smooth` and preserve pointer release velocity on flicks (`> 320 px/s` or `> 22%` viewport displacement).
- **Edge overscroll**: dragging past the first or last slide applies `RubberBand.Apply` resistance before snapping back on release.
- **Reduced and Off motion**: `Carousel` inspects `ArcThemeManager.MotionLevel`; under `Reduced` or `Off`, `_trackX.Jump(targetX)` snaps the track directly without spring animation while dot pills still reflect the active slide.

## Accessibility and keyboard

- **ARIA attributes**: floating arrow buttons expose `aria-label="Previous slide"` and `aria-label="Next slide"`; indicator buttons expose `aria-label="Go to slide N"` and `aria-current="true"` / `"false"`; off-screen slides receive `aria-hidden="true"`.
- **Keyboard focus**: the root container carries `TabIndex="0"` and visible focus rings (`focus-visible:ring-2 focus-visible:ring-focus-ring`) on arrow and dot buttons.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` | Advances backward to the previous slide (wraps from the first slide to the last). |
| `ArrowRight` | Advances forward to the next slide (wraps from the last slide to the first). |
| `Tab` / `Shift+Tab` | Moves keyboard focus between the carousel root, arrow buttons, and dot indicators. |
| `Enter` / `Space` | Activates the focused arrow or dot button. |

## Responsive and performance notes

- **Zero-rebuild dragging**: imperative `SetStyleOverride("transform", "translate3d(...)")` moves the track during pointer drags and spring frames without triggering `Build()`.
- **Fluid container sizing**: `Carousel` measures `_viewportRef.Current.BoundingRect.Width` on mount and layout changes, keeping slide alignment intact as its container resizes.

## API reference

Public properties and callbacks on `Carousel`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentIndex` | `int?` | `null` | Controlled active slide index. Leave `null` for uncontrolled internal state. |
| `DefaultIndex` | `int` | `0` | Initial zero-based slide index when `CurrentIndex` is `null`. |
| `ShowArrows` | `bool` | `true` | Displays floating circular previous and next chevron controls when more than one slide exists. |
| `ShowDots` | `bool` | `true` | Displays morphing pill progress indicators beneath the viewport when more than one slide exists. |
| `Slides` | `NodeList?` | `null` | Collection of slide `Node` elements rendered one per viewport width. |
| `CurrentIndexChanged` | `Action<int>?` | `null` | Callback invoked with the new slide index whenever navigation occurs. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Card stack](/arc/card-stack): Swipeable decision deck for triaging cards one by one.
- [Cover flow](/arc/cover-flow): Perspective 3D album carousel with mirrored floor reflections.
- [Image compare](/arc/image-compare): Interactive draggable before/after split comparison frame.
- [Page viewer](/arc/page-viewer): Multi-page document viewer with zoom, pagination, and continuous or spread layouts.
- [Tabs](/arc/tabs): Switch between distinct content panels with labeled tabs.

## Source

- `src/AwA.Arc.Extras/Media/Carousel.cs`
- NuGet package: `AwAUI.Arc`
