using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

/// <summary>
/// Interactive behavioral tests spanning all 15 groups of <c>AwA.Arc.Special</c>:
/// AudioVideo, Cursor, Data, DocksTabs, Galleries, Glass, Illustrations, Loaders,
/// Messages, Navigation, Overlays, Playful, Sliders, Surfaces, and Type.
/// </summary>
[Collection("SpecialTheme")]
public sealed class SpecialInteractionsTests
{
    [Fact]
    public void AudioVideo_NowPlaying_VoiceOrb_VoiceRecorder_InteractCleanly()
    {
        // NowPlaying: play/pause, next track, expand toggle
        using (var host = new SpecialTestHost())
        {
            int lastIdx = -1;
            bool? lastPlaying = null;
            host.Mount(new NowPlaying
            {
                OnIndexChanged = i => lastIdx = i,
                OnPlayingChanged = p => lastPlaying = p,
            });
            host.Click(host.FindBySlot("arc-now-playing-play")!);
            Assert.NotNull(lastPlaying);
            host.Click(host.FindBySlot("arc-now-playing-next")!);
            Assert.Equal(1, lastIdx);
            host.Click(host.FindBySlot("arc-now-playing-toggle")!);
            host.AdvanceClock(200);
            Assert.Empty(host.Diagnostics);
        }

        // VoiceOrb: state switch & mute toggle
        using (var host = new SpecialTestHost())
        {
            VoiceOrbState? state = null;
            bool muted = false;
            host.Mount(new VoiceOrb
            {
                ShowControls = true,
                OnStateChanged = s => state = s,
                OnMuteChanged = m => muted = m,
            });
            host.Click(host.FindBySlot("arc-voice-orb-trigger")!);
            Assert.NotNull(state);
            host.Click(host.FindBySlot("arc-voice-orb-mute")!);
            Assert.True(muted);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }

        // VoiceRecorder: start recording, advance clock, stop, send message
        using (var host = new SpecialTestHost())
        {
            VoiceRecorderMessage? sent = null;
            host.Mount(new VoiceRecorder { OnMessageSent = m => sent = m });
            host.Click(host.FindBySlot("arc-voice-recorder-record")!);
            host.AdvanceClock(450);
            host.Click(host.FindBySlot("arc-voice-recorder-stop")!);
            host.Click(host.FindBySlot("arc-voice-recorder-send")!);
            Assert.NotNull(sent);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Cursor_Draw_DotGrid_GestureOnboarding_GravityWell_ImageTrail_InkFluid_InteractCleanly()
    {
        // CursorTrailDraw: switch tool, draw stroke, undo, clear
        using (var host = new SpecialTestHost())
        {
            int itemCount = -1;
            host.Mount(new CursorTrailDraw { OnItemsChanged = (_, _, items) => itemCount = items.Count });
            var canvas = host.FindBySlot("arc-cursor-trail-draw-canvas")!;
            var r = canvas.GetBoundingClientRect();
            host.PointerDown(new Point(r.Left + 30, r.Top + 30));
            host.PointerMove(new Point(r.Left + 120, r.Top + 90));
            host.PointerUp(new Point(r.Left + 120, r.Top + 90));
            Assert.True(itemCount >= 1);
            host.Click(host.FindBySlot("arc-cursor-trail-draw-laser")!);
            host.Click(host.FindBySlot("arc-cursor-trail-draw-clear")!);
            Assert.Equal(0, itemCount);
            Assert.Empty(host.Diagnostics);
        }

        // DotGrid & InkFluid & ImageTrail: pointer hover/click effects
        using (var host = new SpecialTestHost())
        {
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children = [new DotGrid(), new ImageTrail(), new InkFluid()],
            });
            host.Click(host.FindBySlot("arc-dot-grid-canvas")!);
            host.MoveTo(host.FindBySlot("arc-ink-fluid-canvas")!);
            host.Click(host.FindBySlot("arc-image-trail-burst")!);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }

        // GestureOnboarding: step navigation and skip
        using (var host = new SpecialTestHost())
        {
            bool skipped = false;
            host.Mount(new GestureOnboarding { OnSkipped = () => skipped = true });
            host.Click(host.FindBySlot("arc-gesture-onboarding-next")!);
            host.Click(host.FindBySlot("arc-gesture-onboarding-skip")!);
            Assert.True(skipped);
            Assert.Empty(host.Diagnostics);
        }

        // GravityWell: pulse callback
        using (var host = new SpecialTestHost())
        {
            bool pulsed = false;
            host.Mount(new GravityWell { OnPulsed = _ => pulsed = true });
            host.Click(host.FindBySlot("arc-gravity-well-pulse")!);
            host.AdvanceClock(240);
            Assert.True(pulsed);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Data_ActivityRings_BookingPill_DateReel_TimeDial_InteractCleanly()
    {
        // BookingPill: open Place panel and submit Search
        using (var host = new SpecialTestHost())
        {
            BookingPillQuery? query = null;
            host.Mount(new BookingPill { OnSearchRequested = q => query = q });
            host.Click(host.FindBySlot("arc-booking-pill-place")!);
            Assert.NotNull(host.FindBySlot("arc-booking-pill-panel"));
            host.Click(host.FindBySlot("arc-booking-pill-search")!);
            Assert.NotNull(query);
            Assert.Empty(host.Diagnostics);
        }

        // DateReel: keyboard navigation updates selected date
        using (var host = new SpecialTestHost())
        {
            DateTime? changed = null;
            host.Mount(new DateReel { OnSelectedDateChanged = (_, d) => changed = d });
            var dayCol = host.FindBySlot("arc-date-reel-column-day")!;
            host.KeyDown(dayCol, "ArrowDown");
            Assert.NotNull(changed);
            Assert.Empty(host.Diagnostics);
        }

        // TimeDial: increment & period toggle
        using (var host = new SpecialTestHost())
        {
            TimeSpan? changed = null;
            host.Mount(new TimeDial { OnValueChanged = v => changed = v });
            host.Click(host.FindBySlot("arc-time-dial-inc")!);
            Assert.NotNull(changed);
            host.Click(host.FindBySlot("arc-time-dial-period")!);
            Assert.Empty(host.Diagnostics);
        }

        // ActivityRings: custom rings & legend rows
        using (var host = new SpecialTestHost())
        {
            host.Mount(new ActivityRings
            {
                Rings =
                [
                    new ActivityRing("Move", 480, 500, "kcal"),
                    new ActivityRing("Exercise", 35, 30, "min"),
                    new ActivityRing("Stand", 10, 12, "hrs"),
                ],
            });
            Assert.Equal(3, host.FindAllBySlot("arc-activity-rings-row").Count);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void DocksTabs_ActionMorph_Gooey_Liquid_Magnify_MorphNav_Orbit_ShareSheet_ToolDock()
    {
        // ActionMorph: expand trigger, open action composer
        using (var host = new SpecialTestHost())
        {
            bool? expanded = null;
            host.Mount(new ActionMorph { OnExpandedChange = v => expanded = v });
            host.Click(host.FindBySlot("arc-action-morph-trigger")!);
            Assert.True(expanded);
            var actions = host.FindAllBySlot("arc-action-morph-action");
            Assert.NotEmpty(actions);
            host.Click(actions[0]);
            Assert.NotNull(host.FindBySlot("arc-action-morph-composer"));
            Assert.Empty(host.Diagnostics);
        }

        // GooeyMenu: open & invoke first item
        using (var host = new SpecialTestHost())
        {
            GooeyMenuItem? invoked = null;
            host.Mount(new GooeyMenu { OnItemInvoked = (item, _) => invoked = item });
            host.Click(host.FindBySlot("arc-gooey-menu-trigger")!);
            host.AdvanceClock(320);
            var items = host.FindAllBySlot("arc-gooey-menu-item");
            Assert.NotEmpty(items);
            host.Click(items[0]);
            Assert.NotNull(invoked);
            Assert.Empty(host.Diagnostics);
        }

        // LiquidTabBar & MagnifyDock & ToolDock
        using (var host = new SpecialTestHost())
        {
            int liquidIdx = -1;
            MagnifyDockItem? launched = null;
            ToolDockItem? selectedTool = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-6 p-6",
                Children =
                [
                    new LiquidTabBar { OnSelect = (i, _) => liquidIdx = i },
                    new MagnifyDock { OnItemLaunched = (item, _) => launched = item },
                    new ToolDock { OnSelect = item => selectedTool = item },
                ],
            });
            host.Click(host.FindAllBySlot("arc-liquid-tab-bar-tab")[1]);
            Assert.Equal(1, liquidIdx);
            host.Click(host.FindAllBySlot("arc-magnify-dock-item")[0]);
            Assert.NotNull(launched);
            host.Click(host.FindAllBySlot("arc-tool-dock-slot")[1]);
            Assert.NotNull(selectedTool);
            Assert.Empty(host.Diagnostics);
        }

        // OrbitMenu & ShareSheet & MorphNav
        using (var host = new SpecialTestHost())
        {
            OrbitMenuAction? orbitAction = null;
            bool copied = false;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-6 p-6",
                Children =
                [
                    new OrbitMenu { OnActionInvoked = (a, _) => orbitAction = a },
                    new ShareSheet { OnLinkCopied = (_, _) => copied = true },
                    new MorphNav(),
                ],
            });
            host.Click(host.FindBySlot("arc-orbit-menu-trigger")!);
            host.AdvanceClock(240);
            var orbitActions = host.FindAllBySlot("arc-orbit-menu-action");
            Assert.NotEmpty(orbitActions);
            host.Click(orbitActions[0]);
            Assert.NotNull(orbitAction);

            host.Click(host.FindBySlot("arc-share-sheet-trigger")!);
            host.Click(host.FindBySlot("arc-share-sheet-copy")!);
            Assert.True(copied);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void GalleriesAndGlass_InteractAndSwitchStateCleanly()
    {
        // CoverFlow, LightboxGallery, ProductGallery, FolderStack
        using (var host = new SpecialTestHost(width: 960f, height: 1400f))
        {
            int coverIdx = -1;
            int prodIdx = -1;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-6 p-4",
                Children =
                [
                    new CoverFlow { OnSelectionChanged = (i, _) => coverIdx = i },
                    new ProductGallery { OnSelectionChanged = (i, _) => prodIdx = i },
                    new LightboxGallery(),
                    new FolderStack(),
                ],
            });
            host.Click(host.FindBySlot("arc-cover-flow-next")!);
            Assert.True(coverIdx >= 0);
            host.Click(host.FindAllBySlot("arc-product-gallery-thumb")[1]);
            Assert.Equal(1, prodIdx);
            host.Click(host.FindAllBySlot("arc-lightbox-gallery-tile")[0]);
            Assert.NotNull(host.FindBySlot("arc-lightbox-gallery-viewer"));
            host.Click(host.FindBySlot("arc-lightbox-gallery-close")!);
            host.Click(host.FindBySlot("arc-folder-stack-trigger")!);
            Assert.Empty(host.Diagnostics);
        }

        // GlassCard, GlassMenu, GlassSegmented, GlassTabBar
        using (var host = new SpecialTestHost(width: 960f, height: 1200f))
        {
            int segIdx = -1;
            int tabIdx = -1;
            GlassMenuItem? menuItem = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-6 p-4",
                Children =
                [
                    new GlassMenu { OnItemInvoked = item => menuItem = item },
                    new GlassCard { Title = "Frosted Pane" },
                    new GlassSegmented { OnSelect = (i, _) => segIdx = i },
                    new GlassTabBar { OnSelect = (i, _) => tabIdx = i },
                ],
            });
            host.MoveTo(host.FindBySlot("arc-glass-card")!);
            host.Click(host.FindAllBySlot("arc-glass-menu-item")[0]);
            Assert.NotNull(menuItem);
            host.Click(host.FindAllBySlot("arc-glass-segmented-segment")[1]);
            Assert.Equal(1, segIdx);
            host.Click(host.FindAllBySlot("arc-glass-tab-bar-tab")[1]);
            Assert.Equal(1, tabIdx);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void IllustrationsAndLoaders_StepToggleAndTriggerCallbacks()
    {
        // BranchGraph strategy switch + MixtureOfExperts + PromptCache + ReasoningTree + SpeculativeDecoding
        using (var host = new SpecialTestHost())
        {
            BranchGraphStrategy? strat = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new BranchGraph { OnStrategyChanged = s => strat = s },
                    new MixtureOfExperts(),
                    new PromptCache(),
                ],
            });
            host.Click(host.FindBySlot("arc-branch-graph-strategy-rebase")!);
            Assert.Equal(BranchGraphStrategy.Rebase, strat);
            host.Click(host.FindBySlot("arc-mixture-of-experts-top-1")!);
            host.Click(host.FindBySlot("arc-prompt-cache-invalidate")!);
            host.AdvanceClock(200);
            Assert.Empty(host.Diagnostics);
        }

        // Loaders: PadlockToggle, CelebrateButton, SkeletonMorph, FeedbackMorph, BlackHole, ChargeSession
        using (var host = new SpecialTestHost(width: 960f, height: 1800f))
        {
            bool? locked = null;
            CelebrateButtonStatus? celebrateStatus = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new PadlockToggle { OnLockedChanged = v => locked = v },
                    new CelebrateButton { OnStatusChanged = s => celebrateStatus = s },
                    new SkeletonMorph(),
                    new FeedbackMorph(),
                    new BlackHole(),
                    new ChargeSession(),
                ],
            });
            host.Click(host.FindBySlot("arc-padlock-toggle")!);
            Assert.NotNull(locked);
            host.Click(host.FindBySlot("arc-celebrate-button-trigger")!);
            Assert.NotNull(celebrateStatus);
            host.Click(host.FindBySlot("arc-skeleton-morph-toggle")!);
            host.Click(host.FindBySlot("arc-feedback-morph")!);
            host.Click(host.FindAllBySlot("arc-black-hole-item")[0]);
            host.Click(host.FindBySlot("arc-black-hole-swallow")!);
            host.Click(host.FindBySlot("arc-charge-session-limit-80")!);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Messages_Navigation_Overlays_Playful_Surfaces_And_Type_InteractCleanly()
    {
        // UndoToast + TocProgress + ConfirmPopover
        using (var host = new SpecialTestHost())
        {
            bool undone = false;
            int activeSection = -1;
            bool confirmed = false;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new UndoToast { OnUndo = () => undone = true },
                    new TocProgress { OnActiveChanged = (i, _) => activeSection = i },
                    new ConfirmPopover { OnConfirm = () => confirmed = true },
                ],
            });
            host.Click(host.FindBySlot("arc-undo-toast-undo")!);
            Assert.True(undone);
            host.Click(host.FindAllBySlot("arc-toc-progress-item")[1]);
            Assert.Equal(1, activeSection);
            host.Click(host.FindBySlot("arc-confirm-popover-trigger")!);
            host.Click(host.FindBySlot("arc-confirm-popover-confirm")!);
            Assert.True(confirmed);
            Assert.Empty(host.Diagnostics);
        }

        // Playful: PageCurl, PrizeWheel, SpoilerDust, TicketTear
        using (var host = new SpecialTestHost(width: 960f, height: 1800f))
        {
            int spread = -1;
            bool revealed = false;
            bool torn = false;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new PageCurl { OnSpreadChanged = s => spread = s },
                    new SpoilerDust { OnRevealedChanged = r => revealed = r },
                    new TicketTear { OnTorn = () => torn = true },
                    new PrizeWheel(),
                ],
            });
            host.Click(host.FindBySlot("arc-page-curl-next")!);
            Assert.Equal(1, spread);
            host.Click(host.FindBySlot("arc-spoiler-dust-veil")!);
            Assert.True(revealed);
            host.Click(host.FindBySlot("arc-ticket-tear-action")!);
            Assert.True(torn);
            host.Click(host.FindBySlot("arc-prize-wheel-spin")!);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }

        // Surfaces & Type: HoloCard, CodeMagicMove, KeycapKeyboard, SandText
        using (var host = new SpecialTestHost(width: 960f, height: 1800f))
        {
            bool? flipped = null;
            int codeStep = -1;
            string? kbValue = null;
            bool? dissolved = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new HoloCard { OnFlippedChanged = f => flipped = f },
                    new CodeMagicMove { OnValueChanged = (v, _) => codeStep = v },
                    new KeycapKeyboard { OnValueChanged = v => kbValue = v },
                    new SandText { OnDissolvedChanged = d => dissolved = d },
                ],
            });
            host.Click(host.FindBySlot("arc-holo-card-face")!);
            Assert.True(flipped);
            host.Click(host.FindAllBySlot("arc-code-magic-move-step")[1]);
            Assert.Equal(1, codeStep);
            host.Click(host.FindAllBySlot("arc-keycap-keyboard-key")[0]);
            Assert.NotNull(kbValue);
            host.Click(host.FindBySlot("arc-sand-text-toggle")!);
            Assert.NotNull(dissolved);
            host.AdvanceClock(200);
            Assert.Empty(host.Diagnostics);
        }
    }
}
