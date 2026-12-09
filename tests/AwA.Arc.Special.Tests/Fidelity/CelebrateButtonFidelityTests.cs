using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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

[Collection("SpecialTheme")]
public sealed class CelebrateButtonFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void CelebrateConfettiMath_EmitsOnCapsuleOutline_FallsFades_AndKickPeaksAt107()
    {
        var pieces = new ConfettiPiece[CelebrateConfettiMath.MaxLive];
        int live = CelebrateConfettiMath.Emit(pieces, 0, 44, 125.0, 40.0, 5, weighted: true, new Random(11));
        Assert.Equal(44, live);

        int topCount = 0;
        var shapes = new HashSet<ConfettiShape>();
        for (int i = 0; i < live; i++)
        {
            var p = pieces[i];
            shapes.Add(p.Shape);

            // Distance from capsule center segment [20..105] at y=20 equals capsule radius 20.
            double cx = Math.Clamp(p.X, 20.0, 105.0);
            double dist = Math.Sqrt(((p.X - cx) * (p.X - cx)) + ((p.Y - 20.0) * (p.Y - 20.0)));
            Assert.InRange(dist, 19.99, 20.01);

            double speed = Math.Sqrt((p.Vx * p.Vx) + (p.Vy * p.Vy));
            Assert.InRange(speed, CelebrateConfettiMath.MinSpeed - 0.01, CelebrateConfettiMath.MaxSpeed + 0.01);

            // Outward velocity dot product > 0.
            double dot = ((p.X - cx) * p.Vx) + ((p.Y - 20.0) * p.Vy);
            Assert.True(dot > 0.0, $"Piece {i} did not launch outward (dot={dot}).");

            if (p.Y < 0.5)
            {
                topCount++;
            }
            Assert.InRange(p.Life, CelebrateConfettiMath.MinLife, CelebrateConfettiMath.MaxLife);
        }

        Assert.True(topCount > 8, $"Expected top edge bias (>8), got {topCount}.");
        Assert.Equal(4, shapes.Count);

        // Grow over 100 ms, fall under gravity, expire by 1.45 s.
        Assert.Equal(0.0, CelebrateConfettiMath.Grow(in pieces[0]), 6);
        live = CelebrateConfettiMath.Step(pieces, live, 0.05);
        Assert.Equal(0.5, CelebrateConfettiMath.Grow(in pieces[0]), 3);

        for (int i = 0; i < 60; i++)
        {
            live = CelebrateConfettiMath.Step(pieces, live, 1.0 / 60.0);
        }
        for (int i = 0; i < live; i++)
        {
            Assert.True(pieces[i].Vy > 0.0, $"Expected piece {i} to be falling after ~1s (Vy={pieces[i].Vy}).");
        }
        for (int i = 0; i < 40; i++)
        {
            live = CelebrateConfettiMath.Step(pieces, live, 1.0 / 60.0);
        }
        Assert.Equal(0, live);

        // Kick scale curve: 1 -> 1.07 at 0.13s -> 1 at 0.46s.
        Assert.Equal(1.0, CelebrateConfettiMath.Kick(0.0), 6);
        Assert.Equal(1.07, CelebrateConfettiMath.Kick(0.13), 6);
        Assert.Equal(1.0, CelebrateConfettiMath.Kick(0.46), 6);
        Assert.InRange(CelebrateConfettiMath.Kick(0.30), 1.0, 1.07);
    }

    [Fact]
    public void CelebrateButton_Defaults_PressWithoutAction_Cooldown_Cap180_AndReset()
    {
        using var host = new SpecialTestHost(width: 600f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        CelebrateButton? btn = null;
        int triggers = 0;
        var changes = new List<CelebrateButtonStatusChangedEventArgs>();

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children =
            [
                new CelebrateButton
                {
                    Seed = 7,
                    OnReady = b => btn = b,
                    OnTrigger = () => triggers++,
                    OnStatusChange = e => changes.Add(e),
                },
            ],
        });

        Assert.NotNull(btn);
        Assert.Equal(CelebrateButtonStatus.Idle, btn!.CurrentStatus);
        Assert.Equal("Ship release", btn.Label);
        Assert.Null(btn.PendingLabel);
        Assert.Equal("Done", btn.SuccessLabel);
        Assert.Equal("Try again", btn.ErrorLabel);
        Assert.Equal(44, btn.ParticleCount);
        Assert.Equal(2400, btn.ResetAfterMs);
        Assert.Equal(TimeSpan.FromMilliseconds(1200), btn.Cooldown);

        var triggerEl = host.FindBySlot("arc-celebrate-button-trigger")!;
        Assert.Equal(40f, triggerEl.GetBoundingClientRect().Height, 1);

        // Click without Action -> immediately succeeds, bursts 44 pieces, announces "Done", schedules reset.
        host.Click(triggerEl);
        Assert.Equal(1, triggers);
        Assert.Equal(CelebrateButtonStatus.Success, btn.CurrentStatus);
        Assert.Equal(44, btn.LiveConfettiCount);
        Assert.Equal("Done", btn.LastAnnouncement);
        Assert.True(btn.IsResetPending);

        // Clicks while Success are ignored.
        host.Click(triggerEl);
        Assert.Equal(1, triggers);

        // Kick peaks at ~1.07 around 130 ms (+12 ms delay), settles back to 1.0 by 500 ms.
        double peakKick = 1.0;
        for (int i = 0; i < 24; i++)
        {
            host.AdvanceClock(16);
            peakKick = Math.Max(peakKick, btn.KickScale);
        }
        Assert.InRange(peakKick, 1.06, 1.071);

        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1.0, btn.KickScale, 3);

        // After 1.6s total all confetti pieces have faded and the loop stops.
        for (int i = 0; i < 65; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(0, btn.LiveConfettiCount);
        Assert.False(btn.IsAnimationLoopActive);

        // Advancing past 2400 ms auto-resets back to Idle and clears announcer.
        host.AdvanceClock(1000);
        Assert.Equal(CelebrateButtonStatus.Idle, btn.CurrentStatus);
        Assert.Null(btn.LastAnnouncement);
        Assert.Equal([CelebrateButtonStatus.Success, CelebrateButtonStatus.Idle], changes.Select(c => c.NewStatus).ToArray());

        // Cooldown test: immediate second Celebrate() within 1200 ms is ignored.
        btn.Celebrate();
        Assert.Equal(44, btn.LiveConfettiCount);
        btn.Celebrate();
        Assert.Equal(44, btn.LiveConfettiCount);

        // Cap at 180 live pieces when cooldown is 0.
        btn.Cooldown = TimeSpan.Zero;
        btn.ParticleCount = 100;
        btn.Celebrate();
        btn.Celebrate();
        Assert.Equal(180, btn.LiveConfettiCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CelebrateButton_AsyncAction_PendingSpinner_LabelDrift_ErrorRetry_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 420f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        var work = new TaskCompletionSource();
        bool shouldFail = false;
        int runs = 0;
        CelebrateButton? btn = null;
        var changes = new List<CelebrateButtonStatusChangedEventArgs>();

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children =
            [
                new CelebrateButton
                {
                    Label = "Ship release",
                    PendingLabel = "Shipping",
                    SuccessLabel = "Shipped",
                    ErrorLabel = "Try again",
                    ResetAfter = TimeSpan.Zero,
                    Seed = 13,
                    OnReady = b => btn = b,
                    OnStatusChange = e => changes.Add(e),
                    Action = () =>
                    {
                        runs++;
                        if (shouldFail)
                        {
                            return Task.FromException(new InvalidOperationException("offline"));
                        }
                        return work.Task;
                    },
                },
            ],
        });

        Assert.NotNull(btn);
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 2); // Confetti surface + Spinner surface

        var triggerEl = host.FindBySlot("arc-celebrate-button-trigger")!;

        // Pointer press scales button down toward 0.96 in Full motion.
        var rect = triggerEl.GetBoundingClientRect();
        var center = rect.Center;
        host.PointerDown(center);
        for (int i = 0; i < 8; i++) host.AdvanceClock(16);
        Assert.InRange(btn!.PressScaleValue, 0.955, 0.965);
        host.PointerUp(center);

        // Click starts Pending action; ignores duplicate clicks while Pending.
        host.Click(triggerEl);
        Assert.Equal(1, runs);
        Assert.Equal(CelebrateButtonStatus.Pending, btn.CurrentStatus);
        Assert.Equal("true", triggerEl.GetAttribute("aria-disabled"));
        host.Click(triggerEl);
        Assert.Equal(1, runs);

        // 1 frame in: Pending drops in from above (drift < 0), Idle drifts down (drift > 0), spinner turns.
        host.AdvanceClock(16);
        Assert.True(btn.LabelDrift(CelebrateButtonStatus.Pending) < 0.0, $"Expected pending drift < 0, got {btn.LabelDrift(CelebrateButtonStatus.Pending)}");
        Assert.True(btn.LabelDrift(CelebrateButtonStatus.Idle) > 0.0, $"Expected idle drift > 0, got {btn.LabelDrift(CelebrateButtonStatus.Idle)}");
        Assert.True(btn.SpinnerAngle > 0.0, "Expected spinner to rotate in Full motion.");

        // After settling, Pending is opaque and Idle is hidden.
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, btn.LabelOpacity(CelebrateButtonStatus.Pending), 3);
        Assert.False(btn.LabelVisible(CelebrateButtonStatus.Idle));

        // Complete async work -> Success: rises from below (drift > 0), emits 44 confetti, announces "Shipped".
        work.SetResult();
        host.Frame();
        Assert.Equal(CelebrateButtonStatus.Success, btn.CurrentStatus);
        Assert.Equal(44, btn.LiveConfettiCount);
        Assert.Equal("Shipped", btn.LastAnnouncement);

        host.AdvanceClock(16);
        Assert.True(btn.LabelDrift(CelebrateButtonStatus.Success) > 0.0, $"Expected success drift > 0, got {btn.LabelDrift(CelebrateButtonStatus.Success)}");

        // Zero DOM rebuilds of DrawingSurfaceElement across entire press/pending/burst lifecycle!
        var surfacesMid = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesMid.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesMid[i]);
        }

        // ResetAfter = Zero keeps Success until explicit Reset().
        for (int i = 0; i < 120; i++) host.AdvanceClock(16);
        Assert.Equal(CelebrateButtonStatus.Success, btn.CurrentStatus);
        Assert.False(btn.IsResetPending);
        btn.Reset();
        host.Frame();
        Assert.Equal(CelebrateButtonStatus.Idle, btn.CurrentStatus);

        // Failing action shows Error without confetti, passes exception, and pressing retries cleanly.
        shouldFail = true;
        host.Click(triggerEl);
        Assert.Equal(CelebrateButtonStatus.Error, btn.CurrentStatus);
        Assert.Equal(0, btn.LiveConfettiCount);
        Assert.Equal("Try again", btn.LastAnnouncement);
        Assert.IsType<InvalidOperationException>(changes[^1].Error);

        // Retry succeeds!
        shouldFail = false;
        work = new TaskCompletionSource();
        work.SetResult();
        host.Click(triggerEl);
        Assert.Equal(CelebrateButtonStatus.Success, btn.CurrentStatus);
        Assert.Null(changes[^1].Error);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CelebrateButton_ReducedAndOffMotion_ComplyWithOfficialMotionTable()
    {
        // Reduced motion: no confetti, no kick, no press scale, no drift; spinner breathes without spinning.
        using (var host = new SpecialTestHost(width: 500f, height: 320f))
        {
            var work = new TaskCompletionSource();
            CelebrateButton? btn = null;
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center",
                Children =
                [
                    new CelebrateButton
                    {
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        PendingLabel = "Shipping",
                        SuccessLabel = "Shipped",
                        Action = () => work.Task,
                        OnReady = b => btn = b,
                    },
                ],
            });

            var trigger = host.FindBySlot("arc-celebrate-button-trigger")!;
            host.PointerDown(trigger.GetBoundingClientRect().Center);
            host.AdvanceClock(64);
            Assert.Equal(1.0, btn!.PressScaleValue, 4);
            host.PointerUp(trigger.GetBoundingClientRect().Center);

            host.Click(trigger);
            Assert.Equal(CelebrateButtonStatus.Pending, btn.CurrentStatus);
            for (int i = 0; i < 30; i++) host.AdvanceClock(16);
            Assert.Equal(0.0, btn.LabelDrift(CelebrateButtonStatus.Pending), 4);
            Assert.Equal(0.0, btn.SpinnerAngle, 4);
            Assert.True(btn.SpinnerOpacity < 0.99, $"Expected reduced-motion spinner to breathe in opacity, got {btn.SpinnerOpacity}.");

            work.SetResult();
            host.Frame();
            Assert.Equal(CelebrateButtonStatus.Success, btn.CurrentStatus);
            Assert.Equal(0, btn.LiveConfettiCount);
            Assert.Equal(1.0, btn.KickScale, 4);
            Assert.Equal(0.0, btn.LabelDrift(CelebrateButtonStatus.Success), 4);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: instant transition, zero confetti, static spinner at full opacity.
        using (var host = new SpecialTestHost(width: 500f, height: 320f))
        {
            CelebrateButton? btn = null;
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center",
                Children =
                [
                    new CelebrateButton
                    {
                        MotionLevelOverride = ArcMotionLevel.Off,
                        SuccessLabel = "Shipped",
                        OnReady = b => btn = b,
                    },
                ],
            });

            host.Click(host.FindBySlot("arc-celebrate-button-trigger")!);
            Assert.Equal(CelebrateButtonStatus.Success, btn!.CurrentStatus);
            Assert.Equal(0, btn.LiveConfettiCount);
            Assert.Equal(1.0, btn.LabelOpacity(CelebrateButtonStatus.Success), 4);
            Assert.False(btn.LabelVisible(CelebrateButtonStatus.Idle));
            Assert.False(btn.IsAnimationLoopActive);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void CelebrateButton_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Resting preview capsule + all lifecycle states (Pending, Success, Error, Disabled)
        RenderVisualShot(
            Path.Combine(ShotDir, "CelebrateButton_default.png"),
            width: 760f,
            height: 360f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 40px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-2",
                        Children =
                        [
                            new CelebrateButton { Label = "Ship release", PendingLabel = "Shipping", SuccessLabel = "Shipped" },
                            new UIText("Default Accent Capsule (40 px height, 20 px side padding, 13 px medium)") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center",
                        Style = "gap: 28px;",
                        Children =
                        [
                            LabeledTile("Idle", new CelebrateButton { Label = "Ship release", Status = CelebrateButtonStatus.Idle }),
                            LabeledTile("Pending", new CelebrateButton { Label = "Ship release", PendingLabel = "Shipping", Status = CelebrateButtonStatus.Pending }),
                            LabeledTile("Success", new CelebrateButton { Label = "Ship release", SuccessLabel = "Shipped", Status = CelebrateButtonStatus.Success }),
                            LabeledTile("Error", new CelebrateButton { Label = "Ship release", ErrorLabel = "Try again", Status = CelebrateButtonStatus.Error }),
                            LabeledTile("Disabled", new CelebrateButton { Label = "Ship release", Disabled = true }),
                        ],
                    },
                ],
            });

        // 2. Interactive Light state: Mid-burst celebration (default 5-tone weighted palette + custom Sunrise palette)
        CelebrateButton? leftInteractive = null;
        CelebrateButton? rightInteractive = null;
        Color[] sunrise =
        [
            Color.FromRgb(0xFF, 0x5A, 0x5F),
            Color.FromRgb(0xFF, 0x9F, 0x1C),
            Color.FromRgb(0xFF, 0xD1, 0x66),
            Color.FromRgb(0xFF, 0x6B, 0x9D),
        ];

        RenderVisualShot(
            Path.Combine(ShotDir, "CelebrateButton_interactive.png"),
            width: 840f,
            height: 440f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 180px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Children =
                        [
                            new CelebrateButton
                            {
                                Label = "Ship release",
                                SuccessLabel = "Shipped",
                                Seed = 42,
                                OnReady = b => leftInteractive = b,
                            },
                            new UIText("Theme 5-tone burst + 1.07× kick") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Children =
                        [
                            new CelebrateButton
                            {
                                Label = "Launch beta",
                                SuccessLabel = "Launched",
                                Seed = 99,
                                ParticleCount = 56,
                                ConfettiColors = sunrise,
                                OnReady = b => rightInteractive = b,
                            },
                            new UIText("Custom Sunrise palette (56 pcs)") { Class = "text-xs text-muted" },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var triggers = FindAllBySlot(root.RootElement, "arc-celebrate-button-trigger");
                ClickElement(root, triggers[0], runFrames);
                ClickElement(root, triggers[1], runFrames);

                // Step ~220 ms into the burst so pieces are spread across the capsule arc and tumbling in 3D,
                // while the button is still near peak kick and has morphed to check + SuccessLabel!
                for (int i = 0; i < 14; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                Assert.NotNull(leftInteractive);
                Assert.NotNull(rightInteractive);
                Assert.True(leftInteractive!.LiveConfettiCount > 30);
                Assert.True(rightInteractive!.LiveConfettiCount > 40);
            });

        // 3. Dark theme state: Active dark mid-burst celebration + Idle/Pending/Error capsules
        CelebrateButton? darkHero = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "CelebrateButton_dark.png"),
            width: 820f,
            height: 480f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 112px;",
                Children =
                [
                    new CelebrateButton
                    {
                        Label = "Ship release",
                        SuccessLabel = "Shipped",
                        Seed = 77,
                        OnReady = b => darkHero = b,
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center",
                        Style = "gap: 28px;",
                        Children =
                        [
                            LabeledTile("Idle", new CelebrateButton { Label = "Ship release", Status = CelebrateButtonStatus.Idle }),
                            LabeledTile("Pending", new CelebrateButton { Label = "Ship release", PendingLabel = "Shipping", Status = CelebrateButtonStatus.Pending }),
                            LabeledTile("Error", new CelebrateButton { Label = "Ship release", ErrorLabel = "Try again", Status = CelebrateButtonStatus.Error }),
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var triggers = FindAllBySlot(root.RootElement, "arc-celebrate-button-trigger");
                ClickElement(root, triggers[0], runFrames);
                for (int i = 0; i < 15; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
                Assert.NotNull(darkHero);
                Assert.True(darkHero!.LiveConfettiCount > 30);
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "CelebrateButton_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CelebrateButton_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CelebrateButton_dark.png")));
    }

    private static Node LabeledTile(string title, Node button) => new Div
    {
        Class = "flex flex-col items-center gap-2",
        Children =
        [
            button,
            new UIText(title) { Class = "text-xs text-secondary" },
        ],
    };

    private static void ClickElement(UIRoot root, Element element, Action runFrames)
    {
        var r = element.GetBoundingClientRect();
        var pt = r.Center;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(10)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(12)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(14)));
        runFrames();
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
