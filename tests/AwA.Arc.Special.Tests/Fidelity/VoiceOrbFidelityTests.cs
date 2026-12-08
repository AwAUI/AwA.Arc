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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="VoiceOrb"/>, <see cref="VoiceOrbModel"/>, <see cref="VoiceOrbTexture"/>,
/// <see cref="VoiceOrbSimulatedLevels"/>, <see cref="VoiceOrbSession"/>, <see cref="VoiceTranscript"/>, and
/// <see cref="VoiceControls"/>, plus 2x Retina real-font PNG visual verification in Light, Interactive, and Dark themes.
/// </summary>
[Collection("SpecialTheme")]
public sealed class VoiceOrbFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void VoiceOrbModel_SpringsHarmonicsRipplesAndPoseStill_MatchOfficialArcMath()
    {
        var model = new VoiceOrbModel();
        Assert.Equal(VoiceOrbState.Idle, model.State);
        Assert.Equal(0.302, model[VoiceOrbModel.Radius], precision: 6);
        Assert.Equal(5.027, VoiceOrbModel.BreathPeriod, precision: 6);
        Assert.Equal(55.0, VoiceOrbModel.ShapeSpring.Stiffness, precision: 6);
        Assert.Equal(17.0, VoiceOrbModel.ShapeSpring.Damping, precision: 6);

        // Transition Listening -> Thinking: verify shrinking radius, rising band, and velocity preserved when interrupted!
        model.SetState(VoiceOrbState.Listening, muted: false);
        model.Snap();
        model.SetState(VoiceOrbState.Thinking, muted: false);
        for (int i = 0; i < 15; i++)
        {
            model.Step(1.0 / 60.0, rawLevel: 0.0);
        }
        double velBeforeInterrupt = model.VelocityOf(VoiceOrbModel.Radius);
        Assert.True(velBeforeInterrupt < -0.01, $"Expected shrinking velocity toward Thinking, got {velBeforeInterrupt}");
        Assert.True(model.BandStrength > 0.25);

        // Interrupt mid-flight to Speaking: velocity MUST be preserved (not zeroed)
        model.SetState(VoiceOrbState.Speaking, muted: false);
        Assert.Equal(velBeforeInterrupt, model.VelocityOf(VoiceOrbModel.Radius), precision: 8);

        // Step to settle in Speaking (~1.2s) and verify higher lobe variance than Idle
        for (int i = 0; i < 80; i++)
        {
            model.Step(1.0 / 60.0, rawLevel: 0.8);
        }
        double[] speakingRadii = new double[VoiceOrbModel.Points];
        model.Outline(200.0, speakingRadii);
        double speakSpan = RadiusSpan(speakingRadii);

        model.SetState(VoiceOrbState.Idle, muted: false);
        model.Snap();
        double[] idleRadii = new double[VoiceOrbModel.Points];
        model.Outline(200.0, idleRadii);
        double idleSpan = RadiusSpan(idleRadii);
        Assert.True(speakSpan > idleSpan * 1.8, $"Expected Speaking lobes ({speakSpan:F2}) much more organic than Idle ({idleSpan:F2})");

        // Listening ripples: 2 rings born 4 px out, easing out to 19 px while fading
        model.SetState(VoiceOrbState.Listening, muted: false);
        model.Snap();
        model.PoseStill();
        var r0 = model.RippleRing(0, 200.0);
        var r1 = model.RippleRing(1, 200.0);
        Assert.InRange(r0.Offset, 4.0, 19.0);
        Assert.InRange(r1.Offset, 4.0, 19.0);
        Assert.True(r0.Alpha > 0.05);
        Assert.True(r1.Alpha > 0.01);

        // Muted while listening: saturation drops to 0.35, ripples drop to 0
        model.SetState(VoiceOrbState.Listening, muted: true);
        model.Snap();
        Assert.Equal(0.35, model.SaturationFactor, precision: 6);
        Assert.Equal(0.0, model.RippleRing(0, 200.0).Alpha, precision: 6);
    }

    [Fact]
    public void VoiceOrbTexture_OklchDeriveTint2_HaloDecay_AndBandPeak_MatchOfficialArc()
    {
        // Cool blue tint vs warm red-orange tint OKLCH derivation
        var cool = Color.FromRgb(0x2E, 0x6F, 0xE8);
        var cool2 = VoiceOrb.DeriveTint2(cool);
        var (l1, c1, _) = Oklch.FromColor(cool);
        var (l2, c2, _) = Oklch.FromColor(cool2);
        Assert.True(l2 >= 0.67 && l2 > l1, $"Expected lighter Tint2 ({l2:F3} > {l1:F3})");
        Assert.True(c2 < c1, $"Expected softer chroma Tint2 ({c2:F3} < {c1:F3})");

        var warm = Color.FromRgb(0xE0, 0x53, 0x3D);
        var (_, _, hw1) = Oklch.FromColor(warm);
        var (_, _, hw2) = Oklch.FromColor(VoiceOrb.DeriveTint2(warm));
        Assert.True(hw2 > hw1 + 15.0, $"Expected warm hue rotated toward orange/gold: {hw1:F1} -> {hw2:F1}");

        // Halo exponential decay curve (halves every 0.04*size, gone by 0.47*size)
        Assert.InRange(VoiceOrb.HaloAlpha(0.30), 0.080, 0.090);
        Assert.InRange(VoiceOrb.HaloAlpha(0.34), 0.040, 0.055);
        Assert.Equal(0.0, VoiceOrb.HaloAlpha(0.47), precision: 6);

        // Texture renders non-uniform folded marble, bright thinking band at BandAngle, and muted desaturation
        var model = new VoiceOrbModel();
        model.SetState(VoiceOrbState.Thinking, muted: false);
        model.Snap();
        model.PoseStill();

        var tex = new VoiceOrbTexture();
        int side = VoiceOrbTexture.SideFor(208.0);
        Assert.Equal(75, side);
        tex.Ensure(side);

        var palette = new VoiceOrbTexture.Palette(
            Color.FromRgb(0x22, 0x54, 0xC5),
            cool2,
            Oklch.MixOklab(cool2, Color.White, 0.6),
            Color.White,
            0.18,
            0.12,
            0.08);
        tex.Render(model, in palette);

        // Sample rim at BandAngle vs opposite side (BandAngle + PI): band side must be noticeably brighter
        double a = model.BandAngle;
        double bandLuma = SampleTexelLuma(tex, Math.Cos(a) * 0.86, Math.Sin(a) * 0.86);
        double oppLuma = SampleTexelLuma(tex, Math.Cos(a + Math.PI) * 0.86, Math.Sin(a + Math.PI) * 0.86);
        Assert.True(bandLuma > oppLuma + 0.12, $"Expected thinking band brighter than opposite rim ({bandLuma:F3} vs {oppLuma:F3})");

        // Muted listening drains chroma compared to active listening
        model.SetState(VoiceOrbState.Listening, muted: false);
        model.Snap();
        model.PoseStill();
        tex.Render(model, in palette);
        double activeChroma = AverageTexelChroma(tex);

        model.SetState(VoiceOrbState.Listening, muted: true);
        model.Snap();
        model.PoseStill();
        tex.Render(model, in palette);
        double mutedChroma = AverageTexelChroma(tex);
        Assert.True(mutedChroma < activeChroma * 0.5, $"Expected muted chroma < 50% active ({mutedChroma:F3} vs {activeChroma:F3})");
    }

    [Fact]
    public void VoiceOrbSimulatedLevels_Session_AndTranscriptLayout_MatchExactTiming()
    {
        // Simulated levels are deterministic and include syllable pulses + phrase breaths
        var levels = VoiceOrbSimulatedLevels.Default;
        Assert.Equal(0.0, levels.ReadInput(0.0));
        double maxIn = 0.0;
        double maxOut = 0.0;
        for (int i = 1; i <= 120; i++)
        {
            double t = i * 0.05;
            maxIn = Math.Max(maxIn, levels.ReadInput(t));
            maxOut = Math.Max(maxOut, levels.ReadOutput(t));
        }
        Assert.InRange(maxIn, 0.3, 1.0);
        Assert.InRange(maxOut, 0.3, 1.0);
        Assert.Equal(levels.ReadInput(1.23), new VoiceOrbSimulatedLevels(7).ReadInput(1.23), precision: 10);

        // Session timing: Intro -> Start -> Listening -> first word at 900ms -> SendNow -> Thinking -> 1500ms -> Speaking -> AnswerWord -> Interrupt -> End
        var session = new VoiceOrbSession(VoiceOrbSamples.WeekendTrip);
        int answerWords = 0;
        session.AnswerWord += (_, _) => answerWords++;

        Assert.False(session.IsActive);
        Assert.Equal(VoiceOrbState.Idle, session.State);
        Assert.Equal(VoiceTranscriptSpeaker.System, session.Speaker);
        Assert.Equal("Tap the orb and plan a weekend trip.", session.Text);

        session.Tap();
        Assert.True(session.IsActive);
        Assert.Equal(VoiceOrbState.Listening, session.State);
        Assert.Equal("", session.Text);

        session.Advance(TimeSpan.FromMilliseconds(950));
        Assert.Equal("Could", session.Text);

        // Mute pauses conversation progression while elapsed clock keeps ticking
        session.SetMuted(true);
        session.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal("Could", session.Text);
        Assert.True(session.Elapsed.TotalSeconds >= 2.9);
        session.SetMuted(false);

        // Tap while listening -> SendNow -> Thinking
        session.Tap();
        Assert.Equal(VoiceOrbState.Thinking, session.State);
        Assert.True(session.IsComplete);

        // Advance through ThinkDuration (1500ms) + FirstAnswerWordDelay (270ms) -> Speaking with first answer word
        session.Advance(TimeSpan.FromMilliseconds(1800));
        Assert.Equal(VoiceOrbState.Speaking, session.State);
        Assert.True(answerWords >= 1);
        Assert.StartsWith("Booked.", session.Text, StringComparison.Ordinal);

        // Tap while speaking -> Interrupt -> Listening next exchange
        session.Tap();
        Assert.Equal(VoiceOrbState.Listening, session.State);
        Assert.Equal(1, session.ExchangeIndex);

        session.End();
        Assert.False(session.IsActive);
        Assert.Equal(VoiceOrbState.Idle, session.State);
        Assert.StartsWith("Call ended after ", session.Text, StringComparison.Ordinal);

        // Balanced transcript line wrapping keeps line count equal to greedy while narrowing max line width
        double[] widths = [60, 55, 70, 65, 50, 45];
        int[] greedyLines = new int[widths.Length];
        int[] balancedLines = new int[widths.Length];
        int gCount = VoiceTranscriptLayout.Greedy(widths, 8.0, 260.0, greedyLines);
        int bCount = VoiceTranscriptLayout.Balance(widths, 8.0, 260.0, balancedLines);
        Assert.Equal(gCount, bCount);
        Assert.Equal(2, bCount);
        // Balanced should distribute 3+3 instead of greedy 4+2
        Assert.Equal(0, balancedLines[2]);
        Assert.Equal(1, balancedLines[3]);
    }

    [Fact]
    public void VoiceOrb_PureMode_PulseOutput_ReducedMotion_AndVoiceControls_WorkWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        VoiceOrb? orb = null;
        bool started = false;
        bool ended = false;
        bool muted = false;

        host.Mount(new Div
        {
            Class = "flex flex-col items-center gap-4 p-6 bg-background",
            Children =
            [
                new VoiceOrb
                {
                    Size = 200f,
                    State = VoiceOrbState.Speaking,
                    ShowControls = false,
                    ShowTranscript = false,
                    OnReady = o => orb = o,
                },
                new VoiceTranscript
                {
                    Text = "Booked. A table for four at 7:45.",
                    Turn = 1,
                    Speaker = VoiceTranscriptSpeaker.Assistant,
                    IsComplete = true,
                },
                new VoiceControls
                {
                    OnStartRequested = () => started = true,
                    OnEndRequested = () => ended = true,
                    OnMuteChanged = m => muted = m,
                },
            ],
        });

        Assert.NotNull(orb);
        var surfaceBefore = host.FindBySlot("arc-voice-orb-canvas") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);

        // PulseOutput raises envelope sharply with zero DOM rebuilds
        orb!.PulseOutput(0.95);
        for (int i = 0; i < 10; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Same(surfaceBefore, host.FindBySlot("arc-voice-orb-canvas"));
        Assert.True(orb.Model.Envelope > 0.5, $"Expected sharp PulseOutput envelope > 0.5, got {orb.Model.Envelope:F3}");

        // VoiceControls Start -> Mute -> End
        host.Click(host.FindBySlot("arc-voice-controls-start")!);
        Assert.True(started);
        host.AdvanceClock(240);
        host.Click(host.FindBySlot("arc-voice-controls-mute")!);
        Assert.True(muted);
        host.Click(host.FindBySlot("arc-voice-controls-end")!);
        Assert.True(ended);
        Assert.Empty(host.Diagnostics);

        // Reduced motion holds still frame without running timer
        using var reducedHost = new SpecialTestHost(width: 300f, height: 300f);
        VoiceOrb? reducedOrb = null;
        reducedHost.Mount(new VoiceOrb
        {
            Size = 180f,
            State = VoiceOrbState.Listening,
            ShowControls = false,
            ShowTranscript = false,
            MotionLevelOverride = ArcMotionLevel.Reduced,
            OnReady = o => reducedOrb = o,
        });
        Assert.NotNull(reducedOrb);
        Assert.False(reducedOrb!.IsLooping);
        double timeBefore = reducedOrb.Model.Time;
        reducedHost.AdvanceClock(400);
        Assert.Equal(timeBefore, reducedOrb.Model.Time);
        Assert.Empty(reducedHost.Diagnostics);
    }

    [Fact]
    public void VoiceOrb_VisualVerification_CapturesDefaultInteractiveAndDarkRetinaScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: official Preview (Ready + 200px orb + intro caption + Start voice chat pill) + 5 States row
        CaptureRetinaShot(
            Path.Combine(ShotDir, "VoiceOrb_default.png"),
            width: 820f,
            height: 620f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: BuildDefaultShowcase(),
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 2. Interactive Light Mode: active mid-conversation (Speaking + Listening ripples + Thinking band + live caption + live call bar) + Tints row
        CaptureRetinaShot(
            Path.Combine(ShotDir, "VoiceOrb_interactive.png"),
            width: 820f,
            height: 640f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: BuildInteractiveShowcase(),
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 24; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark Mode: active dark session (Thinking + Speaking + 5 States strip) verifying dark specular highlight, rim glow & contrast
        CaptureRetinaShot(
            Path.Combine(ShotDir, "VoiceOrb_dark.png"),
            width: 820f,
            height: 620f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: BuildDarkShowcase(),
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(new FileInfo(Path.Combine(ShotDir, "VoiceOrb_default.png")).Length > 8000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "VoiceOrb_interactive.png")).Length > 8000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "VoiceOrb_dark.png")).Length > 8000);

        // Restore default theme
        ArcThemeManager.Apply(ArcThemeState.Default);
    }

    // ------------------------------------------------------------------ Visual scene builders

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full h-full flex-col items-center justify-center bg-background text-foreground",
        Style = "gap:26px;padding:24px;",
        Children =
        [
            // Official Preview layout (Ready)
            new Div
            {
                Class = "flex flex-col items-center",
                Style = "gap:12px;width:480px;",
                Children =
                [
                    new UIText("Ready") { Class = "text-sm font-medium text-secondary text-center" },
                    new VoiceOrb { Size = 200f, State = VoiceOrbState.Idle, ShowControls = false, ShowTranscript = false },
                    new VoiceTranscript
                    {
                        Text = "Tap the orb and plan a weekend trip.",
                        Turn = 0,
                        Speaker = VoiceTranscriptSpeaker.System,
                        IsComplete = true,
                    },
                    new VoiceControls { IsActive = false },
                    new UIText("This preview simulates a voice. It never opens a microphone.")
                    {
                        Class = "text-xs text-muted text-center",
                    },
                ],
            },
            // Official 5 States row
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "gap:12px;",
                Children =
                [
                    StateTile("Idle", VoiceOrbState.Idle, false, 136f),
                    StateTile("Listening", VoiceOrbState.Listening, false, 136f, inputLevel: 0.65),
                    StateTile("Muted", VoiceOrbState.Listening, true, 136f),
                    StateTile("Thinking", VoiceOrbState.Thinking, false, 136f),
                    StateTile("Speaking", VoiceOrbState.Speaking, false, 136f, outputLevel: 0.72),
                ],
            },
        ],
    };

    private static Node BuildInteractiveShowcase() => new Div
    {
        Class = "flex w-full h-full flex-col items-center justify-center bg-background text-foreground",
        Style = "gap:26px;padding:24px;",
        Children =
        [
            // Active conversation mid-speaking with live transcript and active call bar (Mute + 0:07 + red End)
            new Div
            {
                Class = "flex flex-col items-center",
                Style = "gap:12px;width:480px;",
                Children =
                [
                    new UIText("Speaking") { Class = "text-sm font-medium text-secondary text-center" },
                    new VoiceOrb
                    {
                        Size = 200f,
                        State = VoiceOrbState.Speaking,
                        OutputLevel = 0.78,
                        ShowControls = false,
                        ShowTranscript = false,
                    },
                    new VoiceTranscript
                    {
                        Text = "Booked. A table for four at 7:45, and Priya has the details.",
                        Turn = 2,
                        Speaker = VoiceTranscriptSpeaker.Assistant,
                        IsComplete = false,
                    },
                    new VoiceControls
                    {
                        IsActive = true,
                        IsMuted = false,
                        Elapsed = TimeSpan.FromSeconds(7),
                    },
                ],
            },
            // Official 4 Tints row (Accent, Tint, Tint + Tint2, Warm tint)
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "gap:18px;",
                Children =
                [
                    TintTile("Accent", VoiceOrbState.Listening, null, null, 156f),
                    TintTile("Tint", VoiceOrbState.Listening, Color.FromRgb(0x2E, 0x6F, 0xE8), null, 156f),
                    TintTile("Tint and Tint2", VoiceOrbState.Speaking, Color.FromRgb(0x0F, 0x9D, 0x7A), Color.FromRgb(0x7D, 0xB7, 0xFF), 156f),
                    TintTile("Warm tint", VoiceOrbState.Thinking, Color.FromRgb(0xE0, 0x53, 0x3D), null, 156f),
                ],
            },
        ],
    };

    private static Node BuildDarkShowcase() => new Div
    {
        Class = "flex w-full h-full flex-col items-center justify-center bg-background text-foreground",
        Style = "gap:26px;padding:24px;",
        Children =
        [
            // Dark mode active Thinking/Listening with muted call bar preview
            new Div
            {
                Class = "flex flex-col items-center",
                Style = "gap:12px;width:480px;",
                Children =
                [
                    new UIText("Thinking") { Class = "text-sm font-medium text-secondary text-center" },
                    new VoiceOrb
                    {
                        Size = 200f,
                        State = VoiceOrbState.Thinking,
                        ShowControls = false,
                        ShowTranscript = false,
                    },
                    new VoiceTranscript
                    {
                        Text = "Could you book a table for four near the harbor tonight?",
                        Turn = 1,
                        Speaker = VoiceTranscriptSpeaker.User,
                        IsComplete = true,
                    },
                    new VoiceControls
                    {
                        IsActive = true,
                        IsMuted = true,
                        Elapsed = TimeSpan.FromSeconds(14),
                    },
                ],
            },
            // Dark mode 5 States row
            new Div
            {
                Class = "flex items-center justify-center",
                Style = "gap:12px;",
                Children =
                [
                    StateTile("Idle", VoiceOrbState.Idle, false, 136f),
                    StateTile("Listening", VoiceOrbState.Listening, false, 136f, inputLevel: 0.7),
                    StateTile("Muted", VoiceOrbState.Listening, true, 136f),
                    StateTile("Thinking", VoiceOrbState.Thinking, false, 136f),
                    StateTile("Speaking", VoiceOrbState.Speaking, false, 136f, outputLevel: 0.75),
                ],
            },
        ],
    };

    private static Node StateTile(string label, VoiceOrbState state, bool muted, float size, double? inputLevel = null, double? outputLevel = null) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap:4px;",
        Children =
        [
            new VoiceOrb
            {
                Size = size,
                State = state,
                IsMuted = muted,
                InputLevel = inputLevel,
                OutputLevel = outputLevel,
                ShowControls = false,
                ShowTranscript = false,
            },
            new UIText(label) { Class = "text-sm text-secondary text-center" },
        ],
    };

    private static Node TintTile(string label, VoiceOrbState state, Color? tint, Color? tint2, float size) => new Div
    {
        Class = "flex flex-col items-center",
        Style = "gap:4px;",
        Children =
        [
            new VoiceOrb
            {
                Size = size,
                State = state,
                Tint = tint,
                Tint2 = tint2,
                InputLevel = 0.62,
                OutputLevel = 0.72,
                ShowControls = false,
                ShowTranscript = false,
            },
            new UIText(label) { Class = "text-sm text-secondary text-center" },
        ],
    };

    // ------------------------------------------------------------------ Helpers

    private static double RadiusSpan(double[] radii)
    {
        double min = double.MaxValue;
        double max = double.MinValue;
        foreach (double r in radii)
        {
            if (r < min) min = r;
            if (r > max) max = r;
        }
        return max - min;
    }

    private static double SampleTexelLuma(VoiceOrbTexture tex, double ux, double uy)
    {
        int side = tex.Side;
        int x = Math.Clamp((int)Math.Floor((ux + VoiceOrbTexture.Extent) / (2.0 * VoiceOrbTexture.Extent) * side), 0, side - 1);
        int y = Math.Clamp((int)Math.Floor((uy + VoiceOrbTexture.Extent) / (2.0 * VoiceOrbTexture.Extent) * side), 0, side - 1);
        uint px = unchecked((uint)tex.Pixels[y * side + x]);
        double r = ((px >> 16) & 0xFF) / 255.0;
        double g = ((px >> 8) & 0xFF) / 255.0;
        double b = (px & 0xFF) / 255.0;
        return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    }

    private static double AverageTexelChroma(VoiceOrbTexture tex)
    {
        int side = tex.Side;
        double sum = 0.0;
        int count = 0;
        int center = side / 2;
        int rad = side / 3;
        for (int y = center - rad; y <= center + rad; y++)
        {
            for (int x = center - rad; x <= center + rad; x++)
            {
                uint px = unchecked((uint)tex.Pixels[y * side + x]);
                double r = ((px >> 16) & 0xFF) / 255.0;
                double g = ((px >> 8) & 0xFF) / 255.0;
                double b = (px & 0xFF) / 255.0;
                double max = Math.Max(r, Math.Max(g, b));
                double min = Math.Min(r, Math.Min(g, b));
                sum += max - min;
                count++;
            }
        }
        return count > 0 ? sum / count : 0.0;
    }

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
