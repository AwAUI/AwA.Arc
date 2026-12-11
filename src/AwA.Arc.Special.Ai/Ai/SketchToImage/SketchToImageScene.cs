using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// What a <see cref="SketchToImage"/> draws and the picture it resolves into, on a 600 × 400 canvas (1:1 port of
/// official <c>TKCode.Arc.SketchToImageScene</c>): the pencil <see cref="Lines"/> drawn in order, the
/// <see cref="Regions"/> a brush paints back to front, the point the warm light comes from, and the finished picture.
/// Trace the lines and regions from your picture so the sketch matches it.
/// </summary>
public sealed class SketchToImageScene
{
    /// <summary>The width of the canvas the paths are drawn on.</summary>
    public const double CanvasWidth = 600.0;

    /// <summary>The height of the canvas the paths are drawn on.</summary>
    public const double CanvasHeight = 400.0;

    /// <summary>Describes the picture; it names the canvas for assistive technology.</summary>
    public string Alt { get; init; } = string.Empty;

    /// <summary>The pencil strokes as SVG path data, drawn in this order. Each should be one open or closed figure.</summary>
    public IReadOnlyList<string> Lines { get; init; } = [];

    /// <summary>The regions the brush blocks in, back to front.</summary>
    public IReadOnlyList<SketchToImageRegion> Regions { get; init; } = [];

    /// <summary>Where the warm light of the refining pass comes from, on the canvas; null puts it at the upper right.</summary>
    public Point? Light { get; init; }

    /// <summary>
    /// The finished picture, stretched (uniform-to-fill) to cover the canvas. Null paints the regions'
    /// <see cref="SketchToImageShape.Finish"/> brushes instead.
    /// </summary>
    public Bitmap? Image { get; init; }
}

/// <summary>One region of a <see cref="SketchToImageScene"/>: shapes the brush sweeps in together through one rectangle.</summary>
public sealed class SketchToImageRegion
{
    /// <summary>The shapes, drawn in order.</summary>
    public IReadOnlyList<SketchToImageShape> Shapes { get; init; } = [];

    /// <summary>The rectangle the round brush sweeps back and forth through, on the canvas. Cover every visible part of the shapes.</summary>
    public Rect Brush { get; init; }

    /// <summary>The color of the brush tip; null uses the first shape's flat color.</summary>
    public Color? Tip { get; init; }
}

/// <summary>One shape of a <see cref="SketchToImageRegion"/>.</summary>
public sealed class SketchToImageShape
{
    /// <summary>Creates an empty shape.</summary>
    public SketchToImageShape()
    {
    }

    /// <summary>Creates a shape from its path, its flat color and its finished brush.</summary>
    public SketchToImageShape(string data, Color? fill, Brush? finish = null)
    {
        Data = data;
        Fill = fill;
        Finish = finish;
    }

    /// <summary>Creates a shape from its path, its flat color and a bounds-relative finished brush factory.</summary>
    public SketchToImageShape(string data, Color? fill, Func<Rect, Brush> finishFactory)
    {
        Data = data;
        Fill = fill;
        FinishFactory = finishFactory;
    }

    /// <summary>The outline as SVG path data on the 600 × 400 canvas.</summary>
    public string Data { get; init; } = string.Empty;

    /// <summary>The flat color the brush blocks in; null leaves the shape out of the blocking (a detail of the finished picture only).</summary>
    public Color? Fill { get; init; }

    /// <summary>How the shape looks in the finished picture when the scene has no <see cref="SketchToImageScene.Image"/>; null uses <see cref="FinishFactory"/> or <see cref="Fill"/>.</summary>
    public Brush? Finish { get; init; }

    /// <summary>Optional bounds-relative brush factory evaluated once during <see cref="SketchToImagePrepared.From"/>.</summary>
    public Func<Rect, Brush>? FinishFactory { get; init; }
}

/// <summary>Helper factories for constructing shape-relative finished brushes in <see cref="SketchToImageScene"/> definitions.</summary>
public static class SketchToImageBrushes
{
    /// <summary>Converts a 0xAARRGGBB packed color into an AwAUI <see cref="Color"/>.</summary>
    public static Color FromArgb(uint argb) => Color.FromRgba(
        (byte)((argb >> 16) & 0xFF),
        (byte)((argb >> 8) & 0xFF),
        (byte)(argb & 0xFF),
        (byte)((argb >> 24) & 0xFF));

    /// <summary>Converts a 0xRRGGBB packed color into an opaque AwAUI <see cref="Color"/>.</summary>
    public static Color FromRgb(uint rgb) => Color.FromRgb(
        (byte)((rgb >> 16) & 0xFF),
        (byte)((rgb >> 8) & 0xFF),
        (byte)(rgb & 0xFF));

    /// <summary>Creates a solid-color brush from a 0xAARRGGBB value.</summary>
    public static Brush Solid(uint argb) => new SolidColorBrush(FromArgb(argb));

    /// <summary>Creates a vertical top-to-bottom gradient relative to each shape's bounding box.</summary>
    public static Func<Rect, Brush> Vertical(params (float Offset, uint Argb)[] stops)
    {
        var converted = new GradientStop[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            converted[i] = new GradientStop(stops[i].Offset, FromArgb(stops[i].Argb));
        }
        return bounds => new LinearGradientBrush(
            new Point(bounds.Left + bounds.Width * 0.5f, bounds.Top),
            new Point(bounds.Left + bounds.Width * 0.5f, bounds.Bottom),
            converted);
    }

    /// <summary>Creates a horizontal left-to-right gradient relative to each shape's bounding box.</summary>
    public static Func<Rect, Brush> Horizontal(params (float Offset, uint Argb)[] stops)
    {
        var converted = new GradientStop[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            converted[i] = new GradientStop(stops[i].Offset, FromArgb(stops[i].Argb));
        }
        return bounds => new LinearGradientBrush(
            new Point(bounds.Left, bounds.Top + bounds.Height * 0.5f),
            new Point(bounds.Right, bounds.Top + bounds.Height * 0.5f),
            converted);
    }

    /// <summary>Creates a centered radial gradient relative to each shape's bounding box (radius = 0.5 of max dimension).</summary>
    public static Func<Rect, Brush> Radial(uint innerArgb, uint outerArgb)
    {
        GradientStop[] stops =
        [
            new GradientStop(0f, FromArgb(innerArgb)),
            new GradientStop(1f, FromArgb(outerArgb)),
        ];
        return bounds => new RadialGradientBrush(
            bounds.Center,
            MathF.Max(1f, MathF.Max(bounds.Width, bounds.Height) * 0.5f),
            stops);
    }
}
