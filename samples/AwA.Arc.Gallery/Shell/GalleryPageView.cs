using System;
using System.Collections.Generic;
using AwA.Arc.Gallery.Catalog;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// Replicates ArcGallery's GalleryPageView: breadcrumb, 44px display title, summary,
/// "$ dotnet add package ..." + Ready status bar, Hero Preview/Code stage, usage sections,
/// API Reference table, and sticky right 196px "On this page" TOC.
/// </summary>
public sealed partial class GalleryPageView : Component
{
    private static readonly TableColumn[] s_apiColumns =
    [
        new TableColumn("Property", "prop", Sortable: true),
        new TableColumn("Type", "type", Sortable: false),
        new TableColumn("Default", "default", Sortable: false),
        new TableColumn("Description", "desc", Sortable: false),
    ];

    private string? _cachedSpecSlug;
    private ComponentPageSpec? _cachedSpec;
    private string? _cachedApiSlug;
    private IReadOnlyList<TableRow>? _cachedApiRows;

    private readonly ScrollController _scroll = new();
    private readonly State<int> _activeToc = new(0);

    public GalleryEntry? Entry { get; set; }
    public ToastStore? Toasts { get; set; }
    public Action<GalleryRoute>? OnNavigate { get; set; }

    protected override void OnUnmount()
    {
        _scroll.Stop();
        _cachedSpec = null;
        _cachedSpecSlug = null;
        _cachedApiRows = null;
        _cachedApiSlug = null;
    }

    protected override Node Build()
    {
        var entry = Entry ?? GalleryCatalog.AllComponents[0];
        var toasts = Toasts ?? new ToastStore();
        ComponentPageSpec spec;
        if (string.Equals(_cachedSpecSlug, entry.Slug, StringComparison.Ordinal) && _cachedSpec is not null)
        {
            spec = _cachedSpec;
        }
        else
        {
            spec = ComponentDemoRegistry.Get(entry);
            _cachedSpecSlug = entry.Slug;
            _cachedSpec = spec;
        }

        UseEffect(() =>
        {
            _scroll.ScrollTo(0, 0);
            _activeToc.Value = 0;
            return null;
        }, entry.Slug);

        // Build TOC section list
        var tocSections = new List<string>();
        foreach (var ex in spec.Examples)
        {
            tocSections.Add(ex.Title);
        }
        if (spec.ApiProps.Count > 0)
        {
            tocSections.Add("API reference");
        }

        // 1. Breadcrumb: Components > Category > Title
        var breadcrumbItems = new NodeList();
        var rootCrumb = new UIButton
        {
            Class = "text-[13px] text-muted hover:text-foreground transition-colors cursor-pointer bg-transparent border-0 p-0 outline-none",
            OnClick = _ => OnNavigate?.Invoke(entry.IsDoc ? GalleryRoute.ForDoc("getting-started") : GalleryRoute.ComponentsIndex),
            Children = [new UIText(entry.IsDoc ? "Docs" : "Components")],
        };
        rootCrumb.Attributes["type"] = "button";
        breadcrumbItems.Add(rootCrumb);
        breadcrumbItems.Add(Glyph(ArcIcons.ChevronRight, "size-3 text-muted pointer-events-none"));
        if (!entry.IsDoc)
        {
            breadcrumbItems.Add(new UIText(entry.CategoryTitle) { Class = "text-[13px] text-muted" });
            breadcrumbItems.Add(Glyph(ArcIcons.ChevronRight, "size-3 text-muted pointer-events-none"));
        }
        breadcrumbItems.Add(new UIText(entry.Title) { Class = "text-[13px] font-medium text-foreground" });

        var breadcrumb = new Div
        {
            Class = "flex flex-wrap items-center gap-2",
            Children = breadcrumbItems,
        };

        var titleRowChildren = new NodeList
        {
            new UIText(entry.Title) { Class = "text-[42px] font-semibold tracking-tight leading-[1.08] text-foreground" },
        };
        if (entry.IsPro)
        {
            titleRowChildren.Add(new Span("Pro")
            {
                Class = "inline-flex items-center rounded-pill border border-accent/25 bg-accent-subtle px-2.5 py-1 text-xs font-semibold text-accent",
            });
        }

        // 2. Title (44px display) + Summary (max-w-640px)
        var headerBlock = new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                breadcrumb,
                new Div { Class = "mt-0.5 flex flex-wrap items-center gap-3", Children = titleRowChildren },
                new UIText(entry.Summary) { Class = "max-w-[640px] text-base leading-relaxed text-secondary" },
            ],
        };

        // 3. Install command + Ready status pill + Copy snippet button (exact ArcGallery BuildUsage)
        string installCmd = $"dotnet add package {entry.Package}";
        var installBox = new Div
        {
            Class = "inline-flex h-9 items-center gap-2 rounded-[10px] border border-border-subtle bg-surface-muted pl-3 pr-1",
            Children =
            [
                new UIText("$") { Class = "font-mono text-[13px] text-muted select-none" },
                new UIText(installCmd) { Class = "font-mono text-[13px] text-secondary" },
                new CopyButton
                {
                    Text = installCmd,
                    Size = ControlSize.Small,
                    Variant = ButtonVariant.Ghost,
                    Class = "min-h-7 h-7 px-2",
                    OnCopy = _ => toasts.Show(new ToastOptions
                    {
                        Title = "Copied install command",
                        Description = installCmd,
                        Tone = ToastTone.Success,
                        DurationMs = 2200,
                    }),
                },
            ],
        };

        var statusChip = new Div
        {
            Class = "inline-flex h-9 items-center gap-2 rounded-full bg-surface-muted px-3 text-[13px] font-medium text-secondary",
            Children =
            [
                new Span { Class = "size-2 rounded-full bg-success" },
                new UIText(entry.IsDoc ? "Guide" : "Ready"),
            ],
        };

        string firstCode = spec.Examples.Count > 0
            ? (spec.Examples[0].AwauiCode ?? spec.Examples[0].Code)
            : $"<{entry.ClassName} />";
        var copySnippet = new CopyButton
        {
            Text = firstCode,
            Label = "Copy code",
            CopiedLabel = "Copied",
            Size = ControlSize.Small,
            Variant = ButtonVariant.Secondary,
            OnCopy = _ => toasts.Show(new ToastOptions
            {
                Title = $"Copied {entry.Title} snippet",
                Tone = ToastTone.Success,
                DurationMs = 2200,
            }),
        };

        var usageBar = new Div
        {
            Class = "mt-6 flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-3", Children = [installBox, statusChip] },
                copySnippet,
            ],
        };

        // 4. Demo sections (Hero first, then Usage examples)
        var bodyChildren = new NodeList
        {
            headerBlock,
            usageBar,
        };

        if (!string.IsNullOrEmpty(spec.Guidance))
        {
            bodyChildren.Add(new Div
            {
                Class = "mt-6 rounded-[18px] border border-border-subtle bg-surface px-4 py-3 text-sm leading-relaxed text-secondary",
                Children = [new UIText(spec.Guidance)],
            });
        }

        for (int i = 0; i < spec.Examples.Count; i++)
        {
            var ex = spec.Examples[i];
            bodyChildren.Add(new Div
            {
                Class = i == 0 ? "mt-7 w-full" : "mt-10 w-full",
                Children =
                [
                    new GalleryDemoView
                    {
                        Key = $"{entry.Slug}-demo-{i}",
                        Section = ex,
                        Toasts = toasts,
                        ShowHeading = i > 0,
                    },
                ],
            });
        }

        // 5. API Reference Table (cached by entry slug so TOC clicks never rebuild 20-40 Dictionaries)
        if (spec.ApiProps.Count > 0)
        {
            if (!string.Equals(_cachedApiSlug, entry.Slug, StringComparison.Ordinal) || _cachedApiRows is null)
            {
                var builtRows = new List<TableRow>(spec.ApiProps.Count);
                for (int i = 0; i < spec.ApiProps.Count; i++)
                {
                    var p = spec.ApiProps[i];
                    builtRows.Add(new TableRow(
                        p.Name,
                        new Dictionary<string, string>
                        {
                            ["prop"] = p.Name,
                            ["type"] = p.Type,
                            ["default"] = p.Default,
                            ["desc"] = p.Description,
                        },
                        new Dictionary<string, Node>
                        {
                            ["prop"] = new Span
                            {
                                Class = "rounded-[6px] bg-surface-muted px-1.5 py-0.5 font-mono text-xs font-medium text-foreground",
                                Children = [new UIText(p.Name)],
                            },
                            ["type"] = new UIText(p.Type) { Class = "font-mono text-xs text-accent-strong" },
                            ["default"] = new UIText(p.Default) { Class = "font-mono text-xs text-muted" },
                            ["desc"] = new UIText(p.Description) { Class = "text-[13px] text-secondary" },
                        }));
                }
                _cachedApiSlug = entry.Slug;
                _cachedApiRows = builtRows;
            }

            bodyChildren.Add(new Div
            {
                Class = "mt-12 flex flex-col gap-3",
                Children =
                [
                    new UIText("API reference") { Class = "text-[22px] font-semibold tracking-tight text-foreground" },
                    new UIText($"Public properties and callbacks on {entry.ClassName}.") { Class = "text-sm text-secondary" },
                    new Table
                    {
                        Columns = s_apiColumns,
                        Rows = _cachedApiRows,
                        Striped = false,
                        Hoverable = true,
                    },
                ],
            });
        }

        // Main scrollable document column (max-w 880px + px-8 lg:px-14 pt-9 pb-24 matching ArcGallery)
        var mainScroll = new Div
        {
            Class = "relative flex-1 min-w-0 min-h-0 overflow-y-auto overscroll-contain",
            ScrollController = _scroll,
            Children =
            [
                new Div
                {
                    Class = "mx-auto flex w-full max-w-[880px] flex-col px-8 lg:px-14 pt-9 pb-24",
                    Children = bodyChildren,
                },
            ],
        };

        Node tocColumn = tocSections.Count >= 2
            ? new GalleryToc
            {
                Sections = tocSections,
                ActiveIndex = Math.Clamp(_activeToc.Value, 0, tocSections.Count - 1),
                UiArcSlug = entry.ArcSlug,
                OnSelect = idx =>
                {
                    _activeToc.Value = idx;
                    _scroll.ScrollTo(0, idx * 360f);
                },
                OnBackToTop = () =>
                {
                    _activeToc.Value = 0;
                    _scroll.ScrollTo(0, 0);
                },
            }
            : new Fragment([]);

        return new Div
        {
            Class = "flex h-full flex-1 min-w-0 bg-background",
            Children = [mainScroll, tocColumn],
        };
    }

    private static UISvg Glyph(SvgDocument doc, string cls)
    {
        var svg = new UISvg(doc) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
