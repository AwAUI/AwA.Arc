using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Multi-attendee meeting slot finder: attendee toggles, day/time availability grid showing who is free, and Book slot confirmation.</summary>
public sealed partial class AvailabilityPicker : Component
{
    private sealed record Attendee(string Id, string Name, HashSet<string> BusySlots);

    private static readonly string[] Days = ["Tue 12", "Wed 13", "Thu 14"];
    private static readonly string[] Times = ["09:30", "11:00", "14:00", "16:00"];

    private static readonly Attendee[] Attendees =
    [
        new("maya", "Maya Lin", new HashSet<string>(["Tue 12|09:30", "Thu 14|16:00"], StringComparer.Ordinal)),
        new("devon", "Devon Brooks", new HashSet<string>(["Tue 12|14:00", "Wed 13|09:30"], StringComparer.Ordinal)),
        new("priya", "Priya Nair", new HashSet<string>(["Wed 13|16:00", "Thu 14|09:30"], StringComparer.Ordinal)),
        new("alex", "Alex Rivera", new HashSet<string>(["Tue 12|09:30", "Wed 13|14:00"], StringComparer.Ordinal)),
    ];

    private readonly State<HashSet<string>> _included = new(new HashSet<string>(["maya", "devon", "priya", "alex"], StringComparer.Ordinal));
    private readonly State<string?> _selectedSlot = new("Wed 13|11:00");
    private readonly State<string?> _bookedSlot = new((string?)null);

    public string MeetingTitle { get; set; } = "Design Review · v2.4 Polish";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var included = _included.Value;
        var activeAttendees = Attendees.Where(a => included.Contains(a.Id)).ToList();
        string? selected = _selectedSlot.Value;
        string? booked = _bookedSlot.Value;

        var header = BlockParts.HeaderBar(
            MeetingTitle,
            activeAttendees.Count.ToString(CultureInfo.InvariantCulture) + " attendee(s) selected · Pick a shared open slot",
            booked is not null
                ? new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = [new UIText("Booked: " + booked.Replace('|', ' '))] }
                : new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("30 min · Zoom")] },
            ArcIcons.CalendarDays);

        // Attendee toggles
        var attendeePills = new NodeList
        {
            new Span { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted mr-1", Children = [new UIText("Attendees")] },
        };
        foreach (var att in Attendees)
        {
            string aid = att.Id;
            bool on = included.Contains(aid);
            attendeePills.Add(BlockParts.PillButton(att.Name, on, () =>
            {
                var next = new HashSet<string>(included, StringComparer.Ordinal);
                if (!next.Add(aid) && next.Count > 1) next.Remove(aid);
                _included.Value = next;
                _bookedSlot.Value = null;
            }));
        }

        // Availability grid
        var dayCols = new NodeList();
        foreach (string day in Days)
        {
            var slotButtons = new NodeList
            {
                new Div { Class = "text-xs font-semibold text-foreground pb-1 text-center", Children = [new UIText(day)] },
            };

            foreach (string time in Times)
            {
                string key = day + "|" + time;
                var freePeople = activeAttendees.Where(a => !a.BusySlots.Contains(key)).ToList();
                bool allFree = activeAttendees.Count > 0 && freePeople.Count == activeAttendees.Count;
                bool isSel = string.Equals(selected, key, StringComparison.Ordinal);

                var btn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "arc-app-row flex w-full items-center justify-between gap-2 rounded-control border px-3 py-2 text-xs cursor-pointer outline-none",
                        isSel
                            ? "border-accent bg-accent-subtle text-accent font-semibold"
                            : allFree
                                ? "border-success/35 bg-success-subtle/25 text-foreground hover:border-success"
                                : "border-border bg-surface-muted/40 text-secondary hover:bg-surface-muted"),
                    OnClick = _ => { _selectedSlot.Value = key; _bookedSlot.Value = null; },
                    Children =
                    [
                        new Span { Class = "font-mono tabular-nums", Children = [new UIText(time)] },
                        new Span
                        {
                            Class = BlockParts.Cn("text-[11px] tabular-nums", allFree ? "text-success font-medium" : "text-muted"),
                            Children = [new UIText(freePeople.Count.ToString(CultureInfo.InvariantCulture) + "/" + activeAttendees.Count.ToString(CultureInfo.InvariantCulture) + " free")],
                        },
                    ],
                };
                btn.Attributes["type"] = "button";
                slotButtons.Add(btn);
            }

            dayCols.Add(new Div { Class = "flex flex-col gap-2", Children = slotButtons });
        }

        // Selected slot breakdown & Book button
        var footerChildren = new NodeList();
        if (!string.IsNullOrEmpty(selected))
        {
            var freeList = activeAttendees.Where(a => !a.BusySlots.Contains(selected)).Select(a => a.Name).ToList();
            var busyList = activeAttendees.Where(a => a.BusySlots.Contains(selected)).Select(a => a.Name).ToList();
            string label = selected.Replace('|', ' ');

            footerChildren.Add(new Div
            {
                Class = "flex flex-col gap-0.5 text-xs",
                Children =
                [
                    new Span { Class = "font-semibold text-foreground", Children = [new UIText("Selected: " + label + " (30m)")] },
                    new Span
                    {
                        Class = "text-secondary",
                        Children = [new UIText("Free: " + (freeList.Count > 0 ? string.Join(", ", freeList) : "None") + (busyList.Count > 0 ? " · Conflict: " + string.Join(", ", busyList) : " · Everyone available"))],
                    },
                ],
            });
            footerChildren.Add(new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => _bookedSlot.Value = selected,
                Children =
                [
                    BlockParts.Glyph(ArcIcons.CalendarCheck, "size-3.5"),
                    new UIText(string.Equals(booked, selected, StringComparison.Ordinal) ? "Booked" : "Book slot"),
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-availability-picker",
            Class,
            Rest,
            [
                header,
                new Div { Class = "flex items-center gap-1.5 flex-wrap border-b border-border-subtle bg-surface-muted/30 px-5 py-3", Children = attendeePills },
                new Div { Class = "grid grid-cols-1 sm:grid-cols-3 gap-4 p-5", Children = dayCols },
                new Div { Class = "flex items-center justify-between gap-3 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5 flex-wrap", Children = footerChildren },
                new BlockAnnouncer { Message = booked is not null ? "Booked meeting for " + booked.Replace('|', ' ') : null },
            ]);
    }
}
