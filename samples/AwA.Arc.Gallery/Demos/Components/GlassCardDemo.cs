using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSlider = AwA.Arc.Slider;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class GlassCardDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-glass",
            "GlassCard",
            new SpecialDemoItem(
                "GlassCard",
                "Refractive frosted-glass container with real backdrop blur, directional 1px specular rim, pointer sheen, 3D tilt, and NoBackdrop fallback.",
                static () => new GlassCardShowcase()));
    }
}

/// <summary>
/// Official ArcGallery GlassCard showcase recreating Preview (Tidewater), TiltSignal, and NoBackdrop tabs.
/// </summary>
internal sealed partial class GlassCardShowcase : Component
{
    private readonly State<string> _tab = new("preview");
    private readonly State<double> _tiltX = new(0.6);
    private readonly State<double> _tiltY = new(-0.4);
    private readonly State<bool> _saved = new(false);
    private readonly State<bool> _shared = new(false);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("tilt", "Tilt signal", activeTab == "tilt"),
                BuildTab("no-backdrop", "No backdrop", activeTab == "no-backdrop"),
            ],
        };
        tabs.Attributes["data-slot"] = "glass-card-demo-tabs";

        Node stage = activeTab switch
        {
            "tilt" => BuildTiltSignalDemo(),
            "no-backdrop" => BuildNoBackdropDemo(),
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
        btn.Attributes["data-slot"] = $"glass-card-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassCard/Preview.axaml</c>:
    /// Tidewater #1E2A4A -> #3B2F5C -> #0F3B45 backdrop with coral/turquoise/amber orbs and 72px "Tidewater" type
    /// behind a centered 320px GlassCard (MaxTilt = 6).
    /// </summary>
    private Node BuildPreviewDemo()
    {
        bool saved = _saved.Value;
        bool shared = _shared.Value;

        var card = new GlassCard
        {
            Width = 320f,
            MaxTilt = 6.0,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 10px;",
                    Children =
                    [
                        new UIText("Evening swim")
                        {
                            Class = "font-semibold text-foreground",
                            Style = "font-size: 20px; line-height: 1.25;",
                        },
                        new UIText("Low tide at 18:40. The north cove stays calm until dark, with water at 19°C.")
                        {
                            Class = "text-sm text-foreground leading-relaxed",
                            Style = "opacity: 0.8;",
                        },
                        new Div
                        {
                            Class = "flex items-center",
                            Style = "gap: 8px; margin-top: 6px;",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _saved.Value = !_saved.Peek(),
                                    Children = [new UIText(saved ? "Spot saved" : "Save spot")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    OnClick = _ => _shared.Value = !_shared.Peek(),
                                    Children = [new UIText(shared ? "Link copied" : "Share")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden",
                    Style = "height: 380px; border-radius: 14px; background: linear-gradient(135deg, #1E2A4A 0%, #3B2F5C 55%, #0F3B45 100%);",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 60px; top: 40px; width: 220px; height: 220px; border-radius: 9999px; background: #F28C6B;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 420px; top: 150px; width: 260px; height: 260px; border-radius: 9999px; background: #5DC8C0;",
                        },
                        new Div
                        {
                            Class = "pointer-events-none absolute",
                            Style = "left: 300px; top: -60px; width: 160px; height: 160px; border-radius: 9999px; background: #F5D46A;",
                        },
                        new UIText("Tidewater")
                        {
                            Class = "pointer-events-none absolute font-bold select-none",
                            Style = "left: 40px; top: 268px; font-size: 72px; line-height: 1; color: #F4EFE6;",
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children = [card],
                        },
                    ],
                },
                new UIText("Move the pointer across the frosted glass card to shift the 1px specular rim, radial sheen, and 6° perspective tilt.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassCard/TiltSignal.axaml</c>:
    /// warm cream-to-peach backdrop with teal rounded square, vermilion &amp; indigo circles,
    /// centered 280px GlassCard (MaxTilt = 10) driven by Tilt X / Tilt Y sliders when pointer is outside.
    /// </summary>
    private Node BuildTiltSignalDemo()
    {
        double tx = _tiltX.Value;
        double ty = _tiltY.Value;

        var card = new GlassCard
        {
            Width = 280f,
            MaxTilt = 10.0,
            Tilt = new Point((float)tx, (float)ty),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 6px;",
                    Children =
                    [
                        new UIText("Studio pass")
                        {
                            Class = "font-semibold text-foreground",
                            Style = "font-size: 18px; line-height: 1.25;",
                        },
                        new UIText("Ines Varga · Level 3 · Room B")
                        {
                            Class = "text-sm text-foreground",
                            Style = "opacity: 0.8;",
                        },
                    ],
                },
            ],
        };

        var stage = new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 300px; border-radius: 14px; background: linear-gradient(45deg, #F3E3C7 0%, #E9B8A6 100%);",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 80px; top: 60px; width: 180px; height: 180px; border-radius: 24px; background: #2F6F73;",
                },
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 380px; top: 20px; width: 200px; height: 200px; border-radius: 9999px; background: #D9573B;",
                },
                new Div
                {
                    Class = "pointer-events-none absolute",
                    Style = "left: 250px; top: 180px; width: 120px; height: 120px; border-radius: 9999px; background: #3C3A6E;",
                },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children = [card],
                },
            ],
        };

        var controls = new Div
        {
            Class = "grid w-full grid-cols-2",
            Style = "max-width: 520px; gap: 24px;",
            Children =
            [
                BuildTiltSlider("Tilt X", tx, v => _tiltX.Value = v),
                BuildTiltSlider("Tilt Y", ty, v => _tiltY.Value = v),
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "gap: 16px;",
            Children = [stage, controls],
        };
    }

    private static Node BuildTiltSlider(string label, double value, Action<double> onChanged)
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
                        new UIText(value.ToString("0.00", CultureInfo.InvariantCulture)) { Class = "font-mono text-muted" },
                    ],
                },
                new ArcSlider
                {
                    Min = -1.0,
                    Max = 1.0,
                    Step = 0.05,
                    Value = value,
                    ValueChanged = onChanged,
                },
            ],
        };
    }

    /// <summary>
    /// Faithful 1:1 recreation of ArcGallery <c>Demos/Glass/GlassCard/NoBackdrop.axaml</c>:
    /// translucent FallbackTint pane with crisp unblurred color stripes showing through behind it.
    /// </summary>
    private Node BuildNoBackdropDemo()
    {
        var card = new GlassCard
        {
            Width = 300f,
            NoBackdrop = true,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 6px;",
                    Children =
                    [
                        new UIText("Release notes")
                        {
                            Class = "font-semibold text-foreground",
                            Style = "font-size: 18px; line-height: 1.25;",
                        },
                        new UIText("Version 4.2 is ready to install.")
                        {
                            Class = "text-sm text-foreground",
                            Style = "opacity: 0.8;",
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden bg-surface-muted",
                    Style = "height: 220px; border-radius: 14px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                            Style = "top: 0; bottom: 0; gap: 14px;",
                            Children =
                            [
                                new Div { Style = "height: 18px; width: 100%; background: #4C7DD9;" },
                                new Div { Style = "height: 18px; width: 100%; background: #E3A63B;" },
                                new Div { Style = "height: 18px; width: 100%; background: #47A57A;" },
                                new Div { Style = "height: 18px; width: 100%; background: #C8506B;" },
                            ],
                        },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children = [card],
                        },
                    ],
                },
                new UIText("NoBackdrop disables compositor blur and uses the higher-opacity translucent fallback tint so stripes behind show through sharp.")
                {
                    Class = "text-xs text-muted",
                },
            ],
        };
    }
}
