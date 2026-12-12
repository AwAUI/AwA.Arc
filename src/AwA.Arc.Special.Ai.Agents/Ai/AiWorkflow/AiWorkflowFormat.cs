using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure helpers of <see cref="AiWorkflow"/> (1:1 port of <c>TKCode.Arc.AiWorkflowFormat</c>):
/// duration formatting &amp; parsing, confidence formatting, catalog filtering, step traversal, id generation,
/// immutable add/remove/reorder, and branch-aware next-step resolution.
/// </summary>
internal static class AiWorkflowFormat
{
    /// <summary><c>"700ms"</c> under a second, <c>"1.2s"</c> under a minute, then <c>"1m 05s"</c>.</summary>
    public static string Duration(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
        {
            span = TimeSpan.Zero;
        }
        long ms = (long)Math.Round(span.TotalMilliseconds, MidpointRounding.AwayFromZero);
        if (ms < 1000)
        {
            return ms.ToString(CultureInfo.InvariantCulture) + "ms";
        }
        if (ms < 60_000)
        {
            long tenths = (long)Math.Round(ms / 100.0, MidpointRounding.AwayFromZero);
            if (tenths >= 600)
            {
                return "1m 00s";
            }
            long whole = tenths / 10;
            long frac = tenths % 10;
            return string.Create(CultureInfo.InvariantCulture, $"{whole}.{frac}s");
        }
        long totalSec = (long)Math.Round(span.TotalSeconds, MidpointRounding.AwayFromZero);
        long minutes = totalSec / 60;
        long seconds = totalSec % 60;
        return string.Create(CultureInfo.InvariantCulture, $"{minutes}m {seconds:00}s");
    }

    /// <summary>Parses a legacy duration string (<c>"640ms"</c>, <c>"1.2s"</c>, <c>"1m 05s"</c>).</summary>
    public static TimeSpan? ParseDuration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        string trimmed = value.Trim();
        if (trimmed.EndsWith("ms", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(trimmed[..^2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double ms))
        {
            return TimeSpan.FromMilliseconds(Math.Max(0.0, ms));
        }
        int mIdx = trimmed.IndexOf('m', StringComparison.OrdinalIgnoreCase);
        if (mIdx > 0 && trimmed.EndsWith("s", StringComparison.OrdinalIgnoreCase))
        {
            string minPart = trimmed[..mIdx].Trim();
            string secPart = trimmed[(mIdx + 1)..^1].Trim();
            if (double.TryParse(minPart, NumberStyles.Float, CultureInfo.InvariantCulture, out double mins)
                && double.TryParse(secPart, NumberStyles.Float, CultureInfo.InvariantCulture, out double secs))
            {
                return TimeSpan.FromSeconds(Math.Max(0.0, mins * 60.0 + secs));
            }
        }
        if (trimmed.EndsWith("s", StringComparison.OrdinalIgnoreCase)
            && double.TryParse(trimmed[..^1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double sec))
        {
            return TimeSpan.FromSeconds(Math.Max(0.0, sec));
        }
        return null;
    }

    /// <summary>Confidence in monospace: <c>"0.94"</c>.</summary>
    public static string Confidence(double value)
        => Math.Clamp(value, 0.0, 1.0).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>
    /// Filters catalog entries for the add-step menu: leaves out triggers and (when <paramref name="allowsBranch"/> is false)
    /// branch entries, and requires every whitespace-delimited query word to appear in title, app name, or detail.
    /// </summary>
    public static List<AiWorkflowCatalogItem> Filter(
        IEnumerable<AiWorkflowCatalogItem> catalog,
        string? query,
        bool allowsBranch)
    {
        string[] words = string.IsNullOrWhiteSpace(query)
            ? []
            : query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new List<AiWorkflowCatalogItem>();
        foreach (var item in catalog)
        {
            if (item.Kind == AiWorkflowStepKind.Trigger || (item.Kind == AiWorkflowStepKind.Branch && !allowsBranch))
            {
                continue;
            }
            if (words.Length == 0)
            {
                result.Add(item);
                continue;
            }
            string haystack = item.Title + " " + item.App?.Name + " " + item.Detail;
            bool matches = true;
            for (int i = 0; i < words.Length; i++)
            {
                if (haystack.IndexOf(words[i], StringComparison.OrdinalIgnoreCase) < 0)
                {
                    matches = false;
                    break;
                }
            }
            if (matches)
            {
                result.Add(item);
            }
        }
        return result;
    }

    /// <summary>Returns the trigger entries of the catalog (for the empty state).</summary>
    public static List<AiWorkflowCatalogItem> Triggers(IEnumerable<AiWorkflowCatalogItem> catalog)
    {
        var result = new List<AiWorkflowCatalogItem>();
        foreach (var item in catalog)
        {
            if (item.Kind == AiWorkflowStepKind.Trigger)
            {
                result.Add(item);
            }
        }
        return result;
    }

    /// <summary>Every step of the flow, including nested branch path steps, in depth-first order.</summary>
    public static IEnumerable<AiWorkflowStep> All(IEnumerable<AiWorkflowStep> steps)
    {
        foreach (var step in steps)
        {
            yield return step;
            if (step.Paths is { Count: > 0 })
            {
                foreach (var path in step.Paths)
                {
                    foreach (var inner in All(path.Steps))
                    {
                        yield return inner;
                    }
                }
            }
        }
    }

    /// <summary>The flow's branch (the last top-level step when it is a branch).</summary>
    public static AiWorkflowStep? Branch(IReadOnlyList<AiWorkflowStep> steps)
        => steps.Count > 0 && steps[^1].Kind == AiWorkflowStepKind.Branch ? steps[^1] : null;

    /// <summary>Generates an unused id: kind stem plus 1-based number (<c>"action-1"</c>).</summary>
    public static string NewId(IEnumerable<AiWorkflowStep> steps, AiWorkflowStepKind kind)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in All(steps))
        {
            used.Add(s.Id);
        }
        string stem = kind switch
        {
            AiWorkflowStepKind.Trigger => "trigger",
            AiWorkflowStepKind.Ai => "ai",
            AiWorkflowStepKind.Branch => "branch",
            _ => "action",
        };
        for (int n = 1; ; n++)
        {
            string id = stem + "-" + n.ToString(CultureInfo.InvariantCulture);
            if (!used.Contains(id))
            {
                return id;
            }
        }
    }

    /// <summary>
    /// Returns a cloned list with <paramref name="step"/> added: triggers go first, anything else at the end of the
    /// active branch path (<paramref name="pathId"/>) when the flow ends in a branch, otherwise at the end of the flow.
    /// </summary>
    public static List<AiWorkflowStep> Add(IReadOnlyList<AiWorkflowStep> steps, AiWorkflowStep step, string? pathId)
    {
        var copy = new List<AiWorkflowStep>(steps.Count + 1);
        for (int i = 0; i < steps.Count; i++)
        {
            copy.Add(steps[i].DeepClone());
        }
        if (step.Kind == AiWorkflowStepKind.Trigger)
        {
            copy.Insert(0, step);
            return copy;
        }
        if (Branch(copy) is { } branch && step.Kind != AiWorkflowStepKind.Branch && branch.Paths.Count > 0)
        {
            var path = branch.Paths.FirstOrDefault(p => string.Equals(p.Id, pathId, StringComparison.Ordinal))
                ?? branch.Paths[0];
            path.Steps.Add(step);
            return copy;
        }
        copy.Add(step);
        return copy;
    }

    /// <summary>Returns a cloned list with <paramref name="id"/> removed (top-level or inside any branch path).</summary>
    public static List<AiWorkflowStep> Remove(IReadOnlyList<AiWorkflowStep> steps, string id)
    {
        var copy = new List<AiWorkflowStep>(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            copy.Add(steps[i].DeepClone());
        }
        RemoveFrom(copy, id);
        return copy;
    }

    /// <summary>
    /// Reorders a movable step (not Trigger, not Branch) by <paramref name="delta"/> (-1 up, +1 down) within its
    /// container (top-level between triggers and branch, or within its branch path). Returns null if no move occurred.
    /// </summary>
    public static List<AiWorkflowStep>? Move(IReadOnlyList<AiWorkflowStep> steps, string id, int delta)
    {
        if (delta == 0)
        {
            return null;
        }
        var copy = new List<AiWorkflowStep>(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            copy.Add(steps[i].DeepClone());
        }

        // Top-level list (triggers stay pinned at start, branch stays pinned at end)
        int topIndex = IndexOf(copy, id);
        if (topIndex >= 0)
        {
            var step = copy[topIndex];
            if (step.Kind is AiWorkflowStepKind.Trigger or AiWorkflowStepKind.Branch)
            {
                return null;
            }
            int minIndex = 0;
            while (minIndex < copy.Count && copy[minIndex].Kind == AiWorkflowStepKind.Trigger)
            {
                minIndex++;
            }
            int maxIndex = copy.Count - 1;
            if (maxIndex >= 0 && copy[maxIndex].Kind == AiWorkflowStepKind.Branch)
            {
                maxIndex--;
            }
            int target = Math.Clamp(topIndex + delta, minIndex, maxIndex);
            if (target == topIndex)
            {
                return null;
            }
            copy.RemoveAt(topIndex);
            copy.Insert(target, step);
            return copy;
        }

        // Inside a branch path
        if (Branch(copy) is { } branch)
        {
            for (int p = 0; p < branch.Paths.Count; p++)
            {
                var pathSteps = branch.Paths[p].Steps;
                int idx = IndexOf(pathSteps, id);
                if (idx >= 0)
                {
                    int target = Math.Clamp(idx + delta, 0, pathSteps.Count - 1);
                    if (target == idx)
                    {
                        return null;
                    }
                    var item = pathSteps[idx];
                    pathSteps.RemoveAt(idx);
                    pathSteps.Insert(target, item);
                    return copy;
                }
            }
        }
        return null;
    }

    private static bool RemoveFrom(List<AiWorkflowStep> steps, string id)
    {
        int index = IndexOf(steps, id);
        if (index >= 0)
        {
            steps.RemoveAt(index);
            return true;
        }
        for (int i = 0; i < steps.Count; i++)
        {
            var paths = steps[i].Paths;
            for (int p = 0; p < paths.Count; p++)
            {
                if (RemoveFrom(paths[p].Steps, id))
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Returns the step a run visits after <paramref name="current"/>: the next top-level step, or after a branch
    /// the first step of <paramref name="routePathId"/>, then the remaining steps on that path, or null at the end.
    /// </summary>
    public static AiWorkflowStep? Next(IReadOnlyList<AiWorkflowStep> steps, AiWorkflowStep current, string? routePathId)
    {
        int index = IndexOf(steps, current.Id);
        if (index >= 0)
        {
            if (current.Kind == AiWorkflowStepKind.Branch)
            {
                var path = current.Paths.FirstOrDefault(p => string.Equals(p.Id, routePathId, StringComparison.Ordinal));
                return path is { Steps.Count: > 0 } ? path.Steps[0] : null;
            }
            return index + 1 < steps.Count ? steps[index + 1] : null;
        }
        if (Branch(steps) is { } branch)
        {
            for (int p = 0; p < branch.Paths.Count; p++)
            {
                var path = branch.Paths[p];
                int at = IndexOf(path.Steps, current.Id);
                if (at >= 0)
                {
                    return at + 1 < path.Steps.Count ? path.Steps[at + 1] : null;
                }
            }
        }
        return null;
    }

    private static int IndexOf(IReadOnlyList<AiWorkflowStep> steps, string id)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (string.Equals(steps[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
