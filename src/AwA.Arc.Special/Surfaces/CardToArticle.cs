using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>One editorial story card inside <see cref="CardToArticle"/>.</summary>
public sealed record CardToArticleItem(
    string Id,
    string Tag,
    string Title,
    string Meta,
    string Author,
    string Published,
    string Body,
    int SceneIndex = 0);

/// <summary>
/// Editorial grid of story cards with vector-drawn landscape hero illustrations that expand into a
/// full reading sheet with a top reading-progress bar, pull quotes, and smooth return to the grid.
/// </summary>
public sealed partial class CardToArticle : Component
{
    private static readonly IReadOnlyList<CardToArticleItem> s_defaultItems =
    [
        new(
            "cloud-reading",
            "Field guide",
            "Reading the clouds before a long hike",
            "5 min read",
            "Sigrid Vale",
            "Oct 21, 2026",
            "Most mountain storms announce themselves hours ahead. You only need to know which clouds are messengers and which are just passing through.\n\n> If the cloud tops are still climbing at lunch, plan to be off the summit by two.\n\nKeep a small notebook of what you saw at the trailhead and what the afternoon brought. After a season, the sky over your own hills becomes easy to read.",
            0),
        new(
            "island-ferry",
            "Interview",
            "A morning aboard the island ferry",
            "4 min read",
            "Tomas Brekke",
            "Oct 14, 2026",
            "Captain Elin Haug has crossed the same eleven kilometres of water four times a day for nineteen years. She still checks the wind before her coffee.\n\n> Every crossing looks the same from the shore. From the bridge, no two are alike.\n\nAsked what she would change, she points at the worn wooden bench by the stern rail. Nothing, she says, as long as that stays.",
            1),
        new(
            "overnight-bread",
            "Recipe",
            "Slow-proof bread for weeknight bakers",
            "6 min read",
            "Hana Okafor",
            "Oct 3, 2026",
            "Mix the dough after dinner, leave it in the fridge, and bake before work. The cold does the kneading while you sleep.\n\n> A slow rise gives the yeast time to build flavour that a quick loaf never reaches.\n\nIn the morning, shape the dough on a floured board, let it rest for half an hour and bake it in a lidded pot at 240 C.",
            2),
        new(
            "desert-moss",
            "Science",
            "How moss survives a year without rain",
            "3 min read",
            "Arjun Mehra",
            "Sep 26, 2026",
            "Some mosses dry out completely in summer, turning brittle and brown. Months later, a single shower brings them back to green within hours.\n\n> A dried moss is not dead. It is simply waiting.\n\nResearchers study these plants to learn how crops might cope with longer droughts.",
            3),
    ];

    private readonly State<string?> _openId = new((string?)null);
    private readonly State<double> _readProgress = new(0.25);

    public IReadOnlyList<CardToArticleItem>? Items { get; set; }
    public string? OpenItemId { get; set; }
    public Action<CardToArticleItem?>? OnOpenItemChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private void OpenCard(CardToArticleItem item)
    {
        _openId.Value = item.Id;
        _readProgress.Value = 0.28;
        OnOpenItemChanged?.Invoke(item);
    }

    private void CloseArticle()
    {
        _openId.Value = null;
        OnOpenItemChanged?.Invoke(null);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var items = Items is { Count: > 0 } ? Items : s_defaultItems;
        string? openId = OpenItemId ?? _openId.Value;
        double readProg = _readProgress.Value;

        CardToArticleItem? openItem = null;
        if (openId is not null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i].Id, openId, StringComparison.Ordinal))
                {
                    openItem = items[i];
                    break;
                }
            }
        }

        if (openItem is not null)
        {
            var closeBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-pill border border-border bg-surface/90 px-3 py-1 text-xs font-semibold text-foreground shadow-resting hover:bg-surface-muted cursor-pointer",
                OnClick = _ => CloseArticle(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.X, "size-3.5"), new UIText("Close")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["data-slot"] = "arc-card-to-article-close";

            var paragraphs = openItem.Body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
            var bodyNodes = new NodeList(paragraphs.Length + 1);
            for (int i = 0; i < paragraphs.Length; i++)
            {
                string para = paragraphs[i].Trim();
                if (para.StartsWith('>'))
                {
                    bodyNodes.Add(new Div
                    {
                        Class = "my-1 border-l-2 border-accent bg-accent-subtle/40 px-3.5 py-2 text-xs italic text-foreground",
                        Children = [new UIText(para.TrimStart('>').Trim())],
                    });
                }
                else
                {
                    bodyNodes.Add(new UIText(para) { Class = "text-xs leading-relaxed text-secondary" });
                }
            }

            var progressBar = new Div
            {
                Class = "h-1 w-full overflow-hidden bg-surface-muted",
                Children =
                [
                    new Div
                    {
                        Class = "h-full bg-accent transition-all",
                        Style = FormattableString.Invariant($"width: {Math.Clamp(readProg * 100.0, 5.0, 100.0):0.#}%;"),
                    },
                ],
            };

            var finishBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control bg-accent-subtle px-2.5 py-1 text-[11px] font-semibold text-accent hover:opacity-90 cursor-pointer",
                OnClick = _ => _readProgress.Value = readProg >= 0.99 ? 0.25 : 1.0,
                Children = [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3"), new UIText(readProg >= 0.99 ? "Read again" : "Mark finished")],
            };
            finishBtn.Attributes["type"] = "button";

            var article = new Div
            {
                TabIndex = 0,
                Class = "flex flex-col overflow-hidden rounded-panel border border-border bg-surface-raised shadow-floating outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        CloseArticle();
                    }
                },
                Children =
                [
                    progressBar,
                    new Div
                    {
                        Class = "relative h-40 w-full overflow-hidden",
                        Children =
                        [
                            BuildSceneCanvas(tokens, openItem.SceneIndex, 540f, 160f),
                            new Div
                            {
                                Class = "absolute right-3 top-3",
                                Children = [closeBtn],
                            },
                            new Div
                            {
                                Class = "absolute bottom-3 left-4 flex flex-col gap-0.5",
                                Children =
                                [
                                    new Span(openItem.Tag) { Class = "w-fit rounded-pill bg-surface/85 px-2 py-0.5 text-[10px] font-semibold text-foreground" },
                                    new UIText(openItem.Title) { Class = "text-base font-bold text-accent-foreground" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-3 p-5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center justify-between gap-2 border-b border-border-subtle pb-2.5 text-[11px] text-muted",
                                Children =
                                [
                                    new UIText(openItem.Author + " · " + openItem.Published + " · " + openItem.Meta),
                                    finishBtn,
                                ],
                            },
                            new Div { Class = "flex flex-col gap-2.5", Children = bodyNodes },
                        ],
                    },
                ],
            };
            article.Attributes["data-slot"] = "arc-card-to-article-sheet";

            return ArcSpecialParts.Style(new Div { Children = [article] }, "arc-card-to-article", "w-full max-w-2xl", Class, Rest);
        }

        var cards = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var cardBtn = new UIButton
            {
                Key = item.Id,
                Class = "group relative flex h-44 flex-col justify-end overflow-hidden rounded-panel border border-border bg-surface-raised text-left shadow-resting hover:shadow-raised transition-shadow cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OpenCard(item),
                Children =
                [
                    BuildSceneCanvas(tokens, item.SceneIndex, 280f, 176f),
                    new Div
                    {
                        Class = "relative z-10 flex flex-col gap-1 p-3.5",
                        Style = "background: linear-gradient(to top, rgba(12,14,18,0.82), rgba(12,14,18,0.0));",
                        Children =
                        [
                            new Span(item.Tag) { Class = "w-fit rounded-pill bg-surface/85 px-2 py-0.5 text-[10px] font-semibold text-foreground" },
                            new UIText(item.Title) { Class = "text-sm font-bold leading-snug text-white" },
                            new UIText(item.Meta) { Class = "text-[11px] text-white/80" },
                        ],
                    },
                ],
            };
            cardBtn.Attributes["type"] = "button";
            cardBtn.Attributes["data-slot"] = "arc-card-to-article-card";
            cards.Add(cardBtn);
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div { Class = "grid w-full grid-cols-1 gap-3 sm:grid-cols-2", Children = cards },
                ],
            },
            "arc-card-to-article",
            "flex w-full max-w-2xl flex-col gap-2 text-foreground",
            Class,
            Rest);
    }

    private static PaintSurface BuildSceneCanvas(ArcDesignTokens tokens, int sceneIndex, float w, float h)
    {
        var c1 = ArcSpecialParts.SeriesColor(tokens, sceneIndex);
        var c2 = ArcSpecialParts.SeriesColor(tokens, sceneIndex + 2);
        return new PaintSurface((dc, rect) =>
        {
            var sky = new LinearGradientBrush(
                new Point(0f, 0f),
                new Point(0f, rect.Height),
                [
                    new GradientStop(0f, ArcSpecialParts.LerpColor(c1, tokens.SurfaceMuted, 0.25f)),
                    new GradientStop(1f, ArcSpecialParts.LerpColor(c2, tokens.Background, 0.45f)),
                ]);
            dc.FillRect(new Rect(0f, 0f, rect.Width, rect.Height), sky);

            // Sun / moon orb
            ArcSpecialParts.DrawCircle(dc, rect.Width * 0.76f, rect.Height * 0.28f, 18f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.8f));

            // Back ridge
            var back = new PathBuilder();
            back.MoveTo(0f, rect.Height);
            back.LineTo(0f, rect.Height * 0.56f);
            back.LineTo(rect.Width * 0.34f, rect.Height * 0.38f);
            back.LineTo(rect.Width * 0.68f, rect.Height * 0.58f);
            back.LineTo(rect.Width, rect.Height * 0.44f);
            back.LineTo(rect.Width, rect.Height);
            back.Close();
            dc.FillPath(back.ToPath(), ArcSpecialParts.WithAlpha(c1, 0.55f));

            // Front ridge
            var front = new PathBuilder();
            front.MoveTo(0f, rect.Height);
            front.LineTo(0f, rect.Height * 0.72f);
            front.LineTo(rect.Width * 0.28f, rect.Height * 0.60f);
            front.LineTo(rect.Width * 0.58f, rect.Height * 0.76f);
            front.LineTo(rect.Width * 0.86f, rect.Height * 0.62f);
            front.LineTo(rect.Width, rect.Height * 0.70f);
            front.LineTo(rect.Width, rect.Height);
            front.Close();
            dc.FillPath(front.ToPath(), ArcSpecialParts.WithAlpha(tokens.Foreground, 0.38f));
        })
        {
            Width = w,
            Height = h,
            Class = "pointer-events-none absolute inset-0 h-full w-full",
        };
    }
}
