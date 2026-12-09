using System;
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

internal static class SkeletonMorphDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-loaders",
            "SkeletonMorph",
            new SpecialDemoItem(
                "SkeletonMorph",
                "Loading region whose MorphBlock skeletons breathe in phase and morph into real content in reading order: Smooth-spring skeleton stretch, 4 px blur sharpen reveal, and height-easing card shell.",
                static () => new SkeletonMorphDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="SkeletonMorph"/> recreating all 5 official demos:
/// Preview, Controlled, Shapes, Stagger, and Reduced motion.
/// </summary>
public sealed partial class SkeletonMorphDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Two cards load once when the demo appears (1.2 s); Reload loads them again for 1.5 s. Press Reload while resolving to watch blocks snap back to skeletons as each card eases its height."),
        ("Controlled", "IsLoading is driven directly by the Switch; OnResolved reports when the last MorphBlock has settled."),
        ("Shapes", "Skeleton shapes: a 140 px rounded picture, a 2-line 24 px heading, a 60 % width byline, a 3-line body, and a 28 px round avatar with author name."),
        ("Stagger", "The same 6-block list with Stagger 0 (every block together) and Stagger 120 ms (a deliberate reading-order cascade). Reload replays both side by side."),
        ("Reduced motion", "Under Reduced motion, skeletons keep their opacity breathing pulse, nothing stretches or blurs, and every block crossfades cleanly in 120 ms together."),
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
            btn.Attributes["data-slot"] = $"skeleton-morph-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new SkeletonMorphControlledView { Key = "sm-tab-controlled" },
            2 => new SkeletonMorphShapesView { Key = "sm-tab-shapes" },
            3 => new SkeletonMorphStaggerView { Key = "sm-tab-stagger" },
            4 => new SkeletonMorphReducedMotionView { Key = "sm-tab-reduced" },
            _ => new SkeletonMorphPreviewView { Key = "sm-tab-preview" },
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height:420px;",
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
                    Class = "max-w-[540px] text-center text-xs text-muted",
                    Style = "line-height:18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: Profile + Transfers cards with Reload.</summary>
internal sealed partial class SkeletonMorphPreviewView : Component
{
    private static readonly TimeSpan s_firstLoad = TimeSpan.FromMilliseconds(1200);
    private static readonly TimeSpan s_reloadTime = TimeSpan.FromMilliseconds(1500);

    private readonly State<bool> _loading = new(true);
    private IDisposable? _requestTimer;

    protected override void OnMount()
    {
        StartRequest(s_firstLoad);
    }

    protected override void OnUnmount()
    {
        _requestTimer?.Dispose();
        _requestTimer = null;
    }

    private void StartRequest(TimeSpan duration)
    {
        _loading.Value = true;
        _requestTimer?.Dispose();
        _requestTimer = Root?.Clock?.Schedule(duration, OnRequestComplete);
    }

    private void OnRequestComplete()
    {
        _requestTimer = null;
        if (!IsMounted)
        {
            return;
        }
        _loading.Value = false;
    }

    private void OnReload()
    {
        if (!_loading.Peek())
        {
            StartRequest(s_reloadTime);
        }
    }

    protected override Node Build()
    {
        bool loading = _loading.Value;

        var reloadBtn = new ArcButton
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => OnReload(),
            Children =
            [
                new Div
                {
                    Class = "inline-flex items-center",
                    Style = "gap:8px;",
                    Children =
                    [
                        MakeGlyph(ArcIcons.RotateCw, "size-4 shrink-0 pointer-events-none"),
                        new UIText("Reload"),
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center",
            Style = "gap:20px;",
            Children =
            [
                new Div
                {
                    Class = "grid w-full items-start",
                    Style = "max-width:640px;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:16px;",
                    Children =
                    [
                        BuildProfileCard(loading),
                        BuildTransfersCard(loading),
                    ],
                },
                new Div
                {
                    Style = loading ? "opacity:0.5;transition:opacity 160ms ease;" : "opacity:1;transition:opacity 160ms ease;",
                    Children = [reloadBtn],
                },
            ],
        };
    }

    internal static Node BuildProfileCard(bool loading, ArcMotionLevel? motionLevel = null)
    {
        return new SkeletonMorph
        {
            Card = true,
            IsLoading = loading,
            LoadingLabel = "Loading profile",
            MotionLevel = motionLevel,
            Style = "width:100%;",
            Content = new Div
            {
                Class = "flex flex-col",
                Style = "gap:16px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center",
                        Style = "gap:12px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                IsCircle = true,
                                SkeletonWidth = 52,
                                Content = new Div
                                {
                                    Class = "rounded-pill shrink-0",
                                    Style = "width:52px;height:52px;background:linear-gradient(142deg,#6FD3C4 0%,#8E8CF0 55%,#F08BC8 100%);",
                                },
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Style = "gap:2px;",
                                Children =
                                [
                                    new MorphBlock
                                    {
                                        SkeletonWidth = 124,
                                        Lines = 1,
                                        LineHeight = 20,
                                        Content = new UIText("Lena Ortiz")
                                        {
                                            Class = "font-medium text-foreground",
                                            Style = "font-size:16px;line-height:20px;",
                                        },
                                    },
                                    new MorphBlock
                                    {
                                        SkeletonWidth = 164,
                                        Lines = 1,
                                        LineHeight = 18,
                                        Content = new UIText("Product lead at Fieldnote")
                                        {
                                            Class = "text-secondary",
                                            Style = "font-size:14px;line-height:18px;",
                                        },
                                    },
                                ],
                            },
                        ],
                    },
                    new MorphBlock
                    {
                        Lines = 3,
                        LineHeight = 20,
                        Content = new UIText("Builds quiet interfaces for field teams. Now redesigning the Fieldnote offline sync screens.")
                        {
                            Class = "text-secondary",
                            Style = "font-size:14px;line-height:20px;",
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between",
                        Style = "gap:8px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                SkeletonWidth = 169,
                                Lines = 1,
                                LineHeight = 20,
                                Content = new Div
                                {
                                    Class = "block text-muted whitespace-nowrap",
                                    Style = "font-size:14px;line-height:20px;font-variant-numeric:tabular-nums;",
                                    Children =
                                    [
                                        new Span("2.9k") { Class = "text-foreground" },
                                        new Span(" followers · "),
                                        new Span("86") { Class = "text-foreground" },
                                        new Span(" posts"),
                                    ],
                                },
                            },
                            new MorphBlock
                            {
                                SkeletonWidth = 90,
                                SkeletonHeight = 36,
                                SkeletonRadius = 18,
                                Content = new FollowPillToggle(),
                            },
                        ],
                    },
                ],
            },
        };
    }

    internal static Node BuildTransfersCard(bool loading, ArcMotionLevel? motionLevel = null)
    {
        return new SkeletonMorph
        {
            Card = true,
            IsLoading = loading,
            LoadingLabel = "Loading transfers",
            MotionLevel = motionLevel,
            Style = "width:100%;",
            Content = new Div
            {
                Class = "flex flex-col",
                Style = "gap:16px;",
                Children =
                [
                    new MorphBlock
                    {
                        SkeletonWidth = 100,
                        Lines = 1,
                        LineHeight = 20,
                        Content = new UIText("Next transfers")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size:14px;line-height:20px;",
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:14px;",
                        Children =
                        [
                            TransferRow(
                                "linear-gradient(125deg,#F6B26B 0%,#EF6F8E 60%,#A77BE0 100%)",
                                "Priya Raman", "Sent today", "$1,480", noteAccent: false),
                            TransferRow(
                                "linear-gradient(225deg,#5BC0EB 0%,#9BE564 55%,#3E8E7E 100%)",
                                "Tomas Lind", "Sent Oct 3", "$720", noteAccent: false),
                            TransferRow(
                                "linear-gradient(135deg,#C3A6F2 0%,#56D6E0 50%,#F28C6B 100%)",
                                "Ava Mercer", "Scheduled Oct 12", "$2,350", noteAccent: true),
                        ],
                    },
                ],
            },
        };
    }

    private static Node TransferRow(string gradient, string name, string note, string amount, bool noteAccent)
    {
        return new Div
        {
            Class = "flex items-center w-full",
            Style = "gap:12px;height:36px;",
            Children =
            [
                new MorphBlock
                {
                    IsCircle = true,
                    SkeletonWidth = 36,
                    Content = new Div
                    {
                        Class = "rounded-pill shrink-0",
                        Style = $"width:36px;height:36px;background:{gradient};",
                    },
                },
                new Div
                {
                    Class = "flex flex-1 flex-col min-w-0",
                    Style = "gap:2px;",
                    Children =
                    [
                        new MorphBlock
                        {
                            SkeletonWidth = 104,
                            Lines = 1,
                            LineHeight = 18,
                            Content = new UIText(name)
                            {
                                Class = "font-medium text-foreground",
                                Style = "font-size:14px;line-height:18px;",
                            },
                        },
                        new MorphBlock
                        {
                            SkeletonWidth = 76,
                            Lines = 1,
                            LineHeight = 16,
                            Content = new UIText(note)
                            {
                                Class = noteAccent ? "text-accent" : "text-muted",
                                Style = "font-size:12px;line-height:16px;",
                            },
                        },
                    ],
                },
                new MorphBlock
                {
                    SkeletonWidth = 44,
                    Lines = 1,
                    LineHeight = 18,
                    Class = "shrink-0",
                    Content = new UIText(amount)
                    {
                        Class = "text-foreground text-right",
                        Style = "font-size:14px;line-height:18px;font-variant-numeric:tabular-nums;",
                    },
                },
            ],
        };
    }

    private static AwAUI.UI.Svg MakeGlyph(AwAUI.Svg.SvgDocument doc, string className)
    {
        var svg = new AwAUI.UI.Svg(doc) { Class = className };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}

/// <summary>Official Preview Follow pill toggle button (accent pill turning SurfaceMuted when followed).</summary>
internal sealed partial class FollowPillToggle : Component
{
    private readonly State<bool> _following = new(false);

    protected override Node Build()
    {
        bool following = _following.Value;
        var btn = new UIButton
        {
            AriaLabel = "Follow Lena Ortiz",
            Class = TailwindMerge.Cn(
                "inline-flex items-center justify-center rounded-pill font-medium cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring transition-colors active:scale-95",
                following
                    ? "bg-surface-muted text-foreground"
                    : "bg-accent text-accent-foreground"),
            Style = "height:36px;padding:0 14px;font-size:14px;line-height:20px;min-width:90px;",
            OnClick = _ => _following.Update(v => !v),
            Children = [new UIText(following ? "Following" : "Follow")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = following ? "true" : "false";
        btn.Attributes["data-slot"] = "skeleton-morph-follow-toggle";
        return btn;
    }
}

/// <summary>Official <c>Controlled.axaml</c> / <c>Controlled.axaml.cs</c>: Switch driving IsLoading + Resolved log.</summary>
internal sealed partial class SkeletonMorphControlledView : Component
{
    private readonly State<bool> _loading = new(true);
    private readonly State<int> _resolvedCount = new(0);

    protected override Node Build()
    {
        bool loading = _loading.Value;
        int count = _resolvedCount.Value;
        string log = count switch
        {
            0 => "Turn Loading off to resolve the card.",
            1 => "Resolved once.",
            _ => $"Resolved {count} times.",
        };

        return new Div
        {
            Class = "flex flex-col w-full",
            Style = "max-width:340px;gap:16px;",
            Children =
            [
                new ArcSwitch
                {
                    Label = "Loading",
                    Checked = loading,
                    CheckedChanged = v => _loading.Value = v,
                },
                new SkeletonMorph
                {
                    Card = true,
                    IsLoading = loading,
                    LoadingLabel = "Loading order",
                    OnResolved = () => _resolvedCount.Update(c => c + 1),
                    Content = new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:12px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                SkeletonWidth = 120,
                                Lines = 1,
                                LineHeight = 20,
                                Content = new UIText("Order 4127")
                                {
                                    Class = "font-medium text-foreground",
                                    Style = "font-size:16px;line-height:20px;",
                                },
                            },
                            new MorphBlock
                            {
                                Lines = 2,
                                LineHeight = 20,
                                Content = new UIText("Two stoneware mugs and a linen towel, packed together. Leaves the studio on Friday.")
                                {
                                    Class = "text-secondary",
                                    Style = "font-size:14px;line-height:20px;",
                                },
                            },
                            new MorphBlock
                            {
                                SkeletonWidth = 112,
                                SkeletonHeight = 36,
                                SkeletonRadius = 18,
                                Content = new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Variant = ButtonVariant.Secondary,
                                    Children = [new UIText("Track parcel")],
                                },
                            },
                        ],
                    },
                },
                new UIText(log)
                {
                    Class = "text-secondary",
                    Style = "font-size:13px;line-height:18px;",
                },
            ],
        };
    }
}

/// <summary>Official <c>Shapes.axaml</c>: picture, 2-line heading, 60% byline, 3-line body, and round avatar.</summary>
internal sealed partial class SkeletonMorphShapesView : Component
{
    private readonly State<bool> _loading = new(true);

    protected override Node Build()
    {
        bool loading = _loading.Value;

        return new Div
        {
            Class = "flex flex-col w-full",
            Style = "max-width:320px;gap:16px;",
            Children =
            [
                new ArcSwitch
                {
                    Label = "Loading",
                    Checked = loading,
                    CheckedChanged = v => _loading.Value = v,
                },
                BuildStoryCard(loading),
            ],
        };
    }

    internal static Node BuildStoryCard(bool loading)
    {
        return new SkeletonMorph
        {
            Card = true,
            IsLoading = loading,
            LoadingLabel = "Loading story",
            Style = "width:100%;",
            Content = new Div
            {
                Class = "flex flex-col",
                Style = "gap:14px;",
                Children =
                [
                    new MorphBlock
                    {
                        SkeletonHeight = 140,
                        SkeletonRadius = 14,
                        Content = new Div
                        {
                            Style = "width:100%;height:140px;border-radius:14px;background:linear-gradient(135deg,#9FD8CB 0%,#5E9BB8 60%,#2F4B7C 100%);",
                        },
                    },
                    new MorphBlock
                    {
                        Lines = 2,
                        LineHeight = 24,
                        Content = new UIText("A slow morning on the tidal flats, mapped by hand")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size:18px;line-height:24px;",
                        },
                    },
                    new MorphBlock
                    {
                        SkeletonWidthRatio = 0.6,
                        Lines = 1,
                        LineHeight = 16,
                        Content = new UIText("Field notes · 6 min read")
                        {
                            Class = "text-muted",
                            Style = "font-size:12px;line-height:16px;",
                        },
                    },
                    new MorphBlock
                    {
                        Lines = 3,
                        LineHeight = 20,
                        Content = new UIText("Low water leaves a mile of sand and shallow channels. A pencil, a compass and an hour are enough to draw them before the tide turns.")
                        {
                            Class = "text-secondary",
                            Style = "font-size:14px;line-height:20px;",
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center",
                        Style = "gap:10px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                IsCircle = true,
                                SkeletonWidth = 28,
                                Content = new Div
                                {
                                    Class = "inline-flex items-center justify-center rounded-pill shrink-0",
                                    Style = "width:28px;height:28px;background:#E8B04B;",
                                    Children =
                                    [
                                        new UIText("RN")
                                        {
                                            Class = "font-medium",
                                            Style = "font-size:11px;line-height:14px;color:#3B2A08;",
                                        },
                                    ],
                                },
                            },
                            new MorphBlock
                            {
                                SkeletonWidth = 90,
                                Lines = 1,
                                LineHeight = 18,
                                Content = new UIText("Rosa Nakamura")
                                {
                                    Class = "text-foreground",
                                    Style = "font-size:13px;line-height:18px;",
                                },
                            },
                        ],
                    },
                ],
            },
        };
    }
}

/// <summary>Official <c>Stagger.axaml</c> / <c>Stagger.axaml.cs</c>: Stagger 0 vs Stagger 120 ms side by side.</summary>
internal sealed partial class SkeletonMorphStaggerView : Component
{
    private static readonly TimeSpan s_loadTime = TimeSpan.FromSeconds(1);

    private readonly State<bool> _loading = new(true);
    private IDisposable? _timer;

    protected override void OnMount()
    {
        OnReload();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void OnReload()
    {
        _loading.Value = true;
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(s_loadTime, () =>
        {
            _timer = null;
            if (IsMounted)
            {
                _loading.Value = false;
            }
        });
    }

    protected override Node Build()
    {
        bool loading = _loading.Value;

        return new Div
        {
            Class = "flex flex-col items-center w-full",
            Style = "gap:20px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-start justify-center",
                    Style = "gap:16px;",
                    Children =
                    [
                        TaskCard("Stagger 0", TimeSpan.Zero, loading),
                        TaskCard("Stagger 120 ms", TimeSpan.FromMilliseconds(120), loading),
                    ],
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    OnClick = _ => OnReload(),
                    Children = [new UIText("Reload")],
                },
            ],
        };
    }

    private static Node TaskCard(string heading, TimeSpan stagger, bool loading)
    {
        return new Div
        {
            Class = "flex flex-col",
            Style = "width:240px;gap:8px;",
            Children =
            [
                new UIText(heading)
                {
                    Class = "text-muted",
                    Style = "font-size:12px;line-height:16px;",
                },
                new SkeletonMorph
                {
                    Card = true,
                    IsLoading = loading,
                    Stagger = stagger,
                    Content = new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:12px;",
                        Children =
                        [
                            TaskLine("Water the seedlings"),
                            WhenLine("Today, 8:00"),
                            TaskLine("Repot the fern"),
                            WhenLine("Saturday"),
                            TaskLine("Order bulb compost"),
                            WhenLine("Next week"),
                        ],
                    },
                },
            ],
        };
    }

    private static MorphBlock TaskLine(string text) => new()
    {
        SkeletonWidth = 150,
        Lines = 1,
        LineHeight = 20,
        Content = new UIText(text)
        {
            Class = "text-foreground",
            Style = "font-size:14px;line-height:20px;",
        },
    };

    private static MorphBlock WhenLine(string text) => new()
    {
        SkeletonWidth = 70,
        Lines = 1,
        LineHeight = 16,
        Content = new UIText(text)
        {
            Class = "text-muted",
            Style = "font-size:12px;line-height:16px;",
        },
    };
}

/// <summary>Official <c>ReducedMotion.axaml</c>: Weather card with Reduced motion level.</summary>
internal sealed partial class SkeletonMorphReducedMotionView : Component
{
    private readonly State<bool> _loading = new(true);

    protected override Node Build()
    {
        bool loading = _loading.Value;
        var sun = new AwAUI.UI.Svg(ArcIcons.Sun)
        {
            Class = "text-foreground shrink-0 pointer-events-none",
            Style = "width:22px;height:22px;",
        };
        sun.Attributes["aria-hidden"] = "true";

        return new Div
        {
            Class = "flex flex-col w-full",
            Style = "max-width:320px;gap:16px;",
            Children =
            [
                new ArcSwitch
                {
                    Label = "Loading",
                    Checked = loading,
                    CheckedChanged = v => _loading.Value = v,
                },
                new SkeletonMorph
                {
                    Card = true,
                    IsLoading = loading,
                    MotionLevel = ArcMotionLevel.Reduced,
                    LoadingLabel = "Loading forecast",
                    Content = new Div
                    {
                        Class = "flex items-center",
                        Style = "gap:14px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                IsCircle = true,
                                SkeletonWidth = 44,
                                Content = new Div
                                {
                                    Class = "inline-flex items-center justify-center rounded-pill bg-surface-muted shrink-0",
                                    Style = "width:44px;height:44px;",
                                    Children = [sun],
                                },
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Style = "gap:2px;",
                                Children =
                                [
                                    new MorphBlock
                                    {
                                        SkeletonWidth = 96,
                                        Lines = 1,
                                        LineHeight = 24,
                                        Content = new UIText("17° Breezy")
                                        {
                                            Class = "font-medium text-foreground",
                                            Style = "font-size:18px;line-height:24px;",
                                        },
                                    },
                                    new MorphBlock
                                    {
                                        SkeletonWidth = 150,
                                        Lines = 1,
                                        LineHeight = 18,
                                        Content = new UIText("Harbor district, until 6 pm")
                                        {
                                            Class = "text-secondary",
                                            Style = "font-size:13px;line-height:18px;",
                                        },
                                    },
                                ],
                            },
                        ],
                    },
                },
            ],
        };
    }
}
