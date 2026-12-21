using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Reporting;

/// <summary>Evaluation context supplied to <see cref="ReportExpressionEvaluator"/>.</summary>
public sealed class ReportExpressionContext
{
    public IReportRow? CurrentRow { get; init; }
    public IReadOnlyList<IReportRow> GroupRows { get; init; } = [];
    public IReadOnlyList<IReportRow> ReportRows { get; init; } = [];
    public IReadOnlyList<IReportRow> PageRows { get; init; } = [];
    public IReadOnlyDictionary<string, object?> Parameters { get; init; } = s_emptyParams;
    public int PageNumber { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public int RowNumber { get; init; }
    public int GroupRowNumber { get; init; }
    public DateTimeOffset PrintDate { get; init; } = DateTimeOffset.Now;
    public string DefaultAggregateScope { get; init; } = "Report";
    public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;

    private static readonly Dictionary<string, object?> s_emptyParams = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<IReportRow> GetScopeRows(string? scope)
    {
        string effective = string.IsNullOrWhiteSpace(scope) ? DefaultAggregateScope : scope;
        if (string.Equals(effective, "Group", StringComparison.OrdinalIgnoreCase))
        {
            return GroupRows;
        }
        if (string.Equals(effective, "Page", StringComparison.OrdinalIgnoreCase))
        {
            return PageRows;
        }
        return ReportRows;
    }
}

/// <summary>
/// Zero-reflection recursive-descent expression parser and evaluator supporting field lookups
/// (<c>[Customer.Name]</c>, <c>Customer</c>), aggregates (<c>Sum</c>, <c>Avg</c>, <c>Count</c>, <c>Min</c>, <c>Max</c>
/// scoped to Group/Report/Page), built-ins (<c>PageNumber</c>, <c>TotalPages</c>, <c>RowNumber</c>, <c>PrintDate</c>),
/// arithmetic, comparisons, logical operators, string operations, <c>IIF</c>, and <c>Format</c>.
/// </summary>
public static class ReportExpressionEvaluator
{
    private static readonly ConcurrentDictionary<string, ExprNode> s_cache = new(StringComparer.Ordinal);

    /// <summary>Evaluates an expression string and returns the raw value.</summary>
    public static object? Evaluate(string? expression, ReportExpressionContext context, List<string>? warnings = null)
    {
        if (string.IsNullOrWhiteSpace(expression)) return null;
        string normalized = NormalizeExpression(expression);
        try
        {
            ExprNode ast = ParseCached(normalized);
            return ast.Eval(context);
        }
        catch (Exception ex)
        {
            warnings?.Add($"Expression '{expression}' failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>Evaluates an expression and formats the result using an optional .NET format pattern.</summary>
    public static string EvaluateFormatted(
        string? expression,
        ReportExpressionContext context,
        string? format = null,
        List<string>? warnings = null)
    {
        object? value = Evaluate(expression, context, warnings);
        return FormatValue(value, format, context.Culture);
    }

    /// <summary>Evaluates inline <c>{{expr}}</c> placeholders in literal text; returns literal unchanged when absent.</summary>
    public static string EvaluateTemplate(
        string? template,
        ReportExpressionContext context,
        List<string>? warnings = null)
    {
        if (string.IsNullOrEmpty(template)) return string.Empty;
        if (!template.Contains("{{", StringComparison.Ordinal)) return template;

        var sb = new StringBuilder(template.Length + 16);
        int pos = 0;
        while (pos < template.Length)
        {
            int start = template.IndexOf("{{", pos, StringComparison.Ordinal);
            if (start < 0)
            {
                sb.Append(template, pos, template.Length - pos);
                break;
            }
            sb.Append(template, pos, start - pos);
            int end = template.IndexOf("}}", start + 2, StringComparison.Ordinal);
            if (end < 0)
            {
                sb.Append(template, start, template.Length - start);
                break;
            }
            string inner = template[(start + 2)..end];
            sb.Append(EvaluateFormatted(inner, context, null, warnings));
            pos = end + 2;
        }
        return sb.ToString();
    }

    /// <summary>Returns true when the expression depends on pass-2 values (<c>TotalPages</c> or <c>Page</c>-scoped aggregates).</summary>
    public static bool RequiresSecondPass(string? expression)
    {
        if (string.IsNullOrWhiteSpace(expression)) return false;
        try
        {
            ExprNode ast = ParseCached(NormalizeExpression(expression));
            return ast.RequiresSecondPass();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Returns true when a <c>{{...}}</c> text template depends on pass-2 values.</summary>
    public static bool TemplateRequiresSecondPass(string? template)
    {
        if (string.IsNullOrEmpty(template) || !template.Contains("{{", StringComparison.Ordinal)) return false;
        int pos = 0;
        while (pos < template.Length)
        {
            int start = template.IndexOf("{{", pos, StringComparison.Ordinal);
            if (start < 0) break;
            int end = template.IndexOf("}}", start + 2, StringComparison.Ordinal);
            if (end < 0) break;
            if (RequiresSecondPass(template[(start + 2)..end])) return true;
            pos = end + 2;
        }
        return false;
    }

    /// <summary>Formats any report value with an optional format string and culture without reflection.</summary>
    public static string FormatValue(object? value, string? format, CultureInfo culture)
    {
        if (value is null) return string.Empty;
        if (!string.IsNullOrWhiteSpace(format) && value is IFormattable formattable)
        {
            return formattable.ToString(format, culture);
        }
        return value switch
        {
            string s => s,
            bool b => b ? "true" : "false",
            IFormattable f => f.ToString(null, culture),
            _ => value.ToString() ?? string.Empty,
        };
    }

    /// <summary>Attempts to convert a boxed value to <see cref="decimal"/> without reflection.</summary>
    public static bool TryToDecimal(object? value, out decimal result)
    {
        switch (value)
        {
            case null:
                result = 0m;
                return false;
            case decimal d:
                result = d;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case short s:
                result = s;
                return true;
            case byte b:
                result = b;
                return true;
            case sbyte sb:
                result = sb;
                return true;
            case uint ui:
                result = ui;
                return true;
            case ulong ul:
                result = ul;
                return true;
            case ushort us:
                result = us;
                return true;
            case double dbl when double.IsFinite(dbl):
                try
                {
                    result = Convert.ToDecimal(dbl, CultureInfo.InvariantCulture);
                    return true;
                }
                catch (OverflowException)
                {
                    result = 0m;
                    return false;
                }
            case float flt when float.IsFinite(flt):
                try
                {
                    result = Convert.ToDecimal(flt, CultureInfo.InvariantCulture);
                    return true;
                }
                catch (OverflowException)
                {
                    result = 0m;
                    return false;
                }
            case string str:
                return decimal.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
            default:
                result = 0m;
                return false;
        }
    }

    /// <summary>Converts a boxed value to a truthy boolean.</summary>
    public static bool ToBoolean(object? value) => value switch
    {
        null => false,
        bool b => b,
        string s => s.Length > 0
                    && !string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(s, "0", StringComparison.Ordinal),
        _ when TryToDecimal(value, out decimal d) => d != 0m,
        _ => true,
    };

    private static string NormalizeExpression(string expression)
    {
        string trimmed = expression.Trim();
        if (trimmed.Length > 1 && trimmed[0] == '=' && trimmed[1] != '=')
        {
            return trimmed[1..].Trim();
        }
        return trimmed;
    }

    private static ExprNode ParseCached(string expression)
        => s_cache.GetOrAdd(expression, static expr =>
        {
            List<Token> tokens = Lex(expr);
            var parser = new Parser(tokens);
            ExprNode node = parser.ParseExpression();
            if (!parser.IsAtEnd)
            {
                throw new FormatException($"Unexpected token '{parser.Current.Text}' at position {parser.Current.Position}.");
            }
            return node;
        });

    // ------------------------------------------------------------------ Lexer

    private enum TokenKind
    {
        Eof,
        Number,
        String,
        Identifier,
        BracketField,
        Plus,
        Minus,
        Star,
        Slash,
        Percent,
        LParen,
        RParen,
        Comma,
        Eq,
        Neq,
        Lt,
        Lte,
        Gt,
        Gte,
        And,
        Or,
        Not,
    }

    private readonly record struct Token(TokenKind Kind, string Text, int Position);

    private static List<Token> Lex(string input)
    {
        var tokens = new List<Token>(16);
        int i = 0;
        int len = input.Length;
        while (i < len)
        {
            char c = input[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }

            int start = i;
            if (c == '[')
            {
                i++;
                int end = input.IndexOf(']', i);
                if (end < 0) throw new FormatException($"Unclosed field bracket at position {start}.");
                string field = input[i..end].Trim();
                tokens.Add(new Token(TokenKind.BracketField, field, start));
                i = end + 1;
                continue;
            }

            if (c is '"' or '\'')
            {
                char quote = c;
                i++;
                var sb = new StringBuilder();
                bool closed = false;
                while (i < len)
                {
                    char ch = input[i++];
                    if (ch == '\\' && i < len)
                    {
                        char esc = input[i++];
                        sb.Append(esc switch
                        {
                            'n' => '\n',
                            'r' => '\r',
                            't' => '\t',
                            _ => esc,
                        });
                        continue;
                    }
                    if (ch == quote)
                    {
                        if (i < len && input[i] == quote)
                        {
                            sb.Append(quote);
                            i++;
                            continue;
                        }
                        closed = true;
                        break;
                    }
                    sb.Append(ch);
                }
                if (!closed) throw new FormatException($"Unterminated string literal at position {start}.");
                tokens.Add(new Token(TokenKind.String, sb.ToString(), start));
                continue;
            }

            if (char.IsDigit(c))
            {
                while (i < len && (char.IsDigit(input[i]) || input[i] == '.')) i++;
                tokens.Add(new Token(TokenKind.Number, input[start..i], start));
                continue;
            }

            if (char.IsLetter(c) || c is '_' or '@')
            {
                while (i < len && (char.IsLetterOrDigit(input[i]) || input[i] is '_' or '.' or '@')) i++;
                string ident = input[start..i];
                if (string.Equals(ident, "AND", StringComparison.OrdinalIgnoreCase))
                    tokens.Add(new Token(TokenKind.And, ident, start));
                else if (string.Equals(ident, "OR", StringComparison.OrdinalIgnoreCase))
                    tokens.Add(new Token(TokenKind.Or, ident, start));
                else if (string.Equals(ident, "NOT", StringComparison.OrdinalIgnoreCase))
                    tokens.Add(new Token(TokenKind.Not, ident, start));
                else
                    tokens.Add(new Token(TokenKind.Identifier, ident, start));
                continue;
            }

            switch (c)
            {
                case '+': tokens.Add(new Token(TokenKind.Plus, "+", start)); i++; break;
                case '-': tokens.Add(new Token(TokenKind.Minus, "-", start)); i++; break;
                case '*': tokens.Add(new Token(TokenKind.Star, "*", start)); i++; break;
                case '/': tokens.Add(new Token(TokenKind.Slash, "/", start)); i++; break;
                case '%': tokens.Add(new Token(TokenKind.Percent, "%", start)); i++; break;
                case '(': tokens.Add(new Token(TokenKind.LParen, "(", start)); i++; break;
                case ')': tokens.Add(new Token(TokenKind.RParen, ")", start)); i++; break;
                case ',': tokens.Add(new Token(TokenKind.Comma, ",", start)); i++; break;
                case '=':
                    if (i + 1 < len && input[i + 1] == '=') { tokens.Add(new Token(TokenKind.Eq, "==", start)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Eq, "=", start)); i++; }
                    break;
                case '!':
                    if (i + 1 < len && input[i + 1] == '=') { tokens.Add(new Token(TokenKind.Neq, "!=", start)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Not, "!", start)); i++; }
                    break;
                case '<':
                    if (i + 1 < len && input[i + 1] == '=') { tokens.Add(new Token(TokenKind.Lte, "<=", start)); i += 2; }
                    else if (i + 1 < len && input[i + 1] == '>') { tokens.Add(new Token(TokenKind.Neq, "<>", start)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Lt, "<", start)); i++; }
                    break;
                case '>':
                    if (i + 1 < len && input[i + 1] == '=') { tokens.Add(new Token(TokenKind.Gte, ">=", start)); i += 2; }
                    else { tokens.Add(new Token(TokenKind.Gt, ">", start)); i++; }
                    break;
                case '&':
                    if (i + 1 < len && input[i + 1] == '&') { tokens.Add(new Token(TokenKind.And, "&&", start)); i += 2; }
                    else throw new FormatException($"Unexpected character '&' at position {start}.");
                    break;
                case '|':
                    if (i + 1 < len && input[i + 1] == '|') { tokens.Add(new Token(TokenKind.Or, "||", start)); i += 2; }
                    else throw new FormatException($"Unexpected character '|' at position {start}.");
                    break;
                default:
                    throw new FormatException($"Unexpected character '{c}' at position {start}.");
            }
        }

        tokens.Add(new Token(TokenKind.Eof, string.Empty, len));
        return tokens;
    }

    // ------------------------------------------------------------------ Parser

    private sealed class Parser
    {
        private readonly List<Token> _tokens;
        private int _pos;

        public Parser(List<Token> tokens) => _tokens = tokens;

        public Token Current => _pos < _tokens.Count ? _tokens[_pos] : _tokens[^1];
        public bool IsAtEnd => Current.Kind == TokenKind.Eof;

        private Token Advance()
        {
            Token t = Current;
            if (_pos < _tokens.Count - 1) _pos++;
            return t;
        }

        private bool Match(TokenKind kind)
        {
            if (Current.Kind != kind) return false;
            Advance();
            return true;
        }

        public ExprNode ParseExpression() => ParseOr();

        private ExprNode ParseOr()
        {
            ExprNode left = ParseAnd();
            while (Match(TokenKind.Or))
            {
                left = new BinaryNode(TokenKind.Or, left, ParseAnd());
            }
            return left;
        }

        private ExprNode ParseAnd()
        {
            ExprNode left = ParseEquality();
            while (Match(TokenKind.And))
            {
                left = new BinaryNode(TokenKind.And, left, ParseEquality());
            }
            return left;
        }

        private ExprNode ParseEquality()
        {
            ExprNode left = ParseComparison();
            while (Current.Kind is TokenKind.Eq or TokenKind.Neq)
            {
                TokenKind op = Advance().Kind;
                left = new BinaryNode(op, left, ParseComparison());
            }
            return left;
        }

        private ExprNode ParseComparison()
        {
            ExprNode left = ParseAdditive();
            while (Current.Kind is TokenKind.Lt or TokenKind.Lte or TokenKind.Gt or TokenKind.Gte)
            {
                TokenKind op = Advance().Kind;
                left = new BinaryNode(op, left, ParseAdditive());
            }
            return left;
        }

        private ExprNode ParseAdditive()
        {
            ExprNode left = ParseMultiplicative();
            while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
            {
                TokenKind op = Advance().Kind;
                left = new BinaryNode(op, left, ParseMultiplicative());
            }
            return left;
        }

        private ExprNode ParseMultiplicative()
        {
            ExprNode left = ParseUnary();
            while (Current.Kind is TokenKind.Star or TokenKind.Slash or TokenKind.Percent)
            {
                TokenKind op = Advance().Kind;
                left = new BinaryNode(op, left, ParseUnary());
            }
            return left;
        }

        private ExprNode ParseUnary()
        {
            if (Match(TokenKind.Minus)) return new UnaryNode(TokenKind.Minus, ParseUnary());
            if (Match(TokenKind.Plus)) return ParseUnary();
            if (Match(TokenKind.Not)) return new UnaryNode(TokenKind.Not, ParseUnary());
            return ParsePrimary();
        }

        private ExprNode ParsePrimary()
        {
            Token t = Current;
            switch (t.Kind)
            {
                case TokenKind.Number:
                    Advance();
                    if (decimal.TryParse(t.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal dec))
                    {
                        return new LiteralNode(dec);
                    }
                    if (double.TryParse(t.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double dbl))
                    {
                        return new LiteralNode(dbl);
                    }
                    throw new FormatException($"Invalid numeric literal '{t.Text}'.");

                case TokenKind.String:
                    Advance();
                    return new LiteralNode(t.Text);

                case TokenKind.BracketField:
                    Advance();
                    return new FieldNode(t.Text, allowBuiltIns: false);

                case TokenKind.Identifier:
                    Advance();
                    if (Match(TokenKind.LParen))
                    {
                        var args = new List<ExprNode>();
                        if (!Match(TokenKind.RParen))
                        {
                            do
                            {
                                args.Add(ParseExpression());
                            } while (Match(TokenKind.Comma));

                            if (!Match(TokenKind.RParen))
                            {
                                throw new FormatException($"Expected ')' closing call to '{t.Text}'.");
                            }
                        }
                        return new CallNode(t.Text, args);
                    }
                    if (string.Equals(t.Text, "true", StringComparison.OrdinalIgnoreCase)) return new LiteralNode(true);
                    if (string.Equals(t.Text, "false", StringComparison.OrdinalIgnoreCase)) return new LiteralNode(false);
                    if (string.Equals(t.Text, "null", StringComparison.OrdinalIgnoreCase)) return new LiteralNode(null);
                    return new FieldNode(t.Text, allowBuiltIns: true);

                case TokenKind.LParen:
                    Advance();
                    ExprNode inner = ParseExpression();
                    if (!Match(TokenKind.RParen))
                    {
                        throw new FormatException("Expected closing ')'.");
                    }
                    return inner;

                default:
                    throw new FormatException($"Unexpected token '{t.Text}' at position {t.Position}.");
            }
        }
    }

    // ------------------------------------------------------------------ AST Nodes

    private abstract class ExprNode
    {
        public abstract object? Eval(ReportExpressionContext ctx);
        public abstract bool RequiresSecondPass();
    }

    private sealed class LiteralNode : ExprNode
    {
        private readonly object? _value;
        public LiteralNode(object? value) => _value = value;
        public override object? Eval(ReportExpressionContext ctx) => _value;
        public override bool RequiresSecondPass() => false;
        public string? AsString() => _value as string;
    }

    private sealed class FieldNode : ExprNode
    {
        private readonly string _name;
        private readonly bool _allowBuiltIns;

        public FieldNode(string name, bool allowBuiltIns)
        {
            _name = name;
            _allowBuiltIns = allowBuiltIns;
        }

        public string Name => _name;

        public override bool RequiresSecondPass()
            => _allowBuiltIns && string.Equals(_name, "TotalPages", StringComparison.OrdinalIgnoreCase);

        public override object? Eval(ReportExpressionContext ctx)
        {
            if (_allowBuiltIns)
            {
                if (string.Equals(_name, "PageNumber", StringComparison.OrdinalIgnoreCase)) return ctx.PageNumber;
                if (string.Equals(_name, "TotalPages", StringComparison.OrdinalIgnoreCase)) return ctx.TotalPages;
                if (string.Equals(_name, "RowNumber", StringComparison.OrdinalIgnoreCase)) return ctx.RowNumber;
                if (string.Equals(_name, "GroupRowNumber", StringComparison.OrdinalIgnoreCase)) return ctx.GroupRowNumber;
                if (string.Equals(_name, "PrintDate", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(_name, "Now", StringComparison.OrdinalIgnoreCase))
                {
                    return ctx.PrintDate;
                }
                if (string.Equals(_name, "Today", StringComparison.OrdinalIgnoreCase)) return ctx.PrintDate.Date;
            }

            if (ctx.CurrentRow is not null && ctx.CurrentRow.TryGetValue(_name, out object? rowVal))
            {
                return rowVal;
            }
            if (ctx.Parameters.TryGetValue(_name, out object? paramVal))
            {
                return paramVal;
            }
            return null;
        }
    }

    private sealed class UnaryNode : ExprNode
    {
        private readonly TokenKind _op;
        private readonly ExprNode _operand;

        public UnaryNode(TokenKind op, ExprNode operand)
        {
            _op = op;
            _operand = operand;
        }

        public override bool RequiresSecondPass() => _operand.RequiresSecondPass();

        public override object? Eval(ReportExpressionContext ctx)
        {
            object? val = _operand.Eval(ctx);
            return _op switch
            {
                TokenKind.Not => !ToBoolean(val),
                TokenKind.Minus => TryToDecimal(val, out decimal d) ? -d : null,
                _ => val,
            };
        }
    }

    private sealed class BinaryNode : ExprNode
    {
        private readonly TokenKind _op;
        private readonly ExprNode _left;
        private readonly ExprNode _right;

        public BinaryNode(TokenKind op, ExprNode left, ExprNode right)
        {
            _op = op;
            _left = left;
            _right = right;
        }

        public override bool RequiresSecondPass() => _left.RequiresSecondPass() || _right.RequiresSecondPass();

        public override object? Eval(ReportExpressionContext ctx)
        {
            if (_op == TokenKind.And)
            {
                return ToBoolean(_left.Eval(ctx)) && ToBoolean(_right.Eval(ctx));
            }
            if (_op == TokenKind.Or)
            {
                return ToBoolean(_left.Eval(ctx)) || ToBoolean(_right.Eval(ctx));
            }

            object? l = _left.Eval(ctx);
            object? r = _right.Eval(ctx);

            switch (_op)
            {
                case TokenKind.Plus:
                    if (l is string || r is string)
                    {
                        return FormatValue(l, null, ctx.Culture) + FormatValue(r, null, ctx.Culture);
                    }
                    if (TryToDecimal(l, out decimal lp) && TryToDecimal(r, out decimal rp))
                    {
                        return lp + rp;
                    }
                    return null;
                case TokenKind.Minus:
                    return TryToDecimal(l, out decimal lm) && TryToDecimal(r, out decimal rm) ? lm - rm : null;
                case TokenKind.Star:
                    return TryToDecimal(l, out decimal ls) && TryToDecimal(r, out decimal rs) ? ls * rs : null;
                case TokenKind.Slash:
                    return TryToDecimal(l, out decimal ld) && TryToDecimal(r, out decimal rd) && rd != 0m ? ld / rd : null;
                case TokenKind.Percent:
                    return TryToDecimal(l, out decimal lmod) && TryToDecimal(r, out decimal rmod) && rmod != 0m ? lmod % rmod : null;
                case TokenKind.Eq:
                    return CompareValues(l, r) == 0;
                case TokenKind.Neq:
                    return CompareValues(l, r) != 0;
                case TokenKind.Lt:
                    return CompareValues(l, r) < 0;
                case TokenKind.Lte:
                    return CompareValues(l, r) <= 0;
                case TokenKind.Gt:
                    return CompareValues(l, r) > 0;
                case TokenKind.Gte:
                    return CompareValues(l, r) >= 0;
                default:
                    return null;
            }
        }

        private static int CompareValues(object? l, object? r)
        {
            if (l is null && r is null) return 0;
            if (l is null) return -1;
            if (r is null) return 1;
            if (l is bool lb && r is bool rb) return lb.CompareTo(rb);
            if (TryToDecimal(l, out decimal ld) && TryToDecimal(r, out decimal rd)) return ld.CompareTo(rd);
            if (l is DateTimeOffset ldo && r is DateTimeOffset rdo) return ldo.CompareTo(rdo);
            if (l is DateTime ldt && r is DateTime rdt) return ldt.CompareTo(rdt);
            if (l is DateOnly ld1 && r is DateOnly rd1) return ld1.CompareTo(rd1);
            return string.Compare(l.ToString(), r.ToString(), StringComparison.OrdinalIgnoreCase);
        }
    }

    private sealed class CallNode : ExprNode
    {
        private readonly string _name;
        private readonly List<ExprNode> _args;

        public CallNode(string name, List<ExprNode> args)
        {
            _name = name;
            _args = args;
        }

        public override bool RequiresSecondPass()
        {
            string upper = _name.ToUpperInvariant();
            if (upper is "SUM" or "AVG" or "COUNT" or "MIN" or "MAX")
            {
                string? scope = ExtractExplicitScope();
                if (string.Equals(scope, "Page", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            foreach (ExprNode arg in _args)
            {
                if (arg.RequiresSecondPass()) return true;
            }
            return false;
        }

        private string? ExtractExplicitScope()
        {
            if (_args.Count == 1 && string.Equals(_name, "COUNT", StringComparison.OrdinalIgnoreCase))
            {
                string? candidate = TryReadScopeName(_args[0]);
                if (IsScopeName(candidate)) return candidate;
            }
            if (_args.Count >= 2)
            {
                string? candidate = TryReadScopeName(_args[1]);
                if (IsScopeName(candidate)) return candidate;
            }
            return null;
        }

        private static string? TryReadScopeName(ExprNode node) => node switch
        {
            LiteralNode lit => lit.AsString(),
            FieldNode fn => fn.Name,
            _ => null,
        };

        private static bool IsScopeName(string? name)
            => string.Equals(name, "Group", StringComparison.OrdinalIgnoreCase)
               || string.Equals(name, "Report", StringComparison.OrdinalIgnoreCase)
               || string.Equals(name, "Page", StringComparison.OrdinalIgnoreCase);

        public override object? Eval(ReportExpressionContext ctx)
        {
            string upper = _name.ToUpperInvariant();
            switch (upper)
            {
                case "SUM": return EvalAggregate(ctx, CrossTabAggregate.Sum);
                case "AVG": return EvalAggregate(ctx, CrossTabAggregate.Avg);
                case "COUNT": return EvalCount(ctx);
                case "MIN": return EvalAggregate(ctx, CrossTabAggregate.Min);
                case "MAX": return EvalAggregate(ctx, CrossTabAggregate.Max);

                case "IIF":
                case "IF":
                    if (_args.Count < 3) return null;
                    return ToBoolean(_args[0].Eval(ctx)) ? _args[1].Eval(ctx) : _args[2].Eval(ctx);

                case "COALESCE":
                    foreach (ExprNode arg in _args)
                    {
                        object? v = arg.Eval(ctx);
                        if (v is not null) return v;
                    }
                    return null;

                case "ISNULL":
                    return _args.Count == 0 || _args[0].Eval(ctx) is null;

                case "FORMAT":
                {
                    if (_args.Count == 0) return string.Empty;
                    object? val = _args[0].Eval(ctx);
                    string? pattern = _args.Count > 1 ? _args[1].Eval(ctx)?.ToString() : null;
                    return FormatValue(val, pattern, ctx.Culture);
                }

                case "UPPER":
                    return _args.Count > 0 ? FormatValue(_args[0].Eval(ctx), null, ctx.Culture).ToUpper(ctx.Culture) : string.Empty;
                case "LOWER":
                    return _args.Count > 0 ? FormatValue(_args[0].Eval(ctx), null, ctx.Culture).ToLower(ctx.Culture) : string.Empty;
                case "TRIM":
                    return _args.Count > 0 ? FormatValue(_args[0].Eval(ctx), null, ctx.Culture).Trim() : string.Empty;
                case "LEN":
                case "LENGTH":
                    return _args.Count > 0 ? FormatValue(_args[0].Eval(ctx), null, ctx.Culture).Length : 0;
                case "LEFT":
                {
                    if (_args.Count < 2) return string.Empty;
                    string s = FormatValue(_args[0].Eval(ctx), null, ctx.Culture);
                    int n = TryToDecimal(_args[1].Eval(ctx), out decimal d) ? Math.Max(0, (int)d) : 0;
                    return n >= s.Length ? s : s[..n];
                }
                case "RIGHT":
                {
                    if (_args.Count < 2) return string.Empty;
                    string s = FormatValue(_args[0].Eval(ctx), null, ctx.Culture);
                    int n = TryToDecimal(_args[1].Eval(ctx), out decimal d) ? Math.Max(0, (int)d) : 0;
                    return n >= s.Length ? s : s[(s.Length - n)..];
                }
                case "SUBSTR":
                case "SUBSTRING":
                {
                    if (_args.Count < 2) return string.Empty;
                    string s = FormatValue(_args[0].Eval(ctx), null, ctx.Culture);
                    int start = TryToDecimal(_args[1].Eval(ctx), out decimal sd) ? Math.Clamp((int)sd, 0, s.Length) : 0;
                    if (_args.Count < 3) return s[start..];
                    int len = TryToDecimal(_args[2].Eval(ctx), out decimal ld) ? Math.Max(0, (int)ld) : 0;
                    return s.Substring(start, Math.Min(len, s.Length - start));
                }
                case "CONCAT":
                {
                    var sb = new StringBuilder();
                    foreach (ExprNode arg in _args)
                    {
                        sb.Append(FormatValue(arg.Eval(ctx), null, ctx.Culture));
                    }
                    return sb.ToString();
                }
                case "CONTAINS":
                {
                    if (_args.Count < 2) return false;
                    string s = FormatValue(_args[0].Eval(ctx), null, ctx.Culture);
                    string sub = FormatValue(_args[1].Eval(ctx), null, ctx.Culture);
                    return s.Contains(sub, StringComparison.OrdinalIgnoreCase);
                }
                case "REPLACE":
                {
                    if (_args.Count < 3) return string.Empty;
                    string s = FormatValue(_args[0].Eval(ctx), null, ctx.Culture);
                    string oldVal = FormatValue(_args[1].Eval(ctx), null, ctx.Culture);
                    string newVal = FormatValue(_args[2].Eval(ctx), null, ctx.Culture);
                    return oldVal.Length == 0 ? s : s.Replace(oldVal, newVal, StringComparison.Ordinal);
                }
                case "ROUND":
                {
                    if (_args.Count == 0 || !TryToDecimal(_args[0].Eval(ctx), out decimal d)) return null;
                    int decimals = _args.Count > 1 && TryToDecimal(_args[1].Eval(ctx), out decimal dd) ? Math.Clamp((int)dd, 0, 28) : 0;
                    return Math.Round(d, decimals, MidpointRounding.AwayFromZero);
                }
                case "ABS":
                    return _args.Count > 0 && TryToDecimal(_args[0].Eval(ctx), out decimal absVal) ? Math.Abs(absVal) : null;
                case "FLOOR":
                    return _args.Count > 0 && TryToDecimal(_args[0].Eval(ctx), out decimal flVal) ? Math.Floor(flVal) : null;
                case "CEILING":
                case "CEIL":
                    return _args.Count > 0 && TryToDecimal(_args[0].Eval(ctx), out decimal cVal) ? Math.Ceiling(cVal) : null;
                default:
                    throw new FormatException($"Unknown function '{_name}'.");
            }
        }

        private object? EvalCount(ReportExpressionContext ctx)
        {
            if (_args.Count == 0)
            {
                return ctx.GetScopeRows(null).Count;
            }
            string? maybeScope = TryReadScopeName(_args[0]);
            if (_args.Count == 1 && IsScopeName(maybeScope))
            {
                return ctx.GetScopeRows(maybeScope).Count;
            }

            IReadOnlyList<IReportRow> rows = ctx.GetScopeRows(ExtractExplicitScope());
            ExprNode valueExpr = _args[0];
            int count = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var rowCtx = new ReportExpressionContext
                {
                    CurrentRow = rows[i],
                    GroupRows = ctx.GroupRows,
                    ReportRows = ctx.ReportRows,
                    PageRows = ctx.PageRows,
                    Parameters = ctx.Parameters,
                    PageNumber = ctx.PageNumber,
                    TotalPages = ctx.TotalPages,
                    RowNumber = i + 1,
                    PrintDate = ctx.PrintDate,
                    Culture = ctx.Culture,
                };
                if (valueExpr.Eval(rowCtx) is not null)
                {
                    count++;
                }
            }
            return count;
        }

        private object? EvalAggregate(ReportExpressionContext ctx, CrossTabAggregate kind)
        {
            if (_args.Count == 0) return null;
            IReadOnlyList<IReportRow> rows = ctx.GetScopeRows(ExtractExplicitScope());
            if (rows.Count == 0) return kind == CrossTabAggregate.Sum ? 0m : null;

            ExprNode valueExpr = _args[0];
            decimal sum = 0m;
            decimal min = decimal.MaxValue;
            decimal max = decimal.MinValue;
            int numCount = 0;

            for (int i = 0; i < rows.Count; i++)
            {
                var rowCtx = new ReportExpressionContext
                {
                    CurrentRow = rows[i],
                    GroupRows = ctx.GroupRows,
                    ReportRows = ctx.ReportRows,
                    PageRows = ctx.PageRows,
                    Parameters = ctx.Parameters,
                    PageNumber = ctx.PageNumber,
                    TotalPages = ctx.TotalPages,
                    RowNumber = i + 1,
                    PrintDate = ctx.PrintDate,
                    Culture = ctx.Culture,
                };
                if (TryToDecimal(valueExpr.Eval(rowCtx), out decimal d))
                {
                    sum += d;
                    if (d < min) min = d;
                    if (d > max) max = d;
                    numCount++;
                }
            }

            if (numCount == 0) return kind == CrossTabAggregate.Sum ? 0m : null;
            return kind switch
            {
                CrossTabAggregate.Sum => sum,
                CrossTabAggregate.Avg => sum / numCount,
                CrossTabAggregate.Min => min,
                CrossTabAggregate.Max => max,
                _ => null,
            };
        }
    }
}
