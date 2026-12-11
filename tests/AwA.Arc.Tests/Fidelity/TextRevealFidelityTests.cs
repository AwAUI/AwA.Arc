using System;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="TextReveal"/> against
/// official <c>TKCode.Arc/TextEffects/TextReveal</c> and <c>TextEffects/_Shared/TextEffectsWordLayout</c>:
/// Latin/CJK/punctuation tokenization, balanced line wrapping (<c>24ch</c>), stagger cap under 480ms,
/// exact forced-line delay math, word-by-word and character-by-character staggered rise/opacity/blur-focus
/// tracks, <see cref="TextLevel"/> accessibility &amp; typography hierarchy, manual trigger &amp; zero-rebuild
/// <see cref="TextReveal.Replay"/>, Full/Reduced/Off motion compliance, Light/Dark rendering, Gallery demo
/// registration, clean <c>OnUnmount()</c> clock stop, and ZERO per-frame DOM rebuilds
/// (<see cref="TextReveal.BuildCount"/> strictly constant across 70+ frames and across Replay).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class TextRevealFidelityTests
{
    static TextRevealFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Tokenization_CjkPunctuation_BalancedWrapping_AndStaggerMath_MatchTkCodeArc1To1()
    {
        // 1. Official TKCode.Arc TextRevealTests.Latin_Text_Still_Splits_At_Spaces
        var split = TextReveal.SplitWords("Hello brave\nworld");
        Assert.Equal(2, split.Count);
        Assert.Equal(["Hello", "brave"], split[0]);
        Assert.Equal(["world"], split[1]);
        Assert.All(TextReveal.TokenizeWords("Hello brave")[0], token => Assert.False(token.IsGlued));

        // 2. Official TKCode.Arc TextRevealTests.Cjk_Text_Can_Break_Between_Characters_But_Not_Before_Closing_Punctuation
        var cjkTokens = TextReveal.TokenizeWords("改值，《整页》变")[0];
        Assert.Equal(["改", "值，", "《整", "页》", "变"], cjkTokens.Select(t => t.Text).ToArray());
        Assert.False(cjkTokens[0].IsGlued);
        Assert.All(cjkTokens.Skip(1), token => Assert.True(token.IsGlued));

        // 3. Official TKCode.Arc TextRevealTests.Mixed_Text_Keeps_The_Spaces_It_Has_And_Adds_None
        var mixed = TextReveal.TokenizeWords("交给 Arc，文字")[0];
        Assert.Equal(
            [("交", false), ("给", true), ("Arc，", false), ("文", true), ("字", true)],
            mixed);

        // 4. Official TKCode.Arc TextRevealTests.Balancing_Does_Not_Add_A_Line_To_Glued_Text
        double[] gluedWidths = [40, 40, 40, 40, 40, 40, 40, 40, 40, 40];
        var gluedFlags = gluedWidths.Select((_, i) => i > 0).ToArray();
        Assert.Equal(2, TextReveal.CountLines(gluedWidths, 20, 240, gluedFlags));
        double balancedGlued = TextReveal.BalanceWidths(gluedWidths, 20, 240, gluedFlags);
        Assert.InRange(balancedGlued, 199.0, 201.0);
        Assert.Equal(2, TextReveal.CountLines(gluedWidths, 20, balancedGlued, gluedFlags));

        // 5. Official TKCode.Arc TextRevealTests.Balanced_Wrapping_Evens_Out_Lines
        double[] words = [50, 50, 50, 50];
        Assert.Equal(2, TextReveal.CountLines(words, 5, 210));
        double balanced = TextReveal.BalanceWidths(words, 5, 210);
        Assert.True(balanced < 160.0);
        Assert.Equal(2, TextReveal.CountLines(words, 5, balanced));
        Assert.Equal(1000.0, TextReveal.BalanceWidths(words, 5, 1000), 6);

        // 6. Official TKCode.Arc TextRevealTests.Reveal_Stagger_Stays_Under_The_Considered_Duration
        Assert.Equal(0.04, TextReveal.StepFor(5), 9);
        Assert.Equal(0.02, TextReveal.StepFor(24), 9);
        var delays = TextReveal.ComputeDelays("one two\nthree", 0.1);
        Assert.Equal(3, delays.Length);
        Assert.Equal(0.10, delays[0], 9);
        Assert.Equal(0.14, delays[1], 9);
        // Position 2 plus one forced line: 0.1 + 2 * 0.04 + 0.04 = 0.22
        Assert.Equal(0.22, delays[2], 9);

        // 7. Character mode delays default to 16ms (StaggerChar)
        var charDelays = TextReveal.ComputeDelays("Hi!", 0.0, unit: TextRevealUnit.Character);
        Assert.Equal(3, charDelays.Length);
        Assert.Equal(0.0, charDelays[0], 9);
        Assert.Equal(0.016, charDelays[1], 9);
        Assert.Equal(0.032, charDelays[2], 9);
    }

    [Fact]
    public void WordReveal_StaggeredTracks_ZeroPerFrameDomRebuilds_AndCleanClockStopOnSettle()
    {
        using var host = new ArcTestHost(width: 640f, height: 240f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var reveal = new TextReveal
        {
            Text = "A quieter way to ship",
            Level = TextLevel.H3,
        };
        host.Mount(new Div { Class = "p-6 bg-background", Children = [reveal] });

        var root = host.FindBySlot("arc-text-reveal")!;
        Assert.Equal("A quieter way to ship", root.TextContent);
        Assert.Equal("A quieter way to ship", root.GetAttribute("aria-label"));
        Assert.Equal("heading", root.GetAttribute("role"));
        Assert.Equal("3", root.GetAttribute("aria-level"));
        Assert.Equal(5, reveal.TotalUnits);
        Assert.True(reveal.IsRevealing);
        Assert.True(reveal.IsAnimating);

        int buildsAfterMount = reveal.BuildCount;
        int measuresAfterMount = reveal.MeasureCount;
        int paintsAfterMount = reveal.PaintCount;

        // At t = 0 all units start at rise=0, opacity=0, focus=0
        var u0Start = reveal.InspectUnit(0);
        Assert.Equal(0.0, u0Start.Opacity, 6);
        Assert.Equal(0.0, u0Start.Rise, 6);
        Assert.Equal(0.0, u0Start.Focus, 6);

        // Mid-reveal (~160ms): earlier words are ahead of later words on rise/opacity/focus
        for (int f = 0; f < 10; f++) host.AdvanceClock(16);
        var u0Mid = reveal.InspectUnit(0);
        var u4Mid = reveal.InspectUnit(4);
        Assert.True(u0Mid.Opacity > u4Mid.Opacity, $"Word 0 opacity ({u0Mid.Opacity:F3}) must lead word 4 ({u4Mid.Opacity:F3})");
        Assert.True(u0Mid.Rise > u4Mid.Rise, $"Word 0 rise ({u0Mid.Rise:F3}) must lead word 4 ({u4Mid.Rise:F3})");
        Assert.True(u0Mid.Focus > u4Mid.Focus, $"Word 0 focus ({u0Mid.Focus:F3}) must lead word 4 ({u4Mid.Focus:F3})");
        Assert.True(reveal.IsRevealing);

        // Advance past full duration (~1.2s, 75+ frames total): settles completely and stops UIClock!
        for (int f = 0; f < 70; f++) host.AdvanceClock(16);
        Assert.False(reveal.IsRevealing, "TextReveal must finish revealing after total duration.");
        Assert.False(reveal.IsAnimating, "UIClock must stop immediately upon settle.");
        var u4End = reveal.InspectUnit(4);
        Assert.Equal(1.0, u4End.Rise, 6);
        Assert.Equal(1.0, u4End.Opacity, 6);
        Assert.Equal(1.0, u4End.Focus, 6);

        // EXTREME PERF: ZERO DOM rebuilds and ZERO layout re-measures across 80 animation frames!
        Assert.Equal(buildsAfterMount, reveal.BuildCount);
        Assert.Equal(measuresAfterMount, reveal.MeasureCount);
        Assert.True(reveal.PaintCount > paintsAfterMount + 40);

        // Replay() restarts from frame 0 with ZERO Build() calls!
        reveal.Replay();
        Assert.True(reveal.IsRevealing);
        Assert.True(reveal.IsAnimating);
        Assert.Equal(0.0, reveal.InspectUnit(0).Opacity, 6);
        Assert.Equal(buildsAfterMount, reveal.BuildCount);

        for (int f = 0; f < 75; f++) host.AdvanceClock(16);
        Assert.False(reveal.IsRevealing);
        Assert.False(reveal.IsAnimating);
        Assert.Equal(buildsAfterMount, reveal.BuildCount);

        // Verify crisp rendered text pixels on DrawingSurface
        var bg = ArcThemeManager.Tokens.Background;
        using var bmp = host.RenderBitmap(bg);
        int ink = ArcTestHost.CountNonColorPixels(bmp, bg, tolerance: 4);
        Assert.True(ink > 150, $"Expected visible settled TextReveal pixels, got {ink}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CharacterReveal_ManualTrigger_AndDelay_AnimateWithZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 560f, height: 180f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var reveal = new TextReveal
        {
            Text = "Arc UI",
            RevealBy = TextRevealUnit.Character,
            DelayMs = 80,
            IsTriggered = false,
            Level = TextLevel.H2,
        };
        host.Mount(new Div { Class = "p-6 bg-background", Children = [reveal] });

        int buildsAfterMount = reveal.BuildCount;
        Assert.Equal(5, reveal.TotalUnits); // 'A', 'r', 'c', 'U', 'I'
        Assert.True(reveal.IsWaiting);
        Assert.False(reveal.IsRevealing);
        Assert.False(reveal.IsAnimating, "Waiting reveal must not schedule UIClock until triggered.");

        // Waiting reveal paints nothing
        var bg = ArcThemeManager.Tokens.Background;
        using (var waitingBmp = host.RenderBitmap(bg))
        {
            int waitingInk = ArcTestHost.CountNonColorPixels(waitingBmp, bg, tolerance: 4);
            Assert.Equal(0, waitingInk);
        }

        // Trigger() imperatively starts the reveal with ZERO Build() calls!
        reveal.Trigger();
        Assert.False(reveal.IsWaiting);
        Assert.True(reveal.IsRevealing);
        Assert.True(reveal.IsAnimating);
        Assert.Equal(buildsAfterMount, reveal.BuildCount);

        // During 80ms initial delay, first char is still at opacity 0
        for (int f = 0; f < 4; f++) host.AdvanceClock(16); // 64ms < 80ms
        Assert.Equal(0.0, reveal.InspectUnit(0).Opacity, 6);

        // Past delay: char 0 leads char 4
        for (int f = 0; f < 6; f++) host.AdvanceClock(16); // 160ms
        Assert.True(reveal.InspectUnit(0).Opacity > reveal.InspectUnit(4).Opacity);

        // Settle completely
        for (int f = 0; f < 70; f++) host.AdvanceClock(16);
        Assert.False(reveal.IsRevealing);
        Assert.False(reveal.IsAnimating);
        Assert.Equal(buildsAfterMount, reveal.BuildCount);

        using (var settledBmp = host.RenderBitmap(bg))
        {
            int settledInk = ArcTestHost.CountNonColorPixels(settledBmp, bg, tolerance: 4);
            Assert.True(settledInk > 120, $"Expected visible character reveal text after settle, got {settledInk}");
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionCompliance_HeadingLevels_Wrapping_DarkTheme_AndUnmountClockStop()
    {
        // 1. Off motion: shows immediately at rest, 0 clock ticks, multiline balanced within 24ch, heading accessibility
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var textState = new State<string>("Interfaces that feel considered from the first frame");
            var levelState = new State<TextLevel>(TextLevel.H2);
            TextReveal? revealRef = null;

            host.Mount(new TestShell(() =>
            {
                var r = new TextReveal { Text = textState.Value, Level = levelState.Value };
                revealRef ??= r;
                return new Div { Class = "p-6 bg-background", Children = [r] };
            }));

            Assert.False(revealRef!.IsRevealing);
            Assert.False(revealRef.IsWaiting);
            Assert.False(revealRef.IsAnimating);
            Assert.Equal("Interfaces that feel considered from the first frame", revealRef.AccessibleName);
            Assert.Equal(2, revealRef.HeadingLevel);
            Assert.True(revealRef.LineCount >= 2, $"Expected multi-line balanced wrap at 24ch, got {revealRef.LineCount} lines");

            // Switch to Paragraph + explicit newline (matches TKCode.Arc TextRevealTests)
            textState.Value = "Line one\nLine two";
            levelState.Value = TextLevel.Paragraph;
            host.Frame();
            Assert.Equal("Line one Line two", revealRef.AccessibleName);
            Assert.Equal(0, revealRef.HeadingLevel);
            Assert.Null(host.FindBySlot("arc-text-reveal")!.GetAttribute("aria-level"));
            Assert.Equal(2, revealRef.LineCount);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Reduced motion: staggered pure opacity fade (no vertical lift, no blur), stops clock cleanly
        using (var host = new ArcTestHost(width: 520f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var reveal = new TextReveal { Text = "Calm staggered fade", StaggerMs = 40 };
            host.Mount(new Div { Class = "p-6 bg-background", Children = [reveal] });

            Assert.True(reveal.IsRevealing);
            int buildsAfterMount = reveal.BuildCount;
            for (int f = 0; f < 4; f++) host.AdvanceClock(16); // 64ms
            var u0 = reveal.InspectUnit(0);
            Assert.Equal(1.0, u0.Rise, 6);  // no vertical lift in Reduced motion
            Assert.Equal(1.0, u0.Focus, 6); // no blur in Reduced motion
            Assert.InRange(u0.Opacity, 0.1, 0.99);

            for (int f = 0; f < 25; f++) host.AdvanceClock(16);
            Assert.False(reveal.IsRevealing);
            Assert.False(reveal.IsAnimating);
            Assert.Equal(buildsAfterMount, reveal.BuildCount);
        }

        // 3. Dark mode rendering + clean OnUnmount() clock stop mid-reveal
        using (var host = new ArcTestHost(width: 560f, height: 200f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            var mounted = new State<bool>(true);
            TextReveal? revealRef = null;

            host.Mount(new TestShell(() =>
            {
                if (!mounted.Value) return new Div { Class = "p-6 bg-background" };
                var r = new TextReveal { Text = "Dark theme kinetic headline", Level = TextLevel.H1 };
                revealRef ??= r;
                return new Div { Class = "p-6 bg-background", Children = [r] };
            }));

            for (int f = 0; f < 10; f++) host.AdvanceClock(16);
            Assert.True(revealRef!.IsAnimating);

            var darkBg = ArcThemeManager.Tokens.Background;
            using var midDarkBmp = host.RenderBitmap(darkBg);
            int midInk = ArcTestHost.CountNonColorPixels(midDarkBmp, darkBg, tolerance: 4);
            Assert.True(midInk > 80, $"Mid-reveal dark mode text should be visibly painting, got {midInk}px");

            mounted.Value = false;
            host.Frame();
            Assert.False(revealRef.IsAnimating, "UIClock must stop immediately in OnUnmount().");
            Assert.Empty(host.Diagnostics);
        }

        ArcThemeManager.Apply(ArcThemeState.Default);
    }

    [Fact]
    public void GalleryDemo_RegistersOverride_AndRendersCleanly()
    {
        using var host = new ArcTestHost(width: 900f, height: 700f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var entry = GalleryCatalog.FindBySlug("text-reveal");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        var toasts = new ToastStore();
        var children = new NodeList(spec.Examples.Count);
        foreach (var ex in spec.Examples) children.Add(ex.CreatePreview(toasts));
        host.Mount(new Div
        {
            Class = "p-6 bg-background flex flex-col gap-6",
            Children = children,
        });

        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-text-reveal"));
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.Empty(host.Diagnostics);
    }

    private sealed partial class TestShell : Component
    {
        private readonly Func<Node> _factory;
        public TestShell(Func<Node> factory) => _factory = factory;
        protected override Node Build() => _factory();
    }
}
