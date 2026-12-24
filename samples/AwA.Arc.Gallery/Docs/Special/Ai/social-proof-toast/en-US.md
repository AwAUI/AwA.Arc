---
title: "Social proof toast"
summary: "A depth-stacked social proof notification deck for landing and pricing pages: recent trials, upgrades, and verified purchases rise into the front every few seconds, pausing and fanning out on hover or keyboard focus so visitors can inspect or dismiss any item."
---

<Demo name="Interactive Playground" />

## When to use

`SocialProofToast` surfaces live customer momentum on marketing and conversion pages—recent Pro trials, team seat upgrades, and verified purchases. Every `Interval` (after `InitialDelay`), a new 64 px toast rises to the front while earlier cards step back `10 px` and shrink `5%` per depth layer. Hovering or moving keyboard focus into the stack pauses the dwell countdown without losing remaining time and fans the cards out with an `8 px` gap so visitors can read, click (when `IsSelectable`), or dismiss any toast.

- **Landing and pricing pages** highlighting recent trials, upgrades, or seat expansions.
- **Launch and waitlist pages** showing a live stream of teams joining in real time.
- **Checkout sidebars** spotlighting verified purchases from real organizations.

## When not to use

- **Feedback confirming the visitor's own action** (saved, copied, failed): use [Toast](/arc/toast).
- **In-app operational activity** inside a signed-in workspace: use [Activity feed](/arc/activity-feed).
- **Pages without real backend events**: fabricated social proof erodes trust—reserve `Simulation` strictly for documentation and design previews.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and growth controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Provide real events in `Events` ordered oldest first, or leave `Events` empty and call `Push(socialProofEvent)` whenever a server-sent event arrives. Set `Position` to `BottomLeft`, `BottomRight`, `TopLeft`, or `TopRight` on real pages (top corners stack downward), and keep `Inline` (default) inside docs or flow containers.

```xml
@using AwA.Arc.Special.Ai

<SocialProofToast Events="@_recentEvents"
                  Position="SocialProofToastPosition.BottomLeft"
                  MaxVisible="3"
                  IntervalMs="4000"
                  Limit="6"
                  IsSelectable="true"
                  OnSelect="@(ev => NavigateToCustomerStory(ev.Id))"
                  OnDismiss="@(ev => TrackDismiss(ev.Id))" />
```

```csharp
var stack = new SocialProofToast
{
    Events = recentSignups.Select(r => new SocialProofEvent(
        Id: r.Id,
        Name: r.FirstName,
        Action: r.Action,
        Meta: r.City,
        Time: r.CreatedAt,
        Actor: r.IsCompany ? SocialProofActor.Company : SocialProofActor.Person,
        IsVerified: r.IsPaid,
        VerifiedLabel: r.IsPaid ? "Verified purchase" : null)).ToList(),
    Position = SocialProofToastPosition.BottomRight,
    MaxVisible = 3,
    Interval = TimeSpan.FromSeconds(4.5),
    Limit = 8,
    OnShown = ev => analytics.Track("social_proof_impression", ev.Id),
    OnDismiss = ev => analytics.Track("social_proof_dismissed", ev.Id),
};

// Push a live event from SSE/WebSocket immediately to the front:
stack.Push(new SocialProofEvent("live-42", "Northwind Labs", "upgraded to 24 seats", "Team plan", "Just now", SocialProofActor.Company, true));
```

### Anatomy

1. **Depth-stacked deck**: up to `MaxVisible` (`1..5`, default `3`) 64 px cards sharing a single retained `DrawingSurface`; back cards step back `10 px` and scale down `5%` per depth while fading out covered text over `160 ms`.
2. **Actor mark**: 36 px circular avatar (initials or tint) for `SocialProofActor.Person`, or a rounded square with 24 × 24 `Logo` / first-letter monogram for `SocialProofActor.Company`.
3. **Single-line sentence**: medium-weight `Name` + `Action` truncated with an ellipsis.
4. **Meta, time, & verified badge**: `Meta`, relative `Time` (`Just now`, `4 min ago`, `2 h ago`) or literal `TimeText`, and verified checkmark badge (`IsVerified` / `VerifiedLabel`).
5. **Dismiss & dwell hairline**: 24 px dismiss button (visible on hover/focus and always on touch screens) plus a subtle bottom dwell progress hairline (`ShowDwellHairline`) on the front toast.

### Live Push & Imperative Controls

Use `Push(...)` to insert real-time billing or signup events immediately at the front of the deck and reset the dwell timer, toggle `IsPaused` while preserving `Remaining` seconds, or call `Restart()` to reset and replay the feed cleanly.

<Demo name="Live Push & Imperative Controls" />

### Simulation, localization, and design tokens

For offline previews, set `Simulation` (`SocialProofToastSimulation`) with `SocialProofToastSimulationEvent` entries carrying `Ago` offsets; relative timestamps are recomputed fresh on every loop pass so copy never drifts. Replace `Labels` with a custom `SocialProofToastLabels` instance to translate `"Recent activity"`, `"Verified"`, relative time formatters, and dismiss announcements.

`SocialProofToast` honors `Class` and `Rest`, rendering its retained surface with `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

`SocialProofToast` renders the entire stacked deck onto a single retained `DrawingSurface` driven by one `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| New toast entrance | Rises `16 px` and fades in; back cards step back `10 px` and `-5%` scale on a bounce-free `MoveSpring` (`0.24 s`) | Fades in; back cards move immediately | Instant snap |
| Covered back-card content | Fades out over `160 ms` so text never overlaps | Same `160 ms` fade | Instant snap |
| Hover / focus fan-out | Fans out with `8 px` gaps on `0.24 s` bounce-free spring | Instant snap | Instant snap |
| Dismiss & overflow exit | Fades & scales slightly over `160 ms`; remaining cards close the gap on spring | Fades; rest move immediately | Instant snap |

## Accessibility and keyboard

- **Non-intrusive region**: the stack is exposed as a labelled `role="region"` (`"Recent activity"`); arriving toasts do **not** interrupt screen readers every few seconds—only explicit dismissals announce via `aria-live="polite"`.
- **Actionable dismiss buttons & hover/focus pause**: each dismiss button names the toast (`"Dismiss: Sofia started a Pro trial"`); hovering or focusing inside the stack pauses the countdown and fans cards out so nothing moves under the user.
- **Non-color verification**: verified purchases display a checkmark icon paired with a text label rather than color alone.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves to the dismiss button of each visible toast (and each toast card when `IsSelectable="true"`), pausing the cycle while focus remains inside. |
| `ArrowUp` / `ArrowDown` | Moves focus between stacked toasts. |
| `Enter` / `Space` | Dismisses the toast from its dismiss button, or triggers `OnSelect` on a selectable toast. |
| `Escape` | Dismisses the focused or front toast and announces politely. |

## API reference

Public properties and callbacks on `SocialProofToast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the stack automatically cycles through events (default `true`). |
| `ExpandOnHover` | `bool` | `true` | Fans the stack out while hovered or holding keyboard focus (default `true`). |
| `InitialDelay` | `TimeSpan` | `800ms` | Delay before the first toast appears when `Prefill` is `0`. |
| `Interval` | `TimeSpan` | `3.6s` | Dwell duration between toasts; remaining time is preserved across hover and focus pauses. |
| `IntervalMs` | `int` | `3600` | Dwell duration between toasts in milliseconds (synced with `Interval`). |
| `IsPaused` | `bool` | `false` | Pauses the cycle externally (such as while a modal or cookie banner is open). |
| `IsSelectable` | `bool` | `false` | Makes each toast clickable to invoke `OnSelect`. |
| `Labels` | `SocialProofToastLabels` | `Default` | Complete localization table for region name, relative times, and dismiss announcements. |
| `Limit` | `int?` | `null` | Stops cycling after showing this many toasts in a session (`null` cycles indefinitely). |
| `Loop` | `bool` | `true` | Restarts from the beginning after reaching the end of `Events` (default `true`). |
| `MaxVisible` | `int` | `3` | Maximum toasts stacked simultaneously (`1..5`, default `3`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Position` | `SocialProofToastPosition` | `Inline` | `Inline` in layout flow or pinned to `BottomLeft`, `BottomRight`, `TopLeft`, or `TopRight`. |
| `Prefill` | `int` | `0` | Number of initial toasts shown immediately on mount without entrance animation. |
| `ShowDwellHairline` | `bool` | `true` | Renders a bottom dwell progress hairline along the front toast. |
| `Simulation` | `SocialProofToastSimulation?` | `null` | Simulated feed recomputing relative timestamps on each pass. |
| `Events` | `IReadOnlyList<SocialProofEvent>?` | `Default feed` | Ordered event feed (oldest first); overrides `Simulation` when non-empty. |
| `OnDismiss` | `Action<SocialProofEvent>?` | `null` | Raised when a visitor dismisses a toast. |
| `OnReady` | `Action<SocialProofToast>?` | `null` | Optional callback invoked after mount with this instance for imperative control. |
| `OnSelect` | `Action<SocialProofEvent>?` | `null` | Raised when a visitor activates a toast while `IsSelectable` is enabled. |
| `OnShown` | `Action<SocialProofEvent>?` | `null` | Raised each time a toast enters the front of the stack (for impression tracking). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsCycling` | `bool` | `true` | Read-only flag indicating whether the dwell timer is actively advancing. |
| `IsFanned` | `bool` | `false` | Read-only flag indicating whether the deck is currently fanned out due to hover or focus. |
| `IsHovered` | `bool` | `false` | Read-only flag indicating whether the pointer is over the stack. |
| `Remaining` | `double` | `0.8` | Read-only remaining seconds until the next toast advances. |
| `ShownCount` | `int` | `0` | Read-only count of prefilled and cycled toasts shown in the current session. |
| `VisibleEvents` | `IReadOnlyList<SocialProofEvent>` | `Empty` | Read-only list of events currently on screen, front first (excluding exiting cards). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full 0.24 s bounce-free entrance, depth step-back, fan-out springs, and 160 ms fades. |
| `Reduced` | `1` | Reduced motion: quick opacity fades without entrance rise or spring travel. |
| `Off` | `2` | Motion disabled: new cards, fan-outs, and dismissals snap immediately. |

### `SocialProofActor` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Person` | `0` | Individual user: circular avatar displaying initials or custom `AvatarTint`. |
| `Company` | `1` | Organization or team: rounded square showing `Logo` or first-letter monogram. |

### `SocialProofEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the social proof event. |
| `Name` | `string` | `—` | Person's first name or company name shown in medium weight. |
| `Action` | `string` | `—` | Short concrete activity phrase (`"started a Pro trial"`). |
| `Meta` | `string?` | `—` | Optional single-fact context such as city or seat count. |
| `TimeText` | `string?` | `—` | Preformatted relative time string shown verbatim when `Time` is omitted. |
| `Actor` | `SocialProofActor` | `—` | Whether the actor renders as `Person` (circle) or `Company` (rounded square). |
| `IsVerified` | `bool` | `—` | Displays the verified checkmark badge beside the timestamp. |
| `VerifiedLabel` | `string?` | `—` | Custom badge text overriding `Labels.Verified` (such as `"Verified purchase"`). |
| `Time` | `DateTimeOffset?` | `—` | Event timestamp formatted dynamically as `"Just now"`, `"4 min ago"`, etc. |
| `Logo` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG logo rendered for `Company` actors. |
| `AvatarTint` | `Color?` | `—` | Optional background tint for the avatar or monogram mark. |
| `ShowsVerified` | `bool` | `—` | Computed flag true when `IsVerified` is true or `VerifiedLabel` is non-empty. |
| `Sentence` | `string` | `—` | Combined single-line string (`"{Name} {Action}"`) used for display and accessibility. |

### `SocialProofToastLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | Accessible `aria-label` of the toast stack region. |
| `Verified` | `string` | `—` | Default verified badge text when `VerifiedLabel` is `null`. |
| `Separator` | `string` | `—` | Separator glyph rendered between `Meta` and timestamp. |
| `JustNow` | `string` | `—` | Relative label for events less than 1 minute old. |
| `MinutesAgo` | `Func<long, string>` | `—` | Formatter for minute-old timestamps (`"4 min ago"`). |
| `HoursAgo` | `Func<long, string>` | `—` | Formatter for hour-old timestamps (`"2 h ago"`). |
| `DaysAgo` | `Func<long, string>` | `—` | Formatter for day-old timestamps (`"3 d ago"`). |
| `Dismiss` | `Func<string, string>` | `—` | Accessible name formatter for a toast's dismiss button (`"Dismiss: {sentence}"`). |
| `DismissedStatus` | `Func<string, string>` | `—` | Polite live announcement formatter after a toast is dismissed. |

### `SocialProofToastPosition` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Inline` | `0` | Placed inline in layout flow filling container width (ideal for docs and previews). |
| `BottomLeft` | `1` | Pinned 24 px from the bottom-left viewport corner. |
| `BottomRight` | `2` | Pinned 24 px from the bottom-right viewport corner. |
| `TopLeft` | `3` | Pinned 24 px from the top-left viewport corner; stack grows downward. |
| `TopRight` | `4` | Pinned 24 px from the top-right viewport corner; stack grows downward. |

### `SocialProofToastSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Events` | `IReadOnlyList<SocialProofToastSimulationEvent>` | `—` | Ordered simulated events (oldest first) with relative `Ago` offsets. |

### `SocialProofToastSimulationEvent` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Event` | `SocialProofEvent?` | `—` | Event template whose `Time` is recomputed as `now - Ago` on every loop pass. |
| `Ago` | `TimeSpan` | `—` | Relative offset before loop start so copy like `"14 min ago"` never drifts. |

## Related

- [Toast](/arc/toast): Transient confirmation toast for the user's own immediate action.
- [Activity feed](/arc/activity-feed): Chronological event list inside authenticated workspaces.
- [Avatar](/arc/avatar): Circular user portrait or initials badge.
- [Referral card](/arc/referral-card): Give-and-get referral program card with funnel counters.
- [Live visitors](/arc/live-visitors): Compact real-time visitor presence indicator.

## Source

- `src/AwA.Arc.Special.Growth/Ai/SocialProofToast.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
