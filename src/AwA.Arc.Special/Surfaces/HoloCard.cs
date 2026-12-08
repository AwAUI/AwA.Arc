using System;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Holographic collectible card (5:7 aspect): tracks pointer position with spring-damped light
/// to cast a 118° rainbow prismatic foil, parallax glitter constellation, specular glare,
/// and 1px luminous edge light with zero DOM rebuilds during pointer motion; click or press Enter/Space to flip.
/// </summary>
public sealed partial class HoloCard : Component
{
    private static readonly SpringSpec s_lightSpring = SpringSpec.FromVisual(0.28, 0.0);

    private static readonly (float X, float Y, float R, float Phase)[] s_glitterDots = BuildGlitterDots();

    private readonly State<bool> _flipped = new(false);
    private readonly Ref<Element> _cardRef = new();
    private readonly Ref<Element> _foilRef = new();

    private double _lightX = 0.34;
    private double _lightY = 0.28;
    private double _lightVx;
    private double _lightVy;
    private double _targetX = 0.34;
    private double _targetY = 0.28;
    private double _shine = 0.38;
    private double _shineTarget = 0.38;
    private double _flipSweep;
    private IDisposable? _animTimer;

    public string BadgeText { get; set; } = "PATRON";
    public string FrontTitle { get; set; } = "Mira Okafor";
    public string FrontSubtitle { get; set; } = "Lumen Society · Night observer";
    public string SerialNumber { get; set; } = "PASS LX-0417-MO";
    public string BackTitle { get; set; } = "Clear skies";
    public string BackDetail { get; set; } = "Telescope bay 4, Fridays at dusk. Priority access to dark-sky sessions and observatory archives.";
    public bool? IsFlipped { get; set; }
    public double MaxTilt { get; set; } = 12.0;
    public double Intensity { get; set; } = 1.0;
    public string Label { get; set; } = "Holographic member card";
    public Action<bool>? OnFlippedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _animTimer?.Dispose();
        _animTimer = null;
    }

    public void Flip()
    {
        bool next = !(IsFlipped ?? _flipped.Peek());
        _flipped.Value = next;
        _flipSweep = 1.0;
        EnsureAnim();
        OnFlippedChanged?.Invoke(next);
    }

    private void UpdatePointer(PointerEvent e)
    {
        if (_cardRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f || rect.Height <= 1f) return;

        _targetX = Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
        _targetY = Math.Clamp((e.Position.Y - rect.Top) / rect.Height, 0.0, 1.0);
        _shineTarget = 1.0;
        EnsureAnim();
    }

    private void EnsureAnim()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full || Root?.Clock is null)
        {
            _lightX = _targetX;
            _lightY = _targetY;
            _lightVx = 0;
            _lightVy = 0;
            _shine = _shineTarget;
            _flipSweep = 0;
            (_foilRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        if (_animTimer is not null) return;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            if (!IsMounted) return;
            const double dt = 1.0 / 60.0;
            bool mx = ArcSpecialParts.StepSpring(ref _lightX, ref _lightVx, _targetX, dt, in s_lightSpring);
            bool my = ArcSpecialParts.StepSpring(ref _lightY, ref _lightVy, _targetY, dt, in s_lightSpring);
            double ds = _shineTarget - _shine;
            bool ms = Math.Abs(ds) > 0.005;
            if (ms) _shine += ds * Math.Min(1.0, dt * 10.0);
            else _shine = _shineTarget;

            bool mf = _flipSweep > 0.005;
            if (mf) _flipSweep = Math.Max(0.0, _flipSweep - dt * 2.2);

            (_foilRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            if (mx || my || ms || mf) ScheduleTick();
        });
    }

    protected override Node Build()
    {
        bool flipped = IsFlipped ?? _flipped.Value;
        const float cardW = 268f;
        const float cardH = 376f;

        var foilCanvas = new DrawingSurface(ctx =>
            PaintHoloCard(
                ctx.DrawingContext,
                ctx.ContentBox,
                IsFlipped ?? _flipped.Peek(),
                (float)_lightX,
                (float)_lightY,
                (float)_shine,
                (float)_flipSweep,
                (float)Math.Clamp(Intensity, 0.1, 1.5),
                ArcThemeManager.Tokens))
        {
            Ref = _foilRef,
            Width = cardW,
            Height = cardH,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };

        Node faceContent = flipped
            ? new Div
            {
                Class = "relative z-10 flex h-full flex-col justify-between p-5 text-white",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new UIText("VERIFICATION") { Class = "text-[10px] font-bold tracking-widest text-white/70" },
                            ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-4 text-white/90"),
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-2 text-center rounded-panel border border-white/15 bg-black/35 p-4",
                        Children =
                        [
                            new UIText(BackTitle) { Class = "text-lg font-semibold tracking-tight text-white" },
                            new UIText(BackDetail) { Class = "text-xs leading-relaxed text-white/80" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between text-[10px] font-mono text-white/70",
                        Children =
                        [
                            new UIText(SerialNumber),
                            new UIText("Click to flip"),
                        ],
                    },
                ],
            }
            : new Div
            {
                Class = "relative z-10 flex h-full flex-col justify-between p-5 text-white",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-5 text-white/95"),
                            new Span(BadgeText) { Class = "rounded-pill bg-white/90 px-2.5 py-0.5 text-[10px] font-bold tracking-wider text-black" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new UIText(FrontTitle) { Class = "text-xl font-bold tracking-tight text-white" },
                            new UIText(FrontSubtitle) { Class = "text-xs text-white/75" },
                            new Div
                            {
                                Class = "mt-3 grid grid-cols-2 gap-3 border-t border-white/15 pt-2.5",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col",
                                        Children =
                                        [
                                            new UIText("Hours logged") { Class = "text-[10px] text-white/60" },
                                            new UIText("1,184") { Class = "text-xs font-semibold tabular-nums text-white" },
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "flex flex-col",
                                        Children =
                                        [
                                            new UIText("Sky photos") { Class = "text-[10px] text-white/60" },
                                            new UIText("312") { Class = "text-xs font-semibold tabular-nums text-white" },
                                        ],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "mt-2 flex items-center justify-between text-[10px] font-mono text-white/65",
                                Children =
                                [
                                    new UIText(SerialNumber),
                                    new UIText("Click to flip"),
                                ],
                            },
                        ],
                    },
                ],
            };

        var card = new Div
        {
            Ref = _cardRef,
            TabIndex = 0,
            Class = "relative overflow-hidden rounded-[22px] shadow-floating select-none cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant($"width: {cardW:0}px; height: {cardH:0}px;"),
            OnPointerEnter = UpdatePointer,
            OnPointerMove = UpdatePointer,
            OnPointerLeave = _ =>
            {
                _targetX = 0.34;
                _targetY = 0.28;
                _shineTarget = 0.38;
                EnsureAnim();
            },
            OnClick = _ => Flip(),
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Flip();
                }
            },
            Children = [foilCanvas, faceContent],
        };
        card.Attributes["role"] = "button";
        card.Attributes["aria-label"] = Label;
        card.Attributes["aria-pressed"] = flipped ? "true" : "false";
        card.Attributes["data-slot"] = "arc-holo-card-face";

        return ArcSpecialParts.Style(
            new Div { Children = [card] },
            "arc-holo-card",
            "inline-flex flex-col items-center gap-2",
            Class,
            Rest);
    }

    private static void PaintHoloCard(
        DrawingContext dc,
        Rect rect,
        bool flipped,
        float px,
        float py,
        float shine,
        float flipSweep,
        float intensity,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 1f || rect.Height <= 1f) return;
        float w = rect.Width;
        float h = rect.Height;
        var rr = new RoundRect(rect, 22f);

        dc.Save();
        dc.ClipRoundRect(rr);

        // 1. Base stock & curated twilight-ridge artwork (matching ArcGallery HoloCard preview)
        dc.FillRect(rect, new Color(0.052f, 0.055f, 0.068f, 1f));

        if (!flipped)
        {
            float artH = h * 0.63f;
            float parX = (px - 0.5f) * 10f;
            float parY = (py - 0.5f) * 8f;

            // Dusk sunset sky gradient
            var sky = new LinearGradientBrush(
                new Point(w * 0.5f, 0f),
                new Point(w * 0.5f, artH),
                [
                    new GradientStop(0.00f, new Color(0.97f, 0.90f, 0.80f, 1f)),
                    new GradientStop(0.58f, new Color(0.94f, 0.66f, 0.57f, 1f)),
                    new GradientStop(1.00f, new Color(0.35f, 0.25f, 0.42f, 1f)),
                ]);
            dc.FillRect(new Rect(0f, 0f, w, artH), new Paint(sky));

            // Luminous sun / moon disc
            float sunX = w * 0.67f - parX * 0.4f;
            float sunY = artH * 0.34f - parY * 0.4f;
            var sunHalo = new RadialGradientBrush(
                new Point(sunX, sunY),
                56f,
                [
                    new GradientStop(0f, new Color(1.00f, 0.96f, 0.78f, 0.96f)),
                    new GradientStop(0.55f, new Color(1.00f, 0.92f, 0.72f, 0.35f)),
                    new GradientStop(1f, new Color(1.00f, 0.85f, 0.65f, 0f)),
                ]);
            ArcSpecialParts.DrawCircle(dc, sunX, sunY, 56f, new Paint(sunHalo));
            ArcSpecialParts.DrawCircle(dc, sunX, sunY, 26f, new Color(1.00f, 0.95f, 0.76f, 1f));

            // Three parallax mountain ridges
            DrawRidge(dc, w, artH, 0.64f, parX * 0.45f, [0.00f, 0.12f, 0.22f, 0.34f, 0.46f, 0.60f, 0.76f, 0.90f, 1.00f],
                [0.64f, 0.50f, 0.58f, 0.42f, 0.54f, 0.36f, 0.52f, 0.44f, 0.58f], new Color(0.55f, 0.49f, 0.67f, 1f));
            DrawRidge(dc, w, artH, 0.78f, parX * 0.85f, [0.00f, 0.16f, 0.30f, 0.44f, 0.58f, 0.74f, 0.88f, 1.00f],
                [0.77f, 0.66f, 0.75f, 0.58f, 0.71f, 0.62f, 0.70f, 0.65f], new Color(0.28f, 0.28f, 0.45f, 1f));
            DrawRidge(dc, w, artH, 0.90f, parX * 1.25f, [0.00f, 0.22f, 0.42f, 0.62f, 0.80f, 1.00f],
                [0.89f, 0.79f, 0.87f, 0.76f, 0.85f, 0.80f], new Color(0.12f, 0.15f, 0.26f, 1f));

            // Seamless fade into obsidian card stock
            var fade = new LinearGradientBrush(
                new Point(w * 0.5f, artH * 0.52f),
                new Point(w * 0.5f, artH + 18f),
                [
                    new GradientStop(0f, new Color(0.052f, 0.055f, 0.068f, 0f)),
                    new GradientStop(0.85f, new Color(0.052f, 0.055f, 0.068f, 1f)),
                    new GradientStop(1f, new Color(0.052f, 0.055f, 0.068f, 1f)),
                ]);
            dc.FillRect(new Rect(0f, artH * 0.52f, w, artH * 0.48f + 22f), new Paint(fade));
        }
        else
        {
            // Back stock subtle concentric celestial compass motif
            float cx = w * 0.5f;
            float cy = h * 0.36f;
            var backGlow = new RadialGradientBrush(
                new Point(cx, cy),
                w * 0.6f,
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.16f)),
                    new GradientStop(1f, new Color(0f, 0f, 0f, 0f)),
                ]);
            dc.FillRect(rect, new Paint(backGlow));
            ArcSpecialParts.StrokeCircle(dc, cx, cy, 62f, new Color(1f, 1f, 1f, 0.10f), new Stroke(1f));
            ArcSpecialParts.StrokeCircle(dc, cx, cy, 44f, new Color(1f, 1f, 1f, 0.16f), new Stroke(1.2f));
        }

        float strength = Math.Clamp((shine + flipSweep * 0.45f) * intensity, 0f, 1.35f);
        float lx = px * w;
        float ly = py * h;

        // 2. Repeating 118° Rainbow Holographic Foil (ColorDodge / Screen spectral sweep)
        if (strength > 0.02f)
        {
            float shift = ((px - 0.5f) * 1.45f + (py - 0.5f) * 0.55f + flipSweep * 0.7f) * w;
            float foilA = Math.Clamp(0.32f * strength, 0f, 0.48f);
            var foilGrad = new LinearGradientBrush(
                new Point(shift - w * 0.45f, 0f),
                new Point(shift + w * 1.15f, h * 0.85f),
                [
                    new GradientStop(0.00f, new Color(1.00f, 0.52f, 0.78f, foilA)), // pink
                    new GradientStop(0.18f, new Color(1.00f, 0.76f, 0.52f, foilA)), // peach
                    new GradientStop(0.36f, new Color(0.46f, 0.98f, 0.78f, foilA)), // mint
                    new GradientStop(0.54f, new Color(0.42f, 0.78f, 1.00f, foilA)), // sky
                    new GradientStop(0.72f, new Color(0.76f, 0.56f, 1.00f, foilA)), // lilac
                    new GradientStop(0.88f, new Color(1.00f, 0.52f, 0.78f, foilA)), // pink wrap
                    new GradientStop(1.00f, new Color(1.00f, 0.82f, 0.54f, foilA)), // gold
                ],
                SpreadMode.Reflect);
            dc.FillRect(rect, new Paint(foilGrad, BlendMode.ColorDodge));

            // Secondary harmonic diagonal prismatic shimmer ribbon
            float ribA = Math.Clamp(0.22f * strength, 0f, 0.34f);
            var prismBand = new LinearGradientBrush(
                new Point(lx - w * 0.55f, ly - h * 0.25f),
                new Point(lx + w * 0.55f, ly + h * 0.25f),
                [
                    new GradientStop(0.00f, new Color(0.4f, 0.8f, 1f, 0f)),
                    new GradientStop(0.35f, new Color(0.55f, 0.95f, 0.85f, ribA)),
                    new GradientStop(0.50f, new Color(1.00f, 0.96f, 0.90f, ribA * 1.25f)),
                    new GradientStop(0.65f, new Color(0.95f, 0.55f, 0.88f, ribA)),
                    new GradientStop(1.00f, new Color(0.6f, 0.5f, 1f, 0f)),
                ]);
            dc.FillRect(rect, new Paint(prismBand, BlendMode.Screen));

            // 3. Shimmering parallax glitter constellation (front face)
            if (!flipped)
            {
                float driftX = (0.5f - px) * 18f;
                float driftY = (0.5f - py) * 18f;
                for (int i = 0; i < s_glitterDots.Length; i++)
                {
                    var d = s_glitterDots[i];
                    float gx = ((d.X * w + driftX) % w + w) % w;
                    float gy = ((d.Y * h + driftY) % h + h) % h;
                    float dx = (gx - lx) / (w * 0.55f);
                    float dy = (gy - ly) / (h * 0.45f);
                    float dist = MathF.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1f) continue;
                    float mask = (1f - dist) * (1f - dist);
                    float twinkle = 0.55f + 0.45f * MathF.Sin(d.Phase + (px + py) * 14f);
                    float ga = Math.Clamp(mask * twinkle * 0.85f * strength, 0f, 0.95f);
                    Color spark = (i % 3) switch
                    {
                        0 => new Color(1f, 1f, 1f, ga),
                        1 => new Color(0.75f, 0.95f, 1f, ga),
                        _ => new Color(1f, 0.85f, 0.96f, ga),
                    };
                    ArcSpecialParts.DrawCircle(dc, gx, gy, d.R * (0.75f + 0.55f * mask), new Paint(spark, BlendMode.Plus));
                }
            }

            // 4. Radial specular glare spot tracking the pointer
            float glareR = MathF.Max(w, h) * 0.62f;
            var glare = new RadialGradientBrush(
                new Point(lx, ly),
                glareR,
                [
                    new GradientStop(0.00f, new Color(1f, 1f, 1f, Math.Clamp(0.36f * strength, 0f, 0.48f))),
                    new GradientStop(0.32f, new Color(1f, 1f, 1f, Math.Clamp(0.11f * strength, 0f, 0.18f))),
                    new GradientStop(1.00f, new Color(0f, 0f, 0f, 0f)),
                ]);
            dc.FillRect(rect, new Paint(glare, BlendMode.Screen));
        }

        dc.Restore();

        // 5. Crisp 1px specular edge rim light + pointer-tracking edge highlight
        var innerRR = new RoundRect(rect.Inflate(-0.5f), 21.5f);
        var baseRim = new LinearGradientBrush(
            rect.TopLeft,
            rect.BottomRight,
            [
                new GradientStop(0f, new Color(1f, 1f, 1f, 0.36f)),
                new GradientStop(0.5f, new Color(1f, 1f, 1f, 0.14f)),
                new GradientStop(1f, new Color(1f, 1f, 1f, 0.24f)),
            ]);
        dc.StrokeRoundRect(innerRR, new Paint(baseRim), new Stroke(1f));

        if (strength > 0.05f)
        {
            var rimGlow = new RadialGradientBrush(
                new Point(lx, ly),
                w * 0.65f,
                [
                    new GradientStop(0f, new Color(1f, 0.98f, 1f, Math.Clamp(0.72f * strength, 0f, 0.9f))),
                    new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
                ]);
            dc.StrokeRoundRect(innerRR, new Paint(rimGlow, BlendMode.Plus), new Stroke(1.4f));
        }
    }

    private static void DrawRidge(DrawingContext dc, float w, float artH, float baseline, float shiftX, float[] xs, float[] ys, Color fill)
    {
        var pb = new PathBuilder();
        pb.MoveTo(-16f, artH + 8f);
        for (int i = 0; i < xs.Length; i++)
        {
            pb.LineTo(xs[i] * (w + 32f) - 16f + shiftX, ys[i] * artH);
        }
        pb.LineTo(w + 16f, artH + 8f);
        pb.Close();
        dc.FillPath(pb.ToPath(), fill);
    }

    private static (float X, float Y, float R, float Phase)[] BuildGlitterDots()
    {
        var dots = new (float, float, float, float)[44];
        uint seed = 0x51C0F421u;
        for (int i = 0; i < dots.Length; i++)
        {
            seed = seed * 1664525u + 1013904223u;
            float x = (seed & 0xFFFFu) / 65535f;
            seed = seed * 1664525u + 1013904223u;
            float y = (seed & 0xFFFFu) / 65535f;
            float r = (i % 5 == 0) ? 2.1f : (i % 2 == 0) ? 1.4f : 1.0f;
            dots[i] = (x, y, r, i * 0.73f);
        }
        return dots;
    }
}
