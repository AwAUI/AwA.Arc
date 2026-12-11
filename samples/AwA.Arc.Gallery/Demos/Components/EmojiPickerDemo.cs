using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Pro;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="EmojiPicker"/>:
/// live chat composer, full Unicode 16.0 interactive playground (version gating, skin tones,
/// virtualized 9×36px grid, recents, search/preview toggles), and custom catalog/localization.
/// </summary>
public static partial class EmojiPickerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("emoji-picker", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Chat composer",
                "Full Unicode 16.0 emoji picker embedded inside a live team message composer. Features 352px panel geometry, virtualized 9×36px cell grid, sticky section headers, gliding spring category indicator, 6 Fitzpatrick skin tones, LRU recents, and an isolated 40px hover preview footer.",
                toasts => new ComposerDemo { Toasts = toasts },
                """
                using AwA.Arc.Pro;

                new EmojiPicker
                {
                    InitialRecent = ["🚀", "✨", "👍", "🔥", "🎉", "✅"],
                    OnEmojiSelected = info => InsertEmoji(info.Emoji),
                };
                """,
                IsHero: true,
                AwauiCode: """
                @using AwA.Arc.Pro

                <EmojiPicker
                    InitialRecent="@recents"
                    OnEmojiSelected="info => InsertEmoji(info.Emoji)" />
                """),
            new ComponentDemoSection(
                "Interactive playground & version gating",
                "Tune MaxEmojiVersion (13.0 through 16.0), SkinTone, MaxRecent, search bar, and preview footer visibility live. Notice how version gating filters both newer emoji (e.g. 🫠 Melting face in 14.0) and newer tone forms (e.g. 🤝 Handshake tones in 14.0).",
                toasts => new PlaygroundDemo { Toasts = toasts },
                """
                new EmojiPicker
                {
                    SkinTone = EmojiSkinTone.Medium,
                    MaxEmojiVersion = 15.0,
                    MaxRecent = 24,
                    IsSearchVisible = true,
                    IsPreviewVisible = true,
                    OnSkinToneChanged = tone => _tone = tone,
                    OnEmojiSelected = info => HandlePick(info),
                };
                """,
                AwauiCode: """
                <EmojiPicker
                    SkinTone="EmojiSkinTone.Medium"
                    MaxEmojiVersion="15.0"
                    MaxRecent="24"
                    IsSearchVisible="true"
                    IsPreviewVisible="true" />
                """),
            new ComponentDemoSection(
                "Custom catalog & localized labels",
                "Supply a curated Entries list alongside custom EmojiPickerLabels to tailor the picker for reaction bars, issue trackers, or localized interfaces.",
                toasts => new CustomCatalogDemo { Toasts = toasts },
                """
                new EmojiPicker
                {
                    Entries = customReactions,
                    Labels = new EmojiPickerLabels
                    {
                        Search = "Filter reactions...",
                        PreviewHint = "Hover a reaction",
                        NoResults = "No matching reaction",
                    },
                    MaxRecent = 9,
                };
                """,
                AwauiCode: """
                <EmojiPicker Entries="@customReactions" Labels="@customLabels" MaxRecent="9" />
                """),
        ],
        [
            new("Entries", "IReadOnlyList<EmojiEntry>?", "Unicode 16.0 (1,905)", "Custom emoji dataset; defaults to the full official Unicode 16.0 + CLDR English catalog."),
            new("SkinTone", "EmojiSkinTone", "Default", "Active Fitzpatrick skin tone applied to all tone-supporting emoji including ZWJ/VS16 sequences."),
            new("OnSkinToneChanged", "Action<EmojiSkinTone>?", "null", "Raised when the user switches skin tone."),
            new("MaxEmojiVersion", "double", "15.0", "Excludes emoji and skin-tone variants newer than this Unicode version."),
            new("MaxRecent", "int", "24", "LRU recent cap; set to 0 to hide the Recently used section."),
            new("InitialRecent", "IReadOnlyList<string>?", "null", "Optional initial recently-used emoji list (base or toned glyphs)."),
            new("SearchText", "string?", "null", "Optional controlled/initial search query."),
            new("SearchPlaceholder", "string", "\"Search emoji...\"", "Placeholder text inside the search field."),
            new("IsSearchVisible", "bool", "true", "Shows or hides the search field and skin-tone selector row."),
            new("IsPreviewVisible", "bool", "true", "Shows or hides the 40px hover preview footer."),
            new("Labels", "EmojiPickerLabels", "EmojiPickerLabels.Default", "Customizable labels for search, category titles, skin tones, empty state, and preview hint."),
            new("OnSelect", "Action<string, EmojiEntry>?", "null", "Raised with the tone-adjusted glyph and descriptor when an emoji is picked."),
            new("OnEmojiSelected", "Action<EmojiSelectedInfo>?", "null", "Raised with rich selection metadata (toned emoji, base emoji, name, category, entry)."),
            new("OnRecentChanged", "Action<IReadOnlyList<string>>?", "null", "Raised when the LRU recent list updates after picking an emoji."),
        ]);

    private sealed partial class ComposerDemo : Component
    {
        private static readonly string[] SeedRecents = ["🚀", "✨", "👍", "🔥", "🎉", "✅"];

        private readonly State<string> _message = new("Ready to ship v2.4 ");
        private readonly State<bool> _open = new(true);
        private readonly State<string> _lastPicked = new("Pick any emoji to insert");
        private readonly State<EmojiSkinTone> _tone = new(EmojiSkinTone.Default);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string msg = _message.Value;
            bool open = _open.Value;
            string picked = _lastPicked.Value;
            var tone = _tone.Value;

            var toggleBtn = new UIButton(open ? "Hide picker" : "Add emoji")
            {
                Class = "h-8 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted cursor-pointer",
                OnClick = _ => _open.Value = !_open.Peek(),
            };
            toggleBtn.Attributes["type"] = "button";

            var card = new Div
            {
                Class = "flex flex-col gap-3 rounded-surface border border-border bg-surface p-4 shadow-resting",
                Children =
                [
                    BuildMsg("Jordan Reyes", "Launch checklist is green. Shipping the pricing page at 3pm unless anyone objects."),
                    BuildMsg("Chloe Nguyen", "Copy is final and all 1,905 Unicode emoji are virtualized at <1ms."),
                    new Div
                    {
                        Class = "flex items-center gap-2 border-t border-border-subtle pt-3",
                        Children =
                        [
                            new UIInput
                            {
                                Value = msg,
                                Placeholder = "Message",
                                Class = "h-9 flex-1 min-w-0 rounded-control border border-border bg-surface-muted/50 px-3 text-sm text-foreground outline-none focus-visible:border-border-strong",
                                OnInput = e => _message.Value = e.Value,
                            },
                            toggleBtn,
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between text-[11px] text-muted",
                        Children =
                        [
                            new UIText(picked),
                            new UIText("Tone: " + tone),
                        ],
                    },
                ],
            };

            var children = new NodeList { card };
            if (open)
            {
                children.Add(new Div
                {
                    Class = "flex justify-center",
                    Children =
                    [
                        new EmojiPicker
                        {
                            InitialRecent = SeedRecents,
                            SkinTone = tone,
                            OnSkinToneChanged = t => _tone.Value = t,
                            OnEmojiSelected = info =>
                            {
                                _message.Value = _message.Peek() + info.Emoji;
                                _lastPicked.Value = info.Emoji + " " + info.Name + " (" + info.Category + ")";
                                Toasts?.Show(info.Emoji + " " + info.Name, "Inserted into composer.", ToastTone.Success, 1600);
                            },
                        },
                    ],
                });
            }

            return new Div { Class = "flex w-full max-w-[460px] flex-col gap-3", Children = children };
        }

        private static Node BuildMsg(string name, string body) => new Div
        {
            Class = "flex items-start gap-2.5",
            Children =
            [
                new Avatar { Name = name, Size = ControlSize.Small },
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(name) { Class = "text-xs font-semibold text-foreground" },
                        new UIText(body) { Class = "text-xs leading-relaxed text-secondary" },
                    ],
                },
            ],
        };
    }

    private sealed partial class PlaygroundDemo : Component
    {
        private static readonly double[] Versions = [13.0, 14.0, 15.0, 16.0];
        private static readonly int[] RecentCaps = [0, 9, 24];

        private readonly State<EmojiSkinTone> _tone = new(EmojiSkinTone.Medium);
        private readonly State<double> _version = new(15.0);
        private readonly State<int> _maxRecent = new(24);
        private readonly State<bool> _showSearch = new(true);
        private readonly State<bool> _showPreview = new(true);
        private readonly State<string> _status = new("Keyboard: Arrow keys, Home/End, PageUp/PageDown, Enter to pick");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var tone = _tone.Value;
            double version = _version.Value;
            int maxRecent = _maxRecent.Value;
            bool showSearch = _showSearch.Value;
            bool showPreview = _showPreview.Value;
            string status = _status.Value;

            var versionBtns = new NodeList(Versions.Length);
            for (int i = 0; i < Versions.Length; i++)
            {
                double v = Versions[i];
                bool active = Math.Abs(version - v) < 0.01;
                versionBtns.Add(MakePill(
                    "v" + v.ToString("0.0", CultureInfo.InvariantCulture),
                    active,
                    () => _version.Value = v));
            }

            var recentBtns = new NodeList(RecentCaps.Length);
            for (int i = 0; i < RecentCaps.Length; i++)
            {
                int cap = RecentCaps[i];
                recentBtns.Add(MakePill(
                    cap == 0 ? "Off" : cap.ToString(CultureInfo.InvariantCulture),
                    maxRecent == cap,
                    () => _maxRecent.Value = cap));
            }

            var controls = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 rounded-surface border border-border bg-surface p-3 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children = [new UIText("Unicode:") { Class = "text-muted font-medium" }, new Div { Class = "flex gap-1", Children = versionBtns }],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children = [new UIText("Recents:") { Class = "text-muted font-medium" }, new Div { Class = "flex gap-1", Children = recentBtns }],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1",
                        Children =
                        [
                            MakePill(showSearch ? "Search: On" : "Search: Off", showSearch, () => _showSearch.Value = !_showSearch.Peek()),
                            MakePill(showPreview ? "Preview: On" : "Preview: Off", showPreview, () => _showPreview.Value = !_showPreview.Peek()),
                        ],
                    },
                ],
            };

            return new Div
            {
                Class = "flex w-full max-w-[460px] flex-col items-center gap-3",
                Children =
                [
                    controls,
                    new EmojiPicker
                    {
                        SkinTone = tone,
                        MaxEmojiVersion = version,
                        MaxRecent = maxRecent,
                        IsSearchVisible = showSearch,
                        IsPreviewVisible = showPreview,
                        OnSkinToneChanged = t => _tone.Value = t,
                        OnEmojiSelected = info =>
                        {
                            _status.Value = $"Picked {info.Emoji} ({info.Name}) · base {info.BaseEmoji} · {info.Category}";
                            Toasts?.Show(info.Emoji + " " + info.Name, info.Category.ToString(), ToastTone.Info, 1400);
                        },
                    },
                    new UIText(status) { Class = "text-center text-xs text-muted" },
                ],
            };
        }

        private static UIButton MakePill(string label, bool active, Action onClick)
        {
            var b = new UIButton(label)
            {
                Class = active
                    ? "h-7 rounded-pill border border-accent bg-accent-subtle px-2.5 text-[11px] font-medium text-foreground cursor-pointer"
                    : "h-7 rounded-pill border border-border bg-surface-muted/50 px-2.5 text-[11px] text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => onClick(),
            };
            b.Attributes["type"] = "button";
            return b;
        }
    }

    private sealed partial class CustomCatalogDemo : Component
    {
        private static readonly EmojiEntry[] CuratedEntries =
        [
            new("👍", "Approve", EmojiCategory.Gestures, "lgtm ship yes ok", SupportsSkinTone: true),
            new("👀", "Reviewing", EmojiCategory.Gestures, "look check eyes"),
            new("🙌", "Celebrate", EmojiCategory.Gestures, "hooray thanks team", SupportsSkinTone: true),
            new("🙏", "Please", EmojiCategory.Gestures, "thanks help", SupportsSkinTone: true),
            new("🚀", "Ship it", EmojiCategory.Objects, "deploy launch release"),
            new("🐛", "Bug report", EmojiCategory.Nature, "issue defect fix"),
            new("🔥", "Hotfix", EmojiCategory.Objects, "urgent lit fire"),
            new("✨", "Polish", EmojiCategory.Objects, "feature sparkles shine"),
            new("🧪", "Needs tests", EmojiCategory.Objects, "test qa verify"),
            new("📌", "Pinned", EmojiCategory.Objects, "important bookmark"),
            new("✅", "Verified", EmojiCategory.Symbols, "done pass green"),
            new("⚠️", "Caution", EmojiCategory.Symbols, "warning breaking"),
        ];

        private static readonly EmojiPickerLabels CustomLabels = new()
        {
            Search = "Filter team reactions...",
            SearchResults = "Matching reactions",
            NoResults = "No matching reaction",
            PreviewHint = "Hover a reaction to inspect",
        };

        private readonly State<string> _picked = new("Click a reaction above");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-2.5",
                Children =
                [
                    new EmojiPicker
                    {
                        Entries = CuratedEntries,
                        Labels = CustomLabels,
                        MaxRecent = 6,
                        OnSelect = (glyph, entry) =>
                        {
                            _picked.Value = glyph + " " + entry.Name + " — " + entry.Keywords;
                            Toasts?.Show(glyph + " " + entry.Name, "Reaction selected", ToastTone.Success, 1300);
                        },
                    },
                    new UIText(_picked.Value) { Class = "text-xs text-muted" },
                ],
            };
        }
    }
}
