---
title: "Command palette"
summary: "A complete keyboard driven action surface with search, grouped results, and shortcuts."
---

<Demo name="Command palette" />

## When to use

`CommandPalette` is a self-contained, keyboard-driven action surface that brings navigation and workspace commands into a single searchable card. Users type a few characters in the top `SearchField` to filter grouped actions, see matching substrings highlighted in real time, jump to recently executed commands via quick pills, and run the active row with `Enter` or a click.

- **Navigation across a large admin console**: in a multi-module workspace with dozens of routes, operators type a short fragment (such as `"settings"` or `"webhook"`) to jump directly without scanning nested sidebars.
- **Cross-cutting actions from multiple views**: commands such as `"Create new document"`, `"Invite teammate"`, or `"Manage API keys"` stay reachable from one consistent surface regardless of the current screen.
- **Power-user workflows and shortcut discovery**: each `CommandEntry` displays a keycap badge alongside its label and description, teaching keyboard shortcuts (`⌘N`, `⌘K`, `⌘T`) while users browse.
- **Operator tools with immediate execution feedback**: when a command runs, the footer confirms execution (`"Ran: ..."`), announces the update via `BlockAnnouncer`, and promotes the command into the four-slot recent pills strip.

## When not to use

- **Searching workspace records, documents, or people with facets and detail inspection**: use [Search results](/arc/search-results), which provides category pills, date-range and sort selectors, removable filter chips, and an inspector panel.
- **Filtering a compact list inside a header or toolbar**: use [Expanding search](/arc/expanding-search) or [Search field](/arc/search-field) instead of a full command card.
- **Selecting a single form field value from options**: use [Combobox](/arc/combobox) or [Select](/arc/select), which bind a value rather than executing an action.
- **Contextual actions scoped to one row or object**: use [Dropdown menu](/arc/dropdown-menu) or [Context menu](/arc/context-menu) anchored to the target item.
- **Modal confirmation or multi-field input before acting**: use [Dialog](/arc/dialog) so users can review consequences or fill required fields before committing.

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

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<CommandPalette Placeholder="Search workspace actions..."
                Commands="@_commands"
                OnExecute="@HandleCommand" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<CommandPalette.CommandEntry> commands =
[
    new("new-doc", "Create new document", "Quick actions", "Start a blank doc in the current space", "N", ArcIcons.FilePlus),
    new("invite-member", "Invite teammate", "Quick actions", "Send a workspace invite link by email", "I", ArcIcons.Users),
    new("switch-theme", "Toggle dark theme", "Preferences", "Switch between light and dark appearance", "T", ArcIcons.SunMoon),
    new("api-keys", "Manage API keys", "Developer", "Create, inspect, or revoke access tokens", "K", ArcIcons.Key),
];

var palette = new CommandPalette
{
    Placeholder = "Type a command or search...",
    Commands = commands,
    OnExecute = entry => NavigateOrRun(entry.Id),
};
```

## Anatomy and states

### Anatomy

1. **Search header row**: houses a `Search` icon, a `SearchField` (`ControlSize.Small`) with a `"⌘K"` `ShortcutHint`, and live query filtering that resets the active row index to `0` on every keystroke.
2. **Recent quick pills bar**: visible whenever the query is empty and at least one recent command ID exists in `Commands`; displays up to 4 recently executed entries as clickable `BlockParts.PillButton` chips under a `"Recent"` label.
3. **Grouped command list**: a scrollable list (`max-h-[340px]`) that groups filtered items by `CommandEntry.Group` in first-seen order. Each row renders an optional `28px` icon badge, the `Label` with `AppBlockHelpers.HighlightText` match spans, an optional `Description`, and trailing `⌘` + `Shortcut` keycaps.
4. **Empty match state**: when no command matches the trimmed query across `Label`, `Group`, or `Description`, displays a centered search icon, `"No commands match \"...\""`, and a hint suggesting sample keywords.
5. **Footer status bar**: displays either the last executed confirmation (`"Ran: <Label>"` with a success check icon) or the `↑ ↓ Navigate` / `↵ Run` keyboard legend on the left, paired with the live filtered command count and a `"Run selected"` `Ghost` button on the right.

### Filtering, recents, and execution flow

- **Case-insensitive matching**: `CommandPalette` trims the query and checks `Label`, `Group`, and `Description` with `StringComparison.OrdinalIgnoreCase`.
- **Recents queue**: executing a command (via click, `Enter`, or `"Run selected"`) moves its `Id` to the front of the recent pills list (capped at 4 unique entries), updates the footer status, emits a polite `BlockAnnouncer` message (`"Executed <Label>"`), and invokes `OnExecute`.
- **Default catalog**: when `Commands` is not overridden, `CommandPalette` provides 8 built-in commands across `Quick actions`, `Preferences`, `Navigation`, `Developer`, and `Help`.

### Best practices

- **Use stable `Id` values**: the recent pills list resolves entries by matching `CommandEntry.Id` against `Commands`, so stable IDs keep recents accurate when the command list updates.
- **Keep labels verb-first and concise**: phrases such as `"Create new document"` or `"Inspect webhook logs"` read cleanly alongside single-line descriptions and shortcut keycaps.
- **Place common synonyms in `Description`**: because filtering checks `Label`, `Group`, and `Description`, adding concise context (for example, `"Billing, security, and team controls"`) helps users find commands by intent.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-command-palette` card shell (`max-w-xl w-full` by default), `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `OnExecute` uses a standard C# `Action<CommandEntry>?` callback.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Command rows animate background and border transitions over `140ms` (`--ease-arc-standard`) via `.arc-app-row` as pointer hover or keyboard selection moves down the list.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard hover and selection transitions, **Reduced** falls back to `120ms` opacity-only transitions, and **Off** snaps immediately with `transition: none`.

## Accessibility and keyboard

- Command rows render as native `<button type="button">` elements inside the scrollable list, while `BlockAnnouncer` provides a polite `role="status"` live region (`aria-live="polite"`, `aria-atomic="true"`) announcing executed commands.
- Provide a descriptive `aria-label` via `Rest` if the palette container needs an explicit landmark label in a host page.

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves the active highlight to the next filtered command, wrapping from the last row back to the first. |
| `ArrowUp` | Moves the active highlight to the previous filtered command, wrapping from the first row to the last. |
| `Enter` | Executes the currently highlighted command and invokes `OnExecute`. |

## API reference

Public properties and callbacks on `CommandPalette`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Placeholder` | `string` | `"Type a command or search..."` | Placeholder text displayed in the top `SearchField` while the query is empty. |
| `Commands` | `IReadOnlyList<CommandEntry>` | `8 items` | Command entries grouped by `Group` and filtered live against `Label`, `Group`, and `Description`. |
| `OnExecute` | `Action<CommandEntry>?` | `null` | Callback invoked with the executed `CommandEntry` when triggered by click, `Enter`, or `"Run selected"`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (`max-w-xl w-full` by default). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `CommandEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track and deduplicate recent command pills. |
| `Label` | `string` | `—` | Primary command title rendered in the row and highlighted on search match. |
| `Group` | `string` | `—` | Section heading under which the command is grouped (`"Quick actions"`, `"Developer"`, etc.). |
| `Description` | `string?` | `null` | Optional single-line helper text rendered beneath `Label` and included in search matching. |
| `Shortcut` | `string?` | `null` | Optional key label rendered beside a `⌘` keycap at the trailing edge of the row. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered inside the `28px` leading badge and on recent pills. |

## Related

- [Search results](/arc/search-results): Full workspace search block with category facets, date range, sorting, removable chips, and detail inspector.
- [Sidebar](/arc/sidebar): Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the `[` key.
- [Page header](/arc/page-header): A project page header with breadcrumbs, compact toggle, actions, and section tabs with rolling counts.
- [Notification center](/arc/notification-center): A home for updates with read state, grouped information, and expandable details.
- [Selection toolbar](/arc/selection-toolbar): A floating bar that appears below a selectable list with count, select all, bulk actions, and clear.
- [Empty states](/arc/empty-states): Interactive four-scene empty state showcase with tailored visuals and recovery actions.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/CommandPalette.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
