using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Single architectural stratum rendered in <see cref="ExplodedView"/>.</summary>
public sealed record ExplodedLayer(string Id, string Name, string Tagline, string Caption, IReadOnlyList<string> Highlights, int ColorIndex);

/// <summary>
/// Layered product architecture explorer with an explode/collapse slider (0%–100%),
/// selectable layers (UI Chrome, State &amp; Motion, Data Graph, API Edge, Storage),
/// tipped isometric stack visualization, callout labels, and layer focus caption.
/// </summary>
public sealed partial class ExplodedView : Component
{
    private readonly State<double> _explodePct = new(72.0);
    private readonly State<string> _selectedLayerId = new("motion");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Exploded architecture stack";
    public string Subtitle { get; set; } = "Drag the explode slider to separate system layers and inspect each stratum's responsibilities.";
    public IReadOnlyList<ExplodedLayer> Layers { get; set; } = DefaultLayers;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var layers = Layers ?? Array.Empty<ExplodedLayer>();
        if (layers.Count == 0)
        {
            return BlockParts.Shell("arc-block-exploded-view", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        double pct = Math.Clamp(_explodePct.Value, 0, 100);
        double t = pct / 100.0;
        string selId = _selectedLayerId.Value;
        int selIdx = 0;
        for (int i = 0; i < layers.Count; i++)
        {
            if (string.Equals(layers[i].Id, selId, StringComparison.Ordinal)) { selIdx = i; break; }
        }
        var active = layers[selIdx];

        var presets = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                BlockParts.PillButton("Collapsed", pct <= 5, () => { _explodePct.Value = 0; _announcement.Value = "Collapsed architecture stack."; }),
                BlockParts.PillButton("Exploded", pct >= 85, () => { _explodePct.Value = 100; _announcement.Value = "Fully exploded architecture stack."; }),
            ],
        };

        // Tipped isometric layer stack on PaintSurface
        Color surfaceBg = tokens.SurfaceMuted;
        Color cardFill = tokens.Surface;
        Color borderCol = tokens.BorderStrong;
        Color focusCol = tokens.Foreground;

        var surface = new PaintSurface((dc, bounds) =>
        {
            dc.FillRoundRect(new RoundRect(bounds, 12f), ArcColor.WithOpacity(surfaceBg, 0.45));
            float cx = bounds.Left + bounds.Width * 0.5f;
            float baseCy = bounds.Top + bounds.Height * 0.54f;
            float halfW = bounds.Width * 0.28f;
            float halfH = 38f + (float)(1.0 - t) * 14f;
            float skew = (float)(t * 34.0);
            float spacing = (float)(t * 42.0);
            int n = layers.Count;

            // Draw bottom-to-top so upper layers overlap cleanly
            for (int i = n - 1; i >= 0; i--)
            {
                float offsetFromMid = (i - (n - 1) * 0.5f);
                float cy = baseCy + offsetFromMid * spacing;
                bool isSel = i == selIdx;
                if (isSel && t > 0.15) cy -= 6f;

                Color accent = BlockParts.SeriesColor(layers[i].ColorIndex);
                Point p0 = new(cx - halfW + skew, cy - halfH * 0.5f);
                Point p1 = new(cx + halfW + skew, cy - halfH * 0.5f);
                Point p2 = new(cx + halfW - skew, cy + halfH * 0.5f);
                Point p3 = new(cx - halfW - skew, cy + halfH * 0.5f);

                // Drop shadow rim
                var shadowPath = new PathBuilder();
                shadowPath.MoveTo(p0.X, p0.Y + 6f);
                shadowPath.LineTo(p1.X, p1.Y + 6f);
                shadowPath.LineTo(p2.X, p2.Y + 6f);
                shadowPath.LineTo(p3.X, p3.Y + 6f);
                shadowPath.Close();
                dc.FillPath(shadowPath.ToPath(), ArcColor.WithOpacity(focusCol, isSel ? 0.16 : 0.08));

                // Layer plane
                var plane = new PathBuilder();
                plane.MoveTo(p0);
                plane.LineTo(p1);
                plane.LineTo(p2);
                plane.LineTo(p3);
                plane.Close();
                var path = plane.ToPath();
                dc.FillPath(path, ArcColor.LerpOklab(cardFill, accent, isSel ? 0.24 : 0.09));
                dc.StrokePath(path, isSel ? accent : borderCol, new Stroke(isSel ? 2.4f : 1.2f, StrokeCap.Round, StrokeJoin.Round));

                // Internal decorative strip indicating layer detail
                dc.DrawLine(
                    new Point(p3.X + 18f, (p0.Y + p3.Y) * 0.5f),
                    new Point(p1.X - 24f, (p0.Y + p3.Y) * 0.5f),
                    ArcColor.WithOpacity(accent, isSel ? 0.85 : 0.45),
                    new Stroke(3.5f, StrokeCap.Round));

                // Callout connector line to right edge when exploded
                if (t > 0.2)
                {
                    Point edgePt = new((p1.X + p2.X) * 0.5f, cy);
                    dc.DrawLine(edgePt, new Point(bounds.Right - 22f, cy), ArcColor.WithOpacity(isSel ? accent : borderCol, 0.7), new Stroke(1.2f));
                    dc.FillCircle(edgePt, 3.5f, accent);
                }
            }
        })
        {
            Width = 520f,
            Height = 310f,
            Style = "width: 100%; height: 310px;",
            Class = "block",
        };

        // Layer picker list (sidebar)
        var layerButtons = new NodeList(layers.Count);
        for (int i = 0; i < layers.Count; i++)
        {
            var l = layers[i];
            bool isSel = i == selIdx;
            Color swatch = BlockParts.SeriesColor(l.ColorIndex);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-analytics-layer flex items-center justify-between gap-2.5 rounded-control border px-3 py-2.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSel ? "border-accent bg-accent-subtle/40" : "border-border bg-surface hover:bg-surface-muted"),
                OnClick = _ =>
                {
                    _selectedLayerId.Value = l.Id;
                    if (_explodePct.Peek() < 35) _explodePct.Value = 75;
                    _announcement.Value = "Focused layer " + l.Name;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            new Div { Class = "size-2.5 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(swatch) + ";" },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new UIText(l.Name) { Class = "text-xs font-semibold text-foreground truncate" },
                                    new UIText(l.Tagline) { Class = "text-[11px] text-muted truncate" },
                                ],
                            },
                        ],
                    },
                    new Span("L" + (layers.Count - i).ToString(CultureInfo.InvariantCulture)) { Class = "text-[10px] font-semibold text-muted tabular-nums" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = isSel ? "true" : "false";
            layerButtons.Add(btn);
        }

        // Focused layer caption card
        var highlightChips = new NodeList(active.Highlights.Count);
        for (int i = 0; i < active.Highlights.Count; i++)
        {
            highlightChips.Add(new Badge
            {
                Variant = BadgeVariant.Outline,
                Children = [new UIText(active.Highlights[i])],
            });
        }

        var captionCard = new Div
        {
            Class = "flex flex-col gap-2 rounded-panel border border-accent/40 bg-accent-subtle/25 p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(active.Name) { Class = "text-sm font-semibold text-foreground" },
                        new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(active.Tagline)] },
                    ],
                },
                new UIText(active.Caption) { Class = "text-xs text-secondary leading-relaxed" },
                new Div { Class = "flex items-center gap-1.5 flex-wrap pt-1", Children = highlightChips },
            ],
        };

        var sliderBar = new Div
        {
            Class = "flex items-center gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3",
            Children =
            [
                new UIText("Explosion") { Class = "text-xs font-semibold text-foreground shrink-0" },
                new Div
                {
                    Class = "flex-1",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 2,
                            Value = pct,
                            ValueChanged = v => _explodePct.Value = v,
                        },
                    ],
                },
                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(pct.ToString("0", CultureInfo.InvariantCulture) + "%")] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-exploded-view",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, presets, ArcIcons.Layers),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col lg:flex-row gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-1 flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4 min-w-0",
                                    Children = [surface, sliderBar],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-2 w-full lg:w-[290px] shrink-0 rounded-panel border border-border bg-surface-raised p-4",
                                    Children =
                                    [
                                        new UIText("Architecture layers") { Class = "text-xs font-semibold text-foreground pb-1 border-b border-border-subtle" },
                                        new Div { Class = "flex flex-col gap-1.5", Children = layerButtons },
                                    ],
                                },
                            ],
                        },
                        captionCard,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static readonly ExplodedLayer[] DefaultLayers =
    [
        new("ui", "UI Chrome", "Design tokens & shells", "Declarative AwAUI component tree styled with semantic Arc tokens, accessible focus rings, and zero-flicker dark/light polarity.", ["OKLCH tokens", "Keyboard a11y", "Tailwind v4"], 0),
        new("motion", "State & Motion", "Signals & springs", "Reactive State<T> signals coupled with critically damped spring choreography that degrades cleanly under reduced motion.", ["ArcSpring physics", "MotionValue", "Reduced-motion safe"], 1),
        new("data", "Data Graph", "Typed projections", "Normalized client cache and AOT-friendly records feeding tables, charts, and drilldown facets without reflection.", ["AOT safe", "Incremental diff", "Zero reflection"], 2),
        new("edge", "API Edge", "Low-latency gateway", "Global edge routing with streaming responses, rate limits, and real-time event fanout under 45 ms p95.", ["HTTP/3 edge", "SSE streams", "TLS termination"], 3),
        new("storage", "Storage", "Durable ledger", "Multi-region replicated storage engine with point-in-time recovery, columnar analytics snapshots, and audit logs.", ["PITR snapshots", "Columnar parquet", "AES-256"], 4),
    ];
}
