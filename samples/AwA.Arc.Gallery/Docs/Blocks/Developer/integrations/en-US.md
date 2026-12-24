---
title: "Integrations"
summary: "A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect."
---

<Demo name="Integrations" />

## When to use

`Integrations` is the workspace settings directory where teams link external services. Each integration renders as a card with its icon, name, category label, one-line description, and a status action button (`Connect`, `Connected`, or `Retry`), paired with an inspector panel for sync frequency, granted scopes, and hold-to-disconnect confirmation:

- **Workspace add-on directories.** Let users filter integrations across categories (`All`, `Developer`, `Messaging`, `Billing`, `Productivity`, `Monitoring`, `Data`) with live counts or narrow results via the header `SearchField`.
- **Per-app permission and schedule inspection.** Selecting any card opens its configuration inspector on the right (or below on smaller screens) showing granted OAuth scopes (`repo:status`, `pull_requests:read`, `invoices:read`), connection health, and a `Sync frequency` `Select`.
- **Safe disconnection.** Connected apps expose a `HoldToConfirm` (`Hold to disconnect`) action in the inspector so teams do not accidentally break production syncs.

## When not to use

- **Hundreds of marketplace listings.** All cards render in the grid without virtualization; for a large catalog, use a paged [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Single-service connection toggle.** If your settings page links only one service, a dedicated [Card](/arc/card) with a [Switch](/arc/switch) or [Button](/arc/button) is clearer than a directory.
- **Multi-step connector configuration.** When an integration requires API keys, endpoint URLs, and multi-field mapping, link to [Connector setup](/arc/connector-setup) or [Settings page](/arc/settings-page).

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and App block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl p-6">
    <Integrations Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class WorkspaceIntegrationsPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new Integrations
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and responsive layout

- **Header bar**: Shows the `Layers3` icon, `"Integrations"`, a live connected-app count subtitle, and a `SearchField` (`Search apps...`) that matches against app name, category, and description.
- **Category filter strip**: Renders counted pill buttons (`All`, `Developer`, `Messaging`, `Billing`, `Productivity`, `Monitoring`, `Data`) whose counts dynamically reflect the active search query.
- **App card grid & inspector**: Uses a 5-column responsive split (`grid-cols-1 lg:grid-cols-5`) placing the 2-column integration cards (`lg:col-span-3`) beside the configuration inspector (`lg:col-span-2`).
- **Inspector panel**: Displays the selected `IntegrationApp`'s status `Badge` (`Connected`, `Sync error`, or `Not connected`), description, `Sync frequency` `Select` (`Real-time`, `Every 1m`, `Every 5m`, `Every 15m`, `Hourly`), granted scope badges, and either a `Connect` / `Reconnect` button or a `HoldToConfirm` disconnect trigger.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Category pill selection, `HoldToConfirm` fill progress, and inspector updates follow `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** minimizes movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Connection states pair clear text labels (`Connect`, `Connected`, `Retry`, `Sync error`) and status dots with semantic variants rather than relying on color alone.
- Connecting, disconnecting, or changing sync frequency updates a polite `BlockAnnouncer` live region (`Connected ...`, `Disconnected ...`, `... sync set to ...`).
- Keyboard users can **Tab** across the `SearchField`, category pills, card action buttons, inspector `Sync frequency` `Select`, and `HoldToConfirm` trigger, activating controls with **Enter** or **Space**.

## API reference

Public properties on `Integrations`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `Integrations.IntegrationStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Disconnected` | `0` | Integration is available to link and shows a `Connect` action. |
| `Connected` | `1` | Integration is actively linked and exposes `Hold to disconnect`. |
| `Error` | `2` | Integration encountered a sync failure and offers `Retry` / `Reconnect`. |

### `Integrations.IntegrationApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the integration entry. |
| `Name` | `string` | `—` | Display name of the external service. |
| `Category` | `string` | `—` | Category label used for pill filtering and card metadata. |
| `Description` | `string` | `—` | One-line summary of what the integration syncs or enables. |
| `Status` | `IntegrationStatus` | `—` | Current connection state of the integration. |
| `SyncFrequency` | `string` | `—` | Active synchronization cadence key (`Real-time`, `Every 15m`, `Hourly`, etc.). |
| `Permissions` | `string[]` | `—` | List of granted permission scope identifiers rendered in the inspector. |
| `Icon` | `SvgDocument` | `—` | Vector icon displayed in the card badge and inspector header. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.
- [Code review](/arc/code-review): A pull request review in one card: file tabs that track what you have viewed, a syntax-colored diff where any line takes a comment, conversations that fold to one line once resolved, suggestions applied straight into the diff, and an Approve button that turns into Approved.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/Integrations.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
