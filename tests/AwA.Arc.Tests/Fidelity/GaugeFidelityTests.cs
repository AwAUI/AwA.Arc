using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="Gauge"/> against official
/// <c>TKCode.Arc/Charts/Gauge</c>:
/// defaults &amp; backward compatibility, arbitrary range mapping &amp; clamping, small-ring centering
/// (<see cref="Gauge.ReadoutInk"/> inside <see cref="Gauge.DialCenter"/>), ARIA <c>role="meter"</c>
/// semantics, critically-damped mount reveal sweep with deferred threshold status arrival, live
/// <c>Morph</c>/<c>Smooth</c> spring value transitions, threshold-crossing OKLab color interpolation,
/// configurable sweep angles (180° semi-circle / 220° / 270°), threshold color bands &amp; scale ticks,
/// target benchmark marker &amp; needle indicator, interactive polar hover inspection, Full/Reduced/Off
/// motion compliance, Light/Dark OKLCH theme rendering, clean <c>OnUnmount</c> clock stop, Gallery
/// demo registration, and ZERO per-frame DOM rebuilds (<see cref="Gauge.BuildCount"/> strictly constant
/// across mount sweep, value updates, threshold crossings, and pointer hover).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class GaugeFidelityTests
{
    static GaugeFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static Gauge CreateDiskGauge(double value, bool animateOnMount = false) => new()
    {
        Value = value,
        Label = "Disk",
        Detail = $"{Math.Round(value * 5.0):0} of 500 GB",
        AnimateOnMount = animateOnMount,
        Thresholds =
        {
            new GaugeThreshold(0, GaugeTone.Success, "Healthy"),
            new GaugeThreshold(60, GaugeTone.Warning, "Filling up"),
            new GaugeThreshold(85, GaugeTone.Danger, "Critical"),
        },
    };

    [Fact]
    public void Defaults_RangeClamping_BackwardCompatibility_AndMeterSemantics_MatchTkCodeArc1To1()
    {
        // 1. Official TKCode.Arc defaults
        var defaults = new Gauge();
        Assert.Equal(0.0, defaults.Minimum, 6);
        Assert.Equal(0.0, defaults.Min, 6);
        Assert.Equal(100.0, defaults.Maximum, 6);
        Assert.Equal(100.0, defaults.Max, 6);
        Assert.Equal(GaugeTone.Accent, defaults.Tone);
        Assert.Empty(defaults.Thresholds);
        Assert.Equal(176f, defaults.Size, 3);
        Assert.Equal(176.0, defaults.DialMaxWidth, 6);
        Assert.Equal(270.0, defaults.SweepAngle, 6);
        Assert.Equal(9.0, defaults.RingThickness, 6);
        Assert.Equal(10.0, defaults.CaptionGap, 6);

        // 2. Threshold resolution, meter ARIA attributes, and bounds width (176px)
        using (var host = new ArcTestHost(width: 320f, height: 280f))
        {
            var gauge = CreateDiskGauge(72, animateOnMount: false);
            host.Mount(gauge);

            Assert.Equal(72, gauge.Percent);
            Assert.Equal(0.72, gauge.DrawnSweep, 6);
            Assert.Equal("72", gauge.DigitsText);
            Assert.Equal("Filling up", gauge.StatusText);
            Assert.NotNull(gauge.CurrentThreshold);
            Assert.Equal(GaugeTone.Warning, gauge.CurrentThreshold!.Tone);
            Assert.Equal("72%, Filling up", gauge.ValueText);

            var rootEl = host.FindBySlot("arc-gauge");
            Assert.NotNull(rootEl);
            Assert.Equal("meter", rootEl!.GetAttribute("role"));
            Assert.Equal("Disk", rootEl.GetAttribute("aria-label"));
            Assert.Equal("72%, Filling up", rootEl.GetAttribute("aria-valuetext"));
            Assert.Equal("72", rootEl.GetAttribute("aria-valuenow"));
            Assert.Equal("0", rootEl.GetAttribute("aria-valuemin"));
            Assert.Equal("100", rootEl.GetAttribute("aria-valuemax"));

            var surfaceEl = host.FindBySlot("arc-gauge-surface");
            Assert.NotNull(surfaceEl);
            Assert.Equal(176f, surfaceEl!.GetBoundingClientRect().Width, 1);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Maps arbitrary range & clamps cleanly (exact port of TKCode.Arc Maps_Any_Range_And_Clamps)
        using (var host = new ArcTestHost(width: 320f, height: 280f))
        {
            var gauge = new Gauge { Minimum = 300, Maximum = 850, Value = 575, AnimateOnMount = false };
            host.Mount(gauge);
            Assert.Equal(50, gauge.Percent);
            Assert.Equal(0.5, gauge.DrawnSweep, 6);

            // Live zero-DOM-rebuild clamping
            int buildsBefore = gauge.BuildCount;
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            try
            {
                gauge.SetValue(1000);
                Assert.Equal(100, gauge.Percent);
                Assert.Equal(1.0, gauge.DrawnSweep, 6);

                gauge.SetValue(-5);
                Assert.Equal(0, gauge.Percent);
                Assert.Equal(0.0, gauge.DrawnSweep, 6);
                Assert.Equal(buildsBefore, gauge.BuildCount);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Without thresholds there is no status line (exact port of TKCode.Arc Without_Thresholds_There_Is_No_State_Line)
        using (var host = new ArcTestHost(width: 320f, height: 280f))
        {
            var gauge = new Gauge { Value = 30, Tone = GaugeTone.Danger, AnimateOnMount = false };
            host.Mount(gauge);
            Assert.Null(gauge.CurrentThreshold);
            Assert.Equal(string.Empty, gauge.StatusText);
            Assert.Equal("30%", gauge.ValueText);
            Assert.Equal(ArcThemeManager.Tokens.Danger, gauge.CurrentRingColor);
        }

        // 5. 100% backward compatibility: existing AwA.Arc props (Min, Max, Unit, Label, Size, StrokeWidth, Thickness, FillColor)
        using (var host = new ArcTestHost(width: 320f, height: 280f))
        {
            var customColor = ArcThemeManager.Tokens.Series2;
            var legacy = new Gauge
            {
                Value = 184,
                Min = 0,
                Max = 250,
                Unit = "ms",
                Label = "P99 Latency",
                Size = 148f,
                Thickness = 12f,
                FillColor = customColor,
                AnimateOnMount = false,
            };
            host.Mount(legacy);
            Assert.Equal(12f, legacy.StrokeWidth, 3);
            Assert.Equal(12f, legacy.Thickness, 3);
            Assert.Equal("184", legacy.DigitsText);
            Assert.Equal("184ms", legacy.ValueText);
            Assert.Equal(customColor, legacy.CurrentRingColor);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 200);
        }
    }

    [Fact]
    public void SmallRing_KeepsReadoutCenteredInsideInnerDiameter_MatchesTkCodeArc()
    {
        using var host = new ArcTestHost(width: 240f, height: 200f);
        var gauge = new Gauge { Size = 96f, Value = 99, AnimateOnMount = false };
        host.Mount(gauge);
        using var bmp = host.RenderBitmap(Color.White);

        var ink = gauge.ReadoutInk;
        var center = gauge.DialCenter;
        Assert.True(ink.Width > 0f, "Expected rendered readout ink width > 0.");
        Assert.InRange(MathF.Abs((ink.X + ink.Width * 0.5f) - center.X), 0f, 2.0f);
        Assert.InRange(MathF.Abs((ink.Y + ink.Height * 0.5f) - center.Y), 0f, 2.5f);

        // Ring's inside diameter: 96 * (42 - 9/2) / 100 * 2 = 72px; readout must fit well inside!
        double inner = 96.0 * (42.0 - 9.0 / 2.0) / 100.0 * 2.0;
        Assert.True(ink.Width <= inner * 0.85, $"Expected readout width {ink.Width:F1} <= {inner * 0.85:F1}.");
    }

    [Fact]
    public void MountReveal_LiveThresholdCrossing_OklabColorLerp_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 320f, height: 280f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var gauge = CreateDiskGauge(72, animateOnMount: true);
        host.Mount(gauge);
        using (var _ = host.RenderBitmap(Color.White)) { }

        int buildsAfterMount = gauge.BuildCount;
        int paintsBefore = gauge.PaintCount;

        // 1. Mount reveal starts from 0 with RevealSpring (0.768s critically damped) and deferred status arrival
        Assert.True(gauge.IsAnimating, "Mount reveal should animate under Full motion.");
        Assert.True(gauge.DrawnSweep < 0.05, $"Expected initial DrawnSweep near 0, got {gauge.DrawnSweep:F3}");
        Assert.Equal(string.Empty, gauge.StatusText);

        // Mid-reveal (~160ms): sweep & count rising, ZERO DOM rebuilds!
        for (int f = 0; f < 10; f++) host.AdvanceClock(16);
        using (var _ = host.RenderBitmap(Color.White)) { }
        Assert.True(gauge.DrawnSweep > 0.12 && gauge.DrawnSweep < 0.68, $"Expected mid-reveal sweep, got {gauge.DrawnSweep:F3}");
        Assert.Equal(buildsAfterMount, gauge.BuildCount);
        Assert.True(gauge.PaintCount > paintsBefore);

        // Settle mount reveal (~1.6s): arrives at 72%, status "Filling up" appears, clock stops, ZERO DOM rebuilds!
        for (int f = 0; f < 100; f++) host.AdvanceClock(16);
        Assert.False(gauge.IsAnimating, "Clock must stop immediately once mount reveal settles.");
        Assert.Equal(0.72, gauge.DrawnSweep, 2);
        Assert.Equal("72", gauge.DigitsText);
        Assert.Equal("Filling up", gauge.StatusText);
        Assert.Equal(ArcThemeManager.Tokens.Warning, gauge.CurrentRingColor);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);

        // 2. Live value jump from 72 (Warning) -> 94 (Danger) via SetValue (ZERO DOM rebuilds!)
        // Must cross the 85 threshold mid-flight, trigger OKLab color interpolation & BlurSwap status!
        Color warningColor = ArcThemeManager.Tokens.Warning;
        Color dangerColor = ArcThemeManager.Tokens.Danger;
        gauge.SetValue(94);
        Assert.True(gauge.IsAnimating);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);

        bool sawIntermediateOklabColor = false;
        bool switchedToCriticalMidFlight = false;
        for (int f = 0; f < 80; f++)
        {
            host.AdvanceClock(16);
            var liveColor = gauge.CurrentRingColor;
            if (liveColor != warningColor && liveColor != dangerColor)
            {
                sawIntermediateOklabColor = true;
            }
            if (gauge.StatusText == "Critical" && gauge.IsAnimating)
            {
                switchedToCriticalMidFlight = true;
            }
        }

        Assert.True(sawIntermediateOklabColor, "Threshold crossing must smoothly interpolate ring color in OKLab across intermediate frames.");
        Assert.True(switchedToCriticalMidFlight, "Status label should switch to 'Critical' mid-flight when live count crosses 85.");
        Assert.False(gauge.IsAnimating, "Clock must stop immediately once live update and OKLab color tween settle.");
        Assert.Equal(0.94, gauge.DrawnSweep, 2);
        Assert.Equal("94", gauge.DigitsText);
        Assert.Equal("Critical", gauge.StatusText);
        Assert.Equal(dangerColor, gauge.CurrentRingColor);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);

        // 3. Sweep back down from 94 (Danger) -> 28 (Success) crossing both Warning & Success bands with ZERO DOM rebuilds!
        Color successColor = ArcThemeManager.Tokens.Success;
        gauge.SetValue(28);
        Assert.True(gauge.IsAnimating);
        for (int f = 0; f < 90; f++) host.AdvanceClock(16);
        Assert.False(gauge.IsAnimating);
        Assert.Equal(0.28, gauge.DrawnSweep, 2);
        Assert.Equal("28", gauge.DigitsText);
        Assert.Equal("Healthy", gauge.StatusText);
        Assert.Equal(successColor, gauge.CurrentRingColor);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);
    }

    [Fact]
    public void ConfigurableSweepAngles_ThresholdBands_Ticks_Target_AndNeedle_RenderCleanly()
    {
        using var host = new ArcTestHost(width: 680f, height: 280f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var semi = new Gauge
        {
            Value = 78,
            Label = "Semi-circle",
            Size = 160f,
            SweepAngle = 180.0,
            ShowThresholdBands = true,
            Target = 80.0,
            AnimateOnMount = false,
            Thresholds = GaugeDemo.DiskThresholds,
        };
        var radial220 = new Gauge
        {
            Value = 64,
            Label = "220° Telemetry",
            Size = 160f,
            SweepAngle = 220.0,
            ShowThresholdBands = true,
            ShowTicks = true,
            TickCount = 12,
            ShowNeedle = true,
            Target = 75.0,
            AnimateOnMount = false,
            Thresholds = GaugeDemo.DiskThresholds,
        };
        var arc270 = new Gauge
        {
            Value = 92,
            Label = "270° Arc",
            Size = 160f,
            SweepAngle = 270.0,
            ShowTicks = true,
            ShowNeedle = true,
            Target = 85.0,
            AnimateOnMount = false,
            Thresholds = GaugeDemo.DiskThresholds,
        };

        host.Mount(new Div
        {
            Class = "flex items-end gap-6 p-4 bg-background",
            Children = [semi, radial220, arc270],
        });

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 2500);
        Assert.Empty(host.Diagnostics);

        // Aspect ratio fidelity: 180° semi-circle is shorter than 270° default arc
        var surfaces = host.FindAllBySlot("arc-gauge-surface");
        Assert.Equal(3, surfaces.Count);
        float semiH = surfaces[0].GetBoundingClientRect().Height;
        float arc270H = surfaces[2].GetBoundingClientRect().Height;
        Assert.True(semiH < arc270H, $"Expected 180° semi-circle height ({semiH:F1}) < 270° height ({arc270H:F1}).");
    }

    [Fact]
    public void InteractivePointerHoverInspection_PolarHitTest_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 320f, height: 280f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        GaugeInspectInfo? lastInspect = null;
        var gauge = CreateDiskGauge(72, animateOnMount: false);
        gauge.OnInspectChanged = info => lastInspect = info;
        host.Mount(gauge);

        int buildsAfterMount = gauge.BuildCount;
        var surface = host.FindBySlot("arc-gauge-surface")!;
        var box = surface.GetBoundingClientRect();
        var center = gauge.DialCenter;

        // 1. Center hole misses hit test
        Assert.False(gauge.HitTestLocal(center, out _, out _));
        Assert.Null(gauge.HoveredInfo);

        // 2. Top of the 270° arc (12 o'clock = 50% fraction) hits cleanly -> "Healthy" band at 50
        float radius = (float)(GaugeMath.ViewBoxRadius * (gauge.Size / GaugeMath.ViewBoxWidth));
        var topLocal = GaugeMath.PointOnRing(center.X, center.Y, radius, 0.0);
        Assert.True(gauge.HitTestLocal(topLocal, out double hitFrac, out _));
        Assert.InRange(hitFrac, 0.48, 0.52);

        host.MoveTo(new Point(box.X + topLocal.X, box.Y + topLocal.Y));
        Assert.NotNull(gauge.HoveredInfo);
        Assert.NotNull(lastInspect);
        Assert.InRange(gauge.HoveredInfo!.Value.Percent, 48, 52);
        Assert.Equal("Healthy", gauge.HoveredInfo!.Value.Threshold?.Label);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);

        // Advance hover animation frames -> ZERO DOM rebuilds!
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        using (var _ = host.RenderBitmap(Color.White)) { }
        Assert.Equal(buildsAfterMount, gauge.BuildCount);

        // 3. Move to right-lower quadrant (+95° clockwise from 12 o'clock => ~85%+ => "Critical")
        var criticalLocal = GaugeMath.PointOnRing(center.X, center.Y, radius, 110.0);
        host.MoveTo(new Point(box.X + criticalLocal.X, box.Y + criticalLocal.Y));
        Assert.NotNull(gauge.HoveredInfo);
        Assert.True(gauge.HoveredInfo!.Value.Percent >= 85);
        Assert.Equal("Critical", gauge.HoveredInfo!.Value.Threshold?.Label);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);

        // 4. Move to open bottom gap (6 o'clock = 180°) -> misses arc and clears hover cleanly!
        var gapLocal = GaugeMath.PointOnRing(center.X, center.Y, radius, 180.0);
        host.MoveTo(new Point(box.X + gapLocal.X, box.Y + gapLocal.Y));
        Assert.Null(gauge.HoveredInfo);
        Assert.Null(lastInspect);
        for (int f = 0; f < 20; f++) host.AdvanceClock(16);
        Assert.False(gauge.IsAnimating);
        Assert.Equal(buildsAfterMount, gauge.BuildCount);
    }

    [Fact]
    public void MotionCompliance_LightDarkThemes_UnmountClockCleanup_AndGalleryRegistration()
    {
        // 1. Reduced & Off motion land immediately on mount and on live updates with IsAnimating == false
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
            try
            {
                using var host = new ArcTestHost(width: 320f, height: 280f, resetTheme: false);
                var gauge = CreateDiskGauge(72, animateOnMount: true);
                host.Mount(gauge);

                Assert.False(gauge.IsAnimating, $"Expected immediate settlement under {level} motion.");
                Assert.Equal(0.72, gauge.DrawnSweep, 6);
                Assert.Equal("72", gauge.DigitsText);
                Assert.Equal("Filling up", gauge.StatusText);

                int builds = gauge.BuildCount;
                gauge.SetValue(92);
                Assert.False(gauge.IsAnimating);
                Assert.Equal(0.92, gauge.DrawnSweep, 6);
                Assert.Equal("Critical", gauge.StatusText);
                Assert.Equal(ArcThemeManager.Tokens.Danger, gauge.CurrentRingColor);
                Assert.Equal(builds, gauge.BuildCount);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 2. Switching Full -> Reduced mid-flight settles immediately and stops clock
        ArcThemeManager.Apply(ArcThemeState.Default);
        try
        {
            using var host = new ArcTestHost(width: 320f, height: 280f, resetTheme: false);
            var gauge = CreateDiskGauge(80, animateOnMount: true);
            host.Mount(gauge);
            Assert.True(gauge.IsAnimating);
            host.AdvanceClock(48);

            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            host.Frame();
            Assert.False(gauge.IsAnimating);
            Assert.Equal(0.80, gauge.DrawnSweep, 4);
            Assert.Equal("Filling up", gauge.StatusText);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Light & Dark OKLCH theme rendering produce clean non-empty bitmaps
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var hostLight = new ArcTestHost(width: 320f, height: 280f, resetTheme: false))
        {
            hostLight.Mount(new Div { Class = "p-4 bg-background", Children = [CreateDiskGauge(72, animateOnMount: false)] });
            using var bmp = hostLight.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 400);
        }

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            using var hostDark = new ArcTestHost(width: 320f, height: 280f, resetTheme: false);
            hostDark.Mount(new Div { Class = "p-4 bg-background", Children = [CreateDiskGauge(72, animateOnMount: false)] });
            using var bmp = hostDark.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 400);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 4. Clean OnUnmount stops active animation clock without throwing on subsequent ticks
        using (var host = new ArcTestHost(width: 320f, height: 280f))
        {
            var show = new State<bool>(true);
            Gauge? mounted = null;
            host.Mount(new TestShell(() =>
            {
                if (!show.Value) return new Div();
                mounted = CreateDiskGauge(88, animateOnMount: true);
                return mounted;
            }));

            Assert.True(mounted!.IsAnimating);
            show.Value = false;
            host.Frame();
            for (int f = 0; f < 10; f++) host.AdvanceClock(16);
            Assert.Empty(host.Diagnostics);
        }

        // 5. Gallery demo registration resolves "gauge" to the dedicated GaugeDemo spec
        var entry = GalleryCatalog.FindBySlug("gauge");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);
        Assert.Contains(spec.Examples, s => s.Title.Contains("OKLab", StringComparison.OrdinalIgnoreCase));

        using (var hostDemo = new ArcTestHost(width: 760f, height: 380f))
        {
            hostDemo.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(hostDemo.FindBySlot("arc-gauge"));
            Assert.NotNull(hostDemo.FindBySlot("arc-gauge-surface"));
            Assert.Empty(hostDemo.Diagnostics);
        }
    }

    private sealed partial class TestShell : Component
    {
        private readonly Func<Node> _render;

        public TestShell(Func<Node> render) => _render = render;

        protected override Node Build() => _render();
    }
}
