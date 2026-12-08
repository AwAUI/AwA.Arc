using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An editorial article item displayed in <see cref="BlogGrid"/>.</summary>
public sealed record BlogPostItem(
    string Id,
    string Title,
    string Excerpt,
    string Category,
    string Author,
    string Date,
    string ReadTime,
    string Body,
    bool Featured = false);

/// <summary>
/// Blog index with featured post hero card, category filter pills, post cards grid,
/// pagination, and an in-place article reader view with Back button.
/// </summary>
public sealed partial class BlogGrid : Component
{
    private static readonly BlogPostItem[] DefaultPosts =
    [
        new(
            "designing-spring-motion",
            "Designing spring physics that feel weightless at 120Hz",
            "How we tuned critically damped springs across 145 production blocks so every surface settles without overshoot or jitter.",
            "Design",
            "Maya Lin",
            "Oct 18, 2026",
            "6 min read",
            "Great interface motion disappears into direct manipulation. When a drawer glides open or a pill indicator slides to the active tab, users should feel momentum rather than watching a canned easing curve.\n\nIn AwA.Arc we standardized three spring presets—Snappy, Smooth, and Gentle—calibrated to settle within 240ms while preserving pointer velocity. Every component also respects reduced-motion and motion-off tokens without breaking layout geometry.",
            Featured: true),
        new(
            "aot-trimmed-ui",
            "Zero-reflection UI trees with NativeAOT and source generators",
            "Compiling component markup and Tailwind utility sheets at build time cuts cold startup below 40 milliseconds.",
            "Engineering",
            "Devon Brooks",
            "Oct 12, 2026",
            "8 min read",
            "Traditional desktop UI frameworks pay a steep reflection tax on startup. By compiling Tailwind styles and markup trees directly into C# during the build, AwAUI eliminates runtime style parsing and enables full NativeAOT trimming across macOS, Windows, and Linux."),
        new(
            "semantic-color-tokens",
            "Why semantic surface elevation beats raw gray palettes",
            "Mapping background, surface, surface-raised, and border-subtle tokens keeps dark and high-contrast themes effortless.",
            "Design",
            "Sora Takahashi",
            "Oct 05, 2026",
            "5 min read",
            "Hard-coded hex shades fracture the moment you introduce dark mode or custom brand accents. Semantic tokens encode intent—elevation, emphasis, and state—so every marketing block adapts cleanly to light, dark, and custom themes."),
        new(
            "accessible-data-viz",
            "Keyboard-first charts and live region announcements",
            "Making sparklines, bar charts, and KPI readouts navigable without touching a mouse.",
            "Accessibility",
            "Elena Alvarez",
            "Sep 29, 2026",
            "7 min read",
            "Data visualization is often a black box for screen-reader users. Pairing crisp vector charts with polite live-region announcers and keyboard step controls ensures every insight is reachable by everyone."),
        new(
            "shipping-pricing-blocks",
            "Lessons from building eight interactive pricing patterns",
            "From seat sliders to live checkout receipts: small feedback loops that build buyer confidence.",
            "Product",
            "Noah Patel",
            "Sep 21, 2026",
            "4 min read",
            "Pricing pages convert best when buyers can test their exact seat count and billing cadence without hunting for a sales call. Rolling counters, clear proration breakdowns, and instant promo feedback turn hesitation into clarity."),
        new(
            "scaling-design-systems",
            "How multi-package block libraries stay fast at 145+ blocks",
            "Splitting Core, Marketing, Analytics, AI, App, and Screens keeps build times snappy and dependencies clean.",
            "Engineering",
            "Hannah Kim",
            "Sep 14, 2026",
            "6 min read",
            "Monolithic component packages slow down every edit-compile loop. Splitting domain blocks into focused packages over a tiny shared core lets teams import only the surfaces they ship."),
        new(
            "editorial-typography",
            "Setting display typography for developer tools",
            "Balancing tight tracking, tabular numerals, and generous whitespace across heroes and changelogs.",
            "Design",
            "Maya Lin",
            "Sep 03, 2026",
            "5 min read",
            "Developer interfaces live and die by scan speed. Pairing tight display headlines with tabular numeric alignment makes dashboards, pricing tables, and changelogs effortless to read at a glance."),
    ];

    private readonly State<string> _category = new("All");
    private readonly State<int> _page = new(1);
    private readonly State<string?> _activePostId = new((string?)null);

    public IReadOnlyList<BlogPostItem>? Posts { get; set; }
    public int PageSize { get; set; } = 4;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var posts = Posts is { Count: > 0 } ? Posts : DefaultPosts;
        string? activeId = _activePostId.Value;

        if (!string.IsNullOrEmpty(activeId))
        {
            BlogPostItem? openPost = null;
            for (int i = 0; i < posts.Count; i++)
            {
                if (posts[i].Id == activeId)
                {
                    openPost = posts[i];
                    break;
                }
            }
            if (openPost is not null)
            {
                return BuildReaderView(openPost);
            }
        }

        string activeCategory = _category.Value;
        var categories = new List<string> { "All" };
        for (int i = 0; i < posts.Count; i++)
        {
            if (!categories.Contains(posts[i].Category)) categories.Add(posts[i].Category);
        }

        BlogPostItem featured = posts[0];
        for (int i = 0; i < posts.Count; i++)
        {
            if (posts[i].Featured)
            {
                featured = posts[i];
                break;
            }
        }

        var filtered = new List<BlogPostItem>();
        for (int i = 0; i < posts.Count; i++)
        {
            var p = posts[i];
            if (activeCategory != "All" && !string.Equals(p.Category, activeCategory, StringComparison.OrdinalIgnoreCase)) continue;
            if (activeCategory == "All" && p.Id == featured.Id) continue;
            filtered.Add(p);
        }

        int pageSize = Math.Max(1, PageSize);
        int totalPages = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)pageSize));
        int page = Math.Clamp(_page.Value, 1, totalPages);
        int start = (page - 1) * pageSize;
        int end = Math.Min(filtered.Count, start + pageSize);

        var filterPills = new NodeList();
        for (int i = 0; i < categories.Count; i++)
        {
            string cat = categories[i];
            filterPills.Add(BlockParts.PillButton(cat, cat == activeCategory, () =>
            {
                _category.Value = cat;
                _page.Value = 1;
            }));
        }

        // Featured hero card (shown on All)
        var contentChildren = new NodeList
        {
            new Div { Class = "flex flex-wrap items-center justify-between gap-3", Children = [new Div { Class = "flex flex-wrap items-center gap-1.5", Children = filterPills }, new Span { Class = "text-xs text-muted", Children = [new UIText(filtered.Count.ToString(CultureInfo.InvariantCulture) + " articles")] }] },
        };

        if (activeCategory == "All")
        {
            var featCard = new Div
            {
                Class = "arc-mkt-card rounded-panel border border-border bg-surface-raised p-6 flex flex-col gap-3 cursor-pointer hover:border-border-strong shadow-resting",
                OnClick = _ => _activePostId.Value = featured.Id,
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2 flex-wrap",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Featured")] },
                            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(featured.Category)] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(featured.Date + " · " + featured.ReadTime)] },
                        ],
                    },
                    new Div { Class = "text-xl font-semibold tracking-tight text-foreground", Children = [new UIText(featured.Title)] },
                    new Div { Class = "text-sm text-secondary leading-relaxed max-w-2xl", Children = [new UIText(featured.Excerpt)] },
                    new Div
                    {
                        Class = "flex items-center justify-between pt-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Avatar { Name = featured.Author, Size = ControlSize.Small },
                                    new Span { Class = "text-xs font-medium text-foreground", Children = [new UIText(featured.Author)] },
                                ],
                            },
                            new Span
                            {
                                Class = "inline-flex items-center gap-1 text-xs font-semibold text-accent",
                                Children = [new UIText("Read article"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
                            },
                        ],
                    },
                ],
            };
            contentChildren.Add(featCard);
        }

        // Grid of post cards
        var cards = new NodeList();
        for (int i = start; i < end; i++)
        {
            var post = filtered[i];
            cards.Add(new Div
            {
                Class = "arc-mkt-card rounded-panel border border-border bg-surface p-5 flex flex-col justify-between gap-4 cursor-pointer hover:border-border-strong",
                OnClick = _ => _activePostId.Value = post.Id,
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(post.Category)] },
                                    new Span { Class = "text-xs text-muted", Children = [new UIText(post.ReadTime)] },
                                ],
                            },
                            new Div { Class = "text-base font-semibold tracking-tight text-foreground leading-snug", Children = [new UIText(post.Title)] },
                            new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(post.Excerpt)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between pt-3 border-t border-border-subtle text-xs",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Avatar { Name = post.Author, Size = ControlSize.Small },
                                    new Span { Class = "font-medium text-foreground", Children = [new UIText(post.Author)] },
                                ],
                            },
                            new Span { Class = "text-muted", Children = [new UIText(post.Date)] },
                        ],
                    },
                ],
            });
        }

        contentChildren.Add(new Div { Class = "grid grid-cols-1 md:grid-cols-2 gap-4", Children = cards });

        if (totalPages > 1)
        {
            contentChildren.Add(new Div
            {
                Class = "flex justify-center pt-2",
                Children =
                [
                    new Pagination
                    {
                        Page = page,
                        TotalPages = totalPages,
                        PageChanged = p => _page.Value = p,
                    },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-blog-grid",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Journal & Engineering Blog", "Product releases, architecture deep-dives, and design essays", null, ArcIcons.BookOpen),
                new Div { Class = "p-5 flex flex-col gap-5", Children = contentChildren },
            ]);
    }

    private Div BuildReaderView(BlogPostItem post)
    {
        string[] paragraphs = post.Body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        var paraNodes = new NodeList();
        for (int i = 0; i < paragraphs.Length; i++)
        {
            paraNodes.Add(new Div { Class = "text-sm text-secondary leading-7", Children = [new UIText(paragraphs[i])] });
        }

        var backButton = new Button
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _activePostId.Value = null,
            Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"), new UIText("Back to articles")],
        };

        var body = new Div
        {
            Class = "p-6 flex flex-col gap-5 max-w-3xl",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(post.Category)] },
                        new Span { Class = "text-xs text-muted", Children = [new UIText(post.Date + " · " + post.ReadTime)] },
                    ],
                },
                new Div { Class = "text-2xl font-semibold tracking-tight text-foreground leading-tight", Children = [new UIText(post.Title)] },
                new Div
                {
                    Class = "flex items-center gap-3 pb-4 border-b border-border-subtle",
                    Children =
                    [
                        new Avatar { Name = post.Author, Size = ControlSize.Medium },
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span { Class = "text-sm font-medium text-foreground", Children = [new UIText(post.Author)] },
                                new Span { Class = "text-xs text-muted", Children = [new UIText("Staff Author · Arc Team")] },
                            ],
                        },
                    ],
                },
                new Div { Class = "flex flex-col gap-4", Children = paraNodes },
            ],
        };

        return BlockParts.Shell(
            "arc-block-blog-grid",
            Class,
            Rest,
            [
                BlockParts.HeaderBar("Article reader", post.Category + " · " + post.ReadTime, backButton, ArcIcons.BookOpen),
                body,
            ]);
    }
}
