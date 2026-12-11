using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class ShareAccessFidelityTests
{
    private static readonly IReadOnlyList<ShareMember> s_members =
    [
        new("m1", "Mira Holt", "mira@fern.example", ShareRole.Admin, IsOwner: true),
        new("m2", "Tobias Brandt", "tobias@fern.example", ShareRole.Editor),
        new("m3", "Chloe Nguyen", "chloe@fern.example", ShareRole.Commenter),
        new("m4", "Daniel Kim", "daniel@fern.example", ShareRole.Viewer, Pending: true),
    ];

    private static readonly IReadOnlyList<ShareContact> s_directory =
    [
        new("Samira Patel", "samira.patel@fern.example"),
        new("Emma Collins", "emma.collins@fern.example"),
        new("Owen Park", "owen.park@fern.example"),
        new("Marcus Cole", "marcus.cole@fern.example"),
        new("Elena Gomez", "em.gomez@fern.example"),
    ];

    [Fact]
    public void ShareAccessTokens_EmailNormalization_AndDirectoryRanking_MatchOfficialSpecification()
    {
        // Official TKCode.Arc ShareAccessToken geometry constants
        Assert.Equal(520.0, ShareAccessTokens.DialogMaxWidth);
        Assert.Equal(24.0, ShareAccessTokens.DialogPadding);
        Assert.Equal(16.0, ShareAccessTokens.NarrowDialogPadding);
        Assert.Equal(460.0, ShareAccessTokens.NarrowWidth);
        Assert.Equal(22.0, ShareAccessTokens.SectionGap);
        Assert.Equal(8.0, ShareAccessTokens.HeadingGap);
        Assert.Equal(8.0, ShareAccessTokens.InlineGap);
        Assert.Equal(52.0, ShareAccessTokens.RowHeight);
        Assert.Equal(12.0, ShareAccessTokens.AvatarGap);
        Assert.Equal(260.0, ShareAccessTokens.ListMaxHeight);
        Assert.Equal(136.0, ShareAccessTokens.InviteRoleWidth);
        Assert.Equal(128.0, ShareAccessTokens.LinkRoleWidth);
        Assert.Equal(36.0, ShareAccessTokens.ScopeTileSize);
        Assert.Equal(18.0, ShareAccessTokens.ScopeIconSize);

        // Email normalization matching TKCode.Arc ShareAccessTests
        Assert.Equal("ana@fern.example", ShareAccessEmail.Normalize("ana@fern.example"));
        Assert.Equal("ana@fern.example", ShareAccessEmail.Normalize("  Ana@Fern.Example "));
        Assert.Equal("ana@fern.example", ShareAccessEmail.Normalize("Ana Ruiz <ana@fern.example>"));
        Assert.Null(ShareAccessEmail.Normalize("ana@fern"));
        Assert.Null(ShareAccessEmail.Normalize("ana fern.example"));
        Assert.Null(ShareAccessEmail.Normalize("@fern.example"));
        Assert.Null(ShareAccessEmail.Normalize("ana@@fern.example"));
        Assert.Null(ShareAccessEmail.Normalize(""));

        // Ranked directory matcher: Name prefix ("Emma Collins") ranks before Email prefix ("em.gomez@...")
        // and excludes existing members & queued chips
        var ranked = ShareAccessDirectoryMatcher.Match("em", s_directory, s_members, []);
        Assert.Equal(2, ranked.Count);
        Assert.Equal("emma.collins@fern.example", ranked[0].Email); // Name prefix (rank 0)
        Assert.Equal("em.gomez@fern.example", ranked[1].Email);     // Email prefix (rank 2)

        // Word-start prefix ("Col" -> "Emma Collins" / "Marcus Cole") beats substring
        var wordMatch = ShareAccessDirectoryMatcher.Match("col", s_directory, s_members, ["emma.collins@fern.example"]);
        Assert.Single(wordMatch);
        Assert.Equal("marcus.cole@fern.example", wordMatch[0].Email);

        // Light & Dark palettes resolve distinct surface tones
        var lightPal = ShareAccessTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var darkPal = ShareAccessTokens.ResolvePalette(ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(lightPal.IsDark);
        Assert.True(darkPal.IsDark);
        Assert.NotEqual(lightPal.RestrictedTileBg, darkPal.RestrictedTileBg);
    }

    [Fact]
    public void ShareAccess_MultiEmailChips_Delimiters_Backspace_ValidationShake_AndDuplicates()
    {
        using var host = new ArcTestHost(width: 640f, height: 720f);
        ShareAccess? share = null;
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new ShareAccess
                {
                    SelfId = "m1",
                    DefaultMembers = s_members,
                    OnReady = s => share = s,
                },
            ],
        });

        Assert.NotNull(share);
        var input = host.FindAll(e => e is InputElement).Single();
        host.Click(input);

        // 1. Invalid email refused with inline error + stiff-spring shake (zero DOM rebuilds during shake)
        host.TypeText("not-an-email");
        host.KeyDown(input, PhysicalKey.Enter, "Enter");
        Assert.Empty(share!.Chips);
        var err = host.FindBySlot("arc-share-error");
        Assert.NotNull(err);
        Assert.Contains("not an email address", err!.TextContent, StringComparison.Ordinal);

        int buildsBeforeShake = share.BuildCount;
        host.AdvanceClock(32);
        Assert.True(Math.Abs(share.CurrentShakeX) > 0.5, $"Expected active refusal shake, got {share.CurrentShakeX}");
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(buildsBeforeShake, share.BuildCount);
        Assert.False(share.HasActiveAnimationTimer);

        // Clear invalid draft ("not-an-email") like a real user pressing Backspace
        for (int i = 0; i < "not-an-email".Length; i++) host.KeyDown(input, PhysicalKey.Backspace, "Backspace");
        host.TypeText("Ana Ruiz <Ana@Fern.example>,");
        Assert.Single(share.Chips);
        Assert.Equal("ana@fern.example", share.Chips[0]);
        Assert.Null(host.FindBySlot("arc-share-error"));

        // Space delimiter commits valid email chip
        host.TypeText("lee@fern.example");
        host.KeyDown(input, PhysicalKey.Space, " ");
        Assert.Equal(2, share.Chips.Count);
        Assert.Equal("lee@fern.example", share.Chips[1]);

        // Tab delimiter commits valid email chip
        host.TypeText("zoe@fern.example");
        host.KeyDown(input, PhysicalKey.Tab, "Tab");
        Assert.Equal(3, share.Chips.Count);
        Assert.Equal("zoe@fern.example", share.Chips[2]);

        // Duplicate existing member refused
        host.TypeText("TOBIAS@fern.example");
        host.KeyDown(input, PhysicalKey.Enter, "Enter");
        Assert.Equal(3, share.Chips.Count);
        Assert.Contains("already has access", host.FindBySlot("arc-share-error")!.TextContent, StringComparison.Ordinal);

        // Duplicate queued chip refused
        host.TypeText("ana@fern.example");
        host.KeyDown(input, PhysicalKey.Enter, "Enter");
        Assert.Equal(3, share.Chips.Count);
        Assert.Contains("already added", host.FindBySlot("arc-share-error")!.TextContent, StringComparison.Ordinal);

        // Backspace on empty draft removes last chip ("zoe@fern.example")
        host.KeyDown(input, PhysicalKey.Backspace, "Backspace");
        Assert.Equal(2, share.Chips.Count);
        Assert.DoesNotContain("zoe@fern.example", share.Chips);

        // Enter on empty draft with chips sends all queued invites!
        host.KeyDown(input, PhysicalKey.Enter, "Enter");
        Assert.Empty(share.Chips);
        Assert.Equal(6, share.Members.Count);
        Assert.Equal("6", host.FindBySlot("arc-share-count")!.GetAttribute("data-count"));
        Assert.Equal("Invited 2 people as Editor", share.LastAnnouncement);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShareAccess_DirectoryAutocomplete_KeyboardNavigation_AndClickToChip()
    {
        using var host = new ArcTestHost(width: 640f, height: 720f);
        ShareAccess? share = null;
        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new ShareAccess
                {
                    SelfId = "m1",
                    DefaultMembers = s_members,
                    Directory = s_directory,
                    OnReady = s => share = s,
                },
            ],
        });

        var input = host.FindAll(e => e is InputElement).Single();
        host.Click(input);
        host.TypeText("em");

        // Ranked popover opens with 2 suggestions: Emma Collins (rank 0) then Elena Gomez (rank 2)
        var sugPopover = host.FindBySlot("arc-share-suggestions");
        Assert.NotNull(sugPopover);
        var items = host.FindAllBySlot("arc-share-suggestion");
        Assert.Equal(2, items.Count);
        Assert.Contains("Emma Collins", items[0].TextContent, StringComparison.Ordinal);
        Assert.Equal("true", items[0].GetAttribute("data-highlighted"));

        // ArrowDown highlights second item, ArrowUp wraps back, ArrowDown again -> Enter picks Elena Gomez
        host.KeyDown(input, PhysicalKey.ArrowDown, "ArrowDown");
        items = host.FindAllBySlot("arc-share-suggestion");
        Assert.Equal("true", items[1].GetAttribute("data-highlighted"));

        host.KeyDown(input, PhysicalKey.Enter, "Enter");
        Assert.Single(share!.Chips);
        Assert.Equal("em.gomez@fern.example", share.Chips[0]);

        // Typing "em" again now only suggests Emma Collins (Elena already chipped); Escape dismisses
        host.TypeText("em");
        items = host.FindAllBySlot("arc-share-suggestion");
        Assert.Single(items);
        host.KeyDown(input, PhysicalKey.Escape, "Escape");
        Assert.Null(host.FindBySlot("arc-share-suggestions"));

        // Clear "em" -> typing "ow" -> click suggestion commits Owen Park as chip
        host.KeyDown(input, PhysicalKey.Backspace, "Backspace");
        host.KeyDown(input, PhysicalKey.Backspace, "Backspace");
        host.TypeText("ow");
        var owenBtn = host.FindAllBySlot("arc-share-suggestion").Single();
        host.Click(owenBtn);
        Assert.Equal(2, share.Chips.Count);
        Assert.Equal("owen.park@fern.example", share.Chips[1]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task ShareAccess_AsyncInviteHandler_LoadingSpinner_FailureRecovery_AndZeroRebuildHighlightFade()
    {
        using var host = new ArcTestHost(width: 640f, height: 720f);
        ShareAccess? share = null;
        bool shouldFail = true;
        TaskCompletionSource? gate = null;
        IReadOnlyList<ShareMember>? batchAdded = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new ShareAccess
                {
                    SelfId = "m1",
                    DefaultMembers = s_members,
                    InviteHandler = async (_, _, _) =>
                    {
                        var g = gate;
                        if (g is not null) await g.Task;
                        if (shouldFail) throw new InvalidOperationException("Server busy.");
                    },
                    OnPeopleInvited = (added, _) => batchAdded = added,
                    OnReady = s => share = s,
                },
            ],
        });

        var input = host.FindAll(e => e is InputElement).Single();
        host.Click(input);
        host.TypeText("ravi@fern.example,");
        Assert.Single(share!.Chips);

        // 1. Failing async invite keeps chips intact and displays error
        gate = new TaskCompletionSource();
        var inviteBtn = host.FindBySlot("arc-share-invite-btn")!;
        host.Click(inviteBtn);
        Assert.True(share.IsInviting);
        Assert.Equal("true", host.FindBySlot("arc-share-access")!.GetAttribute("data-inviting"));

        gate.SetResult();
        for (int w = 0; w < 20 && share.IsInviting; w++) await Task.Delay(5);
        host.Frame();

        Assert.False(share.IsInviting);
        Assert.Single(share.Chips);
        Assert.Equal(4, share.Members.Count);
        Assert.Contains("Server busy.", host.FindBySlot("arc-share-error")!.TextContent, StringComparison.Ordinal);

        // 2. Retry succeeds -> adds pending member, rolls count, highlights row, and fades with ZERO DOM rebuilds
        shouldFail = false;
        gate = null;
        host.Click(host.FindBySlot("arc-share-invite-btn")!);
        for (int w = 0; w < 20 && share.Members.Count < 5; w++) await Task.Delay(5);
        host.Frame();

        Assert.Equal(5, share.Members.Count);
        Assert.NotNull(batchAdded);
        Assert.Single(batchAdded!);
        Assert.True(batchAdded![0].Pending);
        Assert.True(share.HasActiveAnimationTimer);

        int buildsAfterInvite = share.BuildCount;
        // Advance 1.3s (80 frames) through rolling count + highlight fade -> ZERO Build() calls!
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterInvite, share.BuildCount);
        Assert.False(share.HasActiveAnimationTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShareAccess_MemberRolePopover_OwnerProtection_AndRemoveWithUndoAtExactIndex()
    {
        using var host = new ArcTestHost(width: 640f, height: 760f);
        ShareAccess? share = null;
        (ShareMember Member, ShareRole Role)? roleChange = null;
        ShareMember? removed = null;
        (ShareMember Member, int Index)? restored = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new ShareAccess
                {
                    SelfId = "m1",
                    DefaultMembers = s_members,
                    OnRoleChange = (m, r) => roleChange = (m, r),
                    OnRemoveMember = m => removed = m,
                    OnUndoRemove = (m, idx) => restored = (m, idx),
                    OnReady = s => share = s,
                },
            ],
        });

        // Owner displays "Owner" + "(you)" and cannot be modified or removed
        var rows = host.FindAllBySlot("arc-share-member");
        Assert.Equal(4, rows.Count);
        Assert.Contains("Owner", rows[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("(you)", rows[0].TextContent, StringComparison.Ordinal);
        share!.ChangeRole(share.Members[0], ShareRole.Viewer);
        share.RemoveMember(share.Members[0]);
        Assert.Equal(ShareRole.Admin, share.Members[0].Role);
        Assert.Equal(4, share.Members.Count);

        // Open Tobias's role popover (first non-owner role button)
        var roleButtons = host.FindAllBySlot("arc-share-role");
        Assert.Equal(3, roleButtons.Count);
        host.Click(roleButtons[0]);

        var menu = host.FindBySlot("arc-share-role-menu");
        Assert.NotNull(menu);
        var options = host.FindAllBySlot("arc-share-role-option");
        Assert.Equal(4, options.Count);
        Assert.Equal("true", options[2].GetAttribute("aria-checked")); // Editor

        // Switch Tobias to Admin
        host.Click(options[3]);
        Assert.Null(host.FindBySlot("arc-share-role-menu"));
        Assert.Equal(ShareRole.Admin, share.Members[1].Role);
        Assert.Equal(ShareRole.Admin, roleChange?.Role);
        Assert.Equal("Tobias Brandt is now Admin", share.LastAnnouncement);

        // Re-open Tobias's menu and click destructive "Remove access" (index 1 of 4)
        host.Click(host.FindAllBySlot("arc-share-role")[0]);
        var removeItem = host.FindBySlot("arc-share-remove");
        Assert.NotNull(removeItem);
        host.Click(removeItem!);

        Assert.Equal("m2", removed?.Id);
        Assert.Equal(3, share.Members.Count);
        Assert.Equal("m3", share.Members[1].Id);
        Assert.NotNull(host.FindBySlot("arc-share-undo-banner"));

        // Click Undo -> restores Tobias at EXACT original index 1!
        host.Click(host.FindBySlot("arc-share-undo")!);
        Assert.Null(host.FindBySlot("arc-share-undo-banner"));
        Assert.Equal(4, share.Members.Count);
        Assert.Equal("m2", share.Members[1].Id);
        Assert.Equal(1, restored?.Index);
        Assert.Equal("Restored access for Tobias Brandt", share.LastAnnouncement);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShareAccess_GeneralAccess_LockGlobeMorph_ConditionalLinkRole_AndFixedWidthCopyLink()
    {
        using var host = new ArcTestHost(width: 640f, height: 760f);
        ShareAccess? share = null;
        var scopeEvents = new List<(ShareLinkScope Scope, ShareRole Role)>();
        string? copiedUrl = null;

        host.Mount(new Div
        {
            Class = "p-6 flex justify-center bg-background",
            Children =
            [
                new ShareAccess
                {
                    OrganizationName = "Fieldwork",
                    ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
                    DefaultMembers = s_members,
                    DefaultScope = ShareLinkScope.Restricted,
                    ClipboardCopyHandler = url => { copiedUrl = url; return Task.FromResult(true); },
                    OnScopeChange = (s, r) => scopeEvents.Add((s, r)),
                    OnReady = s => share = s,
                },
            ],
        });

        // Initially Restricted -> link-role dropdown is hidden
        Assert.Null(host.FindBySlot("arc-share-link-role"));
        Assert.Equal("restricted", host.FindBySlot("arc-share-scope-tile")!.GetAttribute("data-scope"));

        // Open scope selector popover & pick Workspace ("Anyone at Fieldwork")
        host.Click(host.FindBySlot("arc-share-scope")!);
        var scopeOpts = host.FindAllBySlot("arc-share-scope-option");
        Assert.Equal(3, scopeOpts.Count);
        Assert.Contains("Anyone at Fieldwork", scopeOpts[1].TextContent, StringComparison.Ordinal);
        host.Click(scopeOpts[1]);

        Assert.Equal(ShareLinkScope.Workspace, share!.CurrentScope);
        Assert.Equal("workspace", host.FindBySlot("arc-share-scope-tile")!.GetAttribute("data-scope"));
        Assert.NotNull(host.FindBySlot("arc-share-link-role"));

        // Verify Lock -> Users icon morph runs with ZERO full-panel DOM rebuilds!
        int buildsDuringScopeMorph = share.BuildCount;
        Assert.True(share.IsScopeMorphActive);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(buildsDuringScopeMorph, share.BuildCount);
        Assert.False(share.HasActiveAnimationTimer);

        // Open conditional link-role dropdown & choose Editor
        host.Click(host.FindBySlot("arc-share-link-role")!);
        var linkRoleOpts = host.FindAllBySlot("arc-share-role-option");
        Assert.Equal(3, linkRoleOpts.Count); // Viewer, Commenter, Editor (Admin excluded for links)
        host.Click(linkRoleOpts[2]);
        Assert.Equal(ShareRole.Editor, share.CurrentLinkRole);
        Assert.Equal((ShareLinkScope.Workspace, ShareRole.Editor), scopeEvents[^1]);

        // Switch to AnyoneWithLink -> Users -> Globe morph
        host.Click(host.FindBySlot("arc-share-scope")!);
        host.Click(host.FindAllBySlot("arc-share-scope-option")[2]);
        Assert.Equal(ShareLinkScope.AnyoneWithLink, share.CurrentScope);
        Assert.Equal("anyone", host.FindBySlot("arc-share-scope-tile")!.GetAttribute("data-scope"));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        // Fixed-width Copy link button morphs cleanly to "Link copied" without layout shift!
        var copyBtn = host.FindBySlot("arc-share-copy")!;
        float widthIdle = copyBtn.GetBoundingClientRect().Width;
        Assert.True(widthIdle > 60f);

        host.Click(copyBtn);
        Assert.Equal("https://uiarc.dev/files/q3-launch-plan", copiedUrl);
        var copyBtnCopied = host.FindBySlot("arc-share-copy")!;
        Assert.Equal("true", copyBtnCopied.GetAttribute("data-copied"));
        float widthCopied = copyBtnCopied.GetBoundingClientRect().Width;
        Assert.InRange(MathF.Abs(widthIdle - widthCopied), 0f, 0.5f);

        // Stroke-draw check animation completes with ZERO full-panel DOM rebuilds!
        int buildsDuringCheckDraw = share.BuildCount;
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.Equal(buildsDuringCheckDraw, share.BuildCount);

        // Resets to idle after 1900ms
        host.AdvanceClock(1900);
        Assert.Equal("false", host.FindBySlot("arc-share-copy")!.GetAttribute("data-copied"));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.False(share.HasActiveAnimationTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ShareAccess_LightDarkThemes_NarrowBreakpoint_MotionPolicy_AndCleanUnmount()
    {
        // 1. Narrow breakpoint (< 460 px) + French localization + Reduced/Off motion
        using (var narrowHost = new ArcTestHost(width: 380f, height: 740f))
        {
            ShareAccess? share = null;
            narrowHost.Mount(new Div
            {
                Class = "w-[360px]",
                Children =
                [
                    new ShareAccess
                    {
                        DocumentName = "Trail plan",
                        MotionLevel = ArcMotionLevel.Off,
                        ShareUrl = "",
                        Labels = new ShareAccessLabels
                        {
                            Title = name => $"Partager « {name} »",
                            Invite = "Inviter",
                        },
                        DefaultMembers = s_members,
                        OnReady = s => share = s,
                    },
                ],
            });

            var rootEl = narrowHost.FindBySlot("arc-share-access")!;
            Assert.Equal("true", rootEl.GetAttribute("data-narrow"));
            Assert.Contains("Partager « Trail plan »", rootEl.TextContent, StringComparison.Ordinal);
            Assert.Contains("Inviter", narrowHost.FindBySlot("arc-share-invite-btn")!.TextContent, StringComparison.Ordinal);
            // Empty ShareUrl disables Copy link
            Assert.NotNull(narrowHost.FindBySlot("arc-share-copy")!.GetAttribute("disabled"));

            // Under Off motion: scope change & invite snap immediately with ZERO animation timers ever started!
            share!.SetLinkScope(ShareLinkScope.AnyoneWithLink);
            narrowHost.Frame();
            Assert.False(share.HasActiveAnimationTimer);
            Assert.Equal(1.0, share.CurrentScopeMorphProgress, 3);
            Assert.Empty(narrowHost.Diagnostics);
        }

        // 2. Reduced motion: invalid email does NOT shake
        using (var reducedHost = new ArcTestHost(width: 560f, height: 640f))
        {
            ShareAccess? share = null;
            reducedHost.Mount(new ShareAccess
            {
                MotionLevel = ArcMotionLevel.Reduced,
                DefaultMembers = s_members,
                OnReady = s => share = s,
            });

            var input = reducedHost.FindAll(e => e is InputElement).Single();
            reducedHost.Click(input);
            reducedHost.TypeText("bad");
            reducedHost.KeyDown(input, PhysicalKey.Enter, "Enter");
            reducedHost.AdvanceClock(32);
            Assert.Equal(0.0, share!.CurrentShakeX, 3);
            Assert.Empty(reducedHost.Diagnostics);
        }

        // 3. Light vs Dark rendering & clean unmount while timers are active
        using (var host = new ArcTestHost(width: 600f, height: 680f))
        {
            ShareAccess? share = null;
            host.Mount(new Div
            {
                Class = "p-6 flex justify-center bg-background",
                Children =
                [
                    new ShareAccess
                    {
                        Title = "Share “Q3 launch plan”",
                        OrganizationName = "Fieldwork",
                        SelfId = "m1",
                        DefaultMembers = s_members,
                        Directory = s_directory,
                        OnReady = s => share = s,
                    },
                ],
            });

            using var lightBmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, Color.White) > 5000);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Frame();
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, Color.Black) > 5000);
            Assert.True(ArcTestHost.CountDifferentPixels(lightBmp, darkBmp) > 20000);

            // Start active animations + undo timer + copy timer, then unmount cleanly
            share!.SetLinkScope(ShareLinkScope.AnyoneWithLink);
            share.CopyLink();
            share.RemoveMember(share.Members[1]);
            host.Frame();
            Assert.True(share.HasActiveAnimationTimer);

            host.Root.Unmount();
            Assert.False(share.HasActiveAnimationTimer);
            // Advancing clock after unmount must not throw or emit diagnostics
            host.AdvanceClock(7000);
            Assert.Empty(host.Diagnostics);
        }

        // 4. Verify Gallery override registration resolves our dedicated ShareAccessDemo
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "share-access");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
    }
}
