using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Outcome of a simulated transaction in <see cref="PaymentFlow"/>.</summary>
public enum PaymentOutcome
{
    Pending,
    Approved,
    Declined,
}

/// <summary>Arguments of <see cref="PaymentFlow.PaymentCompleted"/>.</summary>
public sealed class PaymentCompletedEventArgs(bool approved, decimal amount) : EventArgs
{
    /// <summary>Whether the issuer approved the payment.</summary>
    public bool Approved { get; } = approved;

    /// <summary>The amount of the payment.</summary>
    public decimal Amount { get; } = amount;
}

/// <summary>Every visible word of a <see cref="PaymentFlow"/> (override for another language or domain).</summary>
public sealed class PaymentFlowLabels
{
    public string Customer { get; init; } = "Customer";
    public string Checkout { get; init; } = "Checkout";
    public string Gateway { get; init; } = "Gateway";
    public string GatewayDetail { get; init; } = "tokenize · route";
    public string Network { get; init; } = "Card network";
    public string NetworkDetail { get; init; } = "authorization";
    public string Issuer { get; init; } = "Issuing bank";
    public string IssuerDetail { get; init; } = "funds · risk";
    public string Merchant { get; init; } = "Merchant";
    public string MerchantDetail { get; init; } = "payout account";
    public string Tokenized { get; init; } = "Tokenized";
    public string Approved { get; init; } = "Approved";
    public string Declined { get; init; } = "Declined";
    public string Paid { get; init; } = "Paid";
    public string Failed { get; init; } = "Payment failed";
    public Func<string, string> Balance { get; init; } = static amount => $"Balance {amount}";
    public Func<string, string, string> Pay { get; init; } = static (amount, merchant) => $"The customer pays {amount} at {merchant}";
    public string Tokenize { get; init; } = "Card details are tokenized at the payment gateway";
    public string Authorize { get; init; } = "The authorization request travels to the issuing bank";
    public string Check { get; init; } = "The issuer checks funds and risk";
    public string ApprovedStep { get; init; } = "Approved: the response travels back";
    public string DeclinedStep { get; init; } = "Declined: insufficient funds";
    public string Confirmed { get; init; } = "The order is confirmed";
    public string Retry { get; init; } = "The customer is asked for another card";
    public string Settle { get; init; } = "Funds settle to the merchant account";
    public string Summary { get; init; } = "A card payment is tokenized, authorized by the issuing bank and settled to the merchant";
}

/// <summary>
/// An animated card payment matching official <c>TKCode.Arc.PaymentFlow</c> 1:1: the customer pays at checkout,
/// the gateway tokenizes the card, the authorization request travels through the card network to the issuing bank,
/// the issuer approves or declines (every N-th payment), the response retraces on the return lane, and approved
/// payments settle down the dashed payout path to grow the merchant balance.
/// </summary>
public sealed partial class PaymentFlow : Illustration
{
    private const double SceneW = 844.0;
    private const double SceneH = 270.0;
    private const double Hop = 0.6;
    private const double RequestLane = -4.0;
    private const double ResponseLane = 4.0;
    private const decimal OpeningBalance = 1_284m;

    private int _declineEvery = 4;
    private PaymentFlowLabels _labels = new();
    private string? _lastMerchantName;
    private string? _lastCardLast4;
    private PaymentFlowLabels? _lastLabelsRef;

    private IllustrationNode _customer = null!;
    private IllustrationNode _checkout = null!;
    private IllustrationNode _gateway = null!;
    private IllustrationNode _network = null!;
    private IllustrationNode _issuer = null!;
    private IllustrationNode _merchant = null!;
    private IllustrationEdge _toCheckout = null!;
    private IllustrationEdge _toGateway = null!;
    private IllustrationEdge _toNetwork = null!;
    private IllustrationEdge _toIssuer = null!;
    private IllustrationEdge _toMerchant = null!;
    private IllustrationLabel _balanceLabel = null!;

    private decimal _balance = OpeningBalance;
    private int _payment;
    private bool _approved = true;
    private PaymentOutcome _lastOutcome = PaymentOutcome.Approved;

    /// <summary>The amount paid per transaction (default 42).</summary>
    public decimal Amount { get; set; } = 42m;

    /// <summary>ISO currency code (default "USD") or currency symbol (e.g. "$", "€").</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>The merchant name shown at checkout (default "Northwind").</summary>
    public string MerchantName { get; set; } = "Northwind";

    /// <summary>Last four digits of the payment card (default "4242").</summary>
    public string CardLast4 { get; set; } = "4242";

    /// <summary>Every N-th payment is declined (0 disables automatic declines; default 4).</summary>
    public int DeclineEvery
    {
        get => _declineEvery;
        set => _declineEvery = Math.Max(0, value);
    }

    /// <summary>Node titles, badges and caption text of the diagram.</summary>
    public PaymentFlowLabels Labels
    {
        get => _labels;
        set => _labels = value ?? new PaymentFlowLabels();
    }

    /// <summary>Raised when the issuer decides a payment (official TKCode.Arc event).</summary>
    public event EventHandler<PaymentCompletedEventArgs>? PaymentCompleted;

    /// <summary>Invoked whenever a payment transaction completes (approved or declined) with the updated balance.</summary>
    public Action<PaymentOutcome, decimal>? OnPaymentCompleted { get; set; }

    /// <summary>The merchant account's balance (grows with every approved payment).</summary>
    public decimal Balance => _balance;

    /// <summary>Payments decided since the story started.</summary>
    public int PaymentCount => _payment;

    /// <summary>Outcome of the most recent payment decision.</summary>
    public PaymentOutcome LastOutcome => _lastOutcome;

    public override int StepCount => 7;

    protected override string SlotName => "arc-illustration-payment-flow";

    protected override string DefaultAccessibleLabel => "Payment flow illustration";

    protected override string EffectiveTitle => Title ?? ("Payment flow · •••• " + CardLast4);

    protected override bool HasDynamicBadge => true;

    protected override string? DynamicBadgeText
        => !string.IsNullOrEmpty(Badge) ? Badge : _labels.Balance(FormatAmount(_balance));

    internal override bool UsesSceneGraph => true;

    internal override double SceneWidth => SceneW;

    internal override double SceneHeight => SceneH;

    protected override void SyncSubclassProps()
    {
        bool needRebuild = _lastLabelsRef is not null
            && (!ReferenceEquals(_lastLabelsRef, _labels)
                || !string.Equals(_lastMerchantName, MerchantName, StringComparison.Ordinal)
                || !string.Equals(_lastCardLast4, CardLast4, StringComparison.Ordinal));

        _lastLabelsRef = _labels;
        _lastMerchantName = MerchantName;
        _lastCardLast4 = CardLast4;

        if (needRebuild)
        {
            RebuildScene();
        }
    }

    protected override Node? BuildHeaderExtra()
    {
        var payBtn = new UIButton("Pay " + FormatAmount(Amount))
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

    internal override void BuildScene()
    {
        var labels = _labels;
        const float w = 150f;
        const float h = 52f;
        const float gap = 72f;
        static float Column(int i) => 14f + i * (w + gap);
        const float rowA = 70f;
        const float rowB = 196f;
        static Rect At(int column, float centerY) => new(Column(column), centerY - h * 0.5f, w, h);

        _customer = AddNode(new IllustrationNode("customer", At(0, rowA), ArcIcons.CreditCard, labels.Customer, $"•••• {CardLast4}"));
        _checkout = AddNode(new IllustrationNode("checkout", At(1, rowA), IllustrationGlyphs.ShoppingCart, labels.Checkout, MerchantName));
        _gateway = AddNode(new IllustrationNode("gateway", At(2, rowA), ArcIcons.Shield, labels.Gateway, labels.GatewayDetail));
        _network = AddNode(new IllustrationNode("network", At(3, rowA), IllustrationGlyphs.Network, labels.Network, labels.NetworkDetail));
        _issuer = AddNode(new IllustrationNode("issuer", At(3, rowB), IllustrationGlyphs.Landmark, labels.Issuer, labels.IssuerDetail));
        _merchant = AddNode(new IllustrationNode("merchant", At(1, rowB), IllustrationGlyphs.Building, labels.Merchant, labels.MerchantDetail));

        _toCheckout = AddEdge(new IllustrationEdge(_customer, _checkout, IllustrationEdge.Curve(_customer.Right, _checkout.Left), curved: true));
        _toGateway = AddEdge(new IllustrationEdge(_checkout, _gateway, IllustrationEdge.Curve(_checkout.Right, _gateway.Left), curved: true));
        _toNetwork = AddEdge(new IllustrationEdge(_gateway, _network, IllustrationEdge.Curve(_gateway.Right, _network.Left), curved: true));
        _toIssuer = AddEdge(new IllustrationEdge(_network, _issuer, IllustrationEdge.Curve(_network.Bottom, _issuer.Top, vertical: true), curved: true));

        // Settlement drops out of the gateway and curves smoothly into the merchant account.
        var corner = new Point(_gateway.Bottom.X, _merchant.Center.Y);
        _toMerchant = AddEdge(new IllustrationEdge(_gateway, _merchant, [_gateway.Bottom, corner, corner, _merchant.Right], curved: true, dashed: true));

        _balanceLabel = AddLabel(new IllustrationLabel(new Point(_merchant.Center.X, _merchant.Bounds.Bottom + 8f), string.Empty)
        {
            Align = 0,
            IsMono = true,
        });
    }

    internal override void BuildScript(IllustrationScript script)
    {
        script.At(0.0, StartPayment);
        script.At(0.5, () =>
        {
            Spawn(_toCheckout, Hop, lane: RequestLane, eased: true);
            _toCheckout.Active.Tween(0.8, Now, 0.3);
        });
        script.At(0.5 + Hop, () =>
        {
            _checkout.SetTone(IllustrationTone.Accent, Now);
            SetStep(1, _labels.Tokenize);
            Spawn(_toGateway, Hop, lane: RequestLane, eased: true);
            _toGateway.Active.Tween(0.8, Now, 0.3);
        });
        script.At(0.5 + 2.0 * Hop, () =>
        {
            _gateway.SetTone(IllustrationTone.Accent, Now);
            ShowBadge(_gateway, _labels.Tokenized, IllustrationTone.Neutral, ArcIcons.Lock);
            SetStep(2, _labels.Authorize);
            Spawn(_toNetwork, Hop, lane: RequestLane, eased: true);
            _toNetwork.Active.Tween(0.8, Now, 0.3);
        });
        script.At(0.5 + 3.0 * Hop, () =>
        {
            _network.SetTone(IllustrationTone.Accent, Now);
            Spawn(_toIssuer, Hop, lane: RequestLane, eased: true);
            _toIssuer.Active.Tween(0.8, Now, 0.3);
        });
        script.At(0.5 + 4.0 * Hop, () =>
        {
            _issuer.IsBusy = true;
            _issuer.Emphasis.Tween(0.6, Now, 0.3);
            SetStep(3, _labels.Check);
        });
        script.At(3.6, Decide);
        script.At(5.5, Conclude);
        script.At(6.2, () =>
        {
            if (_approved)
            {
                SetStep(6, _labels.Settle);
                _toMerchant.ActiveTone = IllustrationTone.Success;
                _toMerchant.Active.Tween(0.9, Now, 0.3);
                Spawn(_toMerchant, 0.9, IllustrationTone.Success, eased: true, tag: 1);
            }
        });
        script.At(8.4, static () => { });
        script.Length = 8.4;
    }

    private bool IsDeclinedPayment(int index) => _declineEvery > 0 && index % _declineEvery == _declineEvery - 1;

    private void StartPayment()
    {
        for (int i = 0; i < Nodes.Count; i++)
        {
            var node = Nodes[i];
            node.SetTone(IllustrationTone.Neutral, Now);
            node.Emphasis.Tween(0.0, Now, 0.2);
            node.IsBusy = false;
            HideBadge(node);
        }
        for (int i = 0; i < Edges.Count; i++)
        {
            Edges[i].Active.Tween(0.0, Now, 0.3);
            Edges[i].ActiveTone = IllustrationTone.Accent;
        }
        _approved = !IsDeclinedPayment(_payment);
        string amount = FormatAmount(Amount);
        SetStep(0, _labels.Pay(amount, MerchantName));
        _customer.Emphasis.Tween(0.6, Now, 0.3);
        ShowBadge(_customer, amount, IllustrationTone.Neutral);
        UpdateBalance();
    }

    private void Decide()
    {
        _issuer.IsBusy = false;
        _issuer.Emphasis.Tween(0.0, Now, 0.3);
        var tone = _approved ? IllustrationTone.Success : IllustrationTone.Danger;
        _issuer.SetTone(tone, Now);
        ShowBadge(_issuer, _approved ? _labels.Approved : _labels.Declined, tone, _approved ? ArcIcons.CircleCheck : ArcIcons.CircleX, below: true);
        SetStep(4, _approved ? _labels.ApprovedStep : _labels.DeclinedStep);

        // Response retraces the route on the return lane
        Spawn(_toIssuer, Hop * 0.9, tone, reverse: true, lane: ResponseLane, eased: true);
        Spawn(_toNetwork, Hop * 0.9, tone, reverse: true, lane: ResponseLane, eased: true, delay: Hop * 0.9);
        Spawn(_toGateway, Hop * 0.9, tone, reverse: true, lane: ResponseLane, eased: true, delay: Hop * 1.8);
        _toIssuer.ActiveTone = tone;
        _toNetwork.ActiveTone = tone;
        _toGateway.ActiveTone = tone;

        _payment++;
        _lastOutcome = _approved ? PaymentOutcome.Approved : PaymentOutcome.Declined;
        PaymentCompleted?.Invoke(this, new PaymentCompletedEventArgs(_approved, Amount));
        OnPaymentCompleted?.Invoke(_lastOutcome, _balance);
    }

    private void Conclude()
    {
        var tone = _approved ? IllustrationTone.Success : IllustrationTone.Danger;
        HideBadge(_gateway);
        HideBadge(_customer);
        _customer.Emphasis.Tween(0.0, Now, 0.3);
        _checkout.SetTone(tone, Now);
        _customer.SetTone(tone, Now);
        ShowBadge(_checkout, _approved ? _labels.Paid : _labels.Failed, tone, _approved ? ArcIcons.Check : ArcIcons.X);
        SetStep(5, _approved ? _labels.Confirmed : _labels.Retry);
    }

    /// <summary>Immediately triggers an approved or declined card authorization (for interactive buttons and tests).</summary>
    public void TriggerPayment(bool approved)
    {
        _approved = approved;
        _lastOutcome = approved ? PaymentOutcome.Approved : PaymentOutcome.Declined;
        _payment++;

        var tone = approved ? IllustrationTone.Success : IllustrationTone.Danger;
        _issuer.IsBusy = false;
        _issuer.SetTone(tone, Now, !IsPoster);
        _checkout.SetTone(tone, Now, !IsPoster);
        _customer.SetTone(tone, Now, !IsPoster);
        ShowBadge(_issuer, approved ? _labels.Approved : _labels.Declined, tone, approved ? ArcIcons.CircleCheck : ArcIcons.CircleX, below: true);
        ShowBadge(_checkout, approved ? _labels.Paid : _labels.Failed, tone, approved ? ArcIcons.Check : ArcIcons.X);

        if (approved)
        {
            _balance += Amount;
            _merchant.SetTone(IllustrationTone.Success, Now, !IsPoster);
            ShowBadge(_merchant, "+" + FormatAmount(Amount), IllustrationTone.Success, below: false);
            _toMerchant.ActiveTone = IllustrationTone.Success;
            _toMerchant.Active.Tween(0.9, Now, 0.3);
            if (!IsPoster)
            {
                Spawn(_toMerchant, 0.8, IllustrationTone.Success, eased: true, tag: 0);
            }
            SetStep(6, _labels.Settle);
        }
        else
        {
            _merchant.SetTone(IllustrationTone.Neutral, Now, !IsPoster);
            HideBadge(_merchant);
            _toIssuer.ActiveTone = IllustrationTone.Danger;
            _toNetwork.ActiveTone = IllustrationTone.Danger;
            _toGateway.ActiveTone = IllustrationTone.Danger;
            if (!IsPoster)
            {
                Spawn(_toIssuer, Hop * 0.8, IllustrationTone.Danger, reverse: true, lane: ResponseLane, eased: true);
                Spawn(_toNetwork, Hop * 0.8, IllustrationTone.Danger, reverse: true, lane: ResponseLane, eased: true, delay: Hop * 0.7);
            }
            SetStep(4, _labels.DeclinedStep);
        }

        UpdateBalance();
        NotifySceneMutated();
        PaymentCompleted?.Invoke(this, new PaymentCompletedEventArgs(approved, Amount));
        OnPaymentCompleted?.Invoke(_lastOutcome, _balance);
    }

    internal override void OnPacketArrived(IllustrationEdge edge, int tag, IllustrationTone tone)
    {
        if (ReferenceEquals(edge, _toMerchant) && tag == 1)
        {
            _merchant.SetTone(IllustrationTone.Success, Now);
            ShowBadge(_merchant, "+" + FormatAmount(Amount), IllustrationTone.Success, below: false);
            _balance += Amount;
            UpdateBalance();
        }
    }

    internal override void OnRestart()
    {
        _balance = OpeningBalance;
        _payment = 0;
        _approved = true;
        _lastOutcome = PaymentOutcome.Approved;
        UpdateBalance();
    }

    internal override void ApplyPoster()
    {
        var labels = _labels;
        SetStep(0, labels.Summary);
        for (int i = 0; i < Edges.Count; i++)
        {
            Edges[i].ActiveTone = IllustrationTone.Success;
            Edges[i].Active.Jump(0.6);
        }
        _issuer.SetTone(IllustrationTone.Success, Now, animate: false);
        _checkout.SetTone(IllustrationTone.Success, Now, animate: false);
        _merchant.SetTone(IllustrationTone.Success, Now, animate: false);
        ShowBadge(_gateway, labels.Tokenized, IllustrationTone.Neutral, ArcIcons.Lock);
        ShowBadge(_issuer, labels.Approved, IllustrationTone.Success, ArcIcons.CircleCheck, below: true);
        ShowBadge(_checkout, labels.Paid, IllustrationTone.Success, ArcIcons.Check);
        ShowBadge(_customer, FormatAmount(Amount), IllustrationTone.Neutral);
        _balance = OpeningBalance + Amount;
        UpdateBalance();
    }

    internal override void OnSceneClick(Point scenePoint, IllustrationNode? hitNode)
    {
        if (hitNode is null) return;
        if (ReferenceEquals(hitNode, _customer) || ReferenceEquals(hitNode, _checkout))
        {
            SetStep(0, _labels.Pay(FormatAmount(Amount), MerchantName));
        }
        else if (ReferenceEquals(hitNode, _gateway))
        {
            SetStep(1, _labels.Tokenize);
            ShowBadge(_gateway, _labels.Tokenized, IllustrationTone.Neutral, ArcIcons.Lock);
        }
        else if (ReferenceEquals(hitNode, _network))
        {
            SetStep(2, _labels.Authorize);
        }
        else if (ReferenceEquals(hitNode, _issuer))
        {
            SetStep(3, _labels.Check);
        }
        else if (ReferenceEquals(hitNode, _merchant))
        {
            SetStep(6, _labels.Settle);
        }
        NotifySceneMutated();
    }

    private void UpdateBalance()
    {
        _balanceLabel.Text = _labels.Balance(FormatAmount(_balance));
        InvalidateBadgeSurface();
    }

    /// <summary>Formats "$42.00", "€42.00", "¥42", or "CHF 42.00" (handles ISO codes and currency symbols).</summary>
    public string FormatAmount(decimal amount)
    {
        string raw = string.IsNullOrWhiteSpace(Currency) ? "USD" : Currency.Trim();
        string code = raw.ToUpperInvariant();
        var (symbol, decimals) = code switch
        {
            "USD" or "$" => ("$", 2),
            "EUR" or "€" => ("€", 2),
            "GBP" or "£" => ("£", 2),
            "JPY" => ("¥", 0),
            "CNY" or "¥" => ("¥", 2),
            "INR" or "₹" => ("₹", 2),
            "KRW" or "₩" => ("₩", 0),
            _ => (code + " ", 2),
        };
        return symbol + amount.ToString("N" + decimals, CultureInfo.InvariantCulture);
    }
}
