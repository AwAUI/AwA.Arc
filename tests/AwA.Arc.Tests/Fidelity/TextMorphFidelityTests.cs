using System;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="TextMorph"/> against
/// official <c>TKCode.Arc/TextEffects/TextMorph</c>:
/// default tokens (<c>EnterRiseEm = 0.14</c>, <c>ExitLiftEm = 0.10</c>, <c>ArcSpring.Morph</c>),
/// <see cref="TextMorphMatching.Occurrence"/> per-character glide, <see cref="TextMorphMatching.PrefixSuffix"/>
/// pinned prefix/suffix morphing, <see cref="TextMorphMatching.Word"/> multi-line X/Y spring glide with smooth
/// container width &amp; height interpolation, <c>data-diff="insert"</c> imperative clear on settle,
/// Light/Dark contrast, Full/Reduced/Off motion compliance, clean <c>OnUnmount()</c> clock stop,
/// Gallery demo override, and ZERO per-frame DOM rebuilds (<see cref="TextMorph.BuildCount"/> strictly constant).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class TextMorphFidelityTests
{
    static TextMorphFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Defaults_Occurrence_PrefixSuffix_AndZeroPerFrameDomRebuilds()
    {
        var defaults = new TextMorph();
        Assert.Equal("", defaults.Text);
        Assert.Equal(TextMorphMatching.Occurrence, defaults.Matching);
        Assert.False(defaults.Wrap);
        Assert.Equal(ArcSpring.Morph, defaults.Spring);
        Assert.Equal(4.0, defaults.BlurRadius, 6);
        Assert.Equal(0.14, defaults.EnterRiseEm, 6);
        Assert.Equal(0.10, defaults.ExitLiftEm, 6);

        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 520f, height: 180f);

        var textState = new State<string>("Deploy");
        TextMorph? morphRef = null;

        host.Mount(new TestShell(() =>
        {
            var m = new TextMorph
            {
                Text = textState.Value,
                Matching = TextMorphMatching.Occurrence,
                Class = "text-2xl font-semibold tracking-tight",
            };
            morphRef ??= m;
            return new Div { Class = "p-6 bg-background", Children = [m] };
        }));

        Assert.False(morphRef!.IsAnimating);
        Assert.Equal(6, morphRef.ActiveGlyphCount);
        Assert.Equal(0, morphRef.LeavingGlyphCount);
        Assert.Equal("Deploy", host.FindBySlot("arc-text-morph")!.TextContent);
        double initialWidth = morphRef.CurrentWidth;
        Assert.True(initialWidth > 20.0);

        // Morph "Deploy" -> "Deploying": shared letters glide, new letters stagger in, width springs smoothly!
        textState.Value = "Deploying";
        host.Frame();

        Assert.True(morphRef.IsAnimating);
        Assert.Equal(9, morphRef.ActiveGlyphCount);
        Assert.True(morphRef.TargetWidth > initialWidth + 10.0,
            $"Expected TargetWidth ({morphRef.TargetWidth:0.#}) > initialWidth ({initialWidth:0.#}).");

        int buildsBefore = morphRef.BuildCount;
        int paintsBefore = morphRef.PaintCount;

        // Advance mid-flight: container width interpolates smoothly with ZERO DOM rebuilds!
        for (int f = 0; f < 6; f++) host.AdvanceClock(16);
        Assert.Equal(buildsBefore, morphRef.BuildCount);
        Assert.True(morphRef.PaintCount > paintsBefore);
        Assert.True(morphRef.CurrentWidth > initialWidth, "Container width should interpolate smoothly toward wider target.");

        // Advance to settle
        for (int f = 0; f < 45; f++) host.AdvanceClock(16);

        Assert.Equal(buildsBefore, morphRef.BuildCount);
        Assert.False(morphRef.IsAnimating, "UIClock must stop immediately upon spring settle.");
        Assert.Equal(0, morphRef.LeavingGlyphCount);
        Assert.Equal(morphRef.TargetWidth, morphRef.CurrentWidth, 1);
        Assert.Equal("Deploying", host.FindBySlot("arc-text-morph")!.TextContent);

        // Advancing clock further after settle performs ZERO extra paints
        int paintsAfterSettle = morphRef.PaintCount;
        for (int f = 0; f < 20; f++) host.AdvanceClock(16);
        Assert.Equal(paintsAfterSettle, morphRef.PaintCount);

        // Morph "Deploying" -> "Deployed": leaving letters blur+lift out, then are cleaned up
        textState.Value = "Deployed";
        host.Frame();
        Assert.True(morphRef.IsAnimating);
        Assert.True(morphRef.LeavingGlyphCount > 0, "Removed characters should animate out as leaving glyphs.");
        int buildsAfterSecond = morphRef.BuildCount;

        for (int f = 0; f < 50; f++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterSecond, morphRef.BuildCount);
        Assert.False(morphRef.IsAnimating);
        Assert.Equal(0, morphRef.LeavingGlyphCount);
        Assert.Equal("Deployed", host.FindBySlot("arc-text-morph")!.TextContent);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PrefixSuffix_AndWordMultiLineWrap_SpringWidthAndHeight_WithZeroRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);

        // 1. PrefixSuffix pricing morph keeps shared "$1" / " / month" pinned
        using (var host = new ArcTestHost(width: 480f, height: 180f, resetTheme: false))
        {
            var priceState = new State<string>("$12 / month");
            TextMorph? priceRef = null;

            host.Mount(new TestShell(() =>
            {
                var m = new TextMorph
                {
                    Text = priceState.Value,
                    Matching = TextMorphMatching.PrefixSuffix,
                    Class = "text-2xl font-semibold tabular-nums",
                };
                priceRef ??= m;
                return new Div { Class = "p-6 bg-background", Children = [m] };
            }));

            priceState.Value = "$120 / month";
            host.Frame();

            // Shared prefix "$12" + suffix " / month" stay intact (no leaving glyphs, only '0' enters!)
            Assert.True(priceRef!.IsAnimating);
            Assert.Equal(0, priceRef.LeavingGlyphCount);
            int buildsBefore = priceRef.BuildCount;

            for (int f = 0; f < 50; f++) host.AdvanceClock(16);
            Assert.Equal(buildsBefore, priceRef.BuildCount);
            Assert.False(priceRef.IsAnimating);
            Assert.Equal("$120 / month", host.FindBySlot("arc-text-morph")!.TextContent);
        }

        // 2. Word-level multi-line morph interpolates container height & glides shared words across X/Y
        using (var host = new ArcTestHost(width: 260f, height: 280f, resetTheme: false))
        {
            var phraseState = new State<string>("Kinetic motion");
            TextMorph? wordRef = null;

            host.Mount(new TestShell(() =>
            {
                var m = new TextMorph
                {
                    Text = phraseState.Value,
                    Matching = TextMorphMatching.Word,
                    Wrap = true,
                    Leading = 1.3,
                    Class = "text-xl font-semibold",
                };
                wordRef ??= m;
                return new Div { Class = "w-full p-4 bg-background", Children = [m] };
            }));

            double singleLineHeight = wordRef!.CurrentHeight;
            Assert.True(singleLineHeight > 12.0);

            phraseState.Value = "Kinetic motion glides shared words cleanly across multiple wrapped lines";
            host.Frame();

            Assert.True(wordRef.IsAnimating);
            Assert.True(wordRef.TargetHeight > singleLineHeight + 10.0,
                $"Expected multi-line TargetHeight ({wordRef.TargetHeight:0.#}) > singleLineHeight ({singleLineHeight:0.#}).");

            int buildsBefore = wordRef.BuildCount;
            for (int f = 0; f < 6; f++) host.AdvanceClock(16);
            Assert.Equal(buildsBefore, wordRef.BuildCount);
            Assert.True(wordRef.CurrentHeight > singleLineHeight,
                "Container height must smoothly interpolate upward during multi-line morph.");

            for (int f = 0; f < 50; f++) host.AdvanceClock(16);
            Assert.Equal(buildsBefore, wordRef.BuildCount);
            Assert.False(wordRef.IsAnimating);
            Assert.Equal(wordRef.TargetHeight, wordRef.CurrentHeight, 1);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ProgrammaticSetText_MotionCompliance_LightDark_UnmountStop_AndGalleryDemo()
    {
        // 1. Programmatic SetText() morphs with ZERO component Build() calls
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 480f, height: 160f))
        {
            var morph = new TextMorph { Text = "Idle", Class = "text-xl font-semibold" };
            host.Mount(new Div { Class = "p-4 bg-background", Children = [morph] });
            int buildsBefore = morph.BuildCount;

            morph.SetText("Running");
            host.Frame();
            Assert.True(morph.IsAnimating);
            for (int f = 0; f < 50; f++) host.AdvanceClock(16);

            Assert.Equal(buildsBefore, morph.BuildCount);
            Assert.False(morph.IsAnimating);
            Assert.Equal("Running", morph.DisplayText);
            Assert.Equal("Running", host.FindBySlot("arc-text-morph")!.GetAttribute("aria-label"));
        }

        // 2. Reduced and Off motion jump immediately without animating
        try
        {
            foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
                using var host = new ArcTestHost(width: 480f, height: 160f, resetTheme: false);
                var textState = new State<string>("Start");
                TextMorph? morphRef = null;

                host.Mount(new TestShell(() =>
                {
                    var m = new TextMorph { Text = textState.Value, Class = "text-xl font-semibold" };
                    morphRef ??= m;
                    return new Div { Class = "p-4 bg-background", Children = [m] };
                }));

                textState.Value = "Completed immediately";
                host.Frame();

                Assert.False(morphRef!.IsAnimating, $"TextMorph must jump instantly under {level}.");
                Assert.Equal(0, morphRef.LeavingGlyphCount);
                Assert.Equal(morphRef.TargetWidth, morphRef.CurrentWidth, 1);
                Assert.Equal("Completed immediately", host.FindBySlot("arc-text-morph")!.TextContent);
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Light and Dark theme rendering contrast
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 480f, height: 160f, resetTheme: false))
        {
            var morph = new TextMorph { Text = "Deploy ready", Class = "text-2xl font-semibold" };
            host.Mount(new Div { Class = "p-6 bg-background text-foreground", Children = [morph] });

            using var lightBmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, Color.White) > 50);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            try
            {
                host.Frame();
                using var darkBmp = host.RenderBitmap(Color.Black);
                Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, Color.Black) > 50);
                Assert.Empty(host.Diagnostics);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Clean OnUnmount() stops animation clock immediately while mid-morph
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 480f, height: 160f))
        {
            var mounted = new State<bool>(true);
            var textState = new State<string>("Deploy");
            TextMorph? morphRef = null;

            host.Mount(new TestShell(() =>
            {
                if (!mounted.Value) return new Div();
                var m = new TextMorph { Text = textState.Value, Class = "text-2xl font-semibold" };
                morphRef ??= m;
                return m;
            }));

            textState.Value = "Deploying release";
            host.Frame();
            Assert.True(morphRef!.IsAnimating);
            host.AdvanceClock(32);

            mounted.Value = false;
            host.Frame();

            int paintsAtUnmount = morphRef.PaintCount;
            for (int f = 0; f < 30; f++) host.AdvanceClock(16);
            Assert.Equal(paintsAtUnmount, morphRef.PaintCount);
        }

        // 5. Gallery demo override registered and renders cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        var entry = GalleryCatalog.FindBySlug("text-morph");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        using (var galleryHost = new ArcTestHost(width: 760f, height: 420f))
        {
            galleryHost.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(galleryHost.FindBySlot("arc-text-morph"));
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
