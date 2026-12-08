using System;
using System.Collections.Generic;

namespace AwA.Arc.Special;

/// <summary>What a word does during a move.</summary>
internal enum CodeMagicMoveRole : byte
{
    /// <summary>It stays and glides to its new line and column.</summary>
    Kept,

    /// <summary>It fades and lifts away.</summary>
    Removed,

    /// <summary>It is typed in, one character at a time, behind the caret.</summary>
    Typed,
}

/// <summary>Where every word of a snippet is when a move starts (its rest state, or wherever a move left it).</summary>
internal sealed class CodeMagicMoveScene
{
    public CodeMagicMoveScene(CodeMagicMoveSource source, CodeMagicMoveBand[] bands)
    {
        Source = source;
        int count = source.Words.Length;
        X = new double[count];
        Y = new double[count];
        Alpha = new double[count];
        for (int i = 0; i < count; i++)
        {
            X[i] = source.Words[i].Column;
            Y[i] = source.Words[i].Line;
            Alpha[i] = 1.0;
        }
        Lines = source.LineCount;
        Bands = bands;
        BandAlpha = new double[bands.Length];
        Array.Fill(BandAlpha, 1.0);
    }

    /// <summary>The words.</summary>
    public CodeMagicMoveSource Source { get; }

    /// <summary>Each word's column (fractional while it moves).</summary>
    public double[] X { get; }

    /// <summary>Each word's line (fractional while it moves).</summary>
    public double[] Y { get; }

    /// <summary>Each word's opacity; a word not typed yet has 0.</summary>
    public double[] Alpha { get; }

    /// <summary>The height in lines.</summary>
    public double Lines { get; set; }

    /// <summary>The bands on show.</summary>
    public CodeMagicMoveBand[] Bands { get; }

    /// <summary>Their opacity.</summary>
    public double[] BandAlpha { get; }
}

/// <summary>
/// One move between two versions of a snippet as a pure function of time, so it can run forwards, run back, be scrubbed
/// under a finger and be interrupted anywhere. All times are milliseconds at speed 1.
/// Exact 1:1 port of <c>TKCode.Arc.CodeMagicMovePlan</c>, plus <see cref="OldWords"/> and <see cref="Progress"/>
/// for smooth syntax-color crossfade when a kept word changes semantic role.
/// </summary>
internal sealed class CodeMagicMovePlan
{
    public const double RemoveMs = 262.0;
    public const double LiftLines = 0.28;
    public const double RemovalLeadMs = 100.0;
    public const double LineStaggerMs = 12.0;
    public const double MinGlideMs = 720.0;
    public const double GlideBaseMs = 600.0;
    public const double GlidePerLineMs = 35.0;
    public const double TypeStartFraction = 0.6;
    public const double TypePerCharMs = 35.5;
    public const double MaxTypeMs = 1475.0;
    public const double WordFadeMs = 50.0;
    public const double CaretHoldMs = 50.0;
    public const double CaretFadeMs = 300.0;
    public const double BandFadeMs = 220.0;

    private readonly double[] _fromX;
    private readonly double[] _fromY;
    private readonly double[] _fromAlpha;
    private readonly double[] _start;
    private readonly int[] _charStart;
    private readonly double[] _charTimes;
    private readonly int[] _charOrder;
    private readonly double _fromLines;
    private readonly double[] _oldBandAlpha;
    private readonly double[] _bandStart;

    /// <summary>Plans the move from <paramref name="from"/> to the rest state of <paramref name="to"/>.</summary>
    public CodeMagicMovePlan(CodeMagicMoveScene from, CodeMagicMoveSource to, CodeMagicMoveBand[] toBands)
    {
        From = from;
        To = to;
        ToBands = toBands;
        OldBands = from.Bands;
        int[] match = CodeMagicMoveDiff.Match(from.Source, to);

        // Words of the new version: kept (a visible old word continues them) or typed.
        var items = new List<(CodeMagicMoveRole Role, int Word, int Old)>(to.Words.Length + from.Source.Words.Length);
        bool[] continued = new bool[from.Source.Words.Length];
        for (int j = 0; j < to.Words.Length; j++)
        {
            int old = match[j];
            if (old >= 0 && from.Alpha[old] >= 0.5)
            {
                continued[old] = true;
                items.Add((CodeMagicMoveRole.Kept, j, old));
            }
            else
            {
                items.Add((CodeMagicMoveRole.Typed, j, -1));
            }
        }
        for (int i = 0; i < continued.Length; i++)
        {
            if (!continued[i] && from.Alpha[i] > 0.0)
            {
                items.Add((CodeMagicMoveRole.Removed, i, i));
            }
        }

        int count = items.Count;
        Roles = new CodeMagicMoveRole[count];
        Words = new int[count];
        OldWords = new int[count];
        Texts = new string[count];
        _fromX = new double[count];
        _fromY = new double[count];
        _fromAlpha = new double[count];
        ToX = new double[count];
        ToY = new double[count];
        _start = new double[count];
        X = new double[count];
        Y = new double[count];
        Alpha = new double[count];
        Progress = new double[count];
        Chars = new int[count];
        _charStart = new int[count];

        double travel = 0.0;
        for (int k = 0; k < count; k++)
        {
            var (role, word, old) = items[k];
            Roles[k] = role;
            Words[k] = word;
            OldWords[k] = old;
            if (role == CodeMagicMoveRole.Removed)
            {
                CodeMagicMoveWord w = from.Source.Words[word];
                Texts[k] = w.Text;
                _fromX[k] = ToX[k] = from.X[old];
                _fromY[k] = ToY[k] = from.Y[old];
                _fromAlpha[k] = from.Alpha[old];
                HasRemovals = true;
            }
            else
            {
                CodeMagicMoveWord w = to.Words[word];
                Texts[k] = w.Text;
                ToX[k] = w.Column;
                ToY[k] = w.Line;
                if (role == CodeMagicMoveRole.Kept)
                {
                    _fromX[k] = from.X[old];
                    _fromY[k] = from.Y[old];
                    _fromAlpha[k] = from.Alpha[old];
                    travel = Math.Max(travel, Math.Abs(w.Line - from.Y[old]));
                }
                else
                {
                    _fromX[k] = w.Column;
                    _fromY[k] = w.Line;
                }
            }
        }

        GlideStart = HasRemovals ? RemovalLeadMs : 0.0;
        GlideMs = Math.Max(MinGlideMs, GlideBaseMs + GlidePerLineMs * travel);
        _fromLines = from.Lines;
        ToLines = to.LineCount;

        // Typing: the new words in reading order.
        var typed = new List<int>();
        for (int k = 0; k < count; k++)
        {
            if (Roles[k] == CodeMagicMoveRole.Typed)
            {
                typed.Add(k);
            }
        }
        typed.Sort((p, q) => Words[p].CompareTo(Words[q]));
        _charOrder = typed.ToArray();
        int chars = 0;
        foreach (int k in typed)
        {
            _charStart[k] = chars;
            chars += Texts[k].Length;
        }
        TypedChars = chars;
        _charTimes = new double[chars];
        TypeStart = GlideStart + TypeStartFraction * GlideMs;
        if (chars > 0)
        {
            double[] weights = new double[chars];
            double total = 0.0;
            int index = 0;
            CodeMagicMoveWord? previous = null;
            foreach (int k in typed)
            {
                CodeMagicMoveWord w = to.Words[Words[k]];
                for (int c = 0; c < w.Text.Length; c++, index++)
                {
                    if (index == 0)
                    {
                        continue;
                    }
                    char ch = w.Text[c];
                    double weight = CodeMagicMoveSource.IsWordChar(ch) ? 1.0 : 1.6;
                    bool adjacent = c > 0 || (previous is { } p && p.Line == w.Line && p.End == w.Column);
                    if (!adjacent)
                    {
                        weight += 0.6;
                    }
                    weights[index] = weight;
                    total += weight;
                }
                previous = w;
            }
            double window = Math.Min(TypePerCharMs * chars, MaxTypeMs);
            double sum = 0.0;
            for (int i = 0; i < chars; i++)
            {
                sum += weights[i];
                _charTimes[i] = TypeStart + (total > 0.0 ? window * sum / total : 0.0);
            }
            foreach (int k in typed)
            {
                _start[k] = _charTimes[_charStart[k]];
            }
            LastCharTime = _charTimes[chars - 1];
        }

        for (int k = 0; k < count; k++)
        {
            if (Roles[k] == CodeMagicMoveRole.Kept)
            {
                _start[k] = GlideStart + LineStaggerMs * ToY[k];
            }
        }

        // Bands: the old ones fade with the removed words, the new ones as typing reaches them.
        _oldBandAlpha = (double[])from.BandAlpha.Clone();
        OldBandAlpha = new double[OldBands.Length];
        BandAlpha = new double[toBands.Length];
        _bandStart = new double[toBands.Length];
        for (int b = 0; b < toBands.Length; b++)
        {
            CodeMagicMoveBand band = toBands[b];
            double start = TypeStart;
            foreach (int k in typed)
            {
                int line = to.Words[Words[k]].Line;
                if (line >= band.Line && line < band.Line + band.Count)
                {
                    start = _start[k];
                    break;
                }
            }
            _bandStart[b] = start;
        }

        double end = HasRemovals || OldBands.Length > 0 ? RemoveMs : 0.0;
        end = Math.Max(end, GlideStart + GlideMs);
        for (int k = 0; k < count; k++)
        {
            if (Roles[k] == CodeMagicMoveRole.Kept)
            {
                end = Math.Max(end, _start[k] + GlideMs);
            }
        }
        if (chars > 0)
        {
            end = Math.Max(end, LastCharTime + CaretHoldMs + CaretFadeMs);
        }
        foreach (double start in _bandStart)
        {
            end = Math.Max(end, start + BandFadeMs);
        }
        Duration = end;
        Evaluate(0.0);
    }

    public CodeMagicMoveScene From { get; }
    public CodeMagicMoveSource To { get; }
    public CodeMagicMoveBand[] ToBands { get; }
    public CodeMagicMoveBand[] OldBands { get; }
    public CodeMagicMoveRole[] Roles { get; }
    public int[] Words { get; }
    public int[] OldWords { get; }
    public string[] Texts { get; }
    public double[] ToX { get; }
    public double[] ToY { get; }
    public bool HasRemovals { get; }
    public double GlideStart { get; }
    public double GlideMs { get; }
    public double TypeStart { get; }
    public double LastCharTime { get; }
    public int TypedChars { get; }
    public int ToLines { get; }
    public double Duration { get; }
    public double Time { get; private set; }

    // Evaluated frame arrays
    public double[] X { get; }
    public double[] Y { get; }
    public double[] Alpha { get; }
    public double[] Progress { get; }
    public int[] Chars { get; }
    public double Lines { get; private set; }
    public (double Column, double Line, double Alpha) Caret { get; private set; }
    public double[] OldBandAlpha { get; }
    public double[] BandAlpha { get; }

    /// <summary>Evaluates the move at <paramref name="time"/> ms (clamped to the move).</summary>
    public void Evaluate(double time)
    {
        double t = Math.Clamp(time, 0.0, Duration);
        Time = t;
        double removal = CodeMagicMoveEasing.Standard(Math.Clamp(t / RemoveMs, 0.0, 1.0));
        for (int k = 0; k < Roles.Length; k++)
        {
            switch (Roles[k])
            {
                case CodeMagicMoveRole.Removed:
                    X[k] = _fromX[k];
                    Y[k] = _fromY[k] - LiftLines * removal;
                    Alpha[k] = _fromAlpha[k] * (1.0 - removal);
                    Progress[k] = removal;
                    Chars[k] = Texts[k].Length;
                    break;
                case CodeMagicMoveRole.Kept:
                {
                    double p = CodeMagicMoveEasing.InOut(Math.Clamp((t - _start[k]) / GlideMs, 0.0, 1.0));
                    X[k] = _fromX[k] + (ToX[k] - _fromX[k]) * p;
                    Y[k] = _fromY[k] + (ToY[k] - _fromY[k]) * p;
                    Alpha[k] = _fromAlpha[k] + (1.0 - _fromAlpha[k]) * p;
                    Progress[k] = p;
                    Chars[k] = Texts[k].Length;
                    break;
                }
                default:
                {
                    X[k] = ToX[k];
                    Y[k] = ToY[k];
                    int first = _charStart[k];
                    int shown = 0;
                    int length = Texts[k].Length;
                    while (shown < length && _charTimes[first + shown] <= t)
                    {
                        shown++;
                    }
                    Chars[k] = shown;
                    Alpha[k] = shown == 0 ? 0.0 : Math.Clamp((t - _start[k]) / WordFadeMs, 0.0, 1.0);
                    Progress[k] = length > 0 ? (double)shown / length : 1.0;
                    break;
                }
            }
        }

        Lines = _fromLines + (ToLines - _fromLines) * CodeMagicMoveEasing.InOut(Math.Clamp((t - GlideStart) / GlideMs, 0.0, 1.0));

        for (int b = 0; b < OldBandAlpha.Length; b++)
        {
            OldBandAlpha[b] = _oldBandAlpha[b] * (1.0 - removal);
        }
        for (int b = 0; b < BandAlpha.Length; b++)
        {
            BandAlpha[b] = Math.Clamp((t - _bandStart[b]) / BandFadeMs, 0.0, 1.0);
        }

        Caret = EvaluateCaret(t);
    }

    private (double, double, double) EvaluateCaret(double t)
    {
        if (TypedChars == 0 || t < TypeStart)
        {
            return (0.0, 0.0, 0.0);
        }
        double alpha = t <= LastCharTime + CaretHoldMs
            ? 1.0
            : Math.Clamp(1.0 - (t - LastCharTime - CaretHoldMs) / CaretFadeMs, 0.0, 1.0);
        // After the last typed character.
        double column = 0.0;
        double line = 0.0;
        foreach (int k in _charOrder)
        {
            int shown = Chars[k];
            if (shown == 0)
            {
                break;
            }
            column = ToX[k] + shown;
            line = ToY[k];
            if (shown < Texts[k].Length)
            {
                break;
            }
        }
        return (column, line, alpha);
    }

    /// <summary>The scene this move shows at <see cref="Time"/>, seen as a snippet of <see cref="To"/> (for a new move).</summary>
    public CodeMagicMoveScene Snapshot()
    {
        var scene = new CodeMagicMoveScene(To, ToBands) { Lines = Lines };
        for (int k = 0; k < Roles.Length; k++)
        {
            if (Roles[k] == CodeMagicMoveRole.Removed)
            {
                continue;
            }
            int w = Words[k];
            scene.X[w] = X[k];
            scene.Y[w] = Y[k];
            scene.Alpha[w] = Roles[k] == CodeMagicMoveRole.Typed && Chars[k] < Texts[k].Length ? 0.0 : Alpha[k];
        }
        for (int b = 0; b < BandAlpha.Length; b++)
        {
            scene.BandAlpha[b] = BandAlpha[b];
        }
        return scene;
    }
}
