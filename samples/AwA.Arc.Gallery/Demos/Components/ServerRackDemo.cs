using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="ServerRack"/>, registered via both
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> (<c>"special-server-rack"</c>) and
/// <see cref="ComponentDemoRegistry.RegisterSpecialItem"/> (<c>"special-data"</c> / <c>"ServerRack"</c>).
/// </summary>
public static partial class ServerRackDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("server-rack", BuildSpec);
        ComponentDemoRegistry.RegisterComponent("special-server-rack", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-data",
            "ServerRack",
            new SpecialDemoItem(
                "ServerRack",
                "Interactive brushed-aluminum infrastructure rack with 1U/2U servers, spinning twin fans behind honeycomb grilles, 24-port switch LEDs, 12-bay storage shelf, spring-physics telescopic slide-out telemetry drawers, live Catmull-Rom sparklines, and full power-cycle sequences.",
                static () => new ServerRackDemoShowcase()));
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Rack B4 — Live Fleet",
                "Zero-config 11U rack with a 24-port switch, 1U web/API/cache servers, 2U dual-fan database servers, and a 2U 12-bay storage shelf. Click or drag any faceplate downward to pull it out on telescopic rails; click a power button or Power cycle on the lid to run a full restart.",
                _ => new ServerRackInteractiveView(),
                """
                new ServerRack
                {
                    Title = "Rack B4",
                    Location = "Frankfurt, hall 2, row C",
                    AutoOpenFault = true,
                    OnPowerCycleRequested = e => Log($"Power cycling {e.Unit.Name}"),
                    OnUnitStatusChanged = e => Log($"{e.UnitId}: {e.OldStatus} -> {e.NewStatus}"),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Custom Cluster & Fault Injection",
                "Provide your own ServerRackUnit fleet and mutate unit Status at runtime to trigger LED jolts, fault chip shakes, live status announcements, and recovery light-sweep glints.",
                _ => new ServerRackCustomFleetView(),
                """
                var units = new ServerRackUnit[]
                {
                    new() { Id = "edge-sw", Name = "edge-sw", Role = "Top of rack switch", Kind = ServerRackUnitKind.Switch, Load = 0.30, Network = 22 },
                    new() { Id = "app-01", Name = "app-01", Role = "Checkout API", Load = 0.52, Memory = 0.61, Network = 1.8, UptimeDays = 12 },
                    new() { Id = "pg-01", Name = "pg-01", Role = "Postgres primary", Size = 2, Load = 0.66, Memory = 0.80, Network = 3.2 },
                    new() { Id = "san-01", Name = "san-01", Role = "NVMe array", Kind = ServerRackUnitKind.Storage, Size = 2, Load = 0.22, Memory = 0.45, Network = 6.4 },
                };

                new ServerRack
                {
                    Title = "Rack A2",
                    Location = "Amsterdam, hall 1",
                    Units = units,
                    Accent = Oklch.ToColor(0.65, 0.17, 225),
                };
                """),
            new ComponentDemoSection(
                "Compact Narrow & Reduced Motion",
                "Under 480 px the rack smoothly tightens padding, U-height, ears, and readout width; under Reduced motion drawers snap cleanly and idle telemetry holds steady.",
                _ => new ServerRackCompactAndReducedView(),
                """
                new ServerRack
                {
                    Title = "Edge Closet",
                    Location = "Zurich, pop 3",
                    WidthHint = 420f,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                };
                """),
        ],
        [
            new("Units / ItemsSource", "IReadOnlyList<ServerRackUnit>?", "8 default units", "Rack devices ordered top-to-bottom; omit for the built-in 11U sample fleet with api-03 in fault."),
            new("Title", "string", "\"Rack B4\"", "Rack name displayed as the card heading."),
            new("Location", "string?", "\"Frankfurt, hall 2, row C\"", "Site subtitle; total rack height in U is appended automatically. Set empty or null to hide."),
            new("OpenUnitId", "string?", "null", "Controlled identifier of the currently open drawer, or null when all drawers are closed."),
            new("DefaultOpenUnitId", "string?", "null", "Unit that automatically slides open after entrance when OpenUnitId is unset."),
            new("AutoOpenFault", "bool", "true", "Automatically slides out the first faulty unit shortly after entrance when no open unit is set."),
            new("RestartDuration", "TimeSpan", "2800 ms", "Duration of the power-cycle sequence: shutdown, off, lamp test, and boot (minimum 800 ms)."),
            new("Speed", "double", "1.0", "Telemetry speed multiplier for LED blinks, fan rotation, and sparkline scrolling."),
            new("IsPaused", "bool", "false", "Freezes live telemetry on its current frame while drawers, drags, and power cycles remain interactive."),
            new("Accent", "Color?", "null", "Optional override for activity LEDs, LCD readouts, and sparklines (defaults to theme Series1)."),
            new("HintText", "string?", "\"Click a unit or drag...\"", "Instructional caption below the stage; set empty or null to hide."),
            new("OnOpenUnitChanged / OpenUnitChanged", "Action / Event", "null", "Raised when a drawer opens, switches to another unit, or closes."),
            new("OnPowerCycleRequested / PowerCycleRequested", "Action / Event", "null", "Raised when a power cycle starts from a button or PowerCycle(unitId)."),
            new("OnUnitStatusChanged / UnitStatusChanged", "Action / Event", "null", "Raised when a unit enters Restarting or returns to Healthy."),
        ],
        Guidance: "Use ServerRack for infrastructure health dashboards, colocation status pages, and interactive incident drills where operators need both fleet-wide glanceability (status chip, kW draw, per-unit LEDs and readouts) and deep per-host telemetry without leaving the overview.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "ServerRack",
        [
            new PlaygroundKnob("Title", PlaygroundKnobKind.Text, "Rack B4", Group: "Content"),
            new PlaygroundKnob("Location", PlaygroundKnobKind.Text, "Frankfurt, hall 2, row C", Group: "Content"),
            new PlaygroundKnob("Speed", PlaygroundKnobKind.Number, 1.0, Group: "Simulation", Min: 0.0, Max: 3.0, Step: 0.25),
            new PlaygroundKnob("RestartMs", PlaygroundKnobKind.Number, 2800.0, Group: "Simulation", Min: 800, Max: 5000, Step: 200, IsInteger: true),
            new PlaygroundKnob("AutoOpenFault", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "State"),
        ],
        (knobs, _) =>
        {
            string title = knobs.TryGetValue("Title", out var tv) ? Convert.ToString(tv, CultureInfo.InvariantCulture) ?? "Rack B4" : "Rack B4";
            string loc = knobs.TryGetValue("Location", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Frankfurt, hall 2, row C";
            double speed = knobs.TryGetValue("Speed", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 1.0;
            int restartMs = knobs.TryGetValue("RestartMs", out var rm) ? Convert.ToInt32(rm, CultureInfo.InvariantCulture) : 2800;
            bool autoOpen = !knobs.TryGetValue("AutoOpenFault", out var ao) || Convert.ToBoolean(ao, CultureInfo.InvariantCulture);
            bool paused = knobs.TryGetValue("IsPaused", out var pv) && Convert.ToBoolean(pv, CultureInfo.InvariantCulture);

            return new Div
            {
                Class = "w-full max-w-[704px]",
                Children =
                [
                    new ServerRack
                    {
                        Title = title,
                        Location = loc,
                        Speed = speed,
                        RestartDuration = TimeSpan.FromMilliseconds(restartMs),
                        AutoOpenFault = autoOpen,
                        IsPaused = paused,
                    },
                ],
            };
        },
        knobs =>
        {
            string title = knobs.TryGetValue("Title", out var tv) ? Convert.ToString(tv, CultureInfo.InvariantCulture) ?? "Rack B4" : "Rack B4";
            double speed = knobs.TryGetValue("Speed", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 1.0;
            bool paused = knobs.TryGetValue("IsPaused", out var pv) && Convert.ToBoolean(pv, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<ServerRack Title=\"{title}\" Speed=\"{speed:0.##}\" IsPaused=\"{(paused ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string title = knobs.TryGetValue("Title", out var tv) ? Convert.ToString(tv, CultureInfo.InvariantCulture) ?? "Rack B4" : "Rack B4";
            string loc = knobs.TryGetValue("Location", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Frankfurt, hall 2, row C";
            double speed = knobs.TryGetValue("Speed", out var sv) ? Convert.ToDouble(sv, CultureInfo.InvariantCulture) : 1.0;
            int restartMs = knobs.TryGetValue("RestartMs", out var rm) ? Convert.ToInt32(rm, CultureInfo.InvariantCulture) : 2800;
            bool autoOpen = !knobs.TryGetValue("AutoOpenFault", out var ao) || Convert.ToBoolean(ao, CultureInfo.InvariantCulture);
            bool paused = knobs.TryGetValue("IsPaused", out var pv) && Convert.ToBoolean(pv, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new ServerRack
                {
                    Title = "{{title}}",
                    Location = "{{loc}}",
                    Speed = {{speed:0.##}},
                    RestartDuration = TimeSpan.FromMilliseconds({{restartMs}}),
                    AutoOpenFault = {{(autoOpen ? "true" : "false")}},
                    IsPaused = {{(paused ? "true" : "false")}},
                };
                """);
        });
}

/// <summary>
/// Multi-tab showcase used inside the Special Data group page.
/// </summary>
public sealed partial class ServerRackDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Rack B4", "Default 11U fleet (8 units, api-03 in fault). Click or drag any faceplate downward to pull out its telescopic telemetry drawer; click a power button or Power cycle to watch shutdown, lamp test, boot, and recovery glint."),
        ("Custom fleet", "4-unit edge cluster with live fault injection and telemetry pause controls — watch the status chip shake on fault and pop with an expanding recovery ring when all units return healthy."),
        ("Narrow", "Compact 420 px container: tighter U-height, ears, padding, and LCD readouts while preserving full drag physics and telemetry sparklines."),
        ("Reduced motion", "Under reduced motion drawers snap cleanly without spring overshoot, fan rotors stay crisp, and status updates avoid shake/pop animations."),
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
            btn.Attributes["data-slot"] = $"server-rack-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ServerRackCustomFleetView { Key = "sr-tab-custom" },
            2 => new ServerRackNarrowView { Key = "sr-tab-narrow" },
            3 => new ServerRackReducedView { Key = "sr-tab-reduced" },
            _ => new ServerRackInteractiveView { Key = "sr-tab-default" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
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
                    Class = "max-w-[620px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

internal sealed partial class ServerRackInteractiveView : Component
{
    private ServerRack? _rack;
    private readonly State<bool> _paused = new(false);
    private readonly State<string> _eventLog = new("Click or drag any unit down to inspect live telemetry, or trigger a fault below.");

    protected override Node Build() => new Div
    {
        Class = "flex w-full max-w-[704px] flex-col items-center gap-3",
        Children =
        [
            new ServerRack
            {
                IsPaused = _paused.Value,
                OnReady = r => _rack = r,
                OnOpenUnitChanged = e => _eventLog.Value = e.NewUnitId is null
                    ? "All drawers closed."
                    : $"Inspecting {e.NewUnitId} on telescopic rails.",
                OnPowerCycleRequested = e => _eventLog.Value = $"Power cycling {e.Unit.Name}...",
                OnUnitStatusChanged = e => _eventLog.Value = $"{e.UnitId}: {e.OldStatus} -> {e.NewStatus}",
            },
            new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Children = [new UIText("Raise fault on db-01")],
                        OnClick = _ =>
                        {
                            _rack?.SetUnitStatus("db-01", ServerRackUnitStatus.Error);
                            _rack?.OpenUnit("db-01");
                            _eventLog.Value = "Fault raised on db-01 (Checkpoint stalled).";
                        },
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Children = [new UIText("Power cycle api-03")],
                        OnClick = _ => _rack?.PowerCycle("api-03"),
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Children = [new UIText(_paused.Value ? "Resume telemetry" : "Pause telemetry")],
                        OnClick = _ => _paused.Value = !_paused.Value,
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        Children = [new UIText("Close drawer")],
                        OnClick = _ => _rack?.CloseUnit(),
                    },
                ],
            },
            new UIText(_eventLog.Value)
            {
                Class = "text-center text-xs text-muted tabular-nums",
            },
        ],
    };
}

internal sealed partial class ServerRackCustomFleetView : Component
{
    private readonly ServerRackUnit[] _units =
    [
        new() { Id = "edge-sw", Name = "edge-sw", Role = "Top of rack switch", Kind = ServerRackUnitKind.Switch, Size = 1, Load = 0.30, Memory = 0.28, Network = 22.0, UptimeDays = 184, Issue = "SFP+ transceiver optical power low" },
        new() { Id = "app-01", Name = "app-01", Role = "Checkout API", Size = 1, Load = 0.52, Memory = 0.61, Network = 1.8, UptimeDays = 12, Issue = "Upstream payment gateway timeout spike" },
        new() { Id = "pg-01", Name = "pg-01", Role = "Postgres primary", Size = 2, Load = 0.66, Memory = 0.80, Network = 3.2, UptimeDays = 94, Issue = "Autovacuum wraparound guard active" },
        new() { Id = "san-01", Name = "san-01", Role = "NVMe array", Kind = ServerRackUnitKind.Storage, Size = 2, Load = 0.22, Memory = 0.45, Network = 6.4, UptimeDays = 240, Issue = "Shelf bay 4 SMART media error" },
    ];

    private ServerRack? _rack;

    protected override Node Build() => new Div
    {
        Class = "flex w-full max-w-[704px] flex-col items-center gap-3",
        Children =
        [
            new ServerRack
            {
                Title = "Rack A2",
                Location = "Amsterdam, hall 1",
                Units = _units,
                AutoOpenFault = false,
                Accent = Oklch.ToColor(0.65, 0.17, 225),
                OnReady = r => _rack = r,
            },
            new Div
            {
                Class = "flex flex-wrap items-center justify-center gap-2",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Children = [new UIText("Fault app-01")],
                        OnClick = _ =>
                        {
                            _units[1].Status = ServerRackUnitStatus.Error;
                            _rack?.OpenUnit("app-01");
                        },
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Children = [new UIText("Recover app-01")],
                        OnClick = _ => _rack?.PowerCycle("app-01"),
                    },
                ],
            },
        ],
    };
}

internal sealed partial class ServerRackNarrowView : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto",
        Style = "width: 420px;",
        Children =
        [
            new ServerRack
            {
                Title = "Edge Closet",
                Location = "Zurich, pop 3",
                WidthHint = 420f,
                AutoOpenFault = false,
            },
        ],
    };
}

internal sealed partial class ServerRackReducedView : Component
{
    protected override Node Build() => new Div
    {
        Class = "w-full max-w-[704px]",
        Children =
        [
            new ServerRack
            {
                Title = "Rack B4 (Reduced)",
                Location = "Frankfurt, hall 2, row C",
                MotionLevelOverride = ArcMotionLevel.Reduced,
                DefaultOpenUnitId = "api-03",
            },
        ],
    };
}

internal sealed partial class ServerRackCompactAndReducedView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col items-center gap-6",
        Children =
        [
            new ServerRackNarrowView(),
            new ServerRackReducedView(),
        ],
    };
}
