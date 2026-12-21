using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Blocks;

/// <summary>Legacy message entry record preserved for backwards compatibility.</summary>
public sealed record SupportThreadEntry(
    string Id,
    string Author,
    string Role,
    string Timestamp,
    string Body,
    bool IsCustomer,
    bool IsInternalNote = false);

/// <summary>Support agent directory entry for <see cref="SupportConversation"/>.</summary>
public sealed record SupportAgent(string Id, string Name);

/// <summary>Support queue / team descriptor for <see cref="SupportConversation"/>.</summary>
public sealed record SupportQueueTeam(string Id, string Label, string Tone);

/// <summary>Help center article that can be linked inside replies in <see cref="SupportConversation"/>.</summary>
public sealed record SupportHelpArticle(string Id, string Title, int Minutes, string Collection);

/// <summary>Saved reply macro template supporting <c>{first}</c> placeholder substitution.</summary>
public sealed record SupportSavedReply(string Id, string Title, string Text);

/// <summary>File attachment on a support message or composer draft.</summary>
public sealed record SupportAttachment(string Name, string Size);

/// <summary>Previous resolved conversation summary displayed on a customer profile.</summary>
public sealed record SupportPastConversation(string Id, string Subject, string Date, string Summary);

/// <summary>Customer product/billing activity entry displayed in the Activity tab.</summary>
public sealed record SupportActivityItem(string Id, string Kind, string Text, string When, string Group);

/// <summary>Connected Google Calendar app summary on a customer profile.</summary>
public sealed record SupportCalendarApp(string Name, string Synced);

/// <summary>Connected Stripe customer summary on a customer profile.</summary>
public sealed record SupportStripeApp(string Id, string LastPayment);

/// <summary>Linked engineering issue displayed on a customer profile.</summary>
public sealed record SupportLinkedIssue(string Key, string Title, string State, string Owner);

/// <summary>Customer profile and account context shown in the right sidebar of <see cref="SupportConversation"/>.</summary>
public sealed record SupportCustomer(
    string Id,
    string Name,
    string Email,
    string Company,
    string Role,
    string City,
    string LocalTime,
    bool Online,
    string Phone,
    string Plan,
    string Price,
    string Seats,
    string Since,
    string Browser,
    string LastPage,
    IReadOnlyList<string> Tags,
    string Note,
    SupportCalendarApp? Calendar,
    SupportStripeApp? Stripe,
    SupportLinkedIssue? Issue,
    IReadOnlyList<SupportPastConversation> Past,
    IReadOnlyList<SupportActivityItem> Activity);

/// <summary>Item inside a support conversation timeline (<c>divider</c>, <c>event</c>, <c>message</c>, or <c>note</c>).</summary>
public sealed record SupportConversationItem(
    string Id,
    string Kind,
    string Text,
    string? Time = null,
    string? From = null,
    string? Author = null,
    string? Status = null,
    string? ImageName = null,
    string? ImageSize = null,
    string? ArticleId = null,
    IReadOnlyList<SupportAttachment>? Attachments = null);

/// <summary>Support conversation ticket displayed in the Kitewing workspace.</summary>
public sealed record SupportTicket(
    string Id,
    int Number,
    string CustomerId,
    string Subject,
    string Channel,
    string Team,
    string Status,
    string? Assignee,
    bool Priority,
    bool Unread,
    bool Mention,
    string Waiting,
    string? SnoozedUntil,
    IReadOnlyList<SupportConversationItem> Items);

/// <summary>
/// Full-page Support Conversation workspace screen (1:1 port of official <c>uiarc.dev/components/screens/support-conversation</c>):
/// <para>
/// Features the Kitewing support workspace sidebar with queue folders (<c>Your inbox</c>, <c>Mentions</c>, <c>Unassigned</c>,
/// <c>All open</c>, <c>Snoozed</c>, <c>Closed</c>), SLA-sorted <c>Waiting on you</c> list, team queues (<c>Scheduling</c>,
/// <c>Billing</c>, <c>Messaging</c>), top stepper &amp; assignee/snooze/close actions, a single retained 60fps
/// <see cref="DrawingSurface"/> rendering the full conversation thread (bubbles, vector calendar screenshot card,
/// amber internal notes with <c>@mention</c> highlights, linked help center articles, attachments, and interactive priority flag),
/// Reply vs Internal Note composer with <c>/</c> saved-reply macros &amp; article picker, right Customer Profile / Activity panel
/// with Google Calendar resync, linked issue toggle, collapsible history, and editable note, plus an accessible Undo toast.
/// </para>
/// </summary>
public sealed partial class SupportConversation : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly Stroke s_borderStroke = new(1.0f);
    private static readonly Stroke s_thinStroke = new(0.75f);
    private static readonly Stroke s_dashedThinStroke = new(0.75f, StrokeCap.Butt, StrokeJoin.Miter, 4f, [3f, 2f], 0f);
    private static readonly Stroke s_iconStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2.0f);

    private static readonly SegmentedOption[] s_composerModeOptions =
    [
        new("reply", "Reply"),
        new("note", "Note"),
    ];

    private static readonly SegmentedOption[] s_customerTabOptions =
    [
        new("profile", "Profile"),
        new("activity", "Activity"),
    ];

    private static readonly SegmentedOption[] s_activityFilterOptions =
    [
        new("all", "All"),
        new("product", "Product"),
        new("billing", "Billing"),
    ];

    private static readonly string[] s_snoozePresets =
    [
        "In 1 hour",
        "Tomorrow at 9:00",
        "Monday at 9:00",
        "Until they reply",
    ];

    private static readonly (string Keys, string Label)[] s_shortcuts =
    [
        ("J", "Next conversation"),
        ("K", "Previous conversation"),
        ("R", "Reply"),
        ("N", "Internal note"),
        ("/", "Saved replies, in a reply"),
        ("Ctrl+Enter", "Send"),
        ("Ctrl+Shift+Enter", "Send and close"),
        ("E", "Close or reopen"),
        ("S", "Snooze"),
        ("A", "Assign"),
        ("?", "Keyboard shortcuts"),
    ];

    private static readonly (int Day, int Start, int Length, char Tone)[] s_week46Events =
    [
        (0, 0, 2, 'a'), (0, 3, 1, 'b'),
        (1, 1, 2, 'c'), (1, 4, 1, 'a'),
        (2, 0, 1, 'b'), (2, 2, 2, 'a'),
        (3, 1, 1, 'a'), (3, 3, 2, 'c'),
        (4, 0, 2, 'c'), (4, 3, 1, 'b'),
    ];

    private static readonly string[] s_week46Days = ["Mon 9", "Tue 10", "Wed 11", "Thu 12", "Fri 13"];
    private static readonly string[] s_week46Hours = ["9:00", "10:00", "11:00", "12:00", "13:00"];

    private static readonly SvgDocument s_googleBrandSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"16\" height=\"16\" fill=\"currentColor\">" +
        "<path d=\"M12.48 10.92v3.28h7.84c-.24 1.84-.853 3.187-1.787 4.133-1.147 1.147-2.933 2.4-6.053 2.4-4.827 0-8.6-3.893-8.6-8.72s3.773-8.72 8.6-8.72c2.6 0 4.507 1.027 5.907 2.347l2.307-2.307C18.747 1.44 16.133 0 12.48 0 5.867 0 .307 5.387.307 12s5.56 12 12.173 12c3.573 0 6.267-1.173 8.373-3.36 2.16-2.16 2.84-5.213 2.84-7.667 0-.76-.053-1.467-.173-2.053H12.48z\"/></svg>");

    private static readonly SvgDocument s_stripeBrandSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" width=\"16\" height=\"16\" fill=\"currentColor\">" +
        "<path d=\"M13.976 9.15c-2.172-.806-3.356-1.426-3.356-2.409 0-.831.683-1.305 1.901-1.305 2.227 0 4.515.858 6.09 1.631l.89-5.494C18.252.975 15.697 0 12.165 0 9.667 0 7.589.654 6.104 1.872 4.56 3.147 3.757 4.992 3.757 7.218c0 4.039 2.467 5.76 6.476 7.219 2.585.92 3.445 1.574 3.445 2.583 0 .98-.84 1.545-2.354 1.545-1.875 0-4.965-.921-6.99-2.109l-.9 5.555C5.175 22.99 8.385 24 11.714 24c2.641 0 4.843-.624 6.328-1.813 1.664-1.305 2.525-3.236 2.525-5.732 0-4.128-2.524-5.851-6.594-7.305h.003z\"/></svg>");

    private static readonly SvgDocument s_lightboxShotSvg = BuildWeek46LightboxSvg();

    /// <summary>Default support agents matching official Arc UI.</summary>
    public static IReadOnlyList<SupportAgent> DefaultAgents { get; } = CreateDefaultAgents();

    /// <summary>Default support team queues matching official Arc UI.</summary>
    public static IReadOnlyList<SupportQueueTeam> DefaultTeams { get; } = CreateDefaultTeams();

    /// <summary>Default help center articles matching official Arc UI.</summary>
    public static IReadOnlyList<SupportHelpArticle> DefaultHelpArticles { get; } = CreateDefaultHelpArticles();

    /// <summary>Default saved replies / macros matching official Arc UI.</summary>
    public static IReadOnlyList<SupportSavedReply> DefaultSavedReplies { get; } = CreateDefaultSavedReplies();

    /// <summary>Default 8 customers matching official Arc UI.</summary>
    public static IReadOnlyList<SupportCustomer> DefaultCustomers { get; } = CreateDefaultCustomers();

    /// <summary>Default 8 conversations matching official Arc UI.</summary>
    public static IReadOnlyList<SupportTicket> DefaultConversations { get; } = CreateDefaultConversations();

    // Isolated leaf version states (NEVER read inside SupportConversation.Build() -> 0 root rebuilds!)
    private readonly State<int> _queueVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _composerVersion = new(0);
    private readonly State<int> _contextVersion = new(0);
    private readonly State<int> _overlayVersion = new(0);
    private readonly State<int> _toastVersion = new(0);

    // Live bound badge counts
    private State<string> _inboxCountText = new("4");
    private State<string> _mentionsCountText = new("2");
    private State<string> _unassignedCountText = new("1");
    private State<string> _allOpenCountText = new("6");
    private State<string> _snoozedCountText = new("1");
    private State<string> _schedulingCountText = new("3");
    private State<string> _billingCountText = new("2");
    private State<string> _messagingCountText = new("1");
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _scrollRef = new();

    // Cached delegates (zero per-frame allocations)
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<KeyEvent> _keyDownDelegate;
    private readonly Action<FocusEvent> _focusDelegate;
    private readonly Action<FocusEvent> _blurDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // Mutable workspace state
    private readonly List<SupportAgent> _agents = new();
    private readonly List<SupportTicket> _conversations = new();
    private readonly List<SupportCustomer> _customers = new();
    private readonly Dictionary<string, DraftState> _drafts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _issueLinkedByCustomer = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _expandedPastByCustomer = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> _noteSavedByCustomer = new(StringComparer.Ordinal);

    private string _workspaceId = "support";
    private string _activeNavId = "inbox";
    private string _activeConversationId = "c4821";
    private string _composerMode = "reply"; // "reply" | "note"
    private string? _openPopover; // null | "assign" | "snooze" | "saved" | "article"
    private bool _slashMode;
    private string _pickerQuery = "";
    private string _customerTab = "profile"; // "profile" | "activity"
    private string _activityFilter = "all"; // "all" | "product" | "billing"
    private bool _isLightboxOpen;
    private bool _isShortcutsOpen;
    private bool _isAgentAway;
    private bool _mobileQueueOpen;
    private bool _customerDrawerOpen;

    // Undo toast state
    private string? _toastMessage;
    private UndoSnapshot? _undoSnapshot;

    // Clock / local sequence counters
    private int _clockMinutes = 42; // 16:42
    private int _itemSeq = 1;
    private int _attachSeq = 1;

    // Surface hover, focus, hit-test & smooth entrance spring animation
    private string? _hoveredHitKey;
    private bool _surfaceFocused;
    private Rect _priorityBtnRect;
    private bool _hasPriorityBtnRect;
    private Rect _screenshotCardRect;
    private bool _hasScreenshotCardRect;
    private readonly List<ArticleCardHit> _articleCardHits = new();
    private string? _animatedItemId;
    private double _itemEnterCur = 1.0;
    private double _itemEnterVel;
    private double _priorityAnimCur = 1.0;
    private double _priorityAnimVel;
    private double _priorityAnimTarget = 1.0;

    // Animation loop & layout bookkeeping
    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private float _lastMeasuredHeight = -1f;

    // Cached text layouts, theme colors, & deterministic avatar colors
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private readonly Dictionary<string, AvatarColors> _avatarColorCache = new(StringComparer.Ordinal);
    private readonly Dictionary<int, string> _ticketNumberCache = new();
    private readonly Dictionary<int, string> _articleSubCache = new();
    private bool _avatarCacheDark;
    private bool _avatarCacheInitialized;
    private Color _cachedSky;
    private Color _cachedViolet;
    private Color _cachedTeal;
    private Color _cachedAmber;

    // Retained DisplayList cache for the embedded Week-46 vector calendar screenshot card
    private readonly record struct WeekShotCacheKey(int WidthTenths, int HeightTenths, bool IsDark);
    private readonly DrawingContext _shotCacheDc = new(0);
    private WeekShotCacheKey _weekShotKey;
    private DisplayList? _cachedWeekShot;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public SupportConversation()
    {
        _paintDelegate = PaintThread;
        _measureDelegate = MeasureThread;
        _pointerMoveDelegate = HandlePointerMove;
        _pointerLeaveDelegate = _ => HandlePointerLeave();
        _pointerDownDelegate = HandlePointerDown;
        _keyDownDelegate = HandleKeyDown;
        _focusDelegate = HandleFocus;
        _blurDelegate = HandleBlur;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public Properties (preserving backwards-compatible properties) ----

    /// <summary>Optional display ticket ID override (defaults to official <c>#4821</c>).</summary>
    public string TicketId { get; set; } = "#4821";

    /// <summary>Optional initial subject override (defaults to official conversation subject).</summary>
    public string Subject { get; set; } = "Appointments show up twice in Google Calendar";

    /// <summary>Initial selected conversation ID (defaults to <c>"c4821"</c>).</summary>
    public string DefaultConversationId { get; set; } = "c4821";

    /// <summary>Workspace name displayed in the sidebar switcher (defaults to <c>"Kitewing"</c>).</summary>
    public string Workspace { get; set; } = "Kitewing";

    /// <summary>Signed-in support agent ID (defaults to <c>"jordan"</c> — Jordan Reyes).</summary>
    public string CurrentAgentId { get; set; } = "jordan";

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked when a customer reply is sent.</summary>
    public Action<string>? OnSend { get; set; }

    /// <summary>Invoked when a conversation is closed (<c>true</c>) or reopened (<c>false</c>).</summary>
    public Action<bool>? OnResolve { get; set; }

    /// <summary>Invoked once when mounted for programmatic control or test inspection.</summary>
    public Action<SupportConversation>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the outer screen root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public Inspection Properties ----

    public string ActiveNavId => _activeNavId;
    public string ActiveConversationId => _activeConversationId;
    public SupportTicket? ActiveConversation => FindConversation(_activeConversationId);
    public SupportCustomer? ActiveCustomer
    {
        get
        {
            var conv = ActiveConversation;
            return conv is not null ? FindCustomer(conv.CustomerId) : null;
        }
    }
    public string ComposerMode => _composerMode;
    public string DraftText => GetDraft(_activeConversationId).Text;
    public string? AttachedArticleId => GetDraft(_activeConversationId).ArticleId;
    public IReadOnlyList<SupportAttachment> AttachedFiles => GetDraft(_activeConversationId).Files;
    public string? OpenPopover => _openPopover;
    public string CustomerTab => _customerTab;
    public string ActivityFilter => _activityFilter;
    public bool IsLightboxOpen => _isLightboxOpen;
    public bool IsShortcutsOpen => _isShortcutsOpen;
    public bool IsAgentAway => _isAgentAway;
    public bool HasUndoToast => !string.IsNullOrEmpty(_toastMessage);
    public string? ToastMessage => _toastMessage;
    public IReadOnlyList<SupportTicket> Conversations => _conversations;
    public IReadOnlyList<SupportCustomer> Customers => _customers;
    public IReadOnlyList<SupportTicket> VisibleConversations => GetFilteredConversations(_activeNavId);
    public IReadOnlyList<SupportTicket> WaitingQueue => GetWaitingQueueTickets();

    public bool IsActiveCustomerIssueLinked
    {
        get
        {
            var cust = ActiveCustomer;
            return cust?.Issue is not null && _issueLinkedByCustomer.GetValueOrDefault(cust.Id, true);
        }
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Interactive Commands

    /// <summary>Switches the active sidebar queue/folder and selects its first matching conversation.</summary>
    public void SelectNav(string navId)
    {
        EnsureInitialized();
        if (string.Equals(_activeNavId, navId, StringComparison.Ordinal)) return;

        _activeNavId = navId;
        _openPopover = null;
        _slashMode = false;
        _pickerQuery = "";

        var matching = GetFilteredConversations(navId);
        if (matching.Count > 0 && !MatchesNav(ActiveConversation, navId))
        {
            OpenConversationInternal(matching[0].Id, clearUnread: true, animate: false);
        }

        BumpQueue();
        BumpHeader();
        BumpComposer();
        BumpContext();
        _announcement.Value = "Showing " + GetNavTitle(navId);
    }

    /// <summary>Selects a conversation by ID without rebuilding <see cref="SupportConversation"/>.</summary>
    public void SelectConversation(string conversationId)
    {
        EnsureInitialized();
        var conv = FindConversation(conversationId);
        if (conv is null) return;

        if (!MatchesNav(conv, _activeNavId))
        {
            _activeNavId = conv.Status switch
            {
                "closed" => "closed",
                "snoozed" => "snoozed",
                _ => string.Equals(conv.Assignee, CurrentAgentId, StringComparison.Ordinal) ? "inbox"
                    : conv.Assignee is null ? "unassigned"
                    : "all",
            };
        }

        _mobileQueueOpen = false;
        OpenConversationInternal(conv.Id, clearUnread: true, animate: false);
        SyncCounts();
        BumpQueue();
        BumpHeader();
        BumpComposer();
        BumpContext();
        BumpOverlay();
        var cust = FindCustomer(conv.CustomerId);
        _announcement.Value = "Opened conversation with " + (cust?.Name ?? conv.CustomerId);
    }

    /// <summary>Steps to the next (+1) or previous (-1) conversation in the active queue.</summary>
    public void StepConversation(int delta)
    {
        EnsureInitialized();
        var list = GetFilteredConversations(_activeNavId);
        if (list.Count == 0) return;

        int curIdx = -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, _activeConversationId, StringComparison.Ordinal))
            {
                curIdx = i;
                break;
            }
        }

        int nextIdx = curIdx < 0
            ? (delta > 0 ? 0 : list.Count - 1)
            : Math.Clamp(curIdx + delta, 0, list.Count - 1);

        if (string.Equals(list[nextIdx].Id, _activeConversationId, StringComparison.Ordinal)) return;

        OpenConversationInternal(list[nextIdx].Id, clearUnread: true, animate: false);
        SyncCounts();
        BumpQueue();
        BumpHeader();
        BumpComposer();
        BumpContext();
    }

    /// <summary>Switches composer mode between <c>"reply"</c> and <c>"note"</c>.</summary>
    public void SetComposerMode(string mode)
    {
        EnsureInitialized();
        string normalized = string.Equals(mode, "note", StringComparison.OrdinalIgnoreCase) ? "note" : "reply";
        if (string.Equals(_composerMode, normalized, StringComparison.Ordinal)) return;

        _composerMode = normalized;
        if (normalized == "note" && (_openPopover == "article" || _slashMode))
        {
            _openPopover = null;
            _slashMode = false;
            _pickerQuery = "";
        }
        BumpComposer();
        _announcement.Value = normalized == "note" ? "Switched to internal note mode" : "Switched to customer reply mode";
    }

    /// <summary>Updates the draft text for the active conversation and handles <c>/</c> saved-reply slash trigger.</summary>
    public void SetDraftText(string text)
    {
        EnsureInitialized();
        var draft = GetDraft(_activeConversationId);
        draft.Text = text ?? "";

        if (_composerMode == "reply")
        {
            if (draft.Text == "/" || draft.Text.EndsWith(" /", StringComparison.Ordinal))
            {
                _slashMode = true;
                _pickerQuery = "";
                _openPopover = "saved";
            }
            else if (_slashMode && _openPopover == "saved")
            {
                int slashIdx = draft.Text.LastIndexOf('/');
                if (slashIdx >= 0 && !draft.Text.AsSpan(slashIdx + 1).Contains(' '))
                {
                    _pickerQuery = draft.Text[(slashIdx + 1)..];
                }
                else
                {
                    _slashMode = false;
                    _pickerQuery = "";
                    _openPopover = null;
                }
            }
        }

        BumpComposer();
    }

    /// <summary>Inserts a saved reply macro by ID (substituting <c>{first}</c> with the customer's first name).</summary>
    public void InsertSavedReply(string savedReplyId)
    {
        EnsureInitialized();
        SupportSavedReply? reply = null;
        for (int i = 0; i < DefaultSavedReplies.Count; i++)
        {
            if (string.Equals(DefaultSavedReplies[i].Id, savedReplyId, StringComparison.Ordinal))
            {
                reply = DefaultSavedReplies[i];
                break;
            }
        }
        if (reply is null) return;

        string firstName = FirstNameOf(ActiveCustomer?.Name);
        string expanded = reply.Text.Replace("{first}", firstName, StringComparison.Ordinal);

        var draft = GetDraft(_activeConversationId);
        string existing = draft.Text;
        if (_slashMode)
        {
            int slashIdx = existing.LastIndexOf('/');
            if (slashIdx >= 0) existing = existing[..slashIdx];
        }

        draft.Text = string.IsNullOrWhiteSpace(existing)
            ? expanded
            : existing.TrimEnd() + " " + expanded;

        _openPopover = null;
        _slashMode = false;
        _pickerQuery = "";
        BumpComposer();
        _announcement.Value = "Inserted saved reply " + reply.Title;
    }

    /// <summary>Attaches or clears a Help Center article on the current draft.</summary>
    public void AttachArticle(string? articleId)
    {
        EnsureInitialized();
        var draft = GetDraft(_activeConversationId);
        draft.ArticleId = articleId;
        _openPopover = null;
        _pickerQuery = "";
        BumpComposer();
        if (articleId is not null)
        {
            var art = FindHelpArticle(articleId);
            if (art is not null) _announcement.Value = "Attached article " + art.Title;
        }
    }

    /// <summary>Attaches a file chip to the active draft.</summary>
    public void AttachFile(string name, string size)
    {
        EnsureInitialized();
        var draft = GetDraft(_activeConversationId);
        if (draft.Files.Count >= 6) return;
        draft.Files.Add(new SupportAttachment(name, size));
        BumpComposer();
        _announcement.Value = name + " attached.";
    }

    /// <summary>Removes an attached file chip by index.</summary>
    public void RemoveAttachedFile(int index)
    {
        EnsureInitialized();
        var draft = GetDraft(_activeConversationId);
        if (index < 0 || index >= draft.Files.Count) return;
        draft.Files.RemoveAt(index);
        BumpComposer();
    }

    /// <summary>Sends the active draft as a customer reply or internal team note, optionally closing the conversation.</summary>
    public void SendCurrentDraft(bool closeAfter = false)
    {
        EnsureInitialized();
        int idx = FindConversationIndex(_activeConversationId);
        if (idx < 0) return;

        var conv = _conversations[idx];
        if (string.Equals(conv.Status, "closed", StringComparison.Ordinal)) return;

        var draft = GetDraft(conv.Id);
        string trimmed = draft.Text.Trim();
        if (trimmed.Length == 0 && draft.Files.Count == 0 && draft.ArticleId is null) return;

        string newId = NextItemId();
        string timeStr = NextClockTime();
        var nextItems = new List<SupportConversationItem>(conv.Items);

        if (_composerMode == "note")
        {
            nextItems.Add(new SupportConversationItem(
                newId,
                "note",
                trimmed.Length > 0 ? trimmed : "Shared files with the team.",
                Time: timeStr,
                Author: CurrentAgentId));

            _conversations[idx] = conv with { Items = nextItems };
            _announcement.Value = "Note added.";
        }
        else
        {
            var filesCopy = draft.Files.Count > 0 ? new List<SupportAttachment>(draft.Files) : null;
            string delivery = string.Equals(conv.Channel, "email", StringComparison.Ordinal) ? "emailed" : "sent";
            nextItems.Add(new SupportConversationItem(
                newId,
                "message",
                trimmed,
                Time: timeStr,
                From: "agent",
                Author: CurrentAgentId,
                Status: delivery,
                ArticleId: draft.ArticleId,
                Attachments: filesCopy));

            string nextStatus = string.Equals(conv.Status, "snoozed", StringComparison.Ordinal) ? "open" : conv.Status;
            _conversations[idx] = conv with
            {
                Items = nextItems,
                Waiting = "",
                Unread = false,
                Status = nextStatus,
                SnoozedUntil = nextStatus == "open" ? null : conv.SnoozedUntil,
            };

            string payload = trimmed.Length > 0
                ? trimmed
                : (filesCopy is { Count: > 0 } ? filesCopy[0].Name : "Article shared");
            OnSend?.Invoke(payload);

            string first = FirstNameOf(FindCustomer(conv.CustomerId)?.Name);
            _announcement.Value = conv.Channel == "email"
                ? "Reply emailed to " + first + "."
                : "Reply sent to " + first + ".";
        }

        // Clear draft
        draft.Text = "";
        draft.ArticleId = null;
        draft.Files.Clear();
        _openPopover = null;
        _slashMode = false;
        _pickerQuery = "";

        TriggerNewItemAnimation(newId);
        SyncCounts();
        BumpQueue();
        BumpHeader();
        BumpComposer();

        if (closeAfter)
        {
            SetStatus("closed");
        }
    }

    /// <summary>Updates conversation status (<c>"open"</c>, <c>"snoozed"</c>, or <c>"closed"</c>) with an Undo toast.</summary>
    public void SetStatus(string status, string? snoozedUntil = null)
    {
        EnsureInitialized();
        int idx = FindConversationIndex(_activeConversationId);
        if (idx < 0) return;

        var conv = _conversations[idx];
        var previous = conv;

        string eventText = status switch
        {
            "closed" => "Closed by you",
            "snoozed" => "Snoozed until " + (string.Equals(snoozedUntil, "Until they reply", StringComparison.Ordinal) ? "they reply" : (snoozedUntil ?? "later")),
            _ => string.Equals(conv.Status, "snoozed", StringComparison.Ordinal) ? "Unsnoozed by you" : "Reopened by you",
        };

        string newId = NextItemId();
        var nextItems = new List<SupportConversationItem>(conv.Items)
        {
            new(newId, "event", eventText, Time: NextClockTime()),
        };

        _conversations[idx] = conv with
        {
            Status = status,
            SnoozedUntil = status == "snoozed" ? snoozedUntil : null,
            Items = nextItems,
        };

        if (status == "closed") OnResolve?.Invoke(true);
        else if (conv.Status == "closed" && status == "open") OnResolve?.Invoke(false);

        _openPopover = null;
        ShowUndoToast(
            status switch
            {
                "closed" => string.Format(CultureInfo.InvariantCulture, "Closed #{0}", conv.Number),
                "snoozed" => string.Format(CultureInfo.InvariantCulture, "Snoozed #{0} · {1}", conv.Number, snoozedUntil ?? "later"),
                _ => string.Format(CultureInfo.InvariantCulture, "Reopened #{0}", conv.Number),
            },
            new UndoSnapshot(conv.Id, previous));

        TriggerNewItemAnimation(newId);
        SyncCounts();
        BumpQueue();
        BumpHeader();
        BumpComposer();
        _announcement.Value = eventText + ".";
    }

    /// <summary>Toggles the active conversation between closed and open.</summary>
    public void ToggleCloseOrReopen()
    {
        EnsureInitialized();
        var conv = ActiveConversation;
        if (conv is null) return;
        SetStatus(string.Equals(conv.Status, "closed", StringComparison.Ordinal) ? "open" : "closed");
    }

    /// <summary>Assigns the active conversation to an agent ID (or <c>null</c> for unassigned) with Undo support.</summary>
    public void AssignTo(string? agentId)
    {
        EnsureInitialized();
        int idx = FindConversationIndex(_activeConversationId);
        if (idx < 0) return;

        var conv = _conversations[idx];
        if (string.Equals(conv.Assignee, agentId, StringComparison.Ordinal))
        {
            _openPopover = null;
            BumpHeader();
            return;
        }

        var previous = conv;
        var agent = agentId is not null ? FindAgent(agentId) : null;
        string eventText = string.Equals(agentId, CurrentAgentId, StringComparison.Ordinal)
            ? "You assigned this to yourself"
            : agent is not null
                ? "Assigned to " + agent.Name + " by you"
                : "Unassigned by you";

        string newId = NextItemId();
        var nextItems = new List<SupportConversationItem>(conv.Items)
        {
            new(newId, "event", eventText, Time: NextClockTime()),
        };

        _conversations[idx] = conv with { Assignee = agentId, Items = nextItems };
        _openPopover = null;
        ShowUndoToast(eventText, new UndoSnapshot(conv.Id, previous));
        TriggerNewItemAnimation(newId);
        SyncCounts();
        BumpQueue();
        BumpHeader();
        _announcement.Value = eventText + ".";
    }

    /// <summary>Toggles the priority flag on the active conversation with zero root VDOM rebuilds.</summary>
    public void TogglePriority()
    {
        EnsureInitialized();
        int idx = FindConversationIndex(_activeConversationId);
        if (idx < 0) return;

        var conv = _conversations[idx];
        bool nextPriority = !conv.Priority;
        _conversations[idx] = conv with { Priority = nextPriority };

        _priorityAnimTarget = nextPriority ? 1.0 : 0.0;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        if (!animate)
        {
            _priorityAnimCur = _priorityAnimTarget;
            _priorityAnimVel = 0.0;
        }

        BumpQueue();
        _announcement.Value = nextPriority ? "Marked conversation as priority." : "Removed priority flag.";
        TriggerSurfaceRender(animate, layoutChanged: false);
    }

    /// <summary>Undoes the most recent status or assignment change.</summary>
    public void UndoLastAction()
    {
        EnsureInitialized();
        if (_undoSnapshot is not { } snap) return;

        int idx = FindConversationIndex(snap.ConversationId);
        if (idx >= 0)
        {
            _conversations[idx] = snap.Previous;
        }

        _undoSnapshot = null;
        _toastMessage = null;
        SyncCounts();
        BumpQueue();
        BumpHeader();
        BumpComposer();
        BumpToast();
        TriggerSurfaceRender(animate: false, layoutChanged: true);
        _announcement.Value = "Undid last action.";
    }

    /// <summary>Dismisses the active undo toast.</summary>
    public void DismissToast()
    {
        _toastMessage = null;
        _undoSnapshot = null;
        BumpToast();
    }

    /// <summary>Switches the right customer panel tab (<c>"profile"</c> or <c>"activity"</c>).</summary>
    public void SetCustomerTab(string tab)
    {
        EnsureInitialized();
        string normalized = string.Equals(tab, "activity", StringComparison.OrdinalIgnoreCase) ? "activity" : "profile";
        if (string.Equals(_customerTab, normalized, StringComparison.Ordinal)) return;

        _customerTab = normalized;
        BumpContext();
        BumpOverlay();
    }

    /// <summary>Filters the customer activity timeline (<c>"all"</c>, <c>"product"</c>, or <c>"billing"</c>).</summary>
    public void SetActivityFilter(string filter)
    {
        EnsureInitialized();
        string normalized = filter switch
        {
            "product" or "billing" => filter,
            _ => "all",
        };
        if (string.Equals(_activityFilter, normalized, StringComparison.Ordinal)) return;

        _activityFilter = normalized;
        BumpContext();
        BumpOverlay();
    }

    /// <summary>Links or unlinks the engineering issue (e.g. <c>KIT-2291</c>) on the active customer.</summary>
    public void ToggleIssueLink()
    {
        EnsureInitialized();
        var cust = ActiveCustomer;
        if (cust?.Issue is null) return;

        bool next = !_issueLinkedByCustomer.GetValueOrDefault(cust.Id, true);
        _issueLinkedByCustomer[cust.Id] = next;
        BumpContext();
        BumpOverlay();
        _announcement.Value = next ? "Linked " + cust.Issue.Key : "Unlinked " + cust.Issue.Key;
    }

    /// <summary>Resyncs the active customer's Google Calendar integration and records timeline + activity events.</summary>
    public void ResyncCustomerCalendar()
    {
        EnsureInitialized();
        var cust = ActiveCustomer;
        if (cust?.Calendar is null) return;

        int cIdx = FindCustomerIndex(cust.Id);
        if (cIdx < 0) return;

        string timeStr = NextClockTime();
        var nextActivity = new List<SupportActivityItem>(cust.Activity.Count + 1)
        {
            new(NextItemId(), "app", "Google Calendar resynced by support", timeStr, "Today"),
        };
        nextActivity.AddRange(cust.Activity);

        _customers[cIdx] = cust with
        {
            Calendar = cust.Calendar with { Synced = "just now" },
            Activity = nextActivity,
        };

        int tIdx = FindConversationIndex(_activeConversationId);
        if (tIdx >= 0)
        {
            var conv = _conversations[tIdx];
            string newId = NextItemId();
            var nextItems = new List<SupportConversationItem>(conv.Items)
            {
                new(newId, "event", "You resynced Google Calendar for " + FirstNameOf(cust.Name), Time: timeStr),
            };
            _conversations[tIdx] = conv with { Items = nextItems };
            TriggerNewItemAnimation(newId);
        }

        ShowUndoToast("Google Calendar resynced.", null);
        BumpContext();
        BumpOverlay();
        _announcement.Value = "Google Calendar resynced.";
    }

    /// <summary>Updates and saves the internal account note for the active customer.</summary>
    public void UpdateCustomerNote(string note, bool markSaved = true)
    {
        EnsureInitialized();
        var cust = ActiveCustomer;
        if (cust is null) return;

        int cIdx = FindCustomerIndex(cust.Id);
        if (cIdx < 0) return;

        _customers[cIdx] = cust with { Note = note ?? "" };
        _noteSavedByCustomer[cust.Id] = markSaved;
        BumpContext();
        BumpOverlay();
        if (markSaved) _announcement.Value = "Customer note saved.";
    }

    /// <summary>Expands or collapses a previous conversation summary on the active customer profile.</summary>
    public void TogglePastConversation(string pastId)
    {
        EnsureInitialized();
        var cust = ActiveCustomer;
        if (cust is null) return;

        string? cur = _expandedPastByCustomer.GetValueOrDefault(cust.Id);
        _expandedPastByCustomer[cust.Id] = string.Equals(cur, pastId, StringComparison.Ordinal) ? null : pastId;
        BumpContext();
        BumpOverlay();
    }

    /// <summary>Opens or toggles a header/composer popover (<c>"assign"</c>, <c>"snooze"</c>, <c>"saved"</c>, <c>"article"</c>, or <c>null</c>).</summary>
    public void SetOpenPopover(string? popover)
    {
        EnsureInitialized();
        string? next = string.Equals(_openPopover, popover, StringComparison.Ordinal) ? null : popover;
        _openPopover = next;
        _slashMode = false;
        _pickerQuery = "";
        BumpHeader();
        BumpComposer();
    }

    /// <summary>Sets the search query inside the open saved-replies or help-article picker.</summary>
    public void SetPickerQuery(string query)
    {
        _pickerQuery = query ?? "";
        BumpComposer();
    }

    /// <summary>Opens the calendar screenshot lightbox preview.</summary>
    public void OpenLightbox()
    {
        EnsureInitialized();
        _isLightboxOpen = true;
        _openPopover = null;
        BumpOverlay();
        _announcement.Value = "Opened screenshot preview front-desk-week-46.png";
    }

    /// <summary>Closes the calendar screenshot lightbox preview.</summary>
    public void CloseLightbox()
    {
        if (!_isLightboxOpen) return;
        _isLightboxOpen = false;
        BumpOverlay();
    }

    /// <summary>Opens or closes the keyboard shortcuts dialog.</summary>
    public void SetShortcutsOpen(bool open)
    {
        EnsureInitialized();
        if (_isShortcutsOpen == open) return;
        _isShortcutsOpen = open;
        if (open) _openPopover = null;
        BumpOverlay();
    }

    /// <summary>Toggles the signed-in agent's availability between Available and Away.</summary>
    public void ToggleAgentAway()
    {
        EnsureInitialized();
        _isAgentAway = !_isAgentAway;
        BumpQueue();
        BumpOverlay();
        _announcement.Value = _isAgentAway ? "Status set to Away." : "Status set to Available.";
    }

    /// <summary>Toggles the workspace switcher between Kitewing Support and Kitewing Success.</summary>
    public void ToggleWorkspace()
    {
        EnsureInitialized();
        _workspaceId = _workspaceId == "support" ? "success" : "support";
        BumpQueue();
        BumpOverlay();
    }

    /// <summary>Opens or closes the narrow-viewport queue drawer.</summary>
    public void SetMobileQueueOpen(bool open)
    {
        EnsureInitialized();
        _mobileQueueOpen = open;
        if (open) _customerDrawerOpen = false;
        BumpOverlay();
    }

    /// <summary>Opens or closes the narrow/medium-viewport customer details drawer.</summary>
    public void SetCustomerDrawerOpen(bool open)
    {
        EnsureInitialized();
        _customerDrawerOpen = open;
        if (open) _mobileQueueOpen = false;
        BumpOverlay();
    }

    // ---- Test Hit-Rect Inspection Helpers ----

    internal bool TryGetPriorityButtonRect(out Rect rect)
    {
        rect = _priorityBtnRect;
        return _hasPriorityBtnRect;
    }

    internal bool TryGetScreenshotCardRect(out Rect rect)
    {
        rect = _screenshotCardRect;
        return _hasScreenshotCardRect;
    }

    internal bool TryGetArticleCardRect(string articleId, out Rect rect)
    {
        for (int i = 0; i < _articleCardHits.Count; i++)
        {
            if (string.Equals(_articleCardHits[i].ArticleId, articleId, StringComparison.Ordinal))
            {
                rect = _articleCardHits[i].Bounds;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & Root Build (0 Rebuilds!)

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _themeChangedDelegate;
        }
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _themeChangedDelegate;
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        // Single retained 60fps DrawingSurface for the full conversation timeline
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full select-none outline-none",
            Style = "width: 100%;",
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Conversation thread",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
            OnKeyDown = _keyDownDelegate,
            OnFocus = _focusDelegate,
            OnBlur = _blurDelegate,
        };
        surface.Attributes["data-slot"] = "arc-support-thread-canvas";

        var threadScroll = new Div
        {
            Ref = _scrollRef,
            Class = "flex-1 min-w-0 min-h-0 overflow-y-auto overflow-x-hidden bg-background",
            Children = [surface],
        };
        threadScroll.Attributes["data-slot"] = "arc-support-thread-scroll";

        var centerCol = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-0 flex-col overflow-hidden bg-background",
            Children =
            [
                new HeaderLeaf { Owner = this, HeaderVersion = _headerVersion },
                threadScroll,
                new ComposerLeaf { Owner = this, ComposerVersion = _composerVersion },
            ],
        };

        var announcer = new Div
        {
            Class = "sr-only",
            Children = [UIText.Bind(() => _announcement.Value)],
        };
        announcer.Attributes["data-slot"] = "arc-block-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Children =
            [
                new QueueLeaf
                {
                    Owner = this,
                    QueueVersion = _queueVersion,
                    InboxCountText = _inboxCountText,
                    MentionsCountText = _mentionsCountText,
                    UnassignedCountText = _unassignedCountText,
                    AllOpenCountText = _allOpenCountText,
                    SnoozedCountText = _snoozedCountText,
                    SchedulingCountText = _schedulingCountText,
                    BillingCountText = _billingCountText,
                    MessagingCountText = _messagingCountText,
                },
                centerCol,
                new CustomerContextLeaf { Owner = this, ContextVersion = _contextVersion },
                new OverlayLeaf { Owner = this, OverlayVersion = _overlayVersion },
                new ToastLeaf { Owner = this, ToastVersion = _toastVersion },
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-support-conversation",
            "@container relative flex w-full h-[760px] min-w-0 flex-row overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ----------------------------------------------------------------- Initialization & State Helpers

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _agents.Clear();
        _agents.AddRange(DefaultAgents);
        _customers.Clear();
        _customers.AddRange(DefaultCustomers);
        _conversations.Clear();
        _conversations.AddRange(DefaultConversations);

        // Apply optional custom Subject override if caller customized it
        if (!string.IsNullOrWhiteSpace(Subject)
            && !string.Equals(Subject, "Appointments show up twice in Google Calendar", StringComparison.Ordinal)
            && _conversations.Count > 0)
        {
            _conversations[0] = _conversations[0] with { Subject = Subject };
        }

        _activeConversationId = FindConversation(DefaultConversationId) is not null
            ? DefaultConversationId
            : _conversations[0].Id;

        var active = ActiveConversation;
        _priorityAnimTarget = active?.Priority == true ? 1.0 : 0.0;
        _priorityAnimCur = _priorityAnimTarget;
        _priorityAnimVel = 0.0;
        _itemEnterCur = 1.0;
        _itemEnterVel = 0.0;

        SyncCounts(seed: true);
    }

    private void OpenConversationInternal(string id, bool clearUnread, bool animate)
    {
        bool switched = !string.Equals(_activeConversationId, id, StringComparison.Ordinal);
        _activeConversationId = id;
        if (switched)
        {
            _composerMode = "reply";
        }
        _openPopover = null;
        _slashMode = false;
        _pickerQuery = "";
        _hoveredHitKey = null;

        int idx = FindConversationIndex(id);
        if (idx >= 0 && clearUnread && _conversations[idx].Unread)
        {
            _conversations[idx] = _conversations[idx] with { Unread = false };
        }

        var conv = idx >= 0 ? _conversations[idx] : null;
        _priorityAnimTarget = conv?.Priority == true ? 1.0 : 0.0;
        _priorityAnimCur = _priorityAnimTarget;
        _priorityAnimVel = 0.0;
        _animatedItemId = null;
        _itemEnterCur = 1.0;
        _itemEnterVel = 0.0;

        TriggerSurfaceRender(animate, layoutChanged: true);
    }

    private void TriggerNewItemAnimation(string itemId)
    {
        _animatedItemId = itemId;
        bool animate = EffectiveMotionLevel == ArcMotionLevel.Full;
        if (animate)
        {
            _itemEnterCur = 0.0;
            _itemEnterVel = 0.0;
        }
        else
        {
            _itemEnterCur = 1.0;
            _itemEnterVel = 0.0;
        }
        TriggerSurfaceRender(animate, layoutChanged: true);
    }

    private void ShowUndoToast(string message, UndoSnapshot? snapshot)
    {
        _toastMessage = message;
        _undoSnapshot = snapshot;
        BumpToast();
    }

    private void SyncCounts(bool seed = false)
    {
        int inbox = CountNav("inbox");
        int mentions = CountNav("mentions");
        int unassigned = CountNav("unassigned");
        int allOpen = CountNav("all");
        int snoozed = CountNav("snoozed");
        int sched = CountNav("team-scheduling");
        int billing = CountNav("team-billing");
        int msg = CountNav("team-messaging");

        string inboxText = inbox > 0 ? inbox.ToString(CultureInfo.InvariantCulture) : "";
        string mentionsText = mentions > 0 ? mentions.ToString(CultureInfo.InvariantCulture) : "";
        string unassignedText = unassigned > 0 ? unassigned.ToString(CultureInfo.InvariantCulture) : "";
        string allOpenText = allOpen > 0 ? allOpen.ToString(CultureInfo.InvariantCulture) : "";
        string snoozedText = snoozed > 0 ? snoozed.ToString(CultureInfo.InvariantCulture) : "";
        string schedText = sched > 0 ? sched.ToString(CultureInfo.InvariantCulture) : "";
        string billingText = billing > 0 ? billing.ToString(CultureInfo.InvariantCulture) : "";
        string msgText = msg > 0 ? msg.ToString(CultureInfo.InvariantCulture) : "";

        if (seed)
        {
            _inboxCountText = new(inboxText);
            _mentionsCountText = new(mentionsText);
            _unassignedCountText = new(unassignedText);
            _allOpenCountText = new(allOpenText);
            _snoozedCountText = new(snoozedText);
            _schedulingCountText = new(schedText);
            _billingCountText = new(billingText);
            _messagingCountText = new(msgText);
        }
        else
        {
            _inboxCountText.Value = inboxText;
            _mentionsCountText.Value = mentionsText;
            _unassignedCountText.Value = unassignedText;
            _allOpenCountText.Value = allOpenText;
            _snoozedCountText.Value = snoozedText;
            _schedulingCountText.Value = schedText;
            _billingCountText.Value = billingText;
            _messagingCountText.Value = msgText;
        }
    }

    private void BumpQueue() => _queueVersion.Value = _queueVersion.Peek() + 1;
    private void BumpHeader() => _headerVersion.Value = _headerVersion.Peek() + 1;
    private void BumpComposer() => _composerVersion.Value = _composerVersion.Peek() + 1;
    private void BumpContext() => _contextVersion.Value = _contextVersion.Peek() + 1;
    private void BumpOverlay() => _overlayVersion.Value = _overlayVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;

    private void TriggerSurfaceRender(bool animate, bool layoutChanged)
    {
        if (layoutChanged) InvalidateSurfaceLayout();
        else InvalidateSurfacePaint();
        if (animate) EnsureLoop();
    }

    private void InvalidateSurfacePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateSurfaceLayout()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
            dse.InvalidatePaint();
        }
    }

    // ----------------------------------------------------------------- 60Hz Zero-Idle Animation Loop

    private void EnsureLoop()
    {
        if (_frameSchedule is not null || Root?.Clock is not { } clock) return;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
    }

    private void StopLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _frameSchedule = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasLastTickTime = false;
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        FrameTickCount++;
        bool anyMoving = false;

        anyMoving |= StepSpring(ref _itemEnterCur, ref _itemEnterVel, 1.0, dt, ArcMotionPresets.Smooth, 0.002, 0.01);
        anyMoving |= StepSpring(ref _priorityAnimCur, ref _priorityAnimVel, _priorityAnimTarget, dt, ArcMotionPresets.Snappy, 0.002, 0.01);

        InvalidateSurfacePaint();

        if (anyMoving)
        {
            _frameSchedule = clock.Schedule(s_frameStep, _tickDelegate);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private static bool StepSpring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double posEps, double velEps)
    {
        double disp = value - target;
        if (Math.Abs(disp) <= posEps && Math.Abs(velocity) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        var (nextDisp, nextVel) = SpringSolver.Evaluate(spec, disp, velocity, dt);
        if (Math.Abs(nextDisp) <= posEps && Math.Abs(nextVel) <= velEps)
        {
            value = target;
            velocity = 0.0;
            return false;
        }
        value = target + nextDisp;
        velocity = nextVel;
        return true;
    }

    // ----------------------------------------------------------------- Retained DrawingSurface: Thread Timeline

    private Size MeasureThread(DrawingSurfaceMeasureContext ctx)
    {
        EnsureInitialized();
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 40f ? ctx.AvailableWidth : 640f;
        float h = EstimateThreadHeight(w);
        _lastMeasuredHeight = h;
        return new Size(w, MathF.Max(420f, h));
    }

    private float EstimateThreadHeight(float width)
    {
        var conv = ActiveConversation;
        if (conv is null) return 420f;

        bool compact = width <= 500f;
        float padX = compact ? 14f : 32f;
        float colW = MathF.Min(720f, MathF.Max(1f, width - padX * 2f));
        float bubbleMaxW = MathF.Min(compact ? colW * 0.86f : colW * 0.74f, 500f);

        float y = compact ? 16f : 22f;
        // Subject + meta row + divider
        y += 66f;

        for (int i = 0; i < conv.Items.Count; i++)
        {
            var item = conv.Items[i];
            if (item.Kind == "divider")
            {
                y += 32f;
            }
            else if (item.Kind == "event")
            {
                y += 28f;
            }
            else if (item.Kind == "note")
            {
                int lines = Math.Max(1, (int)MathF.Ceiling(item.Text.Length / MathF.Max(24f, (MathF.Min(colW - 42f, 540f) - 26f) / 6.8f)));
                y += 16f + 32f + lines * 19.5f + 16f;
            }
            else if (item.Kind == "message")
            {
                bool grouped = i > 0
                    && conv.Items[i - 1].Kind == "message"
                    && conv.Items[i - 1].From == item.From
                    && conv.Items[i - 1].Author == item.Author;

                y += grouped ? 5f : 16f;
                if (!grouped) y += 20f;

                if (!string.IsNullOrEmpty(item.Text))
                {
                    int lines = Math.Max(1, (int)MathF.Ceiling(item.Text.Length / MathF.Max(20f, (bubbleMaxW - 26f) / 6.8f)));
                    y += lines * 19.5f + 18f;
                }
                if (!string.IsNullOrEmpty(item.ImageName))
                {
                    float cardW = MathF.Min(296f, bubbleMaxW);
                    y += cardW * (190f / 320f) + 36f;
                }
                if (!string.IsNullOrEmpty(item.ArticleId))
                {
                    y += 58f;
                }
                if (item.Attachments is { Count: > 0 } files)
                {
                    y += files.Count * 42f;
                }
                if (item.From == "agent" && !string.IsNullOrEmpty(item.Status))
                {
                    y += 18f;
                }
            }
        }

        return y + 28f;
    }

    private void PaintThread(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureInitialized();

        var bounds = ctx.ContentBox;
        float w = bounds.Width;
        if (w <= 20f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        EnsureTextEngine(engine, isDark);

        _hasPriorityBtnRect = false;
        _hasScreenshotCardRect = false;
        _articleCardHits.Clear();

        var conv = ActiveConversation;
        var cust = conv is not null ? FindCustomer(conv.CustomerId) : null;

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);

        if (conv is null || cust is null)
        {
            var emptyLayout = GetText(engine, "No conversation open", 13.5f, FontWeight.Normal, false, w - 32f, 1, true);
            emptyLayout.Paint(dc, new Point(bounds.Left + (w - emptyLayout.Width) * 0.5f, bounds.Top + 140f), paintMuted);
            return;
        }

        bool compact = w <= 500f;
        float padX = compact ? 14f : 32f;
        float padTop = compact ? 14f : 20f;
        float colW = MathF.Min(720f, MathF.Max(1f, w - padX * 2f));
        float leftX = bounds.Left + (w - colW) * 0.5f;
        float rightX = leftX + colW;
        float y = bounds.Top + padTop;

        // 1. Conversation Intro Header (Subject + Metadata Row + Priority Flag)
        var subjLayout = GetText(engine, conv.Subject, compact ? 16f : 18f, FontWeight.Medium, false, colW, 2, false);
        subjLayout.Paint(dc, new Point(leftX, y), paintFg);
        y += subjLayout.Height + 8f;

        y = PaintIntroMetaRow(dc, engine, tokens, isDark, bounds, conv, leftX, y, colW, paintMuted);
        y += 12f;

        dc.DrawLine(new Point(leftX, y), new Point(rightX, y), tokens.BorderSubtle, s_borderStroke);
        y += 6f;

        // 2. Thread Timeline Items
        float bubbleMaxW = MathF.Min(compact ? colW * 0.86f : colW * 0.75f, 500f);
        Color bubbleBg = BlendColor(tokens.Background, tokens.Foreground, isDark ? 0.08f : 0.05f);
        Color amberTone = _cachedAmber;
        Color noteBg = BlendColor(tokens.Background, amberTone, isDark ? 0.14f : 0.10f);
        Color noteBorder = ArcColor.WithOpacity(amberTone, isDark ? 0.28 : 0.24);
        Color noteLabelCol = BlendColor(tokens.Foreground, amberTone, 0.85f);
        var paintNoteLabel = new Paint(noteLabelCol);
        var paintAccentFg = new Paint(tokens.AccentForeground);

        // Precompute last agent message index once (O(N) instead of O(N^2))
        int lastAgentMsgIdx = -1;
        for (int k = conv.Items.Count - 1; k >= 0; k--)
        {
            if (conv.Items[k].Kind == "message" && string.Equals(conv.Items[k].From, "agent", StringComparison.Ordinal))
            {
                lastAgentMsgIdx = k;
                break;
            }
        }

        for (int i = 0; i < conv.Items.Count; i++)
        {
            var item = conv.Items[i];
            bool isAnimated = string.Equals(item.Id, _animatedItemId, StringComparison.Ordinal) && _itemEnterCur < 0.999;
            float animYOffset = isAnimated ? (float)((1.0 - _itemEnterCur) * 8.0) : 0f;
            float alpha = isAnimated ? Math.Clamp((float)_itemEnterCur, 0.15f, 1f) : 1f;
            Paint itemFgPaint = isAnimated ? new Paint(ArcColor.WithOpacity(tokens.Foreground, alpha)) : paintFg;
            Paint itemMutedPaint = isAnimated ? new Paint(ArcColor.WithOpacity(tokens.TextMuted, alpha)) : paintMuted;

            if (item.Kind == "divider")
            {
                y += 12f;
                var divText = GetText(engine, item.Text, 12f, FontWeight.Normal, false, 180f, 1, true);
                float divMidY = y + divText.Height * 0.5f;
                float textX = leftX + (colW - divText.Width) * 0.5f;
                if (textX - leftX > 16f)
                {
                    dc.DrawLine(new Point(leftX, divMidY), new Point(textX - 12f, divMidY), tokens.BorderSubtle, s_borderStroke);
                    dc.DrawLine(new Point(textX + divText.Width + 12f, divMidY), new Point(rightX, divMidY), tokens.BorderSubtle, s_borderStroke);
                }
                divText.Paint(dc, new Point(textX, y), paintMuted);
                y += divText.Height + 6f;
                continue;
            }

            if (item.Kind == "event")
            {
                y += 10f;
                string line = string.IsNullOrEmpty(item.Time) ? item.Text : string.Concat(item.Text, "  ", item.Time);
                var evLayout = GetText(engine, line, 12f, FontWeight.Normal, true, MathF.Max(40f, colW - 16f), 2, false);
                float evX = leftX + MathF.Max(0f, (colW - evLayout.Width) * 0.5f);
                evLayout.Paint(dc, new Point(evX, y + animYOffset), itemMutedPaint);
                y += evLayout.Height + 4f;
                continue;
            }

            if (item.Kind == "note")
            {
                y += 14f;
                float topY = y + animYOffset;
                string authorName = ResolveAgentDisplayName(item.Author);
                string avatarFullName = FindAgent(item.Author ?? "")?.Name ?? authorName;

                PaintAvatarCircle(dc, engine, item.Author ?? "note", avatarFullName, leftX + 14f, topY + 14f, 28f, isDark, alpha);

                float cardX = leftX + 38f;
                float cardW = MathF.Min(MathF.Max(60f, colW - 38f), 540f);
                float innerW = MathF.Max(40f, cardW - 26f);

                var authorLbl = GetText(engine, authorName, 12f, FontWeight.Medium, false, 160f, 1, true);
                var badgeLbl = GetText(engine, "Internal note", 11.5f, FontWeight.Medium, false, 110f, 1, true);
                var timeLbl = GetText(engine, item.Time ?? "", 11.5f, FontWeight.Normal, true, 64f, 1, true);
                var bodyLbl = GetText(engine, item.Text, 13f, FontWeight.Normal, false, innerW, 12, false);

                float cardH = 9f + 18f + 5f + bodyLbl.Height + 11f;
                var cardRect = new Rect(cardX, topY, cardW, cardH);

                dc.FillRoundRect(new RoundRect(cardRect, 12f), isAnimated ? ArcColor.WithOpacity(noteBg, alpha) : noteBg);
                dc.StrokeRoundRect(new RoundRect(cardRect, 12f), isAnimated ? ArcColor.WithOpacity(noteBorder, alpha) : noteBorder, s_borderStroke);

                float hx = cardX + 13f;
                float hy = topY + 9f;
                authorLbl.Paint(dc, new Point(hx, hy), itemFgPaint);

                // Lock icon + Internal note label
                float lockX = hx + authorLbl.Width + 10f;
                Color activeNoteCol = isAnimated ? ArcColor.WithOpacity(noteLabelCol, alpha) : noteLabelCol;
                PaintMiniLockGlyph(dc, lockX + 4f, hy + 7.5f, activeNoteCol);
                badgeLbl.Paint(dc, new Point(lockX + 12f, hy + 0.5f), isAnimated ? new Paint(activeNoteCol) : paintNoteLabel);

                timeLbl.Paint(dc, new Point(cardRect.Right - 13f - timeLbl.Width, hy + 0.5f), itemMutedPaint);

                // Highlight leading @Mention pill cleanly when present
                float bodyY = hy + 21f;
                if (item.Text.StartsWith("@", StringComparison.Ordinal))
                {
                    int sp = item.Text.IndexOf(' ');
                    if (sp > 1)
                    {
                        string mentionWord = item.Text[..sp];
                        var mentionLayout = GetText(engine, mentionWord, 13f, FontWeight.Medium, false, innerW, 1, true);
                        var pillRect = new Rect(hx - 2f, bodyY, mentionLayout.Width + 4f, mentionLayout.Height);
                        dc.FillRoundRect(new RoundRect(pillRect, 4f), ArcColor.WithOpacity(amberTone, isDark ? 0.26 * alpha : 0.22 * alpha));
                    }
                }
                bodyLbl.Paint(dc, new Point(hx, bodyY), itemFgPaint);

                y += cardH + 2f;
                continue;
            }

            if (item.Kind == "message")
            {
                bool isAgent = string.Equals(item.From, "agent", StringComparison.Ordinal);
                var prev = i > 0 ? conv.Items[i - 1] : null;
                var next = i + 1 < conv.Items.Count ? conv.Items[i + 1] : null;
                bool grouped = prev is not null && prev.Kind == "message" && prev.From == item.From && prev.Author == item.Author;
                bool isEndOfGroup = next is null || next.Kind != "message" || next.From != item.From || next.Author != item.Author;
                bool isLastAgentMsg = i == lastAgentMsgIdx;

                y += grouped ? 5f : 14f;
                float topY = y + animYOffset;
                float curY = topY;

                // Customer avatar on left (omitted when grouped)
                if (!isAgent && !grouped)
                {
                    PaintAvatarCircle(dc, engine, cust.Id, cust.Name, leftX + 14f, topY + 14f, 28f, isDark, alpha);
                }

                float contentLeft = isAgent ? leftX : leftX + 38f;
                float availW = isAgent ? bubbleMaxW : MathF.Max(40f, MathF.Min(bubbleMaxW, colW - 38f));

                // Author & timestamp line
                if (!grouped)
                {
                    string senderLabel = isAgent ? ResolveAgentDisplayName(item.Author) : cust.Name;
                    var authorLbl = GetText(engine, senderLabel, 12f, FontWeight.Medium, false, 200f, 1, true);
                    var timeLbl = GetText(engine, item.Time ?? "", 11.5f, FontWeight.Normal, true, 64f, 1, true);

                    if (isAgent)
                    {
                        float metaW = authorLbl.Width + 8f + timeLbl.Width;
                        float mx = rightX - metaW - 2f;
                        authorLbl.Paint(dc, new Point(mx, curY), itemFgPaint);
                        timeLbl.Paint(dc, new Point(mx + authorLbl.Width + 8f, curY + 0.5f), itemMutedPaint);
                    }
                    else
                    {
                        authorLbl.Paint(dc, new Point(contentLeft + 2f, curY), itemFgPaint);
                        timeLbl.Paint(dc, new Point(contentLeft + 2f + authorLbl.Width + 8f, curY + 0.5f), itemMutedPaint);
                    }
                    curY += 19f;
                }

                // Message text bubble
                if (!string.IsNullOrEmpty(item.Text))
                {
                    var textLayout = GetText(engine, item.Text, 13f, FontWeight.Normal, false, MathF.Max(40f, availW - 26f), 20, false);
                    float bw = MathF.Min(availW, MathF.Max(44f, textLayout.Width + 26f));
                    float bh = textLayout.Height + 17f;
                    float bx = isAgent ? rightX - bw : contentLeft;

                    Color fill = isAgent ? tokens.Accent : bubbleBg;
                    Paint bubbleTextPaint = isAgent
                        ? (isAnimated ? new Paint(ArcColor.WithOpacity(tokens.AccentForeground, alpha)) : paintAccentFg)
                        : itemFgPaint;
                    dc.FillRoundRect(new RoundRect(new Rect(bx, curY, bw, bh), 15f), isAnimated ? ArcColor.WithOpacity(fill, alpha) : fill);
                    textLayout.Paint(dc, new Point(bx + 13f, curY + 8f), bubbleTextPaint);
                    curY += bh + 6f;
                }

                // Vector Calendar Week-46 screenshot card (interactive lightbox trigger!)
                if (!string.IsNullOrEmpty(item.ImageName))
                {
                    float cardW = MathF.Min(296f, availW);
                    float shotH = MathF.Round(cardW * (190f / 320f));
                    float metaH = 29f;
                    float cardH = shotH + metaH;
                    float cx = isAgent ? rightX - cardW : contentLeft;
                    var cardRect = new Rect(cx, curY, cardW, cardH);

                    bool shotHovered = string.Equals(_hoveredHitKey, "screenshot", StringComparison.Ordinal);
                    dc.FillRoundRect(new RoundRect(cardRect, 12f), tokens.SurfaceRaised);
                    PaintCalendarWeekScreenshot(dc, engine, tokens, isDark, new Rect(cx + 1f, curY + 1f, cardW - 2f, shotH - 1f), paintMuted);

                    dc.DrawLine(new Point(cx, curY + shotH), new Point(cx + cardW, curY + shotH), tokens.BorderSubtle, s_borderStroke);
                    var imgName = GetText(engine, item.ImageName, 12f, FontWeight.Normal, false, MathF.Max(40f, cardW - 76f), 1, true);
                    var imgSize = GetText(engine, item.ImageSize ?? "", 11.5f, FontWeight.Normal, true, 64f, 1, true);
                    imgName.Paint(dc, new Point(cx + 10f, curY + shotH + (metaH - imgName.Height) * 0.5f), paintSec);
                    imgSize.Paint(dc, new Point(cx + cardW - 10f - imgSize.Width, curY + shotH + (metaH - imgSize.Height) * 0.5f), paintMuted);

                    dc.StrokeRoundRect(new RoundRect(cardRect, 12f), shotHovered ? tokens.BorderStrong : tokens.Border, s_borderStroke);

                    _screenshotCardRect = new Rect(cardRect.X - bounds.X, cardRect.Y - bounds.Y, cardRect.Width, cardRect.Height);
                    _hasScreenshotCardRect = true;
                    curY += cardH + 6f;
                }

                // Linked Help Center article card
                if (!string.IsNullOrEmpty(item.ArticleId) && FindHelpArticle(item.ArticleId) is { } article)
                {
                    float cardW = MathF.Min(336f, availW);
                    float cardH = 52f;
                    float cx = isAgent ? rightX - cardW : contentLeft;
                    var cardRect = new Rect(cx, curY, cardW, cardH);

                    bool artHovered = _hoveredHitKey is not null
                        && _hoveredHitKey.StartsWith("article:", StringComparison.Ordinal)
                        && _hoveredHitKey.AsSpan(8).SequenceEqual(article.Id.AsSpan());
                    dc.FillRoundRect(new RoundRect(cardRect, 12f), tokens.SurfaceRaised);
                    dc.StrokeRoundRect(new RoundRect(cardRect, 12f), artHovered ? tokens.BorderStrong : tokens.Border, s_borderStroke);

                    // Book glyph
                    PaintMiniBookGlyph(dc, cx + 19f, curY + cardH * 0.5f, tokens.TextSecondary);

                    var artTitle = GetText(engine, article.Title, 12.5f, FontWeight.Medium, false, MathF.Max(40f, cardW - 44f), 1, true);
                    var artSub = GetText(engine, GetCachedArticleSubtitle(article.Minutes), 11.5f, FontWeight.Normal, false, MathF.Max(40f, cardW - 44f), 1, true);
                    artTitle.Paint(dc, new Point(cx + 34f, curY + 10f), paintFg);
                    artSub.Paint(dc, new Point(cx + 34f, curY + 28f), paintMuted);

                    _articleCardHits.Add(new ArticleCardHit(
                        new Rect(cardRect.X - bounds.X, cardRect.Y - bounds.Y, cardRect.Width, cardRect.Height),
                        article.Id));
                    curY += cardH + 6f;
                }

                // File attachment cards
                if (item.Attachments is { Count: > 0 } files)
                {
                    for (int f = 0; f < files.Count; f++)
                    {
                        var file = files[f];
                        var nameLbl = GetText(engine, file.Name, 12.5f, FontWeight.Normal, false, availW - 96f, 1, true);
                        var sizeLbl = GetText(engine, file.Size, 11.5f, FontWeight.Normal, true, 60f, 1, true);
                        float cardW = MathF.Min(availW, nameLbl.Width + sizeLbl.Width + 46f);
                        float cardH = 34f;
                        float cx = isAgent ? rightX - cardW : contentLeft;
                        var cardRect = new Rect(cx, curY, cardW, cardH);

                        dc.FillRoundRect(new RoundRect(cardRect, 10f), tokens.SurfaceRaised);
                        dc.StrokeRoundRect(new RoundRect(cardRect, 10f), tokens.Border, s_borderStroke);
                        PaintMiniFileGlyph(dc, cx + 16f, curY + cardH * 0.5f, tokens.TextSecondary);
                        nameLbl.Paint(dc, new Point(cx + 28f, curY + (cardH - nameLbl.Height) * 0.5f), paintSec);
                        sizeLbl.Paint(dc, new Point(cx + cardW - 10f - sizeLbl.Width, curY + (cardH - sizeLbl.Height) * 0.5f), paintMuted);

                        curY += cardH + 6f;
                    }
                }

                // Delivery status caption below last agent message
                if (isAgent && isLastAgentMsg && isEndOfGroup && !string.IsNullOrEmpty(item.Status))
                {
                    string deliveryText = item.Status switch
                    {
                        "seen" => "Seen by " + FirstNameOf(cust.Name),
                        "emailed" => "Sent by email",
                        _ => "Sent",
                    };
                    var delivLbl = GetText(engine, deliveryText, 11.5f, FontWeight.Normal, false, 180f, 1, true);
                    delivLbl.Paint(dc, new Point(rightX - delivLbl.Width - 2f, curY - 2f), paintMuted);
                    curY += delivLbl.Height + 2f;
                }

                y = MathF.Max(y + 28f, curY - animYOffset);
            }
        }

        // Subtle focus ring when canvas has keyboard focus
        if (_surfaceFocused && BlockFocusModality.Current == BlockFocusModalityKind.Keyboard)
        {
            var focusRect = new Rect(bounds.Left + 2f, bounds.Top + 2f, w - 4f, MathF.Max(200f, bounds.Height - 4f));
            dc.StrokeRoundRect(new RoundRect(focusRect, 8f), ArcColor.WithOpacity(tokens.FocusRing, 0.55), s_focusStroke);
        }

        float actualH = (y - bounds.Top) + 20f;
        if (_lastMeasuredHeight > 0 && MathF.Abs(actualH - _lastMeasuredHeight) > 36f)
        {
            _lastMeasuredHeight = actualH;
        }
    }

    private float PaintIntroMetaRow(
        DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark,
        Rect bounds, SupportTicket conv, float x, float y, float maxW, Paint paintMuted)
    {
        float curX = x;
        float rowY = y;
        float lineH = 24f;

        // #4821
        string numStr = GetCachedTicketNumber(conv.Number);
        var numLbl = GetText(engine, numStr, 12.5f, FontWeight.Normal, true, 72f, 1, true);
        numLbl.Paint(dc, new Point(curX, rowY + (lineH - numLbl.Height) * 0.5f), paintMuted);
        curX += numLbl.Width + 14f;

        // Channel: Live chat / Email
        string chanText = conv.Channel == "email" ? "Email" : "Live chat";
        var chanLbl = GetText(engine, chanText, 12.5f, FontWeight.Normal, false, 90f, 1, true);
        if (curX + chanLbl.Width + 18f > x + maxW) { curX = x; rowY += lineH + 2f; }
        PaintMiniChannelGlyph(dc, conv.Channel == "email", curX + 6f, rowY + lineH * 0.5f, tokens.TextMuted);
        chanLbl.Paint(dc, new Point(curX + 16f, rowY + (lineH - chanLbl.Height) * 0.5f), paintMuted);
        curX += 16f + chanLbl.Width + 14f;

        // Team queue with tone dot
        var team = FindTeam(conv.Team);
        if (team is not null)
        {
            var teamLbl = GetText(engine, team.Label, 12.5f, FontWeight.Normal, false, 110f, 1, true);
            if (curX + teamLbl.Width + 16f > x + maxW) { curX = x; rowY += lineH + 2f; }
            Color teamCol = ResolveToneColor(team.Tone, isDark);
            dc.FillCircle(new Point(curX + 4f, rowY + lineH * 0.5f), 3.5f, teamCol);
            teamLbl.Paint(dc, new Point(curX + 13f, rowY + (lineH - teamLbl.Height) * 0.5f), paintMuted);
            curX += 13f + teamLbl.Width + 14f;
        }

        // Status text (Waiting 4m / Open / Snoozed / Closed)
        string statusText = conv.Status == "open"
            ? (!string.IsNullOrEmpty(conv.Waiting) && conv.Waiting != "now" ? "Waiting " + conv.Waiting : "Open")
            : conv.Status == "snoozed" ? "Snoozed" : "Closed";
        Color statusCol = conv.Status switch
        {
            "open" => BlendColor(tokens.Foreground, tokens.Warning, 0.85f),
            "closed" => tokens.Success,
            _ => tokens.TextMuted,
        };
        var statusLbl = GetText(engine, statusText, 12.5f, FontWeight.Normal, true, 120f, 1, true);
        if (curX + statusLbl.Width + 16f > x + maxW) { curX = x; rowY += lineH + 2f; }
        dc.FillCircle(new Point(curX + 4f, rowY + lineH * 0.5f), 3.2f, statusCol);
        statusLbl.Paint(dc, new Point(curX + 12f, rowY + (lineH - statusLbl.Height) * 0.5f), new Paint(statusCol));
        curX += 12f + statusLbl.Width + 10f;

        // Interactive Priority Flag Button
        string flagText = conv.Priority ? "Priority" : "Mark priority";
        var flagLbl = GetText(engine, flagText, 12.5f, FontWeight.Medium, false, 110f, 1, true);
        float flagW = 24f + flagLbl.Width + 8f;
        if (curX + flagW > x + maxW) { curX = x; rowY += lineH + 2f; }
        var flagRect = new Rect(curX, rowY, flagW, lineH);
        bool flagHovered = string.Equals(_hoveredHitKey, "priority", StringComparison.Ordinal);

        double pMix = Math.Clamp(_priorityAnimCur, 0.0, 1.0);
        if (pMix > 0.01)
        {
            Color tint = BlendColor(tokens.Background, tokens.Danger, (float)((isDark ? 0.16 : 0.11) * pMix));
            dc.FillRoundRect(new RoundRect(flagRect, 7f), tint);
        }
        else if (flagHovered)
        {
            dc.FillRoundRect(new RoundRect(flagRect, 7f), ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.08 : 0.05));
        }

        Color flagCol = conv.Priority ? tokens.Danger : (flagHovered ? tokens.Foreground : tokens.TextMuted);
        PaintMiniFlagGlyph(dc, curX + 11f, rowY + lineH * 0.5f, flagCol);
        flagLbl.Paint(dc, new Point(curX + 22f, rowY + (lineH - flagLbl.Height) * 0.5f), new Paint(flagCol));

        _priorityBtnRect = new Rect(flagRect.X - bounds.X, flagRect.Y - bounds.Y, flagRect.Width, flagRect.Height);
        _hasPriorityBtnRect = true;

        return rowY + lineH;
    }

    private void PaintCalendarWeekScreenshot(DrawingContext dc, TextEngine engine, ArcDesignTokens tokens, bool isDark, Rect r, Paint paintMuted)
    {
        if (r.Width <= 2f || r.Height <= 2f) return;

        var key = new WeekShotCacheKey((int)MathF.Round(r.Width * 10f), (int)MathF.Round(r.Height * 10f), isDark);
        if (_cachedWeekShot is null || _weekShotKey != key)
        {
            _shotCacheDc.Reset(1024);
            var local = new Rect(0f, 0f, r.Width, r.Height);
            float sx = local.Width / 320f;
            float sy = local.Height / 190f;

            // Background + macOS window bar + 3 batched window dots
            _shotCacheDc.FillRoundRect(new RoundRect(local, 10f), tokens.Surface);
            _shotCacheDc.FillRect(new Rect(0f, 0f, local.Width, 22f * sy), BlendColor(tokens.Surface, tokens.Foreground, 0.04f));
            Color dotCol = BlendColor(tokens.Surface, tokens.Foreground, 0.18f);
            Span<Point> windowDots =
            [
                new Point(10f * sx, 11f * sy),
                new Point(20f * sx, 11f * sy),
                new Point(30f * sx, 11f * sy),
            ];
            _shotCacheDc.FillCircles(windowDots, 2.8f * sx, dotCol);

            // Day headers (Mon 9 .. Fri 13)
            for (int d = 0; d < s_week46Days.Length; d++)
            {
                var dl = GetText(engine, s_week46Days[d], MathF.Max(7f, 7.5f * sx), FontWeight.Medium, false, 52f * sx, 1, true);
                dl.Paint(_shotCacheDc, new Point((34f + 56f * d + 4f) * sx, 23f * sy), paintMuted);
            }

            // Batched hour gridlines (1 DrawLines command) + labels (9:00 .. 13:00)
            Span<LineSegment> gridLines = stackalloc LineSegment[6];
            for (int h = 0; h < 6; h++)
            {
                float ly = (34f + 30f * h) * sy;
                gridLines[h] = new LineSegment(new Point(34f * sx, ly), new Point(316f * sx, ly));
                if (h < 5)
                {
                    var hl = GetText(engine, s_week46Hours[h], MathF.Max(7f, 7f * sx), FontWeight.Medium, true, 28f * sx, 1, true);
                    hl.Paint(_shotCacheDc, new Point(5f * sx, ly + 2f * sy), paintMuted);
                }
            }
            _shotCacheDc.DrawLines(gridLines, tokens.Border, s_thinStroke);

            // 10 original appointments + offset duplicate copies (1 hour later)
            Color sky = _cachedSky;
            Color violet = _cachedViolet;
            Color teal = _cachedTeal;

            for (int i = 0; i < s_week46Events.Length; i++)
            {
                var ev = s_week46Events[i];
                Color tone = ev.Tone switch { 'b' => violet, 'c' => teal, _ => sky };
                Color fillCol = BlendColor(tokens.Surface, tone, isDark ? 0.24f : 0.20f);
                Color strokeCol = BlendColor(tokens.Surface, tone, isDark ? 0.62f : 0.55f);

                float ex = (34f + 56f * ev.Day + 2f) * sx;
                float ey = (36f + 30f * ev.Start) * sy;
                float ew = 50f * sx;
                float eh = (30f * ev.Length - 4f) * sy;

                var evRr = new RoundRect(new Rect(ex, ey, ew, eh), 3f * sx);
                _shotCacheDc.FillRoundRect(evRr, fillCol);
                _shotCacheDc.StrokeRoundRect(evRr, strokeCol, s_thinStroke);

                float cy = 36f + 30f * ev.Start + 30f;
                float ch = MathF.Min(30f * ev.Length - 4f, 186f - cy);
                if (ch > 8f)
                {
                    var dupRr = new RoundRect(new Rect((34f + 56f * ev.Day + 8f) * sx, cy * sy, 44f * sx, ch * sy), 3f * sx);
                    _shotCacheDc.FillRoundRect(dupRr, ArcColor.WithOpacity(fillCol, 0.85));
                    _shotCacheDc.StrokeRoundRect(dupRr, strokeCol, s_dashedThinStroke);
                }
            }

            _cachedWeekShot = _shotCacheDc.Finish();
            _weekShotKey = key;
        }

        dc.Save();
        dc.Translate(r.X, r.Y);
        dc.DrawDisplayList(_cachedWeekShot);
        dc.Restore();
    }

    private void PaintAvatarCircle(DrawingContext dc, TextEngine engine, string id, string fullName, float cx, float cy, float size, bool isDark, float opacity)
    {
        var av = GetAvatarColors(id, fullName, isDark);
        dc.FillCircle(new Point(cx, cy), size * 0.5f, ArcColor.WithOpacity(av.Bg, opacity));
        var lbl = GetText(engine, av.Initials, MathF.Max(9f, size * 0.36f), FontWeight.SemiBold, false, size, 1, false);
        lbl.Paint(dc, new Point(cx - lbl.Width * 0.5f, cy - lbl.Height * 0.5f), new Paint(ArcColor.WithOpacity(av.Fg, opacity)));
    }

    private static void PaintMiniChannelGlyph(DrawingContext dc, bool isEmail, float cx, float cy, Color color)
    {
        if (isEmail)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 5f, cy - 3.6f, 10f, 7.2f), 1.5f), color, s_borderStroke);
            dc.DrawLine(new Point(cx - 4.2f, cy - 2.4f), new Point(cx, cy + 0.6f), color, s_borderStroke);
            dc.DrawLine(new Point(cx + 4.2f, cy - 2.4f), new Point(cx, cy + 0.6f), color, s_borderStroke);
        }
        else
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4.8f, cy - 4.2f, 9.6f, 7.2f), 3.4f), color, s_borderStroke);
            dc.DrawLine(new Point(cx - 2.5f, cy + 3.0f), new Point(cx - 4.5f, cy + 4.8f), color, s_borderStroke);
        }
    }

    private static void PaintMiniFlagGlyph(DrawingContext dc, float cx, float cy, Color color)
    {
        dc.DrawLine(new Point(cx - 3.5f, cy - 4.5f), new Point(cx - 3.5f, cy + 5f), color, s_iconStroke);
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - 3.5f, cy - 4.5f, 7.5f, 5.2f), 1.2f), color, s_borderStroke);
    }

    private static void PaintMiniLockGlyph(DrawingContext dc, float cx, float cy, Color color)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - 3.8f, cy - 0.5f, 7.6f, 5.2f), 1.2f), color, s_borderStroke);
        dc.DrawLine(new Point(cx - 2.0f, cy - 0.5f), new Point(cx - 2.0f, cy - 3.0f), color, s_borderStroke);
        dc.DrawLine(new Point(cx + 2.0f, cy - 0.5f), new Point(cx + 2.0f, cy - 3.0f), color, s_borderStroke);
        dc.DrawLine(new Point(cx - 2.0f, cy - 3.0f), new Point(cx + 2.0f, cy - 3.0f), color, s_borderStroke);
    }

    private static void PaintMiniBookGlyph(DrawingContext dc, float cx, float cy, Color color)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - 6f, cy - 5f, 6f, 10f), 1.2f), color, s_borderStroke);
        dc.StrokeRoundRect(new RoundRect(new Rect(cx, cy - 5f, 6f, 10f), 1.2f), color, s_borderStroke);
    }

    private static void PaintMiniFileGlyph(DrawingContext dc, float cx, float cy, Color color)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4.5f, cy - 5.5f, 9f, 11f), 1.5f), color, s_borderStroke);
        dc.DrawLine(new Point(cx - 2.2f, cy - 1.5f), new Point(cx + 2.2f, cy - 1.5f), color, s_borderStroke);
        dc.DrawLine(new Point(cx - 2.2f, cy + 1.5f), new Point(cx + 2.2f, cy + 1.5f), color, s_borderStroke);
    }

    // ----------------------------------------------------------------- Surface Pointer & Keyboard Input

    private void HandlePointerMove(PointerEvent e)
    {
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        string? hitKey = HitTestSurface(pt, out string cursor);
        if (!string.Equals(hitKey, _hoveredHitKey, StringComparison.Ordinal))
        {
            _hoveredHitKey = hitKey;
            _surfaceRef.Current?.SetStyleOverride("cursor", cursor);
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerLeave()
    {
        if (_hoveredHitKey is not null)
        {
            _hoveredHitKey = null;
            _surfaceRef.Current?.SetStyleOverride("cursor", "default");
            InvalidateSurfacePaint();
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        BlockFocusModality.MarkPointer();
        if (!TryToLocalPoint(e.Position, out var pt)) return;

        if (_hasPriorityBtnRect && _priorityBtnRect.Contains(pt))
        {
            TogglePriority();
            return;
        }

        if (_hasScreenshotCardRect && _screenshotCardRect.Contains(pt))
        {
            OpenLightbox();
            return;
        }

        for (int i = 0; i < _articleCardHits.Count; i++)
        {
            if (_articleCardHits[i].Bounds.Contains(pt))
            {
                var art = FindHelpArticle(_articleCardHits[i].ArticleId);
                if (art is not null)
                {
                    ShowUndoToast("Opened article: " + art.Title, null);
                    _announcement.Value = "Opened help article " + art.Title;
                }
                return;
            }
        }

        if (_openPopover is not null)
        {
            _openPopover = null;
            _slashMode = false;
            BumpHeader();
            BumpComposer();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        BlockFocusModality.MarkKeyboard();

        if (e.Key == "Escape")
        {
            e.PreventDefault();
            if (_isLightboxOpen) { CloseLightbox(); return; }
            if (_isShortcutsOpen) { SetShortcutsOpen(false); return; }
            if (_openPopover is not null) { SetOpenPopover(null); return; }
            if (_mobileQueueOpen) { SetMobileQueueOpen(false); return; }
            if (_customerDrawerOpen) { SetCustomerDrawerOpen(false); return; }
            return;
        }

        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) != 0) return;
        if (_isLightboxOpen || _isShortcutsOpen) return;

        switch (e.Key)
        {
            case "j":
            case "J":
            case "ArrowDown":
                e.PreventDefault();
                StepConversation(1);
                break;
            case "k":
            case "K":
            case "ArrowUp":
                e.PreventDefault();
                StepConversation(-1);
                break;
            case "r":
            case "R":
                if (ActiveConversation?.Status != "closed")
                {
                    e.PreventDefault();
                    SetComposerMode("reply");
                }
                break;
            case "n":
            case "N":
                if (ActiveConversation?.Status != "closed")
                {
                    e.PreventDefault();
                    SetComposerMode("note");
                }
                break;
            case "e":
            case "E":
                e.PreventDefault();
                ToggleCloseOrReopen();
                break;
            case "s":
            case "S":
                if (ActiveConversation?.Status == "open")
                {
                    e.PreventDefault();
                    SetOpenPopover("snooze");
                }
                break;
            case "a":
            case "A":
                e.PreventDefault();
                SetOpenPopover("assign");
                break;
            case "?":
                e.PreventDefault();
                SetShortcutsOpen(true);
                break;
        }
    }

    private void HandleFocus(FocusEvent e)
    {
        _surfaceFocused = true;
        InvalidateSurfacePaint();
    }

    private void HandleBlur(FocusEvent e)
    {
        _surfaceFocused = false;
        InvalidateSurfacePaint();
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        _avatarCacheInitialized = false;
        InvalidateSurfacePaint();
        BumpQueue();
        BumpHeader();
        BumpComposer();
        BumpContext();
        BumpOverlay();
        BumpToast();
    }

    private bool TryToLocalPoint(Point clientPos, out Point localPos)
    {
        if (_surfaceRef.Current is not { } surfEl)
        {
            localPos = default;
            return false;
        }
        var rect = surfEl.BoundingRect;
        if (!rect.IsFinite) rect = surfEl.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private string? HitTestSurface(Point pt, out string cursor)
    {
        if (_hasPriorityBtnRect && _priorityBtnRect.Contains(pt))
        {
            cursor = "pointer";
            return "priority";
        }
        if (_hasScreenshotCardRect && _screenshotCardRect.Contains(pt))
        {
            cursor = "zoom-in";
            return "screenshot";
        }
        for (int i = 0; i < _articleCardHits.Count; i++)
        {
            if (_articleCardHits[i].Bounds.Contains(pt))
            {
                cursor = "pointer";
                return "article:" + _articleCardHits[i].ArticleId;
            }
        }
        cursor = "default";
        return null;
    }

    // ----------------------------------------------------------------- Cached TextLayout & Color Helpers

    private void EnsureTextEngine(TextEngine engine, bool isDark)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
        if (!_avatarCacheInitialized || _avatarCacheDark != isDark)
        {
            _avatarCacheInitialized = true;
            _avatarCacheDark = isDark;
            _avatarColorCache.Clear();
            _cachedSky = ResolveToneColor("sky", isDark);
            _cachedViolet = ResolveToneColor("violet", isDark);
            _cachedTeal = ResolveToneColor("teal", isDark);
            _cachedAmber = ResolveToneColor("amber", isDark);
        }
    }

    private string GetCachedTicketNumber(int number)
    {
        if (!_ticketNumberCache.TryGetValue(number, out var s))
        {
            s = "#" + number.ToString(CultureInfo.InvariantCulture);
            _ticketNumberCache[number] = s;
        }
        return s;
    }

    private string GetCachedArticleSubtitle(int minutes)
    {
        if (!_articleSubCache.TryGetValue(minutes, out var s))
        {
            s = string.Format(CultureInfo.InvariantCulture, "Help center \u00B7 {0} min read", minutes);
            _articleSubCache[minutes] = s;
        }
        return s;
    }

    private TextLayout GetText(TextEngine engine, string text, float fontSize, FontWeight weight, bool tabular, float maxWidth, int maxLines, bool ellipsis)
    {
        int widthBucket = Math.Max(20, ((int)MathF.Ceiling(maxWidth) + 7) & ~7);
        var key = new TextCacheKey(text, (int)MathF.Round(fontSize * 10f), weight, tabular, widthBucket, maxLines, ellipsis);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 768)
        {
            _textCache.Clear();
        }
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
            MaxLines = maxLines,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, widthBucket);
        _textCache[key] = layout;
        return layout;
    }

    private AvatarColors GetAvatarColors(string id, string fullName, bool isDark)
    {
        if (_avatarColorCache.TryGetValue(id, out var c)) return c;
        double hue = ComputeDeterministicHue(fullName);
        var bg = isDark ? Oklch.ToColor(0.30, 0.075, hue) : Oklch.ToColor(0.92, 0.055, hue);
        var fg = isDark ? Oklch.ToColor(0.88, 0.08, hue) : Oklch.ToColor(0.35, 0.12, hue);
        c = new AvatarColors(bg, fg, BlockParts.InitialsOf(fullName));
        _avatarColorCache[id] = c;
        return c;
    }

    private static Color BlendColor(Color bg, Color fg, float t)
    {
        float k = Math.Clamp(t, 0f, 1f);
        float inv = 1f - k;
        return new Color(
            bg.R * inv + fg.R * k,
            bg.G * inv + fg.G * k,
            bg.B * inv + fg.B * k,
            bg.A * inv + fg.A * k);
    }

    private static Color ResolveToneColor(string tone, bool isDark)
    {
        double l = isDark ? 0.72 : 0.54;
        double c = isDark ? 0.14 : 0.15;
        double h = tone switch
        {
            "teal" => 178.0,
            "violet" => 285.0,
            "sky" => 232.0,
            "amber" => 72.0,
            _ => 240.0,
        };
        return Oklch.ToColor(l, c, h);
    }

    private static double ComputeDeterministicHue(string input)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < input.Length; i++)
        {
            hash ^= char.ToLowerInvariant(input[i]);
            hash *= 16777619u;
        }
        return hash % 360u;
    }

    // ----------------------------------------------------------------- Query & SLA Helpers

    private DraftState GetDraft(string conversationId)
    {
        if (!_drafts.TryGetValue(conversationId, out var d))
        {
            d = new DraftState();
            _drafts[conversationId] = d;
        }
        return d;
    }

    private SupportAgent? FindAgent(string id)
    {
        for (int i = 0; i < _agents.Count; i++)
            if (string.Equals(_agents[i].Id, id, StringComparison.Ordinal)) return _agents[i];
        return null;
    }

    private SupportTicket? FindConversation(string id)
    {
        for (int i = 0; i < _conversations.Count; i++)
            if (string.Equals(_conversations[i].Id, id, StringComparison.Ordinal)) return _conversations[i];
        return null;
    }

    private int FindConversationIndex(string id)
    {
        for (int i = 0; i < _conversations.Count; i++)
            if (string.Equals(_conversations[i].Id, id, StringComparison.Ordinal)) return i;
        return -1;
    }

    private SupportCustomer? FindCustomer(string id)
    {
        for (int i = 0; i < _customers.Count; i++)
            if (string.Equals(_customers[i].Id, id, StringComparison.Ordinal)) return _customers[i];
        return null;
    }

    private int FindCustomerIndex(string id)
    {
        for (int i = 0; i < _customers.Count; i++)
            if (string.Equals(_customers[i].Id, id, StringComparison.Ordinal)) return i;
        return -1;
    }

    private static SupportQueueTeam? FindTeam(string id)
    {
        for (int i = 0; i < DefaultTeams.Count; i++)
            if (string.Equals(DefaultTeams[i].Id, id, StringComparison.Ordinal)) return DefaultTeams[i];
        return null;
    }

    private static SupportHelpArticle? FindHelpArticle(string id)
    {
        for (int i = 0; i < DefaultHelpArticles.Count; i++)
            if (string.Equals(DefaultHelpArticles[i].Id, id, StringComparison.Ordinal)) return DefaultHelpArticles[i];
        return null;
    }

    private string ResolveAgentDisplayName(string? agentId)
    {
        if (string.IsNullOrEmpty(agentId)) return "Agent";
        if (string.Equals(agentId, CurrentAgentId, StringComparison.Ordinal)) return "You";
        return FindAgent(agentId)?.Name ?? agentId;
    }

    private static string FirstNameOf(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "there";
        int sp = fullName.IndexOf(' ');
        return sp > 0 ? fullName[..sp] : fullName;
    }

    private bool MatchesNav(SupportTicket? conv, string navId)
    {
        if (conv is null) return false;
        return navId switch
        {
            "inbox" => conv.Status == "open" && string.Equals(conv.Assignee, CurrentAgentId, StringComparison.Ordinal),
            "mentions" => conv.Mention && conv.Status != "closed",
            "unassigned" => conv.Status == "open" && conv.Assignee is null,
            "all" => conv.Status == "open",
            "snoozed" => conv.Status == "snoozed",
            "closed" => conv.Status == "closed",
            _ => conv.Status == "open" && string.Equals("team-" + conv.Team, navId, StringComparison.Ordinal),
        };
    }

    private int CountNav(string navId)
    {
        int n = 0;
        for (int i = 0; i < _conversations.Count; i++)
        {
            if (MatchesNav(_conversations[i], navId)) n++;
        }
        return n;
    }

    private List<SupportTicket> GetFilteredConversations(string navId)
    {
        var list = new List<SupportTicket>();
        for (int i = 0; i < _conversations.Count; i++)
        {
            if (MatchesNav(_conversations[i], navId)) list.Add(_conversations[i]);
        }
        return list;
    }

    private List<SupportTicket> GetWaitingQueueTickets()
    {
        var rows = new List<(SupportTicket Ticket, int LeftMinutes)>();
        for (int i = 0; i < _conversations.Count; i++)
        {
            var c = _conversations[i];
            if (c.Status == "open" && !string.IsNullOrEmpty(c.Waiting)
                && (c.Assignee is null || string.Equals(c.Assignee, CurrentAgentId, StringComparison.Ordinal)))
            {
                rows.Add((c, ComputeSlaDue(c).LeftMinutes));
            }
        }
        rows.Sort(static (a, b) => a.LeftMinutes.CompareTo(b.LeftMinutes));
        var result = new List<SupportTicket>(rows.Count);
        for (int i = 0; i < rows.Count; i++) result.Add(rows[i].Ticket);
        return result;
    }

    private static SlaDue ComputeSlaDue(SupportTicket conv)
    {
        int sla = conv.Channel == "chat" ? 15 : 240;
        int waited = ParseWaitingMinutes(conv.Waiting);
        int left = sla - waited;
        string text = left > 0
            ? FormatDurationShort(left) + " left"
            : left == 0
                ? "Due now"
                : FormatDurationShort(-left) + " late";
        string state = left <= 0 ? "late" : left <= sla / 4 ? "soon" : "ok";
        return new SlaDue(left, text, state);
    }

    private static int ParseWaitingMinutes(string waiting)
    {
        if (string.IsNullOrWhiteSpace(waiting) || waiting.Length < 2) return 0;
        char unit = waiting[^1];
        if (!int.TryParse(waiting.AsSpan(0, waiting.Length - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int num))
            return 0;
        return unit switch
        {
            'd' => num * 1440,
            'h' => num * 60,
            _ => num,
        };
    }

    private static string FormatDurationShort(int minutes)
    {
        if (minutes < 60) return minutes.ToString(CultureInfo.InvariantCulture) + "m";
        int hrs = (int)Math.Round(minutes / 60.0);
        return hrs.ToString(CultureInfo.InvariantCulture) + "h";
    }

    private static string GetNavTitle(string navId) => navId switch
    {
        "inbox" => "Your inbox",
        "mentions" => "Mentions",
        "unassigned" => "Unassigned",
        "all" => "All open",
        "snoozed" => "Snoozed",
        "closed" => "Closed",
        "team-scheduling" => "Scheduling",
        "team-billing" => "Billing",
        "team-messaging" => "Messaging",
        _ => "Inbox",
    };

    private string NextClockTime()
    {
        int m = _clockMinutes++;
        int hr = 16 + m / 60;
        int min = m % 60;
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", hr, min);
    }

    private string NextItemId() => "n" + (_itemSeq++).ToString(CultureInfo.InvariantCulture);

    // ----------------------------------------------------------------- Isolated Leaf Components

    /// <summary>Left workspace sidebar leaf: workspace switcher, queue folders, Waiting on you / filtered list, Teams, and agent footer.</summary>
    private sealed partial class QueueLeaf : Component
    {
        public SupportConversation Owner { get; set; } = null!;
        public State<int> QueueVersion { get; set; } = null!;
        public State<string> InboxCountText { get; set; } = null!;
        public State<string> MentionsCountText { get; set; } = null!;
        public State<string> UnassignedCountText { get; set; } = null!;
        public State<string> AllOpenCountText { get; set; } = null!;
        public State<string> SnoozedCountText { get; set; } = null!;
        public State<string> SchedulingCountText { get; set; } = null!;
        public State<string> BillingCountText { get; set; } = null!;
        public State<string> MessagingCountText { get; set; } = null!;

        protected override Node Build()
        {
            _ = QueueVersion.Value;
            var o = Owner;
            var content = o.BuildSidebarContent(
                InboxCountText, MentionsCountText, UnassignedCountText, AllOpenCountText, SnoozedCountText,
                SchedulingCountText, BillingCountText, MessagingCountText);

            var aside = new Div
            {
                Class = "hidden @[820px]:flex! w-[252px] shrink-0 flex-col border-r border-border bg-surface min-w-0 min-h-0 overflow-hidden",
                Children = content,
            };
            aside.Attributes["data-slot"] = "arc-support-sidebar";
            return aside;
        }
    }

    private NodeList BuildSidebarContent(
        State<string>? inboxCount = null,
        State<string>? mentionsCount = null,
        State<string>? unassignedCount = null,
        State<string>? allOpenCount = null,
        State<string>? snoozedCount = null,
        State<string>? schedCount = null,
        State<string>? billingCount = null,
        State<string>? msgCount = null)
    {
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        bool isSupportWs = _workspaceId == "support";
        string wsTitle = isSupportWs ? Workspace : Workspace + " success";
        string wsDetail = isSupportWs ? "Support \u00B7 14 teammates" : "Onboarding \u00B7 5 teammates";
        Color wsTone = ResolveToneColor(isSupportWs ? "teal" : "amber", isDark);

        var wsMark = new Div
        {
            Class = "flex size-7 shrink-0 items-center justify-center rounded-[8px] font-semibold text-xs",
            Style = "background: " + Oklch.ToCssHex(ArcColor.WithOpacity(wsTone, isDark ? 0.24 : 0.16)) + "; color: " + Oklch.ToCssHex(wsTone),
            Children = [new UIText(Workspace.Length > 0 ? Workspace[..1].ToUpperInvariant() : "K")],
        };

        var wsBtn = new UIButton
        {
            Class = "flex w-full items-center gap-2.5 rounded-[9px] px-2 py-1.5 text-left hover:bg-surface-muted/70 cursor-pointer outline-none",
            OnClick = _ => ToggleWorkspace(),
            Children =
            [
                wsMark,
                new Div
                {
                    Class = "flex flex-1 min-w-0 flex-col",
                    Children =
                    [
                        new Span { Class = "text-[13px] font-semibold text-foreground truncate leading-tight", Children = [new UIText(wsTitle)] },
                        new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(wsDetail)] },
                    ],
                },
                BlockParts.Glyph(ArcIcons.ChevronsUpDown, "size-3.5 text-muted shrink-0"),
            ],
        };
        wsBtn.Attributes["type"] = "button";
        wsBtn.Attributes["data-slot"] = "arc-support-workspace-btn";

        var header = new Div
        {
            Class = "px-2.5 py-2.5 border-b border-border-subtle shrink-0",
            Children = [wsBtn],
        };

        // 6 Folder Nav items
        var navItems = new Div
        {
            Class = "flex flex-col gap-0.5 px-2 py-2 shrink-0",
            Children =
            [
                BuildNavRow("inbox", "Your inbox", ArcIcons.Inbox, inboxCount is not null ? UIText.Bind(() => inboxCount.Value) : new UIText(_inboxCountText.Peek())),
                BuildNavRow("mentions", "Mentions", ArcIcons.AtSign, mentionsCount is not null ? UIText.Bind(() => mentionsCount.Value) : new UIText(_mentionsCountText.Peek())),
                BuildNavRow("unassigned", "Unassigned", ArcIcons.Circle, unassignedCount is not null ? UIText.Bind(() => unassignedCount.Value) : new UIText(_unassignedCountText.Peek())),
                BuildNavRow("all", "All open", ArcIcons.MessageSquare, allOpenCount is not null ? UIText.Bind(() => allOpenCount.Value) : new UIText(_allOpenCountText.Peek())),
                BuildNavRow("snoozed", "Snoozed", ArcIcons.Clock3, snoozedCount is not null ? UIText.Bind(() => snoozedCount.Value) : new UIText(_snoozedCountText.Peek())),
                BuildNavRow("closed", "Closed", ArcIcons.CircleCheck, null),
            ],
        };

        // Queue list: shows official SLA-sorted "Waiting on you" when in inbox, or active folder conversations otherwise
        bool showWaiting = _activeNavId == "inbox";
        string queueHeading = showWaiting ? "Waiting on you" : GetNavTitle(_activeNavId);
        var queueList = showWaiting ? GetWaitingQueueTickets() : GetFilteredConversations(_activeNavId);

        var rowNodes = new NodeList();
        if (queueList.Count == 0)
        {
            rowNodes.Add(new Div
            {
                Class = "px-2.5 py-2 text-[12px] text-muted",
                Children = [new UIText(showWaiting ? "Nobody is waiting on a reply" : "No conversations in this queue")],
            });
        }
        else
        {
            for (int i = 0; i < queueList.Count; i++)
            {
                var conv = queueList[i];
                var cust = FindCustomer(conv.CustomerId);
                if (cust is null) continue;
                string cid = conv.Id;
                bool selected = string.Equals(cid, _activeConversationId, StringComparison.Ordinal);

                string badgeText;
                string badgeClass;
                if (conv.Status == "open" && !string.IsNullOrEmpty(conv.Waiting))
                {
                    var due = ComputeSlaDue(conv);
                    badgeText = due.Text;
                    badgeClass = due.State switch
                    {
                        "late" => "text-danger",
                        "soon" => "text-warning",
                        _ => "text-muted",
                    };
                }
                else
                {
                    badgeText = conv.Status == "snoozed" ? "Snoozed" : conv.Status == "closed" ? "Closed" : "Open";
                    badgeClass = conv.Status == "closed" ? "text-success" : "text-muted";
                }

                var rowBtn = new UIButton
                {
                    Class = selected
                        ? "flex w-full items-center gap-2.5 rounded-[8px] bg-surface-muted px-2 py-1.5 text-left text-foreground cursor-pointer outline-none"
                        : "flex w-full items-center gap-2.5 rounded-[8px] px-2 py-1.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                    OnClick = _ => SelectConversation(cid),
                    Children =
                    [
                        new Avatar { Name = cust.Name, Size = ControlSize.Small, Class = "size-5 text-[9px] shrink-0" },
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span
                                {
                                    Class = conv.Unread
                                        ? "text-[12.5px] font-semibold text-foreground truncate leading-tight"
                                        : "text-[12.5px] font-normal truncate leading-tight",
                                    Children = [new UIText(cust.Name)],
                                },
                                new Span
                                {
                                    Class = "text-[11.5px] text-muted truncate leading-tight",
                                    Children = [new UIText(conv.Subject)],
                                },
                            ],
                        },
                        new Span
                        {
                            Class = BlockParts.Cn("shrink-0 self-start mt-0.5 text-[11px] tabular-nums", badgeClass),
                            Children = [new UIText(badgeText)],
                        },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["data-slot"] = "arc-support-queue-row";
                rowBtn.Attributes["data-conversation-id"] = cid;
                if (selected) rowBtn.Attributes["aria-current"] = "true";
                rowNodes.Add(rowBtn);
            }
        }

        // Teams section
        var teamNodes = new NodeList();
        for (int i = 0; i < DefaultTeams.Count; i++)
        {
            var t = DefaultTeams[i];
            string navId = "team-" + t.Id;
            bool active = string.Equals(_activeNavId, navId, StringComparison.Ordinal);
            Color toneCol = ResolveToneColor(t.Tone, isDark);
            SvgDocument icon = t.Id switch
            {
                "scheduling" => ArcIcons.Calendar,
                "billing" => ArcIcons.CreditCard,
                _ => ArcIcons.MessageSquare,
            };
            Node countNode = t.Id switch
            {
                "scheduling" => schedCount is not null ? UIText.Bind(() => schedCount.Value) : new UIText(_schedulingCountText.Peek()),
                "billing" => billingCount is not null ? UIText.Bind(() => billingCount.Value) : new UIText(_billingCountText.Peek()),
                _ => msgCount is not null ? UIText.Bind(() => msgCount.Value) : new UIText(_messagingCountText.Peek()),
            };

            var iconWrap = new Span
            {
                Class = "flex size-4 shrink-0 items-center justify-center",
                Style = "color: " + Oklch.ToCssHex(toneCol),
                Children = [BlockParts.Glyph(icon, "size-3.5")],
            };

            var tBtn = new UIButton
            {
                Class = active
                    ? "flex w-full items-center gap-2.5 rounded-[8px] bg-surface-muted px-2.5 py-1.5 text-left text-[13px] font-medium text-foreground cursor-pointer outline-none"
                    : "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left text-[13px] text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => SelectNav(navId),
                Children =
                [
                    iconWrap,
                    new Span { Class = "flex-1 truncate", Children = [new UIText(t.Label)] },
                    new Span { Class = "text-[11px] text-muted tabular-nums", Children = [countNode] },
                ],
            };
            tBtn.Attributes["type"] = "button";
            tBtn.Attributes["data-slot"] = "arc-support-team-btn";
            if (active) tBtn.Attributes["aria-current"] = "page";
            teamNodes.Add(tBtn);
        }

        var middleScroll = new Div
        {
            Class = "flex-1 min-h-0 overflow-y-auto px-2 pb-3 flex flex-col gap-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5 pt-1 border-t border-border-subtle",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 px-2.5 py-1.5 text-[11px] font-medium text-muted",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Timer, "size-3"),
                                new Span { Children = [new UIText(queueHeading)] },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = rowNodes },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-0.5 pt-1 border-t border-border-subtle",
                    Children =
                    [
                        new Div
                        {
                            Class = "px-2.5 py-1.5 text-[11px] font-medium text-muted",
                            Children = [new UIText("Teams")],
                        },
                        new Div { Class = "flex flex-col gap-0.5", Children = teamNodes },
                    ],
                },
            ],
        };

        // Agent account footer (Jordan Reyes + Available/Away + Keyboard shortcuts)
        var currentAgent = FindAgent(CurrentAgentId) ?? DefaultAgents[0];
        var statusBtn = new UIButton
        {
            Class = "flex flex-1 min-w-0 items-center gap-2 rounded-[8px] px-1.5 py-1 text-left hover:bg-surface-muted/70 cursor-pointer outline-none",
            OnClick = _ => ToggleAgentAway(),
            Children =
            [
                new Avatar
                {
                    Name = currentAgent.Name,
                    Size = ControlSize.Small,
                    Status = _isAgentAway ? PresenceStatus.Away : PresenceStatus.Online,
                    Class = "size-7 text-[10px] shrink-0",
                },
                new Div
                {
                    Class = "flex flex-1 min-w-0 flex-col",
                    Children =
                    [
                        new Span { Class = "text-[12.5px] font-medium text-foreground truncate leading-tight", Children = [new UIText(currentAgent.Name)] },
                        new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(_isAgentAway ? "Away" : "Available")] },
                    ],
                },
            ],
        };
        statusBtn.Attributes["type"] = "button";
        statusBtn.Attributes["data-slot"] = "arc-support-agent-status-btn";

        var keysBtn = new UIButton
        {
            Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
            AriaLabel = "Keyboard shortcuts",
            OnClick = _ => SetShortcutsOpen(true),
            Children = [BlockParts.Glyph(ArcIcons.Keyboard, "size-3.5")],
        };
        keysBtn.Attributes["type"] = "button";
        keysBtn.Attributes["data-slot"] = "arc-support-shortcuts-btn";

        var footer = new Div
        {
            Class = "flex items-center gap-1.5 border-t border-border-subtle px-2.5 py-2 shrink-0",
            Children = [statusBtn, keysBtn],
        };

        return [header, navItems, middleScroll, footer];
    }

    private UIButton BuildNavRow(string navId, string label, SvgDocument icon, Node? countNode)
    {
        bool active = string.Equals(_activeNavId, navId, StringComparison.Ordinal);
        var children = new NodeList
        {
            BlockParts.Glyph(icon, "size-3.5 shrink-0"),
            new Span { Class = "flex-1 truncate text-[13px]", Children = [new UIText(label)] },
        };
        if (countNode is not null)
        {
            children.Add(new Span
            {
                Class = "text-[11px] text-muted tabular-nums",
                Children = [countNode],
            });
        }

        var btn = new UIButton
        {
            Class = active
                ? "flex w-full items-center gap-2.5 rounded-[8px] bg-surface-muted px-2.5 py-1.5 text-left font-medium text-foreground cursor-pointer outline-none"
                : "flex w-full items-center gap-2.5 rounded-[8px] px-2.5 py-1.5 text-left text-secondary hover:bg-surface-muted/70 hover:text-foreground cursor-pointer outline-none",
            OnClick = _ => SelectNav(navId),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = "arc-support-nav-btn";
        btn.Attributes["data-nav-id"] = navId;
        if (active) btn.Attributes["aria-current"] = "page";
        return btn;
    }

    /// <summary>Center top header bar leaf: customer title, stepper, assignee menu, snooze menu, close/reopen button.</summary>
    private sealed partial class HeaderLeaf : Component
    {
        public SupportConversation Owner { get; set; } = null!;
        public State<int> HeaderVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = HeaderVersion.Value;
            var o = Owner;
            var conv = o.ActiveConversation;
            var cust = o.ActiveCustomer;
            var filtered = o.GetFilteredConversations(o._activeNavId);
            int curIdx = -1;
            for (int i = 0; i < filtered.Count; i++)
            {
                if (string.Equals(filtered[i].Id, o._activeConversationId, StringComparison.Ordinal))
                {
                    curIdx = i;
                    break;
                }
            }

            // Narrow queue drawer trigger (wrapped in @[820px]:hidden block to avoid competing inline-flex display)
            var queueBtn = new UIButton
            {
                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                AriaLabel = "Open queue",
                OnClick = _ => o.SetMobileQueueOpen(!o._mobileQueueOpen),
                Children = [BlockParts.Glyph(ArcIcons.PanelLeft, "size-4")],
            };
            queueBtn.Attributes["type"] = "button";
            queueBtn.Attributes["data-slot"] = "arc-support-mobile-queue-btn";

            var titleGroup = new Div
            {
                Class = "flex flex-1 items-center gap-2 min-w-0 overflow-hidden",
                Children =
                [
                    new Div { Class = "@[820px]:hidden! shrink-0", Children = [queueBtn] },
                    new Div
                    {
                        Class = "flex items-baseline gap-2 min-w-0 overflow-hidden",
                        Children =
                        [
                            new Span { Class = "text-[14px] font-semibold text-foreground truncate", Children = [new UIText(cust?.Name ?? "Conversation")] },
                            new Span { Class = "hidden @[620px]:inline! text-[12.5px] text-muted truncate", Children = [new UIText(cust?.Company ?? "")] },
                        ],
                    },
                ],
            };

            var rightChildren = new NodeList();
            if (conv is not null)
            {
                bool prevDisabled = curIdx <= 0;
                bool nextDisabled = filtered.Count == 0 || curIdx == filtered.Count - 1;

                var prevBtn = new UIButton
                {
                    Class = prevDisabled
                        ? "inline-flex size-7 items-center justify-center rounded-[7px] text-muted opacity-35"
                        : "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    Disabled = prevDisabled,
                    AriaLabel = "Previous conversation",
                    OnClick = _ => o.StepConversation(-1),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronUp, "size-4")],
                };
                prevBtn.Attributes["type"] = "button";
                prevBtn.Attributes["data-slot"] = "arc-support-prev-btn";

                var nextBtn = new UIButton
                {
                    Class = nextDisabled
                        ? "inline-flex size-7 items-center justify-center rounded-[7px] text-muted opacity-35"
                        : "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    Disabled = nextDisabled,
                    AriaLabel = "Next conversation",
                    OnClick = _ => o.StepConversation(1),
                    Children = [BlockParts.Glyph(ArcIcons.ChevronDown, "size-4")],
                };
                nextBtn.Attributes["type"] = "button";
                nextBtn.Attributes["data-slot"] = "arc-support-next-btn";

                rightChildren.Add(new Div { Class = "hidden @[560px]:flex! items-center gap-0.5 mr-1 shrink-0", Children = [prevBtn, nextBtn] });

                // Assignee button + popover
                var assignee = conv.Assignee is not null ? o.FindAgent(conv.Assignee) : null;
                string assignLabel = assignee is null
                    ? "Assign"
                    : string.Equals(assignee.Id, o.CurrentAgentId, StringComparison.Ordinal)
                        ? "You"
                        : FirstNameOf(assignee.Name);
                bool assignOpen = o._openPopover == "assign";

                var assignTrigger = new UIButton
                {
                    Class = assignOpen
                        ? "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] bg-surface-muted px-2 text-[12.5px] text-foreground cursor-pointer outline-none"
                        : "inline-flex h-8 shrink-0 items-center gap-1.5 rounded-[8px] px-2 text-[12.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                    AriaLabel = "Assignee: " + assignLabel,
                    OnClick = _ => o.SetOpenPopover("assign"),
                    Children =
                    [
                        assignee is not null
                            ? new Avatar { Name = assignee.Name, Size = ControlSize.Small, Class = "size-[18px] text-[8px] shrink-0" }
                            : BlockParts.Glyph(ArcIcons.User, "size-3.5 shrink-0"),
                        new Span { Class = "hidden @[500px]:inline! font-medium", Children = [new UIText(assignLabel)] },
                        BlockParts.Glyph(ArcIcons.ChevronDown, "hidden @[500px]:inline! size-3 text-muted"),
                    ],
                };
                assignTrigger.Attributes["type"] = "button";
                assignTrigger.Attributes["data-slot"] = "arc-support-assign-btn";

                var assignWrapChildren = new NodeList { assignTrigger };
                if (assignOpen)
                {
                    var menuRows = new NodeList();
                    for (int i = 0; i < o._agents.Count; i++)
                    {
                        var ag = o._agents[i];
                        string agId = ag.Id;
                        bool isCur = string.Equals(conv.Assignee, agId, StringComparison.Ordinal);
                        string label = string.Equals(agId, o.CurrentAgentId, StringComparison.Ordinal) ? ag.Name + " (you)" : ag.Name;
                        var mBtn = new UIButton
                        {
                            Class = "flex w-full items-center gap-2.5 rounded-[7px] px-2 py-1.5 text-left text-[12.5px] text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                            OnClick = _ => o.AssignTo(agId),
                            Children =
                            [
                                new Avatar { Name = ag.Name, Size = ControlSize.Small, Class = "size-5 text-[9px] shrink-0" },
                                new Span { Class = "flex-1 truncate", Children = [new UIText(label)] },
                                isCur ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-accent shrink-0") : new Span(),
                            ],
                        };
                        mBtn.Attributes["type"] = "button";
                        mBtn.Attributes["data-slot"] = "arc-support-assign-option";
                        menuRows.Add(mBtn);
                    }

                    bool isUnassigned = conv.Assignee is null;
                    var unBtn = new UIButton
                    {
                        Class = "mt-1 pt-1.5 border-t border-border-subtle flex w-full items-center gap-2.5 rounded-[7px] px-2 py-1.5 text-left text-[12.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                        OnClick = _ => o.AssignTo(null),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Circle, "size-3.5 text-muted shrink-0"),
                            new Span { Class = "flex-1 truncate", Children = [new UIText("Unassigned")] },
                            isUnassigned ? BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-accent shrink-0") : new Span(),
                        ],
                    };
                    unBtn.Attributes["type"] = "button";
                    unBtn.Attributes["data-slot"] = "arc-support-assign-option";
                    menuRows.Add(unBtn);

                    var menu = new Div
                    {
                        Class = "absolute right-0 top-[38px] z-30 w-[228px] rounded-[12px] border border-border bg-surface-raised p-1.5 shadow-floating flex flex-col gap-0.5",
                        Children = menuRows,
                    };
                    menu.Attributes["data-slot"] = "arc-support-assign-menu";
                    assignWrapChildren.Add(menu);
                }
                rightChildren.Add(new Div { Class = "relative", Children = assignWrapChildren });

                // Snooze button + popover
                bool snoozeDisabled = conv.Status != "open";
                bool snoozeOpen = o._openPopover == "snooze";
                var snoozeTrigger = new UIButton
                {
                    Class = snoozeDisabled
                        ? "inline-flex h-8 items-center gap-1.5 rounded-[8px] px-2.5 text-[12.5px] text-muted opacity-40"
                        : snoozeOpen
                            ? "inline-flex h-8 items-center gap-1.5 rounded-[8px] bg-surface-muted px-2.5 text-[12.5px] text-foreground cursor-pointer outline-none"
                            : "inline-flex h-8 items-center gap-1.5 rounded-[8px] px-2.5 text-[12.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                    Disabled = snoozeDisabled,
                    AriaLabel = "Snooze",
                    OnClick = _ => o.SetOpenPopover("snooze"),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Clock3, "size-3.5 shrink-0"),
                        new Span { Class = "hidden @[500px]:inline!", Children = [new UIText("Snooze")] },
                    ],
                };
                snoozeTrigger.Attributes["type"] = "button";
                snoozeTrigger.Attributes["data-slot"] = "arc-support-snooze-btn";

                var snoozeWrapChildren = new NodeList { snoozeTrigger };
                if (snoozeOpen && !snoozeDisabled)
                {
                    var snoozeRows = new NodeList();
                    for (int i = 0; i < s_snoozePresets.Length; i++)
                    {
                        string preset = s_snoozePresets[i];
                        var pBtn = new UIButton
                        {
                            Class = "flex w-full items-center rounded-[7px] px-2.5 py-1.5 text-left text-[12.5px] text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                            OnClick = _ => o.SetStatus("snoozed", preset),
                            Children = [new UIText(preset)],
                        };
                        pBtn.Attributes["type"] = "button";
                        pBtn.Attributes["data-slot"] = "arc-support-snooze-option";
                        snoozeRows.Add(pBtn);
                    }
                    var menu = new Div
                    {
                        Class = "absolute right-0 top-[38px] z-30 w-[204px] rounded-[12px] border border-border bg-surface-raised p-1.5 shadow-floating flex flex-col gap-0.5",
                        Children = snoozeRows,
                    };
                    menu.Attributes["data-slot"] = "arc-support-snooze-menu";
                    snoozeWrapChildren.Add(menu);
                }
                rightChildren.Add(new Div { Class = "relative", Children = snoozeWrapChildren });

                // Close / Reopen button
                bool isClosed = conv.Status == "closed";
                var resolveBtn = new UIButton
                {
                    Class = isClosed
                        ? "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-border bg-surface-raised px-3 text-[12.5px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none"
                        : "inline-flex h-8 items-center gap-1.5 rounded-[8px] bg-foreground px-3 text-[12.5px] font-medium text-background hover:opacity-90 cursor-pointer outline-none",
                    AriaLabel = isClosed ? "Reopen" : "Close conversation",
                    OnClick = _ => o.ToggleCloseOrReopen(),
                    Children =
                    [
                        BlockParts.Glyph(isClosed ? ArcIcons.RotateCcw : ArcIcons.Check, "size-3.5 shrink-0"),
                        new Span { Children = [new UIText(isClosed ? "Reopen" : "Close")] },
                    ],
                };
                resolveBtn.Attributes["type"] = "button";
                resolveBtn.Attributes["data-slot"] = "arc-support-resolve-btn";
                rightChildren.Add(resolveBtn);
            }

            // Right drawer toggle on narrow / medium containers (< 1060px, wrapped in @[1060px]:hidden block)
            var custBtn = new UIButton
            {
                Class = "inline-flex size-8 shrink-0 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                AriaLabel = "Customer details",
                OnClick = _ => o.SetCustomerDrawerOpen(!o._customerDrawerOpen),
                Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-4")],
            };
            custBtn.Attributes["type"] = "button";
            custBtn.Attributes["data-slot"] = "arc-support-customer-drawer-btn";
            rightChildren.Add(new Div { Class = "@[1060px]:hidden! shrink-0", Children = [custBtn] });

            var bar = new Div
            {
                Class = "flex h-[52px] shrink-0 items-center justify-between gap-2 border-b border-border-subtle bg-surface px-3 @[820px]:px-5! min-w-0",
                Children =
                [
                    titleGroup,
                    new Div { Class = "flex items-center gap-1 shrink-0", Children = rightChildren },
                ],
            };
            bar.Attributes["data-slot"] = "arc-support-header";
            return bar;
        }
    }

    /// <summary>Reply / Internal Note composer leaf with saved replies macro picker, help article picker, attachments, and closed/snoozed banners.</summary>
    private sealed partial class ComposerLeaf : Component
    {
        public SupportConversation Owner { get; set; } = null!;
        public State<int> ComposerVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = ComposerVersion.Value;
            var o = Owner;
            var conv = o.ActiveConversation;
            var cust = o.ActiveCustomer;

            if (conv is null || cust is null)
            {
                return new Div { Class = "shrink-0" };
            }

            string first = FirstNameOf(cust.Name);

            // Closed conversation notice bar
            if (conv.Status == "closed")
            {
                var filtered = o.GetFilteredConversations(o._activeNavId);
                var noticeRight = new NodeList();
                if (filtered.Count > 0 && !string.Equals(filtered[0].Id, conv.Id, StringComparison.Ordinal))
                {
                    var nextConvBtn = new UIButton
                    {
                        Class = "inline-flex h-7 items-center rounded-[7px] px-2.5 text-[12px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                        OnClick = _ => o.SelectConversation(filtered[0].Id),
                        Children = [new UIText("Next conversation")],
                    };
                    nextConvBtn.Attributes["type"] = "button";
                    noticeRight.Add(nextConvBtn);
                }

                var reopenBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-[12px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => o.ToggleCloseOrReopen(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.RotateCcw, "size-3"),
                        new UIText("Reopen"),
                    ],
                };
                reopenBtn.Attributes["type"] = "button";
                reopenBtn.Attributes["data-slot"] = "arc-support-notice-reopen";
                noticeRight.Add(reopenBtn);

                var notice = new Div
                {
                    Class = "flex flex-wrap items-center gap-2 rounded-[14px] border border-border bg-surface-raised px-3.5 py-2.5",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.CircleCheck, "size-4 text-success shrink-0"),
                        new Span
                        {
                            Class = "flex-1 min-w-[160px] text-[12.5px] text-secondary",
                            Children = [new UIText("This conversation is closed. " + first + " can reply to reopen it.")],
                        },
                        new Div { Class = "flex items-center gap-1.5 shrink-0", Children = noticeRight },
                    ],
                };
                notice.Attributes["data-slot"] = "arc-support-closed-notice";

                return new Div
                {
                    Class = "shrink-0 w-full max-w-[784px] mx-auto px-3 @[820px]:px-8! pt-1 pb-4 min-w-0",
                    Children = [notice],
                };
            }

            bool isNote = o._composerMode == "note";
            var draft = o.GetDraft(conv.Id);
            bool canSend = !string.IsNullOrWhiteSpace(draft.Text) || draft.Files.Count > 0 || draft.ArticleId is not null;

            var cardChildren = new NodeList();

            // Snoozed banner
            if (conv.Status == "snoozed")
            {
                string untilStr = string.Equals(conv.SnoozedUntil, "Until they reply", StringComparison.Ordinal)
                    ? "they reply"
                    : (conv.SnoozedUntil ?? "later");
                var unsnoozeBtn = new UIButton
                {
                    Class = "ml-auto inline-flex h-6 items-center rounded-[6px] px-2 text-[12px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => o.SetStatus("open"),
                    Children = [new UIText("Unsnooze")],
                };
                unsnoozeBtn.Attributes["type"] = "button";
                unsnoozeBtn.Attributes["data-slot"] = "arc-support-unsnooze-btn";

                cardChildren.Add(new Div
                {
                    Class = "flex items-center gap-2 border-b border-border-subtle px-3.5 py-1.5 text-[12px] text-secondary",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Clock3, "size-3.5 shrink-0"),
                        new Span { Class = "truncate", Children = [new UIText("Snoozed until " + untilStr + ". Replying wakes it up.")] },
                        unsnoozeBtn,
                    ],
                });
            }

            // Composer Top: Reply / Note SegmentedControl + recipient label
            Node recipientNode = isNote
                ? new Div
                {
                    Class = "inline-flex items-center gap-1.5 min-w-0 ml-auto text-[12px] text-muted",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Lock, "size-3 shrink-0"),
                        new Span { Class = "truncate", Children = [new UIText("Only your team sees notes")] },
                    ],
                }
                : conv.Channel == "email"
                    ? new Div
                    {
                        Class = "inline-flex items-center gap-1.5 min-w-0 ml-auto text-[12px] text-muted",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Mail, "size-3 shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText("To " + cust.Email)] },
                        ],
                    }
                    : new Div
                    {
                        Class = "inline-flex items-center gap-1.5 min-w-0 ml-auto text-[12px] text-muted",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.MessageCircle, "size-3 shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText("To " + first + " in the messenger")] },
                        ],
                    };

            cardChildren.Add(new Div
            {
                Class = "flex items-center gap-2 px-2.5 pt-2",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_composerModeOptions,
                        Value = o._composerMode,
                        ValueChanged = v => o.SetComposerMode(v),
                        Size = ControlSize.Small,
                    },
                    recipientNode,
                ],
            });

            // TextArea input
            var editor = new UITextArea
            {
                Value = draft.Text,
                Placeholder = isNote ? "Write a note for your team" : "Reply to " + first + ", or type / for saved replies",
                Class = "block w-full bg-transparent border-0 px-3.5 pt-2.5 pb-1 text-[13px] leading-relaxed text-foreground placeholder:text-muted outline-none resize-none",
                Style = "min-height: 54px; max-height: 132px;",
                OnInput = e => o.SetDraftText(e.Value),
                OnKeyDown = e =>
                {
                    if (e.Key == "Enter" && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
                    {
                        e.PreventDefault();
                        o.SendCurrentDraft((e.Modifiers & KeyModifiers.Shift) != 0);
                    }
                    else if (e.Key == "Escape" && o._openPopover is not null)
                    {
                        e.PreventDefault();
                        o.SetOpenPopover(null);
                    }
                },
            };
            editor.Attributes["rows"] = "2";
            editor.Attributes["data-slot"] = "arc-support-composer-input";
            editor.Attributes["aria-label"] = isNote ? "Internal note" : "Reply to " + first;
            cardChildren.Add(editor);

            // Attached article & file chips
            if (draft.ArticleId is not null || draft.Files.Count > 0)
            {
                var chips = new NodeList();
                if (draft.ArticleId is not null && FindHelpArticle(draft.ArticleId) is { } art)
                {
                    var rmArt = new UIButton
                    {
                        Class = "inline-flex size-4 items-center justify-center rounded-[4px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        AriaLabel = "Remove article",
                        OnClick = _ => o.AttachArticle(null),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-2.5")],
                    };
                    rmArt.Attributes["type"] = "button";
                    chips.Add(new Div
                    {
                        Class = "inline-flex max-w-[260px] h-[26px] items-center gap-1.5 rounded-[8px] border border-border bg-background pl-2 pr-1 text-[12px] text-secondary",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.BookOpen, "size-3 shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText(art.Title)] },
                            rmArt,
                        ],
                    });
                }

                for (int i = 0; i < draft.Files.Count; i++)
                {
                    int capturedIdx = i;
                    var file = draft.Files[i];
                    var rmFile = new UIButton
                    {
                        Class = "inline-flex size-4 items-center justify-center rounded-[4px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        AriaLabel = "Remove " + file.Name,
                        OnClick = _ => o.RemoveAttachedFile(capturedIdx),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-2.5")],
                    };
                    rmFile.Attributes["type"] = "button";
                    chips.Add(new Div
                    {
                        Class = "inline-flex max-w-[260px] h-[26px] items-center gap-1.5 rounded-[8px] border border-border bg-background pl-2 pr-1 text-[12px] text-secondary",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Paperclip, "size-3 shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText(file.Name)] },
                            new Span { Class = "text-[11px] text-muted tabular-nums shrink-0", Children = [new UIText(file.Size)] },
                            rmFile,
                        ],
                    });
                }

                var chipsRow = new Div
                {
                    Class = "flex flex-wrap gap-1.5 px-3 pt-1 pb-1.5",
                    Children = chips,
                };
                chipsRow.Attributes["data-slot"] = "arc-support-draft-chips";
                cardChildren.Add(chipsRow);
            }

            // Bottom composer toolbar + anchored Saved Replies / Help Articles pickers
            bool savedOpen = o._openPopover == "saved";
            bool articleOpen = o._openPopover == "article";

            var savedBtn = new UIButton
            {
                Class = savedOpen
                    ? "inline-flex h-7 items-center gap-1.5 rounded-[7px] bg-surface-muted px-2.5 text-[12.5px] text-foreground cursor-pointer outline-none"
                    : "inline-flex h-7 items-center gap-1.5 rounded-[7px] px-2.5 text-[12.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = _ => o.SetOpenPopover("saved"),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Zap, "size-3.5 shrink-0"),
                    new Span { Class = "hidden @[520px]:inline!", Children = [new UIText("Saved replies")] },
                ],
            };
            savedBtn.Attributes["type"] = "button";
            savedBtn.Attributes["data-slot"] = "arc-support-saved-replies-btn";

            var articleBtn = new UIButton
            {
                Class = isNote
                    ? "inline-flex h-7 items-center gap-1.5 rounded-[7px] px-2.5 text-[12.5px] text-muted opacity-40"
                    : articleOpen
                        ? "inline-flex h-7 items-center gap-1.5 rounded-[7px] bg-surface-muted px-2.5 text-[12.5px] text-foreground cursor-pointer outline-none"
                        : "inline-flex h-7 items-center gap-1.5 rounded-[7px] px-2.5 text-[12.5px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                Disabled = isNote,
                OnClick = _ => o.SetOpenPopover("article"),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.BookOpen, "size-3.5 shrink-0"),
                    new Span { Class = "hidden @[520px]:inline!", Children = [new UIText("Article")] },
                ],
            };
            articleBtn.Attributes["type"] = "button";
            articleBtn.Attributes["data-slot"] = "arc-support-article-btn";

            var attachBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                AriaLabel = "Attach files",
                OnClick = _ =>
                {
                    int seq = o._attachSeq++;
                    string fname = seq == 1 ? "calendar-sync-guide.pdf" : "support-attachment-" + seq.ToString(CultureInfo.InvariantCulture) + ".pdf";
                    o.AttachFile(fname, "142 KB");
                },
                Children = [BlockParts.Glyph(ArcIcons.Paperclip, "size-3.5")],
            };
            attachBtn.Attributes["type"] = "button";
            attachBtn.Attributes["data-slot"] = "arc-support-attach-btn";

            var sendBtn = new UIButton
            {
                Class = canSend
                    ? "inline-flex h-8 min-w-[78px] items-center justify-center gap-1.5 rounded-[8px] bg-foreground px-3 text-[12.5px] font-medium text-background hover:opacity-90 cursor-pointer outline-none"
                    : "inline-flex h-8 min-w-[78px] items-center justify-center gap-1.5 rounded-[8px] bg-foreground/35 px-3 text-[12.5px] font-medium text-background/80",
                Disabled = !canSend,
                OnClick = _ => o.SendCurrentDraft(),
                Children = [new UIText(isNote ? "Add note" : "Send")],
            };
            sendBtn.Attributes["type"] = "button";
            sendBtn.Attributes["data-slot"] = "arc-support-send-btn";

            cardChildren.Add(new Div
            {
                Class = "flex items-center gap-1 px-2 pb-2 pt-1",
                Children =
                [
                    savedBtn,
                    articleBtn,
                    attachBtn,
                    new Div { Class = "flex-1 min-w-1" },
                    new Span
                    {
                        Class = "hidden @[560px]:inline! mr-2 rounded-[5px] border border-border-subtle bg-surface px-1.5 py-0.5 text-[11px] text-muted tabular-nums shrink-0",
                        Children = [new UIText("Ctrl+Enter")],
                    },
                    sendBtn,
                ],
            });

            if (savedOpen)
            {
                cardChildren.Add(BuildSavedRepliesPopover(o, first));
            }
            else if (articleOpen && !isNote)
            {
                cardChildren.Add(BuildArticlePopover(o));
            }

            var composerCard = new Div
            {
                Class = isNote
                    ? "relative rounded-[14px] border border-warning/40 bg-warning-subtle/25 shadow-resting min-w-0"
                    : "relative rounded-[14px] border border-border bg-surface-raised shadow-resting min-w-0",
                Children = cardChildren,
            };
            composerCard.Attributes["data-slot"] = "arc-support-composer";
            composerCard.Attributes["data-mode"] = o._composerMode;

            return new Div
            {
                Class = "shrink-0 w-full max-w-[784px] mx-auto px-3 @[820px]:px-8! pt-1 pb-4 min-w-0",
                Children = [composerCard],
            };
        }

        private static Div BuildSavedRepliesPopover(SupportConversation o, string firstName)
        {
            string q = o._pickerQuery.Trim();
            var rows = new NodeList();
            for (int i = 0; i < DefaultSavedReplies.Count; i++)
            {
                var r = DefaultSavedReplies[i];
                if (q.Length > 0
                    && !r.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !r.Text.Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string id = r.Id;
                string preview = r.Text.Replace("{first}", firstName, StringComparison.Ordinal);
                var item = new UIButton
                {
                    Class = "flex w-full flex-col gap-0.5 rounded-[8px] px-2.5 py-2 text-left hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => o.InsertSavedReply(id),
                    Children =
                    [
                        new Span { Class = "text-[12.5px] font-medium text-foreground", Children = [new UIText(r.Title)] },
                        new Span { Class = "text-[11.5px] text-muted truncate", Children = [new UIText(preview)] },
                    ],
                };
                item.Attributes["type"] = "button";
                item.Attributes["data-slot"] = "arc-support-saved-reply-item";
                rows.Add(item);
            }

            if (rows.Count == 0)
            {
                rows.Add(new Div { Class = "px-2.5 py-2 text-[12px] text-muted", Children = [new UIText("No saved reply matches")] });
            }

            var children = new NodeList();
            if (!o._slashMode)
            {
                children.Add(new Div
                {
                    Class = "p-1.5 border-b border-border-subtle",
                    Children =
                    [
                        new ArcInput
                        {
                            Value = o._pickerQuery,
                            Placeholder = "Search saved replies",
                            Size = ControlSize.Small,
                            ValueChanged = v => o.SetPickerQuery(v),
                        },
                    ],
                });
            }
            children.Add(new Div { Class = "flex flex-col gap-0.5 p-1 max-h-[240px] overflow-y-auto", Children = rows });

            var pop = new Div
            {
                Class = "absolute left-2 bottom-[44px] z-30 w-[332px] max-w-[calc(100%-16px)] rounded-[12px] border border-border bg-surface-raised shadow-floating overflow-hidden",
                Children = children,
            };
            pop.Attributes["data-slot"] = "arc-support-saved-replies-menu";
            return pop;
        }

        private static Div BuildArticlePopover(SupportConversation o)
        {
            string q = o._pickerQuery.Trim();
            var rows = new NodeList();
            for (int i = 0; i < DefaultHelpArticles.Count; i++)
            {
                var a = DefaultHelpArticles[i];
                if (q.Length > 0
                    && !a.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !a.Collection.Contains(q, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string id = a.Id;
                string detail = string.Format(CultureInfo.InvariantCulture, "{0} \u00B7 {1} min read", a.Collection, a.Minutes);
                var item = new UIButton
                {
                    Class = "flex w-full flex-col gap-0.5 rounded-[8px] px-2.5 py-2 text-left hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => o.AttachArticle(id),
                    Children =
                    [
                        new Span { Class = "text-[12.5px] font-medium text-foreground", Children = [new UIText(a.Title)] },
                        new Span { Class = "text-[11.5px] text-muted", Children = [new UIText(detail)] },
                    ],
                };
                item.Attributes["type"] = "button";
                item.Attributes["data-slot"] = "arc-support-article-item";
                rows.Add(item);
            }

            if (rows.Count == 0)
            {
                rows.Add(new Div { Class = "px-2.5 py-2 text-[12px] text-muted", Children = [new UIText("No article matches")] });
            }

            var pop = new Div
            {
                Class = "absolute left-2 bottom-[44px] z-30 w-[332px] max-w-[calc(100%-16px)] rounded-[12px] border border-border bg-surface-raised shadow-floating overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "p-1.5 border-b border-border-subtle",
                        Children =
                        [
                            new ArcInput
                            {
                                Value = o._pickerQuery,
                                Placeholder = "Search the help center",
                                Size = ControlSize.Small,
                                ValueChanged = v => o.SetPickerQuery(v),
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-0.5 p-1 max-h-[240px] overflow-y-auto", Children = rows },
                ],
            };
            pop.Attributes["data-slot"] = "arc-support-article-menu";
            return pop;
        }
    }

    /// <summary>Right customer context panel leaf (Profile + Activity tabs, contact copy, details, apps, linked issue, history, note).</summary>
    private sealed partial class CustomerContextLeaf : Component
    {
        public SupportConversation Owner { get; set; } = null!;
        public State<int> ContextVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = ContextVersion.Value;
            var o = Owner;
            var cust = o.ActiveCustomer;
            if (cust is null) return new Div { Class = "hidden" };

            var aside = new Div
            {
                Class = "hidden @[1060px]:flex! w-[328px] shrink-0 flex-col border-l border-border bg-surface min-w-0 min-h-0 overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-1 min-h-0 flex-col overflow-y-auto p-5 min-w-0",
                        Children = [new Div { Class = "flex flex-col shrink-0 min-w-0", Children = o.BuildCustomerPanelContent(cust) }],
                    },
                ],
            };
            aside.Attributes["data-slot"] = "arc-support-customer-panel";
            return aside;
        }
    }

    private NodeList BuildCustomerPanelContent(SupportCustomer cust)
    {
        var head = new Div
        {
            Class = "flex items-center gap-3 min-w-0",
            Children =
            [
                new Avatar
                {
                    Name = cust.Name,
                    Size = ControlSize.Medium,
                    Status = cust.Online ? PresenceStatus.Online : PresenceStatus.Offline,
                    Class = "shrink-0",
                },
                new Div
                {
                    Class = "flex flex-1 min-w-0 flex-col",
                    Children =
                    [
                        new Span { Class = "text-[14.5px] font-semibold text-foreground truncate leading-tight", Children = [new UIText(cust.Name)] },
                        new Span { Class = "text-[12.5px] text-muted truncate leading-tight", Children = [new UIText(cust.Role + " at " + cust.Company)] },
                    ],
                },
            ],
        };

        var presence = new Div
        {
            Class = "mt-2 flex flex-wrap items-center gap-1.5 text-[12px] text-muted",
            Children =
            [
                new Span
                {
                    Class = cust.Online ? "text-success font-medium" : "text-secondary",
                    Children = [new UIText(cust.Online ? "Online on " + cust.LastPage : "Offline")],
                },
                new Span { Children = [new UIText("\u00B7")] },
                new Span { Class = "tabular-nums", Children = [new UIText(cust.LocalTime + " in " + cust.City)] },
            ],
        };

        var tabs = new Div
        {
            Class = "mt-2.5",
            Children =
            [
                new SegmentedControl
                {
                    Options = s_customerTabOptions,
                    Value = _customerTab,
                    ValueChanged = v => SetCustomerTab(v),
                    Size = ControlSize.Small,
                    FullWidth = true,
                },
            ],
        };

        Node body = _customerTab == "activity"
            ? BuildCustomerActivityTab(cust)
            : BuildCustomerProfileTab(cust);

        return [head, presence, tabs, body];
    }

    private Div BuildCustomerProfileTab(SupportCustomer cust)
    {
        var sections = new NodeList();

        // 1. Contact (Email + Phone with CopyButton)
        sections.Add(new Div
        {
            Class = "flex flex-col gap-0.5 border-b border-border-subtle py-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0 h-6",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Mail, "size-3.5 text-muted shrink-0"),
                        new Span { Class = "flex-1 min-w-0 truncate text-[12.5px] text-foreground", Children = [new UIText(cust.Email)] },
                        new CopyButton { Text = cust.Email, Variant = ButtonVariant.Ghost, Size = ControlSize.Small },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0 h-6",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Phone, "size-3.5 text-muted shrink-0"),
                        new Span { Class = "flex-1 min-w-0 truncate text-[12.5px] text-foreground tabular-nums", Children = [new UIText(cust.Phone)] },
                        new CopyButton { Text = cust.Phone, Variant = ButtonVariant.Ghost, Size = ControlSize.Small },
                    ],
                },
            ],
        });

        // 2. Details
        sections.Add(new Div
        {
            Class = "flex flex-col gap-1 border-b border-border-subtle py-2",
            Children =
            [
                new Span { Class = "text-[12px] font-semibold text-foreground", Children = [new UIText("Details")] },
                FactRow("Plan", cust.Plan, cust.Price),
                FactRow("Seats", cust.Seats),
                FactRow("Customer since", cust.Since),
                FactRow("Browser", cust.Browser),
            ],
        });

        // 3. Apps (Google Calendar + Stripe)
        if (cust.Calendar is not null || cust.Stripe is not null)
        {
            var appRows = new NodeList();
            if (cust.Calendar is not null)
            {
                var resyncBtn = new UIButton
                {
                    Class = "inline-flex h-7 shrink-0 items-center gap-1 rounded-[7px] border border-border bg-surface-raised px-2 text-[11.5px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => ResyncCustomerCalendar(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.RefreshCw, "size-3"),
                        new UIText("Resync"),
                    ],
                };
                resyncBtn.Attributes["type"] = "button";
                resyncBtn.Attributes["data-slot"] = "arc-support-resync-btn";

                appRows.Add(new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0 py-1",
                    Children =
                    [
                        BlockParts.Glyph(s_googleBrandSvg, "size-3.5 text-foreground shrink-0"),
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span { Class = "text-[12.5px] font-medium text-foreground truncate leading-tight", Children = [new UIText("Google Calendar")] },
                                new Span { Class = "text-[11.5px] text-muted truncate leading-tight", Children = [new UIText("Synced " + cust.Calendar.Synced + " \u00B7 " + cust.Calendar.Name)] },
                            ],
                        },
                        resyncBtn,
                    ],
                });
            }

            if (cust.Stripe is not null)
            {
                appRows.Add(new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0 py-1",
                    Children =
                    [
                        BlockParts.Glyph(s_stripeBrandSvg, "size-3.5 text-foreground shrink-0"),
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col",
                            Children =
                            [
                                new Span { Class = "text-[12.5px] font-medium text-foreground truncate leading-tight", Children = [new UIText("Stripe")] },
                                new Span { Class = "text-[11.5px] text-muted truncate leading-tight", Children = [new UIText(cust.Stripe.LastPayment)] },
                            ],
                        },
                        new CopyButton { Text = cust.Stripe.Id, Variant = ButtonVariant.Ghost, Size = ControlSize.Small },
                    ],
                });
            }

            sections.Add(new Div
            {
                Class = "flex flex-col gap-1 border-b border-border-subtle py-2",
                Children =
                [
                    new Span { Class = "text-[12px] font-semibold text-foreground", Children = [new UIText("Apps")] },
                    new Div { Class = "flex flex-col gap-0.5", Children = appRows },
                ],
            });
        }

        // 4. Linked issue (e.g. KIT-2291)
        if (cust.Issue is not null)
        {
            bool linked = _issueLinkedByCustomer.GetValueOrDefault(cust.Id, true);
            var toggleBtn = new UIButton
            {
                Class = "inline-flex h-7 shrink-0 items-center rounded-[7px] border border-border bg-surface-raised px-2 text-[11.5px] font-medium text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                OnClick = _ => ToggleIssueLink(),
                Children = [new UIText(linked ? "Unlink" : "Link " + cust.Issue.Key)],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["data-slot"] = "arc-support-issue-toggle-btn";

            Node issueRow = linked
                ? new Div
                {
                    Class = "flex items-start gap-2 min-w-0",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.CircleDot, "size-3.5 text-warning mt-0.5 shrink-0"),
                        new Div
                        {
                            Class = "flex flex-1 min-w-0 flex-col gap-0.5",
                            Children =
                            [
                                new Span
                                {
                                    Class = "text-[12.5px] text-foreground leading-snug",
                                    Children =
                                    [
                                        new Span { Class = "text-muted tabular-nums mr-1", Children = [new UIText(cust.Issue.Key)] },
                                        new UIText(cust.Issue.Title),
                                    ],
                                },
                                new Span { Class = "text-[11.5px] text-muted", Children = [new UIText(cust.Issue.State + " \u00B7 " + cust.Issue.Owner)] },
                            ],
                        },
                    ],
                }
                : new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        new Span { Class = "flex-1 text-[12px] text-muted", Children = [new UIText("No issue linked to this conversation")] },
                    ],
                };

            sections.Add(new Div
            {
                Class = "flex flex-col gap-1.5 border-b border-border-subtle py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-[12px] font-semibold text-foreground", Children = [new UIText("Linked issue")] },
                            toggleBtn,
                        ],
                    },
                    issueRow,
                ],
            });
        }

        // 5. Previous conversations accordion
        if (cust.Past.Count > 0)
        {
            string? openPastId = _expandedPastByCustomer.GetValueOrDefault(cust.Id);
            var pastList = new NodeList();
            for (int i = 0; i < cust.Past.Count; i++)
            {
                var p = cust.Past[i];
                string pid = p.Id;
                bool expanded = string.Equals(openPastId, pid, StringComparison.Ordinal);

                var rowBtn = new UIButton
                {
                    Class = "flex w-full items-center gap-1.5 rounded-[7px] px-1.5 py-1.5 text-left text-[12.5px] text-foreground hover:bg-surface-muted cursor-pointer outline-none",
                    OnClick = _ => TogglePastConversation(pid),
                    Children =
                    [
                        BlockParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3 text-muted shrink-0"),
                        new Span { Class = "flex-1 min-w-0 truncate", Children = [new UIText(p.Subject)] },
                        new Span { Class = "shrink-0 text-[11.5px] text-muted tabular-nums", Children = [new UIText(p.Date)] },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";
                rowBtn.Attributes["data-slot"] = "arc-support-past-btn";

                var itemChildren = new NodeList { rowBtn };
                if (expanded)
                {
                    itemChildren.Add(new Div
                    {
                        Class = "pl-5 pr-1 pb-2 text-[12px] text-secondary leading-relaxed",
                        Children = [new UIText(p.Summary)],
                    });
                }
                pastList.Add(new Div { Class = "flex flex-col", Children = itemChildren });
            }

            sections.Add(new Div
            {
                Class = "flex flex-col gap-1 border-b border-border-subtle py-2",
                Children =
                [
                    new Span { Class = "text-[12px] font-semibold text-foreground", Children = [new UIText("Previous conversations")] },
                    new Div { Class = "flex flex-col", Children = pastList },
                ],
            });
        }

        // 6. Editable customer note
        bool saved = _noteSavedByCustomer.GetValueOrDefault(cust.Id, false);
        var noteArea = new UITextArea
        {
            Value = cust.Note,
            Placeholder = "Add a note about " + FirstNameOf(cust.Name),
            Class = "w-full rounded-[10px] border border-border bg-background px-2.5 py-2 text-[12.5px] leading-relaxed text-foreground placeholder:text-muted outline-none focus-visible:border-border-strong resize-none",
            Style = "min-height: 68px;",
            OnInput = e => UpdateCustomerNote(e.Value, markSaved: false),
            OnBlur = _ => UpdateCustomerNote(ActiveCustomer?.Note ?? cust.Note, markSaved: true),
        };
        noteArea.Attributes["rows"] = "3";
        noteArea.Attributes["data-slot"] = "arc-support-customer-note";
        noteArea.Attributes["aria-label"] = "Customer note";

        sections.Add(new Div
        {
            Class = "flex flex-col gap-2 pt-3.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new Span { Class = "text-[12px] font-semibold text-foreground", Children = [new UIText("Note")] },
                        saved
                            ? new Span { Class = "text-[11.5px] text-success", Children = [new UIText("Saved")] }
                            : new Span(),
                    ],
                },
                noteArea,
            ],
        });

        return new Div { Class = "flex flex-col", Children = sections };
    }

    private Div BuildCustomerActivityTab(SupportCustomer cust)
    {
        var filtered = new List<SupportActivityItem>();
        for (int i = 0; i < cust.Activity.Count; i++)
        {
            var a = cust.Activity[i];
            bool match = _activityFilter switch
            {
                "billing" => a.Kind == "payment",
                "product" => a.Kind != "payment",
                _ => true,
            };
            if (match) filtered.Add(a);
        }

        var children = new NodeList
        {
            new Div
            {
                Class = "mt-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Options = s_activityFilterOptions,
                        Value = _activityFilter,
                        ValueChanged = v => SetActivityFilter(v),
                        Size = ControlSize.Small,
                        FullWidth = true,
                    },
                ],
            },
        };

        if (filtered.Count == 0)
        {
            children.Add(new Div
            {
                Class = "py-4 text-[12.5px] text-muted",
                Children = [new UIText("No billing activity yet.")],
            });
            return new Div { Class = "flex flex-col", Children = children };
        }

        ReadOnlySpan<string> groups = ["Today", "Earlier"];
        for (int g = 0; g < groups.Length; g++)
        {
            string grp = groups[g];
            var items = new NodeList();
            for (int i = 0; i < filtered.Count; i++)
            {
                var a = filtered[i];
                if (!string.Equals(a.Group, grp, StringComparison.Ordinal)) continue;
                SvgDocument icon = a.Kind switch
                {
                    "app" => s_googleBrandSvg,
                    "payment" => s_stripeBrandSvg,
                    "team" => ArcIcons.Users,
                    "conversation" => ArcIcons.MessageCircle,
                    "clock" => ArcIcons.Clock3,
                    _ => ArcIcons.Eye,
                };
                items.Add(new Div
                {
                    Class = "flex items-start gap-2.5 py-1.5 text-[12.5px]",
                    Children =
                    [
                        new Span { Class = "mt-0.5 flex size-4 shrink-0 items-center justify-center text-secondary", Children = [BlockParts.Glyph(icon, "size-3.5")] },
                        new Span { Class = "flex-1 min-w-0 text-foreground leading-snug", Children = [new UIText(a.Text)] },
                        new Span { Class = "shrink-0 text-[11.5px] text-muted tabular-nums", Children = [new UIText(a.When)] },
                    ],
                });
            }

            if (items.Count > 0)
            {
                children.Add(new Div
                {
                    Class = "flex flex-col gap-1 pt-3.5",
                    Children =
                    [
                        new Span { Class = "text-[12px] font-semibold text-foreground", Children = [new UIText(grp)] },
                        new Div { Class = "flex flex-col", Children = items },
                    ],
                });
            }
        }

        return new Div { Class = "flex flex-col", Children = children };
    }

    private static Div FactRow(string label, string value, string? note = null)
    {
        string displayVal = string.IsNullOrEmpty(note) ? value : string.Concat(value, " \u00B7 ", note);
        return new Div
        {
            Class = "flex items-baseline justify-between gap-2 min-w-0",
            Children =
            [
                new Span { Class = "shrink-0 text-[12px] text-muted", Children = [new UIText(label)] },
                new Span { Class = "min-w-0 truncate text-right text-[12px] text-foreground tabular-nums", Children = [new UIText(displayVal)] },
            ],
        };
    }

    /// <summary>Overlay leaf: screenshot lightbox modal, keyboard shortcuts modal, and narrow-viewport slide-over drawers.</summary>
    private sealed partial class OverlayLeaf : Component
    {
        public SupportConversation Owner { get; set; } = null!;
        public State<int> OverlayVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = OverlayVersion.Value;
            var o = Owner;

            var overlays = new NodeList();

            // 1. Mobile Queue Drawer (narrow screens)
            if (o._mobileQueueOpen)
            {
                overlays.Add(new Div
                {
                    Class = "absolute inset-0 z-10 bg-scrim/25",
                    OnClick = _ => o.SetMobileQueueOpen(false),
                });

                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "Close queue",
                    OnClick = _ => o.SetMobileQueueOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";

                var drawer = new Div
                {
                    Class = "absolute top-0 left-0 bottom-0 z-20 flex w-[276px] max-w-full flex-col border-r border-border bg-surface shadow-floating min-w-0 overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between px-3 py-2 border-b border-border-subtle shrink-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Support queues")] },
                                closeBtn,
                            ],
                        },
                        new Div { Class = "flex flex-1 min-h-0 flex-col overflow-hidden", Children = o.BuildSidebarContent() },
                    ],
                };
                drawer.Attributes["data-slot"] = "arc-support-mobile-queue-drawer";
                overlays.Add(drawer);
            }

            // 2. Customer Context Drawer (narrow / medium screens)
            if (o._customerDrawerOpen && o.ActiveCustomer is { } cust)
            {
                overlays.Add(new Div
                {
                    Class = "absolute inset-0 z-10 bg-scrim/25",
                    OnClick = _ => o.SetCustomerDrawerOpen(false),
                });

                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "Close customer panel",
                    OnClick = _ => o.SetCustomerDrawerOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";

                var drawer = new Div
                {
                    Class = "absolute top-0 right-0 bottom-0 z-20 flex w-[328px] max-w-full flex-col border-l border-border bg-surface shadow-floating min-w-0 overflow-hidden",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between px-4 py-2.5 border-b border-border-subtle shrink-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText("Customer")] },
                                closeBtn,
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-1 min-h-0 flex-col overflow-y-auto p-4 min-w-0",
                            Children = [new Div { Class = "flex flex-col shrink-0 min-w-0", Children = o.BuildCustomerPanelContent(cust) }],
                        },
                    ],
                };
                drawer.Attributes["data-slot"] = "arc-support-customer-drawer";
                overlays.Add(drawer);
            }

            // 3. Screenshot Lightbox Modal
            if (o._isLightboxOpen)
            {
                string first = FirstNameOf(o.ActiveCustomer?.Name);
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-8 items-center justify-center rounded-[8px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "Close preview",
                    OnClick = _ => o.CloseLightbox(),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["data-slot"] = "arc-support-lightbox-close";

                var modal = new Div
                {
                    Class = "w-[680px] max-w-[calc(100%-32px)] overflow-hidden rounded-[14px] border border-border bg-surface shadow-floating",
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Div
                        {
                            Class = "w-full bg-surface p-3",
                            Children = [new AwAUI.UI.Svg(s_lightboxShotSvg) { Class = "w-full h-auto block" }],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-3 border-t border-border-subtle px-4 py-2.5",
                            Children =
                            [
                                new Span { Class = "text-[13px] font-medium text-foreground truncate", Children = [new UIText("front-desk-week-46.png")] },
                                new Span { Class = "mr-auto text-[12px] text-muted tabular-nums", Children = [new UIText("312 KB \u00B7 shared by " + first + " at 16:03")] },
                                closeBtn,
                            ],
                        },
                    ],
                };

                var backdrop = new Div
                {
                    Class = "absolute inset-0 z-40 flex items-center justify-center bg-scrim p-4",
                    Role = Role.Dialog,
                    AriaLabel = "front-desk-week-46.png",
                    OnClick = _ => o.CloseLightbox(),
                    Children = [modal],
                };
                backdrop.Attributes["data-slot"] = "arc-support-lightbox";
                overlays.Add(backdrop);
            }

            // 4. Keyboard Shortcuts Modal
            if (o._isShortcutsOpen)
            {
                var closeBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    AriaLabel = "Close shortcuts",
                    OnClick = _ => o.SetShortcutsOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                };
                closeBtn.Attributes["type"] = "button";
                closeBtn.Attributes["data-slot"] = "arc-support-shortcuts-close";

                var rows = new NodeList();
                for (int i = 0; i < s_shortcuts.Length; i++)
                {
                    var (keys, label) = s_shortcuts[i];
                    string rowBorder = i < s_shortcuts.Length - 1 ? "border-b border-border-subtle" : "";
                    rows.Add(new Div
                    {
                        Class = BlockParts.Cn("flex h-8 items-center justify-between gap-3 text-[12.5px]", rowBorder),
                        Children =
                        [
                            new Span { Class = "text-secondary", Children = [new UIText(label)] },
                            new Span { Class = "rounded-[6px] border border-border bg-surface px-1.5 py-0.5 text-[11px] font-medium text-foreground tabular-nums", Children = [new UIText(keys)] },
                        ],
                    });
                }

                var dialog = new Div
                {
                    Class = "w-[400px] max-w-[calc(100%-32px)] rounded-[14px] border border-border bg-surface-raised p-4 shadow-floating",
                    OnClick = e => e.StopPropagation(),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between pb-2",
                            Children =
                            [
                                new Span { Class = "text-[14.5px] font-semibold text-foreground", Children = [new UIText("Keyboard shortcuts")] },
                                closeBtn,
                            ],
                        },
                        new Div { Class = "flex flex-col", Children = rows },
                    ],
                };

                var backdrop = new Div
                {
                    Class = "absolute inset-0 z-40 flex items-center justify-center bg-scrim p-4",
                    Role = Role.Dialog,
                    AriaLabel = "Keyboard shortcuts",
                    OnClick = _ => o.SetShortcutsOpen(false),
                    Children = [dialog],
                };
                backdrop.Attributes["data-slot"] = "arc-support-shortcuts-dialog";
                overlays.Add(backdrop);
            }

            if (overlays.Count == 0)
            {
                return new Div { Class = "hidden" };
            }

            return new Div
            {
                Class = "pointer-events-auto",
                Children = overlays,
            };
        }
    }

    /// <summary>Centered Undo toast leaf (uses flex justify-center, never -translate-x-1/2 so hit-testing stays exact).</summary>
    private sealed partial class ToastLeaf : Component
    {
        public SupportConversation Owner { get; set; } = null!;
        public State<int> ToastVersion { get; set; } = null!;

        protected override Node Build()
        {
            _ = ToastVersion.Value;
            var o = Owner;
            if (string.IsNullOrEmpty(o._toastMessage))
            {
                return new Div { Class = "hidden" };
            }

            var pillChildren = new NodeList
            {
                new Span { Class = "text-[12.5px] text-foreground", Children = [new UIText(o._toastMessage)] },
            };

            if (o._undoSnapshot is not null)
            {
                var undoBtn = new UIButton
                {
                    Class = "inline-flex h-6 items-center gap-1 rounded-[6px] bg-surface-muted px-2 text-[12px] font-medium text-foreground hover:opacity-85 cursor-pointer outline-none",
                    OnClick = _ => o.UndoLastAction(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Undo2, "size-3"),
                        new UIText("Undo"),
                    ],
                };
                undoBtn.Attributes["type"] = "button";
                undoBtn.Attributes["data-slot"] = "arc-support-toast-undo";
                pillChildren.Add(undoBtn);
            }

            var dismissBtn = new UIButton
            {
                Class = "inline-flex size-6 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                AriaLabel = "Dismiss notification",
                OnClick = _ => o.DismissToast(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
            };
            dismissBtn.Attributes["type"] = "button";
            dismissBtn.Attributes["data-slot"] = "arc-support-toast-dismiss";
            pillChildren.Add(dismissBtn);

            var pill = new Div
            {
                Class = "pointer-events-auto inline-flex items-center gap-2.5 rounded-pill border border-border bg-surface-raised px-3.5 py-2 shadow-floating",
                Children = pillChildren,
            };
            pill.Attributes["data-slot"] = "arc-support-toast";

            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-4 z-30 flex justify-center px-4",
                Children = [pill],
            };
        }
    }

    // ----------------------------------------------------------------- Internal Value Types

    private sealed class DraftState
    {
        public string Text { get; set; } = "";
        public string? ArticleId { get; set; }
        public List<SupportAttachment> Files { get; } = new();
    }

    private readonly record struct UndoSnapshot(string ConversationId, SupportTicket Previous);
    private readonly record struct SlaDue(int LeftMinutes, string Text, string State);
    private readonly record struct ArticleCardHit(Rect Bounds, string ArticleId);
    private readonly record struct AvatarColors(Color Bg, Color Fg, string Initials);
    private readonly record struct TextCacheKey(string Text, int SizeTenths, FontWeight Weight, bool Tabular, int WidthBucket, int MaxLines, bool Ellipsis);

    // ----------------------------------------------------------------- Static Lightbox Vector SVG

    private static SvgDocument BuildWeek46LightboxSvg()
    {
        return SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 320 190\">" +
            "<rect x=\"0\" y=\"0\" width=\"320\" height=\"190\" rx=\"8\" fill=\"#f8fafc\"/>" +
            "<rect x=\"0\" y=\"0\" width=\"320\" height=\"22\" fill=\"#eef2f6\"/>" +
            "<circle cx=\"10\" cy=\"11\" r=\"3\" fill=\"#cbd5e1\"/>" +
            "<circle cx=\"20\" cy=\"11\" r=\"3\" fill=\"#cbd5e1\"/>" +
            "<circle cx=\"30\" cy=\"11\" r=\"3\" fill=\"#cbd5e1\"/>" +
            "<line x1=\"34\" x2=\"316\" y1=\"34\" y2=\"34\" stroke=\"#e2e8f0\" stroke-width=\"0.8\"/>" +
            "<line x1=\"34\" x2=\"316\" y1=\"64\" y2=\"64\" stroke=\"#e2e8f0\" stroke-width=\"0.8\"/>" +
            "<line x1=\"34\" x2=\"316\" y1=\"94\" y2=\"94\" stroke=\"#e2e8f0\" stroke-width=\"0.8\"/>" +
            "<line x1=\"34\" x2=\"316\" y1=\"124\" y2=\"124\" stroke=\"#e2e8f0\" stroke-width=\"0.8\"/>" +
            "<line x1=\"34\" x2=\"316\" y1=\"154\" y2=\"154\" stroke=\"#e2e8f0\" stroke-width=\"0.8\"/>" +
            "<line x1=\"34\" x2=\"316\" y1=\"184\" y2=\"184\" stroke=\"#e2e8f0\" stroke-width=\"0.8\"/>" +
            "<rect x=\"36\" y=\"36\" width=\"50\" height=\"56\" rx=\"3\" fill=\"#dbeafe\" stroke=\"#3b82f6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"42\" y=\"66\" width=\"44\" height=\"56\" rx=\"3\" fill=\"#dbeafe\" fill-opacity=\"0.85\" stroke=\"#3b82f6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"36\" y=\"126\" width=\"50\" height=\"26\" rx=\"3\" fill=\"#ede9fe\" stroke=\"#8b5cf6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"42\" y=\"156\" width=\"44\" height=\"26\" rx=\"3\" fill=\"#ede9fe\" fill-opacity=\"0.85\" stroke=\"#8b5cf6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"92\" y=\"66\" width=\"50\" height=\"56\" rx=\"3\" fill=\"#ccfbf1\" stroke=\"#14b8a6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"98\" y=\"96\" width=\"44\" height=\"56\" rx=\"3\" fill=\"#ccfbf1\" fill-opacity=\"0.85\" stroke=\"#14b8a6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"148\" y=\"36\" width=\"50\" height=\"26\" rx=\"3\" fill=\"#ede9fe\" stroke=\"#8b5cf6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"154\" y=\"66\" width=\"44\" height=\"26\" rx=\"3\" fill=\"#ede9fe\" fill-opacity=\"0.85\" stroke=\"#8b5cf6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"148\" y=\"96\" width=\"50\" height=\"56\" rx=\"3\" fill=\"#dbeafe\" stroke=\"#3b82f6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"154\" y=\"126\" width=\"44\" height=\"56\" rx=\"3\" fill=\"#dbeafe\" fill-opacity=\"0.85\" stroke=\"#3b82f6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"204\" y=\"66\" width=\"50\" height=\"26\" rx=\"3\" fill=\"#dbeafe\" stroke=\"#3b82f6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"210\" y=\"96\" width=\"44\" height=\"26\" rx=\"3\" fill=\"#dbeafe\" fill-opacity=\"0.85\" stroke=\"#3b82f6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"204\" y=\"126\" width=\"50\" height=\"56\" rx=\"3\" fill=\"#ccfbf1\" stroke=\"#14b8a6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"260\" y=\"36\" width=\"50\" height=\"56\" rx=\"3\" fill=\"#ccfbf1\" stroke=\"#14b8a6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"266\" y=\"66\" width=\"44\" height=\"56\" rx=\"3\" fill=\"#ccfbf1\" fill-opacity=\"0.85\" stroke=\"#14b8a6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "<rect x=\"260\" y=\"126\" width=\"50\" height=\"26\" rx=\"3\" fill=\"#ede9fe\" stroke=\"#8b5cf6\" stroke-width=\"0.9\"/>" +
            "<rect x=\"266\" y=\"156\" width=\"44\" height=\"26\" rx=\"3\" fill=\"#ede9fe\" fill-opacity=\"0.85\" stroke=\"#8b5cf6\" stroke-width=\"0.9\" stroke-dasharray=\"2 1.5\"/>" +
            "</svg>");
    }

    // ----------------------------------------------------------------- Official Arc UI Default Dataset

    private static SupportAgent[] CreateDefaultAgents() =>
    [
        new("jordan", "Jordan Reyes"),
        new("hannah", "Hannah Walsh"),
        new("mateo", "Mateo Alvarez"),
    ];

    private static SupportQueueTeam[] CreateDefaultTeams() =>
    [
        new("scheduling", "Scheduling", "sky"),
        new("billing", "Billing", "violet"),
        new("messaging", "Messaging", "teal"),
    ];

    private static SupportHelpArticle[] CreateDefaultHelpArticles() =>
    [
        new("resync", "Resync a Google Calendar connection", 3, "Calendar sync"),
        new("dst", "Clock changes and recurring appointments", 4, "Calendar sync"),
        new("billing-email", "Change who receives invoices", 2, "Billing"),
        new("export", "Export appointments to CSV", 2, "Reports"),
        new("sms", "SMS reminder delivery by country", 5, "Messaging"),
    ];

    private static SupportSavedReply[] CreateDefaultSavedReplies() =>
    [
        new("past", "Past duplicates",
            "Past weeks keep their duplicates until Monday's fix ships, and it removes them for you. If the front desk needs a clean view today, it is safe to delete the copies by hand: the originals keep their reminders."),
        new("resync", "Resync steps",
            "Open Settings, then Calendar sync, choose Resync and turn on Replace existing events. It takes about a minute for a busy calendar."),
        new("march", "Next clock change",
            "Good question. The fix covers every clock change, so March 29 will sync cleanly. I'll keep an eye on your calendar that week too."),
        new("looking", "Looking into it",
            "Thanks {first}, I'm looking into this now and will get back to you within the hour."),
        new("close", "Thanks and close",
            "Glad that's sorted, {first}. I'll close this conversation, but reply any time and it reopens with me."),
    ];

    private static SupportCustomer[] CreateDefaultCustomers() =>
    [
        new(
            "sofia", "Sofia Ramirez", "sofia@fernandfield.pt", "Fern & Field Physio", "Owner",
            "Lisbon", "16:42", Online: true, "+351 912 448 106",
            "Clinic, monthly", "\u20AC189 a month", "4 of 5 therapists", "March 2024",
            "Chrome 131 on macOS", "Calendar settings", ["Calendar sync", "Clock change"],
            "Runs two treatment rooms. Prefers chat over email, usually online in the afternoon.",
            new SupportCalendarApp("Fern & Field front desk", "13 min ago"),
            new SupportStripeApp("cus_R4xK2mQ8", "\u20AC189.00 paid Nov 1"),
            new SupportLinkedIssue("KIT-2291", "Duplicate events after a clock change", "Fix ships Monday", "Mateo Alvarez"),
            [
                new("p1", "Add a therapist mid-month", "Oct 28", "Added In\u00EAs Costa as the fourth therapist. Prorated \u20AC31.40 on the next invoice."),
                new("p2", "Reminder texts in Portuguese", "Aug 14", "Switched reminder language to Portuguese and shared the template editor."),
                new("p3", "Move from Starter to Clinic", "Mar 9", "Upgraded to Clinic for the second room and Google Calendar sync."),
            ],
            [
                new("a1", "page", "Viewed Calendar settings", "16:40", "Today"),
                new("a2", "app", "Resynced Google Calendar", "16:29", "Today"),
                new("a3", "conversation", "Started a conversation", "16:02", "Today"),
                new("a4", "payment", "Payment of \u20AC189.00 succeeded", "Nov 1", "Earlier"),
                new("a5", "team", "Added therapist In\u00EAs Costa", "Oct 28", "Earlier"),
                new("a6", "clock", "Clocks went back in Lisbon", "Oct 25", "Earlier"),
                new("a7", "payment", "Payment of \u20AC189.00 succeeded", "Oct 1", "Earlier"),
            ]),
        new(
            "daniel", "Daniel Kim", "daniel@brightline.dental", "Brightline Dental", "Practice manager",
            "Toronto", "11:42", Online: false, "+1 416 555 0182",
            "Clinic, annual", "$2,268 a year", "9 of 10 dentists", "June 2023",
            "Safari 18 on macOS", "Billing", ["Billing"],
            "Annual plan renews in June.",
            null,
            new SupportStripeApp("cus_P9dL0sWe", "$2,268.00 paid Jun 3"),
            null,
            [
                new("p1", "VAT number on invoices", "Jul 2", "Added the HST number to every invoice from July."),
            ],
            [
                new("a1", "page", "Viewed Billing", "09:10", "Today"),
                new("a2", "conversation", "Emailed support", "09:12", "Today"),
                new("a3", "payment", "Payment of $2,268.00 succeeded", "Jun 3", "Earlier"),
            ]),
        new(
            "chloe", "Chloe Nguyen", "chloe@kumoyoga.au", "Kumo Yoga", "Studio lead",
            "Melbourne", "02:42", Online: false, "+61 3 9555 0144",
            "Studio, monthly", "A$79 a month", "3 of 3 teachers", "January 2025",
            "Kitewing for iPhone", "Reminders", ["SMS"],
            "",
            null, null, null, [],
            [
                new("a1", "conversation", "Started a conversation", "16:01", "Today"),
                new("a2", "page", "Viewed Reminders", "15:58", "Today"),
            ]),
        new(
            "ryan", "Ryan Sullivan", "ryan@praiapilates.pt", "Praia Pilates", "Co-founder",
            "Porto", "16:42", Online: false, "+351 220 118 930",
            "Studio, monthly", "\u20AC149 a month", "2 of 3 teachers", "September 2025",
            "Firefox 133 on Windows", "Invoices", ["Refund"],
            "",
            null,
            new SupportStripeApp("cus_S1aQ7nVb", "\u20AC149.00 paid twice Nov 1"),
            null, [],
            [
                new("a1", "conversation", "Emailed support", "15:38", "Today"),
                new("a2", "payment", "Payment of \u20AC149.00 succeeded", "Nov 1", "Earlier"),
                new("a3", "payment", "Payment of \u20AC149.00 succeeded", "Nov 1", "Earlier"),
            ]),
        new(
            "olivia", "Olivia Bennett", "olivia@northsidecounselling.ie", "Northside Counselling", "Clinic coordinator",
            "Dublin", "15:42", Online: true, "+353 1 555 0199",
            "Clinic, monthly", "\u20AC189 a month", "5 of 5 counsellors", "April 2024",
            "Edge 131 on Windows", "Reports", [],
            "Reports to a funder every quarter.",
            null, null, null,
            [
                new("p1", "Session notes export", "Jul 8", "Explained that notes stay out of exports for privacy."),
            ],
            [
                new("a1", "page", "Viewed Reports", "16:28", "Today"),
                new("a2", "conversation", "Started a conversation", "16:30", "Today"),
            ]),
        new(
            "tyler", "Tyler Hayes", "tyler@hayesosteo.co.uk", "Hayes Osteopathy", "Owner",
            "Bristol", "15:42", Online: false, "+44 117 555 0123",
            "Clinic, monthly", "\u00A3159 a month", "3 of 5 practitioners", "November 2024",
            "Chrome 131 on Windows", "Locations", ["Upgrade"],
            "",
            null, null, null, [],
            [
                new("a1", "conversation", "Emailed support", "13:05", "Today"),
            ]),
        new(
            "diane", "Diane Foster", "diane@ateliersante.fr", "Atelier Sant\u00E9", "Director",
            "Lyon", "17:42", Online: false, "+33 4 72 55 01 88",
            "Clinic, annual", "\u20AC1,890 a year", "6 of 8 practitioners", "February 2024",
            "Safari 18 on iPad", "Booking page", ["Booking page"],
            "",
            null, null, null, [],
            [
                new("a1", "conversation", "Started a conversation", "Nov 10", "Earlier"),
            ]),
        new(
            "andre", "Andre Williams", "andre@williamschiro.com", "Williams Chiropractic", "Owner",
            "Austin", "09:42", Online: false, "+1 512 555 0177",
            "Clinic, monthly", "$199 a month", "2 of 5 chiropractors", "May 2025",
            "Kitewing for iPhone", "Intake forms", ["Forms"],
            "",
            null, null, null, [],
            [
                new("a1", "conversation", "Conversation closed", "Nov 11", "Earlier"),
            ]),
    ];

    private static SupportTicket[] CreateDefaultConversations() =>
    [
        new(
            "c4821", 4821, "sofia", "Appointments show up twice in Google Calendar",
            "chat", "scheduling", "open", "jordan", Priority: true, Unread: false, Mention: true, "4m", null,
            [
                new("i1", "divider", "Today"),
                new("i2", "event", "Sofia started a conversation from Calendar settings", Time: "16:02"),
                new("i3", "message", "Hi! Since the clocks changed, every appointment we book in Kitewing shows up twice in Google Calendar. The front desk nearly double booked two patients this morning.", Time: "16:02", From: "customer"),
                new("i4", "message", "This is what we see for this week.", Time: "16:03", From: "customer", ImageName: "front-desk-week-46.png", ImageSize: "312 KB"),
                new("i5", "event", "Assigned to you by round robin", Time: "16:03"),
                new("i6", "message", "Thanks Sofia, the screenshot helps a lot. Which calendar do the appointments sync into: the shared front desk calendar, or each therapist's own?", Time: "16:06", From: "agent", Author: "jordan", Status: "seen"),
                new("i7", "message", "The shared one, Fern & Field front desk. All four therapists write to it.", Time: "16:09", From: "customer"),
                new("i8", "note", "@Jordan this is the clock change bug from Oct 25 (KIT-2291). A resync with Replace existing events fixes future weeks; the fix for past weeks ships Monday. Deleting past copies by hand is safe.", Time: "16:14", Author: "mateo"),
                new("i9", "message", "That's a known issue from the clock change, and a fix is rolling out. Until then, a resync with Replace existing events cleans it up:", Time: "16:18", From: "agent", Author: "jordan", Status: "seen", ArticleId: "resync"),
                new("i10", "event", "Sofia resynced Google Calendar", Time: "16:29"),
                new("i11", "message", "Done! Next week looks right now, but last week still shows every appointment twice. Do I need to delete those by hand?", Time: "16:38", From: "customer"),
            ]),
        new(
            "c4817", 4817, "daniel", "Send invoices to our new accountant",
            "email", "billing", "open", "jordan", Priority: false, Unread: true, Mention: false, "7h", null,
            [
                new("i1", "divider", "Today"),
                new("i2", "message", "Hello, our accountant changed this month. Could invoices go to accounts@brightline.dental from December on? Please keep me in copy.\n\nThanks, Daniel", Time: "09:12", From: "customer"),
                new("i3", "event", "Assigned to you by Hannah Walsh", Time: "09:40"),
            ]),
        new(
            "c4815", 4815, "chloe", "SMS reminders not reaching +61 numbers",
            "chat", "messaging", "open", "jordan", Priority: true, Unread: true, Mention: false, "26m", null,
            [
                new("i1", "divider", "Today"),
                new("i2", "message", "Reminders to clients with Australian numbers haven't gone out since yesterday. UK numbers work fine.", Time: "16:01", From: "customer"),
                new("i3", "message", "Thanks Chloe, I'm checking with our SMS provider now.", Time: "16:08", From: "agent", Author: "jordan", Status: "seen"),
                new("i4", "message", "Thank you. We have 23 classes booked tomorrow morning, so it would be great to know before then.", Time: "16:16", From: "customer"),
            ]),
        new(
            "c4809", 4809, "ryan", "Charged twice for November",
            "email", "billing", "open", "jordan", Priority: false, Unread: false, Mention: false, "1h", null,
            [
                new("i1", "divider", "Today"),
                new("i2", "message", "Hi, we were charged \u20AC149 twice on November 1, invoices KW-20931 and KW-20932. Could you refund one of them?", Time: "15:38", From: "customer", Attachments: [new SupportAttachment("bank-statement-nov.pdf", "84 KB")]),
            ]),
        new(
            "c4806", 4806, "olivia", "Export October appointments to CSV",
            "chat", "scheduling", "open", null, Priority: false, Unread: true, Mention: false, "12m", null,
            [
                new("i1", "divider", "Today"),
                new("i2", "message", "Hi, is there a way to export all of October's appointments to a spreadsheet? Our funder report is due Friday.", Time: "16:30", From: "customer"),
            ]),
        new(
            "c4802", 4802, "tyler", "Add a second clinic location",
            "email", "scheduling", "open", "hannah", Priority: false, Unread: false, Mention: true, "3h", null,
            [
                new("i1", "divider", "Today"),
                new("i2", "message", "We're opening a second room in Clifton in January. Can we run both locations from one Kitewing account, with separate booking pages?", Time: "13:05", From: "customer"),
                new("i3", "note", "@Jordan does the Clinic plan cover a second location, or is that the Group plan now?", Time: "13:22", Author: "hannah"),
            ]),
        new(
            "c4798", 4798, "diane", "Booking page shows the wrong time zone",
            "chat", "scheduling", "snoozed", "jordan", Priority: false, Unread: false, Mention: false, "2d", "Monday at 9:00",
            [
                new("i1", "divider", "Tuesday, Nov 10"),
                new("i2", "message", "Our booking page shows London time for some visitors. We're in Lyon.", Time: "10:14", From: "customer"),
                new("i3", "message", "The page follows each visitor's device. I've set a fixed clinic time zone for you; could you check it again on Monday?", Time: "10:31", From: "agent", Author: "jordan", Status: "seen"),
                new("i4", "event", "Snoozed until Monday at 9:00", Time: "10:32"),
            ]),
        new(
            "c4790", 4790, "andre", "Intake form uploads failing on iPhone",
            "email", "messaging", "closed", "jordan", Priority: false, Unread: false, Mention: false, "1d", null,
            [
                new("i1", "divider", "Yesterday"),
                new("i2", "message", "Patients can't upload insurance cards from iPhone on the intake form.", Time: "08:50", From: "customer"),
                new("i3", "message", "Fixed in today's release: photos in the HEIC format now convert on upload. Thanks for flagging it!", Time: "14:05", From: "agent", Author: "jordan", Status: "emailed"),
                new("i4", "event", "Closed by you", Time: "14:06"),
            ]),
    ];
}
