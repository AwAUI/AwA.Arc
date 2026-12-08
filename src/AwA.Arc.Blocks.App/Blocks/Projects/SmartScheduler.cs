using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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

        var ranked = AllSlots
            .Select(s =>
            {
                int bonus = (morning && s.Morning ? 10 : 0) + (lunch && s.AvoidsLunch ? 8 : 0) + (buffer && s.NoBackToBack ? 10 : 0);
                int penalty = (lunch && !s.AvoidsLunch ? 25 : 0);
                return (Slot: s, AdjustedScore: Math.Clamp(s.Score + bonus - penalty, 10, 99));
            })
            .OrderByDescending(x => x.AdjustedScore)
            .ToList();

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
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(slot.DayLabel + " · " + slot.TimeRange)] },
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
}
