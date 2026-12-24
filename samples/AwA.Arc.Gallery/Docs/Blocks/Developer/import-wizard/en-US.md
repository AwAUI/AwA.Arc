---
title: "Import wizard"
summary: "A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary."
---

<Demo name="Import wizard" />

## When to use

`ImportWizard` brings rows from a spreadsheet export into your product inside a single multi-step card. Users drop or pick a CSV, review sample rows, map source columns to target fields with confidence badges, clean up validation issues, and run the batched import summary:

- **Importing contacts, customers, or catalog rows** exported as CSV from another platform.
- **Self-serve workspace onboarding** where users bring existing accounts before inviting teammates or configuring billing.
- **Admin bulk-import flows** where column mismatches and formatting errors (`alex@acme..dev`, `$290/mo`) should be caught and auto-fixed before commit.

## When not to use

- **Attaching arbitrary files without parsing rows.** Use [File upload](/arc/file-upload) or [File dropzone](/arc/file-dropzone) when files are stored as attachments rather than imported row by row.
- **Simple single-step field mapping.** A standard [Form](/arc/form) with [Select](/arc/select) inputs is lighter when there is no validation or batch summary stage.
- **Continuous two-way sync with external SaaS tools.** Use [Integrations](/arc/integrations) for ongoing scheduled or webhook-driven synchronization rather than a one-off CSV import.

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
    <ImportWizard Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class CustomerImportPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new ImportWizard
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and four-step workflow

- **Header & stepper**: Displays the `FileSpreadsheet` icon, `"CSV import wizard"` title, selected file subtitle, row-count `Badge`, and a 4-stage `Stepper` (`Upload`, `Map columns`, `Clean up`, `Import`) that updates step status and remaining issue counts live.
- **Step 1 — Upload**: Combines a `FileDropzone` (`Accept = ".csv"`, `FilesChanged`) with a 3-row preview `Table` (`full_name`, `work_email`, `plan_tier`, `mrr_usd`). Clicking browse switches the sample file (`customers_q3_export.csv` -> `workspace_contacts_2026.csv`); removing all files shows `"No file loaded"` and disables **Continue**.
- **Step 2 — Map columns**: Lists each source column (`full_name`, `work_email`, `plan_tier`, `mrr_usd`) alongside a target `Select` (`Customer Name`, `Email Address`, `Subscription Plan`, `Monthly Spend (USD)`, `Skip column`) and a confidence `Badge` (`99% match`, `97% match`, `86% match`, `74% match` colored by threshold). Manually choosing a target raises its badge to `100% match`.
- **Step 3 — Clean up**: Lists flagged cells with row number, field name, original vs. suggested value, reason, an individual **Apply fix** button (`Applied` -> `Fixed`), and an **Auto-fix all** button that resolves all remaining issues together.
- **Step 4 — Import**: Starts at batch 1 (`Importing batch 1 of 4...`) with a **Run next batch (+30 rows)** button to advance through batch 4, tracks `importableRows = 120 - remainingIssues` via `Progress`, shows three KPI summary tiles (`Imported`, `Cleaned cells`, `Skipped`), renders a completion `Alert` (noting any skipped invalid rows), and provides a footer **Import another file** reset action.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Stepper progression, progress bar updates, and row validation state transitions honor `ArcThemeManager.MotionLevel`: **Full** animates progress and control transitions, **Reduced** minimizes spatial motion, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Confidence indicators pair numeric percentages (`99% match`) with badge variants (`Success`, `Secondary`, `Warning`), and validation issues pair color tinting with explicit text reasons (`Double dot in domain`, `Unknown tier alias`, `Non-numeric currency text`).
- Keyboard users can **Tab** across the `FileDropzone`, mapping `Select` menus, **Apply fix** / **Auto-fix all** buttons, and footer **Back** / **Continue** / **Start import** / **Import another file** actions, triggering controls with **Enter** or **Space**.

## API reference

Public properties on `ImportWizard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.
- [Code review](/arc/code-review): A pull request review in one card: file tabs that track what you have viewed, a syntax-colored diff where any line takes a comment, conversations that fold to one line once resolved, suggestions applied straight into the diff, and an Approve button that turns into Approved.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/ImportWizard.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
