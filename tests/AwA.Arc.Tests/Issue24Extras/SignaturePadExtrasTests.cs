using System;
using System.Linq;
using AwA.Arc;
using AwAUI;
using AwAUI.Imaging;
using AwAUI.UI;

namespace AwA.Arc.Tests.Issue24Extras;

[Collection("ArcTheme")]
public sealed class SignaturePadExtrasTests
{
    [Fact]
    public void SignaturePad_UndoRedoDisabledAndReplayMode()
    {
        using var host = new ArcTestHost(width: 600f, height: 360f);
        var pad = new SignaturePad { Width = 360, Height = 140 };
        host.Mount(pad);

        var surface = host.FindAll(e => e is DrawingSurfaceElement).Single();
        var rect = surface.GetBoundingClientRect();

        // Draw stroke 1
        host.PointerDown(new Point(rect.Left + 20f, rect.Top + 40f));
        host.PointerMove(new Point(rect.Left + 100f, rect.Top + 90f));
        host.PointerUp(new Point(rect.Left + 100f, rect.Top + 90f));
        Assert.Equal(1, pad.StrokeCount);
        Assert.True(pad.CanUndo);
        Assert.False(pad.CanRedo);

        // Undo -> CanRedo true
        pad.Undo();
        host.Frame();
        Assert.Equal(0, pad.StrokeCount);
        Assert.True(pad.CanRedo);

        // Redo restores stroke
        host.Click(host.FindBySlot("arc-signature-redo")!);
        Assert.Equal(1, pad.StrokeCount);
        Assert.False(pad.CanRedo);

        // Export data and verify ReadOnly replay/echo mode
        var exported = pad.ExportData();
        Assert.Single(exported.Strokes);

        using var replayHost = new ArcTestHost(width: 600f, height: 360f);
        var replayPad = new SignaturePad
        {
            Width = 360,
            Height = 140,
            ReadOnly = true,
            Data = exported,
        };
        replayHost.Mount(replayPad);
        Assert.Equal(1, replayPad.StrokeCount);
        Assert.NotNull(replayHost.FindBySlot("arc-signature-replay"));
        Assert.Null(replayHost.FindBySlot("arc-signature-undo"));

        // Attempting to draw in ReadOnly mode does nothing
        var replayRect = replayHost.FindAll(e => e is DrawingSurfaceElement).Single().GetBoundingClientRect();
        replayHost.PointerDown(new Point(replayRect.Left + 10f, replayRect.Top + 10f));
        replayHost.PointerMove(new Point(replayRect.Left + 80f, replayRect.Top + 60f));
        replayHost.PointerUp(new Point(replayRect.Left + 80f, replayRect.Top + 60f));
        Assert.Equal(1, replayPad.StrokeCount);

        // Disabled mode blocks drawing
        using var disabledHost = new ArcTestHost(width: 600f, height: 360f);
        var disabledPad = new SignaturePad { Width = 360, Height = 140, Disabled = true };
        disabledHost.Mount(disabledPad);
        Assert.Equal("true", disabledHost.FindBySlot("arc-signature-pad")!.GetAttribute("data-disabled"));
        var dRect = disabledHost.FindAll(e => e is DrawingSurfaceElement).Single().GetBoundingClientRect();
        disabledHost.PointerDown(new Point(dRect.Left + 20f, dRect.Top + 40f));
        disabledHost.PointerMove(new Point(dRect.Left + 90f, dRect.Top + 70f));
        disabledHost.PointerUp(new Point(dRect.Left + 90f, dRect.Top + 70f));
        Assert.Equal(0, disabledPad.StrokeCount);
    }

    [Fact]
    public void SignatureExport_PressureSvgAndPureCSharpPng_RoundTripValid()
    {
        var pressureStroke = new SignatureStroke(
            [
                new(12f, 40f, 0.2f),
                new(60f, 60f, 0.65f),
                new(120f, 35f, 1.0f),
            ],
            BaseWidth: 3.0f,
            HasPressure: true);
        var uniformStroke = new SignatureStroke(
            [
                new(20f, 90f),
                new(70f, 105f),
                new(140f, 82f),
            ],
            BaseWidth: 2.5f,
            HasPressure: false);

        var data = new SignatureData(200f, 140f, 2.5f, [pressureStroke, uniformStroke]);

        // Pressure widths vary monotonically
        float wLight = SignatureExport.ComputeStrokeWidth(3.0f, 0.1f, hasPressure: true);
        float wHeavy = SignatureExport.ComputeStrokeWidth(3.0f, 1.0f, hasPressure: true);
        Assert.True(wHeavy > wLight * 2f);

        // SVG contains both variable-width <line> segments and smooth <path>
        string svg = SignatureExport.ToSvg(data, "#0F172A", "#FFFFFF");
        Assert.Contains("<svg", svg, StringComparison.Ordinal);
        Assert.Contains("<line", svg, StringComparison.Ordinal);
        Assert.Contains("<path d=\"M 20 90 Q", svg, StringComparison.Ordinal);
        Assert.Contains("fill=\"#FFFFFF\"", svg, StringComparison.Ordinal);

        // Pure-C# PNG has valid PNG header and decodes cleanly via AwAUI.Imaging.PngCodec
        byte[] png = SignatureExport.ToPng(data, Color.Black, Color.White, scale: 1);
        Assert.True(png.Length > 100);
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, png.Take(8).ToArray());

        using var decoded = PngCodec.Decode(png);
        Assert.Equal(200, decoded.Width);
        Assert.Equal(140, decoded.Height);
        Assert.True(ArcTestHost.CountNonColorPixels(decoded, Color.White) > 50);
    }
}
