namespace AwA.Arc.Terminal;

public readonly record struct ViewportScroll(ViewportScrollKind Kind, long Amount = 0)
{
    public static readonly ViewportScroll Top = new(ViewportScrollKind.Top);
    public static readonly ViewportScroll Bottom = new(ViewportScrollKind.Bottom);
    public static ViewportScroll Lines(long delta) => new(ViewportScrollKind.Delta, delta);
    public static ViewportScroll ToRow(long row) => new(ViewportScrollKind.Row, row);
    public static ViewportScroll Prompts(long delta) => new(ViewportScrollKind.Prompt, delta);
}

public enum ViewportScrollKind
{
    Top,
    Bottom,
    Delta,
    Row,
    Prompt,
}

public readonly record struct ViewportPoint(int Column, int Row);

public enum SelectionKind
{
    Range,
    Word,
    Line,
    All,
    CommandOutput,
}

public readonly record struct SelectionRequest(SelectionKind Kind, ViewportPoint Start, ViewportPoint End = default, bool Rectangle = false)
{
    public static SelectionRequest Range(ViewportPoint start, ViewportPoint end, bool rectangle = false)
        => new(SelectionKind.Range, start, end, rectangle);
    public static SelectionRequest Word(ViewportPoint at) => new(SelectionKind.Word, at);
    public static SelectionRequest Line(ViewportPoint at) => new(SelectionKind.Line, at);
    public static SelectionRequest All() => new(SelectionKind.All, default);
    public static SelectionRequest CommandOutput(ViewportPoint at) => new(SelectionKind.CommandOutput, at);
}

public enum TextFormat
{
    Plain,
    Vt,
    Html,
}

public readonly record struct CellSpan(int Row, int StartColumn, int EndColumn);

public sealed record SearchHighlights(CellSpan[] Matches, CellSpan[] Selected, long TotalMatches, long? SelectedIndex);
