using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Compact trigger pill displaying the active AI model, provider dot, and reasoning effort badge.</summary>
public sealed partial class ModelPill : Component
{
    public AiModelDescriptor? Model { get; set; }
    public string? ModelId { get; set; }
    public IReadOnlyList<AiModelDescriptor>? Models { get; set; }
    public AiModelEffort Effort { get; set; } = AiModelEffort.Medium;
    public bool ShowEffort { get; set; } = true;
    public bool IsOpen { get; set; }
    public Action? OnClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var model = Model ?? AiModelCatalog.FindOrDefault(Models, ModelId);
        var children = new NodeList
        {
            new Span { Class = BlockParts.Cn("size-2 shrink-0 rounded-pill", model.ProviderDotClass) },
            new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(model.ShortName)] },
        };

        if (ShowEffort && model.SupportsEffort)
        {
            children.Add(new Span
            {
                Class = "rounded-pill border border-border-subtle bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-secondary",
                Children = [new UIText(AiModelCatalog.EffortLabel(Effort))],
            });
        }

        children.Add(BlockParts.Glyph(IsOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5 text-muted shrink-0"));

        var btn = new UIButton
        {
            OnClick = OnClick is null ? null : _ => OnClick(),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-expanded"] = IsOpen ? "true" : "false";

        return BlockParts.Style(
            btn,
            "arc-block-model-pill",
            "arc-block-pill inline-flex h-8 items-center gap-2 rounded-pill border border-border bg-surface-raised px-3 text-foreground shadow-resting hover:border-border-strong hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }
}
