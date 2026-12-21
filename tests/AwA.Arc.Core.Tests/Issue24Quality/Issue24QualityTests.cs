using System;
using System.IO;
using AwA.Arc;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Core.Tests.Issue24Quality;

public sealed class Issue24QualityTests
{
    private static string RepoRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AwA.Arc.slnx")))
            {
                dir = dir.Parent;
            }
            return dir?.FullName ?? throw new InvalidOperationException("Could not locate repository root.");
        }
    }

    private static string GoldensDir => Path.Combine(RepoRoot, "tests", "AwA.Arc.Core.Tests", "Issue24Quality", "Goldens");

    [Fact]
    public void HighContrastTokens_MeetWcgAaaContrast_ForLightAndDark()
    {
        foreach (ArcAccentPreset preset in Enum.GetValues<ArcAccentPreset>())
        {
            var lightHc = new ArcThemeBuilder()
                .Light()
                .Accent(preset)
                .HighContrast()
                .Build()
                .ResolveTokens();
            Assert.True(lightHc.IsHighContrast);
            Assert.True(Oklch.Contrast(lightHc.Foreground, lightHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(lightHc.TextSecondary, lightHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(lightHc.Border, lightHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(lightHc.Accent, lightHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(lightHc.Success, lightHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(lightHc.Warning, lightHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(lightHc.Danger, lightHc.Background) >= 7.0);

            var darkHc = new ArcThemeBuilder()
                .Dark()
                .Accent(preset)
                .HighContrast()
                .Build()
                .ResolveTokens();
            Assert.True(darkHc.IsHighContrast);
            Assert.True(Oklch.Contrast(darkHc.Foreground, darkHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(darkHc.TextSecondary, darkHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(darkHc.Border, darkHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(darkHc.Accent, darkHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(darkHc.Success, darkHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(darkHc.Warning, darkHc.Background) >= 7.0);
            Assert.True(Oklch.Contrast(darkHc.Danger, darkHc.Background) >= 7.0);
        }
    }

    [Fact]
    public void ArcThemeManager_AppliesAndClears_ContrastAndDirectionAttributes()
    {
        var el = new Element("div");

        var rtlHigh = new ArcThemeBuilder()
            .Dark()
            .HighContrast()
            .Direction(ArcTextDirection.Rtl)
            .Build();
        ArcThemeManager.ApplyToElement(el, rtlHigh);
        Assert.Equal("dark", el.GetAttribute("data-arc-theme"));
        Assert.Equal("high", el.GetAttribute("data-arc-contrast"));
        Assert.Equal("rtl", el.GetAttribute("dir"));

        var ltrStandard = new ArcThemeBuilder()
            .Light()
            .Contrast(ArcContrastMode.Standard)
            .Direction(ArcTextDirection.Ltr)
            .Build();
        ArcThemeManager.ApplyToElement(el, ltrStandard);
        Assert.Equal("light", el.GetAttribute("data-arc-theme"));
        Assert.Null(el.GetAttribute("data-arc-contrast"));
        Assert.Equal("ltr", el.GetAttribute("dir"));

        var autoState = new ArcThemeBuilder().Direction(ArcTextDirection.Auto).Build();
        ArcThemeManager.ApplyToElement(el, autoState);
        Assert.Null(el.GetAttribute("dir"));

        Assert.Equal(ArcAppearance.Dark, ArcDesignTokens.ResolveAppearanceForColorScheme(prefersDark: true));
        Assert.Equal(ArcAppearance.Light, ArcDesignTokens.ResolveAppearanceForColorScheme(prefersDark: false));
        Assert.Equal(ArcContrastMode.High, ArcDesignTokens.ResolveContrastForPreference(prefersMoreContrast: true));
        Assert.Equal(ArcContrastMode.Standard, ArcDesignTokens.ResolveContrastForPreference(prefersMoreContrast: false));
    }

    [Fact]
    public void ArcPlatformShortcuts_UnifiesPrimaryModifierDetectionAndLabels()
    {
        Assert.Equal(KeyModifiers.Meta, ArcPlatformShortcuts.PrimaryModifier(isApple: true));
        Assert.Equal(KeyModifiers.Control, ArcPlatformShortcuts.PrimaryModifier(isApple: false));
        Assert.True(ArcPlatformShortcuts.HasPrimaryModifier(KeyModifiers.Meta, isApple: true));
        Assert.False(ArcPlatformShortcuts.HasPrimaryModifier(KeyModifiers.Control, isApple: true));
        Assert.True(ArcPlatformShortcuts.HasPrimaryModifier(KeyModifiers.Control, isApple: false));
        Assert.False(ArcPlatformShortcuts.HasPrimaryModifier(KeyModifiers.Meta, isApple: false));
        Assert.Equal("⌘", ArcPlatformShortcuts.PrimaryModifierLabel(isApple: true));
        Assert.Equal("Ctrl", ArcPlatformShortcuts.PrimaryModifierLabel(isApple: false));
        Assert.Equal("Command", ArcPlatformShortcuts.PrimaryModifierAccessibleName(isApple: true));
        Assert.Equal("Control", ArcPlatformShortcuts.PrimaryModifierAccessibleName(isApple: false));
        Assert.Equal("⇧⌘K", ArcPlatformShortcuts.FormatPrimaryShortcut("K", shift: true, isApple: true));
        Assert.Equal("Ctrl+Shift+K", ArcPlatformShortcuts.FormatPrimaryShortcut("K", shift: true, isApple: false));
    }

    [Fact]
    public void ArcCss_ContainsHighContrast_ForcedColors_ScopedDarkMedia_AndRtlRules()
    {
        string cssPath = Path.Combine(RepoRoot, "src", "AwA.Arc.Primitives", "Styles", "arc.css");
        string css = File.ReadAllText(cssPath);

        Assert.Contains("[data-arc-contrast=high]", css, StringComparison.Ordinal);
        Assert.Contains("@media (prefers-contrast: more)", css, StringComparison.Ordinal);
        Assert.Contains("@media (forced-colors: active)", css, StringComparison.Ordinal);
        Assert.Contains("@media (prefers-color-scheme: dark)", css, StringComparison.Ordinal);
        Assert.Contains(":root:not([data-arc-theme=light])", css, StringComparison.Ordinal);
        Assert.Contains("[dir=\"rtl\"]", css, StringComparison.Ordinal);
    }

    [Fact]
    public void GoldenImageAssert_RoundTripsPng_ChecksTolerance_AndSupportsRegeneration()
    {
        var expected = new GoldenPixelBuffer(8, 4);
        expected.FillRect(0, 0, 8, 4, Color.Parse("#102030"));
        expected.SetPixel(3, 2, 200, 100, 50, 255);

        byte[] png = GoldenImageAssert.EncodePng(expected);
        var decoded = GoldenImageAssert.DecodePng(png);
        Assert.True(GoldenImageAssert.Compare(decoded, expected).Passed);

        var slightlyOff = new GoldenPixelBuffer(8, 4, (byte[])expected.Rgba.Clone());
        slightlyOff.SetPixel(3, 2, 203, 100, 50, 255);
        Assert.False(GoldenImageAssert.Compare(slightlyOff, expected, perChannelTolerance: 0).Passed);
        Assert.True(GoldenImageAssert.Compare(slightlyOff, expected, perChannelTolerance: 3).Passed);
        Assert.True(GoldenImageAssert.Compare(slightlyOff, expected, perChannelTolerance: 0, maxDiffRatio: 1.0 / 32.0).Passed);

        string tempPath = Path.Combine(Path.GetTempPath(), $"arc-golden-test-{Guid.NewGuid():N}.png");
        try
        {
            GoldenImageAssert.AssertMatchesGolden(expected, tempPath, updateGoldensOverride: true);
            GoldenImageAssert.AssertMatchesGolden(decoded, tempPath, updateGoldensOverride: false);
            Assert.ThrowsAny<Exception>(() => GoldenImageAssert.AssertMatchesGolden(slightlyOff, tempPath, perChannelTolerance: 0, maxDiffRatio: 0.0, updateGoldensOverride: false));
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Theory]
    [InlineData("theme-light.png", false, false)]
    [InlineData("theme-dark.png", true, false)]
    [InlineData("theme-high-contrast-light.png", false, true)]
    [InlineData("theme-high-contrast-dark.png", true, true)]
    public void ThemeSwatches_MatchGoldenBaselines(string fileName, bool dark, bool highContrast)
    {
        var tokens = new ArcThemeBuilder()
            .Dark(dark)
            .HighContrast(highContrast)
            .Build()
            .ResolveTokens();
        var rendered = GoldenImageAssert.RenderThemeSwatch(tokens);
        GoldenImageAssert.AssertMatchesGolden(rendered, Path.Combine(GoldensDir, fileName));
    }
}
