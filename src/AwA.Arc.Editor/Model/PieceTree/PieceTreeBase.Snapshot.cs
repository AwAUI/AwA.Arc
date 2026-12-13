// Not in vscode: creates the random-access TextSnapshot of the tree (see TextSnapshot.cs).

namespace AwA.Arc.Editor.Model;

internal sealed partial class PieceTreeBase
{
    private TextSnapshot? _readSnapshot;

    /// <summary>A snapshot of the text that other threads may read by line; O(pieces), no text is copied.</summary>
    internal TextSnapshot CreateTextSnapshot(int versionId)
    {
        if (_readSnapshot?.VersionId == versionId) return _readSnapshot;
        var pieces = new List<TextSnapshot.SnapshotPiece>();
        var node = Root;
        while (node != Sentinel && node.Left != Sentinel) node = node.Left;
        for (; node != Sentinel; node = node.Next())
        {
            var piece = node.Piece;
            if (piece.Length > 0)
            {
                var buffer = _buffers[piece.BufferIndex];
                int start = OffsetInBuffer(piece.BufferIndex, piece.Start);
                // Adjacent slices from the same backing store can share one
                // snapshot entry even if they are separate tree nodes.
                if (pieces.Count > 0)
                {
                    var last = pieces[^1];
                    if (ReferenceEquals(last.Buffer, buffer) && last.BufferStart + last.Length == start &&
                        last.StartLine + last.LineFeedCount == piece.Start.Line && ReferenceEquals(last.LineStarts, buffer.LineStarts))
                    {
                        pieces[^1] = new TextSnapshot.SnapshotPiece(buffer, last.BufferStart, last.Length + piece.Length,
                            last.StartLine, last.LineFeedCount + piece.LineFeedCnt, last.LineStarts);
                        continue;
                    }
                }
                pieces.Add(new TextSnapshot.SnapshotPiece(
                    buffer,
                    start,
                    piece.Length,
                    piece.Start.Line,
                    piece.LineFeedCnt,
                    buffer.LineStarts));
            }
        }

        if (pieces.Count == 0)
        {
            var empty = _buffers[0];
            pieces.Add(new TextSnapshot.SnapshotPiece(empty, 0, 0, 0, 0, [0]));
        }

        return _readSnapshot = new TextSnapshot(pieces.ToArray(), _eol, versionId);
    }
}
