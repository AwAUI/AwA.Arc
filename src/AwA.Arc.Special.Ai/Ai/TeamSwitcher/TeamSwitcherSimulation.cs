using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>An invite the simulated join of a <see cref="TeamSwitcherSimulation"/> accepts, and the workspace it joins.</summary>
public sealed class TeamSwitcherSimulationInvite
{
    /// <summary>The code, such as "ADATUM-4821"; matches ignoring case, on its own or as the last path segment of a link.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>The workspace the code joins.</summary>
    public TeamSwitcherWorkspace? Workspace { get; set; }
}

/// <summary>
/// Simulated workspaces for a <see cref="TeamSwitcher"/> that has no <see cref="TeamSwitcher.Workspaces"/>, for demos
/// and prototypes: the list it shows, the invites its simulated join accepts, and what its simulated create makes.
/// </summary>
public sealed class TeamSwitcherSimulation
{
    /// <summary>The workspaces the switcher shows, in order (the first nine get Cmd/Ctrl+1 to 9).</summary>
    public IReadOnlyList<TeamSwitcherWorkspace> Workspaces { get; set; } = [];

    /// <summary>The invites the simulated join accepts.</summary>
    public IReadOnlyList<TeamSwitcherSimulationInvite> Invites { get; set; } = [];

    /// <summary>The plan of a workspace the simulated create makes, such as "Free"; null shows none.</summary>
    public string? CreatedPlan { get; set; }

    /// <summary>Your role in a workspace the simulated create makes, such as "Owner"; null shows none.</summary>
    public string? CreatedRole { get; set; }

    /// <summary>Creates the rich built-in SaaS workspace simulation with sample invites.</summary>
    public static TeamSwitcherSimulation CreateDefault() => new()
    {
        Workspaces =
        [
            new("ws-arc", "Arc Studio", "Enterprise", 214, "Owner"),
            new("ws-northwind", "Northwind Core", "Pro", 31, "Admin"),
            new("ws-kestrel", "Kestrel Research", "Business", 86, "Member"),
            new("ws-fabrikam", "Fabrikam Cloud", "Pro", 12, "Admin"),
            new("ws-personal", "Personal Sandbox", "Free", 1, "Owner"),
            new("ws-proseware", "Proseware Global", "Enterprise", 1280, "Guest"),
        ],
        Invites =
        [
            new() { Code = "ADATUM-4821", Workspace = new("adatum", "Adatum", "Pro", 18, "Member") },
            new() { Code = "TAILSPIN-0917", Workspace = new("tailspin", "Tailspin Toys", "Business", 57, "Member") },
        ],
        CreatedPlan = "Free",
        CreatedRole = "Owner",
    };
}
