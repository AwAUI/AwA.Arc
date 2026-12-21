using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class CartFlyTests
{
    private static Node BuildShopScene(
        int? count = null,
        int defaultCount = 0,
        Action<int>? countChanged = null,
        Action<CartFlyAddOptions>? onAdd = null,
        Func<string?, int, string>? announce = null,
        Func<int, string>? countLabel = null,
        Action<PointerEvent>? cartClick = null,
        Action? buttonOnAdd = null,
        int confirmForMs = 1600,
        int quantity = 1,
        ArcMotionLevel? motionOverride = null,
        string? cartStyle = null,
        CartFlyButtonVariant variant = CartFlyButtonVariant.Primary)
    {
        var sourceBox = new Div
        {
            Class = "h-[120px] w-[180px] rounded-[12px] bg-surface-muted border border-border",
            Children = [new UIText("Photo")],
        };
        sourceBox.Attributes["data-cart-fly-source"] = "true";
        sourceBox.Attributes["data-test-source"] = "linen";

        var card = new Div
        {
            Class = "flex flex-col gap-3 p-3 rounded-panel border border-border bg-surface w-[220px]",
            Children =
            [
                sourceBox,
                new CartFlyButton
                {
                    Name = "Linen throw",
                    Quantity = quantity,
                    ConfirmForMs = confirmForMs,
                    Variant = variant,
                    OnAdd = buttonOnAdd,
                },
            ],
        };
        card.Attributes["data-cart-fly-item"] = "true";

        return new CartFly
        {
            Count = count,
            DefaultCount = defaultCount,
            CountChanged = countChanged,
            OnAdd = onAdd,
            Announce = announce,
            CountLabel = countLabel,
            MotionLevelOverride = motionOverride,
            Class = "flex flex-col gap-12 p-6 w-[600px]",
            Children =
            [
                new Div
                {
                    Class = "flex justify-end",
                    Children =
                    [
                        new CartFlyCart
                        {
                            LabelText = "Bag",
                            OnClick = cartClick,
                            Style = cartStyle,
                        },
                    ],
                },
                card,
            ],
        };
    }

    private static void StepClock(ArcTestHost host, int totalMs, int stepMs = 16)
    {
        int elapsed = 0;
        while (elapsed < totalMs)
        {
            int chunk = Math.Min(stepMs, totalMs - elapsed);
            host.AdvanceClock(chunk);
            elapsed += chunk;
        }
    }

    [Fact]
    public void Press_UpdatesCountChangedAndOnAddImmediately_AndDelaysLandedCountUntilFlightCatch()
    {
        var countHistory = new List<int>();
        var addPayloads = new List<CartFlyAddOptions>();
        int buttonClicks = 0;

        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(BuildShopScene(
            countChanged: countHistory.Add,
            onAdd: addPayloads.Add,
            buttonOnAdd: () => buttonClicks++));

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        var btn = host.FindBySlot("arc-cart-fly-button")!;
        var live = host.FindBySlot("arc-cart-fly-live")!;

        Assert.Equal("0", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, empty", cart.GetAttribute("aria-label"));
        Assert.Null(host.FindBySlot("arc-cart-fly-badge"));
        Assert.Null(host.FindBySlot("arc-cart-fly-overlay"));

        // Click Add to cart
        host.Click(btn);

        // Real count, callbacks, and polite announcement update IMMEDIATELY
        Assert.Equal(new[] { 1 }, countHistory);
        Assert.Equal(1, buttonClicks);
        var payload = Assert.Single(addPayloads);
        Assert.Equal("Linen throw", payload.Name);
        Assert.Equal(1, payload.Quantity);
        Assert.NotNull(payload.Source);
        Assert.Equal("linen", payload.Source!.GetAttribute("data-test-source"));
        Assert.Equal("Linen throw added to cart. 1 item in cart.", live.TextContent);

        // Flying overlay portal is active and landed count has NOT incremented yet
        Assert.NotNull(host.FindBySlot("arc-cart-fly-overlay"));
        Assert.Equal("0", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, empty", cart.GetAttribute("aria-label"));

        // Mid-flight (~200ms): still flying, still not landed
        StepClock(host, 200);
        Assert.NotNull(host.FindBySlot("arc-cart-fly-overlay"));
        Assert.Equal("0", cart.GetAttribute("data-count"));

        // Advance past flight landing (~900ms more)
        StepClock(host, 900);

        Assert.Equal("1", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, 1 item", cart.GetAttribute("aria-label"));
        Assert.NotNull(host.FindBySlot("arc-cart-fly-badge"));
        Assert.Null(host.FindBySlot("arc-cart-fly-overlay"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void RapidConcurrentClicks_LaunchMultipleFlightsAndCatchConsecutively()
    {
        var countHistory = new List<int>();
        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(BuildShopScene(countChanged: countHistory.Add));

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        var btn = host.FindBySlot("arc-cart-fly-button")!;

        host.Click(btn);
        StepClock(host, 96);
        host.Click(btn);
        StepClock(host, 96);
        host.Click(btn);

        // Real count reached 3 immediately
        Assert.Equal(new[] { 1, 2, 3 }, countHistory);
        // None have landed yet (~192ms total elapsed vs >=580ms flight)
        Assert.Equal("0", cart.GetAttribute("data-count"));
        Assert.NotNull(host.FindBySlot("arc-cart-fly-overlay"));

        // Advance step by step and observe progressive landed count up to 3
        var seenLanded = new HashSet<string>();
        for (int i = 0; i < 80; i++)
        {
            host.AdvanceClock(16);
            string? c = cart.GetAttribute("data-count");
            if (c is not null) seenLanded.Add(c);
        }

        Assert.Equal("3", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, 3 items", cart.GetAttribute("aria-label"));
        Assert.Contains("1", seenLanded);
        Assert.Contains("2", seenLanded);
        Assert.Contains("3", seenLanded);
        Assert.Null(host.FindBySlot("arc-cart-fly-overlay"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void BagCatchPhysics_ImpulsesAccumulateIntoCurrentVelocityAndAlternateRock()
    {
        var state = new CartFlyBagCatchState();

        // First catch
        state.AddCatchImpulse();
        double velAfterFirst = state.DipVelocity;
        double rockAfterFirst = state.RockVelocity;
        Assert.True(velAfterFirst > 0);
        Assert.NotEqual(0.0, rockAfterFirst);

        // Advance slightly (32ms) so bag is still moving downward, then second catch lands
        Assert.True(state.Step(0.016));
        Assert.True(state.Step(0.016));
        double velBeforeSecond = state.DipVelocity;
        Assert.True(velBeforeSecond > 0);

        state.AddCatchImpulse();
        Assert.Equal(2, state.CatchCount);
        // Additive impulse strictly adds onto existing downward velocity
        Assert.True(state.DipVelocity > velAfterFirst);
        // Rock impulse alternated sign
        Assert.True(Math.Sign(rockAfterFirst) != Math.Sign(state.RockVelocity - rockAfterFirst));

        // Eventually settles cleanly to rest
        bool stillMoving = true;
        for (int i = 0; i < 240; i++)
        {
            stillMoving = state.Step(0.016);
            if (!stillMoving) break;
        }
        Assert.False(stillMoving);
        Assert.Equal(0.0, state.DipY);
        Assert.Equal(0.0, state.RockDeg);
    }

    [Fact]
    public void OdometerBadge_CrossesNineToTenCleanlyWithZeroAW1005()
    {
        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(BuildShopScene(defaultCount: 9));

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        var btn = host.FindBySlot("arc-cart-fly-button")!;
        Assert.Equal("9", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, 9 items", cart.GetAttribute("aria-label"));

        host.Click(btn);
        StepClock(host, 1100);

        Assert.Equal("10", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, 10 items", cart.GetAttribute("aria-label"));
        Assert.NotNull(host.FindBySlot("arc-cart-fly-badge"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void ButtonConfirm_PreservesExactWidth_RedrawsTickAndResetsTimerOnRepress()
    {
        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(BuildShopScene(confirmForMs: 1600));

        var btn = host.FindBySlot("arc-cart-fly-button")!;
        float restingWidth = btn.GetBoundingClientRect().Width;
        Assert.True(restingWidth > 40f);
        Assert.Equal("idle", btn.GetAttribute("data-state"));
        Assert.Equal("Add to cart, Linen throw", btn.GetAttribute("aria-label"));

        // First press enters confirmation without changing width or accessible name
        host.Click(btn);
        float confirmWidth = btn.GetBoundingClientRect().Width;
        Assert.Equal("added", btn.GetAttribute("data-state"));
        Assert.Equal("1", btn.GetAttribute("data-confirm-gen"));
        Assert.Equal("Add to cart, Linen throw", btn.GetAttribute("aria-label"));
        Assert.InRange(Math.Abs(confirmWidth - restingWidth), 0f, 0.5f);

        // Advance 1000ms (< 1600ms): still confirming
        StepClock(host, 1000);
        Assert.Equal("added", btn.GetAttribute("data-state"));

        // Press again during confirmation: increments generation (redraws check) & resets 1600ms timer
        host.Click(btn);
        Assert.Equal("added", btn.GetAttribute("data-state"));
        Assert.Equal("2", btn.GetAttribute("data-confirm-gen"));

        // 1000ms after second press (2000ms after first): MUST still be confirming!
        StepClock(host, 1000);
        Assert.Equal("added", btn.GetAttribute("data-state"));

        // 700ms more (1700ms after second press): returns to idle
        StepClock(host, 700);
        Assert.Equal("idle", btn.GetAttribute("data-state"));
        Assert.Equal("0", btn.GetAttribute("data-confirm-gen"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void Accessibility_RoleImgWithoutOnClick_AndInteractiveButtonWithOnClick()
    {
        using var hostImg = new ArcTestHost(width: 960, height: 720);
        hostImg.Mount(BuildShopScene(
            defaultCount: 2,
            cartClick: null,
            countLabel: n => n == 0 ? "none" : $"{n} pieces"));

        var cartImg = hostImg.FindBySlot("arc-cart-fly-cart")!;
        Assert.NotEqual("button", cartImg.Tag);
        Assert.Equal("img", cartImg.GetAttribute("role"));
        Assert.Equal("Cart, 2 pieces", cartImg.GetAttribute("aria-label"));

        int clicked = 0;
        using var hostBtn = new ArcTestHost(width: 960, height: 720);
        hostBtn.Mount(BuildShopScene(
            defaultCount: 1,
            cartClick: _ => clicked++,
            announce: (name, n) => $"Saved {name} ({n})"));

        var cartBtn = hostBtn.FindBySlot("arc-cart-fly-cart")!;
        Assert.Equal("button", cartBtn.Tag);
        Assert.Null(cartBtn.GetAttribute("role"));
        Assert.Equal("Cart, 1 item", cartBtn.GetAttribute("aria-label"));

        hostBtn.Click(cartBtn);
        Assert.Equal(1, clicked);

        hostBtn.Click(hostBtn.FindBySlot("arc-cart-fly-button")!);
        Assert.Equal("Saved Linen throw (2)", hostBtn.FindBySlot("arc-cart-fly-live")!.TextContent);
        Assert.DoesNotContain(hostBtn.Diagnostics, d => d.Code == "AW1005");
    }

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void ReducedAndOffMotion_UpdateLandedCountImmediatelyWithoutLaunchingFlight(ArcMotionLevel level)
    {
        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(BuildShopScene(motionOverride: level));

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        var btn = host.FindBySlot("arc-cart-fly-button")!;

        host.Click(btn);

        // Immediately updates without flying or mounting overlay
        Assert.Equal("1", cart.GetAttribute("data-count"));
        Assert.Equal("Cart, 1 item", cart.GetAttribute("aria-label"));
        Assert.NotNull(host.FindBySlot("arc-cart-fly-badge"));
        Assert.Null(host.FindBySlot("arc-cart-fly-overlay"));
        Assert.Equal("added", btn.GetAttribute("data-state"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void OffScreenCart_UpdatesLandedCountImmediatelyWithoutInvisibleFlight()
    {
        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(BuildShopScene(cartStyle: "position: fixed; top: -400px; left: 20px;"));

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        var btn = host.FindBySlot("arc-cart-fly-button")!;

        host.Click(btn);

        // Because cart is off-screen, no flight is launched and landed count updates immediately
        Assert.Equal("1", cart.GetAttribute("data-count"));
        Assert.Null(host.FindBySlot("arc-cart-fly-overlay"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void ControlledCountClearMidFlight_DropsDisplayedCountImmediately()
    {
        var countState = new State<int>(0);
        using var host = new ArcTestHost(width: 960, height: 720);
        host.Mount(() => BuildShopScene(
            count: countState.Value,
            countChanged: next => countState.Value = next));

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        var btn = host.FindBySlot("arc-cart-fly-button")!;

        host.Click(btn);
        Assert.Equal(1, countState.Peek());
        Assert.Equal("0", cart.GetAttribute("data-count"));

        // Clear external cart mid-flight
        countState.Value = 0;
        host.Frame();
        StepClock(host, 1000);

        Assert.Equal("0", cart.GetAttribute("data-count"));
        Assert.Null(host.FindBySlot("arc-cart-fly-badge"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void TrajectoryMath_ProducesParabolicArcEarlySquareCropFastEarlyShrinkAndStraighteningTilt()
    {
        var srcRect = new Rect(100f, 480f, 200f, 100f); // 2:1 landscape card
        var p0 = srcRect.Center;
        var p3 = new Point(760f, 60f);

        double shortDur = CartFlyTrajectory.ComputeDurationMs(new Point(0, 0), new Point(120, 0));
        double longDur = CartFlyTrajectory.ComputeDurationMs(new Point(0, 0), new Point(1200, 800));
        Assert.InRange(shortDur, 580.0, 620.0);
        Assert.InRange(longDur, 840.0, 860.0);
        Assert.True(longDur > shortDur);

        var (p1, p2) = CartFlyTrajectory.ComputeControlPoints(p0, p3);
        Assert.True(p1.Y < p0.Y, "First handle must rise off the card.");
        Assert.True(p2.Y < p3.Y, "Second handle must hang above the cart so chip drops from above.");

        var sStart = CartFlyTrajectory.Sample(srcRect, 12f, p0, p1, p2, p3, 0.0);
        var sMid = CartFlyTrajectory.Sample(srcRect, 12f, p0, p1, p2, p3, 0.45);
        var sLate = CartFlyTrajectory.Sample(srcRect, 12f, p0, p1, p2, p3, 0.90);
        var sEnd = CartFlyTrajectory.Sample(srcRect, 12f, p0, p1, p2, p3, 1.0);

        // Starts over source rect with matching radius and zero tilt
        Assert.InRange(Math.Abs(sStart.CenterX - p0.X), 0f, 0.5f);
        Assert.InRange(Math.Abs(sStart.CenterY - p0.Y), 0f, 0.5f);
        Assert.InRange(Math.Abs(sStart.CornerRadius - 12f), 0f, 0.5f);
        Assert.Equal(0f, sStart.TiltDeg);

        // Crops to square by mid-flight and shrinks faster early than late
        Assert.InRange(Math.Abs(sMid.Width - sMid.Height), 0f, 1.5f);
        float earlyShrink = sStart.Width - sMid.Width;
        float lateShrink = sMid.Width - sEnd.Width;
        Assert.True(earlyShrink > lateShrink, "Chip should shrink faster early in flight than late.");

        // Tilts mid-flight and straightens before dropping into the bag
        Assert.True(Math.Abs(sMid.TiltDeg) > 1.0f);
        Assert.InRange(Math.Abs(sLate.TiltDeg), 0f, 0.1f);

        // Arrives at cart center and fades out cleanly
        Assert.InRange(Math.Abs(sEnd.CenterX - p3.X), 0f, 0.5f);
        Assert.InRange(Math.Abs(sEnd.CenterY - p3.Y), 0f, 0.5f);
        Assert.Equal(0f, sEnd.Opacity);
    }

    [Fact]
    public void GalleryDemo_RendersLightAndDarkAndSupportsFullAddAndClearFlow()
    {
        var spec = CartFlyDemo.BuildSpec();
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotEmpty(spec.ApiProps);

        using var host = new ArcTestHost(width: 1024, height: 860);
        host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));

        var buttons = host.FindAllBySlot("arc-cart-fly-button");
        Assert.Equal(4, buttons.Count);

        var cart = host.FindBySlot("arc-cart-fly-cart")!;
        Assert.Equal("0", cart.GetAttribute("data-count"));

        host.Click(buttons[0]);
        StepClock(host, 1000);
        Assert.Equal("1", cart.GetAttribute("data-count"));

        // Switch to Dark theme and add a second product
        ArcThemeManager.Apply(t => t.Dark(true));
        host.Frame();
        host.Click(buttons[1]);
        StepClock(host, 1000);
        Assert.Equal("2", cart.GetAttribute("data-count"));

        // Render bitmap to verify zero paint exceptions in dark mode
        using var bmp = host.RenderBitmap(Color.FromRgb(20, 20, 20));
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.FromRgb(20, 20, 20)) > 5000);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void SourceResolution_SupportsExplicitSourceRef_SourceKey_AndButtonFallback_AndPaintsAirborneChip()
    {
        var explicitRef = new Ref<Element>();
        var sources = new List<Element?>();

        using var host = new ArcTestHost(width: 960, height: 720);
        var keyedSource = new Div { Class = "size-12 rounded-md bg-accent" };
        keyedSource.Attributes["data-cart-fly-source"] = "hero-thumb";

        var explicitSource = new Div { Ref = explicitRef, Class = "size-12 rounded-md bg-success" };

        host.Mount(new CartFly
        {
            OnAdd = opts => sources.Add(opts.Source),
            Class = "flex flex-col gap-6 p-6 w-[600px]",
            Children =
            [
                new Div { Class = "flex justify-end", Children = [new CartFlyCart { LabelText = "Bag" }] },
                explicitSource,
                keyedSource,
                new CartFlyButton { Name = "Explicit", SourceRef = explicitRef },
                new CartFlyButton { Name = "Keyed", SourceKey = "hero-thumb" },
                new CartFlyButton { Name = "Fallback" },
            ],
        });

        var buttons = host.FindAllBySlot("arc-cart-fly-button");
        Assert.Equal(3, buttons.Count);

        using var beforeBmp = host.RenderBitmap();
        host.Click(buttons[0]);
        StepClock(host, 240);
        using var midFlightBmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountDifferentPixels(beforeBmp, midFlightBmp) > 80, "Flying chip should visibly paint on overlay mid-flight.");

        host.Click(buttons[1]);
        host.Click(buttons[2]);
        StepClock(host, 1100);

        Assert.Equal(3, sources.Count);
        Assert.Same(explicitRef.Current, sources[0]);
        Assert.Equal("hero-thumb", sources[1]?.GetAttribute("data-cart-fly-source"));
        Assert.Same(buttons[2], sources[2]);
        Assert.Equal("3", host.FindBySlot("arc-cart-fly-cart")!.GetAttribute("data-count"));
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
    }
}
