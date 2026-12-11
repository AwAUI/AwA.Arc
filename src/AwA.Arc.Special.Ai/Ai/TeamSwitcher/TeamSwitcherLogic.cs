using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure AOT-safe logic behind <see cref="TeamSwitcher"/>: search filtering, monogram extraction, deterministic tinting,
/// slug generation, invite parsing, WCAG contrast ink, and simulated create/join validation (1:1 with <c>TKCode.Arc.TeamSwitcherLogic</c>).
/// </summary>
internal static class TeamSwitcherLogic
{
    /// <summary>The invite codes of <paramref name="invites"/> as one comma-separated line for the join view's note.</summary>
    public static string InviteCodes(IReadOnlyList<TeamSwitcherSimulationInvite> invites)
    {
        if (invites.Count == 0)
        {
            return string.Empty;
        }
        var sb = new StringBuilder();
        for (int i = 0; i < invites.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            sb.Append(InviteCode(invites[i].Code));
        }
        return sb.ToString();
    }

    /// <summary>
    /// Indices of workspaces whose name, plan, or role contains <paramref name="query"/> (case-insensitive, trimmed),
    /// in list order; all indices for an empty query.
    /// </summary>
    public static List<int> Filter(IReadOnlyList<TeamSwitcherWorkspace> workspaces, string? query)
    {
        var result = new List<int>(workspaces.Count);
        string q = query?.Trim() ?? string.Empty;
        for (int i = 0; i < workspaces.Count; i++)
        {
            var w = workspaces[i];
            if (q.Length == 0 || Contains(w.Name, q) || Contains(w.Plan, q) || Contains(w.Role, q))
            {
                result.Add(i);
            }
        }
        return result;
    }

    private static bool Contains(string? text, string query)
        => text is not null && text.Contains(query, StringComparison.CurrentCultureIgnoreCase);

    /// <summary>The letter a tile shows: the first letter or digit grapheme of the name, uppercase; "?" for none.</summary>
    public static string Monogram(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        var enumerator = StringInfo.GetTextElementEnumerator(name.Trim());
        while (enumerator.MoveNext())
        {
            string element = enumerator.GetTextElement();
            if (element.Length > 0 && (char.IsLetterOrDigit(element[0]) || char.IsSurrogate(element[0])))
            {
                return element.ToUpper(CultureInfo.CurrentCulture);
            }
        }
        return "?";
    }

    /// <summary>Which of the five tints (0 = Accent, 1..4 = Series1..Series4) a lettered tile gets: stable FNV-1a hash of name.</summary>
    public static int TintIndex(string? name)
    {
        uint hash = 2166136261u;
        if (name is not null)
        {
            for (int i = 0; i < name.Length; i++)
            {
                hash = (hash ^ char.ToUpperInvariant(name[i])) * 16777619u;
            }
        }
        return (int)(hash % 5u);
    }

    /// <summary>Resolves the theme tint color for <paramref name="tintIndex"/> (0 = Accent, 1..4 = Series1..Series4).</summary>
    public static Color TintColor(ArcDesignTokens tokens, int tintIndex) => tintIndex switch
    {
        0 => tokens.Accent,
        1 => tokens.Series1,
        2 => tokens.Series2,
        3 => tokens.Series3,
        _ => tokens.Series4,
    };

    /// <summary>Picks light or dark ink for a solid brand color using WCAG 2.x relative luminance contrast.</summary>
    public static Color InkOn(Color brand)
    {
        double bg = Luminance(brand);
        double light = Contrast(Luminance(TeamSwitcherTokens.TileInkLight), bg);
        double dark = Contrast(Luminance(TeamSwitcherTokens.TileInkDark), bg);
        return dark > light ? TeamSwitcherTokens.TileInkDark : TeamSwitcherTokens.TileInkLight;
    }

    private static double Contrast(double a, double b) => (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

    private static double Luminance(Color c)
    {
        static double Channel(float s)
            => s <= 0.04045f ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    /// <summary>An id for a created workspace: lowercase kebab-case, unique among <paramref name="taken"/>.</summary>
    public static string Slug(string name, IReadOnlyList<TeamSwitcherWorkspace> existing)
    {
        var builder = new StringBuilder();
        string lower = name.Trim().ToLowerInvariant();
        for (int i = 0; i < lower.Length; i++)
        {
            char c = lower[i];
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }
        string slug = builder.ToString().Trim('-');
        if (slug.Length == 0)
        {
            slug = "workspace";
        }
        var set = new HashSet<string>(existing.Count, StringComparer.Ordinal);
        for (int i = 0; i < existing.Count; i++)
        {
            set.Add(existing[i].Id);
        }
        string candidate = slug;
        for (int n = 2; set.Contains(candidate); n++)
        {
            candidate = slug + "-" + n.ToString(CultureInfo.InvariantCulture);
        }
        return candidate;
    }

    /// <summary>
    /// Extracts the invite code from pasted text: the last path segment of a link (stripping query/fragment),
    /// or the text itself, trimmed and uppercase.
    /// </summary>
    public static string InviteCode(string? invite)
    {
        string text = (invite ?? string.Empty).Trim();
        int query = text.IndexOfAny(['?', '#']);
        if (query >= 0)
        {
            text = text[..query];
        }
        text = text.TrimEnd('/');
        int slash = text.LastIndexOf('/');
        if (slash >= 0)
        {
            text = text[(slash + 1)..];
        }
        return text.Trim().ToUpperInvariant();
    }

    /// <summary>Simulated create: validates non-empty unique name and constructs a 1-member workspace.</summary>
    public static TeamSwitcherWorkspace Create(
        string name,
        IReadOnlyList<TeamSwitcherWorkspace> existing,
        TeamSwitcherLabels labels,
        string? plan = null,
        string? role = null)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            throw new InvalidOperationException(labels.NameRequired);
        }
        for (int i = 0; i < existing.Count; i++)
        {
            if (string.Equals(existing[i].Name.Trim(), trimmed, StringComparison.CurrentCultureIgnoreCase))
            {
                throw new InvalidOperationException(labels.NameTaken(trimmed));
            }
        }
        return new TeamSwitcherWorkspace(Slug(trimmed, existing), trimmed, plan, 1, role);
    }

    /// <summary>Simulated join: matches known simulation invite codes and rejects duplicates or unknown codes.</summary>
    public static TeamSwitcherWorkspace Join(
        string invite,
        IReadOnlyList<TeamSwitcherWorkspace> existing,
        TeamSwitcherLabels labels,
        IReadOnlyList<TeamSwitcherSimulationInvite> invites)
    {
        string code = InviteCode(invite);
        if (code.Length == 0)
        {
            throw new InvalidOperationException(labels.InviteRequired);
        }
        for (int i = 0; i < invites.Count; i++)
        {
            var known = invites[i];
            if (known.Workspace is { } workspace && string.Equals(InviteCode(known.Code), code, StringComparison.Ordinal))
            {
                for (int j = 0; j < existing.Count; j++)
                {
                    if (string.Equals(existing[j].Id, workspace.Id, StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(labels.AlreadyMember(workspace.Name));
                    }
                }
                return workspace;
            }
        }
        throw new InvalidOperationException(labels.InviteInvalid);
    }
}
