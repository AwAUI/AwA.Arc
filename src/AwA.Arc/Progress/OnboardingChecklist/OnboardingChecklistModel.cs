using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc;

/// <summary>
/// Pure state machine for <see cref="OnboardingChecklist"/> (1:1 port of
/// <c>TKCode.Arc/Progress/OnboardingChecklist/OnboardingChecklistModel.cs</c>):
/// tracks open vs. settled-completed steps, auto-advances expansion to the next unfinished step,
/// manages async action pending/error states, and produces polite accessibility announcements.
/// </summary>
internal sealed class OnboardingChecklistModel
{
    private readonly List<OnboardingStep> _steps = new();
    private readonly Dictionary<string, OnboardingStep> _byId = new(StringComparer.Ordinal);
    private readonly HashSet<string> _done = new(StringComparer.Ordinal);
    private readonly HashSet<string> _settled = new(StringComparer.Ordinal);
    private readonly HashSet<string> _pending = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _errors = new(StringComparer.Ordinal);

    private string? _expanded;
    private bool _groupOpen;
    private string _message = string.Empty;

    public OnboardingChecklistStrings Strings { get; set; } = OnboardingChecklistStrings.Default;

    public IReadOnlyList<OnboardingStep> Steps => _steps;
    public int Total => _steps.Count;
    public string? Expanded => _expanded;
    public bool GroupOpen => _groupOpen;
    public string Message => _message;

    public int DoneCount => _done.Count;
    public int SettledCount => _settled.Count;
    public bool IsComplete => _steps.Count > 0 && _done.Count == _steps.Count;

    public bool IsDone(string id) => _done.Contains(id);
    public bool IsSettled(string id) => _settled.Contains(id);
    public bool IsSettling(string id) => _done.Contains(id) && !_settled.Contains(id);
    public bool IsPending(string id) => _pending.Contains(id);
    public string? ErrorOf(string id) => _errors.TryGetValue(id, out var err) ? err : null;

    /// <summary>Returns finished step IDs in step order.</summary>
    public List<string> GetDoneIds()
    {
        var result = new List<string>(_done.Count);
        for (int i = 0; i < _steps.Count; i++)
        {
            if (_done.Contains(_steps[i].Id))
            {
                result.Add(_steps[i].Id);
            }
        }
        return result;
    }

    public void Init(IReadOnlyList<OnboardingStep> steps, IReadOnlyCollection<string>? controlledCompleted, bool groupCompleted)
    {
        LoadSteps(steps);
        _done.Clear();
        _settled.Clear();
        _pending.Clear();
        _errors.Clear();
        _groupOpen = false;
        _message = string.Empty;

        if (controlledCompleted is not null)
        {
            foreach (var id in controlledCompleted)
            {
                if (_byId.ContainsKey(id))
                {
                    _done.Add(id);
                    if (groupCompleted)
                    {
                        _settled.Add(id);
                    }
                }
            }
        }
        else
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                if (_steps[i].Completed)
                {
                    _done.Add(_steps[i].Id);
                    if (groupCompleted)
                    {
                        _settled.Add(_steps[i].Id);
                    }
                }
            }
        }

        _expanded = FirstOpenId();
    }

    public bool SyncSteps(IReadOnlyList<OnboardingStep> steps, bool groupCompleted)
    {
        bool changed = HasStepListChanged(steps);
        if (!changed)
        {
            return false;
        }

        LoadSteps(steps);
        _done.RemoveWhere(id => !_byId.ContainsKey(id));
        _settled.RemoveWhere(id => !_byId.ContainsKey(id) || !_done.Contains(id));
        _pending.RemoveWhere(id => !_byId.ContainsKey(id));

        if (_errors.Count > 0)
        {
            var stale = new List<string>();
            foreach (var key in _errors.Keys)
            {
                if (!_byId.ContainsKey(key)) stale.Add(key);
            }
            for (int i = 0; i < stale.Count; i++) _errors.Remove(stale[i]);
        }

        if (!groupCompleted)
        {
            _settled.Clear();
            _groupOpen = false;
        }
        else if (_settled.Count == 0)
        {
            _groupOpen = false;
        }

        if (_expanded is not null && (!_byId.ContainsKey(_expanded) || _settled.Contains(_expanded)))
        {
            _expanded = FirstOpenId();
        }

        return true;
    }

    /// <summary>Synchronizes controlled completed IDs without triggering events or settling delays.</summary>
    public bool SyncControlledCompleted(IReadOnlyCollection<string> completed, bool groupCompleted)
    {
        bool changed = false;
        var target = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in completed)
        {
            if (_byId.ContainsKey(id))
            {
                target.Add(id);
            }
        }

        if (target.Count != _done.Count || !_done.SetEquals(target))
        {
            changed = true;
            _done.Clear();
            _settled.Clear();
            foreach (var id in target)
            {
                _done.Add(id);
                if (groupCompleted)
                {
                    _settled.Add(id);
                }
                _pending.Remove(id);
                _errors.Remove(id);
            }
            if (_settled.Count == 0)
            {
                _groupOpen = false;
            }
            if (_expanded is not null && _settled.Contains(_expanded))
            {
                _expanded = FirstOpenId();
            }
            else if (_expanded is null)
            {
                _expanded = FirstOpenId();
            }
        }

        return changed;
    }

    public bool Check(string id, bool settleImmediately)
    {
        if (!_byId.TryGetValue(id, out var step) || !_done.Add(id))
        {
            return false;
        }

        _pending.Remove(id);
        _errors.Remove(id);

        if (settleImmediately)
        {
            _settled.Add(id);
        }

        if (string.Equals(_expanded, id, StringComparison.Ordinal))
        {
            _expanded = NextOpenIdAfter(id) ?? FirstOpenId();
        }

        var strings = Strings;
        _message = _done.Count == _steps.Count
            ? string.Format(CultureInfo.CurrentCulture, strings.AllDoneFormat, _steps.Count)
            : string.Format(CultureInfo.CurrentCulture, strings.StepDoneFormat, step.Title, _done.Count, _steps.Count);

        return true;
    }

    public bool Settle(string id)
    {
        if (!_done.Contains(id) || !_settled.Add(id))
        {
            return false;
        }

        if (string.Equals(_expanded, id, StringComparison.Ordinal))
        {
            _expanded = NextOpenIdAfter(id) ?? FirstOpenId();
        }
        return true;
    }

    public bool SettleAll()
    {
        bool changed = false;
        foreach (var id in _done)
        {
            if (_settled.Add(id))
            {
                changed = true;
            }
        }
        if (changed && _expanded is not null && _settled.Contains(_expanded))
        {
            _expanded = FirstOpenId();
        }
        return changed;
    }

    public bool Uncheck(string id)
    {
        if (!_byId.TryGetValue(id, out var step) || !_done.Remove(id))
        {
            return false;
        }

        _settled.Remove(id);
        _pending.Remove(id);
        _errors.Remove(id);
        _expanded = id;

        if (_settled.Count == 0)
        {
            _groupOpen = false;
        }

        var strings = Strings;
        _message = string.Format(CultureInfo.CurrentCulture, strings.StepUndoneFormat, step.Title, _done.Count, _steps.Count);
        return true;
    }

    public void Expand(string id)
    {
        if (!_byId.ContainsKey(id) || _settled.Contains(id))
        {
            return;
        }
        _expanded = string.Equals(_expanded, id, StringComparison.Ordinal) ? null : id;
    }

    public void ToggleGroup()
    {
        if (_settled.Count == 0)
        {
            _groupOpen = false;
            return;
        }
        _groupOpen = !_groupOpen;
    }

    public void Start(string id)
    {
        if (!_byId.ContainsKey(id) || _done.Contains(id))
        {
            return;
        }
        _pending.Add(id);
        _errors.Remove(id);
    }

    public void Fail(string id, string error)
    {
        _pending.Remove(id);
        if (_byId.ContainsKey(id))
        {
            _errors[id] = error;
            _expanded = id;
        }
    }

    public void FinishPendingWithoutCheck(string id)
    {
        _pending.Remove(id);
    }

    private void LoadSteps(IReadOnlyList<OnboardingStep> steps)
    {
        _steps.Clear();
        _byId.Clear();
        for (int i = 0; i < steps.Count; i++)
        {
            var s = steps[i];
            if (!string.IsNullOrEmpty(s.Id) && _byId.TryAdd(s.Id, s))
            {
                _steps.Add(s);
            }
        }
    }

    private bool HasStepListChanged(IReadOnlyList<OnboardingStep> steps)
    {
        int valid = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            if (string.IsNullOrEmpty(steps[i].Id)) continue;
            if (valid >= _steps.Count || !Equals(_steps[valid], steps[i]))
            {
                return true;
            }
            valid++;
        }
        return valid != _steps.Count;
    }

    private string? FirstOpenId()
    {
        for (int i = 0; i < _steps.Count; i++)
        {
            if (!_done.Contains(_steps[i].Id))
            {
                return _steps[i].Id;
            }
        }
        return null;
    }

    private string? NextOpenIdAfter(string id)
    {
        int idx = -1;
        for (int i = 0; i < _steps.Count; i++)
        {
            if (string.Equals(_steps[i].Id, id, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }
        if (idx < 0) return null;

        for (int i = idx + 1; i < _steps.Count; i++)
        {
            if (!_done.Contains(_steps[i].Id))
            {
                return _steps[i].Id;
            }
        }
        return null;
    }
}
