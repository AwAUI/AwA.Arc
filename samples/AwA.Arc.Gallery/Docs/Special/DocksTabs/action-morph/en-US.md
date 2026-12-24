---
title: "Action morph"
summary: "A 56 × 56 corner quick-entry button that springs into a 256 px menu of actions, reshapes the same surface into a 320 px inline composer form, and folds back into a success checkmark after saving."
---

<Demo name="ActionMorph" />

## When to use

`ActionMorph` keeps two to four frequent create actions — such as adding a to-do, note, or event — one click away inside a compact 56 × 56 round corner button. Rather than opening a separate modal window, the trigger surface itself springs open into a quick-action menu (`256 px` wide), and selecting an action slides that same surface into a `320 px` inline composer with a title, single-line or multiline input, optional gliding radio choices, and an async submit button. Draft text and choices persist per action across Back, collapse, and outside clicks until submitted; once `SubmitHandler` succeeds, the form folds back into the button, fills with the success color, and strokes an animated checkmark before resetting after `ResetAfter` (`1600 ms` default).

- **In-context quick capture**: creating a to-do, quick note, or calendar item while keeping the surrounding list visible.
- **Two to four frequent entry types**: daily create actions that deserve a dedicated corner trigger instead of nested navigation.
- **Compact or mobile viewports**: a corner-anchored inline composer occupies far less space than a full dialog.

## When not to use

- **Multi-field forms or complex editors**: use [Dialog](/arc/dialog) or [Drawer](/arc/drawer) when an item requires several inputs or validation rules.
- **Immediate parameterless commands**: use [Dropdown menu](/arc/dropdown-menu) or [Orbit menu](/arc/orbit-menu) when actions run without typed text.
- **Single-button save feedback**: use [Action button](/arc/action-button) when an existing form or inline control only needs busy and done states.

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

<ActionMorph Label="Create"
             Corner="ActionMorphCorner.End"
             Actions="@(new ActionMorphAction[]
             {
                 new()
                 {
                     Id = "todo",
                     Label = "To-do",
                     Description = "Something to finish",
                     Glyph = ArcIcons.ListTodo,
                     Shortcut = "d",
                     Title = "New to-do",
                     Placeholder = "What needs to get done?",
                     ChoicesLabel = "When",
                     Choices = ["Today", "This week", "Someday"],
                     DefaultChoice = "Today",
                     SubmitLabel = "Add to-do",
                     SuccessLabel = "To-do added"
                 },
                 new()
                 {
                     Id = "note",
                     Label = "Note",
                     Glyph = ArcIcons.FileText,
                     Shortcut = "n",
                     Title = "New note",
                     IsMultiline = true,
                     SubmitLabel = "Save note",
                     SuccessLabel = "Note saved"
                 }
             })" />
```

### C#

```csharp
using AwA.Arc.Special;

var morph = new ActionMorph
{
    Label = "Create",
    Corner = ActionMorphCorner.End,
    ResetAfter = TimeSpan.FromMilliseconds(1800),
    SubmitHandler = async (submission, ct) =>
    {
        await SaveEntryAsync(submission.Action.Id, submission.Text, submission.Choice, ct);
    },
    OnSubmit = submission => Console.WriteLine($"Saved {submission.Action.Id}: {submission.Text}"),
};
```

### Async submission, validation, and imperative control

- **`SubmitHandler`**: awaits `Func<ActionMorphSubmission, CancellationToken, Task>`. While running, the submit button swaps to a spinner with `BusyLabel`, the field becomes read-only, and navigating back or collapsing cancels the `CancellationToken`. Throwing keeps the composer open with its draft intact and shows `ErrorMessage` alongside a stiff-spring field shake.
- **Empty validation**: submitting whitespace marks the field `aria-invalid="true"`, triggers a sideways shake, and displays the action's `EmptyHint` (or the component's `EmptyHint`). Typing clears the error state automatically.
- **Corner and anchor**: `Corner` defaults to `ActionMorphCorner.End` (bottom-right, growing upward and leftward); set `Corner="ActionMorphCorner.Start"` for bottom-left, or set `Anchor` explicitly (`TopLeft`, `TopRight`, `Center`, etc.).
- **Imperative methods**: `Expand()`, `Collapse()`, `OpenComposer(actionOrIndex)`, and `Back()` drive transitions programmatically alongside two-way `IsExpanded` / `OnExpandedChange`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- One persistent surface houses all three faces (`Button`, `Menu`, `Composer`), morphing width, corner radius, fill, hairline, and shadow elevation smoothly on `DrawingSurface` with zero per-frame DOM rebuilds (`GrowSpring` 0.46 s when expanding, `FoldSpring` 0.38 s when folding back).
- Entering faces sharpen from a `4 px` blur: button-to-panel transitions scale from 90% at the anchored corner, whereas Menu ↔ Composer swaps slide directionally. Menu rows stagger upward by 35 ms with a gliding hover/focus highlight pill, and radio choices glide a thumb pill between options.
- After submission succeeds, the form shrinks into the success-tinted button and strokes the checkmark progressively; after `ResetAfter`, the check fades and rotates back into `+`.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevel`): **Full** drives all surface springs, blur swaps, shakes, and stroke animations; **Reduced** crossfades faces over `100–160 ms` without blur, slide, scale, or shake; **Off** snaps immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Surface size & radius | Morph springs (`0.46 s` / `0.38 s`) | Jumps to target size | Jumps immediately |
| Face transitions | Fade, blur, and corner scale or directional slide | `100–160 ms` opacity crossfade | Instant swap |
| Menu row reveal | `35 ms` staggered rise | All rows at once | All rows at once |
| Empty/error shake | Stiff horizontal shake | None | None |
| Success checkmark | Progressive stroke draw | Fades in | Shown immediately |

## Accessibility and keyboard

- The trigger button uses `aria-label` from `Label` (appending `SuccessLabel` after submission), `aria-haspopup="menu"`, and `aria-expanded`, paired with a polite live region (`aria-live="polite"`) announcing confirmations and validation errors.
- The menu exposes `role="menu"` with `role="menuitem"` rows; the composer exposes `role="group"`, an `aria-label`-tagged input with `aria-invalid="true"` when validation fails, and a `role="radiogroup"` with `role="radio"` and `aria-checked` for choices.
- Focus moves cleanly into the newly opened face (first menu item or composer input) and returns to the trigger when collapsed.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` (on trigger) | Expands the menu and focuses the first action row. |
| `ArrowUp` / `ArrowDown` (in menu) | Moves across menu rows, wrapping at both ends. |
| `Home` / `End` (in menu) | Jumps to the first or last menu action. |
| Action `Shortcut` letter (in menu) | Opens that action's composer immediately. |
| `Enter` (single-line field) | Submits the composer. |
| `Ctrl+Enter` / `Cmd+Enter` (multiline field) | Submits the composer (`Enter` inserts a newline). |
| `ArrowLeft` / `ArrowRight` (in choices) | Selects the previous or next radio choice. |
| `Escape` | Steps one level back (`Composer` → `Menu` → `Button`). |

## Responsive behavior

- The collapsed root reserves only a `56 × 56 px` layout footprint; expanded faces (`256 px` menu, `320 px` composer) cap cleanly to `viewportWidth - 32 px` so even a `320 px` mobile viewport displays them unclipped.
- Hover tints apply only to mouse and pen pointers, never lingering on touch taps.

## API reference

Public properties, callbacks, and methods on `ActionMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Actions` | `IReadOnlyList<ActionMorphAction>?` | `null` | Quick actions rendered as menu rows; defaults to a 3-action planner set when null or empty. |
| `Label` | `string` | `"Create"` | Accessible name of the trigger button and heading of the menu. |
| `Corner` | `ActionMorphCorner` | `ActionMorphCorner.End` | Bottom corner holding the trigger (`End` = bottom-right, `Start` = bottom-left). |
| `Anchor` | `ActionMorphAnchor` | `ActionMorphAnchor.Auto` | Optional explicit anchor alignment overriding `Corner`. |
| `ResetAfterMs` | `int` | `1600` | Milliseconds the success checkmark stays visible before returning to `+`. |
| `ResetAfter` | `TimeSpan?` | `null` | Optional `TimeSpan` override for `ResetAfterMs`. |
| `SubmitHandler` | `Func<ActionMorphSubmission, CancellationToken, Task>?` | `null` | Optional async save handler; throwing preserves the draft and shows `ErrorMessage` with a shake. |
| `IsExpanded` | `bool?` | `null` | Optional controlled expanded state (`Menu` or `Composer` when true, `Button` when false). |
| `CloseLabel` | `string` | `"Close"` | Accessible label of the menu and composer close buttons. |
| `BackLabel` | `string` | `"Back"` | Accessible label of the composer's back button. |
| `BusyLabel` | `string` | `"Saving"` | Label shown beside the spinner while `SubmitHandler` is running. |
| `ErrorMessage` | `string` | `"Not saved. Try again."` | Error text shown beneath the input when `SubmitHandler` throws. |
| `EmptyHint` | `string` | `"Write something first"` | Fallback validation hint when submitting an empty input and the action omits `EmptyHint`. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the expanded surface collapses it back to the button. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnSubmit` | `Action<ActionMorphSubmission>?` | `null` | Invoked after a submission is accepted. |
| `OnExpandedChange` | `Action<bool>?` | `null` | Invoked whenever the expanded state changes (`true` on expand, `false` on collapse). |
| `OnExpanded` | `Action?` | `null` | Invoked when the surface expands from the button. |
| `OnCollapsed` | `Action?` | `null` | Invoked when the surface folds back into the button. |
| `OnReady` | `Action<ActionMorph>?` | `null` | Invoked on mount with the component instance for imperative control. |
| `View` | `ActionMorphView` | `—` | Read-only current face (`Button`, `Menu`, or `Composer`). |
| `CurrentAction` | `ActionMorphAction?` | `—` | Read-only currently open composer action, or `null` when not in `Composer`. |
| `IsSubmitting` | `bool` | `—` | Read-only flag indicating whether `SubmitHandler` is currently running. |
| `IsSuccess` | `bool` | `—` | Read-only flag indicating whether the post-submit checkmark is showing. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ActionMorphAction` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | Application identifier for distinguishing submitted actions. |
| `Label` | `string` | `""` | Primary menu row label. |
| `Description` | `string?` | `null` | Optional secondary description shown below `Label` in the menu. |
| `Glyph` | `SvgDocument?` | `null` | Optional stroked 24 × 24 icon shown beside the menu row. |
| `Shortcut` | `string?` | `null` | Optional single-character shortcut keycap and menu accelerator. |
| `Title` | `string?` | `null` | Composer heading and input `aria-label`; defaults to `Label`. |
| `Placeholder` | `string?` | `null` | Input placeholder text in the composer. |
| `IsMultiline` | `bool` | `false` | Renders a multiline `TextArea` instead of a single-line `Input`. |
| `ChoicesLabel` | `string?` | `null` | Optional heading and `aria-label` above the composer radio group. |
| `Choices` | `IReadOnlyList<string>` | `[]` | Optional choice labels rendered as a gliding segmented radio strip. |
| `DefaultChoice` | `string?` | `null` | Initial selected choice; falls back to the first entry in `Choices`. |
| `SubmitLabel` | `string` | `"Save"` | Text on the composer's primary submit pill button. |
| `SuccessLabel` | `string` | `"Saved"` | Live announcement and button label suffix appended on success. |
| `EmptyHint` | `string?` | `null` | Per-action validation message shown when submitted empty. |
| `Tag` | `object?` | `null` | Arbitrary user payload attached to the action. |

### `ActionMorphSubmission` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `ActionMorphAction` | `—` | The `ActionMorphAction` whose composer was submitted. |
| `Text` | `string` | `—` | Trimmed input text entered by the user. |
| `Choice` | `string?` | `—` | Selected choice string, or `null` if the action defines no `Choices`. |

### `ActionMorphCorner` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `End` | `0` | Bottom-right corner (default): expands upward and leftward. |
| `Start` | `1` | Bottom-left corner: expands upward and rightward. |

### `ActionMorphAnchor` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Follows `Corner` (`End` = bottom-right, `Start` = bottom-left). |
| `BottomRight` | `1` | Pinned to bottom-right; grows upward and leftward. |
| `BottomLeft` | `2` | Pinned to bottom-left; grows upward and rightward. |
| `TopRight` | `3` | Pinned to top-right; grows downward and leftward. |
| `TopLeft` | `4` | Pinned to top-left; grows downward and rightward. |
| `Center` | `5` | Centered on the trigger; expands symmetrically in all directions. |

### `ActionMorphView` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Button` | `0` | The collapsed 56 × 56 round trigger button (`+` or success checkmark). |
| `Menu` | `1` | The quick-action menu with gliding row highlight and shortcut keycaps. |
| `Composer` | `2` | The inline composer form for a single action. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full surface morph springs, blur swaps, shakes, and stroke animations. |
| `Reduced` | `1` | Reduced motion: quick opacity fades without blur, slide, scale, or shake. |
| `Off` | `2` | Snaps immediately between faces without animation. |

## Related

- [Orbit menu](/arc/orbit-menu): Fans one-step actions along a radial arc without an inline composer.
- [Gooey menu](/arc/gooey-menu): Liquid-bridged floating action bubbles extending in a line.
- [Dropdown menu](/arc/dropdown-menu): Standard labeled command menu.
- [Dialog](/arc/dialog): Modal surface for multi-field forms.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ActionMorph.cs`
- NuGet package: `AwAUI.Arc.Special`
