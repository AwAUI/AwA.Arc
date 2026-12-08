using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One stylized artwork card dropped along an <see cref="ImageTrail"/>.</summary>
public sealed record ImageTrailCard(string Title, Color StartColor, Color EndColor, string Tag = "");

/// <summary>
/// Interactive pointer surface that drops a tilted trail of gradient artwork cards along the
/// cursor path, popping each card in, holding briefly, and fading it away smoothly.
/// </summary>
public sealed partial class ImageTrail : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(28);
    private static readonly float[] s_seedTilts = [-0.14f, 0.06f, 0.15f];
    private static readonly ImageTrailCard[] s_defaultCards =
    [
        new("Dusk Ridge", Color.FromRgba(0x31, 0x2E, 0x81, 0xFF), Color.FromRgba(0xF5, 0x9E, 0x0B, 0xFF), "01"),
        new("Seafoam", Color.FromRgba(0x0F, 0x76, 0x6E, 0xFF), Color.FromRgba(0x67, 0xE8, 0xF9, 0xFF), "02"),
        new("Terracotta", Color.FromRgba(0x9A, 0x34, 0x12, 0xFF), Color.FromRgba(0xFD, 0xBA, 0x74, 0xFF), "03"),
        new("Violet Fog", Color.FromRgba(0x5B, 0x21, 0xB6, 0xFF), Color.FromRgba(0xF4, 0x72, 0xB6, 0xFF), "04"),
        new("Slate Moss", Color.FromRgba(0x1E, 0x3A, 0x5F, 0xFF), Color.FromRgba(0x86, 0xEF, 0xAC, 0xFF), "05"),
    ];

    private struct TrailSlot
    {
        public bool Live;
        public float X;
        public float Y;
        public float TiltRad;
        public double Age;
        public int CardIndex;
    }

    private readonly Ref<Element> _surfaceRef = new();

    private TrailSlot[] _slots = new TrailSlot[12];
    private int _nextSlot;
    private int _nextCard;
    private float _lastX = float.NaN;
    private float _lastY = float.NaN;
    private double _travel;
    private uint _rng = 0x2545F491u;
    private bool _seeded;
    private IDisposable? _timer;

    /// <summary>Surface width in logical pixels (default 440).</summary>
    public float Width { get; set; } = 440f;

    /// <summary>Surface height in logical pixels (default 250).</summary>
    public float Height { get; set; } = 250f;

    /// <summary>Optional custom artwork cards; defaults to five curated gradient cards.</summary>
    public IReadOnlyList<ImageTrailCard>? Cards { get; set; }

    /// <summary>Square card size in logical pixels (default 84).</summary>
    public float ImageSize { get; set; } = 84f;

    /// <summary>Pointer travel distance in logical pixels between consecutive card drops (default 56).</summary>
    public double Spacing { get; set; } = 56.0;

    /// <summary>Time a dropped card rests before exiting (default 1.1s).</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMilliseconds(1100);

    /// <summary>Maximum simultaneous cards in the ring buffer (default 12).</summary>
    public int MaxImages { get; set; } = 12;

    /// <summary>Corner radius of dropped cards in logical pixels (default 14).</summary>
    public float ImageCornerRadius { get; set; } = 14f;

    /// <summary>Accessible name of the image trail surface.</summary>
    public string Label { get; set; } = "Image trail";

    /// <summary>Centered prompt text visible behind the trail.</summary>
    public string Hint { get; set; } = "Glide cursor across the canvas";

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var cards = Cards is { Count: > 0 } custom ? custom : s_defaultCards;
        float w = MathF.Max(180f, Width);
        float h = MathF.Max(140f, Height);
        int cap = Math.Clamp(MaxImages, 3, 24);
        if (_slots.Length != cap)
        {
            _slots = new TrailSlot[cap];
            _nextSlot = 0;
        }

        if (!_seeded)
        {
            _seeded = true;
            SeedPreviewCards(w, h, cards.Count);
        }

        var surface = new DrawingSurface(ctx => PaintTrail(ctx.DrawingContext, ctx.ContentBox, Cards is { Count: > 0 } c ? c : s_defaultCards, ArcThemeManager.Tokens))
        {
            Ref = _surfaceRef,
            Width = w,
            Height = h,
            AriaLabel = Label,
            Class = "block cursor-crosshair select-none",
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
            OnPointerMove = e => HandleMove(e, cards.Count),
            OnPointerDown = e =>
            {
                var p = ToLocalPoint(e);
                DropAt(p.X, p.Y, cards.Count);
                EnsureTimer();
            },
            OnPointerLeave = _ =>
            {
                _lastX = float.NaN;
                _lastY = float.NaN;
                _travel = 0.0;
            },
        };
        surface.Attributes["data-slot"] = "arc-image-trail-canvas";

        var burstBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border bg-surface-raised/90 px-2.5 text-[11px] font-medium text-foreground shadow-resting hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                BurstArc(w, h, cards.Count);
                EnsureTimer();
            },
            Children = [ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3 text-accent pointer-events-none"), new UIText("Demo sweep")],
        };
        burstBtn.Attributes["type"] = "button";
        burstBtn.Attributes["data-slot"] = "arc-image-trail-burst";

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Style = FormattableString.Invariant($"width:{w:0}px;height:{h:0}px;"),
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute inset-0 flex flex-col items-center justify-center gap-1 text-center px-6",
                    Children =
                    [
                        new UIText(Hint) { Class = "text-sm font-medium text-muted select-none" },
                    ],
                },
                surface,
                new Div { Class = "absolute bottom-2.5 right-2.5", Children = [burstBtn] },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-image-trail",
            "relative inline-block overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-raised select-none",
            Class,
            Rest);
    }

    private void SeedPreviewCards(float w, float h, int cardCount)
    {
        float[] xs = [w * 0.30f, w * 0.50f, w * 0.70f];
        float[] ys = [h * 0.55f, h * 0.44f, h * 0.54f];
        for (int i = 0; i < 3; i++)
        {
            _slots[_nextSlot] = new TrailSlot
            {
                Live = true,
                X = xs[i],
                Y = ys[i],
                TiltRad = s_seedTilts[i],
                Age = 0.25,
                CardIndex = i % Math.Max(1, cardCount),
            };
            _nextSlot = (_nextSlot + 1) % _slots.Length;
            _nextCard = (_nextCard + 1) % Math.Max(1, cardCount);
        }
    }

    private void BurstArc(float w, float h, int cardCount)
    {
        for (int i = 0; i < 5; i++)
        {
            float t = i / 4f;
            float x = w * (0.20f + t * 0.60f);
            float y = h * (0.58f - 0.24f * MathF.Sin(t * MathF.PI));
            DropAt(x, y, cardCount);
        }
    }

    private void HandleMove(PointerEvent e, int cardCount)
    {
        var p = ToLocalPoint(e);
        if (float.IsNaN(_lastX))
        {
            _lastX = p.X;
            _lastY = p.Y;
            _travel = 0.0;
            DropAt(p.X, p.Y, cardCount);
            EnsureTimer();
            return;
        }

        double dx = p.X - _lastX;
        double dy = p.Y - _lastY;
        double step = Math.Sqrt(dx * dx + dy * dy);
        double spacing = Math.Max(18.0, Spacing);
        _travel += step;
        if (_travel >= spacing)
        {
            _travel = 0.0;
            DropAt(p.X, p.Y, cardCount);
            EnsureTimer();
        }
        _lastX = p.X;
        _lastY = p.Y;
    }

    private void DropAt(float x, float y, int cardCount)
    {
        _rng ^= _rng << 13;
        _rng ^= _rng >> 17;
        _rng ^= _rng << 5;
        float tiltDeg = ((_rng & 0xFFu) / 255f - 0.5f) * 22f;

        _slots[_nextSlot] = new TrailSlot
        {
            Live = true,
            X = x,
            Y = y,
            TiltRad = tiltDeg * (MathF.PI / 180f),
            Age = 0.0,
            CardIndex = _nextCard % Math.Max(1, cardCount),
        };
        _nextSlot = (_nextSlot + 1) % _slots.Length;
        _nextCard = (_nextCard + 1) % Math.Max(1, cardCount);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, Step);
    }

    private void Step()
    {
        _timer = null;
        if (!IsMounted) return;
        double dt = s_frameInterval.TotalSeconds;
        double totalLife = Math.Max(0.4, Lifetime.TotalSeconds) + 0.42;
        bool anyLive = false;

        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].Live) continue;
            _slots[i].Age += dt;
            if (_slots[i].Age >= totalLife)
            {
                _slots[i].Live = false;
            }
            else
            {
                anyLive = true;
            }
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (anyLive) EnsureTimer();
    }

    private void PaintTrail(DrawingContext dc, Rect rect, IReadOnlyList<ImageTrailCard> cards, ArcDesignTokens tokens)
    {
        if (cards.Count == 0) return;
        float size = Math.Clamp(ImageSize, 42f, 160f);
        double life = Math.Max(0.4, Lifetime.TotalSeconds);
        const double enterDur = 0.22;
        const double exitDur = 0.42;

        // Draw oldest first so newer cards layer cleanly on top
        for (int k = 0; k < _slots.Length; k++)
        {
            int idx = (_nextSlot + k) % _slots.Length;
            ref var slot = ref _slots[idx];
            if (!slot.Live) continue;

            float scale = 1f;
            float alpha = 1f;
            float sinkY = 0f;
            if (slot.Age < enterDur)
            {
                float u = (float)(slot.Age / enterDur);
                float ease = 1f - MathF.Pow(1f - u, 3f);
                scale = 0.65f + 0.35f * ease;
                alpha = ease;
            }
            else if (slot.Age > life)
            {
                float u = Math.Clamp((float)((slot.Age - life) / exitDur), 0f, 1f);
                scale = 1f - 0.16f * u;
                alpha = 1f - u;
                sinkY = 14f * u;
            }

            if (alpha <= 0.01f) continue;
            var card = cards[slot.CardIndex % cards.Count];

            dc.Save();
            dc.Translate(rect.Left + slot.X, rect.Top + slot.Y + sinkY);
            dc.Transform(Matrix3x2.CreateRotation(slot.TiltRad));

            float half = size * 0.5f * scale;
            var cardRect = new Rect(-half, -half, half * 2f, half * 2f);
            float cr = MathF.Min(ImageCornerRadius * scale, half * 0.45f);

            // Soft drop shadow
            var shadowRect = new Rect(cardRect.Left + 2f, cardRect.Top + 5f, cardRect.Width, cardRect.Height);
            dc.FillRoundRect(new RoundRect(shadowRect, cr), Color.FromRgba(0, 0, 0, (byte)(48 * alpha)));

            // Gradient artwork card
            var grad = new LinearGradientBrush(
                new Point(cardRect.Left, cardRect.Top),
                new Point(cardRect.Right, cardRect.Bottom),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(card.StartColor, alpha)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(card.EndColor, alpha)),
                ]);
            dc.FillRoundRect(new RoundRect(cardRect, cr), (Paint)grad);

            // Geometric motif inside card
            ArcSpecialParts.StrokeCircle(
                dc,
                0f,
                0f,
                half * 0.48f,
                Color.FromRgba(255, 255, 255, (byte)(110 * alpha)),
                new Stroke(1.6f));
            ArcSpecialParts.DrawCircle(
                dc,
                half * 0.25f,
                -half * 0.22f,
                half * 0.16f,
                Color.FromRgba(255, 255, 255, (byte)(140 * alpha)));

            // Crisp frame border
            dc.StrokeRoundRect(
                new RoundRect(cardRect, cr),
                ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, alpha * 0.85f),
                new Stroke(1.8f));

            dc.Restore();
        }
    }

    private Point ToLocalPoint(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null) return e.Position;
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        return new Point(Math.Clamp(e.Position.X - b.Left, 0f, MathF.Max(0f, b.Width)),
                         Math.Clamp(e.Position.Y - b.Top, 0f, MathF.Max(0f, b.Height)));
    }
}
