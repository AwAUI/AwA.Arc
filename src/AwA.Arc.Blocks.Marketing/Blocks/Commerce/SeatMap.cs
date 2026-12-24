using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Price tier definition for <see cref="SeatMap"/>.</summary>
public sealed record SeatTier(string Id, string Label, double Price, string SwatchClass);

/// <summary>A single seat in <see cref="SeatMap"/>.</summary>
public sealed record SeatItem(string Id, string Row, int Number, string TierId, bool Taken = false);

/// <summary>
/// Interactive venue/cabin seat map with price-tier legend, clickable available/taken/selected seats,
/// max selection limit, removable seat chips, and fees + total summary.
/// </summary>
public sealed partial class SeatMap : Component
{
    private static readonly SeatTier[] DefaultTiers =
    [
        new("vip", "Front Orchestra", 165, "bg-accent border-accent text-accent-foreground"),
        new("std", "Main Floor", 110, "bg-surface-raised border-border-strong text-foreground"),
        new("bal", "Mezzanine", 72, "bg-surface-muted border-border text-secondary"),
    ];

    private static readonly string[] DefaultRows = ["A", "B", "C", "D", "E", "F"];
    private static readonly HashSet<string> DefaultTaken =
    [
        "A3", "A4", "A5", "B2", "B5", "B6", "C1", "C4", "C7", "D3", "D4", "E6", "E8", "F2", "F7",
    ];

    private static readonly SeatItem[] DefaultSeats = BuildDefaultSeats();

    private static SeatItem[] BuildDefaultSeats()
    {
        var list = new List<SeatItem>(DefaultRows.Length * 8);
        for (int r = 0; r < DefaultRows.Length; r++)
        {
            string row = DefaultRows[r];
            string tierId = r < 2 ? "vip" : (r < 4 ? "std" : "bal");
            for (int col = 1; col <= 8; col++)
            {
                string id = row + col.ToString(CultureInfo.InvariantCulture);
                list.Add(new SeatItem(id, row, col, tierId, DefaultTaken.Contains(id)));
            }
        }
        return list.ToArray();
    }

    private const int DefaultHoldSeconds = 600;

    private readonly State<HashSet<string>> _selected = new(() => new HashSet<string>(StringComparer.Ordinal) { "B3", "B4" });
    private readonly State<string> _announcement = new("");
    private readonly State<bool> _reserved = new(false);
    private readonly State<int> _holdSecondsRemaining = new(DefaultHoldSeconds);
    private IDisposable? _holdTimer;

    public string VenueTitle { get; set; } = "Arc Design Keynote · Main Hall";
    public string EventSubtitle { get; set; } = "Fri, Nov 14 · 7:30 PM · Up to 6 seats per order";
    public IReadOnlyList<SeatTier>? Tiers { get; set; }
    public IReadOnlyList<SeatItem>? Seats { get; set; }
    public int MaxSelection { get; set; } = 6;
    public double ServiceFeePerSeat { get; set; } = 12.5;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopHoldTimer();
    }

    protected override Node Build()
    {
        var tiers = Tiers is { Count: > 0 } ? Tiers : DefaultTiers;
        var seats = Seats is { Count: > 0 } ? Seats : DefaultSeats;
        var seatLookup = new Dictionary<string, SeatItem>(seats.Count, StringComparer.Ordinal);
        for (int i = 0; i < seats.Count; i++) seatLookup[seats[i].Id] = seats[i];

        var selected = _selected.Value;
        bool reserved = _reserved.Value;
        int holdSeconds = _holdSecondsRemaining.Value;
        int maxSel = Math.Max(1, MaxSelection);

        // Tier legend
        var legendItems = new NodeList();
        for (int i = 0; i < tiers.Count; i++)
        {
            var tier = tiers[i];
            legendItems.Add(new Div
            {
                Class = "inline-flex items-center gap-2 text-xs text-secondary",
                Children =
                [
                    new Span { Class = BlockParts.Cn("size-3.5 rounded-[4px] border inline-block", tier.SwatchClass) },
                    new UIText(tier.Label + " · " + BlockParts.FormatCurrency(tier.Price)),
                ],
            });
        }
        legendItems.Add(new Div
        {
            Class = "inline-flex items-center gap-2 text-xs text-muted",
            Children =
            [
                new Span { Class = "size-3.5 rounded-[4px] bg-surface-muted border border-border-subtle opacity-45 inline-block" },
                new UIText("Taken"),
            ],
        });

        // Stage bar
        var stageBar = new Div
        {
            Class = "mx-auto w-3/4 rounded-pill border border-border bg-surface-muted/80 py-1.5 text-center text-[11px] font-semibold uppercase tracking-[0.2em] text-muted",
            Children = [new UIText("Stage")],
        };

        // Group seats by row preserving declaration order.
        var rowOrder = new List<string>();
        var rowGroups = new Dictionary<string, List<SeatItem>>(StringComparer.Ordinal);
        for (int i = 0; i < seats.Count; i++)
        {
            var seat = seats[i];
            if (!rowGroups.TryGetValue(seat.Row, out var group))
            {
                group = new List<SeatItem>();
                rowGroups[seat.Row] = group;
                rowOrder.Add(seat.Row);
            }
            group.Add(seat);
        }

        var rowsList = new NodeList();
        for (int r = 0; r < rowOrder.Count; r++)
        {
            string rowLabel = rowOrder[r];
            var rowSeats = rowGroups[rowLabel];

            var seatButtons = new NodeList
            {
                new Span { Class = "w-5 text-xs font-semibold text-muted text-center shrink-0", Children = [new UIText(rowLabel)] },
            };

            for (int c = 0; c < rowSeats.Count; c++)
            {
                if (rowSeats.Count >= 8 && c == rowSeats.Count / 2)
                {
                    seatButtons.Add(new Span { Class = "w-4 shrink-0" }); // Center aisle
                }

                var seat = rowSeats[c];
                var tier = FindTier(tiers, seat.TierId);
                string seatId = seat.Id;
                bool isTaken = seat.Taken;
                bool isSel = selected.Contains(seatId);

                string seatClass = isTaken
                    ? "size-8 rounded-control border border-border-subtle bg-surface-muted/60 text-[11px] text-muted/40 cursor-not-allowed line-through"
                    : isSel
                        ? "size-8 rounded-control border border-foreground bg-foreground text-background text-[11px] font-semibold shadow-resting cursor-pointer scale-105 transition-transform"
                        : BlockParts.Cn("size-8 rounded-control border text-[11px] font-medium cursor-pointer hover:border-foreground transition-colors", tier.SwatchClass);

                var btn = new UIButton
                {
                    Class = seatClass,
                    OnClick = isTaken ? null : _ => ToggleSeat(seatId, tier, maxSel),
                    Children = [new UIText(seat.Number.ToString(CultureInfo.InvariantCulture))],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["aria-label"] = "Seat " + seatId + ", " + tier.Label + ", " + (isTaken ? "Taken" : (isSel ? "Selected" : "Available"));
                btn.Attributes["aria-pressed"] = isSel ? "true" : "false";
                if (isTaken) btn.Attributes["disabled"] = "true";
                seatButtons.Add(btn);
            }

            rowsList.Add(new Div { Class = "flex items-center justify-center gap-1.5", Children = seatButtons });
        }

        // Compute totals and selected chips (ignore any default ids not in custom seat list).
        var sortedSelected = new List<string>();
        foreach (string id in selected)
        {
            if (seatLookup.ContainsKey(id)) sortedSelected.Add(id);
        }
        sortedSelected.Sort(StringComparer.Ordinal);
        double ticketsSubtotal = 0;
        var chips = new NodeList();
        for (int i = 0; i < sortedSelected.Count; i++)
        {
            string id = sortedSelected[i];
            var tier = FindTier(tiers, seatLookup[id].TierId);
            ticketsSubtotal += tier.Price;
            string capturedId = id;
            var chip = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:border-danger hover:text-danger cursor-pointer",
                OnClick = _ => RemoveSeat(capturedId),
                Children =
                [
                    new UIText(id + " · " + BlockParts.FormatCurrency(tier.Price)),
                    BlockParts.Glyph(ArcIcons.X, "size-3"),
                ],
            };
            chip.Attributes["type"] = "button";
            chips.Add(chip);
        }

        double serviceFees = sortedSelected.Count * ServiceFeePerSeat;
        double total = ticketsSubtotal + serviceFees;

        var summaryPanel = new Div
        {
            Class = "w-full lg:w-72 shrink-0 rounded-panel border border-border bg-surface-raised p-4 flex flex-col gap-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Selected seats")] },
                        new Badge { Variant = sortedSelected.Count >= maxSel ? BadgeVariant.Warning : BadgeVariant.Default, Children = [new UIText(sortedSelected.Count.ToString(CultureInfo.InvariantCulture) + " / " + maxSel.ToString(CultureInfo.InvariantCulture))] },
                    ],
                },
                sortedSelected.Count > 0
                    ? new Div { Class = "flex flex-wrap gap-1.5", Children = chips }
                    : new Div { Class = "text-xs text-muted py-2", Children = [new UIText("Click any available seat on the floor plan to add it to your order.")] },
                new Div
                {
                    Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-3 text-xs",
                    Children =
                    [
                        SummaryRow("Seats (" + sortedSelected.Count.ToString(CultureInfo.InvariantCulture) + ")", BlockParts.FormatCurrency(ticketsSubtotal, "$", 2)),
                        SummaryRow("Venue & booking fees", BlockParts.FormatCurrency(serviceFees, "$", 2)),
                        new Div
                        {
                            Class = "flex items-center justify-between pt-2 mt-1 border-t border-border-subtle text-sm font-semibold text-foreground",
                            Children =
                            [
                                new Span { Children = [new UIText("Total")] },
                                new Span { Class = "tabular-nums", Children = [new UIText(BlockParts.FormatCurrency(total, "$", 2))] },
                            ],
                        },
                    ],
                },
                reserved
                    ? new Div
                    {
                        Class = "rounded-control border border-success/40 bg-success-subtle px-3 py-2 text-xs text-success font-medium flex items-center gap-2 tabular-nums",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0"),
                            new UIText("Held " + sortedSelected.Count.ToString(CultureInfo.InvariantCulture) + " seat(s) for " + FormatCountdown(holdSeconds) + "."),
                        ],
                    }
                    : new Button
                    {
                        Variant = ButtonVariant.Primary,
                        Disabled = sortedSelected.Count == 0,
                        Class = "w-full justify-center",
                        OnClick = _ => StartHold(sortedSelected.Count, total),
                        Children = [new UIText("Reserve seats")],
                    },
                sortedSelected.Count > 0
                    ? new Button
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Class = "w-full justify-center",
                        OnClick = _ =>
                        {
                            StopHoldTimer();
                            _selected.Value = new HashSet<string>(StringComparer.Ordinal);
                            _reserved.Value = false;
                            _announcement.Value = "Cleared seat selection.";
                        },
                        Children = [new UIText("Clear selection")],
                    }
                    : new Div(),
            ],
        };

        var mainGrid = new Div
        {
            Class = "p-5 flex flex-col lg:flex-row gap-6",
            Children =
            [
                new Div
                {
                    Class = "flex-1 flex flex-col gap-4 min-w-0",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center justify-center gap-4", Children = legendItems },
                        stageBar,
                        new Div { Class = "flex flex-col gap-2 py-2 overflow-x-auto", Children = rowsList },
                    ],
                },
                summaryPanel,
            ],
        };

        return BlockParts.Shell(
            "arc-block-seat-map",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(VenueTitle, EventSubtitle, new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Interactive Map")] }, ArcIcons.LayoutGrid),
                mainGrid,
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void StartHold(int count, double total)
    {
        StopHoldTimer();
        _holdSecondsRemaining.Value = DefaultHoldSeconds;
        _reserved.Value = true;
        _announcement.Value = "Reserved " + count.ToString(CultureInfo.InvariantCulture) + " seats totaling " + BlockParts.FormatCurrency(total, "$", 2);
        ScheduleHoldTick();
    }

    private void ScheduleHoldTick()
    {
        if (!IsMounted || !_reserved.Peek() || Root?.Clock is not { } clock) return;
        _holdTimer = clock.Schedule(TimeSpan.FromSeconds(1), () =>
        {
            _holdTimer = null;
            if (!IsMounted || !_reserved.Peek()) return;
            int next = _holdSecondsRemaining.Peek() - 1;
            if (next <= 0)
            {
                _holdSecondsRemaining.Value = 0;
                _reserved.Value = false;
                _announcement.Value = "Seat hold expired.";
                return;
            }
            _holdSecondsRemaining.Value = next;
            ScheduleHoldTick();
        });
    }

    private void StopHoldTimer()
    {
        _holdTimer?.Dispose();
        _holdTimer = null;
    }

    private static string FormatCountdown(int totalSeconds)
    {
        int clamped = Math.Max(0, totalSeconds);
        int mins = clamped / 60;
        int secs = clamped % 60;
        return mins.ToString("00", CultureInfo.InvariantCulture) + ":" + secs.ToString("00", CultureInfo.InvariantCulture);
    }

    private void ToggleSeat(string seatId, SeatTier tier, int maxSel)
    {
        var next = new HashSet<string>(_selected.Peek(), StringComparer.Ordinal);
        StopHoldTimer();
        _reserved.Value = false;
        if (next.Remove(seatId))
        {
            _selected.Value = next;
            _announcement.Value = "Removed seat " + seatId;
            return;
        }

        if (next.Count >= maxSel)
        {
            _announcement.Value = "Maximum of " + maxSel.ToString(CultureInfo.InvariantCulture) + " seats reached.";
            return;
        }

        next.Add(seatId);
        _selected.Value = next;
        _announcement.Value = "Selected seat " + seatId + " (" + tier.Label + ", " + BlockParts.FormatCurrency(tier.Price) + ")";
    }

    private void RemoveSeat(string seatId)
    {
        var next = new HashSet<string>(_selected.Peek(), StringComparer.Ordinal);
        if (next.Remove(seatId))
        {
            StopHoldTimer();
            _selected.Value = next;
            _reserved.Value = false;
            _announcement.Value = "Removed seat " + seatId;
        }
    }

    private static SeatTier FindTier(IReadOnlyList<SeatTier> tiers, string id)
    {
        for (int i = 0; i < tiers.Count; i++)
        {
            if (tiers[i].Id == id) return tiers[i];
        }
        return tiers[0];
    }

    private static Div SummaryRow(string label, string value) => new()
    {
        Class = "flex items-center justify-between text-secondary",
        Children =
        [
            new Span { Children = [new UIText(label)] },
            new Span { Class = "font-medium text-foreground tabular-nums", Children = [new UIText(value)] },
        ],
    };
}
