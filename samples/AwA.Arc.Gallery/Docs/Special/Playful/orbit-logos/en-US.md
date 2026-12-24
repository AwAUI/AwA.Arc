---
title: "Orbit logos"
summary: "Concentric rotating brand emblem rings with an interactive detail card that morphs from the selected logo."
---

<Demo name="OrbitLogos" />

## When to use

`OrbitLogos` presents your product's integration ecosystem as emblems orbiting on two counter-rotating rings around your center hub mark. The rings turn slowly in opposite directions (64 s inner clockwise, 88 s outer counter-clockwise) and ease smoothly to a stop whenever the pointer or keyboard focus enters, a category chip is picked, or a logo is opened. Selecting a logo parks it at the anchor beside the detail panel, draws an accent tether connector from the center, and expands an interactive card with description, connection status, documentation link, and async `ConnectHandler` workflow.

- **Ecosystem and integrations hero sections**: showcase breadth visually while letting visitors inspect individual tools up close.
- **In-app integration directories**: filter integrations by category with the gliding pill bar, inspect details, and trigger live connection flows in one place.
- **Launch and partner pages**: communicate everything your product connects with at a single glance.

## When not to use

- **Static social-proof logo rows**: when visitors will not open individual marks, a quiet static grid or [Logo marquee](/arc/logo-marquee) communicates with less visual motion.
- **Large searchable catalogs**: two concentric rings crowd beyond roughly two dozen logos, and users expect text filtering for big lists; use [Table](/arc/table) or [Filter toolbar](/arc/filter-toolbar) with [Search box](/arc/search-box).
- **Ordered or comparison-heavy lists**: because the rings rotate continuously, nothing keeps a fixed spatial index; use [Card](/arc/card) or [Hover card](/arc/hover-card) instead.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<OrbitLogos Label="Integrations"
            DefaultSelected="vercel"
            Logos="@_logos"
            ConnectHandler="@HandleConnectAsync" />
```

### C#

```csharp
using AwA.Arc.Special;

var orbit = new OrbitLogos
{
    Label = "Integrations",
    DefaultSelected = "vercel",
    Speed = 1.0,
    Logos =
    [
        new OrbitLogo(
            Id: "vercel",
            Name: "Vercel",
            Monogram: "V",
            Category: "Dev",
            Description: "Comments preview links on pull requests.",
            Connected: true,
            Ring: 0,
            IconPath: "m12 1.608 12 20.784H0Z"),
        new OrbitLogo(
            Id: "slack",
            Name: "Slack",
            Monogram: "S",
            Category: "Comms",
            Description: "Posts deploy alerts to your channels.",
            Connected: false,
            Ring: 1,
            Href: "https://example.com/docs/slack"),
    ],
    ConnectHandler = async logo => await integrationsApi.ConnectAsync(logo.Key),
};
```

### Anatomy and marks

1. **Center hub disc**: displays the default 4-point accent sparkle mark unless `Center` (`Node?`) or a custom `CenterLabel` is provided.
2. **Dual concentric rings**: rendered on a retained `DrawingSurface` with `RingColor` (defaults to `--arc-border-subtle`). Each `OrbitLogo` accepts `IconSvg` (`SvgDocument`), 24×24 SVG `IconPath` data, or falls back to `Monogram`. Monochrome path marks follow `--arc-foreground`, while setting `Color` paints a brand medallion tint.
3. **Category filter bar**: automatically appears when `Logos` includes non-empty `Category` values, led by `AllLabel` (`"All"`). Clicking a chip rotates matching logos toward the detail panel, dims non-matching chips to 30% opacity, and restricts arrow-key stepping to that category.
4. **Tether connector & detail card**: `ConnectorColor` (defaults to `--arc-accent`) grows from the center hub to the parked logo while the detail panel opens with status badge, description, `Docs` action (`OnOpenDocs`), and `Connect` button (`ConnectHandler`).

### Selection and connection flow

- **Uncontrolled & controlled selection**: `DefaultSelected` opens an initial logo on mount; `SelectedId` controls the open logo by `Id` or `Name` (`null` closes). `Select(int)` and `SelectCategory(int)` allow imperative control.
- **Async connection**: `ConnectHandler` receives the selected `OrbitLogo`. While the returned `Task` runs, the button displays `"Connecting…"` and disables duplicate clicks; on completion it marks the integration connected and invokes `OnConnect(logo, true)`; on fault it shows `"Could not connect"` and `"Try again"`. When `ConnectHandler` is `null`, a 900 ms simulated connection runs.

### Responsive layout

- At widths of `760px` or wider (or when `SideBySideOverride` is `true`), the square orbit stage (up to `MaxStageSize`, default `460px`) sits beside the category filter bar and detail card, parking selected logos at the right (`0°`).
- Below `760px` (or `SideBySideOverride = false`), the detail card stacks below the orbit and selected logos park at the bottom (`90°`).

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Orbital simulation**: driven by AwAUI's `UIClock` directly on `DrawingSurface` with zero per-frame DOM rebuilds. Free spin eases to rest on a critically damped spring when hovered, focused, filtered, or holding an open card.
- **Outer-ring gap step-aside**: when an outer-ring logo parks, the inner ring rotates a clean gap toward the detail side so the tether connector never crosses another medallion.
- **Card morph & category pill**: opening springs the detail card into place (`ArcMotionPresets.Morph`), stepping next/previous slides horizontally, and the active category pill glides smoothly between chips.
- **Motion levels**: honors `MotionLevelOverride` or `ArcThemeManager.MotionLevel`. **Full** runs rotation, springs, and connector growth; **Reduced** and **Off** disable idle rotation and snap ring positions, connector, and card transitions immediately.

## Accessibility and keyboard

- Each logo medallion acts as an accessible toggle button announcing name, category, and connection state; floating name tags appear only on hover or keyboard focus.
- A single logo remains in the `Tab` order so the orbit is one stop between the category chips and the detail card.
- Connection state is conveyed with both text and icon inside the detail card, and state transitions announce politely via an `aria-live` status region (`aria-label`, `aria-pressed`, `aria-hidden`).

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the category chips, the active orbit stop, and the detail card controls. |
| `ArrowLeft` / `ArrowUp` | Moves focus (and open card) to the previous logo in the active category. |
| `ArrowRight` / `ArrowDown` | Moves focus (and open card) to the next logo in the active category. |
| `Home` / `End` | Jumps to the first or last logo in the active category. |
| `Enter` / `Space` | Opens the focused logo's detail card, or closes it if already open. |
| `Escape` | Closes the open detail card and returns focus to its logo. |

## API reference

Public properties and callbacks on `OrbitLogos`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllLabel` | `string` | `"All"` | Label of the first category chip that shows every logo. |
| `AutoPlay` | `bool` | `true` | Whether the orbit rotates automatically when mounted and not paused/held. |
| `CenterLabel` | `string` | `"Arc"` | Optional center hub text label; when left at default, renders the 4-point accent sparkle mark unless `Center` is supplied. |
| `ConnectorColor` | `Color?` | `null` | Optional color override for the tether connector line (defaults to `--arc-accent`). |
| `DefaultSelected` | `string?` | `null` | Id or name of the logo open on first display when `SelectedId` is not set. |
| `IsPaused` | `bool` | `false` | Holds the orbit still without selecting a target, for page-level motion controls. |
| `Label` | `string` | `"Integrations"` | Accessible name of the logo list and title of the idle detail panel. |
| `MaxStageSize` | `double` | `460` | Maximum square size of the orbit stage in logical pixels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `RingColor` | `Color?` | `null` | Optional color override for the concentric ring hairlines (defaults to `--arc-border-subtle`). |
| `SelectedId` | `string?` | `null` | Controlled id or name of the open logo; changing this property selects or closes the card. |
| `SideBySideOverride` | `bool?` | `null` | Optional layout override: `true` forces side-by-side, `false` forces stacked column, `null` auto-detects at `760px`. |
| `Speed` | `double` | `1` | Multiplies free rotation speed (`1` = 64 s inner CW, 88 s outer CCW; `0` holds still). |
| `Logos` | `IReadOnlyList<OrbitLogo>?` | `null` | Integrations to display across the two rings. Defaults to the 14 built-in preview integrations. |
| `Center` | `Node?` | `null` | Custom content placed inside the center hub disc (overrides the default sparkle mark and `CenterLabel`). |
| `ConnectHandler` | `Func<OrbitLogo, Task>?` | `null` | Optional async connection handler; faults show `"Could not connect"` and `"Try again"`. When `null`, simulates a 900 ms connection. |
| `OnConnect` | `Action<OrbitLogo, bool>?` | `null` | Raised when an integration's connected state changes. |
| `OnOpenDocs` | `Action<OrbitLogo, string>?` | `null` | Raised when the user activates the Docs button on an integration with `Href`. |
| `OnSelect` | `Action<OrbitLogo>?` | `null` | Raised when a logo is selected. |
| `OnSelectionChanged` | `Action<OrbitLogo?, int>?` | `null` | Raised when selection changes: passes the open logo and its index, or `(null, -1)` on close. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `SelectedIndex` | `int` | `-1` | Read-only index of the currently open logo, or `-1`. |
| `SelectedLogo` | `OrbitLogo?` | `null` | Read-only currently open `OrbitLogo`, or `null`. |

Public methods: `Select(int index)`, `SelectCategory(int index)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full orbital rotation, spring physics, and card morph transitions. |
| `Reduced` | `1` | Reduced motion: disables idle rotation and spatial springs, snapping ring positions and swapping cards. |
| `Off` | `2` | Disables all motion and settles state transitions immediately. |

### `OrbitLogo` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier used for selection and connection tracking. |
| `Name` | `string` | `—` | Display name shown in the floating tag, accessible label, and detail card. |
| `Monogram` | `string` | `—` | Fallback monogram letter(s) rendered when no vector icon is supplied. |
| `Category` | `string` | `—` | Category name used to populate the filter pill bar. |
| `Description` | `string` | `—` | One-line summary displayed inside the detail card. |
| `Connected` | `bool` | `false` | Initial connection state for the integration. |
| `Ring` | `int` | `0` | Ring placement index (`0` for inner ring, `1` for outer ring). |
| `Color` | `Color?` | `null` | Optional brand tint applied to the medallion icon or monogram. |
| `IconPath` | `string?` | `null` | Optional 24×24 SVG path data for the integration mark. |
| `Href` | `string?` | `null` | Optional documentation URL enabling the Docs action button. |
| `IconSvg` | `SvgDocument?` | `null` | Optional parsed `SvgDocument` rendered inside the medallion. |
| `Key` | `string` | `—` | Computed lookup key (`Id` when non-empty, otherwise `Name`). |
| `IsConnected` | `bool` | `—` | Alias for `Connected`. |

## Related

- [Page curl](/arc/page-curl): Interactive corner-peeling booklet with live back-face reflection.
- [Prize wheel](/arc/prize-wheel): Spinnable segmented reward wheel with pointer deceleration.
- [Spoiler dust](/arc/spoiler-dust): Particle-masked spoiler reveal clearing on click.
- [Hover card](/arc/hover-card): Lightweight hover/focus preview card for static links or people.
- [Logo marquee](/arc/logo-marquee): Continuous horizontal ticker for social-proof brand strips.

## Source

- `src/AwA.Arc.Special.Motion/Playful/OrbitLogos.cs`
- NuGet package: `AwAUI.Arc.Special`
