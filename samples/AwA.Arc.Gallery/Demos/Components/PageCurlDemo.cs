using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class PageCurlDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-playful",
            "PageCurl",
            new SpecialDemoItem(
                "PageCurl",
                "Interactive folding book with perpendicular-bisector fold geometry, unmirrored back-page flap, cylindrical lit curl, downward cast shadow, hover peeks, and keyboard navigation.",
                static () => new PageCurlShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of all official ArcGallery <c>Demos/Playful/PageCurl</c> tabs:
/// <c>Preview</c> (Slow mornings 8-page magazine), <c>Compact</c> (Menu 3-page booklet), and
/// <c>Template</c> (Field guide 7-page data-driven booklet with spread readout).
/// </summary>
internal sealed partial class PageCurlShowcase : Component
{
    private static readonly IReadOnlyList<object> s_fieldGuideItems =
    [
        "Ferns",
        "Unfurl in damp shade and need very little.",
        "Lavender",
        "Wants sun, dry feet and a hard prune in spring.",
        "Mint",
        "Give it a pot of its own; it will take the bed otherwise.",
        "Thyme",
    ];

    private readonly State<string> _tab = new("preview");
    private readonly State<int> _templateSpread = new(0);

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("compact", "Compact", activeTab == "compact"),
                BuildTab("template", "Template", activeTab == "template"),
            ],
        };
        tabs.Attributes["data-slot"] = "page-curl-demo-tabs";

        Node stage = activeTab switch
        {
            "compact" => BuildCompactDemo(),
            "template" => BuildTemplateDemo(),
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
        btn.Attributes["data-slot"] = $"page-curl-demo-tab-{id}";
        return btn;
    }

    /// <summary>
    /// Official ArcGallery <c>Demos/Playful/PageCurl/Preview.axaml</c>:
    /// 8-page "Slow mornings" magazine with cover alone on the right, paired spreads, and back cover alone on the left.
    /// </summary>
    private static Node BuildPreviewDemo()
    {
        var book = new PageCurl
        {
            Label = "Slow mornings",
            MaxWidth = 520f,
            PageAspect = 0.72,
            Hint = "Drag the corner",
            Tease = true,
            ShowControls = true,
            Children = BuildSlowMorningsPages(),
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface/50 px-6",
            Style = "padding-top: 48px; padding-bottom: 16px; overflow: visible;",
            Children = [book],
        };
    }

    /// <summary>
    /// Official ArcGallery <c>Demos/Playful/PageCurl/Compact.axaml</c>:
    /// Narrow, squarer 3-page "Menu" booklet (Width 288, PageAspect 0.9, no controls, no hint, no tease).
    /// </summary>
    private static Node BuildCompactDemo()
    {
        var tokens = ArcThemeManager.Tokens;
        var book = new PageCurl
        {
            Label = "Menu",
            Width = 288f,
            PageAspect = 0.9,
            ShowControls = false,
            Hint = null,
            Tease = false,
            Children =
            [
                // 1: Cover
                new Div
                {
                    Class = "flex h-full w-full flex-col justify-end p-4",
                    Style = FormattableString.Invariant($"background: #{tokens.Series4.R:X2}{tokens.Series4.G:X2}{tokens.Series4.B:X2};"),
                    Children =
                    [
                        new UIText("Menu")
                        {
                            Class = "font-semibold leading-none",
                            Style = FormattableString.Invariant($"font-size: 26px; color: #{tokens.AccentForeground.R:X2}{tokens.AccentForeground.G:X2}{tokens.AccentForeground.B:X2};"),
                        },
                    ],
                },
                // 2: Starters
                new Div
                {
                    Class = "flex h-full w-full flex-col gap-1.5 p-4",
                    Style = "padding-top: 18px;",
                    Children =
                    [
                        new UIText("Starters") { Class = "font-semibold text-foreground", Style = "font-size: 16px; margin-bottom: 3px;" },
                        new UIText("Pickled radish") { Class = "text-xs text-secondary" },
                        new UIText("Warm olives") { Class = "text-xs text-secondary" },
                        new UIText("Brown butter bread") { Class = "text-xs text-secondary" },
                    ],
                },
                // 3: Mains
                new Div
                {
                    Class = "flex h-full w-full flex-col gap-1.5 p-4",
                    Style = "padding-top: 18px;",
                    Children =
                    [
                        new UIText("Mains") { Class = "font-semibold text-foreground", Style = "font-size: 16px; margin-bottom: 3px;" },
                        new UIText("Roast squash") { Class = "text-xs text-secondary" },
                        new UIText("Barley and mushrooms") { Class = "text-xs text-secondary" },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface/50 px-6",
            Style = "padding-top: 40px; padding-bottom: 32px; overflow: visible;",
            Children = [book],
        };
    }

    /// <summary>
    /// Official ArcGallery <c>Demos/Playful/PageCurl/Template.axaml</c>:
    /// 7-page "Field guide" built from plain string items via <see cref="PageCurl.PageTemplate"/> and live Spread readout.
    /// </summary>
    private Node BuildTemplateDemo()
    {
        int spread = _templateSpread.Value;
        int maxSpread = Math.Max(0, (s_fieldGuideItems.Count + 1) / 2 - 1);

        var book = new PageCurl
        {
            Label = "Field guide",
            Width = 480f,
            PageAspect = 0.72,
            Tease = false,
            Hint = null,
            ShowControls = true,
            Items = s_fieldGuideItems,
            PageTemplate = static item => new Div
            {
                Class = "flex h-full w-full items-center p-5",
                Children =
                [
                    new UIText(item?.ToString() ?? "")
                    {
                        Class = "font-semibold leading-snug text-foreground",
                        Style = "font-size: 19px;",
                    },
                ],
            },
            OnSpreadChanged = next => _templateSpread.Value = next,
        };

        string readoutText = spread == 0
            ? "Spread 0"
            : FormattableString.Invariant($"Spread {spread} of {maxSpread}");

        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-3 rounded-panel border border-border-subtle bg-surface/50 px-6",
            Style = "padding-top: 40px; padding-bottom: 24px; overflow: visible;",
            Children =
            [
                book,
                new UIText(readoutText)
                {
                    Class = "text-xs tabular-nums text-muted",
                },
            ],
        };
    }

    /// <summary>
    /// Builds the 8 editorial pages of the official "Slow mornings" magazine with deterministic
    /// atmospheric vector plates (zero external network dependency).
    /// </summary>
    internal static NodeList BuildSlowMorningsPages()
    {
        return
        [
            // 1: Front Cover
            new Div
            {
                Class = "relative h-full w-full overflow-hidden",
                Style = "background: #2B2622;",
                Children =
                [
                    new DrawingSurface(PaintCoverArtwork)
                    {
                        Width = 260f,
                        Height = 361f,
                        Class = "pointer-events-none absolute inset-0 h-full w-full",
                    },
                    new Div
                    {
                        Class = "pointer-events-none absolute inset-0",
                        Style = "background: linear-gradient(180deg, rgba(0,0,0,0) 45%, rgba(0,0,0,0.69) 100%);",
                    },
                    new Div
                    {
                        Class = "absolute inset-x-0 bottom-0 flex flex-col gap-1",
                        Style = "padding: 0 20px 22px 20px;",
                        Children =
                        [
                            new UIText("No. 07") { Style = "font-size: 11px; color: rgba(255,255,255,0.85);" },
                            new UIText("Slow mornings") { Class = "font-semibold leading-tight", Style = "font-size: 23px; color: #FFFFFF;" },
                        ],
                    },
                ],
            },

            // 2: Essay opening
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-center",
                Style = "padding: 22px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2.5",
                        Children =
                        [
                            new UIText("Going nowhere, carefully") { Class = "font-semibold leading-snug text-foreground", Style = "font-size: 20px;" },
                            new UIText("Five places to stand still for an hour: a road, a shore, a field and two windows. Nothing happens in them, and that is the point.")
                            {
                                Class = "text-xs leading-relaxed text-secondary",
                            },
                        ],
                    },
                    new UIText("2")
                    {
                        Class = "absolute font-mono text-[11px] tabular-nums text-muted",
                        Style = "right: 22px; bottom: 18px;",
                    },
                ],
            },

            // 3: Plate one
            new Div
            {
                Class = "relative flex h-full w-full flex-col",
                Style = "padding: 22px 20px 18px 20px; gap: 10px;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full overflow-hidden rounded-[2px]",
                        Style = "height: 196px;",
                        Children =
                        [
                            new DrawingSurface(PaintPlateOneArtwork)
                            {
                                Width = 220f,
                                Height = 196f,
                                Class = "block h-full w-full",
                            },
                        ],
                    },
                    new UIText("Plate one. Taken before anyone else was up.") { Class = "text-[11px] leading-snug text-secondary" },
                    new UIText("3")
                    {
                        Class = "absolute font-mono text-[11px] tabular-nums text-muted",
                        Style = "right: 22px; bottom: 18px;",
                    },
                ],
            },

            // 4: Plate two
            new Div
            {
                Class = "relative flex h-full w-full flex-col",
                Style = "padding: 22px 20px 18px 20px; gap: 10px;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full overflow-hidden rounded-[2px]",
                        Style = "height: 230px;",
                        Children =
                        [
                            new DrawingSurface(PaintPlateTwoArtwork)
                            {
                                Width = 220f,
                                Height = 230f,
                                Class = "block h-full w-full",
                            },
                        ],
                    },
                    new UIText("Plate two. The same view, an hour later.") { Class = "text-[11px] leading-snug text-secondary" },
                    new UIText("4")
                    {
                        Class = "absolute font-mono text-[11px] tabular-nums text-muted",
                        Style = "left: 22px; bottom: 18px;",
                    },
                ],
            },

            // 5: Pull quote
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-center",
                Style = "padding: 22px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new UIText("\u201CThe best part of the trip was the part where we stopped.\u201D")
                            {
                                Class = "font-semibold leading-snug text-foreground",
                                Style = "font-size: 21px;",
                            },
                            new UIText("Noor Haddad, walker") { Class = "text-[11px] text-secondary" },
                        ],
                    },
                    new UIText("5")
                    {
                        Class = "absolute font-mono text-[11px] tabular-nums text-muted",
                        Style = "right: 22px; bottom: 18px;",
                    },
                ],
            },

            // 6: Full-bleed atmospheric field plate
            new Div
            {
                Class = "relative h-full w-full overflow-hidden",
                Style = "background: #2B2622;",
                Children =
                [
                    new DrawingSurface(PaintPlateSixArtwork)
                    {
                        Width = 260f,
                        Height = 361f,
                        Class = "block h-full w-full",
                    },
                ],
            },

            // 7: Next issue
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-center",
                Style = "padding: 22px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2.5",
                        Children =
                        [
                            new UIText("Next issue") { Class = "font-semibold leading-snug text-foreground", Style = "font-size: 20px;" },
                            new UIText("Late evenings: porches, platforms and the last bus home.") { Class = "text-xs leading-relaxed text-secondary" },
                        ],
                    },
                    new UIText("7")
                    {
                        Class = "absolute font-mono text-[11px] tabular-nums text-muted",
                        Style = "right: 22px; bottom: 18px;",
                    },
                ],
            },

            // 8: Back cover
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-end",
                Style = "background: #2B2622; padding: 0 20px 22px 20px;",
                Children =
                [
                    new UIText("Slow mornings \u00B7 No. 07") { Style = "font-size: 11px; color: rgba(255,255,255,0.70);" },
                ],
            },
        ];
    }

    private static void PaintCoverArtwork(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        // Warm misty dawn sky over quiet coastal headland
        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h * 0.65f),
            ExpandStops16([
                new GradientStop(0.0f, new Color(0.24f, 0.25f, 0.30f, 1f)),
                new GradientStop(0.55f, new Color(0.62f, 0.51f, 0.45f, 1f)),
                new GradientStop(1.0f, new Color(0.89f, 0.74f, 0.59f, 1f)),
            ]));
        dc.FillRect(r, new Paint(sky));

        // Soft morning sun haze
        var sunGlow = new RadialGradientBrush(
            new Point(w * 0.64f, h * 0.44f),
            w * 0.58f,
            ExpandStops16([
                new GradientStop(0.0f, new Color(1.0f, 0.94f, 0.80f, 0.90f)),
                new GradientStop(0.4f, new Color(0.95f, 0.76f, 0.56f, 0.45f)),
                new GradientStop(1.0f, new Color(0.95f, 0.76f, 0.56f, 0.0f)),
            ]));
        dc.FillCircle(new Point(w * 0.64f, h * 0.44f), w * 0.58f, new Paint(sunGlow));

        // Distant ridge
        var ridge1 = new PathBuilder();
        ridge1.MoveTo(0f, h * 0.60f);
        ridge1.LineTo(w * 0.28f, h * 0.52f);
        ridge1.LineTo(w * 0.58f, h * 0.58f);
        ridge1.LineTo(w * 0.85f, h * 0.53f);
        ridge1.LineTo(w, h * 0.56f);
        ridge1.LineTo(w, h);
        ridge1.LineTo(0f, h);
        ridge1.Close();
        dc.FillPath(ridge1.ToPath(), new Color(0.29f, 0.25f, 0.24f, 0.82f));

        // Calm sea & foreground headland
        var sea = new LinearGradientBrush(
            new Point(0f, h * 0.58f),
            new Point(0f, h),
            ExpandStops16([
                new GradientStop(0.0f, new Color(0.36f, 0.32f, 0.30f, 0.85f)),
                new GradientStop(1.0f, new Color(0.14f, 0.12f, 0.11f, 1f)),
            ]));
        dc.FillRect(new Rect(0f, h * 0.58f, w, h * 0.42f), new Paint(sea));

        // Soft sunlit water reflection (clipped below horizon)
        dc.Save();
        dc.ClipRect(new Rect(0f, h * 0.58f, w, h * 0.42f));
        var shimmer = new RadialGradientBrush(
            new Point(w * 0.64f, h * 0.60f),
            w * 0.34f,
            ExpandStops16([
                new GradientStop(0.0f, new Color(1f, 0.90f, 0.72f, 0.32f)),
                new GradientStop(0.45f, new Color(1f, 0.86f, 0.66f, 0.12f)),
                new GradientStop(1.0f, new Color(1f, 0.86f, 0.66f, 0.0f)),
            ]));
        dc.FillCircle(new Point(w * 0.64f, h * 0.60f), w * 0.34f, new Paint(shimmer));
        dc.Restore();

        // Bottom title scrim for legible cover typography
        var scrim = new LinearGradientBrush(
            new Point(0f, h * 0.45f),
            new Point(0f, h),
            ExpandStops16([
                new GradientStop(0.0f, new Color(0f, 0f, 0f, 0f)),
                new GradientStop(1.0f, new Color(0f, 0f, 0f, 0.68f)),
            ]));
        dc.FillRect(new Rect(0f, h * 0.45f, w, h * 0.55f), new Paint(scrim));
    }

    private static void PaintPlateOneArtwork(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        // Pre-dawn cool slate blue mist over empty road
        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h),
            ExpandStops16([
                new GradientStop(0.0f, new Color(0.22f, 0.29f, 0.38f, 1f)),
                new GradientStop(0.55f, new Color(0.56f, 0.64f, 0.70f, 1f)),
                new GradientStop(0.70f, new Color(0.84f, 0.83f, 0.80f, 1f)),
                new GradientStop(1.0f, new Color(0.28f, 0.31f, 0.33f, 1f)),
            ]));
        dc.FillRect(r, new Paint(sky));

        // Soft fog band
        dc.FillRect(new Rect(0f, h * 0.48f, w, h * 0.16f), new Color(0.92f, 0.93f, 0.94f, 0.35f));

        // Perspective quiet road
        var road = new PathBuilder();
        road.MoveTo(w * 0.44f, h * 0.62f);
        road.LineTo(w * 0.54f, h * 0.62f);
        road.LineTo(w * 0.82f, h);
        road.LineTo(w * 0.16f, h);
        road.Close();
        dc.FillPath(road.ToPath(), new Color(0.20f, 0.22f, 0.25f, 0.88f));

        // Distant tree line silhouette
        var trees = new PathBuilder();
        trees.MoveTo(0f, h * 0.64f);
        trees.LineTo(w * 0.15f, h * 0.55f);
        trees.LineTo(w * 0.34f, h * 0.60f);
        trees.LineTo(w * 0.46f, h * 0.62f);
        trees.LineTo(w * 0.46f, h * 0.66f);
        trees.LineTo(0f, h * 0.66f);
        trees.Close();
        dc.FillPath(trees.ToPath(), new Color(0.18f, 0.22f, 0.24f, 0.72f));
    }

    private static void PaintPlateTwoArtwork(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        // Same view an hour later: warm honey sunlight
        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h),
            ExpandStops16([
                new GradientStop(0.0f, new Color(0.55f, 0.70f, 0.82f, 1f)),
                new GradientStop(0.52f, new Color(0.93f, 0.86f, 0.74f, 1f)),
                new GradientStop(0.66f, new Color(0.82f, 0.72f, 0.54f, 1f)),
                new GradientStop(1.0f, new Color(0.45f, 0.42f, 0.35f, 1f)),
            ]));
        dc.FillRect(r, new Paint(sky));

        // Morning sun disc
        dc.FillCircle(new Point(w * 0.72f, h * 0.28f), w * 0.11f, new Color(1f, 0.97f, 0.88f, 0.92f));

        var road = new PathBuilder();
        road.MoveTo(w * 0.44f, h * 0.62f);
        road.LineTo(w * 0.54f, h * 0.62f);
        road.LineTo(w * 0.82f, h);
        road.LineTo(w * 0.16f, h);
        road.Close();
        dc.FillPath(road.ToPath(), new Color(0.38f, 0.35f, 0.32f, 0.82f));
    }

    private static void PaintPlateSixArtwork(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        // Tall grass field in warm golden shadow
        var bg = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h),
            ExpandStops16([
                new GradientStop(0.0f, new Color(0.32f, 0.36f, 0.32f, 1f)),
                new GradientStop(0.42f, new Color(0.58f, 0.56f, 0.44f, 1f)),
                new GradientStop(1.0f, new Color(0.18f, 0.19f, 0.15f, 1f)),
            ]));
        dc.FillRect(r, new Paint(bg));

        var glow = new RadialGradientBrush(
            new Point(w * 0.35f, h * 0.30f),
            w * 0.65f,
            ExpandStops16([
                new GradientStop(0.0f, new Color(0.96f, 0.88f, 0.66f, 0.55f)),
                new GradientStop(1.0f, new Color(0.96f, 0.88f, 0.66f, 0.0f)),
            ]));
        dc.FillCircle(new Point(w * 0.35f, h * 0.30f), w * 0.65f, new Paint(glow));

        // Layered botanical field stems
        var stroke = new Stroke(1.4f, StrokeCap.Round, StrokeJoin.Round);
        for (int i = 0; i < 18; i++)
        {
            float fx = w * ((i + 0.5f) / 18f);
            float lean = ((i % 5) - 2) * 10f;
            float topY = h * (0.48f + (i % 4) * 0.07f);
            dc.DrawLine(
                new Point(fx, h),
                new Point(fx + lean, topY),
                new Color(0.94f, 0.88f, 0.72f, 0.18f + (i % 3) * 0.08f),
                stroke);
        }
    }

    private static GradientStop[] ExpandStops16(ReadOnlySpan<GradientStop> stops)
    {
        const int TargetCount = 16;
        if (stops.Length >= TargetCount) return stops.ToArray();
        int intervals = stops.Length - 1;
        Span<int> counts = stackalloc int[intervals];
        counts.Fill(1);
        int total = intervals;
        while (total < TargetCount - 1)
        {
            int best = 0;
            float bestSpan = -1f;
            for (int i = 0; i < intervals; i++)
            {
                float span = MathF.Max(0f, stops[i + 1].Offset - stops[i].Offset) / counts[i];
                if (span > bestSpan) { bestSpan = span; best = i; }
            }
            counts[best]++;
            total++;
        }
        var result = new GradientStop[TargetCount];
        int dst = 0;
        result[dst++] = stops[0];
        for (int i = 0; i < intervals; i++)
        {
            var a = stops[i];
            var b = stops[i + 1];
            int segs = counts[i];
            for (int s = 1; s <= segs; s++)
            {
                if (s == segs) { result[dst++] = b; continue; }
                float u = s / (float)segs;
                float inv = 1f - u;
                float alpha = a.Color.A * inv + b.Color.A * u;
                var color = alpha <= 1e-6f
                    ? Color.Transparent
                    : new Color(
                        Math.Clamp((a.Color.R * a.Color.A * inv + b.Color.R * b.Color.A * u) / alpha, 0f, 1f),
                        Math.Clamp((a.Color.G * a.Color.A * inv + b.Color.G * b.Color.A * u) / alpha, 0f, 1f),
                        Math.Clamp((a.Color.B * a.Color.A * inv + b.Color.B * b.Color.A * u) / alpha, 0f, 1f),
                        Math.Clamp(alpha, 0f, 1f));
                result[dst++] = new GradientStop(a.Offset + (b.Offset - a.Offset) * u, color);
            }
        }
        return result;
    }
}
