---
title: "Control center"
summary: "Compact 360 × 396 quick-settings panel whose Focus and Notifications tiles morph into in-panel details alongside a 120-minute focus dial and elastic meters."
---

<Demo name="ControlCenter" />

## When to use

`ControlCenter` brings everyday workspace toggles together in a tactile `360 × 396` quick-settings surface: a full-width Focus tile, half-width Notifications and Presenting tiles, and two 28-segment elastic meters for alert volume and text size. Each tile toggles with one press while reporting live context (`"Until 12:13 PM"`, `"2 of 3 channels"`, `"Off"`), and the chevron on Focus or Notifications morphs its tile smoothly into an in-panel detail view over a frosted scrim, shrinking back cleanly when dismissed.

- **Status-bar or avatar popovers**: place inside a [Popover](/arc/popover) so users can reach focus timers, mute notifications, and adjust alert levels in one click.
- **Interactive focus sessions**: pick a mode from the spring-gliding pill bar, dial a duration up to 120 minutes in 5-minute steps, and start, update, or end a session.
- **Layered notification controls**: toggle all notifications on the tile or drill into per-channel switches and VIP `People` bypass rows inside the detail sheet.
- **Tactile elastic meters**: drag or tap 28-segment tracks that swell while held and stretch subtly with rubber-band resistance at `0` and `100`.

## When not to use

- **Full multi-group settings screens**: searchable preferences with long descriptions belong on a standard page built with [Switch](/arc/switch), [Slider](/arc/slider), and form rows.
- **Single standalone toggles**: use [Switch](/arc/switch) when only one setting needs an inline label.
- **Precision numeric entry**: use [Slider](/arc/slider) with a numeric readout or [Number field](/arc/number-field) for exact decimal values.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once during application startup:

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

<ControlCenter Title="Studio controls"
               Volume="64"
               TextSize="100"
               AreNotificationsOn="true"
               IsPresenting="false"
               OnStateChange="@HandleStateChange" />
```

### C#

```csharp
using AwA.Arc.Special;

var center = new ControlCenter
{
    Title = "Studio controls",
    Volume = 64,
    TextSize = 100,
    AreNotificationsOn = true,
    FocusModes =
    [
        new("drafting", "Drafting", "Long stretches for writing and sketching", 50),
        new("recharge", "Recharge", "Step back for a short break", 20),
    ],
    Channels =
    [
        new("comments", "Comments", "Mentions and replies", DefaultOn: true),
        new("builds", "Deployments", "Release and CI alerts", DefaultOn: true),
    ],
    People =
    [
        new("mara", "Mara Lind"),
        new("devon", "Devon Park"),
    ],
    OnStateChange = (state, reason) =>
    {
        appPrefs.Save(state, reason);
    },
};
```

### Anatomy and sub-views

1. **Main tile grid**: `Focus` spans full width (`84px` tall) with mode icon, title, live status line, and detail chevron; `Notifications` and `Presenting` share the second row (`104px` tall); `Alert volume` (`0..100`) and `Text size` (`85..130` in steps of `5`) sit underneath over 28-segment tracks.
2. **Focus detail**: morphs open to offer the `FocusModes` segmented bar, a 120-minute rotary dial (`5..120` min with relative angular drag and 5-minute snap), calculated end time (`TimeProvider`), and `Start session` / `Update session` / `End session` actions. Changes edit a draft until confirmed; closing or pressing `Escape` discards unapplied edits.
3. **Notifications detail**: exposes the master switch, per-channel switches (dimmed to `0.45` opacity when paused while remaining interactive), and an overlapping avatar footer for `People` (`Pass an empty list to hide`).
4. **Compact & flush modes**: narrows spacing and shrinks the dial to `150px` when `PanelWidth <= 312px` (or narrow viewports), and drops border/shadow when `IsFlush = true` or on small viewports.

### Imperative methods and events

- Call `GetState()` for a `ControlCenterState` snapshot, `OpenDetail(ControlCenterDetail)` / `CloseDetail()` to switch panels from code, and `StartFocus(modeId, minutes)` / `EndFocus()` to manage sessions programmatically.
- Subscribe to `OnStateChanged` or `OnStateChange` (receiving `ControlCenterChangeReason`), `OnDetailOpened`, and `OnDetailClosed`. Localize all copy through `ControlCenterLabels`.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Tile-to-detail morph**: opening expands the tile frame into the detail sheet on a critically damped spring (~0.75 s) while keeping content laid out at final size and flying the icon and title into the header; closing reverses the same spring cleanly even mid-flight.
- **Icon blur-pop & status blur-roll**: toggling a tile swaps its icon and state line with directional blur transitions, while meters swell to `1.18×` height when held and stretch subtly at track limits.
- **Motion levels**: honors `MotionLevel` or `ArcThemeManager.MotionLevel`. Under **Reduced**, detail morphs fade in place without travel and meter swell/press scales turn off; under **Off**, all transitions snap immediately.

## Accessibility and keyboard

- The panel exposes its accessible name via `Title` / `Labels.PanelName`; each tile acts as a toggle button announcing title and live state (`"Notifications, 2 of 3 channels"`), while chevrons open the detail dialogs and move main tiles out of the tab order while open.
- The mode bar uses `role="radiogroup"` (`aria-checked`), and the dial and meters expose slider semantics (`aria-valuenow`, `aria-valuemin`, `aria-valuemax`, `aria-valuetext`).

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across tiles, chevrons, and meters, or cycles within the active detail panel. |
| `Enter` / `Space` | Toggles the focused tile, opens a chevron's detail, or triggers detail actions. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Switches focus mode in the mode bar, adjusts the dial by `5 min`, or steps meters (`1%` volume, `5%` text size). |
| `PageUp` / `PageDown` | Adjusts the focus dial by `15 min` or meters by 4 steps. |
| `Home` / `End` | Jumps to the first/last mode, `5`/`120` minutes on the dial, or min/max on meters. |
| `Escape` | Closes the open detail panel and returns focus to its chevron trigger. |

## API reference

Public properties and callbacks on `ControlCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveDetail` | `ControlCenterDetail` | `None` | Active in-panel detail view (`None`, `Focus`, or `Notifications`). |
| `AreNotificationsOn` | `bool` | `true` | Master notifications toggle state. |
| `FocusSession` | `ControlCenterFocusSession?` | `null` | Currently running focus session, or `null` when idle. |
| `InitialFocusMinutes` | `int?` | `null` | Optional initial focus duration in minutes when `InitialFocusModeId` is supplied. |
| `InitialFocusModeId` | `string?` | `null` | Convenience mode `Id` to start a focus session automatically on mount. |
| `IsFlush` | `bool?` | `null` | Explicit flush-layout override dropping outer border, radius, shadow, and fill. |
| `IsPresenting` | `bool` | `false` | Whether presenting mode (`"Popups held back"`) is active. |
| `Labels` | `ControlCenterLabels` | `Default` | Localized and customizable labels, formats, and accessible names. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (`Full`, `Reduced`, or `Off`). |
| `PanelWidth` | `double?` | `null` | Optional explicit panel width (clamped to `360px`; `<= 312px` enables compact spacing). |
| `TextSize` | `int` | `100` | Text size percentage (`85..130` in steps of `5`). |
| `TimeProvider` | `TimeProvider?` | `null` | Clock used to compute session end times (defaults to `TimeProvider.System`). |
| `Title` | `string` | `"Studio controls"` | Accessible panel name (used when `Labels` is not explicitly overridden). |
| `Volume` | `int` | `64` | Alert volume percentage (`0..100`). |
| `Channels` | `IReadOnlyList<ControlCenterChannel>?` | `null` | Notification channels listed in the Notifications detail (defaults to 3 sample channels). |
| `FocusModes` | `IReadOnlyList<ControlCenterFocusMode>?` | `null` | Focus modes shown in the Focus detail mode bar (defaults to 3 sample modes). |
| `People` | `IReadOnlyList<ControlCenterPerson>?` | `null` | VIP people shown at the bottom of the Notifications detail (pass empty list to hide). |
| `OnDetailClosed` | `Action<ControlCenterDetail>?` | `null` | Raised when a detail panel begins closing. |
| `OnDetailOpened` | `Action<ControlCenterDetail>?` | `null` | Raised when a detail panel begins opening. |
| `OnStateChange` | `Action<ControlCenterState, ControlCenterChangeReason>?` | `null` | Raised after every change with the `ControlCenterState` snapshot and `ControlCenterChangeReason`. |
| `OnStateChanged` | `Action<ControlCenterState>?` | `null` | Raised after every change with the full `ControlCenterState` snapshot. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

Public methods: `GetState()`, `OpenDetail(ControlCenterDetail detail)`, `CloseDetail()`, `StartFocus(string? modeId = null, int? minutes = null)`, `EndFocus()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full tile-to-detail morph springs, icon blur-pops, meter swell, and elastic stretch. |
| `Reduced` | `1` | Reduced motion: crossfades details in place and disables meter swell and tile press scales. |
| `Off` | `2` | Disables all motion and snaps detail and meter transitions immediately. |

### `ControlCenterChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `FocusStarted` | `0` | Focus session started from the Focus tile or `"Start session"`. |
| `FocusUpdated` | `1` | Running focus session updated with a new mode or duration (`"Update session"`). |
| `FocusEnded` | `2` | Focus session ended from the tile or `"End session"`. |
| `NotificationsToggled` | `3` | Notifications toggled via the tile or master detail switch. |
| `ChannelToggled` | `4` | Individual notification channel switch toggled. |
| `PresentingToggled` | `5` | Presenting tile toggled on or off. |
| `VolumeChanged` | `6` | Alert volume changed (fires once per integer step during drag). |
| `TextSizeChanged` | `7` | Text size changed (fires once per 5% step during drag). |

### `ControlCenterDetail` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Main tiles and meters view is active. |
| `Focus` | `1` | Focus detail view with mode selector, rotary duration dial, and session actions. |
| `Notifications` | `2` | Notifications detail view with master switch, channel list, and allowed people strip. |

### `ControlCenterChannel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable channel identifier included in `ControlCenterState.Channels`. |
| `Label` | `string` | `—` | Channel row title. |
| `Description` | `string?` | `null` | Optional secondary timing or delivery note below the channel title. |
| `DefaultOn` | `bool` | `true` | Initial enabled state for the channel switch. |

### `ControlCenterFocusMode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable mode identifier referenced by `ControlCenterFocusSession.ModeId`. |
| `Label` | `string` | `—` | Short mode name displayed in the segmented mode bar and Focus tile. |
| `Description` | `string` | `—` | One-sentence summary rolled in beneath the mode bar. |
| `DefaultMinutes` | `int` | `—` | Default session duration pre-selected when switching to this mode. |
| `Icon` | `SvgDocument?` | `null` | Optional custom SVG icon displayed on the Focus tile and detail header. |

### `ControlCenterFocusSession` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `ModeId` | `string` | `—` | Identifier of the active `ControlCenterFocusMode`. |
| `Minutes` | `int` | `—` | Configured session length in minutes (`5..120`). |
| `Until` | `DateTimeOffset` | `—` | Computed session end timestamp formatted on the Focus tile (`"Until ..."`). |

### `ControlCenterPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable person identifier. |
| `Name` | `string` | `—` | Full name used for avatar initials and the bypass summary line. |
| `Avatar` | `Bitmap?` | `null` | Optional portrait bitmap (falls back to initials on a generated gradient). |

### `ControlCenterLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PanelName` | `string` | `"Quick settings"` | Panel accessible name when `Labels` is explicitly supplied. |
| `FocusTitle` | `string` | `"Focus"` | Focus tile idle title and Focus detail header title. |
| `NotificationsTitle` | `string` | `"Notifications"` | Notifications tile and detail header title. |
| `PresentingTitle` | `string` | `"Presenting"` | Presenting tile title. |
| `Off` | `string` | `"Off"` | Status line shown when Focus or Presenting is inactive. |
| `NotificationsPaused` | `string` | `"Paused"` | Status line shown when notifications are turned off. |
| `PresentingOn` | `string` | `"Popups held back"` | Status line shown when presenting mode is active. |
| `VolumeLabel` | `string` | `"Alert volume"` | Label above the 28-segment alert volume meter. |
| `TextSizeLabel` | `string` | `"Text size"` | Label above the 28-segment text size meter. |
| `TextPreview` | `string` | `"Aa"` | Preview glyphs scaled dynamically with `TextSize`. |
| `FocusSettingsName` | `string` | `"Focus session settings"` | Accessible name of the Focus detail chevron button. |
| `ChannelSettingsName` | `string` | `"Notification channels"` | Accessible name of the Notifications detail chevron button. |
| `Close` | `string` | `"Close"` | Accessible name of the detail close button. |
| `ModeGroupName` | `string` | `"Mode"` | Accessible name of the Focus mode radio group. |
| `SessionLengthName` | `string` | `"Session length"` | Accessible name of the 120-minute rotary dial. |
| `MinutesUnit` | `string` | `"min"` | Unit label rendered after the dial's minute readout. |
| `StartSession` | `string` | `"Start session"` | Button label starting a new focus session. |
| `UpdateSession` | `string` | `"Update session"` | Button label applying draft changes to a running focus session. |
| `EndSession` | `string` | `"End session"` | Button label ending the running focus session. |
| `AllNotifications` | `string` | `"Every notification"` | Master switch label at the top of the Notifications detail. |

### `ControlCenterState` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Volume` | `int` | `—` | Current alert volume (`0..100`). |
| `TextSize` | `int` | `—` | Current text size percentage (`85..130`). |
| `AreNotificationsOn` | `bool` | `—` | Whether notifications are currently enabled. |
| `IsPresenting` | `bool` | `—` | Whether presenting mode is active. |
| `ActiveFocusModeId` | `string?` | `null` | Identifier of the active focus mode, or `null` when idle. |
| `Focus` | `ControlCenterFocusSession?` | `null` | Active focus session details, or `null` when idle. |
| `Channels` | `IReadOnlyDictionary<string, bool>?` | `null` | Map of channel `Id` to current on/off state. |
| `NotificationsOn` | `bool` | `—` | Alias for `AreNotificationsOn`. |
| `Presenting` | `bool` | `—` | Alias for `IsPresenting`. |

## Related

- [Switch](/arc/switch): Standalone toggle switch for individual labeled settings.
- [Slider](/arc/slider): Precision continuous or stepped slider with optional numeric field.
- [Segmented control](/arc/segmented-control): Inline pill switcher for picking between a few modes.
- [Popover](/arc/popover): Floating anchor surface ideal for hosting `ControlCenter`.
- [Sheet stack](/arc/sheet-stack): Multi-level drill-down sheets when more than one detail depth is needed.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/ControlCenter.cs`
- NuGet package: `AwAUI.Arc.Special`
