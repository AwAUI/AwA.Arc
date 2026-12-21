using System;
using System.Collections.Generic;

namespace AwA.Arc;

/// <summary>A single calculated field rule mapping dependency fields to a computed target field.</summary>
public sealed class CalculatedFieldRule
{
    public CalculatedFieldRule(
        string targetField,
        IReadOnlyList<string> dependencies,
        Func<IRecordData, object?> compute)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetField);
        ArgumentNullException.ThrowIfNull(dependencies);
        ArgumentNullException.ThrowIfNull(compute);
        TargetField = targetField;
        Dependencies = dependencies;
        Compute = compute;
    }

    /// <summary>Target field key updated by this rule.</summary>
    public string TargetField { get; }

    /// <summary>Source field keys that this rule depends on.</summary>
    public IReadOnlyList<string> Dependencies { get; }

    /// <summary>Pure calculation delegate evaluated against an <see cref="IRecordData"/> instance.</summary>
    public Func<IRecordData, object?> Compute { get; }

    /// <summary>Creates a decimal-typed calculated field rule with optional precision rounding.</summary>
    public static CalculatedFieldRule Decimal(
        string targetField,
        IReadOnlyList<string> dependencies,
        Func<IRecordData, decimal?> compute,
        int? precision = null,
        MidpointRounding rounding = MidpointRounding.AwayFromZero)
    {
        ArgumentNullException.ThrowIfNull(compute);
        return new CalculatedFieldRule(
            targetField,
            dependencies,
            data =>
            {
                var value = compute(data);
                if (!value.HasValue) return null;
                return precision.HasValue
                    ? Math.Round(value.Value, Math.Max(0, precision.Value), rounding)
                    : value.Value;
            });
    }
}

/// <summary>
/// Configurable dependency-ordered cross-field recalculation engine with topological sorting
/// and explicit cycle detection (zero runtime reflection, NativeAOT safe).
/// </summary>
public sealed class CalculatedFieldsEngine
{
    private readonly List<CalculatedFieldRule> _rules = new();
    private readonly Dictionary<string, CalculatedFieldRule> _ruleMap = new(StringComparer.Ordinal);
    private List<CalculatedFieldRule>? _ordered;

    public CalculatedFieldsEngine(IEnumerable<CalculatedFieldRule>? rules = null)
    {
        if (rules is not null)
        {
            foreach (var rule in rules) AddRule(rule);
        }
    }

    /// <summary>Registered calculation rules.</summary>
    public IReadOnlyList<CalculatedFieldRule> Rules => _rules;

    /// <summary>Registers or replaces a rule targeting <see cref="CalculatedFieldRule.TargetField"/>.</summary>
    public CalculatedFieldsEngine AddRule(CalculatedFieldRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (_ruleMap.TryGetValue(rule.TargetField, out var existing))
        {
            int idx = _rules.IndexOf(existing);
            if (idx >= 0) _rules[idx] = rule;
        }
        else
        {
            _rules.Add(rule);
        }
        _ruleMap[rule.TargetField] = rule;
        _ordered = null;
        return this;
    }

    /// <summary>Returns the topologically sorted evaluation order, throwing if a dependency cycle exists.</summary>
    public IReadOnlyList<string> GetEvaluationOrder()
    {
        var sorted = EnsureSorted();
        var names = new string[sorted.Count];
        for (int i = 0; i < sorted.Count; i++) names[i] = sorted[i].TargetField;
        return names;
    }

    /// <summary>Validates that rules form a DAG and reports the cycle path when invalid.</summary>
    public bool TryValidateOrder(out string? errorMessage, out IReadOnlyList<string> cyclePath)
    {
        if (TryTopologicalSort(out _, out var cycle))
        {
            errorMessage = null;
            cyclePath = Array.Empty<string>();
            return true;
        }

        cyclePath = cycle;
        errorMessage = "Circular dependency detected in calculated fields: " + string.Join(" -> ", cycle);
        return false;
    }

    /// <summary>
    /// Evaluates calculated rules in dependency order against <paramref name="data"/>.
    /// When <paramref name="changedField"/> is supplied, only downstream dependent rules execute.
    /// Returns the list of target field keys whose values changed.
    /// </summary>
    public IReadOnlyList<string> Recalculate(IRecordData data, string? changedField = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        var sorted = EnsureSorted();
        var updated = new List<string>();

        HashSet<string>? dirty = null;
        if (!string.IsNullOrEmpty(changedField))
        {
            dirty = new HashSet<string>(StringComparer.Ordinal) { changedField };
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            var rule = sorted[i];
            if (dirty is not null && !DependsOnAny(rule, dirty))
            {
                continue;
            }

            object? previous = data.GetValue(rule.TargetField);
            object? next = rule.Compute(data);
            if (!RecordValueConvert.ValuesEqual(previous, next))
            {
                data.SetValue(rule.TargetField, next);
                updated.Add(rule.TargetField);
                dirty?.Add(rule.TargetField);
            }
        }

        return updated;
    }

    /// <summary>Evaluates all rules across every record in <paramref name="rows"/>.</summary>
    public int RecalculateAll(IReadOnlyList<IRecordData> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        EnsureSorted();
        int changedCount = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            changedCount += Recalculate(rows[i]).Count;
        }
        return changedCount;
    }

    private List<CalculatedFieldRule> EnsureSorted()
    {
        if (_ordered is not null) return _ordered;
        if (!TryTopologicalSort(out var sorted, out var cycle))
        {
            throw new InvalidOperationException(
                "Circular dependency detected in calculated fields: " + string.Join(" -> ", cycle));
        }
        _ordered = sorted;
        return sorted;
    }

    private bool TryTopologicalSort(out List<CalculatedFieldRule> sorted, out List<string> cycle)
    {
        sorted = new List<CalculatedFieldRule>(_rules.Count);
        cycle = new List<string>();

        // Detect self-cycles immediately
        for (int i = 0; i < _rules.Count; i++)
        {
            var rule = _rules[i];
            for (int d = 0; d < rule.Dependencies.Count; d++)
            {
                if (string.Equals(rule.Dependencies[d], rule.TargetField, StringComparison.Ordinal))
                {
                    cycle.Add(rule.TargetField);
                    cycle.Add(rule.TargetField);
                    return false;
                }
            }
        }

        // Build adjacency list (dependency -> dependents) and in-degree restricted to rule targets
        var inDegree = new Dictionary<string, int>(_rules.Count, StringComparer.Ordinal);
        var dependents = new Dictionary<string, List<string>>(_rules.Count, StringComparer.Ordinal);
        var registrationOrder = new Dictionary<string, int>(_rules.Count, StringComparer.Ordinal);

        for (int i = 0; i < _rules.Count; i++)
        {
            string target = _rules[i].TargetField;
            inDegree[target] = 0;
            registrationOrder[target] = i;
        }

        for (int i = 0; i < _rules.Count; i++)
        {
            var rule = _rules[i];
            var seenDeps = new HashSet<string>(StringComparer.Ordinal);
            for (int d = 0; d < rule.Dependencies.Count; d++)
            {
                string dep = rule.Dependencies[d];
                if (!seenDeps.Add(dep) || !_ruleMap.ContainsKey(dep)) continue;
                inDegree[rule.TargetField]++;
                if (!dependents.TryGetValue(dep, out var list))
                {
                    list = new List<string>();
                    dependents[dep] = list;
                }
                list.Add(rule.TargetField);
            }
        }

        // Deterministic Kahn's sort ordered by registration index
        var ready = new List<string>();
        foreach (var rule in _rules)
        {
            if (inDegree[rule.TargetField] == 0) ready.Add(rule.TargetField);
        }

        while (ready.Count > 0)
        {
            // Pick earliest registered ready node for deterministic order
            int bestIdx = 0;
            int bestOrder = registrationOrder[ready[0]];
            for (int i = 1; i < ready.Count; i++)
            {
                int ord = registrationOrder[ready[i]];
                if (ord < bestOrder)
                {
                    bestOrder = ord;
                    bestIdx = i;
                }
            }

            string current = ready[bestIdx];
            ready.RemoveAt(bestIdx);
            sorted.Add(_ruleMap[current]);

            if (dependents.TryGetValue(current, out var nextList))
            {
                for (int i = 0; i < nextList.Count; i++)
                {
                    string depTarget = nextList[i];
                    int deg = --inDegree[depTarget];
                    if (deg == 0) ready.Add(depTarget);
                }
            }
        }

        if (sorted.Count == _rules.Count)
        {
            return true;
        }

        // Extract exact cycle path using DFS over remaining nodes
        var state = new Dictionary<string, int>(StringComparer.Ordinal); // 0=unvisited, 1=visiting, 2=done
        var stack = new List<string>();
        foreach (var rule in _rules)
        {
            if (inDegree[rule.TargetField] > 0 && !state.ContainsKey(rule.TargetField))
            {
                if (FindCycleDfs(rule.TargetField, state, stack, cycle))
                {
                    return false;
                }
            }
        }

        return false;
    }

    private bool FindCycleDfs(
        string node,
        Dictionary<string, int> state,
        List<string> stack,
        List<string> cycle)
    {
        state[node] = 1;
        stack.Add(node);

        if (_ruleMap.TryGetValue(node, out var rule))
        {
            for (int i = 0; i < rule.Dependencies.Count; i++)
            {
                string dep = rule.Dependencies[i];
                if (!_ruleMap.ContainsKey(dep)) continue;
                int depState = state.GetValueOrDefault(dep);
                if (depState == 1)
                {
                    int start = stack.IndexOf(dep);
                    for (int k = start; k < stack.Count; k++) cycle.Add(stack[k]);
                    cycle.Add(dep);
                    return true;
                }
                if (depState == 0 && FindCycleDfs(dep, state, stack, cycle))
                {
                    return true;
                }
            }
        }

        stack.RemoveAt(stack.Count - 1);
        state[node] = 2;
        return false;
    }

    private static bool DependsOnAny(CalculatedFieldRule rule, HashSet<string> dirty)
    {
        for (int i = 0; i < rule.Dependencies.Count; i++)
        {
            if (dirty.Contains(rule.Dependencies[i])) return true;
        }
        return false;
    }
}
