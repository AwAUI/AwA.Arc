using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Lifecycle phase of <see cref="StretchRefresh"/>.</summary>
public enum StretchRefreshState
{
    Idle,
    Pulling,
    Armed,
    Refreshing,
    Done,
}

/// <summary>Semantic accent tone of an activity entry inside <see cref="StretchRefresh"/>.</summary>
public enum StretchRefreshActivityTone
{
    Neutral,
    Success,
    Danger,
}

/// <summary>Single activity row shown in a <see cref="StretchRefresh"/> feed.</summary>
public sealed record StretchRefreshActivity(
    string Id,
    string Actor,
    string Action,
    string Target,
    string Meta,
    string? Quote = null,
    StretchRefreshActivityTone Tone = StretchRefreshActivityTone.Neutral,
    bool IsUnread = false);

/// <summary>
/// Pull-to-refresh activity sheet with rubber-band stretch physics: drag the feed downward (or click Refresh) to
/// stretch an elastic header arc, spin through a refresh cycle, prepend new updates, and settle with a checkmark.
/// </summary>
public sealed partial class StretchRefresh : Component
{
    private static readonly IReadOnlyList<StretchRefreshActivity> DefaultInitial =
    [
        new("a1", "Priya Okafor", "merged", "Fix duplicate invoice emails", "Billing · 12 min ago"),
        new("a2", "Build 1307", "passed on", "preview", "Deploys · 25 min ago", null, StretchRefreshActivityTone.Success),
        new("a3", "Tomas Lindqvist", "commented on", "Onboarding v2", "Planning · 41 min ago", "Could the import step ship first? Teams keep asking."),
        new("a4", "Pinecrest Labs", "paid invoice", "INV-3318", "$2,375.00 · 1 hr ago"),
        new("a5", "Kenji Watanabe", "closed", "Tooltip flickers on scroll", "Web app · 3 hr ago"),
    ];

    private static readonly IReadOnlyList<IReadOnlyList<StretchRefreshActivity>> DefaultBatches =
    [
        [
            new("n1", "Kenji Watanabe", "replied on", "Fix duplicate invoice emails", "Billing · Just now", "Merging after standup.", StretchRefreshActivityTone.Neutral, true),
            new("n2", "Build 1308", "failed on", "main", "3 billing tests · Just now", null, StretchRefreshActivityTone.Danger, true),
        ],
        [
            new("n3", "Lena Fischer", "requested your review on", "Saved views", "Web app · Just now", null, StretchRefreshActivityTone.Neutral, true),
        ],
        [
            new("n4", "Harbor & Finch", "paid invoice", "INV-3324", "$980.00 · Just now", null, StretchRefreshActivityTone.Success, true),
        ],
    ];

    private readonly Ref<Element> _wellRef = new();
    private readonly State<int> _wellHeightKey = new(0);
    private readonly State<StretchRefreshState> _state = new(StretchRefreshState.Idle);
    private readonly State<IReadOnlyList<StretchRefreshActivity>> _feed = new(() => DefaultInitial);
    private readonly State<string> _resultBanner = new("");
    private IDisposable? _timer;
    private double _pullPx;
    private double _pullVel;
    private double _targetPullPx;
    private double _spinPhase;
    private double _stateElapsed;
    private float _dragStartY;
    private long _dragPointerId = -1;
    private bool _dragging;
    private int _batchCursor;
    private bool _customSeeded;

    public string Title { get; set; } = "Northbeam activity";
    public string Subtitle { get; set; } = "Updated 12 min ago";
    public IReadOnlyList<StretchRefreshActivity>? Items { get; set; }
    public float Threshold { get; set; } = 68f;
    public Func<IReadOnlyList<StretchRefreshActivity>?>? OnRefresh { get; set; }
    public Action<int>? OnRefreshCompleted { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (Items is { Count: > 0 } custom && !_customSeeded)
        {
            _customSeeded = true;
            _feed.Value = custom;
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(25), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        var st = _state.Peek();
        bool active = false;
        if (!_dragging)
        {
            active |= ArcSpecialParts.StepSpring(ref _pullPx, ref _pullVel, _targetPullPx, 0.025, ArcMotionPresets.Smooth);
        }

        if (st == StretchRefreshState.Refreshing)
        {
            _spinPhase = (_spinPhase + 0.025 * 5.2) % (Math.PI * 2.0);
            _stateElapsed += 0.025;
            active = true;
            if (_stateElapsed >= 0.85)
            {
                CompleteRefresh();
            }
        }
        else if (st == StretchRefreshState.Done)
        {
            _stateElapsed += 0.025;
            active = true;
            if (_stateElapsed >= 1.15)
            {
                _targetPullPx = 0.0;
                _state.Value = StretchRefreshState.Idle;
            }
        }

        int hKey = (int)Math.Round(Math.Clamp(_pullPx, 0.0, 110.0));
        if (hKey != _wellHeightKey.Peek())
        {
            _wellHeightKey.Value = hKey;
        }
        (_wellRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (active || _dragging) ScheduleTick();
    }

    private void CompleteRefresh()
    {
        IReadOnlyList<StretchRefreshActivity>? incoming;
        if (OnRefresh is not null)
        {
            incoming = OnRefresh();
        }
        else if (_batchCursor < DefaultBatches.Count)
        {
            incoming = DefaultBatches[_batchCursor++];
        }
        else
        {
            incoming = Array.Empty<StretchRefreshActivity>();
        }

        int added = incoming?.Count ?? 0;
        if (added > 0 && incoming is not null)
        {
            var current = _feed.Peek();
            var merged = new List<StretchRefreshActivity>(added + current.Count);
            for (int i = 0; i < incoming.Count; i++) merged.Add(incoming[i]);
            for (int i = 0; i < current.Count; i++) merged.Add(current[i] with { IsUnread = false });
            _feed.Value = merged;
            _resultBanner.Value = added == 1 ? "1 new update" : FormattableString.Invariant($"{added} new updates");
        }
        else
        {
            _resultBanner.Value = "You’re all caught up";
        }

        _stateElapsed = 0.0;
        _state.Value = StretchRefreshState.Done;
        OnRefreshCompleted?.Invoke(added);
    }

    private void TriggerRefresh()
    {
        if (_state.Peek() == StretchRefreshState.Refreshing) return;
        _targetPullPx = 56.0;
        _stateElapsed = 0.0;
        _state.Value = StretchRefreshState.Refreshing;
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _pullPx = 0.0;
            _targetPullPx = 0.0;
            CompleteRefresh();
            _state.Value = StretchRefreshState.Idle;
            return;
        }
        ScheduleTick();
    }

    private void OnSheetPointerDown(PointerEvent e)
    {
        if (_state.Peek() == StretchRefreshState.Refreshing) return;
        _dragging = true;
        _dragPointerId = e.PointerId;
        _dragStartY = e.Position.Y;
        _pullVel = 0.0;
    }

    private void OnSheetPointerMove(PointerEvent e)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        float rawDy = MathF.Max(0f, e.Position.Y - _dragStartY);
        // Rubber-band resistance curve
        double damped = (rawDy * 0.62) / (1.0 + rawDy * 0.0045);
        _pullPx = Math.Min(110.0, damped);
        _targetPullPx = _pullPx;
        float thresh = MathF.Max(36f, Threshold);
        _state.Value = _pullPx >= thresh ? StretchRefreshState.Armed : (_pullPx > 4.0 ? StretchRefreshState.Pulling : StretchRefreshState.Idle);
        int hKey = (int)Math.Round(Math.Clamp(_pullPx, 0.0, 110.0));
        if (hKey != _wellHeightKey.Peek()) _wellHeightKey.Value = hKey;
        (_wellRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void OnSheetPointerEnd(PointerEvent e, bool commit)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;
        float thresh = MathF.Max(36f, Threshold);
        if (commit && _pullPx >= thresh)
        {
            TriggerRefresh();
        }
        else
        {
            _targetPullPx = 0.0;
            _state.Value = StretchRefreshState.Idle;
            ScheduleTick();
        }
    }

    protected override Node Build()
    {
        _ = _wellHeightKey.Value;
        var state = _state.Value;
        var items = _feed.Value;
        string banner = _resultBanner.Value;
        float pull = (float)Math.Clamp(_pullPx, 0.0, 110.0);
        float thresh = MathF.Max(36f, Threshold);

        float wellH = MathF.Max(0f, pull);
        var stretchSurface = wellH > 2f
            ? new DrawingSurface(ctx => DrawElasticWell(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, Math.Clamp((float)_pullPx / MathF.Max(36f, Threshold), 0f, 1.4f), (float)_spinPhase, _state.Peek()))
            {
                Ref = _wellRef,
                Width = 360f,
                Height = wellH,
                Style = FormattableString.Invariant($"width: 100%; height: {wellH:0.#}px;"),
                Class = "block",
            }
            : null;

        var refreshBtn = new UIButton
        {
            Disabled = state == StretchRefreshState.Refreshing,
            Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer disabled:opacity-50",
            OnClick = _ => TriggerRefresh(),
            Children =
            [
                ArcSpecialParts.Glyph(state == StretchRefreshState.Done ? ArcIcons.Check : ArcIcons.RefreshCw, "size-3.5 text-accent"),
                new UIText(state == StretchRefreshState.Refreshing ? "Refreshing" : "Refresh"),
            ],
        };
        refreshBtn.Attributes["type"] = "button";
        refreshBtn.Attributes["data-slot"] = "arc-stretch-refresh-trigger";

        var listNodes = new NodeList(Math.Min(items.Count, 7));
        int showCount = Math.Min(items.Count, 7);
        for (int i = 0; i < showCount; i++)
        {
            var entry = items[i];
            string dotClass = entry.Tone switch
            {
                StretchRefreshActivityTone.Success => "bg-success",
                StretchRefreshActivityTone.Danger => "bg-danger",
                _ => entry.IsUnread ? "bg-accent" : "bg-border-strong",
            };
            var rowBody = new NodeList(3)
            {
                new UIText(FormattableString.Invariant($"{entry.Actor} {entry.Action} {entry.Target}"))
                {
                    Class = "text-xs font-medium text-foreground",
                },
            };
            if (!string.IsNullOrEmpty(entry.Quote))
            {
                rowBody.Add(new UIText(FormattableString.Invariant($"“{entry.Quote}”"))
                {
                    Class = "text-[11px] text-secondary border-l-2 border-border-strong pl-2 mt-0.5",
                });
            }
            rowBody.Add(new UIText(entry.Meta) { Class = "text-[11px] text-muted mt-0.5" });

            listNodes.Add(new Div
            {
                Class = ArcSpecialParts.Cn(
                    "flex items-start gap-2.5 px-3.5 py-2.5 border-b border-border-subtle last:border-b-0",
                    entry.IsUnread ? "bg-accent-subtle/35" : null),
                Children =
                [
                    new Div { Class = ArcSpecialParts.Cn("size-2 rounded-pill mt-1.5 shrink-0", dotClass) },
                    new Div { Class = "flex flex-col min-w-0 flex-1", Children = rowBody },
                ],
            });
        }

        string statusLine = state switch
        {
            StretchRefreshState.Pulling => "Pull to refresh...",
            StretchRefreshState.Armed => "Release to refresh",
            StretchRefreshState.Refreshing => "Fetching latest activity...",
            StretchRefreshState.Done => banner,
            _ => !string.IsNullOrEmpty(banner) ? banner : Subtitle,
        };

        var sheetChildren = new NodeList(2);
        if (stretchSurface is not null) sheetChildren.Add(stretchSurface);
        sheetChildren.Add(new Div
        {
            Class = "flex flex-col bg-surface",
            Children = listNodes,
        });

        var sheet = new Div
        {
            Class = "rounded-panel border border-border-subtle overflow-hidden select-none cursor-grab active:cursor-grabbing bg-surface-muted/40",
            OnPointerDown = OnSheetPointerDown,
            OnPointerMove = OnSheetPointerMove,
            OnPointerUp = e => OnSheetPointerEnd(e, commit: true),
            OnPointerCancel = e => OnSheetPointerEnd(e, commit: false),
            Children = sheetChildren,
        };
        sheet.Attributes["data-slot"] = "arc-stretch-refresh-sheet";

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(Title) { Class = "text-sm font-semibold text-foreground truncate" },
                                new UIText(statusLine)
                                {
                                    Class = ArcSpecialParts.Cn(
                                        "text-xs truncate",
                                        state == StretchRefreshState.Done ? "text-success font-medium" : "text-secondary"),
                                },
                            ],
                        },
                        refreshBtn,
                    ],
                },
                sheet,
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-stretch-refresh",
            "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting max-w-md",
            Class,
            Rest);
    }

    private static void DrawElasticWell(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        float ratio,
        float spinPhase,
        StretchRefreshState state)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float cx = w * 0.5f;
        float cy = h * 0.5f;

        // Elastic concave curve along bottom edge of stretched well
        var curve = new PathBuilder();
        curve.MoveTo(0f, 0f);
        curve.LineTo(w, 0f);
        curve.LineTo(w, h * 0.65f);
        curve.QuadTo(new Point(cx, h + MathF.Min(18f, h * 0.28f)), new Point(0f, h * 0.65f));
        curve.Close();
        Color wellTone = state == StretchRefreshState.Done ? tokens.Success : tokens.Accent;
        dc.FillPath(curve.ToPath(), ArcSpecialParts.WithAlpha(wellTone, 0.12f));

        if (h < 18f) return;
        float r = MathF.Min(14f, h * 0.34f);

        if (state == StretchRefreshState.Done)
        {
            ArcSpecialParts.DrawCircle(dc, cx, cy, r, ArcSpecialParts.WithAlpha(tokens.Success, 0.18f));
            var chk = new PathBuilder();
            chk.MoveTo(cx - r * 0.45f, cy);
            chk.LineTo(cx - r * 0.1f, cy + r * 0.38f);
            chk.LineTo(cx + r * 0.5f, cy - r * 0.35f);
            dc.StrokePath(chk.ToPath(), tokens.Success, new Stroke(2.4f, StrokeCap.Round, StrokeJoin.Round));
        }
        else if (state == StretchRefreshState.Refreshing)
        {
            ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.ControlTrack, new Stroke(2.5f));
            var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, spinPhase, Math.PI * 1.4, 28);
            dc.StrokePath(arc, tokens.Accent, new Stroke(2.6f, StrokeCap.Round));
        }
        else
        {
            float clamped = Math.Clamp(ratio, 0f, 1f);
            ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.ControlTrack, new Stroke(2.2f));
            if (clamped > 0.05f)
            {
                var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, -Math.PI * 0.5, Math.PI * 2.0 * clamped, 32);
                dc.StrokePath(arc, ratio >= 1f ? tokens.Success : tokens.Accent, new Stroke(2.6f, StrokeCap.Round));
            }
        }
    }
}
