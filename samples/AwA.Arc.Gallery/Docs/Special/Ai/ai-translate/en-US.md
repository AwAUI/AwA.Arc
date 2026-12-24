---
title: "AI translate"
summary: "Side-by-side live AI language translation widget."
---

<Demo name="Inline AI translator with gliding language pills" />

## When to use

`AiTranslate` — Side-by-side live AI language translation widget.

- Use when you need side-by-side live AI language translation widget.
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

### Multi-sentence French auto-detection & height spring

When SourceLanguage is null, AiTranslate detects the language automatically (Detected · French). Switching between French, English, and Japanese demonstrates sentence-by-sentence old-text retirement and the critically damped height spring.

<Demo name="Multi-sentence French auto-detection & height spring" />

### Compact width & Reduced motion

Below 470 px the status line drops under the action controls and padding tightens; below 380 px the source chip condenses to just the language name. Under Reduced motion, springs and crossfades settle immediately.

<Demo name="Compact width & Reduced motion" />

## Anatomy and states

`AiTranslate` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- In-place streaming paragraph (AiTranslateParagraphEngine): dims old text to 45% over 200 ms, streams chunks every 34 ms with 140 ms per-chunk fade-in, retires one old sentence per new sentence, crossfades cached/original swaps (100 ms out / 160 ms in + 2 px rise), and springs height on a critically damped 0.24 s spring.
- Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction.
- Responsive Narrow (< 470 px) & Compact (< 380 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `region`.
- **ARIA attributes**: `aria-busy`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction.
- **Responsive**: Responsive Narrow (< 470 px) & Compact (< 380 px) breakpoints, Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, and 100% backward compatibility.
- **Performance**: In-place streaming paragraph (AiTranslateParagraphEngine): dims old text to 45% over 200 ms, streams chunks every 34 ms with 140 ms per-chunk fade-in, retires one old sentence per new sentence, crossfades cached/original swaps (100 ms out / 160 ms in + 2 px rise), and springs height on a critically damped 0.24 s spring.
- **Performance**: Language pill switcher with critically damped 0.24 s gliding highlight pill, per-language cache, Original ↔ Translated toggle with crossfading label, Copy → Check spring morph (1.8 s hold), failure recovery with Retry, optional Translator async streaming, and optional self-playing AutoPlay tour that stops permanently on pointer/key interaction.

## API reference

Public properties and callbacks on `AiTranslate`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Author` | `AiTranslateAuthor?` | `null` | Author name, role, and optional avatar shown in the byline. |
| `AuthorName` | `string` | `"Kenji Sato"` | Legacy author name used when Author and Simulation are not set. |
| `AuthorRole` | `string` | `"Release Lead"` | Legacy author role used when Author and Simulation are not set. |
| `AutoPlay` | `bool?` | `null` | Tours languages automatically until first user pointer/key interaction. |
| `CompactWidth` | `double` | `380` | Below this width the language chip shows only the language name (default 380 px). |
| `ContainerWidthOverride` | `double?` | `null` | Optional width override for deterministic responsive testing. |
| `HideAuthor` | `bool` | `false` | When true, hides the author byline even when legacy AuthorName has a default value. |
| `IsSimulated` | `bool?` | `null` | Appends "Simulated, nothing was sent" to polite announcements. Null defaults to true without a live translator. |
| `Labels` | `AiTranslateLabels` | `AiTranslateLabels.Default` | Localization and screen-reader wording for all labels. |
| `ModelName` | `string?` | `"Arc Translate · Sonnet"` | Model credited in the idle status line. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme motion level (Full, Reduced, Off). |
| `NarrowWidth` | `double` | `470` | Below this width the status line drops under the actions and padding tightens (default 470 px). |
| `Simulation` | `AiTranslateSimulation?` | `null` | Self-playing message, byline, translations, and autoplay tour. |
| `SourceLanguage` | `AiTranslateLanguage?` | `null` | Explicit source language (Written in), or null to auto-detect (Detected). |
| `Text` | `string?` | `null` | Original message text; changing it clears cached translations. |
| `Timestamp` | `string?` | `"14:22"` | Timestamp shown after the author's role in the byline. |
| `Value` | `AiTranslateLanguage?` | `null` | Controlled target language; null or source shows the original. |
| `Languages` | `IReadOnlyList<AiTranslateLanguage>?` | `null` | Offered languages in order; defaults to all 6 with source included. |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `null` | Pre-computed translations streamed by the built-in simulation. |
| `OnCopy` | `Action<string>?` | `null` | Fired when the Copy button is clicked with the visible text. |
| `OnLanguageChanged` | `Action<AiTranslateLanguage, bool>?` | `null` | Fired when the reader picks a language or toggles original. |
| `OnReady` | `Action<AiTranslate>?` | `null` | Callback invoked once the component mounts (useful for imperative control and tests). |
| `OnTranslated` | `Action<AiTranslateLanguage, string>?` | `null` | Fired when a translation finishes streaming and is cached. |
| `OnTranslationFailed` | `Action<AiTranslateFailedEvent>?` | `null` | Fired when a translation fails (never for cancelled requests). |
| `Translator` | `Func<AiTranslateRequest, IAsyncEnumerable<string>>?` | `null` | Async streaming translator receiving text, source, target, and CancellationToken. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `DisplayedText` | `string` | `not extracted` | Read-only displayed text state exposed by the component. |
| `EffectiveSourceLanguage` | `AiTranslateLanguage` | `not extracted` | Read-only effective source language state exposed by the component. |
| `FailureMessage` | `string?` | `not extracted` | Read-only failure message state exposed by the component. |
| `HasActiveTimer` | `bool` | `not extracted` | Read-only has active timer state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | Read-only is compact state exposed by the component. |
| `IsCopied` | `bool` | `not extracted` | Read-only is copied state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `LastTranslated` | `AiTranslateLanguage?` | `not extracted` | Read-only last translated state exposed by the component. |
| `ShownLanguage` | `AiTranslateLanguage` | `not extracted` | Read-only shown language state exposed by the component. |
| `ShownText` | `string` | `not extracted` | Read-only shown text state exposed by the component. |
| `State` | `AiTranslateState` | `not extracted` | Read-only state state exposed by the component. |
| `StreamedText` | `string` | `not extracted` | Read-only streamed text state exposed by the component. |
| `TranslatingTo` | `AiTranslateLanguage?` | `not extracted` | Read-only translating to state exposed by the component. |

## Supporting types

### `AiTranslateAuthor` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The person's name; the avatar shows its initials. |
| `Role` | `string?` | `—` | A role or title shown after the name, for example "Release Lead". |
| `AvatarUrl` | `string?` | `—` | Optional avatar image source URI; initials are shown without one. |

### `AiTranslateFailedEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `From` | `AiTranslateLanguage` | `—` | Structured data supplied by the consuming application. |
| `To` | `AiTranslateLanguage` | `—` | Structured data supplied by the consuming application. |
| `Message` | `string` | `—` | Text data supplied by the consuming application. |
| `Exception` | `Exception?` | `—` | Structured data supplied by the consuming application. |

### `AiTranslateLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Translate` | `string` | `—` | The picker's label while the original is on screen. |
| `TranslateTo` | `string` | `—` | The accessible name of the language selector. |
| `Original` | `string` | `—` | The note for the source language. |
| `ShowOriginal` | `string` | `—` | The toggle while a translation is on screen. |
| `ShowTranslation` | `string` | `—` | The toggle while the original is on screen and a translation is remembered. |
| `Retry` | `string` | `—` | The button after a failure. |
| `Failed` | `string` | `—` | The status after a failure. |
| `ShowingOriginal` | `string` | `—` | The status while the original is on screen after a translation. |
| `Copy` | `string` | `—` | Copy button accessible label. |
| `Copied` | `string` | `—` | Copy button accessible label while showing confirmation. |
| `TranslatingTo` | `Func<string, string>` | `—` | The status while a translation streams, from the language's English name: "Translating to German". |
| `TranslatedFrom` | `Func<string, string>` | `—` | The status of a finished translation, from the source language's English name: "Translated from French". |
| `Simulated` | `string` | `—` | Added to every announcement while the translations are simulated. |
| `Detected` | `Func<string, string>` | `—` | The chip when the language was detected from the text: "Detected · French". |
| `WrittenIn` | `Func<string, string>` | `—` | The chip when the app passed the language: "Written in French". |
| `Missing` | `Func<string, string>` | `—` | The failure when no ready translation exists for a language and no translator is set. |
| `Region` | `Func<string, string>` | `—` | The card's accessible name, from the author's name (null without a byline). |
| `LanguageName` | `Func<AiTranslateLanguage, string>` | `—` | A language's English name for statuses and the chip: "German". |
| `NativeName` | `Func<AiTranslateLanguage, string>` | `—` | A language's own name for the language pills: "Deutsch". |

### `AiTranslateLanguage` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `English` | `0` | English (en). |
| `German` | `1` | German, Deutsch (de). |
| `French` | `2` | French, Français (fr). |
| `Spanish` | `3` | Spanish, Español (es). |
| `Japanese` | `4` | Japanese, 日本語 (ja). |
| `Portuguese` | `5` | Portuguese, Português (pt). |

### `AiTranslateRequest` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `From` | `AiTranslateLanguage` | `—` | Structured data supplied by the consuming application. |
| `To` | `AiTranslateLanguage` | `—` | Structured data supplied by the consuming application. |
| `CancellationToken` | `CancellationToken` | `—` | Structured data supplied by the consuming application. |

### `AiTranslateSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string?` | `—` | The message, in its original language. |
| `SourceLanguage` | `AiTranslateLanguage?` | `—` | The language of Text; null detects it from the text and the chip reads Detected. |
| `Translations` | `IReadOnlyDictionary<AiTranslateLanguage, string>?` | `—` | The translations streamed when a language is picked. A language that is missing shows the failure. |
| `Author` | `AiTranslateAuthor?` | `—` | Who wrote the message, shown in the byline; null shows no byline. |
| `Timestamp` | `string?` | `—` | Shown after the author's role, for example "14:22" or "Oct 27, 09:14". |
| `ModelName` | `string?` | `—` | The model credited in the status line (its idle label), when the card has no ModelName. |
| `Tour` | `IReadOnlyList<AiTranslateLanguage>?` | `—` | The languages the self-playing tour picks in turn before it shows the original again, and loops. Null tours every language that has a translation, in the picker's order. |

### `AiTranslateState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Original` | `0` | The text in its own language. |
| `Translating` | `1` | A translation is streaming in over the dimmed text. |
| `Translated` | `2` | A finished translation. |
| `Failed` | `3` | The last translation failed: the previous text is back, with Couldn't translate and Retry. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Writing/Ai/AiTranslate.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
