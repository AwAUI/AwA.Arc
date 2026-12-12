using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Fonts;

/// <summary>Silkscreen (400, 700) and VT323 (400) as the font collection <c>fonts:ArcPixel</c>; family names <c>"Silkscreen"</c> and <c>"VT323"</c>.</summary>
public sealed class ArcPixelFontCollection : EmbeddedArcFontCollection
{
    public const string CollectionKey = "fonts:ArcPixel";

    public ArcPixelFontCollection()
        : base(CollectionKey, [ArcPixelFonts.SilkscreenFamily, ArcPixelFonts.Vt323Family], ArcPixelFonts.Assets)
    {
    }
}

/// <summary>Embedded pixel fonts (Silkscreen, VT323, SIL OFL 1.1) for the AwA.Arc Pixel theme.</summary>
public static class ArcPixelFonts
{
    private static readonly Assembly s_assembly = typeof(ArcPixelFonts).Assembly;

    public const string SilkscreenFamily = ArcFonts.SilkscreenFamily;
    public const string Vt323Family = ArcFonts.Vt323Family;

    public const string SilkscreenLicenseResource = ArcFonts.SilkscreenLicenseResource;
    public const string Vt323LicenseResource = ArcFonts.Vt323LicenseResource;

    public const string PixelFontStack = ArcFonts.PixelFontStack;
    public const string PixelDisplayFontStack = ArcFonts.PixelDisplayFontStack;

    public static ArcFontAsset SilkscreenRegular { get; } = new(
        "AwA.Arc.Fonts.Assets.ArcPixel.Silkscreen-Regular.ttf",
        SilkscreenFamily,
        FontWeight.Normal,
        FontStyle.Normal,
        ArcPixelFontCollection.CollectionKey,
        SilkscreenLicenseResource,
        s_assembly);

    public static ArcFontAsset SilkscreenBold { get; } = new(
        "AwA.Arc.Fonts.Assets.ArcPixel.Silkscreen-Bold.ttf",
        SilkscreenFamily,
        FontWeight.Bold,
        FontStyle.Normal,
        ArcPixelFontCollection.CollectionKey,
        SilkscreenLicenseResource,
        s_assembly);

    public static ArcFontAsset Vt323Regular { get; } = new(
        "AwA.Arc.Fonts.Assets.ArcPixel.VT323-Regular.ttf",
        Vt323Family,
        FontWeight.Normal,
        FontStyle.Normal,
        ArcPixelFontCollection.CollectionKey,
        Vt323LicenseResource,
        s_assembly);

    public static IReadOnlyList<ArcFontAsset> Assets { get; } = [SilkscreenRegular, SilkscreenBold, Vt323Regular];

    public static ArcPixelFontCollection Pixel { get; } = new();

    /// <summary>Reads one of the embedded pixel font SIL OFL 1.1 license files.</summary>
    public static string ReadLicenseText(string resourceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceName);
        using var stream = s_assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Embedded license resource '{resourceName}' was not found in AwA.Arc.Fonts.Pixel.", resourceName);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public static string SilkscreenLicenseText => ReadLicenseText(SilkscreenLicenseResource);
    public static string Vt323LicenseText => ReadLicenseText(Vt323LicenseResource);
}

/// <summary>Idempotent AwAUI registration extensions for the optional <c>AwA.Arc.Fonts.Pixel</c> font bundle.</summary>
public static class ArcPixelFontRegistrationExtensions
{
    /// <summary>Registers the pixel fonts (Silkscreen, VT323) into <paramref name="fontManager"/> (idempotent per manager).</summary>
    public static FontManager UseArcPixelFonts(this FontManager fontManager)
    {
        ArgumentNullException.ThrowIfNull(fontManager);
        ArcFontRegistrationExtensions.RegisterOnce(fontManager, ArcPixelFonts.Pixel);
        return fontManager;
    }

    /// <summary>Registers the pixel fonts (Silkscreen, VT323) into <paramref name="collection"/> (idempotent per collection).</summary>
    public static FontCollection UseArcPixelFonts(this FontCollection collection)
    {
        ((FontManager)collection).UseArcPixelFonts();
        return collection;
    }

    /// <summary>Registers Geist, Geist Mono, and the pixel fonts (Silkscreen, VT323) into <paramref name="fontManager"/>.</summary>
    public static FontManager UseAllArcFonts(this FontManager fontManager)
    {
        ArgumentNullException.ThrowIfNull(fontManager);
        fontManager.UseArcFonts();
        fontManager.UseArcPixelFonts();
        return fontManager;
    }

    /// <summary>Registers Geist, Geist Mono, and the pixel fonts (Silkscreen, VT323) into <paramref name="collection"/>.</summary>
    public static FontCollection UseAllArcFonts(this FontCollection collection)
    {
        ((FontManager)collection).UseAllArcFonts();
        return collection;
    }

    /// <summary>Registers Silkscreen and VT323 into <paramref name="textEngine"/>'s <see cref="TextEngine.Fonts"/>.</summary>
    public static TextEngine UseArcPixelFonts(this TextEngine textEngine)
    {
        ArgumentNullException.ThrowIfNull(textEngine);
        textEngine.Fonts.UseArcPixelFonts();
        return textEngine;
    }

    /// <summary>Registers Silkscreen and VT323 into <paramref name="pipeline"/>'s text engine.</summary>
    public static RenderPipeline UseArcPixelFonts(this RenderPipeline pipeline)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        pipeline.TextEngine.UseArcPixelFonts();
        return pipeline;
    }

    /// <summary>Registers Silkscreen and VT323 into <paramref name="root"/>'s <see cref="UIRoot.TextEngine"/> if present.</summary>
    public static UIRoot UseArcPixelFonts(this UIRoot root)
    {
        ArgumentNullException.ThrowIfNull(root);
        root.TextEngine?.UseArcPixelFonts();
        return root;
    }

    /// <summary>Configures Arc theme CSS font stacks to prefer Silkscreen and VT323, optionally registering them into <paramref name="fontManager"/>.</summary>
    public static ArcThemeBuilder UseArcPixelFonts(this ArcThemeBuilder builder, FontManager? fontManager = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        fontManager?.UseArcPixelFonts();
        return builder
            .CssVariable("--arc-font-body", ArcFonts.PixelFontStack)
            .CssVariable("--arc-font-display", ArcFonts.PixelDisplayFontStack)
            .CssVariable("--arc-font-mono", ArcFonts.PixelFontStack);
    }

    /// <summary>Returns true if the pixel font collection (Silkscreen &amp; VT323) has been registered into <paramref name="fontManager"/>.</summary>
    public static bool HasArcPixelFonts(this FontManager fontManager)
    {
        ArgumentNullException.ThrowIfNull(fontManager);
        return ArcFontRegistrationExtensions.HasCollection(fontManager, ArcPixelFontCollection.CollectionKey);
    }
}
