using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Standard push command button on a <see cref="RibbonGroup"/> or <see cref="QuickAccessToolBar"/>.
/// Adapts across <see cref="RibbonItemSize.Large"/> (24px icon over label), <see cref="RibbonItemSize.Medium"/>
/// (16px icon beside label), and <see cref="RibbonItemSize.Small"/> (16px icon only).
/// </summary>
public partial class RibbonButton : Component
{
    /// <summary>Unique identifier of the button command.</summary>
    public string Id { get; set; } = "";

    /// <summary>Visible label and accessible name of the command.</summary>
    public string Label { get; set; } = "";

    /// <summary>Optional 24x24 stroked <see cref="SvgDocument"/> glyph.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Preferred display size when the group has space (default <see cref="RibbonItemSize.Large"/>).</summary>
    public RibbonItemSize Size { get; set; } = RibbonItemSize.Large;

    /// <summary>Smallest size allowed when the group shrinks (default <see cref="RibbonItemSize.Small"/>).</summary>
    public RibbonItemSize MinSize { get; set; } = RibbonItemSize.Small;

    /// <summary>Optional active size assigned by <see cref="RibbonGroupLayout"/>; defaults to <see cref="Size"/>.</summary>
    public RibbonItemSize? EffectiveSize { get; set; }

    /// <summary>Optional tooltip title (falls back to <see cref="Label"/>).</summary>
    public string? Tooltip { get; set; }

    /// <summary>Optional tooltip description.</summary>
    public string? Description { get; set; }

    /// <summary>Optional Office-style keyboard access hint badge.</summary>
    public string? KeyTip { get; set; }

    /// <summary>Optional keyboard shortcut label shown in the tooltip (e.g. <c>"Ctrl+C"</c>).</summary>
    public string? Shortcut { get; set; }

    /// <summary>Whether the button is enabled (default <c>true</c>).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Click callback invoked when the user activates the command.</summary>
    public Action? OnClick { get; set; }

    /// <summary>Whether this button may be pinned to a <see cref="QuickAccessToolBar"/> (default <c>true</c>).</summary>
    public bool CanPinToQuickAccess { get; set; } = true;

    /// <summary>Optional explicit Quick Access key (falls back to <see cref="Id"/>).</summary>
    public string? QuickAccessKey { get; set; }

    /// <summary>Shows the <see cref="KeyTip"/> overlay badge when <c>true</c>.</summary>
    public bool ShowKeyTip { get; set; }

    /// <summary>Active KeyTip prefix used to highlight matching badges.</summary>
    public string? KeyTipPrefix { get; set; }

    /// <summary>Indicates whether this command is currently pinned to the Quick Access Toolbar.</summary>
    public bool IsPinnedToQuickAccess { get; set; }

    /// <summary>Optional callback invoked from the button's context menu to pin or unpin this command.</summary>
    public Action<string>? OnToggleQuickAccessPin { get; set; }

    /// <summary>Optional bubble callback reporting command invocation to the owning <see cref="Ribbon"/>.</summary>
    public Action<RibbonItemInvokedEventArgs>? OnInvoked { get; set; }

    /// <summary>Optional originating <see cref="RibbonCommandItem"/> model for event payloads.</summary>
    public RibbonCommandItem? SourceCommand { get; set; }

    /// <summary>Invocation surface name reported in <see cref="RibbonItemInvokedEventArgs.Source"/>.</summary>
    public string InvocationSource { get; set; } = "ribbon";

    /// <summary>Additional Tailwind classes merged onto the button root.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the button root.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Effective key used when pinning this command to Quick Access.</summary>
    public string EffectiveQuickAccessKey => string.IsNullOrEmpty(QuickAccessKey) ? Id : QuickAccessKey;

    /// <summary>Resolves the active display size respecting <see cref="Size"/>, <see cref="MinSize"/>, and <see cref="EffectiveSize"/>.</summary>
    public RibbonItemSize ResolveDisplaySize()
    {
        if (EffectiveSize is null)
        {
            return Size;
        }

        int declared = (int)Size;
        int floor = Math.Min(declared, (int)MinSize);
        int requested = Math.Min(declared, (int)EffectiveSize.Value);
        return (RibbonItemSize)Math.Max(requested, floor);
    }

    protected override Node Build()
    {
        var displaySize = ResolveDisplaySize();
        var button = BuildStandardButton(
            displaySize,
            isChecked: false,
            isOpen: false,
            showChevron: false,
            slotName: "arc-ribbon-button",
            onClick: () =>
            {
                OnClick?.Invoke();
                EmitInvoked();
            });

        return WrapInteractiveChrome(button);
    }

    protected UIButton BuildStandardButton(
        RibbonItemSize displaySize,
        bool isChecked,
        bool isOpen,
        bool showChevron,
        string slotName,
        Action? onClick,
        bool? ariaPressed = null,
        bool ariaHasPopup = false)
    {
        var content = new NodeList(4);

        if (Icon is not null)
        {
            string iconClass = displaySize == RibbonItemSize.Large
                ? "size-5 shrink-0 pointer-events-none"
                : "size-4 shrink-0 pointer-events-none";
            content.Add(ArcRibbonParts.Glyph(Icon, iconClass));
        }

        if (displaySize == RibbonItemSize.Large)
        {
            var labelRow = new NodeList(2);
            if (!string.IsNullOrEmpty(Label))
            {
                labelRow.Add(new UIText(Label)
                {
                    Class = "max-w-[74px] truncate text-center text-[11px] font-medium leading-tight",
                });
            }
            if (showChevron)
            {
                labelRow.Add(ArcRibbonParts.Glyph(
                    ArcIcons.ChevronDown,
                    ArcRibbonParts.Cn("size-3 shrink-0 text-muted arc-ribbon-chevron", isOpen ? "rotate-180 text-foreground" : null)));
            }
            if (labelRow.Count > 0)
            {
                content.Add(new Span
                {
                    Class = "inline-flex items-center justify-center gap-0.5",
                    Children = labelRow,
                });
            }
        }
        else if (displaySize == RibbonItemSize.Medium)
        {
            if (!string.IsNullOrEmpty(Label))
            {
                content.Add(new UIText(Label)
                {
                    Class = "truncate text-xs font-medium leading-none",
                });
            }
            if (showChevron)
            {
                content.Add(ArcRibbonParts.Glyph(
                    ArcIcons.ChevronDown,
                    ArcRibbonParts.Cn("size-3 shrink-0 text-muted arc-ribbon-chevron", isOpen ? "rotate-180 text-foreground" : null)));
            }
        }
        else if (showChevron)
        {
            content.Add(ArcRibbonParts.Glyph(
                ArcIcons.ChevronDown,
                ArcRibbonParts.Cn("size-3 shrink-0 text-muted arc-ribbon-chevron", isOpen ? "rotate-180 text-foreground" : null)));
        }

        if (ShowKeyTip && ArcRibbonParts.ShouldShowKeyTip(KeyTip, KeyTipPrefix))
        {
            content.Add(ArcRibbonParts.BuildKeyTipBadge(KeyTip!, KeyTipPrefix));
        }

        string sizeClass = displaySize switch
        {
            RibbonItemSize.Large => "min-w-[50px] h-[74px] flex-col justify-center gap-1.5 px-2 py-1.5",
            RibbonItemSize.Medium => "h-[24px] flex-row justify-start gap-1.5 px-2",
            _ => "h-[24px] min-w-[26px] flex-row justify-center gap-0.5 px-1.5",
        };

        string stateClass = isChecked
            ? "border-accent/40 bg-accent-subtle text-accent hover:bg-accent-subtle/80"
            : isOpen
                ? "border-border bg-surface-muted text-foreground"
                : "border-transparent bg-transparent text-foreground hover:bg-surface-muted/90 hover:border-border-subtle active:bg-surface-muted";

        var btn = ArcRibbonParts.Style(
            new UIButton
            {
                Disabled = !IsEnabled,
                OnClick = e =>
                {
                    if (!IsEnabled || e.DefaultPrevented) return;
                    onClick?.Invoke();
                },
                Children = content,
            },
            slotName,
            ArcRibbonParts.Cn(
                "relative inline-flex shrink-0 items-center rounded-control border text-foreground transition-colors outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-40",
                sizeClass,
                stateClass),
            Class,
            Rest);

        btn.Attributes["type"] = "button";
        btn.Attributes["data-size"] = displaySize.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(Id)) btn.Attributes["data-command-id"] = Id;
        if (!string.IsNullOrEmpty(Label)) btn.Attributes["aria-label"] = Label;
        if (ariaPressed.HasValue)
        {
            btn.Attributes["aria-pressed"] = ariaPressed.Value ? "true" : "false";
            btn.Attributes["data-checked"] = ariaPressed.Value ? "true" : "false";
        }
        if (ariaHasPopup)
        {
            btn.Attributes["aria-haspopup"] = "menu";
            btn.Attributes["aria-expanded"] = isOpen ? "true" : "false";
            btn.Attributes["data-state"] = isOpen ? "open" : "closed";
        }

        return btn;
    }

    protected Node WrapInteractiveChrome(Node content)
    {
        string? tip = ArcRibbonParts.FormatTooltipText(Tooltip, Label, Shortcut, Description);
        Node node = ArcRibbonParts.WrapTooltip(content, tip);
        return WrapQuickAccessContextMenu(node);
    }

    protected Node WrapQuickAccessContextMenu(Node content)
    {
        string qaKey = EffectiveQuickAccessKey;
        if (!CanPinToQuickAccess || OnToggleQuickAccessPin is null || string.IsNullOrEmpty(qaKey))
        {
            return content;
        }

        var pinItem = new ArcMenuItem(
            Id: "qat-toggle-" + qaKey,
            Label: IsPinnedToQuickAccess ? "Remove from Quick Access Toolbar" : "Add to Quick Access Toolbar",
            Icon: IsPinnedToQuickAccess ? ArcIcons.Trash2 : ArcIcons.Pin,
            OnClick: () => OnToggleQuickAccessPin?.Invoke(qaKey));

        return new ContextMenu
        {
            Items = [pinItem],
            Children = [content],
        };
    }

    protected void EmitInvoked(RibbonMenuItem? menuItem = null)
    {
        if (OnInvoked is null)
        {
            return;
        }

        string itemId = menuItem is not null && !string.IsNullOrEmpty(menuItem.Id)
            ? menuItem.Id
            : Id;
        string? label = menuItem is not null && !string.IsNullOrEmpty(menuItem.Label)
            ? menuItem.Label
            : Label;

        OnInvoked.Invoke(new RibbonItemInvokedEventArgs(
            itemId: itemId,
            label: label,
            command: SourceCommand,
            menuItem: menuItem,
            source: InvocationSource));
    }
}
