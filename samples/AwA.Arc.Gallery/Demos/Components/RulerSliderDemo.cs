using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="RulerSlider"/>, porting every official ArcGallery demo
/// (<c>Height.axaml</c>, <c>FineSteps.axaml</c>, <c>Formatted.axaml</c>, <c>Disabled.axaml</c>) plus an
/// interactive playground and full API reference.
/// </summary>
public static partial class RulerSliderDemo
{
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ruler-slider", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Height",
                "A tape of ticks sliding under a fixed accent needle: drag 1:1, flick to coast onto a tick, pull past either end to rubber-band back, tap any tick to glide there, or double-click to reset.",
                _ => new HeightDemo(),
                """
                new RulerSlider
                {
                    Label = "Height",
                    Unit = "cm",
                    Minimum = 120,
                    Maximum = 220,
                    DefaultValue = 172,
                    Class = "max-w-[460px]",
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Steps, ticks and spacing",
                "SmallChange sets the value of one small tick, MajorEvery controls labelled intervals (even values add a half-height midpoint tick), and wider TickSpacing gives finer drag precision.",
                _ => new FineStepsDemo(),
                """
                new RulerSlider
                {
                    Label = "Body weight",
                    Unit = "kg",
                    Minimum = 30,
                    Maximum = 150,
                    SmallChange = 0.5,
                    MajorEvery = 10,
                    TickSpacing = 14,
                    DefaultValue = 72.5,
                    Class = "max-w-[460px]",
                };
                """),
            new ComponentDemoSection(
                "Formatting",
                "ValueFormatter formats the rolling readout, major tick labels, and accessible value text. Digits inside the formatted string still roll smoothly while surrounding symbols like '$' stay put.",
                _ => new FormattedDemo(),
                """
                new RulerSlider
                {
                    Label = "Monthly budget",
                    Minimum = 0,
                    Maximum = 5000,
                    SmallChange = 50,
                    LargeChange = 1000,
                    MajorEvery = 5,
                    DefaultValue = 1500,
                    ValueFormatter = v => $"${v:N0}",
                    Class = "max-w-[460px]",
                };
                """),
            new ComponentDemoSection(
                "Disabled",
                "Disabled renders the ruler at half opacity, blocks drag/wheel/keyboard input, and removes it from the tab order.",
                _ => new DisabledDemo(),
                """
                new RulerSlider
                {
                    Label = "Saved height",
                    Unit = "cm",
                    Minimum = 120,
                    Maximum = 220,
                    DefaultValue = 165,
                    Disabled = true,
                    Class = "max-w-[460px]",
                };
                """),
        ],
        [
            new("Label", "string?", "null", "Centered header label above the readout; also serves as the slider's accessible name."),
            new("Unit", "string?", "null", "Unit shown after the rolling readout (e.g. \"cm\", \"kg\") and spoken with the value."),
            new("Value / DefaultValue", "double?", "null", "Controlled numeric value or initial uncontrolled value (also the double-click reset target)."),
            new("Minimum / Min", "double", "0", "Lowest value on the ruler scale."),
            new("Maximum / Max", "double", "100", "Highest value on the ruler scale."),
            new("SmallChange / Step", "double", "1", "Value increment represented by one small tick; the tape always lands on a tick."),
            new("LargeChange / LargeStep", "double?", "Step * MajorEvery", "Distance moved by Shift+Arrow and PageUp/PageDown (defaults to one major interval)."),
            new("MajorEvery", "int", "10", "Small ticks between labelled major ticks; even values add a taller midpoint tick."),
            new("TickSpacing", "float", "10", "Logical pixels between adjacent small ticks; wider spacing offers finer control."),
            new("ValueFormatter", "Func<double, string>?", "null", "Formats the readout, major tick labels, and accessible value text while preserving digit roll."),
            new("Disabled", "bool", "false", "Renders at 50% opacity, disables interaction, and removes the control from tab order."),
            new("ShowStepButtons", "bool", "false", "Optionally reveals subtle −/+ stepper buttons flanking the readout."),
            new("ValueChanged", "Action<double>?", "null", "Fires for every tick that passes under the center needle during drag, coast, tap, wheel, or keys."),
            new("ValueCommitted", "Action<double>?", "null", "Fires once the tape settles after a drag or flick, and immediately for a tap, wheel settle, or key."),
        ],
        Guidance: "Use RulerSlider when users adjust a single measurement across a wide scale where fine local precision and real-world units matter (height, weight, budget, focal length). Use Slider or ElasticSlider when seeing the entire range at once is important, or NumberField when users want to type an exact number.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "RulerSlider",
        [
            new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Height", Group: "Content"),
            new PlaygroundKnob("Unit", PlaygroundKnobKind.Text, "cm", Group: "Content", Presets: ["cm", "kg", "mm", "°"]),
            new PlaygroundKnob("MajorEvery", PlaygroundKnobKind.Number, 10.0, Group: "Scale", Min: 2, Max: 20, Step: 1, IsInteger: true),
            new PlaygroundKnob("TickSpacing", PlaygroundKnobKind.Number, 10.0, Group: "Scale", Min: 6, Max: 20, Step: 1, IsInteger: true),
            new PlaygroundKnob("ShowStepButtons", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
            new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
        ],
        (knobs, _) =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Height";
            string unit = knobs.TryGetValue("Unit", out var uv) ? Convert.ToString(uv, CultureInfo.InvariantCulture) ?? "" : "cm";
            int majorEvery = knobs.TryGetValue("MajorEvery", out var me) ? Convert.ToInt32(me, CultureInfo.InvariantCulture) : 10;
            float spacing = knobs.TryGetValue("TickSpacing", out var ts) ? Convert.ToSingle(ts, CultureInfo.InvariantCulture) : 10f;
            bool showStep = knobs.TryGetValue("ShowStepButtons", out var sb) && Convert.ToBoolean(sb, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);

            return new HeightDemo
            {
                CustomLabel = label,
                CustomUnit = unit,
                MajorEvery = Math.Max(2, majorEvery),
                TickSpacing = Math.Clamp(spacing, 6f, 24f),
                ShowStepButtons = showStep,
                Disabled = disabled,
            };
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Height";
            string unit = knobs.TryGetValue("Unit", out var uv) ? Convert.ToString(uv, CultureInfo.InvariantCulture) ?? "" : "cm";
            int majorEvery = knobs.TryGetValue("MajorEvery", out var me) ? Convert.ToInt32(me, CultureInfo.InvariantCulture) : 10;
            float spacing = knobs.TryGetValue("TickSpacing", out var ts) ? Convert.ToSingle(ts, CultureInfo.InvariantCulture) : 10f;
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            string disabledAttr = disabled ? " Disabled=\"true\"" : "";
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<RulerSlider Label=\"{label}\" Unit=\"{unit}\" Minimum=\"120\" Maximum=\"220\" DefaultValue=\"172\" MajorEvery=\"{majorEvery}\" TickSpacing=\"{spacing:0}\"{disabledAttr} />");
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Height";
            string unit = knobs.TryGetValue("Unit", out var uv) ? Convert.ToString(uv, CultureInfo.InvariantCulture) ?? "" : "cm";
            int majorEvery = knobs.TryGetValue("MajorEvery", out var me) ? Convert.ToInt32(me, CultureInfo.InvariantCulture) : 10;
            float spacing = knobs.TryGetValue("TickSpacing", out var ts) ? Convert.ToSingle(ts, CultureInfo.InvariantCulture) : 10f;
            bool showStep = knobs.TryGetValue("ShowStepButtons", out var sb) && Convert.ToBoolean(sb, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            string extra = (showStep ? "\n    ShowStepButtons = true," : "") + (disabled ? "\n    Disabled = true," : "");
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new RulerSlider
                {
                    Label = "{{label}}",
                    Unit = "{{unit}}",
                    Minimum = 120,
                    Maximum = 220,
                    DefaultValue = 172,
                    MajorEvery = {{majorEvery}},
                    TickSpacing = {{spacing:0}},{{extra}}
                };
                """);
        });

    private static string FormatDollars(double value)
        => string.Create(s_culture, $"${value:N0}");

    /// <summary>Official ArcGallery <c>Height.axaml</c> hero demo with live status readout and quick reset.</summary>
    public sealed partial class HeightDemo : Component
    {
        private readonly State<double> _value = new(172);
        private readonly State<bool> _committed = new(true);

        public string? CustomLabel { get; set; } = "Height";
        public string? CustomUnit { get; set; } = "cm";
        public int MajorEvery { get; set; } = 10;
        public float TickSpacing { get; set; } = 10f;
        public bool ShowStepButtons { get; set; }
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            string phase = _committed.Value ? "Committed" : "Sliding";
            string suffix = string.IsNullOrEmpty(CustomUnit) ? "" : " " + CustomUnit;
            string status = string.Create(s_culture, $"{phase}: {_value.Value:N0}{suffix}");

            return new Div
            {
                Class = "flex w-full max-w-[460px] flex-col items-center gap-4",
                Children =
                [
                    new RulerSlider
                    {
                        Label = CustomLabel,
                        Unit = CustomUnit,
                        Minimum = 120,
                        Maximum = 220,
                        SmallChange = 1,
                        MajorEvery = MajorEvery,
                        TickSpacing = TickSpacing,
                        Value = _value.Value,
                        DefaultValue = 172,
                        ShowStepButtons = ShowStepButtons,
                        Disabled = Disabled,
                        ValueChanged = v =>
                        {
                            _value.Value = v;
                            _committed.Value = false;
                        },
                        ValueCommitted = v =>
                        {
                            _value.Value = v;
                            _committed.Value = true;
                        },
                    },
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-3",
                        Children =
                        [
                            new UIText(status) { Class = "text-xs tabular-nums text-muted" },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = Disabled,
                                Children = [new UIText("Reset to 172")],
                                OnClick = _ =>
                                {
                                    _value.Value = 172;
                                    _committed.Value = true;
                                },
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery <c>FineSteps.axaml</c> demo: Body weight (30–150 kg, 0.5 kg steps, 14 px spacing).</summary>
    public sealed partial class FineStepsDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col items-center",
            Children =
            [
                new RulerSlider
                {
                    Label = "Body weight",
                    Unit = "kg",
                    Minimum = 30,
                    Maximum = 150,
                    SmallChange = 0.5,
                    MajorEvery = 10,
                    TickSpacing = 14f,
                    DefaultValue = 72.5,
                },
            ],
        };
    }

    /// <summary>Official ArcGallery <c>Formatted.axaml</c> demo: Monthly budget ($0–$5,000, $50 steps, custom dollar formatter).</summary>
    public sealed partial class FormattedDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col items-center",
            Children =
            [
                new RulerSlider
                {
                    Label = "Monthly budget",
                    Minimum = 0,
                    Maximum = 5000,
                    SmallChange = 50,
                    LargeChange = 1000,
                    MajorEvery = 5,
                    DefaultValue = 1500,
                    ValueFormatter = FormatDollars,
                },
            ],
        };
    }

    /// <summary>Official ArcGallery <c>Disabled.axaml</c> demo: Saved height (120–220 cm, 165 cm, Disabled).</summary>
    public sealed partial class DisabledDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col items-center",
            Children =
            [
                new RulerSlider
                {
                    Label = "Saved height",
                    Unit = "cm",
                    Minimum = 120,
                    Maximum = 220,
                    DefaultValue = 165,
                    Disabled = true,
                },
            ],
        };
    }
}
