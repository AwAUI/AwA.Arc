---
title: "Social proof toast"
summary: "Live signup/adoption social proof notification toast."
---

<Demo name="Interactive Playground" />

## When to use

`SocialProofToast` — Live signup/adoption social proof notification toast.

- Use when you need live signup/adoption social proof notification toast.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Live Push & Imperative Controls

Push real-time billing or signup events immediately to the front of the stack, pause/resume while keeping remaining dwell time, or restart the feed.

<Demo name="Live Push & Imperative Controls" />

## Anatomy and states

`SocialProofToast` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.
- Supports real event feeds (Events), Push for live incoming events, Simulation passes with non-drifting relative times, Prefill, Limit, Loop, Labels localization, Light/Dark OKLCH parity, and `Full`/`Reduced`/`Off` motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.
- Hover and keyboard focus pause the dwell countdown while preserving remaining time and fan the stack out; `Escape` dismisses the focused or front toast and announces politely via `aria-live="polite"`.
- **Semantic roles**: `region`, `status`.
- **ARIA attributes**: `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.
- **Responsive**: Hover and keyboard focus pause the dwell countdown while preserving remaining time and fan the stack out; `Escape` dismisses the focused or front toast and announces politely via `aria-live="polite"`.
- **Performance**: Depth-stacked live social proof notifications for landing and pricing pages engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers: Single retained DrawingSurface rendering the depth-stacked toast deck, avatar/monogram/logo marks, single-line title, meta/time + verified badge row, dismiss button, and subtle bottom dwell progress hairline.

## API reference

Public properties and callbacks on `SocialProofToast`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Whether the stack automatically cycles through events (default true). |
| `ExpandOnHover` | `bool` | `true` | Fans the stack out while it is hovered or holds keyboard focus (default true). |
| `InitialDelay` | `TimeSpan` | `TimeSpan` | Time before the first toast when not prefilled (default 800 ms). |
| `Interval` | `TimeSpan` | `TimeSpan` | Time between toasts (default 3.6 s). The countdown keeps its remaining time across hover and focus pauses. |
| `IntervalMs` | `int` | `3600` | Time between toasts in milliseconds (default 3600). Synced with Interval. |
| `IsPaused` | `bool` | `false` | Pauses the cycle from outside, for example while a modal or cookie banner is open. |
| `IsSelectable` | `bool` | `false` | Makes each toast clickable to raise OnSelect. |
| `Labels` | `SocialProofToastLabels` | `SocialProofToastLabels` | Label and localization strings consumed by the component. |
| `Limit` | `int?` | `null` | Stops after this many toasts in a session, so the page stays calm. Null shows toasts indefinitely. |
| `Loop` | `bool` | `true` | Starts the feed over when it ends. False stops after the last event (default true). |
| `MaxVisible` | `int` | `3` | How many toasts stack at once (1..5, default 3). Older ones fade out from the back. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides the global ArcMotionLevel for this stack. |
| `Position` | `SocialProofToastPosition` | `Inline` | Inline in layout or pinned to BottomLeft, BottomRight, TopLeft, or TopRight (top corners stack downward). |
| `Prefill` | `int` | `0` | How many toasts already show when the stack appears, without an entrance. |
| `ShowDwellHairline` | `bool` | `true` | Shows a subtle dwell progress hairline along the bottom edge of the front toast (default true). |
| `Simulation` | `SocialProofToastSimulation?` | `null` | Simulated feed whose relative times are recomputed fresh on each pass so copy never drifts. |
| `Events` | `IReadOnlyList<SocialProofEvent>?` | `Default feed` | Ordered feed (oldest first). Wins over Simulation when non-empty. |
| `OnDismiss` | `Action<SocialProofEvent>?` | `null` | Raised when a visitor dismisses a toast. |
| `OnReady` | `Action<SocialProofToast>?` | `null` | Optional callback invoked after mount with this instance (useful for imperative control & tests). |
| `OnSelect` | `Action<SocialProofEvent>?` | `null` | Raised when a visitor clicks/activates a toast while selectable. |
| `OnShown` | `Action<SocialProofEvent>?` | `null` | Raised each time a toast appears, for impression tracking. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsCycling` | `bool` | `not extracted` | Read-only is cycling state exposed by the component. |
| `IsFanned` | `bool` | `not extracted` | Read-only is fanned state exposed by the component. |
| `IsHovered` | `bool` | `not extracted` | Read-only is hovered state exposed by the component. |
| `Remaining` | `double` | `not extracted` | Read-only remaining state exposed by the component. |
| `ShownCount` | `int` | `not extracted` | Read-only shown count state exposed by the component. |
| `VisibleEvents` | `IReadOnlyList<SocialProofEvent>` | `not extracted` | The events currently on screen, front first (excluding exiting toasts). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SocialProofActor` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Person` | `0` | A person: a round avatar with their portrait/mark, or their initials. |
| `Company` | `1` | A company: a rounded square with its logo mark, or the first letter of its name. |

### `SocialProofEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Action` | `string` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |
| `TimeText` | `string?` | `—` | Text data supplied by the consuming application. |
| `Actor` | `SocialProofActor` | `—` | Structured data supplied by the consuming application. |
| `IsVerified` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `VerifiedLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `Time` | `DateTimeOffset?` | `—` | Structured data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `AvatarTint` | `Color?` | `—` | Structured data supplied by the consuming application. |
| `ShowsVerified` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Sentence` | `string` | `—` | Text data supplied by the consuming application. |

### `SocialProofToastLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `—` | The accessible name of the stack's region. |
| `Verified` | `string` | `—` | The verified badge's label when the event does not give its own. |
| `Separator` | `string` | `—` | What goes between the meta and the time. |
| `JustNow` | `string` | `—` | A time less than a minute ago. |
| `MinutesAgo` | `Func<long, string>` | `—` | A time minutes ago: "4 min ago". |
| `HoursAgo` | `Func<long, string>` | `—` | A time hours ago: "2 h ago". |
| `DaysAgo` | `Func<long, string>` | `—` | A time days ago: "3 d ago". |
| `Dismiss` | `Func<string, string>` | `—` | The name of a toast's dismiss button, from its sentence: "Dismiss: Sofia started a Pro trial". |
| `DismissedStatus` | `Func<string, string>` | `—` | What the polite status announces after a dismissal, from the toast's sentence. |

### `SocialProofToastPosition` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Inline` | `0` | In the layout, filling its container's width (docs and previews). New toasts arrive at the bottom. |
| `BottomLeft` | `1` | Pinned to the viewport's bottom left corner, 24px from the edges. |
| `BottomRight` | `2` | Pinned to the viewport's bottom right corner, 24px from the edges. |
| `TopLeft` | `3` | Pinned to the viewport's top left corner, 24px from the edges; the stack grows downward. |
| `TopRight` | `4` | Pinned to the viewport's top right corner, 24px from the edges; the stack grows downward. |

### `SocialProofToastSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Events` | `IReadOnlyList<SocialProofToastSimulationEvent>` | `—` | The events, oldest first. |

### `SocialProofToastSimulationEvent` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Event` | `SocialProofEvent?` | `—` | What happened and who did it. Its Time is replaced by now minus Ago on every pass. |
| `Ago` | `TimeSpan` | `—` | How long before the pass started it happened, so the feed reads "14 min ago" on every pass instead of drifting. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/SocialProofToast.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
