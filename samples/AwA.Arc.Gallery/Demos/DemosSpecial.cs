using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Special;
using AwA.Arc.Special.Ai;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public sealed record SpecialDemoItem(string Name, string Description, Func<Node> Factory);

public static partial class ComponentDemoRegistry
{
    public static readonly IReadOnlyDictionary<string, SpecialDemoItem[]> SpecialGroups =
        new Dictionary<string, SpecialDemoItem[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["special-audio-video"] =
            [
                new("NowPlaying", "Animated album bar & live audio visualizer pill.", static () => BuildAmbientStage(new NowPlaying(), "Click play or expand the pill to scrub the live waveform.", minHeightPx: 280)),
                new("VoiceOrb", "Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states.", static () => BuildStudioStage(new VoiceOrb { Size = 224f, ShowControls = true, ShowTranscript = true }, "Click the orb or mode chips to cycle Idle · Listening · Thinking · Speaking.", minHeightPx: 380)),
                new("VoiceRecorder", "Interactive audio capture pill with live waveform, review playback, and send.", static () => BuildAmbientStage(new VoiceRecorder(), "Press Record to capture a voice note, stop to review, or send to the thread.", minHeightPx: 320)),
            ],
            ["special-cursor"] =
            [
                new("CursorTrailDraw", "Freehand fading ink & laser trail canvas following pointer gestures.", static () => BuildPlaygroundStage(new CursorTrailDraw(), "Draw freehand strokes or switch to Laser for fading light trails.", minHeightPx: 340)),
                new("DotGrid", "Spring-animated dot matrix with radial lens glow and click shockwave ripples.", static () => BuildPlaygroundStage(new DotGrid(), "Glide the pointer over the grid to warp dots; click anywhere to emit a ripple crest.", minHeightPx: 340)),
                new("GestureOnboarding", "Animated pointer/touch gesture cue for first-run walkthroughs.", static () => BuildPlaygroundStage(new GestureOnboarding(), "Practice each gesture card or step through the walkthrough.", minHeightPx: 320)),
                new("GravityWell", "Orbital particle canvas with gravitational lensing pull and click shockwaves.", static () => BuildPlaygroundStage(new GravityWell(), "Sweep the pointer to bend tiles and orbiting particles; click Pulse to trigger a shockwave.", minHeightPx: 360)),
                new("ImageTrail", "Kinetic stack of preview frames trailing behind cursor movement.", static () => BuildPlaygroundStage(new ImageTrail(), "Move quickly across the stage or click Burst to fan out trailing cards.", minHeightPx: 340)),
                new("InkFluid", "Multi-layer watercolor & ink diffusion surface reacting to pointer strokes.", static () => BuildPlaygroundStage(new InkFluid(), "Drag across the stage to paint swirling multi-layer ink plumes.", minHeightPx: 340)),
            ],
            ["special-data"] =
            [
                new("ActivityRings", "Concentric fitness-style multi-ring completion gauges.", static () => BuildAmbientStage(new ActivityRings(), "Live spring-animated concentric rings with goal telemetry.", minHeightPx: 260)),
                new("BookingPill", "Compact interactive reservation pill with slot confirmation.", static () => BuildAmbientStage(new BookingPill(), "Click Place, Dates, or Guests to expand inline booking panels.", minHeightPx: 260)),
                new("DateReel", "Tactile horizontal scrolling date picker reel.", static () => BuildAmbientStage(new DateReel(), "Use scroll, click, or arrow keys to spin the date reels.", minHeightPx: 240)),
                new("ServerRack", "Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.", static () => BuildStudioStage(new ServerRack(), "Click or drag any blade to pull it out on telescopic rails; click a power button to run a full power cycle.", minHeightPx: 440)),
                new("TimeDial", "Rotary circular time dial with radial hand selection.", static () => BuildAmbientStage(new TimeDial(), "Rotate the hand or tap +/- and AM/PM to dial an exact time.", minHeightPx: 260)),
            ],
            ["special-docks-tabs"] =
            [
                new("ActionMorph", "Morphing toolbar pill expanding from icon into contextual actions.", static () => BuildAmbientStage(new ActionMorph(), "Click + to morph into quick actions, then pick an item for the inline composer.", minHeightPx: 300)),
                new("GooeyMenu", "Liquid-fused floating action menu fanning sub-items.", static () => BuildAmbientStage(new GooeyMenu(), "Toggle the center trigger to bud liquid metaball action bubbles.", minHeightPx: 240)),
                new("LiquidTabBar", "Fluid spring-interpolated tab bar with gliding indicator.", static () => BuildAmbientStage(new LiquidTabBar(), "Click or drag-scrub across tabs to stretch the velocity-reactive liquid pill.", minHeightPx: 220)),
                new("MagnifyDock", "macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce.", static () => BuildDockStage(new MagnifyDock())),
                new("MorphNav", "Navigation capsule morphing cleanly between active routes.", static () => BuildAmbientStage(new MorphNav(), "Open Product, Resources, or Search to watch the single capsule morph smoothly.", minHeightPx: 340)),
                new("OrbitMenu", "Radial orbital command wheel with spring-deployed actions.", static () => BuildAmbientStage(new OrbitMenu(), "Tap or press-drag outward to aim and release an orbital action.", minHeightPx: 300)),
                new("ShareSheet", "Expandable share targets bar with quick copy confirmation.", static () => BuildAmbientStage(new ShareSheet(), "Open Share to copy link, adjust access level, and send to collaborators.", minHeightPx: 320)),
                new("ToolDock", "Floating studio tool palette with active tool indicator.", static () => BuildAmbientStage(new ToolDock(), "Select tools, expand Draw sub-tools, or reorder the active slot.", minHeightPx: 260)),
            ],
            ["special-galleries"] =
            [
                new("CoverFlow", "Projective 3D perspective album carousel with mirrored floor reflections.", static () => BuildStudioStage(new CoverFlow { ShowsReflection = true, CoverWidth = 172f }, "Click side covers, use arrows, or press Left/Right keys to glide through the reflection stage.", minHeightPx: 410)),
                new("FolderStack", "Interactive layered folder preview fanning cards on hover/click.", static () => BuildAmbientStage(new FolderStack(), "Click the folder pocket to fan out layered document previews.", minHeightPx: 300)),
                new("InfiniteMoodboard", "Pannable spatial moodboard canvas of curated visual tiles.", static () => BuildPlaygroundStage(new InfiniteMoodboard(), "Drag to pan with momentum coasting, zoom via HUD, or click any card to inspect.", minHeightPx: 380)),
                new("LightboxGallery", "Thumbnail grid opening into a focused lightbox preview.", static () => BuildAmbientStage(new LightboxGallery(), "Click any thumbnail to open the interactive lightbox viewer.", minHeightPx: 320)),
                new("PhotoGrid", "Responsive masonry/bento photographic gallery layout.", static () => BuildAmbientStage(new PhotoGrid(), "Responsive multi-tile editorial photography bento.", minHeightPx: 320)),
                new("ProductGallery", "Multi-angle product showcase with thumbnail strip and zoom.", static () => BuildAmbientStage(new ProductGallery(), "Switch angles along the thumbnail rail to inspect product views.", minHeightPx: 320)),
            ],
            ["special-glass"] =
            [
                new("GlassCard", "Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen.", static () => BuildGlassBackdropStage(
                    new GlassCard
                    {
                        Eyebrow = "Tidewater · Cove 04",
                        Title = "Evening Swim",
                        Subtitle = "18°C sea glass water · low tide at 19:40 · calm visibility 6 m.",
                        Width = 360f,
                        Height = 208f,
                    },
                    "Move the pointer across the frosted pane to tilt the specular rim highlight over the Tidewater backdrop.")),
                new("GlassMenu", "Translucent floating glass menu with crisp active rows and optical refraction.", static () => BuildGlassBackdropStage(
                    new GlassMenu(),
                    "Hover and select commands to inspect frosted glass backdrop blur and directional edge gloss.")),
                new("GlassSegmented", "Glassmorphic segmented switcher with frosted refractive sliding thumb.", static () => BuildGlassBackdropStage(
                    new GlassSegmented(),
                    "Switch segments to watch the refractive glass lens spring-glide across options.")),
                new("GlassTabBar", "Floating frosted-glass navigation tab bar with spring-sliding glass lens.", static () => BuildGlassBackdropStage(
                    new GlassTabBar(),
                    "Select tabs to glide the optical glass capsule over colorful ambient orbs.")),
            ],
            ["special-illustrations"] =
            [
                new("AgentLoop", "Animated observe-think-act-reflect autonomous agent loop with comet glow trail.", static () => BuildIllustrationStage(new AgentLoop(), "Live 4-stage autonomous agent orbital cycle with glowing telemetry pulses.")),
                new("BranchGraph", "Interactive branching execution/commit graph illustration.", static () => BuildIllustrationStage(new BranchGraph(), "Switch between Merge, Rebase, and Squash to compare commit history topology.")),
                new("DnsResolution", "Animated recursive DNS resolver packet flow diagram.", static () => BuildIllustrationStage(new DnsResolution(), "Follow packet hops across Stub, Recursive, Root, TLD, and Authoritative resolvers.")),
                new("MixtureOfExperts", "Sparse MoE token router with glowing probability ribbons and photon trails.", static () => BuildIllustrationStage(new MixtureOfExperts(), "Toggle Top-1 / Top-2 routing to inspect sparse expert activation and utilization bars.")),
                new("ModelTraining", "Live loss curve & gradient descent step training diagram.", static () => BuildIllustrationStage(new ModelTraining(), "Observe forward pass, loss reduction, and backpropagation step convergence.")),
                new("PromptCache", "Prefix KV-cache hit/miss latency savings visualizer.", static () => BuildIllustrationStage(new PromptCache(), "Invalidate or warm the KV prefix cache to compare time-to-first-token latency.")),
                new("ReasoningTree", "Tree-of-thought branching candidate exploration diagram.", static () => BuildIllustrationStage(new ReasoningTree(), "Explore scored reasoning branches and pruned dead ends in real time.")),
                new("SpeculativeDecoding", "Draft vs. verifier parallel verification laser beam speculative decoding diagram.", static () => BuildIllustrationStage(new SpeculativeDecoding(), "Compare parallel draft verification against single-token autoregressive decoding.")),
            ],
            ["special-loaders"] =
            [
                new("BlackHole", "Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.", static () => BuildStudioStage(
                    new BlackHole
                    {
                        Title = "Workspace Archive",
                        Items =
                        [
                            new("m1", "Release 2.4 changelog", "Engineering · 4m ago", "Signed off for production rollout"),
                            new("m2", "Q4 optical glass audit", "Design · 18m ago", "Specular rim contrast verified on dark & light"),
                            new("m3", "Legacy CSS token cleanup", "Platform · 1h ago", "42 deprecated rules ready to archive"),
                            new("m4", "Draft sprint retrospective", "Product · 3h ago", "Action items synced to Linear"),
                            new("m5", "Unused feature flags", "Infra · Yesterday", "Safe to swallow after 14-day soak"),
                        ],
                    },
                    "Select items below and click Swallow to watch Einstein lensing & logarithmic spiral ingestion — then Release to restore.",
                    minHeightPx: 500)),
                new("ArmingSwitch", "Guarded two-step safety arming switch for critical actions.", static () => BuildAmbientStage(new ArmingSwitch(), "Flip the guard latch before engaging the armed action.", minHeightPx: 240)),
                new("CelebrateButton", "Confetti-bursting milestone confirmation button.", static () => BuildAmbientStage(new CelebrateButton(), "Click to launch particle confetti and confirm completion.", minHeightPx: 240)),
                new("ChargeSession", "EV/battery charging progress session readout with pulse.", static () => BuildAmbientStage(new ChargeSession(), "Adjust the charge ceiling (80% / 90% / 100%) to watch live current pacing.", minHeightPx: 280)),
                new("DotMatrixLoader", "Animated LED dot-matrix progress pattern loader.", static () => BuildAmbientStage(new DotMatrixLoader(), "Switch matrix patterns to inspect crisp zero-alloc LED wave sweeps.", minHeightPx: 240)),
                new("FeedbackMorph", "Button morphing seamlessly into thumbs/rating feedback pill.", static () => BuildAmbientStage(new FeedbackMorph(), "Open Feedback, select a mood face, and submit to see the confirmation morph.", minHeightPx: 260)),
                new("MorphLoader", "Geometric shape-shifting spring loading indicator.", static () => BuildAmbientStage(new MorphLoader(), "Smooth multi-shape morphing loader with spring timing.", minHeightPx: 240)),
                new("PadlockToggle", "Animated shackle padlock lock/unlock security toggle.", static () => BuildAmbientStage(new PadlockToggle(), "Toggle the padlock to animate the metallic shackle spring.", minHeightPx: 240)),
                new("SkeletonMorph", "Shimmer skeleton smoothly crossfading into loaded content.", static () => BuildAmbientStage(new SkeletonMorph(), "Toggle Loading/Loaded to inspect the shimmer wave and smooth content reveal.", minHeightPx: 260)),
                new("SlideToConfirm", "Swipe-across rail trigger preventing accidental confirmation.", static () => BuildAmbientStage(new SlideToConfirm(), "Drag the handle all the way across the rail to confirm.", minHeightPx: 220)),
                new("StretchRefresh", "Elastic pull-down stretch-to-refresh spring indicator.", static () => BuildAmbientStage(new StretchRefresh(), "Pull downward to stretch the elastic droplet and trigger refresh.", minHeightPx: 280)),
            ],
            ["special-playful"] =
            [
                new("OrbitLogos", "Concentric rotating brand emblem rings with interactive detail card.", static () => BuildAmbientStage(new OrbitLogos(), "Hover the rings to pause orbit; click any orbiting emblem or filter by category.", minHeightPx: 340)),
                new("PageCurl", "Interactive corner-peeling page curl preview card.", static () => BuildAmbientStage(new PageCurl(), "Drag the bottom-right corner to peel the sheet or use Previous/Next.", minHeightPx: 340)),
                new("PrizeWheel", "Spinnable segmented reward wheel with pointer deceleration.", static () => BuildAmbientStage(new PrizeWheel(), "Press Spin to launch the weighted wheel with peg-deflected flapper physics.", minHeightPx: 340)),
                new("SpoilerDust", "Particle-masked spoiler reveal clearing on click.", static () => BuildAmbientStage(new SpoilerDust(), "Click anywhere on the shimmering dust veil to scatter grains outward.", minHeightPx: 240)),
                new("StickerPeel", "Peelable glossy vinyl sticker with curl shadow.", static () => BuildAmbientStage(new StickerPeel(), "Drag or hover to peel the glossy vinyl corner.", minHeightPx: 260)),
                new("TicketTear", "Perforated event ticket that tears cleanly along its seam.", static () => BuildAmbientStage(new TicketTear(), "Drag the accent stub along the perforation or click Tear stub.", minHeightPx: 260)),
            ],
            ["special-surfaces"] =
            [
                new("HoloCard", "Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter.", static () => BuildStudioStage(
                    new HoloCard
                    {
                        BadgeText = "PATRON · 2026",
                        FrontTitle = "Mira Okafor",
                        FrontSubtitle = "Lumen Society · Night observer",
                        SerialNumber = "PASS LX-0417-MO",
                        BackTitle = "Clear skies",
                        BackDetail = "Telescope bay 4, Fridays at dusk. Priority access to dark-sky sessions and observatory archives.",
                    },
                    "Glide the pointer across the 5:7 foil pass for 118° rainbow prism refraction & parallax glitter · click to flip.",
                    minHeightPx: 460)),
                new("CardToArticle", "Summary card expanding smoothly into a full editorial article.", static () => BuildAmbientStage(new CardToArticle(), "Click the card to expand into the full reading layout.", minHeightPx: 320)),
                new("ControlCenter", "Compact quick-settings tile grid inspired by OS control centers.", static () => BuildAmbientStage(new ControlCenter(), "Toggle connectivity, focus, and display sliders.", minHeightPx: 320)),
                new("LinkUnfurl", "Rich URL preview unfurl card with metadata and favicon.", static () => BuildAmbientStage(new LinkUnfurl(), "Hover or click to inspect structured rich link metadata.", minHeightPx: 260)),
                new("SheetStack", "Layered depth-scaled stacked modal sheets.", static () => BuildAmbientStage(new SheetStack(), "Push or dismiss depth-scaled stacked sheets.", minHeightPx: 300)),
                new("WalletStack", "Interactive vertical stack of layered pass/payment cards.", static () => BuildAmbientStage(new WalletStack(), "Select any layered pass in the stack to bring it forward.", minHeightPx: 320)),
            ],
            ["special-type"] =
            [
                new("CodeMagicMove", "Keynote-style Magic Move token diff animator for code slides.", static () => BuildAmbientStage(new CodeMagicMove(), "Step through code revisions to watch tokens smoothly morph.", minHeightPx: 300)),
                new("KeycapKeyboard", "Interactive 3D mechanical keycap row highlighting pressed keys.", static () => BuildAmbientStage(new KeycapKeyboard(), "Press keys on screen or your keyboard for tactile travel feedback.", minHeightPx: 260)),
                new("SandText", "Particle-dispersing kinetic sand typography canvas.", static () => BuildAmbientStage(new SandText(), "Sweep the pointer across the letters to brush grains, or click Dissolve.", minHeightPx: 260)),
                new("TypewriterTerminal", "Scripted streaming typewriter CLI playback block.", static () => BuildAmbientStage(new TypewriterTerminal(), "Replay scripted terminal streaming with cursor cadence.", minHeightPx: 280)),
            ],
            ["special-controls"] =
            [
                new("UndoToast", "Actionable countdown undo toast bar with vector ring sweep.", static () => BuildAmbientStage(new UndoToast(), "Hover to pause the countdown ring, click Undo, or trigger a fresh toast.", minHeightPx: 220)),
                new("TocProgress", "Scroll-linked reading progress table-of-contents rail.", static () => BuildAmbientStage(new TocProgress(), "Jump between headings to glide the spring-driven progress spine.", minHeightPx: 280)),
                new("ConfirmPopover", "Compact anchored destructive confirmation popover.", static () => BuildAmbientStage(new ConfirmPopover(), "Trigger the anchored confirmation step before committing.", minHeightPx: 240)),
                new("WindowRange", "Sliding time-window range selector with live area chart.", static () => BuildAmbientStage(new WindowRange(), "Drag either edge to resize the window or drag inside to pan.", minHeightPx: 280)),
            ],
        };

    public static readonly IReadOnlyDictionary<string, SpecialDemoItem[]> SpecialAiGroups =
        new Dictionary<string, SpecialDemoItem[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["special-ai-agents"] =
            [
                new("AgentCursor", "Live collaborative AI agent cursor with action badge.", static () => new AgentCursor()),
                new("AgentHandoff", "Visual handoff card between specialized agents.", static () => new AgentHandoff()),
                new("AgentPlan", "Step-by-step executable agent plan checklist.", static () => new AgentPlan()),
                new("AgentStatus", "Compact live agent activity status pill.", static () => new AgentStatus()),
                new("AgentTimeline", "Chronological trace of agent steps, latency and tokens.", static () => new AgentTimeline()),
                new("AiWorkflow", "Multi-stage AI pipeline status and node preview.", static () => new AiWorkflow()),
                new("ReasoningBlock", "Collapsible chain-of-thought reasoning disclosure block.", static () => new ReasoningBlock()),
                new("ToolCall", "Expandable structured tool invocation arguments & result card.", static () => new ToolCall()),
                new("TrainingRun", "Live fine-tuning run telemetry, epoch and loss readout.", static () => new TrainingRun()),
                new("TicketRouter", "AI support ticket triage and confidence routing card.", static () => new TicketRouter()),
            ],
            ["special-ai-chat-assist"] =
            [
                new("AiCommandPalette", "Natural-language AI action command bar.", static () => new AiCommandPalette()),
                new("AiSpark", "Animated AI sparkle trigger button and aura.", static () => new AiSpark()),
                new("AiTranslate", "Side-by-side live AI language translation widget.", static () => new AiTranslate()),
                new("AskYourData", "Natural-language-to-SQL / chart data Q&A prompt card.", static () => new AskYourData()),
                new("DictationButton", "Voice-to-text microphone dictation trigger with waveform.", static () => new DictationButton()),
                new("GhostText", "Inline tab-to-accept predictive ghost-text completion.", static () => new GhostText()),
                new("MeetingSummary", "Structured AI meeting recap with decisions and action items.", static () => new MeetingSummary()),
                new("ReplyDraft", "Suggested AI email/chat reply draft with quick insert.", static () => new ReplyDraft()),
                new("ResponseFeedback", "Compact thumbs-up/down and reason tag rating bar.", static () => new ResponseFeedback()),
                new("SpeechPlayer", "Text-to-speech playback strip with sentence highlight.", static () => new SpeechPlayer()),
                new("StarterPrompts", "Grid of clickable starter prompt suggestion pills.", static () => new StarterPrompts()),
            ],
            ["special-ai-creative-code"] =
            [
                new("CodeSuggestion", "Inline AI code diff suggestion with Accept / Reject.", static () => new CodeSuggestion()),
                new("DesignToCode", "Visual wireframe-to-code generation preview panel.", static () => new DesignToCode()),
                new("EnrichColumn", "Spreadsheet column AI batch enrichment progress card.", static () => new EnrichColumn()),
                new("ImageGeneration", "Diffusion denoising progress preview and prompt bar.", static () => new ImageGeneration()),
                new("ImageReveal", "Progressive blur-to-sharp generated artwork reveal.", static () => new ImageReveal()),
                new("PiiRedaction", "Interactive PII entity detection and one-click redaction preview.", static () => new PiiRedaction()),
                new("SketchToImage", "Live rough-sketch-to-rendered-image transformation card.", static () => new SketchToImage()),
                new("SmartFormFill", "AI auto-fill preview populating structured form fields.", static () => new SmartFormFill()),
                new("SourceCards", "Cited web/document source cards with relevance scores.", static () => new SourceCards()),
                new("TldrToggle", "One-click toggle switching between full copy and TL;DR summary.", static () => new TldrToggle()),
                new("ToneTuner", "Interactive writing tone adjuster (Concise / Friendly / Formal).", static () => new ToneTuner()),
            ],
            ["special-ai-mascots"] =
            [
                new("AiMascot", "Expressive animated Arc AI assistant character.", static () => new AiMascot()),
                new("BuildingBlocks", "Animated modular AI capability stack illustration.", static () => new BuildingBlocks()),
                new("CubeMascot", "Geometric isometric cube companion with mood states.", static () => new CubeMascot()),
                new("GhostMascot", "Playful floating ghost assistant with reactive eyes.", static () => new GhostMascot()),
                new("PixelMascot", "Retro pixel-art AI sprite mascot with idle animation.", static () => new PixelMascot()),
            ],
            ["special-ai-platform"] =
            [
                new("ConnectorSetup", "OAuth/API data connector configuration card.", static () => new ConnectorSetup()),
                new("ContextWindow", "Token budget meter visualizing system, prompt and history usage.", static () => new ContextWindow()),
                new("GenerationStats", "Tokens/sec, TTFT and total cost telemetry strip.", static () => new GenerationStats()),
                new("InstallSnippet", "Tabbed CLI / NuGet / SDK install snippet card.", static () => new InstallSnippet()),
                new("LiveVisitors", "Real-time active users presence counter badge.", static () => new LiveVisitors()),
                new("LlmCostCalculator", "Interactive input/output token pricing estimator.", static () => new LlmCostCalculator()),
                new("ModelCard", "LLM capability card with context length, speed and pricing.", static () => new ModelCard()),
                new("ProviderKeys", "API key vault selector for OpenAI, Anthropic, Google and local models.", static () => new ProviderKeys()),
                new("ProviderStatus", "Live inference endpoint latency and uptime status list.", static () => new ProviderStatus()),
                new("ReferralCard", "Credit referral invite card with copyable link.", static () => new ReferralCard()),
                new("SocialProofToast", "Live signup/adoption social proof notification toast.", static () => new SocialProofToast()),
                new("TeamSwitcher", "Workspace/organization switcher pill with plan badges.", static () => new TeamSwitcher()),
                new("TrialBanner", "Free trial remaining days & credits callout banner.", static () => new TrialBanner()),
                new("UpgradePrompt", "Contextual plan upgrade card unlocking higher AI quotas.", static () => new UpgradePrompt()),
            ],
        };

    static partial void RegisterSpecial(Dictionary<string, ComponentPageSpec> map)
    {
        foreach (var (slug, items) in SpecialGroups)
        {
            map[slug] = BuildSpecialGroupSpec(slug, "AwA.Arc.Special", items);
        }

        foreach (var (slug, items) in SpecialAiGroups)
        {
            map[slug] = BuildSpecialGroupSpec(slug, "AwA.Arc.Special.Ai", items);
        }

        // One page per component: the sidebar lists every Special / AI component as its own menu item.
        foreach (var (slug, items) in SpecialGroups)
        {
            RegisterSpecialItems(map, slug, "AwA.Arc.Special", items);
        }

        foreach (var (slug, items) in SpecialAiGroups)
        {
            RegisterSpecialItems(map, slug, "AwA.Arc.Special.Ai", items);
        }
    }

    private static void RegisterSpecialItems(Dictionary<string, ComponentPageSpec> map, string groupSlug, string ns, SpecialDemoItem[] items)
    {
        foreach (var item in items)
        {
            var captured = item;
            map[GalleryCatalog.ToKebabCase(item.Name)] = new ComponentPageSpec(
                [
                    new ComponentDemoSection(
                        item.Name,
                        item.Description,
                        _ => new SpecialGroupShowcase { GroupKey = groupSlug, Items = [captured] },
                        $"using {ns};\n\nnew {item.Name}();",
                        IsHero: true),
                ],
                [new ApiPropSpec(item.Name, ns, "Interactive", item.Description)]);
        }
    }

    private static ComponentPageSpec BuildSpecialGroupSpec(string slug, string ns, SpecialDemoItem[] items)
    {
        string snippet = string.Join("\n", items.Take(4).Select(i => $"new {i.Name}();"));
        if (items.Length > 4)
        {
            snippet += $"\n// ... plus {items.Length - 4} more in {ns}";
        }

        var apiProps = items
            .Select(i => new ApiPropSpec(i.Name, ns, "Interactive", i.Description))
            .ToArray();

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    $"Interactive Showcase ({items.Length} components)",
                    $"All {items.Length} live components in this {ns} group. Click any pill to focus a single component or browse the full live grid.",
                    _ => new SpecialGroupShowcase { GroupKey = slug, Items = items },
                    $"using {ns};\n\n{snippet}",
                    IsHero: true),
            ],
            apiProps);
    }

    private static Node BuildGlassBackdropStage(Node content, string hint)
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-center gap-5 overflow-hidden rounded-[16px] p-8",
            Style = "min-height: 360px; background: linear-gradient(135deg, #162244 0%, #174c6e 38%, #3c296b 72%, #85355a 100%);",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute rounded-full",
                    Style = "left: -36px; top: -44px; width: 220px; height: 220px; background: radial-gradient(circle, rgba(56,189,248,0.68) 0%, rgba(56,189,248,0) 70%);",
                },
                new Div
                {
                    Class = "pointer-events-none absolute rounded-full",
                    Style = "right: -28px; top: 18px; width: 240px; height: 240px; background: radial-gradient(circle, rgba(251,146,60,0.62) 0%, rgba(251,146,60,0) 70%);",
                },
                new Div
                {
                    Class = "pointer-events-none absolute rounded-full",
                    Style = "left: 34%; bottom: -68px; width: 260px; height: 260px; background: radial-gradient(circle, rgba(167,139,250,0.58) 0%, rgba(167,139,250,0) 72%);",
                },
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-6 top-5 flex items-baseline justify-between select-none",
                    Style = "opacity: 0.24; color: #ffffff;",
                    Children =
                    [
                        new UIText("TIDEWATER") { Class = "text-3xl font-bold tracking-[0.28em]" },
                        new UIText("OPTICAL · 09") { Class = "font-mono text-xs tracking-[0.2em]" },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex w-full items-center justify-center py-4",
                    Children = [content],
                },
                new UIText(hint)
                {
                    Class = "relative z-10 rounded-full px-3 py-1 text-[11px] text-center",
                    Style = "background: rgba(15, 23, 42, 0.36); color: rgba(255, 255, 255, 0.86); border: 1px solid rgba(255,255,255,0.16);",
                },
            ],
        };
    }

    private static Node BuildStudioStage(Node content, string hint, int minHeightPx)
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-center gap-4 overflow-hidden rounded-[16px] border border-border-subtle p-6",
            Style = FormattableString.Invariant($"min-height: {minHeightPx}px; background: radial-gradient(circle at 50% 24%, rgba(99, 102, 241, 0.14) 0%, rgba(15, 23, 42, 0.04) 55%, transparent 100%);"),
            Children =
            [
                new Div
                {
                    Class = "relative z-10 flex w-full items-center justify-center",
                    Children = [content],
                },
                new UIText(hint)
                {
                    Class = "text-center text-[11px] text-muted",
                },
            ],
        };
    }

    private static Node BuildDockStage(Node content)
    {
        return new Div
        {
            Class = "relative flex w-full flex-col items-center justify-end gap-5 overflow-hidden rounded-[16px] p-6 pt-16",
            Style = "min-height: 256px; background: linear-gradient(160deg, rgba(30,41,59,0.92) 0%, rgba(49,46,129,0.88) 52%, rgba(15,118,110,0.84) 100%);",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute rounded-full",
                    Style = "left: 18%; top: -40px; width: 220px; height: 220px; background: radial-gradient(circle, rgba(96,165,250,0.34) 0%, rgba(96,165,250,0) 70%);",
                },
                new Div
                {
                    Class = "pointer-events-none absolute rounded-full",
                    Style = "right: 14%; top: 10px; width: 190px; height: 190px; background: radial-gradient(circle, rgba(244,114,182,0.28) 0%, rgba(244,114,182,0) 70%);",
                },
                new Div
                {
                    Class = "relative z-10 flex w-full items-end justify-center",
                    Children = [content],
                },
                new UIText("Glide pointer across icons for smooth cosine-bell magnification · click any app to launch-bounce.")
                {
                    Class = "relative z-10 rounded-full px-3 py-1 text-[11px] text-center",
                    Style = "background: rgba(15, 23, 42, 0.36); color: rgba(255, 255, 255, 0.84); border: 1px solid rgba(255,255,255,0.14);",
                },
            ],
        };
    }

    private static Node BuildPlaygroundStage(Node content, string hint, int minHeightPx)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-3 p-2",
            Style = FormattableString.Invariant($"min-height: {minHeightPx}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Children = [content],
                },
                new UIText(hint)
                {
                    Class = "text-center text-[11px] text-muted",
                },
            ],
        };
    }

    private static Node BuildIllustrationStage(Node content, string hint)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-3 p-3",
            Style = "min-height: 340px;",
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Children = [content],
                },
                new UIText(hint)
                {
                    Class = "text-center text-[11px] text-muted",
                },
            ],
        };
    }

    private static Node BuildAmbientStage(Node content, string hint, int minHeightPx)
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center justify-center gap-3 p-2",
            Style = FormattableString.Invariant($"min-height: {minHeightPx}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex w-full items-center justify-center",
                    Children = [content],
                },
                new UIText(hint)
                {
                    Class = "text-center text-[11px] text-muted",
                },
            ],
        };
    }
}

internal sealed partial class SpecialGroupShowcase : Component
{
    private readonly State<string> _selected = new("");

    public string GroupKey { get; set; } = "";
    public SpecialDemoItem[] Items { get; set; } = [];

    protected override Node Build()
    {
        if (Items.Length == 0)
        {
            return new UIText("No components in this group.") { Class = "text-sm text-muted" };
        }

        string sel = _selected.Value;
        if (string.IsNullOrEmpty(sel) || (sel != "__all__" && !Items.Any(i => string.Equals(i.Name, sel, StringComparison.Ordinal))))
        {
            sel = Items[0].Name;
        }

        var pills = new NodeList();
        for (int i = 0; i < Items.Length; i++)
        {
            var item = Items[i];
            pills.Add(BuildPill(item.Name, item.Name, string.Equals(sel, item.Name, StringComparison.Ordinal)));
        }
        if (Items.Length > 1)
        {
            pills.Add(BuildPill("__all__", $"Stack all ({Items.Length})", sel == "__all__"));
        }

        var cards = new NodeList();
        for (int i = 0; i < Items.Length; i++)
        {
            var item = ComponentDemoRegistry.ResolveSpecialItem(GroupKey, Items[i]);
            if (sel != "__all__" && !string.Equals(sel, item.Name, StringComparison.Ordinal))
            {
                continue;
            }

            cards.Add(new Div
            {
                Key = $"{GroupKey}-{item.Name}",
                Class = "flex flex-col gap-3 rounded-[18px] border border-border-subtle bg-surface p-4 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new UIText(item.Name) { Class = "font-mono text-xs font-semibold text-foreground" },
                                    new UIText(item.Description) { Class = "text-xs text-muted" },
                                ],
                            },
                            BuildFocusToggle(item.Name, sel == item.Name),
                        ],
                    },
                    new Div
                    {
                        Class = "flex min-h-[160px] w-full items-center justify-center overflow-x-auto rounded-[12px] bg-surface-muted/60 p-4",
                        Children = [item.Factory()],
                    },
                ],
            });
        }

        return new Div
        {
            Class = "flex w-full flex-col gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-1.5",
                    Children = pills,
                },
                new Div
                {
                    Class = sel == "__all__"
                        ? "grid grid-cols-1 gap-4"
                        : "flex w-full flex-col gap-4",
                    Children = cards,
                },
            ],
        };
    }

    private Node BuildPill(string value, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _selected.Value = value,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private Node BuildFocusToggle(string name, bool focused)
    {
        var btn = new UIButton
        {
            Class = "inline-flex h-6 shrink-0 items-center rounded-md border border-border-subtle bg-surface-muted px-2 text-[11px] font-medium text-secondary hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _selected.Value = focused ? "__all__" : name,
            Children = [new UIText(focused ? "Stack all" : "Focus")],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}
