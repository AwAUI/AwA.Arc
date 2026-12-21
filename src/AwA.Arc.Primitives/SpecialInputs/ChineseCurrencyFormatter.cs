using System;
using System.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Converts numeric monetary amounts to standard Chinese RMB uppercase words
/// (零壹贰叁肆伍陆柒捌玖 / 拾佰仟万亿 / 元角分整 / 负) without runtime reflection.
/// </summary>
public static class ChineseCurrencyFormatter
{
    private const string Digits = "零壹贰叁肆伍陆柒捌玖";
    private static readonly string[] s_sectionDigits = ["", "拾", "佰", "仟"];

    /// <summary>
    /// Formats <paramref name="amount"/> in Chinese RMB uppercase notation.
    /// Zero and values that round to zero always return <c>"零元整"</c> (never <c>"负零元整"</c>).
    /// </summary>
    public static string Format(
        decimal amount,
        MidpointRounding rounding = MidpointRounding.AwayFromZero,
        string negativePrefix = "负",
        bool includeCurrencyPrefix = false)
    {
        decimal rounded = Math.Round(amount, 2, rounding);
        var sb = new StringBuilder(32);
        if (includeCurrencyPrefix)
        {
            sb.Append("人民币");
        }

        if (rounded == 0m)
        {
            sb.Append("零元整");
            return sb.ToString();
        }

        if (rounded < 0m)
        {
            sb.Append(negativePrefix);
            rounded = -rounded;
        }

        decimal yuan = Math.Truncate(rounded);
        int fenTotal = (int)Math.Round((rounded - yuan) * 100m, 0, rounding);
        if (fenTotal >= 100)
        {
            yuan += 1m;
            fenTotal -= 100;
        }

        int jiao = fenTotal / 10;
        int fen = fenTotal % 10;

        bool hasInteger = yuan > 0m;
        if (hasInteger)
        {
            AppendInteger(sb, yuan);
            sb.Append('元');
        }

        if (jiao == 0 && fen == 0)
        {
            sb.Append('整');
        }
        else if (jiao > 0 && fen == 0)
        {
            sb.Append(Digits[jiao]);
            sb.Append("角整");
        }
        else if (jiao == 0)
        {
            if (hasInteger)
            {
                sb.Append('零');
            }
            sb.Append(Digits[fen]);
            sb.Append('分');
        }
        else
        {
            sb.Append(Digits[jiao]);
            sb.Append('角');
            sb.Append(Digits[fen]);
            sb.Append('分');
        }

        return sb.ToString();
    }

    private static void AppendInteger(StringBuilder sb, decimal integerAmount)
    {
        // Split into 4-digit sections: [0]=ones, [1]=万, [2]=亿, [3]=万亿, [4]=亿亿, [5]=万亿亿, [6]=亿亿亿, [7]=万亿亿亿
        Span<int> sections = stackalloc int[8];
        int count = 0;
        decimal remaining = integerAmount;
        while (remaining > 0m && count < sections.Length)
        {
            decimal rem = remaining % 10000m;
            sections[count++] = (int)rem;
            remaining = Math.Truncate(remaining / 10000m);
        }

        if (remaining > 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(integerAmount), "Amount exceeds maximum supported RMB uppercase range.");
        }

        // Group sections into 8-digit 亿 blocks so 1_0001_0000_0000 formats as 壹万零壹亿元整 instead of repeating 亿.
        int blockCount = (count + 1) / 2;
        bool hasOutput = false;
        bool needZeroAcrossBlocks = false;

        for (int b = blockCount - 1; b >= 0; b--)
        {
            int lowIdx = b * 2;
            int highIdx = lowIdx + 1;
            int highSec = highIdx < count ? sections[highIdx] : 0;
            int lowSec = sections[lowIdx];

            if (highSec == 0 && lowSec == 0)
            {
                if (hasOutput) needZeroAcrossBlocks = true;
                continue;
            }

            if (highSec > 0)
            {
                if (hasOutput && (needZeroAcrossBlocks || highSec < 1000))
                {
                    sb.Append('零');
                }
                AppendSection(sb, highSec);
                sb.Append('万');
                needZeroAcrossBlocks = false;
                hasOutput = true;

                if (lowSec > 0)
                {
                    if (lowSec < 1000) sb.Append('零');
                    AppendSection(sb, lowSec);
                }
            }
            else
            {
                if (hasOutput && (needZeroAcrossBlocks || lowSec < 1000))
                {
                    sb.Append('零');
                }
                AppendSection(sb, lowSec);
                needZeroAcrossBlocks = false;
                hasOutput = true;
            }

            for (int u = 0; u < b; u++)
            {
                sb.Append('亿');
            }
        }
    }

    private static void AppendSection(StringBuilder sb, int section)
    {
        Span<int> digits = stackalloc int[4];
        digits[3] = section / 1000;
        digits[2] = (section / 100) % 10;
        digits[1] = (section / 10) % 10;
        digits[0] = section % 10;

        bool started = false;
        bool zeroPending = false;
        for (int i = 3; i >= 0; i--)
        {
            int d = digits[i];
            if (d == 0)
            {
                if (started) zeroPending = true;
                continue;
            }
            if (zeroPending)
            {
                sb.Append('零');
                zeroPending = false;
            }
            sb.Append(Digits[d]);
            if (i > 0) sb.Append(s_sectionDigits[i]);
            started = true;
        }
    }
}

/// <summary>Optional display helper component rendering an amount in Chinese RMB uppercase words.</summary>
public sealed partial class ChineseCurrencyDisplay : Component
{
    /// <summary>Monetary amount to spell out.</summary>
    public decimal Amount { get; set; }

    /// <summary>Rounding strategy used before formatting.</summary>
    public MidpointRounding RoundingMode { get; set; } = MidpointRounding.AwayFromZero;

    /// <summary>Prefix placed before negative amounts (default "负").</summary>
    public string NegativePrefix { get; set; } = "负";

    /// <summary>When true, prepends "人民币" before the formatted words.</summary>
    public bool IncludePrefix { get; set; }

    /// <summary>Optional leading caption (e.g. "大写：").</summary>
    public string? Label { get; set; }

    /// <summary>Additional Tailwind classes merged onto the container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string text = ChineseCurrencyFormatter.Format(Amount, RoundingMode, NegativePrefix, IncludePrefix);
        var children = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            children.Add(new Span(Label) { Class = "text-muted" });
        }
        children.Add(new UIText(text) { Class = "text-foreground" });

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-chinese-currency",
            "inline-flex flex-wrap items-baseline gap-1 text-xs leading-5",
            Class,
            Rest);
        root.Attributes["data-amount"] = Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return root;
    }
}
