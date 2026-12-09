using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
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

[Collection("SpecialTheme")]
public sealed class ActionMorphFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ActionMorphTokens_AndSprings_MatchOfficialSpecification()
    {
        Assert.Equal(56.0, ActionMorphTokens.ButtonSize);
        Assert.Equal(22.0, ActionMorphTokens.ButtonGlyphSize);
        Assert.Equal(2.0, ActionMorphTokens.ButtonGlyphStroke);
        Assert.Equal(28.0, ActionMorphTokens.ButtonRadius);
        Assert.Equal(24.0, ActionMorphTokens.PanelRadius);
        Assert.Equal(256.0, ActionMorphTokens.MenuWidth);
        Assert.Equal(320.0, ActionMorphTokens.ComposerWidth);
        Assert.Equal(16.0, ActionMorphTokens.ViewportMargin);
        Assert.Equal(88.0, ActionMorphTokens.MultilineHeight);
        Assert.Equal(36.0, ActionMorphTokens.ChoicesHeight);
        Assert.Equal(36.0, ActionMorphTokens.FooterHeight);

        Assert.Equal(SpringSpec.FromVisual(0.46, 0.0), ActionMorphTokens.GrowSpring);
        Assert.Equal(SpringSpec.FromVisual(0.38, 0.0), ActionMorphTokens.FoldSpring);
        Assert.Equal(SpringSpec.FromVisual(0.40, 0.0), ActionMorphTokens.SlideSpring);
        Assert.Equal(SpringSpec.FromVisual(0.38, 0.05), ActionMorphTokens.RowSpring);
        Assert.Equal(SpringSpec.FromVisual(0.28, 0.0), ActionMorphTokens.HighlightSpring);
        Assert.Equal(SpringSpec.FromVisual(0.28, 0.0), ActionMorphTokens.GlideSpring);
        Assert.Equal(SpringSpec.FromPhysical(900.0, 57.0), ActionMorphTokens.ShakeSpring);

        // Easing boundaries and monotonicity
        Assert.Equal(0.0, ActionMorphTokens.EaseOut(0.0), 6);
        Assert.Equal(1.0, ActionMorphTokens.EaseOut(1.0), 6);
        Assert.True(ActionMorphTokens.EaseEnter(0.5) > 0.7);
        Assert.True(ActionMorphTokens.EaseStandard(0.5) > 0.6);

        // Derived palette in Light & Dark
        var lightTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light });
        var lightPal = ActionMorphTokens.ResolvePalette(lightTokens);
        Assert.Equal(lightTokens.Background, lightPal.SuccessGlyph);
        Assert.InRange(lightPal.HighlightFill.A, 0.06f, 0.07f);
        Assert.InRange(lightPal.ChoicesTrackFill.A, 0.045f, 0.055f);

        var darkTokens = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        var darkPal = ActionMorphTokens.ResolvePalette(darkTokens);
        Assert.Equal(darkTokens.Background, darkPal.SuccessGlyph);
    }

    [Fact]
    public void ActionMorphAnimator_SpringsSizeRadiusShadow_BlurCrossfade_Shake_AndCheckDraw()
    {
        var tokens = ArcDesignTokens.Compute(ArcThemeState.Default);
        var anim = new ActionMorphAnimator();
        anim.SyncSurfaceTarget(56, 56, 28, ActionMorphTokens.GrowSpring, ArcMotionLevel.Full, jump: true);
        anim.SyncSurfaceAppearance(tokens.Accent, isOpen: false, ArcMotionLevel.Full, jump: true);

        // Expand Button -> Menu
        anim.SyncSurfaceTarget(256, 220, 24, ActionMorphTokens.GrowSpring, ArcMotionLevel.Full, jump: false);
        anim.SyncSurfaceAppearance(tokens.SurfaceRaised, isOpen: true, ArcMotionLevel.Full, jump: false);
        anim.TransitionView(ActionMorphView.Button, ActionMorphView.Menu, ActionMorphFaceEntry.Scale, ArcMotionLevel.Full, actionCount: 3);

        // Mid-animation at 96 ms (6 frames)
        for (int i = 0; i < 6; i++)
        {
            anim.Step(0.016);
        }
        Assert.InRange(anim.Width, 95.0, 240.0);
        Assert.InRange(anim.Height, 90.0, 205.0);
        Assert.InRange(anim.Radius, 24.0, 28.0);
        Assert.InRange(anim.ShadowElevation, 0.1, 0.9);
        Assert.True(anim.MenuFace.Blur > 0.5 && anim.MenuFace.Blur < 4.0, $"Expected menu face mid-blur, got {anim.MenuFace.Blur}");
        Assert.True(anim.MenuFace.Opacity > 0.05 && anim.MenuFace.Opacity < 0.95);

        // Settle
        for (int i = 0; i < 60; i++)
        {
            anim.Step(0.016);
        }
        Assert.Equal(256.0, anim.Width, 1);
        Assert.Equal(220.0, anim.Height, 1);
        Assert.Equal(24.0, anim.Radius, 1);
        Assert.Equal(1.0, anim.ShadowElevation, 2);
        Assert.Equal(1.0, anim.MenuFace.Opacity, 2);
        Assert.Equal(0.0, anim.MenuFace.Blur, 2);

        // Forward slide Menu -> Composer
        anim.TransitionView(ActionMorphView.Menu, ActionMorphView.Composer, ActionMorphFaceEntry.Forward, ArcMotionLevel.Full, actionCount: 3);
        Assert.Equal(ActionMorphTokens.EnterOffset, anim.ComposerFace.OffsetX, 2);
        anim.Step(0.064);
        Assert.True(anim.ComposerFace.OffsetX > 0 && anim.ComposerFace.OffsetX < ActionMorphTokens.EnterOffset);
        Assert.True(anim.MenuFace.OffsetX < 0);

        // Validation shake: -260 px/s kick reaches ~ -3.3 px around 33 ms
        anim.TriggerErrorShakeAndMessage(ArcMotionLevel.Full);
        anim.Step(0.033);
        Assert.InRange(anim.ShakeX, -4.2, -2.4);

        // Checkmark stroke draw: 0 during 130 ms delay, partial mid-draw, 1.0 after 470 ms
        anim.SetSuccess(true, animate: true, ArcMotionLevel.Full);
        anim.Step(0.080);
        Assert.Equal(0.0, anim.CheckDrawProgress, 3);
        anim.Step(0.150); // total 230 ms -> 100 ms into 340 ms draw (ArcEasings.Enter is fast-out: ~0.87)
        Assert.InRange(anim.CheckDrawProgress, 0.25, 0.95);
        for (int i = 0; i < 40; i++) anim.Step(0.016);
        Assert.Equal(1.0, anim.CheckDrawProgress, 3);
    }

    [Fact]
    public async Task ActionMorph_FullInteractionLifecycle_Drafts_Shortcuts_AsyncSubmit_OutsideClick_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 560f);

        ActionMorph? morph = null;
        var submissions = new List<ActionMorphSubmission>();
        var expandedEvents = new List<bool>();
        TaskCompletionSource? nextSaveTcs = null;
        bool failNextSave = false;

        var outside = new Div
        {
            Style = "position:absolute;left:20px;top:20px;width:80px;height:40px;",
            Children = [new UIText("Outside")],
        };
        outside.Attributes["data-slot"] = "outside-target";

        host.Mount(new Div
        {
            Class = "relative w-full h-full bg-background",
            Children =
            [
                outside,
                new Div
                {
                    Style = "position:absolute;right:24px;bottom:24px;",
                    Children =
                    [
                        new ActionMorph
                        {
                            Label = "Create",
                            Corner = ActionMorphCorner.End,
                            ResetAfter = TimeSpan.FromMilliseconds(800),
                            SubmitHandler = async (sub, ct) =>
                            {
                                var tcs = new TaskCompletionSource();
                                nextSaveTcs = tcs;
                                using var reg = ct.Register(() => tcs.TrySetCanceled(ct));
                                await tcs.Task.ConfigureAwait(false);
                                if (failNextSave)
                                {
                                    throw new InvalidOperationException("Simulated server failure");
                                }
                            },
                            OnSubmit = submissions.Add,
                            OnExpandedChange = expandedEvents.Add,
                            OnReady = m => morph = m,
                        },
                    ],
                },
            ],
        });

        Assert.NotNull(morph);
        var root = host.FindBySlot("arc-action-morph")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 4, $"Expected persistent DrawingSurfaces, found {surfacesBefore.Count}");
        Assert.Equal("button", root.GetAttribute("data-view"));

        // 1. Click trigger -> expands to Menu, animates continuously with ZERO DOM rebuilds
        host.Click(host.FindBySlot("arc-action-morph-trigger")!);
        Assert.Equal(ActionMorphView.Menu, morph!.View);
        Assert.Equal("menu", root.GetAttribute("data-view"));
        Assert.Single(expandedEvents, true);

        host.AdvanceClock(64);
        var midSize = morph.CurrentSurfaceSize;
        Assert.True(midSize.Width > 56f && midSize.Width < 256f, $"Expected mid-morph width, got {midSize.Width}");
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.InRange(morph.CurrentSurfaceSize.Width, 255f, 257f);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Press single-letter shortcut "d" -> jumps straight into "To-do" composer
        host.KeyDown(host.FindAllBySlot("arc-action-morph-action")[0], "d");
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(ActionMorphView.Composer, morph.View);
        Assert.Equal("todo", morph.CurrentAction?.Id);
        Assert.InRange(morph.CurrentSurfaceSize.Width, 319f, 321f);

        // 3. Submit empty -> shows action's EmptyHint & kicks shake spring
        host.Click(host.FindBySlot("arc-action-morph-submit")!);
        host.AdvanceClock(32);
        Assert.Equal(ActionMorphView.Composer, morph.View);
        Assert.True(Math.Abs(morph.CurrentShakeX) > 1.0, $"Expected field shake on empty submit, got {morph.CurrentShakeX}");
        var errEl = host.FindBySlot("arc-action-morph-error")!;
        Assert.Equal("visible", errEl.GetStyleOverride("visibility"));

        // 4. Type draft & pick second choice ("This week")
        var inputEl = host.FindBySlot("arc-action-morph-input")!;
        inputEl.Focus();
        host.Frame();
        host.TypeText("Ship 1:1 ActionMorph");
        var choices = host.FindAllBySlot("arc-action-morph-choice");
        Assert.Equal(3, choices.Count);
        host.Click(choices[1]);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        // 5. Escape climbs Composer -> Menu, then Escape again -> Button; draft stays preserved!
        host.KeyDown(host.FindBySlot("arc-action-morph-input")!, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(ActionMorphView.Menu, morph.View);

        host.KeyDown(host.FindAllBySlot("arc-action-morph-action")[0], PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(ActionMorphView.Button, morph.View);
        Assert.Equal(2, expandedEvents.Count);
        Assert.False(expandedEvents[1]);

        // Re-open Menu -> click To-do -> draft & choice are preserved
        host.Click(host.FindBySlot("arc-action-morph-trigger")!);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        host.Click(host.FindAllBySlot("arc-action-morph-action")[0]);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal("true", host.FindAllBySlot("arc-action-morph-choice")[1].GetAttribute("aria-checked"));

        // 6. Async submit fails first -> stays open, keeps draft, shows ErrorMessage
        failNextSave = true;
        host.Click(host.FindBySlot("arc-action-morph-submit")!);
        Assert.True(morph.IsSubmitting);
        host.AdvanceClock(64);
        nextSaveTcs!.SetResult();
        for (int wait = 0; wait < 20 && morph.IsSubmitting; wait++) await Task.Delay(5);
        host.Frame();
        Assert.False(morph.IsSubmitting);
        Assert.Equal(ActionMorphView.Composer, morph.View);
        Assert.Empty(submissions);

        // 7. Async submit succeeds -> collapses to Button, shows checkmark, then resets after ResetAfter
        failNextSave = false;
        host.Click(host.FindBySlot("arc-action-morph-submit")!);
        Assert.True(morph.IsSubmitting);
        nextSaveTcs!.SetResult();
        for (int wait = 0; wait < 20 && morph.IsSubmitting; wait++) await Task.Delay(5);
        host.Frame();
        Assert.False(morph.IsSubmitting);
        Assert.Single(submissions);
        Assert.Equal("Ship 1:1 ActionMorph", submissions[0].Text);
        Assert.Equal("This week", submissions[0].Choice);
        Assert.Equal(ActionMorphView.Button, morph.View);
        Assert.True(morph.IsSuccess);

        for (int i = 0; i < 35; i++) host.AdvanceClock(16); // 560 ms: check fully drawn
        Assert.True(morph.CurrentCheckDrawProgress > 0.95);
        Assert.True(morph.IsSuccess);

        host.AdvanceClock(320); // past 800 ms ResetAfter
        Assert.False(morph.IsSuccess);

        // 8. Outside click dismisses expanded menu
        host.Click(host.FindBySlot("arc-action-morph-trigger")!);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(ActionMorphView.Menu, morph.View);
        host.Click(host.FindBySlot("outside-target")!);
        Assert.Equal(ActionMorphView.Button, morph.View);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ActionMorph_ReducedAndOffMotion_ComplyWithMotionPolicy()
    {
        // Reduced motion: no blur, no scale, no slide, no shake
        using (var host = new SpecialTestHost(width: 600f, height: 480f))
        {
            ActionMorph? morph = null;
            host.Mount(new Div
            {
                Class = "relative w-full h-full",
                Children =
                [
                    new Div
                    {
                        Style = "position:absolute;right:24px;bottom:24px;",
                        Children = [new ActionMorph { MotionLevel = ArcMotionLevel.Reduced, OnReady = m => morph = m }],
                    },
                ],
            });

            morph!.Expand();
            host.Frame();
            host.AdvanceClock(48);
            var menuFace = morph.FaceSnapshot(ActionMorphView.Menu);
            Assert.Equal(0.0, menuFace.Blur, 3);
            Assert.Equal(1.0, menuFace.Scale, 3);
            Assert.Equal(0.0, menuFace.OffsetX, 3);

            morph.OpenComposer(0);
            host.Frame();
            host.Click(host.FindBySlot("arc-action-morph-submit")!);
            host.AdvanceClock(32);
            Assert.Equal(0.0, morph.CurrentShakeX, 3);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: jumps immediately to target size, radius, and full opacity
        using (var host = new SpecialTestHost(width: 600f, height: 480f))
        {
            ActionMorph? morph = null;
            host.Mount(new Div
            {
                Class = "relative w-full h-full",
                Children =
                [
                    new Div
                    {
                        Style = "position:absolute;right:24px;bottom:24px;",
                        Children = [new ActionMorph { MotionLevel = ArcMotionLevel.Off, OnReady = m => morph = m }],
                    },
                ],
            });

            morph!.Expand();
            host.Frame();
            Assert.Equal(256.0, morph.CurrentSurfaceSize.Width, 1);
            Assert.Equal(24.0, morph.CurrentSurfaceRadius, 1);
            Assert.Equal(1.0, morph.FaceSnapshot(ActionMorphView.Menu).Opacity, 3);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ActionMorph_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: "This week" planner with closed 56 px FAB (left) + open Menu with gliding highlight (right)
        ActionMorph? menuMorph = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ActionMorph_default.png"),
            width: 960f,
            height: 500f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap:32px;",
                Children =
                [
                    BuildPlannerCard("This week", "1 open to-do", new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End }),
                    BuildPlannerCard("Quick-action menu", "Press D, N, or E", new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End, OnReady = m => menuMorph = m }),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                menuMorph!.Expand();
                runFrame();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Hover second row ("Note") so the gliding highlight glides cleanly onto row 1
                var menus = FindAllBySlot(root.RootElement, "arc-action-morph");
                var secondMorphActions = FindAllBySlot(menus[1], "arc-action-morph-action");
                var r = secondMorphActions[1].GetBoundingClientRect();
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Move, PointerType.Mouse, 1, r.Center,
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(800)));
                runFrame();
                for (int i = 0; i < 30; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive Light state: Mid-morph blur-crossfade (left) + open Composer with draft & gliding radio pill (center) + Corner=Start Feedback Menu (right)
        ActionMorph? midMorph = null;
        ActionMorph? composerMorph = null;
        ActionMorph? startCornerMorph = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ActionMorph_interactive.png"),
            width: 1180f,
            height: 460f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap:24px;",
                Children =
                [
                    BuildMiniCard("Mid-morph (192 ms)", ActionMorphCorner.End, new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End, CloseOnOutsideClick = false, OnReady = m => midMorph = m }),
                    BuildMiniCard("Inline composer", ActionMorphCorner.End, new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End, CloseOnOutsideClick = false, OnReady = m => composerMorph = m }),
                    BuildCornerFeedbackCard(m => startCornerMorph = m),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Center: open "New to-do" composer, type draft, pick "This week", settle completely
                composerMorph!.Expand();
                runFrame();
                for (int i = 0; i < 20; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
                composerMorph.OpenComposer(0);
                runFrame();
                for (int i = 0; i < 35; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                var allMorphs = FindAllBySlot(root.RootElement, "arc-action-morph");
                var centerInput = FindAllBySlot(allMorphs[1], "arc-action-morph-input")[0];
                centerInput.Focus();
                runFrame();
                root.Input.DispatchTextInput("Review motion tokens");
                runFrame();
                var centerChoices = FindAllBySlot(allMorphs[1], "arc-action-morph-choice");
                var cRect = centerChoices[1].GetBoundingClientRect();
                DispatchClick(root, cRect.Center, 1200);
                runFrame();

                // Right: open Corner=Start feedback menu and settle
                startCornerMorph!.Expand();
                runFrame();
                for (int i = 0; i < 40; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                // Left: trigger Expand right at the end and advance 12 frames (192 ms) to freeze true mid-morph blur-crossfade!
                midMorph!.Expand();
                runFrame();
                for (int i = 0; i < 12; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
            });

        // 3. Dark theme state: Success checkmark FAB (left) + Open Menu (center) + Composer with validation error (right)
        ActionMorph? darkSuccessMorph = null;
        ActionMorph? darkMenuMorph = null;
        ActionMorph? darkErrorMorph = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "ActionMorph_dark.png"),
            width: 1180f,
            height: 460f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap:24px;",
                Children =
                [
                    BuildMiniCard("Submitted check", ActionMorphCorner.End, new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End, CloseOnOutsideClick = false, ResetAfter = TimeSpan.FromSeconds(10), OnReady = m => darkSuccessMorph = m }),
                    BuildMiniCard("Dark menu", ActionMorphCorner.End, new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End, CloseOnOutsideClick = false, OnReady = m => darkMenuMorph = m }),
                    BuildMiniCard("Validation error", ActionMorphCorner.End, new ActionMorph { Label = "Create", Corner = ActionMorphCorner.End, CloseOnOutsideClick = false, OnReady = m => darkErrorMorph = m }),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Left: open composer, type text, submit so button folds back into green Success check!
                darkSuccessMorph!.OpenComposer(0);
                runFrame();
                var morphs = FindAllBySlot(root.RootElement, "arc-action-morph");
                var leftInput = FindAllBySlot(morphs[0], "arc-action-morph-input")[0];
                leftInput.Focus();
                runFrame();
                root.Input.DispatchTextInput("Ship dark mode");
                runFrame();
                var leftSubmit = FindAllBySlot(morphs[0], "arc-action-morph-submit")[0];
                DispatchClick(root, leftSubmit.GetBoundingClientRect().Center, 200);
                runFrame();

                // Center: open dark menu
                darkMenuMorph!.Expand();
                runFrame();

                // Right: open composer and trigger empty submit validation error
                darkErrorMorph!.OpenComposer(2); // Event
                runFrame();
                for (int i = 0; i < 45; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }

                var rightSubmit = FindAllBySlot(morphs[2], "arc-action-morph-submit")[0];
                DispatchClick(root, rightSubmit.GetBoundingClientRect().Center, 1200);
                runFrame();
                for (int i = 0; i < 20; i++) { clock.Advance(TimeSpan.FromMilliseconds(16)); runFrame(); }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ActionMorph_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ActionMorph_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ActionMorph_dark.png")));
    }

    private static Node BuildPlannerCard(string title, string summary, ActionMorph morph)
    {
        var tokens = ArcThemeManager.PeekTokens();
        return new Div
        {
            Class = "relative bg-surface border border-border",
            Style = FormattableString.Invariant($"width:430px;height:420px;border-radius:{tokens.RadiusSurface:0.##}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col h-full w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Style = "padding:22px 22px 10px 22px;",
                            Children =
                            [
                                new UIText(title) { Class = "text-foreground", Style = "font-size:20px;font-weight:500;" },
                                new UIText(summary) { Class = "text-muted", Style = "font-size:13px;" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col",
                            Style = "padding:0 12px;",
                            Children =
                            [
                                PlannerLine("Draft the onboarding checklist", "Today", done: false),
                                PlannerLine("Design review with mobile team", "2:00 PM", done: false, glyph: ArcIcons.Calendar),
                                PlannerLine("Renew studio domain name", "This week", done: true),
                                PlannerLine("Ask for a quieter room", null, done: false, glyph: ArcIcons.FileText),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Style = "position:absolute;right:16px;bottom:16px;z-index:20;",
                    Children = [morph],
                },
            ],
        };
    }

    private static Node PlannerLine(string text, string? meta, bool done, AwAUI.Svg.SvgDocument? glyph = null)
    {
        Node lead = glyph is not null
            ? new Div
            {
                Class = "flex shrink-0 items-center justify-center text-muted",
                Style = "width:20px;height:20px;",
                Children = [new AwAUI.UI.Svg(glyph) { Style = "width:15px;height:15px;" }],
            }
            : done
                ? new Div
                {
                    Class = "flex shrink-0 items-center justify-center rounded-pill bg-foreground text-background",
                    Style = "width:20px;height:20px;",
                    Children = [new AwAUI.UI.Svg(ArcIcons.Check) { Style = "width:12px;height:12px;" }],
                }
                : new Div
                {
                    Class = "shrink-0 rounded-pill border border-border-strong",
                    Style = "width:20px;height:20px;",
                };

        var children = new NodeList(3);
        children.Add(lead);
        children.Add(new UIText(text)
        {
            Class = done ? "flex-1 min-w-0 truncate text-muted" : "flex-1 min-w-0 truncate text-foreground",
            Style = done ? "font-size:13px;text-decoration:line-through;" : "font-size:13px;",
        });
        if (!string.IsNullOrEmpty(meta))
        {
            children.Add(new UIText(meta) { Class = "shrink-0 text-muted", Style = "font-size:12px;" });
        }

        return new Div
        {
            Class = "flex items-center border-b border-border-subtle",
            Style = "height:44px;padding:0 10px;gap:10px;",
            Children = children,
        };
    }

    private static Node BuildMiniCard(string title, ActionMorphCorner corner, ActionMorph morph)
    {
        var tokens = ArcThemeManager.PeekTokens();
        string pos = corner == ActionMorphCorner.Start
            ? "position:absolute;left:16px;bottom:16px;z-index:20;"
            : "position:absolute;right:16px;bottom:16px;z-index:20;";
        return new Div
        {
            Class = "relative bg-surface border border-border",
            Style = FormattableString.Invariant($"width:360px;height:390px;border-radius:{tokens.RadiusPanel:0.##}px;"),
            Children =
            [
                new Div
                {
                    Style = "padding:20px 22px;",
                    Children =
                    [
                        new UIText(title) { Class = "text-foreground", Style = "font-size:16px;font-weight:500;" },
                        new UIText("Shared-element spring surface") { Class = "text-muted", Style = "font-size:12px;margin-top:2px;" },
                    ],
                },
                new Div { Style = pos, Children = [morph] },
            ],
        };
    }

    private static Node BuildCornerFeedbackCard(Action<ActionMorph> onReady)
    {
        var tokens = ArcThemeManager.PeekTokens();
        IReadOnlyList<ActionMorphAction> actions =
        [
            new ActionMorphAction
            {
                Id = "bug",
                Label = "Report a problem",
                Description = "Something broke or looks wrong",
                Glyph = ArcIcons.TriangleAlert,
                Shortcut = "p",
                Title = "Report a problem",
                Placeholder = "What happened?",
                IsMultiline = true,
                SubmitLabel = "Send report",
                SuccessLabel = "Report sent",
            },
            new ActionMorphAction
            {
                Id = "idea",
                Label = "Share an idea",
                Description = "What would make it better",
                Glyph = ArcIcons.Lightbulb,
                Shortcut = "i",
                Title = "Share an idea",
                Placeholder = "I wish I could…",
                ChoicesLabel = "How much would it help?",
                Choices = ["A little", "A lot"],
                SubmitLabel = "Send idea",
                SuccessLabel = "Idea sent",
            },
        ];

        return new Div
        {
            Class = "relative bg-surface-muted border border-border-subtle",
            Style = FormattableString.Invariant($"width:360px;height:390px;border-radius:{tokens.RadiusPanel:0.##}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col",
                    Style = "padding:22px;gap:8px;",
                    Children =
                    [
                        new UIText("Release notes") { Class = "text-foreground", Style = "font-size:18px;font-weight:500;" },
                        new UIText("Corner=\"Start\" grows up and to the right from the bottom-left corner.")
                        {
                            Class = "text-secondary",
                            Style = "font-size:13px;line-height:19px;",
                        },
                    ],
                },
                new Div
                {
                    Style = "position:absolute;left:16px;bottom:16px;z-index:20;",
                    Children =
                    [
                        new ActionMorph
                        {
                            Label = "Feedback",
                            Corner = ActionMorphCorner.Start,
                            CloseOnOutsideClick = false,
                            Actions = actions,
                            OnReady = onReady,
                        },
                    ],
                },
            ],
        };
    }

    private static void DispatchClick(UIRoot root, Point pt, double timeMs)
    {
        var t = TimeSpan.FromMilliseconds(timeMs);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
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
