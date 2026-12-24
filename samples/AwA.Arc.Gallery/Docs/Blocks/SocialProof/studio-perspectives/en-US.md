---
title: "Studio perspectives"
summary: "A testimonial stage that shows one large quote at a time with the person and their company, moving on by itself with a blur-and-rise change, progress bars, arrows and a pause button."
---

<Demo name="Studio perspectives" />

## When to use

`StudioPerspectives` is an editorial testimonial stage that gives one customer quote full horizontal prominence at a time, paired with a read-only `Rating`, author `Avatar`, name, role, and company attribution. A header toolbar provides `Pause` / `Play` auto-advance controls (advancing every 5 seconds when active) alongside Previous and Next arrow buttons, while clickable progress indicator pills below the quote let readers jump directly to any testimonial and trigger polite screen-reader announcements.

- **Marketing landing pages**: highlight high-conviction customer quotes between product feature showcases and pricing tiers.
- **Enterprise case study pages**: cycle cleanly through executive perspectives with star ratings and attribution without building a cluttered multi-card wall.
- **Release and announcement hubs**: feature feedback from early adopters and design partners.

## When not to use

- **Dense multi-review grids**: when visitors need to scan many short reviews simultaneously, use a card grid built with [Card](/arc/card).
- **Interactive brand logo walls**: use [Logo field](/arc/logo-field) when brand marks are the primary navigation entry into customer stories.
- **Internal team bios**: use [Team showcase](/arc/team-showcase) for showcasing your own organization's members.

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<StudioPerspectives />
```

### C#

```csharp
using AwA.Arc.Blocks;

var perspectives = new StudioPerspectives
{
    Quotes =
    [
        new(
            Quote: "Standardizing our multi-platform studio on AwA.Arc cut cold startup time and kept dark mode effortless.",
            Author: "Amara Lindqvist",
            Role: "Creative Director",
            Company: "Fieldnote Studio",
            RatingStars: 5),
        new(
            Quote: "Every interactive block shipped with keyboard navigation and semantic tokens ready for production.",
            Author: "Diego Ferraz",
            Role: "Lead Engineer",
            Company: "Harbor and Pine",
            RatingStars: 5),
    ],
};
```

### Anatomy and states

1. **Header bar**: Uses `BlockParts.HeaderBar` with `ArcIcons.Quote`, `"Studio perspectives"`, `"Voices from teams shipping with AwA.Arc"`, and a right-aligned control group containing a `Pause` / `Play` `Button` and Previous (`ArcIcons.ChevronLeft`) / Next (`ArcIcons.ChevronRight`) buttons.
2. **Stage header**: Displays a large accent quote glyph (`ArcIcons.Quote`) on the left and a read-only `Rating` (`ControlSize.Small`) displaying `RatingStars` on the right.
3. **Quote body**: Renders the active `Quote` in large semibold editorial typography (`text-xl sm:text-2xl`).
4. **Attribution & indicators footer**: Displays the author's `Avatar` (`ControlSize.Medium`), bold `Author` name, and `"{Role} · {Company}"` on the left, paired with clickable pill indicators (`w-10 bg-accent` for active, `w-5 bg-border-strong` for inactive) on the right.
5. **Announcer**: Includes a `BlockAnnouncer` that announces manual navigation (`"Showing testimonial X of Y"` or `"Testimonial X of Y"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- **5-second auto-advance timer**: When `Play` is active (`_autoPlay = true`), `Root.Clock.Schedule` advances cleanly to the next quote every 5 seconds and cleans up on unmount (`StopTimer`).
- **Indicator pill transitions**: Active progress pills expand smoothly from `w-5` to `w-10` via `transition-all`.
- Auto-play can be paused at any time via the header `Pause` button, and interactive controls inherit `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, or **Off**).

## Accessibility and keyboard

- **Indicator labels**: Each progress pill button sets `type="button"` and `aria-label="Testimonial N"` so screen readers identify each slide index clearly.
- **Polite live announcements**: Selecting an indicator pill or clicking Previous / Next updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) without interrupting users during automatic timer advances.
- **Keyboard access**: `Tab` moves across `Pause` / `Play`, Previous, Next, and each testimonial indicator pill; `Enter` or `Space` activates the focused control.
- Note that the Previous and Next arrow buttons contain icon glyphs without visible text—ensure surrounding context or `Rest` landmarks remain clear.

## Responsive behavior

- Quote font size scales from `text-xl` on small screens up to `text-2xl` on `sm` and wider viewports, with padding stepping from `p-6` to `sm:p-8`.
- The attribution row and progress indicator pills wrap cleanly (`flex-wrap`) when horizontal width narrows.

## API reference

Public properties on `StudioPerspectives` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Quotes` | `IReadOnlyList<StudioTestimonial>?` | `null` | Testimonials rotated on the stage; defaults to 3 built-in customer quotes when `null` or empty. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `StudioTestimonial` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Quote` | `string` | `—` | Primary customer testimonial text displayed prominently on the stage. |
| `Author` | `string` | `—` | Full name of the quoted person (also used to generate `Avatar` initials). |
| `Role` | `string` | `—` | Job title or role shown alongside `Company` beneath the author's name. |
| `Company` | `string` | `—` | Organization name formatted as `"{Role} · {Company}"`. |
| `RatingStars` | `int` | `5` | Star rating value (`1`–`5`) displayed by the read-only `Rating` component. |

## Related

- [Logo marquee](/arc/logo-marquee): Continuously scrolling horizontal row of customer wordmarks.
- [Logo field](/arc/logo-field): Interactive customer logo wall with case study cards.
- [Stats band](/arc/stats-band): Headline `AnimatedCounter` metrics paired with mini `Sparkline` charts.
- [Team showcase](/arc/team-showcase): Directory grid for internal team members.
- [Carousel](/arc/carousel): General-purpose slide carousel for arbitrary content.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/SocialProof/StudioPerspectives.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
