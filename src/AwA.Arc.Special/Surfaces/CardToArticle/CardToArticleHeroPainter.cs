using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// Per-instance hero typography cache and vector/backdrop renderer for <see cref="CardToArticle"/>.
/// Draws the cover-cropped artwork, 60% bottom scrim, frosted top-left tag pill, and bottom-left balanced
/// display title + meta line — all sized as exact fractions of picture width W so card and article hero
/// are geometrically identical at two scales.
/// </summary>
internal sealed class CardToArticleHeroPainter
{
    private static readonly Filter s_pillFrostFilter = new(
        FilterOperation.Blur(CardToArticleLayout.PillBlurRadius * 0.57735f + 0.5f));

    private static readonly Filter s_backdropBlurFilter = new(
        FilterOperation.Blur(CardToArticleLayout.BackdropBlurRadius * 0.57735f + 0.5f),
        FilterOperation.Saturate(CardToArticleLayout.BackdropSaturation));

    private static readonly string[] s_displayFamilies = ["Geist", "Inter", "sans-serif"];
    private static readonly string[] s_bodyFamilies = ["Inter", "sans-serif"];

    private TextEngine? _cachedEngine;
    private float _cachedWidth = -1f;
    private string? _cachedTag;
    private string? _cachedTitle;
    private string? _cachedMeta;

    private TextLayout? _tagLayout;
    private TextLayout? _titleLayout;
    private TextLayout? _metaLayout;

    /// <summary>Balanced wrap width of the hero title at the last painted width (for fidelity tests).</summary>
    public double TitleWrapWidth { get; private set; }

    /// <summary>Line count of the hero title at the last painted width (for fidelity tests).</summary>
    public int TitleLines => _titleLayout?.LineCount ?? 0;

    /// <summary>Computed display font size of the hero title at the last painted width (for fidelity tests).</summary>
    public double TitleFontSize => _cachedWidth > 0f ? _cachedWidth * CardToArticleLayout.TitleFont : 0.0;

    public void PaintHero(in DrawingSurfacePaintContext ctx, CardToArticleItem item)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        float width = rect.Width;
        float height = rect.Height;
        if (width <= 0.5f || height <= 0.5f)
        {
            return;
        }

        var bounds = new Rect(0f, 0f, width, height);

        // 1. Cover-cropped artwork (Bitmap -> custom Artwork callback -> curated 800×600 vector scene).
        if (item.Image is { } bitmap && bitmap.Width > 0 && bitmap.Height > 0)
        {
            var src = CardToArticleLayout.CoverSource(new Size(bitmap.Width, bitmap.Height), bounds.Size);
            dc.DrawImage(bitmap, src, bounds);
        }
        else if (item.Artwork is { } customArt)
        {
            dc.Save();
            dc.ClipRect(bounds);
            customArt(dc, bounds);
            dc.Restore();
        }
        else
        {
            CardToArticleSampleArt.DrawScene(dc, bounds, item.SceneIndex);
        }

        // 2. Bottom 60% linear dark scrim (0% -> 62% black; identical in light & dark themes).
        float scrimTop = (float)(height * CardToArticleLayout.ScrimTop);
        var scrimColor = CardToArticleLayout.ScrimShadeColor;
        var scrimBrush = new LinearGradientBrush(
            new Point(0f, scrimTop),
            new Point(0f, height),
            [
                new GradientStop(0f, new Color(scrimColor.R, scrimColor.G, scrimColor.B, 0f)),
                new GradientStop(1f, scrimColor),
            ]);
        dc.FillRect(new Rect(0f, scrimTop, width, height - scrimTop), new Paint(scrimBrush));

        EnsureTextLayouts(ctx.TextEngine, width, item);

        // 3. Top-left frosted tag pill (0.05W inset, white α.82 over 12px backdrop blur, dark ink).
        if (_tagLayout is { } tagLayout)
        {
            float fontSize = (float)(width * CardToArticleLayout.TagFont);
            float padX = (float)(fontSize * CardToArticleLayout.TagPaddingX);
            float padY = (float)(fontSize * CardToArticleLayout.TagPaddingY);
            float inset = (float)(width * CardToArticleLayout.TagInset);
            var pillRect = new Rect(inset, inset, tagLayout.Width + 2f * padX, tagLayout.Height + 2f * padY);
            float radius = pillRect.Height * 0.5f;
            var pillShape = new RoundRect(pillRect, radius);

            dc.DrawBackdrop(pillShape, s_pillFrostFilter, 1f);
            dc.FillRoundRect(pillShape, CardToArticleLayout.TagFillColor);
            tagLayout.Paint(dc, new Point(pillRect.X + padX, pillRect.Y + padY));
        }

        // 4. Bottom-left caption stack: balanced title above meta line.
        float left = (float)(width * CardToArticleLayout.CaptionInsetX);
        float bottom = (float)(height - width * CardToArticleLayout.CaptionInsetBottom);

        if (_metaLayout is { } metaLayout)
        {
            bottom -= metaLayout.Height;
            metaLayout.Paint(dc, new Point(left, bottom));
            bottom -= (float)(width * CardToArticleLayout.CaptionGap);
        }

        if (_titleLayout is { } titleLayout)
        {
            bottom -= titleLayout.Height;
            titleLayout.Paint(dc, new Point(left, bottom));
        }
    }

    private void EnsureTextLayouts(TextEngine engine, float width, CardToArticleItem item)
    {
        if (ReferenceEquals(_cachedEngine, engine)
            && MathF.Abs(_cachedWidth - width) < 0.05f
            && string.Equals(_cachedTag, item.Tag, StringComparison.Ordinal)
            && string.Equals(_cachedTitle, item.Title, StringComparison.Ordinal)
            && string.Equals(_cachedMeta, item.Meta, StringComparison.Ordinal))
        {
            return;
        }

        _cachedEngine = engine;
        _cachedWidth = width;
        _cachedTag = item.Tag;
        _cachedTitle = item.Title;
        _cachedMeta = item.Meta;
        _tagLayout = null;
        _titleLayout = null;
        _metaLayout = null;
        TitleWrapWidth = 0.0;

        if (!string.IsNullOrEmpty(item.Tag))
        {
            float size = MathF.Max(1f, (float)(width * CardToArticleLayout.TagFont));
            var style = new ParagraphStyle
            {
                WhiteSpace = WhiteSpace.NoWrap,
                LineHeight = LineHeight.Pixels(size * (float)CardToArticleLayout.TagLineHeight),
                TextStyle = new TextStyle
                {
                    FontFamilies = s_bodyFamilies,
                    FontSize = size,
                    FontWeight = FontWeight.Medium,
                    Color = CardToArticleLayout.OnPictureInkColor,
                },
            };
            _tagLayout = engine.CreateLayout(item.Tag, style, float.PositiveInfinity);
        }

        if (!string.IsNullOrEmpty(item.Title))
        {
            float size = MathF.Max(1f, (float)(width * CardToArticleLayout.TitleFont));
            double maxW = Math.Max(1.0, width * (1.0 - 2.0 * CardToArticleLayout.CaptionInsetX));
            var style = new ParagraphStyle
            {
                TextAlign = TextAlign.Left,
                LineHeight = LineHeight.Pixels(size * (float)CardToArticleLayout.TitleLineHeight),
                TextStyle = new TextStyle
                {
                    FontFamilies = s_displayFamilies,
                    FontSize = size,
                    FontWeight = FontWeight.Medium,
                    LetterSpacing = size * (float)CardToArticleLayout.TitleTracking,
                    Color = CardToArticleLayout.TitleInkColor,
                },
            };

            // TextLayout reuses shaping across repeated Layout(w) calls — binary search is ultra-fast.
            var layout = engine.CreateLayout(item.Title, style, (float)maxW);
            TitleWrapWidth = CardToArticleLayout.Balance(
                maxW,
                w =>
                {
                    layout.Layout((float)w);
                    return layout.LineCount;
                },
                Math.Max(0.25, width * 0.001));
            layout.Layout((float)TitleWrapWidth);
            _titleLayout = layout;
        }

        if (!string.IsNullOrEmpty(item.Meta))
        {
            float size = MathF.Max(1f, (float)CardToArticleLayout.MetaFontSize(width));
            var style = new ParagraphStyle
            {
                WhiteSpace = WhiteSpace.NoWrap,
                LineHeight = LineHeight.Pixels(size * (float)CardToArticleLayout.MetaLineHeight),
                TextStyle = new TextStyle
                {
                    FontFamilies = s_bodyFamilies,
                    FontSize = size,
                    FontWeight = FontWeight.Normal,
                    Color = CardToArticleLayout.MetaInkColor,
                },
            };
            _metaLayout = engine.CreateLayout(item.Meta, style, float.PositiveInfinity);
        }
    }

    /// <summary>
    /// Paints the full-viewport frosted article backdrop: 10px backdrop blur + saturate(1.1)
    /// overlaid with the theme's page background tinted at 55% alpha, modulated by <paramref name="scrimProgress"/>.
    /// </summary>
    public static void PaintBackdrop(in DrawingSurfacePaintContext ctx, double scrimProgress, ArcDesignTokens tokens)
    {
        float p = (float)Math.Clamp(scrimProgress, 0.0, 1.0);
        if (p <= 0.001f)
        {
            return;
        }
        var rect = ctx.ContentBox;
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }
        var dc = ctx.DrawingContext;
        var full = new Rect(0f, 0f, rect.Width, rect.Height);
        dc.DrawBackdrop(new RoundRect(full, 0f), s_backdropBlurFilter, p);
        dc.FillRect(full, ArcSpecialParts.WithAlpha(tokens.Background, (float)(CardToArticleLayout.BackdropOpacity * p)));
    }

    /// <summary>
    /// Paints the 36px frosted circular close button over the article hero:
    /// 12px circular backdrop blur + white α.80 fill + crisp 18px Lucide X (1.75px rounded stroke) in dark ink.
    /// </summary>
    public static void PaintCloseButton(in DrawingSurfacePaintContext ctx)
    {
        var rect = ctx.ContentBox;
        float w = rect.Width;
        float h = rect.Height;
        if (w <= 0.5f || h <= 0.5f)
        {
            return;
        }

        var dc = ctx.DrawingContext;
        var bounds = new Rect(0f, 0f, w, h);
        var circle = new RoundRect(bounds, MathF.Min(w, h) * 0.5f);

        dc.DrawBackdrop(circle, s_pillFrostFilter, 1f);
        dc.FillRoundRect(circle, CardToArticleLayout.CloseFillColor);

        // Lucide X: (18, 6) -> (6, 18) and (6, 6) -> (18, 18) in a 24×24 viewBox scaled to 18px.
        float glyph = (float)CardToArticleLayout.CloseGlyphSize;
        float scale = glyph / 24f;
        float ox = (w - glyph) * 0.5f;
        float oy = (h - glyph) * 0.5f;
        float x0 = ox + 6f * scale;
        float y0 = oy + 6f * scale;
        float x1 = ox + 18f * scale;
        float y1 = oy + 18f * scale;

        var stroke = new Stroke((float)CardToArticleLayout.CloseGlyphStroke, StrokeCap.Round, StrokeJoin.Round);
        var ink = CardToArticleLayout.OnPictureInkColor;
        dc.DrawLine(new Point(x1, y0), new Point(x0, y1), ink, stroke);
        dc.DrawLine(new Point(x0, y0), new Point(x1, y1), ink, stroke);
    }
}
