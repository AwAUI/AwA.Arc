using System;
using System.Collections.Generic;
using System.Globalization;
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

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class ChargeSessionFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ChargeSessionCurve_MatchesOfficialPowerCurveAndTimeIntegral()
    {
        // 62% at empty, smoothstep to 100% at 10%, flat through TaperAt (55%), exponential taper to full
        Assert.Equal(0.62, ChargeSessionCurve.Default(0.0, 0.55), 5);
        Assert.Equal(0.81, ChargeSessionCurve.Default(0.05, 0.55), 5);
        Assert.Equal(1.0, ChargeSessionCurve.Default(0.10, 0.55), 5);
        Assert.Equal(1.0, ChargeSessionCurve.Default(0.55, 0.55), 5);

        double fullShare = 0.06 + (0.94 * Math.Exp(-3.2));
        Assert.Equal(fullShare, ChargeSessionCurve.Default(1.0, 0.55), 5);

        // Midpoint time-to-limit integral for default 82 kWh / 180 kW / 28% -> 80%
        double minutes = ChargeSessionCurve.MinutesToLimit(
            28.0, 80.0, 82.0, 180.0, static s => ChargeSessionCurve.Default(s, 0.55));
        Assert.InRange(minutes, 18.0, 26.0);
        Assert.Equal(0.0, ChargeSessionCurve.MinutesToLimit(80.0, 80.0, 82.0, 180.0, static s => ChargeSessionCurve.Default(s, 0.55)), 6);

        // TimeScale = 40: at 180 kW into 82 kWh at speed 1 -> 180 * (40/3600) * 100 / 82 = 2.439 %/s
        double pps = ChargeSessionCurve.PercentPerSecond(180.0, 82.0, 1.0);
        Assert.Equal(180.0 * (40.0 / 3600.0) * 100.0 / 82.0, pps, 6);
    }

    [Fact]
    public void ChargeSessionModelAndFlow_MatchesOfficialPhysicsAndPacketPool()
    {
        var model = new ChargeSessionModel();
        model.Reset(28.0, 80.0, instant: false);
        Assert.Equal(ChargeSessionState.Charging, model.State);
        Assert.Equal(0.0, model.Availability, 6);

        // Ramp up over 1 second (tau = 0.384s -> 1 - exp(-1/0.384) ~= 0.926)
        var flow = new ChargeSessionFlow();
        for (int i = 0; i < 60; i++)
        {
            model.Step(1.0 / 60.0, 1.0);
            flow.Step(1.0 / 60.0, model.Availability, ChargeSessionRenderer.PathEnd(model.Charge));
        }
        Assert.InRange(model.Availability, 0.91, 0.94);
        Assert.True(model.Charge > 29.0);
        Assert.True(flow.Count > 0, "Expected energy packets in flight during charging.");

        // Advance more so packets land and flash the fill front
        for (int i = 0; i < 90; i++)
        {
            model.Step(1.0 / 60.0, 1.0);
            flow.Step(1.0 / 60.0, model.Availability, ChargeSessionRenderer.PathEnd(model.Charge));
        }
        Assert.True(flow.Landed > 0, "Expected packets to land on the fill front.");
        Assert.True(flow.Flash > 0.0, "Expected fill front flash to brighten on packet landings.");

        // Stop drains availability smoothly with tau = 0.237s and snaps below 0.004
        Assert.Equal(ChargeSessionTransition.Stopped, model.Stop(instant: false));
        Assert.Equal(ChargeSessionState.Stopped, model.State);
        double availAfterStop = model.Availability;
        for (int i = 0; i < 360; i++)
        {
            model.Step(1.0 / 60.0, 1.0);
            flow.Step(1.0 / 60.0, model.Availability, ChargeSessionRenderer.PathEnd(model.Charge));
        }
        Assert.True(availAfterStop > 0.5);
        Assert.Equal(0.0, model.Availability, 6);
        Assert.True(flow.IsIdle, "Expected flow to drain completely after stop.");

        // Resume ramps back up and lowering limit under charge completes immediately
        Assert.Equal(ChargeSessionTransition.Resumed, model.Resume(instant: false));
        Assert.Equal(ChargeSessionState.Charging, model.State);
        double curCharge = model.Charge;
        model.MinLimit = 20.0;
        Assert.Equal(ChargeSessionTransition.Completed, model.SetLimit(Math.Floor(curCharge), instant: true));
        Assert.Equal(ChargeSessionState.Complete, model.State);

        // Raising limit above charge resumes
        Assert.Equal(ChargeSessionTransition.Resumed, model.SetLimit(90.0, instant: false));
        Assert.Equal(ChargeSessionState.Charging, model.State);

        // StartNew resets charge to StartCharge and keeps limit 90
        Assert.Equal(ChargeSessionTransition.NewSession, model.StartNew(instant: false));
        Assert.Equal(28.0, model.Charge, 4);
        Assert.Equal(90.0, model.Limit, 4);
        Assert.Equal(0.0, model.EnergyAdded, 6);
    }

    [Fact]
    public void ChargeSessionFormat_MatchesOfficialCurrenciesAndLocales()
    {
        var us = ChargeSessionFormat.Culture("en-US");
        var de = ChargeSessionFormat.Culture("de-DE");
        var gb = ChargeSessionFormat.Culture("en-GB");

        Assert.Equal("$9.57", ChargeSessionFormat.Money(9.57m, "USD", us));
        Assert.Contains("9,57", ChargeSessionFormat.Money(9.57m, "EUR", de), StringComparison.Ordinal);
        Assert.Contains("€", ChargeSessionFormat.Money(9.57m, "EUR", de), StringComparison.Ordinal);
        Assert.Equal("£9.57", ChargeSessionFormat.Money(9.57m, "GBP", gb));
        Assert.Equal("¥1,200", ChargeSessionFormat.Money(1200m, "JPY", us));
        Assert.Equal("63", ChargeSessionFormat.ChargeNumber(63.98, us));
        Assert.Equal("22.8", ChargeSessionFormat.OneDecimal(22.76, us));
    }

    [Fact]
    public void ChargeSession_LiveSimulation_DragLimit_Keyboard_StopResumeRestart_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 920f, height: 900f);
        ChargeSession? live = null;
        var states = new List<ChargeSessionStateChangedEventArgs>();
        var limits = new List<double>();

        host.Mount(new Div
        {
            Class = "flex w-full justify-center p-4",
            Children =
            [
                new ChargeSession
                {
                    Speed = 2.0,
                    OnReady = c => live = c,
                    StateChanged = states.Add,
                    LimitChanged = e => limits.Add(e.Limit),
                },
            ],
        });

        Assert.NotNull(live);
        var root = host.FindBySlot("arc-charge-session")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(5, surfacesBefore.Count);
        Assert.Equal("wide", root.GetAttribute("data-layout"));

        // 1. Advance clock -> live charging progresses with ZERO DOM rebuilds
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(live!.Charge > 28.5, $"Expected charge to climb, got {live.Charge}");
        Assert.True(live.Power > 100.0, $"Expected power to ramp up, got {live.Power}");
        Assert.True(live.Flow.Count > 0);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Drag limit on hero scene (toward ~92%) and verify 350ms settle debounce
        var hero = host.FindBySlot("arc-charge-session-hero")!;
        var heroRect = hero.GetBoundingClientRect();
        float targetUnitX = (float)ChargeSessionRenderer.LimitX(92.0);
        float targetClientX = heroRect.Left + (targetUnitX / 1000f * heroRect.Width);
        var dragPt = new Point(targetClientX, heroRect.Top + (heroRect.Height * 0.5f));
        host.PointerDown(dragPt);
        host.AdvanceClock(48);
        Assert.Equal("true", host.FindBySlot("arc-charge-session-limit-80")!.GetAttribute("data-held"));
        Assert.InRange(live.CurrentLimit, 90.0, 94.0);
        host.PointerUp(dragPt);

        // Before 350ms settle delay, LimitChanged should not have fired yet
        host.AdvanceClock(200);
        Assert.Empty(limits);
        // After 350ms total, LimitChanged fires with settled limit
        host.AdvanceClock(200);
        Assert.Single(limits);
        Assert.InRange(limits[0], 90.0, 94.0);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Keyboard on limit handle: ArrowLeft (-1), Shift+ArrowLeft (-10), Home (50), End (100)
        var handle = host.FindBySlot("arc-charge-session-limit-80")!;
        handle.Focus();
        double beforeKey = live.CurrentLimit;
        host.KeyDown(handle, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(beforeKey - 1.0, live.CurrentLimit, 4);
        host.KeyDown(handle, PhysicalKey.Home, "Home");
        Assert.Equal(50.0, live.CurrentLimit, 4);
        host.KeyDown(handle, PhysicalKey.End, "End");
        Assert.Equal(100.0, live.CurrentLimit, 4);

        // 4. Drag limit on curve plot (65%)
        var plot = host.FindBySlot("arc-charge-session-plot")!;
        var plotRect = plot.GetBoundingClientRect();
        var plotPt = new Point(plotRect.Left + (plotRect.Width * 0.65f), plotRect.Top + (plotRect.Height * 0.5f));
        host.PointerDown(plotPt);
        host.AdvanceClock(16);
        host.PointerUp(plotPt);
        Assert.InRange(live.CurrentLimit, 63.0, 67.0);

        // 5. Action button: Stop -> Resume -> Complete -> Start new session
        var actionBtn = host.FindBySlot("arc-charge-session-action")!;
        host.Click(actionBtn);
        Assert.Equal(ChargeSessionState.Stopped, live.State);
        for (int i = 0; i < 60; i++) host.AdvanceClock(32);
        Assert.Equal(0.0, live.Power, 4);

        host.Click(actionBtn);
        Assert.Equal(ChargeSessionState.Charging, live.State);

        // Push charge to complete by advancing fast
        live.Speed = 30.0;
        for (int i = 0; i < 120 && live.State != ChargeSessionState.Complete; i++)
        {
            host.AdvanceClock(32);
        }
        Assert.Equal(ChargeSessionState.Complete, live.State);
        Assert.Equal(live.CurrentLimit, live.Charge, 1);

        // Click "Start new session"
        host.Click(actionBtn);
        Assert.Equal(ChargeSessionState.Charging, live.State);
        Assert.Equal(28.0, live.Charge, 1);
        Assert.True(states.Count >= 4);
        Assert.True(states[^1].IsNewSession);

        // Zero DOM rebuilds across entire interactive session!
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ChargeSession_ReducedAndOffMotion_MatchesOfficialBehavior()
    {
        using var host = new SpecialTestHost(width: 880f, height: 640f);
        ChargeSession? reduced = null;
        ChargeSession? off = null;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new ChargeSession
                {
                    MotionLevel = ArcMotionLevel.Reduced,
                    StartCharge = 57,
                    Limit = 90,
                    OnReady = c => reduced = c,
                },
                new ChargeSession
                {
                    MotionLevel = ArcMotionLevel.Off,
                    StartCharge = 57,
                    Limit = 90,
                    OnReady = c => off = c,
                },
            ],
        });

        Assert.NotNull(reduced);
        Assert.NotNull(off);

        // Reduced motion holds charge at 57, lays out static resting packets, and breathes opacity
        Assert.Equal(57.0, reduced!.Charge, 4);
        Assert.True(reduced.Flow.IsStatic);
        Assert.True(reduced.Flow.Count > 0);
        double op0 = reduced.Flow.StaticOpacity;

        for (int i = 0; i < 27; i++) // ~0.9s = half period -> near MinOpacity (0.45)
        {
            host.AdvanceClock(33);
        }
        Assert.Equal(57.0, reduced.Charge, 4);
        Assert.True(reduced.Flow.StaticOpacity < op0 - 0.3, $"Expected reduced pulse to dip, op0={op0}, now={reduced.Flow.StaticOpacity}");

        // Off motion holds charge and stays at full opacity 1.0
        Assert.Equal(57.0, off!.Charge, 4);
        Assert.Equal(1.0, off.Flow.StaticOpacity, 4);

        // Stop snaps immediately under reduced motion
        reduced.Stop();
        Assert.Equal(ChargeSessionState.Stopped, reduced.State);
        Assert.Equal(0.0, reduced.Power, 4);
        Assert.Equal(0, reduced.Flow.Count);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ChargeSession_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official 880px Preview card mid-charge (~40%) with travelling packets, glow, and travelled curve
        RenderVisualShot(
            Path.Combine(ShotDir, "ChargeSession_default.png"),
            width: 960f,
            height: 860f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children = [new ChargeSession()],
            },
            interact: (_, clock, runFrame) =>
            {
                // Advance ~5.5 seconds so availability is 100%, charge reaches ~40%, and 6+ packets cruise along cable & pack
                for (int i = 0; i < 340; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    if (i % 10 == 0) runFrame();
                }
            });

        // 2. Interactive Light state: Custom Emerald Accent (#1F9E6E) with held/inverted limit pill during active drag + Narrow 520px & 340px cards
        RenderVisualShot(
            Path.Combine(ShotDir, "ChargeSession_interactive.png"),
            width: 960f,
            height: 1620f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new ChargeSession
                    {
                        Title = "Courtyard post 2",
                        Location = "Orchard Row car park, 120 kW",
                        Capacity = 58,
                        MaxPower = 120,
                        StartCharge = 42,
                        Limit = 85,
                        TaperAt = 60,
                        AccentColor = Color.FromRgb(0x1F, 0x9E, 0x6E),
                        Speed = 3.0,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-start justify-center w-full",
                        Style = "gap: 24px;",
                        Children =
                        [
                            new ChargeSession
                            {
                                Width = 520,
                                Title = "Kerbside unit 31",
                                Location = "Fenwick Street, 22 kW",
                                Capacity = 52,
                                MaxPower = 22,
                                StartCharge = 46,
                                Limit = 90,
                                Rate = 0.29m,
                                Speed = 3.0,
                            },
                            new ChargeSession
                            {
                                Width = 340,
                                Title = "Scooter bay B",
                                Location = "Campus garage, 3 kW",
                                Capacity = 2.4,
                                MaxPower = 3,
                                StartCharge = 22,
                                Limit = 100,
                                MinLimit = 60,
                                Rate = 0.25m,
                                Currency = "GBP",
                                Locale = "en-GB",
                                Speed = 1.5,
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Run forward into tapering range (~64%) with packets flowing
                for (int i = 0; i < 220; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    if (i % 10 == 0) runFrame();
                }
                // Hold & drag the top card's limit marker to 74% so the inverted scaled held pill & 0.90 limit line are captured mid-drag!
                var heroes = FindAllBySlot(root.RootElement, "arc-charge-session-hero");
                var heroRect = heroes[0].GetBoundingClientRect();
                float dragX = heroRect.Left + ((float)ChargeSessionRenderer.LimitX(74.0) / 1000f * heroRect.Width);
                var pt = new Point(dragX, heroRect.Top + (heroRect.Height * 0.5f));
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(3600)));
                runFrame();
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Brushed dark metal + top shell sheen + German EUR Fleet Van (charging) + Stopped solid button state
        RenderVisualShot(
            Path.Combine(ShotDir, "ChargeSession_dark.png"),
            width: 960f,
            height: 1620f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new ChargeSession
                    {
                        Title = "Fleet van 14",
                        Location = "Westbrook yard, 50 kW",
                        Capacity = 64,
                        MaxPower = 50,
                        StartCharge = 15,
                        Limit = 90,
                        Rate = 0.31m,
                        Currency = "EUR",
                        Locale = "de-DE",
                        Speed = 8.0,
                    },
                    new ChargeSession
                    {
                        Title = "Bay 6 rapid point",
                        Location = "Lantern Quay depot, 180 kW",
                        StartCharge = 28,
                        Limit = 80,
                        Speed = 4.0,
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                for (int i = 0; i < 240; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    if (i % 10 == 0) runFrame();
                }
                // Stop the second card so dark mode shows both active Charging (outline button) and Stopped (solid button, drained baseline dot)!
                var actions = FindAllBySlot(root.RootElement, "arc-charge-session-action");
                var r = actions[1].GetBoundingClientRect();
                var pt = r.Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(3990)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(4000)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(4016)));
                runFrame();
                for (int i = 0; i < 360; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    if (i % 6 == 0) runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ChargeSession_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ChargeSession_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ChargeSession_dark.png")));
    }

    private static void AssertSameElements(IReadOnlyList<Element> expected, IReadOnlyList<Element> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.Same(expected[i], actual[i]);
        }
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

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }
}
