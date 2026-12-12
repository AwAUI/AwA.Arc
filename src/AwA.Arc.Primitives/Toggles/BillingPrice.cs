using System;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Companion price display for <see cref="BillingToggle"/>: rolls digits smoothly via <see cref="AnimatedCounter"/>,
/// reveals a struck-through <see cref="WasAmount"/> when discounted, and swaps <see cref="Period"/> copy in place.
/// </summary>
public sealed partial class BillingPrice : Component
{
    /// <summary>Current price amount.</summary>
    public decimal Amount { get; set; }

    /// <summary>Currency symbol or prefix placed before the amount (default "$").</summary>
    public string Currency { get; set; } = "$";

    /// <summary>Number of decimal digits displayed (default 0).</summary>
    public int Decimals { get; set; }

    /// <summary>Previous price shown struck through when greater than <see cref="Amount"/>.</summary>
    public decimal? WasAmount { get; set; }

    /// <summary>Billing cadence suffix (e.g. "per month" or "/ mo").</summary>
    public string? Period { get; set; }

    /// <summary>Typography scale preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var culture = global::AwA.Arc.ArcCulture.Get("en-US");
        int decimals = Math.Max(0, Decimals);
        string format = "N" + decimals.ToString(CultureInfo.InvariantCulture);
        string currency = Currency ?? "";
        bool showWas = WasAmount is { } was && was > Amount;

        string amountClass = Size switch
        {
            ControlSize.Small => "text-2xl font-semibold tracking-tight text-foreground tabular-nums",
            ControlSize.Large => "text-5xl font-semibold tracking-tight text-foreground tabular-nums",
            _ => "text-4xl font-semibold tracking-tight text-foreground tabular-nums",
        };

        string metaClass = Size switch
        {
            ControlSize.Small => "text-xs text-muted",
            ControlSize.Large => "text-base text-muted",
            _ => "text-sm text-muted",
        };

        var children = new NodeList(3);

        if (showWas && WasAmount is { } previous)
        {
            string wasText = currency + previous.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), culture);
            var wasNode = new Span(wasText)
            {
                Class = ArcParts.Cn("line-through tabular-nums text-muted transition-opacity", metaClass),
            };
            wasNode.Attributes["data-slot"] = "arc-billing-price-was";
            children.Add(wasNode);
        }

        var counter = new AnimatedCounter
        {
            Value = (double)Amount,
            Format = format,
            Prefix = currency,
            Class = amountClass,
        };
        children.Add(counter);

        if (!string.IsNullOrEmpty(Period))
        {
            var periodSwap = new ArcBlurSwap
            {
                ContentKey = Period,
                Mode = ArcSwapMode.BlurSwap,
                Content = new UIText(Period) { Class = metaClass },
            };
            var periodWrap = new Span
            {
                Class = "inline-flex items-baseline",
                Children = [periodSwap],
            };
            periodWrap.Attributes["data-slot"] = "arc-billing-price-period";
            children.Add(periodWrap);
        }

        string accessible = currency + Amount.ToString(format, culture);
        if (showWas && WasAmount is { } prev)
        {
            accessible += ", was " + currency + prev.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), culture);
        }
        if (!string.IsNullOrEmpty(Period))
        {
            accessible += " " + Period;
        }

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-billing-price",
            "inline-flex flex-wrap items-baseline gap-2 select-none",
            Class,
            Rest);
        root.Attributes["aria-label"] = accessible;
        return root;
    }
}
