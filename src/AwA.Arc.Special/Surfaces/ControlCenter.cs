using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Expanded detail panel inside <see cref="ControlCenter"/>.</summary>
public enum ControlCenterDetail
{
    None,
    Focus,
    Notifications,
}

/// <summary>Focus mode preset inside <see cref="ControlCenter"/>.</summary>
public sealed record ControlCenterFocusMode(string Id, string Label, string Description, int DefaultMinutes);

/// <summary>Notification channel toggle inside <see cref="ControlCenter"/>.</summary>
public sealed record ControlCenterChannel(string Id, string Label, string Description, bool DefaultOn = true);

/// <summary>Snapshot of the interactive state inside <see cref="ControlCenter"/>.</summary>
public sealed record ControlCenterState(
    int Volume,
    int TextSize,
    bool AreNotificationsOn,
    bool IsPresenting,
    string? ActiveFocusModeId);

/// <summary>
/// Studio / OS-style Control Center panel with tactile vertical Volume &amp; Text Size sliders,
/// Focus mode session selector, Notifications channel drawer, and Presenting mode toggle.
/// </summary>
public sealed partial class ControlCenter : Component
{
    private static readonly IReadOnlyList<ControlCenterFocusMode> s_defaultFocusModes =
    [
        new("drafting", "Drafting", "Long stretches for writing and sketching", 50),
        new("review", "Reviewing", "Short block to read and comment on work", 30),
        new("recharge", "Recharge", "Step away from the screen and stretch", 90),
    ];

    private static readonly IReadOnlyList<ControlCenterChannel> s_defaultChannels =
    [
        new("comments", "Comments", "Notes left on your files", true),
        new("calendar", "Calendar nudges", "Ten minutes before an event", true),
        new("uploads", "Shared folders", "New uploads from clients", false),
    ];

    private readonly State<int> _volume = new(64);
    private readonly State<int> _textSize = new(100);
    private readonly State<bool> _notificationsOn = new(true);
    private readonly State<bool> _presenting = new(false);
    private readonly State<string?> _activeFocusId = new((string?)null);
    private readonly State<ControlCenterDetail> _detail = new(ControlCenterDetail.None);
    private readonly State<HashSet<string>> _enabledChannels = new(() => new HashSet<string>(StringComparer.Ordinal) { "comments", "calendar" });
    private readonly Ref<Element> _volRef = new();
    private readonly Ref<Element> _txtRef = new();

    private bool _draggingVol;
    private bool _draggingTxt;

    public string Title { get; set; } = "Studio controls";
    public IReadOnlyList<ControlCenterFocusMode>? FocusModes { get; set; }
    public IReadOnlyList<ControlCenterChannel>? Channels { get; set; }
    public Action<ControlCenterState>? OnStateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private void NotifyState()
    {
        OnStateChanged?.Invoke(new ControlCenterState(
            _volume.Peek(),
            _textSize.Peek(),
            _notificationsOn.Peek(),
            _presenting.Peek(),
            _activeFocusId.Peek()));
    }

    private void UpdateSliderFromPointer(Ref<Element> r, PointerEvent e, int min, int max, State<int> target)
    {
        if (r.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Height <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Height <= 1f) return;
        double norm = Math.Clamp((rect.Bottom - e.Position.Y) / rect.Height, 0.0, 1.0);
        int val = (int)Math.Round(min + norm * (max - min));
        if (val != target.Peek())
        {
            target.Value = val;
            NotifyState();
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var modes = FocusModes is { Count: > 0 } ? FocusModes : s_defaultFocusModes;
        var channels = Channels is { Count: > 0 } ? Channels : s_defaultChannels;

        int volume = _volume.Value;
        int textSize = _textSize.Value;
        bool notifOn = _notificationsOn.Value;
        bool presenting = _presenting.Value;
        string? focusId = _activeFocusId.Value;
        var detail = _detail.Value;
        var enabledCh = _enabledChannels.Value;

        ControlCenterFocusMode? activeFocus = null;
        for (int i = 0; i < modes.Count; i++)
        {
            if (string.Equals(modes[i].Id, focusId, StringComparison.Ordinal)) { activeFocus = modes[i]; break; }
        }

        var volSlider = BuildVerticalBar(
            tokens,
            _volRef,
            "Volume",
            FormattableString.Invariant($"{volume}%"),
            volume / 100f,
            ArcIcons.Volume2,
            "arc-control-center-volume",
            e => { _draggingVol = true; UpdateSliderFromPointer(_volRef, e, 0, 100, _volume); },
            e => { if (_draggingVol) UpdateSliderFromPointer(_volRef, e, 0, 100, _volume); },
            () => _draggingVol = false);

        var txtSlider = BuildVerticalBar(
            tokens,
            _txtRef,
            "Text",
            FormattableString.Invariant($"{textSize}%"),
            (textSize - 75) / 75f,
            ArcIcons.SlidersHorizontal,
            "arc-control-center-text-size",
            e => { _draggingTxt = true; UpdateSliderFromPointer(_txtRef, e, 75, 150, _textSize); },
            e => { if (_draggingTxt) UpdateSliderFromPointer(_txtRef, e, 75, 150, _textSize); },
            () => _draggingTxt = false);

        var focusTile = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "flex items-center justify-between gap-2 rounded-panel border px-3.5 py-3 text-left transition-colors cursor-pointer",
                activeFocus is not null
                    ? "border-accent bg-accent text-accent-foreground"
                    : "border-border bg-surface-raised text-foreground hover:bg-surface-muted"),
            OnClick = _ => _detail.Value = detail == ControlCenterDetail.Focus ? ControlCenterDetail.None : ControlCenterDetail.Focus,
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Moon, "size-4"),
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText(activeFocus?.Label ?? "Focus") { Class = "text-xs font-semibold" },
                                new UIText(activeFocus is not null
                                    ? FormattableString.Invariant($"{activeFocus.DefaultMinutes} min session")
                                    : "Tap to pick mode")
                                {
                                    Class = "text-[10px] opacity-80",
                                },
                            ],
                        },
                    ],
                },
                ArcSpecialParts.Glyph(detail == ControlCenterDetail.Focus ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5 opacity-80"),
            ],
        };
        focusTile.Attributes["type"] = "button";
        focusTile.Attributes["data-slot"] = "arc-control-center-focus";

        var notifTile = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "flex items-center justify-between gap-2 rounded-panel border px-3.5 py-3 text-left transition-colors cursor-pointer",
                notifOn
                    ? "border-border bg-surface-raised text-foreground hover:bg-surface-muted"
                    : "border-warning/40 bg-warning-subtle text-foreground"),
            OnClick = _ =>
            {
                _notificationsOn.Value = !notifOn;
                NotifyState();
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        ArcSpecialParts.Glyph(notifOn ? ArcIcons.Bell : ArcIcons.BellOff, "size-4 text-accent"),
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText("Notifications") { Class = "text-xs font-semibold" },
                                new UIText(notifOn ? FormattableString.Invariant($"{enabledCh.Count} active") : "Silenced") { Class = "text-[10px] text-muted" },
                            ],
                        },
                    ],
                },
                new UIButton
                {
                    Class = "rounded-control px-1.5 py-0.5 text-[10px] font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        _detail.Value = detail == ControlCenterDetail.Notifications ? ControlCenterDetail.None : ControlCenterDetail.Notifications;
                    },
                    Children = [new UIText("Channels")],
                },
            ],
        };
        notifTile.Attributes["type"] = "button";
        notifTile.Attributes["data-slot"] = "arc-control-center-notifications";

        var presentTile = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "flex items-center justify-between gap-2 rounded-panel border px-3.5 py-3 text-left transition-colors cursor-pointer",
                presenting
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border bg-surface-raised text-foreground hover:bg-surface-muted"),
            OnClick = _ =>
            {
                _presenting.Value = !presenting;
                NotifyState();
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Monitor, "size-4"),
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText("Presenting") { Class = "text-xs font-semibold" },
                                new UIText(presenting ? "Mirroring & hiding alerts" : "Off") { Class = "text-[10px] opacity-80" },
                            ],
                        },
                    ],
                },
                new Span(presenting ? "ON" : "OFF") { Class = "rounded-pill bg-surface px-2 py-0.5 text-[10px] font-bold" },
            ],
        };
        presentTile.Attributes["type"] = "button";
        presentTile.Attributes["data-slot"] = "arc-control-center-presenting";

        var rootChildren = new NodeList(3)
        {
            new Div
            {
                Class = "flex items-center justify-between",
                Children =
                [
                    new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                    new Div
                    {
                        Class = "flex items-center gap-2 text-muted",
                        Children =
                        [
                            ArcSpecialParts.Glyph(ArcIcons.Wifi, "size-3.5"),
                            ArcSpecialParts.Glyph(ArcIcons.Battery, "size-3.5"),
                        ],
                    },
                ],
            },
            new Div
            {
                Class = "grid grid-cols-[1fr_auto] gap-3",
                Children =
                [
                    new Div { Class = "flex flex-col gap-2.5", Children = [focusTile, notifTile, presentTile] },
                    new Div { Class = "flex items-stretch gap-2.5", Children = [volSlider, txtSlider] },
                ],
            },
        };

        if (detail == ControlCenterDetail.Focus)
        {
            var modeButtons = new NodeList(modes.Count);
            for (int i = 0; i < modes.Count; i++)
            {
                var m = modes[i];
                bool sel = string.Equals(m.Id, focusId, StringComparison.Ordinal);
                var btn = new UIButton
                {
                    Key = m.Id,
                    Class = ArcSpecialParts.Cn(
                        "flex items-center justify-between rounded-control border px-3 py-2 text-left text-xs transition-colors cursor-pointer",
                        sel ? "border-accent bg-accent-subtle text-accent font-semibold" : "border-border-subtle bg-surface text-foreground hover:bg-surface-muted"),
                    OnClick = _ =>
                    {
                        _activeFocusId.Value = sel ? null : m.Id;
                        NotifyState();
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText(m.Label) { Class = "font-semibold" },
                                new UIText(m.Description) { Class = "text-[11px] text-secondary" },
                            ],
                        },
                        new Span(FormattableString.Invariant($"{m.DefaultMinutes}m")) { Class = "tabular-nums text-[11px] text-muted" },
                    ],
                };
                btn.Attributes["type"] = "button";
                modeButtons.Add(btn);
            }
            rootChildren.Add(new Div
            {
                Class = "flex flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-3",
                Children = modeButtons,
            });
        }
        else if (detail == ControlCenterDetail.Notifications)
        {
            var chNodes = new NodeList(channels.Count);
            for (int i = 0; i < channels.Count; i++)
            {
                var ch = channels[i];
                bool on = enabledCh.Contains(ch.Id);
                var btn = new UIButton
                {
                    Key = ch.Id,
                    Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface px-3 py-2 text-left text-xs hover:bg-surface-muted cursor-pointer",
                    OnClick = _ =>
                    {
                        var next = new HashSet<string>(enabledCh, StringComparer.Ordinal);
                        if (next.Contains(ch.Id)) next.Remove(ch.Id);
                        else next.Add(ch.Id);
                        _enabledChannels.Value = next;
                        NotifyState();
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new UIText(ch.Label) { Class = "font-semibold text-foreground" },
                                new UIText(ch.Description) { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Span(on ? "On" : "Off")
                        {
                            Class = ArcSpecialParts.Cn(
                                "rounded-pill px-2 py-0.5 text-[10px] font-semibold",
                                on ? "bg-accent text-accent-foreground" : "bg-surface-muted text-muted"),
                        },
                    ],
                };
                btn.Attributes["type"] = "button";
                chNodes.Add(btn);
            }
            rootChildren.Add(new Div
            {
                Class = "flex flex-col gap-1.5 rounded-panel border border-border bg-surface-raised p-3",
                Children = chNodes,
            });
        }

        return ArcSpecialParts.Style(
            new Div { Children = rootChildren },
            "arc-control-center",
            "flex w-full max-w-md flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private static Node BuildVerticalBar(
        ArcDesignTokens tokens,
        Ref<Element> barRef,
        string label,
        string readout,
        float normFill,
        AwAUI.Svg.SvgDocument icon,
        string slot,
        Action<PointerEvent> onDown,
        Action<PointerEvent> onMove,
        Action onUp)
    {
        float clamped = Math.Clamp(normFill, 0f, 1f);
        var canvas = new PaintSurface((dc, rect) =>
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), 14f), tokens.SurfaceMuted);
            float fillH = rect.Height * clamped;
            if (fillH > 1f)
            {
                dc.Save();
                dc.ClipRoundRect(new RoundRect(new Rect(0f, 0f, rect.Width, rect.Height), 14f));
                dc.FillRect(new Rect(0f, rect.Height - fillH, rect.Width, fillH), tokens.Accent);
                dc.Restore();
            }
        })
        {
            Width = 56f,
            Height = 168f,
            Class = "pointer-events-none h-full w-full",
        };

        var bar = new Div
        {
            Ref = barRef,
            Class = "relative flex h-[168px] w-14 flex-col items-center justify-end overflow-hidden rounded-panel border border-border cursor-ns-resize select-none",
            OnPointerDown = onDown,
            OnPointerMove = onMove,
            OnPointerUp = _ => onUp(),
            OnPointerLeave = _ => onUp(),
            Children =
            [
                canvas,
                new Div
                {
                    Class = "pointer-events-none absolute bottom-2.5 flex flex-col items-center gap-0.5 text-accent-foreground",
                    Children =
                    [
                        ArcSpecialParts.Glyph(icon, "size-4"),
                        new UIText(readout) { Class = "text-[10px] font-bold tabular-nums" },
                    ],
                },
                new UIText(label)
                {
                    Class = "pointer-events-none absolute top-2 text-[9px] font-semibold uppercase tracking-wider text-secondary",
                },
            ],
        };
        bar.Attributes["data-slot"] = slot;
        return bar;
    }
}
