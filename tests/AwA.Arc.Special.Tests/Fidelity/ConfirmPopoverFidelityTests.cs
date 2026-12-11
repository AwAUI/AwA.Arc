using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class ConfirmPopoverFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ConfirmPopoverLayout_FlipsOnViewportEdge_AndAlignsDirectionalCaret()
    {
        var viewport = new Rect(0f, 0f, 800f, 600f);
        var panelSize = new Size(304f, 148f);

        // 1. Centered below trigger with plenty of room -> stays Bottom, caret centered on trigger
        var centerAnchor = new Rect(360f, 200f, 80f, 36f);
        var bottomResult = ConfirmPopoverLayout.Compute(
            centerAnchor, panelSize, viewport,
            ConfirmPopoverPlacement.Bottom, ConfirmPopoverAlignment.Center,
            sideOffset: 6f, showArrow: true, cornerRadius: 26f);

        Assert.Equal(ConfirmPopoverPlacement.Bottom, bottomResult.ActualSide);
        Assert.Equal(centerAnchor.Bottom + 6f + ConfirmPopoverTokens.ArrowHeight, bottomResult.Y, 1);
        Assert.Equal(centerAnchor.Center.X - bottomResult.X, bottomResult.ArrowCenterOffset, 1);
        Assert.Equal(0f, bottomResult.OriginY, 1);

        // 2. Near bottom edge -> automatically flips Bottom -> Top
        var nearBottomAnchor = new Rect(360f, 540f, 80f, 36f);
        var flippedTop = ConfirmPopoverLayout.Compute(
            nearBottomAnchor, panelSize, viewport,
            ConfirmPopoverPlacement.Bottom, ConfirmPopoverAlignment.Center,
            sideOffset: 6f, showArrow: true, cornerRadius: 26f);

        Assert.Equal(ConfirmPopoverPlacement.Top, flippedTop.ActualSide);
        Assert.True(flippedTop.Y + panelSize.Height < nearBottomAnchor.Top);
        Assert.Equal(panelSize.Height, flippedTop.OriginY, 1);

        // 3. End-aligned near left edge -> clamps inside viewportPadding and keeps caret inside rounded corners
        var leftEdgeAnchor = new Rect(12f, 200f, 36f, 36f);
        var clamped = ConfirmPopoverLayout.Compute(
            leftEdgeAnchor, panelSize, viewport,
            ConfirmPopoverPlacement.Bottom, ConfirmPopoverAlignment.End,
            sideOffset: 6f, showArrow: true, cornerRadius: 26f);

        Assert.Equal(ConfirmPopoverTokens.ViewportPadding, clamped.X, 1);
        float minCaret = 26f + ConfirmPopoverTokens.ArrowWidth * 0.5f + ConfirmPopoverTokens.ArrowFillet + 2f;
        Assert.True(clamped.ArrowCenterOffset >= minCaret - 0.5f);

        // 4. Travel offset points toward trigger on every side
        Assert.Equal((0f, -5f), ConfirmPopoverLayout.TravelOffset(ConfirmPopoverPlacement.Bottom, 5.0));
        Assert.Equal((0f, 5f), ConfirmPopoverLayout.TravelOffset(ConfirmPopoverPlacement.Top, 5.0));
        Assert.Equal((5f, 0f), ConfirmPopoverLayout.TravelOffset(ConfirmPopoverPlacement.Left, 5.0));
        Assert.Equal((-5f, 0f), ConfirmPopoverLayout.TravelOffset(ConfirmPopoverPlacement.Right, 5.0));
    }

    [Fact]
    public void ConfirmPopoverMotion_MatchesOfficialCssSpring_Reversal_AndMotionLevels()
    {
        // Official 37-stop CssSpring curve: starts at 0, slight ~1.0062 overshoot, settles at 1.0
        Assert.Equal(0.0, ConfirmPopoverMotionEngine.EaseCssSpring(0.0), 4);
        Assert.InRange(ConfirmPopoverMotionEngine.EaseCssSpring(0.67), 1.004, 1.007);
        Assert.Equal(1.0, ConfirmPopoverMotionEngine.EaseCssSpring(1.0), 4);

        // Full motion entrance: starts at travel=5, scale=0.97, opacity=0; settles to 0, 1, 1
        var engine = new ConfirmPopoverMotionEngine();
        engine.StartOpen(ArcMotionLevel.Full);
        Assert.Equal(0.0, engine.Opacity, 4);
        Assert.Equal(5.0, engine.Travel, 4);
        Assert.Equal(0.97, engine.Scale, 4);

        // Step 80ms: opacity mid-fade, scale rising
        engine.Step(80.0, ArcMotionLevel.Full);
        Assert.InRange(engine.Opacity, 0.5, 0.99);
        Assert.InRange(engine.Scale, 0.971, 1.005);

        // Settle full 580ms
        for (int i = 0; i < 40; i++) engine.Step(16.0, ArcMotionLevel.Full);
        Assert.Equal(1.0, engine.Opacity, 4);
        Assert.Equal(0.0, engine.Travel, 3);
        Assert.Equal(1.0, engine.Scale, 4);

        // Mid-flight close -> reopen reverses smoothly without resetting opacity to 0
        Assert.False(engine.StartClose(ArcMotionLevel.Full, confirmed: false));
        engine.Step(80.0, ArcMotionLevel.Full);
        double midOpacity = engine.Opacity;
        Assert.InRange(midOpacity, 0.05, 0.95);

        engine.StartOpen(ArcMotionLevel.Full);
        Assert.Equal(midOpacity, engine.Opacity, 3);

        // Reduced motion: fade only (travel=0, scale=1)
        var reduced = new ConfirmPopoverMotionEngine();
        reduced.StartOpen(ArcMotionLevel.Reduced);
        Assert.Equal(0.0, reduced.Travel, 4);
        Assert.Equal(1.0, reduced.Scale, 4);
        Assert.Equal(0.0, reduced.Opacity, 4);
        for (int i = 0; i < 10; i++) reduced.Step(16.0, ArcMotionLevel.Reduced);
        Assert.Equal(1.0, reduced.Opacity, 4);

        // Off motion: immediate snap on both open and close
        var off = new ConfirmPopoverMotionEngine();
        off.StartOpen(ArcMotionLevel.Off);
        Assert.Equal(1.0, off.Opacity, 4);
        Assert.True(off.StartClose(ArcMotionLevel.Off, confirmed: false));
        Assert.Equal(0.0, off.Opacity, 4);
    }

    [Fact]
    public async Task ConfirmPopover_Trigger_Escape_OutsideClick_FocusAndCommand_MatchOfficialBehavior()
    {
        using var host = new SpecialTestHost(width: 800f, height: 600f);
        int confirmed = 0;
        int commandRuns = 0;
        ConfirmPopoverCancelledEventArgs? lastCancel = null;
        ConfirmPopover? instance = null;

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-8",
            Children =
            [
                new Div
                {
                    Id = "outside-target",
                    Class = "px-3 py-2",
                    Style = "position: absolute; left: 20px; top: 20px;",
                    Children = [new UIText("Outside area")],
                },
                new ConfirmPopover
                {
                    Title = "Delete these notes?",
                    Message = "They are removed for everyone in the workspace.",
                    ConfirmText = "Delete",
                    CancelText = "Cancel",
                    Command = new TestCommand(() => commandRuns++),
                    OnConfirm = () => confirmed++,
                    OnCancelled = e => lastCancel = e,
                    OnReady = c => instance = c,
                },
            ],
        });

        Assert.NotNull(instance);
        var trigger = host.FindBySlot("arc-confirm-popover-trigger")!;
        Assert.Equal("false", trigger.GetAttribute("aria-expanded"));

        // 1. Click trigger -> opens with focus on Cancel
        host.Click(trigger);
        Assert.True(instance!.IsOpenState);
        Assert.Equal("true", trigger.GetAttribute("aria-expanded"));
        var cancelBtn = host.FindBySlot("arc-confirm-popover-cancel")!;
        var confirmBtn = host.FindBySlot("arc-confirm-popover-confirm")!;
        Assert.Same(cancelBtn, host.Focused);

        // 2. Zero DOM rebuilds across entrance animation frames
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 2);
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Escape cancels with Reason.Escape and returns focus to trigger
        host.KeyDown(cancelBtn, PhysicalKey.Escape, "Escape");
        Assert.False(instance.IsOpenState);
        Assert.NotNull(lastCancel);
        Assert.Equal(ConfirmPopoverDismissReason.Escape, lastCancel!.Reason);
        Assert.Same(trigger, host.Focused);
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);
        Assert.Null(host.FindBySlot("arc-confirm-popover-panel"));

        // 4. Open again -> Outside click dismisses with Reason.PressOutside
        host.Click(trigger);
        Assert.True(instance.IsOpenState);
        var outsideEl = host.FindById("outside-target")!;
        host.Click(outsideEl);
        Assert.False(instance.IsOpenState);
        Assert.Equal(ConfirmPopoverDismissReason.PressOutside, lastCancel!.Reason);
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);

        // 5. Open again -> Click Confirm fires OnConfirm + Command
        host.Click(trigger);
        host.Click(host.FindBySlot("arc-confirm-popover-confirm")!);
        Assert.False(instance.IsOpenState);
        Assert.Equal(1, confirmed);
        Assert.Equal(1, commandRuns);
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);

        // 6. ConfirmAsync task completes with true on confirm and false on cancel
        var t1 = instance.ConfirmAsync();
        host.Frame();
        Assert.True(instance.IsOpenState);
        instance.Confirm();
        host.Frame();
        Assert.True(t1.IsCompleted);
        Assert.True(await t1);
        for (int i = 0; i < 14; i++) host.AdvanceClock(16);

        var t2 = instance.ConfirmAsync();
        host.Frame();
        instance.Close();
        host.Frame();
        Assert.True(t2.IsCompleted);
        Assert.False(await t2);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ConfirmPopover_AsyncHandler_SpinsWithoutDomRebuilds_ShakesOnFailure_AndClosesOnSuccess()
    {
        using var host = new SpecialTestHost(width: 800f, height: 600f);
        TaskCompletionSource<bool>? work = null;
        int confirmed = 0;
        ConfirmPopover? instance = null;

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-8",
            Children =
            [
                new ConfirmPopover
                {
                    Title = "Revoke this API key?",
                    Message = "Apps that use it stop working at once.",
                    ConfirmText = "Revoke key",
                    ConfirmHandler = () =>
                    {
                        work = new TaskCompletionSource<bool>();
                        return work.Task;
                    },
                    OnConfirm = () => confirmed++,
                    OnReady = c => instance = c,
                },
            ],
        });

        var trigger = host.FindBySlot("arc-confirm-popover-trigger")!;
        host.Click(trigger);
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);

        var confirmBtn = host.FindBySlot("arc-confirm-popover-confirm")!;
        var cancelBtn = host.FindBySlot("arc-confirm-popover-cancel")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);

        // Start async work -> IsBusy true, Cancel disabled, spinner runs 30 frames with ZERO DOM rebuilds
        host.Click(confirmBtn);
        Assert.True(instance!.IsBusy);
        Assert.True(cancelBtn.IsDisabled);
        Assert.Equal("true", confirmBtn.GetAttribute("aria-busy"));

        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // Failure keeps popover open, re-enables Cancel, focuses Confirm, runs shake with zero DOM rebuilds
        work!.SetResult(false);
        host.Frame();
        Assert.False(instance.IsBusy);
        Assert.True(instance.IsOpenState);
        Assert.False(cancelBtn.IsDisabled);
        Assert.Equal(0, confirmed);
        Assert.Same(confirmBtn, host.Focused);

        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // Second attempt succeeds -> closes and fires OnConfirm
        host.Click(confirmBtn);
        Assert.True(instance.IsBusy);
        work!.SetResult(true);
        host.Frame();
        Assert.False(instance.IsOpenState);
        Assert.Equal(1, confirmed);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ConfirmPopover_SafeAccentTone_NullIcon_ArrowNavigation_AndTypedPhrase()
    {
        using var host = new SpecialTestHost(width: 800f, height: 600f);
        int confirmed = 0;

        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-8",
            Children =
            [
                new ConfirmPopover
                {
                    Title = "Publish to the help center?",
                    Message = "Readers see it right away.",
                    ConfirmText = "Publish",
                    IsDestructive = false,
                    InitialFocus = ConfirmPopoverFocus.Confirm,
                    Icon = null,
                    OnConfirm = () => confirmed++,
                },
            ],
        });

        host.Click(host.FindBySlot("arc-confirm-popover-trigger")!);
        var panel = host.FindBySlot("arc-confirm-popover-panel")!;
        var cancelBtn = host.FindBySlot("arc-confirm-popover-cancel")!;
        var confirmBtn = host.FindBySlot("arc-confirm-popover-confirm")!;

        Assert.Equal("accent", panel.GetAttribute("data-tone"));
        Assert.Equal("false", panel.GetAttribute("data-has-icon"));
        Assert.Null(host.FindBySlot("arc-confirm-popover-mark"));
        Assert.Equal("primary", confirmBtn.GetAttribute("data-variant"));
        Assert.Same(confirmBtn, host.Focused);

        // Left/Right arrow navigation between Confirm and Cancel
        host.KeyDown(confirmBtn, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Same(cancelBtn, host.Focused);
        host.KeyDown(cancelBtn, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Same(confirmBtn, host.Focused);
        Assert.Empty(host.Diagnostics);

        // Typed confirmation phrase gate
        using var typedHost = new SpecialTestHost(width: 800f, height: 600f);
        int typedConfirmed = 0;
        typedHost.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center p-8",
            Children =
            [
                new ConfirmPopover
                {
                    Title = "Delete production database?",
                    Message = "All tables will be erased.",
                    ConfirmText = "Delete",
                    RequireConfirmationText = "DELETE",
                    OnConfirm = () => typedConfirmed++,
                },
            ],
        });

        typedHost.Click(typedHost.FindBySlot("arc-confirm-popover-trigger")!);
        var typedConfirmBtn = typedHost.FindBySlot("arc-confirm-popover-confirm")!;
        var phraseInput = typedHost.FindBySlot("arc-confirm-popover-input")!;
        Assert.True(typedConfirmBtn.IsDisabled);
        Assert.Same(phraseInput, typedHost.Focused);

        typedHost.TypeText("DELETE");
        Assert.False(typedConfirmBtn.IsDisabled);
        typedHost.Click(typedConfirmBtn);
        Assert.Equal(1, typedConfirmed);
        Assert.Empty(typedHost.Diagnostics);
    }

    [Fact]
    public void ConfirmPopover_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview row ("Quarterly planning notes" + End-aligned Destructive popover)
        //    + Official Attached Publish button ("Publish to the help center?" Top-placed Accent popover with Send icon)
        RenderVisualShot(
            Path.Combine(ShotDir, "ConfirmPopover_default.png"),
            width: 820f,
            height: 440f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-between bg-background",
                Style = "padding: 40px 44px;",
                Children =
                [
                    // Left: Official Preview row at top-left so popover opens cleanly below with End alignment
                    new Div
                    {
                        Class = "flex items-center justify-between rounded-control bg-surface-muted",
                        Style = "width: 356px; padding: 10px 14px; margin-top: 8px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col",
                                Style = "gap: 2px;",
                                Children =
                                [
                                    new UIText("Quarterly planning notes") { Class = "text-sm font-medium text-foreground" },
                                    new UIText("Edited by Mira Holt, 2 hours ago") { Class = "text-xs text-muted" },
                                ],
                            },
                            new ConfirmPopover
                            {
                                IsOpen = true,
                                Title = "Delete these notes?",
                                Message = "They are removed for everyone in the workspace.",
                                ConfirmText = "Delete",
                                Alignment = ConfirmPopoverAlignment.End,
                                Placement = ConfirmPopoverPlacement.Bottom,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    IsPressScaleEnabled = false,
                                    Class = "px-2",
                                    Children = [new AwAUI.UI.Svg(ArcIcons.Trash2) { Class = "size-4 shrink-0" }],
                                },
                            },
                        ],
                    },
                    // Right: Official Attached "Publish" button lower down so popover opens cleanly on Top!
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "margin-top: 230px; margin-right: 110px;",
                        Children =
                        [
                            new ConfirmPopover
                            {
                                IsOpen = true,
                                Title = "Publish to the help center?",
                                Message = "Readers see it right away.",
                                ConfirmText = "Publish",
                                IsDestructive = false,
                                InitialFocus = ConfirmPopoverFocus.Confirm,
                                Icon = ArcIcons.Send,
                                Placement = ConfirmPopoverPlacement.Top,
                                Alignment = ConfirmPopoverAlignment.Center,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    IsPressScaleEnabled = false,
                                    Children = [new UIText("Publish")],
                                },
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light state:
        //    Left: Async Revoke API key in active busy spinner state (ConfirmHandler pending, Cancel disabled, spinning vector arc!)
        //    Right: Warning tone + Typed confirmation phrase ("DELETE") active interactive popover
        var pendingRevoke = new TaskCompletionSource<bool>();
        ConfirmPopover? asyncPopover = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ConfirmPopover_interactive.png"),
            width: 820f,
            height: 440f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-between bg-background",
                Style = "padding: 40px 88px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Style = "margin-top: 16px;",
                        Children =
                        [
                            new UIText("Async ConfirmHandler (spinning)") { Class = "text-xs font-medium text-muted" },
                            new ConfirmPopover
                            {
                                IsOpen = true,
                                Title = "Revoke this API key?",
                                Message = "Apps that use it stop working at once.",
                                ConfirmText = "Revoke key",
                                Placement = ConfirmPopoverPlacement.Bottom,
                                ConfirmHandler = () => pendingRevoke.Task,
                                OnReady = c => asyncPopover = c,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Danger,
                                    IsPressScaleEnabled = false,
                                    Children = [new UIText("Revoke key")],
                                },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3",
                        Style = "margin-top: 16px;",
                        Children =
                        [
                            new UIText("Warning tone + Typed confirmation") { Class = "text-xs font-medium text-muted" },
                            new ConfirmPopover
                            {
                                IsOpen = true,
                                Title = "Reset staging cluster?",
                                Message = "All ephemeral preview databases will be recreated.",
                                ConfirmText = "Reset cluster",
                                Tone = ConfirmPopoverTone.Warning,
                                Placement = ConfirmPopoverPlacement.Bottom,
                                RequireConfirmationText = "RESET",
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    IsPressScaleEnabled = false,
                                    Children = [new UIText("Reset staging")],
                                },
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Start async ConfirmHandler so spinner cross-fades in and rotates mid-arc!
                asyncPopover!.Confirm();
                runFrame();
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Dark appearance showing Destructive Preview row (left) & Accent Publish (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "ConfirmPopover_dark.png"),
            width: 820f,
            height: 440f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-between bg-background",
                Style = "padding: 40px 44px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between rounded-control bg-surface-muted",
                        Style = "width: 356px; padding: 10px 14px; margin-top: 8px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col",
                                Style = "gap: 2px;",
                                Children =
                                [
                                    new UIText("Quarterly planning notes") { Class = "text-sm font-medium text-foreground" },
                                    new UIText("Edited by Mira Holt, 2 hours ago") { Class = "text-xs text-muted" },
                                ],
                            },
                            new ConfirmPopover
                            {
                                IsOpen = true,
                                Title = "Delete these notes?",
                                Message = "They are removed for everyone in the workspace.",
                                ConfirmText = "Delete",
                                Alignment = ConfirmPopoverAlignment.End,
                                Placement = ConfirmPopoverPlacement.Bottom,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    IsPressScaleEnabled = false,
                                    Class = "px-2",
                                    Children = [new AwAUI.UI.Svg(ArcIcons.Trash2) { Class = "size-4 shrink-0" }],
                                },
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center",
                        Style = "margin-top: 230px; margin-right: 110px;",
                        Children =
                        [
                            new ConfirmPopover
                            {
                                IsOpen = true,
                                Title = "Publish to the help center?",
                                Message = "Readers see it right away.",
                                ConfirmText = "Publish",
                                IsDestructive = false,
                                InitialFocus = ConfirmPopoverFocus.Confirm,
                                Icon = ArcIcons.Send,
                                Placement = ConfirmPopoverPlacement.Top,
                                Alignment = ConfirmPopoverAlignment.Center,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Primary,
                                    IsPressScaleEnabled = false,
                                    Children = [new UIText("Publish")],
                                },
                            },
                        ],
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ConfirmPopover_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ConfirmPopover_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ConfirmPopover_dark.png")));
    }

    [Fact]
    public void ConfirmPopover_EntranceFade_DoesNotClipShadowOrCaretToPanelRect()
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light });

        const float width = 560f;
        const float height = 360f;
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

        ConfirmPopover? popover = null;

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
            root.Mount(new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background",
                Style = "padding-top: 40px;",
                Children =
                [
                    new ConfirmPopover
                    {
                        Title = "Delete these notes?",
                        Message = "They are removed for everyone in the workspace.",
                        ConfirmText = "Delete",
                        Alignment = ConfirmPopoverAlignment.Center,
                        Placement = ConfirmPopoverPlacement.Bottom,
                        OnReady = c => popover = c,
                    },
                ],
            });
            RunFrames();

            // Open via normal entrance animation and step into mid-fade (opacity < 1.0)
            Assert.NotNull(popover);
            popover!.Open();
            RunFrames();
            for (int i = 0; i < 3; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames();
            }

            Element? panel = FindElementBySlot(root.RootElement, "arc-confirm-popover-panel");
            Assert.NotNull(panel);
            Rect panelRect = panel!.GetBoundingClientRect();
            Assert.True(panelRect.Width > 100f && panelRect.Height > 80f);

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            Color bg = ArcThemeManager.PeekTokens().Background;
            target.Render(pipeline.Frame, new RenderOptions(bg));

            // 1. Floating shadow must continue smoothly BELOW panelRect.Bottom during the opacity fade
            //    (previously PushLayer clipped tightly to panel.Border, causing hard rectangular corner edges).
            var bmp = target.Bitmap;
            byte bgR = (byte)Math.Clamp((int)MathF.Round(bg.R * 255f), 0, 255);
            int midX = (int)MathF.Round((panelRect.Left + panelRect.Width * 0.5f) * scale);
            int belowY = (int)MathF.Round((panelRect.Bottom + 6f) * scale);
            byte shadowBelowR = ReadPixelR(bmp, midX, belowY);
            Assert.True(
                shadowBelowR < bgR - 2,
                $"Expected soft floating shadow below panel bottom during entrance fade, but pixel at ({midX},{belowY}) had R={shadowBelowR} vs bgR={bgR}.");

            // 2. Shadow must also continue smoothly past panelRect.Right near the lower-right corner
            //    so the corner shadow is not sliced into a sharp rectangle.
            int rightOutX = (int)MathF.Round((panelRect.Right + 5f) * scale);
            int lowerY = (int)MathF.Round((panelRect.Bottom - 8f) * scale);
            byte shadowRightR = ReadPixelR(bmp, rightOutX, lowerY);
            Assert.True(
                shadowRightR < bgR - 1,
                $"Expected soft floating shadow past panel right edge during entrance fade, but pixel at ({rightOutX},{lowerY}) had R={shadowRightR} vs bgR={bgR}.");

            // 3. Directional top caret extends above panelRect.Top and must not be clipped off during fade.
            int caretY = (int)MathF.Round((panelRect.Top - 3f) * scale);
            bool foundCaretBorder = false;
            for (int dx = -12; dx <= 12; dx++)
            {
                if (ReadPixelR(bmp, midX + dx, caretY) < bgR - 3)
                {
                    foundCaretBorder = true;
                    break;
                }
            }
            Assert.True(foundCaretBorder, $"Expected directional caret pixels above panel top (y={caretY}) during entrance fade.");

            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static Element? FindElementBySlot(Element root, string slot)
    {
        if (string.Equals(root.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
        {
            return root;
        }
        foreach (var child in root.Children)
        {
            if (FindElementBySlot(child, slot) is { } found)
            {
                return found;
            }
        }
        return null;
    }

    private static byte ReadPixelR(AwAUI.Graphics.Bitmap bmp, int x, int y)
    {
        Color c = bmp.GetPixel(x, y);
        return (byte)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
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

    private sealed class TestCommand : ICommand
    {
        private readonly Action _run;
        public TestCommand(Action run) => _run = run;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _run();
    }
}
