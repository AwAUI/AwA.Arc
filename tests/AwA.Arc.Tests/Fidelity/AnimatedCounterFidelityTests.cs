using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="AnimatedCounter"/> against
/// official <c>TKCode.Arc/Charts/AnimatedCounter</c> and <c>TKCode.Arc.Core/Primitives/RollingDigits</c>:
/// default tokens, affixes, label blur-swap, decimals/format/grouping/compact/culture/custom formatter,
/// directional place-value-keyed odometer wheels, shortest-turn wrapping, column presence morphing (999 ↔ 1,000),
/// analytical spring &amp; timed tween accuracy, <see cref="RollingDigitsFalloff"/> math &amp; rendering,
/// staggered zero-to-value reveal (<c>IsArmed</c>/<c>AnimateOnView</c>/<c>PlayReveal</c>), continuous spring
/// numeric counting mode (<c>UseRollingDigits = false</c>), Full/Reduced/Off motion compliance, Light/Dark
/// theme rendering, Gallery demo registration, clean <c>OnUnmount()</c> clock stop, and ZERO per-frame DOM
/// rebuilds (<see cref="AnimatedCounter.BuildCount"/> constant across all animation frames).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class AnimatedCounterFidelityTests
{
    static AnimatedCounterFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Defaults_Formatting_Affixes_Label_Culture_AndCustomFormatter_MatchTkCodeArc1To1()
    {
        // 1. Defaults match official TKCode.Arc + AwA.Arc backward compatibility 1:1
        var defaults = new AnimatedCounter();
        Assert.Equal(0.0, defaults.Value, 6);
        Assert.Null(defaults.Label);
        Assert.Null(defaults.Prefix);
        Assert.Null(defaults.Suffix);
        Assert.Null(defaults.Decimals);
        Assert.Equal("N0", defaults.Format);
        Assert.Equal("en-US", defaults.CultureName);
        Assert.True(defaults.UseGrouping);
        Assert.True(defaults.UseRollingDigits);
        Assert.Equal(ArcSpring.Smooth, defaults.Spring);
        Assert.Equal(RollingDigitsFalloff.Linear, defaults.Falloff);
        Assert.Equal(1.0, defaults.GlyphPitch, 6);
        Assert.False(defaults.IsShortestTurn);
        Assert.False(defaults.IsInstant);
        Assert.False(defaults.AnimateOnView);
        Assert.False(defaults.IsArmed);

        // 2. Official TKCode.Arc AnimatedCounterTests.Shows_Formatted_Value_With_Affixes parity
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var valState = new State<double>(1234.5);
            var decState = new State<int?>(1);
            var labelState = new State<string?>("Revenue");
            AnimatedCounter? counterRef = null;

            host.Mount(new TestShell(() =>
            {
                var c = new AnimatedCounter
                {
                    Value = valState.Value,
                    Decimals = decState.Value,
                    Prefix = "$",
                    Label = labelState.Value,
                    Class = "text-3xl font-bold",
                };
                counterRef ??= c;
                return c;
            }));

            Assert.Equal("$1,234.5", counterRef!.DisplayText);
            Assert.Equal("Revenue: $1,234.5", counterRef.AccessibleName);
            var root = host.FindBySlot("arc-animated-counter")!;
            Assert.Equal("Revenue: $1,234.5", root.GetAttribute("aria-label"));
            Assert.Contains("Revenue", host.Root.RootElement.TextContent, StringComparison.Ordinal);
            Assert.Contains("$1,234.5", host.Root.RootElement.TextContent, StringComparison.Ordinal);
            Assert.NotNull(host.FindAll(e => e.GetAttribute("data-part") == "label").FirstOrDefault());

            // Update value + decimals + label (matches TKCode.Arc test + blur-swap label change)
            valState.Value = 999;
            decState.Value = 0;
            labelState.Value = "Net revenue";
            host.Frame();

            Assert.Equal("$999", counterRef.DisplayText);
            Assert.Equal("Net revenue: $999", counterRef.AccessibleName);
            Assert.Contains("$999", host.Root.RootElement.TextContent, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Negative Decimals, UseGrouping=false, Compact, CultureName, Signed values, Custom ValueFormatter
        using (var host = new ArcTestHost(width: 640f, height: 240f))
        {
            var negDec = new AnimatedCounter { Value = 42.9, Decimals = -3 };
            var noGroup = new AnimatedCounter { Value = 12345, UseGrouping = false };
            var compact = new AnimatedCounter { Value = 148_200, Compact = true };
            var customFormat = new AnimatedCounter { Value = 99.94, Format = "0.00", Suffix = "%" };
            var deLocale = new AnimatedCounter { Value = 1234.5, Decimals = 1, Prefix = "€", CultureName = "de-DE" };
            var signed = new AnimatedCounter { Value = -428, Prefix = "$", Suffix = " USD" };
            var customFn = new AnimatedCounter { Value = 7.5, ValueFormatter = v => $"#{v:0.0}x" };

            host.Mount(new Div
            {
                Class = "flex flex-wrap gap-4 p-4",
                Children = [negDec, noGroup, compact, customFormat, deLocale, signed, customFn],
            });

            Assert.Equal("43", negDec.DisplayText);
            Assert.Equal("12345", noGroup.DisplayText);
            Assert.Equal("148.2K", compact.DisplayText);
            Assert.Equal("99.94%", customFormat.DisplayText);
            Assert.Equal("€1.234,5", deLocale.DisplayText);
            Assert.Equal("$-428 USD", signed.DisplayText);
            Assert.Equal("#7.5x", customFn.DisplayText);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DirectionalRolling_ShortestTurn_AndZeroPerFrameDomRebuildsOrRelayouts()
    {
        using var host = new ArcTestHost(width: 480f, height: 180f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var valState = new State<double>(9);
        AnimatedCounter? followRef = null;
        AnimatedCounter? shortestRef = null;

        host.Mount(new TestShell(() =>
        {
            var follow = new AnimatedCounter { Value = valState.Value, UseGrouping = false, IsShortestTurn = false };
            var shortest = new AnimatedCounter { Value = valState.Value, UseGrouping = false, IsShortestTurn = true };
            followRef ??= follow;
            shortestRef ??= shortest;
            return new Div { Class = "flex gap-6 p-4", Children = [follow, shortest] };
        }));

        // 9 → 2: following the value turns 7 steps backward (Target = 2); shortest turns +3 forward (Target = 12)
        valState.Value = 2;
        host.Frame();

        Assert.Equal(-1, followRef!.Direction);
        Assert.Equal(2.0, followRef.WheelTargets[^1], 6);
        Assert.Equal(12.0, shortestRef!.WheelTargets[^1], 6);
        Assert.True(followRef.IsAnimating);
        Assert.True(shortestRef.IsAnimating);

        int followBuildsBefore = followRef.BuildCount;
        int shortestBuildsBefore = shortestRef.BuildCount;
        int followMeasuresBefore = followRef.MeasureCount;
        int followPaintsBefore = followRef.PaintCount;

        // Advance mid-flight: wheels move smoothly in opposite directions, ZERO DOM rebuilds & ZERO layout re-measures!
        for (int f = 0; f < 6; f++) host.AdvanceClock(16);
        double followMid = followRef.WheelPositions[^1];
        double shortestMid = shortestRef.WheelPositions[^1];
        Assert.True(followMid < 8.5 && followMid > 2.1, $"Expected follow mid-roll between 2 and 9, got {followMid:F3}");
        Assert.True(shortestMid > 9.3 && shortestMid < 11.9, $"Expected shortest mid-roll between 9 and 12, got {shortestMid:F3}");
        Assert.Equal(followBuildsBefore, followRef.BuildCount);
        Assert.Equal(shortestBuildsBefore, shortestRef.BuildCount);
        Assert.Equal(followMeasuresBefore, followRef.MeasureCount);
        Assert.True(followRef.PaintCount > followPaintsBefore);

        // Settle completely: clock stops immediately, ZERO DOM rebuilds
        for (int f = 0; f < 90; f++) host.AdvanceClock(16);
        Assert.False(followRef.IsAnimating, "Follow counter clock must stop after settling.");
        Assert.False(shortestRef.IsAnimating, "Shortest counter clock must stop after settling.");
        Assert.Equal(2.0, followRef.WheelPositions[^1], 4);
        Assert.Equal(12.0, shortestRef.WheelPositions[^1], 4);
        Assert.Equal(followBuildsBefore, followRef.BuildCount);
        Assert.Equal(shortestBuildsBefore, shortestRef.BuildCount);

        // 2 → 9: following turns +7 forward (Target = 9); shortest turns -3 back (Target = 9 from 12)
        valState.Value = 9;
        host.Frame();
        Assert.Equal(1, followRef.Direction);
        Assert.Equal(9.0, followRef.WheelTargets[^1], 6);
        Assert.Equal(9.0, shortestRef.WheelTargets[^1], 6);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ColumnPresenceMorphing_999To1000AndBack_PreservesPlaceValuesWithZeroBuildCalls()
    {
        using var host = new ArcTestHost(width: 480f, height: 180f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var counter = new AnimatedCounter { Value = 999, Prefix = "$", Class = "text-3xl font-bold" };
        host.Mount(new Div { Class = "p-6", Children = [counter] });

        int buildsAfterMount = counter.BuildCount;
        Assert.Equal("$999", counter.DisplayText);
        Assert.Equal(3, counter.ActiveColumnCount);

        // Programmatic SetValue(1000): ZERO Build() calls!
        // Place-value keys keep ones/tens/hundreds rolling 9 -> 10 while thousands '1' & ',' grow in on Morph spring!
        counter.SetValue(1000);
        Assert.Equal(buildsAfterMount, counter.BuildCount);
        Assert.Equal("$1,000", counter.DisplayText);
        Assert.Equal(5, counter.ActiveColumnCount); // '1', ',', '0', '0', '0'
        Assert.Equal([1.0, 10.0, 10.0, 10.0], counter.WheelTargets);
        Assert.True(counter.IsAnimating);

        // New columns ('1' and ',') start at Presence = 0 and morph smoothly toward 1
        var presencesStart = counter.ColumnPresences;
        Assert.True(presencesStart[0] < 0.05, $"Entering thousands digit should start near 0 presence, got {presencesStart[0]:F3}");
        Assert.True(presencesStart[1] < 0.05, $"Entering comma should start near 0 presence, got {presencesStart[1]:F3}");
        Assert.Equal(1.0, presencesStart[2], 3);

        for (int f = 0; f < 8; f++) host.AdvanceClock(16);
        var presencesMid = counter.ColumnPresences;
        Assert.True(presencesMid[0] > 0.15 && presencesMid[0] < 1.25, $"Expected Morph presence growth, got {presencesMid[0]:F3}");
        Assert.Equal(buildsAfterMount, counter.BuildCount);

        for (int f = 0; f < 90; f++) host.AdvanceClock(16);
        Assert.False(counter.IsAnimating);
        Assert.All(counter.ColumnPresences, p => Assert.Equal(1.0, p, 3));
        Assert.Equal(buildsAfterMount, counter.BuildCount);

        // Now shrink 1,000 → 999: thousands & comma enter Leaving state and shrink away cleanly with ZERO Build() calls!
        counter.SetValue(999);
        Assert.Equal(buildsAfterMount, counter.BuildCount);
        Assert.Equal("$999", counter.DisplayText);
        Assert.Equal(3, counter.ActiveColumnCount);
        Assert.Equal(2, counter.LeavingColumnCount);
        Assert.Equal([9.0, 9.0, 9.0], counter.WheelTargets);
        Assert.True(counter.IsAnimating);

        for (int f = 0; f < 90; f++) host.AdvanceClock(16);
        Assert.False(counter.IsAnimating);
        Assert.Equal(0, counter.LeavingColumnCount);
        Assert.Equal(3, counter.ActiveColumnCount);
        Assert.Equal(buildsAfterMount, counter.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AnalyticalSpring_CustomSpringSpec_TimedTween_AndInstantMode_MatchTkCodeArcMath()
    {
        // 1. Custom WheelSpringSpec matches SpringSolver.Evaluate analytically
        using (var host = new ArcTestHost(width: 400f, height: 160f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var customSpec = SpringSpec.FromVisual(0.28, 0.0);
            var counter = new AnimatedCounter
            {
                Value = 1,
                UseGrouping = false,
                Spring = ArcSpring.Quick,
                WheelSpringSpec = customSpec,
            };
            host.Mount(new Div { Class = "p-4", Children = [counter] });

            int builds = counter.BuildCount;
            counter.SetValue(3);

            // Step 6 frames (6 * 16ms = 0.096s) and verify exact analytical agreement with SpringSolver.Evaluate
            for (int f = 0; f < 6; f++) host.AdvanceClock(16);
            var (expectedDx, _) = SpringSolver.Evaluate(customSpec, -2.0, 0.0, 6 * 0.016);
            Assert.Equal(3.0 + expectedDx, counter.WheelPositions[^1], 3);
            Assert.Equal(builds, counter.BuildCount);
        }

        // 2. Timed easing tween (240ms cubic ease-out) lands exactly on target on time
        using (var host = new ArcTestHost(width: 400f, height: 160f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            static double CubicOut(double t) => 1.0 - Math.Pow(1.0 - t, 3.0);
            var counter = new AnimatedCounter
            {
                Value = 1,
                UseGrouping = false,
                WheelTweenDuration = TimeSpan.FromMilliseconds(240),
                WheelTweenEasing = CubicOut,
            };
            host.Mount(new Div { Class = "p-4", Children = [counter] });

            int builds = counter.BuildCount;
            counter.SetValue(3);

            // 8 frames = 128ms -> t = 128/240
            for (int f = 0; f < 8; f++) host.AdvanceClock(16);
            double expected = 1.0 + 2.0 * CubicOut(128.0 / 240.0);
            Assert.Equal(expected, counter.WheelPositions[^1], 3);
            Assert.True(counter.IsAnimating);

            // 8 more frames = 256ms >= 240ms -> landed exactly at 3 and stopped
            for (int f = 0; f < 8; f++) host.AdvanceClock(16);
            Assert.Equal(3.0, counter.WheelPositions[^1], 6);
            Assert.False(counter.IsAnimating);
            Assert.Equal(builds, counter.BuildCount);
        }

        // 3. IsInstant jumps immediately with zero animation frames
        using (var host = new ArcTestHost(width: 400f, height: 160f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var counter = new AnimatedCounter { Value = 1, UseGrouping = false, IsInstant = true };
            host.Mount(new Div { Class = "p-4", Children = [counter] });

            counter.SetValue(4);
            Assert.False(counter.IsAnimating);
            Assert.Equal(4.0, counter.WheelPositions[^1], 6);
            Assert.Equal("4", counter.DisplayText);
        }
    }

    [Fact]
    public void Armed_AnimateOnView_AndPlayReveal_RunStaggeredZeroToValueSpringWithZeroRebuilds()
    {
        // 1. IsArmed = true rests at 0; clearing IsArmed rolls on RevealSpring (0.48s) ignoring slow custom tween
        using (var host = new ArcTestHost(width: 400f, height: 160f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var armedState = new State<bool>(true);
            AnimatedCounter? counterRef = null;

            host.Mount(new TestShell(() =>
            {
                var c = new AnimatedCounter
                {
                    Value = 7,
                    IsArmed = armedState.Value,
                    WheelTweenDuration = TimeSpan.FromSeconds(2),
                };
                counterRef ??= c;
                return c;
            }));

            Assert.Equal(0.0, counterRef!.WheelPositions[^1], 6);
            Assert.False(counterRef.IsAnimating);

            armedState.Value = false;
            host.Frame();
            Assert.True(counterRef.IsAnimating);

            int buildsAfterReveal = counterRef.BuildCount;
            for (int f = 0; f < 6; f++) host.AdvanceClock(16);
            var (expectedDx, _) = SpringSolver.Evaluate(SpringSpec.FromVisual(0.48, 0.0), -7.0, 0.0, 6 * 0.016);
            Assert.Equal(7.0 + expectedDx, counterRef.WheelPositions[^1], 3);
            Assert.Equal(buildsAfterReveal, counterRef.BuildCount);
        }

        // 2. AnimateOnView staggers multiple digits (later digits lag behind earlier digits) and PlayReveal replays cleanly
        using (var host = new ArcTestHost(width: 480f, height: 160f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var counter = new AnimatedCounter
            {
                Value = 8888,
                AnimateOnView = true,
                Class = "text-3xl font-bold",
            };
            host.Mount(new Div { Class = "p-4", Children = [counter] });

            int builds = counter.BuildCount;
            Assert.True(counter.IsAnimating);

            // After 5 frames (80ms): column 0 (delay 0ms) is moving; column 3 (delay 105ms) is still at 0!
            for (int f = 0; f < 5; f++) host.AdvanceClock(16);
            var pos = counter.WheelPositions;
            Assert.Equal(4, pos.Count);
            Assert.True(pos[0] > 0.5, $"Leading digit should already be rolling at 80ms, got {pos[0]:F3}");
            Assert.Equal(0.0, pos[3], 4);
            Assert.Equal(builds, counter.BuildCount);

            // Settle completely
            for (int f = 0; f < 100; f++) host.AdvanceClock(16);
            Assert.False(counter.IsAnimating);
            Assert.All(counter.WheelPositions, p => Assert.Equal(8.0, p, 3));
            Assert.Equal(builds, counter.BuildCount);

            // Replay via PlayReveal(): resets to 0 and rolls up again with ZERO Build() calls!
            counter.PlayReveal();
            Assert.True(counter.IsAnimating);
            Assert.Equal(0.0, counter.WheelPositions[0], 4);
            Assert.Equal(builds, counter.BuildCount);

            for (int f = 0; f < 100; f++) host.AdvanceClock(16);
            Assert.False(counter.IsAnimating);
            Assert.Equal(builds, counter.BuildCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ContinuousSpringCountingMode_InterpolatesSmoothlyWithZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 180f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var valState = new State<double>(48_250);
        AnimatedCounter? counterRef = null;

        host.Mount(new TestShell(() =>
        {
            var c = new AnimatedCounter
            {
                Value = valState.Value,
                Prefix = "$",
                Format = "N0",
                UseRollingDigits = false,
                Spring = ArcSpring.Smooth,
                Class = "text-4xl font-bold",
            };
            counterRef ??= c;
            return c;
        }));

        // Initial mount has no 0-flash
        Assert.Equal(48_250.0, counterRef!.CurrentNumericValue, 3);
        Assert.Equal("$48,250", counterRef.DisplayText);
        Assert.False(counterRef.IsAnimating);

        // Update value: smoothly counts from 48,250 -> 49,500 with ZERO DOM rebuilds!
        valState.Value = 49_500;
        host.Frame();
        Assert.True(counterRef.IsAnimating);

        int buildsBefore = counterRef.BuildCount;
        int paintsBefore = counterRef.PaintCount;

        for (int f = 0; f < 8; f++) host.AdvanceClock(16);
        double midVal = counterRef.CurrentNumericValue;
        Assert.True(midVal > 48_350.0 && midVal < 49_450.0, $"Expected mid-flight numeric value between 48,250 and 49,500, got {midVal:F1}");
        Assert.Equal(buildsBefore, counterRef.BuildCount);
        Assert.True(counterRef.PaintCount > paintsBefore);

        // Settle completely: exact target reached, clock stopped, ZERO DOM rebuilds
        for (int f = 0; f < 100; f++) host.AdvanceClock(16);
        Assert.False(counterRef.IsAnimating);
        Assert.Equal(49_500.0, counterRef.CurrentNumericValue, 4);
        Assert.Equal("49,500", counterRef.LiveFormattedValue);
        Assert.Equal(buildsBefore, counterRef.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FalloffCurves_MotionCompliance_LightDarkThemes_GalleryDemo_AndCleanUnmount()
    {
        // 1. Exact RollingDigitsFalloff math parity with TKCode.Arc
        Assert.Equal(0, (int)RollingDigitsFalloff.Linear);
        Assert.Equal(1, (int)RollingDigitsFalloff.Eased);
        Assert.Equal(2, (int)RollingDigitsFalloff.None);
        Assert.Equal(1.0, AnimatedCounter.GlyphOpacity(RollingDigitsFalloff.None, 0.0), 12);
        Assert.Equal(1.0, AnimatedCounter.GlyphOpacity(RollingDigitsFalloff.None, 0.6), 12);
        Assert.Equal(0.4, AnimatedCounter.GlyphOpacity(RollingDigitsFalloff.Linear, 0.6), 12);
        Assert.Equal(1.0 - 1.1 * Math.Pow(0.5, 1.5), AnimatedCounter.GlyphOpacity(RollingDigitsFalloff.Eased, 0.5), 12);
        Assert.Equal(1.2, AnimatedCounter.GlyphReach(RollingDigitsFalloff.None, 24.0, 20.0), 12);
        Assert.Equal(1.0, AnimatedCounter.GlyphReach(RollingDigitsFalloff.None, 24.0, 30.0), 12);
        Assert.Equal(1.0, AnimatedCounter.GlyphReach(RollingDigitsFalloff.Linear, 24.0, 20.0), 12);

        // 2. Reduced & Off motion jump immediately for both rolling wheels, tweens, and continuous counting
        try
        {
            foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
                using var host = new ArcTestHost(width: 480f, height: 180f, resetTheme: false);

                var rolling = new AnimatedCounter
                {
                    Value = 1,
                    WheelTweenDuration = TimeSpan.FromMilliseconds(500),
                };
                var counting = new AnimatedCounter
                {
                    Value = 100,
                    UseRollingDigits = false,
                };
                host.Mount(new Div { Class = "flex gap-6 p-4", Children = [rolling, counting] });

                rolling.SetValue(9);
                counting.SetValue(500);

                Assert.False(rolling.IsAnimating, $"Rolling counter must jump under {level}.");
                Assert.False(counting.IsAnimating, $"Counting counter must jump under {level}.");
                Assert.Equal(9.0, rolling.WheelPositions[^1], 6);
                Assert.Equal(500.0, counting.CurrentNumericValue, 6);
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. All 3 Falloff modes + Light and Dark themes render crisp non-empty pixels
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var lightHost = new ArcTestHost(width: 640f, height: 220f, resetTheme: false))
        {
            var cLinear = new AnimatedCounter { Value = 48_250, Prefix = "$", Falloff = RollingDigitsFalloff.Linear, Class = "text-3xl font-bold" };
            var cEased = new AnimatedCounter { Value = 99.94, Format = "0.00", Suffix = "%", Falloff = RollingDigitsFalloff.Eased, Class = "text-3xl font-bold" };
            var cNone = new AnimatedCounter { Value = 1_234, Falloff = RollingDigitsFalloff.None, GlyphPitch = 1.15, Class = "text-3xl font-bold" };

            lightHost.Mount(new Div
            {
                Class = "flex items-center gap-6 p-6 bg-background",
                Children = [cLinear, cEased, cNone],
            });

            cLinear.SetValue(51_890);
            cNone.SetValue(5_678);
            lightHost.AdvanceClock(48);

            using var lightBmp = lightHost.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, Color.White) > 50);

            // Switch to Dark theme and render against dark background
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            try
            {
                lightHost.Frame();
                using var darkBmp = lightHost.RenderBitmap(Color.Black);
                Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, Color.Black) > 50);
                Assert.Empty(lightHost.Diagnostics);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Clean OnUnmount() stops animation clock immediately while mid-roll
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 400f, height: 160f))
        {
            var mounted = new State<bool>(true);
            AnimatedCounter? counterRef = null;

            host.Mount(new TestShell(() =>
            {
                if (!mounted.Value)
                {
                    return new Div();
                }
                var c = new AnimatedCounter { Value = 100, Class = "text-3xl font-bold" };
                counterRef ??= c;
                return c;
            }));

            counterRef!.SetValue(9999);
            Assert.True(counterRef.IsAnimating);
            host.AdvanceClock(32);

            // Unmount mid-animation
            mounted.Value = false;
            host.Frame();

            int paintsAtUnmount = counterRef.PaintCount;
            for (int f = 0; f < 30; f++) host.AdvanceClock(16);
            Assert.Equal(paintsAtUnmount, counterRef.PaintCount);
        }

        // 5. Gallery demo registration & clean mount
        ArcThemeManager.Apply(ArcThemeState.Default);
        var entry = GalleryCatalog.FindBySlug("animated-counter");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        using (var galleryHost = new ArcTestHost(width: 760f, height: 420f))
        {
            galleryHost.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(galleryHost.FindBySlot("arc-animated-counter"));
            Assert.Empty(galleryHost.Diagnostics);
        }
    }

    private sealed partial class TestShell : Component
    {
        private readonly Func<Node> _render;

        public TestShell(Func<Node> render) => _render = render;

        protected override Node Build() => _render();
    }
}
