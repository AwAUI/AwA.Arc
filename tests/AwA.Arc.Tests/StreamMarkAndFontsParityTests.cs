using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using AwA.Arc.Fonts;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.Text.OpenType;
using AwAUI.UI;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Extensions;
using StreamMark.AwAUI.Images;
using StreamMark.AwAUI.Plugins;
using StreamMark.AwAUI.Rendering;
using StreamMark.AwAUI.Selection;
using StreamMark.AwAUI.Themes;
using StreamMark.Core.Model;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class StreamMarkAndFontsParityTests
{
    [Fact]
    public void ImageViewer_SupportsPreviewZoomPanResetAndIdempotentClose()
    {
        var bmp = new Bitmap(new PixelSize(120, 80));
        bmp.Clear(Color.FromRgb(0x25, 0x63, 0xEB));
        using var mdImage = new BitmapMarkdownImage(bmp);

        ImageViewer? viewer = null;
        var closeCount = 0;
        var eventCount = 0;

        using var host = new ArcTestHost(width: 800f, height: 600f);
        host.Mount(new ImageViewer
        {
            Image = mdImage,
            Caption = "Architecture preview",
            OnReady = v =>
            {
                viewer = v;
                v.Closed += (_, _) => eventCount++;
            },
            OnClose = () => closeCount++,
        });

        Assert.NotNull(viewer);
        Assert.False(viewer!.IsClosed);
        Assert.Equal(1.0, viewer.Zoom, precision: 3);
        Assert.Equal(100, viewer.ZoomPercent);

        var slot = host.FindBySlot("streammark-image-viewer");
        Assert.NotNull(slot);
        Assert.Equal("100%", slot!.GetAttribute("data-zoom"));

        using (var rendered = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(rendered, Color.Black) > 500);
        }

        // Zoom in / out / clamp
        viewer.ZoomIn();
        host.Frame();
        Assert.Equal(1.25, viewer.Zoom, precision: 3);
        Assert.Equal(125, viewer.ZoomPercent);
        Assert.Equal("125%", host.FindBySlot("streammark-image-viewer")!.GetAttribute("data-zoom"));

        viewer.ZoomOut();
        host.Frame();
        Assert.Equal(1.0, viewer.Zoom, precision: 3);

        viewer.SetZoom(99.0);
        host.Frame();
        Assert.Equal(viewer.MaxZoom, viewer.Zoom, precision: 3);

        viewer.SetZoom(0.01);
        host.Frame();
        Assert.Equal(viewer.MinZoom, viewer.Zoom, precision: 3);

        // Pan & Reset
        viewer.Pan(24f, -12f);
        host.Frame();
        Assert.Equal(new Point(24f, -12f), viewer.Offset);

        viewer.ResetZoom();
        host.Frame();
        Assert.Equal(1.0, viewer.Zoom, precision: 3);
        Assert.Equal(default(Point), viewer.Offset);

        // Escape closes viewer once; subsequent Close() is idempotent
        var backdrop = host.FindBySlot("streammark-image-viewer");
        Assert.NotNull(backdrop);
        host.KeyDown(backdrop, "Escape");
        Assert.True(viewer.IsClosed);
        Assert.Equal(1, closeCount);
        Assert.Equal(1, eventCount);

        viewer.Close();
        Assert.Equal(1, closeCount);
        Assert.Equal(1, eventCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ImageViewer_CustomDrawableStaticShow_RendersContentBackground()
    {
        var drawCalled = false;
        var customNode = ImageViewer.Show(
            new Size(200f, 120f),
            (dc, rect) =>
            {
                drawCalled = true;
                dc.FillRect(rect, Color.FromRgb(0x10, 0xB9, 0x81));
            },
            contentBackground: Color.White,
            caption: "Mermaid diagram");

        using var host = new ArcTestHost(width: 640f, height: 480f);
        host.Mount(customNode);
        using var rendered = host.RenderBitmap(Color.Black);

        Assert.True(drawCalled);
        Assert.True(ArcTestHost.CountNonColorPixels(rendered, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SourceCard_FormatsSiteComputesClampedFlippedPosition_AndOpensCleanly()
    {
        var source = new CitationSource(
            Title: "AwAUI Architecture Overview",
            Url: "https://awaui.com/docs/architecture",
            SiteName: "AwAUI Docs",
            Snippet: "Retained UI tree with AOT-safe layout and custom vector rendering.");

        Assert.Equal("AwAUI Docs · awaui.com", SourceCard.FormatSite(source));
        Assert.Equal("AWAUI.COM", SourceCard.FormatSite(new CitationSource("Dup", "https://awaui.com/a", "AWAUI.COM")));

        // Below anchor when room is available
        var below = SourceCard.ComputePosition(new Rect(100, 120, 40, 20), new Size(800, 600), cardWidth: 320, estimatedHeight: 120);
        Assert.Equal(100f, below.X);
        Assert.Equal(146f, below.Y);

        // Flips above anchor when bottom overflows viewport, and clamps X near right edge
        var flipped = SourceCard.ComputePosition(new Rect(700, 520, 40, 20), new Size(800, 600), cardWidth: 320, estimatedHeight: 120);
        Assert.Equal(472f, flipped.X);
        Assert.Equal(394f, flipped.Y);

        // Mount in Portal overlay mode and click to trigger Open + Close
        SourceCard? card = null;
        CitationSource? opened = null;
        var closedCount = 0;

        using var host = new ArcTestHost(width: 800f, height: 600f);
        host.Mount(new SourceCard
        {
            Source = source,
            Style = MarkdownStyle.DefaultDark,
            AnchorRect = new Rect(120, 80, 30, 18),
            ViewportSize = new Size(800, 600),
            OnReady = c => card = c,
            OnOpen = s => opened = s,
            OnClose = () => closedCount++,
        });

        Assert.NotNull(card);
        Assert.Equal("AwAUI Docs · awaui.com", card!.SiteDisplay);
        var cardEl = host.FindBySlot("streammark-source-card");
        Assert.NotNull(cardEl);
        Assert.Equal(source.Url, cardEl!.GetAttribute("data-source-url"));

        using (var rendered = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(rendered, Color.Black) > 200);
        }

        host.Click(cardEl);
        Assert.Same(source, opened);
        Assert.True(card.IsClosed);
        Assert.Equal(1, closedCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DefinitionBodyView_RendersDefinitionsAndFootnotes_AndSupportsCollapsibleExpansion()
    {
        const string markdown = """
            StreamMark
            : Incremental Markdown renderer for AwAUI.

            See footnote reference[^1].

            [^1]: Footnote body rendered inside DefinitionBodyView.
            """;

        MarkdownView? live = null;
        using var host = new ArcTestHost(width: 760f, height: 520f);
        host.Mount(new MarkdownView
        {
            Markdown = markdown,
            Style = MarkdownStyle.DefaultLight,
            OnReady = v => live = v,
        });

        Assert.NotNull(live);
        var bodies = host.FindAllBySlot("streammark-definition-body");
        Assert.True(bodies.Count >= 2, $"Expected DefinitionBodyView slots for definition list & footnote, got {bodies.Count}");
        Assert.All(bodies, b => Assert.Equal("true", b.GetAttribute("data-expanded")));

        // Standalone collapsible DefinitionBodyView expand / collapse lifecycle
        var context = new RenderContext(MarkdownStyle.DefaultLight, MarkdownServices.Default, new SelectionModel(), 0, streaming: null);
        var bodyView = new DefinitionBodyView
        {
            IsCollapsible = true,
            SummaryLabel = "Footnote details",
            Indent = 24,
        };
        var seg = 0;
        var paragraph = new ParagraphBlock(new InlineContent("Expanded definition detail.", [], [], []));
        bodyView.UpdateBlocks(context, [paragraph], topKey: 1, ref seg);

        var states = new List<bool>();
        bodyView.ExpandedChanged += (_, expanded) => states.Add(expanded);

        Assert.True(bodyView.IsExpanded);
        Assert.Equal("Expanded definition detail.", bodyView.LastSegment()?.Text);

        bodyView.ToggleExpanded();
        Assert.False(bodyView.IsExpanded);
        Assert.Single(states);
        Assert.False(states[0]);

        var collapsedNode = Assert.IsType<Div>(bodyView.BuildNode());
        Assert.Equal("false", collapsedNode.Attributes["data-expanded"]);

        bodyView.SetExpanded(true);
        Assert.True(bodyView.IsExpanded);
        Assert.Equal([false, true], states);

        var expandedNode = Assert.IsType<Div>(bodyView.BuildNode());
        Assert.Equal("true", expandedNode.Attributes["data-expanded"]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BlockOverlay_SupportsFloatingHoverActions_AndFullscreenIndependentSelection()
    {
        var copyHits = 0;
        var expandHits = 0;
        var actions = new List<BlockOverlayAction>
        {
            new("copy", "Copy code", MarkdownIcons.Copy, () => copyHits++),
            new("expand", "Fullscreen", MarkdownIcons.Expand, () => expandHits++),
        };

        BlockOverlay? floating = null;
        using var host = new ArcTestHost(width: 800f, height: 600f);
        host.Mount(new BlockOverlay
        {
            Mode = BlockOverlayMode.FloatingActions,
            Style = MarkdownStyle.DefaultDark,
            Actions = actions,
            AlwaysVisible = false,
            OnReady = o => floating = o,
            Content = new Div
            {
                Id = "code-surface",
                Style = "width:420px;height:120px;background:#161b22;padding:12px;",
                Children = [new Text("Console.WriteLine(42);")],
            },
        });

        Assert.NotNull(floating);
        var overlayEl = host.FindBySlot("streammark-block-overlay");
        var actionBarEl = host.FindBySlot("streammark-block-overlay-actions");
        Assert.NotNull(overlayEl);
        Assert.NotNull(actionBarEl);
        Assert.Equal("floating", overlayEl!.GetAttribute("data-mode"));
        Assert.Equal("false", actionBarEl!.GetAttribute("data-visible"));

        // Pointer enter reveals the floating action overlay
        host.MoveTo(overlayEl);
        actionBarEl = host.FindBySlot("streammark-block-overlay-actions");
        Assert.Equal("true", actionBarEl!.GetAttribute("data-visible"));
        Assert.True(floating!.IsHovered);

        // Click first action button ("Copy code")
        var copyBtn = host.FindAll(e => string.Equals(e.GetAttribute("title"), "Copy code", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(copyBtn);
        host.Click(copyBtn!);
        Assert.Equal(1, copyHits);
        Assert.Equal(0, expandHits);

        // Fullscreen mode with independent SelectionModel and Escape close
        var parentSelection = new SelectionModel();
        var context = new RenderContext(MarkdownStyle.DefaultDark, MarkdownServices.Default, parentSelection, 0, streaming: null);
        var table = new TableBlock(
            [TableAlignment.Left, TableAlignment.Right],
            [
                new StreamMark.Core.Model.TableRow(true, [new InlineContent("Metric", [], [], []), new InlineContent("Value", [], [], [])]),
                new StreamMark.Core.Model.TableRow(false, [new InlineContent("Latency", [], [], []), new InlineContent("2ms", [], [], [])]),
            ]);

        BlockOverlay? fullscreen = null;
        var closedCount = 0;
        var fsNode = BlockOverlay.CreateFullscreen(context, table, static () => new TableBlockView(), onClose: () => closedCount++, title: "Table");
        fsNode.Key = "fullscreen-table";
        fsNode.OnReady = o => fullscreen = o;

        host.Mount(fsNode);
        Assert.NotNull(fullscreen);
        Assert.NotNull(fullscreen!.View);
        Assert.NotNull(fullscreen.View!.CurrentContext);
        Assert.NotSame(parentSelection, fullscreen.View.CurrentContext!.Selection);

        var fsBackdrop = host.FindBySlot("streammark-block-overlay");
        Assert.NotNull(fsBackdrop);
        Assert.Equal("fullscreen", fsBackdrop!.GetAttribute("data-mode"));

        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        }

        host.KeyDown(fsBackdrop, "Escape");
        Assert.True(fullscreen.IsClosed);
        Assert.Equal(1, closedCount);
        fullscreen.Close();
        Assert.Equal(1, closedCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StreamMarkTheme_ProvidesPresetsResourceKeys_AndSyncsWithArcTheme()
    {
        var lightStyle1 = StreamMarkTheme.Light.ToMarkdownStyle();
        var lightStyle2 = StreamMarkTheme.Light.ToMarkdownStyle();
        var darkStyle = StreamMarkTheme.Dark.ToMarkdownStyle();

        Assert.Same(lightStyle1, lightStyle2);
        Assert.False(lightStyle1.IsDark);
        Assert.True(darkStyle.IsDark);
        Assert.NotEqual(lightStyle1.CodeBackgroundColor, darkStyle.CodeBackgroundColor);

        var resources = StreamMarkTheme.Dark.ToResourceDictionary();
        Assert.True(resources.ContainsKey(MarkdownResourceKeys.Foreground));
        Assert.True(resources.ContainsKey(MarkdownResourceKeys.CodeBackground));
        Assert.True(resources.ContainsKey(MarkdownResourceKeys.MonospaceFontFamily));
        Assert.True(resources.ContainsKey(MarkdownResourceKeys.CornerRadius));

        var cssVars = StreamMarkTheme.Dark.ToCssVariables();
        Assert.True(cssVars.ContainsKey("--md-foreground"));
        Assert.True(cssVars.ContainsKey("--md-code-background"));
        Assert.True(cssVars.ContainsKey("--md-corner-radius"));

        // Verify ArcTheme linkage & live subscription
        var received = new List<StreamMarkTheme>();
        try
        {
            ArcTheme.Apply(ArcThemeState.Default);
            using (var sub = StreamMarkTheme.BindToArcTheme(t => received.Add(t), invokeImmediately: true))
            {
                Assert.Single(received);
                Assert.False(received[0].IsDark);

                ArcTheme.Apply(t => t.Dark(true).Accent(ArcAccentPreset.Blue));
                Assert.Equal(2, received.Count);
                Assert.True(received[1].IsDark);
            }

            // Disposed subscription no longer fires
            ArcTheme.Apply(t => t.Light());
            Assert.Equal(2, received.Count);

            // StreamMarkThemeScope reactively follows ArcTheme inside a mounted MarkdownView
            using var host = new ArcTestHost(width: 640f, height: 320f);
            host.Mount(new StreamMarkThemeScope
            {
                FollowArcTheme = true,
                Child = new MarkdownView
                {
                    Markdown = "# Theme Sync\n\n`code` and [link](https://awaui.com)",
                },
            });

            using var lightBmp = host.RenderBitmap(Color.FromRgb(0x80, 0x80, 0x80));
            ArcTheme.Apply(t => t.Dark(true));
            host.Frame();
            using var darkBmp = host.RenderBitmap(Color.FromRgb(0x80, 0x80, 0x80));

            Assert.True(ArcTestHost.CountDifferentPixels(lightBmp, darkBmp) > 50);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            ArcTheme.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void ArcFonts_LoadsAllEmbeddedOpenTypeAssets_AndOflLicenses()
    {
        Assert.Equal(4, ArcFonts.AllAssets.Count);
        Assert.Equal(2, ArcFonts.GeistAssets.Count);
        Assert.Equal(2, ArcFonts.GeistMonoAssets.Count);
        Assert.Equal(3, ArcPixelFonts.Assets.Count);

        foreach (var asset in ArcFonts.AllAssets.Concat(ArcPixelFonts.Assets))
        {
            var bytes = asset.GetBytes();
            Assert.True(bytes.Length > 10_000, $"Expected non-trivial TTF payload for {asset.ResourceName}, got {bytes.Length} bytes");

            // Valid SFNT header: TrueType (0x00010000) or OpenType CFF ('OTTO')
            var span = bytes.Span;
            var isTtf = span[0] == 0x00 && span[1] == 0x01 && span[2] == 0x00 && span[3] == 0x00;
            var isOtf = span[0] == (byte)'O' && span[1] == (byte)'T' && span[2] == (byte)'T' && span[3] == (byte)'O';
            Assert.True(isTtf || isOtf, $"Unexpected SFNT signature for {asset.ResourceName}");

            var face = asset.LoadFace();
            Assert.NotNull(face);
            Assert.True(face.TryGetGlyph('A', out var glyphA) && glyphA != 0, $"Missing glyph 'A' in {asset.ResourceName}");
            Assert.True(face.TryGetGlyph('0', out var glyph0) && glyph0 != 0, $"Missing glyph '0' in {asset.ResourceName}");

            var license = asset.ReadLicenseText();
            Assert.Contains("SIL OPEN FONT LICENSE", license, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("Version 1.1", ArcFonts.GeistLicenseText, StringComparison.Ordinal);
        Assert.Contains("Silkscreen", ArcPixelFonts.SilkscreenLicenseText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("VT323", ArcPixelFonts.Vt323LicenseText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ArcFonts_RegistersIdempotentlyIntoAwAUIFontManagerTextEngineAndThemeBuilder()
    {
        var collection = new FontCollection();
        Assert.False(collection.HasArcFonts());
        Assert.False(collection.HasArcPixelFonts());

        // First registration adds Geist (2) + Geist Mono (2) = 4 faces
        collection.UseArcFonts();
        Assert.True(collection.HasArcFonts());
        Assert.False(collection.HasArcPixelFonts());
        var countAfterGeist = collection.Count;
        Assert.Equal(4, countAfterGeist);

        // Second call is idempotent
        collection.UseArcFonts();
        Assert.Equal(countAfterGeist, collection.Count);

        var geistRegular = collection.Match(new FontQuery([ArcFonts.GeistFamily], FontWeight.Normal, FontStyle.Normal, FontStretch.Normal));
        var geistMedium = collection.Match(new FontQuery([ArcFonts.GeistFamily], FontWeight.Medium, FontStyle.Normal, FontStretch.Normal));
        var geistMono = collection.Match(new FontQuery([ArcFonts.GeistMonoFamily], FontWeight.Normal, FontStyle.Normal, FontStretch.Normal));

        Assert.IsType<OpenTypeFace>(geistRegular);
        Assert.IsType<OpenTypeFace>(geistMedium);
        Assert.IsType<OpenTypeFace>(geistMono);
        Assert.NotSame(geistRegular, geistMedium);

        // Pixel fonts registration is opt-in and idempotent (Silkscreen 2 + VT323 1 = 3 faces)
        collection.UseArcPixelFonts();
        Assert.True(collection.HasArcPixelFonts());
        Assert.Equal(7, collection.Count);

        collection.UseArcPixelFonts();
        Assert.Equal(7, collection.Count);

        var silkscreenRegular = collection.Match(new FontQuery([ArcFonts.SilkscreenFamily], FontWeight.Normal, FontStyle.Normal, FontStretch.Normal));
        var silkscreenBold = collection.Match(new FontQuery([ArcFonts.SilkscreenFamily], FontWeight.Bold, FontStyle.Normal, FontStretch.Normal));
        var vt323 = collection.Match(new FontQuery([ArcFonts.Vt323Family], FontWeight.Normal, FontStyle.Normal, FontStretch.Normal));

        Assert.IsType<OpenTypeFace>(silkscreenRegular);
        Assert.IsType<OpenTypeFace>(silkscreenBold);
        Assert.IsType<OpenTypeFace>(vt323);
        Assert.NotSame(silkscreenRegular, silkscreenBold);

        // TextEngine & RenderPipeline & UIRoot & ArcThemeBuilder extensions
        var engine = new DefaultTextEngine(new FontCollection()).UseArcFonts().UseArcPixelFonts();
        Assert.True(engine.Fonts.HasArcFonts());
        Assert.True(engine.Fonts.HasArcPixelFonts());

        var themeState = new ArcThemeBuilder().UseArcFonts().Build();
        Assert.Equal(ArcFonts.GeistFontStack, themeState.CssOverrides["--arc-font-body"]);
        Assert.Equal(ArcFonts.GeistMonoFontStack, themeState.CssOverrides["--arc-font-mono"]);

        var pixelThemeState = new ArcThemeBuilder().UseArcPixelFonts().Build();
        Assert.Equal(ArcFonts.PixelFontStack, pixelThemeState.CssOverrides["--arc-font-body"]);
        Assert.Equal(ArcFonts.PixelDisplayFontStack, pixelThemeState.CssOverrides["--arc-font-display"]);
    }
}
