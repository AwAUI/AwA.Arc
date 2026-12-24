---
title: "PII redaction"
summary: "Interactive PII entity detection and one-click redaction preview."
---

<Demo name="Interactive Playground" />

## When to use

`PiiRedaction` — Interactive PII entity detection and one-click redaction preview.

- Use when you need interactive PII entity detection and one-click redaction preview.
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
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Security Incident & Black-Bar Wipe

Detects leaked API keys, IPv4 addresses, and US SSNs alongside names and emails, masking them with an animated black-bar [REDACTED] wipe-over while preserving local reply restoration.

<Demo name="Security Incident & Black-Bar Wipe" />

### AutoPlay Guardrail Loop

Plays the complete Scan → Send → Stream → Restore → Reset guardrail sequence on a continuous loop under Full motion until the reader interacts.

<Demo name="AutoPlay Guardrail Loop" />

## Anatomy and states

`PiiRedaction` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Staggered 120 ms scan mark tinting, colored `[TOKEN]` pills or animated black-bar / `[REDACTED]` wipe-over, crossfading `Show original` switch, and click-to-temporarily-peek individual redacted spans.
- 3-node `You → PII guard → Model` flow strip with 460 ms ease-in-out travelling dots, 3–6 word chunked streaming reply with 160 ms per-chunk fades, and local value restoration with colored mark highlights.
- Copy redacted prompt → Check spring morph, AutoPlay loop, Light/Dark OKLCH palette, and `Full`/`Reduced`/`Off` motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `status`, `switch`.
- **ARIA attributes**: `aria-checked`, `aria-disabled`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## API reference

Public properties and callbacks on `PiiRedaction`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ApiKeyColor` | `Color?` | `null` | Controls the api key color setting. |
| `AutoPlay` | `bool` | `false` | Plays Scan → Send → Stream → Restore on a loop under Full motion until user interaction. |
| `CardColor` | `Color?` | `null` | Controls the card color setting. |
| `EmailColor` | `Color?` | `null` | Controls the email color setting. |
| `InitialPhase` | `PiiRedactionPhase?` | `null` | Optional initial workflow phase. Null defaults to Idle when AutoPlay is true or the message is empty, and Redacted otherwise. |
| `IpAddressColor` | `Color?` | `null` | Controls the ip address color setting. |
| `IsEditable` | `bool` | `true` | Allows editing the message inline before a scan. |
| `Labels` | `PiiRedactionLabels` | `Default` | Complete localization table for all visible text, cell values, and live announcements. |
| `MaskStyle` | `PiiMaskStyle` | `Token` | Token ([EMAIL_1] colored pills) or BlackBar (animated redaction bar wipe-over). |
| `Message` | `string?` | `Default / Simulation` | Initial user prompt to scan and redact; null plays Simulation.Message. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Model name shown on the flow strip and above the reply. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `NameColor` | `Color?` | `null` | Optional custom category colors (default to Arc design series tokens). |
| `PhoneColor` | `Color?` | `null` | Controls the phone color setting. |
| `ShowCopyButton` | `bool` | `true` | Whether to show the Copy → Check button in the footer. |
| `ShowExtendedCategories` | `bool` | `false` | Whether to show the extended category cells (SSN, API Key, IP) even when none are detected. |
| `ShowOriginal` | `bool` | `false` | Initial state of the Show original switch. |
| `Simulation` | `PiiRedactionSimulation?` | `Default` | Self-contained prompt, names, model name, and placeholder reply for offline demos. |
| `SsnColor` | `Color?` | `null` | Controls the ssn color setting. |
| `Names` | `IReadOnlyList<string>?` | `Simulation names` | Known names always flagged in addition to built-in introduction patterns. |
| `Detector` | `Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>?` | `null` | Optional async DLP/NER detector replacing the built-in [GeneratedRegex] PiiRedactor. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when the Copy button is activated with the copied safe prompt. |
| `OnPhaseChanged` | `Action<PiiRedactionPhase>?` | `null` | Invoked when the redaction phase changes. |
| `OnPhaseTransition` | `Action<PiiRedactionPhase, PiiRedactionPhase>?` | `null` | Invoked with (oldPhase, newPhase) on every phase transition. |
| `OnReady` | `Action<PiiRedaction>?` | `null` | Invoked once when mounted, exposing the live component instance. |
| `OnRedacted` | `Action<PiiRedactionResult>?` | `null` | Invoked when a prompt is redacted. |
| `OnReplyRestored` | `Action<string>?` | `null` | Invoked when a model reply has local entities restored. |
| `OnReplyRestoredDetail` | `Action<PiiReplyRestoredInfo>?` | `null` | Invoked with full raw + restored + simulated metadata when a reply is restored. |
| `Sender` | `Func<string, CancellationToken, Task<string>>?` | `null` | Optional async model sender receiving the safe prompt and returning a raw reply with placeholders. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentMaskStyle` | `PiiMaskStyle` | `not extracted` | Read-only current mask style state exposed by the component. |
| `Entities` | `IReadOnlyList<PiiEntity>` | `not extracted` | Read-only entities state exposed by the component. |
| `IsShowingOriginal` | `bool` | `not extracted` | Read-only is showing original state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | Read-only is simulated state exposed by the component. |
| `Phase` | `PiiRedactionPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `Reply` | `string?` | `not extracted` | Read-only reply state exposed by the component. |
| `SafePrompt` | `string?` | `not extracted` | Read-only safe prompt state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `PiiEntity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `—` | Structured data supplied by the consuming application. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Token` | `string` | `—` | Colored numbered placeholder pills such as `[EMAIL_1]` (official AwA.Arc default). |
| `PromptStart` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Placeholder` | `string` | `—` | Text data supplied by the consuming application. |
| `PromptEnd` | `int` | `—` | Numeric value supplied by the consuming application. |

### `PiiMaskStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Token` | `0` | Colored numbered placeholder pills such as `[EMAIL_1]` (official AwA.Arc default). |
| `BlackBar` | `1` | Animated redaction black-bar / `[REDACTED]` wipe-over mask. |

### `PiiMatch` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `—` | Structured data supplied by the consuming application. |
| `Start` | `int` | `—` | Numeric value supplied by the consuming application. |
| `End` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Length` | `int` | `—` | Numeric value supplied by the consuming application. |

### `PiiRedactionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The card's title and the guard node of the flow. |
| `CardName` | `string` | `—` | The card's accessible name. |
| `Simulated` | `string` | `—` | The tag beside the title while the reply is simulated. |
| `SimulatedNotice` | `string` | `—` | Added to the announcement of a simulated reply. |
| `Message` | `string` | `—` | The message section's label before a scan. |
| `SafePrompt` | `string` | `—` | The message section's label while it shows the safe prompt. |
| `Original` | `string` | `—` | The message section's label while it shows the original message after a scan. |
| `Placeholder` | `string` | `—` | The placeholder of the empty message field. |
| `ShowOriginal` | `string` | `—` | The label of the switch that flips between the safe prompt and the original. |
| `Name` | `string` | `—` | The type cells' names. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Phone` | `string` | `—` | Text data supplied by the consuming application. |
| `Card` | `string` | `—` | Text data supplied by the consuming application. |
| `Ssn` | `string` | `—` | Text data supplied by the consuming application. |
| `ApiKey` | `string` | `—` | Text data supplied by the consuming application. |
| `IpAddress` | `string` | `—` | Text data supplied by the consuming application. |
| `NotChecked` | `string` | `—` | A type cell before a scan. |
| `Checking` | `string` | `—` | A type cell while the scan runs. |
| `NoneFound` | `string` | `—` | A type cell with nothing of its type. |
| `FilterOff` | `string` | `—` | A type cell whose category filter has been disabled. |

### `PiiRedactionPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Nothing has run: the message can be edited and Scan starts. |
| `Idle` | `0` | Alias for Ready matching official `AwA.Arc.PiiRedactionPhase.Idle`. |
| `Scanning` | `1` | The detector runs and each entity is marked in turn. |
| `Redacted` | `2` | The message is redacted: the safe prompt shows and Send starts. |
| `Replied` | `3` | The reply is restored for the person. |
| `Done` | `3` | Alias for Replied matching official `AwA.Arc.PiiRedactionPhase.Done`. |
| `Sending` | `4` | The safe prompt travels from the person through the guard to the model. |
| `Thinking` | `5` | The model is working on the reply. |
| `Streaming` | `6` | The reply streams in with its placeholders. |
| `Restoring` | `7` | The guard puts the original values back into the reply. |
| `Error` | `8` | The detector or the model failed; Retry runs the failed step again. |

### `PiiRedactionResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SafePrompt` | `string` | `—` | Text data supplied by the consuming application. |
| `Entities` | `IReadOnlyList<PiiEntity>` | `—` | Collection data supplied by the consuming application. |
| `Prompt` | `string` | `—` | Text data supplied by the consuming application. |

### `PiiRedactionSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `string?` | `—` | The message to check. |
| `Names` | `IReadOnlyList<string>?` | `—` | Names the built-in detector always flags when the card has no Names. |
| `ModelName` | `string?` | `—` | The model the safe prompt goes to when the card has no ModelName. |
| `Reply` | `string?` | `—` | The model's reply to Message, with placeholders such as `[NAME_1]` that the guard restores. Null, or an edited message, gets a deterministic stand-in reply. |

### `PiiReplyRestoredInfo` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Raw` | `string` | `—` | Text data supplied by the consuming application. |
| `Restored` | `string` | `—` | Text data supplied by the consuming application. |
| `IsSimulated` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/PiiRedaction.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
