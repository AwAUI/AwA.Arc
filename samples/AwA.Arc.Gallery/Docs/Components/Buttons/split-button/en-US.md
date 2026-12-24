---
title: "Split button"
summary: "Pairs a primary action button with an adjacent chevron menu trigger for closely related alternate commands."
---

<Demo name="Merge strategies" />

## When to use

`SplitButton` combines one default action on the left with a stationary chevron menu trigger on the right inside a single pill or rounded frame. Clicking the primary half invokes `OnPrimaryClick` directly, while clicking the chevron opens a `Popover` menu listing `SplitButtonItem` alternatives with optional icons and `IsDanger` styling. Updating `Label` or `Icon` morphs the primary half smoothly via `TextMorph` and `ArcSpringWidth`.

- **Merging pull requests**: make "Create a merge commit" or "Squash and merge" the one-click primary half, with "Rebase and merge" and destructive "Close without merging" (`IsDanger: true`) inside the menu.
- **Exporting reports**: keep the team's default format ("Export as CSV") immediately clickable while offering JSON and PDF one click away in the chevron popover.
- **Sending invoices or deploying builds**: pair "Send invoice" with "Send reminder", "Save as draft", and "Void invoice", or pair "Deploy to production" with "Deploy to staging".
- **Updating the default in place**: swap `Label` and `Icon` when a user picks a new preferred strategy from `Items` so the primary half reflects their latest choice.

## When not to use

- **Equal options with no clear default** (such as Share via Email, Slack, or Link): use [Dropdown menu](/arc/dropdown-menu), which has one trigger and no primary action half.
- **A single standalone action with no alternates**: use [Button](/arc/button).
- **Several related actions placed side by side with equal weight**: use [Button group](/arc/button-group).
- **A choice that stays selected across renders**, such as a view mode or time window: use [Segmented control](/arc/segmented-control) or [Select](/arc/select).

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

<SplitButton Label="@_strategy.Value"
             Icon="ArcIcons.GitMerge"
             Variant="ButtonVariant.Primary"
             Size="ControlSize.Medium"
             OnPrimaryClick="_ => RunMerge(_strategy.Peek())"
             Items="@_mergeItems" />

@code {
    readonly State<string> _strategy = new("Squash and merge");

    readonly SplitButtonItem[] _mergeItems;

    public MyComponent()
    {
        _mergeItems =
        [
            new("Create a merge commit", () => _strategy.Value = "Create a merge commit", ArcIcons.GitCommitHorizontal),
            new("Rebase and merge", () => _strategy.Value = "Rebase and merge", ArcIcons.GitBranch),
            new("Close without merging", () => ClosePr(), ArcIcons.Trash2, IsDanger: true),
        ];
    }

    void RunMerge(string mode) { }
    void ClosePr() { }
}
```

### Programmatic C# usage

```csharp
var exportSplit = new SplitButton
{
    Label = "Export CSV",
    Icon = ArcIcons.Download,
    Variant = ButtonVariant.Secondary,
    Size = ControlSize.Small,
    OnPrimaryClick = _ => Export("csv"),
    Items =
    [
        new SplitButtonItem("Export JSON", () => Export("json"), ArcIcons.FileCode),
        new SplitButtonItem("Export PDF", () => Export("pdf"), ArcIcons.FileText),
    ],
};
```

## Examples

### Secondary & Disabled

Use `ButtonVariant.Secondary` (with `rounded-pill` framing) for supporting toolbars, or set `Disabled="true"` to lock both the primary half and chevron trigger.

<Demo name="Secondary & Disabled" />

## Anatomy and states

### Anatomy

1. **Outer group frame (`role="group"`)**: wraps both halves (`rounded-control` with `bg-foreground` for `Primary`, `rounded-pill` with `border-border bg-surface` for `Secondary`, and `rounded-control border-border bg-surface` for `Danger`).
2. **Primary half (`data-split-part="primary"`)**: renders optional `Icon` inside `ArcBlurSwap`, `Label` inside `TextMorph`, and `ArcSpringWidth` (`ArcSpring.Morph`). Pressing scales the whole split pill via `data-primary-pressed="true"`.
3. **Chevron trigger (`data-split-part="trigger"`)**: stationary `38px` width at `Medium` (`32px` at `Small`, `42px` at `Large`) displaying `ArcIcons.ChevronDown` (`rotate-180` when open); never scales on press because it anchors the popover.
4. **Menu popover (`role="menu"`)**: `Popover.Content` anchored `4px` below the trigger (`Side.Bottom`, `PopperAlign.End`, `CollisionPadding = 12`) rendering `SplitButtonItem` buttons (`role="menuitem"`) with `IsDanger` styling (`text-danger hover:bg-danger-subtle`).

### Variants, sizes, and disabled state

- **`ButtonVariant`**: `Primary` (default filled foreground), `Secondary` (outlined pill for toolbars), `Danger`, `Ghost`, and `Text`.
- **`ControlSize`**: `Small`, `Medium` (default), and `Large` — adjusts height and chevron trigger width (`32px`, `38px`, `42px`).
- **Disabled & empty items**: `Disabled="true"` dims the whole control to `52%` opacity and keeps the popover closed; if `Items` is `null` or empty, the chevron trigger is automatically disabled.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Whole-pill primary press**: pressing the primary button sets `data-primary-pressed="true"` on the outer group so the entire pill scales together (`120ms` in, `580ms` CSS spring release), while pressing the chevron trigger leaves the anchor stationary.
- **Label & icon morphing**: updating `Label` or `Icon` animates character differences via `TextMorph` (`TextMorphMatching.PrefixSuffix`), crossfades icons via `ArcBlurSwap`, and adjusts width smoothly with `ArcSpringWidth` (`ArcSpring.Morph`).
- **Staggered menu entrance**: under `ArcMotionLevel.Full`, opening the popover rotates the chevron `180deg` and staggers the first five `menuitem` entries (`0ms`, `35ms`, `70ms`, `105ms`, `140ms`) via `animate-arc-menu-item-in`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays all springs and menu staggers, **Reduced** uses short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Outer container carries `role="group"`, `data-variant`, and `data-state` (`open` / `closed`).
- The chevron button sets `aria-haspopup="menu"`, `aria-expanded` (`"true"` / `"false"`), and `aria-label` (`"{Label} more actions"` or `"More actions"` when `Label` is empty).
- The dropdown surface uses `role="menu"` and each item uses `role="menuitem"`, closing automatically when an enabled item is clicked or when `Escape` / outside click dismisses the popover.
- Both halves remain independently reachable via `Tab` / `Shift+Tab` and activate via `Enter` or `Space`.

## API reference

Public properties and callbacks on `SplitButton`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables both the primary action and chevron menu trigger and dims opacity to `52%`. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon displayed before `Label` inside the primary button half. |
| `Items` | `IReadOnlyList<SplitButtonItem>?` | `null` | Secondary menu items rendered inside the chevron popover; disables the chevron when `null` or empty. |
| `Label` | `string` | `""` | Primary button text (morphs smoothly when updated). |
| `Size` | `ControlSize` | `ControlSize.Medium` | Height and chevron width scale (`Small`, `Medium`, `Large`). |
| `Variant` | `ButtonVariant` | `ButtonVariant.Primary` | Visual style shared across both button halves (`Primary`, `Secondary`, `Danger`, `Ghost`, `Text`). |
| `OnPrimaryClick` | `Action<PointerEvent>?` | `null` | Callback invoked when the primary button half is activated. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer group element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered outer group element. |

## Supporting types

### `SplitButtonItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Menu item text displayed in the dropdown list. |
| `OnClick` | `Action?` | `null` | Callback invoked when the menu item is selected (after closing the menu). |
| `Icon` | `SvgDocument?` | `null` | Optional `16px` leading icon inside the menu row. |
| `IsDanger` | `bool` | `false` | Styles the row with danger ink and subtle danger hover fill for destructive actions. |
| `Disabled` | `bool` | `false` | Disables selection for this menu row and dims its opacity. |

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` | Solid foreground-filled pill for the primary call to action on a page or dialog. |
| `Secondary` | `1` | Outlined rounded pill (`rounded-pill`) suited to dense toolbars and table headers. |
| `Ghost` | `2` | Transparent borderless styling for low-emphasis inline split triggers. |
| `Danger` | `3` | Bordered surface with danger ink across the primary trigger. |
| `Text` | `4` | Unpadded inline trigger styling. |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` | `36px` control height with a `32px` chevron trigger half. |
| `Medium` | `1` | `44px` default control height with a `38px` chevron trigger half. |
| `Large` | `2` | `50px` control height with a `42px` chevron trigger half. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Menu trigger when all options have equal weight and there is no primary half.
- [Button](/arc/button): Single standalone action without secondary alternatives.
- [Button group](/arc/button-group): Related actions placed side by side with equal emphasis.
- [Segmented control](/arc/segmented-control): Persistent selection across mutually exclusive options.
- [Select](/arc/select): Form selector holding a chosen value rather than firing commands.

## Source

- `src/AwA.Arc.Primitives/Buttons/SplitButton.cs`
- NuGet package: `AwAUI.Arc`
