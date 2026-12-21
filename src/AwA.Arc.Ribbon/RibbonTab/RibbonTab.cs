using System;
using System.Collections.Generic;

namespace AwA.Arc.Ribbon;

/// <summary>
/// A tab on a <see cref="Ribbon"/> containing an ordered list of <see cref="RibbonGroup"/>s.
/// Supports contextual tab groups with a colored header banner via <see cref="ContextualGroup"/> and <see cref="ContextualAccent"/>.
/// </summary>
public sealed class RibbonTab
{
    /// <summary>Unique identifier of the tab.</summary>
    public string Id { get; set; } = "";

    /// <summary>Visible header text shown in the tab strip.</summary>
    public string Header { get; set; } = "";

    /// <summary>Optional Office-style keyboard access hint (e.g. <c>"H"</c>, <c>"PT"</c>) shown in KeyTip mode.</summary>
    public string? KeyTip { get; set; }

    /// <summary>Optional contextual group title (e.g. <c>"Picture Tools"</c>, <c>"Table Design"</c>). Non-empty marks the tab as contextual.</summary>
    public string? ContextualGroup { get; set; }

    /// <summary>Optional CSS color or Arc CSS variable accenting this tab's contextual group banner and indicator.</summary>
    public string? ContextualAccent { get; set; }

    /// <summary>Whether the tab is visible in the tab strip (default <c>true</c>).</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Whether the tab can be selected (default <c>true</c>).</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>Ordered command groups shown when this tab is selected.</summary>
    public IReadOnlyList<RibbonGroup> Groups { get; set; } = Array.Empty<RibbonGroup>();

    /// <summary>True when <see cref="ContextualGroup"/> is non-empty.</summary>
    public bool IsContextual => !string.IsNullOrWhiteSpace(ContextualGroup);

    /// <summary>True when the tab is both visible and enabled.</summary>
    public bool CanSelect => IsVisible && IsEnabled;
}
