namespace AwA.Arc.Editor.Model;

/// <summary>One logical UTF-16 line. A snapshot keeps token and view data valid after later edits.</summary>
internal readonly struct LineTextSource
{
    // Keep the common string case one reference wide in tokens and view data.
    private readonly object _storage;
    private sealed record Slice(TextSnapshot Snapshot, int Start, int Length);
    private sealed record Insertion(LineTextSource Line, int Offset, string Text);

    private LineTextSource(string text)
    {
        _storage = text;
    }

    internal LineTextSource(TextSnapshot snapshot, int start, int length)
    {
        _storage = new Slice(snapshot, start, length);
    }

    public static implicit operator LineTextSource(string text) => new(text);
    private LineTextSource(Insertion insertion) => _storage = insertion;
    public int Length => _storage switch
    {
        string text => text.Length,
        Slice slice => slice.Length,
        Insertion insertion => insertion.Line.Length + insertion.Text.Length,
        _ => 0,
    };
    public bool IsSegmented => _storage is Slice or Insertion;
    public char this[int index] => Read(index)[0];

    internal LineTextSource Insert(int offset, string text)
    {
        if ((uint)offset > (uint)Length) throw new ArgumentOutOfRangeException(nameof(offset));
        return text.Length == 0 ? this : new LineTextSource(new Insertion(this, offset, text));
    }

    internal bool IsBasicAscii()
    {
        if (_storage is string text) return Strings.IsBasicASCII(text);
        for (int pos = 0; pos < Length;)
        {
            var part = Read(pos);
            foreach (char c in part)
                if (c != '\t' && (c < ' ' || c > '~')) return false;
            pos += part.Length;
        }
        return true;
    }

    internal int IndentLevel(int tabSize)
    {
        int level = 0;
        for (int pos = 0; pos < Length;)
        {
            var part = Read(pos);
            foreach (char c in part)
            {
                if (c == ' ') level++;
                else if (c == '\t') level += tabSize - level % tabSize;
                else return level;
            }
            pos += part.Length;
        }
        return -1;
    }

    /// <summary>Returns the contiguous prefix starting at offset, never crossing the line end.</summary>
    public ReadOnlySpan<char> Read(int offset)
    {
        if ((uint)offset > (uint)Length) throw new ArgumentOutOfRangeException(nameof(offset));
        if (offset == Length) return [];
        if (_storage is string text) return text.AsSpan(offset);
        if (_storage is Insertion insertion)
        {
            int relative = offset - insertion.Offset;
            if (relative < 0)
            {
                var before = insertion.Line.Read(offset);
                return before[..Math.Min(before.Length, -relative)];
            }
            if (relative < insertion.Text.Length) return insertion.Text.AsSpan(relative);
            return insertion.Line.Read(offset - insertion.Text.Length);
        }
        var slice = (Slice)_storage;
        return slice.Snapshot.ReadPiece(slice.Start + offset, slice.Length - offset);
    }

    public void CopyTo(int offset, Span<char> destination)
    {
        if ((uint)offset > (uint)Length || destination.Length > Length - offset)
            throw new ArgumentOutOfRangeException(nameof(offset));
        while (!destination.IsEmpty)
        {
            var part = Read(offset);
            int take = Math.Min(part.Length, destination.Length);
            part[..take].CopyTo(destination);
            offset += take;
            destination = destination[take..];
        }
    }

    public string Substring(int offset, int count) => _storage is string text ? text.Substring(offset, count)
        : string.Create(count, (Line: this, Offset: offset), static (span, state) => state.Line.CopyTo(state.Offset, span));

    public bool ContentEquals(LineTextSource other)
    {
        if (Length != other.Length) return false;
        if (_storage is string a && other._storage is string b) return a == b;
        for (int i = 0; i < Length;)
        {
            var left = Read(i);
            var right = other.Read(i);
            int size = Math.Min(left.Length, right.Length);
            if (!left[..size].SequenceEqual(right[..size])) return false;
            i += size;
        }
        return true;
    }

    public void AppendTo(System.Text.StringBuilder destination, int offset, int count)
    {
        if ((uint)offset > (uint)Length || (uint)count > (uint)(Length - offset))
            throw new ArgumentOutOfRangeException(nameof(offset));
        while (count > 0)
        {
            var part = Read(offset);
            int take = Math.Min(part.Length, count);
            destination.Append(part[..take]);
            count -= take;
            offset += take;
        }
    }

    public override string ToString() => _storage is string text ? text : Substring(0, Length);
}
