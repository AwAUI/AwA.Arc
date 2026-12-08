using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class SandTextDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-type",
            "SandText",
            new SpecialDemoItem(
                "SandText",
                "Granular sand typography: real glyph outlines poured bottom-up into 45° cellular dunes that dig under the pointer and heal back automatically.",
                static () => new SandTextShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>Demos/Type/SandText</c> (<c>Preview.axaml</c> and
/// <c>Code.axaml</c>) plus an interactive Palette &amp; Grain playground tab.
/// </summary>
public sealed partial class SandTextShowcase : Component
{
    private readonly State<string> _tab = new("preview");

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("code", "From code", activeTab == "code"),
                BuildTab("palette", "Palette & grain", activeTab == "palette"),
            ],
        };
        tabs.Attributes["data-slot"] = "sand-text-demo-tabs";

        Node stage = activeTab switch
        {
            "code" => new SandTextCodeDemoView { Key = "sand-text-code" },
            "palette" => new SandTextPaletteDemoView { Key = "sand-text-palette" },
            _ => new SandTextPreviewDemoView { Key = "sand-text-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _tab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"sand-text-demo-tab-{id}";
        return btn;
    }
}

/// <summary>
/// Official ArcGallery <c>Demos/Type/SandText/Preview.axaml</c> + <c>Preview.axaml.cs</c>:
/// bordered 24px-radius surface stage (min-height 240, max-width 720) with bottom-aligned <see cref="SandText"/>
/// at <c>FontSizeRatio = 0.18</c> and a centered <see cref="ArcSegmentedControl"/> switching between
/// <c>Mirage</c>, <c>Sandstorm</c>, and <c>Oasis</c>.
/// </summary>
public sealed partial class SandTextPreviewDemoView : Component
{
    private static readonly IReadOnlyList<SegmentedOption> WordOptions =
    [
        new("Mirage", "Mirage"),
        new("Sandstorm", "Sandstorm"),
        new("Oasis", "Oasis"),
    ];

    private readonly State<string> _word = new("Mirage");

    protected override Node Build()
    {
        string word = _word.Value;

        var surfaceStage = new Div
        {
            Class = "flex w-full items-end justify-center border border-border bg-surface",
            Style = "min-height: 240px; padding: 40px 12px 16px 12px; border-radius: 24px;",
            Children =
            [
                new SandText
                {
                    Key = "preview-sand",
                    Text = word,
                    FontSizeRatio = 0.18,
                },
            ],
        };
        surfaceStage.Attributes["data-slot"] = "sand-text-preview-stage";

        var wordsControl = new ArcSegmentedControl
        {
            Options = WordOptions,
            Value = word,
            OnValueChange = v => _word.Value = v,
            Rest = new AttributeDictionary { ["aria-label"] = "Word" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 720px;",
            Children =
            [
                surfaceStage,
                wordsControl,
                new UIText("Move the pointer through the letters to dig them; pick another word to pour it in.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}

/// <summary>
/// Official ArcGallery <c>Demos/Type/SandText/Code.axaml</c> + <c>Code.axaml.cs</c>:
/// <c>Draft deleted</c> at <c>FontSize = 44</c> with <c>Let go</c> (Secondary) and <c>Pour back</c> (Ghost)
/// buttons plus live status reporting from <see cref="SandText.OnDissolved"/> and <see cref="SandText.OnGathered"/>.
/// </summary>
public sealed partial class SandTextCodeDemoView : Component
{
    private readonly State<string> _status = new("Standing");
    private SandText? _sand;

    private void OnLetGo()
    {
        _status.Value = "Falling...";
        _sand?.Dissolve();
    }

    private void OnPourBack()
    {
        _status.Value = "Pouring...";
        _sand?.Gather();
    }

    protected override Node Build()
    {
        string status = _status.Value;

        var statusLabel = new UIText(status)
        {
            Class = "text-sm text-secondary",
            Style = "margin-left: 8px;",
        };
        statusLabel.Attributes["data-slot"] = "sand-text-code-status";

        var letGoBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            OnClick = _ => OnLetGo(),
            Rest = new AttributeDictionary { ["data-slot"] = "sand-text-code-let-go" },
            Children = [new UIText("Let go")],
        };

        var pourBackBtn = new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            OnClick = _ => OnPourBack(),
            Rest = new AttributeDictionary { ["data-slot"] = "sand-text-code-pour-back" },
            Children = [new UIText("Pour back")],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 560px;",
            Children =
            [
                new SandText
                {
                    Key = "code-sand",
                    Text = "Draft deleted",
                    FontSize = 44,
                    OnReady = s => _sand = s,
                    OnDissolved = () => _status.Value = "Gone",
                    OnGathered = () => _status.Value = "Standing",
                },
                new Div
                {
                    Class = "flex items-center justify-center gap-2",
                    Children = [letGoBtn, pourBackBtn, statusLabel],
                },
            ],
        };
    }
}

/// <summary>
/// Interactive Palette, GrainSize, and DigRadius showcase demonstrating multi-color sand grain palettes.
/// </summary>
public sealed partial class SandTextPaletteDemoView : Component
{
    private static readonly IReadOnlyList<SegmentedOption> PaletteOptions =
    [
        new("accent", "Accent"),
        new("desert", "Desert"),
        new("reef", "Reef"),
        new("ember", "Ember"),
    ];

    private static readonly IReadOnlyList<SegmentedOption> GrainOptions =
    [
        new("1.5", "1.5 px"),
        new("2", "2 px"),
        new("3", "3 px"),
    ];

    private static readonly Color[] DesertPalette =
    [
        Color.Parse("#D99B4E"),
        Color.Parse("#C47B3E"),
        Color.Parse("#E3B76B"),
        Color.Parse("#A86032"),
    ];

    private static readonly Color[] ReefPalette =
    [
        Color.Parse("#2B8A9C"),
        Color.Parse("#44B2B8"),
        Color.Parse("#1F6E8C"),
        Color.Parse("#6FD1C9"),
    ];

    private static readonly Color[] EmberPalette =
    [
        Color.Parse("#D94E3B"),
        Color.Parse("#E87A3E"),
        Color.Parse("#F2AE4B"),
        Color.Parse("#B5352F"),
    ];

    private readonly State<string> _paletteKey = new("desert");
    private readonly State<string> _grainKey = new("2");

    protected override Node Build()
    {
        string paletteKey = _paletteKey.Value;
        string grainKey = _grainKey.Value;
        IReadOnlyList<Color>? palette = paletteKey switch
        {
            "desert" => DesertPalette,
            "reef" => ReefPalette,
            "ember" => EmberPalette,
            _ => null,
        };
        double grain = grainKey switch
        {
            "1.5" => 1.5,
            "3" => 3.0,
            _ => 2.0,
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 720px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-end justify-center border border-border bg-surface",
                    Style = "min-height: 220px; padding: 36px 12px 16px 12px; border-radius: 24px;",
                    Children =
                    [
                        new SandText
                        {
                            Key = "palette-sand",
                            Text = "Dunes",
                            FontSizeRatio = 0.20,
                            GrainSize = grain,
                            DigRadius = 18.0,
                            Palette = palette,
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = PaletteOptions,
                            Value = paletteKey,
                            OnValueChange = v => _paletteKey.Value = v,
                        },
                        new ArcSegmentedControl
                        {
                            Options = GrainOptions,
                            Value = grainKey,
                            OnValueChange = v => _grainKey.Value = v,
                        },
                    ],
                },
            ],
        };
    }
}
