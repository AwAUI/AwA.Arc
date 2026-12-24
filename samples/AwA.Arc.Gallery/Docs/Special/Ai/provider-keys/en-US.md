---
title: "Provider keys"
summary: "API key vault selector for OpenAI, Anthropic, Google and local models."
---

<Demo name="Interactive BYOK vault with verification & countdown rings" />

## When to use

`ProviderKeys` — API key vault selector for OpenAI, Anthropic, Google and local models.

- Use when you need API key vault selector for OpenAI, Anthropic, Google and local models.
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

### Server-only keys (Last4 only)

When your backend never returns full API keys to the client, pass only Last4 and leave Value null. Masked keys still display cleanly, Reveal and Copy automatically disable, and Rotate / Retest / Remove continue working.

<Demo name="Server-only keys (Last4 only)" />

### Loading skeleton shimmer

Set IsLoading = true while fetching stored keys from your API to preserve exact row geometry with an OKLab-interpolated shimmer pulse.

<Demo name="Loading skeleton shimmer" />

## Anatomy and states

1:1 fidelity Arc ProviderKeys BYOK vault built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

`ProviderKeys` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Timed 5-second reveal with Eye/EyeOff scale+fade swap and linearly draining hairline countdown ring, one-click Copy with 1.5 s check morph, Rotate, and Remove with inline draining Undo ring.
- Spring-animated inline Add/Rotate form drawer with live prefix/character/length validation, async TestKey or Simulation verification, 270° spinner, animated green checkmark draw-in, 650 ms Connected hold, and cancellation on close/unmount.
- Loading skeleton shimmer rows, ProviderKeysLabels localization, responsive wide/narrow layout, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-atomic`, `aria-disabled`, `aria-expanded`, `aria-hidden`, `aria-invalid`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Loading skeleton shimmer rows, ProviderKeysLabels localization, responsive wide/narrow layout, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## API reference

Public properties and callbacks on `ProviderKeys`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `"Keys are encrypted at rest and verified before saving."` | Subtitle text under the heading; null or empty hides it. |
| `IsLoading` | `bool` | `false` | Displays placeholder skeleton bars with exact row geometry while keys load. |
| `Labels` | `ProviderKeysLabels` | `Default` | All visible copy, format messages, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance Full / Reduced / Off motion compliance override. |
| `NarrowWidth` | `double` | `560` | Card width below which rows and form stack (default 560 px). |
| `RevealDuration` | `TimeSpan` | `TimeSpan` | How long a revealed key stays visible before masking itself again (default 5 seconds). |
| `Simulation` | `ProviderKeysSimulation?` | `Default simulation` | Built-in simulated verifier when TestKey is null; set explicitly to null to fail with Labels.NoKeyTest. |
| `Title` | `string?` | `"Provider API Keys"` | Card heading; null or empty hides it. |
| `UndoDuration` | `TimeSpan` | `TimeSpan` | How long Undo stays after a removal before OnKeyRemoved is invoked (default 5 seconds). |
| `Keys` | `IReadOnlyList<ProviderKey>?` | `DefaultKeys` | Stored keys per provider (Connected, Invalid, Unset); omit Value to keep full keys server-only. |
| `Providers` | `IReadOnlyList<ProviderKeyProvider>?` | `DefaultProviders` | Ordered provider catalog with key prefix, minimum length, monogram, and optional SVG mark/color. |
| `Footer` | `string?` | `"Keys are encrypted at rest and only used for requests you make."` | Quiet encryption note under the list; null or empty hides it. |
| `OnKeyCopied` | `Action<string>?` | `null` | Invoked when a key is copied to the clipboard. |
| `OnKeyRemoved` | `Action<string>?` | `null` | Invoked when a removal's undo window closes and sticks (or immediately when UndoDuration is zero). |
| `OnKeySaved` | `Action<ProviderKey>?` | `null` | Invoked when a key is added, rotated, or retested and connected (backward-compatible callback). |
| `OnKeySavedDetail` | `Action<ProviderKeySavedEventArgs>?` | `null` | Invoked when a new or rotated key passed its test with mode detail (1:1 AwA.Arc). |
| `OnKeysChanged` | `Action<ProviderKeysChangedEventArgs>?` | `null` | Invoked on every change to the keys list (Added, Rotated, Removed, Restored, Retested). |
| `OnReady` | `Action<ProviderKeys>?` | `null` | Optional mount callback exposing the live component instance for inspection/testing. |
| `TestKey` | `Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>?` | `null` | Async server verification handler for Add, Rotate, and Retest actions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ProviderKey` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | The provider's id. |
| `Status` | `ProviderKeyStatus` | `—` | Structured data supplied by the consuming application. |
| `Value` | `string?` | `—` | Primary value carried by the model. |
| `Last4` | `string?` | `—` | Text data supplied by the consuming application. |
| `LastUsed` | `string?` | `—` | Text data supplied by the consuming application. |
| `Error` | `string?` | `—` | Why the key was rejected ("401 Unauthorized"). |
| `LastUsedAt` | `DateTimeOffset?` | `—` | When the key was last used for a request; null falls back to LastUsed or "Never used". |
| `CheckedAt` | `DateTimeOffset?` | `—` | When the key was last tested. |
| `DisplayLast4` | `string` | `—` | Text data supplied by the consuming application. |

### `ProviderKeyProvider` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `KeyPrefix` | `string` | `—` | Text data supplied by the consuming application. |
| `MinimumLength` | `int` | `—` | Numeric value supplied by the consuming application. |
| `MarkSvg` | `string?` | `—` | Optional SVG markup for a custom 24x24 mark; null shows Monogram in a tinted square. |
| `Monogram` | `string?` | `—` | Optional letters shown when there is no MarkSvg; null uses the first letter of Name. |
| `MarkColor` | `Color?` | `—` | Optional mark tint color; null uses the foreground/surface-muted palette. |

### `ProviderKeySaveMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Add` | `0` | The row had no key. |
| `Rotate` | `1` | The key replaced the one the row had (rotation). |

### `ProviderKeySavedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | The provider's id. |
| `Key` | `string` | `—` | The pasted key when adding or rotating; null when retesting the stored key (test it on your server by provider). |
| `Mode` | `ProviderKeySaveMode` | `—` | Structured data supplied by the consuming application. |

### `ProviderKeyStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unset` | `0` | No key is stored for the provider: the row reads "Not set" and offers Add key. |
| `Connected` | `1` | The key passed its last test. |
| `Invalid` | `2` | The provider rejected the key; Error says why. |

### `ProviderKeyTestRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | The provider's id. |
| `Key` | `string?` | `—` | The pasted key when adding or rotating; null when retesting the stored key (test it on your server by provider). |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled when the form closes or the card leaves the screen. |

### `ProviderKeyTestResult` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsOk` | `bool` | `—` | Whether the provider accepted the key. |
| `Detail` | `string?` | `—` | An optional note on success ("12 models available"). |
| `Error` | `string?` | `—` | Why the key was rejected ("401 Unauthorized"). |

### `ProviderKeysChange` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Added` | `0` | A key was added to an empty row and passed its test. |
| `Rotated` | `1` | A key was replaced by a new one that passed its test. |
| `Removed` | `2` | A key was removed (Undo is still on screen). |
| `Restored` | `3` | A removed key was put back with Undo. |
| `Retested` | `4` | A stored key was tested again and its status updated. |

### `ProviderKeysChangedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `IReadOnlyList<ProviderKey>` | `—` | Collection data supplied by the consuming application. |
| `Provider` | `string` | `—` | The provider's id. |
| `Change` | `ProviderKeysChange` | `—` | Structured data supplied by the consuming application. |

### `ProviderKeysLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Connected` | `string` | `—` | The status of a key that passed its last test. |
| `Invalid` | `string` | `—` | The status of a key the provider rejected. |
| `NotSet` | `string` | `—` | The status of a row without a key. |
| `Testing` | `string` | `—` | The status while a stored key is tested again. |
| `NoKey` | `string` | `—` | The key line of a row without a key. |
| `KeyRemoved` | `string` | `—` | The key line after a removal, while Undo is on screen. |
| `NeverUsed` | `string` | `—` | The last-used line of a key that has never been used. |
| `LastUsed` | `Func<TimeSpan, string>` | `—` | The last-used line, from how long ago the key was used: "Used just now", "Used 5 min ago". |
| `Rejected` | `string` | `—` | The last-used line of an invalid key without an error of its own. |
| `AddKey` | `string` | `—` | The Add key button of an empty row. |
| `Undo` | `string` | `—` | The Undo button after a removal. |
| `Cancel` | `string` | `—` | The form's Cancel button. |
| `Save` | `string` | `—` | The form's Save button. |
| `InputLabel` | `Func<string, string>` | `—` | The form's input label, from the provider's name: "{provider} API key". |
| `FormHint` | `Func<string, string, string>` | `—` | The helper line before anything is typed, from the provider's name and prefix. |
| `WrongPrefix` | `Func<string, string, string>` | `—` | The format error of a key with the wrong start, from the provider's name and prefix. |
| `BadCharacters` | `string` | `—` | The format error of a key with characters keys never have. |
| `TooShort` | `string` | `—` | The format error of a key that is too short. |
| `LooksRight` | `string` | `—` | The helper line of a key whose format looks right. |
| `TestingConnection` | `string` | `—` | The helper line while a pasted key is tested. |

### `ProviderKeysSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `—` | How long a simulated test takes (700ms by default: under a second). |
| `RejectedError` | `string?` | `—` | The error a stored invalid key fails with when it has none of its own; null uses the card's unknown error. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderKeys.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
