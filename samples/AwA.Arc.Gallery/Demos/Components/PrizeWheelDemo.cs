using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class PrizeWheelDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-playful",
            "PrizeWheel",
            new SpecialDemoItem(
                "PrizeWheel",
                "Real-momentum prize wheel with peg-deflected spring pointer, charge-and-wind-back hub, radial typography, flying reward card, and odds breakdown.",
                static () => new PrizeWheelShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of all official ArcGallery <c>PrizeWheel</c> demos:
/// Preview (8-slice launch reward wheel), Server-drawn (single-spin conference giveaway with WinnerPicker),
/// and Wheel only (programmatic 300px raffle wheel with live peg counter).
/// </summary>
public sealed partial class PrizeWheelShowcase : Component
{
    private readonly State<string> _tab = new("preview");

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("server", "Server-drawn", activeTab == "server"),
                BuildTab("wheel-only", "Wheel only", activeTab == "wheel-only"),
            ],
        };
        tabs.Attributes["data-slot"] = "prize-wheel-demo-tabs";

        Node stage = activeTab switch
        {
            "server" => new PrizeWheelServerDemoView { Key = "pw-server" },
            "wheel-only" => new PrizeWheelWheelOnlyDemoView { Key = "pw-wheel-only" },
            _ => new PrizeWheelPreviewDemoView { Key = "pw-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _tab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"prize-wheel-demo-tab-{id}";
        return btn;
    }

    internal static Node BuildStage(Node content, string caption)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center rounded-panel border border-border-subtle bg-surface-muted/40 p-6",
                    Style = "min-height: 460px; overflow: visible;",
                    Children = [content],
                },
                new UIText(caption) { Class = "text-xs text-muted text-center" },
            ],
        };
    }
}

/// <summary>Official ArcGallery <c>Demos/Playful/PrizeWheel/Preview.axaml</c>.</summary>
internal sealed partial class PrizeWheelPreviewDemoView : Component
{
    private static readonly IReadOnlyList<PrizeWheelSegment> s_segments =
    [
        new("5-off", "5% off", "WHEEL-5OFF", 30.0, "On your next annual plan"),
        new("free-week", "Free week", "WHEEL-WEEK", 12.0, "Seven extra days on any plan"),
        new("25-off", "25% off", "WHEEL-25OFF", 18.0, "On your next annual plan"),
        new("team-plan", "Team plan", "WHEEL-TEAMYEAR", 1.0, "A full year of the team plan, free", IsFeatured: true),
        new("font-pack", "Font pack", "WHEEL-FONTS", 20.0, "Twelve display typefaces to keep"),
        new("extra-storage", "Extra storage", "WHEEL-50GB", 14.0, "Another 50 GB for six months"),
        new("3x-exports", "3x exports", "WHEEL-3XEXP", 3.0, "Triple export credits this quarter"),
        new("1-1-session", "1:1 session", "WHEEL-SESSION", 2.0, "Thirty minutes with a product designer"),
    ];

    protected override Node Build()
    {
        var wheel = new PrizeWheel
        {
            Label = "Launch reward wheel",
            SizesByWeight = false,
            Segments = s_segments,
            Style = "max-width: 880px;",
        };

        return PrizeWheelShowcase.BuildStage(
            wheel,
            "Flick the wheel, or hold Spin to wind it up and let go. Eight equal slices with their own odds; the rare top prize is featured.");
    }
}

/// <summary>Official ArcGallery <c>Demos/Playful/PrizeWheel/Server.axaml</c> + <c>Server.axaml.cs</c>.</summary>
internal sealed partial class PrizeWheelServerDemoView : Component
{
    private static readonly IReadOnlyList<PrizeWheelSegment> s_segments =
    [
        new("early-entry", "Early entry", "CONF-EARLY", 40.0, "Skip the queue at the keynote"),
        new("tote-bag", "Tote bag", "CONF-TOTE", 25.0, "Pick one up at the merch stand"),
        new("free-coffee", "Free coffee", "CONF-COFFEE", 20.0, "Any drink at the lounge bar"),
        new("workshop-seat", "Workshop seat", "CONF-SEAT", 14.0, "A reserved seat in any workshop"),
        new("vip-pass", "VIP pass", "CONF-VIP", 1.0, "Speaker dinner and backstage tour", IsFeatured: true),
    ];

    private readonly State<string> _readout = new("The server has drawn a prize.");
    private PrizeWheel? _wheel;
    private int _serverDraw = DrawRoll();

    private static int DrawRoll()
    {
        int roll = Random.Shared.Next(100);
        return roll < 40 ? 0 : roll < 65 ? 1 : roll < 85 ? 2 : roll < 99 ? 3 : 4;
    }

    private void OnReset(PointerEvent _)
    {
        _wheel?.ClearResult();
        _serverDraw = DrawRoll();
        _readout.Value = "The server has drawn a prize.";
    }

    protected override Node Build()
    {
        var wheel = new PrizeWheel
        {
            Label = "Conference giveaway wheel",
            Title = "Your welcome gift",
            Description = "One spin per badge. Show the code at the help desk.",
            SizesByWeight = false,
            IsSingleSpin = true,
            Segments = s_segments,
            WinnerPicker = _ => _serverDraw,
            OnReady = w => _wheel = w,
            OnSpinCompleted = (_, seg) => _readout.Value = $"Claimed: {seg.Label}",
            Style = "max-width: 880px;",
        };

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-3",
            Children =
            [
                new UIText(_readout.Value) { Class = "text-xs text-secondary" },
                new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    OnClick = OnReset,
                    Children = [new UIText("Reset the demo")],
                },
            ],
        };

        return PrizeWheelShowcase.BuildStage(
            new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Style = "max-width: 880px; overflow: visible;",
                Children = [wheel, controls],
            },
            "A single spin with a winner your server drew: WinnerPicker returns the server's answer and locks the hub as Claimed.");
    }
}

/// <summary>Official ArcGallery <c>Demos/Playful/PrizeWheel/WheelOnly.axaml</c> + <c>WheelOnly.axaml.cs</c>.</summary>
internal sealed partial class PrizeWheelWheelOnlyDemoView : Component
{
    private static readonly IReadOnlyList<PrizeWheelSegment> s_segments =
    [
        new("Ada"),
        new("Bram"),
        new("Cleo"),
        new("Dev"),
        new("Elif"),
        new("Femi"),
        new("Gus"),
        new("Hana"),
    ];

    private readonly State<bool> _drawing = new(false);
    private readonly State<string> _readout = new("");
    private PrizeWheel? _wheel;
    private IDisposable? _delayTimer;
    private int _ticks;

    protected override void OnUnmount()
    {
        _delayTimer?.Dispose();
        _delayTimer = null;
    }

    private void OnDraw(PointerEvent _)
    {
        if (_drawing.Peek() || _wheel is null)
        {
            return;
        }
        _drawing.Value = true;
        _readout.Value = "Drawing...";
        _ticks = 0;

        _delayTimer?.Dispose();
        if (Root?.Clock is { } clock)
        {
            _delayTimer = clock.Schedule(TimeSpan.FromMilliseconds(400), () =>
            {
                _delayTimer = null;
                if (!IsMounted || _wheel is null) return;
                _wheel.SpinTo(Random.Shared.Next(s_segments.Count));
            });
        }
        else
        {
            _wheel.SpinTo(Random.Shared.Next(s_segments.Count));
        }
    }

    protected override Node Build()
    {
        var wheel = new PrizeWheel
        {
            Label = "Raffle wheel",
            WheelSize = 300.0,
            IsPanelVisible = false,
            IsInteractive = false,
            SizesByWeight = false,
            SpinText = "Raffle",
            Duration = TimeSpan.FromSeconds(6),
            Turns = 7,
            Segments = s_segments,
            OnReady = w => _wheel = w,
            OnTicked = () => _readout.Value = $"{++_ticks} pegs",
            OnSpinCompleted = (_, seg) =>
            {
                _readout.Value = $"Winner: {seg.Label}";
                _drawing.Value = false;
            },
        };

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-3",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Disabled = _drawing.Value,
                    OnClick = OnDraw,
                    Children = [new UIText("Draw a winner")],
                },
                new UIText(_readout.Value) { Class = "text-xs text-secondary tabular-nums" },
            ],
        };

        return PrizeWheelShowcase.BuildStage(
            new Div
            {
                Class = "flex flex-col items-center gap-4",
                Style = "overflow: visible;",
                Children = [wheel, controls],
            },
            "The wheel without its panel, spun from code with SpinTo over 6 seconds and 7 turns; each peg raises OnTicked.");
    }
}
