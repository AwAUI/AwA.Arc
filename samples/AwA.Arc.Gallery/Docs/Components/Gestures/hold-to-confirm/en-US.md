---
title: "Hold to confirm"
summary: "Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release."
---

<Demo name="Default" />

## When to use

`HoldToConfirm` — Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.

- Use when you need press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- **High-stakes confirmations**: prevent accidental destructive taps by requiring deliberate gesture intent.
- **Touch-friendly triage**: expose contextual row or card actions on narrow viewports without crowding every surface with buttons.
- **Interactive feedback rows**: let users react, dismiss, or advance through items fluidly with direct manipulation.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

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

<HoldToConfirm Label="Hold to delete project"
               ConfirmingLabel="Keep holding..."
               ConfirmedLabel="Deleted"
               HoldDurationMs="1000"
               Variant="ButtonVariant.Danger"
               OnConfirm="DeleteProject" />
```

## Examples

### Variants & Disabled

Compare Danger, Secondary, and Primary hold variants, longer durations, and disabled state.

<Demo name="Variants & Disabled" />

## Anatomy and states

### Variants and sizes

- **`ButtonVariant`**: `Primary`, `Secondary`, `Ghost`, `Danger`, `Text`
- **`ControlSize`**: `Small`, `Medium`, `Large`

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-lg`, `--arc-control-md`, `--arc-control-sm`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- P22 + P29 press-and-hold confirmation button: sweeps a solid edge-inverted fill layer across the label over HoldDurationMs, springs smoothly back on early release via MotionValue, and morphs to an ArcStrokeDraw check + blur-swapped confirmation label on completion.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-hidden`, `aria-valuenow`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## API reference

Public properties and callbacks on `HoldToConfirm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ConfirmedLabel` | `string?` | `null` | Optional label paired with a check icon upon completion. |
| `ConfirmingLabel` | `string?` | `null` | Optional label shown while progress is filling. |
| `Disabled` | `bool` | `false` | Disables user interaction and applies the component's disabled visual semantics. |
| `HoldDurationMs` | `int` | `900` | Required continuous press duration in milliseconds. |
| `Icon` | `SvgDocument?` | `null` | Optional icon rendered by the control. |
| `Label` | `string` | `"Hold to confirm"` | Idle label before the user starts pressing. |
| `Size` | `ControlSize` | `ControlSize.Medium` | Selects the component size and spacing scale. |
| `Variant` | `ButtonVariant` | `Danger` | Button and progress fill styling variant. |
| `OnConfirm` | `Action?` | `null` | Invoked once the hold gesture reaches 100%. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ButtonVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Primary` | `0` |  |
| `Secondary` | `1` |  |
| `Ghost` | `2` |  |
| `Danger` | `3` |  |
| `Text` | `4` |  |

### `ControlSize` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

## Related

- [Reactions](/arc/reactions): Pill reaction counters that toggle active accent state and update counts interactively.
- [Swipe actions](/arc/swipe-actions): Coordinated swipeable rows revealing leading and trailing contextual action trays.
- [Card stack](/arc/card-stack): Layered swipeable card deck with Pass/Keep stamps, Undo history and Reset.

## Source

- `src/AwA.Arc.Primitives/Gestures/HoldToConfirm.cs`
- NuGet package: `AwAUI.Arc`
