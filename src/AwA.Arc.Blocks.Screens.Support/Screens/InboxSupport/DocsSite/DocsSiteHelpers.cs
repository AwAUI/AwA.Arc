using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AwA.Arc.Blocks;

internal readonly record struct DocsPageEntry(
    DocsSection Section,
    DocsPage Page,
    IReadOnlyList<DocsPage> Ancestors,
    bool IsApiReference);

internal readonly record struct DocsSearchResult(
    string Key,
    string SectionLabel,
    string PageId,
    string? HeadingId,
    string Title,
    string? Subtitle,
    string? Method,
    bool IsHeading,
    int Score);

internal enum DocsInlineKind
{
    Text,
    Code,
    Link,
    Bold,
}

internal readonly record struct DocsInlineSegment(
    DocsInlineKind Kind,
    string Text,
    string? TargetPageId = null,
    string? TargetHeadingId = null);

internal enum DocsSyntaxKind
{
    Plain,
    Comment,
    String,
    Keyword,
    Number,
    Flag,
    Property,
}

internal readonly record struct DocsSyntaxToken(DocsSyntaxKind Kind, string Text);

internal static partial class DocsSiteHelpers
{
    // Single-pass source-generated regex for syntax highlighting (100% Native AOT safe, zero external libs).
    [GeneratedRegex(
        @"(?<comment>//[^\n]*|#[^\n]*)|(?<string>""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'|`(?:\\.|[^`\\])*`)|(?<prop>\b[A-Za-z_][A-Za-z0-9_]*(?=\s*:))|(?<flag>--?[A-Za-z][A-Za-z0-9-]*)|(?<keyword>\b(?:import|from|export|const|let|var|async|await|return|if|else|for|of|in|new|def|print|True|False|None|true|false|null|curl|npm|pnpm|pip|uv|install|add|function)\b)|(?<number>\b\d+(?:[._]\d+)*\b)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex SyntaxRegex();

    // Inline parser supporting `code`, [label](page-id#heading-id), and **bold**.
    [GeneratedRegex(
        @"(?<code>`[^`]+`)|(?<link>\[(?<label>[^\]]+)\]\((?<href>[^)]+)\))|(?<bold>\*\*[^*]+\*\*)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex InlineRegex();

    private static readonly string[] s_monthAbbrev =
    [
        "Jan", "Feb", "Mar", "Apr", "May", "Jun",
        "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
    ];

    /// <summary>Returns true if a section contains at least one endpoint page (recursively), placing it in the API reference tab.</summary>
    public static bool SectionHasEndpoints(DocsSection section)
    {
        for (int i = 0; i < section.Pages.Count; i++)
        {
            if (PageTreeHasEndpoint(section.Pages[i])) return true;
        }
        return false;
    }

    private static bool PageTreeHasEndpoint(DocsPage page)
    {
        if (page.Endpoint is not null) return true;
        if (page.Children is null) return false;
        for (int i = 0; i < page.Children.Count; i++)
        {
            if (PageTreeHasEndpoint(page.Children[i])) return true;
        }
        return false;
    }

    /// <summary>
    /// Returns true if <paramref name="page"/> is available on <paramref name="selectedVersionId"/>.
    /// Pages with a newer <see cref="DocsPage.AddedIn"/> than the selected version are hidden (with their children).
    /// </summary>
    public static bool IsPageVisibleInVersion(DocsPage page, string selectedVersionId, IReadOnlyList<DocsVersion> versions)
    {
        if (string.IsNullOrWhiteSpace(page.AddedIn) || string.IsNullOrWhiteSpace(selectedVersionId))
        {
            return true;
        }

        int addedIdx = FindVersionIndex(versions, page.AddedIn);
        int selectedIdx = FindVersionIndex(versions, selectedVersionId);

        // Versions list is ordered newest-first (index 0 = latest).
        // If addedIdx < selectedIdx, the page was added in a NEWER version than selected -> hide it.
        if (addedIdx >= 0 && selectedIdx >= 0)
        {
            return addedIdx >= selectedIdx;
        }

        // Fallback to ISO date string comparison (e.g. "2026-09-01" > "2025-04-15").
        return string.CompareOrdinal(page.AddedIn, selectedVersionId) <= 0;
    }

    public static int FindVersionIndex(IReadOnlyList<DocsVersion> versions, string versionId)
    {
        for (int i = 0; i < versions.Count; i++)
        {
            if (string.Equals(versions[i].Id, versionId, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Filters all sections and nested page trees for the active API version.</summary>
    public static List<DocsSection> FilterSectionsForVersion(
        IReadOnlyList<DocsSection> sections,
        string selectedVersionId,
        IReadOnlyList<DocsVersion> versions)
    {
        var result = new List<DocsSection>(sections.Count);
        for (int i = 0; i < sections.Count; i++)
        {
            var filteredPages = FilterPagesForVersion(sections[i].Pages, selectedVersionId, versions);
            if (filteredPages.Count > 0)
            {
                result.Add(sections[i] with { Pages = filteredPages });
            }
        }
        return result;
    }

    private static List<DocsPage> FilterPagesForVersion(
        IReadOnlyList<DocsPage> pages,
        string selectedVersionId,
        IReadOnlyList<DocsVersion> versions)
    {
        var list = new List<DocsPage>(pages.Count);
        for (int i = 0; i < pages.Count; i++)
        {
            var p = pages[i];
            if (!IsPageVisibleInVersion(p, selectedVersionId, versions)) continue;

            if (p.Children is { Count: > 0 })
            {
                var visibleChildren = FilterPagesForVersion(p.Children, selectedVersionId, versions);
                list.Add(visibleChildren.Count == p.Children.Count ? p : p with { Children = visibleChildren });
            }
            else
            {
                list.Add(p);
            }
        }
        return list;
    }

    /// <summary>Flattens visible sections into depth-first reading order for Prev/Next, breadcrumbs, and lookup.</summary>
    public static List<DocsPageEntry> FlattenDepthFirst(IReadOnlyList<DocsSection> sections)
    {
        var entries = new List<DocsPageEntry>(32);
        var stack = new List<DocsPage>(4);

        for (int s = 0; s < sections.Count; s++)
        {
            var sec = sections[s];
            bool isApi = SectionHasEndpoints(sec);
            WalkPages(sec, sec.Pages, isApi, stack, entries);
        }
        return entries;
    }

    private static void WalkPages(
        DocsSection section,
        IReadOnlyList<DocsPage> pages,
        bool isApi,
        List<DocsPage> ancestors,
        List<DocsPageEntry> acc)
    {
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            var ancestorCopy = ancestors.Count == 0 ? Array.Empty<DocsPage>() : ancestors.ToArray();
            acc.Add(new DocsPageEntry(section, page, ancestorCopy, isApi));

            if (page.Children is { Count: > 0 })
            {
                ancestors.Add(page);
                WalkPages(section, page.Children, isApi, ancestors, acc);
                ancestors.RemoveAt(ancestors.Count - 1);
            }
        }
    }

    public static List<DocsBlock.Heading> ExtractHeadings(DocsPage page)
    {
        var headings = new List<DocsBlock.Heading>(8);
        for (int i = 0; i < page.Blocks.Count; i++)
        {
            if (page.Blocks[i] is DocsBlock.Heading h)
            {
                headings.Add(h);
            }
        }
        return headings;
    }

    /// <summary>Replaces <c>{{version}}</c> placeholders in code samples with the active API version ID.</summary>
    public static string SubstituteVersion(string code, string versionId)
        => string.IsNullOrEmpty(code) ? "" : code.Replace("{{version}}", versionId, StringComparison.Ordinal);

    /// <summary>Formats an ISO date such as <c>"2026-11-04"</c> into <c>"Updated Nov 4, 2026"</c>.</summary>
    public static string FormatUpdatedDate(string isoDate)
    {
        if (string.IsNullOrWhiteSpace(isoDate)) return "";
        if (DateOnly.TryParseExact(isoDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            return $"Updated {s_monthAbbrev[d.Month - 1]} {d.Day}, {d.Year}";
        }
        return isoDate.StartsWith("Updated", StringComparison.OrdinalIgnoreCase) ? isoDate : "Updated " + isoDate;
    }

    /// <summary>Builds search results over all visible pages and—once a query is typed—every section heading.</summary>
    public static List<DocsSearchResult> Search(IReadOnlyList<DocsPageEntry> entries, string query)
    {
        string trimmed = (query ?? "").Trim();
        var results = new List<DocsSearchResult>(24);

        if (string.IsNullOrEmpty(trimmed))
        {
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                results.Add(new DocsSearchResult(
                    Key: "page:" + e.Page.Id,
                    SectionLabel: e.Section.Label,
                    PageId: e.Page.Id,
                    HeadingId: null,
                    Title: e.Page.Title,
                    Subtitle: e.Page.Endpoint is { } ep ? ep.Path : e.Page.Description,
                    Method: e.Page.Endpoint?.Method,
                    IsHeading: false,
                    Score: 100 - i));
            }
            return results;
        }

        string[] terms = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var p = e.Page;
            string epMethod = p.Endpoint?.Method ?? "";
            string epPath = p.Endpoint?.Path ?? "";

            int pageScore = ScoreTerms(terms, p.Title, epPath, epMethod, p.Description, e.Section.Label);
            if (pageScore > 0)
            {
                results.Add(new DocsSearchResult(
                    Key: "page:" + p.Id,
                    SectionLabel: e.Section.Label,
                    PageId: p.Id,
                    HeadingId: null,
                    Title: p.Title,
                    Subtitle: p.Endpoint is { } ep2 ? ep2.Path : p.Description,
                    Method: p.Endpoint?.Method,
                    IsHeading: false,
                    Score: pageScore + 10));
            }

            // Add matching section headings once the user types
            for (int b = 0; b < p.Blocks.Count; b++)
            {
                if (p.Blocks[b] is not DocsBlock.Heading h) continue;
                int hScore = ScoreTerms(terms, h.Text, h.Id, "", p.Title, e.Section.Label);
                if (hScore > 0)
                {
                    results.Add(new DocsSearchResult(
                        Key: "heading:" + p.Id + "#" + h.Id,
                        SectionLabel: e.Section.Label,
                        PageId: p.Id,
                        HeadingId: h.Id,
                        Title: h.Text,
                        Subtitle: p.Title,
                        Method: null,
                        IsHeading: true,
                        Score: hScore));
                }
            }
        }

        results.Sort(static (a, b) => b.Score.CompareTo(a.Score));
        return results;
    }

    private static int ScoreTerms(string[] terms, string primary, string secondaryA, string secondaryB, string tertiary, string quaternary)
    {
        int total = 0;
        for (int i = 0; i < terms.Length; i++)
        {
            string t = terms[i];
            if (primary.Contains(t, StringComparison.OrdinalIgnoreCase))
            {
                total += primary.StartsWith(t, StringComparison.OrdinalIgnoreCase) ? 40 : 25;
            }
            else if (secondaryA.Contains(t, StringComparison.OrdinalIgnoreCase)
                || secondaryB.Contains(t, StringComparison.OrdinalIgnoreCase))
            {
                total += 18;
            }
            else if (tertiary.Contains(t, StringComparison.OrdinalIgnoreCase))
            {
                total += 10;
            }
            else if (quaternary.Contains(t, StringComparison.OrdinalIgnoreCase))
            {
                total += 5;
            }
            else
            {
                return 0;
            }
        }
        return total;
    }

    /// <summary>Parses inline <c>`code`</c>, <c>[label](page-id#heading-id)</c>, and <c>**bold**</c> segments.</summary>
    public static List<DocsInlineSegment> ParseInline(string text)
    {
        var segments = new List<DocsInlineSegment>(8);
        if (string.IsNullOrEmpty(text)) return segments;

        int pos = 0;
        foreach (Match m in InlineRegex().Matches(text))
        {
            if (m.Index > pos)
            {
                segments.Add(new DocsInlineSegment(DocsInlineKind.Text, text[pos..m.Index]));
            }

            if (m.Groups["code"].Success)
            {
                string raw = m.Groups["code"].Value;
                segments.Add(new DocsInlineSegment(DocsInlineKind.Code, raw[1..^1]));
            }
            else if (m.Groups["link"].Success)
            {
                string label = m.Groups["label"].Value;
                string href = m.Groups["href"].Value.Trim();
                int hashIdx = href.IndexOf('#');
                string? targetPage = hashIdx >= 0 ? href[..hashIdx] : href;
                string? targetHeading = hashIdx >= 0 && hashIdx + 1 < href.Length ? href[(hashIdx + 1)..] : null;
                segments.Add(new DocsInlineSegment(DocsInlineKind.Link, label, targetPage, targetHeading));
            }
            else if (m.Groups["bold"].Success)
            {
                string raw = m.Groups["bold"].Value;
                segments.Add(new DocsInlineSegment(DocsInlineKind.Bold, raw[2..^2]));
            }

            pos = m.Index + m.Length;
        }

        if (pos < text.Length)
        {
            segments.Add(new DocsInlineSegment(DocsInlineKind.Text, text[pos..]));
        }

        return segments;
    }

    /// <summary>Tokenizes a single line of code in one compiled regex pass.</summary>
    public static List<DocsSyntaxToken> HighlightLine(string line)
    {
        var tokens = new List<DocsSyntaxToken>(12);
        if (string.IsNullOrEmpty(line))
        {
            tokens.Add(new DocsSyntaxToken(DocsSyntaxKind.Plain, " "));
            return tokens;
        }

        int pos = 0;
        foreach (Match m in SyntaxRegex().Matches(line))
        {
            if (m.Index > pos)
            {
                tokens.Add(new DocsSyntaxToken(DocsSyntaxKind.Plain, line[pos..m.Index]));
            }

            DocsSyntaxKind kind = m.Groups["comment"].Success ? DocsSyntaxKind.Comment
                : m.Groups["string"].Success ? DocsSyntaxKind.String
                : m.Groups["prop"].Success ? DocsSyntaxKind.Property
                : m.Groups["flag"].Success ? DocsSyntaxKind.Flag
                : m.Groups["keyword"].Success ? DocsSyntaxKind.Keyword
                : DocsSyntaxKind.Number;

            tokens.Add(new DocsSyntaxToken(kind, m.Value));
            pos = m.Index + m.Length;
        }

        if (pos < line.Length)
        {
            tokens.Add(new DocsSyntaxToken(DocsSyntaxKind.Plain, line[pos..]));
        }

        return tokens;
    }

    /// <summary>Serializes the active <see cref="DocsPage"/> into clean Markdown for "Copy page as Markdown".</summary>
    public static string ExportPageAsMarkdown(DocsPage page, DocsProduct product, string versionId, string activeLanguage)
    {
        var sb = new StringBuilder(1024);
        sb.Append("# ").AppendLine(page.Title);
        sb.AppendLine();
        if (!string.IsNullOrWhiteSpace(page.Description))
        {
            sb.AppendLine(page.Description);
            sb.AppendLine();
        }

        if (page.Endpoint is { } ep)
        {
            sb.Append('`').Append(ep.Method.ToUpperInvariant()).Append(' ')
              .Append(product.BaseUrl.TrimEnd('/')).Append(ep.Path).AppendLine("`");
            sb.AppendLine();
        }

        for (int i = 0; i < page.Blocks.Count; i++)
        {
            switch (page.Blocks[i])
            {
                case DocsBlock.Heading h:
                    sb.Append(h.Level <= 2 ? "## " : "### ").AppendLine(h.Text);
                    sb.AppendLine();
                    break;

                case DocsBlock.Paragraph p:
                    sb.AppendLine(p.Text);
                    sb.AppendLine();
                    break;

                case DocsBlock.List l:
                    for (int k = 0; k < l.Items.Count; k++)
                    {
                        sb.Append(l.Ordered ? $"{k + 1}. " : "- ").AppendLine(l.Items[k]);
                    }
                    sb.AppendLine();
                    break;

                case DocsBlock.Callout c:
                    sb.Append("> **").Append(c.Title).Append("** (").Append(c.Tone).AppendLine(")");
                    sb.Append("> ").AppendLine(c.Body);
                    sb.AppendLine();
                    break;

                case DocsBlock.Code code when code.Samples.Count > 0:
                    var sample = SelectCodeSample(code.Samples, activeLanguage);
                    sb.Append("```").AppendLine(sample.Language);
                    sb.AppendLine(SubstituteVersion(sample.Code, versionId).TrimEnd());
                    sb.AppendLine("```");
                    sb.AppendLine();
                    break;

                case DocsBlock.Params prms:
                    if (!string.IsNullOrWhiteSpace(prms.Title))
                    {
                        sb.Append("### ").AppendLine(prms.Title);
                        sb.AppendLine();
                    }
                    for (int k = 0; k < prms.Items.Count; k++)
                    {
                        var item = prms.Items[k];
                        sb.Append("- `").Append(item.Name).Append("` (`").Append(item.Type).Append('`');
                        if (item.Required) sb.Append(", required");
                        if (!string.IsNullOrEmpty(item.DefaultValue)) sb.Append(", default: ").Append(item.DefaultValue);
                        sb.Append("): ").AppendLine(item.Description);
                    }
                    sb.AppendLine();
                    break;
            }
        }

        return sb.ToString().TrimEnd() + "\n";
    }

    public static DocsCodeSample SelectCodeSample(IReadOnlyList<DocsCodeSample> samples, string preferredLanguage)
    {
        for (int i = 0; i < samples.Count; i++)
        {
            if (string.Equals(samples[i].Language, preferredLanguage, StringComparison.OrdinalIgnoreCase))
            {
                return samples[i];
            }
        }
        return samples[0];
    }

    public static string BuildEditUrl(DocsProduct product, DocsPage page)
    {
        if (string.IsNullOrWhiteSpace(product.Repo)) return "";
        string repo = product.Repo.TrimEnd('/');
        string source = string.IsNullOrWhiteSpace(page.Source) ? $"docs/{page.Id}.mdx" : page.Source.TrimStart('/');
        return $"{repo}/blob/main/{source}";
    }

    public static string FormatMethodBadgeClass(string method) => method.ToUpperInvariant() switch
    {
        "GET" => "text-success bg-success-subtle border-success/20",
        "POST" => "text-accent bg-accent-subtle border-accent/20",
        "PUT" or "PATCH" => "text-warning bg-warning-subtle border-warning/20",
        "DELETE" => "text-danger bg-danger-subtle border-danger/20",
        _ => "text-secondary bg-surface-muted border-border",
    };

    public static string FormatMethodNavTextClass(string method) => method.ToUpperInvariant() switch
    {
        "GET" => "text-success",
        "POST" => "text-accent",
        "PUT" or "PATCH" => "text-warning",
        "DELETE" => "text-danger",
        _ => "text-muted",
    };
}
