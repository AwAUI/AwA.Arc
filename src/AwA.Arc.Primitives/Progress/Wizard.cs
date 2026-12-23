using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Execution state of a <see cref="Wizard"/> orchestration lifecycle.</summary>
public enum WizardState
{
    Idle,
    Validating,
    Submitting,
    Error,
    Completed,
}

/// <summary>Outcome returned by <see cref="Wizard.OnFinishAsync"/>.</summary>
public sealed record WizardSubmitResult(bool Success, string? ErrorMessage = null);

/// <summary>Step definition for <see cref="Wizard"/>.</summary>
public sealed class WizardStep
{
    public WizardStep(string id, string title, Func<Node> content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(content);
        Id = id;
        Title = title;
        Content = content;
    }

    /// <summary>Stable identifier for the step.</summary>
    public string Id { get; }

    /// <summary>Step display title.</summary>
    public string Title { get; set; }

    /// <summary>Optional subtitle shown below the title in <see cref="Stepper"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Optional custom icon node passed to <see cref="StepItem.Icon"/>.</summary>
    public Node? Icon { get; set; }

    /// <summary>When true, displays a warning indicator until resolved or overridden.</summary>
    public bool HasWarning { get; set; }

    /// <summary>Allows skipping this step without running validation.</summary>
    public bool CanSkip { get; set; }

    /// <summary>When true, prevents entering or jumping to this step until unlocked.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Render factory for the step body content.</summary>
    public Func<Node> Content { get; set; }

    /// <summary>Optional synchronous validator returning an error message, or null when valid.</summary>
    public Func<string?>? Validate { get; set; }

    /// <summary>Optional asynchronous validator returning an error message, or null when valid.</summary>
    public Func<CancellationToken, Task<string?>>? ValidateAsync { get; set; }

    /// <summary>Optional callback invoked when entering the step.</summary>
    public Action? OnEnter { get; set; }

    /// <summary>Optional callback invoked when leaving the step.</summary>
    public Action? OnLeave { get; set; }
}

/// <summary>
/// Multi-step workflow orchestrator wrapping <see cref="Stepper"/> with step skipping, locking,
/// Back/Next/Finish/Cancel actions, sync and async per-step validation with cancellation, and final async submit lifecycle.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Active CancellationTokenSource is disposed in OnUnmount.")]
public sealed partial class Wizard : Component
{
    private ControllableState<int> _activeIndex => field ??= new();
    private State<WizardState> _state => field ??= new(WizardState.Idle);
    private State<string?> _errorMessage => field ??= new((string?)null);
    private State<Dictionary<string, StepStatus>> _statuses => field ??= new(() => new Dictionary<string, StepStatus>(StringComparer.Ordinal));
    private State<HashSet<string>> _visited => field ??= new(() => new HashSet<string>(StringComparer.Ordinal));
    private State<string> _announcement => field ??= new("");
    private CancellationTokenSource? _activeCts;
    private long _opVersion;
    private int _lastActiveIndex;
    private bool _enteredInitial;
    private bool _readyNotified;

    /// <summary>Ordered step definitions.</summary>
    public IReadOnlyList<WizardStep> Steps { get; set; } = Array.Empty<WizardStep>();

    /// <summary>Controlled active step index.</summary>
    public int? ActiveIndex { get; set; }

    /// <summary>Initial step index when uncontrolled.</summary>
    public int DefaultActiveIndex { get; set; }

    /// <summary>Callback invoked when the active step index changes.</summary>
    public Action<int>? ActiveIndexChanged { get; set; }

    /// <summary>Lays out the wrapped <see cref="Stepper"/> and step panel side-by-side when true.</summary>
    public bool Vertical { get; set; }

    /// <summary>Allows clicking steps in the <see cref="Stepper"/> to navigate directly (subject to <see cref="Linear"/> and <see cref="WizardStep.IsLocked"/>).</summary>
    public bool AllowStepClick { get; set; } = true;

    /// <summary>When true, prevents jumping forward via step clicks to unvisited steps.</summary>
    public bool Linear { get; set; } = true;

    /// <summary>Shows the Cancel button in the action bar (default true).</summary>
    public bool ShowCancelButton { get; set; } = true;

    /// <summary>When true, shows the Skip button whenever the current step allows skipping.</summary>
    public bool ShowSkipButton { get; set; } = true;

    /// <summary>Optional header content rendered above the stepper.</summary>
    public Node? Header { get; set; }

    /// <summary>Optional extra node rendered on the left side of the footer bar.</summary>
    public Node? FooterExtra { get; set; }

    /// <summary>Optional view displayed once final async submission succeeds.</summary>
    public Node? CompletedContent { get; set; }

    /// <summary>Final async submit callback invoked after validating the last step.</summary>
    public Func<CancellationToken, Task<WizardSubmitResult>>? OnFinishAsync { get; set; }

    /// <summary>Optional sync callback invoked after finishing successfully.</summary>
    public Action? OnFinish { get; set; }

    /// <summary>Optional callback invoked when Cancel is pressed (after aborting any in-flight operation).</summary>
    public Action? OnCancel { get; set; }

    /// <summary>Optional callback invoked with (previousIndex, nextIndex) whenever the step changes.</summary>
    public Action<int, int>? OnStepChanged { get; set; }

    /// <summary>Optional callback invoked with the skipped step index.</summary>
    public Action<int>? OnStepSkipped { get; set; }

    /// <summary>Accessible label for the wizard region.</summary>
    public string AriaLabel { get; set; } = "Wizard";

    public string BackLabel { get; set; } = "Back";
    public string NextLabel { get; set; } = "Next";
    public string SkipLabel { get; set; } = "Skip";
    public string FinishLabel { get; set; } = "Finish";
    public string CancelLabel { get; set; } = "Cancel";
    public string CancelOperationLabel { get; set; } = "Cancel operation";
    public string ValidatingLabel { get; set; } = "Validating...";
    public string SubmittingLabel { get; set; } = "Submitting...";

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional callback invoked once mounted and ready.</summary>
    public Action<Wizard>? OnReady { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current lifecycle state.</summary>
    public WizardState CurrentState => _state.Peek();

    /// <summary>Current validation or submit error message, if any.</summary>
    public string? CurrentError => _errorMessage.Peek();

    /// <summary>Current resolved active step index.</summary>
    public int CurrentIndex => ClampIndex(_lastActiveIndex, Steps?.Count ?? 0);

    /// <summary>Returns the recorded status override for a step id, if present.</summary>
    public StepStatus? GetStepStatus(string stepId)
        => _statuses.Peek().TryGetValue(stepId, out var status) ? status : null;

    /// <summary>Cancels any in-flight async validation or submission without firing <see cref="OnCancel"/>.</summary>
    public void CancelPendingOperation()
    {
        _opVersion++;
        var cts = _activeCts;
        _activeCts = null;
        if (cts is not null)
        {
            try { cts.Cancel(); }
            finally { cts.Dispose(); }
        }
        var cur = _state.Peek();
        if (cur is WizardState.Validating or WizardState.Submitting)
        {
            _state.Value = WizardState.Idle;
            _announcement.Value = "Operation cancelled.";
        }
    }

    /// <summary>Advances to the next unlocked step after running sync and async validation (or submits on the last step).</summary>
    public Task<bool> NextAsync()
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        if (steps.Count == 0) return Task.FromResult(false);
        int idx = ClampIndex(_lastActiveIndex, steps.Count);
        if (idx >= steps.Count - 1)
        {
            return FinishAsync();
        }
        return ValidateAndMoveAsync(idx, findNext: true, explicitTarget: -1);
    }

    /// <summary>Moves back to the previous unlocked step and cancels any in-flight validation.</summary>
    public bool Back()
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        if (steps.Count == 0) return false;
        CancelPendingOperation();
        int idx = ClampIndex(_lastActiveIndex, steps.Count);
        int target = FindPreviousUnlocked(steps, idx);
        if (target < 0) return false;
        MoveToIndex(steps, idx, target, clearCurrentError: true);
        return true;
    }

    /// <summary>Skips the current step if <see cref="WizardStep.CanSkip"/> is true and advances to the next unlocked step.</summary>
    public bool Skip()
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        if (steps.Count == 0) return false;
        int idx = ClampIndex(_lastActiveIndex, steps.Count);
        var current = steps[idx];
        if (!current.CanSkip) return false;

        CancelPendingOperation();
        SetStepStatus(current.Id, StepStatus.Skipped);
        _errorMessage.Value = null;
        _state.Value = WizardState.Idle;
        OnStepSkipped?.Invoke(idx);

        int next = FindNextUnlocked(steps, idx);
        if (next >= 0)
        {
            MoveToIndex(steps, idx, next, clearCurrentError: false);
            return true;
        }
        _announcement.Value = current.Title + " skipped.";
        return true;
    }

    /// <summary>Navigates to <paramref name="targetIndex"/> if unlocked and allowed by <see cref="Linear"/>.</summary>
    public Task<bool> GoToAsync(int targetIndex)
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        if ((uint)targetIndex >= (uint)steps.Count) return Task.FromResult(false);
        int idx = ClampIndex(_lastActiveIndex, steps.Count);
        if (targetIndex == idx) return Task.FromResult(true);
        if (!CanNavigateTo(steps, idx, targetIndex)) return Task.FromResult(false);

        if (targetIndex < idx)
        {
            CancelPendingOperation();
            MoveToIndex(steps, idx, targetIndex, clearCurrentError: true);
            return Task.FromResult(true);
        }

        return ValidateAndMoveAsync(idx, findNext: false, explicitTarget: targetIndex);
    }

    /// <summary>Validates the current step and executes <see cref="OnFinishAsync"/> (or <see cref="OnFinish"/>).</summary>
    public async Task<bool> FinishAsync()
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        if (steps.Count == 0) return false;
        int idx = ClampIndex(_lastActiveIndex, steps.Count);
        var current = steps[idx];

        CancelPendingOperation();
        long version = ++_opVersion;
        var cts = new CancellationTokenSource();
        _activeCts = cts;

        try
        {
            var (cancelled, err) = await RunStepValidationAsync(current, cts.Token, version).ConfigureAwait(true);
            if (cancelled || !IsCurrentOperation(version)) return false;

            if (!string.IsNullOrEmpty(err))
            {
                FailStep(current, err);
                return false;
            }

            SetStepStatus(current.Id, StepStatus.Completed);
            _errorMessage.Value = null;

            if (OnFinishAsync is { } submitAsync)
            {
                _state.Value = WizardState.Submitting;
                _announcement.Value = SubmittingLabel;
                WizardSubmitResult result;
                try
                {
                    result = await submitAsync(cts.Token).ConfigureAwait(true);
                }
                catch (OperationCanceledException)
                {
                    if (IsCurrentOperation(version))
                    {
                        _state.Value = WizardState.Idle;
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    if (IsCurrentOperation(version))
                    {
                        FailStep(current, ex.Message);
                    }
                    return false;
                }

                if (!IsCurrentOperation(version)) return false;

                if (!result.Success)
                {
                    FailStep(current, string.IsNullOrEmpty(result.ErrorMessage) ? "Submission failed." : result.ErrorMessage);
                    return false;
                }
            }

            _state.Value = WizardState.Completed;
            _announcement.Value = "Wizard completed.";
            OnFinish?.Invoke();
            return true;
        }
        finally
        {
            if (_opVersion == version && ReferenceEquals(_activeCts, cts))
            {
                _activeCts = null;
            }
            cts.Dispose();
        }
    }

    /// <summary>Cancels any in-flight operation and invokes <see cref="OnCancel"/>.</summary>
    public void Cancel()
    {
        CancelPendingOperation();
        OnCancel?.Invoke();
    }

    protected override void OnUnmount()
    {
        _opVersion++;
        var cts = _activeCts;
        _activeCts = null;
        if (cts is not null)
        {
            try { cts.Cancel(); }
            finally { cts.Dispose(); }
        }
    }

    protected override Node Build()
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        int clampedDefault = ClampIndex(DefaultActiveIndex, steps.Count);
        int activeIndex = ClampIndex(_activeIndex.Sync(ActiveIndex.HasValue, ActiveIndex ?? clampedDefault, clampedDefault, ActiveIndexChanged), steps.Count);
        _lastActiveIndex = activeIndex;
        var state = _state.Value;
        string? error = _errorMessage.Value;
        var statuses = _statuses.Value;
        bool busy = state is WizardState.Validating or WizardState.Submitting;

        UseEffect(() =>
        {
            if (!_readyNotified)
            {
                _readyNotified = true;
                OnReady?.Invoke(this);
            }
            if (!_enteredInitial && steps.Count > 0)
            {
                _enteredInitial = true;
                steps[activeIndex].OnEnter?.Invoke();
            }
            return null;
        });

        var stepItems = new StepItem[steps.Count];
        for (int i = 0; i < steps.Count; i++)
        {
            var s = steps[i];
            StepStatus resolved = ResolveStepStatus(s, i, activeIndex, state, statuses);
            bool clickable = AllowStepClick && !busy && CanNavigateTo(steps, activeIndex, i);
            stepItems[i] = new StepItem(s.Title, s.Description, resolved)
            {
                Icon = s.Icon,
                IsDisabled = s.IsLocked || (i != activeIndex && !clickable && AllowStepClick),
            };
        }

        var stepper = new Stepper
        {
            Steps = stepItems,
            ActiveIndex = activeIndex,
            Vertical = Vertical,
            OnStepClick = AllowStepClick
                ? target =>
                {
                    if (!busy && CanNavigateTo(steps, activeIndex, target))
                    {
                        _ = GoToAsync(target);
                    }
                }
                : null,
        };

        var rootChildren = new NodeList();
        if (Header is not null)
        {
            var headerWrap = new Div { Class = "border-b border-border-subtle pb-4", Children = [Header] };
            headerWrap.Attributes["data-slot"] = "arc-wizard-header";
            rootChildren.Add(headerWrap);
        }

        Node bodyNode;
        if (state == WizardState.Completed && CompletedContent is not null)
        {
            var doneWrap = new Div { Class = "py-4", Children = [CompletedContent] };
            doneWrap.Attributes["data-slot"] = "arc-wizard-completed";
            bodyNode = doneWrap;
        }
        else if (steps.Count > 0)
        {
            var currentStep = steps[activeIndex];
            var panelChildren = new NodeList { currentStep.Content() };

            if (!string.IsNullOrEmpty(error))
            {
                var alert = new Div
                {
                    Role = Role.Alert,
                    Class = "mt-4 flex items-start gap-2 rounded-control border border-danger/40 bg-danger-subtle px-3.5 py-2.5 text-sm text-danger",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.CircleAlert, "mt-0.5 size-4 shrink-0 pointer-events-none"),
                        new UIText(error) { Class = "min-w-0 flex-1 leading-snug" },
                    ],
                };
                alert.Attributes["data-slot"] = "arc-wizard-error";
                panelChildren.Add(alert);
            }

            if (busy)
            {
                string statusText = state == WizardState.Submitting ? SubmittingLabel : ValidatingLabel;
                var statusRow = new Div
                {
                    Role = Role.Status,
                    Class = "mt-4 inline-flex items-center gap-2 text-xs font-medium text-secondary",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.LoaderCircle, "size-3.5 animate-spin pointer-events-none"),
                        new UIText(statusText),
                    ],
                };
                statusRow.Attributes["data-slot"] = "arc-wizard-busy";
                statusRow.Attributes["aria-live"] = "polite";
                panelChildren.Add(statusRow);
            }

            var panel = new Div
            {
                Key = "wizard-step-" + currentStep.Id,
                Class = "min-w-0 flex-1",
                Children = panelChildren,
            };
            panel.Attributes["data-slot"] = "arc-wizard-panel";
            panel.Attributes["data-step-id"] = currentStep.Id;
            panel.Attributes["data-step-index"] = activeIndex.ToString(CultureInfo.InvariantCulture);
            if (busy) panel.Attributes["aria-busy"] = "true";
            bodyNode = panel;
        }
        else
        {
            bodyNode = new Div { Class = "py-6 text-center text-sm text-muted", Children = [new UIText("No steps configured.")] };
        }

        var layout = Vertical
            ? new Div
            {
                Class = "flex flex-col gap-6 md:flex-row md:items-start",
                Children =
                [
                    new Div { Class = "shrink-0 md:w-60", Children = [stepper] },
                    bodyNode,
                ],
            }
            : new Div
            {
                Class = "flex flex-col gap-6",
                Children = [stepper, bodyNode],
            };
        layout.Attributes["data-slot"] = "arc-wizard-body";
        rootChildren.Add(layout);

        if (state != WizardState.Completed && steps.Count > 0)
        {
            var currentStep = steps[activeIndex];
            bool isLast = FindNextUnlocked(steps, activeIndex) < 0;
            bool canGoBack = FindPreviousUnlocked(steps, activeIndex) >= 0;

            var leftActions = new Div { Class = "flex flex-wrap items-center gap-2" };
            if (FooterExtra is not null)
            {
                leftActions.Children.Add(FooterExtra);
            }
            if (ShowCancelButton)
            {
                var cancelBtn = BuildActionButton(
                    busy ? CancelOperationLabel : CancelLabel,
                    ButtonVariant.Ghost,
                    disabled: false,
                    slot: "arc-wizard-cancel",
                    onClick: _ =>
                    {
                        if (busy) CancelPendingOperation();
                        else Cancel();
                    });
                leftActions.Children.Add(cancelBtn);
            }

            var rightActions = new Div { Class = "flex flex-wrap items-center gap-2" };
            var backBtn = BuildActionButton(
                BackLabel,
                ButtonVariant.Secondary,
                disabled: !canGoBack || busy,
                slot: "arc-wizard-back",
                onClick: _ => Back());
            rightActions.Children.Add(backBtn);

            if (ShowSkipButton && currentStep.CanSkip)
            {
                var skipBtn = BuildActionButton(
                    SkipLabel,
                    ButtonVariant.Ghost,
                    disabled: busy,
                    slot: "arc-wizard-skip",
                    onClick: _ => Skip());
                rightActions.Children.Add(skipBtn);
            }

            string primaryText = busy
                ? (state == WizardState.Submitting ? SubmittingLabel : ValidatingLabel)
                : isLast ? FinishLabel : NextLabel;
            var primaryBtn = BuildActionButton(
                primaryText,
                ButtonVariant.Primary,
                disabled: busy,
                slot: isLast ? "arc-wizard-finish" : "arc-wizard-next",
                onClick: e =>
                {
                    if (isLast) { _ = FinishAsync(); }
                    else { _ = NextAsync(); }
                });
            if (busy) primaryBtn.Attributes["aria-busy"] = "true";
            rightActions.Children.Add(primaryBtn);

            var footer = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-3 border-t border-border-subtle pt-4",
                Children = [leftActions, rightActions],
            };
            footer.Attributes["data-slot"] = "arc-wizard-footer";
            rootChildren.Add(footer);
        }

        string announce = _announcement.Value;
        if (announce.Length > 0)
        {
            var live = new Span(announce) { Class = "sr-only" };
            live.Attributes["role"] = "status";
            live.Attributes["aria-live"] = "polite";
            live.Attributes["data-slot"] = "arc-wizard-live";
            rootChildren.Add(live);
        }

        var root = ArcParts.Style(
            new Div { Role = Role.Region, Children = rootChildren },
            "arc-wizard",
            "flex w-full flex-col gap-5 rounded-surface border border-border bg-surface p-5 text-foreground",
            Class,
            Rest);
        root.Attributes["aria-label"] = AriaLabel;
        root.Attributes["data-state"] = state.ToString().ToLowerInvariant();
        root.Attributes["data-orientation"] = Vertical ? "vertical" : "horizontal";
        if (busy) root.Attributes["aria-busy"] = "true";
        return root;
    }

    private async Task<bool> ValidateAndMoveAsync(int fromIndex, bool findNext, int explicitTarget)
    {
        var steps = Steps ?? Array.Empty<WizardStep>();
        var current = steps[fromIndex];
        CancelPendingOperation();
        long version = ++_opVersion;
        var cts = new CancellationTokenSource();
        _activeCts = cts;

        try
        {
            var (cancelled, err) = await RunStepValidationAsync(current, cts.Token, version).ConfigureAwait(true);
            if (cancelled || !IsCurrentOperation(version)) return false;

            if (!string.IsNullOrEmpty(err))
            {
                FailStep(current, err);
                return false;
            }

            SetStepStatus(current.Id, StepStatus.Completed);
            _errorMessage.Value = null;
            _state.Value = WizardState.Idle;

            int target = findNext ? FindNextUnlocked(steps, fromIndex) : explicitTarget;
            if (target < 0 || target >= steps.Count) return false;
            MoveToIndex(steps, fromIndex, target, clearCurrentError: false);
            return true;
        }
        finally
        {
            if (_opVersion == version && ReferenceEquals(_activeCts, cts))
            {
                _activeCts = null;
            }
            cts.Dispose();
        }
    }

    private async Task<(bool Cancelled, string? Error)> RunStepValidationAsync(WizardStep step, CancellationToken ct, long version)
    {
        if (step.Validate is { } syncValidator)
        {
            string? syncError = syncValidator();
            if (!string.IsNullOrEmpty(syncError)) return (false, syncError);
        }

        if (step.ValidateAsync is { } asyncValidator)
        {
            _state.Value = WizardState.Validating;
            _errorMessage.Value = null;
            _announcement.Value = ValidatingLabel;
            try
            {
                string? asyncError = await asyncValidator(ct).ConfigureAwait(true);
                return (ct.IsCancellationRequested, string.IsNullOrEmpty(asyncError) ? null : asyncError);
            }
            catch (OperationCanceledException)
            {
                if (IsCurrentOperation(version))
                {
                    _state.Value = WizardState.Idle;
                }
                return (true, null);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        return (false, null);
    }

    private bool IsCurrentOperation(long version)
        => IsMounted && _opVersion == version;

    private void FailStep(WizardStep step, string message)
    {
        SetStepStatus(step.Id, StepStatus.Error);
        _errorMessage.Value = message;
        _state.Value = WizardState.Error;
        _announcement.Value = message;
    }

    private void MoveToIndex(IReadOnlyList<WizardStep> steps, int fromIndex, int toIndex, bool clearCurrentError)
    {
        steps[fromIndex].OnLeave?.Invoke();
        if (clearCurrentError)
        {
            _errorMessage.Value = null;
            if (_state.Peek() == WizardState.Error) _state.Value = WizardState.Idle;
        }

        var visited = new HashSet<string>(_visited.Peek(), StringComparer.Ordinal)
        {
            steps[fromIndex].Id,
            steps[toIndex].Id,
        };
        _visited.Value = visited;

        _lastActiveIndex = toIndex;
        _activeIndex.Set(toIndex);
        steps[toIndex].OnEnter?.Invoke();
        _announcement.Value = $"Step {toIndex + 1} of {steps.Count}: {steps[toIndex].Title}";
        OnStepChanged?.Invoke(fromIndex, toIndex);
    }

    private void SetStepStatus(string stepId, StepStatus status)
    {
        var copy = new Dictionary<string, StepStatus>(_statuses.Peek(), StringComparer.Ordinal)
        {
            [stepId] = status,
        };
        _statuses.Value = copy;
    }

    private bool CanNavigateTo(IReadOnlyList<WizardStep> steps, int currentIndex, int targetIndex)
    {
        if ((uint)targetIndex >= (uint)steps.Count) return false;
        if (steps[targetIndex].IsLocked) return false;
        if (!Linear || targetIndex <= currentIndex) return true;

        var statuses = _statuses.Peek();
        var visited = _visited.Peek();
        if (visited.Contains(steps[targetIndex].Id)) return true;
        for (int i = currentIndex; i < targetIndex; i++)
        {
            if (steps[i].IsLocked) continue;
            if (statuses.TryGetValue(steps[i].Id, out var st) && (st == StepStatus.Completed || st == StepStatus.Skipped))
            {
                continue;
            }
            return false;
        }
        return true;
    }

    private static StepStatus ResolveStepStatus(
        WizardStep step,
        int index,
        int activeIndex,
        WizardState state,
        Dictionary<string, StepStatus> statuses)
    {
        if (state == WizardState.Completed)
        {
            if (statuses.TryGetValue(step.Id, out var done) && done == StepStatus.Skipped) return StepStatus.Skipped;
            return StepStatus.Completed;
        }
        if (index == activeIndex)
        {
            if (state == WizardState.Error) return StepStatus.Error;
            if (step.HasWarning) return StepStatus.Warning;
            return StepStatus.Active;
        }
        if (statuses.TryGetValue(step.Id, out var recorded))
        {
            return recorded;
        }
        if (step.HasWarning) return StepStatus.Warning;
        return index < activeIndex ? StepStatus.Completed : StepStatus.Pending;
    }

    private static int FindNextUnlocked(IReadOnlyList<WizardStep> steps, int fromIndex)
    {
        for (int i = fromIndex + 1; i < steps.Count; i++)
        {
            if (!steps[i].IsLocked) return i;
        }
        return -1;
    }

    private static int FindPreviousUnlocked(IReadOnlyList<WizardStep> steps, int fromIndex)
    {
        for (int i = fromIndex - 1; i >= 0; i--)
        {
            if (!steps[i].IsLocked) return i;
        }
        return -1;
    }

    private static int ClampIndex(int index, int count)
        => count <= 0 ? 0 : Math.Clamp(index, 0, count - 1);

    private static UIButton BuildActionButton(
        string label,
        ButtonVariant variant,
        bool disabled,
        string slot,
        Action<PointerEvent> onClick)
    {
        string cls = variant switch
        {
            ButtonVariant.Primary =>
                "inline-flex h-[var(--arc-control-md)] items-center justify-center rounded-control bg-foreground px-4 text-sm font-medium text-background " +
                "transition-opacity hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer",
            ButtonVariant.Secondary =>
                "inline-flex h-[var(--arc-control-md)] items-center justify-center rounded-control border border-border bg-surface px-4 text-sm font-medium text-foreground " +
                "transition-colors hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer",
            _ =>
                "inline-flex h-[var(--arc-control-md)] items-center justify-center rounded-control px-3 text-sm font-medium text-secondary " +
                "transition-colors hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer",
        };
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = cls,
            OnClick = onClick,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
