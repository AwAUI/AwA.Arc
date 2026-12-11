using System;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Execution state of a single enriched cell in <see cref="EnrichColumn"/>.</summary>
public enum EnrichColumnCellStatus
{
    /// <summary>Not run yet: a dash.</summary>
    Idle = 0,

    /// <summary>Working: a spinner and a shimmering activity label.</summary>
    Running = 1,

    /// <summary>Settled into a value, with its source when there is one.</summary>
    Done = 2,

    /// <summary>Failed: an alert, "Failed" and the reason, with a retry control.</summary>
    Failed = 3,

    /// <summary>Waiting for a free worker: a clock and "Queued".</summary>
    Queued = 4,
}

/// <summary>Responsive density breakpoints matching official <c>TKCode.Arc.EnrichColumnDensity</c>.</summary>
public enum EnrichColumnDensity
{
    /// <summary>560 px and wider: everything shows.</summary>
    Regular = 0,

    /// <summary>Below 560 px: domain, source text, and model detail fold away.</summary>
    Compact = 1,

    /// <summary>Below 440 px: 16 px gutters, values wrap to two lines in 60 px rows, failure reasons hide behind "Failed".</summary>
    Narrow = 2,
}

/// <summary>
/// One input row in an <see cref="EnrichColumn"/> table: the record the prompt runs on
/// (a company, a lead, a ticket). Backward-compatible with <c>(Id, Primary, Secondary)</c>
/// while supporting official <c>TKCode.Arc.EnrichColumnRow</c> logo and domain semantics.
/// </summary>
public sealed record EnrichColumnRow(string Id, string Primary, string Secondary = "")
{
    /// <summary>The row header (alias for <see cref="Primary"/>).</summary>
    public string Name => Primary;

    /// <summary>A quiet detail after the name, such as the company's domain; folds away below 560 px.</summary>
    public string? Domain => string.IsNullOrEmpty(Secondary) ? null : Secondary;

    /// <summary>Optional 24×24 stroked SVG glyph drawn at 16 px before the name; null draws a letter monogram in a tinted square.</summary>
    public SvgDocument? Logo { get; init; }

    /// <summary>Optional logo tint color; null uses the foreground color.</summary>
    public Color? LogoColor { get; init; }

    public override string ToString() => Primary;
}

/// <summary>The AI column: its name in the header and the prompt that runs down every row.</summary>
public sealed record EnrichColumnDefinition(string Name = "", string Prompt = "")
{
    public override string ToString() => Name;
}

/// <summary>Where a value came from: a short label and the address it opens.</summary>
public sealed record EnrichColumnSource(string Label = "", string Href = "");

/// <summary>
/// Resolved enrichment result (or failure) for a row.
/// Backward-compatible with <c>(Value, Source, Error, Activity)</c> and supports rich <see cref="EnrichColumnSource"/>.
/// </summary>
public sealed record EnrichColumnResult(
    string Value,
    string? Source = null,
    string? Error = null,
    string? Activity = null)
{
    /// <summary>Optional structured source (label + href); takes precedence over <see cref="Source"/> when set.</summary>
    public EnrichColumnSource? SourceInfo { get; init; }

    /// <summary>Creates a result with a structured <see cref="EnrichColumnSource"/>.</summary>
    public static EnrichColumnResult FromSource(string value, EnrichColumnSource? source = null) =>
        new(value, source?.Label) { SourceInfo = source };

    /// <summary>Resolves the effective <see cref="EnrichColumnSource"/>, if any.</summary>
    public EnrichColumnSource? ResolveSource()
    {
        if (SourceInfo is not null && !string.IsNullOrEmpty(SourceInfo.Label))
        {
            return SourceInfo;
        }
        if (string.IsNullOrWhiteSpace(Source))
        {
            return null;
        }
        string trimmed = Source.Trim();
        string href = trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : "https://" + trimmed;
        return new EnrichColumnSource(trimmed, href);
    }
}

/// <summary>
/// Immutable snapshot of one cell of the AI column: its status and, once settled,
/// its value and source or the reason it failed.
/// </summary>
public sealed class EnrichColumnCell
{
    /// <summary>A cell that has not run.</summary>
    public static EnrichColumnCell Idle { get; } = new();

    /// <summary>Where the cell is.</summary>
    public EnrichColumnCellStatus Status { get; init; }

    /// <summary>The value, once done.</summary>
    public string? Value { get; init; }

    /// <summary>Where the value came from, once done.</summary>
    public EnrichColumnSource? Source { get; init; }

    /// <summary>Why it failed, once failed.</summary>
    public string? Error { get; init; }

    /// <summary>What the cell is doing while it runs ("Searching for the company").</summary>
    public string? Activity { get; init; }

    /// <summary>How many times the cell has been run (1 on the first run).</summary>
    public int Attempt { get; init; }

    /// <summary>A queued cell waiting for a worker.</summary>
    public static EnrichColumnCell Queued(int attempt = 0) =>
        new() { Status = EnrichColumnCellStatus.Queued, Attempt = attempt };

    /// <summary>A running cell with optional activity label.</summary>
    public static EnrichColumnCell Running(int attempt = 1, string? activity = null) =>
        new() { Status = EnrichColumnCellStatus.Running, Attempt = attempt, Activity = activity };

    /// <summary>A done cell with a value and optional source.</summary>
    public static EnrichColumnCell Done(string value, EnrichColumnSource? source = null, int attempt = 1) =>
        new() { Status = EnrichColumnCellStatus.Done, Value = value, Source = source, Attempt = attempt };

    /// <summary>A failed cell with its reason.</summary>
    public static EnrichColumnCell Failed(string error, int attempt = 1) =>
        new() { Status = EnrichColumnCellStatus.Failed, Error = error, Attempt = attempt };

    /// <summary>Whether the cell has settled into a value.</summary>
    public bool HasValue => Status == EnrichColumnCellStatus.Done;
}

/// <summary>The model shown in the footer of an <see cref="EnrichColumn"/>.</summary>
public sealed class EnrichColumnModel
{
    public EnrichColumnModel() { }

    public EnrichColumnModel(string name, string? detail = null, SvgDocument? mark = null, Color? markColor = null)
    {
        Name = name;
        Detail = detail;
        Mark = mark;
        MarkColor = markColor;
    }

    /// <summary>The model's display name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>A quiet detail after the name, such as the tools it uses ("web search"); folds away below 560 px.</summary>
    public string? Detail { get; init; }

    /// <summary>A 24×24 stroked SVG glyph before the name; null draws Sparkles.</summary>
    public SvgDocument? Mark { get; init; }

    /// <summary>The mark's color; null uses the Accent token.</summary>
    public Color? MarkColor { get; init; }
}

/// <summary>
/// Context passed to an async enrichment delegate for each row: the column and prompt,
/// a cancellation token, the attempt number, and <see cref="SetActivity"/> for the shimmering label.
/// </summary>
public sealed class EnrichColumnContext
{
    private readonly Action<string> _setActivity;

    internal EnrichColumnContext(
        EnrichColumnRow row,
        EnrichColumnDefinition column,
        int attempt,
        CancellationToken token,
        Action<string> setActivity)
    {
        Row = row;
        Column = column;
        Attempt = attempt;
        CancellationToken = token;
        _setActivity = setActivity;
    }

    /// <summary>The row being enriched.</summary>
    public EnrichColumnRow Row { get; }

    /// <summary>The column as it was when this cell started.</summary>
    public EnrichColumnDefinition Column { get; }

    /// <summary>The column's prompt.</summary>
    public string Prompt => Column.Prompt;

    /// <summary>How many times this cell has been run, this run included (1 on the first run).</summary>
    public int Attempt { get; }

    /// <summary>Fires when the run is stopped or replaced.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Sets the shimmering label of the running cell ("Reading the company's site").</summary>
    public void SetActivity(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            _setActivity(text);
        }
    }
}
