---
title: "Connector setup"
summary: "An inline OAuth and API data connector card for AI assistants: authorize apps with Redirecting → Authorizing → Syncing → Connected progress hairlines, inspect granted scopes, and revoke access with inline confirmation."
---

<Demo name="Interactive Playground" />

## When to use

`ConnectorSetup` lets users connect external workspace tools to an AI assistant without leaving the settings or onboarding page. Each app renders in a fixed 60 px row with a neutral `ConnectorMark` tile, its name, a live status line, and an action button (`Connect`, `Cancel`, `Retry`, or `Connected`). Clicking `Connect` drives the multi-step handshake inline—opening sign-in, waiting for approval, and rolling a tabular first-sync counter above a 2 px progress hairline—while connected rows expand on a spring to reveal plain-language scopes and a two-step inline `Disconnect` confirmation.

- **AI assistant tool settings**: Let users search workspace integrations, inspect active accounts and sync counts, and manage OAuth grants.
- **First-run onboarding checklists**: Walk users through connecting Chat, Code Host, Docs, or CRM apps inline without modal clutter.
- **Scope auditing and revocation**: Display exactly what capabilities the assistant holds (`"Read and search messages"`) and let users disconnect safely.

## When not to use

- **Large browsable integration marketplaces**: Use [Integrations](/arc/integrations) when users browse dozens of apps by category in a directory grid.
- **Per-call runtime approvals**: Use [Tool call](/arc/tool-call) or [Dialog](/arc/dialog) when approving a single action an agent wants to take right now.
- **Standalone destructive button confirmation**: Use [Confirm morph](/arc/confirm-morph) for an isolated inline confirmation control outside a connector list.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

In `.awaui` markup, mount `<ConnectorSetup>` with assistant naming, search visibility, and footer options:

```xml
@using AwA.Arc.Special.Ai

<ConnectorSetup
    AssistantName="Atlas"
    IsSearchable="true"
    IsFooterVisible="true"
    AutoPlay="false" />
```

In C#, supply `Connectors`, initial `ConnectedIds`, and wire `ConnectHandler` and `DisconnectHandler` (calling `ReportAuthorizing()` and `ReportSyncing(synced, total)` on `ConnectorConnectContext` while honouring `CancellationToken`):

```csharp
var setup = new ConnectorSetup
{
    AssistantName = "Atlas",
    Connectors = apps,
    ConnectedIds = savedConnectedIds,
    ConnectHandler = async (app, ctx) =>
    {
        var grant = await oauthClient.OpenGrantAsync(app.Id, ctx.CancellationToken);
        ctx.ReportAuthorizing();
        var approved = await grant.WaitForApprovalAsync(ctx.CancellationToken);
        long synced = await syncService.RunInitialSyncAsync(
            app.Id,
            approved,
            count => ctx.ReportSyncing(count, app.SyncCount),
            ctx.CancellationToken);
        return new ConnectorConnectResult(approved.Account, approved.Scopes, synced);
    },
    DisconnectHandler = (app, ct) => oauthClient.RevokeAsync(app.Id, ct),
    OnConnectedIdsChanged = ids => SaveConnectedApps(ids),
};
```

Throw an exception with a concise human message (`"Needs admin approval"`) from `ConnectHandler` to display a danger alert status with `Retry`. When `Connectors` and `ConnectHandler` are unset, `ConnectorSetup` runs its built-in `Simulation` (`Atlas` default workspace).

### Anatomy

1. **Header & search bar**: Card `Title` (`"Connect your tools"`), `Description` naming `EffectiveAssistantName`, and a zero-DOM-rebuild search filter (`IsSearchable`) matching app name, description, account, and `Keywords`.
2. **60 px connector rows**: `36 px` `ConnectorMark` tile, app name, crossfading status line (`Idle` description, `Redirecting`, `Authorizing`, rolling `Syncing` count, `Connected` account/sync summary, `Failed` alert, or `Disconnecting`), and a 32 px action pill (`Connect`, `Cancel`, `Retry`, `Connected`).
3. **2 px progress hairline**: Tracks step transitions (`240 ms` ease) and linear sync progress along the row bottom before fading out cleanly upon completion.
4. **Access details & inline Disconnect**: Spring-animated drawer listing plain-language `Scopes` (`"Atlas can"`) and a two-step inline `Disconnect` confirmation that focuses `Cancel` first.
5. **Privacy footer (`IsFooterVisible`)**: Lock glyph and privacy note (`Footer`), defaulting to assistant-aware wording.

### Scripted AutoPlay Simulation

<Demo name="Scripted AutoPlay Simulation" />

Provide a `ConnectorSetupSimulation` with `Steps` (`ConnectorSetupSimulationStep`) and `AutoPlay="true"` to watch Atlas connect `Chat`, encounter `"Needs admin approval"` on `CRM`, and automatically retry `CRM` to completion. Any pointer click or key press inside the card halts `AutoPlay` immediately. Imperative helpers `StartConnect(id)`, `CancelConnect(id)`, `SetAccessOpen(id, open)`, `IsAccessOpen(id)`, `Disconnect(id)`, `StopAutoPlay()`, and `CurrentConnectedIds()` are available directly on `ConnectorSetup`.

### ConnectorMark Tiles

<Demo name="ConnectorMark Tiles" />

`ConnectorMark` renders neutral Lucide glyphs inside quiet 36 px rounded tiles (`10 px` radius, `1 px` hairline border) for every `ConnectorMarkKind` (`Chat`, `Code`, `Docs`, `Drive`, `Issues`, `Calendar`, `Mail`, `Crm`, `Database`, `Analytics`, `Cloud`)—or any custom 24×24 `Glyph`, falling back to an uppercase monogram when `Kind == ConnectorMarkKind.None` and `Glyph == null`.

### Composition and shell properties

`ConnectorSetup` supports standard AwAUI composition hooks: `Class` merges utility classes onto the root container, `Rest` forwards unmatched attributes, and `Ref` exposes the mounted `Element`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Status & action crossfades**: Within each fixed 60 px row, status lines and action buttons crossfade in place (`100 ms` out / `160 ms` in + 2 px rise) so adjacent rows never shift.
- **Hairline & rolling sync counter**: Step progress eases over `240 ms`; during `Syncing`, the 2 px bottom hairline tracks the count linearly while tabular numerals roll in reserved width.
- **Spring access drawer**: Expanding or collapsing granted scopes animates on a bounce-free `0.24 s` spring paired with a spring-rotated chevron.
- **Theme & clock compliance**: Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) and `MotionLevelOverride`, driven through AwAUI's `UIClock`.

## Accessibility and keyboard

- **Structured list semantics**: Exposes a labelled `group` heading and a `list` where each visible connector reports `aria-posinset` and `aria-setsize` across filtered search results.
- **Safe disconnect focus**: Clicking `Disconnect` opens an inline confirmation and moves focus to `Cancel` first so destructive revocation requires deliberate user action; pressing `Escape` cancels safely.
- **Polite live announcements**: Connection steps, sync completion counts, failures with reasons, cancellations, and disconnections announce via `aria-live="polite"` (appending simulated context when `ConnectHandler` is unset).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across the search input, each row's `Connect`/`Cancel`/`Retry`/`Connected` button, and open scope/disconnect controls. |
| `Enter` / `Space` | Starts or cancels connection, retries a failed connect, toggles connected access details, or confirms/cancels disconnect. |
| `Escape` | Clears the search filter when focused in search, or dismisses the inline Disconnect confirmation. |

## API reference

Public properties and callbacks on `ConnectorSetup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `null` | Assistant name interpolated into description, scopes heading, disconnect prompt, and footer. |
| `AutoPlay` | `bool?` | `null` | Plays `Simulation.Steps` once mounted; halts permanently on first pointer or keyboard interaction. |
| `Description` | `string?` | `null` | Subtitle beneath `Title`; generated from `EffectiveAssistantName` when `null`. |
| `IsFooterVisible` | `bool` | `true` | Shows the privacy footer with lock glyph. |
| `IsSearchable` | `bool` | `true` | Shows the live search input above the connector list. |
| `Labels` | `ConnectorSetupLabels` | `Default` | Localization table for headings, buttons, connection phases, count formatting, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance `Full` / `Reduced` / `Off` motion override. |
| `SearchPlaceholder` | `string?` | `null` | Custom search input placeholder (`"Search apps"` when `null`). |
| `SearchText` | `string?` | `""` | Current search filter string matching name, description, account, and `Keywords`. |
| `Simulation` | `ConnectorSetupSimulation?` | `Atlas default` | Showcase apps, initial connected IDs, and scripted AutoPlay steps; set `null` for an empty list. |
| `Title` | `string?` | `null` | Card heading (`"Connect your tools"` when `null`). |
| `ConnectedIds` | `IReadOnlyList<string>?` | `null` | Initially connected app IDs; kept updated as apps connect or disconnect. |
| `Connectors` | `IReadOnlyList<ConnectorApp>?` | `Simulation apps` | Ordered list of apps to render; falls back to `Simulation.Apps` when `null`. |
| `Footer` | `object?` | `null` | Optional custom footer (`string` or `Node`); defaults to a short privacy note. |
| `ConnectHandler` | `ConnectorSetupConnectHandler?` | `null` | Custom async OAuth handler reporting `Authorizing` and `Syncing` progress via `ConnectorConnectContext`. |
| `DisconnectHandler` | `ConnectorSetupDisconnectHandler?` | `null` | Custom async revocation handler invoked after inline Disconnect confirmation. |
| `OnAppConnected` | `Action<ConnectorApp, ConnectorConnectResult>?` | `null` | Raised when an app finishes connecting with its full `ConnectorConnectResult`. |
| `OnConnected` | `Action<ConnectorApp>?` | `null` | Shorthand callback raised when an app finishes connecting. |
| `OnConnectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | Raised with the updated connected ID list after connect or disconnect finishes. |
| `OnDisconnected` | `Action<ConnectorApp>?` | `null` | Raised when an app is disconnected. |
| `OnReady` | `Action<ConnectorSetup>?` | `null` | Raised once on mount with the mounted `ConnectorSetup` instance. |
| `OnSearchTextChanged` | `Action<string>?` | `null` | Raised when the user types in the search field. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full crossfades, 240 ms progress hairlines, rolling sync numbers, and 0.24 s spring drawers. |
| `Reduced` | `1` | Reduced motion: instant drawer snaps and count updates with brief crossfades. |
| `Off` | `2` | Instant state transitions with no animations or active timers. |

### `ConnectorApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique connector identifier tracked in `ConnectedIds`. |
| `Name` | `string` | `—` | Display name shown in the row and used for monogram fallback. |
| `Description` | `string` | `—` | One-line summary shown while the connector is `Idle`. |
| `Kind` | `ConnectorMarkKind` | `None` | Built-in neutral Lucide tile category (`Chat`, `Code`, `Docs`, etc.). |
| `Account` | `string?` | `null` | Connected account or workspace label shown once connected. |
| `Scopes` | `IReadOnlyList<string>?` | `null` | Plain-language permissions displayed inside the expanded access drawer. |
| `Glyph` | `SvgDocument?` | `null` | Optional custom 24×24 stroked SVG icon overriding `Kind`. |
| `Host` | `string?` | `null` | Sign-in host displayed during `Redirecting` (`"Opening chat.example.com…"`). |
| `SyncCount` | `long?` | `null` | Expected initial sync item count used to reserve rolling counter width. |
| `SyncNoun` | `string?` | `null` | Plural unit noun appended to sync counts (`"messages"`, `"files"`, `"repositories"`). |
| `Keywords` | `IReadOnlyList<string>?` | `null` | Additional search terms matched by `SearchText`. |

### `ConnectorConnectResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Account` | `string?` | `null` | Account or workspace name that granted access. |
| `Scopes` | `IReadOnlyList<string>?` | `null` | Granted plain-language scopes overriding `ConnectorApp.Scopes`. |
| `Synced` | `long?` | `null` | Total items synced during initial connection. |

### `ConnectorMarkKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No built-in icon: renders `Glyph`, or an uppercase monogram of `Name`. |
| `Chat` | `1` | Team messaging icon (speech bubble). |
| `Code` | `2` | Source repository host icon (git branch). |
| `Docs` | `3` | Documents and wiki icon (page). |
| `Drive` | `4` | Cloud file drive icon (folder). |
| `Issues` | `5` | Issue tracker icon (dotted circle). |
| `Calendar` | `6` | Calendar and scheduling icon. |
| `Mail` | `7` | Email inbox icon (envelope). |
| `Crm` | `8` | Customer relationship management icon (users). |
| `Database` | `9` | Database connection icon (cylinder). |
| `Analytics` | `10` | Analytics and metrics icon (bar chart). |
| `Cloud` | `11` | Cloud infrastructure and deployments icon. |

### `ConnectorSetupLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Connect your tools"` | Default card heading when `Title` is `null`. |
| `Description` | `Func<string, string>` | `—` | Subtitle formatter receiving assistant name when `Description` is `null`. |
| `SearchPlaceholder` | `string` | `"Search apps"` | Default search input placeholder when `SearchPlaceholder` is `null`. |
| `NoMatches` | `Func<string, string>` | `—` | Empty search result message formatter receiving the query string. |
| `Footer` | `Func<string, string>` | `—` | Privacy footer formatter receiving assistant name when `Footer` is `null`. |
| `Connect` | `string` | `"Connect"` | Idle row action button label. |
| `Cancel` | `string` | `"Cancel"` | Action button label while connecting and inside Disconnect confirmation. |
| `Retry` | `string` | `"Retry"` | Action button label after a failed connection attempt. |
| `Connected` | `string` | `"Connected"` | Toggle button label on a connected row opening access details. |
| `Redirecting` | `Func<string, string>` | `—` | Redirecting step formatter receiving `Host` or `Name` (`"Opening chat.example.com…"`). |
| `Authorizing` | `Func<string, string>` | `—` | Authorizing step formatter receiving app `Name`. |
| `Syncing` | `string` | `"Syncing"` | Prefix word before the rolling sync count (`"Syncing 1,240 messages"`). |
| `DefaultNoun` | `string` | `"items"` | Fallback plural noun when `SyncNoun` is unset. |
| `Synced` | `Func<string, string, string>` | `—` | Connected status formatter receiving formatted count and noun (`"2,480 messages synced"`). |
| `ConnectedStatus` | `string` | `"Connected"` | Connected status fallback when neither account nor sync count is present. |
| `ConnectFailed` | `string` | `"Couldn't connect"` | Fallback error text when `ConnectHandler` fails without a message. |
| `ScopesHeading` | `Func<string, string>` | `—` | Scopes drawer heading formatter (`"Atlas can"`). |
| `NoScopes` | `string` | `"No scopes reported"` | Message displayed when a connected app has zero scopes. |
| `Disconnect` | `string` | `"Disconnect"` | Button label inside access details to initiate revocation. |
| `ConfirmDisconnect` | `Func<string, string, string>` | `—` | Inline confirmation prompt formatter (`"Disconnect Chat? Atlas loses access."`). |

### `ConnectorSetupSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `null` | Simulated assistant name when `ConnectorSetup.AssistantName` is unset. |
| `Apps` | `IReadOnlyList<ConnectorApp>?` | `null` | Ordered simulated apps displayed when `Connectors` is `null`. |
| `Connected` | `IReadOnlyList<string>?` | `null` | App IDs initially marked connected when `ConnectedIds` is `null`. |
| `Steps` | `IList<ConnectorSetupSimulationStep>?` | `null` | Scripted connection steps executed sequentially during `AutoPlay`. |

### `ConnectorSetupSimulationStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `AppId` | `string` | `—` | Target connector ID to connect (skipped if already connecting or connected). |
| `Pause` | `TimeSpan` | `—` | Delay before starting this connection step. |
| `Failure` | `string?` | `null` | Optional simulated error message after authorization (`"Needs admin approval"`). |

## Related

- [Integrations](/arc/integrations): Browsable directory grid for dozens of integrations by category.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments, approval, and result card.
- [Agent status](/arc/agent-status): Compact live agent activity pill.
- [Confirm morph](/arc/confirm-morph): Standalone morphing destructive action confirmation button.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ConnectorSetup.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
