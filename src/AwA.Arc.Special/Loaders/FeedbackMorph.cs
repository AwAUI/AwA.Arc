using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special;

/// <summary>Lifecycle state of <see cref="FeedbackMorph"/>.</summary>
public enum FeedbackMorphState
{
    Closed,
    Open,
    Submitting,
    Submitted,
}

/// <summary>Selectable mood option for <see cref="FeedbackMorph"/> (Value 0..4 maps to vector face expression).</summary>
public sealed record FeedbackMood(string Id, string Label, int Value);

/// <summary>
/// Morphing feedback control: a compact trigger pill expands into a 5-mood vector face picker and quick note form,
/// submits with a loading pulse into a green confirmation pill, and resets cleanly back to rest.
/// </summary>
public sealed partial class FeedbackMorph : Component
{
    private static readonly IReadOnlyList<FeedbackMood> DefaultMoods =
    [
        new("upset", "Frustrated", 0),
        new("sad", "Confused", 1),
        new("neutral", "Neutral", 2),
        new("happy", "Helpful", 3),
        new("delighted", "Loved it", 4),
    ];

    private readonly State<FeedbackMorphState> _state = new(FeedbackMorphState.Closed);
    private readonly State<int> _selectedMoodIdx = new(3);
    private readonly State<string> _message = new("");
    private IDisposable? _timer;

    public string Label { get; set; } = "Feedback";
    public string Title { get; set; } = "How does this feel?";
    public string Placeholder { get; set; } = "Share a quick note (optional)...";
    public string SuccessLabel { get; set; } = "Thanks for the feedback!";
    public int MaxLength { get; set; } = 240;
    public int ResetAfterMs { get; set; } = 2200;
    public IReadOnlyList<FeedbackMood>? Moods { get; set; }
    public Action<FeedbackMood, string>? OnSubmit { get; set; }
    public Action<FeedbackMorphState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<FeedbackMood> GetMoods() => Moods is { Count: > 0 } m ? m : DefaultMoods;

    private void TransitionTo(FeedbackMorphState next)
    {
        _timer?.Dispose();
        _timer = null;
        _state.Value = next;
        OnStateChanged?.Invoke(next);
    }

    private void Submit()
    {
        var moods = GetMoods();
        int idx = Math.Clamp(_selectedMoodIdx.Peek(), 0, moods.Count - 1);
        var mood = moods[idx];
        string note = _message.Peek().Trim();
        TransitionTo(FeedbackMorphState.Submitting);

        var clock = Root?.Clock;
        if (clock is null || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            OnSubmit?.Invoke(mood, note);
            _message.Value = "";
            TransitionTo(FeedbackMorphState.Submitted);
            return;
        }

        _timer = clock.Schedule(TimeSpan.FromMilliseconds(450), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            OnSubmit?.Invoke(mood, note);
            _message.Value = "";
            TransitionTo(FeedbackMorphState.Submitted);
            _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(Math.Max(800, ResetAfterMs)), () =>
            {
                _timer = null;
                if (IsMounted && _state.Peek() == FeedbackMorphState.Submitted)
                {
                    TransitionTo(FeedbackMorphState.Closed);
                }
            });
        });
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var state = _state.Value;
        var moods = GetMoods();
        int selectedIdx = Math.Clamp(_selectedMoodIdx.Value, 0, moods.Count - 1);
        string text = _message.Value;

        if (state == FeedbackMorphState.Closed)
        {
            var trigger = new UIButton
            {
                Class = "inline-flex items-center gap-2 rounded-pill border border-border bg-surface-raised px-4 py-2 text-xs font-semibold text-foreground shadow-resting hover:bg-surface-muted cursor-pointer transition-colors",
                OnClick = _ => TransitionTo(FeedbackMorphState.Open),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5 text-accent"),
                    new UIText(Label),
                ],
            };
            trigger.Attributes["type"] = "button";
            trigger.Attributes["data-slot"] = "arc-feedback-morph-trigger";
            return ArcSpecialParts.Style(trigger, "arc-feedback-morph", null, Class, Rest);
        }

        if (state == FeedbackMorphState.Submitted)
        {
            var donePill = new UIButton
            {
                Class = "inline-flex items-center gap-2 rounded-pill border border-success/40 bg-success-subtle px-4 py-2 text-xs font-semibold text-success shadow-resting cursor-pointer",
                OnClick = _ => TransitionTo(FeedbackMorphState.Closed),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.CircleCheck, "size-4"),
                    new UIText(SuccessLabel),
                ],
            };
            donePill.Attributes["type"] = "button";
            donePill.Attributes["data-slot"] = "arc-feedback-morph-done";
            return ArcSpecialParts.Style(donePill, "arc-feedback-morph", null, Class, Rest);
        }

        var moodBar = new Div { Class = "flex items-center justify-between gap-1.5" };
        for (int i = 0; i < moods.Count; i++)
        {
            int idx = i;
            var mood = moods[i];
            bool active = i == selectedIdx;
            Color strokeCol = active ? tokens.Accent : tokens.TextSecondary;
            int faceVal = Math.Clamp(mood.Value, 0, 4);
            var face = new PaintSurface((dc, bounds) => DrawFace(dc, bounds, faceVal, strokeCol, active ? ArcSpecialParts.WithAlpha(tokens.Accent, 0.14f) : default))
            {
                Width = 34f,
                Height = 34f,
                Style = "width: 34px; height: 34px;",
                Class = "block pointer-events-none",
            };
            var mBtn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "inline-flex flex-col items-center gap-1 rounded-control border p-1.5 cursor-pointer transition-transform",
                    active ? "border-accent bg-accent-subtle/60 scale-105" : "border-transparent bg-transparent hover:bg-surface-muted"),
                OnClick = _ => { _selectedMoodIdx.Value = idx; },
                Children = [face],
            };
            mBtn.Attributes["type"] = "button";
            mBtn.Attributes["aria-label"] = mood.Label;
            mBtn.Attributes["aria-pressed"] = active ? "true" : "false";
            mBtn.Attributes["data-slot"] = "arc-feedback-morph-mood";
            moodBar.Children.Add(mBtn);
        }

        int maxLen = Math.Max(20, MaxLength);
        var editor = new UITextArea
        {
            Value = text,
            Placeholder = Placeholder,
            Disabled = state == FeedbackMorphState.Submitting,
            Class = "w-full rounded-control border border-border bg-surface-muted/40 p-2.5 text-xs text-foreground placeholder:text-muted outline-none focus-visible:border-accent",
            Style = "min-height: 70px;",
            OnInput = e =>
            {
                string next = e.Value;
                if (next.Length > maxLen) next = next.Substring(0, maxLen);
                _message.Value = next;
            },
        };
        editor.Attributes["data-slot"] = "arc-feedback-morph-input";

        var closeBtn = new UIButton
        {
            Disabled = state == FeedbackMorphState.Submitting,
            Class = "rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => TransitionTo(FeedbackMorphState.Closed),
            Children = [new UIText("Cancel")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["data-slot"] = "arc-feedback-morph-cancel";

        var sendBtn = new UIButton
        {
            Disabled = state == FeedbackMorphState.Submitting,
            Class = "inline-flex items-center gap-1.5 rounded-pill border border-accent bg-accent px-3 py-1 text-xs font-semibold text-accent-foreground hover:opacity-90 cursor-pointer disabled:opacity-60",
            OnClick = _ => Submit(),
            Children =
            [
                ArcSpecialParts.Glyph(state == FeedbackMorphState.Submitting ? ArcIcons.LoaderCircle : ArcIcons.Check, "size-3.5"),
                new UIText(state == FeedbackMorphState.Submitting ? "Sending..." : "Send"),
            ],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["data-slot"] = "arc-feedback-morph-submit";

        var panel = new Div
        {
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Escape", StringComparison.Ordinal)) TransitionTo(FeedbackMorphState.Closed);
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(Title) { Class = "text-xs font-semibold text-foreground" },
                        new Span(moods[selectedIdx].Label) { Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[11px] font-medium text-accent" },
                    ],
                },
                moodBar,
                editor,
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{maxLen - text.Length} left")) { Class = "text-[11px] tabular-nums text-muted" },
                        new Div { Class = "flex items-center gap-1.5", Children = [closeBtn, sendBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            panel,
            "arc-feedback-morph",
            "flex flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-raised w-72",
            Class,
            Rest);
    }

    private static void DrawFace(DrawingContext dc, Rect bounds, int mood, Color strokeCol, Color fillBg)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.40f;

        if (!fillBg.IsTransparent)
        {
            ArcSpecialParts.DrawCircle(dc, cx, cy, r, fillBg);
        }
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, strokeCol, new Stroke(1.8f));

        // Eyes
        float ex = r * 0.34f;
        float ey = cy - r * 0.16f;
        if (mood == 4)
        {
            // Delighted happy arcs
            var leftEye = new PathBuilder();
            leftEye.MoveTo(cx - ex - 2.6f, ey + 1f);
            leftEye.QuadTo(new Point(cx - ex, ey - 2.8f), new Point(cx - ex + 2.6f, ey + 1f));
            dc.StrokePath(leftEye.ToPath(), strokeCol, new Stroke(1.7f, StrokeCap.Round));

            var rightEye = new PathBuilder();
            rightEye.MoveTo(cx + ex - 2.6f, ey + 1f);
            rightEye.QuadTo(new Point(cx + ex, ey - 2.8f), new Point(cx + ex + 2.6f, ey + 1f));
            dc.StrokePath(rightEye.ToPath(), strokeCol, new Stroke(1.7f, StrokeCap.Round));
        }
        else
        {
            ArcSpecialParts.DrawCircle(dc, cx - ex, ey, 1.7f, strokeCol);
            ArcSpecialParts.DrawCircle(dc, cx + ex, ey, 1.7f, strokeCol);
        }

        // Mouth curve from deep frown (0) to wide smile (4)
        float my = cy + r * 0.28f;
        float mw = r * 0.42f;
        float bend = (mood - 2) * r * 0.22f;
        var mouth = new PathBuilder();
        mouth.MoveTo(cx - mw, my - bend * 0.25f);
        mouth.QuadTo(new Point(cx, my + bend), new Point(cx + mw, my - bend * 0.25f));
        dc.StrokePath(mouth.ToPath(), strokeCol, new Stroke(1.8f, StrokeCap.Round));
    }
}
