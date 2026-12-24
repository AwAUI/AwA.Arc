---
title: "Webhook tester"
summary: "A webhook tester where you pick an event, edit its JSON payload and send a signed test event, watch it go from signed to sent to the endpoint's answer, read the response and retry failed deliveries from a recent list."
---

<Demo name="Webhook tester" />

## When to use

`WebhookTester` is the interactive endpoint test screen for products that emit signed webhooks. Developers choose an event type, adjust the JSON payload, send a signed test event, follow the delivery stages (`Signed` -> `Sent` -> `Response`), inspect the JSON response body, and retry failed deliveries from the recent history list:

- **Pre-launch handler verification.** Let customers verify that their receiving endpoint returns a `2xx` status code and validates `X-Arc-Signature` HMAC-SHA256 headers before enabling production traffic.
- **Event payload prototyping.** Switching the `Event type` selector (`invoice.paid`, `subscription.updated`, `deploy.succeeded`, `member.invited`) updates the editable `Textarea` JSON template automatically.
- **Replaying failed test deliveries.** Non-2xx entries in the **Recent test deliveries** list render an inline **Retry** button that replays the delivery and records a fresh `200` response.

## When not to use

- **Managing multiple endpoints, delivery rates, and endpoint creation.** Use [Webhooks](/arc/webhooks) as the multi-endpoint console and link here when testing a single endpoint URL.
- **Inspecting standalone read-only JSON documents.** Use [JSON viewer](/arc/json-viewer) when you only need collapsible tree inspection without event sending.
- **Large historical delivery logs.** The tester keeps a short list of recent test runs; use a paginated [Table](/arc/table) or [Data grid](/arc/data-grid) for full audit histories.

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
    <WebhookTester EndpointUrl="https://api.acme.dev/webhooks/billing"
                   Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class EndpointTestPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new WebhookTester
            {
                EndpointUrl = "https://api.acme.dev/webhooks/billing",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and two-column layout

- **Header bar**: Displays the `SendHorizontal` icon, `"Webhook tester"` title, `"Target: " + EndpointUrl` subtitle, and an `HMAC-SHA256` badge.
- **Request column (left)**: Contains the `Event type` `Select`, a monospace `JSON payload` `Textarea` (`Rows = 6`, validated with `JsonDocument.Parse` before sending so empty or malformed JSON marks `Invalid = true` and shows an inline error), the signature header preview (`X-Arc-Signature: t=17700192,v1=...`), and the **Send signed test event** primary button (which computes an FNV-1a signature digest and echoes `event`, UTF-8 `bytes`, and optional `ack` in the simulated response).
- **Response & history column (right)**: Stacks a 3-step delivery `Stepper` (`Signed`, `Sent`, `Response`), a **Response · {EventType}** inspector card for the currently selected delivery featuring latency, signature digest, and an expandable `JsonViewer`, and the **Recent test deliveries** list where each row is selectable (`<button type="button">` with `aria-pressed`) alongside status code badges (`200`, `500`), millisecond timings, and **Retry** triggers on failed deliveries.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Stepper progress, badge updates, and `JsonViewer` tree expansion transitions honor `ArcThemeManager.MotionLevel`: **Full** plays standard control transitions, **Reduced** minimizes motion, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Delivery outcomes combine numeric HTTP status codes (`200`, `500`) with semantic `BadgeVariant.Success` / `BadgeVariant.Danger` styling rather than relying on color alone.
- Sending or retrying a test webhook updates a polite `BlockAnnouncer` live region (`"Test webhook returned HTTP 200"`), and invalid JSON payloads announce the validation error message.
- Keyboard users can **Tab** across the `Event type` `Select`, `JSON payload` `Textarea`, **Send signed test event** button, `JsonViewer` nodes, selectable **Recent test deliveries** buttons (`aria-pressed`), and failed delivery **Retry** buttons.

## API reference

Public properties on `WebhookTester`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `EndpointUrl` | `string` | `"https://api.acme.dev/webhooks/arc"` | Target webhook endpoint URL displayed in the header subtitle. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Webhooks](/arc/webhooks): A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/WebhookTester.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
