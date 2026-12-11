using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests;

/// <summary>
/// Interactive behavioral tests across <c>AwA.Arc.Special.Ai</c> covering agents, mascots,
/// model/provider management, redaction, cost calculation, drafting, and growth cards.
/// </summary>
[Collection("SpecialTheme")]
public sealed class SpecialAiInteractionsTests
{
    [Fact]
    public void Agents_Plan_Status_Handoff_Timeline_Workflow_InteractCleanly()
    {
        // AgentPlan: approve plan
        using (var host = new SpecialTestHost())
        {
            bool approved = false;
            host.Mount(new AgentPlan { OnApproved = _ => approved = true });
            host.Click(host.FindBySlot("arc-agent-plan-approve")!);
            Assert.True(approved);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }

        // AgentStatus: pause active run & collapse/expand drawer
        using (var host = new SpecialTestHost())
        {
            host.Mount(new AgentStatus { Status = AgentStatusRunState.Running, DefaultExpanded = true });
            host.Click(host.FindBySlot("arc-agent-status-pause")!);
            host.Click(host.FindBySlot("arc-agent-status-toggle")!);
            Assert.Empty(host.Diagnostics);
        }

        // AgentHandoff: toggle summary & request human transfer
        using (var host = new SpecialTestHost())
        {
            bool requested = false;
            host.Mount(new AgentHandoff { OnHumanRequested = () => requested = true });
            host.Click(host.FindBySlot("arc-agent-handoff-transfer")!);
            Assert.True(requested);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }

        // AiWorkflow: add step via picker & run
        using (var host = new SpecialTestHost())
        {
            host.Mount(new AiWorkflow());
            int beforeSteps = host.FindAllBySlot("arc-ai-workflow-step").Count;
            host.Click(host.FindBySlot("arc-ai-workflow-add")!);
            var addCatBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Draft customer", StringComparison.Ordinal)).Last();
            host.Click(addCatBtn);
            Assert.Equal(beforeSteps + 1, host.FindAllBySlot("arc-ai-workflow-step").Count);
            host.Click(host.FindBySlot("arc-ai-workflow-run")!);
            host.AdvanceClock(300);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void MascotsAndVisuals_AiMascot_CubeMascot_GhostMascot_PixelMascot_AiSpark_RenderAcrossStates()
    {
        using var host = new SpecialTestHost();
        host.Mount(new Div
        {
            Class = "flex flex-wrap gap-6 p-6 bg-background",
            Children =
            [
                new AiMascot { Status = AiMascotStatus.Thinking },
                new CubeMascot { Status = CubeMascotStatus.Writing },
                new GhostMascot { Status = GhostMascotStatus.Listening },
                new PixelMascot { Status = PixelMascotStatus.Typing },
                new AiSpark { Status = AiSparkStatus.Thinking, Variant = AiSparkVariant.Pill },
            ],
        });

        host.AdvanceClock(480);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Code_Data_Context_Translate_Palette_Connectors_InteractCleanly()
    {
        // AiCommandPalette: switch to Ask mode
        using (var host = new SpecialTestHost())
        {
            AiCommandPaletteMode? mode = null;
            host.Mount(new AiCommandPalette { OnModeChanged = m => mode = m });
            host.Click(host.FindBySlot("arc-ai-command-palette-mode-ask")!);
            Assert.Equal(AiCommandPaletteMode.Ask, mode);
            Assert.Empty(host.Diagnostics);
        }

        // AiTranslate: switch target language
        using (var host = new SpecialTestHost())
        {
            AiTranslateLanguage? lang = null;
            host.Mount(new AiTranslate { OnLanguageChanged = (l, _) => lang = l });
            host.Click(host.FindAllBySlot("arc-ai-translate-lang")[1]);
            Assert.NotNull(lang);
            Assert.Empty(host.Diagnostics);
        }

        // AskYourData: switch to Table & toggle SQL
        using (var host = new SpecialTestHost())
        {
            AskYourDataChartKind? chart = null;
            host.Mount(new AskYourData { OnChartChanged = c => chart = c });
            host.Click(host.FindBySlot("arc-ask-your-data-table")!);
            Assert.Equal(AskYourDataChartKind.Table, chart);
            host.Click(host.FindBySlot("arc-ask-your-data-sql-toggle")!);
            Assert.Empty(host.Diagnostics);
        }

        // CodeSuggestion: accept hunk
        using (var host = new SpecialTestHost())
        {
            CodeSuggestionDecision? decision = null;
            host.Mount(new CodeSuggestion { OnDecision = (_, d) => decision = d });
            host.Click(host.FindAllBySlot("arc-code-suggestion-accept")[0]);
            Assert.Equal(CodeSuggestionDecision.Accepted, decision);
            Assert.Empty(host.Diagnostics);
        }

        // ContextWindow: add turn & compact
        using (var host = new SpecialTestHost())
        {
            host.Mount(new ContextWindow());
            host.Click(host.FindBySlot("arc-context-window-add-turn")!);
            host.Click(host.FindBySlot("arc-context-window-compact")!);
            host.AdvanceClock(300);
            Assert.Empty(host.Diagnostics);
        }

        // DesignToCode: toggle preview
        using (var host = new SpecialTestHost())
        {
            host.Mount(new DesignToCode());
            host.Click(host.FindBySlot("arc-design-to-code-view-preview")!);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Security_Models_Cost_Install_And_Telemetry_InteractCleanly()
    {
        // PiiRedactor deterministic scanner & restorer
        const string sample = "Email alice@acme.dev or call 415-555-0199.";
        var matches = PiiRedactor.Detect(sample);
        var redacted = PiiRedactor.Redact(sample, matches);
        Assert.Contains("[EMAIL_1]", redacted.SafePrompt, StringComparison.Ordinal);
        Assert.Contains("[PHONE_1]", redacted.SafePrompt, StringComparison.Ordinal);
        string restored = PiiRedactor.Restore("Contact [EMAIL_1] soon.", redacted.Entities);
        Assert.Contains("alice@acme.dev", restored, StringComparison.Ordinal);

        // PiiRedaction component toggle original
        using (var host = new SpecialTestHost())
        {
            host.Mount(new PiiRedaction());
            host.Click(host.FindBySlot("arc-pii-redaction-toggle")!);
            host.Click(host.FindBySlot("arc-pii-redaction-send")!);
            host.AdvanceClock(300);
            Assert.Empty(host.Diagnostics);
        }

        // LlmCostCalculator: deterministic pricing & preset selection
        var model = new LlmModelPrice("test", "Test", "Arc", 2.0, 8.0, 0.5);
        var usage = new LlmUsage(1000, 500, 1000);
        var cost = LlmCostCalculator.ComputeCost(model, usage, cacheHitRate: 0.5, daysPerMonth: 30);
        Assert.True(cost.Total > 0.0);
        Assert.True(cost.Cached > 0.0);

        using (var host = new SpecialTestHost())
        {
            LlmModelPrice? selected = null;
            host.Mount(new LlmCostCalculator { OnSelectedModelChanged = (m, _) => selected = m });
            host.Click(host.FindAllBySlot("arc-llm-cost-calculator-preset")[1]);
            host.Click(host.FindAllBySlot("arc-llm-cost-calculator-model")[1]);
            Assert.NotNull(selected);
            Assert.Empty(host.Diagnostics);
        }

        // InstallSnippet: switch package manager & generate API key
        using (var host = new SpecialTestHost())
        {
            InstallSnippetPackageManager? pm = null;
            string? key = null;
            host.Mount(new InstallSnippet
            {
                OnPackageManagerChanged = p => pm = p,
                OnKeyGenerated = k => key = k,
            });
            host.Click(host.FindAllBySlot("arc-install-snippet-pm")[1]);
            Assert.NotNull(pm);
            host.Click(host.FindBySlot("arc-install-snippet-generate-key")!);
            host.AdvanceClock(600);
            Assert.NotNull(key);
            Assert.Empty(host.Diagnostics);
        }

        // ProviderKeys & ProviderStatus & ModelCard & ReasoningBlock
        using (var host = new SpecialTestHost())
        {
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new ProviderKeys(),
                    new ProviderStatus(),
                    new ModelCard(),
                    new ReasoningBlock(),
                ],
            });
            host.Click(host.FindAllBySlot("arc-provider-keys-reveal")[0]);
            host.Click(host.FindAllBySlot("arc-provider-status-row")[0]);
            host.Click(host.FindAllBySlot("arc-model-card-view")[1]);
            host.Click(host.FindBySlot("arc-reasoning-block-toggle")!);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Drafting_Routing_Feedback_Media_And_Growth_InteractCleanly()
    {
        // ResponseFeedback: thumbs up & submit
        using (var host = new SpecialTestHost())
        {
            FeedbackRating? rating = null;
            FeedbackSubmission? submitted = null;
            host.Mount(new ResponseFeedback
            {
                OnRatingChanged = r => rating = r,
                OnSubmitFeedback = s => submitted = s,
            });
            host.Click(host.FindBySlot("arc-response-feedback-up")!);
            Assert.Equal(FeedbackRating.Up, rating);
            host.Click(host.FindBySlot("arc-response-feedback-submit")!);
            Assert.NotNull(submitted);
            Assert.Empty(host.Diagnostics);
        }

        // ReplyDraft, StarterPrompts, TldrToggle, ToneTuner, ToolCall
        using (var host = new SpecialTestHost(width: 960f, height: 3600f))
        {
            string? inserted = null;
            StarterPrompt? chosen = null;
            TldrMode? tldrMode = null;
            bool? toolApproved = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new ReplyDraft { OnInsert = txt => inserted = txt },
                    new StarterPrompts { OnPromptSelected = p => chosen = p },
                    new TldrToggle { OnModeChanged = m => tldrMode = m },
                    new ToneTuner(),
                    new ToolCall { OnApprove = _ => toolApproved = true },
                ],
            });
            host.Click(host.FindBySlot("arc-reply-draft-insert")!);
            Assert.NotNull(inserted);
            host.Click(host.FindAllBySlot("arc-starter-prompts-card")[0]);
            Assert.NotNull(chosen);
            var tldrModes = host.FindBySlot("arc-tldr-toggle-modes")!;
            host.Click(tldrModes.Children[1]);
            Assert.NotNull(tldrMode);
            var approveBtn = host.FindBySlot("arc-tool-call-approve");
            if (approveBtn is not null)
            {
                host.Click(approveBtn);
                Assert.True(toolApproved);
            }
            Assert.Empty(host.Diagnostics);
        }

        // TeamSwitcher, UpgradePrompt, TrialBanner, ReferralCard, SmartFormFill, SpeechPlayer, TrainingRun
        using (var host = new SpecialTestHost(width: 960f, height: 3600f))
        {
            TeamSwitcherWorkspace? switched = null;
            UpgradePromptInterval? interval = null;
            host.Mount(new Div
            {
                Class = "flex flex-col gap-4 p-4",
                Children =
                [
                    new TeamSwitcher { OnSwitch = w => switched = w },
                    new UpgradePrompt { OnIntervalChanged = i => interval = i },
                    new TrialBanner(),
                    new ReferralCard(),
                    new SpeechPlayer(),
                    new TrainingRun(),
                ],
            });
            host.Click(host.FindBySlot("arc-team-switcher-trigger")!);
            var teamItems = host.FindAllBySlot("arc-team-switcher-item");
            Assert.True(teamItems.Count >= 2);
            host.Click(teamItems[1]);
            Assert.NotNull(switched);

            var intervalEl = host.FindBySlot("arc-upgrade-prompt-interval")!;
            host.Click(intervalEl.Children[1]);
            Assert.NotNull(interval);

            host.Click(host.FindBySlot("arc-speech-player-play")!);
            host.AdvanceClock(240);
            Assert.Empty(host.Diagnostics);
        }
    }
}
