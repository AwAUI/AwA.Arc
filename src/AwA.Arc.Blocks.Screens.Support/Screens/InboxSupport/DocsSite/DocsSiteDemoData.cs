using System.Collections.Generic;

namespace AwA.Arc.Blocks;

/// <summary>
/// Built-in Ferry Payments API demo corpus matching <c>uiarc.dev/components/screens/docs-site</c>.
/// </summary>
internal static class DocsSiteDemoData
{
    public const string DefaultDemoPageId = "create-payment";

    public static DocsProduct DefaultProduct { get; } = new(
        Name: "Ferry",
        BaseUrl: "https://api.ferry.dev",
        Repo: "https://github.com/ferry-dev/docs",
        StatusText: "All systems operational");

    public static IReadOnlyList<DocsVersion> DefaultVersions { get; } =
    [
        new("2026-09-01", "2026-09-01", "Latest"),
        new("2025-04-15", "2025-04-15", "Previous"),
        new("2024-11-01", "2024-11-01", "Legacy"),
    ];

    public static IReadOnlyList<DocsSection> DefaultSections { get; } = CreateDefaultSections();

    private static IReadOnlyList<DocsSection> CreateDefaultSections() =>
    [
        new(
            "getting-started",
            "Getting started",
            [
                BuildIntroductionPage(),
                BuildQuickstartPage(),
                BuildAuthenticationPage(),
            ]),
        new(
            "guides",
            "Guides",
            [
                BuildWebhooksGuidePage(),
                BuildIdempotencyPage(),
                BuildErrorHandlingPage(),
            ]),
        new(
            "sdks",
            "SDKs",
            [
                BuildTypeScriptSdkPage(),
                BuildPythonSdkPage(),
            ]),
        new(
            "api-reference",
            "API reference",
            [
                BuildPaymentsGroupPage(),
                BuildCustomersGroupPage(),
                BuildWebhooksGroupPage(),
            ]),
    ];

    // ----------------------------------------------------------------- Getting started

    private static DocsPage BuildIntroductionPage() => new(
        Id: "introduction",
        Title: "Introduction",
        Description: "Accept card, bank, and wallet payments through a predictable JSON API with strong idempotency guarantees and real-time webhook delivery.",
        Updated: "2026-11-04",
        UpdatedBy: "Maya Lin",
        Source: "docs/getting-started/introduction.mdx",
        Blocks:
        [
            new DocsBlock.Paragraph("Ferry exposes resource-oriented HTTPS endpoints under `https://api.ferry.dev`. Every request accepts form-free JSON, returns deterministic error codes, and pins behavior to a dated `Ferry-Version` header so upgrades stay under your control."),
            new DocsBlock.Callout(
                "note",
                "Test and live environments stay strictly isolated",
                "Keys prefixed with `ferry_test_` never move real funds or trigger live settlement. Jump straight to [Create a payment](create-payment) or follow the [Quickstart](quickstart) to send your first test charge."),
            new DocsBlock.Heading("core-concepts", "Core concepts", 2),
            new DocsBlock.List(
            [
                "**Payments** represent an intent to collect funds in minor currency units (for example `4900` for `$49.00 USD`). See [Payments](payments).",
                "**Customers** store reusable billing details and attached payment methods across subscriptions and one-off charges.",
                "**Webhooks** push signed events (`payment.succeeded`, `payment.captured`, `payment.refunded`) to your server as settlement progresses. Read [Webhooks](webhooks#verifying-signatures).",
                "**Idempotency** ensures safe retries on timeouts or network drops using the `Idempotency-Key` header. See [Idempotency](idempotency#retry-policy).",
            ]),
            new DocsBlock.Heading("api-versioning", "API versioning", 2),
            new DocsBlock.Paragraph("Every account defaults to the version active on the day it was created. Override the pinned version per request by sending `Ferry-Version: {{version}}` or using the version selector in the top bar."),
            new DocsBlock.Code(
                "request-headers.sh",
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl https://api.ferry.dev/v1/payments \
                          -H "Authorization: Bearer ferry_test_9c84a1e2" \
                          -H "Ferry-Version: {{version}}"
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        import { Ferry } from "@ferry/sdk";

                        const ferry = new Ferry({
                          apiKey: process.env.FERRY_SECRET_KEY!,
                          apiVersion: "{{version}}",
                        });
                        """,
                        HighlightLines: [5]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        import os
                        from ferry import Ferry

                        ferry = Ferry(
                            api_key=os.environ["FERRY_SECRET_KEY"],
                            api_version="{{version}}",
                        )
                        """,
                        HighlightLines: [6]),
                ]),
        ]);

    private static DocsPage BuildQuickstartPage() => new(
        Id: "quickstart",
        Title: "Quickstart",
        Description: "Install an official SDK, authenticate with your test key, and create your first payment in under three minutes.",
        Updated: "2026-11-02",
        UpdatedBy: "Noah Patel",
        Source: "docs/getting-started/quickstart.mdx",
        Blocks:
        [
            new DocsBlock.Heading("install-sdk", "Install an SDK", 2),
            new DocsBlock.Paragraph("Use our typed TypeScript or Python client, or call the REST API directly with `curl`."),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "bash",
                        "Bash",
                        """
                        # TypeScript / Node.js 20+
                        npm install @ferry/sdk

                        # Python 3.11+
                        pip install ferry-payments
                        """,
                        HighlightLines: [2]),
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        export FERRY_SECRET_KEY="ferry_test_9c84a1e2"
                        curl -s https://api.ferry.dev/v1/payments \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}"
                        """,
                        HighlightLines: [4]),
                ]),
            new DocsBlock.Heading("first-charge", "Create your first payment", 2),
            new DocsBlock.List(
            [
                "Copy your test secret key from the Ferry dashboard (`ferry_test_...`).",
                "Send a `POST /v1/payments` request with an integer `amount` and three-letter ISO `currency`.",
                "Inspect the returned `id` (for example `pay_01J9F7V2K8`) and listen for `payment.succeeded` in [Webhooks](webhooks).",
            ],
            Ordered: true),
            new DocsBlock.Code(
                "first-payment.ts",
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/payments \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}" \
                          -H "Idempotency-Key: order_4810_attempt_1" \
                          -H "Content-Type: application/json" \
                          -d '{
                            "amount": 2500,
                            "currency": "usd",
                            "capture_method": "automatic"
                          }'
                        """,
                        HighlightLines: [3, 4]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        import { Ferry } from "@ferry/sdk";

                        const ferry = new Ferry({
                          apiKey: process.env.FERRY_SECRET_KEY!,
                          apiVersion: "{{version}}",
                        });

                        const payment = await ferry.payments.create(
                          { amount: 2500, currency: "usd", captureMethod: "automatic" },
                          { idempotencyKey: "order_4810_attempt_1" },
                        );

                        console.log(payment.id, payment.status);
                        """,
                        HighlightLines: [5, 8, 9]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        from ferry import Ferry

                        ferry = Ferry(api_version="{{version}}")
                        payment = ferry.payments.create(
                            amount=2500,
                            currency="usd",
                            capture_method="automatic",
                            idempotency_key="order_4810_attempt_1",
                        )
                        print(payment.id, payment.status)
                        """,
                        HighlightLines: [3, 8]),
                ]),
            new DocsBlock.Callout(
                "tip",
                "Use test card tokens in CI",
                "Passing `payment_method: \"pm_card_visa\"` succeeds immediately in test mode, while `pm_card_declined` simulates an issuer decline without rate-limit penalties."),
        ]);

    private static DocsPage BuildAuthenticationPage() => new(
        Id: "authentication",
        Title: "Authentication",
        Description: "Authenticate every server-side request with a Bearer secret key over TLS 1.3 and scope permissions with restricted keys.",
        Updated: "2026-10-28",
        UpdatedBy: "Maya Lin",
        Source: "docs/getting-started/authentication.mdx",
        Blocks:
        [
            new DocsBlock.Heading("bearer-tokens", "Bearer tokens", 2),
            new DocsBlock.Paragraph("Pass your secret key in the `Authorization` header as `Bearer <key>`. Requests over plain HTTP or missing credentials fail with `401 Unauthorized`."),
            new DocsBlock.Callout(
                "warning",
                "Keep secret keys off browsers and mobile bundles",
                "Keys prefixed with `ferry_live_` can create charges and issue refunds. Store them in your server secret manager and rotate compromised keys immediately."),
            new DocsBlock.Heading("headers", "Required headers", 2),
            new DocsBlock.Params(
                "Authentication headers",
                [
                    new DocsParam("Authorization", "string", true, "Bearer token using `ferry_live_...` or `ferry_test_...`."),
                    new DocsParam("Ferry-Version", "string", false, "Pinned ISO API version date for the request.", DefaultValue: "Account default"),
                    new DocsParam("Idempotency-Key", "string", false, "Unique client token (up to 128 chars) enabling safe `POST` retries. See [Idempotency](idempotency)."),
                ]),
            new DocsBlock.Heading("restricted-keys", "Restricted keys", 3),
            new DocsBlock.Paragraph("For microservices such as billing exporters or support tooling, mint a restricted key (`ferry_rk_...`) scoped to read-only `payments:read` or `webhooks:write` permissions."),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl https://api.ferry.dev/v1/customers \
                          -H "Authorization: Bearer ferry_rk_live_7b21f0c9" \
                          -H "Ferry-Version: {{version}}"
                        """,
                        HighlightLines: [2]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const readonlyClient = new Ferry({
                          apiKey: process.env.FERRY_RESTRICTED_KEY!,
                          apiVersion: "{{version}}",
                        });
                        const customers = await readonlyClient.customers.list({ limit: 25 });
                        """,
                        HighlightLines: [2]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        readonly_client = Ferry(
                            api_key=os.environ["FERRY_RESTRICTED_KEY"],
                            api_version="{{version}}",
                        )
                        customers = readonly_client.customers.list(limit=25)
                        """,
                        HighlightLines: [2]),
                ]),
        ]);

    // ----------------------------------------------------------------- Guides

    private static DocsPage BuildWebhooksGuidePage() => new(
        Id: "webhooks",
        Title: "Webhooks",
        Description: "Receive asynchronous payment lifecycle notifications and verify HMAC-SHA256 signatures before fulfilling orders.",
        Updated: "2026-10-30",
        UpdatedBy: "Elena Brooks",
        Source: "docs/guides/webhooks.mdx",
        Blocks:
        [
            new DocsBlock.Paragraph("Ferry sends signed HTTPS `POST` requests whenever a payment transitions state. Register your endpoint via [Create a webhook endpoint](create-webhook) or inspect existing destinations in [List webhook endpoints](list-webhooks)."),
            new DocsBlock.Heading("verifying-signatures", "Verifying signatures", 2),
            new DocsBlock.Paragraph("Every delivery includes a `Ferry-Signature` header formatted as `t=<unix_timestamp>,v1=<hex_hmac>`. Compute the HMAC-SHA256 over `<timestamp>.<raw_body>` with your endpoint signing secret and reject timestamps older than five minutes."),
            new DocsBlock.Code(
                "verify-webhook.ts",
                [
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        import { verifyWebhookSignature } from "@ferry/sdk/webhooks";

                        export async function POST(req: Request) {
                          const rawBody = await req.text();
                          const header = req.headers.get("ferry-signature") ?? "";

                          const event = verifyWebhookSignature({
                            payload: rawBody,
                            header,
                            secret: process.env.FERRY_WEBHOOK_SECRET!,
                            toleranceSeconds: 300,
                          });

                          if (event.type === "payment.succeeded") {
                            await fulfillOrder(event.data.id);
                          }
                          return new Response("ok", { status: 200 });
                        }
                        """,
                        HighlightLines: [7, 8, 9, 10]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        from ferry.webhooks import verify_signature

                        def handle_webhook(raw_body: bytes, sig_header: str):
                            event = verify_signature(
                                payload=raw_body,
                                header=sig_header,
                                secret=os.environ["FERRY_WEBHOOK_SECRET"],
                                tolerance_seconds=300,
                            )
                            if event.type == "payment.succeeded":
                                fulfill_order(event.data.id)
                            return {"received": True}
                        """,
                        HighlightLines: [4, 5, 6, 7]),
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        # Replay a test event locally
                        curl -X POST http://localhost:3000/webhooks/ferry \
                          -H "Ferry-Version: {{version}}" \
                          -H "Ferry-Signature: t=1793802000,v1=5d8f4a9c..." \
                          -d '{"id":"evt_01J9","type":"payment.succeeded"}'
                        """,
                        HighlightLines: [4]),
                ]),
            new DocsBlock.Heading("delivery-retries", "Delivery & retries", 2),
            new DocsBlock.Paragraph("Return any `2xx` response within 10 seconds to acknowledge delivery. Non-2xx responses retry with exponential backoff for up to 72 hours:"),
            new DocsBlock.List(
            [
                "Attempt 1: immediate delivery upon state transition.",
                "Attempts 2–4: after 1 minute, 5 minutes, and 30 minutes.",
                "Attempts 5–10: exponential backoff up to 12-hour intervals before marking `failed`.",
            ]),
        ]);

    private static DocsPage BuildIdempotencyPage() => new(
        Id: "idempotency",
        Title: "Idempotency",
        Description: "Safely retry payment creation, captures, and refunds without risking duplicate charges.",
        Updated: "2026-10-24",
        UpdatedBy: "Noah Patel",
        Source: "docs/guides/idempotency.mdx",
        Blocks:
        [
            new DocsBlock.Paragraph("All mutating `POST` endpoints in Ferry accept an `Idempotency-Key` header. When the same key is replayed with identical parameters within 24 hours, Ferry returns the original status code and response body."),
            new DocsBlock.Heading("retry-policy", "Retry policy", 2),
            new DocsBlock.Paragraph("Generate a deterministic key per logical business operation (for example `checkout_8821_pay` or a UUIDv4 stored alongside your order record) before sending your request to [Create a payment](create-payment)."),
            new DocsBlock.Params(
                "Idempotency behavior",
                [
                    new DocsParam("Idempotency-Key", "string", false, "Client-supplied key up to 128 ASCII characters. Scoped to your account and HTTP route."),
                    new DocsParam("Idempotency-Replayed", "boolean", false, "Response header set to `true` when serving a cached idempotent result."),
                ]),
            new DocsBlock.Callout(
                "note",
                "Parameter mismatch returns 409 Conflict",
                "Reusing an `Idempotency-Key` with a different `amount`, `currency`, or `customer` fails with `idempotency_key_conflict` so silent drift is never masked."),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/payments \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}" \
                          -H "Idempotency-Key: chk_90218_v1" \
                          -d '{"amount":4900,"currency":"usd"}'
                        """,
                        HighlightLines: [4]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const payment = await ferry.payments.create(
                          { amount: 4900, currency: "usd" },
                          { idempotencyKey: `chk_${checkout.id}_v1` },
                        );
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        payment = ferry.payments.create(
                            amount=4900,
                            currency="usd",
                            idempotency_key=f"chk_{checkout.id}_v1",
                        )
                        """,
                        HighlightLines: [4]),
                ]),
        ]);

    private static DocsPage BuildErrorHandlingPage() => new(
        Id: "error-handling",
        Title: "Error handling",
        Description: "Structured error envelopes, machine-readable codes, and deterministic retry guidance for transient failures.",
        Updated: "2026-10-19",
        UpdatedBy: "Elena Brooks",
        Source: "docs/guides/error-handling.mdx",
        Blocks:
        [
            new DocsBlock.Heading("error-envelope", "Error envelope", 2),
            new DocsBlock.Paragraph("Every `4xx` and `5xx` response returns a consistent JSON object with a stable `type`, machine-readable `code`, `param` pointer, and `request_id` for support escalation."),
            new DocsBlock.Code(
                "error-response.json",
                [
                    new DocsCodeSample(
                        "json",
                        "JSON",
                        """
                        {
                          "error": {
                            "type": "card_error",
                            "code": "insufficient_funds",
                            "message": "The payment method has insufficient funds for this charge.",
                            "param": "payment_method",
                            "request_id": "req_01J9FA02W4K8",
                            "api_version": "{{version}}"
                          }
                        }
                        """,
                        HighlightLines: [3, 4, 7]),
                ]),
            new DocsBlock.Heading("status-codes", "HTTP status codes", 2),
            new DocsBlock.List(
            [
                "`400 Bad Request` — Malformed JSON or invalid parameter type. Fix the payload before retrying.",
                "`401 Unauthorized` — Missing or revoked API key. Check [Authentication](authentication#bearer-tokens).",
                "`402 Payment Required` — Card declined by issuer; inspect `error.code` for user-facing messaging.",
                "`409 Conflict` — Conflicting [Idempotency](idempotency#retry-policy) payload or invalid state transition.",
                "`429 Too Many Requests` — Rate limit exceeded; respect the `Retry-After` header with jitter.",
                "`5xx Server Error` — Transient Ferry failure; safe to retry using the same `Idempotency-Key`.",
            ]),
        ]);

    // ----------------------------------------------------------------- SDKs

    private static DocsPage BuildTypeScriptSdkPage() => new(
        Id: "sdk-typescript",
        Title: "TypeScript SDK",
        NavLabel: "TypeScript",
        Description: "Zero-dependency ESM & CommonJS client for Node.js, Bun, Deno, and edge runtimes with strict type inference.",
        Updated: "2026-11-01",
        UpdatedBy: "Maya Lin",
        Source: "docs/sdks/typescript.mdx",
        Blocks:
        [
            new DocsBlock.Heading("installation", "Installation", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "bash",
                        "Bash",
                        """
                        npm install @ferry/sdk
                        # or
                        pnpm add @ferry/sdk
                        """),
                ]),
            new DocsBlock.Heading("usage", "Client configuration", 2),
            new DocsBlock.Paragraph("Pin `apiVersion` explicitly so SDK upgrades never alter wire payloads unexpectedly."),
            new DocsBlock.Code(
                "ferry.ts",
                [
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        import { Ferry, FerryError } from "@ferry/sdk";

                        export const ferry = new Ferry({
                          apiKey: process.env.FERRY_SECRET_KEY!,
                          apiVersion: "{{version}}",
                          maxRetries: 2,
                          timeoutMs: 15_000,
                        });
                        """,
                        HighlightLines: [5, 6]),
                ]),
        ]);

    private static DocsPage BuildPythonSdkPage() => new(
        Id: "sdk-python",
        Title: "Python SDK",
        NavLabel: "Python",
        Description: "Typed synchronous and `asyncio` Python client built on `httpx` with automatic idempotent retries.",
        Updated: "2026-10-29",
        UpdatedBy: "Noah Patel",
        Source: "docs/sdks/python.mdx",
        Blocks:
        [
            new DocsBlock.Heading("installation", "Installation", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "bash",
                        "Bash",
                        """
                        pip install ferry-payments
                        # or with uv
                        uv add ferry-payments
                        """),
                ]),
            new DocsBlock.Heading("async-client", "Async client", 2),
            new DocsBlock.Paragraph("Use `AsyncFerry` inside FastAPI or Starlette handlers for non-blocking connection pooling."),
            new DocsBlock.Code(
                "client.py",
                [
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        import os
                        from ferry import AsyncFerry

                        ferry = AsyncFerry(
                            api_key=os.environ["FERRY_SECRET_KEY"],
                            api_version="{{version}}",
                            max_retries=2,
                        )
                        """,
                        HighlightLines: [6]),
                ]),
        ]);

    // ----------------------------------------------------------------- API reference

    private static DocsPage BuildPaymentsGroupPage() => new(
        Id: "payments",
        Title: "Payments",
        Description: "Create, retrieve, capture, and refund customer payments across cards, SEPA, ACH, and digital wallets.",
        Updated: "2026-11-04",
        UpdatedBy: "Maya Lin",
        Source: "docs/api/payments/overview.mdx",
        Blocks:
        [
            new DocsBlock.Paragraph("A `Payment` object tracks the full lifecycle of a charge from authorization (`requires_capture`) through settlement (`succeeded`) or reversal (`refunded`)."),
            new DocsBlock.Heading("lifecycle", "Payment lifecycle", 2),
            new DocsBlock.List(
            [
                "`pending` — Created and awaiting asynchronous bank or 3DS confirmation.",
                "`requires_capture` — Funds authorized on the card; finalize with [Capture a payment](capture-payment).",
                "`succeeded` — Settled and scheduled for your next payout batch.",
                "`refunded` — Fully or partially returned via [Refund a payment](refund-payment).",
            ]),
            new DocsBlock.Callout(
                "tip",
                "Separate authorization and capture",
                "Set `capture_method: \"manual\"` in [Create a payment](create-payment) when shipping physical goods so you only settle once fulfillment starts."),
        ],
        Children:
        [
            BuildCreatePaymentPage(),
            BuildRetrievePaymentPage(),
            BuildCapturePaymentPage(),
            BuildRefundPaymentPage(),
        ]);

    private static DocsPage BuildCreatePaymentPage() => new(
        Id: "create-payment",
        Title: "Create a payment",
        NavLabel: "Create",
        Description: "Creates and optionally captures a payment in minor currency units. Safe to retry with an idempotency key.",
        Updated: "2026-11-04",
        UpdatedBy: "Maya Lin",
        Source: "docs/api/payments/create.mdx",
        Endpoint: new DocsEndpoint(
            Method: "POST",
            Path: "/v1/payments",
            RateLimit: "100 req/s",
            Idempotent: true,
            Auth: "Bearer secret key"),
        Blocks:
        [
            new DocsBlock.Paragraph("Creates a new `Payment` resource and attempts authorization immediately. Always send an `Idempotency-Key` header on checkout submissions—see [Idempotency](idempotency#retry-policy) for retry rules."),
            new DocsBlock.Heading("request-body", "Request body", 2),
            new DocsBlock.Params(
                "Body parameters",
                [
                    new DocsParam("amount", "integer", true, "Amount to collect in the smallest currency unit (e.g. `4900` for `$49.00 USD`). Must be at least `50`."),
                    new DocsParam("currency", "string", true, "Three-letter lowercase ISO-4217 currency code such as `usd`, `eur`, or `gbp`."),
                    new DocsParam("customer", "string", false, "Existing customer identifier (`cus_...`) created via [Create a customer](create-customer)."),
                    new DocsParam("payment_method", "string", false, "Tokenized payment method (`pm_...`) or customer default method when omitted."),
                    new DocsParam("capture_method", "enum", false, "Controls settlement timing: `automatic` settles immediately; `manual` places an authorization hold for up to 7 days.", DefaultValue: "\"automatic\""),
                    new DocsParam("statement_descriptor", "string", false, "Up to 22 ASCII characters shown on the customer's bank statement."),
                    new DocsParam("metadata", "object", false, "Up to 20 flat key-value pairs stored with the payment for reconciliation."),
                ]),
            new DocsBlock.Callout(
                "tip",
                "Manual capture holds expire after 7 days",
                "When using `capture_method: \"manual\"`, call [Capture a payment](capture-payment) within seven days or the authorization automatically releases."),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                "create-payment",
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/payments \
                          -H "Authorization: Bearer ferry_live_8a3f92c1" \
                          -H "Ferry-Version: {{version}}" \
                          -H "Idempotency-Key: order_9421_attempt_1" \
                          -H "Content-Type: application/json" \
                          -d '{
                            "amount": 4900,
                            "currency": "usd",
                            "customer": "cus_01J9E2A4M7",
                            "capture_method": "automatic",
                            "metadata": { "order_id": "ord_9421" }
                          }'
                        """,
                        HighlightLines: [3, 4, 7, 8]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        import { Ferry } from "@ferry/sdk";

                        const ferry = new Ferry({
                          apiKey: process.env.FERRY_SECRET_KEY!,
                          apiVersion: "{{version}}",
                        });

                        const payment = await ferry.payments.create(
                          {
                            amount: 4900,
                            currency: "usd",
                            customer: "cus_01J9E2A4M7",
                            captureMethod: "automatic",
                            metadata: { order_id: "ord_9421" },
                          },
                          { idempotencyKey: "order_9421_attempt_1" },
                        );
                        """,
                        HighlightLines: [5, 10, 11, 16]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        import os
                        from ferry import Ferry

                        ferry = Ferry(
                            api_key=os.environ["FERRY_SECRET_KEY"],
                            api_version="{{version}}",
                        )

                        payment = ferry.payments.create(
                            amount=4900,
                            currency="usd",
                            customer="cus_01J9E2A4M7",
                            capture_method="automatic",
                            metadata={"order_id": "ord_9421"},
                            idempotency_key="order_9421_attempt_1",
                        )
                        """,
                        HighlightLines: [6, 10, 11, 15]),
                ]),
            new DocsBlock.Heading("response", "Response", 2),
            new DocsBlock.Paragraph("Returns `201 Created` with the newly created `Payment` object. Check `status` to confirm whether funds settled immediately or require customer action."),
            new DocsBlock.Code(
                "201-created.json",
                [
                    new DocsCodeSample(
                        "json",
                        "JSON",
                        """
                        {
                          "id": "pay_01J9F7V2K8Q3",
                          "object": "payment",
                          "api_version": "{{version}}",
                          "amount": 4900,
                          "currency": "usd",
                          "status": "succeeded",
                          "capture_method": "automatic",
                          "customer": "cus_01J9E2A4M7",
                          "metadata": {
                            "order_id": "ord_9421"
                          },
                          "created_at": "2026-11-04T14:22:08Z"
                        }
                        """,
                        HighlightLines: [2, 4, 7]),
                ]),
            new DocsBlock.Heading("errors", "Errors", 2),
            new DocsBlock.List(
            [
                "`400 invalid_amount` — Amount is below the minimum for the specified `currency`.",
                "`402 card_declined` — Issuing bank declined authorization; see [Error handling](error-handling#error-envelope).",
                "`409 idempotency_key_conflict` — Key was previously used with different request fields.",
            ]),
            new DocsBlock.Callout(
                "warning",
                "Never retry 402 declines automatically",
                "Repeated automated retries on `card_declined` or `insufficient_funds` trigger card-network excessive retry fees. Prompt the customer for another method instead."),
        ]);

    private static DocsPage BuildRetrievePaymentPage() => new(
        Id: "retrieve-payment",
        Title: "Retrieve a payment",
        NavLabel: "Retrieve",
        Description: "Fetches the latest status, settlement timestamps, and attached refund summary for a single payment.",
        Updated: "2026-10-27",
        UpdatedBy: "Maya Lin",
        Source: "docs/api/payments/retrieve.mdx",
        Endpoint: new DocsEndpoint(
            Method: "GET",
            Path: "/v1/payments/:id",
            RateLimit: "250 req/s",
            Idempotent: true,
            Auth: "Bearer secret or restricted key"),
        Blocks:
        [
            new DocsBlock.Heading("path-parameters", "Path parameters", 2),
            new DocsBlock.Params(
                null,
                [
                    new DocsParam("id", "string", true, "Unique payment identifier returned by [Create a payment](create-payment), prefixed with `pay_`."),
                ]),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl https://api.ferry.dev/v1/payments/pay_01J9F7V2K8Q3 \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}"
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const payment = await ferry.payments.retrieve("pay_01J9F7V2K8Q3");
                        console.log(payment.status, payment.amount);
                        """),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        payment = ferry.payments.retrieve("pay_01J9F7V2K8Q3")
                        print(payment.status, payment.amount)
                        """),
                ]),
            new DocsBlock.Heading("response", "Response", 2),
            new DocsBlock.Code(
                "200-ok.json",
                [
                    new DocsCodeSample(
                        "json",
                        "JSON",
                        """
                        {
                          "id": "pay_01J9F7V2K8Q3",
                          "object": "payment",
                          "api_version": "{{version}}",
                          "amount": 4900,
                          "amount_captured": 4900,
                          "currency": "usd",
                          "status": "succeeded"
                        }
                        """,
                        HighlightLines: [6, 8]),
                ]),
        ]);

    private static DocsPage BuildCapturePaymentPage() => new(
        Id: "capture-payment",
        Title: "Capture a payment",
        NavLabel: "Capture",
        Description: "Captures full or partial funds from a previously authorized payment created with manual capture.",
        Updated: "2026-11-04",
        UpdatedBy: "Noah Patel",
        AddedIn: "2026-09-01",
        Source: "docs/api/payments/capture.mdx",
        Endpoint: new DocsEndpoint(
            Method: "POST",
            Path: "/v1/payments/:id/capture",
            RateLimit: "100 req/s",
            Idempotent: true,
            Auth: "Bearer secret key"),
        Blocks:
        [
            new DocsBlock.Paragraph("Settles an authorized payment whose status is `requires_capture`. In `2026-09-01`, partial captures automatically release the remaining uncaptured hold unless `final_capture` is set to `false`."),
            new DocsBlock.Heading("parameters", "Parameters", 2),
            new DocsBlock.Params(
                "Path & body parameters",
                [
                    new DocsParam("id", "string", true, "Identifier of the authorized payment (`pay_...`)."),
                    new DocsParam("amount_to_capture", "integer", false, "Minor currency amount to settle. Must be less than or equal to the authorized `amount`.", DefaultValue: "Full authorized amount"),
                    new DocsParam("final_capture", "boolean", false, "Set to `false` to keep the remainder open for multi-shipment capture.", DefaultValue: "true"),
                ]),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/payments/pay_01J9F7V2K8Q3/capture \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}" \
                          -H "Idempotency-Key: cap_9421_shipment_1" \
                          -d '{"amount_to_capture": 3200, "final_capture": true}'
                        """,
                        HighlightLines: [3, 5]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const captured = await ferry.payments.capture(
                          "pay_01J9F7V2K8Q3",
                          { amountToCapture: 3200, finalCapture: true },
                          { idempotencyKey: "cap_9421_shipment_1" },
                        );
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        captured = ferry.payments.capture(
                            "pay_01J9F7V2K8Q3",
                            amount_to_capture=3200,
                            final_capture=True,
                            idempotency_key="cap_9421_shipment_1",
                        )
                        """,
                        HighlightLines: [3, 4]),
                ]),
        ]);

    private static DocsPage BuildRefundPaymentPage() => new(
        Id: "refund-payment",
        Title: "Refund a payment",
        NavLabel: "Refund",
        Description: "Issues a full or partial refund back to the original payment method with optional reason tracking.",
        Updated: "2026-10-25",
        UpdatedBy: "Elena Brooks",
        Source: "docs/api/payments/refund.mdx",
        Endpoint: new DocsEndpoint(
            Method: "POST",
            Path: "/v1/payments/:id/refund",
            RateLimit: "60 req/s",
            Idempotent: true,
            Auth: "Bearer secret key"),
        Blocks:
        [
            new DocsBlock.Heading("parameters", "Parameters", 2),
            new DocsBlock.Params(
                null,
                [
                    new DocsParam("id", "string", true, "Settled payment identifier (`pay_...`)."),
                    new DocsParam("amount", "integer", false, "Partial refund amount in minor units. Omit to refund the full remaining balance."),
                    new DocsParam("reason", "enum", false, "Audit reason: `requested_by_customer`, `duplicate`, or `fraudulent`."),
                ]),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/payments/pay_01J9F7V2K8Q3/refund \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}" \
                          -H "Idempotency-Key: ref_9421_full" \
                          -d '{"reason": "requested_by_customer"}'
                        """,
                        HighlightLines: [3, 4]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const refund = await ferry.payments.refund(
                          "pay_01J9F7V2K8Q3",
                          { reason: "requested_by_customer" },
                          { idempotencyKey: "ref_9421_full" },
                        );
                        """),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        refund = ferry.payments.refund(
                            "pay_01J9F7V2K8Q3",
                            reason="requested_by_customer",
                            idempotency_key="ref_9421_full",
                        )
                        """),
                ]),
        ]);

    // ----------------------------------------------------------------- Customers

    private static DocsPage BuildCustomersGroupPage() => new(
        Id: "customers",
        Title: "Customers",
        Description: "Store customer billing profiles, tax IDs, and saved payment methods for repeat billing.",
        Updated: "2026-10-21",
        UpdatedBy: "Maya Lin",
        Source: "docs/api/customers/overview.mdx",
        Blocks:
        [
            new DocsBlock.Paragraph("Customer records let you group charges, attach default payment methods, and reconcile invoices across accounts. Start by calling [Create a customer](create-customer) and passing the returned `cus_` ID to [Create a payment](create-payment)."),
        ],
        Children:
        [
            BuildCreateCustomerPage(),
            BuildListCustomersPage(),
        ]);

    private static DocsPage BuildCreateCustomerPage() => new(
        Id: "create-customer",
        Title: "Create a customer",
        NavLabel: "Create",
        Description: "Creates a new customer record with email, billing address, and arbitrary metadata.",
        Updated: "2026-10-21",
        UpdatedBy: "Maya Lin",
        Source: "docs/api/customers/create.mdx",
        Endpoint: new DocsEndpoint(
            Method: "POST",
            Path: "/v1/customers",
            RateLimit: "100 req/s",
            Idempotent: true,
            Auth: "Bearer secret key"),
        Blocks:
        [
            new DocsBlock.Heading("request-body", "Request body", 2),
            new DocsBlock.Params(
                null,
                [
                    new DocsParam("email", "string", true, "Customer billing email address used for receipts and dispute notices."),
                    new DocsParam("name", "string", false, "Full legal or company name."),
                    new DocsParam("metadata", "object", false, "Key-value pairs linking the customer to your internal user ID."),
                ]),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/customers \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}" \
                          -d '{"email":"billing@acme.io","name":"Acme Robotics"}'
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const customer = await ferry.customers.create({
                          email: "billing@acme.io",
                          name: "Acme Robotics",
                        });
                        """),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        customer = ferry.customers.create(
                            email="billing@acme.io",
                            name="Acme Robotics",
                        )
                        """),
                ]),
        ]);

    private static DocsPage BuildListCustomersPage() => new(
        Id: "list-customers",
        Title: "List customers",
        NavLabel: "List",
        Description: "Returns a cursor-paginated list of customers ordered by creation time descending.",
        Updated: "2026-10-18",
        UpdatedBy: "Noah Patel",
        Source: "docs/api/customers/list.mdx",
        Endpoint: new DocsEndpoint(
            Method: "GET",
            Path: "/v1/customers",
            RateLimit: "250 req/s",
            Idempotent: true,
            Auth: "Bearer secret or restricted key"),
        Blocks:
        [
            new DocsBlock.Heading("query-parameters", "Query parameters", 2),
            new DocsBlock.Params(
                null,
                [
                    new DocsParam("limit", "integer", false, "Number of objects per page (`1`–`100`).", DefaultValue: "25"),
                    new DocsParam("starting_after", "string", false, "Cursor ID from the previous page's `next_cursor` field."),
                    new DocsParam("email", "string", false, "Exact case-insensitive email filter."),
                ]),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl "https://api.ferry.dev/v1/customers?limit=25" \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}"
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const page = await ferry.customers.list({ limit: 25 });
                        for (const customer of page.data) {
                          console.log(customer.id, customer.email);
                        }
                        """),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        page = ferry.customers.list(limit=25)
                        for customer in page.data:
                            print(customer.id, customer.email)
                        """),
                ]),
        ]);

    // ----------------------------------------------------------------- Webhooks API

    private static DocsPage BuildWebhooksGroupPage() => new(
        Id: "webhook-endpoints",
        Title: "Webhooks",
        Description: "Manage HTTPS destinations and event subscriptions programmatically.",
        Updated: "2026-10-30",
        UpdatedBy: "Elena Brooks",
        Source: "docs/api/webhooks/overview.mdx",
        Blocks:
        [
            new DocsBlock.Paragraph("Register endpoints to receive signed event payloads. Always verify the `Ferry-Signature` header as shown in the [Webhooks guide](webhooks#verifying-signatures)."),
        ],
        Children:
        [
            BuildCreateWebhookPage(),
            BuildListWebhooksPage(),
        ]);

    private static DocsPage BuildCreateWebhookPage() => new(
        Id: "create-webhook",
        Title: "Create a webhook endpoint",
        NavLabel: "Create",
        Description: "Registers an HTTPS URL to receive selected payment and customer lifecycle events.",
        Updated: "2026-11-03",
        UpdatedBy: "Elena Brooks",
        AddedIn: "2026-09-01",
        Source: "docs/api/webhooks/create.mdx",
        Endpoint: new DocsEndpoint(
            Method: "POST",
            Path: "/v1/webhooks",
            RateLimit: "30 req/s",
            Idempotent: true,
            Auth: "Bearer secret key"),
        Blocks:
        [
            new DocsBlock.Heading("request-body", "Request body", 2),
            new DocsBlock.Params(
                null,
                [
                    new DocsParam("url", "string", true, "Public HTTPS URL that responds `2xx` within 10 seconds."),
                    new DocsParam("events", "string[]", true, "List of subscribed event types such as `payment.succeeded` or `payment.refunded`."),
                    new DocsParam("api_version", "string", false, "Payload schema version pinned for this endpoint.", DefaultValue: "Account default"),
                ]),
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl -X POST https://api.ferry.dev/v1/webhooks \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}" \
                          -d '{
                            "url": "https://app.acme.io/webhooks/ferry",
                            "events": ["payment.succeeded", "payment.refunded"],
                            "api_version": "{{version}}"
                          }'
                        """,
                        HighlightLines: [3, 7]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const endpoint = await ferry.webhooks.create({
                          url: "https://app.acme.io/webhooks/ferry",
                          events: ["payment.succeeded", "payment.refunded"],
                          apiVersion: "{{version}}",
                        });
                        """,
                        HighlightLines: [4]),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        endpoint = ferry.webhooks.create(
                            url="https://app.acme.io/webhooks/ferry",
                            events=["payment.succeeded", "payment.refunded"],
                            api_version="{{version}}",
                        )
                        """,
                        HighlightLines: [4]),
                ]),
        ]);

    private static DocsPage BuildListWebhooksPage() => new(
        Id: "list-webhooks",
        Title: "List webhook endpoints",
        NavLabel: "List",
        Description: "Lists configured webhook endpoints along with their delivery health and pinned API version.",
        Updated: "2026-10-20",
        UpdatedBy: "Elena Brooks",
        Source: "docs/api/webhooks/list.mdx",
        Endpoint: new DocsEndpoint(
            Method: "GET",
            Path: "/v1/webhooks",
            RateLimit: "100 req/s",
            Idempotent: true,
            Auth: "Bearer secret or restricted key"),
        Blocks:
        [
            new DocsBlock.Heading("example-request", "Example request", 2),
            new DocsBlock.Code(
                null,
                [
                    new DocsCodeSample(
                        "curl",
                        "cURL",
                        """
                        curl https://api.ferry.dev/v1/webhooks \
                          -H "Authorization: Bearer $FERRY_SECRET_KEY" \
                          -H "Ferry-Version: {{version}}"
                        """,
                        HighlightLines: [3]),
                    new DocsCodeSample(
                        "typescript",
                        "TypeScript",
                        """
                        const { data } = await ferry.webhooks.list();
                        console.log(data.length, "endpoints configured");
                        """),
                    new DocsCodeSample(
                        "python",
                        "Python",
                        """
                        webhooks = ferry.webhooks.list()
                        print(len(webhooks.data), "endpoints configured")
                        """),
                ]),
        ]);
}
