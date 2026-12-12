using System;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>
/// Which gestures open a floating <see cref="RadialMenu"/> attached to a trigger surface
/// (1:1 mirror of TKCode.Arc <c>RadialMenuTrigger</c>).
/// </summary>
[Flags]
public enum RadialMenuTrigger
{
    /// <summary>No pointer gesture opens the menu (keyboard ContextMenu/Shift+F10 and code still do).</summary>
    None = 0,

    /// <summary>A right-button press opens the menu at the pointer; hold, move toward an item and release to choose it.</summary>
    RightPress = 1,

    /// <summary>Pressing and holding still for 400 ms opens the menu at the press point as a marking gesture.</summary>
    Hold = 2,

    /// <summary>A primary click or tap on the trigger opens the menu, centred as <see cref="RadialMenuPlacement"/> specifies.</summary>
    Click = 4,
}

/// <summary>
/// Where a click trigger or programmatic open centres a floating <see cref="RadialMenu"/>
/// (1:1 mirror of TKCode.Arc <c>RadialMenuPlacement</c>).
/// </summary>
public enum RadialMenuPlacement
{
    /// <summary>On the centre of the target.</summary>
    Center,

    /// <summary>Where the pointer last was over the target (falls back to centre when unknown).</summary>
    Pointer,
}

/// <summary>
/// Command slice inside a <see cref="RadialMenu"/>.
/// Preserves the backwards-compatible constructor signature while supporting color swatches and visibility compaction.
/// </summary>
public sealed record RadialMenuItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    bool Disabled = false,
    bool Danger = false,
    Action? OnInvoke = null,
    Color? SwatchColor = null,
    bool Visible = true);
