using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class StickerPeelFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static readonly SvgDocument s_boltSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"40\" height=\"40\" viewBox=\"0 0 24 24\" fill=\"#FFFFFF\">" +
        "<path d=\"M13 2 3 14h8l-1 8 10-12h-8z\"/></svg>");

    private static readonly SvgDocument s_starSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"38\" height=\"38\" viewBox=\"0 0 24 24\" fill=\"#3a2a00\">" +
        "<path d=\"M12 2l3.1 6.3 6.9 1-5 4.9 1.2 6.8L12 17.8 5.8 21l1.2-6.8-5-4.9 6.9-1z\"/></svg>");

    private static readonly SvgDocument s_moonSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"38\" height=\"38\" viewBox=\"0 0 24 24\" fill=\"#f2e9e4\">" +
        "<path d=\"M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8z\"/></svg>");

    [Fact]
    public void StickerPeelGeometry_EnforcesMaxLean35Deg_ExactAnchors_AndAreaPreservingClip()
    {
        // Outward pull gives zero fold
        var inward = new StickerVec2(1.0, 0.0);
        var outwardFold = StickerPeelGeometry.Constrain(inward, new StickerVec2(-20.0, 5.0));
        Assert.Equal(0.0, outwardFold.Length, 6);

        // Extreme sideways pull is clamped to 35 degrees from inward
        var angledPull = StickerPeelGeometry.Rotate(inward, 70.0 * Math.PI / 180.0) * 50.0;
        var constrained = StickerPeelGeometry.Constrain(inward, angledPull);
        double actualAngle = Math.Atan2(
            StickerPeelGeometry.Cross(inward, constrained),
            StickerPeelGeometry.Dot(inward, constrained));
        Assert.InRange(actualAngle, StickerPeelGeometry.MaxLean - 1e-6, StickerPeelGeometry.MaxLean + 1e-6);

        // Circle anchor quantizes to 8 directions when quantize=true
        StickerPeelGeometry.Anchor(StickerPeelShape.Circle, 100, 100, 14, new StickerVec2(92, 62), true, out var qAnchor, out _);
        double qAngle = Math.Atan2(qAnchor.Y - 50, qAnchor.X - 50);
        double snapped = Math.Round(qAngle / (Math.PI / 4.0)) * (Math.PI / 4.0);
        Assert.InRange(Math.Abs(qAngle - snapped), 0.0, 1e-6);

        // Sutherland-Hodgman half-plane clip splits outline area cleanly
        Span<StickerVec2> outline = stackalloc StickerVec2[StickerPeelGeometry.MaxOutlinePoints];
        int n = StickerPeelGeometry.BuildOutline(outline, 0, 0, 100, 80, 14);
        double totalArea = StickerPeelGeometry.Area(outline[..n]);

        Span<StickerVec2> pos = stackalloc StickerVec2[StickerPeelGeometry.MaxOutlinePoints + 4];
        Span<StickerVec2> neg = stackalloc StickerVec2[StickerPeelGeometry.MaxOutlinePoints + 4];
        var origin = new StickerVec2(40, 35);
        var normal = new StickerVec2(0.6, 0.8);
        int np = StickerPeelGeometry.Clip(outline[..n], pos, origin, normal, keepPositive: true);
        int nn = StickerPeelGeometry.Clip(outline[..n], neg, origin, normal, keepPositive: false);
        double splitSum = StickerPeelGeometry.Area(pos[..np]) + StickerPeelGeometry.Area(neg[..nn]);
        Assert.InRange(Math.Abs(splitSum - totalArea), 0.0, 1e-4);

        // Rubber-band resists stretching outside bounds monotonically
        double r1 = StickerPeelMotion.Rubber(150, 0, 100);
        double r2 = StickerPeelMotion.Rubber(300, 0, 100);
        Assert.True(r1 > 100 && r1 < 150);
        Assert.True(r2 > r1 && r2 < 190);
    }

    [Fact]
    public void StickerPeel_HoverCornerLift_AnimatesWithZeroDomRebuilds_AndRelaxesOnLeave()
    {
        using var host = new SpecialTestHost(width: 720f, height: 420f);
        StickerPeel? boardRef = null;
        host.Mount(new Div
        {
            Class = "p-4",
            Children = [new StickerPeel { Height = 340f, OnReady = b => boardRef = b }],
        });

        Assert.NotNull(boardRef);
        var stickersBefore = host.FindAllBySlot("arc-sticker-peel-item");
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(4, stickersBefore.Count);
        Assert.Equal(8, surfacesBefore.Count); // 4 underlays + 4 overlays

        var helloSticker = stickersBefore[1]; // "hello" circle
        var rect = helloSticker.GetBoundingClientRect();
        var topLeftCorner = new Point(rect.Left + rect.Width * 0.22f, rect.Top + rect.Height * 0.22f);

        host.MoveTo(topLeftCorner);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.True(boardRef!.HasFold("hello"), "Expected hovering sticker corner to produce a real peel fold.");
        double foldLen = boardRef.GetFoldLength("hello");
        Assert.InRange(foldLen, 7.0, 11.5);

        // Verify ZERO DOM rebuilds across frames
        var surfacesMid = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesMid.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesMid[i]);
        }

        // Move away -> corner lays flat cleanly
        host.MoveTo(new Point(4f, 4f));
        for (int i = 0; i < 50; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(boardRef.HasFold("hello"), "Expected corner fold to relax flat after pointer leaves.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StickerPeel_PartialPeelSnapsBack_FullPeelOffCarriesDropsAndGlidesOnReset()
    {
        using var host = new SpecialTestHost(width: 720f, height: 420f);
        StickerPeel? boardRef = null;
        StickerPeelPositionsChangedEventArgs? lastChanged = null;
        IReadOnlyDictionary<string, StickerPlacement>? lastLegacyMap = null;

        host.Mount(new Div
        {
            Class = "p-4",
            Children =
            [
                new StickerPeel
                {
                    Height = 340f,
                    OnReady = b => boardRef = b,
                    PositionsChanged = e => lastChanged = e,
                    OnPositionsChanged = m => lastLegacyMap = m,
                },
            ],
        });

        Assert.NotNull(boardRef);
        var stickers = host.FindAllBySlot("arc-sticker-peel-item");
        var boltSticker = stickers[2]; // "bolt" rounded square at (0.50, 0.25)
        var initialPos = boardRef!.CurrentPositions["bolt"];
        var rect = boltSticker.GetBoundingClientRect();

        // 1. Short peel drag -> folds back, clips face, then snaps back on release without changing placement
        var startPt = new Point(rect.Left + 10f, rect.Top + 10f);
        var midPt = new Point(rect.Left + 38f, rect.Top + 38f);
        host.PointerDown(startPt);
        host.AdvanceClock(16);
        host.PointerMove(midPt);
        for (int i = 0; i < 14; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(StickerPeelPhase.Peeling, boardRef.GetPhase("bolt"));
        Assert.True(boardRef.HasFold("bolt"));
        var faceEl = boltSticker.Children[1]; // Face div
        string? clipPath = faceEl.GetStyleOverride("clip-path");
        Assert.NotNull(clipPath);
        Assert.StartsWith("polygon(", clipPath, StringComparison.Ordinal);

        host.PointerUp(midPt);
        for (int i = 0; i < 50; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(StickerPeelPhase.Rest, boardRef.GetPhase("bolt"));
        Assert.False(boardRef.HasFold("bolt"));
        Assert.Null(faceEl.GetStyleOverride("clip-path"));
        Assert.Null(lastChanged);

        // 2. Full peel-off drag -> enters Carried, announces peel-off, drops at new location, fires PositionsChanged
        host.PointerDown(startPt);
        host.AdvanceClock(16);
        var peelOffPt = new Point(rect.Left + 145f, rect.Top + 145f);
        host.PointerMove(peelOffPt);
        for (int i = 0; i < 16; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(StickerPeelPhase.Carried, boardRef.GetPhase("bolt"));
        Assert.Equal("Lightning sticker peeled off", boardRef.LastAnnouncement);
        Assert.Equal("true", boltSticker.GetAttribute("aria-pressed"));

        var dropPt = new Point(peelOffPt.X + 105f, peelOffPt.Y + 95f);
        host.PointerMove(dropPt);
        for (int i = 0; i < 24; i++)
        {
            host.AdvanceClock(16);
        }
        host.PointerUp(dropPt);
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(StickerPeelPhase.Rest, boardRef.GetPhase("bolt"));
        Assert.NotNull(lastChanged);
        Assert.NotNull(lastLegacyMap);
        Assert.Equal("bolt", lastChanged!.Id);
        var movedPos = boardRef.CurrentPositions["bolt"];
        Assert.True(Math.Abs(movedPos.X - initialPos.X) > 0.1 || Math.Abs(movedPos.Y - initialPos.Y) > 0.1,
            $"Expected bolt to move from ({initialPos.X:F2},{initialPos.Y:F2}) but stayed at ({movedPos.X:F2},{movedPos.Y:F2}).");

        // 3. Reset() glides sticker smoothly back to initial position
        boardRef.Reset();
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }
        var resetPos = boardRef.CurrentPositions["bolt"];
        Assert.InRange(Math.Abs(resetPos.X - initialPos.X), 0.0, 1e-4);
        Assert.InRange(Math.Abs(resetPos.Y - initialPos.Y), 0.0, 1e-4);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StickerPeel_KeyboardCarry_Moves10PxAnd40PxWithShift_SupportsEscapeAndDrop()
    {
        using var host = new SpecialTestHost(width: 720f, height: 420f);
        StickerPeel? boardRef = null;
        StickerPeelPositionsChangedEventArgs? settledArgs = null;

        host.Mount(new Div
        {
            Class = "p-4",
            Children =
            [
                new StickerPeel
                {
                    Height = 340f,
                    OnReady = b => boardRef = b,
                    PositionsChanged = e => settledArgs = e,
                },
            ],
        });

        Assert.NotNull(boardRef);
        var shipSticker = host.FindAllBySlot("arc-sticker-peel-item")[0];
        var startPos = boardRef!.CurrentPositions["ship"];

        // Enter picks up sticker
        host.KeyDown(shipSticker, "Enter");
        host.AdvanceClock(48);
        Assert.Equal(StickerPeelPhase.Carried, boardRef.GetPhase("ship"));
        Assert.Equal("Ship it sticker picked up", boardRef.LastAnnouncement);

        // ArrowRight (10 px) + Shift+ArrowDown (40 px) -> then Escape cancels back
        host.KeyDown(shipSticker, "ArrowRight");
        host.KeyDown(shipSticker, "ArrowDown", KeyModifiers.Shift);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        host.KeyDown(shipSticker, "Escape");
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);

        Assert.Equal(StickerPeelPhase.Rest, boardRef.GetPhase("ship"));
        Assert.Equal("Ship it sticker put back", boardRef.LastAnnouncement);
        Assert.Null(settledArgs);

        // Pick up again, nudge +40px right, +40px down, press Enter to stick down
        host.KeyDown(shipSticker, "Enter");
        host.KeyDown(shipSticker, "ArrowRight", KeyModifiers.Shift);
        host.KeyDown(shipSticker, "ArrowDown", KeyModifiers.Shift);
        for (int i = 0; i < 24; i++) host.AdvanceClock(16);
        host.KeyDown(shipSticker, "Enter");
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        Assert.Equal(StickerPeelPhase.Rest, boardRef.GetPhase("ship"));
        Assert.Equal("Ship it sticker stuck down", boardRef.LastAnnouncement);
        Assert.NotNull(settledArgs);
        Assert.Equal("ship", settledArgs!.Id);
        Assert.True(boardRef.CurrentPositions["ship"].X > startPos.X + 0.03);
        Assert.True(boardRef.CurrentPositions["ship"].Y > startPos.Y + 0.05);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StickerPeel_ReducedMotion_DisablesHoverLiftAndPeel_PicksUpDirectly()
    {
        using var host = new SpecialTestHost(width: 720f, height: 420f);
        StickerPeel? boardRef = null;
        host.Mount(new Div
        {
            Class = "p-4",
            Children =
            [
                new StickerPeel
                {
                    Height = 340f,
                    MotionLevel = ArcMotionLevel.Reduced,
                    OnReady = b => boardRef = b,
                },
            ],
        });

        Assert.NotNull(boardRef);
        var shipSticker = host.FindAllBySlot("arc-sticker-peel-item")[0];
        var rect = shipSticker.GetBoundingClientRect();

        // Hover produces no corner lift
        host.MoveTo(new Point(rect.Left + 8f, rect.Top + 8f));
        host.AdvanceClock(160);
        Assert.False(boardRef!.HasFold("ship"));

        // Press picks up directly into Carried phase
        host.PointerDown(rect.Center);
        host.AdvanceClock(16);
        Assert.Equal(StickerPeelPhase.Carried, boardRef.GetPhase("ship"));
        Assert.False(boardRef.HasFold("ship"));
        host.PointerUp(rect.Center);
        host.AdvanceClock(240);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StickerPeel_LegacyConstructorItems_RenderAndPeelCleanly()
    {
        using var host = new SpecialTestHost(width: 640f, height: 340f);
        StickerPeel? boardRef = null;
        host.Mount(new StickerPeel
        {
            Label = "Legacy board",
            OnReady = b => boardRef = b,
            Stickers =
            [
                new StickerPeelItem("arc-spark", "ARC UI", "60fps Springs", StickerPeelShape.Badge, 0.25, 0.35, -5.0),
                new StickerPeelItem("ship-it", "SHIP IT", "v1.0 Ready", StickerPeelShape.Pill, 0.65, 0.45, 4.0),
                new StickerPeelItem("aot", "AOT", "Trimmed", StickerPeelShape.Circle, 0.45, 0.70, -2.0),
            ],
        });

        Assert.NotNull(boardRef);
        Assert.Equal(3, host.FindAllBySlot("arc-sticker-peel-item").Count);
        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StickerPeel_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light: Official Arc Preview (Laptop lid) + Badges shelf
        RenderVisualShot(
            Path.Combine(ShotDir, "StickerPeel_default.png"),
            width: 700f,
            height: 740f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewShowcase(),
                    BuildBadgesShowcase(),
                ],
            });

        // 2. Interactive Light: Mid-peel deep fold ("hello" circle) + keyboard-carried ("note") on Saved notebook
        RenderVisualShot(
            Path.Combine(ShotDir, "StickerPeel_interactive.png"),
            width: 700f,
            height: 740f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewShowcase(),
                    BuildSavedShowcase(),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var boards = FindAllBySlot(root.RootElement, "arc-sticker-peel");
                Assert.Equal(2, boards.Count);

                // Top board: smoothly peel "hello" circle (index 1) from top-left rim inward (~45% diameter) so the
                // folded adhesive flap, glossy vinyl specular sheen, cast shadow, and peeking "hello" label all read clearly.
                var topStickers = FindAllBySlot(boards[0], "arc-sticker-peel-item");
                var helloEl = topStickers[1];
                var helloRect = helloEl.GetBoundingClientRect();
                var helloStart = new Point(helloRect.Left + helloRect.Width * 0.16f, helloRect.Top + helloRect.Height * 0.16f);
                var helloPull = new Point(helloRect.Left + helloRect.Width * 0.50f, helloRect.Top + helloRect.Height * 0.50f);

                DragSmoothly(root, clock, runFrame, helloStart, helloPull, steps: 12);

                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Bottom board: keyboard-lift & nudge "note" sticker (after hello's mouse press so focus ring + lift stay active)
                var bottomStickers = FindAllBySlot(boards[1], "arc-sticker-peel-item");
                var noteEl = bottomStickers[1];
                root.FocusManager.Focus(noteEl, FocusOrigin.Keyboard);
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.Enter, KeyModifiers.None, false, 0, clock.Now, "Enter"));
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowLeft, KeyModifiers.Shift, false, 0, clock.Now, "ArrowLeft"));
                root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowDown, KeyModifiers.None, false, 0, clock.Now, "ArrowDown"));
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                Assert.Equal("peeling", helloEl.GetAttribute("data-phase"));
                Assert.StartsWith("polygon(", helloEl.Children[1].GetStyleOverride("clip-path") ?? "", StringComparison.Ordinal);
                Assert.Equal("carried", noteEl.GetAttribute("data-phase"));
            });

        // 3. Dark theme: Laptop lid with deep peel on "bolt" rounded square + Badges shelf in dark mode
        RenderVisualShot(
            Path.Combine(ShotDir, "StickerPeel_dark.png"),
            width: 700f,
            height: 740f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-5 bg-background p-5",
                Children =
                [
                    BuildPreviewShowcase(),
                    BuildBadgesShowcase(),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var boards = FindAllBySlot(root.RootElement, "arc-sticker-peel");
                var topStickers = FindAllBySlot(boards[0], "arc-sticker-peel-item");

                // Smoothly peel "bolt" rounded sticker from top-right corner inward so the lightning bolt peeks cleanly
                var boltEl = topStickers[2];
                var boltRect = boltEl.GetBoundingClientRect();
                var boltStart = new Point(boltRect.Right - 10f, boltRect.Top + 10f);
                var boltPull = new Point(boltRect.Right - 50f, boltRect.Top + 50f);

                DragSmoothly(root, clock, runFrame, boltStart, boltPull, steps: 14);

                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                Assert.Equal("peeling", boltEl.GetAttribute("data-phase"));
                Assert.StartsWith("polygon(", boltEl.Children[1].GetStyleOverride("clip-path") ?? "", StringComparison.Ordinal);
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "StickerPeel_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "StickerPeel_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "StickerPeel_dark.png")));
    }

    private static Node BuildPreviewShowcase()
    {
        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 640px;",
            Children =
            [
                new StickerPeel
                {
                    Height = 340f,
                    Label = "Laptop lid",
                },
                new Div
                {
                    Class = "flex items-center",
                    Children =
                    [
                        new ArcButton { Variant = ButtonVariant.Secondary, Children = [new UIText("Reset")] },
                    ],
                },
            ],
        };
    }

    private static Node BuildBadgesShowcase()
    {
        IReadOnlyList<StickerPeelItem> badges =
        [
            new StickerPeelItem
            {
                Id = "first",
                Label = "First build badge",
                Shape = StickerPeelShape.Circle,
                X = 0.16,
                Y = 0.55,
                Rotate = -8.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 76px; height: 76px; background: #fb8500;",
                    Children = [new UIText("1st") { Class = "font-bold select-none", Style = "font-size: 22px; color: #ffffff;" }],
                },
            },
            new StickerPeelItem
            {
                Id = "streak",
                Label = "Seven day streak badge",
                Shape = StickerPeelShape.Pill,
                X = 0.42,
                Y = 0.40,
                Rotate = 5.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 124px; height: 36px; background: #8338ec;",
                    Children = [new UIText("7 day streak") { Class = "font-semibold select-none", Style = "font-size: 13px; color: #ffffff;" }],
                },
            },
            new StickerPeelItem
            {
                Id = "star",
                Label = "Star badge",
                Shape = StickerPeelShape.Rounded,
                X = 0.70,
                Y = 0.55,
                Rotate = -4.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 76px; height: 76px; background: #ffbe0b;",
                    Children = [new AwAUI.UI.Svg(s_starSvg) { Class = "pointer-events-none", Style = "width: 38px; height: 38px;" }],
                },
            },
            new StickerPeelItem
            {
                Id = "team",
                Label = "Team player badge",
                Shape = StickerPeelShape.Rounded,
                X = 0.88,
                Y = 0.35,
                Rotate = 9.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 84px; height: 56px; background: #00b4d8;",
                    Children = [new UIText("Team") { Class = "font-bold select-none", Style = "font-size: 14px; color: #ffffff;" }],
                },
            },
        ];

        return new Div
        {
            Class = "w-full",
            Style = "max-width: 640px;",
            Children =
            [
                new StickerPeel
                {
                    Height = 300f,
                    Label = "Badge shelf",
                    Stickers = badges,
                    Content = new Div
                    {
                        Class = "flex h-full w-full items-end",
                        Style = "padding: 0 24px 48px 24px;",
                        Children = [new Div { Class = "w-full bg-border-strong", Style = "height: 2px;" }],
                    },
                },
            ],
        };
    }

    private static Node BuildSavedShowcase()
    {
        IReadOnlyList<StickerPeelItem> items =
        [
            new StickerPeelItem
            {
                Id = "moon",
                Label = "Moon sticker",
                Shape = StickerPeelShape.Circle,
                X = 0.25,
                Y = 0.50,
                Rotate = 0.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 84px; height: 84px; background: #22223b;",
                    Children = [new AwAUI.UI.Svg(s_moonSvg) { Class = "pointer-events-none", Style = "width: 38px; height: 38px;" }],
                },
            },
            new StickerPeelItem
            {
                Id = "note",
                Label = "Note sticker",
                Shape = StickerPeelShape.Rounded,
                X = 0.70,
                Y = 0.45,
                Rotate = 6.0,
                Content = new Div
                {
                    Class = "flex items-center justify-center",
                    Style = "width: 120px; height: 70px; background: #c9ada7;",
                    Children = [new UIText("notes") { Class = "font-semibold select-none", Style = "font-size: 14px; color: #22223b;" }],
                },
            },
        ];

        return new Div
        {
            Class = "flex w-full flex-col gap-3",
            Style = "max-width: 640px;",
            Children =
            [
                new StickerPeel
                {
                    Height = 220f,
                    Label = "Notebook cover",
                    Stickers = items,
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton { Variant = ButtonVariant.Secondary, Children = [new UIText("Restore saved layout")] },
                        new ArcButton { Variant = ButtonVariant.Ghost, Children = [new UIText("Reset")] },
                    ],
                },
                new UIText("Move a sticker to save the layout.") { Class = "text-muted", Style = "font-size: 12px;" },
            ],
        };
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
        root.SubtreeSnapshotProvider = (element, scaleOverride, clear, exclude) =>
        {
            var list = pipeline.TryRecordSubtreeDisplayList(element, exclude, out var bounds);
            if (list is null || list.IsEmpty || bounds.IsEmpty) return null;
            float s = scaleOverride is > 0f ? scaleOverride.Value : scale;
            var pxSize = PixelSize.FromSize(new Size(bounds.Width, bounds.Height), s);
            if (pxSize.IsEmpty) return null;
            using var subTarget = (BitmapRenderTarget)backend.CreateOffscreenTarget(pxSize, s);
            subTarget.Render(list, new RenderOptions(clear ?? Color.Transparent));
            var copy = new Bitmap(pxSize);
            subTarget.Bitmap.CopyTo(copy);
            return copy;
        };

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

    private static void DragSmoothly(UIRoot root, ManualUIClock clock, Action runFrame, Point from, Point to, int steps)
    {
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, from, PointerButtons.None, PointerButtons.None, KeyModifiers.None, clock.Now));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, from, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, clock.Now));
        runFrame();

        for (int i = 1; i <= steps; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            float t = (float)i / steps;
            var pt = new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);
            root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, clock.Now));
            runFrame();
        }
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
