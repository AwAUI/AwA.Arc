using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class BookingPillDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-data",
            "BookingPill",
            new SpecialDemoItem(
                "BookingPill",
                "A compact booking bar: where, when and who in one pill, with a gliding raised chip, spring-expanding search button, custom calendar range band, and rolling guest counters.",
                static () => new BookingPillDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="BookingPill"/> recreating both official demos
/// (<c>Preview.axaml</c> and <c>Prefilled.axaml</c>) plus an interactive <c>Playground</c> tab for culture and motion levels.
/// </summary>
public sealed partial class BookingPillDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Open a segment: the pill widens around it and its picker opens below. Picking a place moves on to the dates, then the guests."),
        ("Prefilled", "Every value is a two-way property: here the pill starts filled in, with its own words for the segments (Destination, Stay, Party, Find rooms)."),
        ("Playground", "Switch locale (en-US, de-DE, fr-FR), motion level (Full, Reduced, Off), or jump directly to any segment picker."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"booking-pill-demo-tab-{Tabs[i].Label.ToLowerInvariant()}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new BookingPillPrefilledDemoView { Key = "bp-tab-prefilled" },
            2 => new BookingPillPlaygroundDemoView { Key = "bp-tab-playground" },
            _ => new BookingPillPreviewDemoView { Key = "bp-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 600px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full flex-1 flex-col items-center justify-start pt-4",
                    Style = "min-height: 480px;",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c> demo.</summary>
internal sealed partial class BookingPillPreviewDemoView : Component
{
    private static readonly BookingPlace[] s_places =
    [
        new("Lisbon", "Old town by the river"),
        new("Kyoto", "Temples and quiet lanes"),
        new("Reykjavik", "Hot springs and long light"),
        new("Oaxaca", "Markets in the valley"),
        new("Hobart", "Harbour and hills"),
        new("Tbilisi", "Balconies and baths"),
    ];

    private readonly State<string> _readout = new("Nothing searched yet.");

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full max-w-[720px] flex-col items-center gap-4",
            Children =
            [
                new BookingPill
                {
                    Places = s_places,
                    OnSearchRequested = e =>
                    {
                        var culture = global::AwA.Arc.ArcCulture.Get("en-US");
                        string where = e.Place ?? "anywhere";
                        string when = e.CheckIn is { } from && e.CheckOut is { } to
                            ? $"{from.ToString("MMM d", culture)} to {to.ToString("MMM d", culture)}"
                            : "any dates";
                        int who = e.Adults + e.Children;
                        _readout.Value = $"Searching {where}, {when}, {who} guest{(who == 1 ? "" : "s")}.";
                    },
                },
                new UIText(_readout.Value)
                {
                    Class = "text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Prefilled.axaml</c> / <c>Prefilled.axaml.cs</c> demo.</summary>
internal sealed partial class BookingPillPrefilledDemoView : Component
{
    private static readonly BookingPlace[] s_places =
    [
        new("Hobart", "Harbour and hills"),
        new("Lisbon", "Old town by the river"),
        new("Kyoto", "Temples and quiet lanes"),
    ];

    private readonly DateOnly _start = DateOnly.FromDateTime(DateTime.Today).AddDays(14);
    private readonly State<string?> _readout = new((string?)null);

    protected override Node Build()
    {
        var children = new NodeList(2)
        {
            new BookingPill
            {
                Class = "max-w-[640px]",
                PlaceLabel = "Destination",
                DatesLabel = "Stay",
                GuestsLabel = "Party",
                SearchText = "Find rooms",
                Place = "Hobart",
                CheckIn = _start,
                CheckOut = _start.AddDays(4),
                Adults = 2,
                Children = 1,
                Places = s_places,
                OnSearchRequested = e =>
                {
                    var culture = global::AwA.Arc.ArcCulture.Get("en-US");
                    string where = e.Place ?? "anywhere";
                    string when = e.CheckIn is { } from && e.CheckOut is { } to
                        ? $"{from.ToString("MMM d", culture)} to {to.ToString("MMM d", culture)}"
                        : "any dates";
                    int who = e.Adults + e.Children;
                    _readout.Value = $"Finding rooms in {where}, {when}, {who} guest{(who == 1 ? "" : "s")}.";
                },
            },
        };

        if (!string.IsNullOrEmpty(_readout.Value))
        {
            children.Add(new UIText(_readout.Value)
            {
                Class = "text-center text-xs text-muted",
            });
        }

        return new Div
        {
            Class = "flex w-full max-w-[640px] flex-col items-center gap-4",
            Children = children,
        };
    }
}

/// <summary>Interactive playground for testing culture, motion levels, and programmatic segment switching.</summary>
internal sealed partial class BookingPillPlaygroundDemoView : Component
{
    private readonly State<string> _culture = new("en-US");
    private readonly State<ArcMotionLevel> _motion = new(ArcMotionLevel.Full);
    private readonly State<BookingPillPart> _openPart = new(BookingPillPart.None);

    private static readonly string[] s_cultures = ["en-US", "de-DE", "fr-FR"];
    private static readonly ArcMotionLevel[] s_motions = [ArcMotionLevel.Full, ArcMotionLevel.Reduced, ArcMotionLevel.Off];

    protected override Node Build()
    {
        string culture = _culture.Value;
        var motion = _motion.Value;
        var openPart = _openPart.Value;

        var cultureButtons = new NodeList(s_cultures.Length);
        foreach (string c in s_cultures)
        {
            string captured = c;
            bool selected = string.Equals(culture, c, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer transition-colors",
                    selected ? "bg-foreground text-background" : "bg-surface border border-border text-secondary hover:bg-surface-muted"),
                OnClick = _ => _culture.Value = captured,
                Children = [new UIText(c)],
            };
            btn.Attributes["type"] = "button";
            cultureButtons.Add(btn);
        }

        var motionButtons = new NodeList(s_motions.Length);
        foreach (var m in s_motions)
        {
            var captured = m;
            bool selected = motion == m;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center rounded-pill px-2.5 py-1 text-xs font-medium cursor-pointer transition-colors",
                    selected ? "bg-foreground text-background" : "bg-surface border border-border text-secondary hover:bg-surface-muted"),
                OnClick = _ => _motion.Value = captured,
                Children = [new UIText(m.ToString())],
            };
            btn.Attributes["type"] = "button";
            motionButtons.Add(btn);
        }

        return new Div
        {
            Class = "flex w-full max-w-[720px] flex-col items-center gap-5",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children = [new UIText("Culture:") { Class = "text-xs text-muted" }, .. cultureButtons],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children = [new UIText("Motion:") { Class = "text-xs text-muted" }, .. motionButtons],
                        },
                    ],
                },
                new BookingPill
                {
                    CultureName = culture,
                    MotionLevelOverride = motion,
                    OpenPart = openPart,
                    OnOpenPartChanged = next => _openPart.Value = next,
                },
            ],
        };
    }
}
