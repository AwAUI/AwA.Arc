using System;
using System.Collections.Generic;
using System.Globalization;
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

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class WalletStackFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void WalletStackLayout_MatchesOfficialGeometryAndPoses()
    {
        var g = new WalletStackGeometry(296.0);
        Assert.Equal(296.0, g.CardWidth, 3);
        Assert.Equal(296.0 / 1.5858, g.CardHeight, 4);
        Assert.Equal(407.0, g.RoundedStage, 3);

        // Card drag distances: ~265.03px at rest, ~220.23px fanned
        double restDist = WalletStackLayout.CardDistance(g, 4, fan: 0.0);
        double fannedDist = WalletStackLayout.CardDistance(g, 4, fan: 1.0);
        Assert.InRange(restDist, 264.5, 265.6);
        Assert.InRange(fannedDist, 219.7, 220.8);

        // Open pull distance: ~217.2px at 296px width
        double openDist = WalletStackLayout.OpenDistance(g, 4);
        Assert.InRange(openDist, 216.5, 218.0);

        // Closed resting pose: card 0 in front (scale 1, shadow 0.45), card 1 behind (scale 0.95, shadow 0.15)
        var p0 = WalletStackLayout.Pose(0, 4, g, position: 0, fan: 0, lift: 0, open: 0, raise: 0, tuckRank: 0);
        var p1 = WalletStackLayout.Pose(1, 4, g, position: 0, fan: 0, lift: 0, open: 0, raise: 0, tuckRank: 1);
        Assert.Equal(1.0, p0.Scale, 4);
        Assert.Equal(0.45, p0.Shadow, 4);
        Assert.Equal(0.95, p1.Scale, 4);
        Assert.Equal(0.15, p1.Shadow, 4);
        Assert.True(p1.Y < p0.Y, $"Expected card 1 ({p1.Y}) to peek above front card ({p0.Y}).");

        // Fanning widens vertical step from 6% to 22% of card height
        var p0Fan = WalletStackLayout.Pose(0, 4, g, position: 0, fan: 1, lift: 0, open: 0, raise: 0, tuckRank: 0);
        var p1Fan = WalletStackLayout.Pose(1, 4, g, position: 0, fan: 1, lift: 0, open: 0, raise: 0, tuckRank: 1);
        Assert.Equal(0.22 * g.CardHeight, p0Fan.Y - p1Fan.Y, 3);

        // Hover lift rises cards behind the front by 8px, while front card only deepens shadow
        var p0Lift = WalletStackLayout.Pose(0, 4, g, position: 0, fan: 0, lift: 1, open: 0, raise: 0, tuckRank: 0);
        var p1Lift = WalletStackLayout.Pose(1, 4, g, position: 0, fan: 0, lift: 1, open: 0, raise: 0, tuckRank: 1);
        Assert.Equal(p0.Y, p0Lift.Y, 4);
        Assert.Equal(p0.Shadow + 0.35, p0Lift.Shadow, 4);
        Assert.Equal(p1.Y - WalletStackLayout.HoverRise, p1Lift.Y, 4);

        // Open card lifts to Y=0, Scale=0.88, Shadow=1; others tuck into bottom row
        var p0Open = WalletStackLayout.Pose(0, 4, g, position: 0, fan: 0, lift: 0, open: 1, raise: 1, tuckRank: 0);
        var p1Tuck = WalletStackLayout.Pose(1, 4, g, position: 0, fan: 0, lift: 0, open: 1, raise: 0, tuckRank: 0);
        Assert.Equal(0.0, p0Open.Y, 4);
        Assert.Equal(WalletStackLayout.RaisedScale, p0Open.Scale, 4);
        Assert.Equal(1.0, p0Open.Shadow, 4);
        Assert.Equal(g.RoundedStage - 30.0, p1Tuck.Y, 4);
        Assert.Equal(0.94, p1Tuck.Scale, 4);
        Assert.Equal(0.0, p1Tuck.Shadow, 4);

        // Detail panel rises 16px and fades over last 60% of open
        var (dOff0, dOp0) = WalletStackLayout.Detail(0.4);
        var (dOff1, dOp1) = WalletStackLayout.Detail(1.0);
        Assert.Equal(0.0, dOp0, 4);
        Assert.Equal(16.0 * 0.6, dOff0, 4);
        Assert.Equal(1.0, dOp1, 4);
        Assert.Equal(0.0, dOff1, 4);
    }

    [Fact]
    public void WalletStackGesture_RubberBandsEnds_ProjectsMomentum_AndClosesPastHalf()
    {
        var g = new WalletStackGeometry(296.0);
        double dist = WalletStackLayout.CardDistance(g, 4, fan: 0.0);

        // Inside range: 1:1 tracking
        Assert.Equal(0.5, WalletStackGesture.DragPosition(0.0, dist * 0.5, dist, 4), 4);

        // Past start (negative) and past end (count - 1): rubber-banded resistance
        double overStart = WalletStackGesture.DragPosition(0.0, -dist, dist, 4);
        Assert.True(overStart < 0.0 && overStart > -0.5, $"Expected rubber-banded negative drag, got {overStart}");
        double overEnd = WalletStackGesture.DragPosition(3.0, dist, dist, 4);
        Assert.True(overEnd > 3.0 && overEnd < 3.5, $"Expected rubber-banded positive drag, got {overEnd}");

        // Release momentum projects 0.2s ahead, clamped to ±1 from startIndex
        Assert.Equal(1, WalletStackGesture.ReleaseTarget(0.25, velocity: 2000.0, dist, startIndex: 0, count: 4));
        Assert.Equal(0, WalletStackGesture.ReleaseTarget(0.25, velocity: 0.0, dist, startIndex: 0, count: 4));

        // Open card upward pull rubber-bands past 1; downward pull closes below 0.5 projected
        double openDist = WalletStackLayout.OpenDistance(g, 4);
        double pulledUp = WalletStackGesture.OpenAmount(1.0, -140.0, openDist, g.CardWidth);
        Assert.InRange(pulledUp, 1.12, 1.22);
        Assert.True(WalletStackGesture.ReleaseCloses(0.45, velocity: 0.0, openDist));
        Assert.False(WalletStackGesture.ReleaseCloses(0.65, velocity: 0.0, openDist));
        Assert.True(WalletStackGesture.ReleaseCloses(0.65, velocity: 600.0, openDist));
    }

    [Fact]
    public void WalletStackFormat_FormatsUsdAndGermanEuroWithTypographicMinus()
    {
        var usd = new WalletStackFormat("USD", CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal("$2,914.35", usd.Money(2914.35m));
        Assert.Equal("+$640.00", usd.Signed(640.00m));
        Assert.Equal("−$96.40", usd.Signed(-96.40m));

        var eur = new WalletStackFormat("EUR", CultureInfo.GetCultureInfo("de-DE"));
        Assert.Contains("1.284,50", eur.Money(1284.50m), StringComparison.Ordinal);
        Assert.Contains("€", eur.Money(1284.50m), StringComparison.Ordinal);
        Assert.StartsWith("+", eur.Signed(31.25m), StringComparison.Ordinal);
        Assert.StartsWith(WalletStackFormat.Minus, eur.Signed(-18.90m), StringComparison.Ordinal);

        var jpy = new WalletStackFormat("JPY", CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal("¥1,200", jpy.Money(1200m));
    }

    [Fact]
    public void WalletStack_HoverFan_Tilt_OpenClose_DragCycle_AndKeyboard_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 640f);
        WalletStackCard? selected = null;
        int lastPos = 0;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-8",
            Children =
            [
                new WalletStack
                {
                    OnSelectedCardChanged = c => selected = c,
                    OnPositionChanged = (_, next, _) => lastPos = next,
                },
            ],
        });

        var rootBefore = host.FindBySlot("arc-wallet-stack")!;
        var cardsBefore = host.FindAllBySlot("arc-wallet-stack-card");
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(4, cardsBefore.Count);
        Assert.True(surfacesBefore.Count >= 10);
        Assert.Equal("false", rootBefore.GetAttribute("data-open"));
        Assert.Equal("0", rootBefore.GetAttribute("data-position"));

        // 1. Mouse hover fans the stack & tilts the hovered front card (DOM index 3 is card 0 on top)
        var frontCard = FindCardByIndex(cardsBefore, 0);
        var frontRect = frontCard.GetBoundingClientRect();
        host.MoveTo(new Point(frontRect.Left + frontRect.Width * 0.85f, frontRect.Top + frontRect.Height * 0.20f));
        for (int i = 0; i < 24; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal("true", rootBefore.GetAttribute("data-fanned"));
        string? tiltTransform = frontCard.GetStyleOverride("transform");
        Assert.NotNull(tiltTransform);
        Assert.Contains("perspective(900px)", tiltTransform, StringComparison.Ordinal);
        Assert.Contains("rotateY(", tiltTransform, StringComparison.Ordinal);

        // Zero DOM rebuilds check after hover & tilt
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Click front card to open it
        host.Click(frontCard);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.NotNull(selected);
        Assert.Equal("larkspur", selected!.Id);
        Assert.Equal("true", rootBefore.GetAttribute("data-open"));
        Assert.Equal("true", frontCard.GetAttribute("data-expanded"));
        var detail = host.FindBySlot("arc-wallet-stack-detail")!;
        Assert.Equal("larkspur", detail.GetAttribute("data-card-id"));
        Assert.Equal("$2,914.35", detail.GetAttribute("data-balance"));
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 3. Click "All cards" pill to close
        var backBtn = host.FindBySlot("arc-wallet-stack-back")!;
        host.Click(backBtn);
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Null(selected);
        Assert.Equal("false", rootBefore.GetAttribute("data-open"));
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 4. Vertical drag down cycles stack from 0 -> 1
        var dragRect = frontCard.GetBoundingClientRect();
        var startPt = new Point(dragRect.Center.X, dragRect.Center.Y);
        host.PointerDown(startPt);
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X, startPt.Y + 40f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(startPt.X, startPt.Y + 155f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(startPt.X, startPt.Y + 155f));
        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(1, lastPos);
        Assert.Equal("1", rootBefore.GetAttribute("data-position"));
        Assert.Equal("2 of 4", host.FindBySlot("arc-wallet-stack-count")!.GetAttribute("data-text"));

        // 5. Keyboard navigation: ArrowDown -> 2, Enter opens, Escape closes, Home -> 0
        var card1 = FindCardByIndex(cardsBefore, 1);
        card1.Focus();
        host.KeyDown(card1, PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(2, lastPos);

        var card2 = FindCardByIndex(cardsBefore, 2);
        host.KeyDown(card2, PhysicalKey.Enter, "Enter");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal("bayline", selected?.Id);

        host.KeyDown(card2, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Null(selected);

        host.KeyDown(card2, PhysicalKey.Home, "Home");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(0, lastPos);

        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WalletStack_ReducedMotion_SnapsImmediatelyAndDisablesTilt()
    {
        using var host = new SpecialTestHost(width: 500f, height: 560f);
        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-8",
            Children = [new WalletStack { MotionLevel = ArcMotionLevel.Reduced }],
        });

        var cards = host.FindAllBySlot("arc-wallet-stack-card");
        var frontCard = FindCardByIndex(cards, 0);
        var rect = frontCard.GetBoundingClientRect();

        host.MoveTo(new Point(rect.Left + rect.Width * 0.85f, rect.Top + rect.Height * 0.15f));
        host.AdvanceClock(32);

        // Reduced motion disables 3D perspective tilt
        Assert.Null(frontCard.GetStyleOverride("transform"));

        // Open snaps card immediately
        host.Click(frontCard);
        Assert.Equal("true", host.FindBySlot("arc-wallet-stack")!.GetAttribute("data-open"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void WalletStack_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        var deCulture = CultureInfo.GetCultureInfo("de-DE");
        var deLabels = new WalletStackLabels
        {
            CountAfter = static total => $" von {total}",
            AllCards = "Alle Karten",
            ValidThru = "Gültig bis",
        };

        // 1. Default Light state: Standard 296px deck (left) + 240px Narrow deck at Position=2 showing frosted Glass over Brick Red (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "WalletStack_default.png"),
            width: 780f,
            height: 520f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 72px;",
                Children =
                [
                    new WalletStack { Label = WalletStackSamples.Label, Cards = WalletStackSamples.Cards() },
                    new WalletStack { Width = 240, Position = 2, Label = WalletStackSamples.Label, Cards = WalletStackSamples.Cards() },
                ],
            });

        // 2. Interactive Light state: Fanned & hovered tilted deck (left) + Opened card with balance & transactions & tucked cards (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "WalletStack_interactive.png"),
            width: 820f,
            height: 520f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 80px;",
                Children =
                [
                    new WalletStack { Label = "Hover fan & tilt", Cards = WalletStackSamples.Cards() },
                    new WalletStack { Label = WalletStackSamples.Label, Cards = WalletStackSamples.Cards(), SelectedCardId = "larkspur" },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var stacks = FindAllBySlot(root.RootElement, "arc-wallet-stack");
                var leftCards = FindAllBySlot(stacks[0], "arc-wallet-stack-card");
                // Hover the Obsidian Black card (index 1) to trigger full fan + hover lift + guilloche specular tilt!
                var card1 = FindCardByIndex(leftCards, 1);
                var r = card1.GetBoundingClientRect();
                var pt = new Point(r.Left + r.Width * 0.78f, r.Top + r.Height * 0.16f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                // Move pointer onto the newly fanned card 1 position to keep hover lift + tilt active
                var r2 = card1.GetBoundingClientRect();
                var pt2 = new Point(r2.Left + r2.Width * 0.78f, r2.Top + 20f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt2, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(800)));
                runFrame();
                for (int i = 0; i < 35; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Dark stacked deck (left) + Dark localized German EUR open card (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "WalletStack_dark.png"),
            width: 820f,
            height: 520f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 80px;",
                Children =
                [
                    new WalletStack { Label = WalletStackSamples.Label, Cards = WalletStackSamples.Cards(), Position = 1 },
                    new WalletStack
                    {
                        Label = "Reisekarten",
                        Cards = WalletStackSamples.TravelCards(),
                        Currency = "EUR",
                        Culture = deCulture,
                        Labels = deLabels,
                        SelectedCardId = "wanderlust",
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "WalletStack_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "WalletStack_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "WalletStack_dark.png")));
    }

    private static Element FindCardByIndex(IReadOnlyList<Element> cards, int index)
    {
        string target = index.ToString(CultureInfo.InvariantCulture);
        for (int i = 0; i < cards.Count; i++)
        {
            if (string.Equals(cards[i].GetAttribute("data-card-index"), target, StringComparison.Ordinal))
            {
                return cards[i];
            }
        }
        throw new InvalidOperationException($"Card with data-card-index={index} not found.");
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
