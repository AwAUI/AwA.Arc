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
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class UndoToastFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void UndoToastMotion_MatchesOfficialTokensCurvesTimelineAndRubberBand()
    {
        // Official UndoToastToken geometry
        Assert.Equal(416.0, UndoToastMotion.MaxToastWidth);
        Assert.Equal(280.0, UndoToastMotion.MinToastWidth);
        Assert.Equal(28.0, UndoToastMotion.RingSize);
        Assert.Equal(2.5, UndoToastMotion.RingThickness);
        Assert.Equal(11.0, UndoToastMotion.SecondsFontSize);
        Assert.Equal(16.0, UndoToastMotion.EnterOffset);
        Assert.Equal(0.96, UndoToastMotion.EnterScale);
        Assert.Equal(8.0, UndoToastMotion.ExitOffset);
        Assert.Equal(0.97, UndoToastMotion.ExitScale);

        // DisplaySeconds matches official Ceiling(remaining - 1e-6)
        Assert.Equal(5, UndoToastMotion.DisplaySeconds(TimeSpan.FromSeconds(5.0)));
        Assert.Equal(5, UndoToastMotion.DisplaySeconds(TimeSpan.FromSeconds(4.01)));
        Assert.Equal(4, UndoToastMotion.DisplaySeconds(TimeSpan.FromSeconds(4.0)));
        Assert.Equal(1, UndoToastMotion.DisplaySeconds(TimeSpan.FromMilliseconds(10)));
        Assert.Equal(0, UndoToastMotion.DisplaySeconds(TimeSpan.Zero));
        Assert.Equal("8", UndoToastMotion.FormatSeconds(8));

        // Pausable timeline freezes on pause and resumes accurately
        var tl = new UndoToastTimeline();
        tl.Start(TimeSpan.FromSeconds(5));
        Assert.True(tl.IsRunning);
        Assert.Equal(1.0, tl.RingValue, 4);
        Assert.False(tl.Advance(1.5));
        Assert.InRange(tl.Remaining.TotalSeconds, 3.49, 3.51);
        Assert.Equal(4, tl.DisplaySeconds);

        tl.Pause();
        Assert.True(tl.IsPaused);
        Assert.False(tl.Advance(10.0)); // Held while paused
        Assert.InRange(tl.Remaining.TotalSeconds, 3.49, 3.51);

        tl.Resume();
        Assert.False(tl.Advance(3.0));
        Assert.Equal(1, tl.DisplaySeconds);
        Assert.True(tl.Advance(0.6)); // Completes cleanly
        Assert.False(tl.IsActive);
        Assert.Equal(TimeSpan.Zero, tl.Remaining);

        // Swipe rubber-band resistance & dismiss thresholds
        Assert.Equal(60.0, UndoToastMotion.ComputeSwipeX(60.0), 4);
        double overSwipe = UndoToastMotion.ComputeSwipeX(216.0);
        Assert.True(overSwipe > 96.0 && overSwipe < 180.0, $"Expected rubber-banded X, got {overSwipe}");
        double upPull = UndoToastMotion.ComputeSwipeY(-80.0);
        Assert.True(upPull < 0.0 && upPull > -36.0, $"Expected anchored upward rubber-band, got {upPull}");

        Assert.False(UndoToastMotion.ShouldSwipeDismiss(40.0, 0.0, 50.0, 0.0));
        Assert.True(UndoToastMotion.ShouldSwipeDismiss(110.0, 0.0, 0.0, 0.0));
        Assert.True(UndoToastMotion.ShouldSwipeDismiss(35.0, 0.0, 500.0, 0.0));
        Assert.True(UndoToastMotion.ShouldSwipeDismiss(0.0, 60.0, 0.0, 0.0));

        // Cubic-bezier curves endpoints and monotonicity
        Assert.Equal(0.0, UndoToastMotion.EaseEnter(0.0), 5);
        Assert.Equal(1.0, UndoToastMotion.EaseEnter(1.0), 5);
        Assert.True(UndoToastMotion.EaseEnter(0.3) > 0.6); // fast-out enter curve
        Assert.True(UndoToastMotion.EaseExit(0.3) < 0.2);  // accelerating exit curve
    }

    [Fact]
    public async Task UndoToast_HoverFocusPause_Replace_ShowAsync_Shortcuts_Swipe_AndZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 420f);
        UndoToast? toast = null;
        var closedReasons = new List<(string? Msg, UndoToastCloseReason Reason)>();
        int undoCount = 0;

        host.Mount(new Div
        {
            Class = "flex flex-col items-center gap-6 p-8",
            Children =
            [
                new UIInput { Id = "editor-field", Value = "Draft text" },
                new UndoToast
                {
                    Message = "Conversation archived",
                    Duration = TimeSpan.FromSeconds(4),
                    ShowProgressBar = true,
                    OnReady = t => toast = t,
                    OnUndo = () => undoCount++,
                    OnClosedDetailed = e => closedReasons.Add((e.Message, e.Reason)),
                },
            ],
        });

        Assert.NotNull(toast);
        var rootEl = host.FindBySlot("arc-undo-toast")!;
        var surfaceEl = host.FindBySlot("arc-undo-toast-surface")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(2, surfacesBefore.Count); // Ring + ProgressBar

        // 1. Advance 1 second (zero DOM rebuilds)
        for (int i = 0; i < 62; i++) host.AdvanceClock(16);
        Assert.InRange(toast!.Remaining.TotalSeconds, 2.8, 3.2);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Hover pauses countdown cleanly
        host.MoveTo(surfaceEl);
        Assert.True(toast.IsPaused);
        Assert.Equal("true", rootEl.GetAttribute("data-paused"));
        double pausedRemaining = toast.Remaining.TotalSeconds;
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(pausedRemaining, toast.Remaining.TotalSeconds, 3);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Move pointer away -> resumes countdown
        host.MoveTo(new Point(4f, 4f));
        Assert.False(toast.IsPaused);
        Assert.Equal("false", rootEl.GetAttribute("data-paused"));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(toast.Remaining.TotalSeconds < pausedRemaining - 0.3);

        // 4. Focus inside pauses countdown, blur resumes
        surfaceEl.Focus();
        host.Frame();
        Assert.True(toast.IsPaused);
        double focusPausedRem = toast.Remaining.TotalSeconds;
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.Equal(focusPausedRem, toast.Remaining.TotalSeconds, 3);

        // 5. Global primary undo shortcut (Cmd+Z on macOS, Ctrl+Z elsewhere) is ignored while an InputElement has focus
        var inputEl = host.FindById("editor-field")!;
        host.KeyDown(inputEl, PhysicalKey.KeyZ, "z", Shortcuts.PrimaryModifier);
        Assert.Equal(0, undoCount);
        Assert.True(toast.IsShowing);

        // 6. Replace in place closes earlier action as Replaced
        toast.Show("3 files moved to Archive", TimeSpan.FromSeconds(5));
        host.Frame();
        Assert.Single(closedReasons);
        Assert.Equal(UndoToastCloseReason.Replaced, closedReasons[0].Reason);
        Assert.Equal("Conversation archived", closedReasons[0].Msg);
        Assert.True(toast.IsShowing);

        // 7. Global primary undo shortcut when focus is NOT in an input undoes immediately & plays confirmation morph
        surfaceEl.Focus();
        host.Frame();
        host.KeyDown(surfaceEl, PhysicalKey.KeyZ, "z", Shortcuts.PrimaryModifier);
        Assert.Equal(1, undoCount);
        Assert.Equal(2, closedReasons.Count);
        Assert.Equal(UndoToastCloseReason.Undone, closedReasons[1].Reason);
        Assert.Equal("confirming", rootEl.GetAttribute("data-state"));

        // Advance through confirmation morph + exit -> collapses cleanly
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Equal("hidden", rootEl.GetAttribute("data-state"));
        Assert.Equal("none", rootEl.GetStyleOverride("display"));

        // 8. ShowAsync resolves true on Undo and false on Timeout
        Task<bool> undoTask = toast.ShowAsync("Item deleted", TimeSpan.FromSeconds(3));
        host.Frame();
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        host.Click(host.FindBySlot("arc-undo-toast-undo")!);
        Assert.True(undoTask.IsCompleted);
        Assert.True(await undoTask);

        for (int i = 0; i < 50; i++) host.AdvanceClock(16);

        Task<bool> timeoutTask = toast.ShowAsync("Draft archived", TimeSpan.FromSeconds(1));
        host.Frame();
        // Move pointer off toast so countdown runs
        host.MoveTo(new Point(2f, 2f));
        for (int i = 0; i < 90; i++) host.AdvanceClock(16);
        Assert.True(timeoutTask.IsCompleted);
        Assert.False(await timeoutTask);
        Assert.Equal(UndoToastCloseReason.TimedOut, closedReasons[^1].Reason);

        // 9. Swipe-to-dismiss: small drag springs back, large horizontal drag dismisses
        toast.Show("Swipable notification", TimeSpan.FromSeconds(6));
        host.Frame();
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        var rect = surfaceEl.GetBoundingClientRect();
        var center = new Point(rect.Left + rect.Width * 0.4f, rect.Center.Y);

        // Slow small drag (32px over 320ms, ~100 px/s) -> stays showing & springs back
        host.PointerDown(center);
        host.AdvanceClock(160);
        host.PointerMove(new Point(center.X + 16f, center.Y));
        host.AdvanceClock(160);
        host.PointerMove(new Point(center.X + 32f, center.Y));
        host.AdvanceClock(160);
        host.PointerUp(new Point(center.X + 32f, center.Y));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(toast.IsShowing);

        // Large drag (130px) -> dismisses cleanly
        host.PointerDown(center);
        host.AdvanceClock(16);
        host.PointerMove(new Point(center.X + 60f, center.Y));
        host.AdvanceClock(16);
        host.PointerMove(new Point(center.X + 130f, center.Y));
        host.AdvanceClock(16);
        host.PointerUp(new Point(center.X + 130f, center.Y));
        Assert.False(toast.IsShowing);
        Assert.Equal(UndoToastCloseReason.Dismissed, closedReasons[^1].Reason);

        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void UndoToast_ReducedAndOffMotion_ComplyAndStillRunFunctionalCountdown()
    {
        using var host = new SpecialTestHost(width: 520f, height: 320f);
        UndoToast? reduced = null;
        UndoToast? off = null;
        UndoToastCloseReason? offReason = null;

        host.Mount(new Div
        {
            Class = "flex flex-col items-center gap-4 p-6",
            Children =
            [
                new UndoToast
                {
                    DefaultOpen = false,
                    MotionLevel = ArcMotionLevel.Reduced,
                    Duration = TimeSpan.FromSeconds(3),
                    OnReady = t => reduced = t,
                },
                new UndoToast
                {
                    DefaultOpen = false,
                    MotionLevel = ArcMotionLevel.Off,
                    Duration = TimeSpan.FromSeconds(1),
                    OnReady = t => off = t,
                    OnClosed = r => offReason = r,
                },
            ],
        });

        // Reduced motion fades opacity with zero spatial transform or blur
        reduced!.Show("Reduced motion toast");
        host.Frame();
        host.AdvanceClock(48);
        var surfaces = host.FindAllBySlot("arc-undo-toast-surface");
        Assert.Null(surfaces[0].GetStyleOverride("transform"));
        Assert.Null(surfaces[0].GetStyleOverride("filter"));

        // Off motion snaps immediately to showing, and countdown STILL times out functionally
        off!.Show("Motion off toast");
        host.Frame();
        Assert.True(off.IsShowing);
        Assert.Null(surfaces[1].GetStyleOverride("transform"));
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.False(off.IsShowing);
        Assert.Equal(UndoToastCloseReason.TimedOut, offReason);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void UndoToast_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview conversation list + UndoToast (left) + Quiet & wrapped variants (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "UndoToast_default.png"),
            width: 840f,
            height: 380f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 48px;",
                Children =
                [
                    // Official Preview.axaml replica stage
                    new Div
                    {
                        Class = "flex flex-col justify-between rounded-[16px] border border-border bg-surface p-5",
                        Style = "width: 396px; height: 300px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-2",
                                Children =
                                [
                                    PreviewRow("Venue options for the spring offsite"),
                                    PreviewRow("Invoice 2291 from Harbor Paper Co."),
                                    PreviewRow("Design review notes"),
                                ],
                            },
                            new Div
                            {
                                Class = "flex w-full justify-center",
                                Children =
                                [
                                    new UndoToast
                                    {
                                        Message = "Conversation archived",
                                        Duration = TimeSpan.FromSeconds(5),
                                        AutoStart = false,
                                    },
                                ],
                            },
                        ],
                    },
                    // Right column: Countdown (8s) + Quiet (no ring)
                    new Div
                    {
                        Class = "flex flex-col items-start gap-5",
                        Children =
                        [
                            new UIText("Longer window (8s ring)") { Class = "text-xs font-medium text-muted" },
                            new UndoToast
                            {
                                Message = "3 files moved to Archive",
                                Duration = TimeSpan.FromSeconds(8),
                                AutoStart = false,
                            },
                            new UIText("Quiet toast (no countdown ring)") { Class = "text-xs font-medium text-muted" },
                            new UndoToast
                            {
                                Message = "12 messages marked as read",
                                IsCountdownVisible = false,
                                AutoStart = false,
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light state: Mid-countdown (3s + progress bar), Hovered/Paused (dimmed ring), Undo Confirmation Morph ("Restored" + green checkmark)
        UndoToast? activeToast = null;
        UndoToast? pausedToast = null;
        UndoToast? confirmToast = null;

        RenderVisualShot(
            Path.Combine(ShotDir, "UndoToast_interactive.png"),
            width: 560f,
            height: 380f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 20px;",
                Children =
                [
                    LabeledShotRow("Mid-countdown (active ring sweep + bottom progress bar)", new UndoToast
                    {
                        Message = "3 files moved to Archive",
                        Duration = TimeSpan.FromSeconds(5),
                        ShowProgressBar = true,
                        OnReady = t => activeToast = t,
                    }),
                    LabeledShotRow("Paused on pointer hover (ring dimmed to 50% opacity)", new UndoToast
                    {
                        Message = "Conversation archived",
                        Duration = TimeSpan.FromSeconds(5),
                        OnReady = t => pausedToast = t,
                    }),
                    LabeledShotRow("Undo confirmation morph (checkmark ring + Restored)", new UndoToast
                    {
                        Message = "Design review notes archived",
                        Duration = TimeSpan.FromSeconds(5),
                        ShowUndoConfirmation = true,
                        OnReady = t => confirmToast = t,
                    }),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Advance 2.1s so active & paused rings sweep to ~58% remaining ("3")
                for (int i = 0; i < 132; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Hover the second toast to trigger pause + 50% ring dim
                var surfaces = FindAllBySlot(root.RootElement, "arc-undo-toast-surface");
                var pausedRect = surfaces[1].GetBoundingClientRect();
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Move, PointerType.Mouse, 1,
                    pausedRect.Center, PointerButtons.None, PointerButtons.None,
                    KeyModifiers.None, clock.Now));
                runFrame();

                // Advance 180ms so ring dim tween settles cleanly while first toast keeps sweeping
                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Trigger Undo confirmation morph on third toast and advance halfway (~220ms) into the checkmark + Restored state!
                confirmToast?.Undo();
                runFrame();
                for (int i = 0; i < 14; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                _ = activeToast;
                _ = pausedToast;
            });

        // 3. Dark theme state: Active mid-sweep ring, Quiet toast, and Undo confirmation morph in Dark appearance
        UndoToast? darkConfirm = null;

        RenderVisualShot(
            Path.Combine(ShotDir, "UndoToast_dark.png"),
            width: 560f,
            height: 380f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8",
                Style = "gap: 20px;",
                Children =
                [
                    LabeledShotRow("Dark theme — active countdown ring", new UndoToast
                    {
                        Message = "Conversation archived",
                        Duration = TimeSpan.FromSeconds(5),
                        ShowProgressBar = true,
                    }),
                    LabeledShotRow("Dark theme — quiet toast (no ring)", new UndoToast
                    {
                        Message = "12 messages marked as read",
                        IsCountdownVisible = false,
                        AutoStart = false,
                    }),
                    LabeledShotRow("Dark theme — Undo confirmation morph", new UndoToast
                    {
                        Message = "3 files moved to Archive",
                        Duration = TimeSpan.FromSeconds(5),
                        ShowUndoConfirmation = true,
                        OnReady = t => darkConfirm = t,
                    }),
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                for (int i = 0; i < 95; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                darkConfirm?.Undo();
                runFrame();
                for (int i = 0; i < 14; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "UndoToast_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "UndoToast_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "UndoToast_dark.png")));
    }

    private static Node PreviewRow(string title) => new Div
    {
        Class = "flex w-full items-center justify-between gap-3 rounded-control bg-surface-muted",
        Style = "padding: 8px 14px;",
        Children =
        [
            new UIText(title) { Class = "min-w-0 flex-1 truncate text-sm text-foreground" },
            new AwA.Arc.Button
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                Children = [new UIText("Archive")],
            },
        ],
    };

    private static Node LabeledShotRow(string caption, Node toast) => new Div
    {
        Class = "flex w-full flex-col items-center gap-2",
        Children =
        [
            new UIText(caption) { Class = "text-xs font-medium text-muted" },
            toast,
        ],
    };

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
