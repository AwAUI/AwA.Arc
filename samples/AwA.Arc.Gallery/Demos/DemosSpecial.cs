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
                new("NowPlaying", "Animated album bar & live audio visualizer pill.", static () => new NowPlaying()),
                new("VoiceOrb", "Reactive voice waveform sphere with listening/thinking states.", static () => new VoiceOrb()),
                new("VoiceRecorder", "Interactive audio capture pill with elapsed timer and level meter.", static () => new VoiceRecorder()),
            ],
            ["special-cursor"] =
            [
                new("CursorTrailDraw", "Freehand fading ink trail canvas following pointer gestures.", static () => new CursorTrailDraw()),
                new("DotGrid", "Interactive matrix of dots repelled and illuminated by the pointer.", static () => new DotGrid()),
                new("GestureOnboarding", "Animated pointer/touch gesture cue for first-run walkthroughs.", static () => new GestureOnboarding()),
                new("GravityWell", "Orbital particle canvas drawn toward pointer gravity wells.", static () => new GravityWell()),
                new("ImageTrail", "Kinetic stack of preview frames trailing behind cursor movement.", static () => new ImageTrail()),
                new("InkFluid", "Organic fluid ink ripple surface reacting to pointer strokes.", static () => new InkFluid()),
            ],
            ["special-data"] =
            [
                new("ActivityRings", "Concentric fitness-style multi-ring completion gauges.", static () => new ActivityRings()),
                new("BookingPill", "Compact interactive reservation pill with slot confirmation.", static () => new BookingPill()),
                new("DateReel", "Tactile horizontal scrolling date picker reel.", static () => new DateReel()),
                new("TimeDial", "Rotary circular time dial with radial hand selection.", static () => new TimeDial()),
            ],
            ["special-docks-tabs"] =
            [
                new("ActionMorph", "Morphing toolbar pill expanding from icon into contextual actions.", static () => new ActionMorph()),
                new("GooeyMenu", "Liquid-fused floating action menu fanning sub-items.", static () => new GooeyMenu()),
                new("LiquidTabBar", "Fluid spring-interpolated tab bar with gliding indicator.", static () => new LiquidTabBar()),
                new("MagnifyDock", "macOS-inspired proximity-magnified icon dock.", static () => new MagnifyDock()),
                new("MorphNav", "Navigation capsule morphing cleanly between active routes.", static () => new MorphNav()),
                new("OrbitMenu", "Radial orbital command wheel with spring-deployed actions.", static () => new OrbitMenu()),
                new("ShareSheet", "Expandable share targets bar with quick copy confirmation.", static () => new ShareSheet()),
                new("ToolDock", "Floating studio tool palette with active tool indicator.", static () => new ToolDock()),
            ],
            ["special-galleries"] =
            [
                new("CoverFlow", "3D perspective album/card cover-flow carousel.", static () => new CoverFlow()),
                new("FolderStack", "Interactive layered folder preview fanning cards on hover/click.", static () => new FolderStack()),
                new("InfiniteMoodboard", "Pannable spatial moodboard canvas of curated visual tiles.", static () => new InfiniteMoodboard()),
                new("LightboxGallery", "Thumbnail grid opening into a focused lightbox preview.", static () => new LightboxGallery()),
                new("PhotoGrid", "Responsive masonry/bento photographic gallery layout.", static () => new PhotoGrid()),
                new("ProductGallery", "Multi-angle product showcase with thumbnail strip and zoom.", static () => new ProductGallery()),
            ],
            ["special-glass"] =
            [
                new("GlassCard", "Refractive frosted-glass surface card with specular rim highlight.", static () => new GlassCard()),
                new("GlassMenu", "Translucent floating glass menu with crisp active rows.", static () => new GlassMenu()),
                new("GlassSegmented", "Glassmorphic segmented switcher with frosted sliding thumb.", static () => new GlassSegmented()),
                new("GlassTabBar", "Floating frosted-glass navigation tab bar.", static () => new GlassTabBar()),
            ],
            ["special-illustrations"] =
            [
                new("AgentLoop", "Animated observe-think-act-reflect autonomous agent loop diagram.", static () => new AgentLoop()),
                new("BranchGraph", "Interactive branching execution/commit graph illustration.", static () => new BranchGraph()),
                new("DnsResolution", "Animated recursive DNS resolver packet flow diagram.", static () => new DnsResolution()),
                new("MixtureOfExperts", "Token routing visualization across sparse MoE expert layers.", static () => new MixtureOfExperts()),
                new("ModelTraining", "Live loss curve & gradient descent step training diagram.", static () => new ModelTraining()),
                new("PromptCache", "Prefix KV-cache hit/miss latency savings visualizer.", static () => new PromptCache()),
                new("ReasoningTree", "Tree-of-thought branching candidate exploration diagram.", static () => new ReasoningTree()),
                new("SpeculativeDecoding", "Draft vs. verifier token acceptance speculative decoding diagram.", static () => new SpeculativeDecoding()),
            ],
            ["special-loaders"] =
            [
                new("ArmingSwitch", "Guarded two-step safety arming switch for critical actions.", static () => new ArmingSwitch()),
                new("BlackHole", "Gravitational vortex particle ingestion loader.", static () => new BlackHole()),
                new("CelebrateButton", "Confetti-bursting milestone confirmation button.", static () => new CelebrateButton()),
                new("ChargeSession", "EV/battery charging progress session readout with pulse.", static () => new ChargeSession()),
                new("DotMatrixLoader", "Animated LED dot-matrix progress pattern loader.", static () => new DotMatrixLoader()),
                new("FeedbackMorph", "Button morphing seamlessly into thumbs/rating feedback pill.", static () => new FeedbackMorph()),
                new("MorphLoader", "Geometric shape-shifting spring loading indicator.", static () => new MorphLoader()),
                new("PadlockToggle", "Animated shackle padlock lock/unlock security toggle.", static () => new PadlockToggle()),
                new("SkeletonMorph", "Shimmer skeleton smoothly crossfading into loaded content.", static () => new SkeletonMorph()),
                new("SlideToConfirm", "Swipe-across rail trigger preventing accidental confirmation.", static () => new SlideToConfirm()),
                new("StretchRefresh", "Elastic pull-down stretch-to-refresh spring indicator.", static () => new StretchRefresh()),
            ],
            ["special-playful"] =
            [
                new("OrbitLogos", "Concentric rotating brand emblem rings.", static () => new OrbitLogos()),
                new("PageCurl", "Interactive corner-peeling page curl preview card.", static () => new PageCurl()),
                new("PrizeWheel", "Spinnable segmented reward wheel with pointer deceleration.", static () => new PrizeWheel()),
                new("SpoilerDust", "Particle-masked spoiler reveal clearing on click.", static () => new SpoilerDust()),
                new("StickerPeel", "Peelable glossy vinyl sticker with curl shadow.", static () => new StickerPeel()),
                new("TicketTear", "Perforated event ticket that tears cleanly along its seam.", static () => new TicketTear()),
            ],
            ["special-surfaces"] =
            [
                new("CardToArticle", "Summary card expanding smoothly into a full editorial article.", static () => new CardToArticle()),
                new("ControlCenter", "Compact quick-settings tile grid inspired by OS control centers.", static () => new ControlCenter()),
                new("HoloCard", "Pointer-tilting holographic foil collector card.", static () => new HoloCard()),
                new("LinkUnfurl", "Rich URL preview unfurl card with metadata and favicon.", static () => new LinkUnfurl()),
                new("SheetStack", "Layered depth-scaled stacked modal sheets.", static () => new SheetStack()),
                new("WalletStack", "Interactive vertical stack of layered pass/payment cards.", static () => new WalletStack()),
            ],
            ["special-type"] =
            [
                new("CodeMagicMove", "Keynote-style Magic Move token diff animator for code slides.", static () => new CodeMagicMove()),
                new("KeycapKeyboard", "Interactive 3D mechanical keycap row highlighting pressed keys.", static () => new KeycapKeyboard()),
                new("SandText", "Particle-dispersing kinetic sand typography canvas.", static () => new SandText()),
                new("TypewriterTerminal", "Scripted streaming typewriter CLI playback block.", static () => new TypewriterTerminal()),
            ],
            ["special-controls"] =
            [
                new("UndoToast", "Actionable countdown undo toast bar with progress sweep.", static () => new UndoToast()),
                new("TocProgress", "Scroll-linked reading progress table-of-contents pill.", static () => new TocProgress()),
                new("ConfirmPopover", "Compact anchored destructive confirmation popover.", static () => new ConfirmPopover()),
                new("WindowRange", "Sliding time-window range selector with handles.", static () => new WindowRange()),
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
            var item = Items[i];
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
