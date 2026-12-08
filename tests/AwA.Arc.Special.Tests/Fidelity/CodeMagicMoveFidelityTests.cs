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
public sealed class CodeMagicMoveFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static IReadOnlyList<CodeMagicMoveStep> CreateThemeToggleSteps() =>
    [
        CodeMagicMoveStep.From(
            "Start with a label",
            """
            export function ThemeToggle() {
              return <span>Light</span>;
            }
            """,
            "A label that always says light."),
        CodeMagicMoveStep.From(
            "Remember the mode",
            """
            import { useState } from "react";

            export function ThemeToggle() {
              const [mode, setMode] = useState("light");
              return <span>Light</span>;
            }
            """,
            "Import useState and keep the current mode."),
        CodeMagicMoveStep.From(
            "Flip it on click",
            """
            import { useState } from "react";

            export function ThemeToggle() {
              const [mode, setMode] = useState("light");
              const dark = mode === "dark";
              function flip() {
                setMode(dark ? "light" : "dark");
              }
              return (
                <button onClick={flip}>{mode}</button>
              );
            }
            """,
            "Turn the label into a button that swaps the mode."),
        CodeMagicMoveStep.From(
            "Say what it does",
            """
            import { useState } from "react";

            export function ThemeToggle() {
              const [mode, setMode] = useState("light");
              const dark = mode === "dark";
              function flip() {
                setMode(dark ? "light" : "dark");
              }
              return (
                <button
                  onClick={flip}
                  aria-pressed={dark}
                >
                  {dark ? "Dark" : "Light"}
                </button>
              );
            }
            """,
            "Mark the button pressed while dark mode is on."),
    ];

    private static IReadOnlyList<CodeMagicMoveStep> CreateJsonSteps() =>
    [
        CodeMagicMoveStep.From(
            "Minimal config",
            """
            {
              "compilerOptions": {
                "target": "ES2022",
                "module": "ESNext"
              }
            }
            """,
            "Baseline TypeScript compiler target."),
        CodeMagicMoveStep.From(
            "Enable strict checks",
            """
            {
              "compilerOptions": {
                "target": "ES2022",
                "module": "ESNext",
                "strict": true,
                "noUncheckedIndexedAccess": true
              }
            }
            """,
            "Catch nullability and index access bugs at compile time."),
    ];

    [Fact]
    public void CodeMagicMove_SourceNormalizationAndWordSplitting_MatchesArcSpec()
    {
        string raw = "\n\n    \tconst msg = \"hello \\\"world\\\"\"; // note  \r\n    \treturn msg;  \n\n";
        string normalized = CodeMagicMoveSource.Normalize(raw);
        Assert.Equal("const msg = \"hello \\\"world\\\"\"; // note\nreturn msg;", normalized);

        CodeMagicMoveSource src = CodeMagicMoveSource.Parse(raw);
        Assert.Equal(2, src.LineCount);
        Assert.Contains(src.Words, w => w.Text == "\"hello \\\"world\\\"\"" && w.Line == 0);
        Assert.Contains(src.Words, w => w.Text == "// note" && w.Line == 0);
        Assert.Contains(src.Words, w => w.Text == "return" && w.Line == 1 && w.Column == 0);
        Assert.Contains(src.Words, w => w.Text == ";" && w.Line == 1);
    }

    [Fact]
    public void CodeMagicMove_DiffLcsDistanceBandsAndLineCounts_MatchesArcSpec()
    {
        var steps = CreateThemeToggleSteps();
        CodeMagicMoveSource s0 = CodeMagicMoveSource.Parse(steps[0].Code);
        CodeMagicMoveSource s1 = CodeMagicMoveSource.Parse(steps[1].Code);

        int[] match01 = CodeMagicMoveDiff.Match(s0, s1);
        CodeMagicMoveBand[] bands01 = CodeMagicMoveDiff.Bands(s1, match01);
        var (added01, removed01) = CodeMagicMoveDiff.LineCounts(s0, s1);

        // Step 1 adds `import ...` (line 0) and `const [mode, setMode] = useState("light");` (line 3).
        Assert.Equal(2, added01);
        Assert.Equal(0, removed01);
        Assert.Equal(2, bands01.Length);
        Assert.Equal(new CodeMagicMoveBand(0, 1), bands01[0]);
        Assert.Equal(new CodeMagicMoveBand(3, 1), bands01[1]);

        // Distance matching pairs moved lines that LCS skipped.
        CodeMagicMoveSource from = CodeMagicMoveSource.Parse("alpha();\nbeta();");
        CodeMagicMoveSource to = CodeMagicMoveSource.Parse("beta();\nalpha();");
        int[] swapMatch = CodeMagicMoveDiff.Match(from, to);
        Assert.All(swapMatch, m => Assert.True(m >= 0, "All words in swapped lines should be matched by LCS + distance."));
    }

    [Fact]
    public void CodeMagicMove_PlanChoreography_RemovalGlideTypingCaretAndSnapshotRebase()
    {
        var steps = CreateThemeToggleSteps();
        CodeMagicMoveSource s1 = CodeMagicMoveSource.Parse(steps[1].Code);
        CodeMagicMoveSource s2 = CodeMagicMoveSource.Parse(steps[2].Code);
        int[] m12 = CodeMagicMoveDiff.Match(s1, s2);
        CodeMagicMoveBand[] b12 = CodeMagicMoveDiff.Bands(s2, m12);

        var plan = new CodeMagicMovePlan(new CodeMagicMoveScene(s1, []), s2, b12);
        Assert.True(plan.HasRemovals, "Removing <span>Light</span> should mark HasRemovals.");
        Assert.Equal(CodeMagicMovePlan.RemovalLeadMs, plan.GlideStart);
        Assert.True(plan.TypedChars > 0);
        Assert.True(plan.Duration > plan.TypeStart);

        // Mid-removal: removed words lift upward and lose alpha.
        plan.Evaluate(CodeMagicMovePlan.RemoveMs * 0.5);
        bool sawLiftingRemoved = false;
        for (int k = 0; k < plan.Roles.Length; k++)
        {
            if (plan.Roles[k] == CodeMagicMoveRole.Removed)
            {
                Assert.True(plan.Y[k] < plan.ToY[k]);
                Assert.InRange(plan.Alpha[k], 0.01, 0.99);
                sawLiftingRemoved = true;
            }
        }
        Assert.True(sawLiftingRemoved);

        // Mid-typing: caret visible with alpha == 1, some typed words partially revealed, height interpolated.
        double midType = (plan.TypeStart + plan.LastCharTime) * 0.5;
        plan.Evaluate(midType);
        Assert.True(plan.Caret.Alpha > 0.9, $"Expected active typing caret at t={midType:F1}, got alpha={plan.Caret.Alpha:F3}");
        Assert.True(plan.Lines > s1.LineCount && plan.Lines <= s2.LineCount);

        // Snapshot rebasing preserves current fractional coordinates.
        CodeMagicMoveScene snap = plan.Snapshot();
        Assert.Equal(plan.Lines, snap.Lines, 4);

        // End of move: caret faded out, height equals target, all bands visible.
        plan.Evaluate(plan.Duration);
        Assert.Equal(0.0, plan.Caret.Alpha, 4);
        Assert.Equal(s2.LineCount, plan.Lines, 4);
        Assert.All(plan.BandAlpha, a => Assert.Equal(1.0, a, 4));
    }

    [Fact]
    public void CodeMagicMove_DrawingSurfaceAnimation_ZeroDomRebuildsAndSmoothHeightMorph()
    {
        using var host = new SpecialTestHost(width: 760f, height: 640f);
        CodeMagicMove? controller = null;
        int notifiedIndex = -1;

        host.Mount(new Div
        {
            Class = "p-4 flex justify-center bg-background",
            Children =
            [
                new CodeMagicMove
                {
                    FileName = "theme-toggle.tsx",
                    Language = "tsx",
                    AutoPlay = false,
                    Steps = CreateThemeToggleSteps(),
                    ControllerRef = c => controller = c,
                    OnValueChanged = (i, _) => notifiedIndex = i,
                },
            ],
        });

        Assert.NotNull(controller);
        var surfaceBefore = host.FindBySlot("arc-code-magic-move-surface") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);
        float heightStep0 = surfaceBefore.LastMeasuredSize.Height;
        Assert.True(heightStep0 > 40f);

        // Step 0 -> Step 2 (3 lines -> 12 lines)
        host.Click(host.FindAllBySlot("arc-code-magic-move-step")[2]);
        Assert.Equal(2, notifiedIndex);
        Assert.True(controller.IsMoving);

        // Advance mid-move frames and verify ZERO DOM rebuilds + growing height
        float midHeight = heightStep0;
        for (int f = 0; f < 30; f++)
        {
            host.AdvanceClock(16);
            var surfaceNow = host.FindBySlot("arc-code-magic-move-surface") as DrawingSurfaceElement;
            Assert.Same(surfaceBefore, surfaceNow);
            midHeight = surfaceNow!.LastMeasuredSize.Height;
        }
        Assert.True(midHeight > heightStep0 + 10f, $"Expected surface height to grow mid-move: step0={heightStep0}, mid={midHeight}");

        // Settle completely
        for (int f = 0; f < 160; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(controller.IsMoving);
        float heightStep2 = surfaceBefore.LastMeasuredSize.Height;
        Assert.True(heightStep2 > midHeight, $"Expected final step 2 height ({heightStep2}) > mid-move height ({midHeight})");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeMagicMove_MidMoveReversalAndInterruption_PreservesContinuity()
    {
        using var host = new SpecialTestHost(width: 760f, height: 640f);
        CodeMagicMove? controller = null;

        host.Mount(new CodeMagicMove
        {
            FileName = "theme-toggle.tsx",
            Language = "tsx",
            AutoPlay = false,
            Steps = CreateThemeToggleSteps(),
            ControllerRef = c => controller = c,
        });

        Assert.NotNull(controller);
        controller.GoTo(2);
        var initialPlan = controller.ActivePlan;
        Assert.NotNull(initialPlan);

        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        double forwardTime = controller.MoveTime;
        Assert.True(forwardTime > 100.0);

        // Stepping back to origin (0) reverses the SAME timeline instead of allocating a new plan.
        controller.GoTo(0);
        Assert.Same(initialPlan, controller.ActivePlan);
        for (int i = 0; i < 5; i++) host.AdvanceClock(16);
        Assert.True(controller.MoveTime < forwardTime, "Reversing mid-move should decrease MoveTime along the same plan.");

        // Stepping to a third step (3) mid-move rebases smoothly from snapshot into a new plan.
        controller.GoTo(3);
        Assert.NotNull(controller.ActivePlan);
        Assert.NotSame(initialPlan, controller.ActivePlan);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeMagicMove_DragScrubCommitRewindAndRubberBand()
    {
        using var host = new SpecialTestHost(width: 760f, height: 640f);
        CodeMagicMove? controller = null;

        host.Mount(new CodeMagicMove
        {
            FileName = "theme-toggle.tsx",
            Language = "tsx",
            AutoPlay = false,
            Steps = CreateThemeToggleSteps(),
            ControllerRef = c => controller = c,
        });

        Assert.NotNull(controller);

        // 1. Right drag past step 0 triggers rubber band and springs back to 0.
        controller.BeginDrag();
        controller.DragTo(120.0);
        Assert.True(controller.RubberOffset > 10.0, $"Expected positive rubber band pull, got {controller.RubberOffset}");
        controller.EndDrag(120.0, 0.0);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, controller.RubberOffset, 2);

        // 2. Short left drag (< 1/3) rewinds without committing.
        controller.BeginDrag();
        controller.DragTo(-40.0);
        Assert.NotNull(controller.ActivePlan);
        controller.EndDrag(-40.0, 0.0);
        Assert.Equal(0, controller.CurrentIndex);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Null(controller.ActivePlan);

        // 3. Long left drag (> 1/3) commits to step 1.
        controller.BeginDrag();
        controller.DragTo(-240.0);
        controller.EndDrag(-240.0, 0.0);
        Assert.Equal(1, controller.CurrentIndex);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeMagicMove_KeyboardAutoplayAndReducedMotion()
    {
        using var host = new SpecialTestHost(width: 760f, height: 640f);
        CodeMagicMove? controller = null;

        host.Mount(new CodeMagicMove
        {
            FileName = "theme-toggle.tsx",
            Language = "tsx",
            AutoPlay = true,
            Interval = TimeSpan.FromMilliseconds(500),
            Steps = CreateThemeToggleSteps(),
            ControllerRef = c => controller = c,
        });

        Assert.NotNull(controller);
        Assert.True(controller.IsPlaying);

        // Hover pauses autoplay dwell countdown.
        var card = host.FindBySlot("arc-code-magic-move")!;
        var rect = card.GetBoundingClientRect();
        host.MoveTo(new Point(rect.Left + 24f, rect.Top + 24f));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(0, controller.CurrentIndex);

        // Leave hover -> autoplay advances to step 1.
        host.MoveTo(new Point(1f, 1f));
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(1, controller.CurrentIndex);

        // Keyboard navigation stops autoplay and moves directly.
        var surface = host.FindBySlot("arc-code-magic-move-surface")!;
        surface.Focus();
        host.KeyDown(surface, "End");
        Assert.Equal(3, controller.CurrentIndex);
        Assert.False(controller.IsPlaying);
        host.KeyDown(surface, "Home");
        Assert.Equal(0, controller.CurrentIndex);

        // Reduced motion disables autoplay and settles immediately.
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        controller.GoTo(2);
        Assert.False(controller.IsMoving);
        Assert.False(controller.IsPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeMagicMove_SyntaxHighlighter_ClassifiesTsxCSharpAndJson()
    {
        // TSX
        CodeMagicMoveSource tsx = CodeMagicMoveSource.Parse(CreateThemeToggleSteps()[3].Code);
        CodeMagicMoveSyntaxKind[] tsxKinds = CodeMagicMoveHighlighter.Classify(tsx, "tsx", "theme-toggle.tsx");
        Assert.Equal(CodeMagicMoveSyntaxKind.Keyword, KindOf(tsx, tsxKinds, "import"));
        Assert.Equal(CodeMagicMoveSyntaxKind.String, KindOf(tsx, tsxKinds, "\"react\""));
        Assert.Equal(CodeMagicMoveSyntaxKind.Function, KindOf(tsx, tsxKinds, "ThemeToggle"));
        Assert.Equal(CodeMagicMoveSyntaxKind.None, KindOf(tsx, tsxKinds, "useState", line: 0));
        Assert.Equal(CodeMagicMoveSyntaxKind.Function, KindOf(tsx, tsxKinds, "useState", line: 3));
        Assert.Equal(CodeMagicMoveSyntaxKind.Tag, KindOf(tsx, tsxKinds, "button"));
        Assert.Equal(CodeMagicMoveSyntaxKind.Property, KindOf(tsx, tsxKinds, "onClick"));
        // JSX text content between `>` and `<` stays plain text rather than Type.
        CodeMagicMoveSource tsxStep0 = CodeMagicMoveSource.Parse(CreateThemeToggleSteps()[0].Code);
        CodeMagicMoveSyntaxKind[] tsxStep0Kinds = CodeMagicMoveHighlighter.Classify(tsxStep0, "tsx", "theme-toggle.tsx");
        Assert.Equal(CodeMagicMoveSyntaxKind.None, KindOf(tsxStep0, tsxStep0Kinds, "Light"));

        // C#
        CodeMagicMoveSource cs = CodeMagicMoveSource.Parse("public async Task<string> LoadAsync(CancellationToken ct) => \"ok\";");
        CodeMagicMoveSyntaxKind[] csKinds = CodeMagicMoveHighlighter.Classify(cs, "csharp", "Service.cs");
        Assert.Equal(CodeMagicMoveSyntaxKind.Keyword, KindOf(cs, csKinds, "public"));
        Assert.Equal(CodeMagicMoveSyntaxKind.Type, KindOf(cs, csKinds, "CancellationToken"));
        Assert.Equal(CodeMagicMoveSyntaxKind.Function, KindOf(cs, csKinds, "LoadAsync"));
        Assert.Equal(CodeMagicMoveSyntaxKind.String, KindOf(cs, csKinds, "\"ok\""));

        // JSON
        CodeMagicMoveSource json = CodeMagicMoveSource.Parse(CreateJsonSteps()[1].Code);
        CodeMagicMoveSyntaxKind[] jsonKinds = CodeMagicMoveHighlighter.Classify(json, "json", "tsconfig.json");
        Assert.Equal(CodeMagicMoveSyntaxKind.Property, KindOf(json, jsonKinds, "\"strict\""));
        Assert.Equal(CodeMagicMoveSyntaxKind.Keyword, KindOf(json, jsonKinds, "true"));
        Assert.Equal(CodeMagicMoveSyntaxKind.String, KindOf(json, jsonKinds, "\"ES2022\""));
    }

    private static CodeMagicMoveSyntaxKind KindOf(CodeMagicMoveSource source, CodeMagicMoveSyntaxKind[] kinds, string wordText, int? line = null)
    {
        for (int i = 0; i < source.Words.Length; i++)
        {
            if (string.Equals(source.Words[i].Text, wordText, StringComparison.Ordinal)
                && (!line.HasValue || source.Words[i].Line == line.Value))
            {
                return kinds[i];
            }
        }
        throw new InvalidOperationException($"Word '{wordText}' not found in source.");
    }

    [Fact]
    public void CodeMagicMove_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: official ThemeToggle TSX walkthrough at step 2 (resting with bands, +2/−0 counts, active pill)
        //    plus a compact narrow card (< 520px) underneath to verify responsive stacking.
        CodeMagicMove? defaultCtrl = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "CodeMagicMove_default.png"),
            width: 740f,
            height: 700f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    new CodeMagicMove
                    {
                        FileName = "theme-toggle.tsx",
                        Language = "tsx",
                        Label = "Building a theme toggle",
                        AutoPlay = false,
                        Steps = CreateThemeToggleSteps(),
                        ControllerRef = c => defaultCtrl = c,
                    },
                    new Div
                    {
                        Style = "width: 440px;",
                        Children =
                        [
                            new CodeMagicMove
                            {
                                FileName = "tsconfig.json",
                                Language = "json",
                                Label = "Hardening tsconfig.json",
                                AutoPlay = false,
                                Value = 1,
                                Steps = CreateJsonSteps(),
                            },
                        ],
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                defaultCtrl!.GoTo(1);
                for (int i = 0; i < 160; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive mid-Magic-Move state:
        //    Top: theme-toggle.tsx caught mid-transition (step 1 -> step 2) while words glide, old <span> lifts away,
        //         new code types behind the glowing accent caret, and changed-line bands fade in.
        //    Bottom: default C# WeatherService.cs caught mid-transition (step 0 -> step 2).
        CodeMagicMove? tsxInteractive = null;
        CodeMagicMove? csInteractive = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "CodeMagicMove_interactive.png"),
            width: 740f,
            height: 780f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    new CodeMagicMove
                    {
                        FileName = "theme-toggle.tsx",
                        Language = "tsx",
                        Label = "Building a theme toggle",
                        AutoPlay = false,
                        Steps = CreateThemeToggleSteps(),
                        ControllerRef = c => tsxInteractive = c,
                    },
                    new CodeMagicMove
                    {
                        Language = "csharp",
                        AutoPlay = false,
                        ControllerRef = c => csInteractive = c,
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Settle TSX to step 1 first
                tsxInteractive!.GoTo(1);
                for (int i = 0; i < 160; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Trigger both moves simultaneously and stop right in the rich typing+glide window (~850ms)
                tsxInteractive.GoTo(2);
                csInteractive!.GoTo(2);
                for (int i = 0; i < 54; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: official ThemeToggle TSX at step 3 (aria-pressed) + JSON config card
        CodeMagicMove? darkCtrl = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "CodeMagicMove_dark.png"),
            width: 740f,
            height: 880f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col items-center gap-5 bg-background p-5",
                Children =
                [
                    new CodeMagicMove
                    {
                        FileName = "theme-toggle.tsx",
                        Language = "tsx",
                        Label = "Building a theme toggle",
                        AutoPlay = true,
                        Steps = CreateThemeToggleSteps(),
                        ControllerRef = c => darkCtrl = c,
                    },
                    new CodeMagicMove
                    {
                        FileName = "tsconfig.json",
                        Language = "json",
                        Label = "Hardening tsconfig.json",
                        AutoPlay = false,
                        Value = 1,
                        Steps = CreateJsonSteps(),
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                darkCtrl!.GoTo(3);
                for (int i = 0; i < 230; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "CodeMagicMove_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CodeMagicMove_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CodeMagicMove_dark.png")));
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
        TextEngine textEngine = CreateShotTextEngine();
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
