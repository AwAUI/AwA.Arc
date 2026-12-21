using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class DocsSiteTests
{
    [Theory]
    [InlineData(1440f, 900f, false)]
    [InlineData(1440f, 900f, true)]
    [InlineData(980f, 800f, false)]
    [InlineData(980f, 800f, true)]
    [InlineData(640f, 800f, false)]
    [InlineData(640f, 800f, true)]
    public void HeadlessRender_WideMediumNarrow_LightAndDark_ZeroAW1005(float width, float height, bool dark)
    {
        using var host = new BlocksAndMobileHost(width: width, height: height);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        if (dark)
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        }

        DocsSite? site = null;
        host.Mount(new DocsSite
        {
            Class = "h-full",
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = s => site = s,
        });

        Assert.NotNull(site);
        Assert.NotNull(host.FindBySlot("arc-screen-docs-site"));
        Assert.Equal("create-payment", site!.ActivePageId);
        Assert.Equal("2026-09-01", site.ActiveVersionId);
        Assert.Equal("curl", site.ActiveLanguage);
        Assert.Equal("api", site.ActiveArea);

        // Verify responsive visibility at wide / medium / narrow viewports
        var sidebar = host.FindBySlot("arc-docs-sidebar");
        var outline = host.FindBySlot("arc-docs-outline-rail");
        Assert.NotNull(sidebar);
        Assert.NotNull(outline);

        if (width >= 1080f)
        {
            Assert.True(sidebar!.BoundingRect.Width > 200f);
            Assert.True(outline!.BoundingRect.Width > 180f);
        }
        else if (width >= 900f)
        {
            Assert.True(sidebar!.BoundingRect.Width > 200f);
            Assert.True(outline!.BoundingRect.Width <= 1f);

            // Medium viewport (<1080px): outline sheet opens via topbar toggle
            var outlineToggle = host.FindBySlot("arc-docs-outline-toggle");
            Assert.NotNull(outlineToggle);
            host.Click(outlineToggle!);
            Assert.True(site.IsOutlineSheetOpen);
            Assert.NotNull(host.FindBySlot("arc-docs-outline-sheet"));
            host.Click(host.FindBySlot("arc-docs-outline-sheet-close")!);
            Assert.False(site.IsOutlineSheetOpen);
        }
        else
        {
            Assert.True(sidebar!.BoundingRect.Width <= 1f);
            Assert.True(outline!.BoundingRect.Width <= 1f);

            // Narrow viewport (<900px): sidebar sheet opens via topbar menu toggle
            var navToggle = host.FindBySlot("arc-docs-nav-toggle");
            Assert.NotNull(navToggle);
            host.Click(navToggle!);
            Assert.True(site.IsMobileNavOpen);
            Assert.NotNull(host.FindBySlot("arc-docs-mobile-nav-sheet"));
            host.Click(host.FindBySlot("arc-docs-mobile-nav-row-retrieve-payment")!);
            Assert.Equal("retrieve-payment", site.ActivePageId);
            Assert.False(site.IsMobileNavOpen);
        }

        Color clear = dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(clear);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, clear) > 4000);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void VersionSwitch_HidesNewerAddedInPages_SubstitutesVersionInCode_AndRestoresLatest()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var versionChanges = new List<string>();
        var pageChanges = new List<string>();
        DocsSite? site = null;

        host.Mount(new DocsSite
        {
            Class = "h-full",
            OnReady = s => site = s,
            OnVersionChange = v => versionChanges.Add(v),
            OnPageChange = (id, _) => pageChanges.Add(id),
        });

        Assert.NotNull(site);
        int initialBuilds = site!.BuildCount;

        // Default page is create-payment and latest version shows capture-payment (AddedIn: 2026-09-01)
        Assert.Equal("create-payment", site.ActivePageId);
        Assert.NotNull(host.FindBySlot("arc-docs-nav-row-capture-payment"));
        Assert.Null(host.FindBySlot("arc-docs-version-banner"));

        var codePanel = host.FindBySlot("arc-docs-code-panel");
        Assert.NotNull(codePanel);
        Assert.Contains("2026-09-01", codePanel!.TextContent);
        Assert.DoesNotContain("{{version}}", codePanel.TextContent);

        // Navigate to capture-payment -> shows "New in 2026-09-01" badge
        host.Click(host.FindBySlot("arc-docs-nav-row-capture-payment")!);
        Assert.Equal("capture-payment", site.ActivePageId);
        Assert.NotNull(host.FindBySlot("arc-docs-added-badge"));

        // Switch to older version 2025-04-15 via version switcher DropdownMenu
        host.Click(host.FindBySlot("arc-docs-version-trigger")!);
        var olderVerBtn = host.FindButtonByText("2025-04-15");
        Assert.NotNull(olderVerBtn);
        host.Click(olderVerBtn!);

        Assert.Equal("2025-04-15", site.ActiveVersionId);
        Assert.Contains("2025-04-15", versionChanges);

        // capture-payment (AddedIn 2026-09-01) is hidden and active page fell back automatically
        Assert.Null(host.FindBySlot("arc-docs-nav-row-capture-payment"));
        Assert.NotEqual("capture-payment", site.ActivePageId);
        Assert.NotNull(host.FindBySlot("arc-docs-version-banner"));

        // Navigate back to create-payment and verify {{version}} substituted to 2025-04-15
        host.Click(host.FindBySlot("arc-docs-nav-row-create-payment")!);
        var updatedCodePanel = host.FindBySlot("arc-docs-code-panel");
        Assert.NotNull(updatedCodePanel);
        Assert.Contains("2025-04-15", updatedCodePanel!.TextContent);
        Assert.DoesNotContain("2026-09-01", updatedCodePanel.TextContent);

        // One-click "Switch to latest" banner button restores 2026-09-01 and capture-payment
        host.Click(host.FindBySlot("arc-docs-switch-latest")!);
        Assert.Equal("2026-09-01", site.ActiveVersionId);
        Assert.Null(host.FindBySlot("arc-docs-version-banner"));
        Assert.NotNull(host.FindBySlot("arc-docs-nav-row-capture-payment"));
        Assert.Contains("2026-09-01", host.FindBySlot("arc-docs-code-panel")!.TextContent);

        Assert.Equal(initialBuilds, site.BuildCount);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void CodeLanguageSync_PointerAndKeyboard_UpdatesAllBlocksAndFiresCallback()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var languages = new List<string>();
        DocsSite? site = null;

        host.Mount(new DocsSite
        {
            Class = "h-full",
            OnReady = s => site = s,
            OnLanguageChange = l => languages.Add(l),
        });

        Assert.NotNull(site);
        Assert.Equal("curl", site!.ActiveLanguage);

        // Jump via right outline to "Example request" so the code block is scrolled into the 900px viewport
        host.Click(host.FindBySlot("arc-docs-outline-example-request")!);
        host.Frame();
        Assert.Equal("example-request", site.ActiveOutlineHeadingId);

        // Switch to TypeScript via click
        var tsTab = host.FindBySlot("arc-docs-code-tab-typescript");
        Assert.NotNull(tsTab);
        ClickVisible(host, tsTab!);
        Assert.Equal("typescript", site.ActiveLanguage);
        Assert.Equal(["typescript"], languages);

        var activeCodePanel = host.FindBySlot("arc-docs-code-panel");
        Assert.NotNull(activeCodePanel);
        Assert.Equal("typescript", activeCodePanel!.GetAttribute("data-language"));
        Assert.Contains("ferry.payments.create", activeCodePanel.TextContent);

        // Switch to Python via keyboard ArrowRight on focused tab
        var focusedTsTab = host.FindBySlot("arc-docs-code-tab-typescript")!;
        focusedTsTab.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("python", site.ActiveLanguage);
        Assert.Equal(["typescript", "python"], languages);

        // Home key jumps back to first tab (curl)
        var pyTab = host.FindBySlot("arc-docs-code-tab-python")!;
        pyTab.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.Home, "Home");
        Assert.Equal("curl", site.ActiveLanguage);

        // End key jumps to last tab (python) and persists across pages
        var curlTab = host.FindBySlot("arc-docs-code-tab-curl")!;
        curlTab.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.End, "End");
        Assert.Equal("python", site.ActiveLanguage);

        host.Click(host.FindBySlot("arc-docs-nav-row-retrieve-payment")!);
        Assert.Equal("python", host.FindBySlot("arc-docs-code-panel")!.GetAttribute("data-language"));

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void SearchModal_CmdK_FiltersPagesAndHeadings_NavigatesAndClosesWithEscape()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var searchQueries = new List<string>();
        var openedPages = new List<string>();
        DocsSite? site = null;

        host.Mount(new DocsSite
        {
            Class = "h-full",
            OnReady = s => site = s,
            OnSearch = q => searchQueries.Add(q),
            OnPageChange = (id, _) => openedPages.Add(id),
        });

        Assert.NotNull(site);
        var rootEl = host.FindBySlot("arc-screen-docs-site")!;
        rootEl.Focus();
        host.Frame();

        // Open with Cmd+K
        DispatchKey(host, PhysicalKey.KeyK, "k", KeyModifiers.Meta);
        Assert.True(site!.IsSearchOpen);
        Assert.NotNull(host.FindBySlot("arc-docs-search-modal"));

        // Filter to match a section heading ("Retry policy" inside idempotency)
        site.SetSearchQuery("retry policy");
        host.Frame();
        Assert.Contains("retry policy", searchQueries);
        var headingHit = host.FindBySlot("arc-docs-search-heading-idempotency-retry-policy");
        Assert.NotNull(headingHit);

        // Escape clears non-empty query first, then closes modal on second Escape
        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.True(site.IsSearchOpen);
        Assert.Equal("", site.SearchQuery);

        DispatchKey(host, PhysicalKey.Escape, "Escape");
        Assert.False(site.IsSearchOpen);

        // Open via `/` shortcut and navigate to heading result with Enter
        rootEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.Slash, "/");
        Assert.True(site.IsSearchOpen);

        site.SetSearchQuery("verifying signatures");
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-docs-search-heading-webhooks-verifying-signatures"));

        var inputEl = host.FindBySlot("arc-docs-search-input")!;
        inputEl.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.Enter, "Enter");

        Assert.False(site.IsSearchOpen);
        Assert.Equal("webhooks", site.ActivePageId);
        Assert.Equal("docs", site.ActiveArea);
        Assert.Equal("verifying-signatures", site.ActiveOutlineHeadingId);
        Assert.Contains("webhooks", openedPages);

        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void InlineLinks_Feedback_CopyActions_PrevNext_And_SidebarFolding_WorkEndToEnd()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var feedbacks = new List<DocsFeedback>();
        var copies = new List<(string Kind, string PageId)>();
        var pageChanges = new List<string>();
        DocsSite? site = null;

        host.Mount(new DocsSite
        {
            Class = "h-full",
            OnReady = s => site = s,
            OnFeedback = f => feedbacks.Add(f),
            OnCopy = (k, p) => copies.Add((k, p)),
            OnPageChange = (id, _) => pageChanges.Add(id),
        });

        Assert.NotNull(site);
        int initialBuilds = site!.BuildCount;

        // 1. Copy endpoint, jump to Example request & copy code, and copy page as Markdown
        ClickVisible(host, host.FindBySlot("arc-docs-copy-endpoint")!);
        host.Click(host.FindBySlot("arc-docs-outline-example-request")!);
        host.Frame();
        ClickVisible(host, host.FindBySlot("arc-docs-copy-code")!);
        host.Click(host.FindBySlot("arc-docs-copy-page")!);

        Assert.Equal(3, copies.Count);
        Assert.Equal(("endpoint", "create-payment"), copies[0]);
        Assert.Equal(("code", "create-payment"), copies[1]);
        Assert.Equal(("page", "create-payment"), copies[2]);
        Assert.True(site.IsPageCopied);
        Assert.Equal("true", host.FindBySlot("arc-docs-copy-page")!.GetAttribute("data-copied"));

        // Verify exported Markdown includes title & resolved version
        string md = site.CopyActivePageAsMarkdown();
        Assert.Contains("# Create a payment", md);
        Assert.Contains("POST https://api.ferry.dev/v1/payments", md);
        Assert.Contains("2026-09-01", md);

        // 2. Scroll to bottom section and test Feedback: Yes on create-payment + Prev/Next
        host.Click(host.FindBySlot("arc-docs-outline-errors")!);
        host.Frame();
        var readingCol = host.FindBySlot("arc-docs-reading-column")!;
        readingCol.ScrollController.JumpTo(0, readingCol.ScrollController.MaxOffset.Y);
        host.Frame();

        ClickVisible(host, host.FindBySlot("arc-docs-feedback-yes")!);
        Assert.Single(feedbacks);
        Assert.Equal(new DocsFeedback("create-payment", true, null), feedbacks[0]);

        // 3. Prev / Next depth-first navigation
        ClickVisible(host, host.FindBySlot("arc-docs-next")!);
        Assert.Equal("retrieve-payment", site.ActivePageId);
        readingCol = host.FindBySlot("arc-docs-reading-column")!;
        readingCol.ScrollController.JumpTo(0, readingCol.ScrollController.MaxOffset.Y);
        host.Frame();
        ClickVisible(host, host.FindBySlot("arc-docs-prev")!);
        Assert.Equal("create-payment", site.ActivePageId);

        // 4. Sidebar folding chevron toggles group aria-expanded
        var paymentsToggle = host.FindBySlot("arc-docs-nav-toggle-payments")!;
        Assert.Equal("true", paymentsToggle.GetAttribute("aria-expanded"));
        host.Click(paymentsToggle);
        Assert.False(site.IsNavGroupExpanded("payments"));
        Assert.Equal("false", host.FindBySlot("arc-docs-nav-toggle-payments")!.GetAttribute("aria-expanded"));
        host.Click(host.FindBySlot("arc-docs-nav-toggle-payments")!);
        Assert.True(site.IsNavGroupExpanded("payments"));

        // 5. Scroll to top and click inline link [Idempotency](idempotency#retry-policy)
        readingCol = host.FindBySlot("arc-docs-reading-column")!;
        readingCol.ScrollController.JumpTo(0, 0);
        host.Frame();
        var inlineLinks = host.FindAllBySlot("arc-docs-inline-link");
        var idempLink = inlineLinks.FirstOrDefault(e => e.GetAttribute("data-target") == "idempotency#retry-policy");
        Assert.NotNull(idempLink);
        ClickVisible(host, idempLink!);

        Assert.Equal("idempotency", site.ActivePageId);
        Assert.Equal("docs", site.ActiveArea);
        Assert.Equal("retry-policy", site.ActiveOutlineHeadingId);
        Assert.Equal("location", host.FindBySlot("arc-docs-outline-retry-policy")!.GetAttribute("aria-current"));

        // 6. Scroll to bottom of idempotency and test Feedback: No + comment box + Cmd+Enter submit
        readingCol = host.FindBySlot("arc-docs-reading-column")!;
        readingCol.ScrollController.JumpTo(0, readingCol.ScrollController.MaxOffset.Y);
        host.Frame();
        ClickVisible(host, host.FindBySlot("arc-docs-feedback-no")!);
        readingCol.ScrollController.JumpTo(0, readingCol.ScrollController.MaxOffset.Y);
        host.Frame();
        var commentBox = host.FindBySlot("arc-docs-feedback-comment");
        Assert.NotNull(commentBox);

        site.SetFeedbackDraft("Add a Go SDK example for retries.");
        host.Frame();
        commentBox = host.FindBySlot("arc-docs-feedback-comment")!;
        commentBox.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.Enter, "Enter", KeyModifiers.Meta);

        Assert.Equal(2, feedbacks.Count);
        Assert.Equal("idempotency", feedbacks[1].PageId);
        Assert.False(feedbacks[1].Helpful);
        Assert.Equal("Add a Go SDK example for retries.", feedbacks[1].Comment);

        // 7. Zero root rebuilds & zero AW1005 across all interactions
        Assert.Equal(initialBuilds, site.BuildCount);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    [Fact]
    public void CustomCorpus_And_ClosedDocsBlockUnion_RenderCorrectly()
    {
        using var host = new BlocksAndMobileHost(width: 1440f, height: 900f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var customProduct = new DocsProduct("Acme", "https://api.acme.test", "https://github.com/acme/docs", "Operational");
        var customVersions = new DocsVersion[]
        {
            new("2026-10-01", "2026-10-01", "Latest"),
            new("2025-01-01", "2025-01-01"),
        };
        var customSections = new DocsSection[]
        {
            new("start", "Start",
            [
                new DocsPage(
                    Id: "welcome",
                    Title: "Welcome",
                    Description: "Custom docs page.",
                    Updated: "2026-10-01",
                    Blocks:
                    [
                        new DocsBlock.Heading("overview", "Overview", 2),
                        new DocsBlock.Paragraph("Use `acme_key` with [Create](create-item)."),
                        new DocsBlock.List(["Step one", "Step two"], Ordered: true),
                        new DocsBlock.Callout("note", "Note title", "Body text"),
                        new DocsBlock.Params("Options", [new DocsParam("name", "string", true, "Item name")]),
                    ]),
                new DocsPage(
                    Id: "create-item",
                    Title: "Create item",
                    Description: "Creates an item.",
                    Updated: "2026-10-01",
                    Endpoint: new DocsEndpoint("POST", "/v1/items", "50 req/s", Idempotent: true, Auth: "API Key"),
                    Blocks:
                    [
                        new DocsBlock.Code("req.sh", [new DocsCodeSample("curl", "cURL", "curl -H 'X-Ver: {{version}}' https://api.acme.test/v1/items")]),
                    ]),
            ]),
        };

        DocsSite? site = null;
        host.Mount(new DocsSite
        {
            Product = customProduct,
            Versions = customVersions,
            Sections = customSections,
            DefaultPage = "welcome",
            DefaultVersion = "2026-10-01",
            DefaultLanguage = "curl",
            OnReady = s => site = s,
        });

        Assert.NotNull(site);
        Assert.Equal("welcome", site!.ActivePageId);
        Assert.Contains("Acme", host.FindBySlot("arc-docs-brand")!.TextContent);
        Assert.Contains("Operational", host.FindBySlot("arc-docs-sidebar-status")!.TextContent);
        Assert.DoesNotContain(diagnostics, d => d.Code == "AW1005");
    }

    private static void ClickVisible(BlocksAndMobileHost host, Element element)
    {
        var rect = element.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 0f) rect = element.BoundingRect;
        host.ClickPoint(new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f));
    }

    private static void DispatchKey(
        BlocksAndMobileHost host,
        PhysicalKey physical,
        string logical,
        KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down,
            physical,
            modifiers,
            isRepeat: false,
            nativeCode: 0,
            host.Clock.Now,
            logical));
        host.Frame();
    }
}
