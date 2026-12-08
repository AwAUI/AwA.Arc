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

/// <summary>Reason an <see cref="UndoToast"/> closed.</summary>
public enum UndoToastCloseReason
{
    Timeout,
    Undone,
    Dismissed,
    Programmatic,
}

/// <summary>
/// Floating undo toast with a live SVG/vector countdown ring, pause-on-hover, keyboard Ctrl/Cmd+Z undo,
/// and instant reopen trigger when closed so demos remain interactive out of the box.
/// </summary>
public sealed partial class UndoToast : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_ringBgStroke = new(2.2f, StrokeCap.Round);
    private static readonly Stroke s_ringFgStroke = new(2.2f, StrokeCap.Round);

    private readonly State<bool> _open = new(true);
    private readonly State<bool> _paused = new(false);
    private readonly State<int> _displaySec = new(5);
    private readonly State<string?> _statusNote = new((string?)null);
    private readonly Ref<Element> _ringRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private bool _initialized;
    private double _remainingSec = 5.0;

    public string Message { get; set; } = "Conversation archived";
    public string UndoText { get; set; } = "Undo";
    public string ReopenText { get; set; } = "Trigger toast";
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(5);
    public bool? IsOpen { get; set; }
    public bool IsCountdownVisible { get; set; } = true;
    public bool IsShortcutEnabled { get; set; } = true;
    public bool AutoStart { get; set; } = true;
    public Action? OnUndo { get; set; }
    public Action<UndoToastCloseReason>? OnClosed { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private double TotalSec => Math.Max(0.5, Duration.TotalSeconds);

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void InvalidateRing() => (_ringRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        if (_paused.Peek() || !(IsOpen ?? _open.Peek())) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.25) dt = FrameDtSec;

            bool isOpen = IsOpen ?? _open.Peek();
            if (!isOpen || _paused.Peek()) return;

            double next = _remainingSec - dt;
            if (next <= 0.0)
            {
                _remainingSec = 0.0;
                _displaySec.Value = 0;
                InvalidateRing();
                CloseInternal(UndoToastCloseReason.Timeout, "Committed after countdown");
                return;
            }
            _remainingSec = next;
            int secs = Math.Max(0, (int)Math.Ceiling(next));
            if (secs != _displaySec.Peek()) _displaySec.Value = secs;
            InvalidateRing();
            ScheduleNext();
        }

        ScheduleNext();
    }

    public void Show()
    {
        _initialized = true;
        _remainingSec = TotalSec;
        _displaySec.Value = Math.Max(0, (int)Math.Ceiling(_remainingSec));
        _statusNote.Value = null;
        _open.Value = true;
        _paused.Value = false;
        if (AutoStart) EnsureTimer();
        InvalidateRing();
    }

    public void Undo()
    {
        CloseInternal(UndoToastCloseReason.Undone, "Action undone");
        OnUndo?.Invoke();
    }

    public void Dismiss()
    {
        CloseInternal(UndoToastCloseReason.Dismissed, "Toast dismissed");
    }

    private void CloseInternal(UndoToastCloseReason reason, string note)
    {
        StopTimer();
        _open.Value = false;
        _statusNote.Value = note;
        OnClosed?.Invoke(reason);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool open = IsOpen ?? _open.Value;
        bool paused = _paused.Value;
        int secs = _displaySec.Value;
        string? note = _statusNote.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _remainingSec = TotalSec;
                int initialSecs = Math.Max(0, (int)Math.Ceiling(_remainingSec));
                if (_displaySec.Peek() != initialSecs) _displaySec.Value = initialSecs;
                if ((IsOpen ?? _open.Peek()) && AutoStart) EnsureTimer();
            }
            return null;
        });

        UseEffect(() =>
        {
            if (open && AutoStart && !paused)
            {
                if (_remainingSec <= 0.05)
                {
                    _remainingSec = TotalSec;
                    _displaySec.Value = Math.Max(0, (int)Math.Ceiling(_remainingSec));
                }
                EnsureTimer();
            }
            else
            {
                StopTimer();
            }
            return null;
        }, open, paused);

        if (!open)
        {
            var reopenBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-3.5 py-1.5 text-xs font-medium text-foreground shadow-resting hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ => Show(),
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5 text-accent"),
                    new UIText(ReopenText),
                ],
            };
            reopenBtn.Attributes["type"] = "button";
            reopenBtn.Attributes["data-slot"] = "arc-undo-toast-reopen";

            return ArcSpecialParts.Style(
                new Div
                {
                    Children =
                    [
                        new UIText(note ?? "Toast closed") { Class = "text-xs text-muted" },
                        reopenBtn,
                    ],
                },
                "arc-undo-toast",
                "inline-flex items-center gap-3 rounded-pill border border-border-subtle bg-surface px-4 py-2 text-foreground shadow-resting",
                Class,
                Rest);
        }

        var ringCanvas = new DrawingSurface(PaintRing)
        {
            Ref = _ringRef,
            Width = 24f,
            Height = 24f,
            Class = "shrink-0",
            Style = "width: 24px; height: 24px;",
        };

        var undoBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-pill bg-accent px-3 py-1 text-xs font-semibold text-accent-foreground hover:opacity-90 transition-opacity cursor-pointer",
            OnClick = _ => Undo(),
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Undo2, "size-3.5"),
                new UIText(UndoText),
            ],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-undo-toast-undo";

        var closeBtn = new UIButton
        {
            Class = "inline-flex size-6 items-center justify-center rounded-pill text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            OnClick = _ => Dismiss(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-3.5")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = "Dismiss";
        closeBtn.Attributes["data-slot"] = "arc-undo-toast-dismiss";

        var children = new NodeList(5);
        if (IsCountdownVisible)
        {
            children.Add(new Div
            {
                Class = "relative flex size-6 items-center justify-center",
                Children =
                [
                    ringCanvas,
                    new Span(secs.ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "pointer-events-none absolute text-[9px] font-semibold tabular-nums text-secondary",
                    },
                ],
            });
        }

        children.Add(new Div
        {
            Class = "flex flex-col",
            Children =
            [
                new UIText(Message) { Class = "text-sm font-medium text-foreground" },
                new UIText(paused ? "Paused on hover" : (IsShortcutEnabled ? "Press Ctrl/Cmd+Z to undo" : "Auto-committing"))
                {
                    Class = "text-[11px] text-muted",
                },
            ],
        });

        children.Add(undoBtn);
        children.Add(closeBtn);

        var root = new Div
        {
            TabIndex = 0,
            OnPointerEnter = _ =>
            {
                _paused.Value = true;
                StopTimer();
                InvalidateRing();
            },
            OnPointerLeave = _ =>
            {
                _paused.Value = false;
                if (AutoStart && (IsOpen ?? _open.Peek())) EnsureTimer();
                InvalidateRing();
            },
            OnKeyDown = e =>
            {
                if (IsShortcutEnabled && e.HasPrimaryModifier && string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase))
                {
                    e.PreventDefault();
                    Undo();
                }
                else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Dismiss();
                }
            },
            Children = children,
        };
        root.Attributes["role"] = "status";
        root.Attributes["data-paused"] = paused ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-undo-toast",
            "inline-flex items-center gap-3 rounded-pill border border-border bg-surface-raised px-3.5 py-2 text-foreground shadow-floating outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private void PaintRing(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        float cx = rect.Width * 0.5f;
        float cy = rect.Height * 0.5f;
        float r = MathF.Min(cx, cy) - 2.5f;
        float frac = (float)Math.Clamp(_remainingSec / TotalSec, 0.0, 1.0);
        bool paused = _paused.Peek();

        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.BorderStrong, s_ringBgStroke);
        if (frac > 0.005f)
        {
            double start = -Math.PI * 0.5;
            double sweep = Math.PI * 2.0 * frac;
            var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, start, sweep, 36);
            dc.StrokePath(arc, paused ? tokens.Warning : tokens.Accent, s_ringFgStroke);
        }
    }
}
