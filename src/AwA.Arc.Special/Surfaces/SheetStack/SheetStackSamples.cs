using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Built-in procedural vector artwork kinds for <see cref="SheetStackSampleAvatar"/>.</summary>
public enum SheetStackAvatarKind
{
    Initials,
    Ridge,
    Stripes,
    SunsetSea,
    Circles,
}

/// <summary>A sample avatar choice for the <see cref="SheetStack"/> demos: initials on a color, or a code-drawn picture.</summary>
/// <param name="Id">Stable id of the choice.</param>
/// <param name="Name">Accessible name of the choice ("Ridge", "Initials, blue").</param>
/// <param name="Kind">Whether this choice renders initials or one of the four vector illustrations.</param>
/// <param name="Background">Fill behind the initials (and behind a picture).</param>
/// <param name="Foreground">Color of the initials.</param>
public sealed record SheetStackSampleAvatar(
    string Id,
    string Name,
    SheetStackAvatarKind Kind,
    Color Background,
    Color Foreground);

/// <summary>
/// Invented sample data for the <see cref="SheetStack"/> demos: the account settings of a fictional notes app,
/// a person with initials avatars and four code-drawn vector pictures (no photos), and the status sentences
/// the preview announces.
/// </summary>
public static class SheetStackSamples
{
    /// <summary>The person's name.</summary>
    public const string Name = "Mira Rautio";

    /// <summary>The person's role.</summary>
    public const string Role = "Field researcher";

    /// <summary>The person's team.</summary>
    public const string Team = "Atlas crew";

    /// <summary>What the preview announces when it loads.</summary>
    public const string Intro =
        "Three levels deep: account, then profile, then avatar. Each level slides back the way it came.";

    /// <summary>Announced after the profile was saved.</summary>
    public const string Saved = "Saved. Your name card reflects it.";

    /// <summary>Announced after the avatar was cleared.</summary>
    public const string Cleared = "Back to plain initials.";

    /// <summary>Announced after a reset.</summary>
    public const string ResetDone = "Demo restored to its first state.";

    /// <summary>The announcement for a settings switch: its name and state, "Spell check: off".</summary>
    public static string Toggled(string what, bool on) => $"{what}: {(on ? "on" : "off")}";

    /// <summary>The first letters of the first two words, upper case ("MR").</summary>
    public static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string first = char.ToUpperInvariant(parts[0][0]).ToString();
        return parts.Length > 1 ? first + char.ToUpperInvariant(parts[1][0]) : first;
    }

    /// <summary>The six avatar choices of the preview, in grid order.</summary>
    public static IReadOnlyList<SheetStackSampleAvatar> Avatars { get; } =
    [
        new("initials-blue", "Initials, blue", SheetStackAvatarKind.Initials, Color.FromRgb(0x1F, 0x7D, 0xCF), Color.White),
        new("initials-green", "Initials, green", SheetStackAvatarKind.Initials, Color.FromRgb(0x00, 0x8C, 0x75), Color.White),
        new("ridge", "Ridge", SheetStackAvatarKind.Ridge, Color.FromRgb(0x6D, 0x8F, 0xC7), Color.White),
        new("stripes", "Stripes", SheetStackAvatarKind.Stripes, Color.FromRgb(0xE8, 0x6A, 0x3A), Color.White),
        new("sunset-sea", "Sunset sea", SheetStackAvatarKind.SunsetSea, Color.FromRgb(0xF4, 0x84, 0x5F), Color.White),
        new("circles", "Circles", SheetStackAvatarKind.Circles, Color.FromRgb(0xF1, 0xED, 0xE4), Color.White),
    ];

    /// <summary>The choice the preview starts with.</summary>
    public static SheetStackSampleAvatar DefaultAvatar => Avatars[2];

    /// <summary>Finds a sample avatar by id, or null.</summary>
    public static SheetStackSampleAvatar? FindAvatar(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < Avatars.Count; i++)
        {
            if (string.Equals(Avatars[i].Id, id, StringComparison.Ordinal))
            {
                return Avatars[i];
            }
        }
        return null;
    }

    /// <summary>Builds a circular avatar node at <paramref name="size"/> px (vector DrawingSurface or monogram initials).</summary>
    public static Node BuildAvatarNode(SheetStackSampleAvatar? choice, string name, double size, ArcDesignTokens? tokens = null)
    {
        var tok = tokens ?? ArcThemeManager.PeekTokens();
        if (choice is not null && choice.Kind != SheetStackAvatarKind.Initials)
        {
            var captured = choice;
            var surface = new DrawingSurface(ctx =>
            {
                var bounds = new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height);
                PaintAvatarArtwork(ctx.DrawingContext, bounds, captured);
            })
            {
                Width = (float)size,
                Height = (float)size,
                AlwaysRepaint = false,
                Class = "block shrink-0",
                Style = FormattableString.Invariant($"width: {size:0.##}px; height: {size:0.##}px; border-radius: 9999px; overflow: hidden;"),
            };
            surface.Attributes["aria-hidden"] = "true";
            return surface;
        }

        Color bg = choice is null ? tok.SurfaceMuted : choice.Background;
        Color fg = choice is null ? tok.TextSecondary : choice.Foreground;
        double fontSize = Math.Round(size * 0.36);
        string borderCss = choice is null ? $"border: 1px solid {ArcSpecialParts.CssColor(tok.Border)};" : "border: 0;";

        var frame = new Div
        {
            Class = "flex shrink-0 items-center justify-center select-none overflow-hidden",
            Style = FormattableString.Invariant(
                $"width: {size:0.##}px; height: {size:0.##}px; border-radius: 9999px; background: {ArcSpecialParts.CssColor(bg)}; color: {ArcSpecialParts.CssColor(fg)}; {borderCss}"),
            Children =
            [
                new UIText(Initials(name))
                {
                    Style = FormattableString.Invariant(
                        $"font-size: {fontSize:0.##}px; font-weight: 500; line-height: 1; color: {ArcSpecialParts.CssColor(fg)};"),
                },
            ],
        };
        frame.Attributes["aria-hidden"] = "true";
        return frame;
    }

    /// <summary>Paints one of the four official 120×120 code-drawn avatar artworks clipped to a circle.</summary>
    internal static void PaintAvatarArtwork(DrawingContext dc, Rect bounds, SheetStackSampleAvatar choice)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f) return;

        float sx = bounds.Width / 120f;
        float sy = bounds.Height / 120f;
        float radius = MathF.Min(bounds.Width, bounds.Height) * 0.5f;

        dc.Save();
        dc.ClipRoundRect(new RoundRect(bounds, radius));
        dc.FillRect(bounds, choice.Background);

        switch (choice.Kind)
        {
            case SheetStackAvatarKind.Ridge:
                PaintRidge(dc, bounds.X, bounds.Y, sx, sy);
                break;
            case SheetStackAvatarKind.Stripes:
                PaintStripes(dc, bounds.X, bounds.Y, sx, sy);
                break;
            case SheetStackAvatarKind.SunsetSea:
                PaintSunsetSea(dc, bounds.X, bounds.Y, sx, sy);
                break;
            case SheetStackAvatarKind.Circles:
                PaintCircles(dc, bounds.X, bounds.Y, sx, sy);
                break;
        }

        dc.Restore();
    }

    private static void PaintRidge(DrawingContext dc, float ox, float oy, float sx, float sy)
    {
        var sky = new Paint(new LinearGradientBrush(
            new Point(ox, oy),
            new Point(ox, oy + 120f * sy),
            new GradientStop[]
            {
                new(0f, Color.FromRgb(0x6D, 0x8F, 0xC7)),
                new(1f, Color.FromRgb(0xF3, 0xC9, 0xA1)),
            }));
        dc.FillRect(new Rect(ox, oy, 120f * sx, 120f * sy), sky);

        dc.FillPath(
            BuildPolygon(ox, oy, sx, sy, (0, 86), (30, 52), (52, 70), (80, 38), (120, 78), (120, 120), (0, 120)),
            Color.FromRgb(0x7A, 0x86, 0xA8));

        dc.FillPath(
            BuildPolygon(ox, oy, sx, sy, (0, 100), (24, 80), (46, 94), (70, 66), (96, 92), (120, 84), (120, 120), (0, 120)),
            Color.FromRgb(0x33, 0x42, 0x5C));
    }

    private static void PaintStripes(DrawingContext dc, float ox, float oy, float sx, float sy)
    {
        // Official: diagonal bands in #E86A3A and #2B59C3, 8 units wide along 45 deg (period 11.31 along diagonal -> 16 along axes).
        var orange = Color.FromRgb(0xE8, 0x6A, 0x3A);
        var cobalt = Color.FromRgb(0x2B, 0x59, 0xC3);
        dc.FillRect(new Rect(ox, oy, 120f * sx, 120f * sy), cobalt);

        // Diagonal stripe lines satisfy x + y in [k*period, k*period + halfPeriod], where period = 11.3137 * sqrt(2) = 16.
        const float halfBand = 11.3137f;
        const float period = halfBand * 2f;
        for (float c = -period; c <= 240f + period; c += period)
        {
            float c0 = c;
            float c1 = c + halfBand;
            var pb = new PathBuilder();
            pb.MoveTo(ox + c0 * sx, oy);
            pb.LineTo(ox + c1 * sx, oy);
            pb.LineTo(ox, oy + c1 * sy);
            pb.LineTo(ox, oy + c0 * sy);
            pb.Close();
            dc.FillPath(pb.ToPath(), orange);
        }
    }

    private static void PaintSunsetSea(DrawingContext dc, float ox, float oy, float sx, float sy)
    {
        var sky = new Paint(new LinearGradientBrush(
            new Point(ox, oy),
            new Point(ox, oy + 66f * sy),
            new GradientStop[]
            {
                new(0f, Color.FromRgb(0xF7, 0xB2, 0x67)),
                new(1f, Color.FromRgb(0xE0, 0x6C, 0x6C)),
            }));
        dc.FillRect(new Rect(ox, oy, 120f * sx, 66f * sy), sky);

        dc.FillEllipse(new Rect(ox + 40f * sx, oy + 34f * sy, 40f * sx, 40f * sy), Color.FromRgb(0xFF, 0xE2, 0x9A));

        var sea = new Paint(new LinearGradientBrush(
            new Point(ox, oy + 64f * sy),
            new Point(ox, oy + 120f * sy),
            new GradientStop[]
            {
                new(0f, Color.FromRgb(0x2E, 0x4A, 0x62)),
                new(1f, Color.FromRgb(0x1C, 0x2D, 0x40)),
            }));
        dc.FillRect(new Rect(ox, oy + 64f * sy, 120f * sx, 56f * sy), sea);

        var swellColor = Color.FromRgba(0x8F, 0xB0, 0xC8, 0xB0);
        var stroke = new Stroke(2.5f * MathF.Min(sx, sy), StrokeCap.Round, StrokeJoin.Round);
        for (int i = 0; i < 4; i++)
        {
            float y = 76f + i * 11f;
            dc.DrawLine(
                new Point(ox + (14f + i * 6f) * sx, oy + y * sy),
                new Point(ox + (106f - i * 9f) * sx, oy + y * sy),
                swellColor,
                stroke);
        }
    }

    private static void PaintCircles(DrawingContext dc, float ox, float oy, float sx, float sy)
    {
        dc.FillRect(new Rect(ox, oy, 120f * sx, 120f * sy), Color.FromRgb(0xF1, 0xED, 0xE4));
        dc.FillEllipse(new Rect(ox + 14f * sx, oy + 22f * sy, 58f * sx, 58f * sy), Color.FromRgba(0x3A, 0x7B, 0xD5, 0xCC));
        dc.FillEllipse(new Rect(ox + 48f * sx, oy + 22f * sy, 58f * sx, 58f * sy), Color.FromRgba(0x9B, 0x4D, 0xCA, 0xCC));
        dc.FillEllipse(new Rect(ox + 31f * sx, oy + 50f * sy, 58f * sx, 58f * sy), Color.FromRgba(0xE5, 0x8F, 0x00, 0xCC));
    }

    private static VectorPath BuildPolygon(float ox, float oy, float sx, float sy, params (float X, float Y)[] pts)
    {
        var pb = new PathBuilder();
        pb.MoveTo(ox + pts[0].X * sx, oy + pts[0].Y * sy);
        for (int i = 1; i < pts.Length; i++)
        {
            pb.LineTo(ox + pts[i].X * sx, oy + pts[i].Y * sy);
        }
        pb.Close();
        return pb.ToPath();
    }
}
