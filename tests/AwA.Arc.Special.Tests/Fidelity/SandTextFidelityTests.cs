using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed partial class SandTextFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void SandTextField_PourAutomatonDigHealRetargetAndDissolve_MatchOfficialPhysics()
    {
        var field = new SandTextField();
        const int cols = 40;
        const int rows = 30;
        field.Resize(cols, rows);

        // Build a 10x10 square letter block in the upper-middle of the grid.
        var maskA = new bool[cols * rows];
        for (int r = 6; r < 16; r++)
        {
            for (int c = 10; c < 20; c++)
            {
                maskA[r * cols + c] = true;
            }
        }

        // 1. Intro pour: grains release bottom-up and eventually fill every mask cell and trigger Gathered.
        field.SetPoured(maskA, SandTextField.IntroWindow);
        Assert.Equal(100, field.MaskCount);
        Assert.Equal(0, field.StuckCount);
        Assert.True(field.PouringCount == 100);
        Assert.True(field.IsActive);

        bool gathered = false;
        for (int i = 0; i < 120; i++)
        {
            field.Step();
            if (field.TakeGathered())
            {
                gathered = true;
                break;
            }
        }
        Assert.True(gathered, "Expected TakeGathered() to fire once intro pour completes.");
        Assert.Equal(100, field.StuckCount);
        Assert.Equal(0, field.LooseCount);
        Assert.Equal(0, field.PouringCount);
        Assert.False(field.IsActive);

        // 2. Pointer dig: knocks grains loose, launches them flying, settles them into loose 45° piles, then heals after RestFrames.
        int thrown = field.Dig(15.0, 12.0, radius: 4.0, velocityX: 2.0, velocityY: 1.5);
        Assert.True(thrown > 10, $"Expected > 10 thrown grains, got {thrown}.");
        Assert.True(field.FlyingCount == thrown);
        Assert.True(field.StuckCount < 100);
        Assert.False(field.IsResting);

        // Step 12 frames: flying grains should tumble and settle into loose sand beneath the letters.
        for (int i = 0; i < 12; i++)
        {
            field.Step();
        }
        Assert.True(field.LooseCount > 0 || field.FlyingCount > 0);

        // Step past RestFrames (41) + heal pour + max loose life (114): letter should fully heal and spilled sand vanish.
        bool healed = false;
        for (int i = 0; i < 320; i++)
        {
            field.Step();
            if (field.TakeGathered())
            {
                healed = true;
            }
        }
        Assert.True(healed, "Expected healed letter to fire TakeGathered().");
        Assert.Equal(100, field.StuckCount);
        Assert.Equal(0, field.LooseCount);
        Assert.Equal(0, field.FlyingCount);

        // 3. Retarget to partially overlapping maskB: overlapping grains stay stuck, old grains turn loose, new pour in.
        var maskB = new bool[cols * rows];
        for (int r = 6; r < 16; r++)
        {
            for (int c = 15; c < 25; c++)
            {
                maskB[r * cols + c] = true;
            }
        }
        field.Retarget(maskB, SandTextField.ChangeWindow);
        Assert.Equal(50, field.StuckCount); // columns 15..19 preserved!
        Assert.Equal(50, field.LooseCount); // columns 10..14 released into falling sand!
        Assert.Equal(50, field.PouringCount); // columns 20..24 scheduled to pour!

        for (int i = 0; i < 300; i++)
        {
            field.Step();
        }
        Assert.Equal(100, field.StuckCount);
        Assert.Equal(0, field.LooseCount);

        // 4. Dissolve: all stuck grains turn loose, tumble down, and expire -> fires TakeDissolved().
        field.SetDissolved(true, animate: true);
        Assert.True(field.IsDissolved);
        Assert.Equal(0, field.StuckCount);
        Assert.Equal(100, field.LooseCount);

        bool dissolvedDone = false;
        for (int i = 0; i < 300; i++)
        {
            field.Step();
            if (field.TakeDissolved())
            {
                dissolvedDone = true;
                break;
            }
        }
        Assert.True(dissolvedDone, "Expected TakeDissolved() to fire after last grain vanishes.");
        Assert.Equal(0, field.StuckCount);
        Assert.Equal(0, field.LooseCount);

        // 5. BuildColors produces 5 distinct luminance variants per palette color.
        var colors = new uint[256];
        SandTextField.BuildColors([(120, 140, 160)], colors);
        Assert.NotEqual(colors[0], colors[2]);
        Assert.NotEqual(colors[2], colors[4]);
    }

    [Fact]
    public void SandTextGlyphSampler_WithRealSystemFont_SamplesTrueGlyphOutlinesWithHollowCounters()
    {
        var textEngine = CreateShotTextEngine();
        if (textEngine is TestTextEngine)
        {
            return; // Only runs outline contour check when a real system TTF/TTC font is available.
        }

        var sampler = new SandTextGlyphSampler();
        const int cols = 120;
        const int rows = 80;
        var mask = new bool[cols * rows];
        sampler.BuildMask(textEngine, "O", null, FontWeight.Medium, FontStyle.Normal, em: 100.0, grain: 2.0, cols, rows, mask);

        int count = 0;
        int minC = cols, maxC = -1, minR = rows, maxR = -1;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                if (!mask[r * cols + c]) continue;
                count++;
                if (c < minC) minC = c;
                if (c > maxC) maxC = c;
                if (r < minR) minR = r;
                if (r > maxR) maxR = r;
            }
        }

        Assert.True(count > 200, $"Expected > 200 ink cells for real 'O' glyph, got {count}.");
        int midC = (minC + maxC) / 2;
        int midR = (minR + maxR) / 2;
        Assert.False(mask[midR * cols + midC], $"Expected hollow counter at center ({midC},{midR}) of letter 'O', proving true glyph outline rasterization.");
        Assert.True(mask[midR * cols + minC + 1] || mask[midR * cols + minC + 2], "Expected left stroke of 'O' to be filled.");
        Assert.True(mask[midR * cols + maxC - 1] || mask[midR * cols + maxC - 2], "Expected right stroke of 'O' to be filled.");
    }

    [Fact]
    public void SandText_PointerDigWordSwitchAndDissolve_AnimateWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 320f);
        SandText? sand = null;
        bool dissolvedFired = false;
        bool gatheredFired = false;
        var wordState = new State<string>("Mirage");

        host.Mount(() => new Div
        {
            Class = "w-full p-4",
            Children =
            [
                new SandText
                {
                    Key = "sand-main",
                    Text = wordState.Value,
                    FontSizeRatio = 0.18,
                    OnReady = s => sand = s,
                    OnDissolved = () => dissolvedFired = true,
                    OnGathered = () => gatheredFired = true,
                },
            ],
        });

        Assert.NotNull(sand);
        var surfaceBefore = host.FindBySlot("arc-sand-text-canvas") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);

        // Let intro pour finish (~2.2 s).
        for (int i = 0; i < 140; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(gatheredFired, "Expected OnGathered after intro pour.");
        Assert.Equal(0.0, sand!.Progress, precision: 3);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-sand-text-canvas"));

        // Sweep pointer across the middle of the letters to dig a channel.
        var rect = surfaceBefore!.GetBoundingClientRect();
        for (int step = 0; step < 8; step++)
        {
            float x = rect.Left + rect.Width * (0.28f + step * 0.06f);
            float y = rect.Top + rect.Height * 0.50f;
            host.MoveTo(new Point(x, y));
            host.AdvanceClock(16);
        }
        Assert.True(sand.Progress > 0.0, $"Expected pointer dig to dislodge grains (Progress={sand.Progress:F4}).");
        Assert.Same(surfaceBefore, host.FindBySlot("arc-sand-text-canvas"));

        // Switch word dynamically via reactive state -> retargets live without replacing DrawingSurfaceElement.
        gatheredFired = false;
        wordState.Value = "Oasis";
        host.Frame();
        Assert.Same(surfaceBefore, host.FindBySlot("arc-sand-text-canvas"));
        for (int i = 0; i < 160; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(gatheredFired, "Expected OnGathered after retargeting to Oasis.");
        Assert.Same(surfaceBefore, host.FindBySlot("arc-sand-text-canvas"));

        // Dissolve imperatively -> falls and vanishes -> fires OnDissolved.
        dissolvedFired = false;
        sand.Dissolve();
        for (int i = 0; i < 240; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(dissolvedFired, "Expected OnDissolved after Dissolve().");
        Assert.Equal(1.0, sand.Progress, precision: 3);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-sand-text-canvas"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SandText_ReducedMotion_FormsImmediatelyAndDisablesDigging()
    {
        using var host = new SpecialTestHost(width: 640f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        SandText? sand = null;
        bool dissolvedFired = false;
        host.Mount(new SandText
        {
            Text = "Mirage",
            FontSize = 52,
            OnReady = s => sand = s,
            OnDissolved = () => dissolvedFired = true,
        });

        Assert.NotNull(sand);
        // Under reduced motion, letters are immediately formed with Progress == 0 without needing clock ticks!
        Assert.Equal(0.0, sand!.Progress, precision: 3);

        // Pointer move should not dig grains under reduced motion.
        var surface = host.FindBySlot("arc-sand-text-canvas")!;
        var rect = surface.GetBoundingClientRect();
        host.MoveTo(new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f));
        host.AdvanceClock(48);
        Assert.Equal(0.0, sand.Progress, precision: 3);

        // Dissolve should clear immediately and raise OnDissolved synchronously.
        sand.Dissolve();
        Assert.True(dissolvedFired);
        Assert.Equal(1.0, sand.Progress, precision: 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SandText_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: official Preview stage ("Mirage" settled) + official Code demo ("Draft deleted" Standing)
        RenderVisualShot(
            Path.Combine(ShotDir, "SandText_default.png"),
            width: 760f,
            height: 540f,
            appearance: ArcAppearance.Light,
            accentPreset: ArcAccentPreset.Blue,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                Children =
                [
                    BuildPreviewCard("Mirage"),
                    BuildCodeCard("Draft deleted", "Standing"),
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Let the initial intro pour settle cleanly into full crisp letters.
                for (int i = 0; i < 120; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive state: top card ("Mirage") mid-dig with thrown grains & tumbling 45° sand dunes;
        //    bottom card ("Sandstorm") mid-retarget pour showing falling sand streams & collapsing old letters!
        var retargetWord = new State<string>("Mirage");
        RenderVisualShot(
            Path.Combine(ShotDir, "SandText_interactive.png"),
            width: 760f,
            height: 675f,
            appearance: ArcAppearance.Light,
            accentPreset: ArcAccentPreset.Blue,
            rootNode: new InteractiveShotRoot { RetargetWord = retargetWord },
            interact: (root, clock, runFrame) =>
            {
                // First settle both words cleanly.
                for (int i = 0; i < 120; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Trigger live word retarget on bottom card ("Mirage" -> "Sandstorm")!
                retargetWord.Value = "Sandstorm";
                runFrame();

                // Advance 14 frames so bottom card is richly mid-pour + mid-collapse, while actively sweeping pointer across top card!
                var canvases = FindAllBySlot(root.RootElement, "arc-sand-text-canvas");
                var topRect = canvases[0].GetBoundingClientRect();
                for (int step = 0; step < 14; step++)
                {
                    float t = step / 13f;
                    float px = topRect.Left + topRect.Width * (0.20f + t * 0.56f);
                    float py = topRect.Top + topRect.Height * (0.44f + MathF.Sin(t * MathF.PI * 1.5f) * 0.14f);
                    root.Input.DispatchPointer(new RawPointerEvent(
                        RawPointerEventType.Move,
                        PointerType.Mouse,
                        1,
                        new Point(px, py),
                        PointerButtons.None,
                        PointerButtons.None,
                        KeyModifiers.None,
                        clock.Now));
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // A few extra frames for thrown grains to arc and cascade into 45° dunes below "Mirage" while "Sandstorm" pours.
                for (int i = 0; i < 6; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: dark Surface Preview ("Mirage" in dark accent sand) + custom Desert Palette ("Oasis")
        RenderVisualShot(
            Path.Combine(ShotDir, "SandText_dark.png"),
            width: 760f,
            height: 615f,
            appearance: ArcAppearance.Dark,
            accentPreset: ArcAccentPreset.Blue,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                Children =
                [
                    BuildPreviewCard("Mirage"),
                    new Div
                    {
                        Class = "flex w-full items-end justify-center border border-border bg-surface",
                        Style = "max-width: 720px; min-height: 210px; padding: 32px 12px 16px 12px; border-radius: 24px;",
                        Children =
                        [
                            new SandText
                            {
                                Text = "Oasis",
                                FontSizeRatio = 0.18,
                                Palette =
                                [
                                    Color.Parse("#E3A857"),
                                    Color.Parse("#D48942"),
                                    Color.Parse("#F0C478"),
                                    Color.Parse("#C46D38"),
                                ],
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                for (int i = 0; i < 120; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Light dig accent on the lower "Oasis" card so dark mode shows both crisp settled letters & falling grains.
                var canvases = FindAllBySlot(root.RootElement, "arc-sand-text-canvas");
                var botRect = canvases[1].GetBoundingClientRect();
                for (int step = 0; step < 6; step++)
                {
                    float t = step / 5f;
                    var pt = new Point(
                        botRect.Left + botRect.Width * (0.56f + t * 0.18f),
                        botRect.Top + botRect.Height * 0.48f);
                    root.Input.DispatchPointer(new RawPointerEvent(
                        RawPointerEventType.Move, PointerType.Mouse, 1, pt,
                        PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now));
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                for (int i = 0; i < 5; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "SandText_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SandText_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SandText_dark.png")));
    }

    private sealed partial class InteractiveShotRoot : Component
    {
        public State<string> RetargetWord { get; set; } = new("Mirage");

        protected override Node Build()
        {
            string word = RetargetWord.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-6",
                Children =
                [
                    BuildPreviewCard("Mirage", "Mirage"),
                    BuildPreviewCard(word, word),
                ],
            };
        }
    }

    private static Node BuildPreviewCard(string word, string? selectedWord = null)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Style = "max-width: 720px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-end justify-center border border-border bg-surface",
                    Style = "min-height: 220px; padding: 36px 12px 16px 12px; border-radius: 24px;",
                    Children =
                    [
                        new SandText
                        {
                            Key = "card-sand",
                            Text = word,
                            FontSizeRatio = 0.18,
                        },
                    ],
                },
                new ArcSegmentedControl
                {
                    Options =
                    [
                        new("Mirage", "Mirage"),
                        new("Sandstorm", "Sandstorm"),
                        new("Oasis", "Oasis"),
                    ],
                    Value = selectedWord ?? word,
                },
            ],
        };
    }

    private static Node BuildCodeCard(string text, string status)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Style = "max-width: 560px;",
            Children =
            [
                new SandText
                {
                    Text = text,
                    FontSize = 44,
                },
                new Div
                {
                    Class = "flex items-center justify-center gap-2",
                    Children =
                    [
                        new ArcButton { Variant = ButtonVariant.Secondary, Children = [new UIText("Let go")] },
                        new ArcButton { Variant = ButtonVariant.Ghost, Children = [new UIText("Pour back")] },
                        new UIText(status) { Class = "text-sm text-secondary", Style = "margin-left: 8px;" },
                    ],
                },
            ],
        };
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        ArcAccentPreset accentPreset,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, AccentPreset = accentPreset });

        const float scale = 2f;
        var textEngine = CreateShotTextEngine();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), scale);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        var diagnostics = new List<UIDiagnostic>();
        root.Diagnostic += diagnostics.Add;
        ArcTheme.Attach(root);

        void RunFrames()
        {
            for (int i = 0; i < 20; i++)
            {
                root.RunFrame();
                if (!root.NeedsFrame) return;
            }
        }

        try
        {
            root.Mount(rootNode);
            RunFrames();
            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static TextEngine CreateShotTextEngine()
    {
        string[] candidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var fc = new FontCollection();
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > 0)
                {
                    string[] families = [.. fc.FamilyNames];
                    fc.SetGenericFamily("sans-serif", families);
                    fc.SetGenericFamily("system-ui", families);
                    fc.SetGenericFamily("ui-sans-serif", families);
                    fc.SetGenericFamily("monospace", families);
                    return new DefaultTextEngine(fc, defaultFontFamilies: families);
                }
            }
            catch
            {
                // Fall back to next candidate or TestTextEngine
            }
        }
        return new TestTextEngine();
    }

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }
}
