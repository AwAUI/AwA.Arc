using System;
using System.Collections.Generic;

namespace AwA.Arc.Gallery.Catalog;

public sealed record SpecialCatalogItem(string Name, string Description);

internal static class SpecialCatalogMetadata
{
    public static readonly Dictionary<string, SpecialCatalogItem[]> SpecialGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        ["special-audio-video"] =
        [
            new("NowPlaying", "Animated album bar & live audio visualizer pill."),
            new("VoiceOrb", "Reactive 5-harmonic fluid marble voice sphere with Listening/Thinking/Speaking states."),
            new("VoiceRecorder", "Interactive audio capture pill with live waveform, review playback, and send."),
        ],
        ["special-cursor"] =
        [
            new("CursorTrailDraw", "Freehand fading ink & laser trail canvas following pointer gestures."),
            new("DotGrid", "Spring-animated dot matrix with radial lens glow and click shockwave ripples."),
            new("GestureOnboarding", "Animated pointer/touch gesture cue for first-run walkthroughs."),
            new("GravityWell", "Orbital particle canvas with gravitational lensing pull and click shockwaves."),
            new("ImageTrail", "Kinetic stack of preview frames trailing behind cursor movement."),
            new("InkFluid", "Multi-layer watercolor & ink diffusion surface reacting to pointer strokes."),
        ],
        ["special-data"] =
        [
            new("ActivityRings", "Concentric fitness-style multi-ring completion gauges."),
            new("BookingPill", "Compact interactive reservation pill with slot confirmation."),
            new("DateReel", "Tactile horizontal scrolling date picker reel."),
            new("ServerRack", "Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation."),
            new("TimeDial", "Rotary circular time dial with radial hand selection."),
        ],
        ["special-docks-tabs"] =
        [
            new("ActionMorph", "Morphing toolbar pill expanding from icon into contextual actions."),
            new("GooeyMenu", "Liquid-fused floating action menu fanning sub-items."),
            new("LiquidTabBar", "Fluid spring-interpolated tab bar with gliding indicator."),
            new("MagnifyDock", "macOS-inspired cosine-bell proximity-magnified icon dock with 3-hop launch bounce."),
            new("MorphNav", "Navigation capsule morphing cleanly between active routes."),
            new("OrbitMenu", "Radial orbital command wheel with spring-deployed actions."),
            new("ShareSheet", "Expandable share targets bar with quick copy confirmation."),
            new("ToolDock", "Floating studio tool palette with active tool indicator."),
        ],
        ["special-galleries"] =
        [
            new("CoverFlow", "Projective 3D perspective album carousel with mirrored floor reflections."),
            new("FolderStack", "Interactive layered folder preview fanning cards on hover/click."),
            new("InfiniteMoodboard", "Pannable spatial moodboard canvas of curated visual tiles."),
            new("LightboxGallery", "Thumbnail grid opening into a focused lightbox preview."),
            new("PhotoGrid", "Responsive masonry/bento photographic gallery layout."),
            new("ProductGallery", "Multi-angle product showcase with thumbnail strip and zoom."),
        ],
        ["special-glass"] =
        [
            new("GlassCard", "Refractive frosted-glass surface card with directional 1px specular rim and pointer sheen."),
            new("GlassMenu", "Translucent floating glass menu with crisp active rows and optical refraction."),
            new("GlassSegmented", "Glassmorphic segmented switcher with frosted refractive sliding thumb."),
            new("GlassTabBar", "Floating frosted-glass navigation tab bar with spring-sliding glass lens."),
        ],
        ["special-illustrations"] =
        [
            new("AgentLoop", "Animated observe-think-act-reflect autonomous agent loop with comet glow trail."),
            new("BranchGraph", "Interactive branching execution/commit graph illustration."),
            new("DnsResolution", "Animated recursive DNS resolver packet flow diagram."),
            new("ObservabilityTrace", "Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map."),
            new("MixtureOfExperts", "Sparse MoE token router with glowing probability ribbons and photon trails."),
            new("ModelTraining", "Live loss curve & gradient descent step training diagram."),
            new("PromptCache", "Prefix KV-cache hit/miss latency savings visualizer."),
            new("ReasoningTree", "Tree-of-thought branching candidate exploration diagram."),
            new("SpeculativeDecoding", "Draft vs. verifier parallel verification laser beam speculative decoding diagram."),
        ],
        ["special-loaders"] =
        [
            new("BlackHole", "Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion."),
            new("ShatterButton", "Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo."),
            new("ArmingSwitch", "Guarded two-step safety arming switch for critical actions."),
            new("CelebrateButton", "Confetti-bursting milestone confirmation button."),
            new("ChargeSession", "EV/battery charging progress session readout with pulse."),
            new("DotMatrixLoader", "Animated LED dot-matrix progress pattern loader."),
            new("FeedbackMorph", "Button morphing seamlessly into thumbs/rating feedback pill."),
            new("MorphLoader", "Geometric shape-shifting spring loading indicator."),
            new("PadlockToggle", "Animated shackle padlock lock/unlock security toggle."),
            new("SkeletonMorph", "Shimmer skeleton smoothly crossfading into loaded content."),
            new("SlideToConfirm", "Swipe-across rail trigger preventing accidental confirmation."),
            new("StretchRefresh", "Elastic pull-down stretch-to-refresh spring indicator."),
        ],
        ["special-playful"] =
        [
            new("OrbitLogos", "Concentric rotating brand emblem rings with interactive detail card."),
            new("PageCurl", "Interactive corner-peeling page curl preview card."),
            new("PrizeWheel", "Spinnable segmented reward wheel with pointer deceleration."),
            new("SpoilerDust", "Particle-masked spoiler reveal clearing on click."),
            new("StickerPeel", "Peelable glossy vinyl sticker with curl shadow."),
            new("TicketTear", "Perforated event ticket that tears cleanly along its seam."),
        ],
        ["special-surfaces"] =
        [
            new("HoloCard", "Pointer-tilting 5:7 rainbow holographic foil collector pass with parallax glitter."),
            new("CardMirrorForm", "Payment form mirroring live onto a realistic card that flips to show the CVV on focus, with animated brand detection."),
            new("CardToArticle", "Summary card expanding smoothly into a full editorial article."),
            new("ControlCenter", "Compact quick-settings tile grid inspired by OS control centers."),
            new("LinkUnfurl", "Rich URL preview unfurl card with metadata and favicon."),
            new("SheetStack", "Layered depth-scaled stacked modal sheets."),
            new("WalletStack", "Interactive vertical stack of layered pass/payment cards."),
        ],
        ["special-type"] =
        [
            new("CodeMagicMove", "Keynote-style Magic Move token diff animator for code slides."),
            new("KeycapKeyboard", "Interactive 3D mechanical keycap row highlighting pressed keys."),
            new("SandText", "Particle-dispersing kinetic sand typography canvas."),
            new("TypewriterTerminal", "Scripted streaming typewriter CLI playback block."),
        ],
        ["special-controls"] =
        [
            new("UndoToast", "Actionable countdown undo toast bar with vector ring sweep."),
            new("TocProgress", "Scroll-linked reading progress table-of-contents rail."),
            new("ConfirmPopover", "Compact anchored destructive confirmation popover."),
            new("WindowRange", "Sliding time-window range selector with live area chart."),
        ],
    };
    public static readonly Dictionary<string, SpecialCatalogItem[]> SpecialAiGroups = new(StringComparer.OrdinalIgnoreCase)
    {
        ["special-ai-agents"] =
        [
            new("AgentCursor", "Live collaborative AI agent cursor with action badge."),
            new("AgentHandoff", "Visual handoff card between specialized agents."),
            new("AgentPlan", "Step-by-step executable agent plan checklist."),
            new("AgentStatus", "Compact live agent activity status pill."),
            new("AgentTimeline", "Chronological trace of agent steps, latency and tokens."),
            new("AiWorkflow", "Multi-stage AI pipeline status and node preview."),
            new("ReasoningBlock", "Collapsible chain-of-thought reasoning disclosure block."),
            new("ToolCall", "Expandable structured tool invocation arguments & result card."),
            new("TrainingRun", "Live fine-tuning run telemetry, epoch and loss readout."),
            new("TicketRouter", "AI support ticket triage and confidence routing card."),
        ],
        ["special-ai-chat-assist"] =
        [
            new("AiCommandPalette", "Natural-language AI action command bar."),
            new("AiSpark", "Animated AI sparkle trigger button and aura."),
            new("AiTranslate", "Side-by-side live AI language translation widget."),
            new("AskYourData", "Natural-language-to-SQL / chart data Q&A prompt card."),
            new("DictationButton", "Voice-to-text microphone dictation trigger with waveform."),
            new("GhostText", "Inline tab-to-accept predictive ghost-text completion."),
            new("MeetingSummary", "Structured AI meeting recap with decisions and action items."),
            new("ReplyDraft", "Suggested AI email/chat reply draft with quick insert."),
            new("ResponseFeedback", "Compact thumbs-up/down and reason tag rating bar."),
            new("SpeechPlayer", "Text-to-speech playback strip with sentence highlight."),
            new("StarterPrompts", "Grid of clickable starter prompt suggestion pills."),
        ],
        ["special-ai-creative-code"] =
        [
            new("CodeSuggestion", "Inline AI code diff suggestion with Accept / Reject."),
            new("DesignToCode", "Visual wireframe-to-code generation preview panel."),
            new("EnrichColumn", "Spreadsheet column AI batch enrichment progress card."),
            new("ImageGeneration", "Diffusion denoising progress preview and prompt bar."),
            new("ImageReveal", "Progressive blur-to-sharp generated artwork reveal."),
            new("PiiRedaction", "Interactive PII entity detection and one-click redaction preview."),
            new("SketchToImage", "Live rough-sketch-to-rendered-image transformation card."),
            new("SmartFormFill", "AI auto-fill preview populating structured form fields."),
            new("SourceCards", "Cited web/document source cards with relevance scores."),
            new("TldrToggle", "One-click toggle switching between full copy and TL;DR summary."),
            new("ToneTuner", "Interactive writing tone adjuster (Concise / Friendly / Formal)."),
        ],
        ["special-ai-mascots"] =
        [
            new("AiMascot", "Expressive animated Arc AI assistant character."),
            new("BuildingBlocks", "Animated modular AI capability stack illustration."),
            new("CubeMascot", "Geometric isometric cube companion with mood states."),
            new("GhostMascot", "Playful floating ghost assistant with reactive eyes."),
            new("PixelMascot", "Retro pixel-art AI sprite mascot with idle animation."),
        ],
        ["special-ai-platform"] =
        [
            new("ConnectorSetup", "OAuth/API data connector configuration card."),
            new("ContextWindow", "Token budget meter visualizing system, prompt and history usage."),
            new("GenerationStats", "Tokens/sec, TTFT and total cost telemetry strip."),
            new("InstallSnippet", "Tabbed CLI / NuGet / SDK install snippet card."),
            new("LiveVisitors", "Real-time active users presence counter badge."),
            new("LlmCostCalculator", "Interactive input/output token pricing estimator."),
            new("ModelCard", "LLM capability card with context length, speed and pricing."),
            new("ProviderKeys", "API key vault selector for OpenAI, Anthropic, Google and local models."),
            new("ProviderStatus", "Live inference endpoint latency and uptime status list."),
            new("ReferralCard", "Credit referral invite card with copyable link."),
            new("SocialProofToast", "Live signup/adoption social proof notification toast."),
            new("TeamSwitcher", "Workspace/organization switcher pill with plan badges."),
            new("TrialBanner", "Free trial remaining days & credits callout banner."),
            new("UpgradePrompt", "Contextual plan upgrade card unlocking higher AI quotas."),
        ],
    };
}
