using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Find-and-replace controller scanning visible cells in row-major order with next/previous navigation,
/// optional AOT-safe regex matching, and O(1) cell highlight lookup.
/// </summary>
public sealed class DataGridFindController
{
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromMilliseconds(200);
    private readonly List<DataGridCellAddress> _matches = new();
    private readonly HashSet<DataGridCellAddress> _matchSet = new();

    public bool IsOpen { get; set; }

    public string Query { get; set; } = string.Empty;

    public bool MatchCase { get; set; }

    public bool MatchWholeCell { get; set; }

    /// <summary>When true, interprets <see cref="Query"/> as an AOT-safe regular expression.</summary>
    public bool UseRegex { get; set; }

    /// <summary>Non-null error message when <see cref="UseRegex"/> is true and <see cref="Query"/> is invalid.</summary>
    public string? RegexError { get; private set; }

    public IReadOnlyList<DataGridCellAddress> Matches => _matches;

    public int MatchCount => _matches.Count;

    /// <summary>Zero-based index into <see cref="Matches"/> (-1 when there are no matches).</summary>
    public int CurrentIndex { get; private set; } = -1;

    /// <summary>Currently focused match cell, or null if none.</summary>
    public DataGridCellAddress? CurrentMatch =>
        CurrentIndex >= 0 && CurrentIndex < _matches.Count ? _matches[CurrentIndex] : null;

    /// <summary>Recomputes all matches across visible cells in <paramref name="view"/>.</summary>
    public int Search(DataGridStore store, DataGridView view, CultureInfo? culture = null, int maxMatches = 200_000)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(view);

        DataGridCellAddress? previous = CurrentMatch;
        _matches.Clear();
        _matchSet.Clear();
        CurrentIndex = -1;
        RegexError = null;

        if (string.IsNullOrEmpty(Query) || view.DisplayRows.Count == 0 || view.VisibleColumns.Count == 0)
        {
            return 0;
        }

        Regex? compiledRegex = null;
        if (UseRegex)
        {
            try
            {
                RegexOptions opts = RegexOptions.CultureInvariant;
                if (!MatchCase) opts |= RegexOptions.IgnoreCase;
                string pattern = MatchWholeCell ? $"^(?:{Query})$" : Query;
                compiledRegex = new Regex(pattern, opts, s_regexTimeout);
            }
            catch (ArgumentException ex)
            {
                RegexError = ex.Message;
                return 0;
            }
        }

        StringComparison comparison = MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        for (int r = 0; r < view.DisplayRows.Count && _matches.Count < maxMatches; r++)
        {
            DataGridRow row = view.DisplayRows[r];
            for (int c = 0; c < view.VisibleColumns.Count && _matches.Count < maxMatches; c++)
            {
                DataGridColumn col = view.VisibleColumns[c];
                string text = store.GetFormattedValue(row.Id, col.Key, culture);
                bool hit;
                if (compiledRegex is not null)
                {
                    try
                    {
                        hit = compiledRegex.IsMatch(text);
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        RegexError = "Regex timed out.";
                        return _matches.Count;
                    }
                }
                else
                {
                    hit = TextMatches(text, comparison);
                }

                if (hit)
                {
                    var addr = new DataGridCellAddress(r, c);
                    _matches.Add(addr);
                    _matchSet.Add(addr);
                }
            }
        }

        if (_matches.Count > 0)
        {
            if (previous.HasValue)
            {
                int idx = _matches.IndexOf(previous.Value);
                CurrentIndex = idx >= 0 ? idx : 0;
            }
            else
            {
                CurrentIndex = 0;
            }
        }

        return _matches.Count;
    }

    public bool IsMatch(int row, int column)
        => _matchSet.Count > 0 && _matchSet.Contains(new DataGridCellAddress(row, column));

    public bool IsCurrentMatch(int row, int column)
        => CurrentMatch is { } cur && cur.Row == row && cur.Column == column;

    /// <summary>Advances to the next match (wrapping around) and returns its address.</summary>
    public DataGridCellAddress? Next()
    {
        if (_matches.Count == 0)
        {
            CurrentIndex = -1;
            return null;
        }
        CurrentIndex = (CurrentIndex + 1) % _matches.Count;
        return _matches[CurrentIndex];
    }

    /// <summary>Moves to the previous match (wrapping around) and returns its address.</summary>
    public DataGridCellAddress? Previous()
    {
        if (_matches.Count == 0)
        {
            CurrentIndex = -1;
            return null;
        }
        CurrentIndex = CurrentIndex <= 0 ? _matches.Count - 1 : CurrentIndex - 1;
        return _matches[CurrentIndex];
    }

    /// <summary>Replaces the query inside the current matching cell and moves to the next match.</summary>
    public bool ReplaceCurrent(DataGridStore store, DataGridView view, string replacement, CultureInfo? culture = null)
    {
        if (CurrentMatch is not { } match)
        {
            return false;
        }
        int changed = ReplaceCells(store, view, [match], replacement, culture);
        Search(store, view, culture);
        if (_matches.Count > 0 && CurrentIndex >= _matches.Count)
        {
            CurrentIndex = 0;
        }
        return changed > 0;
    }

    /// <summary>Replaces all matching cells as a single atomic undo step.</summary>
    public int ReplaceAll(DataGridStore store, DataGridView view, string replacement, CultureInfo? culture = null)
    {
        if (_matches.Count == 0)
        {
            return 0;
        }
        int changed = ReplaceCells(store, view, _matches, replacement, culture);
        Search(store, view, culture);
        return changed;
    }

    public void Reset()
    {
        Query = string.Empty;
        RegexError = null;
        _matches.Clear();
        _matchSet.Clear();
        CurrentIndex = -1;
    }

    private int ReplaceCells(
        DataGridStore store,
        DataGridView view,
        IReadOnlyList<DataGridCellAddress> targets,
        string replacement,
        CultureInfo? culture)
    {
        StringComparison comparison = MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var updates = new List<(string, string, object?)>(targets.Count);

        Regex? compiledRegex = null;
        if (UseRegex)
        {
            try
            {
                RegexOptions opts = RegexOptions.CultureInvariant;
                if (!MatchCase) opts |= RegexOptions.IgnoreCase;
                string pattern = MatchWholeCell ? $"^(?:{Query})$" : Query;
                compiledRegex = new Regex(pattern, opts, s_regexTimeout);
            }
            catch (ArgumentException)
            {
                return 0;
            }
        }

        for (int i = 0; i < targets.Count; i++)
        {
            DataGridCellAddress addr = targets[i];
            if ((uint)addr.Row >= (uint)view.DisplayRows.Count ||
                (uint)addr.Column >= (uint)view.VisibleColumns.Count)
            {
                continue;
            }
            DataGridRow row = view.DisplayRows[addr.Row];
            DataGridColumn col = view.VisibleColumns[addr.Column];
            if (!col.Editable) continue;

            string text = store.GetFormattedValue(row.Id, col.Key, culture);
            string? replaced;
            if (compiledRegex is not null)
            {
                try
                {
                    replaced = compiledRegex.IsMatch(text) ? compiledRegex.Replace(text, replacement) : null;
                }
                catch (RegexMatchTimeoutException)
                {
                    replaced = null;
                }
            }
            else
            {
                replaced = ReplaceInText(text, replacement, comparison);
            }
            if (replaced is null) continue;

            if (DataGridValueParser.TryParse(replaced, col, culture, out object? parsed))
            {
                updates.Add((row.Id, col.Key, parsed));
            }
        }

        return store.ApplyCellChanges(updates, DataGridChangeReason.Replace, $"Replaced {updates.Count} cell(s)");
    }

    private bool TextMatches(string text, StringComparison comparison)
        => MatchWholeCell
            ? string.Equals(text, Query, comparison)
            : text.Contains(Query, comparison);

    private string? ReplaceInText(string text, string replacement, StringComparison comparison)
    {
        if (string.IsNullOrEmpty(Query)) return null;
        if (MatchWholeCell)
        {
            return string.Equals(text, Query, comparison) ? replacement : null;
        }
        int at = text.IndexOf(Query, comparison);
        if (at < 0) return null;

        var sb = new StringBuilder(text.Length);
        int pos = 0;
        while (at >= 0)
        {
            sb.Append(text, pos, at - pos).Append(replacement);
            pos = at + Query.Length;
            at = text.IndexOf(Query, pos, comparison);
        }
        sb.Append(text, pos, text.Length - pos);
        return sb.ToString();
    }
}
