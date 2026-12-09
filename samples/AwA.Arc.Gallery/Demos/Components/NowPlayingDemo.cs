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
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class NowPlayingDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-audio-video",
            "NowPlaying",
            new SpecialDemoItem(
                "NowPlaying",
                "Persistent 336×64 mini bar that springs in place into a full 411 px player with shared-element cover/play/next flight, 54-bar scrubbable waveform, 3-bar dancing levels, track-skip blur slides, and pull-to-collapse.",
                static () => new NowPlayingDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="NowPlaying"/> recreating all 6 official demos:
/// Preview, Full player, Host-driven, Levels, Narrow, and Reduced motion.
/// </summary>
public sealed partial class NowPlayingDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "The sample queue (five tracks with code-drawn covers) at defaults: paused 336×64 mini bar on track 1. Click the bar to morph into the full player; press Escape, click the chevron, or pull the cover down to fold back."),
        ("Full player", "Starts expanded on track 3 (Paper, lanterns). Drag across the 54-bar waveform to scrub (it stretches 1.18× on a firm spring while held), or focus it for Arrow (5 s), Page Up/Down (30 s), Home and End keys."),
        ("Host-driven", "Custom podcast queue with imperative Play/pause, Next episode, Jump to 10:00 (CurrentTime correction), and Open/fold controls plus a live event log of PlayingChanged, IndexChanged, SeekRequested, and ExpandedChanged."),
        ("Levels", "Standalone NowPlayingLevels: three 3×14 px bars that dance at independent periods (900, 640, 1100 ms) while playing and settle smoothly to 30% / 60% / 42% at 55% opacity when paused."),
        ("Narrow", "In a 280 px column the shell fits its container (never growing past 336 px): titles ellipsize cleanly, the full cover stays 192 px tall, and waveform bars scale down proportionally."),
        ("Reduced motion", "Under reduced motion nothing flies: shared parts sit at their target immediately, the shell opens with a 160 ms ease-out tween, covers crossfade without sliding, text fades in place, and levels hold still at 70/100/70%."),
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
            btn.Attributes["data-slot"] = $"now-playing-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new NowPlayingFullPlayerView { Key = "np-tab-full" },
            2 => new NowPlayingHostDrivenView { Key = "np-tab-host" },
            3 => new NowPlayingLevelsView { Key = "np-tab-levels" },
            4 => new NowPlayingNarrowView { Key = "np-tab-narrow" },
            5 => new NowPlayingReducedMotionView { Key = "np-tab-reduced" },
            _ => new NowPlayingPreviewView { Key = "np-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 500px;",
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
                    Class = "max-w-[560px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c>: centered mini bar in a 416 px stage.</summary>
internal sealed partial class NowPlayingPreviewView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full items-center justify-center",
        Style = "min-height: 416px;",
        Children =
        [
            new NowPlaying(),
        ],
    };
}

/// <summary>Official <c>FullPlayer.axaml</c>: expanded player starting on track 2 ("Paper, lanterns").</summary>
internal sealed partial class NowPlayingFullPlayerView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full items-center justify-center",
        Style = "min-height: 440px;",
        Children =
        [
            new NowPlaying
            {
                DefaultIsExpanded = true,
                DefaultIndex = 2,
            },
        ],
    };
}

/// <summary>Official <c>HostDriven.axaml</c> / <c>HostDriven.axaml.cs</c>: podcast queue, host buttons, live event log.</summary>
internal sealed partial class NowPlayingHostDrivenView : Component
{
    private static readonly NowPlayingTrack[] s_episodes =
    [
        new("ep-41", "Ep. 41 \u00B7 Quiet machines", "Field Notes Radio", TimeSpan.FromMinutes(38) + TimeSpan.FromSeconds(12), NowPlayingSamples.CoverKind(2))
        {
            ArtworkAlt = "A ring of warm light in the dark",
        },
        new("ep-42", "Ep. 42 \u00B7 The long commute", "Field Notes Radio", TimeSpan.FromMinutes(41) + TimeSpan.FromSeconds(5), NowPlayingSamples.CoverKind(3))
        {
            ArtworkAlt = "Sharp grey facets in hard light",
        },
        new("ep-43", "Ep. 43 \u00B7 Tide tables", "Field Notes Radio", TimeSpan.FromMinutes(29) + TimeSpan.FromSeconds(47), NowPlayingSamples.CoverKind(4))
        {
            ArtworkAlt = "Teal currents swirling in deep water",
        },
    ];

    private readonly List<string> _entries = new();
    private readonly State<string> _log = new("Play an episode, skip or scrub to see the events.");
    private NowPlaying? _player;

    private void Write(string text)
    {
        _entries.Add(text);
        if (_entries.Count > 4)
        {
            _entries.RemoveAt(0);
        }
        _log.Value = string.Join("  \u00B7  ", _entries);
    }

    private static string Clock(TimeSpan t) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}:{t.Seconds:00}");

    protected override Node Build() => new Div
    {
        Class = "flex w-full flex-col items-center",
        Style = "gap:18px;min-height:540px;",
        Children =
        [
            new Div
            {
                Class = "flex w-full items-center justify-center",
                Style = "min-height:430px;",
                Children =
                [
                    new NowPlaying
                    {
                        Tracks = s_episodes,
                        Label = "Podcast player",
                        DefaultIsExpanded = true,
                        OnReady = p => _player = p,
                        OnIndexChangedDetail = e => Write($"Episode {e.NewIndex + 1} ({e.Reason}, {e.Direction})"),
                        OnPlayingChangedDetail = e => Write(e.IsPlaying ? "Playing" : "Paused"),
                        OnSeekRequested = e => Write($"Seek to {Clock(e.Position)} ({e.Reason})"),
                        OnExpandedChangedDetail = e => Write(e.IsExpanded ? "Opened" : "Folded"),
                    },
                ],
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
                        OnClick = _ => _player?.TogglePlay(),
                        Children = [new UIText("Play / pause")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _player?.Next(),
                        Children = [new UIText("Next episode")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _player?.ReportCurrentTime(TimeSpan.FromMinutes(10)),
                        Children = [new UIText("Jump to 10:00")],
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _player?.ToggleExpanded(),
                        Children = [new UIText("Open / fold")],
                    },
                ],
            },
            new UIText(_log.Value)
            {
                Class = "text-center text-muted",
                Style = "font-size:13px;",
            },
        ],
    };
}

/// <summary>Official <c>Levels.axaml</c>: standalone <see cref="NowPlayingLevels"/> driven by an <see cref="ArcSwitch"/>.</summary>
internal sealed partial class NowPlayingLevelsView : Component
{
    private readonly State<bool> _playing = new(true);

    protected override Node Build()
    {
        bool playing = _playing.Value;
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Style = "width:320px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-between bg-surface-muted",
                    Style = "padding:12px 14px;border-radius:14px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap:2px;",
                            Children =
                            [
                                new UIText("Saltwind Road") { Class = "text-sm font-medium text-foreground" },
                                new UIText("The Copper Fields") { Class = "text-xs text-secondary" },
                            ],
                        },
                        new NowPlayingLevels
                        {
                            IsPlaying = playing,
                        },
                    ],
                },
                new ArcSwitch
                {
                    Label = "Playing",
                    Checked = playing,
                    CheckedChanged = v => _playing.Value = v,
                },
            ],
        };
    }
}

/// <summary>Official <c>Narrow.axaml</c>: 280 px mini and 280 px full players side by side on track 1.</summary>
internal sealed partial class NowPlayingNarrowView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex flex-wrap items-start justify-center",
        Style = "gap:24px;min-height:440px;",
        Children =
        [
            new NowPlaying
            {
                Width = 280f,
                DefaultIndex = 1,
            },
            new NowPlaying
            {
                Width = 280f,
                DefaultIsExpanded = true,
                DefaultIndex = 1,
            },
        ],
    };
}

/// <summary>Official <c>ReducedMotion.axaml</c>: player running with Reduced motion override and playing by default.</summary>
internal sealed partial class NowPlayingReducedMotionView : Component
{
    protected override Node Build() => new Div
    {
        Class = "flex w-full items-center justify-center",
        Style = "min-height:440px;",
        Children =
        [
            new NowPlaying
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
                DefaultIsPlaying = true,
            },
        ],
    };
}
