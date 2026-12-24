---
title: "Provider keys"
summary: "A bring-your-own-key vault card for AI products: each provider displays its masked key, status, and last-used time, with timed reveal, copy, rotate, undoable removal, and an inline verification form."
---

<Demo name="Interactive BYOK vault with verification & countdown rings" />

## When to use

`ProviderKeys` is a bring-your-own-key (BYOK) settings card for AI applications. Each configured provider renders a row with its mark or monogram, masked secret (`sk-••••4f2a`), icon-plus-label health status, and relative last-used timestamp. Stored keys can be temporarily revealed for five seconds, copied, rotated, or removed with an inline undo window. Adding or rotating a key expands a spring-animated inline drawer that validates prefix, characters, and minimum length as you type, then verifies the key against your backend before saving.

- **Workspace or account settings** where users supply their own keys for OpenAI, Anthropic, Google, Groq, or custom inference gateways.
- **Onboarding steps** that collect an initial provider key and confirm live connectivity immediately.
- **Gateway administration views** showing which providers are connected, which keys were rejected, and when each was last used.
- **Credential rotation and safe removal** with a countdown undo window before deleting on the server.

## When not to use

- **Selecting which model handles a request**: use [Model picker](/arc/model-picker) or [Model card](/arc/model-card).
- **Issuing your own product's customer API keys** with scopes, permissions, and expiration dates: use [API keys](/arc/api-keys).
- **Tracking token spend or rate limits**: use [Usage meter](/arc/usage-meter).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and AI ops controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Provide your supported catalog in `Providers`, pass stored metadata in `Keys`, wire `TestKey` to verify keys on your server, and persist changes via `OnKeySaved` / `OnKeySavedDetail` and `OnKeyRemoved`. Without `TestKey` and with `Simulation` explicitly set to `null`, every test fails with `Labels.NoKeyTest` so no key appears connected unverified.

```xml
@using AwA.Arc.Special.Ai

<ProviderKeys Title="Provider API Keys"
              Description="Keys are encrypted at rest and verified before saving."
              Providers="@_providers"
              Keys="@_storedKeys"
              TestKey="@VerifyKeyAsync"
              OnKeySavedDetail="@(e => SaveProviderKey(e.Provider, e.Key, e.Mode))"
              OnKeyRemoved="@(provider => DeleteProviderKey(provider))" />
```

```csharp
var vault = new ProviderKeys
{
    Providers =
    [
        new ProviderKeyProvider("anthropic", "Anthropic", "sk-ant-api03-", 20),
        new ProviderKeyProvider("google", "Google AI", "", 16), // no documented prefix check
    ],
    Keys = await api.GetProviderKeysAsync(),
    TestKey = request => api.TestProviderKeyAsync(
        request.Provider,
        request.Key,
        request.CancellationToken),
    OnKeySavedDetail = e => api.SaveProviderKey(e.Provider, e.Key),
    OnKeyRemoved = provider => api.DeleteProviderKey(provider),
    OnKeyCopied = provider => audit.Log("provider_key.copied", provider),
};
```

### Anatomy

1. **Mark**: 24 × 24 provider SVG mark (`MarkSvg`) or `Monogram` inside a tinted rounded square.
2. **Name and key**: provider display name over the monospace masked secret (`sk-••••4f2a`), swapping to the full value while revealed.
3. **Status and last use**: `Connected`, `Invalid`, `Not set`, or `Testing` with an icon, over `"Used 2 min ago"`, `"Never used"`, or the rejection message. Clicking the status button retests the stored key.
4. **Actions**: timed reveal with countdown ring, copy with 1.5 s check morph, rotate, and remove (with inline draining Undo ring); empty rows show `Add key`.
5. **Inline form drawer**: key input with live prefix/character/length validation, `Cancel` and `Save` (spinning while verifying, then drawing a green checkmark and holding `"Connected"` for 650 ms before closing).

### Server-only keys (Last4 only)

Never send raw API secrets back to the browser or desktop client in production. Populate only `Last4` on each `ProviderKey` and leave `Value` `null`: the row renders the masked suffix cleanly, disables Reveal and Copy automatically, and keeps Rotate, Retest, and Remove fully functional.

<Demo name="Server-only keys (Last4 only)" />

### Loading skeleton shimmer

Set `IsLoading="true"` while fetching stored keys from your backend to preserve exact row geometry with an OKLab-interpolated shimmer pulse, closing any open drawer or active reveal cleanly.

<Demo name="Loading skeleton shimmer" />

### Simulation and localization

For offline previews, `Simulation` defaults to a built-in `ProviderKeysSimulation` (`700 ms` delay) that fails stored invalid keys again and connects new keys with a simulated announcement. Set `Simulation` explicitly to `null` in production when `TestKey` is required. Replace `Labels` with a custom `ProviderKeysLabels` instance to translate every status word, format helper, and screen-reader announcement.

### Composition and design tokens

`ProviderKeys` honors `Class` and `Rest` and renders its retained `DrawingSurface` layers with `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, and `--arc-surface`.

## Motion

All row crossfades, countdown rings, spring drawer height, icon swaps, and loading shimmers run on a single `UIClock` loop with zero per-frame DOM rebuilds:

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Status, key, last-used, and helper text | Crossfade in place (100 ms out / 160 ms in + 2 px rise) | Short crossfade, no rise | Instant swap |
| Inline form drawer open / close | 0.24 s bounce-free height spring + fade | Instant snap | Instant snap |
| Reveal & Undo countdown rings | Hairline rings drain linearly over `RevealDuration` / `UndoDuration` | Hidden rings (timers still enforce expiry) | Hidden rings |
| Eye icon & Copy → Check morph | Scale + fade transition (`160 ms`) and spring check | Fade only | Instant swap |
| Verification spinner | 270° arc turning at 0.8 s/turn + 650 ms green checkmark hold | Slower 1.6 s/turn | Static indicator |

## Accessibility and keyboard

- **Provider-specific naming**: every icon action button is named for its provider (such as `"Copy the Anthropic key"`), while status buttons read the state and rejection detail (`"OpenAI key: Invalid, 401 Unauthorized. Test again"`).
- **Focus management**: opening Add or Rotate focuses the key input; `Cancel` and `Escape` return focus to the button that opened the drawer; `Remove` moves focus to `Undo` and `Undo` restores focus to `Remove`.
- **Polite live announcements**: an `aria-live="polite"` region with `aria-atomic="true"` announces reveals, copies, verification results, removals, and undo actions.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through each row's status (retest), Reveal, Copy, Rotate, Remove, or Add key buttons. |
| `Enter` / `Space` | Activates the focused action button; inside the inline form, `Enter` validates, tests, and saves the key. |
| `Escape` | Closes the active inline Add/Rotate form and returns focus to the trigger button. |

## Responsive and performance notes

- **Responsive**: `ProviderKeys` measures its own width against `NarrowWidth` (`560 px`). At or above `560 px`, each row lays out in horizontal columns; below `560 px`, status aligns beside the provider name, the masked key takes its own line, last-used metadata shares a line with actions, and the form stacks inputs above `Cancel` and `Save`, holding cleanly down to `360 px`.
- **Performance**: zero per-frame DOM rebuilds (`BuildCount` stays constant across animations) and zero idle timers once countdowns, verification holds, and drawers settle.

## API reference

Public properties and callbacks on `ProviderKeys`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Description` | `string?` | `"Keys are encrypted at rest and verified before saving."` | Subtitle text under the heading; `null` or empty hides it. |
| `IsLoading` | `bool` | `false` | Displays placeholder skeleton bars with exact row geometry while keys load. |
| `Labels` | `ProviderKeysLabels` | `Default` | All visible copy, format messages, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `NarrowWidth` | `double` | `560` | Card width below which rows and form stack (default `560 px`). |
| `RevealDuration` | `TimeSpan` | `5s` | How long a revealed key stays visible before masking itself again. |
| `Simulation` | `ProviderKeysSimulation?` | `Default simulation` | Built-in simulated verifier when `TestKey` is `null`; set explicitly to `null` to fail with `Labels.NoKeyTest`. |
| `Title` | `string?` | `"Provider API Keys"` | Card heading; `null` or empty hides it. |
| `UndoDuration` | `TimeSpan` | `5s` | How long `Undo` stays available after removal before `OnKeyRemoved` is invoked. |
| `Keys` | `IReadOnlyList<ProviderKey>?` | `DefaultKeys` | Stored keys per provider (`Connected`, `Invalid`, `Unset`); omit `Value` to keep full keys server-only. |
| `Providers` | `IReadOnlyList<ProviderKeyProvider>?` | `DefaultProviders` | Ordered provider catalog with key prefix, minimum length, monogram, and optional SVG mark/color. |
| `Footer` | `string?` | `"Keys are encrypted at rest and only used for requests you make."` | Quiet encryption note under the list; `null` or empty hides it. |
| `OnKeyCopied` | `Action<string>?` | `null` | Invoked with the provider ID when a key is copied to the clipboard. |
| `OnKeyRemoved` | `Action<string>?` | `null` | Invoked when a removal's undo window closes (or immediately when `UndoDuration` is zero). |
| `OnKeySaved` | `Action<ProviderKey>?` | `null` | Invoked when a key is added, rotated, or retested and connected. |
| `OnKeySavedDetail` | `Action<ProviderKeySavedEventArgs>?` | `null` | Invoked when a new or rotated key passed verification with `Add`/`Rotate` mode detail. |
| `OnKeysChanged` | `Action<ProviderKeysChangedEventArgs>?` | `null` | Invoked on every change to the keys list (`Added`, `Rotated`, `Removed`, `Restored`, `Retested`). |
| `OnReady` | `Action<ProviderKeys>?` | `null` | Optional mount callback exposing the live component instance for inspection or imperative control. |
| `TestKey` | `Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>?` | `null` | Async server verification handler for Add, Rotate, and Retest actions. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring drawers, icon morphs, countdown rings, and loading shimmer. |
| `Reduced` | `1` | Reduced motion: quick crossfades without drawer springs or countdown rings. |
| `Off` | `2` | Motion disabled: drawers, states, and icons snap immediately. |

### `ProviderKey` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Provider ID matching `ProviderKeyProvider.Id`. |
| `Status` | `ProviderKeyStatus` | `—` | Current connection state (`Unset`, `Connected`, `Invalid`). |
| `Value` | `string?` | `—` | Full secret value when stored client-side; keep `null` for server-only keys. |
| `Last4` | `string?` | `—` | Last four characters displayed when `Value` is omitted. |
| `LastUsed` | `string?` | `—` | Preformatted relative usage text when `LastUsedAt` is `null`. |
| `Error` | `string?` | `—` | Rejection reason when `Status` is `Invalid` (such as `"401 Unauthorized"`). |
| `LastUsedAt` | `DateTimeOffset?` | `—` | Timestamp of the key's last request; `null` falls back to `LastUsed` or `"Never used"`. |
| `CheckedAt` | `DateTimeOffset?` | `—` | Timestamp when the key was last verified. |
| `DisplayLast4` | `string` | `—` | Resolved four-character suffix derived from `Last4` or `Value`. |

### `ProviderKeyProvider` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable provider identifier. |
| `Name` | `string` | `—` | Display name shown on the row and in input labels. |
| `KeyPrefix` | `string` | `—` | Expected key prefix validated while typing (empty disables prefix check). |
| `MinimumLength` | `int` | `—` | Minimum character count required before enabling Save. |
| `MarkSvg` | `string?` | `—` | Optional 24 × 24 SVG markup for the provider mark; `null` renders `Monogram`. |
| `Monogram` | `string?` | `—` | Optional short monogram when `MarkSvg` is `null`; defaults to first letter of `Name`. |
| `MarkColor` | `Color?` | `—` | Optional tint color for the mark square; `null` uses neutral foreground/surface tokens. |

### `ProviderKeySaveMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Add` | `0` | Row previously had no stored key. |
| `Rotate` | `1` | New key replaced an existing stored key. |

### `ProviderKeySavedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Provider ID whose key was saved. |
| `Key` | `string` | `—` | Pasted secret value that passed verification. |
| `Mode` | `ProviderKeySaveMode` | `—` | Whether the operation was `Add` or `Rotate`. |

### `ProviderKeyStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Unset` | `0` | No key stored: row reads `"Not set"` and offers `Add key`. |
| `Connected` | `1` | Stored key passed its latest verification check. |
| `Invalid` | `2` | Provider rejected the key; `Error` explains why. |

### `ProviderKeyTestRequest` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | Provider ID being verified. |
| `Key` | `string?` | `—` | Pasted key when adding/rotating, or `null` when retesting a server-stored key. |
| `CancellationToken` | `CancellationToken` | `—` | Cancelled automatically if the drawer closes or the component unmounts. |

### `ProviderKeyTestResult` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsOk` | `bool` | `—` | True when the provider accepted the key. |
| `Detail` | `string?` | `—` | Optional success detail (such as `"12 models available"`). |
| `Error` | `string?` | `—` | Rejection message when `IsOk` is `false` (such as `"401 Unauthorized"`). |

### `ProviderKeysChange` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Added` | `0` | A key was added to an unset row and passed verification. |
| `Rotated` | `1` | An existing key was replaced by a newly verified key. |
| `Removed` | `2` | A key was removed (Undo window active). |
| `Restored` | `3` | A removed key was restored via Undo. |
| `Retested` | `4` | A stored key was retested and its status updated. |

### `ProviderKeysChangedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Keys` | `IReadOnlyList<ProviderKey>` | `—` | Updated snapshot of stored provider keys. |
| `Provider` | `string` | `—` | Provider ID affected by the change. |
| `Change` | `ProviderKeysChange` | `—` | Kind of mutation applied to the keys list. |

### `ProviderKeysLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Connected` | `string` | `—` | Status label for a verified key. |
| `Invalid` | `string` | `—` | Status label for a rejected key. |
| `NotSet` | `string` | `—` | Status label for a provider with no key. |
| `Testing` | `string` | `—` | Status label while a stored key is being retested. |
| `NoKey` | `string` | `—` | Key line shown on an unset row. |
| `KeyRemoved` | `string` | `—` | Key line shown during the post-removal Undo window. |
| `NeverUsed` | `string` | `—` | Usage metadata for a key with no usage timestamp. |
| `LastUsed` | `Func<TimeSpan, string>` | `—` | Formatter for relative usage age (`"Used 5 min ago"`). |
| `Rejected` | `string` | `—` | Fallback error metadata for an invalid key without a custom `Error`. |
| `AddKey` | `string` | `—` | Button label on an unset row. |
| `Undo` | `string` | `—` | Undo button label shown after removing a key. |
| `Cancel` | `string` | `—` | Inline form Cancel button label. |
| `Save` | `string` | `—` | Inline form Save button label. |
| `InputLabel` | `Func<string, string>` | `—` | Accessible input label formatter (`"{provider} API key"`). |
| `FormHint` | `Func<string, string, string>` | `—` | Helper line shown before typing (`provider`, `prefix`). |
| `WrongPrefix` | `Func<string, string, string>` | `—` | Validation error when input lacks `KeyPrefix`. |
| `BadCharacters` | `string` | `—` | Validation error for disallowed characters. |
| `TooShort` | `string` | `—` | Validation error when input is shorter than `MinimumLength`. |
| `LooksRight` | `string` | `—` | Helper text when client-side format checks pass. |
| `TestingConnection` | `string` | `—` | Helper text while async verification is in flight. |

### `ProviderKeysSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `—` | Simulated verification latency (default `700 ms`). |
| `RejectedError` | `string?` | `—` | Error message returned when retesting an invalid stored key without its own `Error`. |

## Related

- [API keys](/arc/api-keys): Management table for issuing and revoking your own product's API keys.
- [Model picker](/arc/model-picker): Compact selector for choosing an inference model per request.
- [Usage meter](/arc/usage-meter): Token spend and quota progress readout.
- [Copy button](/arc/copy-button): One-click clipboard button with confirmation state.
- [Provider status](/arc/provider-status): Live health, latency, and uptime monitoring for upstream AI providers.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderKeys.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
