// Ported from Arc's free cta-section block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="CtaSection"/>.</summary>
public enum CtaVariant
{
    /// <summary>Centered closing card with headline, description, two actions, overlapping faces, and note.</summary>
    Centered,
    /// <summary>Two-column layout with benefit checklist on the left and a self-completing workspace setup card on the right.</summary>
    Split,
    /// <summary>Compact single-row dismissible banner with smooth spring height collapse.</summary>
    Banner,
}

/// <summary>An action button or link inside <see cref="CtaSection"/>.</summary>
public sealed record CtaAction(string Label, string? Href = null, string? ConfirmedLabel = null);

/// <summary>Event payload raised when a <see cref="CtaSection"/> action is activated.</summary>
public sealed record CtaActionEventArgs(CtaAction Action, bool IsPrimary, bool IsConfirmed);

/// <summary>
/// Faithful call-to-action block matching official <c>uiarc.dev/components/blocks/cta-section</c>:
/// <see cref="CtaVariant.Centered"/> with overlapping portrait faces,
/// <see cref="CtaVariant.Split"/> with the self-completing <c>Northwind</c> workspace setup card
/// (<c>520 + i × 620ms</c> timeline, dashed→solid→green checkmark, progress line, staggered teammate avatars,
/// and <c>Setting up</c> ↔ <c>Ready</c> swap), and
/// <see cref="CtaVariant.Banner"/> with smooth spring height collapse dismissal (<c>Smooth 0.40s</c>).
/// </summary>
public sealed partial class CtaSection : Component
{
    private static readonly string[] DefaultPoints =
    [
        "Import from any tracker in one step",
        "Single sign-on and audit logs included",
        "Cancel anytime from settings",
    ];

    private static readonly string[] DefaultSetupSteps =
    [
        "Create workspace",
        "Import 214 issues",
        "Invite 4 teammates",
    ];

    private readonly State<bool> _primaryConfirmed = new(false);
    private readonly State<bool> _secondaryConfirmed = new(false);
    private readonly State<int> _completedSteps = new(0);
    private readonly State<bool> _isOpen = new(true);
    private readonly State<bool> _dismissing = new(false);

    // Zero-rebuild spring channels for banner collapse & progress bar
    private readonly Ref<Element> _bannerWrapRef = new();
    private readonly Ref<Element> _progressFillRef = new();
    private SiteSpringChannel _bannerHeight = new(76, 0.5, 2.0);
    private SiteSpringChannel _bannerAlpha = new(1, 0.01, 0.05);
    private SiteSpringChannel _progressVal = new(0, 0.002, 0.01);

    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private readonly List<IDisposable> _stepTimers = new(4);
    private bool _setupTimelineStarted;
    private bool _readyFired;

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public CtaVariant Variant { get; set; } = CtaVariant.Centered;
    public string? Title { get; set; }
    public string? Description { get; set; }
    public CtaAction? PrimaryAction { get; set; }
    public CtaAction? SecondaryAction { get; set; }
    public bool IsSecondaryActionVisible { get; set; } = true;
    public string? Note { get; set; } = "No credit card required";
    public bool ShowFaces { get; set; } = true;
    public IReadOnlyList<string>? Points { get; set; }
    public Node? Visual { get; set; }
    public string SetupWorkspace { get; set; } = "Northwind";
    public IReadOnlyList<string>? SetupSteps { get; set; }
    public bool IsDismissible { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<CtaActionEventArgs>? OnActionInvoked { get; set; }
    public Action? OnDismiss { get; set; }
    public Action<CtaSection>? OnReady { get; set; }

    // Legacy compatibility aliases
    public string? Heading { get; set; }
    public string? Subheading { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public bool IsOpen => _isOpen.Peek();
    public int CompletedSteps => _completedSteps.Peek();

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Restores a dismissed banner.</summary>
    public void Show()
    {
        _dismissing.Value = false;
        _isOpen.Value = true;
        _bannerAlpha.Jump(1);
        _bannerHeight.Jump(76);
    }

    /// <summary>Dismisses the banner with smooth spring height collapse (<c>Smooth 0.40s</c> + 160ms fade).</summary>
    public void Dismiss()
    {
        if (!_isOpen.Peek() || _dismissing.Peek()) return;
        if (!Animates)
        {
            _isOpen.Value = false;
            OnDismiss?.Invoke();
            return;
        }

        double currentH = _bannerWrapRef.Current is { } el && el.BoundingRect.Height > 4f
            ? el.BoundingRect.Height
            : 76.0;
        _dismissing.Value = true;
        _bannerHeight.Jump(currentH);
        _bannerAlpha.Jump(1);
        _bannerHeight.SpringTo(0, SiteMotion.Smooth, true);
        _bannerAlpha.SpringTo(0, SiteMotion.Snappy, true);
        EnsureAnimationLoop();
    }

    /// <summary>Replays the Split setup card's automatic 3-step completion timeline.</summary>
    public void ReplaySetup()
    {
        ClearStepTimers();
        _setupTimelineStarted = false;
        _completedSteps.Value = 0;
        _progressVal.Jump(0);
        StartSetupTimeline();
    }

    protected override void OnMount()
    {
        base.OnMount();
        if (Variant == CtaVariant.Split && Visual is null)
            StartSetupTimeline();

        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        ClearStepTimers();
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void ClearStepTimers()
    {
        for (int i = 0; i < _stepTimers.Count; i++) _stepTimers[i].Dispose();
        _stepTimers.Clear();
    }

    private void StartSetupTimeline()
    {
        if (_setupTimelineStarted) return;
        _setupTimelineStarted = true;
        var steps = EffectiveSetupSteps();
        int total = steps.Count;
        if (total == 0) return;

        if (!Animates || Root?.Clock is not { } clock)
        {
            _completedSteps.Value = total;
            _progressVal.Jump(1);
            return;
        }

        for (int i = 0; i < total; i++)
        {
            int nextDone = i + 1;
            int delayMs = 520 + i * 620;
            var handle = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
            {
                if (!IsMounted) return;
                _completedSteps.Value = nextDone;
                _progressVal.SpringTo((double)nextDone / total, SiteMotion.Smooth, Animates);
                EnsureAnimationLoop();
            });
            _stepTimers.Add(handle);
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) { ApplyOverrides(); return; }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(SiteMotion.FrameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        const double dt = 1.0 / 60.0;
        bool bannerHMoved = _bannerHeight.Step(dt);
        bool bannerAMoved = _bannerAlpha.Step(dt);
        bool progMoved = _progressVal.Step(dt);
        bool moving = bannerHMoved || bannerAMoved || progMoved;
        if (moving) ApplyOverrides(bannerHMoved, bannerAMoved, progMoved);

        if (_dismissing.Peek() && !_bannerHeight.IsMoving && !_bannerAlpha.IsMoving)
        {
            _dismissing.Value = false;
            _isOpen.Value = false;
            OnDismiss?.Invoke();
            return;
        }

        if (moving) EnsureAnimationLoop();
    }

    private void ApplyOverrides(bool bannerH = true, bool bannerA = true, bool progress = true)
    {
        if ((bannerH || bannerA) && _bannerWrapRef.Current is { } bw && _dismissing.Peek())
        {
            if (bannerH) bw.SetStyleOverride("height", string.Create(CultureInfo.InvariantCulture, $"{Math.Max(0, _bannerHeight.Value):0.##}px"));
            if (bannerA) bw.SetStyleOverride("opacity", string.Create(CultureInfo.InvariantCulture, $"{Math.Clamp(_bannerAlpha.Value, 0, 1):0.###}"));
        }
        if (progress && _progressFillRef.Current is { } pf)
        {
            pf.SetStyleOverride("transform", string.Create(CultureInfo.InvariantCulture, $"scaleX({Math.Clamp(_progressVal.Value, 0, 1):0.####})"));
        }
    }

    private string DisplayTitle() => (Title ?? Heading) ?? Variant switch
    {
        CtaVariant.Split => "Your team, set up before lunch",
        CtaVariant.Banner => "Workflows are here",
        _ => "Start building in minutes",
    };

    private string DisplayDescription() => (Description ?? Subheading) ?? Variant switch
    {
        CtaVariant.Split => "Import your projects, bring everyone in, and keep working the way you already do.",
        CtaVariant.Banner => "Automate handoffs between teams with no code.",
        _ => "Set up a workspace, invite your team, and ship the first project this week. Free for 14 days.",
    };

    private CtaAction EffectivePrimary() => PrimaryAction ?? Variant switch
    {
        CtaVariant.Split => new("Create a workspace", ConfirmedLabel: "Workspace created"),
        CtaVariant.Banner => new("See how it works", ConfirmedLabel: "Opened"),
        _ => new("Start free trial", ConfirmedLabel: "Trial started"),
    };

    private CtaAction EffectiveSecondary() => SecondaryAction ?? Variant switch
    {
        CtaVariant.Split => new("Book a demo", ConfirmedLabel: "Demo requested"),
        _ => new("Talk to sales", ConfirmedLabel: "We'll email you"),
    };

    private IReadOnlyList<string> EffectivePoints() => Points ?? DefaultPoints;
    private IReadOnlyList<string> EffectiveSetupSteps() => SetupSteps is { Count: > 0 } s ? s : DefaultSetupSteps;

    private void HandleAction(CtaAction action, bool isPrimary)
    {
        bool confirmed = false;
        if (string.IsNullOrEmpty(action.Href))
        {
            if (isPrimary)
            {
                confirmed = !_primaryConfirmed.Peek();
                _primaryConfirmed.Value = confirmed;
            }
            else
            {
                confirmed = !_secondaryConfirmed.Peek();
                _secondaryConfirmed.Value = confirmed;
            }
        }
        OnActionInvoked?.Invoke(new CtaActionEventArgs(action, isPrimary, confirmed));
    }

    private Node BuildActionButton(CtaAction action, bool isPrimary, bool compactSize)
    {
        bool confirmed = isPrimary ? _primaryConfirmed.Value : _secondaryConfirmed.Value;
        string label = confirmed ? (action.ConfirmedLabel ?? action.Label) : action.Label;

        var kids = new NodeList();
        if (confirmed)
        {
            kids.Add(BlockParts.Glyph(ArcIcons.Check, "size-4 shrink-0"));
            kids.Add(new UIText(label));
        }
        else
        {
            kids.Add(new UIText(label));
            if (isPrimary) kids.Add(BlockParts.Glyph(ArcIcons.ArrowRight, "size-4 shrink-0"));
        }

        string sizeCls = compactSize
            ? "h-9 px-3.5 text-[13px]"
            : CompactLayout ? "h-11 px-5 text-[14px] w-full" : "h-11 px-5 text-[14px]";
        string toneCls = isPrimary
            ? "bg-foreground text-background hover:opacity-90"
            : "border border-border bg-surface text-foreground hover:bg-surface-muted";

        var btn = new UIButton
        {
            Class = $"inline-flex items-center justify-center gap-2 rounded-control font-medium cursor-pointer transition-all {sizeCls} {toneCls}" + (isPrimary ? " border-0" : ""),
            OnClick = _ => HandleAction(action, isPrimary),
            Children = kids,
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildSetupCard()
    {
        var steps = EffectiveSetupSteps();
        int done = Math.Clamp(_completedSteps.Value, 0, steps.Count);
        bool isReady = done >= steps.Count && steps.Count > 0;
        string initial = string.IsNullOrEmpty(SetupWorkspace) ? "N" : SetupWorkspace[..1].ToUpperInvariant();
        double pct = steps.Count > 0 ? Math.Clamp(_progressVal.IsMoving ? _progressVal.Value * 100.0 : (double)done / steps.Count * 100.0, 0, 100) : 0;

        var rows = new NodeList(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            bool stepDone = i < done;
            bool stepActive = i == done && !isReady;
            bool isLast = i == steps.Count - 1;

            Node circle = stepDone
                ? new Div
                {
                    Class = "flex size-5 shrink-0 items-center justify-center rounded-full bg-success text-background",
                    Children = [BlockParts.Glyph(ArcIcons.Check, "size-3")],
                }
                : new Div
                {
                    Class = stepActive
                        ? "size-5 shrink-0 rounded-full border-[1.5px] border-muted bg-transparent"
                        : "size-5 shrink-0 rounded-full border-[1.5px] border-dashed border-border-strong bg-transparent",
                };

            var rowKids = new NodeList
            {
                circle,
                new UIText(steps[i])
                {
                    Class = BlockParts.Cn(
                        "flex-1 min-w-0 truncate text-[13.5px]",
                        stepDone || stepActive ? "text-foreground font-medium" : "text-muted"),
                },
            };

            if (isLast && ShowFaces && (stepActive || stepDone))
            {
                rowKids.Add(SiteArtwork.BuildFaceStack(4, 4, 22, 6, "ring-surface-raised"));
            }

            rows.Add(new Div
            {
                Class = BlockParts.Cn(
                    "min-h-[44px] px-2.5 rounded-[14px] flex items-center gap-3 transition-colors duration-200",
                    stepActive ? "bg-surface-muted" : "bg-transparent"),
                Children = rowKids,
            });
        }

        return new Div
        {
            Class = "w-full max-w-[360px] rounded-[20px] border border-border bg-surface-raised shadow-raised overflow-hidden flex flex-col",
            Children =
            [
                // Card header: initial badge + workspace name + Setting up / Ready status
                new Div
                {
                    Class = "px-[18px] pt-4 pb-3.5 flex items-center gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] bg-foreground text-background text-[13px] font-medium",
                            Children = [new UIText(initial)],
                        },
                        new UIText(SetupWorkspace) { Class = "text-[14px] font-medium text-foreground flex-1 min-w-0 truncate" },
                        new UIText(isReady ? "Ready" : "Setting up")
                        {
                            Class = isReady ? "text-xs font-medium text-success shrink-0" : "text-xs text-muted shrink-0",
                        },
                    ],
                },
                // 2px progress line
                new Div
                {
                    Class = "mx-[18px] h-[2px] rounded-full bg-border overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Ref = _progressFillRef,
                            Class = "w-full h-full rounded-full bg-success",
                            Style = string.Create(CultureInfo.InvariantCulture, $"transform-origin: left center; transform: scaleX({Math.Clamp(pct / 100.0, 0, 1):0.####});"),
                        },
                    ],
                },
                // Step rows
                new Div
                {
                    Class = "px-2 pt-2.5 pb-3 flex flex-col gap-0.5",
                    Children = rows,
                },
            ],
        };
    }

    protected override Node Build()
    {
        BuildCount++;
        var primary = EffectivePrimary();
        var secondary = EffectiveSecondary();

        Node content;
        if (Variant == CtaVariant.Banner)
        {
            if (!_isOpen.Value)
            {
                var emptyRoot = new Div { Class = Class };
                emptyRoot.Attributes["data-slot"] = "arc-block-cta-section";
                return emptyRoot;
            }

            var rightKids = new NodeList { BuildActionButton(primary, isPrimary: true, compactSize: true) };
            if (IsDismissible)
            {
                var dismissBtn = new UIButton
                {
                    Class = "border-0 bg-transparent inline-flex items-center justify-center size-9 rounded-full text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors shrink-0",
                    OnClick = _ => Dismiss(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                dismissBtn.Attributes["type"] = "button";
                dismissBtn.Attributes["aria-label"] = "Dismiss";
                rightKids.Add(dismissBtn);
            }

            content = new Div
            {
                Ref = _bannerWrapRef,
                Class = "w-full overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = CompactLayout ? "mx-auto max-w-[1184px] p-4" : "mx-auto max-w-[1184px] px-8 py-6",
                        Children =
                        [
                            new Div
                            {
                                Class = CompactLayout
                                    ? "rounded-[20px] border border-border bg-surface p-4 flex flex-col items-start gap-3"
                                    : "rounded-[20px] border border-border bg-surface py-2.5 pr-2.5 pl-5 flex flex-wrap items-center justify-between gap-4",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-wrap items-baseline gap-x-2 gap-y-0.5 min-w-0",
                                        Children =
                                        [
                                            new UIText(DisplayTitle()) { Class = "text-[14px] font-medium text-foreground" },
                                            new UIText(DisplayDescription()) { Class = "text-[14px] text-secondary" },
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = CompactLayout ? "w-full flex items-center justify-between gap-1" : "flex items-center gap-1 shrink-0",
                                        Children = rightKids,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
        else if (Variant == CtaVariant.Split)
        {
            UseEffect(() =>
            {
                if (Visual is null) StartSetupTimeline();
                return null;
            }, Variant);

            var actionKids = new NodeList { BuildActionButton(primary, isPrimary: true, compactSize: false) };
            if (IsSecondaryActionVisible && !string.IsNullOrEmpty(secondary.Label))
                actionKids.Add(BuildActionButton(secondary, isPrimary: false, compactSize: false));

            var pts = EffectivePoints();
            var ptNodes = new NodeList(pts.Count);
            for (int i = 0; i < pts.Count; i++)
            {
                ptNodes.Add(new Div
                {
                    Class = "flex items-center gap-3",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Check, "size-4 text-success shrink-0"),
                        new UIText(pts[i]) { Class = "text-[14px] text-secondary" },
                    ],
                });
            }

            var leftKids = new NodeList
            {
                new UIText(DisplayTitle())
                {
                    Class = CompactLayout
                        ? "text-[30px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground"
                        : "text-[40px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground",
                },
                new UIText(DisplayDescription())
                {
                    Class = CompactLayout ? "text-[15px] leading-relaxed text-secondary" : "text-[16px] leading-relaxed text-secondary",
                },
            };
            if (pts.Count > 0) leftKids.Add(new Div { Class = "flex flex-col gap-2 mt-2", Children = ptNodes });
            leftKids.Add(new Div
            {
                Class = CompactLayout ? "flex flex-col gap-2.5 mt-3 w-full" : "flex flex-wrap items-center gap-3 mt-3",
                Children = actionKids,
            });

            content = new Div
            {
                Class = CompactLayout
                    ? "mx-auto max-w-[1120px] px-4 py-12 flex flex-col gap-10"
                    : "mx-auto max-w-[1120px] px-8 py-14 grid grid-cols-2 gap-12 items-center",
                Children =
                [
                    new Div { Class = "flex flex-col gap-4 items-start text-left", Children = leftKids },
                    new Div
                    {
                        Class = CompactLayout
                            ? "min-h-[300px] rounded-[28px] border border-border bg-surface-muted/55 p-5 flex items-center justify-center"
                            : "min-h-[360px] rounded-[32px] border border-border bg-surface-muted/55 p-8 flex items-center justify-center",
                        Children = [Visual ?? BuildSetupCard()],
                    },
                ],
            };
        }
        else // Centered
        {
            var actionKids = new NodeList { BuildActionButton(primary, isPrimary: true, compactSize: false) };
            if (IsSecondaryActionVisible && !string.IsNullOrEmpty(secondary.Label))
                actionKids.Add(BuildActionButton(secondary, isPrimary: false, compactSize: false));

            var cardKids = new NodeList
            {
                new UIText(DisplayTitle())
                {
                    Class = CompactLayout
                        ? "max-w-[18ch] text-[30px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground text-center"
                        : "max-w-[18ch] text-[44px] leading-[1.1] font-medium tracking-[-0.03em] text-foreground text-center",
                },
                new UIText(DisplayDescription())
                {
                    Class = CompactLayout
                        ? "max-w-[544px] text-[15px] leading-relaxed text-secondary text-center"
                        : "max-w-[544px] text-[16px] leading-relaxed text-secondary text-center",
                },
                new Div
                {
                    Class = CompactLayout
                        ? "mt-4 flex flex-col items-stretch gap-2.5 w-full"
                        : "mt-4 flex flex-wrap items-center justify-center gap-3",
                    Children = actionKids,
                },
            };

            if (ShowFaces || !string.IsNullOrEmpty(Note))
            {
                var noteKids = new NodeList();
                if (ShowFaces) noteKids.Add(SiteArtwork.BuildFaceStack(0, 4, 26, 6, "ring-surface"));
                if (!string.IsNullOrEmpty(Note)) noteKids.Add(new UIText(Note) { Class = "text-[13.5px] text-muted" });
                cardKids.Add(new Div { Class = "mt-3 flex flex-wrap items-center justify-center gap-3", Children = noteKids });
            }

            content = new Div
            {
                Class = CompactLayout ? "mx-auto max-w-[1120px] px-4 py-10" : "mx-auto max-w-[1120px] px-8 py-14",
                Children =
                [
                    new Div
                    {
                        Class = CompactLayout
                            ? "rounded-[28px] border border-border bg-surface-muted/45 px-5 py-16 flex flex-col items-center text-center gap-4"
                            : "rounded-[32px] border border-border bg-surface-muted/45 px-8 py-20 flex flex-col items-center text-center gap-4",
                        Children = cardKids,
                    },
                ],
            };
        }

        var root = new Div
        {
            Class = BlockParts.Cn("w-full bg-background", Class),
            Children = [content],
        };
        root.Attributes["data-slot"] = "arc-block-cta-section";
        if (Rest is not null) foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        return root;
    }
}
