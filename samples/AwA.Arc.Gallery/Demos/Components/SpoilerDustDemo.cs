using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSlider = AwA.Arc.Slider;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class SpoilerDustDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-playful",
            "SpoilerDust",
            new SpecialDemoItem(
                "SpoilerDust",
                "Shimmering drifting particle dust concealing inline/block text and frosted media cards, parting around the pointer and blowing outward on tap.",
                static () => new SpoilerDustShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>Demos/Playful/SpoilerDust/Preview.axaml</c> plus an
/// interactive Tuning playground for <see cref="SpoilerDust"/> density, speed, pause, toggleable, and color tinting.
/// </summary>
public sealed partial class SpoilerDustShowcase : Component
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
                BuildTab("tuning", "Tuning", activeTab == "tuning"),
            ],
        };
        tabs.Attributes["data-slot"] = "spoiler-dust-demo-tabs";

        Node stage = activeTab == "tuning"
            ? new SpoilerDustTuningView { Key = "sd-tuning" }
            : new SpoilerDustPreviewView { Key = "sd-preview" };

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
        btn.Attributes["data-slot"] = $"spoiler-dust-demo-tab-{id}";
        return btn;
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>SpoilerDustPreviewDemo</c> (<c>Preview.axaml</c> +
/// <c>Preview.axaml.cs</c>): inline PIN &amp; Wi-Fi spoilers, block ending spoiler with hint pill, frosted Aurora
/// media card spoiler, live revealed counter, and Reveal all / Hide all actions.
/// </summary>
public sealed partial class SpoilerDustPreviewView : Component
{
    private readonly State<int> _revealedCount = new(0);
    private readonly SpoilerDust?[] _controllers = new SpoilerDust?[4];
    private readonly bool[] _revealedFlags = new bool[4];

    private void RegisterController(int index, SpoilerDust controller)
    {
        _controllers[index] = controller;
        _revealedFlags[index] = controller.EffectiveIsRevealed;
    }

    private void HandleRevealedChanged(int index, bool revealed)
    {
        _revealedFlags[index] = revealed;
        int count = 0;
        for (int i = 0; i < _revealedFlags.Length; i++)
        {
            if (_revealedFlags[i])
            {
                count++;
            }
        }
        _revealedCount.Value = count;
    }

    private void RevealAll()
    {
        for (int i = 0; i < _controllers.Length; i++)
        {
            _controllers[i]?.Reveal();
        }
    }

    private void HideAll()
    {
        for (int i = 0; i < _controllers.Length; i++)
        {
            _controllers[i]?.Hide();
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        int revealed = _revealedCount.Value;
        double panelRadius = tokens.RadiusPanel;

        var textCard = new Div
        {
            Class = "flex w-full flex-col rounded-panel border border-border bg-surface shadow-resting",
            Style = "padding: 20px; gap: 14px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 2px;",
                    Children =
                    [
                        new UIText("Text mode · inline & block")
                        {
                            Class = "text-sm font-semibold text-foreground",
                        },
                        new UIText("Content keeps its exact layout box so revealing never shifts surrounding copy.")
                        {
                            Class = "text-xs text-secondary",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center",
                    Style = "column-gap: 6px; row-gap: 6px;",
                    Children =
                    [
                        new UIText("Front gate PIN:")
                        {
                            Class = "text-sm text-secondary",
                        },
                        new SpoilerDust
                        {
                            Label = "gate PIN",
                            ControllerRef = c => RegisterController(0, c),
                            OnRevealedChanged = r => HandleRevealedChanged(0, r),
                            Children =
                            [
                                new UIText("4829#")
                                {
                                    Class = "font-mono text-sm font-semibold text-foreground",
                                },
                            ],
                        },
                        new UIText("· Wi-Fi key:")
                        {
                            Class = "text-sm text-secondary",
                        },
                        new SpoilerDust
                        {
                            Label = "Wi-Fi password",
                            ControllerRef = c => RegisterController(1, c),
                            OnRevealedChanged = r => HandleRevealedChanged(1, r),
                            Children =
                            [
                                new UIText("cedar-ridge-99")
                                {
                                    Class = "font-mono text-sm font-semibold text-foreground",
                                },
                            ],
                        },
                    ],
                },
                new SpoilerDust
                {
                    Label = "finale ending",
                    Hint = "Tap to reveal ending",
                    Class = "flex w-full",
                    ControllerRef = c => RegisterController(2, c),
                    OnRevealedChanged = r => HandleRevealedChanged(2, r),
                    Children =
                    [
                        new UIText("The lighthouse keeper was the narrator's future self all along, leaving signal notes across three timelines.")
                        {
                            Class = "text-sm text-foreground",
                            Style = "line-height: 21px;",
                        },
                    ],
                },
            ],
        };

        var auroraArt = new DrawingSurface(PaintAuroraScene)
        {
            Height = 200f,
            Class = "block w-full",
            Style = "height: 200px; width: 100%;",
        };
        auroraArt.Attributes["aria-hidden"] = "true";

        var mediaCardContent = new Div
        {
            Class = "flex w-full flex-col overflow-hidden border border-border bg-surface",
            Style = FormattableString.Invariant($"border-radius: {panelRadius:0.##}px;"),
            Children =
            [
                auroraArt,
                new Div
                {
                    Class = "flex w-full items-center justify-between",
                    Style = "padding: 12px 16px; gap: 12px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 2px;",
                            Children =
                            [
                                new UIText("Aurora over North Ridge")
                                {
                                    Class = "text-sm font-semibold text-foreground",
                                },
                                new UIText("Episode 8 closing frame · tap again to settle dust back")
                                {
                                    Class = "text-xs text-secondary",
                                },
                            ],
                        },
                        new AwAUI.UI.Svg(ArcIcons.Eye)
                        {
                            Class = "size-4 shrink-0 text-muted pointer-events-none",
                        },
                    ],
                },
            ],
        };

        var mediaSection = new Div
        {
            Class = "flex w-full flex-col",
            Style = "gap: 8px;",
            Children =
            [
                new UIText("Media mode · frosted card veil")
                {
                    Class = "text-sm font-semibold text-foreground",
                },
                new SpoilerDust
                {
                    Mode = SpoilerDustMode.Media,
                    Label = "finale artwork",
                    Hint = "Tap to reveal photo",
                    BlurRadius = 12.0,
                    CornerRadius = panelRadius,
                    ControllerRef = c => RegisterController(3, c),
                    OnRevealedChanged = r => HandleRevealedChanged(3, r),
                    Children = [mediaCardContent],
                },
            ],
        };

        var footerBar = new Div
        {
            Class = "flex w-full items-center justify-between",
            Style = "gap: 12px;",
            Children =
            [
                new UIText(FormattableString.Invariant($"{revealed} of 4 spoilers revealed"))
                {
                    Id = "demo-spoiler-status",
                    Class = "text-xs text-muted",
                },
                new Div
                {
                    Class = "flex items-center",
                    Style = "gap: 8px;",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = revealed >= 4,
                            OnClick = _ => RevealAll(),
                            Children = [new UIText("Reveal all")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Disabled = revealed == 0,
                            OnClick = _ => HideAll(),
                            Children = [new UIText("Hide all")],
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "max-width: 560px; gap: 16px;",
            Children = [textCard, mediaSection, footerBar],
        };
    }

    /// <summary>
    /// Faithful 1:1 port of <c>PhotosDemoArt.Scene(9, ...)</c> ("Aurora"): night sky gradient, 90 deterministic stars,
    /// three translucent emerald aurora ribbons, glowing aurora moon, and three layered mountain ridges.
    /// </summary>
    internal static void PaintAuroraScene(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w < 2f || h < 2f)
        {
            return;
        }

        const int seed = 9;
        Color skyTop = Color.FromRgb(0x06, 0x18, 0x2A);
        Color skyBottom = Color.FromRgb(0x0F, 0x3C, 0x4C);
        Color aurora = Color.FromRgb(0x9E, 0xF0, 0xC9);
        Color farRidge = Color.FromRgb(0x17, 0x3B, 0x4F);
        Color midRidge = Color.FromRgb(0x10, 0x29, 0x3A);
        Color nearRidge = Color.FromRgb(0x0A, 0x1C, 0x29);
        Color ground = Color.FromRgb(0x07, 0x14, 0x20);

        float horizon = h * 0.62f;
        var skyGrad = new LinearGradientBrush(
            new Point(w * 0.5f, 0f),
            new Point(w * 0.5f, horizon + 2f),
            [new GradientStop(0f, skyTop), new GradientStop(1f, skyBottom)]);
        dc.FillRect(new Rect(0f, 0f, w, horizon + 2f), new Paint(skyGrad));

        // 90 deterministic stars
        Color starCol = new(1f, 1f, 1f, 0.8f);
        for (int i = 0; i < 90; i++)
        {
            float r = (float)(0.6 + Noise(seed, i * 3) * 1.6);
            float sx = (float)(Noise(seed, i) * w);
            float sy = (float)(Noise(seed, i + 500) * horizon * 0.8);
            dc.FillCircle(new Point(sx, sy), r, starCol);
        }

        // 3 flowing Aurora ribbons
        for (int band = 0; band < 3; band++)
        {
            var pb = new PathBuilder();
            pb.MoveTo(0f, h * (0.22f + band * 0.06f));
            for (int s = 0; s <= 24; s++)
            {
                float x = w * s / 24f;
                float y = h * (0.18f + band * 0.07f) + MathF.Sin((x / w) * 7f + band) * h * 0.05f;
                pb.LineTo(x, y);
            }
            pb.LineTo(w, h * (0.42f + band * 0.04f));
            pb.LineTo(0f, h * (0.42f + band * 0.04f));
            pb.Close();
            dc.FillPath(pb.ToPath(), ArcColor.WithOpacity(aurora, 0.16 - band * 0.03));
        }

        // Glowing moon/aurora orb
        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point((float)(w * (0.28 + Noise(seed, 7) * 0.44)), h * 0.12f);
        dc.FillCircle(sunCenter, sunRadius * 1.9f, ArcColor.WithOpacity(aurora, 0.28));
        dc.FillCircle(sunCenter, sunRadius, aurora);

        // Layered mountain ridges
        PaintRidge(dc, w, horizon, h * 0.26f, farRidge, seed, 0, 9);
        PaintRidge(dc, w, horizon + h * 0.04f, h * 0.20f, midRidge, seed, 1, 7);
        PaintRidge(dc, w, horizon + h * 0.12f, h * 0.16f, nearRidge, seed, 2, 5);
        dc.FillRect(new Rect(0f, horizon + h * 0.24f, w, h), ground);
    }

    private static void PaintRidge(DrawingContext dc, float w, float baseY, float amplitude, Color color, int seed, int layer, int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float x = w * i / peaks;
            float y = (float)(baseY - amplitude * (0.25 + Noise(seed * 7 + layer, i) * 0.75) * (i % 2 == 0 ? 1.0 : 0.55));
            pb.LineTo(x, y);
        }
        pb.LineTo(w, baseY + amplitude * 3f);
        pb.LineTo(0f, baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }
}

/// <summary>
/// Interactive tuning playground exposing <see cref="SpoilerDust.Density"/>, <see cref="SpoilerDust.Speed"/>,
/// <see cref="SpoilerDust.IsPaused"/>, <see cref="SpoilerDust.IsToggleable"/>, and <see cref="SpoilerDust.ParticleColor"/>.
/// </summary>
public sealed partial class SpoilerDustTuningView : Component
{
    private readonly State<double> _density = new(1.0);
    private readonly State<double> _speed = new(1.0);
    private readonly State<bool> _paused = new(false);
    private readonly State<bool> _toggleable = new(true);
    private readonly State<int> _paletteIndex = new(0);

    private static readonly (string Name, Color? Color)[] s_palettes =
    [
        ("Theme", null),
        ("Amber", Color.FromRgb(0xD9, 0x77, 0x06)),
        ("Cyan", Color.FromRgb(0x0E, 0xA5, 0xE9)),
        ("Rose", Color.FromRgb(0xE1, 0x1D, 0x48)),
    ];

    protected override Node Build()
    {
        double density = _density.Value;
        double speed = _speed.Value;
        bool paused = _paused.Value;
        bool toggleable = _toggleable.Value;
        int paletteIdx = _paletteIndex.Value;
        Color? particleColor = s_palettes[paletteIdx].Color;

        var swatchButtons = new NodeList(s_palettes.Length);
        for (int i = 0; i < s_palettes.Length; i++)
        {
            int idx = i;
            bool selected = idx == paletteIdx;
            var btn = new UIButton
            {
                Class = selected
                    ? "inline-flex h-7 items-center rounded-pill bg-foreground px-3 text-xs font-medium text-background cursor-pointer outline-none"
                    : "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => _paletteIndex.Value = idx,
                Children = [new UIText(s_palettes[idx].Name)],
            };
            btn.Attributes["type"] = "button";
            swatchButtons.Add(btn);
        }

        return new Div
        {
            Class = "flex w-full flex-col rounded-panel border border-border bg-surface shadow-resting",
            Style = "max-width: 560px; padding: 20px; gap: 16px;",
            Children =
            [
                new SpoilerDust
                {
                    Label = "custom secret",
                    Hint = "Tap or hover to stir dust",
                    Density = density,
                    Speed = speed,
                    IsPaused = paused,
                    IsToggleable = toggleable,
                    ParticleColor = particleColor,
                    Class = "flex w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex w-full flex-col",
                            Style = "padding: 12px 14px; gap: 4px;",
                            Children =
                            [
                                new UIText("Expedition coordinates · Sector 7G")
                                {
                                    Class = "font-mono text-sm font-semibold text-foreground",
                                },
                                new UIText("68.4385° N, 17.4273° E — follow the cairns past the second ridge before dusk.")
                                {
                                    Class = "text-sm text-secondary",
                                    Style = "line-height: 20px;",
                                },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "grid w-full grid-cols-2",
                    Style = "gap: 16px;",
                    Children =
                    [
                        BuildSlider("Density", density, 0.25, 2.0, 0.05, v => _density.Value = v),
                        BuildSlider("Speed", speed, 0.0, 2.5, 0.1, v => _speed.Value = v),
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between",
                    Style = "gap: 12px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center",
                            Style = "gap: 16px;",
                            Children =
                            [
                                new ArcSwitch
                                {
                                    Label = "Paused",
                                    Checked = paused,
                                    CheckedChanged = v => _paused.Value = v,
                                },
                                new ArcSwitch
                                {
                                    Label = "Toggleable",
                                    Checked = toggleable,
                                    CheckedChanged = v => _toggleable.Value = v,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center",
                            Style = "gap: 6px;",
                            Children = swatchButtons,
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildSlider(string label, double value, double min, double max, double step, Action<double> onChanged)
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
                    Min = min,
                    Max = max,
                    Step = step,
                    Value = value,
                    ValueChanged = onChanged,
                },
            ],
        };
    }
}
