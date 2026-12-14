using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class HoverStickyScrollAndPeekTests
{
    private sealed class FixedHoverProvider(string markdown) : ICodeEditorHoverProvider
    {
        public ValueTask<CodeEditorHover?> ProvideHoverAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<CodeEditorHover?>(new CodeEditorHover(markdown));
    }

    private sealed class FixedCodeLensProvider(int lineNumber, string title) : ICodeEditorCodeLensProvider
    {
        public ValueTask<IReadOnlyList<CodeEditorCodeLens>?> ProvideCodeLensesAsync(
            EditorDocument document,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CodeEditorCodeLens>?>(
            [
                new CodeEditorCodeLens(
                    new EditorRange(lineNumber, 1, lineNumber, 1),
                    new CodeEditorCommand("awacode.peekReferences", title)),
            ]);
    }

    private sealed class ConfigurableDefinitionProvider(Func<EditorDocument, EditorPosition, IReadOnlyList<CodeEditorLocationLink>> factory)
        : ICodeEditorDefinitionProvider
    {
        public ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideDefinitionAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CodeEditorLocationLink>?>(factory(document, position));
    }

    [Fact]
    public async Task ContentHover_MultiLineDebugCard_NeverCrushesVertically_RespectsStickyScroll_AndClampsLeftOfMinimap()
    {
        var lines = new List<string>
        {
            "namespace AwA.Code;",
            "",
            "public sealed class CodeApplication",
            "{",
            "    public override void OnFrameworkInitializationCompleted()",
            "    {",
        };
        for (var i = 1; i <= 26; i++)
        {
            lines.Add($"        var desktopLifetime_{i:D2} = ApplicationLifetime as AwAUI.UI.DesktopApplicationLifetime; // col padding to test near-minimap hover anchor");
        }
        lines.Add("    }");
        lines.Add("}");
        var source = string.Join("\n", lines);

        const string debugHoverMarkdown = """
            **调试求值** · `AwAUI.UI.DesktopApplicationLifetime`

            ```csharp
            AwAUI.UI.DesktopApplicationLifetime { MainWindow = MainWindow, ShutdownMode = OnMainWindowClose }
            ```

            - `MainWindow`: `AwA.Code.Shell.MainWindow` (active, 1440x900)
            - `Args`: `string[0]`
            - `ShutdownMode`: `AwAUI.UI.ShutdownMode.OnMainWindowClose`
            - `Windows`: `IReadOnlyList<Window>` (Count = 1)
            - `Dispatcher`: `AwAUI.Threading.MacOsDispatcher` (IsRunning = true)
            - `ExitCode`: `0`
            """;

        using var doc = new EditorDocument(new Uri("file:///workspace/Program.cs"), source, "csharp");
        using var hoverReg = doc.RegisterHoverProvider(new FixedHoverProvider(debugHoverMarkdown));

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            ShowMinimap = true,
            StickyScroll = true,
            StickyScrollMaxLineCount = 5,
            HoverEnabled = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();
        var sticky = editor!.GetContribution<StickyScrollController>(StickyScrollController.Id)!;

        // Scroll deep into OnFrameworkInitializationCompleted so 3 Sticky Scroll rows are pinned
        var scrollTop = editor.ViewModel!.ViewLayout.GetVerticalOffsetForLineNumber(12);
        editor.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = scrollTop }, ScrollType.Immediate);
        host.Frame();

        Assert.Equal(3, sticky.StickyLines.Count);
        Assert.True(sticky.VisibleHeight >= 3 * editor.Surface.LineHeight,
            $"Expected StickyScroll.VisibleHeight >= 3*LineHeight, got {sticky.VisibleHeight}");

        // 1. Hover near top right under Sticky Scroll (line 16, far-right column near minimap):
        //    spaceAbove < 120px because Sticky Scroll occupies top ~55px -> MUST flip BELOW and stay clear of Sticky Scroll AND Minimap!
        var line16 = editor.Model.GetLineContent(16);
        var farRightCol = Math.Max(1, line16.Length - 10);
        await editor.ShowHoverAsync(new EditorPosition(16, farRightCol));
        host.Frame();

        var hoverEl = host.FindBySlot("code-editor-hover");
        Assert.NotNull(hoverEl);
        Assert.Equal("below", hoverEl!.GetAttribute("data-placement"));

        var hoverRect = hoverEl.GetBoundingClientRect();
        var stickyEl = host.FindBySlot("arc-sticky-scroll")!;
        var stickyRect = stickyEl.GetBoundingClientRect();

        // Proves the ~22px vertical crush bug is completely fixed
        Assert.True(hoverRect.Height >= 80f,
            $"Expected unclipped multi-line hover height >= 80px (not crushed to ~22px), got {hoverRect.Height}px");

        // Must never collide with Sticky Scroll header
        Assert.True(hoverRect.Top >= stickyRect.Bottom - 1f,
            $"Hover card (top={hoverRect.Top}) must sit below Sticky Scroll (bottom={stickyRect.Bottom})");

        // Must clamp left of Minimap + Overview ruler (never overflowing across Minimap)
        var minimapLeft = editorRect.Right - (float)(editor.Surface.MinimapWidth + editor.Surface.OverviewWidth);
        Assert.True(hoverRect.Right <= minimapLeft + 1f,
            $"Hover card (right={hoverRect.Right}) must stay left of Minimap (left={minimapLeft})");
        Assert.True(hoverRect.Width <= 482f,
            $"Hover card width ({hoverRect.Width}) must respect maxCardW <= 480px");

        // Render bitmap cleanly with zero CSS/layout diagnostics
        using (var bmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        }

        // 2. Hover lower down (line 26, plenty of spaceAbove below Sticky Scroll): places ABOVE and still clears Sticky Scroll & unclipped >= 80px
        await editor.ShowHoverAsync(new EditorPosition(26, 20));
        host.Frame();

        var aboveHoverEl = host.FindBySlot("code-editor-hover");
        Assert.NotNull(aboveHoverEl);
        Assert.Equal("above", aboveHoverEl!.GetAttribute("data-placement"));
        var aboveRect = aboveHoverEl.GetBoundingClientRect();
        Assert.True(aboveRect.Height >= 80f,
            $"Expected above-placed multi-line hover height >= 80px, got {aboveRect.Height}px");
        Assert.True(aboveRect.Top >= stickyRect.Bottom - 1f,
            $"Above-placed hover card (top={aboveRect.Top}) must never collide with Sticky Scroll (bottom={stickyRect.Bottom})");

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task StickyScroll_FixedPointConvergence_DropsClosedInitializeInTransitionZoneBeforeOnFrameworkInitializationCompleted()
    {
        const string programCs = """
            using System;
            using AwAUI;

            namespace AwA.Code;

            public sealed class CodeApplication : Application
            {
                public override void Initialize()
                {
                    base.Initialize();
                    LoadTheme();
                    RegisterServices();
                    SetupKeybindings();
                    ConfigureLogging();
                    ApplyDefaults();
                }

                public override void OnFrameworkInitializationCompleted()
                {
                    var lifetime = ApplicationLifetime;
                    var w1 = 1;
                    var w2 = 2;
                    var w3 = 3;
                    var w4 = 4;
                    var w5 = 5;
                    var w6 = 6;
                    var w7 = 7;
                    var w8 = 8;
                    var w9 = 9;
                    var w10 = 10;
                    var w11 = 11;
                    var w12 = 12;
                    var w13 = 13;
                    var w14 = 14;
                    var w15 = 15;
                    var w16 = 16;
                }
            }
            """;

        using var doc = new EditorDocument(new Uri("file:///workspace/Program.cs"), programCs, "csharp");
        // Line 18 is `public override void OnFrameworkInitializationCompleted()`
        using var lensReg = doc.RegisterCodeLensProvider(new FixedCodeLensProvider(18, "1 个引用"));

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            ShowCodeLens = true,
            ShowMinimap = true,
            StickyScroll = true,
            StickyScrollMaxLineCount = 5,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        await editor!.RefreshCodeLensesAsync();
        host.Frame();
        Assert.Equal(1, editor.CodeLensCount);

        var sticky = editor.GetContribution<StickyScrollController>(StickyScrollController.Id)!;
        var layout = editor.ViewModel!.ViewLayout;

        // 1. Deep inside Initialize() (scrollTop at line 11): namespace (4), class (6), Initialize (8) are all enclosing
        layout.SetScrollPosition(new NewScrollPosition { ScrollTop = layout.GetVerticalOffsetForLineNumber(11) }, ScrollType.Immediate);
        host.Frame();
        Assert.Equal(3, sticky.StickyLines.Count);
        Assert.Equal(4, sticky.StickyLines[0].LineNumber);
        Assert.Equal(6, sticky.StickyLines[1].LineNumber);
        Assert.Equal(8, sticky.StickyLines[2].LineNumber);
        Assert.Contains("Initialize", sticky.StickyLines[2].Text, StringComparison.Ordinal);

        // 2. Transition zone: scrollTop is STILL inside Initialize() (lines 14 & 15, right before line 16 `}`),
        //    so scrollTop + 3*LineHeight reaches/passes `}` (line 16) and the CodeLens / OnFrameworkInitializationCompleted (line 18).
        //    Fixed-point convergence MUST immediately drop Initialize() so ONLY namespace (4) + class (6) remain pinned!
        foreach (var transitionLine in new[] { 14, 15, 16, 17 })
        {
            layout.SetScrollPosition(new NewScrollPosition { ScrollTop = layout.GetVerticalOffsetForLineNumber(transitionLine) }, ScrollType.Immediate);
            host.Frame();

            Assert.Equal(2, sticky.StickyLines.Count);
            Assert.Equal(4, sticky.StickyLines[0].LineNumber);
            Assert.Equal("namespace AwA.Code;", sticky.StickyLines[0].Text);
            Assert.Equal(6, sticky.StickyLines[1].LineNumber);
            Assert.Equal("public sealed class CodeApplication : Application", sticky.StickyLines[1].Text);
            Assert.DoesNotContain(sticky.StickyLines, l => l.Text.Contains("Initialize()", StringComparison.Ordinal));
            Assert.Equal(2 * editor.Surface.LineHeight + 1.0, sticky.VisibleHeight, precision: 3);
        }

        // 3. Once scrolled inside OnFrameworkInitializationCompleted() (line 21), sticky pins namespace (4), class (6), OnFrameworkInitializationCompleted (18)
        layout.SetScrollPosition(new NewScrollPosition { ScrollTop = layout.GetVerticalOffsetForLineNumber(21) }, ScrollType.Immediate);
        host.Frame();
        Assert.Equal(3, sticky.StickyLines.Count);
        Assert.Equal(4, sticky.StickyLines[0].LineNumber);
        Assert.Equal(6, sticky.StickyLines[1].LineNumber);
        Assert.Equal(18, sticky.StickyLines[2].LineNumber);
        Assert.Contains("OnFrameworkInitializationCompleted", sticky.StickyLines[2].Text, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task OnPeekLocations_HostHookFiresOnPeekAndMultiTarget_SuppressesBuiltInWhenHandled_AndFallsBackToTwoPaneSplit()
    {
        const string source = """
            public interface IService
            {
                void Execute();
            }

            public sealed class AlphaService : IService
            {
                public void Execute() { }
            }

            public sealed class BetaService : IService
            {
                public void Execute() { }
            }

            public sealed class Caller
            {
                public void Run(IService svc) => svc.Execute();
            }
            """;

        var currentUri = new Uri("file:///workspace/Services.cs");
        var externalUri = new Uri("file:///workspace/ExternalService.cs");
        using var doc = new EditorDocument(currentUri, source, "csharp");

        var singleResult = new CodeEditorLocationLink[]
        {
            new(currentUri, new EditorRange(8, 17, 8, 24)),
        };
        var multiResults = new CodeEditorLocationLink[]
        {
            new(currentUri, new EditorRange(8, 17, 8, 24)),
            new(currentUri, new EditorRange(13, 17, 13, 24)),
            new(externalUri, new EditorRange(22, 5, 22, 20)),
        };

        var returnMultiple = false;
        using var defReg = doc.RegisterDefinitionProvider(new ConfigurableDefinitionProvider(
            (_, _) => returnMultiple ? multiResults : singleResult));

        var peekCalls = new List<(string Title, EditorPosition Anchor, IReadOnlyList<CodeEditorLocationLink> Locations)>();
        var suppressBuiltIn = true;
        var navigated = new List<CodeEditorLocationLink>();
        var dummyState = new State<int>(0);
        CodeEditor? editor = null;

        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(() => new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            ShowMinimap = true,
            TabSize = 4 + dummyState.Value, // forces AdoptProps when dummyState changes
            OnNavigateLocation = link =>
            {
                navigated.Add(link);
                return Task.FromResult(true);
            },
            OnPeekLocations = (title, anchor, locations) =>
            {
                peekCalls.Add((title, anchor, locations));
                return Task.FromResult(suppressBuiltIn);
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var navCtrl = editor!.GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)!;
        var anchorPos = new EditorPosition(18, 42);
        editor.SetPosition(anchorPos);

        // Trigger AdoptProps to verify OnPeekLocations is preserved across prop adoption
        dummyState.Value = 2;
        host.Frame();

        // 1. GoToDefinitionAsync(peek: true) with single target -> fires OnPeekLocations, suppresses built-in overlay
        returnMultiple = false;
        await editor.GoToDefinitionAsync(peek: true);
        host.Frame();

        Assert.Single(peekCalls);
        Assert.Equal("Definitions", peekCalls[0].Title);
        Assert.Equal(anchorPos, peekCalls[0].Anchor);
        Assert.Single(peekCalls[0].Locations);
        Assert.Equal(8, peekCalls[0].Locations[0].Range.StartLineNumber);
        Assert.False(navCtrl.IsPeekOpen);
        Assert.Null(host.FindBySlot("code-editor-peek"));

        // 2. GoToDefinitionAsync(peek: false) with multiple targets -> fires OnPeekLocations, suppresses built-in overlay
        returnMultiple = true;
        await editor.GoToDefinitionAsync(peek: false);
        host.Frame();

        Assert.Equal(2, peekCalls.Count);
        Assert.Equal("Definitions", peekCalls[1].Title);
        Assert.Equal(anchorPos, peekCalls[1].Anchor);
        Assert.Equal(3, peekCalls[1].Locations.Count);
        Assert.False(navCtrl.IsPeekOpen);
        Assert.Null(host.FindBySlot("code-editor-peek"));

        // 3. Single target with peek: false -> navigates directly without firing OnPeekLocations
        returnMultiple = false;
        await editor.GoToDefinitionAsync(peek: false);
        host.Frame();
        Assert.Equal(2, peekCalls.Count);
        Assert.Single(navigated);

        // 4. When OnPeekLocations returns false -> falls back to upgraded 2-pane built-in Peek overlay
        returnMultiple = true;
        suppressBuiltIn = false;
        await editor.GoToDefinitionAsync(peek: false);
        host.Frame();

        Assert.Equal(3, peekCalls.Count);
        Assert.True(navCtrl.IsPeekOpen);

        var peekOverlay = host.FindBySlot("code-editor-peek");
        var previewPane = host.FindBySlot("code-editor-peek-preview");
        var listPane = host.FindBySlot("code-editor-peek-list");
        var fileGroups = host.FindAllBySlot("code-editor-peek-file-group");
        var badges = host.FindAllBySlot("code-editor-peek-count-badge");
        var items = host.FindAllBySlot("code-editor-peek-item");

        Assert.NotNull(peekOverlay);
        Assert.NotNull(previewPane);
        Assert.NotNull(listPane);
        Assert.Equal(2, fileGroups.Count); // Services.cs (2) + ExternalService.cs (1)
        Assert.Equal(2, badges.Count);
        Assert.Equal(3, items.Count);

        // 2-pane split layout: preview pane sits strictly left of list pane, both have non-trivial dimensions
        var previewRect = previewPane!.GetBoundingClientRect();
        var listRect = listPane!.GetBoundingClientRect();
        Assert.True(previewRect.Width > 120f && previewRect.Height > 80f,
            $"Expected visible preview pane, got {previewRect.Width}x{previewRect.Height}");
        Assert.True(listRect.Width > 120f && listRect.Height > 80f,
            $"Expected visible list pane, got {listRect.Width}x{listRect.Height}");
        Assert.True(previewRect.Right <= listRect.Left + 2f,
            $"Expected left preview pane ({previewRect.Right}) beside right list pane ({listRect.Left})");

        // Clicking an unselected item updates selection/preview; clicking again jumps via OnNavigateLocation
        host.Click(items[2]);
        host.Frame();
        Assert.Equal(2, navCtrl.SelectedIndex);
        Assert.True(navCtrl.IsPeekOpen);

        var updatedItems = host.FindAllBySlot("code-editor-peek-item");
        host.Click(updatedItems[2]);
        await Task.Delay(25);
        host.Frame();
        Assert.False(navCtrl.IsPeekOpen);
        Assert.Equal(2, navigated.Count);
        Assert.Equal(externalUri, navigated[^1].Uri);

        Assert.Empty(host.Diagnostics);
    }
}
