using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class AppBlockBehaviorTests
{
    [Fact]
    public void LiveCheckout_EmptyFormShowsVisibleError_PlanCardsAreButtons_AndNoEmptyAddonPlaceholders()
    {
        using var host = new BlocksAndMobileHost(width: 1120f, height: 840f);
        host.Mount(new LiveCheckout());

        // Plan cards must be keyboard-accessible <button> elements.
        var starterBtn = host.FindButtonByText("Starter");
        Assert.NotNull(starterBtn);
        host.Click(starterBtn!);
        Assert.Contains("Starter plan", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Unchecked SSO add-on must not leave an empty placeholder Div in the summary list.
        var summaryHeading = host.FindAll(e => e.TextContent.Trim() == "Live summary").FirstOrDefault();
        Assert.NotNull(summaryHeading);
        var summaryList = summaryHeading!.Parent?.Parent;
        Assert.NotNull(summaryList);
        Assert.DoesNotContain(summaryList!.Children.OfType<Element>(), c => c.Tag == "div" && c.Children.Count == 0 && string.IsNullOrEmpty(c.TextContent));

        // Clearing company and billing email must block purchase with a visible error (not sr-only).
        var inputs = FindInputs(host);
        Assert.True(inputs.Count >= 2);
        ClearAndType(host, inputs[0], "");
        ClearAndType(host, inputs[1], "");

        var payBtn = host.FindButtonByText("Complete purchase");
        Assert.NotNull(payBtn);
        host.Click(payBtn!);

        string visibleAfterEmpty = VisibleText(host.Root.RootElement);
        Assert.DoesNotContain("Receipt #ARC-9042", visibleAfterEmpty, StringComparison.Ordinal);
        Assert.Contains("company", visibleAfterEmpty, StringComparison.OrdinalIgnoreCase);

        // Filling valid fields allows purchase to succeed.
        ClearAndType(host, inputs[0], "Acme Corp");
        ClearAndType(host, inputs[1], "billing@acme.dev");
        host.Click(host.FindButtonByText("Complete purchase")!);

        Assert.Contains("Receipt #ARC-9042", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void RolesPermissions_DirtyCountReflectsTrueDiff_DiscardRestoresLastSaved_AndCheckboxesHaveAriaLabels()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 840f);
        host.Mount(new RolesPermissions());

        var checkboxes = host.FindAll(e => string.Equals(e.GetAttribute("role"), "checkbox", StringComparison.Ordinal));
        Assert.NotEmpty(checkboxes);
        foreach (var cb in checkboxes)
        {
            Assert.False(string.IsNullOrWhiteSpace(cb.GetAttribute("aria-label")),
                "Every permission checkbox must have an aria-label.");
        }

        // Find two unlocked checkboxes (non-Owner).
        var unlocked = checkboxes.Where(cb => cb.GetAttribute("disabled") is null).ToList();
        Assert.True(unlocked.Count >= 2);

        string initialFirst = unlocked[0].GetAttribute("aria-checked") ?? "false";
        string initialSecond = unlocked[1].GetAttribute("aria-checked") ?? "false";

        // Toggle first checkbox ON then back OFF -> dirty count must return to 0 and bar must vanish.
        host.Click(unlocked[0]);
        Assert.Contains("1 unsaved permission change", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        unlocked = host.FindAll(e => string.Equals(e.GetAttribute("role"), "checkbox", StringComparison.Ordinal) && e.GetAttribute("disabled") is null);
        host.Click(unlocked[0]);
        Assert.DoesNotContain("unsaved permission change", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Toggle first checkbox and SAVE it -> becomes the new saved baseline.
        unlocked = host.FindAll(e => string.Equals(e.GetAttribute("role"), "checkbox", StringComparison.Ordinal) && e.GetAttribute("disabled") is null);
        host.Click(unlocked[0]);
        host.Click(host.FindButtonByText("Save matrix")!);

        unlocked = host.FindAll(e => string.Equals(e.GetAttribute("role"), "checkbox", StringComparison.Ordinal) && e.GetAttribute("disabled") is null);
        string savedFirst = unlocked[0].GetAttribute("aria-checked") ?? "false";
        Assert.NotEqual(initialFirst, savedFirst);

        // Toggle second checkbox then DISCARD -> must restore saved baseline (keep first, revert second).
        host.Click(unlocked[1]);
        Assert.Contains("1 unsaved permission change", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        host.Click(host.FindButtonByText("Discard")!);

        unlocked = host.FindAll(e => string.Equals(e.GetAttribute("role"), "checkbox", StringComparison.Ordinal) && e.GetAttribute("disabled") is null);
        Assert.Equal(savedFirst, unlocked[0].GetAttribute("aria-checked"));
        Assert.Equal(initialSecond, unlocked[1].GetAttribute("aria-checked"));
    }

    [Fact]
    public void SmartScheduler_PromptAffectsSlotDurationAndRanking()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new SmartScheduler());

        var input = FindInputs(host).First();
        ClearAndType(host, input, "30 min afternoon with Priya");

        string visible = VisibleText(host.Root.RootElement);
        // Duration 30 min should update slot time ranges (e.g. 2:30 – 3:00 PM instead of 2:30 – 3:15 PM).
        Assert.Contains("2:30 – 3:00 PM", visible, StringComparison.Ordinal);

        // Afternoon slot (Tue, May 12) must become the top-ranked "Best match".
        var rows = host.FindAll(e => e.ClassName.Contains("arc-app-row", StringComparison.Ordinal));
        Assert.NotEmpty(rows);
        Assert.Contains("Tue, May 12", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("Best match", rows[0].TextContent, StringComparison.Ordinal);

        ClearAndType(host, FindInputs(host).First(), "1 hour 30 min with Priya");
        Assert.Contains("90 min", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    // ---- Remaining App and Marketing blocks ----

    [Fact]
    public void CheckoutSummary_RespectsCustomProps_AndLocksPromoRemovalDuringAndAfterPayment()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 800f);
        host.Mount(new CheckoutSummary { BaseSubtotal = 400.0, TaxRate = 0.10 });

        string initialVisible = VisibleText(host.Root.RootElement);
        Assert.Contains("Estimated tax (10%)", initialVisible, StringComparison.Ordinal);
        Assert.DoesNotContain("Estimated tax (8.5%)", initialVisible, StringComparison.Ordinal);
        Assert.Contains("$300.00", initialVisible, StringComparison.Ordinal);
        Assert.Contains("$100.00", initialVisible, StringComparison.Ordinal);

        // Apply promo via Enter key.
        var promoInput = FindInputs(host).First();
        TypeInto(host, promoInput, "SAVE20");
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.Contains("SAVE20 applied", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Start payment -> Processing; clicking promo remove button must NOT remove SAVE20.
        var payBtn = host.FindButtonByText("Pay $")!;
        host.Click(payBtn);
        Assert.Contains("Processing payment", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        var removePromoBtn = host.FindAll(e =>
            e.Tag == "button" &&
            (e.GetAttribute("aria-label")?.Contains("Remove", StringComparison.OrdinalIgnoreCase) == true ||
             (e.Parent?.TextContent.Contains("SAVE20 applied", StringComparison.Ordinal) == true))).FirstOrDefault();
        Assert.NotNull(removePromoBtn);
        host.Click(removePromoBtn!);
        Assert.Contains("SAVE20 applied", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Finish payment -> Paid; promo must still be locked.
        host.Clock.Advance(TimeSpan.FromMilliseconds(1000));
        host.Frame();
        Assert.Contains("Payment confirmed", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        removePromoBtn = host.FindAll(e =>
            e.Tag == "button" &&
            (e.GetAttribute("aria-label")?.Contains("Remove", StringComparison.OrdinalIgnoreCase) == true ||
             (e.Parent?.TextContent.Contains("SAVE20 applied", StringComparison.Ordinal) == true))).FirstOrDefault();
        if (removePromoBtn is not null)
        {
            host.Click(removePromoBtn);
        }
        Assert.Contains("SAVE20 applied", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
        Assert.Contains("$352.00", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void ImportWizard_DropzoneRemovalWorks_BatchButtonReachable_AndSkippedReflectsUnfixedIssues()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 860f);
        host.Mount(new ImportWizard());

        // Step 0: Remove button on FileDropzone must actually remove the loaded file.
        var removeFileBtn = host.FindAll(e =>
            e.Tag == "button" &&
            (e.GetAttribute("aria-label")?.Contains("Remove", StringComparison.OrdinalIgnoreCase) == true)).FirstOrDefault();
        Assert.NotNull(removeFileBtn);
        host.Click(removeFileBtn!);

        Assert.DoesNotContain("customers_q3_export.csv", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Browse to load a file, then continue to Step 1 -> Step 2.
        host.Click(host.FindButtonByText("Browse files")!);
        Assert.Contains("workspace_contacts_2026.csv", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        host.Click(host.FindButtonByText("Continue")!); // Step 1
        host.Click(host.FindButtonByText("Continue")!); // Step 2

        // Fix only 1 of 3 issues -> 2 issues remain unfixed.
        var applyFixBtn = host.FindButtonByText("Apply fix")!;
        host.Click(applyFixBtn);

        // Start import -> Step 3 must NOT jump straight to completed; batch button must be visible.
        host.Click(host.FindButtonByText("Start import")!);
        var nextBatchBtn = host.FindButtonByText("Run next batch");
        Assert.NotNull(nextBatchBtn);

        // Skipped tile must report 2 (the unfixed rows), not hardcoded 0.
        var skippedTile = host.FindAll(e => e.TextContent.Contains("Skipped", StringComparison.Ordinal) && e.Children.Count == 2).FirstOrDefault();
        Assert.NotNull(skippedTile);
        Assert.Contains("2", skippedTile!.TextContent, StringComparison.Ordinal);

        // Running remaining batches completes the import.
        for (int i = 0; i < 4; i++)
        {
            var btn = host.FindButtonByText("Run next batch");
            if (btn is null) break;
            host.Click(btn);
        }
        Assert.Contains("Import complete", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void GoalTracker_LowerIsBetterLatencyScoresProperly_AndCheckInRespectsConfidenceSelection()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 860f);
        host.Mount(new GoalTracker());

        // Initially latency is 41ms with target <= 45ms -> already meets goal (100%).
        var checkInButtons = host.FindAll(e => e.Tag == "button" && e.TextContent.Trim() == "Check in");
        Assert.Equal(3, checkInButtons.Count);

        // Open Check-in for kr3 (latency < 45ms).
        host.Click(checkInButtons[2]);

        var inputs = FindInputs(host);
        Assert.True(inputs.Count >= 2);
        // Set latency to 90ms (worse than 45ms target!) -> must drop to 50%, NOT 100%.
        ClearAndType(host, inputs[0], "90");

        // Change confidence explicitly to "Off track" via the check-in confidence selector.
        var selects = host.FindAll(e => e.GetAttribute("data-slot") == "arc-select-trigger");
        Assert.NotEmpty(selects);
        host.Click(selects[0]);
        var offTrackOpt = host.FindAll(e => e.GetAttribute("role") == "option" && e.TextContent.Contains("Off track", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(offTrackOpt);
        host.Click(offTrackOpt!);

        host.Click(host.FindButtonByText("Save check-in")!);

        string visible = VisibleText(host.Root.RootElement);
        Assert.Contains("50%", visible, StringComparison.Ordinal);
        Assert.Contains("Off track", visible, StringComparison.Ordinal);
    }

    [Fact]
    public void FeedbackBoard_ZeroCommentItemAcceptsFirstComment_VoteDoesNotBubble_AndEmptyTitleShowsError()
    {
        using var host = new BlocksAndMobileHost(width: 1120f, height: 860f);
        host.Mount(new FeedbackBoard());

        // Clicking upvote on another row must not change the selected item in the detail panel.
        var rows = host.FindAll(e => e.ClassName.Contains("arc-app-row", StringComparison.Ordinal));
        Assert.True(rows.Count >= 3);
        // Default selected is fb1 ("Native SAML 2.0 & SCIM directory sync").
        // Find row for fb2 ("Webhook delivery replay by date range") and click its upvote button.
        var fb2Row = rows.First(r => r.TextContent.Contains("Webhook delivery replay", StringComparison.Ordinal));
        var fb2VoteBtn = fb2Row.Children.OfType<Element>().First(c => c.Tag == "button");
        host.Click(fb2VoteBtn);

        // Detail panel should still be fb1 (check the detail column header/status).
        var detailTitle = host.FindAll(e => e.ClassName.Contains("text-sm font-semibold", StringComparison.Ordinal) && e.Tag == "div").FirstOrDefault();
        Assert.NotNull(detailTitle);
        Assert.Contains("Native SAML 2.0", detailTitle!.TextContent, StringComparison.Ordinal);

        // Select 0-comment item (fb4: "Keyboard shortcut cheat sheet overlay") and post a first comment.
        var fb4Row = host.FindAll(e => e.ClassName.Contains("arc-app-row", StringComparison.Ordinal) && e.TextContent.Contains("Keyboard shortcut cheat sheet", StringComparison.Ordinal)).First();
        host.Click(fb4Row);

        // CommentThread composer should be present even with 0 comments.
        var composer = host.FindAll(e => e.Tag is "textarea" or "input").LastOrDefault();
        Assert.NotNull(composer);
        TypeIntoElement(host, composer!, "Would love this shortcut sheet!");
        var postBtn = host.FindAll(e => e.Tag == "button" && (e.TextContent.Contains("Post", StringComparison.OrdinalIgnoreCase) || e.TextContent.Contains("Comment", StringComparison.OrdinalIgnoreCase) || e.TextContent.Contains("Reply", StringComparison.OrdinalIgnoreCase) || e.TextContent.Contains("Send", StringComparison.OrdinalIgnoreCase))).LastOrDefault();
        Assert.NotNull(postBtn);
        host.Click(postBtn!);

        Assert.Contains("Would love this shortcut sheet!", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Empty proposal title must show a visible error.
        host.Click(host.FindButtonByText("Suggest feature")!);
        host.Click(host.FindButtonByText("Submit proposal")!);
        Assert.Contains("title", VisibleText(host.Root.RootElement), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DomainVerify_RecheckDnsUpdatesVisibleStatusAfterVerified()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 800f);
        host.Mount(new DomainVerify());

        host.Click(host.FindButtonByText("Verify DNS records")!);
        host.Click(host.FindButtonByText("Verify DNS records")!);
        Assert.Contains("Verified · SSL Issued", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        var recheckBtn = host.FindButtonByText("Re-check DNS");
        Assert.NotNull(recheckBtn);
        string before = VisibleText(host.Root.RootElement);
        host.Click(recheckBtn!);
        string after = VisibleText(host.Root.RootElement);

        Assert.NotEqual(before, after);
        Assert.Contains("Re-checked", after, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WebhookTester_RetryUpdatesInspector_AndSendValidatesAndReflectsPayload()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 840f);
        host.Mount(new WebhookTester());

        // Retry td2 (HTTP 500) -> inspector must refresh to show retried response instead of staying on td1.
        var retryBtn = host.FindButtonByText("Retry");
        Assert.NotNull(retryBtn);
        host.Click(retryBtn!);
        Assert.Contains("retried", VisibleText(host.Root.RootElement), StringComparison.OrdinalIgnoreCase);

        // Invalid JSON payload must show visible error and not add a delivery.
        var textarea = host.FindAll(e => e.Tag == "textarea").First();
        ClearAndTypeElement(host, textarea, "{ invalid json");
        host.Click(host.FindButtonByText("Send signed test event")!);

        string afterInvalid = VisibleText(host.Root.RootElement);
        Assert.Contains("JSON", afterInvalid, StringComparison.OrdinalIgnoreCase);

        // Valid custom JSON payload must be reflected in the response.
        ClearAndTypeElement(host, textarea, "{\"id\":\"evt_custom_99\",\"custom\":true}");
        host.Click(host.FindButtonByText("Send signed test event")!);
        Assert.Contains("evt_custom_99", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void Webhooks_RetryUpdatesEndpointHealthAndRate_AndDeliveryRowsAreButtons()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 860f);
        host.Mount(new Webhooks());

        // Select degraded endpoint ep2 (91.2%).
        var ep2Btn = host.FindButtonByText("staging.acme.dev");
        Assert.NotNull(ep2Btn);
        host.Click(ep2Btn!);

        // Delivery selection must use a <button> so it is keyboard reachable.
        var deployFailedBtn = host.FindButtonByText("deploy.failed");
        Assert.NotNull(deployFailedBtn);

        // Retry the failed delivery d4 -> ep2 must become Healthy with updated 100.0% rate.
        var retryBtn = host.FindButtonByText("Retry");
        Assert.NotNull(retryBtn);
        host.Click(retryBtn!);

        var updatedEp2 = host.FindButtonByText("staging.acme.dev")!;
        Assert.Contains("Healthy", updatedEp2.TextContent, StringComparison.Ordinal);
        Assert.Contains("100.0%", updatedEp2.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void InvitePeople_InvalidEmailShowsVisibleError_AndEnterSubmits()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 800f);
        host.Mount(new InvitePeople());

        var emailInput = FindInputs(host).First();
        TypeInto(host, emailInput, "invalid-email");
        host.Click(host.FindButtonByText("Send invite")!);

        // Error must be visible outside sr-only.
        Assert.Contains("valid email", VisibleText(host.Root.RootElement), StringComparison.OrdinalIgnoreCase);

        // Pressing Enter with a valid email submits the invite.
        ClearAndType(host, emailInput, "chris@acme.dev");
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.Contains("chris@acme.dev", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void TeamMembers_InvalidEmailShowsVisibleError_AndEnterSubmits()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 840f);
        host.Mount(new TeamMembers());

        var inviteInput = FindInputs(host).First();
        TypeInto(host, inviteInput, "not-valid");
        host.Click(host.FindButtonByText("Invite")!);

        Assert.Contains("valid email", VisibleText(host.Root.RootElement), StringComparison.OrdinalIgnoreCase);

        ClearAndType(host, inviteInput, "jordan@acme.dev");
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.Contains("jordan@acme.dev", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void EnvVariables_ImportSkipsHashCommentLines()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 860f);
        host.Mount(new EnvVariables());

        host.Click(host.FindButtonByText("Import .env")!);
        var textarea = host.FindAll(e => e.Tag == "textarea").First();
        ClearAndTypeElement(host, textarea, "# COMMENT_KEY=ignored\n  # INDENTED=also_ignored\nCACHE_TTL=300");

        host.Click(host.FindButtonByText("Import variables")!);

        string visible = VisibleText(host.Root.RootElement);
        Assert.Contains("CACHE_TTL", visible, StringComparison.Ordinal);
        Assert.DoesNotContain("COMMENT_KEY", visible, StringComparison.Ordinal);
        Assert.DoesNotContain("INDENTED", visible, StringComparison.Ordinal);
    }

    [Fact]
    public void OnboardingSurvey_SummaryShowsNote_AndRetakeResetsAnswers()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 760f);
        host.Mount(new OnboardingSurvey());

        // Step 1 -> Step 2 -> Step 3
        host.Click(host.FindButtonByText("Next")!);
        host.Click(host.FindButtonByText("Customer portals")!);
        host.Click(host.FindButtonByText("Next")!);

        var noteArea = host.FindAll(e => e.Tag == "textarea").First();
        TypeIntoElement(host, noteArea, "Migrating from React in Q4");
        host.Click(host.FindButtonByText("Finish")!);

        Assert.Contains("Migrating from React in Q4", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Retake must clear the old note and reset selections.
        host.Click(host.FindButtonByText("Retake survey")!);
        host.Click(host.FindButtonByText("Next")!);
        var customerPortalsBtn = host.FindButtonByText("Customer portals")!;
        Assert.Equal("false", customerPortalsBtn.GetAttribute("aria-pressed"));

        host.Click(host.FindButtonByText("Next")!);
        var retakenNote = host.FindAll(e => e.Tag == "textarea").First();
        Assert.True(string.IsNullOrEmpty(GetTextValue(retakenNote)));
    }

    [Fact]
    public void BillingOverview_UpdateCardValidatesInputAndPreservesCardBrand()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 840f);
        host.Mount(new BillingOverview());

        host.Click(host.FindButtonByText("Update card")!);
        var inputs = FindInputs(host);
        Assert.NotEmpty(inputs);

        // Invalid last-4 input must stay in edit mode with a visible error.
        ClearAndType(host, inputs[0], "12ab");
        host.Click(host.FindButtonByText("Save")!);

        Assert.NotNull(host.FindButtonByText("Save"));
        Assert.Contains("4 digits", VisibleText(host.Root.RootElement), StringComparison.OrdinalIgnoreCase);

        // A month past December is refused like a malformed date.
        inputs = FindInputs(host);
        ClearAndType(host, inputs[0], "8888");
        ClearAndType(host, inputs[^1], "13/29");
        host.Click(host.FindButtonByText("Save")!);
        Assert.Contains("MM/YY", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Valid 4 digits must keep Visa (not force Mastercard).
        ClearAndType(host, FindInputs(host)[^1], "09/28");
        host.Click(host.FindButtonByText("Save")!);

        string visible = VisibleText(host.Root.RootElement);
        Assert.Contains("Visa ending in 8888", visible, StringComparison.Ordinal);
        Assert.DoesNotContain("Mastercard ending in 8888", visible, StringComparison.Ordinal);
    }

    [Fact]
    public void ProfilePage_EditUsesDrafts_CancelAndEscapeRollback()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 840f);
        host.Mount(new ProfilePage());

        host.Click(host.FindButtonByText("Edit profile")!);
        var nameInput = FindInputs(host).First();
        ClearAndType(host, nameInput, "Temporary Name");

        // Displayed profile header must not mutate before Save.
        var coverHeading = host.FindAll(e => e.ClassName.Contains("text-lg font-semibold", StringComparison.Ordinal)).First();
        Assert.Equal("Maya Lin", coverHeading.TextContent.Trim());

        // Cancel button rolls back and exits edit mode.
        var cancelBtn = host.FindButtonByText("Cancel");
        Assert.NotNull(cancelBtn);
        host.Click(cancelBtn!);
        Assert.NotNull(host.FindButtonByText("Edit profile"));
        Assert.Contains("Maya Lin", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Escape key also rolls back and exits edit mode.
        host.Click(host.FindButtonByText("Edit profile")!);
        nameInput = FindInputs(host).First();
        ClearAndType(host, nameInput, "Escaped Name");
        DispatchKey(host, PhysicalKey.Escape, "Escape");

        Assert.NotNull(host.FindButtonByText("Edit profile"));
        Assert.DoesNotContain("Escaped Name", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void SeatManager_MultipleRevokesCanAllBeUndone_AndResentButtonDisables()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 860f);
        host.Mount(new SeatManager());

        // Revoke both invites sequentially.
        host.Click(host.FindButtonByText("Revoke")!);
        host.Click(host.FindButtonByText("Revoke")!);
        Assert.Contains("No pending invitations", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Undo twice must restore both invites.
        host.Click(host.FindButtonByText("Undo")!);
        Assert.Contains("priya@acme.dev", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
        host.Click(host.FindButtonByText("Undo")!);
        Assert.Contains("oliver@acme.dev", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Resend button becomes disabled once sent.
        host.Click(host.FindButtonByText("Resend")!);
        var sentBtn = host.FindButtonByText("Sent");
        Assert.NotNull(sentBtn);
        Assert.NotNull(sentBtn!.GetAttribute("disabled"));
    }

    [Fact]
    public void PricingCalculator_DisablesStarterAbove8Seats_AndKeepsPerSeatPriceOnRecommended()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 800f);
        host.Mount(new PricingCalculator());

        // Default is 14 seats (> 8): Starter must be disabled.
        var starterBtn = host.FindButtonByText("Starter");
        Assert.NotNull(starterBtn);
        Assert.NotNull(starterBtn!.GetAttribute("disabled"));

        // Recommended Growth card must still show its per-seat price alongside "Recommended".
        var growthCard = host.FindAll(e => e.ClassName.Contains("arc-mkt-card", StringComparison.Ordinal) && e.TextContent.Contains("Growth", StringComparison.Ordinal)).First();
        Assert.Contains("Recommended", growthCard.TextContent, StringComparison.Ordinal);
        Assert.Contains("/seat", growthCard.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void StatsBand_TilesAreFocusableButtons_SparklineIsNonInteractive_AndHairlineGridHasRowDividers()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 700f);
        host.Mount(new StatsBand());

        // Stat tiles must be focusable <button> elements.
        var coldStartTile = host.FindButtonByText("Median cold start");
        Assert.NotNull(coldStartTile);
        coldStartTile!.Focus();
        host.Frame();
        Assert.Contains("Apple M3", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Decorative sparklines must not steal focus (no tabindex="0").
        var sparklines = host.FindAllBySlot("arc-sparkline");
        Assert.NotEmpty(sparklines);
        foreach (var sp in sparklines)
        {
            Assert.NotEqual("0", sp.GetAttribute("tabindex"));
        }

        // Hairline grid must not strip row dividers with sm:divide-y-0.
        var gridContainer = coldStartTile.Parent!;
        Assert.DoesNotContain("sm:divide-y-0", gridContainer.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public void LoginSplit_SignOutClearsSessionActiveBadge()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 760f);
        host.Mount(new LoginSplit());

        host.Click(host.FindButtonByText("Sign in")!);
        Assert.Contains("Session active: maya@acme.dev", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        host.Click(host.FindButtonByText("Sign out")!);
        Assert.DoesNotContain("Session active", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void ReleaseReadiness_ClickingCheckTitleTogglesManualGate()
    {
        using var host = new BlocksAndMobileHost(width: 1024f, height: 840f);
        host.Mount(new ReleaseReadiness());

        var titleSpan = host.FindAll(e => e.TextContent.Trim() == "Staging canary smoke check (0 errors / 15m)").FirstOrDefault();
        Assert.NotNull(titleSpan);
        host.Click(titleSpan!);

        Assert.Contains("4 of 5 required gates verified", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void SettingsCommand_CmdCommaFocusesSearchField()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 800f);
        host.Mount(new SettingsCommand());

        var searchInput = FindInputs(host).First();
        Assert.NotSame(searchInput, host.Root.FocusManager.FocusedElement);

        // Focus a button inside the component and trigger Cmd+,
        var someBtn = host.FindButtons().First();
        someBtn.Focus();
        host.Frame();
        DispatchKey(host, PhysicalKey.Comma, ",", KeyModifiers.Meta);

        Assert.Same(searchInput, host.Root.FocusManager.FocusedElement);
    }

    [Fact]
    public void SpendAlert_ValidatesThresholdRange_AndDeleteButtonsHaveAriaLabels()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 860f);
        host.Mount(new SpendAlert());

        // Delete buttons must have aria-label.
        var deleteButtons = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label")?.Contains("Remove", StringComparison.OrdinalIgnoreCase) == true);
        Assert.Equal(3, deleteButtons.Count);

        // Out-of-range (>100%) threshold must show visible error and not add a rule.
        var pctInput = FindInputs(host).First();
        ClearAndType(host, pctInput, "150");
        host.Click(host.FindButtonByText("Add threshold")!);

        string visible = VisibleText(host.Root.RootElement);
        Assert.Contains("100", visible, StringComparison.Ordinal);
        Assert.DoesNotContain("150%", visible, StringComparison.Ordinal);
    }

    [Fact]
    public void UsageBilling_InvalidLimitShowsVisibleError_AndValidLimitUpdatesOverCapStatus()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 840f);
        host.Mount(new UsageBilling());

        host.Click(host.FindButtonByText("Edit limit")!);
        var input = FindInputs(host).First();
        ClearAndType(host, input, "50");
        host.Click(host.FindButtonByText("Save")!);

        // Must stay in edit mode with visible error.
        Assert.NotNull(host.FindButtonByText("Save"));
        Assert.Contains("$100", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Setting cap to 600 (below $784 projected) updates status to over limit.
        input = FindInputs(host).First();
        ClearAndType(host, input, "600");
        host.Click(host.FindButtonByText("Save")!);
        Assert.Contains("Projected over limit", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void SupportWidget_OpensArticleReader_SendsChatOnEnter_AndLabelsIconButtons()
    {
        using var host = new BlocksAndMobileHost(width: 600f, height: 760f);
        host.Mount(new SupportWidget());

        // Close button has aria-label.
        var closeBtn = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label")?.Contains("Close", StringComparison.OrdinalIgnoreCase) == true).FirstOrDefault();
        Assert.NotNull(closeBtn);

        // Clicking an article opens the inline reader with Back button and guide steps.
        host.Click(host.FindButtonByText("Configure custom domains")!);
        Assert.NotNull(host.FindButtonByText("Back"));

        // Messages tab: Send button has aria-label and Enter sends message.
        host.Click(host.FindButtonByText("Messages")!);
        var sendBtn = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label")?.Contains("Send", StringComparison.OrdinalIgnoreCase) == true).FirstOrDefault();
        Assert.NotNull(sendBtn);

        var chatInput = FindInputs(host).First();
        TypeInto(host, chatInput, "Hello via Enter");
        DispatchKey(host, PhysicalKey.Enter, "Enter");
        Assert.Contains("Hello via Enter", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    [Fact]
    public void SeatMap_HoldCountdownTicksDown_AndPublicTiersAndSeatsPropsRender()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 840f);
        host.Mount(new SeatMap());

        host.Click(host.FindButtonByText("Reserve seats")!);
        Assert.Contains("10:00", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        for (int i = 0; i < 5; i++)
        {
            host.Clock.Advance(TimeSpan.FromSeconds(1));
            host.Frame();
        }
        Assert.Contains("09:55", VisibleText(host.Root.RootElement), StringComparison.Ordinal);

        // Verify public SeatTier / SeatItem models can be passed via props.
        using var host2 = new BlocksAndMobileHost(width: 1080f, height: 840f);
        host2.Mount(new SeatMap
        {
            Tiers = [new SeatTier("box", "Royal Box", 250, "bg-accent border-accent text-accent-foreground")],
            Seats = [new SeatItem("X1", "X", 1, "box"), new SeatItem("X2", "X", 2, "box", Taken: true)],
        });
        string customVisible = VisibleText(host2.Root.RootElement);
        Assert.Contains("Royal Box", customVisible, StringComparison.Ordinal);
        Assert.NotNull(host2.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label")?.Contains("Seat X1", StringComparison.Ordinal) == true).FirstOrDefault());
    }

    [Fact]
    public void OfficesMap_PointerLeaveClearsHoverHalo()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 600f);
        OfficesMap? map = null;
        host.Mount(new OfficesMap
        {
            MotionLevel = ArcMotionLevel.Off,
            OnReady = m => map = m,
        });
        Assert.NotNull(map);

        var surface = host.FindBySlot("arc-offices-map-surface")!;
        var rect = surface.GetBoundingClientRect();
        // London pin is at (0.49, 0.31)
        var ldnPt = new Point(rect.Left + rect.Width * 0.49f, rect.Top + rect.Height * 0.31f);
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, ldnPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, host.Clock.Now));
        host.Frame();
        int paintsAfterHover = map!.PaintCount;

        // Move pointer completely outside the map stage -> should trigger OnPointerLeave and repaint without hover halo.
        host.Clock.Advance(TimeSpan.FromMilliseconds(16));
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1, new Point(2f, 2f), PointerButtons.None, PointerButtons.None, KeyModifiers.None, host.Clock.Now));
        host.Frame();

        Assert.True(map.PaintCount > paintsAfterHover, "Expected OfficesMap surface to repaint on pointer leave to clear the hover halo.");
    }

    [Fact]
    public void TeamShowcase_CardsAreButtonsAndToggleBio()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 840f);
        host.Mount(new TeamShowcase());

        var devonCard = host.FindButtonByText("Devon Brooks");
        Assert.NotNull(devonCard);
        Assert.Equal("false", devonCard!.GetAttribute("aria-expanded"));

        host.Click(devonCard);
        devonCard = host.FindButtonByText("Devon Brooks")!;
        Assert.Equal("true", devonCard.GetAttribute("aria-expanded"));
        Assert.Contains("NativeAOT markup compiler", devonCard.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void LogoField_LogoCardsAreButtonsAndSwitchCaseStudy()
    {
        using var host = new BlocksAndMobileHost(width: 1040f, height: 760f);
        host.Mount(new LogoField());

        var northwindBtn = host.FindButtonByText("NORTHWIND");
        Assert.NotNull(northwindBtn);
        host.Click(northwindBtn!);

        Assert.Contains("+34% activation", VisibleText(host.Root.RootElement), StringComparison.Ordinal);
    }

    // ---- Test helpers ----

    private static List<InputElement> FindInputs(BlocksAndMobileHost host)
        => host.FindAll(e => e is InputElement).Cast<InputElement>().ToList();

    private static string GetTextValue(Element el) => el switch
    {
        InputElement ie => ie.Value ?? "",
        _ => el.GetAttribute("value") ?? el.TextContent,
    };

    private static void TypeInto(BlocksAndMobileHost host, InputElement input, string text)
    {
        input.Focus();
        host.Frame();
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static void TypeIntoElement(BlocksAndMobileHost host, Element el, string text)
    {
        el.Focus();
        host.Frame();
        host.Root.Input.DispatchTextInput(text);
        host.Frame();
    }

    private static void ClearAndType(BlocksAndMobileHost host, InputElement input, string text)
        => ClearAndTypeElement(host, input, text);

    private static void ClearAndTypeElement(BlocksAndMobileHost host, Element el, string text)
    {
        el.Focus();
        host.Frame();
        int len = GetTextValue(el).Length;
        for (int i = 0; i < len + 4; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Root.Input.DispatchKey(new RawKeyEvent(
                RawKeyEventType.Down,
                PhysicalKey.Backspace,
                KeyModifiers.None,
                isRepeat: false,
                nativeCode: 0,
                host.Clock.Now,
                "Backspace"));
        }
        host.Frame();
        if (!string.IsNullOrEmpty(text))
        {
            host.Root.Input.DispatchTextInput(text);
            host.Frame();
        }
    }

    private static void DispatchKey(BlocksAndMobileHost host, PhysicalKey physical, string logical, KeyModifiers modifiers = KeyModifiers.None)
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

    /// <summary>Collects visible text excluding sr-only / BlockAnnouncer nodes.</summary>
    private static string VisibleText(Element root)
    {
        var sb = new StringBuilder();
        CollectVisibleText(root, sb);
        return sb.ToString();
    }

    private static void CollectVisibleText(Element el, StringBuilder sb)
    {
        if (el.ClassName.Contains("sr-only", StringComparison.Ordinal) ||
            string.Equals(el.GetAttribute("data-slot"), "arc-block-announcer", StringComparison.Ordinal))
        {
            return;
        }

        if (el is TextElement te)
        {
            sb.Append(te.Content);
            sb.Append(' ');
            return;
        }

        foreach (var child in el.Children)
        {
            CollectVisibleText(child, sb);
        }
    }
}
