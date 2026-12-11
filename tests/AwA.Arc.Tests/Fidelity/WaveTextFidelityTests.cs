using System;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="WaveText"/> against official
/// <c>TKCode.Arc/TextEffects/WaveText</c>: Unicode grapheme segmentation (combining marks &amp; emoji),
/// exact <c>Hash</c>/<c>ComputeLift</c>/<c>ComputeBounceScale</c> math, Wave/Bounce/Scatter physics
/// variants, outward ripple propagation &amp; symmetric tilt, gravity flight stretch &amp; landing squash,
/// 2D deterministic scatter &amp; spring return, pointer hover entry ripple vs localized swell &amp; clean
/// damping on leave, InView delay gating, Manual trigger isolation, whole-word wrapping &amp;
/// <c>MaxWidthInChars</c>, Full/Reduced/Off motion compliance, Light/Dark rendering, Gallery demo
/// registration, clean <c>OnUnmount()</c> clock stop, and ZERO per-frame DOM rebuilds across 90+ frames.
/// </summary>
[Collection("ArcTheme")]
public sealed partial class WaveTextFidelityTests
{
    static WaveTextFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void GraphemeSegmentation_AndPurePhysicsMath_MatchTkCodeArc1To1()
    {
        // 1. Grapheme segmentation keeps combining marks and emoji intact
        Assert.Equal(["H", "i", " ", "\U0001F680", "e\u0301"], WaveText.SegmentGraphemes("Hi \U0001F680e\u0301"));
        Assert.Empty(WaveText.SegmentGraphemes(string.Empty));

        // 2. Deterministic scatter hash
        double h0 = WaveText.Hash(0);
        Assert.InRange(h0, 0.0, 0.9999999999);
        Assert.Equal(h0, WaveText.Hash(0), 12);
        Assert.NotEqual(WaveText.Hash(1), WaveText.Hash(2));

        // 3. OKLab color-lift curve
        Assert.Equal(0.0, WaveText.ComputeLift(0, 0, 0.4), 9);
        Assert.Equal(0.0, WaveText.ComputeLift(0, -0.001, 0.4), 9);
        Assert.Equal(1.0, WaveText.ComputeLift(0, -0.28, 0.4), 9);
        Assert.Equal(1.0, WaveText.ComputeLift(0, -1.0, 0.4), 9);
        Assert.Equal(1.0, WaveText.ComputeLift(0, -0.05, 0), 9);

        // 4. Bounce flight stretch & landing squash
        var (restX, restY) = WaveText.ComputeBounceScale(0, 0);
        Assert.Equal(1.0, restX, 9);
        Assert.Equal(1.0, restY, 9);

        var (flightX, flightY) = WaveText.ComputeBounceScale(-8.0, 0);
        Assert.True(flightX < 1.0);
        Assert.True(flightY > 1.0);

        var (squashX, squashY) = WaveText.ComputeBounceScale(0, 0.2);
        Assert.True(squashX > 1.0);
        Assert.True(squashY < 1.0);
    }

    [Fact]
    public void Wave_Bounce_AndScatter_Variants_MatchPhysicsAndRunWithZeroDomRebuilds()
    {
        // 1. Wave variant: outward travel from Play(2), symmetric opposite tilts, exact rest settle, ZERO DOM rebuilds
        using (var host = new ArcTestHost(width: 600f, height: 220f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var wave = new WaveText { Text = "ABCDE", Variant = WaveTextVariant.Wave, Trigger = WaveTextTrigger.Manual };
            host.Mount(new Div { Class = "p-6", Children = [wave] });

            Assert.False(wave.IsPlaying);
            int buildsBefore = wave.BuildCount;
            int measuresBefore = wave.MeasureCount;
            int paintsBefore = wave.PaintCount;

            wave.Play(2);
            Assert.True(wave.IsPlaying);
            Assert.Equal(buildsBefore, wave.BuildCount);

            // After ~16ms: origin letter 2 lifted with zero tilt; outer letters (at 64ms) still at rest
            host.AdvanceClock(16);
            Assert.True(wave.LetterState(2).Y < 0);
            Assert.Equal(0.0, wave.LetterState(2).Rotation, 9);
            Assert.Equal(0.0, wave.LetterState(0).Y, 9);
            Assert.Equal(0.0, wave.LetterState(4).Y, 9);

            // Past 64ms: all five letters active, neighbours tilt symmetrically in opposite directions
            for (int f = 0; f < 4; f++) host.AdvanceClock(16);
            Assert.True(wave.LetterState(0).Active);
            Assert.True(wave.LetterState(4).Active);
            Assert.True(wave.LetterState(1).Rotation < 0);
            Assert.True(wave.LetterState(3).Rotation > 0);
            Assert.Equal(wave.LetterState(1).Y, wave.LetterState(3).Y, 5);

            // Advance 90+ frames until settled: ZERO DOM rebuilds, ZERO relayouts, clock stops cleanly
            for (int f = 0; f < 120; f++)
            {
                host.AdvanceClock(16);
                Assert.Equal(buildsBefore, wave.BuildCount);
            }

            Assert.False(wave.IsPlaying, "WaveText clock must stop immediately after settling.");
            Assert.Equal(buildsBefore, wave.BuildCount);
            Assert.Equal(measuresBefore, wave.MeasureCount);
            Assert.True(wave.PaintCount > paintsBefore);

            for (int i = 0; i < wave.LetterCount; i++)
            {
                var st = wave.LetterState(i);
                Assert.False(st.Active);
                Assert.Equal(0.0, st.Y, 9);
                Assert.Equal(0.0, st.Rotation, 9);
            }
            Assert.Empty(host.Diagnostics);
        }

        // 2. Bounce variant: hops with gravity, stretches in flight, squashes on landing, settles cleanly
        using (var host = new ArcTestHost(width: 600f, height: 220f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var bounce = new WaveText { Text = "Hop", Variant = WaveTextVariant.Bounce, Trigger = WaveTextTrigger.Manual };
            host.Mount(new Div { Class = "p-6", Children = [bounce] });

            int buildsBefore = bounce.BuildCount;
            bounce.Play();
            Assert.True(bounce.IsPlaying);

            double minY = 0.0;
            double maxSquash = 0.0;
            bool sawFlightStretch = false;
            bool sawLandingSquash = false;

            for (int f = 0; f < 95; f++)
            {
                host.AdvanceClock(16);
                Assert.Equal(buildsBefore, bounce.BuildCount);
                var st = bounce.LetterState(0);
                Assert.Equal(0.0, st.X, 9);
                Assert.Equal(0.0, st.Rotation, 9);
                if (st.Y < minY) minY = st.Y;
                if (st.Squash > maxSquash) maxSquash = st.Squash;

                var (sx, sy) = WaveText.ComputeBounceScale(st.Vy, st.Squash);
                if (st.Y < -0.1 && st.Vy < -2.0 && sy > 1.0) sawFlightStretch = true;
                if (st.Squash > 0.05 && sx > 1.0 && sy < 1.0) sawLandingSquash = true;
            }

            Assert.True(minY < -0.3, $"Expected bounce apex < -0.3 em, got {minY:F3}");
            Assert.True(maxSquash > 0.05, $"Expected landing squash > 0.05, got {maxSquash:F3}");
            Assert.True(sawFlightStretch);
            Assert.True(sawLandingSquash);

            for (int f = 0; f < 90; f++) host.AdvanceClock(16);
            Assert.False(bounce.IsPlaying);
            Assert.Equal(buildsBefore, bounce.BuildCount);
            for (int i = 0; i < bounce.LetterCount; i++)
            {
                var st = bounce.LetterState(i);
                Assert.False(st.Active);
                Assert.Equal(0.0, st.Y, 9);
                Assert.Equal(0.0, st.Squash, 9);
            }
        }

        // 3. Scatter variant: 2D displacement + rotation, springs home cleanly with ZERO DOM rebuilds
        using (var host = new ArcTestHost(width: 600f, height: 220f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var scatter = new WaveText { Text = "Scatter", Variant = WaveTextVariant.Scatter, Trigger = WaveTextTrigger.Manual };
            host.Mount(new Div { Class = "p-6", Children = [scatter] });

            int buildsBefore = scatter.BuildCount;
            scatter.Play();
            for (int f = 0; f < 16; f++) host.AdvanceClock(16);

            bool anyX = false, anyY = false, anyRot = false;
            for (int i = 0; i < scatter.LetterCount; i++)
            {
                var st = scatter.LetterState(i);
                if (Math.Abs(st.X) > 0.01) anyX = true;
                if (st.Y < -0.05) anyY = true;
                if (Math.Abs(st.Rotation) > 1.0) anyRot = true;
            }
            Assert.True(anyX);
            Assert.True(anyY);
            Assert.True(anyRot);

            for (int f = 0; f < 150; f++) host.AdvanceClock(16);
            Assert.False(scatter.IsPlaying);
            Assert.Equal(buildsBefore, scatter.BuildCount);
            for (int i = 0; i < scatter.LetterCount; i++)
            {
                var st = scatter.LetterState(i);
                Assert.False(st.Active);
                Assert.Equal(0.0, st.X, 9);
                Assert.Equal(0.0, st.Y, 9);
                Assert.Equal(0.0, st.Rotation, 9);
            }
        }
    }

    [Fact]
    public void HoverEntryRipple_LocalizedSwell_InViewDelay_ManualTrigger_AndWrapping()
    {
        // 1. Hover trigger: entry sends full-line ripple, moving across sends localized swell (reach = 2), ZERO DOM rebuilds
        using (var host = new ArcTestHost(width: 640f, height: 240f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var wave = new WaveText { Text = "ABCDEFGH", Trigger = WaveTextTrigger.Hover };
            host.Mount(new Div { Class = "p-6", Children = [wave] });

            Assert.False(wave.IsPlaying);
            int buildsBefore = wave.BuildCount;

            var surfaceEl = host.FindAll(e => e.GetAttribute("data-part") == "wave-canvas").First();
            var surfaceBox = surfaceEl.GetBoundingClientRect();

            // Enter on letter 0 -> full line ripple reaches letter 7
            var b0 = wave.LetterBounds(0);
            host.MoveTo(new Point(surfaceBox.X + b0.Center.X, surfaceBox.Y + b0.Center.Y));
            Assert.Equal(0, wave.HoveredLetterIndex);
            Assert.Equal("0", host.FindBySlot("arc-wave-text")?.GetAttribute("data-hovered-index"));
            Assert.True(wave.IsPlaying);
            Assert.Equal(buildsBefore, wave.BuildCount);

            for (int f = 0; f < 16; f++) host.AdvanceClock(16);
            Assert.True(wave.LetterState(7).Active);
            Assert.Equal(buildsBefore, wave.BuildCount);

            for (int f = 0; f < 120; f++) host.AdvanceClock(16);
            Assert.False(wave.IsPlaying);
            Assert.Equal(buildsBefore, wave.BuildCount);

            // Move directly to letter 1 without leaving -> localized swell (reach = 2): 1 & 3 active, 7 untouched!
            var b1 = wave.LetterBounds(1);
            host.MoveTo(new Point(surfaceBox.X + b1.Center.X, surfaceBox.Y + b1.Center.Y));
            Assert.Equal(1, wave.HoveredLetterIndex);
            Assert.True(wave.IsPlaying);
            Assert.Equal(buildsBefore, wave.BuildCount);

            for (int f = 0; f < 10; f++) host.AdvanceClock(16);
            Assert.True(wave.LetterState(1).Active);
            Assert.True(wave.LetterState(3).Active);
            Assert.False(wave.LetterState(7).Active);
            Assert.Equal(0.0, wave.LetterState(7).Y, 9);

            // Leave control -> HoveredLetterIndex resets to -1 and damps smoothly back to rest
            host.MoveTo(new Point(600f, 220f));
            Assert.Equal(-1, wave.HoveredLetterIndex);
            Assert.Equal("-1", host.FindBySlot("arc-wave-text")?.GetAttribute("data-hovered-index"));
            for (int f = 0; f < 110; f++) host.AdvanceClock(16);
            Assert.False(wave.IsPlaying);
            Assert.Equal(buildsBefore, wave.BuildCount);
            Assert.Empty(host.Diagnostics);
        }

        // 2. InView trigger respects Delay (150ms) and InView gating
        using (var host = new ArcTestHost(width: 600f, height: 220f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var inViewState = new State<bool>(false);
            WaveText? top = null;
            WaveText? below = null;

            host.Mount(() =>
            {
                var t = new WaveText { Text = "Top", Trigger = WaveTextTrigger.InView, Delay = TimeSpan.FromMilliseconds(150) };
                var b = new WaveText { Text = "Below", Trigger = WaveTextTrigger.InView, InView = inViewState.Value };
                top ??= t;
                below ??= b;
                return new Div
                {
                    Class = "flex flex-col gap-4 p-4",
                    Children = [t, b],
                };
            });

            Assert.True(top!.IsPlaying);
            Assert.False(below!.IsPlaying);

            // Inside 150ms delay: letter 0 still at 0
            for (int f = 0; f < 6; f++) host.AdvanceClock(16); // 96ms
            Assert.Equal(0.0, top.LetterState(0).Y, 9);

            // Past 150ms delay: letter 0 lifts
            for (int f = 0; f < 6; f++) host.AdvanceClock(16); // 192ms
            Assert.True(top.LetterState(0).Y < 0);

            // Bring below into view
            inViewState.Value = true;
            host.Frame();
            Assert.True(below.IsPlaying);
            for (int f = 0; f < 4; f++) host.AdvanceClock(16);
            Assert.True(below.LetterState(0).Y < 0);
        }

        // 3. Manual trigger ignores hover until Play(), and whole-word wrapping respects MaxWidthInChars
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var manual = new WaveText { Text = "Celebrate", Trigger = WaveTextTrigger.Manual };
            var wrapped = new WaveText { Text = "Ride the springy travelling wave", MaxWidthInChars = 12, Trigger = WaveTextTrigger.Manual };
            host.Mount(new Div { Class = "flex flex-col gap-6 p-4", Children = [manual, wrapped] });

            Assert.False(manual.IsPlaying);
            var manualSurface = host.FindAll(e => e.GetAttribute("data-part") == "wave-canvas").First();
            host.MoveTo(manualSurface);
            Assert.False(manual.IsPlaying);

            manual.Play();
            Assert.True(manual.IsPlaying);
            for (int f = 0; f < 4; f++) host.AdvanceClock(16);
            Assert.True(manual.LetterState(0).Y < 0);

            // Whole-word wrapping: "springy" starts at letter index 7 (R-i-d-e t-h-e = 7) and stays on one line
            Assert.True(wrapped.LineCount > 1, $"Expected wrapped lines > 1, got {wrapped.LineCount}");
            float wordY = wrapped.LetterBounds(7).Y;
            for (int i = 8; i < 14; i++)
            {
                Assert.Equal(wordY, wrapped.LetterBounds(i).Y, 3);
            }
        }
    }

    [Fact]
    public void MotionCompliance_Accessibility_PropReset_Themes_Unmount_AndGalleryDemo()
    {
        // 1. Reduced & Off motion disable InView, Hover, and Play(), and dropping mid-wave snaps to rest
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 480f, height: 180f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
            var wave = new WaveText { Text = "Quiet motion", Trigger = WaveTextTrigger.Both };
            host.Mount(new Div { Class = "p-4", Children = [wave] });

            Assert.False(wave.IsPlaying);
            wave.Play();
            Assert.False(wave.IsPlaying);

            var surfaceEl = host.FindAll(e => e.GetAttribute("data-part") == "wave-canvas").First();
            host.MoveTo(surfaceEl);
            Assert.False(wave.IsPlaying);
            Assert.Equal("false", host.FindBySlot("arc-wave-text")?.GetAttribute("data-animated"));
        }

        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var wave = new WaveText { Text = "Wave", Trigger = WaveTextTrigger.Manual };
            host.Mount(new Div { Class = "p-4", Children = [wave] });

            wave.Play();
            for (int f = 0; f < 4; f++) host.AdvanceClock(16);
            Assert.True(wave.IsPlaying);
            Assert.True(wave.LetterState(0).Y < 0);

            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            host.Frame();
            host.AdvanceClock(16);
            Assert.False(wave.IsPlaying);
            Assert.False(wave.LetterState(0).Active);
            Assert.Equal(0.0, wave.LetterState(0).Y, 9);
        }

        // 2. Accessibility levels (H1/H2/H3/Paragraph), multiline TextContent, and Text/Variant reset
        using (var host = new ArcTestHost(width: 600f, height: 220f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var textState = new State<string>("Ride the wave\nnow");
            var levelState = new State<WaveTextLevel>(WaveTextLevel.H2);
            var variantState = new State<WaveTextVariant>(WaveTextVariant.Wave);
            WaveText? waveRef = null;

            host.Mount(() =>
            {
                var w = new WaveText
                {
                    Text = textState.Value,
                    Level = levelState.Value,
                    Variant = variantState.Value,
                    Trigger = WaveTextTrigger.Manual,
                };
                waveRef ??= w;
                return new Div { Class = "p-4", Children = [w] };
            });

            Assert.Equal(14, waveRef!.LetterCount);
            Assert.Equal(2, waveRef.LineCount);
            var root = host.FindBySlot("arc-wave-text")!;
            Assert.Equal("Ride the wave now", root.GetAttribute("aria-label"));
            Assert.Equal("2", root.GetAttribute("aria-level"));
            Assert.Contains("Ride the wave", host.Root.RootElement.TextContent, StringComparison.Ordinal);

            levelState.Value = WaveTextLevel.H1;
            host.Frame();
            Assert.Equal("1", host.FindBySlot("arc-wave-text")?.GetAttribute("aria-level"));

            levelState.Value = WaveTextLevel.Paragraph;
            host.Frame();
            Assert.Null(host.FindBySlot("arc-wave-text")?.GetAttribute("aria-level"));

            // Play then change Variant -> resets wave cleanly
            waveRef.Play();
            for (int f = 0; f < 4; f++) host.AdvanceClock(16);
            Assert.True(waveRef.IsPlaying);

            variantState.Value = WaveTextVariant.Bounce;
            host.Frame();
            Assert.False(waveRef.IsPlaying);
            Assert.Equal(0.0, waveRef.LetterState(0).Y, 9);

            // Change Text with emoji -> resets & recounts graphemes accurately
            textState.Value = "Go \U0001F680";
            host.Frame();
            Assert.Equal(3, waveRef.LetterCount);
            Assert.Equal("G", waveRef.LetterText(0));
            Assert.Equal("o", waveRef.LetterText(1));
            Assert.Equal("\U0001F680", waveRef.LetterText(2));
        }

        // 3. Light & Dark theme rendering + OnUnmount stops clock cleanly
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var host = new ArcTestHost(width: 560f, height: 180f, resetTheme: false);
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
            try
            {
                var mounted = new State<bool>(true);
                WaveText? waveRef = null;
                host.Mount(() => mounted.Value
                    ? new Div
                    {
                        Class = "bg-background p-6",
                        Children = [waveRef ??= new WaveText { Text = "Kinetic typography", Trigger = WaveTextTrigger.Both }],
                    }
                    : new Div());

                for (int f = 0; f < 6; f++) host.AdvanceClock(16);
                Assert.True(waveRef!.IsPlaying);

                Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
                using var bmp = host.RenderBitmap(clear);
                Assert.True(ArcTestHost.CountNonColorPixels(bmp, clear) > 50);

                mounted.Value = false;
                host.Frame();
                int paintsAtUnmount = waveRef.PaintCount;
                for (int f = 0; f < 20; f++) host.AdvanceClock(16);
                Assert.Equal(paintsAtUnmount, waveRef.PaintCount);
                Assert.Empty(host.Diagnostics);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Gallery demo override registered and renders cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        var entry = GalleryCatalog.FindBySlug("wave-text");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        using (var host = new ArcTestHost(width: 800f, height: 480f))
        {
            host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            host.AdvanceClock(64);
            Assert.NotNull(host.FindBySlot("arc-wave-text"));
            Assert.Empty(host.Diagnostics);
        }
    }
}
