using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSlider = AwA.Arc.Slider;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="ProgressRing"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the batch fallback.
/// Mirrors <c>TKCode.Arc.Gallery/Demos/Progress/ProgressRing/{Overview,Sizes,Determinate,CustomContent}.axaml</c>.
/// </summary>
public static partial class ProgressRingDemo
{
    private static readonly PlaygroundChoice[] s_sizeChoices =
    [
        new("Small", "Small"),
        new("Medium", "Medium"),
        new("Large", "Large"),
    ];

    private static readonly PlaygroundChoice[] s_toneChoices =
    [
        new("Accent", "Accent"),
        new("Success", "Success"),
        new("Warning", "Warning"),
        new("Danger", "Danger"),
        new("Neutral", "Neutral"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("progress-ring", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Overview",
                "Indeterminate comet loading, determinate spring-smoothed progress with tabular percentage readout, and 100% completion state with Success crossfade and checkmark.",
                _ => new OverviewDemo(),
                """
                new Div
                {
                    Class = "flex flex-row items-center justify-center gap-7",
                    Children =
                    [
                        new ProgressRing { IsIndeterminate = true, Label = "Loading" },
                        new ProgressRing { Value = 68, IsValueVisible = true, Label = "Uploading" },
                        new ProgressRing { Value = 100, IsValueVisible = true, Label = "Complete" },
                    ],
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Sizes",
                "Choose ControlSize.Small (20 px / 2 px stroke), ControlSize.Medium (40 px / 3 px stroke, default), or ControlSize.Large (64 px / 4 px stroke), scaling automatically in Compact density.",
                _ => new SizesDemo(),
                """
                new Div
                {
                    Class = "flex flex-row items-center justify-center gap-6",
                    Children =
                    [
                        new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Small, Label = "Small" },
                        new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Medium, Label = "Medium" },
                        new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Large, Label = "Large" },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Determinate progress",
                "One smooth spring (ArcSpring.Smooth) drives both the clockwise rounded arc and the tabular center percentage. Reaching 100% transitions to Success after 200 ms and reveals the completion checkmark.",
                _ => new DeterminateDemo(),
                """
                new Div
                {
                    Class = "flex w-[280px] flex-col items-center gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-row items-center justify-center gap-6",
                            Children =
                            [
                                new ProgressRing { Value = value, SizePreset = ControlSize.Medium, IsValueVisible = true },
                                new ProgressRing { Value = value, SizePreset = ControlSize.Large, IsValueVisible = true },
                            ],
                        },
                        new Slider { Min = 0, Max = 100, Value = value, ValueChanged = v => value = v },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Custom content",
                "Set Content (or CenterContent) to place custom counts, metrics, or icons inside the ring. Custom content takes precedence over the built-in percentage readout.",
                _ => new CustomContentDemo(),
                """
                new Div
                {
                    Class = "flex flex-row items-center justify-center gap-7",
                    Children =
                    [
                        new ProgressRing
                        {
                            Value = 3,
                            Maximum = 5,
                            SizePreset = ControlSize.Large,
                            Label = "Files synced",
                            Content = new Text("3/5") { Class = "text-[13px] font-medium text-foreground" },
                        },
                        new ProgressRing
                        {
                            Value = 82,
                            SizePreset = ControlSize.Large,
                            Thickness = 5,
                            Label = "Storage",
                            Content = new Text("82%") { Class = "text-[13px] font-medium text-foreground" },
                        },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Semantic tones",
                "Pair Accent, Success, Warning, Danger, and Neutral tones with determinate or indeterminate rings to convey operational status at a glance.",
                _ => new TonesDemo(),
                """
                new ProgressRing { Value = 72, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Accent, IsValueVisible = true, Label = "Build" };
                new ProgressRing { Value = 100, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Success, IsValueVisible = true, Label = "Tests" };
                new ProgressRing { Value = 38, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Warning, IsValueVisible = true, Label = "Quota" };
                new ProgressRing { Value = 86, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Danger, IsValueVisible = true, Label = "Disk" };
                new ProgressRing { Value = 54, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Neutral, IsValueVisible = true, Label = "Archive" };
                """),
        ],
        [
            new("Value", "double", "0", "Current progress value clamped to [Minimum, Maximum]."),
            new("Minimum / Min", "double", "0", "Lower bound of the determinate range."),
            new("Maximum / Max", "double", "100", "Upper bound of the determinate range."),
            new("IsIndeterminate / Indeterminate", "bool", "false", "Switches to a continuous comet loading ring (breathes in opacity under reduced motion)."),
            new("SizePreset", "ControlSize", "Medium", "Preset ring size: Small (20 px), Medium (40 px), or Large (64 px); adapts to Compact density."),
            new("Size", "float", "40 (from preset)", "Optional explicit outer diameter in logical pixels overriding SizePreset."),
            new("Thickness / StrokeWidth", "double / float", "3 (from preset)", "Stroke thickness of the circular track and indicator arc."),
            new("Tone", "ProgressRingTone", "Accent", "Semantic indicator tone: Accent, Success, Warning, Danger, or Neutral."),
            new("IsValueVisible / ShowValue", "bool / bool?", "true when >= 40 px", "Shows tabular center percentage (and completion check at 100%) in determinate mode."),
            new("ShowCompleteCheck", "bool?", "auto", "Overrides the 200 ms delayed Success crossfade and Lucide completion checkmark at 100%."),
            new("Label", "string?", "null", "Optional visible label centered below the ring; also supplies the accessible name."),
            new("ValueFormatter", "Func<double, string>?", "null", "Optional custom text formatter for the built-in center readout."),
            new("Content / CenterContent", "Node?", "null", "Custom node centered inside the ring; takes precedence over the built-in readout."),
            new("Percentage", "int (read-only)", "0..100", "Computed whole percentage clamped to 0–100."),
            new("IsComplete", "bool (read-only)", "false", "True when determinate Percentage reaches 100."),
        ],
        Guidance: "Use ProgressRing when a compact circular footprint communicates ongoing activity or measurable completion better than a full-width Progress bar. Keep rings read-only (non-focusable) and pair with a short Label so assistive technology announces both name and current status.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "ProgressRing",
        [
            new PlaygroundKnob("Value", PlaygroundKnobKind.Number, 68.0, Group: "Progress", Min: 0, Max: 100, Step: 1, IsInteger: true),
            new PlaygroundKnob("SizePreset", PlaygroundKnobKind.Choice, "Large", Group: "Appearance", Choices: s_sizeChoices),
            new PlaygroundKnob("Tone", PlaygroundKnobKind.Choice, "Accent", Group: "Appearance", Choices: s_toneChoices),
            new PlaygroundKnob("Thickness", PlaygroundKnobKind.Number, 4.0, Group: "Appearance", Min: 2, Max: 8, Step: 0.5),
            new PlaygroundKnob("IsIndeterminate", PlaygroundKnobKind.Switch, false, Group: "State"),
            new PlaygroundKnob("IsValueVisible", PlaygroundKnobKind.Switch, true, Group: "Content"),
            new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Uploading", Group: "Content"),
        ],
        (knobs, _) =>
        {
            double value = GetDouble(knobs, "Value", 68.0);
            var sizePreset = ParseSize(GetString(knobs, "SizePreset", "Large"));
            var tone = ParseTone(GetString(knobs, "Tone", "Accent"));
            double thickness = GetDouble(knobs, "Thickness", 4.0);
            bool indeterminate = GetBool(knobs, "IsIndeterminate", false);
            bool showValue = GetBool(knobs, "IsValueVisible", true);
            string label = GetString(knobs, "Label", "Uploading");

            return new ProgressRing
            {
                Value = value,
                SizePreset = sizePreset,
                Tone = tone,
                Thickness = thickness,
                IsIndeterminate = indeterminate,
                IsValueVisible = showValue,
                Label = string.IsNullOrEmpty(label) ? null : label,
            };
        },
        knobs =>
        {
            double value = GetDouble(knobs, "Value", 68.0);
            string size = GetString(knobs, "SizePreset", "Large");
            string tone = GetString(knobs, "Tone", "Accent");
            double thickness = GetDouble(knobs, "Thickness", 4.0);
            bool indeterminate = GetBool(knobs, "IsIndeterminate", false);
            bool showValue = GetBool(knobs, "IsValueVisible", true);
            string label = GetString(knobs, "Label", "Uploading");

            var parts = new List<string>();
            if (indeterminate) parts.Add("IsIndeterminate=\"true\"");
            else parts.Add(string.Create(CultureInfo.InvariantCulture, $"Value=\"{value:0}\""));
            if (size != "Medium") parts.Add($"SizePreset=\"ControlSize.{size}\"");
            if (tone != "Accent") parts.Add($"Tone=\"ProgressRingTone.{tone}\"");
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"Thickness=\"{thickness:0.#}\""));
            if (!indeterminate) parts.Add($"IsValueVisible=\"{(showValue ? "true" : "false")}\"");
            if (!string.IsNullOrEmpty(label)) parts.Add($"Label=\"{label}\"");
            return "@using AwA.Arc\n\n<ProgressRing " + string.Join(" ", parts) + " />";
        },
        knobs =>
        {
            double value = GetDouble(knobs, "Value", 68.0);
            string size = GetString(knobs, "SizePreset", "Large");
            string tone = GetString(knobs, "Tone", "Accent");
            double thickness = GetDouble(knobs, "Thickness", 4.0);
            bool indeterminate = GetBool(knobs, "IsIndeterminate", false);
            bool showValue = GetBool(knobs, "IsValueVisible", true);
            string label = GetString(knobs, "Label", "Uploading");

            var lines = new List<string>();
            if (indeterminate) lines.Add("    IsIndeterminate = true,");
            else lines.Add(string.Create(CultureInfo.InvariantCulture, $"    Value = {value:0},"));
            if (size != "Medium") lines.Add($"    SizePreset = ControlSize.{size},");
            if (tone != "Accent") lines.Add($"    Tone = ProgressRingTone.{tone},");
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"    Thickness = {thickness:0.#},"));
            if (!indeterminate) lines.Add($"    IsValueVisible = {(showValue ? "true" : "false")},");
            if (!string.IsNullOrEmpty(label)) lines.Add($"    Label = \"{label}\",");
            return "new ProgressRing\n{\n" + string.Join("\n", lines) + "\n};";
        });

    private static double GetDouble(IReadOnlyDictionary<string, object> knobs, string key, double fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToDouble(val, CultureInfo.InvariantCulture) : fallback;

    private static bool GetBool(IReadOnlyDictionary<string, object> knobs, string key, bool fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToBoolean(val, CultureInfo.InvariantCulture) : fallback;

    private static string GetString(IReadOnlyDictionary<string, object> knobs, string key, string fallback)
        => knobs.TryGetValue(key, out var val) && val is not null ? Convert.ToString(val, CultureInfo.InvariantCulture) ?? fallback : fallback;

    private static ControlSize ParseSize(string name) => name switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static ProgressRingTone ParseTone(string name) => name switch
    {
        "Success" => ProgressRingTone.Success,
        "Warning" => ProgressRingTone.Warning,
        "Danger" => ProgressRingTone.Danger,
        "Neutral" => ProgressRingTone.Neutral,
        _ => ProgressRingTone.Accent,
    };

    /// <summary>Official ArcGallery Overview.axaml demo: Loading (indeterminate), Uploading (68%), Complete (100%).</summary>
    public sealed partial class OverviewDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex flex-row flex-wrap items-center justify-center gap-7",
            Children =
            [
                new ProgressRing { IsIndeterminate = true, Label = "Loading" },
                new ProgressRing { Value = 68, IsValueVisible = true, Label = "Uploading" },
                new ProgressRing { Value = 100, IsValueVisible = true, Label = "Complete" },
            ],
        };
    }

    /// <summary>Official ArcGallery Sizes.axaml demo: Small (20 px), Medium (40 px), Large (64 px) indeterminate rings.</summary>
    public sealed partial class SizesDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex flex-row flex-wrap items-end justify-center gap-6",
            Children =
            [
                new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Small, Label = "Small" },
                new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Medium, Label = "Medium" },
                new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Large, Label = "Large" },
            ],
        };
    }

    /// <summary>Official ArcGallery Determinate.axaml demo: Slider driving Medium &amp; Large rings simultaneously.</summary>
    public sealed partial class DeterminateDemo : Component
    {
        private readonly State<double> _value = new(64);

        /// <summary>Initial percentage value for deterministic test/snapshot setup.</summary>
        public double InitialValue { get; set; } = 64;

        private bool _syncedInitial;

        protected override Node Build()
        {
            if (!_syncedInitial)
            {
                _syncedInitial = true;
                _value.Value = Math.Clamp(InitialValue, 0, 100);
            }

            double current = _value.Value;
            return new Div
            {
                Class = "flex w-[280px] flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-row items-center justify-center gap-6",
                        Children =
                        [
                            new ProgressRing { Value = current, SizePreset = ControlSize.Medium, IsValueVisible = true },
                            new ProgressRing { Value = current, SizePreset = ControlSize.Large, IsValueVisible = true },
                        ],
                    },
                    new ArcSlider
                    {
                        Min = 0,
                        Max = 100,
                        Step = 1,
                        Value = current,
                        ValueChanged = v => _value.Value = v,
                    },
                    new Div
                    {
                        Class = "flex flex-row items-center justify-center gap-1.5",
                        Children =
                        [
                            BuildPresetButton("0%", 0),
                            BuildPresetButton("35%", 35),
                            BuildPresetButton("64%", 64),
                            BuildPresetButton("100%", 100),
                        ],
                    },
                ],
            };
        }

        private Node BuildPresetButton(string label, double target) => new ArcButton
        {
            Variant = Math.Abs(_value.Value - target) < 0.5 ? ButtonVariant.Primary : ButtonVariant.Ghost,
            Size = ControlSize.Small,
            Children = [new UIText(label)],
            OnClick = _ => _value.Value = target,
        };
    }

    /// <summary>Official ArcGallery CustomContent.axaml demo: custom 3/5 fraction and 5 px thick Storage ring.</summary>
    public sealed partial class CustomContentDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex flex-row flex-wrap items-center justify-center gap-7",
            Children =
            [
                new ProgressRing
                {
                    Value = 3,
                    Maximum = 5,
                    SizePreset = ControlSize.Large,
                    Label = "Files synced",
                    Content = new UIText("3/5")
                    {
                        Class = "text-[13px] font-medium text-foreground tabular-nums",
                    },
                },
                new ProgressRing
                {
                    Value = 82,
                    SizePreset = ControlSize.Large,
                    Thickness = 5,
                    Label = "Storage",
                    Content = new UIText("82%")
                    {
                        Class = "text-[13px] font-medium text-foreground tabular-nums",
                    },
                },
            ],
        };
    }

    /// <summary>Multi-tone semantic showcase across Accent, Success, Warning, Danger, and Neutral.</summary>
    public sealed partial class TonesDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex flex-row flex-wrap items-center justify-center gap-6",
            Children =
            [
                new ProgressRing { Value = 72, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Accent, IsValueVisible = true, Label = "Build" },
                new ProgressRing { Value = 100, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Success, IsValueVisible = true, Label = "Tests" },
                new ProgressRing { Value = 38, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Warning, IsValueVisible = true, Label = "Quota" },
                new ProgressRing { Value = 86, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Danger, IsValueVisible = true, Label = "Disk" },
                new ProgressRing { Value = 54, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Neutral, IsValueVisible = true, Label = "Archive" },
            ],
        };
    }
}
