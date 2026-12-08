using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Renders the open card's activity panel (Arc Wallet stack, design reference):
/// balance label + counting-up amount over a 1px rule, followed by up to 3 transaction rows
/// with 32px round badges, merchant/detail copy, signed tabular amounts, and staggered fade/rise animation.
/// </summary>
internal static class WalletStackDetailPainter
{
    public const int MaxRows = 3;

    private static readonly string[] s_displayFonts = ["Geist", "Inter", "SF Pro Display", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly record struct DetailTextKey(
        string Text,
        bool Display,
        int FontSizeTenths,
        int TrackingThousandths,
        int MaxWidthTenths,
        bool Tabular);

    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<DetailTextKey, TextLayout>> s_cache = new();

    public static void Paint(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        WalletStackCard? card,
        WalletStackFormat format,
        double balanceValue,
        double bodyOpacity,
        ReadOnlySpan<double> rowOpacities,
        ReadOnlySpan<double> rowOffsets,
        ArcDesignTokens tokens)
    {
        if (card is null || bodyOpacity <= 0.002 || rect.Width < 16f || rect.Height < 16f)
        {
            return;
        }

        float bodyAlpha = (float)Math.Clamp(bodyOpacity, 0.0, 1.0);
        Color fg = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * bodyAlpha);
        Color secondary = ArcSpecialParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * bodyAlpha);
        Color muted = ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * bodyAlpha);
        Color border = ArcSpecialParts.WithAlpha(tokens.Border, tokens.Border.A * bodyAlpha);
        Color surfaceMuted = ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * bodyAlpha);
        Color success = ArcSpecialParts.WithAlpha(tokens.Success, tokens.Success.A * bodyAlpha);

        float x0 = rect.Left + 2f;
        float right = rect.Right - 2f;
        float contentWidth = MathF.Max(16f, right - x0);
        float y = rect.Top;

        // Balance header row: label (14px secondary, bottom-aligned) + amount (22px display, -0.03em, tabular) over 1px rule.
        string balanceText = format.Money((decimal)Math.Round(balanceValue, 2));
        var moneyLayout = GetText(engine, balanceText, display: true, 22f, -0.03f, float.PositiveInfinity, tabular: true);
        float labelMaxW = MathF.Max(20f, contentWidth - moneyLayout.Width - 12f);
        var labelLayout = GetText(engine, card.BalanceLabel, display: false, 14f, 0f, labelMaxW, tabular: false);

        float balanceRowHeight = MathF.Max(moneyLayout.Height, labelLayout.Height);
        float baselineBottom = y + balanceRowHeight;
        labelLayout.Paint(dc, new Point(x0, baselineBottom - labelLayout.Height - 2f), new Paint(secondary));
        moneyLayout.Paint(dc, new Point(right - moneyLayout.Width, baselineBottom - moneyLayout.Height), new Paint(fg));

        float ruleY = baselineBottom + 8f;
        dc.DrawLine(new Point(rect.Left, ruleY), new Point(rect.Right, ruleY), border, new Stroke(1f));

        // Up to 3 transaction rows below the rule (spacing 4px from rule, 4px vertical padding per row).
        float rowTop = ruleY + 5f;
        int count = Math.Min(MaxRows, card.Transactions.Count);
        for (int i = 0; i < count; i++)
        {
            double rOp = i < rowOpacities.Length ? Math.Clamp(rowOpacities[i], 0.0, 1.0) : 1.0;
            double rOff = i < rowOffsets.Length ? rowOffsets[i] : 0.0;
            float rowAlpha = (float)(rOp * bodyAlpha);
            float rowH = 44f;
            if (rowAlpha > 0.002f)
            {
                var tx = card.Transactions[i];
                float ry = rowTop + (float)rOff;

                Color rFg = ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * rowAlpha);
                Color rSec = ArcSpecialParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * rowAlpha);
                Color rMut = ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * rowAlpha);
                Color rSurf = ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * rowAlpha);
                Color rSucc = ArcSpecialParts.WithAlpha(tokens.Success, tokens.Success.A * rowAlpha);

                // 32px round badge (avatar / OKLCH initials / Lucide icon)
                var badgeRect = new Rect(x0, ry + (rowH - 32f) * 0.5f, 32f, 32f);
                if (rowAlpha < 0.995f)
                {
                    dc.PushLayer(new LayerOptions(rowAlpha, BlendMode.SrcOver, badgeRect));
                    WalletStackCardPainter.PaintTransactionBadge(dc, badgeRect, engine, tx, tokens.SurfaceMuted, tokens.TextSecondary);
                    dc.PopLayer();
                }
                else
                {
                    WalletStackCardPainter.PaintTransactionBadge(dc, badgeRect, engine, tx, rSurf, rSec);
                }

                // Signed amount (right-aligned, 14px tabular, Success for positive inflows).
                bool positive = tx.Amount > 0;
                string signedText = format.Signed(tx.Amount);
                var amountLayout = GetText(engine, signedText, display: false, 14f, 0f, float.PositiveInfinity, tabular: true);
                float amountX = right - amountLayout.Width;
                float amountY = ry + (rowH - amountLayout.Height) * 0.5f;
                amountLayout.Paint(dc, new Point(amountX, amountY), new Paint(positive ? rSucc : rFg));

                // Merchant (14px foreground) over Detail (12px muted), 10px gap after badge and before amount.
                float textX = x0 + 32f + 10f;
                float textMaxW = MathF.Max(20f, amountX - 10f - textX);
                var merchantLayout = GetText(engine, tx.Merchant, display: false, 14f, 0f, textMaxW, tabular: false);
                var detailLayout = GetText(engine, tx.Detail, display: false, 12f, 0f, textMaxW, tabular: false);

                float stackH = merchantLayout.Height + 1f + detailLayout.Height;
                float textTop = ry + (rowH - stackH) * 0.5f;
                merchantLayout.Paint(dc, new Point(textX, textTop), new Paint(rFg));
                detailLayout.Paint(dc, new Point(textX, textTop + merchantLayout.Height + 1f), new Paint(rMut));
            }
            rowTop += rowH;
        }
    }

    /// <summary>Evaluates CSS cubic-bezier(x1, y1, x2, y2) at normalized progress t in [0, 1].</summary>
    public static double CubicBezier(double x1, double y1, double x2, double y2, double t)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;

        // Solve x(u) = t with Newton-Raphson (5 iterations + bisection fallback).
        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double x = BezierCoord(x1, x2, u) - t;
            if (Math.Abs(x) < 1e-6)
            {
                break;
            }
            double dx = BezierDeriv(x1, x2, u);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - x / dx, 0.0, 1.0);
        }
        return BezierCoord(y1, y2, u);
    }

    private static double BezierCoord(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * u * p1 + 3.0 * inv * u * u * p2 + u * u * u;
    }

    private static double BezierDeriv(double p1, double p2, double u)
    {
        double inv = 1.0 - u;
        return 3.0 * inv * inv * p1 + 6.0 * inv * u * (p2 - p1) + 3.0 * u * u * (1.0 - p2);
    }

    private static TextLayout GetText(
        TextEngine engine,
        string text,
        bool display,
        float fontSize,
        float letterSpacingEm,
        float maxWidth,
        bool tabular)
    {
        var cache = s_cache.GetOrCreateValue(engine);
        bool trimmed = float.IsFinite(maxWidth);
        var key = new DetailTextKey(
            text,
            display,
            (int)MathF.Round(fontSize * 10f),
            (int)MathF.Round(letterSpacingEm * 1000f),
            trimmed ? (int)MathF.Round(maxWidth * 10f) : -1,
            tabular);

        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        if (cache.Count > 256)
        {
            cache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            Ellipsis = trimmed ? "…" : null,
            TextStyle = new TextStyle
            {
                FontFamilies = display ? s_displayFonts : s_bodyFonts,
                FontSize = MathF.Max(1f, fontSize),
                FontWeight = FontWeight.Normal,
                LetterSpacing = letterSpacingEm * fontSize,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
        };

        var layout = engine.CreateLayout(text, style, trimmed ? maxWidth : float.PositiveInfinity);
        cache[key] = layout;
        return layout;
    }
}
