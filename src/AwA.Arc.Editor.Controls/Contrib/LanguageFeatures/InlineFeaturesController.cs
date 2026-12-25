using System.Buffers;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Threading;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Full Monaco CodeLens controller: queries <see cref="ICodeLensProvider"/>s, resolves lenses lazily,
/// inserts clickable <see cref="CodeEditorViewZone"/> strips above annotated lines, and executes commands on click.
/// </summary>
internal sealed class CodeLensController : ICodeEditorContribution
{
    public const string Id = "css.editor.codeLens";
    private const double CodeLensHeightPx = 18;
    private const string LensSeparator = "  |  ";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new CodeLensController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private readonly List<string> _zoneIds = [];
    private readonly Dictionary<string, (int LineNumber, List<CodeLens> Lenses)> _zonesById = new(StringComparer.Ordinal);
    private readonly List<(int LineNumber, List<CodeLens> Lenses)> _lines = [];
    private readonly List<ICodeLensProvider> _subscribedProviders = [];
    private CancellationTokenSource? _cts;
    private IDisposable? _debounceTimer;
    private bool _lastShowCodeLens;

    private CodeLensController(CodeEditor editor)
    {
        _editor = editor;
        _lastShowCodeLens = editor.ShowCodeLens;
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.DidChangeModelLanguage += OnLanguageChanged;
        _editor.DidChangeConfiguration += OnConfigurationChanged;
        _editor.LanguageFeatures.CodeLensProvider.DidChange += OnProvidersChanged;
        _editor.MouseDown += OnMouseDown;
        if (_editor.ShowCodeLens)
        {
            _ = RefreshAsync();
        }
    }

    public int LensCount => _lines.Sum(static l => l.Lenses.Count);
    internal int ZoneCount => _zoneIds.Count;
    internal double GetIndentOffsetPx(int modelLine) => ComputeIndentOffsetPx(modelLine);

    internal IReadOnlyList<CodeEditorCodeLens> GetVisibleLensesSnapshot()
    {
        if (!_editor.ShowCodeLens || _lines.Count == 0) return [];
        var result = new List<CodeEditorCodeLens>(LensCount);
        for (var i = 0; i < _lines.Count; i++)
        {
            var lenses = _lines[i].Lenses;
            for (var j = 0; j < lenses.Count; j++)
            {
                var l = lenses[j];
                var cmd = l.Command is { } c ? WorkspaceEditApplier.ToPublicCommand(c) : null;
                result.Add(new CodeEditorCodeLens(l.Range, cmd, l.Id));
            }
        }
        return result;
    }

    public async Task RefreshAsync()
    {
        if (!_editor.ShowCodeLens || _editor.Model.IsDisposed())
        {
            _cts?.Cancel();
            ClearProviderSubscriptions();
            _lines.Clear();
            ClearZones();
            return;
        }

        var providers = _editor.LanguageFeatures.CodeLensProvider.Ordered(_editor.Model);
        UpdateProviderSubscriptions(providers);
        if (providers.Count == 0)
        {
            _cts?.Cancel();
            _lines.Clear();
            ClearZones();
            return;
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var gathered = new List<CodeLens>();
        foreach (var p in providers)
        {
            try
            {
                var list = await p.ProvideCodeLenses(_editor.Model, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || list is null) continue;
                foreach (var lens in list.Lenses)
                {
                    var resolved = lens;
                    if (resolved.Command is null && p.SupportsResolveCodeLens)
                    {
                        resolved = await p.ResolveCodeLens(_editor.Model, lens, ct).ConfigureAwait(false) ?? lens;
                    }
                    if (resolved.Command is { Title.Length: > 0 }) gathered.Add(resolved);
                }
            }
            catch (OperationCanceledException) { return; }
            catch { }
        }

        if (ct.IsCancellationRequested || _editor.Model.IsDisposed()) return;

        var grouped = gathered
            .GroupBy(static l => l.Range.StartLineNumber)
            .OrderBy(static g => g.Key)
            .Select(static g => (g.Key, g.ToList()))
            .ToList();

        RunOnUi(() =>
        {
            if (ct.IsCancellationRequested || _editor.Model.IsDisposed()) return;
            if (!_editor.ShowCodeLens)
            {
                _lines.Clear();
                ClearZones();
                return;
            }

            _lines.Clear();
            _lines.AddRange(grouped);

            var modelLineCount = Math.Max(1, _editor.Model.GetLineCount());
            var vm = _editor.ViewModel;
            var newZones = new List<CodeEditorViewZone>(_lines.Count);
            foreach (var (lineNum, lenses) in _lines)
            {
                var capturedLine = Math.Clamp(lineNum, 1, modelLineCount);
                var label = string.Join(LensSeparator, lenses.Select(static l => l.Command?.Title ?? string.Empty).Where(static s => s.Length > 0));
                var viewLine = vm is not null
                    ? vm.CoordinatesConverter.ConvertModelPositionToViewPosition(new TextPosition(capturedLine, 1)).LineNumber
                    : capturedLine;
                var afterLine = Math.Max(0, viewLine - 1);
                newZones.Add(new CodeEditorViewZone
                {
                    AfterLineNumber = afterLine,
                    HeightInPx = CodeLensHeightPx,
                    Draw = (dc, rect, palette) =>
                    {
                        dc.FillRect(rect, palette.Background);
                        var scrollLeft = _editor.ViewModel?.ViewLayout.GetCurrentScrollLeft() ?? 0;
                        var drawX = rect.X + ComputeIndentOffsetPx(capturedLine) - scrollLeft;
                        _editor.Surface.DrawCodeLensLabel(dc, label, drawX, rect.Y, rect.Height, palette.CodeLensForeground);
                    },
                });
            }

            var added = _editor.Surface.ReplaceViewZones(_zoneIds, newZones);
            _zoneIds.Clear();
            _zoneIds.AddRange(added);
            _zonesById.Clear();
            var count = Math.Min(added.Count, _lines.Count);
            for (var i = 0; i < count; i++)
            {
                _zonesById[added[i]] = _lines[i];
            }
        });
    }

    private void OnContentChanged(ModelContentChangedEvent e) => ScheduleRefresh(250);

    private void OnLanguageChanged(ModelLanguageChangedEvent e) => ScheduleRefresh(50);

    private void OnProvidersChanged(int _)
    {
        if (!_editor.ShowCodeLens) return;
        ScheduleRefresh(50);
    }

    private void OnProviderDidChange(ICodeLensProvider _)
    {
        if (!_editor.ShowCodeLens) return;
        ScheduleRefresh(50);
    }

    private void OnConfigurationChanged(object? _)
    {
        var enabled = _editor.ShowCodeLens;
        if (enabled == _lastShowCodeLens) return;
        _lastShowCodeLens = enabled;

        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (!enabled)
        {
            _cts?.Cancel();
            ClearProviderSubscriptions();
            _lines.Clear();
            ClearZones();
            return;
        }
        _ = RefreshAsync();
    }

    private void ScheduleRefresh(int delayMs)
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (!_editor.ShowCodeLens) return;
        if (_editor.Root?.Clock is { } clock)
        {
            _debounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
            {
                _debounceTimer = null;
                _ = RefreshAsync();
            });
        }
        else
        {
            _ = RefreshAsync();
        }
    }

    private void OnMouseDown(CodeEditorMouseEvent e)
    {
        if (!_editor.ShowCodeLens || _zonesById.Count == 0 || _editor.ViewModel is not { } vm) return;

        var surface = _editor.Surface;
        var point = e.Target.Point;
        if (point.X < surface.GutterWidth || point.X >= surface.GutterWidth + surface.ContentWidth) return;

        var absY = point.Y + vm.ViewLayout.GetCurrentScrollTop();
        var ws = vm.ViewLayout.GetWhitespaceAtVerticalOffset(absY);
        if (ws is null || absY < ws.VerticalOffset || absY >= ws.VerticalOffset + ws.Height) return;
        if (!_zonesById.TryGetValue(ws.Id, out var entry) || entry.Lenses.Count == 0) return;

        var chosen = ResolveClickedLens(entry.LineNumber, entry.Lenses, point.X, vm.ViewLayout.GetCurrentScrollLeft());
        if (chosen?.Command is not { } cmd) return;

        e.Handled = true;
        e.Event.StopPropagation();
        if (_editor.ExternalCommandHandler is { } external && _editor.CommandsRegistry.GetCommand(cmd.Id) is null)
        {
            var publicCommand = WorkspaceEditApplier.ToPublicCommand(cmd);
            _ = external(publicCommand, CancellationToken.None);
            return;
        }
        _ = _editor.ExecuteCommand(cmd.Id, cmd.Arguments is { Count: > 0 } ? cmd.Arguments[0] : null);
    }

    private CodeLens? ResolveClickedLens(int modelLine, List<CodeLens> lenses, double localX, double scrollLeft)
    {
        if (lenses.Count == 0) return null;
        if (lenses.Count == 1) return lenses[0];

        var metrics = _editor.Surface.Metrics;
        var lensFontSize = Math.Clamp(metrics.FontSize - 1.5, 10.5, 13.0);
        var lensCharW = metrics.CharWidth * (lensFontSize / Math.Max(8.0, metrics.FontSize));
        var sepWidth = EstimateLabelWidth(LensSeparator, lensCharW);
        var cursorX = _editor.Surface.GutterWidth + ComputeIndentOffsetPx(modelLine) - scrollLeft;

        for (var i = 0; i < lenses.Count; i++)
        {
            var title = lenses[i].Command?.Title ?? string.Empty;
            var width = EstimateLabelWidth(title, lensCharW);
            var endX = cursorX + width;
            if (localX <= endX + sepWidth * 0.5)
            {
                return lenses[i];
            }
            cursorX = endX + sepWidth;
        }

        return lenses[^1];
    }

    private double ComputeIndentOffsetPx(int modelLine)
    {
        var model = _editor.Model;
        if (model.IsDisposed() || modelLine < 1 || modelLine > model.GetLineCount()) return 0;
        var span = model.GetLineContentSpan(modelLine);
        var tabSize = Math.Max(1, model.GetOptions().TabSize);
        var visualCol = 0;
        for (var i = 0; i < span.Length; i++)
        {
            var ch = span[i];
            if (ch == ' ') visualCol++;
            else if (ch == '\t') visualCol += tabSize - (visualCol % tabSize);
            else break;
        }
        return visualCol * _editor.Surface.CharWidth;
    }

    private static double EstimateLabelWidth(string text, double asciiCharWidth)
    {
        double width = 0;
        for (var i = 0; i < text.Length; i++)
        {
            width += text[i] > 0x7F ? asciiCharWidth * 2.0 : asciiCharWidth;
        }
        return width;
    }

    private void UpdateProviderSubscriptions(IReadOnlyList<ICodeLensProvider> providers)
    {
        ClearProviderSubscriptions();
        for (var i = 0; i < providers.Count; i++)
        {
            var p = providers[i];
            p.DidChange += OnProviderDidChange;
            _subscribedProviders.Add(p);
        }
    }

    private void ClearProviderSubscriptions()
    {
        for (var i = 0; i < _subscribedProviders.Count; i++)
        {
            _subscribedProviders[i].DidChange -= OnProviderDidChange;
        }
        _subscribedProviders.Clear();
    }

    private void ClearZones()
    {
        _zonesById.Clear();
        if (_zoneIds.Count == 0) return;
        _editor.Surface.ReplaceViewZones(_zoneIds, []);
        _zoneIds.Clear();
    }

    private static void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.DidChangeModelLanguage -= OnLanguageChanged;
        _editor.DidChangeConfiguration -= OnConfigurationChanged;
        _editor.LanguageFeatures.CodeLensProvider.DidChange -= OnProvidersChanged;
        _editor.MouseDown -= OnMouseDown;
        ClearProviderSubscriptions();
        _cts?.Cancel();
        _cts?.Dispose();
        _lines.Clear();
        ClearZones();
    }
}

/// <summary>
/// Full Monaco Inlay Hints controller: queries <see cref="IInlayHintsProvider"/>s and renders typed inline hint pills
/// via <see cref="CodeEditorDecorationStyles"/>.
/// </summary>
internal sealed class InlayHintsController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.InlayHints";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new InlayHintsController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private readonly List<IDisposable> _styleRegs = [];
    private readonly List<IInlayHintsProvider> _subscribedProviders = [];
    private IDispatcher? _uiDispatcher;
    private string[] _decorationIds = [];
    private CancellationTokenSource? _cts;
    private long _requestGeneration;
    private bool _disposed;
    private IDisposable? _inlayDebounce;
    private int _hintCount;

    private InlayHintsController(CodeEditor editor)
    {
        _editor = editor;
        CaptureUiDispatcher();
        _editor.DidChangeModelContent += OnChanged;
        _editor.LanguageFeatures.InlayHintsProvider.DidChange += OnProvidersChanged;
        _ = RefreshAsync();
    }

    public int HintCount => _hintCount;

    private void CaptureUiDispatcher()
    {
        var resolved = _editor.Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher;
        if (resolved is not null) _uiDispatcher = resolved;
        else _uiDispatcher ??= Reactive.DefaultDispatcher;
    }

    public async Task RefreshAsync()
    {
        if (_disposed || _editor.Model.IsDisposed()) return;
        CaptureUiDispatcher();

        var model = _editor.Model;
        var providers = _editor.LanguageFeatures.InlayHintsProvider.Ordered(model);
        UpdateProviderSubscriptions(providers);
        if (providers.Count == 0)
        {
            Interlocked.Increment(ref _requestGeneration);
            CancelAndDisposeCurrentRequest();
            RunOnUi(() =>
            {
                if (_disposed) return;
                using (_editor.DecorationStyles.Batch()) Clear();
            });
            return;
        }

        var requestGen = Interlocked.Increment(ref _requestGeneration);
        var requestCts = new CancellationTokenSource();
        var previousCts = Interlocked.Exchange(ref _cts, requestCts);
        if (previousCts is not null)
        {
            try { previousCts.Cancel(); }
            catch (ObjectDisposedException) { }
            finally { previousCts.Dispose(); }
        }
        var ct = requestCts.Token;
        var version = model.GetVersionId();
        var fullRange = new TextRange(1, 1, model.GetLineCount(), model.GetLineMaxColumn(model.GetLineCount()));

        var hints = new List<InlayHint>();
        foreach (var p in providers)
        {
            if (_disposed || ct.IsCancellationRequested || Volatile.Read(ref _requestGeneration) != requestGen)
                return;
            try
            {
                var list = await p.ProvideInlayHints(model, fullRange, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || list is null) continue;
                hints.AddRange(list.Hints);
            }
            catch (OperationCanceledException) { return; }
            catch { }
        }

        if (_disposed
            || ct.IsCancellationRequested
            || Volatile.Read(ref _requestGeneration) != requestGen
            || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
            || model.IsDisposed()
            || model.GetVersionId() != version)
        {
            return;
        }

        RunOnUi(() =>
        {
            if (_disposed
                || ct.IsCancellationRequested
                || Volatile.Read(ref _requestGeneration) != requestGen
                || !ReferenceEquals(Volatile.Read(ref _cts), requestCts)
                || model.IsDisposed()
                || model.GetVersionId() != version)
            {
                return;
            }

            using (_editor.DecorationStyles.Batch())
            {
                Clear();
                if (hints.Count == 0) return;

                var decs = new List<ModelDeltaDecoration>(hints.Count * 2);
                var renderedHintCount = 0;
                for (var i = 0; i < hints.Count; i++)
                {
                    var h = hints[i];
                    var text = h.Label ?? string.Concat(h.LabelParts?.Select(static p => p.Label) ?? []);
                    if (string.IsNullOrEmpty(text)) continue;

                    SplitInlayHintText(text, h.PaddingLeft, h.PaddingRight, out var leadingPad, out var coreText, out var trailingPad);
                    if (coreText.Length == 0) continue;

                    var clampedLine = Math.Clamp(h.Position.LineNumber, 1, model.GetLineCount());
                    var clampedCol = Math.Clamp(h.Position.Column, 1, model.GetLineMaxColumn(clampedLine));
                    var anchor = new TextRange(clampedLine, clampedCol, clampedLine, clampedCol);

                    // All fragments use After so LineInjectedText's stable sort preserves strict provider order
                    // even when multiple hints share the same (line, column) anchor.
                    if (leadingPad.Length > 0)
                    {
                        decs.Add(new ModelDeltaDecoration(
                            anchor,
                            new ModelDecorationOptions("inlay-hint-pad")
                            {
                                ShowIfCollapsed = true,
                                After = new ModelDecorationInjectedTextOptions(leadingPad)
                                {
                                    InlineClassName = CodeEditorDecorationStyles.InlayHintPaddingClass,
                                    CursorStops = InjectedTextCursorStops.None,
                                },
                            }));
                    }

                    decs.Add(new ModelDeltaDecoration(
                        anchor,
                        new ModelDecorationOptions("inlay-hint")
                        {
                            ShowIfCollapsed = true,
                            After = new ModelDecorationInjectedTextOptions(coreText)
                            {
                                InlineClassName = CodeEditorDecorationStyles.InlayHintClass,
                                CursorStops = InjectedTextCursorStops.None,
                            },
                        }));

                    if (trailingPad.Length > 0)
                    {
                        decs.Add(new ModelDeltaDecoration(
                            anchor,
                            new ModelDecorationOptions("inlay-hint-pad")
                            {
                                ShowIfCollapsed = true,
                                After = new ModelDecorationInjectedTextOptions(trailingPad)
                                {
                                    InlineClassName = CodeEditorDecorationStyles.InlayHintPaddingClass,
                                    CursorStops = InjectedTextCursorStops.None,
                                },
                            }));
                    }

                    renderedHintCount++;
                }

                _hintCount = renderedHintCount;
                if (decs.Count > 0)
                {
                    _decorationIds = [.. model.DeltaDecorations(_decorationIds, decs)];
                }
            }
        });
    }

    private static void SplitInlayHintText(
        string text,
        bool paddingLeft,
        bool paddingRight,
        out string leadingPad,
        out string coreText,
        out string trailingPad)
    {
        var start = 0;
        while (start < text.Length && text[start] == ' ') start++;
        var end = text.Length;
        while (end > start && text[end - 1] == ' ') end--;

        if (start >= end)
        {
            leadingPad = string.Empty;
            coreText = string.Empty;
            trailingPad = string.Empty;
            return;
        }

        leadingPad = start > 0 ? text[..start] : (paddingLeft ? " " : string.Empty);
        coreText = start == 0 && end == text.Length ? text : text[start..end];
        trailingPad = end < text.Length ? text[end..] : (paddingRight ? " " : string.Empty);
    }

    private void CancelAndDisposeCurrentRequest()
    {
        var previous = Interlocked.Exchange(ref _cts, null);
        if (previous is null) return;
        try { previous.Cancel(); }
        catch (ObjectDisposedException) { }
        finally { previous.Dispose(); }
    }

    private void UpdateProviderSubscriptions(IReadOnlyList<IInlayHintsProvider> providers)
    {
        ClearProviderSubscriptions();
        for (var i = 0; i < providers.Count; i++)
        {
            var p = providers[i];
            p.DidChangeInlayHints += OnProviderHintsChanged;
            _subscribedProviders.Add(p);
        }
    }

    private void ClearProviderSubscriptions()
    {
        for (var i = 0; i < _subscribedProviders.Count; i++)
        {
            _subscribedProviders[i].DidChangeInlayHints -= OnProviderHintsChanged;
        }
        _subscribedProviders.Clear();
    }

    private void OnProvidersChanged(int _)
    {
        if (_disposed) return;
        RunOnUi(() =>
        {
            if (!_disposed) ScheduleRefresh(50);
        });
    }

    private void OnProviderHintsChanged()
    {
        if (_disposed) return;
        RunOnUi(() =>
        {
            if (!_disposed) ScheduleRefresh(50);
        });
    }

    private void OnChanged(ModelContentChangedEvent e)
    {
        CaptureUiDispatcher();
        ScheduleRefresh(250);
    }

    private void ScheduleRefresh(int delayMs)
    {
        _inlayDebounce?.Dispose();
        _inlayDebounce = null;
        if (_disposed) return;
        if (_editor.Root?.Clock is { } clock)
        {
            _inlayDebounce = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
            {
                _inlayDebounce = null;
                if (!_disposed) _ = RefreshAsync();
            });
        }
        else
        {
            _ = RefreshAsync();
        }
    }

    private void Clear()
    {
        _hintCount = 0;
        if (_decorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
            _decorationIds = [];
        }
        foreach (var r in _styleRegs) r.Dispose();
        _styleRegs.Clear();
    }

    private void RunOnUi(Action action)
    {
        var disp = _editor.Root?.Host?.Dispatcher ?? _uiDispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null)
        {
            if (disp.CheckAccess()) action();
            else disp.Post(action);
        }
        else
        {
            action();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _inlayDebounce?.Dispose();
        _inlayDebounce = null;
        _editor.DidChangeModelContent -= OnChanged;
        _editor.LanguageFeatures.InlayHintsProvider.DidChange -= OnProvidersChanged;
        ClearProviderSubscriptions();
        Interlocked.Increment(ref _requestGeneration);
        CancelAndDisposeCurrentRequest();
        using (_editor.DecorationStyles.Batch()) Clear();
    }
}

/// <summary>
/// Full Monaco Inline Completions (AI / Ghost Text) controller: queries <see cref="IInlineCompletionsProvider"/>s,
/// paints muted italic ghost text via <see cref="CodeEditorSurface.SetGhostTexts"/>, accepts on Tab, cycles on Alt+]/[,
/// and dismisses on Escape.
/// </summary>
internal sealed class InlineCompletionsController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.inlineCompletionsController";
    internal static readonly RawContextKey<bool> InlineSuggestionVisibleKey = new("inlineSuggestionVisible", false);

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new InlineCompletionsController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction TriggerAction { get; } = EditorAction.Create(
        "editor.action.inlineSuggest.trigger", "Trigger Inline Suggestion", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<InlineCompletionsController>(Id)?.TriggerAsync(InlineCompletionTriggerKind.Explicit) ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.Backslash));

    public static EditorCommand AcceptCommand { get; } = EditorCommand.Create(
        "editor.action.inlineSuggest.commit", InlineSuggestionVisibleKey,
        static (e, _) => e.GetContribution<InlineCompletionsController>(Id)?.Accept(),
        new EditorKeybinding((int)KeyCode.Tab) { Weight = KeybindingWeight.EditorContrib + 10 });

    public static EditorCommand NextCommand { get; } = EditorCommand.Create(
        "editor.action.inlineSuggest.showNext", InlineSuggestionVisibleKey,
        static (e, _) => e.GetContribution<InlineCompletionsController>(Id)?.Cycle(1),
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.BracketRight));

    public static EditorCommand PrevCommand { get; } = EditorCommand.Create(
        "editor.action.inlineSuggest.showPrevious", InlineSuggestionVisibleKey,
        static (e, _) => e.GetContribution<InlineCompletionsController>(Id)?.Cycle(-1),
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.BracketLeft));

    public static EditorCommand HideCommand { get; } = EditorCommand.Create(
        "editor.action.inlineSuggest.hide", InlineSuggestionVisibleKey,
        static (e, _) => e.GetContribution<InlineCompletionsController>(Id)?.Dismiss(),
        new EditorKeybinding((int)KeyCode.Escape) { Weight = KeybindingWeight.EditorContrib + 10 });

    private readonly CodeEditor _editor;
    private readonly IContextKey<bool> _visibleKey;
    private readonly List<InlineCompletion> _items = [];
    private CancellationTokenSource? _cts;
    private TextPosition _anchor = new(1, 1);
    private int _index;

    private InlineCompletionsController(CodeEditor editor)
    {
        _editor = editor;
        _visibleKey = InlineSuggestionVisibleKey.BindTo(editor.ContextKeyService);
        _editor.DidType += OnDidType;
        _editor.DidChangeCursorSelection += OnCursorChanged;
    }

    public bool HasActiveSuggestion => _items.Count > 0;
    public string? ActiveGhostText => _items.Count > 0 ? _items[_index].InsertText : null;

    public async Task TriggerAsync(InlineCompletionTriggerKind kind)
    {
        if (_editor.IsReadOnly || _editor.GetPosition() is not { } pos) return;
        var providers = _editor.LanguageFeatures.InlineCompletionsProvider.Ordered(_editor.Model);
        if (providers.Count == 0) { Dismiss(); return; }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var model = _editor.Model;
        var version = model.GetVersionId();
        var ctx = new InlineCompletionContext(kind);

        var gathered = new List<InlineCompletion>();
        foreach (var p in providers)
        {
            try
            {
                var res = await p.ProvideInlineCompletions(model, pos, ctx, ct).ConfigureAwait(false);
                if (ct.IsCancellationRequested || res is null) continue;
                foreach (var item in res.Items)
                {
                    if (!string.IsNullOrEmpty(item.InsertText)) gathered.Add(item);
                }
            }
            catch (OperationCanceledException) { return; }
            catch { }
        }

        if (ct.IsCancellationRequested || model.IsDisposed() || model.GetVersionId() != version) return;
        RunOnUi(() =>
        {
            if (ct.IsCancellationRequested || model.IsDisposed() || model.GetVersionId() != version) return;
            _items.Clear();
            _items.AddRange(gathered);
            _index = 0;
            _anchor = pos;
            UpdateGhost();
        });
    }

    public bool Accept()
    {
        if (_items.Count == 0 || _editor.IsReadOnly) return false;
        var item = _items[_index];
        var anchor = _anchor;
        Dismiss();
        if (string.IsNullOrEmpty(item.InsertText)) return false;

        var range = item.Range ?? new TextRange(anchor.LineNumber, anchor.Column, anchor.LineNumber, anchor.Column);
        _editor.PushUndoStop();
        if (item.IsSnippet)
        {
            _editor.SetSelection(new TextSelection(range.StartLineNumber, range.StartColumn, range.EndLineNumber, range.EndColumn), "inlineSuggest");
            _editor.GetContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id)?.Insert(item.InsertText);
        }
        else
        {
            var ops = new List<SingleEditOperation> { new(range, item.InsertText) };
            if (item.AdditionalTextEdits is { Count: > 0 } extra) ops.AddRange(extra);
            _editor.ExecuteEdits("inlineSuggest", ops);
        }
        _editor.PushUndoStop();
        return true;
    }

    public void Cycle(int delta)
    {
        if (_items.Count <= 1) return;
        _index = (_index + delta + _items.Count) % _items.Count;
        UpdateGhost();
    }

    public void Dismiss()
    {
        _cts?.Cancel();
        if (_items.Count == 0) return;
        _items.Clear();
        _index = 0;
        UpdateGhost();
    }

    private void UpdateGhost()
    {
        if (_items.Count == 0)
        {
            _visibleKey.Set(false);
            _editor.Surface.SetGhostTexts([]);
        }
        else
        {
            _visibleKey.Set(true);
            var text = _items[_index].InsertText ?? string.Empty;
            _editor.Surface.SetGhostTexts([new CodeEditorGhostText(_anchor, text)]);
        }
    }

    private void OnDidType(string text) { _ = TriggerAsync(InlineCompletionTriggerKind.Automatic); }

    private void OnCursorChanged(AwA.Arc.Editor.ViewModel.CursorStateChangedEvent e)
    {
        if (_items.Count > 0 && e.Selections.Count > 0 && e.Selections[0].Position != _anchor)
        {
            Dismiss();
        }
    }

    private static void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        _editor.DidType -= OnDidType;
        _editor.DidChangeCursorSelection -= OnCursorChanged;
        Dismiss();
        _cts?.Dispose();
        _visibleKey.Reset();
    }
}

/// <summary>
/// Full Monaco Semantic Tokens controller: decodes delta-encoded semantic tokens from
/// <see cref="IDocumentSemanticTokensProvider"/> and applies themed inline decoration styles.
/// </summary>
internal sealed class SemanticTokensController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.semanticTokens";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new SemanticTokensController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private readonly List<IDisposable> _styleRegs = [];
    private string[] _decorationIds = [];
    private CancellationTokenSource? _cts;
    private IDisposable? _semDebounceTimer;

    private SemanticTokensController(CodeEditor editor)
    {
        _editor = editor;
        RegisterBaseSemanticStyles();
        _editor.DidChangeModelContent += OnChanged;
        _ = RefreshAsync();
    }

    public int AppliedTokenCount => _decorationIds.Length;

    private void RegisterBaseSemanticStyles()
    {
        void Reg(string name, AwA.Arc.Editor.Tokens.FontStyle fs) =>
            _styleRegs.Add(_editor.DecorationStyles.Register("arc-sem-" + name, new CodeEditorDecorationStyle { FontStyle = fs }));

        Reg("deprecated", AwA.Arc.Editor.Tokens.FontStyle.Strikethrough);
        Reg("static", AwA.Arc.Editor.Tokens.FontStyle.Italic);
        Reg("readonly", AwA.Arc.Editor.Tokens.FontStyle.Bold);
        Reg("declaration", AwA.Arc.Editor.Tokens.FontStyle.Bold);
        Reg("type", AwA.Arc.Editor.Tokens.FontStyle.Bold);
        Reg("class", AwA.Arc.Editor.Tokens.FontStyle.Bold);
        Reg("interface", AwA.Arc.Editor.Tokens.FontStyle.Italic);
        Reg("comment", AwA.Arc.Editor.Tokens.FontStyle.Italic);
    }

    public async Task RefreshAsync()
    {
        if (!_editor.SemanticHighlighting) { ClearDecorations(); return; }
        var providers = _editor.LanguageFeatures.DocumentSemanticTokensProvider.Ordered(_editor.Model);
        if (providers.Count == 0) { ClearDecorations(); return; }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var model = _editor.Model;
        var provider = providers[0];
        var legend = provider.GetLegend();

        SemanticTokensOrEdits? result;
        try
        {
            result = await provider.ProvideDocumentSemanticTokens(model, null, ct).ConfigureAwait(false);
        }
        catch { return; }

        if (ct.IsCancellationRequested || result?.Tokens is not { Data.Length: >= 5 } tokens || model.IsDisposed()) return;

        var decs = new List<ModelDeltaDecoration>(tokens.Data.Length / 5);
        int line = 0, col = 0;
        var data = tokens.Data;
        for (var i = 0; i + 4 < data.Length; i += 5)
        {
            var deltaLine = (int)data[i];
            var deltaStart = (int)data[i + 1];
            var length = (int)data[i + 2];
            var typeIdx = (int)data[i + 3];
            var modBits = data[i + 4];

            line += deltaLine;
            col = deltaLine == 0 ? col + deltaStart : deltaStart;
            if (length <= 0) continue;

            string? cls = null;
            for (var b = 0; b < legend.TokenModifiers.Count; b++)
            {
                if ((modBits & (1u << b)) != 0 && legend.TokenModifiers[b] is "deprecated" or "static" or "readonly" or "declaration")
                {
                    cls = "arc-sem-" + legend.TokenModifiers[b];
                    break;
                }
            }
            if (cls is null && typeIdx >= 0 && typeIdx < legend.TokenTypes.Count)
            {
                var tt = legend.TokenTypes[typeIdx];
                if (tt is "type" or "class" or "interface" or "comment") cls = "arc-sem-" + tt;
            }
            if (cls is null) continue;

            var lineNo = line + 1;
            if (lineNo > model.GetLineCount()) break;
            decs.Add(new ModelDeltaDecoration(
                new TextRange(lineNo, col + 1, lineNo, col + 1 + length),
                new ModelDecorationOptions("semantic-token") { InlineClassName = cls }));
        }

        RunOnUi(() =>
        {
            if (ct.IsCancellationRequested || model.IsDisposed()) return;
            _decorationIds = [.. model.DeltaDecorations(_decorationIds, decs)];
        });
    }

    private void OnChanged(ModelContentChangedEvent e)
    {
        _semDebounceTimer?.Dispose();
        _semDebounceTimer = null;
        if (_editor.Root?.Clock is { } clock)
        {
            _semDebounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(250), () =>
            {
                _semDebounceTimer = null;
                _ = RefreshAsync();
            });
        }
        else
        {
            _ = RefreshAsync();
        }
    }

    private void ClearDecorations()
    {
        if (_decorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
            _decorationIds = [];
        }
    }

    private static void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        _semDebounceTimer?.Dispose();
        _semDebounceTimer = null;
        _editor.DidChangeModelContent -= OnChanged;
        _cts?.Cancel();
        _cts?.Dispose();
        ClearDecorations();
        using (_editor.DecorationStyles.Batch())
        {
            foreach (var r in _styleRegs) r.Dispose();
            _styleRegs.Clear();
        }
    }
}

/// <summary>
/// Full Monaco Color Decorators &amp; Color Picker controller: detects CSS colors via
/// <see cref="DefaultDocumentColorsComputer"/> + <see cref="IDocumentColorProvider"/>s, draws inline color swatches,
/// and opens an interactive color picker popup on swatch click.
/// </summary>
internal sealed class ColorPickerController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.colorDetector";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new ColorPickerController(e), EditorContributionInstantiation.AfterFirstRender);

    private static readonly string[] s_presets =
    [
        "#ef4444", "#f97316", "#eab308", "#22c55e", "#14b8a6", "#3b82f6", "#6366f1", "#a855f7",
        "#ec4899", "#f43f5e", "#ffffff", "#d4d4d8", "#71717a", "#27272a", "#09090b", "#0ea5e9",
    ];

    private readonly CodeEditor _editor;
    private readonly List<IDisposable> _styleRegs = [];
    private readonly List<ColorInformation> _colors = [];
    private string[] _decorationIds = [];
    private ColorInformation? _activeColor;
    private IDisposable? _colorDebounceTimer;
    private string _hexDraft = "#3b82f6";

    private ColorPickerController(CodeEditor editor)
    {
        _editor = editor;
        _editor.DidChangeModelContent += OnChanged;
        _editor.MouseDown += OnMouseDown;
        _ = RefreshAsync();
    }

    public int ColorCount => _colors.Count;
    public bool IsPickerOpen => _activeColor is not null;

    public async Task RefreshAsync()
    {
        if (!_editor.ColorDecorators) { Clear(); return; }
        var model = _editor.Model;
        var found = new List<ColorInformation>();

        var providers = _editor.LanguageFeatures.ColorProvider.Ordered(model);
        if (providers.Count > 0)
        {
            foreach (var p in providers)
            {
                try
                {
                    var list = await p.ProvideDocumentColors(model, CancellationToken.None).ConfigureAwait(false);
                    if (list is not null) found.AddRange(list);
                }
                catch { }
            }
        }
        else
        {
            var scanCount = Math.Min(model.GetLineCount(), 4000);
            var hasCandidates = false;
            var lines = new string[scanCount];
            for (var i = 0; i < scanCount; i++)
            {
                // Test a view of the line and copy only the lines that can contain a color.
                var text = model.GetLineContentSpan(i + 1);
                if (text.Contains('#')
                    || text.Contains("rgb", StringComparison.OrdinalIgnoreCase)
                    || text.Contains("hsl", StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = text.ToString();
                    hasCandidates = true;
                }
                else
                {
                    lines[i] = string.Empty;
                }
            }
            if (hasCandidates)
            {
                found.AddRange(DefaultDocumentColorsComputer.ComputeDefaultDocumentColors(lines));
            }
        }

        RunOnUi(() =>
        {
            if (model.IsDisposed()) return;
            using (_editor.DecorationStyles.Batch())
            {
                Clear();
                _colors.AddRange(found);
                if (_colors.Count == 0) return;

                var decs = new List<ModelDeltaDecoration>(_colors.Count);
                for (var i = 0; i < _colors.Count; i++)
                {
                    var c = _colors[i].Color;
                    var swatch = Color.FromRgba(
                        (byte)Math.Clamp((int)Math.Round(c.Red * 255), 0, 255),
                        (byte)Math.Clamp((int)Math.Round(c.Green * 255), 0, 255),
                        (byte)Math.Clamp((int)Math.Round(c.Blue * 255), 0, 255),
                        (byte)Math.Clamp((int)Math.Round(c.Alpha * 255), 0, 255));
                    var cls = $"arc-color-{i}";
                    _styleRegs.Add(_editor.DecorationStyles.Register(cls, new CodeEditorDecorationStyle
                    {
                        InlineBoxSize = 0.72,
                        Background = DecorationBrush.From(swatch),
                        Border = CodeEditorThemeColor.ColorDecoratorBorder,
                    }));
                    decs.Add(new ModelDeltaDecoration(_colors[i].Range, new ModelDecorationOptions("color-swatch") { InlineClassName = cls }));
                }
                _decorationIds = [.. model.DeltaDecorations(_decorationIds, decs)];
            }
        });
    }

    public void OpenPicker(ColorInformation info)
    {
        _activeColor = info;
        _hexDraft = ToHex(info.Color);
        _editor.SetOverlay(Id, BuildOverlay);
    }

    public void ApplyColor(string hex)
    {
        if (_activeColor is not { } info || _editor.IsReadOnly) return;
        _editor.PushUndoStop();
        _editor.ExecuteEdits("colorPicker", [new SingleEditOperation(info.Range, hex)]);
        _editor.PushUndoStop();
        ClosePicker();
    }

    public void ClosePicker()
    {
        if (_activeColor is null) return;
        _activeColor = null;
        _editor.SetOverlay(Id, null);
    }

    private void OnChanged(ModelContentChangedEvent e)
    {
        _colorDebounceTimer?.Dispose();
        _colorDebounceTimer = null;
        if (_editor.Root?.Clock is { } clock)
        {
            _colorDebounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(250), () =>
            {
                _colorDebounceTimer = null;
                _ = RefreshAsync();
            });
        }
        else
        {
            _ = RefreshAsync();
        }
    }

    private void OnMouseDown(CodeEditorMouseEvent e)
    {
        if (e.Target.Position is not { } pos) return;
        foreach (var c in _colors)
        {
            if (pos.LineNumber == c.Range.StartLineNumber && pos.Column >= c.Range.StartColumn - 1 && pos.Column <= c.Range.EndColumn)
            {
                if ((e.Event.Modifiers & AwAUI.Platform.KeyModifiers.Alt) != 0)
                {
                    OpenPicker(c);
                    return;
                }
            }
        }
    }

    private Node? BuildOverlay()
    {
        if (_activeColor is not { } info || _editor.ViewModel is not { } vm) return null;
        var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(info.Range.Start);
        var x = Math.Clamp(_editor.Surface.GetX(vPos.LineNumber, vPos.Column), 8, Math.Max(8, _editor.Surface.ViewportWidth - 240));
        var y = _editor.Surface.GetY(vPos.LineNumber) + _editor.Surface.LineHeight + 4;

        var swatches = new NodeList(s_presets.Length);
        foreach (var hex in s_presets)
        {
            var captured = hex;
            swatches.Add(new UIButton
            {
                Key = "sw-" + hex,
                Style = $"width:20px;height:20px;background:{hex};border-radius:4px;",
                Class = "border border-border cursor-pointer",
                OnClick = _ => ApplyColor(captured),
            });
        }

        return new Div
        {
            Style = $"position:absolute;left:{x:F0}px;top:{Math.Max(4, y):F0}px;z-index:52;",
            Class = "w-[220px] rounded-panel border border-border bg-surface-raised p-2.5 shadow-floating flex flex-col gap-2",
            OnPointerDown = e => e.StopPropagation(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-xs font-medium text-foreground",
                    Children =
                    [
                        new UIText("Color Picker"),
                        new UIButton { Class = "text-muted hover:text-foreground cursor-pointer", OnClick = _ => ClosePicker(), Children = [new UIText("×")] },
                    ],
                },
                new Div { Class = "grid grid-cols-8 gap-1", Children = swatches },
                new Div
                {
                    Class = "flex items-center gap-1.5",
                    OnKeyDown = e =>
                    {
                        if (e.Key == "Enter") { e.PreventDefault(); ApplyColor(_hexDraft); }
                        else if (e.Key == "Escape") { e.PreventDefault(); ClosePicker(); }
                    },
                    Children =
                    [
                        new Input
                        {
                            Value = _hexDraft,
                            Class = "flex-1 rounded-control border border-border bg-background px-2 py-1 text-xs font-mono text-foreground outline-none",
                            OnInput = e => { _hexDraft = e.Value; _editor.InvalidateOverlays(); },
                        },
                        new UIButton
                        {
                            Class = "px-2 py-1 rounded-control bg-accent text-accent-foreground text-[11px] cursor-pointer",
                            OnClick = _ => ApplyColor(_hexDraft),
                            Children = [new UIText("Apply")],
                        },
                    ],
                },
            ],
        };
    }

    private static string ToHex(LanguageColor c) =>
        $"#{(byte)Math.Clamp((int)Math.Round(c.Red * 255), 0, 255):x2}{(byte)Math.Clamp((int)Math.Round(c.Green * 255), 0, 255):x2}{(byte)Math.Clamp((int)Math.Round(c.Blue * 255), 0, 255):x2}";

    private void Clear()
    {
        _colors.Clear();
        if (_decorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
            _decorationIds = [];
        }
        foreach (var r in _styleRegs) r.Dispose();
        _styleRegs.Clear();
    }

    private static void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose()
    {
        _colorDebounceTimer?.Dispose();
        _colorDebounceTimer = null;
        _editor.DidChangeModelContent -= OnChanged;
        _editor.MouseDown -= OnMouseDown;
        ClosePicker();
        using (_editor.DecorationStyles.Batch()) Clear();
    }
}

/// <summary>
/// Full Monaco Formatting controller: Format Document (Shift+Alt+F), Format Selection, Format On Type, and Format On Paste.
/// </summary>
internal sealed class FormatController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.format";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new FormatController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction FormatDocumentAction { get; } = EditorAction.Create(
        "editor.action.formatDocument", "Format Document", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<FormatController>(Id)?.FormatDocumentAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Shift | KeyMod.Alt | (int)KeyCode.KeyF));

    public static EditorAction FormatSelectionAction { get; } = EditorAction.Create(
        "editor.action.formatSelection", "Format Selection", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<FormatController>(Id)?.FormatSelectionAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.KeyF)));

    private readonly CodeEditor _editor;

    private FormatController(CodeEditor editor)
    {
        _editor = editor;
        _editor.DidType += OnDidType;
        _editor.DidPaste += OnDidPaste;
    }

    public async Task<bool> FormatDocumentAsync()
    {
        if (_editor.IsReadOnly) return false;
        var providers = _editor.LanguageFeatures.DocumentFormattingEditProvider.Ordered(_editor.Model);
        if (providers.Count == 0) return false;
        var opts = new FormattingOptions(_editor.TabSize, _editor.InsertSpaces);
        var edits = await providers[0].ProvideDocumentFormattingEdits(_editor.Model, opts, CancellationToken.None).ConfigureAwait(false);
        return ApplyEdits(edits, "formatDocument");
    }

    public async Task<bool> FormatSelectionAsync(TextRange? explicitRange = null)
    {
        if (_editor.IsReadOnly) return false;
        var range = explicitRange ?? _editor.GetSelection()?.Range;
        if (range is null) return false;
        var providers = _editor.LanguageFeatures.DocumentRangeFormattingEditProvider.Ordered(_editor.Model);
        if (providers.Count == 0) return false;
        var opts = new FormattingOptions(_editor.TabSize, _editor.InsertSpaces);
        var edits = await providers[0].ProvideDocumentRangeFormattingEdits(_editor.Model, range.Value, opts, CancellationToken.None).ConfigureAwait(false);
        return ApplyEdits(edits, "formatSelection");
    }

    private void OnDidType(string text)
    {
        if (!_editor.FormatOnType || _editor.IsReadOnly || string.IsNullOrEmpty(text) || _editor.GetPosition() is not { } pos) return;
        var ch = text[^1].ToString();
        var providers = _editor.LanguageFeatures.OnTypeFormattingEditProvider.Ordered(_editor.Model);
        var provider = providers.FirstOrDefault(p => p.AutoFormatTriggerCharacters.Contains(ch, StringComparer.Ordinal));
        if (provider is null) return;
        var opts = new FormattingOptions(_editor.TabSize, _editor.InsertSpaces);
        _ = Task.Run(async () =>
        {
            var edits = await provider.ProvideOnTypeFormattingEdits(_editor.Model, pos, ch, opts, CancellationToken.None).ConfigureAwait(false);
            ApplyEdits(edits, "formatOnType");
        });
    }

    private void OnDidPaste(TextRange range)
    {
        if (_editor.FormatOnPaste && !_editor.IsReadOnly)
        {
            _ = FormatSelectionAsync(range);
        }
    }

    private bool ApplyEdits(IReadOnlyList<TextEdit>? edits, string source)
    {
        if (edits is null || edits.Count == 0 || _editor.Model.IsDisposed()) return false;
        var ops = edits.Select(TextEdit.AsEditOperation).ToList();
        var applied = false;
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        void DoApply()
        {
            if (_editor.Model.IsDisposed()) return;
            _editor.PushUndoStop();
            applied = _editor.ExecuteEdits(source, ops);
            _editor.PushUndoStop();
        }
        if (disp is not null) disp.Post(DoApply);
        else DoApply();
        return applied || ops.Count > 0;
    }

    public void Dispose()
    {
        _editor.DidType -= OnDidType;
        _editor.DidPaste -= OnDidPaste;
    }
}

/// <summary>Full Monaco Linked Editing controller (e.g. synchronized HTML/XML opening &amp; closing tags).</summary>
internal sealed class LinkedEditingController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.linkedEditing";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new LinkedEditingController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private bool _mirroring;

    private LinkedEditingController(CodeEditor editor)
    {
        _editor = editor;
        _editor.DidChangeModelContent += OnContentChanged;
    }

    private void OnContentChanged(ModelContentChangedEvent e)
    {
        if (_mirroring || !_editor.LinkedEditing || _editor.IsReadOnly || e.Changes.Count != 1) return;
        var providers = _editor.LanguageFeatures.LinkedEditingRangeProvider.Ordered(_editor.Model);
        if (providers.Count == 0 || _editor.GetPosition() is not { } pos) return;

        _ = Task.Run(async () =>
        {
            var ranges = await providers[0].ProvideLinkedEditingRanges(_editor.Model, pos, CancellationToken.None).ConfigureAwait(false);
            if (ranges is null || ranges.Ranges.Count < 2) return;

            var primary = ranges.Ranges.FirstOrDefault(r => r.ContainsPosition(pos));
            if (primary == default) return;
            var newText = _editor.Model.GetValueInRange(primary);
            var ops = new List<SingleEditOperation>();
            foreach (var r in ranges.Ranges)
            {
                if (r == primary) continue;
                if (!string.Equals(_editor.Model.GetValueInRange(r), newText, StringComparison.Ordinal))
                {
                    ops.Add(new SingleEditOperation(r, newText));
                }
            }
            if (ops.Count == 0) return;

            var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            void Mirror()
            {
                if (_editor.Model.IsDisposed()) return;
                _mirroring = true;
                try { _editor.ExecuteEdits("linkedEditing", ops); }
                finally { _mirroring = false; }
            }
            if (disp is not null) disp.Post(Mirror);
            else Mirror();
        });
    }

    public void Dispose() => _editor.DidChangeModelContent -= OnContentChanged;
}

/// <summary>Full Monaco Smart Select (Expand/Shrink Selection) controller (Alt+Shift+Right / Alt+Shift+Left).</summary>
internal sealed class SmartSelectController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.smartSelectController";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new SmartSelectController(e), EditorContributionInstantiation.Lazy);

    public static EditorAction ExpandAction { get; } = EditorAction.Create(
        "editor.action.smartSelect.expand", "Expand Selection", null,
        static (e, _) => e.GetContribution<SmartSelectController>(Id)?.ExpandAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.Shift | KeyMod.Alt | (int)KeyCode.RightArrow)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.WinCtrl | KeyMod.Shift | KeyMod.CtrlCmd | (int)KeyCode.RightArrow },
        });

    public static EditorAction ShrinkAction { get; } = EditorAction.Create(
        "editor.action.smartSelect.shrink", "Shrink Selection", null,
        static (e, _) => e.GetContribution<SmartSelectController>(Id)?.Shrink(),
        new EditorKeybinding(KeyMod.Shift | KeyMod.Alt | (int)KeyCode.LeftArrow)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.WinCtrl | KeyMod.Shift | KeyMod.CtrlCmd | (int)KeyCode.LeftArrow },
        });

    private readonly CodeEditor _editor;
    private readonly Stack<TextSelection> _history = new();

    private SmartSelectController(CodeEditor editor) => _editor = editor;

    public async Task ExpandAsync()
    {
        if (_editor.GetSelection() is not { } sel) return;
        _history.Push(sel);

        var providers = _editor.LanguageFeatures.SelectionRangeProvider.Ordered(_editor.Model);
        if (providers.Count > 0)
        {
            var chains = await providers[0].ProvideSelectionRanges(_editor.Model, [sel.Position], CancellationToken.None).ConfigureAwait(false);
            if (chains is { Count: > 0 })
            {
                foreach (var sr in chains[0])
                {
                    if (sr.Range.ContainsRange(sel.Range) && sr.Range != sel.Range)
                    {
                        _editor.SetSelection(new TextSelection(sr.Range.StartLineNumber, sr.Range.StartColumn, sr.Range.EndLineNumber, sr.Range.EndColumn), "smartSelect");
                        return;
                    }
                }
            }
        }

        // Built-in structural fallback: word -> line -> full document
        var word = WorkspaceEditApplier.GetWordAt(_editor.Model, sel.Position);
        if (word is { } w)
        {
            var wr = new TextRange(sel.Position.LineNumber, w.StartColumn, sel.Position.LineNumber, w.EndColumn);
            if (wr.ContainsRange(sel.Range) && wr != sel.Range)
            {
                _editor.SetSelection(new TextSelection(wr.StartLineNumber, wr.StartColumn, wr.EndLineNumber, wr.EndColumn), "smartSelect");
                return;
            }
        }
        var lineRange = new TextRange(sel.StartLineNumber, 1, sel.EndLineNumber, _editor.Model.GetLineMaxColumn(sel.EndLineNumber));
        if (lineRange != sel.Range)
        {
            _editor.SetSelection(new TextSelection(lineRange.StartLineNumber, lineRange.StartColumn, lineRange.EndLineNumber, lineRange.EndColumn), "smartSelect");
            return;
        }
        var lastLine = _editor.Model.GetLineCount();
        _editor.SetSelection(new TextSelection(1, 1, lastLine, _editor.Model.GetLineMaxColumn(lastLine)), "smartSelect");
    }

    public void Shrink()
    {
        if (_history.Count == 0) return;
        _editor.SetSelection(_history.Pop(), "smartSelect");
    }

    public void Dispose() => _history.Clear();
}

/// <summary>Flags invisible / bidirectional-control Unicode characters with warning box decorations.</summary>
internal sealed class UnicodeHighlighterController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.unicodeHighlighter";
    private const string HighlightClass = "arc-unicode-highlight";
    internal const string SegmentedClass = "arc-unicode-highlight-line";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new UnicodeHighlighterController(e), EditorContributionInstantiation.AfterFirstRender);

    private static readonly SearchValues<char> s_suspiciousChars = SearchValues.Create(
        "\u200B\u200C\u200D\uFEFF\u202A\u202B\u202C\u202D\u202E\u2066\u2067\u2068\u2069");

    private readonly CodeEditor _editor;
    private readonly IDisposable _styleReg;
    private string[] _decorationIds = [];
    private IDisposable? _unicodeDebounce;

    private UnicodeHighlighterController(CodeEditor editor)
    {
        _editor = editor;
        _styleReg = editor.DecorationStyles.Register(HighlightClass, new CodeEditorDecorationStyle
        {
            Border = CodeEditorThemeColor.Warning,
            CollapsedWidth = 4,
        });
        _editor.DidChangeModelContent += OnChanged;
        Scan();
    }

    public int HighlightCount { get; private set; }

    internal static int NextWarning(LineTextSource source, int start, int end)
    {
        while (start < end)
        {
            var part = source.Read(start);
            part = part[..Math.Min(end - start, part.Length)];
            int index = part.IndexOfAny(s_suspiciousChars);
            if (index >= 0) return start + index;
            start += part.Length;
        }
        return -1;
    }

    private void OnChanged(ModelContentChangedEvent _)
    {
        _unicodeDebounce?.Dispose();
        _unicodeDebounce = null;
        if (_editor.Root?.Clock is { } clock)
        {
            _unicodeDebounce = clock.Schedule(TimeSpan.FromMilliseconds(250), Scan);
        }
        else
        {
            Scan();
        }
    }

    private void Scan()
    {
        _unicodeDebounce = null;
        var model = _editor.Model;
        if (model.IsDisposed()) return;
        var decs = new List<ModelDeltaDecoration>();
        var opts = new ModelDecorationOptions("unicode") { InlineClassName = HighlightClass };
        var grouped = new ModelDecorationOptions("unicode") { ClassName = SegmentedClass, InlineClassName = HighlightClass };
        int count = 0;
        var lines = Math.Min(model.GetLineCount(), 4000);
        for (var ln = 1; ln <= lines; ln++)
        {
            if (model.GetLineLength(ln) < TextModel.SegmentedLineThreshold)
            {
                // Ordinary lines: search a view of the line instead of copying it into a string.
                var span = model.GetLineContentSpan(ln);
                int start = 0;
                while (start < span.Length)
                {
                    int next = span[start..].IndexOfAny(s_suspiciousChars);
                    if (next < 0) break;
                    int idx = start + next;
                    decs.Add(new ModelDeltaDecoration(new TextRange(ln, idx + 1, ln, idx + 2), opts));
                    count++;
                    start = idx + 1;
                }
                continue;
            }

            var source = model.GetLineSource(ln);
            int before = count;
            for (int pos = 0; pos < source.Length;)
            {
                var part = source.Read(pos);
                int offset = 0;
                while (offset < part.Length)
                {
                    int next = part[offset..].IndexOfAny(s_suspiciousChars);
                    if (next < 0) break;
                    int idx = pos + offset + next;
                    if (!source.IsSegmented)
                        decs.Add(new ModelDeltaDecoration(new TextRange(ln, idx + 1, ln, idx + 2), opts));
                    count++;
                    offset += next + 1;
                }
                pos += part.Length;
            }
            // A line of emoji may contain tens of thousands of joiners. Track
            // the line once; resolve individual boxes only in the paint window.
            if (source.IsSegmented && count != before)
                decs.Add(new ModelDeltaDecoration(new TextRange(ln, 1, ln, source.Length + 1), grouped));
        }
        HighlightCount = count;
        if (decs.Count == 0 && _decorationIds.Length == 0) return;
        _decorationIds = [.. model.DeltaDecorations(_decorationIds, decs)];
    }

    public void Dispose()
    {
        _unicodeDebounce?.Dispose();
        _unicodeDebounce = null;
        _editor.DidChangeModelContent -= OnChanged;
        if (_decorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
        }
        _styleReg.Dispose();
    }
}
