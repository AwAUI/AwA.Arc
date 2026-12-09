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
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="VoiceRecorder"/>, <see cref="VoiceRecorderPeaks"/>, <see cref="VoiceRecorderClock"/>,
/// <see cref="VoiceRecorderMotion"/>, <see cref="VoiceRecorderBarsPainter"/>, and <see cref="VoiceRecorderLiveWavePainter"/>,
/// plus 2x Retina real-font PNG visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class VoiceRecorderFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void VoiceRecorderPeaks_Clock_Motion_AndPainters_MatchOfficialArcMath()
    {
        // BarCount: 14 + 1.3*s clamped to [18, 36]
        Assert.Equal(18, VoiceRecorderPeaks.BarCount(0));
        Assert.Equal(22, VoiceRecorderPeaks.BarCount(6));
        Assert.Equal(32, VoiceRecorderPeaks.BarCount(14));
        Assert.Equal(36, VoiceRecorderPeaks.BarCount(17));
        Assert.Equal(36, VoiceRecorderPeaks.BarCount(60));

        // SampleCount: 90ms intervals -> 3.5s = 39 samples
        Assert.Equal(0, VoiceRecorderPeaks.SampleCount(0));
        Assert.Equal(39, VoiceRecorderPeaks.SampleCount(3.5));

        // Deterministic Mulberry32 voice levels: same seed gives identical voice, quantized 0.12..0.98
        double[] takeA = VoiceRecorderPeaks.Levels(4, 10.0);
        double[] takeB = VoiceRecorderPeaks.Levels(4, 10.0);
        Assert.Equal(takeA.Length, VoiceRecorderPeaks.SampleCount(10.0));
        Assert.Equal(takeA, takeB);
        double maxLevel = 0.0;
        for (int i = 0; i < takeA.Length; i++)
        {
            Assert.InRange(takeA[i], VoiceRecorderPeaks.Silence, VoiceRecorderPeaks.Loudest);
            maxLevel = Math.Max(maxLevel, takeA[i]);
        }
        Assert.True(maxLevel > 0.45, $"Expected speech phrase peaks > 0.45, got {maxLevel:F2}");
        // First ~1 second begins quiet
        Assert.Equal(VoiceRecorderPeaks.Silence, takeA[0], precision: 6);

        // Resample picks loudest in each stretch and fills silence for empty input
        double[] emptyResampled = VoiceRecorderPeaks.Resample(Array.Empty<double>(), 10);
        Assert.Equal(10, emptyResampled.Length);
        Assert.All(emptyResampled, v => Assert.Equal(VoiceRecorderPeaks.Silence, v, precision: 6));

        double[] resampled = VoiceRecorderPeaks.Resample([0.12, 0.90, 0.20, 0.60], 2);
        Assert.Equal([0.90, 0.60], resampled);

        // Clock formatting: floor-rounded m:ss and m:ss.d
        Assert.Equal("0:00", VoiceRecorderClock.Format(0));
        Assert.Equal("0:03", VoiceRecorderClock.Format(3.5));
        Assert.Equal("1:00", VoiceRecorderClock.Format(60.0));
        Assert.Equal("0:02.6", VoiceRecorderClock.FormatTenths(2.68));
        Assert.Equal("0:00.0", VoiceRecorderClock.FormatTenths(0.0));

        // Breathing dot opacity: 1 -> 0.35 -> 1 over 1.2s
        Assert.Equal(1.0, VoiceRecorderMotion.DotOpacity(0.0), precision: 6);
        Assert.Equal(0.35, VoiceRecorderMotion.DotOpacity(0.6), precision: 6);
        Assert.Equal(1.0, VoiceRecorderMotion.DotOpacity(1.2), precision: 6);

        // Bars Fit: bubble squeezes bars; flexible review reduces count below 1.5px instead of clipping
        var (bCount, bBar, _) = VoiceRecorderBarsPainter.Fit(32, 160, flexible: false);
        Assert.Equal(32, bCount);
        Assert.InRange(bBar, 2.99, 3.01);

        var (narrowCount, narrowBar, narrowExtent) = VoiceRecorderBarsPainter.Fit(40, 90, flexible: true);
        Assert.True(narrowCount < 40, $"Expected narrow review to drop bar count below 40, got {narrowCount}");
        Assert.Equal(VoiceRecorderBarsPainter.MinFlexibleBar, narrowBar, precision: 6);
        Assert.True(narrowExtent <= 90.001);

        // LiveWave: smooth 55.56 px/s travel & 110ms linear growth after 17ms delay vs stepped Reduced mode
        double xSmooth0 = VoiceRecorderLiveWavePainter.CentreX(0, 0.0, 200, smooth: true, newest: 0);
        double xSmooth1 = VoiceRecorderLiveWavePainter.CentreX(0, 0.09, 200, smooth: true, newest: 1);
        Assert.Equal(5.0, xSmooth0 - xSmooth1, precision: 6);

        double xStep = VoiceRecorderLiveWavePainter.CentreX(0, 0.045, 200, smooth: false, newest: 1);
        Assert.Equal(200 - 1.5 - 5.0, xStep, precision: 6);

        Assert.Equal(3.0, VoiceRecorderLiveWavePainter.GrownHeight(20.0, 0.01, smooth: true), precision: 6);
        Assert.InRange(VoiceRecorderLiveWavePainter.GrownHeight(20.0, 0.017 + 0.055, smooth: true), 11.4, 11.6);
        Assert.Equal(20.0, VoiceRecorderLiveWavePainter.GrownHeight(20.0, 0.2, smooth: true), precision: 6);
        Assert.Equal(20.0, VoiceRecorderLiveWavePainter.GrownHeight(20.0, 0.0, smooth: false), precision: 6);

        // Left-quarter alpha fade to 25%
        Assert.Equal(0.25, VoiceRecorderLiveWavePainter.Alpha(0, 200), precision: 6);
        Assert.Equal(0.5, VoiceRecorderLiveWavePainter.Alpha(25, 200), precision: 6);
        Assert.Equal(1.0, VoiceRecorderLiveWavePainter.Alpha(60, 200), precision: 6);

        // Samples thread matches official 32 / 22 / 26 bar counts & LongThread generates 12 messages
        var thread = VoiceRecorderSamples.Thread();
        Assert.Equal(3, thread.Count);
        Assert.Equal(32, thread[0].Peaks.Count);
        Assert.Equal(22, thread[1].Peaks.Count);
        Assert.Equal(26, thread[2].Peaks.Count);
        Assert.True(thread[0].IsIncoming);
        Assert.False(thread[1].IsIncoming);
        Assert.True(thread[2].IsIncoming);

        var longThread = VoiceRecorderSamples.LongThread();
        Assert.Equal(12, longThread.Count);
    }

    [Fact]
    public void VoiceRecorder_StateMachine_Scrubbing_Escape_MaxDuration_AndZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 520f, height: 500f);
        VoiceRecorder? recorder = null;
        var phases = new List<VoiceRecorderPhase>();
        VoiceRecorderMessage? sent = null;
        VoiceRecorderMessage? cancelled = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6 bg-background",
            Children =
            [
                new VoiceRecorder
                {
                    MaxDuration = TimeSpan.FromSeconds(5),
                    SentMeta = "Sent just now",
                    Style = "max-width:416px;height:408px;",
                    OnReady = r => recorder = r,
                    OnPhaseChanged = phases.Add,
                    OnMessageSent = m => sent = m,
                    OnCancelled = m => cancelled = m,
                },
            ],
        });

        Assert.NotNull(recorder);
        var composerBefore = host.FindBySlot("arc-voice-recorder-composer") as DrawingSurfaceElement;
        var bubbleWavesBefore = host.FindAllBySlot("arc-voice-recorder-bubble-wave");
        Assert.NotNull(composerBefore);
        Assert.Equal(3, bubbleWavesBefore.Count);

        // 1. Single-playback exclusion + bubble seeking with zero DOM rebuilds
        recorder!.PlayMessage("fence-1");
        Assert.Equal("fence-1", recorder.PlayingMessageId);
        for (int i = 0; i < 15; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(recorder.MessagePosition("fence-1") > 0.2);

        // Starting another bubble pauses fence-1
        recorder.PlayMessage("fence-2");
        Assert.Equal("fence-2", recorder.PlayingMessageId);

        // Pointer drag scrubbing across fence-2 waveform
        var wave2 = bubbleWavesBefore[1];
        var w2Rect = wave2.GetBoundingClientRect();
        host.PointerDown(new Point(w2Rect.Left + 24f, w2Rect.Center.Y));
        host.PointerMove(new Point(w2Rect.Left + w2Rect.Width * 0.55f, w2Rect.Center.Y));
        host.PointerUp(new Point(w2Rect.Left + w2Rect.Width * 0.55f, w2Rect.Center.Y));
        Assert.True(recorder.MessagePosition("fence-2") > 1.5, $"Expected scrubbed position > 1.5s, got {recorder.MessagePosition("fence-2"):F2}");

        // Zero DOM rebuilds during playback & scrubbing!
        Assert.Same(composerBefore, host.FindBySlot("arc-voice-recorder-composer"));

        // 2. Start Recording pauses active bubble, starts morph + live sampling + breathing dot
        host.Click(host.FindBySlot("arc-voice-recorder-record")!);
        Assert.Equal(VoiceRecorderPhase.Recording, recorder.Phase);
        Assert.Null(recorder.PlayingMessageId);
        Assert.True(recorder.IsMorphing);

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(recorder.Elapsed.TotalSeconds > 0.5);
        Assert.True(recorder.SampleCount >= 6);
        Assert.InRange(recorder.DotOpacityValue, 0.34, 1.0);
        // Zero DOM rebuilds during recording!
        Assert.Same(composerBefore, host.FindBySlot("arc-voice-recorder-composer"));

        // 3. Escape discards recording and raises OnCancelled
        host.KeyDown(host.FindBySlot("arc-voice-recorder-stop")!, PhysicalKey.Escape, "Escape");
        Assert.Equal(VoiceRecorderPhase.Idle, recorder.Phase);
        Assert.NotNull(cancelled);
        Assert.True(cancelled!.Duration.TotalSeconds > 0.5);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Same(composerBefore, host.FindBySlot("arc-voice-recorder-composer"));

        // 4. MaxDuration auto-stops recording into Review
        recorder.StartRecording();
        for (int i = 0; i < 330; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(VoiceRecorderPhase.Review, recorder.Phase);
        Assert.Equal(5.0, recorder.Elapsed.TotalSeconds, precision: 2);

        // 5. Review playback & pointer drag scrubbing on composer surface
        host.Click(host.FindBySlot("arc-voice-recorder-review-play")!);
        Assert.True(recorder.IsReviewPlaying);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(recorder.ReviewPosition > 0.25);

        var compRect = composerBefore!.GetBoundingClientRect();
        host.PointerDown(new Point(compRect.Left + compRect.Width * 0.45f, compRect.Center.Y));
        host.PointerMove(new Point(compRect.Left + compRect.Width * 0.62f, compRect.Center.Y));
        host.PointerUp(new Point(compRect.Left + compRect.Width * 0.62f, compRect.Center.Y));
        Assert.True(recorder.ReviewPosition > 1.5, $"Expected review scrubbed > 1.5s, got {recorder.ReviewPosition:F2}");
        Assert.Same(composerBefore, host.FindBySlot("arc-voice-recorder-composer"));

        // 6. Send appends message with custom SentMeta & returns to Idle
        host.Click(host.FindBySlot("arc-voice-recorder-send")!);
        Assert.Equal(VoiceRecorderPhase.Idle, recorder.Phase);
        Assert.NotNull(sent);
        Assert.Equal("Sent just now", sent!.Meta);
        Assert.Equal(4, recorder.CurrentMessages.Count);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        // 7. ResetMessages restores original 3 messages
        recorder.ResetMessages(VoiceRecorderSamples.Thread());
        host.Frame();
        Assert.Equal(3, recorder.CurrentMessages.Count);
        Assert.Contains(VoiceRecorderPhase.Recording, phases);
        Assert.Contains(VoiceRecorderPhase.Review, phases);
        Assert.Contains(VoiceRecorderPhase.Idle, phases);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void VoiceRecorder_ReducedAndOffMotion_ComplyStrictly()
    {
        // Reduced motion: mic->capsule does NOT spring-morph, live bars step instead of gliding
        using (var host = new SpecialTestHost(width: 480f, height: 460f))
        {
            VoiceRecorder? recorder = null;
            host.Mount(new VoiceRecorder
            {
                MotionLevelOverride = ArcMotionLevel.Reduced,
                Style = "max-width:416px;height:360px;",
                OnReady = r => recorder = r,
            });
            recorder!.StartRecording();
            Assert.False(recorder.IsMorphing);
            host.AdvanceClock(600);
            Assert.InRange(recorder.DotOpacityValue, 0.34, 0.99);
            recorder.Discard();
            Assert.False(recorder.IsMorphing);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: breathing dot stays at opacity 1.0, instant transitions
        using (var host = new SpecialTestHost(width: 480f, height: 460f))
        {
            VoiceRecorder? recorder = null;
            host.Mount(new VoiceRecorder
            {
                MotionLevelOverride = ArcMotionLevel.Off,
                Style = "max-width:416px;height:360px;",
                OnReady = r => recorder = r,
            });
            recorder!.StartRecording();
            Assert.False(recorder.IsMorphing);
            for (int i = 0; i < 40; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.Equal(1.0, recorder.DotOpacityValue, precision: 6);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void VoiceRecorder_VisualVerification_CapturesDefaultInteractiveAndDarkRetinaScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: Official Preview (416×408 card with gradient TN header + 3 bubbles + Idle composer) + Narrow (300×420 Plain phone frame)
        CaptureRetinaShot(
            Path.Combine(ShotDir, "VoiceRecorder_default.png"),
            width: 820f,
            height: 490f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background text-foreground",
                Style = "gap:32px;padding:28px;",
                Children =
                [
                    new VoiceRecorder
                    {
                        Messages = VoiceRecorderSamples.Thread(),
                        Label = VoiceRecorderSamples.ThreadLabel,
                        Header = BuildPreviewHeader(),
                        Style = "width:416px;height:408px;",
                    },
                    new Div
                    {
                        Class = "overflow-hidden border border-border bg-surface",
                        Style = "width:300px;height:420px;border-radius:26px;",
                        Children =
                        [
                            new VoiceRecorder
                            {
                                Messages = VoiceRecorderSamples.Thread(),
                                Variant = VoiceRecorderVariant.Plain,
                                Label = VoiceRecorderSamples.ThreadLabel,
                                Class = "h-full",
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light Mode: Left = Live Recording mid-take (breathing rose dot, 0:03.6 tenths timer, scrolling wave, Discard/Stop)
        //                            Right = Review mid-playback (40-bar scrubbed dual-tone wave, Pause button, Send button) + scrubbed playing bubble!
        VoiceRecorder? recLeft = null;
        VoiceRecorder? recRight = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "VoiceRecorder_interactive.png"),
            width: 900f,
            height: 490f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background text-foreground",
                Style = "gap:28px;padding:28px;",
                Children =
                [
                    new VoiceRecorder
                    {
                        Messages = VoiceRecorderSamples.Thread(),
                        Label = VoiceRecorderSamples.ThreadLabel,
                        Header = BuildPreviewHeader(),
                        Style = "width:416px;height:408px;",
                        OnReady = r => recLeft = r,
                    },
                    new VoiceRecorder
                    {
                        Messages = VoiceRecorderSamples.Thread(),
                        Label = VoiceRecorderSamples.ThreadLabel,
                        Header = BuildPreviewHeader(),
                        Style = "width:416px;height:408px;",
                        OnReady = r => recRight = r,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                Assert.NotNull(recLeft);
                Assert.NotNull(recRight);

                // Left: record ~3.6 seconds so speech phrases scroll across the live tape with vibrant rose dot!
                recLeft!.StartRecording();
                recRight!.StartRecording();
                for (int i = 0; i < 190; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                // Stop right into Review after ~3.0s, advance 35 frames so Discard/Send/ReviewPlay settle cleanly!
                recRight.StopRecording();
                for (int i = 0; i < 35; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                recRight.SeekReview(0.55);
                recRight.ToggleReviewPlayback();
                recRight.SeekMessage("fence-1", 0.44);
                recRight.SeekMessage("fence-2", 0.65);
                runFrames();
            });

        // 3. Dark Mode: Left = Active Recording in Dark Theme; Right = Active Review + played own & incoming bubbles in Dark Theme
        VoiceRecorder? darkLeft = null;
        VoiceRecorder? darkRight = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "VoiceRecorder_dark.png"),
            width: 900f,
            height: 490f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full h-full items-center justify-center bg-background text-foreground",
                Style = "gap:28px;padding:28px;",
                Children =
                [
                    new VoiceRecorder
                    {
                        Messages = VoiceRecorderSamples.Thread(),
                        Label = VoiceRecorderSamples.ThreadLabel,
                        Header = BuildPreviewHeader(),
                        Style = "width:416px;height:408px;",
                        OnReady = r => darkLeft = r,
                    },
                    new VoiceRecorder
                    {
                        Messages = VoiceRecorderSamples.Thread(),
                        Label = VoiceRecorderSamples.ThreadLabel,
                        Header = BuildPreviewHeader(),
                        Style = "width:416px;height:408px;",
                        OnReady = r => darkRight = r,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                Assert.NotNull(darkLeft);
                Assert.NotNull(darkRight);

                darkLeft!.StartRecording();
                darkRight!.StartRecording();
                for (int i = 0; i < 210; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                darkRight.StopRecording();
                for (int i = 0; i < 35; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                darkRight.SeekReview(0.48);
                darkRight.PlayMessage("fence-2");
                darkRight.SeekMessage("fence-2", 0.58);
                darkLeft.SeekMessage("fence-1", 0.35);
                runFrames();
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "VoiceRecorder_default.png")).Length > 8000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "VoiceRecorder_interactive.png")).Length > 8000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "VoiceRecorder_dark.png")).Length > 8000);

        ArcThemeManager.Apply(ArcThemeState.Default);
    }

    private static Node BuildPreviewHeader() => new Div
    {
        Class = "flex items-center w-full",
        Style = "gap:10px;",
        Children =
        [
            new Div
            {
                Class = "flex shrink-0 items-center justify-center rounded-pill overflow-hidden",
                Style = "width:36px;height:36px;background:linear-gradient(135deg,#4FD1A5 0%,#F6C453 50%,#D9468F 100%);",
                Children =
                [
                    new UIText("TN")
                    {
                        Class = "font-semibold select-none",
                        Style = "font-size:13px;color:#ffffff;",
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-col flex-1 min-w-0",
                Children =
                [
                    new UIText(VoiceRecorderSamples.ContactName)
                    {
                        Class = "truncate font-medium text-foreground",
                        Style = "font-size:14px;",
                    },
                    new UIText(VoiceRecorderSamples.Topic)
                    {
                        Class = "truncate text-muted",
                        Style = "font-size:12px;",
                    },
                ],
            },
            new UIButton
            {
                AriaLabel = "Reset thread",
                Class = "inline-flex shrink-0 items-center justify-center rounded-pill bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                Style = "width:36px;height:36px;padding:0;",
                Children = [new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-4 pointer-events-none" }],
            },
        ],
    };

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
