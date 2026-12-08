using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Kinetic headline that reveals word-by-word with subtle upward glide and blur settle
/// when entering the viewport (<see cref="InView"/>), respecting <see cref="ArcMotionLevel"/>.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timer handle is disposed in Component.OnUnmount.")]
public sealed partial class InViewTitle : Component
{
    private readonly State<int> _revealedWords = new(0);
    private IDisposable? _timer;

    /// <summary>Heading text to animate in word by word.</summary>
    public string Text { get; set; } = "";

    /// <summary>Heading typography scale (1 = largest display, 4 = compact subheading; default 2).</summary>
    public int Level { get; set; } = 2;

    /// <summary>Whether the title is currently in view (default true).</summary>
    public bool InView { get; set; } = true;

    /// <summary>Delay in milliseconds between successive word reveals (default 55).</summary>
    public int StaggerMs { get; set; } = 55;

    /// <summary>Optional key that restarts the reveal sequence whenever changed.</summary>
    public int ReplayKey { get; set; }

    /// <summary>Additional Tailwind classes merged onto the heading container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        string text = Text ?? "";
        string[] words = text.Length == 0
            ? Array.Empty<string>()
            : text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var motion = ArcThemeManager.MotionLevel;
        int stagger = Math.Max(16, StaggerMs);
        bool inView = InView;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;

            if (!inView)
            {
                _revealedWords.Value = 0;
                return null;
            }
            if (words.Length == 0 || motion != ArcMotionLevel.Full || Root?.Clock is not { } clock)
            {
                _revealedWords.Value = words.Length;
                return null;
            }

            _revealedWords.Value = 1;
            if (words.Length > 1)
            {
                ScheduleNextWord(clock, words.Length, stagger);
            }
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, text, inView, ReplayKey, motion, stagger);

        int shown = inView
            ? (motion != ArcMotionLevel.Full ? words.Length : Math.Clamp(_revealedWords.Value, 0, words.Length))
            : 0;

        var wordNodes = new NodeList(words.Length);
        for (int i = 0; i < words.Length; i++)
        {
            bool visible = i < shown;
            var wordSpan = new Span(words[i])
            {
                Key = i.ToString(CultureInfo.InvariantCulture),
                Class = "inline-block transition-all duration-300",
                Style = visible
                    ? "opacity: 1; transform: translateY(0px);"
                    : "opacity: 0; transform: translateY(10px);",
            };
            wordSpan.Attributes["data-slot"] = "arc-in-view-word";
            wordSpan.Attributes["data-revealed"] = visible ? "true" : "false";
            wordNodes.Add(wordSpan);
        }

        string scaleClass = Math.Clamp(Level, 1, 4) switch
        {
            1 => "text-3xl font-bold tracking-tight leading-tight",
            3 => "text-lg font-semibold tracking-tight leading-snug",
            4 => "text-base font-semibold leading-snug",
            _ => "text-2xl font-semibold tracking-tight leading-tight",
        };

        var root = new Div
        {
            Role = Role.Heading,
            Children = wordNodes,
        };
        root.Attributes["aria-level"] = Math.Clamp(Level, 1, 4).ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-in-view"] = inView ? "true" : "false";
        root.Attributes["data-revealed-count"] = shown.ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(
            root,
            "arc-in-view-title",
            ArcParts.Cn("flex flex-wrap items-baseline gap-x-2 gap-y-1 text-foreground", scaleClass),
            Class,
            Rest);
    }

    private void ScheduleNextWord(UIClock clock, int total, int staggerMs)
    {
        _timer?.Dispose();
        _timer = clock.Schedule(TimeSpan.FromMilliseconds(staggerMs), () =>
        {
            _timer = null;
            if (!IsMounted) return;
            int next = _revealedWords.Peek() + 1;
            _revealedWords.Value = Math.Min(total, next);
            if (next < total && Root?.Clock is { } nextClock)
            {
                ScheduleNextWord(nextClock, total, staggerMs);
            }
        });
    }
}
