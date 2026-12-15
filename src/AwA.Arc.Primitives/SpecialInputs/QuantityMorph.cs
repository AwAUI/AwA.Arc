using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Reason a press on <see cref="QuantityMorph"/> was refused.</summary>
public enum QuantityRefuseReason
{
    /// <summary>Pressed minus while already at <see cref="QuantityMorph.Min"/> with <see cref="QuantityMorph.Removable"/> set to false.</summary>
    Min,
    /// <summary>Pressed plus while already at <see cref="QuantityMorph.Max"/>.</summary>
    Max,
}

/// <summary>
/// An Add button that morphs into a quantity stepper while keeping its trailing <c>+</c> icon anchored in place.
/// Digits roll on odometer wheels, minus morphs into a danger-tinted remove icon at the minimum,
/// reaching zero folds back into Add, and presses past limits bounce with a stiff-spring refusal impulse and floating note.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Motion timers are disposed in Component.OnUnmount.")]
public sealed partial class QuantityMorph : Component
{
    private static readonly SpringSpec s_openWidthSpring = ArcMotionPresets.Morph;
    private static readonly SpringSpec s_closeWidthSpring = SpringSpec.FromVisual(0.28, 0.0); // critically damped close
    private static readonly SpringSpec s_refuseSpring = SpringSpec.FromPhysical(520.0, 26.0);
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private State<int>? _uncontrolled;
    private readonly State<string?> _noteText = new((string?)null);
    private readonly State<string> _announcement = new("");
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _pillRef = new();
    private readonly Ref<Element> _valueWrapRef = new();
    private readonly Ref<Element> _addBtnRef = new();
    private readonly Ref<Element> _spinRef = new();

    private bool _lastExpanded;
    private bool _hasLastExpanded;
    private bool _pendingFocusSpin;
    private bool _pendingFocusAdd;

    // Imperative spring animation states (zero per-frame VDOM rebuilds!)
    private double _widthCurrent;
    private double _widthTarget;
    private double _widthVel;
    private bool _widthAnimating;

    private double _shakeX;
    private double _shakeVel;
    private bool _shakeAnimating;

    private IDisposable? _animTimer;
    private IDisposable? _noteTimer;
    private TimeSpan _lastFrameClock;
    private bool _hasFrameClock;

    /// <summary>Controlled quantity (0 shows the collapsed Add button).</summary>
    public int? Value { get; set; }

    /// <summary>Initial quantity when uncontrolled (default 0).</summary>
    public int DefaultValue { get; set; }

    /// <summary>Called whenever the quantity changes, including 0 when removed.</summary>
    public Action<int>? ValueChanged { get; set; }

    /// <summary>Smallest active quantity in the cart (default 1). Add jumps directly to Min.</summary>
    public int Min { get; set; } = 1;

    /// <summary>Largest allowed quantity (default 10). The value slot reserves width for this many digits.</summary>
    public int Max { get; set; } = 10;

    /// <summary>Amount each press adds or removes (default 1; PageUp/PageDown moves 5 steps).</summary>
    public int Step { get; set; } = 1;

    /// <summary>Whether pressing minus at <see cref="Min"/> removes the item back to 0 (default true).</summary>
    public bool Removable { get; set; } = true;

    /// <summary>Product name used in accessible labels and live-region announcements.</summary>
    public string? Name { get; set; }

    /// <summary>Label on the collapsed button (default <c>"Add"</c>).</summary>
    public string AddLabel { get; set; } = "Add";

    /// <summary>Custom note text shown above the pill when a press is refused.</summary>
    public Func<QuantityRefuseReason, int, string>? LimitMessage { get; set; }

    /// <summary>Called when a press past <see cref="Min"/> or <see cref="Max"/> is refused.</summary>
    public Action<QuantityRefuseReason>? OnRefuse { get; set; }

    /// <summary>Control height: Small (36px) or Medium (44px). Default <see cref="ControlSize.Medium"/>.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables every control.</summary>
    public bool Disabled { get; set; }

    /// <summary>Optional per-instance motion level override.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional inline CSS styles merged onto the root element.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Inspection hooks for tests
    internal bool IsAnimating => _widthAnimating || _shakeAnimating;
    internal string? ActiveNote => _noteText.Peek();

    protected override void OnUnmount()
    {
        StopAnimLoop();
        _noteTimer?.Dispose();
        _noteTimer = null;
    }

    protected override Node Build()
    {
        int min = Math.Max(1, Min);
        int max = Math.Max(min, Max);
        int step = Math.Max(1, Step);
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;

        if (Value is null && _uncontrolled is null)
        {
            int init = DefaultValue <= 0 ? 0 : Math.Clamp(DefaultValue, min, max);
            if (!Removable && init == 0) init = min;
            _uncontrolled = new(init);
        }

        int current = Value is int controlled
            ? (controlled <= 0 ? (Removable ? 0 : min) : Math.Clamp(controlled, min, max))
            : _uncontrolled!.Value;

        bool expanded = current > 0 || !Removable;
        bool isSmall = Size == ControlSize.Small;
        int heightPx = isSmall ? 36 : 44;
        int cellPx = isSmall ? 34 : 40;
        int maxDigits = max.ToString(CultureInfo.InvariantCulture).Length;
        double slotWidthPx = Math.Max(26.0, maxDigits * (isSmall ? 11.0 : 13.0) + 10.0);
        double collapsedWidthPx = Math.Max(isSmall ? 76.0 : 88.0, (AddLabel?.Length ?? 3) * (isSmall ? 8.0 : 9.0) + cellPx + 20.0);
        double expandedWidthPx = cellPx * 2 + slotWidthPx + 8.0;

        UseEffect(() =>
        {
            if (!_hasLastExpanded)
            {
                _hasLastExpanded = true;
                _lastExpanded = expanded;
                _widthCurrent = expanded ? expandedWidthPx : collapsedWidthPx;
                _widthTarget = _widthCurrent;
            }
            else if (_lastExpanded != expanded)
            {
                _lastExpanded = expanded;
                if (motion == ArcMotionLevel.Full)
                {
                    if (!_widthAnimating)
                    {
                        _widthCurrent = expanded ? collapsedWidthPx : expandedWidthPx;
                    }
                    _widthTarget = expanded ? expandedWidthPx : collapsedWidthPx;
                    _widthAnimating = true;
                    EnsureAnimLoop();
                }
                else
                {
                    _widthCurrent = expanded ? expandedWidthPx : collapsedWidthPx;
                    _widthTarget = _widthCurrent;
                    _widthAnimating = false;
                    _pillRef.Current?.SetStyleOverride("width", null);
                }
            }

            if (_pendingFocusSpin)
            {
                _pendingFocusSpin = false;
                _spinRef.Current?.Focus();
            }
            else if (_pendingFocusAdd)
            {
                _pendingFocusAdd = false;
                _addBtnRef.Current?.Focus();
            }

            return null;
        });

        string itemSuffix = string.IsNullOrWhiteSpace(Name) ? "" : $" {Name}";
        bool atMin = current <= min;
        bool atMax = current >= max;
        bool showTrash = Removable && atMin;

        var pillChildren = new NodeList();

        if (!expanded)
        {
            // Collapsed "Add +" button with the plus pinned to the trailing edge
            var addBtn = new UIButton
            {
                Ref = _addBtnRef,
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex h-full w-full items-center justify-end gap-1.5 rounded-full pl-3.5 pr-1 text-sm font-medium text-foreground cursor-pointer outline-none select-none transition-colors hover:bg-surface-muted/80 active:bg-surface-muted",
                    Disabled ? "opacity-50 pointer-events-none" : null),
                OnClick = _ => HandleAdd(min, max, itemSuffix),
                Children =
                [
                    new Span(string.IsNullOrEmpty(AddLabel) ? "Add" : AddLabel)
                    {
                        Class = isSmall ? "text-[13px] font-medium leading-none" : "text-sm font-medium leading-none",
                    },
                    new Span
                    {
                        Class = ArcParts.Cn(
                            "inline-flex items-center justify-center rounded-full bg-surface-muted text-foreground",
                            isSmall ? "size-[28px]" : "size-[34px]"),
                        Children = [ArcParts.Glyph(ArcIcons.Plus, isSmall ? "size-3.5" : "size-4")],
                    },
                ],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-quantity-add";
            addBtn.Attributes["aria-label"] = $"Add{itemSuffix}";
            pillChildren.Add(addBtn);
        }
        else
        {
            // Expanded stepper: [Minus/Trash] [Rolling Qty] [Plus (anchored trailing edge)]
            var minusIcon = showTrash
                ? ArcParts.Glyph(ArcIcons.Trash2, isSmall ? "size-3.5 text-danger" : "size-4 text-danger")
                : ArcParts.Glyph(ArcIcons.Minus, isSmall ? "size-3.5 text-foreground" : "size-4 text-foreground");

            var minusBtn = new UIButton
            {
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex items-center justify-center rounded-full cursor-pointer outline-none select-none transition-colors",
                    isSmall ? "size-[30px]" : "size-[36px]",
                    showTrash ? "hover:bg-danger/10 active:bg-danger/15" : "hover:bg-surface-muted active:bg-surface-strong",
                    ArcParts.Cn((!Removable && atMin) ? "text-muted opacity-55" : null, Disabled ? "opacity-40 pointer-events-none" : null)),
                OnClick = _ => HandleStep(-step, min, max, itemSuffix),
                Children =
                [
                    motion == ArcMotionLevel.Off
                        ? minusIcon
                        : new ArcBlurSwap
                        {
                            ContentKey = showTrash ? "trash" : "minus",
                            Mode = ArcSwapMode.Pop,
                            Class = "inline-flex items-center justify-center",
                            Content = minusIcon,
                        },
                ],
            };
            minusBtn.Attributes["type"] = "button";
            minusBtn.Attributes["tabindex"] = "-1";
            minusBtn.Attributes["data-slot"] = "arc-quantity-minus";
            minusBtn.Attributes["data-action"] = showTrash ? "remove" : "decrease";
            minusBtn.Attributes["aria-label"] = showTrash ? $"Remove{itemSuffix}" : $"Decrease{itemSuffix}";
            if (!Removable && atMin) minusBtn.Attributes["aria-disabled"] = "true";

            string qtyText = current.ToString(CultureInfo.InvariantCulture);
            Node digitNode = motion == ArcMotionLevel.Full
                ? new ArcRollingDigits { Text = qtyText, Class = isSmall ? "text-[13px] font-semibold text-foreground" : "text-sm font-semibold text-foreground" }
                : new Span(qtyText) { Class = isSmall ? "text-[13px] font-semibold tabular-nums text-foreground" : "text-sm font-semibold tabular-nums text-foreground" };

            var spinSlot = new Div
            {
                Ref = _spinRef,
                Class = "inline-flex items-center justify-center outline-none select-none rounded-md focus-visible:ring-2 focus-visible:ring-accent/40",
                Style = $"min-width: {slotWidthPx.ToString("0.#", CultureInfo.InvariantCulture)}px;",
                OnKeyDown = e => HandleSpinKeyDown(e, min, max, step, itemSuffix),
                Children =
                [
                    new Span
                    {
                        Ref = _valueWrapRef,
                        Class = "inline-flex items-center justify-center",
                        Children = [digitNode],
                    },
                ],
            };
            spinSlot.Attributes["role"] = "spinbutton";
            spinSlot.Attributes["tabindex"] = Disabled ? "-1" : "0";
            spinSlot.Attributes["aria-valuenow"] = qtyText;
            spinSlot.Attributes["aria-valuemin"] = min.ToString(CultureInfo.InvariantCulture);
            spinSlot.Attributes["aria-valuemax"] = max.ToString(CultureInfo.InvariantCulture);
            spinSlot.Attributes["aria-label"] = string.IsNullOrWhiteSpace(Name) ? "Quantity" : $"{Name} quantity";
            spinSlot.Attributes["data-slot"] = "arc-quantity-value";

            var plusBtn = new UIButton
            {
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex items-center justify-center rounded-full cursor-pointer outline-none select-none transition-colors",
                    isSmall ? "size-[30px]" : "size-[36px]",
                    atMax ? "text-muted opacity-55 hover:bg-surface-muted/60" : "text-foreground hover:bg-surface-muted active:bg-surface-strong",
                    Disabled ? "opacity-40 pointer-events-none" : null),
                OnClick = _ => HandleStep(step, min, max, itemSuffix),
                Children = [ArcParts.Glyph(ArcIcons.Plus, isSmall ? "size-3.5" : "size-4")],
            };
            plusBtn.Attributes["type"] = "button";
            plusBtn.Attributes["tabindex"] = "-1";
            plusBtn.Attributes["data-slot"] = "arc-quantity-plus";
            plusBtn.Attributes["aria-label"] = $"Increase{itemSuffix}";
            if (atMax) plusBtn.Attributes["aria-disabled"] = "true";

            pillChildren.Add(minusBtn);
            pillChildren.Add(spinSlot);
            pillChildren.Add(plusBtn);
        }

        var pill = new Div
        {
            Ref = _pillRef,
            Class = ArcParts.Cn(
                "inline-flex items-center justify-between overflow-hidden rounded-full border border-border bg-surface shadow-resting transition-colors",
                expanded ? "px-1" : "p-0",
                Disabled ? "opacity-60" : null),
            Style = $"height: {heightPx}px;",
            Children = pillChildren,
        };
        pill.Attributes["data-slot"] = "arc-quantity-pill";
        pill.Attributes["data-state"] = expanded ? "open" : "closed";

        var rootChildren = new NodeList { pill };

        // Floating limit note above the trailing edge (never pushes layout)
        string? note = _noteText.Value;
        if (!string.IsNullOrEmpty(note))
        {
            var noteEl = new Div
            {
                Class = "pointer-events-none absolute right-0 -top-8 z-20 whitespace-nowrap rounded-full border border-border bg-foreground px-2.5 py-1 text-[11px] font-medium text-background shadow-floating",
                Children = [new UIText(note)],
            };
            noteEl.Attributes["data-slot"] = "arc-quantity-note";
            noteEl.Attributes["aria-hidden"] = "true";
            rootChildren.Add(noteEl);
        }

        // Polite live region for screen readers
        var live = new Span(_announcement.Value)
        {
            Class = "sr-only",
        };
        live.Attributes["aria-live"] = "polite";
        live.Attributes["aria-atomic"] = "true";
        rootChildren.Add(live);

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = rootChildren },
            "arc-quantity-morph",
            "relative inline-flex items-center justify-end",
            Class,
            Rest);

        root.Attributes["role"] = "group";
        if (!string.IsNullOrWhiteSpace(Name)) root.Attributes["aria-label"] = Name;
        if (!string.IsNullOrEmpty(Style))
        {
            root.Style = Style;
        }
        return root;
    }

    private void HandleAdd(int min, int max, string itemSuffix)
    {
        if (Disabled) return;
        bool hadFocus = IsFocusInside();
        int target = Math.Clamp(min, 1, max);
        CommitValue(target, $"Added{itemSuffix}, quantity {target}");
        if (hadFocus) _pendingFocusSpin = true;
    }

    private void HandleStep(int delta, int min, int max, string itemSuffix)
    {
        if (Disabled) return;
        int cur = GetCurrentValue(min, max);
        int rawNext = cur + delta;

        if (delta > 0 && cur >= max)
        {
            TriggerRefusal(QuantityRefuseReason.Max, max, +1);
            return;
        }

        if (delta < 0)
        {
            if (cur <= min)
            {
                if (Removable)
                {
                    bool hadFocus = IsFocusInside();
                    CommitValue(0, $"Removed{itemSuffix}");
                    if (hadFocus) _pendingFocusAdd = true;
                }
                else
                {
                    TriggerRefusal(QuantityRefuseReason.Min, min, -1);
                }
                return;
            }
            int clampedDown = Math.Max(min, rawNext);
            CommitValue(clampedDown, $"{Name ?? "Quantity"} {clampedDown}");
            return;
        }

        int clampedUp = Math.Min(max, rawNext);
        CommitValue(clampedUp, $"{Name ?? "Quantity"} {clampedUp}");
    }

    private void HandleSpinKeyDown(KeyEvent e, int min, int max, int step, string itemSuffix)
    {
        if (Disabled) return;
        switch (e.Key)
        {
            case "ArrowUp":
            case "ArrowRight":
                e.PreventDefault();
                HandleStep(step, min, max, itemSuffix);
                break;
            case "ArrowDown":
            case "ArrowLeft":
                e.PreventDefault();
                HandleStep(-step, min, max, itemSuffix);
                break;
            case "PageUp":
                e.PreventDefault();
                HandleStep(step * 5, min, max, itemSuffix);
                break;
            case "PageDown":
                e.PreventDefault();
                HandleStep(-step * 5, min, max, itemSuffix);
                break;
            case "Home":
                e.PreventDefault();
                CommitValue(min, $"{Name ?? "Quantity"} {min}");
                break;
            case "End":
                e.PreventDefault();
                CommitValue(max, $"{Name ?? "Quantity"} {max}");
                break;
            case "Delete":
            case "Backspace":
                e.PreventDefault();
                if (Removable)
                {
                    CommitValue(0, $"Removed{itemSuffix}");
                    _pendingFocusAdd = true;
                }
                else
                {
                    TriggerRefusal(QuantityRefuseReason.Min, min, -1);
                }
                break;
        }
    }

    private int GetCurrentValue(int min, int max)
    {
        if (Value is int controlled)
        {
            return controlled <= 0 ? (Removable ? 0 : min) : Math.Clamp(controlled, min, max);
        }
        return _uncontrolled!.Peek();
    }

    private void CommitValue(int next, string announcement)
    {
        if (Value is null)
        {
            _uncontrolled!.Value = next;
        }
        _announcement.Value = announcement;
        if (_noteText.Peek() is not null)
        {
            _noteText.Value = null;
            _noteTimer?.Dispose();
            _noteTimer = null;
        }
        ValueChanged?.Invoke(next);
    }

    private void TriggerRefusal(QuantityRefuseReason reason, int limit, int direction)
    {
        string msg = LimitMessage?.Invoke(reason, limit)
            ?? (reason == QuantityRefuseReason.Max ? $"Limit {limit} per order" : $"Minimum {limit}");

        _noteText.Value = msg;
        _announcement.Value = msg;
        OnRefuse?.Invoke(reason);

        _noteTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _noteTimer = clock.Schedule(TimeSpan.FromMilliseconds(1800), () =>
            {
                _noteTimer = null;
                _noteText.Value = null;
            });
        }

        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            // Stiff-spring velocity impulse toward the wall they hit
            _shakeVel = direction * 145.0;
            _shakeAnimating = true;
            EnsureAnimLoop();
        }
    }

    private bool IsFocusInside()
    {
        if (_rootRef.Current is not { } rootEl || Root is null) return false;
        var focused = Root.FocusManager.FocusedElement;
        return focused is not null && rootEl.IsInclusiveAncestorOf(focused);
    }

    private void EnsureAnimLoop()
    {
        if (_animTimer is not null || Root?.Clock is not { } clock) return;
        _lastFrameClock = clock.Now;
        _hasFrameClock = true;
        _animTimer = clock.Schedule(s_frameStep, OnAnimTick);
    }

    private void StopAnimLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasFrameClock = false;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (Root?.Clock is not { } clock)
        {
            StopAnimLoop();
            return;
        }

        double dt = _hasFrameClock ? (clock.Now - _lastFrameClock).TotalSeconds : 0.016;
        _lastFrameClock = clock.Now;
        _hasFrameClock = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        if (_widthAnimating)
        {
            var spec = _lastExpanded ? s_openWidthSpring : s_closeWidthSpring;
            double x0 = _widthCurrent - _widthTarget;
            var (x, v) = SpringSolver.Evaluate(spec, x0, _widthVel, dt);
            _widthCurrent = _widthTarget + x;
            _widthVel = v;

            if (Math.Abs(x) < 0.35 && Math.Abs(v) < 1.5)
            {
                _widthCurrent = _widthTarget;
                _widthVel = 0;
                _widthAnimating = false;
                _pillRef.Current?.SetStyleOverride("width", null);
            }
            else
            {
                _pillRef.Current?.SetStyleOverride("width", $"{_widthCurrent.ToString("0.##", CultureInfo.InvariantCulture)}px");
            }
        }

        if (_shakeAnimating)
        {
            var (x, v) = SpringSolver.Evaluate(s_refuseSpring, _shakeX, _shakeVel, dt);
            _shakeX = x;
            _shakeVel = v;

            if (Math.Abs(x) < 0.12 && Math.Abs(v) < 0.8)
            {
                _shakeX = 0;
                _shakeVel = 0;
                _shakeAnimating = false;
                _valueWrapRef.Current?.SetStyleOverride("transform", null);
            }
            else
            {
                _valueWrapRef.Current?.SetStyleOverride("transform", $"translateX({_shakeX.ToString("0.##", CultureInfo.InvariantCulture)}px)");
            }
        }

        if (_widthAnimating || _shakeAnimating)
        {
            _animTimer = clock.Schedule(s_frameStep, OnAnimTick);
        }
        else
        {
            _hasFrameClock = false;
        }
    }
}
