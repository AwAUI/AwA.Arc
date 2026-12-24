---
title: "Share sheet"
summary: "Expandable share targets bar with quick copy confirmation."
---

<Demo name="ShareSheet" />

## When to use

`ShareSheet` — Expandable share targets bar with quick copy confirmation.

- Use when you need expandable share targets bar with quick copy confirmation.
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

`ShareSheet` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Morphing share button and sharing sheet matching official Arc `ShareSheet` 1:1: a pill trigger that springs into a 384 px floating panel (or a draggable bottom sheet on viewports <= 520 px) featuring scheme-stripped copyable link with green "Copied" / "Retry" pill, collapsible access-level accordion, async spinning channel pills, deterministic OKLCH-seeded quick-share avatars with flying-avatar recipient chips and accent selection rings/check badges, rolling Send count button with stiff-spring empty-recipients shake, and a 304 px post-send confirmation card with overlapping avatars, Undo, and Done.
- All continuous motion runs via DrawingSurface + SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `listbox`, `option`.
- **ARIA attributes**: `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Morphing share button and sharing sheet matching official Arc `ShareSheet` 1:1: a pill trigger that springs into a 384 px floating panel (or a draggable bottom sheet on viewports <= 520 px) featuring scheme-stripped copyable link with green "Copied" / "Retry" pill, collapsible access-level accordion, async spinning channel pills, deterministic OKLCH-seeded quick-share avatars with flying-avatar recipient chips and accent selection rings/check badges, rolling Send count button with stiff-spring empty-recipients shake, and a 304 px post-send confirmation card with overlapping avatars, Undo, and Done.

## API reference

Public properties and callbacks on `ShareSheet`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Access` | `string?` | `null` | Selected Value; null or unknown falls back to the first access level. |
| `Align` | `ShareSheetAlign` | `ShareSheetAlign.Start` | Where the floating panel is anchored to the trigger button. |
| `CloseOnOutsideClick` | `bool` | `true` | Whether clicking outside the floating panel folds it back (default `true`). |
| `Glyph` | `SvgDocument?` | `SvgDocument` | The 24 × 24 stroked glyph before the trigger label; null shows text alone. |
| `IsOpen` | `bool?` | `null` | Optional controlled open state. |
| `Label` | `string` | `"Share"` | The Share trigger button's label (default `"Share"`). |
| `Labels` | `ShareSheetLabels` | `ShareSheetLabels` | Label and localization strings consumed by the component. |
| `Link` | `string?` | `"https://arc.design/s/q4-system"` | The URL to share; null or empty hides the link row. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to Tokens). |
| `SheetOnPhones` | `bool` | `true` | Whether viewports <= 520 px render as a draggable bottom sheet with dimmed scrim (default `true`). |
| `Title` | `string` | `"Q4 Design System"` | The item's name, shown in the heading via Title. |
| `AccessLevels` | `IReadOnlyList<ShareSheetAccess>?` | `null` | The access levels under the link. Null uses defaults; an explicit empty list hides the access row. |
| `Channels` | `IReadOnlyList<ShareSheetChannel>?` | `null` | The channel pill buttons under the link card. Null uses defaults; an explicit empty list hides the channels row. |
| `People` | `IReadOnlyList<ShareSheetPerson>?` | `null` | The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section. |
| `ChannelHandler` | `Func<ShareSheetChannel, CancellationToken, Task>?` | `null` | Optional async handler awaited when a channel button is clicked; throwing displays ChannelFailed. |
| `ClipboardCopyHandler` | `Func<string, Task<bool>>?` | `null` | Optional clipboard copy override (returns `false` to simulate clipboard refusal and show `"Retry"`). |
| `OnAccessChanged` | `Action<string>?` | `null` | Raised when the user picks a different access level. |
| `OnChannelShared` | `Action<ShareSheetChannel>?` | `null` | Raised after a channel finishes posting successfully. |
| `OnLinkCopied` | `Action<string, ShareSheetAccess>?` | `null` | Raised after Copy puts the link on the clipboard. |
| `OnOpenChanged` | `Action<bool>?` | `null` | Raised when the open state changes. |
| `OnReady` | `Action<ShareSheet>?` | `null` | Optional callback delivering this component instance once mounted. |
| `OnSendUndone` | `Action<ShareSheetSubmission>?` | `null` | Raised when Undo on the confirmation takes the last send back. |
| `OnSent` | `Action<ShareSheetSubmission>?` | `null` | Raised after Send succeeds. |
| `SendHandler` | `Func<ShareSheetSubmission, CancellationToken, Task>?` | `null` | Optional async handler awaited when Send is clicked; throwing shows SendFailed and keeps the panel open. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ChosenAccess` | `ShareSheetAccess?` | `not extracted` | Read-only chosen access state exposed by the component. |
| `CurrentFace` | `ShareSheetFaceKind` | `not extracted` | Read-only current face state exposed by the component. |
| `IsBottomSheetMode` | `bool` | `not extracted` | Read-only is bottom sheet mode state exposed by the component. |
| `IsCurrentlyOpen` | `bool` | `not extracted` | Read-only is currently open state exposed by the component. |
| `IsSending` | `bool` | `not extracted` | Read-only is sending state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `SelectedPeople` | `IReadOnlyList<ShareSheetPerson>` | `not extracted` | Read-only selected people state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ShareSheetAccess` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | The Share trigger button's label (default `"Share"`). |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Glyph` | `SvgDocument?` | `—` | The 24 × 24 stroked glyph before the trigger label; null shows text alone. |

### `ShareSheetAlign` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `End` | `0` | Anchored at the button's top end corner (top right in LTR); the panel extends toward the start and downward. |
| `Start` | `1` | Anchored at the button's top start corner; the panel extends toward the end and downward. |
| `Center` | `2` | Anchored at the button's center; the panel expands and collapses symmetrically around it. |

### `ShareSheetChannel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | The Share trigger button's label (default `"Share"`). |
| `DoneLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `Glyph` | `SvgDocument?` | `—` | The 24 × 24 stroked glyph before the trigger label; null shows text alone. |

### `ShareSheetFaceKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Button` | `0` | The compact Share trigger pill button. |
| `Panel` | `1` | The expanded sharing panel (title, link/access card, channels, recipients, people, send). |
| `Sent` | `2` | The post-send confirmation face (overlapping avatars with success badge, Undo and Done). |

### `ShareSheetLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `—` | The item's name, shown in the heading via Title. |
| `Close` | `string` | `—` | Text data supplied by the consuming application. |
| `Copy` | `string` | `—` | Text data supplied by the consuming application. |
| `Copied` | `string` | `—` | Text data supplied by the consuming application. |
| `CopyRetry` | `string` | `—` | Text data supplied by the consuming application. |
| `CopyLink` | `string` | `—` | Text data supplied by the consuming application. |
| `AccessList` | `string` | `—` | Text data supplied by the consuming application. |
| `Channels` | `string` | `—` | The channel pill buttons under the link card. Null uses defaults; an explicit empty list hides the channels row. |
| `ChannelFailed` | `string` | `—` | Text data supplied by the consuming application. |
| `Recipients` | `string` | `—` | Text data supplied by the consuming application. |
| `RecipientsHint` | `string` | `—` | Text data supplied by the consuming application. |
| `People` | `string` | `—` | The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section. |
| `Remove` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Send` | `string` | `—` | Text data supplied by the consuming application. |
| `SendTo` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Sending` | `string` | `—` | Text data supplied by the consuming application. |
| `SendFailed` | `string` | `—` | Text data supplied by the consuming application. |
| `SentTitle` | `Func<IReadOnlyList<ShareSheetPerson>, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SentDetail` | `Func<ShareSheetAccess, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Undo` | `string` | `—` | Text data supplied by the consuming application. |

### `ShareSheetPerson` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string?` | `—` | Text data supplied by the consuming application. |
| `AccentColor` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `Avatar` | `Bitmap?` | `—` | Optional avatar bitmap; null draws the deterministic 3-color OKLCH gradient seeded by Id. |
| `Tag` | `object?` | `—` | Optional user payload not read by ShareSheet. |
| `ShortName` | `string` | `—` | The first word of Name, shown under the avatar and in recipient chips. |
| `DisplayName` | `string` | `—` | Text data supplied by the consuming application. |
| `Initials` | `string` | `—` | Text data supplied by the consuming application. |

### `ShareSheetSubmission` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `People` | `IReadOnlyList<ShareSheetPerson>` | `—` | The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section. |
| `Access` | `ShareSheetAccess?` | `—` | Selected Value; null or unknown falls back to the first access level. |

## Related

- [Action morph](/arc/action-morph): Morphing toolbar pill expanding from icon into contextual actions.
- [Gooey menu](/arc/gooey-menu): Liquid-fused floating action menu fanning sub-items.
- [Liquid tab bar](/arc/liquid-tab-bar): Fluid spring-interpolated tab bar with gliding indicator.
- [Magnify dock](/arc/magnify-dock): macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.
- [Morph nav](/arc/morph-nav): Navigation capsule morphing cleanly between active routes.

## Source

- `src/AwA.Arc.Special.Surfaces/DocksTabs/ShareSheet.cs`
- NuGet package: `AwAUI.Arc.Special`
