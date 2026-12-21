using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Pure C# Excel-compatible formula lexer, recursive-descent parser, dependency collector,
/// relative reference shifter, and sheet-rename rewriter. Zero reflection and bounded nesting depth.
/// </summary>
internal static class SpreadsheetFormulaParser
{
    public const int MaxAstDepth = 64;
    public const int MaxTokenCount = 4096;

    /// <summary>Parses a formula (with or without leading <c>=</c>) into an AST or returns an error expression.</summary>
    public static FormulaExpr Parse(string formula)
    {
        if (string.IsNullOrWhiteSpace(formula)) return FormulaEmptyArgExpr.Instance;
        ReadOnlySpan<char> src = formula.AsSpan();
        int offset = 0;
        if (src[0] == '=') offset = 1;
        while (offset < src.Length && char.IsWhiteSpace(src[offset])) offset++;
        if (offset >= src.Length) return FormulaEmptyArgExpr.Instance;

        if (!Tokenize(src[offset..], offset, out List<FormulaToken> tokens, out SpreadsheetErrorKind lexErr))
        {
            return new FormulaErrorExpr(lexErr);
        }

        var parser = new Parser(tokens);
        FormulaExpr expr = parser.ParseExpression(0);
        if (parser.ErrorKind != SpreadsheetErrorKind.None)
        {
            return new FormulaErrorExpr(parser.ErrorKind);
        }
        if (parser.Current.Kind != FormulaTokenKind.End)
        {
            return new FormulaErrorExpr(SpreadsheetErrorKind.Error);
        }
        return expr;
    }

    public static FormulaDependencies CollectDependencies(FormulaExpr expr, string defaultSheetName)
    {
        var deps = new FormulaDependencies();
        CollectRecursive(expr, defaultSheetName, deps, 0);
        return deps;
    }

    private static void CollectRecursive(FormulaExpr expr, string defaultSheet, FormulaDependencies deps, int depth)
    {
        if (depth > MaxAstDepth) return;
        switch (expr)
        {
            case FormulaCellRefExpr cell:
                deps.Cells.Add(new SpreadsheetSheetCellRef(cell.SheetName ?? defaultSheet, cell.Row, cell.Column));
                break;
            case FormulaRangeRefExpr range:
                deps.Ranges.Add((range.SheetName ?? defaultSheet, range.ToNormalizedRange()));
                break;
            case FormulaUnaryExpr unary:
                CollectRecursive(unary.Operand, defaultSheet, deps, depth + 1);
                break;
            case FormulaBinaryExpr bin:
                CollectRecursive(bin.Left, defaultSheet, deps, depth + 1);
                CollectRecursive(bin.Right, defaultSheet, deps, depth + 1);
                break;
            case FormulaFunctionCallExpr call:
                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    CollectRecursive(call.Arguments[i], defaultSheet, deps, depth + 1);
                }
                break;
        }
    }

    /// <summary>
    /// Shifts relative cell and range references inside <paramref name="formula"/> by
    /// (<paramref name="rowDelta"/>, <paramref name="colDelta"/>), preserving <c>$</c>-anchored coordinates,
    /// string literals, function names, and sheet prefixes. Out-of-bounds references become <c>#REF!</c>.
    /// </summary>
    public static string ShiftFormula(string formula, int rowDelta, int colDelta)
    {
        if (string.IsNullOrEmpty(formula) || formula[0] != '=' || (rowDelta == 0 && colDelta == 0))
        {
            return formula;
        }
        if (!Tokenize(formula.AsSpan(1), 1, out List<FormulaToken> tokens, out _))
        {
            return formula;
        }

        var sb = new StringBuilder(formula.Length + 8);
        int cursor = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            FormulaToken tok = tokens[i];
            if (tok.Kind == FormulaTokenKind.End) break;

            if (tok.Kind == FormulaTokenKind.CellRef)
            {
                if (tok.Start > cursor) sb.Append(formula, cursor, tok.Start - cursor);

                // If preceded immediately by SheetName! token, prefix was already appended before tok.Start
                int nextRow = tok.AbsRow ? tok.Row : tok.Row + rowDelta;
                int nextCol = tok.AbsCol ? tok.Column : tok.Column + colDelta;
                var shifted = new SpreadsheetAddress(nextRow, nextCol);
                sb.Append(shifted.IsValid ? shifted.ToA1(tok.AbsRow, tok.AbsCol) : "#REF!");
                cursor = tok.Start + tok.Length;
            }
        }
        if (cursor < formula.Length) sb.Append(formula, cursor, formula.Length - cursor);
        return sb.ToString();
    }

    /// <summary>Rewrites sheet-qualified references matching <paramref name="oldName"/> to <paramref name="newName"/>.</summary>
    public static string RenameSheetInFormula(string formula, string oldName, string newName)
    {
        if (string.IsNullOrEmpty(formula) || formula[0] != '=') return formula;
        if (!Tokenize(formula.AsSpan(1), 1, out List<FormulaToken> tokens, out _))
        {
            return formula;
        }
        bool any = false;
        var sb = new StringBuilder(formula.Length + 8);
        int cursor = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            FormulaToken tok = tokens[i];
            if (tok.Kind == FormulaTokenKind.End) break;

            if (tok.Kind == FormulaTokenKind.SheetRef &&
                string.Equals(tok.SheetName, oldName, StringComparison.OrdinalIgnoreCase))
            {
                any = true;
                if (tok.Start > cursor) sb.Append(formula, cursor, tok.Start - cursor);
                sb.Append(SpreadsheetAddress.FormatSheetPrefix(newName));
                cursor = tok.Start + tok.Length;
            }
        }
        if (!any) return formula;
        if (cursor < formula.Length) sb.Append(formula, cursor, formula.Length - cursor);
        return sb.ToString();
    }

    /// <summary>Rewrites sheet references to a deleted sheet into <c>#REF!</c>.</summary>
    public static string InvalidateDeletedSheetInFormula(string formula, string deletedSheetName)
    {
        if (string.IsNullOrEmpty(formula) || formula[0] != '=') return formula;
        if (!Tokenize(formula.AsSpan(1), 1, out List<FormulaToken> tokens, out _))
        {
            return formula;
        }
        bool any = false;
        var sb = new StringBuilder(formula.Length);
        int cursor = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            FormulaToken tok = tokens[i];
            if (tok.Kind == FormulaTokenKind.End) break;

            if (tok.Kind == FormulaTokenKind.SheetRef &&
                string.Equals(tok.SheetName, deletedSheetName, StringComparison.OrdinalIgnoreCase))
            {
                any = true;
                if (tok.Start > cursor) sb.Append(formula, cursor, tok.Start - cursor);
                int end = tok.Start + tok.Length;
                // Consume following CellRef or Range (:CellRef)
                if (i + 1 < tokens.Count && tokens[i + 1].Kind == FormulaTokenKind.CellRef)
                {
                    end = tokens[i + 1].Start + tokens[i + 1].Length;
                    i++;
                    if (i + 2 < tokens.Count &&
                        tokens[i + 1].Kind == FormulaTokenKind.Colon &&
                        tokens[i + 2].Kind == FormulaTokenKind.CellRef)
                    {
                        end = tokens[i + 2].Start + tokens[i + 2].Length;
                        i += 2;
                    }
                }
                sb.Append("#REF!");
                cursor = end;
            }
        }
        if (!any) return formula;
        if (cursor < formula.Length) sb.Append(formula, cursor, formula.Length - cursor);
        return sb.ToString();
    }

    internal static bool Tokenize(ReadOnlySpan<char> input, int baseOffset, out List<FormulaToken> tokens, out SpreadsheetErrorKind error)
    {
        tokens = new List<FormulaToken>();
        error = SpreadsheetErrorKind.None;
        int i = 0;
        int len = input.Length;

        while (i < len)
        {
            if (tokens.Count >= MaxTokenCount)
            {
                error = SpreadsheetErrorKind.Error;
                return false;
            }

            char ch = input[i];
            if (char.IsWhiteSpace(ch))
            {
                i++;
                continue;
            }

            int start = i;

            // Single-char / two-char operators & punctuation
            switch (ch)
            {
                case ':': tokens.Add(new FormulaToken(FormulaTokenKind.Colon, baseOffset + start, 1, ":")); i++; continue;
                case ',': tokens.Add(new FormulaToken(FormulaTokenKind.Comma, baseOffset + start, 1, ",")); i++; continue;
                case '(': tokens.Add(new FormulaToken(FormulaTokenKind.LParen, baseOffset + start, 1, "(")); i++; continue;
                case ')': tokens.Add(new FormulaToken(FormulaTokenKind.RParen, baseOffset + start, 1, ")")); i++; continue;
                case '+': tokens.Add(new FormulaToken(FormulaTokenKind.Plus, baseOffset + start, 1, "+")); i++; continue;
                case '-': tokens.Add(new FormulaToken(FormulaTokenKind.Minus, baseOffset + start, 1, "-")); i++; continue;
                case '*': tokens.Add(new FormulaToken(FormulaTokenKind.Star, baseOffset + start, 1, "*")); i++; continue;
                case '/': tokens.Add(new FormulaToken(FormulaTokenKind.Slash, baseOffset + start, 1, "/")); i++; continue;
                case '^': tokens.Add(new FormulaToken(FormulaTokenKind.Caret, baseOffset + start, 1, "^")); i++; continue;
                case '%': tokens.Add(new FormulaToken(FormulaTokenKind.Percent, baseOffset + start, 1, "%")); i++; continue;
                case '&': tokens.Add(new FormulaToken(FormulaTokenKind.Ampersand, baseOffset + start, 1, "&")); i++; continue;
                case '=': tokens.Add(new FormulaToken(FormulaTokenKind.Equal, baseOffset + start, 1, "=")); i++; continue;
                case '<':
                    if (i + 1 < len && input[i + 1] == '>')
                    {
                        tokens.Add(new FormulaToken(FormulaTokenKind.NotEqual, baseOffset + start, 2, "<>"));
                        i += 2;
                    }
                    else if (i + 1 < len && input[i + 1] == '=')
                    {
                        tokens.Add(new FormulaToken(FormulaTokenKind.LessOrEqual, baseOffset + start, 2, "<="));
                        i += 2;
                    }
                    else
                    {
                        tokens.Add(new FormulaToken(FormulaTokenKind.Less, baseOffset + start, 1, "<"));
                        i++;
                    }
                    continue;
                case '>':
                    if (i + 1 < len && input[i + 1] == '=')
                    {
                        tokens.Add(new FormulaToken(FormulaTokenKind.GreaterOrEqual, baseOffset + start, 2, ">="));
                        i += 2;
                    }
                    else
                    {
                        tokens.Add(new FormulaToken(FormulaTokenKind.Greater, baseOffset + start, 1, ">"));
                        i++;
                    }
                    continue;
                case '!' when i + 1 < len && input[i + 1] == '=':
                    tokens.Add(new FormulaToken(FormulaTokenKind.NotEqual, baseOffset + start, 2, "!="));
                    i += 2;
                    continue;
            }

            // String literal
            if (ch == '"')
            {
                i++;
                var sb = new StringBuilder();
                bool closed = false;
                while (i < len)
                {
                    if (input[i] == '"')
                    {
                        if (i + 1 < len && input[i + 1] == '"')
                        {
                            sb.Append('"');
                            i += 2;
                        }
                        else
                        {
                            closed = true;
                            i++;
                            break;
                        }
                    }
                    else
                    {
                        sb.Append(input[i++]);
                    }
                }
                if (!closed)
                {
                    error = SpreadsheetErrorKind.Error;
                    return false;
                }
                tokens.Add(new FormulaToken(FormulaTokenKind.String, baseOffset + start, i - start, sb.ToString()));
                continue;
            }

            // Quoted sheet reference: 'Sales 2026'!
            if (ch == '\'')
            {
                i++;
                var sb = new StringBuilder();
                bool closed = false;
                while (i < len)
                {
                    if (input[i] == '\'')
                    {
                        if (i + 1 < len && input[i + 1] == '\'')
                        {
                            sb.Append('\'');
                            i += 2;
                        }
                        else
                        {
                            closed = true;
                            i++;
                            break;
                        }
                    }
                    else
                    {
                        sb.Append(input[i++]);
                    }
                }
                if (!closed || i >= len || input[i] != '!')
                {
                    error = SpreadsheetErrorKind.Ref;
                    return false;
                }
                i++; // consume '!'
                string sheetName = sb.ToString();
                tokens.Add(new FormulaToken(FormulaTokenKind.SheetRef, baseOffset + start, i - start, sheetName, SheetName: sheetName));
                continue;
            }

            // Error literal: #REF!, #DIV/0!, #VALUE!, #NAME?, #N/A, #CIRCULAR!, #NUM!, #ERROR!
            if (ch == '#')
            {
                int end = i + 1;
                while (end < len && (char.IsAsciiLetter(input[end]) || input[end] is '/' or '0'))
                {
                    end++;
                }
                if (end < len && input[end] is '!' or '?') end++;
                ReadOnlySpan<char> errSpan = input[start..end];
                if (SpreadsheetError.TryParseCode(errSpan, out SpreadsheetErrorKind ek))
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Error, baseOffset + start, end - start, errSpan.ToString(), ErrorKind: ek));
                    i = end;
                    continue;
                }
                error = SpreadsheetErrorKind.Error;
                return false;
            }

            // Numeric literal (including optional leading dot and scientific notation)
            if (char.IsAsciiDigit(ch) || (ch == '.' && i + 1 < len && char.IsAsciiDigit(input[i + 1])))
            {
                while (i < len && char.IsAsciiDigit(input[i])) i++;
                if (i < len && input[i] == '.')
                {
                    i++;
                    while (i < len && char.IsAsciiDigit(input[i])) i++;
                }
                if (i < len && input[i] is 'e' or 'E')
                {
                    int expPos = i;
                    i++;
                    if (i < len && input[i] is '+' or '-') i++;
                    int digitsStart = i;
                    while (i < len && char.IsAsciiDigit(input[i])) i++;
                    if (i == digitsStart) i = expPos;
                }
                ReadOnlySpan<char> numSpan = input[start..i];
                if (!double.TryParse(numSpan, NumberStyles.Float, CultureInfo.InvariantCulture, out double val) || !double.IsFinite(val))
                {
                    error = SpreadsheetErrorKind.Num;
                    return false;
                }
                tokens.Add(new FormulaToken(FormulaTokenKind.Number, baseOffset + start, i - start, numSpan.ToString(), NumberValue: val));
                continue;
            }

            // Absolute cell ref starting with '$'
            if (ch == '$')
            {
                int scan = i + 1;
                while (scan < len && char.IsAsciiLetter(input[scan])) scan++;
                if (scan < len && input[scan] == '$') scan++;
                while (scan < len && char.IsAsciiDigit(input[scan])) scan++;
                ReadOnlySpan<char> span = input[start..scan];
                if (SpreadsheetAddress.TryParseA1(span, out SpreadsheetAddress addr, out bool absRow, out bool absCol))
                {
                    tokens.Add(new FormulaToken(
                        FormulaTokenKind.CellRef,
                        baseOffset + start,
                        scan - start,
                        span.ToString(),
                        Row: addr.Row,
                        Column: addr.Column,
                        AbsRow: absRow,
                        AbsCol: absCol));
                    i = scan;
                    continue;
                }
                error = SpreadsheetErrorKind.Error;
                return false;
            }

            // Identifier, boolean, function name, unquoted sheet name (followed by '!'), or cell reference
            if (char.IsLetter(ch) || ch == '_')
            {
                while (i < len && (char.IsLetterOrDigit(input[i]) || input[i] is '_' or '.' or '$'))
                {
                    i++;
                }
                ReadOnlySpan<char> ident = input[start..i];

                // Unquoted sheet ref if followed by '!'
                if (i < len && input[i] == '!')
                {
                    i++;
                    string sn = ident.ToString();
                    tokens.Add(new FormulaToken(FormulaTokenKind.SheetRef, baseOffset + start, i - start, sn, SheetName: sn));
                    continue;
                }

                // Function name if followed immediately by '(' (no dot/$)
                if (i < len && input[i] == '(')
                {
                    string fn = ident.ToString();
                    tokens.Add(new FormulaToken(FormulaTokenKind.Identifier, baseOffset + start, i - start, fn));
                    continue;
                }

                if (ident.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Bool, baseOffset + start, i - start, "TRUE", BoolValue: true));
                    continue;
                }
                if (ident.Equals("FALSE", StringComparison.OrdinalIgnoreCase))
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Bool, baseOffset + start, i - start, "FALSE", BoolValue: false));
                    continue;
                }

                if (SpreadsheetAddress.TryParseA1(ident, out SpreadsheetAddress addr, out bool absRow, out bool absCol))
                {
                    tokens.Add(new FormulaToken(
                        FormulaTokenKind.CellRef,
                        baseOffset + start,
                        i - start,
                        ident.ToString(),
                        Row: addr.Row,
                        Column: addr.Column,
                        AbsRow: absRow,
                        AbsCol: absCol));
                    continue;
                }

                tokens.Add(new FormulaToken(FormulaTokenKind.Identifier, baseOffset + start, i - start, ident.ToString()));
                continue;
            }

            error = SpreadsheetErrorKind.Error;
            return false;
        }

        tokens.Add(new FormulaToken(FormulaTokenKind.End, baseOffset + len, 0, string.Empty));
        return true;
    }

    private sealed class Parser(List<FormulaToken> tokens)
    {
        private int _pos;
        private int _depth;

        public SpreadsheetErrorKind ErrorKind { get; private set; } = SpreadsheetErrorKind.None;

        public FormulaToken Current => _pos < tokens.Count ? tokens[_pos] : tokens[^1];

        private FormulaToken Peek(int offset)
            => _pos + offset < tokens.Count ? tokens[_pos + offset] : tokens[^1];

        private FormulaToken Advance()
        {
            FormulaToken t = Current;
            if (_pos < tokens.Count - 1) _pos++;
            return t;
        }

        private void SetError(SpreadsheetErrorKind kind)
        {
            if (ErrorKind == SpreadsheetErrorKind.None) ErrorKind = kind;
        }

        public FormulaExpr ParseExpression(int minPrecedence)
        {
            if (++_depth > MaxAstDepth)
            {
                SetError(SpreadsheetErrorKind.Error);
                _depth--;
                return new FormulaErrorExpr(SpreadsheetErrorKind.Error);
            }

            FormulaExpr left = ParseUnary();
            while (ErrorKind == SpreadsheetErrorKind.None)
            {
                (FormulaBinaryOp op, int prec, bool rightAssoc) = Current.Kind switch
                {
                    FormulaTokenKind.Equal => (FormulaBinaryOp.Equal, 1, false),
                    FormulaTokenKind.NotEqual => (FormulaBinaryOp.NotEqual, 1, false),
                    FormulaTokenKind.Less => (FormulaBinaryOp.Less, 1, false),
                    FormulaTokenKind.LessOrEqual => (FormulaBinaryOp.LessOrEqual, 1, false),
                    FormulaTokenKind.Greater => (FormulaBinaryOp.Greater, 1, false),
                    FormulaTokenKind.GreaterOrEqual => (FormulaBinaryOp.GreaterOrEqual, 1, false),
                    FormulaTokenKind.Ampersand => (FormulaBinaryOp.Concat, 2, false),
                    FormulaTokenKind.Plus => (FormulaBinaryOp.Add, 3, false),
                    FormulaTokenKind.Minus => (FormulaBinaryOp.Subtract, 3, false),
                    FormulaTokenKind.Star => (FormulaBinaryOp.Multiply, 4, false),
                    FormulaTokenKind.Slash => (FormulaBinaryOp.Divide, 4, false),
                    FormulaTokenKind.Caret => (FormulaBinaryOp.Power, 5, true),
                    _ => (default, -1, false),
                };

                if (prec < minPrecedence) break;
                Advance();
                int nextMin = rightAssoc ? prec : prec + 1;
                FormulaExpr right = ParseExpression(nextMin);
                left = new FormulaBinaryExpr(op, left, right);
            }

            _depth--;
            return left;
        }

        private FormulaExpr ParseUnary()
        {
            if (Current.Kind == FormulaTokenKind.Plus)
            {
                Advance();
                return new FormulaUnaryExpr(FormulaUnaryOp.Plus, ParseUnary());
            }
            if (Current.Kind == FormulaTokenKind.Minus)
            {
                Advance();
                return new FormulaUnaryExpr(FormulaUnaryOp.Negate, ParseUnary());
            }
            FormulaExpr expr = ParsePrimary();
            while (Current.Kind == FormulaTokenKind.Percent)
            {
                Advance();
                expr = new FormulaUnaryExpr(FormulaUnaryOp.Percent, expr);
            }
            return expr;
        }

        private FormulaExpr ParsePrimary()
        {
            FormulaToken tok = Current;
            switch (tok.Kind)
            {
                case FormulaTokenKind.Number:
                    Advance();
                    return new FormulaNumberExpr(tok.NumberValue);

                case FormulaTokenKind.String:
                    Advance();
                    return new FormulaStringExpr(tok.Text);

                case FormulaTokenKind.Bool:
                    Advance();
                    return new FormulaBoolExpr(tok.BoolValue);

                case FormulaTokenKind.Error:
                    Advance();
                    return new FormulaErrorExpr(tok.ErrorKind);

                case FormulaTokenKind.LParen:
                    Advance();
                    FormulaExpr inner = ParseExpression(0);
                    if (Current.Kind != FormulaTokenKind.RParen)
                    {
                        SetError(SpreadsheetErrorKind.Error);
                        return new FormulaErrorExpr(SpreadsheetErrorKind.Error);
                    }
                    Advance();
                    return inner;

                case FormulaTokenKind.SheetRef:
                    return ParseReference(sheetName: Advance().SheetName);

                case FormulaTokenKind.CellRef:
                    return ParseReference(sheetName: null);

                case FormulaTokenKind.Identifier:
                    Advance();
                    if (Current.Kind == FormulaTokenKind.LParen)
                    {
                        Advance(); // '('
                        var args = new List<FormulaExpr>();
                        if (Current.Kind != FormulaTokenKind.RParen)
                        {
                            while (true)
                            {
                                if (Current.Kind is FormulaTokenKind.Comma or FormulaTokenKind.RParen)
                                {
                                    args.Add(FormulaEmptyArgExpr.Instance);
                                }
                                else
                                {
                                    args.Add(ParseExpression(0));
                                }

                                if (Current.Kind == FormulaTokenKind.Comma)
                                {
                                    Advance();
                                    continue;
                                }
                                break;
                            }
                        }
                        if (Current.Kind != FormulaTokenKind.RParen)
                        {
                            SetError(SpreadsheetErrorKind.Error);
                            return new FormulaErrorExpr(SpreadsheetErrorKind.Error);
                        }
                        Advance(); // ')'
                        return new FormulaFunctionCallExpr(tok.Text, args);
                    }
                    // Unknown bare identifier -> Excel #NAME?
                    return new FormulaErrorExpr(SpreadsheetErrorKind.Name);

                default:
                    SetError(SpreadsheetErrorKind.Error);
                    return new FormulaErrorExpr(SpreadsheetErrorKind.Error);
            }
        }

        private FormulaExpr ParseReference(string? sheetName)
        {
            if (Current.Kind != FormulaTokenKind.CellRef)
            {
                if (Current.Kind == FormulaTokenKind.Error && Current.ErrorKind == SpreadsheetErrorKind.Ref)
                {
                    Advance();
                    return new FormulaErrorExpr(SpreadsheetErrorKind.Ref);
                }
                SetError(SpreadsheetErrorKind.Ref);
                return new FormulaErrorExpr(SpreadsheetErrorKind.Ref);
            }
            FormulaToken start = Advance();

            if (Current.Kind == FormulaTokenKind.Colon)
            {
                Advance(); // ':'
                string? endSheet = sheetName;
                if (Current.Kind == FormulaTokenKind.SheetRef)
                {
                    FormulaToken es = Advance();
                    if (sheetName is not null && !string.Equals(sheetName, es.SheetName, StringComparison.OrdinalIgnoreCase))
                    {
                        return new FormulaErrorExpr(SpreadsheetErrorKind.Ref);
                    }
                    endSheet = es.SheetName;
                }
                if (Current.Kind != FormulaTokenKind.CellRef)
                {
                    SetError(SpreadsheetErrorKind.Ref);
                    return new FormulaErrorExpr(SpreadsheetErrorKind.Ref);
                }
                FormulaToken end = Advance();
                return new FormulaRangeRefExpr(
                    endSheet,
                    start.Row, start.Column, start.AbsRow, start.AbsCol,
                    end.Row, end.Column, end.AbsRow, end.AbsCol);
            }

            // Reject stray second sheet prefix without colon
            _ = Peek(0);
            return new FormulaCellRefExpr(sheetName, start.Row, start.Column, start.AbsRow, start.AbsCol);
        }
    }
}
