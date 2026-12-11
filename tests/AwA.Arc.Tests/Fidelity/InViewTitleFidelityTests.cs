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
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="InViewTitle"/> against
/// official <c>TKCode.Arc/TextEffects/InViewTitle</c> and <c>TextEffects/_Shared</c>:
/// exact timing math (<c>WordStep</c>, <c>DelayFor</c>, <c>SettleFor</c>, <c>Threshold</c>),
/// all 5 reveal variants (<c>Blur</c>, <c>Word</c>, <c>Line</c>, <c>Tracking</c>, <c>Wipe</c>),
/// CJK-aware tokenization &amp; <c>Balance</c> line equalization, replay/conceal/arming,
/// Light/Dark theme contrast, Full/Reduced/Off motion compliance, clean <c>OnUnmount()</c> clock stop,
/// Gallery demo override, and ZERO per-frame DOM rebuilds (<see cref="InViewTitle.BuildCount"/> strictly constant).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class InViewTitleFidelityTests
{
    static InViewTitleFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Defaults_AndTimingFormulas_MatchTkCodeArc1To1()
    {
        var defaults = new InViewTitle();
        Assert.Equal("", defaults.Text);
        Assert.Equal(InViewTitleVariant.Blur, defaults.Variant);
        Assert.Equal(2, defaults.Level);
        Assert.True(defaults.InView);
        Assert.False(defaults.IsReplayEnabled);
        Assert.Equal(60, defaults.StaggerMs);
        Assert.Equal(-0.025, defaults.Tracking, 6);
        Assert.Equal(1.1, defaults.Leading, 6);
        Assert.Equal(8.0, defaults.BlurRadius, 6);
        Assert.Equal(4.0, defaults.SoftBlurRadius, 6);
        Assert.False(defaults.Balance);
        Assert.Equal(0.45, InViewTitle.Threshold, 9);

        // Exact official TKCode.Arc InViewTitleTests.In_View_Title_Timing_Follows_Arc assertions
        Assert.Equal(0.06, InViewTitle.WordStep(4), 9);
        Assert.Equal(0.04, InViewTitle.WordStep(10), 9);
        Assert.Equal(0.16, InViewTitle.DelayFor(InViewTitleVariant.Line, 2, 3), 9);
        Assert.Equal(0.096, InViewTitle.DelayFor(InViewTitleVariant.Tracking, 3, 5), 9);
        Assert.Equal(0.0, InViewTitle.DelayFor(InViewTitleVariant.Wipe, 0, 1), 9);
        Assert.Equal(0.86, InViewTitle.SettleFor(InViewTitleVariant.Line), 9);
        Assert.Equal(0.80, InViewTitle.SettleFor(InViewTitleVariant.Blur), 9);
        Assert.Equal(0.80, InViewTitle.SettleFor(InViewTitleVariant.Word), 9);
        Assert.Equal(0.90, InViewTitle.SettleFor(InViewTitleVariant.Tracking), 9);
        Assert.Equal(0.90, InViewTitle.SettleFor(InViewTitleVariant.Wipe), 9);

        // CJK tokenization & punctuation binding
        var tokens = InViewTitleEngine.Tokenize("物理动效，很好！");
        Assert.Single(tokens);
        // Punctuation stays glued to preceding CJK char
        Assert.Contains(tokens[0], t => t.Text == "效，");
        Assert.Contains(tokens[0], t => t.Text == "好！");
    }

    [Fact]
    public void ZeroPerFrameDomRebuilds_AcrossAllFiveVariants_AndClockStopsOnSettle()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);

        foreach (var variant in new[]
        {
            InViewTitleVariant.Blur,
            InViewTitleVariant.Word,
            InViewTitleVariant.Line,
            InViewTitleVariant.Tracking,
            InViewTitleVariant.Wipe,
        })
        {
            using var host = new ArcTestHost(width: 560f, height: 240f, resetTheme: false);
            var title = new InViewTitle
            {
                Text = "Crafted for physical motion",
                Variant = variant,
                Lines = variant == InViewTitleVariant.Line ? ["Crafted for", "physical motion"] : null,
                Level = 1,
            };

            host.Mount(new Div
            {
                Class = "w-full p-6 bg-background",
                Children = [title],
            });

            Assert.True(title.IsRevealed, $"Variant {variant} should start revealing on mount.");
            Assert.True(title.IsAnimating, $"Variant {variant} should be animating on Full motion.");

            int buildsBefore = title.BuildCount;
            int measuresBefore = title.MeasureCount;
            int paintsBefore = title.PaintCount;

            // Advance 10 frames mid-animation: ZERO DOM rebuilds & ZERO layout re-measures!
            for (int f = 0; f < 10; f++)
            {
                host.AdvanceClock(16);
            }

            Assert.Equal(buildsBefore, title.BuildCount);
            Assert.Equal(measuresBefore, title.MeasureCount);
            Assert.True(title.PaintCount > paintsBefore, $"Variant {variant} must repaint smoothly on DrawingSurface.");

            // Verify mid-flight bitmap renders visible pixels
            using (var midBmp = host.RenderBitmap(Color.White))
            {
                Assert.True(ArcTestHost.CountNonColorPixels(midBmp, Color.White) > 20,
                    $"Variant {variant} mid-animation frame rendered blank.");
            }

            // Advance past settle duration (1.4s covers all variants including stagger)
            for (int f = 0; f < 85; f++)
            {
                host.AdvanceClock(16);
            }

            Assert.Equal(buildsBefore, title.BuildCount);
            Assert.False(title.IsAnimating, $"Variant {variant} must stop UIClock immediately upon settle.");
            Assert.Equal(title.UnitCount, title.RevealedCount);
            Assert.Equal(1.0, title.CurrentProgress, 6);

            var root = host.FindBySlot("arc-in-view-title")!;
            Assert.Equal(title.UnitCount.ToString(), root.GetAttribute("data-revealed-count"));
            Assert.Equal("true", root.GetAttribute("data-revealed"));
            Assert.Equal("Crafted for physical motion", root.TextContent);

            // Advancing clock further after settle triggers ZERO extra paints
            int paintsAfterSettle = title.PaintCount;
            for (int f = 0; f < 20; f++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(paintsAfterSettle, title.PaintCount);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Arming_Replay_ConcealFade_AndProgrammaticControl_WorkWithoutRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 560f, height: 220f);

        var inViewState = new State<bool>(false);
        var replayKeyState = new State<int>(0);
        InViewTitle? titleRef = null;

        host.Mount(new TestShell(() =>
        {
            var t = new InViewTitle
            {
                Text = "Armed title enters cleanly",
                Variant = InViewTitleVariant.Word,
                Level = 2,
                InView = inViewState.Value,
                IsReplayEnabled = true,
                ReplayKey = replayKeyState.Value,
            };
            titleRef ??= t;
            return new Div { Class = "w-full p-6 bg-background", Children = [t] };
        }));

        // Starts armed (hidden, not animating)
        Assert.False(titleRef!.IsRevealed);
        Assert.False(titleRef.IsAnimating);
        Assert.Equal(0, titleRef.RevealedCount);
        Assert.Equal("0", host.FindBySlot("arc-in-view-title")!.GetAttribute("data-revealed-count"));

        using (var hiddenBmp = host.RenderBitmap(Color.White))
        {
            Assert.Equal(0, ArcTestHost.CountNonColorPixels(hiddenBmp, Color.White));
        }

        // Scroll into view -> reveals smoothly with ZERO per-frame rebuilds
        inViewState.Value = true;
        host.Frame();
        Assert.True(titleRef.IsRevealed);
        Assert.True(titleRef.IsAnimating);

        int buildsAfterEnter = titleRef.BuildCount;
        for (int f = 0; f < 75; f++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterEnter, titleRef.BuildCount);
        Assert.False(titleRef.IsAnimating);
        Assert.Equal(4, titleRef.RevealedCount);

        using (var revealedBmp = host.RenderBitmap(Color.White))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(revealedBmp, Color.White) > 40);
        }

        // Leave view with IsReplayEnabled = true -> 180ms conceal fade then hidden
        inViewState.Value = false;
        host.Frame();
        Assert.True(titleRef.IsAnimating);
        int buildsDuringHide = titleRef.BuildCount;
        for (int f = 0; f < 16; f++) host.AdvanceClock(16);
        Assert.Equal(buildsDuringHide, titleRef.BuildCount);
        Assert.False(titleRef.IsRevealed);
        Assert.False(titleRef.IsAnimating);
        Assert.Equal("0", host.FindBySlot("arc-in-view-title")!.GetAttribute("data-revealed-count"));

        // Programmatic Replay() reveals again with ZERO DOM rebuilds!
        int buildsBeforeProgrammatic = titleRef.BuildCount;
        titleRef.Replay();
        Assert.True(titleRef.IsRevealed);
        Assert.True(titleRef.IsAnimating);
        for (int f = 0; f < 75; f++) host.AdvanceClock(16);
        Assert.Equal(buildsBeforeProgrammatic, titleRef.BuildCount);
        Assert.False(titleRef.IsAnimating);
        Assert.Equal(4, titleRef.RevealedCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionCompliance_LightDarkThemes_BalancedWrap_UnmountStop_AndGalleryDemo()
    {
        try
        {
            // 1. Reduced and Off motion show final state instantly with zero clock scheduling
            foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
                using var host = new ArcTestHost(width: 480f, height: 180f, resetTheme: false);

                var title = new InViewTitle
                {
                    Text = "Instant settled headline",
                    Variant = InViewTitleVariant.Tracking,
                    Level = 1,
                };
                host.Mount(new Div { Class = "p-4 bg-background", Children = [title] });

                Assert.True(title.IsRevealed);
                Assert.False(title.IsAnimating, $"InViewTitle must settle instantly under {level}.");
                Assert.Equal(3, title.RevealedCount);
                Assert.Equal(1.0, title.CurrentProgress, 6);

                var root = host.FindBySlot("arc-in-view-title")!;
                Assert.Equal("1", root.GetAttribute("aria-level"));
                Assert.Equal("Instant settled headline", root.TextContent);
            }

            // 2. Runtime motion switch Full -> Reduced mid-flight settles immediately
            ArcThemeManager.Apply(ArcThemeState.Default);
            using (var host = new ArcTestHost(width: 480f, height: 180f, resetTheme: false))
            {
                var title = new InViewTitle { Text = "Runtime motion switch", Variant = InViewTitleVariant.Blur };
                host.Mount(new Div { Class = "p-4 bg-background", Children = [title] });
                Assert.True(title.IsAnimating);
                host.AdvanceClock(32);

                ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
                host.Frame();
                Assert.False(title.IsAnimating);
                Assert.Equal(3, title.RevealedCount);
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Multi-line balanced wrapping + Light & Dark theme rendering
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 320f, height: 240f, resetTheme: false))
        {
            var title = new InViewTitle
            {
                Text = "Balanced multi-line kinetic display typography wraps cleanly across narrow widths",
                Variant = InViewTitleVariant.Blur,
                Level = 2,
                Balance = true,
            };
            host.Mount(new Div { Class = "w-full p-4 bg-background", Children = [title] });
            for (int f = 0; f < 85; f++) host.AdvanceClock(16);

            Assert.True(title.LineCount >= 2, $"Expected wrapped multi-line layout, got {title.LineCount} line(s).");

            using var lightBmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, Color.White) > 80);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            try
            {
                host.Frame();
                using var darkBmp = host.RenderBitmap(Color.Black);
                Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, Color.Black) > 80);
                Assert.Empty(host.Diagnostics);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Clean OnUnmount() stops animation clock immediately while mid-reveal
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            var mounted = new State<bool>(true);
            InViewTitle? titleRef = null;

            host.Mount(new TestShell(() =>
            {
                if (!mounted.Value) return new Div();
                var t = new InViewTitle { Text = "Unmount mid animation cleanly", Variant = InViewTitleVariant.Blur };
                titleRef ??= t;
                return t;
            }));

            Assert.True(titleRef!.IsAnimating);
            host.AdvanceClock(32);

            mounted.Value = false;
            host.Frame();

            int paintsAtUnmount = titleRef.PaintCount;
            for (int f = 0; f < 30; f++) host.AdvanceClock(16);
            Assert.Equal(paintsAtUnmount, titleRef.PaintCount);
        }

        // 5. Gallery demo override registered and renders cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        var entry = GalleryCatalog.FindBySlug("in-view-title");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        using (var galleryHost = new ArcTestHost(width: 760f, height: 420f))
        {
            galleryHost.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(galleryHost.FindBySlot("arc-in-view-title"));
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
