---
title: "Settings command"
summary: "Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard."
---

<Demo name="Settings command" />

## When to use

`SettingsCommand` puts application preferences behind a compact `SearchField` inside a `max-w-2xl` `BlockParts.Shell` panel (`arc-block-settings-command`). Typing filters settings live across title, category, and description while highlighting matching text spans (`AppBlockHelpers.HighlightText`), and each row embeds an in-place control so toggles flip, multi-option choices cycle, and actions execute immediately without navigating through nested settings tabs.

- **Quick preferences palette (`⌘,` / `Ctrl+,`)**: pair with a [Dialog](/arc/dialog) or quick-settings drawer so users can jump straight to `"Color theme"`, `"Interface density"`, or `"Reduced motion"` and see changes take effect immediately.
- **Instant-apply notification & digest controls**: let users flip `"Desktop notifications"` or cycle `"Email digest cadence"` (`Daily`, `Weekly`, `Never`) with immediate footer confirmation (`"{Title} set to On"`, `"{Title} cycled to {Choice}"`).
- **Searchable maintenance & export actions**: expose one-click operational commands like `"Export workspace data"` (`Export`) or `"Clear local cache"` (`Clear`) right alongside appearance and notification preferences.

## When not to use

- **Settings requiring multi-field forms, validation, or a Save/Reset bar**: use [Settings page](/arc/settings-page) when edits must be reviewed and saved explicitly together.
- **Long option lists or free-text profile fields**: use [Select](/arc/select), [Combobox](/arc/combobox), or [Input](/arc/input) inside a settings form instead of cycling choices on a single pill button.
- **Event-by-channel notification matrices with per-project overrides**: use [Notification preferences](/arc/notification-preferences).
- **Executing general workspace navigation or document commands**: use [Command palette](/arc/command-palette) when searching actions and records rather than preference controls.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` example

```xml
@using AwA.Arc.Blocks

<SettingsCommand Class="mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var settingsCommand = new SettingsCommand
{
    Class = "mx-auto",
};
```

### Anatomy and interactive flow

1. **Header bar (`BlockParts.HeaderBar`)**: renders `ArcIcons.Settings`, `"Quick settings"`, subtitle `"Find and adjust any preference without leaving your workflow"`, and a trailing `SearchField` (`Placeholder = "Filter settings..."`, `Size = ControlSize.Small`, `ShortcutHint = "⌘,"`, `Class = "w-56"`).
2. **Filtered preference rows (`arc-app-row`)**:
   - Each `SettingItem` displays a `32px` icon tile, its title, a category `Badge`, and a truncated single-line description. Matching substrings in the title and description are highlighted via `AppBlockHelpers.HighlightText`.
   - **Row control by `SettingKind`**:
     - `SettingKind.Toggle`: renders an interactive `Switch` (`"Reduced motion"`, `"Desktop notifications"`).
     - `SettingKind.Choice`: renders a secondary `Button` showing the active choice and `ArcIcons.ChevronsUpDown`, cycling modulo `Choices.Length` (`"Color theme"`, `"Interface density"`, `"Email digest cadence"`).
     - `SettingKind.Action`: renders a secondary `Button` (`ActionLabel ?? "Run"`) that triggers the action (`"Export"`, `"Clear"`).
3. **Empty search state**: when no items match the query, renders an `EmptyState` (`ArcIcons.Search`, `"No matching settings"`, `"Try \"theme\", \"motion\", or \"export\"."`).
4. **Live status footer & announcer**: displays the latest change status (or `"{count} settings shown"` at rest) alongside `"Changes apply immediately"` and updates `BlockAnnouncer`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- `SettingsCommand` honors `ArcThemeManager.MotionLevel` through `.arc-app-row` (`140ms var(--ease-arc-standard)` background/border transitions in `arc-blocks-app.css`), `Switch`, `SearchField`, and `Button`: **Full** plays hover and switch thumb transitions; **Reduced** simplifies row hover transitions to `120ms` opacity fades; **Off** disables transition animations immediately.

## Accessibility and keyboard

- **Live status announcements**: every toggle flip, choice cycle, and triggered action updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) in addition to the visible footer status text.
- **Readable match highlights & empty feedback**: query filtering highlights matching text spans without hiding category context, and zero-match queries surface a descriptive `EmptyState` suggesting sample keywords.
- **Keyboard flow**: Pressing `⌘,` (`Meta+,`) or `Ctrl+,` while focus is inside the panel focuses the header `SearchField` input directly. `Tab` / `Shift+Tab` moves between the header `SearchField` (with visible `⌘,` shortcut hint) and the interactive `Switch` / `Button` controls in each filtered row; `Space` or `Enter` toggles switches, cycles choices, or runs actions.

## API reference

Public properties on `SettingsCommand` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SettingsCommand.SettingKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Toggle` | `0` | Boolean preference rendered as an inline `Switch`. |
| `Choice` | `1` | Multi-option preference rendered as a secondary `Button` that cycles through `Choices`. |
| `Action` | `2` | Immediate command row rendered as a secondary `Button` labeled by `ActionLabel`. |

### `SettingsCommand.SettingItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the setting row and control key. |
| `Title` | `string` | `—` | Setting title displayed in the row and matched during filtering. |
| `Category` | `string` | `—` | Group badge label (such as `"Appearance"` or `"Notifications"`), also matched by search. |
| `Description` | `string` | `—` | Concise one-line explanation displayed under the title and matched by search. |
| `Kind` | `SettingKind` | `—` | Determines whether the row renders a `Switch`, cycling choice `Button`, or action `Button`. |
| `Icon` | `SvgDocument` | `—` | Leading `ArcIcons` vector glyph rendered inside the `32px` icon tile. |
| `BoolValue` | `bool` | `false` | Initial boolean state when `Kind` is `SettingKind.Toggle`. |
| `Choices` | `string[]?` | `null` | Ordered list of option labels cycled when `Kind` is `SettingKind.Choice`. |
| `ChoiceIndex` | `int` | `0` | Active index into `Choices` for `SettingKind.Choice` items. |
| `ActionLabel` | `string?` | `null` | Button text for `SettingKind.Action` items (falls back to `"Run"` when `null`). |

## Related

- [Settings page](/arc/settings-page): Multi-section settings shell with navigation rail and explicit Save/Reset bar.
- [Command palette](/arc/command-palette): General command launcher for navigation and app actions.
- [Notification preferences](/arc/notification-preferences): Event-by-channel notification routing matrix with project overrides.
- [Security settings](/arc/security-settings): Security score, password change, 2FA toggle, and device session management.
- [Search field](/arc/search-field): Search input primitive with shortcut hint badge used in the header.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/SettingsCommand.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
