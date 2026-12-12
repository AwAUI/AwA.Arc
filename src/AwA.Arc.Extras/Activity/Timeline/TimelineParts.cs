using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIImage = AwAUI.UI.Image;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained <see cref="DrawingSurface"/> vertical connector rail (<c>data-slot="arc-timeline-rail"</c>).
/// Renders crisp 1px vector rails in <see cref="TimelineRailStyle.Solid"/>, <see cref="TimelineRailStyle.Dashed"/>,
/// or <see cref="TimelineRailStyle.Pending"/> with ZERO DOM rebuilds.
/// </summary>
internal sealed partial class TimelineConnectorRail : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    public Color RailColor { get; set; }
    public TimelineRailStyle RailStyle { get; set; } = TimelineRailStyle.Solid;

    protected override Node Build()
    {
        _paintDelegate ??= PaintRail;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Class = "w-2 flex-1 min-h-[12px] pointer-events-none",
            Role = Role.Image,
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-slot"] = "arc-timeline-rail";
        surface.Attributes["data-rail-style"] = RailStyle switch
        {
            TimelineRailStyle.Dashed => "dashed",
            TimelineRailStyle.Pending => "pending",
            _ => "solid",
        };
        return surface;
    }

    private void PaintRail(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 2f)
        {
            return;
        }

        float cx = box.X + box.Width * 0.5f;
        float top = box.Y + 3f;
        float bottom = box.Y + box.Height - 3f;
        if (bottom <= top + 1f)
        {
            return;
        }

        var dc = ctx.DrawingContext;
        switch (RailStyle)
        {
            case TimelineRailStyle.Dashed:
            {
                const float dashLen = 4.5f;
                const float gapLen = 3.5f;
                var stroke = new Stroke(1.25f, StrokeCap.Round, StrokeJoin.Round);
                for (float y = top; y < bottom; y += dashLen + gapLen)
                {
                    float yEnd = Math.Min(y + dashLen, bottom);
                    dc.DrawLine(new Point(cx, y), new Point(cx, yEnd), RailColor, stroke);
                }
                break;
            }
            case TimelineRailStyle.Pending:
            {
                const float step = 5.0f;
                for (float y = top + 1f; y <= bottom - 1f; y += step)
                {
                    dc.FillCircle(new Point(cx, y), 1.1f, RailColor);
                }
                break;
            }
            default:
            {
                const float width = 1.25f;
                var rect = new Rect(cx - width * 0.5f, top, width, bottom - top);
                dc.FillRoundRect(new RoundRect(rect, width * 0.5f), RailColor);
                break;
            }
        }
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> milestone marker (<c>data-slot="arc-timeline-marker"</c>) for
/// Dot, Ring, and Pulsing Live beacons. Live pulse frames update <see cref="_pulsePhase"/> imperatively via
/// <see cref="AdvancePulse"/> -&gt; <see cref="DrawingSurfaceElement.InvalidatePaint"/> with **0 per-frame DOM rebuilds**.
/// </summary>
internal sealed partial class TimelineMarkerSurface : Component
{
    private readonly Ref<Element> _surfaceRef = new();
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private double _pulsePhase;
    private int _buildCount;

    public TimelineMarkerKind Kind { get; set; } = TimelineMarkerKind.Dot;
    public Color MarkerColor { get; set; }
    public Color SurfaceColor { get; set; }
    public Color RingHairlineColor { get; set; }
    public double Diameter { get; set; } = TimelineTokens.MarkerSize;
    public bool IsLive { get; set; }
    public bool ReducedStaticHalo { get; set; }
    public Action<TimelineMarkerSurface>? OnRegisterLive { get; set; }
    public Action<TimelineMarkerSurface>? OnUnregisterLive { get; set; }

    internal int BuildCount => _buildCount;
    internal double PulsePhase => _pulsePhase;

    protected override void OnMount()
    {
        if (IsLive)
        {
            OnRegisterLive?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        OnUnregisterLive?.Invoke(this);
    }

    /// <summary>
    /// Imperatively advances the live beacon pulse phase (0..1) and triggers a retained canvas repaint
    /// without touching the component tree or incrementing <see cref="BuildCount"/>.
    /// </summary>
    internal void AdvancePulse(double phase)
    {
        _pulsePhase = phase;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        _paintDelegate ??= PaintMarker;

        string sizeStyle = FormattableString.Invariant($"width:{Diameter:0}px;height:{Diameter:0}px;");
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Class = "shrink-0 pointer-events-none",
            Role = Role.Image,
        };
        surface.Attributes["style"] = sizeStyle;
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-slot"] = "arc-timeline-marker";
        surface.Attributes["data-marker-kind"] = IsLive ? "pulse" : Kind switch
        {
            TimelineMarkerKind.Ring => "ring",
            _ => "dot",
        };
        if (IsLive)
        {
            surface.Attributes["data-live"] = "true";
        }
        return surface;
    }

    private void PaintMarker(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 0f || box.Height <= 0f)
        {
            return;
        }

        var dc = ctx.DrawingContext;
        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float maxR = Math.Min(box.Width, box.Height) * 0.5f;
        var center = new Point(cx, cy);

        if (IsLive)
        {
            float coreR = Math.Min(4.5f, maxR * 0.36f);
            if (ReducedStaticHalo)
            {
                // Static soft halo for Reduced/Off motion — zero continuous animation
                dc.FillCircle(center, coreR * 2.1f, Oklch.WithAlpha(MarkerColor, 0.22));
            }
            else
            {
                // Smooth cubic ease-out expanding ring from core to outer radius
                double p = _pulsePhase - Math.Floor(_pulsePhase);
                double eased = 1.0 - Math.Pow(1.0 - p, 2.6);
                float haloR = coreR + (float)((maxR - coreR - 1.0f) * eased);
                double alpha = (1.0 - p) * 0.42;
                if (alpha > 0.01)
                {
                    dc.FillCircle(center, haloR, Oklch.WithAlpha(MarkerColor, alpha));
                }
            }

            // Crisp surface collar + vibrant core dot
            dc.FillCircle(center, coreR + 2.0f, SurfaceColor);
            dc.FillCircle(center, coreR, MarkerColor);
            return;
        }

        if (Kind == TimelineMarkerKind.Ring)
        {
            float outerR = Math.Min(6.0f, maxR * 0.46f);
            float innerR = Math.Max(2.5f, outerR - 2.0f);
            dc.FillCircle(center, outerR + 2.0f, SurfaceColor);
            dc.FillCircle(center, outerR, MarkerColor);
            dc.FillCircle(center, innerR, SurfaceColor);
            return;
        }

        // Default Dot: crisp surface ring + filled tone circle
        float dotR = Math.Min(4.8f, maxR * 0.38f);
        dc.FillCircle(center, dotR + 2.5f, SurfaceColor);
        dc.FillCircle(center, dotR, MarkerColor);
    }
}

/// <summary>Shared visual builders for actor avatars and hairline-ring system icon markers.</summary>
internal static class TimelineVisuals
{
    internal static Node RenderAvatarMarker(string actor, string? avatarUrl, double diameter, in TimelinePalette palette)
    {
        bool hasImage = !string.IsNullOrWhiteSpace(avatarUrl);
        string ringHex = Oklch.ToCssHex(palette.MarkerRingColor);
        string sizeStyle = FormattableString.Invariant(
            $"width:{diameter:0}px;height:{diameter:0}px;box-shadow:inset 0 0 0 1px {ringHex};");
        int fontSize = diameter <= 22 ? 9 : 11;

        var container = new Div
        {
            Class = "relative inline-flex items-center justify-center rounded-pill font-semibold shrink-0 select-none overflow-hidden",
            Role = Role.Image,
        };
        container.Attributes["aria-label"] = actor;
        container.Attributes["data-slot"] = "arc-timeline-marker";
        container.Attributes["data-marker-kind"] = "avatar";

        if (hasImage)
        {
            container.Attributes["style"] = sizeStyle;
            container.Children =
            [
                new UIImage
                {
                    Source = avatarUrl,
                    Alt = actor,
                    Class = "size-full rounded-pill object-cover",
                },
            ];
        }
        else
        {
            var (bg, fg) = TimelineTokens.ComputeAvatarColors(actor, palette.IsDark);
            container.Attributes["style"] = FormattableString.Invariant(
                $"{sizeStyle}background-color:{Oklch.ToCssHex(bg)};color:{Oklch.ToCssHex(fg)};font-size:{fontSize}px;");
            container.Children =
            [
                new UIText(TimelineFormatting.ExtractInitials(actor)) { Class = "leading-none tracking-tight" },
            ];
        }

        return container;
    }

    internal static Node RenderIconMarker(TimelineEvent ev, double diameter, in TimelinePalette palette)
    {
        Color tint = TimelineTokens.ToneTint(ev.Tone, palette);
        Color fg = ev.Tone == TimelineTone.Neutral ? palette.Secondary : TimelineTokens.ToneColor(ev.Tone, palette);
        Color ring = palette.MarkerRingColor;

        string style = FormattableString.Invariant(
            $"width:{diameter:0}px;height:{diameter:0}px;background-color:{Oklch.ToCssHex(tint)};color:{Oklch.ToCssHex(fg)};border-color:{Oklch.ToCssHex(ring)};");

        string glyphClass = diameter <= 22 ? "size-3 pointer-events-none" : "size-3.5 pointer-events-none";

        var badge = new Div
        {
            Class = "relative inline-flex items-center justify-center rounded-pill border shrink-0",
            Children = [ArcParts.Glyph(ev.Icon!, glyphClass)],
        };
        badge.Attributes["style"] = style;
        badge.Attributes["data-slot"] = "arc-timeline-marker";
        badge.Attributes["data-marker-kind"] = "icon";
        return badge;
    }
}
