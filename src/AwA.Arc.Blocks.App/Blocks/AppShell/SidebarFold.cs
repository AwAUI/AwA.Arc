using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using Side = AwAUI.Controls.Primitives.Side;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Folds a sidebar between its open width and the 64px icon rail. One <see cref="MotionValue"/> writes the root's width
/// each frame without rebuilding the rows, and <c>[</c> toggles it from anywhere outside a text field, menu or dialog.
/// </summary>
internal sealed class SidebarFold
{
    public const double RailWidth = 64.0;

    private readonly MotionValue _width = new();
    private double _openWidth = 256.0;
    private UIRoot? _root;

    public SidebarFold()
    {
        _width.OnUpdate = w => RootRef.Current?.SetStyleOverride(
            "width", w.ToString("0.##", CultureInfo.InvariantCulture) + "px");
    }

    public Ref<Element> RootRef { get; } = new();

    public State<bool> Collapsed { get; } = new(false);

    public bool IsShortcutEnabled { get; set; } = true;

    /// <summary>Inline style of the root at rest. Inline, so a width class from the consumer cannot keep the rail open.</summary>
    public string? RootStyle => Collapsed.Value ? "width: 64px;" : null;

    public void Toggle()
    {
        bool collapse = !Collapsed.Peek();
        if (RootRef.Current is { IsAttached: true } el)
        {
            if (!_width.IsAnimating)
            {
                double current = el.GetBoundingClientRect().Width;
                if (collapse) _openWidth = current;
                _width.Jump(current);
            }

            _width.AnimateTo(_root?.Clock, collapse ? RailWidth : _openWidth, ArcSpring.Quick,
                onSettled: () => RootRef.Current?.SetStyleOverride("width", null));
        }

        Collapsed.Value = collapse;
    }

    /// <summary>Effect body: listens for the shortcut while mounted and stops the spring on unmount.</summary>
    public Action? Attach(UIRoot? root)
    {
        _root = root;
        if (root is null) return null;
        root.Input.PreviewKeyDown += OnPreviewKeyDown;
        return () =>
        {
            root.Input.PreviewKeyDown -= OnPreviewKeyDown;
            _width.Stop();
            _root = null;
        };
    }

    private void OnPreviewKeyDown(KeyEvent e)
    {
        const KeyModifiers Command = KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta;
        if (!IsShortcutEnabled || e.DefaultPrevented || e.IsRepeat || e.IsComposing || e.Key != "[") return;
        if ((e.Modifiers & Command) != 0 || OwnsTyping(e.Target)) return;
        e.PreventDefault();
        Toggle();
    }

    private static bool OwnsTyping(Element? target)
    {
        for (var el = target; el is not null; el = el.Parent)
        {
            if (el is InputElement || el.Tag is "input" or "textarea" or "select") return true;
            if (el.GetAttribute("contenteditable") is { } editable && editable != "false") return true;
            if (el.Role is Role.Dialog or Role.Menu or Role.ListBox) return true;
            if (el.GetAttribute("role") is "dialog" or "alertdialog" or "menu" or "listbox") return true;
        }

        return false;
    }
}

/// <summary>Row, heading and toggle building blocks shared by the foldable sidebars. Icons keep the same x on the rail.</summary>
internal static class SidebarParts
{
    public static Node Toggle(SidebarFold fold, bool collapsed)
    {
        var attributes = new AttributeDictionary
        {
            ["aria-label"] = collapsed ? "Expand sidebar" : "Collapse sidebar",
            ["aria-expanded"] = collapsed ? "false" : "true",
        };
        if (fold.IsShortcutEnabled) attributes["aria-keyshortcuts"] = "[";
        return new ArcButton
        {
            Variant = ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Class = "shrink-0",
            OnClick = _ => fold.Toggle(),
            Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
            Rest = attributes,
        };
    }

    /// <summary>Section heading that folds to a hairline on the rail (to nothing for the first section).</summary>
    public static Node Heading(string title, bool collapsed, bool first)
    {
        var line = new Div
        {
            Class = BlockParts.Cn("arc-app-fold-fade absolute inset-x-[15px] top-2 h-px bg-border-subtle", collapsed ? "opacity-100" : "opacity-0"),
        };
        line.Attributes["aria-hidden"] = "true";
        return new Div
        {
            Class = BlockParts.Cn(
                "arc-app-fold-size relative w-full shrink-0 overflow-hidden",
                !collapsed ? "h-[31px]" : first ? "h-0" : "h-[17px]"),
            Children =
            [
                line,
                new Div
                {
                    Class = BlockParts.Cn(
                        "arc-app-fold-fade absolute left-[15px] top-2.5 whitespace-nowrap text-[11px] font-semibold uppercase tracking-wide text-muted",
                        collapsed ? "opacity-0" : "opacity-100"),
                    Children = [new UIText(title)],
                },
            ],
        };
    }

    public static Node Chevron(bool open) => BlockParts.Glyph(
        ArcIcons.ChevronRight,
        BlockParts.Cn("arc-app-chevron size-3.5 shrink-0 text-muted", open ? "rotate-90" : "rotate-0"));

    /// <summary>
    /// A navigation row. On the rail the label and count fade, a dot stands in for the count, and a tooltip names the page.
    /// </summary>
    /// <param name="lead">16px icon or swatch, pinned under the rail's center line.</param>
    /// <param name="highlighted">Whether the row carries the selection block.</param>
    /// <param name="current">Value for <c>aria-current</c>.</param>
    /// <param name="open">Disclosure state, or null for a row without children.</param>
    public static Node Row(
        Node lead,
        string label,
        string? count,
        bool highlighted,
        string current,
        bool collapsed,
        Action onClick,
        bool? open = null,
        string? className = null)
    {
        bool hasCount = !string.IsNullOrEmpty(count);
        string fade = collapsed ? "opacity-0" : "opacity-100";

        var leadChildren = new NodeList { lead };
        if (hasCount)
        {
            var dot = new Span
            {
                Class = BlockParts.Cn(
                    "arc-app-fold-dot absolute -right-[3px] -top-[2px] size-1.5 rounded-full bg-accent",
                    collapsed ? "scale-100 opacity-100" : "scale-[0.3] opacity-0"),
            };
            dot.Attributes["aria-hidden"] = "true";
            dot.Attributes["data-slot"] = "arc-sidebar-count-dot";
            leadChildren.Add(dot);
        }

        var children = new NodeList
        {
            new Span { Class = "relative flex size-4 shrink-0 items-center justify-center", Children = leadChildren },
            new Span
            {
                Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 truncate text-left", fade),
                Children = [new UIText(label)],
            },
        };
        if (hasCount)
        {
            children.Add(new Span
            {
                Class = BlockParts.Cn(
                    "arc-app-fold-fade shrink-0 rounded-pill px-1.5 py-0.5 text-[11px] font-semibold tabular-nums",
                    highlighted ? "bg-accent text-accent-foreground" : "bg-surface-muted text-secondary",
                    fade),
                Children = [new UIText(count!)],
            });
        }
        if (open is { } isOpen)
        {
            children.Add(new Span
            {
                Class = BlockParts.Cn("arc-app-fold-fade flex shrink-0", fade),
                Children = [Chevron(isOpen)],
            });
        }

        var button = RowButton(children, highlighted, current, onClick, BlockParts.Cn("px-[15px]", className));
        if (open is { } expanded && !collapsed)
        {
            button.Attributes["aria-expanded"] = expanded ? "true" : "false";
        }

        // Always wrapped, so folding never remounts the row (it would lose focus and restart its fades).
        return new Tooltip
        {
            Content = !collapsed ? null : hasCount ? label + " · " + count : label,
            Side = Side.Right,
            Children = [button],
        };
    }

    public static UIButton RowButton(NodeList children, bool highlighted, string current, Action onClick, string? className)
    {
        var button = new UIButton
        {
            Class = BlockParts.Cn(
                "arc-app-row flex w-full items-center justify-start gap-2.5 overflow-hidden rounded-control py-2 text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                highlighted ? "bg-accent-subtle text-accent font-semibold" : "text-foreground hover:bg-surface-muted",
                className),
            OnClick = _ => onClick(),
            Children = children,
        };
        button.Attributes["type"] = "button";
        button.Attributes["aria-current"] = current;
        return button;
    }

    public static Node Icon(SvgDocument icon, bool highlighted)
        => BlockParts.Glyph(icon, BlockParts.Cn("size-4 shrink-0", highlighted ? "text-accent" : "text-secondary"));

    public static HashSet<string> Toggled(HashSet<string> set, string id)
    {
        var next = new HashSet<string>(set, StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        return next;
    }
}
