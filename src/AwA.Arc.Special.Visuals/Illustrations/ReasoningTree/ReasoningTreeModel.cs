using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>
/// One thought of a <see cref="ReasoningTree"/>: a short label for the node, the full sentence for the inspection tag
/// and assistive text, an optional illustrative score (null receives a deterministic seeded score), and the thoughts it
/// leads to (read to depth 3).
/// </summary>
public sealed record ReasoningThought(
    string? Id,
    string Label,
    double? Score = null,
    string? Detail = null,
    IReadOnlyList<ReasoningThought>? Children = null)
{
    /// <summary>
    /// Optional stable identifier. Seeds the score of a thought without one in place of <see cref="Label"/>, so renaming
    /// a thought with a key keeps its seeded score (alias for <see cref="Id"/>).
    /// </summary>
    public string? Key => Id;

    /// <summary>
    /// Full thought shown in the floating inspection tag on hover/focus (alias for <see cref="Detail"/>); null falls back
    /// to <see cref="Label"/>.
    /// </summary>
    public string? Text => Detail;

    /// <summary>Official Arc helper constructor accepting <c>(label, score, text, children, key)</c>.</summary>
    public static ReasoningThought Create(
        string label,
        double? score = null,
        string? text = null,
        IReadOnlyList<ReasoningThought>? children = null,
        string? key = null)
        => new(key, label, score, text, children);
}

/// <summary>
/// Event payload emitted when <see cref="ReasoningTree"/> reaches its answer, matching official
/// <c>TKCode.Arc.ReasoningTreeAnsweredEventArgs</c> 1:1.
/// </summary>
public sealed class ReasoningTreeAnsweredEventArgs : EventArgs
{
    public ReasoningTreeAnsweredEventArgs(
        ReasoningThought answer,
        IReadOnlyList<ReasoningThought> path,
        int beamWidth,
        double score)
    {
        Answer = answer;
        Path = path;
        BeamWidth = beamWidth;
        Score = score;
    }

    /// <summary>The thought the search chose as its answer.</summary>
    public ReasoningThought Answer { get; }

    /// <summary>The winning path from depth 1 to the answer (the answer is last).</summary>
    public IReadOnlyList<ReasoningThought> Path { get; }

    /// <summary>The beam width the search ran with (1 to 3).</summary>
    public int BeamWidth { get; }

    /// <summary>The answer's score: its own, or the seeded one when it has none.</summary>
    public double Score { get; }
}

/// <summary>
/// Playback button accessible labels and tooltips for <see cref="ReasoningTree"/>, matching official
/// <c>TKCode.Arc.ExplainerPlaybackLabels</c>.
/// </summary>
public sealed class ReasoningTreePlaybackLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ReasoningTreePlaybackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ReasoningTreePlaybackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ReasoningTreePlaybackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ReasoningTreePlaybackLabels();
        return new ReasoningTreePlaybackLabels
        {
            Play = ArcLocalization.Text(localization, "arc.ReasoningTree.Play", d.Play),
            Pause = ArcLocalization.Text(localization, "arc.ReasoningTree.Pause", d.Pause),
            Replay = ArcLocalization.Text(localization, "arc.ReasoningTree.Replay", d.Replay),
            Step = ArcLocalization.Text(localization, "arc.ReasoningTree.Step", d.Step),
            Restart = ArcLocalization.Text(localization, "arc.ReasoningTree.Restart", d.Restart),
        };
    }

    public string Play { get; init; } = "Play";
    public string Pause { get; init; } = "Pause";
    public string Replay { get; init; } = "Play again";
    public string Step { get; init; } = "Next step";
    public string Restart { get; init; } = "Restart";
}

/// <summary>
/// Every word a <see cref="ReasoningTree"/> shows or announces, in English by default, matching official
/// <c>TKCode.Arc.ReasoningTreeLabels</c> 1:1.
/// </summary>
public sealed class ReasoningTreeLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ReasoningTreeLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ReasoningTreeLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ReasoningTreeLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ReasoningTreeLabels();
        return new ReasoningTreeLabels
        {
            QuestionColumn = ArcLocalization.Text(localization, "arc.ReasoningTree.QuestionColumn", d.QuestionColumn),
            DepthColumn = depth => ArcLocalization.Text(localization, "arc.ReasoningTree.DepthColumn", "Depth {0}", depth),
            KeptCount = (kept, total) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.KeptCount", "{0} of {1} kept", kept, total),
            BestOf = total => ArcLocalization.Text(localization, "arc.ReasoningTree.BestOf", "Best of {0}", total),
            Ready = ArcLocalization.Text(localization, "arc.ReasoningTree.Ready", d.Ready),
            Reading = ArcLocalization.Text(localization, "arc.ReasoningTree.Reading", d.Reading),
            Proposing = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.ProposingOne", "Drafting one thought")
                : ArcLocalization.Text(localization, "arc.ReasoningTree.Proposing", "Drafting {0} thoughts", count),
            Proposed = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.ProposedOne", "Drafted one thought")
                : ArcLocalization.Text(localization, "arc.ReasoningTree.Proposed", "Drafted {0} thoughts", count),
            Scoring = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.ScoringOne", "Scoring one thought")
                : ArcLocalization.Text(localization, "arc.ReasoningTree.Scoring", "Scoring {0} thoughts", count),
            Scored = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.ScoredOne", "Scored one thought")
                : ArcLocalization.Text(localization, "arc.ReasoningTree.Scored", "Scored {0} thoughts", count),
            Keeping = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.KeepingOne", "Keeping the top one")
                : ArcLocalization.Text(localization, "arc.ReasoningTree.Keeping", "Keeping the top {0}", count),
            KeptBest = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.KeptBestOne", "Kept the top one")
                : ArcLocalization.Text(localization, "arc.ReasoningTree.KeptBest", "Kept the top {0}", count),
            AnswerFound = ArcLocalization.Text(localization, "arc.ReasoningTree.AnswerFound", d.AnswerFound),
            NothingToSearch = ArcLocalization.Text(localization, "arc.ReasoningTree.NothingToSearch", d.NothingToSearch),
            PlaybackGroup = ArcLocalization.Text(localization, "arc.ReasoningTree.PlaybackGroup", d.PlaybackGroup),
            BeamWidth = ArcLocalization.Text(localization, "arc.ReasoningTree.BeamWidth", d.BeamWidth),
            BeamWidthShort = ArcLocalization.Text(localization, "arc.ReasoningTree.BeamWidthShort", d.BeamWidthShort),
            NotScored = ArcLocalization.Text(localization, "arc.ReasoningTree.NotScored", d.NotScored),
            FateScored = ArcLocalization.Text(localization, "arc.ReasoningTree.FateScored", d.FateScored),
            FateKept = ArcLocalization.Text(localization, "arc.ReasoningTree.FateKept", d.FateKept),
            FatePruned = ArcLocalization.Text(localization, "arc.ReasoningTree.FatePruned", d.FatePruned),
            FateOnPath = ArcLocalization.Text(localization, "arc.ReasoningTree.FateOnPath", d.FateOnPath),
            FateAnswer = ArcLocalization.Text(localization, "arc.ReasoningTree.FateAnswer", d.FateAnswer),
            QuestionMeta = ArcLocalization.Text(localization, "arc.ReasoningTree.QuestionMeta", d.QuestionMeta),
            ScoreMeta = (score, fate) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.ScoreMeta", "Score {0} · {1}", score, fate),
            FormatScore = score => ArcLocalization.Text(
                localization, "arc.ReasoningTree.FormatScore", "{0}",
                (Math.Round(score * 100.0, MidpointRounding.AwayFromZero) / 100.0).ToString("0.00", CultureInfo.InvariantCulture)),
            ThoughtName = (text, meta) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.ThoughtName", "{0} {1}.", text, meta),
            QuestionName = question => ArcLocalization.Text(
                localization, "arc.ReasoningTree.QuestionName", "Question: {0}", question),
            TreeName = question => ArcLocalization.Text(
                localization, "arc.ReasoningTree.TreeName", "Search tree for {0}", question),
            ThoughtPosition = (depth, position, count) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.ThoughtPosition", "Depth {0}, {1} of {2}", depth, position, count),
            ReadyAnnouncement = ArcLocalization.Text(localization, "arc.ReasoningTree.ReadyAnnouncement", d.ReadyAnnouncement),
            ProposedAnnouncement = (depth, count) => count == 1
                ? ArcLocalization.Text(localization, "arc.ReasoningTree.ProposedAnnouncementOne",
                    "Depth {0}: one thought proposed.", depth)
                : ArcLocalization.Text(localization, "arc.ReasoningTree.ProposedAnnouncement",
                    "Depth {0}: {1} thoughts proposed.", depth, count),
            ScoredAnnouncement = (depth, count, best, score) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.ScoredAnnouncement",
                "Depth {0}: {1} scored. Highest is {2} at {3}.", depth, count, best, score),
            KeptAnnouncement = (depth, kept, total) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.KeptAnnouncement",
                "Depth {0}: kept {1} of {2}, pruned {3}.", depth, kept, total, total - kept),
            AnswerAnnouncement = (score, text) => ArcLocalization.Text(
                localization, "arc.ReasoningTree.AnswerAnnouncement",
                "Answer found with a score of {0}: {1}", score, text),
            BeamWidthAnnouncement = width => ArcLocalization.Text(
                localization, "arc.ReasoningTree.BeamWidthAnnouncement", "Beam width {0}. The search starts over.", width),
        };
    }

    /// <summary>The header of the question column (wide layout).</summary>
    public string QuestionColumn { get; init; } = "Question";

    /// <summary>The header of a depth column; the argument is the depth (1 to 3).</summary>
    public Func<int, string> DepthColumn { get; init; } = static depth => FormattableString.Invariant($"Depth {depth}");

    /// <summary>The count beside a depth header once that depth is pruned; the arguments are kept and candidates.</summary>
    public Func<int, int, string> KeptCount { get; init; } = static (kept, total) => FormattableString.Invariant($"{kept} of {total} kept");

    /// <summary>The count beside the last depth's header once the answer is chosen; the argument is the candidates.</summary>
    public Func<int, string> BestOf { get; init; } = static total => FormattableString.Invariant($"Best of {total}");

    /// <summary>The header status before the search starts (and while it waits at its first beat).</summary>
    public string Ready { get; init; } = "Ready";

    /// <summary>The header status while the question is read, before the first thoughts appear.</summary>
    public string Reading { get; init; } = "Studying the question";

    /// <summary>The header status while thoughts are proposed; the argument is how many.</summary>
    public Func<int, string> Proposing { get; init; } = static count => count == 1 ? "Drafting one thought" : FormattableString.Invariant($"Drafting {count} thoughts");

    /// <summary>The header status when paused or stepping after thoughts were proposed; the argument is how many.</summary>
    public Func<int, string> Proposed { get; init; } = static count => count == 1 ? "Drafted one thought" : FormattableString.Invariant($"Drafted {count} thoughts");

    /// <summary>The header status while thoughts are scored; the argument is how many.</summary>
    public Func<int, string> Scoring { get; init; } = static count => count == 1 ? "Scoring one thought" : FormattableString.Invariant($"Scoring {count} thoughts");

    /// <summary>The header status when paused or stepping after thoughts were scored; the argument is how many.</summary>
    public Func<int, string> Scored { get; init; } = static count => count == 1 ? "Scored one thought" : FormattableString.Invariant($"Scored {count} thoughts");

    /// <summary>The header status while the best thoughts are kept; the argument is how many survive.</summary>
    public Func<int, string> Keeping { get; init; } = static count => count == 1 ? "Keeping the top one" : FormattableString.Invariant($"Keeping the top {count}");

    /// <summary>The header status when paused or stepping after the best thoughts were kept; the argument is how many.</summary>
    public Func<int, string> KeptBest { get; init; } = static count => count == 1 ? "Kept the top one" : FormattableString.Invariant($"Kept the top {count}");

    /// <summary>The header status once the answer is found.</summary>
    public string AnswerFound { get; init; } = "Answer found";

    /// <summary>The header status of a tree without thoughts.</summary>
    public string NothingToSearch { get; init; } = "No thoughts to search";

    /// <summary>The accessible name of the group of playback buttons.</summary>
    public string PlaybackGroup { get; init; } = "Playback";

    /// <summary>The label before the beam width control on wide cards (also the control's accessible name).</summary>
    public string BeamWidth { get; init; } = "Beam width";

    /// <summary>The label before the beam width control on compact cards (under 520px).</summary>
    public string BeamWidthShort { get; init; } = "Beam";

    /// <summary>The fate of a thought that is shown but not scored yet.</summary>
    public string NotScored { get; init; } = "Not scored yet";

    /// <summary>The fate of a scored thought whose depth is not pruned yet.</summary>
    public string FateScored { get; init; } = "Scored";

    /// <summary>The fate of a thought that survived its depth.</summary>
    public string FateKept { get; init; } = "Kept";

    /// <summary>The fate of a thought that was pruned.</summary>
    public string FatePruned { get; init; } = "Pruned";

    /// <summary>The fate of a kept thought on the path from the question to the answer.</summary>
    public string FateOnPath { get; init; } = "On the winning path";

    /// <summary>The fate of the answer.</summary>
    public string FateAnswer { get; init; } = "Answer";

    /// <summary>The second line of the question's tag.</summary>
    public string QuestionMeta { get; init; } = "Question";

    /// <summary>The second line of a scored thought's tag; the arguments are the formatted score and the fate.</summary>
    public Func<string, string, string> ScoreMeta { get; init; } = static (score, fate) => $"Score {score} · {fate}";

    /// <summary>Formats a score (default two decimals, "0.82").</summary>
    public Func<double, string> FormatScore { get; init; } =
        static score => (Math.Round(score * 100.0, MidpointRounding.AwayFromZero) / 100.0).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>The accessible name of a thought; the arguments are its full text and its tag's second line.</summary>
    public Func<string, string, string> ThoughtName { get; init; } = static (text, meta) => $"{text} {meta}.";

    /// <summary>The accessible name of the question node; the argument is the full question.</summary>
    public Func<string, string> QuestionName { get; init; } = static question => $"Question: {question}";

    /// <summary>The accessible name of the tree; the argument is the full question.</summary>
    public Func<string, string> TreeName { get; init; } = static question => $"Search tree for {question}";

    /// <summary>The help text of a thought: its depth, its place among the shown siblings and their number.</summary>
    public Func<int, int, int, string> ThoughtPosition { get; init; } =
        static (depth, position, count) => FormattableString.Invariant($"Depth {depth}, {position} of {count}");

    /// <summary>Announced when the reader pauses or restarts before the first thoughts.</summary>
    public string ReadyAnnouncement { get; init; } = "Ready. Press play, or step through the search one beat at a time.";

    /// <summary>Announced after thoughts are proposed; the arguments are the depth and how many.</summary>
    public Func<int, int, string> ProposedAnnouncement { get; init; } =
        static (depth, count) => count == 1
            ? FormattableString.Invariant($"Depth {depth}: one thought proposed.")
            : FormattableString.Invariant($"Depth {depth}: {count} thoughts proposed.");

    /// <summary>Announced after thoughts are scored; the arguments are the depth, how many, the best label and its score.</summary>
    public Func<int, int, string, string, string> ScoredAnnouncement { get; init; } =
        static (depth, count, best, score) => FormattableString.Invariant($"Depth {depth}: {count} scored. Highest is {best} at {score}.");

    /// <summary>Announced after a depth is pruned; the arguments are the depth, the kept and the candidates.</summary>
    public Func<int, int, int, string> KeptAnnouncement { get; init; } =
        static (depth, kept, total) => FormattableString.Invariant($"Depth {depth}: kept {kept} of {total}, pruned {total - kept}.");

    /// <summary>Announced when the search ends; the arguments are the answer's score and full text.</summary>
    public Func<string, string, string> AnswerAnnouncement { get; init; } =
        static (score, text) => $"Answer found with a score of {score}: {text}";

    /// <summary>Announced when the beam width changes; the argument is the new width.</summary>
    public Func<int, string> BeamWidthAnnouncement { get; init; } =
        static width => FormattableString.Invariant($"Beam width {width}. The search starts over.");
}

/// <summary>
/// The built-in story of <see cref="ReasoningTree"/> (matching official <c>TKCode.Arc.ReasoningTreeSamples</c> 1:1):
/// a team plans to move a photo archive to new storage over a weekend. Three first ideas, two follow-ups each and two
/// refinements of those (21 thoughts). Greedy search (beam 1) settles for a weaker plan (0.88, Done by Sunday), whereas
/// beam 2 or 3 discovers the better plan (0.93, Small region first).
/// </summary>
internal static class ReasoningTreeSamples
{
    public const string ModelName = "Lumen 4";
    public const string Title = "Tree of thoughts";
    public const string Question = "How should we move the photo archive?";
    public const string QuestionDetail =
        "How do we move 40 TB of customer photos to the new storage cluster this weekend without taking uploads offline?";

    public static IReadOnlyList<ReasoningThought> CreateThoughts() =>
    [
        Thought("A", "Copy in batches", 0.80,
            "Copy the archive in nightly batches of about 5 TB and keep the old cluster as the source of truth.",
            Thought("A1", "Oldest albums first", 0.85,
                "Start with albums nobody has opened in a year, so mistakes touch the fewest people.",
                Thought("A1a", "Done by Sunday", 0.88, "Finish the last batch Sunday night and switch reads first thing Monday."),
                Thought("A1b", "Verify on Monday", 0.69, "Copy everything by Saturday and spend Monday comparing checksums before the switch.")),
            Thought("A2", "Skip checksums", 0.28, "Skip the checksum pass to save about six hours of copy time.",
                Thought("A2a", "Trust the copy", 0.25, "Switch reads on Saturday and fix any broken photos when customers report them."),
                Thought("A2b", "Spot-check later", 0.20, "Sample one album in a thousand next week and repair what the sample finds."))),
        Thought("B", "Pause uploads", 0.35, "Turn uploads off for the weekend so nothing changes while the archive moves.",
            Thought("B1", "Announce a freeze", 0.33, "Email every customer on Thursday that uploads stop from Friday night to Monday.",
                Thought("B1a", "Freeze two nights", 0.31, "Keep the freeze to Friday and Saturday night and reopen uploads Sunday noon."),
                Thought("B1b", "Freeze all weekend", 0.40, "Keep uploads off until Monday morning and move everything in one pass.")),
            Thought("B2", "Queue new uploads", 0.47, "Accept uploads into a holding queue and replay it after the move.",
                Thought("B2a", "Replay overnight", 0.50, "Replay the queue Sunday night once the main copy has finished."),
                Thought("B2b", "Replay in waves", 0.55, "Replay the queue region by region while watching error rates."))),
        Thought("C", "Mirror, then switch", 0.72,
            "Mirror every new write to both clusters, backfill the old photos, then move reads over.",
            Thought("C1", "Dual-write a week", 0.64, "Run dual writes for a full week before trusting the new cluster.",
                Thought("C1a", "Switch next Friday", 0.74, "Move reads next Friday after a quiet week of dual writes."),
                Thought("C1b", "Shadow reads first", 0.79, "Serve reads from the old cluster but compare every answer with the new one.")),
            Thought("C2", "Switch by region", 0.78, "Move reads one region at a time, starting with the smallest.",
                Thought("C2a", "Small region first", 0.93,
                    "Switch the smallest region Saturday and the rest Sunday if error rates stay flat."),
                Thought("C2b", "Auto roll back", 0.86,
                    "Switch every region Saturday and roll back automatically if errors pass 0.3%."))),
    ];

    private static ReasoningThought Thought(string key, string label, double score, string text, params ReasoningThought[] children)
        => new(key, label, score, text, children.Length > 0 ? children : null);
}

/// <summary>One node of a <see cref="ReasoningTreeModel"/>: the question (index 0) or a thought, with its effective score.</summary>
internal sealed class ReasoningTreeNodeData
{
    public ReasoningTreeNodeData(
        int index,
        int parent,
        int depth,
        int siblingIndex,
        string label,
        string text,
        double score,
        bool isSeeded,
        ReasoningThought? thought)
    {
        Index = index;
        Parent = parent;
        Depth = depth;
        SiblingIndex = siblingIndex;
        Label = label;
        Text = text;
        Score = score;
        IsSeeded = isSeeded;
        Thought = thought;
    }

    public int Index { get; }
    public int Parent { get; }
    public int Depth { get; }
    public int SiblingIndex { get; }
    public string Label { get; }
    public string Text { get; }
    public double Score { get; }
    public bool IsSeeded { get; }
    public ReasoningThought? Thought { get; }
    public List<int> Children { get; } = new();
    public int Hundredths => ReasoningTreeSearch.Hundredths(Score);
}

/// <summary>
/// A snapshot of the question and its thoughts, read to depth 3, with every score settled (own or seeded).
/// </summary>
internal sealed class ReasoningTreeModel
{
    public const int MaxDepth = 3;

    private ReasoningTreeModel(List<ReasoningTreeNodeData> nodes, string question, string detail)
    {
        Nodes = nodes;
        Question = question;
        QuestionDetail = detail;
    }

    public IReadOnlyList<ReasoningTreeNodeData> Nodes { get; }
    public string Question { get; }
    public string QuestionDetail { get; }
    public ReasoningTreeNodeData Root => Nodes[0];
    public int ThoughtCount => Nodes.Count - 1;

    public static ReasoningTreeModel Build(string question, string? detail, IEnumerable<ReasoningThought> thoughts, int seed)
    {
        var nodes = new List<ReasoningTreeNodeData>
        {
            new(0, -1, 0, 0, question, string.IsNullOrWhiteSpace(detail) ? question : detail, 1.0, false, null),
        };
        int sibling = 0;
        foreach (var thought in thoughts)
        {
            if (thought is null)
            {
                continue;
            }
            Add(nodes, thought, nodes[0], 1, sibling++, string.Empty, seed);
        }
        return new ReasoningTreeModel(nodes, question, nodes[0].Text);
    }

    private static void Add(
        List<ReasoningTreeNodeData> nodes,
        ReasoningThought thought,
        ReasoningTreeNodeData parent,
        int depth,
        int sibling,
        string parentKey,
        int seed)
    {
        string label = thought.Label ?? string.Empty;
        string text = string.IsNullOrWhiteSpace(thought.Text) ? label : thought.Text!;
        string segKey = thought.Key ?? label;
        string key = string.IsNullOrEmpty(parentKey) ? segKey : parentKey + "/" + segKey;
        double? own = thought.Score;
        bool seeded = own is not { } value || double.IsNaN(value);
        double score = seeded ? ReasoningTreeSearch.SeededScore(seed, key) : ReasoningTreeSearch.ClampScore(own!.Value);
        var node = new ReasoningTreeNodeData(nodes.Count, parent.Index, depth, sibling, label, text, score, seeded, thought);
        nodes.Add(node);
        parent.Children.Add(node.Index);
        if (depth >= MaxDepth || thought.Children is null)
        {
            return;
        }
        int childSibling = 0;
        foreach (var child in thought.Children)
        {
            if (child is null || ReferenceEquals(child, thought))
            {
                continue;
            }
            Add(nodes, child, node, depth + 1, childSibling++, key, seed);
        }
    }
}

/// <summary>One depth of a search: the candidates it proposed, the ones it kept and the ones it pruned (document order).</summary>
internal sealed class ReasoningTreeDepth
{
    public ReasoningTreeDepth(int depth, int[] candidates, int[] kept, int[] pruned, bool isFinal)
    {
        Depth = depth;
        Candidates = candidates;
        Kept = kept;
        Pruned = pruned;
        IsFinal = isFinal;
    }

    public int Depth { get; }
    public int[] Candidates { get; }
    public int[] Kept { get; }
    public int[] Pruned { get; }
    public bool IsFinal { get; }
}

/// <summary>The outcome of a beam search over a <see cref="ReasoningTreeModel"/>.</summary>
internal sealed class ReasoningTreeResult
{
    private readonly bool[] _shown;

    public ReasoningTreeResult(int beamWidth, IReadOnlyList<ReasoningTreeDepth> depths, int answer, int[] path, bool[] shown)
    {
        BeamWidth = beamWidth;
        Depths = depths;
        Answer = answer;
        Path = path;
        _shown = shown;
    }

    public int BeamWidth { get; }
    public IReadOnlyList<ReasoningTreeDepth> Depths { get; }
    public int Answer { get; }
    public int[] Path { get; }
    public int FinalDepth => Depths.Count;

    public bool IsShown(int index) => index >= 0 && index < _shown.Length && _shown[index];

    public int ShownThoughtCount
    {
        get
        {
            int count = 0;
            for (int i = 1; i < _shown.Length; i++)
            {
                if (_shown[i]) count++;
            }
            return count;
        }
    }

    public ReasoningTreeDepth? DepthOf(int depth) => depth >= 1 && depth <= Depths.Count ? Depths[depth - 1] : null;
}

/// <summary>
/// Pure beam search and deterministic FNV-1a + Mulberry32 score seeding ported 1:1 from
/// <c>TKCode.Arc.ReasoningTreeSearch</c>.
/// </summary>
internal static class ReasoningTreeSearch
{
    public const int MinBeamWidth = 1;
    public const int MaxBeamWidth = 3;
    public const double MaxScore = 0.99;

    public static ReasoningTreeResult Run(ReasoningTreeModel model, int beamWidth)
    {
        beamWidth = Math.Clamp(beamWidth, MinBeamWidth, MaxBeamWidth);
        var nodes = model.Nodes;
        var shown = new bool[nodes.Count];
        shown[0] = true;
        var depths = new List<ReasoningTreeDepth>();
        var frontier = new List<int> { 0 };
        int answer = -1;

        for (int depth = 1; depth <= ReasoningTreeModel.MaxDepth; depth++)
        {
            var candidates = new List<int>();
            foreach (int parent in frontier)
            {
                candidates.AddRange(nodes[parent].Children);
            }
            if (candidates.Count == 0)
            {
                break;
            }
            foreach (int candidate in candidates)
            {
                shown[candidate] = true;
            }
            int[] best = Top(model, candidates, beamWidth);
            bool isFinal = depth == ReasoningTreeModel.MaxDepth || best.All(k => nodes[k].Children.Count == 0);
            int[] kept;
            if (isFinal)
            {
                answer = Top(model, candidates, 1)[0];
                kept = [answer];
            }
            else
            {
                kept = best;
            }
            int[] pruned = candidates.Where(c => Array.IndexOf(kept, c) < 0).ToArray();
            depths.Add(new ReasoningTreeDepth(depth, candidates.ToArray(), kept, pruned, isFinal));
            if (isFinal)
            {
                break;
            }
            frontier = kept.ToList();
        }

        var path = new List<int>();
        for (int node = answer; node > 0; node = nodes[node].Parent)
        {
            path.Insert(0, node);
        }
        return new ReasoningTreeResult(beamWidth, depths, answer, path.ToArray(), shown);
    }

    public static int[] Top(ReasoningTreeModel model, IReadOnlyList<int> candidates, int count)
    {
        int[] order = new int[candidates.Count];
        for (int i = 0; i < order.Length; i++)
        {
            order[i] = i;
        }
        Array.Sort(order, (a, b) =>
        {
            int byScore = model.Nodes[candidates[b]].Score.CompareTo(model.Nodes[candidates[a]].Score);
            return byScore != 0 ? byScore : a.CompareTo(b);
        });
        int take = Math.Min(Math.Max(count, 0), order.Length);
        int[] chosen = order.Take(take).ToArray();
        Array.Sort(chosen);
        return chosen.Select(i => candidates[i]).ToArray();
    }

    public static int Best(ReasoningTreeModel model, IReadOnlyList<int> candidates)
    {
        int best = -1;
        foreach (int candidate in candidates)
        {
            if (best < 0 || model.Nodes[candidate].Score > model.Nodes[best].Score)
            {
                best = candidate;
            }
        }
        return best;
    }

    public static double ClampScore(double score) => double.IsNaN(score) ? 0.0 : Math.Clamp(score, 0.0, MaxScore);

    public static int Hundredths(double score) => (int)Math.Round(ClampScore(score) * 100.0, MidpointRounding.AwayFromZero);

    public static double SeededScore(int seed, string pathKey)
    {
        uint state = unchecked((uint)seed ^ Fnv1A(pathKey));
        double unit = Mulberry32(state);
        double score = Math.Round(0.18 + 0.78 * unit, 2, MidpointRounding.AwayFromZero);
        return Math.Clamp(score, 0.05, MaxScore);
    }

    public static uint Fnv1A(string text)
    {
        uint hash = 2166136261u;
        foreach (char c in text)
        {
            hash ^= c;
            hash = unchecked(hash * 16777619u);
        }
        return hash;
    }

    public static double Mulberry32(uint state)
    {
        unchecked
        {
            uint a = state + 0x6D2B79F5u;
            uint t = a;
            t = (t ^ (t >> 15)) * (t | 1u);
            t ^= t + (t ^ (t >> 7)) * (t | 61u);
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}
