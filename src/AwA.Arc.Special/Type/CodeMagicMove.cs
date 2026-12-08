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

/// <summary>One code snapshot step inside <see cref="CodeMagicMove"/>.</summary>
public sealed record CodeMagicMoveStep(
    string Title,
    string FileName,
    string Code,
    string? Caption = null);

/// <summary>
/// Step-by-step animated code morph viewer: highlights added and unchanged lines across refactors,
/// tracks +/- diff counts, and supports auto-play, pause, step dots, and keyboard arrow navigation.
/// </summary>
public sealed partial class CodeMagicMove : Component
{
    private static readonly IReadOnlyList<CodeMagicMoveStep> s_defaultSteps =
    [
        new(
            "1. Naive fetch",
            "WeatherService.cs",
            "public async Task<string> LoadAsync(string city)\n{\n    var raw = await http.GetStringAsync(city);\n    return raw;\n}",
            "Direct call with no caching or cancellation."),
        new(
            "2. Add cache lookup",
            "WeatherService.cs",
            "public async Task<string> LoadAsync(string city, CancellationToken ct)\n{\n    if (cache.TryGetValue(city, out var hit)) return hit;\n    var raw = await http.GetStringAsync(city, ct);\n    cache[city] = raw;\n    return raw;\n}",
            "Fast-path memory cache with cooperative cancellation."),
        new(
            "3. Guard & telemetry",
            "WeatherService.cs",
            "public async Task<string> LoadAsync(string city, CancellationToken ct)\n{\n    ArgumentException.ThrowIfNullOrWhiteSpace(city);\n    if (cache.TryGetValue(city, out var hit)) return hit;\n    using var span = meter.StartFetch(city);\n    var raw = await http.GetStringAsync(city, ct);\n    cache[city] = raw;\n    return raw;\n}",
            "Production-ready validation and tracing span."),
    ];

    private readonly State<int> _index = new(0);
    private readonly State<int> _prevIndex = new(0);
    private readonly State<bool> _playing = new(false);

    private IDisposable? _timer;
    private bool _initialized;

    public string Label { get; set; } = "Code Magic Move";
    public string Language { get; set; } = "csharp";
    public IReadOnlyList<CodeMagicMoveStep>? Steps { get; set; }
    public int? Value { get; set; }
    public bool AutoPlay { get; set; }
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(2.6);
    public Action<int, CodeMagicMoveStep>? OnValueChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        var period = Interval.TotalMilliseconds >= 400 ? Interval : TimeSpan.FromSeconds(2.6);

        void ScheduleNext() => _timer = clock.Schedule(period, OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted || !_playing.Peek()) return;
            var steps = Steps is { Count: > 0 } ? Steps : s_defaultSteps;
            int cur = Value ?? _index.Peek();
            int next = (cur + 1) % steps.Count;
            StepTo(next, steps);
            if (_playing.Peek()) ScheduleNext();
        }

        ScheduleNext();
    }

    private void StepTo(int next, IReadOnlyList<CodeMagicMoveStep> steps)
    {
        int clamped = Math.Clamp(next, 0, steps.Count - 1);
        int cur = Value ?? _index.Peek();
        _prevIndex.Value = cur;
        _index.Value = clamped;
        OnValueChanged?.Invoke(clamped, steps[clamped]);
    }

    protected override Node Build()
    {
        var steps = Steps is { Count: > 0 } ? Steps : s_defaultSteps;
        int idx = Math.Clamp(Value ?? _index.Value, 0, steps.Count - 1);
        int prevIdx = Math.Clamp(_prevIndex.Value, 0, steps.Count - 1);
        bool playing = _playing.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                if (AutoPlay)
                {
                    _playing.Value = true;
                    EnsureTimer();
                }
            }
            return null;
        });

        UseEffect(() =>
        {
            if (playing) EnsureTimer();
            else StopTimer();
            return null;
        }, playing);

        var curStep = steps[idx];
        var prevStep = steps[prevIdx];
        var curLines = curStep.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var prevLines = prevStep.Code.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var prevSet = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < prevLines.Length; i++) prevSet.Add(prevLines[i].Trim());

        var curSet = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < curLines.Length; i++) curSet.Add(curLines[i].Trim());

        int addedCount = 0;
        int removedCount = 0;
        if (idx != prevIdx)
        {
            for (int i = 0; i < curLines.Length; i++)
            {
                if (!prevSet.Contains(curLines[i].Trim())) addedCount++;
            }
            for (int i = 0; i < prevLines.Length; i++)
            {
                if (!curSet.Contains(prevLines[i].Trim())) removedCount++;
            }
        }

        var codeRows = new NodeList(curLines.Length);
        for (int i = 0; i < curLines.Length; i++)
        {
            string line = curLines[i];
            bool isAdded = idx != prevIdx && !prevSet.Contains(line.Trim());
            codeRows.Add(new Div
            {
                Key = FormattableString.Invariant($"ln-{idx}-{i}"),
                Class = ArcSpecialParts.Cn(
                    "flex items-start gap-3 px-3 py-0.5 font-mono text-xs leading-6",
                    isAdded ? "bg-success-subtle/70 text-foreground" : "text-secondary"),
                Children =
                [
                    new Span((i + 1).ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "w-5 shrink-0 select-none text-right text-[10px] tabular-nums text-muted",
                    },
                    new Span(isAdded ? "+" : " ")
                    {
                        Class = ArcSpecialParts.Cn("w-3 shrink-0 select-none font-bold", isAdded ? "text-success" : "text-transparent"),
                    },
                    new UIText(string.IsNullOrEmpty(line) ? " " : line) { Class = "whitespace-pre" },
                ],
            });
        }

        var stepDots = new NodeList(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            int targetIdx = i;
            bool active = i == idx;
            var dotBtn = new UIButton
            {
                Key = "step-" + i.ToString(CultureInfo.InvariantCulture),
                Class = ArcSpecialParts.Cn(
                    "rounded-pill border px-2.5 py-1 text-[11px] font-medium transition-colors cursor-pointer",
                    active ? "border-accent bg-accent text-accent-foreground" : "border-border bg-surface text-secondary hover:bg-surface-muted"),
                OnClick = _ => StepTo(targetIdx, steps),
                Children = [new UIText(steps[i].Title)],
            };
            dotBtn.Attributes["type"] = "button";
            dotBtn.Attributes["data-slot"] = "arc-code-magic-move-step";
            stepDots.Add(dotBtn);
        }

        var playBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => _playing.Value = !playing,
            Children =
            [
                ArcSpecialParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-3 text-accent"),
                new UIText(playing ? "Pause" : "Play"),
            ],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-code-magic-move-play";

        var prevBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted cursor-pointer",
            OnClick = _ => StepTo((idx - 1 + steps.Count) % steps.Count, steps),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-3.5")],
        };
        prevBtn.Attributes["type"] = "button";

        var nextBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted cursor-pointer",
            OnClick = _ => StepTo((idx + 1) % steps.Count, steps),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-3.5")],
        };
        nextBtn.Attributes["type"] = "button";

        var root = new Div
        {
            TabIndex = 0,
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    StepTo((idx + 1) % steps.Count, steps);
                }
                else if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    StepTo((idx - 1 + steps.Count) % steps.Count, steps);
                }
            },
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle px-4 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                ArcSpecialParts.Glyph(ArcIcons.Code, "size-3.5 text-accent"),
                                new UIText(curStep.FileName) { Class = "font-mono text-xs font-semibold text-foreground" },
                                new Span(Language) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium text-muted" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 text-[11px] font-mono tabular-nums",
                            Children =
                            [
                                new Span(FormattableString.Invariant($"+{addedCount}")) { Class = "text-success font-semibold" },
                                new Span(FormattableString.Invariant($"-{removedCount}")) { Class = "text-danger font-semibold" },
                                playBtn,
                                prevBtn,
                                nextBtn,
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "overflow-x-auto bg-surface-raised py-2.5",
                    Children = codeRows,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle px-4 py-2.5",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = stepDots },
                        new UIText(curStep.Caption ?? Label) { Class = "text-[11px] text-muted" },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-code-magic-move",
            "flex w-full max-w-2xl flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }
}
