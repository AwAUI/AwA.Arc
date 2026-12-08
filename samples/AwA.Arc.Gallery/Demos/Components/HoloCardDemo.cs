using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class HoloCardDemoRegistration
{
#pragma warning disable CA2255 // Intentional module initializer for isolated Gallery demo registration
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-surfaces",
            "HoloCard",
            new SpecialDemoItem(
                "HoloCard",
                "Spring-damped 3D perspective 5:7 holographic foil pass with parallax glitter, specular glare, leaning shadow, and directional flip.",
                static () => new HoloCardShowcase()));
    }
}

/// <summary>
/// Official 4-tab HoloCard showcase matching ArcGallery: Preview, Controlled, Badge, and ReducedMotion.
/// </summary>
public sealed partial class HoloCardShowcase : Component
{
    private static readonly SvgDocument s_lumenMarkFront = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#FFFFFF\" stroke-width=\"2.2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M12 2.5 A9.5 9.5 0 1 1 11.99 2.5 Z M7.5 15 L12 6.5 L16.5 15 M12 6.5 L12 17.5\"/></svg>");

    private static readonly SvgDocument s_lumenMarkBack = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"72\" height=\"72\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#EBEBEB\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M12 2.5 A9.5 9.5 0 1 1 11.99 2.5 Z M7.5 15 L12 6.5 L16.5 15 M12 6.5 L12 17.5\"/></svg>");

    private static readonly SvgDocument s_sunsetArt = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"290\" height=\"268\" viewBox=\"0 0 290 268\" preserveAspectRatio=\"xMidYMax slice\">" +
        "<circle cx=\"202\" cy=\"94\" r=\"42\" fill=\"#FFF1BC\"/>" +
        "<path fill=\"#8C7DAB\" d=\"M0 170 L60 120 L110 150 L170 95 L230 140 L290 110 L290 268 L0 268 Z\"/>" +
        "<path fill=\"#464873\" d=\"M0 205 L50 170 L120 200 L190 150 L250 185 L290 165 L290 268 L0 268 Z\"/>" +
        "<path fill=\"#1F2742\" d=\"M0 240 L80 210 L150 232 L230 200 L290 222 L290 268 L0 268 Z\"/>" +
        "</svg>");

    private static readonly SvgDocument s_moonBadgeIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"48\" height=\"48\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#F5F1EA\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z\"/></svg>");

    private static readonly SvgDocument s_sparklesGiftIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"#AEBEDF\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M9.937 15.5A2 2 0 0 0 8.5 14.063l-6.135-1.582a.5.5 0 0 1 0-.962L8.5 9.936A2 2 0 0 0 9.937 8.5l1.582-6.135a.5.5 0 0 1 .963 0L14.063 8.5A2 2 0 0 0 15.5 9.937l6.135 1.581a.5.5 0 0 1 0 .964L15.5 14.063a2 2 0 0 0-1.437 1.437l-1.582 6.135a.5.5 0 0 1-.963 0z M20 3v4 M22 5h-4 M4 17v2 M5 18H3\"/></svg>");

    private static readonly (string Key, string Label)[] s_tabs =
    [
        ("preview", "Preview"),
        ("controlled", "Controlled"),
        ("badge", "Badge"),
        ("reduced-motion", "Reduced motion"),
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<bool> _controlledFlipped = new(false);
    private readonly State<string> _eventLog = new("Click either half of the card.");
    private readonly List<string> _logLines = new();

    /// <summary>Optional initial tab key for direct preview or visual verification tests.</summary>
    public string? InitialTab { get; set; }

    private bool _tabInitialized;

    protected override Node Build()
    {
        if (!_tabInitialized)
        {
            _tabInitialized = true;
            if (!string.IsNullOrEmpty(InitialTab))
            {
                _tab.Value = InitialTab;
            }
        }

        string activeTab = _tab.Value;
        var tabButtons = new NodeList(s_tabs.Length);
        for (int i = 0; i < s_tabs.Length; i++)
        {
            var (key, label) = s_tabs[i];
            bool active = string.Equals(activeTab, key, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = active
                    ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background cursor-pointer outline-none"
                    : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => _tab.Value = key,
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "holo-demo-tab-" + key;
            tabButtons.Add(btn);
        }

        Node stage = activeTab switch
        {
            "controlled" => BuildControlledDemo(),
            "badge" => BuildBadgeDemo(),
            "reduced-motion" => BuildReducedMotionDemo(),
            _ => BuildPreviewDemo(),
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                stage,
            ],
        };
    }

    private static Node BuildPreviewDemo()
    {
        var card = new HoloCard
        {
            Width = 290,
            Label = "Mira Okafor, Lumen Society patron pass",
            Front = BuildMiraFront(),
            Back = BuildMiraBack(),
        };

        return BuildStage(
            card,
            "Move the pointer over the card, then click either half (or press Enter / Space) to turn it over.",
            minHeightPx: 490);
    }

    private Node BuildControlledDemo()
    {
        bool flipped = _controlledFlipped.Value;
        var card = new HoloCard
        {
            Width = 240,
            IsFlipped = flipped,
            Label = "Spring summit pass, Ada Brennan",
            FlippedChanged = OnControlledFlipped,
            Front = new Div
            {
                Class = "flex h-full w-full flex-col",
                Style = "background: #0D1936;",
                Children =
                [
                    new Div
                    {
                        Class = "relative flex flex-1 items-center justify-center",
                        Style = "background: radial-gradient(90% 70% at 30% 25%, #2C807C 0%, #172A5A 60%, #0D1936 100%);",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-center rounded-full",
                                Style = "width: 96px; height: 96px; background: #70C1A5;",
                                Children =
                                [
                                    new UIText("AB")
                                    {
                                        Class = "font-semibold",
                                        Style = "font-size: 36px; color: #0D1936;",
                                    },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "padding: 18px; gap: 2px;",
                        Children =
                        [
                            new UIText("Ada Brennan")
                            {
                                Class = "font-medium",
                                Style = "font-size: 22px; color: #F5F5F5;",
                            },
                            new UIText("Speaker · Spring summit")
                            {
                                Style = "font-size: 13px; color: #AEBEDF;",
                            },
                        ],
                    },
                ],
            },
            Back = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #0D1936; gap: 6px; padding: 20px;",
                Children =
                [
                    new UIText("Hall C")
                    {
                        Class = "font-medium",
                        Style = "font-size: 26px; color: #F5F5F5;",
                    },
                    new UIText("Thursday, 10:30")
                    {
                        Style = "font-size: 14px; color: #AEBEDF;",
                    },
                ],
            },
        };

        var controls = new Div
        {
            Class = "flex flex-col gap-3",
            Style = "width: 240px;",
            Children =
            [
                new Switch
                {
                    Label = "Show the back",
                    Checked = flipped,
                    CheckedChanged = v => _controlledFlipped.Value = v,
                },
                new UIText("Events") { Class = "text-sm font-medium text-foreground" },
                new UIText(_eventLog.Value)
                {
                    Class = "text-xs leading-relaxed text-secondary whitespace-pre-line",
                },
            ],
        };

        var content = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-10 py-6",
            Children = [card, controls],
        };

        return BuildStage(
            content,
            "IsFlipped is two-way: the switch turns the card, and clicking either half updates the switch and logs the spin direction.",
            minHeightPx: 420);
    }

    private void OnControlledFlipped(HoloCardFlippedEventArgs e)
    {
        _controlledFlipped.Value = e.IsFlipped;
        string side = e.Side switch
        {
            HoloCardFlipSide.Left => "left half",
            HoloCardFlipSide.Right => "right half",
            HoloCardFlipSide.Keyboard => "keyboard",
            _ => "code",
        };
        _logLines.Insert(0, $"{(e.IsFlipped ? "Back" : "Front")} shown ({side})");
        if (_logLines.Count > 4)
        {
            _logLines.RemoveAt(_logLines.Count - 1);
        }
        _eventLog.Value = string.Join("\n", _logLines);
    }

    private static Node BuildBadgeDemo()
    {
        var card = new HoloCard
        {
            Width = 220,
            MaxTilt = 8,
            Intensity = 0.5,
            Label = "Night owl achievement badge",
            Front = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #F5F1EA; gap: 10px; padding: 20px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-center rounded-full",
                        Style = "width: 104px; height: 104px; background: #DC855D;",
                        Children =
                        [
                            new AwAUI.UI.Svg(s_moonBadgeIcon)
                            {
                                Class = "block",
                                Style = "width: 48px; height: 48px;",
                            },
                        ],
                    },
                    new UIText("Night owl")
                    {
                        Class = "font-medium",
                        Style = "font-size: 22px; color: #262117;",
                    },
                    new UIText("30 late-night deploys")
                    {
                        Style = "font-size: 13px; color: #686357;",
                    },
                ],
            },
        };

        return BuildStage(
            card,
            "No back: the badge only tilts. A light card stock takes half the light (Intensity 0.5) and a gentler tilt (MaxTilt 8).",
            minHeightPx: 400);
    }

    private static Node BuildReducedMotionDemo()
    {
        var card = new HoloCard
        {
            Width = 220,
            ReducedMotion = true,
            Label = "Gift card, 50 credits",
            Front = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #172A5A; gap: 6px; padding: 20px;",
                Children =
                [
                    new AwAUI.UI.Svg(s_sparklesGiftIcon)
                    {
                        Class = "block",
                        Style = "width: 40px; height: 40px;",
                    },
                    new UIText("A gift for you")
                    {
                        Class = "font-medium",
                        Style = "font-size: 20px; color: #F5F5F5;",
                    },
                    new UIText("Turn it over")
                    {
                        Style = "font-size: 13px; color: #AEBEDF;",
                    },
                ],
            },
            Back = new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center text-center",
                Style = "background: #172A5A; gap: 6px; padding: 20px;",
                Children =
                [
                    new UIText("50 credits")
                    {
                        Class = "font-medium",
                        Style = "font-size: 30px; color: #F5F5F5;",
                    },
                    new UIText("Code GLOW-7Q4K")
                    {
                        Style = "font-size: 13px; color: #AEBEDF;",
                    },
                ],
            },
        };

        return BuildStage(
            card,
            "Reduced motion: no tilt, lift, or spin; the faces cross-fade cleanly when the card turns over.",
            minHeightPx: 400);
    }

    private static Node BuildMiraFront()
    {
        return new Div
        {
            Class = "relative flex h-full w-full flex-col justify-end",
            Style = "background: #0D0D0D;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 top-0 overflow-visible",
                    Style = "height: 66%; background: linear-gradient(180deg, #F8E5CB 0%, #F1AA92 70%, #F1AA92 100%);",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_sunsetArt) { Class = "block h-full w-full" },
                        new Div
                        {
                            Class = "pointer-events-none absolute inset-x-0 top-0",
                            Style = "bottom: -24px; background: linear-gradient(180deg, rgba(13, 13, 13, 0) 50.5%, #0D0D0D 91.8%, #0D0D0D 100%);",
                        },
                    ],
                },
                new Div
                {
                    Class = "absolute flex items-center justify-between",
                    Style = "left: 20px; right: 20px; top: 20px; height: 24px;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_lumenMarkFront)
                        {
                            Class = "block shrink-0",
                            Style = "width: 24px; height: 24px;",
                        },
                        new Span("Patron")
                        {
                            Class = "inline-flex items-center rounded-full font-medium",
                            Style = "background: #EBEBEB; color: #0D0D0D; padding: 2px 10px; font-size: 12px; line-height: 16.8px;",
                        },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex flex-col shrink-0",
                    Style = "padding: 0 20px 20px 20px; gap: 2px;",
                    Children =
                    [
                        new UIText("Mira Okafor")
                        {
                            Class = "font-medium",
                            Style = "font-size: 26px; line-height: 30px; letter-spacing: -0.28px; color: #F5F5F5; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;",
                        },
                        new UIText("Night observer")
                        {
                            Style = "font-size: 14px; line-height: 19.6px; color: #B7B7B7; margin-bottom: 12px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;",
                        },
                        new Div
                        {
                            Class = "grid grid-cols-2",
                            Style = "border-top: 1px solid rgba(255, 255, 255, 0.14); padding-top: 12px; gap: 12px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new UIText("Hours logged") { Style = "font-size: 12px; line-height: 16.8px; color: #9E9E9E;" },
                                        new UIText("1184") { Class = "font-medium", Style = "font-size: 14px; line-height: 19.6px; color: #F5F5F5;" },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Children =
                                    [
                                        new UIText("Sky photos") { Style = "font-size: 12px; line-height: 16.8px; color: #9E9E9E;" },
                                        new UIText("312") { Class = "font-medium", Style = "font-size: 14px; line-height: 19.6px; color: #F5F5F5;" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildMiraBack()
    {
        return new Div
        {
            Class = "relative flex h-full w-full flex-col items-center justify-center",
            Style = "background: #0D0D0D;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center text-center",
                    Style = "padding: 24px; gap: 8px;",
                    Children =
                    [
                        new AwAUI.UI.Svg(s_lumenMarkBack)
                        {
                            Class = "block",
                            Style = "width: 72px; height: 72px; margin-bottom: 16px;",
                        },
                        new UIText("Clear skies")
                        {
                            Class = "font-medium text-center",
                            Style = "font-size: 28px; line-height: 30.8px; color: #F5F5F5;",
                        },
                        new UIText("Telescope bay 4, Fridays at dusk")
                        {
                            Class = "text-center",
                            Style = "font-size: 14px; line-height: 19.6px; color: #B1B1B1;",
                        },
                    ],
                },
                new UIText("Pass LX-0417-MO")
                {
                    Class = "absolute inset-x-0 text-center",
                    Style = "bottom: 20px; font-size: 12px; line-height: 16.8px; color: #929292;",
                },
            ],
        };
    }

    private static Node BuildStage(Node content, string hint, int minHeightPx)
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-center gap-5 rounded-[16px] border border-border-subtle p-8",
            Style = FormattableString.Invariant(
                $"min-height: {minHeightPx}px; background: radial-gradient(circle at 50% 24%, rgba(99, 102, 241, 0.08) 0%, rgba(15, 23, 42, 0.02) 55%, transparent 100%);"),
            Children =
            [
                new Div
                {
                    Class = "relative z-10 flex w-full items-center justify-center py-4",
                    Children = [content],
                },
                new UIText(hint)
                {
                    Class = "text-center text-xs text-muted",
                },
            ],
        };
    }
}
