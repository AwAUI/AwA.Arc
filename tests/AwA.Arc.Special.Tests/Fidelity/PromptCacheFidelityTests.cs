using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="PromptCache"/>, <see cref="PromptCacheMath"/>, <see cref="PromptCacheTimeline"/>,
/// <see cref="PromptCacheEngine"/>, <see cref="PromptCachePainter"/>, interactive edit invalidation &amp; hover inspection,
/// Reduced/Off motion compliance, zero-DOM-rebuild animation stability, and 2x Retina real-font PNG visual snapshots.
/// </summary>
[Collection("SpecialTheme")]
public sealed class PromptCacheFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void PromptCacheMath_Classification_Cost_TTFT_Summaries_AndFormatters_MatchOfficialArc()
    {
        // Classify matrix
        Assert.Equal((PromptCacheRequestKind.Write, (int?)null), PromptCacheMath.Classify(warm: false, armed: false, changeIndex: 1, segmentCount: 4));
        Assert.Equal((PromptCacheRequestKind.Write, (int?)null), PromptCacheMath.Classify(warm: false, armed: true, changeIndex: 1, segmentCount: 4));
        Assert.Equal((PromptCacheRequestKind.Hit, (int?)null), PromptCacheMath.Classify(warm: true, armed: false, changeIndex: 1, segmentCount: 4));
        Assert.Equal((PromptCacheRequestKind.Partial, (int?)1), PromptCacheMath.Classify(warm: true, armed: true, changeIndex: 1, segmentCount: 4));
        Assert.Equal((PromptCacheRequestKind.Write, (int?)null), PromptCacheMath.Classify(warm: true, armed: true, changeIndex: 0, segmentCount: 4));

        // Built-in default prefix = 4100 + 2200 + 33800 + 5400 = 45500
        int[] segs = [4_100, 2_200, 33_800, 5_400];
        var pricing = PromptCacheDefaults.CreatePricing();
        Assert.Equal(45_500, PromptCacheMath.Sum(segs));

        // Request 1: cold write with 190 message tokens
        var r0 = PromptCacheMath.Compute(segs, 190, PromptCacheRequestKind.Write, null, pricing, PromptCacheMath.DefaultFirstToken);
        Assert.Equal(0, r0.CachedTokens);
        Assert.Equal(45_500, r0.WrittenTokens);
        Assert.Equal(45_690, r0.ProcessedTokens);
        Assert.Equal(45_500 * 3.75 / 1e6 + 190 * 3.00 / 1e6, r0.Cost, precision: 8);
        Assert.Equal(45_690 * 3.00 / 1e6, r0.UncachedCost, precision: 8);
        Assert.Equal(0.40 + 45_690 / 45_000.0, r0.FirstToken, precision: 6);

        // Request 2: full cache hit with 260 message tokens
        var r1 = PromptCacheMath.Compute(segs, 260, PromptCacheRequestKind.Hit, null, pricing, PromptCacheMath.DefaultFirstToken);
        Assert.Equal(45_500, r1.CachedTokens);
        Assert.Equal(0, r1.WrittenTokens);
        Assert.Equal(260, r1.ProcessedTokens);
        Assert.Equal(45_500 * 0.30 / 1e6 + 260 * 3.00 / 1e6, r1.Cost, precision: 8);
        Assert.Equal(0.40 + 260 / 45_000.0 + 45_500 / 600_000.0, r1.FirstToken, precision: 6);

        // Partial hit at segment 1 ("rules"): 4100 cached, 41400 rewritten + 420 message
        var r2 = PromptCacheMath.Compute(segs, 420, PromptCacheRequestKind.Partial, 1, pricing, PromptCacheMath.DefaultFirstToken);
        Assert.Equal(4_100, r2.CachedTokens);
        Assert.Equal(41_400, r2.WrittenTokens);
        Assert.Equal(41_820, r2.ProcessedTokens);
        Assert.Equal(1, r2.BreakIndex);

        // CostSummary after only write -> Higher = true (25% higher input cost on 1.25x write)
        var sWriteOnly = PromptCacheMath.CostSummary([r0]);
        Assert.True(sWriteOnly.Higher);
        Assert.Equal(25, sWriteOnly.Percent);

        // CostSummary after write + hit -> Higher = false (substantial savings)
        var sAfterHit = PromptCacheMath.CostSummary([r0, r1]);
        Assert.False(sAfterHit.Higher);
        Assert.InRange(sAfterHit.Percent, 30, 35);

        // SpeedSummary counts hits only
        var sp = PromptCacheMath.SpeedSummary([r0, r1, r2]);
        Assert.Equal(1, sp.Hits);
        Assert.Equal(r1.FirstToken, sp.FirstToken, precision: 6);
        Assert.True(sp.Speedup > 2.8);

        // Formatters
        Assert.Equal("0", PromptCacheMath.FormatTokens(0));
        Assert.Equal("240", PromptCacheMath.FormatTokens(240));
        Assert.Equal("6K", PromptCacheMath.FormatTokens(6_000));
        Assert.Equal("45.5K", PromptCacheMath.FormatTokens(45_500));
        Assert.Equal("1.2M", PromptCacheMath.FormatTokens(1_200_000));
        Assert.Equal("$0.0144", PromptCacheMath.FormatCost(0.01443));
        Assert.Equal("$3.75", PromptCacheMath.FormatPrice(3.75));
        Assert.Equal("0.48s", PromptCacheMath.FormatSeconds(0.4816));
        Assert.Equal("3.0x", PromptCacheMath.FormatSpeedup(2.96));
        Assert.Equal("71%", PromptCacheMath.FormatPercent(70.6));
        Assert.Equal("4:21", PromptCacheMath.FormatClock(261));
        Assert.Equal("5-minute", PromptCacheMath.DescribeTtl(300));
        Assert.Equal("1-hour", PromptCacheMath.DescribeTtl(3600));
        Assert.Equal("90-second", PromptCacheMath.DescribeTtl(90));
        Assert.Equal("5 minutes", PromptCacheMath.DurationWords(300));
        Assert.Equal("1 hour", PromptCacheMath.DurationWords(3600));
        Assert.Equal("0.1", PromptCacheMath.FormatRatio(0.10));
        Assert.Equal("1.25", PromptCacheMath.FormatRatio(1.25));

        // TTL countdown & ring follow
        Assert.Equal(300, PromptCacheMath.RemainingSeconds(0, 300));
        Assert.Equal(60, PromptCacheMath.RemainingSeconds(240, 300));
        Assert.True(PromptCacheMath.IsLow(240, 300));
        Assert.False(PromptCacheMath.IsLow(239, 300));
        Assert.Equal(0.5, PromptCacheMath.Drained(150, 300), precision: 6);
        double followed = PromptCacheMath.Follow(0, 1, 1.0 / 60.0);
        Assert.InRange(followed, 0.20, 0.23); // ~21.7% per 60Hz frame
    }

    [Fact]
    public void PromptCacheTimeline_Plans_SqrtLayout_AndCurves_MatchOfficialArc()
    {
        int[] tokens = [4_100, 2_200, 33_800, 5_400];
        double[] grows = PromptCacheTimeline.Grows(tokens);
        Assert.Equal(Math.Sqrt(4_100), grows[0], precision: 6);
        Assert.Equal(Math.Sqrt(33_800), grows[2], precision: 6);

        double msgGrow = Math.Sqrt(420);
        double[] durs = PromptCacheTimeline.SweepDurations(grows, msgGrow);
        double sumDurs = 0;
        for (int i = 0; i < durs.Length; i++) sumDurs += durs[i];
        Assert.True(sumDurs > 0.9 && sumDurs < PromptCacheTimeline.SweepSeconds);

        // Write plan
        var writePlan = PromptCacheTimeline.Plan(PromptCacheRequestKind.Write, null, durs, start: 1.0, full: true);
        Assert.Equal(0, writePlan.CachedTo);
        Assert.Equal(0, writePlan.SweepFrom);
        Assert.Equal(1.0, writePlan.SweepStarts[0], precision: 6);
        Assert.Equal(1.0 + sumDurs, writePlan.FlightStart, precision: 6);
        Assert.Equal(writePlan.FlightStart + PromptCacheTimeline.LandAfter, writePlan.Land, precision: 6);
        Assert.Equal(writePlan.Land + PromptCacheTimeline.DoneAfterLand, writePlan.Done, precision: 6);

        // Hit plan
        var hitPlan = PromptCacheTimeline.Plan(PromptCacheRequestKind.Hit, null, durs, start: 5.0, full: true);
        Assert.Equal(4, hitPlan.CachedTo);
        Assert.Equal(5.0 + PromptCacheTimeline.HitSeconds, hitPlan.Done, precision: 6);
        Assert.Equal(5.0 + PromptCacheTimeline.RefreshDelay, hitPlan.RefreshAt, precision: 6);
        Assert.Equal(5.0 + PromptCacheTimeline.HitMessageDelay, hitPlan.MessageStart, precision: 6);
        Assert.True(double.IsNaN(hitPlan.FlightStart));

        // Partial plan breaking at index 1
        var partialPlan = PromptCacheTimeline.Plan(PromptCacheRequestKind.Partial, 1, durs, start: 8.0, full: true);
        Assert.Equal(1, partialPlan.CachedTo);
        Assert.Equal(1, partialPlan.SweepFrom);
        Assert.Equal(8.0 + PromptCacheTimeline.MarkDelay, partialPlan.MarkStart, precision: 6);
        Assert.Equal(8.0 + PromptCacheTimeline.PartialPanelDelay, partialPlan.PanelWritingAt, precision: 6);
        Assert.Equal(8.0 + PromptCacheTimeline.PartialSweepDelay, partialPlan.SweepStarts[1], precision: 6);
        Assert.True(double.IsNaN(partialPlan.SweepStarts[0]));

        // Reduced motion plan collapses all timings to start
        var reducedPlan = PromptCacheTimeline.Plan(PromptCacheRequestKind.Partial, 1, durs, start: 3.0, full: false);
        Assert.Equal(3.0, reducedPlan.Done, precision: 6);
        Assert.Equal(1, reducedPlan.CachedTo);

        // Sqrt Layout checks: 4 segments + 2px gaps + message slot fit exactly inside 400px
        Span<Rect> rects = stackalloc Rect[4];
        Rect msgRect = PromptCacheTimeline.Layout(grows, 0, 4, msgGrow, 0, 0, 400, 10, 2, rects);
        Assert.Equal(0f, rects[0].X, precision: 3);
        Assert.Equal(rects[0].Right + 2f, rects[1].X, precision: 3);
        Assert.Equal(rects[3].Right + 2f, msgRect.X, precision: 3);
        Assert.Equal(400f, msgRect.Right, precision: 2);
        Assert.True(rects[2].Width > rects[1].Width); // 33.8K > 2.2K

        // Easing endpoints & monotonicity
        Assert.Equal(0.0, PromptCacheTimeline.EaseArcStandard(0.0), precision: 5);
        Assert.Equal(1.0, PromptCacheTimeline.EaseArcStandard(1.0), precision: 5);
        Assert.True(PromptCacheTimeline.EaseArcStandard(0.3) > 0.5); // strong ease-out
        Assert.Equal(0.0, PromptCacheTimeline.EaseArcInOut(0.0), precision: 5);
        Assert.Equal(0.5, PromptCacheTimeline.EaseArcInOut(0.5), precision: 3);
        Assert.Equal(1.0, PromptCacheTimeline.EaseArcInOut(1.0), precision: 5);
    }

    [Fact]
    public void PromptCache_Lifecycle_PartialInvalidation_Expiry_Step_AndReducedMotion()
    {
        // 1. Full non-looping story: Write -> Hit -> Arm edit -> Partial hit -> Hit -> Idle drain -> Expired
        using (var host = new SpecialTestHost(width: 820f, height: 680f))
        {
            PromptCache? pc = null;
            var results = new List<PromptCacheResult>();
            var legacyEvents = new List<(int Idx, PromptCacheState State, double Cost)>();
            int expiredCount = 0;

            host.Mount(new PromptCache
            {
                AutoPlay = true,
                IsLooping = false,
                OnReady = c => pc = c,
                OnRequestResult = results.Add,
                OnRequestCompleted = (i, s, cost) => legacyEvents.Add((i, s, cost)),
                OnExpired = () => expiredCount++,
            });

            Assert.NotNull(pc);
            Assert.Equal(PromptCacheState.Empty, pc!.CacheState);
            Assert.True(pc.IsPlaying);

            // Advance past Request 1 write (opening 0.704 + sweep ~1.03 + land 0.45 + done 0.067 + roll 0.42 ~= 2.7s)
            pc.AdvanceStory(2.9);
            Assert.Single(results);
            Assert.Equal(PromptCacheRequestKind.Write, results[0].Kind);
            Assert.True(results[0].IsCold);
            Assert.Equal(PromptCacheState.Warm, pc.CacheState);
            Assert.Single(legacyEvents);

            // Advance past Request 2 full cache hit
            pc.AdvanceStory(2.5);
            Assert.Equal(2, results.Count);
            Assert.Equal(PromptCacheRequestKind.Hit, results[1].Kind);
            Assert.Equal(45_500, results[1].CachedTokens);
            Assert.Equal(PromptCacheState.Hit, legacyEvents[1].State);

            // Arm edit toggle -> Request 3 becomes Partial hit at "rules" (index 1) and consumes arm
            var toggleBtn = host.FindBySlot("arc-prompt-cache-invalidate");
            Assert.NotNull(toggleBtn);
            host.Click(toggleBtn!);
            Assert.True(pc.ChangeArmed);

            pc.AdvanceStory(3.6);
            Assert.Equal(3, results.Count);
            Assert.Equal(PromptCacheRequestKind.Partial, results[2].Kind);
            Assert.Equal(1, results[2].BreakIndex);
            Assert.Equal("rules", results[2].BreakSegmentId);
            Assert.True(results[2].IsChanged);
            Assert.False(pc.ChangeArmed);
            Assert.Equal(PromptCacheState.Invalidated, legacyEvents[2].State);

            // Advance through Request 4 hit + idle drain to expiry
            pc.AdvanceStory(9.5);
            Assert.Equal(4, results.Count);
            Assert.Equal(PromptCacheRequestKind.Hit, results[3].Kind);
            Assert.Equal(1, expiredCount);
            Assert.Equal(PromptCacheState.Expired, pc.CacheState);
            Assert.True(pc.IsFinished);
            Assert.Empty(host.Diagnostics);
        }

        // 2. StepForward sends exactly one request and pauses cleanly; Restart rewinds to empty
        using (var host = new SpecialTestHost(width: 820f, height: 680f))
        {
            PromptCache? pc = null;
            host.Mount(new PromptCache
            {
                AutoPlay = false,
                OnReady = c => pc = c,
            });

            Assert.False(pc!.IsPlaying);
            Assert.Empty(pc.Results);

            pc.StepForward();
            Assert.True(pc.IsStepping);
            for (int i = 0; i < 160; i++) host.AdvanceClock(16);

            Assert.Single(pc.Results);
            Assert.False(pc.IsStepping);
            Assert.False(pc.IsPlaying);

            pc.Restart();
            Assert.Equal(PromptCacheState.Empty, pc.CacheState);
            Assert.Empty(pc.Results);
            Assert.False(pc.IsPlaying); // RestartKeepsPlayState = true
            Assert.Empty(host.Diagnostics);
        }

        // 3. Reduced motion opens directly on the finished round (all 4 requests completed, cache warm)
        using (var host = new SpecialTestHost(width: 820f, height: 680f))
        {
            PromptCache? pc = null;
            host.Mount(new PromptCache
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
                OnReady = c => pc = c,
            });

            Assert.NotNull(pc);
            Assert.Equal(4, pc!.Results.Count);
            Assert.Equal(PromptCacheState.Warm, pc.CacheState);
            Assert.False(pc.IsPlaying);
            Assert.True(pc.Engine.HasCost);
            Assert.True(pc.Engine.HasHits);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void PromptCache_HoverInspection_AndZeroDomRebuildAcrossFrames()
    {
        using var host = new SpecialTestHost(width: 840f, height: 680f);
        PromptCache? pc = null;
        host.Mount(new PromptCache { OnReady = c => pc = c });

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count); // stage surface + stats surface

        // Advance 45 continuous animation frames across opening -> write sweep -> flight -> warm without rebuilding DrawingSurfaceElements
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(24);
        }

        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        // Hover over a segment updates HoveredRow/HoveredSegment without diagnostics
        pc!.SetHoveredSegment(0, 2);
        Assert.Equal(0, pc.HoveredRow);
        Assert.Equal(2, pc.HoveredSegment);
        host.AdvanceClock(100);
        pc.SetHoveredSegment(-1, -1);
        Assert.Equal(-1, pc.HoveredRow);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PromptCache_VisualSnapshots_LightInteractiveAndDark_2xRetinaRealFont()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: Wide 744px card mid-round with Request 1 Write done, Request 2 Hit done,
        //    Request 3 Hit done, Request 4 actively Reading cache with passing luminance band, warm TTL ring,
        //    45.5K tokens cached, live savings & 3.0x speedup!
        PromptCache? defaultPc = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "PromptCache_default.png"),
            width: 800f,
            height: 610f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center p-7 bg-background",
                Children =
                [
                    new PromptCache
                    {
                        AutoPlay = true,
                        IsLooping = false,
                        OnReady = c => defaultPc = c,
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                // Advance into Request 4 reading band (~6.95s: R1 done ~2.25, R2 done ~4.29, R3 done ~6.33, R4 starts ~7.78)
                defaultPc!.AdvanceStory(7.98);
                runFrames();
            });

        // 2. Interactive Light Mode Showcase:
        //    Top (744px): Armed prefix edit -> Request 3 Partial hit MID-FLIGHT with amber 2x20 break marker,
        //                 flying segments gliding from Request 3 into the Cache Panel, and hover tooltip!
        //    Bottom-left (420px): Narrow/Compact stacked layout with 3-line request rows and stacked statistics!
        //    Bottom-right (456px): Custom Code Review bot (Quill 2 Mini, 1-hour cache, armed Edit the style guide)!
        PromptCache? flightPc = null;
        PromptCache? narrowPc = null;
        PromptCache? reviewPc = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "PromptCache_interactive.png"),
            width: 940f,
            height: 1680f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 p-7 bg-background",
                Children =
                [
                    new PromptCache
                    {
                        AutoPlay = true,
                        IsLooping = false,
                        OnReady = c => flightPc = c,
                    },
                    new Div
                    {
                        Class = "flex w-full items-start justify-center gap-6",
                        Style = "max-width: 900px;",
                        Children =
                        [
                            new PromptCache
                            {
                                Width = 420f,
                                AutoPlay = false,
                                IsLooping = false,
                                OnReady = c => narrowPc = c,
                            },
                            new PromptCache
                            {
                                Width = 456f,
                                Title = "Review bot cache",
                                TtlSeconds = 3600,
                                ChangeSegmentId = "style",
                                Model = new PromptCacheModel("Quill 2 Mini", ArcIcons.Sparkles),
                                Pricing = new PromptCachePricing { InputPrice = 1.20, CacheWritePrice = 2.40, CacheReadPrice = 0.12 },
                                Segments =
                                [
                                    new("repo", "Repository map", 7_400),
                                    new("style", "Style guide", 1_800),
                                    new("diff", "Open diff", 21_500),
                                ],
                                Requests =
                                [
                                    new("Flag any unchecked null returns in the parser", 140, 0),
                                    new("Suggest a clearer name for the retry helper", 90, 64),
                                    new("Does the new migration need a rollback step?", 210, 118),
                                ],
                                AutoPlay = false,
                                IsLooping = false,
                                OnReady = c => reviewPc = c,
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Top: Request 1 Write + Request 2 Hit done (~4.8s), then arm edit -> advance into Request 3 Partial hit mid-flight!
                flightPc!.AdvanceStory(4.8);
                flightPc.SetChangeArmed(true);
                // R3 starts at ~5.745, sweep takes ~0.85s after 0.24s delay -> flight starts at ~6.83s, mid-air across the gap at ~6.92s
                flightPc.AdvanceStory(2.12);
                flightPc.SetHoveredSegment(1, 2, instant: true); // Hover Knowledge base on Request 2 (Cached hit)

                // Bottom-left Narrow: finished 4-request round
                narrowPc!.JumpToEnd();

                // Bottom-right Code Review: Request 1 Write + Request 2 Hit done, armed Edit the style guide!
                reviewPc!.AdvanceStory(5.0);
                reviewPc.SetChangeArmed(true);

                // Settle the 160ms caption crossfade on reviewPc cleanly while keeping flightPc paused mid-air
                flightPc.Pause();
                for (int i = 0; i < 14; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Mode Showcase:
        //    Top (744px): Active mid-hit with passing luminous band, warm TTL ring, 71% lower input cost, 3.0x faster!
        //    Bottom (744px): Expired dashed cache panel state with TimerOff warning icon and expired caption!
        PromptCache? darkWarm = null;
        PromptCache? darkExpired = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "PromptCache_dark.png"),
            width: 800f,
            height: 1180f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 p-7 bg-background",
                Children =
                [
                    new PromptCache
                    {
                        AutoPlay = true,
                        IsLooping = false,
                        OnReady = c => darkWarm = c,
                    },
                    new PromptCache
                    {
                        AutoPlay = true,
                        IsLooping = false,
                        OnReady = c => darkExpired = c,
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                // Top: Request 4 mid-read band (luminous band on dark surface + warm TTL ring)
                darkWarm!.AdvanceStory(7.98);

                // Bottom: Advance all the way through idle drain to Expired dashed panel state
                darkExpired!.AdvanceStory(15.5);

                runFrames();
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "PromptCache_default.png")).Length > 10_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "PromptCache_interactive.png")).Length > 10_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "PromptCache_dark.png")).Length > 10_000);
    }

    // ------------------------------------------------------------------ Retina Screenshot Helper

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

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
