using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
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
using ArcBadge = AwA.Arc.Badge;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class StretchRefreshFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void StretchRefreshMath_MatchesOfficialFormulas()
    {
        // Rubber-band resistance: y = 280 * d / (d + 400)
        Assert.Equal(0.0, StretchRefreshMath.Resist(0), 6);
        Assert.Equal(0.0, StretchRefreshMath.Resist(-20), 6);
        Assert.Equal(280.0 * 400.0 / 800.0, StretchRefreshMath.Resist(400), 4);
        Assert.Equal(140.0, StretchRefreshMath.Resist(400), 4);

        // Inverse round-trips cleanly for mid-flight catch
        double y = StretchRefreshMath.Resist(185.0);
        Assert.Equal(185.0, StretchRefreshMath.Unresist(y), 4);

        // Sheet peel: min(1, y / 40), quantized to 0.5 px reaching 26 at y = 40
        Assert.Equal(0.0, StretchRefreshMath.Peel(0), 6);
        Assert.Equal(0.5, StretchRefreshMath.Peel(20), 6);
        Assert.Equal(1.0, StretchRefreshMath.Peel(40), 6);
        Assert.Equal(1.0, StretchRefreshMath.Peel(120), 6);
        Assert.Equal(13.0, StretchRefreshMath.PeelCornerRadius(20), 6);
        Assert.Equal(26.0, StretchRefreshMath.PeelCornerRadius(40), 6);

        // Indicator opacity & centering
        Assert.Equal(0.0, StretchRefreshMath.AnchorOpacity(4), 6);
        Assert.Equal(0.5, StretchRefreshMath.AnchorOpacity(16), 6);
        Assert.Equal(1.0, StretchRefreshMath.AnchorOpacity(28), 6);
        Assert.Equal(-17.0, StretchRefreshMath.AnchorOffset(0), 6);
        Assert.Equal(13.0, StretchRefreshMath.AnchorOffset(60), 6);

        // Fill reaches 1.0 exactly at threshold
        Assert.Equal(0.5, StretchRefreshMath.FillScale(36, 72), 6);
        Assert.Equal(1.0, StretchRefreshMath.FillScale(72, 72), 6);
        Assert.Equal(1.0, StretchRefreshMath.FillScale(56, 56), 6);

        // Row spread: index * tension * 0.05
        Assert.Equal(0.0, StretchRefreshMath.RowShift(0, 80), 6);
        Assert.Equal(4.0, StretchRefreshMath.RowShift(1, 80), 6);
        Assert.Equal(12.0, StretchRefreshMath.RowShift(3, 80), 6);

        // Running segment oscillation: 0 at 0s, 1.5 at 0.7s, 0 at 1.4s
        Assert.Equal(0.0, StretchRefreshMath.RunPosition(0.0), 6);
        Assert.Equal(1.5, StretchRefreshMath.RunPosition(0.7), 3);
        Assert.Equal(0.75, StretchRefreshMath.RunPosition(0.35), 2);
        Assert.InRange(StretchRefreshMath.RunPosition(1.399), 0.0, 0.01);

        // Reduced-motion busy pulse: 1 at 0s, 0.45 at 0.9s, 1 at 1.8s
        Assert.Equal(1.0, StretchRefreshMath.BusyPulseOpacity(0.0), 6);
        Assert.Equal(0.45, StretchRefreshMath.BusyPulseOpacity(0.9), 4);
        Assert.InRange(StretchRefreshMath.BusyPulseOpacity(1.799), 0.99, 1.0);
    }

    [Fact]
    public void StretchRefreshMachine_TransitionsAndBusyGating()
    {
        var m = new StretchRefreshMachine { Threshold = 72 };
        Assert.Equal(StretchRefreshState.Idle, m.State);
        Assert.True(m.CanPull);
        Assert.False(m.IsBusy);

        // Pull below threshold -> Pulling -> release -> Idle
        Assert.True(m.Pull(30));
        Assert.Equal(StretchRefreshState.Pulling, m.State);
        Assert.False(m.Release());
        Assert.Equal(StretchRefreshState.Idle, m.State);

        // Pull past threshold -> Armed -> back under -> Pulling -> back past -> Armed -> release -> Refreshing
        Assert.True(m.Pull(72));
        Assert.Equal(StretchRefreshState.Armed, m.State);
        Assert.True(m.Pull(65));
        Assert.Equal(StretchRefreshState.Pulling, m.State);
        Assert.True(m.Pull(80));
        Assert.Equal(StretchRefreshState.Armed, m.State);
        Assert.True(m.Release());
        Assert.Equal(StretchRefreshState.Refreshing, m.State);
        Assert.True(m.IsBusy);
        Assert.False(m.CanPull);

        // Busy ignores further pulls and triggers
        Assert.False(m.Pull(100));
        Assert.False(m.Trigger());

        // Complete with failure -> Failed -> Settle -> Idle
        Assert.True(m.Complete(failed: true));
        Assert.Equal(StretchRefreshState.Failed, m.State);
        Assert.True(m.IsBusy);
        Assert.True(m.Settle());
        Assert.Equal(StretchRefreshState.Idle, m.State);
    }

    [Fact]
    public void StretchRefreshPullGesture_SlopTouchRejectionAndWheelIdle()
    {
        var g = new StretchRefreshPullGesture();

        // Mouse slop: 4 px does not start; 5 px starts with raw distance 5
        g.Press(new Point(100, 100), touch: false, atTop: true);
        Assert.Equal(StretchRefreshPullStep.None, g.Move(new Point(100, 104), () => true));
        Assert.Equal(StretchRefreshPullStep.Started, g.Move(new Point(100, 105), () => true));
        Assert.Equal(5.0, g.Distance, 4);
        Assert.Equal(StretchRefreshPullStep.Moved, g.Move(new Point(100, 180), () => true));
        Assert.Equal(80.0, g.Distance, 4);
        Assert.True(g.Release());
        Assert.Equal(0.0, g.Distance, 4);

        // Touch upward move rejects gesture permanently
        g.Press(new Point(100, 100), touch: true, atTop: true);
        Assert.Equal(StretchRefreshPullStep.Rejected, g.Move(new Point(100, 94), () => true));
        Assert.Equal(StretchRefreshPullStep.None, g.Move(new Point(100, 200), () => true));
        Assert.False(g.Release());

        // Wheel accumulates upwards pixels and goes idle after 150ms
        Assert.False(g.Wheel(-50, atTop: true, TimeSpan.Zero));
        Assert.True(g.Wheel(60, atTop: true, TimeSpan.FromMilliseconds(10)));
        Assert.True(g.Wheel(80, atTop: true, TimeSpan.FromMilliseconds(50)));
        Assert.Equal(140.0, g.Distance, 4);
        Assert.False(g.IsWheelIdle(TimeSpan.FromMilliseconds(150)));
        Assert.True(g.IsWheelIdle(TimeSpan.FromMilliseconds(200)));
        Assert.True(g.EndWheel());
    }

    [Fact]
    public void StretchRefresh_PointerPull_RefreshCycle_AndZeroPerFrameDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 520f, height: 500f);
        StretchRefresh? ctrl = null;
        var startedTriggers = new List<StretchRefreshTrigger>();
        var completedResults = new List<string>();

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new StretchRefresh
                {
                    SimulatedLatency = TimeSpan.FromMilliseconds(480),
                    OnReady = c => ctrl = c,
                    OnRefreshStarted = e => startedTriggers.Add(e.Trigger),
                    OnRefreshCompletedDetail = e => completedResults.Add(e.ResultText),
                },
            ],
        });

        Assert.NotNull(ctrl);
        var rootEl = host.FindBySlot("arc-stretch-refresh")!;
        var sheetEl = host.FindBySlot("arc-stretch-refresh-sheet")!;
        var meterEl = host.FindBySlot("arc-stretch-refresh-meter")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 9, $"Expected meter + header icon + mark + 7 lead/photo surfaces, got {surfacesBefore.Count}");
        Assert.Equal("idle", rootEl.GetAttribute("data-state"));

        // 1. Short pull below threshold (40px raw -> ~25.5px display) -> Pulling -> release springs back without refreshing
        var sheetRect = sheetEl.GetBoundingClientRect();
        var startPt = new Point(sheetRect.Center.X, sheetRect.Top + 40f);
        host.PointerDown(startPt);
        host.PointerMove(new Point(startPt.X, startPt.Y + 40f));
        Assert.Equal(StretchRefreshState.Pulling, ctrl!.State);
        Assert.Equal("pulling", rootEl.GetAttribute("data-state"));
        Assert.InRange(ctrl.PullOffset, 24.0, 27.0);
        Assert.Same(sheetEl, host.FindBySlot("arc-stretch-refresh-sheet"));
        Assert.Same(meterEl, host.FindBySlot("arc-stretch-refresh-meter"));

        host.PointerUp(new Point(startPt.X, startPt.Y + 40f));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(StretchRefreshState.Idle, ctrl.State);
        Assert.InRange(ctrl.PullOffset, 0.0, 0.5);
        Assert.Empty(startedTriggers);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Full pull past threshold (raw 200px -> ~93.3px >= 72px) -> Armed -> track over-stretches to 1.12 -> release -> Refreshing
        host.PointerDown(startPt);
        host.PointerMove(new Point(startPt.X, startPt.Y + 200f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(StretchRefreshState.Armed, ctrl.State);
        Assert.InRange(ctrl.PullOffset, 92.0, 95.0);
        Assert.InRange(ctrl.TrackScale, 1.09, 1.13);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        host.PointerUp(new Point(startPt.X, startPt.Y + 200f));
        Assert.Equal(StretchRefreshState.Refreshing, ctrl.State);
        Assert.Single(startedTriggers);
        Assert.Equal(StretchRefreshTrigger.Pull, startedTriggers[0]);

        // Advance mid-refresh: sheet springs toward 60px, header glyph spins, running segment moves, ZERO DOM rebuilds!
        for (int i = 0; i < 18; i++) host.AdvanceClock(16);
        Assert.Equal(StretchRefreshState.Refreshing, ctrl.State);
        Assert.InRange(ctrl.PullOffset, 58.0, 72.0);
        Assert.True(ctrl.SpinAngle > 30.0, $"Expected spinning header glyph, got {ctrl.SpinAngle}°");
        Assert.True(ctrl.RunPosition > 0.1, $"Expected moving running segment, got {ctrl.RunPosition}");
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // Advance past SimulatedLatency (480ms): enters Done with "3 new updates", prepends 3 new rows (7 -> 10)
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(StretchRefreshState.Done, ctrl.State);
        Assert.Single(completedResults);
        Assert.Equal("3 new updates", completedResults[0]);
        Assert.Equal(10, host.FindAllBySlot("arc-stretch-refresh-row").Count);

        // Advance past SettleDelay (1860ms): springs back to 0 and returns to Idle
        for (int i = 0; i < 140; i++) host.AdvanceClock(16);
        Assert.Equal(StretchRefreshState.Idle, ctrl.State);
        Assert.InRange(ctrl.PullOffset, 0.0, 0.5);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task StretchRefresh_ErrorPath_CustomLabels_AndReducedMotion()
    {
        using var host = new SpecialTestHost(width: 520f, height: 500f);
        StretchRefresh? ctrl = null;
        StretchRefreshCompletedEventArgs? lastCompleted = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new StretchRefresh
                {
                    Title = "Inbox",
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    ItemsSource = new[] { "Weekly digest is ready", "Your export finished" },
                    Labels = new StretchRefreshLabels
                    {
                        Refreshing = "Checking",
                        Error = "Mail server unreachable",
                        RefreshButton = "Check mail",
                    },
                    RefreshHandler = async ct =>
                    {
                        await Task.Yield();
                        throw new InvalidOperationException("offline");
                    },
                    OnReady = c => ctrl = c,
                    OnRefreshCompletedDetail = e => lastCompleted = e,
                },
            ],
        });

        var triggerBtn = host.FindBySlot("arc-stretch-refresh-trigger")!;
        host.Click(triggerBtn);
        // Pump microtasks / clock so async handler completes
        for (int i = 0; i < 10; i++)
        {
            await Task.Delay(5);
            host.AdvanceClock(16);
        }

        Assert.NotNull(lastCompleted);
        Assert.True(lastCompleted!.IsFailed);
        Assert.Equal("Mail server unreachable", lastCompleted.ResultText);
        Assert.Equal(StretchRefreshState.Failed, ctrl!.State);
        // Reduced motion jumps straight to RestOffset=60 and centers running segment at 0.75
        Assert.Equal(60.0, ctrl.PullOffset, 1);

        // After ReducedSettleDelay (1200ms) -> snaps back to 0 and Idle
        for (int i = 0; i < 85; i++) host.AdvanceClock(16);
        Assert.Equal(StretchRefreshState.Idle, ctrl.State);
        Assert.Equal(0.0, ctrl.PullOffset, 1);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StretchRefresh_ReducedMotion_BreathesCenteredSegmentDuringRefresh()
    {
        using var host = new SpecialTestHost(width: 520f, height: 500f);
        StretchRefresh? ctrl = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new StretchRefresh
                {
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    SimulatedLatency = TimeSpan.FromMilliseconds(1200),
                    OnReady = c => ctrl = c,
                },
            ],
        });

        var triggerBtn = host.FindBySlot("arc-stretch-refresh-trigger")!;
        host.Click(triggerBtn);

        // Advance ~900ms (half of 1.8s busy pulse period)
        for (int i = 0; i < 56; i++) host.AdvanceClock(16);

        Assert.Equal(StretchRefreshState.Refreshing, ctrl!.State);
        Assert.Equal(60.0, ctrl.PullOffset, 1);
        Assert.Equal(0.75, ctrl.RunPosition, 3);
        Assert.Equal(0.0, ctrl.SpinAngle, 3);
        Assert.InRange(ctrl.RunPulse, 0.44, 0.52);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StretchRefresh_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        var builds = new ObservableCollection<StretchRefreshDemoBuild>
        {
            new("Build 512", "main · 4 min ago", "Queued"),
            new("Build 511", "release/2.3 · 9 min ago", "Testing"),
            new("Build 510", "main · 21 min ago", "Live"),
            new("Build 509", "main · 1 hr ago", "Live"),
        };

        // 1. Default Light state: Standard 376px Northbeam card showing avatars, CircleCheck, quote, Receipt, and 4:3 Photo (left) + Narrow 280px Custom Deploy Queue card (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "StretchRefresh_default.png"),
            width: 780f,
            height: 660f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 40px;",
                Children =
                [
                    new StretchRefresh
                    {
                        Width = 376f,
                        Height = 590f,
                    },
                    new StretchRefresh
                    {
                        Title = "Deploy queue",
                        Subtitle = "4 builds waiting",
                        ItemsSource = builds,
                        ItemKeySelector = static x => ((StretchRefreshDemoBuild)x).Name,
                        ItemTemplate = static item =>
                        {
                            var b = (StretchRefreshDemoBuild)item;
                            return new Div
                            {
                                Class = "flex flex-row items-center justify-between w-full",
                                Style = "gap: 12px;",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0 flex-1",
                                        Style = "gap: 2px;",
                                        Children =
                                        [
                                            new UIText(b.Name) { Class = "text-sm font-medium text-foreground truncate" },
                                            new UIText(b.Branch) { Class = "text-xs text-muted truncate" },
                                        ],
                                    },
                                    new ArcBadge { Children = [new UIText(b.Stage)] },
                                ],
                            };
                        },
                        Width = 280f,
                        Height = 420f,
                        Threshold = 56f,
                    },
                ],
            });

        // 2. Interactive Light state: 3 live mid-animation cards side-by-side:
        //    (Left) Pulled & Armed (sheet peeled 26px + shadow, rows spread, over-stretched meter + "Release to refresh")
        //    (Middle) Refreshing (sheet at 60px, running segment mid-sweep, spinning header glyph, "Refreshing")
        //    (Right) Done (green stroke-drawn check + "3 new updates", green header check, 3 new unread rows with accent dots)
        StretchRefresh? doneCtrl = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "StretchRefresh_interactive.png"),
            width: 1120f,
            height: 490f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new StretchRefresh { Width = 336f, Height = 410f },
                    new StretchRefresh { Width = 336f, Height = 410f, SimulatedLatency = TimeSpan.FromMilliseconds(2000) },
                    new StretchRefresh { Width = 336f, Height = 410f, SimulatedLatency = TimeSpan.FromMilliseconds(200), OnReady = c => doneCtrl = c },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var sheets = FindAllBySlot(root.RootElement, "arc-stretch-refresh-sheet");
                var buttons = FindAllBySlot(root.RootElement, "arc-stretch-refresh-trigger");

                // Card 0: Pull downward past threshold (raw 210px -> ~96px display, armed!)
                var r0 = sheets[0].GetBoundingClientRect();
                var p0Start = new Point(r0.Center.X, r0.Top + 40f);
                var p0End = new Point(r0.Center.X, r0.Top + 250f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p0Start, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p0End, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();

                // Card 1: Click refresh button -> Refreshing state
                ClickElement(root, buttons[1], 48);
                runFrame();

                // Card 2: Click refresh button -> will complete after 200ms into Done with 3 new unread rows
                ClickElement(root, buttons[2], 64);
                runFrame();

                // Advance ~640ms: Card 0 over-stretch settled; Card 1 mid-refresh (sheet=60, spinning, running segment mid-sweep);
                // Card 2 Done + mark drawn (200ms latency + 440ms mark draw complete, before 1210ms return)!
                for (int i = 0; i < 40; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                Assert.Equal(StretchRefreshState.Done, doneCtrl?.State);
            });

        // 3. Dark theme state: Pulled & Armed Northbeam card (left) + Failed Inbox card with custom labels & red cross (right)
        StretchRefresh? failedCtrl = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "StretchRefresh_dark.png"),
            width: 820f,
            height: 490f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 36px;",
                Children =
                [
                    new StretchRefresh
                    {
                        Width = 368f,
                        Height = 410f,
                    },
                    new StretchRefresh
                    {
                        Title = "Inbox",
                        Subtitle = "Last checked 3 min ago",
                        ItemsSource = new[]
                        {
                            "Weekly digest is ready",
                            "Your export finished",
                            "Two seats were added to the team",
                            "Password changed on a new device",
                        },
                        Labels = new StretchRefreshLabels
                        {
                            PullHint = "Pull to check mail",
                            ReleaseHint = "Let go to check",
                            Refreshing = "Checking",
                            Done = "No new mail",
                            Error = "Mail server unreachable",
                            RefreshButton = "Check mail",
                        },
                        SimulatedLatency = TimeSpan.FromMilliseconds(160),
                        OnRefresh = static () => throw new InvalidOperationException("offline"),
                        OnReady = c => failedCtrl = c,
                        Width = 340f,
                        Height = 410f,
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var sheets = FindAllBySlot(root.RootElement, "arc-stretch-refresh-sheet");
                var buttons = FindAllBySlot(root.RootElement, "arc-stretch-refresh-trigger");

                // Card 0: Pull mid-way (~180px raw -> ~87px display, armed in dark mode)
                var r0 = sheets[0].GetBoundingClientRect();
                var p0Start = new Point(r0.Center.X, r0.Top + 40f);
                var p0End = new Point(r0.Center.X, r0.Top + 220f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p0Start, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, p0End, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();

                // Card 1: Trigger refresh -> fails at 160ms -> red cross + "Mail server unreachable"
                ClickElement(root, buttons[1], 48);
                runFrame();

                for (int i = 0; i < 42; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                Assert.Equal(StretchRefreshState.Failed, failedCtrl?.State);
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "StretchRefresh_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "StretchRefresh_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "StretchRefresh_dark.png")));
    }

    private static void ClickElement(UIRoot root, Element el, long ms)
    {
        var r = el.GetBoundingClientRect();
        var pt = r.Center;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(ms)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 2, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(ms + 8)));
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

    private sealed record StretchRefreshDemoBuild(string Name, string Branch, string Stage);
}
