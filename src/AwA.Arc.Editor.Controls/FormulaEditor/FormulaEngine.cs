using System.Globalization;
using System.Text;

namespace AwA.Arc;

/// <summary>Token kinds emitted by <see cref="FormulaLexer"/>.</summary>
public enum FormulaTokenKind
{
    Number,
    String,
    Boolean,
    Identifier,
    FunctionName,
    Operator,
    Paren,
    Comma,
    Whitespace,
    Error,
}

/// <summary>Single lexical token with UTF-16 span inside a formula string.</summary>
public readonly record struct FormulaToken(FormulaTokenKind Kind, int Start, int Length, string Text)
{
    public int End => Start + Length;
}

/// <summary>Diagnostic emitted by formula lexing, parsing, type-checking, or evaluation.</summary>
public sealed record FormulaDiagnostic(
    int Start,
    int Length,
    string Message,
    CodeEditorDiagnosticSeverity Severity = CodeEditorDiagnosticSeverity.Error,
    string? Code = null);

/// <summary>Matched parenthesis pair spanning zero-based character indices.</summary>
public readonly record struct FormulaBracketPair(int OpenIndex, int CloseIndex);

/// <summary>Active function call context at a given cursor offset (used for signature help).</summary>
public readonly record struct FormulaActiveCall(
    string FunctionName,
    int ActiveParameter,
    int OpenParenOffset);

/// <summary>Result of parsing, type-checking, and optionally evaluating a formula expression.</summary>
public sealed record FormulaEvaluationResult(
    bool Success,
    FormulaValue Value,
    FormulaValueKind InferredType,
    IReadOnlyList<FormulaDiagnostic> Diagnostics,
    IReadOnlyList<FormulaToken> Tokens);

/// <summary>Base class for immutable formula AST nodes.</summary>
public abstract record FormulaExpr(int Start, int Length);

public sealed record FormulaLiteralExpr(int Start, int Length, FormulaValue Value) : FormulaExpr(Start, Length);
public sealed record FormulaIdentifierExpr(int Start, int Length, string Name) : FormulaExpr(Start, Length);
public sealed record FormulaUnaryExpr(int Start, int Length, string Operator, FormulaExpr Operand) : FormulaExpr(Start, Length);
public sealed record FormulaBinaryExpr(int Start, int Length, string Operator, FormulaExpr Left, FormulaExpr Right) : FormulaExpr(Start, Length);
public sealed record FormulaCallExpr(int Start, int Length, string Name, IReadOnlyList<FormulaExpr> Arguments, int OpenParenIndex, int CloseParenIndex) : FormulaExpr(Start, Length);
public sealed record FormulaErrorExpr(int Start, int Length, string Message) : FormulaExpr(Start, Length);

/// <summary>
/// Pure-C#, reflection-free formula lexer, parser, bracket matcher, type-checker, and safe bounded evaluator.
/// </summary>
public static class FormulaEngine
{
    public const int DefaultMaxDepth = 64;
    public const int DefaultMaxNodes = 1024;
    public const int DefaultMaxSteps = 10_000;

    /// <summary>Tokenizes <paramref name="formula"/> into spans suitable for syntax highlighting and analysis.</summary>
    public static IReadOnlyList<FormulaToken> Tokenize(string? formula)
    {
        if (string.IsNullOrEmpty(formula))
        {
            return Array.Empty<FormulaToken>();
        }

        var tokens = new List<FormulaToken>(Math.Max(4, formula.Length / 3));
        int i = 0;
        int len = formula.Length;

        while (i < len)
        {
            char c = formula[i];

            if (char.IsWhiteSpace(c))
            {
                int start = i;
                while (i < len && char.IsWhiteSpace(formula[i])) i++;
                tokens.Add(new FormulaToken(FormulaTokenKind.Whitespace, start, i - start, formula.Substring(start, i - start)));
                continue;
            }

            if (c == '(' || c == ')')
            {
                tokens.Add(new FormulaToken(FormulaTokenKind.Paren, i, 1, c == '(' ? "(" : ")"));
                i++;
                continue;
            }

            if (c == ',')
            {
                tokens.Add(new FormulaToken(FormulaTokenKind.Comma, i, 1, ","));
                i++;
                continue;
            }

            if (c == '"' || c == '\'')
            {
                char quote = c;
                int start = i++;
                bool closed = false;
                while (i < len)
                {
                    char sc = formula[i];
                    if (sc == '\\' && i + 1 < len)
                    {
                        i += 2;
                        continue;
                    }
                    if (sc == quote)
                    {
                        if (i + 1 < len && formula[i + 1] == quote)
                        {
                            i += 2; // Excel escaped double quote ""
                            continue;
                        }
                        i++;
                        closed = true;
                        break;
                    }
                    i++;
                }
                string text = formula.Substring(start, i - start);
                tokens.Add(new FormulaToken(closed ? FormulaTokenKind.String : FormulaTokenKind.Error, start, i - start, text));
                continue;
            }

            if (char.IsDigit(c) || (c == '.' && i + 1 < len && char.IsDigit(formula[i + 1])))
            {
                int start = i;
                while (i < len && char.IsDigit(formula[i])) i++;
                if (i < len && formula[i] == '.' && i + 1 < len && char.IsDigit(formula[i + 1]))
                {
                    i++;
                    while (i < len && char.IsDigit(formula[i])) i++;
                }
                if (i < len && (formula[i] == 'e' || formula[i] == 'E'))
                {
                    int expSave = i++;
                    if (i < len && (formula[i] == '+' || formula[i] == '-')) i++;
                    if (i < len && char.IsDigit(formula[i]))
                    {
                        while (i < len && char.IsDigit(formula[i])) i++;
                    }
                    else
                    {
                        i = expSave;
                    }
                }
                tokens.Add(new FormulaToken(FormulaTokenKind.Number, start, i - start, formula.Substring(start, i - start)));
                continue;
            }

            if (IsIdentStart(c))
            {
                int start = i++;
                while (i < len && IsIdentPart(formula[i])) i++;
                string ident = formula.Substring(start, i - start);

                // Peek past whitespace for '(' to distinguish function names from variables
                int peek = i;
                while (peek < len && char.IsWhiteSpace(formula[peek])) peek++;
                if (peek < len && formula[peek] == '(')
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.FunctionName, start, i - start, ident));
                }
                else if (string.Equals(ident, "TRUE", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ident, "FALSE", StringComparison.OrdinalIgnoreCase))
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Boolean, start, i - start, ident));
                }
                else if (string.Equals(ident, "AND", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ident, "OR", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ident, "NOT", StringComparison.OrdinalIgnoreCase))
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Operator, start, i - start, ident));
                }
                else
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Identifier, start, i - start, ident));
                }
                continue;
            }

            // Two-character operators
            if (i + 1 < len)
            {
                char n = formula[i + 1];
                if ((c == '<' && (n == '=' || n == '>'))
                    || (c == '>' && n == '=')
                    || (c == '=' && n == '=')
                    || (c == '!' && n == '=')
                    || (c == '&' && n == '&')
                    || (c == '|' && n == '|'))
                {
                    tokens.Add(new FormulaToken(FormulaTokenKind.Operator, i, 2, formula.Substring(i, 2)));
                    i += 2;
                    continue;
                }
            }

            if (c is '+' or '-' or '*' or '/' or '%' or '^' or '&' or '=' or '<' or '>' or '!')
            {
                tokens.Add(new FormulaToken(FormulaTokenKind.Operator, i, 1, c.ToString()));
                i++;
                continue;
            }

            tokens.Add(new FormulaToken(FormulaTokenKind.Error, i, 1, c.ToString()));
            i++;
        }

        return tokens;
    }

    /// <summary>
    /// Parses, type-checks, and evaluates <paramref name="formula"/> using optional <paramref name="variables"/> metadata
    /// and <paramref name="sampleValues"/> context dictionary with strict depth/node/step bounds.
    /// </summary>
    public static FormulaEvaluationResult Evaluate(
        string? formula,
        IReadOnlyDictionary<string, FormulaValue>? sampleValues = null,
        IReadOnlyList<FormulaVariable>? variables = null,
        bool allowUnknownVariables = false,
        int maxDepth = DefaultMaxDepth,
        int maxNodes = DefaultMaxNodes,
        int maxSteps = DefaultMaxSteps)
    {
        var tokens = Tokenize(formula);
        if (string.IsNullOrWhiteSpace(formula))
        {
            return new FormulaEvaluationResult(true, FormulaValue.Empty, FormulaValueKind.Empty, Array.Empty<FormulaDiagnostic>(), tokens);
        }

        var diagnostics = new List<FormulaDiagnostic>();
        var parser = new Parser(tokens, formula, diagnostics, Math.Clamp(maxDepth, 4, 256), Math.Clamp(maxNodes, 16, 16_384));
        var ast = parser.ParseRoot();

        var varTypeMap = BuildVariableTypeMap(variables, sampleValues);
        bool enforceVariables = !allowUnknownVariables && varTypeMap.Count > 0;
        var inferredType = TypeCheck(ast, varTypeMap, enforceVariables, diagnostics, inLazyBranch: false);

        bool hasErrors = false;
        for (int i = 0; i < diagnostics.Count; i++)
        {
            if (diagnostics[i].Severity == CodeEditorDiagnosticSeverity.Error)
            {
                hasErrors = true;
                break;
            }
        }

        if (hasErrors)
        {
            string firstMsg = "Formula has errors.";
            for (int i = 0; i < diagnostics.Count; i++)
            {
                if (diagnostics[i].Severity == CodeEditorDiagnosticSeverity.Error)
                {
                    firstMsg = diagnostics[i].Message;
                    break;
                }
            }
            return new FormulaEvaluationResult(false, FormulaValue.FromError(firstMsg), inferredType, diagnostics, tokens);
        }

        var evaluator = new Evaluator(sampleValues, Math.Clamp(maxDepth, 4, 256), Math.Clamp(maxSteps, 10, 1_000_000));
        var value = evaluator.Eval(ast, 0);
        if (value.IsError)
        {
            diagnostics.Add(new FormulaDiagnostic(ast.Start, Math.Max(1, ast.Length), value.TextValue, CodeEditorDiagnosticSeverity.Error, "EVAL"));
            return new FormulaEvaluationResult(false, value, FormulaValueKind.Error, diagnostics, tokens);
        }

        return new FormulaEvaluationResult(true, value, value.Kind, diagnostics, tokens);
    }

    /// <summary>Finds the matching parenthesis pair touching <paramref name="caretOffset"/>, if any.</summary>
    public static FormulaBracketPair? FindMatchingBracket(string? formula, int caretOffset)
    {
        if (string.IsNullOrEmpty(formula))
        {
            return null;
        }

        var tokens = Tokenize(formula);
        var pairs = new List<FormulaBracketPair>();
        var stack = new Stack<int>();

        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (t.Kind != FormulaTokenKind.Paren) continue;
            if (t.Text == "(")
            {
                stack.Push(t.Start);
            }
            else if (stack.Count > 0)
            {
                pairs.Add(new FormulaBracketPair(stack.Pop(), t.Start));
            }
        }

        int pos = Math.Clamp(caretOffset, 0, formula.Length);
        for (int i = 0; i < pairs.Count; i++)
        {
            var p = pairs[i];
            if (pos == p.OpenIndex || pos == p.OpenIndex + 1 || pos == p.CloseIndex || pos == p.CloseIndex + 1)
            {
                return p;
            }
        }
        return null;
    }

    /// <summary>Returns the enclosing function call and active 0-based parameter index at <paramref name="caretOffset"/>.</summary>
    public static FormulaActiveCall? GetActiveCall(string? formula, int caretOffset)
    {
        if (string.IsNullOrEmpty(formula))
        {
            return null;
        }

        var tokens = Tokenize(formula);
        int limit = Math.Clamp(caretOffset, 0, formula.Length);
        var stack = new Stack<(string? Name, int OpenPos, int Commas)>();

        for (int i = 0; i < tokens.Count; i++)
        {
            var t = tokens[i];
            if (t.Start >= limit) break;
            if (t.Kind == FormulaTokenKind.Whitespace) continue;

            if (t.Kind == FormulaTokenKind.Paren && t.Text == "(")
            {
                string? fnName = null;
                for (int prev = i - 1; prev >= 0; prev--)
                {
                    if (tokens[prev].Kind == FormulaTokenKind.Whitespace) continue;
                    if (tokens[prev].Kind == FormulaTokenKind.FunctionName)
                    {
                        fnName = tokens[prev].Text.ToUpperInvariant();
                    }
                    break;
                }
                stack.Push((fnName, t.Start, 0));
            }
            else if (t.Kind == FormulaTokenKind.Paren && t.Text == ")")
            {
                if (stack.Count > 0) stack.Pop();
            }
            else if (t.Kind == FormulaTokenKind.Comma && stack.Count > 0)
            {
                var top = stack.Pop();
                stack.Push((top.Name, top.OpenPos, top.Commas + 1));
            }
        }

        while (stack.Count > 0)
        {
            var frame = stack.Pop();
            if (!string.IsNullOrEmpty(frame.Name))
            {
                return new FormulaActiveCall(frame.Name, frame.Commas, frame.OpenPos);
            }
        }
        return null;
    }

    private static bool IsIdentStart(char c) => char.IsLetter(c) || c == '_' || c == '$';
    private static bool IsIdentPart(char c) => char.IsLetterOrDigit(c) || c == '_' || c == '$' || c == '.';

    private static Dictionary<string, FormulaValueKind> BuildVariableTypeMap(
        IReadOnlyList<FormulaVariable>? variables,
        IReadOnlyDictionary<string, FormulaValue>? sampleValues)
    {
        var map = new Dictionary<string, FormulaValueKind>(StringComparer.OrdinalIgnoreCase);
        if (variables is not null)
        {
            for (int i = 0; i < variables.Count; i++)
            {
                var v = variables[i];
                if (!string.IsNullOrWhiteSpace(v.Name))
                {
                    map[v.Name] = v.Type;
                }
            }
        }
        if (sampleValues is not null)
        {
            foreach (var kv in sampleValues)
            {
                if (!map.ContainsKey(kv.Key))
                {
                    map[kv.Key] = kv.Value.Kind;
                }
            }
        }
        return map;
    }

    private static FormulaValueKind TypeCheck(
        FormulaExpr expr,
        Dictionary<string, FormulaValueKind> variables,
        bool enforceVariables,
        List<FormulaDiagnostic> diagnostics,
        bool inLazyBranch)
    {
        switch (expr)
        {
            case FormulaLiteralExpr lit:
                return lit.Value.Kind;

            case FormulaIdentifierExpr id:
                if (variables.TryGetValue(id.Name, out var knownType))
                {
                    return knownType;
                }
                if (enforceVariables)
                {
                    diagnostics.Add(new FormulaDiagnostic(id.Start, id.Length, $"Unknown variable '{id.Name}'.", CodeEditorDiagnosticSeverity.Error, "VAR001"));
                    return FormulaValueKind.Error;
                }
                return FormulaValueKind.Empty;

            case FormulaUnaryExpr un:
            {
                var opType = TypeCheck(un.Operand, variables, enforceVariables, diagnostics, inLazyBranch);
                if (un.Operator is "NOT" or "!")
                {
                    return FormulaValueKind.Boolean;
                }
                if (opType == FormulaValueKind.String)
                {
                    diagnostics.Add(new FormulaDiagnostic(un.Start, un.Length, $"Unary '{un.Operator}' expects a numeric value.", CodeEditorDiagnosticSeverity.Warning, "TYP001"));
                }
                return FormulaValueKind.Number;
            }

            case FormulaBinaryExpr bin:
            {
                bool rightLazy = inLazyBranch || bin.Operator is "AND" or "OR" or "&&" or "||";
                var lt = TypeCheck(bin.Left, variables, enforceVariables, diagnostics, inLazyBranch);
                var rt = TypeCheck(bin.Right, variables, enforceVariables, diagnostics, rightLazy);

                if (!inLazyBranch && bin.Operator is "/" or "%" && bin.Right is FormulaLiteralExpr rLit && rLit.Value.Kind == FormulaValueKind.Number && rLit.Value.NumberValue == 0.0)
                {
                    diagnostics.Add(new FormulaDiagnostic(bin.Right.Start, Math.Max(1, bin.Right.Length), "Division by zero.", CodeEditorDiagnosticSeverity.Error, "DIV001"));
                }

                if (bin.Operator == "&") return FormulaValueKind.String;
                if (bin.Operator is "=" or "==" or "!=" or "<>" or "<" or "<=" or ">" or ">=" or "AND" or "OR" or "&&" or "||")
                {
                    return FormulaValueKind.Boolean;
                }
                if (bin.Operator is "+" or "-" or "*" or "/" or "%" or "^")
                {
                    if (lt == FormulaValueKind.String && rt == FormulaValueKind.Number && bin.Operator != "+")
                    {
                        diagnostics.Add(new FormulaDiagnostic(bin.Left.Start, bin.Left.Length, $"Operator '{bin.Operator}' expects numeric operands.", CodeEditorDiagnosticSeverity.Warning, "TYP002"));
                    }
                    if (rt == FormulaValueKind.String && lt == FormulaValueKind.Number && bin.Operator != "+")
                    {
                        diagnostics.Add(new FormulaDiagnostic(bin.Right.Start, bin.Right.Length, $"Operator '{bin.Operator}' expects numeric operands.", CodeEditorDiagnosticSeverity.Warning, "TYP002"));
                    }
                    return FormulaValueKind.Number;
                }
                return FormulaValueKind.Empty;
            }

            case FormulaCallExpr call:
            {
                string upper = call.Name.ToUpperInvariant();
                if (!FormulaFunctions.TryGet(upper, out var info))
                {
                    diagnostics.Add(new FormulaDiagnostic(call.Start, call.Name.Length, $"Unknown function '{call.Name}'.", CodeEditorDiagnosticSeverity.Error, "FN001"));
                    for (int i = 0; i < call.Arguments.Count; i++)
                    {
                        TypeCheck(call.Arguments[i], variables, enforceVariables, diagnostics, inLazyBranch);
                    }
                    return FormulaValueKind.Error;
                }

                if (call.Arguments.Count < info.MinArgs)
                {
                    diagnostics.Add(new FormulaDiagnostic(
                        call.Start,
                        Math.Max(1, call.Length),
                        $"Function '{info.Name}' expects at least {info.MinArgs} argument(s), got {call.Arguments.Count}.",
                        CodeEditorDiagnosticSeverity.Error,
                        "ARG001"));
                }
                else if (call.Arguments.Count > info.MaxArgs)
                {
                    diagnostics.Add(new FormulaDiagnostic(
                        call.Start,
                        Math.Max(1, call.Length),
                        $"Function '{info.Name}' accepts at most {info.MaxArgs} argument(s), got {call.Arguments.Count}.",
                        CodeEditorDiagnosticSeverity.Error,
                        "ARG002"));
                }

                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    bool argLazy = inLazyBranch
                        || (upper == "IF" && i >= 1)
                        || upper == "IFERROR"
                        || (upper is "AND" or "OR" or "COALESCE" && i >= 1);
                    var argType = TypeCheck(call.Arguments[i], variables, enforceVariables, diagnostics, argLazy);
                    if (i < info.Parameters.Count && !info.Parameters[i].IsVariadic)
                    {
                        var expected = info.Parameters[i].Type;
                        if (expected == FormulaValueKind.Number && argType == FormulaValueKind.String)
                        {
                            diagnostics.Add(new FormulaDiagnostic(
                                call.Arguments[i].Start,
                                Math.Max(1, call.Arguments[i].Length),
                                $"Parameter '{info.Parameters[i].Name}' of '{info.Name}' expects a Number.",
                                CodeEditorDiagnosticSeverity.Warning,
                                "TYP003"));
                        }
                    }
                }

                return info.ReturnType;
            }

            case FormulaErrorExpr:
                return FormulaValueKind.Error;

            default:
                return FormulaValueKind.Empty;
        }
    }

    private sealed class Parser
    {
        private readonly List<FormulaToken> _tokens;
        private readonly string _source;
        private readonly List<FormulaDiagnostic> _diagnostics;
        private readonly int _maxDepth;
        private readonly int _maxNodes;
        private int _pos;
        private int _nodes;

        public Parser(IReadOnlyList<FormulaToken> tokens, string source, List<FormulaDiagnostic> diagnostics, int maxDepth, int maxNodes)
        {
            _source = source;
            _diagnostics = diagnostics;
            _maxDepth = maxDepth;
            _maxNodes = maxNodes;
            _tokens = new List<FormulaToken>(tokens.Count);

            for (int i = 0; i < tokens.Count; i++)
            {
                var t = tokens[i];
                if (t.Kind == FormulaTokenKind.Whitespace) continue;
                if (t.Kind == FormulaTokenKind.Error)
                {
                    string msg = t.Text.StartsWith('"') || t.Text.StartsWith('\'')
                        ? "Unterminated string literal."
                        : $"Unexpected character '{t.Text}'.";
                    _diagnostics.Add(new FormulaDiagnostic(t.Start, Math.Max(1, t.Length), msg, CodeEditorDiagnosticSeverity.Error, "LEX001"));
                    continue;
                }
                _tokens.Add(t);
            }
        }

        private FormulaToken? Current => _pos < _tokens.Count ? _tokens[_pos] : null;
        private FormulaToken Advance() => _tokens[_pos++];

        private bool GuardBudget(int start, int depth)
        {
            if (depth > _maxDepth)
            {
                _diagnostics.Add(new FormulaDiagnostic(start, 1, $"Formula nesting exceeds maximum depth ({_maxDepth}).", CodeEditorDiagnosticSeverity.Error, "LIM001"));
                return false;
            }
            if (++_nodes > _maxNodes)
            {
                _diagnostics.Add(new FormulaDiagnostic(start, 1, $"Formula exceeds maximum AST node limit ({_maxNodes}).", CodeEditorDiagnosticSeverity.Error, "LIM002"));
                return false;
            }
            return true;
        }

        public FormulaExpr ParseRoot()
        {
            // Optional leading Excel '=' prefix
            if (Current is { Kind: FormulaTokenKind.Operator, Text: "=" })
            {
                Advance();
            }

            if (Current is null)
            {
                _diagnostics.Add(new FormulaDiagnostic(0, Math.Max(1, _source.Length), "Expected an expression after '='.", CodeEditorDiagnosticSeverity.Error, "SYN001"));
                return new FormulaErrorExpr(0, Math.Max(1, _source.Length), "Expected expression.");
            }

            var expr = ParseLogicalOr(0);
            if (Current is { } extra)
            {
                _diagnostics.Add(new FormulaDiagnostic(extra.Start, Math.Max(1, _source.Length - extra.Start), $"Unexpected token '{extra.Text}'.", CodeEditorDiagnosticSeverity.Error, "SYN002"));
            }
            return expr;
        }

        private FormulaExpr ParseLogicalOr(int depth)
        {
            var left = ParseLogicalAnd(depth);
            while (Current is { Kind: FormulaTokenKind.Operator } t
                && (string.Equals(t.Text, "OR", StringComparison.OrdinalIgnoreCase) || t.Text == "||"))
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParseLogicalAnd(depth + 1);
                left = new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, "OR", left, right);
            }
            return left;
        }

        private FormulaExpr ParseLogicalAnd(int depth)
        {
            var left = ParseComparison(depth);
            while (Current is { Kind: FormulaTokenKind.Operator } t
                && (string.Equals(t.Text, "AND", StringComparison.OrdinalIgnoreCase) || t.Text == "&&"))
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParseComparison(depth + 1);
                left = new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, "AND", left, right);
            }
            return left;
        }

        private FormulaExpr ParseComparison(int depth)
        {
            var left = ParseConcat(depth);
            while (Current is { Kind: FormulaTokenKind.Operator } t
                && t.Text is "=" or "==" or "!=" or "<>" or "<" or "<=" or ">" or ">=")
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParseConcat(depth + 1);
                left = new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, t.Text, left, right);
            }
            return left;
        }

        private FormulaExpr ParseConcat(int depth)
        {
            var left = ParseAdditive(depth);
            while (Current is { Kind: FormulaTokenKind.Operator, Text: "&" } t)
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParseAdditive(depth + 1);
                left = new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, "&", left, right);
            }
            return left;
        }

        private FormulaExpr ParseAdditive(int depth)
        {
            var left = ParseMultiplicative(depth);
            while (Current is { Kind: FormulaTokenKind.Operator } t && t.Text is "+" or "-")
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParseMultiplicative(depth + 1);
                left = new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, t.Text, left, right);
            }
            return left;
        }

        private FormulaExpr ParseMultiplicative(int depth)
        {
            var left = ParsePower(depth);
            while (Current is { Kind: FormulaTokenKind.Operator } t && t.Text is "*" or "/" or "%")
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParsePower(depth + 1);
                left = new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, t.Text, left, right);
            }
            return left;
        }

        private FormulaExpr ParsePower(int depth)
        {
            var left = ParseUnary(depth);
            if (Current is { Kind: FormulaTokenKind.Operator, Text: "^" } t)
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var right = ParsePower(depth + 1);
                return new FormulaBinaryExpr(left.Start, right.Start + right.Length - left.Start, "^", left, right);
            }
            return left;
        }

        private FormulaExpr ParseUnary(int depth)
        {
            if (Current is { Kind: FormulaTokenKind.Operator } t
                && (t.Text is "+" or "-" or "!" || string.Equals(t.Text, "NOT", StringComparison.OrdinalIgnoreCase)))
            {
                Advance();
                if (!GuardBudget(t.Start, depth)) return new FormulaErrorExpr(t.Start, t.Length, "Limit exceeded.");
                var operand = ParseUnary(depth + 1);
                string op = string.Equals(t.Text, "NOT", StringComparison.OrdinalIgnoreCase) ? "NOT" : t.Text;
                return new FormulaUnaryExpr(t.Start, operand.Start + operand.Length - t.Start, op, operand);
            }
            return ParsePrimary(depth);
        }

        private FormulaExpr ParsePrimary(int depth)
        {
            if (Current is not { } tok)
            {
                int pos = _source.Length;
                _diagnostics.Add(new FormulaDiagnostic(Math.Max(0, pos - 1), 1, "Unexpected end of formula.", CodeEditorDiagnosticSeverity.Error, "SYN003"));
                return new FormulaErrorExpr(pos, 1, "Unexpected end.");
            }

            if (!GuardBudget(tok.Start, depth))
            {
                return new FormulaErrorExpr(tok.Start, tok.Length, "Limit exceeded.");
            }

            switch (tok.Kind)
            {
                case FormulaTokenKind.Number:
                    Advance();
                    if (!double.TryParse(tok.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double num) || !double.IsFinite(num))
                    {
                        _diagnostics.Add(new FormulaDiagnostic(tok.Start, tok.Length, $"Invalid numeric literal '{tok.Text}'.", CodeEditorDiagnosticSeverity.Error, "NUM001"));
                        return new FormulaErrorExpr(tok.Start, tok.Length, "Invalid number.");
                    }
                    return new FormulaLiteralExpr(tok.Start, tok.Length, FormulaValue.FromNumber(num));

                case FormulaTokenKind.String:
                    Advance();
                    return new FormulaLiteralExpr(tok.Start, tok.Length, FormulaValue.FromString(UnescapeString(tok.Text)));

                case FormulaTokenKind.Boolean:
                    Advance();
                    return new FormulaLiteralExpr(tok.Start, tok.Length, FormulaValue.FromBool(string.Equals(tok.Text, "TRUE", StringComparison.OrdinalIgnoreCase)));

                case FormulaTokenKind.Identifier:
                    Advance();
                    return new FormulaIdentifierExpr(tok.Start, tok.Length, tok.Text);

                case FormulaTokenKind.FunctionName:
                {
                    Advance();
                    int openIdx = -1;
                    if (Current is { Kind: FormulaTokenKind.Paren, Text: "(" } openParen)
                    {
                        openIdx = openParen.Start;
                        Advance();
                    }
                    var args = new List<FormulaExpr>();
                    if (Current is not { Kind: FormulaTokenKind.Paren, Text: ")" })
                    {
                        while (true)
                        {
                            args.Add(ParseLogicalOr(depth + 1));
                            if (Current is { Kind: FormulaTokenKind.Comma })
                            {
                                Advance();
                                continue;
                            }
                            break;
                        }
                    }

                    int endPos;
                    int closeIdx = -1;
                    if (Current is { Kind: FormulaTokenKind.Paren, Text: ")" } closeParen)
                    {
                        closeIdx = closeParen.Start;
                        endPos = closeParen.End;
                        Advance();
                    }
                    else
                    {
                        endPos = _source.Length;
                        _diagnostics.Add(new FormulaDiagnostic(
                            openIdx >= 0 ? openIdx : tok.Start,
                            1,
                            $"Missing closing ')' for function '{tok.Text}'.",
                            CodeEditorDiagnosticSeverity.Error,
                            "SYN004"));
                    }

                    return new FormulaCallExpr(tok.Start, Math.Max(tok.Length, endPos - tok.Start), tok.Text, args, openIdx, closeIdx);
                }

                case FormulaTokenKind.Paren when tok.Text == "(":
                {
                    Advance();
                    var inner = ParseLogicalOr(depth + 1);
                    if (Current is { Kind: FormulaTokenKind.Paren, Text: ")" })
                    {
                        Advance();
                        return inner;
                    }
                    _diagnostics.Add(new FormulaDiagnostic(tok.Start, 1, "Unmatched '('.", CodeEditorDiagnosticSeverity.Error, "SYN005"));
                    return inner;
                }

                default:
                    Advance();
                    _diagnostics.Add(new FormulaDiagnostic(tok.Start, Math.Max(1, tok.Length), $"Unexpected token '{tok.Text}'.", CodeEditorDiagnosticSeverity.Error, "SYN006"));
                    return new FormulaErrorExpr(tok.Start, Math.Max(1, tok.Length), "Unexpected token.");
            }
        }

        private static string UnescapeString(string raw)
        {
            if (raw.Length < 2) return string.Empty;
            char quote = raw[0];
            var sb = new StringBuilder(raw.Length - 2);
            for (int i = 1; i < raw.Length - 1; i++)
            {
                char c = raw[i];
                if (c == quote && i + 1 < raw.Length - 1 && raw[i + 1] == quote)
                {
                    sb.Append(quote);
                    i++;
                }
                else if (c == '\\' && i + 1 < raw.Length - 1)
                {
                    char next = raw[++i];
                    sb.Append(next switch
                    {
                        'n' => '\n',
                        'r' => '\r',
                        't' => '\t',
                        '\\' => '\\',
                        '"' => '"',
                        '\'' => '\'',
                        _ => next,
                    });
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
    }

    private sealed class Evaluator
    {
        private readonly IReadOnlyDictionary<string, FormulaValue>? _values;
        private readonly int _maxDepth;
        private readonly int _maxSteps;
        private int _steps;

        public Evaluator(IReadOnlyDictionary<string, FormulaValue>? values, int maxDepth, int maxSteps)
        {
            _values = values;
            _maxDepth = maxDepth;
            _maxSteps = maxSteps;
        }

        public FormulaValue Eval(FormulaExpr expr, int depth)
        {
            if (depth > _maxDepth)
            {
                return FormulaValue.FromError($"Evaluation depth limit ({_maxDepth}) exceeded.");
            }
            if (++_steps > _maxSteps)
            {
                return FormulaValue.FromError($"Evaluation step limit ({_maxSteps}) exceeded.");
            }

            switch (expr)
            {
                case FormulaLiteralExpr lit:
                    return lit.Value;

                case FormulaIdentifierExpr id:
                    if (_values is not null && TryGetVariableValue(_values, id.Name, out var val))
                    {
                        return val;
                    }
                    return FormulaValue.Empty;

                case FormulaUnaryExpr un:
                {
                    var operand = Eval(un.Operand, depth + 1);
                    if (operand.IsError) return operand;
                    if (un.Operator is "NOT" or "!")
                    {
                        return operand.TryGetBool(out bool b)
                            ? FormulaValue.FromBool(!b)
                            : FormulaValue.FromError("Logical NOT expects a boolean operand.");
                    }
                    if (!operand.TryGetNumber(out double n))
                    {
                        return FormulaValue.FromError($"Unary '{un.Operator}' expects a numeric operand.");
                    }
                    return un.Operator == "-" ? FormulaValue.FromNumber(-n) : FormulaValue.FromNumber(n);
                }

                case FormulaBinaryExpr bin:
                    return EvalBinary(bin, depth + 1);

                case FormulaCallExpr call:
                    return EvalCall(call, depth + 1);

                case FormulaErrorExpr err:
                    return FormulaValue.FromError(err.Message);

                default:
                    return FormulaValue.Empty;
            }
        }

        private FormulaValue EvalBinary(FormulaBinaryExpr bin, int depth)
        {
            // Short-circuit logical operators
            if (bin.Operator == "AND")
            {
                var l = Eval(bin.Left, depth);
                if (l.IsError) return l;
                if (!l.TryGetBool(out bool lb)) return FormulaValue.FromError("AND expects boolean operands.");
                if (!lb) return FormulaValue.FromBool(false);
                var r = Eval(bin.Right, depth);
                if (r.IsError) return r;
                return r.TryGetBool(out bool rb) ? FormulaValue.FromBool(rb) : FormulaValue.FromError("AND expects boolean operands.");
            }
            if (bin.Operator == "OR")
            {
                var l = Eval(bin.Left, depth);
                if (l.IsError) return l;
                if (!l.TryGetBool(out bool lb)) return FormulaValue.FromError("OR expects boolean operands.");
                if (lb) return FormulaValue.FromBool(true);
                var r = Eval(bin.Right, depth);
                if (r.IsError) return r;
                return r.TryGetBool(out bool rb) ? FormulaValue.FromBool(rb) : FormulaValue.FromError("OR expects boolean operands.");
            }

            var left = Eval(bin.Left, depth);
            if (left.IsError) return left;
            var right = Eval(bin.Right, depth);
            if (right.IsError) return right;

            switch (bin.Operator)
            {
                case "&":
                    return FormulaValue.FromString(left.AsString() + right.AsString());

                case "+":
                    if (left.TryGetNumber(out double la) && right.TryGetNumber(out double ra))
                        return FormulaValue.FromNumber(la + ra);
                    return FormulaValue.FromError("Operator '+' expects numeric operands.");

                case "-":
                    if (left.TryGetNumber(out double ls) && right.TryGetNumber(out double rs))
                        return FormulaValue.FromNumber(ls - rs);
                    return FormulaValue.FromError("Operator '-' expects numeric operands.");

                case "*":
                    if (left.TryGetNumber(out double lm) && right.TryGetNumber(out double rm))
                        return FormulaValue.FromNumber(lm * rm);
                    return FormulaValue.FromError("Operator '*' expects numeric operands.");

                case "/":
                    if (!left.TryGetNumber(out double ld) || !right.TryGetNumber(out double rd))
                        return FormulaValue.FromError("Operator '/' expects numeric operands.");
                    return rd == 0.0 ? FormulaValue.FromError("Division by zero.") : FormulaValue.FromNumber(ld / rd);

                case "%":
                    if (!left.TryGetNumber(out double lmod) || !right.TryGetNumber(out double rmod))
                        return FormulaValue.FromError("Operator '%' expects numeric operands.");
                    return rmod == 0.0 ? FormulaValue.FromError("Division by zero.") : FormulaValue.FromNumber(lmod % rmod);

                case "^":
                    if (!left.TryGetNumber(out double lp) || !right.TryGetNumber(out double rp))
                        return FormulaValue.FromError("Operator '^' expects numeric operands.");
                    return FormulaValue.FromNumber(Math.Pow(lp, rp));

                case "=":
                case "==":
                    return FormulaValue.FromBool(CompareValues(left, right) == 0);

                case "!=":
                case "<>":
                    return FormulaValue.FromBool(CompareValues(left, right) != 0);

                case "<":
                    return FormulaValue.FromBool(CompareValues(left, right) < 0);

                case "<=":
                    return FormulaValue.FromBool(CompareValues(left, right) <= 0);

                case ">":
                    return FormulaValue.FromBool(CompareValues(left, right) > 0);

                case ">=":
                    return FormulaValue.FromBool(CompareValues(left, right) >= 0);

                default:
                    return FormulaValue.FromError($"Unsupported operator '{bin.Operator}'.");
            }
        }

        private FormulaValue EvalCall(FormulaCallExpr call, int depth)
        {
            string upper = call.Name.ToUpperInvariant();

            // Short-circuit functions
            if (upper == "IF")
            {
                if (call.Arguments.Count < 2) return FormulaValue.FromError("IF requires at least 2 arguments.");
                var cond = Eval(call.Arguments[0], depth);
                if (cond.IsError) return cond;
                if (!cond.TryGetBool(out bool c)) return FormulaValue.FromError("IF condition must evaluate to a boolean.");
                if (c) return Eval(call.Arguments[1], depth);
                return call.Arguments.Count >= 3 ? Eval(call.Arguments[2], depth) : FormulaValue.FromBool(false);
            }
            if (upper == "AND")
            {
                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    var v = Eval(call.Arguments[i], depth);
                    if (v.IsError) return v;
                    if (!v.TryGetBool(out bool b)) return FormulaValue.FromError("AND expects boolean arguments.");
                    if (!b) return FormulaValue.FromBool(false);
                }
                return FormulaValue.FromBool(true);
            }
            if (upper == "OR")
            {
                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    var v = Eval(call.Arguments[i], depth);
                    if (v.IsError) return v;
                    if (!v.TryGetBool(out bool b)) return FormulaValue.FromError("OR expects boolean arguments.");
                    if (b) return FormulaValue.FromBool(true);
                }
                return FormulaValue.FromBool(false);
            }
            if (upper == "COALESCE")
            {
                for (int i = 0; i < call.Arguments.Count; i++)
                {
                    var v = Eval(call.Arguments[i], depth);
                    if (!v.IsError && !v.IsEmpty) return v;
                }
                return FormulaValue.Empty;
            }
            if (upper == "IFERROR")
            {
                if (call.Arguments.Count < 2) return FormulaValue.FromError("IFERROR requires 2 arguments.");
                var primary = Eval(call.Arguments[0], depth);
                return primary.IsError ? Eval(call.Arguments[1], depth) : primary;
            }

            var args = new FormulaValue[call.Arguments.Count];
            for (int i = 0; i < call.Arguments.Count; i++)
            {
                args[i] = Eval(call.Arguments[i], depth);
                if (args[i].IsError) return args[i];
            }
            return FormulaFunctions.EvaluateEager(upper, args);
        }

        private static int CompareValues(FormulaValue a, FormulaValue b)
        {
            if (a.Kind == FormulaValueKind.Empty && b.Kind == FormulaValueKind.Empty) return 0;
            if (a.Kind == FormulaValueKind.Boolean && b.Kind == FormulaValueKind.Boolean) return a.BoolValue.CompareTo(b.BoolValue);
            if ((a.Kind == FormulaValueKind.Number || b.Kind == FormulaValueKind.Number)
                && a.TryGetNumber(out double na) && b.TryGetNumber(out double nb))
            {
                return na.CompareTo(nb);
            }
            return string.Compare(a.AsString(), b.AsString(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetVariableValue(IReadOnlyDictionary<string, FormulaValue> dict, string name, out FormulaValue value)
        {
            if (dict.TryGetValue(name, out value))
            {
                return true;
            }
            foreach (var kv in dict)
            {
                if (string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = kv.Value;
                    return true;
                }
            }
            value = default;
            return false;
        }
    }
}
