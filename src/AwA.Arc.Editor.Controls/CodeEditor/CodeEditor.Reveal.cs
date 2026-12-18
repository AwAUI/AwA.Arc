using AwA.Arc.Editor;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;

namespace AwA.Arc;

public sealed partial class CodeEditor
{
    // Coordinates are already mapped to this view's folded and wrapped lines.
    private sealed class RevealHandler(CodeEditor editor) : ViewEventHandler
    {
        public override bool OnFlushed(ViewFlushedEvent e)
        {
            editor.Surface.InvalidateLineCache();
            return false;
        }

        public override bool OnLineMappingChanged(ViewLineMappingChangedEvent e)
        {
            editor.Surface.InvalidateLineCache();
            return false;
        }

        public override bool OnRevealRangeRequest(ViewRevealRangeRequestEvent e)
        {
            if (editor.ViewModel is not { } view) return false;
            var layout = view.ViewLayout;
            var box = layout.GetCurrentViewport();
            if (box.Height <= 0 || box.Width <= 0) return false;
            var target = e.Range;
            if (target is null && e.Selections is { Count: > 0 } selections)
            {
                var primary = selections[0];
                target = new TextRange(new TextPosition(primary.PositionLineNumber, primary.PositionColumn));
            }
            if (target is not { } range) return false;

            int first = Math.Clamp(range.StartLineNumber, 1, view.GetLineCount());
            int last = Math.Clamp(range.EndLineNumber, first, view.GetLineCount());
            double start = layout.GetVerticalOffsetForLineNumber(first);
            double end = layout.GetVerticalOffsetForLineNumber(last) + layout.GetLineHeightForLineNumber(last);
            double top = layout.GetCurrentScrollTop();
            bool visible = start >= top && end <= top + box.Height;
            double next = e.VerticalType switch
            {
                VerticalRevealType.CenterIfOutsideViewport or VerticalRevealType.NearTopIfOutsideViewport when visible => top,
                VerticalRevealType.Center or VerticalRevealType.CenterIfOutsideViewport =>
                    start - Math.Max(0, (box.Height - (end - start)) / 2),
                VerticalRevealType.NearTop or VerticalRevealType.NearTopIfOutsideViewport => start - box.Height * .2,
                VerticalRevealType.Top => start,
                VerticalRevealType.Bottom => end - box.Height,
                _ when start < top || end - start > box.Height => start,
                _ => Math.Max(top, end - box.Height),
            };

            double left = layout.GetCurrentScrollLeft();
            double nextLeft = left;
            if (e.RevealHorizontal && !editor.WordWrap && first == last)
            {
                var x = editor.Surface.GetX(first, range.StartColumn) - editor.Surface.GutterWidth;
                var right = editor.Surface.GetX(first, range.EndColumn) - editor.Surface.GutterWidth + 2;
                if (x < 0 || right - x > box.Width) nextLeft += x;
                else if (right > box.Width) nextLeft += right - box.Width;
            }
            if (next == top && nextLeft == left) return false;
            layout.SetScrollPosition(new NewScrollPosition { ScrollTop = next, ScrollLeft = nextLeft },
                editor.SmoothScrolling ? e.ScrollType : ScrollType.Immediate);
            return true;
        }
    }
}
