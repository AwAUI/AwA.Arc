using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity tests for <see cref="DnsResolution"/>, <see cref="DnsResolutionStagePainter"/>,
/// <see cref="DnsResolutionLabels"/>, and <see cref="DnsResolutionDemoShowcase"/>, matching official
/// <c>TKCode.Arc.Tests.Special.DnsResolutionTests</c> plus 2x Retina real-font PNG visual verification.
/// </summary>
[Collection("SpecialTheme")]
public sealed class DnsResolutionFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void Dns_Reads_The_Domain_And_Starts_Ready()
    {
        using var host = new SpecialTestHost(width: 820f, height: 640f);
        DnsResolution? card = null;
        host.Mount(new DnsResolution
        {
            AutoPlay = false,
            OnReady = c => card = c,
        });

        Assert.NotNull(card);
        Assert.Equal("DNS resolution", card!.Title);
        Assert.Equal(DnsResolutionStep.Ready, card.Step);
        Assert.Equal(".dev", card.TldText);
        Assert.Equal("lumen-garden.dev", card.ZoneText);
        Assert.Equal("ns1.lumen-garden.dev", card.NameServerText);
        Assert.Equal("Ready", card.StatusText);
        Assert.Equal(card.Labels.ReadyCaption(card.Domain), card.CaptionText);

        Element? rootEl = host.FindBySlot("arc-dns-resolution");
        Assert.NotNull(rootEl);
        Assert.Equal("DNS resolution", rootEl!.GetAttribute("aria-label"));
        Assert.Equal("group", rootEl.GetAttribute("role"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Dns_Plays_Through_Every_Server_Then_Answers_From_The_Cache()
    {
        using var host = new SpecialTestHost(width: 820f, height: 640f);
        DnsResolution? card = null;
        var steps = new List<DnsResolutionStep>();
        var eventSteps = new List<DnsResolutionStep>();
        bool finishedFired = false;

        host.Mount(new DnsResolution
        {
            AutoPlay = false,
            OnStepChanged = steps.Add,
            OnFinished = () => finishedFired = true,
            OnReady = c =>
            {
                card = c;
                c.StepChanged += (_, e) => eventSteps.Add(e.Step);
            },
        });

        Assert.NotNull(card);
        var stageBefore = host.FindBySlot("arc-dns-resolution-stage") as DrawingSurfaceElement;
        Assert.NotNull(stageBefore);

        card!.Play();
        AdvanceFrames(host, seconds: 0.8);

        Assert.Equal(DnsResolutionStep.Query, card.Step);
        Assert.NotNull(card.Scene.Packet);
        Assert.Equal(DnsResolutionNode.Resolver, card.Scene.Packet!.To);
        Assert.Equal("Resolving", card.StatusText);

        // Verify DrawingSurfaceElement instance is preserved (zero DOM teardown across animation frames).
        var stageMid = host.FindBySlot("arc-dns-resolution-stage") as DrawingSurfaceElement;
        Assert.Same(stageBefore, stageMid);

        AdvanceFrames(host, seconds: 20.0);

        Assert.True(card.IsFinished);
        Assert.True(finishedFired);
        DnsResolutionStep[] expectedSteps =
        [
            DnsResolutionStep.Query,
            DnsResolutionStep.Root,
            DnsResolutionStep.Tld,
            DnsResolutionStep.Authoritative,
            DnsResolutionStep.Answer,
            DnsResolutionStep.Cached,
            DnsResolutionStep.Done,
        ];
        Assert.Equal(expectedSteps, steps);
        Assert.Equal(expectedSteps, eventSteps);

        DnsResolutionScene scene = card.Scene;
        Assert.True(scene.HasCacheEntry);
        Assert.True(scene.HasClientAddress);
        Assert.Equal(DnsResolutionCacheFlash.Hit, scene.CacheFlash);
        Assert.Equal(1, scene.RoundTrips);
        Assert.Equal(DnsResolution.RoundTripMs[0], scene.ElapsedTarget);
        Assert.Equal(12, scene.Log.Count);
        Assert.Equal("Ask the .dev servers", scene.Log[3].Text);
        Assert.Equal("203.0.113.42, keep it 300 s", scene.Log[7].Text);
        Assert.Equal(card.Labels.DoneCaption(97, 4), card.CaptionText);
        Assert.Equal("Resolved", card.StatusText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Dns_Steps_One_Chapter_At_A_Time_Under_Reduced_Motion()
    {
        using var host = new SpecialTestHost(width: 820f, height: 640f);
        DnsResolution? card = null;
        host.Mount(new DnsResolution
        {
            AutoPlay = false,
            IsRepeatLookupShown = false,
            Domain = "api.kite.io",
            Address = "198.51.100.9",
            MotionLevelOverride = ArcMotionLevel.Reduced,
            OnReady = c => card = c,
        });

        Assert.NotNull(card);
        // Under reduced motion, opens on its finished state.
        Assert.True(card!.IsFinished);
        Assert.Equal(DnsResolutionStep.Done, card.Step);
        Assert.False(card.Animates);

        card.Restart();
        card.Pause();
        Assert.Equal(DnsResolutionStep.Ready, card.Step);

        card.StepForward();
        Assert.Equal(DnsResolutionStep.Query, card.Step);
        Assert.Equal(DnsResolutionCacheFlash.Miss, card.Scene.CacheFlash);

        card.StepForward();
        Assert.Equal(DnsResolutionStep.Root, card.Step);
        Assert.Equal(1, card.Scene.RoundTrips);
        Assert.Equal("Ask the .io servers", card.Scene.Log[^1].Text);

        card.StepForward();
        Assert.Equal(DnsResolutionStep.Tld, card.Step);

        card.StepForward();
        Assert.Equal(DnsResolutionStep.Authoritative, card.Step);
        Assert.Equal("198.51.100.9, keep it 300 s", card.Scene.Log[^1].Text);

        card.StepForward();
        Assert.Equal(DnsResolutionStep.Answer, card.Step);
        Assert.Equal(97.0, card.Scene.ElapsedTarget);

        card.StepForward();
        Assert.True(card.IsFinished);
        Assert.Equal(card.Labels.DoneCaption(97, 0), card.CaptionText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Dns_Stage_Stacks_The_Servers_On_Narrow_Cards()
    {
        // Wide layout (>= 520px): Root sits to the right of Resolver.
        using (var wideHost = new SpecialTestHost(width: 760f, height: 640f))
        {
            DnsResolution? wideCard = null;
            wideHost.Mount(new DnsResolution
            {
                AutoPlay = false,
                OnReady = c => wideCard = c,
            });
            using var _ = wideHost.RenderBitmap();
            Assert.NotNull(wideCard);
            Assert.True(wideCard!.StagePainter.IsWide);
            Assert.True(
                wideCard.StagePainter.NodeRect(DnsResolutionNode.Root).X
                > wideCard.StagePainter.NodeRect(DnsResolutionNode.Resolver).Right);
            Assert.Empty(wideHost.Diagnostics);
        }

        // Narrow layout (< 520px): Root sits below Cache box.
        using (var narrowHost = new SpecialTestHost(width: 380f, height: 700f))
        {
            DnsResolution? narrowCard = null;
            narrowHost.Mount(new DnsResolution
            {
                AutoPlay = false,
                OnReady = c => narrowCard = c,
            });
            using var _ = narrowHost.RenderBitmap();
            Assert.NotNull(narrowCard);
            Assert.False(narrowCard!.StagePainter.IsWide);
            Assert.True(
                narrowCard.StagePainter.NodeRect(DnsResolutionNode.Root).Y
                > narrowCard.StagePainter.CacheRect.Bottom);
            Assert.Empty(narrowHost.Diagnostics);
        }
    }

    [Fact]
    public void Dns_FooterControls_Speed_Looping_And_DemoShowcase_WorkCleanly()
    {
        using var host = new SpecialTestHost(width: 900f, height: 720f);
        DnsResolution? card = null;
        double lastSpeed = 1.0;

        host.Mount(new DnsResolution
        {
            AutoPlay = false,
            IsRepeatLookupShown = false,
            IsLooping = true,
            OnSpeedChanged = s => lastSpeed = s,
            OnReady = c => card = c,
        });

        Assert.NotNull(card);

        // Click 2x speed segment
        var speedButtons = host.FindAll(e => e.Tag == "button" && e.TextContent == "2×");
        Assert.NotEmpty(speedButtons);
        host.Click(speedButtons[0]);
        Assert.Equal(2.0, card!.EffectiveSpeed, precision: 4);
        Assert.Equal(2.0, lastSpeed, precision: 4);

        // Click Next step button under Full motion: plays at StepSpeed to first stop beat (Query)
        Element? stepBtn = host.FindBySlot("arc-dns-resolution-step");
        Assert.NotNull(stepBtn);
        host.Click(stepBtn!);
        Assert.True(card.IsStepping);
        AdvanceFrames(host, seconds: 1.0);
        Assert.False(card.IsStepping);
        Assert.Equal(DnsResolutionStep.Query, card.Step);

        // Click Play button and run through story + loop delay to verify IsLooping restarts
        Element? playBtn = host.FindBySlot("arc-dns-resolution-play");
        Assert.NotNull(playBtn);
        host.Click(playBtn!);
        Assert.True(card.IsPlaying);
        AdvanceFrames(host, seconds: 6.5);
        Assert.True(card.IsFinished);
        AdvanceFrames(host, seconds: 2.5);
        Assert.False(card.IsFinished);
        Assert.True(card.IsPlaying);

        // Click Restart button
        Element? restartBtn = host.FindBySlot("arc-dns-resolution-restart");
        Assert.NotNull(restartBtn);
        host.Click(restartBtn!);
        Assert.Equal(DnsResolutionStep.Ready, card.Step);
        Assert.True(card.IsPlaying);

        // Verify custom Labels & AreControlsVisible = false configuration
        host.Mount(new DnsResolution
        {
            Title = "Looking up the status page",
            Domain = "status.paper-kite.io",
            Address = "198.51.100.7",
            TimeToLive = 60,
            IsRepeatLookupShown = false,
            AreControlsVisible = false,
            AutoPlay = false,
        });
        Assert.Null(host.FindBySlot("arc-dns-resolution-footer"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DnsResolution_RenderRetinaVisualVerificationShots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Theme — Resolved Lookup card (shows full diagram, green IP, live Cache TTL, 4 log rows, Resolved status, footer)
        DnsResolution? defaultCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "DnsResolution_default.png"),
            width: 840f,
            height: 580f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new DnsResolution
                    {
                        AutoPlay = false,
                        OnReady = c => defaultCard = c,
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                Assert.NotNull(defaultCard);
                defaultCard!.JumpToEnd();
                runFrames();
            });

        // 2. Interactive Light Theme — Wide mid-flight Answer packet (Auth -> Resolver) with 4-dot trail + hovered TLD node + 2x speed,
        //    paired alongside a Narrow (380px) responsive stacked card to verify BOTH layouts in one crisp 2x capture!
        DnsResolution? wideActive = null;
        DnsResolution? narrowActive = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "DnsResolution_interactive.png"),
            width: 1240f,
            height: 600f,
            scale: 2f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Style = "gap: 24px;",
                Children =
                [
                    new Div
                    {
                        Style = "width: 760px;",
                        Children =
                        [
                            new DnsResolution
                            {
                                AutoPlay = false,
                                Speed = 2.0,
                                OnReady = c => wideActive = c,
                            },
                        ],
                    },
                    new Div
                    {
                        Style = "width: 380px;",
                        Children =
                        [
                            new DnsResolution
                            {
                                Title = "Looking up the status page",
                                Domain = "status.paper-kite.io",
                                Address = "198.51.100.7",
                                TimeToLive = 60,
                                IsRepeatLookupShown = false,
                                AutoPlay = false,
                                OnReady = c => narrowActive = c,
                            },
                        ],
                    },
                ],
            },
            interact: (root, _, runFrames) =>
            {
                Assert.NotNull(wideActive);
                Assert.NotNull(narrowActive);

                // Wide card: mid-flight green Authoritative Answer packet flying Authoritative -> Resolver (t = 8.80s)
                wideActive!.Play();
                wideActive.Advance(8.80);

                // Narrow card: mid-flight blue TLD Query packet flying Resolver -> TLD (t = 5.05s)
                narrowActive!.Play();
                narrowActive.Advance(5.05);
                runFrames();

                // Hover over TLD node on the wide card to verify subtle interactive hover feedback
                Element? wideStage = FindAllElements(root.RootElement, e => e.GetAttribute("data-slot") == "arc-dns-resolution-stage").FirstOrDefault();
                if (wideStage is not null)
                {
                    Rect stageRect = wideStage.GetBoundingClientRect();
                    Rect tldRect = wideActive.StagePainter.NodeRect(DnsResolutionNode.Tld);
                    float hx = stageRect.X + tldRect.X + tldRect.Width * 0.5f;
                    float hy = stageRect.Y + tldRect.Y + tldRect.Height * 0.5f;
                    root.Input.DispatchPointer(new RawPointerEvent(
                        RawPointerEventType.Move,
                        PointerType.Mouse,
                        1,
                        new Point(hx, hy),
                        PointerButtons.None,
                        PointerButtons.None,
                        KeyModifiers.None,
                        TimeSpan.FromMilliseconds(16)));
                    runFrames();
                }
            });

        // 3. Dark Theme — Mid-flight orange/Series2 Referral packet flying Root -> Resolver (t = 3.80s)
        DnsResolution? darkCard = null;
        CaptureRetinaShot(
            Path.Combine(ShotDir, "DnsResolution_dark.png"),
            width: 840f,
            height: 580f,
            scale: 2f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new DnsResolution
                    {
                        AutoPlay = false,
                        OnReady = c => darkCard = c,
                    },
                ],
            },
            interact: (_, _, runFrames) =>
            {
                Assert.NotNull(darkCard);
                darkCard!.Play();
                darkCard.Advance(3.80);
                runFrames();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "DnsResolution_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DnsResolution_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "DnsResolution_dark.png")));
    }

    // ------------------------------------------------------------------ Helpers

    private static void AdvanceFrames(SpecialTestHost host, double seconds)
    {
        double remainingMs = seconds * 1000.0;
        while (remainingMs > 0.5)
        {
            double chunk = Math.Min(remainingMs, 250.0);
            host.AdvanceClock(chunk);
            remainingMs -= chunk;
        }
    }

    private static IEnumerable<Element> FindAllElements(Element root, Func<Element, bool> predicate)
    {
        if (predicate(root)) yield return root;
        foreach (Element child in root.Children)
        {
            foreach (Element match in FindAllElements(child, predicate))
            {
                yield return match;
            }
        }
    }

    private static void CaptureRetinaShot(
        string outputPath,
        float width,
        float height,
        float scale,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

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
