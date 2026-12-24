---
title: "Action morph"
summary: "Morphing toolbar pill expanding from icon into contextual actions."
---

<Demo name="ActionMorph" />

## When to use

`ActionMorph` — Morphing toolbar pill expanding from icon into contextual actions.

- Use when you need morphing toolbar pill expanding from icon into contextual actions.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`ActionMorph` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Morphing toolbar pill expanding from icon into contextual actions.
- A corner quick-entry button matching official Arc `ActionMorph` 1:1: a 56 × 56 round button that springs into a 256 px quick-action menu with a gliding highlight and staggered row reveal, reshapes into a 320 px inline composer (preserving per-action drafts, single-line or multiline input, gliding radio choices, async busy spinner, and stiff-spring validation shake), and folds back into the button with a progressive stroke-drawn checkmark.
- All continuous animations run via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `menu`, `menuitem`, `radio`, `radiogroup`.
- **ARIA attributes**: `aria-checked`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `ActionMorph`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Anchor` | `ActionMorphAnchor` | `ActionMorphAnchor.Auto` | Optional explicit anchor alignment overriding Corner. |
| `BackLabel` | `string` | `"Back"` | Accessible name of the composer's back button (default `"Back"`). |
| `BusyLabel` | `string` | `"Saving"` | Text shown beside the spinner while SubmitHandler runs (default `"Saving"`). |
| `CloseLabel` | `string` | `"Close"` | Accessible name of the close buttons (default `"Close"`). |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the expanded surface collapses it (default `true`). |
| `Corner` | `ActionMorphCorner` | `ActionMorphCorner.End` | The bottom corner holding the button (End = bottom-right, Start = bottom-left). |
| `EmptyHint` | `string` | `"Write something first"` | Shown under an empty field on submit when the action specifies no EmptyHint. |
| `ErrorMessage` | `string` | `"Not saved. Try again."` | Shown under the field when SubmitHandler throws (default `"Not saved. Try again."`). |
| `IsExpanded` | `bool?` | `null` | Optional controlled expanded state. |
| `Label` | `string` | `"Create"` | The button's accessible name and the menu's title (default `"Create"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to theme MotionLevel). |
| `ResetAfter` | `TimeSpan?` | `null` | Optional TimeSpan override for ResetAfterMs (mirrors official `ResetAfter`). |
| `ResetAfterMs` | `int` | `1600` | Milliseconds the success checkmark stays on the button before returning to `+` (default 1600 ms). |
| `Actions` | `IReadOnlyList<ActionMorphAction>?` | `null` | The actions shown as menu rows; defaults to a 3-action planner set when null or empty. |
| `OnCollapsed` | `Action?` | `null` | Invoked when the surface folds back into the button. |
| `OnExpanded` | `Action?` | `null` | Invoked when the surface expands from the button. |
| `OnExpandedChange` | `Action<bool>?` | `null` | Invoked whenever the expanded state changes (`true` on expand, `false` on collapse). |
| `OnReady` | `Action<ActionMorph>?` | `null` | Invoked with this component instance on mount for imperative control. |
| `OnSubmit` | `Action<ActionMorphSubmission>?` | `null` | Invoked after a submission is accepted. |
| `SubmitHandler` | `Func<ActionMorphSubmission, CancellationToken, Task>?` | `null` | Optional async save handler. While running, the submit button swaps to a spinner and BusyLabel; throwing keeps the composer open with its draft and displays ErrorMessage with a shake. Going back or collapsing cancels the token. |
| `Class` | `string?` | `null` | Additional classes merged onto the root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentAction` | `ActionMorphAction?` | `not extracted` | Currently open composer action, or null when not in composer view. |
| `IsSubmitting` | `bool` | `not extracted` | Read-only is submitting state exposed by the component. |
| `IsSuccess` | `bool` | `not extracted` | Read-only is success state exposed by the component. |
| `View` | `ActionMorphView` | `not extracted` | Read-only view state exposed by the component. |

## Supporting types

### `ActionMorphAction` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | The button's accessible name and the menu's title (default `"Create"`). |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Glyph` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `Title` | `string?` | `—` | Display title shown in the UI. |
| `Placeholder` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsMultiline` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ChoicesLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `Choices` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `DefaultChoice` | `string?` | `—` | Text data supplied by the consuming application. |
| `SubmitLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `SuccessLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `EmptyHint` | `string?` | `—` | Shown under an empty field on submit when the action specifies no EmptyHint. |
| `Tag` | `object?` | `—` | Structured data supplied by the consuming application. |

### `ActionMorphAnchor` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Follows Corner (End = bottom-right, Start = bottom-left). |
| `BottomRight` | `1` | Pinned to bottom-right; grows upward and leftward. |
| `BottomLeft` | `2` | Pinned to bottom-left; grows upward and rightward. |
| `TopRight` | `3` | Pinned to top-right; grows downward and leftward. |
| `TopLeft` | `4` | Pinned to top-left; grows downward and rightward. |
| `Center` | `5` | Centered on the trigger; expands symmetrically in all directions. |

### `ActionMorphCorner` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `End` | `0` | Bottom-right (default): the surface grows up and to the left. |
| `Start` | `1` | Bottom-left: the surface grows up and to the right. |

### `ActionMorphSubmission` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `ActionMorphAction` | `—` | Structured data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Choice` | `string?` | `—` | Text data supplied by the consuming application. |

### `ActionMorphView` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Button` | `0` | The 56 × 56 round button (plus, or animated checkmark after submit). |
| `Menu` | `1` | The quick-action menu with gliding highlight and shortcut keycaps. |
| `Composer` | `2` | The inline composer form of one action. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.
- [Orbit menu](/arc/orbit-menu): Radial orbital command wheel with spring-deployed actions.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ActionMorph.cs`
- NuGet package: `AwAUI.Arc.Special`
