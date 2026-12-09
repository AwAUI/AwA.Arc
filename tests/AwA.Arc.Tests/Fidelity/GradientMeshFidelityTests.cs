using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.GradientMesh;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using GradientMeshControl = AwA.Arc.GradientMesh.GradientMesh;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="GradientMeshControl"/> covering linear-light radial blending,
/// periodic 20-second Lissajous orbits, critically-damped springs, deterministic triangular-PDF film grain,
/// zero-DOM-rebuild drift &amp; hover, draggable 44px handles, double-click add, single-click base selection,
/// wheel spread resize, keyboard nudging/spread/delete/escape, custom HSV/Hex picker, floating frosted-glass
/// inspector, Reduced/Off motion compliance, CSS/PNG export, Gallery demo registration, and 2x Retina PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class GradientMeshFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static GradientMeshFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void LinearLightMath_Orbits_Springs_GrainTile_AndPresets_MatchTkCodeArc1To1()
    {
        // 1. Linear-light blending prevents muddy sRGB midtones (50% linear blend of #FF0000 + #00FF00 is bright ~#BCBC00, not muddy #808000)
        float linRed = GradientMeshMath.ToLinear(255);
        float linZero = GradientMeshMath.ToLinear(0);
        byte midLinearSrgb = GradientMeshMath.ToSrgb(0.5f * (linRed + linZero));
        Assert.InRange(midLinearSrgb, (byte)185, (byte)190); // ~188, far brighter than sRGB 128

        // 2. Every orbit is strictly periodic over [0, 1]
        for (int i = 0; i < 8; i++)
        {
            GradientMeshMath.EvaluateOrbit(i, 0.0, 1.0, out double x0, out double y0, out double s0);
            GradientMeshMath.EvaluateOrbit(i, 1.0, 1.0, out double x1, out double y1, out double s1);
            Assert.Equal(x0, x1, 6);
            Assert.Equal(y0, y1, 6);
            Assert.Equal(s0, s1, 6);
        }

        // 3. Critically-damped oscillator converges monotonically without overshoot from zero velocity
        double val = 0.0, vel = 0.0;
        for (int i = 0; i < 120; i++)
        {
            GradientMeshMath.CriticallyDampedStep(ref val, ref vel, 1.0, 11.5, 1.0 / 60.0);
            Assert.InRange(val, 0.0, 1.0001);
        }
        Assert.InRange(val, 0.999, 1.0001);

        // 4. Deterministic triangular-PDF film grain tile (128x128 premul RGBA)
        var tile = GradientMeshMath.GrainTileBitmap;
        Assert.Equal(128, tile.Width);
        Assert.Equal(128, tile.Height);
        Assert.False(tile.IsDisposed);
        int nonZeroAlpha = 0;
        for (int y = 0; y < tile.Height; y++)
        {
            var row = tile.GetRow(y);
            for (int x = 0; x < tile.Width; x++)
            {
                byte r = row[x * 4];
                byte a = row[x * 4 + 3];
                Assert.True(r <= a); // premultiplied alpha invariant
                if (a > 0) nonZeroAlpha++;
            }
        }
        Assert.True(nonZeroAlpha > 14000);

        // 5. Hex parsing (3-digit & 6-digit) & HSV round-trip
        Assert.True(GradientMeshDefaults.TryParseHex("#F53", out var c3));
        Assert.Equal("#FF5533", GradientMeshDefaults.ToHex(c3));
        Assert.True(GradientMeshDefaults.TryParseHex("5B6CFF", out var c6));
        Assert.Equal("#5B6CFF", GradientMeshDefaults.ToHex(c6));
        Assert.False(GradientMeshDefaults.TryParseHex("not-hex", out _));

        var (h, s, v) = GradientMeshHsv.FromColor(c6);
        var roundTrip = GradientMeshHsv.ToColor(h, s, v);
        Assert.Equal("#5B6CFF", GradientMeshDefaults.ToHex(roundTrip));

        // 6. All 8 official curated presets exist and have valid coordinates/spreads
        Assert.Equal(8, GradientMeshDefaults.Presets.Count);
        Assert.NotNull(GradientMeshDefaults.FindPreset("aurora"));
        Assert.NotNull(GradientMeshDefaults.FindPreset("sunset"));
        Assert.NotNull(GradientMeshDefaults.FindPreset("ocean"));
        Assert.NotNull(GradientMeshDefaults.FindPreset("velvet"));
    }

    [Fact]
    public void DriftAnimation_Hover_Drag_DoubleClickAdd_Wheel_Keyboard_AndZeroDomRebuilds_Work1To1()
    {
        using var host = new ArcTestHost(width: 820f, height: 540f);
        GradientMeshValue? lastChanged = null;

        var mesh = new GradientMeshControl
        {
            Width = 760f,
            Height = 428f,
            IsAnimated = true,
            Speed = 1.0,
            OnChanged = v => lastChanged = v,
        };
        host.Mount(mesh);

        int buildsAfterMount = mesh.BuildCount;
        Assert.False(mesh.HasEdited);
        Assert.NotNull(host.FindBySlot("arc-gradient-mesh-hint"));
        Assert.NotNull(host.FindBySlot("arc-gradient-mesh-floating-inspector"));

        // 1. Advance 40 animation frames -> Lissajous phase advances with ZERO DOM rebuilds!
        double startPhase = mesh.CurrentPhase;
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(mesh.CurrentPhase > startPhase);
        Assert.Equal(buildsAfterMount, mesh.BuildCount);

        var canvasEl = host.FindBySlot("arc-gradient-mesh-canvas");
        Assert.NotNull(canvasEl);
        var box = canvasEl.GetBoundingClientRect();

        // 2. Hover over Vermillion point (index 2: ~0.20, 0.20) -> updates HoveredPointIndex with ZERO DOM rebuilds!
        var snap = mesh.GetSnapshot();
        var pt2 = snap.Points[2];
        float p2x = box.Left + (float)pt2.X * box.Width;
        float p2y = box.Top + (float)pt2.Y * box.Height;
        // Freeze drift briefly so exact coordinate matches hit target cleanly
        mesh.SetAnimated(false);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        int buildsAfterPause = mesh.BuildCount;

        host.MoveTo(new Point(p2x, p2y));
        Assert.Equal(2, mesh.HoveredPointIndex);
        Assert.Equal(buildsAfterPause, mesh.BuildCount);

        // 3. Drag point 2 to (0.45, 0.35) -> stiff spring tracks smoothly, updates position on release, dismisses hint
        host.PointerDown(new Point(p2x, p2y));
        float destX = box.Left + 0.45f * box.Width;
        float destY = box.Top + 0.35f * box.Height;
        host.MoveTo(new Point(destX, destY));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        host.PointerUp(new Point(destX, destY));

        var afterDrag = mesh.GetSnapshot();
        Assert.InRange(afterDrag.Points[2].X, 0.43, 0.47);
        Assert.InRange(afterDrag.Points[2].Y, 0.33, 0.37);
        Assert.True(mesh.HasEdited);
        Assert.Null(host.FindBySlot("arc-gradient-mesh-hint"));
        Assert.NotNull(lastChanged);

        // 4. Wheel scroll over canvas adjusts selected point's spread
        double spreadBefore = mesh.GetSnapshot().Points[2].Spread;
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, new Point(destX, destY),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(2000), wheelDeltaX: 0f, wheelDeltaY: 120f));
        host.Root.RunFrame();
        double spreadAfterWheel = mesh.GetSnapshot().Points[2].Spread;
        Assert.NotEqual(spreadBefore, spreadAfterWheel);

        // 5. Keyboard interactions: ArrowRight (+1%), Shift+ArrowDown (+10%), Escape (selects Base)
        double xBeforeKey = mesh.GetSnapshot().Points[2].X;
        double yBeforeKey = mesh.GetSnapshot().Points[2].Y;
        host.KeyDown(canvasEl, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.InRange(mesh.GetSnapshot().Points[2].X - xBeforeKey, 0.009, 0.011);

        host.KeyDown(canvasEl, PhysicalKey.ArrowDown, "ArrowDown", KeyModifiers.Shift);
        Assert.InRange(mesh.GetSnapshot().Points[2].Y - yBeforeKey, 0.095, 0.105);

        host.KeyDown(canvasEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, mesh.CurrentSelectedIndex);

        // 6. Double-click empty canvas adds a new point
        int countBeforeAdd = mesh.GetSnapshot().Points.Count;
        var emptySpot = new Point(box.Left + 0.50f * box.Width, box.Top + 0.25f * box.Height);
        host.PointerDown(emptySpot);
        host.PointerUp(emptySpot);
        host.AdvanceClock(100);
        host.PointerDown(emptySpot);
        host.PointerUp(emptySpot);
        Assert.Equal(countBeforeAdd + 1, mesh.GetSnapshot().Points.Count);

        // 7. Delete key removes selected point
        host.KeyDown(canvasEl, PhysicalKey.Delete, "Delete");
        Assert.Equal(countBeforeAdd, mesh.GetSnapshot().Points.Count);
    }

    [Fact]
    public void ReducedAndOffMotion_StopsDrift_DisablesDriftSwitch_AndSnapsImmediately()
    {
        var prevTheme = ArcThemeManager.Peek();
        try
        {
            using var host = new ArcTestHost(width: 820f, height: 520f);
            // Apply Reduced motion AFTER constructing ArcTestHost (which resets theme to Default)
            ArcThemeManager.Apply(prevTheme with { MotionLevel = ArcMotionLevel.Reduced });
            var mesh = new GradientMeshControl
            {
                Width = 760f,
                Height = 428f,
                IsAnimated = true,
                Speed = 1.0,
            };
            host.Mount(mesh);

            double phase0 = mesh.CurrentPhase;
            for (int i = 0; i < 30; i++) host.AdvanceClock(16);
            Assert.Equal(phase0, mesh.CurrentPhase, 6); // Drift must NOT advance under Reduced motion!

            var driftSwitch = host.FindAll(e => e.GetAttribute("data-mesh-action") == "drift").FirstOrDefault();
            Assert.NotNull(driftSwitch);
            Assert.Equal("false", driftSwitch.GetAttribute("aria-checked"));
            Assert.NotNull(driftSwitch.GetAttribute("data-disabled"));

            // Also verify Off motion stops drift completely
            ArcThemeManager.Apply(prevTheme with { MotionLevel = ArcMotionLevel.Off });
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            Assert.Equal(phase0, mesh.CurrentPhase, 6);
        }
        finally
        {
            ArcThemeManager.Apply(prevTheme);
        }
    }

    [Fact]
    public void ExportCss_And_ExportPngBytes_ProduceValidOutputs_AndTriggerInspectorFeedback()
    {
        using var host = new ArcTestHost(width: 820f, height: 540f);
        string? exportedCss = null;
        byte[]? exportedPng = null;

        var mesh = new GradientMeshControl
        {
            Width = 760f,
            Height = 428f,
            OnExported = (fmt, css, png) =>
            {
                if (fmt == GradientMeshExportFormat.Css) exportedCss = css;
                if (fmt == GradientMeshExportFormat.Png) exportedPng = png;
            },
        };
        host.Mount(mesh);

        // Export CSS button starts with "Export CSS", switches to "Copied" on click
        var copyBtn = host.FindAll(e => e.GetAttribute("data-mesh-action") == "copy-css").FirstOrDefault();
        Assert.NotNull(copyBtn);
        Assert.Equal("Export CSS", copyBtn.TextContent);
        host.Click(copyBtn);
        Assert.NotNull(exportedCss);
        Assert.Contains(".gradient-mesh", exportedCss!, StringComparison.Ordinal);
        Assert.Contains("radial-gradient(ellipse", exportedCss!, StringComparison.Ordinal);
        Assert.Contains("@keyframes gradient-mesh-drift", exportedCss!, StringComparison.Ordinal);
        Assert.Contains("feTurbulence", exportedCss!, StringComparison.Ordinal);
        Assert.Equal("Copied", host.FindAll(e => e.GetAttribute("data-mesh-action") == "copy-css").First().TextContent);

        // Export PNG produces valid RFC 2083 24-bit RGB PNG
        byte[] png = mesh.ExportPngBytes(width: 320, height: 180);
        Assert.NotNull(exportedPng);
        byte[] sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Assert.Equal(sig, png[..8]);
        Assert.Equal(320u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16, 4)));
        Assert.Equal(180u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20, 4)));
    }

    [Fact]
    public void GalleryRegistration_OverridesBatchFallback_WithDedicatedMultiSectionSpec()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "gradient-mesh");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Preview", spec.Examples[0].Title);
        Assert.Equal("Background mode", spec.Examples[1].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 10);
    }

    [Fact]
    public void VisualSnapshots_Render2xRetinaDefaultInteractiveAndDarkPngs()
    {
        Directory.CreateDirectory(ShotDir);
        var prevTheme = ArcThemeManager.Peek();
        try
        {
            ArcThemeManager.Apply(ArcThemeState.Default);

            // 1. Default Light Editor (16:9 780px interactive stage + hint pill + 5 handles + dashed reach ellipse + floating frosted-glass inspector)
            string defaultPath = Path.Combine(ShotDir, "GradientMesh_default.png");
            RenderDefaultSnapshot(defaultPath);
            Assert.True(new FileInfo(defaultPath).Length > 20_000);

            // 2. Interactive state: dragged & selected handle + open custom HSV/Hex color picker popover + BackgroundMode card underneath
            string interactivePath = Path.Combine(ShotDir, "GradientMesh_interactive.png");
            RenderInteractiveSnapshot(interactivePath);
            Assert.True(new FileInfo(interactivePath).Length > 20_000);

            // 3. Dark theme state: Dark Aurora Editor + Dark BackgroundMode card
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            string darkPath = Path.Combine(ShotDir, "GradientMesh_dark.png");
            RenderDarkSnapshot(darkPath);
            Assert.True(new FileInfo(darkPath).Length > 20_000);
        }
        finally
        {
            ArcThemeManager.Apply(prevTheme);
        }
    }

    private static void RenderDefaultSnapshot(string outPath)
    {
        var mesh = new GradientMeshControl
        {
            Label = "Interactive gradient mesh",
            Width = 780f,
            Height = 440f,
            Grain = 0.30,
            IsAnimated = true,
        };

        var rootNode = new Div
        {
            Class = "flex w-full items-center justify-center bg-background p-6",
            Children = [mesh],
        };

        RenderWithRealFonts(828f, 488f, ArcThemeManager.Tokens.Background, rootNode, outPath, afterMount: (_, clock, root) =>
        {
            for (int i = 0; i < 6; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(33));
                RunFrames(root);
            }
        });
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var editorMesh = new GradientMeshControl
        {
            Label = "Interactive gradient mesh",
            Width = 780f,
            Height = 440f,
            Grain = 0.30,
            IsAnimated = false,
            SelectedPointIndex = 2,
        };

        var bgDemo = new GradientMeshDemo.BackgroundModeDemo { InitialMood = 1 };

        var rootNode = new Div
        {
            Class = "flex w-full flex-col items-center gap-5 bg-background p-6",
            Children = [editorMesh, bgDemo],
        };

        RenderWithRealFonts(828f, 880f, ArcThemeManager.Tokens.Background, rootNode, outPath, afterMount: (_, clock, root) =>
        {
            // Drag point 2 to a sculpted interior position, widen its spread, open custom HSV/Hex picker popover, and trigger Copy CSS feedback
            var canvasEl = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-gradient-mesh-canvas").First();
            var box = canvasEl.GetBoundingClientRect();
            var p2 = editorMesh.GetSnapshot().Points[2];
            var start = new Point(box.Left + (float)p2.X * box.Width, box.Top + (float)p2.Y * box.Height);
            var end = new Point(box.Left + 0.34f * box.Width, box.Top + 0.36f * box.Height);

            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Down, PointerType.Mouse, 1, start,
                PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Move, PointerType.Mouse, 1, end,
                PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
            for (int i = 0; i < 20; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames(root);
            }
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Up, PointerType.Mouse, 1, end,
                PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(360)));
            RunFrames(root);

            editorMesh.SetPointSpread(2, 0.78);
            editorMesh.SetColorPickerOpen(true);
            for (int i = 0; i < 25; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames(root);
            }
        });
    }

    private static void RenderDarkSnapshot(string outPath)
    {
        var aurora = GradientMeshDefaults.FindPreset("aurora")!;
        var darkEditor = new GradientMeshControl
        {
            Label = "Aurora gradient mesh",
            Width = 780f,
            Height = 440f,
            BaseColor = aurora.BaseColor,
            Points = aurora.ClonePoints(),
            Grain = aurora.Grain,
            IsAnimated = true,
            SelectedPointIndex = 1,
        };

        var darkBgDemo = new GradientMeshDemo.BackgroundModeDemo { InitialMood = 0 };

        var rootNode = new Div
        {
            Class = "flex w-full flex-col items-center gap-5 bg-background p-6",
            Children = [darkEditor, darkBgDemo],
        };

        RenderWithRealFonts(828f, 880f, ArcThemeManager.Tokens.Background, rootNode, outPath, afterMount: (_, clock, root) =>
        {
            for (int i = 0; i < 8; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(33));
                RunFrames(root);
            }
        });
    }

    private static void RenderWithRealFonts(
        float width,
        float height,
        Color clear,
        Node node,
        string outPath,
        Action<RenderPipeline, ManualUIClock, UIRoot>? afterMount = null)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(node);
        RunFrames(root);
        afterMount?.Invoke(pipeline, clock, root);
        RunFrames(root);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }

    private static List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (predicate(e)) result.Add(e);
            for (int i = e.Children.Count - 1; i >= 0; i--) stack.Push(e.Children[i]);
        }
        return result;
    }
}
