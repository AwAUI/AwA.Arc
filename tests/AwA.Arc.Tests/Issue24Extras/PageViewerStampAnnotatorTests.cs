using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Issue24Extras;

[Collection("ArcTheme")]
public sealed class PageViewerStampAnnotatorTests
{
    [Fact]
    public void PageViewer_ErrorStateRetry_AndProgressiveThumbnailCache()
    {
        var source = new FlakyPageSource();
        int thumbCalls = 0;
        int retryCalls = 0;

        using var host = new ArcTestHost(width: 720f, height: 520f);
        PageViewer? viewer = null;

        host.Mount(new PageViewer
        {
            PageSource = source,
            EnableProgressiveThumbnails = true,
            ThumbnailMaxDimension = 128,
            ThumbnailLoader = (page, size, ct) =>
            {
                thumbCalls++;
                var bmp = new Bitmap(size);
                bmp.Clear(new Color(0.9f, 0.92f, 0.96f, 1f));
                return ValueTask.FromResult<PageImage?>(new PageImage(bmp, ownsBitmap: true));
            },
            OnRetry = () => retryCalls++,
            ViewportHeight = 380f,
            MotionLevel = ArcMotionLevel.Off,
            OnReady = v => viewer = v,
        });

        host.Frame();
        Assert.NotNull(viewer);
        Assert.True(viewer!.HasError);
        Assert.True(thumbCalls >= 1);
        Assert.NotNull(host.FindBySlot("arc-page-viewer-error"));

        // Fix source and click Retry -> error clears and page renders!
        source.ShouldFail = false;
        host.Click(host.FindBySlot("arc-page-viewer-retry")!);
        host.Frame();
        Assert.Equal(1, retryCalls);
        Assert.False(viewer.HasError);
        Assert.Null(host.FindBySlot("arc-page-viewer-error"));
    }

    [Fact]
    public void StampWatermarkLayer_PresetsPageRulesDragResizeRotateLockAndPreview()
    {
        var layer = new StampWatermarkLayer();
        var allPreset = StampPresets.Confidential(x: 100f, y: 120f, StampPageRule.AllPages);
        var rangeStamp = StampPresets.OfficialSeal(x: 200f, y: 200f, StampPageRule.PageRange) with
        {
            PageRangeExpression = "1, 3-4",
            RotationDegrees = 0f,
            Width = 100f,
            Height = 100f,
        };
        var singleStamp = StampPresets.Approved(x: 80f, y: 80f, StampPageRule.SinglePage, pageIndex: 1);

        Assert.True(allPreset.MatchesPage(0) && allPreset.MatchesPage(9));
        Assert.True(rangeStamp.MatchesPage(0) && !rangeStamp.MatchesPage(1) && rangeStamp.MatchesPage(2) && rangeStamp.MatchesPage(3));
        Assert.True(!singleStamp.MatchesPage(0) && singleStamp.MatchesPage(1));

        layer.AddItem(rangeStamp);

        // Body drag moves stamp in Edit mode
        var startCenter = rangeStamp.Center;
        var press = new PageLayerPointerArgs(0, startCenter, KeyModifiers.None, 1);
        layer.OnPointerPressed(press);
        Assert.True(press.Handled);
        layer.OnPointerMoved(new PageLayerPointerArgs(0, new Point(startCenter.X + 40f, startCenter.Y + 25f), KeyModifiers.None, 0));
        layer.OnPointerReleased(new PageLayerPointerArgs(0, new Point(startCenter.X + 40f, startCenter.Y + 25f), KeyModifiers.None, 0));
        Assert.Equal(rangeStamp.X + 40f, layer.Items[0].X, precision: 2);
        Assert.Equal(rangeStamp.Y + 25f, layer.Items[0].Y, precision: 2);

        // Corner resize handle grows dimensions
        var moved = layer.Items[0];
        var cornerPt = new Point(moved.X + moved.Width, moved.Y + moved.Height);
        Assert.Equal(StampHandle.BottomRight, layer.HitTestHandle(moved, cornerPt));
        layer.OnPointerPressed(new PageLayerPointerArgs(0, cornerPt, KeyModifiers.None, 1));
        layer.OnPointerMoved(new PageLayerPointerArgs(0, new Point(cornerPt.X + 20f, cornerPt.Y + 10f), KeyModifiers.None, 0));
        layer.OnPointerReleased(new PageLayerPointerArgs(0, new Point(cornerPt.X + 20f, cornerPt.Y + 10f), KeyModifiers.None, 0));
        Assert.True(layer.Items[0].Width > moved.Width);

        // Rotation handle updates angle
        var resized = layer.Items[0];
        var rotPt = new Point(resized.Center.X, resized.Y - 24f);
        Assert.Equal(StampHandle.Rotate, layer.HitTestHandle(resized, rotPt));
        layer.OnPointerPressed(new PageLayerPointerArgs(0, rotPt, KeyModifiers.None, 1));
        layer.OnPointerMoved(new PageLayerPointerArgs(0, new Point(resized.Center.X + 40f, resized.Center.Y), KeyModifiers.None, 0));
        layer.OnPointerReleased(new PageLayerPointerArgs(0, new Point(resized.Center.X + 40f, resized.Center.Y), KeyModifiers.None, 0));
        Assert.NotEqual(0f, layer.Items[0].RotationDegrees);

        // Lock blocks movement
        var beforeLock = layer.Items[0];
        Assert.True(layer.ToggleLock(beforeLock.Id));
        layer.OnPointerPressed(new PageLayerPointerArgs(0, beforeLock.Center, KeyModifiers.None, 1));
        layer.OnPointerMoved(new PageLayerPointerArgs(0, new Point(beforeLock.Center.X + 50f, beforeLock.Center.Y), KeyModifiers.None, 0));
        layer.OnPointerReleased(new PageLayerPointerArgs(0, new Point(beforeLock.Center.X + 50f, beforeLock.Center.Y), KeyModifiers.None, 0));
        Assert.Equal(beforeLock.X, layer.Items[0].X, precision: 2);

        // Preview mode ignores pointer edits completely
        layer.ToggleLock(beforeLock.Id);
        layer.Mode = StampLayerMode.Preview;
        var previewPress = new PageLayerPointerArgs(0, layer.Items[0].Center, KeyModifiers.None, 1);
        layer.OnPointerPressed(previewPress);
        Assert.False(previewPress.Handled);
    }

    [Fact]
    public void ImageAnnotator_DrawingUndoRedoJsonAotAndBidirectionalSync()
    {
        var layer = new ImageAnnotationLayer();

        // Draw rectangle via pointer events
        layer.Tool = AnnotationTool.Rectangle;
        layer.OnPointerPressed(new PageLayerPointerArgs(0, new Point(20f, 30f), KeyModifiers.None, 1));
        layer.OnPointerMoved(new PageLayerPointerArgs(0, new Point(120f, 100f), KeyModifiers.None, 0));
        layer.OnPointerReleased(new PageLayerPointerArgs(0, new Point(120f, 100f), KeyModifiers.None, 0));
        Assert.Single(layer.Annotations);
        Assert.Equal(1, layer.Annotations[0].Number);
        Assert.Equal(AnnotationShapeKind.Rectangle, layer.Annotations[0].Kind);

        // Draw polygon via pointer clicks + CompletePolygon
        layer.Tool = AnnotationTool.Polygon;
        layer.OnPointerPressed(new PageLayerPointerArgs(0, new Point(150f, 40f), KeyModifiers.None, 1));
        layer.OnPointerPressed(new PageLayerPointerArgs(0, new Point(220f, 50f), KeyModifiers.None, 1));
        layer.OnPointerPressed(new PageLayerPointerArgs(0, new Point(190f, 120f), KeyModifiers.None, 1));
        var poly = layer.CompletePolygon();
        Assert.NotNull(poly);
        Assert.Equal(2, poly!.Number);

        // Add point annotation
        layer.Tool = AnnotationTool.Point;
        layer.OnPointerPressed(new PageLayerPointerArgs(0, new Point(60f, 180f), KeyModifiers.None, 1));
        Assert.Equal(3, layer.Annotations.Count);
        Assert.Equal(3, layer.Annotations[2].Number);

        // Edit polygon vertex in Select mode
        layer.Tool = AnnotationTool.Select;
        layer.SelectedId = poly.Id;
        layer.OnPointerPressed(new PageLayerPointerArgs(0, new Point(220f, 50f), KeyModifiers.None, 1));
        layer.OnPointerMoved(new PageLayerPointerArgs(0, new Point(240f, 70f), KeyModifiers.None, 0));
        layer.OnPointerReleased(new PageLayerPointerArgs(0, new Point(240f, 70f), KeyModifiers.None, 0));
        Assert.Equal(240f, layer.Annotations[1].Points[1].X, precision: 2);

        // Undo & Redo
        Assert.True(layer.Undo());
        Assert.Equal(220f, layer.Annotations[1].Points[1].X, precision: 2);
        Assert.True(layer.Redo());
        Assert.Equal(240f, layer.Annotations[1].Points[1].X, precision: 2);

        // AOT-safe JSON round-trip
        string json = layer.ExportJson("invoice-01");
        var imported = ImageAnnotationSerializer.FromJson(json);
        Assert.Equal("invoice-01", imported.ImageId);
        Assert.Equal(3, imported.Annotations.Count);
        Assert.Equal(AnnotationShapeKind.Polygon, imported.Annotations[1].Kind);

        // Full ImageAnnotator component test: bidirectional selection sync + OCR comparison slot
        using var host = new ArcTestHost(width: 1080f, height: 640f);
        ImageAnnotator? annotator = null;
        string? syncedSelection = null;

        host.Mount(new ImageAnnotator
        {
            Pages = [new PageViewerPage("inv", "Invoice", 400f, 520f)],
            DefaultAnnotations =
            [
                new("ann-1", 1, AnnotationShapeKind.Rectangle, ImageAnnotationLayer.RectToCorners(new Rect(20, 20, 120, 40)), "Total", OcrText: "$1,250.00", Confidence: 0.97),
                new("ann-2", 2, AnnotationShapeKind.Point, [new AnnotationPoint(200, 140)], "Stamp", OcrText: "APPROVED", Confidence: 0.93),
            ],
            SelectedAnnotationIdChanged = id => syncedSelection = id,
            ComparisonBuilder = sel => new UIText(sel is null ? "Select a region" : sel.OcrText ?? "—"),
            OnReady = a => annotator = a,
        });

        Assert.NotNull(annotator);
        Assert.Equal(2, host.FindAllBySlot("arc-annotator-list-item").Count);
        Assert.Contains("Select a region", host.FindBySlot("arc-image-annotator-comparison")!.TextContent, StringComparison.Ordinal);

        // Click list item -> syncs selection into layer AND OCR comparison slot
        host.Click(host.FindAllBySlot("arc-annotator-list-item")[0]);
        Assert.Equal("ann-1", syncedSelection);
        Assert.Equal("ann-1", annotator!.Layer.SelectedId);
        Assert.Contains("$1,250.00", host.FindBySlot("arc-image-annotator-comparison")!.TextContent, StringComparison.Ordinal);

        // Selecting directly on canvas layer updates list panel & OCR slot
        annotator.Layer.SelectedId = "ann-2";
        host.Frame();
        Assert.Equal("ann-2", syncedSelection);
        Assert.Contains("APPROVED", host.FindBySlot("arc-image-annotator-comparison")!.TextContent, StringComparison.Ordinal);
    }

    private sealed class FlakyPageSource : IPageSource
    {
        public bool ShouldFail { get; set; } = true;
        public int PageCount => 2;
        public event EventHandler? PagesChanged;

        public Size GetPageSize(int pageIndex) => new(400f, 520f);

        public ValueTask<PageImage?> RenderAsync(PageRenderRequest request, CancellationToken cancellationToken)
        {
            if (ShouldFail)
            {
                return ValueTask.FromException<PageImage?>(new InvalidOperationException("Simulated decode failure"));
            }
            var bmp = new Bitmap(request.TargetSize);
            bmp.Clear(Color.White);
            return ValueTask.FromResult<PageImage?>(new PageImage(bmp, ownsBitmap: true));
        }

        public void RaiseChanged() => PagesChanged?.Invoke(this, EventArgs.Empty);
    }
}
