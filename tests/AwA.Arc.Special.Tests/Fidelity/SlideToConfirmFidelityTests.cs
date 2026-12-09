using System;
using System.Collections.Generic;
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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class SlideToConfirmFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void SlideToConfirmMath_MatchesOfficialFormulasAndSprings()
    {
        // Official spring parameters
        Assert.Equal(2000, SlideToConfirmMath.Follow.Stiffness, 3);
        Assert.Equal(92.5, SlideToConfirmMath.Follow.Damping, 3);
        Assert.Equal(383, SlideToConfirmMath.Tail.Stiffness, 3);
        Assert.Equal(33.8, SlideToConfirmMath.Tail.Damping, 3);
        Assert.Equal(470, SlideToConfirmMath.Release.Stiffness, 3);
        Assert.Equal(31.5, SlideToConfirmMath.Release.Damping, 3);
        Assert.Equal(318, SlideToConfirmMath.Key.Stiffness, 3);
        Assert.Equal(21.9, SlideToConfirmMath.Key.Damping, 3);
        Assert.Equal(348, SlideToConfirmMath.Commit.Stiffness, 3);
        Assert.Equal(38.9, SlideToConfirmMath.Commit.Damping, 3);
        Assert.Equal(180, SlideToConfirmMath.Retreat.Stiffness, 3);
        Assert.Equal(27.6, SlideToConfirmMath.Retreat.Damping, 3);
        Assert.Equal(533, SlideToConfirmMath.Press.Stiffness, 3);
        Assert.Equal(15, SlideToConfirmMath.Press.Damping, 3);

        // Rubber band past end approaches 26.7 * scale asymptotically
        Assert.Equal(0, SlideToConfirmMath.RubberThumb(0, 1.0), 6);
        double rub30 = SlideToConfirmMath.RubberThumb(30, 1.0);
        Assert.InRange(rub30, 9.0, 10.5);
        double rub1000 = SlideToConfirmMath.RubberThumb(1000, 1.0);
        Assert.True(rub1000 > 24.0 && rub1000 < 26.7);

        // Track right-end stretch
        Assert.Equal(0, SlideToConfirmMath.TrackStretch(0), 6);
        Assert.True(SlideToConfirmMath.TrackStretch(10) > 8.0);

        // Liquid neck waist thins down to 0.16 * r
        Assert.Equal(23.0, SlideToConfirmMath.NeckWaist(0, 23.0), 4);
        Assert.Equal(23.0 * 0.16, SlideToConfirmMath.NeckWaist(500, 23.0), 4);
        Assert.InRange(SlideToConfirmMath.NeckWaist(60, 23.0), 13.5, 14.5);

        // Outward track swell: 2.4 px pressed at rest, up to ~5.8 px at high speed
        Assert.Equal(2.4, SlideToConfirmMath.SwellAmplitude(1.0, 0.0, 1.0), 4);
        Assert.True(SlideToConfirmMath.SwellAmplitude(1.0, 2000.0, 1.0) > 5.5);
        Assert.Equal(22.0, SlideToConfirmMath.SwellSigma(1.0), 4);

        // Horizontal thumb stretch capped at 1.364
        Assert.Equal(1.0, SlideToConfirmMath.StretchRatio(0), 4);
        Assert.Equal(1.364, SlideToConfirmMath.StretchRatio(5000), 4);

        // Label opacity & drift, retreat choreography
        Assert.Equal(1.0, SlideToConfirmMath.LabelOpacity(0), 4);
        Assert.Equal(0.3, SlideToConfirmMath.LabelOpacity(1), 4);
        Assert.Equal(0.0, SlideToConfirmMath.LabelDrift(0), 4);
        Assert.Equal(12.0, SlideToConfirmMath.LabelDrift(1), 4);
        Assert.Equal(0.3, SlideToConfirmMath.LabelRetreatCap(0), 4);
        Assert.Equal(0.0, SlideToConfirmMath.LabelRetreatCap(0.35), 4);
        Assert.Equal(0.0, SlideToConfirmMath.StatusOpacity(0.55), 4);
        Assert.Equal(1.0, SlideToConfirmMath.StatusOpacity(0.95), 4);
        Assert.Equal(0.0, SlideToConfirmMath.SpinnerOpacity(0.65), 4);
        Assert.Equal(1.0, SlideToConfirmMath.SpinnerOpacity(1.0), 4);

        // Keyboard stepping: PageStep 0 -> 0.3 -> 0.6, 0.6 -> 0.4; ArrowStep in tenths
        Assert.Equal(0.3, SlideToConfirmMath.PageStep(0.0, 1), 6);
        Assert.Equal(0.6, SlideToConfirmMath.PageStep(0.3, 1), 6);
        Assert.Equal(0.4, SlideToConfirmMath.PageStep(0.6, -1), 6);
        Assert.Equal(0.1, SlideToConfirmMath.ArrowStep(0.0, 1), 6);
        Assert.Equal(0.2, SlideToConfirmMath.ArrowStep(0.1, 1), 6);

        // Idle nudge peaks around 18.23 px near 466 ms and returns to 0
        Assert.Equal(0.0, SlideToConfirmMath.HintOffset(0), 4);
        Assert.InRange(SlideToConfirmMath.HintOffset(14 * SlideToConfirmMath.HintStep), 18.0, 18.4);
        Assert.Equal(0.0, SlideToConfirmMath.HintOffset(SlideToConfirmMath.HintDuration), 4);

        // Cubic-bezier EaseOut (0.22, 1, 0.36, 1) and EaseInOut
        Assert.Equal(0.0, SlideToConfirmMath.EaseOut(0), 5);
        Assert.Equal(1.0, SlideToConfirmMath.EaseOut(1), 5);
        Assert.InRange(SlideToConfirmMath.EaseOut(0.5), 0.94, 0.98);
        Assert.Equal(0.5, SlideToConfirmMath.EaseInOut(0.5), 5);
    }

    [Fact]
    public void SlideToConfirm_Drag_LiquidNeck_Swell_SnapBack_Pending_Confirmed_Reset_Error_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 300f);
        SlideToConfirm? slider = null;
        var states = new List<SlideToConfirmState>();
        TaskCompletionSource? tcs = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-10",
            Children =
            [
                new SlideToConfirm
                {
                    Width = 350,
                    Label = "Slide to pay $86",
                    PendingLabel = "Paying",
                    ConfirmedLabel = "Paid to Noor",
                    ErrorLabel = "Not paid, slide to retry",
                    ConfirmAction = () =>
                    {
                        tcs = new TaskCompletionSource();
                        return tcs.Task;
                    },
                    OnStateChanged = s => states.Add(s),
                    OnReady = s => slider = s,
                },
            ],
        });

        Assert.NotNull(slider);
        var trackEl = host.FindBySlot("arc-slide-to-confirm")!;
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaceBefore);
        Assert.Equal(56.0, slider!.TrackSize.Height, 2);
        Assert.Equal(294.0, slider.TrackSize.Travel, 2);
        Assert.Equal(SlideToConfirmState.Idle, slider.State);
        Assert.True(slider.IsHintScheduled);

        var rect = trackEl.GetBoundingClientRect();
        float cy = rect.Top + rect.Height * 0.5f;
        float thumbStartX = rect.Left + 28f;

        // 1. Pressing far away from the thumb does NOT start a drag; plays small nudge instead
        host.PointerDown(new Point(rect.Left + 220f, cy));
        host.PointerUp(new Point(rect.Left + 220f, cy));
        Assert.Equal(SlideToConfirmState.Idle, slider.State);
        slider.AdvanceFrames(120);
        Assert.True(slider.ThumbOffset > 1.0, $"Expected nudge offset > 1px, got {slider.ThumbOffset}");
        slider.AdvanceFrames(600);
        Assert.InRange(slider.ThumbOffset, -0.1, 0.1);

        // 2. Grab thumb and drag quickly to 60% -> verify swell, stretched thumb, lagging liquid tail (neck)
        host.PointerDown(new Point(thumbStartX, cy));
        Assert.Equal(SlideToConfirmState.Dragging, slider.State);
        Assert.Equal("dragging", trackEl.GetAttribute("data-state"));

        host.PointerMove(new Point(thumbStartX + 180f, cy));
        slider.AdvanceFrames(50);

        Assert.True(slider.ThumbOffset > 100.0, $"Expected thumb to follow pointer, got {slider.ThumbOffset}");
        Assert.True(slider.TailOffset < slider.ThumbOffset - 15.0, $"Expected liquid tail ({slider.TailOffset}) to lag thumb ({slider.ThumbOffset}) creating a pinched neck.");
        Assert.True(slider.ThumbShape.Swell > 2.0, $"Expected outward track swell > 2px, got {slider.ThumbShape.Swell}");
        Assert.True(slider.ThumbShape.Rx > slider.ThumbShape.Ry, "Expected thumb to stretch horizontally while moving.");

        // 3. Release below 0.9 threshold -> springs back to idle
        host.PointerUp(new Point(thumbStartX + 180f, cy));
        Assert.Equal(SlideToConfirmState.Idle, slider.State);
        slider.AdvanceFrames(900);
        Assert.InRange(slider.ThumbOffset, -0.05, 0.05);

        // 4. Drag past end (rubber-band overshoot) and release -> commits into Pending
        host.PointerDown(new Point(thumbStartX, cy));
        host.PointerMove(new Point(thumbStartX + 350f, cy));
        slider.AdvanceFrames(180);
        Assert.True(slider.ThumbOffset > slider.TrackSize.Travel + 5.0, $"Expected rubber-band overshoot past {slider.TrackSize.Travel}, got {slider.ThumbOffset}");

        host.PointerUp(new Point(thumbStartX + 350f, cy));
        Assert.Equal(SlideToConfirmState.Pending, slider.State);
        Assert.Equal("pending", trackEl.GetAttribute("data-state"));
        Assert.NotNull(tcs);

        // Track retreats into thumb, spinner & status appear
        slider.AdvanceFrames(700);
        Assert.True(slider.RetreatProgress > 0.95, $"Expected full retreat, got {slider.RetreatProgress}");
        Assert.True(slider.Visuals.Spinner > 0.85, $"Expected visible spinner, got {slider.Visuals.Spinner}");
        Assert.True(slider.Visuals.Status > 0.90, $"Expected visible status, got {slider.Visuals.Status}");
        Assert.True(slider.Visuals.Label < 0.02, $"Expected hidden track label, got {slider.Visuals.Label}");

        // 5. Complete async task -> Confirmed state with success circle + morphed checkmark
        tcs!.SetResult();
        slider.AdvanceFrames(500);
        Assert.Equal(SlideToConfirmState.Confirmed, slider.State);
        Assert.Equal("confirmed", trackEl.GetAttribute("data-state"));
        Assert.Equal(1.0, slider.Visuals.Success, 2);
        Assert.Equal(0.0, slider.Visuals.Disc, 2);
        Assert.Equal(1.0, slider.Visuals.Check, 2);
        Assert.Equal(1.0, slider.Visuals.Morph, 2);

        // 6. Reset expands track back to idle
        slider.Reset();
        Assert.Equal(SlideToConfirmState.Idle, slider.State);
        slider.AdvanceFrames(1400);
        Assert.InRange(slider.RetreatProgress, -0.02, 0.02);
        Assert.InRange(slider.ThumbOffset, -0.1, 0.1);
        Assert.Equal(1.0, slider.Visuals.Disc, 2);
        Assert.Equal(0.0, slider.Visuals.Success, 2);

        // 7. Failing action enters Error state and shows error label
        slider.Confirm();
        Assert.Equal(SlideToConfirmState.Pending, slider.State);
        slider.AdvanceFrames(400);
        tcs!.SetException(new InvalidOperationException("Declined"));
        slider.AdvanceFrames(1400);
        Assert.Equal(SlideToConfirmState.Error, slider.State);
        Assert.Equal("error", trackEl.GetAttribute("data-state"));
        Assert.True(slider.ShowsError);
        Assert.Equal("Declined", slider.LastError?.Message);

        // Zero DOM rebuilds across entire lifecycle!
        var surfaceAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaceAfter);
        Assert.Same(surfaceBefore[0], surfaceAfter[0]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SlideToConfirm_KeyboardAndDisabled_MatchOfficialBehavior()
    {
        using var host = new SpecialTestHost(width: 600f, height: 300f);
        SlideToConfirm? active = null;
        SlideToConfirm? disabled = null;
        int confirmCount = 0;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-5 p-8",
            Children =
            [
                new SlideToConfirm
                {
                    Width = 380, // >= 360px -> tall 64px track!
                    Label = "Slide to confirm",
                    OnConfirmed = () => confirmCount++,
                    OnReady = s => active = s,
                },
                new SlideToConfirm
                {
                    Width = 350,
                    Label = "Slide to start shift",
                    IsEnabled = false,
                    OnReady = s => disabled = s,
                },
            ],
        });

        Assert.NotNull(active);
        Assert.NotNull(disabled);
        Assert.Equal(64.0, active!.TrackSize.Height, 2);
        Assert.Equal(316.0, active.TrackSize.Travel, 2);

        var slots = host.FindAllBySlot("arc-slide-to-confirm");
        var activeEl = slots[0];
        var disabledEl = slots[1];

        // ArrowRight moves 10%
        host.KeyDown(activeEl, PhysicalKey.ArrowRight, "ArrowRight");
        active.AdvanceFrames(600);
        Assert.InRange(active.Progress, 0.09, 0.11);
        Assert.Equal(SlideToConfirmState.Idle, active.State);

        // PageUp moves 0.1 -> 0.4 (0.1 + 0.25 = 0.35 -> rounds half up to 0.4)
        host.KeyDown(activeEl, PhysicalKey.PageUp, "PageUp");
        active.AdvanceFrames(600);
        Assert.InRange(active.Progress, 0.39, 0.41);

        // Home returns to 0
        host.KeyDown(activeEl, PhysicalKey.Home, "Home");
        active.AdvanceFrames(700);
        Assert.InRange(active.Progress, 0.0, 0.01);

        // Holding Space glides to end and confirms
        activeEl.Focus();
        host.Frame();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Space, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(100), " "));
        host.Frame();
        Assert.Equal(SlideToConfirmState.Dragging, active.State);
        for (int i = 0; i < 65; i++)
        {
            host.AdvanceClock(16);
        }
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.Space, KeyModifiers.None, false, 0, TimeSpan.FromMilliseconds(1200), " "));
        host.Frame();
        Assert.Equal(SlideToConfirmState.Confirmed, active.State);
        Assert.Equal(1, confirmCount);

        // Disabled slider ignores confirm & input
        disabled!.Confirm();
        Assert.Equal(SlideToConfirmState.Idle, disabled.State);
        Assert.Equal("true", disabledEl.GetAttribute("aria-disabled"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SlideToConfirm_ReducedAndOffMotion_ComplyWithArcMotion()
    {
        using var host = new SpecialTestHost(width: 500f, height: 300f);
        SlideToConfirm? reduced = null;
        SlideToConfirm? off = null;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-5 p-8",
            Children =
            [
                new SlideToConfirm
                {
                    Width = 350,
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    OnReady = s => reduced = s,
                },
                new SlideToConfirm
                {
                    Width = 350,
                    MotionLevelOverride = ArcMotionLevel.Off,
                    OnReady = s => off = s,
                },
            ],
        });

        Assert.NotNull(reduced);
        Assert.NotNull(off);
        Assert.False(reduced!.IsHintScheduled);
        Assert.False(off!.IsHintScheduled);

        // Under Reduced motion, drag has zero swell and tail tracks thumb 1:1
        var slots = host.FindAllBySlot("arc-slide-to-confirm");
        var rRect = slots[0].GetBoundingClientRect();
        float cy = rRect.Top + rRect.Height * 0.5f;
        host.PointerDown(new Point(rRect.Left + 28f, cy));
        host.PointerMove(new Point(rRect.Left + 180f, cy));
        reduced.AdvanceFrames(32);
        Assert.Equal(0.0, reduced.ThumbShape.Swell, 4);
        Assert.Equal(reduced.ThumbOffset, reduced.TailOffset, 3);
        host.PointerUp(new Point(rRect.Left + 180f, cy));

        // Under Off motion, pressing Space confirms immediately without gliding
        host.KeyDown(slots[1], PhysicalKey.Space, " ");
        Assert.Equal(SlideToConfirmState.Confirmed, off.State);
        Assert.Equal(1.0, off.RetreatProgress, 3);
        Assert.Equal(1.0, off.Visuals.Check, 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SlideToConfirm_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official 400px Payment Card (left) + States & Accent column (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "SlideToConfirm_default.png"),
            width: 860f,
            height: 440f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 44px;",
                Children =
                [
                    BuildPaymentCard(),
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "width: 350px; gap: 18px;",
                        Children =
                        [
                            new UIText("Tones & States") { Class = "text-xs font-medium text-muted" },
                            new SlideToConfirm { Width = 350, Label = "Slide to confirm" },
                            new SlideToConfirm { Width = 350, Label = "Slide to approve", ConfirmedLabel = "Approved", AccentColor = Color.Parse("#22A06B") },
                            new SlideToConfirm { Width = 350, Label = "Slide to publish", ConfirmedLabel = "Published", AccentColor = Color.Parse("#7747FF") },
                            new SlideToConfirm { Width = 350, Label = "Slide to start shift", IsEnabled = false },
                        ],
                    },
                ],
            });

        // 2. Interactive Light state: Mid-drag liquid neck & swell, rubber-band stretch, Pending spinner, Confirmed check, and Error state!
        SlideToConfirm? dragSlider = null;
        SlideToConfirm? stretchSlider = null;
        SlideToConfirm? pendingSlider = null;
        SlideToConfirm? confirmedSlider = null;
        SlideToConfirm? errorSlider = null;
        var pendingTcs = new TaskCompletionSource();
        var errorTcs = new TaskCompletionSource();

        RenderVisualShot(
            Path.Combine(ShotDir, "SlideToConfirm_interactive.png"),
            width: 860f,
            height: 480f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 44px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "width: 360px; gap: 22px;",
                        Children =
                        [
                            LabeledRow("Mid-drag (track swell + liquid neck + clipped label)",
                                new SlideToConfirm { Width = 350, Label = "Slide to pay $86", AccentColor = Color.Parse("#7747FF"), OnReady = s => dragSlider = s }),
                            LabeledRow("Past-end rubber-band stretch (+22px overshoot)",
                                new SlideToConfirm { Width = 350, Label = "Slide to approve", AccentColor = Color.Parse("#22A06B"), OnReady = s => stretchSlider = s }),
                            LabeledRow("Error state (after failed action)",
                                new SlideToConfirm
                                {
                                    Width = 350,
                                    Label = "Slide to unlock door 3",
                                    PendingLabel = "Unlocking",
                                    ErrorLabel = "Door offline, slide to retry",
                                    ConfirmAction = () => errorTcs.Task,
                                    OnReady = s => errorSlider = s,
                                }),
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "width: 360px; gap: 22px;",
                        Children =
                        [
                            LabeledRow("Pending (retreated track + spinner + status)",
                                new SlideToConfirm
                                {
                                    Width = 350,
                                    Label = "Slide to pay $86",
                                    PendingLabel = "Paying",
                                    ConfirmAction = () => pendingTcs.Task,
                                    OnReady = s => pendingSlider = s,
                                }),
                            LabeledRow("Confirmed (accent success circle + morphed check)",
                                new SlideToConfirm
                                {
                                    Width = 350,
                                    Label = "Slide to approve",
                                    ConfirmedLabel = "Approved",
                                    AccentColor = Color.Parse("#22A06B"),
                                    OnReady = s => confirmedSlider = s,
                                }),
                            LabeledRow("Confirmed (tall 64px track, >= 360px)",
                                new SlideToConfirm
                                {
                                    Width = 360,
                                    Label = "Slide to publish",
                                    ConfirmedLabel = "Published",
                                    AccentColor = Color.Parse("#7747FF"),
                                    OnReady = s =>
                                    {
                                        s.Confirm();
                                        s.AdvanceFrames(1200);
                                    },
                                }),
                        ],
                    },
                ],
            },
            interact: (root, _, runFrame) =>
            {
                var slots = FindAllBySlot(root.RootElement, "arc-slide-to-confirm");

                // Drag slider 0 rapidly to ~60% so liquid neck + track swell + clipped dual-color label are clearly visible!
                var r0 = slots[0].GetBoundingClientRect();
                float cy0 = r0.Top + r0.Height * 0.5f;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(r0.Left + 28f, cy0), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(r0.Left + 215f, cy0), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();
                dragSlider!.AdvanceFrames(42);

                // Rubber-band over-drag slider 1 past right edge!
                var r1 = slots[1].GetBoundingClientRect();
                float cy1 = r1.Top + r1.Height * 0.5f;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, new Point(r1.Left + 28f, cy1), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(r1.Left + 390f, cy1), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(64)));
                runFrame();
                stretchSlider!.AdvanceFrames(160);

                // Error slider 2: commit, fail, return to error label
                errorSlider!.Confirm();
                errorSlider.AdvanceFrames(450);
                errorTcs.SetException(new InvalidOperationException("Offline"));
                errorSlider.AdvanceFrames(1500);

                // Pending slider 3: commit and settle retreat with rotating spinner
                pendingSlider!.Confirm();
                pendingSlider.AdvanceFrames(1050);

                // Confirmed slider 4: commit and settle on green check circle
                confirmedSlider!.Confirm();
                confirmedSlider.AdvanceFrames(1200);

                runFrame();
            });

        // 3. Dark theme state: Dark 400px Payment Card + Dark mid-drag, Confirmed, Error, and Disabled states!
        SlideToConfirm? darkDrag = null;
        SlideToConfirm? darkDone = null;
        SlideToConfirm? darkErr = null;
        var darkErrTcs = new TaskCompletionSource();

        RenderVisualShot(
            Path.Combine(ShotDir, "SlideToConfirm_dark.png"),
            width: 860f,
            height: 440f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 44px;",
                Children =
                [
                    BuildPaymentCard(),
                    new Div
                    {
                        Class = "flex flex-col",
                        Style = "width: 350px; gap: 18px;",
                        Children =
                        [
                            new SlideToConfirm { Width = 350, Label = "Slide to publish", AccentColor = Color.Parse("#7747FF"), OnReady = s => darkDrag = s },
                            new SlideToConfirm { Width = 350, Label = "Slide to approve", ConfirmedLabel = "Approved", AccentColor = Color.Parse("#22A06B"), OnReady = s => darkDone = s },
                            new SlideToConfirm
                            {
                                Width = 350,
                                Label = "Slide to unlock door 3",
                                ErrorLabel = "Door offline, slide to retry",
                                ConfirmAction = () => darkErrTcs.Task,
                                OnReady = s => darkErr = s,
                            },
                            new SlideToConfirm { Width = 350, Label = "Slide to start shift", IsEnabled = false },
                        ],
                    },
                ],
            },
            interact: (root, _, runFrame) =>
            {
                var slots = FindAllBySlot(root.RootElement, "arc-slide-to-confirm");
                // slot[0] is inside PaymentCard, slot[1] is darkDrag
                var r1 = slots[1].GetBoundingClientRect();
                float cy1 = r1.Top + r1.Height * 0.5f;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(r1.Left + 28f, cy1), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(r1.Left + 215f, cy1), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();
                darkDrag!.AdvanceFrames(45);

                darkDone!.Confirm();
                darkDone.AdvanceFrames(1200);

                darkErr!.Confirm();
                darkErr.AdvanceFrames(400);
                darkErrTcs.SetException(new InvalidOperationException("Offline"));
                darkErr.AdvanceFrames(1500);

                runFrame();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "SlideToConfirm_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SlideToConfirm_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SlideToConfirm_dark.png")));
    }

    private static Node LabeledRow(string caption, Node control) => new Div
    {
        Class = "flex flex-col",
        Style = "gap: 8px;",
        Children =
        [
            new UIText(caption) { Class = "text-xs text-muted" },
            control,
        ],
    };

    private static Node BuildPaymentCard() => new Div
    {
        Class = "w-full border border-border bg-surface",
        Style = "width: 400px; padding: 24px; border-radius: 24px;",
        Children =
        [
            new Div
            {
                Class = "flex flex-col",
                Style = "gap: 20px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center",
                        Style = "gap: 12px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "shrink-0 rounded-full",
                                Style = "width: 44px; height: 44px; background: linear-gradient(135deg, #FFB44C 0%, #F2637E 55%, #6A5BF0 100%);",
                            },
                            new Div
                            {
                                Class = "flex min-w-0 flex-1 flex-col",
                                Style = "gap: 2px;",
                                Children =
                                [
                                    new UIText("Noor Haddad") { Class = "font-medium text-foreground truncate", Style = "font-size: 15px; letter-spacing: -0.45px;" },
                                    new UIText("Pottery class, 4 sessions") { Class = "text-secondary truncate", Style = "font-size: 13px;" },
                                ],
                            },
                            new UIText("$86.00") { Class = "shrink-0 font-medium text-foreground", Style = "font-size: 20px; font-variant-numeric: tabular-nums;" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col border-t border-border-subtle",
                        Style = "padding: 12px 0 4px 0; gap: 8px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-3",
                                Children =
                                [
                                    new UIText("From") { Class = "text-secondary", Style = "font-size: 13px;" },
                                    new UIText("Linen savings ··2207") { Class = "text-foreground", Style = "font-size: 13px; font-variant-numeric: tabular-nums;" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center justify-between gap-3",
                                Children =
                                [
                                    new UIText("Arrives") { Class = "text-secondary", Style = "font-size: 13px;" },
                                    new UIText("Within a minute") { Class = "text-foreground", Style = "font-size: 13px;" },
                                ],
                            },
                        ],
                    },
                    new SlideToConfirm
                    {
                        Label = "Slide to pay $86",
                        PendingLabel = "Paying",
                        ConfirmedLabel = "Paid to Noor",
                        ErrorLabel = "Not paid, slide to retry",
                    },
                    new UIText("Sample payment. Nothing is charged.")
                    {
                        Class = "text-center text-muted truncate",
                        Style = "font-size: 12px;",
                    },
                ],
            },
        ],
    };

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

    private static readonly Lazy<TextEngine> s_shotTextEngine = new(CreateShotTextEngineCore);

    private static TextEngine CreateShotTextEngine() => s_shotTextEngine.Value;

    private static TextEngine CreateShotTextEngineCore()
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
