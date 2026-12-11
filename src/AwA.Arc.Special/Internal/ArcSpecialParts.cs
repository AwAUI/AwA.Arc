using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Threading;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>Registers the bundled <c>AwA.Arc.Special</c> Tailwind stylesheet.</summary>
public static class ArcSpecialControls
{
    public static void Register() => ArcSpecialTailwind.Register();
}

internal static class ArcSpecialParts
{
    private static long s_idCounter;
    private static readonly ConcurrentDictionary<uint, string> s_cssColorCache = new();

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

    internal static AwAUI.UI.Svg Glyph(SvgDocument doc, string? className = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className ?? "" };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    internal static Color WithAlpha(Color c, float alpha)
        => new(c.R, c.G, c.B, Math.Clamp(alpha, 0f, 1f));

    internal static Color LerpColor(Color a, Color b, float t)
    {
        float u = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }

    internal static Color SeriesColor(ArcDesignTokens tokens, int index, Color? explicitColor = null)
    {
        if (explicitColor.HasValue) return explicitColor.Value;
        return ((((index % 6) + 6) % 6)) switch
        {
            0 => tokens.Series1,
            1 => tokens.Series2,
            2 => tokens.Series3,
            3 => tokens.Series4,
            4 => tokens.Accent,
            _ => tokens.Success,
        };
    }

    internal static string CssColor(Color c, float? alphaOverride = null)
    {
        float aVal = alphaOverride.HasValue ? Math.Clamp(alphaOverride.Value, 0f, 1f) : Math.Clamp(c.A, 0f, 1f);
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(aVal * 255f), 0, 255);
        uint key = (r << 24) | (g << 16) | (b << 8) | a;
        if (s_cssColorCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        string css = a == 255
            ? FormattableString.Invariant($"rgb({r},{g},{b})")
            : FormattableString.Invariant($"rgba({r},{g},{b},{aVal:0.###})");
        if (s_cssColorCache.Count > 512)
        {
            s_cssColorCache.Clear();
        }
        s_cssColorCache[key] = css;
        return css;
    }

    internal static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec)
    {
        double dx = value - target;
        if (Math.Abs(dx) < 0.002 && Math.Abs(velocity) < 0.01)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return Math.Abs(nextDx) >= 0.002 || Math.Abs(nextV) >= 0.01;
    }

    internal static VectorPath BuildArcPath(float cx, float cy, float radius, double startAngleRad, double sweepAngleRad, int segments = 48)
    {
        int steps = Math.Max(4, (int)Math.Ceiling(Math.Abs(sweepAngleRad) / (Math.PI * 2.0) * segments));
        var pb = new PathBuilder();
        for (int i = 0; i <= steps; i++)
        {
            double a = startAngleRad + sweepAngleRad * (i / (double)steps);
            float x = cx + (float)Math.Cos(a) * radius;
            float y = cy + (float)Math.Sin(a) * radius;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    internal static void DrawCircle(DrawingContext dc, float cx, float cy, float radius, Color fill)
    {
        if (radius <= 0.1f) return;
        dc.FillRoundRect(new RoundRect(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), radius), fill);
    }

    internal static void DrawCircle(DrawingContext dc, float cx, float cy, float radius, Paint paint)
    {
        if (radius <= 0.1f) return;
        dc.FillRoundRect(new RoundRect(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), radius), paint);
    }

    internal static void StrokeCircle(DrawingContext dc, float cx, float cy, float radius, Color color, Stroke stroke)
    {
        if (radius <= 0.1f) return;
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), radius), color, stroke);
    }

    internal static string FormatDuration(TimeSpan duration)
    {
        int totalSec = Math.Max(0, (int)Math.Floor(duration.TotalSeconds));
        int min = totalSec / 60;
        int sec = totalSec % 60;
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", min, sec);
    }
}
