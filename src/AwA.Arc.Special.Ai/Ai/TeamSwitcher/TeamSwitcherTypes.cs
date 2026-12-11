using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Workspace entry (organization, team, project or store) shown in <see cref="TeamSwitcher"/> and
/// <see cref="TeamSwitcherTile"/>. Backward-compatible positional record with optional brand mark and colors.
/// </summary>
public sealed record TeamSwitcherWorkspace(
    string Id,
    string Name,
    string? Plan = null,
    int? Members = null,
    string? Role = null)
{
    /// <summary>
    /// Optional 24 × 24 brand mark drawn in the tile instead of the first letter, scaled with the tile.
    /// Null draws the uppercase monogram letter.
    /// </summary>
    public SvgDocument? Logo { get; init; }

    /// <summary>
    /// Optional solid brand color for the tile background. Null tints the tile from the theme's accent and series
    /// colors deterministically from <see cref="Name"/>.
    /// </summary>
    public Color? TileBackground { get; init; }

    /// <summary>
    /// Optional color for the letter or mark on <see cref="TileBackground"/>. Null selects light or dark ink via
    /// WCAG relative luminance contrast (or the tint color on a tinted tile).
    /// </summary>
    public Color? TileForeground { get; init; }
}

/// <summary>How a workspace joined the list of a <see cref="TeamSwitcher"/>.</summary>
public enum TeamSwitcherAddKind
{
    /// <summary>Made with Create workspace.</summary>
    Created,

    /// <summary>Joined with an invite link or code.</summary>
    Joined,
}

/// <summary>Which view the <see cref="TeamSwitcher"/> menu currently shows.</summary>
public enum TeamSwitcherView
{
    /// <summary>Search, the workspaces list, and the Create / Join actions.</summary>
    List,

    /// <summary>The inline Create workspace form.</summary>
    Create,

    /// <summary>The inline Join with invite form.</summary>
    Join,
}

/// <summary>What the second line of the <see cref="TeamSwitcher"/> trigger shows.</summary>
public enum TeamSwitcherFaceLine
{
    /// <summary>The plan and member count.</summary>
    Plan,

    /// <summary>A shimmering "Switching…" while the workspace loads.</summary>
    Switching,

    /// <summary>Why the last switch failed, with an alert icon.</summary>
    Error,
}

/// <summary>Arguments for <see cref="TeamSwitcher.OnValueChanged"/>: the workspace that is now active.</summary>
public sealed class TeamSwitcherValueChangedEventArgs : EventArgs
{
    public TeamSwitcherValueChangedEventArgs(TeamSwitcherWorkspace workspace, TeamSwitcherWorkspace? previous)
    {
        Workspace = workspace;
        Previous = previous;
    }

    /// <summary>The id of the workspace that is now active.</summary>
    public string Id => Workspace.Id;

    /// <summary>The workspace that is now active.</summary>
    public TeamSwitcherWorkspace Workspace { get; }

    /// <summary>The workspace that was active before, if any.</summary>
    public TeamSwitcherWorkspace? Previous { get; }
}

/// <summary>Arguments for <see cref="TeamSwitcher.OnSwitchFailed"/>: the workspace that could not load and why.</summary>
public sealed class TeamSwitcherSwitchFailedEventArgs : EventArgs
{
    public TeamSwitcherSwitchFailedEventArgs(TeamSwitcherWorkspace workspace, Exception error)
    {
        Workspace = workspace;
        Error = error;
    }

    /// <summary>The workspace the switch was going to.</summary>
    public TeamSwitcherWorkspace Workspace { get; }

    /// <summary>What the switch delegate threw; its message is shown on the trigger.</summary>
    public Exception Error { get; }
}

/// <summary>Arguments for <see cref="TeamSwitcher.OnWorkspaceAdded"/>: a workspace created or joined from the menu.</summary>
public sealed class TeamSwitcherWorkspaceAddedEventArgs : EventArgs
{
    public TeamSwitcherWorkspaceAddedEventArgs(TeamSwitcherWorkspace workspace, TeamSwitcherAddKind kind, bool isSimulated)
    {
        Workspace = workspace;
        Kind = kind;
        IsSimulated = isSimulated;
    }

    /// <summary>The new workspace.</summary>
    public TeamSwitcherWorkspace Workspace { get; }

    /// <summary>Whether it was created or joined.</summary>
    public TeamSwitcherAddKind Kind { get; }

    /// <summary>True when the switcher's built-in simulation created or joined it (no delegate was set).</summary>
    public bool IsSimulated { get; }
}

/// <summary>Arguments for <see cref="TeamSwitcher.OnOpenChanged"/>.</summary>
public sealed class TeamSwitcherOpenChangedEventArgs : EventArgs
{
    public TeamSwitcherOpenChangedEventArgs(bool isOpen) => IsOpen = isOpen;

    /// <summary>True when the menu opened, false when it closed.</summary>
    public bool IsOpen { get; }
}
