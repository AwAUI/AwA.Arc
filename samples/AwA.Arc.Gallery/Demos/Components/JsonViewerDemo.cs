using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="JsonViewer"/>,
/// overriding <c>"json-viewer"</c> via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class JsonViewerDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("json-viewer", BuildSpec);
    }

    private const string WebhookJson = """
        {
          "id": "evt_1Q2w3E4r5T6y7U8i",
          "type": "invoice.paid",
          "livemode": true,
          "created": 1739234800,
          "data": {
            "customer": {
              "id": "cus_Arc9842",
              "name": "Ada Lovelace",
              "email": "ada@analytical.engine",
              "roles": ["admin", "billing", "beta"]
            },
            "amount_paid": 9600,
            "currency": "usd",
            "discount": null,
            "items": [
              { "sku": "arc-pro-seat", "qty": 4, "unit_price": 2400 },
              { "sku": "priority-sla", "qty": 1, "unit_price": 0 }
            ]
          }
        }
        """;

    private const string TokensJson = """
        {
          "theme": "Arc Light",
          "colorSpace": "oklch",
          "accent": { "name": "blue", "l": 0.56, "c": 0.21, "h": 255 },
          "motion": {
            "defaultLevel": "full",
            "springs": {
              "snappy": { "stiffness": 420, "damping": 32 },
              "smooth": { "stiffness": 280, "damping": 30 }
            }
          },
          "radii": { "control": 10, "panel": 18, "pill": 9999 },
          "deprecated": null
        }
        """;

    private const string DeployJson = """
        {
          "release": "v2.14.0",
          "commit": "a7e92c1f",
          "healthy": true,
          "regions": [
            { "code": "us-east-1", "replicas": 6, "p99_ms": 14.2, "canary": false },
            { "code": "eu-west-1", "replicas": 4, "p99_ms": 19.8, "canary": true },
            { "code": "ap-northeast-1", "replicas": 4, "p99_ms": 22.4, "canary": false }
          ],
          "rollbackTarget": null
        }
        """;

    private static readonly Lazy<string> s_scale5000Json = new(BuildScale5000Json);

    private static string BuildScale5000Json()
    {
        // 1 root + 1000 objects * (1 object + 4 primitive fields) = 5,001 nodes
        var sb = new StringBuilder(128 * 1024);
        sb.Append("{\"dataset\":\"arc-telemetry-5k\",\"items\":[");
        for (int i = 0; i < 1000; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"id\":\"node-");
            sb.Append(i.ToString("D4", CultureInfo.InvariantCulture));
            sb.Append("\",\"latency\":");
            sb.Append((12 + (i * 17) % 180).ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"ok\":");
            sb.Append((i % 7 != 0) ? "true" : "false");
            sb.Append(",\"tag\":");
            sb.Append(i % 10 == 0 ? "null" : (i % 3 == 0 ? "\"edge\"" : "\"core\""));
            sb.Append('}');
        }
        sb.Append("]}");
        return sb.ToString();
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "JsonViewer",
            [
                new PlaygroundKnob(
                    "Payload",
                    PlaygroundKnobKind.Choice,
                    "Webhook",
                    Group: "Data",
                    Choices:
                    [
                        new("Webhook", "Webhook · Invoice"),
                        new("Tokens", "Design Tokens"),
                        new("Deploy", "Deployment Status"),
                        new("Scale5000", "Virtualized · 5,000 nodes"),
                    ]),
                new PlaygroundKnob("InitialExpandDepth", PlaygroundKnobKind.Number, 2, Group: "Tree", Min: 1, Max: 4, Step: 1, IsInteger: true),
                new PlaygroundKnob("ShowToolbar", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("IsPathVisible", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ShowGuides", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("IsCopyable", PlaygroundKnobKind.Switch, true, Group: "Actions"),
                new PlaygroundKnob(
                    "Density",
                    PlaygroundKnobKind.Choice,
                    "Regular",
                    Group: "Layout",
                    Choices:
                    [
                        new("Regular", "Regular (30 px rows)"),
                        new("Compact", "Compact (24 px rows)"),
                    ]),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, _) =>
            {
                string payloadKey = KnobString(values, "Payload", "Webhook");
                int depth = KnobInt(values, "InitialExpandDepth", 2);
                bool showToolbar = KnobBool(values, "ShowToolbar", true);
                bool isPathVisible = KnobBool(values, "IsPathVisible", true);
                bool showGuides = KnobBool(values, "ShowGuides", true);
                bool isCopyable = KnobBool(values, "IsCopyable", true);
                var density = ParseDensity(KnobString(values, "Density", "Regular"));
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string json = payloadKey switch
                {
                    "Tokens" => TokensJson,
                    "Deploy" => DeployJson,
                    "Scale5000" => s_scale5000Json.Value,
                    _ => WebhookJson,
                };
                int effectiveDepth = payloadKey == "Scale5000" ? Math.Max(depth, 4) : depth;
                double? viewportH = payloadKey == "Scale5000" ? 360.0 : null;

                return new Div
                {
                    Class = "w-full max-w-[640px]",
                    Children =
                    [
                        new JsonViewer
                        {
                            Key = FormattableString.Invariant($"jv-pg-{payloadKey}-{effectiveDepth}-{showToolbar}-{isPathVisible}-{showGuides}-{isCopyable}-{density}-{motion}"),
                            Json = json,
                            InitialExpandDepth = effectiveDepth,
                            ShowToolbar = showToolbar,
                            IsPathVisible = isPathVisible,
                            ShowGuides = showGuides,
                            IsCopyable = isCopyable,
                            Density = density,
                            MotionLevelOverride = motion,
                            ViewportHeight = viewportH,
                        },
                    ],
                };
            },
            values =>
            {
                int depth = KnobInt(values, "InitialExpandDepth", 2);
                bool showToolbar = KnobBool(values, "ShowToolbar", true);
                bool isPathVisible = KnobBool(values, "IsPathVisible", true);
                bool showGuides = KnobBool(values, "ShowGuides", true);
                string density = KnobString(values, "Density", "Regular");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.AppendLine("<JsonViewer");
                sb.AppendLine("    Json=\"@_payloadJson\"");
                sb.AppendLine(FormattableString.Invariant($"    InitialExpandDepth=\"{depth}\""));
                if (!showToolbar) sb.AppendLine("    ShowToolbar=\"false\"");
                if (!isPathVisible) sb.AppendLine("    IsPathVisible=\"false\"");
                if (!showGuides) sb.AppendLine("    ShowGuides=\"false\"");
                if (density == "Compact") sb.AppendLine("    Density=\"JsonViewerDensity.Compact\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                int depth = KnobInt(values, "InitialExpandDepth", 2);
                bool showToolbar = KnobBool(values, "ShowToolbar", true);
                bool isPathVisible = KnobBool(values, "IsPathVisible", true);
                bool showGuides = KnobBool(values, "ShowGuides", true);
                string density = KnobString(values, "Density", "Regular");

                var sb = new StringBuilder();
                sb.AppendLine("new JsonViewer");
                sb.AppendLine("{");
                sb.AppendLine("    Json = payloadJson,");
                sb.AppendLine(FormattableString.Invariant($"    InitialExpandDepth = {depth},"));
                if (!showToolbar) sb.AppendLine("    ShowToolbar = false,");
                if (!isPathVisible) sb.AppendLine("    IsPathVisible = false,");
                if (!showGuides) sb.AppendLine("    ShowGuides = false,");
                if (density == "Compact") sb.AppendLine("    Density = JsonViewerDensity.Compact,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive inspector",
                    "Zero-reflection JsonDocument tree with OKLCH syntax coloring, indent guide hairlines, search filtering, Expand/Collapse All, and hover copy actions.",
                    _ => new InteractiveCopyDemo(),
                    """
                    new JsonViewer
                    {
                        Json = webhookJson,
                        InitialExpandDepth = 2,
                        OnCopied = (kind, path, text) => Console.WriteLine($"{kind}: {path}"),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <JsonViewer Json="@_webhookJson" InitialExpandDepth="2" />
                    """,
                    Playground: playground),

                new ComponentDemoSection(
                    "5,000-node virtualized viewport",
                    "Flat visible-row projection with viewport windowing materializes only ~15–30 DOM rows even when all 5,000 nodes are expanded.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[640px]",
                        Children =
                        [
                            new JsonViewer
                            {
                                Json = s_scale5000Json.Value,
                                InitialExpandDepth = 4,
                                ViewportHeight = 320,
                                Density = JsonViewerDensity.Compact,
                            },
                        ],
                    },
                    """
                    new JsonViewer
                    {
                        Json = large5000NodeJson,
                        InitialExpandDepth = 4,
                        ViewportHeight = 320,
                        Density = JsonViewerDensity.Compact,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <JsonViewer Json="@_large5kJson" InitialExpandDepth="4" ViewportHeight="320" Density="JsonViewerDensity.Compact" />
                    """),

                new ComponentDemoSection(
                    "Malformed JSON error state",
                    "Gracefully catches JsonException and displays an inline accessible danger diagnostic.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[540px]",
                        Children =
                        [
                            new JsonViewer
                            {
                                Json = "{ \"accent\": \"blue\", \"broken\": [1, 2, }",
                            },
                        ],
                    },
                    """
                    new JsonViewer { Json = "{ \"broken\": [1, 2, }" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <JsonViewer Json="@("{ \"broken\": [1, 2, }")" />
                    """),
            ],
            [
                new("Json", "string", "\"{}\"", "Raw JSON text parsed via zero-reflection System.Text.Json.JsonDocument."),
                new("Value", "JsonNode?", "null", "Optional JsonNode input (takes precedence over Json)."),
                new("Element", "JsonElement?", "null", "Optional JsonElement input (cloned safely)."),
                new("RootName", "string", "\"$\"", "Root prefix used for JSONPath formatting (e.g. $.user.roles[0])."),
                new("InitialExpandDepth", "int", "2", "Tree nesting depth expanded automatically on initial load."),
                new("DefaultExpandDepth", "int?", "null", "TKCode.Arc alias overriding InitialExpandDepth when set."),
                new("ShowToolbar", "bool", "true", "Displays the search box and Expand All / Collapse All toolbar."),
                new("IsSearchable", "bool", "true", "Enables instant case-insensitive key & value search with match count."),
                new("FilterMatchesOnly", "bool", "true", "Preserves matching nodes and ancestor paths while filtering out non-matches."),
                new("IsCopyable", "bool", "true", "Shows hover Copy-Value and Copy-JSON-Path actions with Copy → Check confirmation."),
                new("IsPathVisible", "bool", "true", "Displays the bottom active JSON path bar with type badge and copy button."),
                new("ShowGuides", "bool", "true", "Draws 1px vertical indent guide hairlines with active-branch highlighting."),
                new("Density", "JsonViewerDensity?", "null", "Regular (30 px) or Compact (24 px) row height density."),
                new("Virtualized", "bool", "true", "Enables viewport row virtualization above VirtualizationThreshold."),
                new("ViewportHeight", "double?", "null", "Explicit scrollable viewport height in px (defaults to MaxTreeHeight)."),
                new("OnCopied", "Action<JsonViewerCopyKind, string, string>?", "null", "Callback fired with (kind, path, copiedText) on copy."),
                new("OnRowSelected", "Action<string, JsonViewerValueType>?", "null", "Callback fired when the active row changes."),
            ],
            Guidance: "Keep Virtualized enabled for large payloads (1,000+ nodes) so only visible viewport rows are materialized. Use InitialExpandDepth = 1 or 2 for clean initial scannability.");
    }

    private sealed partial class InteractiveCopyDemo : Component
    {
        private readonly State<string> _lastCopy = new("Hover any row to copy its value or JSON path.");

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[640px] flex-col gap-2",
                Children =
                [
                    new JsonViewer
                    {
                        Json = WebhookJson,
                        InitialExpandDepth = 2,
                        OnCopied = (kind, path, text) =>
                        {
                            string preview = text.Length > 48 ? text.Substring(0, 48) + "…" : text;
                            _lastCopy.Value = $"Copied {kind.ToString().ToLowerInvariant()} at {path}: {preview}";
                        },
                    },
                    new UIText(_lastCopy.Value)
                    {
                        Class = "font-mono text-xs text-muted px-1 truncate",
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string key, int fallback)
    {
        if (!values.TryGetValue(key, out var v)) return fallback;
        return v switch
        {
            int i => i,
            double d => (int)Math.Round(d),
            float f => (int)Math.Round(f),
            _ => fallback,
        };
    }

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static JsonViewerDensity ParseDensity(string value)
        => string.Equals(value, "Compact", StringComparison.OrdinalIgnoreCase)
            ? JsonViewerDensity.Compact
            : JsonViewerDensity.Regular;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
