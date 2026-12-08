using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>
/// Holographic collectible card (5:7 aspect): tracks pointer position to lean and cast a rainbow
/// spectral foil, specular glare, and shimmering glitter particles; click or press Enter/Space to flip.
/// </summary>
public sealed partial class HoloCard : Component
{
    private static readonly GradientStop[] s_backStops =
    [
        new(0f, new Color(0.11f, 0.13f, 0.19f, 1f)),
        new(1f, new Color(0.06f, 0.08f, 0.12f, 1f)),
    ];

    private static readonly GradientStop[] s_frontStops =
    [
        new(0f, new Color(0.14f, 0.16f, 0.24f, 1f)),
        new(0.55f, new Color(0.09f, 0.11f, 0.18f, 1f)),
        new(1f, new Color(0.16f, 0.12f, 0.24f, 1f)),
    ];

    private readonly State<bool> _flipped = new(false);
    private readonly State<float> _px = new(0.5f);
    private readonly State<float> _py = new(0.5f);
    private readonly State<bool> _hovering = new(false);
    private readonly Ref<Element> _cardRef = new();

    public string BadgeText { get; set; } = "FOUNDER EDITION";
    public string FrontTitle { get; set; } = "Mira Castell";
    public string FrontSubtitle { get; set; } = "Arc Systems Guild · Member";
    public string SerialNumber { get; set; } = "NO. 0042 / 1000";
    public string BackTitle { get; set; } = "Verified Pass";
    public string BackDetail { get; set; } = "Includes priority beta builds, design token packs, and summit admission.";
    public bool? IsFlipped { get; set; }
    public double MaxTilt { get; set; } = 12.0;
    public double Intensity { get; set; } = 0.85;
    public string Label { get; set; } = "Holographic member card";
    public Action<bool>? OnFlippedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public void Flip()
    {
        bool next = !(IsFlipped ?? _flipped.Peek());
        _flipped.Value = next;
        OnFlippedChanged?.Invoke(next);
    }

    private void UpdatePointer(PointerEvent e)
    {
        if (_cardRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f || rect.Height <= 1f) return;
        _px.Value = Math.Clamp((float)((e.Position.X - rect.Left) / rect.Width), 0f, 1f);
        _py.Value = Math.Clamp((float)((e.Position.Y - rect.Top) / rect.Height), 0f, 1f);
        _hovering.Value = true;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool flipped = IsFlipped ?? _flipped.Value;
        float px = _px.Value;
        float py = _py.Value;
        bool hovering = _hovering.Value;
        float intensity = (float)Math.Clamp(Intensity, 0.1, 1.5);

        const float cardW = 240f;
        const float cardH = 336f;

        var foilCanvas = new PaintSurface((dc, rect) =>
        {
            // Base rich obsidian/slate or luminous card coat
            var baseGrad = new LinearGradientBrush(
                new Point(0f, 0f),
                new Point(rect.Width, rect.Height),
                flipped ? s_backStops : s_frontStops);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), baseGrad);

            // Rainbow holographic foil diagonal band shifted by pointer
            float shift = (px - 0.5f) * rect.Width * 0.7f;
            float alpha = (hovering ? 0.34f : 0.18f) * intensity;
            var foilGrad = new LinearGradientBrush(
                new Point(shift - 40f, 0f),
                new Point(rect.Width + shift + 40f, rect.Height),
                [
                    new GradientStop(0.00f, new Color(0.35f, 0.85f, 1.00f, alpha)),
                    new GradientStop(0.28f, new Color(0.68f, 0.45f, 1.00f, alpha)),
                    new GradientStop(0.52f, new Color(1.00f, 0.42f, 0.72f, alpha)),
                    new GradientStop(0.76f, new Color(1.00f, 0.84f, 0.38f, alpha)),
                    new GradientStop(1.00f, new Color(0.35f, 0.96f, 0.75f, alpha)),
                ]);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), foilGrad);

            // Geometric emblem ring
            float cx = rect.Width * 0.5f;
            float cy = rect.Height * 0.42f;
            ArcSpecialParts.StrokeCircle(dc, cx, cy, 48f, new Color(1f, 1f, 1f, 0.18f), new Stroke(1.2f));
            ArcSpecialParts.StrokeCircle(dc, cx, cy, 34f, new Color(1f, 1f, 1f, 0.26f), new Stroke(1.5f));
            ArcSpecialParts.DrawCircle(dc, cx, cy, 14f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.65f));

            // Glitter sparkles modulated by pointer proximity
            for (int i = 0; i < 28; i++)
            {
                uint h = (uint)(i * 1103515245u + 12345u);
                float gx = ((h & 0xFFFFu) / 65535f) * rect.Width;
                float gy = (((h >> 16) & 0xFFFFu) / 65535f) * rect.Height;
                float dx = gx / rect.Width - px;
                float dy = gy / rect.Height - py;
                float near = MathF.Max(0f, 1f - MathF.Sqrt(dx * dx + dy * dy) * 2.4f);
                float ga = (0.12f + near * 0.68f) * intensity;
                ArcSpecialParts.DrawCircle(dc, gx, gy, 1.2f + near * 1.4f, new Color(1f, 1f, 1f, ga));
            }

            // Specular pointer glare
            var glare = new RadialGradientBrush(
                new Point(px * rect.Width, py * rect.Height),
                rect.Width * 0.55f,
                [
                    new GradientStop(0f, new Color(1f, 1f, 1f, (hovering ? 0.32f : 0.12f) * intensity)),
                    new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
                ]);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), glare);
        })
        {
            Width = cardW,
            Height = cardH,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };

        double tiltX = hovering ? (0.5 - py) * MaxTilt : 0.0;
        double tiltY = hovering ? (px - 0.5) * MaxTilt : 0.0;
        double shiftX = hovering ? (px - 0.5) * 6.0 : 0.0;
        double shiftY = hovering ? (py - 0.5) * 6.0 : 0.0;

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
                        Class = "flex flex-col gap-2 rounded-panel border border-white/15 bg-black/30 p-3.5",
                        Children =
                        [
                            new UIText(BackTitle) { Class = "text-sm font-bold text-white" },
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
                            new Span(BadgeText) { Class = "rounded-pill border border-white/25 bg-white/10 px-2.5 py-0.5 text-[10px] font-bold tracking-wider" },
                            ArcSpecialParts.Glyph(ArcIcons.Star, "size-4 text-white/90"),
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-1",
                        Children =
                        [
                            new UIText(FrontTitle) { Class = "text-lg font-extrabold tracking-tight" },
                            new UIText(FrontSubtitle) { Class = "text-xs text-white/80" },
                            new Div
                            {
                                Class = "mt-3 flex items-center justify-between border-t border-white/20 pt-2.5 text-[10px] font-mono text-white/75",
                                Children =
                                [
                                    new UIText(SerialNumber),
                                    new UIText("Tap to flip"),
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
            Class = "relative overflow-hidden rounded-surface border border-white/20 shadow-floating select-none cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"width: {cardW:0}px; height: {cardH:0}px; transform: translate({shiftX:0.#}px, {shiftY:0.#}px) rotate({(tiltY - tiltX) * 0.25:0.##}deg);"),
            OnPointerMove = e => UpdatePointer(e),
            OnPointerLeave = _ =>
            {
                _hovering.Value = false;
                _px.Value = 0.5f;
                _py.Value = 0.5f;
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
}
