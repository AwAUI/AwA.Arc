using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed partial class SkeletonMorphFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    // ---- Pure measured rules (1:1 port of official TKCode.Arc SkeletonMorphTests) ----

    [Fact]
    public void Pulse_BreathesFromOneTo055In14sAndBack()
    {
        Assert.Equal(1.0, SkeletonMorphMath.Pulse(0.0, 0.55), 9);
        Assert.Equal(0.55, SkeletonMorphMath.Pulse(1.4, 0.55), 6);
        Assert.Equal(1.0, SkeletonMorphMath.Pulse(2.8, 0.55), 6);
        // Symmetric InOut curve: halfway down and halfway back up match.
        Assert.Equal(0.775, SkeletonMorphMath.Pulse(0.7, 0.55), 5);
        Assert.Equal(0.775, SkeletonMorphMath.Pulse(2.1, 0.55), 5);
        // Slow at both ends (cubic-bezier(.65, 0, .35, 1)).
        Assert.True(1.0 - SkeletonMorphMath.Pulse(0.14, 0.55) < 0.45 * 0.1);
        Assert.True(SkeletonMorphMath.Pulse(1.0, 0.55) > SkeletonMorphMath.Pulse(1.2, 0.55));
        Assert.True(SkeletonMorphMath.Pulse(1.6, 0.55) > SkeletonMorphMath.Pulse(1.5, 0.55));
    }

    [Fact]
    public void SkeletonBox_FollowsWidthLinesAndLineHeight()
    {
        Assert.Equal(new Size(124f, 20f), SkeletonMorphMath.SkeletonSize(124, 1, double.NaN, 1, 20, false, 270));
        Assert.Equal(new Size(164f, 18f), SkeletonMorphMath.SkeletonSize(164, 1, double.NaN, 1, 18, false, 270));
        Assert.Equal(new Size(270f, 60f), SkeletonMorphMath.SkeletonSize(double.NaN, 1, double.NaN, 3, 20, false, 270));
        Assert.Equal(new Size(135f, 60f), SkeletonMorphMath.SkeletonSize(double.NaN, 0.5, double.NaN, 3, 20, false, 270));
        Assert.Equal(new Size(52f, 52f), SkeletonMorphMath.SkeletonSize(52, 1, double.NaN, 0, 20, true, 270));
        Assert.Equal(new Size(90f, 36f), SkeletonMorphMath.SkeletonSize(90, 1, 36, 0, 20, false, 270));
        Assert.Equal(new Size(80f, 12f), SkeletonMorphMath.SkeletonSize(80, 1, double.NaN, 0, 20, false, 270));
        Assert.Equal(0f, SkeletonMorphMath.SkeletonSize(double.NaN, 1, double.NaN, 1, 20, false, double.PositiveInfinity).Width);
    }

    [Fact]
    public void TextBars_AreCenteredInLineBoxesAndLastLineIsShorter()
    {
        Assert.Equal(12.0, SkeletonMorphMath.BarHeight(20, 12, 6), 6);
        Assert.Equal(12.0, SkeletonMorphMath.BarHeight(18, 12, 6), 6);
        Assert.Equal(10.0, SkeletonMorphMath.BarHeight(16, 12, 6), 6);

        Assert.Equal(new Rect(0f, 4f, 270f, 12f), SkeletonMorphMath.Bar(0, 3, 270, 20, 12, 0.62));
        Assert.Equal(new Rect(0f, 24f, 270f, 12f), SkeletonMorphMath.Bar(1, 3, 270, 20, 12, 0.62));
        Rect last = SkeletonMorphMath.Bar(2, 3, 270, 20, 12, 0.62);
        Assert.Equal(167.4f, last.Width, 3);
        Assert.Equal(44f, last.Y, 3);
        Assert.Equal(124f, SkeletonMorphMath.Bar(0, 1, 124, 20, 12, 0.62).Width, 3);
        Assert.Equal(new Rect(0f, 3f, 76f, 10f), SkeletonMorphMath.Bar(0, 1, 76, 16, 10, 0.62));
    }

    [Fact]
    public void ShapeRadius_IsRoundForCirclesAndClampedOtherwise()
    {
        Assert.Equal(26.0, SkeletonMorphMath.ShapeRadius(new Size(52f, 52f), 6, true), 6);
        Assert.Equal(18.0, SkeletonMorphMath.ShapeRadius(new Size(90f, 36f), 18, false), 6);
        Assert.Equal(6.0, SkeletonMorphMath.ShapeRadius(new Size(80f, 12f), 6, false), 6);
        Assert.Equal(4.0, SkeletonMorphMath.ShapeRadius(new Size(80f, 8f), 6, false), 6);
    }

    [Fact]
    public void Blocks_Mount40msApartAtFullMotionAndTogetherOtherwise()
    {
        var stagger = TimeSpan.FromMilliseconds(40);
        Assert.Equal(TimeSpan.Zero, SkeletonMorphMath.StaggerDelay(0, stagger, ArcMotionLevel.Full));
        Assert.Equal(TimeSpan.FromMilliseconds(200), SkeletonMorphMath.StaggerDelay(5, stagger, ArcMotionLevel.Full));
        Assert.Equal(TimeSpan.Zero, SkeletonMorphMath.StaggerDelay(5, stagger, ArcMotionLevel.Reduced));
        Assert.Equal(TimeSpan.Zero, SkeletonMorphMath.StaggerDelay(5, stagger, ArcMotionLevel.Off));
        Assert.Equal(TimeSpan.Zero, SkeletonMorphMath.StaggerDelay(5, TimeSpan.Zero, ArcMotionLevel.Full));
    }

    [Fact]
    public void StretchAndShell_UseMeasuredCriticallyDampedSmoothSpring_AndHalfPixelBlurSteps()
    {
        var smooth = ArcMotionPresets.Smooth;
        Assert.InRange(smooth.NaturalFrequency, 13.05, 13.15);
        Assert.Equal(1.0, smooth.DampingRatio, 5);

        Assert.Equal(4.0, SkeletonMorphMath.RevealBlur(0.0, 4.0), 6);
        Assert.Equal(2.0, SkeletonMorphMath.RevealBlur(0.5, 4.0), 6);
        Assert.Equal(0.0, SkeletonMorphMath.RevealBlur(1.0, 4.0), 6);

        Assert.Equal(4.0, SkeletonMorphMath.BlurStep(4.0));
        Assert.Equal(4.0, SkeletonMorphMath.BlurStep(3.8));
        Assert.Equal(3.5, SkeletonMorphMath.BlurStep(3.7));
        Assert.Equal(1.5, SkeletonMorphMath.BlurStep(1.26));
        Assert.Equal(0.5, SkeletonMorphMath.BlurStep(0.6));
        Assert.Equal(0.5, SkeletonMorphMath.BlurStep(0.3));
        Assert.Equal(0.0, SkeletonMorphMath.BlurStep(0.29));
        Assert.Equal(0.0, SkeletonMorphMath.BlurStep(0.0));
        Assert.Equal(0.0, SkeletonMorphMath.BlurStep(double.NaN));
    }

    // ---- Mounted choreography, layout, motion levels & zero-DOM-rebuild tests ----

    private sealed class TestCardHarness
    {
        public SkeletonMorph Region { get; set; } = null!;
        public MorphBlock Avatar { get; set; } = null!;
        public MorphBlock Name { get; set; } = null!;
        public MorphBlock Bio { get; set; } = null!;
        public MorphBlock Follow { get; set; } = null!;
        public MorphBlock[] Blocks => [Avatar, Name, Bio, Follow];
    }

    private sealed partial class ControlledCardHost : Component
    {
        private readonly State<bool> _loading;

        public ControlledCardHost(bool initialLoading, ArcMotionLevel motionLevel, TimeSpan? stagger = null, Action? onResolved = null, TestCardHarness? harness = null)
        {
            _loading = new State<bool>(initialLoading);
            MotionLevel = motionLevel;
            Stagger = stagger;
            OnResolved = onResolved;
            Harness = harness ?? new TestCardHarness();
        }

        public ArcMotionLevel MotionLevel { get; }
        public TimeSpan? Stagger { get; }
        public Action? OnResolved { get; }
        public TestCardHarness Harness { get; }

        public void SetLoading(bool value) => _loading.Value = value;

        protected override Node Build()
        {
            return new Div
            {
                Style = "padding:20px;width:352px;",
                Children =
                [
                    new SkeletonMorph
                    {
                        Card = true,
                        IsLoading = _loading.Value,
                        MotionLevel = MotionLevel,
                        Stagger = Stagger,
                        LoadingLabel = "Loading profile",
                        OnResolved = OnResolved,
                        OnReady = r => Harness.Region = r,
                        Style = "width:312px;",
                        Content = new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap:16px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center",
                                    Style = "gap:12px;",
                                    Children =
                                    [
                                        new MorphBlock
                                        {
                                            IsCircle = true,
                                            SkeletonWidth = 52,
                                            OnReady = b => Harness.Avatar = b,
                                            Content = new Div { Style = "width:52px;height:52px;border-radius:9999px;background:#8E8CF0;" },
                                        },
                                        new MorphBlock
                                        {
                                            SkeletonWidth = 124,
                                            Lines = 1,
                                            LineHeight = 20,
                                            OnReady = b => Harness.Name = b,
                                            Content = new Div { Style = "width:70px;height:20px;" },
                                        },
                                    ],
                                },
                                new MorphBlock
                                {
                                    Lines = 3,
                                    LineHeight = 20,
                                    OnReady = b => Harness.Bio = b,
                                    Content = new Div { Style = "width:100%;height:40px;" },
                                },
                                new MorphBlock
                                {
                                    SkeletonWidth = 90,
                                    SkeletonHeight = 36,
                                    SkeletonRadius = 18,
                                    OnReady = b => Harness.Follow = b,
                                    Content = new UIButton
                                    {
                                        Style = "width:90px;height:36px;",
                                        Children = [new UIText("Follow")],
                                    },
                                },
                            ],
                        },
                    },
                ],
            };
        }
    }

    [Fact]
    public void WhileLoading_BlocksMatchExactSkeletonSizes_AndWithoutMotionResolveImmediately()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        int resolvedCount = 0;
        var cardComp = new ControlledCardHost(initialLoading: true, motionLevel: ArcMotionLevel.Off, onResolved: () => resolvedCount++);
        host.Mount(cardComp);
        var card = cardComp.Harness;

        // Exact skeleton boxes while loading (312px card - 40px padding - 2px border = 270px inner width)
        Assert.Equal(124f, card.Name.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.Equal(20f, card.Name.BlockElement.GetBoundingClientRect().Height, 1);
        Assert.Equal(52f, card.Avatar.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.Equal(52f, card.Avatar.BlockElement.GetBoundingClientRect().Height, 1);
        Assert.Equal(90f, card.Follow.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.Equal(36f, card.Follow.BlockElement.GetBoundingClientRect().Height, 1);
        Assert.Equal(270f, card.Bio.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.Equal(60f, card.Bio.BlockElement.GetBoundingClientRect().Height, 1);

        foreach (var block in card.Blocks)
        {
            Assert.False(block.IsResolved);
            Assert.Equal("true", block.BlockElement!.GetAttribute("data-skeleton"));
            Assert.True(block.PlaceholderVisible);
            Assert.Equal(1.0, block.PlaceholderOpacity, 3);
            Assert.Equal("none", block.ContentHostElement!.GetStyleOverride("display"));
        }

        Assert.Equal(167.4f, card.Bio.BarRect(2).Width, 1);
        Assert.Equal(new Rect(0f, 4f, 124f, 12f), card.Name.BarRect(0));
        Assert.Equal("Loading profile", card.Region.StatusAnnouncement);
        Assert.Equal("true", host.FindBySlot("arc-skeleton-morph")!.GetAttribute("aria-busy"));
        Assert.False(card.Region.IsPulsing); // Motion Off parks pulse

        // Motion Off resolves everything immediately
        cardComp.SetLoading(false);
        host.Frame();

        Assert.Equal(1, resolvedCount);
        Assert.False(card.Region.IsResolving);
        foreach (var block in card.Blocks)
        {
            Assert.True(block.IsResolved);
            Assert.False(block.PlaceholderVisible);
            Assert.Equal(1.0, block.ContentOpacity, 3);
            Assert.Null(block.ContentHostElement!.GetStyleOverride("filter"));
        }
        Assert.Equal(70f, card.Name.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.Equal(40f, card.Bio.BlockElement!.GetBoundingClientRect().Height, 1);
        Assert.Equal(string.Empty, card.Region.StatusAnnouncement);
        Assert.Equal("false", host.FindBySlot("arc-skeleton-morph")!.GetAttribute("aria-busy"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StandaloneBlockOutsideRegion_ShowsContentImmediately()
    {
        using var host = new SpecialTestHost(width: 300f, height: 200f);
        MorphBlock? block = null;
        host.Mount(new MorphBlock
        {
            SkeletonWidth = 100,
            OnReady = b => block = b,
            Content = new Div { Style = "width:30px;height:10px;" },
        });

        Assert.NotNull(block);
        Assert.True(block!.IsResolved);
        Assert.False(block.PlaceholderVisible);
        Assert.Equal(30f, block.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.Equal(10f, block.BlockElement.GetBoundingClientRect().Height, 1);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Blocks_ResolveInReadingOrder40msApart_Stretch_SharpenFrom4pxBlur_HoldFade50ms_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        int resolvedCount = 0;
        var cardComp = new ControlledCardHost(initialLoading: true, motionLevel: ArcMotionLevel.Full, onResolved: () => resolvedCount++);
        host.Mount(cardComp);
        var card = cardComp.Harness;

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(4, surfacesBefore.Count);

        // Let pulse breathe briefly
        for (int i = 0; i < 3; i++) host.AdvanceClock(16);

        var mountedAt = new Dictionary<MorphBlock, int>();
        cardComp.SetLoading(false);
        host.Frame();

        Assert.True(card.Region.IsResolving);

        for (int frame = 1; frame <= 14; frame++)
        {
            host.AdvanceClock(16);
            foreach (var block in card.Blocks)
            {
                if (block.IsResolved && !mountedAt.ContainsKey(block))
                {
                    mountedAt[block] = frame;
                }
            }
        }

        // Delays 0, 40, 80, 120 ms at 16 ms steps -> frames 1, 3, 5, 8
        Assert.Equal(1, mountedAt[card.Avatar]);
        Assert.Equal(3, mountedAt[card.Name]);
        Assert.Equal(5, mountedAt[card.Bio]);
        Assert.Equal(8, mountedAt[card.Follow]);

        // Name mounted ~11 frames ago: skeleton box is stretching from 124 -> 70, fading, content partially revealed & blurred
        Assert.InRange(card.Name.PlaceholderBox.Width, 70.5f, 123.5f);
        Assert.Equal(20f, card.Name.PlaceholderBox.Height, 1);
        Assert.Equal(70f, card.Name.BlockElement!.GetBoundingClientRect().Width, 1);
        Assert.InRange(card.Name.PlaceholderOpacity, 0.05, 0.98);
        Assert.InRange(card.Name.ContentOpacity, 0.4, 0.99);

        // Bio skeleton is stretching from 60 -> 40
        Assert.InRange(card.Bio.PlaceholderBox.Height, 40.5f, 59.5f);

        // Settle completely
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        Assert.Equal(1, resolvedCount);
        Assert.False(card.Region.IsResolving);
        Assert.Equal(70f, card.Name.PlaceholderBox.Width, 1);
        Assert.False(card.Name.PlaceholderVisible);
        Assert.Equal(1.0, card.Name.ContentOpacity, 3);
        Assert.Null(card.Name.ContentHostElement!.GetStyleOverride("filter"));
        Assert.False(card.Region.IsShellMoving);
        Assert.False(card.Region.IsShellClipped);

        // Verify zero DOM rebuilds across the entire morph animation
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Placeholder_HoldsFullOpacityFor50msAfterMount_AndContentSharpensFrom4pxBlur()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        var cardComp = new ControlledCardHost(initialLoading: true, motionLevel: ArcMotionLevel.Full, stagger: TimeSpan.Zero);
        host.Mount(cardComp);
        var card = cardComp.Harness;

        cardComp.SetLoading(false);
        host.Frame();

        // 1 frame (16ms): mounted, blur active, placeholder still at 1.0
        host.AdvanceClock(16);
        Assert.True(card.Avatar.IsResolved);
        Assert.True(card.Avatar.ContentBlurStep > 0.0);
        Assert.NotNull(card.Avatar.ContentHostElement!.GetStyleOverride("filter"));
        Assert.Equal(1.0, card.Avatar.PlaceholderOpacity, 4);

        // 3 frames total (48ms <= 50ms): fade has NOT started yet
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        Assert.Equal(1.0, card.Avatar.PlaceholderOpacity, 4);

        // 2 more frames (80ms > 50ms): placeholder is now fading and blur matches RevealBlur step
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        Assert.True(card.Avatar.PlaceholderOpacity < 1.0);
        double expectedStep = SkeletonMorphMath.BlurStep(SkeletonMorphMath.RevealBlur(card.Avatar.ContentOpacity, 4.0));
        Assert.Equal(expectedStep, card.Avatar.ContentBlurStep, 4);

        // Settle
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, card.Avatar.ContentBlurStep, 4);
        Assert.Null(card.Avatar.ContentHostElement.GetStyleOverride("filter"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Skeletons_BreatheTogetherInPhaseWhileLoading()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        var cardComp = new ControlledCardHost(initialLoading: true, motionLevel: ArcMotionLevel.Full);
        host.Mount(cardComp);
        var card = cardComp.Harness;

        // 0.7 s (~44 frames of 16ms = 704ms): halfway down (~0.775)
        for (int i = 0; i < 44; i++) host.AdvanceClock(16);
        double op = card.Avatar.PlaceholderOpacity;
        Assert.InRange(op, 0.74, 0.81);
        foreach (var block in card.Blocks)
        {
            Assert.Equal(op, block.PlaceholderOpacity, 6);
        }

        // Reach 1.4 s (~44 more frames): trough at 0.55
        for (int i = 0; i < 44; i++) host.AdvanceClock(16);
        Assert.InRange(card.Bio.PlaceholderOpacity, 0.545, 0.565);

        // Reach 2.8 s (~87 more frames): back to 1.0
        for (int i = 0; i < 87; i++) host.AdvanceClock(16);
        Assert.InRange(card.Bio.PlaceholderOpacity, 0.985, 1.0);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BackToLoading_SnapsBlocksImmediately_WhileShellEasesHeightAndClipsOnlyWhileMoving()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        var cardComp = new ControlledCardHost(initialLoading: false, motionLevel: ArcMotionLevel.Full);
        host.Mount(cardComp);
        var card = cardComp.Harness;
        host.AdvanceClock(16);

        float loadedHeight = card.Region.ShellElement!.GetBoundingClientRect().Height;
        Assert.Equal(52f + 16f + 40f + 16f + 36f, loadedHeight, 1);

        // Flip back to loading: blocks snap immediately, shell starts easing from 160 -> 180 and clips while moving
        cardComp.SetLoading(true);
        host.Frame();

        foreach (var block in card.Blocks)
        {
            Assert.False(block.IsResolved);
            Assert.Equal(1.0, block.PlaceholderOpacity, 3);
            Assert.True(block.PlaceholderVisible);
        }
        Assert.True(card.Region.IsShellMoving);
        Assert.True(card.Region.IsShellClipped);

        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        float midHeight = card.Region.ShellElement.GetBoundingClientRect().Height;
        Assert.InRange(midHeight, loadedHeight + 1f, loadedHeight + 19f);
        Assert.Equal("hidden", card.Region.ShellElement.GetStyleOverride("overflow"));

        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        float settledHeight = card.Region.ShellElement.GetBoundingClientRect().Height;
        Assert.Equal(loadedHeight + 20f, settledHeight, 1);
        Assert.False(card.Region.IsShellMoving);
        Assert.False(card.Region.IsShellClipped);
        Assert.Null(card.Region.ShellElement.GetStyleOverride("overflow"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReloadingMidResolve_CancelsWaitingBlocksAndNeverFiresStaleResolved()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        int resolvedCount = 0;
        var cardComp = new ControlledCardHost(initialLoading: true, motionLevel: ArcMotionLevel.Full, onResolved: () => resolvedCount++);
        host.Mount(cardComp);
        var card = cardComp.Harness;

        cardComp.SetLoading(false);
        host.Frame();
        for (int i = 0; i < 4; i++) host.AdvanceClock(16);

        Assert.True(card.Avatar.IsResolved);
        Assert.False(card.Follow.IsResolved);

        // Reload mid-resolve
        cardComp.SetLoading(true);
        host.Frame();
        Assert.False(card.Region.IsResolving);
        foreach (var block in card.Blocks)
        {
            Assert.False(block.IsResolved);
            Assert.Equal(1.0, block.PlaceholderOpacity, 3);
        }

        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        foreach (var block in card.Blocks)
        {
            Assert.False(block.IsResolved);
        }
        Assert.Equal(0, resolvedCount);

        // Resolve completely now
        cardComp.SetLoading(false);
        host.Frame();
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(1, resolvedCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedMotion_KeepsPulse_AndCrossfades120msWithoutStaggerStretchOrBlur()
    {
        using var host = new SpecialTestHost(width: 440f, height: 600f);
        var cardComp = new ControlledCardHost(initialLoading: true, motionLevel: ArcMotionLevel.Reduced);
        host.Mount(cardComp);
        var card = cardComp.Harness;

        // Opacity pulse still runs under Reduced motion
        for (int i = 0; i < 44; i++) host.AdvanceClock(16);
        Assert.True(card.Region.IsPulsing);
        Assert.InRange(card.Bio.PlaceholderOpacity, 0.54, 0.90);

        // Resolve: all blocks mount on frame 1 together, no blur, no stretch, no shell height spring
        cardComp.SetLoading(false);
        host.Frame();
        host.AdvanceClock(16);

        foreach (var block in card.Blocks)
        {
            Assert.True(block.IsResolved);
        }
        Assert.Null(card.Name.ContentHostElement!.GetStyleOverride("filter"));
        Assert.Equal(70f, card.Name.PlaceholderBox.Width, 1);
        Assert.InRange(card.Name.PlaceholderOpacity, 0.05, 0.95);
        Assert.False(card.Region.IsShellMoving);

        // 8 more frames (>= 120 ms): crossfade complete
        for (int i = 0; i < 8; i++) host.AdvanceClock(16);
        Assert.False(card.Name.PlaceholderVisible);
        Assert.Equal(1.0, card.Name.ContentOpacity, 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void NestedRegions_KeepTheirOwnBlocksIndependently()
    {
        using var host = new SpecialTestHost(width: 400f, height: 300f);
        SkeletonMorph? outer = null;
        SkeletonMorph? inner = null;
        MorphBlock? outerBlock = null;
        MorphBlock? innerBlock = null;

        host.Mount(new SkeletonMorph
        {
            DefaultLoading = true,
            ShowToggle = false,
            MotionLevel = ArcMotionLevel.Off,
            OnReady = r => outer = r,
            Content = new Div
            {
                Class = "flex flex-col gap-2",
                Children =
                [
                    new MorphBlock
                    {
                        SkeletonWidth = 40,
                        OnReady = b => outerBlock = b,
                        Content = new Div { Style = "width:40px;height:12px;" },
                    },
                    new SkeletonMorph
                    {
                        DefaultLoading = true,
                        ShowToggle = false,
                        MotionLevel = ArcMotionLevel.Off,
                        OnReady = r => inner = r,
                        Content = new MorphBlock
                        {
                            SkeletonWidth = 40,
                            OnReady = b => innerBlock = b,
                            Content = new Div { Style = "width:40px;height:12px;" },
                        },
                    },
                ],
            },
        });

        Assert.Same(outer, outerBlock!.Owner);
        Assert.Same(inner, innerBlock!.Owner);
        Assert.Single(outer!.Blocks);
        Assert.Single(inner!.Blocks);

        outer.SetLoading(false);
        host.Frame();
        Assert.True(outerBlock.IsResolved);
        Assert.False(innerBlock.IsResolved);

        inner.SetLoading(false);
        host.Frame();
        Assert.True(innerBlock.IsResolved);
        Assert.Empty(host.Diagnostics);
    }

    // ---- Mandatory 2x Retina Visual Verification Screenshots (Real Font) ----

    [Fact]
    public void SkeletonMorph_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview loaded (Profile + Transfers cards + Reload button)
        RenderVisualShot(
            Path.Combine(ShotDir, "SkeletonMorph_default.png"),
            width: 720f,
            height: 360f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background",
                Style = "padding:24px;gap:20px;",
                Children =
                [
                    new Div
                    {
                        Class = "grid w-full items-start",
                        Style = "max-width:640px;grid-template-columns:1fr 1fr;gap:16px;",
                        Children =
                        [
                            BuildProfileCard(loading: false),
                            BuildTransfersCard(loading: false),
                        ],
                    },
                    BuildReloadButton(busy: false),
                ],
            });

        // 2. Interactive Light state: Left = Loading skeleton breathing state (Profile + Shapes);
        //    Right = Mid-morph resolving state (Profile + Transfers caught mid-stagger with blur sharpen & stretching skeletons!)
        SkeletonMorph? midProfile = null;
        SkeletonMorph? midTransfers = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "SkeletonMorph_interactive.png"),
            width: 760f,
            height: 540f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "grid h-full w-full items-start bg-background",
                Style = "padding:24px;grid-template-columns:1fr 1fr;gap:20px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:12px;",
                        Children =
                        [
                            new UIText("Loading (synchronized breathing pulse)")
                            {
                                Class = "text-xs font-medium text-muted",
                            },
                            BuildProfileCard(loading: true),
                            BuildTransfersCard(loading: true),
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:12px;",
                        Children =
                        [
                            new UIText("Mid-morph (40 ms stagger, 4 px blur sharpen & spring stretch)")
                            {
                                Class = "text-xs font-medium text-muted",
                            },
                            BuildProfileCard(loading: null, defaultLoading: true, onReady: r => midProfile = r),
                            BuildTransfersCard(loading: null, defaultLoading: true, onReady: r => midTransfers = r),
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Advance pulse briefly (~0.6s) so left column is visibly mid-breath
                for (int i = 0; i < 36; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Trigger resolve on the right column, then advance ~192 ms (12 frames) so early blocks are sharpening while later blocks are still morphing/skeletons!
                midProfile?.SetLoading(false);
                midTransfers?.SetLoading(false);
                runFrame();
                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Resolved Profile + Loading Transfers + Shapes Story card (loading -> mid-resolve)
        SkeletonMorph? darkStory = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "SkeletonMorph_dark.png"),
            width: 780f,
            height: 500f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "grid h-full w-full items-start bg-background",
                Style = "padding:24px;grid-template-columns:1fr 1fr;gap:20px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:16px;",
                        Children =
                        [
                            BuildProfileCard(loading: false),
                            BuildTransfersCard(loading: true),
                        ],
                    },
                    BuildStoryCard(loading: null, defaultLoading: true, onReady: r => darkStory = r),
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                darkStory?.SetLoading(false);
                runFrame();
                // Advance 10 frames (~160 ms) so Story picture & heading are sharpening while body & author are mid-morph!
                for (int i = 0; i < 10; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "SkeletonMorph_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SkeletonMorph_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SkeletonMorph_dark.png")));
    }

    // ---- Shared official card builders for visual verification shots ----

    private static Node BuildProfileCard(bool? loading, bool defaultLoading = true, Action<SkeletonMorph>? onReady = null)
    {
        return new SkeletonMorph
        {
            Card = true,
            IsLoading = loading,
            DefaultLoading = defaultLoading,
            ShowToggle = false,
            LoadingLabel = "Loading profile",
            OnReady = onReady,
            Style = "width:100%;",
            Content = new Div
            {
                Class = "flex flex-col",
                Style = "gap:16px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center",
                        Style = "gap:12px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                IsCircle = true,
                                SkeletonWidth = 52,
                                Content = new Div
                                {
                                    Class = "rounded-pill shrink-0",
                                    Style = "width:52px;height:52px;background:linear-gradient(142deg,#6FD3C4 0%,#8E8CF0 55%,#F08BC8 100%);",
                                },
                            },
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Style = "gap:2px;",
                                Children =
                                [
                                    new MorphBlock
                                    {
                                        SkeletonWidth = 124,
                                        Lines = 1,
                                        LineHeight = 20,
                                        Content = new UIText("Lena Ortiz")
                                        {
                                            Class = "font-medium text-foreground",
                                            Style = "font-size:16px;line-height:20px;",
                                        },
                                    },
                                    new MorphBlock
                                    {
                                        SkeletonWidth = 164,
                                        Lines = 1,
                                        LineHeight = 18,
                                        Content = new UIText("Product lead at Fieldnote")
                                        {
                                            Class = "text-secondary",
                                            Style = "font-size:14px;line-height:18px;",
                                        },
                                    },
                                ],
                            },
                        ],
                    },
                    new MorphBlock
                    {
                        Lines = 3,
                        LineHeight = 20,
                        Content = new UIText("Builds quiet interfaces for field teams. Now redesigning the Fieldnote offline sync screens.")
                        {
                            Class = "text-secondary",
                            Style = "font-size:14px;line-height:20px;",
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Style = "gap:8px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                SkeletonWidth = 169,
                                Lines = 1,
                                LineHeight = 20,
                                Content = new Div
                                {
                                    Class = "block text-muted whitespace-nowrap",
                                    Style = "font-size:14px;line-height:20px;font-variant-numeric:tabular-nums;",
                                    Children =
                                    [
                                        new Span("2.9k") { Class = "text-foreground" },
                                        new Span(" followers · "),
                                        new Span("86") { Class = "text-foreground" },
                                        new Span(" posts"),
                                    ],
                                },
                            },
                            new MorphBlock
                            {
                                SkeletonWidth = 90,
                                SkeletonHeight = 36,
                                SkeletonRadius = 18,
                                Content = new UIButton
                                {
                                    Class = "inline-flex items-center justify-center rounded-pill bg-accent text-accent-foreground font-medium",
                                    Style = "height:36px;padding:0 14px;font-size:14px;line-height:20px;min-width:90px;",
                                    Children = [new UIText("Follow")],
                                },
                            },
                        ],
                    },
                ],
            },
        };
    }

    private static Node BuildTransfersCard(bool? loading, bool defaultLoading = true, Action<SkeletonMorph>? onReady = null)
    {
        return new SkeletonMorph
        {
            Card = true,
            IsLoading = loading,
            DefaultLoading = defaultLoading,
            ShowToggle = false,
            LoadingLabel = "Loading transfers",
            OnReady = onReady,
            Style = "width:100%;",
            Content = new Div
            {
                Class = "flex flex-col",
                Style = "gap:16px;",
                Children =
                [
                    new MorphBlock
                    {
                        SkeletonWidth = 100,
                        Lines = 1,
                        LineHeight = 20,
                        Content = new UIText("Next transfers")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size:14px;line-height:20px;",
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "gap:14px;",
                        Children =
                        [
                            TransferRow("linear-gradient(125deg,#F6B26B 0%,#EF6F8E 60%,#A77BE0 100%)", "Priya Raman", "Sent today", "$1,480", false),
                            TransferRow("linear-gradient(225deg,#5BC0EB 0%,#9BE564 55%,#3E8E7E 100%)", "Tomas Lind", "Sent Oct 3", "$720", false),
                            TransferRow("linear-gradient(135deg,#C3A6F2 0%,#56D6E0 50%,#F28C6B 100%)", "Ava Mercer", "Scheduled Oct 12", "$2,350", true),
                        ],
                    },
                ],
            },
        };
    }

    private static Node TransferRow(string gradient, string name, string note, string amount, bool noteAccent)
    {
        return new Div
        {
            Class = "flex items-center w-full",
            Style = "gap:12px;height:36px;",
            Children =
            [
                new MorphBlock
                {
                    IsCircle = true,
                    SkeletonWidth = 36,
                    Content = new Div
                    {
                        Class = "rounded-pill shrink-0",
                        Style = $"width:36px;height:36px;background:{gradient};",
                    },
                },
                new Div
                {
                    Class = "flex flex-1 flex-col min-w-0",
                    Style = "gap:2px;",
                    Children =
                    [
                        new MorphBlock
                        {
                            SkeletonWidth = 104,
                            Lines = 1,
                            LineHeight = 18,
                            Content = new UIText(name)
                            {
                                Class = "font-medium text-foreground",
                                Style = "font-size:14px;line-height:18px;",
                            },
                        },
                        new MorphBlock
                        {
                            SkeletonWidth = 76,
                            Lines = 1,
                            LineHeight = 16,
                            Content = new UIText(note)
                            {
                                Class = noteAccent ? "text-accent" : "text-muted",
                                Style = "font-size:12px;line-height:16px;",
                            },
                        },
                    ],
                },
                new MorphBlock
                {
                    SkeletonWidth = 44,
                    Lines = 1,
                    LineHeight = 18,
                    Class = "shrink-0",
                    Content = new UIText(amount)
                    {
                        Class = "text-foreground text-right",
                        Style = "font-size:14px;line-height:18px;font-variant-numeric:tabular-nums;",
                    },
                },
            ],
        };
    }

    private static Node BuildStoryCard(bool? loading, bool defaultLoading = true, Action<SkeletonMorph>? onReady = null)
    {
        return new SkeletonMorph
        {
            Card = true,
            IsLoading = loading,
            DefaultLoading = defaultLoading,
            ShowToggle = false,
            LoadingLabel = "Loading story",
            OnReady = onReady,
            Style = "width:100%;",
            Content = new Div
            {
                Class = "flex flex-col",
                Style = "gap:14px;",
                Children =
                [
                    new MorphBlock
                    {
                        SkeletonHeight = 140,
                        SkeletonRadius = 14,
                        Content = new Div
                        {
                            Style = "width:100%;height:140px;border-radius:14px;background:linear-gradient(135deg,#9FD8CB 0%,#5E9BB8 60%,#2F4B7C 100%);",
                        },
                    },
                    new MorphBlock
                    {
                        Lines = 2,
                        LineHeight = 24,
                        Content = new UIText("A slow morning on the tidal flats, mapped by hand")
                        {
                            Class = "font-medium text-foreground",
                            Style = "font-size:18px;line-height:24px;",
                        },
                    },
                    new MorphBlock
                    {
                        SkeletonWidthRatio = 0.6,
                        Lines = 1,
                        LineHeight = 16,
                        Content = new UIText("Field notes · 6 min read")
                        {
                            Class = "text-muted",
                            Style = "font-size:12px;line-height:16px;",
                        },
                    },
                    new MorphBlock
                    {
                        Lines = 3,
                        LineHeight = 20,
                        Content = new UIText("Low water leaves a mile of sand and shallow channels. A pencil, a compass and an hour are enough to draw them before the tide turns.")
                        {
                            Class = "text-secondary",
                            Style = "font-size:14px;line-height:20px;",
                        },
                    },
                    new Div
                    {
                        Class = "flex items-center",
                        Style = "gap:10px;",
                        Children =
                        [
                            new MorphBlock
                            {
                                IsCircle = true,
                                SkeletonWidth = 28,
                                Content = new Div
                                {
                                    Class = "inline-flex items-center justify-center rounded-pill shrink-0",
                                    Style = "width:28px;height:28px;background:#E8B04B;",
                                    Children =
                                    [
                                        new UIText("RN")
                                        {
                                            Class = "font-medium",
                                            Style = "font-size:11px;line-height:14px;color:#3B2A08;",
                                        },
                                    ],
                                },
                            },
                            new MorphBlock
                            {
                                SkeletonWidth = 90,
                                Lines = 1,
                                LineHeight = 18,
                                Content = new UIText("Rosa Nakamura")
                                {
                                    Class = "text-foreground",
                                    Style = "font-size:13px;line-height:18px;",
                                },
                            },
                        ],
                    },
                ],
            },
        };
    }

    private static Node BuildReloadButton(bool busy)
    {
        var icon = new AwAUI.UI.Svg(ArcIcons.RotateCw) { Class = "size-4 shrink-0 pointer-events-none" };
        icon.Attributes["aria-hidden"] = "true";
        return new Div
        {
            Style = busy ? "opacity:0.5;" : null,
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    Children =
                    [
                        new Div
                        {
                            Class = "inline-flex items-center",
                            Style = "gap:8px;",
                            Children = [icon, new UIText("Reload")],
                        },
                    ],
                },
            ],
        };
    }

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
