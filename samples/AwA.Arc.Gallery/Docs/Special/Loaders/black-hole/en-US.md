---
title: "Black hole"
summary: "A delete transition that spirals chosen items into a small singularity along logarithmic curves while surrounding content bends under gravitational lensing, then spins them back out on undo."
---

<Demo name="BlackHole" />

## When to use

`BlackHole` wraps a list, grid, or card and gives deletion real visual weight. Pass it the live `Element` targets you are about to remove and `SwallowAsync` captures a high-DPI snapshot, pulls each target into a black core along a logarithmic spiral while the remaining content warps around the hole under point-mass gravitational lensing, then collapses with a soft shockwave. When the task finishes, the swallowed items stay hidden (`opacity: 0`) so your list can remove them and close the gap cleanly. `ReleaseAsync` plays the exact path backwards once restored items settle in layout. When mounted without `Child` or `Children`, `BlackHole` renders an interactive Mailbox showcase powered by the same snapshot and pixel-warp engine.

- **Deleting or archiving selected rows, cards, or files** paired with an Undo action that spins them back into place.
- **Emptying a trash view, clearing notifications, or dismissing a batch** where removal deserves a clear moment of finality.
- **Product demos and onboarding flows** where a single memorable delete underscores how reversible actions work.

## When not to use

- **Frequent, tiny removals** such as dismissing chips or tags—a simple height collapse reads faster.
- **Irreversible deletions without Undo**: the transition is visual feedback, not a safeguard; pair with [Arming switch](/arc/arming-switch) or [Hold to confirm](/arc/hold-to-confirm) first.
- **An entire multi-thousand-pixel scrolling list**: the snapshot and per-pixel lens operate over the wrapper bounds, so wrap only the visible viewport host rather than an unbounded scroll list.
- **Rapid-fire streaming removals** every couple of seconds, where 1.3 s transitions would queue up behind one another.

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

Wrap your list container in `<BlackHole>` and retain element `Ref`s for the item containers you want to animate. Call `SwallowAsync` with those elements, then remove the items from your backing state once the returned `Task` resolves. For Undo, re-insert the items first and invoke `ReleaseAsync` immediately: `BlackHole` hides the newly mounted nodes at `opacity: 0`, waits for layout to settle, and spirals them back out.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<BlackHole OnReady="@(h => _hole = h)">
    <div class="flex flex-col gap-2">
        @foreach (var row in _rows)
        {
            <div @key="@row.Id" data-black-hole-key="@row.Id" class="rounded-panel border border-border bg-surface p-3">
                @row.Title
            </div>
        }
    </div>
</BlackHole>
```

### Programmatic C#

```csharp
using AwA.Arc.Special;

// Swallow selected row elements, then update state once the collapse finishes:
await _hole.SwallowAsync(selectedElements, new BlackHoleOptions
{
    OriginElement = deleteButtonElement,
    Duration = TimeSpan.FromSeconds(2),
});
RemoveSelectedRowsFromState();

// On Undo, re-insert rows into state first, then resolve their live Elements:
RestoreRowsIntoState();
await _hole.ReleaseAsync(() => ResolveRestoredElements());
```

### Queueing, origin, and events

Calls queue automatically via an internal `BlackHoleQueue`: requesting `ReleaseAsync` while a swallow is mid-flight starts as soon as the swallow completes, and `IsRunning` remains `true` while any transition is active or queued so triggers can ignore duplicate clicks.

By default, the singularity opens at the combined bounding centre of the target elements. Pass `BlackHoleOptions.Origin` (in host-relative DIP coordinates) or `BlackHoleOptions.OriginElement` (such as the Delete button) to place the hole elsewhere, and `BlackHoleOptions.Duration` to override the default 1.3 s duration (`ReleaseSpeed`, default `0.92`, scales the reverse pass). Subscribe to `TransitionStarted` and `TransitionCompleted` (`BlackHoleTransitionEventArgs`) to observe `Direction` and `Count`.

### Anatomy and states

1. **Content host**: wraps `Child` or `Children` and receives normal pointer and keyboard input at rest.
2. **Warp stage**: an `aria-hidden="true"` `DrawingSurface` overlay active only while a transition runs, rendering the pixel-warped `Bitmap` snapshot on a background worker thread (`UseWorkerThread = true`, synchronous under `ManualUIClock`).
3. **Lensed backdrop**: non-target pixels bent around the Einstein radius (`4 × HoleRadius`).
4. **Falling targets**: target bounds tessellated into a 5 px mesh whose vertices travel along logarithmic spirals.
5. **Singularity and shockwave**: a black core (`HoleRadius` 5.5 DIP, expanding +40% to 7.7 DIP while eating) ringed by a thin photon halo, followed by a 90 DIP shockwave ring on collapse.

| State | What is on screen |
| --- | --- |
| At rest | Normal live content; stage surface is inactive with zero overhead |
| Swallowing | Stage overlay renders lensing, spiraling targets, core growth, collapse, and shockwave |
| Swallowed | Live content returns with swallowed targets held at `opacity: 0` until removed |
| Waiting to release | Newly restored elements hidden at `opacity: 0` while layout settles (up to 1.5 s) |
| Releasing | Stage plays the swallow curves in reverse over `Duration × ReleaseSpeed` |

### Best practices

- Pass whole item containers (rows, cards, tiles) rather than inner text spans so backgrounds and borders spiral cleanly.
- Keep toolbars, headers, and the Undo [Toast](/arc/toast) outside `<BlackHole>` so they stay crisp and clickable during playback.
- Set stable `data-black-hole-key` attributes (or element `Id`s) on items so cached sprites survive re-renders when releasing back out.
- Never rely on the visual warp alone—announce removal counts and Undo availability in a polite live region.

## Motion

- Core opens in 190 ms with 10% overshoot, grows 40% while consuming targets, and collapses in 95 ms.
- Target mesh points begin falling after 110 ms plus 1.84 ms per pixel of distance, following $\theta = \theta_0 + 0.88 \cdot \ln(r_0 / r)$ over 610 ms with ease-in sine radius decay.
- Collapse triggers a 6 px shockwave expanding to `ShockwaveRadius` (90 DIP) over 160 ms.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevelOverride`): **Full** runs the full pixel-warp and spiral; **Reduced** crossfades target elements over 200 ms without warping; **Off** toggles visibility immediately.

## Accessibility and keyboard

- The stage `DrawingSurface` carries `aria-hidden="true"` and `pointer-events: none` so assistive technologies and hit testing stay on real DOM controls.
- In standalone Mailbox mode, rows are focusable buttons with `aria-label`-friendly content; pair wrapper mode with `Delete`/`Backspace` key handlers and announce results via a polite `aria-live` [Toast](/arc/toast).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across selectable item rows and action buttons. |
| `Space` / `Enter` | Selects or activates the focused item or Undo button. |
| `Delete` / `Backspace` | Triggers deletion on the active selection in standalone/demo hosts. |

## Responsive and performance notes

- Snapshot capture scales to the active render pipeline scale up to `2.0x` (`MaxScale`), and CPU row-band pixel warping runs on a dedicated `BlackHoleFrameWorker` thread during live playback so the UI thread stays responsive.
- Bounds are measured freshly at the start of every `SwallowAsync` and `ReleaseAsync` call, working cleanly from 320 px narrow cards to desktop panels.

## API reference

Public properties, methods, events, and read-only state on `BlackHole`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Child` | `Node?` | `null` | Single arbitrary AwAUI child node to wrap with the black hole stage. |
| `Children` | `NodeList?` | `null` | Multiple arbitrary AwAUI child nodes to wrap with the black hole stage. |
| `Duration` | `TimeSpan?` | `null` | Length of a swallow (`1.3 s` when null); release runs `ReleaseSpeed` times as long. |
| `DurationMs` | `int` | `1300` | Length of a swallow in milliseconds when `Duration` is `null`. |
| `ReleaseSpeed` | `double` | `0.92` | Length of a release as a fraction of `Duration`. |
| `HoleRadius` | `float` | `5.5` | Resting radius of the black core in DIP (grows +40% while eating; lens scales with it). |
| `ShockwaveRadius` | `double` | `90` | How far the collapse shockwave ring travels in DIP. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `UseWorkerThread` | `bool` | `true` | Renders warp frames on a dedicated worker thread during live playback. |
| `Title` | `string` | `"Mailbox"` | Heading shown in standalone Mailbox mode when no children are supplied. |
| `Items` | `IReadOnlyList<BlackHoleItem>?` | `null` | Custom items for standalone Mailbox mode; `null` uses the 5 sample messages. |
| `AutoPlay` | `bool` | `true` | Controls automatic playback behavior in standalone demos. |
| `OnReady` | `Action<BlackHole>?` | `null` | Invoked when mounted so callers can retain a reference for `SwallowAsync` / `ReleaseAsync`. |
| `OnSwallowed` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | Invoked in standalone mode after items are swallowed. |
| `OnRestored` | `Action<IReadOnlyList<BlackHoleItem>>?` | `null` | Invoked in standalone mode after items are released. |
| `TransitionStarted` | `event EventHandler<BlackHoleTransitionEventArgs>?` | `—` | Raised when a queued swallow or release starts. |
| `TransitionCompleted` | `event EventHandler<BlackHoleTransitionEventArgs>?` | `—` | Raised when a swallow or release finishes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsRunning` | `bool` | `false` | Read-only state: `true` while a transition or reduced-motion fade is running or queued. |

Public methods on `BlackHole`: `SwallowAsync(IReadOnlyList<Element> targets, BlackHoleOptions? options = null)`, `ReleaseAsync(IReadOnlyList<Element> targets, BlackHoleOptions? options = null)`, and `ReleaseAsync(Func<IReadOnlyList<Element>> resolveTargets, BlackHoleOptions? options = null)`.

## Supporting types

### `BlackHoleDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Swallow` | `0` | The items spiral into the hole and stay hidden. |
| `Release` | `1` | The items spiral back out of the hole into their places. |

### `BlackHoleOptions` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Origin` | `Point?` | `null` | Hole position in content-host coordinates (DIP). When `null`, falls back to `OriginElement` or targets' combined center. |
| `OriginElement` | `Element?` | `null` | Element whose center sets the hole origin when `Origin` is `null`. |
| `Duration` | `TimeSpan?` | `null` | Per-call swallow duration override; `null` uses `BlackHole.Duration`. |

### `BlackHoleTransitionEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Direction` | `BlackHoleDirection` | `—` | Which way the transition runs (`Swallow` or `Release`). |
| `Count` | `int` | `—` | Number of target elements moved by the transition. |

### `BlackHoleItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the standalone mailbox row. |
| `Title` | `string` | `—` | Primary sender or title line shown in standalone mode. |
| `Subtitle` | `string` | `—` | Secondary subject or description line shown in standalone mode. |
| `Meta` | `string` | `—` | Right-aligned metadata or timestamp text shown in standalone mode. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full gravitational lensing, spiral ingestion, and shockwave rendering. |
| `Reduced` | `1` | Reduced motion: crossfades targets over 200 ms without spatial warping. |
| `Off` | `2` | Disables motion and shows/hides target items immediately. |

## Related

- [Shatter button](/arc/shatter-button): Breaks a row into Voronoi glass shards on delete and reassembles on undo.
- [Skeleton morph](/arc/skeleton-morph): Smoothly morphs placeholders into loaded layout blocks.
- [Stretch refresh](/arc/stretch-refresh): Pull-to-refresh feed with elastic sheet separation and FLIP row motion.
- [Toast](/arc/toast): Floating confirmation pill for announcing deletions and offering Undo.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/BlackHole.cs`
- NuGet package: `AwAUI.Arc.Special`
