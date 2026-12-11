using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="SlotText"/> against official
/// <c>TKCode.Arc/TextEffects/SlotText</c>: en-US numeric grouping &amp; custom <c>Format</c>, directional
/// digit strips, deterministic LCG letter shuffle, velocity blur curve, monotonic cubic-bezier
/// <c>(0.12, 0.8, 0.16, 1)</c> landing, left-to-right stagger, mid-spin retarget preserving sub-cell offset,
/// aligned-end growth (<c>999 → 1,000</c>), pinned leading currency symbol, start-aligned shrinking reels
/// (<c>Launch → Lift</c>), returning reel preservation, grapheme/emoji reels, hover/trigger replay,
/// Light/Dark rendering, Full/Reduced/Off motion compliance, Gallery demo registration, clean
/// <c>OnUnmount()</c> clock stop, and ZERO per-frame DOM rebuilds across 90+ animation frames.
/// </summary>
[Collection("ArcTheme")]
public sealed partial class SlotTextFidelityTests
{
    static SlotTextFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Formatting_BuildStrip_AndBlurCurve_MatchTkCodeArc1To1()
    {
        // 1. Number grouping & string pass-through (TKCode.Arc SlotTextTests parity)
        var s = new SlotText { Value = 12480 };
        Assert.Equal("12,480", s.DisplayText);
        s.Value = 1234.5678;
        Assert.Equal("1,234.568", s.DisplayText);
        s.Value = "12480";
        Assert.Equal("12480", s.DisplayText);
        s.Value = 5.0;
        s.Format = number => $"${number:0}";
        Assert.Equal("$5", s.DisplayText);

        // 2. Digit directional wheel strips
        Assert.Equal(["3", "4", "5"], SlotText.BuildStrip("3", "5", 0, true, 1));
        Assert.Equal(["5", "4", "3"], SlotText.BuildStrip("5", "3", 0, false, 1));
        Assert.Equal(["9", "0", "1"], SlotText.BuildStrip("9", "1", 0, true, 1));

        var spun = SlotText.BuildStrip("3", "5", 1, true, 1);
        Assert.Equal(13, spun.Length);
        Assert.Equal("3", spun[0]);
        Assert.Equal("5", spun[^1]);
        Assert.Equal(["7"], SlotText.BuildStrip("7", "7", 1, true, 1));

        // 3. New digit rolls up from zero
        Assert.Equal(["0", "1", "2"], SlotText.BuildStrip(string.Empty, "2", 0, true, 1));

        // 4. Deterministic LCG letter shuffle matching Arc's exact JS output
        var letterStrip = SlotText.BuildStrip("a", "k", 1, true, 42);
        Assert.Equal(9, letterStrip.Length);
        Assert.Equal("a", letterStrip[0]);
        Assert.Equal("k", letterStrip[^1]);
        Assert.All(letterStrip.Skip(1).Take(7), cell => Assert.True(cell.Length == 1 && char.IsAsciiLetterLower(cell[0])));
        Assert.Equal(letterStrip, SlotText.BuildStrip("a", "k", 1, true, 42));
        Assert.NotEqual(letterStrip, SlotText.BuildStrip("a", "k", 1, true, 43));

        var upperStrip = SlotText.BuildStrip("a", "K", 1, true, 42);
        Assert.All(upperStrip.Skip(1).Take(7), cell => Assert.True(cell.Length == 1 && char.IsAsciiLetterUpper(cell[0])));

        // Exact Node/Arc LCG verification for seed 42, spins 0
        Assert.Equal(["a", "g", "c", "b"], SlotText.BuildStrip("a", "b", 0, true, 42));

        // 5. Symbol swaps in one step
        Assert.Equal(["-", "+"], SlotText.BuildStrip("-", "+", 3, true, 1));
        Assert.Equal(["5", ","], SlotText.BuildStrip("5", ",", 3, true, 1));

        // 6. BlurFor curve
        Assert.Equal(0.0, SlotText.BlurFor(0), 9);
        Assert.Equal(0.0, SlotText.BlurFor(2), 9);
        Assert.Equal(0.5, SlotText.BlurFor(10), 9);
        Assert.Equal(0.5, SlotText.BlurFor(-10), 9);
        Assert.Equal(2.4, SlotText.BlurFor(1000), 9);
    }

    [Fact]
    public void StaggeredLeftToRightStop_MonotonicLanding_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 180f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var slot = new SlotText { Value = 111, Class = "text-3xl font-bold" };
        host.Mount(new Div { Class = "p-6", Children = [slot] });

        // Initial value lands immediately without spinning
        Assert.Equal(["1", "1", "1"], slot.ReelCharacters);
        Assert.False(slot.ReelIsSpinning(0));
        Assert.Equal(["1"], slot.ReelStrip(0));
        Assert.True(slot.IsSettled);

        int buildsBefore = slot.BuildCount;
        int measuresBefore = slot.MeasureCount;
        int paintsBefore = slot.PaintCount;

        // Trigger spin via SetValue (ZERO Build() calls!)
        slot.SetValue(222);
        Assert.Equal(buildsBefore, slot.BuildCount);
        Assert.True(slot.ReelIsSpinning(0));
        Assert.Equal(12, slot.ReelStrip(0).Count);
        Assert.Equal("2", slot.ReelStrip(0)[^1]);
        Assert.Equal("false", host.FindBySlot("arc-slot-text")?.GetAttribute("data-settled"));

        // Verify monotonic landing (never passes target 11) and zero DOM rebuilds across 90+ frames
        double lastPos0 = 0.0;
        bool sawReel0DoneWhileReel1StillSpinning = false;
        bool sawReel1DoneWhileReel2StillSpinning = false;

        for (int f = 0; f < 95; f++)
        {
            host.AdvanceClock(16);
            double pos0 = slot.ReelPosition(0);
            Assert.True(pos0 >= lastPos0 - 1e-9, $"Reel 0 regressed from {lastPos0} to {pos0} at frame {f}");
            Assert.True(pos0 <= 11.0 + 1e-9, $"Reel 0 overshot 11 to {pos0} at frame {f}");
            lastPos0 = pos0;

            if (!slot.ReelIsSpinning(0) && slot.ReelIsSpinning(1))
            {
                sawReel0DoneWhileReel1StillSpinning = true;
            }
            if (!slot.ReelIsSpinning(1) && slot.ReelIsSpinning(2))
            {
                sawReel1DoneWhileReel2StillSpinning = true;
            }

            // ZERO per-frame DOM rebuilds!
            Assert.Equal(buildsBefore, slot.BuildCount);
        }

        Assert.True(sawReel0DoneWhileReel1StillSpinning, "Reel 0 must finish before reel 1 (0.90s vs 0.97s).");
        Assert.True(sawReel1DoneWhileReel2StillSpinning, "Reel 1 must finish before reel 2 (0.97s vs 1.04s).");
        Assert.Equal(11.0, lastPos0, 6);
        Assert.False(slot.IsAnimating, "UIClock must stop immediately after all reels settle.");
        Assert.Equal("true", host.FindBySlot("arc-slot-text")?.GetAttribute("data-settled"));
        Assert.Equal(buildsBefore, slot.BuildCount);
        Assert.Equal(measuresBefore, slot.MeasureCount); // Fixed-width digits require zero relayout!
        Assert.True(slot.PaintCount > paintsBefore);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FallingDirection_MidSpinRetarget_GrowingNumber_PinnedPrefix_AndShrinkingText()
    {
        // 1. Falling number turns wheel backwards + mid-spin retarget preserves sub-cell offset
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var falling = new SlotText { Value = 5, Spins = 0 };
            var retarget = new SlotText { Value = 0, Spins = 2 };
            host.Mount(new Div { Class = "flex gap-6 p-4", Children = [falling, retarget] });

            falling.SetValue(3);
            Assert.Equal(["5", "4", "3"], falling.ReelStrip(0));

            retarget.SetValue(5);
            for (int f = 0; f < 6; f++) host.AdvanceClock(16);
            double posBefore = retarget.ReelPosition(0);
            int nearest = (int)Math.Round(posBefore, MidpointRounding.AwayFromZero);
            string visible = retarget.ReelStrip(0)[nearest];

            retarget.SetValue(9);
            Assert.Equal(visible, retarget.ReelStrip(0)[0]);
            Assert.Equal("9", retarget.ReelStrip(0)[^1]);
            Assert.Equal(posBefore - nearest, retarget.ReelPosition(0), 6);
        }

        // 2. 999 -> 1,000 grows on the left keeping ones reel; $99 -> $120 keeps $ pinned
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var grow = new SlotText { Value = 999 };
            var currency = new SlotText { Value = 99, Format = n => $"${n:#,##0}" };
            host.Mount(new Div { Class = "flex gap-6 p-4", Children = [grow, currency] });

            int growBuilds = grow.BuildCount;
            grow.SetValue(1000);
            Assert.Equal(["1", ",", "0", "0", "0"], grow.ReelCharacters);
            Assert.Equal(0.0, grow.ReelWidth(0), 6);
            Assert.Equal("9", grow.ReelStrip(4)[0]);
            Assert.Equal("0", grow.ReelStrip(0)[0]);
            Assert.Equal("1", grow.ReelStrip(0)[^1]);
            Assert.Equal([string.Empty, ","], grow.ReelStrip(1));

            currency.SetValue(120);
            Assert.Equal("$120", currency.DisplayText);
            Assert.Equal("$", currency.ReelCharacters[0]);
            Assert.False(currency.ReelIsSpinning(0));
            Assert.Equal(["$"], currency.ReelStrip(0));

            for (int f = 0; f < 100; f++) host.AdvanceClock(16);
            Assert.False(grow.IsAnimating);
            Assert.True(grow.ReelWidth(0) > 0);
            Assert.Equal(growBuilds, grow.BuildCount);
        }

        // 3. Text matches from start, leaving reels shrink & remove, returning char keeps reel, Align override
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var word = new SlotText { Value = "Launch" };
            var bounceBack = new SlotText { Value = "abc" };
            var endAligned = new SlotText { Value = "12", Align = SlotTextAlign.End };
            host.Mount(new Div { Class = "flex gap-6 p-4", Children = [word, bounceBack, endAligned] });

            word.SetValue("Lift");
            Assert.Equal("Lift", word.DisplayText);
            Assert.Equal(6, word.ReelCharacters.Count); // 4 active + 2 exiting
            Assert.Equal(["L"], word.ReelStrip(0));
            Assert.Equal("i", word.ReelCharacters[1]);

            bounceBack.SetValue("ab");
            for (int f = 0; f < 3; f++) host.AdvanceClock(16);
            bounceBack.SetValue("abc");

            endAligned.SetValue("312");
            Assert.Equal(["3", "1", "2"], endAligned.ReelCharacters);
            Assert.Equal(["1"], endAligned.ReelStrip(1));
            Assert.Equal(["2"], endAligned.ReelStrip(2));

            for (int f = 0; f < 110; f++) host.AdvanceClock(16);
            Assert.Equal(["L", "i", "f", "t"], word.ReelCharacters);
            Assert.Equal(["a", "b", "c"], bounceBack.ReelCharacters);
            Assert.True(bounceBack.ReelWidth(2) > 0);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void MotionCompliance_HoverReplay_Graphemes_Accessibility_Themes_AndUnmountCleanup()
    {
        // 1. Reduced and Off motion jump immediately without spinning
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 420f, height: 160f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });

            var slot = new SlotText { Value = 1000 };
            host.Mount(new Div { Class = "p-4", Children = [slot] });

            slot.SetValue(25);
            Assert.Equal(["2", "5"], slot.ReelCharacters);
            Assert.False(slot.ReelIsSpinning(0));
            Assert.False(slot.IsAnimating);
            Assert.Equal("true", host.FindBySlot("arc-slot-text")?.GetAttribute("data-settled"));
        }

        // 2. Graphemes, emoji, space reels, Announce=true, TextContent parity, and ReplayOnHover
        using (var host = new ArcTestHost(width: 480f, height: 180f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var emojiSlot = new SlotText { Value = "a b\U0001F600", Announce = true, ReplayOnHover = true, Class = "text-2xl font-bold" };
            host.Mount(new Div { Class = "p-6", Children = [emojiSlot] });

            Assert.Equal(["a", " ", "b", "\U0001F600"], emojiSlot.ReelCharacters);
            Assert.True(emojiSlot.ReelWidth(1) > 0);

            var root = host.FindBySlot("arc-slot-text")!;
            Assert.Equal("polite", root.GetAttribute("aria-live"));
            Assert.Equal("a b\U0001F600", root.GetAttribute("aria-label"));
            Assert.Contains("a b\U0001F600", host.Root.RootElement.TextContent, StringComparison.Ordinal);

            int buildsBeforeHover = emojiSlot.BuildCount;
            host.MoveTo(root);
            Assert.True(emojiSlot.IsAnimating, "ReplayOnHover must spin reels on pointer enter.");
            Assert.Equal(buildsBeforeHover, emojiSlot.BuildCount);

            for (int f = 0; f < 95; f++) host.AdvanceClock(16);
            Assert.False(emojiSlot.IsAnimating);
            Assert.Equal(buildsBeforeHover, emojiSlot.BuildCount);
        }

        // 3. Light & Dark theme rendering + OnUnmount stops clock cleanly
        foreach (var appearance in new[] { ArcAppearance.Light, ArcAppearance.Dark })
        {
            using var host = new ArcTestHost(width: 420f, height: 140f, resetTheme: false);
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });
            try
            {
                var mounted = new State<bool>(true);
                SlotText? slotRef = null;
                host.Mount(() => mounted.Value
                    ? new Div
                    {
                        Class = "bg-background p-6",
                        Children =
                        [
                            slotRef ??= new SlotText { Value = 12_480, Format = n => $"${n:#,##0}", Class = "text-3xl font-bold text-foreground" },
                        ],
                    }
                    : new Div());

                slotRef!.SetValue(98_765);
                for (int f = 0; f < 5; f++) host.AdvanceClock(16);
                Assert.True(slotRef.IsAnimating);

                Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
                using var bmp = host.RenderBitmap(clear);
                Assert.True(ArcTestHost.CountNonColorPixels(bmp, clear) > 50);

                // Unmount mid-spin -> clock stops cleanly without painting further
                mounted.Value = false;
                host.Frame();
                int paintsAtUnmount = slotRef.PaintCount;
                for (int f = 0; f < 20; f++) host.AdvanceClock(16);
                Assert.Equal(paintsAtUnmount, slotRef.PaintCount);
                Assert.Empty(host.Diagnostics);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Gallery demo override registered and renders cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        var entry = GalleryCatalog.FindBySlug("slot-text");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        using (var host = new ArcTestHost(width: 800f, height: 480f))
        {
            host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            host.AdvanceClock(64);
            Assert.NotNull(host.FindBySlot("arc-slot-text"));
            Assert.Empty(host.Diagnostics);
        }
    }
}
