---
title: "Gesture onboarding"
summary: "An interactive gesture-teaching carousel pairing live 10:9 mini-interfaces with an animated hand coach for swipe, press-and-hold, double-tap, and pull-to-refresh."
---

<Demo name="GestureOnboarding" />

## When to use

`GestureOnboarding` teaches hidden touch and pointer gestures by letting people practice them directly inside a guided carousel card. Each slide pairs a live 10:9 mini-interface (an inbox row to swipe, a photo tile to press and hold, a media post to double tap, and an activity feed to pull to refresh) with a translucent animated hand coach that demonstrates the motion in a seamless loop. Touching or clicking the stage clears the coach immediately; completing the gesture checks off the step, advances the completion ring, and optionally glides to the next slide until a summary screen wraps up the tour.

- **First-run tours for touch, tablet, or trackpad-heavy apps** that rely on non-obvious gestures such as swipe-to-archive or long-press previews.
- **Feature discovery cards and release walkthroughs** introducing new gesture shortcuts with hands-on practice instead of static illustrations.
- **Settings help views** where users can replay and practice gestures at their own pace.

## When not to use

- **Text-only feature announcements or marketing slides**: use [Carousel](/arc/carousel) or [Dialog](/arc/dialog).
- **Multi-field setup forms (account creation, permissions, team invites)**: use [Wizard](/arc/wizard) or [Form](/arc/form).
- **Interfaces where every action is already an obvious visible button**: do not gate onboarding behind a gesture tour when nothing is hidden.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Drop `GestureOnboarding` onto a page with no `Steps` set to render all four curated gesture slides out of the box.

```xml
@using AwA.Arc.Special

<GestureOnboarding Label="Workspace gesture tour"
                   AutoAdvance="true"
                   ShowSkip="true"
                   OnStepCompleted="@HandleStepCompleted"
                   OnCompleted="@HandleTourCompleted" />
```

### Programmatic C# usage and custom steps

When `Steps` is `null` or empty, the control uses `GestureOnboarding.CreateDefaultSteps()`. Pass custom `GestureOnboardingStep` records to include only gestures your product supports, reorder slides, or localize titles, descriptions, hints, and completion pills. Capture the instance via `OnReady` to call `Next()`, `Previous()`, `GoTo(index)`, `CompleteCurrentStep()`, `Skip()`, or `Reset()`.

```csharp
using AwA.Arc.Special;

var onboarding = new GestureOnboarding
{
    Label = "Workspace gesture tour",
    AutoAdvance = true,
    ShowSkip = true,
    Steps =
    [
        new GestureOnboardingStep(
            Id: "archive",
            Gesture: GestureKind.Swipe,
            Title: "Swipe to archive",
            Description: "Drag a thread left past the mark to file it out of your inbox.",
            Hint: "Swipe the unread message left",
            CompletedLabel: "Archived",
            Label: "Swipe"),
        new GestureOnboardingStep(
            Id: "refresh",
            Gesture: GestureKind.PullToRefresh,
            Title: "Pull to refresh",
            Description: "Pull the feed downward until the indicator arms, then release.",
            Hint: "Pull the activity feed down",
            CompletedLabel: "Refreshed",
            Label: "Pull to refresh"),
    ],
    OnStepCompleted = (step, index) => analytics.Track("gesture_learned", step.Id),
    OnSkipped = () => preferences.MarkSkipped(),
    OnCompleted = () => preferences.MarkOnboardingSeen(),
};
```

### Built-in gestures and coach tuning

| Gesture (`GestureKind`) | Live mini-interface | How to complete |
| --- | --- | --- |
| `Swipe` | Inbox message list | Drag the unread message left past the threshold (or flick left) |
| `PressAndHold` | Photo album grid | Press and hold the highlighted photo tile for 600 ms until the radial ring fills |
| `DoubleTap` | Social photo card | Tap twice within 450 ms anywhere on the card |
| `PullToRefresh` | Activity feed | Pull the feed downward with rubber-band resistance past the mark, then release |

- `AutoAdvance` (`true` by default) advances 1.3 s after completing a gesture; set `false` to let users advance manually.
- `CoachDelay` (default 2.4 s) sets how long the animated hand waits after an incomplete attempt before returning.
- `Speed` (default `1.0`) scales coach animation rate; `Speed="0"` or `IsPaused="true"` freezes the coach in each gesture's key pose while keeping all live gestures interactive.

## Anatomy and states

1. **Interactive stage** (`DrawingSurface`): 10:9 aspect ratio practice canvas (400 × 360 design space) with a floating `"Done"` pill when a step completes.
2. **Header & progress ring**: step eyebrow (`"STEP 1 OF 4"` / `"COMPLETE"`), 20 px completion ring, title, description, and prompt badge.
3. **Step navigation**: vertical numbered tab list on wide screens (`≥ 600 px`) or an expanding horizontal dot strip in compact mode (`< 600 px` or `Compact="true"`).
4. **Footer controls**: Previous button, optional Skip button (`ShowSkip="true"`), Next / Finish button, and Replay button on the completion summary.

### Content guidelines

Keep only gestures your application actually supports—two or three focused slides teach better than an exhaustive tour. Keep `ShowSkip="true"` so experienced users can dismiss onboarding cleanly, and handle both `OnSkipped` and `OnCompleted`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- One `UIClock` simulation drives every slide's physics without per-frame DOM rebuilds: velocity-preserving swipe throws, radial hold fills with underdamped peek lift, tap-anchored heart bursts, rubber-band pull-to-refresh resistance, and the translucent coach hand with motion trails and touch ripples.
- Starting an interaction fades the coach out immediately; incomplete attempts bring the coach back after `CoachDelay`. Completing the tour draws the summary checkmark stroke cleanly.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevel`) plus `IsPaused`: **Full** animates the coach, trails, ripples, and stage physics; **Reduced** or `IsPaused="true"` holds the coach in its canonical key pose while all interactive gestures still complete cleanly; **Off** snaps transitions immediately.

## Accessibility and keyboard

- The outer container is `role="group"` named by `Label`; the practice stage is a focusable `role="button"` describing the current gesture and keyboard equivalent; step tabs use `role="tablist"` / `role="tab"` with `aria-selected`.
- Slide changes, step completions, and tour completion are announced via a hidden polite `aria-live` region.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between the live stage, step tabs/dots, and Previous / Skip / Next / Replay buttons |
| `ArrowLeft` / `Delete` / `Backspace` (on Swipe stage) | Archives the unread message |
| Hold `Space` / `Enter` (on Press & hold stage) | Fills the hold ring to open the peek preview (`Escape` closes) |
| Press `Enter` / `Space` twice (on Double tap stage) | Triggers the heart burst and likes the post |
| `ArrowDown` / `Enter` / `Space` (on Pull to refresh stage) | Triggers refresh and slides in a new feed row |
| `Arrow` keys / `Home` / `End` (on step tabs) | Moves between enabled slides |
| `Escape` | Closes an open peek preview, or skips the current slide when `ShowSkip` is `true` |

## API reference

Public properties and callbacks on `GestureOnboarding`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | Overrides accent color for ripples, trails, rings, archive tray, heart burst, and completion marks. |
| `AutoAdvance` | `bool` | `true` | Automatically advances to the next slide 1.3 s after completing a gesture. |
| `CoachDelay` | `TimeSpan` | `2.4s` | Delay before the animated hand coach reappears after user interaction stops. |
| `Compact` | `bool?` | `null` | Layout override; `null` switches automatically to stacked compact layout below 600 px. |
| `CurrentIndex` | `int?` | `null` | Optional controlled active slide index. |
| `IsCompleted` | `bool?` | `null` | Optional controlled tour completion state. |
| `IsPaused` | `bool` | `false` | Holds the animated coach in its canonical key pose while keeping all interactive gestures active. |
| `Label` | `string` | `"Gesture onboarding"` | Accessible name of the onboarding carousel group. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `ShowProgress` | `bool` | `true` | Shows the step list/dot strip and 20 px completion progress ring. |
| `ShowSkip` | `bool` | `true` | Shows the Skip action on incomplete slides. |
| `Speed` | `double` | `1` | Speed multiplier for the animated coach (`0` holds the coach in its canonical pose). |
| `Steps` | `IReadOnlyList<GestureOnboardingStep>?` | `null` | Custom gesture slides; defaults to the four built-in steps. |
| `OnCompleted` | `Action?` | `null` | Invoked when the entire tour finishes. |
| `OnReady` | `Action<GestureOnboarding>?` | `null` | Invoked once mounted for calling `Next()`, `Previous()`, `GoTo()`, `CompleteCurrentStep()`, `Skip()`, or `Reset()`. |
| `OnSelectionChanged` | `Action<int>?` | `null` | Invoked when the active slide index changes. |
| `OnSkipped` | `Action?` | `null` | Invoked when the user skips a step via Skip or `Escape`. |
| `OnStepCompleted` | `Action<GestureOnboardingStep, int>?` | `null` | Invoked whenever an individual gesture step is completed. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Optional inline CSS style appended to the root container. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full animated coach trails, touch ripples, and spring stage physics. |
| `Reduced` | `1` | Holds coach in static key pose and snaps stage transitions while keeping gestures interactive. |
| `Off` | `2` | All motion disabled; stage and coach snap immediately. |

### `GestureKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Swipe` | `0` | Swipe an inbox message row horizontally past the threshold to trigger Archive. |
| `PressAndHold` | `1` | Press and hold a photo tile while a radial ring fills to open a peek preview. |
| `DoubleTap` | `2` | Double tap a media card to pop a springy heart burst at the tap point. |
| `PullToRefresh` | `3` | Pull an activity feed downward with rubber-band resistance to spin the indicator and load a new row. |

### `GestureOnboardingStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier tracked for step completion state. |
| `Gesture` | `GestureKind` | `—` | Interactive gesture simulation rendered on the slide stage. |
| `Title` | `string` | `—` | Slide heading displayed beside or below the stage. |
| `Description` | `string` | `—` | Supporting explanation describing the gesture outcome. |
| `Hint` | `string` | `—` | Action prompt badge displayed before the step is completed. |
| `CompletedLabel` | `string` | `—` | Badge and floating pill label displayed after completing the gesture. |
| `Label` | `string?` | `null` | Short step tab label; falls back to `Title` when omitted. |
| `IsEnabled` | `bool` | `true` | Whether this slide can be selected and practiced. |
| `IsVisible` | `bool` | `true` | Whether this slide is shown in the carousel. |

## Related

- [Stretch refresh](/arc/stretch-refresh): Production pull-to-refresh container for live scrollable feeds.
- [Slide to confirm](/arc/slide-to-confirm): Single deliberate horizontal swipe confirmation control.
- [Cursor trail draw](/arc/cursor-trail-draw): Interactive freehand whiteboard with shape snapping.
- [Carousel](/arc/carousel): General-purpose slide carousel for static media or cards.

## Source

- `src/AwA.Arc.Special.Motion/Cursor/GestureOnboarding.cs`
- NuGet package: `AwAUI.Arc.Special`
