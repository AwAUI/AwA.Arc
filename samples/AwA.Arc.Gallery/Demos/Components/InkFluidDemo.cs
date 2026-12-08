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
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class InkFluidDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-cursor",
            "InkFluid",
            new SpecialDemoItem(
                "InkFluid",
                "Real-time 2D Eulerian stable-fluids ink surface behind content with vorticity confinement, Jacobi pressure projection, pointer velocity splats, and ambient Lissajous stir.",
                static () => new InkFluidShowcase()));
    }
}

/// <summary>
/// Official ArcGallery InkFluid showcase recreating Preview, Tuning, and EmptyState tabs 1:1.
/// </summary>
internal sealed partial class InkFluidShowcase : Component
{
    private static readonly SegmentedOption[] s_qualityOptions =
    [
        new("Low", "Low"),
        new("Medium", "Medium"),
        new("High", "High"),
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<double> _intensity = new(50.0);
    private readonly State<double> _tint = new(80.0);
    private readonly State<double> _force = new(50.0);
    private readonly State<bool> _ambient = new(true);
    private readonly State<string> _quality = new("Medium");
    private readonly State<int> _startClicks = new(0);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("tuning", "Tuning", activeTab == "tuning"),
                BuildTab("empty-state", "Empty state", activeTab == "empty-state"),
            ],
        };
        tabs.Attributes["data-slot"] = "ink-fluid-demo-tabs";

        Node stage = activeTab switch
        {
            "tuning" => BuildTuningDemo(),
            "empty-state" => BuildEmptyStateDemo(),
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
        btn.Attributes["data-slot"] = $"ink-fluid-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/InkFluid/Preview.axaml</c>:
    /// Hero typography ("Calm until you move") and two interactive buttons over a 440px-tall InkFluid canvas.
    /// </summary>
    private Node BuildPreviewDemo()
    {
        int clicks = _startClicks.Value;

        var fluid = new InkFluid
        {
            MinHeight = 440f,
            MaxWidth = 760f,
            Class = "w-full rounded-surface border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 12px; max-width: 460px; padding: 48px 24px;",
                    Children =
                    [
                        new UIText("Calm until you move")
                        {
                            Class = "font-medium tracking-tight text-foreground text-center",
                            Style = "font-size: 36px; line-height: 1.12;",
                        },
                        new UIText("Every stroke leaves a trail of ink that drifts, curls and settles back to quiet.")
                        {
                            Class = "text-sm text-secondary text-center leading-relaxed",
                        },
                        new Div
                        {
                            Class = "flex items-center justify-center",
                            Style = "gap: 8px; margin-top: 12px;",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    OnClick = _ => _startClicks.Value = _startClicks.Peek() + 1,
                                    Children = [new UIText(clicks > 0 ? $"Started ({clicks})" : "Start building")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    OnClick = _ => _tab.Value = "tuning",
                                    Children = [new UIText("See examples")],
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
                fluid,
                new UIText("Stir the ink with the pointer; leave it alone and a slow ambient stir takes over after 1.2s.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/InkFluid/Tuning.axaml</c>:
    /// Intensity, Tint, and Force sliders (0..100%), Ambient stir switch, and Low/Medium/High quality picker.
    /// </summary>
    private Node BuildTuningDemo()
    {
        double intensityPct = _intensity.Value;
        double tintPct = _tint.Value;
        double forcePct = _force.Value;
        bool ambient = _ambient.Value;
        string qualityKey = _quality.Value;
        InkFluidQuality quality = qualityKey switch
        {
            "Low" => InkFluidQuality.Low,
            "High" => InkFluidQuality.High,
            _ => InkFluidQuality.Medium,
        };

        var fluid = new InkFluid
        {
            Height = 300f,
            Intensity = intensityPct / 100.0,
            Tint = tintPct / 100.0,
            Force = forcePct / 100.0,
            IsAmbient = ambient,
            Quality = quality,
            Class = "w-full rounded-panel border border-border bg-surface",
        };

        var sliders = new Div
        {
            Class = "grid w-full grid-cols-3",
            Style = "gap: 16px;",
            Children =
            [
                BuildPercentSlider("Intensity", intensityPct, v => _intensity.Value = v),
                BuildPercentSlider("Tint", tintPct, v => _tint.Value = v),
                BuildPercentSlider("Force", forcePct, v => _force.Value = v),
            ],
        };

        var toggles = new Div
        {
            Class = "flex flex-wrap items-center justify-center",
            Style = "gap: 16px;",
            Children =
            [
                new ArcSwitch
                {
                    Label = "Ambient stir",
                    Checked = ambient,
                    CheckedChanged = v => _ambient.Value = v,
                },
                new ArcSegmentedControl
                {
                    Options = s_qualityOptions,
                    Value = qualityKey,
                    ValueChanged = v => _quality.Value = v,
                    Size = ControlSize.Small,
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Children =
            [
                new Div
                {
                    Class = "flex w-full flex-col",
                    Style = "max-width: 640px; gap: 16px;",
                    Children = [fluid, sliders, toggles],
                },
            ],
        };
    }

    private static Node BuildPercentSlider(string label, double value, Action<double> onChanged)
    {
        return new Div
        {
            Class = "flex flex-col gap-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-xs",
                    Children =
                    [
                        new UIText(label) { Class = "font-medium text-foreground" },
                        new UIText(string.Format(CultureInfo.InvariantCulture, "{0:0}%", value)) { Class = "font-mono text-muted" },
                    ],
                },
                new ArcSlider
                {
                    Min = 0.0,
                    Max = 100.0,
                    Step = 1.0,
                    Value = value,
                    ValueChanged = onChanged,
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Cursor/InkFluid/EmptyState.axaml</c>:
    /// Muted waiting screen with low intensity (0.35), zero accent tint (0), and Low grid resolution.
    /// </summary>
    private Node BuildEmptyStateDemo()
    {
        var fluid = new InkFluid
        {
            Height = 260f,
            MaxWidth = 520f,
            Intensity = 0.35,
            Tint = 0.0,
            Quality = InkFluidQuality.Low,
            Class = "w-full rounded-panel border border-border bg-surface-muted",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center justify-center text-center",
                    Style = "gap: 6px; padding: 24px;",
                    Children =
                    [
                        new UIText("Nothing here yet")
                        {
                            Class = "text-lg font-medium text-foreground text-center",
                        },
                        new UIText("New reports show up here as soon as they finish.")
                        {
                            Class = "text-sm text-secondary text-center",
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
                fluid,
                new UIText("A quiet waiting screen: neutral monochrome ink (Tint = 0, Intensity = 0.35, Low grid) kept gently alive by ambient stir.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }
}
