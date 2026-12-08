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

/// <summary>Kind of line rendered inside <see cref="TypewriterTerminal"/>.</summary>
public enum TypewriterTerminalLineKind
{
    Command,
    Output,
}

/// <summary>Semantic color tone of an output line in <see cref="TypewriterTerminal"/>.</summary>
public enum TypewriterTerminalTone
{
    Default,
    Muted,
    Accent,
    Success,
    Warning,
    Danger,
}

/// <summary>One scripted line played by <see cref="TypewriterTerminal"/>.</summary>
public sealed record TypewriterTerminalLine(
    string Text,
    TypewriterTerminalLineKind Kind = TypewriterTerminalLineKind.Output,
    TypewriterTerminalTone Tone = TypewriterTerminalTone.Default);

/// <summary>
/// Scripted terminal window that types commands character-by-character with natural cadence,
/// streams styled output lines, blinks a block caret while waiting, and offers Play/Pause/Replay.
/// </summary>
public sealed partial class TypewriterTerminal : Component
{
    private static readonly IReadOnlyList<TypewriterTerminalLine> s_defaultLines =
    [
        new("dotnet new awaui -n StudioApp", TypewriterTerminalLineKind.Command),
        new("  Creating AwAUI + Arc template in ./StudioApp", TypewriterTerminalLineKind.Output, TypewriterTerminalTone.Muted),
        new("  Restored AwA.Arc.Special (1.0.0) in 0.4s", TypewriterTerminalLineKind.Output, TypewriterTerminalTone.Accent),
        new("dotnet run --project StudioApp", TypewriterTerminalLineKind.Command),
        new("  Compiled AOT shaders · 60fps spring clock ready", TypewriterTerminalLineKind.Output, TypewriterTerminalTone.Default),
        new("  Listening on https://localhost:5288 — ready!", TypewriterTerminalLineKind.Output, TypewriterTerminalTone.Success),
    ];

    private readonly State<int> _lineIndex = new(0);
    private readonly State<int> _charIndex = new(0);
    private readonly State<bool> _playing = new(true);
    private readonly State<bool> _finished = new(false);
    private readonly State<bool> _caretOn = new(true);

    private IDisposable? _timer;
    private bool _initialized;

    public string Title { get; set; } = "studio — zsh";
    public string Prompt { get; set; } = "$";
    public IReadOnlyList<TypewriterTerminalLine>? Lines { get; set; }
    public double TypingSpeed { get; set; } = 1.0;
    public bool AutoPlay { get; set; } = true;
    public bool IsLooping { get; set; }
    public bool ShowsReplay { get; set; } = true;
    public string ReplayText { get; set; } = "Replay";
    public Action<int, TypewriterTerminalLine>? OnLineCompleted { get; set; }
    public Action? OnCompleted { get; set; }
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

    public void Replay()
    {
        StopTimer();
        _lineIndex.Value = 0;
        _charIndex.Value = 0;
        _finished.Value = false;
        _playing.Value = true;
        EnsureTimer();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        void Schedule(TimeSpan delay) => _timer = clock.Schedule(delay, OnStep);

        void OnStep()
        {
            _timer = null;
            if (!IsMounted) return;
            var lines = Lines is { Count: > 0 } ? Lines : s_defaultLines;

            if (!_playing.Peek() || _finished.Peek())
            {
                _caretOn.Value = !_caretOn.Peek();
                Schedule(TimeSpan.FromMilliseconds(520));
                return;
            }

            int li = _lineIndex.Peek();
            int ci = _charIndex.Peek();
            if (li >= lines.Count)
            {
                _finished.Value = true;
                OnCompleted?.Invoke();
                if (IsLooping)
                {
                    Schedule(TimeSpan.FromMilliseconds(1600));
                    _lineIndex.Value = 0;
                    _charIndex.Value = 0;
                    _finished.Value = false;
                }
                else
                {
                    Schedule(TimeSpan.FromMilliseconds(520));
                }
                return;
            }

            var line = lines[li];
            double speed = Math.Clamp(TypingSpeed, 0.25, 4.0);

            if (line.Kind == TypewriterTerminalLineKind.Command)
            {
                if (ci < line.Text.Length)
                {
                    _charIndex.Value = ci + 1;
                    _caretOn.Value = true;
                    // Uneven human typing cadence
                    int jitter = ((ci * 37 + li * 13) % 38);
                    Schedule(TimeSpan.FromMilliseconds((34 + jitter) / speed));
                    return;
                }

                // Command finished — advance to next line after short pause
                OnLineCompleted?.Invoke(li, line);
                _lineIndex.Value = li + 1;
                _charIndex.Value = 0;
                Schedule(TimeSpan.FromMilliseconds(360 / speed));
                return;
            }

            // Output line appears whole
            OnLineCompleted?.Invoke(li, line);
            _lineIndex.Value = li + 1;
            _charIndex.Value = 0;
            Schedule(TimeSpan.FromMilliseconds(260 / speed));
        }

        Schedule(TimeSpan.FromMilliseconds(120));
    }

    protected override Node Build()
    {
        var lines = Lines is { Count: > 0 } ? Lines : s_defaultLines;
        int curLine = _lineIndex.Value;
        int curChar = _charIndex.Value;
        bool playing = _playing.Value;
        bool finished = _finished.Value;
        bool caretOn = _caretOn.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
                if (!fullMotion)
                {
                    _lineIndex.Value = lines.Count;
                    _finished.Value = true;
                    _playing.Value = false;
                }
                else
                {
                    _playing.Value = AutoPlay;
                    EnsureTimer();
                }
            }
            return null;
        });

        var renderedLines = new NodeList(lines.Count + 1);
        int visibleEnd = Math.Min(curLine, lines.Count);
        for (int i = 0; i < visibleEnd; i++)
        {
            renderedLines.Add(RenderLine(lines[i], lines[i].Text, false, i));
        }
        if (curLine < lines.Count)
        {
            var active = lines[curLine];
            string slice = active.Kind == TypewriterTerminalLineKind.Command
                ? active.Text[..Math.Clamp(curChar, 0, active.Text.Length)]
                : "";
            if (active.Kind == TypewriterTerminalLineKind.Command || !string.IsNullOrEmpty(slice))
            {
                renderedLines.Add(RenderLine(active, slice, caretOn, curLine));
            }
        }
        else
        {
            renderedLines.Add(new Div
            {
                Class = "flex items-center gap-2 font-mono text-xs leading-6 text-slate-300",
                Children =
                [
                    new Span(Prompt) { Class = "font-bold text-emerald-400" },
                    new Span
                    {
                        Class = ArcSpecialParts.Cn("inline-block h-3.5 w-2 bg-emerald-400", caretOn ? "opacity-100" : "opacity-15"),
                    },
                ],
            });
        }

        var controls = new NodeList(2);
        var playBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-control border border-white/15 bg-white/5 px-2 py-0.5 text-[11px] font-medium text-slate-200 hover:bg-white/15 cursor-pointer",
            OnClick = _ =>
            {
                if (finished) Replay();
                else _playing.Value = !playing;
            },
            Children =
            [
                ArcSpecialParts.Glyph(playing && !finished ? ArcIcons.Pause : ArcIcons.Play, "size-3"),
                new UIText(playing && !finished ? "Pause" : "Play"),
            ],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-typewriter-terminal-play";
        controls.Add(playBtn);

        if (ShowsReplay)
        {
            var replayBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-white/15 bg-white/5 px-2 py-0.5 text-[11px] font-medium text-slate-200 hover:bg-white/15 cursor-pointer",
                OnClick = _ => Replay(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText(ReplayText)],
            };
            replayBtn.Attributes["type"] = "button";
            replayBtn.Attributes["data-slot"] = "arc-typewriter-terminal-replay";
            controls.Add(replayBtn);
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 border-b border-white/10 bg-white/5 px-3.5 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5",
                                        Children =
                                        [
                                            new Span { Class = "size-2.5 rounded-pill bg-rose-400/80" },
                                            new Span { Class = "size-2.5 rounded-pill bg-amber-400/80" },
                                            new Span { Class = "size-2.5 rounded-pill bg-emerald-400/80" },
                                        ],
                                    },
                                    ArcSpecialParts.Glyph(ArcIcons.Terminal, "ml-1 size-3.5 text-slate-400"),
                                    new UIText(Title) { Class = "font-mono text-[11px] font-medium text-slate-300" },
                                ],
                            },
                            new Div { Class = "flex items-center gap-1.5", Children = controls },
                        ],
                    },
                    new Div
                    {
                        Class = "flex min-h-[168px] flex-col gap-0.5 p-4",
                        Children = renderedLines,
                    },
                ],
            },
            "arc-typewriter-terminal",
            "flex w-full max-w-2xl flex-col overflow-hidden rounded-surface border border-border bg-[#111318] text-slate-100 shadow-raised",
            Class,
            Rest);
    }

    private Node RenderLine(TypewriterTerminalLine line, string text, bool showCaret, int index)
    {
        if (line.Kind == TypewriterTerminalLineKind.Command)
        {
            var rowChildren = new NodeList(3)
            {
                new Span(Prompt) { Class = "select-none font-bold text-emerald-400" },
                new UIText(text) { Class = "text-slate-100" },
            };
            if (showCaret)
            {
                rowChildren.Add(new Span { Class = "inline-block h-3.5 w-2 bg-emerald-400" });
            }
            return new Div
            {
                Key = "line-" + index.ToString(CultureInfo.InvariantCulture),
                Class = "flex items-center gap-2 font-mono text-xs leading-6",
                Children = rowChildren,
            };
        }

        string toneCls = line.Tone switch
        {
            TypewriterTerminalTone.Muted => "text-slate-400",
            TypewriterTerminalTone.Accent => "text-sky-400",
            TypewriterTerminalTone.Success => "text-emerald-400 font-semibold",
            TypewriterTerminalTone.Warning => "text-amber-300",
            TypewriterTerminalTone.Danger => "text-rose-400",
            _ => "text-slate-200",
        };

        return new Div
        {
            Key = "line-" + index.ToString(CultureInfo.InvariantCulture),
            Class = ArcSpecialParts.Cn("font-mono text-xs leading-6 whitespace-pre-wrap", toneCls),
            Children = [new UIText(text)],
        };
    }
}
