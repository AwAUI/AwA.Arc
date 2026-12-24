---
title: "AI translate"
summary: "An inline AI translation card with gliding language pills, automatic source detection, sentence-by-sentence streaming over dimmed original text, cached Original ↔ Translated toggling, and Copy confirmation."
---

<Demo name="Inline AI translator with gliding language pills" />

## When to use

`AiTranslate` translates a message, comment, or release note inline without pulling readers out of context. A byline with the author's avatar and a detected/explicit language chip sits above the paragraph; underneath are gliding language pills, an `Original` ↔ `Translated` toggle, a `Copy` → `Check` button, and a model-credited status line. Picking a language dims the text on screen and streams the translation in place—retiring one old sentence per new sentence while the paragraph height springs smoothly—and caches completed translations so switching back crossfades immediately.

- **Multilingual comments, reviews, and support messages**: Let readers translate user-generated messages inline and toggle back to the original in one click.
- **Global release notes and product announcements**: Publish updates in one primary language with instant per-reader language pills (`English`, `Deutsch`, `Français`, `Español`, `日本語`, `Português`).
- **Reversible streaming translation**: Keep original text visible and dimmed until replaced sentence by sentence, with cancellation on rapid language switching.

## When not to use

- **Localizing full application UI chrome**: Use your application's localization resource pipeline for menus, dialogs, and buttons.
- **Long multi-section documents**: Use [Agent cursor](/arc/agent-cursor) or a full document view when content has headings and multiple sections; `AiTranslate` is built for a focused message or paragraph.
- **Live speech captions or continuous feeds**: Use a streaming transcript surface when audio or real-time messages append continuously.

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

In `.awaui` markup, mount `<AiTranslate>` with message text, author details, and optional controlled target language:

```xml
@using AwA.Arc.Special.Ai

<AiTranslate
    Text="Version 4.2 ships today with faster cold starts and offline drafts."
    AuthorName="Kenji Sato"
    AuthorRole="Release Lead"
    Timestamp="14:22"
    ModelName="Arc Translate · Sonnet"
    SourceLanguage="AiTranslateLanguage.English" />
```

In C#, supply `Text` and wire `Translator` to yield incremental chunks from your translation endpoint (honouring `request.CancellationToken` when the user switches languages or toggles original):

```csharp
var card = new AiTranslate
{
    Text = message.Body,
    Author = new AiTranslateAuthor { Name = message.Author, Role = message.Role },
    Timestamp = "14:22",
    ModelName = "Gemini 3.8 Flash",
    OnLanguageChanged = (lang, isOriginal) => SavePreference(lang, isOriginal),
    OnTranslated = (lang, text) => CacheTranslation(message.Id, lang, text),
    Translator = TranslateAsync,
};

async IAsyncEnumerable<string> TranslateAsync(AiTranslateRequest request)
{
    await foreach (var delta in model.StreamAsync(request.Text, request.From, request.To, request.CancellationToken))
    {
        yield return delta;
    }
}
```

Without a `Translator`, `AiTranslate` streams pre-populated `Translations` or plays `Simulation` (`AiTranslateSimulation`). With neither `Text` nor `Simulation`, the card renders an empty state with language controls disabled until text arrives.

### Anatomy

1. **Byline & source chip**: Author initials/image avatar, name, role, `Timestamp`, and the trailing language chip (`"Detected · French"` when `SourceLanguage` is `null`, or `"Written in French"` when explicitly set; hidden when `HideAuthor` is `true` for the byline).
2. **Paragraph (`AiTranslateParagraphEngine`)**: Retained drawing surface displaying the active text—dimming old text to 45% over 200 ms and retiring one old sentence per new sentence as chunks stream in.
3. **Gliding language pills & actions**: Pill switcher with a 0.24 s gliding highlight pill, `Original` ↔ `Translated` toggle, `Copy` → `Check` button (1.8 s confirmation hold), and `Retry` on failure.
4. **Status line**: Model mark and crossfading status (`ModelName`, `"Translating to German"`, `"Translated from French"`, `"Showing original"`, or warning icon + `"Couldn't translate"`).

### Multi-sentence French auto-detection & height spring

<Demo name="Multi-sentence French auto-detection & height spring" />

When `SourceLanguage` is `null`, `AiTranslate` runs lightweight language detection and displays `"Detected · French"` in the trailing chip. Switching across multi-sentence passages (`French`, `English`, `Japanese`) demonstrates sentence-by-sentence old-text retirement paired with a bounce-free 0.24 s height spring, plus per-language caching so revisiting a completed language crossfades instantly. Call `SelectLanguage(lang)`, `Pick(lang)`, `ToggleOriginal()`, `Retry()`, or `CopyText()` imperatively from host code at any time.

### Compact width & Reduced motion

<Demo name="Compact width & Reduced motion" />

`AiTranslate` measures its own container width up to 620 px (or `ContainerWidthOverride`). Below `NarrowWidth` (default `470 px`), padding tightens and the status line wraps cleanly beneath the action controls; below `CompactWidth` (default `380 px`), the source chip condenses to just the language name (`"French"` instead of `"Detected · French"`). Under `ArcMotionLevel.Reduced` or `Off`, height springs and crossfades settle immediately and auto-play stops after a single pass.

### Composition and shell properties

`AiTranslate` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Sentence-paced streaming**: Text dims to 45% over 200 ms, then streams chunks every 34 ms with 140 ms per-chunk fades, retiring one dimmed sentence for each new sentence started.
- **Gliding pill & height springs**: The language selection pill and paragraph height animate on critically damped 0.24 s springs with zero overshoot.
- **Crossfades & Copy morph**: Cached translations, Original ↔ Translated toggles, and status labels crossfade (`100 ms` out / `160 ms` in + 2 px rise); `Copy` morphs to a check icon for 1.8 s.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Semantic regions & busy state**: The card exposes `role="region"` named from the author byline, while the paragraph updates `aria-busy` while actively streaming.
- **Polite live announcements**: Translation start, completion, showing original, failures, and simulated mode (`"Simulated, nothing was sent"`) announce via `aria-live="polite"`.
- **Pressed toggles & non-color status**: Language pills and the `Original` toggle expose `aria-pressed`, and errors pair a warning glyph with explicit text and `Retry`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across the language pill buttons, the `Original` toggle, `Copy`, and `Retry` on failure. |
| `Enter` / `Space` | Selects the focused language pill, toggles original vs translated text, copies visible text, or retries a failed translation. |

## API reference

Public properties and callbacks on `AiTranslate`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Author` | `AiTranslateAuthor?` | `null` | Author identity (`Name`, `Role`, optional `AvatarUrl`) displayed in the byline. |
| `AuthorName` | `string` | `"Kenji Sato"` | Shorthand author name used when `Author` and `Simulation` are unset. |
| `AuthorRole` | `string` | `"Release Lead"` | Shorthand author role used when `Author` and `Simulation` are unset. |
| `AutoPlay` | `bool?` | `null` | Automatically tours offered languages until the first user pointer or keyboard interaction. |
| `CompactWidth` | `double` | `380` | Width threshold below which the source language chip condenses to just the language name. |
| `ContainerWidthOverride` | `double?` | `null` | Optional width override in logical pixels for deterministic responsive testing. |
| `HideAuthor` | `bool` | `false` | Hides the author byline even when default `AuthorName` is present. |
| `IsSimulated` | `bool?` | `null` | Appends `"Simulated, nothing was sent"` to announcements; `null` defaults to `true` without `Translator`. |
| `Labels` | `AiTranslateLabels` | `Default` | Localization table for all UI labels, language names, and announcements. |
| `ModelName` | `string?` | `"Arc Translate · Sonnet"` | Model name credited in the idle status line. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion override (`Full`, `Reduced`, or `Off`). |
| `NarrowWidth` | `double` | `470` | Width threshold below which padding tightens and the status line drops under the actions. |
| `Simulation` | `AiTranslateSimulation?` | `null` | Built-in or custom simulation providing message text, translations, and autoplay tour. |
| `SourceLanguage` | `AiTranslateLanguage?` | `null` | Explicit source language (`"Written in …"`), or `null` for auto-detection (`"Detected · …"`). |
| `Text` | `string?` | `null` | Original message text; assigning new text clears cached translations. |
| `Timestamp` | `string?` | `"14:22"` | Timestamp displayed after `AuthorRole` in the byline. |
| `Value` | `AiTranslateLanguage?` | `null` | Controlled target language; `null` or source language shows the original text. |
| `Languages` | `IReadOnlyList<AiTranslateLanguage>?` | `null` | Ordered list of target language pills; defaults to all 6 languages. |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `null` | Pre-computed translations streamed when no async `Translator` is provided. |
| `OnCopy` | `Action<string>?` | `null` | Raised with the currently visible text when `Copy` is pressed. |
| `OnLanguageChanged` | `Action<AiTranslateLanguage, bool>?` | `null` | Raised when the user picks a language or toggles original: `(language, isOriginal)`. |
| `OnReady` | `Action<AiTranslate>?` | `null` | Raised once on mount with the mounted `AiTranslate` instance. |
| `OnTranslated` | `Action<AiTranslateLanguage, string>?` | `null` | Raised when a translation finishes streaming and is cached. |
| `OnTranslationFailed` | `Action<AiTranslateFailedEvent>?` | `null` | Raised when translation throws (never raised for cancelled requests). |
| `Translator` | `Func<AiTranslateRequest, IAsyncEnumerable<string>>?` | `null` | Async streaming translator receiving `Text`, `From`, `To`, and `CancellationToken`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `0` | Read-only structural build counter for diagnostics. |
| `DisplayedText` | `string` | `""` | Read-only text currently rendered in the paragraph surface. |
| `EffectiveSourceLanguage` | `AiTranslateLanguage` | `English` | Read-only resolved source language (explicit or auto-detected). |
| `FailureMessage` | `string?` | `null` | Read-only error message captured from the most recent failed translation. |
| `HasActiveTimer` | `bool` | `false` | Read-only flag indicating whether the `UIClock` animation timer is running. |
| `IsCompact` | `bool` | `false` | Read-only flag (`true` when width is below `CompactWidth`). |
| `IsCopied` | `bool` | `false` | Read-only flag while the Copy confirmation check state is active. |
| `IsNarrow` | `bool` | `false` | Read-only flag (`true` when width is below `NarrowWidth`). |
| `LastTranslated` | `AiTranslateLanguage?` | `null` | Read-only most recent non-original language translated or cached. |
| `ShownLanguage` | `AiTranslateLanguage` | `English` | Read-only language of the text currently displayed. |
| `ShownText` | `string` | `""` | Read-only complete target string for the currently shown language. |
| `State` | `AiTranslateState` | `Original` | Read-only current lifecycle state (`Original`, `Translating`, `Translated`, `Failed`). |
| `StreamedText` | `string` | `""` | Read-only accumulated streamed text received so far. |
| `TranslatingTo` | `AiTranslateLanguage?` | `null` | Read-only target language currently being translated while `State == Translating`. |

## Supporting types

### `AiTranslateAuthor` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Author display name used in the byline and initials avatar. |
| `Role` | `string?` | `null` | Optional role or title shown beside the author's name. |
| `AvatarUrl` | `string?` | `null` | Optional avatar image URI; renders initials when omitted. |

### `AiTranslateFailedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `From` | `AiTranslateLanguage` | `—` | Source language of the failed request. |
| `To` | `AiTranslateLanguage` | `—` | Target language of the failed request. |
| `Message` | `string` | `—` | Human-readable failure message shown as status tooltip. |
| `Exception` | `Exception?` | `null` | Underlying exception thrown by `Translator`, if any. |

### `AiTranslateLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Translate` | `string` | `"Translate"` | Language picker label while showing original text. |
| `TranslateTo` | `string` | `"Translate to"` | Accessible name for the language pill selector group. |
| `Original` | `string` | `"Original"` | Label denoting the source language pill. |
| `ShowOriginal` | `string` | `"Show original"` | Toggle button label while viewing a translation. |
| `ShowTranslation` | `string` | `"Show translation"` | Toggle button label while viewing original with a cached translation. |
| `Retry` | `string` | `"Retry"` | Retry button label shown after a failed translation. |
| `Failed` | `string` | `"Couldn't translate"` | Status label after a translation error. |
| `ShowingOriginal` | `string` | `"Showing original"` | Status label when toggled back to the original text. |
| `Copy` | `string` | `"Copy"` | Accessible label for the Copy button. |
| `Copied` | `string` | `"Copied"` | Accessible label while Copy confirmation check is active. |
| `TranslatingTo` | `Func<string, string>` | `—` | Active streaming status formatter (e.g., `"Translating to German"`). |
| `TranslatedFrom` | `Func<string, string>` | `—` | Completed translation status formatter (e.g., `"Translated from French"`). |
| `Simulated` | `string` | `"Simulated, nothing was sent"` | Suffix appended to announcements when simulated. |
| `Detected` | `Func<string, string>` | `—` | Source chip formatter for auto-detected language (`"Detected · French"`). |
| `WrittenIn` | `Func<string, string>` | `—` | Source chip formatter for explicit `SourceLanguage` (`"Written in French"`). |
| `Missing` | `Func<string, string>` | `—` | Error message formatter when neither `Translator` nor cached entry exists for a language. |
| `Region` | `Func<string, string>` | `—` | Accessible card region name formatter from author name. |
| `LanguageName` | `Func<AiTranslateLanguage, string>` | `—` | English language name formatter for status lines and the source chip. |
| `NativeName` | `Func<AiTranslateLanguage, string>` | `—` | Native endonym formatter for language pills (e.g., `"Deutsch"`, `"日本語"`). |

### `AiTranslateLanguage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `English` | `0` | English (`en`). |
| `German` | `1` | German / Deutsch (`de`). |
| `French` | `2` | French / Français (`fr`). |
| `Spanish` | `3` | Spanish / Español (`es`). |
| `Japanese` | `4` | Japanese / 日本語 (`ja`). |
| `Portuguese` | `5` | Portuguese / Português (`pt`). |

### `AiTranslateRequest` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Original source text to translate. |
| `From` | `AiTranslateLanguage` | `—` | Resolved source language. |
| `To` | `AiTranslateLanguage` | `—` | Requested target language. |
| `CancellationToken` | `CancellationToken` | `—` | Token cancelled when switching languages, toggling original, or unmounting. |

### `AiTranslateSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `null` | Simulated original message text. |
| `SourceLanguage` | `AiTranslateLanguage?` | `null` | Explicit simulated source language, or `null` to run auto-detection. |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `null` | Pre-computed translations streamed when a language is picked. |
| `Author` | `AiTranslateAuthor?` | `null` | Simulated author shown in the byline; `null` hides the byline. |
| `Timestamp` | `string?` | `null` | Simulated timestamp shown after the author role. |
| `ModelName` | `string?` | `null` | Model name credited when the component's `ModelName` is unset. |
| `Tour` | `IReadOnlyList<AiTranslateLanguage>?` | `null` | Ordered languages visited during `AutoPlay`; `null` tours all available translations. |

### `AiTranslateState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Original` | `0` | Displaying the source text in its original language. |
| `Translating` | `1` | Streaming a new translation over the dimmed source text. |
| `Translated` | `2` | Displaying a completed or cached translation. |
| `Failed` | `3` | Translation failed; previous text restored with `Couldn't translate` and `Retry`. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full gliding pill springs, 0.24 s height spring, sentence dimming, and chunk fades. |
| `Reduced` | `1` | Reduced motion: instant height and pill snaps with brief crossfades and single-pass tour. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

## Related

- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Dropdown menu](/arc/dropdown-menu): Compact menu overlay for secondary selection lists.
- [Badge](/arc/badge): Small inline status or language metadata chip.
- [Agent cursor](/arc/agent-cursor): Collaborative AI document rewriting with cursor overlay.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiTranslate.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
