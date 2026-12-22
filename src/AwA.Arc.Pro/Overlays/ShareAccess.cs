using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>
/// Arc Pro share access dialog/panel rebuilt with 1:1 fidelity against official <c>TKCode.Arc.ShareAccess</c>
/// and zero-rebuild micro-animations:
/// <list type="bullet">
///   <item>Validated multi-email chip input (comma/Enter/Space/Tab commit, multi-email paste, Backspace removal, inline error with stiff-spring shake, duplicate detection).</item>
///   <item>Ranked prefix/substring directory autocomplete popover with ArrowUp/ArrowDown/Enter/Tab/Escape keyboard navigation.</item>
///   <item>Zero-rebuild directional rolling collaborator count, deterministic OKLCH avatars, Owner &amp; (you) badges, pending invite pill, and fading newly-invited row accent highlight.</item>
///   <item>Per-member floating role popover (Viewer / Commenter / Editor / Admin + destructive Remove access) with morphing labels and check marks.</item>
///   <item>Inline Remove-with-Undo banner restoring removed collaborators at their exact original index.</item>
///   <item>General access section with retained <see cref="DrawingSurface"/> Lock ↔ Users ↔ Globe icon morph, scope selector popover, conditional link-role dropdown, and fixed-width Copy link button with zero layout shift.</item>
///   <item>Light/Dark theme tokens, responsive narrow layout (&lt; 460 px), and Full / Reduced / Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ShareAccess : Component
{
    private const string DefaultTitle = "Share \u201CQ3 launch plan\u201D";
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly ShareRole[] s_allRoles =
    [
        ShareRole.Viewer,
        ShareRole.Commenter,
        ShareRole.Editor,
        ShareRole.Admin,
    ];

    private static readonly ShareRole[] s_linkRoles =
    [
        ShareRole.Viewer,
        ShareRole.Commenter,
        ShareRole.Editor,
    ];

    private static readonly ShareLinkScope[] s_allScopes =
    [
        ShareLinkScope.Restricted,
        ShareLinkScope.Workspace,
        ShareLinkScope.AnyoneWithLink,
    ];

    private enum OpenMenuKind
    {
        None,
        InviteRole,
        MemberRole,
        Scope,
        LinkRole,
    }

    private readonly record struct FloatingMenuPlacement(float Top, float Right, bool AlignLeft, float Left, float MinWidth);

    // Discrete UI states (mutated ONLY on user interaction / async completion, NEVER per animation frame)
    private readonly State<List<ShareMember>> _members = new(() => new List<ShareMember>());
    private readonly State<string> _inviteEmail = new("");
    private readonly State<List<string>> _chips = new(() => new List<string>());
    private readonly State<string?> _validationError = new((string?)null);
    private readonly State<ShareRole> _inviteRole = new(ShareRole.Editor);
    private readonly State<ShareLinkScope> _scope = new(ShareLinkScope.Restricted);
    private readonly State<ShareRole> _linkRole = new(ShareRole.Viewer);
    private readonly State<string?> _status = new((string?)null);
    private readonly State<string> _liveAnnouncement = new("");
    private readonly State<(ShareMember Member, int Index)?> _removedUndo = new(((ShareMember, int)?)null);
    private readonly State<bool> _isInviting = new(false);
    private readonly State<bool> _copied = new(false);
    private readonly State<bool> _narrow = new(false);
    private readonly State<OpenMenuKind> _openMenu = new(OpenMenuKind.None);
    private readonly State<string?> _openMenuMemberId = new((string?)null);
    private readonly State<int> _menuHighlightIndex = new(-1);
    private readonly State<int> _suggestionHighlightIndex = new(0);
    private readonly State<bool> _suggestionsDismissed = new(false);

    // Zero-rebuild DOM element references
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _chipFieldRef = new();
    private readonly Ref<Element> _inputRef = new();
    private readonly Ref<Element> _inviteRoleTriggerRef = new();
    private readonly Ref<Element> _scopeTriggerRef = new();
    private readonly Ref<Element> _linkRoleTriggerRef = new();
    private readonly Ref<Element> _activeMenuRef = new();
    private readonly Ref<Element> _suggestionsRef = new();
    private readonly Ref<Element> _countPrevRef = new();
    private readonly Ref<Element> _countCurrRef = new();
    private readonly Ref<Element> _scopeTileSurfaceRef = new();
    private readonly Ref<Element> _copyGlyphSurfaceRef = new();
    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _memberRoleTriggerRefs = new(StringComparer.Ordinal);

    // Zero-idle-timer motion engine & disposable resources
    private readonly ShareAccessAnimator _anim = new();
    private readonly List<string> _clearedHighlightsScratch = new(4);
    private IDisposable? _animTimer;
    private IDisposable? _copyTimer;
    private IDisposable? _undoTimer;
    private CancellationTokenSource? _inviteCts;
    private TimeSpan? _lastAnimClock;
    private UIRoot? _subscribedRoot;
    private FloatingMenuPlacement _menuPlacement;
    private bool _initialized;
    private bool _readyNotified;
    private bool _scopeChangedOnce;
    private int _buildCount;

    // ────────────────────────── Public API (100% Backward Compatible + Official TKCode.Arc Parity) ──────────────────────────

    /// <summary>Explicit panel heading. When left at default and <see cref="DocumentName"/> is set, <see cref="Labels"/> formats the title.</summary>
    public string Title { get; set; } = DefaultTitle;

    /// <summary>Optional document name formatted via <see cref="ShareAccessLabels.Title"/> (TKCode.Arc parity).</summary>
    public string? DocumentName { get; set; }

    /// <summary>Optional subtitle displayed beneath the panel heading.</summary>
    public string? Description { get; set; }

    /// <summary>Document URL copied by the Copy link button; null or empty disables Copy link.</summary>
    public string ShareUrl { get; set; } = "https://uiarc.dev/files/q3-launch-plan";

    /// <summary>Optional organization/workspace name used by the Workspace link scope (e.g. "Anyone at Fieldwork").</summary>
    public string OrganizationName { get; set; } = "";

    /// <summary>Member Id of the current user; their row displays the <c>(you)</c> badge.</summary>
    public string? SelfId { get; set; }

    /// <summary>Optional email of the current user (case-insensitive fallback for the <c>(you)</c> badge).</summary>
    public string? CurrentUserEmail { get; set; }

    /// <summary>Initial collaborators shown in the People with access list.</summary>
    public IReadOnlyList<ShareMember>? DefaultMembers { get; set; }

    /// <summary>Workspace directory contacts suggested in the ranked autocomplete popover while typing.</summary>
    public IReadOnlyList<ShareContact>? Directory { get; set; }

    /// <summary>Initial general access link scope.</summary>
    public ShareLinkScope DefaultScope { get; set; } = ShareLinkScope.Restricted;

    /// <summary>Initial role selected for new invitations (defaults to <see cref="ShareRole.Editor"/>).</summary>
    public ShareRole DefaultInviteRole { get; set; } = ShareRole.Editor;

    /// <summary>Initial link permission role when scope is not Restricted (defaults to <see cref="ShareRole.Viewer"/>).</summary>
    public ShareRole DefaultLinkRole { get; set; } = ShareRole.Viewer;

    /// <summary>Customizable text strings and screen-reader announcements.</summary>
    private ShareAccessLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ShareAccessLabels Labels
    {
        get => _labelsOverride ?? ShareAccessLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override; null inherits <see cref="ArcThemeManager.MotionLevel"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Auto-dismiss timeout for the inline Undo removal banner in ms (0 disables auto-dismiss).</summary>
    public int UndoTimeoutMs { get; set; } = ShareAccessTokens.DefaultUndoTimeoutMs;

    /// <summary>
    /// Optional async invite handler invoked before adding invited emails to the member list.
    /// While running, the Invite button displays a spinner; if it throws, the inline error appears and chips remain intact.
    /// </summary>
    public Func<IReadOnlyList<string>, ShareRole, CancellationToken, Task>? InviteHandler { get; set; }

    /// <summary>Optional clipboard copy override (primarily for headless tests and custom platforms).</summary>
    public Func<string, Task<bool>>? ClipboardCopyHandler { get; set; }

    /// <summary>Raised for each newly invited collaborator.</summary>
    public Action<ShareMember>? OnInvite { get; set; }

    /// <summary>Raised once per invite batch with all added members and their assigned role.</summary>
    public Action<IReadOnlyList<ShareMember>, ShareRole>? OnPeopleInvited { get; set; }

    /// <summary>Raised after a collaborator's role is updated.</summary>
    public Action<ShareMember, ShareRole>? OnRoleChange { get; set; }

    /// <summary>Raised after a collaborator's access is removed.</summary>
    public Action<ShareMember>? OnRemoveMember { get; set; }

    /// <summary>Raised after a removed collaborator is restored via the inline Undo bar.</summary>
    public Action<ShareMember, int>? OnUndoRemove { get; set; }

    /// <summary>Raised after general access link scope or link role changes.</summary>
    public Action<ShareLinkScope, ShareRole>? OnScopeChange { get; set; }

    /// <summary>Raised after the share link is copied.</summary>
    public Action<string>? OnCopyLink { get; set; }

    /// <summary>Raised when the Done button is clicked.</summary>
    public Action? OnDone { get; set; }

    /// <summary>Optional callback invoked once mounted with this component instance.</summary>
    public Action<ShareAccess>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root panel.</summary>
    public string? Class { get; set; }

    /// <summary>Additional unmatched attributes forwarded to the root panel.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ────────────────────────── Runtime Inspection & Programmatic API ──────────────────────────

    /// <summary>True while <see cref="InviteHandler"/> is currently executing.</summary>
    public bool IsInviting => _isInviting.Peek();

    /// <summary>Current collaborators snapshot.</summary>
    public IReadOnlyList<ShareMember> Members => _initialized
        ? _members.Peek()
        : (DefaultMembers ?? Array.Empty<ShareMember>());

    /// <summary>Current queued email chips.</summary>
    public IReadOnlyList<string> Chips => _chips.Peek();

    /// <summary>Current general access link scope.</summary>
    public ShareLinkScope CurrentScope => _initialized ? _scope.Peek() : DefaultScope;

    /// <summary>Current general access link role.</summary>
    public ShareRole CurrentLinkRole => _initialized ? _linkRole.Peek() : DefaultLinkRole;

    /// <summary>Current invite role selection.</summary>
    public ShareRole CurrentInviteRole => _initialized ? _inviteRole.Peek() : DefaultInviteRole;

    /// <summary>Most recent screen-reader announcement string.</summary>
    public string LastAnnouncement => _liveAnnouncement.Peek();

    /// <summary>True when the panel has switched to the compact narrow layout (&lt; 460 px).</summary>
    public bool IsNarrow => _narrow.Peek();

    /// <summary>Total number of <c>Build()</c> passes executed by this component (used to verify zero per-frame DOM rebuilds).</summary>
    public int BuildCount => _buildCount;

    /// <summary>True only while a continuous micro-animation timer is currently active; false at rest.</summary>
    public bool HasActiveAnimationTimer => _animTimer is not null;

    /// <summary>Current horizontal refusal-shake displacement in pixels.</summary>
    public double CurrentShakeX => _anim.ShakeX;

    /// <summary>True while the Lock ↔ Users ↔ Globe scope icon morph is running.</summary>
    public bool IsScopeMorphActive => _anim.ScopeMorphActive;

    /// <summary>Current progress of the scope icon morph (0..1).</summary>
    public double CurrentScopeMorphProgress => _anim.ScopeMorphProgress;

    internal ShareAccessAnimator Animator => _anim;

    /// <summary>Programmatically invites the specified emails (or current chips/draft when null).</summary>
    public Task<IReadOnlyList<ShareMember>> InviteAsync(IEnumerable<string>? emails = null, ShareRole? role = null)
        => InviteCoreAsync(emails, role);

    /// <summary>Programmatically changes a member's role (owners remain immutable).</summary>
    public void ChangeRole(ShareMember member, ShareRole nextRole) => UpdateRole(member, nextRole);

    /// <summary>Programmatically removes a member's access (owners remain immutable).</summary>
    public void RemoveMember(ShareMember member) => RemoveMemberCore(member);

    /// <summary>Programmatically restores the most recently removed member at their exact original index.</summary>
    public void UndoRemove() => UndoRemoveCore();

    /// <summary>Programmatically updates the general access link scope.</summary>
    public void SetLinkScope(ShareLinkScope nextScope) => ApplyLinkScope(nextScope);

    /// <summary>Programmatically updates the general access link role.</summary>
    public void SetLinkRole(ShareRole nextRole) => ApplyLinkRole(nextRole);

    /// <summary>Programmatically copies <see cref="ShareUrl"/> and triggers the Copied state.</summary>
    public void CopyLink() => HandleCopyLink();

    // ────────────────────────── Lifecycle & Cleanup ──────────────────────────

    protected override void OnUnmount()
    {
        StopAnimationLoop();

        _copyTimer?.Dispose();
        _copyTimer = null;

        _undoTimer?.Dispose();
        _undoTimer = null;

        if (_inviteCts is not null)
        {
            try { _inviteCts.Cancel(); } catch { /* ignore */ }
            _inviteCts.Dispose();
            _inviteCts = null;
        }

        DetachOutsideClickListener();
        _rowRefs.Clear();
        _memberRoleTriggerRefs.Clear();
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private ShareAccessLabels EffectiveLabels => _labelsOverride ?? ShareAccessLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }
        _initialized = true;
        var initialMembers = DefaultMembers is { Count: > 0 }
            ? new List<ShareMember>(DefaultMembers)
            : new List<ShareMember>();
        _members.Value = initialMembers;
        _scope.Value = DefaultScope;
        _inviteRole.Value = DefaultInviteRole;
        _linkRole.Value = DefaultLinkRole == ShareRole.Admin ? ShareRole.Viewer : DefaultLinkRole;
        _anim.InitState(initialMembers.Count, DefaultScope);
    }

    // ────────────────────────── Build (Discrete Structure Only — Zero Frame Ticks) ──────────────────────────

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? ShareAccessLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var tokens = ArcThemeManager.Tokens;
        var effectiveMotion = MotionLevel ?? ArcThemeManager.MotionLevel;
        var labels = EffectiveLabels;

        UseEffect(() =>
        {
            EnsureInitialized();
            if (!_readyNotified)
            {
                _readyNotified = true;
                OnReady?.Invoke(this);
            }
            Root?.RequestAfterLayout(() =>
            {
                if (!IsMounted) return;
                SyncNarrowLayout();
                ApplyLiveStyles(tokens);
            });
            return null;
        });

        var openMenu = _openMenu.Value;
        bool suggestionsDismissed = _suggestionsDismissed.Value;

        var storedMembers = _members.Value;
        IReadOnlyList<ShareMember> members = _initialized
            ? storedMembers
            : (DefaultMembers ?? Array.Empty<ShareMember>());
        string email = _inviteEmail.Value;
        var chips = _chips.Value;
        string? valErr = _validationError.Value;
        var inviteRole = _initialized ? _inviteRole.Value : DefaultInviteRole;
        var scope = _initialized ? _scope.Value : DefaultScope;
        var linkRole = _initialized ? _linkRole.Value : (DefaultLinkRole == ShareRole.Admin ? ShareRole.Viewer : DefaultLinkRole);
        string? status = _status.Value;
        string announcement = _liveAnnouncement.Value;
        var undoState = _removedUndo.Value;
        bool isInviting = _isInviting.Value;
        bool copied = _copied.Value;
        bool isNarrow = _narrow.Value;
        string? openMemberId = _openMenuMemberId.Value;
        int menuHl = _menuHighlightIndex.Value;
        int sugHl = _suggestionHighlightIndex.Value;

        // Keep animator baseline synced before initial mount if uninitialized
        if (!_initialized)
        {
            _anim.InitState(members.Count, scope);
        }

        // Ranked directory autocomplete matches
        var suggestions = !suggestionsDismissed && !string.IsNullOrWhiteSpace(email)
            ? ShareAccessDirectoryMatcher.Match(email, Directory, members, chips, maxResults: 5)
            : null;
        bool hasSuggestions = suggestions is { Count: > 0 };

        // Subscribe outside-click dismissal ONLY while a popover or suggestions list is open
        bool anyPopoverOpen = openMenu != OpenMenuKind.None || hasSuggestions;
        UseEffect(() =>
        {
            SyncOutsideClickListener(anyPopoverOpen);
            return null;
        }, anyPopoverOpen);

        // Keep palette synced onto DrawingSurfaces when theme toggles Light <-> Dark
        UseEffect(() =>
        {
            InvalidateScopeTile();
            InvalidateCopyGlyph();
            return null;
        }, tokens);

        // Re-measure narrow layout whenever mounted or container changes
        UseEffect(() =>
        {
            Root?.RequestAfterLayout(() =>
            {
                if (IsMounted) SyncNarrowLayout();
            });
            return null;
        }, Class);

        // 1. Header
        string headingText = DocumentName is not null && string.Equals(Title, DefaultTitle, StringComparison.Ordinal)
            ? labels.Title(DocumentName)
            : Title;

        var headerChildren = new NodeList
        {
            new UIText(headingText)
            {
                Class = "text-[17px] leading-snug font-semibold tracking-tight text-foreground",
            },
        };
        if (!string.IsNullOrEmpty(Description))
        {
            headerChildren.Add(new UIText(Description) { Class = "text-xs text-secondary" });
        }
        var header = new Div { Class = "flex flex-col gap-1", Children = headerChildren };
        header.Attributes["data-slot"] = "arc-share-header";

        // 2. Multi-email chip input + invite role picker + Invite button + directory autocomplete
        Node inviteSection = BuildInviteSection(
            email,
            chips,
            valErr,
            inviteRole,
            isInviting,
            isNarrow,
            openMenu == OpenMenuKind.InviteRole,
            suggestions,
            sugHl,
            labels);

        // 3. People with access + rolling count + member rows + inline Undo bar
        Node peopleSection = BuildPeopleSection(
            members,
            openMenu == OpenMenuKind.MemberRole ? openMemberId : null,
            undoState,
            labels);

        // 4. General access (retained Lock<->Users<->Globe tile + scope selector + conditional link role)
        Node generalSection = BuildGeneralSection(
            scope,
            linkRole,
            openMenu == OpenMenuKind.Scope,
            openMenu == OpenMenuKind.LinkRole,
            labels);

        // 5. Footer (fixed-width Copy link button + Done button or auto-save status)
        Node footer = BuildFooter(copied, status, labels);

        // 6. Floating popover layer (rendered at card level so scroll containers never clip menus)
        var cardChildren = new NodeList
        {
            header,
            inviteSection,
            peopleSection,
            generalSection,
            footer,
        };

        Node? floatingPopover = BuildFloatingPopover(openMenu, openMemberId, inviteRole, scope, linkRole, members, menuHl, labels);
        if (floatingPopover is not null)
        {
            cardChildren.Add(floatingPopover);
        }

        // Visually hidden polite screen-reader live region
        var liveRegion = new Div
        {
            Style = "position:absolute;width:1px;height:1px;overflow:hidden;opacity:0;pointer-events:none;",
            Children = [new UIText(announcement)],
        };
        liveRegion.Attributes["role"] = "status";
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["data-slot"] = "arc-share-live";
        cardChildren.Add(liveRegion);

        string paddingClass = isNarrow ? "p-4" : "p-6";
        var rootNode = new Div
        {
            Ref = _rootRef,
            OnKeyDown = OnRootKeyDown,
            Children = cardChildren,
        };
        rootNode.Attributes["data-narrow"] = isNarrow ? "true" : "false";
        rootNode.Attributes["data-inviting"] = isInviting ? "true" : "false";
        rootNode.Attributes["data-motion"] = effectiveMotion.ToString().ToLowerInvariant();
        if (MotionLevel.HasValue)
        {
            rootNode.Attributes["data-arc-motion"] = effectiveMotion switch
            {
                ArcMotionLevel.Off => "off",
                ArcMotionLevel.Reduced => "reduced",
                _ => "full",
            };
        }

        return ArcProParts.Style(
            rootNode,
            "arc-share-access",
            ArcProParts.Cn(
                "relative flex w-full max-w-[520px] flex-col gap-[22px] rounded-panel border border-border bg-surface-raised shadow-floating text-foreground",
                paddingClass),
            Class,
            Rest);
    }

    // ────────────────────────── Section 2: Invite Field, Chips & Autocomplete ──────────────────────────

    private Node BuildInviteSection(
        string email,
        List<string> chips,
        string? valErr,
        ShareRole inviteRole,
        bool isInviting,
        bool isNarrow,
        bool inviteRoleMenuOpen,
        List<ShareContact>? suggestions,
        int suggestionHighlight,
        ShareAccessLabels labels)
    {
        var fieldInner = new NodeList(chips.Count + 1);
        for (int i = 0; i < chips.Count; i++)
        {
            string chipText = chips[i];
            var removeChipBtn = new UIButton
            {
                Class = "inline-flex size-4 items-center justify-center rounded-pill border-0 bg-transparent p-0 text-muted hover:bg-surface hover:text-foreground transition-colors cursor-pointer",
                OnClick = _ => RemoveChip(chipText),
                Children = [ArcProParts.Glyph(ArcIcons.X, "size-2.5 pointer-events-none")],
            };
            removeChipBtn.Attributes["type"] = "button";
            removeChipBtn.Attributes["aria-label"] = "Remove " + chipText;
            removeChipBtn.Attributes["data-slot"] = "arc-share-chip-remove";

            var chipNode = new Span
            {
                Key = "chip-" + chipText,
                Class = "inline-flex max-w-full items-center gap-1 rounded-pill border border-border bg-surface-muted px-2 py-0.5 text-xs font-medium text-foreground animate-arc-menu-item-in",
                Children =
                [
                    new UIText(chipText) { Class = "truncate" },
                    removeChipBtn,
                ],
            };
            chipNode.Attributes["data-slot"] = "arc-share-chip";
            fieldInner.Add(chipNode);
        }

        var emailInput = new UIInput
        {
            Ref = _inputRef,
            Value = email,
            Placeholder = chips.Count > 0 ? labels.InviteAnotherPlaceholder : labels.InvitePlaceholder,
            Class = "h-7 min-w-0 flex-1 bg-transparent text-sm text-foreground placeholder:text-muted outline-none overflow-hidden",
            OnInput = OnEmailInput,
            OnKeyDown = e => OnEmailKeyDown(e, suggestions),
            OnSubmit = _ => HandleInputSubmit(suggestions),
        };
        emailInput.Attributes["aria-label"] = labels.InviteField;
        emailInput.Attributes["autocomplete"] = "off";
        emailInput.Attributes["data-slot"] = "arc-share-input";
        if (suggestions is { Count: > 0 })
        {
            emailInput.Attributes["aria-expanded"] = "true";
            emailInput.Attributes["aria-autocomplete"] = "list";
        }
        fieldInner.Add(emailInput);

        var chipField = new Div
        {
            Ref = _chipFieldRef,
            Class = ArcProParts.Cn(
                "flex min-h-[36px] flex-1 min-w-0 flex-wrap items-center gap-1.5 overflow-hidden rounded-control border bg-surface px-2.5 py-1 transition-colors focus-within:border-border-strong",
                valErr is not null ? "border-danger" : "border-border"),
            OnClick = _ => _inputRef.Current?.Focus(),
            Children = fieldInner,
        };
        chipField.Attributes["data-slot"] = "arc-share-field";
        if (valErr is not null)
        {
            chipField.Attributes["data-invalid"] = "true";
        }

        // Invite role dropdown trigger
        string inviteRoleLabel = labels.Role(inviteRole);
        var inviteRoleBtn = new UIButton
        {
            Ref = _inviteRoleTriggerRef,
            Class = ArcProParts.Cn(
                "inline-flex h-9 shrink-0 items-center justify-between gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                isNarrow ? "min-w-[118px]" : "w-[124px]"),
            OnClick = _ => ToggleFloatingMenu(OpenMenuKind.InviteRole, null, _inviteRoleTriggerRef, alignLeft: false, minWidth: 184f),
            Children =
            [
                new ArcBlurSwap
                {
                    ContentKey = inviteRoleLabel,
                    Mode = ArcSwapMode.BlurSwap,
                    Content = new UIText(inviteRoleLabel) { Class = "whitespace-nowrap" },
                },
                ArcProParts.Glyph(
                    ArcIcons.ChevronDown,
                    ArcProParts.Cn("size-3.5 text-muted pointer-events-none transition-transform", inviteRoleMenuOpen ? "rotate-180" : null)),
            ],
        };
        inviteRoleBtn.Attributes["type"] = "button";
        inviteRoleBtn.Attributes["aria-label"] = labels.InviteRole;
        inviteRoleBtn.Attributes["aria-haspopup"] = "menu";
        inviteRoleBtn.Attributes["aria-expanded"] = inviteRoleMenuOpen ? "true" : "false";
        inviteRoleBtn.Attributes["data-slot"] = "arc-share-invite-role";

        bool canInvite = !isInviting && (chips.Count > 0 || ShareAccessEmail.Normalize(email) is not null);
        var inviteBtn = new ArcButton
        {
            Variant = ButtonVariant.Primary,
            Size = ControlSize.Small,
            IsLoading = isInviting,
            Disabled = !canInvite,
            Class = "h-9 px-3.5",
            OnClick = e => { _ = InviteCoreAsync(); },
            Children = [new UIText(labels.Invite)],
        };
        var inviteBtnWrap = new Span
        {
            Class = "inline-flex shrink-0",
            Children = [inviteBtn],
        };
        inviteBtnWrap.Attributes["data-slot"] = "arc-share-invite-btn";

        Node inviteControlsRow = isNarrow
            ? new Div
            {
                Class = "flex flex-col gap-2",
                Children =
                [
                    chipField,
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children = [inviteRoleBtn, inviteBtnWrap],
                    },
                ],
            }
            : new Div
            {
                Class = "flex items-start gap-2",
                Children = [chipField, inviteRoleBtn, inviteBtnWrap],
            };

        var sectionChildren = new NodeList { inviteControlsRow };

        if (!string.IsNullOrEmpty(valErr))
        {
            var errNode = new Div
            {
                Class = "flex items-center gap-1.5 text-xs text-danger animate-arc-menu-item-in",
                Children =
                [
                    ArcProParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0"),
                    new UIText(valErr),
                ],
            };
            errNode.Attributes["role"] = "alert";
            errNode.Attributes["data-slot"] = "arc-share-error";
            sectionChildren.Add(errNode);
        }

        // Ranked directory autocomplete floating popover
        if (suggestions is { Count: > 0 })
        {
            int activeIdx = Math.Clamp(suggestionHighlight, 0, suggestions.Count - 1);
            var sugNodes = new NodeList(suggestions.Count);
            for (int i = 0; i < suggestions.Count; i++)
            {
                var contact = suggestions[i];
                int idx = i;
                bool highlighted = i == activeIdx;
                var sugBtn = new UIButton
                {
                    Key = "sug-" + contact.Email,
                    Class = ArcProParts.Cn(
                        "flex w-full items-center gap-2.5 rounded-control border-0 px-2.5 py-1.5 text-left transition-colors cursor-pointer outline-none",
                        highlighted ? "bg-surface-muted text-foreground" : "bg-transparent text-foreground hover:bg-surface-muted"),
                    OnPointerEnter = _ =>
                    {
                        if (_suggestionHighlightIndex.Peek() != idx)
                        {
                            _suggestionHighlightIndex.Value = idx;
                        }
                    },
                    OnClick = _ => PickDirectorySuggestion(contact),
                    Children =
                    [
                        new Avatar { Name = contact.Name, Size = ControlSize.Small },
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col",
                            Children =
                            [
                                new UIText(contact.Name) { Class = "truncate text-xs font-medium text-foreground" },
                                new UIText(contact.Email) { Class = "truncate text-[11px] text-muted" },
                            ],
                        },
                    ],
                };
                sugBtn.Attributes["type"] = "button";
                sugBtn.Attributes["role"] = "option";
                sugBtn.Attributes["aria-selected"] = highlighted ? "true" : "false";
                sugBtn.Attributes["data-slot"] = "arc-share-suggestion";
                if (highlighted)
                {
                    sugBtn.Attributes["data-highlighted"] = "true";
                }
                sugNodes.Add(sugBtn);
            }

            var popover = new Div
            {
                Ref = _suggestionsRef,
                Class = "flex flex-col gap-0.5 rounded-panel border border-border bg-surface-raised p-1 shadow-floating animate-arc-menu-in",
                Style = "position:absolute;top:100%;left:0;right:0;z-index:35;margin-top:6px;",
                Children = sugNodes,
            };
            popover.Attributes["role"] = "listbox";
            popover.Attributes["data-slot"] = "arc-share-suggestions";
            sectionChildren.Add(popover);
        }

        var container = new Div
        {
            Class = "relative flex flex-col gap-1.5",
            Children = sectionChildren,
        };
        container.Attributes["data-slot"] = "arc-share-invite";
        return container;
    }

    // ────────────────────────── Section 3: People List, Rolling Count & Undo Bar ──────────────────────────

    private Node BuildPeopleSection(
        IReadOnlyList<ShareMember> members,
        string? openRoleMemberId,
        (ShareMember Member, int Index)? undoState,
        ShareAccessLabels labels)
    {
        // Prune stale refs only for removed members
        if (_rowRefs.Count > members.Count + 8)
        {
            PruneMemberRefs(members);
        }

        // Zero-rebuild directional rolling count odometer (2 spans updated via direct SetStyleOverride)
        string prevCountText = _anim.PreviousCount.ToString(CultureInfo.InvariantCulture);
        string currCountText = members.Count.ToString(CultureInfo.InvariantCulture);

        var prevSpan = new Span
        {
            Ref = _countPrevRef,
            Class = "pointer-events-none select-none",
            Style = "position:absolute;inset:0;display:flex;align-items:center;justify-content:center;opacity:0;",
            Children = [new UIText(prevCountText)],
        };
        prevSpan.Attributes["aria-hidden"] = "true";

        var currSpan = new Span
        {
            Ref = _countCurrRef,
            Class = "inline-flex items-center justify-center",
            Children = [new UIText(currCountText)],
        };

        var countBadge = new Span
        {
            Class = "relative inline-flex h-[18px] min-w-[20px] items-center justify-center overflow-hidden rounded-pill bg-surface-muted px-1.5 text-[11px] font-semibold tabular-nums text-foreground",
            Children = [prevSpan, currSpan],
        };
        countBadge.Attributes["data-slot"] = "arc-share-count";
        countBadge.Attributes["data-count"] = currCountText;

        var memberRows = new NodeList(members.Count);
        for (int i = 0; i < members.Count; i++)
        {
            var m = members[i];
            var rowRef = GetOrCreateRef(_rowRefs, m.Id);
            var roleTriggerRef = GetOrCreateRef(_memberRoleTriggerRefs, m.Id);

            bool isSelf = (!string.IsNullOrEmpty(SelfId) && string.Equals(m.Id, SelfId, StringComparison.Ordinal))
                || (!string.IsNullOrEmpty(CurrentUserEmail) && string.Equals(m.Email, CurrentUserEmail, StringComparison.OrdinalIgnoreCase));
            bool hasName = !string.IsNullOrWhiteSpace(m.Name);
            string displayName = hasName ? m.Name : m.Email;
            bool menuOpenForRow = string.Equals(openRoleMemberId, m.Id, StringComparison.Ordinal);

            var nameLineChildren = new NodeList
            {
                new UIText(displayName) { Class = "truncate text-sm font-medium text-foreground" },
            };
            if (isSelf)
            {
                var youSpan = new Span(labels.You) { Class = "shrink-0 text-xs text-muted" };
                youSpan.Attributes["data-slot"] = "arc-share-you";
                nameLineChildren.Add(youSpan);
            }
            if (m.Pending)
            {
                var pendingPill = new Span(labels.Pending)
                {
                    Class = "shrink-0 rounded-pill border border-border-subtle bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-secondary",
                };
                pendingPill.Attributes["data-slot"] = "arc-share-pending";
                nameLineChildren.Add(pendingPill);
            }

            string detailText = hasName ? m.Email : (m.Pending ? labels.Pending : string.Empty);
            var identityChildren = new NodeList
            {
                new Div { Class = "flex items-center gap-1.5 min-w-0", Children = nameLineChildren },
            };
            if (!string.IsNullOrEmpty(detailText))
            {
                identityChildren.Add(new UIText(detailText) { Class = "truncate text-xs text-secondary" });
            }

            Node rightControl;
            if (m.IsOwner)
            {
                var ownerLabel = new Span(labels.Owner)
                {
                    Class = "px-2.5 text-xs font-medium text-muted select-none",
                };
                ownerLabel.Attributes["data-slot"] = "arc-share-owner";
                rightControl = ownerLabel;
            }
            else
            {
                string roleText = labels.Role(m.Role);
                var capturedMember = m;
                var roleBtn = new UIButton
                {
                    Ref = roleTriggerRef,
                    Class = ArcProParts.Cn(
                        "inline-flex h-8 shrink-0 items-center justify-between gap-1.5 rounded-control border border-transparent px-2.5 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        menuOpenForRow ? "bg-surface-muted border-border" : "bg-transparent"),
                    OnClick = _ => ToggleFloatingMenu(OpenMenuKind.MemberRole, capturedMember.Id, roleTriggerRef, alignLeft: false, minWidth: 196f),
                    Children =
                    [
                        new ArcBlurSwap
                        {
                            ContentKey = roleText,
                            Mode = ArcSwapMode.BlurSwap,
                            Content = new UIText(roleText) { Class = "whitespace-nowrap" },
                        },
                        ArcProParts.Glyph(
                            ArcIcons.ChevronDown,
                            ArcProParts.Cn("size-3.5 text-secondary pointer-events-none transition-transform", menuOpenForRow ? "rotate-180" : null)),
                    ],
                };
                roleBtn.Attributes["type"] = "button";
                roleBtn.Attributes["aria-label"] = labels.RoleButton(displayName, roleText);
                roleBtn.Attributes["aria-haspopup"] = "menu";
                roleBtn.Attributes["aria-expanded"] = menuOpenForRow ? "true" : "false";
                roleBtn.Attributes["data-slot"] = "arc-share-role";
                roleBtn.Attributes["data-role"] = m.Role.ToString().ToLowerInvariant();
                rightControl = roleBtn;
            }

            var row = new Div
            {
                Key = m.Id,
                Ref = rowRef,
                Class = "flex min-h-[52px] items-center justify-between gap-3 rounded-control px-2 -mx-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 items-center gap-3",
                        Children =
                        [
                            new Avatar { Name = displayName, Size = ControlSize.Small },
                            new Div
                            {
                                Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                                Children = identityChildren,
                            },
                        ],
                    },
                    new Div { Class = "flex shrink-0 items-center", Children = [rightControl] },
                ],
            };
            row.Attributes["data-slot"] = "arc-share-member";
            row.Attributes["data-member-id"] = m.Id;
            if (m.IsOwner) row.Attributes["data-owner"] = "true";
            if (m.Pending) row.Attributes["data-pending"] = "true";
            memberRows.Add(row);
        }

        var peopleChildren = new NodeList
        {
            new Div
            {
                Class = "flex items-center gap-2 text-xs font-medium text-secondary",
                Children =
                [
                    new UIText(labels.People),
                    countBadge,
                ],
            },
            new Div
            {
                Class = "flex max-h-[260px] flex-col overflow-y-auto divide-y divide-border-subtle px-2 -mx-2",
                Children = memberRows,
            },
        };

        // Inline Remove-with-Undo banner
        if (undoState.HasValue)
        {
            var removed = undoState.Value.Member;
            string removedName = string.IsNullOrWhiteSpace(removed.Name) ? removed.Email : removed.Name;

            var undoBtn = new UIButton
            {
                Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-border bg-surface px-2.5 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => UndoRemoveCore(),
                Children =
                [
                    ArcProParts.Glyph(ArcIcons.RotateCcw, "size-3 pointer-events-none text-secondary"),
                    new UIText(labels.Undo),
                ],
            };
            undoBtn.Attributes["type"] = "button";
            undoBtn.Attributes["data-slot"] = "arc-share-undo";

            var dismissBtn = new UIButton
            {
                Class = "inline-flex size-5 items-center justify-center rounded-pill border-0 bg-transparent p-0 text-muted hover:text-foreground cursor-pointer",
                OnClick = _ => DismissUndo(),
                Children = [ArcProParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            dismissBtn.Attributes["type"] = "button";
            dismissBtn.Attributes["aria-label"] = "Dismiss";

            var undoBanner = new Div
            {
                Class = "mt-1 flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/80 px-3 py-1.5 text-xs text-secondary animate-arc-menu-item-in",
                Children =
                [
                    new UIText(labels.RemovedBanner(removedName)) { Class = "truncate text-foreground" },
                    new Div { Class = "flex shrink-0 items-center gap-1.5", Children = [undoBtn, dismissBtn] },
                ],
            };
            undoBanner.Attributes["data-slot"] = "arc-share-undo-banner";
            undoBanner.Attributes["role"] = "status";
            peopleChildren.Add(undoBanner);
        }

        var peopleSection = new Div { Class = "flex flex-col gap-2", Children = peopleChildren };
        peopleSection.Attributes["data-slot"] = "arc-share-people";
        return peopleSection;
    }

    // ────────────────────────── Section 4: General Access (Lock <-> Users <-> Globe) ──────────────────────────

    private Node BuildGeneralSection(
        ShareLinkScope scope,
        ShareRole linkRole,
        bool scopeMenuOpen,
        bool linkRoleMenuOpen,
        ShareAccessLabels labels)
    {
        string scopeTitle = labels.Scope(scope, OrganizationName);
        string scopeDescription = labels.ScopeDescription(scope, OrganizationName);

        // Retained 36x36 DrawingSurface for Lock <-> Users <-> Globe morph & tile color transition (zero DOM rebuilds)
        var scopeTileSurface = new DrawingSurface(PaintScopeTile)
        {
            Ref = _scopeTileSurfaceRef,
            Width = (float)ShareAccessTokens.ScopeTileSize,
            Height = (float)ShareAccessTokens.ScopeTileSize,
            Class = "shrink-0 pointer-events-none",
        };
        scopeTileSurface.Attributes["aria-hidden"] = "true";

        var scopeTileWrap = new Div
        {
            Class = "flex size-9 shrink-0 items-center justify-center",
            Children = [scopeTileSurface],
        };
        scopeTileWrap.Attributes["data-slot"] = "arc-share-scope-tile";
        scopeTileWrap.Attributes["data-scope"] = ScopeKey(scope);

        var scopeTrigger = new UIButton
        {
            Ref = _scopeTriggerRef,
            Class = ArcProParts.Cn(
                "inline-flex h-8 max-w-full items-center gap-1.5 rounded-control border border-transparent px-2 -ml-2 text-sm font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                scopeMenuOpen ? "bg-surface-muted border-border" : "bg-transparent"),
            OnClick = _ => ToggleFloatingMenu(OpenMenuKind.Scope, null, _scopeTriggerRef, alignLeft: true, minWidth: 268f),
            Children =
            [
                new ArcBlurSwap
                {
                    ContentKey = scopeTitle,
                    Mode = ArcSwapMode.BlurSwap,
                    Class = "justify-start",
                    Content = new UIText(scopeTitle) { Class = "truncate whitespace-nowrap" },
                },
                ArcProParts.Glyph(
                    ArcIcons.ChevronDown,
                    ArcProParts.Cn("size-3.5 shrink-0 text-secondary pointer-events-none transition-transform", scopeMenuOpen ? "rotate-180" : null)),
            ],
        };
        scopeTrigger.Attributes["type"] = "button";
        scopeTrigger.Attributes["aria-label"] = labels.ScopePicker;
        scopeTrigger.Attributes["aria-haspopup"] = "listbox";
        scopeTrigger.Attributes["aria-expanded"] = scopeMenuOpen ? "true" : "false";
        scopeTrigger.Attributes["data-slot"] = "arc-share-scope";
        scopeTrigger.Attributes["data-scope"] = ScopeKey(scope);

        var scopeDescWrap = new Div
        {
            Key = "scope-desc-" + ScopeKey(scope) + "-" + OrganizationName,
            Class = ArcProParts.Cn(
                "min-w-0 max-w-full overflow-hidden text-xs leading-snug text-secondary whitespace-normal",
                _scopeChangedOnce ? "animate-arc-menu-item-in" : null),
            Children = [new UIText(scopeDescription) { Class = "whitespace-normal" }],
        };
        scopeDescWrap.Attributes["data-slot"] = "arc-share-scope-description";

        var generalRowChildren = new NodeList
        {
            scopeTileWrap,
            new Div
            {
                Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                Children =
                [
                    new Div { Class = "flex items-center", Children = [scopeTrigger] },
                    scopeDescWrap,
                ],
            },
        };

        // Conditional link-role dropdown (present when scope != Restricted)
        if (scope != ShareLinkScope.Restricted)
        {
            string linkRoleLabel = labels.Role(linkRole);
            var linkRoleBtn = new UIButton
            {
                Ref = _linkRoleTriggerRef,
                Class = ArcProParts.Cn(
                    "inline-flex h-8 min-w-[108px] shrink-0 items-center justify-between gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring animate-arc-menu-item-in",
                    linkRoleMenuOpen ? "bg-surface-muted border-border-strong" : null),
                OnClick = _ => ToggleFloatingMenu(OpenMenuKind.LinkRole, null, _linkRoleTriggerRef, alignLeft: false, minWidth: 184f),
                Children =
                [
                    new ArcBlurSwap
                    {
                        ContentKey = linkRoleLabel,
                        Mode = ArcSwapMode.BlurSwap,
                        Content = new UIText(linkRoleLabel) { Class = "whitespace-nowrap" },
                    },
                    ArcProParts.Glyph(
                        ArcIcons.ChevronDown,
                        ArcProParts.Cn("size-3.5 text-secondary pointer-events-none transition-transform", linkRoleMenuOpen ? "rotate-180" : null)),
                ],
            };
            linkRoleBtn.Attributes["type"] = "button";
            linkRoleBtn.Attributes["aria-label"] = labels.LinkRolePicker;
            linkRoleBtn.Attributes["aria-haspopup"] = "menu";
            linkRoleBtn.Attributes["aria-expanded"] = linkRoleMenuOpen ? "true" : "false";
            linkRoleBtn.Attributes["data-slot"] = "arc-share-link-role";
            linkRoleBtn.Attributes["data-role"] = linkRole.ToString().ToLowerInvariant();

            generalRowChildren.Add(linkRoleBtn);
        }

        var generalSection = new Div
        {
            Class = "flex flex-col gap-2 border-t border-border-subtle pt-4",
            Children =
            [
                new UIText(labels.General) { Class = "text-xs font-medium text-secondary" },
                new Div { Class = "flex items-start gap-3", Children = generalRowChildren },
            ],
        };
        generalSection.Attributes["data-slot"] = "arc-share-general";
        return generalSection;
    }

    // ────────────────────────── Section 5: Footer & Fixed-Width Copy Link ──────────────────────────

    private Node BuildFooter(bool copied, string? status, ShareAccessLabels labels)
    {
        bool copyDisabled = string.IsNullOrWhiteSpace(ShareUrl);
        string idleLabel = labels.CopyLink;
        string copiedLabel = labels.Copied;
        string activeLabel = copied ? copiedLabel : idleLabel;

        // Retained 15x15 DrawingSurface for Copy <-> stroke-drawn Check morph (zero DOM rebuilds)
        var copyGlyphSurface = new DrawingSurface(PaintCopyGlyph)
        {
            Ref = _copyGlyphSurfaceRef,
            Width = 15f,
            Height = 15f,
            Class = "shrink-0 pointer-events-none",
        };
        copyGlyphSurface.Attributes["aria-hidden"] = "true";

        // Stacked invisible grid sizers reserve exact max width so Copy link <-> Link copied NEVER shifts layout
        var idleSizer = new Span(idleLabel)
        {
            Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
        };
        idleSizer.Attributes["aria-hidden"] = "true";

        var copiedSizer = new Span(copiedLabel)
        {
            Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
        };
        copiedSizer.Attributes["aria-hidden"] = "true";

        var liveLabel = new Span
        {
            Class = "col-start-1 row-start-1 inline-flex items-center justify-start whitespace-nowrap",
            Children =
            [
                new ArcBlurSwap
                {
                    ContentKey = activeLabel,
                    Mode = ArcSwapMode.BlurSwap,
                    Class = "justify-start",
                    Content = new UIText(activeLabel)
                    {
                        Class = copied ? "text-success font-medium whitespace-nowrap" : "whitespace-nowrap",
                    },
                },
            ],
        };

        var copyBtn = new UIButton
        {
            Disabled = copyDisabled,
            Class = ArcProParts.Cn(
                "arc-btn inline-flex h-8 shrink-0 items-center justify-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                copyDisabled
                    ? "bg-surface-muted text-muted cursor-not-allowed opacity-60"
                    : "hover:bg-surface-muted hover:border-border-strong cursor-pointer"),
            OnClick = _ => HandleCopyLink(),
            Children =
            [
                copyGlyphSurface,
                new Span
                {
                    Class = "inline-grid items-center text-left",
                    Children = [idleSizer, copiedSizer, liveLabel],
                },
            ],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-share-copy";
        copyBtn.Attributes["data-copied"] = copied ? "true" : "false";
        copyBtn.Attributes["aria-label"] = activeLabel;

        var footerRight = new NodeList();
        if (OnDone is not null)
        {
            var doneBtn = new ArcButton
            {
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => OnDone.Invoke(),
                Children = [new UIText(labels.Done)],
            };
            var doneWrap = new Span
            {
                Class = "inline-flex shrink-0",
                Children = [doneBtn],
            };
            doneWrap.Attributes["data-slot"] = "arc-share-done";
            footerRight.Add(doneWrap);
        }
        else
        {
            var statusNode = new UIText(status ?? labels.ChangesSaved)
            {
                Class = "truncate text-xs text-muted",
            };
            statusNode.Attributes["data-slot"] = "arc-share-status";
            footerRight.Add(statusNode);
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-3 border-t border-border-subtle pt-4",
            Children =
            [
                copyBtn,
                new Div { Class = "flex min-w-0 items-center gap-2", Children = footerRight },
            ],
        };
        footer.Attributes["data-slot"] = "arc-share-footer";
        return footer;
    }

    // ────────────────────────── Section 6: Floating Popover Layer (Role & Scope Menus) ──────────────────────────

    private Node? BuildFloatingPopover(
        OpenMenuKind kind,
        string? openMemberId,
        ShareRole inviteRole,
        ShareLinkScope currentScope,
        ShareRole linkRole,
        IReadOnlyList<ShareMember> members,
        int highlightIndex,
        ShareAccessLabels labels)
    {
        if (kind == OpenMenuKind.None)
        {
            return null;
        }

        var items = new NodeList();
        string slotName;
        string roleAttr = "menu";

        if (kind == OpenMenuKind.Scope)
        {
            slotName = "arc-share-scope-menu";
            roleAttr = "listbox";
            for (int i = 0; i < s_allScopes.Length; i++)
            {
                var option = s_allScopes[i];
                bool selected = option == currentScope;
                bool highlighted = i == highlightIndex;
                var icon = option switch
                {
                    ShareLinkScope.Restricted => ArcIcons.Lock,
                    ShareLinkScope.Workspace => ArcIcons.Users,
                    _ => ArcIcons.Globe,
                };
                int idx = i;
                var btn = new UIButton
                {
                    Key = "scope-opt-" + ScopeKey(option),
                    Class = ArcProParts.Cn(
                        "flex w-full items-start gap-2.5 rounded-control border-0 px-2.5 py-2 text-left transition-colors cursor-pointer outline-none",
                        highlighted ? "bg-surface-muted" : "bg-transparent hover:bg-surface-muted"),
                    OnPointerEnter = _ => SetMenuHighlight(idx),
                    OnClick = _ =>
                    {
                        ApplyLinkScope(option);
                        CloseMenus();
                    },
                    Children =
                    [
                        ArcProParts.Glyph(icon, ArcProParts.Cn("mt-0.5 size-4 shrink-0", selected ? "text-accent" : "text-secondary")),
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                            Children =
                            [
                                new UIText(labels.Scope(option, OrganizationName)) { Class = "text-xs font-medium text-foreground" },
                                new UIText(labels.ScopeDescription(option, OrganizationName)) { Class = "text-[11px] leading-snug text-secondary" },
                            ],
                        },
                        selected
                            ? ArcProParts.Glyph(ArcIcons.Check, "mt-0.5 size-3.5 shrink-0 text-accent")
                            : new Span { Class = "size-3.5 shrink-0" },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["role"] = "option";
                btn.Attributes["aria-selected"] = selected ? "true" : "false";
                btn.Attributes["data-slot"] = "arc-share-scope-option";
                btn.Attributes["data-scope"] = ScopeKey(option);
                items.Add(btn);
            }
        }
        else if (kind == OpenMenuKind.InviteRole || kind == OpenMenuKind.LinkRole)
        {
            slotName = kind == OpenMenuKind.InviteRole ? "arc-share-invite-role-menu" : "arc-share-link-role-menu";
            var roleList = kind == OpenMenuKind.LinkRole ? s_linkRoles : s_allRoles;
            var currentRole = kind == OpenMenuKind.InviteRole ? inviteRole : linkRole;
            for (int i = 0; i < roleList.Length; i++)
            {
                var r = roleList[i];
                bool selected = r == currentRole;
                bool highlighted = i == highlightIndex;
                int idx = i;
                items.Add(BuildRoleOptionNode(
                    r,
                    selected,
                    highlighted,
                    labels,
                    () => SetMenuHighlight(idx),
                    () =>
                    {
                        if (kind == OpenMenuKind.InviteRole)
                        {
                            _initialized = true;
                            _inviteRole.Value = r;
                        }
                        else
                        {
                            ApplyLinkRole(r);
                        }
                        CloseMenus();
                    }));
            }
        }
        else
        {
            // MemberRole popover (Viewer, Commenter, Editor, Admin + separator + destructive Remove access)
            ShareMember? target = null;
            for (int i = 0; i < members.Count; i++)
            {
                if (string.Equals(members[i].Id, openMemberId, StringComparison.Ordinal))
                {
                    target = members[i];
                    break;
                }
            }
            if (target is null || target.IsOwner)
            {
                return null;
            }

            slotName = "arc-share-role-menu";
            for (int i = 0; i < s_allRoles.Length; i++)
            {
                var r = s_allRoles[i];
                bool selected = r == target.Role;
                bool highlighted = i == highlightIndex;
                int idx = i;
                var captured = target;
                items.Add(BuildRoleOptionNode(
                    r,
                    selected,
                    highlighted,
                    labels,
                    () => SetMenuHighlight(idx),
                    () =>
                    {
                        UpdateRole(captured, r);
                        CloseMenus();
                    }));
            }

            items.Add(new Div { Class = "my-1 h-px w-full bg-border-subtle" });

            int removeIdx = s_allRoles.Length;
            bool removeHighlighted = highlightIndex == removeIdx;
            var removeTarget = target;
            var removeItem = new UIButton
            {
                Key = "role-opt-remove",
                Class = ArcProParts.Cn(
                    "flex w-full items-center gap-2 rounded-control border-0 px-2.5 py-1.5 text-left text-xs font-medium text-danger transition-colors cursor-pointer outline-none",
                    removeHighlighted ? "bg-danger-subtle" : "bg-transparent hover:bg-danger-subtle"),
                OnPointerEnter = _ => SetMenuHighlight(removeIdx),
                OnClick = _ =>
                {
                    CloseMenus();
                    RemoveMemberCore(removeTarget);
                },
                Children =
                [
                    ArcProParts.Glyph(ArcIcons.Trash2, "size-3.5 shrink-0 pointer-events-none"),
                    new UIText(labels.Remove),
                ],
            };
            removeItem.Attributes["type"] = "button";
            removeItem.Attributes["role"] = "menuitem";
            removeItem.Attributes["data-slot"] = "arc-share-remove";
            items.Add(removeItem);
        }

        string posStyle = _menuPlacement.AlignLeft
            ? FormattableString.Invariant($"position:absolute;top:{_menuPlacement.Top:0.##}px;left:{_menuPlacement.Left:0.##}px;min-width:{_menuPlacement.MinWidth:0.##}px;z-index:45;")
            : FormattableString.Invariant($"position:absolute;top:{_menuPlacement.Top:0.##}px;right:{_menuPlacement.Right:0.##}px;min-width:{_menuPlacement.MinWidth:0.##}px;z-index:45;");

        var menu = new Div
        {
            Ref = _activeMenuRef,
            Class = "flex flex-col gap-0.5 rounded-panel border border-border bg-surface-raised p-1 shadow-floating animate-arc-menu-in",
            Style = posStyle,
            Children = items,
        };
        menu.Attributes["role"] = roleAttr;
        menu.Attributes["data-slot"] = slotName;
        return menu;
    }

    private static Node BuildRoleOptionNode(
        ShareRole role,
        bool selected,
        bool highlighted,
        ShareAccessLabels labels,
        Action onHover,
        Action onSelect)
    {
        var btn = new UIButton
        {
            Key = "role-opt-" + role,
            Class = ArcProParts.Cn(
                "flex w-full items-center justify-between gap-2 rounded-control border-0 px-2.5 py-1.5 text-left transition-colors cursor-pointer outline-none",
                highlighted ? "bg-surface-muted" : "bg-transparent hover:bg-surface-muted"),
            OnPointerEnter = _ => onHover(),
            OnClick = _ => onSelect(),
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new UIText(labels.Role(role)) { Class = "text-xs font-medium text-foreground" },
                        new UIText(labels.RoleDescription(role)) { Class = "text-[11px] text-muted" },
                    ],
                },
                selected
                    ? ArcProParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent")
                    : new Span { Class = "size-3.5 shrink-0" },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "menuitemradio";
        btn.Attributes["aria-checked"] = selected ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-share-role-option";
        btn.Attributes["data-role"] = role.ToString().ToLowerInvariant();
        return btn;
    }

    // ────────────────────────── Input, Chip Validation & Keyboard Handling ──────────────────────────

    private void OnEmailInput(InputEvent e)
    {
        string next = e.Value ?? string.Empty;
        _suggestionsDismissed.Value = false;
        _suggestionHighlightIndex.Value = 0;

        // Multi-email paste or comma/semicolon delimiter commit
        if (next.IndexOfAny([',', ';', '\n', '\r']) >= 0)
        {
            string[] tokens = next.Split([',', ';', '\n', '\r'], StringSplitOptions.None);
            string trailing = tokens[^1];
            string? firstError = null;
            for (int i = 0; i < tokens.Length - 1; i++)
            {
                string part = tokens[i].Trim();
                if (part.Length == 0) continue;
                string? err = TryCommitChipCore(part, triggerShake: false);
                firstError ??= err;
            }
            _inviteEmail.Value = trailing.TrimStart();
            if (firstError is not null)
            {
                SetValidationError(firstError, shake: true);
            }
            else if (tokens.Length > 1)
            {
                _validationError.Value = null;
            }
            return;
        }

        _inviteEmail.Value = next;
        if (_validationError.Peek() is not null)
        {
            _validationError.Value = null;
        }
    }

    private void OnEmailKeyDown(KeyEvent e, List<ShareContact>? suggestions)
    {
        bool hasSug = suggestions is { Count: > 0 };
        string key = e.Key;

        if (key == "ArrowDown" && hasSug)
        {
            e.PreventDefault();
            int cur = _suggestionHighlightIndex.Peek();
            _suggestionHighlightIndex.Value = (cur + 1) % suggestions!.Count;
            return;
        }

        if (key == "ArrowUp" && hasSug)
        {
            e.PreventDefault();
            int cur = _suggestionHighlightIndex.Peek();
            _suggestionHighlightIndex.Value = cur <= 0 ? suggestions!.Count - 1 : cur - 1;
            return;
        }

        if (key == "Escape")
        {
            if (hasSug)
            {
                e.PreventDefault();
                _suggestionsDismissed.Value = true;
                return;
            }
            if (_openMenu.Peek() != OpenMenuKind.None)
            {
                e.PreventDefault();
                CloseMenus();
            }
            return;
        }

        if (key == "Backspace" && string.IsNullOrEmpty(_inviteEmail.Peek()))
        {
            var chips = _chips.Peek();
            if (chips.Count > 0)
            {
                e.PreventDefault();
                var next = new List<string>(chips.Count - 1);
                for (int i = 0; i < chips.Count - 1; i++) next.Add(chips[i]);
                _chips.Value = next;
                _validationError.Value = null;
            }
            return;
        }

        if (key == "Enter")
        {
            e.PreventDefault();
            // Ctrl/Cmd+Enter always sends invites
            if (e.HasPrimaryModifier)
            {
                _ = InviteCoreAsync();
                return;
            }

            if (hasSug)
            {
                int idx = Math.Clamp(_suggestionHighlightIndex.Peek(), 0, suggestions!.Count - 1);
                PickDirectorySuggestion(suggestions[idx]);
                return;
            }

            string draft = _inviteEmail.Peek().Trim();
            if (draft.Length == 0)
            {
                if (_chips.Peek().Count > 0)
                {
                    _ = InviteCoreAsync();
                }
                return;
            }

            TryCommitChip(draft);
            return;
        }

        if (key == "Tab")
        {
            if (hasSug)
            {
                e.PreventDefault();
                int idx = Math.Clamp(_suggestionHighlightIndex.Peek(), 0, suggestions!.Count - 1);
                PickDirectorySuggestion(suggestions[idx]);
                return;
            }
            string draft = _inviteEmail.Peek().Trim();
            if (draft.Length > 0)
            {
                e.PreventDefault();
                TryCommitChip(draft);
            }
            return;
        }

        if (key == "," || key == ";")
        {
            string draft = _inviteEmail.Peek().Trim();
            if (draft.Length > 0)
            {
                e.PreventDefault();
                TryCommitChip(draft);
            }
            return;
        }

        if (key == " " || e.PhysicalKey == PhysicalKey.Space)
        {
            string draft = _inviteEmail.Peek().Trim();
            if (draft.Length == 0) return;

            // Commit on Space if it already contains '@' or if appending space yields no directory matches
            bool commitOnSpace = draft.Contains('@', StringComparison.Ordinal);
            if (!commitOnSpace)
            {
                var nextMatches = ShareAccessDirectoryMatcher.Match(draft + " ", Directory, Members, _chips.Peek(), maxResults: 1);
                commitOnSpace = nextMatches.Count == 0;
            }
            if (commitOnSpace)
            {
                e.PreventDefault();
                TryCommitChip(draft);
            }
        }
    }

    private void HandleInputSubmit(List<ShareContact>? suggestions)
    {
        if (suggestions is { Count: > 0 })
        {
            int idx = Math.Clamp(_suggestionHighlightIndex.Peek(), 0, suggestions.Count - 1);
            PickDirectorySuggestion(suggestions[idx]);
            return;
        }
        string draft = _inviteEmail.Peek().Trim();
        if (draft.Length == 0 && _chips.Peek().Count > 0)
        {
            _ = InviteCoreAsync();
        }
        else if (draft.Length > 0)
        {
            TryCommitChip(draft);
        }
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        var openKind = _openMenu.Peek();
        if (openKind == OpenMenuKind.None)
        {
            return;
        }

        if (e.Key == "Escape")
        {
            e.PreventDefault();
            CloseMenus();
            return;
        }

        int count = openKind switch
        {
            OpenMenuKind.Scope => s_allScopes.Length,
            OpenMenuKind.LinkRole => s_linkRoles.Length,
            OpenMenuKind.InviteRole => s_allRoles.Length,
            OpenMenuKind.MemberRole => s_allRoles.Length + 1, // + Remove access
            _ => 0,
        };
        if (count <= 0) return;

        if (e.Key == "ArrowDown")
        {
            e.PreventDefault();
            int cur = _menuHighlightIndex.Peek();
            _menuHighlightIndex.Value = (cur + 1) % count;
        }
        else if (e.Key == "ArrowUp")
        {
            e.PreventDefault();
            int cur = _menuHighlightIndex.Peek();
            _menuHighlightIndex.Value = cur <= 0 ? count - 1 : cur - 1;
        }
        else if (e.Key == "Enter" || e.Key == " ")
        {
            int idx = _menuHighlightIndex.Peek();
            if (idx < 0 || idx >= count) return;
            e.PreventDefault();
            ActivateMenuOption(openKind, idx);
        }
    }

    private void ActivateMenuOption(OpenMenuKind kind, int index)
    {
        switch (kind)
        {
            case OpenMenuKind.Scope:
                ApplyLinkScope(s_allScopes[index]);
                CloseMenus();
                break;
            case OpenMenuKind.LinkRole:
                ApplyLinkRole(s_linkRoles[index]);
                CloseMenus();
                break;
            case OpenMenuKind.InviteRole:
                _initialized = true;
                _inviteRole.Value = s_allRoles[index];
                CloseMenus();
                break;
            case OpenMenuKind.MemberRole:
            {
                string? id = _openMenuMemberId.Peek();
                ShareMember? target = FindMemberById(id);
                CloseMenus();
                if (target is null || target.IsOwner) return;
                if (index == s_allRoles.Length)
                {
                    RemoveMemberCore(target);
                }
                else
                {
                    UpdateRole(target, s_allRoles[index]);
                }
                break;
            }
        }
    }

    private void PickDirectorySuggestion(ShareContact contact)
    {
        TryCommitChip(contact.Email);
        _suggestionsDismissed.Value = false;
        _suggestionHighlightIndex.Value = 0;
        _inputRef.Current?.Focus();
    }

    private bool TryCommitChip(string raw)
    {
        string? error = TryCommitChipCore(raw, triggerShake: true);
        if (error is not null)
        {
            return false;
        }
        _inviteEmail.Value = "";
        _validationError.Value = null;
        return true;
    }

    private string? TryCommitChipCore(string raw, bool triggerShake)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var labels = EffectiveLabels;
        string? normalized = ShareAccessEmail.Normalize(trimmed);
        if (normalized is null)
        {
            string msg = labels.NotAnEmail(trimmed);
            if (triggerShake) SetValidationError(msg, shake: true);
            return msg;
        }

        if (HasMemberWithEmail(normalized))
        {
            string msg = labels.AlreadyShared(normalized);
            _inviteEmail.Value = "";
            if (triggerShake) SetValidationError(msg, shake: true);
            return msg;
        }

        var existingChips = _chips.Peek();
        for (int i = 0; i < existingChips.Count; i++)
        {
            if (string.Equals(existingChips[i], normalized, StringComparison.OrdinalIgnoreCase))
            {
                string msg = labels.DuplicateChip(normalized);
                _inviteEmail.Value = "";
                if (triggerShake) SetValidationError(msg, shake: true);
                return msg;
            }
        }

        var next = new List<string>(existingChips.Count + 1);
        next.AddRange(existingChips);
        next.Add(normalized);
        _chips.Value = next;
        return null;
    }

    private void RemoveChip(string chip)
    {
        var current = _chips.Peek();
        var next = new List<string>(current.Count);
        for (int i = 0; i < current.Count; i++)
        {
            if (!string.Equals(current[i], chip, StringComparison.OrdinalIgnoreCase))
            {
                next.Add(current[i]);
            }
        }
        _chips.Value = next;
        _validationError.Value = null;
    }

    private void SetValidationError(string message, bool shake)
    {
        _validationError.Value = message;
        Announce(message);
        if (shake)
        {
            _anim.TriggerShake(EffectiveMotionLevel);
            EnsureAnimationLoop();
        }
    }

    // ────────────────────────── Invite, Role, Removal, Undo & Link Mutations ──────────────────────────

    private async Task<IReadOnlyList<ShareMember>> InviteCoreAsync(
        IEnumerable<string>? explicitEmails = null,
        ShareRole? explicitRole = null)
    {
        if (_isInviting.Peek())
        {
            return Array.Empty<ShareMember>();
        }

        EnsureInitialized();
        var labels = EffectiveLabels;
        var chosenRole = explicitRole ?? _inviteRole.Peek();

        var candidates = new List<string>();
        if (explicitEmails is not null)
        {
            foreach (var item in explicitEmails)
            {
                if (!string.IsNullOrWhiteSpace(item)) candidates.Add(item);
            }
        }
        else
        {
            candidates.AddRange(_chips.Peek());
            string draft = _inviteEmail.Peek().Trim();
            if (draft.Length > 0)
            {
                candidates.Add(draft);
            }
        }

        if (candidates.Count == 0)
        {
            return Array.Empty<ShareMember>();
        }

        var addresses = new List<string>(candidates.Count);
        string? refusal = null;
        for (int i = 0; i < candidates.Count; i++)
        {
            string raw = candidates[i].Trim();
            string? normalized = ShareAccessEmail.Normalize(raw);
            if (normalized is null)
            {
                refusal ??= labels.NotAnEmail(raw);
                continue;
            }
            if (HasMemberWithEmail(normalized))
            {
                refusal ??= labels.AlreadyShared(normalized);
                continue;
            }
            bool dup = false;
            for (int j = 0; j < addresses.Count; j++)
            {
                if (string.Equals(addresses[j], normalized, StringComparison.OrdinalIgnoreCase))
                {
                    dup = true;
                    break;
                }
            }
            if (!dup)
            {
                addresses.Add(normalized);
            }
        }

        if (addresses.Count == 0)
        {
            if (refusal is not null)
            {
                SetValidationError(refusal, shake: true);
            }
            return Array.Empty<ShareMember>();
        }

        if (InviteHandler is { } handler)
        {
            _inviteCts?.Cancel();
            _inviteCts?.Dispose();
            _inviteCts = new CancellationTokenSource();
            var ct = _inviteCts.Token;
            _isInviting.Value = true;
            _validationError.Value = null;

            try
            {
                await handler(addresses, chosenRole, ct);
            }
            catch (OperationCanceledException)
            {
                return Array.Empty<ShareMember>();
            }
            catch (Exception ex)
            {
                if (IsMounted)
                {
                    SetValidationError(labels.InviteFailed(ex.Message), shake: true);
                }
                return Array.Empty<ShareMember>();
            }
            finally
            {
                if (IsMounted)
                {
                    _isInviting.Value = false;
                }
            }

            if (!IsMounted)
            {
                return Array.Empty<ShareMember>();
            }
        }

        var current = _members.Peek();
        var nextList = new List<ShareMember>(current.Count + addresses.Count);
        nextList.AddRange(current);

        var added = new List<ShareMember>(addresses.Count);
        var motion = EffectiveMotionLevel;
        for (int i = 0; i < addresses.Count; i++)
        {
            string email = addresses[i];
            string name = ResolveDirectoryName(email) ?? ShareAccessEmail.FormatDisplayName(email);
            var member = new ShareMember(ArcProParts.NextId("member"), name, email, chosenRole, IsOwner: false, Pending: true);
            nextList.Add(member);
            added.Add(member);
            _anim.TriggerRowHighlight(member.Id, motion);
            OnInvite?.Invoke(member);
        }

        _anim.SetCount(nextList.Count, motion, animate: true);
        _members.Value = nextList;
        _chips.Value = new List<string>();
        _inviteEmail.Value = "";
        _validationError.Value = null;
        DismissUndo();

        string announcement = labels.InvitedAnnouncement(added.Count, labels.Role(chosenRole));
        _status.Value = added.Count == 1 ? $"Invited {added[0].Name}" : announcement;
        Announce(announcement);
        OnPeopleInvited?.Invoke(added, chosenRole);

        EnsureAnimationLoop();
        Root?.RequestAfterLayout(() =>
        {
            if (IsMounted) ApplyLiveStyles(ArcThemeManager.PeekTokens());
        });

        return added;
    }

    private void UpdateRole(ShareMember member, ShareRole nextRole)
    {
        EnsureInitialized();
        if (member.IsOwner)
        {
            return;
        }
        var src = _members.Peek();
        bool changed = false;
        var list = new List<ShareMember>(src.Count);
        for (int i = 0; i < src.Count; i++)
        {
            if (string.Equals(src[i].Id, member.Id, StringComparison.Ordinal))
            {
                if (src[i].IsOwner || src[i].Role == nextRole)
                {
                    return;
                }
                list.Add(src[i] with { Role = nextRole });
                changed = true;
            }
            else
            {
                list.Add(src[i]);
            }
        }
        if (!changed)
        {
            return;
        }

        var labels = EffectiveLabels;
        string displayName = string.IsNullOrWhiteSpace(member.Name) ? member.Email : member.Name;
        string roleText = labels.Role(nextRole);
        _members.Value = list;
        _status.Value = $"{displayName} \u00B7 {roleText}";
        Announce(labels.RoleAnnouncement(displayName, roleText));
        OnRoleChange?.Invoke(member, nextRole);
    }

    private void RemoveMemberCore(ShareMember member)
    {
        EnsureInitialized();
        if (member.IsOwner)
        {
            return;
        }

        var src = _members.Peek();
        var list = new List<ShareMember>(src.Count);
        int removedIdx = -1;
        for (int i = 0; i < src.Count; i++)
        {
            if (string.Equals(src[i].Id, member.Id, StringComparison.Ordinal))
            {
                if (src[i].IsOwner) return;
                removedIdx = i;
            }
            else
            {
                list.Add(src[i]);
            }
        }
        if (removedIdx < 0)
        {
            return;
        }

        var labels = EffectiveLabels;
        string displayName = string.IsNullOrWhiteSpace(member.Name) ? member.Email : member.Name;

        _anim.SetCount(list.Count, EffectiveMotionLevel, animate: true);
        _members.Value = list;
        _removedUndo.Value = (member, removedIdx);
        _status.Value = labels.RemovedBanner(displayName);
        Announce(labels.RemovedAnnouncement(displayName));
        OnRemoveMember?.Invoke(member);

        ScheduleUndoDismiss();
        EnsureAnimationLoop();
    }

    private void UndoRemoveCore()
    {
        var undo = _removedUndo.Peek();
        if (!undo.HasValue)
        {
            return;
        }

        _undoTimer?.Dispose();
        _undoTimer = null;

        var src = _members.Peek();
        var list = new List<ShareMember>(src.Count + 1);
        list.AddRange(src);
        int targetIndex = Math.Clamp(undo.Value.Index, 0, list.Count);
        list.Insert(targetIndex, undo.Value.Member);

        var motion = EffectiveMotionLevel;
        var labels = EffectiveLabels;
        string displayName = string.IsNullOrWhiteSpace(undo.Value.Member.Name) ? undo.Value.Member.Email : undo.Value.Member.Name;

        _anim.SetCount(list.Count, motion, animate: true);
        _anim.TriggerRowHighlight(undo.Value.Member.Id, motion);
        _members.Value = list;
        _removedUndo.Value = null;
        _status.Value = $"Restored {displayName}";
        Announce(labels.RestoredAnnouncement(displayName));
        OnUndoRemove?.Invoke(undo.Value.Member, targetIndex);

        EnsureAnimationLoop();
        Root?.RequestAfterLayout(() =>
        {
            if (IsMounted) ApplyLiveStyles(ArcThemeManager.PeekTokens());
        });
    }

    private void DismissUndo()
    {
        _undoTimer?.Dispose();
        _undoTimer = null;
        if (_removedUndo.Peek().HasValue)
        {
            _removedUndo.Value = null;
        }
    }

    private void ScheduleUndoDismiss()
    {
        _undoTimer?.Dispose();
        _undoTimer = null;
        if (UndoTimeoutMs > 0 && Root?.Clock is { } clock)
        {
            _undoTimer = clock.Schedule(TimeSpan.FromMilliseconds(UndoTimeoutMs), () =>
            {
                _undoTimer = null;
                if (IsMounted && _removedUndo.Peek().HasValue)
                {
                    _removedUndo.Value = null;
                }
            });
        }
    }

    private void ApplyLinkScope(ShareLinkScope nextScope)
    {
        EnsureInitialized();
        if (_scope.Peek() == nextScope)
        {
            return;
        }

        _scopeChangedOnce = true;
        _anim.SetScope(nextScope, EffectiveMotionLevel, animate: true);
        _scope.Value = nextScope;
        var linkRole = _linkRole.Peek();
        var labels = EffectiveLabels;
        string scopeName = labels.Scope(nextScope, OrganizationName);
        _status.Value = scopeName;
        Announce($"{labels.General}: {scopeName}");
        OnScopeChange?.Invoke(nextScope, linkRole);

        InvalidateScopeTile();
        EnsureAnimationLoop();
    }

    private void ApplyLinkRole(ShareRole nextRole)
    {
        EnsureInitialized();
        if (nextRole == ShareRole.Admin)
        {
            nextRole = ShareRole.Viewer;
        }
        if (_linkRole.Peek() == nextRole)
        {
            return;
        }

        _linkRole.Value = nextRole;
        var scope = _scope.Peek();
        var labels = EffectiveLabels;
        string roleName = labels.Role(nextRole);
        _status.Value = $"{labels.Scope(scope, OrganizationName)} \u00B7 {roleName}";
        Announce($"{labels.LinkRolePicker}: {roleName}");
        OnScopeChange?.Invoke(scope, nextRole);
    }

    private void HandleCopyLink()
    {
        if (string.IsNullOrWhiteSpace(ShareUrl))
        {
            return;
        }

        string url = ShareUrl;
        if (ClipboardCopyHandler is { } customCopy)
        {
            _ = customCopy(url);
        }
        else if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(url);
        }

        OnCopyLink?.Invoke(url);
        _copied.Value = true;
        _anim.SetCopied(true, EffectiveMotionLevel);
        Announce(EffectiveLabels.LinkCopiedAnnouncement);
        InvalidateCopyGlyph();
        EnsureAnimationLoop();

        _copyTimer?.Dispose();
        _copyTimer = null;
        if (Root?.Clock is { } clock)
        {
            _copyTimer = clock.Schedule(TimeSpan.FromMilliseconds(ShareAccessTokens.CopyResetMs), () =>
            {
                _copyTimer = null;
                if (!IsMounted) return;
                _copied.Value = false;
                _anim.SetCopied(false, EffectiveMotionLevel);
                InvalidateCopyGlyph();
                EnsureAnimationLoop();
            });
        }
    }

    // ────────────────────────── Popover Positioning & Outside-Click Dismissal ──────────────────────────

    private void ToggleFloatingMenu(
        OpenMenuKind kind,
        string? memberId,
        Ref<Element> triggerRef,
        bool alignLeft,
        float minWidth)
    {
        var curKind = _openMenu.Peek();
        var curMember = _openMenuMemberId.Peek();
        if (curKind == kind && string.Equals(curMember, memberId, StringComparison.Ordinal))
        {
            CloseMenus();
            return;
        }

        ComputeMenuPlacement(triggerRef, alignLeft, minWidth, kind);
        _openMenu.Value = kind;
        _openMenuMemberId.Value = memberId;
        _menuHighlightIndex.Value = -1;
    }

    private void ComputeMenuPlacement(Ref<Element> triggerRef, bool alignLeft, float minWidth, OpenMenuKind kind)
    {
        float top = 64f;
        float left = 16f;
        float right = 16f;

        if (_rootRef.Current is { } rootEl && triggerRef.Current is { } trigEl)
        {
            var rr = rootEl.GetBoundingClientRect();
            var tr = trigEl.GetBoundingClientRect();
            if (rr.IsFinite && tr.IsFinite && rr.Width > 0f && rr.Height > 0f)
            {
                float estHeight = kind switch
                {
                    OpenMenuKind.MemberRole => 244f,
                    OpenMenuKind.Scope => 176f,
                    OpenMenuKind.InviteRole => 196f,
                    _ => 152f,
                };
                float belowTop = (tr.Bottom - rr.Top) + 6f;
                float aboveTop = (tr.Top - rr.Top) - estHeight - 6f;
                top = (belowTop + estHeight <= rr.Height + 24f || aboveTop < 8f)
                    ? belowTop
                    : MathF.Max(8f, aboveTop);
                left = MathF.Max(8f, tr.Left - rr.Left);
                right = MathF.Max(8f, rr.Right - tr.Right);
            }
        }

        _menuPlacement = new FloatingMenuPlacement(top, right, alignLeft, left, minWidth);
    }

    private void CloseMenus()
    {
        if (_openMenu.Peek() != OpenMenuKind.None)
        {
            _openMenu.Value = OpenMenuKind.None;
            _openMenuMemberId.Value = null;
            _menuHighlightIndex.Value = -1;
        }
    }

    private void SetMenuHighlight(int idx)
    {
        if (_menuHighlightIndex.Peek() != idx)
        {
            _menuHighlightIndex.Value = idx;
        }
    }

    private void SyncOutsideClickListener(bool active)
    {
        if (!active)
        {
            DetachOutsideClickListener();
            return;
        }
        var root = Root;
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        DetachOutsideClickListener();
        _subscribedRoot = root;
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        }
    }

    private void DetachOutsideClickListener()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (e.Target is not Element target)
        {
            CloseMenus();
            if (!_suggestionsDismissed.Peek()) _suggestionsDismissed.Value = true;
            return;
        }

        // Check suggestions popover
        if (!_suggestionsDismissed.Peek() && _suggestionsRef.Current is { } sugEl)
        {
            bool insideSug = IsDescendantOrSelf(target, sugEl)
                || (_chipFieldRef.Current is { } cf && IsDescendantOrSelf(target, cf));
            if (!insideSug)
            {
                _suggestionsDismissed.Value = true;
            }
        }

        var openKind = _openMenu.Peek();
        if (openKind == OpenMenuKind.None)
        {
            return;
        }

        if (_activeMenuRef.Current is { } menuEl && IsDescendantOrSelf(target, menuEl))
        {
            return;
        }

        Element? activeTrigger = openKind switch
        {
            OpenMenuKind.InviteRole => _inviteRoleTriggerRef.Current,
            OpenMenuKind.Scope => _scopeTriggerRef.Current,
            OpenMenuKind.LinkRole => _linkRoleTriggerRef.Current,
            OpenMenuKind.MemberRole => _openMenuMemberId.Peek() is { } id && _memberRoleTriggerRefs.TryGetValue(id, out var r) ? r.Current : null,
            _ => null,
        };
        if (activeTrigger is not null && IsDescendantOrSelf(target, activeTrigger))
        {
            return;
        }

        CloseMenus();
    }

    // ────────────────────────── Zero-Rebuild Animation Loop & Direct Style Updates ──────────────────────────

    private void EnsureAnimationLoop()
    {
        if (!_anim.IsActive)
        {
            StopAnimationLoop();
            ApplyLiveStyles(ArcThemeManager.PeekTokens());
            return;
        }

        if (_animTimer is not null)
        {
            return;
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            _anim.ResetAll();
            ApplyLiveStyles(ArcThemeManager.PeekTokens());
            return;
        }

        _lastAnimClock = clock.Now;
        _animTimer = clock.Schedule(s_frameInterval, OnAnimationTick);
    }

    private void StopAnimationLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _lastAnimClock = null;
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        if (!IsMounted)
        {
            StopAnimationLoop();
            return;
        }

        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null && _lastAnimClock.HasValue)
        {
            dt = (clock.Now - _lastAnimClock.Value).TotalSeconds;
            if (dt <= 0.0) dt = 0.016;
        }
        if (clock is not null)
        {
            _lastAnimClock = clock.Now;
        }

        _clearedHighlightsScratch.Clear();
        bool stillActive = _anim.Step(dt, _clearedHighlightsScratch);

        // Clear style override for rows whose highlight just finished
        for (int i = 0; i < _clearedHighlightsScratch.Count; i++)
        {
            if (_rowRefs.TryGetValue(_clearedHighlightsScratch[i], out var rowRef))
            {
                rowRef.Current?.SetStyleOverride("background-color", null);
            }
        }

        ApplyLiveStyles(ArcThemeManager.PeekTokens());

        if (stillActive && clock is not null && IsMounted)
        {
            _animTimer = clock.Schedule(s_frameInterval, OnAnimationTick);
        }
        else
        {
            _lastAnimClock = null;
        }
    }

    private void ApplyLiveStyles(ArcDesignTokens tokens)
    {
        var palette = ShareAccessTokens.ResolvePalette(tokens);

        // 1. Stiff-spring refusal shake on chip field (zero DOM rebuilds)
        if (_chipFieldRef.Current is { } fieldEl)
        {
            if (_anim.ShakeActive && Math.Abs(_anim.ShakeX) > 0.02)
            {
                fieldEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({_anim.ShakeX:0.##}px)"));
            }
            else
            {
                fieldEl.SetStyleOverride("transform", null);
            }
        }

        // 2. Directional rolling collaborator count (zero DOM rebuilds)
        if (_countPrevRef.Current is { } prevEl && _countCurrRef.Current is { } currEl)
        {
            if (_anim.RollActive)
            {
                double p = Math.Clamp(_anim.RollProgress, 0.0, 1.0);
                double dir = _anim.RollDirection >= 0 ? 1.0 : -1.0;
                if (_anim.RollIsReducedFade)
                {
                    prevEl.SetStyleOverride("transform", null);
                    prevEl.SetStyleOverride("opacity", (1.0 - p).ToString("0.###", CultureInfo.InvariantCulture));
                    currEl.SetStyleOverride("transform", null);
                    currEl.SetStyleOverride("opacity", p.ToString("0.###", CultureInfo.InvariantCulture));
                }
                else
                {
                    double outY = -dir * p * 14.0;
                    double inY = dir * (1.0 - p) * 14.0;
                    prevEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({outY:0.##}px)"));
                    prevEl.SetStyleOverride("opacity", Math.Clamp(1.0 - p * 1.4, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
                    currEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({inY:0.##}px)"));
                    currEl.SetStyleOverride("opacity", Math.Clamp(p * 1.4, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
                }
            }
            else
            {
                prevEl.SetStyleOverride("transform", null);
                prevEl.SetStyleOverride("opacity", "0");
                currEl.SetStyleOverride("transform", null);
                currEl.SetStyleOverride("opacity", "1");
            }
        }

        // 3. Newly-invited / restored row accent highlight fade (zero DOM rebuilds)
        if (_anim.RowHighlights.Count > 0)
        {
            foreach (var kvp in _anim.RowHighlights)
            {
                if (_rowRefs.TryGetValue(kvp.Key, out var rowRef) && rowRef.Current is { } rowEl)
                {
                    float alpha = _anim.GetRowHighlightAlpha(kvp.Key);
                    if (alpha > 0.005f)
                    {
                        var color = ShareAccessTokens.WithAlpha(palette.RowHighlight, palette.RowHighlight.A * alpha);
                        rowEl.SetStyleOverride("background-color", ShareAccessTokens.ToCssRgba(color));
                    }
                    else
                    {
                        rowEl.SetStyleOverride("background-color", null);
                    }
                }
            }
        }

        // 4. Retained DrawingSurface invalidations for Lock<->Users<->Globe and Copy<->Check
        if (_anim.ScopeMorphActive)
        {
            InvalidateScopeTile();
        }
        if (_anim.CopyMorphActive)
        {
            InvalidateCopyGlyph();
        }
    }

    private void PaintScopeTile(DrawingSurfacePaintContext ctx)
    {
        var palette = ShareAccessTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        ShareAccessPainter.PaintScopeTile(ctx.DrawingContext, ctx.ContentBox, _anim, palette);
    }

    private void PaintCopyGlyph(DrawingSurfacePaintContext ctx)
    {
        var palette = ShareAccessTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        ShareAccessPainter.PaintCopyGlyph(ctx.DrawingContext, ctx.ContentBox, _anim, palette, string.IsNullOrWhiteSpace(ShareUrl));
    }

    private void InvalidateScopeTile()
    {
        if (_scopeTileSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateCopyGlyph()
    {
        if (_copyGlyphSurfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void SyncNarrowLayout()
    {
        if (_rootRef.Current is not { } rootEl)
        {
            return;
        }
        var rect = rootEl.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            return;
        }
        bool shouldBeNarrow = rect.Width < ShareAccessTokens.NarrowWidth;
        if (_narrow.Peek() != shouldBeNarrow)
        {
            _narrow.Value = shouldBeNarrow;
        }
    }

    // ────────────────────────── Helpers ──────────────────────────

    private void Announce(string message)
    {
        if (string.Equals(_liveAnnouncement.Peek(), message, StringComparison.Ordinal))
        {
            _liveAnnouncement.Value = string.Empty;
        }
        _liveAnnouncement.Value = message;
    }

    private bool HasMemberWithEmail(string normalizedEmail)
    {
        var list = Members;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private ShareMember? FindMemberById(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var list = Members;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal))
            {
                return list[i];
            }
        }
        return null;
    }

    private string? ResolveDirectoryName(string email)
    {
        if (Directory is null) return null;
        for (int i = 0; i < Directory.Count; i++)
        {
            if (string.Equals(Directory[i].Email, email, StringComparison.OrdinalIgnoreCase))
            {
                return Directory[i].Name;
            }
        }
        return null;
    }

    private static Ref<Element> GetOrCreateRef(Dictionary<string, Ref<Element>> map, string key)
    {
        if (!map.TryGetValue(key, out var r))
        {
            r = new Ref<Element>();
            map[key] = r;
        }
        return r;
    }

    private void PruneMemberRefs(IReadOnlyList<ShareMember> current)
    {
        var live = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < current.Count; i++) live.Add(current[i].Id);

        var dead = new List<string>();
        foreach (var k in _rowRefs.Keys)
        {
            if (!live.Contains(k)) dead.Add(k);
        }
        for (int i = 0; i < dead.Count; i++)
        {
            _rowRefs.Remove(dead[i]);
            _memberRoleTriggerRefs.Remove(dead[i]);
        }
    }

    private static bool IsDescendantOrSelf(Element node, Element ancestor)
    {
        for (Element? cur = node; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor)) return true;
        }
        return false;
    }

    private static string ScopeKey(ShareLinkScope scope) => scope switch
    {
        ShareLinkScope.Restricted => "restricted",
        ShareLinkScope.Workspace => "workspace",
        _ => "anyone",
    };
}
