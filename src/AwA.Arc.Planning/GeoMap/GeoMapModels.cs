using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Planning;

/// <summary>WGS-84 geographic coordinate in decimal degrees.</summary>
public readonly record struct GeoCoordinate(double Latitude, double Longitude)
{
    public double ClampedLatitude => Math.Clamp(Latitude, GeoMapEngine.MinLatitude, GeoMapEngine.MaxLatitude);
}

/// <summary>Geographic bounding box in decimal degrees.</summary>
public readonly record struct GeoBounds(double MinLat, double MinLon, double MaxLat, double MaxLon)
{
    public bool IsValid => double.IsFinite(MinLat) && double.IsFinite(MinLon) && double.IsFinite(MaxLat) && double.IsFinite(MaxLon)
        && MaxLat >= MinLat && MaxLon >= MinLon;

    public GeoCoordinate Center => new((MinLat + MaxLat) * 0.5, (MinLon + MaxLon) * 0.5);

    public bool Contains(GeoCoordinate c)
        => c.Latitude >= MinLat && c.Latitude <= MaxLat && c.Longitude >= MinLon && c.Longitude <= MaxLon;

    public static GeoBounds FromPoints(IEnumerable<GeoCoordinate> points)
    {
        double minLat = double.PositiveInfinity, minLon = double.PositiveInfinity;
        double maxLat = double.NegativeInfinity, maxLon = double.NegativeInfinity;
        bool any = false;
        foreach (var p in points)
        {
            any = true;
            if (p.Latitude < minLat) minLat = p.Latitude;
            if (p.Latitude > maxLat) maxLat = p.Latitude;
            if (p.Longitude < minLon) minLon = p.Longitude;
            if (p.Longitude > maxLon) maxLon = p.Longitude;
        }
        return any ? new GeoBounds(minLat, minLon, maxLat, maxLon) : default;
    }
}

/// <summary>Toggleable named overlay layer in <see cref="GeoMap"/>.</summary>
public sealed record GeoLayer(string Id, string Name, bool Visible = true, float Opacity = 1f);

/// <summary>Point marker displayed on <see cref="GeoMap"/> (participates in distance clustering).</summary>
public sealed record GeoMarker(
    string Id,
    GeoCoordinate Position,
    string? Label = null,
    Color? Color = null,
    string? LayerId = null,
    float Radius = 6f,
    object? Metadata = null);

/// <summary>Polyline path overlay rendered on <see cref="GeoMap"/>.</summary>
public sealed record GeoPolyline(
    string Id,
    IReadOnlyList<GeoCoordinate> Points,
    Color? StrokeColor = null,
    float StrokeWidth = 2.2f,
    string? LayerId = null,
    string? Label = null,
    object? Metadata = null);

/// <summary>Polygon overlay (outer ring + optional inner hole rings) rendered on <see cref="GeoMap"/>.</summary>
public sealed record GeoPolygon(
    string Id,
    IReadOnlyList<IReadOnlyList<GeoCoordinate>> Rings,
    Color? FillColor = null,
    Color? StrokeColor = null,
    float StrokeWidth = 1.6f,
    string? LayerId = null,
    string? Label = null,
    object? Metadata = null);

/// <summary>Single marker or distance-merged cluster produced by <see cref="GeoMapEngine.ClusterMarkers"/>.</summary>
public sealed record GeoCluster(
    GeoCoordinate Center,
    Point ScreenPoint,
    IReadOnlyList<GeoMarker> Members)
{
    public bool IsCluster => Members.Count > 1;
    public int Count => Members.Count;
}

/// <summary>Identifies a slippy-map XYZ tile coordinate.</summary>
public readonly record struct GeoTileIndex(int Z, int X, int Y);

/// <summary>Pluggable raster tile provider for <see cref="GeoMap"/> (offline graticule fallback when unavailable).</summary>
public interface IGeoTileProvider
{
    string Attribution { get; }
    string? GetTileUrl(int z, int x, int y);
    Task<Bitmap?> LoadTileAsync(int z, int x, int y, CancellationToken cancellationToken)
        => Task.FromResult<Bitmap?>(null);
}

/// <summary>Simple URL-template tile provider (e.g. <c>https://tile.example.com/{z}/{x}/{y}.png</c>).</summary>
public sealed class TemplateGeoTileProvider : IGeoTileProvider
{
    private readonly string _urlTemplate;
    private readonly Func<int, int, int, CancellationToken, Task<Bitmap?>>? _loader;

    public TemplateGeoTileProvider(
        string urlTemplate,
        string attribution = "",
        Func<int, int, int, CancellationToken, Task<Bitmap?>>? loader = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlTemplate);
        _urlTemplate = urlTemplate;
        Attribution = attribution;
        _loader = loader;
    }

    public string Attribution { get; }

    public string? GetTileUrl(int z, int x, int y)
        => _urlTemplate
            .Replace("{z}", z.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{x}", x.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("{y}", y.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);

    public Task<Bitmap?> LoadTileAsync(int z, int x, int y, CancellationToken cancellationToken)
        => _loader is not null ? _loader(z, x, y, cancellationToken) : Task.FromResult<Bitmap?>(null);
}

/// <summary>Parsed GeoJSON geometry kind.</summary>
public enum GeoJsonGeometryType
{
    Point,
    LineString,
    Polygon,
    MultiPoint,
    MultiLineString,
    MultiPolygon,
}

/// <summary>AOT-safe parsed GeoJSON feature containing geometry plus raw property map (zero reflection).</summary>
public sealed record GeoJsonFeature(
    string? Id,
    GeoJsonGeometryType GeometryType,
    IReadOnlyList<GeoCoordinate> Points,
    IReadOnlyList<IReadOnlyList<GeoCoordinate>> Lines,
    IReadOnlyList<IReadOnlyList<IReadOnlyList<GeoCoordinate>>> Polygons,
    IReadOnlyDictionary<string, string?> Properties);

/// <summary>Result of parsing any GeoJSON document (<c>Point</c>, <c>LineString</c>, <c>Polygon</c>, <c>Feature</c>, <c>FeatureCollection</c>).</summary>
public sealed record GeoJsonDocument(
    IReadOnlyList<GeoJsonFeature> Features,
    IReadOnlyList<GeoMarker> Markers,
    IReadOnlyList<GeoPolyline> Polylines,
    IReadOnlyList<GeoPolygon> Polygons);
