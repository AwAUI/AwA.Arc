using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Docs;
using AwA.Arc.Gallery.Shell;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class GalleryAiPreviewTests
{
    static GalleryAiPreviewTests() => new ArcGalleryApp().Initialize();

    private static TextEngine CreateGalleryTextEngine()
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        return new DefaultTextEngine(fonts);
    }

    private static GalleryEntry[] Entries => GalleryCatalog.AllComponents
        .Where(entry => entry.CategoryCode == "Special.Ai").ToArray();

    [Fact]
    public void EveryAiPageLinksToItsLiveExampleInBothLanguages()
    {
        var entries = Entries;
        Assert.Equal(51, entries.Length);
        foreach (var entry in entries)
        {
            var spec = ComponentDemoRegistry.Get(entry);
            Assert.True(spec.Examples[0].IsHero, entry.Slug);
            Assert.False(string.IsNullOrWhiteSpace(spec.Examples[0].Code), entry.Slug);
            foreach (string language in new[] { GalleryDocLanguages.EnUs, GalleryDocLanguages.ZhCn })
            {
                var doc = GalleryDocs.TryGet(entry, language);
                Assert.NotNull(doc);
                Assert.Equal(language, doc.ActualLanguage);
                var demos = doc.Blocks.OfType<DocDemoBlock>().ToArray();
                Assert.NotEmpty(demos);
                Assert.True(GalleryDocs.FindDemoIndex(spec, demos[0].Name) == 0,
                    $"{entry.Slug} ({language}) opens {demos[0].Name}");
                foreach (var demo in demos)
                    Assert.True(GalleryDocs.FindDemoIndex(spec, demo.Name) >= 0,
                        $"{entry.Slug} ({language}) missing {demo.Name}");
            }
        }
    }

    [Fact]
    public void AllLiveExamplesMountWithoutTheEditorTakingSpace()
    {
        var engine = CreateGalleryTextEngine();
        int inset = 0;
        foreach (var entry in Entries)
        {
            using var host = new ArcTestHost(1380, 1400, textEngine: engine);
            host.Mount(new GalleryDemoView
            {
                Entry = entry,
                Section = ComponentDemoRegistry.Get(entry).Examples[0],
                Toasts = new ToastStore(),
            });
            host.AdvanceClock(160);
            var stage = host.FindBySlot("gallery-preview-stage")!;
            Assert.NotNull(host.FindBySlot("gallery-ai-toolbar"));
            Assert.Null(host.FindBySlot("gallery-playground-panel"));
            Assert.Equal("false", stage.GetAttribute("data-phone"));
            if (stage.GetAttribute("data-arc-preview") == "v2") inset++;
            else Assert.Equal("v1", stage.GetAttribute("data-arc-preview"));
            Assert.True(stage.GetBoundingClientRect().Height >= 520, entry.Slug);
            Assert.True(stage.Children[0].GetBoundingClientRect().Height > 0, entry.Slug);
            Assert.Empty(host.Diagnostics);
        }
        Assert.Equal(33, inset);
    }

    [Theory]
    [InlineData("referral-card", 304, 640)]
    [InlineData("referral-card", 310, 620)]
    [InlineData("referral-card", 335, 620)]
    [InlineData("referral-card", 336, 572)]
    [InlineData("referral-card", 421, 576)]
    [InlineData("referral-card", 471, 516)]
    [InlineData("upgrade-prompt", 274, 475)]
    [InlineData("upgrade-prompt", 275, 429)]
    [InlineData("upgrade-prompt", 304, 429)]
    [InlineData("upgrade-prompt", 335, 437)]
    [InlineData("upgrade-prompt", 410, 387)]
    public void LiveCardsRespectThePreviewWidthInGeist(string slug, int width, int height)
    {
        using var host = new ArcTestHost(width, 980, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug(slug)!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(800);
        var card = host.FindBySlot("arc-" + slug)!;
        Assert.Equal(width, card.GetBoundingClientRect().Width);
        Assert.Equal(height, card.GetBoundingClientRect().Height);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MobileNavigationRevealsCurrentEntryAndCanChangeExamplesAfterEscape()
    {
        using var host = new ArcTestHost(390, 810, textEngine: CreateGalleryTextEngine());
        host.Mount(new GalleryShell { InitialPage = "smart-form-fill" });

        void Settle()
        {
            for (int i = 0; i < 32; i++) host.AdvanceClock(20);
        }
        Element VisibleButton(string name) => host.FindAll(e => e.Tag == "button"
            && (e.GetAttribute("aria-label") == name || e.TextContent == name)
            && e.GetBoundingClientRect() is { Width: > 0, Height: > 0, Top: >= 0, Bottom: <= 810 })
            .First();
        void Open(string title)
        {
            host.Click(VisibleButton("Browse components"));
            Settle();
            var row = VisibleButton(title);
            Assert.Equal("page", row.GetAttribute("aria-current"));
            Assert.InRange(row.GetBoundingClientRect().Center.Y, 80, 730);
        }

        Settle();
        Open("Smart form fill");
        host.KeyDown(null, "Escape");
        Settle();
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill"));
        Open("Smart form fill");
        host.Click(VisibleButton("Enrich column"));
        Settle();
        Assert.NotNull(host.FindBySlot("arc-enrich-column"));
        Assert.Null(host.FindBySlot("arc-smart-form-fill"));
        Open("Enrich column");
        host.Click(VisibleButton("Smart form fill"));
        Settle();
        Assert.NotNull(host.FindBySlot("arc-smart-form-fill"));
        Assert.Null(host.FindBySlot("arc-enrich-column"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ExampleSelectorMovesKeyboardFocusAndReplacesTheLivePreview()
    {
        using var host = new ArcTestHost(599, 1050, textEngine: CreateGalleryTextEngine());
        var entry = GalleryCatalog.FindBySlug("code-suggestion")!;
        host.Mount(ComponentDemoRegistry.Get(entry).Examples[0].CreatePreview(new ToastStore()));
        host.AdvanceClock(200);

        Element Selected(string label)
        {
            var options = host.FindAllBySlot("arc-segmented-item");
            Assert.Equal(3, options.Count);
            var selected = Assert.Single(options, e => e.IsTabStop);
            Assert.Equal(label, selected.TextContent);
            Assert.Equal("true", selected.GetAttribute("aria-checked"));
            return selected;
        }

        var suggestion = Selected("Suggestion");
        var first = host.FindBySlot("arc-code-suggestion");
        Assert.NotNull(first);
        host.KeyDown(suggestion, "ArrowRight");
        host.AdvanceClock(360);
        Assert.Same(Selected("No changes"), host.Focused);
        var second = host.FindBySlot("arc-code-suggestion");
        Assert.NotNull(second);
        Assert.NotSame(first, second);
        host.KeyDown(null, "End");
        host.AdvanceClock(360);
        Assert.Same(Selected("Error"), host.Focused);
        host.KeyDown(null, "ArrowRight");
        host.AdvanceClock(360);
        Assert.Same(Selected("Suggestion"), host.Focused);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(1380, 705, 655)]
    [InlineData(390, 354, 304)]
    public void SmartFormFillUsesAvailableSpaceAndSupportsPhoneFullscreenAndCode(
        int windowWidth, int stageWidth, int contentWidth)
    {
        using var host = new ArcTestHost(windowWidth, 900, textEngine: CreateGalleryTextEngine());
        host.Mount(new GalleryShell { InitialPage = "smart-form-fill" });
        host.AdvanceClock(380);
        var stage = host.FindBySlot("gallery-preview-stage")!;
        var scroller = stage.GetScrollContainer()!;
        scroller.JumpTo(0, Math.Max(0, scroller.Offset.Y + stage.GetBoundingClientRect().Top - 133));
        host.Frame();
        Assert.Equal(stageWidth, stage.GetBoundingClientRect().Width, 1f);
        Assert.Equal(contentWidth, host.FindBySlot("arc-smart-form-fill")!.GetBoundingClientRect().Width, 1f);
        Assert.Null(host.FindBySlot("gallery-playground-panel"));
        var name = host.FindBySlot("arc-smart-form-fill-field-wrap-name")!.GetBoundingClientRect();
        var title = host.FindBySlot("arc-smart-form-fill-field-wrap-title")!.GetBoundingClientRect();
        if (windowWidth == 390) Assert.True(title.Top > name.Bottom);
        else Assert.True(name.Width >= 300 && title.Left > name.Right);

        Element Button(string label) => host.FindAll(e =>
            e.Tag == "button" && e.GetAttribute("aria-label") == label).First();
        void Press(string label)
        {
            host.Click(Button(label));
            host.AdvanceClock(480);
        }
        Press("Mobile");
        Assert.Equal("true", Button("Mobile").GetAttribute("aria-pressed"));
        Assert.NotNull(host.FindBySlot("gallery-phone-screen"));
        Press("Open fullscreen preview");
        Assert.NotNull(host.FindBySlot("gallery-fullscreen-preview"));
        Assert.Single(host.FindAllBySlot("gallery-phone-screen"));
        host.KeyDown(null, "Escape");
        host.AdvanceClock(480);
        Assert.Null(host.FindBySlot("gallery-fullscreen-preview"));
        Press("Fit");
        Assert.Null(host.FindBySlot("gallery-phone-screen"));
        Press("Open fullscreen preview");
        Press("Close fullscreen preview");
        Assert.Null(host.FindBySlot("gallery-fullscreen-preview"));

        Press("Playground");
        var panel = host.FindBySlot("gallery-playground-panel")!;
        var expanded = host.FindBySlot("gallery-preview-stage")!.GetBoundingClientRect();
        Assert.Equal(stageWidth, expanded.Width, 1f);
        Assert.True(panel.GetBoundingClientRect().Top >= expanded.Bottom);
        Press("Playground");
        Assert.Null(host.FindBySlot("gallery-playground-panel"));
        host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent == "Code").First());
        host.AdvanceClock(300);
        Assert.Contains("Demo.awaui", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        host.Click(host.FindAll(e => e.Tag == "button" && e.TextContent == "C#").First());
        host.AdvanceClock(300);
        Assert.Contains("Demo.cs", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }
}
