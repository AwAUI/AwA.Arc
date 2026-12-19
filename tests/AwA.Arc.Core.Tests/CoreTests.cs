using AwA.Arc;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwA.Arc.Primitives;
using AwA.Arc.Themes.Corners;
using AwAUI;

namespace AwA.Arc.Core.Tests;

public class CoreTests
{
    [Fact]
    public void Oklch_RoundTrips_PrimaryColors()
    {
        var violet = Color.Parse("#7747FF");
        var (l, c, h) = Oklch.FromColor(violet);
        var back = Oklch.ToColor(l, c, h);
        Assert.InRange(Math.Abs(violet.R - back.R), 0, 0.02);
        Assert.InRange(Math.Abs(violet.G - back.G), 0, 0.02);
        Assert.InRange(Math.Abs(violet.B - back.B), 0, 0.02);
    }

    [Theory]
    [InlineData(ArcAccentPreset.Neutral, "neutral")]
    [InlineData(ArcAccentPreset.Violet, "violet")]
    [InlineData(ArcAccentPreset.Blue, "blue")]
    [InlineData(ArcAccentPreset.Green, "green")]
    [InlineData(ArcAccentPreset.Amber, "amber")]
    [InlineData(ArcAccentPreset.Orange, "orange")]
    [InlineData(ArcAccentPreset.Coral, "coral")]
    [InlineData(ArcAccentPreset.Rose, "rose")]
    public void ArcPalette_Resolves_AllEightPresets_LightAndDark(ArcAccentPreset preset, string expectedName)
    {
        var light = ArcPalette.Resolve(preset, isDark: false);
        var dark = ArcPalette.Resolve(preset, isDark: true);

        Assert.Equal(expectedName, light.Preset);
        Assert.Equal(expectedName, dark.Preset);
        Assert.NotEqual(light.Accent, dark.Accent);
        Assert.True(light.Accent.A > 0.99f);
        Assert.True(light.AccentSubtle.A < 0.3f);
    }

    [Fact]
    public void ArcPalette_DerivesCustomSeed_InOklch()
    {
        var teal = Color.Parse("#14B8A6");
        var light = ArcPalette.Resolve(teal, isDark: false);
        var dark = ArcPalette.Resolve(teal, isDark: true);

        Assert.Equal("custom", light.Preset);
        Assert.Equal("custom", dark.Preset);
        Assert.Equal(teal, light.Accent);
        Assert.True(Oklch.Contrast(light.AccentForeground, light.Accent) >= 4.5
            || light.AccentForeground != Color.White);
    }

    [Fact]
    public void ArcDesignTokens_Respects_Dark_Compact_And_Corners()
    {
        var state = new ArcThemeBuilder()
            .Dark()
            .Accent(ArcAccentPreset.Violet)
            .Compact()
            .SquareCorners()
            .Motion(ArcMotionLevel.Reduced)
            .Build();

        var tokens = state.ResolveTokens();
        Assert.True(tokens.IsDark);
        Assert.Equal(ArcDensity.Compact, tokens.Density);
        Assert.Equal(ArcMotionLevel.Reduced, tokens.MotionLevel);
        Assert.Equal(34, tokens.ControlSizeMD);
        Assert.Equal(0, tokens.RadiusControl);
        Assert.Equal(0, tokens.RadiusPill);

        var vars = tokens.ToCssVariables();
        Assert.Equal("#141414", vars["--arc-background"]);
        Assert.Equal("#a78bff", vars["--arc-accent"]);
        Assert.Equal("0px", vars["--arc-radius-control"]);
    }

    [Fact]
    public void ArcCornerStyle_Half_ScalesControlButKeepsPill()
    {
        var state = new ArcThemeBuilder().HalfCorners().Build();
        var tokens = state.ResolveTokens();
        Assert.Equal(9, tokens.RadiusControl);
        Assert.Equal(13, tokens.RadiusPanel);
        Assert.Equal(9999, tokens.RadiusPill);
    }

    [Fact]
    public void SpringSolver_SettlesToTarget_AndBakesCssLinear()
    {
        var snappy = ArcMotionPresets.Snappy;
        var settle = snappy.EstimateSettle();
        Assert.True(settle.TotalSeconds is > 0.1 and < 2.0);

        var (dxEnd, _) = SpringSolver.Evaluate(snappy, -1, 0, settle.TotalSeconds + 0.5);
        Assert.True(Math.Abs(dxEnd) < 0.01);

        var css = snappy.ToCssLinear(12);
        Assert.StartsWith("linear(0,", css);
        Assert.EndsWith(", 1)", css);
    }

    [Fact]
    public void RubberBand_IsMonotonicAndInvertible()
    {
        double stretched = RubberBand.Apply(80, 200);
        Assert.True(stretched is > 0 and < 80);
        double inverted = RubberBand.Invert(stretched, 200);
        Assert.InRange(Math.Abs(inverted - 80), 0, 0.01);
    }

    [Fact]
    public void MomentumProjector_FlickMovesToNextSnapPoint()
    {
        ReadOnlySpan<double> snaps = [0, 300, 600];
        var options = SnapProjection.Linear(TimeSpan.FromSeconds(0.2), fromIndex: 0, flickVelocity: 320);
        int idx = MomentumProjector.SelectSnapPoint(snaps, position: 40, velocity: 500, options);
        Assert.Equal(1, idx);
    }

    [Fact]
    public void ArcFormatting_FormatsCompactAndBytes()
    {
        Assert.Equal("1.5K", ArcFormatting.Compact(1500, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("2.3M", ArcFormatting.Compact(2_300_000, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("512 B", ArcFormatting.Bytes(512));
        Assert.Equal("2 KB", ArcFormatting.Bytes(2048));
        Assert.Equal("1.5 MB", ArcFormatting.Bytes((long)(1.5 * 1024 * 1024)));
    }

    [Fact]
    public void WordDiff_ComputesAccurateSegments()
    {
        var diff = WordDiff.Compute("Hello world from Arc", "Hello fast world from AwA.Arc");
        Assert.True(diff.HasChanges);
        Assert.True(diff.InsertedWords >= 2);
        var reconstructedOld = string.Concat(diff.Segments.Where(s => s.Kind != WordDiffKind.Insert).Select(s => s.Text));
        var reconstructedNew = string.Concat(diff.Segments.Where(s => s.Kind != WordDiffKind.Delete).Select(s => s.Text));
        Assert.Equal("Hello world from Arc", reconstructedOld);
        Assert.Equal("Hello fast world from AwA.Arc", reconstructedNew);
    }

    [Fact]
    public void WordPacer_StreamsWholeWordsWithoutSplitting()
    {
        var pacer = new WordPacer();
        pacer.Push("Hello ");
        pacer.Push("Arc ");
        pacer.Push("world");
        pacer.Complete();

        var output = new List<string>();
        var now = TimeSpan.Zero;
        while (!pacer.IsFinished)
        {
            var chunk = pacer.Tick(now);
            if (chunk is not null) output.Add(chunk);
            now += TimeSpan.FromMilliseconds(50);
        }
        Assert.Equal("Hello Arc world", string.Concat(output));
    }

    [Fact]
    public void ArcIcons_ParsesLucideSvgDocuments()
    {
        Assert.NotNull(ArcIcons.Check);
        Assert.NotNull(ArcIcons.Sun);
        Assert.NotNull(ArcIcons.Moon);
        Assert.NotNull(ArcIcons.Search);
        Assert.NotNull(ArcIcons.Sparkles);
        Assert.Same(ArcIcons.Check, ArcIcons.Check);
    }

    [Fact]
    public void ArcTheme_Register_DeclaresAppTheme()
    {
        ArcTheme.Register();
        Assert.Equal(ArcTheme.ThemeName, AwAUI.UI.AppTheme.Current);
    }
}
