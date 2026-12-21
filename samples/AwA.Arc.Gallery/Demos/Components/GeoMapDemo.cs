using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class GeoMapDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("geo-map", BuildSpec);

    private static readonly GeoLayer[] s_layers =
    [
        new("hubs", "Hubs", Visible: true),
        new("routes", "Routes", Visible: true),
    ];

    private static readonly GeoMarker[] s_markers =
    [
        new("sf", new GeoCoordinate(37.7749, -122.4194), "San Francisco", LayerId: "hubs"),
        new("ny", new GeoCoordinate(40.7128, -74.0060), "New York", LayerId: "hubs"),
        new("ldn", new GeoCoordinate(51.5072, -0.1276), "London", LayerId: "hubs"),
        new("tyo", new GeoCoordinate(35.6762, 139.6503), "Tokyo", LayerId: "hubs"),
    ];

    private static readonly GeoPolyline[] s_routes =
    [
        new("us-eu", [new GeoCoordinate(37.7749, -122.4194), new GeoCoordinate(40.7128, -74.0060), new GeoCoordinate(51.5072, -0.1276)], LayerId: "routes"),
    ];

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Offline-ready Web Mercator map",
                    "Renders a clean graticule fallback without network calls, with marker clustering, polylines, toggleable layers, pan/zoom, and AOT-safe GeoJSON parsing.",
                    _ => new GeoMap
                    {
                        Class = "w-full",
                        Layers = s_layers,
                        Markers = s_markers,
                        Polylines = s_routes,
                        Center = new GeoCoordinate(36.0, -10.0),
                        Zoom = 2.0,
                        Height = 380f,
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new GeoMap
                    {
                        Layers = [new("hubs", "Hubs", true), new("routes", "Routes", true)],
                        Markers = markers,
                        Polylines = polylines,
                        Center = new GeoCoordinate(36.0, -10.0),
                        Zoom = 2.0,
                        Height = 380f,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("TileProvider", "IGeoTileProvider?", "null", "Optional tile source; falls back to an offline graticule when null."),
                new("Center / Zoom", "GeoCoordinate / double", "(20, 0) / 2.0", "Viewport center coordinate and Web Mercator zoom level."),
                new("Layers", "IReadOnlyList<GeoLayer>?", "null", "Toggleable overlay layer descriptors."),
                new("Markers / Polylines / Polygons", "IReadOnlyList<...>", "[]", "Vector overlays with distance-based marker clustering."),
                new("Height", "float", "—", "Viewport height in logical pixels."),
            ]);
    }
}
