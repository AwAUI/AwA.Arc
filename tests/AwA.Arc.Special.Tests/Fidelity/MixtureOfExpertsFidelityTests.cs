using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="MixtureOfExperts"/> verifying exact <c>TKCode.Arc</c> sparse MoE
/// planner arithmetic, FNV-1a + Mulberry32 score synthesis, capacity enforcement &amp; pass-through semantics,
/// 2.2 s / 1.8 s timeline &amp; scene computation, wide/narrow geometry &amp; arc-length path interpolation,
/// interactive hover/pin inspection &amp; Top-K re-planning, Reduced/Off motion compliance, zero per-frame DOM
/// rebuilds, and 2x Retina real-font PNG visual verification across Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class MixtureOfExpertsFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void Planner_DefaultStory_MatchesOfficialRouteCountsDropsAndPassThrough()
    {
        var tokens = MixtureOfExpertsSamples.CreateTokens();
        var experts = MixtureOfExpertsSamples.CreateExperts();
        Assert.Equal(8, experts.Count);
        Assert.Equal(15, tokens.Count);

        // Top 2, capacity factor 1.0 -> ceil(1 * 15 * 2 / 8) = 4 slots per expert; 28 accepted routes, 2 dropped.
        var planTop2 = MixtureOfExpertsPlanner.Plan(tokens, experts.Count, 2, 1.0);
        Assert.Equal(4, planTop2.Capacity);
        Assert.Equal(28, planTop2.Routes[^1].Routes);
        int droppedTop2 = 0;
        foreach (var r in planTop2.Routes) droppedTop2 += r.Dropped.Count;
        Assert.Equal(2, droppedTop2);

        // First token "Ada": People (3, score 58) & Syntax (0, score 24) -> 58 / 82 = 71%, 24 / 82 = 29%
        var ada = planTop2.Routes[0];
        Assert.Equal("Ada", ada.Token);
        Assert.Equal([3, 0], ada.Experts);
        Assert.Equal(71, MixtureOfExpertsPlanner.Percent(ada.Weights[0]));
        Assert.Equal(29, MixtureOfExpertsPlanner.Percent(ada.Weights[1]));
        Assert.Empty(ada.Dropped);

        // Top 1, capacity factor 1.0 -> ceil(1 * 15 * 1 / 8) = 2 slots per expert; final "." passes through!
        var planTop1 = MixtureOfExpertsPlanner.Plan(tokens, experts.Count, 1, 1.0);
        Assert.Equal(2, planTop1.Capacity);
        Assert.True(planTop1.Routes[^1].IsPassThrough);
        Assert.Equal(".", planTop1.Routes[^1].Token);
        Assert.Single(planTop1.Routes[^1].Dropped);

        // Infinite capacity never drops
        var planInf = MixtureOfExpertsPlanner.Plan(tokens, experts.Count, 2, double.PositiveInfinity);
        Assert.True(planInf.IsUnlimited);
        Assert.Equal(30, planInf.Routes[^1].Routes);
        foreach (var r in planInf.Routes) Assert.Empty(r.Dropped);
    }

    [Fact]
    public void Planner_NormalizeSynthesizeTopKCapacityAndLoadBalance_MatchOfficialMath()
    {
        // Normalize ignores negative/NaN, pads missing with 0, uniform when all zero
        double[] norm = MixtureOfExpertsPlanner.Normalize([10, -5, double.NaN, 30], 4);
        Assert.Equal(0.25, norm[0], precision: 9);
        Assert.Equal(0.0, norm[1], precision: 9);
        Assert.Equal(0.0, norm[2], precision: 9);
        Assert.Equal(0.75, norm[3], precision: 9);

        double[] uniform = MixtureOfExpertsPlanner.Normalize([0, -1], 4);
        foreach (double v in uniform) Assert.Equal(0.25, v, precision: 9);

        // Stable FNV-1a + Mulberry32 synthesis: identical text always produces identical normalized scores
        double[] s1 = MixtureOfExpertsPlanner.Synthesize(" return", 5);
        double[] s2 = MixtureOfExpertsPlanner.Synthesize(" return", 5);
        Assert.Equal(s1, s2);
        double sum = 0;
        foreach (double v in s1) sum += v;
        Assert.Equal(1.0, sum, precision: 9);

        // Top-K ties favor lower expert index
        Assert.Equal([0, 2], MixtureOfExpertsPlanner.TopK([0.4, 0.2, 0.4, 0.0], 2));

        // Capacity floating-point guard (1.25 * 11 * 1 / 5 = 2.75 -> 3; 1.0 * 8 * 2 / 4 = 4.0 -> 4)
        Assert.Equal(3, MixtureOfExpertsPlanner.Capacity(1.25, 11, 1, 5));
        Assert.Equal(4, MixtureOfExpertsPlanner.Capacity(1.0, 8, 2, 4));
        Assert.Equal(int.MaxValue, MixtureOfExpertsPlanner.Capacity(double.PositiveInfinity, 15, 2, 8));

        // LoadBalance: (E - max/mean) / (E - 1)
        Assert.Null(MixtureOfExpertsPlanner.LoadBalance([0, 0, 0, 0]));
        Assert.Equal(1.0, MixtureOfExpertsPlanner.LoadBalance([3, 3, 3, 3])!.Value, precision: 9);
        Assert.Equal(0.0, MixtureOfExpertsPlanner.LoadBalance([4, 0, 0, 0])!.Value, precision: 9);

        // Parameters parsing and Active(k)
        var codeParams = MixtureOfExpertsParameters.Parse("96, 4, 7.5");
        Assert.Equal(96.0, codeParams.Total, precision: 9);
        Assert.Equal(11.5, codeParams.Active(1), precision: 9);
        Assert.Equal(19.0, codeParams.Active(2), precision: 9);
        Assert.Equal("11.5", MixtureOfExpertsParameters.FormatBillions(codeParams.Active(1)));
        Assert.Equal("30", MixtureOfExpertsParameters.FormatBillions(MixtureOfExpertsParameters.Default.Active(2)));
    }

    [Fact]
    public void TimelineAndScene_PhasesAndInspectionModes_MatchOfficialSpec()
    {
        var plan = MixtureOfExpertsPlanner.Plan(MixtureOfExpertsSamples.CreateTokens(), 8, 2, 1.0);

        // Full motion phases across 2.2s period
        Assert.Equal(MixtureOfExpertsPhase.Entering, MixtureOfExpertsTimeline.At(0.05, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.ToRouter, MixtureOfExpertsTimeline.At(0.30, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Scored, MixtureOfExpertsTimeline.At(0.60, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.ToExperts, MixtureOfExpertsTimeline.At(0.95, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Lit, MixtureOfExpertsTimeline.At(1.25, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.ToMerge, MixtureOfExpertsTimeline.At(1.50, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.ToOutput, MixtureOfExpertsTimeline.At(1.75, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Done, MixtureOfExpertsTimeline.At(2.00, 15, false).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Summary, MixtureOfExpertsTimeline.At(33.0, 15, false).Phase);

        // Reduced motion phases across 1.8s period
        Assert.Equal(MixtureOfExpertsPhase.Scored, MixtureOfExpertsTimeline.At(0.20, 15, true).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Lit, MixtureOfExpertsTimeline.At(0.80, 15, true).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Done, MixtureOfExpertsTimeline.At(1.30, 15, true).Phase);
        Assert.Equal(MixtureOfExpertsPhase.Summary, MixtureOfExpertsTimeline.At(27.0, 15, true).Phase);

        // Inspected token shows complete route at once with loads after that token
        var summaryMoment = MixtureOfExpertsTimeline.At(33.0, 15, false);
        var tokScene = MixtureOfExpertsScene.Compute(plan, summaryMoment, false, MixtureOfExpertsInspectKind.Token, 0);
        Assert.Equal(0, tokScene.InputToken);
        Assert.Equal(0, tokScene.OutputToken);
        Assert.Equal(1, tokScene.Counted);
        Assert.Equal(MixtureOfExpertsLooks.TileFirst, tokScene.Tiles[3]);
        Assert.Equal(MixtureOfExpertsLooks.TileSecond, tokScene.Tiles[0]);
        Assert.Equal(MixtureOfExpertsLooks.TokenInspected, tokScene.TokenLooks[0]);
        Assert.Equal(MixtureOfExpertsFooterKind.Route, tokScene.Footer);

        // Inspected expert clears choice colors on stage and tints/dims sequence tokens
        var exScene = MixtureOfExpertsScene.Compute(plan, summaryMoment, false, MixtureOfExpertsInspectKind.Expert, 3);
        Assert.Equal(MixtureOfExpertsLooks.TileInspected, exScene.Tiles[3]);
        Assert.Equal(MixtureOfExpertsLooks.LoadInspected, exScene.LoadLooks[3]);
        Assert.False(exScene.PacketsVisible);
        Assert.Equal(MixtureOfExpertsLooks.TokenFirst, exScene.TokenLooks[0]); // "Ada" -> People is first choice
        Assert.False(exScene.TokenDim[0]);
        Assert.True(exScene.TokenDim[1]); // "wrote" -> not routed to People
        Assert.Equal(MixtureOfExpertsFooterKind.Expert, exScene.Footer);
    }

    [Fact]
    public void LayoutAndPath_WideAndNarrowGeometry_AndArcLengthSampling_AreExact()
    {
        var wide = MixtureOfExpertsLayout.Build(694f, 8);
        Assert.True(wide.IsWide);
        Assert.Equal(294f, wide.Height, precision: 2);
        Assert.True(wide.HasColumnLabels);
        Assert.Equal(8, wide.Tiles.Length);
        Assert.True(wide.FlowIn.Length > 10.0);
        Assert.True(wide.Curves[0].Length > 10.0);
        var midPt = wide.Curves[0].PointAt(wide.Curves[0].Length * 0.5);
        Assert.True(midPt.X > wide.Tiles[0].Right && midPt.X < wide.Joint.X);
        Assert.NotNull(wide.Curves[0].BuildSubPath(2.0, wide.Curves[0].Length * 0.6));

        var narrow = MixtureOfExpertsLayout.Build(326f, 8);
        Assert.False(narrow.IsWide);
        Assert.Equal(MixtureOfExpertsLayout.NarrowHeight, narrow.Height, precision: 2);
        Assert.False(narrow.HasColumnLabels);
        Assert.Equal(MixtureOfExpertsLayout.NarrowTileHeight, narrow.Tiles[0].Height, precision: 2);
        Assert.Equal(50f, narrow.Tracks[0].Height, precision: 2);
    }

    [Fact]
    public void InteractiveControls_TopKSwitch_PinUnpin_Events_AndZeroDomRebuilds_WorkCleanly()
    {
        using var host = new SpecialTestHost(width: 820f, height: 680f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        MixtureOfExperts? card = null;
        var routedTokens = new List<int>();
        var legacyRouted = new List<int>();

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Style = "max-width:760px;",
            Children =
            [
                new MixtureOfExperts
                {
                    OnReady = c => card = c,
                    OnRouted = r => routedTokens.Add(r.Index),
                    OnTokenRouted = (idx, _) => legacyRouted.Add(idx),
                },
            ],
        });

        Assert.NotNull(card);
        Assert.Equal(30.0, card!.ActiveParameters, precision: 6);
        Assert.Equal(4, card.Capacity);
        Assert.True(card.IsPlaying);

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 4);

        // Advance through 2 full token cycles (4400 ms = 275 frames) -> ZERO DOM rebuilds!
        for (int i = 0; i < 90; i++)
        {
            host.AdvanceClock(50);
        }

        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        Assert.True(routedTokens.Count >= 2, $"Expected at least 2 routed events, got {routedTokens.Count}");
        Assert.Equal(routedTokens, legacyRouted);

        // Switch Top-K to Top 1 via button click -> re-plans in place, updates active parameters to 18B
        host.Click(host.FindBySlot("arc-mixture-of-experts-top-1")!);
        Assert.Equal(18.0, card.ActiveParameters, precision: 6);
        Assert.Equal(2, card.Capacity);

        // Switch back to Top 2
        host.Click(host.FindBySlot("arc-mixture-of-experts-top-2")!);
        Assert.Equal(30.0, card.ActiveParameters, precision: 6);

        // Pin token 0 -> pauses playback & updates inspected index + footer text
        card.PinToken(0);
        host.Frame();
        Assert.Equal(0, card.InspectedTokenIndex);
        Assert.False(card.IsPlaying);
        Assert.Contains("People", card.FooterLineText, StringComparison.Ordinal);
        Assert.Contains("Ada", card.FooterNoteText, StringComparison.Ordinal);

        // Unpin -> resumes playback
        card.Unpin();
        host.Frame();
        Assert.Equal(-1, card.InspectedTokenIndex);
        Assert.True(card.IsPlaying);

        // Pin expert 3 (People)
        card.PinExpert(3);
        host.Frame();
        Assert.Equal(3, card.InspectedExpertIndex);
        Assert.Contains("People", card.FooterLineText, StringComparison.Ordinal);

        // Escape key releases pin
        host.KeyDown(host.FindBySlot("arc-mixture-of-experts"), PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, card.InspectedExpertIndex);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedAndOffMotion_OpenOnSummary_AndRouteAgainStepsWithoutTravelOrLooping()
    {
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new SpecialTestHost(width: 820f, height: 680f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });

            MixtureOfExperts? card = null;
            host.Mount(new Div
            {
                Class = "p-6 bg-background",
                Children = [new MixtureOfExperts { OnReady = c => card = c }],
            });

            Assert.NotNull(card);
            Assert.True(card!.IsReducedRun);
            Assert.True(card.IsFinished);
            Assert.False(card.IsPlaying);
            Assert.Equal(-1, card.CurrentTokenIndex);
            Assert.Contains("15 tokens routed", card.FooterLineText, StringComparison.Ordinal);

            // Click Route again -> steps through reduced beats without travel, and stops at summary (no loop)
            host.Click(host.FindBySlot("arc-mixture-of-experts-play")!);
            Assert.True(card.IsPlaying);
            Assert.False(card.IsFinished);
            Assert.Equal(0, card.CurrentTokenIndex);

            // Advance 1.8s * 15 + 1s = 28s
            for (int i = 0; i < 280; i++)
            {
                host.AdvanceClock(100);
            }
            Assert.True(card.IsFinished);
            Assert.False(card.IsPlaying);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void VisualShots_RenderRetina2x_LightInteractiveAndDark()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Theme — mid-story active routing (token "7" during ToMerge with lit router bars, tiles, curves & trails!)
        MixtureOfExperts? defaultCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "MixtureOfExperts_default.png"),
            width: 820f,
            height: 556f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            motionLevel: ArcMotionLevel.Full,
            rootNode: new Div
            {
                Class = "flex items-start justify-center p-7 bg-background w-full h-full",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width:760px;",
                        Children =
                        [
                            new MixtureOfExperts
                            {
                                AutoPlay = false,
                                OnReady = c => defaultCard = c,
                            },
                        ],
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                // Seek into token 7 ("7") during ToMerge (1.50 s) so router bars, lit Digits/Math tiles,
                // cubic Bézier merge curves, travelling packets with 2-part trails, sequence chips, and load bar are all active!
                defaultCard!.SeekStoryTime(7 * MixtureOfExpertsTimeline.Period + 1.50);
                runFrames();
            });

        // 2. Interactive Showcase — Top: Pinned token "." with dropped-capacity warning (dashed tile + TriangleAlert);
        //    Bottom left: Narrow 360px top-to-bottom stage mid-flight; Bottom right: Narrow 360px expert-inspected ("People")!
        MixtureOfExperts? pinnedCard = null;
        MixtureOfExperts? narrowCard = null;
        MixtureOfExperts? expertInspectCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "MixtureOfExperts_interactive.png"),
            width: 820f,
            height: 1260f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            motionLevel: ArcMotionLevel.Full,
            rootNode: new Div
            {
                Class = "flex flex-col items-center gap-6 p-6 bg-background w-full h-full",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width:760px;",
                        Children =
                        [
                            new MixtureOfExperts
                            {
                                AutoPlay = false,
                                OnReady = c => pinnedCard = c,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-start justify-center gap-6 w-full",
                        Style = "max-width:760px;",
                        Children =
                        [
                            new Div
                            {
                                Style = "width:360px;flex-shrink:0;",
                                Children =
                                [
                                    new MixtureOfExperts
                                    {
                                        AutoPlay = false,
                                        CardWidthHint = 360f,
                                        OnReady = c => narrowCard = c,
                                    },
                                ],
                            },
                            new Div
                            {
                                Style = "width:360px;flex-shrink:0;",
                                Children =
                                [
                                    new MixtureOfExperts
                                    {
                                        AutoPlay = false,
                                        CardWidthHint = 360f,
                                        Title = "Routing in a code model",
                                        TopK = 1,
                                        Parameters = MixtureOfExpertsParameters.Parse("96, 4, 7.5"),
                                        CapacityFactor = 1.25,
                                        Experts =
                                        [
                                            new("Keywords", "Reserved words such as if, for and return.", ArcIcons.Code),
                                            new("Names", "Variables, functions and types.", ArcIcons.Hash),
                                            new("Literals", "Numbers and quoted strings.", ArcIcons.Quote),
                                            new("Operators", "Arithmetic, comparison and assignment.", ArcIcons.Equal),
                                            new("Punctuation", "Brackets, commas and semicolons.", ArcIcons.Terminal),
                                        ],
                                        Tokens =
                                        [
                                            new("for", [62, 12, 3, 4, 6]),
                                            new("(", [5, 3, 2, 9, 70]),
                                            new("item", [8, 66, 4, 3, 2]),
                                            new(" in", [48, 21, 2, 9, 3]),
                                            new(" cart", [4, 71, 6, 2, 3]),
                                            new(")", [3, 2, 2, 8, 74]),
                                            new(" total"),
                                            new(" +=", [3, 5, 2, 68, 9]),
                                            new(" 0.5", [2, 6, 59, 12, 3]),
                                            new(";", [2, 2, 3, 6, 77]),
                                            new(" return"),
                                        ],
                                        OnReady = c => expertInspectCard = c,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Pin token 14 (".") -> Marks is full (dropped warning), Glue takes it; advance wall clock so fades settle!
                pinnedCard!.SeekStoryTime(14 * MixtureOfExpertsTimeline.Period + 1.25);
                pinnedCard.PinToken(14);
                // Narrow card mid-gate travel on token 2 ("f") -> Syntax & Math active with packets
                narrowCard!.SeekStoryTime(2 * MixtureOfExpertsTimeline.Period + 0.96);
                // Code model at summary, pin expert 0 ("Keywords") -> highlights tokens routed to Keywords, dims others!
                expertInspectCard!.SeekStoryTime(11 * MixtureOfExpertsTimeline.Period);
                expertInspectCard.PinExpert(0);
                for (int i = 0; i < 40; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Theme — mid-animation ToMerge on token 12 ("Rust" -> People & Syntax with glowing Bezier curves & trails!)
        MixtureOfExperts? darkCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "MixtureOfExperts_dark.png"),
            width: 820f,
            height: 556f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            motionLevel: ArcMotionLevel.Full,
            rootNode: new Div
            {
                Class = "flex items-start justify-center p-7 bg-background w-full h-full",
                Children =
                [
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width:760px;",
                        Children =
                        [
                            new MixtureOfExperts
                            {
                                AutoPlay = false,
                                OnReady = c => darkCard = c,
                            },
                        ],
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                darkCard!.SeekStoryTime(12 * MixtureOfExpertsTimeline.Period + 1.52);
                runFrames();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "MixtureOfExperts_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "MixtureOfExperts_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "MixtureOfExperts_dark.png")));
    }

    // ------------------------------------------------------------------ Retina Real-Font Shot Harness

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        ArcMotionLevel motionLevel,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = appearance,
            MotionLevel = motionLevel,
        });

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
                // Fall back to next candidate
            }
        }
        return new TestTextEngine();
    }
}
