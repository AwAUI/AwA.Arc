---
title: "PII redaction"
summary: "A privacy guardrail workbench where personal and sensitive data is detected and redacted before a prompt reaches the model, and the streaming reply comes back with original values restored locally."
---

<Demo name="Interactive Playground" />

## When to use

`PiiRedaction` makes an AI privacy guardrail tangible. Scanning highlights each detected name, email, phone number, payment card, SSN, API key, or IPv4 address in the prompt, populates per-category cells, and swaps each span into a numbered token pill (`[EMAIL_1]`) or an animated black-bar wipe-over (`[REDACTED]`). Sending moves the safe prompt through a three-node `You → PII guard → Model` flow strip, streams the reply with placeholders intact, and restores the original values locally for the user. A `Show original` switch flips between the safe prompt and the original message without shifting text height.

- **Explaining or proving privacy guardrails** inside customer support copilots, healthcare assistants, financial workflows, or enterprise AI chat.
- **Admin settings and onboarding screens** where teams preview what a DLP/PII filter catches before enabling enforcement.
- **Interactive compliance sandboxes** where operators paste sample tickets or logs and inspect the exact safe prompt sent upstream.

## When not to use

- **Everyday chat composition**: redact behind the scenes inside [AI chat](/arc/ai-chat) or [AI composer](/arc/ai-composer); show `PiiRedaction` only where the guardrail itself needs visibility or testing.
- **Production compliance without a real NER/DLP backend**: the built-in `PiiRedactor` uses deterministic regex and Luhn checks—supply your own DLP or NER pipeline through `Detector`.
- **Generic agent tool steps in a transcript**: use [Tool call](/arc/tool-call) when displaying arbitrary tool arguments and outputs.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and AI ops controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Wire `Detector` and `Sender` to your backend DLP service and model endpoint. Leave `AutoPlay` `false` in production UI, and set `Message=""` with `Simulation="null"` when starting from an empty editable input.

```xml
@using AwA.Arc.Special.Ai

<PiiRedaction AutoPlay="false"
              MaskStyle="PiiMaskStyle.Token"
              ShowExtendedCategories="true"
              ModelName="Claude Sonnet 4"
              OnRedacted="@(res => AuditRedaction(res.Entities))"
              OnReplyRestored="@(reply => LogReply(reply))" />
```

```csharp
var card = new PiiRedaction
{
    Names = [currentUser.DisplayName],
    AutoPlay = false,
    MaskStyle = PiiMaskStyle.Token,
    ShowExtendedCategories = true,
    Detector = async (text, ct) => await dlpClient.ScanAsync(text, ct),
    Sender = async (safePrompt, ct) => await chatClient.CompleteAsync(safePrompt, ct),
    OnRedacted = result => audit.Log("pii.redacted", result.Entities.Count),
    OnReplyRestoredDetail = info => telemetry.Record(info.Restored, info.IsSimulated),
};
```

### Anatomy and phases

1. **Header**: shield mark, `"PII guard"` heading, rolling redacted-count badge, and a `"Simulated"` tag when no `Sender` is attached.
2. **Message box**: inline editable field in `Idle`, staggered marked original during `Scanning`, and safe prompt afterwards—with `Show original` switching cleanly over stacked layers. Individual masked spans can also be clicked to peek briefly (`PeekEntity`).
3. **Category filter cells**: `Name`, `Email`, `Phone`, and `Card` (plus `SSN`, `API Key`, and `IP` when `ShowExtendedCategories` is true or matches exist). Clicking a cell toggles that category filter in place.
4. **Flow strip**: `You → PII guard → Model` with animated connector dots and shimmering active node labels.
5. **Reply box**: streams the raw model reply in chunks, then restores original values locally with colored underline marks.
6. **Footer**: icon + live status text, Copy redacted prompt button (`ShowCopyButton`), Reset, and a single primary action button (`Scan` → `Stop` → `Send` → `Stop` → `Run again` / `Retry`) so focus stays put across the entire lifecycle.

### Security Incident & Black-Bar Wipe

Enable `ShowExtendedCategories="true"` and `MaskStyle="PiiMaskStyle.BlackBar"` to surface leaked API keys, IPv4 addresses, and US SSNs alongside names and emails, masking them with an animated black-bar `[REDACTED]` wipe-over while still restoring placeholders in the local reply.

<Demo name="Security Incident & Black-Bar Wipe" />

### AutoPlay Guardrail Loop

With `AutoPlay="true"` under `Full` motion, the card continuously plays `Scan → Send → Stream → Restore → Reset` using `Simulation` until the reader edits text, toggles a category, clicks a span, or activates a button.

<Demo name="AutoPlay Guardrail Loop" />

### Backend helpers (`PiiRedactor`)

Use the static `PiiRedactor` helper directly on your backend before prompts leave your trust boundary:

```csharp
var matches = PiiRedactor.Detect(message, [user.Name]);
var redacted = PiiRedactor.Redact(message, matches);
var rawReply = await model.CompleteAsync(redacted.SafePrompt, ct);
var restored = PiiRedactor.Restore(rawReply, redacted.Entities);
```

### Design tokens

`PiiRedaction` uses `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`, plus optional per-type color overrides (`NameColor`, `EmailColor`, `PhoneColor`, `CardColor`, `SsnColor`, `ApiKeyColor`, `IpAddressColor`).

## Motion

`PiiRedaction` drives all phase transitions, layer swaps, flow dots, and word streaming through a single `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Scan entity marks | Staggered 120 ms apart with 160 ms category tint | All at once | All at once |
| Safe prompt / Show original / BlackBar wipe | Stacked layer crossfade (100 ms out / 160 ms in) or animated wipe | Crossfade without travel | Instant snap |
| Flow strip hops | 460 ms ease-in-out travelling dot + shimmering active label | No travelling dot | No travelling dot |
| Reply streaming & restoration | 3–6 word chunks with 160 ms fade, then crossfade to restored text | Whole reply fades, then restores | Instant snap |
| AutoPlay loop | Loops while mounted under Full motion until interaction | Off | Off |

## Accessibility and keyboard

- **Live status announcements**: an `aria-live="polite"` region with `role="status"` announces every phase transition, redacted item count, copy confirmation, and `"Simulated, nothing was sent"` when running without a `Sender`.
- **Single-focus primary button**: `Scan`, `Stop`, `Send`, `Run again`, and `Retry` share one button element so keyboard focus never drops mid-flow; `Reset` returns focus to the editor.
- **Non-color cues**: category filter cells expose `aria-pressed` and show token badges (`EMAIL_1`) or `"None found"` / `"Filter off"`, while `Show original` exposes `role="switch"` and `aria-checked`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through the message editor (when `Idle`), `Show original` switch, category filter cells, Copy button, Reset, and primary action button. |
| `Enter` / `Space` | Activates the focused button, toggles `Show original`, toggles a category filter cell, or peeks a redacted token. |
| `Cmd/Ctrl + Enter` | Starts a scan directly from the editable message field. |
| `Escape` | Cancels editing or clears transient focus/overlay state. |

## API reference

Public properties and callbacks on `PiiRedaction`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ApiKeyColor` | `Color?` | `null` | Optional custom color for API key marks and category cell. |
| `AutoPlay` | `bool` | `false` | Plays `Scan → Send → Stream → Restore` on a loop under Full motion until user interaction. |
| `CardColor` | `Color?` | `null` | Optional custom color for payment card marks and category cell. |
| `EmailColor` | `Color?` | `null` | Optional custom color for email marks and category cell. |
| `InitialPhase` | `PiiRedactionPhase?` | `null` | Optional initial workflow phase (`null` defaults to `Idle` when `AutoPlay` is true or message is empty, `Redacted` otherwise). |
| `IpAddressColor` | `Color?` | `null` | Optional custom color for IPv4 address marks and category cell. |
| `IsEditable` | `bool` | `true` | Allows editing the message inline before a scan. |
| `Labels` | `PiiRedactionLabels` | `Default` | Complete localization table for all visible text, cell values, and live announcements. |
| `MaskStyle` | `PiiMaskStyle` | `Token` | `Token` (`[EMAIL_1]` colored pills) or `BlackBar` (animated redaction bar wipe-over). |
| `Message` | `string?` | `Default / Simulation` | Initial user prompt to scan and redact; `null` uses `Simulation.Message`. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Model name shown on the flow strip and above the reply. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion compliance. |
| `NameColor` | `Color?` | `null` | Optional custom color for name marks and category cell. |
| `PhoneColor` | `Color?` | `null` | Optional custom color for phone number marks and category cell. |
| `ShowCopyButton` | `bool` | `true` | Whether to show the Copy → Check button in the footer. |
| `ShowExtendedCategories` | `bool` | `false` | Whether to show extended category cells (`SSN`, `API Key`, `IP`) even when none are detected. |
| `ShowOriginal` | `bool` | `false` | Initial state of the `Show original` switch. |
| `Simulation` | `PiiRedactionSimulation?` | `Default` | Self-contained prompt, names, model name, and placeholder reply for offline demos. |
| `SsnColor` | `Color?` | `null` | Optional custom color for SSN marks and category cell. |
| `Names` | `IReadOnlyList<string>?` | `Simulation names` | Known names always flagged in addition to built-in introduction patterns. |
| `Detector` | `Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>?` | `null` | Optional async DLP/NER detector replacing the built-in `[GeneratedRegex]` `PiiRedactor`. |
| `OnCopy` | `Action<string>?` | `null` | Invoked when the Copy button is activated with the copied safe prompt. |
| `OnPhaseChanged` | `Action<PiiRedactionPhase>?` | `null` | Invoked when the redaction phase changes. |
| `OnPhaseTransition` | `Action<PiiRedactionPhase, PiiRedactionPhase>?` | `null` | Invoked with `(oldPhase, newPhase)` on every phase transition. |
| `OnReady` | `Action<PiiRedaction>?` | `null` | Invoked once when mounted, exposing the live component instance. |
| `OnRedacted` | `Action<PiiRedactionResult>?` | `null` | Invoked when a prompt is redacted. |
| `OnReplyRestored` | `Action<string>?` | `null` | Invoked when a model reply has local entities restored. |
| `OnReplyRestoredDetail` | `Action<PiiReplyRestoredInfo>?` | `null` | Invoked with raw, restored, and simulated metadata when a reply is restored. |
| `Sender` | `Func<string, CancellationToken, Task<string>>?` | `null` | Optional async model sender receiving the safe prompt and returning a raw reply with placeholders. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentMaskStyle` | `PiiMaskStyle` | `Token` | Read-only active mask style (`Token` or `BlackBar`). |
| `Entities` | `IReadOnlyList<PiiEntity>` | `[]` | Read-only detected and redacted entities from the latest scan, in source order. |
| `IsShowingOriginal` | `bool` | `false` | Read-only flag indicating whether the original message is currently displayed. |
| `IsSimulated` | `bool` | `true` | Read-only flag indicating whether replies are simulated (`Sender is null`). |
| `Phase` | `PiiRedactionPhase` | `Redacted` | Read-only current workflow phase. |
| `Reply` | `string?` | `null` | Read-only locally restored reply once phase reaches `Done`. |
| `SafePrompt` | `string?` | `null` | Read-only safe prompt containing placeholders once scanned. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, staggered scan marks, flow dots, and wipe transitions. |
| `Reduced` | `1` | Reduced motion: quick fades without travelling dots or wipe slides. |
| `Off` | `2` | Motion disabled: all phases, marks, and replies snap immediately. |

### `PiiEntity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `—` | Detected PII category (`Name`, `Email`, `Phone`, `Card`, `Ssn`, `ApiKey`, `IpAddress`). |
| `Start` | `int` | `—` | Zero-based start index of the entity in the original prompt. |
| `End` | `int` | `—` | Exclusive end index of the entity in the original prompt. |
| `Value` | `string` | `—` | Original matched substring extracted from the prompt. |
| `Token` | `string` | `—` | Numbered token identifier without brackets (such as `"EMAIL_1"`). |
| `PromptStart` | `int` | `—` | Zero-based start index of the placeholder in `SafePrompt`. |
| `Placeholder` | `string` | `—` | Bracketed placeholder inserted into `SafePrompt` (such as `"[EMAIL_1]"`). |
| `PromptEnd` | `int` | `—` | Exclusive end index of the placeholder in `SafePrompt`. |

### `PiiMaskStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Token` | `0` | Colored numbered placeholder pills such as `[EMAIL_1]` (default). |
| `BlackBar` | `1` | Animated redaction black-bar / `[REDACTED]` wipe-over mask. |

### `PiiMatch` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `—` | Category of the matched span. |
| `Start` | `int` | `—` | Zero-based inclusive start index in the scanned text. |
| `End` | `int` | `—` | Exclusive end index in the scanned text. |
| `Length` | `int` | `—` | Character length (`End - Start`). |

### `PiiRedactionLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Card heading and guard node label in the flow strip. |
| `CardName` | `string` | `—` | Accessible name of the card container. |
| `Simulated` | `string` | `—` | Tag beside the title while replies are simulated. |
| `SimulatedNotice` | `string` | `—` | Suffix appended to polite announcements for simulated replies. |
| `Message` | `string` | `—` | Message section label before a scan. |
| `SafePrompt` | `string` | `—` | Message section label while showing the redacted prompt. |
| `Original` | `string` | `—` | Message section label while showing the marked original message. |
| `Placeholder` | `string` | `—` | Placeholder text inside the empty message field. |
| `ShowOriginal` | `string` | `—` | Label of the switch flipping between safe prompt and original message. |
| `Name` | `string` | `—` | Label of the Name category cell. |
| `Email` | `string` | `—` | Label of the Email category cell. |
| `Phone` | `string` | `—` | Label of the Phone category cell. |
| `Card` | `string` | `—` | Label of the Payment Card category cell. |
| `Ssn` | `string` | `—` | Label of the SSN category cell. |
| `ApiKey` | `string` | `—` | Label of the API Key category cell. |
| `IpAddress` | `string` | `—` | Label of the IP Address category cell. |
| `NotChecked` | `string` | `—` | Category cell status before scanning. |
| `Checking` | `string` | `—` | Category cell status while scanning. |
| `NoneFound` | `string` | `—` | Category cell status when no entity of that type was matched. |
| `FilterOff` | `string` | `—` | Category cell status when that category filter is disabled. |

### `PiiRedactionPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Editable state before scanning (`Scan` primary action). |
| `Idle` | `0` | Alias for `Ready` matching `PiiRedactionPhase.Idle`. |
| `Scanning` | `1` | Detector is running and marking detected entities in turn. |
| `Redacted` | `2` | Prompt is redacted; safe prompt is visible and ready to `Send`. |
| `Replied` | `3` | Reply has been restored locally for the user. |
| `Done` | `3` | Alias for `Replied` matching `PiiRedactionPhase.Done`. |
| `Sending` | `4` | Safe prompt travels from You through PII guard to the Model. |
| `Thinking` | `5` | Waiting on the upstream model response. |
| `Streaming` | `6` | Model reply streams in with placeholders intact. |
| `Restoring` | `7` | Guard restores local entity values into the streamed reply. |
| `Error` | `8` | Detector or model sender failed; `Retry` re-runs the failed step. |

### `PiiRedactionResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `SafePrompt` | `string` | `—` | Redacted prompt string with placeholders substituted. |
| `Entities` | `IReadOnlyList<PiiEntity>` | `—` | Ordered list of detected and substituted entities. |
| `Prompt` | `string` | `—` | Backward-compatible alias for `SafePrompt`. |

### `PiiRedactionSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Message` | `string?` | `—` | Sample input prompt scanned by the simulation. |
| `Names` | `IReadOnlyList<string>?` | `—` | Known names flagged when `PiiRedaction.Names` is unset. |
| `ModelName` | `string?` | `—` | Model name shown in the flow strip when `PiiRedaction.ModelName` is unset. |
| `Reply` | `string?` | `—` | Simulated model reply containing placeholders (such as `[NAME_1]`) restored by the guard. |

### `PiiReplyRestoredInfo` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Raw` | `string` | `—` | Raw reply returned by the model with placeholders intact. |
| `Restored` | `string` | `—` | Final reply after local entity restoration. |
| `IsSimulated` | `bool` | `—` | True when generated by the built-in simulation instead of `Sender`. |

## Related

- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Switch](/arc/switch): Standalone toggle switch used for binary preferences.
- [Copy button](/arc/copy-button): One-click clipboard action with morphing confirmation.
- [AI chat](/arc/ai-chat): Full conversational interface where PII redaction typically runs behind the scenes.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/PiiRedaction.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
