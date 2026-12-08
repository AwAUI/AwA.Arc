namespace AwA.Arc.Terminal;

/// <summary>Grid and optional pixel dimensions of a terminal surface.</summary>
public readonly record struct TerminalSize(int Columns, int Rows, int WidthPx = 0, int HeightPx = 0);
