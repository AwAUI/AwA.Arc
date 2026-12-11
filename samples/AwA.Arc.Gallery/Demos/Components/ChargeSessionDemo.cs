using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ChargeSessionDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "ChargeSession",
            new SpecialDemoItem(
                "ChargeSession",
                "Live EV/device charging session card with brushed-metal charger, arc-length energy packets, draggable charge limit marker, tapering power curve, 2x2 tabular telemetry, responsive container breakpoints, and crossfading action button.",
                static () => new ChargeSessionDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ChargeSession"/> recreating all 5 official demos:
/// Preview, Accent &amp; speed, Fleet &amp; events, Narrow, and Reduced motion.
/// </summary>
public sealed partial class ChargeSessionDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Every default: an invented rapid charger (82 kWh pack, 180 kW peak) charging from 28% toward an 80% limit. Drag on the pack or the curve to move the limit, or stop and resume charging."),
        ("Accent & speed", "A custom accent (#1F9E6E) for the energy, fill, LED, and travelled curve; Speed multiplies simulated time (Hold = 0 holds charge while packets flow) and Paused freezes everything on the current frame."),
        ("Fleet & events", "A depot van charging in euros with German number formats (de-DE). The log below mirrors what a backend receives: every state change with its figures, and the settled limit 350 ms after a drag or key press."),
        ("Narrow", "The card follows its own width: side-by-side from 640 px, stacked below it (520 px), and compact at 420 px and under (340 px: tighter padding, smaller figures, full-width button)."),
        ("Reduced motion", "Under reduced motion the session holds still at its start: packets rest evenly along the path and breathe in opacity while charging, and Stop, Resume, and Limit update immediately."),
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
            btn.Attributes["data-slot"] = $"charge-session-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ChargeSessionAccentAndSpeedView { Key = "cs-tab-accent-speed" },
            2 => new ChargeSessionFleetEventsView { Key = "cs-tab-fleet-events" },
            3 => new ChargeSessionNarrowView { Key = "cs-tab-narrow" },
            4 => new ChargeSessionReducedMotionView { Key = "cs-tab-reduced" },
            _ => new ChargeSessionPreviewView { Key = "cs-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 520px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[640px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c>: default rapid charger card.</summary>
internal sealed partial class ChargeSessionPreviewView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full justify-center",
        Children = [new ChargeSession()],
    };
}

/// <summary>Official <c>AccentAndSpeed.axaml</c>: custom accent + Speed segmented picker + Paused switch.</summary>
internal sealed partial class ChargeSessionAccentAndSpeedView : Component
{
    private static readonly SegmentedOption[] s_speedOptions =
    [
        new("0", "Hold"),
        new("1", "1×"),
        new("3", "3×"),
    ];

    private readonly State<string> _speedKey = new("1");
    private readonly State<bool> _paused = new(false);

    protected override Node Build()
    {
        double speed = _speedKey.Value switch
        {
            "0" => 0.0,
            "3" => 3.0,
            _ => 1.0,
        };
        bool paused = _paused.Value;

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 880px;",
            Children =
            [
                new ChargeSession
                {
                    Title = "Courtyard post 2",
                    Location = "Orchard Row car park, 120 kW",
                    Capacity = 58,
                    MaxPower = 120,
                    StartCharge = 42,
                    Limit = 85,
                    TaperAt = 60,
                    AccentColor = Color.FromRgb(0x1F, 0x9E, 0x6E),
                    Speed = speed,
                    IsPaused = paused,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-3",
                    Children =
                    [
                        new ArcSegmentedControl
                        {
                            Options = s_speedOptions,
                            Value = _speedKey.Value,
                            ValueChanged = v => _speedKey.Value = v,
                            Size = ControlSize.Small,
                        },
                        new ArcSwitch
                        {
                            Label = "Paused",
                            Checked = paused,
                            CheckedChanged = v => _paused.Value = v,
                        },
                    ],
                },
            ],
        };
    }
}

/// <summary>Official <c>FleetEvents.axaml</c> / <c>FleetEvents.axaml.cs</c>: German EUR depot van + live event log.</summary>
internal sealed partial class ChargeSessionFleetEventsView : Component
{
    private static readonly CultureInfo s_german = global::AwA.Arc.ArcCulture.Get("de-DE");
    private readonly List<string> _entries = new();
    private readonly State<string> _log = new("Waiting for the first event…");

    private void OnStateChanged(ChargeSessionStateChangedEventArgs e)
    {
        ChargeSessionDetail d = e.Detail;
        string what = e.IsNewSession ? "new session" : e.State.ToString().ToLowerInvariant();
        Write($"{what}: {d.Charge.ToString("0.0", s_german)}%, {d.EnergyAdded.ToString("0.0", s_german)} kWh, "
            + $"{d.Cost.ToString("0.00", s_german)} €, limit {d.Limit:0}%");
    }

    private void OnLimitChanged(ChargeSessionLimitChangedEventArgs e)
        => Write(FormattableString.Invariant($"limit set to {e.Limit:0}%"));

    private void Write(string text)
    {
        _entries.Add(text);
        if (_entries.Count > 4)
        {
            _entries.RemoveAt(0);
        }
        _log.Value = string.Join("  ·  ", _entries);
    }

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col items-center gap-3",
        Style = "max-width: 880px;",
        Children =
        [
            new ChargeSession
            {
                Title = "Fleet van 14",
                Location = "Westbrook yard, 50 kW",
                Capacity = 64,
                MaxPower = 50,
                StartCharge = 15,
                Limit = 90,
                Rate = 0.31m,
                Currency = "EUR",
                Locale = "de-DE",
                Speed = 4,
                StateChanged = OnStateChanged,
                LimitChanged = OnLimitChanged,
            },
            new UIText(_log.Value)
            {
                Class = "w-full text-sm text-muted tabular-nums",
                Style = "font-size: 14px; line-height: 19.6px;",
            },
        ],
    };
}

/// <summary>Official <c>Narrow.axaml</c>: 520 px stacked card + 340 px compact card side-by-side.</summary>
internal sealed partial class ChargeSessionNarrowView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex flex-wrap items-start justify-center w-full",
        Style = "gap: 24px;",
        Children =
        [
            new ChargeSession
            {
                Width = 520,
                Title = "Kerbside unit 31",
                Location = "Fenwick Street, 22 kW",
                Capacity = 52,
                MaxPower = 22,
                StartCharge = 46,
                Limit = 90,
                Rate = 0.29m,
            },
            new ChargeSession
            {
                Width = 340,
                Title = "Scooter bay B",
                Location = "Campus garage, 3 kW",
                Capacity = 2.4,
                MaxPower = 3,
                StartCharge = 22,
                Limit = 100,
                MinLimit = 60,
                Rate = 0.25m,
                Currency = "GBP",
                Locale = "en-GB",
            },
        ],
    };
}

/// <summary>Official <c>ReducedMotion.axaml</c>: reduced-motion session with breathing resting packets.</summary>
internal sealed partial class ChargeSessionReducedMotionView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full justify-center",
        Children =
        [
            new ChargeSession
            {
                MotionLevel = ArcMotionLevel.Reduced,
                Title = "Basement charger 1",
                Location = "Harlow Court, 11 kW",
                Capacity = 40,
                MaxPower = 11,
                StartCharge = 57,
                Limit = 90,
                Rate = 0.33m,
            },
        ],
    };
}
