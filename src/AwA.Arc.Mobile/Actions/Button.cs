using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>How prominent a mobile <see cref="Button"/> is.</summary>
public enum ButtonVariant
{
    /// <summary>A solid pill: the screen's main action.</summary>
    Filled,

    /// <summary>A soft accent-tinted pill: a secondary action.</summary>
    Tinted,

    /// <summary>Accent text with no background: bar actions and low-emphasis actions.</summary>
    Plain,
}

/// <summary>
/// Touch-first mobile button with a 44px minimum touch target, tactile press feedback,
/// loading spinner, optional icon, and automatic <see cref="Haptics"/> cue on tap.
/// </summary>
public sealed partial class Button : Component
{
    /// <summary>The smallest width and height a touch target may have (44px).</summary>
    public const double MinTouchTarget = MobileParts.MinTouchTarget;

    private const string BaseClass =
        "arc-mobile-press relative inline-flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center gap-2 " +
        "rounded-pill border font-semibold text-[15px] leading-none whitespace-nowrap select-none outline-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:pointer-events-none disabled:opacity-45";

    public ButtonVariant Variant { get; set; } = ButtonVariant.Filled;
    public bool Disabled { get; set; }
    public bool IsLoading { get; set; }
    public bool Destructive { get; set; }
    public bool FullWidth { get; set; }
    public SvgDocument? Icon { get; set; }
    public string? Label { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool disabled = Disabled;
        bool loading = IsLoading;
        bool destructive = Destructive;

        string variantClass = (Variant, destructive) switch
        {
            (ButtonVariant.Filled, true) => "border-danger bg-danger text-accent-foreground px-5",
            (ButtonVariant.Filled, false) => "border-accent bg-accent text-accent-foreground px-5",
            (ButtonVariant.Tinted, true) => "border-transparent bg-danger-subtle text-danger px-5",
            (ButtonVariant.Tinted, false) => "border-transparent bg-accent-subtle text-accent px-5",
            (ButtonVariant.Plain, true) => "border-transparent bg-transparent text-danger px-3",
            _ => "border-transparent bg-transparent text-accent px-3",
        };

        var content = new NodeList();
        if (loading)
        {
            content.Add(MobileParts.Glyph(ArcIcons.LoaderCircle, "size-4 shrink-0 pointer-events-none animate-spin"));
        }
        else if (Icon is not null)
        {
            content.Add(MobileParts.Glyph(Icon, "size-[18px] shrink-0 pointer-events-none"));
        }

        if (!string.IsNullOrEmpty(Label))
        {
            content.Add(new UIText(Label));
        }

        if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                content.Add(Children[i]);
            }
        }

        var btn = new UIButton
        {
            Disabled = disabled,
            Ref = Ref,
            Children = content,
            OnClick = e =>
            {
                if (disabled || loading)
                {
                    e.PreventDefault();
                    return;
                }
                Haptics.Trigger(destructive ? HapticKind.Warning : HapticKind.Light);
                OnClick?.Invoke(e);
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-variant"] = Variant switch
        {
            ButtonVariant.Tinted => "tinted",
            ButtonVariant.Plain => "plain",
            _ => "filled",
        };
        if (destructive) btn.Attributes["data-destructive"] = "true";
        if (loading)
        {
            btn.Attributes["data-loading"] = "true";
            btn.Attributes["aria-busy"] = "true";
        }
        if (disabled) btn.Attributes["data-disabled"] = "true";

        MobileParts.TouchTarget(btn);
        return MobileParts.Style(
            btn,
            "arc-mobile-button",
            MobileParts.Cn(BaseClass, variantClass, FullWidth ? "w-full" : null),
            Class,
            Rest);
    }
}
