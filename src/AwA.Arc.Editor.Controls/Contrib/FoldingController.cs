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

    public static EditorAction ToggleFoldAction { get; } = EditorAction.Create(
        "editor.toggleFold", "Toggle Fold", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.ToggleFoldAtCursor(),
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.KeyL)));

    public static EditorAction FoldAllAction { get; } = EditorAction.Create(
        "editor.foldAll", "Fold All", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.SetAllCollapsed(true),
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.Digit0)));

    public static EditorAction UnfoldAllAction { get; } = EditorAction.Create(
        "editor.unfoldAll", "Unfold All", null,
        static (e, _) => e.GetContribution<FoldingController>(Id)?.SetAllCollapsed(false),
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.KeyJ)));

    public static IReadOnlyList<EditorAction> FoldLevelActions { get; } =
    [
        CreateFoldLevelAction(1, KeyCode.Digit1),
        CreateFoldLevelAction(2, KeyCode.Digit2),
        CreateFoldLevelAction(3, KeyCode.Digit3),
        CreateFoldLevelAction(4, KeyCode.Digit4),
        CreateFoldLevelAction(5, KeyCode.Digit5),
        CreateFoldLevelAction(6, KeyCode.Digit6),
        CreateFoldLevelAction(7, KeyCode.Digit7),
    ];

    private static EditorAction CreateFoldLevelAction(int level, KeyCode digitKey) =>
        EditorAction.Create(
            $"editor.foldLevel{level}",
            $"Fold Level {level}",
            null,
            (e, _) => e.GetContribution<FoldingController>(Id)?.FoldLevel(level),
            new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)digitKey)));

    private sealed class FoldRange(int startLine, int endLine)
    {
        public int StartLine { get; } = startLine;
        public int EndLine { get; } = endLine;
        public int Level { get; set; } = 1;
        public bool IsCollapsed { get; set; }
    }

    private readonly CodeEditor _editor;
    private readonly CodeEditorGutterColumn _column;
    private readonly IDisposable _columnReg;
    private readonly IDisposable _foldedStyle;
    private readonly IDisposable _afterStyle;
    private readonly Dictionary<int, FoldRange> _byStartLine = [];
    private string[] _decorationIds = [];
    private bool _hasHiddenAreas;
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
            IsInteractive = IsFoldableLine,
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

    public void ToggleFoldAtCursor()
    {
        EnsureUpToDate();
        if (_editor.GetPosition() is not { } pos) return;
        if (_byStartLine.TryGetValue(pos.LineNumber, out var exact))
        {
            exact.IsCollapsed = !exact.IsCollapsed;
            ApplyCollapsedAreas();
            return;
        }
        var match = _byStartLine.Values
            .Where(r => pos.LineNumber >= r.StartLine && pos.LineNumber <= r.EndLine)
            .OrderByDescending(r => r.StartLine)
            .FirstOrDefault();
        if (match is null) return;
        match.IsCollapsed = !match.IsCollapsed;
        ApplyCollapsedAreas();
    }

    public void SetAllCollapsed(bool collapsed)
    {
        EnsureUpToDate();
        foreach (var r in _byStartLine.Values) r.IsCollapsed = collapsed;
        ApplyCollapsedAreas();
    }

    public void FoldLevel(int level)
    {
        EnsureUpToDate();
        var target = Math.Clamp(level, 1, 7);
        foreach (var r in _byStartLine.Values)
        {
            r.IsCollapsed = r.Level == target;
        }
        ApplyCollapsedAreas();
    }

    public IReadOnlyList<CodeEditorFoldRange> GetCollapsedFoldRanges()
    {
        EnsureUpToDate();
        if (_byStartLine.Count == 0) return [];
        var list = new List<CodeEditorFoldRange>();
        foreach (var r in _byStartLine.Values)
        {
            if (r.IsCollapsed)
            {
                list.Add(new CodeEditorFoldRange(r.StartLine, r.EndLine));
            }
        }
        list.Sort(static (a, b) => a.StartLineNumber.CompareTo(b.StartLineNumber));
        return list;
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

    private const int MaxFoldScanLines = 10_000;

    private void RecomputeRanges()
    {
        _debounceTimer = null;
        _rangesDirty = false;
        if (_editor.Model.IsDisposed()) return;
        var prevCollapsed = _byStartLine.Values.Where(r => r.IsCollapsed).Select(r => r.StartLine).ToHashSet();
        _byStartLine.Clear();

        var model = _editor.Model;
        var lineCount = Math.Min(model.GetLineCount(), MaxFoldScanLines);
        var tabSize = model.GetOptions().TabSize;
        var stack = new Stack<(int Line, int Indent, bool CanOwnAllmanBrace)>();
        var lastNonEmptyLine = 0;

        for (var line = 1; line <= lineCount; line++)
        {
            // A view of the line, not a copy: only indentation and the trimmed ends are needed.
            var text = model.GetLineContentSpan(line);
            var trimmed = text.Trim();
            if (trimmed.IsEmpty) continue;

            var indent = ComputeIndent(text, tabSize);

            // Allman-style opening brace on its own line attaches to the declaration header immediately above it.
            if (trimmed.Length == 1 && trimmed[0] == '{'
                && stack.Count > 0
                && stack.Peek().Indent == indent
                && stack.Peek().CanOwnAllmanBrace)
            {
                lastNonEmptyLine = line;
                continue;
            }

            while (stack.Count > 0 && stack.Peek().Indent >= indent)
            {
                var top = stack.Pop();
                var end = lastNonEmptyLine;
                if (end > top.Line)
                {
                    _byStartLine[top.Line] = new FoldRange(top.Line, end) { IsCollapsed = prevCollapsed.Contains(top.Line) };
                }
            }

            var lastChar = trimmed[^1];
            var canOwnAllmanBrace = lastChar is not (';' or '}' or '{');
            stack.Push((line, indent, canOwnAllmanBrace));
            lastNonEmptyLine = line;
        }

        while (stack.Count > 0)
        {
            var top = stack.Pop();
            var end = lastNonEmptyLine;
            if (end > top.Line)
            {
                _byStartLine[top.Line] = new FoldRange(top.Line, end) { IsCollapsed = prevCollapsed.Contains(top.Line) };
            }
        }

        ComputeNestingLevels();
        ApplyCollapsedAreas();
        _column.Invalidate();
    }

    private void ComputeNestingLevels()
    {
        if (_byStartLine.Count == 0) return;
        var sorted = new List<FoldRange>(_byStartLine.Values);
        sorted.Sort(static (a, b) =>
        {
            var cmp = a.StartLine.CompareTo(b.StartLine);
            return cmp != 0 ? cmp : b.EndLine.CompareTo(a.EndLine);
        });

        var parents = new Stack<FoldRange>();
        for (var i = 0; i < sorted.Count; i++)
        {
            var r = sorted[i];
            while (parents.Count > 0 && parents.Peek().EndLine < r.StartLine)
            {
                parents.Pop();
            }
            r.Level = parents.Count + 1;
            parents.Push(r);
        }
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
        if (hidden.Count == 0 && _decorationIds.Length == 0 && !_hasHiddenAreas)
        {
            _column.Invalidate();
            return;
        }
        vm.SetHiddenAreas(hidden, Id);
        _hasHiddenAreas = hidden.Count > 0;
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

    private bool IsFoldableLine(int modelLine, bool isFirstOfModelLine)
    {
        if (!isFirstOfModelLine) return false;
        EnsureUpToDate();
        return _byStartLine.ContainsKey(modelLine);
    }

    private bool OnGutterClick(CodeEditorGutterPointerEvent e)
    {
        if (!e.IsFirstOfModelLine) return false;
        EnsureUpToDate();
        if (!_byStartLine.ContainsKey(e.ModelLineNumber)) return false;
        ToggleLine(e.ModelLineNumber);
        return true;
    }

    private static int ComputeIndent(ReadOnlySpan<char> line, int tabSize)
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
