using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Actions offered by a mobile <see cref="TextEditMenu"/>.</summary>
public enum TextEditMenuAction
{
    Cut,
    Copy,
    Paste,
    SelectAll,
}

/// <summary>
/// Platform bridge for native mobile text editing callout menus (for example UIEditMenuInteraction on iOS).
/// Assign <see cref="TextEditMenuPresenter.Platform"/> at startup to prefer the native surface.
/// </summary>
public interface ITextEditMenuPlatform
{
    /// <summary>Attempts to show the native text edit menu anchored at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    bool TryShow(Element target, double x, double y);

    /// <summary>Hides the native text edit menu for <paramref name="target"/> if currently displayed.</summary>
    void Hide(Element target);
}

/// <summary>Coordinates native <see cref="ITextEditMenuPlatform"/> presentation and action labels.</summary>
public static class TextEditMenuPresenter
{
    /// <summary>Optional native platform bridge for text edit menus.</summary>
    public static ITextEditMenuPlatform? Platform { get; set; }

    /// <summary>Tries to open the native edit menu; returns false if no platform bridge is installed or it declined.</summary>
    public static bool TryShowPlatform(Element target, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(target);
        return Platform is { } platform && platform.TryShow(target, x, y);
    }

    /// <summary>Hides any open native edit menu for <paramref name="target"/>.</summary>
    public static void HidePlatform(Element target)
    {
        ArgumentNullException.ThrowIfNull(target);
        Platform?.Hide(target);
    }

    /// <summary>Returns the display label for <paramref name="action"/>.</summary>
    public static string GetLabel(TextEditMenuAction action) => action switch
    {
        TextEditMenuAction.Cut => "Cut",
        TextEditMenuAction.Copy => "Copy",
        TextEditMenuAction.Paste => "Paste",
        _ => "Select All",
    };
}

/// <summary>
/// Floating mobile touch text-edit callout bar offering Cut, Copy, Paste, and Select All
/// 44px+ buttons positioned at (<see cref="X"/>, <see cref="Y"/>).
/// </summary>
public sealed partial class TextEditMenu : Component
{
    private readonly ControllableState<bool> _open = new();

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public bool CanCut { get; set; } = true;
    public bool CanCopy { get; set; } = true;
    public bool CanPaste { get; set; } = true;
    public bool CanSelectAll { get; set; } = true;
    public Action<TextEditMenuAction>? OnAction { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        if (!isOpen)
        {
            return new Fragment();
        }

        var actions = new List<TextEditMenuAction>(4);
        if (CanCut) actions.Add(TextEditMenuAction.Cut);
        if (CanCopy) actions.Add(TextEditMenuAction.Copy);
        if (CanPaste) actions.Add(TextEditMenuAction.Paste);
        if (CanSelectAll) actions.Add(TextEditMenuAction.SelectAll);

        if (actions.Count == 0)
        {
            return new Fragment();
        }

        var children = new NodeList();
        for (int i = 0; i < actions.Count; i++)
        {
            if (i > 0)
            {
                var sep = new Div { Class = "h-6 w-px bg-border-subtle shrink-0" };
                sep.Attributes["aria-hidden"] = "true";
                children.Add(sep);
            }

            var action = actions[i];
            string label = TextEditMenuPresenter.GetLabel(action);

            var btn = new UIButton
            {
                Key = action.ToString(),
                Class = "arc-mobile-press inline-flex min-h-[44px] min-w-[44px] items-center justify-center border-0 bg-transparent px-3.5 text-sm font-medium text-foreground whitespace-nowrap select-none outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                Children = [new UIText(label)],
                OnClick = e =>
                {
                    e.StopPropagation();
                    Haptics.Trigger(HapticKind.Selection);
                    OnAction?.Invoke(action);
                    _open.Set(false);
                },
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["role"] = "menuitem";
            btn.Attributes["data-slot"] = "arc-mobile-text-edit-menu-item";
            btn.Attributes["data-action"] = action.ToString().ToLowerInvariant();
            MobileParts.TouchTarget(btn);
            children.Add(btn);
        }

        string posStyle = string.Concat(
            "left: ",
            X.ToString("0.##", CultureInfo.InvariantCulture),
            "px; top: ",
            Y.ToString("0.##", CultureInfo.InvariantCulture),
            "px;");

        var pill = new Div
        {
            Style = posStyle,
            Children = children,
            OnKeyDown = e =>
            {
                if (e.Key == "Escape")
                {
                    e.PreventDefault();
                    _open.Set(false);
                }
            },
        };
        pill.Attributes["role"] = "menu";
        pill.Attributes["data-state"] = "open";

        return MobileParts.Style(
            pill,
            "arc-mobile-text-edit-menu",
            "fixed z-50 inline-flex min-h-[44px] items-center overflow-hidden rounded-pill border border-border bg-surface-raised shadow-floating",
            Class,
            Rest);
    }
}
