using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Mobile;

/// <summary>How prominent a mobile <see cref="IconButton"/> is.</summary>
public enum IconButtonVariant
{
    /// <summary>An accent icon with no background: bar actions.</summary>
    Plain,

    /// <summary>An accent icon on a soft accent-tinted circle: a secondary action.</summary>
    Tinted,

    /// <summary>An accent circle with a contrasting icon: the main action of a view.</summary>
    Filled,

    /// <summary>A floating action button: a 56px accent circle with shadow.</summary>
    Fab,
}

/// <summary>
/// Touch-first 44x44 (or 56x56 FAB) icon-only mobile button with tactile press feedback and <see cref="Haptics"/>.
/// Always set <see cref="AriaLabel"/> for screen-reader accessibility.
/// </summary>
public sealed partial class IconButton : Component
{
    /// <summary>The smallest width and height a touch target may have (44px).</summary>
    public const double MinTouchTarget = MobileParts.MinTouchTarget;

    private const string BaseClass =
        "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] shrink-0 items-center justify-center rounded-pill border " +
        "select-none outline-none cursor-pointer " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background " +
        "disabled:pointer-events-none disabled:opacity-45";

    public SvgDocument? Icon { get; set; }
    public string? AriaLabel { get; set; }
    public IconButtonVariant Variant { get; set; } = IconButtonVariant.Plain;
    public bool Disabled { get; set; }
    public Action<PointerEvent>? OnClick { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool disabled = Disabled;
        string variantClass = Variant switch
        {
            IconButtonVariant.Filled => "size-[44px] border-accent bg-accent text-accent-foreground",
            IconButtonVariant.Tinted => "size-[44px] border-transparent bg-accent-subtle text-accent",
            IconButtonVariant.Fab => "size-[56px] min-h-[56px] min-w-[56px] border-accent bg-accent text-accent-foreground shadow-floating",
            _ => "size-[44px] border-transparent bg-transparent text-accent",
        };

        var content = new NodeList();
        if (Icon is not null)
        {
            string iconSize = Variant == IconButtonVariant.Fab
                ? "size-6 shrink-0 pointer-events-none"
                : "size-5 shrink-0 pointer-events-none";
            content.Add(MobileParts.Glyph(Icon, iconSize));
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
                if (disabled)
                {
                    e.PreventDefault();
                    return;
                }
                Haptics.Trigger(HapticKind.Light);
                OnClick?.Invoke(e);
            },
        };
        btn.Attributes["type"] = "button";
        if (!string.IsNullOrEmpty(AriaLabel))
        {
            btn.Attributes["aria-label"] = AriaLabel;
        }
        btn.Attributes["data-variant"] = Variant switch
        {
            IconButtonVariant.Filled => "filled",
            IconButtonVariant.Tinted => "tinted",
            IconButtonVariant.Fab => "fab",
            _ => "plain",
        };
        if (disabled) btn.Attributes["data-disabled"] = "true";

        MobileParts.TouchTarget(btn);
        return MobileParts.Style(
            btn,
            "arc-mobile-icon-button",
            MobileParts.Cn(BaseClass, variantClass),
            Class,
            Rest);
    }
}
