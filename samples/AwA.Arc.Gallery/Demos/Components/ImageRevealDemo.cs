using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ImageReveal"/>, overriding
/// <c>"image-reveal"</c> and its Special.Ai group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ImageRevealDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("image-reveal", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "ImageReveal",
            new SpecialDemoItem(
                "ImageReveal",
                "1:1 Arc progressive diffusion reveal canvas with pre-baked 6→48 px blur chain, 24 fps monochrome film grain, feathered opacity-masked focus band, completion sheen, translucent spring-width progress pill, and keyboard-accessible error recovery.",
                static () => new ImageRevealInteractiveShowcase()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "ImageReveal",
            [
                new PlaygroundKnob(
                    "Mode",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "State",
                    Choices:
                    [
                        new("Simulation", "Simulation (auto loop)"),
                        new("Queued", "Queued"),
                        new("Generating", "Generating"),
                        new("Done", "Done"),
                        new("Error", "Error"),
                        new("Empty", "Empty canvas"),
                    ]),
                new PlaygroundKnob("Progress", PlaygroundKnobKind.Number, 0.55, Group: "State", Min: 0.0, Max: 1.0, Step: 0.05),
                new PlaygroundKnob(
                    "Size",
                    PlaygroundKnobKind.Choice,
                    "Medium",
                    Group: "Appearance",
                    Choices:
                    [
                        new("Small", "Small (12 px)"),
                        new("Medium", "Medium (18 px)"),
                        new("Large", "Large (24 px)"),
                    ]),
                new PlaygroundKnob(
                    "Aspect",
                    PlaygroundKnobKind.Choice,
                    "1.25",
                    Group: "Appearance",
                    Choices:
                    [
                        new("1.0", "1 : 1 Square"),
                        new("1.25", "5 : 4 Classic"),
                        new("1.5", "3 : 2 Landscape"),
                        new("0.8", "4 : 5 Portrait"),
                    ]),
                new PlaygroundKnob("Steps", PlaygroundKnobKind.Number, 30, Group: "Appearance", Min: 10, Max: 60, Step: 5, IsInteger: true),
                new PlaygroundKnob("ShowsProgress", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("ShowsSheen", PlaygroundKnobKind.Switch, true, Group: "Motion"),
                new PlaygroundKnob("AllowsRetry", PlaygroundKnobKind.Switch, true, Group: "State"),
            ],
            (values, _) =>
            {
                string mode = KnobString(values, "Mode", "Simulation");
                float progress = (float)KnobDouble(values, "Progress", 0.55);
                ControlSize size = ParseSize(KnobString(values, "Size", "Medium"));
                float aspect = ParseAspect(KnobString(values, "Aspect", "1.25"));
                int steps = KnobInt(values, "Steps", 30);
                bool showsProgress = KnobBool(values, "ShowsProgress", true);
                bool showsSheen = KnobBool(values, "ShowsSheen", true);
                bool allowsRetry = KnobBool(values, "AllowsRetry", true);

                var reveal = new ImageReveal
                {
                    Size = size,
                    AspectRatio = aspect,
                    MaxWidth = 420f,
                    Steps = steps,
                    ShowsProgress = showsProgress,
                    ShowsSheen = showsSheen,
                    AllowsRetry = allowsRetry,
                };

                switch (mode)
                {
                    case "Simulation":
                        reveal.Simulation = ImageRevealSimulation.CreateDefault();
                        break;
                    case "Queued":
                        reveal.Status = ImageRevealStatus.Queued;
                        reveal.QueueLabel = "Queued, 2 ahead";
                        break;
                    case "Generating":
                        reveal.Source = ImageRevealArtwork.AlpineLake;
                        reveal.Status = ImageRevealStatus.Generating;
                        reveal.Progress = progress;
                        break;
                    case "Done":
                        reveal.Source = ImageRevealArtwork.AlpineLake;
                        reveal.AltText = "A calm alpine lake at golden hour";
                        reveal.Status = ImageRevealStatus.Done;
                        break;
                    case "Error":
                        reveal.Source = ImageRevealArtwork.DesertDunes;
                        reveal.Status = ImageRevealStatus.Error;
                        reveal.ErrorMessage = "The image could not be generated.";
                        break;
                }

                return reveal;
            },
            values =>
            {
                string mode = KnobString(values, "Mode", "Simulation");
                double progress = KnobDouble(values, "Progress", 0.55);
                string size = KnobString(values, "Size", "Medium");
                string aspect = KnobString(values, "Aspect", "1.25");
                int steps = KnobInt(values, "Steps", 30);
                bool showsProgress = KnobBool(values, "ShowsProgress", true);
                bool showsSheen = KnobBool(values, "ShowsSheen", true);
                bool allowsRetry = KnobBool(values, "AllowsRetry", true);

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.Append("<ImageReveal");
                if (mode is "Queued" or "Generating" or "Done" or "Error")
                {
                    sb.Append($" Status=\"ImageRevealStatus.{mode}\"");
                }
                if (mode == "Generating")
                {
                    sb.Append(CultureInfo.InvariantCulture, $" Progress=\"{progress:0.##}f\"");
                }
                if (size != "Medium") sb.Append($" Size=\"ControlSize.{size}\"");
                if (aspect != "1.0") sb.Append($" AspectRatio=\"{aspect}f\"");
                if (steps != 30) sb.Append(CultureInfo.InvariantCulture, $" Steps=\"{steps}\"");
                if (!showsProgress) sb.Append(" ShowsProgress=\"false\"");
                if (!showsSheen) sb.Append(" ShowsSheen=\"false\"");
                if (!allowsRetry) sb.Append(" AllowsRetry=\"false\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string mode = KnobString(values, "Mode", "Simulation");
                double progress = KnobDouble(values, "Progress", 0.55);
                string size = KnobString(values, "Size", "Medium");
                string aspect = KnobString(values, "Aspect", "1.25");
                int steps = KnobInt(values, "Steps", 30);
                bool showsProgress = KnobBool(values, "ShowsProgress", true);
                bool showsSheen = KnobBool(values, "ShowsSheen", true);
                bool allowsRetry = KnobBool(values, "AllowsRetry", true);

                var sb = new StringBuilder();
                sb.AppendLine("new ImageReveal");
                sb.AppendLine("{");
                if (mode == "Simulation")
                {
                    sb.AppendLine("    Simulation = ImageRevealSimulation.CreateDefault(),");
                }
                else if (mode != "Empty")
                {
                    sb.AppendLine($"    Status = ImageRevealStatus.{mode},");
                    if (mode == "Generating")
                    {
                        sb.AppendLine(CultureInfo.InvariantCulture, $"    Progress = {progress:0.##}f,");
                    }
                    if (mode is "Generating" or "Done" or "Error")
                    {
                        sb.AppendLine("    Source = ImageRevealArtwork.AlpineLake,");
                    }
                }
                if (size != "Medium") sb.AppendLine($"    Size = ControlSize.{size},");
                if (aspect != "1.0") sb.AppendLine($"    AspectRatio = {aspect}f,");
                if (steps != 30) sb.AppendLine(CultureInfo.InvariantCulture, $"    Steps = {steps},");
                if (!showsProgress) sb.AppendLine("    ShowsProgress = false,");
                if (!showsSheen) sb.AppendLine("    ShowsSheen = false,");
                if (!allowsRetry) sb.AppendLine("    AllowsRetry = false,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Progressive latent-to-sharp reveal",
                    "A pre-baked 6→12→24→48 px blur chain sampled from the image's own colors, with 24 fps monochrome film grain, sharpens top-to-bottom behind a feathered opacity-masked focus band, sweeps one soft sheen on completion, and fades out the spring-width progress pill with 0 per-frame DOM rebuilds.",
                    _ => new ImageRevealInteractiveShowcase(),
                    """
                    new ImageReveal
                    {
                        Simulation = ImageRevealSimulation.CreateDefault(),
                        AspectRatio = 1.25f,
                        ShowsProgress = true,
                        ShowsSheen = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Staggered generation grid",
                    "ControlSize.Small trims the pill to ring + tabular step count with 12 px corners; distinct Seed and StartDelay values stagger grain, drift, and queue departure across a 2×2 batch.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-xl grid-cols-2 gap-3",
                        Children =
                        [
                            new ImageReveal
                            {
                                Key = "grid-1",
                                Size = ControlSize.Small,
                                AspectRatio = 1.25f,
                                Seed = 1,
                                StartDelay = TimeSpan.Zero,
                                Simulation = ImageRevealSimulation.CreateDefault(),
                            },
                            new ImageReveal
                            {
                                Key = "grid-2",
                                Size = ControlSize.Small,
                                AspectRatio = 1.25f,
                                Seed = 2,
                                StartDelay = TimeSpan.FromMilliseconds(350),
                                Simulation = ImageRevealSimulation.CreateDefault(),
                            },
                            new ImageReveal
                            {
                                Key = "grid-3",
                                Size = ControlSize.Small,
                                AspectRatio = 1.25f,
                                Seed = 3,
                                StartDelay = TimeSpan.FromMilliseconds(700),
                                Simulation = ImageRevealSimulation.CreateDefault(),
                            },
                            new ImageReveal
                            {
                                Key = "grid-4",
                                Size = ControlSize.Small,
                                AspectRatio = 1.25f,
                                Seed = 4,
                                StartDelay = TimeSpan.FromMilliseconds(1050),
                                Simulation = ImageRevealSimulation.CreateDefault(),
                            },
                        ],
                    },
                    """
                    new ImageReveal
                    {
                        Size = ControlSize.Small,
                        Seed = 2,
                        StartDelay = TimeSpan.FromMilliseconds(350),
                        Simulation = ImageRevealSimulation.CreateDefault(),
                    };
                    """),
                new ComponentDemoSection(
                    "Lifecycle states: Queued, Generating, Done & Error",
                    "Drive ImageReveal directly via Status and Progress. Queued sweeps a broad diagonal shimmer; Generating tracks coarse updates with a 200 ms exponential follow; Error blurs sharp layers back out, dims to 40%, and surfaces a keyboard-focusable Retry action.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-2xl grid-cols-1 gap-4 sm:grid-cols-2",
                        Children =
                        [
                            Labeled("Queued", new ImageReveal
                            {
                                AspectRatio = 1.4f,
                                MaxWidth = 300f,
                                Status = ImageRevealStatus.Queued,
                                QueueLabel = "Queued, 2 ahead",
                            }),
                            Labeled("Generating (60%)", new ImageReveal
                            {
                                AspectRatio = 1.4f,
                                MaxWidth = 300f,
                                Source = ImageRevealArtwork.CoastalLighthouse,
                                Status = ImageRevealStatus.Generating,
                                Progress = 0.6f,
                            }),
                            Labeled("Done (settled)", new ImageReveal
                            {
                                AspectRatio = 1.4f,
                                MaxWidth = 300f,
                                Source = ImageRevealArtwork.AuroraFjord,
                                AltText = "Emerald aurora over a pine fjord",
                                Status = ImageRevealStatus.Done,
                            }),
                            Labeled("Error with Retry", new ImageReveal
                            {
                                AspectRatio = 1.4f,
                                MaxWidth = 300f,
                                Source = ImageRevealArtwork.DesertDunes,
                                Status = ImageRevealStatus.Error,
                                ErrorMessage = "Model timed out while decoding latents.",
                            }),
                        ],
                    },
                    """
                    new ImageReveal
                    {
                        Source = ImageRevealArtwork.DesertDunes,
                        Status = ImageRevealStatus.Error,
                        ErrorMessage = "Model timed out while decoding latents.",
                        OnRetry = () => RestartJob(),
                    };
                    """),
                new ComponentDemoSection(
                    "Motion levels (Full, Reduced, Off)",
                    "Full sweeps the feathered band, grain, shimmer, and completion sheen. Reduced replaces the travelling band with a calm Near→Sharp crossfade and drops shimmer/sheen. Off jumps transitions immediately with zero active idle timers.",
                    _ => new Div
                    {
                        Class = "grid w-full max-w-2xl grid-cols-1 gap-4 sm:grid-cols-3",
                        Children =
                        [
                            Labeled("Full", new ImageReveal
                            {
                                Size = ControlSize.Small,
                                AspectRatio = 1.15f,
                                MaxWidth = 220f,
                                MotionLevelOverride = ArcMotionLevel.Full,
                                Simulation = ImageRevealSimulation.CreateDefault(),
                            }),
                            Labeled("Reduced", new ImageReveal
                            {
                                Size = ControlSize.Small,
                                AspectRatio = 1.15f,
                                MaxWidth = 220f,
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                                Simulation = ImageRevealSimulation.CreateDefault(),
                            }),
                            Labeled("Off", new ImageReveal
                            {
                                Size = ControlSize.Small,
                                AspectRatio = 1.15f,
                                MaxWidth = 220f,
                                MotionLevelOverride = ArcMotionLevel.Off,
                                Source = ImageRevealArtwork.AlpineLake,
                                Status = ImageRevealStatus.Generating,
                                Progress = 0.65f,
                            }),
                        ],
                    },
                    """
                    new ImageReveal { MotionLevelOverride = ArcMotionLevel.Reduced, Simulation = ImageRevealSimulation.CreateDefault() };
                    new ImageReveal { MotionLevelOverride = ArcMotionLevel.Off, Source = bmp, Status = ImageRevealStatus.Generating, Progress = 0.65f };
                    """),
            ],
            [
                new("Source", "Bitmap?", "null", "Decoded image to reveal (cover-cropped to AspectRatio). Alone without Status/Generator it rests finished."),
                new("Status", "ImageRevealStatus?", "null", "Idle, Queued, Generating, Complete (Done), Error, or null to run Generator/Source/Simulation."),
                new("Progress", "float?", "null", "Controlled 0..1 progress smoothed via 200 ms exponential follow; null estimates from Duration up to 94%."),
                new("Generator", "ImageRevealGenerator?", "null", "Async job delegate reporting ImageRevealProgress(progress, preview?) and returning the final Bitmap."),
                new("Simulation", "ImageRevealSimulation?", "null", "Looping demo playlist of ImageRevealSimulationPicture scenes (use ImageRevealSimulation.CreateDefault())."),
                new("AspectRatio / MaxWidth", "float / float", "1.0 / 560", "Canvas width/height ratio and maximum width in px; layout never shifts while generating."),
                new("Size", "ControlSize", "Medium", "Small (12 px corners, compact ring+count pill), Medium (18 px), or Large (24 px)."),
                new("Steps / Duration", "int / TimeSpan", "30 / 5.2 s", "Total denoising steps shown in the tabular pill counter and estimated generation duration."),
                new("ShowsProgress / ShowsSheen", "bool / bool", "true / true", "Shows the floating translucent progress pill and the 1.1 s completion sheen (Full motion only)."),
                new("QueueLabel / ErrorMessage / AllowsRetry", "string? / string? / bool", "null / null / true", "Per-job queued chip copy, error message copy, and keyboard-focusable Retry button toggle."),
                new("RunKey / Seed / StartDelay", "object? / int / TimeSpan", "null / 1 / 0", "Change RunKey to blur back out and regenerate; Seed and StartDelay differentiate tiles in a grid."),
                new("Labels", "ImageRevealLabels", "Default", "Full localization table for visible copy, count formatters, and screen-reader announcements."),
            ],
            Guidance: "Use ImageReveal for diffusion or progressive image generation feeds. Pass Source as soon as a preview exists so the 6→48 px blur chain samples real palette colors, use ControlSize.Small with staggered StartDelay/Seed for multi-image grids, and bind RunKey to a Generate Again button to blur out smoothly before restarting.");
    }

    private static Node Labeled(string caption, Node content) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            content,
            new UIText(caption) { Class = "text-[11px] font-medium text-muted" },
        ],
    };

    private static ControlSize ParseSize(string value) => value switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static float ParseAspect(string value) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && v > 0f ? v : 1.25f;

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out object? v) && v is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out object? v) && v is bool b ? b : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string key, int fallback) =>
        values.TryGetValue(key, out object? v) ? v switch
        {
            int i => i,
            double d => (int)Math.Round(d),
            float f => (int)MathF.Round(f),
            _ => fallback,
        } : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback) =>
        values.TryGetValue(key, out object? v) ? v switch
        {
            double d => d,
            float f => f,
            int i => i,
            _ => fallback,
        } : fallback;

    private sealed partial class ImageRevealInteractiveShowcase : Component
    {
        private readonly State<string> _mode = new("auto");
        private readonly State<int> _runKey = new(0);
        private readonly ImageRevealSimulation _simulation = ImageRevealSimulation.CreateDefault();

        protected override Node Build()
        {
            string mode = _mode.Value;
            int runKey = _runKey.Value;

            var reveal = new ImageReveal
            {
                AspectRatio = 1.25f,
                MaxWidth = 440f,
                RunKey = runKey,
                OnRetry = () =>
                {
                    _mode.Value = "auto";
                    _runKey.Value = _runKey.Peek() + 1;
                },
            };

            switch (mode)
            {
                case "auto":
                    reveal.Simulation = _simulation;
                    break;
                case "queued":
                    reveal.Status = ImageRevealStatus.Queued;
                    reveal.QueueLabel = "Queued, 1 ahead";
                    break;
                case "mid":
                    reveal.Source = ImageRevealArtwork.AlpineLake;
                    reveal.Status = ImageRevealStatus.Generating;
                    reveal.Progress = 0.52f;
                    break;
                case "done":
                    reveal.Source = ImageRevealArtwork.CoastalLighthouse;
                    reveal.AltText = "A lighthouse on sea cliffs at dawn";
                    reveal.Status = ImageRevealStatus.Done;
                    break;
                case "error":
                    reveal.Source = ImageRevealArtwork.DesertDunes;
                    reveal.Status = ImageRevealStatus.Error;
                    reveal.ErrorMessage = "The image could not be generated.";
                    break;
            }

            (string Key, string Label)[] modes =
            [
                ("auto", "Simulation"),
                ("queued", "Queued"),
                ("mid", "Generating"),
                ("done", "Done"),
                ("error", "Error"),
            ];

            var buttons = new NodeList();
            foreach (var (k, label) in modes)
            {
                string captured = k;
                bool active = mode == k;
                buttons.Add(new UIButton
                {
                    Key = "mode-" + k,
                    Class = active
                        ? "inline-flex h-7 items-center rounded-pill bg-accent px-3 text-xs font-medium text-accent-foreground cursor-pointer"
                        : "inline-flex h-7 items-center rounded-pill border border-border-subtle bg-surface-muted px-3 text-xs font-medium text-secondary hover:text-foreground cursor-pointer",
                    OnClick = _ => _mode.Value = captured,
                    Children = [new UIText(label)],
                });
            }

            buttons.Add(new UIButton
            {
                Key = "mode-regenerate",
                Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    _mode.Value = "auto";
                    _runKey.Value = _runKey.Peek() + 1;
                },
                Children = [new UIText("Generate again")],
            });

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3",
                Children =
                [
                    reveal,
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-1.5",
                        Children = buttons,
                    },
                ],
            };
        }
    }
}
