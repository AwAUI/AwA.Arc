---
title: "Docs sidebar"
summary: "A documentation sidebar with a version switcher, search that narrows the pages, sections and pages that fold open, and the current page marked and scrolled into view."
---

<Demo name="Docs sidebar" />

## When to use

`DocsSidebar` is the left navigation column for a documentation portal or an in-app help center. Its top bar pairs the product header with a `Select` version switcher and a live `SearchField` that narrows the tree as readers type. Pages are organized into collapsible `DocsSection` groups and expandable parent `BlockNavItem` nodes, while a footer bar reports the active page and currently selected version.

- **Product documentation sites**: organize guides, core concepts, and API references into clear collapsible sections where readers jump frequently between topics.
- **Versioned documentation portals**: let readers switch between active releases and LTS branches (for example `"v2.4"` vs. `"v2.0 LTS"`) directly from the sidebar header.
- **Embedded in-app help centers**: filter a large set of help topics instantaneously by title, auto-expanding matching parent groups while keeping the active article highlighted.

## When not to use

- **Primary application navigation with workspace switching and an icon rail**: use [Sidebar](/arc/sidebar), which collapses to a `64px` icon rail with tooltips via the toggle button or `[`.
- **Mail or ticket queue navigation with Compose and colored labels**: use [Inbox sidebar](/arc/inbox-sidebar), which includes a primary Compose action, unread counts, and a storage meter.
- **Switching between peer views of a single page or card**: use [Tabs](/arc/tabs) rather than a vertical multi-section tree.
- **Deep file-system or arbitrary nested hierarchies**: use [Tree view](/arc/tree-view) when nodes nest beyond two levels or need per-node selection checkboxes.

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

<DocsSidebar Versions="@_versions"
             Sections="@_sections"
             ActivePageChanged="@OnNavigate" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<DocsSidebar.DocsSection> sections =
[
    new("start", "Getting started",
    [
        new("getting-started", "Introduction", ArcIcons.BookOpen),
        new("installation", "Installation", ArcIcons.Download),
        new("theming", "Theming & tokens", ArcIcons.Palette, "New"),
    ]),
    new("core", "Core concepts",
    [
        new("components-overview", "Components", ArcIcons.Layers, Children:
        [
            new("comp-buttons", "Buttons & actions"),
            new("comp-forms", "Forms & inputs"),
        ]),
        new("accessibility", "Accessibility", ArcIcons.ShieldCheck),
    ]),
];

var docsSidebar = new DocsSidebar
{
    Versions = ["v2.4", "v2.3", "v2.0 LTS"],
    Sections = sections,
    ActivePageChanged = pageId => NavigateToDoc(pageId),
};
```

## Anatomy and states

### Anatomy

1. **Top controls header**: displays the `"Arc Docs"` title badge, a `Select` version dropdown (`w-28`, `ControlSize.Small`, automatically labeling versions containing `"LTS"` with `"Long-term support"`), and a `"Filter pages..."` `SearchField`.
2. **Collapsible sections** (`DocsSection`): each section renders an uppercase muted header button with a rotating chevron (`SidebarParts.Chevron`) and wraps its page list in an `ArcSpringDisclosure` (`ArcSpring.Quick`).
3. **Page rows & nested child groups** (`BlockNavItem`): top-level items support a leading `14px` icon, search-highlighted label (`AppBlockHelpers.HighlightText`), optional `Badge` (such as `"New"`), and an animated `ArcSpringDisclosure` for `Children` indented via `pl-7`.
4. **Empty filter state**: when no page or child title matches the query, renders `"No docs pages match \"...\"."` in place of the sections.
5. **Status footer**: displays `"Viewing: <ActiveLabel>"` beside a secondary `Badge` showing the selected version string.

### Live search and disclosure behavior

- **Automatic expansion during search**: typing a query ignores section collapse state and automatically expands any parent `BlockNavItem` whose `Children` match, keeping matching ancestor paths visible while preserving parent items whose own label matches.
- **Section & group toggles**: clicking a section header toggles its collapsed state; clicking a parent page with `Children` both toggles its nested disclosure and sets it as the active page, invoking `ActivePageChanged`.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-docs-sidebar` shell (`w-72` by default), `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `ActivePageChanged` uses a standard `Action<string>?` callback.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Section and nested page disclosures animate height smoothly via `ArcSpringDisclosure` (`ArcSpring.Quick`), paired with a `200ms` rotating chevron (`.arc-app-chevron`) and `140ms` row background transitions (`.arc-app-row`).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Section headers and parent page buttons expose `aria-expanded="true" | "false"`, and every page row exposes `aria-current="page" | "false"`.
- A `BlockAnnouncer` live region updates with `"Active docs page: <Label>"` whenever selection changes.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) on the root when multiple navigation landmarks appear on the same page.

## API reference

Public properties and callbacks on `DocsSidebar`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Versions` | `IReadOnlyList<string>` | `4 items` | Version strings populated into the header `Select` (`"v2.4"`, `"v2.3"`, `"v2.0 LTS"`, `"v1.9"` by default). |
| `Sections` | `IReadOnlyList<DocsSection>` | `3 items` | Grouped documentation sections containing `BlockNavItem` pages and nested child pages. |
| `ActivePageChanged` | `Action<string>?` | `null` | Callback invoked with the selected `BlockNavItem.Id` when a page or group is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root (`w-72` by default). |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DocsSection` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to track section collapse state. |
| `Title` | `string` | `—` | Uppercase section heading text rendered above the section's pages. |
| `Pages` | `IReadOnlyList<BlockNavItem>` | `—` | Top-level documentation pages (and optional nested child groups) in this section. |

### `BlockNavItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable page identifier passed to `ActivePageChanged` and matched against the active selection. |
| `Label` | `string` | `—` | Display title shown in the row, highlighted during live filtering, and mirrored in the footer. |
| `Icon` | `SvgDocument?` | `null` | Optional `14px` leading icon rendered for top-level (`depth == 0`) rows. |
| `Badge` | `string?` | `null` | Optional trailing pill badge text (such as `"New"` or `"v2.4"`). |
| `Section` | `string?` | `null` | Optional section label metadata when items are stored outside `DocsSection`. |
| `Children` | `IReadOnlyList<BlockNavItem>?` | `null` | Optional nested sub-pages rendered inside an indented `ArcSpringDisclosure` under the parent row. |

## Related

- [Sidebar](/arc/sidebar): Workspace navigation with workspace switcher, sections, nested pages, and a `64px` collapsible icon rail.
- [Inbox sidebar](/arc/inbox-sidebar): Mail sidebar with Compose action, unread folder counts, colored labels, and storage meter.
- [Page header](/arc/page-header): Project page header with breadcrumbs, compact toggle, and section tabs with rolling counts.
- [Breadcrumb](/arc/breadcrumb): Hierarchical path indicator showing where the current documentation page sits.
- [Search results](/arc/search-results): Full search page with category facets, date range, and detail inspector.
- [Notification center](/arc/notification-center): A home for updates with read state, grouped information, and expandable details.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/DocsSidebar.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
