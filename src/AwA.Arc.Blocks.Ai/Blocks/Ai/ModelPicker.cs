using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Full model and reasoning effort picker composing <see cref="ModelPill"/>, <see cref="ModelMenu"/>, and <see cref="ModelSummary"/>.</summary>
public sealed partial class ModelPicker : Component
{
    private readonly State<string> _modelId = new(AiModelCatalog.DefaultModels[0].Id);
    private readonly State<AiModelEffort> _effort = new(AiModelEffort.Medium);
    private readonly State<bool> _menuOpen = new(true);
    private readonly State<string> _announcement = new("");

    public IReadOnlyList<AiModelDescriptor>? Models { get; set; }
    public Action<AiModelDescriptor, AiModelEffort>? OnSelectionChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var models = Models is { Count: > 0 } ? Models : AiModelCatalog.DefaultModels;
        var selected = AiModelCatalog.FindOrDefault(models, _modelId.Value);
        var effort = _effort.Value;
        bool open = _menuOpen.Value;

        var body = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-3 flex-wrap",
                Children =
                [
                    new ModelPill
                    {
                        Model = selected,
                        Effort = effort,
                        IsOpen = open,
                        OnClick = () => _menuOpen.Value = !open,
                    },
                    new Span
                    {
                        Class = "text-xs text-muted",
                        Children = [new UIText(open ? "Choose a model and effort tier below" : "Click the pill to change model")],
                    },
                ],
            },
        };

        if (open)
        {
            body.Add(new Div
            {
                Class = "grid grid-cols-1 lg:grid-cols-2 gap-4 items-start",
                Children =
                [
                    new ModelMenu
                    {
                        Models = models,
                        SelectedModelId = selected.Id,
                        Effort = effort,
                        Class = "max-w-none",
                        OnSelectModel = m =>
                        {
                            _modelId.Value = m.Id;
                            if (!m.SupportsEffort) _effort.Value = m.DefaultEffort;
                            _announcement.Value = $"Selected {m.Name}";
                            OnSelectionChanged?.Invoke(m, _effort.Peek());
                        },
                        OnEffortChanged = e =>
                        {
                            _effort.Value = e;
                            _announcement.Value = $"Reasoning effort set to {AiModelCatalog.EffortLabel(e)}";
                            OnSelectionChanged?.Invoke(selected, e);
                        },
                    },
                    new ModelSummary
                    {
                        Model = selected,
                        Effort = effort,
                    },
                ],
            });
        }
        else
        {
            body.Add(new ModelSummary
            {
                Model = selected,
                Effort = effort,
            });
        }

        body.Add(new BlockAnnouncer { Message = _announcement.Value });

        return BlockParts.Shell(
            "arc-block-model-picker",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Model picker",
                    "Choose a model, adjust reasoning effort, and inspect token cost & latency.",
                    new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(selected.Provider)] },
                    ArcIcons.Cpu),
                new Div { Class = "flex flex-col gap-4 p-5", Children = body },
            ]);
    }
}
