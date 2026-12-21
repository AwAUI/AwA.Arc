using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Diff;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;

namespace AwA.Arc;

/// <summary>
/// Full Monaco-parity DiffEditor control for AwAUI: side-by-side (aligned dual <see cref="CodeEditor"/>s with
/// synchronized scrolling, moved-blocks visual connector strip, gutter +/− indicators, revert-hunk arrows, collapsed
/// unchanged regions, and diff overview ruler) AND inline mode (single editor with deleted-lines view zones), plus
/// <c>F7</c> / <c>Shift+F7</c> change navigation and live debounced recomputation on edits.
/// </summary>
public sealed class DiffEditor : Component
{
    private const string InsertedLineClass = "arc-diff-line-inserted";
    private const string RemovedLineClass = "arc-diff-line-removed";
    private const string InsertedCharClass = "arc-diff-char-inserted";
    private const string RemovedCharClass = "arc-diff-char-removed";
    private const string MovedBlockClass = "arc-diff-moved-block";
    private const string RevertColumnId = "diffRevert";
    private const string IndicatorColumnId = "diffIndicator";
    private const int MinUnchangedHiddenLines = 3;
    private const int UnchangedContextLines = 3;

    private readonly State<int> _renderVersion = new(0);
    private readonly Ref<Element> _overviewRef = new();
    private readonly Ref<Element> _movedStripRef = new();
    private readonly List<IDisposable> _styleRegs = [];
    private readonly List<string> _origZoneIds = [];
    private readonly List<string> _modZoneIds = [];
    private readonly List<UnchangedRegion> _unchangedRegions = [];

    private CodeEditor? _originalEditor;
    private CodeEditor? _modifiedEditor;
    private CodeEditorGutterColumn? _revertColumn;
    private IDisposable? _revertColumnReg;
    private CodeEditorGutterColumn? _origIndicatorColumn;
    private IDisposable? _origIndicatorReg;
    private CodeEditorGutterColumn? _modIndicatorColumn;
    private IDisposable? _modIndicatorReg;

    private string[] _origDecIds = [];
    private string[] _modDecIds = [];
    private DocumentDiff? _diff;
    private CancellationTokenSource? _diffCts;
    private IDisposable? _debounceTimer;
    private int _diffGeneration;
    private bool _syncingScroll;
    private bool _syncingModified;
    private bool _draggingOverview;
    private long _overviewCapturedPointerId = long.MinValue;
    private bool _attached;

    private string _lastOrig = string.Empty;
    private string _lastMod = string.Empty;
    private string _lastLang = LanguageIds.PlaintextLanguageId;
    private bool _lastSideBySide = true;
    private bool _lastHideUnchanged;
    private bool _lastIgnoreTrimWs = true;
    private bool _lastReadOnly;

    // ---- Public Props (100% parity with TKCode.Arc.DiffEditor) ----

    public string OriginalText { get; set; } = string.Empty;
    public string ModifiedText { get; set; } = string.Empty;
    public string LanguageId { get; set; } = LanguageIds.PlaintextLanguageId;
    public bool RenderSideBySide { get; set; } = true;
    public bool HideUnchangedRegions { get; set; }
    public bool IgnoreTrimWhitespace { get; set; } = true;
    public bool IsReadOnly { get; set; }
    public double FontSize { get; set; } = 13.5;
    public string? Class { get; set; }
    public string? InlineStyle { get; set; }

    public Action<DiffEditor>? OnReady { get; set; }
    public Action<string>? OnModifiedTextChanged { get; set; }
    public Action<DiffComputedEventArgs>? OnDiffComputed { get; set; }

    public event EventHandler<DiffComputedEventArgs>? DiffComputed;

    internal CodeEditor? OriginalEditor => _originalEditor;
    internal CodeEditor? ModifiedEditor => _modifiedEditor;
    internal DocumentDiff? CurrentDiff => _diff;
    internal IReadOnlyList<UnchangedRegion> UnchangedRegions => _unchangedRegions;
    internal bool IsDiffUpToDate { get; private set; }

    // ---- Public API ----

    /// <summary>Moves to the next diff hunk and reveals it in center.</summary>
    public bool GoToNextDiff() => GoToDiff(next: true);

    /// <summary>Moves to the previous diff hunk and reveals it in center.</summary>
    public bool GoToPreviousDiff() => GoToDiff(next: false);

    /// <summary>Reverts the diff hunk at the given modified line number (or active cursor line when omitted).</summary>
    public bool RevertChange(int? modifiedLineNumber = null)
    {
        if (IsReadOnly || _diff is null || _modifiedEditor is null) return false;
        var line = modifiedLineNumber ?? _modifiedEditor.GetPosition()?.LineNumber ?? 1;
        var match = _diff.Changes.FirstOrDefault(c =>
            (!c.Modified.IsEmpty && line >= c.Modified.StartLineNumber && line < c.Modified.EndLineNumberExclusive)
            || (c.Modified.IsEmpty && c.Modified.StartLineNumber == line));
        return match is not null && Revert(match);
    }

    /// <summary>Expands all collapsed unchanged regions.</summary>
    public void ExpandAllUnchangedRegions()
    {
        foreach (var r in _unchangedRegions) r.ShowAll();
        ApplyUnchangedRegions();
    }

    /// <summary>Synchronously computes and applies the diff immediately (useful for programmatic callers &amp; tests).</summary>
    public void ComputeDiffNow()
    {
        if (_originalEditor is not { } orig || _modifiedEditor is not { } mod) return;
        CancelDiff();
        _diffGeneration++;
        var origLines = DocumentDiffComputer.ReadLines(orig.Model.CreateTextSnapshot());
        var modLines = DocumentDiffComputer.ReadLines(mod.Model.CreateTextSnapshot());
        var result = DocumentDiffComputer.ComputeDiff(origLines, modLines, CreateDiffOptions());
        ApplyDiff(result);
    }

    // ---- Component Lifecycle ----

    protected override bool PropsEqual(Component other) =>
        other is DiffEditor o
        && string.Equals(_lastOrig, o.OriginalText ?? string.Empty, StringComparison.Ordinal)
        && string.Equals(_lastMod, o.ModifiedText ?? string.Empty, StringComparison.Ordinal)
        && string.Equals(_lastLang, o.LanguageId ?? LanguageIds.PlaintextLanguageId, StringComparison.Ordinal)
        && _lastSideBySide == o.RenderSideBySide
        && _lastHideUnchanged == o.HideUnchangedRegions
        && _lastIgnoreTrimWs == o.IgnoreTrimWhitespace
        && _lastReadOnly == o.IsReadOnly
        && FontSize.Equals(o.FontSize)
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && string.Equals(InlineStyle, o.InlineStyle, StringComparison.Ordinal);

    protected override void AdoptProps(Component other)
    {
        var o = (DiffEditor)other;
        OriginalText = o.OriginalText;
        ModifiedText = o.ModifiedText;
        LanguageId = o.LanguageId;
        RenderSideBySide = o.RenderSideBySide;
        HideUnchangedRegions = o.HideUnchangedRegions;
        IgnoreTrimWhitespace = o.IgnoreTrimWhitespace;
        IsReadOnly = o.IsReadOnly;
        FontSize = o.FontSize;
        Class = o.Class;
        InlineStyle = o.InlineStyle;
        OnReady = o.OnReady;
        OnModifiedTextChanged = o.OnModifiedTextChanged;
        OnDiffComputed = o.OnDiffComputed;

        var needsDiff = false;
        if (OriginalText != _lastOrig)
        {
            _lastOrig = OriginalText ?? string.Empty;
            _originalEditor?.SetText(_lastOrig);
            needsDiff = true;
        }
        if (ModifiedText != _lastMod && !_syncingModified)
        {
            _lastMod = ModifiedText ?? string.Empty;
            _modifiedEditor?.SetText(_lastMod);
            needsDiff = true;
        }
        if (LanguageId != _lastLang)
        {
            _lastLang = LanguageId ?? LanguageIds.PlaintextLanguageId;
            if (_originalEditor is not null) _originalEditor.LanguageId = _lastLang;
            if (_modifiedEditor is not null) _modifiedEditor.LanguageId = _lastLang;
        }
        if (RenderSideBySide != _lastSideBySide || HideUnchangedRegions != _lastHideUnchanged
            || IgnoreTrimWhitespace != _lastIgnoreTrimWs || IsReadOnly != _lastReadOnly)
        {
            _lastSideBySide = RenderSideBySide;
            _lastHideUnchanged = HideUnchangedRegions;
            _lastIgnoreTrimWs = IgnoreTrimWhitespace;
            _lastReadOnly = IsReadOnly;
            if (_modifiedEditor is not null) _modifiedEditor.IsReadOnly = IsReadOnly;
            needsDiff = true;
            if (_attached) _renderVersion.Value = _renderVersion.Peek() + 1;
        }

        if (needsDiff && _originalEditor is not null && _modifiedEditor is not null)
        {
            ComputeDiffNow();
        }
    }

    protected override void OnMount()
    {
        ArcEditorControls.Register();
        _attached = true;
        _lastOrig = OriginalText ?? string.Empty;
        _lastMod = ModifiedText ?? string.Empty;
        _lastLang = LanguageId ?? LanguageIds.PlaintextLanguageId;
        _lastSideBySide = RenderSideBySide;
        _lastHideUnchanged = HideUnchangedRegions;
        _lastIgnoreTrimWs = IgnoreTrimWhitespace;
        _lastReadOnly = IsReadOnly;
        TryFinishAttach();
    }

    protected override void OnUnmount()
    {
        _attached = false;
        ReleaseOverviewDrag();
        CancelDiff();
        DetachEditors();
    }

    protected override Node Build()
    {
        _ = _renderVersion.Value;
        var tokens = ArcThemeManager.Tokens;

        var children = new NodeList(4);

        // Original editor (mounted in both modes so its model stays live; hidden in inline mode)
        children.Add(new Div
        {
            Key = "orig-wrap",
            Style = RenderSideBySide ? "flex:1;min-width:0;height:100%;" : "display:none;",
            Children =
            [
                new CodeEditor
                {
                    Key = "orig-ed",
                    Text = OriginalText ?? string.Empty,
                    LanguageId = LanguageId,
                    IsReadOnly = true,
                    ShowMinimap = false,
                    FontSize = FontSize,
                    Class = "rounded-none border-0",
                    OnReady = OnOriginalEditorReady,
                },
            ],
        });

        // Moved-blocks connector strip between side-by-side panes
        if (RenderSideBySide)
        {
            children.Add(new DrawingSurface
            {
                Key = "moved-strip",
                Ref = _movedStripRef,
                Style = "width:16px;height:100%;flex-shrink:0;",
                ClipToBounds = true,
                Draw = RenderMovedBlocksStrip,
            });
        }

        // Modified editor (always visible; shows inline deleted ViewZones when !RenderSideBySide)
        children.Add(new Div
        {
            Key = "mod-wrap",
            Style = "flex:1;min-width:0;height:100%;",
            Children =
            [
                new CodeEditor
                {
                    Key = "mod-ed",
                    Text = ModifiedText ?? string.Empty,
                    LanguageId = LanguageId,
                    IsReadOnly = IsReadOnly,
                    ShowMinimap = false,
                    FontSize = FontSize,
                    Class = "rounded-none border-0",
                    OnReady = OnModifiedEditorReady,
                    OnTextChanged = OnModifiedEdited,
                },
            ],
        });

        // Unified diff overview ruler on right edge
        var overview = new DrawingSurface
        {
            Key = "diff-overview",
            Ref = _overviewRef,
            Class = "cursor-pointer",
            Style = "width:14px;height:100%;flex-shrink:0;",
            ClipToBounds = true,
            Draw = RenderOverviewRuler,
            OnPointerDown = HandleOverviewPointerDown,
            OnPointerMove = HandleOverviewPointerMove,
            OnPointerUp = HandleOverviewPointerUp,
        };
        overview.Attributes["data-slot"] = "arc-diff-overview";
        children.Add(overview);

        return new Div
        {
            Class = ArcParts.Cn("relative flex w-full h-full min-h-[200px] overflow-hidden rounded-panel border border-border bg-surface", Class),
            Style = InlineStyle,
            OnKeyDown = HandleKeyDown,
            Children = children,
        };
    }

    private void OnOriginalEditorReady(CodeEditor editor)
    {
        if (ReferenceEquals(_originalEditor, editor)) return;
        _originalEditor = editor;
        RegisterDiffStyles(editor);
        editor.DidScrollChange += OnOriginalScroll;
        _origIndicatorColumn = new CodeEditorGutterColumn(IndicatorColumnId, CodeEditorGutter.LinesDecorationsOrder, 14, true)
        {
            Draw = (dc, line) => DrawDiffIndicator(dc, line, isOriginal: true),
        };
        _origIndicatorReg = editor.Gutter.Add(_origIndicatorColumn);
        TryFinishAttach();
    }

    private void OnModifiedEditorReady(CodeEditor editor)
    {
        if (ReferenceEquals(_modifiedEditor, editor)) return;
        _modifiedEditor = editor;
        RegisterDiffStyles(editor);
        editor.DidScrollChange += OnModifiedScroll;
        _modIndicatorColumn = new CodeEditorGutterColumn(IndicatorColumnId, CodeEditorGutter.LinesDecorationsOrder, 14, true)
        {
            Draw = (dc, line) => DrawDiffIndicator(dc, line, isOriginal: false),
        };
        _modIndicatorReg = editor.Gutter.Add(_modIndicatorColumn);

        _revertColumn = new CodeEditorGutterColumn(RevertColumnId, -50, 16, RenderSideBySide && !IsReadOnly)
        {
            Draw = DrawRevertArrow,
            PointerPressed = OnRevertArrowClicked,
            IsInteractive = (modelLine, isFirst) => isFirst && RenderSideBySide && !IsReadOnly && GetRevertableChangeAt(modelLine) is not null,
        };
        _revertColumnReg = editor.Gutter.Add(_revertColumn);
        TryFinishAttach();
    }

    private void TryFinishAttach()
    {
        if (_originalEditor is null || _modifiedEditor is null) return;
        ComputeDiffNow();
        OnReady?.Invoke(this);
    }

    private void DetachEditors()
    {
        if (_originalEditor is not null)
        {
            _originalEditor.DidScrollChange -= OnOriginalScroll;
        }
        if (_modifiedEditor is not null)
        {
            _modifiedEditor.DidScrollChange -= OnModifiedScroll;
        }
        _origIndicatorReg?.Dispose();
        _modIndicatorReg?.Dispose();
        _revertColumnReg?.Dispose();
        foreach (var reg in _styleRegs) reg.Dispose();
        _styleRegs.Clear();
    }

    private void RegisterDiffStyles(CodeEditor editor)
    {
        using (editor.DecorationStyles.Batch())
        {
            _styleRegs.Add(editor.DecorationStyles.Register(InsertedLineClass, new CodeEditorDecorationStyle
            {
                Background = CodeEditorThemeColor.DiffInsertedLine,
            }));
            _styleRegs.Add(editor.DecorationStyles.Register(RemovedLineClass, new CodeEditorDecorationStyle
            {
                Background = CodeEditorThemeColor.DiffRemovedLine,
            }));
            _styleRegs.Add(editor.DecorationStyles.Register(InsertedCharClass, new CodeEditorDecorationStyle
            {
                Background = CodeEditorThemeColor.DiffInsertedText,
                InlineCornerRadius = 2,
            }));
            _styleRegs.Add(editor.DecorationStyles.Register(RemovedCharClass, new CodeEditorDecorationStyle
            {
                Background = CodeEditorThemeColor.DiffRemovedText,
                InlineCornerRadius = 2,
            }));
            _styleRegs.Add(editor.DecorationStyles.Register(MovedBlockClass, new CodeEditorDecorationStyle
            {
                Border = CodeEditorThemeColor.Info,
            }));
        }
    }

    private void OnModifiedEdited(string value)
    {
        _syncingModified = true;
        try
        {
            ModifiedText = value;
            _lastMod = value;
        }
        finally
        {
            _syncingModified = false;
        }
        OnModifiedTextChanged?.Invoke(value);
        ScheduleDiff();
    }

    // ---- Diff Computation ----

    private DocumentDiffProviderOptions CreateDiffOptions() => new()
    {
        IgnoreTrimWhitespace = IgnoreTrimWhitespace,
        MaxComputationTimeMs = 5000,
        ComputeMoves = true,
    };

    private void ScheduleDiff()
    {
        IsDiffUpToDate = false;
        _debounceTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _debounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(180), () => _ = StartDiffAsync());
        }
        else
        {
            ComputeDiffNow();
        }
    }

    private void CancelDiff()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        _diffCts?.Cancel();
        _diffCts?.Dispose();
        _diffCts = null;
    }

    private async Task StartDiffAsync()
    {
        if (_originalEditor is not { } orig || _modifiedEditor is not { } mod) return;
        CancelDiff();
        _diffCts = new CancellationTokenSource();
        var ct = _diffCts.Token;
        var gen = ++_diffGeneration;
        var oSnap = orig.Model.CreateTextSnapshot();
        var mSnap = mod.Model.CreateTextSnapshot();

        DocumentDiff result;
        try
        {
            result = await DocumentDiffComputer.ComputeDiffAsync(oSnap, mSnap, CreateDiffOptions(), ct).ConfigureAwait(false);
        }
        catch { return; }

        if (ct.IsCancellationRequested || gen != _diffGeneration) return;
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(() => { if (gen == _diffGeneration) ApplyDiff(result); });
        else ApplyDiff(result);
    }

    private void ApplyDiff(DocumentDiff diff)
    {
        if (_originalEditor is not { } orig || _modifiedEditor is not { } mod) return;
        _diff = diff;
        IsDiffUpToDate = true;

        ApplyDecorations(orig, mod, diff);
        ApplyZonesAndAlignment(orig, mod, diff);
        RebuildUnchangedRegions(orig, mod, diff);

        if (_revertColumn is not null)
        {
            _revertColumn.IsVisible = RenderSideBySide && !IsReadOnly;
            _revertColumn.Invalidate();
        }
        _origIndicatorColumn?.Invalidate();
        _modIndicatorColumn?.Invalidate();
        (_overviewRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_movedStripRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        var inserted = diff.Changes.Sum(static c => c.Modified.Length);
        var removed = diff.Changes.Sum(static c => c.Original.Length);
        var args = new DiffComputedEventArgs(diff.Changes.Count, inserted, removed, diff.Moves.Count, diff.Identical, diff.QuitEarly);
        OnDiffComputed?.Invoke(args);
        DiffComputed?.Invoke(this, args);
    }

    private void ApplyDecorations(CodeEditor orig, CodeEditor mod, DocumentDiff diff)
    {
        var origDecs = new List<ModelDeltaDecoration>();
        var modDecs = new List<ModelDeltaDecoration>();

        foreach (var c in diff.Changes)
        {
            for (var ln = c.Original.StartLineNumber; ln < c.Original.EndLineNumberExclusive; ln++)
            {
                if (ln >= 1 && ln <= orig.Model.GetLineCount())
                {
                    origDecs.Add(new ModelDeltaDecoration(
                        new TextRange(ln, 1, ln, orig.Model.GetLineMaxColumn(ln)),
                        new ModelDecorationOptions("diff-rem") { IsWholeLine = true, ClassName = RemovedLineClass }));
                }
            }
            for (var ln = c.Modified.StartLineNumber; ln < c.Modified.EndLineNumberExclusive; ln++)
            {
                if (ln >= 1 && ln <= mod.Model.GetLineCount())
                {
                    modDecs.Add(new ModelDeltaDecoration(
                        new TextRange(ln, 1, ln, mod.Model.GetLineMaxColumn(ln)),
                        new ModelDecorationOptions("diff-ins") { IsWholeLine = true, ClassName = InsertedLineClass }));
                }
            }
            if (c.InnerChanges is not null)
            {
                foreach (var inner in c.InnerChanges)
                {
                    if (!inner.OriginalRange.IsEmpty)
                        origDecs.Add(new ModelDeltaDecoration(inner.OriginalRange, new ModelDecorationOptions("diff-rem-c") { InlineClassName = RemovedCharClass }));
                    if (!inner.ModifiedRange.IsEmpty)
                        modDecs.Add(new ModelDeltaDecoration(inner.ModifiedRange, new ModelDecorationOptions("diff-ins-c") { InlineClassName = InsertedCharClass }));
                }
            }
        }

        foreach (var m in diff.Moves)
        {
            var oEnd = Math.Max(m.LineRangeMapping.Original.StartLineNumber, m.LineRangeMapping.Original.EndLineNumberExclusive - 1);
            var mEnd = Math.Max(m.LineRangeMapping.Modified.StartLineNumber, m.LineRangeMapping.Modified.EndLineNumberExclusive - 1);
            origDecs.Add(new ModelDeltaDecoration(new TextRange(m.LineRangeMapping.Original.StartLineNumber, 1, oEnd, 1), new ModelDecorationOptions("diff-move") { IsWholeLine = true, ClassName = MovedBlockClass }));
            modDecs.Add(new ModelDeltaDecoration(new TextRange(m.LineRangeMapping.Modified.StartLineNumber, 1, mEnd, 1), new ModelDecorationOptions("diff-move") { IsWholeLine = true, ClassName = MovedBlockClass }));
        }

        _origDecIds = [.. orig.Model.DeltaDecorations(_origDecIds, origDecs)];
        _modDecIds = [.. mod.Model.DeltaDecorations(_modDecIds, modDecs)];
    }

    private void ApplyZonesAndAlignment(CodeEditor orig, CodeEditor mod, DocumentDiff diff)
    {
        var newOrigZones = new List<CodeEditorViewZone>();
        var newModZones = new List<CodeEditorViewZone>();

        var lineH = mod.Surface.LineHeight;
        if (RenderSideBySide)
        {
            // Side-by-side line alignment zones using DiffAlignment
            var alignments = DiffAlignment.ComputeRangeAlignment(
                diff.Changes, [], [], orig.Surface.LineHeight, lineH,
                innerHunkAlignment: false,
                ln => orig.Model.GetLineMaxColumn(Math.Clamp(ln, 1, orig.Model.GetLineCount())),
                orig.Model.GetLineCount());

            foreach (var a in alignments)
            {
                if (a.OriginalHeightInPx < a.ModifiedHeightInPx)
                {
                    var pad = a.ModifiedHeightInPx - a.OriginalHeightInPx;
                    var afterLine = Math.Clamp(a.OriginalRange.EndLineNumberExclusive - 1, 0, orig.Model.GetLineCount());
                    newOrigZones.Add(new CodeEditorViewZone
                    {
                        AfterLineNumber = afterLine,
                        HeightInPx = pad,
                        Draw = static (dc, rect, pal) => DrawHatchedEmptyZone(dc, rect, pal),
                    });
                }
                else if (a.ModifiedHeightInPx < a.OriginalHeightInPx)
                {
                    var pad = a.OriginalHeightInPx - a.ModifiedHeightInPx;
                    var afterLine = Math.Clamp(a.ModifiedRange.EndLineNumberExclusive - 1, 0, mod.Model.GetLineCount());
                    newModZones.Add(new CodeEditorViewZone
                    {
                        AfterLineNumber = afterLine,
                        HeightInPx = pad,
                        Draw = static (dc, rect, pal) => DrawHatchedEmptyZone(dc, rect, pal),
                    });
                }
            }
        }
        else
        {
            // Inline mode: show deleted original lines inside ViewZones in the modified editor
            foreach (var c in diff.Changes)
            {
                if (c.Original.IsEmpty) continue;
                var deletedLines = new List<string>(c.Original.Length);
                for (var ln = c.Original.StartLineNumber; ln < c.Original.EndLineNumberExclusive; ln++)
                {
                    if (ln >= 1 && ln <= orig.Model.GetLineCount())
                        deletedLines.Add(orig.Model.GetLineContent(ln));
                }
                if (deletedLines.Count == 0) continue;

                var afterLine = Math.Clamp(c.Modified.StartLineNumber - 1, 0, mod.Model.GetLineCount());
                newModZones.Add(new CodeEditorViewZone
                {
                    AfterLineNumber = afterLine,
                    HeightInPx = deletedLines.Count * lineH,
                    Draw = (dc, rect, pal) =>
                    {
                        dc.FillRect(rect, pal.DiffRemovedLine);
                        for (var i = 0; i < deletedLines.Count; i++)
                        {
                            var ly = rect.Y + i * lineH;
                            mod.Surface.DrawMonoLabel(dc, "- " + deletedLines[i], rect.X + 4, ly, pal.Foreground);
                        }
                    },
                });
            }
        }

        // Single atomic ChangeWhitespace transaction per editor instead of 2N individual add/remove calls
        var addedOrig = orig.Surface.ReplaceViewZones(_origZoneIds, newOrigZones);
        _origZoneIds.Clear();
        _origZoneIds.AddRange(addedOrig);

        var addedMod = mod.Surface.ReplaceViewZones(_modZoneIds, newModZones);
        _modZoneIds.Clear();
        _modZoneIds.AddRange(addedMod);
    }

    private void RebuildUnchangedRegions(CodeEditor orig, CodeEditor mod, DocumentDiff diff)
    {
        _unchangedRegions.Clear();
        if (HideUnchangedRegions)
        {
            _unchangedRegions.AddRange(UnchangedRegion.FromDiffs(
                diff.Changes, orig.Model.GetLineCount(), mod.Model.GetLineCount(),
                MinUnchangedHiddenLines, UnchangedContextLines));
        }
        ApplyUnchangedRegions();
    }

    private void ApplyUnchangedRegions()
    {
        if (_originalEditor?.ViewModel is not { } ovm || _modifiedEditor?.ViewModel is not { } mvm) return;

        var origHidden = new List<TextRange>();
        var modHidden = new List<TextRange>();
        foreach (var r in _unchangedRegions)
        {
            if (r.IsFullyVisible) continue;
            var oh = r.GetHiddenOriginalRange();
            if (!oh.IsEmpty)
                origHidden.Add(new TextRange(oh.StartLineNumber, 1, oh.EndLineNumberExclusive - 1, _originalEditor.Model.GetLineMaxColumn(oh.EndLineNumberExclusive - 1)));
            var mh = r.GetHiddenModifiedRange();
            if (!mh.IsEmpty)
                modHidden.Add(new TextRange(mh.StartLineNumber, 1, mh.EndLineNumberExclusive - 1, _modifiedEditor.Model.GetLineMaxColumn(mh.EndLineNumberExclusive - 1)));
        }

        ovm.SetHiddenAreas(origHidden, "diff-unchanged");
        mvm.SetHiddenAreas(modHidden, "diff-unchanged");
    }

    // ---- Navigation, Revert & Scroll Sync ----

    private bool GoToDiff(bool next)
    {
        if (_diff is not { Changes.Count: > 0 } diff || _modifiedEditor is not { } mod) return false;
        var cur = mod.GetPosition()?.LineNumber ?? 1;
        DetailedLineRangeMapping target = next
            ? diff.Changes.FirstOrDefault(c => c.Modified.StartLineNumber > cur) ?? diff.Changes[0]
            : diff.Changes.LastOrDefault(c => c.Modified.StartLineNumber < cur) ?? diff.Changes[^1];

        RevealDiffChange(target);
        return true;
    }

    private void RevealDiffChange(DetailedLineRangeMapping target)
    {
        if (_modifiedEditor is not { } mod) return;
        var modLineCount = Math.Max(1, mod.Model.GetLineCount());
        var line = Math.Clamp(target.Modified.StartLineNumber, 1, modLineCount);
        foreach (var r in _unchangedRegions)
        {
            if (r.GetHiddenModifiedRange().Contains(line))
            {
                r.ShowModifiedLine(line, RevealPreference.FromCloserSide);
            }
            if (!target.Original.IsEmpty && r.GetHiddenOriginalRange().Contains(target.Original.StartLineNumber))
            {
                r.ShowOriginalLine(target.Original.StartLineNumber, RevealPreference.FromCloserSide);
            }
        }
        ApplyUnchangedRegions();
        mod.SetPosition(new TextPosition(line, 1), "diffNav");
        if (target.Modified.IsEmpty && !target.Original.IsEmpty && RenderSideBySide && _originalEditor is { } orig)
        {
            var origLine = Math.Clamp(target.Original.StartLineNumber, 1, Math.Max(1, orig.Model.GetLineCount()));
            orig.RevealLineInCenter(origLine);
        }
        else
        {
            mod.RevealLineInCenter(line);
        }
        (_overviewRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_movedStripRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void HandleOverviewPointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.None && e.Button != PointerButtons.Left)
        {
            return;
        }
        if (_overviewRef.Current is not { } overviewEl || _originalEditor is not { } orig || _modifiedEditor is not { } mod)
        {
            return;
        }
        var rect = overviewEl.GetBoundingClientRect();
        if (rect.Height <= 0) return;

        var localX = e.Position.X - rect.X;
        var localY = Math.Clamp(e.Position.Y - rect.Y, 0f, rect.Height);

        if (TryHitTestOverviewDiffChange(localX, localY, rect.Width, rect.Height, orig, mod) is { } hitChange)
        {
            RevealDiffChange(hitChange);
            e.StopPropagation();
            return;
        }

        _draggingOverview = true;
        _overviewCapturedPointerId = e.PointerId;
        overviewEl.SetPointerCapture(e.PointerId);
        ScrollOverviewToY(localY, rect.Height, mod);
        e.StopPropagation();
    }

    private void HandleOverviewPointerMove(PointerEvent e)
    {
        if (!_draggingOverview) return;
        if (e.PointerType == PointerType.Mouse && e.Buttons == PointerButtons.None)
        {
            ReleaseOverviewDrag();
            return;
        }
        if (_overviewRef.Current is not { } overviewEl || _modifiedEditor is not { } mod) return;
        var rect = overviewEl.GetBoundingClientRect();
        if (rect.Height <= 0) return;
        var localY = Math.Clamp(e.Position.Y - rect.Y, 0f, rect.Height);
        ScrollOverviewToY(localY, rect.Height, mod);
        e.StopPropagation();
    }

    private void HandleOverviewPointerUp(PointerEvent e)
    {
        if (!_draggingOverview) return;
        ReleaseOverviewDrag();
        e.StopPropagation();
    }

    private void ReleaseOverviewDrag()
    {
        _draggingOverview = false;
        if (_overviewCapturedPointerId != long.MinValue)
        {
            var id = _overviewCapturedPointerId;
            _overviewCapturedPointerId = long.MinValue;
            _overviewRef.Current?.ReleasePointerCapture(id);
        }
    }

    private DetailedLineRangeMapping? TryHitTestOverviewDiffChange(
        float localX,
        float localY,
        float width,
        float height,
        CodeEditor orig,
        CodeEditor mod)
    {
        if (_diff is not { Changes.Count: > 0 } diff || height <= 0) return null;

        const double hitTolerancePx = 5.0;
        var oCount = Math.Max(1, orig.Model.GetLineCount());
        var mCount = Math.Max(1, mod.Model.GetLineCount());
        var halfW = (width - 3f) * 0.5f;
        var preferOriginal = localX < 2f + halfW;

        DetailedLineRangeMapping? best = null;
        var bestDist = double.MaxValue;
        var bestPreferred = false;

        foreach (var c in diff.Changes)
        {
            double oDist = double.MaxValue;
            if (!c.Original.IsEmpty)
            {
                var oy = (c.Original.StartLineNumber - 1) / (double)oCount * height;
                var oh = Math.Max(2.0, c.Original.Length / (double)oCount * height);
                oDist = localY < oy ? oy - localY : (localY > oy + oh ? localY - (oy + oh) : 0.0);
            }

            double mDist = double.MaxValue;
            if (!c.Modified.IsEmpty)
            {
                var my = (c.Modified.StartLineNumber - 1) / (double)mCount * height;
                var mh = Math.Max(2.0, c.Modified.Length / (double)mCount * height);
                mDist = localY < my ? my - localY : (localY > my + mh ? localY - (my + mh) : 0.0);
            }

            var preferredDist = preferOriginal ? oDist : mDist;
            var fallbackDist = preferOriginal ? mDist : oDist;
            var matchedPreferred = preferredDist <= hitTolerancePx;
            var dist = matchedPreferred ? preferredDist : fallbackDist;
            if (dist > hitTolerancePx) continue;

            if (best is null
                || (matchedPreferred && !bestPreferred)
                || (matchedPreferred == bestPreferred && dist < bestDist))
            {
                best = c;
                bestDist = dist;
                bestPreferred = matchedPreferred;
            }
        }

        return best;
    }

    private void ScrollOverviewToY(float localY, float height, CodeEditor mod)
    {
        var mCount = Math.Max(1, mod.Model.GetLineCount());
        var ratio = Math.Clamp(localY / Math.Max(1f, height), 0f, 1f);
        var targetLine = Math.Clamp((int)Math.Floor(ratio * mCount) + 1, 1, mCount);
        foreach (var r in _unchangedRegions)
        {
            if (r.GetHiddenModifiedRange().Contains(targetLine))
            {
                r.ShowModifiedLine(targetLine, RevealPreference.FromCloserSide);
            }
        }
        ApplyUnchangedRegions();
        mod.RevealLineInCenter(targetLine);
        (_overviewRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_movedStripRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private bool Revert(LineRangeMapping change)
    {
        if (!IsDiffUpToDate || IsReadOnly || _originalEditor is not { } orig || _modifiedEditor is not { } mod) return false;
        var rm = change.ToRangeMapping();
        var origText = orig.Model.GetValueInRange(orig.Model.ValidateRange(rm.OriginalRange));
        var modRange = mod.Model.ValidateRange(rm.ModifiedRange);
        mod.PushUndoStop();
        var ok = mod.ExecuteEdits("diffEditor.revert", [new SingleEditOperation(modRange, origText)]);
        mod.PushUndoStop();
        if (ok) ComputeDiffNow();
        return ok;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.Key == "F7")
        {
            var prev = (e.Modifiers & KeyModifiers.Shift) != 0;
            if (GoToDiff(!prev))
            {
                e.PreventDefault();
                e.StopPropagation();
            }
        }
    }

    private void OnOriginalScroll(ScrollChangedEvent e) => SyncScroll(e, _modifiedEditor);
    private void OnModifiedScroll(ScrollChangedEvent e)
    {
        SyncScroll(e, _originalEditor);
        (_overviewRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_movedStripRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SyncScroll(ScrollChangedEvent e, CodeEditor? target)
    {
        if (_syncingScroll || !RenderSideBySide || target?.ViewModel is not { } vm || (!e.ScrollTopChanged && !e.ScrollLeftChanged)) return;
        _syncingScroll = true;
        try
        {
            vm.ViewLayout.SetScrollPosition(
                new NewScrollPosition(e.ScrollLeftChanged ? e.ScrollLeft : null, e.ScrollTopChanged ? e.ScrollTop : null),
                ScrollType.Immediate);
        }
        finally
        {
            _syncingScroll = false;
        }
    }

    // ---- Gutter Indicators, Revert Arrows, Moved-Blocks Strip & Diff Overview Ruler ----

    private void DrawDiffIndicator(DrawingContext dc, CodeEditorGutterLine line, bool isOriginal)
    {
        if (!line.IsFirstOfModelLine || _diff is null) return;
        var hasHit = false;
        foreach (var c in _diff.Changes)
        {
            var range = isOriginal ? c.Original : c.Modified;
            if (!range.IsEmpty && line.ModelLineNumber >= range.StartLineNumber && line.ModelLineNumber < range.EndLineNumberExclusive)
            {
                hasHit = true;
                break;
            }
        }
        if (!hasHit) return;

        var pal = (_modifiedEditor ?? _originalEditor)!.Surface.Palette;
        var color = isOriginal ? pal.Error : pal.Info;
        var cx = line.Bounds.X + line.Bounds.Width * 0.5f;
        var cy = line.Bounds.Y + line.Bounds.Height * 0.5f;
        dc.FillRect(new Rect(cx - 3.5f, cy - 0.75f, 7f, 1.5f), color);
        if (!isOriginal)
        {
            dc.FillRect(new Rect(cx - 0.75f, cy - 3.5f, 1.5f, 7f), color);
        }
    }

    private DetailedLineRangeMapping? GetRevertableChangeAt(int modLine) =>
        _diff?.Changes.FirstOrDefault(c => !c.Modified.IsEmpty && c.Modified.StartLineNumber == modLine);

    private void DrawRevertArrow(DrawingContext dc, CodeEditorGutterLine line)
    {
        if (!line.IsFirstOfModelLine || !RenderSideBySide || IsReadOnly || GetRevertableChangeAt(line.ModelLineNumber) is null) return;
        var pal = _modifiedEditor!.Surface.Palette;
        var cx = line.Bounds.X + line.Bounds.Width * 0.5f;
        var cy = line.Bounds.Y + line.Bounds.Height * 0.5f;
        var pb = new PathBuilder();
        pb.MoveTo(new Point(cx - 3.5f, cy));
        pb.LineTo(new Point(cx + 3f, cy));
        pb.MoveTo(new Point(cx + 0.5f, cy - 2.5f));
        pb.LineTo(new Point(cx + 3.5f, cy));
        pb.LineTo(new Point(cx + 0.5f, cy + 2.5f));
        dc.StrokePath(pb.ToPath(), pal.GutterGlyph, new Stroke(1.3f, StrokeCap.Round, StrokeJoin.Round));
    }

    private bool OnRevertArrowClicked(CodeEditorGutterPointerEvent e)
    {
        if (GetRevertableChangeAt(e.ModelLineNumber) is not { } change) return false;
        return Revert(change);
    }

    private void RenderMovedBlocksStrip(DrawingSurfacePaintContext paint)
    {
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        var pal = (_modifiedEditor ?? _originalEditor)?.Surface.Palette;
        if (pal is null) return;

        dc.FillRect(new Rect(0, 0, size.Width, size.Height), pal.GutterBackground);
        dc.FillRect(new Rect(0, 0, 1f, size.Height), pal.GutterBorder);
        dc.FillRect(new Rect(size.Width - 1f, 0, 1f, size.Height), pal.GutterBorder);

        if (_diff is null || _diff.Moves.Count == 0 || _originalEditor is null || _modifiedEditor is null) return;
        foreach (var move in _diff.Moves)
        {
            var y1 = (float)_originalEditor.Surface.GetY(move.LineRangeMapping.Original.StartLineNumber) + 8f;
            var y2 = (float)_modifiedEditor.Surface.GetY(move.LineRangeMapping.Modified.StartLineNumber) + 8f;
            var pb = new PathBuilder();
            pb.MoveTo(new Point(1f, y1));
            pb.CubicTo(new Point(size.Width * 0.5f, y1), new Point(size.Width * 0.5f, y2), new Point(size.Width - 1f, y2));
            dc.StrokePath(pb.ToPath(), pal.Info, new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round));
        }
    }

    private void RenderOverviewRuler(DrawingSurfacePaintContext paint)
    {
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        var pal = (_modifiedEditor ?? _originalEditor)?.Surface.Palette;
        if (pal is null) return;

        dc.FillRect(new Rect(0, 0, size.Width, size.Height), pal.Background);
        dc.FillRect(new Rect(0, 0, 1f, size.Height), pal.GutterBorder);

        if (_diff is null || _originalEditor is null || _modifiedEditor is null) return;
        var oCount = Math.Max(1, _originalEditor.Model.GetLineCount());
        var mCount = Math.Max(1, _modifiedEditor.Model.GetLineCount());
        var halfW = (size.Width - 3f) * 0.5f;

        // Subtle viewport band showing current visible line window
        if (_modifiedEditor.ViewModel is { } mvm)
        {
            var vp = mvm.ViewLayout.GetLinesViewportData();
            var startModel = mvm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(Math.Max(1, vp.StartLineNumber), 1)).LineNumber;
            var endModel = mvm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(Math.Clamp(vp.EndLineNumber, 1, Math.Max(1, mvm.GetLineCount())), 1)).LineNumber;
            var vy = (float)((startModel - 1) / (double)mCount * size.Height);
            var vh = MathF.Max(8f, (float)((Math.Max(startModel, endModel) - startModel + 1) / (double)mCount * size.Height));
            dc.FillRect(new Rect(1f, vy, MathF.Max(1f, size.Width - 1f), vh), pal.MinimapSlider);
        }

        foreach (var c in _diff.Changes)
        {
            if (!c.Original.IsEmpty)
            {
                var y = (float)((c.Original.StartLineNumber - 1) / (double)oCount * size.Height);
                var h = MathF.Max(2f, (float)(c.Original.Length / (double)oCount * size.Height));
                dc.FillRect(new Rect(2f, y, halfW, h), CodeEditorPalette.WithAlpha(pal.Error, 0.7f));
            }
            if (!c.Modified.IsEmpty)
            {
                var y = (float)((c.Modified.StartLineNumber - 1) / (double)mCount * size.Height);
                var h = MathF.Max(2f, (float)(c.Modified.Length / (double)mCount * size.Height));
                dc.FillRect(new Rect(2f + halfW, y, halfW, h), CodeEditorPalette.WithAlpha(pal.Info, 0.7f));
            }
        }
    }

    private static void DrawHatchedEmptyZone(DrawingContext dc, Rect rect, CodeEditorPalette pal)
    {
        dc.FillRect(rect, CodeEditorPalette.WithAlpha(pal.GutterBackground, 0.65f));
        if (rect.Width <= 0 || rect.Height <= 0) return;
        // Single batched VectorPath for all diagonal stripes instead of N PathBuilder/StrokePath calls
        var pb = new PathBuilder();
        for (var x = rect.X - rect.Height; x < rect.Right; x += 10f)
        {
            pb.MoveTo(new Point(x, rect.Bottom));
            pb.LineTo(new Point(x + rect.Height, rect.Y));
        }
        dc.StrokePath(pb.ToPath(), CodeEditorPalette.WithAlpha(pal.GutterBorder, 0.55f), new Stroke(1f));
    }
}
