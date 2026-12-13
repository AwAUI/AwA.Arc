using AwA.Arc.Editor.Model;

namespace AwA.Arc;

/// <summary>A point-in-time view of a document's UTF-16 text, including its original line endings.</summary>
public sealed class EditorDocumentSnapshot
{
    private readonly TextSnapshot snapshot;
    internal EditorDocumentSnapshot(TextSnapshot snapshot) => this.snapshot = snapshot;

    public int Length => snapshot.Length;
    public int LineCount => snapshot.LineCount;
    public string EndOfLine => snapshot.Eol;
    public string GetText() => snapshot.GetText();
    public bool ContentEquals(string text) => snapshot.ContentEquals(text);
    public bool ContentEquals(EditorDocumentSnapshot other) => snapshot.ContentEquals(other.snapshot);
}
