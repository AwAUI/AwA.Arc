using AwA.Arc.Editor.Tokens;

namespace AwA.Arc;

internal sealed class CodeEditorLineColors : IEquatable<CodeEditorLineColors>
{
    private readonly int[] _data;
    private readonly int _hash;

    private CodeEditorLineColors(int[] data)
    {
        _data = data;
        var hash = new HashCode();
        foreach (var value in data) hash.Add(value);
        _hash = hash.ToHashCode();
        for (var i = 0; i < Count; i++)
        {
            if (GetFontStyle(i) != FontStyle.None)
            {
                HasFontStyle = true;
                break;
            }
        }
    }

    public int Count => _data.Length / 2;
    public bool HasFontStyle { get; }
    public int GetEndOffset(int index) => _data[index * 2];
    public int GetForeground(int index) => _data[(index * 2) + 1] & 0xFFFF;
    public FontStyle GetFontStyle(int index) => (FontStyle)(_data[(index * 2) + 1] >> 16);

    public int GetForegroundAt(int offset)
    {
        for (var i = 0; i < Count; i++)
        {
            if (offset < GetEndOffset(i)) return GetForeground(i);
        }
        return Count > 0 ? GetForeground(Count - 1) : (int)ColorId.DefaultForeground;
    }

    [ThreadStatic]
    private static List<int>? t_scratch;

    public static CodeEditorLineColors? From(IViewLineTokens tokens, IReadOnlyList<ColorOverride>? overrides = null)
    {
        var count = tokens.GetCount();
        var data = t_scratch ??= new List<int>(64);
        data.Clear();
        var required = count * 2;
        if (data.Capacity < required) data.Capacity = required;

        var overrideIndex = 0;
        var start = 0;
        for (var i = 0; i < count; i++)
        {
            var presentation = tokens.GetPresentation(i);
            var style = (presentation.Italic ? FontStyle.Italic : FontStyle.None)
                | (presentation.Bold ? FontStyle.Bold : FontStyle.None)
                | (presentation.Underline ? FontStyle.Underline : FontStyle.None)
                | (presentation.Strikethrough ? FontStyle.Strikethrough : FontStyle.None);
            var styleBits = (int)style << 16;
            var end = tokens.GetEndOffset(i);

            while (overrides is not null && overrideIndex < overrides.Count && start < end)
            {
                var o = overrides[overrideIndex];
                if (o.End <= start) { overrideIndex++; continue; }
                if (o.Start >= end) break;
                if (o.Start > start) Add(data, o.Start, (int)presentation.Foreground | styleBits);

                var overrideEnd = Math.Min(o.End, end);
                var color = o.Color >= 0 ? o.Color : (int)presentation.Foreground;
                if (o.FadeBase >= 0) color += o.FadeBase;

                Add(data, overrideEnd, color | styleBits | ((int)o.Style << 16));
                start = overrideEnd;
                if (o.End <= end) overrideIndex++;
            }

            if (start < end || data.Count == 0)
            {
                Add(data, end, (int)presentation.Foreground | styleBits);
            }
            start = end;
        }

        if (data.Count == 0 || (data.Count == 2 && data[1] == (int)ColorId.DefaultForeground))
        {
            return null;
        }
        return new CodeEditorLineColors([.. data]);
    }

    private static void Add(List<int> data, int endOffset, int value)
    {
        if (data.Count > 0 && data[^1] == value)
        {
            data[^2] = endOffset;
            return;
        }
        data.Add(endOffset);
        data.Add(value);
    }

    public bool Equals(CodeEditorLineColors? other) =>
        other is not null && (ReferenceEquals(this, other) || (_hash == other._hash && _data.AsSpan().SequenceEqual(other._data)));

    public override bool Equals(object? obj) => Equals(obj as CodeEditorLineColors);
    public override int GetHashCode() => _hash;
}

internal readonly record struct ColorOverride(int Start, int End, int Color, FontStyle Style = FontStyle.None, int FadeBase = -1);
