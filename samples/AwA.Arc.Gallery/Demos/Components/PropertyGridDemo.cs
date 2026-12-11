using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="PropertyGrid"/>, overriding <c>"property-grid"</c>
/// with an interactive Playground (Categorized &amp; Alphabetical sort modes, instant search, lazy collapsible
/// categories, imperative zero-rebuild draggable column splitter, typed inline editors, per-property modified
/// dot &amp; reset-to-default, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion),
/// plus a custom editor factory and compact telemetry showcase.
/// </summary>
public static partial class PropertyGridDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("property-grid", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "PropertyGrid",
            [
                new PlaygroundKnob(
                    "SortMode",
                    PlaygroundKnobKind.Choice,
                    "Categorized",
                    Group: "Layout",
                    Choices:
                    [
                        new("Categorized", "Categorized"),
                        new("Alphabetical", "Alphabetical"),
                    ]),
                new PlaygroundKnob(
                    "Density",
                    PlaygroundKnobKind.Choice,
                    "Regular",
                    Group: "Layout",
                    Choices:
                    [
                        new("Regular", "Regular"),
                        new("Compact", "Compact"),
                    ]),
                new PlaygroundKnob("ShowSearch", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ShowDescription", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ShowSortToggle", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("ReadOnly", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, toasts) => new PlaygroundHost
            {
                SortMode = ParseSortMode(KnobString(values, "SortMode", "Categorized")),
                Density = ParseDensity(KnobString(values, "Density", "Regular")),
                ShowSearch = KnobBool(values, "ShowSearch", true),
                ShowDescription = KnobBool(values, "ShowDescription", true),
                ShowSortToggle = KnobBool(values, "ShowSortToggle", true),
                ReadOnly = KnobBool(values, "ReadOnly", false),
                Motion = ParseMotion(KnobString(values, "Motion", "Full")),
                Toasts = toasts,
            },
            values =>
            {
                string sortMode = KnobString(values, "SortMode", "Categorized");
                string density = KnobString(values, "Density", "Regular");
                bool showSearch = KnobBool(values, "ShowSearch", true);
                bool showDesc = KnobBool(values, "ShowDescription", true);
                bool showSort = KnobBool(values, "ShowSortToggle", true);
                bool readOnly = KnobBool(values, "ReadOnly", false);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<PropertyGrid Title=\"Surface Inspector\" Items=\"@_items\"");
                if (!string.Equals(sortMode, "Categorized", StringComparison.Ordinal)) sb.Append($" SortMode=\"PropertyGridSortMode.{sortMode}\"");
                if (!string.Equals(density, "Regular", StringComparison.Ordinal)) sb.Append($" Density=\"PropertyGridDensity.{density}\"");
                if (!showSearch) sb.Append(" ShowSearch=\"false\"");
                if (!showDesc) sb.Append(" ShowDescription=\"false\"");
                if (!showSort) sb.Append(" ShowSortToggle=\"false\"");
                if (readOnly) sb.Append(" ReadOnly=\"true\"");
                sb.Append(" PropertyChanged=\"OnPropertyChanged\" />");
                return sb.ToString();
            },
            values =>
            {
                string sortMode = KnobString(values, "SortMode", "Categorized");
                string density = KnobString(values, "Density", "Regular");
                bool showSearch = KnobBool(values, "ShowSearch", true);
                bool showDesc = KnobBool(values, "ShowDescription", true);
                bool showSort = KnobBool(values, "ShowSortToggle", true);
                bool readOnly = KnobBool(values, "ReadOnly", false);

                var sb = new StringBuilder();
                sb.AppendLine("new PropertyGrid");
                sb.AppendLine("{");
                sb.AppendLine("    Title = \"Surface Inspector\",");
                sb.AppendLine("    Items = _items,");
                if (!string.Equals(sortMode, "Categorized", StringComparison.Ordinal)) sb.AppendLine($"    SortMode = PropertyGridSortMode.{sortMode},");
                if (!string.Equals(density, "Regular", StringComparison.Ordinal)) sb.AppendLine($"    Density = PropertyGridDensity.{density},");
                if (!showSearch) sb.AppendLine("    ShowSearch = false,");
                if (!showDesc) sb.AppendLine("    ShowDescription = false,");
                if (!showSort) sb.AppendLine("    ShowSortToggle = false,");
                if (readOnly) sb.AppendLine("    ReadOnly = true,");
                sb.AppendLine("    PropertyChanged = OnPropertyChanged,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive PropertyGrid",
                    "Categorized & Alphabetical sort modes, instant search, lazy collapsed categories, imperative zero-rebuild draggable label/value column splitter, typed inline editors, per-property modified dot + reset-to-default, keyboard row navigation, and live description bar — 100% NativeAOT-safe with zero reflection.",
                    toasts => new PlaygroundHost { Toasts = toasts },
                    """
                    new PropertyGrid
                    {
                        Title = "Surface Inspector",
                        Items =
                        [
                            new("title", "Title", PropertyGridKind.Text, "Arc Surface Card", "General", "Heading displayed inside the preview card.", DefaultValue: "Arc Surface Card"),
                            new("visible", "Visible", PropertyGridKind.Boolean, true, "General", "Controls whether the preview card is shown.", DefaultValue: true),
                            new("align", "Alignment", PropertyGridKind.Choice, "Center", "Layout", "Horizontal alignment.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
                            new("padding", "Padding", PropertyGridKind.Slider, 20.0, "Layout", "Inner spacing in logical pixels.", DefaultValue: 20.0, Min: 8, Max: 36, Step: 2, Unit: "px"),
                            new("radius", "Corner radius", PropertyGridKind.Number, 16.0, "Appearance", "Panel corner radius.", DefaultValue: 16.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
                            new("accent", "Accent tint", PropertyGridKind.Color, "#2F6BFF", "Appearance", "Hex color applied to the accent bar.", DefaultValue: "#2F6BFF"),
                        ],
                        PropertyChanged = (k, v) => Apply(k, v),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    <PropertyGrid Title="Surface Inspector" Items="@_items" PropertyChanged="Apply" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom editor factory & compact telemetry",
                    "Supply CustomEditor to inject domain-specific inline editors (such as a quick preset bar) alongside Compact read-only runtime metrics.",
                    toasts => new CustomEditorAndCompactDemo { Toasts = toasts },
                    """
                    new PropertyGrid
                    {
                        Title = "Renderer Config",
                        Density = PropertyGridDensity.Compact,
                        CustomEditor = ctx => ctx.Item.EditorKey == "preset" ? BuildPresetPills(ctx) : null,
                        Items = _rendererItems,
                    };
                    """,
                    AwauiCode: """
                    <PropertyGrid Title="Renderer Config" Density="PropertyGridDensity.Compact" CustomEditor="ResolveEditor" Items="@_rendererItems" />
                    """),
            ],
            [
                new("Items", "IReadOnlyList<PropertyGridItem>", "[]", "AOT-safe descriptors supporting Text, Number, Boolean, Choice, Color, Slider, and ReadOnly."),
                new("PropertyChanged", "Action<string, object?>?", "null", "Invoked when any property value is edited or reset to its DefaultValue."),
                new("SortMode", "PropertyGridSortMode?", "null", "Controlled Categorized or Alphabetical ordering (defaults to Categorized)."),
                new("ShowSortToggle", "bool", "true", "Displays the Categorized / Alphabetical segmented toggle and Expand/Collapse All button."),
                new("ShowSearch", "bool", "true", "Displays the instant search filter bar with match count and clear button."),
                new("ShowDescription", "bool", "true", "Displays the bottom description bar with selected property name, type badge, and help copy."),
                new("DefaultLabelWidth", "double", "140", "Initial label column width in pixels; drag the column splitter to resize with zero DOM rebuilds."),
                new("Density", "PropertyGridDensity?", "null", "Regular (40px rows) or Compact (30px rows); follows ArcThemeManager density when null."),
                new("CustomEditor", "Func<PropertyGridEditorContext, Node?>?", "null", "Optional custom inline editor factory invoked before built-in editors."),
                new("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides ArcThemeManager motion (Full, Reduced, or Off) for chevron and switch transitions."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrWhiteSpace(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static PropertyGridSortMode ParseSortMode(string s)
        => string.Equals(s, "Alphabetical", StringComparison.OrdinalIgnoreCase)
            ? PropertyGridSortMode.Alphabetical
            : PropertyGridSortMode.Categorized;

    private static PropertyGridDensity ParseDensity(string s)
        => string.Equals(s, "Compact", StringComparison.OrdinalIgnoreCase)
            ? PropertyGridDensity.Compact
            : PropertyGridDensity.Regular;

    private static ArcMotionLevel ParseMotion(string s) => s switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private sealed partial class PlaygroundHost : Component
    {
        private readonly State<string> _title = new("Arc Surface Card");
        private readonly State<bool> _visible = new(true);
        private readonly State<string> _align = new("Center");
        private readonly State<double> _padding = new(20.0);
        private readonly State<double> _radius = new(16.0);
        private readonly State<string> _accent = new("#2F6BFF");
        private PropertyGrid? _grid;

        public PropertyGridSortMode SortMode { get; set; } = PropertyGridSortMode.Categorized;
        public PropertyGridDensity Density { get; set; } = PropertyGridDensity.Regular;
        public bool ShowSearch { get; set; } = true;
        public bool ShowDescription { get; set; } = true;
        public bool ShowSortToggle { get; set; } = true;
        public bool ReadOnly { get; set; }
        public ArcMotionLevel Motion { get; set; } = ArcMotionLevel.Full;
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            string alignCls = _align.Value switch
            {
                "Start" => "items-start text-left",
                "End" => "items-end text-right",
                _ => "items-center text-center",
            };

            var items = new PropertyGridItem[]
            {
                new("title", "Title", PropertyGridKind.Text, _title.Value, "General", "Heading displayed inside the live preview card.", DefaultValue: "Arc Surface Card"),
                new("visible", "Visible", PropertyGridKind.Boolean, _visible.Value, "General", "Controls whether the preview card is mounted.", DefaultValue: true),
                new("align", "Alignment", PropertyGridKind.Choice, _align.Value, "Layout", "Horizontal alignment of card content.", DefaultValue: "Center", Choices: ["Start", "Center", "End"]),
                new("padding", "Padding", PropertyGridKind.Slider, _padding.Value, "Layout", "Inner spacing in logical pixels.", DefaultValue: 20.0, Min: 8, Max: 36, Step: 2, Unit: "px"),
                new("radius", "Corner radius", PropertyGridKind.Number, _radius.Value, "Appearance", "Border radius of the preview surface.", DefaultValue: 16.0, Min: 0, Max: 32, Step: 2, Unit: "px"),
                new("accent", "Accent tint", PropertyGridKind.Color, _accent.Value, "Appearance", "Hex color applied to the top accent bar.", DefaultValue: "#2F6BFF"),
                new("engine", "Renderer", PropertyGridKind.ReadOnly, "AwAUI Metal / AOT", "Diagnostics", "Active native rendering pipeline.") { TypeName = "Runtime" },
            };

            var previewCard = _visible.Value
                ? new Div
                {
                    Class = "flex w-full flex-col gap-2 border border-border bg-surface shadow-resting " + alignCls,
                    Style = string.Create(CultureInfo.InvariantCulture, $"padding: {_padding.Value:0}px; border-radius: {_radius.Value:0}px;"),
                    Children =
                    [
                        new Div
                        {
                            Class = "h-1.5 w-14 rounded-pill",
                            Style = "background-color: " + _accent.Value + ";",
                        },
                        new UIText(_title.Value) { Class = "text-sm font-semibold text-foreground" },
                        new UIText($"Padding {_padding.Value:0}px · Radius {_radius.Value:0}px · {_align.Value}")
                        {
                            Class = "text-xs text-secondary tabular-nums",
                        },
                    ],
                }
                : new Div
                {
                    Class = "flex w-full items-center justify-center rounded-panel border border-dashed border-border p-8 text-xs text-muted",
                    Children = [new UIText("Preview hidden (toggle Visible in PropertyGrid)")],
                };

            return new Div
            {
                Class = "grid w-full grid-cols-1 gap-4 lg:grid-cols-[minmax(320px,1.2fr)_minmax(220px,0.8fr)] items-start",
                Children =
                [
                    new PropertyGrid
                    {
                        Title = "Surface Inspector",
                        Items = items,
                        SortMode = SortMode,
                        Density = Density,
                        ShowSearch = ShowSearch,
                        ShowDescription = ShowDescription,
                        ShowSortToggle = ShowSortToggle,
                        ReadOnly = ReadOnly,
                        MotionLevelOverride = Motion,
                        OnReady = g => _grid = g,
                        PropertyChanged = (key, val) =>
                        {
                            switch (key)
                            {
                                case "title" when val is string s: _title.Value = s; break;
                                case "visible" when val is bool b: _visible.Value = b; break;
                                case "align" when val is string s: _align.Value = s; break;
                                case "padding" when val is double d: _padding.Value = d; break;
                                case "radius" when val is double d: _radius.Value = d; break;
                                case "accent" when val is string s: _accent.Value = s; break;
                            }
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            previewCard,
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2",
                                Children =
                                [
                                    new UIText("Drag the vertical column splitter to resize labels.") { Class = "text-[11px] text-muted" },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Small,
                                        OnClick = _ =>
                                        {
                                            _grid?.ResetAll();
                                            Toasts?.Show("Inspector reset", "All properties restored to defaults.", ToastTone.Info, 1600);
                                        },
                                        Children = [new UIText("Reset all")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class CustomEditorAndCompactDemo : Component
    {
        private readonly State<string> _preset = new("Balanced");
        private readonly State<double> _fps = new(120.0);
        private readonly State<bool> _vsync = new(true);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var items = new PropertyGridItem[]
            {
                new("preset", "Quality preset", PropertyGridKind.Text, _preset.Value, "Pipeline", "Custom inline editor factory injecting quick quality chips.", DefaultValue: "Balanced")
                {
                    TypeName = "Preset",
                    EditorKey = "preset",
                },
                new("fps", "Target frame rate", PropertyGridKind.Number, _fps.Value, "Pipeline", "Maximum presentation cadence.", DefaultValue: 120.0, Min: 30, Max: 240, Step: 30, Unit: "Hz"),
                new("vsync", "VSync", PropertyGridKind.Boolean, _vsync.Value, "Pipeline", "Synchronize swaps to display refresh.", DefaultValue: true),
                new("runtime", "Runtime", PropertyGridKind.ReadOnly, ".NET 11.0 NativeAOT", "Environment", "Zero-reflection AOT execution target."),
                new("backend", "Graphics RHI", PropertyGridKind.ReadOnly, "Metal / Skia", "Environment", "Active GPU presentation backend."),
            };

            return new PropertyGrid
            {
                Title = "Renderer Config (Compact)",
                Density = PropertyGridDensity.Compact,
                Items = items,
                CustomEditor = ctx =>
                {
                    if (!string.Equals(ctx.Item.EditorKey, "preset", StringComparison.Ordinal)) return null;
                    string[] presets = ["Battery", "Balanced", "Ultra"];
                    string current = Convert.ToString(ctx.Value, CultureInfo.InvariantCulture) ?? "Balanced";
                    var btns = new NodeList(presets.Length);
                    for (int i = 0; i < presets.Length; i++)
                    {
                        string p = presets[i];
                        bool active = string.Equals(p, current, StringComparison.Ordinal);
                        var btn = new AwAUI.UI.Button(p)
                        {
                            Key = "preset-" + p,
                            Class = active
                                ? "h-5 rounded-pill px-2 text-[10px] font-semibold cursor-pointer bg-accent text-accent-foreground"
                                : "h-5 rounded-pill px-2 text-[10px] font-semibold cursor-pointer border border-border bg-surface text-secondary hover:text-foreground",
                            OnClick = e =>
                            {
                                e.StopPropagation();
                                ctx.SetValue(p);
                                Toasts?.Show("Preset applied", p, ToastTone.Success, 1400);
                            },
                        };
                        btn.Attributes["type"] = "button";
                        btns.Add(btn);
                    }
                    return new Div { Class = "flex items-center gap-1", Children = btns };
                },
                PropertyChanged = (key, val) =>
                {
                    switch (key)
                    {
                        case "preset" when val is string s: _preset.Value = s; break;
                        case "fps" when val is double d: _fps.Value = d; break;
                        case "vsync" when val is bool b: _vsync.Value = b; break;
                    }
                },
            };
        }
    }
}
