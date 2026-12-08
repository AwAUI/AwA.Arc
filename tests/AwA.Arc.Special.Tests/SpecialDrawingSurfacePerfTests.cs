using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

/// <summary>
/// Verifies zero-DOM-rebuild <see cref="DrawingSurfaceElement"/> animation across flagship and migrated
/// <c>AwA.Arc.Special</c> components, plus dark/light optical fidelity for the Glass and signature effects.
/// </summary>
[Collection("SpecialTheme")]
public sealed class SpecialDrawingSurfacePerfTests
{
    public static TheoryData<string, Func<Node>> MigratedAnimatedComponents => new()
    {
        { "BlackHole", static () => new BlackHole() },
        { "GlassCard", static () => new GlassCard() },
        { "GlassTabBar", static () => new GlassTabBar() },
        { "GlassSegmented", static () => new GlassSegmented() },
        { "GlassMenu", static () => new GlassMenu() },
        { "HoloCard", static () => new HoloCard() },
        { "CoverFlow", static () => new CoverFlow() },
        { "MagnifyDock", static () => new MagnifyDock() },
        { "VoiceOrb", static () => new VoiceOrb() },
        { "VoiceRecorder", static () => new VoiceRecorder() },
        { "NowPlaying", static () => new NowPlaying() },
        { "GravityWell", static () => new GravityWell() },
        { "InkFluid", static () => new InkFluid() },
        { "DotGrid", static () => new DotGrid() },
        { "ImageTrail", static () => new ImageTrail() },
        { "GestureOnboarding", static () => new GestureOnboarding() },
        { "ActivityRings", static () => new ActivityRings() },
        { "AgentLoop", static () => new AgentLoop() },
        { "MixtureOfExperts", static () => new MixtureOfExperts() },
        { "SpeculativeDecoding", static () => new SpeculativeDecoding() },
        { "BranchGraph", static () => new BranchGraph() },
        { "DnsResolution", static () => new DnsResolution() },
        { "ModelTraining", static () => new ModelTraining() },
        { "PromptCache", static () => new PromptCache() },
        { "ReasoningTree", static () => new ReasoningTree() },
        { "ChargeSession", static () => new ChargeSession() },
        { "PadlockToggle", static () => new PadlockToggle() },
        { "SkeletonMorph", static () => new SkeletonMorph() },
        { "SlideToConfirm", static () => new SlideToConfirm() },
        { "ArmingSwitch", static () => new ArmingSwitch() },
        { "CelebrateButton", static () => new CelebrateButton() },
        { "UndoToast", static () => new UndoToast() },
        { "TocProgress", static () => new TocProgress() },
        { "WindowRange", static () => new WindowRange() },
        { "SandText", static () => new SandText() },
        { "OrbitLogos", static () => new OrbitLogos() },
        { "PageCurl", static () => new PageCurl() },
        { "PrizeWheel", static () => new PrizeWheel() },
        { "SpoilerDust", static () => new SpoilerDust() },
        { "TicketTear", static () => new TicketTear() },
        { "GooeyMenu", static () => new GooeyMenu() },
        { "LiquidTabBar", static () => new LiquidTabBar() },
        { "OrbitMenu", static () => new OrbitMenu() },
        { "ToolDock", static () => new ToolDock() },
        { "FolderStack", static () => new FolderStack() },
        { "InfiniteMoodboard", static () => new InfiniteMoodboard() },
    };

    [Theory]
    [MemberData(nameof(MigratedAnimatedComponents))]
    public void MigratedComponent_MountsDrawingSurface_AndRetainsElementAcrossFrames(string name, Func<Node> factory)
    {
        using var host = new SpecialTestHost(width: 960f, height: 760f);
        host.Mount(factory());

        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.True(surfacesBefore.Count > 0, $"Expected {name} to mount at least one DrawingSurfaceElement.");

        for (int i = 0; i < 12; i++)
        {
            host.AdvanceClock(24);
        }

        var surfacesAfter = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(surfacesBefore.Count, surfacesAfter.Count);
        for (int i = 0; i < surfacesBefore.Count; i++)
        {
            Assert.Same(surfacesBefore[i], surfacesAfter[i]);
        }

        using var bmp = host.RenderBitmap();
        int painted = SpecialTestHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 50, $"Expected {name} to paint visible pixels, painted={painted}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void BlackHole_SwallowAndRelease_AnimatesViaDrawingSurfaceWithoutDiagnostics()
    {
        using var host = new SpecialTestHost(width: 960f, height: 800f);
        int swallowedCount = 0;
        int restoredCount = 0;
        host.Mount(new BlackHole
        {
            OnSwallowed = items => swallowedCount += items.Count,
            OnRestored = items => restoredCount += items.Count,
        });

        var items = host.FindAllBySlot("arc-black-hole-item");
        Assert.NotEmpty(items);
        host.Click(items[0]);
        host.Click(host.FindBySlot("arc-black-hole-swallow")!);

        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(48);
        }

        Assert.True(swallowedCount >= 1);
        var releaseBtn = host.FindBySlot("arc-black-hole-release");
        Assert.NotNull(releaseBtn);
        host.Click(releaseBtn!);
        for (int i = 0; i < 36; i++)
        {
            host.AdvanceClock(48);
        }
        Assert.True(restoredCount >= 1);

        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void StretchRefresh_RefreshingWell_UsesDrawingSurfaceWithoutDiagnostics()
    {
        using var host = new SpecialTestHost(width: 960f, height: 760f);
        host.Mount(new StretchRefresh());

        var refreshBtn = host.FindBySlot("arc-stretch-refresh-trigger");
        Assert.NotNull(refreshBtn);
        host.Click(refreshBtn!);
        host.AdvanceClock(48);

        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.NotEmpty(surfaces);

        for (int i = 0; i < 10; i++)
        {
            host.AdvanceClock(24);
        }

        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 100);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void GlassSuite_RendersInLightAndDarkModes_WithPointerSheen(ArcAppearance appearance)
    {
        using var host = new SpecialTestHost(width: 960f, height: 960f);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

        host.Mount(new Div
        {
            Class = "flex flex-col gap-5 p-6",
            Style = "background: linear-gradient(135deg, #162244, #174c6e, #85355a);",
            Children =
            [
                new GlassCard { Title = "Evening Swim", Subtitle = "18°C sea glass water" },
                new GlassSegmented(),
                new GlassTabBar(),
                new GlassMenu(),
            ],
        });

        var card = host.FindBySlot("arc-glass-card")!;
        var rect = card.GetBoundingClientRect();
        host.MoveTo(new Point(rect.Left + rect.Width * 0.25f, rect.Top + rect.Height * 0.3f));
        host.AdvanceClock(64);
        host.MoveTo(new Point(rect.Left + rect.Width * 0.78f, rect.Top + rect.Height * 0.65f));
        host.AdvanceClock(120);

        using var bmp = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 1000);
        Assert.Empty(host.Diagnostics);
    }
}
