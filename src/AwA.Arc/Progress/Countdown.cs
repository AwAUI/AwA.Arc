using System;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Live clock-driven countdown timer rendering crisp tabular time cards with optional Start/Pause/Reset controls.</summary>
public sealed partial class Countdown : Component
{
    private readonly State<long> _remainingMs;
    private readonly State<bool> _running;
    private IDisposable? _tickHandle;
    private TimeSpan _lastTickAt;
    private bool _completedFired;
    private bool _durationSynced;

    public Countdown()
    {
        _remainingMs = new State<long>(() => ClampMs(Duration));
        _running = new State<bool>(() => AutoStart);
    }

    /// <summary>Initial duration to count down from (default 1 minute).</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Whether the countdown starts running automatically on mount (default true).</summary>
    public bool AutoStart { get; set; } = true;

    /// <summary>When true, displays Start/Pause and Reset action buttons beneath the timer.</summary>
    public bool ShowControls { get; set; }

    /// <summary>Invoked once when the countdown reaches zero.</summary>
    public Action? OnCompleted { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    protected override Node Build()
    {
        long remainingMs = _remainingMs.Value;
        bool isRunning = _running.Value;

        UseEffect(() =>
        {
            if (!_durationSynced)
            {
                _durationSynced = true;
                return null;
            }
            CancelTick();
            _completedFired = false;
            _remainingMs.Value = ClampMs(Duration);
            _running.Value = AutoStart;
            return null;
        }, Duration);

        UseEffect(() =>
        {
            CancelTick();
            if (!isRunning || _remainingMs.Peek() <= 0)
            {
                return null;
            }

            var clock = Root?.Clock;
            if (clock is null)
            {
                return null;
            }

            _lastTickAt = clock.Now;
            ScheduleNextTick(clock, _remainingMs.Peek());
            return CancelTick;
        }, isRunning, Duration);

        var totalSeconds = (long)Math.Ceiling(Math.Max(0L, remainingMs) / 1000.0);
        var ts = TimeSpan.FromSeconds(totalSeconds);
        int hours = (int)ts.TotalHours;
        int minutes = ts.Minutes;
        int seconds = ts.Seconds;
        bool showHours = Duration.TotalHours >= 1 || hours > 0;

        bool useRolling = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        var cards = new NodeList();
        if (showHours)
        {
            cards.Add(BuildSegment(hours.ToString("00", CultureInfo.InvariantCulture), "HRS", useRolling));
            cards.Add(BuildSeparator());
        }
        cards.Add(BuildSegment(minutes.ToString("00", CultureInfo.InvariantCulture), "MIN", useRolling));
        cards.Add(BuildSeparator());
        cards.Add(BuildSegment(seconds.ToString("00", CultureInfo.InvariantCulture), "SEC", useRolling));

        var rootChildren = new NodeList
        {
            new Div
            {
                Role = Role.Status,
                Class = "inline-flex items-center gap-2",
                Children = cards,
            },
        };

        if (ShowControls)
        {
            var toggleButton = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-pill bg-accent px-3.5 text-xs font-semibold text-accent-foreground hover:bg-accent-strong transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => ToggleRunning(),
                Children =
                [
                    ArcParts.Glyph(isRunning ? ArcIcons.Pause : ArcIcons.Play, "size-3.5 pointer-events-none"),
                    new UIText(isRunning ? "Pause" : "Start"),
                ],
            };
            toggleButton.Attributes["type"] = "button";

            var resetButton = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3.5 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => ResetTimer(),
                Children =
                [
                    ArcParts.Glyph(ArcIcons.RotateCcw, "size-3.5 pointer-events-none"),
                    new UIText("Reset"),
                ],
            };
            resetButton.Attributes["type"] = "button";

            rootChildren.Add(new Div
            {
                Class = "flex items-center gap-2",
                Children = [toggleButton, resetButton],
            });
        }

        var root = new Div
        {
            Class = ArcParts.Cn("inline-flex flex-col items-center gap-3", Class),
            Children = rootChildren,
        };
        root.Attributes["data-slot"] = "arc-countdown";
        root.Attributes["data-running"] = isRunning ? "true" : "false";
        return root;
    }

    private bool _unmounted;

    protected override void OnMount() => _unmounted = false;

    protected override void OnUnmount()
    {
        _unmounted = true;
        CancelTick();
    }

    private void ToggleRunning()
    {
        if (!_running.Peek() && _remainingMs.Peek() <= 0)
        {
            _completedFired = false;
            _remainingMs.Value = ClampMs(Duration);
        }
        _running.Update(v => !v);
    }

    private void ResetTimer()
    {
        CancelTick();
        _completedFired = false;
        _remainingMs.Value = ClampMs(Duration);
        _running.Value = false;
    }

    private void ScheduleNextTick(UIClock clock, long currentRemainingMs)
    {
        long delayMs = Math.Clamp(currentRemainingMs, 50L, 1000L);
        _tickHandle = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
        {
            _tickHandle = null;
            if (_unmounted || !IsMounted || !_running.Peek())
            {
                return;
            }

            var now = clock.Now;
            long elapsedMs = (long)Math.Round(Math.Max(0, (now - _lastTickAt).TotalMilliseconds));
            if (elapsedMs <= 0)
            {
                elapsedMs = delayMs;
            }
            _lastTickAt = now;

            long next = Math.Max(0L, _remainingMs.Peek() - elapsedMs);
            _remainingMs.Value = next;
            if (next <= 0)
            {
                _running.Value = false;
                if (!_completedFired)
                {
                    _completedFired = true;
                    OnCompleted?.Invoke();
                }
                return;
            }

            ScheduleNextTick(clock, next);
        });
    }

    private void CancelTick()
    {
        var handle = _tickHandle;
        _tickHandle = null;
        handle?.Dispose();
    }

    private static long ClampMs(TimeSpan duration)
        => Math.Max(0L, (long)Math.Ceiling(duration.TotalMilliseconds));

    private static Node BuildSegment(string digits, string unit, bool useRolling)
    {
        var children = new NodeList(3);
        if (useRolling)
        {
            children.Add(new Span
            {
                Class = "sr-only",
                Children = [new UIText(digits)],
            });

            var rolling = new Span
            {
                Class = "inline-flex items-baseline",
                Children =
                [
                    new ArcRollingDigits
                    {
                        Text = digits,
                        Class = "text-2xl font-bold leading-none tracking-tight text-foreground tabular-nums",
                    },
                ],
            };
            rolling.Attributes["aria-hidden"] = "true";
            children.Add(rolling);
        }
        else
        {
            children.Add(new UIText(digits)
            {
                Class = "text-2xl font-bold leading-none tracking-tight text-foreground tabular-nums",
            });
        }

        children.Add(new UIText(unit) { Class = "mt-1 text-[10px] font-semibold tracking-wider text-muted" });

        var card = new Div
        {
            Class = "relative flex min-w-[60px] flex-col items-center justify-center rounded-control border border-border bg-surface px-3 py-2 shadow-resting",
            Children = children,
        };
        card.Attributes["data-slot"] = "arc-countdown-segment";
        return card;
    }

    private static Node BuildSeparator()
        => new UIText(":") { Class = "text-xl font-semibold text-muted select-none pb-3" };
}
