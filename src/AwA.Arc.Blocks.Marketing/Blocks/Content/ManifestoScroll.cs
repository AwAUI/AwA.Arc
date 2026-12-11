using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Editorial manifesto display with a scroll/progress slider revealing sentences step-by-step
/// and a drawn signature completion flourish.
/// </summary>
public sealed partial class ManifestoScroll : Component
{
    private static readonly string[] DefaultSentences =
    [
        "Software should feel as immediate and calm as a finely machined instrument.",
        "Every transition ought to answer a physical impulse, never delay a clear decision.",
        "Tokens should describe elevation, hierarchy, and focus—not fragile hex codes.",
        "Keyboard navigation and screen readers deserve the same polish as the hero animation.",
        "When craft is baked into the primitives, teams ship faster without lowering the bar.",
    ];

    private static readonly Point[] SignaturePoints =
    [
        new(0.03f, 0.72f), new(0.10f, 0.24f), new(0.15f, 0.74f), new(0.22f, 0.42f),
        new(0.28f, 0.68f), new(0.35f, 0.36f), new(0.41f, 0.70f), new(0.49f, 0.50f),
        new(0.56f, 0.28f), new(0.61f, 0.72f), new(0.70f, 0.48f), new(0.79f, 0.62f),
        new(0.92f, 0.54f),
    ];

    private readonly State<double> _progress = new(68.0);
    private readonly Ref<Element> _sigSurfaceRef = new();
    private readonly PathBuilder _sigPath = new();
    private Action<DrawingSurfacePaintContext>? _sigPaintDelegate;
    private double _lastSigProgress;
    private int _sigPaintVersion;

    internal int SignaturePaintCount { get; private set; }

    public string Eyebrow { get; set; } = "DESIGN MANIFESTO · 2026";
    public string Signatory { get; set; } = "The Arc Design Systems Team";
    public IReadOnlyList<string>? Sentences { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var sentences = Sentences is { Count: > 0 } ? Sentences : DefaultSentences;
        double progress = Math.Clamp(_progress.Value, 0.0, 100.0);
        double normalized = progress / 100.0;
        int unlockedCount = (int)Math.Floor(normalized * sentences.Count + 0.0001);
        double sigProgress = Math.Clamp((normalized - 0.82) / 0.18, 0.0, 1.0);

        var sentenceNodes = new NodeList();
        for (int i = 0; i < sentences.Count; i++)
        {
            double stepStart = i / (double)sentences.Count;
            double stepEnd = (i + 1) / (double)sentences.Count;
            double local = Math.Clamp((normalized - stepStart) / Math.Max(0.001, stepEnd - stepStart), 0.0, 1.0);
            bool lockedIn = i < unlockedCount || local >= 0.98;
            bool active = !lockedIn && local > 0.05;

            string textClass = lockedIn
                ? "text-foreground"
                : active
                    ? "text-accent"
                    : "text-muted/35";

            int captured = i;
            sentenceNodes.Add(new Div
            {
                Class = BlockParts.Cn(
                    "text-xl sm:text-2xl font-semibold tracking-tight leading-snug cursor-pointer transition-colors",
                    textClass),
                OnClick = _ => _progress.Value = Math.Round(((captured + 1) / (double)sentences.Count) * 100.0),
                Children = [new UIText(sentences[i])],
            });
        }

        _lastSigProgress = sigProgress;
        _sigPaintVersion++;
        _sigPaintDelegate ??= PaintSignature;
        var signatureCanvas = new DrawingSurface(_sigPaintDelegate)
        {
            Ref = _sigSurfaceRef,
            Width = 220f,
            Height = 46f,
            PaintVersion = _sigPaintVersion,
            ClipToBounds = true,
            Class = "w-56 h-12 block select-none",
        };
        signatureCanvas.Attributes["data-slot"] = "arc-manifesto-signature";

        var controls = new Div
        {
            Class = "rounded-panel border border-border-subtle bg-surface-muted/40 px-4 py-3 flex flex-col sm:flex-row sm:items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 shrink-0",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Reading progress")] },
                        new Badge { Variant = sigProgress >= 0.99 ? BadgeVariant.Success : BadgeVariant.Accent, Children = [new UIText(((int)Math.Round(progress)).ToString(CultureInfo.InvariantCulture) + "%")] },
                    ],
                },
                new Div
                {
                    Class = "flex-1 min-w-[160px]",
                    Children =
                    [
                        new Slider
                        {
                            Min = 0,
                            Max = 100,
                            Step = 2,
                            Value = progress,
                            ValueChanged = v => _progress.Value = v,
                        },
                    ],
                },
                new Button
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = _ => _progress.Value = progress >= 99.0 ? 20.0 : 100.0,
                    Children = [new UIText(progress >= 99.0 ? "Replay" : "Reveal all")],
                },
            ],
        };

        var footer = new Div
        {
            Class = "pt-5 mt-2 border-t border-border-subtle flex flex-wrap items-end justify-between gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        signatureCanvas,
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(Signatory)] },
                    ],
                },
                new Badge
                {
                    Variant = sigProgress >= 0.95 ? BadgeVariant.Success : BadgeVariant.Outline,
                    ShowDot = sigProgress >= 0.95,
                    Children = [new UIText(sigProgress >= 0.95 ? "Signed & locked" : unlockedCount.ToString(CultureInfo.InvariantCulture) + " / " + sentences.Count.ToString(CultureInfo.InvariantCulture) + " sentences")],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-manifesto-scroll",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Manifesto scroll", "Interactive scroll-reveal display typography with drawn signature", null, ArcIcons.PenLine),
                new Div
                {
                    Class = "p-6 flex flex-col gap-5",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-semibold uppercase tracking-[0.2em] text-accent", Children = [new UIText(Eyebrow)] },
                        new Div { Class = "flex flex-col gap-4 max-w-3xl", Children = sentenceNodes },
                        footer,
                        controls,
                    ],
                },
            ]);
    }

    private void PaintSignature(DrawingSurfacePaintContext ctx)
    {
        SignaturePaintCount++;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 10f || bounds.Height <= 10f) return;

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        double progress = _lastSigProgress;

        float baseY = bounds.Bottom - 8f;
        dc.DrawLine(new Point(bounds.Left, baseY), new Point(bounds.Right, baseY), ArcColor.WithOpacity(tokens.BorderStrong, 0.5), new Stroke(1f));

        if (progress <= 0.01) return;

        var pts = SignaturePoints;
        int totalSegs = pts.Length - 1;
        double scaled = progress * totalSegs;
        int full = Math.Min(totalSegs, (int)Math.Floor(scaled));
        double rem = scaled - full;

        _sigPath.Clear();
        Point Map(Point p) => new(bounds.Left + p.X * bounds.Width, bounds.Top + p.Y * bounds.Height);
        _sigPath.MoveTo(Map(pts[0]));
        for (int i = 1; i <= full; i++)
        {
            _sigPath.LineTo(Map(pts[i]));
        }
        if (full < totalSegs && rem > 0.001)
        {
            var a = Map(pts[full]);
            var b = Map(pts[full + 1]);
            _sigPath.LineTo(new Point(a.X + (b.X - a.X) * (float)rem, a.Y + (b.Y - a.Y) * (float)rem));
        }

        dc.StrokePath(_sigPath.ToPathShared(), tokens.Accent, new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round));
    }
}
