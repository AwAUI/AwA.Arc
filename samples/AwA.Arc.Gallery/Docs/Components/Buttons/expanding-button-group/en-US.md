---
title: "Expanding button group"
summary: "Compact icon pill where the hovered, focused, or resting action expands smoothly on a morph spring to reveal its label and confirms in place."
---

<Demo name="Message & File Actions" />

## When to use

`ExpandingButtonGroup` packs three to six related icon actions into a single compact pill. At rest, one action—chosen via `DefaultExpandedId` or automatically resolved to the first enabled item—displays its label while its peers show only icons; as the pointer hovers or keyboard focus moves across the pill, the active item smoothly expands its label on `ArcSpring.Morph` while neighbors slide aside. Actions with a `DoneLabel` confirm directly in place using a self-drawing `ArcStrokeDraw` check and success tint for `ConfirmDurationMs` (`1400` ms default).

- **Message and ticket actions**: place Reply, Archive (`DoneLabel: "Archived"`), and Delete (`IsDanger: true`) beneath a support ticket or chat message where Reply rests open as the most likely next step.
- **Dense file and row toolbars**: set `Size="ControlSize.Small"` (`28px` height) for Download, Share, and Delete controls inside compact table rows or asset cards.
- **Card quick-action bars**: give post or dashboard cards familiar icon actions whose labels reveal on hover or focus without permanently widening the layout.
- **Async inline confirmations**: return `Task<bool>` from `OnSelectAsync` on an `ExpandingButtonItem`; returning `true` confirms with `DoneLabel`, while `false` or an exception skips confirmation.

## When not to use

- **Choices that remain selected**, such as List vs. Board view modes: use [Segmented control](/arc/segmented-control) or [Toggle group](/arc/toggle-group).
- **One or two actions with plenty of room**: use labelled [Button](/arc/button) instances so users do not need to hover to discover every label.
- **More than six actions**: use [Dropdown menu](/arc/dropdown-menu), which lists full text labels cleanly without crowding a horizontal pill.
- **Actions that should keep all labels visible simultaneously or float with shortcut tooltips**: use [Button group](/arc/button-group) or [Floating button group](/arc/floating-button-group).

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

<ExpandingButtonGroup Label="Message actions"
                      DefaultExpandedId="reply"
                      Size="ControlSize.Medium"
                      ConfirmDurationMs="1400"
                      Items="@_items"
                      OnAction="item => lastAction = item.Label" />

@code {
    string lastAction = "";

    readonly ExpandingButtonItem[] _items =
    [
        new("reply", "Reply", ArcIcons.Reply, OnSelect: () => { }),
        new("archive", "Archive", ArcIcons.Archive, OnSelectAsync: async () => { await Task.Delay(350); return true; }, DoneLabel: "Archived"),
        new("delete", "Delete", ArcIcons.Trash2, DoneLabel: "Deleted", IsDanger: true),
    ];
}
```

### Programmatic C# usage

```csharp
var group = new ExpandingButtonGroup
{
    Label = "File actions",
    Size = ControlSize.Small,
    DefaultExpandedId = "download",
    Items =
    [
        new ExpandingButtonItem("download", "Download", ArcIcons.Download),
        new ExpandingButtonItem("share", "Share", ArcIcons.Share2, DoneLabel: "Copied"),
        new ExpandingButtonItem("delete", "Delete", ArcIcons.Trash2, DoneLabel: "Deleted", IsDanger: true),
    ],
};
```

## Anatomy and states

### Anatomy

1. **Toolbar pill (`role="toolbar"`)**: rounded border container (`rounded-pill border border-border bg-surface p-1 shadow-resting`) named by `Label` via `aria-label`.
2. **Segment button (`data-slot="arc-expanding-item"`)**: `36px` tall (`28px` when `Size == ControlSize.Small`) with an `ArcBlurSwap` icon slot (`16px` / `14px`) that swaps between `item.Icon`, `ArcSpinner` while `OnSelectAsync` runs, and `ArcStrokeDraw` check when `DoneLabel` confirms.
3. **Animated label clip**: measures the wider of `item.Label` and `item.DoneLabel` inside an `inline-grid` sizer so confirmation never changes segment width, then animates the clip wrapper width smoothly between `0` and `_naturalLabelWidth` via `MotionValue`.

### Priority of expansion and states

- **Expansion precedence**: `busyId ?? doneId ?? hovered ?? focused ?? restId` — an in-flight async item or active `DoneLabel` confirmation stays expanded until finished, followed by pointer hover, keyboard focus, and finally `DefaultExpandedId` (falling back to the first enabled item).
- **Danger & confirmation tones**: items with `IsDanger="true"` tint `bg-danger-subtle text-danger` when expanded; items in the done state switch to `bg-success-subtle text-success`.
- **Disabled items**: setting `Disabled="true"` on an `ExpandingButtonItem` dims opacity to `45%` and suppresses activation while preserving layout structure.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Morph width spring**: each `ExpandingButtonSegment` drives its label clip width and opacity via `MotionValue.AnimateTo(..., ArcSpring.Morph)` so expanding one segment pushes neighbors aside smoothly without triggering full component rebuilds.
- **Icon & label transitions**: `ArcBlurSwap` (`ArcSwapMode.Pop`) transitions icons into `ArcSpinner` or `ArcStrokeDraw` (`ArcSpring.Snappy`), while `ArcSwapMode.BlurSwap` crossfades `Label` into `DoneLabel`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring expansion and stroke draw, while **Reduced** and **Off** jump the label width directly to its target without spring lag.

## Accessibility and keyboard

- Exposes `role="toolbar"` and `aria-label` (from `Label`) on the container, plus `data-expanded` tracking the active item ID.
- Each segment renders a `<button type="button">` whose `aria-label` is always `item.Label` while the animated label clip carries `aria-hidden="true"`, preventing duplicate screen-reader announcements when expanding or collapsing.
- Every enabled segment participates in `Tab` / `Shift+Tab` focus navigation with `focus-visible:ring-2` and activates on `Enter` or `Space`.

## API reference

Public properties and callbacks on `ExpandingButtonGroup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ConfirmDurationMs` | `int` | `1400` | Milliseconds the `ArcStrokeDraw` check and `DoneLabel` stay visible before clearing. |
| `DefaultExpandedId` | `string?` | `null` | `Id` of the item expanded at rest; defaults to the first non-disabled item in `Items`. |
| `Items` | `IReadOnlyList<ExpandingButtonItem>` | `[]` | Action items rendered inside the pill. |
| `Label` | `string` | `"Actions"` | Accessible toolbar name assigned to `aria-label`. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Pill segment height (`Small` = `28px`, `Medium` = `36px`; `Large` uses `Medium` dimensions). |
| `OnAction` | `Action<ExpandingButtonItem>?` | `null` | Invoked whenever any enabled item is activated before its own `OnSelect` / `OnSelectAsync`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the toolbar root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ExpandingButtonItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier used to track hover, focus, default expansion, and confirmation state. |
| `Label` | `string` | `—` | Visible label revealed on expansion and accessible button `aria-label`. |
| `Icon` | `SvgDocument` | `—` | Vector icon rendered at `16px` (`Medium`) or `14px` (`Small`). |
| `OnSelect` | `Action?` | `null` | Synchronous action callback invoked when `OnSelectAsync` is `null`. |
| `OnSelectAsync` | `Func<Task<bool>>?` | `null` | Async action callback; returning `true` triggers `DoneLabel` confirmation while `false` or exceptions skip it. |
| `DoneLabel` | `string?` | `null` | Optional past-tense confirmation word shown with a green check after completion. |
| `IsDanger` | `bool` | `false` | Applies destructive danger ink and subtle danger background when expanded. |
| `Disabled` | `bool` | `false` | Disables interaction and dims the segment. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | Compact `28px` segment height and `14px` icon box suited to dense table rows. |
| `Medium` | `1` | Standard `36px` segment height and `16px` icon box for cards and message threads. |
| `Large` | `2` | Uses the `36px` pill segment proportions of `Medium`. |

## Related

- [Floating button group](/arc/floating-button-group): Separate soft buttons in a floating tray with one shared gliding highlight and shortcut tooltips.
- [Button group](/arc/button-group): Related buttons joined on a bordered surface with always-visible labels.
- [Action button](/arc/action-button): Single async submit trigger with loading, success, and error states.
- [Segmented control](/arc/segmented-control): Persistent single-choice selector for view modes and filters.
- [Dropdown menu](/arc/dropdown-menu): Overflow command menu when more than six actions are needed.

## Source

- `src/AwA.Arc.Primitives/Buttons/ExpandingButtonGroup.cs`
- NuGet package: `AwAUI.Arc`
