using System;
using System.Collections.Generic;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Interactive 4-scene empty state showcase (No Results, Empty Inbox, First Project, Offline) with tailored visuals and actions.</summary>
public sealed partial class EmptyStates : Component
{
    public sealed record EmptyScene(
        string Id,
        string TabLabel,
        string Title,
        string Description,
        string PrimaryAction,
        string SecondaryAction,
        SvgDocument Icon,
        BlockStatusTone Tone,
        string BadgeText);

    private readonly State<string> _sceneId = new("no-results");
    private readonly State<string?> _statusMessage = new((string?)null);

    public IReadOnlyList<EmptyScene> Scenes { get; set; } = DefaultScenes();
    public Action<string, string>? OnSceneAction { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<EmptyScene> DefaultScenes() =>
    [
        new("no-results", "No Results", "No matching records found",
            "We couldn't find anything matching your current search terms or active filters. Try broadening the query.",
            "Clear filters", "Browse all items", ArcIcons.Search, BlockStatusTone.Neutral, "0 matches"),
        new("empty-inbox", "Empty Inbox", "You're all caught up",
            "Every conversation and mention has been triaged. New updates will appear here as soon as they arrive.",
            "Compose message", "View archived", ArcIcons.Inbox, BlockStatusTone.Success, "Inbox zero"),
        new("first-project", "First Project", "Create your first project",
            "Organize sprints, docs, and release gates in one workspace. Start from scratch or pick a template.",
            "New project", "Import from template", ArcIcons.FolderOpen, BlockStatusTone.Accent, "Quick start"),
        new("offline", "Offline", "You appear to be offline",
            "Changes made right now are saved locally and will automatically sync as soon as your connection returns.",
            "Retry connection", "View cached data", ArcIcons.Wifi, BlockStatusTone.Warning, "Reconnecting"),
    ];

    protected override Node Build()
    {
        var scenes = Scenes ?? Array.Empty<EmptyScene>();
        var current = scenes.Count > 0 ? scenes[0] : DefaultScenes()[0];
        for (int i = 0; i < scenes.Count; i++)
        {
            if (string.Equals(scenes[i].Id, _sceneId.Value, StringComparison.Ordinal))
            {
                current = scenes[i];
                break;
            }
        }

        var segOptions = new SegmentedOption[scenes.Count];
        for (int i = 0; i < scenes.Count; i++)
        {
            segOptions[i] = new SegmentedOption(scenes[i].Id, scenes[i].TabLabel, scenes[i].Icon);
        }

        string? status = _statusMessage.Value;

        var header = BlockParts.HeaderBar(
            "Empty states",
            "Switch scenes to preview tailored empty-state illustrations and recovery actions",
            new SegmentedControl
            {
                Options = segOptions,
                Value = current.Id,
                ValueChanged = v =>
                {
                    _sceneId.Value = v;
                    _statusMessage.Value = null;
                },
                Size = ControlSize.Small,
            },
            ArcIcons.Sparkles);

        string ringClass = current.Tone switch
        {
            BlockStatusTone.Accent => "border-accent/30 bg-accent-subtle text-accent",
            BlockStatusTone.Success => "border-success/30 bg-success-subtle text-success",
            BlockStatusTone.Warning => "border-warning/30 bg-warning-subtle text-warning",
            BlockStatusTone.Danger => "border-danger/30 bg-danger-subtle text-danger",
            _ => "border-border bg-surface-muted text-secondary",
        };

        var illustration = new Div
        {
            Class = "relative flex items-center justify-center",
            Children =
            [
                new Div
                {
                    Class = BlockParts.Cn("flex size-16 items-center justify-center rounded-surface border-2 shadow-resting transition-colors", ringClass),
                    Children = [BlockParts.Glyph(current.Icon, "size-7")],
                },
            ],
        };

        var stageChildren = new NodeList
        {
            illustration,
            new Badge { Variant = BlockParts.ToBadgeVariant(current.Tone), ShowDot = true, Children = [new UIText(current.BadgeText)] },
            new Div { Class = "text-lg font-semibold tracking-tight text-foreground", Children = [new UIText(current.Title)] },
            new Div { Class = "max-w-md text-sm text-secondary leading-relaxed", Children = [new UIText(current.Description)] },
            new Div
            {
                Class = "flex items-center justify-center gap-2.5 pt-2 flex-wrap",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Medium,
                        OnClick = _ => TriggerAction(current, current.PrimaryAction),
                        Children = [new UIText(current.PrimaryAction)],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Medium,
                        OnClick = _ => TriggerAction(current, current.SecondaryAction),
                        Children = [new UIText(current.SecondaryAction)],
                    },
                ],
            },
        };

        if (!string.IsNullOrEmpty(status))
        {
            stageChildren.Add(new Div
            {
                Class = "mt-2 rounded-pill border border-border bg-surface-muted px-3 py-1 text-xs font-medium text-foreground",
                Children = [new UIText(status)],
            });
        }

        var stage = new Div
        {
            Class = "flex flex-col items-center justify-center gap-3 px-6 py-12 text-center bg-surface-raised/30",
            Children = stageChildren,
        };

        return BlockParts.Shell(
            "arc-block-empty-states",
            Class,
            Rest,
            [
                header,
                stage,
                new BlockAnnouncer { Message = status },
            ]);
    }

    private void TriggerAction(EmptyScene scene, string action)
    {
        _statusMessage.Value = scene.TabLabel + ": triggered \"" + action + "\"";
        OnSceneAction?.Invoke(scene.Id, action);
    }
}
