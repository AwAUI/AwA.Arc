using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Blocks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class TurntableViewerTests
{
    [Fact]
    public void TurntableFrames_Generates48LightAndDarkWebpUrls()
    {
        var frames = TurntableViewer.TurntableFrames("frosted", "/media/turntable");
        Assert.Equal(48, frames.Light.Count);
        Assert.Equal(48, frames.Dark.Count);
        Assert.Equal("/media/turntable/light-frosted-00.webp", frames.Light[0]);
        Assert.Equal("/media/turntable/light-frosted-47.webp", frames.Light[47]);
        Assert.Equal("/media/turntable/dark-frosted-00.webp", frames.Dark[0]);
        Assert.Equal("/media/turntable/dark-frosted-47.webp", frames.Dark[47]);

        // Trailing slash normalized and custom count honored
        var custom = TurntableViewer.TurntableFrames("smoked", "/assets/speaker/", count: 12);
        Assert.Equal(12, custom.Light.Count);
        Assert.Equal(12, custom.Dark.Count);
        Assert.Equal("/assets/speaker/light-smoked-00.webp", custom.Light[0]);
        Assert.Equal("/assets/speaker/dark-smoked-11.webp", custom.Dark[11]);
    }

    [Fact]
    public void DefaultRender_DisplaysHaldenOneProductSpecsFinishesAndA11y_WithZeroAW1005()
    {
        using var host = new BlocksAndMobileHost(width: 640f, height: 960f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var viewer = new TurntableViewer { Intro = false };
        host.Mount(viewer);

        string text = host.Root.RootElement.TextContent;
        Assert.Contains("Halden One", text, StringComparison.Ordinal);
        Assert.Contains("$690", text, StringComparison.Ordinal);
        Assert.Contains("Two way speaker sealed in hand blown glass.", text, StringComparison.Ordinal);
        Assert.Contains("Output", text, StringComparison.Ordinal);
        Assert.Contains("120 W", text, StringComparison.Ordinal);
        Assert.Contains("Height", text, StringComparison.Ordinal);
        Assert.Contains("32 cm", text, StringComparison.Ordinal);
        Assert.Contains("Weight", text, StringComparison.Ordinal);
        Assert.Contains("4.2 kg", text, StringComparison.Ordinal);
        Assert.Contains("Drag to rotate", text, StringComparison.Ordinal);
        Assert.Contains("Add to bag", text, StringComparison.Ordinal);

        // Stage slider accessibility contract
        var handle = host.FindBySlot("arc-turntable-handle");
        Assert.NotNull(handle);
        Assert.Equal("slider", handle!.GetAttribute("role"));
        Assert.Equal("Turn Halden One", handle.GetAttribute("aria-label"));
        Assert.Equal("horizontal", handle.GetAttribute("aria-orientation"));
        Assert.Equal("0", handle.GetAttribute("aria-valuemin"));
        Assert.Equal("352.5", handle.GetAttribute("aria-valuemax"));
        Assert.Equal("0", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("0 degrees, front", handle.GetAttribute("aria-valuetext"));

        // Canvas & live readout are hidden from assistive tech while poster carries alt text
        var canvas = host.FindBySlot("arc-turntable-canvas");
        Assert.NotNull(canvas);
        Assert.Equal("true", canvas!.GetAttribute("aria-hidden"));

        var readout = host.FindBySlot("arc-turntable-readout");
        Assert.NotNull(readout);
        Assert.Equal("true", readout!.GetAttribute("aria-hidden"));
        Assert.Equal("false", readout.GetAttribute("data-shown"));

        var hint = host.FindBySlot("arc-turntable-hint");
        Assert.NotNull(hint);
        Assert.Equal("false", hint!.GetAttribute("data-hidden"));

        var poster = host.FindBySlot("arc-turntable-poster");
        Assert.NotNull(poster);
        Assert.Contains("frosted glass", poster!.GetAttribute("aria-label") ?? "", StringComparison.OrdinalIgnoreCase);

        // Finishes radiogroup with roving tabindex
        var radios = host.FindAllBySlot("arc-turntable-finish");
        Assert.Equal(3, radios.Count);
        Assert.Equal("frosted", radios[0].GetAttribute("data-id"));
        Assert.Equal("true", radios[0].GetAttribute("aria-checked"));
        Assert.Equal("0", radios[0].GetAttribute("tabindex"));
        Assert.Equal("clear", radios[1].GetAttribute("data-id"));
        Assert.Equal("false", radios[1].GetAttribute("aria-checked"));
        Assert.Equal("-1", radios[1].GetAttribute("tabindex"));
        Assert.Equal("smoked", radios[2].GetAttribute("data-id"));
        Assert.Equal("false", radios[2].GetAttribute("aria-checked"));
        Assert.Equal("-1", radios[2].GetAttribute("tabindex"));

        // Stage keeps 4:5 portrait aspect ratio
        var stage = host.FindBySlot("arc-turntable-stage");
        Assert.NotNull(stage);
        var stageRect = stage!.GetBoundingClientRect();
        Assert.True(stageRect.Width > 300f && stageRect.Height > 380f, $"Unexpected stage size {stageRect.Width}x{stageRect.Height}");
        float ratio = stageRect.Width / stageRect.Height;
        Assert.InRange(ratio, 0.77f, 0.83f);

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void ResponsiveWidth320px_MaintainsPortraitStageAndZeroAW1005()
    {
        using var host = new BlocksAndMobileHost(width: 320f, height: 820f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        host.Mount(new TurntableViewer { Intro = false });

        var card = host.FindBySlot("arc-turntable-card");
        Assert.NotNull(card);
        var cardRect = card!.GetBoundingClientRect();
        Assert.True(cardRect.Width <= 320.5f && cardRect.Width >= 280f, $"Card width {cardRect.Width} did not fit 320px container");

        var stage = host.FindBySlot("arc-turntable-stage");
        Assert.NotNull(stage);
        var stageRect = stage!.GetBoundingClientRect();
        float ratio = stageRect.Width / stageRect.Height;
        Assert.InRange(ratio, 0.77f, 0.83f);

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void HeadlessPixelChecks_LightAndDark_AllThreeFinishes_AreVisuallyDistinct()
    {
        using var lightFrosted = RenderViewerBitmap(ArcAppearance.Light, "frosted", angleKeys: []);
        using var lightClear = RenderViewerBitmap(ArcAppearance.Light, "clear", angleKeys: []);
        using var lightSmoked = RenderViewerBitmap(ArcAppearance.Light, "smoked", angleKeys: []);

        using var darkFrosted = RenderViewerBitmap(ArcAppearance.Dark, "frosted", angleKeys: []);
        using var darkClear = RenderViewerBitmap(ArcAppearance.Dark, "clear", angleKeys: []);
        using var darkSmoked = RenderViewerBitmap(ArcAppearance.Dark, "smoked", angleKeys: []);

        // Each render produces rich non-background content
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(lightFrosted, Color.White) > 12000);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(lightClear, Color.White) > 12000);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(lightSmoked, Color.White) > 12000);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkFrosted, Color.Black) > 12000);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkClear, Color.Black) > 12000);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkSmoked, Color.Black) > 12000);

        // Distinct optical rendering between all 3 finishes in Light theme
        Assert.True(DiffPixels(lightFrosted, lightClear) > 4000, "Light frosted vs clear should be visually distinct");
        Assert.True(DiffPixels(lightFrosted, lightSmoked) > 8000, "Light frosted vs smoked should be visually distinct");
        Assert.True(DiffPixels(lightClear, lightSmoked) > 6000, "Light clear vs smoked should be visually distinct");

        // Distinct optical rendering between all 3 finishes in Dark theme
        Assert.True(DiffPixels(darkFrosted, darkClear) > 3500, "Dark frosted vs clear should be visually distinct");
        Assert.True(DiffPixels(darkFrosted, darkSmoked) > 5000, "Dark frosted vs smoked should be visually distinct");
        Assert.True(DiffPixels(darkClear, darkSmoked) > 3500, "Dark clear vs smoked should be visually distinct");

        // Distinct between Light and Dark themes
        Assert.True(DiffPixels(lightFrosted, darkFrosted) > 50000, "Light vs Dark theme should differ strongly");
    }

    [Fact]
    public void HeadlessPixelChecks_MultipleAngles_0_90_180_270_ProduceDistinctViews()
    {
        using var bmp0 = RenderViewerBitmap(ArcAppearance.Light, "clear", []);
        using var bmp90 = RenderViewerBitmap(ArcAppearance.Light, "clear", [(PhysicalKey.PageUp, "PageUp")]);
        using var bmp180 = RenderViewerBitmap(ArcAppearance.Light, "clear", [(PhysicalKey.End, "End")]);
        using var bmp270 = RenderViewerBitmap(ArcAppearance.Light, "clear", [(PhysicalKey.PageDown, "PageDown")]);

        // Compare inside the speaker stage region (top 500px) so readout text alone can't satisfy the diff
        var stageRegion = new Rect(60f, 30f, 340f, 410f);
        Assert.True(DiffPixelsInRect(bmp0, bmp90, stageRegion) > 2500, "0° vs 90° speaker render should be distinct");
        Assert.True(DiffPixelsInRect(bmp0, bmp180, stageRegion) > 2500, "0° vs 180° speaker render should be distinct");
        Assert.True(DiffPixelsInRect(bmp0, bmp270, stageRegion) > 2500, "0° vs 270° speaker render should be distinct");
        Assert.True(DiffPixelsInRect(bmp90, bmp180, stageRegion) > 2500, "90° vs 180° speaker render should be distinct");
        Assert.True(DiffPixelsInRect(bmp90, bmp270, stageRegion) > 2500, "90° vs 270° speaker render should be distinct");
        Assert.True(DiffPixelsInRect(bmp180, bmp270, stageRegion) > 2500, "180° vs 270° speaker render should be distinct");
    }

    [Fact]
    public void KeyboardNavigation_UpdatesAngleAriaValueTextAndCrossfadesHintToReadout()
    {
        using var host = new BlocksAndMobileHost(width: 520f, height: 860f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var viewer = new TurntableViewer { Intro = false };
        host.Mount(viewer);

        var handle = host.FindBySlot("arc-turntable-handle")!;
        handle.Focus();
        host.Frame();

        // ArrowRight: +1 view (+7.5°)
        DispatchKey(host, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("7.5", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("7.5 degrees, front", handle.GetAttribute("aria-valuetext"));
        Assert.Equal("true", host.FindBySlot("arc-turntable-hint")!.GetAttribute("data-hidden"));
        Assert.Equal("true", host.FindBySlot("arc-turntable-readout")!.GetAttribute("data-shown"));
        Assert.Equal("7.5° · Front", host.FindBySlot("arc-turntable-readout")!.TextContent);

        // ArrowLeft: back to 0°
        DispatchKey(host, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("0", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("0 degrees, front", handle.GetAttribute("aria-valuetext"));

        // PageUp: +90° (Right side)
        DispatchKey(host, PhysicalKey.PageUp, "PageUp");
        Assert.Equal("90", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("90 degrees, right side", handle.GetAttribute("aria-valuetext"));
        Assert.Equal("90° · Right side", host.FindBySlot("arc-turntable-readout")!.TextContent);

        // End: 180° (Back)
        DispatchKey(host, PhysicalKey.End, "End");
        Assert.Equal("180", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("180 degrees, back", handle.GetAttribute("aria-valuetext"));
        Assert.Equal("180° · Back", host.FindBySlot("arc-turntable-readout")!.TextContent);

        // PageUp from 180° -> 270° (Left side)
        DispatchKey(host, PhysicalKey.PageUp, "PageUp");
        Assert.Equal("270", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("270 degrees, left side", handle.GetAttribute("aria-valuetext"));
        Assert.Equal("270° · Left side", host.FindBySlot("arc-turntable-readout")!.TextContent);

        // Home: 0° (Front)
        DispatchKey(host, PhysicalKey.Home, "Home");
        Assert.Equal("0", handle.GetAttribute("aria-valuenow"));
        Assert.Equal("0 degrees, front", handle.GetAttribute("aria-valuetext"));
        Assert.Equal("0° · Front", host.FindBySlot("arc-turntable-readout")!.TextContent);

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void DragRotation_CoastsWithExponentialFrictionAndSettlesOnIntegerView()
    {
        using var host = new BlocksAndMobileHost(width: 520f, height: 860f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var viewer = new TurntableViewer { Intro = false };
        host.Mount(viewer);

        var handle = host.FindBySlot("arc-turntable-handle")!;
        var rect = handle.GetBoundingClientRect();
        float startX = rect.Left + rect.Width * 0.25f;
        float midY = rect.Top + rect.Height * 0.5f;

        TimeSpan ts = TimeSpan.FromMilliseconds(100);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(startX, midY), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, ts));
        host.Frame();

        // Drag right ~half stage width across several frames to build flick velocity
        float dragSpan = rect.Width * 0.5f;
        for (int step = 1; step <= 6; step++)
        {
            ts += TimeSpan.FromMilliseconds(16);
            float x = startX + dragSpan * (step / 6f);
            host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(x, midY), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, ts));
            host.Frame();
        }

        double viewAtRelease = viewer.CurrentView;
        Assert.InRange(viewAtRelease, 10.5, 13.5); // ~12 frames = 90° for half stage width

        ts += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, new Point(startX + dragSpan, midY), PointerButtons.Left, PointerButtons.None, KeyModifiers.None, ts));
        host.Frame();

        // Release launches exponential coasting
        Assert.True(viewer.IsCoasting, "Expected exponential coasting after brisk drag release");

        // Advance ~420ms -> coasts forward past release view and settles cleanly onto an exact integer view
        for (int f = 0; f < 30; f++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.False(viewer.IsCoasting);
        Assert.False(viewer.IsAnimating);
        Assert.True(viewer.CurrentView > viewAtRelease || viewer.CurrentView < 5.0, "Expected coasting to carry rotation forward");

        double fractionalResidual = Math.Abs(viewer.CurrentView - Math.Round(viewer.CurrentView));
        Assert.True(fractionalResidual < 0.001, $"Expected exact integer settle view, got {viewer.CurrentView}");
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void MaterialSwitch_PreservesExactAngle_FiresCallback_AndCrossfadesGhostLayer()
    {
        using var host = new BlocksAndMobileHost(width: 520f, height: 860f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var changedIds = new List<string>();
        var viewer = new TurntableViewer
        {
            Intro = false,
            OnMaterialChange = id => changedIds.Add(id),
        };
        host.Mount(viewer);

        // Rotate to exact 180° (Back) first
        var handle = host.FindBySlot("arc-turntable-handle")!;
        handle.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.End, "End");
        Assert.Equal(180.0, viewer.CurrentAngleDegrees, 3);

        // Click "Smoked" finish radio button
        var radios = host.FindAllBySlot("arc-turntable-finish");
        host.Click(radios[2]);

        Assert.Equal(["smoked"], changedIds);
        Assert.Equal("smoked", viewer.ActiveMaterialId);
        Assert.Equal(180.0, viewer.CurrentAngleDegrees, 3);
        Assert.Equal("180", handle.GetAttribute("aria-valuenow"));
        Assert.True(viewer.GhostOpacity > 0.5f, "Expected frozen ghost layer crossfade to start on material switch");

        // Verify roving focus & aria-checked updated
        var updatedRadios = host.FindAllBySlot("arc-turntable-finish");
        Assert.Equal("false", updatedRadios[0].GetAttribute("aria-checked"));
        Assert.Equal("-1", updatedRadios[0].GetAttribute("tabindex"));
        Assert.Equal("true", updatedRadios[2].GetAttribute("aria-checked"));
        Assert.Equal("0", updatedRadios[2].GetAttribute("tabindex"));

        // Advance ~300ms -> ghost crossfade finishes cleanly, angle still 180°
        for (int f = 0; f < 25; f++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(0f, viewer.GhostOpacity);
        Assert.Equal(180.0, viewer.CurrentAngleDegrees, 3);

        // Keyboard arrow navigation in finishes radiogroup wraps from Smoked -> Frosted
        updatedRadios[2].Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("frosted", viewer.ActiveMaterialId);
        Assert.Equal(["smoked", "frosted"], changedIds);
        Assert.Equal(180.0, viewer.CurrentAngleDegrees, 3);

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void AddToBag_FiresWithActiveMaterialId_AndTracksAddedFeedbackPerFinish()
    {
        using var host = new BlocksAndMobileHost(width: 520f, height: 860f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var added = new List<string>();
        host.Mount(new TurntableViewer
        {
            Intro = false,
            OnAddToBag = id => added.Add(id),
        });

        var cta = host.FindAll(e => e.GetAttribute("data-turntable-cta") == "true").Single();
        Assert.Equal("false", cta.GetAttribute("data-added"));
        Assert.Contains("Add to bag", cta.TextContent, StringComparison.Ordinal);

        // Add default finish ("frosted")
        host.Click(cta);
        Assert.Equal(["frosted"], added);
        cta = host.FindAll(e => e.GetAttribute("data-turntable-cta") == "true").Single();
        Assert.Equal("true", cta.GetAttribute("data-added"));
        Assert.Contains("Added to bag", cta.TextContent, StringComparison.Ordinal);

        // Switch to "clear" -> CTA resets to "Add to bag" since clear wasn't added yet
        var radios = host.FindAllBySlot("arc-turntable-finish");
        host.Click(radios[1]);
        cta = host.FindAll(e => e.GetAttribute("data-turntable-cta") == "true").Single();
        Assert.Equal("false", cta.GetAttribute("data-added"));
        Assert.Contains("Add to bag", cta.TextContent, StringComparison.Ordinal);

        // Add "clear"
        host.Click(cta);
        Assert.Equal(["frosted", "clear"], added);
        cta = host.FindAll(e => e.GetAttribute("data-turntable-cta") == "true").Single();
        Assert.Equal("true", cta.GetAttribute("data-added"));

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void IntroSpin_And_ReducedMotionBehavior_FollowMotionSpec()
    {
        // 1. Full motion with Intro = true spins over 2.4s and settles back to 0° with zero idle timers
        using (var host = new BlocksAndMobileHost(width: 520f, height: 860f))
        {
            var viewer = new TurntableViewer { Intro = true };
            host.Mount(viewer);
            Assert.True(viewer.IsIntroActive);

            // Halfway through 2.4s (~1.2s = 75 frames), angle is near 180°
            for (int f = 0; f < 75; f++)
            {
                host.Clock.Advance(TimeSpan.FromMilliseconds(16));
                host.Frame();
            }
            Assert.InRange(viewer.CurrentAngleDegrees, 150.0, 210.0);

            // Complete intro spin (~1.5s more)
            for (int f = 0; f < 90; f++)
            {
                host.Clock.Advance(TimeSpan.FromMilliseconds(16));
                host.Frame();
            }
            Assert.False(viewer.IsIntroActive);
            Assert.False(viewer.IsAnimating);
            Assert.Equal(0.0, viewer.CurrentAngleDegrees, 3);
        }

        // 2. Reduced motion: no intro spin, no coasting, no ghost crossfade; keyboard & drag still rotate immediately
        using (var host = new BlocksAndMobileHost(width: 520f, height: 860f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var viewer = new TurntableViewer { Intro = true };
            host.Mount(viewer);

            Assert.False(viewer.IsIntroActive);
            Assert.False(viewer.IsAnimating);

            var handle = host.FindBySlot("arc-turntable-handle")!;
            handle.Focus();
            host.Frame();
            DispatchKey(host, PhysicalKey.PageUp, "PageUp");
            Assert.Equal(90.0, viewer.CurrentAngleDegrees, 3);

            // Finish switch skips ghost crossfade in reduced motion
            var radios = host.FindAllBySlot("arc-turntable-finish");
            host.Click(radios[2]);
            Assert.Equal("smoked", viewer.ActiveMaterialId);
            Assert.Equal(0f, viewer.GhostOpacity);
            Assert.Equal(90.0, viewer.CurrentAngleDegrees, 3);
        }
    }

    [Fact]
    public void CustomBitmapFrames_AreRenderedAndBlendedDirectlyOnStage()
    {
        using var frame0 = CreateSolidBitmap(64, 80, Color.FromRgb(220, 40, 40));
        using var frame1 = CreateSolidBitmap(64, 80, Color.FromRgb(40, 80, 220));
        using var swatchBmp = CreateSolidBitmap(20, 20, Color.FromRgb(30, 180, 90));

        var customMaterials = new[]
        {
            new TurntableMaterial(
                Id: "custom",
                Name: "Custom",
                Alt: "Custom bitmap sequence",
                Frames: new TurntableFrameSet(["f0", "f1"], ["f0", "f1"])
                {
                    LightBitmaps = [frame0, frame1],
                    DarkBitmaps = [frame0, frame1],
                },
                Swatch: new TurntableSwatch("s0", "s0")
                {
                    LightBitmap = swatchBmp,
                    DarkBitmap = swatchBmp,
                }),
        };

        using var host = new BlocksAndMobileHost(width: 480f, height: 820f);
        host.Mount(new TurntableViewer
        {
            Intro = false,
            Materials = customMaterials,
        });

        using var bmpAt0 = host.RenderBitmap(Color.White);
        var centerPx0 = bmpAt0.GetPixel(240, 220);
        Assert.True(centerPx0.R > 0.7f && centerPx0.B < 0.35f, $"Expected red custom frame 0, got {centerPx0}");

        // ArrowRight moves to frame 1 (blue)
        var handle = host.FindBySlot("arc-turntable-handle")!;
        handle.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.ArrowRight, "ArrowRight");

        using var bmpAt1 = host.RenderBitmap(Color.White);
        var centerPx1 = bmpAt1.GetPixel(240, 220);
        Assert.True(centerPx1.B > 0.7f && centerPx1.R < 0.35f, $"Expected blue custom frame 1, got {centerPx1}");
    }

    [Fact]
    public void ControlledMaterialProp_RespectsExternalSelectionAndFiresOnMaterialChange()
    {
        using var host = new BlocksAndMobileHost(width: 520f, height: 860f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        string? requested = null;
        var viewer = new TurntableViewer
        {
            Intro = false,
            Material = "clear",
            OnMaterialChange = id => requested = id,
        };
        host.Mount(viewer);

        Assert.Equal("clear", viewer.ActiveMaterialId);
        var radios = host.FindAllBySlot("arc-turntable-finish");
        Assert.Equal("true", radios[1].GetAttribute("aria-checked"));

        // Clicking Smoked fires callback but controlled Material remains "clear" until parent updates it
        host.Click(radios[2]);
        Assert.Equal("smoked", requested);
        Assert.Equal("clear", viewer.ActiveMaterialId);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    // ---- Helpers ----

    private static Bitmap RenderViewerBitmap(
        ArcAppearance appearance,
        string materialId,
        (PhysicalKey Physical, string Logical)[] angleKeys)
    {
        using var host = new BlocksAndMobileHost(width: 460f, height: 840f);
        ArcThemeManager.Apply(ArcThemeState.Default with
        {
            Appearance = appearance,
            MotionLevel = ArcMotionLevel.Off,
        });

        host.Mount(new TurntableViewer
        {
            DefaultMaterial = materialId,
            Intro = false,
        });

        if (angleKeys.Length > 0)
        {
            var handle = host.FindBySlot("arc-turntable-handle")!;
            handle.Focus();
            host.Frame();
            foreach (var (phys, logical) in angleKeys)
            {
                DispatchKey(host, phys, logical);
            }
        }

        Color clear = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        return host.RenderBitmap(clear);
    }

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            modifiers,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }

    private static Bitmap CreateSolidBitmap(int width, int height, Color color)
    {
        var bmp = new Bitmap(new PixelSize(width, height));
        byte r = (byte)Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        byte a = (byte)Math.Clamp((int)MathF.Round(color.A * 255f), 0, 255);
        for (int y = 0; y < height; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 0; x < width; x++)
            {
                int i = x * 4;
                row[i] = r;
                row[i + 1] = g;
                row[i + 2] = b;
                row[i + 3] = a;
            }
        }
        return bmp;
    }

    private static int DiffPixels(Bitmap a, Bitmap b)
        => DiffPixelsInRect(a, b, new Rect(0, 0, Math.Min(a.Width, b.Width), Math.Min(a.Height, b.Height)));

    private static int DiffPixelsInRect(Bitmap a, Bitmap b, Rect region)
    {
        int x0 = Math.Clamp((int)region.Left, 0, Math.Min(a.Width, b.Width));
        int y0 = Math.Clamp((int)region.Top, 0, Math.Min(a.Height, b.Height));
        int x1 = Math.Clamp((int)region.Right, 0, Math.Min(a.Width, b.Width));
        int y1 = Math.Clamp((int)region.Bottom, 0, Math.Min(a.Height, b.Height));
        int diff = 0;
        for (int y = y0; y < y1; y++)
        {
            var ra = a.GetRow(y);
            var rb = b.GetRow(y);
            for (int x = x0; x < x1; x++)
            {
                int i = x * 4;
                if (Math.Abs(ra[i] - rb[i]) > 6 ||
                    Math.Abs(ra[i + 1] - rb[i + 1]) > 6 ||
                    Math.Abs(ra[i + 2] - rb[i + 2]) > 6)
                {
                    diff++;
                }
            }
        }
        return diff;
    }
}
