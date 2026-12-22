using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Shell;

/// <summary>
/// High-performance /components Atlas view backed by a single retained <see cref="DrawingSurface"/>
/// with viewport culling and cached <see cref="TextLayout"/>s (replaces ~1,600+ DOM nodes and
/// 65 blurred box-shadows with 1 culled surface for locked 60/120 fps scrolling on Desktop &amp; WASM).
/// </summary>
public sealed partial class GalleryComponentsView : Component
{
    private static readonly string[] s_tabs = ["All", "Core", "Inputs", "Overlays", "Data & Media", "Applications", "Special", "Blocks & Mobile"];
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "ui-monospace", "monospace"];
    private static readonly Stroke s_borderStroke = new(1f);

    private const float BaseCardRadius = 22f;
    private const float CardPad = 16f;
    private const float CardGap = 16f;
    private const float HeaderH = 22f;
    private const float HeaderGap = 12f;
    private const float PillPadX = 12f;
    private const float PillH = 30f;
    private const float BasePillRadius = 10f;
    private const float PillGap = 6f;
    private const float CullOverscanY = 280f;

    private readonly State<string> _tab = new("All");
    private readonly State<string> _query = new("");

    private readonly ScrollController _scrollController = new();
    private readonly Ref<Element> _scrollRef = new();
    private readonly Ref<Element> _surfaceRef = new();

    private readonly List<AtlasCard> _cards = new(64);
    private readonly Dictionary<string, TextLayout> _titleCache = new(128, StringComparer.Ordinal);
    private readonly Dictionary<string, TextLayout> _countCache = new(64, StringComparer.Ordinal);
    private readonly Dictionary<string, TextLayout> _pillCache = new(512, StringComparer.Ordinal);

    private string _activeTab = "All";
    private string _activeQuery = string.Empty;
    private string _layoutKey = string.Empty;
    private float _layoutWidth;
    private float _totalHeight = 400f;
    private float _lastPaintedScrollY = float.NaN;
    private int _hoveredCard = -1;
    private int _hoveredPill = -1;
    private int _surfaceVersion;
    private bool _themeSubscribed;
    private bool _scrollSubscribed;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<ScrollEvent> _onScrolled;
    private readonly Action<DrawingSurfacePaintContext> _drawAtlas;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureAtlas;

    internal int LastPaintedCardCount { get; private set; }

    public GalleryComponentsView()
    {
        _onThemeChanged = _ => InvalidateSurface();
        _onScrolled = _ => HandleScroll();
        _drawAtlas = ctx => PaintAtlas(ctx, _activeTab, _activeQuery);
        _measureAtlas = ctx => MeasureAtlas(ctx, _activeTab, _activeQuery);
    }

    public Action<GalleryRoute>? OnNavigate { get; set; }

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _onThemeChanged;
        }
        if (!_scrollSubscribed)
        {
            _scrollSubscribed = true;
            _scrollController.Scrolled += _onScrolled;
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _onThemeChanged;
        }
        if (_scrollSubscribed)
        {
            _scrollSubscribed = false;
            _scrollController.Scrolled -= _onScrolled;
        }
    }

    private void HandleScroll()
    {
        float y = (float)_scrollController.OffsetY;
        if (!float.IsFinite(_lastPaintedScrollY) || MathF.Abs(y - _lastPaintedScrollY) >= CullOverscanY * 0.45f)
        {
            InvalidateSurface();
        }
    }

    protected override Node Build()
    {
        string activeTab = _tab.Value;
        string query = _query.Value.Trim();
        if (!string.Equals(_activeTab, activeTab, StringComparison.Ordinal)
            || !string.Equals(_activeQuery, query, StringComparison.Ordinal))
        {
            _activeTab = activeTab;
            _activeQuery = query;
            _surfaceVersion++;
        }

        var tabOptions = new SegmentedOption[s_tabs.Length];
        for (int i = 0; i < s_tabs.Length; i++)
        {
            string name = s_tabs[i];
            int count = CountForTab(name, query);
            tabOptions[i] = new SegmentedOption(name, $"{name} ({count})");
        }

        var controlsBar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new SegmentedControl
                {
                    Size = ControlSize.Small,
                    Options = tabOptions,
                    Value = activeTab,
                    ValueChanged = v =>
                    {
                        _hoveredCard = -1;
                        _hoveredPill = -1;
                        _tab.Value = v;
                    },
                },
                new Div
                {
                    Class = "w-full sm:w-[320px]",
                    Children =
                    [
                        new SearchField
                        {
                            Size = ControlSize.Small,
                            Placeholder = "Filter components...",
                            Value = _query.Value,
                            ValueChanged = v =>
                            {
                                _hoveredCard = -1;
                                _hoveredPill = -1;
                                _query.Value = v;
                            },
                        },
                    ],
                },
            ],
        };

        int totalMatches = CountForTab(activeTab, query);
        Node atlasBody;
        if (totalMatches > 0)
        {
            var atlasSurface = new DrawingSurface(_drawAtlas)
            {
                Ref = _surfaceRef,
                Class = "block w-full cursor-default select-none",
                Measure = _measureAtlas,
                LayoutVersion = _surfaceVersion,
                PaintVersion = _surfaceVersion,
                OnPointerMove = e => HandlePointerMove(e),
                OnPointerLeave = _ => ClearHover(),
                OnPointerDown = e => HandlePointerDown(e),
            };
            atlasSurface.Attributes["data-slot"] = "gallery-components-atlas";
            atlasBody = atlasSurface;
        }
        else
        {
            atlasBody = new EmptyState
            {
                Icon = ArcIcons.Search,
                Title = "No components match",
                Description = $"No entries matched \"{query}\" in the {activeTab} tab.",
                ActionLabel = "Clear filter",
                OnAction = () =>
                {
                    _query.Value = "";
                    _tab.Value = "All";
                },
            };
        }

        return new Div
        {
            Ref = _scrollRef,
            ScrollController = _scrollController,
            Class = "relative flex-1 min-h-0 w-full overflow-y-auto overscroll-contain bg-background",
            Children =
            [
                new Div
                {
                    Class = "mx-auto flex w-full max-w-[1160px] flex-col gap-6 px-6 pt-10 pb-20",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                new UIText("Components") { Class = "text-[40px] font-semibold tracking-tight leading-none text-foreground" },
                                new UIText($"Browse all {GalleryCatalog.TotalComponentCount} implemented AwA.Arc components across {GalleryCatalog.Categories.Count} sidebar groups.")
                                {
                                    Class = "max-w-[640px] text-[15px] text-secondary",
                                },
                            ],
                        },
                        controlsBar,
                        atlasBody,
                    ],
                },
            ],
        };
    }

    private Size MeasureAtlas(DrawingSurfaceMeasureContext ctx, string activeTab, string query)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 1080f;
        EnsureLayout(ctx.TextEngine, w, activeTab, query);
        return new Size(w, _totalHeight);
    }

    private void EnsureLayout(TextEngine engine, float width, string activeTab, string query)
    {
        float qw = MathF.Floor(MathF.Max(120f, width));
        string key = activeTab + "\n" + query;
        if (string.Equals(_layoutKey, key, StringComparison.Ordinal) && MathF.Abs(_layoutWidth - qw) < 1f)
        {
            return;
        }

        _layoutKey = key;
        _layoutWidth = qw;
        _cards.Clear();

        int cols = qw >= 900f ? 3 : qw >= 580f ? 2 : 1;
        float colW = (qw - CardGap * (cols - 1)) / cols;
        float innerW = MathF.Max(60f, colW - CardPad * 2f);
        var colY = new float[cols];

        foreach (var cat in GalleryCatalog.Categories)
        {
            if (activeTab != "All" && !string.Equals(cat.AtlasGroup, activeTab, StringComparison.Ordinal))
            {
                continue;
            }

            List<GalleryEntry>? matching = null;
            for (int i = 0; i < cat.Entries.Count; i++)
            {
                var entry = cat.Entries[i];
                if (Matches(entry, query))
                {
                    matching ??= new List<GalleryEntry>(cat.Entries.Count);
                    matching.Add(entry);
                }
            }
            if (matching is null || matching.Count == 0)
            {
                continue;
            }

            // Pick shortest column (balanced masonry grid — zero wasted vertical gaps)
            int bestCol = 0;
            for (int c = 1; c < cols; c++)
            {
                if (colY[c] < colY[bestCol]) bestCol = c;
            }

            float cardX = bestCol * (colW + CardGap);
            float cardY = colY[bestCol];

            var pills = new List<AtlasPill>(matching.Count);
            float px = 0f;
            float py = 0f;
            for (int i = 0; i < matching.Count; i++)
            {
                var entry = matching[i];
                var layout = GetPillLayout(engine, entry.Title);
                float pw = MathF.Min(innerW, MathF.Ceiling(layout.Width) + PillPadX * 2f);
                if (px > 0f && px + pw > innerW + 0.5f)
                {
                    px = 0f;
                    py += PillH + PillGap;
                }
                pills.Add(new AtlasPill(
                    entry.Slug,
                    entry.Title,
                    new Rect(cardX + CardPad + px, cardY + CardPad + HeaderH + HeaderGap + py, pw, PillH)));
                px += pw + PillGap;
            }

            float pillsHeight = pills.Count > 0 ? py + PillH : 0f;
            float cardH = CardPad + HeaderH + HeaderGap + pillsHeight + CardPad;

            _cards.Add(new AtlasCard(
                cat.Title,
                matching.Count.ToString(CultureInfo.InvariantCulture),
                new Rect(cardX, cardY, colW, cardH),
                pills));

            colY[bestCol] = cardY + cardH + CardGap;
        }

        float maxY = 0f;
        for (int c = 0; c < cols; c++)
        {
            if (colY[c] > maxY) maxY = colY[c];
        }
        _totalHeight = MathF.Max(120f, maxY);
    }

    private void PaintAtlas(DrawingSurfacePaintContext ctx, string activeTab, string query)
    {
        float w = ctx.ContentBox.Width;
        if (w <= 4f) return;
        EnsureLayout(ctx.TextEngine, w, activeTab, query);

        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.PeekTokens();
        float cardRadius = (float)Math.Round(tokens.RadiusPanel * (BaseCardRadius / 26.0), 2);
        float pillRadius = (float)Math.Round(tokens.RadiusControl * (BasePillRadius / 18.0), 2);

        Color cardBg = tokens.Surface;
        Color cardBorder = tokens.BorderSubtle;
        Color pillBg = new Color(tokens.SurfaceMuted.R, tokens.SurfaceMuted.G, tokens.SurfaceMuted.B, tokens.SurfaceMuted.A * 0.72f);
        Color pillBgHover = tokens.SurfaceMuted;
        Color pillBorder = tokens.BorderSubtle;
        Color pillBorderHover = tokens.BorderStrong;
        var titlePaint = new Paint(tokens.Foreground);
        var countPaint = new Paint(tokens.TextMuted);
        var pillTextPaint = new Paint(tokens.TextSecondary);
        var pillHoverTextPaint = new Paint(tokens.Foreground);

        float cullTop = float.NegativeInfinity;
        float cullBottom = float.PositiveInfinity;
        if (_scrollRef.Current is { IsAttached: true } scrollEl && _surfaceRef.Current is { IsAttached: true } surfEl)
        {
            var scrollRect = scrollEl.BoundingRect;
            var surfRect = surfEl.BoundingRect;
            if (scrollRect.IsFinite && surfRect.IsFinite && scrollRect.Height > 1f)
            {
                cullTop = (scrollRect.Top - surfRect.Top) - CullOverscanY;
                cullBottom = (scrollRect.Bottom - surfRect.Top) + CullOverscanY;
                _lastPaintedScrollY = (float)_scrollController.OffsetY;
            }
        }

        int paintedCards = 0;
        for (int i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            if (card.Bounds.Bottom < cullTop || card.Bounds.Y > cullBottom)
            {
                continue;
            }
            paintedCards++;

            var rrect = new RoundRect(card.Bounds, cardRadius);
            dc.FillRoundRect(rrect, cardBg);
            dc.StrokeRoundRect(rrect, cardBorder, s_borderStroke);

            var titleLayout = GetTitleLayout(ctx.TextEngine, card.Title);
            float titleY = card.Bounds.Y + CardPad + (HeaderH - titleLayout.Height) * 0.5f;
            titleLayout.Paint(dc, new Point(card.Bounds.X + CardPad, titleY), titlePaint);

            var countLayout = GetCountLayout(ctx.TextEngine, card.CountText);
            float countX = card.Bounds.Right - CardPad - countLayout.Width;
            float countY = card.Bounds.Y + CardPad + (HeaderH - countLayout.Height) * 0.5f;
            countLayout.Paint(dc, new Point(countX, countY), countPaint);

            var pills = card.Pills;
            for (int j = 0; j < pills.Count; j++)
            {
                var pill = pills[j];

                bool hovered = i == _hoveredCard && j == _hoveredPill;
                var prrect = new RoundRect(pill.Bounds, pillRadius);
                dc.FillRoundRect(prrect, hovered ? pillBgHover : pillBg);
                dc.StrokeRoundRect(prrect, hovered ? pillBorderHover : pillBorder, s_borderStroke);

                var pLayout = GetPillLayout(ctx.TextEngine, pill.Title);
                float textY = pill.Bounds.Y + (pill.Bounds.Height - pLayout.Height) * 0.5f;
                pLayout.Paint(dc, new Point(pill.Bounds.X + PillPadX, textY), hovered ? pillHoverTextPaint : pillTextPaint);
            }
        }
        LastPaintedCardCount = paintedCards;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryHitTest(e.Position, out int cardIdx, out int pillIdx))
        {
            ClearHover();
            return;
        }
        if (cardIdx != _hoveredCard || pillIdx != _hoveredPill)
        {
            _hoveredCard = cardIdx;
            _hoveredPill = pillIdx;
            _surfaceRef.Current?.SetStyleOverride("cursor", "pointer");
            InvalidateSurface();
        }
    }

    private void ClearHover()
    {
        if (_hoveredCard != -1 || _hoveredPill != -1)
        {
            _hoveredCard = -1;
            _hoveredPill = -1;
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            InvalidateSurface();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        if (TryHitTest(e.Position, out int cardIdx, out int pillIdx))
        {
            string slug = _cards[cardIdx].Pills[pillIdx].Slug;
            OnNavigate?.Invoke(GalleryRoute.ForComponent(slug));
        }
    }

    private bool TryHitTest(Point clientPos, out int cardIdx, out int pillIdx)
    {
        cardIdx = -1;
        pillIdx = -1;
        if (_surfaceRef.Current is not { } surfEl)
        {
            return false;
        }
        var rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = surfEl.BoundingRect;
        }
        if (!rect.IsFinite)
        {
            return false;
        }
        float lx = clientPos.X - rect.X;
        float ly = clientPos.Y - rect.Y;

        for (int i = 0; i < _cards.Count; i++)
        {
            var card = _cards[i];
            if (!card.Bounds.Contains(new Point(lx, ly)))
            {
                continue;
            }
            var pills = card.Pills;
            for (int j = 0; j < pills.Count; j++)
            {
                if (pills[j].Bounds.Contains(new Point(lx, ly)))
                {
                    cardIdx = i;
                    pillIdx = j;
                    return true;
                }
            }
            return false;
        }
        return false;
    }

    private void InvalidateSurface()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private TextLayout GetTitleLayout(TextEngine engine, string text)
    {
        if (_titleCache.TryGetValue(text, out var cached)) return cached;
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = 14f,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
            },
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(text, para, 400f);
        _titleCache[text] = layout;
        return layout;
    }

    private TextLayout GetCountLayout(TextEngine engine, string text)
    {
        if (_countCache.TryGetValue(text, out var cached)) return cached;
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_monoFonts,
                FontSize = 12f,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            },
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(text, para, 80f);
        _countCache[text] = layout;
        return layout;
    }

    private TextLayout GetPillLayout(TextEngine engine, string text)
    {
        if (_pillCache.TryGetValue(text, out var cached)) return cached;
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = 13f,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            },
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(text, para, 300f);
        _pillCache[text] = layout;
        return layout;
    }

    private static int CountForTab(string tab, string query)
    {
        int count = 0;
        foreach (var cat in GalleryCatalog.Categories)
        {
            if (tab != "All" && !string.Equals(cat.AtlasGroup, tab, StringComparison.Ordinal))
            {
                continue;
            }
            foreach (var e in cat.Entries)
            {
                if (Matches(e, query)) count++;
            }
        }
        return count;
    }

    private static bool Matches(GalleryEntry entry, string query) =>
        query.Length == 0
        || entry.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
        || entry.ClassName.Contains(query, StringComparison.OrdinalIgnoreCase)
        || entry.CategoryTitle.Contains(query, StringComparison.OrdinalIgnoreCase);

    private readonly record struct AtlasPill(string Slug, string Title, Rect Bounds);
    private sealed record AtlasCard(string Title, string CountText, Rect Bounds, List<AtlasPill> Pills);
}
