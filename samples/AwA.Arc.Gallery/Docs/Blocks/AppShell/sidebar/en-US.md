---
title: "Sidebar"
summary: "Workspace navigation with sections, nested pages that open by height, and counts; springs to an icon rail with tooltips from the toggle or the [ key."
---

<Demo name="Sidebar" />

## When to use

`Sidebar` is the persistent left-hand navigation column for a multi-area workspace or SaaS console. Its top bar pairs a `Select` workspace switcher with a collapse toggle, followed by titled `SidebarSection` groups, `BlockNavItem` rows with optional badge counts and one-level nested child pages that open via height springs, and a user avatar footer. Clicking the toggle button or pressing `[` springs the pane between its `256px` expanded width and a `64px` icon rail where counts become accent dots and rows gain right-side tooltips.

- **SaaS consoles and multi-workspace tools**: switch between organizations (`Acme Studio`, `Northstar Labs`, `Personal Sandbox`) from the header `Select` while navigating core areas (`Home`, `Inbox`, `Projects`, `Analytics`) and organization settings (`Team members`, `Billing`, `Developer`, `Settings`).
- **Project groups with one level of sub-pages**: expand a parent `BlockNavItem` (`Projects`) to reveal child routes (`Arc UI v2.4`, `Edge API`, `Mobile Sync`); if a child is active when the parent folds shut, the parent automatically inherits the active highlight.
- **Space-constrained split layouts**: collapse the sidebar to a `64px` icon rail via `[` or the toggle button without remounting rows or losing keyboard focus.

## When not to use

- **Versioned product documentation with live page filtering**: use [Docs sidebar](/arc/docs-sidebar), which replaces the workspace switcher with a version selector and search box.
- **Email clients or ticket inboxes with a Compose button and storage meter**: use [Inbox sidebar](/arc/inbox-sidebar).
- **Two to five peer views of a single record**: use [Tabs](/arc/tabs) or [Page header](/arc/page-header).
- **Deep multi-level file or folder trees**: use [Tree view](/arc/tree-view), which supports arbitrary nesting depth.
- **Keyboard-driven command search across dozens of pages**: use [Command palette](/arc/command-palette).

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

<Sidebar Workspaces="@_workspaces"
         Sections="@_sections"
         ItemSelected="@OnNavigate" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<SelectOption> workspaces =
[
    new("acme", "Acme Studio", "Pro · 14 seats"),
    new("northstar", "Northstar Labs", "Enterprise · 48 seats"),
];

IReadOnlyList<Sidebar.SidebarSection> sections =
[
    new("Workspace",
    [
        new("dashboard", "Home", ArcIcons.House),
        new("inbox", "Inbox", ArcIcons.Inbox, "7"),
        new("projects", "Projects", ArcIcons.Folder, Children:
        [
            new("proj-arc", "Arc UI v2.4"),
            new("proj-api", "Edge API"),
        ]),
    ]),
    new("Organization",
    [
        new("team", "Team members", ArcIcons.Users, "14"),
        new("settings", "Settings", ArcIcons.Settings),
    ]),
];

var sidebar = new Sidebar
{
    Workspaces = workspaces,
    Sections = sections,
    ItemSelected = id => NavigateToRoute(id),
};
```

### Disabling the `[` shortcut

`IsShortcutEnabled` defaults to `true`, letting `[` fold and unfold the rail globally. Set `IsShortcutEnabled="false"` (`.awaui`) or `IsShortcutEnabled = false` (C#) when embedding multiple sidebars simultaneously or hosting inside an app with custom `[` bindings:

```xml
<Sidebar IsShortcutEnabled="false"
         Workspaces="@_workspaces"
         Sections="@_sections" />
```

## Anatomy and states

### Anatomy

1. **Workspace header**: pairs a `ControlSize.Small` `Select` workspace switcher with the `PanelLeft` collapse toggle. When collapsed to `64px`, the switcher fades out (`opacity-0`), disables interaction, and sets `aria-hidden="true"`, leaving the toggle centered on the rail.
2. **Collapsible section headings**: `SidebarParts.Heading` renders each `SidebarSection.Title` as an uppercase muted label (`31px` tall) that folds to a `1px` hairline divider on the `64px` rail (or `0px` height for the very first section).
3. **Navigation rows & nested pages**: each top-level `BlockNavItem` renders a `16px` icon, truncated label, optional pill `Badge`, and rotating chevron when `Children` are present. Child rows render inside an `ArcSpringDisclosure` (`ArcSpring.Quick`) indented via `pl-[41px]`.
4. **Rail dots & tooltips**: on the `64px` rail, row labels and badges fade out while any item with a `Badge` reveals a `6px` accent dot at the top-right corner of its icon and wraps every row in a right-side `Tooltip` (`"<Label>"` or `"<Label> · <Badge>"`).
5. **User footer**: displays an `Avatar` (`PresenceStatus.Online`) whose name and email fade smoothly on collapse while keeping the avatar centered on the `64px` rail.

### Nested selection and fold state

- **Parent highlight carryover**: if a child item inside `Projects` is active when `Projects` is collapsed (or when the sidebar folds to the rail), the parent row highlights and exposes `aria-current="true"` so users still see which section holds the active route.
- **Root `data-state`**: updates `data-state="expanded"` or `"collapsed"` and locks inline `width: 64px;` at rest when folded.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-sidebar` shell (`w-64` when expanded), `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `ItemSelected` uses a standard `Action<string>?` callback.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Width spring & row preservation**: `SidebarFold` drives the root width between its measured expanded width (`256px` default) and `64px` via `MotionValue` and `ArcSpring.Quick` without remounting rows.
- **Nested disclosures & fades**: child page groups open and close via `ArcSpringDisclosure` (`ArcSpring.Quick`), chevrons rotate over `200ms` (`.arc-app-chevron`), labels and section headings fade over `120ms` (`.arc-app-fold-fade`), section header heights animate over `471ms` (`.arc-app-fold-size`), and rail dots scale over `200ms` (`.arc-app-fold-dot`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays all springs and transitions, **Reduced** retains `120ms` opacity fades while disabling size and chevron motion, and **Off** snaps immediately.

## Accessibility and keyboard

- The collapse toggle exposes `aria-label` (`"Collapse sidebar"` / `"Expand sidebar"`), `aria-expanded`, and `aria-keyshortcuts="["`.
- Navigation rows render as `<button type="button">` elements with `aria-current` (`"page"` on the active item, `"true"` on a folded parent holding the active child, or `"false"`), `aria-expanded` on expanded-sidebar parents, and `focus-visible:ring-2` rings.
- When collapsed, the workspace switcher sets `aria-hidden="true"` and `Disabled = true` so hidden controls leave the tab order; `BlockAnnouncer` announces `"Selected navigation item: <Id>"`.

| Key | Action |
| --- | --- |
| `[` | Toggles between the `256px` expanded sidebar and `64px` icon rail from anywhere outside inputs, `contenteditable` elements, dialogs, menus, or listboxes when `IsShortcutEnabled` is `true` (default). Set `IsShortcutEnabled="false"` to stop responding to `[`. |
| `Tab` / `Shift+Tab` | Moves focus between the workspace `Select`, collapse toggle, navigation items, and expanded child routes. |
| `Enter` / `Space` | Activates the focused item, toggles nested child disclosure if present, and invokes `ItemSelected`. |

## API reference

Public properties and callbacks on `Sidebar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspaces` | `IReadOnlyList<SelectOption>` | `3 items` | Workspace entries populated into the top `Select` switcher. |
| `Sections` | `IReadOnlyList<SidebarSection>` | `2 items` | Navigation sections containing `BlockNavItem` rows and optional nested child pages. |
| `IsShortcutEnabled` | `bool` | `true` | Enables the `[` keyboard shortcut to collapse or expand the sidebar; set to `false` to ignore `[` when embedding multiple sidebars or preserving custom app bindings. |
| `ItemSelected` | `Action<string>?` | `null` | Callback invoked with `BlockNavItem.Id` when any top-level or nested item is selected. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (`w-64` when expanded). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `SidebarSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Uppercase section heading rendered above the section's items (collapses to a hairline on the rail). |
| `Items` | `IReadOnlyList<BlockNavItem>` | `—` | Navigation items displayed inside this section. |

### `BlockNavItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique item identifier passed to `ItemSelected` and matched against the active selection. |
| `Label` | `string` | `—` | Display text rendered in the row and rail `Tooltip`. |
| `Icon` | `SvgDocument?` | `null` | Optional `16px` icon rendered at the leading edge (preserved on the `64px` rail). |
| `Badge` | `string?` | `null` | Optional trailing pill count (converts to a `6px` accent dot on the icon when collapsed). |
| `Section` | `string?` | `null` | Optional section label metadata when items are managed outside `SidebarSection`. |
| `Children` | `IReadOnlyList<BlockNavItem>?` | `null` | Optional nested child pages toggled by clicking the parent row when expanded. |

### `SelectOption` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Workspace identifier bound to the header `Select` value. |
| `Label` | `string` | `—` | Primary workspace name shown in the `Select` trigger and dropdown list. |
| `Description` | `string?` | `null` | Secondary metadata line shown beneath `Label` in the dropdown (such as `"Pro · 14 seats"`). |
| `Icon` | `SvgDocument?` | `null` | Optional workspace icon displayed beside `Label` in the dropdown. |
| `IsEnabled` | `bool` | `true` | Controls whether the workspace option can be selected (`false` dims and disables the option). |

## Related

- [Docs sidebar](/arc/docs-sidebar): Documentation sidebar with version selector, live search, and collapsible doc sections.
- [Inbox sidebar](/arc/inbox-sidebar): Mail sidebar with Compose action, unread counts, colored labels, and storage meter.
- [Page header](/arc/page-header): Project page header with breadcrumbs, actions, and rolling-count tabs.
- [Command palette](/arc/command-palette): Keyboard-driven command surface for searching pages and actions.
- [Drawer](/arc/drawer): Slide-over container for hosting navigation on narrow viewports.
- [Tree view](/arc/tree-view): Multi-level expandable tree control for deep folder or file hierarchies.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/Sidebar.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
