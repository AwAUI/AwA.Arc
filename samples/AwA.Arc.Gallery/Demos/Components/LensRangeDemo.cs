using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="LensRange"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// </summary>
public static partial class LensRangeDemo
{
    private static readonly LensRangePreset[] s_salaryPresets =
    [
        new(45_000, "Entry"),
        new(85_000, "Median"),
        new(135_000, "Top quarter"),
    ];

    private static readonly LensRangePreset[] s_hourPresets =
    [
        new(6, "Dawn"),
        new(12, "Noon"),
        new(18, "Dusk"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("lens-range", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Annual salary",
                "Dual-thumb range scale with Gaussian dock magnification under each thumb, magnetic reference stops, and live committed/adjusting status readout.",
                _ => new AnnualSalaryDemo(),
                """
                new LensRange
                {
                    Label = "Annual salary",
                    Minimum = 30_000,
                    Maximum = 180_000,
                    Step = 2_500,
                    RangeStart = start,
                    RangeEnd = end,
                    MinStepsBetweenThumbs = 2,
                    ValueFormatter = v => $"€{v / 1000.0:0.#}k",
                    Presets =
                    [
                        new LensRangePreset(45_000, "Entry"),
                        new LensRangePreset(85_000, "Median"),
                        new LensRangePreset(135_000, "Top quarter"),
                    ],
                    OnValueChanged = (s, e) => UpdateStatus(s, e, committed: false),
                    OnValueCommitted = (s, e) => UpdateStatus(s, e, committed: true),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Fused bubbles",
                "When the two thumbs approach within 8 px of each other's bubble edges, the floating pills grow a smooth center bridge and fuse into one combined range pill with hysteresis.",
                _ => new FusedBubblesDemo(),
                """
                new LensRange
                {
                    Label = "Target salary band",
                    Minimum = 40_000,
                    Maximum = 160_000,
                    Step = 2_000,
                    RangeStart = 78_000,
                    RangeEnd = 86_000,
                    ValueFormatter = v => $"€{v / 1000.0:0.#}k",
                };
                """),
            new ComponentDemoSection(
                "Custom formatting & disabled state",
                "Format values with any lambda (such as hours of the day) alongside magnetic stops, or lock the range with Disabled.",
                _ => new Div
                {
                    Class = "flex w-full max-w-[520px] flex-col gap-5 rounded-panel border border-border bg-surface p-5",
                    Children =
                    [
                        new LensRange
                        {
                            Label = "Quiet hours",
                            Minimum = 0,
                            Maximum = 24,
                            Step = 1,
                            DefaultStart = 9,
                            DefaultEnd = 18,
                            ValueFormatter = h => string.Create(CultureInfo.InvariantCulture, $"{h:00}:00"),
                            Presets = s_hourPresets,
                        },
                        new LensRange
                        {
                            Label = "Locked SLA band",
                            Minimum = 0,
                            Maximum = 100,
                            Step = 5,
                            DefaultStart = 20,
                            DefaultEnd = 80,
                            ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:0}%"),
                            Disabled = true,
                        },
                    ],
                },
                """
                new LensRange
                {
                    Label = "Quiet hours",
                    Minimum = 0,
                    Maximum = 24,
                    Step = 1,
                    DefaultStart = 9,
                    DefaultEnd = 18,
                    ValueFormatter = h => $"{h:00}:00",
                    Presets = [new(6, "Dawn"), new(12, "Noon"), new(18, "Dusk")],
                };
                """),
        ],
        [
            new("Label", "string?", "\"Range\"", "Visible label above the scale; set null or empty to collapse the header row."),
            new("Minimum / Min", "double", "0", "Lowest numeric value on the scale."),
            new("Maximum / Max", "double", "100", "Highest numeric value on the scale."),
            new("Step", "double", "1", "Step increment values snap to, counted from Minimum."),
            new("LargeStep", "double?", "null", "Shift+Arrow / PageUp / PageDown increment; defaults to 1/10 of span snapped to Step."),
            new("MinStepsBetweenThumbs", "int", "0", "Minimum enforced separation between thumbs, expressed in Step increments."),
            new("RangeStart / RangeEnd", "double?", "null", "Controlled lower and upper bounds; omit for uncontrolled mode."),
            new("DefaultStart / DefaultEnd", "double", "25% / 75%", "Initial uncontrolled bounds (defaults to the snapped middle half)."),
            new("Presets", "IReadOnlyList<LensRangePreset>?", "null", "Magnetic single-value stops (value, label) or quick-select range presets (label, start, end)."),
            new("MagnetRadius", "double", "16", "Horizontal magnetic pull radius in logical px (<= 0 disables pull while keeping clickable labels)."),
            new("ValueFormatter", "Func<double, string>?", "null", "Formats floating bubble readouts and accessible valuetext."),
            new("MinThumbLabel / MaxThumbLabel", "string?", "null", "Accessible names for lower/upper thumbs (default \"{Label}, minimum/maximum\")."),
            new("AccentColor", "Color?", "null", "Optional override for in-range ticks and held preset stops (defaults to ControlOn)."),
            new("Disabled", "bool", "false", "Disables pointer dragging, keyboard stepping, and preset activation."),
            new("OnValueChanged / RangeChanged", "Action<double, double>?", "null", "Invoked whenever either bound updates during drag, keys, presets, or SetRange."),
            new("OnValueCommitted", "Action<double, double>?", "null", "Invoked when a drag releases, a key updates a thumb, or a preset is activated."),
        ],
        Guidance: "Use LensRange when users choose a numeric band where fine local precision matters around both endpoints. Pair magnetic presets with well-known domain landmarks (Entry, Median, Top quarter) so users can snap effortlessly without losing continuous control.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "LensRange",
        [
            new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Annual salary", Group: "Content"),
            new PlaygroundKnob("MinStepsBetweenThumbs", PlaygroundKnobKind.Number, 2.0, Group: "Behavior", Min: 0, Max: 10, Step: 1, IsInteger: true),
            new PlaygroundKnob("MagnetRadius", PlaygroundKnobKind.Number, 16.0, Group: "Behavior", Min: 0, Max: 32, Step: 2, IsInteger: true),
            new PlaygroundKnob("ShowPresets", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
        ],
        (knobs, _) =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Annual salary";
            int minSteps = knobs.TryGetValue("MinStepsBetweenThumbs", out var ms) ? Convert.ToInt32(ms, CultureInfo.InvariantCulture) : 2;
            double magnet = knobs.TryGetValue("MagnetRadius", out var mr) ? Convert.ToDouble(mr, CultureInfo.InvariantCulture) : 16.0;
            bool showPresets = !knobs.TryGetValue("ShowPresets", out var sp) || Convert.ToBoolean(sp, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);

            return new AnnualSalaryDemo
            {
                CustomLabel = label,
                MinSteps = minSteps,
                MagnetRadius = magnet,
                ShowPresets = showPresets,
                Disabled = disabled,
            };
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Annual salary";
            int minSteps = knobs.TryGetValue("MinStepsBetweenThumbs", out var ms) ? Convert.ToInt32(ms, CultureInfo.InvariantCulture) : 2;
            double magnet = knobs.TryGetValue("MagnetRadius", out var mr) ? Convert.ToDouble(mr, CultureInfo.InvariantCulture) : 16.0;
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<LensRange Label=\"{label}\" Minimum=\"30000\" Maximum=\"180000\" Step=\"2500\" MinStepsBetweenThumbs=\"{minSteps}\" MagnetRadius=\"{magnet:0}\" Disabled=\"{(disabled ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Annual salary";
            int minSteps = knobs.TryGetValue("MinStepsBetweenThumbs", out var ms) ? Convert.ToInt32(ms, CultureInfo.InvariantCulture) : 2;
            double magnet = knobs.TryGetValue("MagnetRadius", out var mr) ? Convert.ToDouble(mr, CultureInfo.InvariantCulture) : 16.0;
            bool showPresets = !knobs.TryGetValue("ShowPresets", out var sp) || Convert.ToBoolean(sp, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            string presetsLine = showPresets
                ? "\n    Presets = [new(45_000, \"Entry\"), new(85_000, \"Median\"), new(135_000, \"Top quarter\")],"
                : "";
            string disabledLine = disabled ? "\n    Disabled = true," : "";
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new LensRange
                {
                    Label = "{{label}}",
                    Minimum = 30_000,
                    Maximum = 180_000,
                    Step = 2_500,
                    DefaultStart = 55_000,
                    DefaultEnd = 115_000,
                    MinStepsBetweenThumbs = {{minSteps}},
                    MagnetRadius = {{magnet:0}},
                    ValueFormatter = v => $"€{v / 1000.0:0.#}k",{{presetsLine}}{{disabledLine}}
                };
                """);
        });

    private static string FormatEuro(double value)
        => string.Create(CultureInfo.InvariantCulture, $"€{value / 1000.0:0.#}k");

    /// <summary>Official ArcGallery Preview.axaml demo: Annual salary band with magnetic presets and Reset band.</summary>
    public sealed partial class AnnualSalaryDemo : Component
    {
        private readonly State<double> _start = new(55_000);
        private readonly State<double> _end = new(115_000);
        private readonly State<bool> _committed = new(true);

        public string? CustomLabel { get; set; } = "Annual salary";
        public int MinSteps { get; set; } = 2;
        public double MagnetRadius { get; set; } = 16.0;
        public bool ShowPresets { get; set; } = true;
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            string prefix = _committed.Value ? "Committed" : "Adjusting";
            string statusText = $"{prefix}: {FormatEuro(_start.Value)} – {FormatEuro(_end.Value)}";

            return new Div
            {
                Class = "flex w-full max-w-[520px] flex-col gap-4 rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new LensRange
                    {
                        Label = CustomLabel,
                        Minimum = 30_000,
                        Maximum = 180_000,
                        Step = 2_500,
                        RangeStart = _start.Value,
                        RangeEnd = _end.Value,
                        MinStepsBetweenThumbs = MinSteps,
                        MagnetRadius = MagnetRadius,
                        Disabled = Disabled,
                        ValueFormatter = FormatEuro,
                        Presets = ShowPresets ? s_salaryPresets : null,
                        OnValueChanged = (s, e) =>
                        {
                            _start.Value = s;
                            _end.Value = e;
                            _committed.Value = false;
                        },
                        OnValueCommitted = (s, e) =>
                        {
                            _start.Value = s;
                            _end.Value = e;
                            _committed.Value = true;
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3",
                        Children =
                        [
                            new UIText(statusText)
                            {
                                Class = "truncate text-xs tabular-nums text-muted",
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = Disabled,
                                Children = [new UIText("Reset band")],
                                OnClick = _ =>
                                {
                                    _start.Value = 55_000;
                                    _end.Value = 115_000;
                                    _committed.Value = true;
                                },
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery FusedBubbles.axaml demo: tight vs wide band showing smooth bubble fusion.</summary>
    public sealed partial class FusedBubblesDemo : Component
    {
        private readonly State<double> _start = new(78_000);
        private readonly State<double> _end = new(86_000);

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[520px] flex-col gap-4 rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new LensRange
                {
                    Label = "Target salary band",
                    Minimum = 40_000,
                    Maximum = 160_000,
                    Step = 2_000,
                    RangeStart = _start.Value,
                    RangeEnd = _end.Value,
                    ValueFormatter = FormatEuro,
                    OnValueChanged = (s, e) =>
                    {
                        _start.Value = s;
                        _end.Value = e;
                    },
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Children = [new UIText("Tight band (fused)")],
                            OnClick = _ =>
                            {
                                _start.Value = 78_000;
                                _end.Value = 86_000;
                            },
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Children = [new UIText("Wide band (split)")],
                            OnClick = _ =>
                            {
                                _start.Value = 54_000;
                                _end.Value = 128_000;
                            },
                        },
                    ],
                },
            ],
        };
    }
}
