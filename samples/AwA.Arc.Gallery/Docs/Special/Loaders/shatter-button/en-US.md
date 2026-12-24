---
title: "Shatter button"
summary: "A two-step destructive button that breaks its surrounding Shatter container into falling Voronoi glass shards from the exact press point, closes the gap, and reassembles on undo."
---

<Demo name="Delete a draft" />

## When to use

`ShatterButton` pairs a safe two-step confirmation trigger with `Shatter`, a wrapper component that captures an isolated subtree snapshot (`CaptureSubtreeSnapshot`) and fractures any row, card, or block into impact-weighted Voronoi glass shards right from the exact press point. Clicking once arms the button (morphing smoothly from `Child` to `ConfirmLabel` inside the same CSS grid cell so width never jumps); clicking again invokes `OnConfirm` and shatters the enclosing `Shatter` while collapsing the gap on a critically damped spring. Setting `Shatter.Shattered` back to `false` replays every shard's trajectory in reverse to reassemble the original block on undo. Outside a `Shatter` wrapper, `ShatterButton` acts as a self-contained two-step confirmation button.

- **Deletable list rows, drafts, or cards with Undo** where a tactile glass break gives removal unmistakable weight while staying reversible.
- **Inline destructive triggers** (`"Delete"` → `"Confirm"`, `"Archive"` → `"Archive draft?"`) that need a quick second press before firing without opening a modal dialog.
- **Standalone guarded actions** outside a `Shatter` wrapper where auto-disarm (`TimeoutMs`), `Escape` cancel, and blur disarm prevent stray clicks.

## When not to use

- **Multi-item selection deletes across a whole list or grid**: use [Black hole](/arc/black-hole) to pull multiple selected targets into a single singularity.
- **Irreversible production cutovers or multi-step safety locks**: use [Arming switch](/arc/arming-switch) or open a confirmation [Dialog](/arc/dialog).
- **Compact toolbar buttons that need a press-and-hold timer**: use [Hold to confirm](/arc/hold-to-confirm).
- **Non-destructive inline confirmations with custom action buttons**: use [Confirm morph](/arc/confirm-morph).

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

Wrap the deletable row or card in `<Shatter>` (binding `Shattered` and `OnShatteredChange`) and place `<ShatterButton>` anywhere inside it—`Shatter` provides an internal `ShatterScope` context so `ShatterButton` automatically breaks the wrapper from the pointer press point (or button center on keyboard activation).

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<Shatter Shattered="@_deleted"
         Pieces="16"
         Collapse="true"
         OnShatteredChange="@(v => _deleted = v)">
    <div class="flex items-center justify-between gap-3 rounded-panel border border-border bg-surface p-4">
        <span>Release notes.md</span>
        <ShatterButton Child="Delete"
                       ConfirmLabel="Confirm"
                       AriaLabel="Remove Release notes.md"
                       TimeoutMs="3000" />
    </div>
</Shatter>
```

### Programmatic C#

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var row = new Shatter
{
    Shattered = _deleted.Value,
    Pieces = 16,
    Collapse = true,
    OnShatteredChange = value => _deleted.Value = value,
    OnShatterEnd = () => Log("Row shattered"),
    OnRestoreEnd = () => Log("Row restored"),
    Child = new Div
    {
        Class = "flex flex-wrap items-center justify-between gap-3 rounded-panel border border-border bg-surface p-4",
        Children =
        [
            new Span("Release notes.md"),
            new ShatterButton
            {
                Child = "Delete",
                ConfirmLabel = "Confirm",
                AriaLabel = "Remove Release notes.md",
                TimeoutMs = 3000,
                OnConfirm = () => ArchiveDraft(),
            },
        ],
    },
};
// Set _deleted.Value = false (and rebuild) to reassemble the row on undo.
```

## Examples

### Confirmation only

Outside a `Shatter` wrapper, `ShatterButton` operates as a self-contained two-step confirmation button. Press once to arm (`data-armed="true"`), press again within `TimeoutMs` to run `OnConfirm`, or press `Escape` / blur focus to cancel.

<Demo name="Confirmation only" />

### Anatomy and states

1. **Button trigger (`ShatterButton`)**: native `<button type="button">` containing a single `grid place-items-center` cell so resting `Child` (`"Delete"`) and armed `ConfirmLabel` (`"Confirm"`) overlap cleanly without horizontal layout shift.
2. **Screen-reader announcer**: hidden `role="status"` / `aria-live="polite"` span announcing `"Press again to confirm."` when armed.
3. **Content host (`Shatter`)**: renders `Child` / `Children`, adds `inert` and `aria-hidden="true"` once shattered, and shakes slightly during the 140 ms crack propagation phase.
4. **Voronoi overlay (`DrawingSurface`)**: renders `Pieces` (`3..48`, default `16`) impact-weighted polygonal glass shards clipped from an isolated subtree `Bitmap` snapshot, tumbling in 3D perspective under gravity (`1500 px/s²`) with specular edge sheen.

### Best practices

- Provide a descriptive `AriaLabel` (e.g., `"Remove Release notes.md"`) when multiple rows render identical `"Delete"` buttons.
- Keep `Confirm = true` for destructive rows; only set `Confirm = false` when an immediate Undo control sits right beside the row.
- Keep `Collapse = true` inside lists so sibling rows slide cleanly into the vacated space as shards fall.

## Motion

- **Arming**: resting and armed labels crossfade and shift vertically over `150 ms` ease-out inside one shared grid cell; if unconfirmed after `TimeoutMs` (`3000 ms`), on `Escape`, or on blur, the button disarms automatically.
- **Shattering (`Shatter`)**: cracks radiate from the impact point over `140 ms` while the host shivers; shards near impact launch first and fastest with 3D perspective tumble (`PerspectiveDistance = 900`) and specular sheen over `900 ms`, while container height collapses on a critically damped spring (`0.42 s`).
- **Restoring (`Shatter`)**: setting `Shattered` back to `false` replays the exact shard trajectories backwards over `640 ms` (ease-out cubic) while reopening the row height, and is interruptible mid-flight from either direction.
- Honors `ArcThemeManager.MotionLevel` (or `Shatter.MotionLevelOverride`): **Full** renders Voronoi cracks and 3D tumbling shards; **Reduced** crossfades the content over `200 ms` while collapsing height; **Off** toggles shattered state immediately.

## Accessibility and keyboard

- `ShatterButton` renders a focusable `<button type="button">` with `data-armed`, optional `AriaLabel` (`aria-label`), and unmatched `Rest` attributes forwarded directly to the button element.
- Arming updates a hidden `role="status"` / `aria-live="polite"` / `aria-atomic="true"` span with `"Press again to confirm."`.
- When activated via keyboard (`IsSynthetic` or `PointerId < 0`), `Shatter` originates the crack impact from the button's center rather than pointer coordinates.
- Once shattered, `Shatter` marks the hidden content host `inert` and `aria-hidden="true"` so focus cannot land on deleted content.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to or from the `ShatterButton` (blurring automatically disarms an unconfirmed press). |
| `Enter` / `Space` | Arms the button on the first press (`Confirm = true`); confirms, invokes `OnConfirm`, and breaks the enclosing `Shatter` on the second press. |
| `Escape` | Cancels the armed confirmation state and returns to the resting label. |

## Responsive and performance notes

- `Shatter` captures one isolated subtree snapshot per break and computes the bounding overlay `DrawingSurface` dynamically across all shard trajectories; zero animation timers run when idle.
- Both `ShatterButton` labels share one CSS grid cell (`col-start-1 row-start-1`) so arming never changes button width or wraps sibling flex items.

## API reference

### `ShatterButton` properties and callbacks

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Child` | `Node?` | `null` | Resting button label (defaults to `"Delete"` when `null`; strings convert implicitly). |
| `ConfirmLabel` | `Node?` | `null` | Label shown while waiting for the second press (defaults to `"Confirm"`). |
| `Confirm` | `bool` | `true` | Requires a second press to commit; `false` breaks on the first press. |
| `TimeoutMs` | `int` | `3000` | Milliseconds before an unconfirmed armed press resets automatically. |
| `Disabled` | `bool` | `false` | Disables interaction and dims the button to 50% opacity. |
| `AriaLabel` | `string?` | `null` | Accessible name (`aria-label`) for the native button (e.g., `"Remove Ada Lovelace"`). |
| `OnConfirm` | `Action?` | `null` | Invoked when confirmed, right before breaking any enclosing `Shatter`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the button element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered `<button>` element. |

### `Shatter` wrapper properties and callbacks

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Child` | `Node?` | `null` | Single child node to snapshot and break into shards. |
| `Children` | `NodeList?` | `null` | Multiple child nodes to snapshot and break into shards. |
| `Shattered` | `bool?` | `null` | Controlled shattered state; set back to `false` to reassemble on undo. `null` is uncontrolled. |
| `DefaultShattered` | `bool` | `false` | Initial shattered state when `Shattered` is `null`. |
| `Pieces` | `int` | `16` | Number of Voronoi shards (`3..48`); seeds cluster near the impact point. |
| `Collapse` | `bool` | `true` | Collapses container height to `0` after breaking and reopens it on restore. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnShatteredChange` | `Action<bool>?` | `null` | Invoked with `true` when a nested `ShatterButton` confirms. |
| `OnShatterEnd` | `Action?` | `null` | Invoked once shards finish falling and any height collapse settles. |
| `OnRestoreEnd` | `Action?` | `null` | Invoked once shards finish reassembling and the content is interactive again. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the `Shatter` wrapper root. |
| `Style` | `string?` | `null` | Inline CSS styles applied to the `Shatter` wrapper root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the `Shatter` wrapper root. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full Voronoi crack propagation, 3D tumbling glass shards, specular sheen, and reverse restore. |
| `Reduced` | `1` | Reduced motion: crossfades content over 200 ms and collapses height without shards. |
| `Off` | `2` | Disables motion and toggles shattered/restored state immediately. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing delete transition for swallowing multiple selected rows or tiles at once.
- [Confirm morph](/arc/confirm-morph): Destructive button that expands into an inline confirmation control.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger for compact toolbars.
- [Arming switch](/arc/arming-switch): Guarded two-step cockpit switch for high-consequence actions.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/ShatterButton.cs`
- NuGet package: `AwAUI.Arc.Special`
