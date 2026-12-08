using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class DotGridDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-cursor",
            "DotGrid",
            new SpecialDemoItem(
                "DotGrid",
                "Spring-physics field of dots that bulge away from the pointer like a lens and radiate 620 px/s Gaussian click shockwave ripples behind interactive content.",
                static () => new DotGridShowcase()));
    }
}

/// <summary>
/// Faithful 3-tab official ArcGallery showcase for <see cref="DotGrid"/> recreating
/// <c>Preview.axaml</c>, <c>Hero.axaml</c>, and <c>Colors.axaml</c> 1:1.
/// </summary>
public sealed partial class DotGridShowcase : Component
{
    private static readonly SegmentedOption[] s_densityOptions =
    [
        new("14", "Dense"),
        new("22", "Default"),
        new("32", "Loose"),
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<string> _density = new("22");
    private readonly State<int> _projectClicks = new(0);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("hero", "Hero", activeTab == "hero"),
                BuildTab("colors", "Colors", activeTab == "colors"),
            ],
        };
        tabs.Attributes["data-slot"] = "dot-grid-demo-tabs";

        Node stage = activeTab switch
        {
            "hero" => BuildHeroDemo(),
            "colors" => BuildColorsDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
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
        btn.Attributes["data-slot"] = $"dot-grid-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/DotGrid/Preview.axaml</c>:
    /// 420px-tall reactive dot grid (max-width 720px) with a bottom-centred Dense/Default/Loose SegmentedControl
    /// switching <see cref="DotGrid.Gap"/> between 14, 22, and 32 px.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        string densityValue = _density.Value;
        double gap = double.Parse(densityValue, CultureInfo.InvariantCulture);

        var grid = new DotGrid
        {
            Height = 420f,
            MaxWidth = 720f,
            Gap = gap,
            Class = "w-full rounded-surface border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex h-full w-full flex-1 flex-col items-center justify-end",
                    Style = "padding-bottom: 20px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_densityOptions,
                            Value = densityValue,
                            ValueChanged = v => _density.Value = v,
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2",
            Children =
            [
                grid,
                new UIText("Move the pointer over the field and click anywhere; the switch changes the gap between dots.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/DotGrid/Hero.axaml</c>:
    /// Hero headline ("Built to be poked at"), supporting copy, and Primary/Ghost action buttons seated above a
    /// 380px-tall, 26px-gap dot grid that still responds to pointer movement and clicks over the content.
    /// </summary>
    private Node BuildHeroDemo()
    {
        int clicks = _projectClicks.Value;

        var grid = new DotGrid
        {
            Height = 380f,
            MaxWidth = 720f,
            Gap = 26.0,
            Class = "w-full rounded-surface border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 12px; max-width: 440px; padding: 24px;",
                    Children =
                    [
                        new UIText("Built to be poked at")
                        {
                            Class = "font-medium tracking-tight text-foreground text-center",
                            Style = "font-size: 36px; line-height: 1.12;",
                        },
                        new UIText("Move across the field to bend it, and click to send a ripple.")
                        {
                            Class = "text-sm text-secondary text-center leading-relaxed",
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "gap: 8px; margin-top: 8px;",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    OnClick = _ => _projectClicks.Value = _projectClicks.Peek() + 1,
                                    Children = [new UIText(clicks > 0 ? $"Started ({clicks})" : "Start a project")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ => _tab.Value = "colors",
                                    Children = [new UIText("Read the guide")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2",
            Children =
            [
                grid,
                new UIText("A hero: the headline and actions are the content; the field listens to the pointer over them too.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/DotGrid/Colors.axaml</c>:
    /// Brand colors (Border at rest, Series2 when lit), wider and stronger lens (Radius 200, Strength 24),
    /// denser 18px gap with 1.8px dot radius, edge fade disabled, ripples disabled, muted panel surface.
    /// </summary>
    private Node BuildColorsDemo()
    {
        var tokens = ArcThemeManager.Tokens;

        var grid = new DotGrid
        {
            Height = 300f,
            MaxWidth = 720f,
            Gap = 18.0,
            DotSize = 1.8,
            Radius = 200.0,
            Strength = 24.0,
            IsFadeEnabled = false,
            IsRippleEnabled = false,
            DotColor = tokens.Border,
            ActiveDotColor = tokens.Series2,
            Class = "w-full rounded-panel border border-border bg-surface-muted",
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-2",
            Children =
            [
                grid,
                new UIText("Brand colors, a wider and stronger lens, no edge fade and no ripples.")
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }
}
