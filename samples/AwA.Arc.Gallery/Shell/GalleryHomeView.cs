using System;
using System.Globalization;
using AwA.Arc.Gallery.Catalog;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's full-width Home view: Aurora hero surface card, numbers strip,
/// "Every example is live" 4-card live interactive showcase, quick-start steps, and footer.
/// </summary>
public sealed partial class GalleryHomeView : Component
{
    private readonly State<bool> _switchDemo = new(true);
    private readonly State<double> _gaugeValue = new(74);
    private readonly State<double> _sliderValue = new(62);
    private readonly State<string> _billingPlan = new("annual");

    public ToastStore? Toasts { get; set; }
    public Action<GalleryRoute>? OnNavigate { get; set; }

    protected override Node Build()
    {
        var toasts = Toasts ?? new ToastStore();

        // 1. Aurora Hero Card (34px radius, border-subtle, arc-aurora-hero gradient wash)
        const string installCmd = "dotnet add package AwAUI.Arc";
        var heroCard = new Div
        {
            Class = "arc-aurora-hero w-full rounded-surface border border-border-subtle px-10 py-12 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex max-w-[740px] flex-col items-start gap-5",
                    Children =
                    [
                        new Badge
                        {
                            Variant = BadgeVariant.Secondary,
                            ShowDot = true,
                            Children = [new UIText("AwAUI · Tailwind v4 · CVA · NativeAOT")],
                        },
                        new UIText("Arc visual language and spring motion for AwAUI.")
                        {
                            Class = "text-[46px] font-semibold tracking-tight leading-[1.06] text-foreground",
                        },
                        new UIText($"400+ native AwAUI components, blocks, full-page screens, mobile touch controls and desktop application suites across all 40 AwA.Arc packages and {GalleryCatalog.Categories.Count} sidebar groups.")
                        {
                            Class = "max-w-[620px] text-[17px] leading-relaxed text-secondary",
                        },
                        new Div
                        {
                            Class = "mt-1 flex flex-wrap items-center gap-3",
                            Children =
                            [
                                new Button
                                {
                                    Variant = ButtonVariant.Primary,
                                    Size = ControlSize.Large,
                                    OnClick = _ => OnNavigate?.Invoke(GalleryRoute.ComponentsIndex),
                                    Children =
                                    [
                                        new UIText("Browse components"),
                                        Glyph(ArcIcons.ArrowRight, "size-4 pointer-events-none"),
                                    ],
                                },
                                new Button
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Large,
                                    OnClick = _ => OnNavigate?.Invoke(GalleryRoute.ForComponent("button")),
                                    Children = [new UIText("Open explorer")],
                                },
                                new Div
                                {
                                    Class = "inline-flex h-[50px] items-center gap-2 rounded-control border border-border bg-surface/90 pl-4 pr-1.5 shadow-resting",
                                    Children =
                                    [
                                        new UIText("$") { Class = "font-mono text-sm text-muted" },
                                        new UIText(installCmd) { Class = "font-mono text-sm text-secondary" },
                                        new CopyButton
                                        {
                                            Text = installCmd,
                                            Size = ControlSize.Small,
                                            Variant = ButtonVariant.Ghost,
                                            Class = "min-h-8 h-8 px-2",
                                            OnCopy = _ => toasts.Show(new ToastOptions
                                            {
                                                Title = "Copied command",
                                                Description = installCmd,
                                                Tone = ToastTone.Success,
                                                DurationMs = 2000,
                                            }),
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        // 2. Numbers strip (mirrors ArcGallery BuildNumbers)
        var statsStrip = new Div
        {
            Class = "grid grid-cols-2 lg:grid-cols-4 gap-4",
            Children =
            [
                StatTile(GalleryCatalog.TotalComponentCount.ToString(CultureInfo.InvariantCulture) + "+", "Arc components", "Every category from Buttons to Charts"),
                StatTile(GalleryCatalog.Categories.Count.ToString(CultureInfo.InvariantCulture), "Sidebar groups", "Aligned 1:1 with uiarc.dev"),
                StatTile("8 + OKLCH", "Accent presets", "Plus live custom seed derivation"),
                StatTile("220+", "Lucide glyphs", "Cached 1.75px stroke SvgDocuments"),
            ],
        };

        // 3. "Every example is live" — 4 live interactive showcase cards with "Open ->" links
        var liveSection = new Div
        {
            Class = "flex flex-col gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1.5",
                    Children =
                    [
                        new UIText("Every example is live") { Class = "text-[28px] font-semibold tracking-tight text-foreground" },
                        new UIText("Try the real AwA.Arc controls below, or open the Appearance popover in the top bar to switch mode, accent, density, corners and motion in real time.")
                        {
                            Class = "max-w-[640px] text-sm leading-relaxed text-secondary",
                        },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 md:grid-cols-2 gap-4",
                    Children =
                    [
                        LiveCard(
                            "Buttons & Switch",
                            "Snappy press scale and 42×24 spring thumb stretch.",
                            "button",
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-center gap-3",
                                Children =
                                [
                                    new Button
                                    {
                                        Variant = ButtonVariant.Primary,
                                        OnClick = _ => toasts.Show(new ToastOptions
                                        {
                                            Title = "Action triggered",
                                            Description = "Arc primary button pressed with snappy spring feedback.",
                                            Tone = ToastTone.Success,
                                        }),
                                        Children = [new UIText("Publish release")],
                                    },
                                    new Button { Variant = ButtonVariant.Secondary, Children = [new UIText("Preview")] },
                                    new Switch
                                    {
                                        Checked = _switchDemo.Value,
                                        CheckedChanged = v => _switchDemo.Value = v,
                                        Label = _switchDemo.Value ? "Enabled" : "Paused",
                                    },
                                ],
                            }),
                        LiveCard(
                            "Gauge & Sparkline",
                            "Theme-reactive vector rendering via PaintSurface + DrawingContext.",
                            "gauge",
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-center gap-6",
                                Children =
                                [
                                    new Gauge { Value = _gaugeValue.Value, Label = "Throughput", Unit = "%", Size = 148 },
                                    new Div
                                    {
                                        Class = "flex flex-col gap-2.5",
                                        Children =
                                        [
                                            new Sparkline { Values = [18, 26, 22, 35, 31, 48, 44, 62, 74], Width = 140, Height = 40 },
                                            new Div
                                            {
                                                Class = "flex gap-2",
                                                Children =
                                                [
                                                    new Button
                                                    {
                                                        Variant = ButtonVariant.Secondary,
                                                        Size = ControlSize.Small,
                                                        OnClick = _ => _gaugeValue.Value = Math.Max(10, _gaugeValue.Value - 12),
                                                        Children = [new UIText("-12%")],
                                                    },
                                                    new Button
                                                    {
                                                        Variant = ButtonVariant.Secondary,
                                                        Size = ControlSize.Small,
                                                        OnClick = _ => _gaugeValue.Value = Math.Min(100, _gaugeValue.Value + 12),
                                                        Children = [new UIText("+12%")],
                                                    },
                                                ],
                                            },
                                        ],
                                    },
                                ],
                            }),
                        LiveCard(
                            "Elastic Slider & Segmented",
                            "Rubber-band overscroll physics ported directly from TKCode.Arc.Core.",
                            "elastic-slider",
                            new Div
                            {
                                Class = "flex w-full max-w-[340px] flex-col items-center gap-4",
                                Children =
                                [
                                    new ElasticSlider
                                    {
                                        Value = _sliderValue.Value,
                                        ValueChanged = v => _sliderValue.Value = v,
                                        LeadingIcon = ArcIcons.Minus,
                                        TrailingIcon = ArcIcons.Volume2,
                                    },
                                    new SegmentedControl
                                    {
                                        Size = ControlSize.Small,
                                        Options = [new("monthly", "Monthly"), new("annual", "Annual (-20%)"), new("team", "Enterprise")],
                                        Value = _billingPlan.Value,
                                        ValueChanged = v => _billingPlan.Value = v,
                                    },
                                ],
                            }),
                        LiveCard(
                            "Overlays, Alerts & Toasts",
                            "Portal-hosted dialogs, popovers and FIFO notification stacks.",
                            "toast",
                            new Div
                            {
                                Class = "flex w-full max-w-[360px] flex-col gap-3",
                                Children =
                                [
                                    new Alert
                                    {
                                        Tone = AlertTone.Info,
                                        Title = "Zero-runtime CSS tokens",
                                        Description = "All 8 accents and corner scales apply instantly via --arc-* variables.",
                                    },
                                    new Div
                                    {
                                        Class = "flex flex-wrap gap-2",
                                        Children =
                                        [
                                            new Button
                                            {
                                                Variant = ButtonVariant.Secondary,
                                                Size = ControlSize.Small,
                                                OnClick = _ => toasts.Show(new ToastOptions
                                                {
                                                    Title = "Deployment succeeded",
                                                    Description = "Build v0.1.0 is now live across all regions.",
                                                    Tone = ToastTone.Success,
                                                    ActionLabel = "Undo",
                                                }),
                                                Children = [new UIText("Fire toast")],
                                            },
                                            new Button
                                            {
                                                Variant = ButtonVariant.Ghost,
                                                Size = ControlSize.Small,
                                                OnClick = _ => OnNavigate?.Invoke(GalleryRoute.ForComponent("dialog")),
                                                Children = [new UIText("Try dialogs →")],
                                            },
                                        ],
                                    },
                                ],
                            }),
                    ],
                },
            ],
        };

        // 4. Footer
        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-4 border-t border-border-subtle pt-6 pb-12 text-[13px] text-muted",
            Children =
            [
                new UIText("AwA.Arc — Inspired by uiarc.dev & TKCode.Arc · MIT License"),
                new Div
                {
                    Class = "flex items-center gap-4",
                    Children =
                    [
                        FooterLink("Components", () => OnNavigate?.Invoke(GalleryRoute.ComponentsIndex)),
                        FooterLink("Getting started", () => OnNavigate?.Invoke(GalleryRoute.ForDoc("getting-started"))),
                        FooterLink("Design tokens", () => OnNavigate?.Invoke(GalleryRoute.ForDoc("design-tokens"))),
                        FooterLink("Motion & corners", () => OnNavigate?.Invoke(GalleryRoute.ForDoc("motion-and-corners"))),
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "relative flex-1 min-h-0 w-full overflow-y-auto overscroll-contain bg-background",
            Children =
            [
                new Div
                {
                    Class = "mx-auto flex w-full max-w-[1160px] flex-col gap-14 px-6 pt-8 pb-6",
                    Children = [heroCard, statsStrip, liveSection, footer],
                },
            ],
        };
    }

    private Node LiveCard(string title, string description, string targetSlug, Node demo)
    {
        var openBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => OnNavigate?.Invoke(GalleryRoute.ForComponent(targetSlug)),
            Children =
            [
                new UIText("Open"),
                Glyph(ArcIcons.ArrowUpRight, "size-3.5 pointer-events-none"),
            ],
        };
        openBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "flex flex-col gap-4 rounded-panel border border-border-subtle bg-surface p-5 shadow-resting",
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText(title) { Class = "text-[15px] font-semibold text-foreground" },
                                new UIText(description) { Class = "text-xs text-secondary" },
                            ],
                        },
                        openBtn,
                    ],
                },
                new Div
                {
                    Class = "flex min-h-[168px] w-full items-center justify-center rounded-control border border-border-subtle bg-surface-muted px-5 py-6",
                    Children = [demo],
                },
            ],
        };
    }

    private static Node StatTile(string value, string label, string detail) => new Div
    {
        Class = "flex flex-col gap-1 rounded-panel border border-border-subtle bg-surface px-5 py-4",
        Children =
        [
            new UIText(value) { Class = "text-[26px] font-semibold tracking-tight text-foreground" },
            new UIText(label) { Class = "text-[13px] font-medium text-foreground" },
            new UIText(detail) { Class = "text-xs text-muted" },
        ],
    };

    private static Node FooterLink(string label, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "bg-transparent border-0 p-0 text-[13px] text-secondary hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
