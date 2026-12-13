using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class EditorDocumentTests
{
    [Fact]
    public void LongGridMaterializesOnlyThePaintWindowAndRetainsTabHitTesting()
    {
        using var host = new ArcTestHost();
        var editor = new CodeEditor();
        host.Mount(editor);
        using var cache = new CodeEditorTextCache(editor.Surface.Metrics);
        var text = new string('a', 32768) + "\t" + new string('b', 32768);
        var line = cache.GetLine(text, 4, null);
        Assert.True(line.IsFastPath);
        Assert.Equal(0, line.MaterializedPieceCount);
        var step = editor.Surface.Metrics.CharWidth;
        Assert.Equal((text.Length + 3) * step, line.Width, 5);
        foreach (int column in new[] { 1, 129, 32769, 32770, text.Length + 1, 1 })
        {
            var x = line.GetX(column);
            var left = Math.Max(0, x - 400);
            using var dc = new AwAUI.Graphics.DrawingContext(64);
            line.Draw(dc, default, -left, 0, left, left + 800);
            Assert.InRange(line.MaterializedPieceCount, 1, (int)Math.Ceiling(800 / (128 * step)) + 2);
            Assert.Equal(column, line.GetColumn(x));
        }
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void ContinuousTypingAtPieceBoundaryPreservesFollowingLinesAndHistory(string eol)
    {
        string initial = "left|right" + eol + "tail";
        using var doc = new EditorDocument(new Uri("file:///typing.txt"), initial);
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        editor.FocusEditor();
        editor.SetPosition(new TextPosition(1, 5));
        host.TypeText("a");
        var snapshot = doc.CaptureTextSnapshot();
        for (int i = 0; i < 256; i++)
        {
            Assert.Equal("tail", doc.GetLineContent(2));
            host.TypeText("b");
            Assert.Equal(12 + i + eol.Length, doc.GetOffsetAt(new TextPosition(2, 1)));
        }
        var expected = "lefta" + new string('b', 256) + "|right" + eol + "tail";
        Assert.Equal(expected, doc.GetText());
        Assert.Equal("lefta|right" + eol + "tail", snapshot.GetText());
        while (doc.CanUndo) Assert.True(doc.Undo());
        Assert.Equal(initial, doc.GetText());
        while (doc.CanRedo) Assert.True(doc.Redo());
        Assert.Equal(expected, doc.GetText());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LineHeightsPreserveInsertionPointsAndViewportOwnsItsOffsets()
    {
        var heights = new LineHeightsManager(10, []);
        Assert.Equal(100, heights.GetAccumulatedLineHeightsIncludingLineNumber(10));
        heights.InsertOrChangeCustomLineHeight("later", 8, 8, 17);
        heights.InsertOrChangeCustomLineHeight("early", 2, 2, 20);
        heights.InsertOrChangeCustomLineHeight("overlap", 2, 2, 23);
        Assert.Equal(10, heights.HeightForLineNumber(1));
        Assert.Equal(23, heights.HeightForLineNumber(2));
        Assert.Equal(83, heights.GetAccumulatedLineHeightsIncludingLineNumber(7));
        Assert.Equal(120, heights.GetAccumulatedLineHeightsIncludingLineNumber(10));
        heights.RemoveCustomLineHeight("overlap");
        Assert.Equal(20, heights.HeightForLineNumber(2));

        var layout = new LinesLayout(400, 10, 0, 0, []);
        var tall = layout.GetLinesViewportData(0, 2500);
        var small = layout.GetLinesViewportData(100, 150);
        Assert.Equal(250, tall.RelativeVerticalOffset.Count);
        Assert.Equal(2490, tall.RelativeVerticalOffset[249]);
        Assert.Equal(100, small.RelativeVerticalOffset[0]);
        Assert.Equal(0, tall.RelativeVerticalOffset[0]);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void JoinedLongLineAndSnapshotsStayCorrectAcrossEdits(string eol)
    {
        var line = new string('a', 65536);
        using var doc = new EditorDocument(new Uri("file:///long.txt"), line + eol + "tail");
        var original = doc.CaptureTextSnapshot();
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version,
            [new EditorDocumentEdit(1, 2, 1, 2, "x"), new EditorDocumentEdit(1, 400, 1, 401, "\U0001F680"),
             new EditorDocumentEdit(1, 65000, 1, 65001, "z")]));
        var expected = line.Remove(64999, 1).Insert(64999, "z").Remove(399, 1).Insert(399, "\U0001F680").Insert(1, "x");
        Assert.Equal(expected, doc.GetLineContent(1));
        Assert.Equal("tail", doc.GetLineContent(2));
        Assert.True(doc.Model.GetLineContentSpan(1).SequenceEqual(expected));
        var edited = doc.Model.CreateTextSnapshot();
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 3, "")]));
        Assert.Equal(expected[2..], doc.GetLineContent(1));
        Assert.True(doc.Undo());
        Assert.Equal(expected, doc.GetLineContent(1));
        Assert.True(doc.Undo());
        Assert.Equal(line, doc.GetLineContent(1));
        Assert.Equal(line + eol + "tail", original.GetText());
        Assert.Equal(expected, edited.GetLineContent(1));
        Assert.Equal("tail", edited.GetLineContent(2));
        Assert.Equal(expected.Length + eol.Length, edited.GetOffsetAt(2, 1));
    }

    [Fact]
    public void ConsecutiveEditsKeepEarlierSnapshotLineBoundaries()
    {
        using var doc = new EditorDocument(new Uri("file:///snapshot-lines.txt"), "prefix\nsuffix");
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        editor.FocusEditor();
        editor.SetPosition(new TextPosition(1, 7));
        for (int i = 0; i < 60; i++) host.TypeText("x");
        var snapshot = doc.Model.CreateTextSnapshot();
        string expected = "prefix" + new string('x', 60);
        for (int i = 0; i < 20; i++)
            doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 1, "y\n")]));
        Assert.Equal(expected, snapshot.GetLineContent(1));
        Assert.Equal("suffix", snapshot.GetLineContent(2));
        Assert.Equal(expected + "\nsuffix", snapshot.GetText());
        Assert.Equal(string.Concat(Enumerable.Repeat("y\n", 20)) + snapshot.GetText(), doc.GetText());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MinimapIncrementalEditsMatchFreshPaint(bool wrap)
    {
        using var doc = new EditorDocument(new Uri("file:///map.txt"), string.Concat(Enumerable.Repeat("   text\n", 900)));
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc) { ShowMinimap = true, WordWrap = wrap };
        host.Mount(editor);
        void ComparePaint()
        {
            host.Frame();
            using var updated = host.RenderBitmap();
            editor.Surface.ResetMinimap();
            editor.Surface.InvalidateLayers(CodeEditorLayers.Minimap);
            host.Frame();
            using var fresh = host.RenderBitmap();
            Assert.Equal(0, ArcTestHost.CountDifferentPixels(updated, fresh, 0));
        }
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version,
            [new EditorDocumentEdit(4, 1, 4, 8, new string('a', 220)), new EditorDocumentEdit(12, 1, 12, 8, "\t")]));
        ComparePaint();
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(7, 1, 7, 1, "  xyz\n")]));
        ComparePaint();
        Assert.True(doc.Undo());
        ComparePaint();
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("plaintext")]
    [InlineData("csharp")]
    public void BracketsStayPairedAcrossLongTextAndLineEdits(string languageId)
    {
        var gap = string.Concat(Enumerable.Repeat("    int n = 42;\n", 1024));
        using var doc = new EditorDocument(new Uri("file:///pairs.cs"), "{\n" + gap + "}\n", languageId);
        var language = BuiltInLanguages.All.Single(lang => lang.Id == "csharp");
        using var configuration = languageId == language.Id
            ? doc.Services.LanguageConfigurationService.Register(language.Id, language.CreateConfiguration())
            : null;
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        void CheckPair(int expectedLine)
        {
            doc.Model.Tokenization.ForceTokenization(doc.LineCount);
            host.Frame();
            var brackets = doc.Model.GetBracketPairs(doc.Services.LanguageConfigurationService);
            var pair = brackets.MatchBracket(new TextPosition(1, 2));
            Assert.NotNull(pair);
            Assert.Equal(expectedLine, pair.Value.Close.StartLineNumber);
        }
        CheckPair(1026);
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(2, 1, 2, 1, new string(' ', 97))]));
        CheckPair(1026);
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(17, 1, 17, 1, "{\n}\n")]));
        CheckPair(1028);
        Assert.True(doc.Undo());
        CheckPair(1026);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ChunkedLinesBypassHistoryAndSmallerLinesRespectByteBudget()
    {
        using var cache = new CodeEditorTextCache(CodeEditorTextMetrics.CreatePlaceholder(["monospace"], 14));
        for (int i = 0; i < 40; i++)
            Assert.True(cache.GetLine(new string('x', 65536) + i, 4, null).PieceCount > 1);
        Assert.Equal(0, cache.Count);
        for (int i = 0; i < 512; i++)
            cache.GetLine(new string('x', 1900) + i, 4, null);
        Assert.InRange(cache.Count, 1, 511);
        Assert.InRange(cache.EstimatedBytes, 1L, CodeEditorTextCache.ByteBudget);
        var last = cache.GetLine("last", 4, null);
        Assert.Same(last, cache.GetLine("last", 4, null));
        cache.Clear();
        Assert.Equal(0L, cache.EstimatedBytes);
    }

    [Fact]
    public void TextSnapshotSurvivesFurtherEditingAndDisposal()
    {
        EditorDocumentSnapshot snapshot;
        using (var document = new EditorDocument(new Uri("file:///snapshot.txt"), "one\ntwo"))
        using (var host = new ArcTestHost())
        {
            var editor = new CodeEditor(document);
            host.Mount(editor);
            editor.FocusEditor();
            host.TypeText("x");
            snapshot = document.CaptureTextSnapshot();
            host.TypeText("more");
            Assert.False(snapshot.ContentEquals(document.CaptureTextSnapshot()));
        }
        using var equivalent = new EditorDocument(new Uri("file:///same.txt"), "xone\ntwo");
        Assert.True(snapshot.ContentEquals(equivalent.CaptureTextSnapshot()));
        Assert.True(snapshot.ContentEquals("xone\ntwo"));
        Assert.Equal("xone\ntwo", snapshot.GetText());
    }

    [Fact]
    public void InputCanRevealOffscreenPositionBeforeScrollCompletes()
    {
        using var document = new EditorDocument(new Uri("file:///reveal.txt"), string.Concat(Enumerable.Repeat("abc\n", 500)));
        using var host = new ArcTestHost();
        var editor = new CodeEditor(document);
        host.Mount(editor);
        editor.FocusEditor();
        editor.SetPosition(new TextPosition(400, 2));
        host.TypeText("x");
        host.AdvanceClock(500);
        Assert.Equal("axbc", document.GetLineContent(400));
        Assert.True(editor.ViewModel!.ViewLayout.GetCurrentScrollTop() > 0);
        editor.SetPosition(new TextPosition(1, 2));
        host.TypeText("y");
        Assert.Equal("aybc", document.GetLineContent(1));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RevealInOneViewDoesNotScrollTheOther()
    {
        var text = string.Join('\n', Enumerable.Range(1, 500).Select(i => $"line {i}"));
        using var doc = new EditorDocument(new Uri("file:///long.txt"), text);
        using var left = new ArcTestHost();
        using var right = new ArcTestHost();
        var a = new CodeEditor(doc);
        var b = new CodeEditor(doc);
        left.Mount(a);
        right.Mount(b);
        b.RevealLineInCenter(400);
        right.AdvanceClock(500);
        left.Frame();
        Assert.True(b.ViewModel!.ViewLayout.GetCurrentScrollTop() > 0);
        Assert.Equal(0d, a.ViewModel!.ViewLayout.GetCurrentScrollTop());
    }

    [Fact]
    public void SharedDocumentKeepsHistoryWithZeroViewsAndDefersDisposal()
    {
        using var document = new EditorDocument(new Uri("file:///shared.cs"), "int number;", "csharp");
        var original = document.AlternativeVersion;
        int changes = 0;
        document.Changed += () => changes++;
        _ = new CodeEditor(document);
        Assert.Equal(0, document.ViewCount);
        using (var first = new ArcTestHost())
        {
            var a = new CodeEditor(document);
            first.Mount(a);
            a.FocusEditor();
            first.TypeText("x");
            Assert.Equal(1, document.ViewCount);
            Assert.NotEqual(original, document.AlternativeVersion);
            Assert.True(a.CanUndo);
        }
        Assert.Equal(0, document.ViewCount);
        Assert.False(document.Model.IsDisposed());
        using (var second = new ArcTestHost())
        {
            var b = new CodeEditor(document);
            second.Mount(b);
            Assert.True(b.Undo());
            Assert.Equal("int number;", document.GetText());
            Assert.Equal(original, document.AlternativeVersion);
            Assert.Equal(2, changes);
            document.Dispose();
            Assert.False(document.Model.IsDisposed());
            Assert.Throws<ObjectDisposedException>(() => new CodeEditor(document));
        }
        Assert.True(document.Model.IsDisposed());
    }

    [Fact]
    public void TwoViewsTrackOneModelWithIndependentCursors()
    {
        using var doc = new EditorDocument(new Uri("file:///test.txt"), "one\ntwo");
        using var left = new ArcTestHost();
        var a = new CodeEditor(doc);
        left.Mount(a);
        a.SetPosition(new TextPosition(1, 2));
        using (var right = new ArcTestHost())
        {
            var b = new CodeEditor(doc);
            right.Mount(b);
            Assert.Equal(2, doc.ViewCount);
            b.FocusEditor();
            b.SetPosition(new TextPosition(2, 2));
            right.TypeText("X");
            left.Frame();
            Assert.Equal("one\ntXwo", a.GetText());
            Assert.Equal(new TextPosition(1, 2), a.GetPosition());
            Assert.Equal(new TextPosition(2, 3), b.GetPosition());
        }
        Assert.Equal(1, doc.ViewCount);
        Assert.True(a.Undo());
        Assert.Equal("one\ntwo", doc.GetText());
        Assert.Empty(left.Diagnostics);
    }

    [Fact]
    public void BatchEditOnSurrogateDocumentKeepsIndependentViewsAndSingleUndo()
    {
        using var doc = new EditorDocument(new Uri("file:///unicode.txt"), "a😀中\nsecond line");
        var initialVersion = doc.Version;
        var initialAltVersion = doc.AlternativeVersion;

        // "a😀中": 'a'=col1 (off0), '😀'=col2..3 (off1..2), '中'=col4 (off3), eol=col5 (off4).
        Assert.Equal(3, doc.GetOffsetAt(new TextPosition(1, 4)));
        Assert.Equal(new TextPosition(1, 4), doc.GetPositionAt(3));
        Assert.False(doc.TryGetOffsetAt(new TextPosition(1, 3), out _));
        Assert.False(doc.TryGetPositionAt(2, out _));

        using var left = new ArcTestHost();
        using var right = new ArcTestHost();
        var viewA = new CodeEditor(doc);
        var viewB = new CodeEditor(doc);
        left.Mount(viewA);
        right.Mount(viewB);

        viewA.SetPosition(new TextPosition(1, 1));
        viewB.SetPosition(new TextPosition(2, 5));

        var events = new List<EditorDocumentContentChangedEvent>();
        int legacyChanged = 0;
        doc.ContentChanged += e => events.Add(e);
        doc.Changed += () => legacyChanged++;

        var batch = new EditorDocumentEditBatch(
            initialVersion,
            [new EditorDocumentEdit(1, 4, 1, 5, "新")])
        {
            Source = "extension.applyEdit",
            UndoGroupId = "ext-group-1",
        };

        var result = doc.ApplyEdits(batch);
        left.Frame();
        right.Frame();

        Assert.True(result.Applied);
        Assert.True(result.Changed);
        Assert.Equal(EditorDocumentEditFailureReason.None, result.FailureReason);
        Assert.Equal(initialVersion, result.VersionBefore);
        Assert.Equal(initialVersion + 1, result.VersionAfter);
        Assert.Equal("a😀新\nsecond line", doc.GetText());
        Assert.Equal("a😀新\nsecond line", viewA.GetText());
        Assert.Equal("a😀新\nsecond line", viewB.GetText());
        Assert.Equal(new TextPosition(1, 1), viewA.GetPosition());
        Assert.Equal(new TextPosition(2, 5), viewB.GetPosition());
        Assert.True(viewA.CanUndo);
        Assert.True(viewB.CanUndo);

        var changeEvt = Assert.Single(events);
        Assert.Equal(1, legacyChanged);
        Assert.Equal(result.VersionAfter, changeEvt.Version);
        Assert.False(changeEvt.IsUndoing);
        Assert.False(changeEvt.IsRedoing);
        Assert.False(changeEvt.IsFlush);
        Assert.Equal("extension.applyEdit", changeEvt.Source);
        var delta = Assert.Single(changeEvt.Changes);
        Assert.Equal(new TextRange(1, 4, 1, 5), delta.Range);
        Assert.Equal(3, delta.RangeOffset);
        Assert.Equal(1, delta.RangeLength);
        Assert.Equal("新", delta.Text);

        // Replaying the same request with stale version must be rejected with zero side effects.
        var replay = doc.ApplyEdits(batch);
        Assert.False(replay.Applied);
        Assert.False(replay.Changed);
        Assert.Equal(EditorDocumentEditFailureReason.VersionMismatch, replay.FailureReason);
        Assert.Equal(initialVersion, replay.ExpectedVersion);
        Assert.Equal(result.VersionAfter, replay.VersionAfter);
        Assert.Equal("a😀新\nsecond line", doc.GetText());
        Assert.Single(events);
        Assert.Equal(1, legacyChanged);

        // Undo from the second view reverts both views in one step and restores AlternativeVersion.
        Assert.True(viewB.Undo());
        left.Frame();
        right.Frame();
        Assert.Equal("a😀中\nsecond line", doc.GetText());
        Assert.Equal("a😀中\nsecond line", viewA.GetText());
        Assert.Equal("a😀中\nsecond line", viewB.GetText());
        Assert.Equal(initialAltVersion, doc.AlternativeVersion);
        Assert.False(viewA.CanUndo);
        Assert.False(viewB.CanUndo);
        Assert.True(viewA.CanRedo);
        Assert.True(viewB.CanRedo);
        Assert.Equal(2, events.Count);
        Assert.True(events[1].IsUndoing);
        Assert.False(events[1].IsRedoing);

        // Redo from the first view restores the edited text in one step.
        Assert.True(viewA.Redo());
        left.Frame();
        right.Frame();
        Assert.Equal("a😀新\nsecond line", doc.GetText());
        Assert.Equal("a😀新\nsecond line", viewB.GetText());
        Assert.Equal(3, events.Count);
        Assert.True(events[2].IsRedoing);
        Assert.Empty(left.Diagnostics);
        Assert.Empty(right.Diagnostics);
    }

    [Fact]
    public void MultiEditBatchTouchingAndSamePointInsertsUndoAndRedoInSingleStep()
    {
        using var doc = new EditorDocument(new Uri("file:///multi.txt"), "alpha\nbeta\ngamma");
        var v1 = doc.Version;
        var alt1 = doc.AlternativeVersion;
        int eventCount = 0;
        doc.ContentChanged += _ => eventCount++;

        // Out-of-order across lines, touching ranges on line 2, and two inserts at the same point on line 1.
        var batch = new EditorDocumentEditBatch(
            v1,
            [
                new EditorDocumentEdit(3, 1, 3, 6, "GAMMA"),
                new EditorDocumentEdit(1, 1, 1, 1, "["),
                new EditorDocumentEdit(1, 1, 1, 1, "A:"),
                new EditorDocumentEdit(2, 1, 2, 3, "BE"),
                new EditorDocumentEdit(2, 3, 2, 5, "TA"),
            ]);

        var result = doc.ApplyEdits(batch);
        Assert.True(result.Applied);
        Assert.True(result.Changed);
        Assert.Equal(1, eventCount);
        Assert.Equal("[A:alpha\nBETA\nGAMMA", doc.GetText());
        Assert.True(doc.CanUndo);

        Assert.True(doc.Undo());
        Assert.Equal("alpha\nbeta\ngamma", doc.GetText());
        Assert.Equal(alt1, doc.AlternativeVersion);
        Assert.False(doc.CanUndo);
        Assert.True(doc.CanRedo);
        Assert.Equal(2, eventCount);

        Assert.True(doc.Redo());
        Assert.Equal("[A:alpha\nBETA\nGAMMA", doc.GetText());
        Assert.Equal(3, eventCount);
    }

    [Fact]
    public void BatchEditPreservesPriorTypingUndoHistoryAndNeverExposesSetText()
    {
        Assert.Null(typeof(EditorDocument).GetMethod("SetText"));

        using var doc = new EditorDocument(new Uri("file:///history.txt"), "hello");
        using var host = new ArcTestHost();
        var view = new CodeEditor(doc);
        host.Mount(view);
        view.FocusEditor();
        view.SetPosition(new TextPosition(1, 6));
        host.TypeText("!");
        Assert.Equal("hello!", doc.GetText());

        var afterTypingVersion = doc.Version;
        var batchResult = doc.ApplyEdits(new EditorDocumentEditBatch(
            afterTypingVersion,
            [new EditorDocumentEdit(1, 1, 1, 6, "HELLO")]));
        Assert.True(batchResult.Applied);
        Assert.Equal("HELLO!", doc.GetText());

        // First undo reverts only the batch edit; prior typing history remains intact.
        Assert.True(view.Undo());
        Assert.Equal("hello!", doc.GetText());
        Assert.True(view.CanUndo);

        // Second undo reverts the prior typing.
        Assert.True(view.Undo());
        Assert.Equal("hello", doc.GetText());
        Assert.False(view.CanUndo);
    }

    [Fact]
    public void UndoStopFlagsAllowExplicitGroupingAcrossBatches()
    {
        using var doc = new EditorDocument(new Uri("file:///group.txt"), "ab");
        var r1 = doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 2, "A")])
        {
            UndoStopBefore = true,
            UndoStopAfter = false,
        });
        Assert.True(r1.Applied);

        var r2 = doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 2, 1, 3, "B")])
        {
            UndoStopBefore = false,
            UndoStopAfter = true,
        });
        Assert.True(r2.Applied);
        Assert.Equal("AB", doc.GetText());

        Assert.True(doc.Undo());
        Assert.Equal("ab", doc.GetText());
        Assert.False(doc.CanUndo);
    }

    [Fact]
    public void ValidationRejectsOutOfRangeInvertedOverlappingAndSurrogateSplitsWithoutPartialWrites()
    {
        using var doc = new EditorDocument(new Uri("file:///validate.txt"), "a😀中\n12345");
        var initialVersion = doc.Version;
        int events = 0;
        doc.ContentChanged += _ => events++;

        var validLine2Edit = new EditorDocumentEdit(2, 1, 2, 2, "X");

        var invalidCases = new (EditorDocumentEditFailureReason Expected, EditorDocumentEdit[] Edits)[]
        {
            // Line / column out of bounds (must not silently clamp)
            (EditorDocumentEditFailureReason.InvalidRange, [validLine2Edit, new EditorDocumentEdit(0, 1, 1, 1, "bad")]),
            (EditorDocumentEditFailureReason.InvalidRange, [validLine2Edit, new EditorDocumentEdit(3, 1, 3, 1, "bad")]),
            (EditorDocumentEditFailureReason.InvalidRange, [validLine2Edit, new EditorDocumentEdit(1, 0, 1, 1, "bad")]),
            (EditorDocumentEditFailureReason.InvalidRange, [validLine2Edit, new EditorDocumentEdit(1, 1, 1, 6, "bad")]),
            // Inverted range (raw start > end)
            (EditorDocumentEditFailureReason.InvalidRange, [validLine2Edit, new EditorDocumentEdit(1, 4, 1, 1, "bad")]),
            (EditorDocumentEditFailureReason.InvalidRange, [validLine2Edit, new EditorDocumentEdit(2, 1, 1, 2, "bad")]),
            // UTF-16 surrogate pair boundary split on start, end, or unpaired surrogate in text
            (EditorDocumentEditFailureReason.SurrogatePairBoundary, [validLine2Edit, new EditorDocumentEdit(1, 3, 1, 4, "bad")]),
            (EditorDocumentEditFailureReason.SurrogatePairBoundary, [validLine2Edit, new EditorDocumentEdit(1, 1, 1, 3, "bad")]),
            (EditorDocumentEditFailureReason.SurrogatePairBoundary, [validLine2Edit, new EditorDocumentEdit(1, 4, 1, 5, "\uD83D")]),
            (EditorDocumentEditFailureReason.SurrogatePairBoundary, [validLine2Edit, new EditorDocumentEdit(1, 4, 1, 5, "\uDE00")]),
            // Overlapping ranges (partial overlap, nested, identical non-empty, insert inside non-empty)
            (EditorDocumentEditFailureReason.OverlappingRanges, [new EditorDocumentEdit(2, 1, 2, 4, "A"), new EditorDocumentEdit(2, 3, 2, 5, "B")]),
            (EditorDocumentEditFailureReason.OverlappingRanges, [new EditorDocumentEdit(2, 1, 2, 6, "A"), new EditorDocumentEdit(2, 2, 2, 4, "B")]),
            (EditorDocumentEditFailureReason.OverlappingRanges, [new EditorDocumentEdit(2, 2, 2, 4, "A"), new EditorDocumentEdit(2, 2, 2, 4, "B")]),
            (EditorDocumentEditFailureReason.OverlappingRanges, [new EditorDocumentEdit(2, 1, 2, 5, "A"), new EditorDocumentEdit(2, 3, 2, 3, "B")]),
            (EditorDocumentEditFailureReason.OverlappingRanges, [new EditorDocumentEdit(2, 3, 2, 3, "B"), new EditorDocumentEdit(2, 1, 2, 5, "A")]),
            // Null replacement text
            (EditorDocumentEditFailureReason.InvalidText, [validLine2Edit, new EditorDocumentEdit(1, 1, 1, 2, null!)]),
        };

        foreach (var (expected, edits) in invalidCases)
        {
            var batch = new EditorDocumentEditBatch(initialVersion, edits);
            var validation = doc.ValidateEdits(batch);
            Assert.False(validation.IsValid);
            Assert.Equal(expected, validation.FailureReason);
            Assert.NotNull(validation.FailedEditIndex);

            var result = doc.ApplyEdits(batch);
            Assert.False(result.Applied);
            Assert.False(result.Changed);
            Assert.Equal(expected, result.FailureReason);
            Assert.Equal(initialVersion, doc.Version);
            Assert.Equal("a😀中\n12345", doc.GetText());
            Assert.False(doc.CanUndo);
            Assert.Equal(0, events);
        }
    }

    [Fact]
    public void CombinedEditsAndEndOfLineChangeIsSingleUndoRedoStep()
    {
        using var doc = new EditorDocument(new Uri("file:///eol.txt"), "line1\nline2\nline3");
        var altBefore = doc.AlternativeVersion;

        using var left = new ArcTestHost();
        using var right = new ArcTestHost();
        var viewA = new CodeEditor(doc);
        var viewB = new CodeEditor(doc);
        left.Mount(viewA);
        right.Mount(viewB);

        var events = new List<EditorDocumentContentChangedEvent>();
        doc.ContentChanged += e => events.Add(e);

        var result = doc.ApplyEdits(new EditorDocumentEditBatch(
            doc.Version,
            [
                new EditorDocumentEdit(2, 1, 2, 6, "LINE_TWO"),
                new EditorDocumentEdit(3, 1, 3, 6, "LINE_THREE"),
            ])
        {
            SetEndOfLine = EndOfLineSequence.CRLF,
            Source = "textEditor.edit",
        });

        Assert.True(result.Applied);
        Assert.True(result.Changed);
        Assert.Equal("\r\n", doc.EndOfLine);
        Assert.Equal(EndOfLineSequence.CRLF, doc.EndOfLineSequence);
        Assert.Equal("line1\r\nLINE_TWO\r\nLINE_THREE", doc.GetText());
        Assert.Equal("line1\r\nLINE_TWO\r\nLINE_THREE", viewA.GetText());
        Assert.Equal("line1\r\nLINE_TWO\r\nLINE_THREE", viewB.GetText());
        Assert.True(viewA.CanUndo);
        Assert.True(viewB.CanUndo);
        Assert.Single(events);

        // CRLF interior offset check: "line1\r\n..." has '\r' at 5, '\n' at 6.
        Assert.True(doc.TryGetPositionAt(5, out var beforeCr));
        Assert.Equal(new TextPosition(1, 6), beforeCr);
        Assert.False(doc.TryGetPositionAt(6, out _));
        Assert.True(doc.TryGetPositionAt(7, out var line2Start));
        Assert.Equal(new TextPosition(2, 1), line2Start);

        // Single undo restores both text and LF EOL.
        Assert.True(viewB.Undo());
        Assert.Equal("\n", doc.EndOfLine);
        Assert.Equal("line1\nline2\nline3", doc.GetText());
        Assert.Equal("line1\nline2\nline3", viewA.GetText());
        Assert.Equal(altBefore, doc.AlternativeVersion);
        Assert.False(viewA.CanUndo);
        Assert.True(viewA.CanRedo);
        Assert.Equal(2, events.Count);
        Assert.True(events[1].IsUndoing);

        // Single redo reapplies both text and CRLF EOL.
        Assert.True(viewA.Redo());
        Assert.Equal("\r\n", doc.EndOfLine);
        Assert.Equal("line1\r\nLINE_TWO\r\nLINE_THREE", doc.GetText());
        Assert.Equal("line1\r\nLINE_TWO\r\nLINE_THREE", viewB.GetText());
        Assert.Equal(3, events.Count);
        Assert.True(events[2].IsRedoing);
    }

    [Fact]
    public void ReadOnlyDisposedAndNoOpBatchesBehaveSafely()
    {
        using var doc = new EditorDocument(new Uri("file:///guards.txt"), "abc");
        int events = 0;
        doc.ContentChanged += _ => events++;

        // Pure no-op edit succeeds without bumping version or pushing undo.
        var noOp = doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 2, 1, 2, "")]));
        Assert.True(noOp.Applied);
        Assert.False(noOp.Changed);
        Assert.Equal(1, doc.Version);
        Assert.False(doc.CanUndo);
        Assert.Equal(0, events);

        // Read-only rejects edits and undo/redo.
        doc.IsReadOnly = true;
        var ro = doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1, 1, 2, "A")]));
        Assert.False(ro.Applied);
        Assert.Equal(EditorDocumentEditFailureReason.ReadOnly, ro.FailureReason);
        Assert.False(doc.Undo());
        Assert.False(doc.Redo());
        Assert.Equal("abc", doc.GetText());
        Assert.Equal(0, events);

        // Disposed (even while a view is still mounted) rejects edits.
        doc.IsReadOnly = false;
        using var host = new ArcTestHost();
        host.Mount(new CodeEditor(doc));
        doc.Dispose();
        Assert.True(doc.IsDisposed);
        var disposed = doc.ApplyEdits(new EditorDocumentEditBatch(1, [new EditorDocumentEdit(1, 1, 1, 2, "A")]));
        Assert.False(disposed.Applied);
        Assert.Equal(EditorDocumentEditFailureReason.Disposed, disposed.FailureReason);
        Assert.Equal(0, events);
    }

    [Fact]
    public void ViewStateRoundTripPreservesDirectedMultiSelectionsScrollFoldingAndUndoAcrossRemount()
    {
        var lines = new List<string>
        {
            "blockA {",
            "    a1();",
            "    a2();",
            "    a3();",
            "    a4();",
            "}",
            "blockB {",
            "    b1();",
            "    b2();",
            "    b3();",
            "}",
            "blockC {",
            "    c1();",
            "    c2();",
            "    c3();",
            "    c4();",
            "}",
        };
        for (int i = 18; i <= 140; i++)
        {
            lines.Add(i is >= 45 and <= 70
                ? $"line_{i:D3}_" + new string('W', 220)
                : $"line_{i:D3}_short");
        }

        using var doc = new EditorDocument(new Uri("file:///viewstate-roundtrip.cs"), string.Join('\n', lines), "csharp");
        var originalAltVersion = doc.AlternativeVersion;
        using var rightHost = new ArcTestHost();
        var right = new CodeEditor(doc);
        rightHost.Mount(right);
        right.SetSelection(new TextSelection(2, 1, 2, 4));

        CodeEditorViewState snapshot;
        double capturedScrollTop;
        int versionAfterEdit;
        int altVersionAfterEdit;
        string expectedText;

        using (var leftHost = new ArcTestHost())
        {
            var left = new CodeEditor(doc);
            leftHost.Mount(left);
            left.FocusEditor();

            // Perform a real edit so undo history is non-empty and must survive remount + restore.
            left.SetPosition(new TextPosition(20, 1));
            leftHost.TypeText("// ");
            versionAfterEdit = doc.Version;
            altVersionAfterEdit = doc.AlternativeVersion;
            expectedText = doc.GetText();
            Assert.True(doc.CanUndo);

            // Fold two non-adjacent blocks in left only; right must stay unfolded.
            var leftFold = left.GetContribution<FoldingController>(FoldingController.Id);
            Assert.NotNull(leftFold);
            leftFold!.ToggleLine(1);
            leftFold.ToggleLine(12);
            leftHost.Frame();
            rightHost.Frame();
            Assert.Equal(2, leftFold.CollapsedCount);
            Assert.Empty(right.ViewModel!.GetHiddenAreas());

            // Directed multi-selections: primary is RightToLeft, secondary is LeftToRight.
            TextSelection[] desiredSelections =
            [
                new TextSelection(55, 40, 55, 10),
                new TextSelection(60, 5, 60, 22),
            ];
            left.SetSelections(desiredSelections);

            // Scroll vertically to a non-line-aligned pixel offset and horizontally on wide lines.
            left.ViewModel!.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollTop: 777), ScrollType.Immediate);
            left.Surface.UpdateMaxLineWidth(reset: true);
            left.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollLeft: 240), ScrollType.Immediate);
            leftHost.Frame();

            capturedScrollTop = left.ViewModel.ViewLayout.GetCurrentScrollTop();
            Assert.Equal(777d, capturedScrollTop);
            Assert.Equal(240d, left.ViewModel.ViewLayout.GetCurrentScrollLeft());

            var captured = left.CaptureViewState();
            Assert.NotNull(captured);
            snapshot = captured!;

            Assert.Equal(doc.Resource, snapshot.DocumentResource);
            Assert.Equal(versionAfterEdit, snapshot.DocumentVersion);
            Assert.Equal(desiredSelections, snapshot.Selections);
            Assert.Equal(SelectionDirection.RightToLeft, snapshot.Selections[0].Direction);
            Assert.Equal(SelectionDirection.LeftToRight, snapshot.Selections[1].Direction);
            Assert.True(snapshot.FirstVisiblePosition.LineNumber > 20);
            Assert.NotEqual(0d, snapshot.FirstVisibleLineDeltaTop);
            Assert.Equal(240d, snapshot.ScrollLeft);
            Assert.Equal(2, snapshot.CollapsedFoldRanges.Count);
            Assert.Equal(1, snapshot.CollapsedFoldRanges[0].StartLineNumber);
            Assert.Equal(12, snapshot.CollapsedFoldRanges[1].StartLineNumber);
            Assert.NotNull(snapshot.CollapsedFoldRanges[0].Checksum);
            Assert.NotNull(snapshot.CollapsedFoldRanges[1].Checksum);
        }

        // Right view remained unaffected by left unmount.
        Assert.Equal(1, doc.ViewCount);
        Assert.Equal(new TextSelection(2, 1, 2, 4), right.GetSelection());
        Assert.Empty(right.ViewModel!.GetHiddenAreas());

        // Remount a fresh view over the same EditorDocument and restore inside OnReady (Desktop pattern).
        bool? restoredInOnReady = null;
        using var remountHost = new ArcTestHost();
        var remounted = new CodeEditor(doc)
        {
            OnReady = editor => restoredInOnReady = editor.RestoreViewState(snapshot),
        };
        remountHost.Mount(remounted);

        Assert.True(restoredInOnReady);
        Assert.Equal(2, doc.ViewCount);
        Assert.Equal(expectedText, doc.GetText());
        Assert.Equal(versionAfterEdit, doc.Version);
        Assert.Equal(altVersionAfterEdit, doc.AlternativeVersion);
        Assert.True(doc.CanUndo);
        Assert.True(remounted.CanUndo);

        // Directed multi-selections preserved exactly.
        var restoredSelections = remounted.GetSelections();
        Assert.Equal(snapshot.Selections, restoredSelections);
        Assert.Equal(SelectionDirection.RightToLeft, restoredSelections[0].Direction);
        Assert.Equal(SelectionDirection.LeftToRight, restoredSelections[1].Direction);

        // Vertical (model line + pixel delta) and horizontal scroll preserved after full layout frame.
        Assert.Equal(capturedScrollTop, remounted.ViewModel!.ViewLayout.GetCurrentScrollTop());
        Assert.Equal(240d, remounted.ViewModel.ViewLayout.GetCurrentScrollLeft());
        var recaptured = remounted.CaptureViewState();
        Assert.NotNull(recaptured);
        Assert.Equal(snapshot.FirstVisiblePosition, recaptured!.FirstVisiblePosition);
        Assert.Equal(snapshot.FirstVisibleLineDeltaTop, recaptured.FirstVisibleLineDeltaTop);
        Assert.Equal(snapshot.ScrollLeft, recaptured.ScrollLeft);
        Assert.Equal(snapshot.CollapsedFoldRanges, recaptured.CollapsedFoldRanges);

        // Folding restored in remounted view without affecting sibling right view.
        var remountFold = remounted.GetContribution<FoldingController>(FoldingController.Id);
        Assert.NotNull(remountFold);
        Assert.Equal(2, remountFold!.CollapsedCount);
        Assert.Empty(right.ViewModel.GetHiddenAreas());

        // Restoring an unfolded snapshot clears previously collapsed folds in this view.
        var unfoldedSnapshot = right.CaptureViewState();
        Assert.NotNull(unfoldedSnapshot);
        Assert.Empty(unfoldedSnapshot!.CollapsedFoldRanges);
        Assert.True(remounted.RestoreViewState(unfoldedSnapshot));
        Assert.Equal(0, remountFold.CollapsedCount);
        Assert.Empty(remounted.ViewModel.GetHiddenAreas());

        // Undo history stayed intact across remount + restore (punctuation/space may span multiple undo stops).
        int undoSteps = 0;
        while (remounted.CanUndo)
        {
            Assert.True(remounted.Undo());
            undoSteps++;
        }
        Assert.True(undoSteps >= 1);
        Assert.Equal("line_020_short", doc.GetLineContent(20));
        Assert.Equal(originalAltVersion, doc.AlternativeVersion);
        Assert.Empty(remountHost.Diagnostics);
        Assert.Empty(rightHost.Diagnostics);
    }

    [Fact]
    public void ViewStateRestoreClampsOutOfBoundsSurrogateAndSkipsStaleFoldsWithoutResettingUndo()
    {
        var initialLines = new List<string>
        {
            "keepFold {",
            "    k1();",
            "    k2();",
            "    k3();",
            "}",
            "staleFold {",
            "    s1();",
            "    s2();",
            "}",
            "a😀中",
        };
        for (int i = 11; i <= 50; i++)
        {
            initialLines.Add($"tail_{i}_" + new string('z', 180));
        }

        using var doc = new EditorDocument(new Uri("file:///viewstate-clamp.cs"), string.Join('\n', initialLines), "csharp");
        CodeEditorViewState capturedBeforeEdit;

        using (var hostA = new ArcTestHost())
        {
            var viewA = new CodeEditor(doc);
            hostA.Mount(viewA);
            var foldA = viewA.GetContribution<FoldingController>(FoldingController.Id)!;
            foldA.ToggleLine(1);
            foldA.ToggleLine(6);
            viewA.SetSelections([new TextSelection(45, 120, 30, 50), new TextSelection(50, 10, 50, 20)]);
            viewA.ViewModel!.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollTop: 500), ScrollType.Immediate);
            viewA.Surface.UpdateMaxLineWidth(reset: true);
            viewA.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollLeft: 300), ScrollType.Immediate);
            hostA.Frame();

            capturedBeforeEdit = viewA.CaptureViewState()!;
            Assert.NotNull(capturedBeforeEdit);
            Assert.Equal(2, capturedBeforeEdit.CollapsedFoldRanges.Count);
        }

        // Mutate document: replace lines 6..9 (invalidating staleFold) and delete lines 12..50 (making selections/scroll out of bounds).
        var editResult = doc.ApplyEdits(new EditorDocumentEditBatch(
            doc.Version,
            [
                new EditorDocumentEdit(6, 1, 9, doc.GetLineMaxColumn(9), "flat1\nflat2\nflat3\nflat4"),
                new EditorDocumentEdit(11, 1, 50, doc.GetLineMaxColumn(50), "short_end"),
            ]));
        Assert.True(editResult.Applied);
        Assert.Equal(11, doc.LineCount);
        var versionBeforeRestore = doc.Version;
        var textBeforeRestore = doc.GetText();

        using var hostB = new ArcTestHost();
        var viewB = new CodeEditor(doc);
        hostB.Mount(viewB);

        Assert.True(viewB.RestoreViewState(capturedBeforeEdit));
        hostB.Frame();

        // Text and undo stack untouched.
        Assert.Equal(textBeforeRestore, doc.GetText());
        Assert.Equal(versionBeforeRestore, doc.Version);
        Assert.True(doc.CanUndo);

        // Unchanged keepFold (line 1) restored; staleFold (line 6) skipped.
        var foldB = viewB.GetContribution<FoldingController>(FoldingController.Id)!;
        Assert.Equal(1, foldB.CollapsedCount);
        var restoredFolds = viewB.CaptureViewState()!.CollapsedFoldRanges;
        var keptFold = Assert.Single(restoredFolds);
        Assert.Equal(1, keptFold.StartLineNumber);

        // Selections clamped safely within [1..11].
        var clampedSelections = viewB.GetSelections();
        Assert.NotEmpty(clampedSelections);
        foreach (var sel in clampedSelections)
        {
            Assert.InRange(sel.SelectionStartLineNumber, 1, doc.LineCount);
            Assert.InRange(sel.PositionLineNumber, 1, doc.LineCount);
            Assert.InRange(sel.SelectionStartColumn, 1, doc.GetLineMaxColumn(sel.SelectionStartLineNumber));
            Assert.InRange(sel.PositionColumn, 1, doc.GetLineMaxColumn(sel.PositionLineNumber));
        }

        // Scroll clamped safely inside valid non-negative bounds.
        var scrollTop = viewB.ViewModel!.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = viewB.ViewModel.ViewLayout.GetCurrentScrollLeft();
        Assert.True(double.IsFinite(scrollTop) && scrollTop >= 0d);
        Assert.True(double.IsFinite(scrollLeft) && scrollLeft == 0d);

        // Manually constructed malformed/surrogate-splitting/duplicate-fold state clamps cleanly.
        var synthetic = new CodeEditorViewState(
            selections:
            [
                // Line 10 is "a😀中": col 3 is inside surrogate pair and must not split it; reversed direction preserved.
                new TextSelection(10, 99, 10, 3),
                new TextSelection(-5, -1, 0, 0),
            ],
            firstVisiblePosition: new TextPosition(9999, 9999),
            firstVisibleLineDeltaTop: double.NaN,
            scrollLeft: double.PositiveInfinity,
            collapsedFoldRanges:
            [
                new CodeEditorFoldRange(1, 4),
                new CodeEditorFoldRange(1, 4), // duplicate must not double-toggle
                new CodeEditorFoldRange(0, 5),
                new CodeEditorFoldRange(5, 2),
                new CodeEditorFoldRange(99, 120),
            ],
            documentResource: doc.Resource);

        Assert.True(viewB.RestoreViewState(synthetic));
        hostB.Frame();

        var syntheticSelections = viewB.GetSelections();
        Assert.Equal(2, syntheticSelections.Count);
        // Line 10 "a😀中" has maxCol 5; surrogate interior col 3 snaps back to col 2; direction stays RightToLeft.
        Assert.Equal(new TextSelection(10, 5, 10, 2), syntheticSelections[0]);
        Assert.Equal(SelectionDirection.RightToLeft, syntheticSelections[0].Direction);
        Assert.Equal(new TextSelection(1, 1, 1, 1), syntheticSelections[1]);
        // Duplicate line 1 fold stayed collapsed once.
        Assert.Equal(1, foldB.CollapsedCount);
        Assert.Empty(hostB.Diagnostics);
    }

    [Fact]
    public void ViewStateRejectsCrossDocumentUnboundAndDisposedRestoreWithoutSideEffects()
    {
        using var docA = new EditorDocument(new Uri("file:///cross-a.cs"), "a {\n    x();\n}\nline4\nline5", "csharp");
        using var docB = new EditorDocument(new Uri("file:///cross-b.cs"), "b {\n    y();\n}\nline4\nline5", "csharp");
        using var docASameUri = new EditorDocument(new Uri("file:///cross-a.cs"), "a {\n    x();\n}\nline4\nline5", "csharp");

        // Unmounted view cannot capture or restore.
        var unmounted = new CodeEditor(docA);
        Assert.Null(unmounted.CaptureViewState());
        Assert.False(unmounted.RestoreViewState(new CodeEditorViewState([new TextSelection(1, 1, 1, 1)], new TextPosition(1, 1))));

        using var hostA = new ArcTestHost();
        using var hostB = new ArcTestHost();
        using var hostSameUri = new ArcTestHost();
        using var hostStandalone = new ArcTestHost();

        var editorA = new CodeEditor(docA);
        var editorB = new CodeEditor(docB);
        var editorSameUri = new CodeEditor(docASameUri);
        var standalone = new CodeEditor { Text = "standalone\nline2" };

        hostA.Mount(editorA);
        hostB.Mount(editorB);
        hostSameUri.Mount(editorSameUri);
        hostStandalone.Mount(standalone);

        editorA.SetSelection(new TextSelection(4, 1, 4, 5));
        editorA.GetContribution<FoldingController>(FoldingController.Id)!.ToggleLine(1);
        editorB.SetSelection(new TextSelection(5, 1, 5, 3));
        editorSameUri.SetSelection(new TextSelection(5, 2, 5, 4));
        standalone.SetSelection(new TextSelection(2, 1, 2, 4));

        var stateA = editorA.CaptureViewState()!;
        Assert.NotNull(stateA);

        // Cross-document (different URI, same URI different EditorDocument instance, standalone) all rejected with zero side effects.
        Assert.False(editorB.RestoreViewState(stateA));
        Assert.Equal(new TextSelection(5, 1, 5, 3), editorB.GetSelection());
        Assert.Equal(0, editorB.GetContribution<FoldingController>(FoldingController.Id)!.CollapsedCount);

        Assert.False(editorSameUri.RestoreViewState(stateA));
        Assert.Equal(new TextSelection(5, 2, 5, 4), editorSameUri.GetSelection());
        Assert.Equal(0, editorSameUri.GetContribution<FoldingController>(FoldingController.Id)!.CollapsedCount);

        Assert.False(standalone.RestoreViewState(stateA));
        Assert.Equal(new TextSelection(2, 1, 2, 4), standalone.GetSelection());

        // Manually constructed snapshot with wrong DocumentResource URI is also rejected.
        var wrongUriState = new CodeEditorViewState(
            [new TextSelection(1, 1, 1, 2)],
            new TextPosition(1, 1),
            documentResource: docB.Resource);
        Assert.False(editorA.RestoreViewState(wrongUriState));
        Assert.Equal(new TextSelection(4, 1, 4, 5), editorA.GetSelection());

        // Disposed document (even while view is still mounted) rejects capture and restore.
        docA.Dispose();
        Assert.Null(editorA.CaptureViewState());
        Assert.False(editorA.RestoreViewState(stateA));
    }

    [Fact]
    public void ViewStateAcrossWordWrapToggleKeepsTopModelLineAnchored()
    {
        var text = string.Join('\n', Enumerable.Range(1, 120).Select(i => $"row_{i:D3}_" + new string('m', 160)));
        using var doc = new EditorDocument(new Uri("file:///wrap-anchor.txt"), text);

        CodeEditorViewState state;
        using (var hostA = new ArcTestHost())
        {
            var viewA = new CodeEditor(doc) { WordWrap = false };
            hostA.Mount(viewA);
            viewA.ViewModel!.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollTop: 1100), ScrollType.Immediate);
            viewA.Surface.UpdateMaxLineWidth(reset: true);
            viewA.ViewModel.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollLeft: 180), ScrollType.Immediate);
            hostA.Frame();

            state = viewA.CaptureViewState()!;
            Assert.NotNull(state);
            Assert.True(state.FirstVisiblePosition.LineNumber > 30);
            Assert.Equal(180d, state.ScrollLeft);
        }

        using var hostB = new ArcTestHost();
        bool? restored = null;
        var viewB = new CodeEditor(doc)
        {
            WordWrap = true,
            OnReady = editor => restored = editor.RestoreViewState(state),
        };
        hostB.Mount(viewB);

        Assert.True(restored);
        var afterWrap = viewB.CaptureViewState()!;
        Assert.NotNull(afterWrap);
        Assert.Equal(state.FirstVisiblePosition.LineNumber, afterWrap.FirstVisiblePosition.LineNumber);
        Assert.Equal(0d, afterWrap.ScrollLeft);
        Assert.Empty(hostB.Diagnostics);
    }

    [Fact]
    public void HasTextFocusTracksRealTextViewportFocusAndClearsOnBlurFindOverlayAndUnmount()
    {
        using var doc = new EditorDocument(new Uri("file:///focus.txt"), "hello world\nsecond line");
        var editor = new CodeEditor(doc);
        var focusEvents = new List<bool>();
        editor.TextFocusChanged += focusEvents.Add;

        Assert.False(editor.HasTextFocus);

        using (var host = new ArcTestHost())
        {
            host.Mount(editor);
            Assert.False(editor.HasTextFocus);

            editor.FocusEditor();
            host.Frame();
            Assert.True(editor.HasTextFocus);
            Assert.Equal([true], focusEvents);

            // Moving focus into the Find overlay input clears real text focus.
            Assert.True(editor.ShowFind());
            host.Frame();
            var findInput = host.FindAll(static e => e.Tag == "input" || e.GetAttribute("role") == "textbox")
                .FirstOrDefault(e => e.GetAttribute("data-slot") != "arc-code-editor");
            if (findInput is not null)
            {
                findInput.Focus();
                host.Frame();
                Assert.False(editor.HasTextFocus);
                Assert.Equal([true, false], focusEvents);
            }
            else
            {
                editor.Surface.HandleBlur();
                Assert.False(editor.HasTextFocus);
                Assert.Equal([true, false], focusEvents);
            }

            editor.CloseFind();
            editor.FocusEditor();
            host.Frame();
            Assert.True(editor.HasTextFocus);
            Assert.Equal([true, false, true], focusEvents);
        }

        // Unmounting clears HasTextFocus even if no blur event ran beforehand.
        Assert.False(editor.HasTextFocus);
    }
}
