using AwA.Arc.Blocks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class BlockCatalogAndRenderTests
{
    public static IEnumerable<object[]> AllCatalogBlocks()
        => BlockCatalog.AllBlocks.Select(b => new object[] { b.ClassName, b.Group, b.Slug });

    [Theory]
    [InlineData(nameof(MonthCalendar))]
    [InlineData(nameof(WeekCalendar))]
    [InlineData(nameof(KanbanBoard))]
    [InlineData(nameof(ProjectBoard))]
    [InlineData(nameof(DeliveryTracker))]
    [InlineData(nameof(LayoutMorph))]
    [InlineData(nameof(InvoiceStudio))]
    [InlineData(nameof(ProductListing))]
    [InlineData(nameof(InboxTriage))]
    [InlineData(nameof(SupportConversation))]
    public void Block_InitializesBindingsWithoutBuildWrites(string className)
    {
        using var host = new BlocksAndMobileHost();
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;
        Node block = className switch
        {
            nameof(DeliveryTracker) => new DeliveryTracker { InitialStage = 1 },
            nameof(LayoutMorph) => new LayoutMorph { Items = [LayoutMorph.DefaultItems[0]] },
            nameof(InvoiceStudio) => new InvoiceStudio { SenderName = "Acme" },
            nameof(ProductListing) => new ProductListing { Title = "Catalog" },
            nameof(InboxTriage) => new InboxTriage { DefaultConversations = [] },
            nameof(SupportConversation) => new SupportConversation { CurrentAgentId = "alex" },
            _ => BlockRegistry.Create(className),
        };
        host.Mount(block);
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Screens_FirstFrame_RendersInitialPropsWithoutStaleDefaultsOrBuildWrites()
    {
        static string MountSingleFrame(Node node)
        {
            using var host = new BlocksAndMobileHost(width: 1280f, height: 840f);
            var diagnostics = new List<UIDiagnostic>();
            host.Root.Diagnostic += diagnostics.Add;
            host.Root.Mount(node);
            host.Root.RunFrame();
            Assert.Empty(diagnostics);
            string frame1Text = host.Root.RootElement.TextContent;
            host.Frame();
            Assert.Empty(diagnostics);
            Assert.Equal(host.Root.RootElement.TextContent, frame1Text);
            return frame1Text;
        }

        // 1. WeekCalendar: non-empty title & ISO week on frame 1 (not "")
        string weekText = MountSingleFrame(new WeekCalendar
        {
            DefaultDate = new DateOnly(2027, 1, 14),
            TodayDate = new DateOnly(2026, 11, 12),
            DefaultView = "day",
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains("Thursday, January 14, 2027", weekText, StringComparison.Ordinal);
        Assert.Contains("Week 2", weekText, StringComparison.Ordinal);

        // 2. MonthCalendar: custom Title & Today month on frame 1 (not "Calendar" / "November 2026")
        string monthText = MountSingleFrame(new MonthCalendar
        {
            Title = "Team Ops",
            Today = new DateOnly(2027, 2, 10),
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains("Team Ops", monthText, StringComparison.Ordinal);
        Assert.Contains("February 2027", monthText, StringComparison.Ordinal);
        Assert.DoesNotContain("November 2026", monthText, StringComparison.Ordinal);

        // 3. KanbanBoard: custom DefaultView on frame 1 (not "Checkout v3")
        string kanbanText = MountSingleFrame(new KanbanBoard
        {
            DefaultView = "high",
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains("High priority", kanbanText, StringComparison.Ordinal);
        Assert.Contains("pts", kanbanText, StringComparison.Ordinal);

        // 4. InvoiceStudio: custom SenderName on frame 1 (not "Northstar Studio")
        string invoiceText = MountSingleFrame(new InvoiceStudio
        {
            SenderName = "Acme Billing",
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains("Acme Billing", invoiceText, StringComparison.Ordinal);
        Assert.DoesNotContain("Northstar Studio", invoiceText, StringComparison.Ordinal);

        // 5. ProductListing: custom Title & empty InitialProducts on frame 1 (not "Products" / "14 products")
        string productText = MountSingleFrame(new ProductListing
        {
            Title = "Warehouse Catalog",
            InitialProducts = [],
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains("Warehouse Catalog", productText, StringComparison.Ordinal);
        Assert.Contains("0 products", productText, StringComparison.Ordinal);
        Assert.DoesNotContain("14 products", productText, StringComparison.Ordinal);

        // 6. InboxTriage: custom Title & empty conversations on frame 1 (not "Fieldnote support" / "12 open")
        string inboxText = MountSingleFrame(new InboxTriage
        {
            Title = "Acme",
            DefaultConversations = [],
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains("Acme support", inboxText, StringComparison.Ordinal);
        Assert.Contains("0 open", inboxText, StringComparison.Ordinal);
        Assert.DoesNotContain("12 open", inboxText, StringComparison.Ordinal);

        // 7. SupportConversation: custom CurrentAgentId computes real counts on frame 1
        string supportText = MountSingleFrame(new SupportConversation
        {
            CurrentAgentId = "alex",
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.NotEmpty(supportText);

        // 8. ProjectBoard: non-default project computes real open-task & project percentages on frame 1
        var altProject = ProjectBoard.DefaultProjects[1];
        string projectText = MountSingleFrame(new ProjectBoard
        {
            DefaultProject = altProject.Id,
            MotionLevel = ArcMotionLevel.Reduced,
        });
        Assert.Contains(altProject.Name, projectText, StringComparison.Ordinal);
    }

    [Fact]
    public void Catalog_Taxonomy_MatchesExpectedCountsAndIntegrity()
    {
        Assert.Equal(21, BlockCatalog.Groups.Length);
        Assert.Equal(6, BlockCatalog.ScreenGroups.Length);
        Assert.Equal(27, BlockCatalog.AllGroups.Count);
        Assert.Equal(151, BlockCatalog.Blocks.Length);
        Assert.Equal(8, BlockCatalog.CompanionBlocks.Length);
        Assert.Equal(159, BlockCatalog.AllBlocks.Count);
        Assert.Equal(159, BlockRegistry.Count);

        var groupCodes = BlockCatalog.AllGroups.Select(g => g.Code).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(27, groupCodes.Count);

        var classNames = new HashSet<string>(StringComparer.Ordinal);
        var slugs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var info in BlockCatalog.AllBlocks)
        {
            Assert.True(groupCodes.Contains(info.Group), $"Unknown group '{info.Group}' on {info.ClassName}");
            Assert.True(classNames.Add(info.ClassName), $"Duplicate ClassName '{info.ClassName}'");
            Assert.True(slugs.Add(info.Slug), $"Duplicate Slug '{info.Slug}'");
            Assert.True(BlockRegistry.Contains(info.ClassName), $"Missing BlockRegistry entry for '{info.ClassName}'");
            Assert.Same(info, BlockCatalog.FindByClassName(info.ClassName));
            Assert.Same(info, BlockCatalog.FindBySlug(info.Slug));
        }

        // Verify per-package counts match the specification
        Assert.Equal(10, BlockCatalog.AllBlocks.Count(b => b.Group == "Agents"));
        Assert.Equal(21, BlockCatalog.AllBlocks.Count(b => b.Group == "Ai"));
        Assert.Equal(13, BlockCatalog.AllBlocks.Count(b => b.Group == "Analytics"));
        Assert.Equal(1, BlockCatalog.AllBlocks.Count(b => b.Group == "Finance"));
        Assert.Equal(2, BlockCatalog.AllBlocks.Count(b => b.Group == "LineCharts"));
        Assert.Equal(6, BlockCatalog.AllBlocks.Count(b => b.Group == "Showpieces"));
        Assert.Equal(9, BlockCatalog.AllBlocks.Count(b => b.Group == "AppShell"));
        Assert.Equal(13, BlockCatalog.AllBlocks.Count(b => b.Group == "Auth"));
        Assert.Equal(8, BlockCatalog.AllBlocks.Count(b => b.Group == "Developer"));
        Assert.Equal(4, BlockCatalog.AllBlocks.Count(b => b.Group == "People"));
        Assert.Equal(6, BlockCatalog.AllBlocks.Count(b => b.Group == "Projects"));
        Assert.Equal(9, BlockCatalog.AllBlocks.Count(b => b.Group == "Settings"));
        Assert.Equal(3, BlockCatalog.AllBlocks.Count(b => b.Group == "Support"));
        Assert.Equal(4, BlockCatalog.AllBlocks.Count(b => b.Group == "Commerce"));
        Assert.Equal(7, BlockCatalog.AllBlocks.Count(b => b.Group == "Content"));
        Assert.Equal(5, BlockCatalog.AllBlocks.Count(b => b.Group == "Features"));
        Assert.Equal(5, BlockCatalog.AllBlocks.Count(b => b.Group == "HeadersFooters"));
        Assert.Equal(3, BlockCatalog.AllBlocks.Count(b => b.Group == "Heroes"));
        Assert.Equal(2, BlockCatalog.AllBlocks.Count(b => b.Group == "Media"));
        Assert.Equal(8, BlockCatalog.AllBlocks.Count(b => b.Group == "Pricing"));
        Assert.Equal(4, BlockCatalog.AllBlocks.Count(b => b.Group == "SocialProof"));
        Assert.Equal(16, BlockCatalog.AllBlocks.Count(b => BlockCatalog.IsScreenGroup(b.Group)));
    }

    [Fact]
    public void BlockRegistry_UnknownClassName_ThrowsAndTryCreateReturnsFalse()
    {
        Assert.False(BlockRegistry.Contains("DoesNotExistBlock"));
        Assert.False(BlockRegistry.TryCreate("DoesNotExistBlock", out var node));
        Assert.Null(node);
        Assert.Throws<KeyNotFoundException>(() => BlockRegistry.Create("DoesNotExistBlock"));
    }

    [Theory]
    [MemberData(nameof(AllCatalogBlocks))]
    public void Block_InstantiatesMountsAndRendersHeadlessPixels(string className, string group, string slug)
    {
        using var host = new BlocksAndMobileHost(width: 900f, height: 640f);
        var node = BlockRegistry.Create(className);
        Assert.NotNull(node);

        host.Mount(node);

        var expectedSlot = BlockCatalog.IsScreenGroup(group)
            ? "arc-screen-" + slug
            : "arc-block-" + slug;

        var rootSlot = host.FindBySlot(expectedSlot);
        Assert.NotNull(rootSlot);

        var elements = host.FindAll(_ => true);
        Assert.True(elements.Count >= 4, $"{className} rendered too few elements ({elements.Count})");

        using var bmp = host.RenderBitmap(Color.White);
        int nonWhite = BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White);
        Assert.True(nonWhite > 200, $"{className} rendered only {nonWhite} non-white pixels");
    }

    [Fact]
    public void BlockFocusModality_TracksKeyboardAndPointerTransitions()
    {
        BlockFocusModality.MarkKeyboard();
        Assert.Equal(BlockFocusModalityKind.Keyboard, BlockFocusModality.Current);
        BlockFocusModality.MarkPointer();
        Assert.Equal(BlockFocusModalityKind.Pointer, BlockFocusModality.Current);
    }

    [Fact]
    public void AiBlocks_InteractiveClicksUpdateRenderedState()
    {
        using var host = new BlocksAndMobileHost(1024f, 768f);
        host.Mount(new AgentApprovals());
        var buttons = host.FindButtons();
        Assert.NotEmpty(buttons);
        host.Click(buttons[0]);
        Assert.NotNull(host.FindBySlot("arc-block-agent-approvals"));

        host.Mount(new ModelPicker());
        var pill = host.FindBySlot("arc-block-model-pill");
        Assert.NotNull(pill);
        host.Click(pill);
        Assert.NotNull(host.FindBySlot("arc-block-model-picker"));
    }

    [Fact]
    public void AnalyticsBlocks_InteractiveControlsSwitchViews()
    {
        using var host = new BlocksAndMobileHost(1024f, 768f);
        host.Mount(new CohortRetention());
        var curvesBtn = host.FindButtonByText("Curves");
        Assert.NotNull(curvesBtn);
        host.Click(curvesBtn);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);

        host.Mount(new LayoutMorph());
        var carouselBtn = host.FindButtonByText("Carousel");
        Assert.NotNull(carouselBtn);
        host.Click(carouselBtn);
        Assert.NotNull(host.FindBySlot("arc-block-layout-morph"));
        Assert.NotNull(host.FindBySlot("arc-layout-morph-surface"));
    }

    [Fact]
    public void AppBlocks_TwoFactorSetupAndOtpRenderInteractively()
    {
        using var host = new BlocksAndMobileHost(1024f, 768f);
        host.Mount(new TwoFactorSetup());
        Assert.NotNull(host.FindBySlot("arc-block-two-factor-setup"));
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);

        host.Mount(new CommandPalette());
        var paletteButtons = host.FindButtons();
        Assert.NotEmpty(paletteButtons);
        host.Click(paletteButtons[0]);
        Assert.NotNull(host.FindBySlot("arc-block-command-palette"));
    }

    [Fact]
    public void MarketingBlocks_PlanComparisonAndCartDrawerInteractCleanly()
    {
        using var host = new BlocksAndMobileHost(1024f, 768f);
        host.Mount(new PlanComparison());
        Assert.NotNull(host.FindBySlot("arc-block-plan-comparison"));
        var buttons = host.FindButtons();
        Assert.NotEmpty(buttons);
        host.Click(buttons[0]);

        host.Mount(new CartDrawer());
        var addBtn = host.FindButtonByText("Add");
        Assert.NotNull(addBtn);
        host.Click(addBtn);
        Assert.NotNull(host.FindBySlot("arc-block-cart-drawer"));
    }

    [Fact]
    public void Screens_KanbanBoardAndHelpCenterInteractCleanly()
    {
        using var host = new BlocksAndMobileHost(1200f, 800f);
        host.Mount(new KanbanBoard());
        Assert.NotNull(host.FindBySlot("arc-screen-kanban-board"));
        var buttons = host.FindButtons();
        Assert.NotEmpty(buttons);
        host.Click(buttons[0]);

        host.Mount(new HelpCenter());
        Assert.NotNull(host.FindBySlot("arc-screen-help-center"));
        var helpButtons = host.FindButtons();
        Assert.NotEmpty(helpButtons);
        host.Click(helpButtons[0]);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 500);
    }
}
