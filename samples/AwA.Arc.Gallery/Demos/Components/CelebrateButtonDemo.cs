using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSlider = AwA.Arc.Slider;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class CelebrateButtonDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "CelebrateButton",
            new SpecialDemoItem(
                "CelebrateButton",
                "40 px accent milestone capsule with 0.96× press scale, 14 px pending spinner, capsule-outline 3D-tumbling multi-shape confetti burst, 1.07× kick, blurred drifting check-label morph, critically damped width spring, and Reduced/Off motion compliance.",
                static () => new CelebrateButtonDemoShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>Demos/Loaders/CelebrateButton/Preview.axaml</c>
/// plus interactive showcases for States &amp; Retry, Custom Palette &amp; Density, and Reduced / Off Motion.
/// </summary>
public sealed partial class CelebrateButtonDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Official Preview: one centered 40 px capsule with room above and beside it for confetti. Pressing runs a 0.9 s simulated release, bursts 44 pieces from the capsule outline, kicks to 1.07×, morphs into a check with \"Shipped\", and resets after 2.4 s."),
        ("States & Retry", "Inspect every lifecycle state (Idle, Pending, Success, Error), try an action that fails first with no confetti before succeeding on retry, or fire Celebrate() directly with cooldown protection."),
        ("Palette & Density", "Default confetti blends 5 weighted theme tones (Accent, OKLab-lightened Accent, AccentStrong, sunny yellow #F8CC38, Foreground). Custom ConfettiColors switch to even distribution; ParticleCount scales up to 180 live pieces."),
        ("Reduced Motion", "Under Reduced motion the press scale, kick, blur, drift, width spring, and confetti turn off while labels crossfade in 100 ms and the pending spinner breathes in opacity; under Off motion every transition snaps immediately."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"celebrate-button-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new CelebrateButtonStatesView { Key = "cb-tab-states" },
            2 => new CelebrateButtonPaletteView { Key = "cb-tab-palette" },
            3 => new CelebrateButtonMotionView { Key = "cb-tab-motion" },
            _ => new CelebrateButtonPreviewView { Key = "cb-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6 overflow-hidden",
            Style = "min-height: 480px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: centered "Ship release" button with 0.9 s simulated work.</summary>
internal sealed partial class CelebrateButtonPreviewView : Component
{
    private readonly State<string> _lastEvent = new("Press the button, or focus it and press Enter or Space.");

    protected override Node Build()
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-center overflow-hidden",
            Style = "min-height: 400px;",
            Children =
            [
                new CelebrateButton
                {
                    Label = "Ship release",
                    PendingLabel = "Shipping",
                    SuccessLabel = "Shipped",
                    Action = static () => Task.Delay(900),
                    OnStatusChange = e =>
                    {
                        _lastEvent.Value = e.NewStatus switch
                        {
                            CelebrateButtonStatus.Pending => "Status: Idle → Pending (shipping release…)",
                            CelebrateButtonStatus.Success => "Status: Pending → Success (confetti burst + 2.4 s auto-reset)",
                            CelebrateButtonStatus.Error => $"Status: Error ({e.Error?.Message ?? "failed"})",
                            _ => "Status: Returned to Idle",
                        };
                    },
                },
                new UIText(_lastEvent.Value)
                {
                    Class = "text-xs text-muted text-center",
                    Style = "position:absolute;bottom:12px;",
                },
            ],
        };
    }
}

/// <summary>Interactive showcase of all 4 lifecycle states, failure-then-retry, and imperative Celebrate() / Reset().</summary>
internal sealed partial class CelebrateButtonStatesView : Component
{
    private readonly State<bool> _failNext = new(true);
    private readonly State<string> _log = new("First press fails without confetti; pressing \"Try again\" succeeds.");
    private CelebrateButton? _imperativeButton;

    protected override Node Build()
    {
        bool failNext = _failNext.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-8 py-8",
            Style = "min-height: 380px;",
            Children =
            [
                // Static gallery of all 4 visual states side by side
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-6",
                    Children =
                    [
                        StateTile("Idle", new CelebrateButton { Label = "Ship release", Status = CelebrateButtonStatus.Idle }),
                        StateTile("Pending", new CelebrateButton { Label = "Ship release", PendingLabel = "Shipping", Status = CelebrateButtonStatus.Pending }),
                        StateTile("Success", new CelebrateButton { Label = "Ship release", SuccessLabel = "Shipped", Status = CelebrateButtonStatus.Success }),
                        StateTile("Error", new CelebrateButton { Label = "Ship release", ErrorLabel = "Try again", Status = CelebrateButtonStatus.Error }),
                    ],
                },

                // Live fail-then-retry + imperative Celebrate() / Reset()
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4 pt-2",
                    Children =
                    [
                        new CelebrateButton
                        {
                            Label = "Deploy build",
                            PendingLabel = "Deploying",
                            SuccessLabel = "Deployed",
                            ErrorLabel = "Try again",
                            ResetAfter = TimeSpan.Zero,
                            OnReady = b => _imperativeButton = b,
                            Action = async () =>
                            {
                                await Task.Delay(650);
                                if (_failNext.Peek())
                                {
                                    _failNext.Value = false;
                                    throw new InvalidOperationException("Temporary network blip");
                                }
                            },
                            OnStatusChange = e =>
                            {
                                _log.Value = e.NewStatus switch
                                {
                                    CelebrateButtonStatus.Error => $"Failed ({e.Error?.Message}) — press \"Try again\" to retry.",
                                    CelebrateButtonStatus.Success => "Succeeded! Press Reset or Celebrate() below.",
                                    CelebrateButtonStatus.Pending => "Running async deploy action…",
                                    _ => "Reset to Idle.",
                                };
                            },
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _imperativeButton?.Celebrate(),
                            Children = [new UIText("Celebrate()")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _failNext.Value = true;
                                _imperativeButton?.Reset();
                            },
                            Children = [new UIText("Reset & re-arm error")],
                        },
                    ],
                },

                new UIText(failNext ? _log.Value : _log.Value)
                {
                    Class = "text-xs text-muted text-center",
                },
            ],
        };
    }

    private static Node StateTile(string title, Node button) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            button,
            new UIText(title) { Class = "text-xs text-secondary" },
        ],
    };
}

/// <summary>Custom confetti color palettes and particle count density playground.</summary>
internal sealed partial class CelebrateButtonPaletteView : Component
{
    private static readonly SegmentedOption[] s_paletteOptions =
    [
        new("default", "Theme (5-tone)"),
        new("sunrise", "Sunrise"),
        new("mint", "Mint & Sky"),
        new("mono", "Monochrome"),
    ];

    private static readonly IReadOnlyList<Color> s_sunrise =
    [
        Color.FromRgb(0xFF, 0x5A, 0x5F),
        Color.FromRgb(0xFF, 0x9F, 0x1C),
        Color.FromRgb(0xFF, 0xD1, 0x66),
        Color.FromRgb(0xFF, 0x6B, 0x9D),
    ];

    private static readonly IReadOnlyList<Color> s_mint =
    [
        Color.FromRgb(0x10, 0xB9, 0x81),
        Color.FromRgb(0x38, 0xBD, 0xF8),
        Color.FromRgb(0x81, 0x8C, 0xF8),
        Color.FromRgb(0xA7, 0xF3, 0xD0),
    ];

    private static readonly IReadOnlyList<Color> s_mono =
    [
        Color.FromRgb(0x18, 0x18, 0x1B),
        Color.FromRgb(0x71, 0x71, 0x7A),
        Color.FromRgb(0xD4, 0xD4, 0xD8),
    ];

    private readonly State<string> _paletteKey = new("default");
    private readonly State<double> _count = new(44.0);

    protected override Node Build()
    {
        string key = _paletteKey.Value;
        int count = (int)Math.Round(_count.Value);
        IReadOnlyList<Color>? palette = key switch
        {
            "sunrise" => s_sunrise,
            "mint" => s_mint,
            "mono" => s_mono,
            _ => null,
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-8 py-8",
            Style = "min-height: 380px;",
            Children =
            [
                new CelebrateButton
                {
                    Label = "Launch beta",
                    SuccessLabel = "Launched",
                    ParticleCount = count,
                    ConfettiColors = palette,
                    Cooldown = TimeSpan.FromMilliseconds(400),
                },
                new Div
                {
                    Class = "flex w-full flex-col items-center gap-4",
                    Style = "max-width: 420px;",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_paletteOptions,
                            Value = key,
                            ValueChanged = v => _paletteKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        new Div
                        {
                            Class = "flex w-full flex-col gap-1.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between",
                                    Children =
                                    [
                                        new UIText("ParticleCount") { Class = "text-xs font-medium text-foreground" },
                                        new UIText(count.ToString(CultureInfo.InvariantCulture))
                                        {
                                            Class = "text-xs text-muted",
                                            Style = "font-variant-numeric:tabular-nums;",
                                        },
                                    ],
                                },
                                new ArcSlider
                                {
                                    Min = 12,
                                    Max = 120,
                                    Step = 4,
                                    Value = _count.Value,
                                    ValueChanged = v => _count.Value = v,
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Side-by-side comparison of Full, Reduced, and Off motion levels matching official Arc docs.</summary>
internal sealed partial class CelebrateButtonMotionView : Component
{
    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-wrap items-center justify-center gap-10 py-10",
            Style = "min-height: 380px;",
            Children =
            [
                MotionTile("Full motion", "Confetti, 1.07× kick, blur & drift, width spring", ArcMotionLevel.Full),
                MotionTile("Reduced motion", "No confetti/kick/blur/drift; 100 ms crossfade & pulsing spinner", ArcMotionLevel.Reduced),
                MotionTile("Motion off", "Instant label/width swap; still spinner", ArcMotionLevel.Off),
            ],
        };
    }

    private static Node MotionTile(string title, string desc, ArcMotionLevel level) => new Div
    {
        Class = "flex flex-col items-center gap-2.5",
        Style = "width: 200px;",
        Children =
        [
            new CelebrateButton
            {
                Label = "Finish setup",
                PendingLabel = "Finishing",
                SuccessLabel = "All set",
                Action = static () => Task.Delay(700),
                MotionLevelOverride = level,
            },
            new UIText(title) { Class = "text-xs font-medium text-foreground text-center" },
            new UIText(desc) { Class = "text-xs text-muted text-center", Style = "line-height:16px;" },
        ],
    };
}
