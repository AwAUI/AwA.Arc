using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="TeamSwitcher"/> shows or says, in English by default (1:1 with <c>TKCode.Arc.TeamSwitcherLabels</c>).
/// Replace the whole object to localize or reword; texts with values in them are format functions.
/// </summary>
public sealed class TeamSwitcherLabels
{
    /// <summary>The English defaults.</summary>
    public static TeamSwitcherLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static TeamSwitcherLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static TeamSwitcherLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static TeamSwitcherLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new TeamSwitcherLabels
        {
            Trigger = (name, plan) => string.IsNullOrEmpty(plan)
                ? ArcLocalization.Text(localization, "arc.TeamSwitcher.TriggerWithoutPlan", "{0}", name)
                : ArcLocalization.Text(localization, "arc.TeamSwitcher.Trigger", "{0}, {1} plan", name, plan),
            PlanLine = (plan, members) =>
            {
                string? count = members switch
                {
                    null => null,
                    1 => ArcLocalization.Text(localization, "arc.TeamSwitcher.PlanLineMemberOne", "1 member"),
                    { } n => ArcLocalization.Text(localization, "arc.TeamSwitcher.PlanLineMember", "{0} members",
                        n.ToString("N0", CultureInfo.InvariantCulture)),
                };
                return (plan, count) switch
                {
                    ({ Length: > 0 }, { }) => ArcLocalization.Text(localization, "arc.TeamSwitcher.PlanLine", "{0} · {1}", plan, count),
                    ({ Length: > 0 }, null) => ArcLocalization.Text(localization, "arc.TeamSwitcher.PlanLinePlanOnly", "{0}", plan),
                    (_, { }) => ArcLocalization.Text(localization, "arc.TeamSwitcher.PlanLineCountOnly", "{0}", count),
                    _ => string.Empty,
                };
            },
            NoWorkspace = ArcLocalization.Text(localization, "arc.TeamSwitcher.NoWorkspace", d.NoWorkspace),
            Switching = ArcLocalization.Text(localization, "arc.TeamSwitcher.Switching", d.Switching),
            Search = ArcLocalization.Text(localization, "arc.TeamSwitcher.Search", d.Search),
            Workspaces = ArcLocalization.Text(localization, "arc.TeamSwitcher.Workspaces", d.Workspaces),
            ListName = ArcLocalization.Text(localization, "arc.TeamSwitcher.ListName", d.ListName),
            NoMatches = query => ArcLocalization.Text(localization, "arc.TeamSwitcher.NoMatches", "No workspace matches \u201c{0}\u201d", query),
            NoMatchesHint = ArcLocalization.Text(localization, "arc.TeamSwitcher.NoMatchesHint", d.NoMatchesHint),
            Shortcut = (n, mac) => mac
                ? ArcLocalization.Text(localization, "arc.TeamSwitcher.ShortcutMac", "\u2318{0}", n.ToString(CultureInfo.InvariantCulture))
                : ArcLocalization.Text(localization, "arc.TeamSwitcher.Shortcut", "Ctrl {0}", n.ToString(CultureInfo.InvariantCulture)),
            ShortcutName = (n, mac) => mac
                ? ArcLocalization.Text(localization, "arc.TeamSwitcher.ShortcutNameMac", "Command {0}", n.ToString(CultureInfo.InvariantCulture))
                : ArcLocalization.Text(localization, "arc.TeamSwitcher.ShortcutName", "Control {0}", n.ToString(CultureInfo.InvariantCulture)),
            Current = ArcLocalization.Text(localization, "arc.TeamSwitcher.Current", d.Current),
            CreateWorkspace = ArcLocalization.Text(localization, "arc.TeamSwitcher.CreateWorkspace", d.CreateWorkspace),
            JoinWorkspace = ArcLocalization.Text(localization, "arc.TeamSwitcher.JoinWorkspace", d.JoinWorkspace),
            Back = ArcLocalization.Text(localization, "arc.TeamSwitcher.Back", d.Back),
            NameLabel = ArcLocalization.Text(localization, "arc.TeamSwitcher.NameLabel", d.NameLabel),
            NamePlaceholder = ArcLocalization.Text(localization, "arc.TeamSwitcher.NamePlaceholder", d.NamePlaceholder),
            NameDescription = ArcLocalization.Text(localization, "arc.TeamSwitcher.NameDescription", d.NameDescription),
            Create = ArcLocalization.Text(localization, "arc.TeamSwitcher.Create", d.Create),
            InviteLabel = ArcLocalization.Text(localization, "arc.TeamSwitcher.InviteLabel", d.InviteLabel),
            InvitePlaceholder = ArcLocalization.Text(localization, "arc.TeamSwitcher.InvitePlaceholder", d.InvitePlaceholder),
            InviteDescription = ArcLocalization.Text(localization, "arc.TeamSwitcher.InviteDescription", d.InviteDescription),
            SampleInvites = codes => ArcLocalization.Text(localization, "arc.TeamSwitcher.SampleInvites", "Sample invites: {0}", codes),
            Join = ArcLocalization.Text(localization, "arc.TeamSwitcher.Join", d.Join),
            Cancel = ArcLocalization.Text(localization, "arc.TeamSwitcher.Cancel", d.Cancel),
            NameRequired = ArcLocalization.Text(localization, "arc.TeamSwitcher.NameRequired", d.NameRequired),
            InviteRequired = ArcLocalization.Text(localization, "arc.TeamSwitcher.InviteRequired", d.InviteRequired),
            NameTaken = name => ArcLocalization.Text(localization, "arc.TeamSwitcher.NameTaken",
                "You already have a workspace called \u201c{0}\u201d.", name),
            InviteInvalid = ArcLocalization.Text(localization, "arc.TeamSwitcher.InviteInvalid", d.InviteInvalid),
            AlreadyMember = name => ArcLocalization.Text(localization, "arc.TeamSwitcher.AlreadyMember", "You are already a member of {0}.", name),
            GenericError = ArcLocalization.Text(localization, "arc.TeamSwitcher.GenericError", d.GenericError),
            SwitchingTo = name => ArcLocalization.Text(localization, "arc.TeamSwitcher.SwitchingTo", "Switching to {0}", name),
            SwitchedTo = name => ArcLocalization.Text(localization, "arc.TeamSwitcher.SwitchedTo", "Switched to {0}", name),
            SwitchFailed = (name, error) => ArcLocalization.Text(localization, "arc.TeamSwitcher.SwitchFailed", "Could not switch to {0}. {1}", name, error),
            Created = name => ArcLocalization.Text(localization, "arc.TeamSwitcher.Created", "Created {0}", name),
            Joined = name => ArcLocalization.Text(localization, "arc.TeamSwitcher.Joined", "Joined {0}", name),
            Simulated = ArcLocalization.Text(localization, "arc.TeamSwitcher.Simulated", d.Simulated),
        };
    }

    /// <summary>The trigger's accessible name, from the workspace and its plan: "Northwind, Enterprise plan".</summary>
    public Func<string, string?, string> Trigger { get; init; } =
        (name, plan) => string.IsNullOrEmpty(plan) ? name : name + ", " + plan + " plan";

    /// <summary>The line under a name: the plan and the member count, "Enterprise · 214 members".</summary>
    public Func<string?, int?, string> PlanLine { get; init; } = (plan, members) =>
    {
        string? count = members switch
        {
            null => null,
            1 => "1 member",
            { } n => n.ToString("N0", CultureInfo.InvariantCulture) + " members",
        };
        return (plan, count) switch
        {
            ({ Length: > 0 }, { }) => plan + " · " + count,
            ({ Length: > 0 }, null) => plan!,
            (_, { }) => count,
            _ => string.Empty,
        };
    };

    /// <summary>The trigger's name line, and the menu's list, when there is no workspace.</summary>
    public string NoWorkspace { get; init; } = "No workspace";

    /// <summary>The shimmering line on the trigger while a workspace loads.</summary>
    public string Switching { get; init; } = "Switching…";

    /// <summary>The search field's placeholder and accessible name.</summary>
    public string Search { get; init; } = "Find a workspace…";

    /// <summary>The heading over the list.</summary>
    public string Workspaces { get; init; } = "Workspaces";

    /// <summary>The list's accessible name for screen readers.</summary>
    public string ListName { get; init; } = "Your workspaces";

    /// <summary>What the list says when nothing matches the search.</summary>
    public Func<string, string> NoMatches { get; init; } = query => "No workspace matches \u201c" + query + "\u201d";

    /// <summary>The hint under <see cref="NoMatches"/>: Enter opens Create workspace with the name filled in.</summary>
    public string NoMatchesHint { get; init; } = "Press Enter to create it";

    /// <summary>The keyboard shortcut of the nth workspace (1 to 9). The flag is true on macOS/iOS (Command), false elsewhere (Ctrl).</summary>
    public Func<int, bool, string> Shortcut { get; init; } =
        (n, mac) => (mac ? "\u2318" : "Ctrl ") + n.ToString(CultureInfo.InvariantCulture);

    /// <summary>The shortcut as screen readers read it: "Command 1", "Control 1".</summary>
    public Func<int, bool, string> ShortcutName { get; init; } =
        (n, mac) => (mac ? "Command " : "Control ") + n.ToString(CultureInfo.InvariantCulture);

    /// <summary>Added to the accessible name of the active workspace's row.</summary>
    public string Current { get; init; } = "current";

    /// <summary>The action row and the title of the create view.</summary>
    public string CreateWorkspace { get; init; } = "Create workspace";

    /// <summary>The action row and the title of the join view.</summary>
    public string JoinWorkspace { get; init; } = "Join with invite";

    /// <summary>The back button of the create and join views.</summary>
    public string Back { get; init; } = "Back";

    /// <summary>The create view's field label.</summary>
    public string NameLabel { get; init; } = "Workspace name";

    /// <summary>The create view's field placeholder.</summary>
    public string NamePlaceholder { get; init; } = "Acme Inc.";

    /// <summary>The create view's note under the field.</summary>
    public string NameDescription { get; init; } = "You will be its owner. You can invite people next.";

    /// <summary>The create view's submit button.</summary>
    public string Create { get; init; } = "Create";

    /// <summary>The join view's field label.</summary>
    public string InviteLabel { get; init; } = "Invite link or code";

    /// <summary>The join view's field placeholder.</summary>
    public string InvitePlaceholder { get; init; } = "Paste a link or a code";

    /// <summary>The join view's note under the field (a simulation shows its invite codes here instead).</summary>
    public string InviteDescription { get; init; } = "Ask a workspace admin for an invite.";

    /// <summary>The join view's note while a simulation with invites runs: the codes it accepts.</summary>
    public Func<string, string> SampleInvites { get; init; } = codes => "Sample invites: " + codes;

    /// <summary>The join view's submit button.</summary>
    public string Join { get; init; } = "Join";

    /// <summary>The cancel button of the create and join views.</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>The error when the name is empty.</summary>
    public string NameRequired { get; init; } = "Enter a name for the workspace.";

    /// <summary>The error when the invite is empty.</summary>
    public string InviteRequired { get; init; } = "Paste an invite link or code.";

    /// <summary>The simulated create's error for a name already in the list.</summary>
    public Func<string, string> NameTaken { get; init; } = name => "You already have a workspace called \u201c" + name + "\u201d.";

    /// <summary>The simulated join's error for an invite it does not know.</summary>
    public string InviteInvalid { get; init; } = "This invite is invalid or has expired.";

    /// <summary>The simulated join's error for an invite to a workspace you are already in.</summary>
    public Func<string, string> AlreadyMember { get; init; } = name => "You are already a member of " + name + ".";

    /// <summary>The fallback error when a delegate throws an exception without a message.</summary>
    public string GenericError { get; init; } = "Something went wrong. Try again.";

    /// <summary>Announced when a switch starts.</summary>
    public Func<string, string> SwitchingTo { get; init; } = name => "Switching to " + name;

    /// <summary>Announced when a switch has finished.</summary>
    public Func<string, string> SwitchedTo { get; init; } = name => "Switched to " + name;

    /// <summary>Announced when a switch failed (with the error's message).</summary>
    public Func<string, string, string> SwitchFailed { get; init; } = (name, error) => "Could not switch to " + name + ". " + error;

    /// <summary>Announced when a workspace was created.</summary>
    public Func<string, string> Created { get; init; } = name => "Created " + name;

    /// <summary>Announced when a workspace was joined.</summary>
    public Func<string, string> Joined { get; init; } = name => "Joined " + name;

    /// <summary>Added to an announcement when a simulated switch, create or join did the work.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was sent";

    /// <summary>Formats an announcement with the simulated note.</summary>
    internal string WithSimulated(string text, bool simulated) => simulated ? text + ". " + Simulated + "." : text;
}
