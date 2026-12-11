using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UISvg = AwAUI.UI.Svg;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="TextShimmer"/>, overriding <c>"text-shimmer"</c>
/// with an interactive angled-band Playground, agent step blur-rise swap &amp; glide-off settle demo,
/// band angle/spread/speed comparisons, and typography contrast scale.
/// </summary>
public static partial class TextShimmerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("text-shimmer", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "TextShimmer",
            [
                new PlaygroundKnob("IsActive", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
                new PlaygroundKnob("SweepDurationMs", PlaygroundKnobKind.Number, 1800, Group: "Motion", Min: 600, Max: 3600, Step: 200, IsInteger: true),
                new PlaygroundKnob("BandSpreadEm", PlaygroundKnobKind.Number, 2.2, Group: "Band", Min: 1.0, Max: 4.0, Step: 0.2),
                new PlaygroundKnob("BandAngleDeg", PlaygroundKnobKind.Number, 15, Group: "Band", Min: 0, Max: 45, Step: 5, IsInteger: true),
                new PlaygroundKnob("HighlightIntensity", PlaygroundKnobKind.Number, 1.0, Group: "Band", Min: 0.3, Max: 1.0, Step: 0.1),
                new PlaygroundKnob(
                    "Scale",
                    PlaygroundKnobKind.Choice,
                    "Heading",
                    Group: "Typography",
                    Choices:
                    [
                        new("Small", "Small"),
                        new("Body", "Body"),
                        new("Heading", "Heading"),
                        new("Display", "Display"),
                    ]),
                new PlaygroundKnob(
                    "Text",
                    PlaygroundKnobKind.Text,
                    "Reading 14 files...",
                    Group: "Content",
                    Presets:
                    [
                        "Reading 14 files...",
                        "Drafting a plan...",
                        "Synthesizing OKLCH palette...",
                        "Thinking through design constraints...",
                    ]),
            ],
            (values, _) =>
            {
                bool isActive = KnobBool(values, "IsActive", true);
                bool isPaused = KnobBool(values, "IsPaused", false);
                int durationMs = KnobInt(values, "SweepDurationMs", 1800);
                double spreadEm = KnobDouble(values, "BandSpreadEm", 2.2);
                double angleDeg = KnobDouble(values, "BandAngleDeg", 15.0);
                double intensity = KnobDouble(values, "HighlightIntensity", 1.0);
                string scale = KnobString(values, "Scale", "Heading");
                string text = KnobString(values, "Text", "Reading 14 files...");

                return new Div
                {
                    Class = "flex flex-col items-center gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface px-4 py-2 shadow-resting",
                            Children =
                            [
                                new UISvg(isActive ? ArcIcons.Sparkles : ArcIcons.CircleCheck)
                                {
                                    Class = isActive
                                        ? "size-4 text-accent pointer-events-none shrink-0"
                                        : "size-4 text-success pointer-events-none shrink-0",
                                },
                                new TextShimmer
                                {
                                    Text = text,
                                    IsActive = isActive,
                                    IsPaused = isPaused,
                                    SweepDurationMs = durationMs,
                                    BandSpreadEm = spreadEm,
                                    BandAngleDeg = angleDeg,
                                    HighlightIntensity = intensity,
                                    Class = ScaleClass(scale),
                                },
                            ],
                        },
                        new UIText(!isActive
                            ? "Settled to solid foreground text (glide-off complete, clock stopped)"
                            : isPaused
                                ? "Paused in place at exact sweep phase (clock stopped)"
                                : "7-stop bell linear-gradient sweeping on retained DrawingSurface (0 DOM rebuilds)")
                        {
                            Class = "text-xs text-muted",
                        },
                    ],
                };
            },
            values =>
            {
                bool isActive = KnobBool(values, "IsActive", true);
                bool isPaused = KnobBool(values, "IsPaused", false);
                int durationMs = KnobInt(values, "SweepDurationMs", 1800);
                double spreadEm = KnobDouble(values, "BandSpreadEm", 2.2);
                double angleDeg = KnobDouble(values, "BandAngleDeg", 15.0);
                double intensity = KnobDouble(values, "HighlightIntensity", 1.0);
                string scale = KnobString(values, "Scale", "Heading");
                string text = KnobString(values, "Text", "Reading 14 files...");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append($"<TextShimmer Text=\"{EscapeAttr(text)}\"");
                if (!isActive) sb.Append(" IsActive=\"false\"");
                if (isPaused) sb.Append(" IsPaused=\"true\"");
                if (durationMs != 1800) sb.Append(CultureInfo.InvariantCulture, $" SweepDurationMs=\"{durationMs}\"");
                if (Math.Abs(spreadEm - 2.2) > 0.01) sb.Append(CultureInfo.InvariantCulture, $" BandSpreadEm=\"{spreadEm:0.#}\"");
                if (Math.Abs(angleDeg - 15.0) > 0.01) sb.Append(CultureInfo.InvariantCulture, $" BandAngleDeg=\"{angleDeg:0}\"");
                if (Math.Abs(intensity - 1.0) > 0.01) sb.Append(CultureInfo.InvariantCulture, $" HighlightIntensity=\"{intensity:0.#}\"");
                sb.AppendLine($" Class=\"{ScaleClass(scale)}\" />");
                return sb.ToString().TrimEnd();
            },
            values =>
            {
                bool isActive = KnobBool(values, "IsActive", true);
                bool isPaused = KnobBool(values, "IsPaused", false);
                int durationMs = KnobInt(values, "SweepDurationMs", 1800);
                double spreadEm = KnobDouble(values, "BandSpreadEm", 2.2);
                double angleDeg = KnobDouble(values, "BandAngleDeg", 15.0);
                double intensity = KnobDouble(values, "HighlightIntensity", 1.0);
                string scale = KnobString(values, "Scale", "Heading");
                string text = KnobString(values, "Text", "Reading 14 files...");

                var sb = new StringBuilder();
                sb.AppendLine("new TextShimmer");
                sb.AppendLine("{");
                sb.AppendLine($"    Text = \"{EscapeCSharp(text)}\",");
                if (!isActive) sb.AppendLine("    IsActive = false,");
                if (isPaused) sb.AppendLine("    IsPaused = true,");
                if (durationMs != 1800) sb.AppendLine(CultureInfo.InvariantCulture, $"    SweepDurationMs = {durationMs},");
                if (Math.Abs(spreadEm - 2.2) > 0.01) sb.AppendLine(CultureInfo.InvariantCulture, $"    BandSpreadEm = {spreadEm:0.#},");
                if (Math.Abs(angleDeg - 15.0) > 0.01) sb.AppendLine(CultureInfo.InvariantCulture, $"    BandAngleDeg = {angleDeg:0},");
                if (Math.Abs(intensity - 1.0) > 0.01) sb.AppendLine(CultureInfo.InvariantCulture, $"    HighlightIntensity = {intensity:0.#},");
                sb.AppendLine($"    Class = \"{ScaleClass(scale)}\",");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive shimmer & agent status",
                    "A 7-stop bell-shaped linear-gradient highlight band sweeps across an OKLab-mixed muted base on a retained DrawingSurface with zero per-frame DOM rebuilds. Changing the label plays a blur-rise swap with an ArcSpring.Morph width transition.",
                    _ => new AgentStatusShimmerDemo(),
                    """
                    new TextShimmer
                    {
                        Text = "Reading 14 files...",
                        IsActive = true,
                        SweepDurationMs = 1800,
                        BandAngleDeg = 15,
                        Class = "text-lg font-semibold tracking-tight",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <TextShimmer Text="Reading 14 files..."
                                 SweepDurationMs="1800"
                                 BandAngleDeg="15"
                                 Class="text-lg font-semibold tracking-tight" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Band angle, spread & cadence",
                    "Compare official TKCode.Arc vertical sweep (0°), refined angled sheen (15°), wide diffused highlight (3.4em), and brisk cadence (1100ms).",
                    _ => new Div
                    {
                        Class = "grid grid-cols-1 gap-4 w-full max-w-[520px]",
                        Children =
                        [
                            BandPresetRow("Default 15° · 2.2em · 1.8s", new TextShimmer { Text = "Generating structured summary...", BandAngleDeg = 15, BandSpreadEm = 2.2, SweepDurationMs = 1800, Class = "text-base font-medium" }),
                            BandPresetRow("Vertical 0° · 2.2em · 1.8s", new TextShimmer { Text = "Evaluating spring trajectories...", BandAngleDeg = 0, BandSpreadEm = 2.2, SweepDurationMs = 1800, Class = "text-base font-medium" }),
                            BandPresetRow("Wide 25° · 3.4em · 2.4s", new TextShimmer { Text = "Compiling cross-platform shaders...", BandAngleDeg = 25, BandSpreadEm = 3.4, SweepDurationMs = 2400, Class = "text-base font-medium" }),
                            BandPresetRow("Brisk 15° · 1.6em · 1.1s", new TextShimmer { Text = "Streaming token chunks...", BandAngleDeg = 15, BandSpreadEm = 1.6, SweepDurationMs = 1100, Class = "text-base font-medium" }),
                        ],
                    },
                    """
                    new TextShimmer { Text = "Generating structured summary...", BandAngleDeg = 15, BandSpreadEm = 2.2 };
                    new TextShimmer { Text = "Evaluating spring trajectories...", BandAngleDeg = 0 };
                    new TextShimmer { Text = "Compiling cross-platform shaders...", BandAngleDeg = 25, BandSpreadEm = 3.4, SweepDurationMs = 2400 };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-3">
                        <TextShimmer Text="Generating structured summary..." BandAngleDeg="15" BandSpreadEm="2.2" />
                        <TextShimmer Text="Evaluating spring trajectories..." BandAngleDeg="0" />
                        <TextShimmer Text="Compiling cross-platform shaders..." BandAngleDeg="25" BandSpreadEm="3.4" SweepDurationMs="2400" />
                    </div>
                    """),
                new ComponentDemoSection(
                    "Typography & contrast scale",
                    "OKLab 12% foreground-to-muted base mixing maintains calm legibility and crisp highlight contrast across Light and Dark themes at every size.",
                    _ => new Div
                    {
                        Class = "flex flex-col items-start gap-3",
                        Children =
                        [
                            new TextShimmer { Text = "Indexing workspace symbols...", Class = "text-xs font-medium" },
                            new TextShimmer { Text = "Generating spring curves...", Class = "text-sm font-medium" },
                            new TextShimmer { Text = "Synthesizing OKLCH palette...", Class = "text-base font-medium" },
                            new TextShimmer { Text = "Building release bundle...", Class = "text-2xl font-semibold tracking-tight" },
                        ],
                    },
                    """
                    new TextShimmer { Text = "Indexing workspace symbols...", Class = "text-xs font-medium" };
                    new TextShimmer { Text = "Synthesizing OKLCH palette...", Class = "text-base font-medium" };
                    new TextShimmer { Text = "Building release bundle...", Class = "text-2xl font-semibold tracking-tight" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-start gap-3">
                        <TextShimmer Text="Indexing workspace symbols..." Class="text-xs font-medium" />
                        <TextShimmer Text="Synthesizing OKLCH palette..." Class="text-base font-medium" />
                        <TextShimmer Text="Building release bundle..." Class="text-2xl font-semibold tracking-tight" />
                    </div>
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Status text to display; changing while mounted plays a blur-rise swap with Morph width spring."),
                new("IsActive", "bool", "true", "Sweeps continuously while active; turning false glides any in-flight band off and settles to solid text."),
                new("IsPaused", "bool", "false", "Pauses the sweep in place without resetting Sweep and stops UIClock immediately."),
                new("SweepDurationMs", "int", "1800", "Duration of one left-to-right light pass in milliseconds (followed by a 32% rest pause)."),
                new("SweepDuration", "TimeSpan?", "null", "Optional TimeSpan sweep duration overriding SweepDurationMs (1:1 TKCode.Arc)."),
                new("BandSpreadEm", "double", "2.2", "Half-width of the 7-stop bell highlight band in em."),
                new("BandAngleDeg", "double", "15", "Tilt angle of the linear-gradient light band in degrees (0° = strictly vertical)."),
                new("HighlightIntensity", "double", "1.0", "Peak highlight intensity multiplier in [0, 1]."),
                new("BaseMix", "double", "0.12", "OKLab mix ratio of foreground color into TextMuted for the resting base."),
                new("BaseColor", "Color?", "null", "Optional explicit resting base color overriding the OKLab BaseMix calculation."),
                new("HighlightColor", "Color?", "null", "Optional explicit peak highlight color overriding inherited foreground."),
            ],
            Guidance: "Keep shimmer copy to one short active status line ('Reading 14 files...', 'Drafting a plan...'). Set IsActive = false as soon as work finishes so any band in flight glides smoothly off and the clock stops.");
    }

    private static Node BandPresetRow(string caption, TextShimmer shimmer)
    {
        return new Div
        {
            Class = "flex flex-col gap-1 rounded-panel border border-border-subtle bg-surface px-4 py-3",
            Children =
            [
                new UIText(caption) { Class = "text-[11px] font-medium text-muted" },
                shimmer,
            ],
        };
    }

    private static string ScaleClass(string scale) => scale switch
    {
        "Small" => "text-xs font-medium",
        "Body" => "text-sm font-medium",
        "Display" => "text-2xl font-semibold tracking-tight",
        _ => "text-lg font-semibold tracking-tight",
    };

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string key, int fallback)
    {
        if (!values.TryGetValue(key, out var raw) || raw is null) return fallback;
        return raw switch
        {
            int i => i,
            double d => (int)Math.Round(d),
            float f => (int)Math.Round(f),
            _ => fallback,
        };
    }

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
    {
        if (!values.TryGetValue(key, out var raw) || raw is null) return fallback;
        return raw switch
        {
            double d => d,
            float f => f,
            int i => i,
            _ => fallback,
        };
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static string EscapeAttr(string value) => value.Replace("\"", "&quot;", StringComparison.Ordinal);

    private static string EscapeCSharp(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}

internal sealed partial class AgentStatusShimmerDemo : Component
{
    private static readonly string[] s_steps =
    [
        "Reading 14 files...",
        "Indexing symbol graph...",
        "Synthesizing OKLCH palette...",
        "Drafting migration plan...",
    ];

    private readonly State<int> _stepIndex = new(0);
    private readonly State<bool> _isActive = new(true);
    private readonly State<bool> _isPaused = new(false);

    protected override Node Build()
    {
        bool active = _isActive.Value;
        bool paused = _isPaused.Value;
        string label = active ? s_steps[_stepIndex.Value % s_steps.Length] : "Summary ready";

        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface px-4 py-2.5 shadow-resting",
                    Children =
                    [
                        new UISvg(active ? ArcIcons.Sparkles : ArcIcons.CircleCheck)
                        {
                            Class = active
                                ? "size-4 text-accent pointer-events-none shrink-0"
                                : "size-4 text-success pointer-events-none shrink-0",
                        },
                        new TextShimmer
                        {
                            Text = label,
                            IsActive = active,
                            IsPaused = paused,
                            Class = "text-lg font-semibold tracking-tight",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _isActive.Value = true;
                                _isPaused.Value = false;
                                _stepIndex.Update(i => (i + 1) % s_steps.Length);
                            },
                            Children = ["Next step (blur-swap)"],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => _isPaused.Update(p => !p),
                            Children = [paused ? "Resume sweep" : "Pause in place"],
                        },
                        new ArcButton
                        {
                            Variant = active ? ButtonVariant.Primary : ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _isActive.Update(a => !a);
                                _isPaused.Value = false;
                            },
                            Children = [active ? "Finish & settle" : "Restart active"],
                        },
                    ],
                },
            ],
        };
    }
}
