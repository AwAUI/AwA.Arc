using AwA.Arc.Pdf;
using AwAUI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class PdfTests
{
    private sealed class MockPdfiumFactory : INativePdfiumBackendFactory
    {
        public bool IsAvailable => true;
        public IPdfBackend Create() => new MockPdfiumBackend();
    }

    private sealed class MockPdfiumBackend : IPdfBackend
    {
        public string Name => "pdfium";
        public bool IsReal => true;
        public Task<PdfDocument> OpenAsync(PdfSource source, string? password, CancellationToken cancellationToken)
            => Task.FromResult<PdfDocument>(new SimulatedPdfDocument(4));
    }

    [Fact]
    public async Task PdfBackendRegistry_DefaultUnavailableAndNativeExtensionPointWorks()
    {
        ArcPdf.ResetBackend();
        Assert.Equal("none", ArcPdf.Backend.Name);
        Assert.False(ArcPdf.Backend.IsReal);

        var ex = await Assert.ThrowsAsync<PdfException>(() => ArcPdf.Backend.OpenAsync(PdfSource.FromBytes(new byte[] { 1, 2, 3 }), null, CancellationToken.None));
        Assert.Equal(PdfErrorKind.BackendUnavailable, ex.Kind);

        try
        {
            Assert.True(ArcPdf.TryUseNativePdfium(new MockPdfiumFactory()));
            Assert.Equal("pdfium", ArcPdf.Backend.Name);
            using var doc = await ArcPdf.Backend.OpenAsync(PdfSource.Parse("/tmp/sample.pdf"), null, CancellationToken.None);
            Assert.Equal(4, doc.PageCount);
        }
        finally
        {
            ArcPdf.ResetBackend();
        }
    }

    [Fact]
    public void PdfDateTextAndLinkPolicy_ValidateFormatsAndSafeSchemes()
    {
        var parsed = PdfDateText.Parse("D:20260512143000+08'00'");
        Assert.NotNull(parsed);
        Assert.Equal(2026, parsed!.Value.Year);
        Assert.Equal(5, parsed.Value.Month);
        Assert.Equal(TimeSpan.FromHours(8), parsed.Value.Offset);
        Assert.Null(PdfDateText.Parse("not-a-date"));

        Assert.True(PdfLinkPolicy.IsAllowed(new Uri("https://awaui.com/docs")));
        Assert.True(PdfLinkPolicy.IsAllowed(new Uri("mailto:team@awaui.com")));
        Assert.False(PdfLinkPolicy.IsAllowed(new Uri("javascript:alert(1)")));
        Assert.False(PdfLinkPolicy.IsAllowed(new Uri("file:///etc/passwd")));
        Assert.False(PdfLinkPolicy.IsAllowed(null));
    }

    [Fact]
    public async Task SimulatedPdfDocumentAndSearcher_NormalizeHyphensAndFindAcrossPages()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 6);
        Assert.Equal(6, doc.PageCount);
        Assert.Equal("1", doc.GetPageLabel(0));

        var outline = await doc.GetOutlineAsync(CancellationToken.None);
        Assert.True(outline.Count >= 3);

        var links = await doc.GetLinksAsync(0, CancellationToken.None);
        Assert.Equal(2, links.Count);

        using var rendered = await doc.RenderAsync(new PdfPageRenderRequest(0, 240, 320), CancellationToken.None);
        Assert.NotNull(rendered);
        Assert.Equal(240, rendered!.Width);
        Assert.Equal(320, rendered.Height);

        var cache = new PdfPageTextCache(doc);
        var searcher = new PdfSearcher(cache, doc.PageCount);
        var matches = await searcher.SearchAllAsync("lorem", new PdfSearchOptions(MatchCase: false, WholeWord: true));
        Assert.NotEmpty(matches);

        // Hyphenated line-end join normalization test
        var norm = PdfTextNormalizer.Normalize("inter-\nnational", matchCase: false);
        Assert.Equal("international", norm.Text);
    }

    [Fact]
    public async Task PdfViewer_HeadlessRenderSearchSelectionAndLinks()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 5);
        Uri? openedUri = null;
        string? selected = null;
        int navigatedPage = -1;

        var viewer = new PdfViewer
        {
            Document = doc,
            Width = 860f,
            Height = 600f,
            OnPageChanged = p => navigatedPage = p,
            OnExternalLinkClick = u => openedUri = u,
            OnSelectionChanged = s => selected = s,
        };

        using var host = new MediaProtocolHost(960f, 700f);
        host.Mount(viewer);

        Assert.NotNull(host.FindBySlot("arc-pdf-viewer"));
        Assert.NotNull(host.FindBySlot("arc-pdf-toolbar"));
        Assert.NotNull(host.FindBySlot("arc-pdf-sidebar"));

        var matches = await viewer.SearchAsync("ipsum");
        Assert.NotEmpty(matches);
        viewer.NextMatch();
        viewer.SelectRange(0, 12);
        Assert.False(string.IsNullOrEmpty(selected));

        // Activate internal & external links from page 0
        var links = await doc.GetLinksAsync(0, CancellationToken.None);
        Assert.True(viewer.ActivateLink(links[0]));
        Assert.Equal(4, navigatedPage);
        Assert.True(viewer.ActivateLink(links[1]));
        Assert.Equal(new Uri("https://example.com/awa-arc-pdf"), openedUri);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.Black) > 100000);
    }

    [Fact]
    public void PdfViewer_TextSelectionDrag_ZeroRebuilds()
    {
        using var doc = new SimulatedPdfDocument(pageCount: 3);
        var viewer = new PdfViewer
        {
            Document = doc,
            Width = 860f,
            Height = 600f,
        };

        using var host = new MediaProtocolHost(960f, 700f);
        host.Mount(viewer);

        var canvas = host.FindBySlot("arc-pdf-canvas");
        Assert.NotNull(canvas);
        var rect = canvas!.GetBoundingClientRect();
        int buildsBeforeDrag = viewer.BuildCount;

        var startPt = new Point(rect.Left + rect.Width * 0.25f, rect.Top + rect.Height * 0.25f);
        host.PointerDown(startPt);
        for (int i = 1; i <= 20; i++)
        {
            host.PointerMove(new Point(startPt.X + i * 8f, startPt.Y + i * 3f));
        }
        host.PointerUp(new Point(startPt.X + 160f, startPt.Y + 60f));

        Assert.Equal(buildsBeforeDrag, viewer.BuildCount);
    }
}
