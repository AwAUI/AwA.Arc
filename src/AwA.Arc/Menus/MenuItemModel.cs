using System;
using AwAUI.Svg;

namespace AwA.Arc;

/// <summary>Data model for an item or separator inside Arc dropdown, context, and user menus.</summary>
public sealed record ArcMenuItem(
    string? Id = null,
    string Label = "",
    string? Shortcut = null,
    SvgDocument? Icon = null,
    bool Danger = false,
    bool IsSeparator = false,
    bool IsEnabled = true,
    Action? OnClick = null)
{
    /// <summary>Creates a visual menu divider item.</summary>
    public static ArcMenuItem Separator(string? id = null) => new(Id: id, IsSeparator: true);
}
