using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwA.Arc.Pro;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="ShareAccess"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over <c>DemosPro</c>.
/// Demonstrates validated multi-email chips with ranked directory autocomplete, async invite handler
/// (with failure simulation), rolling collaborator count, per-member role popover + remove-with-Undo,
/// Lock ↔ Users ↔ Globe general access switcher, fixed-width Copy link, narrow responsive layout,
/// localization, and Reduced/Off motion compliance.
/// </summary>
public static partial class ShareAccessDemo
{
    private static readonly IReadOnlyList<ShareMember> s_defaultMembers =
    [
        new("m1", "Jasmine Brooks", "jasmine.brooks@fieldwork.example", ShareRole.Admin, IsOwner: true),
        new("m2", "Nathan Cole", "nathan.cole@fieldwork.example", ShareRole.Editor),
        new("m3", "Chloe Nguyen", "chloe.nguyen@fieldwork.example", ShareRole.Commenter),
        new("m4", "Daniel Kim", "daniel.kim@fieldwork.example", ShareRole.Viewer, Pending: true),
    ];

    private static readonly IReadOnlyList<ShareContact> s_directory =
    [
        new("Emma Collins", "emma.collins@fieldwork.example"),
        new("Marcus Johnson", "marcus.johnson@fieldwork.example"),
        new("Sofia Reyes", "sofia.reyes@fieldwork.example"),
        new("Owen Park", "owen.park@fieldwork.example"),
        new("Mira Holt", "mira.holt@fieldwork.example"),
        new("Tobias Brandt", "tobias.brandt@fieldwork.example"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("share-access", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Preview",
                "Type an email or name to pick from the ranked directory popover (ArrowUp/ArrowDown/Enter/Escape) or commit multiple chips with Comma, Enter, Space, or Tab. Change per-member roles or remove access with inline Undo, switch General access with the Lock ↔ Users ↔ Globe morph, and copy the link with zero layout shift.",
                toasts => new ShareAccessPreviewShowcase { Toasts = toasts },
                """
                using AwA.Arc.Pro;

                new ShareAccess
                {
                    Title = "Share “Q3 launch plan”",
                    OrganizationName = "Fieldwork",
                    SelfId = "m1",
                    ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
                    DefaultScope = ShareLinkScope.Restricted,
                    DefaultMembers = members,
                    Directory = workspaceDirectory,
                    OnInvite = m => Notify($"Invited {m.Email}"),
                    OnRoleChange = (m, role) => SaveRole(m.Id, role),
                    OnRemoveMember = m => RevokeAccess(m.Id),
                    OnScopeChange = (scope, role) => SaveLinkPolicy(scope, role),
                    OnDone = () => CloseDialog(),
                };
                """,
                IsHero: true,
                AwauiCode: """
                @using AwA.Arc.Pro

                <ShareAccess Title="Share “Q3 launch plan”"
                             OrganizationName="Fieldwork"
                             SelfId="m1"
                             ShareUrl="https://uiarc.dev/files/q3-launch-plan"
                             DefaultMembers="@_members"
                             Directory="@_directory" />
                """),
            new ComponentDemoSection(
                "Narrow dialog & localization",
                "Below 460 px the panel automatically switches to 16 px padding and stacks the invite role picker and Invite button beneath the address field. Supply ShareAccessLabels to translate every visible word and screen-reader announcement.",
                _ => new ShareAccessNarrowAndLocaleShowcase(),
                """
                new ShareAccess
                {
                    DocumentName = "Notes de terrain",
                    OrganizationName = "Atelier Nord",
                    ShareUrl = "https://atelier.example/docs/terrain",
                    DefaultScope = ShareLinkScope.Workspace,
                    Labels = new ShareAccessLabels
                    {
                        Title = name => $"Partager « {name} »",
                        InvitePlaceholder = "Ajouter par e-mail...",
                        Invite = "Inviter",
                        People = "Personnes ayant accès",
                        General = "Accès général",
                        CopyLink = "Copier le lien",
                        Copied = "Lien copié",
                        Done = "Terminé",
                    },
                };
                """),
            new ComponentDemoSection(
                "Reduced & Off motion",
                "Under Reduced motion, the rolling count, row highlight, scope icon morph, and copy check degrade to brief crossfades with zero shake or spatial slide. Under Off motion every state change snaps immediately with zero animation timers.",
                _ => new ShareAccessMotionShowcase(),
                """
                new ShareAccess
                {
                    Title = "Share “Design tokens”",
                    MotionLevel = ArcMotionLevel.Reduced,
                    DefaultMembers = members,
                };
                """),
        ],
        [
            new("Title / DocumentName", "string / string?", "\"Share “Q3 launch plan”\"", "Panel heading, or document name formatted through Labels.Title."),
            new("OrganizationName", "string", "\"\"", "Organization/workspace name shown in the Workspace general access scope."),
            new("DefaultMembers / Directory", "IReadOnlyList<...>", "null", "Initial collaborators and ranked directory contacts for autocomplete."),
            new("SelfId / CurrentUserEmail", "string?", "null", "Identifies the current user so their row shows the (you) badge."),
            new("DefaultScope / DefaultLinkRole", "ShareLinkScope / ShareRole", "Restricted / Viewer", "Initial general access visibility and permission role for link openers."),
            new("InviteHandler", "Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>?", "null", "Optional async invitation hook; spins the Invite button and keeps chips intact on error."),
            new("Labels", "ShareAccessLabels", "English defaults", "Localizes every label, validation message, and ARIA live announcement."),
            new("MotionLevel", "ArcMotionLevel?", "null (theme)", "Optional per-instance Full / Reduced / Off motion policy override."),
            new("OnInvite / OnPeopleInvited / OnRoleChange / OnRemoveMember / OnUndoRemove / OnScopeChange / OnCopyLink / OnDone", "Action<...>", "null", "Lifecycle and collaborator mutation callbacks."),
        ],
        Guidance: "Place ShareAccess inside a Dialog, Popover, or settings card to manage per-person permissions alongside link-sharing policy. Provide Directory contacts for instant prefix/substring autocomplete, wire InviteHandler for server-validated invites with automatic error recovery, and rely on built-in Undo restoration to protect against accidental removals.");

    internal sealed partial class ShareAccessPreviewShowcase : Component
    {
        private static readonly SegmentedOption[] s_serverOptions =
        [
            new("instant", "Instant"),
            new("async", "Async (650 ms)"),
            new("fail", "Server error"),
        ];

        private readonly State<string> _mode = new("instant");
        private readonly State<string> _lastEvent = new("Try typing \"em\" for autocomplete, or click a member's role menu.");

        public ToastStore? Toasts { get; set; }

        private async Task HandleAsyncInvite(IReadOnlyList<string> emails, ShareRole role, CancellationToken ct)
        {
            await Task.Delay(650, ct).ConfigureAwait(false);
            if (string.Equals(_mode.Peek(), "fail", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Invitation service is temporarily unavailable.");
            }
        }

        protected override Node Build()
        {
            string mode = _mode.Value;
            Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>? handler = mode == "instant"
                ? null
                : HandleAsyncInvite;

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Children =
                [
                    new ShareAccess
                    {
                        Title = "Share \u201CQ3 launch plan\u201D",
                        OrganizationName = "Fieldwork",
                        SelfId = "m1",
                        ShareUrl = "https://uiarc.dev/files/q3-launch-plan",
                        DefaultScope = ShareLinkScope.Restricted,
                        DefaultMembers = s_defaultMembers,
                        Directory = s_directory,
                        InviteHandler = handler,
                        OnPeopleInvited = (added, role) =>
                        {
                            string msg = added.Count == 1
                                ? $"Invited {added[0].Email} as {role}"
                                : $"Invited {added.Count} people as {role}";
                            _lastEvent.Value = msg;
                            Toasts?.Show("Invite sent", msg, ToastTone.Success, 2200);
                        },
                        OnRoleChange = (m, role) =>
                        {
                            _lastEvent.Value = $"{m.Name} updated to {role}";
                            Toasts?.Show("Role updated", $"{m.Name} \u2192 {role}", ToastTone.Info, 1800);
                        },
                        OnRemoveMember = m =>
                        {
                            _lastEvent.Value = $"Removed {m.Name} (Undo available in panel)";
                            Toasts?.Show("Access removed", $"{m.Name} \u2014 click Undo to restore.", ToastTone.Warning, 2000);
                        },
                        OnUndoRemove = (m, idx) =>
                        {
                            _lastEvent.Value = $"Restored {m.Name} at row #{idx + 1}";
                            Toasts?.Show("Restored", $"{m.Name} returned to original position.", ToastTone.Success, 1800);
                        },
                        OnScopeChange = (scope, role) =>
                        {
                            _lastEvent.Value = scope == ShareLinkScope.Restricted
                                ? "Link restricted to listed people"
                                : $"General access: {scope} ({role})";
                        },
                        OnCopyLink = _ => _lastEvent.Value = "Link copied to clipboard",
                        OnDone = () =>
                        {
                            _lastEvent.Value = "Sharing settings saved";
                            Toasts?.Show("Saved", "Sharing settings saved.", ToastTone.Success, 1800);
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ArcSegmentedControl
                            {
                                Options = s_serverOptions,
                                Value = mode,
                                ValueChanged = v => _mode.Value = v,
                                Size = ControlSize.Small,
                            },
                            new UIText(_lastEvent.Value) { Class = "text-xs text-secondary" },
                        ],
                    },
                ],
            };
        }
    }

    internal sealed partial class ShareAccessNarrowAndLocaleShowcase : Component
    {
        private static readonly ShareAccessLabels s_frenchLabels = new()
        {
            Title = static name => $"Partager \u00AB {name} \u00BB",
            InvitePlaceholder = "Ajouter par e-mail...",
            InviteAnotherPlaceholder = "Ajouter une autre adresse...",
            Invite = "Inviter",
            People = "Personnes ayant acc\u00E8s",
            General = "Acc\u00E8s g\u00E9n\u00E9ral",
            Owner = "Propri\u00E9taire",
            You = "(vous)",
            Pending = "Invitation envoy\u00E9e",
            Remove = "Retirer l\u2019acc\u00E8s",
            CopyLink = "Copier le lien",
            Copied = "Lien copi\u00E9",
            Done = "Termin\u00E9",
            Undo = "Annuler",
            Role = static r => r switch
            {
                ShareRole.Viewer => "Lecteur",
                ShareRole.Commenter => "Commentateur",
                ShareRole.Editor => "\u00C9diteur",
                _ => "Admin",
            },
            Scope = static (s, org) => s switch
            {
                ShareLinkScope.Restricted => "Acc\u00E8s restreint",
                ShareLinkScope.Workspace => $"Membres de {org}",
                _ => "Toute personne avec le lien",
            },
            ScopeDescription = static (s, org) => s switch
            {
                ShareLinkScope.Restricted => "Seules les personnes ajout\u00E9es peuvent ouvrir le document",
                ShareLinkScope.Workspace => $"Toute personne connect\u00E9e \u00E0 {org} peut ouvrir le lien",
                _ => "Toute personne sur Internet disposant du lien peut l\u2019ouvrir",
            },
        };

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full flex-wrap items-start justify-center gap-6",
                Children =
                [
                    new Div
                    {
                        Class = "w-[360px]",
                        Children =
                        [
                            new ShareAccess
                            {
                                DocumentName = "Notes de terrain",
                                OrganizationName = "Atelier Nord",
                                SelfId = "f1",
                                ShareUrl = "https://atelier.example/docs/terrain",
                                DefaultScope = ShareLinkScope.Workspace,
                                DefaultLinkRole = ShareRole.Commenter,
                                Labels = s_frenchLabels,
                                DefaultMembers =
                                [
                                    new("f1", "Camille Laurent", "camille@atelier.example", ShareRole.Admin, IsOwner: true),
                                    new("f2", "Lucas Moreau", "lucas@atelier.example", ShareRole.Editor),
                                    new("f3", "Ines Duarte", "ines@atelier.example", ShareRole.Viewer, Pending: true),
                                ],
                                OnDone = () => { },
                            },
                        ],
                    },
                ],
            };
        }
    }

    internal sealed partial class ShareAccessMotionShowcase : Component
    {
        protected override Node Build()
        {
            IReadOnlyList<ShareMember> team =
            [
                new("r1", "Mira Holt", "mira@fern.example", ShareRole.Admin, IsOwner: true),
                new("r2", "Tobias Brandt", "tobias@fern.example", ShareRole.Editor),
            ];

            return new Div
            {
                Class = "flex w-full flex-wrap items-start justify-center gap-6",
                Children =
                [
                    new Div
                    {
                        Class = "w-[400px]",
                        Children =
                        [
                            new ShareAccess
                            {
                                Title = "Reduced motion",
                                Description = "Soft crossfades only; zero shake or vertical roll.",
                                SelfId = "r1",
                                ShareUrl = "https://fern.example/d/reduced",
                                MotionLevel = ArcMotionLevel.Reduced,
                                DefaultMembers = team,
                                Directory = s_directory,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "w-[400px]",
                        Children =
                        [
                            new ShareAccess
                            {
                                Title = "Motion off",
                                Description = "Instant state transitions with zero animation timers.",
                                SelfId = "r1",
                                ShareUrl = "https://fern.example/d/off",
                                MotionLevel = ArcMotionLevel.Off,
                                DefaultMembers = team,
                                Directory = s_directory,
                            },
                        ],
                    },
                ],
            };
        }
    }
}
