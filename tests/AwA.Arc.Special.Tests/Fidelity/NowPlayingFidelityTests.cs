using System;
using System.Collections.Generic;
using System.IO;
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

/// <summary>
/// 1:1 Fidelity tests for <see cref="NowPlaying"/>, <see cref="NowPlayingLevels"/>, <see cref="NowPlayingLayout"/>,
/// <see cref="NowPlayingPeaks"/>, <see cref="NowPlayingPull"/>, <see cref="NowPlayingClock"/>, and procedural
/// cover art scenes, plus 2x Retina real-font PNG visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class NowPlayingFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void NowPlayingMath_LayoutPeaksClockPullAndLevels_MatchOfficialArcExactSpec()
    {
        // 1. Exact layout geometry at default 336 px width (non-compact)
        var layout = NowPlayingLayout.Compute(336, compact: false);
        Assert.Equal(336.0, layout.ShellWidth, precision: 6);
        Assert.Equal(64.0, layout.MiniHeight, precision: 6);
        Assert.Equal(410.8, layout.FullHeight, precision: 4);
        Assert.Equal(new Rect(10f, 10f, 44f, 44f), layout.MiniArt);
        Assert.Equal(new Rect(12f, 11f, 310f, 192f), layout.FullArt);
        Assert.Equal(new Rect(278f, 21f, 34f, 34f), layout.Collapse);
        Assert.Equal(new Rect(234f, 12f, 40f, 40f), layout.MiniPlay);
        Assert.Equal(new Rect(284f, 12f, 40f, 40f), layout.MiniNext);
        Assert.Equal(new Rect(16f, 273f, 302f, 36f), layout.Wave);
        Assert.Equal(141f, layout.FullPlay.X, precision: 3);
        Assert.Equal(52f, layout.FullPlay.Width, precision: 3);
        Assert.Equal(44f, layout.Previous.Width, precision: 3);
        Assert.Equal(44f, layout.FullNext.Width, precision: 3);
        Assert.Equal(22.0, NowPlayingLayout.RadiusAt(0.0), precision: 6);
        Assert.Equal(30.0, NowPlayingLayout.RadiusAt(1.0), precision: 6);
        Assert.Equal(12.0, NowPlayingLayout.ArtRadiusAt(0.0), precision: 6);
        Assert.Equal(20.0, NowPlayingLayout.ArtRadiusAt(1.0), precision: 6);

        // Compact layout drops MiniNext and shifts MiniPlay to right edge
        var compact = NowPlayingLayout.Compute(336, compact: true);
        Assert.Equal(default, compact.MiniNext);
        Assert.Equal(284f, compact.MiniPlay.X, precision: 3);

        // Narrow 280 px column keeps shell width at 280 and full artwork height at 192
        var narrow = NowPlayingLayout.Compute(NowPlayingLayout.ShellWidthFor(280), compact: false);
        Assert.Equal(280.0, narrow.ShellWidth, precision: 6);
        Assert.Equal(254f, narrow.FullArt.Width, precision: 3);
        Assert.Equal(192f, narrow.FullArt.Height, precision: 3);

        // 2. Deterministic FNV-1a + mulberry32 waveform peaks (54 bars in [0.16, 0.98])
        double[] peaksA = NowPlayingPeaks.Generate("low-orbit");
        double[] peaksB = NowPlayingPeaks.Generate("low-orbit");
        Assert.Equal(54, peaksA.Length);
        for (int i = 0; i < peaksA.Length; i++)
        {
            Assert.Equal(peaksA[i], peaksB[i], precision: 12);
            Assert.InRange(peaksA[i], 0.16, 0.98);
        }
        // Soft-ended envelope: average middle peaks exceed average outer edge peaks
        double edgeAvg = (peaksA[0] + peaksA[1] + peaksA[^2] + peaksA[^1]) / 4.0;
        double midAvg = (peaksA[25] + peaksA[26] + peaksA[27] + peaksA[28]) / 4.0;
        Assert.True(midAvg > edgeAvg, $"Expected fuller waveform middle ({midAvg:F3}) than ends ({edgeAvg:F3})");

        // Resampling linearly interpolates custom peaks
        double[] resampled = NowPlayingPeaks.Resample([0.0, 1.0], 5);
        Assert.Equal(0.0, resampled[0], precision: 6);
        Assert.Equal(0.5, resampled[2], precision: 6);
        Assert.Equal(1.0, resampled[4], precision: 6);

        // 3. Time formatting (m:ss + U+2212 minus)
        Assert.Equal("0:00", NowPlayingFormat.Elapsed(0));
        Assert.Equal("3:26", NowPlayingFormat.Elapsed(206.9));
        Assert.Equal("\u22122:44", NowPlayingFormat.Remaining(42, 206, "\u2212"));
        Assert.Equal("1:07 of 3:51", NowPlayingFormat.ValueText(67, 231, "{0} of {1}"));

        // 4. Pull-to-collapse physics
        Assert.Equal(60.0, NowPlayingPull.Offset(100.0), precision: 6);
        double up = NowPlayingPull.Offset(-100.0);
        Assert.True(up < 0.0 && up > -40.0, $"Expected rubber-band upward pull in (-40, 0), got {up}");
        Assert.True(NowPlayingPull.ShouldClose(71.0, 0.0));
        Assert.True(NowPlayingPull.ShouldClose(10.0, 600.0));
        Assert.False(NowPlayingPull.ShouldClose(40.0, 100.0));
        Assert.False(NowPlayingPull.ShouldClose(-10.0, 800.0));

        // 5. Clock freeze & end detection
        var clock = new NowPlayingClock();
        clock.Load(10.0);
        Assert.False(clock.Advance(4.0));
        Assert.Equal(4.0, clock.Position, precision: 6);
        clock.IsFrozen = true;
        Assert.False(clock.Advance(5.0));
        Assert.False(clock.Correct(8.0));
        Assert.Equal(4.0, clock.Position, precision: 6);
        clock.IsFrozen = false;
        Assert.True(clock.Correct(9.5));
        Assert.True(clock.Advance(1.0));
        Assert.Equal(10.0, clock.Position, precision: 6);

        // 6. Levels bar math: resting, dancing, reduced motion
        var levels = new NowPlayingLevelsModel();
        levels.Sync(playing: false, ArcMotionLevel.Full, animate: false);
        Assert.Equal(0.30, levels.Scales[0], precision: 6);
        Assert.Equal(0.60, levels.Scales[1], precision: 6);
        Assert.Equal(0.42, levels.Scales[2], precision: 6);
        Assert.Equal(0.55, levels.DrawOpacity, precision: 6);

        levels.Sync(playing: true, ArcMotionLevel.Reduced, animate: false);
        Assert.Equal(0.70, levels.Scales[0], precision: 6);
        Assert.Equal(1.00, levels.Scales[1], precision: 6);
        Assert.Equal(0.70, levels.Scales[2], precision: 6);
        Assert.Equal(1.0, levels.DrawOpacity, precision: 6);
        Assert.False(levels.IsDancing);

        // Full dance spans 0.25..1.0
        Assert.Equal(0.25, NowPlayingLevelsModel.DanceScale(0, 0.0), precision: 6);
        Assert.Equal(1.00, NowPlayingLevelsModel.DanceScale(0, 0.9), precision: 6);
        Assert.Equal(0.25, NowPlayingLevelsModel.DanceScale(0, 1.8), precision: 6);
    }

    [Fact]
    public void NowPlaying_MorphScrubPullKeyboardRestartAndZeroDomRebuild_WorkCleanly()
    {
        using var host = new SpecialTestHost(width: 640f, height: 560f);
        NowPlaying? player = null;
        NowPlayingSeekEventArgs? lastSeek = null;
        NowPlayingIndexChangedEventArgs? lastIndex = null;
        bool? lastExpanded = null;

        host.Mount(new Div
        {
            Class = "flex w-full h-full items-center justify-center bg-background",
            Children =
            [
                new NowPlaying
                {
                    OnReady = p => player = p,
                    OnSeekRequested = e => lastSeek = e,
                    OnIndexChangedDetail = e => lastIndex = e,
                    OnExpandedChanged = x => lastExpanded = x,
                },
            ],
        });

        Assert.NotNull(player);
        Assert.Equal(64.0, player!.ShellHeight, precision: 2);
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 4);

        // Expand from mini bar -> spring morph toward 410.8 px with zero DrawingSurfaceElement rebuilds
        host.Click(host.FindBySlot("arc-now-playing-toggle")!);
        Assert.True(lastExpanded);
        for (int i = 0; i < 12; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(player.ShellHeight > 180.0 && player.ShellHeight < 420.0, $"Expected mid-morph height, got {player.ShellHeight:F1}");

        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(player.ShellHeight, 409.5, 412.0);
        var surfacesAfterMorph = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfterMorph.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfterMorph[i]);
        }

        // Waveform scrub: pointer down freezes clock + stretches to 1.18x, drag moves live, release commits Drag seek
        var waveEl = host.FindBySlot("arc-now-playing-waveform")!;
        var waveRect = waveEl.GetBoundingClientRect();
        host.PointerDown(new Point(waveRect.Left + waveRect.Width * 0.25f, waveRect.Center.Y));
        Assert.True(player.IsScrubbing);
        Assert.True(player.Clock.IsFrozen);
        for (int i = 0; i < 15; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(player.WaveStretch > 1.12, $"Expected waveform scrub stretch near 1.18, got {player.WaveStretch:F3}");

        host.PointerMove(new Point(waveRect.Left + waveRect.Width * 0.50f, waveRect.Center.Y));
        Assert.InRange(player.Position.TotalSeconds, 98.0, 108.0);

        host.PointerUp(new Point(waveRect.Left + waveRect.Width * 0.50f, waveRect.Center.Y));
        Assert.False(player.IsScrubbing);
        Assert.NotNull(lastSeek);
        Assert.Equal(NowPlayingSeekReason.Drag, lastSeek!.Reason);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(player.WaveStretch, 0.99, 1.02);

        // Keyboard seek: ArrowRight (+5s), PageUp (+30s), Home (0s)
        double beforeKey = player.Position.TotalSeconds;
        host.KeyDown(waveEl, "ArrowRight");
        Assert.Equal(NowPlayingSeekReason.Keyboard, lastSeek.Reason);
        Assert.InRange(player.Position.TotalSeconds, beforeKey + 4.5, beforeKey + 5.5);

        host.KeyDown(waveEl, "PageUp");
        Assert.InRange(player.Position.TotalSeconds, beforeKey + 34.5, beforeKey + 35.5);

        // Previous past 3s RestartThreshold -> restarts with Restart reason + smooth glide
        player.Previous();
        Assert.Equal(NowPlayingSeekReason.Restart, lastSeek.Reason);
        Assert.Equal(TimeSpan.Zero, lastSeek.Position);
        Assert.Equal(0.0, player.Clock.Position, precision: 3);
        Assert.True(player.DisplayedSeconds > 5.0, "Expected smooth restart playhead glide starting from previous position");
        for (int i = 0; i < 50; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(player.DisplayedSeconds, 0.0, 0.5);

        // Previous at 0s -> skips backward wrapping to last track (index 4)
        player.Previous();
        Assert.NotNull(lastIndex);
        Assert.Equal(4, lastIndex!.NewIndex);
        Assert.Equal(NowPlayingSkipDirection.Backward, lastIndex.Direction);
        Assert.Equal(NowPlayingIndexChangeReason.Skip, lastIndex.Reason);

        // Pull-to-collapse on full artwork (> 70px offset closes player)
        var artEl = host.FindBySlot("arc-now-playing-artwork")!;
        var artRect = artEl.GetBoundingClientRect();
        var pullStart = new Point(artRect.Center.X, artRect.Center.Y);
        host.PointerDown(pullStart);
        host.AdvanceClock(16);
        host.PointerMove(new Point(pullStart.X, pullStart.Y + 140f)); // offset = 0.6 * 140 = 84 > 70
        Assert.True(player.PullOffset > 70.0, $"Expected PullOffset > 70, got {player.PullOffset:F1}");
        host.PointerUp(new Point(pullStart.X, pullStart.Y + 140f));
        Assert.False(lastExpanded);
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(player.ShellHeight, 63.0, 65.0);
        Assert.InRange(Math.Abs(player.PullOffset), 0.0, 0.5);

        // Expand again and collapse with Escape key
        player.Expand();
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(lastExpanded);
        host.KeyDown(host.FindBySlot("arc-now-playing-waveform"), "Escape");
        Assert.False(lastExpanded);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void NowPlaying_ReducedMotion_AndStandaloneLevels_BehaveFaithfully()
    {
        using var host = new SpecialTestHost(width: 480f, height: 520f);
        NowPlaying? player = null;

        host.Mount(new Div
        {
            Class = "flex flex-col items-center gap-4 p-4 bg-background",
            Children =
            [
                new NowPlaying
                {
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    DefaultIsPlaying = true,
                    OnReady = p => player = p,
                },
                new NowPlayingLevels
                {
                    IsPlaying = true,
                },
            ],
        });

        Assert.NotNull(player);
        Assert.False(player!.LevelsModel.IsDancing);
        Assert.Equal(0.7, player.LevelsModel.Scales[0], precision: 4);
        Assert.Equal(1.0, player.LevelsModel.Scales[1], precision: 4);
        Assert.Equal(0.7, player.LevelsModel.Scales[2], precision: 4);

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        player.Expand();
        // 160 ms reduced tween should complete within ~12 frames
        for (int i = 0; i < 14; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(player.ShellHeight, 409.5, 412.0);
        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void NowPlaying_VisualVerification_CapturesDefaultInteractiveAndDarkRetinaScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: Official Mini bar (Low Orbit) + Official Full player (Paper, lanterns) + Narrow 280px & Levels
        CaptureRetinaShot(
            Path.Combine(ShotDir, "NowPlaying_default.png"),
            width: 820f,
            height: 560f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: BuildDefaultShowcase(),
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 6; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 2. Interactive Light Mode: Playing full player scrubbed mid-track (Saltwind Road) + active dancing mini bar (Riverglass) + Facets narrow full player
        CaptureRetinaShot(
            Path.Combine(ShotDir, "NowPlaying_interactive.png"),
            width: 840f,
            height: 580f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: BuildInteractiveShowcase(),
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 22; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Mode: Dark surface, dark floating shadow, crisp dark-glass collapse button, played/unplayed waveform contrast
        CaptureRetinaShot(
            Path.Combine(ShotDir, "NowPlaying_dark.png"),
            width: 820f,
            height: 560f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildDarkShowcase(),
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "NowPlaying_default.png")).Length > 8000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "NowPlaying_interactive.png")).Length > 8000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "NowPlaying_dark.png")).Length > 8000);

        // Restore default theme
        ArcThemeManager.Apply(ArcThemeState.Default);
    }

    // ------------------------------------------------------------------ Visual scene builders

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full h-full items-center justify-center bg-background text-foreground",
        Style = "gap:36px;padding:28px;",
        Children =
        [
            // Left column: Official Preview mini bar + Standalone Levels card + Narrow 280px mini bar
            new Div
            {
                Class = "flex flex-col items-start",
                Style = "gap:26px;width:336px;",
                Children =
                [
                    Labelled("Mini bar (default)", new NowPlaying()),
                    Labelled("Narrow 280 px", new NowPlaying { Width = 280f, DefaultIndex = 1 }),
                    Labelled(
                        "Standalone NowPlayingLevels",
                        new Div
                        {
                            Class = "flex items-center justify-between bg-surface-muted",
                            Style = "width:320px;padding:12px 14px;border-radius:14px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap:2px;",
                                    Children =
                                    [
                                        new UIText("Saltwind Road") { Class = "text-sm font-medium text-foreground" },
                                        new UIText("The Copper Fields") { Class = "text-xs text-secondary" },
                                    ],
                                },
                                new NowPlayingLevels { IsPlaying = true },
                            ],
                        }),
                ],
            },
            // Right column: Official Full player (track 2: Paper, lanterns)
            Labelled(
                "Full player (Paper, lanterns)",
                new NowPlaying
                {
                    DefaultIsExpanded = true,
                    DefaultIndex = 2,
                    CurrentTime = TimeSpan.FromSeconds(68),
                }),
        ],
    };

    private static Node BuildInteractiveShowcase() => new Div
    {
        Class = "flex w-full h-full items-center justify-center bg-background text-foreground",
        Style = "gap:32px;padding:28px;",
        Children =
        [
            // Left: Active playing Full Player scrubbed mid-track (Saltwind Road)
            Labelled(
                "Playing & Scrubbed (Saltwind Road)",
                new NowPlaying
                {
                    DefaultIsExpanded = true,
                    DefaultIndex = 1,
                    DefaultIsPlaying = true,
                    CurrentTime = TimeSpan.FromSeconds(118),
                }),
            // Right column: Active playing Mini Bar (Riverglass) + Narrow Full Player (Steel and fern / Facets)
            new Div
            {
                Class = "flex flex-col items-start",
                Style = "gap:18px;width:336px;",
                Children =
                [
                    Labelled(
                        "Playing Mini Bar (Riverglass)",
                        new NowPlaying
                        {
                            DefaultIndex = 4,
                            DefaultIsPlaying = true,
                            CurrentTime = TimeSpan.FromSeconds(64),
                        }),
                    Labelled(
                        "Narrow 280 px Full (Steel and fern)",
                        new NowPlaying
                        {
                            Width = 280f,
                            DefaultIsExpanded = true,
                            DefaultIndex = 3,
                            DefaultIsPlaying = true,
                            CurrentTime = TimeSpan.FromSeconds(94),
                        }),
                ],
            },
        ],
    };

    private static Node BuildDarkShowcase() => new Div
    {
        Class = "flex w-full h-full items-center justify-center bg-background text-foreground",
        Style = "gap:36px;padding:28px;",
        Children =
        [
            // Left column: Dark Mini Bar (playing) + Dark Reduced Motion Mini Bar + Dark Standalone Levels
            new Div
            {
                Class = "flex flex-col items-start",
                Style = "gap:26px;width:336px;",
                Children =
                [
                    Labelled(
                        "Mini bar · Playing (Low Orbit)",
                        new NowPlaying
                        {
                            DefaultIsPlaying = true,
                            CurrentTime = TimeSpan.FromSeconds(82),
                        }),
                    Labelled(
                        "Mini bar · Reduced Motion (Riverglass)",
                        new NowPlaying
                        {
                            DefaultIndex = 4,
                            DefaultIsPlaying = true,
                            MotionLevelOverride = ArcMotionLevel.Reduced,
                        }),
                    Labelled(
                        "Standalone Levels (Dark)",
                        new Div
                        {
                            Class = "flex items-center justify-between bg-surface-muted",
                            Style = "width:320px;padding:12px 14px;border-radius:14px;",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap:2px;",
                                    Children =
                                    [
                                        new UIText("Low Orbit") { Class = "text-sm font-medium text-foreground" },
                                        new UIText("Mara Quell") { Class = "text-xs text-secondary" },
                                    ],
                                },
                                new NowPlayingLevels { IsPlaying = true },
                            ],
                        }),
                ],
            },
            // Right column: Dark Full Player (Low Orbit, mid-track, playing)
            Labelled(
                "Full player · Dark (Low Orbit)",
                new NowPlaying
                {
                    DefaultIsExpanded = true,
                    DefaultIndex = 0,
                    DefaultIsPlaying = true,
                    CurrentTime = TimeSpan.FromSeconds(96),
                }),
        ],
    };

    private static Node Labelled(string caption, Node content) => new Div
    {
        Class = "flex flex-col items-start",
        Style = "gap:8px;",
        Children =
        [
            new UIText(caption) { Class = "text-xs font-medium text-muted" },
            content,
        ],
    };

    // ------------------------------------------------------------------ Retina Screenshot Helper

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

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
