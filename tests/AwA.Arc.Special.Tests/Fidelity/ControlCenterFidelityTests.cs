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
public sealed class ControlCenterFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    [Fact]
    public void ControlCenterMath_MatchesOfficialDialMetersAndCrossfade()
    {
        // Angle clockwise from 12 o'clock
        var center = new Point(100f, 100f);
        Assert.Equal(0.0, ControlCenterMath.AngleOf(new Point(100f, 20f), center), 3);
        Assert.Equal(90.0, ControlCenterMath.AngleOf(new Point(180f, 100f), center), 3);
        Assert.Equal(180.0, ControlCenterMath.AngleOf(new Point(100f, 180f), center), 3);
        Assert.Equal(270.0, ControlCenterMath.AngleOf(new Point(20f, 100f), center), 3);

        // Angle unwrapping across 12 o'clock
        Assert.Equal(20.0, ControlCenterMath.AngleDelta(350.0, 10.0), 3);
        Assert.Equal(-20.0, ControlCenterMath.AngleDelta(10.0, 350.0), 3);

        // Dial rubber-band past 5 and 120: 1:1 inside, resisted outside
        Assert.Equal(50.0, ControlCenterMath.DialKnobMinutes(50.0), 4);
        double overMax = ControlCenterMath.DialKnobMinutes(150.0);
        Assert.True(overMax > 120.0 && overMax < 150.0, $"Expected resisted dial overshoot > 120 and < 150, got {overMax}");
        Assert.Equal(120, ControlCenterMath.DialNumber(overMax));
        Assert.Equal(1.0, ControlCenterMath.DialArc(overMax), 4);

        double underMin = ControlCenterMath.DialKnobMinutes(-25.0);
        Assert.True(underMin < 5.0 && underMin > -25.0, $"Expected resisted dial undershoot < 5, got {underMin}");
        Assert.Equal(5, ControlCenterMath.DialNumber(underMin));

        // Dial 5-minute snap & keys
        Assert.Equal(55, ControlCenterMath.SnapMinutes(52.5));
        Assert.Equal(120, ControlCenterMath.SnapMinutes(150.0));
        Assert.Equal(5, ControlCenterMath.SnapMinutes(0.0));
        Assert.Equal(55, ControlCenterMath.DialKey(50, PhysicalKey.ArrowRight));
        Assert.Equal(35, ControlCenterMath.DialKey(50, PhysicalKey.PageDown));
        Assert.Equal(5, ControlCenterMath.DialKey(50, PhysicalKey.Home));
        Assert.Equal(120, ControlCenterMath.DialKey(50, PhysicalKey.End));

        // Meter geometry: 28 segments, 27 gaps of 3px
        double segW = ControlCenterMath.SegmentWidth(326.0);
        Assert.Equal((326.0 - 27.0 * 3.0) / 28.0, segW, 4);
        Assert.Equal(0.64, ControlCenterMath.MeterFraction(64, 0, 100), 4);
        Assert.Equal(50.0, ControlCenterMath.MeterValueAt(150.0, 300.0, 0, 100), 4);

        // Meter edge rubber-band stretch capped below 6px
        double stretch = ControlCenterMath.MeterStretch(40.0);
        Assert.True(stretch > 0.0 && stretch < ControlCenterMath.MeterStretchLimit);

        // Meter keys
        Assert.Equal(105, ControlCenterMath.MeterKey(100, PhysicalKey.ArrowRight, 85, 130, 5));
        Assert.Equal(120, ControlCenterMath.MeterKey(100, PhysicalKey.PageUp, 85, 130, 5));
        Assert.Equal(85, ControlCenterMath.MeterKey(100, PhysicalKey.Home, 85, 130, 5));
        Assert.Equal(130, ControlCenterMath.MeterKey(100, PhysicalKey.End, 85, 130, 5));

        // CloseCrossfade: tile enters via circOut on [0, 0.5], detail exits linearly on [0.5, 0.95]
        var (t0, d0) = ControlCenterMath.CloseCrossfade(0.0);
        Assert.Equal(0.0, t0, 4);
        Assert.Equal(1.0, d0, 4);
        var (tMid, dMid) = ControlCenterMath.CloseCrossfade(0.5);
        Assert.Equal(1.0, tMid, 4);
        Assert.Equal(1.0, dMid, 4);
        var (tEnd, dEnd) = ControlCenterMath.CloseCrossfade(0.95);
        Assert.Equal(1.0, tEnd, 4);
        Assert.Equal(0.0, dEnd, 4);

        // Names & initials & PeopleSentence
        Assert.Equal("Mara", ControlCenterMath.FirstName("  Mara Lind "));
        Assert.Equal("ML", ControlCenterMath.Initials("Mara Lind"));
        Assert.Equal("M", ControlCenterMath.Initials("Mara"));
        var labels = new ControlCenterLabels();
        Assert.Equal("", labels.PeopleSentence([]));
        Assert.Equal("Always let through: Mara", labels.PeopleSentence(["Mara"]));
        Assert.Equal("Always let through: Mara and Oskar", labels.PeopleSentence(["Mara", "Oskar"]));
        Assert.Equal("Always let through: Mara, Oskar and Ines", labels.PeopleSentence(["Mara", "Oskar", "Ines"]));
        Assert.Equal("Always let through: Mara, Oskar and 2 more", labels.PeopleSentence(["Mara", "Oskar", "Ines", "Nora"]));
    }

    [Fact]
    public void ControlCenter_TilesMetersMorphDialChannelsAndKeyboard_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 600f, height: 520f);
        var clock = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 11, 23, 0, TimeSpan.Zero));
        var reasons = new List<ControlCenterChangeReason>();
        var opened = new List<ControlCenterDetail>();
        var closed = new List<ControlCenterDetail>();
        ControlCenterState? lastState = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-8",
            Children =
            [
                new ControlCenter
                {
                    TimeProvider = clock,
                    OnStateChange = (s, r) =>
                    {
                        lastState = s;
                        reasons.Add(r);
                    },
                    OnDetailOpened = opened.Add,
                    OnDetailClosed = closed.Add,
                },
            ],
        });

        var rootEl = host.FindBySlot("arc-control-center")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count >= 12, $"Expected >=12 DrawingSurfaceElements, got {surfacesBefore.Count}");
        Assert.Equal("64", rootEl.GetAttribute("data-volume"));
        Assert.Equal("100", rootEl.GetAttribute("data-text-size"));
        Assert.Equal("false", rootEl.GetAttribute("data-focus-active"));
        Assert.Equal("true", rootEl.GetAttribute("data-notifications-on"));
        Assert.Equal("false", rootEl.GetAttribute("data-presenting"));

        // 1. Toggle Focus tile on -> starts first mode ("drafting", 50 min, until 12:13 PM)
        var focusTile = host.FindBySlot("arc-control-center-focus")!;
        host.Click(focusTile);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal(ControlCenterChangeReason.FocusStarted, reasons[^1]);
        Assert.NotNull(lastState?.Focus);
        Assert.Equal("drafting", lastState!.Focus!.ModeId);
        Assert.Equal(50, lastState.Focus.Minutes);
        Assert.Equal("true", rootEl.GetAttribute("data-focus-active"));
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Toggle Presenting tile on
        var presentTile = host.FindBySlot("arc-control-center-presenting")!;
        host.Click(presentTile);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Equal(ControlCenterChangeReason.PresentingToggled, reasons[^1]);
        Assert.True(lastState.IsPresenting);
        Assert.Equal("true", rootEl.GetAttribute("data-presenting"));

        // 3. Volume meter: drag past right edge for rubber-band stretch, then release; keyboard step on Text size meter
        var volTrack = host.FindBySlot("arc-control-center-volume")!;
        var vr = volTrack.GetBoundingClientRect();
        var vStart = new Point(vr.Left + vr.Width * 0.5f, vr.Center.Y);
        host.PointerDown(vStart);
        host.AdvanceClock(16);
        host.PointerMove(new Point(vr.Right + 80f, vr.Center.Y));
        host.AdvanceClock(16);
        Assert.Equal(100, lastState.Volume);
        Assert.Equal(ControlCenterChangeReason.VolumeChanged, reasons[^1]);
        host.PointerUp(new Point(vr.Right + 80f, vr.Center.Y));
        for (int i = 0; i < 24; i++) host.AdvanceClock(16);

        var txtTrack = host.FindBySlot("arc-control-center-text-size")!;
        txtTrack.Focus();
        host.KeyDown(txtTrack, PhysicalKey.PageUp, "PageUp");
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Equal(120, lastState.TextSize);
        Assert.Equal(ControlCenterChangeReason.TextSizeChanged, reasons[^1]);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 4. Open Focus detail via chevron -> pick Recharge mode -> dial key +15 -> Update session -> closes
        var focusChevron = host.FindBySlot("arc-control-center-focus-chevron")!;
        host.Click(focusChevron);
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);

        Assert.Single(opened);
        Assert.Equal(ControlCenterDetail.Focus, opened[0]);
        Assert.Equal("focus", rootEl.GetAttribute("data-detail"));

        var modeBtns = host.FindAllBySlot("arc-control-center-mode");
        Assert.Equal(3, modeBtns.Count);
        host.Click(modeBtns[2]); // Recharge (90 min)
        for (int i = 0; i < 24; i++) host.AdvanceClock(16);

        var dial = host.FindBySlot("arc-control-center-dial")!;
        Assert.Equal("90", dial.GetAttribute("aria-valuenow"));
        dial.Focus();
        host.KeyDown(dial, PhysicalKey.PageUp, "PageUp");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal("105", dial.GetAttribute("aria-valuenow"));

        var updateBtn = host.FindBySlot("arc-control-center-update")!;
        host.Click(updateBtn);
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);

        Assert.Equal(ControlCenterChangeReason.FocusUpdated, reasons[^1]);
        Assert.Equal("recharge", lastState.Focus?.ModeId);
        Assert.Equal(105, lastState.Focus?.Minutes);
        Assert.Equal("none", rootEl.GetAttribute("data-detail"));
        Assert.Single(closed);
        Assert.Equal(ControlCenterDetail.Focus, closed[0]);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // 5. Open Focus detail again, change dial, press Escape -> discards draft!
        host.Click(focusChevron);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        dial.Focus();
        host.KeyDown(dial, PhysicalKey.Home, "Home");
        Assert.Equal("5", dial.GetAttribute("aria-valuenow"));
        host.KeyDown(dial, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(105, lastState.Focus?.Minutes);
        Assert.Equal("none", rootEl.GetAttribute("data-detail"));

        // 6. Open Notifications detail -> toggle master switch off -> channel list dims -> toggle channel -> close via scrim
        var notifChevron = host.FindBySlot("arc-control-center-notifications-chevron")!;
        host.Click(notifChevron);
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);
        Assert.Equal("notifications", rootEl.GetAttribute("data-detail"));

        var masterSwitch = host.FindBySlot("arc-control-center-all-switch")!;
        host.Click(masterSwitch);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.False(lastState.AreNotificationsOn);
        var channelList = host.FindBySlot("arc-control-center-channel-list")!;
        Assert.Equal("true", channelList.GetAttribute("data-dimmed"));

        // Toggle Shared folders channel on while master is off -> still works and persists!
        var uploadsSwitch = host.FindBySlot("arc-control-center-channel-uploads")!;
        host.Click(uploadsSwitch);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Equal(ControlCenterChangeReason.ChannelToggled, reasons[^1]);
        Assert.True(lastState.Channels?["uploads"]);

        // Turn master back on -> all 3 channels are on!
        host.Click(masterSwitch);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(lastState.AreNotificationsOn);
        Assert.Equal("false", channelList.GetAttribute("data-dimmed"));

        var scrim = host.FindBySlot("arc-control-center-scrim")!;
        var sr = scrim.GetBoundingClientRect();
        // Click the exposed 9px rim of the scrim outside the inset detail frame (away from the 30px corner radius).
        host.PointerDown(new Point(sr.Left + 4f, sr.Center.Y));
        for (int i = 0; i < 36; i++) host.AdvanceClock(16);
        Assert.Equal("none", rootEl.GetAttribute("data-detail"));

        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ControlCenter_NarrowFlushCustomAndReducedMotion_BehaveAsSpecified()
    {
        using var host = new SpecialTestHost(width: 480f, height: 500f);
        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-4",
            Children =
            [
                new ControlCenter
                {
                    PanelWidth = 300,
                    IsFlush = true,
                    MotionLevel = ArcMotionLevel.Reduced,
                    People = Array.Empty<ControlCenterPerson>(),
                },
            ],
        });

        var rootEl = host.FindBySlot("arc-control-center")!;
        Assert.Equal("true", rootEl.GetAttribute("data-compact"));
        Assert.Equal("true", rootEl.GetAttribute("data-flush"));

        var peopleRow = host.FindBySlot("arc-control-center-people")!;
        Assert.Contains("none", peopleRow.GetAttribute("style") ?? "", StringComparison.OrdinalIgnoreCase);

        // Under Reduced motion, opening detail jumps morph immediately without travel
        var chevron = host.FindBySlot("arc-control-center-focus-chevron")!;
        host.Click(chevron);
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal("focus", rootEl.GetAttribute("data-detail"));

        // Close under Reduced motion fades cleanly
        var closeBtn = host.FindBySlot("arc-control-center-close")!;
        host.Click(closeBtn);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal("none", rootEl.GetAttribute("data-detail"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ControlCenter_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);
        var fixedClock = new FixedTimeProvider(new DateTimeOffset(2026, 6, 15, 11, 23, 0, TimeSpan.Zero));

        // 1. Default Light state: Default Studio controls (left) + Busy active Recharge Focus & Presenting state (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "ControlCenter_default.png"),
            width: 820f,
            height: 490f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 36px;",
                Children =
                [
                    new ControlCenter
                    {
                        TimeProvider = fixedClock,
                        Volume = ControlCenterSamples.Volume,
                    },
                    new ControlCenter
                    {
                        TimeProvider = fixedClock,
                        Volume = 42,
                        TextSize = 115,
                        IsPresenting = true,
                        InitialFocusModeId = "recharge",
                    },
                ],
            });

        // 2. Interactive Light state: Focus detail open with 120-min circular dial & mode pill (left)
        //    + Notifications detail open with switches & OKLCH people avatars (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "ControlCenter_interactive.png"),
            width: 820f,
            height: 490f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 36px;",
                Children =
                [
                    new ControlCenter
                    {
                        TimeProvider = fixedClock,
                        ActiveDetail = ControlCenterDetail.Focus,
                        InitialFocusModeId = "drafting",
                        InitialFocusMinutes = 50,
                    },
                    new ControlCenter
                    {
                        TimeProvider = fixedClock,
                        ActiveDetail = ControlCenterDetail.Notifications,
                    },
                ],
            });

        // 3. Dark theme state: Dark main panel with active Focus & Presenting (left)
        //    + Dark Focus detail open with glowing circular dial (right)
        RenderVisualShot(
            Path.Combine(ShotDir, "ControlCenter_dark.png"),
            width: 820f,
            height: 490f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Style = "gap: 36px;",
                Children =
                [
                    new ControlCenter
                    {
                        TimeProvider = fixedClock,
                        Volume = 68,
                        TextSize = 105,
                        IsPresenting = true,
                        InitialFocusModeId = "drafting",
                    },
                    new ControlCenter
                    {
                        TimeProvider = fixedClock,
                        ActiveDetail = ControlCenterDetail.Focus,
                        InitialFocusModeId = "recharge",
                        InitialFocusMinutes = 90,
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ControlCenter_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ControlCenter_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ControlCenter_dark.png")));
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
