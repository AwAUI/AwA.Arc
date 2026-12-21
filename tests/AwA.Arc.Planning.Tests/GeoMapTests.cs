using AwAUI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class GeoMapTests
{
    [Fact]
    public void WebMercator_ProjectsUnprojectsAndFitsBoundsAccurately()
    {
        var origin = new GeoCoordinate(37.7749, -122.4194); // San Francisco
        var (wx, wy) = GeoMapEngine.Project(origin, 10);
        var back = GeoMapEngine.Unproject(wx, wy, 10);
        Assert.InRange(Math.Abs(back.Latitude - origin.Latitude), 0, 1e-4);
        Assert.InRange(Math.Abs(back.Longitude - origin.Longitude), 0, 1e-4);

        // Latitude clamping near poles
        var pole = GeoMapEngine.Project(new GeoCoordinate(95, 0), 2);
        var unpole = GeoMapEngine.Unproject(pole.X, pole.Y, 2);
        Assert.InRange(unpole.Latitude, 84.9, 85.1);

        var bounds = new GeoBounds(35.0, -125.0, 40.0, -115.0);
        var (center, zoom) = GeoMapEngine.FitBounds(bounds, 800, 600);
        Assert.InRange(zoom, 4.0, 8.0);
        Assert.True(bounds.Contains(center));
    }

    [Fact]
    public void Clustering_MergesCloseMarkersAndSplitsWhenZoomedIn()
    {
        var markers = new List<GeoMarker>
        {
            new("m1", new GeoCoordinate(37.7749, -122.4194), "SF 1"),
            new("m2", new GeoCoordinate(37.7755, -122.4180), "SF 2"),
            new("m3", new GeoCoordinate(40.7128, -74.0060), "NYC"),
        };

        var lowZoom = GeoMapEngine.ClusterMarkers(markers, new GeoCoordinate(39, -98), zoom: 3, width: 800, height: 500, clusterRadiusPx: 42);
        Assert.Equal(2, lowZoom.Count);
        Assert.Contains(lowZoom, c => c.IsCluster && c.Count == 2);

        var highZoom = GeoMapEngine.ClusterMarkers(markers, new GeoCoordinate(37.775, -122.419), zoom: 16, width: 800, height: 500, clusterRadiusPx: 42);
        Assert.Equal(3, highZoom.Count);
        Assert.All(highZoom, c => Assert.False(c.IsCluster));
    }

    [Fact]
    public void GeoJsonParser_ParsesAllRequiredTypesAndRoundTrips()
    {
        const string sample = """
        {
          "type": "FeatureCollection",
          "features": [
            {
              "type": "Feature",
              "id": "pt-1",
              "properties": { "name": "Hub" },
              "geometry": { "type": "Point", "coordinates": [-122.4, 37.7] }
            },
            {
              "type": "Feature",
              "id": "ln-1",
              "properties": { "name": "Corridor" },
              "geometry": { "type": "LineString", "coordinates": [[-122.4, 37.7], [-74.0, 40.7]] }
            },
            {
              "type": "Feature",
              "id": "pg-1",
              "properties": { "name": "Zone" },
              "geometry": { "type": "Polygon", "coordinates": [[[0,0],[10,0],[10,10],[0,10],[0,0]]] }
            }
          ]
        }
        """;

        var parsed = GeoJsonParser.Parse(sample);
        Assert.Equal(3, parsed.Features.Count);
        Assert.Single(parsed.Markers);
        Assert.Equal("Hub", parsed.Markers[0].Label);
        Assert.Single(parsed.Polylines);
        Assert.Equal(2, parsed.Polylines[0].Points.Count);
        Assert.Single(parsed.Polygons);
        Assert.Single(parsed.Polygons[0].Rings);

        string exported = GeoJsonParser.ToGeoJson(parsed.Markers, parsed.Polylines, parsed.Polygons);
        var reparsed = GeoJsonParser.Parse(exported);
        Assert.Single(reparsed.Markers);
        Assert.Single(reparsed.Polylines);
        Assert.Single(reparsed.Polygons);
    }

    [Fact]
    public void GeoMap_RendersGraticuleFallbackTilesAndToggleableLayers()
    {
        var provider = new TemplateGeoTileProvider("https://tiles.example.com/{z}/{x}/{y}.png", "© Example");
        Assert.Equal("https://tiles.example.com/2/1/3.png", provider.GetTileUrl(2, 1, 3));

        var map = new GeoMap
        {
            TileProvider = provider,
            Layers =
            [
                new GeoLayer("cities", "Cities", Visible: true),
                new GeoLayer("routes", "Routes", Visible: true),
            ],
            Markers =
            [
                new GeoMarker("sf", new GeoCoordinate(37.77, -122.42), "SF", LayerId: "cities"),
                new GeoMarker("ny", new GeoCoordinate(40.71, -74.01), "NYC", LayerId: "cities"),
            ],
            Polylines =
            [
                new GeoPolyline("p1", [new GeoCoordinate(37.77, -122.42), new GeoCoordinate(40.71, -74.01)], LayerId: "routes"),
            ],
            Height = 400,
        };

        using var host = new PlanningHost(960, 520);
        host.Mount(map);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(PlanningHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.NotEmpty(map.GetVisibleTiles());

        Assert.True(map.IsLayerVisible("routes"));
        map.ToggleLayer("routes");
        Assert.False(map.IsLayerVisible("routes"));

        map.FitAll();
        Assert.InRange(map.CurrentZoom, 1.0, 18.0);
    }
}
