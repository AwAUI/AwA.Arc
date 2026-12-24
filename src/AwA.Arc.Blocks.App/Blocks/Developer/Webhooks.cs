using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Webhooks console: endpoint list with health & delivery rate, delivery payload inspector, inline retry, and Add endpoint with signing secret.</summary>
public sealed partial class Webhooks : Component
{
    public sealed record WebhookEndpoint(string Id, string Url, double DeliveryRatePct, bool Healthy, string[] Events);
    public sealed record WebhookDelivery(string Id, string EndpointId, string EventName, int StatusCode, int LatencyMs, string Timestamp, string RequestJson, string ResponseJson);

    private readonly State<List<WebhookEndpoint>> _endpoints = new(DefaultEndpoints());
    private readonly State<List<WebhookDelivery>> _deliveries = new(DefaultDeliveries());
    private readonly State<string> _selectedEndpointId = new("ep1");
    private readonly State<string?> _selectedDeliveryId = new("d2");
    private readonly State<bool> _adding = new(false);
    private readonly State<string> _newUrl = new("https://hooks.northstar.dev/arc-events");
    private readonly State<string?> _urlError = new((string?)null);
    private readonly State<string?> _newSecret = new((string?)null);
    private readonly State<string?> _notice = new((string?)null);
    private int _seq = 3;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<WebhookEndpoint> DefaultEndpoints() =>
    [
        new("ep1", "https://api.acme.dev/webhooks/billing", 99.4, true, ["invoice.paid", "subscription.updated"]),
        new("ep2", "https://staging.acme.dev/hooks/deploys", 91.2, false, ["deploy.succeeded", "deploy.failed"]),
    ];

    private static List<WebhookDelivery> DefaultDeliveries() =>
    [
        new("d1", "ep1", "invoice.paid", 200, 118, "4m ago", "{\"event\":\"invoice.paid\",\"invoice_id\":\"inv_9412\",\"amount\":29000}", "{\"ok\":true,\"received\":true}"),
        new("d2", "ep1", "subscription.updated", 502, 2410, "18m ago", "{\"event\":\"subscription.updated\",\"plan\":\"pro\",\"seats\":14}", "{\"error\":\"bad_gateway\",\"upstream\":\"timeout\"}"),
        new("d3", "ep2", "deploy.succeeded", 200, 84, "1h ago", "{\"event\":\"deploy.succeeded\",\"release\":\"v2.4.1\"}", "{\"ok\":true}"),
        new("d4", "ep2", "deploy.failed", 500, 412, "3h ago", "{\"event\":\"deploy.failed\",\"release\":\"v2.4.0-rc3\"}", "{\"error\":\"internal_server_error\"}"),
    ];

    protected override Node Build()
    {
        var endpoints = _endpoints.Value;
        var deliveries = _deliveries.Value;
        string selectedEpId = _selectedEndpointId.Value;
        var epDeliveries = deliveries.Where(d => string.Equals(d.EndpointId, selectedEpId, StringComparison.Ordinal)).ToList();
        var activeDelivery = epDeliveries.FirstOrDefault(d => string.Equals(d.Id, _selectedDeliveryId.Value, StringComparison.Ordinal))
            ?? epDeliveries.FirstOrDefault();

        var header = BlockParts.HeaderBar(
            "Webhooks",
            endpoints.Count.ToString(CultureInfo.InvariantCulture) + " endpoints · Signed with HMAC-SHA256",
            new ArcButton
            {
                Variant = _adding.Value ? ButtonVariant.Secondary : ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => _adding.Value = !_adding.Value,
                Children = [BlockParts.Glyph(_adding.Value ? ArcIcons.X : ArcIcons.Plus, "size-3.5"), new UIText(_adding.Value ? "Close" : "Add endpoint")],
            },
            ArcIcons.Zap);

        var body = new NodeList { header };

        if (_adding.Value)
        {
            body.Add(new Div
            {
                Class = "flex items-end gap-2.5 border-b border-border-subtle bg-surface-muted/40 px-5 py-4 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex-1 min-w-[240px]",
                        Children =
                        [
                            AppBlockHelpers.FieldLabel("Endpoint URL", new ArcInput
                            {
                                Value = _newUrl.Value,
                                ValueChanged = v => { _newUrl.Value = v; _urlError.Value = null; },
                                OnSubmit = _ => AddEndpoint(),
                                Invalid = !string.IsNullOrEmpty(_urlError.Value),
                                Placeholder = "https://your-service.com/webhooks",
                                Size = ControlSize.Small,
                            }, error: _urlError.Value),
                        ],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => AddEndpoint(),
                        Children = [new UIText("Create endpoint")],
                    },
                ],
            });
        }

        if (!string.IsNullOrEmpty(_newSecret.Value))
        {
            body.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-success-subtle/30 px-5 py-3 flex-wrap",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 text-xs",
                        Children =
                        [
                            new Span { Class = "font-semibold text-success", Children = [new UIText("Signing secret:")] },
                            new Span { Class = "font-mono text-foreground", Children = [new UIText(_newSecret.Value)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new CopyButton { Text = _newSecret.Value, Label = "Copy", CopiedLabel = "Copied" },
                            new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, OnClick = _ => _newSecret.Value = null, Children = [new UIText("Done")] },
                        ],
                    },
                ],
            });
        }

        // Endpoint selector strip
        var epCards = new NodeList();
        foreach (var ep in endpoints)
        {
            string eid = ep.Id;
            bool sel = string.Equals(eid, selectedEpId, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex flex-col gap-1.5 rounded-panel border p-3.5 text-left cursor-pointer outline-none",
                    sel ? "border-accent bg-accent-subtle/25" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _selectedEndpointId.Value = eid,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Badge { Key = "h-" + eid, Variant = ep.Healthy ? BadgeVariant.Success : BadgeVariant.Warning, ShowDot = true, Children = [new UIText(ep.Healthy ? "Healthy" : "Degraded")] },
                            new Span { Class = "text-xs font-semibold tabular-nums text-foreground", Children = [new UIText(ep.DeliveryRatePct.ToString("0.0", CultureInfo.InvariantCulture) + "%")] },
                        ],
                    },
                    new Span { Class = "font-mono text-xs text-foreground truncate", Children = [new UIText(ep.Url)] },
                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(string.Join(", ", ep.Events))] },
                ],
            };
            btn.Attributes["type"] = "button";
            epCards.Add(btn);
        }

        // Deliveries list + payload inspector
        var deliveryRows = new NodeList();
        if (epDeliveries.Count == 0)
        {
            deliveryRows.Add(new Div { Class = "p-6 text-center text-xs text-muted", Children = [new UIText("No deliveries recorded yet for this endpoint.")] });
        }
        else
        {
            foreach (var d in epDeliveries)
            {
                string did = d.Id;
                bool ok = d.StatusCode is >= 200 and < 300;
                bool isSel = activeDelivery is not null && string.Equals(activeDelivery.Id, did, StringComparison.Ordinal);

                // Separate selectable button from sibling Retry button to avoid nested buttons while keeping rows keyboard-reachable.
                var selectBtn = new UIButton
                {
                    Class = "flex flex-1 items-center gap-2 min-w-0 text-left bg-transparent border-0 p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded",
                    OnClick = _ => _selectedDeliveryId.Value = did,
                    Children =
                    [
                        new Badge { Key = "code-" + did, Variant = ok ? BadgeVariant.Success : BadgeVariant.Danger, Children = [new UIText(d.StatusCode.ToString(CultureInfo.InvariantCulture))] },
                        new Span { Class = "font-mono text-xs text-foreground truncate", Children = [new UIText(d.EventName)] },
                    ],
                };
                selectBtn.Attributes["type"] = "button";
                selectBtn.Attributes["aria-pressed"] = isSel ? "true" : "false";

                deliveryRows.Add(new Div
                {
                    Class = BlockParts.Cn(
                        "arc-app-row flex items-center justify-between gap-2 border-b border-border-subtle px-4 py-2.5 last:border-b-0",
                        isSel ? "bg-accent-subtle/20" : "hover:bg-surface-muted/40"),
                    Children =
                    [
                        selectBtn,
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(d.LatencyMs.ToString(CultureInfo.InvariantCulture) + "ms · " + d.Timestamp)] },
                                !ok
                                    ? new ArcButton
                                    {
                                        Key = "retry-" + did,
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Small,
                                        OnClick = _ => RetryDelivery(did),
                                        Children = [BlockParts.Glyph(ArcIcons.RotateCw, "size-3"), new UIText("Retry")],
                                    }
                                    : new Span(),
                            ],
                        },
                    ],
                });
            }
        }

        Node inspector = activeDelivery is null
            ? new Div { Class = "rounded-panel border border-dashed border-border p-6 text-xs text-muted text-center", Children = [new UIText("Select a delivery to inspect request and response payloads.")] }
            : new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children =
                [
                    new Div { Class = "text-xs font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Request payload")] },
                    new JsonViewer { Json = activeDelivery.RequestJson, InitialExpandDepth = 2 },
                    new Div { Class = "text-xs font-semibold uppercase tracking-wide text-muted pt-1", Children = [new UIText("Response body")] },
                    new JsonViewer { Json = activeDelivery.ResponseJson, InitialExpandDepth = 2 },
                ],
            };

        body.Add(new Div
        {
            Class = "flex flex-col gap-4 p-5",
            Children =
            [
                new Div { Class = "grid grid-cols-1 sm:grid-cols-2 gap-3", Children = epCards },
                new Div
                {
                    Class = "grid grid-cols-1 lg:grid-cols-5 gap-4",
                    Children =
                    [
                        new Div { Class = "lg:col-span-2 rounded-panel border border-border overflow-hidden self-start", Children = deliveryRows },
                        new Div { Class = "lg:col-span-3", Children = [inspector] },
                    ],
                },
            ],
        });

        body.Add(new BlockAnnouncer { Message = _notice.Value });

        return BlockParts.Shell("arc-block-webhooks", Class, Rest, body);
    }

    private void AddEndpoint()
    {
        string url = _newUrl.Value.Trim();
        if (string.IsNullOrEmpty(url) || (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)))
        {
            _urlError.Value = "Enter a valid http:// or https:// endpoint URL.";
            return;
        }
        _urlError.Value = null;
        int id = ++_seq;
        string epId = "ep" + id.ToString(CultureInfo.InvariantCulture);
        var next = new List<WebhookEndpoint>(_endpoints.Value)
        {
            new(epId, url, 100.0, true, ["*"]),
        };
        _endpoints.Value = next;
        _selectedEndpointId.Value = epId;
        _adding.Value = false;
        _newSecret.Value = "whsec_arc_" + (4000 + id * 91).ToString("x6", CultureInfo.InvariantCulture) + "9e2b";
        _notice.Value = "Created webhook endpoint " + url;
    }

    private void RetryDelivery(string did)
    {
        string? targetEndpointId = null;
        var updatedDeliveries = _deliveries.Value.Select(d =>
        {
            if (!string.Equals(d.Id, did, StringComparison.Ordinal)) return d;
            targetEndpointId = d.EndpointId;
            return d with { StatusCode = 200, LatencyMs = 94, Timestamp = "Just now", ResponseJson = "{\"ok\":true,\"retried\":true}" };
        }).ToList();

        _deliveries.Value = updatedDeliveries;
        _selectedDeliveryId.Value = did;

        if (!string.IsNullOrEmpty(targetEndpointId))
        {
            var epDeliveries = updatedDeliveries.Where(d => string.Equals(d.EndpointId, targetEndpointId, StringComparison.Ordinal)).ToList();
            int total = epDeliveries.Count;
            int succeeded = epDeliveries.Count(d => d.StatusCode is >= 200 and < 300);
            double newRate = total > 0 ? Math.Round(succeeded * 100.0 / total, 1) : 100.0;
            bool healthy = newRate >= 95.0;

            _endpoints.Value = _endpoints.Value.Select(ep =>
                string.Equals(ep.Id, targetEndpointId, StringComparison.Ordinal)
                    ? ep with { DeliveryRatePct = Math.Max(ep.DeliveryRatePct, newRate), Healthy = healthy }
                    : ep).ToList();
        }

        _notice.Value = "Retried delivery succeeded with HTTP 200";
    }
}
