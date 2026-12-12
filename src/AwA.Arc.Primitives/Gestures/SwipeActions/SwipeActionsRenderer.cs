using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Single-pass vector &amp; typography renderer for revealed <see cref="SwipeActionsRow"/> layers on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing <c>TKCode.Arc.SwipeActionsRowLayers</c> 1:1 with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class SwipeActionsRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float FontSize), TextLayout> _labelCache = new();

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required IReadOnlyList<SwipeAction> LeadingActions { get; init; }
        public required IReadOnlyList<SwipeAction> TrailingActions { get; init; }
        public required double Offset { get; init; }
        public required (SwipeActionSide Side, int Index)? Covering { get; init; }
        public required double CoverProgress { get; init; }
        public required double ActionExtent { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Size bounds, in PaintState state)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f || Math.Abs(state.Offset) < 0.01)
        {
            return;
        }

        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _labelCache.Clear();
        }

        dc.Save();
        dc.ClipRect(new Rect(0f, 0f, bounds.Width, bounds.Height));

        DrawSide(dc, textEngine, bounds, state, SwipeActionSide.Leading, state.LeadingActions);
        DrawSide(dc, textEngine, bounds, state, SwipeActionSide.Trailing, state.TrailingActions);

        dc.Restore();
    }

    private void DrawSide(
        DrawingContext dc,
        TextEngine textEngine,
        Size bounds,
        in PaintState state,
        SwipeActionSide side,
        IReadOnlyList<SwipeAction> actions)
    {
        int count = actions.Count;
        int direction = SwipeActionsMath.Direction(side);
        if (count == 0 || state.Offset * direction <= 0.0)
        {
            return;
        }

        int? coverRank = null;
        if (state.Covering is { } covering && covering.Side == side && covering.Index >= 0 && covering.Index < count)
        {
            coverRank = SwipeActionsMath.RankOfAction(side, covering.Index, count);
        }

        double cover = state.CoverProgress;
        double extent = state.ActionExtent;

        for (int rank = 0; rank < count; rank++)
        {
            var action = actions[SwipeActionsMath.ActionIndexOfRank(side, rank, count)];
            var layer = SwipeActionsMath.ComputeLayer(
                side,
                rank,
                count,
                state.Offset,
                coverRank,
                cover,
                bounds.Width,
                bounds.Height,
                extent);

            var (fill, ink) = ResolveToneColors(action.Tone, state.Tokens);
            if (layer.Fill.Width > 0.0f)
            {
                dc.FillRect(layer.Fill, fill);
            }

            DrawGlyph(dc, textEngine, action, ink, layer, bounds.Height, state.Tokens);
        }
    }

    private void DrawGlyph(
        DrawingContext dc,
        TextEngine textEngine,
        SwipeAction action,
        Color ink,
        in SwipeLayerGeometry layer,
        float height,
        ArcDesignTokens tokens)
    {
        float glyphExtent = (float)SwipeActionsMath.ActionGlyphExtent;
        float glyphGap = (float)SwipeActionsMath.ActionGlyphGap;
        float fontSize = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);

        TextLayout? label = string.IsNullOrEmpty(action.Label)
            ? null
            : GetCachedLabel(textEngine, action.Label, fontSize);

        float labelHeight = label?.Height ?? 0f;
        float iconHeight = action.Icon is not null ? glyphExtent : 0f;
        float totalHeight = iconHeight + (iconHeight > 0f && label is not null ? glyphGap : 0f) + labelHeight;
        float top = (height - totalHeight) * 0.5f;
        float centerX = (float)layer.GlyphCenter;

        if (action.Icon is { } icon && layer.IconReveal > 0.001)
        {
            float scale = (float)(0.6 + 0.4 * layer.IconReveal);
            float centerY = top + glyphExtent * 0.5f;
            var iconColor = Oklch.WithAlpha(ink, ink.A * layer.IconReveal);

            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(centerX, centerY)));
            icon.Draw(
                dc,
                new Rect(centerX - glyphExtent * 0.5f, top, glyphExtent, glyphExtent),
                new SvgRenderOptions
                {
                    CurrentColor = iconColor,
                    ClipToViewport = false,
                });
            dc.Restore();
        }

        if (label is not null && layer.LabelReveal > 0.001)
        {
            var labelColor = Oklch.WithAlpha(ink, ink.A * layer.LabelReveal);
            float labelY = top + (iconHeight > 0f ? iconHeight + glyphGap : 0f);
            float labelX = centerX - label.Width * 0.5f;
            label.Paint(dc, new Point(labelX, labelY), new Paint(labelColor));
        }
    }

    private TextLayout GetCachedLabel(TextEngine engine, string text, float fontSize)
    {
        var key = (text, fontSize);
        if (_labelCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_labelCache.Count > 128)
        {
            _labelCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _labelCache[key] = layout;
        return layout;
    }

    internal static (Color Fill, Color Ink) ResolveToneColors(SwipeActionTone tone, ArcDesignTokens tokens) => tone switch
    {
        SwipeActionTone.Accent => (tokens.Accent, tokens.AccentForeground),
        SwipeActionTone.Danger => (tokens.Danger, tokens.Background),
        SwipeActionTone.Success => (tokens.Success, BestContrastInk(tokens.Success, tokens)),
        SwipeActionTone.Warning => (tokens.Warning, BestContrastInk(tokens.Warning, tokens)),
        _ => (SwipeActionsMath.ComputeNeutralActionColor(tokens), tokens.Foreground),
    };

    private static Color BestContrastInk(Color bg, ArcDesignTokens tokens)
        => Oklch.Contrast(tokens.Background, bg) >= Oklch.Contrast(tokens.Foreground, bg)
            ? tokens.Background
            : tokens.Foreground;
}
