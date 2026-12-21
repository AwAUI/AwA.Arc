using System;
using System.Collections.Generic;
using AwA.Arc.AdvancedCharts;
using AwAUI.UI;

namespace AwA.Arc.Blocks;

/// <summary>Registers all bundled Tailwind stylesheets across every <c>AwA.Arc.Blocks.*</c> package.</summary>
public static class ArcBlocksControls
{
    public static void Register()
    {
        ArcControls.Register();
        ArcAdvancedChartsControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksAiControls.Register();
        ArcBlocksAnalyticsControls.Register();
        ArcBlocksAppControls.Register();
        ArcBlocksMarketingControls.Register();
        ArcBlocksScreensControls.Register();
    }
}

/// <summary>
/// AOT-safe static factory registry mapping every <see cref="BlockCatalog.AllBlocks"/> class name (all 145 primary
/// blocks/screens + 8 companion blocks = 153 components) to a parameterless AwAUI <see cref="Node"/> constructor.
/// </summary>
public static class BlockRegistry
{
    private static readonly IReadOnlyDictionary<string, Func<Node>> s_factories =
        new Dictionary<string, Func<Node>>(StringComparer.Ordinal)
        {
            // Analytics (13)
            ["KpiDrilldown"] = static () => new KpiDrilldown(),
            ["MetricExplorer"] = static () => new MetricExplorer(),
            ["RevenueExplorer"] = static () => new RevenueExplorer(),
            ["MrrWaterfall"] = static () => new MrrWaterfall(),
            ["CohortRetention"] = static () => new CohortRetention(),
            ["UsageForecast"] = static () => new UsageForecast(),
            ["JourneyFlow"] = static () => new JourneyFlow(),
            ["UptimeStatus"] = static () => new UptimeStatus(),
            ["PivotBuilder"] = static () => new PivotBuilder(),
            ["ChoroplethExplorer"] = static () => new ChoroplethExplorer(),
            ["ConnectedScatter"] = static () => new ConnectedScatter(),
            ["HorizonChart"] = static () => new HorizonChart(),
            ["AccountHealth"] = static () => new AccountHealth(),

            // Finance (1)
            ["BudgetVariance"] = static () => new BudgetVariance(),

            // LineCharts (2)
            ["SmallMultiples"] = static () => new SmallMultiples(),
            ["LineReplay"] = static () => new LineReplay(),

            // Showpieces (6)
            ["ActivityTerrain"] = static () => new ActivityTerrain(),
            ["RevenueGlobe"] = static () => new RevenueGlobe(),
            ["CustomerGalaxy"] = static () => new CustomerGalaxy(),
            ["SemanticZoom"] = static () => new SemanticZoom(),
            ["LayoutMorph"] = static () => new LayoutMorph(),
            ["ExplodedView"] = static () => new ExplodedView(),

            // AI (21 = 18 primary + 3 ModelPicker companions)
            ["AiChat"] = static () => new AiChat(),
            ["AiComposer"] = static () => new AiComposer(),
            ["AiAnswer"] = static () => new AiAnswer(),
            ["ModelPicker"] = static () => new ModelPicker(),
            ["ModelMenu"] = static () => new ModelMenu(),
            ["ModelPill"] = static () => new ModelPill(),
            ["ModelSummary"] = static () => new ModelSummary(),
            ["ModelArena"] = static () => new ModelArena(),
            ["PromptStudio"] = static () => new PromptStudio(),
            ["DocumentExtraction"] = static () => new DocumentExtraction(),
            ["AgentMemory"] = static () => new AgentMemory(),
            ["AiSidePanel"] = static () => new AiSidePanel(),
            ["AiInlineEdit"] = static () => new AiInlineEdit(),
            ["ResearchRun"] = static () => new ResearchRun(),
            ["AiInsightCard"] = static () => new AiInsightCard(),
            ["CatchUp"] = static () => new CatchUp(),
            ["AiFeatureLaunch"] = static () => new AiFeatureLaunch(),
            ["AiSearchBar"] = static () => new AiSearchBar(),
            ["AiSetupWizard"] = static () => new AiSetupWizard(),
            ["CallInsights"] = static () => new CallInsights(),
            ["LeadScoring"] = static () => new LeadScoring(),

            // Agents (10)
            ["AgentRun"] = static () => new AgentRun(),
            ["AgentTasks"] = static () => new AgentTasks(),
            ["AgentApprovals"] = static () => new AgentApprovals(),
            ["AgentRoutines"] = static () => new AgentRoutines(),
            ["AgentOrchestrator"] = static () => new AgentOrchestrator(),
            ["McpServers"] = static () => new McpServers(),
            ["KnowledgeBase"] = static () => new KnowledgeBase(),
            ["EvalSuite"] = static () => new EvalSuite(),
            ["AgentBuilder"] = static () => new AgentBuilder(),
            ["AgentGallery"] = static () => new AgentGallery(),

            // AppShell (9)
            ["Sidebar"] = static () => new Sidebar(),
            ["PageHeader"] = static () => new PageHeader(),
            ["CommandPalette"] = static () => new CommandPalette(),
            ["NotificationCenter"] = static () => new NotificationCenter(),
            ["SelectionToolbar"] = static () => new SelectionToolbar(),
            ["EmptyStates"] = static () => new EmptyStates(),
            ["SearchResults"] = static () => new SearchResults(),
            ["DocsSidebar"] = static () => new DocsSidebar(),
            ["InboxSidebar"] = static () => new InboxSidebar(),

            // Auth (11 = 6 primary + 5 companions)
            ["Login"] = static () => new Login(),
            ["LoginCentered"] = static () => new LoginCentered(),
            ["LoginImmersive"] = static () => new LoginImmersive(),
            ["LoginSplit"] = static () => new LoginSplit(),
            ["SignIn"] = static () => new SignIn(),
            ["SignupForm"] = static () => new SignupForm(),
            ["OnboardingIllustration"] = static () => new OnboardingIllustration(),
            ["OtpInput"] = static () => new OtpInput(),
            ["MultiStepForm"] = static () => new MultiStepForm(),
            ["TwoFactorSetup"] = static () => new TwoFactorSetup(),
            ["MagicLinkSignIn"] = static () => new MagicLinkSignIn(),
            ["OnboardingTour"] = static () => new OnboardingTour(),
            ["GlassSplitSignIn"] = static () => new GlassSplitSignIn(),

            // Settings (8)
            ["SettingsPage"] = static () => new SettingsPage(),
            ["SettingsCommand"] = static () => new SettingsCommand(),
            ["SecuritySettings"] = static () => new SecuritySettings(),
            ["BillingOverview"] = static () => new BillingOverview(),
            ["UsageBilling"] = static () => new UsageBilling(),
            ["CancelFlow"] = static () => new CancelFlow(),
            ["OnboardingSurvey"] = static () => new OnboardingSurvey(),
            ["SpendAlert"] = static () => new SpendAlert(),
            ["NotificationPreferences"] = static () => new NotificationPreferences(),

            // People (4)
            ["TeamMembers"] = static () => new TeamMembers(),
            ["InvitePeople"] = static () => new InvitePeople(),
            ["RolesPermissions"] = static () => new RolesPermissions(),
            ["ProfilePage"] = static () => new ProfilePage(),

            // Developer (8)
            ["ApiKeys"] = static () => new ApiKeys(),
            ["Webhooks"] = static () => new Webhooks(),
            ["Integrations"] = static () => new Integrations(),
            ["ImportWizard"] = static () => new ImportWizard(),
            ["EnvVariables"] = static () => new EnvVariables(),
            ["CodeReview"] = static () => new CodeReview(),
            ["DomainVerify"] = static () => new DomainVerify(),
            ["WebhookTester"] = static () => new WebhookTester(),

            // Pricing (8)
            ["PlanComparison"] = static () => new PlanComparison(),
            ["PricingCalculator"] = static () => new PricingCalculator(),
            ["UsagePricing"] = static () => new UsagePricing(),
            ["CartDrawer"] = static () => new CartDrawer(),
            ["CheckoutSummary"] = static () => new CheckoutSummary(),
            ["LiveCheckout"] = static () => new LiveCheckout(),
            ["SeatManager"] = static () => new SeatManager(),
            ["CreditTopUp"] = static () => new CreditTopUp(),

            // Commerce (4)
            ["WalletCard"] = static () => new WalletCard(),
            ["DeliveryTracker"] = static () => new DeliveryTracker(),
            ["SeatMap"] = static () => new SeatMap(),
            ["TurntableViewer"] = static () => new TurntableViewer(),

            // Support (3)
            ["ActivityFeed"] = static () => new ActivityFeed(),
            ["SupportWidget"] = static () => new SupportWidget(),
            ["FeatureVoting"] = static () => new FeatureVoting(),

            // Media (2)
            ["FileUpload"] = static () => new FileUpload(),
            ["MediaPlayer"] = static () => new MediaPlayer(),

            // Projects (6)
            ["AvailabilityPicker"] = static () => new AvailabilityPicker(),
            ["ReleaseReadiness"] = static () => new ReleaseReadiness(),
            ["FeedbackBoard"] = static () => new FeedbackBoard(),
            ["SmartScheduler"] = static () => new SmartScheduler(),
            ["TaskBreakdown"] = static () => new TaskBreakdown(),
            ["GoalTracker"] = static () => new GoalTracker(),

            // Heroes (3)
            ["HeroSection"] = static () => new HeroSection(),
            ["HeroSignup"] = static () => new HeroSignup(),
            ["AuroraHero"] = static () => new AuroraHero(),

            // Features (5)
            ["ScrollStory"] = static () => new ScrollStory(),
            ["SpotlightGrid"] = static () => new SpotlightGrid(),
            ["FeatureBento"] = static () => new FeatureBento(),
            ["ComparisonTable"] = static () => new ComparisonTable(),
            ["ZoomIntoUi"] = static () => new ZoomIntoUi(),

            // SocialProof (4)
            ["LogoMarquee"] = static () => new LogoMarquee(),
            ["StudioPerspectives"] = static () => new StudioPerspectives(),
            ["StatsBand"] = static () => new StatsBand(),
            ["LogoField"] = static () => new LogoField(),

            // Content (7)
            ["ChangelogFeed"] = static () => new ChangelogFeed(),
            ["FaqSection"] = static () => new FaqSection(),
            ["ContactSection"] = static () => new ContactSection(),
            ["TeamShowcase"] = static () => new TeamShowcase(),
            ["BlogGrid"] = static () => new BlogGrid(),
            ["ManifestoScroll"] = static () => new ManifestoScroll(),
            ["OfficesMap"] = static () => new OfficesMap(),

            // HeadersFooters (5)
            ["SiteHeader"] = static () => new SiteHeader(),
            ["SiteFooter"] = static () => new SiteFooter(),
            ["CtaSection"] = static () => new CtaSection(),
            ["NewsletterSignup"] = static () => new NewsletterSignup(),
            ["FooterMarquee"] = static () => new FooterMarquee(),

            // Screens (16)
            ["MetricsDashboard"] = static () => new MetricsDashboard(),
            ["MarketTerminal"] = static () => new MarketTerminal(),
            ["KanbanBoard"] = static () => new KanbanBoard(),
            ["ProjectBoard"] = static () => new ProjectBoard(),
            ["GanttTimeline"] = static () => new GanttTimeline(),
            ["WeekCalendar"] = static () => new WeekCalendar(),
            ["MonthCalendar"] = static () => new MonthCalendar(),
            ["TeamDirectory"] = static () => new TeamDirectory(),
            ["CrmContacts"] = static () => new CrmContacts(),
            ["InboxTriage"] = static () => new InboxTriage(),
            ["SupportConversation"] = static () => new SupportConversation(),
            ["HelpCenter"] = static () => new HelpCenter(),
            ["DocsSite"] = static () => new DocsSite(),
            ["ProductListing"] = static () => new ProductListing(),
            ["ProductDetail"] = static () => new ProductDetail(),
            ["InvoiceStudio"] = static () => new InvoiceStudio(),
        };

    /// <summary>Number of registered block &amp; screen factories (153).</summary>
    public static int Count => s_factories.Count;

    /// <summary>All registered class names.</summary>
    public static IEnumerable<string> ClassNames => s_factories.Keys;

    /// <summary>Returns true if <paramref name="className"/> has a registered factory.</summary>
    public static bool Contains(string className) => s_factories.ContainsKey(className);

    /// <summary>Tries to create an instance of the block or screen named <paramref name="className"/>.</summary>
    public static bool TryCreate(string className, out Node? node)
    {
        if (s_factories.TryGetValue(className, out var factory))
        {
            node = factory();
            return true;
        }
        node = null;
        return false;
    }

    /// <summary>Creates an instance of the block or screen named <paramref name="className"/>.</summary>
    public static Node Create(string className)
        => s_factories.TryGetValue(className, out var factory)
            ? factory()
            : throw new KeyNotFoundException($"Unknown AwA.Arc block or screen '{className}'.");
}
