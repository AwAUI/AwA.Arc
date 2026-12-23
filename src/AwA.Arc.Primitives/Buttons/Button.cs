using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Visual hierarchy of an Arc <see cref="Button"/>.</summary>
public enum ButtonVariant
{
    Primary,
    Secondary,
    Ghost,
    Danger,
    Text,
}

/// <summary>
/// Arc tactile button with asymmetric P1 press/release spring scale (120ms standard down, Snappy/CSS spring release),
/// P2 BlurSwap + P5 SpringWidth label morphing, width-preserving loading spinner, and <c>AsChild</c> slot support.
/// </summary>
public sealed partial class Button : SlottableComponent
{
    private static readonly Cva<ButtonVariant, ControlSize> Variants = new(
        "arc-btn relative inline-flex shrink-0 items-center justify-center rounded-control border font-medium whitespace-nowrap outline-none select-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "[&_svg]:pointer-events-none [&_svg]:shrink-0",
        new Dictionary<ButtonVariant, string>
        {
            [ButtonVariant.Primary] =
                "bg-foreground text-background border-foreground hover:opacity-[0.91] hover:shadow-resting active:opacity-[0.84] disabled:opacity-[0.52]",
            [ButtonVariant.Secondary] =
                "bg-surface text-foreground border-border hover:bg-surface-muted hover:shadow-resting " +
                "disabled:bg-surface-muted disabled:text-muted disabled:border-border",
            [ButtonVariant.Ghost] =
                "bg-transparent text-secondary border-transparent hover:bg-surface-muted hover:text-foreground " +
                "disabled:text-muted",
            [ButtonVariant.Danger] =
                "bg-surface text-danger border-border hover:border-danger hover:bg-surface-muted " +
                "disabled:bg-surface-muted disabled:border-border disabled:text-[var(--arc-danger-disabled)]",
            [ButtonVariant.Text] =
                "bg-transparent text-secondary border-0 min-h-0 p-0 hover:text-foreground active:opacity-[0.84] disabled:text-muted",
        },
        new Dictionary<ControlSize, string>
        {
            [ControlSize.Small] = "min-h-[var(--arc-control-sm)] px-[var(--arc-btn-px-sm)] text-[13px] gap-1.5 [&_svg:not([class*='size-'])]:size-3.5",
            [ControlSize.Medium] = "min-h-[var(--arc-control-md)] px-[var(--arc-btn-px-md)] text-sm gap-2 [&_svg:not([class*='size-'])]:size-4",
            [ControlSize.Large] = "min-h-[var(--arc-control-lg)] px-[var(--arc-btn-px-lg)] text-[15px] gap-2.5 [&_svg:not([class*='size-'])]:size-5",
        },
        new (Func<ButtonVariant, ControlSize, bool>, string)[]
        {
            ((variant, _) => variant == ButtonVariant.Text, "min-h-0 px-0 py-0"),
        });

    private Ref<Element> _internalRef => field ??= new();
    private State<string?> _widthTier => field ??= new((string?)null);
    private State<bool> _spinnerExiting => field ??= new(false);
    private bool _wasLoading;
    private bool _spinnerUsed;
    private IDisposable? _spinnerExitTimer;
    private ElementNode? _slot;

    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool IsLoading { get; set; }
    public bool IsPressScaleEnabled { get; set; } = true;
    public bool Disabled { get; set; }
    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _spinnerExitTimer?.Dispose();
        _spinnerExitTimer = null;
    }

    protected override Node Build()
    {
        bool loading = IsLoading;
        bool disabled = Disabled;
        var motion = ArcThemeManager.MotionLevel;
        var effectiveRef = Ref ?? _internalRef;
        string? widthTier = _widthTier.Value;

        UseEffect(() =>
        {
            if (IsPressScaleEnabled)
            {
                Root?.RequestAfterLayout(() =>
                {
                    if (IsMounted) UpdateWidthTier(effectiveRef);
                });
            }
            return null;
        }, effectiveRef, Size, Class, AsChild, IsPressScaleEnabled);

        UseEffect(() =>
        {
            bool prevLoading = _wasLoading;
            _wasLoading = loading;

            if (loading)
            {
                _spinnerExitTimer?.Dispose();
                _spinnerExitTimer = null;
                if (_spinnerExiting.Peek())
                {
                    _spinnerExiting.Value = false;
                }
                return null;
            }

            if (prevLoading && motion != ArcMotionLevel.Off && Root?.Clock is { } clock)
            {
                _spinnerExitTimer?.Dispose();
                _spinnerExiting.Value = true;
                _spinnerExitTimer = clock.Schedule(TimeSpan.FromMilliseconds(150), () =>
                {
                    _spinnerExitTimer = null;
                    if (IsMounted) _spinnerExiting.Value = false;
                });
            }
            else if (_spinnerExiting.Peek())
            {
                _spinnerExitTimer?.Dispose();
                _spinnerExitTimer = null;
                _spinnerExiting.Value = false;
            }

            return null;
        }, loading, motion);

        bool isStartingSpinnerExit = _wasLoading && !loading && motion != ArcMotionLevel.Off;
        bool showSpinner = loading || isStartingSpinnerExit;
        if (showSpinner || _spinnerUsed)
        {
            // Read the exit state in every build once a spinner has been shown: the exit timer's write has to
            // rebuild this button, or the faded-out spinner stays mounted
            _spinnerUsed = true;
            showSpinner |= _spinnerExiting.Value;
        }

        NodeList children = AsChild ? (Children ?? new NodeList()) : BuildChildren(loading, showSpinner, motion);

        var button = new UIButton
        {
            Disabled = disabled,
            Ref = effectiveRef,
            OnClick = loading ? SwallowClick : OnClick,
            Children = children,
        };
        button.Attributes["type"] = "button";
        if (Rest is { Count: > 0 })
        {
            button.MergeAttributes(Rest);
        }
        string baseVariant = Variants.Of(Variant, Size);
        string? extraClass = button.Class.Text;
        string? stateClass = disabled
            ? (loading ? "cursor-progress" : "cursor-not-allowed")
            : (loading ? "cursor-progress" : null);
        button.Class = string.IsNullOrEmpty(stateClass) && string.IsNullOrEmpty(extraClass) && string.IsNullOrEmpty(Class)
            ? baseVariant
            : ArcParts.Cn(baseVariant, stateClass, extraClass, Class);
        button.Attributes["data-slot"] = "arc-button";
        button.Attributes["data-variant"] = VariantName(Variant);
        button.Attributes["data-size"] = SizeName(Size);
        button.Attributes["data-press-scale"] = IsPressScaleEnabled && !loading ? "true" : "false";
        button.Attributes["data-width-tier"] = widthTier;
        button.Attributes["aria-busy"] = loading ? "true" : null;
        button.Attributes["aria-disabled"] = loading && !disabled ? "true" : null;
        button.Attributes["data-loading"] = loading ? "true" : null;
        button.Attributes["data-disabled"] = disabled ? "" : null;

        bool mergedSlot = false;
        Node node = button;
        if (AsChild)
        {
            node = Slot.Merge(button, Slot.SingleChild(Children));
            mergedSlot = true;
        }
        if (_slot is not null && node is not Fragment)
        {
            node = Slot.Merge(_slot, node);
            mergedSlot = true;
        }
        if (mergedSlot && node is ElementNode element)
        {
            element.Class = TailwindMerge.Cn(element.Class.Text);
        }
        return node;
    }

    private void UpdateWidthTier(Ref<Element> targetRef)
    {
        Element? el = targetRef.Current;
        if (el is null)
        {
            var roots = GetRootElements();
            if (roots.Count > 0)
            {
                el = roots[0];
            }
        }
        if (el is null)
        {
            return;
        }

        float width = el.BoundingRect.Width;
        if (width <= 0f)
        {
            return;
        }

        string? tier = width > 0f && width <= 48f
            ? "narrow"
            : width > 220f
                ? "wide"
                : null;

        if (!string.Equals(_widthTier.Peek(), tier, StringComparison.Ordinal))
        {
            _widthTier.Value = tier;
        }
    }

    private NodeList BuildChildren(bool loading, bool showSpinner, ArcMotionLevel motion)
    {
        string spinnerSize = Size switch
        {
            ControlSize.Small => "size-3.5 shrink-0 pointer-events-none",
            ControlSize.Large => "size-5 shrink-0 pointer-events-none",
            _ => "size-4 shrink-0 pointer-events-none",
        };

        string contentGap = Size switch
        {
            ControlSize.Small => "gap-1.5",
            ControlSize.Large => "gap-2.5",
            _ => "gap-2",
        };

        // The spinner enters on the compositor together with its rotation; only the exit is a CSS animation,
        // and that one ends with the wrapper unmounting
        string? spinnerAnim = loading ? null : motion switch
        {
            ArcMotionLevel.Off => null,
            ArcMotionLevel.Reduced => "animate-arc-fade-out",
            _ => "animate-arc-spinner-out",
        };
        var spinnerEntrance = motion switch
        {
            ArcMotionLevel.Off => ArcAmbientEntrance.None,
            ArcMotionLevel.Reduced => ArcAmbientEntrance.Fade,
            _ => ArcAmbientEntrance.Pop,
        };

        if (Children is null || Children.Count == 0)
        {
            if (!showSpinner) return new NodeList();
            var popWrap = new Span
            {
                Key = "__arc-btn-spinner",
                Class = ArcParts.Cn("inline-flex items-center justify-center pointer-events-none", spinnerAnim),
                Children = [new ArcSpinner { Class = spinnerSize, Entrance = spinnerEntrance }],
            };
            popWrap.Attributes["aria-hidden"] = "true";
            return new NodeList { popWrap };
        }

        // For simple text labels (e.g. Save -> Saved), wrap with P5 SpringWidth + P2 BlurSwap matching official Arc Button.
        // Keep labelSlot permanently at index 0 with a stable Key so IsLoading toggles NEVER unmount/remount ArcSpringWidth!
        bool isSimpleText = TryExtractSimpleLabel(Children, out string simpleLabel);

        Node labelSlot;
        if (isSimpleText)
        {
            labelSlot = new ArcSpringWidth
            {
                Key = "__arc-btn-label",
                ContentKey = simpleLabel,
                Spring = ArcSpring.Morph,
                Class = ArcParts.Cn(
                    "transition-opacity duration-[160ms]",
                    loading ? "opacity-0 select-none pointer-events-none" : "opacity-100"),
                SwapContent = new UIText(simpleLabel),
            };
        }
        else
        {
            labelSlot = new Span
            {
                Key = "__arc-btn-label",
                Class = ArcParts.Cn(
                    "inline-flex items-center justify-center transition-opacity duration-[160ms]",
                    contentGap,
                    loading ? "opacity-0 select-none pointer-events-none" : "opacity-100"),
                Children = Children,
            };
        }

        if (!showSpinner)
        {
            return new NodeList { labelSlot };
        }

        var spinnerOverlay = new Span
        {
            Key = "__arc-btn-spinner",
            Class = ArcParts.Cn(
                "absolute inset-0 flex items-center justify-center pointer-events-none",
                spinnerAnim),
            Children = [new ArcSpinner { Class = spinnerSize, Entrance = spinnerEntrance }],
        };
        spinnerOverlay.Attributes["aria-hidden"] = "true";

        return new NodeList { labelSlot, spinnerOverlay };
    }

    private static bool TryExtractSimpleLabel(NodeList? nodes, out string label)
    {
        label = "";
        if (nodes is null || nodes.Count != 1)
        {
            return false;
        }

        if (nodes[0] is TextNode tn && tn.Text is not null)
        {
            label = tn.Text;
            return true;
        }

        if (nodes[0] is UIText t &&
            t.Class.Text is null or "" &&
            t.Style.Text is null or "" &&
            t.Children.Count == 0 &&
            t.Content is not null)
        {
            label = t.Content;
            return true;
        }

        return false;
    }

    private static void SwallowClick(PointerEvent e) => e.PreventDefault();

    private static string VariantName(ButtonVariant variant) => variant switch
    {
        ButtonVariant.Primary => "primary",
        ButtonVariant.Secondary => "secondary",
        ButtonVariant.Ghost => "ghost",
        ButtonVariant.Danger => "danger",
        ButtonVariant.Text => "text",
        _ => "primary",
    };

    private static string SizeName(ControlSize size) => size switch
    {
        ControlSize.Small => "sm",
        ControlSize.Large => "lg",
        _ => "md",
    };

    public override Node MergeSlotProps(ElementNode slotProps) => new Button
    {
        _slot = _slot is null ? slotProps : (ElementNode)Slot.Merge(slotProps, _slot),
        Key = Key ?? slotProps.Key,
        Variant = Variant,
        Size = Size,
        IsLoading = IsLoading,
        IsPressScaleEnabled = IsPressScaleEnabled,
        Disabled = Disabled,
        AsChild = AsChild,
        Class = Class,
        Ref = Ref,
        OnClick = OnClick,
        Children = Children,
        Rest = Rest,
    };

    protected override bool PropsEqual(Component other) => other is Button b
        && ReferenceEquals(_slot, b._slot)
        && Variant == b.Variant
        && Size == b.Size
        && IsLoading == b.IsLoading
        && IsPressScaleEnabled == b.IsPressScaleEnabled
        && Disabled == b.Disabled
        && AsChild == b.AsChild
        && Class == b.Class
        && ReferenceEquals(Ref, b.Ref)
        && OnClick == b.OnClick
        && EqualityComparer<NodeList?>.Default.Equals(Children, b.Children)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, b.Rest);

    protected override void AdoptProps(Component other)
    {
        var b = (Button)other;
        _slot = b._slot;
        Variant = b.Variant;
        Size = b.Size;
        IsLoading = b.IsLoading;
        IsPressScaleEnabled = b.IsPressScaleEnabled;
        Disabled = b.Disabled;
        AsChild = b.AsChild;
        Class = b.Class;
        Ref = b.Ref;
        OnClick = b.OnClick;
        Children = b.Children;
        Rest = b.Rest;
    }
}
