using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Graphics;

namespace AwA.Arc.Blocks;

/// <summary>A single key/value product specification shown in the 3-column specs row of <see cref="TurntableViewer"/>.</summary>
public sealed record TurntableSpec(string Label, string Value);

/// <summary>Product metadata displayed below the turntable stage in <see cref="TurntableViewer"/>.</summary>
public sealed record TurntableProduct(
    string Name,
    string Price,
    string Description,
    IReadOnlyList<TurntableSpec>? Specs = null);

/// <summary>
/// Light and dark frame URL sequences for a single material finish in <see cref="TurntableViewer"/>.
/// Optionally carries pre-decoded <see cref="Bitmap"/> frames for direct canvas blending.
/// </summary>
public sealed record TurntableFrameSet(IReadOnlyList<string> Light, IReadOnlyList<string> Dark)
{
    /// <summary>Optional pre-decoded light-theme frame bitmaps (blended directly on the stage when provided).</summary>
    public IReadOnlyList<Bitmap>? LightBitmaps { get; init; }

    /// <summary>Optional pre-decoded dark-theme frame bitmaps (blended directly on the stage when provided).</summary>
    public IReadOnlyList<Bitmap>? DarkBitmaps { get; init; }
}

/// <summary>
/// Light and dark swatch sample URLs for a material finish in <see cref="TurntableViewer"/>.
/// Optionally carries pre-decoded <see cref="Bitmap"/> swatch images.
/// </summary>
public sealed record TurntableSwatch(string Light, string Dark)
{
    /// <summary>Optional pre-decoded light-theme swatch bitmap.</summary>
    public Bitmap? LightBitmap { get; init; }

    /// <summary>Optional pre-decoded dark-theme swatch bitmap.</summary>
    public Bitmap? DarkBitmap { get; init; }
}

/// <summary>A selectable finish/material in <see cref="TurntableViewer"/>.</summary>
public sealed record TurntableMaterial(
    string Id,
    string Name,
    string Alt,
    TurntableFrameSet? Frames = null,
    TurntableSwatch? Swatch = null);

/// <summary>Built-in default Halden One product data and 48-frame URL helpers for <see cref="TurntableViewer"/>.</summary>
internal static class TurntableViewerDefaults
{
    internal const int DefaultFrameCount = 48;
    internal const string DefaultMediaBasePath = "/media/blender/turntable-viewer";

    internal static readonly TurntableProduct DefaultProduct = new(
        Name: "Halden One",
        Price: "$690",
        Description: "Two way speaker sealed in hand blown glass.",
        Specs:
        [
            new TurntableSpec("Output", "120 W"),
            new TurntableSpec("Height", "32 cm"),
            new TurntableSpec("Weight", "4.2 kg"),
        ]);

    internal static readonly TurntableMaterial[] DefaultMaterials =
    [
        new TurntableMaterial(
            Id: "frosted",
            Name: "Frosted",
            Alt: "Halden One speaker in frosted glass on a machined aluminium base, the drivers soft behind the glass",
            Frames: BuildFrameSet("frosted", DefaultMediaBasePath, DefaultFrameCount),
            Swatch: new TurntableSwatch(
                DefaultMediaBasePath + "/swatch-light-frosted.webp",
                DefaultMediaBasePath + "/swatch-dark-frosted.webp")),
        new TurntableMaterial(
            Id: "clear",
            Name: "Clear",
            Alt: "Halden One speaker in clear glass on a machined aluminium base, the internal drivers visible through the glass",
            Frames: BuildFrameSet("clear", DefaultMediaBasePath, DefaultFrameCount),
            Swatch: new TurntableSwatch(
                DefaultMediaBasePath + "/swatch-light-clear.webp",
                DefaultMediaBasePath + "/swatch-dark-clear.webp")),
        new TurntableMaterial(
            Id: "smoked",
            Name: "Smoked",
            Alt: "Halden One speaker in smoked glass on a machined aluminium base, tinted dark neutral glass",
            Frames: BuildFrameSet("smoked", DefaultMediaBasePath, DefaultFrameCount),
            Swatch: new TurntableSwatch(
                DefaultMediaBasePath + "/swatch-light-smoked.webp",
                DefaultMediaBasePath + "/swatch-dark-smoked.webp")),
    ];

    internal static TurntableFrameSet BuildFrameSet(string id, string basePath, int count = DefaultFrameCount)
    {
        string safeId = string.IsNullOrWhiteSpace(id) ? "default" : id.Trim();
        string trimmedBase = string.IsNullOrEmpty(basePath) ? "" : basePath.TrimEnd('/');
        string prefix = trimmedBase.Length > 0 ? trimmedBase + "/" : "";
        int frameCount = Math.Max(1, count);

        var light = new string[frameCount];
        var dark = new string[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            string idx = i.ToString("D2", CultureInfo.InvariantCulture);
            light[i] = string.Concat(prefix, "light-", safeId, "-", idx, ".webp");
            dark[i] = string.Concat(prefix, "dark-", safeId, "-", idx, ".webp");
        }

        return new TurntableFrameSet(light, dark);
    }

    internal static int ResolveFrameCount(TurntableMaterial material, bool isDark)
    {
        if (material.Frames is { } frames)
        {
            var bitmaps = isDark ? frames.DarkBitmaps : frames.LightBitmaps;
            if (bitmaps is { Count: > 0 }) return bitmaps.Count;
            var urls = isDark ? frames.Dark : frames.Light;
            if (urls is { Count: > 0 }) return urls.Count;
            var altUrls = isDark ? frames.Light : frames.Dark;
            if (altUrls is { Count: > 0 }) return altUrls.Count;
        }
        return DefaultFrameCount;
    }
}
