using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

[CollectionDefinition("SpecialTheme", DisableParallelization = true)]
public sealed class SpecialThemeCollectionDefinition;

/// <summary>
/// Headless instantiation, mount, animation-tick, and SoftwareRenderBackend rasterization verification
/// for all 70 components in <c>AwA.Arc.Special</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed class SpecialAllRenderTests
{
    public static IEnumerable<object[]> AllSpecialComponents()
    {
        // AudioVideo (3)
        yield return ["NowPlaying", "arc-now-playing", new Func<Node>(() => new NowPlaying())];
        yield return ["VoiceOrb", "arc-voice-orb", new Func<Node>(() => new VoiceOrb())];
        yield return ["VoiceRecorder", "arc-voice-recorder", new Func<Node>(() => new VoiceRecorder())];

        // Cursor (6)
        yield return ["CursorTrailDraw", "arc-cursor-trail-draw", new Func<Node>(() => new CursorTrailDraw())];
        yield return ["DotGrid", "arc-dot-grid", new Func<Node>(() => new DotGrid())];
        yield return ["GestureOnboarding", "arc-gesture-onboarding", new Func<Node>(() => new GestureOnboarding())];
        yield return ["GravityWell", "arc-gravity-well", new Func<Node>(() => new GravityWell())];
        yield return ["ImageTrail", "arc-image-trail", new Func<Node>(() => new ImageTrail())];
        yield return ["InkFluid", "arc-ink-fluid", new Func<Node>(() => new InkFluid())];

        // Data (4)
        yield return ["ActivityRings", "arc-activity-rings", new Func<Node>(() => new ActivityRings())];
        yield return ["BookingPill", "arc-booking-pill", new Func<Node>(() => new BookingPill())];
        yield return ["DateReel", "arc-date-reel", new Func<Node>(() => new DateReel())];
        yield return ["TimeDial", "arc-time-dial", new Func<Node>(() => new TimeDial())];

        // DocksTabs (8)
        yield return ["ActionMorph", "arc-action-morph", new Func<Node>(() => new ActionMorph())];
        yield return ["GooeyMenu", "arc-gooey-menu", new Func<Node>(() => new GooeyMenu())];
        yield return ["LiquidTabBar", "arc-liquid-tab-bar", new Func<Node>(() => new LiquidTabBar())];
        yield return ["MagnifyDock", "arc-magnify-dock", new Func<Node>(() => new MagnifyDock())];
        yield return ["MorphNav", "arc-morph-nav", new Func<Node>(() => new MorphNav())];
        yield return ["OrbitMenu", "arc-orbit-menu", new Func<Node>(() => new OrbitMenu())];
        yield return ["ShareSheet", "arc-share-sheet", new Func<Node>(() => new ShareSheet())];
        yield return ["ToolDock", "arc-tool-dock", new Func<Node>(() => new ToolDock())];

        // Galleries (6)
        yield return ["CoverFlow", "arc-cover-flow", new Func<Node>(() => new CoverFlow())];
        yield return ["FolderStack", "arc-folder-stack", new Func<Node>(() => new FolderStack())];
        yield return ["InfiniteMoodboard", "arc-infinite-moodboard", new Func<Node>(() => new InfiniteMoodboard())];
        yield return ["LightboxGallery", "arc-lightbox-gallery", new Func<Node>(() => new LightboxGallery())];
        yield return ["PhotoGrid", "arc-photo-grid", new Func<Node>(() => new PhotoGrid())];
        yield return ["ProductGallery", "arc-product-gallery", new Func<Node>(() => new ProductGallery())];

        // Glass (4)
        yield return ["GlassCard", "arc-glass-card", new Func<Node>(() => new GlassCard())];
        yield return ["GlassMenu", "arc-glass-menu", new Func<Node>(() => new GlassMenu())];
        yield return ["GlassSegmented", "arc-glass-segmented", new Func<Node>(() => new GlassSegmented())];
        yield return ["GlassTabBar", "arc-glass-tab-bar", new Func<Node>(() => new GlassTabBar())];

        // Illustrations (8)
        yield return ["AgentLoop", "arc-agent-loop", new Func<Node>(() => new AgentLoop())];
        yield return ["BranchGraph", "arc-branch-graph", new Func<Node>(() => new BranchGraph())];
        yield return ["DnsResolution", "arc-dns-resolution", new Func<Node>(() => new DnsResolution())];
        yield return ["MixtureOfExperts", "arc-mixture-of-experts", new Func<Node>(() => new MixtureOfExperts())];
        yield return ["ModelTraining", "arc-model-training", new Func<Node>(() => new ModelTraining())];
        yield return ["PromptCache", "arc-prompt-cache", new Func<Node>(() => new PromptCache())];
        yield return ["ReasoningTree", "arc-reasoning-tree", new Func<Node>(() => new ReasoningTree())];
        yield return ["SpeculativeDecoding", "arc-speculative-decoding", new Func<Node>(() => new SpeculativeDecoding())];

        // Loaders (11)
        yield return ["ArmingSwitch", "arc-arming-switch", new Func<Node>(() => new ArmingSwitch())];
        yield return ["BlackHole", "arc-black-hole", new Func<Node>(() => new BlackHole())];
        yield return ["CelebrateButton", "arc-celebrate-button", new Func<Node>(() => new CelebrateButton())];
        yield return ["ChargeSession", "arc-charge-session", new Func<Node>(() => new ChargeSession())];
        yield return ["DotMatrixLoader", "arc-dot-matrix-loader", new Func<Node>(() => new DotMatrixLoader())];
        yield return ["FeedbackMorph", "arc-feedback-morph", new Func<Node>(() => new FeedbackMorph())];
        yield return ["MorphLoader", "arc-morph-loader", new Func<Node>(() => new MorphLoader())];
        yield return ["PadlockToggle", "arc-padlock-toggle", new Func<Node>(() => new PadlockToggle())];
        yield return ["SkeletonMorph", "arc-skeleton-morph", new Func<Node>(() => new SkeletonMorph())];
        yield return ["SlideToConfirm", "arc-slide-to-confirm", new Func<Node>(() => new SlideToConfirm())];
        yield return ["StretchRefresh", "arc-stretch-refresh", new Func<Node>(() => new StretchRefresh())];

        // Messages / Navigation / Overlays / Sliders (4)
        yield return ["UndoToast", "arc-undo-toast", new Func<Node>(() => new UndoToast())];
        yield return ["TocProgress", "arc-toc-progress", new Func<Node>(() => new TocProgress())];
        yield return ["ConfirmPopover", "arc-confirm-popover", new Func<Node>(() => new ConfirmPopover())];
        yield return ["WindowRange", "arc-window-range", new Func<Node>(() => new WindowRange())];

        // Playful (6)
        yield return ["OrbitLogos", "arc-orbit-logos", new Func<Node>(() => new OrbitLogos())];
        yield return ["PageCurl", "arc-page-curl", new Func<Node>(() => new PageCurl())];
        yield return ["PrizeWheel", "arc-prize-wheel", new Func<Node>(() => new PrizeWheel())];
        yield return ["SpoilerDust", "arc-spoiler-dust", new Func<Node>(() => new SpoilerDust())];
        yield return ["StickerPeel", "arc-sticker-peel", new Func<Node>(() => new StickerPeel())];
        yield return ["TicketTear", "arc-ticket-tear", new Func<Node>(() => new TicketTear())];

        // Surfaces (6)
        yield return ["CardToArticle", "arc-card-to-article", new Func<Node>(() => new CardToArticle())];
        yield return ["ControlCenter", "arc-control-center", new Func<Node>(() => new ControlCenter())];
        yield return ["HoloCard", "arc-holo-card", new Func<Node>(() => new HoloCard())];
        yield return ["LinkUnfurl", "arc-link-unfurl", new Func<Node>(() => new LinkUnfurl())];
        yield return ["SheetStack", "arc-sheet-stack", new Func<Node>(() => new SheetStack())];
        yield return ["WalletStack", "arc-wallet-stack", new Func<Node>(() => new WalletStack())];

        // Type (4)
        yield return ["CodeMagicMove", "arc-code-magic-move", new Func<Node>(() => new CodeMagicMove())];
        yield return ["KeycapKeyboard", "arc-keycap-keyboard", new Func<Node>(() => new KeycapKeyboard())];
        yield return ["SandText", "arc-sand-text", new Func<Node>(() => new SandText())];
        yield return ["TypewriterTerminal", "arc-typewriter-terminal", new Func<Node>(() => new TypewriterTerminal())];
    }

    [Fact]
    public void CatalogCount_CoversAll70SpecialComponents()
    {
        Assert.Equal(70, AllSpecialComponents().Count());
    }

    [Theory]
    [MemberData(nameof(AllSpecialComponents))]
    public void SpecialComponent_MountsTicksAndSoftwareRendersCleanly(string name, string expectedSlot, Func<Node> factory)
    {
        using var host = new SpecialTestHost(width: 960f, height: 720f);
        host.Mount(new Div
        {
            Class = "p-6 flex items-start justify-center bg-background",
            Children = [factory()],
        });

        var slotEl = host.FindBySlot(expectedSlot);
        Assert.True(slotEl is not null, $"{name}: expected root element with data-slot='{expectedSlot}'.");

        host.AdvanceClock(240);
        using var bmp = host.RenderBitmap(Color.White);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(painted > 50, $"{name}: expected visible software-rendered pixels, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }
}
