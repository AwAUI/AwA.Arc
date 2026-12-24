---
title: "Splash screen"
summary: "Launch splash overlay with brand emblem, live status message, determinate or indeterminate progress bar, and optional auto-close."
---

<Demo name="Interactive launch sequence" />

## When to use

`SplashScreen` presents your application's brand emblem, title, version subtitle, and live startup progress while the workspace initializes—either inline inside a container card or as a full-viewport portal overlay (`Fullscreen="true"`). Because it renders inside the active `UIRoot` rather than spawning a separate OS window, startup transitions remain seamless across desktop, browser, and headless targets.

- **Application startup hydration**: display branding and phase messages (e.g., `"Hydrating OKLCH theme ramps…"`) while loading caches, auth tokens, or local databases.
- **Timed onboarding or boot sequences**: set `AutoCloseMs` to dismiss automatically once a minimum showcase window elapses, or bind `Open` to an async initialization state.
- **Skippable preview or loading cards**: enable `Dismissible="true"` so users can click the `"Skip"` button when startup work can continue in the background.

## When not to use

- **Loading a single card or table section inside an already-ready workspace**: use [Skeleton](/arc/skeleton) or [Progress ring](/arc/progress-ring) so the surrounding interface stays interactive.
- **Blocking decisions or confirmations mid-session**: use [Dialog](/arc/dialog).
- **Inline task progress inside a form or toolbar**: use [Progress](/arc/progress).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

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

<SplashScreen Open="@_isLoading"
              OpenChanged="@(v => _isLoading = v)"
              Title="AwA.Arc Workbench"
              Subtitle="Version 2.4.0"
              StatusMessage="@_statusMessage"
              Progress="@_progress"
              Dismissible="true" />
```

### C# usage

```csharp
using AwA.Arc;

var splash = new SplashScreen
{
    Title = "AwA.Arc Workbench",
    Subtitle = "Version 2.4.0",
    StatusMessage = "Hydrating OKLCH theme ramps…",
    Progress = 72,
    Dismissible = true,
    AutoCloseMs = 3000,
    OpenChanged = open => OnSplashChanged(open),
};
```

## Examples

### Indeterminate boot card

Pass `Progress = null` when total startup duration is unknown to render a continuous indeterminate progress bar (`animate-pulse`) beneath the brand emblem.

<Demo name="Indeterminate boot card" />

## Anatomy and states

1. **Brand emblem (`Logo` / `Icon`)**: renders your custom `Logo` node, or defaults to a `56 × 56 px` (`size-14`) accent badge (`rounded-surface shadow-floating`) displaying `Icon` (falling back to `ArcIcons.Sparkles`).
2. **Title & subtitle (`Title`, `Subtitle`)**: centered product name (`text-lg font-semibold`) and optional muted version/edition line (`text-xs text-secondary`).
3. **Progress track (`data-slot="arc-splash-progress"`)**: `208 px` (`w-52`) pill bar displaying either a clamped `0..100%` determinate fill (`Progress`) or an indeterminate animated segment when `Progress` is `null`.
4. **Status readout (`StatusMessage`)**: optional tabular-nums status line combining `StatusMessage` and percentage when determinate (e.g., `"Initializing workspace... (72%)"`).
5. **Dismiss button (`Dismissible`)**: optional `"Skip"` pill button (`data-slot="arc-splash-dismiss"`) that closes the splash via `OpenChanged`.

### Inline vs. Fullscreen mode

- **`Fullscreen = false` (default)**: renders an inline framed surface (`min-h-[240px] rounded-surface border bg-surface p-8 shadow-resting`) suited for preview cards, split panes, or embedded panels.
- **`Fullscreen = true`**: portals to `OverlayZOrder.Toast` as a fixed full-viewport overlay (`fixed inset-0 z-50 bg-background/95 p-8`) covering the entire application until dismissed or `AutoCloseMs` expires.

### Auto-close timer

When `AutoCloseMs > 0`, `SplashScreen` schedules a single timer on `Root.Clock` each time it opens, automatically closing when the delay completes and cleaning up the timer on unmount.

### Best practices

- **Provide meaningful `StatusMessage` updates**: tell users what phase is running (`"Connecting to workspace daemon…"`) rather than generic `"Loading..."`.
- **Keep `Title` concise**: use your product or workspace name so the `aria-label` announced by screen readers stays clear.
- **Avoid trapping users on long tasks**: enable `Dismissible="true"` or ensure background tasks have clear timeouts when `Fullscreen="true"`.

### Design tokens

Tokens referenced by this component and its stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Determinate progress width animates smoothly (`transition-all duration-200`) as `Progress` updates from `0` to `100`.
- Indeterminate mode (`Progress = null`) pulses the track fill (`animate-pulse`), and `AutoCloseMs` uses `Root.Clock` for deterministic timing across desktop, browser, and headless tests.

## Accessibility and keyboard

- **Semantic role**: renders with `Role.Status` and `AriaLabel` set to `Title`, plus `data-fullscreen` and `data-progress` state attributes.
- **Keyboard focus**: when `Dismissible="true"`, the `"Skip"` button (`type="button"`) displays a `focus-visible:ring-2 focus-visible:ring-focus-ring` ring and activates on `Enter` or `Space`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the `"Skip"` button when `Dismissible` is `true`. |
| `Enter` / `Space` | Activates the focused `"Skip"` button to dismiss the splash screen. |

## API reference

Public properties and callbacks on `SplashScreen`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoCloseMs` | `int` | `0` | Optional auto-dismiss timeout in milliseconds; values `<= 0` disable auto-dismiss. |
| `DefaultOpen` | `bool` | `true` | Initial uncontrolled visibility. |
| `Dismissible` | `bool` | `false` | Renders a `"Skip"` dismiss button when `true`. |
| `Fullscreen` | `bool` | `false` | Renders as a fixed full-viewport portal overlay (`OverlayZOrder.Toast`) when `true`. |
| `Icon` | `SvgDocument?` | `null` | Optional brand icon rendered inside the centered emblem badge (defaults to `ArcIcons.Sparkles`). |
| `Logo` | `Node?` | `null` | Optional custom logo node overriding the default `Icon` badge. |
| `Open` | `bool?` | `null` | Controlled visibility of the splash screen. |
| `Progress` | `double?` | `null` | Determinate `0..100` progress percentage, or indeterminate when `null`. |
| `StatusMessage` | `string?` | `"Initializing workspace..."` | Current loading status message rendered beneath the progress bar. |
| `Subtitle` | `string?` | `null` | Optional subtitle or version line beneath `Title`. |
| `Title` | `string` | `"AwA.Arc"` | Primary product or application name (also used as `aria-label`). |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the splash screen opens or closes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the splash surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Progress](/arc/progress): Linear determinate or indeterminate progress indicator for inline workflows.
- [Progress ring](/arc/progress-ring): Circular progress indicator for compact dashboards and buttons.
- [Skeleton](/arc/skeleton): Content placeholder shapes while data loads inside an already-mounted page.
- [Dialog](/arc/dialog): Centered modal surface for user confirmations and short forms.

## Source

- `src/AwA.Arc.Primitives/Overlays/SplashScreen.cs`
- NuGet package: `AwAUI.Arc`
