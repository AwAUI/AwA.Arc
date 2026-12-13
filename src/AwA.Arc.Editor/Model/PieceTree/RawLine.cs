// Not in vscode: how PieceTreeBase hands out one line without copying it (see PieceTreeBase.Lines.cs).

using System.Collections.Generic;

namespace AwA.Arc.Editor.Model;

/// <summary>The text of one line: a place in a buffer, or a string when the line had to be put together.</summary>
internal readonly struct RawLine
{
    private readonly StringBuffer? _buffer;
    private readonly int _start;
    private readonly int _end;
    private readonly string? _text;

    internal RawLine(StringBuffer buffer, int start, int end)
    {
        _buffer = buffer;
        _start = start;
        _end = end;
        _text = null;
    }

    internal RawLine(string text)
    {
        _buffer = null;
        _start = 0;
        _end = 0;
        _text = text;
    }

    internal ReadOnlySpan<char> AsSpan() => _text is not null ? _text.AsSpan() : _buffer!.Slice(_start, _end);

    internal string? Materialized => _text;

    public override string ToString() => _text ?? _buffer!.Substring(_start, _end);
}

/// <summary>
/// Collects the parts of one line. While all its text comes from one piece nothing is copied; a string is put together
/// only when a second piece adds text, which is a line that an edit split.
/// </summary>
internal struct RawLineBuilder
{
    private RawLine _first, _second, _third;
    private List<RawLine>? _rest;
    private int _count, _length;
    private StringBuffer? _pending;
    private int _start, _end;

    internal void Append(StringBuffer buffer, int start, int end)
    {
        var part = buffer.Slice(start, end);
        if (part.IsEmpty)
        {
            return;
        }

        // Slice orders and clamps its arguments; store that same normalized range.
        start = Math.Max(0, Math.Min(start, end));
        end = start + part.Length;
        _length += part.Length;
        if (ReferenceEquals(_pending, buffer) && _end == start)
        {
            _end = end;
            return;
        }
        FlushPending();
        _pending = buffer;
        _start = start;
        _end = end;
    }

    private void FlushPending()
    {
        if (_pending is null) return;
        var slice = new RawLine(_pending, _start, _end);
        _pending = null;
        switch (_count++)
        {
            case 0: _first = slice; break;
            case 1: _second = slice; break;
            case 2: _third = slice; break;
            default: (_rest ??= []).Add(slice); break;
        }
    }

    internal RawLine ToRawLine()
    {
        FlushPending();
        // An insertion usually leaves prefix, insertion and suffix. Copy the
        // slices directly into the result, without a second line-sized array.
        return _count switch
        {
            0 => new RawLine(string.Empty),
            1 => _first,
            2 => new RawLine(string.Concat(_first.AsSpan(), _second.AsSpan())),
            3 => new RawLine(string.Concat(_first.AsSpan(), _second.AsSpan(), _third.AsSpan())),
            _ => new RawLine(string.Create(_length, this, static (target, parts) =>
            {
                Copy(ref target, parts._first);
                Copy(ref target, parts._second);
                Copy(ref target, parts._third);
                foreach (var part in parts._rest!) Copy(ref target, part);
            })),
        };

        static void Copy(ref Span<char> target, RawLine part)
        {
            var source = part.AsSpan();
            source.CopyTo(target);
            target = target[source.Length..];
        }
    }
}
