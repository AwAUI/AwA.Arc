using System.Collections.ObjectModel;
using AwAUI;
using AwAUI.Graphics;
using AwA.Arc.Editor;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;

namespace AwA.Arc;

/// <summary>Kind of Git diff indicator shown in <see cref="CodeEditor"/>'s gutter and minimap.</summary>
public enum CodeEditorGitChangeKind
{
    Added,
    Modified,
    Deleted,
}

/// <summary>Immutable 1-based line range representing an added, modified, or deleted Git hunk.</summary>
public readonly record struct CodeEditorGitLineChange(
    int StartLineNumber,
    int EndLineNumber,
    CodeEditorGitChangeKind Kind);

/// <summary>Event arguments raised when the user clicks a Git diff indicator in <see cref="CodeEditor"/>'s gutter.</summary>
public sealed class CodeEditorGitChangeClickEventArgs : EventArgs
{
    public CodeEditorGitChangeClickEventArgs(int lineNumber, CodeEditorGitChangeKind kind)
    {
        LineNumber = lineNumber;
        Kind = kind;
    }

    /// <summary>1-based model line number that was clicked.</summary>
    public int LineNumber { get; }

    /// <summary>Git diff change kind associated with the clicked line.</summary>
    public CodeEditorGitChangeKind Kind { get; }
}

public sealed partial class CodeEditor
{
    // VS Code Dark Modern & Light Modern Git diff gutter / minimap palette
    private static readonly Color s_gitAddedDark = Color.FromRgba(0x2E, 0xA0, 0x43, 0xFF);
    private static readonly Color s_gitModifiedDark = Color.FromRgba(0x1B, 0x81, 0xA8, 0xFF);
    private static readonly Color s_gitDeletedDark = Color.FromRgba(0xF1, 0x4C, 0x4C, 0xFF);

    private static readonly Color s_gitAddedLight = Color.FromRgba(0x1A, 0x7F, 0x37, 0xFF);
    private static readonly Color s_gitModifiedLight = Color.FromRgba(0x09, 0x69, 0xDA, 0xFF);
    private static readonly Color s_gitDeletedLight = Color.FromRgba(0xCF, 0x22, 0x2E, 0xFF);

    private readonly record struct NormalizedGitHunk(int StartLine, int EndLine, CodeEditorGitChangeKind Kind, bool DeletedAtTop);

    private CodeEditorGitLineChange[] _gitLineChanges = [];
    private IReadOnlyList<CodeEditorGitLineChange> _gitLineChangesView = ReadOnlyCollection<CodeEditorGitLineChange>.Empty;
    private NormalizedGitHunk[] _gitHunks = [];
    private int[] _gitPrefixMaxEnd = [];

    /// <summary>Raised when the user clicks a Git diff indicator in the gutter.</summary>
    public event EventHandler<CodeEditorGitChangeClickEventArgs>? GitChangeClicked;

    /// <summary>
    /// Replaces the Git diff indicators projected onto this editor's gutter and minimap.
    /// The input is defensively copied and sorted; invalid ranges are normalized safely without throwing.
    /// </summary>
    public void SetGitLineChanges(IReadOnlyList<CodeEditorGitLineChange>? changes)
    {
        CodeEditorGitLineChange[] nextPublic;
        NormalizedGitHunk[] nextHunks;
        if (changes is null || changes.Count == 0)
        {
            nextPublic = [];
            nextHunks = [];
        }
        else
        {
            var list = new List<NormalizedGitHunk>(changes.Count);
            for (var i = 0; i < changes.Count; i++)
            {
                var c = changes[i];
                if (c.Kind == CodeEditorGitChangeKind.Deleted)
                {
                    var atTop = c.StartLineNumber <= 0;
                    var start = Math.Max(1, c.StartLineNumber);
                    var end = Math.Max(start, c.EndLineNumber);
                    list.Add(new NormalizedGitHunk(start, end, CodeEditorGitChangeKind.Deleted, atTop));
                }
                else
                {
                    if (c.StartLineNumber < 1 && c.EndLineNumber < 1) continue;
                    var start = Math.Max(1, c.StartLineNumber);
                    var end = Math.Max(start, c.EndLineNumber);
                    list.Add(new NormalizedGitHunk(start, end, c.Kind, DeletedAtTop: false));
                }
            }

            if (list.Count == 0)
            {
                nextPublic = [];
                nextHunks = [];
            }
            else
            {
                list.Sort(static (a, b) =>
                {
                    var cmp = a.StartLine.CompareTo(b.StartLine);
                    if (cmp != 0) return cmp;
                    cmp = a.EndLine.CompareTo(b.EndLine);
                    if (cmp != 0) return cmp;
                    cmp = a.Kind.CompareTo(b.Kind);
                    if (cmp != 0) return cmp;
                    return a.DeletedAtTop.CompareTo(b.DeletedAtTop);
                });

                nextHunks = [.. list];
                nextPublic = new CodeEditorGitLineChange[nextHunks.Length];
                for (var i = 0; i < nextHunks.Length; i++)
                {
                    var h = nextHunks[i];
                    nextPublic[i] = new CodeEditorGitLineChange(h.StartLine, h.EndLine, h.Kind);
                }
            }
        }

        if (AreGitHunkListsEqual(_gitHunks, nextHunks))
        {
            return;
        }

        _gitLineChanges = nextPublic;
        _gitLineChangesView = nextPublic.Length == 0
            ? ReadOnlyCollection<CodeEditorGitLineChange>.Empty
            : Array.AsReadOnly(nextPublic);
        _gitHunks = nextHunks;

        if (nextHunks.Length == 0)
        {
            _gitPrefixMaxEnd = [];
        }
        else
        {
            var prefixMax = new int[nextHunks.Length];
            var maxEnd = 0;
            for (var i = 0; i < nextHunks.Length; i++)
            {
                if (nextHunks[i].EndLine > maxEnd) maxEnd = nextHunks[i].EndLine;
                prefixMax[i] = maxEnd;
            }
            _gitPrefixMaxEnd = prefixMax;
        }

        Gutter.GitDiff.IsVisible = _gitHunks.Length > 0;
        Gutter.GitDiff.Invalidate();
        _surface.InvalidateLayers(CodeEditorLayers.Gutter | CodeEditorLayers.Minimap);
    }

    /// <summary>Clears all Git diff indicators from the gutter and minimap.</summary>
    public void ClearGitLineChanges() => SetGitLineChanges(null);

    /// <summary>Returns a read-only snapshot of the current Git line changes.</summary>
    public IReadOnlyList<CodeEditorGitLineChange> GetGitLineChanges() => _gitLineChangesView;

    private void InitializeGitGutter()
    {
        var gitCol = Gutter.GitDiff;
        gitCol.Draw = DrawGitDiffColumn;
        gitCol.PointerPressed = OnGitDiffPointerPressed;
        gitCol.IsInteractive = IsGitDiffInteractive;
    }

    private bool IsGitDiffInteractive(int modelLine, bool _) =>
        !Model.IsDisposed()
        && _gitHunks.Length > 0
        && TryQueryGitLine(modelLine, out _, out _, out _, out _);

    private static bool AreGitHunkListsEqual(NormalizedGitHunk[] current, NormalizedGitHunk[] next)
    {
        if (current.Length != next.Length) return false;
        for (var i = 0; i < current.Length; i++)
        {
            if (current[i] != next[i]) return false;
        }
        return true;
    }

    private bool IsGitDarkPalette()
    {
        if (_useVsCodeDarkModernPalette) return true;
        var bg = _surface.Palette.Background;
        // Relative luminance threshold on editor background keeps gutter & minimap colors consistent with theme.
        return (0.2126f * bg.R + 0.7152f * bg.G + 0.0722f * bg.B) < 0.5f;
    }

    private static Color ResolveGitColor(CodeEditorGitChangeKind kind, bool isDark) => kind switch
    {
        CodeEditorGitChangeKind.Added => isDark ? s_gitAddedDark : s_gitAddedLight,
        CodeEditorGitChangeKind.Modified => isDark ? s_gitModifiedDark : s_gitModifiedLight,
        _ => isDark ? s_gitDeletedDark : s_gitDeletedLight,
    };

    private bool TryQueryGitLine(
        int modelLine,
        out bool hasAdded,
        out bool hasModified,
        out bool hasDeleted,
        out bool deletedAtTop)
    {
        hasAdded = false;
        hasModified = false;
        hasDeleted = false;
        deletedAtTop = false;

        var hunks = _gitHunks;
        if (hunks.Length == 0 || modelLine < 1) return false;

        // Binary search for the last hunk whose StartLine <= modelLine.
        var lo = 0;
        var hi = hunks.Length - 1;
        var lastCandidate = -1;
        while (lo <= hi)
        {
            var mid = lo + ((hi - lo) >> 1);
            if (hunks[mid].StartLine <= modelLine)
            {
                lastCandidate = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }

        if (lastCandidate < 0) return false;

        var prefixMax = _gitPrefixMaxEnd;
        for (var i = lastCandidate; i >= 0 && prefixMax[i] >= modelLine; i--)
        {
            var h = hunks[i];
            if (h.EndLine < modelLine) continue;
            switch (h.Kind)
            {
                case CodeEditorGitChangeKind.Added:
                    hasAdded = true;
                    break;
                case CodeEditorGitChangeKind.Modified:
                    hasModified = true;
                    break;
                case CodeEditorGitChangeKind.Deleted:
                    hasDeleted = true;
                    if (h.DeletedAtTop) deletedAtTop = true;
                    break;
            }
        }

        return hasAdded || hasModified || hasDeleted;
    }

    private void DrawGitDiffColumn(DrawingContext dc, CodeEditorGutterLine line)
    {
        if (Model.IsDisposed() || _gitHunks.Length == 0) return;
        if (!TryQueryGitLine(line.ModelLineNumber, out var hasAdded, out var hasModified, out var hasDeleted, out var deletedAtTop))
        {
            return;
        }

        var isDark = IsGitDarkPalette();
        var bounds = line.Bounds;
        var barW = 3f;
        var barX = bounds.X + MathF.Max(0f, (bounds.Width - barW) * 0.5f);

        if (hasModified)
        {
            dc.FillRect(new Rect(barX, bounds.Y, barW, bounds.Height), ResolveGitColor(CodeEditorGitChangeKind.Modified, isDark));
        }
        else if (hasAdded)
        {
            dc.FillRect(new Rect(barX, bounds.Y, barW, bounds.Height), ResolveGitColor(CodeEditorGitChangeKind.Added, isDark));
        }

        if (hasDeleted && line.IsFirstOfModelLine)
        {
            var triH = MathF.Min(7f, MathF.Max(4f, bounds.Height * 0.42f));
            var triW = MathF.Min(4.5f, MathF.Max(3f, bounds.Width - 1f));
            var triX = bounds.X + 1f;
            var triY = deletedAtTop
                ? bounds.Y
                : MathF.Max(bounds.Y, bounds.Y + bounds.Height - triH);

            var pb = new PathBuilder();
            pb.MoveTo(new Point(triX, triY));
            pb.LineTo(new Point(triX + triW, triY + triH * 0.5f));
            pb.LineTo(new Point(triX, triY + triH));
            pb.Close();
            dc.FillPath(pb.ToPath(), ResolveGitColor(CodeEditorGitChangeKind.Deleted, isDark));
        }
    }

    private bool OnGitDiffPointerPressed(CodeEditorGutterPointerEvent e)
    {
        if (Model.IsDisposed() || _gitHunks.Length == 0) return false;
        if (!TryQueryGitLine(e.ModelLineNumber, out var hasAdded, out var hasModified, out var hasDeleted, out _))
        {
            return false;
        }

        var kind = hasModified
            ? CodeEditorGitChangeKind.Modified
            : hasAdded
                ? CodeEditorGitChangeKind.Added
                : CodeEditorGitChangeKind.Deleted;

        GitChangeClicked?.Invoke(this, new CodeEditorGitChangeClickEventArgs(e.ModelLineNumber, kind));
        return true;
    }

    internal void RenderMinimapGitChanges(
        DrawingContext dc,
        EditorViewModel vm,
        float minimapLeft,
        int startViewLine,
        int endViewLine,
        double pxPerLine,
        bool projected,
        int modelLineCount)
    {
        var hunks = _gitHunks;
        if (hunks.Length == 0 || modelLineCount <= 0) return;

        var isDark = IsGitDarkPalette();
        var stripX = minimapLeft + 1f;
        const float stripW = 3f;

        for (var i = 0; i < hunks.Length; i++)
        {
            var h = hunks[i];
            if (h.StartLine > modelLineCount) continue;
            var mStart = Math.Clamp(h.StartLine, 1, modelLineCount);
            var mEnd = Math.Clamp(h.EndLine, mStart, modelLineCount);

            int vStart;
            int vEnd;
            if (projected)
            {
                var vr = vm.CoordinatesConverter.ConvertModelRangeToViewRange(
                    new TextRange(mStart, 1, mEnd, Model.GetLineMaxColumn(mEnd)));
                vStart = vr.StartLineNumber;
                vEnd = vr.EndLineNumber;
            }
            else
            {
                vStart = mStart;
                vEnd = mEnd;
            }

            if (vEnd < startViewLine || vStart > endViewLine) continue;

            var clampedStart = Math.Max(startViewLine, vStart);
            var clampedEnd = Math.Min(endViewLine, vEnd);
            var y = (float)((clampedStart - startViewLine) * pxPerLine);
            var height = h.Kind == CodeEditorGitChangeKind.Deleted
                ? MathF.Max(2f, (float)pxPerLine)
                : MathF.Max(2f, (float)((clampedEnd - clampedStart + 1) * pxPerLine));

            dc.FillRect(new Rect(stripX, y, stripW, height), ResolveGitColor(h.Kind, isDark));
        }
    }
}
