---
title: "Orbit menu"
summary: "A radial orbital menu fanning three to six actions along an arc around a round trigger. Press, drag in an action's angular sector, and release to fire in one gesture—or tap to keep the arc open."
---

<Demo name="OrbitMenu" />

## When to use

`OrbitMenu` places three to six one-step actions for a single object behind a 56 px circular trigger. Pressing the trigger deploys the satellite actions outward along a curved arc (`Radius` 104 px, `SpreadDegrees` 150°, `DirectionDegrees` -90° straight up by default): users can drag past 34 px in any action's angular direction and release to fire it in one fluid gesture, or short-tap to leave the arc open for hovering and clicking. A frosted-glass pill between the trigger and the arc announces the targeted action (or `CancelText` when dragging away), and firing an action morphs the trigger glyph into a confirmation checkmark while showing `DoneText` in the pill.

- **Single-object quick verbs**: favorite, share, copy link, edit, or delete on a photo, note, card, or message.
- **Touch and mobile gestures**: one press-drag-release motion is faster than opening a menu and tapping again.
- **Floating radial launchers**: compact circular triggers surrounded by open canvas space.

## When not to use

- **Long action lists or unfamiliar labels**: use [Dropdown menu](/arc/dropdown-menu) or [Context menu](/arc/context-menu) when users must read full text labels before choosing.
- **Persistent active tools or modes**: use [Tool dock](/arc/tool-dock) when the selected tool stays active.
- **Inline forms or text input**: use [Action morph](/arc/action-morph) when the chosen action needs fields or options.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Surfaces controls once at startup:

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

<OrbitMenu Label="Note actions"
           DirectionDegrees="-90"
           SpreadDegrees="150"
           Radius="104"
           Actions="@(new OrbitMenuAction[]
           {
               new() { Id = "pin", Label = "Pin", DoneText = "Pinned", Glyph = ArcIcons.Pin },
               new() { Id = "send", Label = "Send", DoneText = "Sent", Glyph = ArcIcons.Send },
               new() { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger }
           })" />
```

### C#

```csharp
using AwA.Arc.Special;

var orbit = new OrbitMenu
{
    Label = "Photo actions",
    DirectionDegrees = -90.0,
    SpreadDegrees = 180.0,
    Radius = 104f,
    OnActionInvoked = (action, index) => Console.WriteLine($"Fired {action.Label} (#{index})"),
    OnOpenChange = open => Console.WriteLine($"Orbit open: {open}"),
};
```

### Directional aiming, placement, and tones

- **Angular aiming vs. tapping**: once a drag moves more than `34 px` from the trigger center, targeting locks onto whichever enabled action sits closest in angle—even before reaching the arc—gliding the selection lens beneath it and pulling nearby satellites toward the pointer via quartic magnetic pull. Releasing fires the target; releasing near the center, far outside the arc, or after hovering into empty space cancels cleanly. A quick tap keeps the arc open.
- **Placement angles**: `DirectionDegrees` sets the arc heading clockwise from right (`-90` up, `0` right, `90` down, `180` left), `SpreadDegrees` sets angular span (`150` default; `360` distributes evenly around a full ring), and `Radius` sets orbit distance (`104 px` default, clamped `[48, 220]`).
- **Tones & commands**: set `Tone = OrbitMenuActionTone.Danger` for destructive actions (rendered in danger color with a danger-tinted lens) and wire `Command` / `CommandParameter` or `OnActionInvoked`. Imperative helpers `Open()`, `Close()`, `Toggle()`, and `ExpireDone()` are also available.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Opening deploys actions along swirling arcs on springs staggered `35 ms` apart, growing from 40% while clearing launch blur; closing retracts in reverse order. A thin curved track draws outward behind the actions.
- The selection lens glides along the arc on a spring between targeted actions, nearby satellites pull magnetically toward mouse/pen pointers, the 3-line trigger glyph morphs smoothly between ellipsis, close (`×`), and confirmation check (`✓`), and the frosted-glass pill springs in width with BlurSwap text—all rendered on `DrawingSurface` with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** enables swirling spring deployment, magnetic pull, gliding lens, morphing glyph, and pill blur-swaps; **Reduced** fades actions and pill in place without swirl or magnetic pull; **Off** appears and disappears immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Actions open / close | Staggered swirl, scale, and launch blur on springs | Opacity fade in place | Instant show / hide |
| Selection lens | Glides along arc on spring | Jumps and fades | Jumps immediately |
| Nearby actions | Magnetic pull and swell (mouse/pen) | Grow only | Grow only |
| Trigger glyph | 3-line spring morph (ellipsis ↔ × ↔ ✓) | Changes at once | Changes at once |
| Label pill | Springs in width with BlurSwap text | Crossfades in place | Instant |

## Accessibility and keyboard

- The trigger button uses `aria-label` from `Label`, `aria-haspopup="menu"`, and `aria-expanded`; open actions render as `role="menuitem"` buttons named by `action.Label`, while closed actions are omitted from the tree.
- Keyboard focus moves the selection lens and updates the frosted label pill to name the focused action.
- With `Announces="true"` (default), firing an action writes `DoneText` (or `Label`) to a polite live region (`aria-live="polite"`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Toggles the arc; opening focuses the first enabled action. |
| Arrow keys (on closed trigger) | Opens the arc and focuses the first action (or the last action on `ArrowUp`). |
| `ArrowRight` / `ArrowDown` | Moves to the next enabled action, wrapping at the end. |
| `ArrowLeft` / `ArrowUp` | Moves to the previous enabled action, wrapping at the start. |
| `Home` / `End` | Jumps to the first or last enabled action. |
| `Enter` / `Space` (on action) | Invokes the focused action, shows confirmation, and returns focus to the trigger. |
| `Escape` | Folds the arc and returns focus to the trigger. |
| `Tab` / `Shift+Tab` | Folds the arc and moves focus to the next or previous control. |

## Responsive behavior

- The `56 px` trigger and `46 px` action satellites stay full size across desktop and touch screens.
- Touch gestures support full press-drag-release aiming without magnetic pointer lean. Because the arc draws outside the `56 × 56 px` layout box without automatic viewport clamping, aim `DirectionDegrees` toward open screen interior and leave `Radius + 30 px` of clearance.

## API reference

Public properties, callbacks, and methods on `OrbitMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Actions` | `IReadOnlyList<OrbitMenuAction>?` | `null` | Satellite actions arrayed along the arc; defaults to a 5-action sample set when null or empty. |
| `IsOpen` | `bool?` | `null` | Controlled open state; leave `null` for uncontrolled disclosure. |
| `DefaultOpen` | `bool` | `false` | Initial open state when `IsOpen` is `null`. |
| `Radius` | `float` | `104` | Distance from trigger center to each action's resting center in logical pixels (clamped `[48, 220]`). |
| `SpreadDegrees` | `double` | `150` | Angular span of the arc in degrees (`360` distributes evenly round a full circle). |
| `DirectionDegrees` | `double` | `-90` | Heading angle the arc faces in degrees clockwise from right (`-90` = straight up). |
| `Label` | `string` | `"Actions"` | Accessible name of the trigger and menu; also shown in the pill when open with no active target. |
| `CancelText` | `string` | `"Release to cancel"` | Pill hint shown while dragging away from all action sectors. |
| `IsDisabled` | `bool` | `false` | Disables the trigger (dims to `0.45` opacity) and closes any open arc. |
| `Announces` | `bool` | `true` | Announces action confirmations through a polite live region. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether pressing outside an open arc closes it automatically. |
| `OnActionInvoked` | `Action<OrbitMenuAction, int>?` | `null` | Invoked when an action fires via drag-release, click, or keyboard. |
| `OnOpenChange` | `Action<bool>?` | `null` | Invoked whenever the arc opens or closes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `OrbitMenuAction` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Stable application identifier for the action. |
| `Label` | `string` | `""` | Name shown in the frosted label pill while targeted and exposed as `aria-label`. |
| `DoneText` | `string?` | `null` | Confirmation text shown in the pill and live announcement after firing (falls back to `Label`). |
| `Glyph` | `SvgDocument?` | `null` | Vector icon drawn inside the 46 px satellite circle. |
| `Tone` | `OrbitMenuActionTone` | `OrbitMenuActionTone.Neutral` | Semantic tone (`Neutral` or `Danger` for destructive actions). |
| `IsEnabled` | `bool` | `true` | Controls whether the action can be targeted or invoked. |
| `IsVisible` | `bool` | `true` | Controls whether the action appears along the arc. |
| `Command` | `ICommand?` | `null` | Optional `ICommand` executed when the action fires. |
| `CommandParameter` | `object?` | `null` | Parameter passed to `Command.CanExecute` and `Command.Execute`. |
| `Tag` | `object?` | `null` | Arbitrary user payload attached to the action. |

### `OrbitMenuActionTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Foreground neutral ink and inverted selection lens. |
| `Danger` | `1` | Danger semantic fill and danger-tinted lens for destructive actions. |

## Related

- [Gooey menu](/arc/gooey-menu): Linear liquid-bridged action bubbles budding from a round trigger.
- [Action morph](/arc/action-morph): Corner trigger that reshapes into a menu and inline composer form.
- [Dropdown menu](/arc/dropdown-menu): Labeled menu list for larger or unfamiliar command sets.
- [Context menu](/arc/context-menu): Secondary right-click action menu anchored to an object.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/OrbitMenu.cs`
- NuGet package: `AwAUI.Arc.Special`
