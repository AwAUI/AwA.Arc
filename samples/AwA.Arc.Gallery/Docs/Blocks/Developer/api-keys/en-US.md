---
title: "API keys"
summary: "API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key."
---

<Demo name="API keys" />

## When to use

`ApiKeys` is the keys page of an API product's developer settings. A header explains what the keys are for and counts active tokens, while each key appears as a row with its name, scope badge, prefix mask, and last-used timestamp. Creating and revoking happen in place so developers never leave the list:

- **Creating a key.** Clicking **Create key** unfolds an inline creation panel with a key name input and scope selector (`Full access`, `Read-only`, `Deployments`). Submitting inserts the new entry at the top of the list and reveals the full secret once inside a warning banner with a `CopyButton`.
- **Checking a key.** Clicking the row's chevron opens three usage tiles in place: 24-hour request volume, error rate percentage, and creation date.
- **Revoking a key.** Each row ends with a `HoldToConfirm` revoke button so destructive removal requires deliberate hold confirmation rather than an accidental click, followed by a `BlockAnnouncer` update.

## When not to use

- **Secrets people need to read again.** `ApiKeys` reveals a newly generated secret once and drops it when dismissed. For readable or toggleable configuration values across environments, use [Env variables](/arc/env-variables).
- **Hundreds of keys with server-side search and paging.** Rows render directly in the block without virtualization; for large token inventories, build a paged [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Single-value copy interactions.** If you only need to copy an existing token or identifier inline, use [Copy button](/arc/copy-button).
- **Read-only credential listings.** When users cannot create or revoke tokens here, a simpler [Card](/arc/card) or [Table](/arc/table) avoids unnecessary form and hold controls.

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

<div class="mx-auto max-w-4xl p-6">
    <ApiKeys Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class DeveloperSettingsPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new ApiKeys
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and interactive flow

- **Header bar**: Displays the `Key` icon, `"API keys"` title, live active-token count subtitle, and the `"Create key"` / `"Close"` toggle button.
- **Inline create panel**: Opens directly under the header with a `Key name` `Input`, a `Scope` `Select` (`read-write` / `Full access`, `read-only` / `Read-only`, `deploy` / `Deployments`), `Cancel`, and `Generate secret`.
- **One-time secret banner**: Rendered in a warning-tinted strip with `TriangleAlert`, the full generated secret in monospace, a `CopyButton` (`Copy secret` -> `Copied`), and a `Dismiss` button that clears the secret from component state.
- **Key rows & details**: Each `ApiKeyEntry` renders an expand/collapse chevron button, key name, scope `Badge`, masked prefix (`arc_live_94f2•••••••• · Last used 2m ago`), and a `HoldToConfirm` (`Hold to revoke` -> `Revoking...` -> `Revoked`) danger trigger. Expanding a row reveals a 3-column KPI grid (`Requests (24h)`, `Error rate`, `Created`).
- **Empty state**: When all keys are revoked, an `EmptyState` prompt offers a `Create key` action button that re-opens the inline creation panel.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes (such as `id`, `data-*`, or `aria-*`) onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Uses `HoldToConfirm`'s progressive fill feedback on the revoke trigger so destructive confirmation communicates progress continuously while held.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard control transitions, **Reduced** minimizes spatial movement while preserving clarity, and **Off** applies state changes immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Creating or revoking a key updates a polite `BlockAnnouncer` live region (`Created API key "..."`, `Revoked key "..."`) for assistive technology.
- Keyboard users can **Tab** across the `Create key` button, each row's expand chevron, and each `HoldToConfirm` trigger, activating controls with **Enter** or **Space** (holding **Enter** or **Space** on `HoldToConfirm` completes revocation).
- Provide descriptive `aria-label` attributes via `Rest` if embedding multiple `ApiKeys` blocks on one screen.

## API reference

Public properties on `ApiKeys`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ApiKeys.ApiKeyEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the API key entry. |
| `Name` | `string` | `—` | Human-readable label describing where the key is used. |
| `Prefix` | `string` | `—` | Public key prefix shown alongside the masked suffix. |
| `Scope` | `string` | `—` | Permission scope label displayed in the row badge. |
| `LastUsed` | `string` | `—` | Relative timestamp text for the most recent authenticated call. |
| `Requests24h` | `int` | `—` | Total requests authenticated by the key over the last 24 hours. |
| `ErrorRatePct` | `double` | `—` | Percentage of failed requests over the last 24 hours. |
| `CreatedAt` | `string` | `—` | Formatted creation date shown in the expanded usage grid. |

## Related

- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.
- [Code review](/arc/code-review): A pull request review in one card: file tabs that track what you have viewed, a syntax-colored diff where any line takes a comment, conversations that fold to one line once resolved, suggestions applied straight into the diff, and an Approve button that turns into Approved.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/ApiKeys.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
