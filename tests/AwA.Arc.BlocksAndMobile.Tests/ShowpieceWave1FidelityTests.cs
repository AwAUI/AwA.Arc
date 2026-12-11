using System;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class ShowpieceWave1FidelityTests
{
    [Fact]
    public void RevenueGlobe_LoadsNaturalEarthMask_OrbitsWithZeroDomRebuilds_And_HasZeroIdleTimers()
    {
        // 1. Embedded Natural Earth 1:110m Fibonacci lattice loads real land & ocean dots
        var land = RevenueGlobeLand.Default;
        Assert.True(land.LandCount > 2500, $"Expected >2500 Natural Earth land dots, got {land.LandCount}");
        Assert.True(land.OceanCount > 1200, $"Expected >1200 ocean dots, got {land.OceanCount}");

        using var host = new BlocksAndMobileHost(width: 960f, height: 640f);
        RevenueGlobe? globe = null;

        host.Mount(new RevenueGlobe
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = g => globe = g,
        });

        Assert.NotNull(globe);
        Assert.False(globe!.IsAnimationLoopActive);

        // 2. Idle check: 0 ticks when paused & camera at rest
        int idleTicks = globe.FrameTickCount;
        for (int i = 0; i < 15; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, globe.FrameTickCount);

        // 3. Select city -> camera smoothly flies to city + launches payment arc with 0 DOM rebuilds during 45 frames
        globe.SelectCity("Tokyo");
        host.Frame();
        Assert.Equal("Tokyo", globe.ActiveCity);
        Assert.True(globe.IsAnimationLoopActive);

        int buildsAfterSelect = globe.BuildCount;
        int paintsBefore = globe.PaintCount;
        double lonBefore = globe.Engine.CameraLonDeg;

        for (int i = 0; i < 45; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.Equal(buildsAfterSelect, globe.BuildCount);
        Assert.True(globe.PaintCount > paintsBefore);
        Assert.NotEqual(lonBefore, globe.Engine.CameraLonDeg);

        // 4. Filter region & verify pixels render richly
        globe.SelectRegion("EMEA");
        host.Frame();
        Assert.Equal("EMEA", globe.ActiveRegion);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(CountNonWhite(bmp) > 4000);
    }

    [Fact]
    public void CustomerGalaxy_SpringMorphsClusters_WithZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 640f);
        CustomerGalaxy? galaxy = null;

        host.Mount(new CustomerGalaxy
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = g => galaxy = g,
        });

        Assert.NotNull(galaxy);
        Assert.False(galaxy!.IsAnimationLoopActive);

        // Switch from Galaxy -> By Health: triggers 60Hz spring morph with ZERO DOM rebuilds!
        galaxy.SetGroupMode("health");
        host.Frame();
        Assert.Equal("health", galaxy.ActiveGroupMode);
        Assert.True(galaxy.IsAnimationLoopActive);

        int buildsAfterSwitch = galaxy.BuildCount;
        int paintsBefore = galaxy.PaintCount;

        for (int i = 0; i < 45; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.Equal(buildsAfterSwitch, galaxy.BuildCount);
        Assert.True(galaxy.PaintCount > paintsBefore);

        // Settles cleanly -> zero idle timers!
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(galaxy.IsAnimationLoopActive);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(CountNonWhite(bmp) > 4000);
    }

    [Fact]
    public void ExplodedView_3DPerspectiveSpringExplode_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 640f);
        ExplodedView? view = null;

        host.Mount(new ExplodedView
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = v => view = v,
        });

        Assert.NotNull(view);
        Assert.False(view!.IsAnimationLoopActive);

        // Collapse to 0% -> 60Hz spring animation with ZERO DOM rebuilds!
        view.SetExplodePercent(0);
        host.Frame();
        Assert.Equal(0, view.ActiveExplodePercent);
        Assert.True(view.IsAnimationLoopActive);

        int buildsAfterCollapse = view.BuildCount;
        int paintsBefore = view.PaintCount;

        for (int i = 0; i < 40; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }

        Assert.Equal(buildsAfterCollapse, view.BuildCount);
        Assert.True(view.PaintCount > paintsBefore);

        // Settles cleanly -> zero idle timers!
        for (int i = 0; i < 60; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(view.IsAnimationLoopActive);

        // Selecting a layer while collapsed auto-expands to 75%
        view.SelectLayer("storage");
        host.Frame();
        Assert.Equal("storage", view.ActiveLayerId);
        Assert.Equal(75, view.ActiveExplodePercent);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(CountNonWhite(bmp) > 4000);
    }

    private static int CountNonWhite(Bitmap bmp)
    {
        int count = 0;
        for (int y = 0; y < bmp.Height; y += 2)
        {
            for (int x = 0; x < bmp.Width; x += 2)
            {
                var c = bmp.GetPixel(x, y);
                if (c.R < 245 || c.G < 245 || c.B < 245) count++;
            }
        }
        return count;
    }
}
