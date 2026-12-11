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
/// Dedicated 1:1 ArcGallery showcase for <see cref="InViewTitle"/>, overriding <c>"in-view-title"</c>
/// with an interactive 5-variant kinetic reveal Playground (<c>Blur</c>, <c>Word</c>, <c>Line</c>,
/// <c>Tracking</c>, <c>Wipe</c>), Replay / Conceal arming controls, side-by-side variant comparison,
/// editorial heading hierarchy (H1–H4), and CJK / balanced multi-line wrapping.
/// </summary>
public static partial class InViewTitleDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("in-view-title", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "InViewTitle",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Blur",
                    Group: "Motion",
                    Choices:
                    [
                        new("Blur", "Blur"),
                        new("Word", "Word"),
                        new("Line", "Line"),
                        new("Tracking", "Tracking"),
                        new("Wipe", "Wipe"),
                    ]),
                new PlaygroundKnob("Level", PlaygroundKnobKind.Number, 1, Group: "Typography", Min: 1, Max: 4, Step: 1, IsInteger: true),
                new PlaygroundKnob("StaggerMs", PlaygroundKnobKind.Number, 60, Group: "Motion", Min: 20, Max: 120, Step: 10, IsInteger: true),
                new PlaygroundKnob("BlurRadius", PlaygroundKnobKind.Number, 8, Group: "Motion", Min: 0, Max: 10, Step: 1, IsInteger: true),
                new PlaygroundKnob("Balance", PlaygroundKnobKind.Switch, false, Group: "Layout"),
                new PlaygroundKnob("IsReplayEnabled", PlaygroundKnobKind.Switch, true, Group: "Motion"),
            ],
            (values, _) => new InteractiveInViewTitlePlayground
            {
                Variant = ParseVariant(KnobString(values, "Variant", "Blur")),
                Level = KnobInt(values, "Level", 1),
                StaggerMs = KnobInt(values, "StaggerMs", 60),
                BlurRadius = KnobInt(values, "BlurRadius", 8),
                Balance = KnobBool(values, "Balance", false),
                IsReplayEnabled = KnobBool(values, "IsReplayEnabled", true),
            },
            values =>
            {
                string variant = KnobString(values, "Variant", "Blur");
                int level = KnobInt(values, "Level", 1);
                int stagger = KnobInt(values, "StaggerMs", 60);
                int blur = KnobInt(values, "BlurRadius", 8);
                bool balance = KnobBool(values, "Balance", false);
                bool replay = KnobBool(values, "IsReplayEnabled", true);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<InViewTitle Text=\"Crafted for physical motion\"");
                if (!string.Equals(variant, "Blur", StringComparison.Ordinal)) sb.Append($" Variant=\"InViewTitleVariant.{variant}\"");
                if (level != 2) sb.Append($" Level=\"{level}\"");
                if (stagger != 60) sb.Append($" StaggerMs=\"{stagger}\"");
                if (blur != 8) sb.Append($" BlurRadius=\"{blur}\"");
                if (balance) sb.Append(" Balance=\"true\"");
                if (replay) sb.Append(" IsReplayEnabled=\"true\"");
                sb.Append(" InView=\"@_inView.Value\" ReplayKey=\"@_replay.Value\" />");
                return sb.ToString();
            },
            values =>
            {
                string variant = KnobString(values, "Variant", "Blur");
                int level = KnobInt(values, "Level", 1);
                int stagger = KnobInt(values, "StaggerMs", 60);
                int blur = KnobInt(values, "BlurRadius", 8);
                bool balance = KnobBool(values, "Balance", false);
                bool replay = KnobBool(values, "IsReplayEnabled", true);

                var sb = new StringBuilder();
                sb.AppendLine("new InViewTitle");
                sb.AppendLine("{");
                sb.AppendLine("    Text = \"Crafted for physical motion\",");
                sb.AppendLine($"    Variant = InViewTitleVariant.{variant},");
                sb.AppendLine($"    Level = {level},");
                if (stagger != 60) sb.AppendLine($"    StaggerMs = {stagger},");
                if (blur != 8) sb.AppendLine($"    BlurRadius = {blur},");
                if (balance) sb.AppendLine("    Balance = true,");
                if (replay) sb.AppendLine("    IsReplayEnabled = true,");
                sb.AppendLine("    InView = inView,");
                sb.AppendLine("    ReplayKey = replayCount,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Kinetic display title reveal",
                    "Opacity leads, blur clears next, and movement settles last so the headline is readable before it finishes arriving. Rendered on a single retained DrawingSurface with cached word TextLayouts and quantized blur filters — zero per-frame DOM rebuilds.",
                    _ => new InteractiveInViewTitlePlayground(),
                    """
                    new InViewTitle
                    {
                        Text = "Crafted for physical motion",
                        Variant = InViewTitleVariant.Blur,
                        Level = 1,
                        IsReplayEnabled = true,
                        InView = inView,
                        ReplayKey = replayCount,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col items-start gap-4">
                        <InViewTitle Text="Crafted for physical motion"
                                     Variant="InViewTitleVariant.Blur"
                                     Level="1"
                                     IsReplayEnabled="true"
                                     InView="@_inView.Value"
                                     ReplayKey="@_replay.Value" />
                        <div class="flex gap-2">
                            <Button Variant="ButtonVariant.Primary" Size="ControlSize.Small" OnClick="@(_ => _replay.Update(v => v + 1))">Replay</Button>
                            <Button Variant="ButtonVariant.Secondary" Size="ControlSize.Small" OnClick="@(_ => _inView.Update(v => !v))">Toggle InView</Button>
                        </div>
                    </div>

                    @code {
                        readonly State<bool> _inView = new(true);
                        readonly State<int> _replay = new(0);
                    }
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "All five reveal variants",
                    "Compare Blur (8px focus pull), Word (0.9em baseline clip rise), Line (explicit lines 80ms apart), Tracking (center-out letter spread), and Wipe (soft-edged 90° gradient mask) in sync.",
                    _ => new FiveVariantsShowcaseDemo(),
                    """
                    new InViewTitle { Text = "Blur sharpen reveal", Variant = InViewTitleVariant.Blur };
                    new InViewTitle { Text = "Masked word baseline rise", Variant = InViewTitleVariant.Word };
                    new InViewTitle { Text = "Lines rise together", Variant = InViewTitleVariant.Line, Lines = ["Lines rise cleanly", "one by one"] };
                    new InViewTitle { Text = "Tracking opens gently", Variant = InViewTitleVariant.Tracking };
                    new InViewTitle { Text = "Soft gradient wipe", Variant = InViewTitleVariant.Wipe };
                    """),
                new ComponentDemoSection(
                    "Editorial hierarchy & CJK balanced wrapping",
                    "Heading scales H1 through H4 share the same P20 stagger cadence, with automatic CJK tokenization and optional CSS text-wrap: balance line width equalization.",
                    _ => new HierarchyAndCjkDemo(),
                    """
                    new InViewTitle { Text = "Hero display headline (H1)", Level = 1 };
                    new InViewTitle { Text = "Section milestone heading (H2)", Level = 2 };
                    new InViewTitle { Text = "Compact card title (H3)", Level = 3 };
                    new InViewTitle { Text = "物理动效与极致性能的完美平衡", Level = 2, Variant = InViewTitleVariant.Word, Balance = true };
                    """),
            ],
            [
                new("Text", "string", "\"\"", "Title text to reveal (also sets accessible name and sr-only content)."),
                new("Variant", "InViewTitleVariant", "Blur", "Reveal choreography: Blur, Word, Line, Tracking, or Wipe."),
                new("Level", "int", "2", "Heading typography scale (1 = H1, 2 = H2, 3 = H3, 4 = paragraph/compact)."),
                new("Lines", "IReadOnlyList<string>?", "null", "Explicit lines for the Line variant without automatic reflow."),
                new("InView", "bool", "true", "Controls visibility trigger; set false to arm hidden and true to reveal."),
                new("IsReplayEnabled", "bool", "false", "Plays a 180ms conceal fade when leaving view and replays on re-entry."),
                new("StaggerMs", "int", "60", "Base stagger delay between word units in ms (capped to 400ms total)."),
                new("ReplayKey", "int", "0", "Increment to restart the reveal sequence cleanly."),
                new("Tracking", "double", "-0.025", "Display letter spacing in em."),
                new("Leading", "double", "1.1", "Line height multiple (InViewTitleToken.TitleLeading)."),
                new("BlurRadius", "double", "8.0", "Starting blur radius in px for the Blur variant."),
                new("SoftBlurRadius", "double", "4.0", "Starting blur radius in px for the Tracking variant."),
                new("Balance", "bool", "false", "Equalizes multi-line wrapping widths (CSS text-wrap: balance)."),
            ],
            Guidance: "Use InViewTitle for hero and section display headlines. Under Reduced or Off motion it settles instantly without blur, movement, or masks.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static InViewTitleVariant ParseVariant(string name) => name switch
    {
        "Word" => InViewTitleVariant.Word,
        "Line" => InViewTitleVariant.Line,
        "Tracking" => InViewTitleVariant.Tracking,
        "Wipe" => InViewTitleVariant.Wipe,
        _ => InViewTitleVariant.Blur,
    };

    private sealed partial class InteractiveInViewTitlePlayground : Component
    {
        private readonly State<int> _replay = new(0);
        private readonly State<bool> _inView = new(true);

        public InViewTitleVariant Variant { get; set; } = InViewTitleVariant.Blur;
        public int Level { get; set; } = 1;
        public int StaggerMs { get; set; } = 60;
        public double BlurRadius { get; set; } = 8.0;
        public bool Balance { get; set; }
        public bool IsReplayEnabled { get; set; } = true;

        protected override Node Build()
        {
            IReadOnlyList<string>? explicitLines = Variant == InViewTitleVariant.Line
                ? ["Crafted for physical", "spring motion"]
                : null;

            return new Div
            {
                Class = "flex w-full max-w-xl flex-col items-start gap-5",
                Children =
                [
                    new Div
                    {
                        Class = "min-h-[84px] w-full rounded-card border border-border bg-surface p-5",
                        Children =
                        [
                            new InViewTitle
                            {
                                Text = "Crafted for physical spring motion",
                                Variant = Variant,
                                Lines = explicitLines,
                                Level = Level,
                                StaggerMs = StaggerMs,
                                BlurRadius = BlurRadius,
                                Balance = Balance,
                                IsReplayEnabled = IsReplayEnabled,
                                InView = _inView.Value,
                                ReplayKey = _replay.Value,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _inView.Value = true;
                                    _replay.Update(v => v + 1);
                                },
                                Children = [new UIText("Replay reveal")],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _inView.Update(v => !v),
                                Children = [new UIText(_inView.Value ? "Conceal (InView = false)" : "Reveal (InView = true)")],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class FiveVariantsShowcaseDemo : Component
    {
        private readonly State<int> _replay = new(0);

        protected override Node Build()
        {
            int key = _replay.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-start gap-4",
                Children =
                [
                    VariantRow("Blur (default)", new InViewTitle
                    {
                        Text = "Focus pulls crisp while lifting",
                        Variant = InViewTitleVariant.Blur,
                        Level = 2,
                        ReplayKey = key,
                    }),
                    VariantRow("Word (masked rise)", new InViewTitle
                    {
                        Text = "Each word rises from its clip",
                        Variant = InViewTitleVariant.Word,
                        Level = 2,
                        ReplayKey = key,
                    }),
                    VariantRow("Line (80ms stagger)", new InViewTitle
                    {
                        Text = "Explicit lines rise in cadence",
                        Variant = InViewTitleVariant.Line,
                        Lines = ["Explicit lines rise", "in editorial cadence"],
                        Level = 2,
                        ReplayKey = key,
                    }),
                    VariantRow("Tracking (letter spread)", new InViewTitle
                    {
                        Text = "Tight letter spacing opens out",
                        Variant = InViewTitleVariant.Tracking,
                        Level = 2,
                        ReplayKey = key,
                    }),
                    VariantRow("Wipe (gradient mask)", new InViewTitle
                    {
                        Text = "Soft feathered mask uncovers left to right",
                        Variant = InViewTitleVariant.Wipe,
                        Level = 2,
                        ReplayKey = key,
                    }),
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => _replay.Update(v => v + 1),
                        Children = [new UIText("Replay all 5 variants")],
                    },
                ],
            };
        }

        private static Div VariantRow(string badge, Node title) => new()
        {
            Class = "flex w-full flex-col gap-1.5 rounded-card border border-border bg-surface p-4",
            Children =
            [
                new Span { Class = "text-xs font-medium text-muted", Children = [new UIText(badge)] },
                title,
            ],
        };
    }

    private sealed partial class HierarchyAndCjkDemo : Component
    {
        private readonly State<int> _replay = new(0);

        protected override Node Build()
        {
            int key = _replay.Value;
            return new Div
            {
                Class = "flex w-full max-w-lg flex-col items-start gap-4",
                Children =
                [
                    new InViewTitle { Text = "Hero display headline (H1)", Level = 1, ReplayKey = key },
                    new InViewTitle { Text = "Section milestone heading (H2)", Level = 2, ReplayKey = key },
                    new InViewTitle { Text = "Compact card title (H3)", Level = 3, ReplayKey = key },
                    new InViewTitle { Text = "Lead paragraph copy scales cleanly with softer blur (H4)", Level = 4, ReplayKey = key },
                    new InViewTitle
                    {
                        Text = "物理动效与极致性能的完美平衡，支持中英文混排自动断词",
                        Level = 2,
                        Variant = InViewTitleVariant.Word,
                        Balance = true,
                        ReplayKey = key,
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _replay.Update(v => v + 1),
                        Children = [new UIText("Replay hierarchy")],
                    },
                ],
            };
        }
    }
}
