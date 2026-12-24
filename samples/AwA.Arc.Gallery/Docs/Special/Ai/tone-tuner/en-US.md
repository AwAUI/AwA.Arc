---
title: "Tone tuner"
summary: "Brand-voice rewrite card with Friendly, Confident, and Empathetic chips, Formality and Detail sliders, per-sentence crossfades, word-diff highlights, and Copy."
---

<Demo name="Interactive brand-voice & tone tuner" />

## When to use

`ToneTuner` puts concrete tone dials on an AI copy rewrite. A customer reply or draft sits inside an inset card beneath voice preset chips (`Friendly`, `Confident`, `Empathetic`) and two 3-stop sliders (`Formality` and `Detail`). After a `220 ms` debounce, the card invokes your `Rewrite` delegate; only sentences that changed fade out and back in while unchanged sentences stay completely still, inserted words can be highlighted against the original draft, and **Copy** grabs the active version.

- **Help desk and email composers**: Offer quick tone adjustments on a customer reply before sending.
- **Brand-voice comparison**: Let writers and marketers compare warmer, shorter, or more formal versions of the same message.
- **Prompt-free rewriting**: Replace open-ended prompt boxes with predictable 3-stop dials whenever users want fast, repeatable edits.

## When not to use

- **Open-ended prompt-driven drafting**: Use [Ai composer](/arc/ai-composer) or [Chat thread](/arc/chat-thread) instead.
- **Long multi-page documents**: The card is sized for focused messages of a few paragraphs.
- **Exact line-by-line code or contract diffs**: Use [Diff editor](/arc/diff-editor).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and writing controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Pass the original draft in `Text` alongside `RecipientName`, `RecipientSubject`, and `Model` (or leave `Text` unset with a `Simulation` for offline demos):

```xml
@using AwA.Arc.Special.Ai

<ToneTuner
    RecipientName="Sofia Ramirez"
    RecipientSubject="Re: Duplicate charge on INV-20481"
    Model="Claude Sonnet 5.5"
    ShowChanges="true"
    Text="We noticed the duplicate charge on INV-20481 and have already initiated a full refund back to your card." />
```

### Programmatic C# usage

Wire `Rewrite` to your model endpoint. `ToneRewriteRequest` supplies the original `Text`, requested `Formality` (`0..2`), `Detail` (`0..2`), `Voice`, and a ready-made `Instructions` prompt asking the model to preserve facts, numbers, and paragraph breaks so sentences align cleanly:

```csharp
using AwA.Arc.Special.Ai;

var tuner = new ToneTuner
{
    Text = draft,
    RecipientName = "Sofia Ramirez",
    RecipientSubject = "Re: Duplicate charge on INV-20481",
    Model = "Claude Sonnet 5.5",
    Rewrite = async (request, ct) =>
    {
        var response = await modelClient.CompleteAsync(request.Instructions, request.Text, ct);
        return response.Text;
    },
    OnValueChanged = (oldTone, newTone) => telemetry.Track("tone_dial_moved", newTone.ToString()),
    OnRewritten = (rewrittenText, settings, isSimulated) => SaveDraft(rewrittenText, settings),
    OnCopied = copied => Toast.Show("Copied reply to clipboard"),
};
```

## Examples

### Customer support apology (multi-paragraph crossfade)

Showcases crafted multi-paragraph rewrites where sentences untouched by a dial remain completely static while only modified sentences crossfade in place (`100 ms` out → atomic swap → `160 ms` in) with rounded `WordDiff` highlights.

<Demo name="Customer support apology (multi-paragraph crossfade)" />

### Compact & stacked narrow card

Below `520 px` (`IsStacked`), the Formality and Detail sliders stack vertically and voice chips distribute evenly across one row. Below `400 px` (`IsCompact`), chip icons, the header changed-word count badge, and Copy's text label drop cleanly without clipping.

<Demo name="Compact & stacked narrow card" />

## Anatomy and states

1. **Recipient header**: Avatar initials badge, `RecipientName`, `RecipientSubject` (or legacy `Subject`), and a retained changed-word pill badge (`"12 words changed"`).
2. **Voice preset chips**: Toggle chips (`Friendly`, `Confident`, `Empathetic` by default, customizable via `Presets`) inside a `role="group"` container. Selecting a chip applies its voice and starting slider stops; clicking the active chip again returns to `ToneVoice.Neutral`.
3. **Formality & Detail sliders**: Two interactive 3-stop `role="slider"` surfaces (`Casual / Balanced / Formal` and `Brief / Standard / Detailed`) with `0.18 s` spring thumbs, pointer drag scrubbing, and keyboard stepping.
4. **Inset message surface**: Retained `ToneTunerMessageEngine` surface reserving the tallest voice height at the current Formality/Detail stop, easing height changes on a bounce-free `0.26 s` spring, and highlighting newly inserted words when `ShowChanges` is enabled.
5. **Footer**: Polite `aria-live="polite"` status indicator (`Original draft`, shimmering `Rewriting with …`, `Rewritten`, or `Couldn't rewrite` + **Retry**), **Changes** switch, **Reset** button, and **Copy → Check** morph button (`1.6 s` hold).

### Debounce and simulation

Changes wait `Debounce` (`220 ms` by default) after the final dial interaction before calling `Rewrite`, cancelling any superseded in-flight request via `CancellationToken`. When `Text` is unset and a `Simulation` is supplied, `ToneTuner` serves pre-authored `ToneTunerVersion` entries (falling back to deterministic rule-based edits for unauthored stops) and can automatically tour voices under `Full` motion until the first pointer or keyboard interaction (`AutoPlay`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single `UIClock` loop with zero per-frame DOM rebuilds and obey `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Sentence rewrite swap | Changed sentences fade out `100 ms`, swap atomically on one frame, fade in `160 ms`; unchanged sentences stay still | Swaps at once | Swaps at once |
| Message area height | `0.26 s` bounce-free critically damped spring on Formality/Detail change (height already reserved across voices) | Immediate resize | Immediate |
| Slider thumbs | `0.18 s` spring thumb travel between stops | Snaps to stop | Immediate |
| Status & word-diff highlights | Shimmering `Rewriting` status; `160 ms` diff highlight fade | Short fade, no shimmer | Immediate |
| AutoPlay voice tour | Cycles voices every `3.2 s` while simulated until first user input | Disabled | Disabled |

## Accessibility and keyboard

- Voice chips expose `aria-pressed` inside a `role="group"` labeled `"Voice"`; the Changes control exposes `role="switch"` with `aria-checked`.
- Each slider exposes `role="slider"` with `aria-valuemin="0"`, `aria-valuemax="2"`, `aria-valuenow`, and spoken `aria-valuetext` (`"Formal"`, `"Detailed"`) instead of raw numbers.
- Changed-word counts in the header and icon-paired status labels ensure edits and failures are never communicated by color alone.
- A polite live region announces landed rewrites (with settings and simulated note when applicable), resets to original draft, and failures.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus through voice preset chips, Formality slider, Detail slider, Retry (when failed), Changes switch, Reset, and Copy. |
| `Enter` / `Space` | Toggles the focused voice chip or Changes switch, retries a failed rewrite, resets dials, or copies the current text. |
| `ArrowLeft` / `ArrowRight` / `ArrowUp` / `ArrowDown` | Steps a focused Formality or Detail slider between its three stops (`0..2`). |
| `Home` / `End` | Jumps a focused slider directly to its first (`0`) or last (`2`) stop. |

## Responsive and performance notes

- **Responsive breakpoints**: Fluid up to `640 px`. Below `520 px` (`IsStacked`), sliders stack vertically at full width, chips share one equal-column row, and the status omits the settings suffix. Below `400 px` (`IsCompact`), chip icons, the changed-words pill, and Copy's text label hide so everything fits down to `360 px`.
- **Zero per-frame DOM rebuilds**: Slider tracks, multi-paragraph sentence crossfades, diff highlights, status shimmers, and the Copy → Check morph all render on retained `DrawingSurface` layers (`BuildCount` stays constant).

## API reference

Public properties and callbacks on `ToneTuner`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool?` | `null` | Tours voice presets under `Full` motion while `Simulation` plays until first user input. |
| `ContainerWidthOverride` | `double?` | `null` | Optional width override (px) for testing `< 520 px` Stacked and `< 400 px` Compact layouts. |
| `Debounce` | `TimeSpan` | `220 ms` | Quiet period after the last dial change before invoking `Rewrite`. |
| `Labels` | `ToneTunerLabels` | `Default` | Localization table for dial labels, stop names, status messages, and announcements. |
| `Model` | `string?` | `null` | Model name displayed in the status line while rewriting. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `OriginalText` | `string` | `"We are moving the v2.4 launch..."` | Legacy original draft fallback when `Text` and `Simulation` are unset. |
| `RecipientName` | `string` | `"Alex Rivera"` | Recipient display name shown in the header with initials avatar. |
| `RecipientSubject` | `string?` | `null` | Subject line under `RecipientName` (takes precedence over `Subject`). |
| `ShowChanges` | `bool` | `true` | Highlights inserted words relative to the original draft via `WordDiff`. |
| `SimulatedLatency` | `TimeSpan` | `650 ms` | Simulated rewrite latency when neither `Rewrite` nor `Simulation.Latency` is supplied. |
| `Simulation` | `ToneTunerSimulation?` | `null` | Offline demo session with recipient, model, pre-authored versions, and latency. |
| `Subject` | `string` | `"Release timeline update"` | Legacy alias for `RecipientSubject`. |
| `Text` | `string?` | `null` | Original draft to tune; takes precedence over `Simulation` and `OriginalText`. |
| `Value` | `ToneSettings` | `ToneSettings.Default` | Active `Formality` (`0..2`), `Detail` (`0..2`), and `Voice` settings. |
| `Presets` | `IReadOnlyList<TonePreset>?` | `TonePreset.Defaults` | Voice preset chips (`Friendly`, `Confident`, `Empathetic`). |
| `OnCopied` | `Action<string>?` | `null` | Invoked when the user copies the displayed message text. |
| `OnCopy` | `Action<string>?` | `null` | Legacy alias for `OnCopied`. |
| `OnReady` | `Action<ToneTuner>?` | `null` | Invoked once on mount with the live `ToneTuner` instance. |
| `OnRewritten` | `Action<string, ToneSettings, bool>?` | `null` | Invoked when a rewrite lands with `(text, settings, isSimulated)`. |
| `OnToneChanged` | `Action<ToneSettings, string>?` | `null` | Legacy callback invoked when tone changes or a rewrite lands. |
| `OnValueChanged` | `Action<ToneSettings, ToneSettings>?` | `null` | Invoked immediately on every dial change `(oldSettings, newSettings)` before debounce. |
| `Rewrite` | `Func<ToneRewriteRequest, CancellationToken, Task<string>>?` | `null` | Async model rewrite callback; automatically cancelled when superseded. |
| `Rewriter` | `Func<string, ToneSettings, string>?` | `null` | Legacy synchronous rewrite callback. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string` | `—` | Read-only latest polite live-region announcement text. |
| `ChangedWords` | `int` | `0` | Read-only count of words differing from the original draft. |
| `DisplayedText` | `string` | `—` | Read-only text currently rendered in the message surface. |
| `IsCompact` | `bool` | `false` | Read-only flag indicating `< 400 px` compact layout mode. |
| `IsStacked` | `bool` | `false` | Read-only flag indicating `< 520 px` stacked slider layout mode. |
| `IsTouring` | `bool` | `false` | Read-only flag indicating whether `AutoPlay` tour is actively running. |
| `IsWaitingForDebounce` | `bool` | `false` | Read-only flag indicating a pending debounced rewrite. |
| `Status` | `ToneTunerStatus` | `Original` | Read-only current rewrite status (`Original`, `Rewriting`, `Rewritten`, `Failed`). |
| `TourStopped` | `bool` | `false` | Read-only flag indicating the `AutoPlay` tour was stopped by user interaction. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full sentence crossfades, `0.26 s` height spring, `0.18 s` slider springs, and AutoPlay tour. |
| `Reduced` | `1` | Reduced motion: quick opacity fades without spatial movement or AutoPlay tour. |
| `Off` | `2` | Motion disabled: text swaps, slider thumbs, and diff highlights snap immediately. |

### `TonePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Voice` | `ToneVoice` | `—` | Target voice applied when the preset chip is toggled on. |
| `Label` | `string` | `—` | Visible chip text; empty uses `Labels.VoiceName(Voice)`. |
| `Formality` | `int` | `—` | Starting formality stop (`0..2`) applied with the preset. |
| `Detail` | `int` | `—` | Starting detail stop (`0..2`) applied with the preset. |
| `Icon` | `SvgDocument?` | `null` | Optional `24 × 24` stroked chip icon; `null` uses the voice default glyph. |

### `ToneRewriteRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Original normalized draft serving as the source for every rewrite. |
| `Settings` | `ToneSettings` | `—` | Requested `ToneSettings` combination. |
| `Formality` | `int` | `—` | Requested formality stop (`0 = Casual`, `1 = Balanced`, `2 = Formal`). |
| `Detail` | `int` | `—` | Requested detail stop (`0 = Brief`, `1 = Standard`, `2 = Detailed`). |
| `Voice` | `ToneVoice` | `—` | Requested brand voice (`Neutral`, `Friendly`, `Confident`, `Empathetic`). |
| `Instructions` | `string` | `—` | Ready-made system/user instruction encoding the target tone and preserving facts, numbers, and paragraph breaks. |

### `ToneSettings` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Formality` | `int` | `1` | Formality stop (`0..2`). |
| `Detail` | `int` | `1` | Detail stop (`0..2`). |
| `Voice` | `ToneVoice` | `Neutral` | Selected brand voice preset. |

### `ToneTunerLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Voice` | `string` | `"Voice"` | Accessible `aria-label` of the voice chip group. |
| `Formality` | `string` | `"Formality"` | Visible and accessible label for the Formality slider. |
| `Detail` | `string` | `"Detail"` | Visible and accessible label for the Detail slider. |
| `FormalityLevels` | `IReadOnlyList<string>` | `["Casual", "Balanced", "Formal"]` | Labels spoken and displayed for Formality stops `0..2`. |
| `DetailLevels` | `IReadOnlyList<string>` | `["Brief", "Standard", "Detailed"]` | Labels spoken and displayed for Detail stops `0..2`. |
| `VoiceName` | `Func<ToneVoice, string>` | `—` | Formats the display name of each `ToneVoice` member. |
| `Changes` | `string` | `"Changes"` | Label for the diff-highlighting switch in the footer. |
| `Reset` | `string` | `"Reset"` | Label for the Reset button returning dials to `ToneSettings.Default`. |
| `Copy` | `string` | `"Copy"` | Idle label on the Copy button. |
| `Copied` | `string` | `"Copied"` | Confirmation label shown after copying. |
| `OriginalDraft` | `string` | `"Original draft"` | Footer status text when dials are at the starting tone. |
| `Rewriting` | `Func<string, string>` | `—` | Formats the shimmering footer status text with `Model` while rewriting. |
| `Rewritten` | `string` | `"Rewritten"` | Footer status text after a rewrite lands. |
| `Failed` | `string` | `"Couldn't rewrite"` | Footer status text when `Rewrite` throws an error. |
| `Retry` | `string` | `"Retry"` | Label of the inline Retry button shown beside `Failed`. |
| `ChangedWords` | `Func<int, string>` | `—` | Formats the header pill count (`"12 words changed"`). |
| `Settings` | `Func<ToneSettings, ToneTunerLabels, string>` | `—` | Formats the settings suffix appended to status (omitting `Neutral` voice). |
| `Landed` | `Func<string, bool, string>` | `—` | Live-region announcement when a rewrite lands (with simulated note if applicable). |
| `BackToOriginal` | `string` | `"Back to original draft"` | Live-region announcement when returning to `ToneSettings.Default`. |
| `FailedAnnouncement` | `Func<string, string>` | `—` | Live-region announcement emitted when a rewrite fails. |

### `ToneTunerSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | Original draft shown at `ToneSettings.Default` (blank lines split paragraphs). |
| `Versions` | `IReadOnlyList<ToneTunerVersion>?` | `null` | Crafted rewrites keyed by `ToneSettings`; missing stops use built-in plain rules. |
| `RecipientName` | `string?` | `null` | Header recipient name used when `ToneTuner.RecipientName` is not explicitly set. |
| `RecipientSubject` | `string?` | `null` | Header subject line used when `ToneTuner.RecipientSubject` is not explicitly set. |
| `Model` | `string?` | `null` | Model name credited while simulated rewrites run. |
| `Latency` | `TimeSpan` | `650 ms` | Simulated model latency; `TimeSpan.Zero` answers immediately. |

### `ToneTunerStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Original` | `0` | Displaying the untouched original draft at `ToneSettings.Default`. |
| `Rewriting` | `1` | Waiting for `Debounce` or awaiting the async `Rewrite` task. |
| `Rewritten` | `2` | Displaying the latest landed rewrite. |
| `Failed` | `3` | Last rewrite threw an error; Retry re-runs the active tone. |

### `ToneTunerVersion` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Settings` | `ToneSettings` | `—` | Tone settings matched by this pre-authored rewrite version. |
| `Text` | `string` | `—` | Rewritten text keeping identical paragraph structure for smooth sentence crossfades. |

### `ToneVoice` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | No specific brand voice; reflects the draft's baseline voice. |
| `Friendly` | `1` | Warm, conversational, and approachable phrasing. |
| `Confident` | `2` | Direct, decisive phrasing without hedging. |
| `Empathetic` | `3` | Leads by acknowledging the reader's situation before stating facts. |

## Related

- [Ai composer](/arc/ai-composer): Prompt-driven AI authoring bar for open-ended edits.
- [Diff editor](/arc/diff-editor): Side-by-side or unified line diff viewer for code and contracts.
- [Slider](/arc/slider): Standalone stepped or continuous numeric range control.
- [Switch](/arc/switch): Accessible binary toggle switch.
- [Copy button](/arc/copy-button): One-click copy trigger with inline check confirmation.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/ToneTuner.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
