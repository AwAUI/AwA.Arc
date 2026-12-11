using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Billing cadence toggle for <see cref="UpgradePrompt"/> (1:1 with official <c>TKCode.Arc.UpgradePromptInterval</c>).</summary>
public enum UpgradePromptInterval
{
    /// <summary>Billed every month at the monthly price.</summary>
    Monthly,

    /// <summary>Billed once a year at the yearly per-month price times twelve.</summary>
    Yearly,
}

/// <summary>
/// Presentation state of <see cref="UpgradePrompt"/> (1:1 with official <c>TKCode.Arc.UpgradePromptState</c>).
/// All states share one cell, so the card keeps its size across Offer, Processing, Error, Success, and Reminder.
/// </summary>
public enum UpgradePromptState
{
    /// <summary>The offer: the limit, the price with the billing toggle, the unlocks, Maybe later and Upgrade.</summary>
    Offer,

    /// <summary>The upgrade is running: Upgrade shows a spinner and stays focusable; the toggle and Maybe later are off.</summary>
    Processing,

    /// <summary>The upgrade failed: the message shows under the price and Upgrade reads Try again.</summary>
    Error,

    /// <summary>The plan is active: the meter settles to the new limit and the new limits are listed with Continue.</summary>
    Success,

    /// <summary>After Maybe later: a calm reminder of when the limit resets, with See Pro again.</summary>
    Reminder,
}

/// <summary>
/// One unlock an <see cref="UpgradePromptPlan"/> lists in the offer, such as more credits or a better model.
/// Backward compatible with the original 2-argument <c>(Id, Label)</c> positional record while supporting optional
/// <see cref="Mark"/> glyph and <see cref="MarkColor"/>.
/// </summary>
public sealed record UpgradePromptFeature(
    string Id,
    string Label,
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    /// <inheritdoc />
    public override string ToString() => Label;
}

/// <summary>One of the new limits an <see cref="UpgradePrompt"/> lists once the upgrade succeeded (1:1 <c>TKCode.Arc</c>).</summary>
public sealed record UpgradePromptLimit(
    string Label,
    string Value,
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    /// <inheritdoc />
    public override string ToString() => $"{Label}: {Value}";
}

/// <summary>
/// Target plan details offered by <see cref="UpgradePrompt"/> (1:1 with <c>TKCode.Arc.UpgradePromptPlan</c>
/// while preserving 100% backward compatibility with the 5/6-argument positional constructor).
/// </summary>
public sealed record UpgradePromptPlan(
    string Name,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    double NewLimit,
    IReadOnlyList<UpgradePromptFeature> Features,
    string CurrencySymbol = "$",
    IReadOnlyList<UpgradePromptLimit>? Limits = null,
    string? Currency = null)
{
    /// <summary>1:1 <c>TKCode.Arc</c> alias for <see cref="NewLimit"/>.</summary>
    public double Limit => NewLimit;

    /// <summary>
    /// Effective ISO 4217 currency code or explicit symbol. When <see cref="Currency"/> is set (e.g. <c>"EUR"</c>),
    /// it takes precedence; otherwise <see cref="CurrencySymbol"/> is used (e.g. <c>"$"</c> or <c>"USD"</c>).
    /// </summary>
    public string EffectiveCurrency => !string.IsNullOrEmpty(Currency) ? Currency : CurrencySymbol;

    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>What the person chose: the plan, the interval, the amount charged today, and its currency (1:1 <c>TKCode.Arc</c>).</summary>
public sealed record UpgradePromptSelection(
    UpgradePromptPlan Plan,
    UpgradePromptInterval Interval,
    decimal Amount,
    string Currency);
