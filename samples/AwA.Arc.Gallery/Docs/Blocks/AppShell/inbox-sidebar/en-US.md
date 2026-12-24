---
title: "Inbox sidebar"
summary: "A mail sidebar with Compose, folders with unread counts, colored labels and a storage meter, which springs to an icon rail with tooltips from the toggle or the [ key."
---

<Demo name="Inbox sidebar" />

## When to use

`InboxSidebar` is the left navigation column for an email client, shared team inbox, or ticket-triage workspace. Its top bar pairs a `Primary` Compose button with a collapse toggle, followed by mail folders with unread counters, color-coded label filters, and a `UsageMeter` tracking mailbox storage. Clicking the toggle button or pressing `[` springs the sidebar between its `256px` expanded pane and a `64px` icon rail with right-side tooltips.

- **Email clients and team inboxes**: give operators one-click access to `Inbox`, `Starred`, `Sent`, `Drafts`, `Archive`, and `Trash` with live unread counts.
- **Support desks and triage queues**: map `Folders` to queue views and `Labels` to colored category tags (`Customers`, `Billing`, `Releases`, `Security`) using semantic dot classes.
- **Split-view messaging workspaces**: let keyboard users fold the sidebar to a `64px` rail via `[` to reclaim horizontal reading space without hiding folder badges or Compose.

## When not to use

- **General workspace navigation without a Compose action or storage meter**: use [Sidebar](/arc/sidebar), which replaces Compose and labels with a workspace switcher and nested pages.
- **Versioned product documentation**: use [Docs sidebar](/arc/docs-sidebar), which provides a release selector, live page filtering, and collapsible doc sections.
- **Filtering or acting on selected messages**: use [Selection toolbar](/arc/selection-toolbar) beneath the message list and [Notification center](/arc/notification-center) for activity updates.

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

<InboxSidebar Folders="@_folders"
              Labels="@_labels"
              StorageUsedGb="11.4"
              StorageTotalGb="15.0"
              FolderSelected="@OnSelectFolder"
              OnCompose="@OpenComposer" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<InboxSidebar.MailFolder> folders =
[
    new("inbox", "Inbox", ArcIcons.Inbox, 12),
    new("starred", "Starred", ArcIcons.Star, 2),
    new("sent", "Sent", ArcIcons.Send, 0),
    new("drafts", "Drafts", ArcIcons.SquarePen, 3),
];

IReadOnlyList<InboxSidebar.MailLabel> labels =
[
    new("lbl-customers", "Customers", "bg-accent", 9),
    new("lbl-billing", "Billing", "bg-warning", 4),
    new("lbl-releases", "Releases", "bg-success", 6),
];

var inboxSidebar = new InboxSidebar
{
    Folders = folders,
    Labels = labels,
    StorageUsedGb = 11.4,
    StorageTotalGb = 15.0,
    FolderSelected = id => LoadMailboxView(id),
    OnCompose = () => ShowComposeModal(),
};
```

### Disabling the `[` shortcut

By default, `IsShortcutEnabled` is `true`, so pressing `[` collapses or expands the rail. Set `IsShortcutEnabled="false"` (`.awaui`) or `IsShortcutEnabled = false` (C#) when embedding multiple sidebars on the same view or hosting inside an app with its own `[` key binding:

```xml
<InboxSidebar IsShortcutEnabled="false"
              Folders="@_folders"
              Labels="@_labels" />
```

## Anatomy and states

### Anatomy

1. **Top action bar**: contains the `Primary` `"Compose"` button (with `SquarePen` icon and `aria-label="Compose"`) and the `PanelLeft` collapse toggle. On the `64px` rail, the top bar grows from `61px` to `105px` so Compose slides neatly beneath the toggle on the rail's center axis.
2. **Folders list** (`Folders`): renders each `MailFolder` as a `SidebarParts.Row` with a `16px` icon, truncated label, and tabular unread pill when `UnreadCount > 0`. On the rail, counts collapse into `6px` accent dots on the icon corner and rows show right-side `Tooltip` labels (`"<Label> · <Count>"`).
3. **Labels section** (`Labels`): begins with a `"Labels"` heading that folds into a `1px` hairline divider when collapsed. Each `MailLabel` displays a `10px` colored dot (`DotClass`), `Name`, and item `Count`.
4. **Storage meter & status strip**: wrapped in `ArcSpringDisclosure` (`ArcSpring.Quick`) so both collapse smoothly when folded. Renders `UsageMeter` (`"Mailbox storage"`, `StorageUsedGb` / `StorageTotalGb` in `"GB"`) and an inline status message when a folder, label, or Compose action triggers.

### Interactive behaviors

- **Compose action**: clicking `"Compose"` increments the `"drafts"` folder count locally, updates the status bar (`"New draft created"`), announces it via `BlockAnnouncer`, and invokes `OnCompose`.
- **Fold state (`data-state`)**: the root shell updates `data-state="expanded"` or `"collapsed"` and locks inline `width: 64px;` at rest when folded so parent flex or width utilities never stretch the rail unexpectedly.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-inbox-sidebar` shell (`w-64` when expanded), `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `FolderSelected` / `OnCompose` use standard C# delegates.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Width & rail spring**: `SidebarFold` drives the root width between its measured expanded width (`256px` default) and `64px` using `MotionValue` and `ArcSpring.Quick` without remounting rows.
- **Coordinated collapse transitions**: `.arc-app-fold-fade` fades labels and counts ahead of the width spring (`120ms`), `.arc-app-fold-size` and `.arc-app-fold-label` animate top-bar height and Compose label width over `471ms` (`--ease-arc-quick`), `.arc-app-fold-dot` scales count dots (`200ms`), and `ArcSpringDisclosure` collapses the storage meter.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring and transition motion, **Reduced** retains `120ms` opacity fades while disabling width/size transitions, and **Off** snaps immediately.

## Accessibility and keyboard

- The collapse toggle sets `aria-label` (`"Collapse sidebar"` / `"Expand sidebar"`), `aria-expanded`, and `aria-keyshortcuts="["`; the Compose button sets `aria-label="Compose"` so it remains identifiable on the icon rail.
- Folder and label rows render as `<button type="button">` elements with `aria-current="page" | "false"`, `focus-visible:ring-2`, and right-side `Tooltip` popovers when collapsed.
- A `BlockAnnouncer` live region announces `"New draft created"`, `"Opened <Folder>"`, and `"Filtered by <Label>"`.

| Key | Action |
| --- | --- |
| `[` | Toggles between the `256px` expanded sidebar and the `64px` icon rail from anywhere outside text inputs, `contenteditable` elements, dialogs, menus, or listboxes when `IsShortcutEnabled` is `true` (default). Set `IsShortcutEnabled="false"` to stop responding to `[`. |
| `Tab` / `Shift+Tab` | Moves focus between the Compose button, collapse toggle, folder rows, and label rows. |
| `Enter` / `Space` | Activates the focused folder, label, Compose button, or collapse toggle. |

## API reference

Public properties and callbacks on `InboxSidebar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Folders` | `IReadOnlyList<MailFolder>` | `6 items` | Mail folders rendered in the primary navigation list with unread count badges. |
| `Labels` | `IReadOnlyList<MailLabel>` | `4 items` | Color-coded label filters rendered below folders. |
| `StorageUsedGb` | `double` | `11.4` | Current mailbox storage consumed in gigabytes, passed to `UsageMeter.Used`. |
| `StorageTotalGb` | `double` | `15` | Total mailbox storage quota in gigabytes, passed to `UsageMeter.Total`. |
| `IsShortcutEnabled` | `bool` | `true` | Enables the `[` keyboard shortcut to collapse or expand the sidebar; set to `false` to disable `[` handling when embedding multiple sidebars or preserving custom app bindings. |
| `FolderSelected` | `Action<string>?` | `null` | Callback invoked with the selected `MailFolder.Id` or `MailLabel.Id`. |
| `OnCompose` | `Action?` | `null` | Callback invoked when the user activates the `"Compose"` button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (`w-64` when expanded). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MailFolder` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique folder identifier passed to `FolderSelected` (`"drafts"` also tracks Compose increments). |
| `Label` | `string` | `—` | Folder name displayed in the row and rail tooltip. |
| `Icon` | `SvgDocument` | `—` | `16px` leading icon preserved when folded to the `64px` rail. |
| `UnreadCount` | `int` | `—` | Unread badge count (`0` hides the pill and rail dot). |

### `MailLabel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique label identifier passed to `FolderSelected`. |
| `Name` | `string` | `—` | Label text displayed beside the color swatch and in the rail tooltip. |
| `DotClass` | `string` | `—` | Tailwind/Arc background utility class styling the `10px` color dot (e.g., `"bg-accent"`, `"bg-warning"`). |
| `Count` | `int` | `—` | Number of tagged messages displayed at the trailing edge and in the rail tooltip. |

## Related

- [Sidebar](/arc/sidebar): General workspace navigation with workspace switcher, nested pages, and `64px` icon rail.
- [Docs sidebar](/arc/docs-sidebar): Documentation navigation with version switcher, live search, and collapsible sections.
- [Notification center](/arc/notification-center): Activity hub with All/Unread/Mentions filters and read-state toggles.
- [Selection toolbar](/arc/selection-toolbar): Floating bulk-action toolbar for selecting, tagging, archiving, or deleting rows.
- [Usage meter](/arc/usage-meter): Quota progress bar rendered inside the expanded mailbox footer.
- [Tooltip](/arc/tooltip): Floating label displayed to the right of rows on the collapsed `64px` rail.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/InboxSidebar.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
