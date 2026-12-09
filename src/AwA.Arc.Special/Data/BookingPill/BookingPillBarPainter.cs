using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Zero-allocation <see cref="DrawingSurface"/> painter for the <see cref="BookingPill"/> bar shell:
/// renders the outer pill elevation shadow, smoothly transitioning shell background (<c>SurfaceRaised</c> ↔ <c>SurfaceMuted</c>),
/// 1px <c>Border</c> edge, soft segment hover fills, gliding spring-blended raised active chip (<c>SurfaceRaised</c> +
/// <c>ShadowRaised</c>), spring-fading segment dividers, and keyboard focus-visible rings.
/// </summary>
internal sealed class BookingPillBarPainter
{
    private static readonly Stroke s_borderStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required BookingPillRowLayout RowLayout { get; init; }
        public required double ShellOpenT { get; init; }
        public required double Hover0 { get; init; }
        public required double Hover1 { get; init; }
        public required double Hover2 { get; init; }
        public required int FocusedSlot { get; init; } // -1 = none, 0..2 = segments, 3 = search
        public required bool FocusVisible { get; init; }
        public required double PillPadding { get; init; }
    }

    public void Render(DrawingContext dc, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }

        var tokens = state.Tokens;
        float radius = bounds.Height * 0.5f;
        var shellRect = new Rect(0f, 0f, bounds.Width, bounds.Height);
        var shellRound = new RoundRect(shellRect, radius);

        // 1. Resting pill drop shadow (Arc ShadowResting)
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(shellRound, new BoxShadow(0f, 3f, 12f, 0f, new Color(0f, 0f, 0f, 0.34f)));
            dc.DrawBoxShadow(shellRound, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.24f)));
        }
        else
        {
            dc.DrawBoxShadow(shellRound, new BoxShadow(0f, 2f, 10f, 0f, new Color(0f, 0f, 0f, 0.055f)));
            dc.DrawBoxShadow(shellRound, new BoxShadow(0f, 1f, 2.5f, 0f, new Color(0f, 0f, 0f, 0.045f)));
        }

        // 2. Shell background: smoothly blends SurfaceRaised (closed) -> recessed open surface
        Color openShellBg = tokens.IsDark ? tokens.Surface : tokens.SurfaceMuted;
        Color shellBg = ArcSpecialParts.LerpColor(tokens.SurfaceRaised, openShellBg, (float)Math.Clamp(state.ShellOpenT, 0.0, 1.0));
        dc.FillRoundRect(shellRound, shellBg);

        // 1px outer border inset by 0.5px for crisp single-pixel hairline rendering
        var borderRound = new RoundRect(new Rect(0.5f, 0.5f, bounds.Width - 1f, bounds.Height - 1f), MathF.Max(0f, radius - 0.5f));
        dc.StrokeRoundRect(borderRound, tokens.Border, s_borderStroke);

        float pad = (float)state.PillPadding + 1f; // PillPadding (6) + 1px border
        var layout = state.RowLayout;

        // 3. Soft hover pill fills under non-open hovered segments (Arc BorderSubtle)
        PaintHoverFill(dc, layout.Segment0, pad, state.Hover0, tokens);
        PaintHoverFill(dc, layout.Segment1, pad, state.Hover1, tokens);
        PaintHoverFill(dc, layout.Segment2, pad, state.Hover2, tokens);

        // 4. Gliding raised active chip (Arc SurfaceRaised + ShadowRaised + RadiusPill)
        if (layout.ChipOpacity > 0.005 && layout.ChipRect.Width > 2f && layout.ChipRect.Height > 2f)
        {
            float op = (float)Math.Clamp(layout.ChipOpacity, 0.0, 1.0);
            var chipRect = new Rect(
                pad + layout.ChipRect.Left,
                pad + layout.ChipRect.Top,
                layout.ChipRect.Width,
                layout.ChipRect.Height);
            var chipRound = new RoundRect(chipRect, chipRect.Height * 0.5f);

            // ShadowRaised scales cleanly with chip opacity
            if (tokens.IsDark)
            {
                dc.DrawBoxShadow(chipRound, new BoxShadow(0f, 4f, 14f, 0f, new Color(0f, 0f, 0f, 0.42f * op)));
                dc.DrawBoxShadow(chipRound, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.28f * op)));
            }
            else
            {
                dc.DrawBoxShadow(chipRound, new BoxShadow(0f, 4f, 14f, 0f, new Color(0f, 0f, 0f, 0.09f * op)));
                dc.DrawBoxShadow(chipRound, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.06f * op)));
            }

            Color chipFill = tokens.IsDark
                ? Oklch.MixOklab(tokens.SurfaceRaised, tokens.Foreground, 0.06)
                : tokens.SurfaceRaised;
            dc.FillRoundRect(chipRound, ArcSpecialParts.WithAlpha(chipFill, op));

            // Crisp hairline rim so the raised chip reads cleanly in both light and dark modes
            Color rimColor = tokens.IsDark
                ? new Color(1f, 1f, 1f, 0.12f * op)
                : new Color(0f, 0f, 0f, 0.05f * op);
            var chipRim = new RoundRect(
                new Rect(chipRect.Left + 0.5f, chipRect.Top + 0.5f, chipRect.Width - 1f, chipRect.Height - 1f),
                MathF.Max(0f, chipRect.Height * 0.5f - 0.5f));
            dc.StrokeRoundRect(chipRim, rimColor, s_borderStroke);
        }

        // 5. Thin 1px x 28px vertical dividers between segments, fading while either neighbour is open
        float divH = (float)BookingPillMetrics.DividerHeight;
        float divTop = (bounds.Height - divH) * 0.5f;
        PaintDivider(dc, pad + (float)layout.Divider0X, divTop, divH, layout.Divider0Opacity, tokens.Border);
        PaintDivider(dc, pad + (float)layout.Divider1X, divTop, divH, layout.Divider1Opacity, tokens.Border);

        // 6. Keyboard focus-visible ring (Arc FocusRingMargin = -3 -> 3px outset, 2px FocusRing stroke)
        if (state.FocusVisible && state.FocusedSlot is >= 0 and <= 3)
        {
            Rect slotRect = state.FocusedSlot switch
            {
                0 => layout.Segment0,
                1 => layout.Segment1,
                2 => layout.Segment2,
                _ => layout.SearchRect,
            };
            if (slotRect.Width > 2f && slotRect.Height > 2f)
            {
                float outset = (float)BookingPillMetrics.FocusRingOutset;
                var focusRect = new Rect(
                    pad + slotRect.Left - outset,
                    pad + slotRect.Top - outset,
                    slotRect.Width + outset * 2f,
                    slotRect.Height + outset * 2f);
                var focusRound = new RoundRect(focusRect, focusRect.Height * 0.5f);
                dc.StrokeRoundRect(focusRound, tokens.FocusRing, s_focusStroke);
            }
        }
    }

    private static void PaintHoverFill(DrawingContext dc, Rect segRect, float pad, double hoverAlpha, ArcDesignTokens tokens)
    {
        if (hoverAlpha <= 0.005 || segRect.Width <= 2f || segRect.Height <= 2f)
        {
            return;
        }
        float alpha = (float)Math.Clamp(hoverAlpha, 0.0, 1.0);
        Color fill = ArcSpecialParts.WithAlpha(tokens.BorderSubtle, tokens.BorderSubtle.A * alpha);
        var r = new Rect(pad + segRect.Left, pad + segRect.Top, segRect.Width, segRect.Height);
        dc.FillRoundRect(new RoundRect(r, r.Height * 0.5f), fill);
    }

    private static void PaintDivider(DrawingContext dc, float centerX, float top, float height, double opacity, Color borderColor)
    {
        if (opacity <= 0.005)
        {
            return;
        }
        float x = MathF.Round(centerX) - 0.5f;
        Color col = ArcSpecialParts.WithAlpha(borderColor, borderColor.A * (float)Math.Clamp(opacity, 0.0, 1.0));
        dc.FillRect(new Rect(x, top, 1f, height), col);
    }
}
