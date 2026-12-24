---
title: "Empty states"
summary: "Four empty states in one illustration whose shapes morph between scenes as you switch tabs."
---

<Demo name="Empty states" />

## When to use

`EmptyStates` packages four common empty-state scenarios (`No Results`, `Empty Inbox`, `First Project`, and `Offline`) inside an interactive tabbed showcase card. A `SegmentedControl` in the header switches between scenes, updating the toned icon medallion, status badge, title, copy, and primary/secondary recovery buttons while reporting triggered actions in place.

- **Empty-state pattern review and design systems**: preview all four standard workspace recovery states side by side with consistent semantic tones (`Neutral`, `Success`, `Accent`, `Warning`).
- **Filtered lists, inboxes, onboarding, or offline recovery**: present clear cause-and-effect copy together with a `Primary` recovery action (`"Clear filters"`, `"Retry connection"`) and a `Secondary` fallback (`"Browse all items"`, `"View cached data"`).
- **Interactive prototyping and copy validation**: wire `OnSceneAction` to verify user recovery flows across multiple empty scenarios before splitting them into individual screens.

## When not to use

- **A single static empty list or table placeholder**: use [Empty state](/arc/empty-state), which renders one centered icon, message, and optional action button without a scene switcher header.
- **Content that is actively loading**: use [Skeleton](/arc/skeleton) so users see expected layout placeholders rather than a false empty message.
- **An inline warning or error alongside existing content**: use [Alert](/arc/alert), which preserves surrounding data while calling out the issue.
- **Transient save or network confirmation**: use [Toast](/arc/toast) for brief non-blocking feedback that dismisses automatically.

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

<EmptyStates Scenes="@_scenes"
             OnSceneAction="@HandleSceneAction" />
```

### Programmatic C# usage

```csharp
using AwA.Arc;
using AwA.Arc.Blocks;

IReadOnlyList<EmptyStates.EmptyScene> scenes =
[
    new("no-results", "No Results", "No invoices match \"March 2026\"",
        "Active status filters hide 14 paid invoices. Clear filters or view all records.",
        "Clear filters", "Browse all items", ArcIcons.Search, BlockStatusTone.Neutral, "0 matches"),
    new("offline", "Offline", "You appear to be offline",
        "Changes are saved locally and will automatically sync as soon as your connection returns.",
        "Retry connection", "View cached data", ArcIcons.Wifi, BlockStatusTone.Warning, "Reconnecting"),
];

var emptyStates = new EmptyStates
{
    Scenes = scenes,
    OnSceneAction = (sceneId, action) => HandleRecovery(sceneId, action),
};
```

## Anatomy and states

### Anatomy

1. **Header bar**: uses `BlockParts.HeaderBar` with a `Sparkles` icon, title (`"Empty states"`), subtitle, and a small `SegmentedControl` populated from `Scenes` (`Id`, `TabLabel`, `Icon`).
2. **Toned icon medallion**: a `64px` rounded container (`rounded-surface border-2 shadow-resting`) styled according to `EmptyScene.Tone` (`Neutral`, `Accent`, `Success`, `Warning`, `Danger`).
3. **Status badge & copy stack**: renders `BadgeText` with a colored status dot (`BlockParts.ToBadgeVariant`), the scene `Title`, and `Description` (`max-w-md`).
4. **Recovery action pair**: renders `PrimaryAction` (`ButtonVariant.Primary`) and `SecondaryAction` (`ButtonVariant.Secondary`) buttons (`ControlSize.Medium`), clicking either sets a feedback pill (`"<TabLabel>: triggered \"<Action>\""`) and invokes `OnSceneAction`.

### Scene switching & default scenes

- Switching tabs via the header `SegmentedControl` updates the active scene immediately and clears any previous action feedback pill.
- If `Scenes` is not overridden, `EmptyStates` provides four default `EmptyScene` entries: `no-results` (`Neutral`), `empty-inbox` (`Success`), `first-project` (`Accent`), and `offline` (`Warning`).

### Best practices

- **Match `Tone` to user intent**: reserve `Warning` or `Danger` for connectivity loss and failure states, `Success` for caught-up queues, `Accent` for onboarding prompts, and `Neutral` for empty search results.
- **Name the cause in `Title`**: specific headings such as `"No matching records found"` help users diagnose why a view is empty faster than generic `"No data"` labels.

### Composition and shell properties

All AwA.Arc blocks share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the `arc-block-empty-states` card shell, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `OnSceneAction` uses a standard `Action<string, string>?` callback `(sceneId, actionLabel)`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- The `64px` icon medallion animates border, background, and text color smoothly (`transition-colors`) when switching between scenes of different `BlockStatusTone` values, while the header `SegmentedControl` glides its active indicator pill between scene tabs.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays color and segmented pill transitions, **Reduced** falls back to subtle fades without travel, and **Off** snaps immediately.

## Accessibility and keyboard

- The header `SegmentedControl` and primary/secondary `Button` controls are fully keyboard-focusable (`Tab` / `Shift+Tab`, arrow keys on the segmented tabs, and `Enter` / `Space` to activate).
- Clicking either action button updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with the triggered scene and action label.
- Provide a descriptive `aria-label` via `Rest` if embedding multiple `EmptyStates` cards on the same screen.

## API reference

Public properties and callbacks on `EmptyStates`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Scenes` | `IReadOnlyList<EmptyScene>` | `4 items` | Ordered list of `EmptyScene` definitions populating the header switcher and stage. |
| `OnSceneAction` | `Action<string, string>?` | `null` | Callback invoked with `(scene.Id, actionLabel)` when the primary or secondary button is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `BlockStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Standard muted border and surface styling for everyday empty search or filter states. |
| `Accent` | `1` | Primary brand accent tint used for onboarding prompts such as creating a first project. |
| `Success` | `2` | Positive green semantic tint suited for inbox-zero or all-caught-up confirmations. |
| `Warning` | `3` | Amber semantic tint highlighting degraded states such as offline mode or pending sync. |
| `Danger` | `4` | Red semantic tint reserved for critical errors or blocked recovery states. |

### `EmptyScene` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier passed to `OnSceneAction` and tracked by the scene `SegmentedControl`. |
| `TabLabel` | `string` | `—` | Short label displayed in the header `SegmentedControl` tab and action feedback pill. |
| `Title` | `string` | `—` | Prominent heading displayed beneath the icon badge on the empty-state stage. |
| `Description` | `string` | `—` | Explanatory paragraph describing why the view is empty and how to recover (`max-w-md`). |
| `PrimaryAction` | `string` | `—` | Label for the `Primary` recovery button. |
| `SecondaryAction` | `string` | `—` | Label for the `Secondary` fallback button. |
| `Icon` | `SvgDocument` | `—` | Icon rendered inside both the header tab option and the `64px` stage medallion. |
| `Tone` | `BlockStatusTone` | `—` | Semantic color tone applied to the medallion ring and status `Badge`. |
| `BadgeText` | `string` | `—` | Short status pill text rendered with a semantic dot above `Title`. |

## Related

- [Empty state](/arc/empty-state): Single-scene empty state primitive without a tabbed header switcher.
- [Skeleton](/arc/skeleton): Layout-matched loading placeholder used while data is still fetching.
- [Alert](/arc/alert): Inline status banner for warnings or errors alongside active page content.
- [Search results](/arc/search-results): Workspace search page with built-in empty state and filter reset action.
- [Notification center](/arc/notification-center): Notification hub with empty inbox view when all updates are read or filtered.
- [Command palette](/arc/command-palette): Keyboard-driven command surface with an inline no-match empty state.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/AppShell/EmptyStates.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
