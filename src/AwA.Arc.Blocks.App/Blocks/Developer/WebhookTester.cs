using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSelect = AwA.Arc.Select;
using ArcTextarea = AwA.Arc.Textarea;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Interactive webhook tester: event type picker, editable JSON payload, signed test send flow, response inspector, and retry list.</summary>
public sealed partial class WebhookTester : Component
{
    private sealed record TestDelivery(string Id, string EventType, int StatusCode, int LatencyMs, string Signature, string ResponseBody);

    private readonly State<string> _eventType = new("invoice.paid");
    private readonly State<string> _payload = new("{\n  \"id\": \"evt_01J9A4\",\n  \"type\": \"invoice.paid\",\n  \"data\": { \"customer\": \"acme_studio\", \"amount_usd\": 290 }\n}");
    private readonly State<int> _stage = new(0); // 0=idle, 1=signed, 2=sent, 3=responded
    private readonly State<List<TestDelivery>> _history = new(
    [
        new("td1", "deploy.succeeded", 200, 78, "sha256=8f2a...19c0", "{\"ok\":true,\"ack\":\"evt_01J99F\"}"),
        new("td2", "invoice.payment_failed", 500, 312, "sha256=4b1e...77d2", "{\"error\":\"downstream_timeout\"}"),
    ]);
    private int _seq = 3;

    public string EndpointUrl { get; set; } = "https://api.acme.dev/webhooks/arc";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string eventType = _eventType.Value;
        int stage = _stage.Value;
        var history = _history.Value;
        var latest = history.FirstOrDefault();

        var header = BlockParts.HeaderBar(
            "Webhook tester",
            "Target: " + EndpointUrl,
            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("HMAC-SHA256")] },
            ArcIcons.SendHorizontal);

        var eventPicker = AppBlockHelpers.FieldLabel("Event type", new ArcSelect
        {
            Value = eventType,
            ValueChanged = v =>
            {
                _eventType.Value = v;
                _payload.Value = "{\n  \"id\": \"evt_01J9A" + _seq.ToString(CultureInfo.InvariantCulture) + "\",\n  \"type\": \"" + v + "\",\n  \"data\": { \"workspace\": \"acme_studio\", \"live\": false }\n}";
            },
            Size = ControlSize.Small,
            Options =
            [
                new("invoice.paid", "invoice.paid"),
                new("subscription.updated", "subscription.updated"),
                new("deploy.succeeded", "deploy.succeeded"),
                new("member.invited", "member.invited"),
            ],
        });

        var stageSteps = new StepItem[]
        {
            new("Signed", "X-Arc-Signature", stage >= 1 ? StepStatus.Completed : StepStatus.Pending),
            new("Sent", "POST HTTPS", stage >= 2 ? StepStatus.Completed : StepStatus.Pending),
            new("Response", latest is not null && stage >= 3 ? "HTTP " + latest.StatusCode.ToString(CultureInfo.InvariantCulture) : "Awaiting", stage >= 3 ? StepStatus.Completed : StepStatus.Pending),
        };

        var leftCol = new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                eventPicker,
                AppBlockHelpers.FieldLabel("JSON payload", new ArcTextarea
                {
                    Value = _payload.Value,
                    ValueChanged = v => _payload.Value = v,
                    Rows = 6,
                    Class = "font-mono text-xs",
                }),
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Span { Class = "font-mono text-[11px] text-muted", Children = [new UIText("Header: X-Arc-Signature: t=17700192,v1=...")] },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            OnClick = _ => SendTestEvent(),
                            Children = [BlockParts.Glyph(ArcIcons.Send, "size-3.5"), new UIText("Send signed test event")],
                        },
                    ],
                },
            ],
        };

        var recentRows = new NodeList();
        foreach (var item in history)
        {
            string tid = item.Id;
            bool ok = item.StatusCode is >= 200 and < 300;
            recentRows.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 border-b border-border-subtle py-2 last:border-b-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 min-w-0",
                        Children =
                        [
                            new Badge { Key = "st-" + tid, Variant = ok ? BadgeVariant.Success : BadgeVariant.Danger, Children = [new UIText(item.StatusCode.ToString(CultureInfo.InvariantCulture))] },
                            new Span { Class = "font-mono text-xs text-foreground truncate", Children = [new UIText(item.EventType)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 shrink-0",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(item.LatencyMs.ToString(CultureInfo.InvariantCulture) + "ms")] },
                            !ok
                                ? new ArcButton
                                {
                                    Key = "rt-" + tid,
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => RetryItem(tid),
                                    Children = [BlockParts.Glyph(ArcIcons.RotateCw, "size-3"), new UIText("Retry")],
                                }
                                : new Span(),
                        ],
                    },
                ],
            });
        }

        var rightCol = new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "rounded-panel border border-border bg-surface-muted/30 p-3.5",
                    Children = [new Stepper { Steps = stageSteps, ActiveIndex = Math.Max(0, stage - 1) }],
                },
                latest is not null
                    ? new Div
                    {
                        Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-3.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Latest response")] },
                                    new Span { Class = "font-mono text-[11px] text-muted", Children = [new UIText(latest.LatencyMs.ToString(CultureInfo.InvariantCulture) + "ms · " + latest.Signature)] },
                                ],
                            },
                            new JsonViewer { Json = latest.ResponseBody, InitialExpandDepth = 2 },
                        ],
                    }
                    : new Div(),
                new Div
                {
                    Class = "flex flex-col rounded-panel border border-border bg-surface p-3.5",
                    Children =
                    [
                        new Div { Class = "text-xs font-semibold uppercase tracking-wide text-muted pb-1.5", Children = [new UIText("Recent test deliveries")] },
                        new Div { Class = "flex flex-col", Children = recentRows },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-webhook-tester",
            Class,
            Rest,
            [
                header,
                new Div { Class = "grid grid-cols-1 lg:grid-cols-2 gap-5 p-5", Children = [leftCol, rightCol] },
                new BlockAnnouncer { Message = stage == 3 && latest is not null ? "Test webhook returned HTTP " + latest.StatusCode.ToString(CultureInfo.InvariantCulture) : null },
            ]);
    }

    private void SendTestEvent()
    {
        int id = ++_seq;
        string sig = "sha256=" + (0x7a10 + id * 37).ToString("x4", CultureInfo.InvariantCulture) + "...e94a";
        var item = new TestDelivery(
            "td" + id.ToString(CultureInfo.InvariantCulture),
            _eventType.Value,
            200,
            64 + (id * 11) % 45,
            sig,
            "{\"ok\":true,\"event\":\"" + _eventType.Value + "\",\"verified\":true}");
        var next = new List<TestDelivery>(_history.Value.Count + 1) { item };
        next.AddRange(_history.Value);
        _history.Value = next;
        _stage.Value = 3;
    }

    private void RetryItem(string tid)
    {
        _history.Value = _history.Value.Select(h =>
            string.Equals(h.Id, tid, StringComparison.Ordinal)
                ? h with { StatusCode = 200, LatencyMs = 82, ResponseBody = "{\"ok\":true,\"retried\":true}" }
                : h).ToList();
        _stage.Value = 3;
    }
}
