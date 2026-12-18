using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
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
public sealed class FeedbackMorphFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void FeedbackMorphTokens_AndMoods_MatchOfficialGeometrySpringsAndDefaults()
    {
        // Critically damped 0.36s shape spring: root = 2π / (1.2 * 0.36) = 14.5444, k = root² ≈ 211.54, ζ = 1
        Assert.InRange(FeedbackMorphTokens.ShapeSpring.Stiffness, 210.0, 213.0);
        Assert.Equal(1.0, FeedbackMorphTokens.ShapeSpring.DampingRatio, 4);
        Assert.Equal(1.0, FeedbackMorphTokens.NudgeSpring.DampingRatio, 4);

        // Arc standard cubic-bezier(0.22, 1, 0.36, 1) easing endpoints & exact fast ease-out at x=0.5 (≈ 0.9614)
        Assert.Equal(0.0, FeedbackMorphTokens.EaseStandard(0.0), 6);
        Assert.Equal(1.0, FeedbackMorphTokens.EaseStandard(1.0), 6);
        double mid = FeedbackMorphTokens.EaseStandard(0.5);
        Assert.InRange(mid, 0.94, 0.98);

        // Placement geometry across all Side x Align combinations
        var anchor = new Size(140f, 40f);
        var panel = new Size(352f, 274f);

        var bottomCenter = FeedbackMorphTokens.PlaceSurface(panel, anchor, FeedbackMorphSide.Bottom, FeedbackMorphAlign.Center);
        Assert.Equal((140f - 352f) * 0.5f, bottomCenter.X, 3);
        Assert.Equal(0f, bottomCenter.Y, 3);

        var bottomStart = FeedbackMorphTokens.PlaceSurface(panel, anchor, FeedbackMorphSide.Bottom, FeedbackMorphAlign.Start);
        Assert.Equal(0f, bottomStart.X, 3);
        Assert.Equal(0f, bottomStart.Y, 3);

        var bottomEnd = FeedbackMorphTokens.PlaceSurface(panel, anchor, FeedbackMorphSide.Bottom, FeedbackMorphAlign.End);
        Assert.Equal(140f - 352f, bottomEnd.X, 3);
        Assert.Equal(0f, bottomEnd.Y, 3);

        var topCenter = FeedbackMorphTokens.PlaceSurface(panel, anchor, FeedbackMorphSide.Top, FeedbackMorphAlign.Center);
        Assert.Equal((140f - 352f) * 0.5f, topCenter.X, 3);
        Assert.Equal(40f - 274f, topCenter.Y, 3);

        // Official 5 default moods + backwards-compatible 3-arg ctor
        var defaults = FeedbackMood.CreateDefaults();
        Assert.Equal(5, defaults.Count);
        Assert.Equal("upset", defaults[0].Id);
        Assert.Equal(FeedbackFace.Upset, defaults[0].Face);
        Assert.Equal("thrilled", defaults[4].Id);
        Assert.Equal(FeedbackFace.Delighted, defaults[4].Face);
        Assert.False(string.IsNullOrEmpty(defaults[3].Prompt));

        var legacy = new FeedbackMood("happy", "Helpful", 3);
        Assert.Equal("happy", legacy.Id);
        Assert.Equal("Helpful", legacy.Label);
        Assert.Equal(3, legacy.Value);
        Assert.Equal(FeedbackFace.Happy, legacy.Face);

        // Backwards-compatible state aliases
        Assert.Equal(FeedbackMorphState.Sending, FeedbackMorphState.Submitting);
        Assert.Equal(FeedbackMorphState.Sent, FeedbackMorphState.Submitted);
    }

    [Fact]
    public async Task FeedbackMorph_FullLifecycle_Nudge_MoodGlide_ErrorRecovery_SentAndReset_ZeroPerFrameDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 560f);
        FeedbackMorph? morph = null;
        var transitions = new List<(FeedbackMorphState Old, FeedbackMorphState Next, Exception? Err)>();
        FeedbackMorphSubmission? lastSubmitted = null;
        TaskCompletionSource? pendingSubmit = null;
        bool failNext = true;

        host.Mount(new Div
        {
            Class = "flex w-full items-start justify-center p-10",
            Children =
            [
                new FeedbackMorph
                {
                    Title = "How do release notes read?",
                    ResetAfter = TimeSpan.FromMilliseconds(900),
                    SubmitHandler = async (_, ct) =>
                    {
                        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        pendingSubmit = tcs;
                        using var reg = ct.Register(() => tcs.TrySetCanceled(ct));
                        await tcs.Task;
                        if (failNext)
                        {
                            throw new InvalidOperationException("Simulated network error");
                        }
                    },
                    OnStateTransition = (o, n, err) => transitions.Add((o, n, err)),
                    OnSubmitted = sub => lastSubmitted = sub,
                    OnReady = m => morph = m,
                },
            ],
        });

        Assert.NotNull(morph);
        Assert.Equal(FeedbackMorphState.Closed, morph!.State);

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 8, $"Expected >= 8 DrawingSurfaceElements, found {surfacesBefore.Count}.");

        // 1. Click trigger pill -> opens panel smoothly on ShapeSpring
        var trigger = host.FindBySlot("arc-feedback-morph-trigger")!;
        host.Click(trigger);
        Assert.Equal(FeedbackMorphState.Open, morph.State);

        // Step animation frames -> verify zero DOM rebuilds and surface grows toward 352px width
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.True(morph.CurrentSurfaceSize.Width > 320f, $"Expected panel width ~352, got {morph.CurrentSurfaceSize.Width}.");
        Assert.True(morph.CurrentSurfaceSize.Height > 220f, $"Expected panel height ~274, got {morph.CurrentSurfaceSize.Height}.");

        // 2. Empty submit -> shows EmptyHint, announces it, kicks mood row left via NudgeSpring
        var sendBtn = host.FindBySlot("arc-feedback-morph-submit")!;
        host.Click(sendBtn);
        Assert.Equal(FeedbackMorphState.Open, morph.State);
        Assert.Equal(FeedbackStatusKind.Hint, morph.CurrentStatusKind);
        Assert.Equal(morph.EmptyHint, morph.Announcement);

        double minNudge = 0.0;
        for (int i = 0; i < 24; i++)
        {
            host.AdvanceClock(16);
            minNudge = Math.Min(minNudge, morph.Motion.NudgeX);
        }
        Assert.True(minNudge < -1.5, $"Expected empty-send horizontal nudge < -1.5px, got {minNudge:0.##}px.");
        Assert.InRange(morph.Motion.NudgeX, -0.5, 0.5);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Pick mood face #3 (Happy) -> glides highlight, scales picked to 1.14 & others to 0.92
        var moodBtns = host.FindAllBySlot("arc-feedback-morph-mood");
        Assert.Equal(5, moodBtns.Count);
        host.Click(moodBtns[3]);
        Assert.Equal("happy", morph.CurrentMood?.Id);
        Assert.Equal(FeedbackStatusKind.None, morph.CurrentStatusKind);

        for (int i = 0; i < 36; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(morph.Motion.Moods[3].SelectScale, 1.12, 1.16);
        Assert.InRange(morph.Motion.Moods[0].SelectScale, 0.90, 0.94);
        Assert.True(morph.Motion.HighlightOpacity > 0.95);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 4. Keyboard navigation wraps & moves selection (ArrowRight: 3 -> 4, ArrowRight: 4 -> 0, End -> 4)
        moodBtns[3].Focus();
        host.KeyDown(moodBtns[3], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("thrilled", morph.CurrentMood?.Id);
        host.KeyDown(moodBtns[4], PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("upset", morph.CurrentMood?.Id);
        host.KeyDown(moodBtns[0], PhysicalKey.End, "End");
        Assert.Equal("thrilled", morph.CurrentMood?.Id);

        // 5. Escape folds panel back to Closed while keeping draft intact!
        float openWidth = morph.CurrentSurfaceSize.Width;
        host.KeyDown(moodBtns[4], PhysicalKey.Escape, "Escape");
        Assert.Equal(FeedbackMorphState.Closed, morph.State);
        Assert.Equal("thrilled", morph.CurrentMood?.Id);
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.True(morph.CurrentSurfaceSize.Width < openWidth - 80f, $"Expected folded trigger width << open width ({openWidth}), got {morph.CurrentSurfaceSize.Width}.");
        Assert.InRange(morph.CurrentSurfaceSize.Height, 38f, 42f);

        // Reopen -> draft still preserved
        host.Click(trigger);
        Assert.Equal(FeedbackMorphState.Open, morph.State);
        Assert.Equal("thrilled", morph.CurrentMood?.Id);
        for (int i = 0; i < 24; i++) host.AdvanceClock(16);

        // 6. Failed async submit -> enters Sending (spinner spins), then recovers to Open with ErrorMessage & draft intact
        failNext = true;
        host.Click(sendBtn);
        Assert.Equal(FeedbackMorphState.Sending, morph.State);
        Assert.Equal(morph.SendingLabel, morph.Announcement);

        double angleBefore = morph.Motion.SpinnerAngleRad;
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.NotEqual(angleBefore, morph.Motion.SpinnerAngleRad);
        Assert.True(morph.Motion.BusyOpacity > 0.5);

        pendingSubmit!.SetResult();
        await morph.SubmitContinuation.WaitAsync(TimeSpan.FromSeconds(5));
        host.AdvanceClock(16);
        Assert.Equal(FeedbackMorphState.Open, morph.State);
        Assert.Equal(FeedbackStatusKind.Error, morph.CurrentStatusKind);
        Assert.Equal(morph.ErrorMessage, morph.Announcement);
        Assert.NotNull(morph.LastError);
        Assert.Equal("thrilled", morph.CurrentMood?.Id);

        // 7. Successful async submit -> transitions Sending -> Sent (ring + check draw in), then auto-resets to Closed
        failNext = false;
        host.Click(sendBtn);
        Assert.Equal(FeedbackMorphState.Sending, morph.State);
        pendingSubmit!.SetResult();
        await morph.SubmitContinuation.WaitAsync(TimeSpan.FromSeconds(5));
        host.AdvanceClock(16);

        Assert.Equal(FeedbackMorphState.Sent, morph.State);
        Assert.NotNull(lastSubmitted);
        Assert.Equal("thrilled", lastSubmitted!.Mood);
        Assert.Equal(morph.SuccessLabel, morph.Announcement);

        // Step through stroke-drawn ring & check + word rises
        for (int i = 0; i < 42; i++) host.AdvanceClock(16);
        Assert.True(morph.Motion.RingProgress > 0.95, $"Expected ring drawn, got {morph.Motion.RingProgress}.");
        Assert.True(morph.Motion.CheckProgress > 0.95, $"Expected check drawn, got {morph.Motion.CheckProgress}.");

        // Advance past ResetAfter (900ms) -> folds back to Closed and clears draft
        host.AdvanceClock(600);
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);
        Assert.Equal(FeedbackMorphState.Closed, morph.State);
        Assert.Null(morph.CurrentMood);
        Assert.Equal(string.Empty, morph.CurrentMessage);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FeedbackMorph_CloseWhileSending_CancelsToken_AndOutsideClickCloses()
    {
        using var host = new SpecialTestHost(width: 720f, height: 560f);
        FeedbackMorph? morph = null;
        bool tokenCancelled = false;

        host.Mount(new Div
        {
            Class = "relative flex w-full h-full items-start justify-center p-10",
            Children =
            [
                new FeedbackMorph
                {
                    SelectedMood = FeedbackMood.CreateDefaults()[3],
                    SubmitHandler = async (_, ct) =>
                    {
                        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        using var reg = ct.Register(() =>
                        {
                            tokenCancelled = true;
                            tcs.TrySetCanceled(ct);
                        });
                        await tcs.Task;
                    },
                    OnReady = m => morph = m,
                },
            ],
        });

        morph!.Open();
        host.AdvanceClock(32);
        Assert.Equal(FeedbackMorphState.Open, morph.State);

        // Start async send, then click outside -> closes panel & cancels token
        morph.Submit();
        host.AdvanceClock(32);
        Assert.Equal(FeedbackMorphState.Sending, morph.State);

        host.PointerDown(new Point(8f, 8f));
        host.PointerUp(new Point(8f, 8f));
        host.AdvanceClock(32);

        Assert.Equal(FeedbackMorphState.Closed, morph.State);
        Assert.True(tokenCancelled, "Closing while Sending must cancel the SubmitHandler CancellationToken.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FeedbackMorph_ReducedAndOffMotion_SnapSizeAndDisableNudgeAndBlur()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        FeedbackMorph? morph = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-start justify-center p-10",
            Children =
            [
                new FeedbackMorph
                {
                    MotionLevelOverride = ArcMotionLevel.Reduced,
                    OnReady = m => morph = m,
                },
            ],
        });

        morph!.Open();
        host.AdvanceClock(16);

        // Reduced motion jumps size immediately and applies zero blur or nudge
        Assert.False(morph.Motion.IsSizeMoving);
        Assert.Equal(0.0, morph.Motion.PanelFace.Blur, 4);

        morph.Submit();
        host.AdvanceClock(16);
        Assert.Equal(FeedbackStatusKind.Hint, morph.CurrentStatusKind);
        Assert.Equal(0.0, morph.Motion.NudgeX, 4);

        // Off motion snaps Sent check immediately to progress=1
        using var offHost = new SpecialTestHost(width: 640f, height: 480f);
        FeedbackMorph? offMorph = null;
        offHost.Mount(new Div
        {
            Class = "flex w-full items-start justify-center p-10",
            Children =
            [
                new FeedbackMorph
                {
                    MotionLevelOverride = ArcMotionLevel.Off,
                    SelectedMood = FeedbackMood.CreateDefaults()[4],
                    OnReady = m => offMorph = m,
                },
            ],
        });

        offMorph!.Open();
        offMorph.Submit();
        Assert.Equal(FeedbackMorphState.Sent, offMorph.State);
        Assert.Equal(1.0, offMorph.Motion.RingProgress, 4);
        Assert.Equal(1.0, offMorph.Motion.CheckProgress, 4);
        Assert.Empty(host.Diagnostics);
        Assert.Empty(offHost.Diagnostics);
    }

    [Fact]
    public void FeedbackMorph_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview release-notes card with resting trigger pill (left)
        //    and opened FeedbackMorph panel over the release-notes card (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "FeedbackMorph_default.png"),
            width: 920f,
            height: 440f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    BuildReleaseNotesStage(isOpen: false, selectedMood: null, message: null),
                    BuildReleaseNotesStage(isOpen: true, selectedMood: null, message: null),
                ],
            });

        // 2. Interactive Light state: Selected Happy mood with gliding 48px circular highlight, custom prompt, typed note + rolling counter (left);
        //    Sending busy spinner state (top right) and Sent confirmation pill with stroke-drawn ring + check (bottom right)
        FeedbackMorph? sendingMorph = null;
        FeedbackMorph? sentMorph = null;

        RenderVisualShot(
            Path.Combine(ShotDir, "FeedbackMorph_interactive.png"),
            width: 920f,
            height: 468f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 32px;",
                Children =
                [
                    new Div
                    {
                        Class = "relative flex flex-col items-center justify-start border border-border bg-surface p-5",
                        Style = "width: 410px; height: 396px; border-radius: 24px;",
                        Children =
                        [
                            new FeedbackMorph
                            {
                                Title = "How do release notes read?",
                                IsOpen = true,
                                SelectedMood = FeedbackMood.CreateDefaults()[3],
                                Message = "Grouping fixes by area makes scanning much faster.",
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center justify-between",
                        Style = "width: 410px; height: 396px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "relative flex items-start justify-center border border-border bg-surface p-4 w-full",
                                Style = "height: 316px; border-radius: 24px;",
                                Children =
                                [
                                    new FeedbackMorph
                                    {
                                        Title = "Sending state",
                                        IsOpen = true,
                                        SelectedMood = FeedbackMood.CreateDefaults()[4],
                                        Message = "Love the tactile spring choreography!",
                                        SubmitHandler = (_, ct) => Task.Delay(Timeout.Infinite, ct),
                                        OnReady = m => sendingMorph = m,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "relative flex items-center justify-center border border-border bg-surface w-full",
                                Style = "height: 66px; border-radius: 20px;",
                                Children =
                                [
                                    new FeedbackMorph
                                    {
                                        SelectedMood = FeedbackMood.CreateDefaults()[4],
                                        ResetAfter = TimeSpan.FromSeconds(30),
                                        OnReady = m => sentMorph = m,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                sendingMorph?.Submit();
                sentMorph?.Open();
                runFrame();
                sentMorph?.Submit();
                runFrame();
                for (int i = 0; i < 65; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Open panel with Thrilled mood + error recovery line (left) and Sent pill + Trigger pill (right)
        FeedbackMorph? darkErrorMorph = null;
        FeedbackMorph? darkSentMorph = null;

        RenderVisualShot(
            Path.Combine(ShotDir, "FeedbackMorph_dark.png"),
            width: 920f,
            height: 440f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Style = "gap: 32px;",
                Children =
                [
                    new Div
                    {
                        Class = "relative flex flex-col items-center justify-start border border-border bg-surface p-5",
                        Style = "width: 410px; height: 370px; border-radius: 24px;",
                        Children =
                        [
                            new FeedbackMorph
                            {
                                Title = "How do release notes read?",
                                IsOpen = true,
                                SelectedMood = FeedbackMood.CreateDefaults()[4],
                                Message = "Dark surface contrast looks super crisp.",
                                SubmitHandler = (_, _) => Task.FromException(new InvalidOperationException("Offline")),
                                OnReady = m => darkErrorMorph = m,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center justify-center border border-border bg-surface p-6",
                        Style = "width: 410px; height: 370px; border-radius: 24px; gap: 36px;",
                        Children =
                        [
                            new FeedbackMorph
                            {
                                Label = "Give feedback",
                            },
                            new FeedbackMorph
                            {
                                SelectedMood = FeedbackMood.CreateDefaults()[3],
                                ResetAfter = TimeSpan.FromSeconds(30),
                                OnReady = m => darkSentMorph = m,
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                darkErrorMorph?.Submit();
                darkSentMorph?.Open();
                runFrame();
                darkSentMorph?.Submit();
                runFrame();
                for (int i = 0; i < 65; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "FeedbackMorph_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "FeedbackMorph_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "FeedbackMorph_dark.png")));
    }

    private static Node BuildReleaseNotesStage(bool isOpen, FeedbackMood? selectedMood, string? message)
    {
        return new Div
        {
            Class = "relative border border-border bg-surface overflow-hidden",
            Style = "width: 420px; height: 380px; border-radius: 24px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col justify-center h-full",
                    Style = "padding: 76px 24px; gap: 12px;",
                    Children =
                    [
                        new UIText("Release notes now group fixes by area")
                        {
                            Class = "text-foreground font-medium",
                            Style = "max-width: 360px; font-size: 20px; line-height: 22px; letter-spacing: -0.6px;",
                        },
                        new UIText("Each release lists its changes under the part of the product they touch, so you can skip straight to the screens you use every day.")
                        {
                            Class = "text-secondary",
                            Style = "max-width: 370px; font-size: 13px; line-height: 18px;",
                        },
                        new UIText("Older notes keep their original order. Switch to the flat list from the menu at the top if you prefer it.")
                        {
                            Class = "text-secondary",
                            Style = "max-width: 370px; font-size: 13px; line-height: 18px;",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex justify-center w-full",
                    Style = "position: absolute; left: 0; right: 0; top: 16px;",
                    Children =
                    [
                        new FeedbackMorph
                        {
                            Title = "How do release notes read?",
                            IsOpen = isOpen,
                            SelectedMood = selectedMood,
                            Message = message,
                        },
                    ],
                },
            ],
        };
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
}
