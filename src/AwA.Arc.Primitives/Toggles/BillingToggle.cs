using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Css.Values;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Billing cadence for <see cref="BillingToggle"/>.</summary>
public enum BillingPeriod
{
    Monthly,
    Annual,
}

/// <summary>
/// Monthly/Annual billing cadence pill toggle with an optional savings badge chip.
/// </summary>
public sealed partial class BillingToggle : Component
{
    private const string OptionBaseClass =
        "relative z-10 inline-flex min-h-[34px] items-center justify-center gap-2 rounded-pill px-3.5 text-sm font-medium whitespace-nowrap transition-colors outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring " +
        "disabled:pointer-events-none disabled:opacity-45 " +
        "data-[state=active]:text-foreground data-[state=active]:cursor-default " +
        "data-[state=inactive]:bg-transparent data-[state=inactive]:text-muted data-[state=inactive]:hover:text-secondary";

    private const string OptionFallbackActiveClass =
        "data-[state=active]:bg-surface data-[state=active]:shadow-thumb";

    private ControllableState<BillingPeriod> _period => field ??= new();
    private Ref<Element> _trackRef => field ??= new();
    private Ref<Element> _monthlyRef => field ??= new();
    private Ref<Element> _annualRef => field ??= new();
    private Ref<Element> _thumbRef => field ??= new();
    private State<(float Left, float Width, bool Ready)> _thumb => field ??= new((0f, 0f, false));
    private float _appliedLeft;
    private float _appliedWidth;
    private float _lastTrackWidth = float.NaN;
    private float _lastItemRelLeft = float.NaN;
    private float _lastItemWidth = float.NaN;
    private bool _lastMeasuredAnnual;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public BillingPeriod? Period { get; set; }
    public BillingPeriod DefaultPeriod { get; set; } = BillingPeriod.Monthly;
    public Action<BillingPeriod>? PeriodChanged { get; set; }
    public string MonthlyLabel { get; set; } = "Monthly";
    public string AnnualLabel { get; set; } = "Annual";
    public string? SavingsBadge { get; set; } = "Save 20%";
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        BillingPeriod current = _period.Sync(Period, DefaultPeriod, PeriodChanged);
        bool isMonthly = current == BillingPeriod.Monthly;
        bool isAnnual = current == BillingPeriod.Annual;
        var thumb = _thumb.Value;
        string optionClass = thumb.Ready
            ? OptionBaseClass
            : ArcParts.Cn(OptionBaseClass, OptionFallbackActiveClass);

        var monthlyButton = new UIButton
        {
            Ref = _monthlyRef,
            Role = Role.Radio,
            Disabled = Disabled,
            Class = optionClass,
            OnClick = e =>
            {
                if (!e.DefaultPrevented && !Disabled)
                {
                    _period.Set(BillingPeriod.Monthly);
                }
            },
            Children = [new UIText(MonthlyLabel)],
        };
        monthlyButton.Attributes["type"] = "button";
        monthlyButton.Attributes["data-slot"] = "arc-billing-option";
        monthlyButton.Attributes["data-state"] = isMonthly ? "active" : "inactive";
        monthlyButton.Attributes["aria-checked"] = isMonthly ? "true" : "false";

        var annualChildren = new NodeList { new UIText(AnnualLabel) };
        if (!string.IsNullOrEmpty(SavingsBadge))
        {
            var badge = new Div
            {
                Class = ArcParts.Cn(
                    "rounded-pill px-2 py-0.5 text-[11px] font-medium leading-none transition-colors duration-[240ms]",
                    isAnnual
                        ? "bg-success-subtle text-success"
                        : "bg-foreground/[0.06] text-secondary"),
                Children = [new UIText(SavingsBadge)],
            };
            badge.Attributes["data-slot"] = "arc-billing-savings";
            annualChildren.Add(badge);
        }

        var annualButton = new UIButton
        {
            Ref = _annualRef,
            Role = Role.Radio,
            Disabled = Disabled,
            Class = optionClass,
            OnClick = e =>
            {
                if (!e.DefaultPrevented && !Disabled)
                {
                    _period.Set(BillingPeriod.Annual);
                }
            },
            Children = annualChildren,
        };
        annualButton.Attributes["type"] = "button";
        annualButton.Attributes["data-slot"] = "arc-billing-option";
        annualButton.Attributes["data-state"] = isAnnual ? "active" : "inactive";
        annualButton.Attributes["aria-checked"] = isAnnual ? "true" : "false";

        var trackChildren = new NodeList { monthlyButton, annualButton };
        if (thumb.Ready)
        {
            float left = _appliedWidth > 0f ? _appliedLeft : thumb.Left;
            float width = _appliedWidth > 0f ? _appliedWidth : thumb.Width;
            var slidingThumb = new Span
            {
                Key = "__arc-billing-thumb",
                Ref = _thumbRef,
                Class = "pointer-events-none absolute top-[3px] bottom-[3px] left-0 z-0 rounded-pill border border-border-subtle/80 bg-surface-raised shadow-thumb",
                Style = string.Concat(
                    "transform: translateX(",
                    left.ToString("0.##", CultureInfo.InvariantCulture),
                    "px) translateY(0px); width: ",
                    width.ToString("0.##", CultureInfo.InvariantCulture),
                    "px;"),
            };
            slidingThumb.Attributes["aria-hidden"] = "true";
            slidingThumb.Attributes["data-slot"] = "arc-billing-thumb";
            trackChildren.Add(slidingThumb);
        }

        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;
                if (_trackRef.Current is not { IsAttached: true } trackEl) return;
                var activeRef = isAnnual ? _annualRef : _monthlyRef;
                if (activeRef.Current is not { IsAttached: true } itemEl) return;

                var trackRect = trackEl.BoundingRect;
                var itemRect = itemEl.BoundingRect;
                if (!trackRect.IsFinite || !itemRect.IsFinite || itemRect.Width <= 0f) return;

                float relLeft = itemRect.Left - trackRect.Left;
                if (_lastMeasuredAnnual == isAnnual
                    && _thumb.Peek().Ready
                    && Math.Abs(_lastTrackWidth - trackRect.Width) <= 0.25f
                    && Math.Abs(_lastItemRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastItemWidth - itemRect.Width) <= 0.25f)
                {
                    return;
                }
                _lastMeasuredAnnual = isAnnual;
                _lastTrackWidth = trackRect.Width;
                _lastItemRelLeft = relLeft;
                _lastItemWidth = itemRect.Width;

                float borderLeft = trackEl.ComputedStyle is { } cs
                    && cs.BorderLeftStyle is not (CssLineStyle.None or CssLineStyle.Hidden)
                    ? cs.BorderLeftWidth
                    : 0f;
                float left = relLeft - borderLeft;
                float width = itemRect.Width;
                _appliedLeft = left;
                _appliedWidth = width;
                var prev = _thumb.Peek();
                if (prev.Ready && _thumbRef.Current is { IsAttached: true } thumbEl)
                {
                    thumbEl.SetStyleOverrides([
                        new("transform", FormattableString.Invariant($"translateX({left:0.##}px) translateY(0px)")),
                        new("width", FormattableString.Invariant($"{width:0.##}px")),
                    ]);
                    return;
                }
                if (!prev.Ready || Math.Abs(prev.Left - left) > 0.5f || Math.Abs(prev.Width - width) > 0.5f)
                {
                    _thumb.Value = (left, width, true);
                }
            }

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => Measure();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(Measure);
                Measure();
                return () => root.LayoutCompleted -= onLayout;
            }

            Measure();
            return null;
        }, current, MonthlyLabel, AnnualLabel, SavingsBadge);

        var root = ArcParts.Style(
            new Div { Ref = _trackRef, Children = trackChildren },
            "arc-billing-toggle",
            "relative isolate inline-flex w-fit items-center gap-0.5 rounded-pill border border-border bg-surface-muted p-[3px]",
            Class,
            Rest);
        root.Attributes["role"] = "radiogroup";
        root.Attributes["aria-label"] ??= "Billing period";
        root.Attributes["data-period"] = isAnnual ? "annual" : "monthly";
        return root;
    }
}
