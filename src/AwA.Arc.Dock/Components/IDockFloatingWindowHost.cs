using System;
using AwAUI.UI;

namespace AwA.Arc.Dock;

/// <summary>
/// Optional platform adapter allowing desktop hosts to lift <see cref="DockFloatingMode.Window"/>
/// panes into real OS windows while keeping the built-in in-viewport overlay as the default fallback.
/// </summary>
public interface IDockFloatingWindowHost
{
    /// <summary>Returns <c>true</c> when this host can create native OS windows in the current environment.</summary>
    bool SupportsNativeWindows { get; }

    /// <summary>Opens a new native floating window for <paramref name="dockFloat"/> or updates its existing handle.</summary>
    IDockFloatingWindowHandle OpenOrUpdate(
        DockFloat dockFloat,
        DockWorkspace workspace,
        Func<Node> contentFactory,
        Action onRedock,
        Action onClose);

    /// <summary>Closes the native floating window associated with <paramref name="floatId"/>, if any.</summary>
    void Close(string floatId);
}

/// <summary>Handle returned by <see cref="IDockFloatingWindowHost"/> for a single lifted floating dock container.</summary>
public interface IDockFloatingWindowHandle : IDisposable
{
    /// <summary>Identifier of the <see cref="DockFloat"/> hosted by this native window.</summary>
    string FloatId { get; }

    /// <summary>Updates the native window screen bounds.</summary>
    void UpdateBounds(double x, double y, double width, double height);

    /// <summary>Updates the native window title.</summary>
    void UpdateTitle(string title);

    /// <summary>Brings the native window above sibling floating windows.</summary>
    void BringToFront();

    /// <summary>Moves keyboard focus to the native window.</summary>
    void Focus();
}
