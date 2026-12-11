using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class CommentThreadFidelityTests
{
    private static readonly CommentAuthor s_mina = new("u-mina", "Mina Park", role: "Design");
    private static readonly CommentAuthor s_leo = new("u-leo", "Leo Vance", role: "Maintainer");
    private static readonly CommentAuthor s_me = new("u-me", "Alex Rivera", role: "Author");

    private static IReadOnlyList<ThreadComment> CreateTree() =>
    [
        new ThreadComment("c1", s_mina, "Looks great @Leo Vance!", "2h")
        {
            CreatedAtUtc = new DateTimeOffset(2026, 12, 10, 10, 0, 0, TimeSpan.Zero),
            Reactions = [new CommentReaction("👍", ["u-leo"])],
            Replies =
            [
                new ThreadComment("c1-r1", s_leo, "Thanks @Mina Park, merging soon.", "1h")
                {
                    CreatedAtUtc = new DateTimeOffset(2026, 12, 10, 11, 0, 0, TimeSpan.Zero),
                },
                new ThreadComment("c1-r2", s_me, "I can follow up with tests.", "30m")
                {
                    CreatedAtUtc = new DateTimeOffset(2026, 12, 10, 11, 30, 0, TimeSpan.Zero),
                },
            ],
        },
        new ThreadComment("c2", s_me, "Checking dark theme contrast too.", "15m")
        {
            CreatedAtUtc = new DateTimeOffset(2026, 12, 10, 11, 45, 0, TimeSpan.Zero),
            IsResolved = true,
            Reactions =
            [
                new CommentReaction("🚀", ["u-mina", "u-leo", "u-me"]),
            ],
        },
    ];

    [Fact]
    public void Tokens_Palette_And_TreeHelpers_MatchOfficialSpecification()
    {
        // Official TKCode.Arc CommentThreadToken geometry constants
        Assert.Equal(22.0, CommentThreadTokens.ResolvedRadius);
        Assert.Equal(16.0, CommentThreadTokens.CommentRadius);
        Assert.Equal(14.0, CommentThreadTokens.FieldRadius);
        Assert.Equal(28.0, CommentThreadTokens.AvatarDiameter);
        Assert.Equal(22.0, CommentThreadTokens.ResolvedAvatarDiameter);
        Assert.Equal(20.0, CommentThreadTokens.SuggestionAvatarDiameter);
        Assert.Equal(28.0, CommentThreadTokens.ActionHeight);
        Assert.Equal(28.0, CommentThreadTokens.EmojiButtonSize);
        Assert.Equal(24.0, CommentThreadTokens.ReplyIndent);
        Assert.Equal(12.0, CommentThreadTokens.NarrowReplyIndent);
        Assert.Equal(420.0, CommentThreadTokens.NarrowBreakpoint);
        Assert.Equal(38.0, CommentThreadTokens.FieldMinHeight);
        Assert.Equal(160.0, CommentThreadTokens.FieldMaxHeight);
        Assert.Equal(38.0, CommentThreadTokens.SendHeight);
        Assert.Equal(32.0, CommentThreadTokens.CompactSendHeight);
        Assert.Equal(32.0, CommentThreadTokens.ResolveHeight);
        Assert.Equal(24.0, CommentThreadTokens.ResolvedIconSize);

        // Light & Dark OKLCH palettes resolve distinct tones
        var lightPal = CommentThreadTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var darkPal = CommentThreadTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(lightPal.IsDark);
        Assert.True(darkPal.IsDark);
        Assert.NotEqual(lightPal.SendHoverBackground, darkPal.SendHoverBackground);
        Assert.NotEqual(lightPal.RailColor, darkPal.RailColor);

        // Deterministic OKLCH avatar colors
        var av1 = CommentThreadTokens.ComputeAvatarColors("Mina Park", isDark: false);
        var av2 = CommentThreadTokens.ComputeAvatarColors("Mina Park", isDark: false);
        var avDark = CommentThreadTokens.ComputeAvatarColors("Mina Park", isDark: true);
        Assert.Equal(av1, av2);
        Assert.NotEqual(av1.Background, avDark.Background);

        // Immutable structural sharing: editing c2 preserves exact c1 reference
        var tree = CreateTree();
        var mapped = CommentThreadTree.Map(tree, "c2", c => c with { Body = "Updated" });
        Assert.Same(tree[0], mapped[0]);
        Assert.NotSame(tree[1], mapped[1]);
        Assert.Equal("Updated", mapped[1].Body);

        // Count, Authors, PathTo, Find
        Assert.Equal(4, CommentThreadTree.Count(tree));
        var authors = CommentThreadTree.Authors(tree);
        Assert.Equal(["u-mina", "u-leo", "u-me"], authors.Select(a => a.Id).ToArray());
        Assert.Equal(["c1", "c1-r2"], CommentThreadTree.PathTo(tree, "c1-r2"));
        Assert.Equal("c1-r1", CommentThreadTree.Find(tree, "c1-r1")?.Id);

        // Sorting: Oldest vs Newest vs Top
        var newest = CommentThreadTree.Sort(tree, CommentThreadSort.Newest);
        Assert.Equal("c2", newest[0].Id);
        var top = CommentThreadTree.Sort(tree, CommentThreadSort.Top);
        // c2 has 3 reactions (score 6) vs c1 has 1 reaction + 2 replies (score 4) -> c2 ranks first
        Assert.Equal("c2", top[0].Id);

        // Mention parsing & autocomplete query
        var segments = CommentThreadTree.SplitMentions("Hi @Leo Vance and @Mina Park!", [s_mina, s_leo, s_me]);
        Assert.Equal(2, segments.Count(s => s.IsMention));
        var q = CommentThreadTree.MatchMentionQuery("Ping @pa");
        Assert.NotNull(q);
        Assert.Equal((5, "pa"), q!.Value);
        var matches = CommentThreadTree.FilterSuggestions([s_mina, s_leo, s_me], "pa");
        Assert.Single(matches);
        Assert.Equal("Mina Park", matches[0].Name);

        // Relative time formatting
        var now = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal("Just now", CommentThreadTree.FormatRelativeTime(now.AddSeconds(-10), now));
        Assert.Equal("5m ago", CommentThreadTree.FormatRelativeTime(now.AddMinutes(-5), now));
        Assert.Equal("2h ago", CommentThreadTree.FormatRelativeTime(now.AddHours(-2), now));
        Assert.Equal("3d ago", CommentThreadTree.FormatRelativeTime(now.AddDays(-3), now));
    }

    [Fact]
    public void LazyOnDemandSubtrees_CollapsedBranches_UnopenedEditorsPickersConfirms_AndResolvedFace_StayUnmounted()
    {
        using var host = new ArcTestHost(width: 600f, height: 700f);
        CommentThread? thread = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[560px]",
            Children =
            [
                new CommentThread
                {
                    Title = "Perf audit",
                    CurrentUser = s_me,
                    ThreadComments = CreateTree(),
                    InitialCollapsedIds = ["c1"],
                    OnReady = t => thread = t,
                },
            ],
        });

        Assert.NotNull(thread);

        // c1 has 2 replies, but starts collapsed -> ONLY 2 top-level comments mounted (c1 and c2)!
        Assert.Equal(2, host.FindAllBySlot("arc-comment-item").Count);
        Assert.Equal(2, thread!.SubtreeStats.MountedComments);
        Assert.Equal(1, thread.SubtreeStats.CollapsedSubtrees);
        Assert.Equal(0, thread.SubtreeStats.MountedRails);
        Assert.Equal(0, thread.SubtreeStats.MountedEditors);
        Assert.Equal(0, thread.SubtreeStats.MountedPickers);
        Assert.Equal(0, thread.SubtreeStats.MountedConfirms);
        Assert.Empty(host.FindAllBySlot("arc-comment-editor"));
        Assert.Empty(host.FindAllBySlot("arc-comment-picker"));
        Assert.Empty(host.FindAllBySlot("arc-comment-confirm"));
        Assert.Empty(host.FindAllBySlot("arc-comment-mentions"));
        Assert.Empty(host.FindAllBySlot("arc-comment-replying-bar"));
        Assert.False(thread.HasActiveAnimationTimer);

        // Expand c1 -> replies and retained DrawingSurface rail mount on demand!
        var toggle = Assert.Single(host.FindAllBySlot("arc-comment-replies-toggle"));
        host.Click(toggle);
        Assert.Equal(4, host.FindAllBySlot("arc-comment-item").Count);
        Assert.Equal(4, thread.SubtreeStats.MountedComments);
        Assert.Equal(0, thread.SubtreeStats.CollapsedSubtrees);
        Assert.Equal(1, thread.SubtreeStats.MountedRails);

        // Hovering the retained DrawingSurface connector rail causes ZERO CommentThread Build() calls!
        var rail = Assert.Single(host.FindAllBySlot("arc-comment-rail"));
        int buildsBeforeHover = thread.BuildCount;
        host.MoveTo(rail);
        host.MoveTo(new Point(0, 0));
        Assert.Equal(buildsBeforeHover, thread.BuildCount);

        // Clicking the rail collapses c1 again -> back to 2 mounted comments!
        host.Click(rail);
        Assert.Equal(2, host.FindAllBySlot("arc-comment-item").Count);
        Assert.Equal(0, thread.SubtreeStats.MountedRails);

        // Resolving folds the whole thread -> ZERO comment nodes mounted!
        thread.Resolve();
        host.Frame();
        Assert.True(thread.IsThreadResolved);
        Assert.Empty(host.FindAllBySlot("arc-comment-item"));
        Assert.Equal(0, thread.SubtreeStats.MountedComments);
        Assert.Single(host.FindAllBySlot("arc-comment-resolved"));
    }

    [Fact]
    public void InteractiveFlows_Reply_Edit_DeleteWithUndo_Reactions_Mentions_Sort_And_Filter()
    {
        using var host = new ArcTestHost(width: 600f, height: 800f);
        CommentThread? thread = null;
        var changes = new List<CommentThreadChange>();

        host.Mount(new Div
        {
            Class = "p-4 w-[560px]",
            Children =
            [
                new CommentThread
                {
                    Title = "Release checklist",
                    CurrentUser = s_me,
                    People = [s_me, s_mina, s_leo],
                    ThreadComments = CreateTree(),
                    ShowToolbar = true,
                    MotionLevel = ArcMotionLevel.Off,
                    OnCommentsChanged = (_, c) => changes.Add(c),
                    OnReady = t => thread = t,
                },
            ],
        });

        Assert.NotNull(thread);
        Assert.Equal(4, host.FindAllBySlot("arc-comment-item").Count);

        // 1. Reaction toggle via picker
        var addReactButtons = host.FindAllBySlot("arc-comment-add-reaction");
        host.Click(addReactButtons[0]);
        Assert.Equal(1, thread!.SubtreeStats.MountedPickers);
        var pickerEmojis = host.FindAllBySlot("arc-comment-picker-emoji");
        Assert.Equal(6, pickerEmojis.Count);
        host.Click(pickerEmojis[1]); // ❤️
        Assert.Equal(0, thread.SubtreeStats.MountedPickers);
        Assert.Equal(CommentThreadChangeKind.React, changes[^1].Kind);
        Assert.True(changes[^1].Added);

        // 2. Edit own comment (c2 belongs to s_me)
        thread.BeginEdit("c2");
        host.Frame();
        Assert.Equal(1, thread.SubtreeStats.MountedEditors);
        thread.SaveEdit("c2", "Dark theme contrast verified at 12:1.");
        host.Frame();
        Assert.Equal(0, thread.SubtreeStats.MountedEditors);
        var edited = CommentThreadTree.Find(thread.EffectiveComments, "c2");
        Assert.NotNull(edited);
        Assert.True(edited!.IsEdited);
        Assert.Equal("Dark theme contrast verified at 12:1.", edited.Body);

        // 3. Delete leaf comment (c2) with confirm + Undo
        thread.BeginConfirmDelete("c2");
        host.Frame();
        Assert.Equal(1, thread.SubtreeStats.MountedConfirms);
        var confirmDeleteBtn = Assert.Single(host.FindAllBySlot("arc-comment-confirm-delete"));
        host.Click(confirmDeleteBtn);
        Assert.Null(CommentThreadTree.Find(thread.EffectiveComments, "c2"));
        var undoBtn = Assert.Single(host.FindAllBySlot("arc-comment-undo"));
        host.Click(undoBtn);
        Assert.NotNull(CommentThreadTree.Find(thread.EffectiveComments, "c2"));

        // 4. Delete parent with replies (c1) -> becomes quiet deleted placeholder keeping replies
        thread.DeleteComment("c1");
        host.Frame();
        var deletedParent = CommentThreadTree.Find(thread.EffectiveComments, "c1");
        Assert.NotNull(deletedParent);
        Assert.True(deletedParent!.IsDeleted);
        Assert.Equal(2, deletedParent.Replies.Count);
        Assert.Single(host.FindAllBySlot("arc-comment-deleted"));
        thread.UndoDelete();
        host.Frame();

        // 5. @mention autocomplete + Cmd/Ctrl+Enter submission
        thread.ReplyTo("c1-r2"); // depth 2 -> clamped to MaxDepth=2
        host.Frame();
        Assert.Single(host.FindAllBySlot("arc-comment-replying-bar"));
        var input = Assert.Single(host.FindAllBySlot("arc-comment-composer-input"));
        host.Click(input);
        host.TypeText("Nice @mi");
        var mentionOptions = host.FindAllBySlot("arc-comment-mention-option");
        Assert.Single(mentionOptions);
        host.KeyDown(input, PhysicalKey.Enter, "Enter"); // inserts "@Mina Park "
        Assert.Empty(host.FindAllBySlot("arc-comment-mentions"));
        host.KeyDown(input, PhysicalKey.Enter, "Enter", KeyModifiers.Control); // submits
        Assert.Equal(CommentThreadChangeKind.Reply, changes[^1].Kind);
        Assert.Equal(5, CommentThreadTree.Count(thread.EffectiveComments));

        // 6. Sort & Show Resolved filter
        var newestBtn = Assert.Single(host.FindAllBySlot("arc-comment-sort-newest"));
        host.Click(newestBtn);
        Assert.Equal(CommentThreadSort.Newest, thread.ActiveSort);

        var filterBtn = Assert.Single(host.FindAllBySlot("arc-comment-filter-resolved"));
        host.Click(filterBtn); // hides c2 (IsResolved = true)
        Assert.DoesNotContain(host.FindAllBySlot("arc-comment-item"), e => e.GetAttribute("data-comment-id") == "c2");
    }

    [Fact]
    public void MotionCompliance_ZeroDomRebuildsDuringTransition_AndZeroIdleTimers()
    {
        using var host = new ArcTestHost(width: 600f, height: 600f);
        CommentThread? thread = null;

        host.Mount(new Div
        {
            Class = "p-4 w-[560px]",
            Children =
            [
                new CommentThread
                {
                    Title = "Motion check",
                    CurrentUser = s_me,
                    ThreadComments = CreateTree(),
                    MotionLevel = ArcMotionLevel.Full,
                    OnReady = t => thread = t,
                },
            ],
        });

        Assert.NotNull(thread);
        Assert.False(thread!.HasActiveAnimationTimer);

        // Trigger Resolve -> starts imperative micro-motion transition
        thread.Resolve();
        host.Frame();
        Assert.True(thread.HasActiveAnimationTimer);

        int buildsAfterResolve = thread.BuildCount;
        // Advance clock through the full 240ms transition: ZERO DOM rebuilds!
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterResolve, thread.BuildCount);
        Assert.False(thread.HasActiveAnimationTimer);

        // Off motion: never starts a timer at all
        using var hostOff = new ArcTestHost(width: 600f, height: 600f);
        CommentThread? offThread = null;
        hostOff.Mount(new CommentThread
        {
            Title = "Off motion",
            CurrentUser = s_me,
            ThreadComments = CreateTree(),
            MotionLevel = ArcMotionLevel.Off,
            OnReady = t => offThread = t,
        });
        offThread!.Resolve();
        hostOff.Frame();
        Assert.False(offThread.HasActiveAnimationTimer);
    }

    [Fact]
    public void GalleryDemo_RegistersAndRendersCommentThreadPageAndPlayground()
    {
        using var host = new ArcTestHost(width: 960f, height: 900f);
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "comment-thread");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        var playground = spec.Examples[0].Playground!;
        var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var knob in playground.Knobs)
        {
            defaults[knob.Name] = knob.DefaultValue;
        }

        var toasts = new ToastStore();
        host.Mount(new Div
        {
            Class = "p-6 flex flex-col gap-6",
            Children =
            [
                spec.Examples[0].CreatePreview(toasts),
                playground.CreatePreview(defaults, toasts),
            ],
        });

        Assert.True(host.FindAllBySlot("arc-comment-thread").Count >= 2);
        Assert.NotEmpty(host.FindAllBySlot("arc-comment-item"));
    }
}
