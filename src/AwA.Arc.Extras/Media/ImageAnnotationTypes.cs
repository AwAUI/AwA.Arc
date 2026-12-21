using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwAUI;

namespace AwA.Arc;

/// <summary>Geometric primitive kind for an <see cref="ImageAnnotation"/>.</summary>
public enum AnnotationShapeKind
{
    Rectangle,
    Polygon,
    Point,
}

/// <summary>Active drawing tool inside <see cref="ImageAnnotator"/> and <see cref="ImageAnnotationLayer"/>.</summary>
public enum AnnotationTool
{
    Select,
    Rectangle,
    Polygon,
    Point,
}

/// <summary>2D vertex coordinate in page DIPs for an annotation shape.</summary>
public readonly record struct AnnotationPoint(float X, float Y);

/// <summary>
/// Portable, NativeAOT-serializable annotation record representing a rectangle, polygon, or point region.
/// </summary>
public sealed record ImageAnnotation(
    string Id,
    int Number,
    AnnotationShapeKind Kind,
    IReadOnlyList<AnnotationPoint> Points,
    string Label = "",
    string Category = "Region",
    string ColorHex = "#2F6BFF",
    int PageIndex = 0,
    string? Notes = null,
    double? Confidence = null,
    string? OcrText = null)
{
    /// <summary>Computes the axis-aligned bounding box of this annotation in page DIPs.</summary>
    public Rect Bounds()
    {
        if (Points is null || Points.Count == 0) return Rect.Empty;
        float minX = Points[0].X;
        float minY = Points[0].Y;
        float maxX = minX;
        float maxY = minY;
        for (int i = 1; i < Points.Count; i++)
        {
            var p = Points[i];
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
        }
        if (Kind == AnnotationShapeKind.Point)
        {
            return new Rect(minX - 10f, minY - 10f, 20f, 20f);
        }
        return new Rect(minX, minY, MathF.Max(1f, maxX - minX), MathF.Max(1f, maxY - minY));
    }

    /// <summary>Anchor position for the auto-numbering badge.</summary>
    public AnnotationPoint BadgeAnchor()
    {
        if (Points is null || Points.Count == 0) return new AnnotationPoint(0f, 0f);
        var b = Bounds();
        return Kind == AnnotationShapeKind.Point
            ? Points[0]
            : new AnnotationPoint(b.Left, b.Top);
    }
}

/// <summary>Root document envelope serialized by <see cref="ImageAnnotationJsonContext"/>.</summary>
public sealed record ImageAnnotationDocument(
    int Version,
    string? ImageId,
    IReadOnlyList<ImageAnnotation> Annotations);

/// <summary>Source-generated, NativeAOT-safe JSON context for <see cref="ImageAnnotationDocument"/>.</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ImageAnnotationDocument))]
[JsonSerializable(typeof(ImageAnnotation))]
[JsonSerializable(typeof(List<ImageAnnotation>))]
[JsonSerializable(typeof(AnnotationPoint))]
[JsonSerializable(typeof(List<AnnotationPoint>))]
[JsonSerializable(typeof(AnnotationShapeKind))]
public partial class ImageAnnotationJsonContext : JsonSerializerContext
{
}

/// <summary>AOT-safe JSON serializer helpers for <see cref="ImageAnnotationDocument"/>.</summary>
public static class ImageAnnotationSerializer
{
    public static string ToJson(ImageAnnotationDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return JsonSerializer.Serialize(document, ImageAnnotationJsonContext.Default.ImageAnnotationDocument);
    }

    public static string ToJson(IReadOnlyList<ImageAnnotation> annotations, string? imageId = null)
    {
        ArgumentNullException.ThrowIfNull(annotations);
        var doc = new ImageAnnotationDocument(1, imageId, annotations);
        return ToJson(doc);
    }

    public static ImageAnnotationDocument FromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        return JsonSerializer.Deserialize(json, ImageAnnotationJsonContext.Default.ImageAnnotationDocument)
            ?? new ImageAnnotationDocument(1, null, Array.Empty<ImageAnnotation>());
    }
}
