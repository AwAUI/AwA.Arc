using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class ImageAnnotatorDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("image-annotator", BuildSpec);

    private static readonly PageViewerPage[] s_pages =
    [
        new("inv-1", "Invoice Page 1", 400f, 520f),
    ];

    private static readonly ImageAnnotation[] s_annotations =
    [
        new("ann-1", 1, AnnotationShapeKind.Rectangle, [new AnnotationPoint(36, 48), new AnnotationPoint(196, 48), new AnnotationPoint(196, 92), new AnnotationPoint(36, 92)], "Total", OcrText: "$1,250.00", Confidence: 0.97),
        new("ann-2", 2, AnnotationShapeKind.Point, [new AnnotationPoint(260, 180)], "Stamp", OcrText: "APPROVED", Confidence: 0.94),
    ];

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Annotator with OCR sync",
                "Draw rectangles, polygons, and points with undo/redo, JSON export, and bidirectional selection sync to a side comparison panel.",
                _ => new ImageAnnotator
                {
                    Class = "w-full",
                    Pages = s_pages,
                    DefaultAnnotations = s_annotations,
                    ComparisonBuilder = sel => new UIText(
                        sel is null
                            ? "Select an annotation on the canvas or list to inspect OCR text."
                            : $"{sel.Label}: {sel.OcrText} ({sel.Confidence:P0})")
                    {
                        Class = "text-xs text-secondary",
                    },
                },
                """
                new ImageAnnotator
                {
                    Pages = [new PageViewerPage("inv-1", "Invoice Page 1", 400f, 520f)],
                    DefaultAnnotations = annotations,
                    ComparisonBuilder = sel => new Text(sel?.OcrText ?? "Select a region"),
                };
                """,
                IsHero: true),
            new(
                "StampWatermarkLayer overlay",
                "Compose preset text/seal stamps on top of PageViewer or ImageAnnotator via ExtraLayers.",
                _ => new StampPreview(),
                """
                var stamps = new StampWatermarkLayer();
                stamps.AddItem(StampPresets.Confidential(x: 90f, y: 120f, StampPageRule.AllPages));
                stamps.AddItem(StampPresets.Approved(x: 200f, y: 310f, StampPageRule.SinglePage, pageIndex: 0));

                new ImageAnnotator
                {
                    Pages = pages,
                    ExtraLayers = [stamps],
                };
                """),
        ],
        [
            new("Pages", "IReadOnlyList<PageViewerPage>", "[]", "Page descriptors shown in the viewer canvas."),
            new("DefaultAnnotations", "IReadOnlyList<ImageAnnotation>?", "null", "Initial annotation shapes."),
            new("ExtraLayers", "IReadOnlyList<PageLayer>?", "null", "Additional overlay layers such as StampWatermarkLayer."),
            new("ComparisonBuilder", "Func<ImageAnnotation?, Node>?", "null", "Custom OCR or field-comparison panel synchronized with selection."),
            new("SelectedAnnotationIdChanged", "Action<string?>?", "null", "Fired whenever canvas or list selection changes."),
        ]);

    private sealed partial class StampPreview : Component
    {
        private readonly StampWatermarkLayer _stamps = CreateLayer();

        private static StampWatermarkLayer CreateLayer()
        {
            var layer = new StampWatermarkLayer();
            layer.AddItem(StampPresets.Confidential(x: 84f, y: 120f, StampPageRule.AllPages));
            layer.AddItem(StampPresets.Approved(x: 180f, y: 290f, StampPageRule.SinglePage, pageIndex: 0));
            return layer;
        }

        protected override Node Build() => new ImageAnnotator
        {
            Class = "w-full",
            Pages = s_pages,
            DefaultAnnotations = s_annotations,
            ExtraLayers = [_stamps],
        };
    }
}
