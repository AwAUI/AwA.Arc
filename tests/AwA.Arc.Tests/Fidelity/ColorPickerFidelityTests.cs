using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed partial class ColorPickerFidelityTests
{
    static ColorPickerFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Panel_Geometry_And_Retained_DrawingSurfaces_Match_Official_Arc_Tokens()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        var picker = new ColorPicker
        {
            Label = "Accent",
            DefaultColor = Color.Parse("#2F6BFF"),
            ShowAlpha = true,
            ShowContrast = true,
            ShowOklchInfo = true,
            AllowSaveSwatches = true,
        };

        host.Mount(new Div { Class = "p-6 flex justify-center", Children = [picker] });

        var root = host.FindBySlot("arc-color-picker");
        var header = host.FindBySlot("arc-color-header");
        var pad = host.FindBySlot("arc-color-pad");
        var hue = host.FindBySlot("arc-color-hue");
        var alpha = host.FindBySlot("arc-color-alpha");
        var contrast = host.FindBySlot("arc-color-contrast");
        var swatches = host.FindAllBySlot("arc-color-swatch");

        Assert.NotNull(root);
        Assert.NotNull(header);
        Assert.NotNull(pad);
        Assert.NotNull(hue);
        Assert.NotNull(alpha);
        Assert.NotNull(contrast);

        Assert.IsType<DrawingSurfaceElement>(header);
        Assert.IsType<DrawingSurfaceElement>(pad);
        Assert.IsType<DrawingSurfaceElement>(hue);
        Assert.IsType<DrawingSurfaceElement>(alpha);
        Assert.IsType<DrawingSurfaceElement>(contrast);

        // 1:1 TKCode.Arc geometry: 304px panel, 164px 2D pad, 22px slider hit targets, 32px contrast row
        Assert.InRange(root!.BoundingRect.Width, 302f, 306f);
        Assert.InRange(pad!.BoundingRect.Height, 162f, 166f);
        Assert.InRange(hue!.BoundingRect.Height, 20f, 24f);
        Assert.InRange(alpha!.BoundingRect.Height, 20f, 24f);
        Assert.InRange(contrast!.BoundingRect.Height, 30f, 34f);

        Assert.Equal(8, swatches.Count);
        Assert.Equal("#2F6BFF", picker.HexValue);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Continuous_60Hz_Drag_On_Pad_Hue_And_Alpha_Causes_Zero_PerFrame_Dom_Rebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        Color lastReported = default;
        int callbackCount = 0;

        var picker = new ColorPicker
        {
            DefaultColor = Color.Parse("#2F6BFF"),
            ShowAlpha = true,
            ShowContrast = true,
            MotionLevelOverride = ArcMotionLevel.Full,
            ColorChanged = c =>
            {
                lastReported = c;
                callbackCount++;
            },
        };

        host.Mount(new Div { Class = "p-6 flex justify-center", Children = [picker] });

        var padEl = host.FindBySlot("arc-color-pad")!;
        var hueEl = host.FindBySlot("arc-color-hue")!;
        var alphaEl = host.FindBySlot("arc-color-alpha")!;

        // 1. 60-step drag across 2D SV Pad -> strictly 0 DOM rebuilds during drag!
        var padRect = padEl.GetBoundingClientRect();
        int buildsBeforePad = picker.BuildCount;
        int paintsBeforePad = picker.PaintCount;

        host.PointerDown(new Point(padRect.Left + 12f, padRect.Top + 12f));
        Assert.True(picker.IsDragging);
        Assert.Equal(buildsBeforePad, picker.BuildCount);

        for (int i = 1; i <= 60; i++)
        {
            float t = i / 60f;
            float x = padRect.Left + t * padRect.Width;
            float y = padRect.Top + (1f - t * 0.6f) * padRect.Height;
            host.PointerMove(new Point(x, y));
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsBeforePad, picker.BuildCount);
        Assert.True(picker.PaintCount > paintsBeforePad + 30,
            $"Expected retained DrawingSurface incremental repaints during 60-step pad drag, got {picker.PaintCount - paintsBeforePad}.");
        Assert.Same(padEl, host.FindBySlot("arc-color-pad"));

        host.PointerUp(new Point(padRect.Right - 4f, padRect.Top + padRect.Height * 0.4f));
        Assert.False(picker.IsDragging);
        Assert.Equal(buildsBeforePad + 1, picker.BuildCount);
        Assert.True(callbackCount > 0);
        Assert.NotEqual(default, lastReported);

        // 2. 60-step drag across Hue slider -> strictly 0 DOM rebuilds during drag!
        var hueRect = hueEl.GetBoundingClientRect();
        int buildsBeforeHue = picker.BuildCount;
        int paintsBeforeHue = picker.PaintCount;

        host.PointerDown(new Point(hueRect.Left + 12f, hueRect.Center.Y));
        for (int i = 1; i <= 60; i++)
        {
            float x = hueRect.Left + 11f + (i / 60f) * (hueRect.Width - 22f);
            host.PointerMove(new Point(x, hueRect.Center.Y));
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsBeforeHue, picker.BuildCount);
        Assert.True(picker.PaintCount > paintsBeforeHue + 30);
        Assert.Same(hueEl, host.FindBySlot("arc-color-hue"));

        host.PointerUp(new Point(hueRect.Left + hueRect.Width * 0.5f, hueRect.Center.Y));
        Assert.Equal(buildsBeforeHue + 1, picker.BuildCount);

        // 3. 60-step drag across Alpha slider -> strictly 0 DOM rebuilds during drag!
        var alphaRect = alphaEl.GetBoundingClientRect();
        int buildsBeforeAlpha = picker.BuildCount;
        int paintsBeforeAlpha = picker.PaintCount;

        host.PointerDown(new Point(alphaRect.Right - 12f, alphaRect.Center.Y));
        for (int i = 1; i <= 60; i++)
        {
            float x = alphaRect.Right - 11f - (i / 60f) * (alphaRect.Width - 22f) * 0.5f;
            host.PointerMove(new Point(x, alphaRect.Center.Y));
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsBeforeAlpha, picker.BuildCount);
        Assert.True(picker.PaintCount > paintsBeforeAlpha + 30);
        Assert.Same(alphaEl, host.FindBySlot("arc-color-alpha"));

        host.PointerUp(new Point(alphaRect.Center.X, alphaRect.Center.Y));
        Assert.Equal(buildsBeforeAlpha + 1, picker.BuildCount);
        Assert.Equal(9, picker.HexValue.Length); // #RRGGBBAA when translucent

        // Advance clock to settle all springs -> 0 idle timers!
        host.AdvanceClock(1200);
        Assert.False(picker.IsMotionRunning);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Motion_Reduced_Off_And_Unmount_Leave_Zero_Idle_Timers()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        var show = new State<bool>(true);
        ColorPicker? mounted = null;

        // 1. Reduced motion: immediate snap, zero clock timers scheduled
        var reduced = new ColorPicker
        {
            DefaultColor = Color.Parse("#2F6BFF"),
            MotionLevelOverride = ArcMotionLevel.Reduced,
        };
        host.Mount(new Div { Class = "p-6", Children = [reduced] });
        var swatches = host.FindAllBySlot("arc-color-swatch");
        host.Click(swatches[1]);
        Assert.False(reduced.IsMotionRunning);
        Assert.Equal(0, host.Clock.PendingCount);

        // 2. Full motion: unmounting mid-flight stops clock immediately
        host.Mount(() =>
        {
            if (!show.Value) return new Div();
            mounted ??= new ColorPicker
            {
                DefaultColor = Color.Parse("#2F6BFF"),
                MotionLevelOverride = ArcMotionLevel.Full,
            };
            return new Div { Class = "p-6", Children = [mounted] };
        });

        host.Click(host.FindAllBySlot("arc-color-swatch")[5]);
        host.AdvanceClock(32);
        show.Value = false;
        host.Frame();
        Assert.False(mounted!.IsMotionRunning);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Format_Switcher_Tolerant_Parser_Validation_And_Copy_Button_Work_EndToEnd()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        var formats = new List<ColorPickerFormat>();
        string? copiedValue = null;

        var picker = new ColorPicker
        {
            DefaultColor = Color.Parse("#2F6BFF"),
            FormatChanged = f => formats.Add(f),
            OnCopy = text => copiedValue = text,
        };
        host.Mount(new Div { Class = "p-6", Children = [picker] });

        // Format cycles: Hex -> Rgb -> Hsl -> Oklch -> Hex
        Assert.Equal("#2F6BFF", picker.FormattedValue);
        host.Click(host.FindBySlot("arc-color-format")!);
        Assert.StartsWith("rgb(", picker.FormattedValue, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-color-format")!);
        Assert.StartsWith("hsl(", picker.FormattedValue, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-color-format")!);
        Assert.StartsWith("oklch(", picker.FormattedValue, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-color-format")!);
        Assert.Equal("#2F6BFF", picker.FormattedValue);
        Assert.Equal([ColorPickerFormat.Rgb, ColorPickerFormat.Hsl, ColorPickerFormat.Oklch, ColorPickerFormat.Hex], formats);

        // Copy -> Check button sets data-copied="true" and resets after 1400ms
        var copyBtn = host.FindBySlot("arc-color-copy")!;
        Assert.Equal("false", copyBtn.GetAttribute("data-copied"));
        host.Click(copyBtn);
        Assert.Equal("#2F6BFF", copiedValue);
        Assert.Equal("true", host.FindBySlot("arc-color-copy")!.GetAttribute("data-copied"));
        host.AdvanceClock(1500);
        Assert.Equal("false", host.FindBySlot("arc-color-copy")!.GetAttribute("data-copied"));

        // Tolerant parser: rgb(), hsl(), oklch(), hex with alpha
        Assert.NotNull(ColorPickerMath.Parse("#0f0"));
        Assert.NotNull(ColorPickerMath.Parse("#2f6bff80"));
        Assert.NotNull(ColorPickerMath.Parse("rgb(255, 0, 128)"));
        Assert.NotNull(ColorPickerMath.Parse("rgb(47 107 255 / 50%)"));
        Assert.NotNull(ColorPickerMath.Parse("hsl(220 100% 50%)"));
        Assert.NotNull(ColorPickerMath.Parse("oklch(62% 0.21 260)"));
        Assert.Null(ColorPickerMath.Parse("not-a-color"));

        // Invalid input submitted shows error, Escape clears draft
        var input = host.FindBySlot("arc-color-input")!;
        host.Click(input);
        host.KeyDown(input, "a", KeyModifiers.Control);
        host.TypeText("not-a-color");
        host.KeyDown(input, "Enter");
        Assert.True(picker.IsInputInvalid);
        Assert.NotNull(host.FindBySlot("arc-color-error"));

        host.KeyDown(host.FindBySlot("arc-color-input")!, "Escape");
        Assert.False(picker.IsInputInvalid);
        Assert.Null(host.FindBySlot("arc-color-error"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Keyboard_Arrows_And_Shift_Step_Pad_Hue_And_Alpha()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        var picker = new ColorPicker
        {
            DefaultColor = Color.Parse("#804040"),
            ShowAlpha = true,
            MotionLevelOverride = ArcMotionLevel.Off,
        };
        host.Mount(new Div { Class = "p-6", Children = [picker] });

        string beforePad = picker.HexValue;
        var pad = host.FindBySlot("arc-color-pad")!;
        host.KeyDown(pad, "ArrowRight", KeyModifiers.Shift);
        host.KeyDown(pad, "ArrowUp", KeyModifiers.Shift);
        Assert.NotEqual(beforePad, picker.HexValue);

        string beforeHue = picker.HexValue;
        var hue = host.FindBySlot("arc-color-hue")!;
        host.KeyDown(hue, "ArrowRight", KeyModifiers.Shift);
        Assert.NotEqual(beforeHue, picker.HexValue);

        var alpha = host.FindBySlot("arc-color-alpha")!;
        host.KeyDown(alpha, "ArrowLeft", KeyModifiers.Shift);
        Assert.Equal(9, picker.HexValue.Length); // Alpha dropped below 1.0 -> #RRGGBBAA
        host.KeyDown(alpha, "End");
        Assert.Equal(7, picker.HexValue.Length); // Alpha restored to 1.0 -> #RRGGBB
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Wcag_Contrast_Grades_And_LightDark_Background_Toggle_Are_Exact()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        var picker = new ColorPicker
        {
            DefaultColor = Color.Parse("#111827"),
            ShowContrast = true,
            MotionLevelOverride = ArcMotionLevel.Off,
        };
        host.Mount(new Div { Class = "p-6", Children = [picker] });

        // Dark ink on white background -> AAA (> 15:1)
        Assert.True(picker.ContrastRatio > 15.0);
        Assert.Equal("AAA", picker.ContrastGrade);

        // Toggle contrast background to dark -> Fails (< 1.5:1)
        var toggle = host.FindBySlot("arc-color-contrast-bg-toggle")!;
        host.Click(toggle);
        Assert.True(picker.ContrastRatio < 2.0);
        Assert.Equal("Fails", picker.ContrastGrade);

        // Explicit ContrastBackground hides toggle and computes exact ratio
        using var host2 = new ArcTestHost(width: 480f, height: 640f);
        var explicitPicker = new ColorPicker
        {
            DefaultColor = Color.White,
            ContrastBackground = Color.Black,
            MotionLevelOverride = ArcMotionLevel.Off,
        };
        host2.Mount(new Div { Class = "p-6", Children = [explicitPicker] });
        Assert.Null(host2.FindBySlot("arc-color-contrast-bg-toggle"));
        Assert.InRange(explicitPicker.ContrastRatio, 20.9, 21.01);
        Assert.Equal("AAA", explicitPicker.ContrastGrade);
        Assert.Empty(host2.Diagnostics);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Saved_Swatches_Save_Reorder_And_Delete_Work_And_Cap_At_MaxSwatches()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);
        IReadOnlyList<ColorSwatch>? lastSaved = null;

        var picker = new ColorPicker
        {
            DefaultColor = Color.Parse("#EF4444"),
            AllowSaveSwatches = true,
            MaxSwatches = 3,
            SavedSwatchesChanged = list => lastSaved = list,
            MotionLevelOverride = ArcMotionLevel.Off,
        };
        host.Mount(new Div { Class = "p-6", Children = [picker] });

        var saveBtn = host.FindBySlot("arc-color-save-swatch")!;
        host.Click(saveBtn);
        Assert.Single(host.FindAllBySlot("arc-color-saved-swatch"));

        // Pick another swatch and save again (newest first)
        host.Click(host.FindAllBySlot("arc-color-swatch")[2]);
        host.Click(host.FindBySlot("arc-color-save-swatch")!);
        Assert.Equal(2, host.FindAllBySlot("arc-color-saved-swatch").Count);

        string firstId = lastSaved![0].Id;
        string secondId = lastSaved[1].Id;

        // Alt+ArrowRight moves index 0 -> index 1
        host.KeyDown(host.FindAllBySlot("arc-color-saved-swatch")[0], "ArrowRight", KeyModifiers.Alt);
        Assert.Equal(secondId, lastSaved[0].Id);
        Assert.Equal(firstId, lastSaved[1].Id);

        // Delete removes focused swatch
        host.KeyDown(host.FindAllBySlot("arc-color-saved-swatch")[0], "Delete");
        Assert.Single(host.FindAllBySlot("arc-color-saved-swatch"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Light_And_Dark_Themes_Render_Crisp_Pixels_And_Gallery_Demo_Mounts_Cleanly()
    {
        using var host = new ArcTestHost(width: 480f, height: 640f);

        ArcTheme.Apply(t => t.Light());
        host.Mount(new Div { Class = "p-6", Children = [new ColorPicker { Label = "Light", DefaultColor = Color.Parse("#2F6BFF") }] });
        using (var lightBmp = host.RenderBitmap(Color.White))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, Color.White) > 5000);
        }

        ArcTheme.Apply(t => t.Dark());
        host.Mount(new Div { Class = "p-6 bg-background", Children = [new ColorPicker { Label = "Dark", DefaultColor = Color.Parse("#38BDF8") }] });
        using (var darkBmp = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
        }

        ArcTheme.Apply(t => t.Light());

        // Verify ColorPickerDemo is registered in ComponentDemoRegistry and hero builds cleanly
        var entry = GalleryCatalog.FindBySlug("color-picker");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
        Assert.NotNull(host.FindBySlot("arc-color-picker"));
        Assert.Empty(host.Diagnostics);
    }
}
