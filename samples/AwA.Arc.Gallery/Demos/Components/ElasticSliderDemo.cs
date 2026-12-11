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
/// Dedicated 1:1 ArcGallery showcase for <see cref="ElasticSlider"/>, porting every official ArcGallery demo
/// (<c>RubberBand.axaml</c>, <c>Detents.axaml</c>, <c>FineSteps.axaml</c>, <c>Disabled.axaml</c>, and the
/// official photo-editor adjustments composition) plus an interactive playground and full API reference.
/// </summary>
public static partial class ElasticSliderDemo
{
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    private static readonly IReadOnlyList<SliderMark> s_brightnessMarks =
    [
        new(0, "Off"),
        new(25, "25"),
        new(50, "50"),
        new(75, "75"),
        new(100, "Max"),
    ];

    private static readonly IReadOnlyList<SliderMark> s_zoomMarks =
    [
        new(1),
        new(2),
    ];

    private static readonly IReadOnlyList<SliderMark> s_exposureMarks =
    [
        new(-100, "-100"),
        new(0, "0"),
        new(100, "100"),
    ];

    private static readonly IReadOnlyList<SliderMark> s_contrastMarks =
    [
        new(0),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("elastic-slider", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Rubber band",
                "Drag past either end to feel the track stretch up to 26 px and thin to conserve volume while the end icon pushes outward, then release to snap back on a lively spring (0.5 s, bounce 0.42). A value tag rides the thumb and sways up to 11 degrees with speed.",
                _ => new RubberBandDemo(),
                """
                new ElasticSlider
                {
                    Label = "Volume",
                    DefaultValue = 40,
                    StartIcon = ArcIcons.Minus,
                    EndIcon = ArcIcons.Volume2,
                    ValueFormatter = v => $"{v:0}%",
                    Class = "max-w-[360px]",
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Detents",
                "Marks act as magnetic detents within 7 px while dragging: the thumb clicks onto each mark and its tick pops (1 -> 2.1 -> 1). Labeled marks print under the track and can be clicked directly.",
                _ => new DetentsDemo(),
                """
                new ElasticSlider
                {
                    Label = "Brightness",
                    DefaultValue = 50,
                    StartIcon = ArcIcons.Moon,
                    EndIcon = ArcIcons.Sparkles,
                    Marks =
                    [
                        new SliderMark(0, "Off"),
                        new SliderMark(25, "25"),
                        new SliderMark(50, "50"),
                        new SliderMark(75, "75"),
                        new SliderMark(100, "Max"),
                    ],
                    Class = "max-w-[360px]",
                };
                """),
            new ComponentDemoSection(
                "Steps and format",
                "SmallChange sets the snapping step, ValueFormatter formats the readout, floating tag, and spoken value, and unlabeled marks create silent detent ticks without adding a label row.",
                _ => new FineStepsDemo(),
                """
                new ElasticSlider
                {
                    Label = "Zoom",
                    Minimum = 0.5,
                    Maximum = 3,
                    SmallChange = 0.1,
                    DefaultValue = 1,
                    StartIcon = ArcIcons.ZoomOut,
                    EndIcon = ArcIcons.ZoomIn,
                    ValueFormatter = v => $"{v:0.0}×",
                    Marks = [new SliderMark(1), new SliderMark(2)],
                    Class = "max-w-[360px]",
                };
                """),
            new ComponentDemoSection(
                "Photo editor adjustments",
                "A multi-slider inspector combining labeled neutral detents, an unlabeled zero detent for contrast, and a clean unmarked layer opacity track.",
                _ => new PhotoAdjustmentsDemo(),
                """
                new ElasticSlider
                {
                    Label = "Exposure",
                    Minimum = -100,
                    Maximum = 100,
                    DefaultValue = 25,
                    StartIcon = ArcIcons.Moon,
                    EndIcon = ArcIcons.Sun,
                    Marks = [new(-100, "-100"), new(0, "0"), new(100, "100")],
                };
                """),
            new ComponentDemoSection(
                "Disabled",
                "Disabled renders the slider at 50% opacity, shows a not-allowed cursor, removes it from the tab order, and ignores pointer and keyboard input.",
                _ => new DisabledDemo(),
                """
                new ElasticSlider
                {
                    Label = "Contrast",
                    DefaultValue = 30,
                    Disabled = true,
                    Class = "max-w-[360px]",
                };
                """),
        ],
        [
            new("Label", "string?", "null", "Visible label above the track; also serves as the slider's accessible name."),
            new("Value / DefaultValue", "double?", "null", "Controlled numeric value or initial uncontrolled value."),
            new("Minimum / Min", "double", "0", "Lowest value on the track."),
            new("Maximum / Max", "double", "100", "Highest value on the track."),
            new("SmallChange / Step", "double", "1", "Step increment the value snaps to on drag and arrow keys."),
            new("LargeChange / LargeStep", "double?", "Range / 10", "Step for Shift+Arrow and PageUp/PageDown (defaults to a tenth of the range on the step grid)."),
            new("ValueFormatter", "Func<double, string>?", "null", "Formats the readout, floating value tag, and spoken accessibility text."),
            new("IsValueVisible", "bool", "true", "Shows the right-aligned readout beside the label; fades out while the floating tag rides the thumb."),
            new("IsBubbleVisible", "bool", "true", "Shows the floating velocity-swaying value tag above the thumb while dragging or keying."),
            new("ThumbDiameter", "double", "24", "Diameter of the thumb disc in device-independent pixels (swells to 1.28x while dragged)."),
            new("TrackThickness", "double", "8", "Thickness of the track pill in device-independent pixels (thickens +45% on press, thins -32% at max stretch)."),
            new("StartIcon / LeadingIcon", "SvgDocument?", "null", "Icon before the track; pushed outward when stretched past Minimum."),
            new("EndIcon / TrailingIcon", "SvgDocument?", "null", "Icon after the track; pushed outward when stretched past Maximum."),
            new("Marks", "IReadOnlyList<SliderMark>?", "null", "Magnetic detents (7 px reach) with tick pop; labeled marks render clickable labels below the track."),
            new("Disabled / IsEnabled", "bool", "false / true", "Renders at 50% opacity, disables input, and removes the control from tab order."),
            new("ValueChanged", "Action<double>?", "null", "Fires on every step during dragging, keyboard stepping, or mark clicks."),
            new("ValueCommitted", "Action<double>?", "null", "Fires once on release, on a key press that changes the value, or on a clicked mark label."),
        ],
        Guidance: "Use ElasticSlider for a single setting people adjust by feel where physical limit feedback helps (volume, brightness, exposure, opacity). Use Slider for quiet forms, ranges with two thumbs, or repeated rows in a list, and NumberField when exact numeric entry is required.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "ElasticSlider",
        [
            new PlaygroundKnob("Label", PlaygroundKnobKind.Text, "Volume", Group: "Content"),
            new PlaygroundKnob("IsValueVisible", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("IsBubbleVisible", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowIcons", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowDetents", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
            new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
        ],
        (knobs, _) =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Volume";
            bool showValue = !knobs.TryGetValue("IsValueVisible", out var iv) || Convert.ToBoolean(iv, CultureInfo.InvariantCulture);
            bool showBubble = !knobs.TryGetValue("IsBubbleVisible", out var ib) || Convert.ToBoolean(ib, CultureInfo.InvariantCulture);
            bool showIcons = !knobs.TryGetValue("ShowIcons", out var si) || Convert.ToBoolean(si, CultureInfo.InvariantCulture);
            bool showDetents = knobs.TryGetValue("ShowDetents", out var sd) && Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);

            return new RubberBandDemo
            {
                CustomLabel = label,
                IsValueVisible = showValue,
                IsBubbleVisible = showBubble,
                ShowIcons = showIcons,
                ShowDetents = showDetents,
                Disabled = disabled,
            };
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Volume";
            bool showValue = !knobs.TryGetValue("IsValueVisible", out var iv) || Convert.ToBoolean(iv, CultureInfo.InvariantCulture);
            bool showBubble = !knobs.TryGetValue("IsBubbleVisible", out var ib) || Convert.ToBoolean(ib, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            string attrs =
                (!showValue ? " IsValueVisible=\"false\"" : "")
                + (!showBubble ? " IsBubbleVisible=\"false\"" : "")
                + (disabled ? " Disabled=\"true\"" : "");
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<ElasticSlider Label=\"{label}\" DefaultValue=\"40\"{attrs} />");
        },
        knobs =>
        {
            string label = knobs.TryGetValue("Label", out var lv) ? Convert.ToString(lv, CultureInfo.InvariantCulture) ?? "" : "Volume";
            bool showValue = !knobs.TryGetValue("IsValueVisible", out var iv) || Convert.ToBoolean(iv, CultureInfo.InvariantCulture);
            bool showBubble = !knobs.TryGetValue("IsBubbleVisible", out var ib) || Convert.ToBoolean(ib, CultureInfo.InvariantCulture);
            bool showIcons = !knobs.TryGetValue("ShowIcons", out var si) || Convert.ToBoolean(si, CultureInfo.InvariantCulture);
            bool showDetents = knobs.TryGetValue("ShowDetents", out var sd) && Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool disabled = knobs.TryGetValue("Disabled", out var dis) && Convert.ToBoolean(dis, CultureInfo.InvariantCulture);
            string extra =
                (showIcons ? "\n    StartIcon = ArcIcons.Minus,\n    EndIcon = ArcIcons.Volume2," : "")
                + (showDetents ? "\n    Marks = [new(0, \"Off\"), new(50, \"50\"), new(100, \"Max\")]," : "")
                + (!showValue ? "\n    IsValueVisible = false," : "")
                + (!showBubble ? "\n    IsBubbleVisible = false," : "")
                + (disabled ? "\n    Disabled = true," : "");
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new ElasticSlider
                {
                    Label = "{{label}}",
                    DefaultValue = 40,
                    ValueFormatter = v => $"{v:0}%",{{extra}}
                };
                """);
        });

    private static string FormatPercent(double value)
        => string.Create(s_culture, $"{value:0}%");

    private static string FormatZoom(double value)
        => string.Create(s_culture, $"{value:0.0}×");

    /// <summary>Official ArcGallery <c>RubberBand.axaml</c> hero demo: Volume (0–100%, 40%) with live status and reset.</summary>
    public sealed partial class RubberBandDemo : Component
    {
        private readonly State<double> _value = new(40);
        private readonly State<bool> _committed = new(true);

        public string? CustomLabel { get; set; } = "Volume";
        public bool IsValueVisible { get; set; } = true;
        public bool IsBubbleVisible { get; set; } = true;
        public bool ShowIcons { get; set; } = true;
        public bool ShowDetents { get; set; }
        public bool Disabled { get; set; }

        protected override Node Build()
        {
            string phase = _committed.Value ? "Committed" : "Dragging";
            string status = string.Create(s_culture, $"{phase}: {_value.Value:0}%");

            return new Div
            {
                Class = "flex w-full max-w-[360px] flex-col gap-4 pt-6",
                Children =
                [
                    new ElasticSlider
                    {
                        Label = CustomLabel,
                        Value = _value.Value,
                        DefaultValue = 40,
                        IsValueVisible = IsValueVisible,
                        IsBubbleVisible = IsBubbleVisible,
                        StartIcon = ShowIcons ? ArcIcons.Minus : null,
                        EndIcon = ShowIcons ? ArcIcons.Volume2 : null,
                        Marks = ShowDetents ? s_brightnessMarks : null,
                        ValueFormatter = FormatPercent,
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
                                Children = [new UIText("Reset to 40%")],
                                OnClick = _ =>
                                {
                                    _value.Value = 40;
                                    _committed.Value = true;
                                },
                            },
                        ],
                    },
                ],
            };
        }
    }

    /// <summary>Official ArcGallery <c>Detents.axaml</c> demo: Brightness with Moon/Sparkles icons and 5 labeled detents.</summary>
    public sealed partial class DetentsDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[360px] flex-col pt-6",
            Children =
            [
                new ElasticSlider
                {
                    Label = "Brightness",
                    DefaultValue = 50,
                    StartIcon = ArcIcons.Moon,
                    EndIcon = ArcIcons.Sparkles,
                    Marks = s_brightnessMarks,
                },
            ],
        };
    }

    /// <summary>Official ArcGallery <c>FineSteps.axaml</c> demo: Zoom (0.5–3.0×, step 0.1, unlabeled detents at 1 and 2).</summary>
    public sealed partial class FineStepsDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[360px] flex-col pt-6",
            Children =
            [
                new ElasticSlider
                {
                    Label = "Zoom",
                    Minimum = 0.5,
                    Maximum = 3.0,
                    SmallChange = 0.1,
                    DefaultValue = 1.0,
                    StartIcon = ArcIcons.ZoomOut,
                    EndIcon = ArcIcons.ZoomIn,
                    ValueFormatter = FormatZoom,
                    Marks = s_zoomMarks,
                },
            ],
        };
    }

    /// <summary>Official ArcGallery docs composition: Photo editor adjustments (Exposure, Contrast, Layer opacity).</summary>
    public sealed partial class PhotoAdjustmentsDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[460px] flex-col gap-5",
            Children =
            [
                new UIText("Adjustments")
                {
                    Class = "text-sm font-semibold text-foreground",
                },
                new ElasticSlider
                {
                    Label = "Exposure",
                    Minimum = -100,
                    Maximum = 100,
                    SmallChange = 1,
                    DefaultValue = 25,
                    StartIcon = ArcIcons.Moon,
                    EndIcon = ArcIcons.Sun,
                    Marks = s_exposureMarks,
                },
                new ElasticSlider
                {
                    Label = "Contrast",
                    Minimum = -100,
                    Maximum = 100,
                    SmallChange = 1,
                    DefaultValue = -10,
                    Marks = s_contrastMarks,
                },
                new ElasticSlider
                {
                    Label = "Layer opacity",
                    Minimum = 0,
                    Maximum = 100,
                    SmallChange = 1,
                    DefaultValue = 80,
                    IsValueVisible = true,
                },
            ],
        };
    }

    /// <summary>Official ArcGallery <c>Disabled.axaml</c> demo: Contrast at 30, disabled.</summary>
    public sealed partial class DisabledDemo : Component
    {
        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-[360px] flex-col",
            Children =
            [
                new ElasticSlider
                {
                    Label = "Contrast",
                    DefaultValue = 30,
                    Disabled = true,
                },
            ],
        };
    }
}
