using System.Buffers.Binary;
using AwA.Arc.GradientMesh;
using AwA.Arc.Qr;
using AwA.Arc.QrCode;
using AwA.Arc.Themes.Pixel;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Track3.Tests;

[Collection("Track3Theme")]
public sealed class StandalonePackagesTrack3Tests
{
    // --- Themes.Pixel ---

    [Fact]
    public void ArcPixelPresets_AppliesSquareCornersHardShadowsAndLightDarkPalettes()
    {
        var lightState = new ArcThemeBuilder().Pixel(ArcAppearance.Light).Build();
        Assert.Equal(0.0, lightState.CornerFactor);
        Assert.Equal("#F4F4F4", lightState.CssOverrides["--arc-background"], ignoreCase: true);
        Assert.Equal("2px 2px 0 0 #1A1C2C", lightState.CssOverrides["--arc-shadow-resting"]);
        Assert.Equal("0px", lightState.CssOverrides["--arc-radius-panel"]);

        var darkState = new ArcThemeBuilder().Pixel(ArcAppearance.Dark).Build();
        Assert.Equal(ArcAppearance.Dark, darkState.Appearance);
        Assert.Equal("#1A1C2C", darkState.CssOverrides["--arc-background"], ignoreCase: true);
        Assert.Equal("#73EFF7", darkState.CssOverrides["--arc-accent"], ignoreCase: true);
        Assert.Equal("4px 4px 0 0 #000000", darkState.CssOverrides["--arc-shadow-raised"]);

        var cleared = new ArcThemeBuilder(darkState).ClearPixel().Build();
        Assert.Null(cleared.CornerFactor);
        Assert.Empty(cleared.CssOverrides);
    }

    [Fact]
    public void ArcPixelRendering_TogglesAttributesAndInlineStylesOnRoot()
    {
        using var host = new Track3Host();
        ArcPixelRendering.Apply(host.Root, on: true);
        Assert.True(ArcPixelRendering.IsApplied(host.Root.RootElement));
        Assert.Equal("pixelated", host.Root.RootElement.GetStyleOverride("image-rendering"));

        ArcPixelRendering.Apply(host.Root, on: false);
        Assert.False(ArcPixelRendering.IsApplied(host.Root.RootElement));
        Assert.Null(host.Root.RootElement.GetStyleOverride("image-rendering"));
    }

    // --- QrCode ---

    [Fact]
    public void QrEncoder_EncodesNumericAlphanumericUtf8AndLargeVersion40()
    {
        var num = QrEncoder.Encode("01234567890123456789", QrErrorCorrectionLevel.Medium);
        Assert.Equal(1, num.Version);
        Assert.Equal(21, num.Size);
        Assert.True(num.IsFinderPattern(0, 0));
        Assert.True(num[3, 3]); // center of top-left finder is dark
        Assert.True(num[num.Size - 4, 3]); // center of top-right finder is dark
        Assert.True(num[3, num.Size - 4]); // center of bottom-left finder is dark

        var alnum = QrEncoder.Encode("HELLO WORLD 2026", QrErrorCorrectionLevel.High);
        Assert.Equal(QrErrorCorrectionLevel.High, alnum.ErrorCorrectionLevel);

        var utf8 = QrEncoder.Encode("你好 AwA.Arc 🚀", QrErrorCorrectionLevel.Medium, new QrEncodeOptions { IncludeUtf8Eci = true });
        Assert.True(utf8.Version >= 1);

        // Large payload forcing high version (Version 20+)
        string bigPayload = new('A', 1800);
        var big = QrEncoder.Encode(bigPayload, QrErrorCorrectionLevel.Low);
        Assert.InRange(big.Version, 20, 40);
        Assert.Equal(big.Version * 4 + 17, big.Size);

        // Error handling
        Assert.Equal(QrEncodeError.Empty, QrEncoder.TryEncode("").Error);
        Assert.Equal(QrEncodeError.InvalidVersionRange, QrEncoder.TryEncode("hi", options: new QrEncodeOptions { MinVersion = 5, MaxVersion = 2 }).Error);
        Assert.Equal(QrEncodeError.InvalidMaskPattern, QrEncoder.TryEncode("hi", options: new QrEncodeOptions { MaskPattern = 9 }).Error);
        Assert.Equal(QrEncodeError.DataTooLong, QrEncoder.TryEncode(new string('x', 200), options: new QrEncodeOptions { MaxVersion = 1 }).Error);
    }

    [Fact]
    public void QrPayload_FormatsStructuredPayloadsAndEscapesSpecialChars()
    {
        Assert.Equal(@"WIFI:T:WPA;S:My\;Net;P:p\:ss;H:true;;", QrPayload.WiFi("My;Net", "p:ss", QrWifiAuthentication.Wpa, isHidden: true));
        Assert.Contains("otpauth://totp/AwA:alice%40example.com?secret=JBSWY3DPEHPK3PXP&issuer=AwA", QrPayload.Totp("AwA", "alice@example.com", "JBSW Y3DP EHPK 3PXP"));
        Assert.Equal("mailto:hi@awaui.com?subject=Hello&body=World", QrPayload.MailTo("hi@awaui.com", "Hello", "World"));
        Assert.Equal("tel:+8613800138000", QrPayload.Phone("+8613800138000"));
        Assert.Equal("SMSTO:10086:hi", QrPayload.Sms("10086", "hi"));
        Assert.Equal("geo:31.2304,121.4737", QrPayload.Geo(31.2304, 121.4737));
        string vcard = QrPayload.VCard("Ada Lovelace", email: "ada@example.com", organization: "Analytical, Inc");
        Assert.Contains("BEGIN:VCARD", vcard);
        Assert.Contains(@"ORG:Analytical\, Inc", vcard);
        Assert.Contains("END:VCARD", vcard);
    }

    [Fact]
    public void QrSvgExporter_EmitsValidSvgForAllShapesAndFinderColors()
    {
        var matrix = QrEncoder.Encode("https://awaui.com");
        string svgSquare = matrix.ToSvg(new QrSvgOptions { ModuleShape = QrModuleShape.Square });
        Assert.StartsWith("<svg ", svgSquare, StringComparison.Ordinal);
        Assert.Contains("viewBox=\"0 0 ", svgSquare, StringComparison.Ordinal);
        Assert.EndsWith("</svg>", svgSquare, StringComparison.Ordinal);

        string svgDots = matrix.ToSvg(new QrSvgOptions
        {
            ModuleShape = QrModuleShape.Dots,
            FinderShape = QrFinderShape.Circle,
            FinderColor = "#3B5DC9",
        });
        Assert.Contains("#3B5DC9", svgDots, StringComparison.Ordinal);
    }

    [Fact]
    public void QrCode_HeadlessRenderStatusOverlayAndRefreshCallback()
    {
        using var host = new Track3Host();
        bool refreshed = false;

        var qr = new QrCode.QrCode
        {
            Value = "https://awaui.com",
            ModuleShape = QrModuleShape.Rounded,
            FinderShape = QrFinderShape.Rounded,
            Size = 180f,
        };
        Assert.NotNull(qr.ToSvg());
        host.Mount(qr);

        Assert.NotNull(host.FindBySlot("arc-qr-code"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        // Expired overlay with Refresh action
        host.Mount(new QrCode.QrCode
        {
            Value = "https://awaui.com",
            Status = QrCodeStatus.Expired,
            OnRefresh = () => refreshed = true,
        });
        var btn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Refresh").First();
        host.Click(btn);
        Assert.True(refreshed);
    }

    // --- GradientMesh ---

    [Fact]
    public void GradientMeshExporter_ProducesValidCssAndRfc2083Png()
    {
        var pts = GradientMeshDefaults.CreateDefaultPoints();
        string css = GradientMeshExporter.GenerateCss(GradientMeshDefaults.DefaultBaseColor, pts, grain: 0.3, isAnimated: true, speed: 1.0);
        Assert.Contains(".gradient-mesh", css, StringComparison.Ordinal);
        Assert.Contains("radial-gradient(ellipse", css, StringComparison.Ordinal);
        Assert.Contains("@keyframes gradient-mesh-drift", css, StringComparison.Ordinal);
        Assert.Contains("feTurbulence", css, StringComparison.Ordinal);

        var renderPts = pts.Select(p => GradientMeshRenderPoint.Create(p.X, p.Y, p.Spread, 1.0, p.Color)).ToArray();
        byte[] png = GradientMeshExporter.EncodePng(128, 96, GradientMeshDefaults.DefaultBaseColor, renderPts, grain: 0.25f);

        // Verify PNG magic signature + IHDR dimensions + IEND trailer
        byte[] sig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        Assert.Equal(sig, png[..8]);
        Assert.Equal(128u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16, 4)));
        Assert.Equal(96u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20, 4)));
        Assert.Equal((byte)'I', png[^8]);
        Assert.Equal((byte)'E', png[^7]);
        Assert.Equal((byte)'N', png[^6]);
        Assert.Equal((byte)'D', png[^5]);
    }

    [Fact]
    public void GradientMeshMath_RendersBitmapAndPeriodicOrbits()
    {
        GradientMeshMath.EvaluateOrbit(0, 0.0, 1.0, out double x0, out double y0, out double s0);
        GradientMeshMath.EvaluateOrbit(0, 1.0, 1.0, out double x1, out double y1, out double s1);
        Assert.Equal(x0, x1, 6);
        Assert.Equal(y0, y1, 6);
        Assert.Equal(s0, s1, 6);

        var pts = GradientMeshDefaults.CreateDefaultPoints()
            .Select(p => GradientMeshRenderPoint.Create(p.X, p.Y, p.Spread, 1.0, p.Color))
            .ToArray();
        using var bmp = new Bitmap(new PixelSize(64, 48), PixelFormat.Rgba8888);
        GradientMeshMath.RenderToBitmap(bmp, GradientMeshDefaults.DefaultBaseColor, pts, grain: 0.2f);
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.Black) > 2500);
    }

    [Fact]
    public void GradientMesh_HeadlessRenderEditorAndBackgroundModesAndActions()
    {
        using var host = new Track3Host();
        GradientMeshValue? lastSnapshot = null;
        string? exportedCss = null;

        var mesh = new GradientMesh.GradientMesh
        {
            Mode = GradientMeshMode.Editor,
            Width = 360f,
            Height = 220f,
            OnChanged = v => lastSnapshot = v,
            OnExported = (_, css, _) => exportedCss = css,
        };
        host.Mount(mesh);

        Assert.NotNull(host.FindBySlot("arc-gradient-mesh"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 5000);

        int beforeCount = mesh.GetSnapshot().Points.Count;
        Assert.True(mesh.AddPoint(0.5, 0.5));
        Assert.Equal(beforeCount + 1, mesh.GetSnapshot().Points.Count);
        Assert.True(mesh.RemovePoint(0));
        Assert.Equal(beforeCount, mesh.GetSnapshot().Points.Count);

        mesh.Randomize(new Random(42));
        Assert.NotNull(lastSnapshot);

        var exportBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Export CSS").First();
        host.Click(exportBtn);
        Assert.NotNull(exportedCss);
        Assert.Contains(".gradient-mesh", exportedCss!, StringComparison.Ordinal);

        // Background mode renders clean without chrome or buttons
        host.Mount(new GradientMesh.GradientMesh
        {
            Mode = GradientMeshMode.Background,
            Width = 320f,
            Height = 180f,
        });
        Assert.Empty(host.FindAll(e => e.Tag == "button"));
        using var bgBmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bgBmp, Color.White) > 5000);
    }
}
