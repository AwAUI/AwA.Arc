---
title: "Padlock toggle"
summary: "Animated shackle padlock lock/unlock security toggle."
---

<Demo name="PadlockToggle" />

## When to use

`PadlockToggle` — Animated shackle padlock lock/unlock security toggle.

- Use when you need animated shackle padlock lock/unlock security toggle.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`PadlockToggle` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.
- **Read-only** (`ReadOnly`): keeps values selectable and visible while blocking edits.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated shackle padlock lock/unlock security toggle.
- A skeuomorphic brushed-steel privacy switch drawn as a polished padlock (Arc Padlock toggle, 1:1 fidelity with `AwA.Arc.Special.Loaders.PadlockToggle`).
- Unlocking releases the spring so the shackle pops against its collar and swivels open on its long leg.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-checked`, `aria-disabled`, `aria-label`, `aria-readonly`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `PadlockToggle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Explicit color of the illuminated keyhole light and lock-impact ring. When null, uses theme accent (or sapphire blue when neutral). |
| `DefaultLocked` | `bool` | `false` | Initial lock state when uncontrolled (default `false`, matching AwA.Arc). |
| `Disabled` | `bool` | `false` | Disables interaction and renders at 0.52 opacity. |
| `IsLocked` | `bool?` | `null` | Controlled lock state (`true` = Private / locked, `false` = Public / unlocked). When null, operates uncontrolled. |
| `IsReadOnly` | `bool` | `false` | Prevents user interaction from changing lock state while staying focusable; attempts rattle the padlock. |
| `Label` | `string?` | `null` | Accessible name of the switch. Defaults to LockedLabel when null or empty. |
| `LockedDescription` | `string` | `"Only you and invited members can open it"` | The description line shown under LockedLabel while locked. Empty hides it. |
| `LockedLabel` | `string` | `"Private"` | The state word shown under the padlock while locked (default `"Private"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to the active ArcThemeManager motion level). |
| `ShowLabel` | `bool` | `true` | Whether the rolling state word and description line are displayed below the padlock (default `true`). |
| `Size` | `float` | `132` | Width of the padlock body in pixels (default 132, clamped to 48..360). Shrinks responsively in narrow containers. |
| `UnlockedDescription` | `string` | `"Anyone with the link can view"` | The description line shown under UnlockedLabel while unlocked. Empty hides it. |
| `UnlockedLabel` | `string` | `"Public"` | The state word shown under the padlock while unlocked (default `"Public"`). |
| `OnLockedChanged` | `Action<bool>?` | `null` | Invoked whenever the lock state changes. |
| `OnSnapped` | `Action<bool>?` | `null` | Invoked at the physical snap moment: when the shackle lands in the body floor (`true`) or strikes its collar on the way out (`false`). Under Reduced/Off motion, fires immediately upon state change. |
| `OnValueChanged` | `Action<bool>?` | `null` | Alias for OnLockedChanged matching Arc's standard value-change event. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLocked` | `bool` | `not extracted` | Read-only current locked state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/PadlockToggle.cs`
- NuGet package: `AwAUI.Arc.Special`
