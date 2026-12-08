using System;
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
using ArcButton = AwA.Arc.Button;
using ArcSlider = AwA.Arc.Slider;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class GlassCardFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void GlassCard_SupportsArbitraryChildren_AndBackwardsCompatibleFallback()
    {
        using var host = new SpecialTestHost(width: 800f, height: 500f);
        host.Mount(new Div
        {
            Class = "flex items-start gap-6 p-6",
            Children =
            [
                new GlassCard
                {
                    Width = 320f,
                    Children =
                    [
                        new UIText("Evening swim") { Id = "custom-heading", Class = "text-lg font-semibold" },
                        new UIText("Low tide at 18:40.") { Id = "custom-body", Class = "text-sm" },
                    ],
                },
                new GlassCard
                {
                    Eyebrow = "Legacy Eyebrow",
                    Title = "Legacy Title",
                    Subtitle = "Legacy Subtitle",
                },
            ],
        });

        Assert.NotNull(host.FindById("custom-heading"));
        Assert.NotNull(host.FindById("custom-body"));
        var cards = host.FindAllBySlot("arc-glass-card");
        Assert.Equal(2, cards.Count);
        Assert.Equal("true", cards[0].GetAttribute("data-frosted"));
        Assert.Equal("false", cards[0].GetAttribute("data-solid"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassCard_PointerTrackingAndTilt_AnimatesWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 760f, height: 420f);
        host.Mount(BuildTidewaterPreview(maxTilt: 8.0));

        var cardElBefore = host.FindBySlot("arc-glass-card")!;
        var paneBefore = host.FindBySlot("arc-glass-card-pane") as DrawingSurfaceElement;
        var contentBefore = host.FindBySlot("arc-glass-card-content")!;
        Assert.NotNull(paneBefore);

        var rect = cardElBefore.GetBoundingClientRect();
        Assert.True(rect.Width > 300f && rect.Height > 100f, $"Unexpected GlassCard bounds: {rect}");

        // Move pointer to top-right corner: right edge tips away (leanX > 0), top edge tips away (leanY > 0)
        host.MoveTo(new Point(rect.Left + rect.Width * 0.88f, rect.Top + rect.Height * 0.14f));
        for (int i = 0; i < 18; i++)
        {
            host.AdvanceClock(16);
        }

        var cardElMid = host.FindBySlot("arc-glass-card")!;
        var paneMid = host.FindBySlot("arc-glass-card-pane") as DrawingSurfaceElement;
        var contentMid = host.FindBySlot("arc-glass-card-content")!;
        Assert.Same(cardElBefore, cardElMid);
        Assert.Same(paneBefore, paneMid);
        Assert.Same(contentBefore, contentMid);
        Assert.Equal("true", cardElMid.GetAttribute("data-hover"));

        string? transform = contentMid.GetStyleOverride("transform");
        Assert.NotNull(transform);
        Assert.Contains("perspective(", transform, StringComparison.Ordinal);
        Assert.Contains("rotateY(", transform, StringComparison.Ordinal);
        Assert.Contains("rotateX(", transform, StringComparison.Ordinal);

        // Move pointer off the card: should return smoothly to rest (transform cleared)
        host.MoveTo(new Point(4f, 4f));
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(paneBefore, host.FindBySlot("arc-glass-card-pane"));
        Assert.Equal("false", cardElBefore.GetAttribute("data-hover"));
        Assert.Null(contentBefore.GetStyleOverride("transform"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassCard_TiltSignal_DrivesLeanAndSheen_AndPointerTakesOver()
    {
        using var host = new SpecialTestHost(width: 760f, height: 360f);
        host.Mount(BuildTiltSignalScene(tiltX: 0.6, tiltY: -0.4));

        var content = host.FindBySlot("arc-glass-card-content")!;
        string? initialTransform = content.GetStyleOverride("transform");
        Assert.NotNull(initialTransform);
        Assert.Contains("rotateY(6deg)", initialTransform, StringComparison.Ordinal);
        Assert.Contains("rotateX(4deg)", initialTransform, StringComparison.Ordinal);

        // Pointer enters on left-bottom corner: should override tilt signal to negative rotateY, negative rotateX
        var card = host.FindBySlot("arc-glass-card")!;
        var rect = card.GetBoundingClientRect();
        host.MoveTo(new Point(rect.Left + rect.Width * 0.10f, rect.Top + rect.Height * 0.90f));
        for (int i = 0; i < 35; i++)
        {
            host.AdvanceClock(16);
        }

        string? pointerTransform = content.GetStyleOverride("transform");
        Assert.NotNull(pointerTransform);
        Assert.Contains("rotateY(-", pointerTransform, StringComparison.Ordinal);
        Assert.Contains("rotateX(-", pointerTransform, StringComparison.Ordinal);

        // Pointer exits: should spring back to Tilt signal (6deg, 4deg)
        host.MoveTo(new Point(2f, 2f));
        for (int i = 0; i < 100; i++)
        {
            host.AdvanceClock(16);
        }

        string? restoredTransform = content.GetStyleOverride("transform");
        Assert.NotNull(restoredTransform);
        Assert.Contains("rotateY(6deg)", restoredTransform, StringComparison.Ordinal);
        Assert.Contains("rotateX(4deg)", restoredTransform, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassCard_FrostedBlursBackdrop_WhereasNoBackdropKeepsStripesSharp()
    {
        // Compare vertical pixel gradient across a high-contrast stripe edge inside Frosted vs NoBackdrop card.
        double frostedEdgeDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: false);
        double noBackdropEdgeDelta = MeasureStripeEdgeSharpness(noBackdrop: true, reduceTransparency: false);
        double solidEdgeDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: true);

        // NoBackdrop keeps stripes sharp through FallbackTint; Frosted blurs them smoothly; Solid hides stripes completely.
        Assert.True(noBackdropEdgeDelta > frostedEdgeDelta * 1.4,
            $"Expected NoBackdrop edge delta ({noBackdropEdgeDelta:F2}) to be substantially sharper than Frosted ({frostedEdgeDelta:F2}).");
        Assert.True(solidEdgeDelta < 2.0,
            $"Expected ReduceTransparency opaque card to hide stripes completely, got delta={solidEdgeDelta:F2}.");
    }

    [Fact]
    public void GlassCard_ReducedMotion_DisablesTiltAndSheen()
    {
        using var host = new SpecialTestHost(width: 760f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });

        host.Mount(BuildTiltSignalScene(tiltX: 0.8, tiltY: -0.7));

        var card = host.FindBySlot("arc-glass-card")!;
        var content = host.FindBySlot("arc-glass-card-content")!;
        Assert.Null(content.GetStyleOverride("transform"));

        var rect = card.GetBoundingClientRect();
        host.MoveTo(new Point(rect.Left + rect.Width * 0.9f, rect.Top + rect.Height * 0.1f));
        host.AdvanceClock(100);

        Assert.Null(content.GetStyleOverride("transform"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassCard_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Tidewater Preview (flat frosted) + NoBackdrop (crisp stripes)
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassCard_default.png"),
            width: 760f,
            height: 650f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildTidewaterPreview(maxTilt: 6.0),
                    BuildNoBackdropScene(),
                ],
            });

        // 2. Interactive state: Pointer-tilted Tidewater card (with specular rim glow & sheen) + TiltSignal (0.6, -0.4)
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassCard_interactive.png"),
            width: 760f,
            height: 770f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildTidewaterPreview(maxTilt: 8.0),
                    BuildTiltSignalScene(tiltX: 0.6, tiltY: -0.4, includeSliders: true),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var cards = FindAllBySlot(root.RootElement, "arc-glass-card");
                var topRect = cards[0].GetBoundingClientRect();
                var pt = new Point(topRect.Left + topRect.Width * 0.84f, topRect.Top + topRect.Height * 0.18f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 24; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Tidewater Preview (dark frosted + pointer sheen) + NoBackdrop (dark fallback)
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassCard_dark.png"),
            width: 760f,
            height: 650f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildTidewaterPreview(maxTilt: 6.0),
                    BuildNoBackdropScene(),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var cards = FindAllBySlot(root.RootElement, "arc-glass-card");
                var topRect = cards[0].GetBoundingClientRect();
                var pt = new Point(topRect.Left + topRect.Width * 0.24f, topRect.Top + topRect.Height * 0.22f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassCard_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassCard_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassCard_dark.png")));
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
        var diagnostics = new System.Collections.Generic.List<UIDiagnostic>();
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
                // Fall back to next candidate or TestTextEngine
            }
        }
        return new TestTextEngine();
    }

    private static System.Collections.Generic.List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new System.Collections.Generic.List<Element>();
        var stack = new System.Collections.Generic.Stack<Element>();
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

    private static double MeasureStripeEdgeSharpness(bool noBackdrop, bool reduceTransparency)
    {
        using var host = new SpecialTestHost(width: 520f, height: 260f, scale: 1f);
        host.Mount(new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 260px; background: #FFFFFF;",
            Children =
            [
                // Hard high-contrast horizontal split right through the center of the card
                new Div { Style = "position: absolute; left: 0; right: 0; top: 0; height: 130px; background: #102A70;" },
                new Div { Style = "position: absolute; left: 0; right: 0; top: 130px; height: 130px; background: #F5D46A;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassCard
                        {
                            Width = 280f,
                            Height = 140f,
                            NoBackdrop = noBackdrop,
                            ReduceTransparency = reduceTransparency,
                            Children = [new Div()],
                        },
                    ],
                },
            ],
        });

        using var bmp = host.RenderBitmap(Color.White);
        int sampleX = 260;
        double maxRowDelta = 0.0;
        for (int y = 122; y < 138; y++)
        {
            var r0 = ReadPixelRgb(bmp, sampleX, y);
            var r1 = ReadPixelRgb(bmp, sampleX, y + 1);
            double d = Math.Abs(r0.R - r1.R) + Math.Abs(r0.G - r1.G) + Math.Abs(r0.B - r1.B);
            if (d > maxRowDelta) maxRowDelta = d;
        }
        return maxRowDelta;
    }

    private static (int R, int G, int B) ReadPixelRgb(Bitmap bmp, int x, int y)
    {
        var row = bmp.GetRow(y);
        int off = x * 4;
        return bmp.Format == PixelFormat.Bgra8888
            ? (row[off + 2], row[off + 1], row[off])
            : (row[off], row[off + 1], row[off + 2]);
    }

    private static Node BuildTidewaterPreview(double maxTilt)
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 380px; border-radius: 14px; background: linear-gradient(135deg, #1E2A4A 0%, #3B2F5C 55%, #0F3B45 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 60px; top: 40px; width: 220px; height: 220px; border-radius: 9999px; background: #F28C6B;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 420px; top: 150px; width: 260px; height: 260px; border-radius: 9999px; background: #5DC8C0;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 300px; top: -60px; width: 160px; height: 160px; border-radius: 9999px; background: #F5D46A;" },
                new UIText("Tidewater")
                {
                    Class = "pointer-events-none absolute font-bold select-none",
                    Style = "left: 40px; top: 268px; font-size: 72px; line-height: 1; color: #F4EFE6;",
                },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassCard
                        {
                            Width = 320f,
                            MaxTilt = maxTilt,
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 10px;",
                                    Children =
                                    [
                                        new UIText("Evening swim") { Class = "font-semibold text-foreground", Style = "font-size: 20px; line-height: 1.25;" },
                                        new UIText("Low tide at 18:40. The north cove stays calm until dark, with water at 19°C.")
                                        {
                                            Class = "text-sm text-foreground leading-relaxed",
                                            Style = "opacity: 0.8;",
                                        },
                                        new Div
                                        {
                                            Class = "flex items-center",
                                            Style = "gap: 8px; margin-top: 6px;",
                                            Children =
                                            [
                                                new ArcButton { Variant = ButtonVariant.Primary, Size = ControlSize.Small, Children = [new UIText("Save spot")] },
                                                new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [new UIText("Share")] },
                                            ],
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildTiltSignalScene(double tiltX, double tiltY, bool includeSliders = false)
    {
        var stage = new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 300px; border-radius: 14px; background: linear-gradient(45deg, #F3E3C7 0%, #E9B8A6 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 80px; top: 60px; width: 180px; height: 180px; border-radius: 24px; background: #2F6F73;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 380px; top: 20px; width: 200px; height: 200px; border-radius: 9999px; background: #D9573B;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 250px; top: 180px; width: 120px; height: 120px; border-radius: 9999px; background: #3C3A6E;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassCard
                        {
                            Width = 280f,
                            MaxTilt = 10.0,
                            Tilt = new Point((float)tiltX, (float)tiltY),
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 6px;",
                                    Children =
                                    [
                                        new UIText("Studio pass") { Class = "font-semibold text-foreground", Style = "font-size: 18px; line-height: 1.25;" },
                                        new UIText("Ines Varga · Level 3 · Room B") { Class = "text-sm text-foreground", Style = "opacity: 0.8;" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };

        if (!includeSliders) return stage;

        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "gap: 12px;",
            Children =
            [
                stage,
                new Div
                {
                    Class = "grid w-full grid-cols-2",
                    Style = "max-width: 520px; gap: 24px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-1",
                            Children =
                            [
                                new UIText("Tilt X: 0.60") { Class = "text-xs font-medium text-foreground" },
                                new ArcSlider { Min = -1.0, Max = 1.0, Step = 0.05, Value = tiltX },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-1",
                            Children =
                            [
                                new UIText("Tilt Y: -0.40") { Class = "text-xs font-medium text-foreground" },
                                new ArcSlider { Min = -1.0, Max = 1.0, Step = 0.05, Value = tiltY },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private static Node BuildNoBackdropScene()
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden bg-surface-muted",
            Style = "height: 220px; border-radius: 14px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                    Style = "top: 0; bottom: 0; gap: 14px;",
                    Children =
                    [
                        new Div { Style = "height: 18px; width: 100%; background: #4C7DD9;" },
                        new Div { Style = "height: 18px; width: 100%; background: #E3A63B;" },
                        new Div { Style = "height: 18px; width: 100%; background: #47A57A;" },
                        new Div { Style = "height: 18px; width: 100%; background: #C8506B;" },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassCard
                        {
                            Width = 300f,
                            NoBackdrop = true,
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col",
                                    Style = "gap: 6px;",
                                    Children =
                                    [
                                        new UIText("Release notes") { Class = "font-semibold text-foreground", Style = "font-size: 18px; line-height: 1.25;" },
                                        new UIText("Version 4.2 is ready to install.") { Class = "text-sm text-foreground", Style = "opacity: 0.8;" },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
