using System;
using System.Collections.Generic;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    [Flags]
    private enum Track1DemoPermissions
    {
        None = 0,
        Read = 1,
        Write = 2,
        Delete = 4,
        All = Read | Write | Delete,
    }

    static partial void RegisterTrack1(Dictionary<string, ComponentPageSpec> map)
    {
        map["field"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Arc Field and FieldFrame pairing a label, required marker, prefix/suffix frame slots, helper copy, and validation alert.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[420px] flex-col gap-4",
                        Children =
                        [
                            new Field
                            {
                                Label = "Workspace URL",
                                Description = "Choose a short handle for your team.",
                                Required = true,
                                Children =
                                [
                                    new FieldFrame
                                    {
                                        Prefix = new Span("https://") { Class = "text-xs text-muted" },
                                        Suffix = new Span(".awaui.dev") { Class = "text-xs text-muted" },
                                        Children = [new AwAUI.UI.Input { Placeholder = "studio", Class = "h-full w-full border-0 bg-transparent text-sm text-foreground outline-none" }],
                                    },
                                ],
                            },
                            new Field
                            {
                                Label = "Billing email",
                                LabelPlacement = FieldLabelPlacement.Left,
                                LabelWidth = 110,
                                ErrorMessage = "Please enter a valid work email address.",
                                Children = [new Input { Value = "invalid@", Invalid = true }],
                            },
                        ],
                    },
                    """
                    new Field
                    {
                        Label = "Workspace URL",
                        Required = true,
                        Description = "Choose a short handle for your team.",
                        Children =
                        [
                            new FieldFrame
                            {
                                Prefix = new Span("https://"),
                                Suffix = new Span(".awaui.dev"),
                                Children = [new AwAUI.UI.Input { Placeholder = "studio" }],
                            },
                        ],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Label", "string?", "null", "Visible label (and accessible name) for the field."),
                new("LabelPlacement", "FieldLabelPlacement", "Top", "Top or Left column label layout."),
                new("Description", "string?", "null", "Helper text shown below the editor."),
                new("ErrorMessage", "string?", "null", "Error copy; non-empty implies Invalid."),
            ]);

        map["search-box"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Search input with an anchored floating popup panel that opens on focus/input without stealing focus.",
                    _ => new SearchBox
                    {
                        Placeholder = "Search workspace...",
                        ShortcutHint = "⌘K",
                        OpenOnFocus = true,
                        OpenOnInput = true,
                        PopupContent = new Div
                        {
                            Class = "flex flex-col gap-1.5 text-sm",
                            Children =
                            [
                                new UIText("Recent searches") { Class = "text-xs font-medium text-muted" },
                                new UIText("• Design tokens") { Class = "text-foreground" },
                                new UIText("• Spring physics") { Class = "text-foreground" },
                            ],
                        },
                        Class = "max-w-[360px]",
                    },
                    """
                    new SearchBox
                    {
                        Placeholder = "Search workspace...",
                        OpenOnFocus = true,
                        PopupContent = new Div { Children = [new Text("Recent searches")] },
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "string?", "null", "Controlled query string."),
                new("OpenOnFocus", "bool", "false", "Opens the anchored popup when focused."),
                new("OpenOnInput", "bool", "false", "Opens the popup when typing non-empty text."),
                new("PopupContent", "Node?", "null", "Custom content rendered inside the anchored surface."),
            ]);

        map["expanding-search"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Icon trigger that expands into a full search field with suggestions, ranked grouped matches, and match highlighting.",
                    _ => new Div
                    {
                        Class = "w-full max-w-[420px]",
                        Children =
                        [
                            new ExpandingSearch
                            {
                                Label = "Search docs",
                                DefaultExpanded = true,
                                Anchor = ExpandingSearchAnchor.Start,
                                Suggestions =
                                [
                                    new("tokens", "Design Tokens", "Guide", "Recent", ArcIcons.Palette),
                                    new("motion", "Spring Motion", "Guide", "Recent", ArcIcons.Sparkles),
                                ],
                                Items =
                                [
                                    new("button", "Button", "Core action", "Components", ArcIcons.Square),
                                    new("select", "Select", "Option picker", "Components", ArcIcons.List),
                                    new("tokens", "Design Tokens", "OKLCH palette", "Guides", ArcIcons.Palette),
                                ],
                            },
                        ],
                    },
                    """
                    new ExpandingSearch
                    {
                        Label = "Search docs",
                        Items = [new("button", "Button", "Core action", "Components")],
                        OnSelect = item => Navigate(item.Id),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<ExpandingSearchItem>", "[]", "Searchable entries ranked by match quality."),
                new("Suggestions", "IReadOnlyList<ExpandingSearchItem>?", "null", "Suggestions displayed when query is empty."),
                new("Anchor", "ExpandingSearchAnchor", "End", "Edge where the collapsed trigger button rests."),
                new("OnSelect", "Action<ExpandingSearchItem>?", "null", "Invoked when an item is selected."),
            ]);

        map["toggle-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Single-selection gliding fill toggle row and multi-selection fused-corner formatting toggles.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new ToggleGroup
                            {
                                Label = "View mode",
                                Mode = ToggleGroupMode.Single,
                                DefaultValue = "grid",
                                Options =
                                [
                                    new("list", "List", ArcIcons.List),
                                    new("grid", "Grid", ArcIcons.LayoutGrid),
                                    new("columns", "Columns", ArcIcons.Columns2),
                                ],
                            },
                            new ToggleGroup
                            {
                                Label = "Text style",
                                Mode = ToggleGroupMode.Multiple,
                                DefaultSelectedValues = ["bold", "italic"],
                                Options =
                                [
                                    new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
                                    new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
                                    new("underline", Icon: ArcIcons.Underline, AriaLabel: "Underline"),
                                ],
                            },
                        ],
                    },
                    """
                    new ToggleGroup
                    {
                        Mode = ToggleGroupMode.Multiple,
                        DefaultSelectedValues = ["bold", "italic"],
                        Options =
                        [
                            new("bold", Icon: ArcIcons.Bold, AriaLabel: "Bold"),
                            new("italic", Icon: ArcIcons.Italic, AriaLabel: "Italic"),
                        ],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Options", "IReadOnlyList<ToggleGroupOption>", "[]", "Toggle buttons rendered in the row."),
                new("Mode", "ToggleGroupMode", "Single", "Single (gliding highlight) or Multiple (fused active pills)."),
                new("Value", "string?", "null", "Controlled value for Single mode."),
                new("SelectedValues", "IReadOnlyList<string>?", "null", "Controlled values for Multiple mode."),
            ]);

        map["enum-selector"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "AOT-safe enum selector rendering radio options for plain enums and three-state bitmask checkboxes for [Flags] enums.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap gap-8",
                        Children =
                        [
                            new EnumSelector<ControlSize>
                            {
                                Header = "Control size",
                                DefaultValue = ControlSize.Medium,
                            },
                            new EnumSelector<Track1DemoPermissions>
                            {
                                Header = "Permissions ([Flags])",
                                DefaultValue = Track1DemoPermissions.Read | Track1DemoPermissions.Write,
                                Columns = 2,
                            },
                        ],
                    },
                    """
                    new EnumSelector<MyPermissions>
                    {
                        Header = "Permissions",
                        DefaultValue = MyPermissions.Read | MyPermissions.Write,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "TEnum?", "null", "Controlled selected enum value."),
                new("DisplayMode", "EnumSelectorDisplayMode", "Auto", "Auto (Radio for plain, Check for Flags), Radio, or Check."),
                new("Columns", "int", "1", "Number of columns in the option grid."),
                new("Header", "string?", "null", "Optional heading displayed above the options."),
            ]);

        map["billing-price"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Companion rolling price readout for BillingToggle with struck-through previous price and smooth period swap.",
                    _ => new BillingPrice
                    {
                        Amount = 19m,
                        WasAmount = 24m,
                        Currency = "$",
                        Period = "per month, billed annually",
                    },
                    """
                    new BillingPrice
                    {
                        Amount = 19m,
                        WasAmount = 24m,
                        Currency = "$",
                        Period = "per month, billed annually",
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Amount", "decimal", "0", "Current displayed price."),
                new("WasAmount", "decimal?", "null", "Previous price shown struck through when greater than Amount."),
                new("Currency", "string", "\"$\"", "Prefix currency sign or code."),
                new("Period", "string?", "null", "Trailing billing cadence label."),
            ]);

        map["date-range-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Dual-month date range picker with preset rail, live hover range preview, and draft Apply/Cancel footer.",
                    _ => new DateRangePicker
                    {
                        DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 8)),
                        Class = "max-w-[320px]",
                    },
                    """
                    new DateRangePicker
                    {
                        DefaultRange = new DateRange(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 8)),
                        SelectedRangeChanged = range => HandleRange(range),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("SelectedRange", "DateRange?", "null", "Controlled applied date range."),
                new("Presets", "IReadOnlyList<DateRangePreset>?", "Default", "Quick range presets shown beside the calendars."),
                new("MonthCount", "DateRangePickerMonths", "Auto", "One or Two visible calendar months."),
                new("MinDate / MaxDate", "DateOnly?", "null", "Optional inclusive bounds."),
            ]);

        map["time-picker"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Time picker supporting both step-list and multi-column Hour/Minute/Second selection.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap gap-4",
                        Children =
                        [
                            new TimePicker
                            {
                                DefaultTime = new TimeOnly(9, 30),
                                MinuteStep = 15,
                                ClockFormat = TimePickerClockFormat.TwelveHour,
                                Class = "w-[190px]",
                            },
                            new TimePicker
                            {
                                DefaultTime = new TimeOnly(14, 45, 30),
                                Precision = TimePickerPrecision.Second,
                                ClockFormat = TimePickerClockFormat.TwentyFourHour,
                                Class = "w-[190px]",
                            },
                        ],
                    },
                    """
                    new TimePicker
                    {
                        DefaultTime = new TimeOnly(14, 45, 30),
                        Precision = TimePickerPrecision.Second,
                        ClockFormat = TimePickerClockFormat.TwentyFourHour,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("SelectedTime", "TimeOnly?", "null", "Controlled 24-hour TimeOnly value."),
                new("MinuteStep", "int", "15", "Minute increment between options."),
                new("Precision", "TimePickerPrecision", "Minute", "Minute or Second precision."),
                new("ClockFormat", "TimePickerClockFormat", "TwelveHour", "Auto, TwelveHour, or TwentyFourHour."),
            ]);

        map["multi-select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Single-line multi-select with removable chips, +N overflow folding, clear button, and live search.",
                    _ => new MultiSelect
                    {
                        IsSearchable = true,
                        MaxVisibleChips = 2,
                        DefaultValues = ["ts", "csharp", "rust"],
                        Options =
                        [
                            new("ts", "TypeScript"),
                            new("csharp", "C#"),
                            new("rust", "Rust"),
                            new("go", "Go"),
                            new("swift", "Swift"),
                        ],
                        Class = "max-w-[340px]",
                    },
                    """
                    new MultiSelect
                    {
                        IsSearchable = true,
                        MaxVisibleChips = 2,
                        DefaultValues = ["ts", "csharp", "rust"],
                        Options = options,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Options", "IReadOnlyList<SelectOption>", "[]", "Available options."),
                new("Values", "IReadOnlyList<string>?", "null", "Controlled selected option values."),
                new("MaxVisibleChips", "int", "2", "Maximum chips shown before folding into +N."),
                new("IsSearchable", "bool", "false", "Displays a filter input inside the dropdown."),
            ]);

        map["tree-select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Hierarchical dropdown selector with cascading three-state checkboxes and ancestor-preserving search.",
                    _ => new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Multiple,
                        DefaultValues = ["web", "desktop"],
                        Nodes =
                        [
                            new("eng", "Engineering", ArcIcons.Folder, Children:
                            [
                                new("web", "Web Platform", ArcIcons.Globe),
                                new("desktop", "Desktop Shell", ArcIcons.Monitor),
                                new("mobile", "Mobile Apps", ArcIcons.Smartphone),
                            ]),
                            new("design", "Design Systems", ArcIcons.Palette),
                        ],
                        Class = "max-w-[340px]",
                    },
                    """
                    new TreeSelect
                    {
                        SelectionMode = TreeSelectMode.Multiple,
                        Nodes = treeNodes,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Nodes", "IReadOnlyList<TreeSelectNode>", "[]", "Root tree nodes."),
                new("SelectionMode", "TreeSelectMode", "Single", "Single or Multiple cascading checkbox mode."),
                new("CheckStrategy", "TreeSelectCheckStrategy", "Leaves", "Leaves, Parents, or All reporting in Multiple mode."),
                new("ShowFullPath", "bool", "false", "Displays the full ancestor path in Single mode."),
            ]);

        map["cascader"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Multi-column level-by-level hierarchical picker for structured paths like Region / Country / City.",
                    _ => new Cascader
                    {
                        DefaultValue = "tokyo",
                        Options =
                        [
                            new("apac", "Asia-Pacific", Children:
                            [
                                new("jp", "Japan", Children: [new("tokyo", "Tokyo"), new("osaka", "Osaka")]),
                                new("sg", "Singapore", Children: [new("sg-central", "Central")]),
                            ]),
                            new("eu", "Europe", Children:
                            [
                                new("ch", "Switzerland", Children: [new("zurich", "Zurich"), new("geneva", "Geneva")]),
                            ]),
                        ],
                        Class = "max-w-[320px]",
                    },
                    """
                    new Cascader
                    {
                        DefaultValue = "tokyo",
                        Options = regionTree,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Options", "IReadOnlyList<CascaderOption>", "[]", "Hierarchical options tree."),
                new("LeafOnly", "bool", "true", "Requires selecting a leaf node before committing."),
                new("ExpandTrigger", "CascaderExpandTrigger", "Click", "Expand child columns on Click or Hover."),
                new("ShowFullPath", "bool", "true", "Displays joined path labels in the trigger."),
            ]);

        map["morph-select"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Compact trigger opening a grouped option surface with icons, trailing metadata, and automatic search.",
                    _ => new MorphSelect
                    {
                        Label = "AI Model",
                        DefaultValue = "gemini-pro",
                        Options =
                        [
                            new("gemini-pro", "Gemini 3 Pro", "Flagship", "2M ctx", ArcIcons.Sparkles),
                            new("gemini-flash", "Gemini 3 Flash", "Fast", "1M ctx", ArcIcons.Zap),
                            new("local-llm", "Local Runner", "Offline", "128k", ArcIcons.Cpu),
                        ],
                    },
                    """
                    new MorphSelect
                    {
                        Label = "AI Model",
                        DefaultValue = "gemini-pro",
                        Options = modelOptions,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Options", "IReadOnlyList<MorphSelectOption>", "[]", "Options with optional Group, Meta, and Icon."),
                new("SearchMode", "MorphSelectSearchMode", "Auto", "Auto (>8 options), On, or Off."),
                new("PanelWidth", "double", "272", "Minimum expanded surface width in pixels."),
            ]);

        map["transfer-box"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Dual-pane shuttle box with select-all checkboxes, live filtering, and move/move-all actions.",
                    _ => new TransferBox
                    {
                        IsSearchable = true,
                        IsMoveAllVisible = true,
                        DefaultTargetKeys = ["analytics"],
                        Items =
                        [
                            new("auth", "SSO & SAML", "Enterprise identity"),
                            new("analytics", "Telemetry", "Real-time events"),
                            new("webhooks", "Webhooks", "Outbound HTTP hooks"),
                            new("audit", "Audit logs", "Compliance export"),
                        ],
                        Class = "max-w-[640px]",
                    },
                    """
                    new TransferBox
                    {
                        IsSearchable = true,
                        IsMoveAllVisible = true,
                        Items = featureItems,
                        DefaultTargetKeys = ["analytics"],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<TransferBoxItem>", "[]", "All transferable items."),
                new("TargetKeys", "IReadOnlyList<string>?", "null", "Controlled keys placed in the right pane."),
                new("IsSearchable", "bool", "false", "Displays a search filter per pane."),
                new("IsMoveAllVisible", "bool", "false", "Shows move-all shuttle buttons."),
            ]);

        map["money-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Currency input with ISO 4217 selector, quick-add chips, min/max range hint, and arrow stepping.",
                    _ => new MoneyInput
                    {
                        Label = "Transfer amount",
                        DefaultValue = 125.50m,
                        DefaultCurrency = "USD",
                        Minimum = 5m,
                        Maximum = 1000m,
                        Class = "max-w-[360px]",
                    },
                    """
                    new MoneyInput
                    {
                        Label = "Transfer amount",
                        DefaultValue = 125.50m,
                        DefaultCurrency = "USD",
                        Minimum = 5m,
                        Maximum = 1000m,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "decimal?", "null", "Controlled amount in major units."),
                new("Currency", "string?", "\"USD\"", "Controlled ISO 4217 currency code."),
                new("QuickAddAmounts", "IReadOnlyList<decimal>?", "[10, 50, 100]", "Quick-add chip increments."),
                new("Minimum / Maximum", "decimal?", "null", "Validation and range hint bounds."),
            ]);

        map["phone-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "International phone input with searchable country picker, as-you-type national formatting, and E.164 value.",
                    _ => new PhoneInput
                    {
                        Label = "Phone number",
                        DefaultCountry = "US",
                        DefaultValue = "+14155550132",
                        Class = "max-w-[360px]",
                    },
                    """
                    new PhoneInput
                    {
                        Label = "Phone number",
                        DefaultCountry = "US",
                        DefaultValue = "+14155550132",
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "string?", "\"\"", "Controlled E.164 phone number."),
                new("Country", "string?", "\"US\"", "Controlled ISO 3166-1 alpha-2 country code."),
                new("IsValidationEnabled", "bool", "true", "Validates national digit length on blur."),
            ]);

        map["mention-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Multi-line composer supporting @people and #channel mentions with live suggestion popovers and structured MentionValue.",
                    _ => new MentionInput
                    {
                        People =
                        [
                            new("u-maya", "Maya Chen", "Design Lead"),
                            new("u-alex", "Alex Rivera", "Staff Engineer"),
                        ],
                        Channels =
                        [
                            new("c-arc", "arc-design", "Design system updates"),
                            new("c-release", "releases", "Shipping log"),
                        ],
                        DefaultValue = new MentionValue("Hey @Maya Chen, check #arc-design ",
                        [
                            new Mention(MentionKind.Person, "u-maya", "Maya Chen", 4, 14),
                            new Mention(MentionKind.Channel, "c-arc", "arc-design", 22, 33),
                        ]),
                        Class = "max-w-[460px]",
                    },
                    """
                    new MentionInput
                    {
                        People = [new("u-maya", "Maya Chen", "Design Lead")],
                        Channels = [new("c-arc", "arc-design", "Design system")],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "MentionValue?", "Empty", "Plain text paired with structured Mention spans."),
                new("People", "IReadOnlyList<MentionPerson>", "[]", "People suggested after typing @."),
                new("Channels", "IReadOnlyList<MentionChannel>", "[]", "Channels suggested after typing #."),
            ]);

        map["scrub-input"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Figma-style inspector scrub fields supporting horizontal drag scrubbing, arithmetic expressions (e.g. 12*4), and unit cycling.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-[420px] grid-cols-3 gap-2.5",
                        Children =
                        [
                            new ScrubInput { Label = "W", DefaultValue = 320, Minimum = 0, Units = ["px", "%", "rem"], DefaultUnit = "px" },
                            new ScrubInput { Label = "H", DefaultValue = 180, Minimum = 0, Unit = "px" },
                            new ScrubInput { Label = "Rot", DefaultValue = 45, Minimum = 0, Maximum = 360, IsWrapping = true, Unit = "°" },
                        ],
                    },
                    """
                    new ScrubInput
                    {
                        Label = "W",
                        DefaultValue = 320,
                        Minimum = 0,
                        Units = ["px", "%", "rem"],
                        DefaultUnit = "px",
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Label", "string", "\"X\"", "Draggable handle label (double-click resets to ResetValue)."),
                new("Value", "double?", "null", "Controlled numeric value."),
                new("Units", "IReadOnlyList<string>?", "null", "Optional list of cycleable unit suffixes."),
                new("IsWrapping", "bool", "false", "Wraps modulo [Minimum, Maximum] when both are finite."),
            ]);

        map["token-text-editor"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Multi-line editor tracking structured TokenSpans with trigger query detection and atomic token removal.",
                    _ => new TokenTextEditor
                    {
                        DefaultText = "Run /deploy with $ENV",
                        DefaultTokens =
                        [
                            new TokenSpan("Command", "deploy", "deploy", 4, 11),
                            new TokenSpan("Variable", "env", "ENV", 17, 21),
                        ],
                        Triggers = [new TokenTrigger('/', "Command"), new TokenTrigger('$', "Variable")],
                        Class = "max-w-[460px]",
                    },
                    """
                    new TokenTextEditor
                    {
                        Triggers = [new TokenTrigger('/', "Command")],
                        TriggerChanged = state => HandleTrigger(state),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Text", "string?", "\"\"", "Controlled plain text."),
                new("Tokens", "IReadOnlyList<TokenSpan>?", "[]", "Structured token spans synchronized with Text."),
                new("Triggers", "IReadOnlyList<TokenTrigger>", "[]", "Trigger characters opening query states."),
            ]);

        map["on-screen-keyboard"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Touch-friendly virtual keyboard with QWERTY, Numeric, SignedNumeric, and Digits presets that never steals input focus.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-[540px] flex-col gap-3",
                        Children =
                        [
                            new OnScreenKeyboard
                            {
                                Preset = OnScreenKeyboardPreset.Qwerty,
                            },
                        ],
                    },
                    """
                    new OnScreenKeyboard
                    {
                        Preset = OnScreenKeyboardPreset.Qwerty,
                        OnKeyInvoked = (key, text) => HandleKey(key, text),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Preset", "OnScreenKeyboardPreset", "Qwerty", "Built-in layout preset (Qwerty, Numeric, SignedNumeric, Digits)."),
                new("Layout", "OnScreenKeyboardLayout?", "null", "Custom multi-page key layout overriding Preset."),
                new("ShiftState", "OnScreenKeyboardShiftState?", "Off", "Off, On (one-shot), or Locked (Caps Lock)."),
                new("OnKeyInvoked", "Action<OnScreenKeyboardKey, string?>?", "null", "Callback fired on every key press."),
            ]);
    }
}
