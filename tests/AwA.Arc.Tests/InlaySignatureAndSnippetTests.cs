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
public sealed class InlaySignatureAndSnippetTests
{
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
            if (!CheckAccess()) throw new InvalidOperationException("Drain must run on UI thread.");
            var count = 0;
            while (_queue.TryDequeue(out var action))
            {
                action();
                count++;
            }
            if (_queue.IsEmpty) _workAvailable.Reset();
            return count;
        }

        public void DrainAndResetCount()
        {
            Drain();
            Interlocked.Exchange(ref _postedCount, 0);
        }
    }

    private sealed class DemoInlayHintsProvider : ICodeEditorInlayHintsProvider
    {
        private IReadOnlyList<CodeEditorInlayHint> _hints;
        private int _calls;

        public DemoInlayHintsProvider(IReadOnlyList<CodeEditorInlayHint> hints) => _hints = hints;

        public event Action? Changed;
        public int CallCount => Volatile.Read(ref _calls);

        public void UpdateHints(IReadOnlyList<CodeEditorInlayHint> hints)
        {
            _hints = hints;
            Changed?.Invoke();
        }

        public ValueTask<IReadOnlyList<CodeEditorInlayHint>?> ProvideInlayHintsAsync(
            EditorDocument document,
            EditorRange range,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            return ValueTask.FromResult<IReadOnlyList<CodeEditorInlayHint>?>(_hints);
        }
    }

    private sealed class AsyncThreadPoolInlayHintsProvider(IDispatcher uiDispatcher) : ICodeEditorInlayHintsProvider
    {
        public bool ResumedOffUiThread { get; private set; }

        public async ValueTask<IReadOnlyList<CodeEditorInlayHint>?> ProvideInlayHintsAsync(
            EditorDocument document,
            EditorRange range,
            CancellationToken cancellationToken)
        {
            await Task.Yield();
            await Task.Delay(5, cancellationToken).ConfigureAwait(false);
            ResumedOffUiThread = !uiDispatcher.CheckAccess();
            return
            [
                new CodeEditorInlayHint(new EditorPosition(1, 5), ": int", CodeEditorInlayHintKind.Type, PaddingLeft: true),
                new CodeEditorInlayHint(new EditorPosition(2, 9), "value:", CodeEditorInlayHintKind.Parameter, PaddingRight: true),
            ];
        }
    }

    private sealed class DemoSignatureHelpProvider : ICodeEditorSignatureHelpProvider
    {
        private int _calls;

        public IReadOnlyList<string> TriggerCharacters => ["("];
        public IReadOnlyList<string> RetriggerCharacters => [","];
        public int CallCount => Volatile.Read(ref _calls);
        public string? LastTriggerCharacter { get; private set; }
        public bool LastIsRetrigger { get; private set; }

        public ValueTask<CodeEditorSignatureHelp?> ProvideSignatureHelpAsync(
            EditorDocument document,
            EditorPosition position,
            string? triggerCharacter,
            bool isRetrigger,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            LastTriggerCharacter = triggerCharacter;
            LastIsRetrigger = isRetrigger;

            var activeParam = string.Equals(triggerCharacter, ",", StringComparison.Ordinal) ? 1 : 0;
            var sig1 = new CodeEditorSignatureInformation(
                Label: "int Compute(int count, double factor)",
                Documentation: "Computes a scaled total.",
                Parameters:
                [
                    new CodeEditorParameterInformation("int count", "Number of items."),
                    new CodeEditorParameterInformation("double factor", "Multiplier applied to count."),
                ]);
            var sig2 = new CodeEditorSignatureInformation(
                Label: "int Compute(int count, double factor, bool roundUp)",
                Documentation: "Computes a scaled total with optional rounding.",
                Parameters:
                [
                    new CodeEditorParameterInformation("int count", "Number of items."),
                    new CodeEditorParameterInformation("double factor", "Multiplier applied to count."),
                    new CodeEditorParameterInformation("bool roundUp", "Rounds the result up."),
                ]);

            return ValueTask.FromResult<CodeEditorSignatureHelp?>(
                new CodeEditorSignatureHelp([sig1, sig2], ActiveSignature: 0, ActiveParameter: activeParam));
        }
    }

    private sealed class AsyncThreadPoolSignatureHelpProvider(IDispatcher uiDispatcher) : ICodeEditorSignatureHelpProvider
    {
        public bool ResumedOffUiThread { get; private set; }

        public async ValueTask<CodeEditorSignatureHelp?> ProvideSignatureHelpAsync(
            EditorDocument document,
            EditorPosition position,
            string? triggerCharacter,
            bool isRetrigger,
            CancellationToken cancellationToken)
        {
            await Task.Yield();
            await Task.Delay(5, cancellationToken).ConfigureAwait(false);
            ResumedOffUiThread = !uiDispatcher.CheckAccess();
            return new CodeEditorSignatureHelp(
                Signatures:
                [
                    new CodeEditorSignatureInformation(
                        Label: "void Log(string message, int level)",
                        Documentation: "Writes a structured log entry.",
                        Parameters:
                        [
                            new CodeEditorParameterInformation("string message", "Message payload."),
                            new CodeEditorParameterInformation("int level", "Severity level."),
                        ]),
                ],
                ActiveSignature: 0,
                ActiveParameter: 1);
        }
    }

    private sealed class DemoSnippetCompletionProvider : ICodeEditorCompletionProvider
    {
        public string ProviderId => "demo.snippets";

        public ValueTask<IReadOnlyList<CodeEditorCompletionItem>?> ProvideCompletionsAsync(
            EditorDocument document,
            CodeEditorCompletionContext context,
            CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<CodeEditorCompletionItem>?>(
            [
                new CodeEditorCompletionItem
                {
                    Label = "prop",
                    Kind = CodeEditorCompletionKind.Snippet,
                    InsertText = "public ${1:string} ${2:Title} { get; set; }$0",
                    IsSnippet = true,
                    Preselect = true,
                    Detail = "Auto-implemented property",
                },
            ]);
    }

    [Fact]
    public async Task RegisterInlayHintsProvider_RefreshesOnMountChangedAndUnregistersCleanly()
    {
        using var doc = new EditorDocument(
            new Uri("file:///workspace/InlayDemo.cs"),
            "var count = Compute(42);\n",
            "csharp");

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal(0, editor!.InlayHintCount);

        var provider = new DemoInlayHintsProvider(
        [
            new CodeEditorInlayHint(new EditorPosition(1, 10), ": int", CodeEditorInlayHintKind.Type, PaddingLeft: true, Tooltip: "Inferred type"),
            new CodeEditorInlayHint(new EditorPosition(1, 21), "value:", CodeEditorInlayHintKind.Parameter, PaddingRight: true),
        ]);

        // Register AFTER mount -> registry DidChange triggers debounced refresh automatically
        var registration = doc.RegisterInlayHintsProvider(provider);
        host.AdvanceClock(60);
        await Task.Delay(20);
        host.Frame();

        Assert.Equal(2, editor.InlayHintCount);

        // Provider raises Changed -> controller refreshes automatically to 3 hints
        provider.UpdateHints(
        [
            new CodeEditorInlayHint(new EditorPosition(1, 10), ": int", CodeEditorInlayHintKind.Type, PaddingLeft: true),
            new CodeEditorInlayHint(new EditorPosition(1, 21), "value:", CodeEditorInlayHintKind.Parameter, PaddingRight: true),
            new CodeEditorInlayHint(new EditorPosition(1, 24), " // ok", CodeEditorInlayHintKind.Other),
        ]);
        host.AdvanceClock(60);
        await Task.Delay(20);
        host.Frame();
        Assert.Equal(3, editor.InlayHintCount);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        Assert.Empty(host.Diagnostics);

        // Disposing registration unregisters cleanly and clears hints
        var callsBeforeDispose = provider.CallCount;
        registration.Dispose();
        await editor.RefreshInlayHintsAsync();
        host.Frame();

        Assert.Equal(0, editor.InlayHintCount);
        Assert.Equal(callsBeforeDispose, provider.CallCount);
    }

    [Fact]
    public void AsyncInlayHintsProvider_ResumingOnThreadPool_MarshalsDecorationsBackToCapturedUiDispatcher()
    {
        var previousDispatcher = Reactive.CurrentThreadDispatcher;
        var uiDispatcher = new ManualUiDispatcher();
        Reactive.CurrentThreadDispatcher = uiDispatcher;
        try
        {
            using var doc = new EditorDocument(
                new Uri("file:///workspace/AsyncInlay.cs"),
                "var x = 1;\nCompute(x);\n",
                "csharp");
            var asyncProvider = new AsyncThreadPoolInlayHintsProvider(uiDispatcher);
            using var reg = doc.RegisterInlayHintsProvider(asyncProvider);

            CodeEditor? editor = null;
            using var host = new ArcTestHost(width: 800f, height: 300f);
            host.Mount(new CodeEditor(doc)
            {
                OnReady = e => editor = e,
            });

            Assert.NotNull(editor);
            uiDispatcher.DrainAndResetCount();

            var task = editor!.RefreshInlayHintsAsync();
            Assert.True(uiDispatcher.WaitForPostedWork(TimeSpan.FromSeconds(5)));
            Assert.True(asyncProvider.ResumedOffUiThread);
            Assert.True(uiDispatcher.PostedCount > 0);

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            while (!task.IsCompleted && DateTime.UtcNow < deadline)
            {
                uiDispatcher.Drain();
                if (!task.IsCompleted) uiDispatcher.WaitForPostedWork(TimeSpan.FromMilliseconds(20));
            }
            uiDispatcher.Drain();
            host.Frame();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.Equal(2, editor.InlayHintCount);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previousDispatcher;
        }
    }

    [Fact]
    public async Task RegisterSignatureHelpProvider_TriggerCharsOverloadNavigationEscapeAndDispose()
    {
        using var doc = new EditorDocument(
            new Uri("file:///workspace/SigHelp.cs"),
            "\n\n\n\nCompute",
            "csharp");
        var provider = new DemoSignatureHelpProvider();
        var registration = doc.RegisterSignatureHelpProvider(provider);

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        editor!.FocusEditor();
        editor.SetPosition(new EditorPosition(5, 8));
        host.Frame();

        // Typing '(' triggers signature help automatically with first parameter highlighted
        editor.TypeText("keyboard", "(");
        await Task.Delay(25);
        host.Frame();

        Assert.True(editor.IsParameterHintsOpen);
        Assert.Equal("(", provider.LastTriggerCharacter);
        Assert.False(provider.LastIsRetrigger);

        var popup = host.FindBySlot("code-editor-parameter-hints");
        var activeParam = host.FindBySlot("code-editor-parameter-hints-active-param");
        var pager = host.FindBySlot("code-editor-parameter-hints-pager");
        var docNode = host.FindBySlot("code-editor-parameter-hints-doc");
        Assert.NotNull(popup);
        Assert.NotNull(activeParam);
        Assert.NotNull(pager);
        Assert.NotNull(docNode);
        Assert.Contains("#252526", popup!.InlineStyle ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        // Typing ',' retriggers signature help cleanly
        editor.TypeText("keyboard", "10,");
        await Task.Delay(25);
        host.Frame();
        Assert.True(editor.IsParameterHintsOpen);
        Assert.Equal(",", provider.LastTriggerCharacter);
        Assert.True(provider.LastIsRetrigger);

        // DownArrow / UpArrow switches overloads when multiple signatures exist
        var editorEl = host.FindBySlot("arc-code-editor")!;
        var ctrl = editor.GetContribution<ParameterHintsController>(ParameterHintsController.Id)!;
        Assert.Equal(0, ctrl.ActiveSignatureIndex);
        host.KeyDown(editorEl, PhysicalKey.ArrowDown);
        host.Frame();
        Assert.Equal(1, ctrl.ActiveSignatureIndex);
        host.KeyDown(editorEl, PhysicalKey.ArrowUp);
        host.Frame();
        Assert.Equal(0, ctrl.ActiveSignatureIndex);

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);

        // Escape closes parameter hints
        host.KeyDown(editorEl, PhysicalKey.Escape);
        host.Frame();
        Assert.False(editor.IsParameterHintsOpen);

        // Explicit TriggerParameterHintsAsync + HideParameterHints
        await editor.TriggerParameterHintsAsync();
        host.Frame();
        Assert.True(editor.IsParameterHintsOpen);
        editor.HideParameterHints();
        host.Frame();
        Assert.False(editor.IsParameterHintsOpen);

        // Disposing registration stops future triggers cleanly
        var callsBeforeDispose = provider.CallCount;
        registration.Dispose();
        await editor.TriggerParameterHintsAsync();
        host.Frame();
        Assert.False(editor.IsParameterHintsOpen);
        Assert.Equal(callsBeforeDispose, provider.CallCount);
    }

    [Fact]
    public void AsyncSignatureHelpProvider_ResumingOnThreadPool_MarshalsOverlayBackToCapturedUiDispatcher()
    {
        var previousDispatcher = Reactive.CurrentThreadDispatcher;
        var uiDispatcher = new ManualUiDispatcher();
        Reactive.CurrentThreadDispatcher = uiDispatcher;
        try
        {
            using var doc = new EditorDocument(
                new Uri("file:///workspace/AsyncSig.cs"),
                "\n\nLog(\"hello\", )",
                "csharp");
            var asyncProvider = new AsyncThreadPoolSignatureHelpProvider(uiDispatcher);
            using var reg = doc.RegisterSignatureHelpProvider(asyncProvider);

            CodeEditor? editor = null;
            using var host = new ArcTestHost(width: 900f, height: 360f);
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new CodeEditor(doc)
            {
                UseVsCodeDarkModernPalette = true,
                OnReady = e => editor = e,
            });

            Assert.NotNull(editor);
            editor!.SetPosition(new EditorPosition(3, 14));
            uiDispatcher.DrainAndResetCount();

            var task = editor.TriggerParameterHintsAsync();
            Assert.True(uiDispatcher.WaitForPostedWork(TimeSpan.FromSeconds(5)));
            Assert.True(asyncProvider.ResumedOffUiThread);
            Assert.True(uiDispatcher.PostedCount > 0);

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            while (!task.IsCompleted && DateTime.UtcNow < deadline)
            {
                uiDispatcher.Drain();
                if (!task.IsCompleted) uiDispatcher.WaitForPostedWork(TimeSpan.FromMilliseconds(20));
            }
            uiDispatcher.Drain();
            host.Frame();

            Assert.True(task.IsCompletedSuccessfully);
            Assert.True(editor.IsParameterHintsOpen);
            Assert.NotNull(host.FindBySlot("code-editor-parameter-hints"));
            Assert.NotNull(host.FindBySlot("code-editor-parameter-hints-active-param"));

            using var bmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 800);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previousDispatcher;
        }
    }

    [Fact]
    public async Task InsertSnippet_ExpandsPlaceholders_TabStops_Choices_AndCompletionSnippets()
    {
        using var doc = new EditorDocument(
            new Uri("file:///workspace/SnippetDemo.cs"),
            string.Empty,
            "csharp");
        using var compReg = doc.RegisterCompletionProvider(new DemoSnippetCompletionProvider());

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 360f);
        host.Mount(new CodeEditor(doc)
        {
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;
        editor!.FocusEditor();
        host.Frame();

        // 1. Direct InsertSnippet with $1, $2, $0
        Assert.True(editor.InsertSnippet("public ${1:int} ${2:Name} { get; set; }$0"));
        Assert.True(editor.IsInSnippetMode);
        Assert.Equal("public int Name { get; set; }", editor.GetText());
        var sel1 = editor.GetSelection()!.Value;
        Assert.Equal("int", editor.Model.GetValueInRange(sel1.Range));

        // Typing replaces $1 placeholder
        editor.TypeText("keyboard", "string");
        Assert.Equal("public string Name { get; set; }", editor.GetText());

        // Tab advances to $2 ("Name")
        host.KeyDown(editorEl, PhysicalKey.Tab);
        var sel2 = editor.GetSelection()!.Value;
        Assert.Equal("Name", editor.Model.GetValueInRange(sel2.Range));

        // Typing replaces $2 placeholder
        editor.TypeText("keyboard", "DisplayName");
        Assert.Equal("public string DisplayName { get; set; }", editor.GetText());

        // Tab advances to $0 (end of property) and exits snippet mode cleanly
        host.KeyDown(editorEl, PhysicalKey.Tab);
        Assert.False(editor.IsInSnippetMode);
        var finalSel = editor.GetSelection()!.Value;
        Assert.True(finalSel.IsEmpty);
        Assert.Equal(editor.Model.GetLineMaxColumn(1), finalSel.Position.Column);

        // 2. Choice placeholder snippet (${1|public,private,internal|})
        editor.SetText(string.Empty);
        editor.SetPosition(new EditorPosition(1, 1));
        Assert.True(editor.InsertSnippet("${1|public,private,internal|} class ${2:Order}$0"));
        Assert.Equal("public class Order", editor.GetText());
        Assert.Equal("public", editor.Model.GetValueInRange(editor.GetSelection()!.Value.Range));
        host.KeyDown(editorEl, PhysicalKey.Tab);
        Assert.Equal("Order", editor.Model.GetValueInRange(editor.GetSelection()!.Value.Range));
        host.KeyDown(editorEl, PhysicalKey.Escape);
        Assert.False(editor.IsInSnippetMode);

        // 3. Completion item with IsSnippet = true expands through the same snippet controller
        editor.SetText("pr");
        editor.SetPosition(new EditorPosition(1, 3));
        await editor.TriggerSuggestAsync();
        host.Frame();
        Assert.True(editor.IsSuggestOpen);
        host.KeyDown(editorEl, PhysicalKey.Enter);
        host.Frame();

        Assert.Equal("public string Title { get; set; }", editor.GetText());
        Assert.True(editor.IsInSnippetMode);
        Assert.Equal("string", editor.Model.GetValueInRange(editor.GetSelection()!.Value.Range));
        host.KeyDown(editorEl, PhysicalKey.Tab);
        Assert.Equal("Title", editor.Model.GetValueInRange(editor.GetSelection()!.Value.Range));
        host.KeyDown(editorEl, PhysicalKey.Tab);
        Assert.False(editor.IsInSnippetMode);

        // 4. ReadOnly editor rejects InsertSnippet cleanly
        editor.IsReadOnly = true;
        Assert.False(editor.InsertSnippet("var ${1:x} = 0;$0"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task InlayHints_InjectInlineSpaceWithoutOverlappingOrCoveringSourceCode()
    {
        // Reproduces AwA.Code #77: multi-parameter LINQ lambda with long type hints before short param names.
        const string source = ".Select((a, b, c) => equipmentApplication)\n";
        using var doc = new EditorDocument(new Uri("file:///workspace/LinqLambda.cs"), source, "csharp");

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 1100f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var colA = source.IndexOf("(a,", StringComparison.Ordinal) + 2;
        var colB = source.IndexOf(", b,", StringComparison.Ordinal) + 3;
        var colC = source.IndexOf(", c)", StringComparison.Ordinal) + 3;

        var provider = new DemoInlayHintsProvider(
        [
            new CodeEditorInlayHint(new EditorPosition(1, colA), "equipmentApplication", CodeEditorInlayHintKind.Type, PaddingRight: true),
            new CodeEditorInlayHint(new EditorPosition(1, colB), "organization", CodeEditorInlayHintKind.Type, PaddingRight: true),
            new CodeEditorInlayHint(new EditorPosition(1, colC), "eqp_status", CodeEditorInlayHintKind.Type, PaddingRight: true),
        ]);

        using var reg = doc.RegisterInlayHintsProvider(provider);
        await editor!.RefreshInlayHintsAsync();
        host.Frame();

        Assert.Equal(3, editor.InlayHintCount);

        var vm = editor.ViewModel!;
        var viewLine = vm.GetViewLineRenderingData(1);
        Assert.Equal(".Select((equipmentApplication a, organization b, eqp_status c) => equipmentApplication)", viewLine.Content);

        // Verify the 3 inline hint decorations occupy strictly non-overlapping, strictly increasing x-intervals
        // and that the trailing source code ("equipmentApplication") is shifted right past all hints.
        var hintDecs = viewLine.InlineDecorations
            .Where(static d => d.InlineClassName == CodeEditorDecorationStyles.InlayHintClass)
            .OrderBy(static d => d.Range.StartColumn)
            .ToList();
        Assert.Equal(3, hintDecs.Count);

        var shaped = editor.Surface.GetShapedLine(1, new EditorRange(1, 1, 1, viewLine.MaxColumn));
        double prevEndX = -1;
        foreach (var dec in hintDecs)
        {
            var x1 = shaped.GetX(dec.Range.StartColumn);
            var x2 = shaped.GetX(dec.Range.EndColumn);
            Assert.True(x2 > x1, $"Hint pill width must be positive: [{x1}, {x2}]");
            Assert.True(x1 > prevEndX, $"Adjacent inlay hints must not overlap: prevEndX={prevEndX}, x1={x1}");
            prevEndX = x2;
        }

        var trailingCodeModelCol = source.IndexOf("equipmentApplication", StringComparison.Ordinal) + 1;
        var trailingViewPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(new EditorPosition(1, trailingCodeModelCol));
        var trailingCodeX = shaped.GetX(trailingViewPos.Column);
        Assert.True(trailingCodeX > prevEndX, $"Trailing source code X ({trailingCodeX}) must be shifted right of last hint ({prevEndX}).");

        // Paint full frame to verify background pill & foreground rendering has zero diagnostics.
        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 200);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task InlayHints_CjkTextMeasuresTrueWideAdvanceForBackgroundPill()
    {
        // Reproduces AwA.Code #77 comment: Git Inline Blame with CJK commit summary must not clip pill background.
        const string source = "var value = 42;\n";
        const string cjkBlame = "WangK-notebook, 11 months ago · 修复内嵌提示背景宽度溢出问题";
        using var doc = new EditorDocument(new Uri("file:///workspace/BlameDemo.cs"), source, "csharp");

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 1200f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Mount(new CodeEditor(doc)
        {
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var provider = new DemoInlayHintsProvider(
        [
            new CodeEditorInlayHint(new EditorPosition(1, source.Length), cjkBlame, CodeEditorInlayHintKind.Other, PaddingLeft: true),
        ]);

        using var reg = doc.RegisterInlayHintsProvider(provider);
        await editor!.RefreshInlayHintsAsync();
        host.Frame();

        var vm = editor.ViewModel!;
        var viewLine = vm.GetViewLineRenderingData(1);
        var pillDec = Assert.Single(viewLine.InlineDecorations, static d => d.InlineClassName == CodeEditorDecorationStyles.InlayHintClass);
        var shaped = editor.Surface.GetShapedLine(1, new EditorRange(1, 1, 1, viewLine.MaxColumn));

        // 1. Line containing CJK inlay hint must use real TextLayout shaping (not ASCII fast-path) and span the exact text.
        Assert.False(shaped.IsFastPath);
        Assert.Equal(cjkBlame, viewLine.Content.Substring(pillDec.Range.StartColumn - 1, pillDec.Range.EndColumn - pillDec.Range.StartColumn));
        Assert.True(shaped.GetX(pillDec.Range.EndColumn) > shaped.GetX(pillDec.Range.StartColumn));

        // 2. With real SystemFonts shaping (unlike ArcTestHost's mock TestTextEngine), CJK glyphs measure true wide advance.
        var realMetrics = CodeEditorTextMetrics.GetOrCreate(
            ["SF Mono", "Menlo", "Consolas", "DejaVu Sans Mono", "monospace"],
            13.5,
            engine: CodeEditorTextMetrics.DefaultEngine);
        using var realCache = new CodeEditorTextCache(realMetrics);
        var realShaped = realCache.GetLine(viewLine.Content, 4, colors: null);
        Assert.False(realShaped.IsFastPath);
        var realPillWidth = realShaped.GetX(pillDec.Range.EndColumn) - realShaped.GetX(pillDec.Range.StartColumn);
        var naiveUtf16Width = cjkBlame.Length * realMetrics.CharWidth;
        var cjkCount = cjkBlame.Count(static c => c is >= '\u4E00' and <= '\u9FFF');
        var cjkAdvance = realCache.GetLine("修", 4, colors: null).GetX(2);

        // The pill must cover the advance the installed fonts really give each CJK glyph.
        var expectedPillWidth = naiveUtf16Width + cjkCount * (cjkAdvance - realMetrics.CharWidth);
        Assert.InRange(realPillWidth, expectedPillWidth - realMetrics.CharWidth, expectedPillWidth + realMetrics.CharWidth);

        // Linux CI images ship no CJK font: the missing glyph is one mono cell wide there, so nothing exceeds the naive width.
        var hasCjkFont = cjkAdvance > realMetrics.CharWidth * 1.2;
        Assert.True(hasCjkFont || OperatingSystem.IsLinux(), $"No CJK font found (advance {cjkAdvance:F1}px).");
        if (hasCjkFont)
        {
            Assert.True(
                realPillWidth > naiveUtf16Width + realMetrics.CharWidth * 4,
                $"Expected real shaped CJK pill width ({realPillWidth:F1}px) to exceed naive char-count width ({naiveUtf16Width:F1}px).");
        }

        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 200);
        Assert.Empty(host.Diagnostics);
    }
}
