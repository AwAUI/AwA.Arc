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

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="SpeculativeDecoding"/> verifying exact <c>TKCode.Arc</c> Weyl+Murmur3 RNG,
/// <see cref="DecodePlanner"/> simulation &amp; recorded replay arithmetic, <see cref="DecodeTimeline"/> phase &amp; sweep
/// timing, interactive controls (Play/Pause/Step/Restart, DraftLength slider, Compare toggle, Status Loading/Error/Retry),
/// Reduced/Off motion compliance, zero per-frame DOM rebuilds, and 2x Retina real-font PNG visual verification.
/// </summary>
[Collection("SpecialTheme")]
public sealed class SpeculativeDecodingFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void Planner_DefaultSampleAndSeed_MatchesOfficialExactTotalsAndPeakAtDraft4()
    {
        var plan = DecodePlanner.Simulate(
            SpeculativeDecodingSamples.Tokens,
            draftLength: 4,
            seed: SpeculativeDecodingSamples.Seed,
            defaultEase: SpeculativeDecoding.DefaultEase);

        Assert.Equal(6, plan.Passes);
        Assert.Equal(24, plan.Drafted);
        Assert.Equal(16, plan.Accepted);
        Assert.Equal(22, plan.Tokens.Count);

        var stats = plan.Total(0.1);
        Assert.NotNull(stats);
        Assert.Equal(2.6, Math.Round(stats!.Speedup, 1, MidpointRounding.AwayFromZero), precision: 6);
        Assert.Equal(3.7, Math.Round(stats.TokensPerPass, 1, MidpointRounding.AwayFromZero), precision: 6);
        Assert.Equal(67, (int)Math.Round(stats.Acceptance * 100.0, MidpointRounding.AwayFromZero));

        // Round 0: "Tomorrow", " at" accepted; " 7" missed -> " 9" proposed, "," discarded; target writes " 7".
        var r0 = plan.Rounds[0];
        Assert.Equal(4, r0.Count);
        Assert.Equal(2, r0.Accepted);
        Assert.Equal(" 9", r0.Missed);
        Assert.Equal(" 7", r0.Target);
        Assert.False(r0.IsBonus);

        // Speedup peaks at draft length 4 across 2..8
        double peakAt4 = stats.Speedup;
        for (int k = SpeculativeDecoding.MinDraftLength; k <= SpeculativeDecoding.MaxDraftLength; k++)
        {
            if (k == 4) continue;
            var alt = DecodePlanner.Simulate(SpeculativeDecodingSamples.Tokens, k, SpeculativeDecodingSamples.Seed, SpeculativeDecoding.DefaultEase).Total(0.1)!;
            Assert.True(peakAt4 >= alt.Speedup - 1e-6, $"Expected speedup peak at K=4 ({peakAt4:0.###}) >= K={k} ({alt.Speedup:0.###})");
        }
    }

    [Fact]
    public void Planner_RecordedCodeCompletionAndPlaceholder_MatchOfficialSpec()
    {
        var plan = DecodePlanner.Replay(SpeculativeDecodingSamples.CodeCompletion);
        Assert.Equal(6, plan.Passes);
        Assert.Equal(23, plan.Drafted);
        Assert.Equal(18, plan.Accepted);
        Assert.Equal(24, plan.Tokens.Count);
        Assert.True(plan.Rounds[0].IsBonus);
        Assert.False(plan.Rounds[1].IsBonus);
        Assert.Equal("acc", plan.Rounds[1].Missed);
        Assert.Equal("sum", plan.Rounds[1].Target);
        Assert.True(plan.Rounds[5].IsBonus);

        string joined = string.Concat(plan.Tokens);
        Assert.Equal("const total = items.reduce((sum, item) => sum + item.price * item.qty, 0);", joined);

        // Missing custom Miss string falls back to "…" preserving leading space
        var missPlan = DecodePlanner.Simulate([new DecodeToken(" hello", 0.0), new DecodeToken("!", 1.0)], 2, 1, 0.9);
        Assert.Equal(" …", missPlan.Rounds[0].Drafts[0]);
        Assert.Equal(0, missPlan.Rounds[0].Accepted);
        Assert.Equal(" hello", missPlan.Rounds[0].Target);

        // Ordinals
        Assert.Equal("first", SpeculativeDecodingLabels.Ordinal(1));
        Assert.Equal("second", SpeculativeDecodingLabels.Ordinal(2));
        Assert.Equal("eighth", SpeculativeDecodingLabels.Ordinal(8));
        Assert.Equal("9th", SpeculativeDecodingLabels.Ordinal(9));
        Assert.Equal("11th", SpeculativeDecodingLabels.Ordinal(11));
        Assert.Equal("12th", SpeculativeDecodingLabels.Ordinal(12));
        Assert.Equal("13th", SpeculativeDecodingLabels.Ordinal(13));
        Assert.Equal("21st", SpeculativeDecodingLabels.Ordinal(21));
        Assert.Equal("22nd", SpeculativeDecodingLabels.Ordinal(22));
        Assert.Equal("23rd", SpeculativeDecodingLabels.Ordinal(23));
    }

    [Fact]
    public void Timeline_PhasesSweepVerdictsAndCompareClock_AreExact()
    {
        var plan = DecodePlanner.Simulate(SpeculativeDecodingSamples.Tokens, 4, SpeculativeDecodingSamples.Seed, SpeculativeDecoding.DefaultEase);
        var tl = new DecodeTimeline(plan, draftCost: 0.1, pass: 0.64);

        Assert.Equal(6, tl.Count);
        Assert.Equal(0.0, tl.Start(0), precision: 9);
        Assert.Equal(4 * 0.1 * 0.64, tl.VerifyStart(0), precision: 9);
        Assert.Equal(tl.VerifyStart(0) + 0.4 * 0.64, tl.SweepEnd(0), precision: 9);
        Assert.Equal(tl.VerifyStart(0) + 0.72 * 0.64, tl.Settle(0), precision: 9);
        Assert.Equal(tl.VerifyStart(0) + 0.64, tl.End(0), precision: 9);

        // Sweep runs 0..k over SweepShare * Pass
        Assert.Equal(0.0, tl.Sweep(0, tl.VerifyStart(0)), precision: 9);
        Assert.Equal(2.0, tl.Sweep(0, tl.VerifyStart(0) + 0.2 * 0.64), precision: 9);
        Assert.Equal(4.0, tl.Sweep(0, tl.SweepEnd(0)), precision: 9);

        // Verdict time is midpoint of cell j in sweep
        Assert.Equal(tl.VerifyStart(0) + (0.5 / 4.0) * 0.4 * 0.64, tl.VerdictTime(0, 0), precision: 9);
        Assert.Equal(0, tl.SettledAt(tl.Settle(0) - 0.001));
        Assert.Equal(1, tl.SettledAt(tl.Settle(0) + 0.001));

        // Compare clock writes 1 token per pass at m * Pass + 0.72 * Pass
        Assert.Equal(0, tl.CompareWritten(0.72 * 0.64 - 0.001));
        Assert.Equal(1, tl.CompareWritten(0.72 * 0.64 + 0.001));
        Assert.Equal(22, tl.CompareWritten(tl.CompareEnd + 0.01));
    }

    [Fact]
    public void InteractivePlayback_ZeroDomRebuilds_ControlsStepCompareAndStatusStates_WorkCleanly()
    {
        using var host = new SpecialTestHost(width: 820f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        SpeculativeDecoding? card = null;
        DecodeStats? completedStats = null;
        int legacyTokens = 0;
        int legacyPasses = 0;
        int draftChanges = 0;
        bool? lastCompare = null;

        host.Mount(new Div
        {
            Class = "p-6 bg-background",
            Style = "max-width:740px;",
            Children =
            [
                new SpeculativeDecoding
                {
                    OnReady = c => card = c,
                    OnRunCompleted = s => completedStats = s,
                    OnCompleted = (toks, passes, _) => { legacyTokens = toks; legacyPasses = passes; },
                    OnDraftLengthChanged = _ => draftChanges++,
                    OnComparingChanged = v => lastCompare = v,
                },
            ],
        });

        Assert.NotNull(card);
        Assert.True(card!.IsPlaying);
        Assert.Equal(4, card.EffectiveDraftLength);
        Assert.False(card.EffectiveIsComparing);

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count); // Status surface + unified Stage+Stats surface

        // Advance through the ENTIRE 6-pass run (~5.5 seconds, 240+ frames) -> ZERO DOM rebuilds of the surfaces!
        for (int i = 0; i < 240; i++)
        {
            host.AdvanceClock(25);
        }

        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        Assert.NotNull(completedStats);
        Assert.Equal(22, completedStats!.Tokens);
        Assert.Equal(6, completedStats.Passes);
        Assert.Equal(22, legacyTokens);
        Assert.Equal(6, legacyPasses);
        Assert.True(card.IsFinished);
        Assert.False(card.IsPlaying);
        Assert.Contains("Finished in 6 target passes", card.StatusText, StringComparison.Ordinal);

        // Turning Compare ON after speculative finished seamlessly resumes clock for the target-only line!
        card.SetComparing(true);
        host.Frame();
        Assert.True(lastCompare);
        Assert.True(card.EffectiveIsComparing);
        Assert.True(card.IsPlaying);
        Assert.False(card.IsFinished);
        Assert.Contains("still writing", card.StatusText, StringComparison.Ordinal);

        // Step pauses playback and advances to next checkpoint
        card.Restart();
        host.Frame();
        Assert.True(card.IsPlaying);
        host.Click(host.FindBySlot("arc-speculative-decoding-step")!);
        host.Frame();
        Assert.False(card.IsPlaying);
        Assert.True(card.StoryTime > 0.1);

        // Changing draft length replans and restarts
        card.SetDraftLength(6, playFromStart: true);
        host.Frame();
        Assert.Equal(6, card.EffectiveDraftLength);
        Assert.Equal(1, draftChanges);
        Assert.True(card.IsPlaying);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedMotionAndStatusStates_RespectOfficialContracts()
    {
        // Reduced motion: opens in Ready state (does not autoplay), plays cleanly on Play()
        using (var host = new SpecialTestHost(width: 780f, height: 520f))
        {
            SpeculativeDecoding? reducedCard = null;
            host.Mount(new SpeculativeDecoding
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
                OnReady = c => reducedCard = c,
            });
            Assert.NotNull(reducedCard);
            Assert.False(reducedCard!.IsPlaying);
            Assert.Contains("Guess 4 tokens cheaply", reducedCard.StatusText, StringComparison.Ordinal);

            reducedCard.Play();
            host.AdvanceClock(500);
            Assert.True(reducedCard.IsPlaying);
            Assert.True(reducedCard.StoryTime > 0.3);
            Assert.Empty(host.Diagnostics);
        }

        // Loading & Error status states + Retry callback
        using (var host = new SpecialTestHost(width: 780f, height: 520f))
        {
            SpeculativeDecoding? errorCard = null;
            int retries = 0;
            host.Mount(new SpeculativeDecoding
            {
                Status = SpeculativeDecodingStatus.Error,
                ErrorText = "The trace from the inference server could not be read",
                OnRetryRequested = () => retries++,
                OnReady = c => errorCard = c,
            });
            Assert.NotNull(errorCard);
            Assert.False(errorCard!.IsPlaying);
            Assert.Equal("The trace from the inference server could not be read", errorCard.StatusText);

            var retryBtn = host.FindBySlot("arc-speculative-decoding-retry");
            Assert.NotNull(retryBtn);
            host.Click(retryBtn!);
            Assert.Equal(1, retries);
            Assert.Empty(host.Diagnostics);
        }

        // Recorded replay hides Draft length slider
        using (var host = new SpecialTestHost(width: 780f, height: 520f))
        {
            SpeculativeDecoding? replayCard = null;
            host.Mount(new SpeculativeDecoding
            {
                Rounds = SpeculativeDecodingSamples.CodeCompletion,
                OnReady = c => replayCard = c,
            });
            Assert.NotNull(replayCard);
            Assert.True(replayCard!.IsReplay);
            Assert.Null(host.FindBySlot("arc-speculative-decoding-draft-slider"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void VisualFidelity_Renders2xRetinaScreenshots_LightInteractiveAndDark()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Theme — Round 1 mid-verification (Round 0 landed in Output with purple/blue underlines,
        //    Round 1 showing accepted ',', 'the', rejected struck-through 'north' -> '× east', discarded 'wing', rolling stats active!)
        SpeculativeDecoding? defaultCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "SpeculativeDecoding_default.png"),
            width: 780f,
            height: 490f,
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
                        Style = "max-width:720px;",
                        Children =
                        [
                            new SpeculativeDecoding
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
                var tl = defaultCard!.Timeline;
                // Right after all verdicts of Round 1 are revealed (before settle), Round 0 already settled & underlined!
                defaultCard.SeekStoryTime(tl.LastVerdict(1) + 0.14, snapMotion: true);
                runFrames();
            });

        // 2. Interactive Composite — Own Answer ("Refund reply" comparing with target alone mid-sweep + bonus/rejection),
        //    plus Narrow 380px card & Error-with-Retry state side by side below!
        SpeculativeDecoding? refundCard = null;
        SpeculativeDecoding? narrowCard = null;
        IReadOnlyList<DecodeToken> refundTokens =
        [
            new("Your", 0.97),
            new(" refund", 0.7, " order"),
            new(" of", 0.95),
            new(" $", 0.9),
            new("48", 0.1, "40"),
            new(".", 0.95),
            new("20", 0.2, "00"),
            new(" was", 0.95),
            new(" approved", 0.8, " sent"),
            new(" and", 0.9),
            new(" should", 0.75, " will"),
            new(" reach", 0.8, " show"),
            new(" your", 0.95),
            new(" card", 0.6, " account"),
            new(" within", 0.85, " in"),
            new(" 5", 0.3, " 3"),
            new(" business", 0.9),
            new(" days", 0.97),
            new(".", 0.99),
        ];

        CaptureRetinaShot(
            Path.Combine(ShotDir, "SpeculativeDecoding_interactive.png"),
            width: 820f,
            height: 1040f,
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
                            new SpeculativeDecoding
                            {
                                Title = "Refund reply",
                                DraftLength = 5,
                                IsComparing = true,
                                DraftLabel = "Lark 1B",
                                DraftDetail = "1B, fast",
                                TargetLabel = "Orca 70B",
                                TargetDetail = "70B",
                                Tokens = refundTokens,
                                AutoPlay = false,
                                OnReady = c => refundCard = c,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-start justify-center gap-5 w-full",
                        Style = "max-width:760px;",
                        Children =
                        [
                            new Div
                            {
                                Style = "width:380px;flex-shrink:0;",
                                Children =
                                [
                                    new SpeculativeDecoding
                                    {
                                        CardWidthHint = 380f,
                                        AutoPlay = false,
                                        OnReady = c => narrowCard = c,
                                    },
                                ],
                            },
                            new Div
                            {
                                Style = "width:360px;flex-shrink:0;",
                                Children =
                                [
                                    new SpeculativeDecoding
                                    {
                                        Title = "Trace status",
                                        CardWidthHint = 360f,
                                        Status = SpeculativeDecodingStatus.Error,
                                        ErrorText = "The trace from the inference server could not be read",
                                        OnRetryRequested = static () => { },
                                        AutoPlay = false,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                var rtl = refundCard!.Timeline;
                // Round 2 mid-sweep with verdicts visible and target-only race trailing behind!
                int r = Math.Min(2, rtl.Count - 1);
                refundCard.SeekStoryTime(rtl.LastVerdict(r) + 0.12, snapMotion: true);

                var ntl = narrowCard!.Timeline;
                // Narrow card showing completed summary!
                narrowCard.SeekStoryTime(ntl.MainEnd + 0.45, snapMotion: true);
                runFrames();
            });

        // 3. Dark Theme — Compare race ON, mid-run Round 2 (bonus cell / accepted checks / purple+blue underlines in dark mode!)
        SpeculativeDecoding? darkCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "SpeculativeDecoding_dark.png"),
            width: 780f,
            height: 560f,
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
                        Style = "max-width:720px;",
                        Children =
                        [
                            new SpeculativeDecoding
                            {
                                IsComparing = true,
                                AutoPlay = false,
                                OnReady = c => darkCard = c,
                            },
                        ],
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                var dtl = darkCard!.Timeline;
                // Round 2 (all 4 kept -> bonus target cell '+ for'!) right after sweep completes!
                int bonusRound = 2;
                for (int r = 0; r < dtl.Count; r++)
                {
                    if (dtl.Plan.Rounds[r].IsBonus)
                    {
                        bonusRound = r;
                        break;
                    }
                }
                darkCard.SeekStoryTime(dtl.SweepEnd(bonusRound) + 0.14, snapMotion: true);
                runFrames();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "SpeculativeDecoding_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SpeculativeDecoding_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SpeculativeDecoding_dark.png")));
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
