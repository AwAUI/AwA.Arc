using System;
using System.Collections.Generic;
using System.Globalization;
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
using ArcSlider = AwA.Arc.Slider;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class SheetStackFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void SheetStackLayout_MatchesOfficialArcGeometryAndPoses()
    {
        var m = SheetStackMetrics.Default;

        // Panel widths: sheets fill narrow layer up to 560; dialogs are 440 (clamped to layer - 32).
        Assert.Equal(360.0, SheetStackLayout.PanelWidth(m, 360.0, dialog: false), 4);
        Assert.Equal(560.0, SheetStackLayout.PanelWidth(m, 744.0, dialog: false), 4);
        Assert.Equal(440.0, SheetStackLayout.PanelWidth(m, 744.0, dialog: true), 4);
        Assert.Equal(328.0, SheetStackLayout.PanelWidth(m, 360.0, dialog: true), 4);

        // Available heights in 578px layer: L1 558, L2 548, L3 538 (sheets); 498, 484, 470 (dialogs).
        Assert.Equal(558.0, SheetStackLayout.AvailableHeight(m, 578.0, dialog: false, index: 0), 4);
        Assert.Equal(548.0, SheetStackLayout.AvailableHeight(m, 578.0, dialog: false, index: 1), 4);
        Assert.Equal(538.0, SheetStackLayout.AvailableHeight(m, 578.0, dialog: false, index: 2), 4);
        Assert.Equal(498.0, SheetStackLayout.AvailableHeight(m, 578.0, dialog: true, index: 0), 4);
        Assert.Equal(484.0, SheetStackLayout.AvailableHeight(m, 578.0, dialog: true, index: 1), 4);
        Assert.Equal(470.0, SheetStackLayout.AvailableHeight(m, 578.0, dialog: true, index: 2), 4);

        // LayoutTop: bottom-anchored for sheets, centered for dialogs.
        Assert.Equal(280.0, SheetStackLayout.LayoutTop(580.0, 300.0, dialog: false), 4);
        Assert.Equal(140.0, SheetStackLayout.LayoutTop(580.0, 300.0, dialog: true), 4);

        // Breakpoint rule: Dialog at >= 640, Sheet below 640.
        Assert.False(SheetStackLayout.IsDialog(SheetStackMode.Auto, 639.0, 640.0));
        Assert.True(SheetStackLayout.IsDialog(SheetStackMode.Auto, 640.0, 640.0));
        Assert.True(SheetStackLayout.IsDialog(SheetStackMode.Dialog, 360.0, 640.0));
        Assert.False(SheetStackLayout.IsDialog(SheetStackMode.Sheet, 900.0, 640.0));

        // Continuous depth pose (Full): depth 0 at rest, depth 1 aligned to referenceTop - peek, depth 2 aligned to referenceTop - 2*peek.
        var p0 = SheetStackLayout.Pose(m, dialog: false, depth: 0.0, referenceTop: 200.0, ownTop: 260.0, full: true);
        Assert.Equal(0.0, p0.TranslateY, 4);
        Assert.Equal(1.0, p0.Scale, 4);
        Assert.Equal(0.0, p0.Dim, 4);

        var p1 = SheetStackLayout.Pose(m, dialog: false, depth: 1.0, referenceTop: 200.0, ownTop: 260.0, full: true);
        Assert.Equal(200.0 - 260.0 - 10.0, p1.TranslateY, 4);
        Assert.Equal(0.95, p1.Scale, 4);
        Assert.Equal(0.5, p1.Dim, 4);

        var p2Dialog = SheetStackLayout.Pose(m, dialog: true, depth: 2.0, referenceTop: 150.0, ownTop: 190.0, full: true);
        Assert.Equal(150.0 - 190.0 - 28.0, p2Dialog.TranslateY, 4);
        Assert.Equal(0.90, p2Dialog.Scale, 4);
        Assert.Equal(1.0, p2Dialog.Dim, 4);

        // Reduced motion keeps dim only (TranslateY = 0, Scale = 1).
        var pReduced = SheetStackLayout.Pose(m, dialog: false, depth: 1.0, referenceTop: 200.0, ownTop: 260.0, full: false);
        Assert.Equal(0.0, pReduced.TranslateY, 4);
        Assert.Equal(1.0, pReduced.Scale, 4);
        Assert.Equal(0.5, pReduced.Dim, 4);
    }

    [Fact]
    public void SheetStackDragModel_MatchesSlopRubberBandVelocityAndReleaseThresholds()
    {
        var drag = new SheetStackDragModel();
        drag.Press(100.0, 0.0);

        // Within 6px slop: drag does not start.
        Assert.False(drag.Move(105.0, 0.016));
        Assert.False(drag.IsDragging);

        // Past 6px slop: drag starts with anchor at pressY + 6.
        Assert.True(drag.Move(110.0, 0.032));
        Assert.True(drag.IsDragging);
        Assert.Equal(4.0, drag.RawOffset, 4);

        // Two more moves for velocity window (~100ms).
        drag.Move(150.0, 0.082);
        drag.Move(210.0, 0.132);
        double vel = drag.Release(0.132);
        Assert.InRange(vel, 950.0, 1050.0);

        // Stale rest (>100ms before release) clears velocity to 0.
        drag.Press(100.0, 0.0);
        drag.Move(120.0, 0.02);
        drag.Move(160.0, 0.04);
        drag.Move(200.0, 0.06);
        Assert.Equal(0.0, drag.Release(0.25), 4);

        // Display offset: 1:1 downward when dismissible, rubber-band (0.3) upward and when non-dismissible.
        Assert.Equal(80.0, SheetStackDragModel.Display(80.0, 300.0, dismissible: true), 4);
        double up = SheetStackDragModel.Display(-100.0, 300.0, dismissible: true);
        Assert.True(up < 0.0 && up > -35.0, $"Expected upward rubber band, got {up}");
        double nonDismissDown = SheetStackDragModel.Display(100.0, 300.0, dismissible: false);
        Assert.True(nonDismissDown > 0.0 && nonDismissDown < 35.0, $"Expected non-dismissible resistance, got {nonDismissDown}");

        // Release rules: fast downward (>450) dismisses, fast upward (<-450) returns, else > 35% of (H + 24).
        Assert.Equal(SheetStackRelease.Dismiss, SheetStackDragModel.Decide(20.0, 500.0, 300.0, true));
        Assert.Equal(SheetStackRelease.Return, SheetStackDragModel.Decide(200.0, -500.0, 300.0, true));
        Assert.Equal(SheetStackRelease.Return, SheetStackDragModel.Decide(110.0, 0.0, 300.0, true)); // 0.35 * 324 = 113.4
        Assert.Equal(SheetStackRelease.Dismiss, SheetStackDragModel.Decide(120.0, 0.0, 300.0, true));
        Assert.Equal(SheetStackRelease.Return, SheetStackDragModel.Decide(260.0, 900.0, 300.0, false));
    }

    [Fact]
    public void SheetStack_MultiLevelStack_ZeroDomRebuilds_EscapeScrimAndPushingCancel()
    {
        using var host = new SpecialTestHost(width: 780f, height: 640f);
        SheetStack? stack = null;
        var log = new List<SheetStackChangedEventArgs>();
        bool cancelAvatar = false;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new Div
                {
                    Style = "width: 520px; height: 540px;",
                    Children =
                    [
                        new SheetStack
                        {
                            IsContained = true,
                            Mode = SheetStackMode.Sheet,
                            OnReady = s => stack = s,
                            StackChanged = e => log.Add(e),
                            Pushing = e =>
                            {
                                if (cancelAvatar && e.Id == "avatar") e.Cancel = true;
                            },
                            Content = new AwAUI.UI.Button
                            {
                                Attributes = { ["data-open-sheet"] = "account", ["data-slot"] = "test-open" },
                                Children = [new UIText("Open")],
                            },
                            Sheets =
                            [
                                new SheetStackSheet("account", "Account")
                                {
                                    Content = new AwAUI.UI.Button
                                    {
                                        Attributes = { ["data-open-sheet"] = "profile", ["data-slot"] = "test-profile" },
                                        Children = [new UIText("Profile")],
                                    },
                                },
                                new SheetStackSheet("profile", "Your profile")
                                {
                                    BackLabel = "Details",
                                    Content = new AwAUI.UI.Button
                                    {
                                        Attributes = { ["data-open-sheet"] = "avatar", ["data-slot"] = "test-avatar" },
                                        Children = [new UIText("Avatar")],
                                    },
                                },
                                new SheetStackSheet("avatar", "Pick avatar")
                                {
                                    Content = new UIText("Avatar grid"),
                                },
                            ],
                        },
                    ],
                },
            ],
        });

        Assert.NotNull(stack);
        Assert.False(stack!.IsOpen);
        Assert.Equal(SheetStackMode.Sheet, stack.ActualMode);

        // 1. Declarative trigger opens level 1 ("account").
        host.Click(host.FindBySlot("test-open")!);
        Assert.True(stack.IsOpen);
        Assert.Equal(["account"], stack.CurrentStack);
        Assert.Single(log);
        Assert.Equal(SheetStackChangeReason.Push, log[0].Reason);

        var sheetsBeforeAnim = host.FindAllBySlot("arc-sheet-stack-sheet");
        var scrimBeforeAnim = host.FindBySlot("arc-sheet-stack-scrim");
        Assert.Single(sheetsBeforeAnim);
        Assert.NotNull(scrimBeforeAnim);

        // Step full rise animation and confirm ZERO DOM rebuilds (exact same element references).
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        AssertSameElements(sheetsBeforeAnim, host.FindAllBySlot("arc-sheet-stack-sheet"));
        Assert.Same(scrimBeforeAnim, host.FindBySlot("arc-sheet-stack-scrim"));

        // 2. Push level 2 ("profile") -> verify Back pill text "Account", Close aria-label "Close all", depth scaling on L1.
        host.Click(host.FindBySlot("test-profile")!);
        for (int i = 0; i < 65; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(["account", "profile"], stack.CurrentStack);
        var mounted2 = host.FindAllBySlot("arc-sheet-stack-sheet");
        Assert.Equal(2, mounted2.Count);
        string? l1Transform = mounted2[0].GetStyleOverride("transform");
        Assert.NotNull(l1Transform);
        Assert.Contains("scale(0.95)", l1Transform, StringComparison.Ordinal);
        Assert.Equal("Close all", host.FindAllBySlot("arc-sheet-stack-close")[^1].GetAttribute("aria-label"));

        // 3. Cancel Pushing event keeps "avatar" closed.
        cancelAvatar = true;
        Assert.False(stack.Push("avatar"));
        Assert.Equal(["account", "profile"], stack.CurrentStack);

        // Allow push -> 3 levels deep -> L1 scales to 0.90, L2 to 0.95, L3 to 1.0.
        cancelAvatar = false;
        Assert.True(stack.Push("avatar"));
        host.AdvanceClock(16);
        var mounted3 = host.FindAllBySlot("arc-sheet-stack-sheet");
        Assert.Equal(3, mounted3.Count);
        for (int i = 0; i < 65; i++)
        {
            host.AdvanceClock(16);
        }
        AssertSameElements(mounted3, host.FindAllBySlot("arc-sheet-stack-sheet"));
        Assert.Contains("scale(0.9)", mounted3[0].GetStyleOverride("transform") ?? "", StringComparison.Ordinal);
        Assert.Contains("scale(0.95)", mounted3[1].GetStyleOverride("transform") ?? "", StringComparison.Ordinal);

        // 4. Escape pops top level ("avatar") with Reason.Escape.
        host.KeyDown(mounted3[2], PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(["account", "profile"], stack.CurrentStack);
        Assert.Equal(SheetStackChangeReason.Escape, log[^1].Reason);

        // 5. Scrim press pops top level ("profile") with Reason.ScrimPress.
        var scrim = host.FindBySlot("arc-sheet-stack-scrim")!;
        var scrimRect = scrim.GetBoundingClientRect();
        var topLeftScrim = new Point(scrimRect.Left + 12f, scrimRect.Top + 12f);
        host.PointerDown(topLeftScrim);
        host.PointerUp(topLeftScrim);
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(["account"], stack.CurrentStack);
        Assert.Equal(SheetStackChangeReason.ScrimPress, log[^1].Reason);

        // 6. Push profile back, then click Close button -> CloseAll closes every level together.
        Assert.True(stack.Push("profile"));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        var closeBtn = host.FindAllBySlot("arc-sheet-stack-close")[^1];
        host.Click(closeBtn);
        for (int i = 0; i < 50; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(stack.IsOpen);
        Assert.Empty(stack.CurrentStack);
        Assert.Equal(SheetStackChangeReason.CloseAll, log[^1].Reason);
        Assert.Empty(host.FindAllBySlot("arc-sheet-stack-sheet"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SheetStack_PullDownToDismiss_RubberBand_NonDismissible_AndDragExclusion()
    {
        using var host = new SpecialTestHost(width: 600f, height: 600f);
        SheetStack? stack = null;
        SheetStackChangeReason? lastReason = null;

        host.Mount(new Div
        {
            Style = "width: 440px; height: 540px;",
            Children =
            [
                new SheetStack
                {
                    IsContained = true,
                    Mode = SheetStackMode.Sheet,
                    DefaultStack = ["one", "two"],
                    OnReady = s => stack = s,
                    StackChanged = e => lastReason = e.Reason,
                    Sheets =
                    [
                        new SheetStackSheet("one", "First")
                        {
                            Content = new Div { Style = "height: 220px;", Children = [new UIText("Body one")] },
                        },
                        new SheetStackSheet("two", "Second")
                        {
                            Content = new Div
                            {
                                Style = "height: 220px;",
                                Children =
                                [
                                    new Div
                                    {
                                        Attributes = { ["data-sheet-drag-excluded"] = "true", ["data-slot"] = "excluded-zone" },
                                        Style = "height: 44px; width: 100%;",
                                        Children = [new UIText("Excluded control")],
                                    },
                                ],
                            },
                        },
                        new SheetStackSheet("locked", "Locked")
                        {
                            IsDismissible = false,
                            Content = new Div { Style = "height: 220px;", Children = [new UIText("Cannot drag away")] },
                        },
                    ],
                },
            ],
        });

        Assert.NotNull(stack);
        var topSheet = host.FindAllBySlot("arc-sheet-stack-sheet")[^1];
        var headerRect = host.FindAllBySlot("arc-sheet-stack-header")[^1].GetBoundingClientRect();

        // 1. Pressing inside data-sheet-drag-excluded does NOT drag the sheet.
        var exRect = host.FindBySlot("excluded-zone")!.GetBoundingClientRect();
        var exPt = new Point(exRect.Center.X, exRect.Center.Y);
        host.PointerDown(exPt);
        host.PointerMove(new Point(exPt.X, exPt.Y + 140f));
        Assert.False(stack!.IsDragging);
        host.PointerUp(new Point(exPt.X, exPt.Y + 140f));

        // 2. Small pull down (40px) links lower sheet, then springs back on release.
        var startPt = new Point(headerRect.Center.X, headerRect.Center.Y);
        host.PointerDown(startPt);
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X, startPt.Y + 20f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X, startPt.Y + 46f));
        Assert.True(stack.IsDragging);
        Assert.Contains("translateY(40px)", topSheet.GetStyleOverride("transform") ?? "", StringComparison.Ordinal);
        host.AdvanceClock(150); // Wait >100ms so release velocity is 0
        host.PointerUp(new Point(startPt.X, startPt.Y + 46f));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(["one", "two"], stack.CurrentStack);

        // 3. Large pull down (180px > 35% of sheet height) dismisses with Reason.Drag.
        host.PointerDown(startPt);
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X, startPt.Y + 60f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X, startPt.Y + 190f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(startPt.X, startPt.Y + 190f));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(["one"], stack.CurrentStack);
        Assert.Equal(SheetStackChangeReason.Drag, lastReason);

        // 4. Non-dismissible sheet resists drag and refuses to dismiss.
        Assert.True(stack.Push("locked"));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        var lockedHeader = host.FindAllBySlot("arc-sheet-stack-header")[^1].GetBoundingClientRect();
        var lockStart = new Point(lockedHeader.Center.X, lockedHeader.Center.Y);
        host.PointerDown(lockStart);
        host.AdvanceClock(16);
        host.PointerMove(new Point(lockStart.X, lockStart.Y + 180f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(lockStart.X, lockStart.Y + 180f));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(["one", "locked"], stack.CurrentStack);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SheetStack_AutoBreakpoint_AndReducedOffMotionCompliance()
    {
        // Narrow (360px < 640px) => Sheet mode with grabber.
        using (var narrowHost = new SpecialTestHost(width: 500f, height: 600f))
        {
            SheetStack? stack = null;
            narrowHost.Mount(new Div
            {
                Style = "width: 360px; height: 540px;",
                Children =
                [
                    new SheetStack
                    {
                        IsContained = true,
                        Mode = SheetStackMode.Auto,
                        DefaultStack = ["a"],
                        OnReady = s => stack = s,
                        Sheets = [new SheetStackSheet("a", "Order 1042") { Content = new UIText("Latte") }],
                    },
                ],
            });
            Assert.Equal(SheetStackMode.Sheet, stack!.ActualMode);
            Assert.NotNull(narrowHost.FindBySlot("arc-sheet-stack-grabber"));
        }

        // Wide (720px >= 640px) => Dialog mode without grabber.
        using (var wideHost = new SpecialTestHost(width: 800f, height: 600f))
        {
            SheetStack? stack = null;
            wideHost.Mount(new Div
            {
                Style = "width: 720px; height: 540px;",
                Children =
                [
                    new SheetStack
                    {
                        IsContained = true,
                        Mode = SheetStackMode.Auto,
                        DefaultStack = ["a"],
                        OnReady = s => stack = s,
                        Sheets = [new SheetStackSheet("a", "Studio B") { Content = new UIText("Settings") }],
                    },
                ],
            });
            Assert.Equal(SheetStackMode.Dialog, stack!.ActualMode);
            Assert.Null(wideHost.FindBySlot("arc-sheet-stack-grabber"));
        }

        // Reduced motion: lower level does not shrink (scale(1)) and keeps dim only.
        using (var reducedHost = new SpecialTestHost(width: 500f, height: 600f))
        {
            reducedHost.Mount(new Div
            {
                Style = "width: 360px; height: 540px;",
                Children =
                [
                    new SheetStack
                    {
                        IsContained = true,
                        Mode = SheetStackMode.Sheet,
                        MotionLevel = ArcMotionLevel.Reduced,
                        DefaultStack = ["a", "b"],
                        Sheets =
                        [
                            new SheetStackSheet("a", "First") { Content = new UIText("One") },
                            new SheetStackSheet("b", "Second") { Content = new UIText("Two") },
                        ],
                    },
                ],
            });
            var sheets = reducedHost.FindAllBySlot("arc-sheet-stack-sheet");
            Assert.Equal(2, sheets.Count);
            string transform = sheets[0].GetStyleOverride("transform") ?? sheets[0].InlineStyle ?? "";
            Assert.Contains("scale(1)", transform, StringComparison.Ordinal);
            var dimEl = sheets[0].FindDescendantBySlot("arc-sheet-stack-dim")!;
            string dimOpacity = dimEl.GetStyleOverride("opacity") ?? dimEl.InlineStyle ?? "";
            Assert.Contains("0.5", dimOpacity, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void SheetStack_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: 3-level stacked Sheet mode (Account -> Profile -> Pick avatar) on left
        //    + 2-level Dialog mode (Studio B -> Release Studio B?) on right!
        RenderVisualShot(
            Path.Combine(ShotDir, "SheetStack_default.png"),
            width: 1080f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 28px;",
                Children =
                [
                    new Div
                    {
                        Class = "overflow-hidden rounded-surface border border-border bg-surface-muted",
                        Style = "width: 440px; height: 560px;",
                        Children =
                        [
                            new SheetStack
                            {
                                IsContained = true,
                                Mode = SheetStackMode.Sheet,
                                DefaultStack = ["account", "profile", "avatar"],
                            },
                        ],
                    },
                    BuildDialogsPreviewStage(width: 560, height: 560, initialStack: ["studio", "release"]),
                ],
            });

        // 2. Interactive Light state: Mid-drag pull-down on top sheet (left) showing linked depth un-recession,
        //    vertical pull offset, and grabber + mid-push 2-level Profile edit sheet with Ridge avatar & inputs (right).
        RenderVisualShot(
            Path.Combine(ShotDir, "SheetStack_interactive.png"),
            width: 1080f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 28px;",
                Children =
                [
                    new Div
                    {
                        Class = "overflow-hidden rounded-surface border border-border bg-surface-muted",
                        Style = "width: 460px; height: 560px;",
                        Children =
                        [
                            new SheetStack
                            {
                                IsContained = true,
                                Mode = SheetStackMode.Sheet,
                                DefaultStack = ["account", "profile"],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "overflow-hidden rounded-surface border border-border bg-surface-muted",
                        Style = "width: 520px; height: 560px;",
                        Children =
                        [
                            new SheetStack
                            {
                                IsContained = true,
                                Mode = SheetStackMode.Sheet,
                                DefaultStack = ["account", "profile"],
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var stacks = FindAllBySlot(root.RootElement, "arc-sheet-stack");
                // Left stack: pull top sheet ("profile") down 108px and hold mid-drag so linked L1 scales & rises smoothly!
                var leftHeaders = FindAllBySlot(stacks[0], "arc-sheet-stack-header");
                var hr = leftHeaders[^1].GetBoundingClientRect();
                var p0 = new Point(hr.Center.X, hr.Center.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, p0, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                clock.Advance(TimeSpan.FromMilliseconds(16));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(p0.X, p0.Y + 42f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();
                clock.Advance(TimeSpan.FromMilliseconds(16));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(p0.X, p0.Y + 114f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();
            });

        // 3. Dark theme state: Dark 3-level Sheet mode (Avatar picker with 4 procedural vector artworks)
        //    + Dark 2-level Dialog mode (Studio B with Monitor volume slider & confirmation).
        RenderVisualShot(
            Path.Combine(ShotDir, "SheetStack_dark.png"),
            width: 1080f,
            height: 620f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 28px;",
                Children =
                [
                    new Div
                    {
                        Class = "overflow-hidden rounded-surface border border-border bg-surface-muted",
                        Style = "width: 460px; height: 560px;",
                        Children =
                        [
                            new SheetStack
                            {
                                IsContained = true,
                                Mode = SheetStackMode.Sheet,
                                DefaultStack = ["account", "profile", "avatar"],
                            },
                        ],
                    },
                    BuildDialogsPreviewStage(width: 540, height: 560, initialStack: ["studio"]),
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "SheetStack_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SheetStack_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "SheetStack_dark.png")));
    }

    private static Node BuildDialogsPreviewStage(int width, int height, IReadOnlyList<string> initialStack) => new Div
    {
        Class = "overflow-hidden rounded-surface border border-border bg-surface-muted",
        Style = FormattableString.Invariant($"width: {width}px; height: {height}px;"),
        Children =
        [
            new SheetStack
            {
                IsContained = true,
                Mode = SheetStackMode.Dialog,
                DefaultStack = initialStack,
                Labels = new SheetStackLabels { Close = "Done", CloseAll = "Done with all" },
                Content = new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Children = [new UIText("Room settings")],
                },
                Sheets =
                [
                    new SheetStackSheet("studio", "Studio B")
                    {
                        Description = "Booked until 4 p.m. by the podcast team.",
                        Content = new Div
                        {
                            Class = "flex flex-col",
                            Style = "gap: 12px;",
                            Children =
                            [
                                new UIText("Monitor volume") { Class = "text-sm font-medium text-foreground" },
                                new ArcSlider { Min = 0.0, Max = 100.0, Value = 60.0 },
                                new Div
                                {
                                    Class = "flex items-start",
                                    Children =
                                    [
                                        new ArcButton
                                        {
                                            Variant = ButtonVariant.Danger,
                                            Children = [new UIText("Release the room")],
                                        },
                                    ],
                                },
                            ],
                        },
                    },
                    new SheetStackSheet("release", "Release Studio B?")
                    {
                        IsDismissible = false,
                        Description = "The remaining 90 minutes go back to the shared calendar.",
                        Footer = new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new ArcButton { Variant = ButtonVariant.Ghost, Children = [new UIText("Keep it")] },
                                new ArcButton { Variant = ButtonVariant.Danger, Children = [new UIText("Release")] },
                            ],
                        },
                    },
                ],
            },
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

file static class ElementSearchExtensions
{
    public static Element? FindDescendantBySlot(this Element root, string slot)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                return e;
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return null;
    }
}
