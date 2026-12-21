using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

internal static class PlanningParts
{
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly FontFeature[] TabularFeatures = [new FontFeature("tnum", 1)];

    private static long s_idCounter;

    internal static string NextId(string prefix)
        => prefix + "-" + Interlocked.Increment(ref s_idCounter).ToString(CultureInfo.InvariantCulture);

    internal static string Cn(string? a, string? b = null, string? c = null, string? d = null)
    {
        bool ha = !string.IsNullOrEmpty(a);
        bool hb = !string.IsNullOrEmpty(b);
        bool hc = !string.IsNullOrEmpty(c);
        bool hd = !string.IsNullOrEmpty(d);
        int count = (ha ? 1 : 0) + (hb ? 1 : 0) + (hc ? 1 : 0) + (hd ? 1 : 0);
        if (count == 0) return "";
        if (count == 1) return ha ? a! : hb ? b! : hc ? c! : d!;
        if (count == 2)
        {
            string first = ha ? a! : hb ? b! : c!;
            string second = hd ? d! : hc ? c! : b!;
            return TailwindMerge.Cn(first, second);
        }
        return TailwindMerge.Cn(a, b, c, d);
    }

    internal static T Style<T>(T node, string slot, string? defaults, string? userClass, AttributeDictionary? rest)
        where T : ElementNode
    {
        node.Attributes["data-slot"] = slot;
        if (rest is { Count: > 0 })
        {
            node.MergeAttributes(rest);
        }
        node.Class = Cn(defaults, node.Class.Text, userClass);
        return node;
    }

    internal static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-3.5 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    internal static UIButton ToolbarButton(
        string? label,
        Action onClick,
        SvgDocument? icon = null,
        bool active = false,
        bool disabled = false,
        string? ariaLabel = null,
        string? slot = null,
        string? extraClass = null)
    {
        var children = new NodeList(2);
        if (icon is not null)
        {
            children.Add(Glyph(icon, "size-3.5 pointer-events-none"));
        }
        if (!string.IsNullOrEmpty(label))
        {
            children.Add(new UIText(label));
        }

        string baseClass = active
            ? "inline-flex h-7 shrink-0 items-center justify-center gap-1.5 rounded-control border border-accent/40 bg-accent-subtle px-2.5 text-xs font-medium text-accent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:cursor-not-allowed whitespace-nowrap"
            : "inline-flex h-7 shrink-0 items-center justify-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:cursor-not-allowed whitespace-nowrap";

        var btn = new UIButton
        {
            Class = Cn(baseClass, extraClass),
            Disabled = disabled,
            OnClick = e =>
            {
                e.StopPropagation();
                onClick();
            },
            Children = children,
        };
        btn.Attributes["type"] = "button";
        if (!string.IsNullOrEmpty(ariaLabel ?? label))
        {
            btn.Attributes["aria-label"] = ariaLabel ?? label!;
            btn.Attributes["title"] = ariaLabel ?? label!;
        }
        if (active)
        {
            btn.Attributes["aria-pressed"] = "true";
        }
        if (!string.IsNullOrEmpty(slot))
        {
            btn.Attributes["data-slot"] = slot;
        }
        return btn;
    }

    internal static Div Announcer(Func<string> message)
    {
        var el = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(message)],
        };
        el.Attributes["data-slot"] = "arc-planning-announcer";
        el.Attributes["role"] = "status";
        el.Attributes["aria-live"] = "polite";
        el.Attributes["aria-atomic"] = "true";
        return el;
    }

    internal static string ColorToHex(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        return string.Create(7, (r, g, b), static (span, rgb) =>
        {
            const string Hex = "0123456789ABCDEF";
            span[0] = '#';
            span[1] = Hex[(rgb.r >> 4) & 0xF];
            span[2] = Hex[rgb.r & 0xF];
            span[3] = Hex[(rgb.g >> 4) & 0xF];
            span[4] = Hex[rgb.g & 0xF];
            span[5] = Hex[(rgb.b >> 4) & 0xF];
            span[6] = Hex[rgb.b & 0xF];
        });
    }

    internal static Color? TryParseHexColor(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        try
        {
            return Color.Parse(value.Trim());
        }
        catch (FormatException)
        {
            return null;
        }
    }

    internal static string EscapeXml(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var sb = new StringBuilder(text.Length + 8);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            switch (ch)
            {
                case '&': sb.Append("&amp;"); break;
                case '<': sb.Append("&lt;"); break;
                case '>': sb.Append("&gt;"); break;
                case '"': sb.Append("&quot;"); break;
                case '\'': sb.Append("&apos;"); break;
                default: sb.Append(ch); break;
            }
        }
        return sb.ToString();
    }

    internal static TextLayout GetText(
        Dictionary<TextCacheKey, TextLayout> cache,
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis = false)
    {
        int widthBucket = (int)MathF.Round(MathF.Max(16f, maxWidth) * 0.25f) * 4;
        var key = new TextCacheKey(text, (int)(fontSize * 10f), weight, tabular, widthBucket, ellipsis);
        if (cache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (cache.Count > 1024)
        {
            cache.Clear();
        }
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = UiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
                Features = tabular ? TabularFeatures : null,
            },
            MaxLines = 1,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, MathF.Max(16f, widthBucket));
        cache[key] = layout;
        return layout;
    }

    internal static string Fmt(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    internal static Color SeriesColor(ArcDesignTokens tokens, int index) => (index & 3) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        _ => tokens.Series4,
    };

    internal static string CssColor(Color c)
    {
        int r = Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        if (c.A >= 0.999f)
        {
            return string.Create(CultureInfo.InvariantCulture, $"rgb({r},{g},{b})");
        }
        return string.Create(CultureInfo.InvariantCulture, $"rgba({r},{g},{b},{c.A:0.###})");
    }

    internal readonly record struct TextCacheKey(
        string Text,
        int FontTenths,
        FontWeight Weight,
        bool Tabular,
        int WidthBucket,
        bool Ellipsis);
}
