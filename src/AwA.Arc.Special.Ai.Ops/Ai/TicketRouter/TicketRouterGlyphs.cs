using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The 24×24 Lucide glyphs of <see cref="TicketRouter"/> matching official <c>TKCode.Arc.TicketRouterGlyphs</c>:
/// neutral channel glyphs (never a brand mark), intent glyphs, and sentiment glyphs.
/// </summary>
internal static class TicketRouterGlyphs
{
    private const string Circle = "M2 12a10 10 0 1 0 20 0a10 10 0 1 0-20 0";

    private static SvgDocument? s_lifeBuoy;
    private static SvgDocument? s_frown;
    private static SvgDocument? s_meh;

    /// <summary>Lucide <c>life-buoy</c>, the help desk channel.</summary>
    public static SvgDocument LifeBuoy => s_lifeBuoy ??= ParseStrokePath(
        Circle + " M8 12a4 4 0 1 0 8 0a4 4 0 1 0-8 0 M4.93 4.93l4.24 4.24 M14.83 9.17l4.24-4.24 M14.83 14.83l4.24 4.24 M9.17 14.83l-4.24 4.24");

    /// <summary>Lucide <c>frown</c>, the negative sentiment.</summary>
    public static SvgDocument Frown => s_frown ??= ParseStrokePath(
        Circle + " M16 16s-1.5-2-4-2-4 2-4 2 M9 9h.01 M15 9h.01");

    /// <summary>Lucide <c>meh</c>, the neutral sentiment.</summary>
    public static SvgDocument Meh => s_meh ??= ParseStrokePath(
        Circle + " M8 15h8 M9 9h.01 M15 9h.01");

    public static SvgDocument Channel(TicketChannel channel) => channel switch
    {
        TicketChannel.Chat => ArcIcons.MessageCircle,
        TicketChannel.Messages => ArcIcons.MessageSquare,
        TicketChannel.HelpDesk => LifeBuoy,
        _ => ArcIcons.Mail,
    };

    public static SvgDocument Intent(TicketIntent intent) => intent switch
    {
        TicketIntent.Billing => ArcIcons.CreditCard,
        TicketIntent.Refund => ArcIcons.RotateCcw,
        TicketIntent.Bug => ArcIcons.Bug,
        TicketIntent.Feature => ArcIcons.Lightbulb,
        _ => ArcIcons.CircleHelp,
    };

    public static SvgDocument Sentiment(TicketSentiment sentiment) => sentiment switch
    {
        TicketSentiment.Positive => ArcIcons.Smile,
        TicketSentiment.Negative => Frown,
        _ => Meh,
    };

    private static SvgDocument ParseStrokePath(string d)
    {
        string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\""
            + d + "\"/></svg>";
        return SvgDocument.Parse(svg);
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for 24×24 SVG icons tinted to any color.</summary>
internal sealed class TicketRouterIconCache
{
    private const int MaxEntries = 192;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);
    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = TicketRouterTokens.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();
}
