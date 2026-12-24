---
title: "Pixel mascot"
summary: "A 24×24 pixel-art robot sprite that shows what an AI assistant is doing—idling, thinking, writing, celebrating, and erroring in frame-stepped animations at crisp integer scales from 24px to 192px."
---

<Demo name="Interactive Pixel Mascot" />

## When to use

`PixelMascot` is an expressive 24 × 24 pixel-art robot that conveys an AI assistant's current state without heavy UI chrome. Each status has both a distinct silhouette and a frame-stepped sprite animation driven on a fixed 40 ms clock, and status changes morph one pixel per step from the active pose rather than hard-cutting. Because every pixel snaps to whole device pixels on a retained `DrawingSurface` with nearest-neighbor bitmap sampling, dozens of mascots stay crisp and lightweight side by side.

- **Friendly generating indicator**: place at `Scale="2"` (`48 px`) or `Scale="3"` (`72 px`) beside an assistant reply, chat header, or composer.
- **Empty states and onboarding**: use `Scale="4"` to `Scale="8"` (`96 px`–`192 px`) to give an AI workspace or setup screen approachable personality.
- **Image or canvas generation**: tuck a mascot in the corner to distinguish thinking, drawing/writing, completion, and errors at a glance.
- **Playful or retro product voices**: pair with [Pixel theme](/arc/pixel-theme) or crisp neutral surfaces where precise, calm motion matters.

## When not to use

- **Detailed multi-step agent progress with timings**: use [Agent status](/arc/agent-status) or [Agent timeline](/arc/agent-timeline).
- **Dense tables or compact toolbars** where a 24 px sprite creates visual noise: use [Status dot](/arc/status-dot) or [Dot matrix loader](/arc/dot-matrix-loader).
- **Regulated or high-severity enterprise contexts** (finance, clinical, legal) where a character feels out of place: use [Text shimmer](/arc/text-shimmer).
- **Showing the model's actual chain-of-thought**: use [Reasoning block](/arc/reasoning-block).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and mascot controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiMascotsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Set `Status` explicitly to mirror your assistant's lifecycle (`Thinking` when a request starts, `Writing` on first token, `Done` on completion, `Error` on failure, and `Idle` after settling), or leave `Status` `null` to run the built-in 7-step loop or synchronize multiple mascots through a shared `PixelMascotLoop`.

```xml
@using AwA.Arc.Special.Ai

<Div Class="flex items-center gap-4">
    <!-- Inline beside a streaming reply -->
    <PixelMascot Status="PixelMascotStatus.Thinking"
                 Scale="2"
                 AssistantName="Atlas"
                 Announce="false"
                 ShowStatusLabel="false" />

    <!-- Empty state, self-playing built-in loop -->
    <PixelMascot Scale="6" />
</Div>
```

```csharp
var mascot = new PixelMascot
{
    Status = PixelMascotStatus.Writing,
    Scale = 4,
    AssistantName = "Atlas",
    AccentColor = Color.FromRgb(124, 92, 255),
    ShowStatusLabel = true,
    OnShownStatusChanged = e => Log($"Mascot: {e.OldStatus} -> {e.NewStatus}"),
};
```

### All Five States & Accent Palettes

Every `PixelMascotStatus` pairs a unique silhouette with dedicated pixel motion so state is never communicated by color alone:

1. **`Idle`**: 2 s vertical bob with 8 s blink and side-glance cycle.
2. **`Thinking`**: a thought bubble steps in at the upper right and cycles three dots every 1.12 s while the eyes look up and one hand lifts to the chin.
3. **`Writing`** (alias `Typing`): a keyboard steps up from below, hands alternate on the keys, and an 8-stroke progress bar on the chest fills stroke by stroke every 1.6 s while the eyes scan across it.
4. **`Done`**: happy eyes, a crisp jump with both arms raised holding 120 ms at the apex without rebound, and twinkling sparkles overhead.
5. **`Error`**: danger-tinted screen, crossed eyes, red antenna light, and a single horizontal shake.

<Demo name="All Five States & Accent Palettes" />

### Crisp Integer Scales & Shared Loop

`Scale` accepts integers from `1` (`24 px`) to `8` (`192 px`), clamping out-of-range values. Every sprite pixel is snapped to whole device pixels (`EdgesX` / `EdgesY`) and rendered via nearest-neighbor bitmap blitting. Pass a single shared `PixelMascotLoop` instance to `Loop` across multiple mascots to keep them strictly synchronized on one boundary timer with zero per-frame overhead.

<Demo name="Crisp Integer Scales & Shared Loop" />

### Motion Compliance & Localization

Under `Full` motion, the 40 ms step machine morphs one pixel per tick between poses (`PixelMascotMotion.Step`). Under `Reduced` motion, each status settles to a clear static resting pose while uncontrolled loops still step at state boundaries. Under `Off`, all timers stop and poses snap immediately. Replace `Labels` with a localized `PixelMascotLabels` instance to translate screen-reader status strings (`{0}` formats `AssistantName`), or pass `Label` to override the accessible name directly.

<Demo name="Motion Compliance & Localization" />

### Composition and design tokens

`PixelMascot` supports `Class`, `Style`, and `Rest`, and derives its default shell, outline, screen, shadow, accent, and danger inks from `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`, with optional per-color overrides (`AccentColor`, `OutlineColor`, `ShellColor`, `ShadeColor`, `ScreenColor`, `ShadowColor`, `DangerColor`).

## Motion

- **40 ms fixed-step sprite clock**: driven through AwAUI's `UIClock` with a `MaxStepsPerFrame` cap of 6 ticks so stalled frames drop time rather than racing.
- **Pixel-by-pixel morphing**: eyelids close before eye shapes change, arms pass through intermediate poses, thought bubbles and keyboards step in row by row, and mid-transition changes reverse cleanly from the active `PixelMascotPose`.
- **Zero-rebuild rendering**: draws a reusable 24 × 24 `Bitmap` onto a retained `DrawingSurface` with `BuildCount` staying constant across all animation frames, and skips bitmap uploads when a tick produces no pixel diff.

| Mode | Full | Reduced | Off |
| --- | --- | --- | --- |
| Sprite | 40 ms frame-stepped animation | Clear resting pose per status | Clear resting pose per status |
| Status transition | Morphs one pixel per step | Snaps to target resting pose | Snaps to target resting pose |
| Built-in / shared loop | Cycles continuously | Steps at state boundaries | Holds current status (no active timer) |

## Accessibility and keyboard

- **Image role and dynamic naming**: the sprite exposes `role="img"` and updates `aria-label` from `Labels.Describe(AssistantName, ShownStatus)` (or `Label` when set).
- **Polite live announcements**: when `Status` is driven explicitly by your app (`Announce` is `null` or `true`), state changes announce via `aria-live="polite"`; uncontrolled built-in loops stay silent unless `Announce="true"`. Set `Announce="false"` when adjacent text (such as a [Text shimmer](/arc/text-shimmer) label) already announces progress.
- **Non-interactive decorative status**: `PixelMascot` does not enter the keyboard tab order (`Tab` skips past it) and requires no keyboard commands.

## Responsive and performance notes

- **Fixed integer sizing**: `PixelMascot` is always a `24 × Scale` device-independent pixel square (`24 px` to `192 px`) and never reflows parent text lines; choose `Scale="1"` or `Scale="2"` inside tight chat rows.
- **Zero-allocation steady state**: `IsPaused="true"` freezes playback on the exact current frame and tick count with zero active timers, and `OnUnmount` cancels all timers cleanly.

## API reference

Public properties and callbacks on `PixelMascot`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Optional accent override for antenna light, chest bar, sparkles, and lifted eye glow (defaults to theme accent). |
| `Announce` | `bool?` | `null` | Controls `aria-live="polite"` announcements (`null` = polite when `Status` is set, off for built-in loop). |
| `AssistantName` | `string` | `"Assistant"` | Assistant name formatted into `PixelMascotLabels` for `aria-label` announcements. |
| `DangerColor` | `Color?` | `null` | Optional danger ink override for crossed error eyes, screen tint, and error antenna. |
| `IsPaused` | `bool` | `false` | Freezes animation on the exact current frame without resetting pose or tick count. |
| `Label` | `string?` | `null` | Overrides the generated accessible label when non-null. |
| `Labels` | `PixelMascotLabels` | `Default` | Localized format templates for each status description (`{0}` = `AssistantName`). |
| `Loop` | `PixelMascotLoop?` | `null` | Optional shared boundary-clock loop synchronizing multiple uncontrolled mascots. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `OutlineColor` | `Color?` | `null` | Optional outline ink override (defaults to theme-derived neutral). |
| `Scale` | `int` | `4` | Logical pixel size of each sprite pixel, clamped to `1..8` (`24 px`–`192 px`) and snapped to whole device pixels. |
| `ScreenColor` | `Color?` | `null` | Optional face screen ink override (defaults to dark theme-derived screen color). |
| `ShadeColor` | `Color?` | `null` | Optional shaded underside ink override (defaults to theme-derived neutral). |
| `ShadowColor` | `Color?` | `null` | Optional floor shadow ink override (defaults to theme border color). |
| `ShellColor` | `Color?` | `null` | Optional shell ink override (defaults to theme-derived neutral). |
| `ShowStatusLabel` | `bool` | `true` | Displays a zero-allocation retained status pill beneath the sprite. |
| `Status` | `PixelMascotStatus?` | `null` | Explicit assistant status (`Idle`, `Thinking`, `Writing`/`Typing`, `Done`, `Error`); `null` plays built-in loop or follows `Loop`. |
| `OnReady` | `Action<PixelMascot>?` | `null` | Callback raised once mounted so callers and tests can inspect or drive the mascot imperatively. |
| `OnShownStatusChanged` | `Action<PixelMascotStatusChangedEventArgs>?` | `null` | Invoked when `ShownStatus` changes with both old and new status. |
| `OnStatusChanged` | `Action<PixelMascotStatus>?` | `null` | Invoked when the displayed status changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline CSS style declarations merged onto the root container. |
| `AccessibleLabel` | `string` | `Derived` | Read-only effective accessible label (`Label` or formatted `Labels`). |
| `BuildCount` | `int` | `0` | Read-only count of `Build` executions (verifies zero per-frame DOM rebuilds). |
| `CurrentPose` | `PixelMascotPose` | `Rest` | Read-only current whole-pixel pose struct. |
| `EdgesX` | `ReadOnlySpan<double>` | `Empty` | Read-only 25 snapped device-pixel X edge coordinates from the last paint. |
| `EdgesY` | `ReadOnlySpan<double>` | `Empty` | Read-only 25 snapped device-pixel Y edge coordinates from the last paint. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `Full` | Read-only resolved motion level from `MotionLevelOverride` or `ArcThemeManager`. |
| `IsHovered` | `bool` | `false` | Read-only flag indicating whether the pointer is hovering over the sprite surface. |
| `IsLivePolite` | `bool` | `false` | Read-only flag indicating whether `aria-live="polite"` is active. |
| `IsTimerActive` | `bool` | `false` | Read-only flag indicating whether the internal `UIClock` timer is currently scheduled. |
| `ShownStatus` | `PixelMascotStatus` | `Idle` | Read-only currently displayed status (explicit `Status`, shared `Loop`, or built-in loop step). |
| `TickCount` | `int` | `0` | Read-only elapsed 40 ms ticks in the current status. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Plays the 40 ms frame-stepped animation and pixel-by-pixel status morphs. |
| `Reduced` | `1` | Holds clear resting poses while uncontrolled loops step at state boundaries. |
| `Off` | `2` | Stops all frame timers and holds or snaps directly to resting poses. |

### `PixelMascotLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Idle` | `string` | `—` | Accessible template while idle (`"{0} is idle"`). |
| `Thinking` | `string` | `—` | Accessible template while thinking (`"{0} is thinking"`). |
| `Writing` | `string` | `—` | Accessible template while writing (`"{0} is writing"`). |
| `Done` | `string` | `—` | Accessible template once done (`"{0} is done"`). |
| `Error` | `string` | `—` | Accessible template after a failure (`"{0} ran into an error"`). |

### `PixelMascotLoop` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Status` | `PixelMascotStatus` | `—` | Current status of the shared loop; reading starts the boundary timer when enabled. |
| `IsEnabled` | `bool` | `—` | Enables or pauses progression across status boundaries. |
| `StepIndex` | `int` | `—` | Zero-based index into the 7-step loop sequence. |
| `IsTimerActive` | `bool` | `—` | Indicates whether the loop's shared boundary timer is currently active. |

### `PixelMascotPose` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Eyes` | `PixelMascotEyes` | `—` | Eye glyph variant for the current frame. |
| `Lid` | `int` | `—` | Eyelid closure state (`0` open, `1` half, `2` closed). |
| `EyeX` | `int` | `—` | Horizontal eye gaze offset in sprite pixels (`-1` to `1`). |
| `EyeY` | `int` | `—` | Vertical eye gaze offset in sprite pixels (`-1` to `1`). |
| `ArmLeft` | `int` | `—` | Left arm pose (`0` down, `1` keyboard, `2` out, `3` up). |
| `ArmRight` | `int` | `—` | Right arm pose (`0` down, `1` keyboard, `2` out, `3` up). |
| `TapLeft` | `bool` | `—` | True when the left hand presses down on a key while writing. |
| `TapRight` | `bool` | `—` | True when the right hand presses down on a key while writing. |
| `Bubble` | `int` | `—` | Thought bubble growth stage (`0` hidden to `3` full bubble). |
| `Dots` | `int` | `—` | Number of lit dots inside the thinking bubble (`0`–`3`). |
| `Keyboard` | `int` | `—` | Keyboard elevation from hidden (`0`) to raised (`5`). |
| `Typed` | `int` | `—` | Progress strokes filled across the chest bar (`0`–`8`). |
| `Tint` | `int` | `—` | Screen danger tint level (`0` none, `1` half, `2` full). |
| `X` | `int` | `—` | Horizontal robot shake offset in sprite pixels. |
| `Y` | `int` | `—` | Vertical bob or jump offset in sprite pixels. |
| `Antenna` | `bool` | `—` | Whether the antenna beacon pixel is illuminated. |
| `Sparkle` | `int` | `—` | Completion sparkle stage (`0` none, `1` dot, `2` plus). |

### `PixelMascotStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting: the robot bobs, blinks, and glances occasionally. |
| `Thinking` | `1` | Working on an answer: a thought bubble cycles three dots while eyes look up. |
| `Writing` | `2` | Streaming output: keyboard rises, hands alternate typing, and the chest bar fills stroke by stroke. |
| `Typing` | `2` | Backward-compatible alias for `Writing`. |
| `Done` | `3` | Completed: robot jumps with arms raised, happy eyes, and overhead sparkles. |
| `Error` | `4` | Failed: crossed danger eyes on a tinted screen with a single shake. |

### `PixelMascotStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `PixelMascotStatus` | `—` | Status shown immediately before the transition. |
| `NewStatus` | `PixelMascotStatus` | `—` | Status shown after the transition. |

## Related

- [Agent status](/arc/agent-status): Compact live agent status pill with step and elapsed time.
- [Text shimmer](/arc/text-shimmer): Lightweight shimmering status label paired well next to small mascots.
- [Reasoning block](/arc/reasoning-block): Collapsible chain-of-thought disclosure block.
- [Cube mascot](/arc/cube-mascot): Isometric 3D companion mascot with reactive expressions.
- [Ghost mascot](/arc/ghost-mascot): Floating expressive ghost companion for ambient AI presence.

## Source

- `src/AwA.Arc.Special.Ai.Mascots/Ai/PixelMascot.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
