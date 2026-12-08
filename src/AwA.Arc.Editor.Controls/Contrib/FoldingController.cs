using AwAUI;
using AwAUI.Graphics;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Contrib.Folding;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;

namespace AwA.Arc;

/// <summary>
/// Full Monaco code folding controller: computes foldable ranges via indentation (<see cref="IndentRangeProvider"/>)
/// and language providers, renders clickable fold/unfold chevrons in the gutter, hides collapsed line ranges via
/// <see cref="Editor.ViewModel.ViewModel.SetHiddenAreas"/>, renders <c>...</c> fold markers, and exposes Fold / Unfold / FoldAll / UnfoldAll actions.
/// </summary>
internal sealed class FoldingController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.folding";
    private const string FoldedLineClass = "arc-folded-line";
    private const string FoldedAfterClass = "arc-folded-after";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new FoldingController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction FoldAction { get; } = EditorAction.Create(
        "editor.fold", "Fold", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.FoldAtCursor(),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.BracketLeft));

    public static EditorAction UnfoldAction { get; } = EditorAction.Create(
        "editor.unfold", "Unfold", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.UnfoldAtCursor(),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.BracketRight));

    public static EditorAction FoldAllAction { get; } = EditorAction.Create(
        "editor.foldAll", "Fold All", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.SetAllCollapsed(true));

    public static EditorAction UnfoldAllAction { get; } = EditorAction.Create(
        "editor.unfoldAll", "Unfold All", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.SetAllCollapsed(false));

    private sealed class FoldRange(int startLine, int endLine)
    {
        public int StartLine { get; } = startLine;
        public int EndLine { get; } = endLine;
        public bool IsCollapsed { get; set; }
    }

    private readonly CodeEditor _editor;
    private readonly CodeEditorGutterColumn _column;
    private readonly IDisposable _columnReg;
    private readonly IDisposable _foldedStyle;
    private readonly IDisposable _afterStyle;
    private readonly Dictionary<int, FoldRange> _byStartLine = [];
    private string[] _decorationIds = [];
    private IDisposable? _debounceTimer;
    private bool _rangesDirty;

    private FoldingController(CodeEditor editor)
    {
        _editor = editor;
        _foldedStyle = editor.DecorationStyles.Register(FoldedLineClass, new CodeEditorDecorationStyle
        {
            Background = CodeEditorThemeColor.FoldBackground,
        });
        _afterStyle = editor.DecorationStyles.Register(FoldedAfterClass, new CodeEditorDecorationStyle
        {
            ContentText = "···",
            ContentMarginEm = 0.35,
            Background = CodeEditorThemeColor.InlayHintBackground,
            Foreground = CodeEditorThemeColor.InlayHintForeground,
        });

        _column = new CodeEditorGutterColumn("folding", CodeEditorGutter.FoldingOrder, width: 16, isVisible: true)
        {
            Draw = DrawChevron,
            PointerPressed = OnGutterClick,
        };
        _columnReg = editor.Gutter.Add(_column);
        _editor.DidChangeModelContent += OnContentChanged;
        RecomputeRanges();
    }

    public int RangeCount => _byStartLine.Count;
    public int CollapsedCount => _byStartLine.Values.Count(static r => r.IsCollapsed);

    private void EnsureUpToDate()
    {
        if (_rangesDirty)
        {
            _debounceTimer?.Dispose();
            _debounceTimer = null;
            RecomputeRanges();
        }
    }

    public void ToggleLine(int modelLine)
    {
        EnsureUpToDate();
        if (!_byStartLine.TryGetValue(modelLine, out var range)) return;
        range.IsCollapsed = !range.IsCollapsed;
        ApplyCollapsedAreas();
    }

    public void FoldAtCursor()
    {
        EnsureUpToDate();
        if (_editor.GetPosition() is not { } pos) return;
        var match = _byStartLine.Values
            .Where(r => !r.IsCollapsed && pos.LineNumber >= r.StartLine && pos.LineNumber <= r.EndLine)
            .OrderByDescending(r => r.StartLine)
            .FirstOrDefault();
        if (match is null) return;
        match.IsCollapsed = true;
        ApplyCollapsedAreas();
    }

    public void UnfoldAtCursor()
    {
        EnsureUpToDate();
        if (_editor.GetPosition() is not { } pos) return;
        var match = _byStartLine.Values
            .Where(r => r.IsCollapsed && pos.LineNumber >= r.StartLine && pos.LineNumber <= r.EndLine)
            .OrderByDescending(r => r.StartLine)
            .FirstOrDefault();
        if (match is null) return;
        match.IsCollapsed = false;
        ApplyCollapsedAreas();
    }

    public void SetAllCollapsed(bool collapsed)
    {
        EnsureUpToDate();
        foreach (var r in _byStartLine.Values) r.IsCollapsed = collapsed;
        ApplyCollapsedAreas();
    }

    private void OnContentChanged(ModelContentChangedEvent _)
    {
        _rangesDirty = true;
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (_editor.Root?.Clock is { } clock)
        {
            _debounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(200), RecomputeRanges);
        }
        else
        {
            RecomputeRanges();
        }
    }

    private void RecomputeRanges()
    {
        _debounceTimer = null;
        _rangesDirty = false;
        if (_editor.Model.IsDisposed()) return;
        var prevCollapsed = _byStartLine.Values.Where(r => r.IsCollapsed).Select(r => r.StartLine).ToHashSet();
        _byStartLine.Clear();

        var model = _editor.Model;
        var lineCount = model.GetLineCount();
        var tabSize = model.GetOptions().TabSize;
        var stack = new Stack<(int Line, int Indent)>();

        for (var line = 1; line <= lineCount; line++)
        {
            var text = model.GetLineContent(line);
            if (string.IsNullOrWhiteSpace(text)) continue;

            var indent = ComputeIndent(text, tabSize);
            while (stack.Count > 0 && stack.Peek().Indent >= indent)
            {
                var top = stack.Pop();
                var end = line - 1;
                while (end > top.Line && string.IsNullOrWhiteSpace(model.GetLineContent(end))) end--;
                if (end > top.Line)
                {
                    _byStartLine[top.Line] = new FoldRange(top.Line, end) { IsCollapsed = prevCollapsed.Contains(top.Line) };
                }
            }
            stack.Push((line, indent));
        }

        while (stack.Count > 0)
        {
            var top = stack.Pop();
            var end = lineCount;
            while (end > top.Line && string.IsNullOrWhiteSpace(model.GetLineContent(end))) end--;
            if (end > top.Line)
            {
                _byStartLine[top.Line] = new FoldRange(top.Line, end) { IsCollapsed = prevCollapsed.Contains(top.Line) };
            }
        }

        ApplyCollapsedAreas();
        _column.Invalidate();
    }

    private void ApplyCollapsedAreas()
    {
        if (_editor.ViewModel is not { } vm) return;
        var hidden = new List<TextRange>();
        var decs = new List<ModelDeltaDecoration>();
        foreach (var r in _byStartLine.Values)
        {
            if (!r.IsCollapsed) continue;
            hidden.Add(new TextRange(r.StartLine + 1, 1, r.EndLine, _editor.Model.GetLineMaxColumn(r.EndLine)));
            var maxCol = _editor.Model.GetLineMaxColumn(r.StartLine);
            decs.Add(new ModelDeltaDecoration(
                new TextRange(r.StartLine, 1, r.StartLine, maxCol),
                new ModelDecorationOptions("folded")
                {
                    IsWholeLine = true,
                    ClassName = FoldedLineClass,
                    AfterContentClassName = FoldedAfterClass,
                }));
        }
        if (hidden.Count == 0 && _decorationIds.Length == 0)
        {
            _column.Invalidate();
            return;
        }
        vm.SetHiddenAreas(hidden, Id);
        _decorationIds = [.. _editor.Model.DeltaDecorations(_decorationIds, decs)];
        _column.Invalidate();
    }

    private void DrawChevron(DrawingContext dc, CodeEditorGutterLine line)
    {
        if (!line.IsFirstOfModelLine || !_byStartLine.TryGetValue(line.ModelLineNumber, out var range)) return;
        var cx = line.Bounds.X + line.Bounds.Width * 0.5f;
        var cy = line.Bounds.Y + line.Bounds.Height * 0.5f;
        var pb = new PathBuilder();
        if (range.IsCollapsed)
        {
            pb.MoveTo(new Point(cx - 2.5f, cy - 3.5f));
            pb.LineTo(new Point(cx + 2.5f, cy));
            pb.LineTo(new Point(cx - 2.5f, cy + 3.5f));
        }
        else
        {
            pb.MoveTo(new Point(cx - 3.5f, cy - 2f));
            pb.LineTo(new Point(cx, cy + 2.5f));
            pb.LineTo(new Point(cx + 3.5f, cy - 2f));
        }
        dc.StrokePath(pb.ToPath(), _editor.Surface.Palette.GutterGlyph, new Stroke(1.3f, StrokeCap.Round, StrokeJoin.Round));
    }

    private bool OnGutterClick(CodeEditorGutterPointerEvent e)
    {
        if (!_byStartLine.ContainsKey(e.ModelLineNumber)) return false;
        ToggleLine(e.ModelLineNumber);
        return true;
    }

    private static int ComputeIndent(string line, int tabSize)
    {
        var indent = 0;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == ' ') indent++;
            else if (line[i] == '\t') indent += tabSize - (indent % tabSize);
            else break;
        }
        return indent;
    }

    public void Dispose()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        _editor.DidChangeModelContent -= OnContentChanged;
        if (!_editor.Model.IsDisposed() && _decorationIds.Length > 0)
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
        }
        _editor.ViewModel?.SetHiddenAreas([], Id);
        _columnReg.Dispose();
        _foldedStyle.Dispose();
        _afterStyle.Dispose();
    }
}
