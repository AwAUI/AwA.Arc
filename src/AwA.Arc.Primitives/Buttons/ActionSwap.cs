using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.Threading;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Visual tone of an <see cref="ActionSwapItem"/> face.</summary>
public enum ActionSwapTone
{
    /// <summary>Foreground fill with background text (default primary pill).</summary>
    Neutral,

    /// <summary>Accent fill with accent-foreground text.</summary>
    Accent,

    /// <summary>Success-tinted surface with success ink and optional stroke-draw check.</summary>
    Success,

    /// <summary>Warning-tinted surface with warning ink.</summary>
    Warning,

    /// <summary>Quiet bordered surface, typically for the already-active side of a toggle.</summary>
    Quiet,
}

/// <summary>Current execution phase of an <see cref="ActionSwap"/>.</summary>
public enum ActionSwapPhase
{
    Idle,
    Working,
    Failed,
}

/// <summary>Descriptor for one state face inside an <see cref="ActionSwap"/> cycle.</summary>
public sealed record ActionSwapItem(
    string Id,
    string Label,
    SvgDocument? Icon = null,
    ActionSwapTone Tone = ActionSwapTone.Neutral,
    string? PendingLabel = null,
    int HoldForMs = 0);

/// <summary>
/// Arc multi-state morphing action button (e.g. Follow ↔ Following, Send → Sending → Sent):
/// cycles through ordered <see cref="States"/> on press with P5 <see cref="ArcSpringWidth"/>, P4 <see cref="TextMorph"/>,
/// P2 <see cref="ArcBlurSwap"/> icon transitions, P15 <see cref="ArcStrokeDraw"/> check, 450ms minimum async working
/// phase (folding into a circular spinner when no <see cref="ActionSwapItem.PendingLabel"/> is set), auto-advancing
/// <see cref="ActionSwapItem.HoldForMs"/>, and 1.8s failure feedback.
/// </summary>
public sealed partial class ActionSwap : Component
{
    private const int MinWorkingMs = 450;
    private const int FailureHoldMs = 1800;
    private const string CheckPathData = "M4 12l5 5L20 6";

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private State<ActionSwapPhase> _phase => field ??= new(ActionSwapPhase.Idle);
    private State<string?> _pendingTargetId => field ??= new((string?)null);

    private IDisposable? _holdTimer;
    private IDisposable? _phaseTimer;
    private int _generation;
    private bool _unmounted;

    public IReadOnlyList<ActionSwapItem> States { get; set; } = Array.Empty<ActionSwapItem>();
    public string? Value { get; set; }
    public string? DefaultValue { get; set; }
    public Action<string, ActionSwapItem>? ValueChanged { get; set; }
    public Func<ActionSwapItem, ActionSwapItem, Task?>? OnActionAsync { get; set; }
    public string FailureLabel { get; set; } = "Try again";
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _unmounted = true;
        _generation++;
        _holdTimer?.Dispose();
        _holdTimer = null;
        _phaseTimer?.Dispose();
        _phaseTimer = null;
    }

    protected override Node Build()
    {
        _unmounted = false;
        var states = States ?? Array.Empty<ActionSwapItem>();
        var tokens = ArcThemeManager.Tokens;

        string fallbackId = !string.IsNullOrEmpty(DefaultValue)
            ? DefaultValue
            : (states.Count > 0 ? states[0].Id : "");

        string currentId = _value.Sync(Value is not null, Value ?? "", fallbackId, null);
        int currentIndex = FindStateIndex(states, currentId);
        ActionSwapItem? currentItem = currentIndex >= 0 ? states[currentIndex] : (states.Count > 0 ? states[0] : null);

        var phase = _phase.Value;
        string? pendingId = _pendingTargetId.Value;
        ActionSwapItem? pendingItem = pendingId is not null ? FindState(states, pendingId) : null;

        bool isWorking = phase == ActionSwapPhase.Working;
        bool isFailed = phase == ActionSwapPhase.Failed;
        bool isFolded = isWorking && string.IsNullOrEmpty(pendingItem?.PendingLabel);

        // Schedule auto-advance HoldForMs when resting on a hold state
        UseEffect(() =>
        {
            _holdTimer?.Dispose();
            _holdTimer = null;

            if (phase != ActionSwapPhase.Idle || currentItem is null || currentItem.HoldForMs <= 0 || states.Count < 2)
            {
                return null;
            }

            if (Root?.Clock is { } clock)
            {
                int gen = _generation;
                int nextIdx = (Math.Max(0, currentIndex) + 1) % states.Count;
                var nextState = states[nextIdx];
                _holdTimer = clock.Schedule(TimeSpan.FromMilliseconds(currentItem.HoldForMs), () =>
                {
                    _holdTimer = null;
                    if (!_unmounted && gen == _generation && _phase.Peek() == ActionSwapPhase.Idle)
                    {
                        CommitState(nextState);
                    }
                });
            }

            return () =>
            {
                _holdTimer?.Dispose();
                _holdTimer = null;
            };
        }, currentItem?.Id, currentItem?.HoldForMs ?? 0, phase, states.Count);

        ActionSwapTone activeTone = isFailed
            ? ActionSwapTone.Neutral
            : (currentItem?.Tone ?? ActionSwapTone.Neutral);

        string toneClass = isFailed
            ? "bg-danger-subtle text-danger border-danger/35 hover:opacity-100 animate-arc-limit-shake"
            : activeTone switch
            {
                ActionSwapTone.Accent => "bg-accent text-accent-foreground border-accent hover:opacity-[0.91] active:opacity-[0.84]",
                ActionSwapTone.Success => "bg-success-subtle text-success border-success/30 hover:opacity-100",
                ActionSwapTone.Warning => "bg-warning-subtle text-warning border-warning/30 hover:opacity-100",
                ActionSwapTone.Quiet => "bg-surface text-foreground border-border hover:bg-surface-muted hover:border-border-strong",
                _ => "bg-foreground text-background border-foreground hover:opacity-[0.91] active:opacity-[0.84]",
            };

        float glyphPx = Size switch
        {
            ControlSize.Small => 14f,
            ControlSize.Large => 18f,
            _ => 16f,
        };

        string glyphBox = Size switch
        {
            ControlSize.Small => "size-3.5 shrink-0",
            ControlSize.Large => "size-[18px] shrink-0",
            _ => "size-4 shrink-0",
        };

        string displayLabel = isFailed
            ? FailureLabel
            : isWorking
                ? (pendingItem?.PendingLabel ?? "")
                : (currentItem?.Label ?? "");

        Node? glyphNode = null;
        string glyphKey = "none";
        if (isWorking)
        {
            glyphKey = "working";
            glyphNode = ArcParts.Glyph(ArcIcons.LoaderCircle, glyphBox + " pointer-events-none animate-arc-spin");
        }
        else if (isFailed)
        {
            glyphKey = "failed";
            glyphNode = ArcParts.Glyph(ArcIcons.CircleAlert, glyphBox + " pointer-events-none");
        }
        else if (currentItem is not null)
        {
            if (currentItem.Tone == ActionSwapTone.Success && (currentItem.Icon is null || ReferenceEquals(currentItem.Icon, ArcIcons.Check)))
            {
                glyphKey = "success-" + currentItem.Id;
                glyphNode = new ArcStrokeDraw
                {
                    Key = glyphKey,
                    PathData = CheckPathData,
                    Size = glyphPx,
                    StrokeWidth = 2.0f,
                    StrokeColor = tokens.Success,
                    Spring = ArcSpring.Snappy,
                };
            }
            else if (currentItem.Icon is not null)
            {
                glyphKey = "icon-" + currentItem.Id;
                glyphNode = ArcParts.Glyph(currentItem.Icon, glyphBox + " pointer-events-none");
            }
        }

        var rowChildren = new NodeList();
        if (glyphNode is not null)
        {
            rowChildren.Add(new ArcBlurSwap
            {
                ContentKey = glyphKey,
                Mode = ArcSwapMode.Pop,
                Class = glyphBox,
                Content = glyphNode,
            });
        }

        if (!isFolded && !string.IsNullOrEmpty(displayLabel))
        {
            rowChildren.Add(new TextMorph
            {
                Text = displayLabel,
                Matching = TextMorphMatching.PrefixSuffix,
            });
        }

        string gapClass = Size switch
        {
            ControlSize.Small => "gap-1.5",
            ControlSize.Large => "gap-2.5",
            _ => "gap-2",
        };

        var row = new Span
        {
            Class = ArcParts.Cn("inline-flex items-center justify-center whitespace-nowrap", isFolded ? null : gapClass),
            Children = rowChildren,
        };

        var springContent = new ArcSpringWidth
        {
            ContentKey = $"{phase}:{currentItem?.Id}:{displayLabel}:{isFolded}",
            Spring = ArcSpring.Morph,
            Children = [row],
        };

        string? foldedSquareClass = isFolded ? Size switch
        {
            ControlSize.Small => "w-[var(--arc-control-sm)] px-0",
            ControlSize.Large => "w-[var(--arc-control-lg)] px-0",
            _ => "w-[var(--arc-control-md)] px-0",
        } : null;

        var attrs = new AttributeDictionary(Rest);
        attrs["data-action-swap"] = "true";
        attrs["data-state-id"] = currentItem?.Id ?? "";
        attrs["data-phase"] = phase.ToString().ToLowerInvariant();
        attrs["data-tone"] = isFailed ? "danger" : activeTone.ToString().ToLowerInvariant();
        if (isFolded) attrs["data-folded"] = "true";
        if (isWorking)
        {
            attrs["aria-busy"] = "true";
            attrs["aria-disabled"] = "true";
        }
        attrs["aria-label"] ??= !string.IsNullOrEmpty(displayLabel) ? displayLabel : (currentItem?.Label ?? "Action");

        return new Button
        {
            Variant = ButtonVariant.Primary,
            Size = Size,
            IsLoading = false,
            IsPressScaleEnabled = !isWorking,
            Disabled = Disabled,
            Ref = Ref,
            Class = TailwindMerge.Cn("rounded-pill", toneClass, foldedSquareClass, isWorking ? "cursor-progress" : null, Class),
            OnClick = e => HandleClick(e, states, currentIndex, currentItem),
            Children = [springContent],
            Rest = attrs,
        };
    }

    private void HandleClick(PointerEvent e, IReadOnlyList<ActionSwapItem> states, int currentIndex, ActionSwapItem? currentItem)
    {
        if (Disabled || e.DefaultPrevented || states.Count < 2 || currentItem is null || _phase.Peek() == ActionSwapPhase.Working)
        {
            return;
        }

        _holdTimer?.Dispose();
        _holdTimer = null;
        _phaseTimer?.Dispose();
        _phaseTimer = null;

        int nextIndex = (Math.Max(0, currentIndex) + 1) % states.Count;
        ActionSwapItem nextItem = states[nextIndex];
        int gen = ++_generation;

        if (OnActionAsync is { } asyncHandler)
        {
            Task? task;
#pragma warning disable CA1031
            try
            {
                task = asyncHandler(nextItem, currentItem);
            }
            catch (Exception)
            {
                EnterFailed(gen);
                return;
            }
#pragma warning restore CA1031

            if (task is not null)
            {
                _pendingTargetId.Value = nextItem.Id;
                _phase.Value = ActionSwapPhase.Working;
                var clock = Root?.Clock;
                TimeSpan startedAt = clock?.Now ?? TimeSpan.Zero;
                IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
                _ = AwaitTransitionAsync(task, nextItem, gen, startedAt, dispatcher);
                return;
            }
        }

        _phase.Value = ActionSwapPhase.Idle;
        _pendingTargetId.Value = null;
        CommitState(nextItem);
    }

    private async Task AwaitTransitionAsync(Task task, ActionSwapItem nextItem, int generation, TimeSpan startedAt, IDispatcher? dispatcher)
    {
        bool ok;
#pragma warning disable CA1031
        try
        {
            await task.ConfigureAwait(false);
            ok = true;
        }
        catch (Exception)
        {
            ok = false;
        }
#pragma warning restore CA1031

        void Finish()
        {
            if (_unmounted || generation != _generation) return;

            var clock = Root?.Clock;
            double elapsedMs = clock is not null ? (clock.Now - startedAt).TotalMilliseconds : MinWorkingMs;
            double remainingMs = MinWorkingMs - elapsedMs;

            void Apply()
            {
                if (_unmounted || generation != _generation) return;
                _pendingTargetId.Value = null;
                if (ok)
                {
                    _phase.Value = ActionSwapPhase.Idle;
                    CommitState(nextItem);
                }
                else
                {
                    EnterFailed(generation);
                }
            }

            if (remainingMs > 16 && clock is not null)
            {
                _phaseTimer?.Dispose();
                _phaseTimer = clock.Schedule(TimeSpan.FromMilliseconds(remainingMs), () =>
                {
                    _phaseTimer = null;
                    Apply();
                });
            }
            else
            {
                Apply();
            }
        }

        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(Finish);
        }
        else
        {
            Finish();
        }
    }

    private void EnterFailed(int generation)
    {
        if (_unmounted || generation != _generation) return;
        _pendingTargetId.Value = null;
        _phase.Value = ActionSwapPhase.Failed;

        if (Root?.Clock is { } clock)
        {
            _phaseTimer?.Dispose();
            _phaseTimer = clock.Schedule(TimeSpan.FromMilliseconds(FailureHoldMs), () =>
            {
                _phaseTimer = null;
                if (!_unmounted && generation == _generation)
                {
                    _phase.Value = ActionSwapPhase.Idle;
                }
            });
        }
    }

    private void CommitState(ActionSwapItem next)
    {
        _value.Set(next.Id);
        ValueChanged?.Invoke(next.Id, next);
    }

    private static int FindStateIndex(IReadOnlyList<ActionSwapItem> states, string id)
    {
        for (int i = 0; i < states.Count; i++)
        {
            if (string.Equals(states[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static ActionSwapItem? FindState(IReadOnlyList<ActionSwapItem> states, string id)
    {
        int idx = FindStateIndex(states, id);
        return idx >= 0 ? states[idx] : null;
    }
}
