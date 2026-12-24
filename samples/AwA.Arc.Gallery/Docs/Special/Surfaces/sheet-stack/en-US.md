---
title: "Sheet stack"
summary: "Depth-scaled nested modal sheets and dialogs that keep lower levels visible, drag down to dismiss, and switch cleanly at a responsive breakpoint."
---

<Demo name="SheetStack" />

## When to use

`SheetStack` manages a short chain of nested modal panels—such as Account -> Profile -> Pick avatar—where each new level rises over the previous one while lower levels scale down by 5%, darken, and keep a thin strip of their top edge visible (`10px` for bottom sheets, `14px` for centered dialogs) so users always feel their depth and path back. Below `Breakpoint` (`640px` by default), levels present as bottom sheets up to `560px` wide with a drag grabber and rubber-band overshoot; at or above `Breakpoint`, the same declarations present as `440px` centered stacked dialogs.

- **Account and settings drill-downs**: short 2–3 level flows where each selection opens a focused child panel.
- **Filter panels with sub-pickers**: open a filter sheet, drill into a category or tag list, and pop right back.
- **Responsive mobile-to-desktop flows**: deliver bottom-sheet gestures on compact widths and centered stacked dialogs on wider screens from one `Sheets` list.
- **Critical confirmation steps**: set `IsDismissible = false` on a destructive confirmation level so dragging resists and springs back rather than accidentally dismissing.

## When not to use

- **Single modal prompt or form**: use [Dialog](/arc/dialog) when there is only one level.
- **Single bottom sheet with detent snap points**: use [Bottom sheet](/arc/bottom-sheet) for height-detent drawers like map panels or queues.
- **Long multi-step linear wizards**: checkout or onboarding sequences with numbered steps fit [Wizard](/arc/wizard) or [Multi-step form](/arc/multi-step-form).
- **Deep navigation (>3–4 levels)**: use route-based pages or [Drawer](/arc/drawer) with explicit breadcrumb navigation.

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
@using AwAUI.UI

<SheetStack IsContained="true" Sheets="@_sheets">
    <Content>
        <Button data-open-sheet="account">Open settings</Button>
    </Content>
</SheetStack>
```

### C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var stack = new SheetStack
{
    IsContained = true,
    Mode = SheetStackMode.Auto,
    Breakpoint = 640.0,
    Sheets =
    [
        new SheetStackSheet(
            Id: "account",
            Title: "Account",
            Subtitle: "Manage workspace access",
            NextSheetId: "profile",
            NextActionLabel: "Profile")
        {
            ContentBuilder = ctx => new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Text($"Depth: {ctx.Depth}, Mode: {ctx.ActualMode}"),
                    new AwA.Arc.Button { Attributes = { ["data-open-sheet"] = "profile" }, Children = [new Text("Edit profile")] },
                ],
            },
        },
        new SheetStackSheet(
            Id: "profile",
            Title: "Your profile",
            Subtitle: "Public display details")
        {
            BackLabel = "Details",
            IsDismissible = true,
            Footer = new AwA.Arc.Button { Variant = ButtonVariant.Primary, Children = [new Text("Save changes")] },
        },
    ],
    StackChanged = args => eventLog.Add($"{string.Join(" -> ", args.NewStack)} ({args.Reason})"),
};
```

### Anatomy, triggers, and events

1. **Scrim & host**: covers the viewport via `Portal` by default, or stays clipped inside the control's `CornerRadius` when `IsContained = true` (or when `Content` and `Children` are omitted). Clicking the scrim pops the top level.
2. **Header, body & footer**: displays a left back pill (from level 2 upward, labeled by the previous level's `BackLabel` or `Title`), centered `Title` + optional `Description`, and circular close button (`Labels.Close` on 1 sheet, `Labels.CloseAll` on 2+ sheets). Long body content scrolls independently while the header and optional right-aligned `Footer` remain fixed.
3. **Declarative & imperative control**: add `data-open-sheet="<id>"` to any descendant button to push a sheet declaratively, bind `Stack` (`IReadOnlyList<string>`), or call `Push(id)`, `Pop()`, `PopTo(id)`, `Close()`, and `SetStack(ids)` via `OnReady`. Intercept pushes with cancelable `Pushing` (`SheetStackPushingEventArgs`) and observe transitions via `StackChanged` (`SheetStackChangedEventArgs`).
4. **Opting elements out of drag**: `<input>`, `<textarea>`, `<select>`, sliders (`role="slider"`), and any element with `data-sheet-drag-excluded="true"` keep their own pointer interactions without starting a sheet drag.

### Design tokens

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Stacked depth springs**: bottom sheets rise on critically damped/near-critical springs (`ω 12, ζ 0.945`) while lower sheets scale down by `5%` per level, darken, and shift upward (`ω 12.3, ζ 0.99`); dialogs fade in over `195ms` from `0.97×` scale and `18px` offset.
- **Drag & rubber-band physics**: dragging the top sheet downward follows 1:1 after `6px` travel and dismisses past `35% + 24px` height or on a downward flick faster than `450 px/s`; upward drags and `IsDismissible = false` levels stretch with rubber-band resistance and spring back cleanly.
- **Motion levels**: honors `MotionLevel` or `ArcThemeManager.MotionLevel`. Under **Reduced**, sheets crossfade in place (~`210ms` in, `140ms` out) without scaling or sliding while drag dismissal still tracks the pointer; under **Off**, all stack changes snap immediately.

## Accessibility and keyboard

- Each active top sheet acts as a modal dialog named by `Title` (with `Description` exposed for assistive text) while lower levels are inert (`pointer-events-none`, skipped by `Tab`, hidden from screen readers).
- Opening moves focus into the top level and wraps `Tab` navigation cleanly inside it; closing restores focus to the trigger that opened the sheet.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Cycles focus forward and backward through focusable controls inside the top sheet. |
| `Enter` / `Space` | Activates the focused trigger, back pill, close button, or footer action. |
| `Escape` | Closes only the top sheet in the stack and returns focus to its opener. |

## API reference

Public properties and callbacks on `SheetStack`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Breakpoint` | `double` | `640` | Width in logical pixels at or above which `SheetStackMode.Auto` switches from bottom sheets to centered dialogs. |
| `CornerRadius` | `double?` | `null` | Optional container corner radius in pixels when contained (defaults to `RadiusSurface`). |
| `IsContained` | `bool` | `false` | When `true`, renders scrim and sheets clipped inside the control's bounds instead of a window `Portal`. |
| `Labels` | `SheetStackLabels` | `Default` | Customizable and localized close, close-all, and back button accessible labels. |
| `MinHeight` | `double?` | `null` | Optional minimum height in logical pixels for the container stage. |
| `Mode` | `SheetStackMode` | `Auto` | Presentation mode (`Auto`, `Dialog`, or `Sheet`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `DefaultStack` | `IReadOnlyList<string>?` | `null` | Initial open sheet ids (bottom first) in uncontrolled mode. |
| `Sheets` | `IReadOnlyList<SheetStackSheet>?` | `null` | Declared sheet definitions each identified by a unique `Id`. |
| `Stack` | `IReadOnlyList<string>?` | `null` | Controlled list of open sheet ids (bottom first); `null` enables internal state management. |
| `Content` | `Node?` | `null` | Underlying page content rendered beneath the modal sheet layer. |
| `OnReady` | `Action<SheetStack>?` | `null` | Invoked on mount with the component instance for calling `Push`, `Pop`, `PopTo`, `Close`, or `SetStack`. |
| `OnStackChanged` | `Action<IReadOnlyList<string>>?` | `null` | Legacy callback raised with the updated open stack ids whenever the stack changes. |
| `Pushing` | `Action<SheetStackPushingEventArgs>?` | `null` | Cancelable pre-push callback; set `Cancel = true` to prevent opening the sheet. |
| `StackChanged` | `Action<SheetStackChangedEventArgs>?` | `null` | Detailed callback raised on stack updates with `OldStack`, `NewStack`, and `SheetStackChangeReason`. |
| `Children` | `NodeList?` | `null` | Child nodes displayed underneath the sheet layer when `Content` is `null`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActualMode` | `SheetStackMode` | `Sheet` | Read-only resolved presentation mode (`Sheet` or `Dialog`). |
| `CurrentStack` | `IReadOnlyList<string>` | `[]` | Read-only list of currently open sheet ids, bottom first. |
| `IsDragging` | `bool` | `false` | Read-only indicator that the top sheet is currently being dragged. |
| `IsOpen` | `bool` | `false` | Read-only indicator that at least one sheet is open. |

Public methods: `Push(string id)`, `Pop()`, `PopTo(string id)`, `Close()`, `Clear()`, `SetStack(IReadOnlyList<string> ids)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full rise/fall springs, depth scaling, darkening, and velocity-preserving interruptions. |
| `Reduced` | `1` | Reduced motion: crossfades sheets in place (`~210ms` in, `140ms` out) without scaling or sliding. |
| `Off` | `2` | Disables all motion and opens/closes sheet levels immediately. |

### `SheetStackMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Bottom sheets below `Breakpoint`, switching to `440px` centered dialogs at or above `Breakpoint`. |
| `Dialog` | `1` | Always renders as `440px` centered stacked dialogs. |
| `Sheet` | `2` | Always renders as bottom-anchored sheets (up to `560px` wide) with a top grabber. |

### `SheetStackChangeReason` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Push` | `0` | A new sheet id was pushed onto the stack via trigger or `Push(id)`. |
| `Back` | `1` | User activated the top sheet's back pill button. |
| `Close` | `2` | User activated the close button while one sheet was open. |
| `CloseAll` | `3` | User activated the close button while multiple sheets were open, closing the whole stack. |
| `Escape` | `4` | User pressed `Escape` to close the top sheet. |
| `ScrimPress` | `5` | User clicked the backdrop scrim or visible edge of a lower sheet. |
| `Drag` | `6` | User dragged or flicked the top sheet past the dismiss threshold. |
| `Programmatic` | `7` | Stack changed via `Pop()`, `PopTo()`, `Close()`, `Clear()`, `SetStack()`, or `Stack` property. |

### `SheetStackChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStack` | `IReadOnlyList<string>` | `—` | Open sheet ids before the transition, ordered bottom first. |
| `NewStack` | `IReadOnlyList<string>` | `—` | Open sheet ids after the transition, ordered bottom first. |
| `Reason` | `SheetStackChangeReason` | `—` | User or programmatic trigger that caused the change. |

### `SheetStackContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SheetId` | `string` | `—` | Identifier of the sheet currently being built. |
| `Depth` | `int` | `—` | Stack depth below the top sheet (`0` for the active top sheet). |
| `IsTop` | `bool` | `—` | Whether this sheet is currently the interactive top sheet. |
| `ActualMode` | `SheetStackMode` | `—` | Current resolved presentation mode (`Sheet` or `Dialog`). |

### `SheetStackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Close` | `string` | `"Close"` | Accessible label for the close button when a single sheet is open. |
| `CloseAll` | `string` | `"Close all"` | Accessible label for the close button when two or more sheets are open. |
| `BackName` | `Func<string, string>` | `label => label` | Delegate formatting the back button's accessible name from the target level's `BackLabel` or `Title`. |

### `SheetStackPushingEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier of the sheet about to open (inherits `CancelEventArgs.Cancel`). |
| `Trigger` | `object?` | `null` | Element that triggered the push, or `null` when invoked programmatically. |

### `SheetStackSheet` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier referenced by `Stack`, `Push(id)`, and `data-open-sheet`. |
| `Title` | `string` | `—` | Header title shown in the center of the sheet bar. |
| `Subtitle` | `string` | `""` | Secondary line rendered beneath `Title` in default header layouts. |
| `NextSheetId` | `string?` | `null` | Optional next sheet id used by default preview action buttons. |
| `NextActionLabel` | `string?` | `null` | Optional button label paired with `NextSheetId`. |
| `Description` | `string?` | `null` | Optional centered subtitle beneath the header exposed as accessible help text. |
| `BackLabel` | `string?` | `null` | Label shown on the back pill of a child sheet opened above this level (defaults to `Title`). |
| `IsDismissible` | `bool` | `true` | Enables downward drag/flick dismissal (`false` applies rubber-band resistance while keeping buttons, `Escape`, and scrim active). |
| `Content` | `Node?` | `null` | Static body node rendered inside the scrollable body area. |
| `ContentBuilder` | `Func<SheetStackContext, Node>?` | `null` | Dynamic body builder receiving `SheetStackContext`. |
| `Footer` | `Node?` | `null` | Static footer node pinned below the scrolling body and aligned right. |
| `FooterBuilder` | `Func<SheetStackContext, Node>?` | `null` | Dynamic footer builder receiving `SheetStackContext`. |

## Related

- [Bottom sheet](/arc/bottom-sheet): Standalone bottom panel with configurable height detents.
- [Dialog](/arc/dialog): Single-level modal dialog for focused prompts and forms.
- [Drawer](/arc/drawer): Side slide-over panel for navigation or inspector details.
- [Control center](/arc/control-center): Fixed-size quick-settings tile grid with single-level in-panel details.
- [Wallet stack](/arc/wallet-stack): Interactive vertical stack of layered pass and payment cards.

## Source

- `src/AwA.Arc.Special.Surfaces/Surfaces/SheetStack.cs`
- NuGet package: `AwAUI.Arc.Special`
