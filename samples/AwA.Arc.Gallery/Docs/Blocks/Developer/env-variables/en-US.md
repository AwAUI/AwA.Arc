---
title: "Env variables"
summary: "A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner."
---

<Demo name="Env variables" />

## When to use

`EnvVariables` is the project settings view where teams manage runtime configuration and secrets across environments. Each row holds one key-value pair alongside per-environment `Switch` toggles (`Dev`, `Staging`, `Prod`), keeping secrets masked until explicitly revealed and flagging pending changes with a redeploy banner:

- **Multi-environment project settings.** Manage `DATABASE_URL`, `STRIPE_WEBHOOK_SECRET`, or public origins across Development, Staging, and Production from one matrix.
- **Quick onboarding via `.env` paste.** Open the **Import .env** panel to paste `KEY=VALUE` lines and bulk-append variables in one action.
- **Safe change tracking before rollout.** Any switch toggle, variable addition, deletion, or `.env` import marks the configuration dirty, revealing a warning banner with a **Redeploy now** button and `BlockAnnouncer` status updates.

## When not to use

- **Editing a raw config file with comments and ordering.** Use [Code editor](/arc/code-editor) or [Code block](/arc/code-block) when the file syntax itself matters.
- **One-time secret tokens with usage analytics.** Use [API keys](/arc/api-keys) when tokens are created once, never shown again after dismissal, and revoked by hold confirmation.
- **Thousands of keys.** Every row renders live `Switch` controls without virtualization; for very large inventories, use a paged [Table](/arc/table) or [Data grid](/arc/data-grid).
- **Non-environment settings.** For general feature toggles or workspace preferences, use [Settings page](/arc/settings-page) with [Switch](/arc/switch) and [Select](/arc/select).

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
    <EnvVariables Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class ProjectEnvPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new EnvVariables
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and interactive controls

- **Header bar**: Shows the `Terminal` icon, `"Environment variables"`, a live count of configured keys across Development, Staging, and Production, and the **Import .env** / **Close .env import** toggle button.
- **Pending redeploy banner**: Appears automatically in warning tint whenever variables are added, removed, imported, or toggled across environments, offering a **Redeploy now** button that clears the dirty state and triggers a status update.
- **`.env` paste importer**: An expandable panel containing a monospace `Textarea` (`Paste .env lines (KEY=VALUE)`) and **Import variables** action that ignores blank and `#` comment lines, strips leading `export ` prefixes, and parses `KEY=VALUE` entries (marking `Textarea` `Invalid = true` with an inline error if no valid lines are found).
- **Inline add bar**: Provides `Key` (`NEW_API_KEY`) and `Value` `Input` fields with an **Add** button that normalizes keys to uppercase and marks the matrix dirty.
- **Variable matrix rows**: Each `EnvEntry` displays the monospace key, masked (`••••••••••••••••`) or revealed value with an `Eye`/`EyeOff` toggle for secret entries, three `Switch` controls (`Dev`, `Staging`, `Prod`), and a delete icon button (`Trash2`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Switch toggles, secret reveal toggles, and banner state changes honor `ArcThemeManager.MotionLevel`: **Full** plays standard control transitions, **Reduced** falls back to minimal fades, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Each environment `Switch` carries a visible label (`Dev`, `Staging`, `Prod`) so screen readers announce the exact target environment.
- Adding, removing, importing, or redeploying updates a polite `BlockAnnouncer` live region (`Added ...`, `Removed ...`, `Imported ... variable(s) from .env`, `Triggered zero-downtime redeploy with updated env snapshot`).
- Keyboard users can **Tab** through **Import .env**, the inline `Key`/`Value` inputs, each secret reveal button, each environment `Switch`, and delete buttons, toggling controls with **Space** or **Enter**.
- Icon-only reveal/hide and delete triggers automatically set descriptive `aria-label` attributes (`"Reveal {KEY}"` / `"Hide {KEY}"` and `"Delete {KEY}"`).

## API reference

Public properties on `EnvVariables`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `EnvVariables.EnvEntry` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the environment variable row. |
| `Key` | `string` | `—` | Environment variable name rendered in monospace. |
| `Value` | `string` | `—` | Plaintext variable value shown when revealed or non-secret. |
| `Dev` | `bool` | `—` | Whether the variable is enabled in the Development environment. |
| `Staging` | `bool` | `—` | Whether the variable is enabled in the Staging environment. |
| `Prod` | `bool` | `—` | Whether the variable is enabled in the Production environment. |
| `Secret` | `bool` | `true` | Controls whether the value is masked by default with a reveal button. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Code review](/arc/code-review): A pull request review in one card: file tabs that track what you have viewed, a syntax-colored diff where any line takes a comment, conversations that fold to one line once resolved, suggestions applied straight into the diff, and an Approve button that turns into Approved.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/EnvVariables.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
