using System;
using AwA.Arc.Primitives;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Progressively reveals text word-by-word using <see cref="UIClock"/>.
/// Snaps immediately to full visibility when <see cref="ArcThemeManager.Current"/> is not <see cref="ArcMotionLevel.Full"/>.
/// </summary>
public sealed partial class TextReveal : Component
{
    private readonly State<int> _visibleWords = new(int.MaxValue);

    public string Text { get; set; } = "";
    public int ReplayKey { get; set; }
    public int StaggerMs { get; set; } = 45;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var motion = ArcThemeManager.MotionLevel;
        string text = Text ?? "";
        var tokens = WordDiff.Tokenize(text);

        int totalWords = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(tokens[i]))
            {
                totalWords++;
            }
        }

        int delayMs = Math.Max(10, StaggerMs);
        int replay = ReplayKey;

        UseEffect(() =>
        {
            var clock = Root?.Clock;
            if (motion != ArcMotionLevel.Full || clock is null || totalWords == 0)
            {
                _visibleWords.Value = int.MaxValue;
                return null;
            }

            bool cancelled = false;
            IDisposable? scheduled = null;
            _visibleWords.Value = 0;

            void ScheduleNext(int count)
            {
                scheduled = clock.Schedule(TimeSpan.FromMilliseconds(delayMs), () =>
                {
                    if (cancelled) return;
                    _visibleWords.Value = count;
                    if (count < totalWords)
                    {
                        ScheduleNext(count + 1);
                    }
                });
            }

            ScheduleNext(1);

            return () =>
            {
                cancelled = true;
                scheduled?.Dispose();
            };
        }, text, replay, delayMs, motion);

        int shown = motion != ArcMotionLevel.Full
            ? totalWords
            : Math.Min(_visibleWords.Value, totalWords);

        var children = new NodeList(tokens.Count);
        int wordIdx = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            string tok = tokens[i];
            if (string.IsNullOrWhiteSpace(tok))
            {
                children.Add(new UIText(tok) { Class = "whitespace-pre" });
                continue;
            }

            int currentWordIdx = wordIdx++;
            bool visible = currentWordIdx < shown;

            string wordClass = motion != ArcMotionLevel.Full
                ? "inline-block opacity-100"
                : visible
                    ? "inline-block animate-arc-word-reveal"
                    : "inline-block opacity-0 translate-y-2.5";

            children.Add(new UIText(tok)
            {
                Key = $"{replay}-w-{currentWordIdx}",
                Class = wordClass,
            });
        }

        return ArcParts.Style(
            new Div { Children = children },
            "arc-text-reveal",
            "inline-flex flex-wrap items-baseline text-foreground",
            Class,
            Rest);
    }
}
