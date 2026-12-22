using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>
/// Every word a <see cref="BranchGraph"/> shows or announces, in English by default. Replace the instance to translate or
/// reword; texts with names or numbers are functions so word order can vary. 1:1 port of official Arc <c>BranchGraphLabels</c>.
/// </summary>
public sealed class BranchGraphLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static BranchGraphLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static BranchGraphLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static BranchGraphLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new BranchGraphLabels();
        return new BranchGraphLabels
        {
            Describe = (message, id, branch, author) => author.Length > 0
                ? ArcLocalization.Text(localization, "arc.BranchGraph.DescribeWithAuthor",
                    "{0}, {1} on {2} by {3}", message, id, branch, author)
                : ArcLocalization.Text(localization, "arc.BranchGraph.Describe",
                    "{0}, {1} on {2}", message, id, branch),
            Before = ArcLocalization.Text(localization, "arc.BranchGraph.Before", d.Before),
            Merge = ArcLocalization.Text(localization, "arc.BranchGraph.Merge", d.Merge),
            Rebase = ArcLocalization.Text(localization, "arc.BranchGraph.Rebase", d.Rebase),
            Squash = ArcLocalization.Text(localization, "arc.BranchGraph.Squash", d.Squash),
            StrategyGroup = ArcLocalization.Text(localization, "arc.BranchGraph.StrategyGroup", d.StrategyGroup),
            JustNow = ArcLocalization.Text(localization, "arc.BranchGraph.JustNow", d.JustNow),
            CommitList = ArcLocalization.Text(localization, "arc.BranchGraph.CommitList", d.CommitList),
            GraphName = (title, source, target) => ArcLocalization.Text(localization, "arc.BranchGraph.GraphName",
                "{0}, history of {1} and {2}", title, source, target),
            BeforeSummary = (source, target, ahead, behind) => ahead == 1
                ? ArcLocalization.Text(localization, "arc.BranchGraph.BeforeSummaryOne",
                    "{0} is 1 commit ahead of {1} and {3} behind.", source, target, ahead, behind)
                : ArcLocalization.Text(localization, "arc.BranchGraph.BeforeSummary",
                    "{0} is {2} commits ahead of {1} and {3} behind.", source, target, ahead, behind),
            HistorySummary = (commits, branches) =>
            {
                if (commits == 1 && branches == 1)
                {
                    return ArcLocalization.Text(localization, "arc.BranchGraph.HistorySummaryOneOne",
                        "1 commit on 1 branch.", commits, branches);
                }
                if (commits == 1)
                {
                    return ArcLocalization.Text(localization, "arc.BranchGraph.HistorySummaryOneMany",
                        "1 commit on {1} branches.", commits, branches);
                }
                if (branches == 1)
                {
                    return ArcLocalization.Text(localization, "arc.BranchGraph.HistorySummaryManyOne",
                        "{0} commits on 1 branch.", commits, branches);
                }
                return ArcLocalization.Text(localization, "arc.BranchGraph.HistorySummaryManyMany",
                    "{0} commits on {1} branches.", commits, branches);
            },
            MergeSummary = (count, target) => count == 1
                ? ArcLocalization.Text(localization, "arc.BranchGraph.MergeSummaryOne",
                    "One merge commit joins 1 commit to {1}, and both lines of history stay.", count, target)
                : ArcLocalization.Text(localization, "arc.BranchGraph.MergeSummary",
                    "One merge commit joins {0} commits to {1}, and both lines of history stay.", count, target),
            RebaseSummary = (count, target) => count == 1
                ? ArcLocalization.Text(localization, "arc.BranchGraph.RebaseSummaryOne",
                    "1 commit moves onto the tip of {1} with new hashes, in one straight line.", count, target)
                : ArcLocalization.Text(localization, "arc.BranchGraph.RebaseSummary",
                    "{0} commits move onto the tip of {1} with new hashes, in one straight line.", count, target),
            SquashSummary = (count, target) => count == 1
                ? ArcLocalization.Text(localization, "arc.BranchGraph.SquashSummaryOne",
                    "1 commit becomes a single commit on {1}.", count, target)
                : ArcLocalization.Text(localization, "arc.BranchGraph.SquashSummary",
                    "{0} commits become a single commit on {1}.", count, target),
            MergeMessage = (number, source) => number > 0
                ? ArcLocalization.Text(localization, "arc.BranchGraph.MergeMessagePullRequest",
                    "Merge pull request #{0} from {1}", number, source)
                : ArcLocalization.Text(localization, "arc.BranchGraph.MergeMessageBranch",
                    "Merge branch {0}", source),
            SquashMessage = (title, number) => number > 0
                ? ArcLocalization.Text(localization, "arc.BranchGraph.SquashMessage",
                    "{0} (#{1})", title, number)
                : ArcLocalization.Text(localization, "arc.BranchGraph.SquashMessagePlain",
                    "{0}", title),
            Stats = (added, removed, files) => files == 1
                ? ArcLocalization.Text(localization, "arc.BranchGraph.StatsOne",
                    "{0} added, {1} removed, {2} file", added, removed, files)
                : ArcLocalization.Text(localization, "arc.BranchGraph.Stats",
                    "{0} added, {1} removed, {2} files", added, removed, files),
            Files = files => files == 1
                ? ArcLocalization.Text(localization, "arc.BranchGraph.FileOne", "1 file")
                : ArcLocalization.Text(localization, "arc.BranchGraph.Files", "{0} files", files),
            Heads = names => ArcLocalization.Text(localization, "arc.BranchGraph.Heads", "Head of {0}", names),
        };
    }

    public Func<string, string, string, string, string> Describe { get; set; } =
        (message, id, branch, author) => author.Length > 0
            ? FormattableString.Invariant($"{message}, {id} on {branch} by {author}")
            : FormattableString.Invariant($"{message}, {id} on {branch}");

    public string Before { get; set; } = "Before";

    public string Merge { get; set; } = "Merge";

    public string Rebase { get; set; } = "Rebase";

    public string Squash { get; set; } = "Squash";

    public string StrategyGroup { get; set; } = "Preview how the pull request lands";

    public string JustNow { get; set; } = "Just now";

    public string CommitList { get; set; } = "Commits, newest on top";

    public Func<string, string, string, string> GraphName { get; set; } =
        (title, source, target) => FormattableString.Invariant($"{title}, history of {source} and {target}");

    public Func<string, string, int, int, string> BeforeSummary { get; set; } =
        (source, target, ahead, behind) => FormattableString.Invariant($"{source} is {Commits(ahead)} ahead of {target} and {behind} behind.");

    public Func<int, int, string> HistorySummary { get; set; } =
        (commits, branches) => FormattableString.Invariant($"{Commits(commits)} on {branches} {(branches == 1 ? "branch" : "branches")}.");

    public Func<int, string, string> MergeSummary { get; set; } =
        (count, target) => FormattableString.Invariant($"One merge commit joins {Commits(count)} to {target}, and both lines of history stay.");

    public Func<int, string, string> RebaseSummary { get; set; } =
        (count, target) => FormattableString.Invariant($"{Commits(count)} {(count == 1 ? "moves" : "move")} onto the tip of {target} with new hashes, in one straight line.");

    public Func<int, string, string> SquashSummary { get; set; } =
        (count, target) => FormattableString.Invariant($"{Commits(count)} {(count == 1 ? "becomes" : "become")} a single commit on {target}.");

    public Func<int, string, string> MergeMessage { get; set; } =
        (number, source) => number > 0
            ? FormattableString.Invariant($"Merge pull request #{number} from {source}")
            : FormattableString.Invariant($"Merge branch {source}");

    public Func<string, int, string> SquashMessage { get; set; } =
        (title, number) => number > 0
            ? FormattableString.Invariant($"{title} (#{number})")
            : title;

    public Func<int, int, int, string> Stats { get; set; } =
        (added, removed, files) => FormattableString.Invariant($"{added} added, {removed} removed, {files} {(files == 1 ? "file" : "files")}");

    public Func<int, string> Files { get; set; } =
        files => files == 1 ? "1 file" : FormattableString.Invariant($"{files} files");

    public Func<string, string> Heads { get; set; } =
        names => FormattableString.Invariant($"Head of {names}");

    private static string Commits(int count) => count == 1 ? "1 commit" : FormattableString.Invariant($"{count} commits");
}

/// <summary>The official invented sample pull request a <see cref="BranchGraph"/> shows when given no commits.</summary>
public static class BranchGraphSamples
{
    /// <summary>The sample pull request's title.</summary>
    public const string PullRequestTitle = "Search filters";

    /// <summary>The sample pull request's number.</summary>
    public const int PullRequestNumber = 317;

    /// <summary>
    /// A fresh copy of the sample history, oldest first: a small shop's catalog on main, a feature branch adding search
    /// filters (the pull request) and a short fix branch that was merged back.
    /// </summary>
    public static IReadOnlyList<BranchGraphCommit> CreateCommits() =>
    [
        Commit("3c1e8a2", "main", "Set up the catalog page", "Priya Shah", "5 days ago", 388, 0, 14,
            "Lists every product with its photo, price and stock."),
        Commit("7a0f4d1", "main", "Add product cards", "Priya Shah", "4 days ago", 146, 12, 6, null),
        Commit("d94b2c7", "feat/filters", "Add a filter sidebar", "Leo Martin", "3 days ago", 212, 35, 8,
            "Splits the catalog into a sidebar and a results grid."),
        Commit("51e6ab9", "fix/currency", "Format prices per locale", "Noor Haddad", "3 days ago", 22, 9, 3,
            "Prices follow the shopper's locale instead of always showing dollars.", parents: "7a0f4d1"),
        Commit("8f2d330", "main", "Merge branch fix/currency", "Noor Haddad", "2 days ago", 22, 9, 3, null,
            parents: "7a0f4d1, 51e6ab9"),
        Commit("2be97f0", "feat/filters", "Filter by price range", "Leo Martin", "Yesterday", 97, 14, 5,
            "A two-handle slider narrows the results as it moves."),
        Commit("e6c1a84", "main", "Upgrade the image loader", "Sam Ortega", "6 hours ago", 18, 18, 2,
            "Moves to the new loader API and drops a deprecated flag."),
        Commit("0d7f5b3", "feat/filters", "Remember filters in the link", "Leo Martin", "1 hour ago", 131, 27, 4,
            "Shared links open with the same filters applied."),
    ];

    private static BranchGraphCommit Commit(
        string id,
        string branch,
        string message,
        string author,
        string date,
        int added,
        int removed,
        int files,
        string? body,
        string? parents = null)
        => new(id, branch, message, author, id, date, BranchGraphCommitKind.Commit, null, added, removed)
        {
            Parents = parents,
            Body = body,
            Files = files,
        };
}

/// <summary>One row the graph can show: a commit of the history, or the merge / squash commit a preview adds.</summary>
internal sealed class BranchGraphItem
{
    public required int Index { get; init; }

    /// <summary>The commit (null for the synthetic merge and squash commits the previews add).</summary>
    public BranchGraphCommit? Commit { get; init; }

    /// <summary>The commit's position in the history, oldest first (-1 for the added commits).</summary>
    public int CommitIndex { get; init; } = -1;

    public required string Message { get; init; }

    public required string Hash { get; init; }

    /// <summary>The hash after a rebase (pull request commits only).</summary>
    public string? RebasedHash { get; set; }

    public string? Body { get; init; }

    public required string Author { get; init; }

    public Bitmap? Avatar { get; init; }

    public Color? AuthorColor { get; init; }

    public required string Date { get; init; }

    public int? Additions { get; init; }

    public int? Deletions { get; init; }

    public int? Files { get; init; }

    /// <summary>The branch whose color the commit carries.</summary>
    public required int ColorIndex { get; init; }

    /// <summary>The branch the commit was made on.</summary>
    public required string Branch { get; init; }

    /// <summary>A merge commit: a hollow ring and the merge icon on its row.</summary>
    public bool IsMerge { get; init; }

    /// <summary>One of the pull request's commits (they travel in the rebase and squash previews).</summary>
    public bool IsPullRequest { get; init; }

    public BranchGraphCommitKind Kind { get; init; }
}

/// <summary>
/// A drawn edge: from a parent to a child, its color, and where it bends (<c>MergeIn</c>: the edge joins its child from
/// another lane and bends just below the child; a branch bends near its parent).
/// </summary>
internal readonly record struct BranchGraphEdgeSpec(int Parent, int Child, bool MergeIn, int ColorIndex);

/// <summary>A branch or tag pill on a row.</summary>
internal readonly record struct BranchGraphPill(string Text, int ColorIndex);

/// <summary>What one strategy shows: the row and lane of every item (row -1 = not shown), pills, edges and words.</summary>
internal sealed class BranchGraphLayout
{
    public required BranchGraphStrategy Strategy { get; init; }

    public required int[] Row { get; init; }

    public required int[] Lane { get; init; }

    /// <summary>The hash each item shows.</summary>
    public required string[] Hash { get; init; }

    /// <summary>The branch each item counts as (hovering a commit lights its branch).</summary>
    public required string[] Group { get; init; }

    public required BranchGraphPill[][] Pills { get; init; }

    public required BranchGraphEdgeSpec[] Edges { get; init; }

    public required int RowCount { get; init; }

    /// <summary>The items top to bottom.</summary>
    public required int[] RowItems { get; init; }

    public required string Summary { get; init; }

    public bool Shows(int item) => item >= 0 && item < Row.Length && Row[item] >= 0;
}

/// <summary>
/// The four previews of one history: Before, Merge, Rebase, and Squash.
/// Built once per data set; pure and deterministic — 1:1 port of official Arc <c>BranchGraphModel</c>.
/// </summary>
internal sealed class BranchGraphModel
{
    private BranchGraphModel(
        BranchGraphItem[] items,
        BranchGraphLayout[] layouts,
        int laneCount,
        string target,
        string? source,
        int[] pullRequest,
        int mergeItem,
        int squashItem,
        int ahead,
        int behind)
    {
        Items = items;
        Layouts = layouts;
        LaneCount = laneCount;
        Target = target;
        Source = source;
        PullRequest = pullRequest;
        MergeItem = mergeItem;
        SquashItem = squashItem;
        Ahead = ahead;
        Behind = behind;
    }

    public BranchGraphItem[] Items { get; }

    public BranchGraphLayout[] Layouts { get; }

    public int LaneCount { get; }

    public string Target { get; }

    public string? Source { get; }

    public int[] PullRequest { get; }

    public int MergeItem { get; }

    public int SquashItem { get; }

    public int Ahead { get; }

    public int Behind { get; }

    public int CommitCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Items.Length; i++)
            {
                if (Items[i].Commit is not null) count++;
            }
            return count;
        }
    }

    public BranchGraphLayout this[BranchGraphStrategy strategy] => Layouts[(int)strategy];

    public static BranchGraphModel Build(
        IReadOnlyList<BranchGraphCommit> history,
        BranchGraphLabels labels,
        string? title,
        int number,
        string? sourceBranch,
        string? targetBranch)
    {
        var plan = BranchGraphPlan.Build(history);
        var nodes = plan.Nodes;
        int n = nodes.Length;

        string target = !string.IsNullOrWhiteSpace(targetBranch) && ContainsBranch(plan.Branches, targetBranch.Trim())
            ? targetBranch.Trim()
            : plan.Branches.Length > 0 ? plan.Branches[0] : "main";
        int targetIndex = Math.Max(0, IndexOfBranch(plan.Branches, target));
        bool[] mergedHeads = MergedHeads(plan);
        string? source = PickSource(plan, target, sourceBranch, mergedHeads);

        var items = new List<BranchGraphItem>(n + 2);
        for (int i = 0; i < n; i++)
        {
            var node = nodes[i];
            var c = node.Commit;
            items.Add(new BranchGraphItem
            {
                Index = i,
                Commit = c,
                CommitIndex = i,
                Message = string.IsNullOrEmpty(c.Message) ? node.Id : c.Message,
                Hash = string.IsNullOrWhiteSpace(c.Hash) ? node.Id : c.Hash.Trim(),
                Body = string.IsNullOrWhiteSpace(c.Body) ? null : c.Body,
                Author = c.Author ?? string.Empty,
                Avatar = c.AuthorAvatar,
                AuthorColor = c.AuthorColor,
                Date = c.Date ?? string.Empty,
                Additions = c.Additions,
                Deletions = c.Deletions,
                Files = c.Files,
                ColorIndex = node.BranchIndex,
                Branch = node.Branch,
                IsMerge = node.Kind == BranchGraphCommitKind.Merge,
                IsPullRequest = source is not null && string.Equals(node.Branch, source, StringComparison.Ordinal),
                Kind = node.Kind,
            });
        }

        var prList = new List<int>();
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].IsPullRequest)
            {
                prList.Add(items[i].Index);
            }
        }
        int[] pr = prList.ToArray();
        int sourceIndex = source is null ? -1 : IndexOfBranch(plan.Branches, source);
        int baseTip = plan.HeadOf(target, n);
        int mergeItem = -1;
        int squashItem = -1;
        int ahead = 0;
        int behind = 0;

        if (pr.Length > 0 && baseTip >= 0 && source is not null)
        {
            int sourceTip = pr[^1];
            var tipCommit = items[sourceTip];
            string prTitle = string.IsNullOrWhiteSpace(title) ? source : title;
            int? adds = Sum(pr, items, static it => it.Additions);
            int? dels = Sum(pr, items, static it => it.Deletions);
            int? files = Sum(pr, items, static it => it.Files);

            mergeItem = items.Count;
            items.Add(new BranchGraphItem
            {
                Index = mergeItem,
                Message = labels.MergeMessage(number, source),
                Hash = HashOf("merge", source, items[baseTip].Hash, tipCommit.Hash),
                Author = tipCommit.Author,
                Avatar = tipCommit.Avatar,
                AuthorColor = tipCommit.AuthorColor,
                Date = labels.JustNow,
                Additions = adds,
                Deletions = dels,
                Files = files,
                ColorIndex = targetIndex,
                Branch = target,
                IsMerge = true,
                Kind = BranchGraphCommitKind.Merge,
            });

            squashItem = items.Count;
            items.Add(new BranchGraphItem
            {
                Index = squashItem,
                Message = labels.SquashMessage(prTitle, number),
                Hash = HashOf("squash", source, items[baseTip].Hash, tipCommit.Hash),
                Author = tipCommit.Author,
                Avatar = tipCommit.Avatar,
                AuthorColor = tipCommit.AuthorColor,
                Date = labels.JustNow,
                Additions = adds,
                Deletions = dels,
                Files = files,
                ColorIndex = sourceIndex,
                Branch = target,
                Kind = BranchGraphCommitKind.Commit,
            });

            for (int k = 0; k < pr.Length; k++)
            {
                int idx = pr[k];
                items[idx].RebasedHash = HashOf("rebase", items[idx].Hash, items[baseTip].Hash, string.Empty);
            }

            bool[] tipHistory = plan.AncestorsOf(sourceTip);
            bool[] baseHistory = plan.AncestorsOf(baseTip);
            int branchPoint = nodes[pr[0]].Parents.Length > 0 ? nodes[pr[0]].Parents[0] : -1;
            bool[] pointHistory = branchPoint >= 0 ? plan.AncestorsOf(branchPoint) : new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (tipHistory[i] && !baseHistory[i])
                {
                    ahead++;
                }
                if (baseHistory[i] && !pointHistory[i])
                {
                    behind++;
                }
            }
        }

        var all = items.ToArray();
        var ctx = new BuildContext(plan, all, target, targetIndex, source, sourceIndex, pr, baseTip, mergeItem, squashItem, mergedHeads, labels, ahead, behind);
        var layouts = new[]
        {
            ctx.Before(),
            ctx.Merge(),
            ctx.Rebase(),
            ctx.Squash(),
        };
        return new BranchGraphModel(all, layouts, Math.Max(1, plan.LaneCount), target, source, pr, mergeItem, squashItem, ahead, behind);
    }

    private static bool ContainsBranch(string[] branches, string name) => IndexOfBranch(branches, name) >= 0;

    private static int IndexOfBranch(string[] branches, string name)
    {
        for (int i = 0; i < branches.Length; i++)
        {
            if (string.Equals(branches[i], name, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static int? Sum(int[] indices, List<BranchGraphItem> items, Func<BranchGraphItem, int?> selector)
    {
        int? total = null;
        for (int k = 0; k < indices.Length; k++)
        {
            if (selector(items[indices[k]]) is { } value)
            {
                total = (total ?? 0) + value;
            }
        }
        return total;
    }

    /// <summary>A stable seven-digit hex hash for a commit the preview invents (FNV-1a 64-bit, exact Arc match).</summary>
    internal static string HashOf(string kind, string a, string b, string c)
    {
        ulong hash = 14695981039346656037UL;
        hash = HashPart(hash, kind);
        hash = HashPart(hash, a);
        hash = HashPart(hash, b);
        hash = HashPart(hash, c);
        return (hash & 0xFFFFFFFUL).ToString("x7", CultureInfo.InvariantCulture);
    }

    private static ulong HashPart(ulong hash, string part)
    {
        for (int i = 0; i < part.Length; i++)
        {
            hash ^= part[i];
            hash *= 1099511628211UL;
        }
        hash ^= 0x1FUL;
        hash *= 1099511628211UL;
        return hash;
    }

    private static bool[] MergedHeads(BranchGraphPlan plan)
    {
        var merged = new bool[plan.Nodes.Length];
        for (int i = 0; i < plan.Nodes.Length; i++)
        {
            int[] parents = plan.Nodes[i].Parents;
            for (int k = 1; k < parents.Length; k++)
            {
                merged[parents[k]] = true;
            }
        }
        return merged;
    }

    private static string? PickSource(BranchGraphPlan plan, string target, string? requested, bool[] mergedHeads)
    {
        if (!string.IsNullOrWhiteSpace(requested))
        {
            string trimmed = requested.Trim();
            if (!string.Equals(trimmed, target, StringComparison.Ordinal) && ContainsBranch(plan.Branches, trimmed))
            {
                return trimmed;
            }
        }

        string? best = null;
        int bestHead = -1;
        for (int i = 0; i < plan.Branches.Length; i++)
        {
            string branch = plan.Branches[i];
            if (string.Equals(branch, target, StringComparison.Ordinal))
            {
                continue;
            }
            int head = plan.HeadOf(branch, plan.Nodes.Length);
            if (head > bestHead && !mergedHeads[head])
            {
                best = branch;
                bestHead = head;
            }
        }
        return best;
    }

    private sealed class BuildContext(
        BranchGraphPlan plan,
        BranchGraphItem[] items,
        string target,
        int targetIndex,
        string? source,
        int sourceIndex,
        int[] pr,
        int baseTip,
        int mergeItem,
        int squashItem,
        bool[] mergedHeads,
        BranchGraphLabels labels,
        int ahead,
        int behind)
    {
        private int TargetLane => baseTip >= 0 ? plan.Nodes[baseTip].Lane : 0;

        private bool HasPullRequest => pr.Length > 0 && mergeItem >= 0;

        private int[] HistoryNewestFirst()
        {
            int n = plan.Nodes.Length;
            var arr = new int[n];
            for (int i = 0; i < n; i++)
            {
                arr[i] = n - 1 - i;
            }
            return arr;
        }

        private List<BranchGraphEdgeSpec> PlanEdges()
        {
            var list = new List<BranchGraphEdgeSpec>(plan.Edges.Length);
            for (int i = 0; i < plan.Edges.Length; i++)
            {
                var e = plan.Edges[i];
                bool mergeIn = e.Kind == BranchGraphEdgeKind.MergeIn;
                list.Add(new BranchGraphEdgeSpec(e.Parent, e.Child, mergeIn, mergeIn ? items[e.Parent].ColorIndex : items[e.Child].ColorIndex));
            }
            return list;
        }

        private List<BranchGraphPill>[] BasePills()
        {
            var pills = new List<BranchGraphPill>[items.Length];
            for (int i = 0; i < pills.Length; i++)
            {
                pills[i] = new List<BranchGraphPill>();
            }
            // The target first, then the other branches in their order.
            var ordered = new List<string>(plan.Branches.Length);
            for (int i = 0; i < plan.Branches.Length; i++)
            {
                if (string.Equals(plan.Branches[i], target, StringComparison.Ordinal))
                {
                    ordered.Add(plan.Branches[i]);
                }
            }
            for (int i = 0; i < plan.Branches.Length; i++)
            {
                if (!string.Equals(plan.Branches[i], target, StringComparison.Ordinal))
                {
                    ordered.Add(plan.Branches[i]);
                }
            }
            for (int i = 0; i < ordered.Count; i++)
            {
                string branch = ordered[i];
                int head = plan.HeadOf(branch, plan.Nodes.Length);
                if (head >= 0 && !mergedHeads[head])
                {
                    pills[head].Add(new BranchGraphPill(branch, IndexOfBranch(plan.Branches, branch)));
                }
            }
            return pills;
        }

        private static void AddTags(List<BranchGraphPill>[] pills, BranchGraphItem[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item.Commit?.Tag is { Length: > 0 } tag)
                {
                    pills[item.Index].Add(new BranchGraphPill(tag, item.ColorIndex));
                }
            }
        }

        private static void Move(List<BranchGraphPill>[] pills, string branch, int to, bool first)
        {
            BranchGraphPill? found = null;
            for (int l = 0; l < pills.Length; l++)
            {
                var list = pills[l];
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(list[i].Text, branch, StringComparison.Ordinal))
                    {
                        found = list[i];
                        list.RemoveAt(i);
                    }
                }
            }
            if (found is { } pill && to >= 0)
            {
                if (first)
                {
                    pills[to].Insert(0, pill);
                }
                else
                {
                    pills[to].Add(pill);
                }
            }
        }

        private BranchGraphLayout Make(
            BranchGraphStrategy strategy,
            IReadOnlyList<int> rows,
            Func<int, int> lane,
            Func<int, string> hash,
            Func<int, string> group,
            List<BranchGraphPill>[] pills,
            List<BranchGraphEdgeSpec> edges,
            string summary)
        {
            var row = new int[items.Length];
            Array.Fill(row, -1);
            var rowItems = new int[rows.Count];
            for (int r = 0; r < rows.Count; r++)
            {
                int id = rows[r];
                row[id] = r;
                rowItems[r] = id;
            }

            var lanes = new int[items.Length];
            var hashes = new string[items.Length];
            var groups = new string[items.Length];
            var pillArrays = new BranchGraphPill[items.Length][];
            for (int i = 0; i < items.Length; i++)
            {
                lanes[i] = lane(i);
                hashes[i] = hash(i);
                groups[i] = group(i);
                pillArrays[i] = pills[i].Count == 0 ? [] : pills[i].ToArray();
            }

            var visibleEdges = new List<BranchGraphEdgeSpec>(edges.Count);
            for (int i = 0; i < edges.Count; i++)
            {
                var e = edges[i];
                if (row[e.Parent] >= 0 && row[e.Child] >= 0)
                {
                    visibleEdges.Add(e);
                }
            }

            return new BranchGraphLayout
            {
                Strategy = strategy,
                Row = row,
                Lane = lanes,
                Hash = hashes,
                Group = groups,
                Pills = pillArrays,
                Edges = visibleEdges.ToArray(),
                RowCount = rows.Count,
                RowItems = rowItems,
                Summary = summary,
            };
        }

        private int PlanLane(int i) => i < plan.Nodes.Length ? plan.Nodes[i].Lane : TargetLane;

        private string BeforeSummary() => HasPullRequest
            ? labels.BeforeSummary(source!, target, ahead, behind)
            : labels.HistorySummary(plan.Nodes.Length, plan.Branches.Length);

        public BranchGraphLayout Before()
        {
            var pills = BasePills();
            AddTags(pills, items);
            return Make(
                BranchGraphStrategy.Before,
                HistoryNewestFirst(),
                PlanLane,
                i => items[i].Hash,
                i => items[i].Branch,
                pills,
                PlanEdges(),
                BeforeSummary());
        }

        public BranchGraphLayout Merge()
        {
            if (!HasPullRequest)
            {
                return Retag(Before(), BranchGraphStrategy.Merge);
            }
            var pills = BasePills();
            Move(pills, target, mergeItem, first: true);
            AddTags(pills, items);
            var rows = new List<int>(plan.Nodes.Length + 1) { mergeItem };
            rows.AddRange(HistoryNewestFirst());
            var edges = PlanEdges();
            edges.Add(new BranchGraphEdgeSpec(baseTip, mergeItem, false, targetIndex));
            edges.Add(new BranchGraphEdgeSpec(pr[^1], mergeItem, true, sourceIndex));
            return Make(
                BranchGraphStrategy.Merge,
                rows,
                PlanLane,
                i => items[i].Hash,
                i => items[i].Branch,
                pills,
                edges,
                labels.MergeSummary(pr.Length, target));
        }

        public BranchGraphLayout Rebase()
        {
            if (!HasPullRequest)
            {
                return Retag(Before(), BranchGraphStrategy.Rebase);
            }
            var isPr = new bool[items.Length];
            for (int k = 0; k < pr.Length; k++)
            {
                isPr[pr[k]] = true;
            }
            var pills = BasePills();
            Move(pills, target, pr[^1], first: true);
            Move(pills, source!, pr[^1], first: false);
            AddTags(pills, items);
            var rows = new List<int>(plan.Nodes.Length);
            for (int k = pr.Length - 1; k >= 0; k--)
            {
                rows.Add(pr[k]);
            }
            int[] hist = HistoryNewestFirst();
            for (int i = 0; i < hist.Length; i++)
            {
                if (!isPr[hist[i]])
                {
                    rows.Add(hist[i]);
                }
            }
            var planEdges = PlanEdges();
            var edges = new List<BranchGraphEdgeSpec>(planEdges.Count + 1);
            for (int i = 0; i < planEdges.Count; i++)
            {
                var e = planEdges[i];
                if (!(isPr[e.Child] && !isPr[e.Parent]))
                {
                    edges.Add(e);
                }
            }
            edges.Add(new BranchGraphEdgeSpec(baseTip, pr[0], false, sourceIndex));
            return Make(
                BranchGraphStrategy.Rebase,
                rows,
                i => isPr[i] ? TargetLane : PlanLane(i),
                i => isPr[i] ? items[i].RebasedHash ?? items[i].Hash : items[i].Hash,
                i => isPr[i] ? target : items[i].Branch,
                pills,
                edges,
                labels.RebaseSummary(pr.Length, target));
        }

        public BranchGraphLayout Squash()
        {
            if (!HasPullRequest)
            {
                return Retag(Before(), BranchGraphStrategy.Squash);
            }
            var isPr = new bool[items.Length];
            for (int k = 0; k < pr.Length; k++)
            {
                isPr[pr[k]] = true;
            }
            var pills = BasePills();
            Move(pills, target, squashItem, first: true);
            Move(pills, source!, -1, first: false);
            AddTags(pills, items);
            var rows = new List<int>(plan.Nodes.Length);
            rows.Add(squashItem);
            int[] hist = HistoryNewestFirst();
            for (int i = 0; i < hist.Length; i++)
            {
                if (!isPr[hist[i]])
                {
                    rows.Add(hist[i]);
                }
            }
            var planEdges = PlanEdges();
            var edges = new List<BranchGraphEdgeSpec>(planEdges.Count + 1);
            for (int i = 0; i < planEdges.Count; i++)
            {
                var e = planEdges[i];
                if (!isPr[e.Child] && !isPr[e.Parent])
                {
                    edges.Add(e);
                }
            }
            edges.Add(new BranchGraphEdgeSpec(baseTip, squashItem, false, sourceIndex));
            return Make(
                BranchGraphStrategy.Squash,
                rows,
                PlanLane,
                i => items[i].Hash,
                i => items[i].Branch,
                pills,
                edges,
                labels.SquashSummary(pr.Length, target));
        }

        private static BranchGraphLayout Retag(BranchGraphLayout layout, BranchGraphStrategy strategy) => new()
        {
            Strategy = strategy,
            Row = layout.Row,
            Lane = layout.Lane,
            Hash = layout.Hash,
            Group = layout.Group,
            Pills = layout.Pills,
            Edges = layout.Edges,
            RowCount = layout.RowCount,
            RowItems = layout.RowItems,
            Summary = layout.Summary,
        };
    }
}
