using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

[Collection("SpecialTheme")]
public sealed partial class DotMatrixLoaderFidelityTests
{
    private const double FrameSeconds = 1.0 / 60.0;
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static void StepEngine(DotMatrixLoaderEngine engine, double seconds)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += FrameSeconds)
        {
            engine.Step(FrameSeconds);
        }
    }

    // ---- Pure pattern, fill-order, glyph and engine fidelity tests (1:1 with TKCode.Arc) ----

    [Fact]
    public void AllSixVariants_ProduceDistinctAnimatedPatternsInUnitRange()
    {
        const int n = DotMatrixPatterns.DefaultGridSize;
        const int count = n * n;
        var ringIndex = new int[count];
        var ringPos = new int[count];
        var ringLen = new int[count];
        DotMatrixPatterns.ComputeRingTable(n, ringIndex, ringPos, ringLen);

        DotMatrixLoaderVariant[] variants = Enum.GetValues<DotMatrixLoaderVariant>();
        Assert.Equal(6, variants.Length);

        var samples = new Dictionary<DotMatrixLoaderVariant, double[]>();
        foreach (DotMatrixLoaderVariant variant in variants)
        {
            var t0 = new double[count];
            var t1 = new double[count];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    int idx = r * n + c;
                    double a = DotMatrixPatterns.PatternAt(variant, r, c, n, 0.4, ringIndex[idx], ringPos[idx], ringLen[idx]);
                    double b = DotMatrixPatterns.PatternAt(variant, r, c, n, 0.9, ringIndex[idx], ringPos[idx], ringLen[idx]);
                    Assert.True(double.IsFinite(a));
                    Assert.True(double.IsFinite(b));
                    Assert.InRange(a, 0.0, 1.0);
                    Assert.InRange(b, 0.0, 1.0);
                    t0[idx] = a;
                    t1[idx] = b;
                }
            }

            Assert.True(t0.Max() - t0.Min() > 0.4, $"{variant} lacked spatial contrast.");
            double delta = t0.Zip(t1, (a, b) => Math.Abs(a - b)).Sum();
            Assert.True(delta > 1.0, $"{variant} lacked temporal evolution.");
            samples[variant] = t0;
        }

        for (int i = 0; i < variants.Length; i++)
        {
            for (int j = i + 1; j < variants.Length; j++)
            {
                double diff = samples[variants[i]].Zip(samples[variants[j]], (a, b) => Math.Abs(a - b)).Sum();
                Assert.True(diff > 1.0, $"{variants[i]} and {variants[j]} produced overly similar patterns.");
            }
        }
    }

    [Fact]
    public void AllSixVariants_FillStrictlyInSpecifiedBijectiveOrder()
    {
        const int n = 7;
        const int count = n * n;
        var ranks = new int[count];

        foreach (DotMatrixLoaderVariant variant in Enum.GetValues<DotMatrixLoaderVariant>())
        {
            DotMatrixPatterns.BuildFillOrder(variant, n, ranks);
            Assert.Equal(count, ranks.Distinct().Count());
            Assert.Equal(0, ranks.Min());
            Assert.Equal(count - 1, ranks.Max());
        }

        // Wave: left to right (column 0 completes before column 1, ..., column 6 last).
        DotMatrixPatterns.BuildFillOrder(DotMatrixLoaderVariant.Wave, n, ranks);
        for (int r = 0; r < n; r++)
        {
            Assert.True(ranks[r * n + 0] < ranks[r * n + 1]);
            Assert.True(ranks[r * n + 5] < ranks[r * n + 6]);
        }

        // Spiral: clock hand sweeping clockwise from twelve (center first, then 12 -> 3 -> 6 -> 9).
        DotMatrixPatterns.BuildFillOrder(DotMatrixLoaderVariant.Spiral, n, ranks);
        Assert.Equal(0, ranks[3 * n + 3]);
        Assert.True(ranks[0 * n + 3] < ranks[3 * n + 6]);
        Assert.True(ranks[3 * n + 6] < ranks[6 * n + 3]);
        Assert.True(ranks[6 * n + 3] < ranks[3 * n + 0]);

        // Rain: bottom to top like a tank.
        DotMatrixPatterns.BuildFillOrder(DotMatrixLoaderVariant.Rain, n, ranks);
        for (int c = 0; c < n; c++)
        {
            Assert.InRange(ranks[6 * n + c], 0, n - 1);
            Assert.InRange(ranks[0 * n + c], count - n, count - 1);
        }

        // Ripple: growing disc from center outward.
        DotMatrixPatterns.BuildFillOrder(DotMatrixLoaderVariant.Ripple, n, ranks);
        Assert.Equal(0, ranks[3 * n + 3]);
        Assert.True(ranks[3 * n + 4] < ranks[2 * n + 2]);
        Assert.True(ranks[2 * n + 2] < ranks[0 * n + 0]);

        // Snake: ring by ring from outside in.
        DotMatrixPatterns.BuildFillOrder(DotMatrixLoaderVariant.Snake, n, ranks);
        Assert.Equal(0, ranks[0 * n + 0]);
        Assert.True(ranks[0 * n + 6] < 24);
        Assert.Equal(24, ranks[1 * n + 1]);
        Assert.Equal(40, ranks[2 * n + 2]);
        Assert.Equal(48, ranks[3 * n + 3]);

        // Scan: row by row like a printer.
        DotMatrixPatterns.BuildFillOrder(DotMatrixLoaderVariant.Scan, n, ranks);
        Assert.Equal(0, ranks[0 * n + 0]);
        Assert.Equal(6, ranks[0 * n + 6]);
        Assert.Equal(7, ranks[1 * n + 0]);
        Assert.Equal(48, ranks[6 * n + 6]);
    }

    [Fact]
    public void CheckAndCrossGlyphs_MatchExactGeometryAcrossGridSizes()
    {
        var check7 = new int[49];
        var cross7 = new int[49];
        int checkCount = DotMatrixPatterns.BuildCheckGlyph(7, check7);
        int crossCount = DotMatrixPatterns.BuildCrossGlyph(7, cross7);

        Assert.Equal(7, checkCount);
        Assert.Equal(9, crossCount);

        // Canonical 7x7 checkmark drawn strictly along its stroke.
        Assert.Equal(0, check7[3 * 7 + 0]);
        Assert.Equal(1, check7[4 * 7 + 1]);
        Assert.Equal(2, check7[5 * 7 + 2]);
        Assert.Equal(3, check7[4 * 7 + 3]);
        Assert.Equal(4, check7[3 * 7 + 4]);
        Assert.Equal(5, check7[2 * 7 + 5]);
        Assert.Equal(6, check7[1 * 7 + 6]);

        // Canonical 7x7 cross across rows/cols 1..5.
        Assert.Equal(0, cross7[1 * 7 + 1]);
        Assert.Equal(2, cross7[3 * 7 + 3]);
        Assert.Equal(4, cross7[5 * 7 + 5]);
        Assert.Equal(5, cross7[1 * 7 + 5]);
        Assert.Equal(8, cross7[5 * 7 + 1]);

        foreach (int size in new[] { 5, 6, 9, 11, 15 })
        {
            var check = new int[size * size];
            var cross = new int[size * size];
            int expectedCheckDots = size >= 10 ? size - 2 : size;
            Assert.Equal(expectedCheckDots, DotMatrixPatterns.BuildCheckGlyph(size, check));
            Assert.True(DotMatrixPatterns.BuildCrossGlyph(size, cross) >= 5);
        }
    }

    [Fact]
    public void DeterminateProgress_SpringsThroughFillOrderWithLeadingDotAndUnfilledTrace()
    {
        var engine = new DotMatrixLoaderEngine();
        engine.TransitionTo(DotMatrixLoaderVariant.Scan, DotMatrixLoaderStatus.Loading, 0.2);
        StepEngine(engine, 1.2);
        Assert.Equal(0.2, engine.DisplayedProgress, 2);
        Assert.Equal(1.0, engine.ProgressMix, 2);

        // Jumping 20% -> 80% sweeps through intermediate progress instead of snapping.
        engine.TransitionTo(DotMatrixLoaderVariant.Scan, DotMatrixLoaderStatus.Loading, 0.8);
        StepEngine(engine, 0.12);
        Assert.InRange(engine.DisplayedProgress, 0.25, 0.75);

        StepEngine(engine, 1.5);
        Assert.Equal(0.8, engine.DisplayedProgress, 2);

        int leadingRank = (int)Math.Floor(0.8 * 49);
        double filledIntensity = engine.Intensities[0];
        double leadingIntensity = engine.Intensities[leadingRank];
        Assert.True(leadingIntensity > filledIntensity, $"Expected leading dot ({leadingIntensity}) > filled ({filledIntensity}).");
        Assert.InRange(filledIntensity, 0.65, 0.95);

        double unfilledMax = 0.0;
        for (int i = leadingRank + 2; i < 49; i++)
        {
            unfilledMax = Math.Max(unfilledMax, engine.Intensities[i]);
        }
        Assert.True(unfilledMax > 0.01, "Expected unfilled dots to retain a faint live pattern trace.");
    }

    [Fact]
    public void Success_StaggersCheck45msWithOvershootAndFadesOthersOut()
    {
        var engine = new DotMatrixLoaderEngine();
        StepEngine(engine, 0.4);

        engine.TransitionTo(DotMatrixLoaderVariant.Wave, DotMatrixLoaderStatus.Success, null);
        StepEngine(engine, 0.05);
        Assert.True(engine.IsSettling);

        double restingGlyphR = engine.CellStep * DotMatrixLoaderTokens.GlyphDotRadiusRatio;
        double peakDot0Radius = 0.0;
        for (int i = 0; i < 120; i++)
        {
            engine.Step(FrameSeconds);
            peakDot0Radius = Math.Max(peakDot0Radius, engine.Radii[3 * 7 + 0]);
        }

        Assert.True(peakDot0Radius > restingGlyphR * 1.03, $"Expected glyph landing overshoot > {restingGlyphR * 1.03}, got {peakDot0Radius}.");
        Assert.False(engine.IsSettling);
        Assert.False(engine.NeedsFrames);

        for (int i = 0; i < 49; i++)
        {
            if (engine.CheckStroke[i] >= 0)
            {
                Assert.Equal(restingGlyphR, engine.Radii[i], 2);
                Assert.Equal(1.0, engine.Opacities[i], 2);
            }
            else
            {
                Assert.Equal(0.0, engine.Radii[i], 2);
                Assert.Equal(0.0, engine.Opacities[i], 2);
            }
        }
    }

    [Fact]
    public void Error_DrawsCrossWithDampedHorizontalShakeAndSettles()
    {
        var engine = new DotMatrixLoaderEngine();
        StepEngine(engine, 0.3);
        engine.TransitionTo(DotMatrixLoaderVariant.Rain, DotMatrixLoaderStatus.Error, null);

        double maxPosShake = 0.0;
        double minNegShake = 0.0;
        for (int i = 0; i < 120; i++)
        {
            engine.Step(FrameSeconds);
            maxPosShake = Math.Max(maxPosShake, engine.ShakeOffset);
            minNegShake = Math.Min(minNegShake, engine.ShakeOffset);
        }

        Assert.True(maxPosShake > 1.0);
        Assert.True(minNegShake < -0.5);
        Assert.Equal(0.0, engine.ShakeOffset);
        Assert.False(engine.IsSettling);
        Assert.False(engine.NeedsFrames);

        for (int i = 0; i < 49; i++)
        {
            Assert.Equal(engine.CrossStroke[i] >= 0 ? 1.0 : 0.0, engine.Opacities[i], 2);
        }
    }

    [Fact]
    public void VariantSwitchAndIdleTransition_BlendContinuouslyAndStopFramesWhenIdle()
    {
        var engine = new DotMatrixLoaderEngine();
        StepEngine(engine, 0.5);
        double[] before = engine.Intensities.ToArray();

        engine.TransitionTo(DotMatrixLoaderVariant.Spiral, DotMatrixLoaderStatus.Loading, null);
        for (int i = 0; i < 49; i++)
        {
            Assert.Equal(before[i], engine.Intensities[i], 6);
        }

        engine.TransitionTo(DotMatrixLoaderVariant.Spiral, DotMatrixLoaderStatus.Idle, null);
        Assert.True(engine.NeedsFrames);
        StepEngine(engine, 1.5);
        Assert.False(engine.IsSettling);
        Assert.False(engine.NeedsFrames);
        for (int i = 0; i < 49; i++)
        {
            Assert.Equal(0.0, engine.Intensities[i], 2);
        }
    }

    // ---- Component integration, lifecycle, OKLab tone, motion levels & zero-DOM-rebuild tests ----

    [Fact]
    public void Component_FullMotion_ZeroDomRebuilds_OklabToneCrossfade_AndSettleEvents()
    {
        using var host = new SpecialTestHost(width: 400f, height: 300f);
        DotMatrixLoader? instance = null;
        var statusState = new State<DotMatrixLoaderStatus>(DotMatrixLoaderStatus.Loading);
        var variantState = new State<DotMatrixLoaderVariant>(DotMatrixLoaderVariant.Wave);
        var progressState = new State<double?>((double?)null);
        var settledLog = new List<DotMatrixLoaderStatus>();
        var statusChanges = new List<DotMatrixLoaderStatus>();

        host.Mount(() => new Div
        {
            Class = "flex items-center justify-center p-6",
            Children =
            [
                new DotMatrixLoader
                {
                    Variant = variantState.Value,
                    Status = statusState.Value,
                    Progress = progressState.Value,
                    ShowLabel = true,
                    OnReady = l => instance = l,
                    OnStatusChanged = s => statusChanges.Add(s),
                    OnSettled = e => settledLog.Add(e.Status),
                },
            ],
        });

        Assert.NotNull(instance);
        Assert.Equal(7, instance!.Engine.GridSize);
        Assert.Equal(48f, instance.Size);
        Assert.True(instance.IsLooping);

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfacesBefore);

        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        Assert.Equal(tokens.Accent, instance.InkColor);

        // Advance 25 frames while loading: DrawingSurfaceElement identity must NEVER change!
        for (int i = 0; i < 25; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(instance.Engine.LoopTime > 0.3);
        Assert.Same(surfacesBefore[0], host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Transition to Success -> OKLab crossfade mid-way at ~100ms, settles cleanly after ~1.6s
        statusState.Value = DotMatrixLoaderStatus.Success;
        host.Frame();
        for (int i = 0; i < 6; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.NotEqual(tokens.Accent, instance.InkColor);
        Assert.NotEqual(tokens.Success, instance.InkColor);
        Assert.Empty(settledLog);
        Assert.True(instance.Engine.IsSettling);

        for (int i = 0; i < 100; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(tokens.Success, instance.InkColor);
        Assert.Equal([DotMatrixLoaderStatus.Success], settledLog);
        Assert.False(instance.IsLooping);
        Assert.Same(surfacesBefore[0], host.FindAll(static e => e is DrawingSurfaceElement).Single());

        // Transition to Error -> Danger tone + settled event
        statusState.Value = DotMatrixLoaderStatus.Error;
        host.Frame();
        for (int i = 0; i < 100; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(tokens.Danger, instance.InkColor);
        Assert.Equal([DotMatrixLoaderStatus.Success, DotMatrixLoaderStatus.Error], settledLog);
        Assert.False(instance.IsLooping);

        // Return to Loading -> resumes loop & returns to Accent
        statusState.Value = DotMatrixLoaderStatus.Loading;
        host.Frame();
        Assert.True(instance.IsLooping);
        for (int i = 0; i < 25; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(tokens.Accent, instance.InkColor);
        Assert.Equal(3, statusChanges.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Component_ReducedAndOffMotion_ComplyWithArcBusyPulseAndInstantResolve()
    {
        using var host = new SpecialTestHost(width: 400f, height: 300f);
        DotMatrixLoader? reducedLoader = null;
        DotMatrixLoader? offLoader = null;
        var statusState = new State<DotMatrixLoaderStatus>(DotMatrixLoaderStatus.Loading);
        var progressState = new State<double?>((double?)null);
        int reducedSettled = 0;

        host.Mount(() => new Div
        {
            Class = "flex items-center justify-center gap-6 p-6",
            Children =
            [
                new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Ripple,
                    Status = statusState.Value,
                    Progress = progressState.Value,
                    MotionLevel = ArcMotionLevel.Reduced,
                    OnReady = l => reducedLoader = l,
                    OnSettled = _ => reducedSettled++,
                },
                new DotMatrixLoader
                {
                    Variant = DotMatrixLoaderVariant.Snake,
                    Status = DotMatrixLoaderStatus.Loading,
                    MotionLevel = ArcMotionLevel.Off,
                    OnReady = l => offLoader = l,
                },
            ],
        });

        Assert.NotNull(reducedLoader);
        Assert.NotNull(offLoader);

        Assert.False(reducedLoader!.IsLooping);
        Assert.True(reducedLoader.IsPulsing);
        Assert.False(offLoader!.IsLooping);
        Assert.False(offLoader.IsPulsing);

        double[] frozenRadii = reducedLoader.Engine.Radii.ToArray();

        // Advance 900 ms (half of 1.8 s ArcBusyPulse period): opacity dips to ~0.45 while dots stay frozen.
        for (int i = 0; i < 27; i++)
        {
            host.AdvanceClock(33);
        }
        Assert.True(reducedLoader.PulseOpacity < 0.50, $"Expected reduced-motion pulse < 0.50, got {reducedLoader.PulseOpacity}.");
        Assert.True(reducedLoader.PulseOpacity >= DotMatrixBusyPulse.MinOpacity - 1e-9);
        Assert.Equal(frozenRadii, reducedLoader.Engine.Radii.ToArray());
        Assert.Equal(1.0, offLoader.PulseOpacity);

        // Progress updates immediately without spring lag under Reduced motion.
        progressState.Value = 0.5;
        host.Frame();
        Assert.Equal(0.5, reducedLoader.Engine.DisplayedProgress);

        // Resolution snaps immediately without shake and stops breathing.
        statusState.Value = DotMatrixLoaderStatus.Error;
        host.Frame();
        Assert.Equal(1, reducedSettled);
        Assert.False(reducedLoader.IsPulsing);
        Assert.Equal(1.0, reducedLoader.PulseOpacity);
        Assert.Equal(0.0, reducedLoader.Engine.ShakeOffset);
        Assert.Equal(ArcThemeManager.PeekTokens().Danger, reducedLoader.InkColor);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Component_SizePresets_LabelPlacement_Accessibility_AndCustomPattern()
    {
        using var host = new SpecialTestHost(width: 500f, height: 300f);
        var statusState = new State<DotMatrixLoaderStatus>(DotMatrixLoaderStatus.Loading);
        var progressState = new State<double?>(0.624);
        var decorativeState = new State<bool>(false);
        var placementState = new State<DotMatrixLabelPlacement>(DotMatrixLabelPlacement.Bottom);
        var showLabelState = new State<bool>(true);
        DotMatrixLoader? customLoader = null;

        host.Mount(() => new Div
        {
            Class = "flex items-center justify-center gap-6 p-6",
            Children =
            [
                new DotMatrixLoader
                {
                    SizePreset = DotMatrixLoaderSize.Large,
                    Status = statusState.Value,
                    Progress = progressState.Value,
                    ShowLabel = showLabelState.Value,
                    LabelPlacement = placementState.Value,
                    IsDecorative = decorativeState.Value,
                    Label = "Uploading archive",
                    SuccessLabel = "Upload complete",
                    ErrorLabel = "Upload failed",
                },
                new DotMatrixLoader
                {
                    GridSize = 9,
                    Size = 56f,
                    DotShape = DotMatrixDotShape.RoundedSquare,
                    CustomPattern = static (r, c, n, _) => r == c ? 1.0 : 0.1,
                    OnReady = l => customLoader = l,
                },
            ],
        });

        var loaders = host.FindAllBySlot("arc-dot-matrix-loader");
        var primary = loaders[0];
        Assert.Equal("Uploading archive", primary.GetAttribute("aria-label"));
        Assert.Equal("off", primary.GetAttribute("aria-live"));
        Assert.Equal("62", primary.GetAttribute("aria-valuenow"));
        Assert.Equal("62%", primary.GetAttribute("aria-valuetext"));
        Assert.True(primary.GetBoundingClientRect().Height > 64f);

        // Custom pattern lights the diagonal bright and off-diagonal dim
        Assert.NotNull(customLoader);
        Assert.Equal(9, customLoader!.Engine.GridSize);
        Assert.True(customLoader.Engine.Intensities[0] > 0.9);
        Assert.True(customLoader.Engine.Intensities[1] < 0.2);

        // Right placement expands horizontally
        placementState.Value = DotMatrixLabelPlacement.Right;
        host.Frame();
        Assert.True(primary.GetBoundingClientRect().Width > 64f);

        // Resolved state switches to polite live announcement
        statusState.Value = DotMatrixLoaderStatus.Success;
        host.Frame();
        Assert.Equal("Upload complete", primary.GetAttribute("aria-label"));
        Assert.Equal("polite", primary.GetAttribute("aria-live"));

        // Decorative hides from assistive tech
        decorativeState.Value = true;
        showLabelState.Value = false;
        host.Frame();
        Assert.Equal("true", primary.GetAttribute("aria-hidden"));
        Assert.Equal(64f, primary.GetBoundingClientRect().Width, 0.5f);
        Assert.Equal(64f, primary.GetBoundingClientRect().Height, 0.5f);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 2x Retina Real-Font Visual Verification Screenshots ----

    [Fact]
    public void DotMatrixLoader_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        DotMatrixPatternEvaluator diamondPattern = static (row, col, n, time) =>
        {
            double mid = (n - 1) * 0.5;
            double manhattan = (Math.Abs(row - mid) + Math.Abs(col - mid)) / Math.Max(1.0, mid * 2.0);
            double wave = 0.5 + 0.5 * Math.Sin(2.0 * Math.PI * (time / 1.2 - manhattan * 1.3));
            return Math.Pow(wave, 1.8);
        };

        // 1. Default Light: all 6 variants at signature poses + named size presets + 9x9 Scan inline pill
        RenderVisualShot(
            Path.Combine(ShotDir, "DotMatrixLoader_default.png"),
            width: 820f,
            height: 460f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 32px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-center rounded-[14px] border border-border bg-surface-muted",
                        Style = "padding: 22px 28px; gap: 32px;",
                        Children =
                        [
                            LabeledTile("Wave", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Wave, Size = 64f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Spiral", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Spiral, Size = 64f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Rain", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Rain, Size = 64f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Ripple", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Ripple, Size = 64f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Snake", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Snake, Size = 64f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Scan", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Scan, Size = 64f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-end justify-center",
                        Style = "gap: 32px;",
                        Children =
                        [
                            LabeledTile("Small (32)", new DotMatrixLoader { SizePreset = DotMatrixLoaderSize.Small, Variant = DotMatrixLoaderVariant.Ripple, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Medium (48)", new DotMatrixLoader { SizePreset = DotMatrixLoaderSize.Medium, Variant = DotMatrixLoaderVariant.Ripple, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("Large (64)", new DotMatrixLoader { SizePreset = DotMatrixLoaderSize.Large, Variant = DotMatrixLoaderVariant.Ripple, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            LabeledTile("ExtraLarge (96)", new DotMatrixLoader { SizePreset = DotMatrixLoaderSize.ExtraLarge, Variant = DotMatrixLoaderVariant.Ripple, MotionLevel = ArcMotionLevel.Off, IsDecorative = true }),
                            new Div
                            {
                                Class = "inline-flex items-center justify-center rounded-pill border border-border-subtle bg-surface-muted",
                                Style = "padding: 10px 16px; margin-bottom: 18px;",
                                Children =
                                [
                                    new DotMatrixLoader
                                    {
                                        Variant = DotMatrixLoaderVariant.Scan,
                                        GridSize = 9,
                                        Size = 36f,
                                        ShowLabel = true,
                                        LabelPlacement = DotMatrixLabelPlacement.Right,
                                        Label = "Indexing repository…",
                                        MotionLevel = ArcMotionLevel.Off,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light: mid-animation determinate fills with leading frontier glow + Success check + mid-shake Error cross + Idle + Custom Rounded LED
        var errorStatus = new State<DotMatrixLoaderStatus>(DotMatrixLoaderStatus.Loading);
        var successStatus = new State<DotMatrixLoaderStatus>(DotMatrixLoaderStatus.Loading);
        RenderVisualShot(
            Path.Combine(ShotDir, "DotMatrixLoader_interactive.png"),
            width: 820f,
            height: 460f,
            appearance: ArcAppearance.Light,
            rootNode: new InteractiveShotRoot
            {
                ErrorStatus = errorStatus,
                SuccessStatus = successStatus,
                DiamondPattern = diamondPattern,
            },
            interact: (_, clock, runFrame) =>
            {
                // Run initial indeterminate motion for ~240ms
                for (int i = 0; i < 15; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Trigger Success and let it settle cleanly into the 7-dot emerald checkmark
                successStatus.Value = DotMatrixLoaderStatus.Success;
                runFrame();
                for (int i = 0; i < 80; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Trigger Error and capture mid-shake (~260ms in: cross dots drawn, error shake & OKLab tone active!)
                errorStatus.Value = DotMatrixLoaderStatus.Error;
                runFrame();
                for (int i = 0; i < 16; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark Theme: Hero Preview stage + 6 live pattern tiles + Success/Error + 9x9 Scan inline pill
        RenderVisualShot(
            Path.Combine(ShotDir, "DotMatrixLoader_dark.png"),
            width: 820f,
            height: 500f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 22px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-center",
                        Style = "gap: 24px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center justify-center rounded-[14px] border border-border bg-surface-muted",
                                Style = "width: 240px; padding: 24px 20px; gap: 10px;",
                                Children =
                                [
                                    new DotMatrixLoader
                                    {
                                        Variant = DotMatrixLoaderVariant.Wave,
                                        Size = 84f,
                                        ShowLabel = true,
                                        Label = "Syncing",
                                        MotionLevel = ArcMotionLevel.Off,
                                    },
                                    new UIText("Wave · Indeterminate") { Class = "text-xs text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center justify-center rounded-[14px] border border-border bg-surface-muted",
                                Style = "width: 200px; padding: 24px 20px; gap: 10px;",
                                Children =
                                [
                                    new DotMatrixLoader
                                    {
                                        Variant = DotMatrixLoaderVariant.Spiral,
                                        Status = DotMatrixLoaderStatus.Success,
                                        Size = 84f,
                                        ShowLabel = true,
                                        SuccessLabel = "Synced",
                                        MotionLevel = ArcMotionLevel.Off,
                                    },
                                    new UIText("Spiral · Success") { Class = "text-xs text-muted" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center justify-center rounded-[14px] border border-border bg-surface-muted",
                                Style = "width: 200px; padding: 24px 20px; gap: 10px;",
                                Children =
                                [
                                    new DotMatrixLoader
                                    {
                                        Variant = DotMatrixLoaderVariant.Rain,
                                        Status = DotMatrixLoaderStatus.Error,
                                        Size = 84f,
                                        ShowLabel = true,
                                        ErrorLabel = "Sync failed",
                                        MotionLevel = ArcMotionLevel.Off,
                                    },
                                    new UIText("Rain · Error") { Class = "text-xs text-muted" },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-center",
                        Style = "gap: 10px;",
                        Children =
                        [
                            DarkTile("Wave", DotMatrixLoaderVariant.Wave, chosen: true),
                            DarkTile("Spiral", DotMatrixLoaderVariant.Spiral, chosen: false),
                            DarkTile("Rain", DotMatrixLoaderVariant.Rain, chosen: false),
                            DarkTile("Ripple", DotMatrixLoaderVariant.Ripple, chosen: false),
                            DarkTile("Snake", DotMatrixLoaderVariant.Snake, chosen: false),
                            DarkTile("Scan", DotMatrixLoaderVariant.Scan, chosen: false),
                        ],
                    },
                    new Div
                    {
                        Class = "inline-flex items-center justify-center rounded-pill border border-border-subtle bg-surface-muted",
                        Style = "padding: 10px 18px;",
                        Children =
                        [
                            new DotMatrixLoader
                            {
                                Variant = DotMatrixLoaderVariant.Scan,
                                GridSize = 9,
                                Size = 36f,
                                ShowLabel = true,
                                LabelPlacement = DotMatrixLabelPlacement.Right,
                                Label = "Indexing repository…",
                                MotionLevel = ArcMotionLevel.Off,
                            },
                        ],
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "DotMatrixLoader_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DotMatrixLoader_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DotMatrixLoader_dark.png")));
    }

    private sealed partial class InteractiveShotRoot : Component
    {
        public required State<DotMatrixLoaderStatus> ErrorStatus { get; set; }
        public required State<DotMatrixLoaderStatus> SuccessStatus { get; set; }
        public required DotMatrixPatternEvaluator DiamondPattern { get; set; }

        protected override Node Build() => new Div
        {
            Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
            Style = "gap: 28px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-center rounded-[14px] border border-border bg-surface-muted",
                    Style = "padding: 20px 28px; gap: 36px;",
                    Children =
                    [
                        LabeledTile("Wave · 64%", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Wave, Progress = 0.64, Size = 68f, IsDecorative = true }),
                        LabeledTile("Spiral · 64%", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Spiral, Progress = 0.64, Size = 68f, IsDecorative = true }),
                        LabeledTile("Rain · 64%", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Rain, Progress = 0.64, Size = 68f, IsDecorative = true }),
                        LabeledTile("Ripple · 64%", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Ripple, Progress = 0.64, Size = 68f, IsDecorative = true }),
                        LabeledTile("Snake · 64%", new DotMatrixLoader { Variant = DotMatrixLoaderVariant.Snake, Progress = 0.64, Size = 68f, IsDecorative = true }),
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "gap: 44px;",
                    Children =
                    [
                        new DotMatrixLoader
                        {
                            Variant = DotMatrixLoaderVariant.Wave,
                            Status = SuccessStatus.Value,
                            Size = 72f,
                            ShowLabel = true,
                            SuccessLabel = "Synced",
                        },
                        new DotMatrixLoader
                        {
                            Variant = DotMatrixLoaderVariant.Rain,
                            Status = ErrorStatus.Value,
                            Size = 72f,
                            ShowLabel = true,
                            ErrorLabel = "Sync failed",
                        },
                        new DotMatrixLoader
                        {
                            Variant = DotMatrixLoaderVariant.Scan,
                            Status = DotMatrixLoaderStatus.Idle,
                            Size = 72f,
                            ShowLabel = true,
                            IdleLabel = "Idle",
                        },
                        LabeledTile("Custom 9×9 LED", new DotMatrixLoader
                        {
                            GridSize = 9,
                            Size = 72f,
                            DotShape = DotMatrixDotShape.RoundedSquare,
                            CustomPattern = DiamondPattern,
                            AccentColor = Color.FromRgb(0x7C, 0x3A, 0xED),
                            InactiveColor = Color.FromRgba(0x7C, 0x3A, 0xED, 0x22),
                            IsDecorative = true,
                        }),
                    ],
                },
            ],
        };
    }

    private static Node LabeledTile(string caption, Node loader) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap: 10px;",
        Children =
        [
            loader,
            new UIText(caption) { Class = "text-xs font-medium text-secondary text-center" },
        ],
    };

    private static Node DarkTile(string caption, DotMatrixLoaderVariant variant, bool chosen) => new Div
    {
        Class = chosen
            ? "inline-flex flex-col items-center justify-center rounded-[8px] border border-accent bg-accent-subtle"
            : "inline-flex flex-col items-center justify-center rounded-[8px] border border-border bg-surface",
        Style = "min-width: 82px; padding: 10px 12px; gap: 6px;",
        Children =
        [
            new DotMatrixLoader { Variant = variant, Size = 32f, MotionLevel = ArcMotionLevel.Off, IsDecorative = true },
            new UIText(caption) { Class = chosen ? "text-xs font-medium text-foreground" : "text-xs font-medium text-secondary" },
        ],
    };

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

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
                // Fall back to next candidate
            }
        }
        return new TestTextEngine();
    }
}
