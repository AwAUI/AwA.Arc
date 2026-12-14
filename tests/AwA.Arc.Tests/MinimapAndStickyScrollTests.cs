using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class MinimapAndStickyScrollTests
{
    private static readonly Color DarkModernBg = Color.FromRgba(0x1F, 0x1F, 0x1F, 0xFF);
    private static readonly Color BlueKeyword = Color.FromRgba(0x56, 0x9C, 0xD6, 0xFF);
    private static readonly Color PurpleControl = Color.FromRgba(0xC5, 0x86, 0xC0, 0xFF);
    private static readonly Color TealType = Color.FromRgba(0x4E, 0xC9, 0xB0, 0xFF);
    private static readonly Color OrangeString = Color.FromRgba(0xCE, 0x91, 0x78, 0xFF);
    private static readonly Color GreenComment = Color.FromRgba(0x6A, 0x99, 0x55, 0xFF);
    private static readonly Color YellowFunction = Color.FromRgba(0xDC, 0xDC, 0xAA, 0xFF);

    private sealed class PublicWorkspaceCodeLensProvider : ICodeEditorCodeLensProvider
    {
        private Func<EditorDocument, IReadOnlyList<CodeEditorCodeLens>> _factory;

        public PublicWorkspaceCodeLensProvider(Func<EditorDocument, IReadOnlyList<CodeEditorCodeLens>> factory)
        {
            _factory = factory;
        }

        public event Action? Changed;

        public void Update(Func<EditorDocument, IReadOnlyList<CodeEditorCodeLens>> factory)
        {
            _factory = factory;
            Changed?.Invoke();
        }

        public ValueTask<IReadOnlyList<CodeEditorCodeLens>?> ProvideCodeLensesAsync(
            EditorDocument document,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CodeEditorCodeLens>?>(_factory(document));
    }

    private sealed class ReactiveCodeLensProvider : ICodeLensProvider
    {
        private Func<TextModel, IReadOnlyList<CodeLens>> _factory;

        public ReactiveCodeLensProvider(Func<TextModel, IReadOnlyList<CodeLens>> factory)
        {
            _factory = factory;
        }

        public event Action<ICodeLensProvider>? DidChange;

        public void Update(Func<TextModel, IReadOnlyList<CodeLens>> factory)
        {
            _factory = factory;
            DidChange?.Invoke(this);
        }

        public Task<CodeLensList?> ProvideCodeLenses(TextModel model, CancellationToken token) =>
            Task.FromResult<CodeLensList?>(new CodeLensList(_factory(model)));
    }

    [Fact]
    public void Minimap_CSharp_Markdown_TypeScript_ProducesDistinctDarkModernTokenColorsAndHonorsOptions()
    {
        const string csSample = """
            // Media backend registration
            public static class GalleryModules
            {
                public static string Label = "hello world";
                public static async Task<bool> RunAsync() => await Task.FromResult(true);
            }
            """;

        CodeEditor? csEditor = null;
        using (var host = new ArcTestHost(width: 960f, height: 480f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor
            {
                Text = csSample,
                LanguageId = "csharp",
                UseVsCodeDarkModernPalette = true,
                ShowMinimap = true,
                MinimapScale = 1,
                MinimapMaxColumn = 120,
                MinimapShowSlider = "always",
                MinimapRenderCharacters = true,
                OnReady = e => csEditor = e,
            });

            Assert.NotNull(csEditor);

            // C# minimap lines expose distinct Dark Modern colors: comment green, keyword blue, type teal, string orange, control purple
            var commentSegs = csEditor!.GetMinimapLineSegmentsForTesting(1);
            var classSegs = csEditor.GetMinimapLineSegmentsForTesting(2);
            var stringSegs = csEditor.GetMinimapLineSegmentsForTesting(4);
            var methodSegs = csEditor.GetMinimapLineSegmentsForTesting(5);

            Assert.Contains(commentSegs, s => s.Color == GreenComment);
            Assert.Contains(classSegs, s => s.Color == BlueKeyword);
            Assert.Contains(classSegs, s => s.Color == TealType);
            Assert.Contains(stringSegs, s => s.Color == OrangeString);
            Assert.Contains(methodSegs, s => s.Color == PurpleControl);
            Assert.Contains(methodSegs, s => s.Color == YellowFunction);

            var distinctColors = commentSegs.Concat(classSegs).Concat(stringSegs).Concat(methodSegs)
                .Select(static s => s.Color)
                .Distinct()
                .Count();
            Assert.True(distinctColors >= 5, $"Expected >= 5 distinct Dark Modern minimap colors for C#, got {distinctColors}");

            // MinimapRenderCharacters: true separates tokens across spaces; false merges single-space same-color runs (e.g. `public static class`)
            var charModeCount = classSegs.Count(s => s.Color == BlueKeyword);
            Assert.True(charModeCount >= 3, $"Expected >= 3 separated blue keyword runs in character mode, got {charModeCount}");
            csEditor.MinimapRenderCharacters = false;
            var blockModeSegs = csEditor.GetMinimapLineSegmentsForTesting(2);
            var blockModeCount = blockModeSegs.Count(s => s.Color == BlueKeyword);
            Assert.True(blockModeCount < charModeCount,
                $"Expected block mode to coalesce adjacent same-color words across single spaces ({blockModeCount} < {charModeCount})");
            csEditor.MinimapRenderCharacters = true;

            // MinimapScale scales width & clamps to 1..3
            var widthScale1 = csEditor.Surface.MinimapWidth;
            csEditor.MinimapScale = 2;
            Assert.Equal(2, csEditor.MinimapScale);
            Assert.True(csEditor.Surface.MinimapWidth > widthScale1);
            csEditor.MinimapScale = 99;
            Assert.Equal(3, csEditor.MinimapScale);
            csEditor.MinimapScale = 0;
            Assert.Equal(1, csEditor.MinimapScale);

            // MinimapMaxColumn caps rendered columns & clamps to 40..240
            csEditor.SetText("var longLine = \"" + new string('a', 150) + "\";");
            csEditor.MinimapMaxColumn = 40;
            Assert.Equal(40, csEditor.MinimapMaxColumn);
            var cappedSegs = csEditor.GetMinimapLineSegmentsForTesting(1);
            Assert.NotEmpty(cappedSegs);
            Assert.All(cappedSegs, s => Assert.True(s.EndCol <= 40, $"Expected EndCol <= 40, got {s.EndCol}"));
            csEditor.MinimapMaxColumn = 500;
            Assert.Equal(240, csEditor.MinimapMaxColumn);

            // MinimapShowSlider normalizes & renders cleanly in both "always" and "mouseover" modes
            csEditor.MinimapShowSlider = "mouseover";
            Assert.Equal("mouseover", csEditor.MinimapShowSlider);
            using (var bmpHoverOff = host.RenderBitmap(Color.Black))
            {
                Assert.True(ArcTestHost.CountNonColorPixels(bmpHoverOff, Color.Black) > 1000);
            }
            csEditor.MinimapShowSlider = "always";
            Assert.Equal("always", csEditor.MinimapShowSlider);

            // Diagnostic markers render onto minimap without errors
            csEditor.MarkerService.ChangeOne("diag", csEditor.Model.Uri,
            [
                new MarkerData { Severity = MarkerSeverity.Error, Message = "Err", StartLineNumber = 1, StartColumn = 1, EndLineNumber = 1, EndColumn = 5 },
            ]);
            using (var bmpMarkers = host.RenderBitmap(Color.Black))
            {
                Assert.True(ArcTestHost.CountNonColorPixels(bmpMarkers, Color.Black) > 1000);
            }

            // Token & theme change invalidation: switching from Dark Modern to Light updates resolved minimap colors
            csEditor.SetText(csSample);
            var darkKeywordColor = csEditor.GetMinimapLineSegmentsForTesting(2).First(s => s.StartCol == 0).Color;
            Assert.Equal(BlueKeyword, darkKeywordColor);

            csEditor.UseVsCodeDarkModernPalette = false;
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
            host.Frame();
            var lightKeywordColor = csEditor.GetMinimapLineSegmentsForTesting(2).First(s => s.StartCol == 0).Color;
            Assert.NotEqual(darkKeywordColor, lightKeywordColor);

            // Language change invalidates cached minimap colors
            csEditor.Model.SetLanguage("plaintext");
            host.Frame();
            var plainColors = csEditor.GetMinimapLineSegmentsForTesting(2).Select(static s => s.Color).Distinct().ToList();
            Assert.Single(plainColors);
            Assert.Empty(host.Diagnostics);
        }

        // Markdown & TypeScript distinct Dark Modern minimap colors
        const string mdSample = """
            # ArcGallery guide
            - Use `CodeEditor` with **Dark Modern**
            """;
        CodeEditor? mdEditor = null;
        using (var host = new ArcTestHost(width: 960f, height: 360f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor
            {
                Text = mdSample,
                LanguageId = "markdown",
                UseVsCodeDarkModernPalette = true,
                ShowMinimap = true,
                OnReady = e => mdEditor = e,
            });
            Assert.NotNull(mdEditor);
            var h1Segs = mdEditor!.GetMinimapLineSegmentsForTesting(1);
            var itemSegs = mdEditor.GetMinimapLineSegmentsForTesting(2);
            Assert.Contains(h1Segs, s => s.Color == BlueKeyword);
            Assert.Contains(itemSegs, s => s.Color == OrangeString);
            Assert.True(h1Segs.Concat(itemSegs).Select(static s => s.Color).Distinct().Count() >= 3);
            Assert.Empty(host.Diagnostics);
        }

        const string tsSample = """
            // compute value
            export async function compute(name: string): Promise<CalculationResult> {
                return await format("ok");
            }
            """;
        CodeEditor? tsEditor = null;
        using (var host = new ArcTestHost(width: 960f, height: 360f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor
            {
                Text = tsSample,
                LanguageId = "typescript",
                UseVsCodeDarkModernPalette = true,
                ShowMinimap = true,
                OnReady = e => tsEditor = e,
            });
            Assert.NotNull(tsEditor);
            var allTsColors = Enumerable.Range(1, 3)
                .SelectMany(ln => tsEditor!.GetMinimapLineSegmentsForTesting(ln))
                .Select(static s => s.Color)
                .Distinct()
                .ToList();
            Assert.Contains(GreenComment, allTsColors);
            Assert.Contains(PurpleControl, allTsColors);
            Assert.Contains(BlueKeyword, allTsColors);
            Assert.Contains(TealType, allTsColors);
            Assert.Contains(OrangeString, allTsColors);
            Assert.Contains(YellowFunction, allTsColors);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void StickyScroll_AllmanCSharp_SkipsBracesAndComments_PinsNamespaceAndDeclarations_FlushLeftOpaqueWithSyntaxColors()
    {
        const string sample = """
            using System;
            using System.Threading.Tasks;

            namespace TKCode.Arc.Gallery;

            /// <summary>Gallery runtime module hooks.</summary>
            public static class GalleryModules
            {
                private static Func<Task<bool>>? s_mediaBackend;
                private static Task<bool>? s_media;

                public static bool HelperMethod()
                {
                    var x = 1;
                    return x > 0;
                }

                /// <summary>Media backend factory.</summary>
                [Obsolete("demo")]
                public static Func<Task<bool>>? MediaBackend
                {
                    get => s_mediaBackend;
                    set
                    {
                        s_mediaBackend = value;
                        s_media = null;
                        // Filler lines to make document scrollable
                        var a = 1;
                        var b = 2;
                        var c = 3;
                        var d = 4;
                        var e = 5;
                        var f = 6;
                        var g = 7;
                        var h = 8;
                        var i = 9;
                        var j = 10;
                        var k = 11;
                        var l = 12;
                        var m = 13;
                        var n = 14;
                    }
                }
            }
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor
        {
            Text = sample,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            ShowLineNumbers = true,
            ShowMinimap = true,
            StickyScroll = true,
            StickyScrollMaxLineCount = 5,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var sticky = editor!.GetContribution<StickyScrollController>(StickyScrollController.Id);
        Assert.NotNull(sticky);

        // Scroll so `get => s_mediaBackend;` (line 22) is at the top of the viewport
        var targetTop = editor.ViewModel!.ViewLayout.GetVerticalOffsetForLineNumber(22);
        editor.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = targetTop }, ScrollType.Immediate);
        host.Frame();

        // Must pin namespace (4), class (7), and property (20) — NEVER `{`, `}`, `///`, or `[Obsolete]`
        Assert.Equal(3, sticky!.StickyLines.Count);
        Assert.Equal(4, sticky.StickyLines[0].LineNumber);
        Assert.Equal("namespace TKCode.Arc.Gallery;", sticky.StickyLines[0].Text);
        Assert.Equal(7, sticky.StickyLines[1].LineNumber);
        Assert.Equal("public static class GalleryModules", sticky.StickyLines[1].Text);
        Assert.Equal(20, sticky.StickyLines[2].LineNumber);
        Assert.Equal("    public static Func<Task<bool>>? MediaBackend", sticky.StickyLines[2].Text);

        // Inspect mounted sticky scroll overlay DOM
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var container = host.FindBySlot("arc-sticky-scroll");
        Assert.NotNull(container);
        var editorRect = editorEl.GetBoundingClientRect();
        var containerRect = container!.GetBoundingClientRect();

        // Opaque Dark Modern #1F1F1F surface, flush left, reserving minimap + overview ruler width on right
        Assert.Contains("background-color:#1F1F1F", container.InlineStyle ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.True(Math.Abs(containerRect.X - editorRect.X) < 1.5f,
            $"Expected sticky container flush-left with editor ({containerRect.X} vs {editorRect.X})");
        var expectedRightInset = editor.Surface.MinimapWidth + editor.Surface.OverviewWidth;
        var actualRightInset = editorRect.Right - containerRect.Right;
        Assert.True(Math.Abs(actualRightInset - expectedRightInset) < 2.0,
            $"Expected right inset ~{expectedRightInset}px (minimap+overview), got {actualRightInset}px");

        var rows = host.FindAllBySlot("arc-sticky-scroll-row");
        Assert.Equal(3, rows.Count);
        Assert.All(rows, row =>
        {
            Assert.Equal("div", row.Tag);
            var rowRect = row.GetBoundingClientRect();
            Assert.True(Math.Abs(rowRect.X - editorRect.X) < 1.5f, $"Row must sit flush-left ({rowRect.X} vs {editorRect.X})");
            Assert.True(Math.Abs(rowRect.Width - containerRect.Width) < 1.5f, $"Row must fill container width ({rowRect.Width} vs {containerRect.Width})");
        });

        // Line number cells match GutterWidth and code cells start at GutterWidth
        var lineNumCells = host.FindAllBySlot("arc-sticky-scroll-line-number");
        var codeCells = host.FindAllBySlot("arc-sticky-scroll-code");
        Assert.Equal(3, lineNumCells.Count);
        Assert.Equal(3, codeCells.Count);
        for (var i = 0; i < 3; i++)
        {
            var lnRect = lineNumCells[i].GetBoundingClientRect();
            var codeRect = codeCells[i].GetBoundingClientRect();
            Assert.True(Math.Abs(lnRect.Width - editor.Surface.GutterWidth) < 1.5,
                $"Sticky line-number cell width ({lnRect.Width}) must match GutterWidth ({editor.Surface.GutterWidth})");
            Assert.True(Math.Abs((codeRect.X - editorRect.X) - editor.Surface.GutterWidth) < 1.5,
                $"Sticky code cell must start at GutterWidth ({codeRect.X - editorRect.X} vs {editor.Surface.GutterWidth})");
        }

        // Syntax-highlighted tokens preserve leading indentation & distinct Dark Modern colors
        var tokenNodes = host.FindAllBySlot("arc-sticky-scroll-token");
        var tokenStyles = tokenNodes.Select(static n => n.InlineStyle ?? string.Empty).ToList();
        Assert.Contains(tokenStyles, s => s.Contains("#569CD6", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(tokenStyles, s => s.Contains("#4EC9B0", StringComparison.OrdinalIgnoreCase));

        var nsToken = tokenNodes.First(n => n is TextElement te && te.Content == "namespace");
        var mediaPublicToken = codeCells[2].Children
            .OfType<TextElement>()
            .First(te => te.Content is not null && te.Content.Contains("public", StringComparison.Ordinal));
        Assert.True(mediaPublicToken.GetBoundingClientRect().X > nsToken.GetBoundingClientRect().X + 8f,
            $"Expected indented MediaBackend token ({mediaPublicToken.GetBoundingClientRect().X}) to sit right of flush namespace token ({nsToken.GetBoundingClientRect().X})");

        // Headless render bitmap succeeds cleanly with 0 diagnostics
        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        }

        // Clicking a sticky scroll row navigates to that header line
        host.Click(rows[1]);
        Assert.Equal(7, editor.GetPosition()?.LineNumber);

        // Toggling StickyScroll off immediately removes the overlay, and toggling back on restores it
        editor.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = targetTop }, ScrollType.Immediate);
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-sticky-scroll"));

        editor.StickyScroll = false;
        host.Frame();
        Assert.Empty(sticky.StickyLines);
        Assert.Null(host.FindBySlot("arc-sticky-scroll"));

        editor.StickyScroll = true;
        host.Frame();
        Assert.Equal(3, sticky.StickyLines.Count);
        Assert.NotNull(host.FindBySlot("arc-sticky-scroll"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StickyScroll_SkipsClosedSiblingBlocksAndPreservesMarkdownHeadings()
    {
        const string mdDoc = """
            # Top Guide
                ## Nested Section
                    line 1
                    line 2
                    line 3
                    line 4
                    line 5
                    line 6
                    line 7
                    line 8
                    line 9
                    line 10
                    line 11
                    line 12
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 220f);
        host.Mount(new CodeEditor
        {
            Text = mdDoc,
            LanguageId = "markdown",
            UseVsCodeDarkModernPalette = true,
            StickyScroll = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var sticky = editor!.GetContribution<StickyScrollController>(StickyScrollController.Id)!;
        var scrollTop = editor.ViewModel!.ViewLayout.GetVerticalOffsetForLineNumber(6);
        editor.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = scrollTop }, ScrollType.Immediate);
        host.Frame();

        Assert.Equal(2, sticky.StickyLines.Count);
        Assert.Contains("# Top Guide", sticky.StickyLines[0].Text, StringComparison.Ordinal);
        Assert.Contains("## Nested Section", sticky.StickyLines[1].Text, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeLens_HonorsShowCodeLens_ReactsToProviderRegistrationAndChanges_IndentsAndExecutesOnClick()
    {
        const string sample = """
            namespace Demo;

            public interface IGalleryAssemblyLoader
            {
                Task<bool> LoadAsync(string name);
            }
            """;

        var showCodeLensState = new State<bool>(true);
        CodeEditor? editor = null;
        string? executedExternalCommandId = null;
        object? executedLocalArg = null;
        string? executedLocalCommandId = null;

        using var host = new ArcTestHost(width: 900f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(() => new CodeEditor
        {
            Text = sample,
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            ShowCodeLens = showCodeLensState.Value,
            ExternalCommandHandler = (cmd, _) =>
            {
                executedExternalCommandId = cmd.Id;
                return Task.FromResult(true);
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var lensCtrl = editor!.GetContribution<CodeLensController>(CodeLensController.Id);
        Assert.NotNull(lensCtrl);
        Assert.Equal(0, lensCtrl!.LensCount);
        Assert.Equal(0, lensCtrl.ZoneCount);

        editor.CommandsRegistry.RegisterCommand(new Command("demo.showRefs", (_, args) =>
        {
            executedLocalCommandId = "demo.showRefs";
            executedLocalArg = args.Length > 0 ? args[0] : null;
            return null;
        }));

        // Late-registering a CodeLens provider AFTER mount automatically triggers debounced refresh via DidChange!
        var provider = new ReactiveCodeLensProvider(_ =>
        [
            new CodeLens(new EditorRange(3, 1, 3, 1))
            {
                Command = new LanguageCommand("demo.showRefs", "6 references") { Arguments = ["IGalleryAssemblyLoader"] },
            },
            new CodeLens(new EditorRange(5, 5, 5, 5))
            {
                Command = new LanguageCommand("demo.showRefs", "4 references") { Arguments = ["LoadAsync"] },
            },
            new CodeLens(new EditorRange(5, 5, 5, 5))
            {
                Command = new LanguageCommand("external.runTest", "Run"),
            },
        ]);

        using var reg = editor.LanguageFeatures.CodeLensProvider.Register((LanguageSelector)"csharp", provider);
        host.AdvanceClock(100);
        await Task.Delay(25);
        host.Frame();

        Assert.Equal(3, lensCtrl.LensCount);
        Assert.Equal(2, lensCtrl.ZoneCount);

        // Indentation matches target declaration's leading indentation (line 3 -> 0px, line 5 -> 4 spaces)
        var line3Indent = lensCtrl.GetIndentOffsetPx(3);
        var line5Indent = lensCtrl.GetIndentOffsetPx(5);
        Assert.Equal(0, line3Indent);
        Assert.True(Math.Abs(line5Indent - 4 * editor.Surface.CharWidth) < 0.5,
            $"Expected line 5 CodeLens indent ~{4 * editor.Surface.CharWidth}px, got {line5Indent}px");

        // Render with CodeLens visible
        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        }

        // Clicking inside the CodeLens ViewZone above line 3 dispatches "demo.showRefs" with argument
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();
        var zones = editor.ViewModel!.ViewLayout.GetWhitespaceViewportData();
        Assert.Equal(2, zones.Length);
        var line3Zone = zones.Single(z => z.AfterLineNumber == 2);
        var line5Zone = zones.Single(z => z.AfterLineNumber == 4);
        Assert.Equal(18, line3Zone.Height);
        Assert.Equal(18, line5Zone.Height);

        var clickLine3Lens = new Point(
            (float)(editorRect.X + editor.Surface.GutterWidth + 12),
            (float)(editorRect.Y + line3Zone.VerticalOffset + line3Zone.Height * 0.5));
        host.ClickAt(clickLine3Lens);
        Assert.Equal("demo.showRefs", executedLocalCommandId);
        Assert.Equal("IGalleryAssemblyLoader", executedLocalArg);

        // Clicking the first lens ("4 references") on line 5 dispatches "demo.showRefs" with "LoadAsync"
        executedLocalCommandId = null;
        executedLocalArg = null;
        var clickLine5FirstLens = new Point(
            (float)(editorRect.X + editor.Surface.GutterWidth + line5Indent + 2 * editor.Surface.CharWidth),
            (float)(editorRect.Y + line5Zone.VerticalOffset + line5Zone.Height * 0.5));
        host.ClickAt(clickLine5FirstLens);
        Assert.Equal("demo.showRefs", executedLocalCommandId);
        Assert.Equal("LoadAsync", executedLocalArg);

        // Clicking the second lens ("Run") on line 5 dispatches via ExternalCommandHandler
        var clickLine5SecondLens = new Point(
            (float)(editorRect.X + editor.Surface.GutterWidth + line5Indent + 18 * editor.Surface.CharWidth),
            (float)(editorRect.Y + line5Zone.VerticalOffset + line5Zone.Height * 0.5));
        host.ClickAt(clickLine5SecondLens);
        Assert.Equal("external.runTest", executedExternalCommandId);

        // Clicking on code line 3 BELOW the CodeLens strip does NOT re-trigger CodeLens
        executedLocalCommandId = null;
        var clickLine3Code = new Point(
            (float)(editorRect.X + editor.Surface.GutterWidth + 12),
            (float)(editorRect.Y + editor.Surface.GetY(3) + editor.Surface.LineHeight * 0.5));
        host.ClickAt(clickLine3Code);
        Assert.Null(executedLocalCommandId);
        Assert.Equal(3, editor.GetPosition()?.LineNumber);

        // Provider-level DidChange refreshes lenses dynamically
        provider.Update(_ =>
        [
            new CodeLens(new EditorRange(3, 1, 3, 1))
            {
                Command = new LanguageCommand("demo.showRefs", "34 references") { Arguments = ["GalleryModules"] },
            },
        ]);
        host.AdvanceClock(100);
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(1, lensCtrl.LensCount);
        Assert.Equal(1, lensCtrl.ZoneCount);

        // Toggling ShowCodeLens off via AdoptProps immediately clears zones; toggling back on restores them
        showCodeLensState.Value = false;
        host.Frame();
        Assert.False(editor.ShowCodeLens);
        Assert.Equal(0, lensCtrl.LensCount);
        Assert.Equal(0, lensCtrl.ZoneCount);

        showCodeLensState.Value = true;
        await Task.Delay(25);
        host.Frame();
        Assert.True(editor.ShowCodeLens);
        Assert.Equal(1, lensCtrl.LensCount);
        Assert.Equal(1, lensCtrl.ZoneCount);

        // Direct imperative toggle also hides & restores immediately
        editor.ShowCodeLens = false;
        Assert.Equal(0, lensCtrl.LensCount);
        Assert.Equal(0, lensCtrl.ZoneCount);

        editor.ShowCodeLens = true;
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(1, lensCtrl.LensCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void EditorOptions_CursorStyle_CursorBlinking_RenderWhitespace_AdoptAndRenderCleanly()
    {
        var cursorStyle = new State<string>("line");
        var cursorBlinking = new State<string>("blink");
        var renderWhitespace = new State<string>("selection");
        var configEvents = 0;
        CodeEditor? editor = null;

        using var host = new ArcTestHost(width: 800f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(() => new CodeEditor
        {
            Text = "    var x = 1;  \n\treturn x; ",
            LanguageId = "csharp",
            UseVsCodeDarkModernPalette = true,
            CursorStyle = cursorStyle.Value,
            CursorBlinking = cursorBlinking.Value,
            RenderWhitespace = renderWhitespace.Value,
            OnReady = e =>
            {
                editor = e;
                e.DidChangeConfiguration += _ => configEvents++;
            },
        });

        Assert.NotNull(editor);
        editor!.FocusEditor();
        editor.SetSelection(new EditorSelection(1, 1, 1, 16));
        host.Frame();

        // Cycle every supported CursorStyle via AdoptProps
        foreach (var style in new[] { "block", "underline", "line-thin", "block-outline", "underline-thin", "line" })
        {
            cursorStyle.Value = style;
            host.Frame();
            Assert.Equal(style, editor.CursorStyle);
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        }

        // Invalid values fall back safely to canonical defaults
        editor.CursorStyle = "unknown-style";
        Assert.Equal("line", editor.CursorStyle);
        editor.CursorBlinking = "unknown-blink";
        Assert.Equal("blink", editor.CursorBlinking);
        editor.RenderWhitespace = "unknown-ws";
        Assert.Equal("selection", editor.RenderWhitespace);

        // Cycle every supported CursorBlinking mode
        foreach (var blink in new[] { "smooth", "phase", "expand", "solid", "blink" })
        {
            cursorBlinking.Value = blink;
            host.Frame();
            Assert.Equal(blink, editor.CursorBlinking);
            host.AdvanceClock(600);
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        }

        // Cycle every supported RenderWhitespace mode
        foreach (var ws in new[] { "none", "boundary", "trailing", "all", "selection" })
        {
            renderWhitespace.Value = ws;
            host.Frame();
            Assert.Equal(ws, editor.RenderWhitespace);
            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        }

        Assert.True(configEvents >= 12, $"Expected configuration change notifications for option updates, got {configEvents}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task PublicCodeLensApi_EditorDocumentRegistration_Refresh_ChangedEvent_ClickToExternalHandler_And_Dispose()
    {
        const string sample = """
            namespace Demo;

            public sealed class Greeter
            {
                public string Hello() => "hi";
            }
            """;

        using var document = new EditorDocument(new Uri("file:///workspace/Greeter.cs"), sample, "csharp");
        CodeEditor? editor = null;
        CodeEditorCommand? invokedCommand = null;

        using var host = new ArcTestHost(width: 900f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(document)
        {
            UseVsCodeDarkModernPalette = true,
            ShowCodeLens = true,
            ExternalCommandHandler = (cmd, _) =>
            {
                invokedCommand = cmd;
                return Task.FromResult(true);
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal(0, editor!.CodeLensCount);
        Assert.Empty(editor.GetVisibleCodeLenses());

        var provider = new PublicWorkspaceCodeLensProvider(doc =>
        [
            new CodeEditorCodeLens(
                new EditorRange(3, 1, 3, 1),
                new CodeEditorCommand("awacode.peekReferences", "3 references", [doc.Resource.ToString(), 3]),
                Id: "greeter-refs"),
            new CodeEditorCodeLens(
                new EditorRange(5, 5, 5, 5),
                new CodeEditorCommand("awacode.peekReferences", "1 reference", [doc.Resource.ToString(), 5]),
                Id: "hello-refs"),
        ]);

        var registration = document.RegisterCodeLensProvider(provider, "csharp");
        host.AdvanceClock(100);
        await Task.Delay(25);
        host.Frame();

        Assert.Equal(2, editor.CodeLensCount);
        var visible = editor.GetVisibleCodeLenses();
        Assert.Equal(2, visible.Count);
        Assert.Equal(3, visible[0].Range.StartLineNumber);
        Assert.Equal("3 references", visible[0].Command?.Title);
        Assert.Equal("greeter-refs", visible[0].Id);
        Assert.Equal(5, visible[1].Range.StartLineNumber);
        Assert.Equal("1 reference", visible[1].Command?.Title);

        // Clicking rendered CodeLens routes CodeEditorCommand (with Arguments) to ExternalCommandHandler
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();
        var zones = editor.ViewModel!.ViewLayout.GetWhitespaceViewportData();
        var classZone = zones.Single(z => z.AfterLineNumber == 2);
        host.ClickAt(new Point(
            (float)(editorRect.X + editor.Surface.GutterWidth + 10),
            (float)(editorRect.Y + classZone.VerticalOffset + classZone.Height * 0.5)));

        Assert.NotNull(invokedCommand);
        Assert.Equal("awacode.peekReferences", invokedCommand!.Id);
        Assert.Equal("3 references", invokedCommand.Title);
        Assert.Equal(2, invokedCommand.Arguments?.Count);
        Assert.Equal(3, invokedCommand.Arguments?[1]);

        // Provider Changed event triggers debounced refresh automatically
        provider.Update(doc =>
        [
            new CodeEditorCodeLens(
                new EditorRange(3, 1, 3, 1),
                new CodeEditorCommand("awacode.peekReferences", "7 references", [doc.Resource.ToString(), 3])),
        ]);
        host.AdvanceClock(100);
        await Task.Delay(25);
        host.Frame();

        Assert.Equal(1, editor.CodeLensCount);
        Assert.Equal("7 references", editor.GetVisibleCodeLenses().Single().Command?.Title);

        // Toggling ShowCodeLens hides lenses; re-enabling + RefreshCodeLensesAsync restores them
        editor.ShowCodeLens = false;
        Assert.Equal(0, editor.CodeLensCount);
        Assert.Empty(editor.GetVisibleCodeLenses());

        editor.ShowCodeLens = true;
        await editor.RefreshCodeLensesAsync();
        host.Frame();
        Assert.Equal(1, editor.CodeLensCount);

        // Disposing registration unsubscribes and removes lenses cleanly
        registration.Dispose();
        host.AdvanceClock(100);
        await Task.Delay(25);
        host.Frame();
        Assert.Equal(0, editor.CodeLensCount);
        Assert.Empty(editor.GetVisibleCodeLenses());
        Assert.Empty(host.Diagnostics);
    }
}
