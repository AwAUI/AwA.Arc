using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Category of an emoji entry in <see cref="EmojiPicker"/>.</summary>
public enum EmojiCategory
{
    Recent,
    Smileys,
    Gestures,
    Objects,
    Symbols,
}

/// <summary>Single emoji descriptor with searchable keywords and optional skin-tone support.</summary>
public sealed record EmojiEntry(
    string Glyph,
    string Name,
    EmojiCategory Category,
    string Keywords = "",
    bool SupportsSkinTone = false);

/// <summary>
/// Arc Pro emoji picker matching official Arc geometry (352px panel, 9x36px cell grid, search bar,
/// 6 skin-tone modifiers, category tab strip with active highlight, recent picks, and 40px hover preview footer).
/// </summary>
public sealed partial class EmojiPicker : Component
{
    private static readonly string[] SkinToneModifiers = ["", "\U0001F3FB", "\U0001F3FC", "\U0001F3FD", "\U0001F3FE", "\U0001F3FF"];
    private static readonly string[] SkinToneLabels = ["Default", "Light", "Medium-Light", "Medium", "Medium-Dark", "Dark"];

    private static readonly EmojiEntry[] DefaultCatalog =
    [
        // Smileys
        new("😀", "Grinning face", EmojiCategory.Smileys, "happy smile joy"),
        new("😄", "Grinning face with smiling eyes", EmojiCategory.Smileys, "happy laugh"),
        new("😁", "Beaming face", EmojiCategory.Smileys, "grin happy"),
        new("😊", "Smiling face", EmojiCategory.Smileys, "blush warm"),
        new("🙂", "Slightly smiling", EmojiCategory.Smileys, "ok nice"),
        new("😉", "Winking face", EmojiCategory.Smileys, "wink playful"),
        new("😍", "Heart eyes", EmojiCategory.Smileys, "love crush"),
        new("🤩", "Star-struck", EmojiCategory.Smileys, "wow excited star"),
        new("🥳", "Partying face", EmojiCategory.Smileys, "celebrate party birthday"),
        new("😎", "Smiling with sunglasses", EmojiCategory.Smileys, "cool chill"),
        new("🤔", "Thinking face", EmojiCategory.Smileys, "hmm wonder think"),
        new("😮", "Open mouth", EmojiCategory.Smileys, "surprised wow"),
        new("🥹", "Holding back tears", EmojiCategory.Smileys, "touched emotional"),
        new("😂", "Tears of joy", EmojiCategory.Smileys, "laugh lol funny"),
        new("🤯", "Exploding head", EmojiCategory.Smileys, "mind blown"),
        new("😴", "Sleeping face", EmojiCategory.Smileys, "tired sleep"),
        new("🫠", "Melting face", EmojiCategory.Smileys, "melt awkward"),
        new("🫡", "Saluting face", EmojiCategory.Smileys, "respect yes sir"),

        // Gestures (skin-tone aware)
        new("👋", "Waving hand", EmojiCategory.Gestures, "hello hi bye", SupportsSkinTone: true),
        new("👍", "Thumbs up", EmojiCategory.Gestures, "approve yes ok like", SupportsSkinTone: true),
        new("👎", "Thumbs down", EmojiCategory.Gestures, "no dislike", SupportsSkinTone: true),
        new("👏", "Clapping hands", EmojiCategory.Gestures, "applause bravo", SupportsSkinTone: true),
        new("🙌", "Raising hands", EmojiCategory.Gestures, "hooray celebrate", SupportsSkinTone: true),
        new("🤝", "Handshake", EmojiCategory.Gestures, "deal agree"),
        new("🙏", "Folded hands", EmojiCategory.Gestures, "thanks please", SupportsSkinTone: true),
        new("✌️", "Victory hand", EmojiCategory.Gestures, "peace two", SupportsSkinTone: true),
        new("🤞", "Crossed fingers", EmojiCategory.Gestures, "luck hope", SupportsSkinTone: true),
        new("👌", "OK hand", EmojiCategory.Gestures, "perfect fine", SupportsSkinTone: true),
        new("✍️", "Writing hand", EmojiCategory.Gestures, "write edit note", SupportsSkinTone: true),
        new("💪", "Flexed biceps", EmojiCategory.Gestures, "strong power", SupportsSkinTone: true),
        new("👀", "Eyes", EmojiCategory.Gestures, "look review watching"),
        new("🫶", "Heart hands", EmojiCategory.Gestures, "love care", SupportsSkinTone: true),
        new("👉", "Pointing right", EmojiCategory.Gestures, "next arrow", SupportsSkinTone: true),
        new("☝️", "Index pointing up", EmojiCategory.Gestures, "idea note", SupportsSkinTone: true),
        new("🤙", "Call me hand", EmojiCategory.Gestures, "shaka hang loose", SupportsSkinTone: true),
        new("✊", "Raised fist", EmojiCategory.Gestures, "solidarity power", SupportsSkinTone: true),

        // Objects
        new("🚀", "Rocket", EmojiCategory.Objects, "launch ship deploy fast"),
        new("✨", "Sparkles", EmojiCategory.Objects, "magic ai shine new"),
        new("🔥", "Fire", EmojiCategory.Objects, "hot lit trending"),
        new("⚡", "High voltage", EmojiCategory.Objects, "fast zap lightning"),
        new("💡", "Light bulb", EmojiCategory.Objects, "idea tip insight"),
        new("🎯", "Bullseye", EmojiCategory.Objects, "target goal focus"),
        new("🎉", "Party popper", EmojiCategory.Objects, "celebrate confetti launch"),
        new("📦", "Package", EmojiCategory.Objects, "release build box"),
        new("🧩", "Puzzle piece", EmojiCategory.Objects, "plugin component modular"),
        new("🎨", "Artist palette", EmojiCategory.Objects, "design theme color"),
        new("🛠️", "Hammer and wrench", EmojiCategory.Objects, "build tool fix"),
        new("📌", "Pushpin", EmojiCategory.Objects, "pin bookmark"),
        new("🔖", "Bookmark", EmojiCategory.Objects, "save tag"),
        new("📝", "Memo", EmojiCategory.Objects, "doc note write"),
        new("📊", "Bar chart", EmojiCategory.Objects, "analytics metrics data"),
        new("🔒", "Locked", EmojiCategory.Objects, "security private"),
        new("🔑", "Key", EmojiCategory.Objects, "access auth token"),
        new("☕", "Hot beverage", EmojiCategory.Objects, "coffee break"),

        // Symbols
        new("✅", "Check mark button", EmojiCategory.Symbols, "done pass success"),
        new("❌", "Cross mark", EmojiCategory.Symbols, "error fail cancel"),
        new("⚠️", "Warning", EmojiCategory.Symbols, "alert caution"),
        new("ℹ️", "Information", EmojiCategory.Symbols, "info help"),
        new("❤️", "Red heart", EmojiCategory.Symbols, "love favorite"),
        new("💜", "Purple heart", EmojiCategory.Symbols, "love violet"),
        new("💙", "Blue heart", EmojiCategory.Symbols, "love blue"),
        new("💚", "Green heart", EmojiCategory.Symbols, "love green"),
        new("⭐", "Star", EmojiCategory.Symbols, "favorite rate"),
        new("💫", "Dizzy", EmojiCategory.Symbols, "sparkle motion"),
        new("🔔", "Bell", EmojiCategory.Symbols, "notify alert"),
        new("💬", "Speech balloon", EmojiCategory.Symbols, "comment chat"),
        new("🔗", "Link", EmojiCategory.Symbols, "url share"),
        new("🏷️", "Label", EmojiCategory.Symbols, "tag price"),
        new("⏱️", "Stopwatch", EmojiCategory.Symbols, "time fast"),
        new("🧭", "Compass", EmojiCategory.Symbols, "explore navigate"),
        new("🌐", "Globe", EmojiCategory.Symbols, "web world global"),
        new("🎵", "Musical note", EmojiCategory.Symbols, "audio sound"),
    ];

    private static readonly (EmojiCategory Cat, SvgDocument Icon, string Label)[] s_categories =
    [
        (EmojiCategory.Recent, ArcIcons.Clock, "Recent"),
        (EmojiCategory.Smileys, ArcIcons.Sparkles, "Smileys"),
        (EmojiCategory.Gestures, ArcIcons.Heart, "Gestures"),
        (EmojiCategory.Objects, ArcIcons.Package, "Objects"),
        (EmojiCategory.Symbols, ArcIcons.Star, "Symbols"),
    ];

    private readonly State<string> _query = new("");
    private readonly State<EmojiCategory> _activeCategory = new(EmojiCategory.Smileys);
    private readonly State<int> _skinTone = new(0);
    private readonly State<bool> _tonesOpen = new(false);
    private readonly State<EmojiEntry?> _hovered = new((EmojiEntry?)null);
    private readonly State<List<string>> _recents = new(() => ["🚀", "✨", "👍", "🔥", "🎉", "✅"]);

    private static readonly Lazy<Dictionary<string, EmojiEntry>> s_defaultGlyphMap = new(() =>
    {
        var map = new Dictionary<string, EmojiEntry>(DefaultCatalog.Length, StringComparer.Ordinal);
        for (int j = 0; j < DefaultCatalog.Length; j++) map.TryAdd(DefaultCatalog[j].Glyph, DefaultCatalog[j]);
        return map;
    });

    // Memoized catalog index & filtered list (cleared in OnUnmount)
    private IReadOnlyList<EmojiEntry>? _indexedCatalog;
    private Dictionary<string, EmojiEntry>? _glyphMap;
    private IReadOnlyList<EmojiEntry>? _cachedCatalog;
    private string? _cachedQuery;
    private EmojiCategory _cachedCategory;
    private List<string>? _cachedRecents;
    private List<EmojiEntry>? _cachedVisible;

    public IReadOnlyList<EmojiEntry>? Entries { get; set; }
    public string SearchPlaceholder { get; set; } = "Search emoji...";
    public Action<string, EmojiEntry>? OnSelect { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _indexedCatalog = null;
        _glyphMap = null;
        _cachedCatalog = null;
        _cachedQuery = null;
        _cachedRecents = null;
        _cachedVisible = null;
    }

    protected override Node Build()
    {
        var catalog = Entries is { Count: > 0 } ? Entries : DefaultCatalog;
        string query = _query.Value.Trim();
        var activeCategory = _activeCategory.Value;
        int tone = Math.Clamp(_skinTone.Value, 0, SkinToneModifiers.Length - 1);
        bool tonesOpen = _tonesOpen.Value;
        var recents = _recents.Value;

        // Memoized filter (also O(1) lookup for Recent via cached glyph map)
        List<EmojiEntry> visible;
        if (_cachedVisible is not null
            && ReferenceEquals(_cachedCatalog, catalog)
            && string.Equals(_cachedQuery, query, StringComparison.Ordinal)
            && _cachedCategory == activeCategory
            && (activeCategory != EmojiCategory.Recent || ReferenceEquals(_cachedRecents, recents)))
        {
            visible = _cachedVisible;
        }
        else
        {
            visible = new List<EmojiEntry>();
            if (query.Length > 0)
            {
                for (int i = 0; i < catalog.Count; i++)
                {
                    var entry = catalog[i];
                    if (entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        entry.Keywords.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        entry.Glyph.Contains(query, StringComparison.Ordinal))
                    {
                        visible.Add(entry);
                    }
                }
            }
            else if (activeCategory == EmojiCategory.Recent)
            {
                Dictionary<string, EmojiEntry> lookupMap;
                if (ReferenceEquals(catalog, DefaultCatalog))
                {
                    lookupMap = s_defaultGlyphMap.Value;
                }
                else
                {
                    if (!ReferenceEquals(_indexedCatalog, catalog) || _glyphMap is null)
                    {
                        _indexedCatalog = catalog;
                        var map = new Dictionary<string, EmojiEntry>(catalog.Count, StringComparer.Ordinal);
                        for (int j = 0; j < catalog.Count; j++) map.TryAdd(catalog[j].Glyph, catalog[j]);
                        _glyphMap = map;
                    }
                    lookupMap = _glyphMap;
                }
                for (int i = 0; i < recents.Count; i++)
                {
                    string g = recents[i];
                    visible.Add(lookupMap.TryGetValue(g, out var found)
                        ? found
                        : new EmojiEntry(g, "Recent emoji", EmojiCategory.Recent));
                }
            }
            else
            {
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog[i].Category == activeCategory)
                    {
                        visible.Add(catalog[i]);
                    }
                }
            }
            _cachedCatalog = catalog;
            _cachedQuery = query;
            _cachedCategory = activeCategory;
            _cachedRecents = recents;
            _cachedVisible = visible;
        }

        // 1. Search + skin tone row
        var searchInput = new UIInput
        {
            Value = _query.Value,
            Placeholder = SearchPlaceholder,
            Class = "h-8 w-full min-w-0 overflow-hidden bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none",
            OnInput = e => _query.Value = e.Value,
        };
        searchInput.Attributes["aria-label"] = "Search emoji";

        var searchWrap = new Div
        {
            Class = "flex flex-1 min-w-0 items-center gap-2 rounded-control border border-border bg-surface-muted/70 px-2.5 focus-within:border-border-strong focus-within:bg-surface transition-colors",
            Children =
            [
                ArcProParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0 pointer-events-none"),
                searchInput,
            ],
        };
        if (query.Length > 0)
        {
            var clearBtn = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded-pill border-0 bg-transparent p-0 text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => _query.Value = "",
                Children = [ArcProParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["aria-label"] = "Clear search";
            searchWrap.Children.Add(clearBtn);
        }

        string toneHand = ApplyTone("👋", tone, true);
        var toneTrigger = new UIButton
        {
            Class = ArcProParts.Cn(
                "inline-flex size-8 shrink-0 items-center justify-center overflow-hidden rounded-control border border-border bg-surface p-0 text-[15px] leading-none arc-press-96 hover:bg-surface-muted cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                tonesOpen ? "bg-surface-muted border-border-strong" : null),
            OnClick = _ => _tonesOpen.Value = !_tonesOpen.Peek(),
            Children = [new UIText(toneHand)],
        };
        toneTrigger.Attributes["type"] = "button";
        toneTrigger.Attributes["aria-label"] = "Skin tone: " + SkinToneLabels[tone];
        toneTrigger.Attributes["data-slot"] = "arc-emoji-tone-trigger";

        var topRow = new Div
        {
            Class = "flex items-center gap-1.5",
            Children = [searchWrap, toneTrigger],
        };

        var panelChildren = new NodeList { topRow };

        // Optional skin tone bar (smooth reveal)
        if (tonesOpen)
        {
            var toneButtons = new NodeList(SkinToneModifiers.Length);
            for (int i = 0; i < SkinToneModifiers.Length; i++)
            {
                int idx = i;
                bool active = idx == tone;
                var tb = new UIButton
                {
                    Key = idx,
                    Class = ArcProParts.Cn(
                        "inline-flex size-8 items-center justify-center rounded-control border-0 bg-transparent p-0 text-[18px] leading-none arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active ? "bg-accent-subtle ring-1 ring-accent" : "hover:bg-surface-muted"),
                    OnClick = _ =>
                    {
                        _skinTone.Value = idx;
                        _tonesOpen.Value = false;
                    },
                    Children = [new UIText(ApplyTone("👋", idx, true))],
                };
                tb.Attributes["type"] = "button";
                tb.Attributes["aria-label"] = SkinToneLabels[idx] + " skin tone";
                tb.Attributes["data-slot"] = "arc-emoji-tone";
                toneButtons.Add(tb);
            }

            panelChildren.Add(new Div
            {
                Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface-muted/60 px-2 py-1 animate-arc-menu-item-in",
                Children = toneButtons,
            });
        }

        // 2. Category strip (5 tabs with morph-spring gliding active indicator)
        int activeCatIdx = 0;
        for (int i = 0; i < s_categories.Length; i++)
        {
            if (s_categories[i].Cat == activeCategory) { activeCatIdx = i; break; }
        }

        var tabNodes = new NodeList(s_categories.Length + 1);
        if (query.Length == 0)
        {
            var indicator = new Span
            {
                Key = "__arc-emoji-tab-pill",
                Class = "arc-emoji-tab-pill pointer-events-none absolute top-0 left-0 h-8 rounded-control bg-surface-muted",
                Style = FormattableString.Invariant($"width: {100.0 / s_categories.Length:0.##}%; transform: translateX({activeCatIdx * 100}%);"),
            };
            indicator.Attributes["aria-hidden"] = "true";
            tabNodes.Add(indicator);
        }

        for (int i = 0; i < s_categories.Length; i++)
        {
            var (cat, icon, label) = s_categories[i];
            bool selected = query.Length == 0 && activeCategory == cat;
            var tabBtn = new UIButton
            {
                Key = cat.ToString(),
                Class = ArcProParts.Cn(
                    "relative z-10 inline-flex h-8 flex-1 items-center justify-center rounded-control border-0 bg-transparent p-0 arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "text-foreground"
                        : "text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _query.Value = "";
                    _activeCategory.Value = cat;
                },
                Children = [ArcProParts.Glyph(icon, "size-4 pointer-events-none")],
            };
            tabBtn.Attributes["type"] = "button";
            tabBtn.Attributes["aria-label"] = label;
            tabBtn.Attributes["aria-pressed"] = selected ? "true" : "false";
            tabBtn.Attributes["data-slot"] = "arc-emoji-tab";
            tabNodes.Add(tabBtn);
        }

        panelChildren.Add(new Div
        {
            Class = "relative flex items-center border-b border-border-subtle pb-1.5",
            Children = tabNodes,
        });

        // 3. Section header + 9-column 36px emoji grid (288px max height)
        string sectionTitle = query.Length > 0
            ? string.Format(CultureInfo.InvariantCulture, "Results ({0})", visible.Count)
            : activeCategory.ToString();

        var gridContent = new NodeList();
        gridContent.Add(new UIText(sectionTitle)
        {
            Class = "px-1 py-1 text-[11px] font-medium uppercase tracking-wider text-muted",
        });

        if (visible.Count == 0)
        {
            gridContent.Add(new Div
            {
                Class = "flex h-40 items-center justify-center text-xs text-muted",
                Children = [new UIText("No matching emoji found.")],
            });
        }
        else
        {
            var cellNodes = new NodeList(visible.Count);
            for (int i = 0; i < visible.Count; i++)
            {
                var entry = visible[i];
                string rendered = ApplyTone(entry.Glyph, tone, entry.SupportsSkinTone);
                var cell = new UIButton
                {
                    Key = entry.Glyph + "-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "inline-flex size-9 items-center justify-center rounded-[10px] border-0 bg-transparent p-0 text-[22px] leading-none arc-press-95 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnPointerEnter = _ => _hovered.Value = entry,
                    OnFocusIn = _ => _hovered.Value = entry,
                    OnClick = _ => SelectEmoji(rendered, entry),
                    Children = [new UIText(rendered)],
                };
                cell.Attributes["type"] = "button";
                cell.Attributes["aria-label"] = entry.Name;
                cell.Attributes["data-slot"] = "arc-emoji-cell";
                cellNodes.Add(cell);
            }

            gridContent.Add(new Div
            {
                Class = "grid grid-cols-9 gap-0.5",
                Children = cellNodes,
            });
        }

        panelChildren.Add(new Div
        {
            Class = "h-[244px] overflow-y-auto pr-0.5",
            Children = gridContent,
        });

        // 4. 40px hover preview footer (isolated component so cell hover never rebuilds the 72-cell grid!)
        EmojiEntry fallbackEntry = visible.Count > 0 ? visible[0] : DefaultCatalog[0];
        panelChildren.Add(new EmojiPreviewFooter
        {
            HoveredState = _hovered,
            FallbackEntry = fallbackEntry,
            SkinTone = tone,
        });

        return ArcProParts.Style(
            new Div { Children = panelChildren },
            "arc-emoji-picker",
            "flex w-[352px] flex-col gap-1.5 rounded-surface border border-border bg-surface-raised p-2 shadow-floating text-foreground",
            Class,
            Rest);
    }

    private void SelectEmoji(string glyph, EmojiEntry entry)
    {
        var current = _recents.Peek();
        var next = new List<string>(Math.Min(18, current.Count + 1)) { entry.Glyph };
        for (int i = 0; i < current.Count && next.Count < 18; i++)
        {
            if (!string.Equals(current[i], entry.Glyph, StringComparison.Ordinal))
            {
                next.Add(current[i]);
            }
        }
        _recents.Value = next;
        OnSelect?.Invoke(glyph, entry);
    }

    internal static string ApplyTone(string glyph, int toneIndex, bool supportsSkinTone)
    {
        if (!supportsSkinTone || toneIndex <= 0 || toneIndex >= SkinToneModifiers.Length)
        {
            return glyph;
        }
        return glyph.Replace("\uFE0F", "", StringComparison.Ordinal) + SkinToneModifiers[toneIndex];
    }

    private sealed partial class EmojiPreviewFooter : Component
    {
        public State<EmojiEntry?>? HoveredState { get; set; }
        public EmojiEntry? FallbackEntry { get; set; }
        public int SkinTone { get; set; }

        protected override Node Build()
        {
            var previewEntry = HoveredState?.Value ?? FallbackEntry ?? DefaultCatalog[0];
            string previewGlyph = ApplyTone(previewEntry.Glyph, SkinTone, previewEntry.SupportsSkinTone);
            var footer = new Div
            {
                Class = "flex h-10 items-center gap-2.5 border-t border-border-subtle pt-1.5 px-1",
                Children =
                [
                    new Span(previewGlyph) { Key = previewGlyph, Class = "arc-emoji-preview-glyph text-[22px] leading-none shrink-0" },
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new UIText(previewEntry.Name) { Class = "truncate text-xs font-medium text-foreground" },
                            new UIText(previewEntry.Keywords.Length > 0 ? previewEntry.Keywords : previewEntry.Category.ToString())
                            {
                                Class = "truncate text-[11px] text-muted",
                            },
                        ],
                    },
                ],
            };
            footer.Attributes["data-slot"] = "arc-emoji-preview";
            return footer;
        }
    }
}
