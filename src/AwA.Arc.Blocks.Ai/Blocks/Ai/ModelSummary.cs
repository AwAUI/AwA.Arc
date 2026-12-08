using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Compact token pricing, context window, max output, and latency summary card for an AI model.</summary>
public sealed partial class ModelSummary : Component
{
    public AiModelDescriptor? Model { get; set; }
    public string? ModelId { get; set; }
    public IReadOnlyList<AiModelDescriptor>? Models { get; set; }
    public AiModelEffort Effort { get; set; } = AiModelEffort.Medium;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var model = Model ?? AiModelCatalog.FindOrDefault(Models, ModelId);
        double latencyFactor = Effort switch
        {
            AiModelEffort.Low => 0.72,
            AiModelEffort.High => 1.55,
            _ => 1.0,
        };
        int estLatency = (int)(model.LatencyMs * latencyFactor);

        var stats = new Div
        {
            Class = "grid grid-cols-2 sm:grid-cols-4 gap-2",
            Children =
            [
                StatCell("Input", AiModelCatalog.FormatPricePerMillion(model.InputPricePerMillion)),
                StatCell("Output", AiModelCatalog.FormatPricePerMillion(model.OutputPricePerMillion)),
                StatCell("Context", AiModelCatalog.FormatTokens(model.ContextTokens) + " tok"),
                StatCell("Est. TTFT", estLatency.ToString(CultureInfo.InvariantCulture) + " ms"),
            ],
        };

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Span { Class = BlockParts.Cn("size-2.5 rounded-pill", model.ProviderDotClass) },
                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(model.Name)] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText(model.Provider)] },
                            ],
                        },
                        new Badge
                        {
                            Variant = BadgeVariant.Default,
                            Children = [new UIText(model.SupportsEffort ? $"Effort: {AiModelCatalog.EffortLabel(Effort)}" : "Fixed effort")],
                        },
                    ],
                },
                new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(model.Description)] },
                stats,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-block-model-summary",
            "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 text-foreground",
            Class,
            Rest);
    }

    private static Div StatCell(string label, string value) => new()
    {
        Class = "flex flex-col gap-0.5 rounded-control border border-border-subtle bg-surface px-3 py-2",
        Children =
        [
            new Span { Class = "text-[11px] text-muted", Children = [new UIText(label)] },
            new Span { Class = "text-xs font-semibold text-foreground tabular-nums", Children = [new UIText(value)] },
        ],
    };
}
