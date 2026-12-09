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
using ArcButton = AwA.Arc.Button;
using ArcSwitch = AwA.Arc.Switch;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class PromptCacheDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-illustrations",
            "PromptCache",
            new SpecialDemoItem(
                "PromptCache",
                "Animated explainer of prompt KV-cache prefix reuse: sqrt-proportional prefix bars, processing sweep, segment flight into the TTL-ringed cache panel, read band, mid-prefix edit invalidation, rolling cost & TTFT speedup stats, and responsive breakpoints.",
                static () => new PromptCacheDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="PromptCache"/> recreating all 5 official demos:
/// Preview, Code review, Event log, Narrow, and Reduced motion.
/// </summary>
public sealed partial class PromptCacheDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "The built-in story: a freight support assistant (Nimbus 4 Pro, 5-minute TTL) whose four questions share one 45.5K-token prefix."),
        ("Code review", "Custom prefix, questions, pricing, and model: a code review bot (Quill 2 Mini) with a 1-hour cache ($1.20 / $2.40 / $0.12) and a style-guide invalidation toggle."),
        ("Event log", "Non-looping round with external 0.5× / 1× / 2× speed controls, two-way Edit the instructions switch, and live RequestCompleted / Expired event log."),
        ("Narrow", "In a 420 px container the cache panel moves above the requests, every request takes three lines (header, bar, three equal columns), and the statistics stack."),
        ("Reduced motion", "Under reduced motion the card opens directly on a finished round; play, step, and prefix edits still work in place without sweep or flight."),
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
            btn.Attributes["data-slot"] = $"prompt-cache-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => CodeReviewView(),
            2 => new PromptCacheEventLogView { Key = "pc-tab-eventlog" },
            3 => NarrowView(),
            4 => ReducedMotionView(),
            _ => new PromptCache { Key = "pc-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 540px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = "flex w-full items-center justify-center py-1",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[580px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }

    /// <summary>Official <c>CodeReview.axaml</c>: code review bot with an hour-long cache.</summary>
    internal static PromptCache CodeReviewView() => new()
    {
        Key = "pc-tab-codereview",
        Title = "Review bot cache",
        TtlSeconds = 3600,
        ChangeSegmentId = "style",
        Model = new PromptCacheModel("Quill 2 Mini", ArcIcons.Sparkles),
        Pricing = new PromptCachePricing
        {
            InputPrice = 1.20,
            CacheWritePrice = 2.40,
            CacheReadPrice = 0.12,
        },
        Segments =
        [
            new("repo", "Repository map", 7_400),
            new("style", "Style guide", 1_800),
            new("diff", "Open diff", 21_500),
        ],
        Requests =
        [
            new("Flag any unchecked null returns in the parser", 140, 0),
            new("Suggest a clearer name for the retry helper", 90, 64),
            new("Does the new migration need a rollback step?", 210, 118),
        ],
    };

    /// <summary>Official <c>Narrow.axaml</c>: 420 px centered compact card.</summary>
    internal static PromptCache NarrowView() => new()
    {
        Key = "pc-tab-narrow",
        Width = 420f,
    };

    /// <summary>Official <c>ReducedMotion.axaml</c>: reduced-motion card opening finished.</summary>
    internal static PromptCache ReducedMotionView() => new()
    {
        Key = "pc-tab-reduced",
        MotionLevelOverride = ArcMotionLevel.Reduced,
    };
}

/// <summary>Official <c>EventLog.axaml</c> / <c>EventLog.axaml.cs</c> non-looping demo with speed buttons, switch &amp; log.</summary>
internal sealed partial class PromptCacheEventLogView : Component
{
    private readonly List<string> _lines = new();
    private readonly State<string> _log = new("Requests appear here as they finish.");
    private readonly State<bool> _armed = new(false);
    private PromptCache? _cache;

    private void OnRequestResult(PromptCacheResult r)
    {
        string kind = r.Kind switch
        {
            PromptCacheRequestKind.Hit => "hit",
            PromptCacheRequestKind.Partial => $"partial hit at {r.BreakSegmentId}",
            _ => r.IsCold ? "cold write" : "write",
        };
        Add(string.Create(
            CultureInfo.InvariantCulture,
            $"#{r.Index + 1} at {r.Time:0}s: {kind}, {r.CachedTokens:N0} cached, {r.ProcessedTokens:N0} processed, ${r.Cost:0.0000} (${r.UncachedCost:0.0000} uncached)"));
    }

    private void OnExpired() => Add("The cache expired.");

    private void Add(string line)
    {
        _lines.Add(line);
        if (_lines.Count > 6)
        {
            _lines.RemoveAt(0);
        }
        _log.Value = string.Join(Environment.NewLine, _lines);
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Style = "max-width: 744px;",
            Children =
            [
                new PromptCache
                {
                    IsLooping = false,
                    OnReady = c => _cache = c,
                    OnRequestResult = OnRequestResult,
                    OnExpired = OnExpired,
                    OnChangeArmedChanged = a => _armed.Value = a,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-3",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _cache?.SetSpeed(0.5),
                            Children = [new UIText("0.5×")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _cache?.SetSpeed(1.0),
                            Children = [new UIText("1×")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _cache?.SetSpeed(2.0),
                            Children = [new UIText("2×")],
                        },
                        new ArcSwitch
                        {
                            Label = "Edit the instructions",
                            Checked = _armed.Value,
                            CheckedChanged = v =>
                            {
                                _armed.Value = v;
                                _cache?.SetChangeArmed(v);
                            },
                        },
                    ],
                },
                new UIText(_log.Value)
                {
                    Class = "text-secondary",
                    Style = "font-size: 13px; line-height: 19px; white-space: pre-line;",
                },
            ],
        };
    }
}
