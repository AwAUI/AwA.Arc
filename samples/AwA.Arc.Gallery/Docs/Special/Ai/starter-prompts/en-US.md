---
title: "Starter prompts"
summary: "Grid of clickable starter prompt suggestion pills."
---

<Demo name="Interactive Playground" />

## When to use

`StarterPrompts` — Grid of clickable starter prompt suggestion pills.

- Use when you need grid of clickable starter prompt suggestion pills.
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
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Cards-Only Deck (External Composer)

Disable ShowsComposer to pair the category tabs, shuffle deck, and starter cards with your own custom chat input. Card picks still invoke OnPromptSelected.

<Demo name="Cards-Only Deck (External Composer)" />

### Loading Skeleton Rhythm

While starters are fetched asynchronously, placeholder cards hold the exact grid geometry and breathe gently on a 1.6 s cycle under Full motion.

<Demo name="Loading Skeleton Rhythm" />

## Anatomy and states

`StarterPrompts` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Category filter tabs (All first, empty categories hidden) with a critically damped 0.26 s gliding active pill, roving tabindex, and `ArrowLeft`/`ArrowRight`/`Home`/`End` keyboard navigation.
- Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation.
- Integrated composer with 160 ms picked-prompt fade-in, model chip, retained footer status crossfade (Sending spinner / Sent check / Stopped square / Failed alert + Retry), round ArrowUp ↔ Stop square morph button, and polite live-region announcements.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Category filter tabs (All first, empty categories hidden) with a critically damped 0.26 s gliding active pill, roving tabindex, and `ArrowLeft`/`ArrowRight`/`Home`/`End` keyboard navigation.
- **Semantic roles**: `group`, `heading`, `status`, `tab`, `tablist`.
- **ARIA attributes**: `aria-disabled`, `aria-hidden`, `aria-label`, `aria-level`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Empty-state AI launcher rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Greeting heading and quiet description line with responsive Narrow step (< 480 px).
- **Responsive**: Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation.
- **Performance**: Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation.

## API reference

Public properties and callbacks on `StarterPrompts`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | Optional alias for VisibleCount (1:1 `AwA.Arc.StarterPrompts.Count`). |
| `Description` | `string?` | `"Pick a starter below or write your own instruction."` | One quiet line under the heading; null or empty hides it. |
| `Greeting` | `string?` | `"What would you like to work on?"` | The heading above the tabs; null or empty hides it. |
| `IsLoading` | `bool` | `false` | Shows breathing placeholder skeleton cards and disables Shuffle and card clicks. |
| `Labels` | `StarterPromptsLabels` | `Default` | Complete localization table for visible copy, accessible card names, and polite announcements. |
| `ModelMark` | `SvgDocument?` | `SvgDocument` | Optional 24×24 stroked model mark shown beside ModelName; defaults to Sparkles. |
| `ModelName` | `string?` | `null` | Optional model name shown in the composer footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Placeholder` | `string?` | `"Ask anything..."` | Composer placeholder text. |
| `SelectedCategory` | `string` | `"all"` | Initial active category id; All interleaves categories round-robin. |
| `ShowsComposer` | `bool` | `true` | Whether to show the built-in prompt composer below the card grid. |
| `SimulatedSendDuration` | `TimeSpan` | `TimeSpan` | Simulated send duration when no custom async task is supplied in OnSubmitAsync. |
| `Text` | `string?` | `null` | Initial composer text. |
| `VisibleCount` | `int` | `4` | Number of card slots visible at once (clamped to 1..12). Fixed slots prevent layout jump. |
| `Categories` | `IReadOnlyList<StarterPromptCategory>?` | `null` | The category filter tabs in order. `All` is prepended automatically and empty tabs are hidden. |
| `Prompts` | `IReadOnlyList<StarterPrompt>?` | `null` | The starter prompts catalog. Null uses DefaultPrompts; empty shows no cards. |
| `OnCategoryChanged` | `Action<string>?` | `null` | Invoked when the active category tab changes. |
| `OnPromptSelected` | `Action<StarterPrompt>?` | `null` | Invoked when a starter card is picked. |
| `OnReady` | `Action<StarterPrompts>?` | `null` | Invoked once when mounted, exposing the live component instance. |
| `OnSendStatusChanged` | `Action<StarterPromptsSendStatus>?` | `null` | Invoked when SendStatus changes. |
| `OnSubmit` | `Action<string>?` | `null` | Invoked when the composer submits a non-empty prompt. |
| `OnSubmitAsync` | `Action<StarterPromptsSubmitContext>?` | `null` | Optional async submit handler receiving StarterPromptsSubmitContext. Assign Sending to drive real async sending, cancellation, and error states. |
| `Class` | `string?` | `null` | Additional CSS utility classes on the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCategory` | `string` | `not extracted` | Read-only active category state exposed by the component. |
| `CurrentText` | `string` | `not extracted` | Read-only current text state exposed by the component. |
| `SendError` | `string?` | `not extracted` | Read-only send error state exposed by the component. |
| `SendStatus` | `StarterPromptsSendStatus` | `not extracted` | Read-only send status state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `StarterPrompt` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Prompt` | `string` | `—` | The starter prompt the message came from, or null when written manually. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `AppName` | `string?` | `—` | Text data supplied by the consuming application. |
| `App` | `StarterPromptApp?` | `—` | Structured data supplied by the consuming application. |

### `StarterPromptApp` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The app's name as people know it ("Mail"); shown on the card and read by screen readers. |
| `Mark` | `SvgDocument?` | `—` | The app's mark: a 24×24 stroked glyph drawn in a tinted square. Null shows the first letter of the name. |

### `StarterPromptCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |

### `StarterPromptsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `All` | `string` | `—` | The first tab, holding every starter. |
| `Shuffle` | `string` | `—` | The shuffle button. |
| `ShuffleName` | `string` | `—` | The shuffle button's accessible name. |
| `Loading` | `string` | `—` | The name of the starter cards while they load. |
| `CardName` | `Func<string, string, string, string>` | `—` | A card's accessible name, from its title, its app's name (or null) and its category's label (or null). |
| `Composer` | `string` | `—` | The composer's accessible name. |
| `Send` | `string` | `—` | The send button's name. |
| `StopSending` | `string` | `—` | The send button's name while a message is in flight. |
| `Sending` | `string` | `—` | The footer status while sending. |
| `Sent` | `string` | `—` | The footer status once sent. |
| `SentSimulated` | `string` | `—` | The footer status once a simulated send finished. |
| `Stopped` | `string` | `—` | The footer status after the person stopped a send. |
| `Failed` | `string` | `—` | The footer status of a failed send whose error has no message. |
| `Retry` | `string` | `—` | The button that sends a failed message again. |
| `ModelName` | `Func<string, string>` | `—` | The name of the model chip in the footer, from the model's name. |
| `Picked` | `Func<string, string>` | `—` | Announced when a card is picked, from its title. |
| `Shuffled` | `Func<int, string>` | `—` | Announced after a shuffle, from the number of cards on screen. |
| `SendingAnnouncement` | `string` | `—` | Announced when a send starts. |
| `SentAnnouncement` | `string` | `—` | Announced when a send finished. |
| `SentSimulatedAnnouncement` | `string` | `—` | Announced when a simulated send finished. |

### `StarterPromptsSendStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing is being sent. |
| `Sending` | `1` | The in-flight send task. Throw from it to enter Failed; leave null to simulate. |
| `Sent` | `2` | The message was sent: a check and "Sent", and the composer is empty again. |
| `Stopped` | `3` | The person stopped the send; the text is kept. |
| `Failed` | `4` | The send failed: an alert icon, the message and Retry; the text is kept. |

### `StarterPromptsSubmitContext` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `string` | `—` | The composer's trimmed message text. |
| `Prompt` | `StarterPrompt?` | `—` | The starter prompt the message came from, or null when written manually. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the person presses Stop or Escape, or when the control unmounts. |
| `Sending` | `Task?` | `—` | The in-flight send task. Throw from it to enter Failed; leave null to simulate. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/StarterPrompts.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
