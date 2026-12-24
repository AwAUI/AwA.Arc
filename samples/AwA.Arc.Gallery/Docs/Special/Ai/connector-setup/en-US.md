---
title: "Connector setup"
summary: "OAuth/API data connector configuration card."
---

<Demo name="Interactive Playground" />

## When to use

`ConnectorSetup` — OAuth/API data connector configuration card.

- Use when you need OAuth/API data connector configuration card.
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

### Scripted AutoPlay Simulation

Watches Atlas connect Chat, hit "Needs admin approval" on CRM, and automatically retry CRM to completion. Any pointer or keyboard interaction stops AutoPlay immediately.

<Demo name="Scripted AutoPlay Simulation" />

### ConnectorMark Tiles

Neutral Lucide glyphs inside quiet 36 px rounded tiles (10 px radius, 1 px hairline border) — plus custom SVG glyphs and uppercase monogram fallback.

<Demo name="ConnectorMark Tiles" />

## Anatomy and states

Use ConnectorSetup when letting users authorize external workspace tools for an AI assistant. Write scopes as plain-language capabilities rather than raw OAuth strings, and pair with ConnectorMark in adjacent settings views.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- A "Connect your tools" card for an AI assistant engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: 60 px fixed-height rows with 36 px ConnectorMark tiles, single-line retained status surfaces (crossfade 100 ms out / 160 ms in + 2 px rise, inline spinner, right-aligned tabular rolling sync counter in reserved width, or Danger `CircleAlert` error), and 2 px bottom progress hairlines.
- Multi-step OAuth connect flow (`Redirecting → Authorizing → Syncing → Connected`) via custom ConnectHandler or deterministic UIClock-driven simulation, with Cancel, Retry on failure, spring-expanding scope details drawer, and two-step inline Disconnect confirmation (focusing Cancel first; Escape cancels).
- Zero-DOM-rebuild search filtering across name, description, account, and keywords, optional scripted Simulation auto-play that halts on first interaction, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Multi-step OAuth connect flow (`Redirecting → Authorizing → Syncing → Connected`) via custom ConnectHandler or deterministic UIClock-driven simulation, with Cancel, Retry on failure, spring-expanding scope details drawer, and two-step inline Disconnect confirmation (focusing Cancel first; Escape cancels).
- **Semantic roles**: `group`, `list`, `status`.
- **ARIA attributes**: `aria-label`, `aria-live`, `aria-posinset`, `aria-setsize`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Performance**: A "Connect your tools" card for an AI assistant engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: 60 px fixed-height rows with 36 px ConnectorMark tiles, single-line retained status surfaces (crossfade 100 ms out / 160 ms in + 2 px rise, inline spinner, right-aligned tabular rolling sync counter in reserved width, or Danger `CircleAlert` error), and 2 px bottom progress hairlines.

## API reference

Public properties and callbacks on `ConnectorSetup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `null` | Assistant name interpolated into description, scopes heading, disconnect question, and privacy footer. |
| `AutoPlay` | `bool?` | `null` | Plays Simulation.Steps once mounted; halts on first pointer or keyboard interaction. |
| `Description` | `string?` | `null` | The line under the heading; built from EffectiveAssistantName when null. |
| `IsFooterVisible` | `bool` | `true` | Shows the footer with lock glyph. |
| `IsSearchable` | `bool` | `true` | Shows the search field. |
| `Labels` | `ConnectorSetupLabels` | `Default` | Full localization table for headings, buttons, phase text, count formatting, and polite announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `SearchPlaceholder` | `string?` | `null` | The search field's placeholder; "Search apps" when null. |
| `SearchText` | `string?` | `""` | Current search filter text (matches name, description, account, and keywords). |
| `Simulation` | `ConnectorSetupSimulation?` | `Atlas default` | Showcase apps, pre-connected ids, and scripted AutoPlay steps. Set explicitly to null for empty list. |
| `Title` | `string?` | `null` | The card's heading; Title ("Connect your tools") when null. |
| `ConnectedIds` | `IReadOnlyList<string>?` | `null` | Initially connected app ids; updated as connections complete or revoke. |
| `Connectors` | `IReadOnlyList<ConnectorApp>?` | `Simulation apps` | Apps to display in order; when null, falls back to Simulation.Apps. |
| `Footer` | `object?` | `null` | Optional custom footer (string or Node); a short privacy note when null. |
| `ConnectHandler` | `ConnectorSetupConnectHandler?` | `null (simulated)` | Custom async OAuth handler reporting Authorizing / Syncing steps via ConnectorConnectContext. |
| `DisconnectHandler` | `ConnectorSetupDisconnectHandler?` | `null (simulated)` | Custom async revoke handler invoked after the inline confirmation. |
| `OnAppConnected` | `Action<ConnectorApp, ConnectorConnectResult>?` | `null` | Invoked when an app finishes connecting with its full ConnectorConnectResult. |
| `OnConnected` | `Action<ConnectorApp>?` | `null` | Invoked when an app finishes connecting (backward compatible callback). |
| `OnConnectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked with the updated list of connected ids after connect or disconnect finishes. |
| `OnDisconnected` | `Action<ConnectorApp>?` | `null` | Invoked when an app is disconnected. |
| `OnReady` | `Action<ConnectorSetup>?` | `null` | Invoked once mounted with this component instance (useful for imperative control & tests). |
| `OnSearchTextChanged` | `Action<string>?` | `null` | Invoked when the user types in the search field. |
| `Class` | `string?` | `null` | Optional extra CSS classes on the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ConnectorApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Description` | `string` | `—` | Human-readable descriptive text. |
| `Kind` | `ConnectorMarkKind` | `—` | Structured data supplied by the consuming application. |
| `Account` | `string?` | `—` | The account or workspace that granted access. |
| `Scopes` | `IReadOnlyList<string>?` | `—` | The granted scopes in plain language; the app's own list when null. |
| `Glyph` | `SvgDocument?` | `—` | Custom 24 × 24 stroked glyph that takes the place of the built-in Kind glyph. |
| `Host` | `string?` | `—` | The host the sign-in opens on ("Opening chat.example.com…"); Name when not set. |
| `SyncCount` | `long?` | `—` | How many items the first sync reads, when known (reserves the count's width while rolling). |
| `SyncNoun` | `string?` | `—` | What the sync counts, plural ("messages", "files", "repositories"). |
| `Keywords` | `IReadOnlyList<string>?` | `—` | Extra search keywords matched by the filter field. |

### `ConnectorConnectResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Account` | `string?` | `—` | The account or workspace that granted access. |
| `Scopes` | `IReadOnlyList<string>?` | `—` | The granted scopes in plain language; the app's own list when null. |
| `Synced` | `long?` | `—` | How many items the first sync read. |

### `ConnectorMarkKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No built-in glyph: the mark shows Glyph, or the first letter of the name. |
| `Chat` | `1` | Team chat (a speech bubble). |
| `Code` | `2` | A code host (a branch). |
| `Docs` | `3` | Documents and wikis (a page). |
| `Drive` | `4` | A file drive (a folder). |
| `Issues` | `5` | An issue tracker (a dotted circle). |
| `Calendar` | `6` | A calendar. |
| `Mail` | `7` | Email (an envelope). |
| `Crm` | `8` | A CRM (people). |
| `Database` | `9` | A database. |
| `Analytics` | `10` | Analytics (a bar chart). |
| `Cloud` | `11` | Cloud infrastructure / deployments (a cloud). |

### `ConnectorSetupLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The card's heading when Title is not set. |
| `Description` | `Func<string, string>` | `—` | The line under the heading when Description is not set, from the assistant's name. |
| `SearchPlaceholder` | `string` | `—` | The search field's placeholder when SearchPlaceholder is not set. |
| `NoMatches` | `Func<string, string>` | `—` | The line shown when the search matches nothing, from the query. |
| `Footer` | `Func<string, string>` | `—` | The footer note when Footer is not set, from the assistant's name. |
| `Connect` | `string` | `—` | The Connect button. |
| `Cancel` | `string` | `—` | The Cancel button while an app connects, and in the disconnect confirmation. |
| `Retry` | `string` | `—` | The Retry button of a failed connect. |
| `Connected` | `string` | `—` | The button of a connected app (it opens the access details). |
| `Redirecting` | `Func<string, string>` | `—` | The first step's status, from the host or the app's name: "Opening chat.example.com…". |
| `Authorizing` | `Func<string, string>` | `—` | The second step's status, from the app's name. |
| `Syncing` | `string` | `—` | The word before the rolling count while the first sync runs ("Syncing 1,240 messages"). |
| `DefaultNoun` | `string` | `—` | What the sync counts when the app names nothing. |
| `Synced` | `Func<string, string, string>` | `—` | The status of a connected app with a sync count, from the formatted count and its noun: "2,480 messages synced". |
| `ConnectedStatus` | `string` | `—` | The status of a connected app with neither an account nor a count. |
| `ConnectFailed` | `string` | `—` | The reason shown when a connect fails without a message. |
| `ScopesHeading` | `Func<string, string>` | `—` | The heading over the scopes, from the assistant's name ("Your assistant can" without one). |
| `NoScopes` | `string` | `—` | The line shown when an app granted no scopes. |
| `Disconnect` | `string` | `—` | The Disconnect button in the details. |
| `ConfirmDisconnect` | `Func<string, string, string>` | `—` | The confirmation's question, from the app's name and the assistant's: "Disconnect Chat? Your assistant loses access.". |

### `ConnectorSetupSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `—` | The assistant's name in the texts (the card's own AssistantName wins). |
| `Apps` | `IReadOnlyList<ConnectorApp>?` | `—` | The apps, in order. |
| `Connected` | `IReadOnlyList<string>?` | `—` | The ids connected when the card first shows (the card's own ConnectedIds wins). |
| `Steps` | `IList<ConnectorSetupSimulationStep>?` | `—` | The scripted run, in order: each step waits its pause, then connects its app if it is idle or failed. |

### `ConnectorSetupSimulationStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AppId` | `string` | `—` | The Id it connects; a step whose app is connecting or connected is skipped. |
| `Pause` | `TimeSpan` | `—` | The wait before the step. |
| `Failure` | `string?` | `—` | The reason this attempt fails after approval ("Needs admin approval"), or null to succeed. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ConnectorSetup.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
