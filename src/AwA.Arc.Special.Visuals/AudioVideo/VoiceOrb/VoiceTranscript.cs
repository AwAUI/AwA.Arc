using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Pure text layout helpers for <see cref="VoiceTranscript"/>: splitting into words and balanced wrapping
/// (CSS <c>text-wrap: balance</c>: the same line count as greedy wrapping at the narrowest width that keeps it).
/// </summary>
public static class VoiceTranscriptLayout
{
    private static readonly char[] s_space = [' ', '\t', '\n', '\r', '\u00A0'];

    /// <summary>Splits <paramref name="text"/> into words on whitespace.</summary>
    public static string[] Words(string? text) =>
        string.IsNullOrWhiteSpace(text) ? [] : text.Split(s_space, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Greedy wrapping of word widths into lines no wider than <paramref name="maxWidth"/>.
    /// Writes each word's 0-based line index into <paramref name="lineOf"/> and returns the line count.
    /// </summary>
    public static int Greedy(ReadOnlySpan<double> widths, double space, double maxWidth, Span<int> lineOf)
    {
        if (widths.Length == 0)
        {
            return 0;
        }
        int line = 0;
        double x = 0.0;
        for (int i = 0; i < widths.Length; i++)
        {
            if (i == 0)
            {
                x = widths[0];
            }
            else if (x + space + widths[i] <= maxWidth + 0.01)
            {
                x += space + widths[i];
            }
            else
            {
                line++;
                x = widths[i];
            }
            lineOf[i] = line;
        }
        return line + 1;
    }

    /// <summary>
    /// Balanced wrapping: as many lines as greedy wrapping at <paramref name="maxWidth"/>,
    /// at the narrowest width that does not require an extra line.
    /// </summary>
    public static int Balance(ReadOnlySpan<double> widths, double space, double maxWidth, Span<int> lineOf)
    {
        int lines = Greedy(widths, space, maxWidth, lineOf);
        if (lines <= 1)
        {
            return lines;
        }
        double widest = 0.0;
        foreach (double w in widths)
        {
            widest = Math.Max(widest, w);
        }
        double lo = Math.Min(widest, maxWidth);
        double hi = maxWidth;
        for (int i = 0; i < 18 && hi - lo > 0.5; i++)
        {
            double mid = (lo + hi) * 0.5;
            if (Greedy(widths, space, mid, lineOf) <= lines)
            {
                hi = mid;
            }
            else
            {
                lo = mid;
            }
        }
        return Greedy(widths, space, hi, lineOf);
    }
}

/// <summary>
/// Live captions for a voice conversation matching official Arc <c>VoiceTranscript</c> 1:1:
/// centered lines (max 2 in view by default, 480 px max width), bottom-aligned so older lines slide up under the top
/// 40 % fade, with per-word rise-and-blur entrances (340 ms) and turn cross-fades driven via style overrides
/// (zero DOM rebuilds per animation frame).
/// </summary>
public sealed partial class VoiceTranscript : Component
{
    internal const double WordDuration = 0.34;
    internal const double ReducedDuration = 0.12;
    internal const double ExitDuration = 0.18;
    internal const double EnterDuration = 0.70;
    private const double EnterOmega = 14.0;
    private const double WordRise = 3.0;
    private const double WordBlur = 4.0;
    private const double CaptionLineHeight = 22.4;
    private const double SystemLineHeight = 19.6;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class WordSlot
    {
        public required string Text { get; init; }
        public required Ref<Element> Ref { get; init; }
        public double Born { get; set; }
    }

    private readonly Ref<Element> _currentBlockRef = new();
    private readonly Ref<Element> _exitingBlockRef = new();
    private readonly List<WordSlot> _words = new();

    private bool _hasMountedTurn;
    private int _renderedTurn;
    private VoiceTranscriptSpeaker _renderedSpeaker;
    private double _now;
    private double _enterBorn = double.NaN;
    private double _exitBorn = double.NaN;
    private string[] _exitingWords = [];
    private VoiceTranscriptSpeaker _exitingSpeaker;
    private IDisposable? _timer;

    /// <summary>The words of the current turn, separated by spaces. Appending words animates only the new ones.</summary>
    public string? Text { get; set; } = "";

    /// <summary>Turn counter: changing it transitions out the old turn and fades in the new one.</summary>
    public int Turn { get; set; }

    /// <summary>Speaker for this turn: Assistant (foreground), User (secondary), or System (smaller, muted).</summary>
    public VoiceTranscriptSpeaker Speaker { get; set; } = VoiceTranscriptSpeaker.Assistant;

    /// <summary>Whether the turn's text is final (for polite live-region announcements).</summary>
    public bool IsComplete { get; set; }

    /// <summary>How many lines stay in view (default 2).</summary>
    public int MaxLines { get; set; } = 2;

    /// <summary>Optional per-instance motion level override.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        bool animate = _hasMountedTurn && motion != ArcMotionLevel.Off;
        string[] incoming = VoiceTranscriptLayout.Words(Text);

        if (!_hasMountedTurn)
        {
            _hasMountedTurn = true;
            _renderedTurn = Turn;
            _renderedSpeaker = Speaker;
            SyncWords(incoming, animate: false);
        }
        else if (_renderedTurn != Turn)
        {
            if (animate && _words.Count > 0)
            {
                _exitingWords = new string[_words.Count];
                for (int i = 0; i < _words.Count; i++)
                {
                    _exitingWords[i] = _words[i].Text;
                }
                _exitingSpeaker = _renderedSpeaker;
                _exitBorn = _now;
            }
            else
            {
                _exitingWords = [];
                _exitBorn = double.NaN;
            }

            _renderedTurn = Turn;
            _renderedSpeaker = Speaker;
            _words.Clear();
            SyncWords(incoming, animate: false);
            _enterBorn = animate ? _now : double.NaN;
        }
        else
        {
            _renderedSpeaker = Speaker;
            SyncWords(incoming, animate);
        }

        if (animate && HasActiveAnimations())
        {
            EnsureTimer();
        }
        else if (motion == ArcMotionLevel.Off)
        {
            SettleAll();
        }

        int maxLines = Math.Max(1, MaxLines);
        double boxHeight = maxLines * CaptionLineHeight;

        var wordNodes = new NodeList(_words.Count);
        for (int i = 0; i < _words.Count; i++)
        {
            var slot = _words[i];
            bool entering = animate && !double.IsNegativeInfinity(slot.Born);
            var span = new Span
            {
                Key = FormattableString.Invariant($"t{_renderedTurn}-w{i}"),
                Ref = slot.Ref,
                Class = "inline-block whitespace-pre",
                Style = entering
                    ? (motion == ArcMotionLevel.Full
                        ? "opacity:0;transform:translateY(3px);filter:blur(4px);"
                        : "opacity:0;")
                    : null,
                Children = [new UIText(i < _words.Count - 1 ? slot.Text + " " : slot.Text)],
            };
            wordNodes.Add(span);
        }

        var currentBlock = new Div
        {
            Key = FormattableString.Invariant($"turn-{_renderedTurn}"),
            Ref = _currentBlockRef,
            Class = ArcSpecialParts.Cn("w-full text-center", SpeakerTextClass(_renderedSpeaker)),
            Style = SpeakerTypographyStyle(_renderedSpeaker) +
                (animate && !double.IsNaN(_enterBorn)
                    ? (motion == ArcMotionLevel.Full ? "opacity:0;transform:translateY(8px);" : "opacity:0;")
                    : ""),
            Children = wordNodes,
        };
        currentBlock.Attributes["data-slot"] = "arc-voice-transcript-current";

        var layers = new NodeList { currentBlock };
        if (_exitingWords.Length > 0 && !double.IsNaN(_exitBorn))
        {
            var exitBlock = new Div
            {
                Key = FormattableString.Invariant($"exit-{_renderedTurn - 1}"),
                Ref = _exitingBlockRef,
                Class = ArcSpecialParts.Cn("pointer-events-none absolute inset-x-0 bottom-0 w-full text-center", SpeakerTextClass(_exitingSpeaker)),
                Style = SpeakerTypographyStyle(_exitingSpeaker),
                Children = [new UIText(string.Join(' ', _exitingWords))],
            };
            exitBlock.Attributes["data-slot"] = "arc-voice-transcript-exiting";
            layers.Add(exitBlock);
        }

        var root = new Div
        {
            Class = "relative flex w-full flex-col justify-end items-center overflow-hidden pointer-events-none select-none",
            Style = FormattableString.Invariant(
                $"max-width:480px;height:{boxHeight:0.##}px;mask-image:linear-gradient(to bottom, transparent 0%, black 40%);"),
            Children = layers,
        };
        root.Attributes["aria-live"] = "polite";
        root.Attributes["data-turn"] = _renderedTurn.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-speaker"] = _renderedSpeaker.ToString().ToLowerInvariant();
        root.Attributes["data-complete"] = IsComplete ? "true" : "false";
        return ArcSpecialParts.Style(root, "arc-voice-transcript", null, Class, Rest);
    }

    private void SyncWords(string[] incoming, bool animate)
    {
        int common = 0;
        while (common < incoming.Length && common < _words.Count && string.Equals(incoming[common], _words[common].Text, StringComparison.Ordinal))
        {
            common++;
        }
        bool extends = common == _words.Count;
        if (_words.Count > common)
        {
            _words.RemoveRange(common, _words.Count - common);
        }
        for (int i = common; i < incoming.Length; i++)
        {
            _words.Add(new WordSlot
            {
                Text = incoming[i],
                Ref = new Ref<Element>(),
                Born = extends && animate ? _now : double.NegativeInfinity,
            });
        }
    }

    private bool HasActiveAnimations()
    {
        if (!double.IsNaN(_enterBorn) || !double.IsNaN(_exitBorn))
        {
            return true;
        }
        for (int i = 0; i < _words.Count; i++)
        {
            if (!double.IsNegativeInfinity(_words[i].Born))
            {
                return true;
            }
        }
        return false;
    }

    private void SettleAll()
    {
        _enterBorn = double.NaN;
        _exitBorn = double.NaN;
        _exitingWords = [];
        for (int i = 0; i < _words.Count; i++)
        {
            _words[i].Born = double.NegativeInfinity;
        }
        _timer?.Dispose();
        _timer = null;
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            return;
        }
        _timer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            SettleAll();
            return;
        }

        bool full = motion == ArcMotionLevel.Full;
        double dt = s_frameInterval.TotalSeconds;
        _now += dt;
        bool moving = false;

        // Current turn entrance
        if (_currentBlockRef.Current is { } currEl)
        {
            if (!double.IsNaN(_enterBorn))
            {
                double t = Math.Max(0.0, _now - _enterBorn);
                double e;
                double y = 0.0;
                if (full)
                {
                    double wt = EnterOmega * t;
                    e = 1.0 - (1.0 + wt) * Math.Exp(-wt);
                    y = 8.0 * (1.0 - e);
                    if (t >= EnterDuration)
                    {
                        e = 1.0;
                        y = 0.0;
                    }
                }
                else
                {
                    double p = Math.Clamp(t / ReducedDuration, 0.0, 1.0);
                    e = 1.0 - (1.0 - p) * (1.0 - p);
                }
                if (e >= 0.999)
                {
                    _enterBorn = double.NaN;
                    // Rest values, not null: the block keeps the start frame it was built with until the next rebuild.
                    currEl.SetStyleOverride("opacity", "1");
                    currEl.SetStyleOverride("transform", "none");
                }
                else
                {
                    moving = true;
                    currEl.SetStyleOverride("opacity", e.ToString("0.###", CultureInfo.InvariantCulture));
                    currEl.SetStyleOverride("transform", full
                        ? FormattableString.Invariant($"translateY({y:0.##}px)")
                        : "none");
                }
            }
        }

        // Exiting turn fade-out
        if (!double.IsNaN(_exitBorn))
        {
            double p = Math.Clamp((_now - _exitBorn) / (full ? ExitDuration : ReducedDuration), 0.0, 1.0);
            double e = full ? EaseStandard(p) : 1.0 - (1.0 - p) * (1.0 - p);
            if (_exitingBlockRef.Current is { } exitEl)
            {
                exitEl.SetStyleOverride("opacity", Math.Max(0.0, 1.0 - e).ToString("0.###", CultureInfo.InvariantCulture));
                if (full)
                {
                    double y = -10.0 * e;
                    double blur = 4.0 * e;
                    exitEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({y:0.##}px)"));
                    exitEl.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : null);
                }
            }
            if (p >= 1.0)
            {
                _exitBorn = double.NaN;
                _exitingWords = [];
            }
            else
            {
                moving = true;
            }
        }

        // Individual word entrances
        double wordDur = full ? WordDuration : ReducedDuration;
        for (int i = 0; i < _words.Count; i++)
        {
            var slot = _words[i];
            if (double.IsNegativeInfinity(slot.Born))
            {
                continue;
            }
            double age = _now - slot.Born;
            var el = slot.Ref.Current;
            if (age >= wordDur)
            {
                slot.Born = double.NegativeInfinity;
                if (el is not null)
                {
                    el.SetStyleOverride("opacity", "1");
                    el.SetStyleOverride("transform", "none");
                    el.SetStyleOverride("filter", "none");
                }
                continue;
            }
            moving = true;
            if (el is not null)
            {
                double p = Math.Clamp(age / wordDur, 0.0, 1.0);
                double e = EaseEnter(p);
                el.SetStyleOverride("opacity", e.ToString("0.###", CultureInfo.InvariantCulture));
                if (full)
                {
                    double rise = WordRise * (1.0 - e);
                    double blur = WordBlur * (1.0 - e);
                    el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({rise:0.##}px)"));
                    el.SetStyleOverride("filter", blur > 0.05 ? FormattableString.Invariant($"blur({blur:0.##}px)") : "none");
                }
            }
        }

        if (moving)
        {
            EnsureTimer();
        }
    }

    // Cubic-bezier(0.16, 1, 0.3, 1) enter ease approximation
    private static double EaseEnter(double t)
    {
        double u = 1.0 - Math.Clamp(t, 0.0, 1.0);
        return 1.0 - u * u * u * u;
    }

    // Standard ease-out curve
    private static double EaseStandard(double t)
    {
        double u = Math.Clamp(t, 0.0, 1.0);
        return u * u * (3.0 - 2.0 * u);
    }

    private static string SpeakerTextClass(VoiceTranscriptSpeaker speaker) => speaker switch
    {
        VoiceTranscriptSpeaker.User => "text-secondary",
        VoiceTranscriptSpeaker.System => "text-muted",
        _ => "text-foreground",
    };

    private static string SpeakerTypographyStyle(VoiceTranscriptSpeaker speaker) => speaker == VoiceTranscriptSpeaker.System
        ? FormattableString.Invariant($"font-size:14px;line-height:{SystemLineHeight:0.#}px;letter-spacing:-0.16px;")
        : FormattableString.Invariant($"font-size:16px;line-height:{CaptionLineHeight:0.#}px;letter-spacing:-0.16px;");
}
