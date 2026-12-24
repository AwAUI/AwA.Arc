---
title: "Ghost text"
summary: "An inline AI predictive autocomplete field where dimmed ghost text continues from the caret, accepting whole with Tab, word by word with Cmd/Ctrl+Right, or dismissing with Escape."
---

<Demo name="Interactive inline AI autocomplete" />

## When to use

`GhostText` is an inline AI-assisted text editor that stays quiet until the user pauses. Once typing pauses past `Delay` (`220 ms` default) with at least `MinLength` (`3`) characters, muted ghost text continues directly from the caret inside a single unified paragraph layout. Pressing `Tab` turns the ghost solid in place with an OKLab ink-merge, `Cmd/Ctrl+Right` (or `Alt/Option+Right`) accepts one word at a time, `Alt+]` cycles alternative candidates, and `Escape` fades the suggestion away.

- **Long-form product authoring**: pull request descriptions, emails, support replies, issue bodies, release notes, and CRM notes.
- **Short single-line inputs**: commit messages, ticket titles, or email subjects where predictive continuation saves repetitive typing.
- **Non-intrusive AI help**: any text input where suggestions should wait for a typing pause and never mutate user text without an explicit keypress.

## When not to use

- **Chat prompt boxes that send messages**: use [AI composer](/arc/ai-composer) or [Dictation button](/arc/dictation-button).
- **Multi-line code diff review with accept/reject hunks**: use [Code suggestion](/arc/code-suggestion).
- **Picking from discrete known options**: use [Combobox](/arc/combobox) or [Command palette](/arc/command-palette).
- **Plain inputs without AI completion**: use [Textarea](/arc/textarea) or [Input](/arc/input), or avoid completion on sensitive fields unless policy permits.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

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

```xml
@using AwA.Arc.Special.Ai

<GhostText Label="Release summary"
           Placeholder="Start typing to trigger inline AI completion..."
           Rows="3"
           MaxRows="8"
           DelayMs="250"
           SuggestAsync="@StreamSuggestion"
           OnAcceptedDetail="@HandleAccepted" />
```

### Programmatic C# usage

```csharp
@using System.Runtime.CompilerServices
@using AwA.Arc.Special.Ai

var field = new GhostText
{
    Label = "Commit message",
    Model = new GhostTextModel("GPT-4o mini"),
    Rows = 3,
    MaxRows = 10,
    SuggestAsync = (text, cancellationToken) =>
        GhostTextResponse.FromStream(StreamCompletionAsync(text, cancellationToken)),
    OnAcceptedDetail = e => Analytics.Track($"accepted_{e.Mode}", e.AcceptedText.Length),
    OnDismissedDetail = e => Analytics.Track("dismissed", e.Suggestion.Length),
};

async IAsyncEnumerable<string> StreamCompletionAsync(
    string text,
    [EnumeratorCancellation] CancellationToken cancellationToken)
{
    await foreach (var chunk in completionApi.StreamAsync(text, cancellationToken))
    {
        yield return chunk;
    }
}
```

Use `Suggest` for simple synchronous resolvers, `SuggestAsync` (`GhostTextSuggest`) for strings, `Task<string?>`, `IAsyncEnumerable<string>` streams (`GhostTextResponse.FromStream`), or multi-candidate responses (`GhostTextResponse.FromCandidates` / `SuggestCandidates`). Returning `null` skips completion without flashing `Thinking`. Every keystroke restarts the debounce timer and cancels any in-flight request.

### Anatomy

1. **Label (`IsMultiline` only)**: optional quiet label row above the field (`Label`).
2. **Unified paragraph editor**: retained `DrawingSurface` (`GhostTextEditorEngine`) combining solid user text, dimmed inline ghost continuation, `530 ms` blinking caret, and smooth `180 ms` bounce-free height tweening from `Rows` to `MaxRows`.
3. **Footer row (`IsMultiline`) / trailing bar (`!IsMultiline`)**: optional `Footer` note, keyboard shortcut hints (`⌘ → word`, `Esc dismiss`, `Alt+] next`, hidden below `520 px`), and the `24 px` pill chip (`GhostTextChipEngine`).

### Suggestion states

| `GhostTextStatus` | Pill chip | Editor text |
| --- | --- | --- |
| `Idle` | Model mark and name (`Model` / `ModelName`) | User text only |
| `Thinking` / `Loading` | Shimmering `"Thinking"` | User text only |
| `Ready` | `Tab` keycap + `"to accept"` (`"Tap to accept"` on touch) | User text followed by dimmed ghost suggestion |
| `Error` | Alert icon + `"No suggestion · Retry"` | User text only |

After accepting a full suggestion, the chip displays `"Accepted"` with a check mark for `1400 ms` before returning to the model name.

## Examples

### Scripted live simulation

Attach `GhostTextSimulation.CreateDefault()` (or your own `Script` of `GhostTextSimulationLine` entries) with empty `Text` to play a looping demonstration: types each line at natural cadence, thinks for `520 ms`, streams `3–6` word chunks every `90 ms`, alternates full `Tab` acceptance and word-by-word acceptance, and hands control over immediately on pointer click or focus.

<Demo name="Scripted live simulation" />

### Single-line & Plain card variants

Set `IsMultiline="false"` to render a fixed `44 px` single-line input that scrolls horizontally with the caret and places hints and the chip inline at the trailing edge (turning pasted line breaks into spaces). Set `Variant="GhostTextVariant.Plain"` to drop outer borders, background, and focus ring so the editor sits flush inside your own custom card.

<Demo name="Single-line & Plain card variants" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnAccepted`, `OnAcceptedDetail`, `OnDismissed`, `OnDismissedDetail`, `OnReady`, `OnStatusChanged`, `OnStatusChangedDetail`, `OnTextChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update via a single `UIClock` loop with zero per-frame DOM rebuilds and zero idle timers when settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Streamed ghost chunk | Fades in over `140 ms` (opacity only) | Appears immediately | Appears immediately |
| `Escape` / blur exit | Ghost fades out over `110 ms` | Clears immediately | Clears immediately |
| Accept (`Tab` / `Cmd+Right`) | Accepted text merges in OKLab from ghost ink to text ink over `200 ms` | Snaps immediately | Snaps immediately |
| Multiline height growth | `180 ms` bounce-free tween between `Rows` and `MaxRows` | Snaps immediately | Snaps immediately |
| Pill chip transition | `200 ms` right-anchored width tween + `100/160 ms` crossfade | Short crossfade | Snaps immediately |
| `Thinking` shimmer | Calm shimmer sweep | Still | Still |

## Accessibility and keyboard

- The underlying input exposes `aria-label` (from `Label` or `Rest`) and a screen-reader keyboard description (`Labels.KeysDescription`) explaining `Tab`, word accept, and `Escape` when `IsHintVisible` is `true`.
- Ghost text is painted inside the editor surface rather than injected into the editable value, so assistive technology never misreads unaccepted suggestions as user-authored text; instead, a polite live region (`aria-live="polite"`) announces completed suggestions, acceptances, dismissals, failures, and `Notice` messages.
- The pill chip is a keyboard-reachable button during `Error` (`Retry suggestion`) while `Tab` accepts directly from the field when `Ready` without moving focus away from the caret.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Accepts the entire suggestion (`AcceptAll()`) when `Ready`; otherwise moves focus normally. |
| `Cmd+Right` / `Ctrl+Right` / `Alt+Right` | Accepts the next word (`AcceptWord()`) when `Ready`; otherwise moves the caret normally. |
| `Alt+]` | Cycles to the next candidate (`NextCandidate()`) when multiple candidates are returned. |
| `Escape` | Dismisses the active suggestion (`Dismiss()`); passes through unhandled when idle so surrounding dialogs still close. |
| Typing matching prefix | Consumes matching ghost characters in place without issuing a new request; typing divergent text clears the ghost and schedules a fresh debounce. |

## API reference

Public properties and callbacks on `GhostText`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `220 ms` | Debounce delay before calling the suggest resolver. |
| `DelayMs` | `int` | `220` | Debounce delay in milliseconds before requesting a new completion. |
| `Disabled` | `bool` | `false` | Disables interaction and reduces opacity to `0.55`. |
| `IsHintVisible` | `bool` | `true` | Shows the pill chip and keyboard shortcut hints. |
| `IsMultiline` | `bool` | `true` | Growing multi-line field with label/footer rows, or `44 px` single-line field with inline chip. |
| `Label` | `string?` | `null` | Optional quiet label shown above a multi-line field. |
| `Labels` | `GhostTextLabels` | `Default` | All localizable chip, keycap, hint, and screen-reader strings. |
| `MaxRows` | `int` | `10` | Maximum visible lines before scrolling in multi-line mode. |
| `MinLength` | `int` | `3` | Minimum trimmed characters required before requesting a completion. |
| `Model` | `GhostTextModel?` | `null` | Model metadata (name, optional `12 px` mark, and mark color). |
| `ModelName` | `string` | `"GPT-4o mini"` | Model name shown in the idle chip when `Model` is `null`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Notice` | `string?` | `null` | One-off polite screen-reader announcement. |
| `Placeholder` | `string` | `"Start typing to trigger inline AI completion..."` | Placeholder shown when the field is empty. |
| `Rows` | `int` | `3` | Minimum visible lines in multi-line mode. |
| `Simulation` | `GhostTextSimulation?` | `null` | Scripted typing, streaming, and accept loop; clicking or focusing takes over. |
| `Text` | `string?` | `null` | Initial or controlled field text. |
| `Variant` | `GhostTextVariant` | `Default` | Bordered `Default` (`Field`), `Compact`, or `Plain` flush layout. |
| `Footer` | `string?` | `null` | Optional note shown at the start of the footer row in multi-line mode. |
| `OnAccepted` | `Action<string>?` | `null` | Invoked when a completion or word is accepted with the accepted text. |
| `OnAcceptedDetail` | `Action<GhostTextAcceptedEventArgs>?` | `null` | Invoked with `GhostTextAcceptedEventArgs` (`AcceptedText` and `Mode`). |
| `OnDismissed` | `Action?` | `null` | Invoked when a completion is dismissed. |
| `OnDismissedDetail` | `Action<GhostTextDismissedEventArgs>?` | `null` | Invoked with `GhostTextDismissedEventArgs` containing the dismissed suggestion. |
| `OnReady` | `Action<GhostText>?` | `null` | Invoked once mounted for imperative handles (`AcceptAll`, `Request`, `FocusField`). |
| `OnStatusChanged` | `Action<GhostTextStatus>?` | `null` | Invoked when the suggestion status transitions. |
| `OnStatusChangedDetail` | `Action<GhostTextStatusChangedEventArgs>?` | `null` | Invoked with `OldStatus` and `NewStatus`. |
| `OnTextChanged` | `Action<string>?` | `null` | Invoked whenever the field text changes. |
| `Suggest` | `Func<string, string?>?` | `null` | Synchronous completion resolver given the current text. |
| `SuggestAsync` | `GhostTextSuggest?` | `null` | Async suggestion resolver supporting text, `Task<string?>`, `IAsyncEnumerable<string>`, or candidates. |
| `SuggestCandidates` | `Func<string, IReadOnlyList<string>?>?` | `null` | Optional multi-candidate resolver enabling `Alt+]` candidate cycling. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CandidateCount` | `int` | `Read-only` | Read-only number of candidates available for the current suggestion. |
| `CandidateIndex` | `int` | `Read-only` | Read-only zero-based index of the active candidate. |
| `IsStreaming` | `bool` | `Read-only` | Read-only flag indicating whether chunks are still streaming in. |
| `Status` | `GhostTextStatus` | `Read-only` | Read-only suggestion status (`Idle`, `Thinking`, `Ready`, `Error`). |
| `Suggestion` | `string` | `Read-only` | Read-only current ghost suggestion text. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full chunk fade-ins, OKLab ink-merge, height tweening, and chip spring transitions. |
| `Reduced` | `1` | Reduced motion: short chip crossfade without chunk fade, ink-merge, or height tween. |
| `Off` | `2` | Motion disabled: all ghost text, height changes, and chip states snap immediately. |

### `GhostTextAcceptMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `All` | `0` | Whole suggestion accepted via `Tab`, chip tap, or `AcceptAll()`. |
| `Word` | `1` | Next word accepted via `Cmd/Ctrl/Alt+Right` or `AcceptWord()`. |

### `GhostTextAcceptedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AcceptedText` | `string` | `—` | Text merged into the field (either the full suggestion or one word). |
| `Mode` | `GhostTextAcceptMode` | `—` | Whether `All` or a single `Word` was accepted. |

### `GhostTextDismissedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Suggestion` | `string` | `—` | Remaining ghost suggestion text that was dismissed. |

### `GhostTextLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultModelName` | `string` | `—` | Fallback model name displayed in the idle chip when unset. |
| `Thinking` | `string` | `—` | Shimmering chip label while waiting for the first chunks. |
| `ToAccept` | `string` | `—` | Text after the `Tab` keycap when ready (`"to accept"`). |
| `TapToAccept` | `string` | `—` | Ready chip text on touch devices where no `Tab` key exists. |
| `Accepted` | `string` | `—` | Temporary chip confirmation label shown after accepting. |
| `NoSuggestion` | `string` | `—` | Error chip label when a suggestion request fails. |
| `Retry` | `string` | `—` | Retry action label inside the error chip. |
| `TabKey` | `string` | `—` | Display text for the `Tab` keycap. |
| `EscapeKey` | `string` | `—` | Display text for the `Esc` keycap. |
| `MacWordModifier` | `string` | `—` | Word-accept modifier keycap on macOS (`"⌘"`). |
| `WordModifier` | `string` | `—` | Word-accept modifier keycap on non-macOS platforms (`"Ctrl"`). |
| `WordHint` | `string` | `—` | Hint text following the word modifier (`"word"`). |
| `DismissHint` | `string` | `—` | Hint text following the Escape keycap (`"dismiss"`). |
| `NextKey` | `string` | `—` | Keycap shown when multiple candidates are available (`"Alt+]"`). |
| `NextHint` | `string` | `—` | Hint text following `NextKey` (`"next"`). |
| `AcceptSuggestion` | `string` | `—` | Accessible name of the chip when `Ready`. |
| `RetrySuggestion` | `string` | `—` | Accessible name of the chip when in `Error`. |
| `ModelChip` | `Func<string, string>` | `—` | Accessible name formatter for the idle model chip. |
| `KeysDescription` | `string` | `—` | Accessible keyboard usage description attached to the field. |
| `SuggestionAnnouncement` | `Func<string, string>` | `—` | Formats the polite live-region announcement for a completed suggestion. |

### `GhostTextModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name shown in the idle pill chip. |
| `Mark` | `SvgDocument?` | `—` | Optional `12 px` stroked SVG mark rendered beside `Name`. |
| `MarkColor` | `Color?` | `—` | Optional tint color applied to `Mark`. |

### `GhostTextSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Script` | `IReadOnlyList<GhostTextSimulationLine>?` | `—` | Ordered typed lines and streamed ghost continuations. |
| `Suggest` | `GhostTextSuggest?` | `—` | Fallback resolver used after the user clicks into the field to type manually. |
| `IsRunning` | `bool` | `—` | Whether the scripted typing simulation is currently active. |

### `GhostTextSimulationLine` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Typed` | `string` | `—` | Prefix text typed character-by-character by the simulation. |
| `Reply` | `string` | `—` | Ghost continuation streamed after `Typed`. |

### `GhostTextStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No active suggestion or request; chip shows model mark and name. |
| `Thinking` | `1` | Request in flight awaiting first chunks; chip shows shimmering `"Thinking"`. |
| `Loading` | `1` | Alias for `Thinking`. |
| `Ready` | `2` | Suggestion visible at the caret (may still be streaming); `Tab` accepts. |
| `Error` | `3` | Request threw or faulted; chip shows `"No suggestion · Retry"`. |

### `GhostTextStatusChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OldStatus` | `GhostTextStatus` | `—` | Previous suggestion status before the transition. |
| `NewStatus` | `GhostTextStatus` | `—` | New active suggestion status. |

### `GhostTextVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Default` | `0` | Bordered field with surface background, hover border, and keyboard focus ring. |
| `Field` | `0` | Alias for `Default`. |
| `Compact` | `1` | Compact bordered field with tighter padding. |
| `Plain` | `2` | Borderless, backgroundless flush editor for embedding inside custom cards. |

## Related

- [Textarea](/arc/textarea): Multi-line plain text input without AI completion.
- [Input](/arc/input): Single-line plain text field.
- [Mention input](/arc/mention-input): Composer supporting `@` mention autocomplete popovers.
- [Code suggestion](/arc/code-suggestion): Multi-hunk inline code diff accept/reject control.
- [Text shimmer](/arc/text-shimmer): Animated shimmer indicator used for thinking states.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/GhostText.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
