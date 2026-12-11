using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="PageViewer"/>, overriding <c>"page-viewer"</c>
/// with an interactive Playground (Single / Continuous / Two-page spread layouts, Fit-Width / Fit-Height /
/// Fit-Page / Actual-Size / custom Zoom 25%–400%, 0°/90°/180°/270° rotation, Pan/Select interaction,
/// keyboard shortcuts, and Full/Reduced/Off motion), a 120-page virtualized stress showcase with live
/// BuildCount/PaintCount telemetry, and a Bitmap <see cref="ImagePageSource"/> + <see cref="PageLayer"/> demo.
/// </summary>
public static partial class PageViewerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("page-viewer", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "PageViewer",
            [
                new PlaygroundKnob(
                    "LayoutMode",
                    PlaygroundKnobKind.Choice,
                    "Continuous",
                    Group: "Layout",
                    Choices:
                    [
                        new("Single", "Single"),
                        new("Continuous", "Continuous"),
                        new("TwoPage", "Two-page"),
                    ]),
                new PlaygroundKnob(
                    "FitMode",
                    PlaygroundKnobKind.Choice,
                    "None",
                    Group: "Zoom",
                    Choices:
                    [
                        new("None", "Manual"),
                        new("Width", "Fit width"),
                        new("Height", "Fit height"),
                        new("Page", "Fit page"),
                    ]),
                new PlaygroundKnob(
                    "InteractionMode",
                    PlaygroundKnobKind.Choice,
                    "Select",
                    Group: "Interaction",
                    Choices:
                    [
                        new("Select", "Select"),
                        new("Pan", "Pan"),
                    ]),
                new PlaygroundKnob("ShowToolbar", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ShowRotationControls", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, toasts) => new PlaygroundHost
            {
                LayoutMode = ParseLayout(KnobString(values, "LayoutMode", "Continuous")),
                FitMode = ParseFit(KnobString(values, "FitMode", "None")),
                InteractionMode = ParseInteraction(KnobString(values, "InteractionMode", "Select")),
                ShowToolbar = KnobBool(values, "ShowToolbar", true),
                ShowRotationControls = KnobBool(values, "ShowRotationControls", true),
                Motion = ParseMotion(KnobString(values, "Motion", "Full")),
                Toasts = toasts,
            },
            values =>
            {
                string layout = KnobString(values, "LayoutMode", "Continuous");
                string fit = KnobString(values, "FitMode", "None");
                string interaction = KnobString(values, "InteractionMode", "Select");
                bool toolbar = KnobBool(values, "ShowToolbar", true);
                bool rot = KnobBool(values, "ShowRotationControls", true);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<PageViewer Pages=\"@_pages\" ViewportHeight=\"420\"");
                if (!string.Equals(layout, "Single", StringComparison.Ordinal)) sb.Append($" DefaultLayoutMode=\"PageLayoutMode.{layout}\"");
                if (!string.Equals(fit, "None", StringComparison.Ordinal)) sb.Append($" DefaultFitMode=\"PageFitMode.{fit}\"");
                if (!string.Equals(interaction, "Select", StringComparison.Ordinal)) sb.Append($" DefaultInteractionMode=\"PageInteractionMode.{interaction}\"");
                if (!toolbar) sb.Append(" ShowToolbar=\"false\"");
                if (!rot) sb.Append(" ShowRotationControls=\"false\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string layout = KnobString(values, "LayoutMode", "Continuous");
                string fit = KnobString(values, "FitMode", "None");
                string interaction = KnobString(values, "InteractionMode", "Select");
                bool toolbar = KnobBool(values, "ShowToolbar", true);
                bool rot = KnobBool(values, "ShowRotationControls", true);

                var sb = new StringBuilder();
                sb.AppendLine("new PageViewer");
                sb.AppendLine("{");
                sb.AppendLine("    Pages = pages,");
                sb.AppendLine("    ViewportHeight = 420f,");
                if (!string.Equals(layout, "Single", StringComparison.Ordinal)) sb.AppendLine($"    DefaultLayoutMode = PageLayoutMode.{layout},");
                if (!string.Equals(fit, "None", StringComparison.Ordinal)) sb.AppendLine($"    DefaultFitMode = PageFitMode.{fit},");
                if (!string.Equals(interaction, "Select", StringComparison.Ordinal)) sb.AppendLine($"    DefaultInteractionMode = PageInteractionMode.{interaction},");
                if (!toolbar) sb.AppendLine("    ShowToolbar = false,");
                if (!rot) sb.AppendLine("    ShowRotationControls = false,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive PageViewer",
                    "Multi-page document viewer with Single, Continuous, and Two-page spread layouts, Fit-Width/Fit-Page/Actual-Size/25%–400% zoom with wheel-zoom, page jump input, 0°/90°/180°/270° rotation, keyboard shortcuts (PageUp/PageDown/Home/End/+/-/0/R), and crisp white paper sheets on a retained DrawingSurface.",
                    toasts => new PlaygroundHost { Toasts = toasts },
                    """
                    new PageViewer
                    {
                        Pages = specPages,
                        DefaultLayoutMode = PageLayoutMode.Continuous,
                        ViewportHeight = 420f,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    <PageViewer Pages="@specPages" DefaultLayoutMode="PageLayoutMode.Continuous" ViewportHeight="420" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "120-page virtualized continuous document",
                    "O(log n) cumulative-height layout and retained DrawingSurface virtualization materialize only the visible pages regardless of document length, keeping per-frame DOM rebuilds strictly at 0 during continuous scroll and zoom.",
                    _ => new VirtualizedHundredPageDemo(),
                    """
                    new PageViewer
                    {
                        Pages = hundredPages,
                        DefaultLayoutMode = PageLayoutMode.Continuous,
                        ViewportHeight = 360f,
                    };
                    """,
                    AwauiCode: """
                    <PageViewer Pages="@hundredPages" DefaultLayoutMode="PageLayoutMode.Continuous" ViewportHeight="360" />
                    """),
                new ComponentDemoSection(
                    "Two-page spread & on-demand IPageSource",
                    "Side-by-side book spread layout backed by an LRU-cached IPageSource bitmap renderer with zero PaintSurface overhead.",
                    _ => new TwoPageSpreadDemo(),
                    """
                    new PageViewer
                    {
                        PageSource = bitmapSource,
                        DefaultLayoutMode = PageLayoutMode.TwoPage,
                        DefaultFitMode = PageFitMode.Width,
                        ViewportHeight = 360f,
                    };
                    """,
                    AwauiCode: """
                    <PageViewer PageSource="@bitmapSource" DefaultLayoutMode="PageLayoutMode.TwoPage" DefaultFitMode="PageFitMode.Width" ViewportHeight="360" />
                    """),
            ],
            [
                new("Pages", "IReadOnlyList<PageViewerPage>", "[]", "Declarative document pages with Width, Height, Title, Content, or Bitmap Image."),
                new("PageSource", "IPageSource?", "null", "On-demand asynchronous page renderer with LRU byte-budgeted caching (takes precedence over Pages)."),
                new("ItemsSource", "IEnumerable?", "null", "Collection of Bitmaps, PageImages, or PageViewerPages wrapped in ImagePageSource."),
                new("CurrentPage / DefaultPage", "int? / int", "null / 0", "Controlled or uncontrolled zero-based active page index."),
                new("Zoom / DefaultZoom", "double? / double", "null / 1.0", "Controlled or uncontrolled zoom factor clamped to [MinZoom, MaxZoom]."),
                new("MinZoom / MaxZoom", "double", "0.25 / 4.0", "Zoom bounds (25%–400% by default; configurable up to 10%–800%)."),
                new("LayoutMode / DefaultLayoutMode", "PageLayoutMode", "Single", "Single page, Continuous vertical scroll, or TwoPage side-by-side spread."),
                new("FitMode / DefaultFitMode", "PageFitMode", "None", "Manual zoom (None), Fit Width, Fit Height, or Fit Page."),
                new("InteractionMode", "PageInteractionMode", "Select", "Select (dispatches to PageLayers) or Pan (hand drag scrolling)."),
                new("Rotation / DefaultRotation", "int? / int", "null / 0", "Discrete 0°, 90°, 180°, or 270° page rotation."),
                new("RenderCacheBytes", "long", "192 MB", "LRU rendered bitmap cache byte budget (never evicts visible pages)."),
                new("ShowToolbar / ShowRotationControls", "bool", "true", "Toggles the viewer toolbar and rotation buttons."),
                new("MotionLevel", "ArcMotionLevel?", "null", "Overrides global motion level (Full, Reduced, Off)."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static PageLayoutMode ParseLayout(string value) => value switch
    {
        "Single" => PageLayoutMode.Single,
        "TwoPage" => PageLayoutMode.TwoPage,
        _ => PageLayoutMode.Continuous,
    };

    private static PageFitMode ParseFit(string value) => value switch
    {
        "Width" => PageFitMode.Width,
        "Height" => PageFitMode.Height,
        "Page" => PageFitMode.Page,
        _ => PageFitMode.None,
    };

    private static PageInteractionMode ParseInteraction(string value) => value switch
    {
        "Pan" => PageInteractionMode.Pan,
        _ => PageInteractionMode.Select,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static IReadOnlyList<PageViewerPage> CreateEditorialPages() =>
    [
        MakePaperPage("p1", "01 · Design Specification", "Arc PageViewer renders white paper sheets on a neutral OKLCH canvas with realistic elevation shadows in both Light and Dark themes."),
        MakePaperPage("p2", "02 · O(log n) Layout Engine", "Cumulative page heights enable instant visible-range queries, binary-searched hit testing, and zero-cost zoom scaling across thousands of pages."),
        MakePaperPage("p3", "03 · LRU Render Scheduler", "Visible pages ± 1 are prioritized nearest to the viewport center, capped at 16 MP with viewport detail regions and a strict 192 MB byte budget."),
        MakePaperPage("p4", "04 · Zero Per-Frame DOM Rebuilds", "Continuous scrolling, wheel-zoom about the pointer, pan dragging, and spring transitions repaint the retained DrawingSurface with constant BuildCount."),
    ];

    private static PageViewerPage MakePaperPage(string id, string heading, string body) => new(
        id,
        heading,
        Width: 380f,
        Height: 480f,
        Content: new Div
        {
            Class = "flex h-full w-full flex-col justify-between p-6 text-[#18181B]",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new UIText(heading) { Class = "text-base font-semibold tracking-tight text-[#18181B]" },
                        new Div { Class = "h-px w-full bg-[#E4E4E7]" },
                        new UIText(body) { Class = "text-xs leading-relaxed text-[#52525B]" },
                    ],
                },
                new UIText("AwA.Arc · Retained DrawingSurface") { Class = "self-end text-[10px] font-medium tabular-nums text-[#71717A]" },
            ],
        });

    private sealed partial class PlaygroundHost : Component
    {
        private readonly IReadOnlyList<PageViewerPage> _pages = CreateEditorialPages();

        public PageLayoutMode LayoutMode { get; set; } = PageLayoutMode.Continuous;
        public PageFitMode FitMode { get; set; } = PageFitMode.None;
        public PageInteractionMode InteractionMode { get; set; } = PageInteractionMode.Select;
        public bool ShowToolbar { get; set; } = true;
        public bool ShowRotationControls { get; set; } = true;
        public ArcMotionLevel Motion { get; set; } = ArcMotionLevel.Full;
        public ToastStore? Toasts { get; set; }

        protected override Node Build() => new PageViewer
        {
            Pages = _pages,
            DefaultLayoutMode = LayoutMode,
            DefaultFitMode = FitMode,
            DefaultInteractionMode = InteractionMode,
            ShowToolbar = ShowToolbar,
            ShowRotationControls = ShowRotationControls,
            MotionLevel = Motion,
            ViewportHeight = 420f,
            CurrentPageChanged = page => Toasts?.Show("Page changed", $"Page {page + 1} of {_pages.Count}", ToastTone.Info, 1200),
        };
    }

    private sealed partial class VirtualizedHundredPageDemo : Component
    {
        private readonly IReadOnlyList<PageViewerPage> _pages;

        public VirtualizedHundredPageDemo()
        {
            var list = new PageViewerPage[120];
            for (int i = 0; i < list.Length; i++)
            {
                list[i] = new PageViewerPage(
                    "v-" + i.ToString(CultureInfo.InvariantCulture),
                    "Section " + (i + 1).ToString(CultureInfo.InvariantCulture) + " · Virtualized Sheet",
                    Width: 360f,
                    Height: 460f);
            }
            _pages = list;
        }

        protected override Node Build() => new PageViewer
        {
            Pages = _pages,
            DefaultLayoutMode = PageLayoutMode.Continuous,
            ViewportHeight = 360f,
        };
    }

    private sealed partial class TwoPageSpreadDemo : Component
    {
        private readonly IReadOnlyList<PageViewerPage> _pages;

        public TwoPageSpreadDemo()
        {
            _pages =
            [
                MakePaperPage("s1", "Cover · Left Sheet", "Two-page spread arranges consecutive pages side by side with a 12px gutter."),
                MakePaperPage("s2", "Page 2 · Right Sheet", "Fit-Width computes the widest spread row so both sheets stay framed symmetrically."),
                MakePaperPage("s3", "Page 3 · Left Sheet", "Rotate CW/CCW swaps effective width and height across every spread row."),
                MakePaperPage("s4", "Page 4 · Right Sheet", "Keyboard PageUp/PageDown/Home/End and +/-/0 work seamlessly."),
            ];
        }

        protected override Node Build() => new PageViewer
        {
            Pages = _pages,
            DefaultLayoutMode = PageLayoutMode.TwoPage,
            DefaultFitMode = PageFitMode.Width,
            ViewportHeight = 360f,
        };
    }
}
