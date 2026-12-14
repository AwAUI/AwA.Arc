using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Threading;
using AwAUI.UI;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class HoverAndNavigationProviderRegistrationTests
{
    private static KeyModifiers PrimaryGoToModifier =>
        OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    private sealed class ManualUiDispatcher : IDispatcher
    {
        private readonly int _uiThreadId = Environment.CurrentManagedThreadId;
        private readonly ConcurrentQueue<Action> _queue = new();
        private readonly ManualResetEventSlim _workAvailable = new(false);
        private int _postedCount;

        public int PostedCount => Volatile.Read(ref _postedCount);

        public bool CheckAccess() => Environment.CurrentManagedThreadId == _uiThreadId;

        public void Post(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            _queue.Enqueue(action);
            Interlocked.Increment(ref _postedCount);
            _workAvailable.Set();
        }

        public bool WaitForPostedWork(TimeSpan timeout) => _workAvailable.Wait(timeout);

        public int Drain()
        {
            if (!CheckAccess())
            {
                throw new InvalidOperationException("Drain must be called on the UI thread.");
            }

            var executed = 0;
            while (_queue.TryDequeue(out var action))
            {
                action();
                executed++;
            }
            if (_queue.IsEmpty) _workAvailable.Reset();
            return executed;
        }

        public void DrainAndResetCount()
        {
            Drain();
            Interlocked.Exchange(ref _postedCount, 0);
        }
    }

    private sealed class PublicDemoHoverProvider : ICodeEditorHoverProvider
    {
        private readonly string _markdown;
        private readonly EditorRange? _range;
        private int _calls;

        public PublicDemoHoverProvider(string markdown, EditorRange? range = null)
        {
            _markdown = markdown;
            _range = range;
        }

        public int CallCount => Volatile.Read(ref _calls);
        public EditorPosition? LastPosition { get; private set; }

        public ValueTask<CodeEditorHover?> ProvideHoverAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            LastPosition = position;
            return ValueTask.FromResult<CodeEditorHover?>(new CodeEditorHover(_markdown, _range));
        }
    }

    private sealed class AsyncThreadPoolHoverProvider : ICodeEditorHoverProvider
    {
        private readonly IDispatcher _uiDispatcher;
        private readonly string _markdown;

        public AsyncThreadPoolHoverProvider(IDispatcher uiDispatcher, string markdown)
        {
            _uiDispatcher = uiDispatcher;
            _markdown = markdown;
        }

        public bool ResumedOffUiThread { get; private set; }

        public async ValueTask<CodeEditorHover?> ProvideHoverAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            await Task.Yield();
            await Task.Delay(5, cancellationToken).ConfigureAwait(false);
            ResumedOffUiThread = !_uiDispatcher.CheckAccess();
            return new CodeEditorHover(_markdown);
        }
    }

    private sealed class PublicDemoNavigationProviders :
        ICodeEditorDefinitionProvider,
        ICodeEditorTypeDefinitionProvider,
        ICodeEditorImplementationProvider,
        ICodeEditorDeclarationProvider,
        ICodeEditorReferenceProvider
    {
        private readonly Uri _targetUri;
        public int DefinitionCalls { get; private set; }
        public int TypeDefinitionCalls { get; private set; }
        public int ImplementationCalls { get; private set; }
        public int DeclarationCalls { get; private set; }
        public int ReferenceCalls { get; private set; }
        public bool? LastIncludeDeclaration { get; private set; }

        public PublicDemoNavigationProviders(Uri targetUri) => _targetUri = targetUri;

        public ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideDefinitionAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            DefinitionCalls++;
            var targetRange = new EditorRange(18, 5, 18, 22);
            return ValueTask.FromResult<IReadOnlyList<CodeEditorLocationLink>?>(
            [
                new CodeEditorLocationLink(
                    _targetUri,
                    targetRange,
                    OriginSelectionRange: new EditorRange(position.LineNumber, 16, position.LineNumber, 28),
                    TargetSelectionRange: new EditorRange(18, 9, 18, 21)),
            ]);
        }

        public ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideTypeDefinitionAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            TypeDefinitionCalls++;
            return ValueTask.FromResult<IReadOnlyList<CodeEditorLocationLink>?>(
            [
                new CodeEditorLocationLink(_targetUri, new EditorRange(4, 1, 4, 26)),
            ]);
        }

        public ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideImplementationAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            ImplementationCalls++;
            return ValueTask.FromResult<IReadOnlyList<CodeEditorLocationLink>?>(
            [
                new CodeEditorLocationLink(_targetUri, new EditorRange(42, 1, 42, 30)),
            ]);
        }

        public ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideDeclarationAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            DeclarationCalls++;
            return ValueTask.FromResult<IReadOnlyList<CodeEditorLocationLink>?>(
            [
                new CodeEditorLocationLink(document.Resource, new EditorRange(1, 1, 1, 18)),
            ]);
        }

        public ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideReferencesAsync(
            EditorDocument document,
            EditorPosition position,
            bool includeDeclaration,
            CancellationToken cancellationToken)
        {
            ReferenceCalls++;
            LastIncludeDeclaration = includeDeclaration;
            return ValueTask.FromResult<IReadOnlyList<CodeEditorLocationLink>?>(
            [
                new CodeEditorLocationLink(document.Resource, new EditorRange(5, 16, 5, 28)),
                new CodeEditorLocationLink(_targetUri, new EditorRange(18, 9, 18, 21)),
            ]);
        }
    }

    private sealed class AsyncThreadPoolDefinitionProvider : ICodeEditorDefinitionProvider
    {
        private readonly IDispatcher _uiDispatcher;
        private readonly CodeEditorLocationLink _link;

        public AsyncThreadPoolDefinitionProvider(IDispatcher uiDispatcher, CodeEditorLocationLink link)
        {
            _uiDispatcher = uiDispatcher;
            _link = link;
        }

        public bool ResumedOffUiThread { get; private set; }

        public async ValueTask<IReadOnlyList<CodeEditorLocationLink>?> ProvideDefinitionAsync(
            EditorDocument document,
            EditorPosition position,
            CancellationToken cancellationToken)
        {
            await Task.Yield();
            await Task.Delay(5, cancellationToken).ConfigureAwait(false);
            ResumedOffUiThread = !_uiDispatcher.CheckAccess();
            return [_link];
        }
    }

    private sealed class SingleCodeLensProvider(int lineNumber, string title) : ICodeEditorCodeLensProvider
    {
        public ValueTask<IReadOnlyList<CodeEditorCodeLens>?> ProvideCodeLensesAsync(
            EditorDocument document,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CodeEditorCodeLens>?>(
            [
                new CodeEditorCodeLens(
                    new EditorRange(lineNumber, 1, lineNumber, 1),
                    new CodeEditorCommand("demo.refs", title)),
            ]);
    }

    [Fact]
    public async Task RegisterHoverProvider_MouseMoveOpensRichMarkdownHover_DeduplicatesAndUnregistersCleanly()
    {
        const string source = """
            public sealed class OrderService
            {
                public int ComputeTotal(int count)
                {
                    var total = count * 10;
                    return total;
                }
            }
            """;

        using var doc = new EditorDocument(new Uri("file:///workspace/OrderService.cs"), source, "csharp");
        const string hoverMd = """
            ```csharp
            int total = 40;
            ```

            **调试求值**: `total` = `40`
            - 类型: `System.Int32`
            - 作用域: 局部变量
            """;

        var primaryProvider = new PublicDemoHoverProvider(hoverMd);
        var duplicateProvider = new PublicDemoHoverProvider("  " + hoverMd + "  ");
        var reg1 = doc.RegisterHoverProvider(primaryProvider);
        var reg2 = doc.RegisterHoverProvider(duplicateProvider);

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            HoverEnabled = true,
            HoverDelayMs = 200,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();

        // Move mouse over `total` on line 5 (1-based col ~15)
        var symbolPoint = new Point(
            (float)(editorRect.X + editor!.Surface.GetX(5, 15)),
            (float)(editorRect.Y + editor.Surface.GetY(5) + editor.Surface.LineHeight * 0.5));
        host.MoveTo(symbolPoint);
        host.AdvanceClock(250);
        await Task.Delay(25);
        host.Frame();

        Assert.True(editor.IsHoverOpen);
        Assert.Contains("int total = 40;", editor.HoverContentMarkdown, StringComparison.Ordinal);
        Assert.Contains("调试求值", editor.HoverContentMarkdown, StringComparison.Ordinal);
        // Duplicate markdown from second provider must be deduplicated (no horizontal separator emitted)
        Assert.DoesNotContain("\n\n---\n\n", editor.HoverContentMarkdown, StringComparison.Ordinal);
        Assert.Equal(1, primaryProvider.CallCount);
        Assert.Equal(1, duplicateProvider.CallCount);

        var hoverCard = host.FindBySlot("code-editor-hover");
        var hoverMarkdown = host.FindBySlot("code-editor-hover-markdown");
        var hoverCodeBlock = host.FindBySlot("code-editor-hover-codeblock");
        Assert.NotNull(hoverCard);
        Assert.NotNull(hoverMarkdown);
        Assert.NotNull(hoverCodeBlock);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);

        // Dispose both registrations: subsequent hover calls must NOT invoke either provider
        editor.HideHover();
        host.Frame();
        reg1.Dispose();
        reg2.Dispose();

        var callsBefore = primaryProvider.CallCount + duplicateProvider.CallCount;
        await editor.ShowHoverAsync(new EditorPosition(5, 15));
        host.Frame();
        Assert.False(editor.IsHoverOpen);
        Assert.Equal(callsBefore, primaryProvider.CallCount + duplicateProvider.CallCount);
    }

    [Fact]
    public void AsyncHoverProvider_ResumingOnThreadPool_MarshalsOverlayBackToCapturedUiDispatcher()
    {
        const string source = """
            public sealed class Counter
            {
                public int Value => 42;
            }
            """;

        var previousDispatcher = Reactive.CurrentThreadDispatcher;
        var uiDispatcher = new ManualUiDispatcher();
        Reactive.CurrentThreadDispatcher = uiDispatcher;
        try
        {
            using var doc = new EditorDocument(new Uri("file:///workspace/Counter.cs"), source, "csharp");
            var asyncProvider = new AsyncThreadPoolHoverProvider(
                uiDispatcher,
                "```csharp\npublic int Value { get; }\n```\n**调试求值**: `Value` = `42`");
            using var reg = doc.RegisterHoverProvider(asyncProvider);

            CodeEditor? editor = null;
            using var host = new ArcTestHost(width: 900f, height: 380f);
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor(doc)
            {
                UseVsCodeDarkModernPalette = true,
                HoverEnabled = true,
                HoverDelayMs = 150,
                OnReady = e => editor = e,
            });

            Assert.NotNull(editor);
            var editorEl = host.FindBySlot("arc-code-editor")!;
            var editorRect = editorEl.GetBoundingClientRect();

            // Drain any mount/tokenization work so we exclusively wait on the async hover continuation's Post
            uiDispatcher.DrainAndResetCount();

            // Move pointer over `Value` on line 3 (unfocused editor!) and advance past HoverDelayMs
            var valuePoint = new Point(
                (float)(editorRect.X + editor!.Surface.GetX(3, 18)),
                (float)(editorRect.Y + editor.Surface.GetY(3) + editor.Surface.LineHeight * 0.5));
            host.MoveTo(valuePoint);
            host.AdvanceClock(200);

            // Wait on UI thread for ThreadPool continuation to post the UI overlay update to uiDispatcher
            Assert.True(
                uiDispatcher.WaitForPostedWork(TimeSpan.FromSeconds(5)),
                "Expected async hover provider resuming on ThreadPool to post overlay update to captured UI dispatcher.");
            Assert.True(asyncProvider.ResumedOffUiThread);
            Assert.True(uiDispatcher.PostedCount > 0);

            // Drain UI dispatcher on UI thread and render
            Assert.True(uiDispatcher.Drain() > 0);
            host.Frame();

            Assert.True(editor.IsHoverOpen);
            Assert.Contains("public int Value", editor.HoverContentMarkdown, StringComparison.Ordinal);
            Assert.Contains("调试求值", editor.HoverContentMarkdown, StringComparison.Ordinal);
            Assert.NotNull(host.FindBySlot("code-editor-hover"));
            Assert.NotNull(host.FindBySlot("code-editor-hover-codeblock"));

            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 1000);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previousDispatcher;
        }
    }

    [Fact]
    public async Task RegisterNavigationProviders_CmdClickAndAllFiveNavApisWork_AndDisposeUnregistersCleanly()
    {
        const string source = """
            public sealed class Runner
            {
                public int Execute(int input)
                {
                    return ComputeTotal(input);
                }
            }
            """;

        var targetUri = new Uri("file:///workspace/Calculator.cs");
        using var doc = new EditorDocument(new Uri("file:///workspace/Runner.cs"), source, "csharp");
        var navProvider = new PublicDemoNavigationProviders(targetUri);

        var defReg = doc.RegisterDefinitionProvider(navProvider);
        var typeDefReg = doc.RegisterTypeDefinitionProvider(navProvider);
        var implReg = doc.RegisterImplementationProvider(navProvider);
        var declReg = doc.RegisterDeclarationProvider(navProvider);
        var refReg = doc.RegisterReferenceProvider(navProvider);

        var navigated = new List<CodeEditorLocationLink>();
        string? refsTitle = null;
        IReadOnlyList<CodeEditorLocationLink>? refsFound = null;
        CodeEditor? editor = null;

        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnNavigateLocation = link =>
            {
                navigated.Add(link);
                return Task.FromResult(true);
            },
            OnShowReferences = (title, links) =>
            {
                refsTitle = title;
                refsFound = links;
                return Task.FromResult(true);
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var editorRect = editorEl.GetBoundingClientRect();

        // 1. Cmd/Ctrl+Click on `ComputeTotal` on line 5 invokes public definition provider -> OnNavigateLocation
        var symbolPoint = new Point(
            (float)(editorRect.X + editor!.Surface.GetX(5, 20)),
            (float)(editorRect.Y + editor.Surface.GetY(5) + editor.Surface.LineHeight * 0.5));
        host.PointerDown(symbolPoint, PointerButtons.Left, PrimaryGoToModifier);
        host.PointerUp(symbolPoint, PointerButtons.Left, PrimaryGoToModifier);
        await Task.Delay(25);
        host.Frame();

        Assert.Single(navigated);
        Assert.Equal(targetUri, navigated[0].Uri);
        Assert.Equal(new EditorRange(18, 5, 18, 22), navigated[0].Range);
        Assert.Equal(new EditorRange(5, 16, 5, 28), navigated[0].OriginSelectionRange);
        Assert.Equal(new EditorRange(18, 9, 18, 21), navigated[0].TargetSelectionRange);

        // 2. Direct GoToDefinitionAsync, GoToTypeDefinitionAsync, GoToImplementationAsync, GoToDeclarationAsync, FindReferencesAsync
        editor.SetPosition(new EditorPosition(5, 20));
        await editor.GoToDefinitionAsync();
        Assert.Equal(2, navigated.Count);
        Assert.Equal(18, navigated[^1].Range.StartLineNumber);

        await editor.GoToTypeDefinitionAsync();
        Assert.Equal(3, navigated.Count);
        Assert.Equal(4, navigated[^1].Range.StartLineNumber);

        await editor.GoToImplementationAsync();
        Assert.Equal(4, navigated.Count);
        Assert.Equal(42, navigated[^1].Range.StartLineNumber);

        await editor.GoToDeclarationAsync();
        Assert.Equal(5, navigated.Count);
        Assert.Equal(doc.Resource, navigated[^1].Uri);
        Assert.Equal(1, navigated[^1].Range.StartLineNumber);

        await editor.FindReferencesAsync();
        host.Frame();
        Assert.Equal("References", refsTitle);
        Assert.NotNull(refsFound);
        Assert.Equal(2, refsFound!.Count);
        Assert.True(navProvider.LastIncludeDeclaration);

        // 3. Disposing all registrations cleanly unregisters every provider
        defReg.Dispose();
        typeDefReg.Dispose();
        implReg.Dispose();
        declReg.Dispose();
        refReg.Dispose();

        var defBefore = navProvider.DefinitionCalls;
        var typeBefore = navProvider.TypeDefinitionCalls;
        var implBefore = navProvider.ImplementationCalls;
        var declBefore = navProvider.DeclarationCalls;
        var refBefore = navProvider.ReferenceCalls;
        var navCountBefore = navigated.Count;

        await editor.GoToDefinitionAsync();
        await editor.GoToTypeDefinitionAsync();
        await editor.GoToImplementationAsync();
        await editor.GoToDeclarationAsync();
        await editor.FindReferencesAsync();

        Assert.Equal(defBefore, navProvider.DefinitionCalls);
        Assert.Equal(typeBefore, navProvider.TypeDefinitionCalls);
        Assert.Equal(implBefore, navProvider.ImplementationCalls);
        Assert.Equal(declBefore, navProvider.DeclarationCalls);
        Assert.Equal(refBefore, navProvider.ReferenceCalls);
        Assert.Equal(navCountBefore, navigated.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AsyncDefinitionProvider_ResumingOnThreadPool_MarshalsOnNavigateLocationToUiThread()
    {
        var previousDispatcher = Reactive.CurrentThreadDispatcher;
        var uiDispatcher = new ManualUiDispatcher();
        Reactive.CurrentThreadDispatcher = uiDispatcher;
        try
        {
            using var doc = new EditorDocument(new Uri("file:///workspace/Caller.cs"), "var v = Target();", "csharp");
            var expectedLink = new CodeEditorLocationLink(
                new Uri("file:///workspace/Target.cs"),
                new EditorRange(10, 1, 10, 12));
            var asyncDef = new AsyncThreadPoolDefinitionProvider(uiDispatcher, expectedLink);
            using var reg = doc.RegisterDefinitionProvider(asyncDef);

            var handlerRanOnUiThread = false;
            CodeEditorLocationLink? received = null;
            CodeEditor? editor = null;

            using var host = new ArcTestHost(width: 800f, height: 300f);
            host.Mount(new CodeEditor(doc)
            {
                OnNavigateLocation = link =>
                {
                    handlerRanOnUiThread = uiDispatcher.CheckAccess();
                    received = link;
                    return Task.FromResult(true);
                },
                OnReady = e => editor = e,
            });

            Assert.NotNull(editor);
            editor!.SetPosition(new EditorPosition(1, 10));
            // Drain any mount/tokenization work so we exclusively wait on GoToDefinition's UI dispatch
            uiDispatcher.DrainAndResetCount();
            var task = editor.GoToDefinitionAsync();

            Assert.True(uiDispatcher.WaitForPostedWork(TimeSpan.FromSeconds(5)));
            Assert.True(asyncDef.ResumedOffUiThread);
            Assert.True(uiDispatcher.PostedCount > 0);

            // Pump queued UI callbacks until task finishes (OnNavigateLocation + ClosePeek)
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            while (!task.IsCompleted && DateTime.UtcNow < deadline)
            {
                uiDispatcher.Drain();
                if (!task.IsCompleted) uiDispatcher.WaitForPostedWork(TimeSpan.FromMilliseconds(20));
            }
            uiDispatcher.Drain();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.True(handlerRanOnUiThread);
            Assert.Equal(expectedLink, received);
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previousDispatcher;
        }
    }

    [Fact]
    public async Task DocumentScopedProviders_NeverCrossFireBetweenDocuments_AndHitTestAccountsForCodeLensAndEmptyArea()
    {
        using var docA = new EditorDocument(new Uri("file:///workspace/Alpha.cs"), "class Alpha\n{\n    int Foo() => 1;\n}", "csharp");
        using var docB = new EditorDocument(new Uri("file:///workspace/Beta.cs"), "class Beta\n{\n    int Bar() => 2;\n}", "csharp");

        var hoverA = new PublicDemoHoverProvider("Alpha hover");
        var hoverB = new PublicDemoHoverProvider("Beta hover");
        using var regA = docA.RegisterHoverProvider(hoverA);
        using var regB = docB.RegisterHoverProvider(hoverB);
        using var lensA = docA.RegisterCodeLensProvider(new SingleCodeLensProvider(3, "2 个引用"));

        CodeEditor? editorA = null;
        CodeEditor? editorB = null;
        using var hostA = new ArcTestHost(width: 900f, height: 380f);
        hostA.Mount(new CodeEditor(docA)
        {
            ShowCodeLens = true,
            ShowMinimap = true,
            HoverEnabled = true,
            HoverDelayMs = 100,
            OnReady = e => editorA = e,
        });
        await editorA!.RefreshCodeLensesAsync();
        hostA.Frame();
        Assert.Equal(1, editorA.CodeLensCount);

        using var hostB = new ArcTestHost(width: 900f, height: 380f);
        hostB.Mount(new CodeEditor(docB)
        {
            HoverEnabled = true,
            HoverDelayMs = 100,
            OnReady = e => editorB = e,
        });

        // Hover on docB only fires hoverB (never hoverA)
        await editorB!.ShowHoverAsync(new EditorPosition(3, 10));
        hostB.Frame();
        Assert.Equal("Beta hover", editorB.HoverContentMarkdown);
        Assert.Equal(0, hoverA.CallCount);
        Assert.Equal(1, hoverB.CallCount);

        // Hover on docA line 3 AFTER CodeLens ViewZone offset accurately hits line 3 text
        var editorAEl = hostA.FindBySlot("arc-code-editor")!;
        var rectA = editorAEl.GetBoundingClientRect();
        var line3Y = editorA.Surface.GetY(3);
        var line2Bottom = editorA.Surface.GetY(2) + editorA.Surface.LineHeight;
        Assert.True(line3Y > line2Bottom + 4.0, "CodeLens ViewZone above line 3 should shift line 3 downward.");

        var fooPoint = new Point(
            (float)(rectA.X + editorA.Surface.GetX(3, 10)),
            (float)(rectA.Y + line3Y + editorA.Surface.LineHeight * 0.5));
        hostA.MoveTo(fooPoint);
        hostA.AdvanceClock(150);
        await Task.Delay(25);
        hostA.Frame();

        Assert.True(editorA.IsHoverOpen);
        Assert.Equal("Alpha hover", editorA.HoverContentMarkdown);
        Assert.Equal(3, hoverA.LastPosition?.LineNumber);
        Assert.Equal(1, hoverB.CallCount);

        // HitTest below last line -> ContentEmpty, HitTest over minimap -> Scrollbar
        var belowLastLineTarget = editorA.Surface.HitTest(new Point(
            (float)(editorA.Surface.GutterWidth + 24),
            (float)(editorA.Surface.GetY(4) + editorA.Surface.LineHeight * 3)));
        Assert.Equal(CodeEditorMouseTargetType.ContentEmpty, belowLastLineTarget.Type);

        var minimapTarget = editorA.Surface.HitTest(new Point(
            (float)(editorA.Surface.ViewportWidth - editorA.Surface.OverviewWidth - 10),
            (float)(editorA.Surface.GetY(1) + 5)));
        Assert.Equal(CodeEditorMouseTargetType.Scrollbar, minimapTarget.Type);
        Assert.Empty(hostA.Diagnostics);
        Assert.Empty(hostB.Diagnostics);
    }
}
