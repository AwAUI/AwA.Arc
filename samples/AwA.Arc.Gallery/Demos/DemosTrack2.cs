using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private static readonly PlaygroundChoice[] s_progressRingToneChoices =
    [
        new("Accent", "Accent"),
        new("Success", "Success"),
        new("Warning", "Warning"),
        new("Danger", "Danger"),
        new("Neutral", "Neutral"),
    ];

    private static readonly PlaygroundChoice[] s_toastToneChoices =
    [
        new("Default", "Default"),
        new("Info", "Info"),
        new("Success", "Success"),
        new("Warning", "Warning"),
        new("Danger", "Danger"),
    ];

    private static readonly PlaygroundChoice[] s_fluidTabVariantChoices =
    [
        new("Pill", "Pill"),
        new("Underline", "Underline"),
    ];

    static partial void RegisterTrack2(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterTrack2TablesAndEditors(map);
        RegisterTrack2ProgressAndSliders(map);
        RegisterTrack2LayoutAndContent(map);
        RegisterTrack2CardsExpandGesturesMedia(map);
        RegisterTrack2MenusMessagesNavigationOverlays(map);
        RegisterTrack2TextEffectsAndIllustrations(map);
    }

    // -------------------------------------------------------------------------
    // 1. Tables & Editors (6): TreeTable, ReorderableList, FilterToolbar, TextFilterBox, NumberFilterBox, PropertyGrid
    // -------------------------------------------------------------------------

    private static void RegisterTrack2TablesAndEditors(Dictionary<string, ComponentPageSpec> map)
    {
        map["tree-table"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Repository explorer with sorting & selection",
                    "Expandable multi-level file tree with hierarchy-preserving column sort, tri-state selection checkboxes, and row activation.",
                    toasts => new Track2TreeTableHeroDemo { Toasts = toasts },
                    """
                    new TreeTable
                    {
                        Selectable = true,
                        DefaultExpandedIds = ["src", "src-arc"],
                        Columns = columns,
                        Rows = repositoryRows,
                        SelectedIdsChanged = ids => selected = ids,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Striped quarterly budget rollup",
                    "Enable Striped = true with right-aligned currency columns and a table Caption for financial breakdowns.",
                    _ => new TreeTable
                    {
                        Striped = true,
                        Caption = "FY26 Operating Budget by Division ($K)",
                        DefaultExpandedIds = ["eng", "prod"],
                        Columns =
                        [
                            new("dept", "Department", Sortable: true),
                            new("headcount", "Headcount", AlignRight: true, Sortable: true, Width: "96px"),
                            new("q1", "Q1 ($K)", AlignRight: true, Sortable: true, Width: "96px"),
                            new("q2", "Q2 ($K)", AlignRight: true, Sortable: true, Width: "96px"),
                        ],
                        Rows =
                        [
                            new("eng", new Dictionary<string, string> { ["dept"] = "Engineering", ["headcount"] = "42", ["q1"] = "1,480", ["q2"] = "1,620" },
                                Icon: ArcIcons.Cpu, Badge: "2",
                                Children:
                                [
                                    new("eng-core", new Dictionary<string, string> { ["dept"] = "Core Runtime", ["headcount"] = "18", ["q1"] = "690", ["q2"] = "740" }, Icon: ArcIcons.Layers),
                                    new("eng-ui", new Dictionary<string, string> { ["dept"] = "Arc Components", ["headcount"] = "24", ["q1"] = "790", ["q2"] = "880" }, Icon: ArcIcons.Palette),
                                ]),
                            new("prod", new Dictionary<string, string> { ["dept"] = "Product & Design", ["headcount"] = "14", ["q1"] = "460", ["q2"] = "510" },
                                Icon: ArcIcons.Sparkles, Badge: "2",
                                Children:
                                [
                                    new("prod-ux", new Dictionary<string, string> { ["dept"] = "Design Systems", ["headcount"] = "8", ["q1"] = "260", ["q2"] = "290" }, Icon: ArcIcons.Palette),
                                    new("prod-pm", new Dictionary<string, string> { ["dept"] = "Product Strategy", ["headcount"] = "6", ["q1"] = "200", ["q2"] = "220" }, Icon: ArcIcons.Globe),
                                ]),
                        ],
                        Class = "w-full max-w-[640px]",
                    },
                    """
                    new TreeTable
                    {
                        Striped = true,
                        Caption = "FY26 Operating Budget by Division ($K)",
                        Columns = budgetColumns,
                        Rows = budgetRows,
                    };
                    """),
            ],
            [
                new("Columns", "IReadOnlyList<TreeTableColumn>", "[]", "Column definitions with optional sorting, width, and right alignment."),
                new("Rows", "IReadOnlyList<TreeTableRow>", "[]", "Hierarchical root rows with optional Children, Icon, Badge, and Disabled."),
                new("Selectable", "bool", "false", "Displays row selection checkboxes."),
                new("ExpandedIds / DefaultExpandedIds", "IReadOnlyCollection<string>?", "null", "Controlled or initial expanded branch IDs."),
                new("SortKey / SortDirection", "string? / TreeTableSortDirection?", "null", "Controlled column sort state."),
                new("Striped", "bool", "false", "Alternates subtle row striping."),
            ]);

        map["reorderable-list"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive sprint priority queue",
                    "Reorder roadmap items via move buttons, drag handles, or Alt+Arrow keys while observing live index transitions.",
                    toasts => new Track2ReorderableListHeroDemo { Toasts = toasts },
                    """
                    new ReorderableList
                    {
                        Items = tasks,
                        ItemsChanged = next => tasks = next,
                        OnReorder = (from, to) => Log($"Moved {from} → {to}"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Locked steps & disabled list",
                    "Pin mandatory pipeline stages using Disabled = true on individual items or lock the entire list.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[620px] grid-cols-1 md:grid-cols-2 gap-4",
                        Children =
                        [
                            new ReorderableList
                            {
                                AriaLabel = "Release pipeline",
                                Items =
                                [
                                    new("lint", "Static analysis", "Locked pre-flight gate", Badge: "Locked", Icon: ArcIcons.ShieldCheck, Disabled: true),
                                    new("unit", "Unit test suite", "1,420 assertions", Badge: "CI", Icon: ArcIcons.Check),
                                    new("canary", "Canary rollout", "5% edge traffic", Badge: "Deploy", Icon: ArcIcons.Globe),
                                ],
                            },
                            new ReorderableList
                            {
                                AriaLabel = "Read-only order",
                                Disabled = true,
                                ShowMoveButtons = false,
                                Items =
                                [
                                    new("a", "Production primary", "us-east-1", Badge: "#1", Icon: ArcIcons.Server),
                                    new("b", "Warm standby", "eu-central-1", Badge: "#2", Icon: ArcIcons.Server),
                                    new("c", "Cold archive", "ap-northeast-1", Badge: "#3", Icon: ArcIcons.Server),
                                ],
                            },
                        ],
                    },
                    """
                    new ReorderableList
                    {
                        Items = [new("lint", "Static analysis", Disabled: true), new("unit", "Unit tests")],
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<ReorderableListItem>", "[]", "Ordered items rendered in the list."),
                new("ItemsChanged", "Action<IReadOnlyList<ReorderableListItem>>?", "null", "Called with the reordered list."),
                new("OnReorder", "Action<int, int>?", "null", "Called with (fromIndex, toIndex) after a move."),
                new("ShowMoveButtons", "bool", "true", "Displays accessible up/down reorder buttons."),
                new("Disabled", "bool", "false", "Disables all reordering."),
            ]);

        map["filter-toolbar"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live issue table powered by FilterToolbar",
                    "Add or remove structured filter chips and type in the search bar to filter the live issue list immediately.",
                    toasts => new Track2FilterToolbarTableDemo { Toasts = toasts },
                    """
                    new FilterToolbar
                    {
                        Fields = issueFields,
                        ActiveFilters = activeFilters,
                        FiltersChanged = next => activeFilters = next,
                        SearchQuery = query,
                        SearchQueryChanged = q => query = q,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom actions & standalone FilterMenu",
                    "Append export/view actions to the toolbar strip, or hide the search input for chip-only filtering.",
                    toasts => new Div
                    {
                        Class = "flex w-full max-w-[600px] flex-col gap-4",
                        Children =
                        [
                            new FilterToolbar
                            {
                                ShowSearch = false,
                                DefaultActiveFilters = [new("env", "Environment", "Production")],
                                Fields =
                                [
                                    new("env", "Environment", [new("prod", "Production", "12"), new("staging", "Staging", "4")], ArcIcons.Server),
                                    new("region", "Region", [new("us", "us-east-1", "9"), new("eu", "eu-west-1", "7")], ArcIcons.Globe),
                                ],
                                Actions =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Secondary,
                                        OnClick = _ => toasts.Show("Exported", "Filtered rows exported as CSV", ToastTone.Success, 1800),
                                        Children = [new UIText("Export CSV")],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new FilterToolbar
                    {
                        ShowSearch = false,
                        Fields = envFields,
                        Actions = [new Button { Size = ControlSize.Small, Children = [new Text("Export CSV")] }],
                    };
                    """),
            ],
            [
                new("Fields", "IReadOnlyList<FilterField>", "[]", "Filterable fields available inside the two-step Add filter menu."),
                new("ActiveFilters / DefaultActiveFilters", "IReadOnlyList<FilterChip>?", "null", "Controlled or default applied filter chips."),
                new("FiltersChanged", "Action<IReadOnlyList<FilterChip>>?", "null", "Raised when chips are added, removed, or cleared."),
                new("ShowSearch / SearchQuery", "bool / string?", "true / null", "Optional inline search box paired with filters."),
                new("Actions", "NodeList?", "null", "Trailing toolbar action buttons."),
            ]);

        map["text-filter-box"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live service filter with operator cycling",
                    "Click the operator pill to cycle Contains, Equals, StartsWith, EndsWith, and NotContains and watch the service list filter live.",
                    _ => new Track2TextFilterBoxLiveDemo(),
                    """
                    new TextFilterBox
                    {
                        Label = "Service name",
                        Value = query,
                        ValueChanged = v => query = v,
                        Operator = op,
                        OperatorChanged = next => op = next,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Operators, operator-hidden & disabled",
                    "Configure default string comparison operators or hide the operator pill for simple substring inputs.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new TextFilterBox { Label = "Namespace prefix", DefaultOperator = TextFilterOperator.StartsWith, DefaultValue = "AwA.Arc" },
                            new TextFilterBox { Label = "Exclude pattern", DefaultOperator = TextFilterOperator.NotContains, DefaultValue = "legacy" },
                            new TextFilterBox { Label = "Plain match (no pill)", ShowOperator = false, DefaultValue = "tokens" },
                            new TextFilterBox { Label = "Locked filter", DefaultValue = "prod-*", Disabled = true },
                        ],
                    },
                    """
                    new TextFilterBox { Label = "Namespace prefix", DefaultOperator = TextFilterOperator.StartsWith, DefaultValue = "AwA.Arc" };
                    new TextFilterBox { Label = "Plain match", ShowOperator = false };
                    """),
            ],
            [
                new("Value / DefaultValue", "string?", "\"\"", "Controlled or initial filter text."),
                new("Operator / DefaultOperator", "TextFilterOperator?", "Contains", "Contains, Equals, StartsWith, EndsWith, or NotContains."),
                new("ShowOperator", "bool", "true", "Shows the clickable operator selector pill."),
                new("Label / Placeholder", "string?", "null", "Optional field label and input placeholder."),
            ]);

        map["number-filter-box"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live latency filter with Between range",
                    "Switch operators (=, !=, >, >=, <, <=, Between) to filter live endpoint latencies in milliseconds.",
                    _ => new Track2NumberFilterBoxLiveDemo(),
                    """
                    new NumberFilterBox
                    {
                        Label = "P95 latency",
                        Operator = op,
                        OperatorChanged = o => op = o,
                        Value = lower,
                        UpperValue = upper,
                        Unit = "ms",
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Single-bound operators & units",
                    "Pair with units such as ms, USD, or % for financial and SLA threshold queries.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[580px] grid-cols-1 sm:grid-cols-2 gap-4",
                        Children =
                        [
                            new NumberFilterBox { Label = "Order amount", DefaultOperator = NumberFilterOperator.GreaterThanOrEqual, Value = 150, Unit = "USD" },
                            new NumberFilterBox { Label = "Error budget", DefaultOperator = NumberFilterOperator.LessThan, Value = 1.5, Unit = "%" },
                            new NumberFilterBox { Label = "Fixed port", DefaultOperator = NumberFilterOperator.Equals, Value = 5288, Disabled = true },
                            new NumberFilterBox { Label = "Bandwidth window", DefaultOperator = NumberFilterOperator.Between, Value = 100, UpperValue = 800, Unit = "Mbps" },
                        ],
                    },
                    """
                    new NumberFilterBox { Label = "Order amount", DefaultOperator = NumberFilterOperator.GreaterThanOrEqual, Value = 150, Unit = "USD" };
                    new NumberFilterBox { Label = "Bandwidth window", DefaultOperator = NumberFilterOperator.Between, Value = 100, UpperValue = 800, Unit = "Mbps" };
                    """),
            ],
            [
                new("Value / UpperValue", "double?", "null", "Primary bound and upper bound when Operator is Between."),
                new("Operator / DefaultOperator", "NumberFilterOperator?", "GreaterThanOrEqual", "Comparison operator including Between."),
                new("Unit", "string?", "null", "Trailing unit suffix displayed inside the numeric input."),
                new("Disabled", "bool", "false", "Disables editing and operator cycling."),
            ]);

        map["property-grid"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live component inspector & preview stage",
                    "Edit Text, Boolean, Choice, Number, Slider, and Color properties in PropertyGrid to drive the live preview card on the right.",
                    _ => new Track2PropertyGridLiveDemo(),
                    """
                    new PropertyGrid
                    {
                        Title = "Card Inspector",
                        Items = inspectorItems,
                        PropertyChanged = (key, val) => ApplyProperty(key, val),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Flat list & read-only inspector",
                    "Disable grouping with Categorized = false or lock editors with ReadOnly = true for runtime diagnostics.",
                    _ => new PropertyGrid
                    {
                        Title = "Runtime Diagnostics (Read-only)",
                        Categorized = false,
                        ShowSearch = false,
                        ReadOnly = true,
                        Items =
                        [
                            new("runtime", "Runtime", PropertyGridKind.ReadOnly, ".NET 11.0 AOT", Description: "Active execution environment."),
                            new("backend", "Renderer", PropertyGridKind.ReadOnly, "Metal / Software", Description: "Active AwAUI RHI backend."),
                            new("dpi", "Display scale", PropertyGridKind.Number, 2.0, Unit: "x", Description: "Logical-to-physical pixel ratio."),
                            new("vsync", "VSync enabled", PropertyGridKind.Boolean, true, Description: "Locks presentation to display refresh."),
                        ],
                        Class = "w-full max-w-[440px]",
                    },
                    """
                    new PropertyGrid
                    {
                        Title = "Runtime Diagnostics",
                        Categorized = false,
                        ReadOnly = true,
                        Items = diagnosticItems,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<PropertyGridItem>", "[]", "AOT-safe descriptors supporting Text, Number, Boolean, Choice, Color, Slider, and ReadOnly."),
                new("PropertyChanged", "Action<string, object?>?", "null", "Invoked when any property value is edited or reset."),
                new("Categorized", "bool", "true", "Groups properties under collapsible category headers."),
                new("ShowSearch / ShowDescription", "bool", "true", "Toggles the filter input and footer description bar."),
                new("ReadOnly", "bool", "false", "Disables inline editing across all rows."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 2. Progress & Sliders (5): ProgressRing, OnboardingChecklist, LensRange, RangeHistogramSlider, RulerSlider
    // -------------------------------------------------------------------------

    private static void RegisterTrack2ProgressAndSliders(Dictionary<string, ComponentPageSpec> map)
    {
        var progressRingPlayground = new ComponentPlaygroundSpec(
            "ProgressRing",
            [
                new PlaygroundKnob("Value", PlaygroundKnobKind.Number, 72d, Group: "Progress", Min: 0, Max: 100, Step: 2, IsInteger: true),
                new PlaygroundKnob("Tone", PlaygroundKnobKind.Choice, "Accent", Group: "Appearance", Choices: s_progressRingToneChoices),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 68d, Group: "Appearance", Min: 32, Max: 112, Step: 4, IsInteger: true),
                new PlaygroundKnob("StrokeWidth", PlaygroundKnobKind.Number, 6d, Group: "Appearance", Min: 2, Max: 12, Step: 1, IsInteger: true),
                new PlaygroundKnob("Indeterminate", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("ShowValue", PlaygroundKnobKind.Switch, true, Group: "Content"),
            ],
            (values, _) =>
            {
                double val = GetKnobDouble(values, "Value", 72d);
                string toneName = GetKnobString(values, "Tone", "Accent");
                var tone = toneName switch
                {
                    "Success" => ProgressRingTone.Success,
                    "Warning" => ProgressRingTone.Warning,
                    "Danger" => ProgressRingTone.Danger,
                    "Neutral" => ProgressRingTone.Neutral,
                    _ => ProgressRingTone.Accent,
                };
                float size = (float)GetKnobDouble(values, "Size", 68d);
                float stroke = (float)GetKnobDouble(values, "StrokeWidth", 6d);
                bool indet = GetKnobBool(values, "Indeterminate", false);
                bool showVal = GetKnobBool(values, "ShowValue", true);

                return new ProgressRing
                {
                    Value = val,
                    Tone = tone,
                    Size = size,
                    StrokeWidth = stroke,
                    Indeterminate = indet,
                    ShowValue = showVal,
                    Label = indet ? "Syncing" : "Progress",
                };
            },
            values =>
            {
                var attrs = new List<(string, string)>();
                bool indet = GetKnobBool(values, "Indeterminate", false);
                if (indet) attrs.Add(("Indeterminate", "true"));
                else attrs.Add(("Value", FormatNumber(GetKnobDouble(values, "Value", 72d))));
                string tone = GetKnobString(values, "Tone", "Accent");
                if (tone != "Accent") attrs.Add(("Tone", "ProgressRingTone." + tone));
                float size = (float)GetKnobDouble(values, "Size", 68d);
                if (Math.Abs(size - 56f) > 0.5f) attrs.Add(("Size", FormatNumber(size)));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("ProgressRing", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>();
                bool indet = GetKnobBool(values, "Indeterminate", false);
                if (indet) props.Add(("Indeterminate", "true"));
                else props.Add(("Value", FormatNumber(GetKnobDouble(values, "Value", 72d))));
                string tone = GetKnobString(values, "Tone", "Accent");
                if (tone != "Accent") props.Add(("Tone", "ProgressRingTone." + tone));
                float size = (float)GetKnobDouble(values, "Size", 68d);
                if (Math.Abs(size - 56f) > 0.5f) props.Add(("Size", FormatNumber(size) + "f"));
                return FormatCSharpInitializer("ProgressRing", props);
            });

        map["progress-ring"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Spring-smoothed circular progress and loading indicator supporting determinate values, indeterminate spinning, and semantic tones.",
                    _ => new ProgressRing { Value = 72, Size = 68f, StrokeWidth = 6f, Label = "Progress" },
                    "new ProgressRing { Value = 72, Size = 68f, StrokeWidth = 6f, Label = \"Progress\" };",
                    IsHero: true,
                    Playground: progressRingPlayground),
                new ComponentDemoSection(
                    "Interactive determinate stepping & tones",
                    "Step progress up or down to watch the stroke interpolate smoothly and shift tone as thresholds are crossed.",
                    _ => new Track2ProgressRingInteractiveDemo(),
                    """
                    new ProgressRing { Value = 72, Tone = ProgressRingTone.Accent, Label = "Build" };
                    new ProgressRing { Value = 100, Tone = ProgressRingTone.Success, Label = "Tests" };
                    new ProgressRing { Value = 38, Tone = ProgressRingTone.Warning, Label = "Quota" };
                    """),
                new ComponentDemoSection(
                    "Sizes & custom CenterContent",
                    "Scale from compact 32px badges to 88px hero meters with custom center icons or counters.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6",
                        Children =
                        [
                            new ProgressRing { Value = 65, Size = 36f, StrokeWidth = 3.5f, ShowValue = false, Label = "36px" },
                            new ProgressRing { Value = 84, Size = 56f, StrokeWidth = 5f, Label = "56px" },
                            new ProgressRing
                            {
                                Value = 100,
                                Size = 76f,
                                StrokeWidth = 6f,
                                Tone = ProgressRingTone.Success,
                                CenterContent = BatchAGlyph(ArcIcons.Check, "size-6 text-success"),
                                Label = "Custom center",
                            },
                            new ProgressRing { Indeterminate = true, Size = 56f, Label = "Loading" },
                        ],
                    },
                    """
                    new ProgressRing
                    {
                        Value = 100,
                        Size = 76f,
                        Tone = ProgressRingTone.Success,
                        CenterContent = iconNode,
                    };
                    """),
            ],
            [
                new("Value / Min / Max", "double", "0 / 0 / 100", "Current determinate value and bounds."),
                new("Indeterminate", "bool", "false", "Switches to a continuous spinner arc."),
                new("Size / StrokeWidth", "float", "56 / 5", "Outer diameter and stroke width in logical pixels."),
                new("Tone", "ProgressRingTone", "Accent", "Accent, Success, Warning, Danger, or Neutral."),
                new("CenterContent", "Node?", "null", "Custom node rendered inside the ring."),
            ]);

        map["onboarding-checklist"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive workspace setup guide",
                    "Expandable setup checklist with live ProgressRing completion summary, action triggers, and estimated durations.",
                    toasts => new Track2OnboardingChecklistHeroDemo { Toasts = toasts },
                    """
                    new OnboardingChecklist
                    {
                        Title = "Launch your workspace",
                        Subtitle = "Complete these steps to invite your team and ship.",
                        Steps = setupSteps,
                        StepToggled = (id, done) => UpdateStep(id, done),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Dismissible & compact checklist",
                    "Allow experienced teams to collapse or dismiss the guide once they are comfortable.",
                    toasts => new Track2OnboardingDismissibleDemo { Toasts = toasts },
                    """
                    new OnboardingChecklist
                    {
                        Title = "Quick start",
                        Dismissible = true,
                        OnDismiss = () => dismissed = true,
                        Steps = quickSteps,
                    };
                    """),
            ],
            [
                new("Title / Subtitle", "string / string?", "\"Get started\" / null", "Checklist header copy."),
                new("Steps", "IReadOnlyList<OnboardingStep>", "[]", "Ordered onboarding steps with optional ActionLabel and EstimatedTime."),
                new("CompletedIds", "IReadOnlyCollection<string>?", "null", "Controlled set of completed step IDs."),
                new("StepToggled / StepAction", "Action<...>?", "null", "Callbacks when steps are checked or action CTAs clicked."),
                new("Dismissible / OnDismiss", "bool / Action?", "false / null", "Shows a dismiss trigger in the header."),
            ]);

        map["lens-range"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Dock-magnified price filter with presets",
                    "Dual-thumb range scale with tick magnification under each thumb, quick preset chips, and live matching inventory count.",
                    _ => new Track2LensRangeHeroDemo(),
                    """
                    new LensRange
                    {
                        Label = "Price window",
                        Min = 0,
                        Max = 500,
                        Step = 10,
                        RangeStart = start,
                        RangeEnd = end,
                        RangeChanged = (a, b) => { start = a; end = b; },
                        ValueFormatter = v => $"${v:0}",
                        Presets = [new("Budget", 0, 120), new("Standard", 100, 300), new("Pro", 250, 500)],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Time window & disabled state",
                    "Format values with custom lambdas (e.g. hours of day) or lock the range with Disabled.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[480px] flex-col gap-5",
                        Children =
                        [
                            new LensRange
                            {
                                Label = "Quiet hours",
                                Min = 0,
                                Max = 24,
                                Step = 1,
                                DefaultStart = 9,
                                DefaultEnd = 18,
                                TickCount = 25,
                                ValueFormatter = h => $"{h:00}:00",
                            },
                            new LensRange
                            {
                                Label = "Locked SLA band",
                                Min = 0,
                                Max = 100,
                                DefaultStart = 20,
                                DefaultEnd = 80,
                                ValueFormatter = v => $"{v:0}%",
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new LensRange
                    {
                        Label = "Quiet hours",
                        Min = 0,
                        Max = 24,
                        Step = 1,
                        ValueFormatter = h => $"{h:00}:00",
                    };
                    """),
            ],
            [
                new("Min / Max / Step", "double", "0 / 100 / 1", "Numeric bounds and snap step."),
                new("RangeStart / RangeEnd", "double?", "25 / 75", "Controlled lower and upper thumb values."),
                new("RangeChanged", "Action<double, double>?", "null", "Raised as either thumb or preset updates."),
                new("Presets", "IReadOnlyList<LensRangePreset>?", "null", "Optional quick-select range chips."),
                new("TickCount", "int", "41", "Number of ticks drawn along the magnified scale."),
            ]);

        map["range-histogram-slider"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Response-time distribution filter",
                    "Binned histogram over dual range thumbs highlighting observations inside the active window with live summary stats.",
                    _ => new Track2RangeHistogramHeroDemo(),
                    """
                    new RangeHistogramSlider
                    {
                        Label = "API response latency (ms)",
                        Data = latencySamples,
                        LowerValue = lo,
                        UpperValue = hi,
                        RangeChanged = (a, b) => { lo = a; hi = b; },
                        Bins = 20,
                        ValueFormatter = v => $"{v:0} ms",
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Price distribution & disabled state",
                    "Adjust HistogramHeight and Bins to match listing filters or disable while loading.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[600px] grid-cols-1 md:grid-cols-2 gap-5",
                        Children =
                        [
                            new RangeHistogramSlider
                            {
                                Label = "Nightly rate ($)",
                                Data = [65, 72, 85, 90, 95, 110, 118, 120, 125, 130, 140, 145, 155, 160, 175, 190, 210, 240, 280, 320],
                                DefaultLowerValue = 90,
                                DefaultUpperValue = 200,
                                Bins = 14,
                                HistogramHeight = 84f,
                                ValueFormatter = v => $"${v:0}",
                            },
                            new RangeHistogramSlider
                            {
                                Label = "Frozen snapshot",
                                Data = [10, 20, 22, 30, 35, 38, 42, 45, 50, 58, 65, 80, 95],
                                DefaultLowerValue = 25,
                                DefaultUpperValue = 70,
                                Bins = 12,
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new RangeHistogramSlider
                    {
                        Label = "Nightly rate ($)",
                        Data = prices,
                        Bins = 14,
                        HistogramHeight = 84f,
                        ValueFormatter = v => $"${v:0}",
                    };
                    """),
            ],
            [
                new("Data", "IReadOnlyList<double>", "[]", "Numeric observations binned into histogram columns."),
                new("Bins", "int", "24", "Number of histogram buckets."),
                new("LowerValue / UpperValue", "double?", "null", "Controlled lower and upper range values."),
                new("RangeChanged", "Action<double, double>?", "null", "Raised when either thumb changes."),
                new("HistogramHeight", "float", "72", "Height of the histogram bar area in pixels."),
            ]);

        var rulerPlayground = new ComponentPlaygroundSpec(
            "RulerSlider",
            [
                new PlaygroundKnob("Min", PlaygroundKnobKind.Number, -90d, Group: "Range", Min: -180, Max: 0, Step: 10, IsInteger: true),
                new PlaygroundKnob("Max", PlaygroundKnobKind.Number, 90d, Group: "Range", Min: 10, Max: 360, Step: 10, IsInteger: true),
                new PlaygroundKnob("MajorEvery", PlaygroundKnobKind.Number, 10d, Group: "Appearance", Min: 2, Max: 20, Step: 1, IsInteger: true),
                new PlaygroundKnob("Unit", PlaygroundKnobKind.Text, "°", Group: "Format", Presets: ["°", "mm", "px", "EV"]),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) => new Track2RulerSliderPlaygroundPreview
            {
                Min = GetKnobDouble(values, "Min", -90d),
                Max = GetKnobDouble(values, "Max", 90d),
                MajorEvery = Math.Max(2, (int)Math.Round(GetKnobDouble(values, "MajorEvery", 10d))),
                Unit = GetKnobString(values, "Unit", "°"),
                Disabled = GetKnobBool(values, "Disabled", false),
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Label", "Camera tilt"),
                    ("Min", FormatNumber(GetKnobDouble(values, "Min", -90d))),
                    ("Max", FormatNumber(GetKnobDouble(values, "Max", 90d))),
                    ("Unit", GetKnobString(values, "Unit", "°")),
                };
                if (GetKnobBool(values, "Disabled", false)) attrs.Add(("Disabled", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("RulerSlider", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Label", "\"Camera tilt\""),
                    ("Min", FormatNumber(GetKnobDouble(values, "Min", -90d))),
                    ("Max", FormatNumber(GetKnobDouble(values, "Max", 90d))),
                    ("MajorEvery", Math.Max(2, (int)Math.Round(GetKnobDouble(values, "MajorEvery", 10d))).ToString(CultureInfo.InvariantCulture)),
                    ("Unit", "\"" + EscapeCSharp(GetKnobString(values, "Unit", "°")) + "\""),
                };
                if (GetKnobBool(values, "Disabled", false)) props.Add(("Disabled", "true"));
                return FormatCSharpInitializer("RulerSlider", props);
            });

        map["ruler-slider"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "A precision tape of minor and major ticks that slides beneath a fixed accent needle with snapping and formatted readouts.",
                    _ => new Track2RulerSliderPlaygroundPreview(),
                    "new RulerSlider { Label = \"Camera tilt\", Min = -90, Max = 90, MajorEvery = 10, Unit = \"°\" };",
                    IsHero: true,
                    Playground: rulerPlayground),
                new ComponentDemoSection(
                    "Fine steps, custom formatting & disabled",
                    "Adjust Step = 0.5 for exposure compensation (EV) or custom format focal lengths.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[460px] flex-col gap-4",
                        Children =
                        [
                            new RulerSlider
                            {
                                Label = "Exposure compensation",
                                Min = -3,
                                Max = 3,
                                Step = 0.5,
                                MajorEvery = 2,
                                DefaultValue = 0.5,
                                ValueFormatter = v => (v > 0 ? "+" : "") + v.ToString("0.0", CultureInfo.InvariantCulture) + " EV",
                            },
                            new RulerSlider
                            {
                                Label = "Locked focal length",
                                Min = 16,
                                Max = 200,
                                Step = 2,
                                MajorEvery = 10,
                                DefaultValue = 50,
                                Unit = "mm",
                                Disabled = true,
                            },
                        ],
                    },
                    """
                    new RulerSlider
                    {
                        Label = "Exposure compensation",
                        Min = -3,
                        Max = 3,
                        Step = 0.5,
                        MajorEvery = 2,
                        ValueFormatter = v => $"{v:+0.0;-0.0;0.0} EV",
                    };
                    """),
            ],
            [
                new("Value / DefaultValue", "double?", "null", "Controlled or initial numeric value."),
                new("Min / Max / Step", "double", "0 / 100 / 1", "Ruler bounds and snapping step."),
                new("MajorEvery", "int", "10", "Minor ticks per tall major tick."),
                new("TickSpacing", "float", "10", "Logical pixels between adjacent ticks."),
                new("Unit / ValueFormatter", "string? / Func<double, string>?", "null", "Unit label or custom readout formatter."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 3. Layout & Window Chrome (9): BackToTop, CyclicPanel, FullScreenPanel, Sticky, TilePanel, WaterfallPanel, ArcWindow, TitleBar, WindowCaptionButtons
    // -------------------------------------------------------------------------

    private static void RegisterTrack2LayoutAndContent(Dictionary<string, ComponentPageSpec> map)
    {
        map["back-to-top"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live scroll feed, progress ring & spring return",
                    "Bind directly to a ScrollController for zero-rebuild scroll tracking, a live circular accent progress ring, and interruptible spring smooth scroll back to top.",
                    toasts => new Track2BackToTopHeroDemo { Toasts = toasts },
                    """
                    new BackToTop
                    {
                        ScrollController = scroller,
                        Threshold = 140,
                        ShowProgress = true,
                        SmoothScroll = true,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Corner placements & sizes",
                    "Anchor to BottomRight, BottomLeft, or TopRight and choose icon-only or labeled pills.",
                    _ => new Div
                    {
                        Class = "relative h-40 w-full max-w-[560px] rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new UIText("Three anchored BackToTop placements shown simultaneously") { Class = "text-xs text-secondary" },
                            new BackToTop { Visible = true, Placement = BackToTopPlacement.BottomLeft, Size = ControlSize.Small },
                            new BackToTop { Visible = true, Placement = BackToTopPlacement.BottomRight, Label = "Back to top", Size = ControlSize.Medium },
                            new BackToTop { Visible = true, Placement = BackToTopPlacement.TopRight, Label = "Start", Size = ControlSize.Small },
                        ],
                    },
                    """
                    new BackToTop { Visible = true, Placement = BackToTopPlacement.BottomLeft, Size = ControlSize.Small };
                    new BackToTop { Visible = true, Placement = BackToTopPlacement.BottomRight, Label = "Back to top" };
                    """),
            ],
            [
                new("ScrollController", "ScrollController?", "null", "Direct scroll controller observed with zero parent rebuilds and spring return."),
                new("ScrollOffset", "double", "0", "Manual vertical scroll position when ScrollController is null."),
                new("Threshold", "double", "200", "Offset above which the trigger appears."),
                new("ShowProgress / SmoothScroll", "bool", "false / true", "Circular accent scroll progress ring and spring smooth scroll-to-top."),
                new("Placement", "BackToTopPlacement", "BottomRight", "Corner anchor: BottomRight, BottomLeft, TopRight, TopLeft."),
                new("Label / Size", "string? / ControlSize", "null / Medium", "Optional text label and button scale."),
                new("OnScrollToTop", "Action?", "null", "Callback invoked when activated."),
            ]);

        map["cyclic-panel"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Seamless wrap-around spring carousel with swipe",
                    "Drag horizontally or click arrows to slide endlessly past the last item into the first with zero-rebuild spring physics and off-edge wrap buffers.",
                    _ => new Track2CyclicPanelHeroDemo(),
                    """
                    new CyclicPanel
                    {
                        VisibleItemCount = 3,
                        EnableSwipe = true,
                        AnimateTransitions = true,
                        Offset = offset,
                        OffsetChanged = i => offset = i,
                        Items = featureTiles,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Vertical cyclic slot strip",
                    "Switch Orientation = Vertical for endless schedule or notification rollers.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[360px]",
                        Children =
                        [
                            new CyclicPanel
                            {
                                Orientation = CyclicOrientation.Vertical,
                                VisibleItemCount = 3,
                                Spacing = 8f,
                                Items =
                                [
                                    MakeDemoTile("09:00 · Standup", "Engineering sync · Room 2B"),
                                    MakeDemoTile("11:00 · Design review", "OKLCH dark mode contrast"),
                                    MakeDemoTile("14:00 · Perf triage", "Frame budget < 4ms"),
                                    MakeDemoTile("16:30 · Release cut", "Tag v2.4.0-rc.2"),
                                ],
                            },
                        ],
                    },
                    """
                    new CyclicPanel
                    {
                        Orientation = CyclicOrientation.Vertical,
                        VisibleItemCount = 3,
                        Items = scheduleCards,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<Node>", "[]", "Nodes looped seamlessly without a seam."),
                new("Orientation", "CyclicOrientation", "Horizontal", "Horizontal or Vertical layout direction."),
                new("VisibleItemCount", "int", "3", "Number of simultaneously visible slots."),
                new("Offset / OffsetChanged", "int? / Action<int>?", "0 / null", "Controlled starting slot index."),
                new("EnableSwipe / AnimateTransitions", "bool", "true / true", "Zero-rebuild pointer drag/flick and spring slide transitions."),
                new("ShowControls", "bool", "true", "Shows previous/next wrap controls."),
            ]);

        map["full-screen-panel"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "FLIP morph expandable analytics stage",
                    "Click Full screen to morph smoothly from the inline card into the viewport overlay or blurred backdrop stage; press Escape to restore.",
                    _ => new Track2FullScreenPanelHeroDemo(),
                    """
                    new FullScreenPanel
                    {
                        Title = "Cluster Telemetry Canvas",
                        Mode = FullScreenMode.Overlay,
                        IsFullScreen = expanded,
                        FullScreenChanged = v => expanded = v,
                        ExitOnEscape = true,
                        Children = [canvasContent],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Viewport mode container",
                    "Use FullScreenMode.Viewport to expand inside a framed viewport overlay with blurred backdrop scrim.",
                    _ => new FullScreenPanel
                    {
                        Title = "SQL Query Inspector",
                        Mode = FullScreenMode.Viewport,
                        Class = "w-full max-w-[560px]",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-3",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "rounded-control border border-border-subtle bg-surface-muted/60 p-3 font-mono text-xs leading-relaxed text-foreground",
                                        Children =
                                        [
                                            new UIText("SELECT region, percentile_cont(0.99) WITHIN GROUP (ORDER BY latency_ms) AS p99_ms"),
                                            new UIText("FROM edge_requests WHERE created_at > now() - interval '1 hour'"),
                                            new UIText("GROUP BY region ORDER BY p99_ms DESC;"),
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "flex flex-wrap items-center justify-between gap-2 text-[11px] text-secondary",
                                        Children =
                                        [
                                            new UIText("3 regions · 412,840 rows scanned"),
                                            new UIText("Execution time: 18.4 ms") { Class = "font-mono text-muted" },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new FullScreenPanel { Title = "SQL Query Inspector", Mode = FullScreenMode.Viewport, Children = [queryNode] };
                    """),
            ],
            [
                new("Title", "string?", "null", "Header label shown beside the full-screen toggle."),
                new("IsFullScreen / FullScreenChanged", "bool? / Action<bool>?", "false / null", "Controlled expansion state."),
                new("Mode", "FullScreenMode", "Overlay", "Overlay or Viewport presentation mode."),
                new("ExitOnEscape", "bool", "true", "Restores inline layout when pressing Escape."),
            ]);

        map["sticky"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live scrollable pinned section headers",
                    "Scroll the release feed to watch Sticky headers pin automatically with frosted backdrop blur, elevation shadow, and zero rebuilds between crossings.",
                    _ => new Track2StickyHeroDemo(),
                    """
                    new Sticky
                    {
                        Edge = StickyEdge.Top,
                        ScrollController = scroller,
                        ElevateWhenStuck = true,
                        Children = [headerBar],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Bottom sticky save bar",
                    "Pin form save/discard actions to the bottom edge using StickyEdge.Bottom.",
                    toasts => new Div
                    {
                        Class = "flex w-full max-w-[520px] flex-col gap-3 rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new UIText("Workspace billing settings · 3 unsaved changes") { Class = "text-xs text-secondary" },
                            new Sticky
                            {
                                Edge = StickyEdge.Bottom,
                                IsStuck = true,
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center justify-between px-3 py-2",
                                        Children =
                                        [
                                            new UIText("Unsaved edits") { Class = "text-xs font-medium text-foreground" },
                                            new ArcButton
                                            {
                                                Size = ControlSize.Small,
                                                OnClick = _ => toasts.Show("Saved", "Workspace settings updated", ToastTone.Success, 1600),
                                                Children = [new UIText("Save changes")],
                                            },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Sticky { Edge = StickyEdge.Bottom, IsStuck = true, Children = [saveActionBar] };
                    """),
            ],
            [
                new("Edge", "StickyEdge", "Top", "Edge to stick against: Top or Bottom."),
                new("Offset", "float", "0", "Pin offset in logical pixels."),
                new("ScrollController / AutoObserveScroll", "ScrollController? / bool", "null / true", "Observes scroll container to detect stuck state with zero idle rebuilds."),
                new("IsStuck / ElevateWhenStuck", "bool", "false / true", "Applies frosted surface blur & shadow while pinned."),
                new("StuckChanged", "Action<bool>?", "null", "Raised when automatic stuck state flips."),
                new("Enabled", "bool", "true", "Temporarily disables sticky behavior when false."),
            ]);

        map["tile-panel"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Dense bento dashboard with 2D FLIP spring reflow",
                    "Switch column counts, toggle dense packing, or shuffle tiles to watch multi-span bento cards glide smoothly into place without gaps.",
                    _ => new Track2TilePanelHeroDemo(),
                    """
                    new TilePanel
                    {
                        Columns = 4,
                        RowHeight = 76f,
                        Dense = true,
                        AnimateLayout = true,
                        Tiles =
                        [
                            new("hero", heroTile, ColumnSpan: 2, RowSpan: 2),
                            new("cpu", cpuTile),
                            new("mem", memTile),
                            new("net", netTile, ColumnSpan: 2),
                        ],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact 3-column command tiles",
                    "Pair smaller RowHeight and Gap for start-screen shortcut launchers.",
                    _ => new TilePanel
                    {
                        Columns = 3,
                        RowHeight = 68f,
                        Gap = 10f,
                        Class = "w-full max-w-[540px]",
                        Tiles =
                        [
                            new("docs", MakeDemoTile("Documentation", "71 guides & API specs"), ColumnSpan: 2),
                            new("theme", MakeDemoTile("OKLCH Theme", "Light · Dark · Pixel")),
                            new("charts", MakeDemoTile("Charts", "10 interactive plots")),
                            new("deploy", MakeDemoTile("Deployments", "3 regions healthy"), ColumnSpan: 2),
                        ],
                    },
                    """
                    new TilePanel { Columns = 3, RowHeight = 68f, Gap = 10f, Tiles = shortcutTiles };
                    """),
            ],
            [
                new("Columns", "int", "4", "Total grid columns."),
                new("RowHeight / Gap", "float", "104 / 12", "Base row height and inter-tile gap in logical pixels."),
                new("Dense / AnimateLayout", "bool", "true / true", "Dense hole-free packing and zero-rebuild 2D FLIP spring reflow."),
                new("Tiles", "IReadOnlyList<TileItem>?", "null", "Tiles with ColumnSpan and RowSpan."),
            ]);

        map["waterfall-panel"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Shortest-column masonry with 2D FLIP spring reflow",
                    "Variable-height cards balance into the shortest column and glide smoothly on 2D springs when changing columns, shuffling, or inserting cards.",
                    _ => new Track2WaterfallPanelHeroDemo(),
                    """
                    new WaterfallPanel
                    {
                        Columns = 3,
                        Gap = 12f,
                        AnimateLayout = true,
                        Items = masonryCards,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact 2-column editorial notes",
                    "Ideal for release notes, testimonials, or design inspiration boards.",
                    _ => new WaterfallPanel
                    {
                        Columns = 2,
                        Gap = 10f,
                        Class = "w-full max-w-[520px]",
                        Items =
                        [
                            new("n1", MakeDemoTile("Spring tokens", "CSS linear() curves pre-baked from RK4 damped oscillators for zero-JS smoothness."), 118),
                            new("n2", MakeDemoTile("Zero reflection", "All components compile cleanly under .NET NativeAOT."), 84),
                            new("n3", MakeDemoTile("Accessibility", "Roving tabindex, ARIA roles, and high-contrast focus rings built into every primitive."), 126),
                            new("n4", MakeDemoTile("Theme ramps", "Perceptually uniform OKLCH lightness scales."), 86),
                        ],
                    },
                    """
                    new WaterfallPanel { Columns = 2, Gap = 10f, Items = noteCards };
                    """),
            ],
            [
                new("Columns / MinColumnWidth", "int / float?", "3 / null", "Column count or optional responsive minimum column width."),
                new("Gap", "float", "12", "Spacing between columns and stacked items."),
                new("AnimateLayout", "bool", "true", "Smooth 2D FLIP spring reflow with zero per-frame rebuilds."),
                new("Items", "IReadOnlyList<WaterfallItem>?", "null", "Items with EstimatedHeight hints for shortest-column balancing."),
            ]);

        map["arc-window"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Complete desktop application window chrome",
                    "Switch between Windows and macOS caption styles and test Minimize / Maximize / Restore state transitions live.",
                    toasts => new Track2ArcWindowHeroDemo { Toasts = toasts },
                    """
                    new ArcWindow
                    {
                        Title = "AwA.Arc Studio",
                        Subtitle = "MainWorkspace.slnx",
                        Icon = ArcIcons.Layers,
                        CaptionStyle = WindowCaptionStyle.MacOS,
                        Sidebar = sidebarNode,
                        StatusBar = statusNode,
                        Children = [workspaceView],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Minimal macOS document window",
                    "Omit Sidebar for clean single-document editors or preview windows.",
                    _ => new ArcWindow
                    {
                        Title = "DesignTokens.md",
                        Subtitle = "Edited",
                        Icon = ArcIcons.FileText,
                        CaptionStyle = WindowCaptionStyle.MacOS,
                        StatusBar = new UIText("Ln 42, Col 18 · Markdown · UTF-8") { Class = "text-[11px] text-muted" },
                        Class = "w-full max-w-[560px]",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-1.5 p-2",
                                Children =
                                [
                                    new UIText("# OKLCH Semantic Surface Tokens") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Every Arc surface derives contrast-checked ink, border, and elevation ramps automatically.") { Class = "text-xs text-secondary" },
                                ],
                            },
                        ],
                    },
                    """
                    new ArcWindow
                    {
                        Title = "DesignTokens.md",
                        CaptionStyle = WindowCaptionStyle.MacOS,
                        Children = [documentBody],
                    };
                    """),
            ],
            [
                new("Title / Subtitle / Icon", "string / string? / SvgDocument?", "\"Arc Window\"", "Title bar branding."),
                new("CaptionStyle", "WindowCaptionStyle", "Windows", "Windows icons or macOS traffic lights."),
                new("WindowState", "ArcWindowState?", "Normal", "Normal, Maximized, Minimized, or Closed."),
                new("TitleBarCenter / TitleBarActions", "Node? / NodeList?", "null", "Center search/tabs slot and trailing toolbar actions."),
                new("Sidebar / StatusBar", "Node? / Node?", "null", "Optional navigation sidebar and bottom status strip."),
            ]);

        map["title-bar"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Windows & macOS application title bars",
                    "Compose Icon, Title, Subtitle, CenterContent command bar, trailing Actions, and platform caption buttons.",
                    toasts => new Div
                    {
                        Class = "flex w-full max-w-[640px] flex-col gap-4",
                        Children =
                        [
                            new TitleBar
                            {
                                Title = "AwA.Arc Workbench",
                                Subtitle = "main · synced",
                                Icon = ArcIcons.Layers,
                                CaptionStyle = WindowCaptionStyle.Windows,
                                CenterContent = new Div
                                {
                                    Class = "rounded-full border border-border-subtle bg-surface-muted px-3 py-1 text-[11px] text-muted",
                                    Children = [new UIText("Search commands… ⌘K")],
                                },
                                Actions =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => toasts.Show("Synced", "Workspace up to date", ToastTone.Info, 1500),
                                        Children = [new UIText("Sync")],
                                    },
                                ],
                                OnMinimize = () => toasts.Show("TitleBar", "Minimize clicked", ToastTone.Info, 1400),
                                OnMaximizeRestore = () => toasts.Show("TitleBar", "Maximize toggled", ToastTone.Info, 1400),
                                OnClose = () => toasts.Show("TitleBar", "Close clicked", ToastTone.Warning, 1400),
                            },
                            new TitleBar
                            {
                                Title = "ReleaseNotes.md",
                                Subtitle = "Saved 2m ago",
                                Icon = ArcIcons.FileText,
                                CaptionStyle = WindowCaptionStyle.MacOS,
                                Compact = true,
                            },
                        ],
                    },
                    """
                    new TitleBar
                    {
                        Title = "AwA.Arc Workbench",
                        Subtitle = "main · synced",
                        Icon = ArcIcons.Layers,
                        CenterContent = commandPill,
                        CaptionStyle = WindowCaptionStyle.Windows,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Maximized & borderless tool headers",
                    "Toggle IsMaximized to switch the maximize glyph to restore, or hide caption buttons for embedded panels.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[600px] flex-col gap-3",
                        Children =
                        [
                            new TitleBar { Title = "Maximized Editor", Icon = ArcIcons.Code, IsMaximized = true },
                            new TitleBar { Title = "Embedded Inspector", Icon = ArcIcons.SlidersHorizontal, ShowCaptionButtons = false, Compact = true },
                        ],
                    },
                    """
                    new TitleBar { Title = "Maximized Editor", IsMaximized = true };
                    new TitleBar { Title = "Embedded Inspector", ShowCaptionButtons = false, Compact = true };
                    """),
            ],
            [
                new("Title / Subtitle / Icon", "string / string? / SvgDocument?", "\"\"", "Primary window identity."),
                new("CenterContent / Actions", "Node? / NodeList?", "null", "Custom center slot and trailing action controls."),
                new("CaptionStyle", "WindowCaptionStyle", "Windows", "Windows or MacOS button styling."),
                new("Compact / IsMaximized", "bool", "false", "Dense tool-window height and maximized glyph state."),
            ]);

        map["window-caption-buttons"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Windows & macOS caption clusters",
                    "Click Minimize, Maximize/Restore, or Close on either platform cluster to test live state and callback dispatch.",
                    toasts => new Track2WindowCaptionHeroDemo { Toasts = toasts },
                    """
                    new WindowCaptionButtons
                    {
                        StyleMode = WindowCaptionStyle.MacOS,
                        IsMaximized = maximized,
                        OnMinimize = () => HandleMinimize(),
                        OnMaximizeRestore = () => maximized = !maximized,
                        OnClose = () => HandleClose(),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Dialog & utility capability flags",
                    "Hide or disable individual buttons with CanMinimize, CanMaximize, and CanClose.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center gap-1.5",
                                Children =
                                [
                                    new WindowCaptionButtons { StyleMode = WindowCaptionStyle.Windows, CanMinimize = false, CanMaximize = false },
                                    new UIText("Modal dialog (Close only)") { Class = "text-[11px] text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center gap-1.5",
                                Children =
                                [
                                    new WindowCaptionButtons { StyleMode = WindowCaptionStyle.MacOS, CanMaximize = false },
                                    new UIText("Fixed-size tool window") { Class = "text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    """
                    new WindowCaptionButtons { StyleMode = WindowCaptionStyle.Windows, CanMinimize = false, CanMaximize = false };
                    """),
            ],
            [
                new("StyleMode", "WindowCaptionStyle", "Windows", "Windows icons or macOS traffic-light dots."),
                new("IsMaximized", "bool", "false", "Switches the maximize glyph to restore."),
                new("CanMinimize / CanMaximize / CanClose", "bool", "true", "Controls visibility/availability of each button."),
                new("OnMinimize / OnMaximizeRestore / OnClose", "Action?", "null", "Click callbacks for window actions."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 4. Cards, Expand, Gestures & Media (5): MetricTicker, ExpandableContent, SwipeActions, CardStack, PageViewer
    // -------------------------------------------------------------------------

    private static void RegisterTrack2CardsExpandGesturesMedia(Dictionary<string, ComponentPageSpec> map)
    {
        map["metric-ticker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive KPI telemetry strip",
                    "Click any metric cell to inspect its detail, or optionally enable auto-rotation (off by default to avoid idle background timers).",
                    toasts => new Track2MetricTickerHeroDemo { Toasts = toasts },
                    """
                    new MetricTicker
                    {
                        Items =
                        [
                            new("arr", "ARR", "$4.82M", +12.4),
                            new("p99", "P99 Latency", "24ms", -8.1),
                            new("err", "Error Rate", "0.02%", -0.4),
                            new("dau", "Active Users", "84.2k", +5.7),
                        ],
                        OnItemClick = item => InspectMetric(item),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom delta labels",
                    "Override ChangeText when showing absolute point or basis-point deltas.",
                    _ => new MetricTicker
                    {
                        Items =
                        [
                            new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps"),
                            new("deploys", "Weekly deploys", "148", +18.0, "+22 vs last wk"),
                            new("cache", "Edge cache hit", "94.6%", +1.8, "+1.8 pts"),
                        ],
                        Class = "w-full max-w-[600px]",
                    },
                    """
                    new MetricTicker
                    {
                        Items = [new("uptime", "Global SLO", "99.99%", +0.02, "+2 bps")],
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<MetricTickerItem>", "[]", "KPI cells with Label, Value, Change, and optional ChangeText."),
                new("AutoRotate / IntervalMs", "bool / int", "false / 3000", "Optional automatic rotation interval."),
                new("PauseOnHover", "bool", "true", "Pauses rotation when hovered."),
                new("OnItemClick", "Action<MetricTickerItem>?", "null", "Invoked when a metric cell is clicked."),
            ]);

        map["expandable-content"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Release changelog disclosure with soft fade",
                    "Clamps arbitrary rich UI nodes to a fixed number of lines with a smooth bottom fade mask and Read more / Show less toggle.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[540px] rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new ExpandableContent
                            {
                                Lines = 3,
                                Content = new Div
                                {
                                    Class = "flex flex-col gap-2 text-sm text-secondary",
                                    Children =
                                    [
                                        new UIText("AwA.Arc v2.4 introduces 71 new parity components across forms, data tables, charts, and technical illustrations.") { Class = "font-medium text-foreground" },
                                        new UIText("• Unified OKLCH design tokens with automatic light, dark, and Sweetie-16 Pixel presets."),
                                        new UIText("• Zero-reflection NativeAOT compilation across every picker, tree table, and property grid."),
                                        new UIText("• Pure-managed SVG QR code encoder (ISO/IEC 18004) and linear-light GradientMesh exporter."),
                                        new UIText("• Spring-damped physical motion curves pre-baked into CSS linear() tokens with zero layout thrash."),
                                    ],
                                },
                            },
                        ],
                    },
                    """
                    new ExpandableContent
                    {
                        Lines = 3,
                        Content = releaseNotesNode,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom labels & fade disabled",
                    "Customize MoreLabel and LessLabel or turn off IsFadeEnabled for hard-clipped technical logs.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[540px] rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new ExpandableContent
                            {
                                Lines = 2,
                                IsFadeEnabled = false,
                                MoreLabel = "Show full specification",
                                LessLabel = "Collapse specification",
                                Content = new Div
                                {
                                    Class = "flex flex-col gap-1.5 font-mono text-xs text-secondary",
                                    Children =
                                    [
                                        new UIText("[00:01.12] Compiled 42 design token CSS variables"),
                                        new UIText("[00:01.48] Verified 0 layout cycles across 71 gallery pages"),
                                        new UIText("[00:02.05] Headless smoke suite passed (100% green)"),
                                        new UIText("[00:02.19] Artifact bundle ready for distribution"),
                                    ],
                                },
                            },
                        ],
                    },
                    """
                    new ExpandableContent
                    {
                        Lines = 2,
                        IsFadeEnabled = false,
                        MoreLabel = "Show full specification",
                        LessLabel = "Collapse specification",
                        Content = logNode,
                    };
                    """),
            ],
            [
                new("Content / Children", "Node? / NodeList?", "null", "Arbitrary UI content to clamp."),
                new("Lines / CollapsedHeight", "int / double?", "3 / null", "Collapsed line count or explicit height in pixels."),
                new("IsFadeEnabled", "bool", "true", "Applies a soft bottom gradient mask while collapsed."),
                new("MoreLabel / LessLabel", "string", "\"Read more\" / \"Show less\"", "Toggle button labels."),
                new("Expanded / ExpandedChanged", "bool? / Action<bool>?", "false / null", "Controlled disclosure state."),
            ]);

        map["swipe-actions"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive inbox with coordinated swipe rows",
                    "Swipe rows horizontally or click the ellipsis menu to Pin, Archive, or Delete real inbox threads with live feedback and restore.",
                    toasts => new Track2SwipeActionsInboxDemo { Toasts = toasts },
                    """
                    new SwipeActions
                    {
                        LeadingActions = [new("pin", "Pin", ArcIcons.Pin, SwipeActionTone.Accent)],
                        TrailingActions =
                        [
                            new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                            new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                        ],
                        Items = inboxRows,
                        OnActionInvoked = (id, action) => HandleAction(id, action),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Resting-open standalone SwipeActionsRow",
                    "Set DefaultOpenSide = Trailing on SwipeActionsRow to preview revealed trailing actions immediately.",
                    toasts => new Div
                    {
                        Class = "w-full max-w-[520px]",
                        Children =
                        [
                            new SwipeActionsRow
                            {
                                Label = "Billing invoice #4821",
                                DefaultOpenSide = SwipeActionSide.Trailing,
                                LeadingActions = [new("star", "Star", ArcIcons.Star, SwipeActionTone.Warning)],
                                TrailingActions =
                                [
                                    new("snooze", "Snooze", ArcIcons.Clock, SwipeActionTone.Accent),
                                    new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                                ],
                                OnActionInvoked = a => toasts.Show("Row action", a.Label, ToastTone.Info, 1500),
                                Content = new Div
                                {
                                    Class = "flex items-center justify-between gap-3 py-1",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-col",
                                            Children =
                                            [
                                                new UIText("Invoice #4821 — Annual Pro Renewal") { Class = "text-sm font-medium text-foreground" },
                                                new UIText("Due Dec 15 · $2,760.00") { Class = "text-xs text-secondary" },
                                            ],
                                        },
                                        new Badge { Variant = BadgeVariant.Default, Children = [new UIText("Open")] },
                                    ],
                                },
                            },
                        ],
                    },
                    """
                    new SwipeActionsRow
                    {
                        DefaultOpenSide = SwipeActionSide.Trailing,
                        TrailingActions = [new("snooze", "Snooze"), new("delete", "Delete", Tone: SwipeActionTone.Danger)],
                        Content = rowContent,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<SwipeActionsItem>", "[]", "Coordinated swipeable rows (opening one closes siblings)."),
                new("LeadingActions / TrailingActions", "IReadOnlyList<SwipeAction>", "[]", "Actions revealed on left or right swipe."),
                new("OnActionInvoked", "Action<string, SwipeAction>?", "null", "Called with (itemId, action) when invoked."),
            ]);

        map["card-stack"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive design review deck",
                    "Drag the top card left or right, or click Pass, Undo, and Keep to triage proposals with live kept/passed tallies.",
                    toasts => new Track2CardStackHeroDemo { Toasts = toasts },
                    """
                    new CardStack
                    {
                        Items = proposalCards,
                        OnDecided = (card, decision) => Record(card, decision),
                        OnDecisionUndone = (card, _) => Undo(card),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom shortlist labels",
                    "Customize LeftLabel, RightLabel, and EmptyTitle for recruiting shortlists or pull-request triage.",
                    toasts => new CardStack
                    {
                        LeftLabel = "Skip",
                        RightLabel = "Shortlist",
                        EmptyTitle = "All candidates reviewed",
                        OnDecided = (item, dec) => toasts.Show(dec == CardDecision.Right ? "Shortlisted" : "Skipped", item.Title, dec == CardDecision.Right ? ToastTone.Success : ToastTone.Info, 1500),
                        Items =
                        [
                            new("pr1", "PR #842 · Virtualized TreeTable", "Reduces 10k-row mount time from 180ms to 11ms.", Badge: "Performance"),
                            new("pr2", "PR #847 · OKLCH High-Contrast Preset", "WCAG AAA foreground tokens across all inputs.", Badge: "A11y"),
                            new("pr3", "PR #851 · SVG QR Finder Shapes", "Adds Circle and Rounded corner finder geometry.", Badge: "Graphics"),
                        ],
                    },
                    """
                    new CardStack
                    {
                        LeftLabel = "Skip",
                        RightLabel = "Shortlist",
                        EmptyTitle = "All candidates reviewed",
                        Items = prCards,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<CardStackItem>", "[]", "Ordered cards with Title, Subtitle, Badge, and optional custom Content."),
                new("LeftLabel / RightLabel", "string", "\"Pass\" / \"Keep\"", "Decision button labels."),
                new("OnDecided / OnDecisionUndone / OnReset", "Action<...>?", "null", "Lifecycle callbacks for triage decisions."),
                new("ShowControls", "bool", "true", "Renders Pass, Undo, and Keep buttons below the stack."),
            ]);

        map["page-viewer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Multi-page architecture document viewer",
                    "Inspect formatted document pages with pagination, zoom (25%–400%), Single/Continuous layout, and Select/Pan interaction modes.",
                    _ => new Track2PageViewerHeroDemo(),
                    """
                    new PageViewer
                    {
                        ViewportHeight = 320f,
                        Pages = documentPages,
                        CurrentPageChanged = p => activePage = p,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Continuous scroll & Fit-Width mode",
                    "Default to PageLayoutMode.Continuous and PageFitMode.Width for long-form specifications and reports.",
                    _ => new PageViewer
                    {
                        ViewportHeight = 250f,
                        DefaultLayoutMode = PageLayoutMode.Continuous,
                        DefaultFitMode = PageFitMode.Width,
                        Class = "w-full max-w-[580px]",
                        Pages =
                        [
                            MakeRichDocPage("s1", "Section 1 · Design Tokens", "Perceptual lightness steps in OKLCH keep dark and light contrast identical across every control surface."),
                            MakeRichDocPage("s2", "Section 2 · Spring Physics", "RK4-integrated spring curves (Smooth, Snappy, Morph) provide physical momentum without JS frame loops."),
                        ],
                    },
                    """
                    new PageViewer
                    {
                        DefaultLayoutMode = PageLayoutMode.Continuous,
                        DefaultFitMode = PageFitMode.Width,
                        Pages = specPages,
                    };
                    """),
            ],
            [
                new("Pages", "IReadOnlyList<PageViewerPage>", "[]", "Pages with Width, Height, Title, Content, or Bitmap Image."),
                new("CurrentPage / Zoom", "int? / double?", "0 / 1.0", "Controlled page index and zoom factor (0.25..4.0)."),
                new("LayoutMode / FitMode / InteractionMode", "Enums", "Single / None / Select", "Layout, fit-to-viewport, and pointer drag modes."),
                new("ViewportHeight", "float", "380", "Scrollable document viewport height in pixels."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 5. Menus, Messages, Navigation & Overlays (6): RadialMenu, CookieConsent, Toast, FluidTabControl, SplashScreen, HoverCardProfile
    // -------------------------------------------------------------------------

    private static void RegisterTrack2MenusMessagesNavigationOverlays(Dictionary<string, ComponentPageSpec> map)
    {
        map["radial-menu"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Centered canvas pie command ring",
                    "Click any radial sector to trigger a tool action, or toggle the central hub to collapse and reopen the ring.",
                    toasts => new Track2RadialMenuHeroDemo { Toasts = toasts },
                    """
                    new RadialMenu
                    {
                        CenterLabel = "Tools",
                        Radius = 108f,
                        Items = toolItems,
                        OnItemSelected = item => ActivateTool(item.Id),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact auto-closing menu with disabled slice",
                    "Set CloseOnSelect = true and smaller Radius = 86f for quick context actions.",
                    toasts => new Div
                    {
                        Class = "flex min-h-[220px] w-full items-center justify-center",
                        Children =
                        [
                            new RadialMenu
                            {
                                CenterLabel = "Quick",
                                Radius = 86f,
                                CloseOnSelect = true,
                                OnItemSelected = item => toasts.Show("Quick action", item.Label, item.Danger ? ToastTone.Danger : ToastTone.Info, 1500),
                                Items =
                                [
                                    new("dup", "Duplicate", ArcIcons.Copy),
                                    new("lock", "Locked", ArcIcons.Lock, Disabled: true),
                                    new("export", "Export", ArcIcons.Download),
                                    new("del", "Delete", ArcIcons.Trash2, Danger: true),
                                ],
                            },
                        ],
                    },
                    """
                    new RadialMenu
                    {
                        CenterLabel = "Quick",
                        Radius = 86f,
                        CloseOnSelect = true,
                        Items = quickItems,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<RadialMenuItem>", "[]", "Radial slices with Label, Icon, Disabled, and Danger flags."),
                new("Radius", "float", "104", "Outer ring radius in logical pixels."),
                new("CenterLabel", "string", "\"Menu\"", "Central hub caption."),
                new("Open / CloseOnSelect", "bool? / bool", "true / false", "Controls open state and auto-close after activation."),
            ]);

        map["cookie-consent"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive privacy consent & category preferences",
                    "Click Accept all, Reject optional, or Customize to toggle per-category switches and observe the saved consent dictionary.",
                    toasts => new Track2CookieConsentHeroDemo { Toasts = toasts },
                    """
                    new CookieConsent
                    {
                        Categories = privacyCategories,
                        OnConsentSaved = prefs => SaveConsent(prefs),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact compliance banner",
                    "Customize Title, Description, and button labels for minimal two-category deployments.",
                    toasts => new CookieConsent
                    {
                        Title = "Telemetry preferences",
                        Description = "Essential storage is always on. Optional crash diagnostics help improve reliability.",
                        AcceptAllLabel = "Allow diagnostics",
                        RejectOptionalLabel = "Essential only",
                        Categories =
                        [
                            new("essential", "Essential", "Session security and theme preferences.", Required: true, DefaultEnabled: true),
                            new("diagnostics", "Crash diagnostics", "Anonymized stack traces and frame timings.", Required: false, DefaultEnabled: true),
                        ],
                        OnConsentSaved = prefs => toasts.Show("Preferences saved", $"{prefs.Count(kv => kv.Value)} enabled", ToastTone.Success, 1600),
                        Class = "w-full max-w-[540px]",
                    },
                    """
                    new CookieConsent
                    {
                        Title = "Telemetry preferences",
                        AcceptAllLabel = "Allow diagnostics",
                        RejectOptionalLabel = "Essential only",
                        Categories = categories,
                    };
                    """),
            ],
            [
                new("Title / Description", "string", "Default copy", "Consent banner heading and explanation."),
                new("Categories", "IReadOnlyList<CookieConsentCategory>", "DefaultCategories", "Configurable privacy categories (Required categories stay locked on)."),
                new("OnConsentSaved", "Action<IReadOnlyDictionary<string, bool>>?", "null", "Raised with final category selections."),
                new("Open / OpenChanged", "bool? / Action<bool>?", "true / null", "Controls visibility of the consent card."),
            ]);

        var toastPlayground = new ComponentPlaygroundSpec(
            "Toast",
            [
                new PlaygroundKnob("Tone", PlaygroundKnobKind.Choice, "Success", Group: "Appearance", Choices: s_toastToneChoices),
                new PlaygroundKnob("Title", PlaygroundKnobKind.Text, "Deployment succeeded", Group: "Content", Presets: ["Deployment succeeded", "Rate limit warning", "Build failed"]),
                new PlaygroundKnob("Description", PlaygroundKnobKind.Text, "v2.4.0 is live across 3 edge regions.", Group: "Content", Presets: ["v2.4.0 is live across 3 edge regions.", "85% of hourly quota used."]),
                new PlaygroundKnob("ActionLabel", PlaygroundKnobKind.Text, "View logs", Group: "Actions", Presets: ["View logs", "Undo", ""]),
                new PlaygroundKnob("Dismissible", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            ],
            (values, toasts) =>
            {
                string toneName = GetKnobString(values, "Tone", "Success");
                var tone = toneName switch
                {
                    "Info" => ToastTone.Info,
                    "Success" => ToastTone.Success,
                    "Warning" => ToastTone.Warning,
                    "Danger" => ToastTone.Danger,
                    _ => ToastTone.Default,
                };
                string title = GetKnobString(values, "Title", "Deployment succeeded");
                string desc = GetKnobString(values, "Description", "v2.4.0 is live across 3 edge regions.");
                string action = GetKnobString(values, "ActionLabel", "View logs");
                bool dismissible = GetKnobBool(values, "Dismissible", true);

                return new Div
                {
                    Class = "flex w-full max-w-[400px] flex-col items-center gap-3",
                    Children =
                    [
                        new Toast
                        {
                            Title = title,
                            Description = desc,
                            Tone = tone,
                            ActionLabel = string.IsNullOrWhiteSpace(action) ? null : action,
                            OnAction = () => toasts.Show("Toast action", action, tone, 1500),
                            Dismissible = dismissible,
                            Class = "w-full",
                        },
                        new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => toasts.Show(title, desc, tone, 2500),
                            Children = [new UIText("Dispatch to live ToastStack")],
                        },
                    ],
                };
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Title", GetKnobString(values, "Title", "Deployment succeeded")),
                    ("Description", GetKnobString(values, "Description", "v2.4.0 is live across 3 edge regions.")),
                };
                string tone = GetKnobString(values, "Tone", "Success");
                if (tone != "Default") attrs.Add(("Tone", "ToastTone." + tone));
                string action = GetKnobString(values, "ActionLabel", "View logs");
                if (!string.IsNullOrWhiteSpace(action)) attrs.Add(("ActionLabel", action));
                if (!GetKnobBool(values, "Dismissible", true)) attrs.Add(("Dismissible", "false"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("Toast", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Title", "\"" + EscapeCSharp(GetKnobString(values, "Title", "Deployment succeeded")) + "\""),
                    ("Description", "\"" + EscapeCSharp(GetKnobString(values, "Description", "v2.4.0 is live across 3 edge regions.")) + "\""),
                };
                string tone = GetKnobString(values, "Tone", "Success");
                if (tone != "Default") props.Add(("Tone", "ToastTone." + tone));
                string action = GetKnobString(values, "ActionLabel", "View logs");
                if (!string.IsNullOrWhiteSpace(action)) props.Add(("ActionLabel", "\"" + EscapeCSharp(action) + "\""));
                if (!GetKnobBool(values, "Dismissible", true)) props.Add(("Dismissible", "false"));
                return FormatCSharpInitializer("Toast", props);
            });

        map["toast-card"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Use standalone Toast cards for inline previews or custom notification hosts alongside ToastStore.",
                    _ => new Toast { Title = "Deployment succeeded", Description = "v2.4.0 is live across 3 edge regions.", Tone = ToastTone.Success, ActionLabel = "View logs" },
                    "new Toast { Title = \"Deployment succeeded\", Description = \"v2.4.0 is live.\", Tone = ToastTone.Success, ActionLabel = \"View logs\" };",
                    IsHero: true,
                    Playground: toastPlayground),
                new ComponentDemoSection(
                    "All five semantic tones",
                    "Compare Default, Info, Success, Warning, and Danger cards stacked in a notification feed.",
                    toasts => new Div
                    {
                        Class = "flex w-full max-w-[420px] flex-col gap-2.5",
                        Children =
                        [
                            new Toast { Title = "Draft saved", Description = "Synced to local storage.", Tone = ToastTone.Default },
                            new Toast { Title = "New release available", Description = "AwA.Arc 2.4.1 includes 12 polish fixes.", Tone = ToastTone.Info, ActionLabel = "Changelog", OnAction = () => toasts.Show("Opened changelog", "v2.4.1", ToastTone.Info, 1500) },
                            new Toast { Title = "Build succeeded", Description = "0 warnings, 0 errors in 2.8s.", Tone = ToastTone.Success },
                            new Toast { Title = "Quota at 85%", Description = "Consider upgrading before end of month.", Tone = ToastTone.Warning },
                            new Toast { Title = "Webhook delivery failed", Description = "Endpoint returned HTTP 503.", Tone = ToastTone.Danger, ActionLabel = "Retry", OnAction = () => toasts.Show("Retrying", "Webhook queued", ToastTone.Info, 1500) },
                        ],
                    },
                    """
                    new Toast { Title = "Build succeeded", Tone = ToastTone.Success };
                    new Toast { Title = "Webhook delivery failed", Tone = ToastTone.Danger, ActionLabel = "Retry" };
                    """),
            ],
            [
                new("Title / Description", "string?", "null", "Toast heading and supporting body text."),
                new("Tone", "ToastTone", "Default", "Default, Info, Success, Warning, or Danger."),
                new("ActionLabel / OnAction", "string? / Action?", "null", "Optional inline action button."),
                new("Dismissible / OnDismiss", "bool / Action?", "true / null", "Shows close button and fires dismiss callback."),
            ]);

        var fluidTabsPlayground = new ComponentPlaygroundSpec(
            "FluidTabControl",
            [
                new PlaygroundKnob("Variant", PlaygroundKnobKind.Choice, "Pill", Group: "Appearance", Choices: s_fluidTabVariantChoices),
                new PlaygroundKnob("FullWidth", PlaygroundKnobKind.Switch, false, Group: "Layout"),
            ],
            (values, _) => new FluidTabControl
            {
                Variant = GetKnobString(values, "Variant", "Pill") == "Underline" ? FluidTabVariant.Underline : FluidTabVariant.Pill,
                FullWidth = GetKnobBool(values, "FullWidth", false),
                Class = "w-full max-w-[540px]",
                Items =
                [
                    new("overview", "Overview", MakeTabPanel("Cluster Overview", "All 12 edge nodes healthy · 99.99% uptime over last 30 days."), ArcIcons.Activity),
                    new("metrics", "Metrics", MakeTabPanel("Real-time Telemetry", "P50: 8.2ms · P95: 19.4ms · P99: 28.1ms · 14.2k req/s."), ArcIcons.ChartLine, Badge: "Live"),
                    new("webhooks", "Webhooks", MakeTabPanel("Outbound Events", "3 active signed webhook endpoints delivering JSON payloads."), ArcIcons.Zap, Badge: "3"),
                    new("billing", "Billing", MakeTabPanel("Enterprise Plan", "Managed by organization owner."), ArcIcons.Lock, Disabled: true),
                ],
            },
            values =>
            {
                var attrs = new List<(string, string)>();
                string variant = GetKnobString(values, "Variant", "Pill");
                if (variant != "Pill") attrs.Add(("Variant", "FluidTabVariant." + variant));
                if (GetKnobBool(values, "FullWidth", false)) attrs.Add(("FullWidth", "true"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("FluidTabControl", attrs);
            },
            values =>
            {
                var props = new List<(string, string)> { ("Items", "tabItems") };
                string variant = GetKnobString(values, "Variant", "Pill");
                if (variant != "Pill") props.Add(("Variant", "FluidTabVariant." + variant));
                if (GetKnobBool(values, "FullWidth", false)) props.Add(("FullWidth", "true"));
                return FormatCSharpInitializer("FluidTabControl", props);
            });

        map["fluid-tab-control"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Fluid pill or underline tab strip with BlurSwap panel transitions, badges, disabled tabs, and keyboard arrow navigation.",
                    _ => new FluidTabControl
                    {
                        Class = "w-full max-w-[540px]",
                        Items =
                        [
                            new("overview", "Overview", MakeTabPanel("Cluster Overview", "All 12 edge nodes healthy."), ArcIcons.Activity),
                            new("metrics", "Metrics", MakeTabPanel("Real-time Telemetry", "P99: 28.1ms · 14.2k req/s."), ArcIcons.ChartLine, Badge: "Live"),
                            new("settings", "Settings", MakeTabPanel("Workspace Settings", "Configure retention and alerts."), ArcIcons.Settings),
                        ],
                    },
                    "new FluidTabControl { Variant = FluidTabVariant.Pill, Items = tabItems };",
                    IsHero: true,
                    Playground: fluidTabsPlayground),
                new ComponentDemoSection(
                    "Full-width underline tabs",
                    "Use FluidTabVariant.Underline with FullWidth = true inside settings sheets and modal drawers.",
                    _ => new FluidTabControl
                    {
                        Variant = FluidTabVariant.Underline,
                        FullWidth = true,
                        Class = "w-full max-w-[520px]",
                        Items =
                        [
                            new("general", "General", MakeTabPanel("General Settings", "Workspace name, region, and default locale.")),
                            new("members", "Members", MakeTabPanel("Team Members", "14 active collaborators across 3 teams."), Badge: "14"),
                            new("security", "Security", MakeTabPanel("Security & SSO", "SAML 2.0 enforced with hardware passkeys.")),
                        ],
                    },
                    """
                    new FluidTabControl
                    {
                        Variant = FluidTabVariant.Underline,
                        FullWidth = true,
                        Items = settingsTabs,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<FluidTabItem>", "[]", "Tab headers, icons, badges, disabled state, and panel content."),
                new("ActiveId / DefaultActiveId", "string?", "first", "Controlled or initial active tab ID."),
                new("Variant", "FluidTabVariant", "Pill", "Pill or Underline indicator styling."),
                new("FullWidth", "bool", "false", "Stretches tabs equally across the header width."),
            ]);

        map["splash-screen"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive launch sequence",
                    "Step through startup milestones (0% → 35% → 72% → 100%) or switch to indeterminate mode with live status messages.",
                    _ => new Track2SplashScreenHeroDemo(),
                    """
                    new SplashScreen
                    {
                        Title = "AwA.Arc Workbench",
                        Subtitle = "Version 2.4.0",
                        StatusMessage = "Hydrating OKLCH theme ramps…",
                        Progress = 72,
                        Dismissible = true,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Indeterminate boot card",
                    "Pass Progress = null to display a continuous indeterminate progress bar when startup duration is unknown.",
                    _ => new SplashScreen
                    {
                        Title = "Arc Studio",
                        Subtitle = "NativeAOT Edition",
                        Icon = ArcIcons.Sparkles,
                        StatusMessage = "Connecting to workspace daemon…",
                        Progress = null,
                        Class = "w-full max-w-[420px]",
                    },
                    """
                    new SplashScreen
                    {
                        Title = "Arc Studio",
                        Subtitle = "NativeAOT Edition",
                        Icon = ArcIcons.Sparkles,
                        StatusMessage = "Connecting to workspace daemon…",
                    };
                    """),
            ],
            [
                new("Title / Subtitle / StatusMessage", "string?", "Defaults", "Brand title, version subtitle, and live phase status."),
                new("Progress", "double?", "null", "Determinate 0..100 progress, or indeterminate when null."),
                new("Fullscreen", "bool", "false", "Renders as a fixed viewport portal overlay."),
                new("Dismissible / Open", "bool / bool?", "false / true", "Optional manual dismiss button and controlled visibility."),
            ]);

        map["hover-card-profile"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Team directory profile cards",
                    "Rich collaborator cards with presence indicators, role badges, bios, metrics, and interactive Follow / Following toggles.",
                    toasts => new Track2HoverCardProfileHeroDemo { Toasts = toasts },
                    """
                    new HoverCardProfile
                    {
                        Name = "Ada Lovelace",
                        Handle = "@ada",
                        RoleBadge = "Maintainer",
                        Presence = PresenceStatus.Online,
                        Bio = "Designing deterministic spring motion and OKLCH systems.",
                        ActionLabel = "Follow",
                        Stats = [new("Repos", "42"), new("Followers", "3.8k")],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Triggered inside HoverCard",
                    "Hover or click an inline mention to reveal HoverCardProfile inside a floating HoverCard surface.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-2 text-sm text-secondary",
                        Children =
                        [
                            new UIText("Reviewed and approved by"),
                            new HoverCard
                            {
                                Children =
                                [
                                    new HoverCardTrigger
                                    {
                                        Children = [new Span("@ada") { Class = "cursor-pointer font-semibold text-accent underline underline-offset-4" }],
                                    },
                                    new HoverCardContent
                                    {
                                        Children =
                                        [
                                            new HoverCardProfile
                                            {
                                                Name = "Ada Lovelace",
                                                Handle = "@ada",
                                                RoleBadge = "Core",
                                                Presence = PresenceStatus.Online,
                                                Bio = "Maintainer of AwA.Arc motion and layout primitives.",
                                                Meta = "Zurich · Joined 2024",
                                                ActionLabel = "Follow",
                                                Stats = [new("Commits", "1.4k"), new("PRs", "318")],
                                            },
                                        ],
                                    },
                                ],
                            },
                            new UIText("in #arc-design."),
                        ],
                    },
                    """
                    new HoverCard
                    {
                        Trigger = new Span("@ada"),
                        Content = new HoverCardProfile { Name = "Ada Lovelace", Handle = "@ada", ActionLabel = "Follow" },
                    };
                    """),
            ],
            [
                new("Name / Handle / RoleBadge", "string / string?", "\"\"", "Primary profile identity header."),
                new("Presence", "PresenceStatus", "None", "Online, Away, Busy, Offline, or None."),
                new("Bio / Meta", "string?", "null", "Biography paragraph and subtle metadata line."),
                new("Stats", "IReadOnlyList<HoverCardProfileStat>?", "null", "Footer metric label/value pairs."),
                new("ActionLabel / Following", "string? / bool?", "null / false", "Interactive Follow toggle button."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 6. Text Effects & Illustrations (8): InViewTitle, SlotText, WaveText, Illustration, DataFlow, MultiRegionFailover, PaymentFlow, VectorSearch
    // -------------------------------------------------------------------------

    private static void RegisterTrack2TextEffectsAndIllustrations(Dictionary<string, ComponentPageSpec> map)
    {
        map["in-view-title"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive staggered word reveal",
                    "Adjust StaggerMs and click Replay reveal to watch each word animate in sequentially.",
                    _ => new Track2InViewTitleHeroDemo(),
                    """
                    new InViewTitle
                    {
                        Text = "Crafted for physical motion",
                        Level = 1,
                        StaggerMs = 55,
                        ReplayKey = replayCount,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Editorial heading levels (H1 – H3)",
                    "Use Level 1, 2, or 3 to match section hierarchy while sharing the same reveal rhythm.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-start gap-3",
                        Children =
                        [
                            new InViewTitle { Text = "Hero display headline (Level 1)", Level = 1, StaggerMs = 45 },
                            new InViewTitle { Text = "Section milestone heading (Level 2)", Level = 2, StaggerMs = 55 },
                            new InViewTitle { Text = "Compact card title (Level 3)", Level = 3, StaggerMs = 65 },
                        ],
                    },
                    """
                    new InViewTitle { Text = "Hero display headline", Level = 1 };
                    new InViewTitle { Text = "Section milestone heading", Level = 2 };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Heading text split and revealed word by word."),
                new("Level", "int", "2", "Heading typography level (1, 2, or 3)."),
                new("InView", "bool", "true", "Triggers reveal when entering view."),
                new("StaggerMs", "int", "55", "Delay in milliseconds between consecutive words."),
                new("ReplayKey", "int", "0", "Increment to replay the entrance animation."),
            ]);

        map["slot-text"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive odometer price & version reel",
                    "Click any preset or increment button to watch only changed digits spin smoothly like mechanical reels.",
                    _ => new Track2SlotTextHeroDemo(),
                    """
                    new SlotText
                    {
                        Text = formattedPrice,
                        RollSteps = 6,
                        Class = "text-3xl font-bold",
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Tabular metrics & release tags",
                    "Tabular = true prevents horizontal jitter when numerals update in dashboards.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-6",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("MRR") { Class = "text-[11px] uppercase tracking-wider text-muted" },
                                    new SlotText { Text = "$128,450", Tabular = true, Class = "text-xl font-semibold text-foreground" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("Release") { Class = "text-[11px] uppercase tracking-wider text-muted" },
                                    new SlotText { Text = "v2.4.0", Tabular = true, Class = "text-xl font-semibold text-accent" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("Latency") { Class = "text-[11px] uppercase tracking-wider text-muted" },
                                    new SlotText { Text = "18.4 ms", Tabular = true, Class = "text-xl font-semibold text-foreground" },
                                ],
                            },
                        ],
                    },
                    """
                    new SlotText { Text = "$128,450", Tabular = true, Class = "text-xl font-semibold" };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Target text or formatted numeric value."),
                new("RollSteps / StepDurationMs", "int", "6 / 40", "Intermediate roll frames and per-step timing."),
                new("Tabular", "bool", "true", "Uses tabular-nums to prevent layout shift."),
            ]);

        map["wave-text"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive kinetic wave typography",
                    "Tune Amplitude and toggle continuous animation vs hover-only ripple interaction.",
                    _ => new Track2WaveTextHeroDemo(),
                    """
                    new WaveText
                    {
                        Text = "Motion with weight",
                        Amplitude = 6.0,
                        Frequency = 0.55,
                        Interactive = true,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Subtle vs hover-only wave variants",
                    "Set Animated = false to keep display text calm at rest and ripple only on pointer hover.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-center gap-4",
                        Children =
                        [
                            new WaveText { Text = "Hover me to ripple", Amplitude = 7.0, Animated = false, Interactive = true, Class = "text-xl font-semibold" },
                            new WaveText { Text = "Gentle ambient wave", Amplitude = 3.0, Frequency = 0.35, Animated = true, Class = "text-base text-secondary" },
                        ],
                    },
                    """
                    new WaveText { Text = "Hover me to ripple", Amplitude = 7.0, Animated = false, Interactive = true };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Display copy split into animated glyph spans."),
                new("Amplitude", "double", "6.0", "Peak vertical displacement in pixels."),
                new("Frequency", "double", "0.55", "Phase step per glyph along the sine wave."),
                new("Animated / Interactive", "bool", "true / true", "Continuous motion and hover wave boost."),
            ]);

        map["illustration"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Custom PaintSurface architecture diagram",
                    "Reusable framed diagram canvas providing theme-reactive IllustrationPalette tokens, Play/Pause controls, and a custom OnPaint delegate.",
                    _ => new Track2IllustrationHeroDemo(),
                    """
                    new Illustration
                    {
                        Title = "Edge Request Pipeline",
                        Badge = "Custom OnPaint",
                        Caption = "Requests flow from Edge PoP → API Gateway → Cache → Primary DB.",
                        OnPaint = (ctx, bounds, phase, palette) => DrawPipeline(ctx, bounds, phase, palette),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Reduced-motion static diagram",
                    "Pass DefaultPlaying = false and ShowControls = false for calm static documentation illustrations.",
                    _ => new Illustration
                    {
                        Title = "Static Topology Snapshot",
                        Badge = "Paused",
                        Caption = "Zero active timers when DefaultPlaying is false.",
                        DefaultPlaying = false,
                        ShowControls = false,
                        CanvasHeight = 170f,
                    },
                    """
                    new Illustration
                    {
                        Title = "Static Topology Snapshot",
                        DefaultPlaying = false,
                        ShowControls = false,
                    };
                    """),
            ],
            [
                new("Title / Badge / Caption", "string?", "null", "Frame header title, status pill, and footer explanation."),
                new("CanvasWidth / CanvasHeight", "float", "560 / 220", "Logical canvas dimensions."),
                new("OnPaint", "Action<DrawingContext, Rect, float, IllustrationPalette>?", "null", "Custom drawing delegate invoked with phase [0..1) and active theme palette."),
                new("IsPlaying / DefaultPlaying / ShowControls", "bool", "true", "Playback control and Play/Pause button visibility."),
            ]);

        map["data-flow"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive event streaming pipeline",
                    "Switch traffic profiles to adjust EventsPerSecond and FilterRatio across Sources → Event Stream → Transform → Warehouse & Dashboards.",
                    _ => new Track2DataFlowHeroDemo(),
                    """
                    new DataFlow
                    {
                        EventsPerSecond = 24,
                        FilterRatio = 0.15,
                        Sources = customSources,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom sources (reduced motion)",
                    "Supply your own domain Sources and start paused with DefaultPlaying = false.",
                    _ => new DataFlow
                    {
                        Title = "Billing Telemetry Pipeline",
                        EventsPerSecond = 12,
                        FilterRatio = 0.08,
                        DefaultPlaying = false,
                        Sources =
                        [
                            new("Checkout API", "Stripe webhooks"),
                            new("Metering", "Usage counters"),
                            new("Invoicing", "Ledger events"),
                        ],
                    },
                    """
                    new DataFlow
                    {
                        Title = "Billing Telemetry Pipeline",
                        DefaultPlaying = false,
                        Sources = [new("Checkout API", "Stripe webhooks"), new("Metering", "Usage counters")],
                    };
                    """),
            ],
            [
                new("EventsPerSecond", "double", "18", "Ingestion rate reflected in the badge and pipeline throughput."),
                new("FilterRatio", "double", "0.14", "Fraction of records dropped at the transform stage."),
                new("Sources", "IReadOnlyList<DataFlowSource>?", "Default", "Custom upstream event sources."),
            ]);

        map["multi-region-failover"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Active-standby multi-region topology",
                    "Global load balancer shifts traffic to a standby region and promotes its replica on outage. Toggle automatic vs manual failover drills.",
                    toasts => new Track2MultiRegionHeroDemo { Toasts = toasts },
                    """
                    new MultiRegionFailover
                    {
                        Regions = ["us-east-1", "eu-central-1", "ap-northeast-1"],
                        IsAutomatic = true,
                        PrimaryRegionChanged = region => Log($"Primary: {region}"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Two-region manual drill (paused)",
                    "Configure two regions with IsAutomatic = false and DefaultPlaying = false for calm architecture docs.",
                    _ => new MultiRegionFailover
                    {
                        Title = "Dual-Region Active/Standby",
                        Regions = ["us-west-2", "eu-west-1"],
                        IsAutomatic = false,
                        DefaultPlaying = false,
                    },
                    """
                    new MultiRegionFailover
                    {
                        Regions = ["us-west-2", "eu-west-1"],
                        IsAutomatic = false,
                        DefaultPlaying = false,
                    };
                    """),
            ],
            [
                new("Regions", "IReadOnlyList<string>?", "3 regions", "Region labels displayed in the failover topology."),
                new("IsAutomatic", "bool", "true", "Automatically cycles through failover and recovery."),
                new("PrimaryRegionChanged", "Action<string>?", "null", "Notified whenever a standby region is promoted."),
            ]);

        map["payment-flow"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Card authorization & settlement simulator",
                    "Switch checkout amounts and trigger approved or declined payments to watch tokenization, authorization, and merchant balance update live.",
                    toasts => new Track2PaymentFlowHeroDemo { Toasts = toasts },
                    """
                    new PaymentFlow
                    {
                        Amount = 49.00m,
                        Currency = "$",
                        MerchantName = "Arc Studio",
                        OnPaymentCompleted = (outcome, amt) => Record(outcome, amt),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom merchant & EUR settlement",
                    "Customize Currency, Amount, CardLast4, and MerchantName (paused by default for low overhead).",
                    _ => new PaymentFlow
                    {
                        Amount = 128.50m,
                        Currency = "€",
                        MerchantName = "Nordic Craft GmbH",
                        CardLast4 = "8819",
                        DefaultPlaying = false,
                    },
                    """
                    new PaymentFlow
                    {
                        Amount = 128.50m,
                        Currency = "€",
                        MerchantName = "Nordic Craft GmbH",
                        CardLast4 = "8819",
                    };
                    """),
            ],
            [
                new("Amount / Currency", "decimal / string", "49.00 / \"$\"", "Transaction amount and currency prefix."),
                new("MerchantName / CardLast4", "string", "\"Arc Studio\" / \"4242\"", "Merchant payout label and masked card suffix."),
                new("OnPaymentCompleted", "Action<PaymentOutcome, decimal>?", "null", "Raised after an authorization succeeds or declines."),
            ]);

        map["vector-search"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Cosine similarity nearest neighbors",
                    "Adjust TopK (1, 3, or 5) and click queries to embed them into 2D vector space and inspect ranked cosine scores.",
                    _ => new Track2VectorSearchHeroDemo(),
                    """
                    new VectorSearch
                    {
                        TopK = 3,
                        OnResultsChanged = (query, results) => DisplayMatches(query, results),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom documentation corpus (paused)",
                    "Provide domain-specific Documents and sample Queries for product help-center search demos.",
                    _ => new VectorSearch
                    {
                        Title = "Arc Docs Vector Index",
                        TopK = 2,
                        DefaultPlaying = false,
                        Queries = ["spring animation curve", "oklch dark theme contrast", "native aot trimming"],
                        Documents =
                        [
                            new("Spring Physics Guide", "Motion", "spring damping curve linear animation"),
                            new("OKLCH Color Tokens", "Theming", "oklch contrast dark light theme palette"),
                            new("NativeAOT Deployment", "Runtime", "aot trimming reflection zero sourcegen"),
                            new("TreeTable Virtualization", "Data", "table rows hierarchy sort performance"),
                        ],
                    },
                    """
                    new VectorSearch
                    {
                        TopK = 2,
                        Queries = ["spring animation curve", "oklch dark theme contrast"],
                        Documents = docsCorpus,
                    };
                    """),
            ],
            [
                new("Documents", "IReadOnlyList<VectorSearchDocument>?", "DefaultDocuments", "Indexed corpus embedded in 2D similarity space."),
                new("Queries", "IReadOnlyList<string>?", "DefaultQueries", "Preset query chips selectable above the canvas."),
                new("TopK", "int", "3", "Number of nearest neighbors highlighted."),
                new("OnResultsChanged", "Action<string, IReadOnlyList<VectorSearchResult>>?", "null", "Raised with ranked similarity matches."),
            ]);
    }

    // -------------------------------------------------------------------------
    // Track 2 Shared Helpers & Interactive Demo Components
    // -------------------------------------------------------------------------

    private static Node MakeDemoTile(string title, string detail) => new Div
    {
        Class = "flex h-full w-full flex-col justify-between rounded-control border border-border bg-surface p-3 shadow-resting",
        Children =
        [
            new UIText(title) { Class = "text-xs font-semibold text-foreground" },
            new UIText(detail) { Class = "text-[11px] text-secondary" },
        ],
    };

    private static Node MakeTabPanel(string title, string body) => new Div
    {
        Class = "flex flex-col gap-1 rounded-panel border border-border-subtle bg-surface p-4",
        Children =
        [
            new UIText(title) { Class = "text-sm font-semibold text-foreground" },
            new UIText(body) { Class = "text-xs leading-relaxed text-secondary" },
        ],
    };

    private static PageViewerPage MakeRichDocPage(string id, string heading, string body) => new(
        id,
        heading,
        Width: 360f,
        Height: 210f,
        Content: new Div
        {
            Class = "flex h-full w-full flex-col justify-between p-5 text-left",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        new UIText("AWA.ARC SPECIFICATION") { Class = "text-[10px] font-semibold tracking-widest text-muted" },
                        new UIText(heading) { Class = "text-base font-semibold text-foreground" },
                        new UIText(body) { Class = "text-xs leading-relaxed text-secondary" },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between border-t border-border-subtle pt-2 text-[10px] text-muted",
                    Children = [new UIText("AwA.Arc v2.4"), new UIText(id.ToUpperInvariant())],
                },
            ],
        });

    private sealed partial class Track2TreeTableHeroDemo : Component
    {
        private static readonly TreeTableColumn[] s_cols =
        [
            new("name", "Path", Sortable: true),
            new("owner", "Owner", Sortable: true, Width: "110px"),
            new("files", "Files", AlignRight: true, Sortable: true, Width: "70px"),
            new("loc", "LOC", AlignRight: true, Sortable: true, Width: "84px"),
        ];

        private static readonly TreeTableRow[] s_rows =
        [
            new("src", new Dictionary<string, string> { ["name"] = "src/", ["owner"] = "Core Team", ["files"] = "184", ["loc"] = "42800" },
                Icon: ArcIcons.Folder, Badge: "3",
                Children:
                [
                    new("src-arc", new Dictionary<string, string> { ["name"] = "AwA.Arc", ["owner"] = "UI Systems", ["files"] = "112", ["loc"] = "26400" },
                        Icon: ArcIcons.Folder, Badge: "2",
                        Children:
                        [
                            new("src-inputs", new Dictionary<string, string> { ["name"] = "SpecialInputs/", ["owner"] = "Ada", ["files"] = "14", ["loc"] = "4920" }, Icon: ArcIcons.FileCode),
                            new("src-tables", new Dictionary<string, string> { ["name"] = "Tables/", ["owner"] = "Grace", ["files"] = "9", ["loc"] = "3680" }, Icon: ArcIcons.FileCode),
                        ]),
                    new("src-charts", new Dictionary<string, string> { ["name"] = "AwA.Arc.AdvancedCharts", ["owner"] = "Data Viz", ["files"] = "18", ["loc"] = "6150" }, Icon: ArcIcons.ChartBar),
                    new("src-qr", new Dictionary<string, string> { ["name"] = "AwA.Arc.QrCode", ["owner"] = "Graphics", ["files"] = "8", ["loc"] = "2410" }, Icon: ArcIcons.LayoutGrid),
                ]),
            new("tests", new Dictionary<string, string> { ["name"] = "tests/", ["owner"] = "Quality", ["files"] = "32", ["loc"] = "11400" },
                Icon: ArcIcons.ShieldCheck, Badge: "2",
                Children:
                [
                    new("t-core", new Dictionary<string, string> { ["name"] = "AwA.Arc.Tests", ["owner"] = "CI Bot", ["files"] = "24", ["loc"] = "8900" }, Icon: ArcIcons.Check),
                    new("t-track3", new Dictionary<string, string> { ["name"] = "AwA.Arc.Track3.Tests", ["owner"] = "CI Bot", ["files"] = "8", ["loc"] = "2500" }, Icon: ArcIcons.Check),
                ]),
        ];

        private readonly State<IReadOnlyList<string>> _expanded = new(["src", "src-arc"]);
        private readonly State<IReadOnlyList<string>> _selected = new(["src-inputs"]);
        private readonly State<string> _status = new("Click column headers to sort, expand folders, or select rows.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[660px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText($"{_selected.Value.Count} selected · {_expanded.Value.Count} branches expanded") { Class = "text-xs text-secondary" },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => _expanded.Value = ["src", "src-arc", "tests"],
                                        Children = [new UIText("Expand all")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => _expanded.Value = [],
                                        Children = [new UIText("Collapse all")],
                                    },
                                ],
                            },
                        ],
                    },
                    new TreeTable
                    {
                        Selectable = true,
                        Columns = s_cols,
                        Rows = s_rows,
                        ExpandedIds = _expanded.Value,
                        ExpandedIdsChanged = ids => _expanded.Value = ids,
                        SelectedIds = _selected.Value,
                        SelectedIdsChanged = ids => _selected.Value = ids,
                        OnRowActivated = row =>
                        {
                            string name = row.Cells.TryGetValue("name", out var n) ? n : row.Id;
                            _status.Value = $"Activated row: {name}";
                            Toasts?.Show("Opened", name, ToastTone.Info, 1500);
                        },
                    },
                    new UIText(_status.Value) { Class = "text-xs text-muted" },
                ],
            };
        }
    }

    private sealed partial class Track2ReorderableListHeroDemo : Component
    {
        private static readonly ReorderableListItem[] s_initial =
        [
            new("tokens", "OKLCH token pipeline", "Compile light, dark, and Pixel ramps", Badge: "P0", Icon: ArcIcons.Palette),
            new("springs", "Spring physics presets", "Smooth, Snappy, and Morph linear() curves", Badge: "P1", Icon: ArcIcons.Activity),
            new("a11y", "Accessibility & focus audit", "Keyboard navigation and ARIA attributes", Badge: "P1", Icon: ArcIcons.ShieldCheck),
            new("charts", "AdvancedCharts polish", "Beeswarm, Chord, and WindRose datasets", Badge: "P2", Icon: ArcIcons.ChartBar),
        ];

        private readonly State<IReadOnlyList<ReorderableListItem>> _items = new(s_initial);
        private readonly State<string> _lastMove = new("Use move arrows or drag handles to reprioritize.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[500px] flex-col gap-3",
                Children =
                [
                    new ReorderableList
                    {
                        AriaLabel = "Sprint priorities",
                        Items = _items.Value,
                        ItemsChanged = next => _items.Value = next,
                        OnReorder = (from, to) =>
                        {
                            _lastMove.Value = $"Moved slot #{from + 1} → #{to + 1}";
                            Toasts?.Show("Priority updated", _lastMove.Value, ToastTone.Info, 1400);
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs text-secondary",
                        Children =
                        [
                            new UIText(_lastMove.Value),
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ =>
                                {
                                    _items.Value = s_initial;
                                    _lastMove.Value = "Order reset to default.";
                                },
                                Children = [new UIText("Reset order")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2FilterToolbarTableDemo : Component
    {
        private sealed record IssueRow(string Id, string Title, string Status, string Priority, string Owner);

        private static readonly IssueRow[] s_issues =
        [
            new("ARC-101", "Add keyboard wrap to RadialMenu", "Open", "High", "Ada"),
            new("ARC-104", "Optimize TreeTable sort allocations", "Open", "Urgent", "Grace"),
            new("ARC-108", "Sync OKLCH Pixel dark shadows", "Closed", "Medium", "Maya"),
            new("ARC-112", "Add SVG export to QrCode", "Open", "High", "Alex"),
            new("ARC-115", "Document GradientMesh grain slider", "Closed", "Low", "Maya"),
            new("ARC-119", "Fix WindRose calm ring contrast", "Open", "Urgent", "Ada"),
        ];

        private static readonly FilterField[] s_fields =
        [
            new("status", "Status", [new("Open", "Open", "4"), new("Closed", "Closed", "2")], ArcIcons.CircleDot),
            new("priority", "Priority", [new("Urgent", "Urgent", "2"), new("High", "High", "2"), new("Medium", "Medium", "1"), new("Low", "Low", "1")], ArcIcons.Flag),
            new("owner", "Owner", [new("Ada", "Ada", "2"), new("Grace", "Grace", "1"), new("Maya", "Maya", "2"), new("Alex", "Alex", "1")], ArcIcons.User),
        ];

        private readonly State<IReadOnlyList<FilterChip>> _filters = new([new("status", "Status", "Open")]);
        private readonly State<string> _search = new("");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string q = _search.Value.Trim();
            var filtered = s_issues.Where(row =>
            {
                if (!string.IsNullOrEmpty(q)
                    && !row.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !row.Id.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !row.Owner.Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                foreach (var chip in _filters.Value)
                {
                    string val = chip.Value ?? "";
                    if (chip.Id == "status" && !string.Equals(row.Status, val, StringComparison.OrdinalIgnoreCase)) return false;
                    if (chip.Id == "priority" && !string.Equals(row.Priority, val, StringComparison.OrdinalIgnoreCase)) return false;
                    if (chip.Id == "owner" && !string.Equals(row.Owner, val, StringComparison.OrdinalIgnoreCase)) return false;
                }
                return true;
            }).ToArray();

            var rowsNode = new NodeList();
            if (filtered.Length == 0)
            {
                rowsNode.Add(new UIText("No issues match the current filters.") { Class = "px-3 py-6 text-center text-xs text-muted" });
            }
            else
            {
                foreach (var r in filtered)
                {
                    rowsNode.Add(new Div
                    {
                        Class = "grid grid-cols-[76px_minmax(0,1fr)_76px_76px_64px] items-center gap-2 border-t border-border-subtle px-3 py-2 text-xs",
                        Children =
                        [
                            new UIText(r.Id) { Class = "font-mono text-muted" },
                            new UIText(r.Title) { Class = "font-medium text-foreground truncate" },
                            new Badge { Key = r.Id + "-st", Variant = r.Status == "Open" ? BadgeVariant.Accent : BadgeVariant.Default, Children = [new UIText(r.Status)] },
                            new UIText(r.Priority) { Class = r.Priority == "Urgent" ? "font-semibold text-danger" : "text-secondary" },
                            new UIText(r.Owner) { Class = "text-secondary text-right" },
                        ],
                    });
                }
            }

            return new Div
            {
                Class = "flex w-full max-w-[660px] flex-col gap-3",
                Children =
                [
                    new FilterToolbar
                    {
                        Fields = s_fields,
                        ActiveFilters = _filters.Value,
                        FiltersChanged = next => _filters.Value = next,
                        SearchQuery = _search.Value,
                        SearchQueryChanged = v => _search.Value = v,
                        SearchPlaceholder = "Filter issues by ID, title, or owner...",
                    },
                    new Div
                    {
                        Class = "overflow-hidden rounded-panel border border-border-subtle bg-surface",
                        Children =
                        [
                            new Div
                            {
                                Class = "grid grid-cols-[76px_minmax(0,1fr)_76px_76px_64px] items-center gap-2 bg-surface-muted/60 px-3 py-1.5 text-[11px] font-semibold text-muted",
                                Children =
                                [
                                    new UIText("ID"),
                                    new UIText($"Title ({filtered.Length} / {s_issues.Length})"),
                                    new UIText("Status"),
                                    new UIText("Priority"),
                                    new UIText("Owner") { Class = "text-right" },
                                ],
                            },
                            new Div { Children = rowsNode },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2TextFilterBoxLiveDemo : Component
    {
        private static readonly string[] s_services =
        [
            "api-gateway",
            "auth-service",
            "billing-worker",
            "edge-gateway",
            "search-indexer",
            "telemetry-gateway",
        ];

        private readonly State<string> _value = new("gateway");
        private readonly State<TextFilterOperator> _op = new(TextFilterOperator.Contains);

        protected override Node Build()
        {
            string v = _value.Value;
            var matched = s_services.Where(s => string.IsNullOrEmpty(v) || _op.Value switch
            {
                TextFilterOperator.Equals => s.Equals(v, StringComparison.OrdinalIgnoreCase),
                TextFilterOperator.StartsWith => s.StartsWith(v, StringComparison.OrdinalIgnoreCase),
                TextFilterOperator.EndsWith => s.EndsWith(v, StringComparison.OrdinalIgnoreCase),
                TextFilterOperator.NotContains => !s.Contains(v, StringComparison.OrdinalIgnoreCase),
                _ => s.Contains(v, StringComparison.OrdinalIgnoreCase),
            }).ToArray();

            var chips = new NodeList();
            foreach (var svc in matched)
            {
                chips.Add(new Badge { Key = svc, Variant = BadgeVariant.Default, Children = [new UIText(svc)] });
            }
            if (matched.Length == 0)
            {
                chips.Add(new UIText("No matching services") { Class = "text-xs text-muted" });
            }

            return new Div
            {
                Class = "flex w-full max-w-[460px] flex-col gap-3",
                Children =
                [
                    new TextFilterBox
                    {
                        Label = "Service name",
                        Value = _value.Value,
                        ValueChanged = next => _value.Value = next,
                        Operator = _op.Value,
                        OperatorChanged = next => _op.Value = next,
                        Placeholder = "Type 'gateway', 'api', 'auth'...",
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5 rounded-control border border-border-subtle bg-surface p-2.5",
                        Children = chips,
                    },
                    new UIText($"Matched {matched.Length} of {s_services.Length} services ({_op.Value})") { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track2NumberFilterBoxLiveDemo : Component
    {
        private static readonly (string Route, double LatencyMs)[] s_routes =
        [
            ("/api/v1/health", 12),
            ("/api/v1/tokens", 28),
            ("/api/v1/docs/search", 64),
            ("/api/v1/charts/query", 118),
            ("/api/v1/export/pdf", 245),
            ("/api/v1/reports/rollup", 410),
        ];

        private readonly State<double?> _val = new(20);
        private readonly State<double?> _upper = new(150);
        private readonly State<NumberFilterOperator> _op = new(NumberFilterOperator.Between);

        protected override Node Build()
        {
            double lo = _val.Value ?? 0;
            double hi = _upper.Value ?? double.PositiveInfinity;
            var matched = s_routes.Where(r => _op.Value switch
            {
                NumberFilterOperator.Equals => Math.Abs(r.LatencyMs - lo) < 0.01,
                NumberFilterOperator.NotEquals => Math.Abs(r.LatencyMs - lo) >= 0.01,
                NumberFilterOperator.GreaterThan => r.LatencyMs > lo,
                NumberFilterOperator.GreaterThanOrEqual => r.LatencyMs >= lo,
                NumberFilterOperator.LessThan => r.LatencyMs < lo,
                NumberFilterOperator.LessThanOrEqual => r.LatencyMs <= lo,
                NumberFilterOperator.Between => r.LatencyMs >= lo && r.LatencyMs <= hi,
                _ => true,
            }).ToArray();

            var rows = new NodeList();
            foreach (var r in matched)
            {
                rows.Add(new Div
                {
                    Class = "flex items-center justify-between text-xs py-1 border-b border-border-subtle last:border-b-0",
                    Children =
                    [
                        new UIText(r.Route) { Class = "font-mono text-foreground" },
                        new UIText($"{r.LatencyMs:0} ms") { Class = "font-mono text-accent" },
                    ],
                });
            }
            if (matched.Length == 0)
            {
                rows.Add(new UIText("No endpoints fall in this range.") { Class = "py-2 text-xs text-muted" });
            }

            return new Div
            {
                Class = "flex w-full max-w-[480px] flex-col gap-3",
                Children =
                [
                    new NumberFilterBox
                    {
                        Label = "P95 latency",
                        Operator = _op.Value,
                        OperatorChanged = o => _op.Value = o,
                        Value = _val.Value,
                        ValueChanged = v => _val.Value = v,
                        UpperValue = _upper.Value,
                        UpperValueChanged = v => _upper.Value = v,
                        Unit = "ms",
                    },
                    new Div
                    {
                        Class = "rounded-control border border-border-subtle bg-surface px-3 py-1.5",
                        Children = rows,
                    },
                ],
            };
        }
    }

    private sealed partial class Track2PropertyGridLiveDemo : Component
    {
        private readonly State<string> _title = new("Arc Surface Card");
        private readonly State<bool> _visible = new(true);
        private readonly State<string> _align = new("Center");
        private readonly State<double> _radius = new(16);
        private readonly State<double> _padding = new(20);
        private readonly State<string> _accent = new("#3B82F6");

        protected override Node Build()
        {
            string alignClass = _align.Value switch
            {
                "Start" => "items-start text-left",
                "End" => "items-end text-right",
                _ => "items-center text-center",
            };

            return new Div
            {
                Class = "grid w-full max-w-[700px] grid-cols-1 lg:grid-cols-[minmax(0,1fr)_240px] gap-4 items-start",
                Children =
                [
                    new PropertyGrid
                    {
                        Title = "Card Inspector",
                        Items =
                        [
                            new("title", "Title", PropertyGridKind.Text, _title.Value, "General", "Heading displayed inside the preview card.", DefaultValue: "Arc Surface Card"),
                            new("visible", "Visible", PropertyGridKind.Boolean, _visible.Value, "General", "Controls whether the preview card is shown.", DefaultValue: true),
                            new("align", "Alignment", PropertyGridKind.Choice, _align.Value, "Layout", "Text and item alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
                            new("padding", "Padding", PropertyGridKind.Slider, _padding.Value, "Layout", "Inner spacing in pixels.", DefaultValue: 20.0, Min: 8, Max: 32, Step: 2, Unit: "px"),
                            new("radius", "Corner radius", PropertyGridKind.Number, _radius.Value, "Appearance", "Border radius in logical pixels.", DefaultValue: 16.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
                            new("accent", "Accent tint", PropertyGridKind.Color, _accent.Value, "Appearance", "Hex color applied to the accent bar.", DefaultValue: "#3B82F6"),
                        ],
                        PropertyChanged = (key, val) =>
                        {
                            switch (key)
                            {
                                case "title": _title.Value = val?.ToString() ?? ""; break;
                                case "visible": if (val is bool b) _visible.Value = b; break;
                                case "align": _align.Value = val?.ToString() ?? "Center"; break;
                                case "padding": if (val is not null) _padding.Value = Convert.ToDouble(val, CultureInfo.InvariantCulture); break;
                                case "radius": if (val is not null) _radius.Value = Convert.ToDouble(val, CultureInfo.InvariantCulture); break;
                                case "accent": _accent.Value = val?.ToString() ?? "#3B82F6"; break;
                            }
                        },
                    },
                    new Div
                    {
                        Class = "flex min-h-[220px] flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            _visible.Value
                                ? new Div
                                {
                                    Class = $"flex w-full flex-col gap-2 border border-border bg-surface-raised shadow-resting {alignClass}",
                                    Style = string.Create(CultureInfo.InvariantCulture, $"border-radius:{_radius.Value:0}px;padding:{_padding.Value:0}px;"),
                                    Children =
                                    [
                                        new Div { Class = "h-1.5 w-12 rounded-full", Style = $"background-color:{_accent.Value};" },
                                        new UIText(string.IsNullOrEmpty(_title.Value) ? "Untitled" : _title.Value) { Class = "text-sm font-semibold text-foreground" },
                                        new UIText($"r={_radius.Value:0}px · p={_padding.Value:0}px · {_align.Value}") { Class = "font-mono text-[11px] text-secondary" },
                                    ],
                                }
                                : new UIText("Hidden (Visible = false)") { Class = "text-xs text-muted" },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2ProgressRingInteractiveDemo : Component
    {
        private readonly State<double> _pct = new(64);

        protected override Node Build()
        {
            var tone = _pct.Value >= 100
                ? ProgressRingTone.Success
                : _pct.Value < 35
                    ? ProgressRingTone.Warning
                    : ProgressRingTone.Accent;

            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-6",
                        Children =
                        [
                            new ProgressRing { Value = _pct.Value, Tone = tone, Size = 72f, StrokeWidth = 6f, Label = "Live build" },
                            new ProgressRing { Value = 100, Tone = ProgressRingTone.Success, Label = "Tests" },
                            new ProgressRing { Value = 38, Tone = ProgressRingTone.Warning, Label = "Quota" },
                            new ProgressRing { Value = 18, Tone = ProgressRingTone.Danger, Label = "Disk" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => _pct.Value = Math.Max(0, _pct.Value - 15), Children = [new UIText("-15%")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => _pct.Value = Math.Min(100, _pct.Value + 15), Children = [new UIText("+15%")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Primary, OnClick = _ => _pct.Value = 100, Children = [new UIText("Complete")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _pct.Value = 20, Children = [new UIText("Reset")] },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2OnboardingChecklistHeroDemo : Component
    {
        private readonly State<IReadOnlyList<string>> _done = new(["theme"]);
        public ToastStore? Toasts { get; set; }

        private void Toggle(string id, bool completed)
        {
            var set = _done.Value.ToHashSet(StringComparer.Ordinal);
            if (completed) set.Add(id); else set.Remove(id);
            _done.Value = set.ToArray();
        }

        protected override Node Build()
        {
            return new OnboardingChecklist
            {
                Title = "Launch your Arc workspace",
                Subtitle = "Finish these 4 milestones to go live.",
                CompletedIds = _done.Value,
                StepToggled = Toggle,
                StepAction = step =>
                {
                    Toggle(step.Id, true);
                    Toasts?.Show("Step completed", step.Title, ToastTone.Success, 1800);
                },
                Steps =
                [
                    new("theme", "Configure OKLCH theme & accent", "Choose light/dark appearance and primary accent ramp.", EstimatedTime: "1 min"),
                    new("domain", "Connect custom domain", "Verify DNS records for docs.yourcompany.com.", ActionLabel: "Verify DNS", EstimatedTime: "2 min"),
                    new("invite", "Invite engineering collaborators", "Assign Maintainer or Reviewer roles.", ActionLabel: "Send invites", EstimatedTime: "1 min"),
                    new("deploy", "Publish production snapshot", "Build and deploy the standalone container bundle.", ActionLabel: "Deploy now", EstimatedTime: "3 min"),
                ],
                Class = "w-full max-w-[540px]",
            };
        }
    }

    private sealed partial class Track2OnboardingDismissibleDemo : Component
    {
        private readonly State<bool> _dismissed = new(false);
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            if (_dismissed.Value)
            {
                return new Div
                {
                    Class = "flex items-center gap-3 rounded-panel border border-border-subtle bg-surface px-4 py-3",
                    Children =
                    [
                        new UIText("Checklist dismissed.") { Class = "text-xs text-secondary" },
                        new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => _dismissed.Value = false, Children = [new UIText("Reopen guide")] },
                    ],
                };
            }

            return new OnboardingChecklist
            {
                Title = "Quick start checklist",
                Dismissible = true,
                OnDismiss = () =>
                {
                    _dismissed.Value = true;
                    Toasts?.Show("Guide hidden", "You can reopen it anytime.", ToastTone.Info, 1600);
                },
                Steps =
                [
                    new("pkg", "Install AwA.Arc NuGet package", Completed: true),
                    new("tokens", "Import design tokens stylesheet", Completed: true),
                    new("build", "Run NativeAOT publish check", ActionLabel: "Run check", EstimatedTime: "30s"),
                ],
                Class = "w-full max-w-[500px]",
            };
        }
    }

    private sealed partial class Track2LensRangeHeroDemo : Component
    {
        private static readonly double[] s_prices = [45, 79, 95, 115, 140, 165, 199, 229, 249, 289, 319, 349, 399, 449, 499];
        private readonly State<double> _start = new(100);
        private readonly State<double> _end = new(320);

        protected override Node Build()
        {
            int count = s_prices.Count(p => p >= _start.Value && p <= _end.Value);
            return new Div
            {
                Class = "flex w-full max-w-[520px] flex-col gap-3",
                Children =
                [
                    new LensRange
                    {
                        Label = "Hardware price filter",
                        Min = 0,
                        Max = 500,
                        Step = 10,
                        RangeStart = _start.Value,
                        RangeEnd = _end.Value,
                        RangeChanged = (a, b) => { _start.Value = a; _end.Value = b; },
                        ValueFormatter = v => "$" + v.ToString("0", CultureInfo.InvariantCulture),
                        Presets =
                        [
                            new("Budget", 0, 150),
                            new("Mid-range", 120, 320),
                            new("Flagship", 280, 500),
                        ],
                    },
                    new UIText($"Showing {count} of {s_prices.Length} devices between ${_start.Value:0} and ${_end.Value:0}")
                    {
                        Class = "text-xs text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class Track2RangeHistogramHeroDemo : Component
    {
        private static readonly double[] s_latencies =
        [
            12, 15, 18, 21, 24, 26, 29, 31, 34, 36, 38, 40, 41, 44, 45, 48, 50, 52, 54, 55,
            58, 59, 63, 66, 67, 72, 74, 79, 82, 88, 95, 102, 110, 118, 128, 136, 145, 160,
        ];

        private readonly State<double> _lo = new(30);
        private readonly State<double> _hi = new(95);

        protected override Node Build()
        {
            var inside = s_latencies.Where(x => x >= _lo.Value && x <= _hi.Value).ToArray();
            double avg = inside.Length > 0 ? inside.Average() : 0;

            return new Div
            {
                Class = "flex w-full max-w-[540px] flex-col gap-3",
                Children =
                [
                    new RangeHistogramSlider
                    {
                        Label = "API response latency (ms)",
                        Data = s_latencies,
                        LowerValue = _lo.Value,
                        UpperValue = _hi.Value,
                        RangeChanged = (a, b) => { _lo.Value = a; _hi.Value = b; },
                        Bins = 18,
                        ValueFormatter = v => v.ToString("0", CultureInfo.InvariantCulture) + " ms",
                    },
                    new UIText($"{inside.Length} / {s_latencies.Length} traces in [{_lo.Value:0}ms, {_hi.Value:0}ms] · mean {avg:0.0} ms")
                    {
                        Class = "text-xs text-secondary",
                    },
                ],
            };
        }
    }

    private sealed partial class Track2RulerSliderPlaygroundPreview : Component
    {
        private readonly State<double> _val = new(15);

        public double Min { get; set; } = -90;
        public double Max { get; set; } = 90;
        public int MajorEvery { get; set; } = 10;
        public string Unit { get; set; } = "°";
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            double clamped = Math.Clamp(_val.Value, Min, Math.Max(Min + 1, Max));
            return new Div
            {
                Class = "flex w-full max-w-[440px] flex-col items-center gap-3",
                Children =
                [
                    new RulerSlider
                    {
                        Label = "Camera tilt",
                        Min = Min,
                        Max = Math.Max(Min + 1, Max),
                        Step = 1,
                        MajorEvery = MajorEvery,
                        Value = clamped,
                        ValueChanged = v => _val.Value = v,
                        Unit = Unit,
                        Disabled = Disabled,
                        Class = "w-full",
                    },
                    new UIText($"Needle reading: {clamped:0}{Unit}") { Class = "font-mono text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track2BackToTopHeroDemo : Component
    {
        private readonly ScrollController _scroller = new();
        private readonly State<string> _style = new("progress");
        private bool _seededScroll;
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            bool progressMode = _style.Value == "progress";
            UseEffect(() =>
            {
                if (_seededScroll) return null;
                _seededScroll = true;
                Root?.RequestAfterLayout(() =>
                {
                    if (IsMounted) _scroller.JumpTo(0f, 340f);
                });
                return null;
            });

            var rows = new NodeList(12);
            for (int i = 1; i <= 12; i++)
            {
                rows.Add(new Div
                {
                    Key = "feed-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface-muted/35 px-3 py-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5",
                            Children =
                            [
                                new UIText($"Release milestone #{i:00}") { Class = "text-xs font-medium text-foreground" },
                                new UIText("Zero-rebuild ScrollController observation & spring return") { Class = "text-[11px] text-secondary" },
                            ],
                        },
                        new Badge { Variant = i % 3 == 0 ? BadgeVariant.Accent : BadgeVariant.Default, Children = [new UIText($"v2.{i}")] },
                    ],
                });
            }

            return new Div
            {
                Class = "flex w-full max-w-[540px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _style.Value,
                                ValueChanged = v => _style.Value = v,
                                Options = [new("progress", "Progress Ring"), new("pill", "Labeled Pill")],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _scroller.JumpTo(0f, 0f), Children = [new UIText("Top")] },
                                    new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _scroller.JumpTo(0f, 300f), Children = [new UIText("300px")] },
                                    new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _scroller.JumpTo(0f, 9999f), Children = [new UIText("Bottom")] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "relative h-56 w-full overflow-hidden rounded-panel border border-border-subtle bg-surface",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex h-full w-full flex-col gap-2 overflow-y-auto overscroll-contain p-3.5",
                                ScrollController = _scroller,
                                Children = rows,
                            },
                            new BackToTop
                            {
                                ScrollController = _scroller,
                                Threshold = 140,
                                ShowProgress = progressMode,
                                SmoothScroll = true,
                                Label = progressMode ? null : "Top",
                                OnScrollToTop = () => Toasts?.Show("Springing to top", "Zero-rebuild smooth scroll initiated", ToastTone.Info, 1500),
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2CyclicPanelHeroDemo : Component
    {
        private readonly State<int> _offset = new(0);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[580px] flex-col gap-3",
                Children =
                [
                    new CyclicPanel
                    {
                        VisibleItemCount = 3,
                        EnableSwipe = true,
                        AnimateTransitions = true,
                        Offset = _offset.Value,
                        OffsetChanged = i => _offset.Value = i,
                        Items =
                        [
                            MakeDemoTile("1 · OKLCH Ramps", "Perceptual contrast"),
                            MakeDemoTile("2 · Spring Curves", "RK4 linear() motion"),
                            MakeDemoTile("3 · NativeAOT", "Zero reflection"),
                            MakeDemoTile("4 · Charts", "10 interactive plots"),
                            MakeDemoTile("5 · QrCode", "ISO/IEC 18004 SVG"),
                            MakeDemoTile("6 · Pixel Theme", "Sweetie-16 retro"),
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs text-secondary",
                        Children =
                        [
                            new UIText($"Active leading slot: {_offset.Value} · drag or use arrows to loop seamlessly"),
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _offset.Value = 0, Children = [new UIText("Reset to 0")] },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2FullScreenPanelHeroDemo : Component
    {
        private readonly State<bool> _full = new(false);
        private readonly State<string> _range = new("1h");
        private readonly State<string> _mode = new("overlay");

        protected override Node Build()
        {
            (string rps, string p99, string nodes, string delta) = _range.Value switch
            {
                "15m" => ("15.8k req/s", "21.2 ms", "12 / 12", "+4.8% vs prev 15m"),
                "24h" => ("12.9k req/s", "27.4 ms", "12 / 12", "+11.2% vs yesterday"),
                _ => ("14.2k req/s", "24.6 ms", "12 / 12", "+6.1% vs prev hour"),
            };

            var mode = _mode.Value == "viewport" ? FullScreenMode.Viewport : FullScreenMode.Overlay;

            return new Div
            {
                Class = "flex w-full max-w-[580px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Presentation mode:") { Class = "text-xs text-secondary" },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _mode.Value,
                                ValueChanged = v => _mode.Value = v,
                                Options = [new("overlay", "Overlay"), new("viewport", "Viewport Scrim")],
                            },
                        ],
                    },
                    new FullScreenPanel
                    {
                        Title = "Cluster Telemetry Canvas",
                        Mode = mode,
                        IsFullScreen = _full.Value,
                        FullScreenChanged = v => _full.Value = v,
                        ExitOnEscape = true,
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-3.5",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-wrap items-center justify-between gap-2",
                                        Children =
                                        [
                                            new UIText(delta) { Class = "text-xs font-medium text-secondary" },
                                            new SegmentedControl
                                            {
                                                Size = ControlSize.Small,
                                                Value = _range.Value,
                                                ValueChanged = v => _range.Value = v,
                                                Options = [new("15m", "15m"), new("1h", "1h"), new("24h", "24h")],
                                            },
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "grid grid-cols-3 gap-3",
                                        Children =
                                        [
                                            MakeDemoTile("Throughput", rps),
                                            MakeDemoTile("P99 Latency", p99),
                                            MakeDemoTile("Active Nodes", nodes),
                                        ],
                                    },
                                    new Div
                                    {
                                        Class = "flex items-center justify-between rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2 text-xs text-secondary",
                                        Children =
                                        [
                                            new UIText("State is preserved while FLIP-morphing into full screen."),
                                            new UIText($"Window: {_range.Value}") { Class = "font-mono text-[11px] text-muted" },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    new UIText(_full.Value ? "Viewing in fullscreen overlay (press Esc to exit)." : "Click Full screen in the header to morph smoothly over the viewport.")
                    {
                        Class = "text-xs text-muted",
                    },
                ],
            };
        }
    }

    private sealed partial class Track2StickyHeroDemo : Component
    {
        private readonly ScrollController _scroller = new();
        private readonly State<bool> _decStuck = new(false);

        protected override Node Build()
        {
            Node MakeReleaseGroup(string key, string heading, bool showLiveBadge, string[] notes)
            {
                var items = new NodeList(notes.Length);
                for (int i = 0; i < notes.Length; i++)
                {
                    items.Add(new Div
                    {
                        Key = key + "-item-" + i.ToString(CultureInfo.InvariantCulture),
                        Class = "rounded-control border border-border-subtle/70 bg-surface-muted/30 px-3 py-2 text-xs text-secondary",
                        Children = [new UIText(notes[i])],
                    });
                }

                return new Div
                {
                    Key = key,
                    Class = "flex flex-col",
                    Children =
                    [
                        new Sticky
                        {
                            Edge = StickyEdge.Top,
                            Offset = 0,
                            ScrollController = _scroller,
                            ElevateWhenStuck = true,
                            StuckChanged = showLiveBadge ? s => _decStuck.Value = s : null,
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between px-4 py-2.5 text-xs font-semibold text-foreground",
                                    Children =
                                    [
                                        new UIText(heading),
                                        new Badge
                                        {
                                            Variant = showLiveBadge && _decStuck.Value ? BadgeVariant.Accent : BadgeVariant.Default,
                                            Children = [new UIText(showLiveBadge && _decStuck.Value ? "Pinned" : "Section")],
                                        },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2 px-4 py-3",
                            Children = items,
                        },
                    ],
                };
            }

            return new Div
            {
                Class = "flex w-full max-w-[540px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Scroll feed to auto-elevate pinned headers:") { Class = "text-xs text-secondary" },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _scroller.JumpTo(0f, 0f), Children = [new UIText("Top")] },
                                    new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _scroller.JumpTo(0f, 150f), Children = [new UIText("Mid")] },
                                    new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _scroller.JumpTo(0f, 360f), Children = [new UIText("Bottom")] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "h-56 overflow-y-auto overscroll-contain rounded-panel border border-border-subtle bg-surface",
                        ScrollController = _scroller,
                        Children =
                        [
                            MakeReleaseGroup("dec", "December 2026 Releases", true,
                            [
                                "• v2.5.0 — Zero-rebuild 2D FLIP spring engine for WaterfallPanel & TilePanel",
                                "• v2.4.6 — ScrollController auto-elevation for Sticky & BackToTop progress ring",
                                "• v2.4.2 — Imperative gliding tabs, Dock sashes, and Mobile gesture drags",
                            ]),
                            MakeReleaseGroup("nov", "November 2026 Releases", false,
                            [
                                "• v2.4.0 — Added 71 parity components and interactive playgrounds",
                                "• v2.3.8 — Improved TreeTable keyboard focus restoration",
                                "• v2.3.5 — Pure-managed GradientMesh PNG & CSS export",
                            ]),
                            MakeReleaseGroup("oct", "October 2026 Releases", false,
                            [
                                "• v2.3.0 — Dockable IDE workspace with floating cards & auto-hide flyouts",
                                "• v2.2.4 — Perceptually uniform OKLCH ramp tokens for light & dark themes",
                                "• v2.2.0 — NativeAOT reflection-free compilation across all 14 packages",
                            ]),
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2TilePanelHeroDemo : Component
    {
        private readonly State<string> _cols = new("4");
        private readonly State<bool> _dense = new(true);
        private readonly State<int> _orderVersion = new(0);

        protected override Node Build()
        {
            int cols = int.TryParse(_cols.Value, out int c) ? c : 4;
            int rot = _orderVersion.Value % 3;

            TileItem[] tiles = rot switch
            {
                1 =>
                [
                    new("cpu", MakeDemoTile("CPU Load", "24% avg")),
                    new("hero", MakeDemoTile("Global Revenue", "$4.82M ARR · +12.4% QoQ"), ColumnSpan: 2, RowSpan: 2),
                    new("net", MakeDemoTile("Edge Network", "1.48 Gbps · 240 PoPs"), ColumnSpan: 2),
                    new("mem", MakeDemoTile("Memory", "61% used")),
                    new("slo", MakeDemoTile("Uptime SLO", "99.99%")),
                ],
                2 =>
                [
                    new("net", MakeDemoTile("Edge Network", "1.48 Gbps · 240 PoPs"), ColumnSpan: 2),
                    new("mem", MakeDemoTile("Memory", "61% used")),
                    new("slo", MakeDemoTile("Uptime SLO", "99.99%")),
                    new("hero", MakeDemoTile("Global Revenue", "$4.82M ARR · +12.4% QoQ"), ColumnSpan: 2, RowSpan: 2),
                    new("cpu", MakeDemoTile("CPU Load", "24% avg")),
                ],
                _ =>
                [
                    new("hero", MakeDemoTile("Global Revenue", "$4.82M ARR · +12.4% QoQ"), ColumnSpan: 2, RowSpan: 2),
                    new("cpu", MakeDemoTile("CPU Load", "24% avg")),
                    new("mem", MakeDemoTile("Memory", "61% used")),
                    new("net", MakeDemoTile("Edge Network", "1.48 Gbps · 240 PoPs"), ColumnSpan: 2),
                    new("slo", MakeDemoTile("Uptime SLO", "99.99%")),
                ],
            };

            return new Div
            {
                Class = "flex w-full max-w-[620px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _cols.Value,
                                ValueChanged = v => _cols.Value = v,
                                Options = [new("3", "3 cols"), new("4", "4 cols"), new("5", "5 cols")],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = _dense.Value ? ButtonVariant.Secondary : ButtonVariant.Ghost,
                                        OnClick = _ => _dense.Value = !_dense.Value,
                                        Children = [new UIText(_dense.Value ? "Dense: On" : "Dense: Off")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Secondary,
                                        OnClick = _ => _orderVersion.Value = _orderVersion.Peek() + 1,
                                        Children = [new UIText("Shuffle")],
                                    },
                                ],
                            },
                        ],
                    },
                    new TilePanel
                    {
                        Columns = cols,
                        RowHeight = 76f,
                        Gap = 10f,
                        Dense = _dense.Value,
                        AnimateLayout = true,
                        Tiles = tiles,
                    },
                ],
            };
        }
    }

    private sealed partial class Track2WaterfallPanelHeroDemo : Component
    {
        private readonly State<string> _cols = new("3");
        private readonly State<int> _shuffle = new(0);
        private readonly State<int> _extraCount = new(0);

        private static readonly (string Key, string Title, string Desc, double Est)[] s_baseCards =
        [
            ("w1", "Motion Architecture", "Every spring transition is solved ahead of time into CSS linear() stops for zero-overhead smoothness.", 150),
            ("w2", "OKLCH", "Uniform contrast.", 78),
            ("w3", "TreeTable", "Hierarchy-preserving sorting with tri-state checkboxes.", 116),
            ("w4", "QrCode", "Versions 1–40 with Rounded and Dots modules.", 102),
            ("w5", "GradientMesh", "Pure-managed linear-light blending with film grain.", 128),
            ("w6", "Pixel Theme", "Sweetie-16 palette.", 82),
        ];

        protected override Node Build()
        {
            int cols = int.TryParse(_cols.Value, out int c) ? c : 3;
            int rot = _shuffle.Value;
            int extra = _extraCount.Value;

            var items = new List<WaterfallItem>(s_baseCards.Length + extra);
            for (int i = 0; i < s_baseCards.Length; i++)
            {
                var card = s_baseCards[(i + rot) % s_baseCards.Length];
                items.Add(new WaterfallItem(card.Key, MakeDemoTile(card.Title, card.Desc), card.Est));
            }
            for (int i = 0; i < extra; i++)
            {
                int n = i + 1;
                items.Add(new WaterfallItem(
                    "extra-" + n.ToString(CultureInfo.InvariantCulture),
                    MakeDemoTile($"Dynamic Card #{n}", n % 2 == 0 ? "Smoothly fades & slides into the shortest column." : "Zero per-frame VDOM rebuilds."),
                    n % 2 == 0 ? 118 : 88));
            }

            return new Div
            {
                Class = "flex w-full max-w-[640px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _cols.Value,
                                ValueChanged = v => _cols.Value = v,
                                Options = [new("2", "2 cols"), new("3", "3 cols"), new("4", "4 cols")],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Secondary,
                                        OnClick = _ => _shuffle.Value = _shuffle.Peek() + 1,
                                        Children = [new UIText("Shuffle")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => _extraCount.Value = (_extraCount.Peek() + 1) % 5,
                                        Children = [new UIText(extra == 4 ? "Reset cards" : "+ Add card")],
                                    },
                                ],
                            },
                        ],
                    },
                    new WaterfallPanel
                    {
                        Columns = cols,
                        Gap = 10f,
                        AnimateLayout = true,
                        Items = items,
                    },
                ],
            };
        }
    }

    private sealed partial class Track2ArcWindowHeroDemo : Component
    {
        private readonly State<string> _style = new("windows");
        private readonly State<ArcWindowState> _winState = new(ArcWindowState.Normal);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var captionStyle = _style.Value == "macos" ? WindowCaptionStyle.MacOS : WindowCaptionStyle.Windows;

            return new Div
            {
                Class = "flex w-full max-w-[660px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _style.Value,
                                ValueChanged = v => _style.Value = v,
                                Options = [new("windows", "Windows"), new("macos", "macOS")],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new UIText($"State: {_winState.Value}") { Class = "font-mono text-xs text-secondary" },
                                    _winState.Value != ArcWindowState.Normal
                                        ? new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _winState.Value = ArcWindowState.Normal, Children = [new UIText("Restore")] }
                                        : new Fragment([]),
                                ],
                            },
                        ],
                    },
                    new ArcWindow
                    {
                        Title = "AwA.Arc Studio",
                        Subtitle = "MainWorkspace.slnx",
                        Icon = ArcIcons.Layers,
                        CaptionStyle = captionStyle,
                        WindowState = _winState.Value,
                        WindowStateChanged = st =>
                        {
                            _winState.Value = st;
                            Toasts?.Show("Window state", st.ToString(), ToastTone.Info, 1400);
                        },
                        TitleBarCenter = new Div
                        {
                            Class = "rounded-full border border-border-subtle bg-surface-muted px-3 py-0.5 text-[11px] text-muted",
                            Children = [new UIText("AwA.Arc.Gallery · net11.0")],
                        },
                        Sidebar = new Div
                        {
                            Class = "flex flex-col gap-1.5 text-xs",
                            Children =
                            [
                                new UIText("EXPLORER") { Class = "text-[10px] font-semibold tracking-wider text-muted" },
                                new UIText("• DemosTrack1.cs") { Class = "text-secondary" },
                                new UIText("• DemosTrack2.cs") { Class = "font-medium text-accent" },
                                new UIText("• DemosTrack3.cs") { Class = "text-secondary" },
                            ],
                        },
                        StatusBar = new Div
                        {
                            Class = "flex w-full items-center justify-between text-[11px] text-muted",
                            Children = [new UIText("Ready · 0 warnings, 0 errors"), new UIText("UTF-8 · LF · net11.0")],
                        },
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-2 p-1",
                                Children =
                                [
                                    new UIText("Workspace Viewport") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Click the caption controls in the title bar to test Minimize, Maximize, and Close transitions.") { Class = "text-xs text-secondary" },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2WindowCaptionHeroDemo : Component
    {
        private readonly State<bool> _maximized = new(false);
        private readonly State<string> _lastAction = new("Click any caption control to test events.");

        public ToastStore? Toasts { get; set; }

        private void Fire(string label)
        {
            _lastAction.Value = $"Invoked: {label}";
            Toasts?.Show("Caption button", label, ToastTone.Info, 1400);
        }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-8",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center gap-2 rounded-panel border border-border-subtle bg-surface px-5 py-3",
                                Children =
                                [
                                    new WindowCaptionButtons
                                    {
                                        StyleMode = WindowCaptionStyle.Windows,
                                        IsMaximized = _maximized.Value,
                                        OnMinimize = () => Fire("Windows Minimize"),
                                        OnMaximizeRestore = () => { _maximized.Value = !_maximized.Value; Fire(_maximized.Value ? "Windows Maximize" : "Windows Restore"); },
                                        OnClose = () => Fire("Windows Close"),
                                    },
                                    new UIText("Windows 11") { Class = "text-[11px] text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center gap-2 rounded-panel border border-border-subtle bg-surface px-5 py-3",
                                Children =
                                [
                                    new WindowCaptionButtons
                                    {
                                        StyleMode = WindowCaptionStyle.MacOS,
                                        IsMaximized = _maximized.Value,
                                        OnMinimize = () => Fire("macOS Minimize"),
                                        OnMaximizeRestore = () => { _maximized.Value = !_maximized.Value; Fire(_maximized.Value ? "macOS Zoom" : "macOS Restore"); },
                                        OnClose = () => Fire("macOS Close"),
                                    },
                                    new UIText("macOS Traffic Lights") { Class = "text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    new UIText(_lastAction.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track2MetricTickerHeroDemo : Component
    {
        private readonly State<bool> _autoRotate = new(false);
        private readonly State<string> _selected = new("Click any metric cell to inspect.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[640px] flex-col gap-3",
                Children =
                [
                    new MetricTicker
                    {
                        AutoRotate = _autoRotate.Value,
                        IntervalMs = 2800,
                        OnItemClick = item =>
                        {
                            _selected.Value = $"{item.Label}: {item.Value} ({(item.Change >= 0 ? "+" : "")}{item.Change:0.0}%)";
                            Toasts?.Show(item.Label, item.Value, item.Change >= 0 ? ToastTone.Success : ToastTone.Warning, 1500);
                        },
                        Items =
                        [
                            new("arr", "ARR", "$4.82M", +12.4),
                            new("p99", "P99 Latency", "24ms", -8.1),
                            new("err", "Error Rate", "0.02%", -0.4),
                            new("dau", "Active Users", "84.2k", +5.7),
                            new("hit", "Cache Hit", "96.4%", +1.9),
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 text-xs text-secondary",
                        Children =
                        [
                            new UIText(_selected.Value),
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _autoRotate.Value = !_autoRotate.Value,
                                Children = [new UIText(_autoRotate.Value ? "Pause rotation" : "Enable auto-rotate")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2SwipeActionsInboxDemo : Component
    {
        private sealed record MailItem(string Id, string Sender, string Subject, string Preview, string Time, bool Pinned);

        private static readonly MailItem[] s_initial =
        [
            new("m1", "Maya Chen", "Release notes v2.4 — final copy", "All 71 gallery pages are ready for QA sign-off.", "10:24", true),
            new("m2", "Alex Rivera", "OKLCH dark surface tokens synced", "Contrast ratios verified across all inputs and overlays.", "09:15", false),
            new("m3", "CI Pipeline", "AwA.Arc.slnx · Build #482 passed", "0 warnings, 0 errors across net10.0 and net11.0.", "Yesterday", false),
            new("m4", "Priya Nair", "Quarterly roadmap review slides", "Attached metrics and adoption curves for Q1–Q4.", "Mon", false),
        ];

        private readonly State<IReadOnlyList<MailItem>> _mails = new(s_initial);
        private readonly State<string> _log = new("Swipe any row left/right or open its action menu.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var items = _mails.Value.Select(m => new SwipeActionsItem(
                m.Id,
                m.Subject,
                new Div
                {
                    Class = "flex w-full items-start justify-between gap-3 py-0.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 flex-col gap-0.5",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new UIText(m.Sender) { Class = "text-xs font-semibold text-foreground" },
                                        m.Pinned ? new Badge { Key = m.Id + "-pin", Variant = BadgeVariant.Accent, Children = [new UIText("Pinned")] } : new Fragment([]),
                                    ],
                                },
                                new UIText(m.Subject) { Class = "text-xs font-medium text-foreground truncate" },
                                new UIText(m.Preview) { Class = "text-[11px] text-secondary truncate" },
                            ],
                        },
                        new UIText(m.Time) { Class = "shrink-0 text-[11px] text-muted" },
                    ],
                })).ToArray();

            return new Div
            {
                Class = "flex w-full max-w-[560px] flex-col gap-3",
                Children =
                [
                    items.Length > 0
                        ? new SwipeActions
                        {
                            Label = "Inbox messages",
                            LeadingActions = [new("pin", "Pin", ArcIcons.Pin, SwipeActionTone.Accent)],
                            TrailingActions =
                            [
                                new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
                                new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
                            ],
                            Items = items,
                            OnActionInvoked = (id, action) =>
                            {
                                if (action.Id == "pin")
                                {
                                    _mails.Value = _mails.Value.Select(m => m.Id == id ? m with { Pinned = !m.Pinned } : m).ToArray();
                                    _log.Value = $"Toggled pin on {id}";
                                }
                                else
                                {
                                    _mails.Value = _mails.Value.Where(m => m.Id != id).ToArray();
                                    _log.Value = $"{action.Label}d thread {id}";
                                }
                                Toasts?.Show(action.Label, $"Thread {id}", action.Tone == SwipeActionTone.Danger ? ToastTone.Danger : ToastTone.Info, 1500);
                            },
                        }
                        : new Div
                        {
                            Class = "rounded-panel border border-border-subtle bg-surface p-6 text-center text-xs text-muted",
                            Children = [new UIText("Inbox zero! Click Restore to reload sample threads.")],
                        },
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs text-secondary",
                        Children =
                        [
                            new UIText(_log.Value),
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => { _mails.Value = s_initial; _log.Value = "Restored 4 threads."; }, Children = [new UIText("Restore inbox")] },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2CardStackHeroDemo : Component
    {
        private readonly State<int> _kept = new(0);
        private readonly State<int> _passed = new(0);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new CardStack
                    {
                        OnDecided = (item, dec) =>
                        {
                            if (dec == CardDecision.Right) _kept.Value++; else _passed.Value++;
                            Toasts?.Show(dec == CardDecision.Right ? "Kept" : "Passed", item.Title, dec == CardDecision.Right ? ToastTone.Success : ToastTone.Info, 1400);
                        },
                        OnDecisionUndone = (_, dec) =>
                        {
                            if (dec == CardDecision.Right) _kept.Value = Math.Max(0, _kept.Value - 1);
                            else _passed.Value = Math.Max(0, _passed.Value - 1);
                        },
                        OnReset = () => { _kept.Value = 0; _passed.Value = 0; },
                        Items =
                        [
                            new("c1", "Spring Physics Curves", "RK4 damped harmonic springs baked directly into CSS linear() tokens.", Badge: "Motion"),
                            new("c2", "OKLCH Contrast Ramps", "Perceptually uniform light, dark, and Pixel color palettes.", Badge: "Color"),
                            new("c3", "NativeAOT Zero-Reflection", "Every component compiles cleanly with zero runtime reflection.", Badge: "Runtime"),
                            new("c4", "Pure-Managed Vector QR", "ISO/IEC 18004 QR generator with SVG export and finder shapes.", Badge: "Graphics"),
                        ],
                    },
                    new UIText($"Kept: {_kept.Value} · Passed: {_passed.Value}") { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track2PageViewerHeroDemo : Component
    {
        private readonly State<int> _page = new(0);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[600px] flex-col gap-2",
                Children =
                [
                    new PageViewer
                    {
                        ViewportHeight = 300f,
                        CurrentPage = _page.Value,
                        CurrentPageChanged = p => _page.Value = p,
                        Pages =
                        [
                            MakeRichDocPage("p1", "1. System Architecture", "AwA.Arc layers pure C# components over AwAUI's retained scene graph and CSS-powered layout engine."),
                            MakeRichDocPage("p2", "2. Motion Specification", "Three physical spring presets (Smooth, Snappy, Morph) cover micro-interactions, drawers, and morphing triggers."),
                            MakeRichDocPage("p3", "3. Token Reference", "Semantic tokens separate surface elevation, foreground hierarchy, and accent contrast across themes."),
                            MakeRichDocPage("p4", "4. Verification Matrix", "Every gallery page mounts headlessly in CI with zero diagnostics and bitmap pixel coverage checks."),
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2RadialMenuHeroDemo : Component
    {
        private readonly State<bool> _open = new(true);
        private readonly State<string> _selected = new("Select a tool around the ring.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex min-h-[280px] w-full flex-col items-center justify-center gap-4",
                Children =
                [
                    new RadialMenu
                    {
                        CenterLabel = "Canvas",
                        Radius = 108f,
                        Open = _open.Value,
                        OpenChanged = v => _open.Value = v,
                        OnItemSelected = item =>
                        {
                            _selected.Value = $"Active tool: {item.Label}";
                            Toasts?.Show("Tool selected", item.Label, item.Danger ? ToastTone.Danger : ToastTone.Info, 1500);
                        },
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
                    new UIText(_selected.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track2CookieConsentHeroDemo : Component
    {
        private readonly State<bool> _open = new(true);
        private readonly State<string> _savedSummary = new("Choose Accept all, Reject optional, or Customize.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[540px] flex-col items-center gap-3",
                Children =
                [
                    _open.Value
                        ? new CookieConsent
                        {
                            Open = _open.Value,
                            OpenChanged = v => _open.Value = v,
                            OnConsentSaved = prefs =>
                            {
                                string pairs = string.Join(", ", prefs.Select(kv => $"{kv.Key}={(kv.Value ? "on" : "off")}"));
                                _savedSummary.Value = "Saved: " + pairs;
                                Toasts?.Show("Consent saved", pairs, ToastTone.Success, 1800);
                            },
                            Class = "w-full",
                        }
                        : new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => _open.Value = true,
                            Children = [new UIText("Reopen cookie preferences")],
                        },
                    new UIText(_savedSummary.Value) { Class = "font-mono text-xs text-secondary text-center" },
                ],
            };
        }
    }

    private sealed partial class Track2SplashScreenHeroDemo : Component
    {
        private readonly State<double?> _progress = new(68);
        private readonly State<string> _status = new("Loading OKLCH design tokens…");
        private readonly State<bool> _open = new(true);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[480px] flex-col items-center gap-3",
                Children =
                [
                    _open.Value
                        ? new SplashScreen
                        {
                            Title = "AwA.Arc Workbench",
                            Subtitle = "Version 2.4.0",
                            Icon = ArcIcons.Layers,
                            StatusMessage = _status.Value,
                            Progress = _progress.Value,
                            Dismissible = true,
                            Open = _open.Value,
                            OpenChanged = v => _open.Value = v,
                            Class = "w-full",
                        }
                        : new ArcButton
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => { _open.Value = true; _progress.Value = 35; _status.Value = "Warming shader cache…"; },
                            Children = [new UIText("Relaunch splash screen")],
                        },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-1.5",
                        Children =
                        [
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => { _open.Value = true; _progress.Value = 25; _status.Value = "Mounting layout engine…"; }, Children = [new UIText("25%")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => { _open.Value = true; _progress.Value = 68; _status.Value = "Loading OKLCH design tokens…"; }, Children = [new UIText("68%")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => { _open.Value = true; _progress.Value = 100; _status.Value = "Workspace ready"; }, Children = [new UIText("100%")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => { _open.Value = true; _progress.Value = null; _status.Value = "Syncing remote packages…"; }, Children = [new UIText("Indeterminate")] },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2HoverCardProfileHeroDemo : Component
    {
        private readonly State<bool> _followingAda = new(false);
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "grid w-full max-w-[640px] grid-cols-1 md:grid-cols-2 gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "rounded-panel border border-border bg-surface-raised p-4 shadow-floating",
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
                                Following = _followingAda.Value,
                                FollowingChanged = f =>
                                {
                                    _followingAda.Value = f;
                                    Toasts?.Show(f ? "Following @ada" : "Unfollowed @ada", "Profile preference updated", ToastTone.Info, 1500);
                                },
                                Stats = [new("Repos", "42"), new("Followers", _followingAda.Value ? "3,801" : "3,800")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-panel border border-border bg-surface-raised p-4 shadow-resting",
                        Children =
                        [
                            new HoverCardProfile
                            {
                                Name = "Grace Hopper",
                                Handle = "@grace",
                                RoleBadge = "Compiler Lead",
                                Presence = PresenceStatus.Busy,
                                Bio = "Zero-reflection source generators, layout passes, and NativeAOT builds.",
                                Meta = "Joined January 2024",
                                ActionLabel = "Follow",
                                DefaultFollowing = true,
                                Stats = [new("Packages", "18"), new("Followers", "5.1k")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2InViewTitleHeroDemo : Component
    {
        private readonly State<int> _replay = new(0);
        private readonly State<string> _stagger = new("55");

        protected override Node Build()
        {
            int ms = int.TryParse(_stagger.Value, out int v) ? v : 55;
            return new Div
            {
                Class = "flex flex-col items-center gap-4 text-center",
                Children =
                [
                    new InViewTitle
                    {
                        Text = "Crafted for physical motion",
                        Level = 1,
                        InView = true,
                        StaggerMs = ms,
                        ReplayKey = _replay.Value,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _stagger.Value,
                                ValueChanged = s => { _stagger.Value = s; _replay.Value++; },
                                Options = [new("30", "30ms"), new("55", "55ms"), new("95", "95ms")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _replay.Value++,
                                Children = [new UIText("Replay reveal")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2SlotTextHeroDemo : Component
    {
        private readonly State<string> _text = new("$14,820.50");
        private readonly State<decimal> _amount = new(14820.50m);

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new SlotText { Text = _text.Value, RollSteps = 6, Class = "text-3xl font-bold text-foreground" },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Primary,
                                OnClick = _ => { _amount.Value += 345.25m; _text.Value = "$" + _amount.Value.ToString("N2", CultureInfo.InvariantCulture); },
                                Children = [new UIText("+$345.25")],
                            },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => { _amount.Value = 28450.00m; _text.Value = "$28,450.00"; }, Children = [new UIText("$28,450.00")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Secondary, OnClick = _ => { _amount.Value = 99999.99m; _text.Value = "$99,999.99"; }, Children = [new UIText("$99,999.99")] },
                            new ArcButton { Size = ControlSize.Small, Variant = ButtonVariant.Ghost, OnClick = _ => _text.Value = "RELEASE 2.4", Children = [new UIText("RELEASE 2.4")] },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2WaveTextHeroDemo : Component
    {
        private readonly State<string> _amp = new("6");
        private readonly State<bool> _animated = new(true);

        protected override Node Build()
        {
            double amp = double.TryParse(_amp.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double a) ? a : 6.0;
            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new WaveText
                    {
                        Text = "Motion with weight",
                        Amplitude = amp,
                        Animated = _animated.Value,
                        Interactive = true,
                        Class = "text-2xl font-semibold text-foreground",
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _amp.Value,
                                ValueChanged = v => _amp.Value = v,
                                Options = [new("3", "Subtle (3px)"), new("6", "Balanced (6px)"), new("10", "Expressive (10px)")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _animated.Value = !_animated.Value,
                                Children = [new UIText(_animated.Value ? "Pause wave" : "Animate wave")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track2IllustrationHeroDemo : Component
    {
        private readonly State<bool> _playing = new(true);

        protected override Node Build()
        {
            return new Illustration
            {
                Title = "Edge Request Lifecycle",
                Badge = _playing.Value ? "Live" : "Paused",
                Caption = "Packets travel from Edge PoP → API Gateway → Redis Cache → Primary Store.",
                IsPlaying = _playing.Value,
                IsPlayingChanged = p => _playing.Value = p,
                CanvasWidth = 560f,
                CanvasHeight = 200f,
                OnPaint = (ctx, bounds, phase, pal) =>
                {
                    float w = bounds.Width;
                    float h = bounds.Height;
                    float cy = h * 0.5f;
                    float[] xs = [w * 0.14f, w * 0.38f, w * 0.62f, w * 0.86f];
                    ctx.DrawLine(new Point(xs[0], cy), new Point(xs[^1], cy), pal.BorderStrong, new Stroke(2f, StrokeCap.Round, StrokeJoin.Round));

                    float px = xs[0] + (xs[^1] - xs[0]) * phase;
                    ctx.FillCircle(new Point(px, cy), 6f, pal.Accent);

                    for (int i = 0; i < xs.Length; i++)
                    {
                        var rr = new RoundRect(new Rect(xs[i] - 32f, cy - 22f, 64f, 44f), 10f);
                        bool active = MathF.Abs(px - xs[i]) < 42f;
                        ctx.FillRoundRect(rr, active ? pal.AccentSubtle : pal.Surface);
                        ctx.StrokeRoundRect(rr, active ? pal.Accent : pal.BorderStrong, new Stroke(active ? 2f : 1.5f));
                        ctx.FillCircle(new Point(xs[i], cy), 5f, active ? pal.Accent : pal.Secondary);
                    }
                },
            };
        }
    }

    private sealed partial class Track2DataFlowHeroDemo : Component
    {
        private readonly State<string> _profile = new("balanced");

        protected override Node Build()
        {
            (double eps, double ratio) = _profile.Value switch
            {
                "peak" => (48.0, 0.22),
                "strict" => (18.0, 0.45),
                _ => (24.0, 0.14),
            };

            return new Div
            {
                Class = "flex w-full max-w-[600px] flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _profile.Value,
                        ValueChanged = v => _profile.Value = v,
                        Options = [new("balanced", "Balanced (24/s)"), new("peak", "Peak launch (48/s)"), new("strict", "Strict filter (45%)")],
                    },
                    new DataFlow
                    {
                        EventsPerSecond = eps,
                        FilterRatio = ratio,
                    },
                ],
            };
        }
    }

    private sealed partial class Track2MultiRegionHeroDemo : Component
    {
        private readonly State<bool> _auto = new(true);
        private readonly State<string> _primary = new("us-east-1");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[600px] flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between text-xs",
                        Children =
                        [
                            new UIText($"Active primary region: {_primary.Value}") { Class = "font-mono text-secondary" },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _auto.Value = !_auto.Value,
                                Children = [new UIText(_auto.Value ? "Mode: Automatic" : "Mode: Manual")],
                            },
                        ],
                    },
                    new MultiRegionFailover
                    {
                        Regions = ["us-east-1", "eu-central-1", "ap-northeast-1"],
                        IsAutomatic = _auto.Value,
                        PrimaryRegionChanged = r =>
                        {
                            _primary.Value = r;
                            Toasts?.Show("Failover promoted", r, ToastTone.Warning, 1600);
                        },
                    },
                ],
            };
        }
    }

    private sealed partial class Track2PaymentFlowHeroDemo : Component
    {
        private readonly State<string> _amt = new("49");
        private readonly State<string> _lastOutcome = new("Click Approve or Decline inside the diagram to simulate a card transaction.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            decimal amount = _amt.Value switch
            {
                "19" => 19.00m,
                "299" => 299.00m,
                _ => 49.00m,
            };

            return new Div
            {
                Class = "flex w-full max-w-[600px] flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _amt.Value,
                        ValueChanged = v => _amt.Value = v,
                        Options = [new("19", "$19.00 Starter"), new("49", "$49.00 Pro"), new("299", "$299.00 Team")],
                    },
                    new PaymentFlow
                    {
                        Amount = amount,
                        MerchantName = "Arc Studio",
                        OnPaymentCompleted = (outcome, settled) =>
                        {
                            _lastOutcome.Value = $"{outcome}: ${settled:N2}";
                            Toasts?.Show($"Payment {outcome}", $"${settled:N2}", outcome == PaymentOutcome.Approved ? ToastTone.Success : ToastTone.Danger, 1800);
                        },
                    },
                    new UIText(_lastOutcome.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track2VectorSearchHeroDemo : Component
    {
        private readonly State<string> _topK = new("3");
        private readonly State<string> _topResult = new("Select a query chip inside the canvas to inspect nearest neighbors.");

        protected override Node Build()
        {
            int k = int.TryParse(_topK.Value, out int v) ? v : 3;
            return new Div
            {
                Class = "flex w-full max-w-[600px] flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _topK.Value,
                        ValueChanged = s => _topK.Value = s,
                        Options = [new("1", "Top-1"), new("3", "Top-3"), new("5", "Top-5")],
                    },
                    new VectorSearch
                    {
                        TopK = k,
                        OnResultsChanged = (query, results) =>
                        {
                            if (results.Count > 0)
                            {
                                _topResult.Value = $"\"{query}\" → #1 {results[0].Document.Title} (cos={results[0].Score:0.00})";
                            }
                        },
                    },
                    new UIText(_topResult.Value) { Class = "font-mono text-xs text-secondary text-center" },
                ],
            };
        }
    }
}
