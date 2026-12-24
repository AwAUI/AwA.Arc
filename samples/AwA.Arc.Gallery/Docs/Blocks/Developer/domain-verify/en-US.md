---
title: "Domain verify"
summary: "A custom domain setup card where customers add a domain and copy the DNS records, then a live checker marks each record valid, not found or misconfigured with a one-line fix and finishes with the domain verified and its SSL certificate issued."
---

<Demo name="Domain verify" />

## When to use

`DomainVerify` is the custom-domain configuration card in a product's settings. Customers enter their hostname, copy the required `TXT`, `CNAME`, and `A` DNS records, and step through verification checks until TLS is active:

- **Custom app, docs, or storefront domains.** Guide customers through configuring a custom subdomain or apex record (e.g., `docs.northstar.dev`) with copyable registrar values.
- **Multi-state DNS diagnostics.** Surface per-record statuses (`Pending`, `Valid`, `Misconfigured`, `Missing`) with actionable fix hints when a CNAME points to a legacy target or an apex A record is absent.
- **TLS issuance confirmation.** Once all records pass validation, the header badge switches to `Verified · SSL Issued` and a success `Alert` confirms automatic Let's Encrypt renewal.

## When not to use

- **Searching or purchasing new domains.** Use a [Search field](/arc/search-field) paired with availability results instead.
- **Managing a large domain fleet.** Use a [Table](/arc/table) or [Data grid](/arc/data-grid) to list dozens of domains and open this card for a single selected domain.
- **Copying a single standalone token or value.** A [Copy button](/arc/copy-button) next to the value is simpler.
- **DNS propagation telemetry graphs.** Use [DNS resolution](/arc/dns-resolution) when inspecting multi-resolver query latency and propagation timelines.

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

<div class="mx-auto max-w-3xl p-6">
    <DomainVerify Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class CustomDomainPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-3xl p-6",
        Children =
        [
            new DomainVerify
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and verification stages

- **Header bar**: Displays the `Globe` icon, `"Custom domain verification"`, the configured domain subtitle, and a live status `Badge` (`DNS Pending` or `Verified · SSL Issued`).
- **Domain input bar**: Provides a `Domain name` `Input` (supporting `Enter` submission via `OnSubmit`), an **Update domain** button that validates the hostname (requiring a non-empty domain containing `.` with no spaces; invalid entries set `Invalid = true` and show `"Enter a valid domain name such as docs.yourdomain.com."`) before resetting the record set, and a **Verify DNS records** / **Re-check DNS** button that steps verification forward or increments a live re-check counter once all records are valid.
- **DNS record rows**: Each `DnsRecord` displays a record type outline badge (`TXT`, `CNAME`, `A`), host name, arrow separator, expected value, status badge with dot indicator, and a `CopyButton` (`Copy` -> `Copied`). Rows in `Misconfigured` or `Missing` state render an inline warning `FixHint` row below the record.
- **Verified banner & announcer**: When every record reaches `DnsRecordStatus.Valid`, a success `Alert` confirms TLS 1.3 issuance (appending `"Re-checked DNS (#N): all 3 records remain healthy."` on subsequent **Re-check DNS** clicks) and a polite `BlockAnnouncer` announces `"Domain verified and SSL certificate issued"` or `"Re-checked DNS (#N): all records valid"`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Status badges, alert banner insertion, and copy feedback transitions honor `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to minimal fades, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Every record status uses both a labeled `Badge` (`Pending`, `Valid`, `Missing`, `Misconfigured`) and semantic color/icon pairing, never relying on color alone.
- Completing verification or clicking **Re-check DNS** updates a polite `BlockAnnouncer` live region (`"Domain verified and SSL certificate issued"` or `"Re-checked DNS (#N): all records valid"`), while invalid domain submissions set `Invalid = true` and render an inline field error.
- Keyboard users can **Tab** through the domain `Input`, **Update domain**, **Verify DNS records**, and each row's `CopyButton`, activating buttons with **Enter** or **Space**.

## API reference

Public properties on `DomainVerify`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `DomainVerify.DnsRecordStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Initial unverified state before DNS records have been checked. |
| `Valid` | `1` | DNS record matches the expected host and target value. |
| `Missing` | `2` | Expected DNS record was not found at the authoritative resolver. |
| `Misconfigured` | `3` | Conflicting or outdated record value found; displays `FixHint`. |

### `DomainVerify.DnsRecord` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the DNS record row. |
| `Type` | `string` | `—` | DNS record type label (`TXT`, `CNAME`, or `A`). |
| `Host` | `string` | `—` | Hostname or subdomain label to configure at the registrar. |
| `ExpectedValue` | `string` | `—` | Target value or verification token to copy into DNS settings. |
| `Status` | `DnsRecordStatus` | `—` | Current validation state of the record. |
| `FixHint` | `string?` | `null` | Optional single-line remediation guidance shown when `Missing` or `Misconfigured`. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/DomainVerify.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
