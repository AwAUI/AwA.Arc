using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class ObservabilityTraceDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("observability-trace", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new("Checkout request", "Follow the playhead through checkout. Find the slow payment call and the failed email request.",
                _ => new ObservabilityTrace(), "new ObservabilityTrace();", IsHero: true),
            new("Compact waterfall", "A paused request with a custom span tree and no service map.",
                _ => new ObservabilityTrace
                {
                    HideMap = true, Paused = true, Title = "GET /search",
                    Spans = [new("root", "GET /search", "api", 0, 180), new("query", "index.lookup", "search", 15, 150, "root", Slow: true)],
                },
                """
                new ObservabilityTrace
                {
                    HideMap = true, Paused = true, Title = "GET /search",
                    Spans = [new("root", "GET /search", "api", 0, 180), new("query", "index.lookup", "search", 15, 150, "root", Slow: true)],
                };
                """),
        ],
        [
            new("Spans", "IReadOnlyList<TraceSpan>", "null", "Supply operations with start and duration in milliseconds."),
            new("Services", "IReadOnlyList<TraceService>", "null", "Name the services referenced by spans."),
            new("HideMap", "bool", "false", "Show the waterfall alone."),
            new("Paused", "bool", "false", "Hold the diagram still."),
            new("Speed", "double", "1", "Scale playback speed."),
        ]);
}
