using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class SpeculativeDecodingDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "SpeculativeDecoding",
            new SpecialDemoItem(
                "SpeculativeDecoding",
                "Animated speculative decoding explainer: fast draft proposals under shimmer, single-pass parallel target verification sweep, accepted vs. struck-through rejected tokens with target replacements & bonus cells, critically damped answer flights, target-only comparison race, and rolling speedup metrics.",
                static () => new SpeculativeDecodingDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="SpeculativeDecoding"/> recreating all 7 official demos:
/// Simulated run, Recorded run, Own answer, Bound controls, Narrow card, Reduced motion, and Status states.
/// </summary>
public sealed partial class SpeculativeDecodingDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Simulated run", "The built-in 22-token maintenance notice, drafted four tokens at a time with seed 25 (6 target passes, 16 of 24 drafts accepted, 2.6× speedup)."),
        ("Recorded run", "Six recorded rounds of a JavaScript code completion replace the simulation; the draft length slider hides automatically and completion stats log below."),
        ("Own answer", "A custom 19-token support reply (\"Refund reply\") with Lark 1B and Orca 70B labels, draft length 5, and the target-only comparison race enabled from the start."),
        ("Bound controls", "External page controls drive DraftLength and IsComparing two-way while logging planned statistics, property changes, and run completions."),
        ("Narrow card", "Below 560 px (shown at 380 px) the lane labels collapse into an inline legend, the status reserves two wrapped lines, output labels sit above their text, and controls stack."),
        ("Reduced motion", "Under reduced motion the card waits in the ready state for Play; tokens appear in place without flight springs and the target sweep steps one cell at a time."),
        ("Status states", "Switch between Loading (dimmed lanes + shimmering status spinner), Error (danger alert + Retry button that reloads in 1.5 s), and Ready."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"speculative-decoding-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new SpeculativeDecodingRecordedRunView { Key = "sd-tab-recorded" },
            2 => new SpeculativeDecodingOwnAnswerView { Key = "sd-tab-own-answer" },
            3 => new SpeculativeDecodingBoundControlsView { Key = "sd-tab-bound-controls" },
            4 => new SpeculativeDecodingNarrowCardView { Key = "sd-tab-narrow" },
            5 => new SpeculativeDecodingReducedMotionView { Key = "sd-tab-reduced" },
            6 => new SpeculativeDecodingStatusStatesView { Key = "sd-tab-status" },
            _ => new SpeculativeDecodingSimulatedRunView { Key = "sd-tab-simulated" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[600px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>SimulatedRun.axaml</c>: built-in 22-token maintenance notice at MaxWidth 720.</summary>
internal sealed partial class SpeculativeDecodingSimulatedRunView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width:720px;",
        Children = [new SpeculativeDecoding()],
    };
}

/// <summary>Official <c>RecordedRun.axaml</c> / <c>.cs</c>: replayed code completion rounds + completion readout.</summary>
internal sealed partial class SpeculativeDecodingRecordedRunView : Component
{
    private static readonly IReadOnlyList<DecodeRound> s_rounds = SpeculativeDecodingSamples.CodeCompletion;
    private readonly State<string> _log = new("Waiting for the run to finish.");

    private void OnRunCompleted(DecodeStats stats)
    {
        _log.Value = string.Format(
            CultureInfo.InvariantCulture,
            "Completed: {0} tokens in {1} passes, {2} of {3} drafts accepted, {4:0.0}× the target alone.",
            stats.Tokens,
            stats.Passes,
            stats.Accepted,
            stats.Drafted,
            stats.Speedup);
    }

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col gap-3",
        Style = "max-width:720px;",
        Children =
        [
            new SpeculativeDecoding
            {
                Title = "Code completion, recorded",
                Rounds = s_rounds,
                OnRunCompleted = OnRunCompleted,
            },
            new UIText(_log.Value)
            {
                Class = "text-muted",
                Style = "font-size:13px;line-height:19px;",
            },
        ],
    };
}

/// <summary>Official <c>OwnAnswer.axaml</c>: Refund reply with Lark 1B / Orca 70B, K=5, comparing from the start.</summary>
internal sealed partial class SpeculativeDecodingOwnAnswerView : Component
{
    private static readonly IReadOnlyList<DecodeToken> s_refundTokens =
    [
        new("Your", 0.97),
        new(" refund", 0.7, " order"),
        new(" of", 0.95),
        new(" $", 0.9),
        new("48", 0.1, "40"),
        new(".", 0.95),
        new("20", 0.2, "00"),
        new(" was", 0.95),
        new(" approved", 0.8, " sent"),
        new(" and", 0.9),
        new(" should", 0.75, " will"),
        new(" reach", 0.8, " show"),
        new(" your", 0.95),
        new(" card", 0.6, " account"),
        new(" within", 0.85, " in"),
        new(" 5", 0.3, " 3"),
        new(" business", 0.9),
        new(" days", 0.97),
        new(".", 0.99),
    ];

    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width:720px;",
        Children =
        [
            new SpeculativeDecoding
            {
                Title = "Refund reply",
                DraftLength = 5,
                IsComparing = true,
                DraftLabel = "Lark 1B",
                DraftDetail = "1B, fast",
                TargetLabel = "Orca 70B",
                TargetDetail = "70B",
                Tokens = s_refundTokens,
            },
        ],
    };
}

/// <summary>Official <c>BoundControls.axaml</c> / <c>.cs</c>: external buttons + live 4-line event log.</summary>
internal sealed partial class SpeculativeDecodingBoundControlsView : Component
{
    private readonly List<string> _lines = new();
    private readonly State<int> _draftLength = new(4);
    private readonly State<bool> _isComparing = new(false);
    private readonly State<string> _log = new(string.Empty);
    private SpeculativeDecoding? _card;
    private bool _initialLogged;

    private void OnReady(SpeculativeDecoding card)
    {
        _card = card;
        if (!_initialLogged)
        {
            _initialLogged = true;
            Write($"Planned: {Describe(card.PlannedStats)}");
        }
    }

    private void SetDraft(int length)
    {
        _draftLength.Value = length;
        _card?.SetDraftLength(length, playFromStart: true);
    }

    private void ToggleCompare()
    {
        bool next = !_isComparing.Peek();
        _isComparing.Value = next;
        _card?.SetComparing(next);
    }

    private void OnDraftLengthChanged(int length)
    {
        if (_draftLength.Peek() != length)
        {
            _draftLength.Value = length;
        }
        Write($"Draft length {length}, planned: {Describe(_card?.PlannedStats)}");
    }

    private void OnComparingChanged(bool comparing)
    {
        if (_isComparing.Peek() != comparing)
        {
            _isComparing.Value = comparing;
        }
        Write(comparing ? "Racing the target alone" : "Race hidden");
    }

    private void OnRunCompleted(DecodeStats stats) => Write($"Completed: {Describe(stats)}");

    private static string Describe(DecodeStats? stats) => stats is null
        ? "nothing to play"
        : string.Format(
            CultureInfo.InvariantCulture,
            "{0} passes, {1:0}% accepted, {2:0.0}× faster",
            stats.Passes,
            stats.Acceptance * 100.0,
            stats.Speedup);

    private void Write(string line)
    {
        _lines.Insert(0, line);
        if (_lines.Count > 4)
        {
            _lines.RemoveAt(_lines.Count - 1);
        }
        _log.Value = string.Join(Environment.NewLine, _lines);
    }

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col gap-3",
        Style = "max-width:720px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-wrap items-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SetDraft(2),
                        Children = [new UIText("Draft 2")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SetDraft(4),
                        Children = [new UIText("Draft 4")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SetDraft(8),
                        Children = [new UIText("Draft 8")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => ToggleCompare(),
                        Children = [new UIText("Toggle the race")],
                    },
                ],
            },
            new SpeculativeDecoding
            {
                DraftLength = _draftLength.Value,
                IsComparing = _isComparing.Value,
                OnReady = OnReady,
                OnDraftLengthChanged = OnDraftLengthChanged,
                OnComparingChanged = OnComparingChanged,
                OnRunCompleted = OnRunCompleted,
            },
            new UIText(_log.Value)
            {
                Class = "text-muted whitespace-pre-wrap",
                Style = "font-size:13px;line-height:19px;",
            },
        ],
    };
}

/// <summary>Official <c>NarrowCard.axaml</c>: 380 px narrow card demonstrating legend &amp; stacked controls.</summary>
internal sealed partial class SpeculativeDecodingNarrowCardView : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto",
        Style = "width:380px;",
        Children =
        [
            new SpeculativeDecoding
            {
                CardWidthHint = 380f,
            },
        ],
    };
}

/// <summary>Official <c>ReducedMotion.axaml</c>: waits for Play; tokens appear in place and sweep steps per cell.</summary>
internal sealed partial class SpeculativeDecodingReducedMotionView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full",
        Style = "max-width:720px;",
        Children =
        [
            new SpeculativeDecoding
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
            },
        ],
    };
}

/// <summary>Official <c>StatusStates.axaml</c> / <c>.cs</c>: Loading, Error with Retry (1.5 s reload), and Ready.</summary>
internal sealed partial class SpeculativeDecodingStatusStatesView : Component
{
    private readonly State<SpeculativeDecodingStatus> _status = new(SpeculativeDecodingStatus.Loading);
    private IDisposable? _reloadTimer;

    protected override void OnUnmount()
    {
        _reloadTimer?.Dispose();
        _reloadTimer = null;
    }

    private void SetStatus(SpeculativeDecodingStatus status)
    {
        _reloadTimer?.Dispose();
        _reloadTimer = null;
        _status.Value = status;
    }

    private void OnRetryRequested()
    {
        _reloadTimer?.Dispose();
        _reloadTimer = null;
        _status.Value = SpeculativeDecodingStatus.Loading;
        if (Root?.Clock is { } clock)
        {
            _reloadTimer = clock.Schedule(TimeSpan.FromSeconds(1.5), () =>
            {
                _reloadTimer = null;
                if (IsMounted)
                {
                    _status.Value = SpeculativeDecodingStatus.Ready;
                }
            });
        }
    }

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col gap-3",
        Style = "max-width:720px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-wrap items-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SetStatus(SpeculativeDecodingStatus.Loading),
                        Children = [new UIText("Loading")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SetStatus(SpeculativeDecodingStatus.Error),
                        Children = [new UIText("Error")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SetStatus(SpeculativeDecodingStatus.Ready),
                        Children = [new UIText("Ready")],
                    },
                ],
            },
            new SpeculativeDecoding
            {
                Status = _status.Value,
                ErrorText = "The trace from the inference server could not be read",
                OnRetryRequested = OnRetryRequested,
            },
        ],
    };
}
