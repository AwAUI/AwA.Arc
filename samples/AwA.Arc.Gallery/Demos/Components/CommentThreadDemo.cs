using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="CommentThread"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over <c>DemosBatchC</c>.
/// Demonstrates nested discussion trees with deterministic OKLCH avatars, role badges, hover-highlighted
/// retained <see cref="DrawingSurface"/> connector rails, toggleable reactions &amp; inline picker,
/// inline Edit / Delete (with Confirm &amp; Undo), @mention autocomplete, Sort &amp; Show Resolved filtering,
/// Resolve ↔ Reopen chip morph, and <c>c5af74c8</c> lazy on-demand subtrees.
/// </summary>
public static partial class CommentThreadDemo
{
    private static readonly CommentAuthor s_mina = new("u-mina", "Mina Park", role: "Design");
    private static readonly CommentAuthor s_leo = new("u-leo", "Leo Vance", role: "Maintainer");
    private static readonly CommentAuthor s_you = new("u-you", "Alex Rivera", role: "Author");
    private static readonly CommentAuthor s_sam = new("u-sam", "Samira Patel", role: "QA");

    private static readonly IReadOnlyList<CommentAuthor> s_people = [s_you, s_mina, s_leo, s_sam];

    private static IReadOnlyList<ThreadComment> CreateSeedComments() =>
    [
        new ThreadComment("c-1", s_mina, "The hero headline reads much sharper now. @Leo Vance can we tighten the tracking on mobile?", "2h")
        {
            CreatedAtUtc = DateTimeOffset.UtcNow.AddHours(-2),
            Reactions =
            [
                new CommentReaction("👍", ["u-leo", "u-you"]),
                new CommentReaction("✨", ["u-sam"]),
            ],
            Replies =
            [
                new ThreadComment("c-1-1", s_leo, "Good catch @Mina Park — pushed -0.02em tracking at <420px.", "1h")
                {
                    CreatedAtUtc = DateTimeOffset.UtcNow.AddHours(-1),
                    Reactions = [new CommentReaction("🚀", ["u-mina"])],
                },
                new ThreadComment("c-1-2", s_you, "Verified on both Light and Dark OKLCH themes. Ready to ship!", "24m")
                {
                    CreatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-24),
                    IsEdited = true,
                },
            ],
        },
        new ThreadComment("c-2", s_sam, "Checked keyboard focus order and Escape dismissal on the @mention listbox — all green.", "45m")
        {
            CreatedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-45),
            IsResolved = true,
            Reactions = [new CommentReaction("✅", ["u-mina", "u-leo", "u-you"])],
        },
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("comment-thread", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "CommentThread",
            [
                new PlaygroundKnob(
                    "Sort",
                    PlaygroundKnobKind.Choice,
                    "Oldest",
                    Group: "Feed",
                    Choices:
                    [
                        new("Oldest", "Oldest"),
                        new("Newest", "Newest"),
                        new("Top", "Top"),
                    ]),
                new PlaygroundKnob("ShowToolbar", PlaygroundKnobKind.Switch, true, Group: "Feed"),
                new PlaygroundKnob("ShowResolved", PlaygroundKnobKind.Switch, true, Group: "Feed"),
                new PlaygroundKnob("Narrow", PlaygroundKnobKind.Switch, false, Group: "Layout"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (IReadOnlyDictionary<string, object> values, ToastStore toasts) =>
            {
                var sort = ParseSort(values);
                bool showToolbar = GetBool(values, "ShowToolbar", true);
                bool showResolved = GetBool(values, "ShowResolved", true);
                bool narrow = GetBool(values, "Narrow", false);
                var motion = ParseMotion(values);

                return new Div
                {
                    Class = narrow ? "w-full max-w-[380px] mx-auto" : "w-full max-w-[560px] mx-auto",
                    Children =
                    [
                        new CommentThread
                        {
                            Title = "Hero headline & mobile typography",
                            CurrentUser = s_you,
                            People = s_people,
                            ThreadComments = CreateSeedComments(),
                            Sort = sort,
                            ShowToolbar = showToolbar,
                            ShowResolved = showResolved,
                            IsNarrow = narrow,
                            MotionLevel = motion,
                            OnCommentsChanged = (_, change) =>
                                toasts?.Show($"Comment {change.Kind.ToString().ToLowerInvariant()}ed"),
                            OnResolvedChanged = resolved =>
                                toasts?.Show(resolved ? "Thread resolved" : "Thread reopened"),
                        },
                    ],
                };
            },
            (IReadOnlyDictionary<string, object> values) =>
            {
                var sort = ParseSort(values);
                bool showToolbar = GetBool(values, "ShowToolbar", true);
                bool showResolved = GetBool(values, "ShowResolved", true);
                return $"""
                    <CommentThread Title="Hero headline & mobile typography"
                                   ThreadComments="@_comments"
                                   CurrentUser="@_me"
                                   Sort="CommentThreadSort.{sort}"
                                   ShowToolbar="{(showToolbar ? "true" : "false")}"
                                   ShowResolved="{(showResolved ? "true" : "false")}" />
                    """;
            },
            (IReadOnlyDictionary<string, object> values) =>
            {
                var sort = ParseSort(values);
                bool showToolbar = GetBool(values, "ShowToolbar", true);
                bool showResolved = GetBool(values, "ShowResolved", true);
                bool narrow = GetBool(values, "Narrow", false);
                var motion = ParseMotion(values);
                return $$"""
                    new CommentThread
                    {
                        Title = "Hero headline & mobile typography",
                        CurrentUser = currentUser,
                        People = people,
                        ThreadComments = comments,
                        Sort = CommentThreadSort.{{sort}},
                        ShowToolbar = {{(showToolbar ? "true" : "false")}},
                        ShowResolved = {{(showResolved ? "true" : "false")}},
                        IsNarrow = {{(narrow ? "true" : "false")}},
                        MotionLevel = ArcMotionLevel.{{motion}},
                    };
                    """;
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive review thread",
                    "Full 1:1 Arc discussion thread: hover or click the retained DrawingSurface connector rail to collapse sub-threads, toggle emoji reactions, type @ in the composer for mention autocomplete, edit or delete your own comments with Undo, sort by Oldest / Newest / Top, and fold the thread into a compact Resolved chip.",
                    toasts => new CommentThreadHeroDemo { Toasts = toasts },
                    """
                    new CommentThread
                    {
                        Title = "Hero headline & mobile typography",
                        CurrentUser = currentUser,
                        People = people,
                        ThreadComments = comments,
                        ShowToolbar = true,
                        OnCommentsChanged = (next, change) => Sync(change),
                        OnResolvedChanged = resolved => SaveResolved(resolved),
                    };
                    """,
                    IsHero: true,
                    Playground: playground,
                    AwauiCode: """
                    <CommentThread Title="Hero headline & mobile typography"
                                   ThreadComments="@_comments"
                                   CurrentUser="@_me"
                                   ShowToolbar="true" />
                    """),
                new ComponentDemoSection(
                    "Lazy on-demand subtrees & collapsed branches",
                    "Collapsed reply branches, unopened inline editors, reaction pickers, and delete confirmations are never mounted until opened — keeping large multi-branch discussions lightweight with zero idle timers.",
                    _ => new CommentThreadLazyDemo(),
                    """
                    new CommentThread
                    {
                        Title = "RFC-042: Streaming renderer",
                        ThreadComments = comments,
                        InitialCollapsedIds = ["rfc-1", "rfc-2"],
                    };
                    """),
                new ComponentDemoSection(
                    "Localization & compact legacy mode",
                    "Override CommentThreadLabels to translate every visible word and plural rule, or pass legacy CommentItem records with OnReply for zero-migration compatibility.",
                    _ => new CommentThreadLocalizedDemo(),
                    """
                    new CommentThread
                    {
                        Title = "Revue de maquette",
                        ThreadComments = comments,
                        Labels = new CommentThreadLabels
                        {
                            Resolve = "Résoudre",
                            Resolved = "Résolu",
                            Reopen = "Rouvrir",
                            Reply = "Répondre",
                            Send = "Envoyer",
                        },
                    };
                    """),
            ],
            [
                new("ThreadComments", "IReadOnlyList<ThreadComment>?", "null", "Rich immutable comment tree with authors, roles, reactions, edited/deleted/resolved flags, and nested replies."),
                new("Comments", "IReadOnlyList<CommentItem>", "Empty", "Backward-compatible legacy comment items with recursive Replies lists."),
                new("CurrentUser", "CommentAuthor", "You", "The signed-in user; their own comments show Edit and Delete actions."),
                new("People", "IReadOnlyList<CommentAuthor>?", "null", "Mentionable people for @autocomplete (defaults to thread participants plus CurrentUser)."),
                new("Title", "string?", "null", "Optional discussion title displayed in the header and resolved chip."),
                new("IsResolved", "bool", "false", "Folds the thread into a compact 22px-radius Resolved chip with participant stack and Reopen button."),
                new("Sort", "CommentThreadSort", "Oldest", "Top-level sort order: Oldest, Newest, or Top (reactions + replies)."),
                new("ShowToolbar", "bool", "false", "Displays Sort pills and Show Resolved filter toggle in the header."),
                new("ShowResolved", "bool", "true", "Includes or hides individually resolved comments."),
                new("MaxDepth", "int", "2", "Maximum nesting depth; deeper replies attach to the deepest allowed ancestor."),
                new("InitialCollapsedIds", "IReadOnlyCollection<string>?", "null", "Comment ids whose reply subtrees start lazily collapsed (unmounted until expanded)."),
                new("Labels", "CommentThreadLabels", "Default", "Custom localized labels and plural formatters for every visible string and aria-label."),
                new("MotionLevel", "ArcMotionLevel?", "Theme default", "Per-instance motion compliance override (Full, Reduced, or Off)."),
                new("OnReply", "Action<string, string>?", "null", "Backward-compatible callback invoked with (parentId, body) on submit."),
                new("OnCommentsChanged", "Action<IReadOnlyList<ThreadComment>, CommentThreadChange>?", "null", "Raised after every mutation with the new immutable tree and discrete change record."),
                new("OnResolvedChanged", "Action<bool>?", "null", "Raised when the thread is resolved or reopened."),
            ]);
    }

    private static CommentThreadSort ParseSort(IReadOnlyDictionary<string, object> values)
        => values.TryGetValue("Sort", out var raw) && raw is string s && Enum.TryParse<CommentThreadSort>(s, out var parsed)
            ? parsed
            : CommentThreadSort.Oldest;

    private static ArcMotionLevel ParseMotion(IReadOnlyDictionary<string, object> values)
        => values.TryGetValue("Motion", out var raw) && raw is string s && Enum.TryParse<ArcMotionLevel>(s, out var parsed)
            ? parsed
            : ArcMotionLevel.Full;

    private static bool GetBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private sealed partial class CommentThreadHeroDemo : Component
    {
        public ToastStore? Toasts { get; set; }

        protected override Node Build() => new Div
        {
            Class = "w-full max-w-[560px] mx-auto",
            Children =
            [
                new CommentThread
                {
                    Title = "Hero headline & mobile typography",
                    CurrentUser = s_you,
                    People = s_people,
                    ThreadComments = CreateSeedComments(),
                    ShowToolbar = true,
                    OnCommentsChanged = (_, change) =>
                        Toasts?.Show($"Comment {change.Kind.ToString().ToLowerInvariant()}ed"),
                    OnResolvedChanged = resolved =>
                        Toasts?.Show(resolved ? "Thread resolved" : "Thread reopened"),
                },
            ],
        };
    }

    private sealed partial class CommentThreadLazyDemo : Component
    {
        private static readonly IReadOnlyList<ThreadComment> s_largeSeed =
        [
            new ThreadComment("rfc-1", s_leo, "Should we batch style overrides per frame or flush immediately on pointer leave?", "3h")
            {
                Reactions = [new CommentReaction("👀", ["u-mina", "u-you"])],
                Replies =
                [
                    new ThreadComment("rfc-1-a", s_mina, "Immediate flush on pointer leave keeps hover release crisp at 120Hz.", "2h"),
                    new ThreadComment("rfc-1-b", s_sam, "Confirmed — zero extra Build() calls in our perf harness.", "1h"),
                    new ThreadComment("rfc-1-c", s_you, "Locked in. Collapsed subtrees stay completely unmounted too.", "40m"),
                ],
            },
            new ThreadComment("rfc-2", s_mina, "What about deleted parent comments that still have active replies?", "2h")
            {
                IsDeleted = true,
                Replies =
                [
                    new ThreadComment("rfc-2-a", s_leo, "They collapse into a quiet placeholder while preserving the child conversation.", "1h"),
                ],
            },
        ];

        protected override Node Build() => new Div
        {
            Class = "w-full max-w-[560px] mx-auto flex flex-col gap-2",
            Children =
            [
                new UIText("Both branches start collapsed — expand either branch to mount its replies on demand.")
                {
                    Class = "text-xs text-muted",
                },
                new CommentThread
                {
                    Title = "RFC-042: Streaming renderer",
                    CurrentUser = s_you,
                    People = s_people,
                    ThreadComments = s_largeSeed,
                    InitialCollapsedIds = ["rfc-1", "rfc-2"],
                },
            ],
        };
    }

    private sealed partial class CommentThreadLocalizedDemo : Component
    {
        private static readonly CommentThreadLabels s_french = new()
        {
            Thread = "Fil de discussion",
            CommentCount = static c => $"{c} {(c == 1 ? "commentaire" : "commentaires")}",
            PeopleCount = static c => $"{c} {(c == 1 ? "personne" : "personnes")}",
            Resolve = "Résoudre",
            Resolved = "Résolu",
            Reopen = "Rouvrir",
            Reply = "Répondre",
            Edit = "Modifier",
            Delete = "Supprimer",
            Cancel = "Annuler",
            Send = "Envoyer",
            Save = "Enregistrer",
            Edited = "modifié",
            DeleteConfirm = "Supprimer ce commentaire ?",
            ShowReplies = static c => $"Afficher {c} {(c == 1 ? "réponse" : "réponses")}",
            HideReplies = "Masquer les réponses",
            ReplyingTo = static n => $"Réponse à {n}",
        };

        protected override Node Build() => new Div
        {
            Class = "w-full max-w-[400px] mx-auto",
            Children =
            [
                new CommentThread
                {
                    Title = "Revue de maquette",
                    CurrentUser = s_you,
                    ThreadComments =
                    [
                        new ThreadComment("fr-1", s_mina, "La grille responsive à 420px fonctionne parfaitement.", "12m")
                        {
                            Reactions = [new CommentReaction("🎉", ["u-you"])],
                        },
                    ],
                    Placeholder = "Répondre ou @mentionner...",
                    Labels = s_french,
                    IsNarrow = true,
                },
            ],
        };
    }
}
