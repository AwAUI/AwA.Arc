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

internal static class TocProgressDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-controls",
            "TocProgress",
            new SpecialDemoItem(
                "TocProgress",
                "Table of contents for a long article whose stepped S-bend line tracks each heading level, fills in as you read with a spring-gliding marker, and counts down minutes left to Finished.",
                static () => new TocProgressDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="TocProgress"/> recreating all official demos
/// (<c>Preview.axaml</c> / <c>Preview.axaml.cs</c> and <c>Compact.axaml</c>) plus an interactive Percent &amp; Motion lab.
/// </summary>
public sealed partial class TocProgressDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "Scroll the engineering post or choose a heading. The rail bends into each heading level with a 14px S-curve, fills in on a critically damped spring, and counts down minutes left to Finished."),
        ("Compact", "Compact mode folds the list into a 40px pill button with a 20px progress ring and the current section title; clicking opens the stepped list in a 300px popup."),
        ("Percent & Motion", "Compare time-left vs. monospace percentage readouts, test Full / Reduced / Off motion levels, or jump straight to the Finished state."),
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
            btn.Attributes["data-slot"] = $"toc-progress-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new TocProgressCompactDemoView { Key = "toc-tab-compact" },
            2 => new TocProgressOptionsDemoView { Key = "toc-tab-options" },
            _ => new TocProgressPreviewDemoView { Key = "toc-tab-preview" },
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
                    Class = "flex w-full items-start justify-center py-1",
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

/// <summary>
/// Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: the full photo-upload engineering post
/// in a 480px scroll container beside a 224px <see cref="TocProgress"/> sidebar and live "Reading" footer.
/// </summary>
public sealed partial class TocProgressPreviewDemoView : Component
{
    private readonly ScrollController _articleScroll = new();
    private readonly State<string> _currentHeading = new("Why uploads failed");
    private TocProgress? _toc;

    /// <summary>Optional callback to expose the mounted <see cref="TocProgress"/> and <see cref="ScrollController"/> for tests.</summary>
    public Action<TocProgress, ScrollController>? OnDemoReady { get; set; }

    protected override Node Build()
    {
        var articleBody = new Div
        {
            Class = "flex flex-col",
            Style = "padding: 32px 36px 48px 36px; max-width: 576px;",
            Children =
            [
                // Article title & metadata
                new Div
                {
                    Class = "flex flex-col",
                    Style = "gap: 8px; margin-bottom: 8px;",
                    Children =
                    [
                        new UIText("How we halved photo upload failures on slow networks")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size: 22px; line-height: 24.2px; letter-spacing: -0.66px;",
                        },
                        new UIText("Field notes from the mobile team \u00b7 Spring release")
                        {
                            Class = "text-muted",
                            Style = "font-size: 12px; line-height: 16px;",
                        },
                        new Div
                        {
                            Class = "w-full bg-border-subtle",
                            Style = "height: 1px; margin-top: 16px;",
                        },
                    ],
                },

                Section(1, "Why uploads failed",
                    "People share photos from trains, caf\u00e9s and car parks, where the signal comes and goes. One upload in twelve never reached us, and most of those people did not try a second time.",
                    "The failures were not random. They piled up on large pictures, on older phones and in the evening, when the networks in busy cities are at their slowest."),

                Section(1, "Finding the failures",
                    "Our dashboards only counted the uploads that finished, so the first job was to see the ones that did not. We started recording every attempt on the phone itself.",
                    "Within a week we had half a million attempts, enough to split them by network type, file size and the moment the connection gave up."),

                SectionWithCode(2, "Logging each attempt",
                    "Each attempt writes three marks to a small local journal, which is sent with the next successful request instead of through a new channel.",
                    "journal.mark(\"picked\");\nvar sent = await uploader.SendAsync(photo);\njournal.mark(sent ? \"stored\" : \"dropped\");"),

                Section(2, "Where requests stalled",
                    "Almost every failed upload had already sent most of its bytes. The connection dropped near the end, and the whole file started again from zero.",
                    "Picture size mattered far more than the phone. A twelve megabyte photo failed four times as often as a three megabyte one on the same network."),

                Section(3, "Timeouts on mobile",
                    "Our client waited thirty seconds for any reply. On a slow link a large file needs longer than that, so the client gave up on uploads that were still moving.",
                    "Raising the limit helped a little, but it also kept people staring at a spinner for a minute when the network really was gone."),

                Section(1, "Uploading in pieces",
                    "The real fix was to stop treating a photo as one request. If a file travels in small parts, a dropped connection only costs the part in flight."),

                Section(2, "Chunking the file",
                    "Photos now go up in parts of 256 kilobytes. The server keeps the parts it has and answers each request with the next offset it expects.",
                    "Small parts also let the progress bar move steadily, which turned out to matter: people waited longer when they could see the upload moving."),

                Section(2, "Resuming after a drop",
                    "When the connection comes back, the phone asks where it left off and carries on from there. Uploads also survive the app going to the background.",
                    "We keep unfinished uploads for a day. After that the parts are cleaned up and the phone starts fresh, which happens to fewer than one upload in a thousand."),

                Section(1, "Results",
                    "Failed uploads fell from one in twelve to one in twenty-five, and the slowest tenth of uploads finished forty percent sooner.",
                    "Support tickets about missing photos dropped by more than half in the month after the release."),

                Section(1, "Lessons for next time",
                    "Measure on the device first. Our servers looked healthy the whole time, because the requests that failed never arrived.",
                    "And test on a bad network on purpose. A throttled phone on a desk would have shown us the problem in an afternoon."),
            ],
        };

        var scroller = new Div
        {
            ScrollController = _articleScroll,
            Class = "w-full h-full",
            Style = "overflow-y: auto; overflow-x: hidden;",
            Children = [articleBody],
        };
        scroller.Attributes["data-slot"] = "toc-demo-article-scroller";

        var articleCard = new Div
        {
            Class = "min-w-0 flex-1 rounded-[24px] border border-border bg-surface overflow-hidden",
            Style = "height: 480px;",
            Children = [scroller],
        };

        var toc = new TocProgress
        {
            Target = _articleScroll,
            ReadingOffset = 28.0,
            ReadingTime = 5.0,
            DisplayMode = TocProgressDisplayMode.List,
            OnActiveIndexChanged = e =>
            {
                string next = e.Entry?.Title
                    ?? (_toc?.Sections.Count > 0 ? _toc.Sections[0].Title : string.Empty);
                if (!string.Equals(_currentHeading.Peek(), next, StringComparison.Ordinal))
                {
                    _currentHeading.Value = next;
                }
            },
            OnReady = t =>
            {
                _toc = t;
                OnDemoReady?.Invoke(t, _articleScroll);
            },
        };

        var footer = new Div
        {
            Class = "flex items-center border-t border-border-subtle",
            Style = "padding-top: 12px; gap: 4px;",
            Children =
            [
                new UIText("Reading")
                {
                    Class = "shrink-0 text-muted",
                    Style = "font-size: 12px; line-height: 16px;",
                },
                new UIText(_currentHeading.Value)
                {
                    Class = "min-w-0 truncate text-secondary",
                    Style = "font-size: 12px; line-height: 16px; max-width: 170px;",
                },
            ],
        };
        footer.Attributes["data-slot"] = "toc-demo-reading-footer";

        var aside = new Div
        {
            Class = "flex shrink-0 flex-col",
            Style = "width: 224px; padding-top: 8px; gap: 16px;",
            Children = [toc, footer],
        };

        return new Div
        {
            Class = "flex w-full items-start",
            Style = "max-width: 700px; gap: 16px;",
            Children = [articleCard, aside],
        };
    }

    private static Div Section(int level, string heading, params string[] paragraphs)
    {
        var children = new NodeList(paragraphs.Length + 1)
        {
            HeadingNode(level, heading),
        };
        for (int i = 0; i < paragraphs.Length; i++)
        {
            children.Add(Paragraph(paragraphs[i]));
        }
        return new Div
        {
            Class = "flex flex-col",
            Style = level == 1 ? "gap: 12px; margin-top: 24px;" : "gap: 12px; margin-top: 16px;",
            Children = children,
        };
    }

    private static Div SectionWithCode(int level, string heading, string lead, string code)
    {
        var codeBox = new Div
        {
            Class = "rounded-[14px] border border-border-subtle bg-surface-muted",
            Style = "padding: 12px 14px; margin-top: 4px;",
            Children =
            [
                new UIText(code)
                {
                    Class = "font-mono text-foreground",
                    Style = "font-size: 12px; line-height: 19.2px; white-space: pre;",
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col",
            Style = "gap: 12px; margin-top: 16px;",
            Children =
            [
                HeadingNode(level, heading),
                Paragraph(lead),
                codeBox,
            ],
        };
    }

    private static UIText HeadingNode(int level, string title)
    {
        string style = level switch
        {
            1 => "font-size: 17px; line-height: 22px; letter-spacing: -0.5px;",
            2 => "font-size: 15px; line-height: 20px;",
            _ => "font-size: 13px; line-height: 18px;",
        };
        return TocProgress.Heading(new UIText(title)
        {
            Class = "font-medium text-foreground",
            Style = style,
        }, title, level);
    }

    private static UIText Paragraph(string text) => new(text)
    {
        Class = "text-secondary",
        Style = "font-size: 13px; line-height: 21.45px;",
    };
}

/// <summary>
/// Official <c>Compact.axaml</c>: the sourdough starter guide in a 420px scrollable pane
/// beside a compact <see cref="TocProgress"/> pill button that opens the stepped list in a 300px popup.
/// </summary>
public sealed partial class TocProgressCompactDemoView : Component
{
    private readonly ScrollController _articleScroll = new();

    /// <summary>Optional callback exposing mounted <see cref="TocProgress"/> and <see cref="ScrollController"/> for tests.</summary>
    public Action<TocProgress, ScrollController>? OnDemoReady { get; set; }

    protected override Node Build()
    {
        var content = new Div
        {
            Class = "flex flex-col",
            Style = "gap: 12px; padding: 0 16px 160px 0;",
            Children =
            [
                CompactHeading(1, "Before you start"),
                CompactParagraph("Pick a quiet weekend and a container with a loose lid. A clean glass jar works well because you can watch the bubbles rise along the sides."),
                CompactParagraph("Flour and water are all you need. Whole grain flour wakes the culture faster; plain flour keeps it calm once it is going."),

                CompactHeading(1, "Day one: the first mix"),
                CompactParagraph("Stir equal weights of flour and water into a thick paste, scrape the sides down and mark the level with a rubber band."),
                CompactParagraph("Leave it somewhere warm, away from direct sun. Nothing much will happen today, and that is fine."),

                CompactHeading(2, "What the smell means"),
                CompactParagraph("A sharp, fruity smell on day two is normal. It fades as the right microbes take over from the early ones."),
                CompactParagraph("A grey liquid on top only means the culture is hungry. Pour it off or stir it back in."),

                CompactHeading(1, "Feeding every day"),
                CompactParagraph("Each morning, keep a spoonful, discard the rest and feed it fresh flour and water. The routine matters more than the exact amounts."),
                CompactParagraph("After about a week the starter should double within a few hours of a feeding."),

                CompactHeading(2, "Keeping it in the fridge"),
                CompactParagraph("If you bake once a week, the starter can live in the fridge and be fed the day before you bake."),
                CompactParagraph("Give it two warm feedings before a big bake so it is lively again."),

                CompactHeading(1, "Your first loaf"),
                CompactParagraph("Use the starter at its peak, when it has domed and just begins to fall. A spoonful should float in water."),
                CompactParagraph("Mix, rest, fold a few times over the afternoon, shape, and let the cold of the fridge do the rest overnight."),

                CompactHeading(1, "When things go wrong"),
                CompactParagraph("Pink or orange streaks mean it is time to start over. Everything else can usually be fixed with a few regular feedings."),
                CompactParagraph("Write down what you did each day; patterns show up quickly."),
            ],
        };

        var scroller = new Div
        {
            ScrollController = _articleScroll,
            Class = "min-w-0 flex-1 h-full",
            Style = "overflow-y: auto; overflow-x: hidden;",
            Children = [content],
        };

        var compactAside = new Div
        {
            Class = "flex shrink-0 flex-col items-start",
            Style = "width: 220px;",
            Children =
            [
                new TocProgress
                {
                    Target = _articleScroll,
                    DisplayMode = TocProgressDisplayMode.Compact,
                    OnReady = t => OnDemoReady?.Invoke(t, _articleScroll),
                },
            ],
        };

        return new Div
        {
            Class = "flex w-full items-start rounded-[20px] border border-border bg-surface p-5",
            Style = "max-width: 820px; height: 420px; gap: 32px;",
            Children = [scroller, compactAside],
        };
    }

    private static UIText CompactHeading(int level, string text) => TocProgress.Heading(new UIText(text)
    {
        Class = "font-semibold text-foreground",
        Style = level == 1
            ? "font-size: 20px; line-height: 26px; margin-top: 12px;"
            : "font-size: 16px; line-height: 22px; margin-top: 6px;",
    }, text, level);

    private static UIText CompactParagraph(string text) => new(text)
    {
        Class = "text-secondary",
        Style = "font-size: 13px; line-height: 22px;",
    };
}

/// <summary>Interactive lab toggling ShowsTimeLeft / ShowsPercent, Finished state, and Motion levels.</summary>
internal sealed partial class TocProgressOptionsDemoView : Component
{
    private readonly State<bool> _showsTimeLeft = new(true);
    private readonly State<int> _selected = new(2);
    private readonly State<double> _progress = new(0.45);
    private TocProgress? _toc;

    private static readonly TocProgressEntry[] s_entries =
    [
        new("intro", "Introduction", 1, 0.0),
        new("tokens", "Design tokens", 1, 0.2),
        new("lanes", "Multi-level lanes", 2, 0.4),
        new("bends", "14px cubic S-bends", 3, 0.6),
        new("spring", "Critically damped spring", 2, 0.8),
        new("done", "Finished readout", 1, 1.0),
    ];

    protected override Node Build()
    {
        bool showsTime = _showsTimeLeft.Value;
        int active = _selected.Value;
        double prog = _progress.Value;

        var controls = new Div
        {
            Class = "flex flex-wrap items-center gap-3",
            Children =
            [
                new Div
                {
                    Class = "inline-flex items-center gap-2 text-xs text-secondary",
                    Children =
                    [
                        new ArcSwitch
                        {
                            Checked = showsTime,
                            OnCheckedChange = v => _showsTimeLeft.Value = v,
                        },
                        new UIText(showsTime ? "Showing time left" : "Showing percentage"),
                    ],
                },
                new ArcButton
                {
                    Size = ControlSize.Small,
                    Variant = ButtonVariant.Secondary,
                    OnClick = _ =>
                    {
                        _selected.Value = 0;
                        _progress.Value = 0.05;
                        _toc?.ScrollTo(0);
                    },
                    Children = [new UIText("Start")],
                },
                new ArcButton
                {
                    Size = ControlSize.Small,
                    Variant = ButtonVariant.Secondary,
                    OnClick = _ =>
                    {
                        _selected.Value = 3;
                        _progress.Value = 0.60;
                        _toc?.ScrollTo(3);
                    },
                    Children = [new UIText("Level 3")],
                },
                new ArcButton
                {
                    Size = ControlSize.Small,
                    Variant = ButtonVariant.Primary,
                    OnClick = _ =>
                    {
                        _selected.Value = s_entries.Length - 1;
                        _progress.Value = 1.0;
                        _toc?.ScrollTo(s_entries.Length - 1);
                    },
                    Children = [new UIText("Finish (100%)")],
                },
            ],
        };

        var card = new Div
        {
            Class = "rounded-[20px] border border-border bg-surface p-5",
            Style = "width: 260px;",
            Children =
            [
                new TocProgress
                {
                    Entries = s_entries,
                    ActiveIndex = active,
                    Progress = prog,
                    ReadingTime = 6.0,
                    ShowsTimeLeft = showsTime,
                    ShowsPercent = true,
                    DisplayMode = TocProgressDisplayMode.List,
                    OnActiveChanged = (i, e) =>
                    {
                        _selected.Value = i;
                        _progress.Value = e.Position;
                    },
                    OnReady = t => _toc = t,
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col items-center gap-5",
            Children = [controls, card],
        };
    }
}
