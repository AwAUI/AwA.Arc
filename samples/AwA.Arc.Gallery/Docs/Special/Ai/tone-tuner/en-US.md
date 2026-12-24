---
title: "Tone tuner"
summary: "Interactive writing tone adjuster (Concise / Friendly / Formal)."
---

<Demo name="Interactive brand-voice & tone tuner" />

## When to use

`ToneTuner` — Interactive writing tone adjuster (Concise / Friendly / Formal).

- Use when you need interactive writing tone adjuster (Concise / Friendly / Formal).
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

### Customer support apology (multi-paragraph crossfade)

Crafted multi-paragraph versions where unchanged sentences stay completely still while changed sentences crossfade in place (100 ms out → atomic swap → 160 ms in) with rounded WordDiff highlights.

<Demo name="Customer support apology (multi-paragraph crossfade)" />

### Compact & stacked narrow card

Below 520 px the Formality and Detail sliders stack vertically and voice chips fill one uniform row; below 400 px chip icons, the header word count, and Copy's text label drop cleanly.

<Demo name="Compact & stacked narrow card" />

## Anatomy and states

Interactive AI writing tone & brand-voice tuner with voice preset chips, Formality/Detail spring sliders, per-sentence crossfade preview, WordDiff highlights, and Copy → Check morph.

`ToneTuner` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.
- Retained multi-paragraph message surface (ToneTunerMessageEngine): per-sentence crossfade (`100 ms` fade-out → atomic swap → `160 ms` fade-in) leaving unchanged sentences untouched, word-level diff highlights (`WordDiff`) fading over `160 ms`, reserved height across voices, and bounce-free `0.26 s` critically damped height spring.
- Footer with polite live status region (glyph + shimmering Rewriting label + settings suffix), Retry on failure, Changes switch, Reset, and Copy → Check spring morph (`1.6 s` hold).
- Responsive Stacked (< 520 px) & Compact (< 400 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.
- **Semantic roles**: `group`, `slider`, `switch`.
- **ARIA attributes**: `aria-checked`, `aria-label`, `aria-live`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.
- **Responsive**: Retained multi-paragraph message surface (ToneTunerMessageEngine): per-sentence crossfade (`100 ms` fade-out → atomic swap → `160 ms` fade-in) leaving unchanged sentences untouched, word-level diff highlights (`WordDiff`) fading over `160 ms`, reserved height across voices, and bounce-free `0.26 s` critically damped height spring.
- **Responsive**: Responsive Stacked (< 520 px) & Compact (< 400 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.
- **Performance**: Interactive 3-stop Formality (Casual / Balanced / Formal) and Detail (Brief / Standard / Detailed) sliders rendered on retained DrawingSurfaces with `0.18 s` spring thumbs, pointer drag scrubbing, and Left/Right/Home/End keyboard navigation.

## API reference

Public properties and callbacks on `ToneTuner`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Tours voice presets automatically while Simulation plays until first user interaction. |
| `ContainerWidthOverride` | `double?` | `null` | Optional width override for responsive breakpoint testing (< 520 px Stacked, < 400 px Compact). |
| `Debounce` | `TimeSpan` | `220 ms` | Quiet period after the last dial change before starting a rewrite. |
| `Labels` | `ToneTunerLabels` | `ToneTunerLabels` | Label and localization strings consumed by the component. |
| `Model` | `string?` | `null` | The model named in the status while a rewrite runs. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides ArcThemeManager.MotionLevel (Full / Reduced / Off). |
| `OriginalText` | `string` | `"We are moving the v2.4 launch to Thursday afternoon so QA can finish verifying the offline sync migration. All API endpoints remain backwards compatible."` | Legacy original draft property; used when Text and Simulation are not set. |
| `RecipientName` | `string` | `"Alex Rivera"` | Who the message is for, shown in the header with an avatar. |
| `RecipientSubject` | `string?` | `null` | The subject under the recipient's name (official API; takes precedence over Subject). |
| `ShowChanges` | `bool` | `true` | Highlights words inserted relative to the original draft via WordDiff. |
| `SimulatedLatency` | `TimeSpan` | `TimeSpan` | Simulated model latency when no Rewrite or Simulation latency is supplied (default 650 ms). |
| `Simulation` | `ToneTunerSimulation?` | `null` | Offline demo session with recipient, model, crafted versions, and simulated latency. |
| `Subject` | `string` | `"Release timeline update"` | The subject line under the recipient's name (legacy alias for RecipientSubject). |
| `Text` | `string?` | `null` | Original draft to rewrite; takes precedence over Simulation and OriginalText. |
| `Value` | `ToneSettings` | `Default (1, 1, Neutral)` | Current Formality (0–2), Detail (0–2), and Voice settings. |
| `Presets` | `IReadOnlyList<TonePreset>?` | `Friendly / Confident / Empathetic` | Voice preset chips shown above the sliders. |
| `OnCopied` | `Action<string>?` | `null` | Official callback alias invoked when the user copies the current text. |
| `OnCopy` | `Action<string>?` | `null` | Legacy callback invoked when the user copies the current text. |
| `OnReady` | `Action<ToneTuner>?` | `null` | Lifecycle hook invoked after mount (useful for programmatic control and tests). |
| `OnRewritten` | `Action<string, ToneSettings, bool>?` | `null` | Official callback invoked when a rewrite lands (text, settings, isSimulated). |
| `OnToneChanged` | `Action<ToneSettings, string>?` | `null` | Legacy callback invoked when tone changes or a rewrite lands. |
| `OnValueChanged` | `Action<ToneSettings, ToneSettings>?` | `null` | Official callback invoked on every tone change (old, new) before debounce. |
| `Rewrite` | `Func<ToneRewriteRequest, CancellationToken, Task<string>>?` | `null` | Async model rewrite callback; automatically cancelled when superseded. |
| `Rewriter` | `Func<string, ToneSettings, string>?` | `null` | Legacy synchronous rewrite callback. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `not extracted` | Read-only announcement state exposed by the component. |
| `ChangedWords` | `int` | `not extracted` | Read-only changed words state exposed by the component. |
| `DisplayedText` | `string` | `not extracted` | Read-only displayed text state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsStacked` | `bool` | `not extracted` | Read-only is stacked state exposed by the component. |
| `IsTouring` | `bool` | `not extracted` | Read-only is touring state exposed by the component. |
| `IsWaitingForDebounce` | `bool` | `not extracted` | Read-only is waiting for debounce state exposed by the component. |
| `Status` | `ToneTunerStatus` | `not extracted` | Read-only status state exposed by the component. |
| `TourStopped` | `bool` | `not extracted` | Read-only tour stopped state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TonePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Voice` | `ToneVoice` | `—` | Structured data supplied by the consuming application. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Formality` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Detail` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Optional 24 × 24 stroked glyph for the chip; null falls back to the default voice glyph. |

### `ToneRewriteRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | The original draft, the source of every rewrite. |
| `Settings` | `ToneSettings` | `—` | The tone asked for. |
| `Formality` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Detail` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Voice` | `ToneVoice` | `—` | Structured data supplied by the consuming application. |
| `Instructions` | `string` | `—` | A ready-made instruction for the model: the tone in words, keep every fact, number and name, keep the paragraph breaks, return plain text only. |

### `ToneSettings` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Formality` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Detail` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Voice` | `ToneVoice` | `—` | Structured data supplied by the consuming application. |

### `ToneTunerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Voice` | `string` | `—` | The name of the voice chip group. |
| `Formality` | `string` | `—` | The formality slider's label. |
| `Detail` | `string` | `—` | The detail slider's label. |
| `FormalityLevels` | `IReadOnlyList<string>` | `—` | The three formality levels, spoken and shown instead of a number. |
| `DetailLevels` | `IReadOnlyList<string>` | `—` | The three detail levels, spoken and shown instead of a number. |
| `VoiceName` | `Func<ToneVoice, string>` | `—` | The name of each voice (the default chips' text and the status settings). |
| `Changes` | `string` | `—` | The Changes switch. |
| `Reset` | `string` | `—` | The Reset action button. |
| `Copy` | `string` | `—` | The Copy button. |
| `Copied` | `string` | `—` | The Copy button after it copied. |
| `OriginalDraft` | `string` | `—` | The status while the original draft shows. |
| `Rewriting` | `Func<string, string>` | `—` | The status while a rewrite runs, from the model's name. |
| `Rewritten` | `string` | `—` | The status once a rewrite landed. |
| `Failed` | `string` | `—` | The status when a rewrite failed. |
| `Retry` | `string` | `—` | The Retry button next to a failed status. |
| `ChangedWords` | `Func<int, string>` | `—` | The header's count of words that differ from the original. |
| `Settings` | `Func<ToneSettings, ToneTunerLabels, string>` | `—` | The settings after the status ("Formal · Detailed · Friendly"); the voice is left out while neutral. |
| `Landed` | `Func<string, bool, string>` | `—` | What the live region says when a rewrite lands: the settings, and whether it was simulated. |
| `BackToOriginal` | `string` | `—` | What the live region says when the original draft comes back. |
| `FailedAnnouncement` | `Func<string, string>` | `—` | What the live region says when a rewrite fails, from the error's message (may be empty). |

### `ToneTunerSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | The draft to tune, shown at the starting tone (Default). Blank lines split paragraphs. |
| `Versions` | `IReadOnlyList<ToneTunerVersion>?` | `—` | The rewritten draft per tone. Keep the sentences a dial does not touch identical between versions, so only the changed ones crossfade. A tone that is missing is written by the simulation's plain rules. |
| `RecipientName` | `string?` | `—` | Who the message is for, shown in the header when the card has no explicit RecipientName. |
| `RecipientSubject` | `string?` | `—` | The subject under the recipient's name. |
| `Model` | `string?` | `—` | The model the status names while a simulated rewrite runs, when the card has no Model. |
| `Latency` | `TimeSpan` | `—` | How long a simulated rewrite pretends the model takes (650ms by default; zero answers at once). |

### `ToneTunerStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Original` | `0` | The original draft, untouched (the tone is at its starting point). |
| `Rewriting` | `1` | A rewrite is waiting for the debounce or running. |
| `Rewritten` | `2` | The latest rewrite has landed. |
| `Failed` | `3` | The latest rewrite failed; Retry runs it again. |

### `ToneTunerVersion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Settings` | `ToneSettings` | `—` | The tone asked for. |
| `Text` | `string` | `—` | The original draft, the source of every rewrite. |

### `ToneVoice` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | No particular voice: the draft's own. |
| `Friendly` | `1` | Warm and approachable. |
| `Confident` | `2` | Direct and sure, without hedging. |
| `Empathetic` | `3` | Acknowledges how the reader feels before the facts. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/ToneTuner.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
