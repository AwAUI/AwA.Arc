using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterTrack2(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterTrack2TablesAndEditors(map);
        RegisterTrack2ProgressAndSliders(map);
        RegisterTrack2LayoutAndContent(map);
        RegisterTrack2CardsExpandGesturesMedia(map);
        RegisterTrack2MenusMessagesNavigationOverlays(map);
        RegisterTrack2TextEffectsAndIllustrations(map);
    }

    private static void RegisterTrack2TablesAndEditors(Dictionary<string, ComponentPageSpec> map)
    {
        map["tree-table"] = new(
            [
                new("Hierarchical rows & sorting", "Expandable multi-column tree table with sorting and row selection.",
                    _ => new TreeTable
                    {
                        Selectable = true,
                        DefaultExpandedIds = ["platform"],
                        Columns =
                        [
                            new("name", "Module", Sortable: true),
                            new("owner", "Owner", Sortable: true),
                            new("size", "LOC", AlignRight: true, Sortable: true, Width: "90px"),
                        ],
                        Rows =
                        [
                            new("platform", new Dictionary<string, string> { ["name"] = "Platform Core", ["owner"] = "Systems", ["size"] = "14200" },
                                Icon: ArcIcons.Folder, Badge: "3",
                                Children:
                                [
                                    new("layout", new Dictionary<string, string> { ["name"] = "Layout Engine", ["owner"] = "Ada", ["size"] = "6400" }, Icon: ArcIcons.FileCode),
                                    new("render", new Dictionary<string, string> { ["name"] = "Software Renderer", ["owner"] = "Grace", ["size"] = "7800" }, Icon: ArcIcons.FileCode),
                                ]),
                            new("design", new Dictionary<string, string> { ["name"] = "Arc Components", ["owner"] = "Design", ["size"] = "9800" }, Icon: ArcIcons.Layers),
                        ],
                    },
                    "new TreeTable { Selectable = true, Columns = [...], Rows = [...] };",
                    IsHero: true),
            ],
            [
                new("Columns", "IReadOnlyList<TreeTableColumn>", "[]", "Column definitions with optional sorting and alignment."),
                new("Rows", "IReadOnlyList<TreeTableRow>", "[]", "Hierarchical root rows."),
                new("Selectable", "bool", "false", "Shows row selection checkboxes."),
            ]);

        map["reorderable-list"] = new(
            [
                new("Drag & keyboard reorder", "Reorder items via drag handle, Alt+Arrow keys, or move buttons.",
                    _ => new ReorderableList
                    {
                        Items =
                        [
                            new("1", "Token pipeline", "Compile OKLCH ramps", Badge: "P0", Icon: ArcIcons.Palette),
                            new("2", "Spring presets", "Smooth, Snappy, Morph", Badge: "P1", Icon: ArcIcons.Activity),
                            new("3", "Accessibility audit", "Focus rings and ARIA roles", Badge: "P2", Icon: ArcIcons.ShieldCheck),
                        ],
                    },
                    "new ReorderableList { Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<ReorderableListItem>", "[]", "Ordered items rendered in the list."),
                new("OnReorder", "Action<int, int>?", "null", "Called with (fromIndex, toIndex) after reordering."),
            ]);

        map["filter-toolbar"] = new(
            [
                new("Chips, Add filter & search", "Active filter chips paired with a two-step FilterMenu and search field.",
                    _ => new FilterToolbar
                    {
                        DefaultActiveFilters = [new("status", "Status", "Open")],
                        Fields =
                        [
                            new("status", "Status", [new("open", "Open", "14"), new("closed", "Closed", "32")], ArcIcons.CircleDot),
                            new("priority", "Priority", [new("p0", "Urgent", "3"), new("p1", "High", "9")], ArcIcons.Flag),
                        ],
                    },
                    "new FilterToolbar { Fields = [...], DefaultActiveFilters = [...] };",
                    IsHero: true),
            ],
            [
                new("Fields", "IReadOnlyList<FilterField>", "[]", "Filterable fields available in the Add filter menu."),
                new("ActiveFilters", "IReadOnlyList<FilterChip>?", "null", "Controlled active filter chips."),
                new("ShowSearch", "bool", "true", "Displays the inline search box."),
            ]);

        map["text-filter-box"] = new(
            [
                new("Operator cycling text filter", "Click the operator pill to cycle Contains, Equals, Starts, Ends, and Excludes.",
                    _ => new TextFilterBox
                    {
                        Label = "Service name",
                        DefaultValue = "gateway",
                        Placeholder = "Filter services...",
                    },
                    "new TextFilterBox { Label = \"Service name\", DefaultValue = \"gateway\" };",
                    IsHero: true),
            ],
            [
                new("Value", "string?", "null", "Controlled filter text."),
                new("Operator", "TextFilterOperator?", "null", "Controlled string comparison operator."),
            ]);

        map["number-filter-box"] = new(
            [
                new("Numeric comparison & Between range", "Cycle operators including Between (a..b) with dual inputs.",
                    _ => new NumberFilterBox
                    {
                        Label = "Latency threshold",
                        DefaultOperator = NumberFilterOperator.Between,
                        Value = 20,
                        UpperValue = 150,
                        Unit = "ms",
                    },
                    "new NumberFilterBox { Label = \"Latency\", DefaultOperator = NumberFilterOperator.Between, Unit = \"ms\" };",
                    IsHero: true),
            ],
            [
                new("Value", "double?", "null", "Primary bound value."),
                new("UpperValue", "double?", "null", "Upper bound when Operator is Between."),
                new("Operator", "NumberFilterOperator?", "null", "Numeric comparison operator."),
            ]);

        map["property-grid"] = new(
            [
                new("Categorized inspector", "Searchable property inspector with typed inline editors and description bar.",
                    _ => new PropertyGrid
                    {
                        Title = "Component Inspector",
                        Items =
                        [
                            new("title", "Title", PropertyGridKind.Text, "Arc Studio", "General", "Window caption displayed in the header.", DefaultValue: "Arc Studio"),
                            new("visible", "Visible", PropertyGridKind.Boolean, true, "General", "Controls whether the element is mounted.", DefaultValue: true),
                            new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout", "Horizontal alignment within parent.", DefaultValue: "Start", Choices: ["Start", "Center", "End"]),
                            new("radius", "Corner radius", PropertyGridKind.Number, 12.0, "Appearance", "Outer surface border radius.", DefaultValue: 12.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
                            new("accent", "Accent tint", PropertyGridKind.Color, "#3B82F6", "Appearance", "Primary OKLCH accent hex preview.", DefaultValue: "#3B82F6"),
                        ],
                    },
                    "new PropertyGrid { Title = \"Inspector\", Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<PropertyGridItem>", "[]", "AOT-safe property descriptors."),
                new("PropertyChanged", "Action<string, object?>?", "null", "Invoked when any property value changes."),
            ]);
    }

    private static void RegisterTrack2ProgressAndSliders(Dictionary<string, ComponentPageSpec> map)
    {
        map["progress-ring"] = new(
            [
                new("Determinate & indeterminate rings", "Spring-smoothed circular progress rings across semantic tones.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new ProgressRing { Value = 72, Label = "Build", Tone = ProgressRingTone.Accent },
                            new ProgressRing { Value = 100, Label = "Tests", Tone = ProgressRingTone.Success },
                            new ProgressRing { Value = 38, Label = "Quota", Tone = ProgressRingTone.Warning },
                            new ProgressRing { Indeterminate = true, Label = "Syncing" },
                        ],
                    },
                    "new ProgressRing { Value = 72, Label = \"Build\" };",
                    IsHero: true),
            ],
            [
                new("Value", "double", "0", "Current progress value."),
                new("Indeterminate", "bool", "false", "Shows rotating spinner arc."),
                new("Tone", "ProgressRingTone", "Accent", "Semantic ring stroke color."),
            ]);

        map["onboarding-checklist"] = new(
            [
                new("Interactive setup progress", "Expandable steps with live ProgressRing summary and inline actions.",
                    _ => new OnboardingChecklist
                    {
                        Title = "Workspace setup",
                        Dismissible = true,
                        Steps =
                        [
                            new("theme", "Choose theme & accent", "Configure light/dark appearance and OKLCH accent ramp.", Completed: true),
                            new("invite", "Invite collaborators", "Add teammates to review components together.", ActionLabel: "Send invites", EstimatedTime: "1 min"),
                            new("deploy", "Publish design tokens", "Export tokens to your application package.", ActionLabel: "Publish", EstimatedTime: "2 min"),
                        ],
                    },
                    "new OnboardingChecklist { Title = \"Workspace setup\", Steps = [...] };",
                    IsHero: true),
            ],
            [
                new("Steps", "IReadOnlyList<OnboardingStep>", "[]", "Ordered onboarding steps."),
                new("StepToggled", "Action<string, bool>?", "null", "Called when a step completion toggles."),
            ]);

        map["lens-range"] = new(
            [
                new("Dock-magnified tick range", "Dual-thumb scale with dock-style tick magnification, fusing bubbles, and presets.",
                    _ => new LensRange
                    {
                        Label = "Price window",
                        Min = 0,
                        Max = 500,
                        Step = 10,
                        DefaultStart = 80,
                        DefaultEnd = 320,
                        ValueFormatter = v => "$" + v.ToString("0"),
                        Presets =
                        [
                            new("Budget", 0, 120),
                            new("Standard", 100, 300),
                            new("Pro", 250, 500),
                        ],
                    },
                    "new LensRange { Label = \"Price window\", Min = 0, Max = 500, Presets = [...] };",
                    IsHero: true),
            ],
            [
                new("RangeStart / RangeEnd", "double?", "25 / 75", "Controlled lower and upper range values."),
                new("Presets", "IReadOnlyList<LensRangePreset>?", "null", "Optional preset range chips."),
            ]);

        map["range-histogram-slider"] = new(
            [
                new("Distribution-backed range filter", "Binned histogram above dual range thumbs highlighting selected observations.",
                    _ => new RangeHistogramSlider
                    {
                        Label = "Response time (ms)",
                        Data = [12, 18, 24, 29, 34, 38, 41, 45, 48, 52, 55, 59, 63, 67, 74, 82, 95, 110, 128, 145],
                        DefaultLowerValue = 30,
                        DefaultUpperValue = 90,
                        Bins = 16,
                        ValueFormatter = v => v.ToString("0") + " ms",
                    },
                    "new RangeHistogramSlider { Label = \"Response time\", Data = [...] };",
                    IsHero: true),
            ],
            [
                new("Data", "IReadOnlyList<double>", "[]", "Numeric observations binned into histogram bars."),
                new("Bins", "int", "24", "Number of histogram buckets."),
            ]);

        map["ruler-slider"] = new(
            [
                new("Precision ruler tape", "Drag horizontally to scrub minor/major ticks beneath the fixed accent needle.",
                    _ => new RulerSlider
                    {
                        Label = "Camera angle",
                        Min = -90,
                        Max = 90,
                        Step = 1,
                        MajorEvery = 10,
                        DefaultValue = 15,
                        Unit = "°",
                    },
                    "new RulerSlider { Label = \"Camera angle\", Min = -90, Max = 90, Unit = \"°\" };",
                    IsHero: true),
            ],
            [
                new("Value", "double?", "null", "Controlled numeric value."),
                new("MajorEvery", "int", "10", "Minor steps per major tick."),
                new("TickSpacing", "float", "10", "Logical pixels between adjacent ticks."),
            ]);
    }

    private static void RegisterTrack2LayoutAndContent(Dictionary<string, ComponentPageSpec> map)
    {
        map["back-to-top"] = new(
            [
                new("Floating return-to-top trigger", "Appears once scroll offset exceeds threshold.",
                    _ => new Div
                    {
                        Class = "relative h-28 w-full rounded-panel border border-border bg-surface-muted/40 p-4",
                        Children =
                        [
                            new UIText("Scrollable content region (threshold exceeded)") { Class = "text-xs text-secondary" },
                            new BackToTop { ScrollOffset = 320, Threshold = 200, Label = "Top" },
                        ],
                    },
                    "new BackToTop { ScrollOffset = 320, Threshold = 200, Label = \"Top\" };",
                    IsHero: true),
            ],
            [
                new("ScrollOffset", "double", "0", "Current vertical scroll position."),
                new("Threshold", "double", "200", "Offset above which the button appears."),
                new("Placement", "BackToTopPlacement", "BottomRight", "Corner anchor placement."),
            ]);

        map["cyclic-panel"] = new(
            [
                new("Seamless wrap-around slots", "Cycles infinitely across items without reaching an end.",
                    _ => new CyclicPanel
                    {
                        VisibleItemCount = 3,
                        Items =
                        [
                            MakeDemoTile("Alpha", "Slot 1"),
                            MakeDemoTile("Beta", "Slot 2"),
                            MakeDemoTile("Gamma", "Slot 3"),
                            MakeDemoTile("Delta", "Slot 4"),
                            MakeDemoTile("Epsilon", "Slot 5"),
                        ],
                    },
                    "new CyclicPanel { VisibleItemCount = 3, Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<Node>", "[]", "Nodes cycled seamlessly."),
                new("VisibleItemCount", "int", "3", "Number of visible slots."),
            ]);

        map["full-screen-panel"] = new(
            [
                new("Expandable viewport container", "Toggles into a full-viewport portal overlay with Escape exit.",
                    _ => new FullScreenPanel
                    {
                        Title = "Telemetry Canvas",
                        Children =
                        [
                            new UIText("Click Full screen to expand this panel over the viewport.") { Class = "text-xs text-secondary" },
                        ],
                    },
                    "new FullScreenPanel { Title = \"Telemetry Canvas\", Children = [...] };",
                    IsHero: true),
            ],
            [
                new("IsFullScreen", "bool?", "null", "Controlled full-screen state."),
                new("ExitOnEscape", "bool", "true", "Exits full screen when Escape is pressed."),
            ]);

        map["sticky"] = new(
            [
                new("Sticky header wrapper", "Pins content to the top or bottom edge with stuck-state elevation.",
                    _ => new Sticky
                    {
                        Offset = 0,
                        IsStuck = true,
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between px-3 py-2 text-xs font-medium text-foreground",
                                Children = [new UIText("Pinned section header"), new UIText("Stuck")],
                            },
                        ],
                    },
                    "new Sticky { Offset = 0, IsStuck = true, Children = [...] };",
                    IsHero: true),
            ],
            [
                new("Edge", "StickyEdge", "Top", "Edge to stick against (Top or Bottom)."),
                new("Offset", "float", "0", "Pin offset in logical pixels."),
                new("IsStuck", "bool", "false", "Applies elevated stuck styling."),
            ]);

        map["tile-panel"] = new(
            [
                new("Bento tile grid", "Multi-column grid supporting per-tile ColumnSpan and RowSpan.",
                    _ => new TilePanel
                    {
                        Columns = 4,
                        RowHeight = 72f,
                        Tiles =
                        [
                            new("hero", MakeDemoTile("Overview", "2×2 Hero"), ColumnSpan: 2, RowSpan: 2),
                            new("a", MakeDemoTile("CPU", "24%")),
                            new("b", MakeDemoTile("Memory", "61%")),
                            new("c", MakeDemoTile("Network", "1.4 Gbps"), ColumnSpan: 2),
                        ],
                    },
                    "new TilePanel { Columns = 4, Tiles = [...] };",
                    IsHero: true),
            ],
            [
                new("Columns", "int", "4", "Grid column count."),
                new("Tiles", "IReadOnlyList<TileItem>?", "null", "Tiles with column and row spans."),
            ]);

        map["waterfall-panel"] = new(
            [
                new("Masonry shortest-column layout", "Distributes variable-height items into balanced columns.",
                    _ => new WaterfallPanel
                    {
                        Columns = 3,
                        Items =
                        [
                            new("w1", MakeDemoTile("Card 1", "Tall item"), 160),
                            new("w2", MakeDemoTile("Card 2", "Short item"), 90),
                            new("w3", MakeDemoTile("Card 3", "Medium item"), 120),
                            new("w4", MakeDemoTile("Card 4", "Balanced into col 2"), 110),
                            new("w5", MakeDemoTile("Card 5", "Balanced into col 3"), 100),
                        ],
                    },
                    "new WaterfallPanel { Columns = 3, Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Columns", "int", "3", "Number of masonry columns."),
                new("Items", "IReadOnlyList<WaterfallItem>?", "null", "Items with height hints."),
            ]);

        map["arc-window"] = new(
            [
                new("Desktop window chrome", "Complete framed ArcWindow with TitleBar, Sidebar, body, and StatusBar.",
                    _ => new ArcWindow
                    {
                        Title = "AwA.Arc Studio",
                        Subtitle = "MainWorkspace.slnx",
                        Icon = ArcIcons.Layers,
                        Sidebar = new UIText("Explorer") { Class = "text-xs font-medium text-secondary" },
                        StatusBar = new UIText("Ready · UTF-8 · net11.0"),
                        Children = [new UIText("Window viewport content") { Class = "text-sm text-foreground" }],
                    },
                    "new ArcWindow { Title = \"AwA.Arc Studio\", Children = [...] };",
                    IsHero: true),
            ],
            [
                new("Title", "string", "\"Arc Window\"", "Window title text."),
                new("WindowState", "ArcWindowState?", "null", "Controlled Normal/Maximized/Minimized/Closed state."),
                new("CaptionStyle", "WindowCaptionStyle", "Windows", "Windows or MacOS caption controls."),
            ]);

        map["title-bar"] = new(
            [
                new("Window title bar", "Leading icon, title/subtitle, actions, and Windows or macOS caption buttons.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col gap-3",
                        Children =
                        [
                            new TitleBar { Title = "Document.md", Subtitle = "Saved", Icon = ArcIcons.FileText, CaptionStyle = WindowCaptionStyle.Windows },
                            new TitleBar { Title = "Preview", Icon = ArcIcons.Sparkles, CaptionStyle = WindowCaptionStyle.MacOS, Compact = true },
                        ],
                    },
                    "new TitleBar { Title = \"Document.md\", CaptionStyle = WindowCaptionStyle.MacOS };",
                    IsHero: true),
            ],
            [
                new("Title", "string", "\"\"", "Primary window title."),
                new("CaptionStyle", "WindowCaptionStyle", "Windows", "Windows or MacOS style."),
            ]);

        map["window-caption-buttons"] = new(
            [
                new("Windows & macOS window controls", "Minimize, Maximize/Restore, and Close caption button clusters.",
                    _ => new Div
                    {
                        Class = "flex items-center gap-6",
                        Children =
                        [
                            new WindowCaptionButtons { StyleMode = WindowCaptionStyle.Windows },
                            new WindowCaptionButtons { StyleMode = WindowCaptionStyle.MacOS },
                        ],
                    },
                    "new WindowCaptionButtons { StyleMode = WindowCaptionStyle.MacOS };",
                    IsHero: true),
            ],
            [
                new("StyleMode", "WindowCaptionStyle", "Windows", "Windows icons or macOS traffic lights."),
                new("IsMaximized", "bool", "false", "Switches maximize glyph to restore."),
            ]);
    }

    private static void RegisterTrack2CardsExpandGesturesMedia(Dictionary<string, ComponentPageSpec> map)
    {
        map["metric-ticker"] = new(
            [
                new("Live KPI strip", "Horizontal telemetry ticker with colored trend badges and hover pause.",
                    _ => new MetricTicker
                    {
                        Items =
                        [
                            new("arr", "ARR", "$4.82M", +12.4),
                            new("p99", "P99 Latency", "28ms", -8.1),
                            new("err", "Error Rate", "0.02%", -0.4),
                            new("dau", "Active Users", "84.2k", +5.7),
                        ],
                    },
                    "new MetricTicker { Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<MetricTickerItem>", "[]", "Metrics displayed in the ticker strip."),
                new("AutoRotate", "bool", "false", "Rotates cells automatically via UIClock."),
            ]);

        map["expandable-content"] = new(
            [
                new("Rich clamped disclosure", "ExpandableContent / ExpandableClamp with bottom fade mask and Read more toggle.",
                    _ => new ExpandableContent
                    {
                        Lines = 2,
                        Content = new Div
                        {
                            Class = "flex flex-col gap-2",
                            Children =
                            [
                                new UIText("ExpandableContent wraps arbitrary rich UI nodes with Arc's spring height clamp."),
                                new UIText("Use it for rendered Markdown, code blocks, changelogs, or multi-paragraph disclosures."),
                                new UIText("Clicking Read more smoothly expands to full height and flips the toggle to Show less."),
                            ],
                        },
                    },
                    "new ExpandableContent { Lines = 2, Content = ... };",
                    IsHero: true),
            ],
            [
                new("Lines", "int", "3", "Collapsed line count."),
                new("IsFadeEnabled", "bool", "true", "Applies soft bottom fade mask while collapsed."),
                new("Content", "Node?", "null", "Arbitrary UI content to clamp."),
            ]);

        map["swipe-actions"] = new(
            [
                new("Coordinated swipeable rows", "Swipe rows horizontally or click the ellipsis trigger to reveal leading/trailing actions.",
                    _ => new SwipeActions
                    {
                        LeadingActions = [new("pin", "Pin", ArcIcons.Pin, SwipeActionTone.Accent)],
                        TrailingActions =
                        [
                            new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                            new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                        ],
                        Items =
                        [
                            new("m1", "Release notes v2.4", new UIText("Release notes v2.4 — ready for review") { Class = "text-sm font-medium text-foreground" }),
                            new("m2", "Design token sync", new UIText("Design token sync — 3 accents updated") { Class = "text-sm font-medium text-foreground" }),
                        ],
                    },
                    "new SwipeActions { LeadingActions = [...], TrailingActions = [...], Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<SwipeActionsItem>", "[]", "Coordinated swipeable rows."),
                new("LeadingActions / TrailingActions", "IReadOnlyList<SwipeAction>", "[]", "Actions revealed on left/right swipe."),
            ]);

        map["card-stack"] = new(
            [
                new("Swipeable triage deck", "Drag the top card left/right or use Pass, Undo, and Keep controls.",
                    _ => new CardStack
                    {
                        Items =
                        [
                            new("c1", "Spring Physics", "Damped harmonic curves baked into CSS linear() tokens.", Badge: "Motion"),
                            new("c2", "OKLCH Contrast", "Perceptually uniform light and dark theme ramps.", Badge: "Color"),
                            new("c3", "AOT Compatible", "Zero-reflection source-generated component graph.", Badge: "Runtime"),
                        ],
                    },
                    "new CardStack { Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<CardStackItem>", "[]", "Ordered cards in the deck."),
                new("OnDecided", "Action<CardStackItem, CardDecision>?", "null", "Invoked when a card is passed or kept."),
            ]);

        map["page-viewer"] = new(
            [
                new("Multi-page document viewer", "White-paper page viewport with pagination, zoom, Single/Continuous layout, and Pan/Select toggle.",
                    _ => new PageViewer
                    {
                        ViewportHeight = 280f,
                        Pages =
                        [
                            new("p1", "1. Architecture Overview", Width: 320f, Height: 220f),
                            new("p2", "2. Motion Specification", Width: 320f, Height: 220f),
                            new("p3", "3. Token Reference", Width: 320f, Height: 220f),
                        ],
                    },
                    "new PageViewer { Pages = [...] };",
                    IsHero: true),
            ],
            [
                new("Pages", "IReadOnlyList<PageViewerPage>", "[]", "Document pages to render."),
                new("Zoom", "double?", "1.0", "Zoom scale factor (0.25..4.0)."),
                new("LayoutMode", "PageLayoutMode?", "Single", "Single or Continuous layout."),
            ]);
    }

    private static void RegisterTrack2MenusMessagesNavigationOverlays(Dictionary<string, ComponentPageSpec> map)
    {
        map["radial-menu"] = new(
            [
                new("Circular pie command menu", "Commands arranged around a central hub with sector plate highlighting.",
                    _ => new RadialMenu
                    {
                        CenterLabel = "Tools",
                        Items =
                        [
                            new("copy", "Copy", ArcIcons.Copy),
                            new("edit", "Edit", ArcIcons.Pencil),
                            new("share", "Share", ArcIcons.Share2),
                            new("pin", "Pin", ArcIcons.Pin),
                            new("archive", "Archive", ArcIcons.Archive),
                            new("delete", "Delete", ArcIcons.Trash2, Danger: true),
                        ],
                    },
                    "new RadialMenu { CenterLabel = \"Tools\", Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<RadialMenuItem>", "[]", "Radial slices around the ring."),
                new("Radius", "float", "104", "Outer ring radius in logical pixels."),
            ]);

        map["cookie-consent"] = new(
            [
                new("Privacy consent & preferences", "Accept all, Reject optional, or expand per-category cookie switches.",
                    _ => new CookieConsent(),
                    "new CookieConsent { OnConsentSaved = prefs => ... };",
                    IsHero: true),
            ],
            [
                new("Categories", "IReadOnlyList<CookieConsentCategory>", "DefaultCategories", "Configurable cookie categories."),
                new("OnConsentSaved", "Action<IReadOnlyDictionary<string, bool>>?", "null", "Invoked when consent is saved."),
            ]);

        map["toast-card"] = new(
            [
                new("Standalone Toast card", "Use Toast directly without ToastStore for inline previews or custom hosts.",
                    _ => new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new Toast { Title = "Deployment succeeded", Description = "v2.4.0 is live across 3 regions.", Tone = ToastTone.Success, ActionLabel = "View logs" },
                            new Toast { Title = "Rate limit approaching", Description = "85% of hourly quota consumed.", Tone = ToastTone.Warning },
                        ],
                    },
                    "new Toast { Title = \"Deployment succeeded\", Tone = ToastTone.Success };",
                    IsHero: true),
            ],
            [
                new("Title / Description", "string?", "null", "Toast heading and supporting copy."),
                new("Tone", "ToastTone", "Default", "Semantic icon and role tone."),
                new("Dismissible", "bool", "true", "Renders an inline close button."),
            ]);

        map["fluid-tab-control"] = new(
            [
                new("Fluid pill & underline tabs", "Smooth tab strip with BlurSwap panel transitions and full keyboard navigation.",
                    _ => new FluidTabControl
                    {
                        Items =
                        [
                            new("overview", "Overview", new UIText("System health is nominal across all nodes.") { Class = "text-xs text-secondary" }, ArcIcons.Activity),
                            new("metrics", "Metrics", new UIText("P99 latency: 24ms · Throughput: 12.4k req/s.") { Class = "text-xs text-secondary" }, ArcIcons.ChartLine, Badge: "Live"),
                            new("settings", "Settings", new UIText("Configure alerts, webhooks, and retention.") { Class = "text-xs text-secondary" }, ArcIcons.Settings),
                        ],
                    },
                    "new FluidTabControl { Items = [...] };",
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<FluidTabItem>", "[]", "Tab definitions and content panels."),
                new("Variant", "FluidTabVariant", "Pill", "Pill or Underline strip styling."),
            ]);

        map["splash-screen"] = new(
            [
                new("Application launch splash", "Branded emblem, progress bar, status message, and optional fullscreen portal mode.",
                    _ => new SplashScreen
                    {
                        Title = "AwA.Arc Workbench",
                        Subtitle = "Version 2.4",
                        StatusMessage = "Loading design tokens",
                        Progress = 68,
                        Dismissible = true,
                    },
                    "new SplashScreen { Title = \"AwA.Arc Workbench\", Progress = 68 };",
                    IsHero: true),
            ],
            [
                new("Progress", "double?", "null", "Determinate 0..100 progress, or indeterminate when null."),
                new("Fullscreen", "bool", "false", "Renders as a fixed viewport portal overlay."),
            ]);

        map["hover-card-profile"] = new(
            [
                new("Rich profile preview card", "Avatar, handle, role badge, bio, stats, and interactive Follow toggle.",
                    _ => new Div
                    {
                        Class = "w-72 rounded-panel border border-border bg-surface-raised p-4 shadow-floating",
                        Children =
                        [
                            new HoverCardProfile
                            {
                                Name = "Ada Lovelace",
                                Handle = "@ada",
                                RoleBadge = "Maintainer",
                                Presence = PresenceStatus.Online,
                                Bio = "Designing deterministic spring motion and perceptually uniform OKLCH systems.",
                                Meta = "Joined March 2024",
                                ActionLabel = "Follow",
                                Stats = [new("Repos", "42"), new("Followers", "3.8k")],
                            },
                        ],
                    },
                    "new HoverCardProfile { Name = \"Ada Lovelace\", Handle = \"@ada\", ActionLabel = \"Follow\" };",
                    IsHero: true),
            ],
            [
                new("Name / Handle", "string", "\"\"", "Primary identity header."),
                new("Stats", "IReadOnlyList<HoverCardProfileStat>?", "null", "Footer metric pairs."),
                new("ActionLabel", "string?", "null", "Optional interactive toggle CTA."),
            ]);
    }

    private static void RegisterTrack2TextEffectsAndIllustrations(Dictionary<string, ComponentPageSpec> map)
    {
        map["in-view-title"] = new(
            [
                new("Staggered word-by-word reveal", "Kinetic display title that reveals word by word when entering view.",
                    _ => new InViewTitle { Text = "Crafted for physical motion", Level = 2, InView = true },
                    "new InViewTitle { Text = \"Crafted for physical motion\", Level = 2 };",
                    IsHero: true),
            ],
            [
                new("Text", "string", "\"\"", "Heading text to animate."),
                new("InView", "bool", "true", "Triggers reveal when true."),
                new("StaggerMs", "int", "55", "Delay between consecutive words."),
            ]);

        map["slot-text"] = new(
            [
                new("Odometer rolling text", "Rolls changed glyphs briefly through intermediate characters before settling.",
                    _ => new SlotText { Text = "$14,820.50", Class = "text-2xl" },
                    "new SlotText { Text = \"$14,820.50\" };",
                    IsHero: true),
            ],
            [
                new("Text", "string", "\"\"", "Target text or formatted numeric value."),
                new("RollSteps", "int", "6", "Intermediate roll frames on update."),
            ]);

        map["wave-text"] = new(
            [
                new("Interactive kinetic wave", "Sine-wave per-character ripple with interactive hover boost.",
                    _ => new WaveText { Text = "Motion with weight", Amplitude = 5.0 },
                    "new WaveText { Text = \"Motion with weight\" };",
                    IsHero: true),
            ],
            [
                new("Text", "string", "\"\"", "Text rendered as animated glyph spans."),
                new("Amplitude", "double", "6.0", "Peak vertical displacement in pixels."),
            ]);

        map["illustration"] = new(
            [
                new("Framed animated diagram canvas", "Reusable host for theme-reactive PaintSurface illustrations with play/pause control.",
                    _ => new Illustration
                    {
                        Title = "Request lifecycle",
                        Badge = "Live",
                        Caption = "Requests travel from edge proxy through compute workers to durable storage.",
                    },
                    "new Illustration { Title = \"Request lifecycle\", Caption = \"...\" };",
                    IsHero: true),
            ],
            [
                new("OnPaint", "Action<DrawingContext, Rect, float, IllustrationPalette>?", "null", "Custom drawing delegate."),
                new("IsPlaying", "bool?", "true", "Controls animation playback."),
            ]);

        map["data-flow"] = new(
            [
                new("Streaming event pipeline", "Sources -> Event Stream -> Transform & Filter -> Warehouse and Dashboards.",
                    _ => new DataFlow { EventsPerSecond = 24, FilterRatio = 0.15 },
                    "new DataFlow { EventsPerSecond = 24, FilterRatio = 0.15 };",
                    IsHero: true),
            ],
            [
                new("EventsPerSecond", "double", "18", "Ingestion throughput shown in badge and caption."),
                new("FilterRatio", "double", "0.14", "Share of records filtered during transform."),
            ]);

        map["multi-region-failover"] = new(
            [
                new("Active-standby failover", "Interactive multi-region load balancer with manual or automatic primary failover.",
                    _ => new MultiRegionFailover(),
                    "new MultiRegionFailover { IsAutomatic = true };",
                    IsHero: true),
            ],
            [
                new("Regions", "IReadOnlyList<string>?", "3 regions", "Region identifiers displayed in the topology."),
                new("IsAutomatic", "bool", "true", "Automatically cycles through failover and recovery."),
            ]);

        map["payment-flow"] = new(
            [
                new("Card authorization & settlement", "Simulate approved and declined card transactions with live merchant balance.",
                    _ => new PaymentFlow { Amount = 49.00m, MerchantName = "Arc Studio" },
                    "new PaymentFlow { Amount = 49.00m, MerchantName = \"Arc Studio\" };",
                    IsHero: true),
            ],
            [
                new("Amount", "decimal", "49.00", "Transaction amount."),
                new("MerchantName", "string", "\"Arc Studio\"", "Merchant payout label."),
            ]);

        map["vector-search"] = new(
            [
                new("Cosine similarity nearest neighbors", "Embeds queries into 2D vector space and highlights the Top-K matching documents.",
                    _ => new VectorSearch { TopK = 3 },
                    "new VectorSearch { TopK = 3 };",
                    IsHero: true),
            ],
            [
                new("Documents", "IReadOnlyList<VectorSearchDocument>?", "DefaultDocuments", "Indexed document corpus."),
                new("TopK", "int", "3", "Number of nearest neighbors highlighted."),
            ]);
    }

    private static Node MakeDemoTile(string title, string detail) => new Div
    {
        Class = "flex h-full w-full flex-col justify-between rounded-control border border-border bg-surface p-3 shadow-resting",
        Children =
        [
            new UIText(title) { Class = "text-xs font-semibold text-foreground" },
            new UIText(detail) { Class = "text-[11px] text-secondary" },
        ],
    };
}
