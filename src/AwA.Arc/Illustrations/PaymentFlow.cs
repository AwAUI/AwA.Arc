using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Outcome of a simulated transaction in <see cref="PaymentFlow"/>.</summary>
public enum PaymentOutcome
{
    Pending,
    Approved,
    Declined,
}

/// <summary>
/// Animated card payment authorization &amp; settlement illustration showing Customer Card,
/// Payment Gateway tokenization, Issuing Bank risk check, and Merchant Settlement with live balance tracking.
/// </summary>
public sealed partial class PaymentFlow : Illustration
{
    private readonly State<decimal> _balance = new(1240.00m);
    private readonly State<int> _paymentCount = new(0);
    private readonly State<PaymentOutcome> _lastOutcome = new(PaymentOutcome.Approved);

    /// <summary>Transaction amount per payment (default 49.00).</summary>
    public decimal Amount { get; set; } = 49.00m;

    /// <summary>Currency symbol prefix (default "$").</summary>
    public string Currency { get; set; } = "$";

    /// <summary>Merchant name displayed in the settlement step.</summary>
    public string MerchantName { get; set; } = "Arc Studio";

    /// <summary>Last 4 digits of the payment card.</summary>
    public string CardLast4 { get; set; } = "4242";

    /// <summary>Invoked whenever a payment transaction completes (approved or declined).</summary>
    public Action<PaymentOutcome, decimal>? OnPaymentCompleted { get; set; }

    protected override string SlotName => "arc-illustration-payment-flow";

    protected override string EffectiveTitle => Title ?? ("Payment flow · •••• " + CardLast4);

    protected override string? EffectiveBadge => Badge ?? string.Format(
        CultureInfo.InvariantCulture,
        "Balance {0}{1:0.00}",
        Currency,
        _balance.Value);

    protected override Node? BuildHeaderExtra()
    {
        var payBtn = new UIButton("Pay " + Currency + Amount.ToString("0.00", CultureInfo.InvariantCulture))
        {
            Class = "inline-flex h-7 items-center rounded-pill bg-accent px-2.5 text-[11px] font-medium text-accent-foreground hover:bg-accent-strong arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => TriggerPayment(approved: true),
        };
        payBtn.Attributes["type"] = "button";
        payBtn.Attributes["data-slot"] = "arc-payment-pay";

        var declineBtn = new UIButton("Decline")
        {
            Class = "inline-flex h-7 items-center rounded-pill border border-border bg-surface px-2.5 text-[11px] font-medium text-danger hover:bg-danger-subtle transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => TriggerPayment(approved: false),
        };
        declineBtn.Attributes["type"] = "button";
        declineBtn.Attributes["data-slot"] = "arc-payment-decline";

        return new Div { Class = "flex items-center gap-1.5", Children = [payBtn, declineBtn] };
    }

    protected override string? EffectiveCaption(float phase)
    {
        if (!string.IsNullOrEmpty(Caption)) return Caption;
        if (_lastOutcome.Value == PaymentOutcome.Declined)
        {
            return "Issuer declined authorization (insufficient funds) — customer prompted for another card.";
        }
        return phase switch
        {
            < 0.25f => string.Format(CultureInfo.InvariantCulture, "Customer pays {0}{1:0.00} at {2} using card •••• {3}.", Currency, Amount, MerchantName, CardLast4),
            < 0.50f => "Card details are tokenized at the payment gateway.",
            < 0.75f => "Issuing bank validates available funds and fraud risk.",
            _ => string.Format(CultureInfo.InvariantCulture, "Approved — funds settle to {0} payout account.", MerchantName),
        };
    }

    protected override Node? BuildStageOverlay(float phase)
    {
        bool declined = _lastOutcome.Value == PaymentOutcome.Declined;
        string statusText = declined ? "Declined" : phase >= 0.75f ? "Settled" : "Authorizing";
        string badgeClass = declined ? "bg-danger-subtle text-danger" : "bg-success-subtle text-success";

        return new Div
        {
            Class = "pointer-events-none absolute inset-x-0 bottom-2 flex items-center justify-around px-4 text-[10px] font-medium text-secondary",
            Children =
            [
                new UIText("Card •••• " + CardLast4),
                new UIText("Gateway"),
                new UIText("Issuer"),
                new Span(MerchantName + " · " + statusText)
                {
                    Class = ArcParts.Cn("rounded-pill px-2 py-0.5 font-semibold", badgeClass),
                },
            ],
        };
    }

    protected override void PaintScene(DrawingContext dc, Rect bounds, float phase, IllustrationPalette p)
    {
        PaintBackgroundGrid(dc, bounds, p);

        bool declined = _lastOutcome.Value == PaymentOutcome.Declined;
        float cy = bounds.Y + bounds.Height * 0.45f;
        float x1 = bounds.X + bounds.Width * 0.14f;
        float x2 = bounds.X + bounds.Width * 0.38f;
        float x3 = bounds.X + bounds.Width * 0.62f;
        float x4 = bounds.X + bounds.Width * 0.86f;

        PaintConnector(dc, new Point(x1 + 30f, cy), new Point(x2 - 30f, cy), p.BorderStrong, 2f);
        PaintConnector(dc, new Point(x2 + 30f, cy), new Point(x3 - 30f, cy), p.BorderStrong, 2f);
        PaintConnector(dc, new Point(x3 + 30f, cy), new Point(x4 - 30f, cy), declined ? p.DangerSubtle : p.BorderStrong, 2f);

        Color packetCol = declined ? p.Danger : p.Success;
        if (phase < 0.33f)
        {
            float t = phase / 0.33f;
            dc.FillCircle(new Point(Lerp(x1 + 30f, x2 - 30f, t), cy), 4.5f, p.Accent);
        }
        else if (phase < 0.66f)
        {
            float t = (phase - 0.33f) / 0.33f;
            dc.FillCircle(new Point(Lerp(x2 + 30f, x3 - 30f, t), cy), 4.5f, p.Series2);
        }
        else if (!declined)
        {
            float t = (phase - 0.66f) / 0.34f;
            dc.FillCircle(new Point(Lerp(x3 + 30f, x4 - 30f, t), cy), 4.5f, packetCol);
        }
        else
        {
            float t = (phase - 0.66f) / 0.34f;
            dc.FillCircle(new Point(Lerp(x3 - 30f, x1 + 30f, t), cy - 10f), 4.5f, p.Danger);
        }

        PaintNodeBox(dc, new Rect(x1 - 30f, cy - 20f, 60f, 40f), p.Surface, p.BorderStrong, highlighted: phase < 0.33f, p.Accent);
        PaintNodeBox(dc, new Rect(x2 - 30f, cy - 20f, 60f, 40f), p.Surface, p.BorderStrong, highlighted: phase is >= 0.33f and < 0.66f, p.Series2);
        PaintNodeBox(dc, new Rect(x3 - 30f, cy - 20f, 60f, 40f), p.Surface, p.BorderStrong, highlighted: phase >= 0.66f && declined, declined ? p.Danger : p.Accent);
        PaintNodeBox(dc, new Rect(x4 - 30f, cy - 20f, 60f, 40f), p.Surface, p.BorderStrong, highlighted: phase >= 0.66f && !declined, p.Success);
    }

    private void TriggerPayment(bool approved)
    {
        var outcome = approved ? PaymentOutcome.Approved : PaymentOutcome.Declined;
        _lastOutcome.Value = outcome;
        _paymentCount.Update(c => c + 1);
        if (approved)
        {
            _balance.Update(b => b + Amount);
        }
        OnPaymentCompleted?.Invoke(outcome, _balance.Peek());
    }
}
