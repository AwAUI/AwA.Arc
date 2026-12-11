using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="MegaMenuMorph"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the fallback in <c>DemosPro</c>.
/// Showcases the official Tally site header, standalone asymmetric morphing bar, click-only keyboard mode,
/// and interactive Playground.
/// </summary>
public static partial class MegaMenuMorphDemo
{
    public static readonly MegaMenuSection[] TallySections =
    [
        new MegaMenuSection(
            "products",
            "Products",
            [
                new MegaMenuLink("Checkout", "Hosted pages in 46 currencies", ArcIcons.CreditCard),
                new MegaMenuLink("Billing", "Subscriptions, usage and invoices", ArcIcons.RefreshCw),
                new MegaMenuLink("Payouts", "Instant settlement to local banks", ArcIcons.Zap, "New"),
                new MegaMenuLink("Radar", "Real-time fraud scoring built in", ArcIcons.ShieldCheck),
            ],
            Columns: 2,
            PanelWidth: 660,
            GroupHeading: "Payments",
            FeaturedTitle: "Instant payouts in the EU",
            FeaturedDescription: "Sellers now get paid in seconds.",
            FeaturedCta: "Read the announcement →"),
        new MegaMenuSection(
            "solutions",
            "Solutions",
            [
                new MegaMenuLink("SaaS platforms", "Metered billing and seat tiers", ArcIcons.Layers),
                new MegaMenuLink("Marketplaces", "Multi-party splits and KYC", ArcIcons.Globe),
                new MegaMenuLink("Global retail", "Local methods and FX hedging", ArcIcons.Package),
            ],
            Columns: 1,
            PanelWidth: 380,
            GroupHeading: "By business model"),
        new MegaMenuSection(
            "developers",
            "Developers",
            [
                new MegaMenuLink("Quickstart", "Accept a payment in 5 minutes", ArcIcons.Zap),
                new MegaMenuLink("API reference", "Typed SDKs and webhook schemas", ArcIcons.BookOpen),
            ],
            Columns: 2,
            PanelWidth: 480,
            GroupHeading: "Documentation",
            FooterText: "All systems normal · 99.99% uptime"),
        new MegaMenuSection(
            "company",
            "Company",
            [
                new MegaMenuLink("About Tally", "Building financial infrastructure", ArcIcons.Sparkles),
                new MegaMenuLink("Changelog", "Monthly product updates", ArcIcons.Clock),
            ],
            Columns: 1,
            PanelWidth: 340),
    ];

    public static readonly MegaMenuSection[] StandaloneSections =
    [
        new MegaMenuSection(
            "product",
            "Product",
            [
                new MegaMenuLink("Boards", "Plan work across squads", ArcIcons.LayoutGrid),
                new MegaMenuLink("Docs", "Living specs tied to every cycle", ArcIcons.FileText),
            ],
            Columns: 1,
            PanelWidth: 300),
        new MegaMenuSection(
            "teams",
            "Teams",
            [
                new MegaMenuLink("Design", "Tokenized systems & reviews", ArcIcons.Palette),
                new MegaMenuLink("Engineering", "PR checks, roadmaps & triage", ArcIcons.Terminal),
                new MegaMenuLink("Operations", "SLAs, handoffs & audit trails", ArcIcons.ShieldCheck),
                new MegaMenuLink("Leadership", "Portfolio health at a glance", ArcIcons.ChartBar),
            ],
            Columns: 2,
            PanelWidth: 620,
            FeaturedTitle: "Arc Pro Navigation",
            FeaturedDescription: "One springing surface with zero per-frame DOM rebuilds.",
            FeaturedCta: "Inspect motion →"),
        new MegaMenuSection(
            "resources",
            "Resources",
            [
                new MegaMenuLink("Guides", "Step-by-step walkthroughs", ArcIcons.BookOpen),
                new MegaMenuLink("Status", "Live regional uptime feed", ArcIcons.Zap),
            ],
            Columns: 2,
            PanelWidth: 460,
            FooterText: "All regions operational"),
    ];

    private static readonly PlaygroundChoice[] s_motionChoices =
    [
        new("Full", "Full"),
        new("Reduced", "Reduced"),
        new("Off", "Off"),
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("mega-menu-morph", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Preview",
                "Tally site header whose menus share one floating morphing surface. Hovering a trigger glides the highlight pill on ArcMotionPresets.Snappy, opens after 80 ms hover intent, morphs (X, Width, Height) and caret on SpringSpec.FromVisual(0.38, 0), and crossfade-slides leaving and entering pages 36 px from the direction of travel.",
                toasts => new MegaMenuTallyShowcase { Toasts = toasts },
                """
                using AwA.Arc.Pro;

                new MegaMenuMorph
                {
                    BrandName = "Tally",
                    CurrentSectionId = "products",
                    Sections = tallySections,
                    PlainLinks = ["Pricing"],
                    Actions = [new("Sign in"), new("Start now", Primary: true)],
                    OnLinkSelect = link => Navigate(link.Title),
                };
                """,
                IsHero: true,
                AwauiCode: """
                @using AwA.Arc.Pro

                <MegaMenuMorph BrandName="Tally"
                               CurrentSectionId="products"
                               Sections="@_sections"
                               PlainLinks="@_plainLinks"
                               OnLinkSelect="link => Navigate(link.Title)" />
                """,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Standalone pill bar",
                "Without BrandName or Actions, MegaMenuMorph renders a compact pill trigger bar matching TKCode.Arc directly. Sweep across Product (300 px), Teams (620 px with featured card), and Resources (460 px with status footer) to inspect asymmetric spring morphing and viewport edge clamping.",
                toasts => new MegaMenuStandaloneShowcase { Toasts = toasts },
                """
                new MegaMenuMorph
                {
                    Label = "Workspace",
                    Sections = standaloneSections,
                    PlainLinks = ["Pricing"],
                    OnLinkSelect = link => Navigate(link.Title),
                };
                """),
            new ComponentDemoSection(
                "Click-only & keyboard navigation",
                "Set OpensOnHover = false for explicit click/tap or keyboard operation. Use ArrowLeft / ArrowRight / Home / End to move across triggers (carrying an open panel along), ArrowDown to enter the panel, Up / Down / Tab to walk links, and Escape to close and return focus.",
                toasts => new MegaMenuKeyboardShowcase { Toasts = toasts },
                """
                new MegaMenuMorph
                {
                    BrandName = "Tally",
                    OpensOnHover = false,
                    Sections = tallySections,
                    PlainLinks = ["Pricing"],
                    OnLinkSelect = link => Navigate(link.Title),
                };
                """),
        ],
        [
            new("BrandName", "string?", "null", "Optional brand mark and wordmark rendered at the leading edge of the bar."),
            new("Sections", "IReadOnlyList<MegaMenuSection>", "[]", "Top-level sections with column count, target panel width, optional featured card, group heading, and footer band."),
            new("PlainLinks", "IReadOnlyList<string>?", "null", "Top-level plain link labels without a dropdown panel (e.g. Pricing)."),
            new("Actions", "IReadOnlyList<MegaMenuAction>?", "null", "Trailing header action buttons (e.g. Sign in, Start now)."),
            new("CurrentSectionId", "string?", "null", "Marks the active section with full foreground text and a bottom accent indicator."),
            new("OpenDelay", "TimeSpan", "80 ms", "Hover-intent delay before opening from closed; switches between open panels are instant."),
            new("CloseDelay", "TimeSpan", "220 ms", "Grace delay before closing after the pointer leaves both bar and panel."),
            new("MaxPanelWidth", "double", "760", "Upper clamp for floating panel width in pixels."),
            new("OpensOnHover", "bool", "true", "When false, hover only glides the highlight pill and panels open on click or keyboard."),
            new("Label", "string", "\"Main\"", "Accessible aria-label for the navigation landmark."),
            new("ShowSafeArea", "bool", "false", "Displays a badge when hover-intent protection is active."),
            new("MotionLevel", "ArcMotionLevel?", "null", "Optional per-control motion override (Full, Reduced, or Off)."),
            new("OnLinkSelect", "Action<MegaMenuLink>?", "null", "Invoked when a link inside an open panel is clicked or activated."),
            new("OnNavigate", "Action<string>?", "null", "Invoked with the destination label for links, featured cards, plain links, brand, or actions."),
        ],
        Guidance: "Use MegaMenuMorph for top-level site navigation with 2–5 rich sections of varying column counts. Keep links scannable with short 1-line descriptions, reserve featured cards for key announcements, and leave OpenDelay (80 ms) and CloseDelay (220 ms) at their defaults so diagonal pointer movement never feels jittery.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "MegaMenuMorph",
        [
            new PlaygroundKnob("OpensOnHover", PlaygroundKnobKind.Switch, true, Group: "Interaction"),
            new PlaygroundKnob("ShowSafeArea", PlaygroundKnobKind.Switch, false, Group: "Interaction"),
            new PlaygroundKnob("OpenDelayMs", PlaygroundKnobKind.Number, 80.0, Group: "Timing", Min: 0.0, Max: 240.0, Step: 40.0),
            new PlaygroundKnob("CloseDelayMs", PlaygroundKnobKind.Number, 220.0, Group: "Timing", Min: 0.0, Max: 440.0, Step: 40.0),
            new PlaygroundKnob("MotionLevel", PlaygroundKnobKind.Choice, "Full", Group: "Motion", Choices: s_motionChoices),
        ],
        (knobs, _) =>
        {
            bool opensOnHover = !knobs.TryGetValue("OpensOnHover", out var hov) || Convert.ToBoolean(hov, CultureInfo.InvariantCulture);
            bool safeArea = knobs.TryGetValue("ShowSafeArea", out var sa) && Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            double openMs = knobs.TryGetValue("OpenDelayMs", out var om) ? Convert.ToDouble(om, CultureInfo.InvariantCulture) : 80.0;
            double closeMs = knobs.TryGetValue("CloseDelayMs", out var cm) ? Convert.ToDouble(cm, CultureInfo.InvariantCulture) : 220.0;
            string motionStr = knobs.TryGetValue("MotionLevel", out var ml) ? Convert.ToString(ml, CultureInfo.InvariantCulture) ?? "Full" : "Full";
            ArcMotionLevel motion = motionStr switch
            {
                "Reduced" => ArcMotionLevel.Reduced,
                "Off" => ArcMotionLevel.Off,
                _ => ArcMotionLevel.Full,
            };

            return new Div
            {
                Class = "relative flex w-full max-w-[740px] min-h-[340px] flex-col gap-5",
                Children =
                [
                    new MegaMenuMorph
                    {
                        BrandName = "Tally",
                        CurrentSectionId = "products",
                        OpensOnHover = opensOnHover,
                        ShowSafeArea = safeArea,
                        OpenDelay = TimeSpan.FromMilliseconds(openMs),
                        CloseDelay = TimeSpan.FromMilliseconds(closeMs),
                        MotionLevel = motion,
                        PlainLinks = ["Pricing"],
                        Actions = [new MegaMenuAction("Sign in"), new MegaMenuAction("Start now", Primary: true)],
                        Sections = TallySections,
                    },
                ],
            };
        },
        knobs =>
        {
            bool opensOnHover = !knobs.TryGetValue("OpensOnHover", out var hov) || Convert.ToBoolean(hov, CultureInfo.InvariantCulture);
            bool safeArea = knobs.TryGetValue("ShowSafeArea", out var sa) && Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            double openMs = knobs.TryGetValue("OpenDelayMs", out var om) ? Convert.ToDouble(om, CultureInfo.InvariantCulture) : 80.0;
            double closeMs = knobs.TryGetValue("CloseDelayMs", out var cm) ? Convert.ToDouble(cm, CultureInfo.InvariantCulture) : 220.0;
            string motionStr = knobs.TryGetValue("MotionLevel", out var ml) ? Convert.ToString(ml, CultureInfo.InvariantCulture) ?? "Full" : "Full";
            return FormattableString.Invariant(
                $"<MegaMenuMorph BrandName=\"Tally\" OpensOnHover=\"{(opensOnHover ? "true" : "false")}\" ShowSafeArea=\"{(safeArea ? "true" : "false")}\" OpenDelay=\"TimeSpan.FromMilliseconds({openMs:0})\" CloseDelay=\"TimeSpan.FromMilliseconds({closeMs:0})\" MotionLevel=\"ArcMotionLevel.{motionStr}\" Sections=\"@_sections\" />");
        },
        knobs =>
        {
            bool opensOnHover = !knobs.TryGetValue("OpensOnHover", out var hov) || Convert.ToBoolean(hov, CultureInfo.InvariantCulture);
            bool safeArea = knobs.TryGetValue("ShowSafeArea", out var sa) && Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            double openMs = knobs.TryGetValue("OpenDelayMs", out var om) ? Convert.ToDouble(om, CultureInfo.InvariantCulture) : 80.0;
            double closeMs = knobs.TryGetValue("CloseDelayMs", out var cm) ? Convert.ToDouble(cm, CultureInfo.InvariantCulture) : 220.0;
            string motionStr = knobs.TryGetValue("MotionLevel", out var ml) ? Convert.ToString(ml, CultureInfo.InvariantCulture) ?? "Full" : "Full";
            return FormattableString.Invariant(
                $$"""
                new MegaMenuMorph
                {
                    BrandName = "Tally",
                    OpensOnHover = {{(opensOnHover ? "true" : "false")}},
                    ShowSafeArea = {{(safeArea ? "true" : "false")}},
                    OpenDelay = TimeSpan.FromMilliseconds({{openMs:0}}),
                    CloseDelay = TimeSpan.FromMilliseconds({{closeMs:0}}),
                    MotionLevel = ArcMotionLevel.{{motionStr}},
                    Sections = tallySections,
                    PlainLinks = ["Pricing"],
                    Actions = [new("Sign in"), new("Start now", Primary: true)],
                };
                """);
        });
}

internal sealed partial class MegaMenuTallyShowcase : Component
{
    private readonly State<bool> _safeArea = new(false);
    private readonly State<string> _lastNav = new("Hover or click any section in the header");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        bool safeArea = _safeArea.Value;
        string lastNav = _lastNav.Value;

        var safeToggle = new UIButton(safeArea ? "Show safe area: On" : "Show safe area")
        {
            Class = safeArea
                ? "h-7 rounded-pill border border-accent/40 bg-accent-subtle px-2.5 text-xs font-medium text-accent cursor-pointer"
                : "h-7 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => _safeArea.Value = !_safeArea.Peek(),
        };
        safeToggle.Attributes["type"] = "button";

        return new Div
        {
            Class = "relative flex w-full max-w-[740px] min-h-[340px] flex-col gap-5",
            Children =
            [
                new MegaMenuMorph
                {
                    BrandName = "Tally",
                    CurrentSectionId = "products",
                    ShowSafeArea = safeArea,
                    PlainLinks = ["Pricing"],
                    Actions = [new MegaMenuAction("Sign in"), new MegaMenuAction("Start now", Primary: true)],
                    Sections = MegaMenuMorphDemo.TallySections,
                    OnNavigate = dest =>
                    {
                        _lastNav.Value = "Navigated to " + dest;
                        Toasts?.Show("Tally", "Opened " + dest, ToastTone.Info, 1800);
                    },
                },
                new Div
                {
                    Class = "flex flex-col gap-2 rounded-panel border border-border-subtle bg-surface p-5 text-center",
                    Children =
                    [
                        new UIText("Get paid in 46 currencies, settle in yours")
                        {
                            Class = "text-base font-semibold tracking-tight text-foreground",
                        },
                        new UIText("One integration for checkout, subscriptions and payouts, with fraud scoring and reconciliation built in.")
                        {
                            Class = "text-xs text-secondary max-w-[480px] mx-auto",
                        },
                        new Div
                        {
                            Class = "mt-2 flex flex-wrap items-center justify-center gap-3",
                            Children =
                            [
                                new UIText(lastNav) { Class = "text-xs font-medium text-muted" },
                                safeToggle,
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class MegaMenuStandaloneShowcase : Component
{
    private readonly State<string> _status = new("Sweep across Product, Teams, and Resources");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        return new Div
        {
            Class = "relative flex w-full max-w-[740px] min-h-[320px] flex-col items-center justify-between gap-6 py-2",
            Children =
            [
                new MegaMenuMorph
                {
                    Label = "Workspace",
                    Sections = MegaMenuMorphDemo.StandaloneSections,
                    PlainLinks = ["Pricing"],
                    OnNavigate = dest =>
                    {
                        _status.Value = "Selected " + dest;
                        Toasts?.Show("Workspace", "Opened " + dest, ToastTone.Info, 1600);
                    },
                },
                new UIText(_status.Value)
                {
                    Class = "text-xs font-medium text-muted text-center",
                },
            ],
        };
    }
}

internal sealed partial class MegaMenuKeyboardShowcase : Component
{
    private readonly State<string> _status = new("Click a trigger or press Tab, ArrowRight, ArrowDown, Escape");

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        return new Div
        {
            Class = "relative flex w-full max-w-[740px] min-h-[320px] flex-col gap-5",
            Children =
            [
                new MegaMenuMorph
                {
                    BrandName = "Tally",
                    OpensOnHover = false,
                    PlainLinks = ["Pricing"],
                    Sections = MegaMenuMorphDemo.TallySections,
                    OnNavigate = dest =>
                    {
                        _status.Value = "Activated " + dest;
                        Toasts?.Show("Keyboard nav", "Opened " + dest, ToastTone.Info, 1600);
                    },
                },
                new UIText(_status.Value)
                {
                    Class = "text-xs font-medium text-muted text-center",
                },
            ],
        };
    }
}
