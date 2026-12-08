using System;

namespace AwA.Arc.Ribbon;

/// <summary>Event payload raised when any command or menu entry is invoked from a <see cref="Ribbon"/> or <see cref="QuickAccessToolBar"/>.</summary>
public sealed class RibbonItemInvokedEventArgs : EventArgs
{
    public RibbonItemInvokedEventArgs(
        string itemId,
        string? label = null,
        RibbonCommandItem? command = null,
        RibbonMenuItem? menuItem = null,
        string source = "ribbon")
    {
        ItemId = itemId ?? "";
        Label = label;
        Command = command;
        MenuItem = menuItem;
        Source = string.IsNullOrEmpty(source) ? "ribbon" : source;
    }

    /// <summary>Identifier of the invoked command or menu entry.</summary>
    public string ItemId { get; }

    /// <summary>Display label of the invoked command or menu entry.</summary>
    public string? Label { get; }

    /// <summary>Originating <see cref="RibbonCommandItem"/> descriptor, if available.</summary>
    public RibbonCommandItem? Command { get; }

    /// <summary>Originating <see cref="RibbonMenuItem"/> when invoked from a dropdown or split menu.</summary>
    public RibbonMenuItem? MenuItem { get; }

    /// <summary>Surface that originated the invocation (e.g. <c>"ribbon"</c>, <c>"quick-access"</c>, <c>"group-dropdown"</c>).</summary>
    public string Source { get; }
}

/// <summary>Event payload raised when the selected <see cref="RibbonTab"/> changes.</summary>
public sealed class RibbonSelectionChangedEventArgs : EventArgs
{
    public RibbonSelectionChangedEventArgs(
        int oldIndex,
        int newIndex,
        RibbonTab? oldTab,
        RibbonTab? newTab)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
        OldTab = oldTab;
        NewTab = newTab;
    }

    /// <summary>Previously selected tab index, or <c>-1</c>.</summary>
    public int OldIndex { get; }

    /// <summary>Newly selected tab index, or <c>-1</c>.</summary>
    public int NewIndex { get; }

    /// <summary>Previously selected tab, or <c>null</c>.</summary>
    public RibbonTab? OldTab { get; }

    /// <summary>Newly selected tab, or <c>null</c>.</summary>
    public RibbonTab? NewTab { get; }
}
