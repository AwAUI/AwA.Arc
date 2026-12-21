using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class MindMapDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("mind-map", BuildSpec);

    private static readonly MindMapDocument s_doc = new(
        "root",
        MindMapLayoutMode.Balanced,
        [
            new("root", null, "AwA.Arc Architecture"),
            new("core", "root", "Core & Tokens", Order: 0),
            new("controls", "root", "Controls", Order: 1),
            new("planning", "controls", "Planning Suite", Order: 0),
            new("reporting", "controls", "Reporting & Print", Order: 1),
            new("a11y", "core", "Localization & AOT", Order: 0),
        ]);

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Balanced & radial mind map",
                    "Switch between Radial, Balanced, Right, and Left layouts, double-click to edit nodes inline, undo/redo edits, save JSON, and export curved-Bézier SVG.",
                    _ => new MindMap
                    {
                        Class = "w-full",
                        Document = s_doc,
                        Height = 400.0,
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new MindMap
                    {
                        Document = new MindMapDocument("root", MindMapLayoutMode.Balanced, nodes),
                        Height = 400.0,
                        OnDocumentChange = updated => SaveJson(updated),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Document", "MindMapDocument?", "null", "Root ID, layout mode, and node collection."),
                new("ReadOnly", "bool", "false", "Disables editing, reparenting, and node mutation."),
                new("Height", "double", "480", "Stage height in logical pixels."),
                new("OnDocumentChange / OnNodeSelect", "Action<...>", "null", "Callbacks for edits and selection changes."),
                new("OnExportSvg", "Action<string>?", "null", "Receives generated SVG markup on export."),
            ]);
    }
}
