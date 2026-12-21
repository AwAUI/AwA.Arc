using System.Globalization;
using System.Text;

namespace AwA.Arc;

/// <summary>Primitive value categories supported by the pure-C# <see cref="FormulaEngine"/>.</summary>
public enum FormulaValueKind
{
    Empty,
    Number,
    String,
    Boolean,
    Error,
}

/// <summary>Allocation-light discriminated value returned by <see cref="FormulaEngine"/> evaluation.</summary>
public readonly struct FormulaValue : IEquatable<FormulaValue>
{
    private readonly double _number;
    private readonly string? _text;
    private readonly bool _bool;

    public FormulaValueKind Kind { get; }

    private FormulaValue(FormulaValueKind kind, double number = 0.0, string? text = null, bool boolean = false)
    {
        Kind = kind;
        _number = number;
        _text = text;
        _bool = boolean;
    }

    public static FormulaValue Empty => new(FormulaValueKind.Empty);
    public static FormulaValue FromNumber(double value) => double.IsFinite(value)
        ? new(FormulaValueKind.Number, number: value)
        : FromError(double.IsNaN(value) ? "Result is NaN" : "Numeric overflow");
    public static FormulaValue FromString(string? value) => new(FormulaValueKind.String, text: value ?? string.Empty);
    public static FormulaValue FromBool(bool value) => new(FormulaValueKind.Boolean, boolean: value);
    public static FormulaValue FromError(string message) => new(FormulaValueKind.Error, text: string.IsNullOrEmpty(message) ? "Formula error" : message);

    public double NumberValue => Kind == FormulaValueKind.Number ? _number : 0.0;
    public string TextValue => Kind is FormulaValueKind.String or FormulaValueKind.Error ? (_text ?? string.Empty) : ToDisplayString();
    public bool BoolValue => Kind == FormulaValueKind.Boolean && _bool;
    public bool IsError => Kind == FormulaValueKind.Error;
    public bool IsEmpty => Kind == FormulaValueKind.Empty;

    public bool TryGetNumber(out double number)
    {
        switch (Kind)
        {
            case FormulaValueKind.Number:
                number = _number;
                return true;
            case FormulaValueKind.Boolean:
                number = _bool ? 1.0 : 0.0;
                return true;
            case FormulaValueKind.Empty:
                number = 0.0;
                return true;
            case FormulaValueKind.String when double.TryParse(_text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && double.IsFinite(parsed):
                number = parsed;
                return true;
            default:
                number = 0.0;
                return false;
        }
    }

    public bool TryGetBool(out bool boolean)
    {
        switch (Kind)
        {
            case FormulaValueKind.Boolean:
                boolean = _bool;
                return true;
            case FormulaValueKind.Number:
                boolean = _number != 0.0;
                return true;
            case FormulaValueKind.Empty:
                boolean = false;
                return true;
            case FormulaValueKind.String:
                if (bool.TryParse(_text, out bool parsed))
                {
                    boolean = parsed;
                    return true;
                }
                boolean = !string.IsNullOrEmpty(_text);
                return true;
            default:
                boolean = false;
                return false;
        }
    }

    public string AsString() => Kind switch
    {
        FormulaValueKind.Empty => string.Empty,
        FormulaValueKind.Number => _number.ToString("G15", CultureInfo.InvariantCulture),
        FormulaValueKind.String => _text ?? string.Empty,
        FormulaValueKind.Boolean => _bool ? "TRUE" : "FALSE",
        FormulaValueKind.Error => "#ERROR: " + (_text ?? "Formula error"),
        _ => string.Empty,
    };

    public string ToDisplayString() => Kind switch
    {
        FormulaValueKind.Empty => "(empty)",
        FormulaValueKind.String => $"\"{_text ?? string.Empty}\"",
        _ => AsString(),
    };

    public bool Equals(FormulaValue other)
    {
        if (Kind != other.Kind) return false;
        return Kind switch
        {
            FormulaValueKind.Empty => true,
            FormulaValueKind.Number => _number.Equals(other._number),
            FormulaValueKind.Boolean => _bool == other._bool,
            FormulaValueKind.String or FormulaValueKind.Error => string.Equals(_text, other._text, StringComparison.Ordinal),
            _ => false,
        };
    }

    public override bool Equals(object? obj) => obj is FormulaValue other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Kind, _number, _text, _bool);
    public static bool operator ==(FormulaValue left, FormulaValue right) => left.Equals(right);
    public static bool operator !=(FormulaValue left, FormulaValue right) => !left.Equals(right);
    public override string ToString() => AsString();
}

/// <summary>Metadata describing a variable exposed in <see cref="FormulaEditor"/> autocomplete and picker.</summary>
public sealed record FormulaVariable(
    string Name,
    FormulaValueKind Type = FormulaValueKind.Number,
    string? Description = null,
    FormulaValue? SampleValue = null);

/// <summary>Parameter metadata for a built-in Excel-like function.</summary>
public sealed record FormulaParameterInfo(
    string Name,
    FormulaValueKind Type,
    string Description,
    bool IsOptional = false,
    bool IsVariadic = false);

/// <summary>Metadata describing a built-in Excel-like formula function.</summary>
public sealed record FormulaFunctionInfo(
    string Name,
    string Signature,
    string Summary,
    string Category,
    IReadOnlyList<FormulaParameterInfo> Parameters,
    int MinArgs,
    int MaxArgs,
    FormulaValueKind ReturnType);

/// <summary>Reflection-free registry and bounded evaluator for built-in Excel-like formula functions.</summary>
public static class FormulaFunctions
{
    private const int MaxVariadicArgs = 256;

    public static IReadOnlyList<FormulaFunctionInfo> All { get; } =
    [
        // Math & Aggregation
        new("SUM", "SUM(n1, [n2, ...])", "Adds all numeric arguments.", "Math",
            [new("n1", FormulaValueKind.Number, "First value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Number),
        new("AVG", "AVG(n1, [n2, ...])", "Returns the arithmetic mean of numeric arguments.", "Math",
            [new("n1", FormulaValueKind.Number, "First value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Number),
        new("AVERAGE", "AVERAGE(n1, [n2, ...])", "Returns the arithmetic mean of numeric arguments.", "Math",
            [new("n1", FormulaValueKind.Number, "First value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Number),
        new("MIN", "MIN(n1, [n2, ...])", "Returns the smallest numeric value.", "Math",
            [new("n1", FormulaValueKind.Number, "First value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Number),
        new("MAX", "MAX(n1, [n2, ...])", "Returns the largest numeric value.", "Math",
            [new("n1", FormulaValueKind.Number, "First value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Number),
        new("COUNT", "COUNT(v1, [v2, ...])", "Counts non-empty argument values.", "Math",
            [new("v1", FormulaValueKind.Empty, "First value.", IsVariadic: true)], 0, MaxVariadicArgs, FormulaValueKind.Number),
        new("ABS", "ABS(number)", "Returns the absolute value of a number.", "Math",
            [new("number", FormulaValueKind.Number, "Numeric value.")], 1, 1, FormulaValueKind.Number),
        new("ROUND", "ROUND(number, [digits])", "Rounds a number to the specified decimal places (default 0).", "Math",
            [new("number", FormulaValueKind.Number, "Value to round."), new("digits", FormulaValueKind.Number, "Decimal places (0–15).", IsOptional: true)], 1, 2, FormulaValueKind.Number),
        new("FLOOR", "FLOOR(number)", "Rounds a number down to the nearest integer.", "Math",
            [new("number", FormulaValueKind.Number, "Numeric value.")], 1, 1, FormulaValueKind.Number),
        new("CEIL", "CEIL(number)", "Rounds a number up to the nearest integer.", "Math",
            [new("number", FormulaValueKind.Number, "Numeric value.")], 1, 1, FormulaValueKind.Number),
        new("CEILING", "CEILING(number)", "Rounds a number up to the nearest integer.", "Math",
            [new("number", FormulaValueKind.Number, "Numeric value.")], 1, 1, FormulaValueKind.Number),
        new("SQRT", "SQRT(number)", "Returns the square root of a non-negative number.", "Math",
            [new("number", FormulaValueKind.Number, "Non-negative value.")], 1, 1, FormulaValueKind.Number),
        new("POW", "POW(base, exponent)", "Raises base to the given exponent.", "Math",
            [new("base", FormulaValueKind.Number, "Base value."), new("exponent", FormulaValueKind.Number, "Exponent value.")], 2, 2, FormulaValueKind.Number),
        new("MOD", "MOD(dividend, divisor)", "Returns the remainder after division.", "Math",
            [new("dividend", FormulaValueKind.Number, "Dividend."), new("divisor", FormulaValueKind.Number, "Non-zero divisor.")], 2, 2, FormulaValueKind.Number),

        // Logic
        new("IF", "IF(condition, value_if_true, value_if_false)", "Evaluates condition and returns one of two branches (short-circuiting).", "Logic",
            [new("condition", FormulaValueKind.Boolean, "Logical test."), new("value_if_true", FormulaValueKind.Empty, "Result when true."), new("value_if_false", FormulaValueKind.Empty, "Result when false.", IsOptional: true)], 2, 3, FormulaValueKind.Empty),
        new("AND", "AND(cond1, [cond2, ...])", "Returns TRUE if all conditions evaluate to TRUE (short-circuiting).", "Logic",
            [new("cond1", FormulaValueKind.Boolean, "Logical condition.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Boolean),
        new("OR", "OR(cond1, [cond2, ...])", "Returns TRUE if any condition evaluates to TRUE (short-circuiting).", "Logic",
            [new("cond1", FormulaValueKind.Boolean, "Logical condition.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Boolean),
        new("NOT", "NOT(condition)", "Negates a boolean value.", "Logic",
            [new("condition", FormulaValueKind.Boolean, "Logical value.")], 1, 1, FormulaValueKind.Boolean),
        new("COALESCE", "COALESCE(v1, [v2, ...])", "Returns the first non-empty, non-error value.", "Logic",
            [new("v1", FormulaValueKind.Empty, "Candidate value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.Empty),
        new("IFERROR", "IFERROR(value, fallback)", "Returns fallback if value evaluates to an error.", "Logic",
            [new("value", FormulaValueKind.Empty, "Primary expression."), new("fallback", FormulaValueKind.Empty, "Fallback expression.")], 2, 2, FormulaValueKind.Empty),

        // Text
        new("CONCAT", "CONCAT(s1, [s2, ...])", "Concatenates values into a single string.", "Text",
            [new("s1", FormulaValueKind.String, "Text value.", IsVariadic: true)], 1, MaxVariadicArgs, FormulaValueKind.String),
        new("LEN", "LEN(text)", "Returns the character length of text.", "Text",
            [new("text", FormulaValueKind.String, "Input text.")], 1, 1, FormulaValueKind.Number),
        new("UPPER", "UPPER(text)", "Converts text to uppercase.", "Text",
            [new("text", FormulaValueKind.String, "Input text.")], 1, 1, FormulaValueKind.String),
        new("LOWER", "LOWER(text)", "Converts text to lowercase.", "Text",
            [new("text", FormulaValueKind.String, "Input text.")], 1, 1, FormulaValueKind.String),
        new("TRIM", "TRIM(text)", "Removes leading and trailing whitespace.", "Text",
            [new("text", FormulaValueKind.String, "Input text.")], 1, 1, FormulaValueKind.String),
        new("LEFT", "LEFT(text, [count])", "Returns the leftmost characters of text (default 1).", "Text",
            [new("text", FormulaValueKind.String, "Input text."), new("count", FormulaValueKind.Number, "Number of characters.", IsOptional: true)], 1, 2, FormulaValueKind.String),
        new("RIGHT", "RIGHT(text, [count])", "Returns the rightmost characters of text (default 1).", "Text",
            [new("text", FormulaValueKind.String, "Input text."), new("count", FormulaValueKind.Number, "Number of characters.", IsOptional: true)], 1, 2, FormulaValueKind.String),
        new("MID", "MID(text, start, length)", "Returns a substring starting at 1-based position start.", "Text",
            [new("text", FormulaValueKind.String, "Input text."), new("start", FormulaValueKind.Number, "1-based start index."), new("length", FormulaValueKind.Number, "Number of characters.")], 3, 3, FormulaValueKind.String),
        new("CONTAINS", "CONTAINS(text, substring)", "Returns TRUE if text contains substring (case-insensitive).", "Text",
            [new("text", FormulaValueKind.String, "Haystack text."), new("substring", FormulaValueKind.String, "Needle text.")], 2, 2, FormulaValueKind.Boolean),
        new("STARTSWITH", "STARTSWITH(text, prefix)", "Returns TRUE if text starts with prefix (case-insensitive).", "Text",
            [new("text", FormulaValueKind.String, "Input text."), new("prefix", FormulaValueKind.String, "Prefix to match.")], 2, 2, FormulaValueKind.Boolean),
        new("ENDSWITH", "ENDSWITH(text, suffix)", "Returns TRUE if text ends with suffix (case-insensitive).", "Text",
            [new("text", FormulaValueKind.String, "Input text."), new("suffix", FormulaValueKind.String, "Suffix to match.")], 2, 2, FormulaValueKind.Boolean),
        new("REPLACE", "REPLACE(text, search, replacement)", "Replaces all occurrences of search in text.", "Text",
            [new("text", FormulaValueKind.String, "Input text."), new("search", FormulaValueKind.String, "Text to find."), new("replacement", FormulaValueKind.String, "Replacement text.")], 3, 3, FormulaValueKind.String),
    ];

    private static readonly Dictionary<string, FormulaFunctionInfo> s_byName = BuildLookup();

    private static Dictionary<string, FormulaFunctionInfo> BuildLookup()
    {
        var map = new Dictionary<string, FormulaFunctionInfo>(All.Count, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < All.Count; i++)
        {
            map[All[i].Name] = All[i];
        }
        return map;
    }

    public static bool TryGet(string name, out FormulaFunctionInfo info)
        => s_byName.TryGetValue(name, out info!);

    internal static FormulaValue EvaluateEager(string upperName, ReadOnlySpan<FormulaValue> args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].IsError)
            {
                return args[i];
            }
        }

        switch (upperName)
        {
            case "SUM":
            {
                double sum = 0.0;
                for (int i = 0; i < args.Length; i++)
                {
                    if (!args[i].TryGetNumber(out double n))
                        return FormulaValue.FromError($"SUM expects numeric arguments (got {args[i].Kind}).");
                    sum += n;
                }
                return FormulaValue.FromNumber(sum);
            }

            case "AVG":
            case "AVERAGE":
            {
                if (args.Length == 0) return FormulaValue.FromError($"{upperName} requires at least 1 argument.");
                double sum = 0.0;
                for (int i = 0; i < args.Length; i++)
                {
                    if (!args[i].TryGetNumber(out double n))
                        return FormulaValue.FromError($"{upperName} expects numeric arguments (got {args[i].Kind}).");
                    sum += n;
                }
                return FormulaValue.FromNumber(sum / args.Length);
            }

            case "MIN":
            {
                double min = double.PositiveInfinity;
                for (int i = 0; i < args.Length; i++)
                {
                    if (!args[i].TryGetNumber(out double n))
                        return FormulaValue.FromError($"MIN expects numeric arguments (got {args[i].Kind}).");
                    if (n < min) min = n;
                }
                return double.IsFinite(min) ? FormulaValue.FromNumber(min) : FormulaValue.Empty;
            }

            case "MAX":
            {
                double max = double.NegativeInfinity;
                for (int i = 0; i < args.Length; i++)
                {
                    if (!args[i].TryGetNumber(out double n))
                        return FormulaValue.FromError($"MAX expects numeric arguments (got {args[i].Kind}).");
                    if (n > max) max = n;
                }
                return double.IsFinite(max) ? FormulaValue.FromNumber(max) : FormulaValue.Empty;
            }

            case "COUNT":
            {
                int count = 0;
                for (int i = 0; i < args.Length; i++)
                {
                    if (!args[i].IsEmpty && !args[i].IsError) count++;
                }
                return FormulaValue.FromNumber(count);
            }

            case "ABS":
                return args[0].TryGetNumber(out double absN)
                    ? FormulaValue.FromNumber(Math.Abs(absN))
                    : FormulaValue.FromError("ABS expects a numeric argument.");

            case "ROUND":
            {
                if (!args[0].TryGetNumber(out double val))
                    return FormulaValue.FromError("ROUND expects a numeric value.");
                int digits = 0;
                if (args.Length >= 2)
                {
                    if (!args[1].TryGetNumber(out double d))
                        return FormulaValue.FromError("ROUND digits must be numeric.");
                    digits = Math.Clamp((int)Math.Truncate(d), 0, 15);
                }
                return FormulaValue.FromNumber(Math.Round(val, digits, MidpointRounding.AwayFromZero));
            }

            case "FLOOR":
                return args[0].TryGetNumber(out double flN)
                    ? FormulaValue.FromNumber(Math.Floor(flN))
                    : FormulaValue.FromError("FLOOR expects a numeric argument.");

            case "CEIL":
            case "CEILING":
                return args[0].TryGetNumber(out double ceN)
                    ? FormulaValue.FromNumber(Math.Ceiling(ceN))
                    : FormulaValue.FromError($"{upperName} expects a numeric argument.");

            case "SQRT":
                if (!args[0].TryGetNumber(out double sqN))
                    return FormulaValue.FromError("SQRT expects a numeric argument.");
                return sqN < 0 ? FormulaValue.FromError("SQRT input must be non-negative.") : FormulaValue.FromNumber(Math.Sqrt(sqN));

            case "POW":
                if (!args[0].TryGetNumber(out double b) || !args[1].TryGetNumber(out double e))
                    return FormulaValue.FromError("POW expects two numeric arguments.");
                return FormulaValue.FromNumber(Math.Pow(b, e));

            case "MOD":
                if (!args[0].TryGetNumber(out double dvd) || !args[1].TryGetNumber(out double dvs))
                    return FormulaValue.FromError("MOD expects two numeric arguments.");
                return dvs == 0.0 ? FormulaValue.FromError("Division by zero.") : FormulaValue.FromNumber(dvd % dvs);

            case "NOT":
                return args[0].TryGetBool(out bool notB)
                    ? FormulaValue.FromBool(!notB)
                    : FormulaValue.FromError("NOT expects a boolean argument.");

            case "CONCAT":
            {
                var sb = new StringBuilder();
                for (int i = 0; i < args.Length; i++)
                {
                    sb.Append(args[i].AsString());
                }
                return FormulaValue.FromString(sb.ToString());
            }

            case "LEN":
                return FormulaValue.FromNumber(args[0].AsString().Length);

            case "UPPER":
                return FormulaValue.FromString(args[0].AsString().ToUpperInvariant());

            case "LOWER":
                return FormulaValue.FromString(args[0].AsString().ToLowerInvariant());

            case "TRIM":
                return FormulaValue.FromString(args[0].AsString().Trim());

            case "LEFT":
            {
                string s = args[0].AsString();
                int count = 1;
                if (args.Length >= 2)
                {
                    if (!args[1].TryGetNumber(out double c))
                        return FormulaValue.FromError("LEFT count must be numeric.");
                    count = Math.Max(0, (int)Math.Truncate(c));
                }
                return FormulaValue.FromString(count >= s.Length ? s : s.Substring(0, count));
            }

            case "RIGHT":
            {
                string s = args[0].AsString();
                int count = 1;
                if (args.Length >= 2)
                {
                    if (!args[1].TryGetNumber(out double c))
                        return FormulaValue.FromError("RIGHT count must be numeric.");
                    count = Math.Max(0, (int)Math.Truncate(c));
                }
                return FormulaValue.FromString(count >= s.Length ? s : s.Substring(s.Length - count, count));
            }

            case "MID":
            {
                string s = args[0].AsString();
                if (!args[1].TryGetNumber(out double stD) || !args[2].TryGetNumber(out double lnD))
                    return FormulaValue.FromError("MID start and length must be numeric.");
                int start0 = Math.Max(0, (int)Math.Truncate(stD) - 1);
                int length = Math.Max(0, (int)Math.Truncate(lnD));
                if (start0 >= s.Length || length == 0) return FormulaValue.FromString(string.Empty);
                return FormulaValue.FromString(s.Substring(start0, Math.Min(length, s.Length - start0)));
            }

            case "CONTAINS":
                return FormulaValue.FromBool(args[0].AsString().Contains(args[1].AsString(), StringComparison.OrdinalIgnoreCase));

            case "STARTSWITH":
                return FormulaValue.FromBool(args[0].AsString().StartsWith(args[1].AsString(), StringComparison.OrdinalIgnoreCase));

            case "ENDSWITH":
                return FormulaValue.FromBool(args[0].AsString().EndsWith(args[1].AsString(), StringComparison.OrdinalIgnoreCase));

            case "REPLACE":
            {
                string src = args[0].AsString();
                string search = args[1].AsString();
                string repl = args[2].AsString();
                return string.IsNullOrEmpty(search)
                    ? FormulaValue.FromString(src)
                    : FormulaValue.FromString(src.Replace(search, repl, StringComparison.Ordinal));
            }

            default:
                return FormulaValue.FromError($"Unknown function '{upperName}'.");
        }
    }
}
