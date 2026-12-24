---
title: "Control center"
summary: "Compact quick-settings tile grid inspired by OS control centers."
---

<Demo name="ControlCenter" />

## When to use

`ControlCenter` — Compact quick-settings tile grid inspired by OS control centers.

- Use when you need compact quick-settings tile grid inspired by OS control centers.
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

`ControlCenter` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A tile toggles in place with icon blur-pop and status blur-roll swaps; the chevron of Focus and Notifications morphs the tile into an in-panel detail over a light scrim while the main tiles become inert.
- The Focus detail picks a mode with a spring-gliding pill bar, sets session length on a 120-minute dial (relative angular drag, angle unwrapping, rubber-band resistance past 5 and 120, 5-minute snap), and starts, updates, or ends the session.
- All animations run via DrawingSurface + imperative style overrides with ZERO per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- A quick settings panel (Arc Control center, design reference): a 360 × 396 surface with a wide Focus tile, Notifications and Presenting tiles, and two 28-segment elastic meters for alert volume and text size.
- A tile toggles in place with icon blur-pop and status blur-roll swaps; the chevron of Focus and Notifications morphs the tile into an in-panel detail over a light scrim while the main tiles become inert.
- The Focus detail picks a mode with a spring-gliding pill bar, sets session length on a 120-minute dial (relative angular drag, angle unwrapping, rubber-band resistance past 5 and 120, 5-minute snap), and starts, updates, or ends the session.
- **Semantic roles**: `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `ControlCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDetail` | `ControlCenterDetail` | `ControlCenterDetail.None` | Which detail is currently open (None, Focus, or Notifications). |
| `AreNotificationsOn` | `bool` | `true` | Whether notifications are enabled (default true). |
| `FocusSession` | `ControlCenterFocusSession?` | `null` | Optional running focus session. |
| `InitialFocusMinutes` | `int?` | `null` | Optional initial focus duration in minutes when InitialFocusModeId is specified. |
| `InitialFocusModeId` | `string?` | `null` | Convenience prop to start a focus session in a named mode on initial mount (e.g. "recharge"). |
| `IsFlush` | `bool?` | `null` | Optional explicit flush-layout override (drops outer border, radius, shadow, and fill). |
| `IsPresenting` | `bool` | `false` | Whether presenting mode is active (default false). |
| `Labels` | `ControlCenterLabels` | `ControlCenterLabels` | Label and localization strings consumed by the component. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional explicit motion level override (Full, Reduced, or Off). |
| `PanelWidth` | `double?` | `null` | Optional explicit panel width (clamped to 360px; <= 312px enters compact layout). |
| `TextSize` | `int` | `100` | Text size in percent, 85 to 130 in steps of 5 (default 100). |
| `TimeProvider` | `TimeProvider?` | `null` | Clock for session end times (defaults to System). |
| `Title` | `string` | `"Studio controls"` | Panel accessible name (synced with Labels when Labels is not explicitly supplied). |
| `Volume` | `int` | `64` | Alert volume, 0 to 100 (default 64). |
| `Channels` | `IReadOnlyList<ControlCenterChannel>?` | `null` | Notification channels shown in the Notifications detail; defaults to the 3 sample channels. |
| `FocusModes` | `IReadOnlyList<ControlCenterFocusMode>?` | `null` | Focus modes shown in the mode bar; defaults to the 3 studio sample modes. |
| `People` | `IReadOnlyList<ControlCenterPerson>?` | `null` | People always let through; pass an empty array to hide the footer row, or null for the 3 sample people. |
| `OnDetailClosed` | `Action<ControlCenterDetail>?` | `null` | Raised when a detail starts to close. |
| `OnDetailOpened` | `Action<ControlCenterDetail>?` | `null` | Raised when a detail starts to open. |
| `OnStateChange` | `Action<ControlCenterState, ControlCenterChangeReason>?` | `null` | Raised after every state change with both state snapshot and ControlCenterChangeReason. |
| `OnStateChanged` | `Action<ControlCenterState>?` | `null` | Raised after every state change with the full ControlCenterState snapshot. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ControlCenterChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `FocusStarted` | `0` | A focus session started (from the tile or Start session). |
| `FocusUpdated` | `1` | The running session got a new mode or length (Update session). |
| `FocusEnded` | `2` | The session ended (from the tile or End session). |
| `NotificationsToggled` | `3` | Notifications were turned on or off (the tile or the master switch). |
| `ChannelToggled` | `4` | A channel's switch changed. |
| `PresentingToggled` | `5` | Presenting was turned on or off. |
| `VolumeChanged` | `6` | The alert volume changed (once per whole percent while dragging). |
| `TextSizeChanged` | `7` | The text size changed (once per step while dragging). |

### `ControlCenterChannel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `DefaultOn` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `ControlCenterDetail` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No detail: the tiles and meters are showing. |
| `Focus` | `1` | The Focus detail: mode switch, session-length dial and session buttons. |
| `Notifications` | `2` | The Notifications detail: the master switch, one switch per channel and who is always let through. |

### `ControlCenterFocusMode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `DefaultMinutes` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |

### `ControlCenterFocusSession` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ModeId` | `string` | `—` | Text data supplied by the consuming application. |
| `Minutes` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Until` | `DateTimeOffset` | `—` | The line with the end of a session, given the formatted time ("Until 12:13 PM"). |

### `ControlCenterLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PanelName` | `string` | `—` | The panel's accessible name ("Quick settings"). |
| `FocusTitle` | `string` | `—` | The Focus tile's title while no session runs, and the Focus detail's title ("Focus"). |
| `NotificationsTitle` | `string` | `—` | The Notifications tile's title and the Notifications detail's title ("Notifications"). |
| `PresentingTitle` | `string` | `—` | The Presenting tile's title ("Presenting"). |
| `Off` | `string` | `—` | The state line of a tile that is off ("Off"). |
| `NotificationsPaused` | `string` | `—` | The Notifications tile's state line while notifications are off ("Paused"). |
| `PresentingOn` | `string` | `—` | The Presenting tile's state line while presenting ("Popups held back"). |
| `VolumeLabel` | `string` | `—` | The volume meter's label ("Alert volume"). |
| `TextSizeLabel` | `string` | `—` | The text-size meter's label ("Text size"). |
| `TextPreview` | `string` | `—` | The sample that grows and shrinks with the text size ("Aa"). |
| `FocusSettingsName` | `string` | `—` | The Focus tile's chevron ("Focus session settings"). |
| `ChannelSettingsName` | `string` | `—` | The Notifications tile's chevron ("Notification channels"). |
| `Close` | `string` | `—` | The detail's close button ("Close"). |
| `ModeGroupName` | `string` | `—` | The accessible name of the mode switch ("Mode"). |
| `SessionLengthName` | `string` | `—` | The accessible name of the dial ("Session length"). |
| `MinutesUnit` | `string` | `—` | The unit after the dial's number ("min"). |
| `StartSession` | `string` | `—` | The button that starts a session ("Start session"). |
| `UpdateSession` | `string` | `—` | The button that applies a new mode or length to the running session ("Update session"). |
| `EndSession` | `string` | `—` | The button that ends the running session ("End session"). |
| `AllNotifications` | `string` | `—` | The master switch's label in the Notifications detail ("Every notification"). |

### `ControlCenterPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Avatar` | `Bitmap?` | `—` | Structured data supplied by the consuming application. |

### `ControlCenterState` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Volume` | `int` | `—` | Numeric value supplied by the consuming application. |
| `TextSize` | `int` | `—` | Numeric value supplied by the consuming application. |
| `AreNotificationsOn` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsPresenting` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ActiveFocusModeId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Focus` | `ControlCenterFocusSession?` | `—` | The Focus detail: mode switch, session-length dial and session buttons. |
| `Channels` | `IReadOnlyDictionary<string, bool>?` | `—` | Collection data supplied by the consuming application. |
| `NotificationsOn` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Presenting` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Holo card](/arc/holo-card): Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.
- [Card mirror form](/arc/card-mirror-form): Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection.
- [Card to article](/arc/card-to-article): Summary card expanding smoothly into a full editorial article.
- [Link unfurl](/arc/link-unfurl): Rich URL preview unfurl card with metadata and favicon.
- [Sheet stack](/arc/sheet-stack): Layered depth-scaled stacked modal sheets.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/ControlCenter.cs`
- NuGet package: `AwAUI.Arc.Special`
