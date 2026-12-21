using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AwAUI.Localization;

namespace AwA.Arc.Pro;

/// <summary>Access role assigned to a collaborator in <see cref="ShareAccess"/>.</summary>
public enum ShareRole
{
    Viewer,
    Commenter,
    Editor,
    Admin,
}

/// <summary>General link visibility scope in <see cref="ShareAccess"/>.</summary>
public enum ShareLinkScope
{
    Restricted,
    Workspace,
    AnyoneWithLink,
}

/// <summary>Directory contact suggested while typing in <see cref="ShareAccess"/>.</summary>
public sealed record ShareContact(
    string Name,
    string Email);

/// <summary>Collaborator entry rendered inside <see cref="ShareAccess"/>.</summary>
public sealed record ShareMember(
    string Id,
    string Name,
    string Email,
    ShareRole Role,
    bool IsOwner = false,
    bool Pending = false);

/// <summary>
/// Customizable labels and screen-reader announcements for <see cref="ShareAccess"/>,
/// matching official <c>TKCode.Arc.ShareAccessLabels</c>.
/// </summary>
public sealed class ShareAccessLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ShareAccessLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static ShareAccessLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ShareAccessLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ShareAccessLabels();
        return new ShareAccessLabels
        {
            Title = name => ArcLocalization.Text(localization, "arc.ShareAccess.Title", "Share \u201C{0}\u201D", name),
            InviteField = ArcLocalization.Text(localization, "arc.ShareAccess.InviteField", d.InviteField),
            InvitePlaceholder = ArcLocalization.Text(localization, "arc.ShareAccess.InvitePlaceholder", d.InvitePlaceholder),
            InviteAnotherPlaceholder = ArcLocalization.Text(localization, "arc.ShareAccess.InviteAnotherPlaceholder", d.InviteAnotherPlaceholder),
            InviteRole = ArcLocalization.Text(localization, "arc.ShareAccess.InviteRole", d.InviteRole),
            Invite = ArcLocalization.Text(localization, "arc.ShareAccess.Invite", d.Invite),
            People = ArcLocalization.Text(localization, "arc.ShareAccess.People", d.People),
            General = ArcLocalization.Text(localization, "arc.ShareAccess.General", d.General),
            Role = role => role switch
            {
                ShareRole.Viewer => ArcLocalization.Text(localization, "arc.ShareAccess.RoleViewer", "Viewer"),
                ShareRole.Commenter => ArcLocalization.Text(localization, "arc.ShareAccess.RoleCommenter", "Commenter"),
                ShareRole.Editor => ArcLocalization.Text(localization, "arc.ShareAccess.RoleEditor", "Editor"),
                ShareRole.Admin => ArcLocalization.Text(localization, "arc.ShareAccess.RoleAdmin", "Admin"),
                _ => ArcLocalization.Text(localization, "arc.ShareAccess.RoleViewer", "Viewer"),
            },
            RoleDescription = role => role switch
            {
                ShareRole.Viewer => ArcLocalization.Text(localization, "arc.ShareAccess.RoleDescriptionViewer", "Can open and read"),
                ShareRole.Commenter => ArcLocalization.Text(localization, "arc.ShareAccess.RoleDescriptionCommenter", "Can read and leave comments"),
                ShareRole.Editor => ArcLocalization.Text(localization, "arc.ShareAccess.RoleDescriptionEditor", "Can edit and share"),
                ShareRole.Admin => ArcLocalization.Text(localization, "arc.ShareAccess.RoleDescriptionAdmin", "Full access and settings"),
                _ => ArcLocalization.Text(localization, "arc.ShareAccess.RoleDescriptionViewer", "Can open and read"),
            },
            Owner = ArcLocalization.Text(localization, "arc.ShareAccess.Owner", d.Owner),
            Scope = (scope, organization) => scope switch
            {
                ShareLinkScope.Restricted => ArcLocalization.Text(localization, "arc.ShareAccess.ScopeRestricted", "Restricted"),
                ShareLinkScope.Workspace => string.IsNullOrWhiteSpace(organization)
                    ? ArcLocalization.Text(localization, "arc.ShareAccess.ScopeWorkspace", "Workspace members")
                    : ArcLocalization.Text(localization, "arc.ShareAccess.ScopeWorkspaceOrganization", "Anyone at {0}", organization),
                _ => ArcLocalization.Text(localization, "arc.ShareAccess.ScopeAnyoneWithLink", "Anyone with the link"),
            },
            ScopeDescription = (scope, organization) => scope switch
            {
                ShareLinkScope.Restricted => ArcLocalization.Text(
                    localization, "arc.ShareAccess.ScopeDescriptionRestricted",
                    "Only people with access can open it with the link"),
                ShareLinkScope.Workspace => string.IsNullOrWhiteSpace(organization)
                    ? ArcLocalization.Text(
                        localization, "arc.ShareAccess.ScopeDescriptionWorkspace",
                        "Anyone signed in to your workspace can open it with the link")
                    : ArcLocalization.Text(
                        localization, "arc.ShareAccess.ScopeDescriptionWorkspaceOrganization",
                        "Anyone signed in at {0} can open it with the link", organization),
                _ => ArcLocalization.Text(
                    localization, "arc.ShareAccess.ScopeDescriptionAnyoneWithLink",
                    "Anyone on the internet with the link can open it"),
            },
            ScopePicker = ArcLocalization.Text(localization, "arc.ShareAccess.ScopePicker", d.ScopePicker),
            LinkRolePicker = ArcLocalization.Text(localization, "arc.ShareAccess.LinkRolePicker", d.LinkRolePicker),
            Remove = ArcLocalization.Text(localization, "arc.ShareAccess.Remove", d.Remove),
            RoleButton = (person, role) => ArcLocalization.Text(
                localization, "arc.ShareAccess.RoleButton", "Role of {0}: {1}", person, role),
            You = ArcLocalization.Text(localization, "arc.ShareAccess.You", d.You),
            Pending = ArcLocalization.Text(localization, "arc.ShareAccess.Pending", d.Pending),
            CopyLink = ArcLocalization.Text(localization, "arc.ShareAccess.CopyLink", d.CopyLink),
            Copied = ArcLocalization.Text(localization, "arc.ShareAccess.Copied", d.Copied),
            Done = ArcLocalization.Text(localization, "arc.ShareAccess.Done", d.Done),
            Undo = ArcLocalization.Text(localization, "arc.ShareAccess.Undo", d.Undo),
            RemovedBanner = name => ArcLocalization.Text(localization, "arc.ShareAccess.RemovedBanner", "Removed {0}", name),
            ChangesSaved = ArcLocalization.Text(localization, "arc.ShareAccess.ChangesSaved", d.ChangesSaved),
            NotAnEmail = text => ArcLocalization.Text(
                localization, "arc.ShareAccess.NotAnEmail", "\u201C{0}\u201D is not an email address", text),
            AlreadyShared = email => ArcLocalization.Text(
                localization, "arc.ShareAccess.AlreadyShared", "{0} already has access", email),
            DuplicateChip = email => ArcLocalization.Text(
                localization, "arc.ShareAccess.DuplicateChip", "{0} is already added", email),
            InvitedAnnouncement = (count, role) => count == 1
                ? ArcLocalization.Text(
                    localization, "arc.ShareAccess.InvitedAnnouncementOne", "Invited 1 person as {0}", role)
                : ArcLocalization.Text(
                    localization, "arc.ShareAccess.InvitedAnnouncementMany", "Invited {0} people as {1}", count, role),
            RoleAnnouncement = (person, role) => ArcLocalization.Text(
                localization, "arc.ShareAccess.RoleAnnouncement", "{0} is now {1}", person, role),
            RemovedAnnouncement = person => ArcLocalization.Text(
                localization, "arc.ShareAccess.RemovedAnnouncement", "Removed access for {0}", person),
            RestoredAnnouncement = person => ArcLocalization.Text(
                localization, "arc.ShareAccess.RestoredAnnouncement", "Restored access for {0}", person),
            LinkCopiedAnnouncement = ArcLocalization.Text(
                localization, "arc.ShareAccess.LinkCopiedAnnouncement", d.LinkCopiedAnnouncement),
            InviteFailed = message => ArcLocalization.Text(
                localization, "arc.ShareAccess.InviteFailed", "Could not send the invite. {0}", message),
        };
    }

    /// <summary>The dialog's heading when <see cref="ShareAccess.DocumentName"/> is used: e.g. "Share “Trail notes”".</summary>
    public Func<string, string> Title { get; set; } = static name => $"Share \u201C{name}\u201D";

    /// <summary>Accessible name of the email address input.</summary>
    public string InviteField { get; set; } = "Add people by email";

    /// <summary>Placeholder of the email address input when empty.</summary>
    public string InvitePlaceholder { get; set; } = "Add people by name or email...";

    /// <summary>Placeholder of the email address input when at least one chip is present.</summary>
    public string InviteAnotherPlaceholder { get; set; } = "Add another...";

    /// <summary>Accessible name of the role picker beside the address field.</summary>
    public string InviteRole { get; set; } = "Role for new people";

    /// <summary>The invite submit button text.</summary>
    public string Invite { get; set; } = "Invite";

    /// <summary>The heading over the list of people.</summary>
    public string People { get; set; } = "People with access";

    /// <summary>The heading over the link settings.</summary>
    public string General { get; set; } = "General access";

    /// <summary>Display name of a role in pickers, menus, and announcements.</summary>
    public Func<ShareRole, string> Role { get; set; } = static role => role switch
    {
        ShareRole.Viewer => "Viewer",
        ShareRole.Commenter => "Commenter",
        ShareRole.Editor => "Editor",
        ShareRole.Admin => "Admin",
        _ => "Viewer",
    };

    /// <summary>Short description of a role displayed inside role popovers.</summary>
    public Func<ShareRole, string> RoleDescription { get; set; } = static role => role switch
    {
        ShareRole.Viewer => "Can open and read",
        ShareRole.Commenter => "Can read and leave comments",
        ShareRole.Editor => "Can edit and share",
        ShareRole.Admin => "Full access and settings",
        _ => "Can open and read",
    };

    /// <summary>Plain label shown for the document owner.</summary>
    public string Owner { get; set; } = "Owner";

    /// <summary>The name of a link scope; the organization name is passed in.</summary>
    public Func<ShareLinkScope, string, string> Scope { get; set; } = static (scope, organization) => scope switch
    {
        ShareLinkScope.Restricted => "Restricted",
        ShareLinkScope.Workspace => string.IsNullOrWhiteSpace(organization) ? "Workspace members" : $"Anyone at {organization}",
        _ => "Anyone with the link",
    };

    /// <summary>The description under the link scope; the organization name is passed in.</summary>
    public Func<ShareLinkScope, string, string> ScopeDescription { get; set; } = static (scope, organization) => scope switch
    {
        ShareLinkScope.Restricted => "Only people with access can open it with the link",
        ShareLinkScope.Workspace => string.IsNullOrWhiteSpace(organization)
            ? "Anyone signed in to your workspace can open it with the link"
            : $"Anyone signed in at {organization} can open it with the link",
        _ => "Anyone on the internet with the link can open it",
    };

    /// <summary>Accessible name of the link scope picker.</summary>
    public string ScopePicker { get; set; } = "Who can open the link";

    /// <summary>Accessible name of the link role picker.</summary>
    public string LinkRolePicker { get; set; } = "What people with the link can do";

    /// <summary>The menu entry that removes a member's access.</summary>
    public string Remove { get; set; } = "Remove access";

    /// <summary>Accessible name of a person's role button.</summary>
    public Func<string, string, string> RoleButton { get; set; } = static (person, role) => $"Role of {person}: {role}";

    /// <summary>Badge shown beside the current user's name.</summary>
    public string You { get; set; } = "(you)";

    /// <summary>Pill shown for a pending invitation.</summary>
    public string Pending { get; set; } = "Invite sent";

    /// <summary>Copy link button idle label.</summary>
    public string CopyLink { get; set; } = "Copy link";

    /// <summary>Copy link button confirmation label.</summary>
    public string Copied { get; set; } = "Link copied";

    /// <summary>Done button label.</summary>
    public string Done { get; set; } = "Done";

    /// <summary>Undo button label inside the removal banner.</summary>
    public string Undo { get; set; } = "Undo";

    /// <summary>Removal banner text: removed member's display name.</summary>
    public Func<string, string> RemovedBanner { get; set; } = static name => $"Removed {name}";

    /// <summary>Default footer status message when <see cref="ShareAccess.OnDone"/> is null.</summary>
    public string ChangesSaved { get; set; } = "Changes save automatically";

    /// <summary>Inline validation message when text is not a valid email address.</summary>
    public Func<string, string> NotAnEmail { get; set; } = static text => $"\u201C{text}\u201D is not an email address";

    /// <summary>Inline validation message when an address already has access.</summary>
    public Func<string, string> AlreadyShared { get; set; } = static email => $"{email} already has access";

    /// <summary>Inline validation message when an address is already queued as a chip.</summary>
    public Func<string, string> DuplicateChip { get; set; } = static email => $"{email} is already added";

    /// <summary>Screen-reader announcement after inviting people.</summary>
    public Func<int, string, string> InvitedAnnouncement { get; set; } =
        static (count, role) => count == 1 ? $"Invited 1 person as {role}" : $"Invited {count} people as {role}";

    /// <summary>Screen-reader announcement after changing a role.</summary>
    public Func<string, string, string> RoleAnnouncement { get; set; } = static (person, role) => $"{person} is now {role}";

    /// <summary>Screen-reader announcement after removing a person.</summary>
    public Func<string, string> RemovedAnnouncement { get; set; } = static person => $"Removed access for {person}";

    /// <summary>Screen-reader announcement after restoring a removed person via Undo.</summary>
    public Func<string, string> RestoredAnnouncement { get; set; } = static person => $"Restored access for {person}";

    /// <summary>Screen-reader announcement after copying the link.</summary>
    public string LinkCopiedAnnouncement { get; set; } = "Link copied to clipboard";

    /// <summary>Inline error and announcement when an async invite handler fails.</summary>
    public Func<string, string> InviteFailed { get; set; } = static message => $"Could not send the invite. {message}";
}

/// <summary>
/// AOT-safe email normalization and validation matching official <c>TKCode.Arc.ShareAccessEmail</c>.
/// </summary>
public static partial class ShareAccessEmail
{
    [GeneratedRegex(@"^[^\s@,;<>()\[\]""]+@[^\s@,;<>()\[\]""]+\.[A-Za-z]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    /// <summary>
    /// Trims, extracts the address from <c>"Name &lt;address&gt;"</c> mail-client syntax, validates, and lower-cases.
    /// Returns <see langword="null"/> when the input is not a valid email address.
    /// </summary>
    public static string? Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        string value = text.Trim();
        int open = value.LastIndexOf('<');
        if (open >= 0 && value.EndsWith('>'))
        {
            value = value[(open + 1)..^1].Trim();
        }
        return value.Length > 0 && value.Length <= 254 && Pattern().IsMatch(value)
            ? value.ToLowerInvariant()
            : null;
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="text"/> normalizes to a valid email address.</summary>
    public static bool IsValid(string? text) => Normalize(text) is not null;

    /// <summary>Derives a readable display name from an email local-part (e.g. <c>mira.holt@x.io</c> -&gt; <c>Mira Holt</c>).</summary>
    public static string FormatDisplayName(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }
        int at = email.IndexOf('@', StringComparison.Ordinal);
        string local = at > 0 ? email[..at] : email;
        string[] parts = local.Split(['.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return email;
        }
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            parts[i] = char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p[1..] : string.Empty);
        }
        return string.Join(' ', parts);
    }
}

/// <summary>
/// Ranked prefix/substring directory contact matcher for <see cref="ShareAccess"/> autocomplete.
/// Excludes emails already present in current members or queued chips, ranking prefix matches strictly ahead of substrings.
/// </summary>
public static class ShareAccessDirectoryMatcher
{
    /// <summary>
    /// Returns up to <paramref name="maxResults"/> matching contacts ordered by match relevance:
    /// 0 = Name prefix, 1 = Name word prefix, 2 = Email prefix, 3 = Name substring, 4 = Email substring.
    /// </summary>
    public static List<ShareContact> Match(
        string? query,
        IReadOnlyList<ShareContact>? directory,
        IReadOnlyList<ShareMember> existingMembers,
        IReadOnlyList<string> queuedChips,
        int maxResults = 5)
    {
        var results = new List<ShareContact>();
        if (directory is null || directory.Count == 0 || maxResults <= 0)
        {
            return results;
        }

        string q = query?.Trim() ?? string.Empty;
        if (q.Length == 0)
        {
            return results;
        }

        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < existingMembers.Count; i++)
        {
            if (!string.IsNullOrEmpty(existingMembers[i].Email))
            {
                excluded.Add(existingMembers[i].Email);
            }
        }
        for (int i = 0; i < queuedChips.Count; i++)
        {
            if (!string.IsNullOrEmpty(queuedChips[i]))
            {
                excluded.Add(queuedChips[i]);
            }
        }

        var scored = new List<(int Rank, ShareContact Contact)>(Math.Min(directory.Count, 16));
        for (int i = 0; i < directory.Count; i++)
        {
            var contact = directory[i];
            if (string.IsNullOrWhiteSpace(contact.Email) || excluded.Contains(contact.Email))
            {
                continue;
            }

            int rank = ScoreContact(contact, q);
            if (rank >= 0)
            {
                scored.Add((rank, contact));
            }
        }

        if (scored.Count == 0)
        {
            return results;
        }

        scored.Sort(static (a, b) =>
        {
            int cmp = a.Rank.CompareTo(b.Rank);
            if (cmp != 0) return cmp;
            return StringComparer.OrdinalIgnoreCase.Compare(a.Contact.Name, b.Contact.Name);
        });

        int take = Math.Min(maxResults, scored.Count);
        results.Capacity = take;
        for (int i = 0; i < take; i++)
        {
            results.Add(scored[i].Contact);
        }
        return results;
    }

    internal static int ScoreContact(ShareContact contact, string query)
    {
        string name = contact.Name ?? string.Empty;
        string email = contact.Email ?? string.Empty;

        if (name.StartsWith(query, StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        // Check word-start prefix in name (e.g. "Col" matches "Emma Collins")
        for (int i = 1; i < name.Length; i++)
        {
            if ((name[i - 1] == ' ' || name[i - 1] == '-' || name[i - 1] == '.') &&
                name.AsSpan(i).StartsWith(query.AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }
        }

        if (email.StartsWith(query, StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        if (name.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }

        if (email.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return 4;
        }

        return -1;
    }
}
