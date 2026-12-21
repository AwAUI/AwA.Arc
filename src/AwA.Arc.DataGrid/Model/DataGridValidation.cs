using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AwA.Arc.DataGrid;

/// <summary>Declarative validation rule kind for <see cref="DataGridColumn"/>.</summary>
public enum DataGridValidationRuleType
{
    Required = 0,
    Min = 1,
    Max = 2,
    Range = 3,
    MinLength = 4,
    MaxLength = 5,
    Regex = 6,
    Custom = 7,
}

/// <summary>
/// Declarative AOT-safe cell validation rule (required, min/max/range, length, regex, or custom delegate).
/// </summary>
public sealed class DataGridValidationRule
{
    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromMilliseconds(150);

    public DataGridValidationRuleType RuleType { get; init; }

    public decimal? MinValue { get; init; }

    public decimal? MaxValue { get; init; }

    public int? LengthLimit { get; init; }

    public string? Pattern { get; init; }

    public string? ErrorMessage { get; init; }

    public Func<object?, DataGridValidationResult>? Predicate { get; init; }

    public static DataGridValidationRule Required(string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.Required,
        ErrorMessage = message ?? "Value is required.",
    };

    public static DataGridValidationRule Min(decimal min, string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.Min,
        MinValue = min,
        ErrorMessage = message ?? FormattableString.Invariant($"Must be >= {min}."),
    };

    public static DataGridValidationRule Max(decimal max, string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.Max,
        MaxValue = max,
        ErrorMessage = message ?? FormattableString.Invariant($"Must be <= {max}."),
    };

    public static DataGridValidationRule Range(decimal min, decimal max, string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.Range,
        MinValue = min,
        MaxValue = max,
        ErrorMessage = message ?? FormattableString.Invariant($"Must be between {min} and {max}."),
    };

    public static DataGridValidationRule MinLength(int minLength, string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.MinLength,
        LengthLimit = minLength,
        ErrorMessage = message ?? FormattableString.Invariant($"Minimum length is {minLength}."),
    };

    public static DataGridValidationRule MaxLength(int maxLength, string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.MaxLength,
        LengthLimit = maxLength,
        ErrorMessage = message ?? FormattableString.Invariant($"Maximum length is {maxLength}."),
    };

    public static DataGridValidationRule Regex(string pattern, string? message = null) => new()
    {
        RuleType = DataGridValidationRuleType.Regex,
        Pattern = pattern,
        ErrorMessage = message ?? "Value does not match required format.",
    };

    public static DataGridValidationRule Custom(Func<object?, DataGridValidationResult> predicate, string? fallbackMessage = null) => new()
    {
        RuleType = DataGridValidationRuleType.Custom,
        Predicate = predicate ?? throw new ArgumentNullException(nameof(predicate)),
        ErrorMessage = fallbackMessage,
    };

    /// <summary>Evaluates this rule against a normalized cell value.</summary>
    public DataGridValidationResult Validate(object? value)
    {
        string defaultMsg = ErrorMessage ?? "Invalid value.";

        switch (RuleType)
        {
            case DataGridValidationRuleType.Required:
                if (value is null || (value is string s && string.IsNullOrWhiteSpace(s)))
                {
                    return DataGridValidationResult.Error(defaultMsg);
                }
                return DataGridValidationResult.Ok;

            case DataGridValidationRuleType.Min:
                if (value is null) return DataGridValidationResult.Ok;
                if (MinValue.HasValue && DataGridValueParser.TryToDecimal(value, out decimal dMin) && dMin < MinValue.Value)
                {
                    return DataGridValidationResult.Error(defaultMsg);
                }
                return DataGridValidationResult.Ok;

            case DataGridValidationRuleType.Max:
                if (value is null) return DataGridValidationResult.Ok;
                if (MaxValue.HasValue && DataGridValueParser.TryToDecimal(value, out decimal dMax) && dMax > MaxValue.Value)
                {
                    return DataGridValidationResult.Error(defaultMsg);
                }
                return DataGridValidationResult.Ok;

            case DataGridValidationRuleType.Range:
                if (value is null) return DataGridValidationResult.Ok;
                if (DataGridValueParser.TryToDecimal(value, out decimal dRange))
                {
                    if ((MinValue.HasValue && dRange < MinValue.Value) || (MaxValue.HasValue && dRange > MaxValue.Value))
                    {
                        return DataGridValidationResult.Error(defaultMsg);
                    }
                }
                return DataGridValidationResult.Ok;

            case DataGridValidationRuleType.MinLength:
                if (value is null) return DataGridValidationResult.Ok;
                if (LengthLimit.HasValue && DataGridSorting.TextOf(value).Length < LengthLimit.Value)
                {
                    return DataGridValidationResult.Error(defaultMsg);
                }
                return DataGridValidationResult.Ok;

            case DataGridValidationRuleType.MaxLength:
                if (value is null) return DataGridValidationResult.Ok;
                if (LengthLimit.HasValue && DataGridSorting.TextOf(value).Length > LengthLimit.Value)
                {
                    return DataGridValidationResult.Error(defaultMsg);
                }
                return DataGridValidationResult.Ok;

            case DataGridValidationRuleType.Regex:
                if (value is null || string.IsNullOrEmpty(Pattern)) return DataGridValidationResult.Ok;
                string text = DataGridSorting.TextOf(value);
                if (text.Length == 0) return DataGridValidationResult.Ok;
                try
                {
                    bool matched = System.Text.RegularExpressions.Regex.IsMatch(
                        text, Pattern, RegexOptions.CultureInvariant, s_regexTimeout);
                    return matched ? DataGridValidationResult.Ok : DataGridValidationResult.Error(defaultMsg);
                }
                catch (ArgumentException)
                {
                    return DataGridValidationResult.Error("Invalid validation pattern.");
                }
                catch (RegexMatchTimeoutException)
                {
                    return DataGridValidationResult.Error("Validation timed out.");
                }

            case DataGridValidationRuleType.Custom:
                if (Predicate is null) return DataGridValidationResult.Ok;
                DataGridValidationResult result = Predicate(value);
                return result.IsValid
                    ? DataGridValidationResult.Ok
                    : DataGridValidationResult.Error(result.ErrorMessage ?? defaultMsg);

            default:
                return DataGridValidationResult.Ok;
        }
    }
}
