using System;
using System.Collections.Generic;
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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class TypewriterTerminalFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static TypewriterTerminalPlayer CreatePlayer(bool looping = false)
    {
        var player = new TypewriterTerminalPlayer
        {
            Speed = 20,
            CommandLead = 0.5,
            AfterCommand = 0.4,
            BetweenOutput = 0.1,
            LoopDelay = 1,
            IsLooping = looping,
        };
        // "ls" typed, then two lines of output.
        player.Load([2, 5, 5], [true, false, false], [0, 0, 0.3]);
        return player;
    }

    private static void RunPlayer(TypewriterTerminalPlayer player, double seconds)
    {
        for (double t = 0.0; t < seconds - 1e-9; t += 0.01)
        {
            player.Step(0.01);
        }
    }

    // --- Clock / Player Fidelity Tests (1:1 port of TKCode.Arc TypewriterTerminalTests) ------------------------------

    [Fact]
    public void Player_CommandShowsPromptThenTypesAfterLead()
    {
        var player = CreatePlayer();
        Assert.True(player.IsAtPrompt);
        RunPlayer(player, 0.45);
        Assert.Equal(0, player.Chars);
        RunPlayer(player, 0.06);
        Assert.Equal(1, player.Chars);
        Assert.True(player.IsTyping);
    }

    [Fact]
    public void Player_KeystrokesAreUnevenButKeepPace()
    {
        var player = new TypewriterTerminalPlayer { Speed = 20, CommandLead = 0 };
        player.Load([200], [true], [0]);
        RunPlayer(player, 5.0);
        // 20 per second for 5 seconds, give or take the human unevenness.
        Assert.InRange(player.Chars, 80, 120);
    }

    [Fact]
    public void Player_OutputFollowsEnterPauseAndLinePauses()
    {
        var player = CreatePlayer();
        RunPlayer(player, 0.5 + 0.2);
        Assert.Equal(0, player.Line);
        Assert.Equal(2, player.Chars);

        // The Enter pause ends the command, and the first output line appears with it.
        RunPlayer(player, 0.4);
        Assert.Equal(2, player.Line);

        // The second waits its own 0.3s pause on top of the 0.1s between lines.
        RunPlayer(player, 0.2);
        Assert.Equal(2, player.Line);
        RunPlayer(player, 0.25);
        Assert.True(player.IsFinished);
    }

    [Fact]
    public void Player_LongFrameCatchesUpWithoutSkippingLines()
    {
        var player = CreatePlayer();
        Assert.Equal(2, player.Step(10.0));
        Assert.True(player.IsFinished);
    }

    [Fact]
    public void Player_LoopingScriptStartsOverAfterLoopDelay()
    {
        var player = CreatePlayer(looping: true);
        RunPlayer(player, 1.6);
        Assert.True(player.IsFinished);
        RunPlayer(player, 1.0);
        Assert.False(player.IsFinished);
        Assert.Equal(0, player.Line);
    }

    [Fact]
    public void Player_TypesInstantlyPutsWholeCommandDownAtOnce()
    {
        var player = CreatePlayer();
        player.TypesInstantly = true;
        RunPlayer(player, 0.51);
        Assert.Equal(2, player.Chars);
    }

    // --- Control Fidelity, Zero-DOM-Rebuild, Keyboard, Scrolling & Motion Tests --------------------------------------

    private static IReadOnlyList<TypewriterTerminalLine> ShortScript() =>
    [
        TypewriterTerminalLine.Command("make"),
        TypewriterTerminalLine.Output("building", TypewriterTerminalTone.Muted),
        TypewriterTerminalLine.Output("done", TypewriterTerminalTone.Success),
    ];

    [Fact]
    public void TypewriterTerminal_PlaysScriptToEnd_ReportsLines_ZeroDomRebuilds_AndReservesHeight()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        TypewriterTerminal? ctrl = null;
        var completedIndices = new List<int>();
        int completedCount = 0;

        host.Mount(new Div
        {
            Class = "flex w-full items-start justify-center p-6",
            Children =
            [
                new TypewriterTerminal
                {
                    Title = "deploy",
                    AutoPlay = true,
                    TypingSpeed = 40,
                    MaxWidth = 560,
                    Lines = ShortScript(),
                    ControllerRef = t => ctrl = t,
                    OnLineCompleted = (i, _) => completedIndices.Add(i),
                    OnCompleted = () => completedCount++,
                },
            ],
        });

        Assert.NotNull(ctrl);
        Assert.True(ctrl!.IsPlaying);
        Assert.False(ctrl.IsFinished);

        var rootEl = host.FindBySlot("arc-typewriter-terminal")!;
        var screenEl = host.FindBySlot("arc-typewriter-terminal-screen")!;
        Assert.IsType<DrawingSurfaceElement>(screenEl);
        float heightBefore = rootEl.GetBoundingClientRect().Height;

        // Accessibility: named by title, describes full transcript
        Assert.Equal("deploy", rootEl.GetAttribute("aria-label"));
        Assert.Equal("$ make\nbuilding\ndone", rootEl.GetAttribute("aria-description"));

        // Advance 3 seconds in 16ms steps (188 frames) — DrawingSurfaceElement must NEVER be rebuilt
        for (int i = 0; i < 190; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(rootEl, host.FindBySlot("arc-typewriter-terminal"));
        Assert.Same(screenEl, host.FindBySlot("arc-typewriter-terminal-screen"));
        Assert.Equal([0, 1, 2], completedIndices);
        Assert.Equal(1, completedCount);
        Assert.True(ctrl.IsFinished);
        Assert.Equal(3, ctrl.CompletedLines);

        // Window reserved full script height from the start (zero layout jump) and is not collapsed
        float heightAfter = rootEl.GetBoundingClientRect().Height;
        Assert.Equal(heightBefore, heightAfter, 1);
        Assert.True(heightBefore >= ctrl.LineHeight * 4 + 40,
            $"Expected terminal root height to include title bar (40px) + full script, got {heightBefore}");
        Assert.Equal(3, ctrl.LayoutCount);
        Assert.True(screenEl.GetBoundingClientRect().Height >= ctrl.LineHeight * 4 - 1);

        // Replay button is now visible
        var replayEl = host.FindBySlot("arc-typewriter-terminal-replay")!;
        Assert.Equal("true", replayEl.GetAttribute("data-visible"));
        Assert.Equal("Replay", replayEl.GetAttribute("aria-label"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TypewriterTerminal_KeyboardShortcuts_SpacePauseResume_EndComplete_HomeRestart()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        TypewriterTerminal? ctrl = null;
        host.Mount(new TypewriterTerminal
        {
            Title = "deploy",
            AutoPlay = true,
            TypingSpeed = 40,
            Lines = ShortScript(),
            ControllerRef = t => ctrl = t,
        });

        var rootEl = host.FindBySlot("arc-typewriter-terminal")!;
        rootEl.Focus();
        Assert.True(ctrl!.IsPlaying);

        // Space pauses
        host.KeyDown(rootEl, PhysicalKey.Space, " ");
        Assert.False(ctrl.IsPlaying);
        for (int i = 0; i < 60; i++) host.AdvanceClock(32);
        Assert.Equal(0, ctrl.CompletedLines);

        // Space resumes
        host.KeyDown(rootEl, PhysicalKey.Space, " ");
        Assert.True(ctrl.IsPlaying);

        // End completes immediately
        host.KeyDown(rootEl, PhysicalKey.End, "End");
        Assert.True(ctrl.IsFinished);
        Assert.Equal(3, ctrl.CompletedLines);

        // Home restarts from line 0
        host.KeyDown(rootEl, PhysicalKey.Home, "Home");
        Assert.False(ctrl.IsFinished);
        Assert.Equal(0, ctrl.CompletedLines);
        Assert.True(ctrl.IsPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TypewriterTerminal_MotionLevels_ReducedAndOff_BehaveAccordingToArcSpec()
    {
        // Motion Off: entire script shows at once on mount and raises OnCompleted
        using (var hostOff = new SpecialTestHost(width: 640f, height: 480f))
        {
            TypewriterTerminal? ctrl = null;
            int completed = 0;
            hostOff.Mount(new TypewriterTerminal
            {
                Title = "off-test",
                MotionLevel = ArcMotionLevel.Off,
                Lines = ShortScript(),
                ControllerRef = t => ctrl = t,
                OnCompleted = () => completed++,
            });

            Assert.True(ctrl!.IsFinished);
            Assert.Equal(1, completed);
            Assert.Equal(3, ctrl.CompletedLines);
            Assert.True(ctrl.IsCaretShown);
            Assert.Empty(hostOff.Diagnostics);
        }

        // Motion Reduced: commands appear whole after lead, caret never blinks off
        using (var hostReduced = new SpecialTestHost(width: 640f, height: 480f))
        {
            TypewriterTerminal? ctrl = null;
            hostReduced.Mount(new TypewriterTerminal
            {
                Title = "reduced-test",
                MotionLevel = ArcMotionLevel.Reduced,
                TypingSpeed = 10,
                Lines =
                [
                    TypewriterTerminalLine.Command("very-long-command-text"),
                    TypewriterTerminalLine.Output("done", TypewriterTerminalTone.Success),
                ],
                ControllerRef = t => ctrl = t,
            });

            // Advance past CommandLead (0.5s): whole 22-char command appears at once!
            for (int i = 0; i < 36; i++)
            {
                hostReduced.AdvanceClock(16);
                Assert.True(ctrl!.IsCaretShown);
            }
            Assert.Equal(22, ctrl!.CurrentChars);
            Assert.Empty(hostReduced.Diagnostics);
        }
    }

    [Fact]
    public void TypewriterTerminal_ReplayButton_HiddenUntilFinished_AndRestartsOnClick()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        TypewriterTerminal? ctrl = null;
        host.Mount(new TypewriterTerminal
        {
            Title = "replay-test",
            AutoPlay = false,
            Lines = ShortScript(),
            ControllerRef = t => ctrl = t,
        });

        var replayEl = host.FindBySlot("arc-typewriter-terminal-replay")!;
        Assert.Equal("false", replayEl.GetAttribute("data-visible"));

        ctrl!.Complete();
        host.AdvanceClock(16);
        replayEl = host.FindBySlot("arc-typewriter-terminal-replay")!;
        Assert.Equal("true", replayEl.GetAttribute("data-visible"));

        host.Click(replayEl);
        Assert.False(ctrl.IsFinished);
        Assert.Equal(0, ctrl.CompletedLines);
        Assert.True(ctrl.IsPlaying);
        Assert.Equal("false", host.FindBySlot("arc-typewriter-terminal-replay")!.GetAttribute("data-visible"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TypewriterTerminal_ConstrainedHeight_ScrollsToFollowNewestLine_AndCopyExtractsCommands()
    {
        using var host = new SpecialTestHost(width: 640f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });

        TypewriterTerminal? ctrl = null;
        string? copied = null;
        var backupLines = new List<TypewriterTerminalLine>
        {
            TypewriterTerminalLine.Command("stash backup --to cold-store"),
            TypewriterTerminalLine.Output("Scanning 3 volumes", TypewriterTerminalTone.Muted),
            TypewriterTerminalLine.Output("  photos     12.4 GB"),
            TypewriterTerminalLine.Output("  documents   1.1 GB"),
            TypewriterTerminalLine.Output("  projects    6.8 GB"),
            TypewriterTerminalLine.Output("Uploading 20.3 GB...", TypewriterTerminalTone.Muted),
            TypewriterTerminalLine.Output("Verifying checksums", TypewriterTerminalTone.Muted),
            TypewriterTerminalLine.Output("Backup 0412 stored", TypewriterTerminalTone.Success),
            TypewriterTerminalLine.Command("stash list"),
            TypewriterTerminalLine.Output("0410  Nov 7   19.9 GB"),
            TypewriterTerminalLine.Output("0411  Nov 8   20.1 GB"),
            TypewriterTerminalLine.Output("0412  Nov 9   20.3 GB", TypewriterTerminalTone.Accent),
        };

        host.Mount(new TypewriterTerminal
        {
            Title = "backup",
            AutoPlay = false,
            Height = 160,
            MaxWidth = 560,
            ShowsCopy = true,
            Lines = backupLines,
            ControllerRef = t => ctrl = t,
            OnCopied = c => copied = c,
        });

        Assert.Equal(0.0, ctrl!.ScreenScroll.OffsetY, 2);

        ctrl.Complete();
        host.AdvanceClock(16);
        Assert.True(ctrl.ScreenScroll.OffsetY > 0.0, $"Expected scroll container to scroll down to follow line 12, offset={ctrl.ScreenScroll.OffsetY}");

        var copyBtn = host.FindBySlot("arc-typewriter-terminal-copy")!;
        host.Click(copyBtn);
        Assert.Equal("stash backup --to cold-store\nstash list", copied);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void TypewriterTerminal_AnsiAndSpans_StripCleanlyForTranscript()
    {
        var line = TypewriterTerminalLine.Output("  \x1b[32m● Live\x1b[0m  \x1b[36mhttps://lantern.awaui.dev\x1b[0m");
        Assert.Equal("  ● Live  https://lantern.awaui.dev", line.GetPlainText());

        var spanLine = TypewriterTerminalLine.FromSpans(
            [
                new("arc ", TypewriterTerminalTone.Default, Bold: true),
                new("deploy", TypewriterTerminalTone.Accent),
            ],
            TypewriterTerminalLineKind.Command);
        Assert.Equal("arc deploy", spanLine.GetPlainText());
    }

    // --- Visual Verification 2x Retina Screenshots (Real System + Mono Fonts) ----------------------------------------

    [Fact]
    public void TypewriterTerminal_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        IReadOnlyList<TypewriterTerminalLine> previewLines =
        [
            TypewriterTerminalLine.Command("lantern init my-site"),
            TypewriterTerminalLine.Output("Creating a new site in ./my-site", TypewriterTerminalTone.Muted),
            TypewriterTerminalLine.Output("Installing 14 packages...", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.6)),
            TypewriterTerminalLine.Output("Ready in 2.3s", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.9)),
            TypewriterTerminalLine.Command("cd my-site && lantern dev"),
            TypewriterTerminalLine.Output("Local:   http://localhost:4321", TypewriterTerminalTone.Accent),
            TypewriterTerminalLine.Output("Watching for changes", TypewriterTerminalTone.Muted),
        ];

        IReadOnlyList<TypewriterTerminalLine> tonesLines =
        [
            TypewriterTerminalLine.Command("kiln test --watch=false"),
            TypewriterTerminalLine.Output("  PASS parses empty orders (4 ms)", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.3)),
            TypewriterTerminalLine.Output("  PASS rounds totals to the cent (2 ms)", TypewriterTerminalTone.Success),
            TypewriterTerminalLine.Output("  SKIP refunds over 90 days", TypewriterTerminalTone.Warning),
            TypewriterTerminalLine.Output("  FAIL applies the spring coupon", TypewriterTerminalTone.Danger, TimeSpan.FromSeconds(0.4)),
            TypewriterTerminalLine.Output("    expected 18.00, received 20.00", TypewriterTerminalTone.Muted),
            TypewriterTerminalLine.Output("Tests: 1 failed, 1 skipped, 2 passed", TypewriterTerminalTone.Default, TimeSpan.FromSeconds(0.3)),
        ];

        IReadOnlyList<TypewriterTerminalLine> backupLines =
        [
            TypewriterTerminalLine.Command("stash backup --to cold-store"),
            TypewriterTerminalLine.Output("Scanning 3 volumes", TypewriterTerminalTone.Muted),
            TypewriterTerminalLine.Output("  photos     12.4 GB", TypewriterTerminalTone.Default, TimeSpan.FromSeconds(0.3)),
            TypewriterTerminalLine.Output("  documents   1.1 GB"),
            TypewriterTerminalLine.Output("  projects    6.8 GB"),
            TypewriterTerminalLine.Output("Uploading 20.3 GB...", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.5)),
            TypewriterTerminalLine.Output("Verifying checksums", TypewriterTerminalTone.Muted, TimeSpan.FromSeconds(0.8)),
            TypewriterTerminalLine.Output("Backup 0412 stored", TypewriterTerminalTone.Success, TimeSpan.FromSeconds(0.6)),
            TypewriterTerminalLine.Command("stash list"),
            TypewriterTerminalLine.Output("0410  Nov 7   19.9 GB"),
            TypewriterTerminalLine.Output("0411  Nov 8   20.1 GB"),
            TypewriterTerminalLine.Output("0412  Nov 9   20.3 GB", TypewriterTerminalTone.Accent),
        ];

        IReadOnlyList<TypewriterTerminalLine> richLines =
        [
            TypewriterTerminalLine.FromSpans(
                [
                    new("arc ", TypewriterTerminalTone.Default, Bold: true),
                    new("deploy ", TypewriterTerminalTone.Accent),
                    new("--region ", TypewriterTerminalTone.Muted),
                    new("iad ", TypewriterTerminalTone.Default),
                    new("--verify", TypewriterTerminalTone.Muted),
                ],
                TypewriterTerminalLineKind.Command),
            TypewriterTerminalLine.FromSpans(
                [
                    new("  ✓ ", TypewriterTerminalTone.Success, Bold: true),
                    new("Built native AOT bundle ", TypewriterTerminalTone.Default),
                    new("[████████████] 100% ", TypewriterTerminalTone.Accent),
                    new("420ms", TypewriterTerminalTone.Muted, Dim: true),
                ]),
            TypewriterTerminalLine.Output("  \x1b[32m● Live\x1b[0m  \x1b[36mhttps://lantern.awaui.dev\x1b[0m  \x1b[2m(edge iad-04)\x1b[0m"),
        ];

        // 1. Default Light state: Official Preview (completed resting) + Official Tones (finished with Replay button!)
        TypewriterTerminal? previewCtrl = null;
        TypewriterTerminal? tonesCtrl = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "TypewriterTerminal_default.png"),
            width: 640f,
            height: 600f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new TypewriterTerminal
                    {
                        Title = "~/projects/lantern",
                        IsLooping = true,
                        MaxWidth = 560,
                        Lines = previewLines,
                        ControllerRef = t => previewCtrl = t,
                    },
                    new TypewriterTerminal
                    {
                        Title = "test",
                        Prompt = ">",
                        TypingSpeed = 22,
                        MaxWidth = 560,
                        Lines = tonesLines,
                        ControllerRef = t => tonesCtrl = t,
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                previewCtrl?.Complete();
                tonesCtrl?.Complete();
                runFrames();
            });

        // 2. Interactive Light state: Mid-typing command (solid caret mid-word) + Constrained-height scrolling backup + Multi-span controls
        TypewriterTerminal? typingCtrl = null;
        TypewriterTerminal? scrollCtrl = null;
        TypewriterTerminal? spansCtrl = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "TypewriterTerminal_interactive.png"),
            width: 640f,
            height: 700f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6",
                Style = "gap: 20px;",
                Children =
                [
                    new TypewriterTerminal
                    {
                        Title = "~/projects/lantern",
                        IsLooping = true,
                        MaxWidth = 560,
                        Lines = previewLines,
                        ControllerRef = t => typingCtrl = t,
                    },
                    new TypewriterTerminal
                    {
                        Title = "backup",
                        AutoPlay = true,
                        Height = 190,
                        MaxWidth = 560,
                        TypingSpeed = 60,
                        Lines = backupLines,
                        ControllerRef = t => scrollCtrl = t,
                    },
                    new TypewriterTerminal
                    {
                        Title = "deploy — prod",
                        MaxWidth = 560,
                        ShowsCopy = true,
                        ShowsControls = true,
                        CaretStyle = TypewriterTerminalCaretStyle.Bar,
                        Lines = richLines,
                        ControllerRef = t => spansCtrl = t,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                // Advance until typingCtrl is right mid-typing "cd my-site && lan|" on line 4 (~4.35s),
                // scrollCtrl has scrolled down through the backup, and spansCtrl has rendered its rich output!
                for (int i = 0; i < 320; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                    if (typingCtrl is { CompletedLines: 4, CurrentChars: >= 16 })
                    {
                        break;
                    }
                }
                Assert.NotNull(typingCtrl);
                Assert.NotNull(scrollCtrl);
                Assert.NotNull(spansCtrl);
                Assert.True(typingCtrl!.CurrentChars > 0 && typingCtrl.CurrentChars < "cd my-site && lantern dev".Length,
                    $"Expected typingCtrl mid-typing line 4, line={typingCtrl.CompletedLines}, chars={typingCtrl.CurrentChars}");
            });

        // 3. Dark theme state: Official Preview (mid-typing) + Official Tones (completed with Replay button)
        TypewriterTerminal? darkPreview = null;
        TypewriterTerminal? darkTones = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "TypewriterTerminal_dark.png"),
            width: 640f,
            height: 600f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-6",
                Style = "gap: 24px;",
                Children =
                [
                    new TypewriterTerminal
                    {
                        Title = "~/projects/lantern",
                        IsLooping = true,
                        MaxWidth = 560,
                        Lines = previewLines,
                        ControllerRef = t => darkPreview = t,
                    },
                    new TypewriterTerminal
                    {
                        Title = "test",
                        Prompt = ">",
                        TypingSpeed = 22,
                        MaxWidth = 560,
                        Lines = tonesLines,
                        ControllerRef = t => darkTones = t,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                for (int i = 0; i < 320; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                    if (darkPreview is { CompletedLines: 4, CurrentChars: >= 18 })
                    {
                        break;
                    }
                }
                darkTones?.Complete();
                runFrames();
                Assert.NotNull(darkPreview);
                Assert.NotNull(darkTones);
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "TypewriterTerminal_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "TypewriterTerminal_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "TypewriterTerminal_dark.png")));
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
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = ArcMotionLevel.Full });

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
        var fc = new FontCollection();
        var sansFamilies = new List<string>();
        var monoFamilies = new List<string>();

        string[] sansCandidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in sansCandidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                int before = fc.FamilyNames.Count;
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > before)
                {
                    foreach (string name in fc.FamilyNames)
                    {
                        if (!sansFamilies.Contains(name)) sansFamilies.Add(name);
                    }
                    break;
                }
            }
            catch
            {
                // Try next sans candidate.
            }
        }

        string[] monoCandidates =
        [
            "/System/Library/Fonts/SFNSMono.ttf",
            "/System/Library/Fonts/Menlo.ttc",
            "/System/Library/Fonts/Supplemental/Courier New.ttf",
        ];
        foreach (string path in monoCandidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var beforeSet = new HashSet<string>(fc.FamilyNames, StringComparer.OrdinalIgnoreCase);
                fc.Register(File.ReadAllBytes(path));
                foreach (string name in fc.FamilyNames)
                {
                    if (!beforeSet.Contains(name))
                    {
                        monoFamilies.Add(name);
                    }
                }
                if (monoFamilies.Count > 0) break;
            }
            catch
            {
                // Try next mono candidate.
            }
        }

        if (sansFamilies.Count > 0)
        {
            string[] sansArr = [.. sansFamilies];
            string[] monoArr = monoFamilies.Count > 0 ? [.. monoFamilies] : sansArr;
            fc.SetGenericFamily("sans-serif", sansArr);
            fc.SetGenericFamily("system-ui", sansArr);
            fc.SetGenericFamily("ui-sans-serif", sansArr);
            fc.SetGenericFamily("monospace", monoArr);
            fc.SetGenericFamily("ui-monospace", monoArr);
            return new DefaultTextEngine(fc, defaultFontFamilies: sansArr);
        }

        return new TestTextEngine();
    }
}
