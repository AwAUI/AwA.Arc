---
title: "Ghost text"
summary: "Inline tab-to-accept predictive ghost-text completion."
---

<Demo name="Interactive inline AI autocomplete" />

## When to use

`GhostText` — Inline tab-to-accept predictive ghost-text completion.

- Use when you need inline tab-to-accept predictive ghost-text completion.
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

### Scripted live simulation

Attach GhostTextSimulation.CreateDefault() with empty text to play a looping demonstration: types each line with deterministic cadence, thinks for 520 ms, streams 3–6 word chunks every 90 ms, accepts with Tab and word-by-word, and hands over immediately on click or focus.

<Demo name="Scripted live simulation" />

### Single-line & Plain card variants

Set IsMultiline = false to place the hints and chip inline at the trailing edge of a 44 px single-line field, or Variant = GhostTextVariant.Plain to sit flush inside your own card container.

<Demo name="Single-line & Plain card variants" />

## Anatomy and states

Use GhostText for inline predictive completions where users can type through suggestions naturally, accept with Tab, accept word-by-word with Cmd/Ctrl+Right, cycle alternatives with Alt+], or dismiss with Escape.

`GhostText` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Inline AI ghost-text autocomplete editor engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Unified single-paragraph text + dimmed inline ghost completion (GhostTextEditorEngine) using `ParagraphBuilder` fast recolor reuse: 140 ms per-chunk opacity fade-in, 110 ms exit fade-out, 200 ms OKLab ink-merge from ghost ink to text ink with subtle accept flash, and smooth 530 ms blinking caret.
- Retained 24 px pill chip (GhostTextChipEngine) with 200 ms right-edge-anchored width tween, 100/160 ms state crossfade, shimmering `Thinking`, `Tab to accept` / `Tap to accept`, 1400 ms `Accepted` hold, and `No suggestion · Retry`.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Full keyboard workflow: `Tab` full accept, `Cmd/Ctrl/Alt+Right` word-by-word partial accept, `Escape` dismiss, `Alt+]` candidate cycling, and typing through the ghost in place without re-requesting.
- **ARIA attributes**: `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: 180 ms bounce-free multi-line height tween (`Rows` to `MaxRows`) and single-line inline chip layout.

## API reference

Public properties and callbacks on `GhostText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `TimeSpan` | Debounce delay before calling the suggest function (official 1:1 alias for DelayMs). |
| `DelayMs` | `int` | `220` | Debounce delay in milliseconds before requesting a new completion. |
| `Disabled` | `bool` | `false` | Disables interaction and reduces opacity to 0.55. |
| `IsHintVisible` | `bool` | `true` | Shows the chip and keyboard shortcut hints. |
| `IsMultiline` | `bool` | `true` | Growing multi-line field with label/footer rows, or 44 px single-line field with inline chip. |
| `Label` | `string?` | `null` | Optional quiet label shown above a multi-line field. |
| `Labels` | `GhostTextLabels` | `Default` | All localizable chip, keycap, hint, and screen-reader strings. |
| `MaxRows` | `int` | `10` | Maximum visible lines before scrolling in multi-line mode (default 10). |
| `MinLength` | `int` | `3` | Minimum trimmed characters required before requesting. |
| `Model` | `GhostTextModel?` | `null` | Model metadata (name + optional 12 px mark + mark color) matching official `AwA.Arc.GhostText.Model`. |
| `ModelName` | `string` | `"GPT-4o mini"` | Model name shown in the idle chip (legacy convenience property; overridden by Model when set). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | A one-off polite screen-reader announcement. |
| `Placeholder` | `string` | `"Start typing to trigger inline AI completion..."` | Placeholder shown when the field is empty. |
| `Rows` | `int` | `3` | Minimum visible lines in multi-line mode (default 3). |
| `Simulation` | `GhostTextSimulation?` | `null` | Scripted typing, streaming, and accept loop; clicking or focusing takes over. |
| `Text` | `string?` | `Default starter / empty with Simulation` | Initial or controlled field text. |
| `Variant` | `GhostTextVariant` | `Default / Field` | Bordered field, Compact, or Plain flush layout. |
| `Footer` | `string?` | `null` | Optional note shown at the start of the footer row in multi-line mode. |
| `OnAccepted` | `Action<string>?` | `null` | Invoked when a completion (or next word) is accepted (legacy callback). |
| `OnAcceptedDetail` | `Action<GhostTextAcceptedEventArgs>?` | `null` | Invoked with full GhostTextAcceptedEventArgs when a completion or word is accepted. |
| `OnDismissed` | `Action?` | `null` | Invoked when a completion is dismissed (legacy callback). |
| `OnDismissedDetail` | `Action<GhostTextDismissedEventArgs>?` | `null` | Invoked with full GhostTextDismissedEventArgs when a completion is dismissed. |
| `OnReady` | `Action<GhostText>?` | `null` | Invoked once when the component has mounted (useful for imperative handles and tests). |
| `OnStatusChanged` | `Action<GhostTextStatus>?` | `null` | Invoked when the suggestion status changes (legacy callback). |
| `OnStatusChangedDetail` | `Action<GhostTextStatusChangedEventArgs>?` | `null` | Invoked with full GhostTextStatusChangedEventArgs when the status changes. |
| `OnTextChanged` | `Action<string>?` | `null` | Invoked whenever the text changes. |
| `Suggest` | `Func<string, string>?` | `null` | Legacy synchronous completion resolver given the current text. |
| `SuggestAsync` | `GhostTextSuggest?` | `null` | Official 1:1 suggestion resolver supporting text, Task{TResult}, IAsyncEnumerable{T} streams, or candidates. |
| `SuggestCandidates` | `Func<string, IReadOnlyList<string>>?` | `null` | Optional multi-candidate resolver enabling Alt+] candidate cycling. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CandidateCount` | `int` | `not extracted` | Read-only candidate count state exposed by the component. |
| `CandidateIndex` | `int` | `not extracted` | Read-only candidate index state exposed by the component. |
| `IsStreaming` | `bool` | `not extracted` | Read-only is streaming state exposed by the component. |
| `Status` | `GhostTextStatus` | `not extracted` | Read-only status state exposed by the component. |
| `Suggestion` | `string` | `not extracted` | Read-only suggestion state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `GhostTextAcceptMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `All` | `0` | The whole suggestion (Tab, a tap on the chip, or AcceptAll). |
| `Word` | `1` | The next word (Cmd, Ctrl, Option or Alt + Right, or AcceptWord). |

### `GhostTextAcceptedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptedText` | `string` | `—` | The text that was accepted: the whole suggestion or the next word. |
| `Mode` | `GhostTextAcceptMode` | `—` | Whether the whole suggestion or one word was accepted. |

### `GhostTextDismissedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Suggestion` | `string` | `—` | The suggestion that was dismissed (what was still showing). |

### `GhostTextLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultModelName` | `string` | `—` | The model name the idle chip shows when no model name is set. |
| `Thinking` | `string` | `—` | The chip while a request waits for its first words (it shimmers). |
| `ToAccept` | `string` | `—` | The words after the Tab key cap when a suggestion is ready ("Tab to accept"). |
| `TapToAccept` | `string` | `—` | The ready chip on touch screens, where there is no Tab key. |
| `Accepted` | `string` | `—` | The chip right after a suggestion was accepted. |
| `NoSuggestion` | `string` | `—` | The chip when the suggest function failed. |
| `Retry` | `string` | `—` | The action in the failed chip. |
| `TabKey` | `string` | `—` | The Tab key cap. |
| `EscapeKey` | `string` | `—` | The Escape key cap. |
| `MacWordModifier` | `string` | `—` | The modifier of the word key cap on macOS. |
| `WordModifier` | `string` | `—` | The modifier of the word key cap on other systems. |
| `WordHint` | `string` | `—` | The words after the word key cap ("⌘ → word"). |
| `DismissHint` | `string` | `—` | The words after the Escape key cap ("Esc dismiss"). |
| `NextKey` | `string` | `—` | The candidate-cycle key cap shown when multiple candidates are available. |
| `NextHint` | `string` | `—` | The words after the candidate-cycle key cap. |
| `AcceptSuggestion` | `string` | `—` | The chip's accessible name while a suggestion is ready. |
| `RetrySuggestion` | `string` | `—` | The chip's accessible name when the request failed. |
| `ModelChip` | `Func<string, string>` | `—` | The chip's accessible name otherwise; the argument is the model's name. |
| `KeysDescription` | `string` | `—` | The field's description of the keys, read by screen readers. |
| `SuggestionAnnouncement` | `Func<string, string>` | `—` | The announcement of a finished suggestion; the argument is its text. |

### `GhostTextModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `GhostTextSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Script` | `IReadOnlyList<GhostTextSimulationLine>?` | `—` | The lines to type and the suggestions that continue them, in order. |
| `Suggest` | `GhostTextSuggest?` | `—` | Suggestions for text the script does not cover, such as what the person types after taking the field over; null suggests nothing there. |
| `IsRunning` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `GhostTextSimulationLine` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Typed` | `string` | `—` | The words the simulation types (lines after the first follow a space). |
| `Reply` | `string` | `—` | The suggestion streamed for them, usually starting with a space. |

### `GhostTextStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No suggestion and no request: the chip shows the model's name. |
| `Thinking` | `1` | A request is waiting for its first words: the chip shows a shimmering "Thinking". |
| `Loading` | `1` | 1:1 alias for Thinking matching official `AwA.Arc.GhostTextStatus.Loading`. |
| `Ready` | `2` | A suggestion sits at the caret (it may still be streaming): Tab accepts it. |
| `Error` | `3` | The suggest function threw or faulted: the chip shows "No suggestion" with Retry. |

### `GhostTextStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `GhostTextStatus` | `—` | Structured data supplied by the consuming application. |
| `NewStatus` | `GhostTextStatus` | `—` | Structured data supplied by the consuming application. |

### `GhostTextVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | A bordered field with its own background, hover border and keyboard focus ring (default). |
| `Field` | `0` | 1:1 alias for Default matching official `AwA.Arc.GhostTextVariant.Field`. |
| `Compact` | `1` | Compact bordered field without the starter prompt row. |
| `Plain` | `2` | No border, background or ring: the text sits flush inside a card you already have. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/GhostText.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
