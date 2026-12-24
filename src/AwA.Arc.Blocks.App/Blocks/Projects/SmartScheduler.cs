using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Natural-language meeting scheduler: preference prompt + quick constraint chips, ranked slots with match reasons, and one-click Book.</summary>
public sealed partial class SmartScheduler : Component
{
    public sealed record RecommendedSlot(
        string Id,
        string DayLabel,
        string TimeRange,
        int Score,
        bool Morning,
        bool AvoidsLunch,
        bool NoBackToBack,
        string Reason,
        string BusyNote);

    private static readonly RecommendedSlot[] AllSlots =
    [
        new("sl1", "Wed, May 13", "10:00 – 10:45 AM", 98, true, true, true, "All 4 attendees free · 30m buffer before & after", "Devon busy at 9:00 AM"),
        new("sl2", "Thu, May 14", "10:30 – 11:15 AM", 92, true, true, false, "Morning focus block open for engineering", "Maya has standup at 10:00 AM"),
        new("sl3", "Tue, May 12", "2:30 – 3:15 PM", 86, false, true, true, "Afternoon gap with zero conflicts", "Priya out of office until 1:30 PM"),
        new("sl4", "Thu, May 14", "12:15 – 1:00 PM", 64, false, false, true, "Everyone technically open (overlaps lunch)", "Lunch hold for 2 teammates"),
    ];

    private sealed record SlotMeta(int StartMinutes, string DayKey, string[] BestFor);
    private sealed record PromptCriteria(
        int DurationMinutes,
        string? Window,
        bool AvoidLunch,
        bool WantBuffer,
        string? PreferredDay,
        List<string> Attendees);

    private static readonly Dictionary<string, SlotMeta> SlotMetadata = new(StringComparer.Ordinal)
    {
        ["sl1"] = new(10 * 60, "wed", ["design", "platform", "devon"]),
        ["sl2"] = new(10 * 60 + 30, "thu", ["engineering", "platform", "maya"]),
        ["sl3"] = new(14 * 60 + 30, "tue", ["priya", "design"]),
        ["sl4"] = new(12 * 60 + 15, "thu", ["platform"]),
    };

    private static readonly (string Token, string Label)[] KnownParticipants =
    [
        ("maya", "Maya"),
        ("devon", "Devon"),
        ("priya", "Priya"),
        ("design", "Design"),
        ("platform", "Platform"),
        ("engineering", "Engineering"),
    ];

    private readonly State<string> _prompt = new("45 min with Design & Platform, prefer mornings with buffer");
    private readonly State<bool> _preferMorning = new(true);
    private readonly State<bool> _avoidLunch = new(true);
    private readonly State<bool> _noBackToBack = new(false);
    private readonly State<string?> _bookedId = new((string?)null);

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool morning = _preferMorning.Value;
        bool lunch = _avoidLunch.Value;
        bool buffer = _noBackToBack.Value;
        string? bookedId = _bookedId.Value;
        var criteria = ParsePrompt(_prompt.Value);

        var ranked = AllSlots
            .Select(s =>
            {
                int bonus = (morning && s.Morning ? 10 : 0) + (lunch && s.AvoidsLunch ? 8 : 0) + (buffer && s.NoBackToBack ? 10 : 0);
                int penalty = ((lunch || criteria.AvoidLunch) && !s.AvoidsLunch ? 25 : 0);

                // Prompt window preference takes priority when explicitly typed by the user.
                if (string.Equals(criteria.Window, "afternoon", StringComparison.Ordinal))
                {
                    bonus += (!s.Morning && s.AvoidsLunch) ? 28 : 0;
                    penalty += s.Morning ? 18 : 0;
                }
                else if (string.Equals(criteria.Window, "morning", StringComparison.Ordinal))
                {
                    bonus += s.Morning ? 12 : 0;
                    penalty += !s.Morning ? 10 : 0;
                }

                if (criteria.WantBuffer && s.NoBackToBack)
                {
                    bonus += 10;
                }

                if (SlotMetadata.TryGetValue(s.Id, out var meta))
                {
                    if (!string.IsNullOrEmpty(criteria.PreferredDay))
                    {
                        bonus += string.Equals(meta.DayKey, criteria.PreferredDay, StringComparison.Ordinal) ? 22 : 0;
                    }
                    foreach (string person in criteria.Attendees)
                    {
                        if (meta.BestFor.Any(tag => string.Equals(tag, person, StringComparison.OrdinalIgnoreCase)))
                        {
                            bonus += 12;
                        }
                    }
                }

                string range = SlotMetadata.TryGetValue(s.Id, out var slotMeta)
                    ? FormatRange(slotMeta.StartMinutes, criteria.DurationMinutes)
                    : s.TimeRange;

                return (Slot: s, TimeRange: range, AdjustedScore: Math.Clamp(s.Score + bonus - penalty, 10, 99));
            })
            .OrderByDescending(x => x.AdjustedScore)
            .ToList();

        var parsedBadges = new NodeList
        {
            new Badge { Key = "p-dur", Variant = BadgeVariant.Outline, Children = [new UIText(criteria.DurationMinutes.ToString(CultureInfo.InvariantCulture) + " min")] },
        };
        if (!string.IsNullOrEmpty(criteria.Window))
        {
            string winLabel = string.Equals(criteria.Window, "afternoon", StringComparison.Ordinal) ? "Afternoon" : "Morning";
            parsedBadges.Add(new Badge { Key = "p-win", Variant = BadgeVariant.Accent, Children = [new UIText(winLabel)] });
        }
        if (!string.IsNullOrEmpty(criteria.PreferredDay))
        {
            parsedBadges.Add(new Badge { Key = "p-day", Variant = BadgeVariant.Secondary, Children = [new UIText(criteria.PreferredDay.ToUpperInvariant())] });
        }
        foreach (string attendee in criteria.Attendees)
        {
            parsedBadges.Add(new Badge { Key = "p-att-" + attendee, Variant = BadgeVariant.Secondary, Children = [new UIText(attendee)] });
        }

        var header = BlockParts.HeaderBar(
            "Smart scheduler",
            "Describe your ideal meeting constraints to rank conflict-free slots",
            new Badge { Variant = BadgeVariant.Secondary, Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3"), new UIText("Auto-ranked")] },
            ArcIcons.CalendarCheck);

        var promptArea = new Div
        {
            Class = "flex flex-col gap-3 border-b border-border-subtle bg-surface-muted/30 p-5",
            Children =
            [
                AppBlockHelpers.FieldLabel("Scheduling preferences", new ArcInput
                {
                    Value = _prompt.Value,
                    ValueChanged = v => _prompt.Value = v,
                    Placeholder = "e.g. 30 min next week, avoid Fridays and lunch...",
                    Leading = BlockParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent"),
                }),
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-medium text-muted mr-1", Children = [new UIText("Constraints:")] },
                        BlockParts.PillButton("Prefer mornings", morning, () => _preferMorning.Value = !morning),
                        BlockParts.PillButton("Protect lunch", lunch, () => _avoidLunch.Value = !lunch),
                        BlockParts.PillButton("No back-to-back", buffer, () => _noBackToBack.Value = !buffer),
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children = parsedBadges,
                },
            ],
        };

        var slotCards = new NodeList();
        for (int i = 0; i < ranked.Count; i++)
        {
            var entry = ranked[i];
            var slot = entry.Slot;
            string sid = slot.Id;
            bool isBooked = string.Equals(bookedId, sid, StringComparison.Ordinal);
            bool topPick = i == 0;

            slotCards.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex items-center justify-between gap-4 rounded-panel border p-4 flex-wrap",
                    isBooked ? "border-success bg-success-subtle/20" : topPick ? "border-accent/50 bg-accent-subtle/15" : "border-border bg-surface-raised"),
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-1 min-w-0 flex-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 flex-wrap",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(slot.DayLabel + " · " + entry.TimeRange)] },
                                    new Badge
                                    {
                                        Key = "sc-" + sid,
                                        Variant = entry.AdjustedScore >= 90 ? BadgeVariant.Success : BadgeVariant.Default,
                                        Children = [new UIText(entry.AdjustedScore.ToString(CultureInfo.InvariantCulture) + "% fit")],
                                    },
                                    topPick ? new Badge { Key = "top-" + sid, Variant = BadgeVariant.Accent, Children = [new UIText("Best match")] } : new Span(),
                                ],
                            },
                            new Span { Class = "text-xs text-secondary", Children = [new UIText(slot.Reason)] },
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("Team context: " + slot.BusyNote)] },
                        ],
                    },
                    new ArcButton
                    {
                        Key = "bk-" + sid,
                        Variant = isBooked ? ButtonVariant.Secondary : topPick ? ButtonVariant.Primary : ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _bookedId.Value = sid,
                        Children =
                        [
                            BlockParts.Glyph(isBooked ? ArcIcons.CircleCheck : ArcIcons.CalendarCheck, BlockParts.Cn("size-3.5", isBooked ? "text-success" : null)),
                            new UIText(isBooked ? "Booked" : "Book"),
                        ],
                    },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-smart-scheduler",
            Class,
            Rest,
            [
                header,
                promptArea,
                new Div { Class = "flex flex-col gap-2.5 p-5", Children = slotCards },
                new BlockAnnouncer { Message = bookedId is not null ? "Meeting slot booked" : null },
            ]);
    }

    private static PromptCriteria ParsePrompt(string? raw)
    {
        string text = (raw ?? "").Trim();
        string lower = text.ToLowerInvariant();

        int duration = 45;
        var minMatch = Regex.Match(lower, @"\b(\d{1,3})\s*(?:min|mins|minute|minutes|m)\b");
        var hrMatch = Regex.Match(lower, @"\b(\d{1,2})\s*(?:hr|hrs|hour|hours|h)\b");
        if (minMatch.Success && int.TryParse(minMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int mins))
        {
            duration = Math.Clamp(mins, 15, 120);
        }
        else if (hrMatch.Success && int.TryParse(hrMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int hrs))
        {
            duration = Math.Clamp(hrs * 60, 15, 120);
        }

        bool mentionsAfternoon = lower.Contains("afternoon", StringComparison.Ordinal) || Regex.IsMatch(lower, @"\bpm\b");
        bool mentionsMorning = lower.Contains("morning", StringComparison.Ordinal) || Regex.IsMatch(lower, @"\bam\b");
        string? window = mentionsAfternoon && !mentionsMorning
            ? "afternoon"
            : mentionsMorning && !mentionsAfternoon
                ? "morning"
                : null;

        bool avoidLunch = lower.Contains("avoid lunch", StringComparison.Ordinal)
            || lower.Contains("no lunch", StringComparison.Ordinal)
            || lower.Contains("protect lunch", StringComparison.Ordinal);

        bool wantBuffer = lower.Contains("buffer", StringComparison.Ordinal)
            || lower.Contains("no back-to-back", StringComparison.Ordinal);

        string? day = null;
        if (lower.Contains("tue", StringComparison.Ordinal)) day = "tue";
        else if (lower.Contains("wed", StringComparison.Ordinal)) day = "wed";
        else if (lower.Contains("thu", StringComparison.Ordinal)) day = "thu";

        var attendees = new List<string>();
        foreach (var (token, label) in KnownParticipants)
        {
            if (lower.Contains(token, StringComparison.Ordinal))
            {
                attendees.Add(label);
            }
        }

        return new PromptCriteria(duration, window, avoidLunch, wantBuffer, day, attendees);
    }

    private static string FormatRange(int startMinutes, int durationMinutes)
    {
        int endMinutes = startMinutes + durationMinutes;
        int startH = startMinutes / 60;
        int startM = startMinutes % 60;
        int endH = endMinutes / 60;
        int endM = endMinutes % 60;

        string endSuffix = endH >= 12 ? "PM" : "AM";
        int start12 = startH % 12 == 0 ? 12 : startH % 12;
        int end12 = endH % 12 == 0 ? 12 : endH % 12;

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}:{1:00} \u2013 {2}:{3:00} {4}",
            start12,
            startM,
            end12,
            endM,
            endSuffix);
    }
}
