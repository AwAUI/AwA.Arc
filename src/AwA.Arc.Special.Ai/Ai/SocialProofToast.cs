using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Entity type represented in a <see cref="SocialProofEvent"/>.</summary>
public enum SocialProofActor
{
    Person,
    Company,
}

/// <summary>Anchor mode for <see cref="SocialProofToast"/>.</summary>
public enum SocialProofToastPosition
{
    Inline,
    BottomLeft,
    BottomRight,
    TopLeft,
    TopRight,
}

/// <summary>Single activity event displayed by <see cref="SocialProofToast"/>.</summary>
public sealed record SocialProofEvent(
    string Id,
    string Name,
    string Action,
    string? Meta = null,
    string? TimeText = null,
    SocialProofActor Actor = SocialProofActor.Person,
    bool IsVerified = true,
    string? VerifiedLabel = null);

/// <summary>
/// Depth-stacked live social proof notifications showing recent trials, upgrades, and purchases.
/// Fans out on hover, pauses cycling while inspected, and lets visitors dismiss or select items.
/// </summary>
public sealed partial class SocialProofToast : Component
{
    private static readonly SocialProofEvent[] s_defaultEvents =
    [
        new("sp-1", "Claire Bennett", "started a Pro trial", "San Francisco", "Just now", SocialProofActor.Person, true, "Verified"),
        new("sp-2", "Northwind Labs", "upgraded to 16 seats", "Team plan", "3 min ago", SocialProofActor.Company, true, "Verified purchase"),
        new("sp-3", "Kenji Takahashi", "deployed 4 AI agents", "Tokyo", "8 min ago", SocialProofActor.Person, true, "Verified"),
        new("sp-4", "Kestrel Studio", "switched to Annual Pro", "London", "14 min ago", SocialProofActor.Company, true, "Verified purchase"),
    ];

    private readonly State<int> _cursor = new(2);
    private readonly State<bool> _hovered = new(false);
    private readonly State<bool> _paused = new(false);
    private readonly State<IReadOnlyList<string>> _dismissed = new(Array.Empty<string>());
    private IDisposable? _timer;

    public IReadOnlyList<SocialProofEvent>? Events { get; set; }
    public int MaxVisible { get; set; } = 3;
    public int IntervalMs { get; set; } = 3600;
    public SocialProofToastPosition Position { get; set; } = SocialProofToastPosition.Inline;
    public bool AutoPlay { get; set; } = true;
    public bool Loop { get; set; } = true;
    public Action<SocialProofEvent>? OnSelect { get; set; }
    public Action<SocialProofEvent>? OnDismiss { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var source = Events ?? s_defaultEvents;
        var dismissed = _dismissed.Value;
        bool hovered = _hovered.Value;
        bool paused = _paused.Value;
        int interval = Math.Max(1200, IntervalMs);
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        bool running = AutoPlay && !paused && !hovered && fullMotion && source.Count > 1;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            var clock = Root?.Clock;
            if (!running || clock is null) return null;

            void Tick()
            {
                int next = _cursor.Peek() + 1;
                if (next >= source.Count)
                {
                    if (!Loop) return;
                    next = 0;
                }
                _cursor.Value = next;
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(interval), Tick);
            }

            _timer = clock.Schedule(TimeSpan.FromMilliseconds(interval), Tick);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, running, interval, source.Count, Loop);

        var visible = CollectVisible(source, _cursor.Value, Math.Clamp(MaxVisible, 1, 5), dismissed);
        var stack = new Div
        {
            Class = "flex flex-col gap-2",
            OnPointerEnter = _ => _hovered.Value = true,
            OnPointerLeave = _ => _hovered.Value = false,
        };
        stack.Attributes["data-slot"] = "arc-social-proof-toast-stack";

        for (int i = 0; i < visible.Count; i++)
        {
            var ev = visible[i];
            int depth = i;
            double scale = hovered ? 1.0 : Math.Max(0.90, 1.0 - depth * 0.04);
            double opacity = hovered ? 1.0 : Math.Max(0.55, 1.0 - depth * 0.18);
            string transformStyle = FormattableString.Invariant($"transform: scale({scale:0.###}); opacity: {opacity:0.##};");

            bool isCompany = ev.Actor == SocialProofActor.Company;
            string markText = Initials(ev.Name, isCompany);

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => DismissEvent(ev),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Dismiss notification";
            closeBtn.Attributes["data-slot"] = "arc-social-proof-toast-dismiss";

            var metaRow = new Div { Class = "flex flex-wrap items-center gap-1.5 text-[11px] text-muted" };
            if (!string.IsNullOrEmpty(ev.Meta))
            {
                metaRow.Children.Add(new UIText(ev.Meta));
                metaRow.Children.Add(new UIText("·"));
            }
            metaRow.Children.Add(new UIText(ev.TimeText ?? "Just now"));
            if (ev.IsVerified || !string.IsNullOrEmpty(ev.VerifiedLabel))
            {
                metaRow.Children.Add(new Div
                {
                    Class = "inline-flex items-center gap-0.5 text-success font-medium",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3 shrink-0"),
                        new UIText(ev.VerifiedLabel ?? "Verified"),
                    ],
                });
            }

            var card = new Div
            {
                Class = "flex items-center gap-3 rounded-panel border border-border bg-surface p-3 shadow-raised transition-[transform,opacity] duration-200 cursor-pointer hover:border-border-strong",
                Style = transformStyle,
                OnClick = _ => OnSelect?.Invoke(ev),
                Children =
                [
                    new Div
                    {
                        Class = ArcSpecialAiParts.Cn(
                            "flex size-9 shrink-0 items-center justify-center text-xs font-semibold",
                            isCompany
                                ? "rounded-control bg-accent-subtle text-accent"
                                : "rounded-pill bg-surface-muted text-foreground"),
                        Children = [new UIText(markText)],
                    },
                    new Div
                    {
                        Class = "flex flex-1 flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new UIText(ev.Name + " " + ev.Action) { Class = "truncate text-xs font-medium text-foreground" },
                            metaRow,
                        ],
                    },
                    closeBtn,
                ],
            };
            card.Attributes["data-slot"] = "arc-social-proof-toast-card";
            stack.Children.Add(card);
        }

        if (visible.Count == 0)
        {
            var resetBtn = new UIButton
            {
                Class = "self-start rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => _dismissed.Value = Array.Empty<string>(),
                Children = [new UIText("Restore feed")],
            };
            resetBtn.Attributes["type"] = "button";
            stack.Children.Add(resetBtn);
        }

        var pauseBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2 py-0.5 text-[11px] font-medium text-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _paused.Value = !_paused.Peek(),
            Children =
            [
                ArcSpecialAiParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3 shrink-0"),
                new UIText(paused ? "Resume" : "Live"),
            ],
        };
        pauseBtn.Attributes["type"] = "button";
        pauseBtn.Attributes["data-slot"] = "arc-social-proof-toast-toggle";

        var nextBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2 py-0.5 text-[11px] font-medium text-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (source.Count > 0) _cursor.Value = (_cursor.Peek() + 1) % source.Count;
            },
            Children = [new UIText("Next"), ArcSpecialAiParts.Glyph(ArcIcons.ArrowRight, "size-3 shrink-0")],
        };
        nextBtn.Attributes["type"] = "button";
        nextBtn.Attributes["data-slot"] = "arc-social-proof-toast-next";

        string posClass = Position switch
        {
            SocialProofToastPosition.BottomLeft => "fixed bottom-6 left-6 z-40 w-[340px]",
            SocialProofToastPosition.BottomRight => "fixed bottom-6 right-6 z-40 w-[340px]",
            SocialProofToastPosition.TopLeft => "fixed top-6 left-6 z-40 w-[340px]",
            SocialProofToastPosition.TopRight => "fixed top-6 right-6 z-40 w-[340px]",
            _ => "flex w-full max-w-[360px] flex-col gap-2",
        };

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    stack,
                    new Div { Class = "flex items-center justify-end gap-1.5", Children = [pauseBtn, nextBtn] },
                ],
            },
            "arc-social-proof-toast",
            posClass,
            Class,
            Rest);
    }

    private void DismissEvent(SocialProofEvent ev)
    {
        var next = new List<string>(_dismissed.Peek()) { ev.Id };
        _dismissed.Value = next;
        OnDismiss?.Invoke(ev);
    }

    private static List<SocialProofEvent> CollectVisible(
        IReadOnlyList<SocialProofEvent> source,
        int cursor,
        int maxVisible,
        IReadOnlyList<string> dismissed)
    {
        var list = new List<SocialProofEvent>(maxVisible);
        if (source.Count == 0) return list;
        int start = ((cursor % source.Count) + source.Count) % source.Count;
        for (int offset = 0; offset < source.Count && list.Count < maxVisible; offset++)
        {
            int idx = ((start - offset) % source.Count + source.Count) % source.Count;
            var item = source[idx];
            if (!IsDismissed(dismissed, item.Id))
            {
                list.Add(item);
            }
        }
        return list;
    }

    private static bool IsDismissed(IReadOnlyList<string> dismissed, string id)
    {
        for (int i = 0; i < dismissed.Count; i++)
        {
            if (string.Equals(dismissed[i], id, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    private static string Initials(string name, bool singleLetter)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        if (singleLetter) return new string(char.ToUpperInvariant(name[0]), 1);
        int space = name.IndexOf(' ', StringComparison.Ordinal);
        return space > 0 && space + 1 < name.Length
            ? string.Concat(char.ToUpperInvariant(name[0]), char.ToUpperInvariant(name[space + 1]))
            : new string(char.ToUpperInvariant(name[0]), 1);
    }
}
