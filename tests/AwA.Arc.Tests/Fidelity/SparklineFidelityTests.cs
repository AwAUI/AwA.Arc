using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="Sparkline"/> covering:
/// TKCode.Arc Fritsch–Carlson monotone cubic / linear / step curve sampling, normalization &amp; edge cases,
/// arc-length pen-tip parameterization, 840 ms pen-stroke mount reveal + end-dot landing, 161-point
/// shared-grid spring morphing on data updates, interactive pointer &amp; keyboard scrubbing with dimmed
/// future trail + rolling caption + floating tooltip pill, dashed reference line &amp; min/max highlights,
/// Light/Dark OKLCH theme reactivity, Full/Reduced/Off motion compliance, cached <see cref="VectorPath"/>
/// reuse across high-density grids, clean <c>OnUnmount()</c>, Gallery registration, backward compatibility,
/// and ZERO per-frame DOM / curve rebuilds.
/// </summary>
[Collection("ArcTheme")]
public sealed partial class SparklineFidelityTests
{
    static SparklineFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Curves_Normalization_PenTip_AndToneTokens_MatchTkCodeArc1To1()
    {
        // 1. Fritsch–Carlson monotone cubic: preserves exact endpoints, zero overshoot on flat plateau
        double[] raw = [10, 40, 40, 15, 60];
        var norm = SparklineMath.Normalize(raw);
        Assert.False(norm.IsEmpty);
        Assert.Equal(10.0, norm.Min, 9);
        Assert.Equal(60.0, norm.Max, 9);
        Assert.Equal(0, norm.MinIndex);
        Assert.Equal(4, norm.MaxIndex);

        var (smoothXs, smoothYs) = SparklineMath.SampleLine(norm.UnitValues, ChartCurve.Smooth);
        Assert.True(smoothXs.Length > raw.Length);
        Assert.Equal(0.0, smoothXs[0], 9);
        Assert.Equal(1.0, smoothXs[^1], 9);
        Assert.Equal(0.0, smoothYs[0], 6);
        Assert.Equal(1.0, smoothYs[^1], 6);
        // Flat plateau [0.25 .. 0.50] at normalized 0.6 stays strictly flat (zero cubic ringing)
        Assert.Equal(0.6, SparklineMath.ValueAt(smoothXs, smoothYs, 0.25), 6);
        Assert.Equal(0.6, SparklineMath.ValueAt(smoothXs, smoothYs, 0.375), 6);
        Assert.Equal(0.6, SparklineMath.ValueAt(smoothXs, smoothYs, 0.50), 6);
        Assert.All(smoothYs, v => Assert.InRange(v, 0.0, 1.0));

        // 2. Linear & Step curves
        var (linXs, linYs) = SparklineMath.SampleLine(norm.UnitValues, ChartCurve.Linear);
        Assert.Equal(raw.Length, linXs.Length);
        Assert.Equal(0.3, SparklineMath.ValueAt(linXs, linYs, 0.125), 6);

        var (stepXs, stepYs) = SparklineMath.SampleLine(norm.UnitValues, ChartCurve.Step);
        Assert.Equal(0.0, SparklineMath.ValueAt(stepXs, stepYs, 0.125), 6);
        Assert.Equal(0.6, SparklineMath.ValueAt(stepXs, stepYs, 0.25), 6);
        Assert.Equal(1.0, SparklineMath.ValueAt(stepXs, stepYs, 1.0), 6);

        // 3. Single value draws a centered flat line [0.5, 0.5] (1:1 TKCode.Arc)
        var single = SparklineMath.Normalize([42.0]);
        Assert.Equal(2, single.UnitValues.Length);
        Assert.Equal(0.5, single.UnitValues[0], 9);
        Assert.Equal(0.5, single.UnitValues[1], 9);

        // 4. NaN/Inf filtering & ReferenceValue domain expansion
        var filtered = SparklineMath.Normalize([10.0, double.NaN, 20.0, double.PositiveInfinity, 30.0], referenceValue: 40.0);
        Assert.Equal(3, filtered.CleanValues.Length);
        Assert.Equal(10.0, filtered.Min, 9);
        Assert.Equal(40.0, filtered.Max, 9);
        Assert.NotNull(filtered.ReferenceUnitY);
        Assert.Equal(1.0, filtered.ReferenceUnitY!.Value, 9);

        // 5. Arc-length pen-tip parameterization
        Point[] pts = [new(0f, 10f), new(60f, 10f), new(60f, 50f)];
        double[] lengths = new double[3];
        SparklineMath.ComputeCumulativeLengths(pts, lengths);
        Assert.Equal(100.0, lengths[2], 6);
        var halfTip = SparklineMath.TipAt(pts, lengths, 0.5);
        Assert.Equal(50f, halfTip.X, 3);
        Assert.Equal(10f, halfTip.Y, 3);
        var threeQuarterTip = SparklineMath.TipAt(pts, lengths, 0.8);
        Assert.Equal(60f, threeQuarterTip.X, 3);
        Assert.Equal(30f, threeQuarterTip.Y, 3);

        // 6. Tone color resolution matches OKLCH design tokens
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        Assert.Equal(tokens.Accent, SparklineMath.ResolveToneColor(tokens, ChartTone.Accent));
        Assert.Equal(tokens.AccentStrong, SparklineMath.ResolveToneTextColor(tokens, ChartTone.Accent));
        Assert.Equal(tokens.Success, SparklineMath.ResolveToneColor(tokens, ChartTone.Success));
        Assert.Equal(tokens.Warning, SparklineMath.ResolveToneColor(tokens, ChartTone.Warning));
        Assert.Equal(tokens.Danger, SparklineMath.ResolveToneColor(tokens, ChartTone.Danger));
    }

    [Fact]
    public void MountReveal_PointerScrub_AndKeyboardScrub_HaveZeroDomRebuilds_AndZeroCurveRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 420f, height: 180f);
        var (labels, values) = SparklineDemo.BuildSeries(12, 42.0, 12.0, 19, 0.6);

        var indexHistory = new List<int?>();
        var valueHistory = new List<double?>();

        var spark = new Sparkline
        {
            Label = "Revenue",
            Value = $"${values[^1]:0.0}K",
            Change = "+4.1%",
            Tone = ChartTone.Success,
            Curve = ChartCurve.Smooth,
            Values = values,
            PointLabels = labels,
            FormatValue = v => $"${v:0.0}K",
            Width = 280f,
            Height = 52f,
            ShowArea = true,
            ShowEndDot = true,
            ShowBaseline = true,
            ShowMinMax = true,
            ShowTooltip = true,
            AnimateOnMount = true,
            OnActiveIndexChanged = idx => indexHistory.Add(idx),
            OnScrubChanged = (_, val) => valueHistory.Add(val),
        };
        host.Mount(spark);

        var root = host.FindBySlot("arc-sparkline");
        var surface = host.FindBySlot("arc-sparkline-surface");
        Assert.NotNull(root);
        Assert.NotNull(surface);

        // Warm initial paint so cached VectorPaths are built once
        using (var _ = host.RenderBitmap()) { }

        int buildsAfterMount = spark.BuildCount;
        int geoRebuildsAfterMount = spark.GeometryRebuildCount;
        Assert.True(spark.HasCachedPaths);

        // 1. Mount pen-stroke reveal animates 0 -> 1 over 840 ms, then dot lands -> ZERO DOM & ZERO curve rebuilds!
        Assert.True(spark.IsMotionRunning, "Expected mount reveal animation to run under Full motion.");
        Assert.True(spark.RevealProgress < 0.5, $"Expected reveal starting near 0, got {spark.RevealProgress:F3}");

        host.AdvanceClock(240);
        using (var _ = host.RenderBitmap()) { }
        Assert.InRange(spark.RevealProgress, 0.05, 0.95);

        // Settle pen reveal (840ms) + end-dot landing spring
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        using (var _ = host.RenderBitmap()) { }

        Assert.Equal(1.0, spark.RevealProgress, 4);
        Assert.Equal(1.0, spark.DotOpacity, 3);
        Assert.Equal(SparklineMath.DotRestDiameter, spark.DotDiameter, 2);
        Assert.False(spark.IsMotionRunning, "Animation timer must stop completely once settled.");
        Assert.Equal(buildsAfterMount, spark.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, spark.GeometryRebuildCount);

        // 2. Scrub pointer across EVERY single sample (0..11) -> ZERO DOM rebuilds & ZERO curve rebuilds!
        var box = surface.GetBoundingClientRect();
        for (int idx = 0; idx < values.Length; idx++)
        {
            float px = box.X + 1f + (float)((box.Width - 2f) * idx / (values.Length - 1));
            float py = box.Y + box.Height * 0.7f;
            host.MoveTo(new Point(px, py));
            host.AdvanceClock(16);
            host.AdvanceClock(16);
            using var frame = host.RenderBitmap();
            Assert.Equal(idx, spark.ActiveIndex);
            Assert.Equal(values[idx], spark.ActiveValue);
        }

        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(spark.ScrubOpacity > 0.95, $"Expected scrub opacity near 1, got {spark.ScrubOpacity:F3}");
        Assert.True(spark.TrailOpacity > 0.95, $"Expected future trail opacity near 1, got {spark.TrailOpacity:F3}");
        Assert.InRange(spark.DotDiameter, 9.5, 10.5);
        Assert.Equal(buildsAfterMount, spark.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, spark.GeometryRebuildCount);

        // Pointer exit releases scrub cleanly -> crosshair returns home (1.0), dot settles back to 7px, zero idle timers
        host.MoveTo(new Point(box.X + box.Width + 60f, box.Y + box.Height + 60f));
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Null(spark.ActiveIndex);
        Assert.Null(spark.ActiveValue);
        Assert.Equal(0.0, spark.ScrubOpacity, 3);
        Assert.Equal(0.0, spark.TrailOpacity, 3);
        Assert.Equal(1.0, spark.CrosshairFraction, 3);
        Assert.Equal(SparklineMath.DotRestDiameter, spark.DotDiameter, 2);
        Assert.False(spark.IsMotionRunning);
        Assert.Equal(buildsAfterMount, spark.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, spark.GeometryRebuildCount);

        // 3. Keyboard scrubbing (Home, ArrowRight, PageUp, End, ArrowLeft, Escape) -> ZERO DOM & ZERO curve rebuilds!
        host.KeyDown(root, PhysicalKey.Home, "Home");
        Assert.Equal(0, spark.ActiveIndex);
        host.KeyDown(root, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, spark.ActiveIndex);
        host.KeyDown(root, PhysicalKey.PageUp, "PageUp");
        Assert.True(spark.ActiveIndex > 1);
        host.KeyDown(root, PhysicalKey.End, "End");
        Assert.Equal(values.Length - 1, spark.ActiveIndex);
        host.KeyDown(root, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(values.Length - 2, spark.ActiveIndex);
        host.KeyDown(root, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Null(spark.ActiveIndex);
        Assert.False(spark.IsMotionRunning);
        Assert.Equal(buildsAfterMount, spark.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, spark.GeometryRebuildCount);

        Assert.Contains(0, indexHistory);
        Assert.Contains(values.Length - 1, indexHistory);
        Assert.Contains(values[0], valueHistory);
    }

    [Fact]
    public void DataUpdate_SpringMorphsWithZeroPerFrameDomRebuilds_AndIdenticalDataReusesCachedPaths()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 320f, height: 120f);

        Sparkline? captured = null;
        var harness = new MorphHarness(s => captured = s);
        host.Mount(harness);
        Assert.NotNull(captured);

        using (var _ = host.RenderBitmap()) { }
        int geoAfterInit = captured!.GeometryRebuildCount;
        Assert.False(captured.IsMotionRunning);

        // 1. Re-render parent with a freshly allocated array containing IDENTICAL values -> cached VectorPath reused (0 geometry rebuilds)!
        harness.BumpUnrelatedState();
        host.Frame();
        using (var _ = host.RenderBitmap()) { }
        Assert.Equal(geoAfterInit, captured.GeometryRebuildCount);
        Assert.False(captured.IsMorphAnimating);
        Assert.False(captured.IsMotionRunning);

        // 2. Push a new dataset of different length (8 -> 14 points) -> smooth 161-point shared-grid spring morph with ZERO DOM rebuilds per frame!
        harness.SwitchToSecondDataset();
        host.Frame();
        int buildsAfterUpdate = captured.BuildCount;
        Assert.True(captured.IsMorphAnimating, "Expected smooth spring morph under Full motion.");
        Assert.True(captured.IsMotionRunning);

        // Advance mid-flight
        for (int i = 0; i < 6; i++)
        {
            host.AdvanceClock(16);
            using var frame = host.RenderBitmap();
        }
        Assert.Equal(buildsAfterUpdate, captured.BuildCount);

        // Settle completely
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        using (var _ = host.RenderBitmap()) { }
        Assert.False(captured.IsMorphAnimating);
        Assert.False(captured.IsMotionRunning, "Timer must stop once spring morph settles.");
        Assert.Equal(buildsAfterUpdate, captured.BuildCount);
    }

    [Fact]
    public void MotionCompliance_FullReducedOff_AndLightDarkThemes_WorkCleanly()
    {
        var (labels, values) = SparklineDemo.BuildSeries(10, 50.0, 15.0, 42, 1.0);

        // 1. ArcMotionLevel.Off: everything jumps instantaneously, ZERO timers scheduled
        try
        {
            using var host = new ArcTestHost(width: 320f, height: 120f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var spark = new Sparkline
            {
                Label = "Latency",
                Value = "142 ms",
                Change = "−4 ms",
                Values = values,
                PointLabels = labels,
                AnimateOnMount = true,
                Width = 220f,
                Height = 48f,
            };
            host.Mount(spark);
            Assert.Equal(1.0, spark.RevealProgress, 6);
            Assert.Equal(1.0, spark.RevealFade, 6);
            Assert.False(spark.IsMotionRunning, "MotionLevel.Off must never start animation timers.");

            var root = host.FindBySlot("arc-sparkline")!;
            host.KeyDown(root, PhysicalKey.Home, "Home");
            Assert.Equal(0, spark.ActiveIndex);
            Assert.Equal(0.0, spark.CrosshairFraction, 6);
            Assert.Equal(1.0, spark.ScrubOpacity, 6);
            Assert.Equal(SparklineMath.DotScrubDiameter, spark.DotDiameter, 6);
            Assert.False(spark.IsMotionRunning);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 2. ArcMotionLevel.Reduced: geometry jumps (no pen sweep / spatial crosshair slide), subtle opacity fade allowed
        try
        {
            using var host = new ArcTestHost(width: 320f, height: 120f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var spark = new Sparkline
            {
                Values = values,
                AnimateOnMount = true,
                Width = 220f,
                Height = 48f,
            };
            host.Mount(spark);
            Assert.Equal(1.0, spark.RevealProgress, 6);
            Assert.True(spark.RevealFade < 0.5, "Reduced motion should fade opacity rather than sweeping pen stroke.");

            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            Assert.Equal(1.0, spark.RevealFade, 4);
            Assert.False(spark.IsMotionRunning);

            var root = host.FindBySlot("arc-sparkline")!;
            host.KeyDown(root, PhysicalKey.Home, "Home");
            // Crosshair jumps directly to 0.0 under Reduced motion
            Assert.Equal(0.0, spark.CrosshairFraction, 6);
            Assert.Equal(SparklineMath.DotScrubDiameter, spark.DotDiameter, 6);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Light <-> Dark OKLCH theme reactivity + reference line + min/max highlights
        try
        {
            using var host = new ArcTestHost(width: 360f, height: 140f);
            var spark = new Sparkline
            {
                Label = "SLA",
                Value = "99.8%",
                Change = "+0.2%",
                Tone = ChartTone.Warning,
                Values = values,
                PointLabels = labels,
                ReferenceValue = 52.0,
                ReferenceLabel = "Target",
                ShowMinMax = true,
                ShowTooltip = true,
                Width = 260f,
                Height = 56f,
            };
            host.Mount(spark);
            var root = host.FindBySlot("arc-sparkline")!;
            host.KeyDown(root, PhysicalKey.Home, "Home");
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);

            using var lightBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, ArcThemeManager.Tokens.Background) > 600);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.AdvanceClock(16);

            using var darkBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, ArcThemeManager.Tokens.Background) > 600);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void HighDensityGrid_NonInteractiveMode_UnmountCleanup_BackwardCompat_AndGalleryRegistration()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);

        // 1. Dense grid of 24 non-interactive sparklines: zero tab stops, zero idle timers, cached VectorPaths
        using (var host = new ArcTestHost(width: 640f, height: 480f))
        {
            var sparks = new List<Sparkline>(24);
            var children = new NodeList(24);
            for (int i = 0; i < 24; i++)
            {
                var (_, vals) = SparklineDemo.BuildSeries(10, 20 + i * 2, 8, 100 + i, 0.3);
                var sp = new Sparkline
                {
                    Key = "dense-" + i.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Values = vals,
                    Tone = (ChartTone)(i % 4),
                    Width = 96f,
                    Height = 26f,
                    ShowArea = i % 2 == 0,
                    ShowEndDot = i % 3 == 0,
                    IsInteractive = false,
                };
                sparks.Add(sp);
                children.Add(sp);
            }
            host.Mount(new Div { Class = "grid grid-cols-4 gap-2 p-2", Children = children });
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 1000);

            foreach (var sp in sparks)
            {
                Assert.True(sp.HasCachedPaths);
                Assert.False(sp.IsMotionRunning);
            }

            var roots = host.FindAllBySlot("arc-sparkline");
            Assert.Equal(24, roots.Count);
            Assert.All(roots, el => Assert.Null(el.GetAttribute("tabindex")));
        }

        // 2. Clean OnUnmount() stops active reveal timer immediately
        {
            Sparkline unmountSpark;
            using (var host = new ArcTestHost(width: 240f, height: 80f))
            {
                unmountSpark = new Sparkline
                {
                    Values = [10, 24, 19, 38, 45],
                    AnimateOnMount = true,
                    Width = 180f,
                    Height = 44f,
                };
                host.Mount(unmountSpark);
                Assert.True(unmountSpark.IsMotionRunning);
            }
            Assert.False(unmountSpark.IsMotionRunning, "Disposing/unmounting Sparkline must stop its animation timer.");
        }

        // 3. 100% backward compatibility with legacy API (Values, Width, Height, StrokeColor/Color, ShowArea, ShowEndDot, Class, Rest)
        using (var host = new ArcTestHost(width: 300f, height: 100f))
        {
            var rest = new AttributeDictionary { ["data-legacy"] = "ok" };
            var legacy = new Sparkline
            {
                Values = [18, 24, 21, 32, 29, 41, 38, 52],
                Width = 180f,
                Height = 48f,
                Color = Color.FromRgba(34, 197, 94, 255),
                ShowArea = true,
                ShowEndDot = true,
                Class = "custom-spark",
                Rest = rest,
            };
            host.Mount(legacy);
            var root = host.FindBySlot("arc-sparkline");
            Assert.NotNull(root);
            Assert.Equal("ok", root!.GetAttribute("data-legacy"));
            Assert.Equal(Color.FromRgba(34, 197, 94, 255), legacy.StrokeColor);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 100);
        }

        // 4. Gallery registration override for "sparkline"
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "sparkline");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Interactive KPI sparklines", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 16);

        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            host.Mount(new SparklineDemo.KpiSparklineGridDemo());
            for (int i = 0; i < 65; i++) host.AdvanceClock(16);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 1000);
        }
    }

    private sealed partial class MorphHarness(Action<Sparkline> onSpark) : Component
    {
        private readonly State<int> _dataset = new(0);
        private readonly State<int> _nonce = new(0);
        private bool _reported;

        public void BumpUnrelatedState() => _nonce.Value = _nonce.Peek() + 1;

        public void SwitchToSecondDataset() => _dataset.Value = 1;

        protected override Node Build()
        {
            _ = _nonce.Value;
            double[] vals = _dataset.Value == 0
                ? [18, 24, 21, 32, 29, 41, 38, 52]
                : [52, 46, 49, 38, 42, 34, 39, 45, 51, 48, 60, 57, 66, 72];

            var node = new Sparkline
            {
                Key = "morph-target",
                Values = vals,
                Width = 220f,
                Height = 48f,
                ShowArea = true,
                ShowEndDot = true,
                AnimateOnMount = false,
            };
            if (!_reported)
            {
                _reported = true;
                onSpark(node);
            }
            return new Div { Children = [node] };
        }
    }
}
