---
title: "Webhooks"
summary: "A webhooks console where you check each endpoint's health and traffic, inspect what was sent and what came back, retry failed deliveries in place and add endpoints with a one-time signing secret."
---

<Demo name="Webhooks" />

## When to use

`Webhooks` is the developer console page where teams manage outgoing webhook endpoints and debug recent deliveries. It combines an endpoint health selector, a per-endpoint delivery log, an interactive `JsonViewer` inspector for both request payloads and response bodies, inline retry for failed deliveries, and an in-place **Add endpoint** form with one-time signing secret reveal:

- **Outgoing webhook administration.** Monitor endpoint health (`Healthy` vs `Degraded`), delivery success rates (`99.4%`, `91.2%`), and subscribed event types across environments.
- **In-place failure triage.** Click any failed delivery (`502`, `500`) to inspect the exact `Request payload` and `Response body` side by side, then click **Retry** to resend and transition it to HTTP `200`.
- **Adding new endpoints securely.** Clicking **Add endpoint** opens an inline URL form that appends the new endpoint and displays its generated `whsec_arc_...` signing secret once with a `CopyButton`.

## When not to use

- **Interactive payload editing and live test-send workflow for a single URL.** Use [Webhook tester](/arc/webhook-tester) when users need to pick events, edit raw JSON payloads, and send signed test requests.
- **Thousands of historical delivery records.** The delivery list renders recent attempts directly without virtualization; use a paged [Table](/arc/table) or [Data grid](/arc/data-grid) for long-term log archives.
- **Managing API authentication tokens.** Use [API keys](/arc/api-keys) for bearer/API token creation and revocation.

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
    <Webhooks Class="shadow-resting" />
</div>
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class WebhookConsolePage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new Webhooks
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### Anatomy and workflow

- **Header bar**: Displays the `Zap` icon, `"Webhooks"` title, live endpoint count (`2 endpoints · Signed with HMAC-SHA256`), and the **Add endpoint** / **Close** toggle button.
- **Add endpoint & signing secret strips**: Expanding **Add endpoint** reveals an `Endpoint URL` `Input` (supporting `Enter` via `OnSubmit`, validating a non-empty `http://` or `https://` URL, and setting `Invalid = true` with an inline error otherwise) and **Create endpoint** button. Submitting creates the endpoint and opens a success-tinted strip with the one-time `whsec_arc_...` secret, a `CopyButton`, and a **Done** button that clears the secret.
- **Endpoint selector strip**: A 2-column grid of endpoint buttons (`WebhookEndpoint`), each displaying a health `Badge` (`Healthy` or `Degraded`), tabular delivery rate percentage, monospace URL, and subscribed event summary.
- **Deliveries & payload inspector**: A 5-column responsive split (`grid-cols-1 lg:grid-cols-5`) pairing the endpoint's `WebhookDelivery` list (`lg:col-span-2`)—where each row separates its selectable `<button type="button">` (`aria-pressed`) from the sibling **Retry** button on failures, and retrying selects the delivery while recalculating the endpoint's `DeliveryRatePct` and `Healthy` status (`>= 95.0%`)—against two `JsonViewer` trees (`Request payload` and `Response body`) in `lg:col-span-3`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root shell, and `Rest` forwards unmatched attributes onto the rendered root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Selection highlights, inline form reveal, and `JsonViewer` expansion transitions honor `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** minimizes spatial motion, and **Off** snaps immediately.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Health states and HTTP delivery outcomes pair explicit labels (`Healthy`, `Degraded`, `200`, `502`, `500`) with semantic badge variants rather than relying on color alone.
- Creating an endpoint or retrying a delivery updates a polite `BlockAnnouncer` live region (`"Created webhook endpoint ..."`, `"Retried delivery succeeded with HTTP 200"`).
- Keyboard users can **Tab** across **Add endpoint**, endpoint cards, selectable delivery row buttons (`aria-pressed`), sibling **Retry** buttons, and `JsonViewer` tree nodes, activating controls with **Enter** or **Space**.

## API reference

Public properties on `Webhooks`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `Webhooks.WebhookEndpoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the webhook endpoint. |
| `Url` | `string` | `—` | Target HTTPS callback URL receiving signed webhook events. |
| `DeliveryRatePct` | `double` | `—` | Successful delivery rate percentage displayed on the endpoint card. |
| `Healthy` | `bool` | `—` | Indicates whether the endpoint badge shows `Healthy` or `Degraded`. |
| `Events` | `string[]` | `—` | Subscribed event names shown under the endpoint URL. |

### `Webhooks.WebhookDelivery` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the delivery attempt. |
| `EndpointId` | `string` | `—` | Identifier of the parent `WebhookEndpoint`. |
| `EventName` | `string` | `—` | Event type string delivered in the attempt (for example `invoice.paid`). |
| `StatusCode` | `int` | `—` | HTTP response code returned by the endpoint (`200`, `502`, `500`). |
| `LatencyMs` | `int` | `—` | Round-trip delivery duration in milliseconds. |
| `Timestamp` | `string` | `—` | Relative timestamp text for when the delivery occurred. |
| `RequestJson` | `string` | `—` | JSON request payload rendered in the Request payload `JsonViewer`. |
| `ResponseJson` | `string` | `—` | JSON response body rendered in the Response body `JsonViewer`. |

## Related

- [API keys](/arc/api-keys): API key management where a Create key pill unfolds into a form, the new secret is shown once, rows open into usage details and a hold revokes a key.
- [Integrations](/arc/integrations): A directory of apps to connect, with search, counted category filters, a connect pill that spins, connects or offers a retry, and a drawer for permissions, sync frequency and hold to disconnect.
- [Import wizard](/arc/import-wizard): A four step CSV import in one card: drop a file and preview it, match its columns to your fields with a confidence for each guess, fix or clean up the cells with problems while the counts roll down, then import in batches and read the summary.
- [Env variables](/arc/env-variables): A project's environment variables as a matrix of switches per environment, with masked values, inline editing, .env import, a fingerprint comparison and a redeploy banner.
- [Code review](/arc/code-review): A pull request review in one card: file tabs that track what you have viewed, a syntax-colored diff where any line takes a comment, conversations that fold to one line once resolved, suggestions applied straight into the diff, and an Approve button that turns into Approved.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Developer/Webhooks.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
