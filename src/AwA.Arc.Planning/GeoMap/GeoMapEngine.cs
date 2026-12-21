using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using AwAUI;

namespace AwA.Arc.Planning;

/// <summary>
/// Pure Web Mercator (EPSG:3857) projection, FitBounds, distance-based marker clustering,
/// vector hit-testing, and tile-index math for <see cref="GeoMap"/>.
/// </summary>
public static class GeoMapEngine
{
    public const double TileSize = 256.0;
    public const double MinLatitude = -85.0511287798066;
    public const double MaxLatitude = 85.0511287798066;

    /// <summary>Total world pixel width/height at <paramref name="zoom"/>.</summary>
    public static double WorldSize(double zoom) => TileSize * Math.Pow(2.0, Math.Clamp(zoom, 0.0, 22.0));

    /// <summary>Projects WGS-84 lat/lon to Web Mercator world pixels at <paramref name="zoom"/>.</summary>
    public static (double X, double Y) Project(GeoCoordinate coord, double zoom)
    {
        double lat = Math.Clamp(coord.Latitude, MinLatitude, MaxLatitude);
        double lon = coord.Longitude;
        double ws = WorldSize(zoom);
        double x = (lon + 180.0) / 360.0 * ws;
        double sinLat = Math.Sin(lat * Math.PI / 180.0);
        double y = (0.5 - Math.Log((1.0 + sinLat) / (1.0 - sinLat)) / (4.0 * Math.PI)) * ws;
        return (x, y);
    }

    /// <summary>Inverse-projects Web Mercator world pixels back to WGS-84 lat/lon at <paramref name="zoom"/>.</summary>
    public static GeoCoordinate Unproject(double worldX, double worldY, double zoom)
    {
        double ws = WorldSize(zoom);
        double lon = worldX / ws * 360.0 - 180.0;
        double n = Math.PI - 2.0 * Math.PI * worldY / ws;
        double lat = 180.0 / Math.PI * Math.Atan(0.5 * (Math.Exp(n) - Math.Exp(-n)));
        return new GeoCoordinate(Math.Clamp(lat, MinLatitude, MaxLatitude), NormalizeLongitude(lon));
    }

    public static double NormalizeLongitude(double lon)
    {
        double wrapped = (lon + 180.0) % 360.0;
        if (wrapped < 0) wrapped += 360.0;
        return wrapped - 180.0;
    }

    public static Point LatLonToScreen(GeoCoordinate coord, GeoCoordinate center, double zoom, double width, double height)
    {
        var (cx, cy) = Project(center, zoom);
        var (px, py) = Project(coord, zoom);
        return new Point((float)(px - cx + width * 0.5), (float)(py - cy + height * 0.5));
    }

    public static GeoCoordinate ScreenToLatLon(Point screen, GeoCoordinate center, double zoom, double width, double height)
    {
        var (cx, cy) = Project(center, zoom);
        return Unproject(cx + screen.X - width * 0.5, cy + screen.Y - height * 0.5, zoom);
    }

    /// <summary>Computes the center and optimal zoom level so <paramref name="bounds"/> fits inside the viewport.</summary>
    public static (GeoCoordinate Center, double Zoom) FitBounds(
        GeoBounds bounds,
        double viewportWidth,
        double viewportHeight,
        double paddingPx = 32.0,
        double minZoom = 1.0,
        double maxZoom = 18.0)
    {
        if (!bounds.IsValid || viewportWidth <= 0 || viewportHeight <= 0)
        {
            return (new GeoCoordinate(0, 0), Math.Clamp(2.0, minZoom, maxZoom));
        }
        var nw = new GeoCoordinate(bounds.MaxLat, bounds.MinLon);
        var se = new GeoCoordinate(bounds.MinLat, bounds.MaxLon);
        var (x1, y1) = Project(nw, 0);
        var (x2, y2) = Project(se, 0);
        double dx = Math.Max(1e-6, Math.Abs(x2 - x1));
        double dy = Math.Max(1e-6, Math.Abs(y2 - y1));

        double availW = Math.Max(16.0, viewportWidth - paddingPx * 2.0);
        double availH = Math.Max(16.0, viewportHeight - paddingPx * 2.0);

        double zoomX = Math.Log2(availW / dx);
        double zoomY = Math.Log2(availH / dy);
        double zoom = Math.Clamp(Math.Min(zoomX, zoomY), minZoom, maxZoom);
        var center = Unproject((x1 + x2) * 0.5, (y1 + y2) * 0.5, 0);
        return (center, zoom);
    }

    /// <summary>Returns XYZ slippy tile indices intersecting the current viewport.</summary>
    public static List<GeoTileIndex> GetVisibleTiles(GeoCoordinate center, double zoom, double width, double height)
    {
        int z = Math.Clamp((int)Math.Floor(zoom), 0, 19);
        int maxTile = 1 << z;
        var (cx, cy) = Project(center, z);
        double scale = Math.Pow(2.0, zoom - z);
        double halfW = width * 0.5 / scale;
        double halfH = height * 0.5 / scale;

        int x0 = (int)Math.Floor((cx - halfW) / TileSize);
        int x1 = (int)Math.Floor((cx + halfW) / TileSize);
        int y0 = Math.Clamp((int)Math.Floor((cy - halfH) / TileSize), 0, maxTile - 1);
        int y1 = Math.Clamp((int)Math.Floor((cy + halfH) / TileSize), 0, maxTile - 1);

        var tiles = new List<GeoTileIndex>(Math.Max(1, (x1 - x0 + 1) * (y1 - y0 + 1)));
        for (int ty = y0; ty <= y1; ty++)
        {
            for (int tx = x0; tx <= x1; tx++)
            {
                int wx = ((tx % maxTile) + maxTile) % maxTile;
                tiles.Add(new GeoTileIndex(z, wx, ty));
            }
        }
        return tiles;
    }

    /// <summary>Groups markers whose projected screen positions lie within <paramref name="clusterRadiusPx"/> pixels.</summary>
    public static List<GeoCluster> ClusterMarkers(
        IReadOnlyList<GeoMarker> markers,
        GeoCoordinate center,
        double zoom,
        double width,
        double height,
        double clusterRadiusPx = 42.0)
    {
        if (markers.Count == 0) return [];
        double r2 = clusterRadiusPx > 0 ? clusterRadiusPx * clusterRadiusPx : 0;

        var clusters = new List<(double SumLat, double SumLon, double SumX, double SumY, List<GeoMarker> Members)>();
        for (int i = 0; i < markers.Count; i++)
        {
            var m = markers[i];
            var sp = LatLonToScreen(m.Position, center, zoom, width, height);
            int targetIdx = -1;
            if (r2 > 0)
            {
                double bestD2 = r2;
                for (int c = 0; c < clusters.Count; c++)
                {
                    var cl = clusters[c];
                    double cx = cl.SumX / cl.Members.Count;
                    double cy = cl.SumY / cl.Members.Count;
                    double dx = sp.X - cx;
                    double dy = sp.Y - cy;
                    double d2 = dx * dx + dy * dy;
                    if (d2 <= bestD2)
                    {
                        bestD2 = d2;
                        targetIdx = c;
                    }
                }
            }
            if (targetIdx >= 0)
            {
                var cl = clusters[targetIdx];
                cl.Members.Add(m);
                clusters[targetIdx] = (cl.SumLat + m.Position.Latitude, cl.SumLon + m.Position.Longitude, cl.SumX + sp.X, cl.SumY + sp.Y, cl.Members);
            }
            else
            {
                clusters.Add((m.Position.Latitude, m.Position.Longitude, sp.X, sp.Y, [m]));
            }
        }

        var result = new List<GeoCluster>(clusters.Count);
        for (int i = 0; i < clusters.Count; i++)
        {
            var cl = clusters[i];
            int n = cl.Members.Count;
            result.Add(new GeoCluster(
                new GeoCoordinate(cl.SumLat / n, cl.SumLon / n),
                new Point((float)(cl.SumX / n), (float)(cl.SumY / n)),
                cl.Members));
        }
        return result;
    }

    /// <summary>Ray-casting point-in-polygon check in screen coordinates.</summary>
    public static bool PointInRing(Point pt, IReadOnlyList<Point> ring)
    {
        if (ring.Count < 3) return false;
        bool inside = false;
        for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
        {
            var a = ring[i];
            var b = ring[j];
            bool intersect = ((a.Y > pt.Y) != (b.Y > pt.Y))
                && (pt.X < (b.X - a.X) * (pt.Y - a.Y) / ((b.Y - a.Y) == 0 ? 1e-6f : (b.Y - a.Y)) + a.X);
            if (intersect) inside = !inside;
        }
        return inside;
    }

    /// <summary>Minimum distance in pixels from point <paramref name="pt"/> to polyline segment.</summary>
    public static float DistanceToSegment(Point pt, Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        float len2 = dx * dx + dy * dy;
        if (len2 < 1e-5f) return MathF.Sqrt((pt.X - a.X) * (pt.X - a.X) + (pt.Y - a.Y) * (pt.Y - a.Y));
        float t = Math.Clamp(((pt.X - a.X) * dx + (pt.Y - a.Y) * dy) / len2, 0f, 1f);
        float px = a.X + t * dx;
        float py = a.Y + t * dy;
        return MathF.Sqrt((pt.X - px) * (pt.X - px) + (pt.Y - py) * (pt.Y - py));
    }
}

/// <summary>
/// 100% NativeAOT-safe GeoJSON parser and writer using <see cref="JsonDocument"/> and <see cref="Utf8JsonWriter"/>
/// (zero reflection). Supports <c>Point</c>, <c>LineString</c>, <c>Polygon</c>, <c>Multi*</c>,
/// <c>Feature</c>, and <c>FeatureCollection</c>.
/// </summary>
public static class GeoJsonParser
{
    public static GeoJsonDocument Parse(string json, string? layerId = null)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new GeoJsonDocument([], [], [], []);
        }
        using var doc = JsonDocument.Parse(json);
        var features = new List<GeoJsonFeature>();
        var markers = new List<GeoMarker>();
        var polylines = new List<GeoPolyline>();
        var polygons = new List<GeoPolygon>();
        int autoId = 1;

        void EmitGeometry(JsonElement geom, string? id, Dictionary<string, string?> props)
        {
            if (geom.ValueKind != JsonValueKind.Object || !geom.TryGetProperty("type", out var tEl) || !geom.TryGetProperty("coordinates", out var cEl))
            {
                return;
            }
            string? typeStr = tEl.GetString();
            string baseId = string.IsNullOrEmpty(id) ? ("gj-" + (autoId++).ToString(CultureInfo.InvariantCulture)) : id!;
            string? label = props.TryGetValue("name", out var n) ? n : (props.TryGetValue("label", out var l) ? l : null);

            switch (typeStr)
            {
                case "Point":
                {
                    if (TryReadCoord(cEl, out var pt))
                    {
                        features.Add(new GeoJsonFeature(baseId, GeoJsonGeometryType.Point, [pt], [], [], props));
                        markers.Add(new GeoMarker(baseId, pt, label, LayerId: layerId, Metadata: props));
                    }
                    break;
                }
                case "MultiPoint":
                {
                    var pts = ReadCoordArray(cEl);
                    features.Add(new GeoJsonFeature(baseId, GeoJsonGeometryType.MultiPoint, pts, [], [], props));
                    for (int i = 0; i < pts.Count; i++)
                    {
                        markers.Add(new GeoMarker(string.Create(CultureInfo.InvariantCulture, $"{baseId}-{i}"), pts[i], label, LayerId: layerId, Metadata: props));
                    }
                    break;
                }
                case "LineString":
                {
                    var line = ReadCoordArray(cEl);
                    if (line.Count >= 2)
                    {
                        features.Add(new GeoJsonFeature(baseId, GeoJsonGeometryType.LineString, [], [line], [], props));
                        polylines.Add(new GeoPolyline(baseId, line, LayerId: layerId, Label: label, Metadata: props));
                    }
                    break;
                }
                case "MultiLineString":
                {
                    var lines = ReadRingArray(cEl);
                    features.Add(new GeoJsonFeature(baseId, GeoJsonGeometryType.MultiLineString, [], lines, [], props));
                    for (int i = 0; i < lines.Count; i++)
                    {
                        if (lines[i].Count >= 2)
                        {
                            polylines.Add(new GeoPolyline(string.Create(CultureInfo.InvariantCulture, $"{baseId}-{i}"), lines[i], LayerId: layerId, Label: label, Metadata: props));
                        }
                    }
                    break;
                }
                case "Polygon":
                {
                    var rings = ReadRingArray(cEl);
                    if (rings.Count > 0 && rings[0].Count >= 3)
                    {
                        features.Add(new GeoJsonFeature(baseId, GeoJsonGeometryType.Polygon, [], [], [rings], props));
                        polygons.Add(new GeoPolygon(baseId, rings, LayerId: layerId, Label: label, Metadata: props));
                    }
                    break;
                }
                case "MultiPolygon":
                {
                    var polys = new List<IReadOnlyList<IReadOnlyList<GeoCoordinate>>>();
                    if (cEl.ValueKind == JsonValueKind.Array)
                    {
                        int pIdx = 0;
                        foreach (var pEl in cEl.EnumerateArray())
                        {
                            var rings = ReadRingArray(pEl);
                            if (rings.Count > 0 && rings[0].Count >= 3)
                            {
                                polys.Add(rings);
                                polygons.Add(new GeoPolygon(string.Create(CultureInfo.InvariantCulture, $"{baseId}-{pIdx++}"), rings, LayerId: layerId, Label: label, Metadata: props));
                            }
                        }
                    }
                    features.Add(new GeoJsonFeature(baseId, GeoJsonGeometryType.MultiPolygon, [], [], polys, props));
                    break;
                }
            }
        }

        void ParseRoot(JsonElement el)
        {
            if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty("type", out var tEl)) return;
            string? typeStr = tEl.GetString();
            if (string.Equals(typeStr, "FeatureCollection", StringComparison.Ordinal))
            {
                if (el.TryGetProperty("features", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var f in arr.EnumerateArray()) ParseRoot(f);
                }
            }
            else if (string.Equals(typeStr, "Feature", StringComparison.Ordinal))
            {
                string? id = el.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
                var props = ReadProperties(el);
                if (el.TryGetProperty("geometry", out var geom)) EmitGeometry(geom, id, props);
            }
            else
            {
                EmitGeometry(el, null, new Dictionary<string, string?>(StringComparer.Ordinal));
            }
        }

        ParseRoot(doc.RootElement);
        return new GeoJsonDocument(features, markers, polylines, polygons);
    }

    /// <summary>Serializes markers, polylines, and polygons to an AOT-safe GeoJSON FeatureCollection string.</summary>
    public static string ToGeoJson(
        IReadOnlyList<GeoMarker>? markers = null,
        IReadOnlyList<GeoPolyline>? polylines = null,
        IReadOnlyList<GeoPolygon>? polygons = null)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteString("type", "FeatureCollection");
            w.WriteStartArray("features");
            if (markers is not null)
            {
                for (int i = 0; i < markers.Count; i++)
                {
                    var m = markers[i];
                    w.WriteStartObject();
                    w.WriteString("type", "Feature");
                    w.WriteString("id", m.Id);
                    w.WriteStartObject("properties");
                    if (!string.IsNullOrEmpty(m.Label)) w.WriteString("name", m.Label);
                    w.WriteEndObject();
                    w.WriteStartObject("geometry");
                    w.WriteString("type", "Point");
                    w.WriteStartArray("coordinates");
                    w.WriteNumberValue(m.Position.Longitude);
                    w.WriteNumberValue(m.Position.Latitude);
                    w.WriteEndArray();
                    w.WriteEndObject();
                    w.WriteEndObject();
                }
            }
            if (polylines is not null)
            {
                for (int i = 0; i < polylines.Count; i++)
                {
                    var pl = polylines[i];
                    w.WriteStartObject();
                    w.WriteString("type", "Feature");
                    w.WriteString("id", pl.Id);
                    w.WriteStartObject("properties");
                    if (!string.IsNullOrEmpty(pl.Label)) w.WriteString("name", pl.Label);
                    w.WriteEndObject();
                    w.WriteStartObject("geometry");
                    w.WriteString("type", "LineString");
                    w.WritePropertyName("coordinates");
                    WriteCoordArray(w, pl.Points);
                    w.WriteEndObject();
                    w.WriteEndObject();
                }
            }
            if (polygons is not null)
            {
                for (int i = 0; i < polygons.Count; i++)
                {
                    var pg = polygons[i];
                    w.WriteStartObject();
                    w.WriteString("type", "Feature");
                    w.WriteString("id", pg.Id);
                    w.WriteStartObject("properties");
                    if (!string.IsNullOrEmpty(pg.Label)) w.WriteString("name", pg.Label);
                    w.WriteEndObject();
                    w.WriteStartObject("geometry");
                    w.WriteString("type", "Polygon");
                    w.WriteStartArray("coordinates");
                    for (int r = 0; r < pg.Rings.Count; r++) WriteCoordArray(w, pg.Rings[r]);
                    w.WriteEndArray();
                    w.WriteEndObject();
                    w.WriteEndObject();
                }
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static void WriteCoordArray(Utf8JsonWriter w, IReadOnlyList<GeoCoordinate> pts)
    {
        w.WriteStartArray();
        for (int i = 0; i < pts.Count; i++)
        {
            w.WriteStartArray();
            w.WriteNumberValue(pts[i].Longitude);
            w.WriteNumberValue(pts[i].Latitude);
            w.WriteEndArray();
        }
        w.WriteEndArray();
    }

    private static Dictionary<string, string?> ReadProperties(JsonElement feature)
    {
        var props = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (feature.TryGetProperty("properties", out var pEl) && pEl.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in pEl.EnumerateObject())
            {
                props[p.Name] = p.Value.ValueKind switch
                {
                    JsonValueKind.String => p.Value.GetString(),
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
                    _ => p.Value.GetRawText(),
                };
            }
        }
        return props;
    }

    private static bool TryReadCoord(JsonElement arr, out GeoCoordinate coord)
    {
        if (arr.ValueKind == JsonValueKind.Array && arr.GetArrayLength() >= 2)
        {
            double lon = arr[0].GetDouble();
            double lat = arr[1].GetDouble();
            coord = new GeoCoordinate(lat, lon);
            return true;
        }
        coord = default;
        return false;
    }

    private static List<GeoCoordinate> ReadCoordArray(JsonElement arr)
    {
        var list = new List<GeoCoordinate>();
        if (arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var item in arr.EnumerateArray())
        {
            if (TryReadCoord(item, out var c)) list.Add(c);
        }
        return list;
    }

    private static List<IReadOnlyList<GeoCoordinate>> ReadRingArray(JsonElement arr)
    {
        var list = new List<IReadOnlyList<GeoCoordinate>>();
        if (arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var ringEl in arr.EnumerateArray())
        {
            list.Add(ReadCoordArray(ringEl));
        }
        return list;
    }
}
