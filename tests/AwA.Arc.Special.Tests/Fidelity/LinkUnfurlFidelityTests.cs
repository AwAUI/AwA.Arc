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

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class LinkUnfurlFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void LinkUnfurlAddress_MatchesOfficialParsingAndPlainPreviewRules()
    {
        Assert.True(LinkUnfurlAddress.TryParse("https://www.ridgeway.trails/routes/48213907", out string u1));
        Assert.Equal("https://www.ridgeway.trails/routes/48213907", u1);
        Assert.Equal("ridgeway.trails/routes/48213907", LinkUnfurlAddress.ShortForm(u1));
        Assert.Equal("ridgeway.trails", LinkUnfurlAddress.Host(u1));

        // Bare www. gets https:// prepended
        Assert.True(LinkUnfurlAddress.TryParse("www.example.org/guides/my-trip_plan.html", out string u2));
        Assert.Equal("https://www.example.org/guides/my-trip_plan.html", u2);
        Assert.Equal("My trip plan", LinkUnfurlAddress.PlainTitle(u2));

        // Reject single-label hosts, localhost, 1-letter TLD, whitespace
        Assert.False(LinkUnfurlAddress.TryParse("https://x", out _));
        Assert.False(LinkUnfurlAddress.TryParse("http://localhost:3000/page", out _));
        Assert.False(LinkUnfurlAddress.TryParse("https://example.c/test", out _));
        Assert.False(LinkUnfurlAddress.TryParse("https://example.org/a b", out _));
        Assert.False(LinkUnfurlAddress.TryParse("hello world", out _));

        // SameAddress ignores scheme, www., trailing slash, and case
        Assert.True(LinkUnfurlAddress.SameAddress("https://www.Ridgeway.trails/routes/1/", "http://ridgeway.trails/routes/1"));

        // PlainPreview: text-only (no media), monogram derived from host
        var plain = LinkUnfurl.CreatePlainPreview(LinkUnfurlSamples.PlainAddress);
        Assert.Equal("example.org", plain.Site);
        Assert.Equal("Packing list", plain.Title);
        Assert.Equal("example.org/packing-list", plain.Description);
        Assert.False(plain.HasMedia);
        Assert.Equal("E", plain.Monogram);

        // Conversion detection: pasted address whole vs typed space after URL
        var pasted = LinkUnfurlAddress.FindConversion("Check ", "Check https://example.org/notes", Array.Empty<TokenSpan>());
        Assert.NotNull(pasted);
        Assert.Equal((6, "https://example.org/notes", false), pasted!.Value);

        var typed = LinkUnfurlAddress.FindConversion("See https://example.org/a", "See https://example.org/a ", Array.Empty<TokenSpan>());
        Assert.NotNull(typed);
        Assert.Equal((4, "https://example.org/a", true), typed!.Value);
    }

    [Fact]
    public void LinkUnfurlMorph_AndDragFold_MatchOfficialEquations()
    {
        var link = new Rect(120f, 18f, 180f, 26f);
        var slot = new Rect(16f, 84f, 440f, 320f);

        // At p = 0: matches link pill, favicon locked (cardX + 15 == link.X + 5), lift = 0, body = 0, imageScale = 1.08
        var f0 = LinkUnfurlMorph.Compute(link, slot, 0.0);
        Assert.Equal(link.X, f0.Visible.X, 3);
        Assert.Equal(link.Y, f0.Visible.Y, 3);
        Assert.Equal(link.Width, f0.Visible.Width, 3);
        Assert.Equal(26.0, f0.Visible.Height, 3);
        Assert.Equal(13.0, f0.Radius, 4);
        Assert.Equal(10.0, f0.ClipLeft, 4);
        Assert.Equal(10.0, f0.ClipTop, 4);
        Assert.Equal(link.X + 5.0, slot.X + f0.OffsetX + 15.0, 3);
        Assert.Equal(link.Y + 5.0, slot.Y + f0.OffsetY + 15.0, 3);
        Assert.Equal(0.0, f0.Opacity, 4);
        Assert.Equal(0.0, f0.Lift, 4);
        Assert.Equal(0.0, f0.BodyOpacity, 4);
        Assert.Equal(1.08, f0.ImageScale, 4);

        // Mid-flight p = 0.5: width leads (Wide > Deep), lift peaks at 1.0, body ~ 0.46
        var fMid = LinkUnfurlMorph.Compute(link, slot, 0.5);
        Assert.True(LinkUnfurlMorph.Wide(0.5) > LinkUnfurlMorph.Deep(0.5));
        Assert.Equal(1.0, fMid.Lift, 4);
        Assert.Equal(1.0, fMid.Opacity, 4);
        Assert.Equal((0.5 - 0.27) / 0.5, fMid.BodyOpacity, 4);
        Assert.InRange(fMid.ImageScale, 1.04, 1.05);

        // At p = 1: resting card slot, lift = 0, body = 1, imageScale = 1.0, radius = 18
        var f1 = LinkUnfurlMorph.Compute(link, slot, 1.0);
        Assert.Equal(slot.X, f1.Visible.X, 3);
        Assert.Equal(slot.Y, f1.Visible.Y, 3);
        Assert.Equal(slot.Width, f1.Visible.Width, 3);
        Assert.Equal(slot.Height, f1.Visible.Height, 3);
        Assert.Equal(18.0, f1.Radius, 4);
        Assert.Equal(0.0, f1.OffsetX, 4);
        Assert.Equal(0.0, f1.OffsetY, 4);
        Assert.Equal(0.0, f1.Lift, 4);
        Assert.Equal(1.0, f1.BodyOpacity, 4);
        Assert.Equal(1.0, f1.ImageScale, 4);

        // Speed scaling: k * s^2, c * s
        var fast = LinkUnfurlMorph.Scaled(LinkUnfurlMorph.Open, 2.0);
        Assert.Equal(LinkUnfurlMorph.Open.Stiffness * 4.0, fast.Stiffness, 4);
        Assert.Equal(LinkUnfurlMorph.Open.Damping * 2.0, fast.Damping, 4);

        // Drag-to-fold: 80px up on 344px card folds by ~0.29 (0.8 * 344 = 275.2, 80/275.2 = 0.2907)
        double pDragged = LinkUnfurlDragFold.Progress(1.0, -80.0, 344.0);
        Assert.InRange(1.0 - pDragged, 0.28, 0.30);
        Assert.False(LinkUnfurlDragFold.ShouldFold(0.71, 0.0));
        Assert.True(LinkUnfurlDragFold.ShouldFold(0.59, 0.0));
        Assert.True(LinkUnfurlDragFold.ShouldFold(0.90, -450.0));
        Assert.False(LinkUnfurlDragFold.ShouldFold(0.30, 450.0));
    }

    [Fact]
    public void LinkUnfurl_AutoPlay_Sweep_Morph_DragFold_Keyboard_AndSend_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 760f);
        LinkUnfurl? instance = null;
        int addedCount = 0;
        int resolvedCount = 0;
        int toggledCount = 0;
        int removedCount = 0;
        string? sentText = null;

        host.Mount(new Div
        {
            Class = "flex w-full justify-center p-6",
            Children =
            [
                new LinkUnfurl
                {
                    AutoPlay = true,
                    OnReady = c =>
                    {
                        instance = c;
                        c.LinkAdded += (_, _) => addedCount++;
                        c.LinkResolved += (_, _) => resolvedCount++;
                        c.PreviewToggled += (_, _) => toggledCount++;
                        c.LinkRemoved += (_, _) => removedCount++;
                    },
                    OnSend = (txt, _) => sentText = txt,
                },
            ],
        });

        Assert.NotNull(instance);
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 5); // stage + 3 sample favicons + send button + error

        // 1. Advance 1.15s -> AutoPlay pastes first sample (Ridgeway) and starts shimmer sweep
        AdvanceFrames(host, 74); // 74 * 16ms = 1184ms
        Assert.Equal(1, addedCount);
        Assert.Single(instance!.Links);
        Assert.Equal(LinkUnfurlStatus.Loading, instance.Links[0].Status);
        Assert.True(instance.IsSweeping);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Advance 1.35s -> fetch finishes (1150 + 110 = 1260ms), card unfurls smoothly
        AdvanceFrames(host, 86); // +1376ms
        Assert.Equal(1, resolvedCount);
        Assert.Equal(LinkUnfurlStatus.Ready, instance.Links[0].Status);
        Assert.True(instance.Links[0].IsExpanded);
        Assert.False(instance.IsSweeping);
        Assert.True(instance.Entries[0].Progress > 0.05);

        // Settle the open spring
        AdvanceFrames(host, 80);
        Assert.InRange(instance.Entries[0].Progress, 0.99, 1.0);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Alt+Enter folds the link before the caret
        var stageEl = host.FindBySlot("arc-link-unfurl-input")!;
        stageEl.Focus();
        host.KeyDown(stageEl, PhysicalKey.Enter, "Enter", KeyModifiers.Alt);
        AdvanceFrames(host, 60);
        Assert.False(instance.Links[0].IsExpanded);
        Assert.InRange(instance.Entries[0].Progress, 0.0, 0.01);
        Assert.True(toggledCount >= 2);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 4. Click sample button to re-open, then drag card upward past 40% to fold it
        var sampleBtns = host.FindAllBySlot("arc-link-unfurl-sample");
        host.Click(sampleBtns[0]);
        AdvanceFrames(host, 80);
        Assert.True(instance.Links[0].IsExpanded);

        var stageBox = stageEl.GetBoundingClientRect();
        var header = instance.Entries[0].HeaderRect;
        var dragStart = new Point(stageBox.X + header.X + 40f, stageBox.Y + header.Y + 15f);
        host.PointerDown(dragStart);
        host.AdvanceClock(16);
        host.PointerMove(new Point(dragStart.X, dragStart.Y - 20f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(dragStart.X, dragStart.Y - 160f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(dragStart.X, dragStart.Y - 160f));
        AdvanceFrames(host, 60);
        Assert.False(instance.Links[0].IsExpanded);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 5. Re-open, then click Remove button -> folds, exits chip, deletes link text
        host.Click(sampleBtns[0]);
        AdvanceFrames(host, 80);
        var rmRect = instance.Entries[0].RemoveVisualRect;
        host.ClickAt(new Point(stageBox.X + rmRect.Center.X, stageBox.Y + rmRect.Center.Y));
        AdvanceFrames(host, 90);
        Assert.Equal(1, removedCount);
        Assert.Empty(instance.Links);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 6. Send message via Send button -> clears & shows sent check
        host.Click(host.FindBySlot("arc-link-unfurl-send")!);
        AdvanceFrames(host, 60);
        Assert.NotNull(sentText);
        Assert.Equal(string.Empty, instance.CurrentText);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LinkUnfurl_CustomResolver_FailedRetry_SendError_Narrow_AndReducedMotion()
    {
        // 1. Custom resolver returning null on "missing", then succeeding on retry; SendHandler error
        using (var host = new SpecialTestHost(width: 680f, height: 600f))
        {
            LinkUnfurl? instance = null;
            bool shouldFailResolve = true;
            host.Mount(new LinkUnfurl
            {
                AutoPlay = false,
                Samples = Array.Empty<LinkUnfurlPreview>(),
                Text = "Draft: ",
                Resolver = (url, _) => Task.FromResult<LinkUnfurlPreview?>(shouldFailResolve ? null : LinkUnfurl.CreatePlainPreview(url)),
                SendHandler = _ => Task.FromException(new InvalidOperationException("Server refused message")),
                OnReady = c => instance = c,
            });

            var link = instance!.Paste("https://example.org/missing-doc");
            Assert.NotNull(link);
            AdvanceFrames(host, 4);
            Assert.Equal(LinkUnfurlStatus.Failed, link!.Status);

            shouldFailResolve = false;
            instance.Retry(link.Id);
            AdvanceFrames(host, 10);
            Assert.Equal(LinkUnfurlStatus.Ready, link.Status);
            Assert.True(link.IsExpanded);

            _ = instance.Send();
            AdvanceFrames(host, 4);
            Assert.Equal("Server refused message", instance.SendError);
            Assert.Equal("true", host.FindBySlot("arc-link-unfurl")!.GetAttribute("data-error"));
            Assert.Empty(host.Diagnostics);
        }

        // 2. Narrow width (340px) triggers compact + tight and hides "Try"
        using (var host = new SpecialTestHost(width: 500f, height: 500f))
        {
            LinkUnfurl? narrow = null;
            host.Mount(new LinkUnfurl
            {
                Width = 340.0,
                AutoPlay = false,
                OnReady = c => narrow = c,
            });
            Assert.True(narrow!.IsCompact);
            Assert.True(narrow.IsTight);
            Assert.Equal("true", host.FindBySlot("arc-link-unfurl")!.GetAttribute("data-tight"));
            Assert.Empty(host.Diagnostics);
        }

        // 3. Reduced motion: instant open/fold and static loading (no shimmer sweep)
        using (var host = new SpecialTestHost(width: 680f, height: 600f))
        {
            LinkUnfurl? reduced = null;
            host.Mount(new LinkUnfurl
            {
                MotionLevel = ArcMotionLevel.Reduced,
                AutoPlay = false,
                OnReady = c => reduced = c,
            });
            var link = reduced!.Paste(LinkUnfurlSamples.Trail.Url)!;
            Assert.Equal(LinkUnfurlStatus.Loading, link.Status);
            Assert.False(reduced.IsSweeping);

            AdvanceFrames(host, 86); // wait simulated fetch
            Assert.Equal(LinkUnfurlStatus.Ready, link.Status);
            Assert.True(link.IsExpanded);
            Assert.Equal(1.0, reduced.Entries[0].Progress, 4); // jumped instantaneously

            reduced.CollapsePreview(link.Id);
            Assert.False(link.IsExpanded);
            Assert.Equal(0.0, reduced.Entries[0].Progress, 4); // jumped instantaneously
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void LinkUnfurl_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: 576px official Preview composer with Ridgeway resolved & unfurled
        RenderVisualShot(
            Path.Combine(ShotDir, "LinkUnfurl_default.png"),
            width: 660f,
            height: 540f,
            appearance: ArcAppearance.Light,
            buildRoot: outInstance => new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Children =
                [
                    new LinkUnfurl
                    {
                        Label = LinkUnfurlSamples.Channel,
                        Placeholder = LinkUnfurlSamples.Channel,
                        Text = LinkUnfurlSamples.Message,
                        Samples = LinkUnfurlSamples.Previews,
                        AutoPlay = false,
                        OnReady = outInstance,
                    },
                ],
            },
            interact: (instance, clock, runFrame) =>
            {
                instance.Paste(LinkUnfurlSamples.Trail.Url);
                StepClock(clock, runFrame, 175); // resolve + full spring open
            });

        // 2. Interactive Light state: mid-animation morph + loading shimmer (left) & Narrow 340px Panfold card (right)
        LinkUnfurl? leftComposer = null;
        LinkUnfurl? rightComposer = null;
        RenderVisualShotRaw(
            Path.Combine(ShotDir, "LinkUnfurl_interactive.png"),
            width: 980f,
            height: 560f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Style = "gap:32px;",
                Children =
                [
                    new LinkUnfurl
                    {
                        Width = 520.0,
                        Label = LinkUnfurlSamples.Channel,
                        Placeholder = LinkUnfurlSamples.Channel,
                        Text = "Route & recipe: ",
                        Samples = LinkUnfurlSamples.Previews,
                        AutoPlay = false,
                        OnReady = c => leftComposer = c,
                    },
                    new LinkUnfurl
                    {
                        Width = 340.0,
                        Label = "Message #kitchen-crew",
                        Placeholder = "Message #kitchen-crew",
                        Text = "Tonight we cook ",
                        Samples = LinkUnfurlSamples.Previews,
                        AutoPlay = false,
                        OnReady = c => rightComposer = c,
                    },
                ],
            },
            interact: (clock, runFrame) =>
            {
                // Right narrow composer: Panfold settled open
                rightComposer!.Paste(LinkUnfurlSamples.Recipe.Url);
                StepClock(clock, runFrame, 170);

                // Left composer: Panfold actively loading (shimmer sweep + breathing globe) on line 1,
                // plus Ridgeway mid-unfurl morph (~60% progress with lifted flight shadow)
                leftComposer!.Paste(LinkUnfurlSamples.Trail.Url);
                StepClock(clock, runFrame, 80); // 1280ms -> Ridgeway resolves and begins morphing
                leftComposer.Paste(LinkUnfurlSamples.Recipe.Url); // starts loading with shimmer sweep
                StepClock(clock, runFrame, 18); // +288ms -> Ridgeway mid-flight + Panfold mid-shimmer sweep!
            });

        // 3. Dark theme state: Longwave podcast waveform card (left) + Series2 LinkAccent plain monogram card + send error (right)
        LinkUnfurl? darkLeft = null;
        LinkUnfurl? darkRight = null;
        RenderVisualShotRaw(
            Path.Combine(ShotDir, "LinkUnfurl_dark.png"),
            width: 980f,
            height: 540f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Style = "gap:32px;",
                Children =
                [
                    new LinkUnfurl
                    {
                        Width = 500.0,
                        Label = LinkUnfurlSamples.Channel,
                        Placeholder = LinkUnfurlSamples.Channel,
                        Text = "Listening on the drive up ",
                        Samples = LinkUnfurlSamples.Previews,
                        AutoPlay = false,
                        OnReady = c => darkLeft = c,
                    },
                    new LinkUnfurl
                    {
                        Width = 380.0,
                        AutoPlay = false,
                        LinkAccent = ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }).Series2,
                        Label = "Comment on release notes",
                        Placeholder = "Add a comment",
                        Text = "Packing checklist: ",
                        Samples = Array.Empty<LinkUnfurlPreview>(),
                        SendHandler = _ => Task.FromException(new InvalidOperationException("The server turned this message down. Remove \"fail\" and send again.")),
                        OnReady = c => darkRight = c,
                    },
                ],
            },
            interact: (clock, runFrame) =>
            {
                darkLeft!.Paste(LinkUnfurlSamples.Episode.Url);
                darkRight!.Paste(LinkUnfurlSamples.PlainAddress);
                StepClock(clock, runFrame, 175);
                _ = darkRight.Send();
                StepClock(clock, runFrame, 4);
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "LinkUnfurl_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "LinkUnfurl_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "LinkUnfurl_dark.png")));
    }

    private static void AdvanceFrames(SpecialTestHost host, int count)
    {
        for (int i = 0; i < count; i++)
        {
            host.AdvanceClock(16);
        }
    }

    private static void StepClock(ManualUIClock clock, Action runFrame, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            runFrame();
        }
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
        Func<Action<LinkUnfurl>, Node> buildRoot,
        Action<LinkUnfurl, ManualUIClock, Action> interact)
    {
        LinkUnfurl? captured = null;
        RenderVisualShotRaw(
            outputPath,
            width,
            height,
            appearance,
            buildRoot(c => captured = c),
            (clock, runFrame) =>
            {
                Assert.NotNull(captured);
                interact(captured!, clock, runFrame);
            });
    }

    private static void RenderVisualShotRaw(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<ManualUIClock, Action>? interact = null)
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
            interact?.Invoke(clock, RunFrames);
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
