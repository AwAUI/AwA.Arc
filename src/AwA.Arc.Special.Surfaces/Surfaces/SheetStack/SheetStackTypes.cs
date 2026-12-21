using System;
using System.Collections.Generic;
using System.ComponentModel;
using AwAUI.Localization;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>Presentation mode of <see cref="SheetStack"/>.</summary>
public enum SheetStackMode
{
    /// <summary>Bottom sheets while the layer is narrower than <see cref="SheetStack.Breakpoint"/>, centered dialogs at or above it.</summary>
    Auto,

    /// <summary>Always centered dialogs, 440 wide.</summary>
    Dialog,

    /// <summary>Always bottom sheets: anchored to the bottom edge, at most 560 wide, with a grabber.</summary>
    Sheet,
}

/// <summary>What changed the open stack of a <see cref="SheetStack"/>.</summary>
public enum SheetStackChangeReason
{
    /// <summary>A sheet was pushed (a trigger or <see cref="SheetStack.Push"/>).</summary>
    Push,

    /// <summary>The top sheet's back button.</summary>
    Back,

    /// <summary>The close button while a single sheet is open.</summary>
    Close,

    /// <summary>The "Close all" button: every sheet left together.</summary>
    CloseAll,

    /// <summary>The Escape key closed the top sheet.</summary>
    Escape,

    /// <summary>A press on the scrim (or on the edge of a sheet below) closed the top sheet.</summary>
    ScrimPress,

    /// <summary>The top sheet was dragged or flicked down.</summary>
    Drag,

    /// <summary><see cref="SheetStack.Pop"/>, <see cref="SheetStack.PopTo"/>, <see cref="SheetStack.Close"/>, <see cref="SheetStack.Clear"/>, or a new <see cref="SheetStack.Stack"/> value.</summary>
    Programmatic,
}

/// <summary>Event data of <see cref="SheetStack.StackChanged"/>.</summary>
public sealed class SheetStackChangedEventArgs : EventArgs
{
    /// <summary>Creates the event data.</summary>
    public SheetStackChangedEventArgs(
        IReadOnlyList<string> oldStack,
        IReadOnlyList<string> newStack,
        SheetStackChangeReason reason)
    {
        OldStack = oldStack;
        NewStack = newStack;
        Reason = reason;
    }

    /// <summary>The open sheet ids before the change, bottom first.</summary>
    public IReadOnlyList<string> OldStack { get; }

    /// <summary>The open sheet ids after the change, bottom first.</summary>
    public IReadOnlyList<string> NewStack { get; }

    /// <summary>What caused the change.</summary>
    public SheetStackChangeReason Reason { get; }
}

/// <summary>Event data of <see cref="SheetStack.Pushing"/>: set <see cref="CancelEventArgs.Cancel"/> to keep the sheet closed.</summary>
public sealed class SheetStackPushingEventArgs : CancelEventArgs
{
    /// <summary>Creates the event data.</summary>
    public SheetStackPushingEventArgs(string id, object? trigger)
    {
        Id = id;
        Trigger = trigger;
    }

    /// <summary>The id of the sheet about to open.</summary>
    public string Id { get; }

    /// <summary>The trigger element that asked for it, or null for programmatic <see cref="SheetStack.Push"/>.</summary>
    public object? Trigger { get; }
}

/// <summary>
/// Every word a <see cref="SheetStack"/> shows or gives its buttons as an accessible name, in English by default.
/// Replace the instance (or set its properties) to translate or reword.
/// </summary>
public sealed class SheetStackLabels
{
    /// <summary>Default English labels.</summary>
    public static SheetStackLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static SheetStackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static SheetStackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static SheetStackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new SheetStackLabels
        {
            Close = ArcLocalization.Text(localization, "arc.SheetStack.Close", d.Close),
            CloseAll = ArcLocalization.Text(localization, "arc.SheetStack.CloseAll", d.CloseAll),
            BackName = label => ArcLocalization.Text(localization, "arc.SheetStack.BackName", "{0}", label),
        };
    }

    /// <summary>The close button while one sheet is open.</summary>
    public string Close { get; set; } = "Close";

    /// <summary>The close button while more than one sheet is open: it closes them all.</summary>
    public string CloseAll { get; set; } = "Close all";

    /// <summary>
    /// The back button's accessible name from the label it shows (the sheet below's <see cref="SheetStackSheet.BackLabel"/>
    /// or title). The default is the label itself, so the button reads exactly what it says.
    /// </summary>
    public Func<string, string> BackName { get; set; } = static label => label;
}

/// <summary>Runtime actions passed to dynamic <see cref="SheetStackSheet"/> body/footer builders.</summary>
public sealed class SheetStackContext
{
    private readonly SheetStack _owner;

    internal SheetStackContext(SheetStack owner, string sheetId, int depth, bool isTop, SheetStackMode actualMode)
    {
        _owner = owner;
        SheetId = sheetId;
        Depth = depth;
        IsTop = isTop;
        ActualMode = actualMode;
    }

    /// <summary>Id of the sheet currently being built.</summary>
    public string SheetId { get; }

    /// <summary>Depth below the top sheet (0 for the top sheet).</summary>
    public int Depth { get; }

    /// <summary>True when this sheet is at the top of the stack.</summary>
    public bool IsTop { get; }

    /// <summary>Current presentation mode (<see cref="SheetStackMode.Sheet"/> or <see cref="SheetStackMode.Dialog"/>).</summary>
    public SheetStackMode ActualMode { get; }

    /// <summary>Pushes another sheet id onto the stack.</summary>
    public bool Push(string id) => _owner.Push(id);

    /// <summary>Pops the top sheet off the stack.</summary>
    public bool Pop() => _owner.Pop();

    /// <summary>Pops every sheet above <paramref name="id"/>.</summary>
    public bool PopTo(string id) => _owner.PopTo(id);

    /// <summary>Closes every open sheet together.</summary>
    public void Close() => _owner.Close();
}

/// <summary>
/// One nested modal level inside <see cref="SheetStack"/>: header (back pill, centered title, circular close button),
/// optional description line, scrolling body, and optional pinned footer.
/// </summary>
public sealed record SheetStackSheet(
    string Id,
    string Title,
    string Subtitle = "",
    string? NextSheetId = null,
    string? NextActionLabel = null)
{
    /// <summary>Parameterless constructor enabling object-initializer syntax.</summary>
    public SheetStackSheet() : this("", "", "", null, null) { }

    /// <summary>Optional centered line under the header that describes the panel (accessible help text).</summary>
    public string? Description { get; init; }

    /// <summary>What the back button of a level opened from this one shows; null shows this level's <see cref="Title"/>.</summary>
    public string? BackLabel { get; init; }

    /// <summary>
    /// Whether dragging or flicking the panel down closes it (default true). When false, the panel still follows
    /// a drag with rubber-band resistance and springs back; back/close buttons, Escape, and scrim still close it.
    /// </summary>
    public bool IsDismissible { get; init; } = true;

    /// <summary>Static body content rendered inside the scrolling body area.</summary>
    public Node? Content { get; init; }

    /// <summary>Dynamic body builder receiving <see cref="SheetStackContext"/>.</summary>
    public Func<SheetStackContext, Node>? ContentBuilder { get; init; }

    /// <summary>Static footer content pinned under the scrolling body, right-aligned.</summary>
    public Node? Footer { get; init; }

    /// <summary>Dynamic footer builder receiving <see cref="SheetStackContext"/>.</summary>
    public Func<SheetStackContext, Node>? FooterBuilder { get; init; }
}
