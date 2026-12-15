using System;
using System.Globalization;
using AwAUI.UI;
using StreamMark.AwAUI;
using StreamMark.AwAUI.Rendering;
using StreamMark.Core.Pacing;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

/// <summary>
/// Interactive playground demonstrating StreamMark's 5 streaming text reveal effects
/// (Soft edge, Decode, Pixel trail, Blur in, Rise), 3 pacing units (Letter, Word, Phrase),
/// configurable speed, EN/中文 toggle, and live parameter sliders.
/// </summary>
internal sealed partial class Gallery_StreamRevealPlayground : Component
{
    private const string EnPrompt = "Write the opening of a short story about a lighthouse.";
    private const string EnReply =
        "The lighthouse had not been lit in forty years, yet every night at nine the keeper climbed the stairs. " +
        "He wiped the glass, checked the brass, and watched the dark sea for a ship that never came. " +
        "Tonight, far out, a light answered.";

    private const string ZhPrompt = "写一个关于灯塔的短篇故事开头。";
    private const string ZhReply =
        "这座灯塔已经四十年没有亮过了，但每晚九点，守塔人依然会登上旋转楼梯。" +
        "他擦净玻璃，检查黄铜灯座，望着漆黑的海面等待一艘从未归来的船。" +
        "今晚，在遥远的海平线上，一束光回应了他。";

    private readonly State<StreamRevealKind> _kind = new(StreamRevealKind.SoftEdge);
    private readonly State<StreamRevealUnit> _unit = new(StreamRevealUnit.Letter);
    private readonly State<double> _speed = new(110);
    private readonly State<bool> _isChinese = new(false);
    private readonly State<bool> _loop = new(false);
    private readonly State<bool> _isThinking = new(false);
    private readonly State<bool> _isStreaming = new(false);
    private readonly State<int> _runId = new(0);

    // Soft edge params
    private readonly State<double> _softEdgeChars = new(18);
    private readonly State<double> _softEdgeTint = new(85);
    private readonly State<double> _softEdgeHue = new(140);

    // Decode params
    private readonly State<double> _decodeTail = new(7);
    private readonly State<double> _decodeFlickerMs = new(55);
    private readonly State<double> _decodeStrength = new(55);

    // Pixel trail params
    private readonly State<double> _pixelWidth = new(8);
    private readonly State<double> _pixelSize = new(3);
    private readonly State<double> _pixelTone = new(45);
    private readonly State<double> _pixelParticles = new(2);

    // Blur in params
    private readonly State<double> _blurDurationMs = new(400);
    private readonly State<double> _blurRadius = new(1.5);

    // Rise params
    private readonly State<double> _riseDurationMs = new(500);
    private readonly State<double> _riseDistance = new(2);

    private MarkdownStream? _stream;
    private IDisposable? _phaseTimer;
    private bool _mounted;

    protected override void OnMount()
    {
        _mounted = true;
        StartReplay(withThinkingDelay: false);
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        CancelActive();
    }

    private void CancelActive()
    {
        _phaseTimer?.Dispose();
        _phaseTimer = null;
        if (_stream is not null)
        {
            _stream.Completed -= OnStreamCompleted;
            _stream.Dispose();
            _stream = null;
        }
    }

    private StreamRevealOptions BuildCurrentOptions()
    {
        var unit = _unit.Peek();
        var speed = _speed.Peek();
        return _kind.Peek() switch
        {
            StreamRevealKind.SoftEdge => StreamRevealOptions.SoftEdge(
                edgeChars: (int)Math.Round(_softEdgeChars.Peek()),
                tint: _softEdgeTint.Peek() / 100.0,
                hueDegrees: _softEdgeHue.Peek(),
                unit: unit,
                charsPerSecond: speed),
            StreamRevealKind.Decode => StreamRevealOptions.Decode(
                tailChars: (int)Math.Round(_decodeTail.Peek()),
                flickerInterval: TimeSpan.FromMilliseconds(_decodeFlickerMs.Peek()),
                strength: _decodeStrength.Peek() / 100.0,
                unit: unit,
                charsPerSecond: speed),
            StreamRevealKind.PixelTrail => StreamRevealOptions.PixelTrail(
                widthChars: (int)Math.Round(_pixelWidth.Peek()),
                pixelSize: (float)_pixelSize.Peek(),
                tone: _pixelTone.Peek() / 100.0,
                particlesPerChar: (int)Math.Round(_pixelParticles.Peek()),
                unit: unit,
                charsPerSecond: speed),
            StreamRevealKind.BlurIn => StreamRevealOptions.BlurIn(
                duration: TimeSpan.FromMilliseconds(_blurDurationMs.Peek()),
                blurRadius: (float)_blurRadius.Peek(),
                unit: unit,
                charsPerSecond: speed),
            StreamRevealKind.Rise => StreamRevealOptions.Rise(
                duration: TimeSpan.FromMilliseconds(_riseDurationMs.Peek()),
                distance: (float)_riseDistance.Peek(),
                blurRadius: 1.0f,
                unit: unit,
                charsPerSecond: speed),
            _ => StreamRevealOptions.DefaultFade with { Unit = unit, CharsPerSecond = speed },
        };
    }

    private void SyncLiveRevealOptions()
    {
        if (_stream is { } s)
        {
            s.RevealOptions = BuildCurrentOptions();
        }
    }

    private void StartReplay(bool withThinkingDelay = true)
    {
        CancelActive();
        var nextRun = _runId.Peek() + 1;
        _runId.Value = nextRun;

        if (withThinkingDelay && Root?.Clock is { } clock)
        {
            _isThinking.Value = true;
            _isStreaming.Value = true;
            _phaseTimer = clock.Schedule(TimeSpan.FromMilliseconds(360), () =>
            {
                _phaseTimer = null;
                if (!_mounted || _runId.Peek() != nextRun) return;
                LaunchStream(nextRun);
            });
            return;
        }

        LaunchStream(nextRun);
    }

    private void LaunchStream(int expectedRun)
    {
        if (!_mounted || _runId.Peek() != expectedRun) return;
        var opts = BuildCurrentOptions();
        var stream = new MarkdownStream(
            pacing: null,
            smooth: true,
            reveal: opts)
        {
            ShowCaret = false,
        };
        stream.Completed += OnStreamCompleted;
        _stream = stream;
        _isThinking.Value = false;
        _isStreaming.Value = true;
        _runId.Value = _runId.Peek() + 1;

        var reply = _isChinese.Peek() ? ZhReply : EnReply;
        stream.Push(reply);
        stream.Complete();
    }

    private void OnStreamCompleted()
    {
        if (!_mounted) return;
        _isStreaming.Value = false;
        if (_loop.Peek() && Root?.Clock is { } clock)
        {
            var expected = _runId.Peek();
            _phaseTimer?.Dispose();
            _phaseTimer = clock.Schedule(TimeSpan.FromMilliseconds(950), () =>
            {
                _phaseTimer = null;
                if (!_mounted || !_loop.Peek() || _runId.Peek() != expected) return;
                StartReplay(withThinkingDelay: true);
            });
        }
    }

    private void SelectKind(StreamRevealKind nextKind)
    {
        _kind.Value = nextKind;
        if (nextKind == StreamRevealKind.Rise)
        {
            _unit.Value = StreamRevealUnit.Phrase;
        }
        else if (_unit.Peek() == StreamRevealUnit.Phrase && nextKind is StreamRevealKind.SoftEdge or StreamRevealKind.Decode or StreamRevealKind.PixelTrail)
        {
            _unit.Value = StreamRevealUnit.Letter;
        }
        StartReplay(withThinkingDelay: true);
    }

    private void SelectUnit(StreamRevealUnit nextUnit)
    {
        _unit.Value = nextUnit;
        StartReplay(withThinkingDelay: true);
    }

    private void ToggleLanguage(bool chinese)
    {
        if (_isChinese.Peek() == chinese) return;
        _isChinese.Value = chinese;
        StartReplay(withThinkingDelay: false);
    }

    protected override Node Build()
    {
        var kind = _kind.Value;
        var unit = _unit.Value;
        var speed = _speed.Value;
        var zh = _isChinese.Value;
        var loop = _loop.Value;
        var thinking = _isThinking.Value;
        var streaming = _isStreaming.Value;
        _ = _runId.Value;

        var (title, desc) = DescribeEffect(kind, zh);

        // Top chat preview card
        var langPill = (bool active) => active
            ? "px-2 py-0.5 rounded-pill text-[11px] font-medium bg-surface-raised text-foreground border border-border shadow-xs cursor-pointer"
            : "px-2 py-0.5 rounded-pill text-[11px] font-medium text-muted hover:text-foreground cursor-pointer";

        var previewCard = new Div
        {
            Class = "w-full rounded-2xl border border-border bg-surface p-4 flex flex-col gap-3 shadow-sm",
            Children =
            [
                // Header row with EN / 中文 toggle
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new UIText(zh ? "AI 流式预览" : "Streaming preview")
                        {
                            Class = "text-[11px] font-medium tracking-wide uppercase text-muted",
                        },
                        new Div
                        {
                            Class = "inline-flex items-center gap-0.5 rounded-pill bg-surface-muted p-0.5 border border-border",
                            Children =
                            [
                                new UIButton
                                {
                                    Class = langPill(!zh),
                                    OnClick = _ => ToggleLanguage(false),
                                    Children = [new UIText("EN")],
                                },
                                new UIButton
                                {
                                    Class = langPill(zh),
                                    OnClick = _ => ToggleLanguage(true),
                                    Children = [new UIText("中文")],
                                },
                            ],
                        },
                    ],
                },

                // User prompt bubble aligned right
                new Div
                {
                    Class = "w-full flex justify-end",
                    Children =
                    [
                        new Div
                        {
                            Class = "max-w-[82%] rounded-2xl bg-surface-muted px-3.5 py-2 text-[13px] text-foreground border border-border/60",
                            Children = [new UIText(zh ? ZhPrompt : EnPrompt)],
                        },
                    ],
                },

                // AI streaming response surface (stable height to avoid vertical jump)
                new Div
                {
                    Style = "min-height:92px;",
                    Class = "w-full px-1 py-0.5",
                    Children = thinking
                        ? [
                            new Div
                            {
                                Class = "inline-flex items-center gap-2 text-[13px] text-muted",
                                Children =
                                [
                                    new UIText("✦") { Class = "text-accent-strong" },
                                    new UIText(zh ? "思考中…" : "Thinking…"),
                                ],
                            },
                        ]
                        : _stream is { } activeStream
                            ? [
                                new Markdown
                                {
                                    Key = $"stream-playground-{_runId.Peek()}",
                                    Stream = activeStream,
                                    FontSize = 14.5,
                                    Leading = 1.65,
                                    BlockSpacing = 10,
                                },
                            ]
                            : [],
                },

                // Bottom follow-up bar
                new Div
                {
                    Class = "flex items-center justify-between rounded-pill border border-border bg-surface-muted/60 px-3.5 py-1.5",
                    Children =
                    [
                        new UIText(zh ? "+ 继续追问…" : "+ Ask a follow-up")
                        {
                            Class = "text-[12px] text-muted",
                        },
                        new UIButton
                        {
                            Class = streaming
                                ? "inline-flex size-7 items-center justify-center rounded-pill bg-foreground text-background text-[11px] cursor-pointer"
                                : "inline-flex size-7 items-center justify-center rounded-pill bg-surface-raised border border-border text-secondary hover:text-foreground text-[12px] cursor-pointer",
                            OnClick = _ =>
                            {
                                if (streaming)
                                {
                                    _stream?.Flush();
                                    _isStreaming.Value = false;
                                }
                                else
                                {
                                    StartReplay(withThinkingDelay: true);
                                }
                            },
                            Children = [new UIText(streaming ? "■" : "↑")],
                        },
                    ],
                },
            ],
        };

        // 5-effect tab bar
        var tabClass = (bool active) => active
            ? "flex-1 py-1.5 px-2.5 rounded-control text-[12px] font-medium bg-surface-raised text-foreground border border-border shadow-xs cursor-pointer text-center"
            : "flex-1 py-1.5 px-2.5 rounded-control text-[12px] font-medium text-muted hover:text-foreground cursor-pointer text-center";

        var tabsBar = new Div
        {
            Class = "w-full flex items-center gap-1 rounded-panel bg-surface-muted p-1 border border-border",
            Children =
            [
                new UIButton { Class = tabClass(kind == StreamRevealKind.SoftEdge), OnClick = _ => SelectKind(StreamRevealKind.SoftEdge), Children = [new UIText("Soft edge")] },
                new UIButton { Class = tabClass(kind == StreamRevealKind.Decode), OnClick = _ => SelectKind(StreamRevealKind.Decode), Children = [new UIText("Decode")] },
                new UIButton { Class = tabClass(kind == StreamRevealKind.PixelTrail), OnClick = _ => SelectKind(StreamRevealKind.PixelTrail), Children = [new UIText("Pixel trail")] },
                new UIButton { Class = tabClass(kind == StreamRevealKind.BlurIn), OnClick = _ => SelectKind(StreamRevealKind.BlurIn), Children = [new UIText("Blur in")] },
                new UIButton { Class = tabClass(kind == StreamRevealKind.Rise), OnClick = _ => SelectKind(StreamRevealKind.Rise), Children = [new UIText("Rise")] },
            ],
        };

        // Effect-specific parameter sliders
        var sliders = new NodeList(6);
        switch (kind)
        {
            case StreamRevealKind.SoftEdge:
                sliders.Add(BuildSliderRow("Edge", _softEdgeChars.Value, 4, 36, 1,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} chars",
                    v => { _softEdgeChars.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Tint", _softEdgeTint.Value, 0, 100, 5,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)}%",
                    v => { _softEdgeTint.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Colours", _softEdgeHue.Value, 0, 360, 5,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)}°",
                    v => { _softEdgeHue.Value = v; SyncLiveRevealOptions(); }));
                break;

            case StreamRevealKind.Decode:
                sliders.Add(BuildSliderRow("Tail", _decodeTail.Value, 2, 20, 1,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} chars",
                    v => { _decodeTail.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Flicker", _decodeFlickerMs.Value, 20, 150, 5,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} ms",
                    v => { _decodeFlickerMs.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Strength", _decodeStrength.Value, 10, 100, 5,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)}%",
                    v => { _decodeStrength.Value = v; SyncLiveRevealOptions(); }));
                break;

            case StreamRevealKind.PixelTrail:
                sliders.Add(BuildSliderRow("Width", _pixelWidth.Value, 2, 20, 1,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} chars",
                    v => { _pixelWidth.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Pixel", _pixelSize.Value, 1, 6, 0.5,
                    v => $"{v.ToString("0.#", CultureInfo.InvariantCulture)} px",
                    v => { _pixelSize.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Tone", _pixelTone.Value, 10, 100, 5,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)}%",
                    v => { _pixelTone.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Particles", _pixelParticles.Value, 0, 6, 1,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} each",
                    v => { _pixelParticles.Value = v; SyncLiveRevealOptions(); }));
                break;

            case StreamRevealKind.BlurIn:
                sliders.Add(BuildSliderRow("Duration", _blurDurationMs.Value, 100, 1000, 25,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} ms",
                    v => { _blurDurationMs.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Blur", _blurRadius.Value, 0.5, 5.0, 0.5,
                    v => $"{v.ToString("0.#", CultureInfo.InvariantCulture)} px",
                    v => { _blurRadius.Value = v; SyncLiveRevealOptions(); }));
                break;

            case StreamRevealKind.Rise:
                sliders.Add(BuildSliderRow("Duration", _riseDurationMs.Value, 100, 1000, 25,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} ms",
                    v => { _riseDurationMs.Value = v; SyncLiveRevealOptions(); }));
                sliders.Add(BuildSliderRow("Distance", _riseDistance.Value, 1, 12, 1,
                    v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} px",
                    v => { _riseDistance.Value = v; SyncLiveRevealOptions(); }));
                break;
        }

        // Shared Unit segmented row
        var unitBtn = (bool active) => active
            ? "flex-1 py-1 px-2 rounded-control text-[11px] font-medium bg-surface-raised text-foreground border border-border shadow-xs cursor-pointer text-center"
            : "flex-1 py-1 px-2 rounded-control text-[11px] font-medium text-muted hover:text-foreground cursor-pointer text-center";

        sliders.Add(new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new UIText("Unit") { Style = "width:68px;", Class = "shrink-0 text-[12px] text-secondary" },
                new Div
                {
                    Class = "flex-1 flex items-center gap-1 rounded-control bg-surface-muted p-0.5 border border-border",
                    Children =
                    [
                        new UIButton { Class = unitBtn(unit == StreamRevealUnit.Letter), OnClick = _ => SelectUnit(StreamRevealUnit.Letter), Children = [new UIText("Letter")] },
                        new UIButton { Class = unitBtn(unit == StreamRevealUnit.Word), OnClick = _ => SelectUnit(StreamRevealUnit.Word), Children = [new UIText("Word")] },
                        new UIButton { Class = unitBtn(unit == StreamRevealUnit.Phrase), OnClick = _ => SelectUnit(StreamRevealUnit.Phrase), Children = [new UIText("Phrase")] },
                    ],
                },
            ],
        });

        // Shared Speed slider
        sliders.Add(BuildSliderRow("Speed", speed, 30, 240, 10,
            v => $"{Math.Round(v).ToString(CultureInfo.InvariantCulture)} ch/s",
            v =>
            {
                _speed.Value = v;
                StartReplay(withThinkingDelay: false);
            }));

        var controlDock = new Div
        {
            Class = "w-full rounded-2xl border border-border bg-surface p-4 flex flex-col gap-4",
            Children =
            [
                tabsBar,
                new Div
                {
                    Class = "flex flex-wrap gap-6 items-start",
                    Children =
                    [
                        // Left info + replay controls
                        new Div
                        {
                            Style = "min-width:210px;max-width:260px;",
                            Class = "flex-1 flex flex-col gap-2.5",
                            Children =
                            [
                                new UIText(title) { Class = "text-[18px] font-semibold text-foreground" },
                                new UIText(desc) { Class = "text-[12.5px] leading-[18px] text-secondary" },
                                new Div
                                {
                                    Class = "flex items-center gap-2 mt-1",
                                    Children =
                                    [
                                        new UIButton
                                        {
                                            Class = "inline-flex items-center gap-1.5 rounded-control border border-border bg-surface-raised px-3 py-1.5 text-[12px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                                            OnClick = _ => StartReplay(withThinkingDelay: true),
                                            Children = [new UIText("▶"), new UIText(zh ? "重播" : "Replay")],
                                        },
                                        new UIButton
                                        {
                                            Class = loop
                                                ? "inline-flex items-center justify-center rounded-control border border-accent bg-accent-subtle px-2.5 py-1.5 text-[12px] font-medium text-accent-strong cursor-pointer"
                                                : "inline-flex items-center justify-center rounded-control border border-border bg-surface-muted px-2.5 py-1.5 text-[12px] font-medium text-muted hover:text-foreground cursor-pointer",
                                            OnClick = _ =>
                                            {
                                                var next = !loop;
                                                _loop.Value = next;
                                                if (next && !streaming)
                                                {
                                                    StartReplay(withThinkingDelay: true);
                                                }
                                            },
                                            Children = [new UIText(zh ? "↻ 循环" : "↻ Loop")],
                                        },
                                    ],
                                },
                            ],
                        },
                        // Right sliders column
                        new Div
                        {
                            Style = "min-width:260px;",
                            Class = "flex-1 flex flex-col gap-2.5",
                            Children = sliders,
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "w-full flex flex-col gap-3",
            Children = [previewCard, controlDock],
        };
    }

    private static Node BuildSliderRow(
        string label,
        double value,
        double min,
        double max,
        double step,
        Func<double, string> format,
        Action<double> onChanged) =>
        new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                new UIText(label) { Style = "width:68px;", Class = "shrink-0 text-[12px] text-secondary" },
                new Div
                {
                    Class = "flex-1",
                    Children =
                    [
                        new Slider
                        {
                            Value = value,
                            Min = min,
                            Max = max,
                            Step = step,
                            ValueChanged = onChanged,
                        },
                    ],
                },
                new UIText(format(value))
                {
                    Style = "width:84px;",
                    Class = "shrink-0 text-right text-[12px] font-mono text-foreground whitespace-nowrap",
                },
            ],
        };

    private static (string Title, string Description) DescribeEffect(StreamRevealKind kind, bool zh) => kind switch
    {
        StreamRevealKind.SoftEdge => (
            "Soft edge",
            zh
                ? "彩色渐变在文字前沿柔和推进，让出现边缘更顺滑。"
                : "A colour gradient runs ahead of the text, so its front edge is soft."),
        StreamRevealKind.Decode => (
            "Decode",
            zh
                ? "末尾字符经由淡彩色占位符闪烁解码，适合 Agent 与代码输出。"
                : "The last few letters flicker through faint, coloured stand-ins. Suits agents and code."),
        StreamRevealKind.PixelTrail => (
            "Pixel trail",
            zh
                ? "新字符以轻像素块显形、飘散少量粒子后再锐化。"
                : "New letters arrive as light pixels, shed a few, then sharpen."),
        StreamRevealKind.BlurIn => (
            "Blur in",
            zh
                ? "每个入场单元在原位由模糊聚焦清晰，安静耐看的默认选项。"
                : "Each letter comes into focus where it lands. A quiet default."),
        StreamRevealKind.Rise => (
            "Rise",
            zh
                ? "每个短语伴随轻度模糊微幅上浮落位，适合简短回复与总结。"
                : "Each phrase rises into place with a light blur. Best for short replies."),
        _ => ("Fade", zh ? "默认柔和渐显。" : "Smooth opacity fade-in."),
    };
}
