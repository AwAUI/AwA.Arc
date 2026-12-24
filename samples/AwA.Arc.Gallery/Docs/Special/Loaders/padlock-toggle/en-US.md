---
title: "Padlock toggle"
summary: "A brushed-steel padlock privacy switch: push the shackle down or tap to snap it locked, ignite the accent keyhole, and roll the label from Public to Private."
---

<Demo name="PadlockToggle" />

## When to use

`PadlockToggle` turns a high-visibility privacy or lock decision into a tactile 3D-projected brushed-steel padlock you can click, tap, operate with the keyboard, or drag vertically by its shackle. Locking swings the open shackle back into alignment with its socket until the latch catches and slams it into the body floor—bouncing and squashing the steel block, lighting the recessed keyhole in the accent (or sapphire blue on monochrome accents), sending a shockwave ring and diagonal metallic glint across the grain, and rolling the caption from `UnlockedLabel` (`"Public"`) to `LockedLabel` (`"Private"`). Unlocking pops the shackle against its collar and swivels it open 148° on its long leg.

- **Share and visibility dialogs** where toggling between Public and Private governs who can access a document, board, or repository.
- **Security, encryption, and vault settings** where one prominent switch anchors the panel with unmistakable physical clarity.
- **Privacy onboarding highlights** presenting access defaults in a calm, memorable centerpiece.

## When not to use

- **Dense lists of boolean settings**: use [Switch](/arc/switch) to keep rows compact and scannable.
- **Irreversible or destructive confirmations**: use [Arming switch](/arc/arming-switch), [Hold to confirm](/arc/hold-to-confirm), or [Slide to confirm](/arc/slide-to-confirm).
- **Three or more visibility tiers** (e.g., Private, Team, Public): use [Radio cards](/arc/radio-cards) or [Segmented control](/arc/segmented-control).

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Operate uncontrolled with `DefaultLocked` (`false` by default) or controlled via `IsLocked` (`true` = locked / Private, `false` = unlocked / Public), and listen to `OnLockedChanged` (or `OnValueChanged`) for state updates and `OnSnapped` for the exact physical impact frame.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<PadlockToggle IsLocked="@_isPrivate"
               LockedLabel="Private"
               UnlockedLabel="Public"
               LockedDescription="Only invited teammates can view"
               UnlockedDescription="Anyone with the link can view"
               OnLockedChanged="@(locked => _isPrivate = locked)" />
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

var visibilityLock = new PadlockToggle
{
    DefaultLocked = false,
    LockedLabel = "Private",
    UnlockedLabel = "Public",
    LockedDescription = "Only invited teammates can view",
    UnlockedDescription = "Anyone with the link can view",
    OnLockedChanged = locked => document.IsPrivate = locked,
    OnSnapped = locked => soundEffects.PlayLatch(locked),
};
```

### Read-only, compact sizing, and imperative methods

Set `IsReadOnly = true` to keep the padlock focusable and inspectable while blocking changes: pointer presses, `Space`, or `Enter` play a damped rattle instead of toggling. Set `ShowLabel = false` to render only the padlock body, and adjust `Size` (`48..360 px`, default `132 px`) to scale the silhouette.

Drive transitions programmatically with `Lock()`, `Unlock()`, and `Toggle()`. When locked, the keyhole illuminates in `AccentColor` (or theme accent, falling back to sapphire blue when the theme uses a neutral monochrome accent).

### Content guidelines

- **LockedLabel / UnlockedLabel**: one or two words naming the resulting state (`"Private"` / `"Public"`, `"Locked"` / `"Open"`).
- **LockedDescription / UnlockedDescription**: a single concise sentence explaining access scope, or `""` to omit descriptions.
- **Label**: provide an explicit accessible name when `ShowLabel` is `false` or when multiple padlocks share a view.

### Best practices

- Place at most one `PadlockToggle` per card or dialog so it acts as a clear focal point.
- Persist state in `OnLockedChanged` / `OnValueChanged`, and reserve `OnSnapped` for audio or haptic cues (under `Reduced` or `Off` motion, `OnSnapped` fires immediately upon state change).
- Prefer `IsReadOnly` over `Disabled` when users should still be able to focus a policy-locked setting.

## Motion

- One 240 Hz sub-stepped spring loop on `UIClock` drives all mechanical parts with zero DOM rebuilds: locking aligns the shackle within 18°, slams into the floor stop, squashes and bounces the steel body, ignites the keyhole past full glow, emits an accent shockwave ring, sweeps a metallic glint, and rolls the caption downward (280 ms).
- Unlocking springs the shackle against its collar stop and swivels it open to 148° with subtle recoil while rolling the caption upward.
- Vertical pointer drags move the shackle 1:1 with rubber-band resistance against the latch and preserve flick release velocity; mouse/pen hover tilts the lock and glides a light streak across the grain, while idle ambient motion runs at reduced cadence and stops when unmounted.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevel`): **Full** plays full spring choreography, hover tilt, glint, and idle breath; **Reduced** and **Off** snap shackle travel and caption changes immediately without bounce, rattle, or idle motion.

## Accessibility and keyboard

- Exposes `role="switch"` with `aria-checked` (`"true"` when locked, `"false"` when unlocked) and `aria-label` from `Label` (falling back to `LockedLabel`).
- Sets `aria-readonly="true"` when `IsReadOnly` and `aria-disabled="true"` when `Disabled`, while removing focusability when `Disabled`.
- State never depends on color alone: the shackle visibly opens and swivels 148°, and the caption rolls between state words.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the padlock switch. |
| `Space` | Depresses the padlock while held; releasing toggles (or rattles when `IsReadOnly`). |
| `Enter` | Toggles lock state immediately (or rattles when `IsReadOnly`). |
| `ArrowDown` | Locks the padlock (`true`). |
| `ArrowUp` | Unlocks the padlock (`false`). |

## Responsive and performance notes

- Drawn in body-width units (`Size`, clamped to `48..360 px`), automatically shrinking to at most 56% of narrow container widths while keeping shackle, collar, keyhole, and shadows proportional.
- Caption text scales gently with effective padlock width and wraps up to 260 px.
- All rendering executes on a single `DrawingSurface` via `InvalidatePaint()` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, methods, and read-only state on `PadlockToggle`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `IsLocked` | `bool?` | `null` | Controlled lock state (`true` = locked/Private, `false` = unlocked/Public); `null` is uncontrolled. |
| `DefaultLocked` | `bool` | `false` | Initial lock state when `IsLocked` is `null`. |
| `IsReadOnly` | `bool` | `false` | Keeps the switch focusable while blocking changes and rattling on interaction attempts. |
| `Disabled` | `bool` | `false` | Disables interaction and renders at `0.52` opacity. |
| `LockedLabel` | `string` | `"Private"` | State word shown below the padlock when locked. |
| `UnlockedLabel` | `string` | `"Public"` | State word shown below the padlock when unlocked. |
| `LockedDescription` | `string` | `"Only you and invited members can open it"` | Description line shown under `LockedLabel`; empty hides it. |
| `UnlockedDescription` | `string` | `"Anyone with the link can view"` | Description line shown under `UnlockedLabel`; empty hides it. |
| `ShowLabel` | `bool` | `true` | Displays the rolling state word and description beneath the padlock. |
| `Label` | `string?` | `null` | Accessible name (`aria-label`); defaults to `LockedLabel` when null or empty. |
| `Size` | `float` | `132` | Padlock body width in logical pixels (clamped to `48..360`, shrinks responsively if needed). |
| `AccentColor` | `Color?` | `null` | Keyhole illumination and impact ring color; `null` uses theme accent (or sapphire blue when neutral). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnLockedChanged` | `Action<bool>?` | `null` | Invoked whenever the lock state changes. |
| `OnValueChanged` | `Action<bool>?` | `null` | Alias for `OnLockedChanged`. |
| `OnSnapped` | `Action<bool>?` | `null` | Invoked at the physical impact frame (floor seat on lock, collar strike on unlock), or immediately under Reduced/Off. |
| `Class` | `string?` | `null` | Additional CSS/Tailwind classes merged onto the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentLocked` | `bool` | `false` | Read-only effective lock state (`IsLocked ?? internalState`). |

Public methods: `Toggle()`, `Lock()`, and `Unlock()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 240 Hz shackle springs, body squash/bounce, keyhole glow, hover tilt, glint, and rolling caption. |
| `Reduced` | `1` | Reduced motion: snaps shackle travel and caption changes immediately without bounce or rattle. |
| `Off` | `2` | Disables motion and snaps state changes immediately. |

## Related

- [Switch](/arc/switch): Compact toggle for everyday settings in forms and lists.
- [Arming switch](/arc/arming-switch): Guarded cover, bat toggle, and hold ritual for high-risk one-way actions.
- [Slide to confirm](/arc/slide-to-confirm): Horizontal swipe rail for deliberate confirmations.
- [Radio cards](/arc/radio-cards): Multi-option visibility or tier selector when more than two states exist.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/PadlockToggle.cs`
- NuGet package: `AwAUI.Arc.Special`
