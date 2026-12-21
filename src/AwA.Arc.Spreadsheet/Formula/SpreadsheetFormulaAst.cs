using System;
using System.Collections.Generic;

namespace AwA.Arc.Spreadsheet;

/// <summary>Token kinds produced by <see cref="SpreadsheetFormulaLexer"/>.</summary>
internal enum FormulaTokenKind
{
    End = 0,
    Number,
    String,
    Bool,
    Error,
    Identifier,
    SheetRef,
    CellRef,
    Colon,
    Comma,
    LParen,
    RParen,
    Plus,
    Minus,
    Star,
    Slash,
    Caret,
    Percent,
    Ampersand,
    Equal,
    NotEqual,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,
}

internal readonly record struct FormulaToken(
    FormulaTokenKind Kind,
    int Start,
    int Length,
    string Text,
    double NumberValue = 0.0,
    bool BoolValue = false,
    SpreadsheetErrorKind ErrorKind = SpreadsheetErrorKind.None,
    string? SheetName = null,
    int Row = 0,
    int Column = 0,
    bool AbsRow = false,
    bool AbsCol = false);

internal abstract class FormulaExpr;

internal sealed class FormulaNumberExpr(double value) : FormulaExpr
{
    public double Value { get; } = value;
}

internal sealed class FormulaStringExpr(string value) : FormulaExpr
{
    public string Value { get; } = value;
}

internal sealed class FormulaBoolExpr(bool value) : FormulaExpr
{
    public bool Value { get; } = value;
}

internal sealed class FormulaErrorExpr(SpreadsheetErrorKind kind) : FormulaExpr
{
    public SpreadsheetErrorKind Kind { get; } = kind;
}

internal sealed class FormulaEmptyArgExpr : FormulaExpr
{
    public static readonly FormulaEmptyArgExpr Instance = new();
}

internal sealed class FormulaCellRefExpr(
    string? sheetName,
    int row,
    int column,
    bool absoluteRow,
    bool absoluteColumn) : FormulaExpr
{
    public string? SheetName { get; } = sheetName;
    public int Row { get; } = row;
    public int Column { get; } = column;
    public bool AbsoluteRow { get; } = absoluteRow;
    public bool AbsoluteColumn { get; } = absoluteColumn;
}

internal sealed class FormulaRangeRefExpr(
    string? sheetName,
    int startRow,
    int startColumn,
    bool startAbsRow,
    bool startAbsCol,
    int endRow,
    int endColumn,
    bool endAbsRow,
    bool endAbsCol) : FormulaExpr
{
    public string? SheetName { get; } = sheetName;
    public int StartRow { get; } = startRow;
    public int StartColumn { get; } = startColumn;
    public bool StartAbsRow { get; } = startAbsRow;
    public bool StartAbsCol { get; } = startAbsCol;
    public int EndRow { get; } = endRow;
    public int EndColumn { get; } = endColumn;
    public bool EndAbsRow { get; } = endAbsRow;
    public bool EndAbsCol { get; } = endAbsCol;

    public SpreadsheetRange ToNormalizedRange()
        => new SpreadsheetRange(
            new SpreadsheetAddress(StartRow, StartColumn),
            new SpreadsheetAddress(EndRow, EndColumn)).Normalize();
}

internal enum FormulaUnaryOp
{
    Plus,
    Negate,
    Percent,
}

internal sealed class FormulaUnaryExpr(FormulaUnaryOp op, FormulaExpr operand) : FormulaExpr
{
    public FormulaUnaryOp Op { get; } = op;
    public FormulaExpr Operand { get; } = operand;
}

internal enum FormulaBinaryOp
{
    Add,
    Subtract,
    Multiply,
    Divide,
    Power,
    Concat,
    Equal,
    NotEqual,
    Less,
    LessOrEqual,
    Greater,
    GreaterOrEqual,
}

internal sealed class FormulaBinaryExpr(FormulaBinaryOp op, FormulaExpr left, FormulaExpr right) : FormulaExpr
{
    public FormulaBinaryOp Op { get; } = op;
    public FormulaExpr Left { get; } = left;
    public FormulaExpr Right { get; } = right;
}

internal sealed class FormulaFunctionCallExpr(string name, IReadOnlyList<FormulaExpr> arguments) : FormulaExpr
{
    public string Name { get; } = name;
    public IReadOnlyList<FormulaExpr> Arguments { get; } = arguments;
}

/// <summary>Collected cell and range dependencies for a formula expression.</summary>
internal sealed class FormulaDependencies
{
    public List<SpreadsheetSheetCellRef> Cells { get; } = new();
    public List<(string SheetName, SpreadsheetRange Range)> Ranges { get; } = new();
}
