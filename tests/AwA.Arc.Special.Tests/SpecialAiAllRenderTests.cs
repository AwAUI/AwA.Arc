using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

/// <summary>
/// Headless instantiation, mount, animation-tick, and SoftwareRenderBackend rasterization verification
/// for all 51 components in <c>AwA.Arc.Special.Ai</c>.
/// </summary>
[Collection("SpecialTheme")]
public sealed class SpecialAiAllRenderTests
{
    public static IEnumerable<object[]> AllSpecialAiComponents()
    {
        yield return ["AgentCursor", "arc-agent-cursor", new Func<Node>(() => new AgentCursor())];
        yield return ["AgentHandoff", "arc-agent-handoff", new Func<Node>(() => new AgentHandoff())];
        yield return ["AgentPlan", "arc-agent-plan", new Func<Node>(() => new AgentPlan())];
        yield return ["AgentStatus", "arc-agent-status", new Func<Node>(() => new AgentStatus())];
        yield return ["AgentTimeline", "arc-agent-timeline", new Func<Node>(() => new AgentTimeline())];
        yield return ["AiCommandPalette", "arc-ai-command-palette", new Func<Node>(() => new AiCommandPalette())];
        yield return ["AiMascot", "arc-ai-mascot", new Func<Node>(() => new AiMascot())];
        yield return ["AiSpark", "arc-ai-spark", new Func<Node>(() => new AiSpark())];
        yield return ["AiTranslate", "arc-ai-translate", new Func<Node>(() => new AiTranslate())];
        yield return ["AiWorkflow", "arc-ai-workflow", new Func<Node>(() => new AiWorkflow())];
        yield return ["AskYourData", "arc-ask-your-data", new Func<Node>(() => new AskYourData())];
        yield return ["BuildingBlocks", "arc-building-blocks", new Func<Node>(() => new BuildingBlocks())];
        yield return ["CodeSuggestion", "arc-code-suggestion", new Func<Node>(() => new CodeSuggestion())];
        yield return ["ConnectorSetup", "arc-connector-setup", new Func<Node>(() => new ConnectorSetup())];
        yield return ["ContextWindow", "arc-context-window", new Func<Node>(() => new ContextWindow())];
        yield return ["CubeMascot", "arc-cube-mascot", new Func<Node>(() => new CubeMascot())];
        yield return ["DesignToCode", "arc-design-to-code", new Func<Node>(() => new DesignToCode())];

        yield return ["DictationButton", "arc-dictation-button", new Func<Node>(() => new DictationButton())];
        yield return ["EnrichColumn", "arc-enrich-column", new Func<Node>(() => new EnrichColumn())];
        yield return ["GenerationStats", "arc-generation-stats", new Func<Node>(() => new GenerationStats())];
        yield return ["GhostMascot", "arc-ghost-mascot", new Func<Node>(() => new GhostMascot())];
        yield return ["GhostText", "arc-ghost-text", new Func<Node>(() => new GhostText())];
        yield return ["ImageGeneration", "arc-image-generation", new Func<Node>(() => new ImageGeneration())];
        yield return ["ImageReveal", "arc-image-reveal", new Func<Node>(() => new ImageReveal())];
        yield return ["InstallSnippet", "arc-install-snippet", new Func<Node>(() => new InstallSnippet())];
        yield return ["LiveVisitors", "arc-live-visitors", new Func<Node>(() => new LiveVisitors())];
        yield return ["LlmCostCalculator", "arc-llm-cost-calculator", new Func<Node>(() => new LlmCostCalculator())];
        yield return ["MeetingSummary", "arc-meeting-summary", new Func<Node>(() => new MeetingSummary())];
        yield return ["ModelCard", "arc-model-card", new Func<Node>(() => new ModelCard())];
        yield return ["PiiRedaction", "arc-pii-redaction", new Func<Node>(() => new PiiRedaction())];
        yield return ["PixelMascot", "arc-pixel-mascot", new Func<Node>(() => new PixelMascot())];
        yield return ["ProviderKeys", "arc-provider-keys", new Func<Node>(() => new ProviderKeys())];
        yield return ["ProviderStatus", "arc-provider-status", new Func<Node>(() => new ProviderStatus())];
        yield return ["ReasoningBlock", "arc-reasoning-block", new Func<Node>(() => new ReasoningBlock())];

        yield return ["ReferralCard", "arc-referral-card", new Func<Node>(() => new ReferralCard())];
        yield return ["ReplyDraft", "arc-reply-draft", new Func<Node>(() => new ReplyDraft())];
        yield return ["ResponseFeedback", "arc-response-feedback", new Func<Node>(() => new ResponseFeedback())];
        yield return ["SketchToImage", "arc-sketch-to-image", new Func<Node>(() => new SketchToImage())];
        yield return ["SmartFormFill", "arc-smart-form-fill", new Func<Node>(() => new SmartFormFill())];
        yield return ["SocialProofToast", "arc-social-proof-toast", new Func<Node>(() => new SocialProofToast())];
        yield return ["SourceCards", "arc-source-cards", new Func<Node>(() => new SourceCards())];
        yield return ["SpeechPlayer", "arc-speech-player", new Func<Node>(() => new SpeechPlayer())];
        yield return ["StarterPrompts", "arc-starter-prompts", new Func<Node>(() => new StarterPrompts())];
        yield return ["TeamSwitcher", "arc-team-switcher", new Func<Node>(() => new TeamSwitcher())];
        yield return ["TicketRouter", "arc-ticket-router", new Func<Node>(() => new TicketRouter())];
        yield return ["TldrToggle", "arc-tldr-toggle", new Func<Node>(() => new TldrToggle())];
        yield return ["ToneTuner", "arc-tone-tuner", new Func<Node>(() => new ToneTuner())];
        yield return ["ToolCall", "arc-tool-call", new Func<Node>(() => new ToolCall())];
        yield return ["TrainingRun", "arc-training-run", new Func<Node>(() => new TrainingRun())];
        yield return ["TrialBanner", "arc-trial-banner", new Func<Node>(() => new TrialBanner())];
        yield return ["UpgradePrompt", "arc-upgrade-prompt", new Func<Node>(() => new UpgradePrompt())];
    }

    [Fact]
    public void CatalogCount_CoversAll51SpecialAiComponents()
    {
        Assert.Equal(51, AllSpecialAiComponents().Count());
    }

    [Theory]
    [MemberData(nameof(AllSpecialAiComponents))]
    public void SpecialAiComponent_MountsTicksAndSoftwareRendersCleanly(string name, string expectedSlot, Func<Node> factory)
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
