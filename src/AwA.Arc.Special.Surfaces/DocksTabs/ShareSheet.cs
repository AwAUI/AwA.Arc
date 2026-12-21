using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Anchor alignment for <see cref="ShareSheet"/>.</summary>
public enum ShareSheetAlign
{
    /// <summary>Anchored at the button's top end corner (top right in LTR); the panel extends toward the start and downward.</summary>
    End,

    /// <summary>Anchored at the button's top start corner; the panel extends toward the end and downward.</summary>
    Start,

    /// <summary>Anchored at the button's center; the panel expands and collapses symmetrically around it.</summary>
    Center,
}

/// <summary>Which face of <see cref="ShareSheet"/>'s morphing surface is currently active.</summary>
public enum ShareSheetFaceKind
{
    /// <summary>The compact Share trigger pill button.</summary>
    Button,

    /// <summary>The expanded sharing panel (title, link/access card, channels, recipients, people, send).</summary>
    Panel,

    /// <summary>The post-send confirmation face (overlapping avatars with success badge, Undo and Done).</summary>
    Sent,
}

/// <summary>A suggested recipient in <see cref="ShareSheet"/>.</summary>
public sealed class ShareSheetPerson
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Role { get; set; }
    public Color? AccentColor { get; set; }

    /// <summary>Optional avatar bitmap; null draws the deterministic 3-color OKLCH gradient seeded by <see cref="Id"/>.</summary>
    public Bitmap? Avatar { get; set; }

    /// <summary>Optional user payload not read by <see cref="ShareSheet"/>.</summary>
    public object? Tag { get; set; }

    /// <summary>The first word of <see cref="Name"/>, shown under the avatar and in recipient chips.</summary>
    public string ShortName
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                return Id;
            }
            string trimmed = Name.Trim();
            int sp = trimmed.IndexOf(' ', StringComparison.Ordinal);
            return sp > 0 ? trimmed[..sp] : trimmed;
        }
    }

    /// <summary>The full display name: <see cref="Name"/>, or <see cref="Id"/> when blank.</summary>
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Id : Name;

    public string Initials
    {
        get
        {
            string trimmed = Name.Trim();
            if (trimmed.Length == 0) return "?";
            int sp = trimmed.IndexOf(' ', StringComparison.Ordinal);
            return sp > 0 && sp + 1 < trimmed.Length
                ? string.Concat(char.ToUpperInvariant(trimmed[0]), char.ToUpperInvariant(trimmed[sp + 1]))
                : new string(char.ToUpperInvariant(trimmed[0]), 1);
        }
    }

    public override string ToString() => DisplayName;
}

/// <summary>An access permission option for the shared link in <see cref="ShareSheet"/>.</summary>
public sealed class ShareSheetAccess
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public SvgDocument? Glyph { get; set; }

    public override string ToString() => !string.IsNullOrEmpty(Label) ? Label : Value;
}

/// <summary>A channel pill button (Email, Team chat, Feed, etc.) in <see cref="ShareSheet"/>.</summary>
public sealed class ShareSheetChannel
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string DoneLabel { get; set; } = "Done";
    public SvgDocument? Glyph { get; set; }

    public override string ToString() => !string.IsNullOrEmpty(Label) ? Label : Id;
}

/// <summary>Payload emitted when <see cref="ShareSheet"/> sends to selected people.</summary>
public sealed record ShareSheetSubmission(IReadOnlyList<ShareSheetPerson> People, ShareSheetAccess? Access);

/// <summary>
/// Customizable strings and screen-reader announcements for <see cref="ShareSheet"/>,
/// mirroring official <c>TKCode.Arc.ShareSheetLabels</c>.
/// </summary>
public sealed class ShareSheetLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ShareSheetLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static ShareSheetLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ShareSheetLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ShareSheetLabels();
        return new ShareSheetLabels
        {
            Title = name => string.IsNullOrEmpty(name)
                ? ArcLocalization.Text(localization, "arc.ShareSheet.TitleEmpty", "Share")
                : ArcLocalization.Text(localization, "arc.ShareSheet.Title", "Share \u201C{0}\u201D", name),
            Close = ArcLocalization.Text(localization, "arc.ShareSheet.Close", d.Close),
            Copy = ArcLocalization.Text(localization, "arc.ShareSheet.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.ShareSheet.Copied", d.Copied),
            CopyRetry = ArcLocalization.Text(localization, "arc.ShareSheet.CopyRetry", d.CopyRetry),
            CopyLink = ArcLocalization.Text(localization, "arc.ShareSheet.CopyLink", d.CopyLink),
            AccessList = ArcLocalization.Text(localization, "arc.ShareSheet.AccessList", d.AccessList),
            Channels = ArcLocalization.Text(localization, "arc.ShareSheet.Channels", d.Channels),
            ChannelFailed = ArcLocalization.Text(localization, "arc.ShareSheet.ChannelFailed", d.ChannelFailed),
            Recipients = ArcLocalization.Text(localization, "arc.ShareSheet.Recipients", d.Recipients),
            RecipientsHint = ArcLocalization.Text(localization, "arc.ShareSheet.RecipientsHint", d.RecipientsHint),
            People = ArcLocalization.Text(localization, "arc.ShareSheet.People", d.People),
            Remove = name => ArcLocalization.Text(localization, "arc.ShareSheet.Remove", "Remove {0}", name),
            Send = ArcLocalization.Text(localization, "arc.ShareSheet.Send", d.Send),
            SendTo = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ShareSheet.SendToOne", "Send to {0} person")
                : ArcLocalization.Text(localization, "arc.ShareSheet.SendToMany", "Send to {0} people"),
            Sending = ArcLocalization.Text(localization, "arc.ShareSheet.Sending", d.Sending),
            SendFailed = ArcLocalization.Text(localization, "arc.ShareSheet.SendFailed", d.SendFailed),
            SentTitle = people => people.Count switch
            {
                0 => ArcLocalization.Text(localization, "arc.ShareSheet.SentTitleNone", "Shared"),
                1 => ArcLocalization.Text(localization, "arc.ShareSheet.SentTitleOne", "Shared with {0}", people[0].DisplayName),
                2 => ArcLocalization.Text(localization, "arc.ShareSheet.SentTitleTwo", "Shared with {0} and {1}",
                    people[0].ShortName, people[1].ShortName),
                _ => ArcLocalization.Text(localization, "arc.ShareSheet.SentTitleMany", "Shared with {0} and {1} others",
                    people[0].ShortName, people.Count - 1),
            },
            SentDetail = access =>
            {
                if (access is null)
                {
                    return string.Empty;
                }
                string? description = access.Description;
                if (string.IsNullOrEmpty(description))
                {
                    return access.Label ?? string.Empty;
                }
                string lowered = char.ToLowerInvariant(description[0]) + description[1..];
                return string.IsNullOrEmpty(access.Label)
                    ? lowered
                    : ArcLocalization.Text(localization, "arc.ShareSheet.SentDetailWithLabel", "{0} \u00B7 {1}", access.Label, lowered);
            },
            Undo = ArcLocalization.Text(localization, "arc.ShareSheet.Undo", d.Undo),
            Done = ArcLocalization.Text(localization, "arc.ShareSheet.Done", d.Done),
            LinkCopiedAnnouncement = ArcLocalization.Text(localization, "arc.ShareSheet.LinkCopiedAnnouncement", d.LinkCopiedAnnouncement),
            CopyFailedAnnouncement = ArcLocalization.Text(localization, "arc.ShareSheet.CopyFailedAnnouncement", d.CopyFailedAnnouncement),
            AddedAnnouncement = name => ArcLocalization.Text(localization, "arc.ShareSheet.AddedAnnouncement", "Added {0}", name),
            RemovedAnnouncement = name => ArcLocalization.Text(localization, "arc.ShareSheet.RemovedAnnouncement", "Removed {0}", name),
            NobodyAnnouncement = ArcLocalization.Text(localization, "arc.ShareSheet.NobodyAnnouncement", d.NobodyAnnouncement),
            ChannelAnnouncement = (channel, result) => ArcLocalization.Text(
                localization, "arc.ShareSheet.ChannelAnnouncement", "{0}: {1}", channel, result),
            UndoneAnnouncement = ArcLocalization.Text(localization, "arc.ShareSheet.UndoneAnnouncement", d.UndoneAnnouncement),
        };
    }

    public Func<string, string> Title { get; set; } = static name => string.IsNullOrEmpty(name) ? "Share" : $"Share \u201C{name}\u201D";
    public string Close { get; set; } = "Close";
    public string Copy { get; set; } = "Copy";
    public string Copied { get; set; } = "Copied";
    public string CopyRetry { get; set; } = "Retry";
    public string CopyLink { get; set; } = "Copy link";
    public string AccessList { get; set; } = "Link access";
    public string Channels { get; set; } = "Post to";
    public string ChannelFailed { get; set; } = "Failed";
    public string Recipients { get; set; } = "Recipients";
    public string RecipientsHint { get; set; } = "Tap a person to add them";
    public string People { get; set; } = "Suggested people";
    public Func<string, string> Remove { get; set; } = static name => $"Remove {name}";
    public string Send { get; set; } = "Send";
    public Func<int, string> SendTo { get; set; } = static count => count == 1 ? "Send to {0} person" : "Send to {0} people";
    public string Sending { get; set; } = "Sending";
    public string SendFailed { get; set; } = "Not sent. Check the connection and try again.";

    public Func<IReadOnlyList<ShareSheetPerson>, string> SentTitle { get; set; } = static people => people.Count switch
    {
        0 => "Shared",
        1 => $"Shared with {people[0].DisplayName}",
        2 => $"Shared with {people[0].ShortName} and {people[1].ShortName}",
        _ => $"Shared with {people[0].ShortName} and {people.Count - 1} others",
    };

    public Func<ShareSheetAccess?, string> SentDetail { get; set; } = static access =>
    {
        if (access is null)
        {
            return string.Empty;
        }
        string? description = access.Description;
        if (string.IsNullOrEmpty(description))
        {
            return access.Label ?? string.Empty;
        }
        string lowered = char.ToLowerInvariant(description[0]) + description[1..];
        return string.IsNullOrEmpty(access.Label) ? lowered : $"{access.Label} \u00B7 {lowered}";
    };

    public string Undo { get; set; } = "Undo";
    public string Done { get; set; } = "Done";

    public string LinkCopiedAnnouncement { get; set; } = "Link copied to the clipboard";
    public string CopyFailedAnnouncement { get; set; } = "The link could not be copied";
    public Func<string, string> AddedAnnouncement { get; set; } = static name => $"Added {name}";
    public Func<string, string> RemovedAnnouncement { get; set; } = static name => $"Removed {name}";
    public string NobodyAnnouncement { get; set; } = "Add at least one person first";
    public Func<string, string, string> ChannelAnnouncement { get; set; } = static (channel, result) => $"{channel}: {result}";
    public string UndoneAnnouncement { get; set; } = "Share taken back; nothing went out";
}

internal enum ShareSheetCopyState
{
    Idle,
    Copied,
    Failed,
}

internal enum ShareSheetChannelState
{
    Idle,
    Pending,
    Done,
    Failed,
}

/// <summary>
/// Morphing share button and sharing sheet matching official Arc <c>ShareSheet</c> 1:1:
/// a pill trigger that springs into a 384 px floating panel (or a draggable bottom sheet on viewports &lt;= 520 px)
/// featuring scheme-stripped copyable link with green "Copied" / "Retry" pill, collapsible access-level accordion,
/// async spinning channel pills, deterministic OKLCH-seeded quick-share avatars with flying-avatar recipient chips
/// and accent selection rings/check badges, rolling Send count button with stiff-spring empty-recipients shake,
/// and a 304 px post-send confirmation card with overlapping avatars, Undo, and Done.
/// All continuous motion runs via <see cref="DrawingSurface"/> + <see cref="Element.SetStyleOverride"/> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class ShareSheet : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly IReadOnlyList<ShareSheetPerson> s_defaultPeople =
    [
        new ShareSheetPerson { Id = "lena", Name = "Lena Okoro", Role = "Design" },
        new ShareSheetPerson { Id = "tobias", Name = "Tobias Hahn", Role = "Engineering" },
        new ShareSheetPerson { Id = "priya", Name = "Priya Raman", Role = "Product" },
        new ShareSheetPerson { Id = "mateo", Name = "Mateo Silva", Role = "Motion" },
        new ShareSheetPerson { Id = "yuki", Name = "Yuki Tanaka", Role = "Research" },
    ];

    private static readonly IReadOnlyList<ShareSheetAccess> s_defaultAccess =
    [
        new ShareSheetAccess { Value = "private", Label = "Private", Description = "Only the people you add", Glyph = ArcIcons.Lock },
        new ShareSheetAccess { Value = "workspace", Label = "Harbor Studio", Description = "Everyone in the workspace can comment", Glyph = ArcIcons.Users },
        new ShareSheetAccess { Value = "public", Label = "Public link", Description = "Anyone with the link can view", Glyph = ArcIcons.Globe },
    ];

    private static readonly IReadOnlyList<ShareSheetChannel> s_defaultChannels =
    [
        new ShareSheetChannel { Id = "email", Label = "Email", DoneLabel = "Sent", Glyph = ArcIcons.Mail },
        new ShareSheetChannel { Id = "chat", Label = "Chat", DoneLabel = "Posted", Glyph = ArcIcons.MessageCircle },
        new ShareSheetChannel { Id = "feed", Label = "Feed", DoneLabel = "Shared", Glyph = ArcIcons.Send },
    ];

    // Discrete states (mutated ONLY on user actions / async completions, NEVER in animation frames)
    private readonly State<ShareSheetFaceKind> _face = new(ShareSheetFaceKind.Button);
    private readonly State<bool> _isSheetMode = new(false);
    private readonly State<bool> _accessListOpen = new(false);
    private readonly State<string?> _accessValue = new((string?)null);
    private readonly State<ShareSheetCopyState> _copyState = new(ShareSheetCopyState.Idle);
    private readonly State<bool> _isSending = new(false);
    private readonly State<string?> _errorMessage = new((string?)null);
    private readonly State<string> _announcement = new("");
    private readonly State<int> _revision = new(0);

    // Selected recipients & per-channel async states
    private readonly List<ShareSheetPerson> _picked = new();
    private readonly Dictionary<string, ShareSheetChannelState> _channelStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _channelGenerations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IDisposable> _channelTimers = new(StringComparer.Ordinal);
    private ShareSheetSubmission? _lastSubmission;

    // Motion engine & timers
    private readonly ShareSheetAnimator _anim = new();
    private IDisposable? _animTimer;
    private IDisposable? _copyTimer;
    private TimeSpan? _lastAnimClock;
    private CancellationTokenSource _lifetimeCts = new();
    private int _copyGeneration;

    // Element refs for zero-DOM-rebuild imperative style updates & DrawingSurface repaints
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _triggerSizerRef = new();
    private readonly Ref<Element> _scrimRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _surfacePaintRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _grabberRef = new();
    private readonly Ref<Element> _buttonFaceRef = new();
    private readonly Ref<Element> _triggerBtnRef = new();
    private readonly Ref<Element> _panelFaceRef = new();
    private readonly Ref<Element> _sentFaceRef = new();
    private readonly Ref<Element> _copyBtnRef = new();
    private readonly Ref<Element> _accessRowRef = new();
    private readonly Ref<Element> _accessChevronRef = new();
    private readonly Ref<Element> _accessListSlotRef = new();
    private readonly Ref<Element> _accessListInnerRef = new();
    private readonly Ref<Element> _recipientsRef = new();
    private readonly Ref<Element> _hintRef = new();
    private readonly Ref<Element> _chipsRowRef = new();
    private readonly Ref<Element> _flightsLayerRef = new();
    private readonly Ref<Element> _sendBtnRef = new();
    private readonly Ref<Element> _sendSpinnerRef = new();
    private readonly Ref<Element> _rollCurrentRef = new();
    private readonly Ref<Element> _rollLeavingRef = new();
    private readonly Ref<Element> _sentAvatarsRef = new();
    private readonly Ref<Element> _doneBtnRef = new();
    private readonly Ref<Element> _closeBtnRef = new();

    private readonly List<Ref<Element>> _accessOptionRefs = new();
    private readonly List<Ref<Element>> _channelSpinnerRefs = new();
    private readonly List<Ref<Element>> _personBtnRefs = new();
    private readonly List<Ref<Element>> _personAvatarRefs = new();
    private readonly Dictionary<string, Ref<Element>> _chipFillRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _chipAvatarRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _chipWrapRefs = new(StringComparer.Ordinal);

    private UIRoot? _subscribedRoot;
    private bool _hasMounted;
    private bool _unmounted;
    private bool _triggerHovered;
    private bool _sendHovered;
    private bool? _lastControlledOpen;
    private bool _syncingControlledOpen;
    private string? _lastAccessProp;
    private bool _userPickedAccess;
    private bool _pendingFocusPanel;
    private bool _pendingFocusAccessList;
    private bool _pendingFocusAccessRow;
    private bool _pendingFocusSentDone;
    private bool _pendingFocusTrigger;
    private readonly List<string> _pendingFlightPersonIds = new();
    private bool _pendingResetAfterClose;

    // Bottom sheet grabber drag state
    private bool _draggingSheet;
    private float _dragStartClientY;
    private double _dragOriginOffset;
    private float _dragLastY;
    private TimeSpan _dragLastTime;
    private double _dragVelocityY;

    // ────────────────────────── Public API (100% Backwards-Compatible + Official TKCode.Arc Surface) ──────────────────────────

    /// <summary>The people offered for quick picking. Null uses defaults; an explicit empty list hides the people/recipients section.</summary>
    public IReadOnlyList<ShareSheetPerson>? People { get; set; }

    /// <summary>The access levels under the link. Null uses defaults; an explicit empty list hides the access row.</summary>
    public IReadOnlyList<ShareSheetAccess>? AccessLevels { get; set; }

    /// <summary>The channel pill buttons under the link card. Null uses defaults; an explicit empty list hides the channels row.</summary>
    public IReadOnlyList<ShareSheetChannel>? Channels { get; set; }

    /// <summary>The item's name, shown in the heading via <see cref="ShareSheetLabels.Title"/>.</summary>
    public string Title { get; set; } = "Q4 Design System";

    /// <summary>The URL to share; null or empty hides the link row.</summary>
    public string? Link { get; set; } = "https://arc.design/s/q4-system";

    /// <summary>The Share trigger button's label (default <c>"Share"</c>).</summary>
    public string Label { get; set; } = "Share";

    /// <summary>The 24 × 24 stroked glyph before the trigger label; null shows text alone.</summary>
    public SvgDocument? Glyph { get; set; } = ArcIcons.Share;

    /// <summary>Selected <see cref="ShareSheetAccess.Value"/>; null or unknown falls back to the first access level.</summary>
    public string? Access { get; set; }

    /// <summary>Raised when the user picks a different access level.</summary>
    public Action<string?>? OnAccessChanged { get; set; }

    /// <summary>Where the floating panel is anchored to the trigger button.</summary>
    public ShareSheetAlign Align { get; set; } = ShareSheetAlign.Start;

    /// <summary>Whether viewports &lt;= 520 px render as a draggable bottom sheet with dimmed scrim (default <c>true</c>).</summary>
    public bool SheetOnPhones { get; set; } = true;

    /// <summary>Optional controlled open state.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Raised when the open state changes.</summary>
    public Action<bool>? OnOpenChanged { get; set; }

    /// <summary>Optional async handler awaited when Send is clicked; throwing shows <see cref="ShareSheetLabels.SendFailed"/> and keeps the panel open.</summary>
    public Func<ShareSheetSubmission, CancellationToken, Task>? SendHandler { get; set; }

    /// <summary>Optional async handler awaited when a channel button is clicked; throwing displays <see cref="ShareSheetLabels.ChannelFailed"/>.</summary>
    public Func<ShareSheetChannel, CancellationToken, Task>? ChannelHandler { get; set; }

    /// <summary>Optional clipboard copy override (returns <c>false</c> to simulate clipboard refusal and show <c>"Retry"</c>).</summary>
    public Func<string, Task<bool>>? ClipboardCopyHandler { get; set; }

    /// <summary>Customizable labels and screen-reader announcements.</summary>
    private ShareSheetLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ShareSheetLabels Labels
    {
        get => _labelsOverride ?? ShareSheetLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private ShareSheetLabels EffectiveLabels =>
        _labelsOverride ?? ShareSheetLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.Tokens"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Whether clicking outside the floating panel folds it back (default <c>true</c>).</summary>
    public bool CloseOnOutsideClick { get; set; } = true;

    /// <summary>Raised after Copy puts the link on the clipboard.</summary>
    public Action<string, ShareSheetAccess?>? OnLinkCopied { get; set; }

    /// <summary>Raised after a channel finishes posting successfully.</summary>
    public Action<ShareSheetChannel>? OnChannelShared { get; set; }

    /// <summary>Raised after Send succeeds.</summary>
    public Action<ShareSheetSubmission>? OnSent { get; set; }

    /// <summary>Raised when Undo on the confirmation takes the last send back.</summary>
    public Action<ShareSheetSubmission>? OnSendUndone { get; set; }

    /// <summary>Optional callback delivering this component instance once mounted.</summary>
    public Action<ShareSheet>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ────────────────────────── Public Imperative State & Methods ──────────────────────────

    /// <summary>Whether the panel or confirmation is currently open.</summary>
    public bool IsCurrentlyOpen => _face.Peek() != ShareSheetFaceKind.Button;

    /// <summary>Currently active face (<see cref="ShareSheetFaceKind.Button"/>, <see cref="ShareSheetFaceKind.Panel"/>, or <see cref="ShareSheetFaceKind.Sent"/>).</summary>
    public ShareSheetFaceKind CurrentFace => _face.Peek();

    /// <summary>True while <see cref="SendHandler"/> is running.</summary>
    public bool IsSending => _isSending.Peek();

    /// <summary>True when presenting as a bottom sheet at or below the 520 px breakpoint.</summary>
    public bool IsBottomSheetMode => _isSheetMode.Peek();

    /// <summary>The people currently picked, in pick order.</summary>
    public IReadOnlyList<ShareSheetPerson> SelectedPeople => _picked;

    /// <summary>The access level currently in effect.</summary>
    public ShareSheetAccess? ChosenAccess => ResolveChosenAccess(EffectiveAccessLevels());

    /// <summary>The latest screen-reader polite announcement.</summary>
    public string LastAnnouncement => _announcement.Peek();

    // Inspection helpers for fidelity tests
    internal Size CurrentSurfaceSize => new((float)_anim.Width, (float)_anim.Height);
    internal double CurrentSurfaceRadius => _anim.Radius;
    internal double CurrentShakeX => _anim.ShakeX;
    internal double CurrentSheetOffsetY => _anim.SheetOffsetY;
    internal double CurrentAccessListHeight => _anim.AccessListHeight;
    internal double CurrentChevronDegrees => _anim.ChevronDegrees;
    internal int ActiveFlightCount => _anim.Flights.Count;
    internal ShareSheetCopyState CurrentCopyState => _copyState.Peek();
    internal ShareSheetFaceAnim FaceSnapshot(ShareSheetFaceKind kind) => _anim.FaceFor(kind);
    internal ShareSheetChannelState GetChannelState(string id)
        => _channelStates.TryGetValue(id, out var st) ? st : ShareSheetChannelState.Idle;

    /// <summary>Opens the sharing panel.</summary>
    public void Open()
    {
        if (_face.Peek() != ShareSheetFaceKind.Button)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        bool useSheet = ShouldUseBottomSheet();

        _isSheetMode.Value = useSheet;
        _errorMessage.Value = null;
        _accessListOpen.Value = false;
        _anim.SetAccessListOpen(false, 0.0, motion, animate: false);

        if (useSheet)
        {
            _face.Value = ShareSheetFaceKind.Panel;
            _anim.ButtonFace.JumpRest(visible: false);
            _anim.PanelFace.JumpRest(visible: true);
            _anim.SentFace.JumpRest(visible: false);
            double hiddenY = EstimateBottomSheetHiddenOffset();
            _anim.OpenSheet(hiddenY, motion);
        }
        else
        {
            var prev = _face.Peek();
            _face.Value = ShareSheetFaceKind.Panel;
            _anim.SurfaceSpring = ShareSheetTokens.GrowSpring;
            _anim.TransitionFace(prev, ShareSheetFaceKind.Panel, ShareSheetFaceSwap.Scale, +1, motion);
        }

        _pendingFocusPanel = true;
        NotifyOpenChanged(true);
        EnsureAnimRunning();
    }

    /// <summary>Folds the panel or confirmation back into the trigger button.</summary>
    public void Close(bool focusTrigger = true)
    {
        var current = _face.Peek();
        if (current == ShareSheetFaceKind.Button)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        _accessListOpen.Value = false;
        _anim.SetAccessListOpen(false, 0.0, motion, animate: false);
        _anim.LandAllFlights();

        bool hadSent = _lastSubmission is not null;
        if (_isSheetMode.Peek())
        {
            double hiddenY = EstimateBottomSheetHiddenOffset();
            _anim.CloseSheet(hiddenY, _dragVelocityY, motion);
            _dragVelocityY = 0.0;
            _isSheetMode.Value = false;
            _face.Value = ShareSheetFaceKind.Button;
            _anim.ButtonFace.JumpRest(visible: true);
            _anim.PanelFace.JumpRest(visible: false);
            _anim.SentFace.JumpRest(visible: false);
            if (hadSent)
            {
                ResetAfterSend();
            }
        }
        else
        {
            _face.Value = ShareSheetFaceKind.Button;
            _anim.SurfaceSpring = ShareSheetTokens.FoldSpring;
            _anim.TransitionFace(current, ShareSheetFaceKind.Button, ShareSheetFaceSwap.Scale, -1, motion);
            if (hadSent)
            {
                if (motion == ArcMotionLevel.Off)
                {
                    ResetAfterSend();
                }
                else
                {
                    _pendingResetAfterClose = true;
                }
            }
        }

        _pendingFocusTrigger = focusTrigger;
        NotifyOpenChanged(false);
        EnsureAnimRunning();
    }

    /// <summary>Adds <paramref name="person"/> to the recipients list.</summary>
    public void Pick(ShareSheetPerson person)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (_isSending.Peek())
        {
            return;
        }
        var people = EffectivePeople();
        int idx = FindPersonIndex(people, person.Id);
        if (idx < 0 || FindPersonIndex(_picked, person.Id) >= 0)
        {
            return;
        }

        var canonical = people[idx];
        _picked.Add(canonical);
        _errorMessage.Value = null;

        var motion = EffectiveMotionLevel;
        bool open = IsCurrentlyOpen;
        bool full = open && motion == ArcMotionLevel.Full;
        bool fading = open && motion != ArcMotionLevel.Off;

        var chipAnim = new ShareSheetChipAnim();
        chipAnim.StartIntro(flies: full, fades: fading);
        _anim.ChipAnims[canonical.Id] = chipAnim;
        if (full)
        {
            _pendingFlightPersonIds.Add(canonical.Id);
        }

        if (idx < _anim.PersonAnims.Count)
        {
            _anim.PersonAnims[idx].SetPicked(true, motion, animate: open);
        }
        _anim.SetHintVisible(_picked.Count == 0, motion, animate: open);
        _anim.RollSendCount(_picked.Count, motion, animate: open);

        Announce(EffectiveLabels.AddedAnnouncement(canonical.DisplayName));
        _revision.Update(v => v + 1);
        EnsureAnimRunning();
    }

    /// <summary>Removes <paramref name="person"/> from the recipients list.</summary>
    public void Unpick(ShareSheetPerson person)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (_isSending.Peek())
        {
            return;
        }
        int pickedIdx = FindPersonIndex(_picked, person.Id);
        if (pickedIdx < 0)
        {
            return;
        }

        var removed = _picked[pickedIdx];
        double removedWidth = 0.0;
        if (_chipWrapRefs.TryGetValue(removed.Id, out var removedRef) && removedRef.Current is { } remEl)
        {
            var rr = remEl.GetBoundingClientRect();
            if (rr.IsFinite && rr.Width > 0)
            {
                removedWidth = rr.Width + ShareSheetTokens.ChipGap;
            }
        }

        _picked.RemoveAt(pickedIdx);
        _anim.Flights.Remove(removed.Id);
        _anim.ChipAnims.Remove(removed.Id);
        _errorMessage.Value = null;

        var motion = EffectiveMotionLevel;
        bool open = IsCurrentlyOpen;

        // Reflow following chips on a spring (Full motion)
        if (open && motion == ArcMotionLevel.Full && removedWidth > 1.0)
        {
            for (int i = pickedIdx; i < _picked.Count; i++)
            {
                string followId = _picked[i].Id;
                if (!_anim.ChipAnims.TryGetValue(followId, out var followAnim))
                {
                    followAnim = new ShareSheetChipAnim();
                    _anim.ChipAnims[followId] = followAnim;
                }
                followAnim.KickReflow(removedWidth);
            }
        }

        var people = EffectivePeople();
        int idx = FindPersonIndex(people, removed.Id);
        if (idx >= 0 && idx < _anim.PersonAnims.Count)
        {
            _anim.PersonAnims[idx].SetPicked(false, motion, animate: open);
        }
        _anim.SetHintVisible(_picked.Count == 0, motion, animate: open);
        _anim.RollSendCount(_picked.Count, motion, animate: open);

        Announce(EffectiveLabels.RemovedAnnouncement(removed.DisplayName));
        _revision.Update(v => v + 1);
        EnsureAnimRunning();
    }

    /// <summary>Toggles whether <paramref name="person"/> is in the recipients list.</summary>
    public void TogglePerson(ShareSheetPerson person)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (FindPersonIndex(_picked, person.Id) >= 0)
        {
            Unpick(person);
        }
        else
        {
            Pick(person);
        }
    }

    /// <summary>Selects the given access level.</summary>
    public void ChooseAccess(ShareSheetAccess access)
    {
        ArgumentNullException.ThrowIfNull(access);
        _userPickedAccess = true;
        _accessValue.Value = access.Value;
        OnAccessChanged?.Invoke(access.Value);
        SetAccessListOpen(false, focusRow: true);
    }

    /// <summary>Opens or closes the inline access-level accordion.</summary>
    public void SetAccessListOpen(bool open, bool focusList = false, bool focusRow = false)
    {
        if (_accessListOpen.Peek() == open)
        {
            return;
        }
        _accessListOpen.Value = open;
        double listH = open ? MeasureOrEstimateAccessListHeight(EffectiveAccessLevels()) : 0.0;
        _anim.SetAccessListOpen(open, listH, EffectiveMotionLevel, animate: true);
        if (open && focusList)
        {
            _pendingFocusAccessList = true;
        }
        else if (!open && focusRow)
        {
            _pendingFocusAccessRow = true;
        }
        EnsureAnimRunning();
    }

    // ────────────────────────── Lifecycle & Helpers ──────────────────────────

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.PeekTokens().MotionLevel;

    private IReadOnlyList<ShareSheetPerson> EffectivePeople() => People ?? s_defaultPeople;

    private IReadOnlyList<ShareSheetAccess> EffectiveAccessLevels() => AccessLevels ?? s_defaultAccess;

    private IReadOnlyList<ShareSheetChannel> EffectiveChannels() => Channels ?? s_defaultChannels;

    private ShareSheetAccess? ResolveChosenAccess(IReadOnlyList<ShareSheetAccess> levels)
    {
        if (levels.Count == 0)
        {
            return null;
        }
        string? wanted = _userPickedAccess ? _accessValue.Peek() : (Access ?? _accessValue.Peek());
        if (!string.IsNullOrEmpty(wanted))
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (string.Equals(levels[i].Value, wanted, StringComparison.Ordinal))
                {
                    return levels[i];
                }
            }
        }
        return levels[0];
    }

    /// <summary>Strips the URL scheme (<c>https://</c>) for display, matching official <c>ShareSheetPanelFace.Display</c>.</summary>
    internal static string DisplayLink(string? link)
    {
        if (string.IsNullOrEmpty(link))
        {
            return string.Empty;
        }
        int at = link.IndexOf("://", StringComparison.Ordinal);
        return at >= 0 ? link[(at + 3)..] : link;
    }

    /// <summary>Splits <c>"Send to {0} people"</c> into prefix and suffix around the rolling digit.</summary>
    internal static void SplitFormat(string format, out string before, out string after)
    {
        int at = format.IndexOf("{0}", StringComparison.Ordinal);
        if (at < 0)
        {
            before = format + " ";
            after = string.Empty;
            return;
        }
        before = format[..at];
        after = format[(at + 3)..];
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        StopAnimTimer();
        _copyTimer?.Dispose();
        _copyTimer = null;
        foreach (var kvp in _channelTimers)
        {
            kvp.Value.Dispose();
        }
        _channelTimers.Clear();
        try
        {
            _lifetimeCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
        _lifetimeCts.Dispose();
        SyncRootSubscriptions(false);
    }

    // ────────────────────────── Build (Persistent 3-Face Surface, Zero Per-Frame Rebuilds) ──────────────────────────

    protected override Node Build()
    {
        _ = _labelsOverride is null ? ShareSheetLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var tokens = ArcThemeManager.Tokens;
        var palette = ShareSheetTokens.ResolvePalette(tokens);
        var motion = MotionLevel ?? tokens.MotionLevel;

        var people = EffectivePeople();
        var accessLevels = EffectiveAccessLevels();
        var channels = EffectiveChannels();

        // Track external Access prop changes without mutating State inside Build()
        if (!string.Equals(_lastAccessProp, Access, StringComparison.Ordinal))
        {
            _lastAccessProp = Access;
            _userPickedAccess = false;
        }

        // Prune any picked people that are no longer in People
        for (int i = _picked.Count - 1; i >= 0; i--)
        {
            if (FindPersonIndex(people, _picked[i].Id) < 0)
            {
                _picked.RemoveAt(i);
            }
        }

        var face = _face.Value;
        bool sheetMode = _isSheetMode.Value;
        bool accessOpen = _accessListOpen.Value;
        var copyState = _copyState.Value;
        bool sending = _isSending.Value;
        string? errorMsg = _errorMessage.Value;
        _ = _accessValue.Value;
        _ = _revision.Value;

        var chosenAccess = ResolveChosenAccess(accessLevels);

        // Ensure per-item ref pools match counts cleanly without recreating existing refs
        EnsureRefCount(_accessOptionRefs, accessLevels.Count);
        EnsureRefCount(_channelSpinnerRefs, channels.Count);
        EnsureRefCount(_personBtnRefs, people.Count);
        EnsureRefCount(_personAvatarRefs, people.Count);
        _anim.EnsurePersonCount(people.Count);

        // First-mount animator initialization (no State writes inside Build!)
        if (!_hasMounted)
        {
            _hasMounted = true;
            for (int i = 0; i < people.Count; i++)
            {
                bool picked = FindPersonIndex(_picked, people[i].Id) >= 0;
                _anim.PersonAnims[i].SetPicked(picked, motion, animate: false);
            }
            _anim.SetHintVisible(_picked.Count == 0, motion, animate: false);
            _anim.RollSendCount(_picked.Count, motion, animate: false);

            var initSize = MeasureOrEstimateFaceSize(face, people, accessLevels, channels, accessOpen, errorMsg);
            double initR = RadiusForFace(face);
            _anim.SyncSurfaceTarget(initSize.Width, initSize.Height, initR, ShareSheetTokens.GrowSpring, motion, jump: true);
            _anim.SyncSurfaceLook(ResolveSurfaceFill(tokens, palette, face), face != ShareSheetFaceKind.Button, motion, jump: true);
            _anim.ButtonFace.JumpRest(face == ShareSheetFaceKind.Button);
            _anim.PanelFace.JumpRest(face == ShareSheetFaceKind.Panel);
            _anim.SentFace.JumpRest(face == ShareSheetFaceKind.Sent);
        }

        double maxAllowedW = ResolveMaxFloatingWidth();
        double panelWidth = Math.Min(ShareSheetTokens.PanelWidth, maxAllowedW);
        double sentWidth = Math.Min(ShareSheetTokens.SentWidth, maxAllowedW);

        // Hidden flow sizer preserves the exact Share trigger footprint in parent layout
        var triggerSizer = BuildTriggerFlowSizer(tokens);

        // Three persistent faces inside the morphing stage (zero DOM rebuilds during transitions)
        Node buttonFace = BuildButtonFace(tokens);
        Node panelFace = BuildPanelFace(people, accessLevels, channels, chosenAccess, accessOpen, copyState, sending, errorMsg, panelWidth, sheetMode, tokens, palette);
        Node sentFace = BuildSentFace(sentWidth, sheetMode, tokens, palette);

        // Persistent DrawingSurface for morphing floating surface (shadows + OKLab fill + hairline)
        var surfacePaint = new DrawingSurface(PaintSurfaceLayer)
        {
            Ref = _surfacePaintRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        surfacePaint.Attributes["aria-hidden"] = "true";

        // Persistent DrawingSurface for flying avatars (sits above stage so scroll clip never cuts flights)
        var flightsLayer = new DrawingSurface(PaintFlightsLayer)
        {
            Ref = _flightsLayerRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;z-index:25;",
        };
        flightsLayer.Attributes["aria-hidden"] = "true";

        var stage = new Div
        {
            Ref = _stageRef,
            Style = sheetMode
                ? "position:relative;width:100%;overflow:visible;"
                : "position:absolute;inset:0;overflow:visible;",
            Children = [buttonFace, panelFace, sentFace],
        };

        var surfaceChildren = new NodeList(sheetMode ? 4 : 3);
        if (!sheetMode)
        {
            surfaceChildren.Add(surfacePaint);
        }
        else
        {
            surfaceChildren.Add(BuildGrabberRow(tokens));
        }
        surfaceChildren.Add(stage);
        surfaceChildren.Add(flightsLayer);

        string surfaceStyle = sheetMode
            ? FormattableString.Invariant(
                $"position:fixed;left:{ShareSheetTokens.SheetMargin:0}px;right:{ShareSheetTokens.SheetMargin:0}px;bottom:{ShareSheetTokens.SheetMargin:0}px;z-index:91;border-radius:{ShareSheetTokens.PanelRadius:0}px;background:{ArcSpecialParts.CssColor(tokens.SurfaceRaised)};box-shadow:{tokens.ShadowFloating};overflow:hidden;")
            : BuildFloatingSurfaceBaseStyle();

        var surface = new Div
        {
            Ref = _surfaceRef,
            Style = surfaceStyle,
            OnKeyDown = HandleSurfaceKeyDown,
            Children = surfaceChildren,
        };
        surface.Attributes["data-slot"] = "arc-share-sheet-panel";
        surface.Attributes["data-face"] = FaceName(face);
        surface.Attributes["data-mode"] = sheetMode ? "sheet" : "floating";

        // Bottom-sheet dimmed scrim backdrop (always mounted when sheetMode active)
        var scrim = new Div
        {
            Ref = _scrimRef,
            Style = FormattableString.Invariant(
                $"position:fixed;inset:0;z-index:90;background:{ArcSpecialParts.CssColor(tokens.Scrim)};{(sheetMode ? "visibility:visible;pointer-events:auto;" : "visibility:hidden;pointer-events:none;opacity:0;")}"),
            OnClick = _ => Close(focusTrigger: true),
        };
        scrim.Attributes["data-slot"] = "arc-share-sheet-scrim";

        // Screen-reader polite status line
        var liveStatus = new UIText(_announcement.Value)
        {
            Style = "position:absolute;width:1px;height:1px;opacity:0;overflow:hidden;pointer-events:none;",
        };
        liveStatus.Attributes["aria-live"] = "polite";
        liveStatus.Attributes["data-slot"] = "arc-share-sheet-status";

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant($"position:relative;display:inline-block;height:{ShareSheetTokens.TriggerHeight:0}px;overflow:visible;"),
            Children = [triggerSizer, scrim, surface, liveStatus],
        };

        string stateAttr = face switch
        {
            ShareSheetFaceKind.Sent => "confirmed",
            ShareSheetFaceKind.Panel => "open",
            _ => "closed",
        };

        var styled = ArcSpecialParts.Style(root, "arc-share-sheet", null, Class, Rest);
        styled.Attributes["data-state"] = stateAttr;
        styled.Attributes["data-face"] = FaceName(face);
        styled.Attributes["data-align"] = Align switch
        {
            ShareSheetAlign.End => "end",
            ShareSheetAlign.Center => "center",
            _ => "start",
        };

        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            return null;
        });

        UseEffect(() =>
        {
            if (IsOpen is { } controlled && (!_lastControlledOpen.HasValue || _lastControlledOpen.Value != controlled))
            {
                _lastControlledOpen = controlled;
                if (!_syncingControlledOpen)
                {
                    bool currentlyOpen = _face.Peek() != ShareSheetFaceKind.Button;
                    if (controlled && !currentlyOpen)
                    {
                        Open();
                    }
                    else if (!controlled && currentlyOpen)
                    {
                        Close(focusTrigger: false);
                    }
                }
            }
            return null;
        }, IsOpen);

        UseEffect(() =>
        {
            SyncRootSubscriptions(face != ShareSheetFaceKind.Button && !sheetMode);
            if (!sheetMode)
            {
                SyncTargetGeometryAndAppearance(face, people, accessLevels, channels, accessOpen, errorMsg, tokens, palette, motion, jump: false);
            }
            else if (accessOpen)
            {
                _anim.SetAccessListOpen(true, MeasureOrEstimateAccessListHeight(accessLevels), motion, animate: true);
            }

            if (_pendingFlightPersonIds.Count > 0)
            {
                for (int i = 0; i < _pendingFlightPersonIds.Count; i++)
                {
                    TryStartAvatarFlight(_pendingFlightPersonIds[i], people);
                }
                _pendingFlightPersonIds.Clear();
            }

            UpdateSpinnerActivity();
            ApplyAnimVisuals();
            ApplyPendingFocus(accessLevels);
            return null;
        }, face, sheetMode, accessOpen, copyState, sending, errorMsg, _accessValue.Value, _revision.Value, Align, tokens.IsDark, tokens.AccentPreset, motion, people.Count, accessLevels.Count, channels.Count, Title, Link, Label);

        return styled;
    }

    private Node BuildTriggerFlowSizer(ArcDesignTokens tokens)
    {
        var items = new NodeList(2);
        if (Glyph is not null)
        {
            items.Add(new Div
            {
                Style = FormattableString.Invariant($"width:{ShareSheetTokens.GlyphSize:0}px;height:{ShareSheetTokens.GlyphSize:0}px;flex-shrink:0;"),
            });
        }
        items.Add(new UIText(Label)
        {
            Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;font-weight:500;white-space:nowrap;"),
        });

        var sizer = new Div
        {
            Ref = _triggerSizerRef,
            Class = "inline-flex items-center select-none pointer-events-none",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.TriggerHeight:0}px;padding:0 {ShareSheetTokens.TriggerPaddingRight:0}px 0 {ShareSheetTokens.TriggerPaddingLeft:0}px;gap:{ShareSheetTokens.GlyphGap:0}px;visibility:hidden;"),
            Children = items,
        };
        sizer.Attributes["aria-hidden"] = "true";
        return sizer;
    }

    private Node BuildButtonFace(ArcDesignTokens tokens)
    {
        var items = new NodeList(2);
        if (Glyph is not null)
        {
            items.Add(StyledGlyph(Glyph, ShareSheetTokens.GlyphSize));
        }
        items.Add(new UIText(Label)
        {
            Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;font-weight:500;white-space:nowrap;"),
        });

        var btn = new UIButton
        {
            Ref = _triggerBtnRef,
            Class = "inline-flex w-full items-center justify-center rounded-pill bg-transparent cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.TriggerHeight:0}px;padding:0 {ShareSheetTokens.TriggerPaddingRight:0}px 0 {ShareSheetTokens.TriggerPaddingLeft:0}px;gap:{ShareSheetTokens.GlyphGap:0}px;border:none;background:transparent;color:{ArcSpecialParts.CssColor(tokens.Background)};"),
            OnClick = _ =>
            {
                if (IsCurrentlyOpen) Close(focusTrigger: true);
                else Open();
            },
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _triggerHovered = true;
                    UpdateTriggerHoverFill();
                }
            },
            OnPointerLeave = _ =>
            {
                if (_triggerHovered)
                {
                    _triggerHovered = false;
                    UpdateTriggerHoverFill();
                }
            },
            Children = items,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = Label;
        btn.Attributes["aria-expanded"] = IsCurrentlyOpen ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-share-sheet-trigger";

        var face = new Div
        {
            Ref = _buttonFaceRef,
            Style = "position:absolute;top:0;left:0;width:100%;",
            Children = [btn],
        };
        face.Attributes["data-face"] = "button";
        return face;
    }

    private Node BuildPanelFace(
        IReadOnlyList<ShareSheetPerson> people,
        IReadOnlyList<ShareSheetAccess> accessLevels,
        IReadOnlyList<ShareSheetChannel> channels,
        ShareSheetAccess? chosenAccess,
        bool accessOpen,
        ShareSheetCopyState copyState,
        bool sending,
        string? errorMsg,
        double panelWidth,
        bool sheetMode,
        ArcDesignTokens tokens,
        ShareSheetPalette palette)
    {
        var sections = new NodeList(8);

        // 1. Header row (Title + Close round icon button)
        double closeSize = sheetMode ? ShareSheetTokens.SheetCloseSize : ShareSheetTokens.CloseSize;
        var closeBtn = BuildIconButton(
            ArcIcons.X,
            EffectiveLabels.Close,
            "arc-share-sheet-close",
            closeSize,
            ShareSheetTokens.GlyphSize,
            _closeBtnRef,
            palette,
            tokens,
            () => Close(focusTrigger: true));

        sections.Add(new Div
        {
            Class = "flex items-center justify-between",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.HeaderHeight:0}px;margin-left:{ShareSheetTokens.TextIndentLeft:0}px;gap:8px;"),
            Children =
            [
                new UIText(EffectiveLabels.Title(Title ?? string.Empty))
                {
                    Class = "text-foreground truncate min-w-0 flex-1 select-none",
                    Style = FormattableString.Invariant($"font-size:{tokens.TypeBase:0.##}px;font-weight:500;"),
                },
                closeBtn,
            ],
        });

        // 2. Link & Access Card
        bool hasLink = !string.IsNullOrEmpty(Link);
        bool hasAccess = accessLevels.Count > 0;
        if (hasLink || hasAccess)
        {
            var cardChildren = new NodeList(3);

            if (hasLink)
            {
                cardChildren.Add(BuildLinkRow(copyState, tokens));
            }

            if (hasAccess)
            {
                cardChildren.Add(BuildAccessRow(chosenAccess, hasLink, accessOpen, tokens, palette));
                cardChildren.Add(BuildAccessOptionsList(accessLevels, chosenAccess, accessOpen, tokens, palette));
            }

            sections.Add(new Div
            {
                Class = "flex flex-col overflow-hidden",
                Style = FormattableString.Invariant(
                    $"background:{ArcSpecialParts.CssColor(palette.CardColor)};border:1px solid {ArcSpecialParts.CssColor(tokens.BorderSubtle)};border-radius:{ShareSheetTokens.CardRadius:0}px;"),
                Children = cardChildren,
            });
        }

        // 3. Channels Row
        if (channels.Count > 0)
        {
            sections.Add(BuildChannelsRow(channels, tokens, palette));
        }

        // 4. Divider between Channels and Recipients/People
        if (channels.Count > 0 && people.Count > 0)
        {
            sections.Add(new Div
            {
                Style = FormattableString.Invariant(
                    $"height:1px;background:{ArcSpecialParts.CssColor(tokens.BorderSubtle)};margin:{ShareSheetTokens.DividerMarginY:0}px {ShareSheetTokens.DividerMarginX:0}px;"),
            });
        }

        // 5. Recipients heading + Chips row (shaken horizontally on empty send!)
        if (people.Count > 0)
        {
            sections.Add(BuildRecipientsSection(tokens, palette));
            sections.Add(BuildPeopleRow(people, tokens, palette));
        }

        // 6. Error line (when SendHandler throws)
        if (!string.IsNullOrEmpty(errorMsg))
        {
            var errIcon = new Div
            {
                Class = "flex items-center justify-center shrink-0 pointer-events-none",
                Style = FormattableString.Invariant($"color:{ArcSpecialParts.CssColor(tokens.Danger)};"),
                Children = [StyledGlyph(ArcIcons.CircleAlert, ShareSheetTokens.ErrorGlyphSize)],
            };
            var errRow = new Div
            {
                Class = "flex items-center",
                Style = FormattableString.Invariant(
                    $"gap:{ShareSheetTokens.ErrorGap:0}px;margin-left:{ShareSheetTokens.TextIndentLeft:0}px;"),
                Children =
                [
                    errIcon,
                    new UIText(errorMsg)
                    {
                        Style = FormattableString.Invariant(
                            $"font-size:{tokens.TypeXS:0.##}px;color:{ArcSpecialParts.CssColor(tokens.Danger)};line-height:16px;"),
                    },
                ],
            };
            errRow.Attributes["data-slot"] = "arc-share-sheet-error";
            errRow.Attributes["aria-live"] = "assertive";
            sections.Add(errRow);
        }

        // 7. Send Button (visible whenever there are people to send to)
        if (people.Count > 0)
        {
            sections.Add(BuildSendButton(sending, tokens, palette));
        }

        string padStyle = sheetMode
            ? FormattableString.Invariant(
                $"width:100%;padding:0 {ShareSheetTokens.SheetPanelPaddingX:0}px {ShareSheetTokens.SheetPanelPaddingBottom:0}px {ShareSheetTokens.SheetPanelPaddingX:0}px;gap:{ShareSheetTokens.SectionGap:0}px;")
            : FormattableString.Invariant(
                $"position:absolute;top:0;left:0;width:{panelWidth:0.##}px;padding:{ShareSheetTokens.PanelPadding:0}px;gap:{ShareSheetTokens.SectionGap:0}px;");

        var face = new Div
        {
            Ref = _panelFaceRef,
            Class = "flex flex-col",
            Style = padStyle,
            Children = sections,
        };
        face.Attributes["data-face"] = "panel";
        face.Attributes["aria-label"] = EffectiveLabels.Title(Title ?? string.Empty);
        return face;
    }

    private Node BuildLinkRow(ShareSheetCopyState copyState, ArcDesignTokens tokens)
    {
        var (copyGlyph, copyWord, copyFg) = copyState switch
        {
            ShareSheetCopyState.Copied => (ArcIcons.Check, EffectiveLabels.Copied, tokens.Success),
            ShareSheetCopyState.Failed => (ArcIcons.RotateCw, EffectiveLabels.CopyRetry, tokens.Foreground),
            _ => (ArcIcons.Copy, EffectiveLabels.Copy, tokens.Foreground),
        };

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex items-center justify-center rounded-pill shrink-0 cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.CopyHeight:0}px;padding:0 {ShareSheetTokens.CopyPaddingX:0}px;gap:{ShareSheetTokens.CopyGap:0}px;background:{ArcSpecialParts.CssColor(tokens.SurfaceRaised)};border:1px solid {ArcSpecialParts.CssColor(tokens.Border)};box-shadow:{tokens.ShadowResting};color:{ArcSpecialParts.CssColor(copyFg)};font-size:{tokens.TypeSM:0.##}px;font-weight:500;"),
            OnClick = e => { _ = CopyLinkAsync(); },
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _copyBtnRef.Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(tokens.SurfaceMuted));
                }
            },
            OnPointerLeave = _ =>
            {
                _copyBtnRef.Current?.SetStyleOverride("background", null);
            },
            Children =
            [
                StyledGlyph(copyGlyph, ShareSheetTokens.CopyGlyphSize),
                new UIText(copyWord) { Style = "white-space:nowrap;" },
            ],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["aria-label"] = EffectiveLabels.CopyLink;
        copyBtn.Attributes["data-slot"] = "arc-share-sheet-copy";
        copyBtn.Attributes["data-copy-state"] = copyState switch
        {
            ShareSheetCopyState.Copied => "copied",
            ShareSheetCopyState.Failed => "failed",
            _ => "idle",
        };

        var linkGlyphWrap = new Div
        {
            Class = "flex items-center justify-center shrink-0 pointer-events-none",
            Style = FormattableString.Invariant($"color:{ArcSpecialParts.CssColor(tokens.TextMuted)};"),
            Children = [StyledGlyph(ArcIcons.Link, ShareSheetTokens.GlyphSize)],
        };

        return new Div
        {
            Class = "flex items-center",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.LinkRowHeight:0}px;padding:0 {ShareSheetTokens.LinkRowPaddingRight:0}px 0 {ShareSheetTokens.LinkRowPaddingLeft:0}px;gap:{ShareSheetTokens.RowGap:0}px;"),
            Children =
            [
                linkGlyphWrap,
                new UIText(DisplayLink(Link))
                {
                    Class = "flex-1 min-w-0 truncate select-none",
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeSM:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
                },
                copyBtn,
            ],
        };
    }

    private Node BuildAccessRow(
        ShareSheetAccess? chosen,
        bool hasLinkAbove,
        bool accessOpen,
        ArcDesignTokens tokens,
        ShareSheetPalette palette)
    {
        var leadIcon = new Div
        {
            Class = "flex items-center justify-center shrink-0 pointer-events-none",
            Style = FormattableString.Invariant($"color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
            Children = [StyledGlyph(chosen?.Glyph ?? ArcIcons.Lock, ShareSheetTokens.GlyphSize)],
        };

        var textChildren = new NodeList(2);
        textChildren.Add(new UIText(chosen?.Label ?? chosen?.Value ?? "")
        {
            Class = "text-foreground truncate",
            Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:19px;"),
        });
        if (!string.IsNullOrEmpty(chosen?.Description))
        {
            textChildren.Add(new UIText(chosen.Description)
            {
                Class = "truncate",
                Style = FormattableString.Invariant(
                    $"font-size:{tokens.TypeXS:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};line-height:16px;"),
            });
        }

        var chevron = new Div
        {
            Ref = _accessChevronRef,
            Class = "flex items-center justify-center shrink-0 pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:{ShareSheetTokens.GlyphSize:0}px;height:{ShareSheetTokens.GlyphSize:0}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};transform-origin:center;"),
            Children = [StyledGlyph(ArcIcons.ChevronDown, ShareSheetTokens.GlyphSize)],
        };

        string topBorder = hasLinkAbove
            ? FormattableString.Invariant($"border-top:1px solid {ArcSpecialParts.CssColor(tokens.BorderSubtle)};")
            : "";

        var rowBtn = new UIButton
        {
            Ref = _accessRowRef,
            Class = "flex w-full items-center bg-transparent text-left cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"min-height:{ShareSheetTokens.AccessRowHeight:0}px;padding:{ShareSheetTokens.AccessRowPaddingY:0}px {ShareSheetTokens.AccessRowPaddingX:0}px;gap:{ShareSheetTokens.RowGap:0}px;border:none;{topBorder}background:transparent;"),
            OnClick = _ => SetAccessListOpen(!_accessListOpen.Peek(), focusList: true),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _accessRowRef.Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.HoverColor));
                }
            },
            OnPointerLeave = _ =>
            {
                _accessRowRef.Current?.SetStyleOverride("background", null);
            },
            Children =
            [
                leadIcon,
                new Div
                {
                    Class = "flex flex-col flex-1 min-w-0",
                    Style = FormattableString.Invariant($"gap:{ShareSheetTokens.LineGap:0}px;"),
                    Children = textChildren,
                },
                chevron,
            ],
        };
        rowBtn.Attributes["type"] = "button";
        rowBtn.Attributes["aria-expanded"] = accessOpen ? "true" : "false";
        rowBtn.Attributes["aria-label"] = chosen?.Label ?? EffectiveLabels.AccessList;
        rowBtn.Attributes["data-slot"] = "arc-share-sheet-access-row";
        return rowBtn;
    }

    private Node BuildAccessOptionsList(
        IReadOnlyList<ShareSheetAccess> levels,
        ShareSheetAccess? chosen,
        bool accessOpen,
        ArcDesignTokens tokens,
        ShareSheetPalette palette)
    {
        var optionNodes = new NodeList(levels.Count);
        for (int i = 0; i < levels.Count; i++)
        {
            int idx = i;
            var opt = levels[i];
            bool selected = chosen is not null && string.Equals(opt.Value, chosen.Value, StringComparison.Ordinal);

            var leadIcon = new Div
            {
                Class = "flex items-center justify-center shrink-0 pointer-events-none",
                Style = FormattableString.Invariant($"color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
                Children = [StyledGlyph(opt.Glyph ?? ArcIcons.Lock, ShareSheetTokens.GlyphSize)],
            };

            var txtChildren = new NodeList(2);
            txtChildren.Add(new UIText(opt.Label)
            {
                Class = "text-foreground truncate",
                Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:19px;"),
            });
            if (!string.IsNullOrEmpty(opt.Description))
            {
                txtChildren.Add(new UIText(opt.Description)
                {
                    Class = "truncate",
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeXS:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};line-height:16px;"),
                });
            }

            var checkIcon = new Div
            {
                Class = "flex items-center justify-center shrink-0 pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{ShareSheetTokens.GlyphSize:0}px;height:{ShareSheetTokens.GlyphSize:0}px;color:{ArcSpecialParts.CssColor(tokens.Foreground)};opacity:{(selected ? "1" : "0")};"),
                Children = [StyledGlyph(ArcIcons.Check, ShareSheetTokens.GlyphSize)],
            };

            string restBg = selected ? ArcSpecialParts.CssColor(palette.OptionSelectedColor) : "transparent";

            var optBtn = new UIButton
            {
                Ref = _accessOptionRefs[i],
                Class = "flex w-full items-center text-left cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant(
                    $"padding:{ShareSheetTokens.OptionPadding:0}px;gap:{ShareSheetTokens.RowGap:0}px;border:none;border-radius:{ShareSheetTokens.OptionRadius:0}px;background:{restBg};"),
                OnClick = _ => ChooseAccess(opt),
                OnKeyDown = e => HandleAccessOptionKeyDown(e, idx, levels),
                OnPointerEnter = e =>
                {
                    if (e.PointerType != PointerType.Touch && idx < _accessOptionRefs.Count)
                    {
                        _accessOptionRefs[idx].Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.HoverColor));
                    }
                },
                OnPointerLeave = _ =>
                {
                    if (idx < _accessOptionRefs.Count)
                    {
                        _accessOptionRefs[idx].Current?.SetStyleOverride("background", null);
                    }
                },
                Children =
                [
                    leadIcon,
                    new Div
                    {
                        Class = "flex flex-col flex-1 min-w-0",
                        Style = FormattableString.Invariant($"gap:{ShareSheetTokens.LineGap:0}px;"),
                        Children = txtChildren,
                    },
                    checkIcon,
                ],
            };
            optBtn.Attributes["type"] = "button";
            optBtn.Attributes["role"] = "option";
            optBtn.Attributes["aria-selected"] = selected ? "true" : "false";
            optBtn.Attributes["aria-label"] = opt.Label;
            optBtn.Attributes["tabindex"] = accessOpen ? (selected ? "0" : "-1") : "-1";
            optBtn.Attributes["data-slot"] = "arc-share-sheet-access";
            optBtn.Attributes["data-access-value"] = opt.Value;
            optionNodes.Add(optBtn);
        }

        var inner = new Div
        {
            Ref = _accessListInnerRef,
            Class = "flex flex-col",
            Style = FormattableString.Invariant(
                $"padding:0 {ShareSheetTokens.AccessListPaddingX:0}px {ShareSheetTokens.AccessListPaddingBottom:0}px {ShareSheetTokens.AccessListPaddingX:0}px;gap:{ShareSheetTokens.OptionGap:0}px;"),
            Children = optionNodes,
        };
        inner.Attributes["role"] = "listbox";
        inner.Attributes["aria-label"] = EffectiveLabels.AccessList;

        var slot = new Div
        {
            Ref = _accessListSlotRef,
            Style = "overflow:hidden;height:0px;pointer-events:none;",
            Children = [inner],
        };
        slot.Attributes["data-slot"] = "arc-share-sheet-access-list";
        return slot;
    }

    private Node BuildChannelsRow(
        IReadOnlyList<ShareSheetChannel> channels,
        ArcDesignTokens tokens,
        ShareSheetPalette palette)
    {
        var nodes = new NodeList(channels.Count);
        for (int i = 0; i < channels.Count; i++)
        {
            int idx = i;
            var ch = channels[i];
            var state = GetChannelState(ch.Id);
            bool pending = state == ShareSheetChannelState.Pending;
            bool failed = state == ShareSheetChannelState.Failed;
            bool done = state == ShareSheetChannelState.Done;

            string text = state switch
            {
                ShareSheetChannelState.Done => ch.DoneLabel,
                ShareSheetChannelState.Failed => EffectiveLabels.ChannelFailed,
                _ => !string.IsNullOrEmpty(ch.Label) ? ch.Label : ch.Id,
            };

            Color fg = failed ? tokens.Danger : tokens.Foreground;
            string bg = pending ? ArcSpecialParts.CssColor(palette.HoverColor) : "transparent";

            Node leadVisual = pending
                ? new DrawingSurface(ctx => ShareSheetPainter.PaintSpinner(ctx.DrawingContext, ctx.ContentBox, _anim.SpinnerAngleRad, ArcThemeManager.PeekTokens().Foreground))
                {
                    Ref = _channelSpinnerRefs[i],
                    Width = (float)ShareSheetTokens.GlyphSize,
                    Height = (float)ShareSheetTokens.GlyphSize,
                    Class = "block shrink-0 pointer-events-none",
                    Style = FormattableString.Invariant($"width:{ShareSheetTokens.GlyphSize:0}px;height:{ShareSheetTokens.GlyphSize:0}px;"),
                }
                : StyledGlyph(ch.Glyph ?? ArcIcons.Share, ShareSheetTokens.GlyphSize);

            var btnRef = new Ref<Element>();
            var btn = new UIButton
            {
                Ref = btnRef,
                Class = "flex flex-1 min-w-0 items-center justify-center rounded-pill cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant(
                    $"height:{ShareSheetTokens.ChannelHeight:0}px;padding:0 {ShareSheetTokens.ChannelPaddingX:0}px;gap:{ShareSheetTokens.GlyphGap:0}px;border:1px solid {ArcSpecialParts.CssColor(tokens.Border)};background:{bg};color:{ArcSpecialParts.CssColor(fg)};font-size:{tokens.TypeSM:0.##}px;font-weight:500;"),
                OnClick = e => { _ = RunChannelAsync(ch); },
                OnPointerEnter = e =>
                {
                    if (e.PointerType != PointerType.Touch && GetChannelState(ch.Id) != ShareSheetChannelState.Pending)
                    {
                        btnRef.Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.HoverColor));
                    }
                },
                OnPointerLeave = _ =>
                {
                    if (GetChannelState(ch.Id) != ShareSheetChannelState.Pending)
                    {
                        btnRef.Current?.SetStyleOverride("background", null);
                    }
                },
                Children =
                [
                    leadVisual,
                    new UIText(text) { Class = "truncate" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = !string.IsNullOrEmpty(ch.Label) ? ch.Label : ch.Id;
            btn.Attributes["data-slot"] = "arc-share-sheet-channel";
            btn.Attributes["data-channel-id"] = ch.Id;
            btn.Attributes["data-channel-state"] = state switch
            {
                ShareSheetChannelState.Pending => "pending",
                ShareSheetChannelState.Done => "done",
                ShareSheetChannelState.Failed => "failed",
                _ => "idle",
            };
            _ = idx;
            _ = done;
            nodes.Add(btn);
        }

        var row = new Div
        {
            Class = "flex items-center",
            Style = FormattableString.Invariant($"gap:{ShareSheetTokens.ChannelGap:0}px;"),
            Children = nodes,
        };
        row.Attributes["aria-label"] = EffectiveLabels.Channels;
        return row;
    }

    private Node BuildRecipientsSection(ArcDesignTokens tokens, ShareSheetPalette palette)
    {
        var chipNodes = new NodeList(_picked.Count);
        for (int i = 0; i < _picked.Count; i++)
        {
            var person = _picked[i];
            if (!_chipFillRefs.TryGetValue(person.Id, out var fillRef))
            {
                fillRef = new Ref<Element>();
                _chipFillRefs[person.Id] = fillRef;
            }
            if (!_chipAvatarRefs.TryGetValue(person.Id, out var avatarRef))
            {
                avatarRef = new Ref<Element>();
                _chipAvatarRefs[person.Id] = avatarRef;
            }
            if (!_chipWrapRefs.TryGetValue(person.Id, out var wrapRef))
            {
                wrapRef = new Ref<Element>();
                _chipWrapRefs[person.Id] = wrapRef;
            }

            var capturedPerson = person;
            var avatarSurf = new DrawingSurface(ctx => ShareSheetPainter.PaintSeededAvatar(ctx.DrawingContext, ctx.ContentBox, capturedPerson))
            {
                Ref = avatarRef,
                Width = (float)ShareSheetTokens.ChipAvatarSize,
                Height = (float)ShareSheetTokens.ChipAvatarSize,
                Class = "block shrink-0 pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{ShareSheetTokens.ChipAvatarSize:0}px;height:{ShareSheetTokens.ChipAvatarSize:0}px;"),
            };

            var removeBtnRef = new Ref<Element>();
            var removeBtn = BuildIconButton(
                ArcIcons.X,
                EffectiveLabels.Remove(person.DisplayName),
                "arc-share-sheet-chip-remove",
                ShareSheetTokens.RemoveSize,
                ShareSheetTokens.RemoveGlyphSize,
                removeBtnRef,
                palette,
                tokens,
                () =>
                {
                    Unpick(capturedPerson);
                    int pIdx = FindPersonIndex(EffectivePeople(), capturedPerson.Id);
                    if (pIdx >= 0 && pIdx < _personBtnRefs.Count)
                    {
                        _personBtnRefs[pIdx].Current?.Focus();
                    }
                });

            var chipFill = new Div
            {
                Ref = fillRef,
                Class = "pointer-events-none rounded-pill",
                Style = FormattableString.Invariant(
                    $"position:absolute;inset:0;background:{ArcSpecialParts.CssColor(palette.ChipColor)};"),
            };

            var chipContent = new Div
            {
                Class = "relative flex items-center",
                Style = FormattableString.Invariant(
                    $"height:{ShareSheetTokens.ChipHeight:0}px;padding:0 {ShareSheetTokens.ChipPaddingX:0}px;gap:{ShareSheetTokens.ChipGap:0}px;"),
                Children =
                [
                    avatarSurf,
                    new UIText(person.ShortName)
                    {
                        Class = "text-foreground select-none",
                        Style = FormattableString.Invariant($"font-size:{tokens.TypeSM:0.##}px;font-weight:500;white-space:nowrap;"),
                    },
                    removeBtn,
                ],
            };

            var chip = new Div
            {
                Key = $"chip-{person.Id}",
                Ref = wrapRef,
                Class = "relative inline-flex shrink-0 items-center",
                Style = FormattableString.Invariant($"height:{ShareSheetTokens.ChipHeight:0}px;"),
                Children = [chipFill, chipContent],
            };
            chip.Attributes["data-slot"] = "arc-share-sheet-chip";
            chip.Attributes["data-person-id"] = person.Id;
            chipNodes.Add(chip);
        }

        var hintNode = new UIText(EffectiveLabels.RecipientsHint)
        {
            Ref = _hintRef,
            Class = "select-none pointer-events-none",
            Style = FormattableString.Invariant(
                $"position:absolute;left:{ShareSheetTokens.TextIndentLeft:0}px;top:0;bottom:0;display:flex;align-items:center;font-size:{tokens.TypeSM:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};"),
        };

        var chipsScroller = new Div
        {
            Class = "flex items-center overflow-x-auto h-full",
            Style = FormattableString.Invariant($"padding:0 {ShareSheetTokens.ChipsPaddingX:0}px;gap:{ShareSheetTokens.ChipGap:0}px;"),
            Children = chipNodes,
        };

        var chipsRow = new Div
        {
            Ref = _chipsRowRef,
            Class = "relative",
            Style = FormattableString.Invariant($"height:{ShareSheetTokens.ChipsRowHeight:0}px;"),
            Children = [hintNode, chipsScroller],
        };

        return new Div
        {
            Ref = _recipientsRef,
            Class = "flex flex-col",
            Style = FormattableString.Invariant($"gap:{ShareSheetTokens.SendToGap:0}px;"),
            Children =
            [
                new UIText(EffectiveLabels.Recipients)
                {
                    Class = "select-none",
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeXS:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};margin-left:{ShareSheetTokens.TextIndentLeft:0}px;"),
                },
                chipsRow,
            ],
        };
    }

    private Node BuildPeopleRow(
        IReadOnlyList<ShareSheetPerson> people,
        ArcDesignTokens tokens,
        ShareSheetPalette palette)
    {
        var nodes = new NodeList(people.Count);
        for (int i = 0; i < people.Count; i++)
        {
            int idx = i;
            var person = people[i];
            bool picked = FindPersonIndex(_picked, person.Id) >= 0;

            var avatarSurface = new DrawingSurface(ctx =>
            {
                var pAnim = idx < _anim.PersonAnims.Count ? _anim.PersonAnims[idx] : null;
                double ringOp = pAnim?.RingOpacity ?? (picked ? 1.0 : 0.0);
                double badgeOp = pAnim?.BadgeOpacity ?? (picked ? 1.0 : 0.0);
                double badgeScale = pAnim?.BadgeScale ?? (picked ? 1.0 : 0.4);
                ShareSheetPainter.PaintPersonAvatarSlot(ctx.DrawingContext, ctx.ContentBox, person, ringOp, badgeOp, badgeScale, ArcThemeManager.PeekTokens());
            })
            {
                Ref = _personAvatarRefs[i],
                Width = (float)ShareSheetTokens.PersonAvatarSize,
                Height = (float)ShareSheetTokens.PersonAvatarSize,
                ClipToBounds = false,
                Class = "block pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{ShareSheetTokens.PersonAvatarSize:0}px;height:{ShareSheetTokens.PersonAvatarSize:0}px;"),
            };

            var btn = new UIButton
            {
                Ref = _personBtnRefs[i],
                Class = "flex flex-1 min-w-0 flex-col items-center bg-transparent cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = FormattableString.Invariant(
                    $"padding:{ShareSheetTokens.PersonPaddingTop:0}px {ShareSheetTokens.PersonPaddingX:0}px {ShareSheetTokens.PersonPaddingBottom:0}px {ShareSheetTokens.PersonPaddingX:0}px;gap:{ShareSheetTokens.PersonGap:0}px;border:none;border-radius:{ShareSheetTokens.PersonRadius:0}px;background:transparent;color:{ArcSpecialParts.CssColor(picked ? tokens.Foreground : tokens.TextSecondary)};"),
                OnClick = _ => TogglePerson(person),
                OnPointerEnter = e =>
                {
                    if (e.PointerType != PointerType.Touch && idx < _personBtnRefs.Count)
                    {
                        _personBtnRefs[idx].Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.HoverColor));
                    }
                },
                OnPointerLeave = _ =>
                {
                    if (idx < _personBtnRefs.Count)
                    {
                        _personBtnRefs[idx].Current?.SetStyleOverride("background", null);
                    }
                },
                Children =
                [
                    avatarSurface,
                    new UIText(person.ShortName)
                    {
                        Class = "w-full text-center truncate",
                        Style = FormattableString.Invariant($"font-size:{tokens.TypeXS:0.##}px;line-height:16px;"),
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = person.DisplayName;
            btn.Attributes["aria-pressed"] = picked ? "true" : "false";
            btn.Attributes["data-slot"] = "arc-share-sheet-person";
            btn.Attributes["data-person-id"] = person.Id;
            btn.Attributes["data-picked"] = picked ? "true" : "false";
            nodes.Add(btn);
        }

        var row = new Div
        {
            Class = "flex items-start",
            Style = FormattableString.Invariant($"gap:{ShareSheetTokens.PeopleGap:0}px;"),
            Children = nodes,
        };
        row.Attributes["aria-label"] = EffectiveLabels.People;
        return row;
    }

    private Node BuildSendButton(bool sending, ArcDesignTokens tokens, ShareSheetPalette palette)
    {
        int count = _picked.Count;
        bool empty = count == 0 && !sending;

        Color bg = sending
            ? palette.ButtonHoverColor
            : empty
                ? palette.SendEmptyColor
                : (_sendHovered ? palette.ButtonHoverColor : tokens.Foreground);
        Color fg = empty ? tokens.TextMuted : tokens.Background;

        string accessibleName = sending
            ? EffectiveLabels.Sending
            : count == 0
                ? EffectiveLabels.Send
                : string.Format(CultureInfo.CurrentCulture, EffectiveLabels.SendTo(count), count);

        Node labelNode;
        if (sending)
        {
            var spinner = new DrawingSurface(ctx =>
                ShareSheetPainter.PaintSpinner(ctx.DrawingContext, ctx.ContentBox, _anim.SpinnerAngleRad, ArcThemeManager.PeekTokens().Background))
            {
                Ref = _sendSpinnerRef,
                Width = (float)ShareSheetTokens.GlyphSize,
                Height = (float)ShareSheetTokens.GlyphSize,
                Class = "block shrink-0 pointer-events-none",
                Style = FormattableString.Invariant($"width:{ShareSheetTokens.GlyphSize:0}px;height:{ShareSheetTokens.GlyphSize:0}px;"),
            };
            labelNode = new Div
            {
                Class = "inline-flex items-center justify-center",
                Style = FormattableString.Invariant($"gap:{ShareSheetTokens.GlyphGap:0}px;"),
                Children =
                [
                    spinner,
                    new UIText(EffectiveLabels.Sending),
                ],
            };
        }
        else if (count > 0)
        {
            SplitFormat(EffectiveLabels.SendTo(count), out string before, out string after);
            string curDigit = count.ToString(CultureInfo.CurrentCulture);
            string leaveDigit = _anim.RollLeavingCount > 0
                ? _anim.RollLeavingCount.ToString(CultureInfo.CurrentCulture)
                : curDigit;

            var rollBox = new Div
            {
                Class = "relative inline-flex items-center justify-center",
                Style = "overflow:visible;",
                Children =
                [
                    new UIText(leaveDigit)
                    {
                        Ref = _rollLeavingRef,
                        Style = "position:absolute;left:0;right:0;text-align:center;opacity:0;pointer-events:none;",
                    },
                    new UIText(curDigit)
                    {
                        Ref = _rollCurrentRef,
                    },
                ],
            };

            labelNode = new Div
            {
                Class = "inline-flex items-center justify-center",
                Children =
                [
                    new UIText(before) { Style = "white-space:pre;" },
                    rollBox,
                    new UIText(after) { Style = "white-space:pre;" },
                ],
            };
        }
        else
        {
            labelNode = new UIText(EffectiveLabels.Send);
        }

        var sendBtn = new UIButton
        {
            Ref = _sendBtnRef,
            Class = "flex w-full items-center justify-center rounded-pill cursor-pointer select-none overflow-hidden outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.SendHeight:0}px;border:none;background:{ArcSpecialParts.CssColor(bg)};color:{ArcSpecialParts.CssColor(fg)};font-size:{tokens.TypeSM:0.##}px;font-weight:500;"),
            OnClick = e => { _ = SendAsync(); },
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch && _picked.Count > 0 && !_isSending.Peek())
                {
                    _sendHovered = true;
                    _sendBtnRef.Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.ButtonHoverColor));
                }
            },
            OnPointerLeave = _ =>
            {
                if (_sendHovered)
                {
                    _sendHovered = false;
                    _sendBtnRef.Current?.SetStyleOverride("background", null);
                }
            },
            Children = [labelNode],
        };
        sendBtn.Attributes["type"] = "button";
        sendBtn.Attributes["aria-label"] = accessibleName;
        sendBtn.Attributes["data-slot"] = "arc-share-sheet-send";
        sendBtn.Attributes["data-empty"] = empty ? "true" : "false";
        sendBtn.Attributes["data-sending"] = sending ? "true" : "false";
        return sendBtn;
    }

    private Node BuildSentFace(
        double sentWidth,
        bool sheetMode,
        ArcDesignTokens tokens,
        ShareSheetPalette palette)
    {
        var sub = _lastSubmission;
        var sentPeople = sub?.People ?? Array.Empty<ShareSheetPerson>();
        string titleText = EffectiveLabels.SentTitle(sentPeople);
        string detailText = EffectiveLabels.SentDetail(sub?.Access);

        int stackCount = Math.Min(Math.Max(1, sentPeople.Count), 3);
        float avatarStackW = (float)(ShareSheetTokens.SentAvatarSize
            + (ShareSheetTokens.SentAvatarSize - ShareSheetTokens.SentAvatarOverlap) * (stackCount - 1)
            + 24.0);
        float avatarStackH = (float)(ShareSheetTokens.SentAvatarSize + 16.0);

        var avatarsSurface = new DrawingSurface(ctx =>
        {
            var curSub = _lastSubmission;
            if (curSub is { People.Count: > 0 })
            {
                ShareSheetPainter.PaintSentAvatarStack(ctx.DrawingContext, ctx.ContentBox, curSub.People, ArcThemeManager.PeekTokens());
            }
        })
        {
            Ref = _sentAvatarsRef,
            Width = avatarStackW,
            Height = avatarStackH,
            ClipToBounds = false,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width:{avatarStackW:0}px;height:{avatarStackH:0}px;"),
        };

        var undoRef = new Ref<Element>();
        var undoBtn = new UIButton
        {
            Ref = undoRef,
            Class = "flex flex-1 items-center justify-center rounded-pill cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.SentButtonHeight:0}px;border:1px solid {ArcSpecialParts.CssColor(tokens.Border)};background:transparent;color:{ArcSpecialParts.CssColor(tokens.Foreground)};font-size:{tokens.TypeSM:0.##}px;font-weight:500;"),
            OnClick = _ => UndoSend(),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    undoRef.Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.HoverColor));
                }
            },
            OnPointerLeave = _ => undoRef.Current?.SetStyleOverride("background", null),
            Children = [new UIText(EffectiveLabels.Undo)],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-share-sheet-undo";

        var doneBtn = new UIButton
        {
            Ref = _doneBtnRef,
            Class = "flex flex-1 items-center justify-center rounded-pill cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"height:{ShareSheetTokens.SentButtonHeight:0}px;border:none;background:{ArcSpecialParts.CssColor(tokens.Foreground)};color:{ArcSpecialParts.CssColor(tokens.Background)};font-size:{tokens.TypeSM:0.##}px;font-weight:500;"),
            OnClick = _ => Close(focusTrigger: true),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _doneBtnRef.Current?.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.ButtonHoverColor));
                }
            },
            OnPointerLeave = _ => _doneBtnRef.Current?.SetStyleOverride("background", null),
            Children = [new UIText(EffectiveLabels.Done)],
        };
        doneBtn.Attributes["type"] = "button";
        doneBtn.Attributes["data-slot"] = "arc-share-sheet-done";

        var bodyChildren = new NodeList(4);
        bodyChildren.Add(new Div
        {
            Class = "flex items-center justify-center",
            Children = [avatarsSurface],
        });
        bodyChildren.Add(new UIText(titleText)
        {
            Class = "text-foreground text-center select-none",
            Style = FormattableString.Invariant(
                $"margin-top:{ShareSheetTokens.SentTitleMarginTop:0}px;font-size:{tokens.TypeBase:0.##}px;font-weight:500;line-height:22px;"),
        });
        if (!string.IsNullOrEmpty(detailText))
        {
            bodyChildren.Add(new UIText(detailText)
            {
                Class = "text-center select-none",
                Style = FormattableString.Invariant(
                    $"font-size:{tokens.TypeXS:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};line-height:17px;"),
            });
        }
        bodyChildren.Add(new Div
        {
            Class = "flex items-center w-full",
            Style = FormattableString.Invariant(
                $"margin-top:{ShareSheetTokens.SentActionsMarginTop:0}px;gap:{ShareSheetTokens.SentButtonGap:0}px;"),
            Children = [undoBtn, doneBtn],
        });

        string padStyle = sheetMode
            ? FormattableString.Invariant(
                $"width:100%;padding:{ShareSheetTokens.SentPaddingTop:0}px {ShareSheetTokens.SentPaddingX:0}px {ShareSheetTokens.SentPaddingBottom:0}px {ShareSheetTokens.SentPaddingX:0}px;gap:{ShareSheetTokens.SentLineGap:0}px;")
            : FormattableString.Invariant(
                $"position:absolute;top:0;left:0;width:{sentWidth:0.##}px;padding:{ShareSheetTokens.SentPaddingTop:0}px {ShareSheetTokens.SentPaddingX:0}px {ShareSheetTokens.SentPaddingBottom:0}px {ShareSheetTokens.SentPaddingX:0}px;gap:{ShareSheetTokens.SentLineGap:0}px;");

        var face = new Div
        {
            Ref = _sentFaceRef,
            Class = "flex flex-col items-center",
            Style = padStyle,
            Children = bodyChildren,
        };
        face.Attributes["data-face"] = "sent";
        face.Attributes["aria-label"] = titleText;
        return face;
    }

    private Node BuildGrabberRow(ArcDesignTokens tokens)
    {
        var bar = new Div
        {
            Class = "rounded-pill pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:{ShareSheetTokens.GrabberWidth:0}px;height:{ShareSheetTokens.GrabberHeight:0}px;background:{ArcSpecialParts.CssColor(tokens.BorderStrong)};"),
        };

        var grabber = new Div
        {
            Ref = _grabberRef,
            Class = "flex w-full items-center justify-center cursor-ns-resize select-none",
            Style = FormattableString.Invariant($"height:{ShareSheetTokens.GrabberRowHeight:0}px;"),
            OnPointerDown = HandleGrabberPointerDown,
            OnPointerMove = HandleGrabberPointerMove,
            OnPointerUp = HandleGrabberPointerUp,
            Children = [bar],
        };
        grabber.Attributes["data-slot"] = "arc-share-sheet-grabber";
        return grabber;
    }

    private static UIButton BuildIconButton(
        SvgDocument glyph,
        string ariaLabel,
        string slot,
        double size,
        double glyphSize,
        Ref<Element> btnRef,
        ShareSheetPalette palette,
        ArcDesignTokens tokens,
        Action onClick)
    {
        var btn = new UIButton
        {
            Ref = btnRef,
            Class = "flex shrink-0 items-center justify-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = FormattableString.Invariant(
                $"width:{size:0}px;height:{size:0}px;border:none;background:transparent;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
            OnClick = _ => onClick(),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch && btnRef.Current is { } el)
                {
                    el.SetStyleOverride("background", ArcSpecialParts.CssColor(palette.HoverColor));
                    el.SetStyleOverride("color", ArcSpecialParts.CssColor(tokens.Foreground));
                }
            },
            OnPointerLeave = _ =>
            {
                if (btnRef.Current is { } el)
                {
                    el.SetStyleOverride("background", null);
                    el.SetStyleOverride("color", null);
                }
            },
            Children = [StyledGlyph(glyph, glyphSize)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static AwAUI.UI.Svg StyledGlyph(SvgDocument doc, double size)
    {
        var svg = new AwAUI.UI.Svg(doc)
        {
            Class = "shrink-0 pointer-events-none",
            Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;"),
        };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    // ────────────────────────── Async Actions (Copy, Channels, Send, Undo) ──────────────────────────

    private async Task CopyLinkAsync()
    {
        string? link = Link;
        if (string.IsNullOrEmpty(link))
        {
            return;
        }

        bool ok = true;
        if (ClipboardCopyHandler is { } customCopy)
        {
            try
            {
                ok = await customCopy(link);
            }
            catch
            {
                ok = false;
            }
        }
        else if (Root?.Input.Clipboard is { } clip)
        {
            try
            {
                await clip.SetTextAsync(link);
            }
            catch
            {
                ok = false;
            }
        }

        if (_unmounted)
        {
            return;
        }

        RunOnUi(() =>
        {
            if (_unmounted) return;
            int gen = ++_copyGeneration;
            _copyState.Value = ok ? ShareSheetCopyState.Copied : ShareSheetCopyState.Failed;
            Announce(ok ? EffectiveLabels.LinkCopiedAnnouncement : EffectiveLabels.CopyFailedAnnouncement);
            if (ok)
            {
                OnLinkCopied?.Invoke(link, ChosenAccess);
            }

            _copyTimer?.Dispose();
            _copyTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(ShareSheetTokens.CopyResultMs), () =>
            {
                if (!_unmounted && gen == _copyGeneration)
                {
                    _copyState.Value = ShareSheetCopyState.Idle;
                }
            });
        });
    }

    private async Task RunChannelAsync(ShareSheetChannel channel)
    {
        if (GetChannelState(channel.Id) == ShareSheetChannelState.Pending)
        {
            return;
        }

        int gen = (_channelGenerations.TryGetValue(channel.Id, out int prev) ? prev : 0) + 1;
        _channelGenerations[channel.Id] = gen;
        if (_channelTimers.Remove(channel.Id, out var oldTimer))
        {
            oldTimer.Dispose();
        }

        _channelStates[channel.Id] = ShareSheetChannelState.Pending;
        UpdateSpinnerActivity();
        _revision.Update(v => v + 1);
        EnsureAnimRunning();

        bool ok = true;
        if (ChannelHandler is { } handler)
        {
            try
            {
                await handler(channel, _lifetimeCts.Token);
            }
            catch (OperationCanceledException)
            {
                RunOnUi(() =>
                {
                    if (!_unmounted && _channelGenerations.TryGetValue(channel.Id, out int cur) && cur == gen)
                    {
                        _channelStates[channel.Id] = ShareSheetChannelState.Idle;
                        UpdateSpinnerActivity();
                        _revision.Update(v => v + 1);
                    }
                });
                return;
            }
            catch
            {
                ok = false;
            }
        }

        if (_unmounted)
        {
            return;
        }

        RunOnUi(() =>
        {
            if (_unmounted || !_channelGenerations.TryGetValue(channel.Id, out int cur) || cur != gen)
            {
                return;
            }

            _channelStates[channel.Id] = ok ? ShareSheetChannelState.Done : ShareSheetChannelState.Failed;
            string chLabel = !string.IsNullOrEmpty(channel.Label) ? channel.Label : channel.Id;
            Announce(EffectiveLabels.ChannelAnnouncement(chLabel, ok ? channel.DoneLabel : EffectiveLabels.ChannelFailed));
            if (ok)
            {
                OnChannelShared?.Invoke(channel);
            }
            UpdateSpinnerActivity();
            _revision.Update(v => v + 1);

            if (Root?.Clock is { } clock)
            {
                _channelTimers[channel.Id] = clock.Schedule(TimeSpan.FromMilliseconds(ShareSheetTokens.ChannelResultMs), () =>
                {
                    if (!_unmounted && _channelGenerations.TryGetValue(channel.Id, out int g) && g == gen)
                    {
                        _channelTimers.Remove(channel.Id);
                        _channelStates[channel.Id] = ShareSheetChannelState.Idle;
                        _revision.Update(v => v + 1);
                    }
                });
            }
        });
    }

    private async Task SendAsync()
    {
        if (_isSending.Peek())
        {
            return;
        }

        if (_picked.Count == 0)
        {
            _anim.TriggerShake(EffectiveMotionLevel);
            Announce(EffectiveLabels.NobodyAnnouncement);
            EnsureAnimRunning();
            return;
        }

        var submission = new ShareSheetSubmission(_picked.ToArray(), ChosenAccess);
        _isSending.Value = true;
        _errorMessage.Value = null;
        UpdateSpinnerActivity();
        EnsureAnimRunning();

        if (SendHandler is { } handler)
        {
            try
            {
                await handler(submission, _lifetimeCts.Token);
            }
            catch (OperationCanceledException)
            {
                RunOnUi(() =>
                {
                    if (_unmounted) return;
                    _isSending.Value = false;
                    UpdateSpinnerActivity();
                });
                return;
            }
            catch
            {
                RunOnUi(() =>
                {
                    if (_unmounted) return;
                    _isSending.Value = false;
                    _errorMessage.Value = EffectiveLabels.SendFailed;
                    Announce(EffectiveLabels.SendFailed);
                    UpdateSpinnerActivity();
                });
                return;
            }
        }

        if (_unmounted)
        {
            return;
        }

        RunOnUi(() =>
        {
            if (_unmounted) return;
            _isSending.Value = false;
            _lastSubmission = submission;
            UpdateSpinnerActivity();
            OnSent?.Invoke(submission);

            if (IsCurrentlyOpen)
            {
                ShowSentFace(submission);
            }
            else
            {
                ResetAfterSend();
            }
        });
    }

    private void ShowSentFace(ShareSheetSubmission submission)
    {
        var motion = EffectiveMotionLevel;
        _accessListOpen.Value = false;
        _anim.SetAccessListOpen(false, 0.0, motion, animate: false);
        _anim.LandAllFlights();

        var prev = _face.Peek();
        _face.Value = ShareSheetFaceKind.Sent;
        _anim.SurfaceSpring = ShareSheetTokens.FoldSpring;
        _anim.TransitionFace(prev, ShareSheetFaceKind.Sent, ShareSheetFaceSwap.Slide, +1, motion);
        Announce(EffectiveLabels.SentTitle(submission.People));
        _pendingFocusSentDone = true;
        InvalidateSentAvatars();
        EnsureAnimRunning();
    }

    private void UndoSend()
    {
        if (_lastSubmission is not { } submission)
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        _lastSubmission = null;
        var prev = _face.Peek();
        _face.Value = ShareSheetFaceKind.Panel;
        _anim.SurfaceSpring = ShareSheetTokens.GrowSpring;
        _anim.TransitionFace(prev, ShareSheetFaceKind.Panel, ShareSheetFaceSwap.Slide, -1, motion);
        Announce(EffectiveLabels.UndoneAnnouncement);
        OnSendUndone?.Invoke(submission);
        _pendingFocusPanel = true;
        EnsureAnimRunning();
    }

    private void ResetAfterSend()
    {
        _lastSubmission = null;
        _picked.Clear();
        _anim.Flights.Clear();
        _anim.ChipAnims.Clear();
        _errorMessage.Value = null;
        for (int i = 0; i < _anim.PersonAnims.Count; i++)
        {
            _anim.PersonAnims[i].SetPicked(false, EffectiveMotionLevel, animate: false);
        }
        _anim.SetHintVisible(true, EffectiveMotionLevel, animate: false);
        _anim.RollSendCount(0, EffectiveMotionLevel, animate: false);
        _revision.Update(v => v + 1);
    }

    // ────────────────────────── Input & Keyboard Handling ──────────────────────────

    private void HandleSurfaceKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            e.StopPropagation();
            if (_accessListOpen.Peek())
            {
                SetAccessListOpen(false, focusRow: true);
                return;
            }
            Close(focusTrigger: true);
        }
    }

    private void HandleAccessOptionKeyDown(KeyEvent e, int index, IReadOnlyList<ShareSheetAccess> levels)
    {
        if (levels.Count == 0)
        {
            return;
        }
        int next = e.Key switch
        {
            "ArrowDown" or "ArrowRight" => (index + 1) % levels.Count,
            "ArrowUp" or "ArrowLeft" => (index - 1 + levels.Count) % levels.Count,
            "Home" => 0,
            "End" => levels.Count - 1,
            _ => -1,
        };
        if (next < 0)
        {
            return;
        }
        e.PreventDefault();
        e.StopPropagation();
        if (next < _accessOptionRefs.Count)
        {
            _accessOptionRefs[next].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
        }
    }

    private void SyncRootSubscriptions(bool subscribe)
    {
        if (!subscribe || !CloseOnOutsideClick)
        {
            if (_subscribedRoot is not null)
            {
                _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
                _subscribedRoot = null;
            }
            return;
        }
        var root = Root;
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
        }
        _subscribedRoot = root;
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (!CloseOnOutsideClick || !IsCurrentlyOpen || _isSheetMode.Peek())
        {
            return;
        }
        if (e.Target is Element target)
        {
            var rootEl = _rootRef.Current;
            var surfEl = _surfaceRef.Current;
            if ((rootEl is not null && IsDescendantOrSelf(target, rootEl))
                || (surfEl is not null && IsDescendantOrSelf(target, surfEl)))
            {
                return;
            }
        }
        Close(focusTrigger: false);
    }

    // Bottom sheet grabber drag handlers
    private void HandleGrabberPointerDown(PointerEvent e)
    {
        if (!_isSheetMode.Peek())
        {
            return;
        }
        _draggingSheet = true;
        _dragStartClientY = e.Position.Y;
        _dragOriginOffset = _anim.SheetOffsetY;
        _dragLastY = e.Position.Y;
        _dragLastTime = Root?.Clock?.Now ?? TimeSpan.Zero;
        _dragVelocityY = 0.0;
        _anim.SheetOffsetVel = 0.0;
        _grabberRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void HandleGrabberPointerMove(PointerEvent e)
    {
        if (!_draggingSheet)
        {
            return;
        }
        var now = Root?.Clock?.Now ?? TimeSpan.Zero;
        double dt = (now - _dragLastTime).TotalSeconds;
        if (dt > 0.001)
        {
            _dragVelocityY = (e.Position.Y - _dragLastY) / dt;
        }
        _dragLastY = e.Position.Y;
        _dragLastTime = now;

        double raw = _dragOriginOffset + (e.Position.Y - _dragStartClientY);
        _anim.SheetOffsetY = ShareSheetAnimator.ApplySheetDragResistance(raw);
        _anim.SheetOffsetTarget = _anim.SheetOffsetY;
        ApplyAnimVisuals();
    }

    private void HandleGrabberPointerUp(PointerEvent e)
    {
        if (!_draggingSheet)
        {
            return;
        }
        _draggingSheet = false;
        _grabberRef.Current?.ReleasePointerCapture(e.PointerId);

        if (_anim.SheetOffsetY > ShareSheetTokens.SheetDismissDistance
            || _dragVelocityY > ShareSheetTokens.SheetDismissVelocity)
        {
            Close(focusTrigger: true);
            return;
        }

        _anim.SettleSheetBack(_dragVelocityY, EffectiveMotionLevel);
        _dragVelocityY = 0.0;
        EnsureAnimRunning();
    }

    // ────────────────────────── Geometry, Viewport Clamping & Flights ──────────────────────────

    private bool ShouldUseBottomSheet()
    {
        if (!SheetOnPhones)
        {
            return false;
        }
        if (Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 0)
            {
                return vp.Width <= ShareSheetTokens.SheetBreakpoint;
            }
        }
        return false;
    }

    private double ResolveMaxFloatingWidth()
    {
        if (Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 0)
            {
                return Math.Max(120.0, vp.Width - 2.0 * ShareSheetTokens.ViewportHorizontalMargin);
            }
        }
        return ShareSheetTokens.PanelWidth;
    }

    private Size MeasureTriggerSize()
    {
        if (_triggerSizerRef.Current is { } sizerEl)
        {
            var r = sizerEl.GetBoundingClientRect();
            if (r.IsFinite && r.Width > 16f && r.Height > 16f)
            {
                return new Size(r.Width, r.Height);
            }
        }
        double estW = ShareSheetTokens.TriggerPaddingLeft + ShareSheetTokens.TriggerPaddingRight
            + (Glyph is not null ? ShareSheetTokens.GlyphSize + ShareSheetTokens.GlyphGap : 0.0)
            + Math.Max(28.0, (Label?.Length ?? 0) * 8.2);
        return new Size((float)estW, (float)ShareSheetTokens.TriggerHeight);
    }

    private double MeasureOrEstimateAccessListHeight(IReadOnlyList<ShareSheetAccess> levels)
    {
        if (_accessListInnerRef.Current is { } innerEl)
        {
            var r = innerEl.GetBoundingClientRect();
            if (r.IsFinite && r.Height > 20f)
            {
                return r.Height;
            }
        }
        return ShareSheetTokens.AccessListPaddingBottom + levels.Count * 54.0 + Math.Max(0, levels.Count - 1) * ShareSheetTokens.OptionGap;
    }

    private Size MeasureOrEstimateFaceSize(
        ShareSheetFaceKind face,
        IReadOnlyList<ShareSheetPerson> people,
        IReadOnlyList<ShareSheetAccess> accessLevels,
        IReadOnlyList<ShareSheetChannel> channels,
        bool accessOpen,
        string? errorMsg)
    {
        if (face == ShareSheetFaceKind.Button)
        {
            return MeasureTriggerSize();
        }

        double maxW = ResolveMaxFloatingWidth();
        if (face == ShareSheetFaceKind.Sent)
        {
            double sw = Math.Min(ShareSheetTokens.SentWidth, maxW);
            if (_sentFaceRef.Current is { } sentEl)
            {
                var r = sentEl.GetBoundingClientRect();
                if (r.IsFinite && r.Height > 60f)
                {
                    return new Size((float)sw, r.Height);
                }
            }
            return new Size((float)sw, 198f);
        }

        double pw = Math.Min(ShareSheetTokens.PanelWidth, maxW);
        if (_panelFaceRef.Current is { } panelEl)
        {
            var r = panelEl.GetBoundingClientRect();
            if (r.IsFinite && r.Height > 60f)
            {
                // Adjust by delta between current animated access-list height and target height so the surface springs smoothly alongside the accordion!
                double delta = _anim.AccessListTargetHeight - _anim.AccessListHeight;
                return new Size((float)pw, (float)Math.Max(60.0, r.Height + delta));
            }
        }

        double h = ShareSheetTokens.PanelPadding * 2.0 + ShareSheetTokens.HeaderHeight;
        bool hasLink = !string.IsNullOrEmpty(Link);
        bool hasAccess = accessLevels.Count > 0;
        if (hasLink || hasAccess)
        {
            h += ShareSheetTokens.SectionGap + 2.0;
            if (hasLink) h += ShareSheetTokens.LinkRowHeight;
            if (hasAccess) h += ShareSheetTokens.AccessRowHeight;
            if (hasAccess && accessOpen) h += MeasureOrEstimateAccessListHeight(accessLevels);
        }
        if (channels.Count > 0)
        {
            h += ShareSheetTokens.SectionGap + ShareSheetTokens.ChannelHeight;
        }
        if (channels.Count > 0 && people.Count > 0)
        {
            h += ShareSheetTokens.SectionGap + 5.0;
        }
        if (people.Count > 0)
        {
            h += ShareSheetTokens.SectionGap + 18.0 + ShareSheetTokens.SendToGap + ShareSheetTokens.ChipsRowHeight;
            h += ShareSheetTokens.SectionGap + 76.0;
            if (!string.IsNullOrEmpty(errorMsg)) h += ShareSheetTokens.SectionGap + 18.0;
            h += ShareSheetTokens.SectionGap + ShareSheetTokens.SendHeight;
        }
        return new Size((float)pw, (float)h);
    }

    private double EstimateBottomSheetHiddenOffset()
    {
        if (_surfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            if (r.IsFinite && r.Height > 60f)
            {
                return r.Height * 1.1 + ShareSheetTokens.SheetMargin;
            }
        }
        return 520.0;
    }

    private double RadiusForFace(ShareSheetFaceKind face) => face switch
    {
        ShareSheetFaceKind.Panel => ShareSheetTokens.PanelRadius,
        ShareSheetFaceKind.Sent => ShareSheetTokens.SentRadius,
        _ => MeasureTriggerSize().Height * 0.5,
    };

    private Color ResolveSurfaceFill(ArcDesignTokens tokens, ShareSheetPalette palette, ShareSheetFaceKind face)
    {
        if (face != ShareSheetFaceKind.Button)
        {
            return tokens.SurfaceRaised;
        }
        return _triggerHovered ? palette.ButtonHoverColor : tokens.Foreground;
    }

    private void SyncTargetGeometryAndAppearance(
        ShareSheetFaceKind face,
        IReadOnlyList<ShareSheetPerson> people,
        IReadOnlyList<ShareSheetAccess> accessLevels,
        IReadOnlyList<ShareSheetChannel> channels,
        bool accessOpen,
        string? errorMsg,
        ArcDesignTokens tokens,
        ShareSheetPalette palette,
        ArcMotionLevel motion,
        bool jump)
    {
        if (accessOpen)
        {
            double listH = MeasureOrEstimateAccessListHeight(accessLevels);
            _anim.AccessListTargetHeight = listH;
            if (motion != ArcMotionLevel.Full)
            {
                _anim.AccessListHeight = listH;
            }
        }

        var target = MeasureOrEstimateFaceSize(face, people, accessLevels, channels, accessOpen, errorMsg);
        double targetR = RadiusForFace(face);
        _anim.SyncSurfaceTarget(target.Width, target.Height, targetR, _anim.SurfaceSpring, motion, jump);
        _anim.SyncSurfaceLook(ResolveSurfaceFill(tokens, palette, face), face != ShareSheetFaceKind.Button, motion, jump);
        if (_anim.SurfaceMoving || _anim.FillDuration > 0 || _anim.ShadowDuration > 0)
        {
            EnsureAnimRunning();
        }
    }

    private void TryStartAvatarFlight(string personId, IReadOnlyList<ShareSheetPerson> people)
    {
        int pIdx = FindPersonIndex(people, personId);
        if (pIdx < 0 || pIdx >= _personAvatarRefs.Count
            || _personAvatarRefs[pIdx].Current is not { } srcEl
            || !_chipAvatarRefs.TryGetValue(personId, out var chipAvRef)
            || chipAvRef.Current is not { } dstEl
            || _surfaceRef.Current is not { } surfEl)
        {
            if (_anim.ChipAnims.TryGetValue(personId, out var ca))
            {
                ca.AvatarHiddenDuringFlight = false;
            }
            return;
        }

        var sr = surfEl.GetBoundingClientRect();
        var fr = srcEl.GetBoundingClientRect();
        var tr = dstEl.GetBoundingClientRect();
        if (!sr.IsFinite || !fr.IsFinite || !tr.IsFinite || fr.Width <= 0 || tr.Width <= 0)
        {
            if (_anim.ChipAnims.TryGetValue(personId, out var ca))
            {
                ca.AvatarHiddenDuringFlight = false;
            }
            return;
        }

        Point fromCenter = new(fr.Center.X - sr.X, fr.Center.Y - sr.Y);
        Point toCenter = new(tr.Center.X - sr.X, tr.Center.Y - sr.Y);
        _anim.StartFlight(people[pIdx], fromCenter, fr.Width, toCenter, tr.Width);
        EnsureAnimRunning();
    }

    // ────────────────────────── Imperative Animation Loop (Zero DOM Rebuilds) ──────────────────────────

    private void UpdateTriggerHoverFill()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var palette = ShareSheetTokens.ResolvePalette(tokens);
        var face = _face.Peek();
        _anim.SyncSurfaceLook(ResolveSurfaceFill(tokens, palette, face), face != ShareSheetFaceKind.Button, EffectiveMotionLevel, jump: false);
        ApplyAnimVisuals();
        EnsureAnimRunning();
    }

    private void UpdateSpinnerActivity()
    {
        bool active = _isSending.Peek();
        if (!active)
        {
            foreach (var kvp in _channelStates)
            {
                if (kvp.Value == ShareSheetChannelState.Pending)
                {
                    active = true;
                    break;
                }
            }
        }
        _anim.SpinnerActive = active;
        if (active)
        {
            EnsureAnimRunning();
        }
    }

    private void EnsureAnimRunning()
    {
        if (_animTimer is not null || _unmounted || Root?.Clock is null)
        {
            return;
        }
        _lastAnimClock = Root.Clock.Now;
        _animTimer = Root.Clock.Schedule(s_frameInterval, OnAnimTick);
    }

    private void StopAnimTimer()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _lastAnimClock = null;
    }

    private void OnAnimTick()
    {
        _animTimer = null;
        if (_unmounted || Root?.Clock is null)
        {
            return;
        }

        var now = Root.Clock.Now;
        double dt = _lastAnimClock.HasValue
            ? Math.Clamp((now - _lastAnimClock.Value).TotalSeconds, 0.001, 0.05)
            : 1.0 / 60.0;
        _lastAnimClock = now;

        bool moving = _anim.Step(dt);

        // Continuously keep floating surface height synced with active face (access accordion or wrapped Sent detail)
        if (!_isSheetMode.Peek())
        {
            var curFace = _face.Peek();
            if (curFace == ShareSheetFaceKind.Panel && _panelFaceRef.Current is { } panelEl)
            {
                var pr = panelEl.GetBoundingClientRect();
                if (pr.IsFinite && pr.Height > 60f)
                {
                    double delta = _anim.AccessListTargetHeight - _anim.AccessListHeight;
                    double targetH = Math.Max(60.0, pr.Height + delta);
                    if (Math.Abs(targetH - _anim.TargetHeight) > 0.5)
                    {
                        _anim.TargetHeight = targetH;
                        _anim.SurfaceMoving = true;
                        moving = true;
                    }
                }
            }
            else if (curFace == ShareSheetFaceKind.Sent && _sentFaceRef.Current is { } sentEl)
            {
                var sr = sentEl.GetBoundingClientRect();
                if (sr.IsFinite && sr.Height > 60f && Math.Abs(sr.Height - _anim.TargetHeight) > 0.5)
                {
                    _anim.TargetHeight = sr.Height;
                    _anim.SurfaceMoving = true;
                    moving = true;
                }
            }
        }

        ApplyAnimVisuals();

        if (_pendingResetAfterClose && _face.Peek() == ShareSheetFaceKind.Button && !_anim.SentFace.Visible)
        {
            _pendingResetAfterClose = false;
            ResetAfterSend();
        }

        if (moving)
        {
            _animTimer = Root.Clock.Schedule(s_frameInterval, OnAnimTick);
        }
        else
        {
            _lastAnimClock = null;
        }
    }

    private void ApplyAnimVisuals()
    {
        bool sheetMode = _isSheetMode.Peek();

        if (sheetMode)
        {
            // Bottom sheet vertical slide & dimmed scrim (clear any floating surface overrides first!)
            if (_scrimRef.Current is { } scrimEl)
            {
                scrimEl.SetStyleOverride("opacity", Math.Clamp(_anim.SheetScrimOpacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
            }
            if (_surfaceRef.Current is { } sheetEl)
            {
                sheetEl.SetStyleOverride("width", null);
                sheetEl.SetStyleOverride("height", null);
                sheetEl.SetStyleOverride("left", null);
                sheetEl.SetStyleOverride("top", null);
                sheetEl.SetStyleOverride("transform", Math.Abs(_anim.SheetOffsetY) > 0.05
                    ? FormattableString.Invariant($"translateY({_anim.SheetOffsetY:0.##}px)")
                    : null);
            }
            if (_stageRef.Current is { } sheetStage)
            {
                sheetStage.SetStyleOverride("overflow", "visible");
                sheetStage.SetStyleOverride("border-radius", null);
            }
            ApplySheetFaceChannel(_buttonFaceRef.Current, _anim.ButtonFace);
            ApplySheetFaceChannel(_panelFaceRef.Current, _anim.PanelFace);
            ApplySheetFaceChannel(_sentFaceRef.Current, _anim.SentFace);
        }
        else
        {
            // Floating morphing surface geometry & viewport-clamped alignment
            if (_surfaceRef.Current is { } surfEl)
            {
                surfEl.SetStyleOverride("width", FormattableString.Invariant($"{_anim.Width:0.##}px"));
                surfEl.SetStyleOverride("height", FormattableString.Invariant($"{_anim.Height:0.##}px"));
                ApplyFloatingSurfacePosition(surfEl, _anim.Width, _anim.Height);
                surfEl.SetStyleOverride("transform", null);
            }

            // Clip stage only during active morph transitions (unclipped at rest & TransitionElapsed == 0 so hit-tests never clip!)
            if (_stageRef.Current is { } stageEl)
            {
                if (_anim.IsMorphClipActive)
                {
                    double clampedR = Math.Min(_anim.Radius, Math.Min(_anim.Width, _anim.Height) * 0.5);
                    stageEl.SetStyleOverride("overflow", "hidden");
                    stageEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{clampedR:0.##}px"));
                }
                else
                {
                    stageEl.SetStyleOverride("overflow", "visible");
                    stageEl.SetStyleOverride("border-radius", null);
                }
            }

            // Three persistent faces anchored cleanly inside the stage
            ApplyFloatingFaceChannel(_buttonFaceRef.Current, _anim.ButtonFace);
            ApplyFloatingFaceChannel(_panelFaceRef.Current, _anim.PanelFace);
            ApplyFloatingFaceChannel(_sentFaceRef.Current, _anim.SentFace);
        }

        // Access list accordion & rotating chevron
        if (_accessListSlotRef.Current is { } accSlot)
        {
            double ah = Math.Max(0.0, _anim.AccessListHeight);
            accSlot.SetStyleOverride("height", FormattableString.Invariant($"{ah:0.##}px"));
            accSlot.SetStyleOverride("pointer-events", _anim.AccessListOpen && ah > 4.0 ? "auto" : "none");
        }
        if (_accessListInnerRef.Current is { } accInner)
        {
            accInner.SetStyleOverride("opacity", Math.Clamp(_anim.AccessListOpacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
        }
        if (_accessChevronRef.Current is { } chevEl)
        {
            chevEl.SetStyleOverride("transform", Math.Abs(_anim.ChevronDegrees) > 0.05
                ? FormattableString.Invariant($"rotate({_anim.ChevronDegrees:0.##}deg)")
                : null);
        }

        // Recipients row shake & hint fade
        if (_recipientsRef.Current is { } recEl)
        {
            recEl.SetStyleOverride("transform", Math.Abs(_anim.ShakeX) > 0.04
                ? FormattableString.Invariant($"translateX({_anim.ShakeX:0.##}px)")
                : null);
        }
        if (_hintRef.Current is { } hintEl)
        {
            double ho = Math.Clamp(_anim.HintOpacity, 0.0, 1.0);
            hintEl.SetStyleOverride("opacity", ho.ToString("0.###", CultureInfo.InvariantCulture));
            hintEl.SetStyleOverride("visibility", ho <= 0.002 ? "hidden" : "visible");
        }

        // Send count rolling digit
        if (_rollCurrentRef.Current is { } rcEl && _rollLeavingRef.Current is { } rlEl)
        {
            double p = _anim.RollProgress;
            double dist = ShareSheetTokens.DigitRoll;
            double curY = (1.0 - p) * dist * _anim.RollDirection;
            double curOp = Math.Clamp(p * 2.5, 0.0, 1.0);
            double leaveY = -p * dist * _anim.RollDirection;
            double leaveOp = Math.Clamp(1.0 - p * 2.5, 0.0, 1.0);

            rcEl.SetStyleOverride("transform", Math.Abs(curY) > 0.05 ? FormattableString.Invariant($"translateY({curY:0.##}px)") : null);
            rcEl.SetStyleOverride("opacity", curOp < 0.999 ? curOp.ToString("0.###", CultureInfo.InvariantCulture) : null);

            rlEl.SetStyleOverride("transform", Math.Abs(leaveY) > 0.05 ? FormattableString.Invariant($"translateY({leaveY:0.##}px)") : null);
            rlEl.SetStyleOverride("opacity", leaveOp.ToString("0.###", CultureInfo.InvariantCulture));
        }

        // Per-chip fill fade, avatar visibility during flight, and reflow spring
        foreach (var kvp in _anim.ChipAnims)
        {
            string id = kvp.Key;
            var ca = kvp.Value;
            if (_chipFillRefs.TryGetValue(id, out var fRef) && fRef.Current is { } fEl)
            {
                fEl.SetStyleOverride("opacity", Math.Clamp(ca.FillOpacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
            }
            if (_chipAvatarRefs.TryGetValue(id, out var aRef) && aRef.Current is { } aEl)
            {
                aEl.SetStyleOverride("opacity", ca.AvatarHiddenDuringFlight ? "0" : "1");
            }
            if (_chipWrapRefs.TryGetValue(id, out var wRef) && wRef.Current is { } wEl)
            {
                wEl.SetStyleOverride("transform", Math.Abs(ca.ReflowX) > 0.05
                    ? FormattableString.Invariant($"translateX({ca.ReflowX:0.##}px)")
                    : null);
            }
        }

        // Repaint DrawingSurfaces (ZERO DOM rebuilds!)
        InvalidateSurfacePaint();
        InvalidatePersonAvatars();
        InvalidateFlightsLayer();
        InvalidateSentAvatars();
        if (_anim.SpinnerActive)
        {
            InvalidateSpinners();
        }
    }

    private string BuildFloatingSurfaceBaseStyle()
    {
        return FormattableString.Invariant(
            $"position:absolute;top:0;left:0;z-index:40;width:{_anim.Width:0.##}px;height:{_anim.Height:0.##}px;overflow:visible;");
    }

    private void ApplyFloatingSurfacePosition(Element surfEl, double width, double height)
    {
        var trigSize = MeasureTriggerSize();
        double relLeft = Align switch
        {
            ShareSheetAlign.Center => (trigSize.Width - width) * 0.5,
            ShareSheetAlign.End => trigSize.Width - width,
            _ => 0.0,
        };
        double relTop = Align == ShareSheetAlign.Center
            ? (trigSize.Height - height) * 0.5
            : 0.0;

        // Clamp within viewport with 8 px margin (matching official ShareSheet.PositionSurface)
        if (_rootRef.Current is { } rootEl && Root?.RootElement is { } hostRoot)
        {
            var rootRect = rootEl.GetBoundingClientRect();
            var vp = hostRoot.GetBoundingClientRect();
            if (rootRect.IsFinite && vp.IsFinite && vp.Width > 0 && vp.Height > 0)
            {
                const double margin = ShareSheetTokens.LayerClampMargin;
                double absX = rootRect.X + relLeft;
                double absY = rootRect.Y + relTop;
                if (vp.Width > 2.0 * margin + width)
                {
                    absX = Math.Clamp(absX, margin, vp.Width - margin - width);
                }
                if (vp.Height > 2.0 * margin + height)
                {
                    absY = Math.Clamp(absY, margin, vp.Height - margin - height);
                }
                relLeft = absX - rootRect.X;
                relTop = absY - rootRect.Y;
            }
        }

        surfEl.SetStyleOverride("left", FormattableString.Invariant($"{relLeft:0.##}px"));
        surfEl.SetStyleOverride("top", FormattableString.Invariant($"{relTop:0.##}px"));
    }

    private void ApplyFloatingFaceChannel(Element? faceEl, ShareSheetFaceAnim f)
    {
        if (faceEl is null)
        {
            return;
        }
        faceEl.SetStyleOverride("display", null);

        // Anchor face inside stage according to Align
        var fr = faceEl.GetBoundingClientRect();
        double fw = fr.IsFinite && fr.Width > 1f ? fr.Width : _anim.Width;
        double fh = fr.IsFinite && fr.Height > 1f ? fr.Height : _anim.Height;
        double fx;
        double fy;
        switch (Align)
        {
            case ShareSheetAlign.Center:
                fx = (_anim.Width - fw) * 0.5;
                fy = (_anim.Height - fh) * 0.5;
                break;
            case ShareSheetAlign.End:
                fx = _anim.Width - fw;
                fy = 0.0;
                break;
            default:
                fx = 0.0;
                fy = 0.0;
                break;
        }
        faceEl.SetStyleOverride("left", FormattableString.Invariant($"{fx:0.##}px"));
        faceEl.SetStyleOverride("top", FormattableString.Invariant($"{fy:0.##}px"));

        ApplyCommonFaceVisuals(faceEl, f);
    }

    private static void ApplySheetFaceChannel(Element? faceEl, ShareSheetFaceAnim f)
    {
        if (faceEl is null)
        {
            return;
        }
        faceEl.SetStyleOverride("left", null);
        faceEl.SetStyleOverride("top", null);
        faceEl.SetStyleOverride("display", f.Visible ? "flex" : "none");
        ApplyCommonFaceVisuals(faceEl, f);
    }

    private static void ApplyCommonFaceVisuals(Element faceEl, ShareSheetFaceAnim f)
    {
        if (!f.Visible)
        {
            faceEl.SetStyleOverride("visibility", "hidden");
            faceEl.SetStyleOverride("opacity", "0");
            faceEl.SetStyleOverride("pointer-events", "none");
            faceEl.SetStyleOverride("transform", null);
            faceEl.SetStyleOverride("filter", null);
            return;
        }

        faceEl.SetStyleOverride("visibility", "visible");
        faceEl.SetStyleOverride("opacity", Math.Clamp(f.Opacity, 0.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture));
        faceEl.SetStyleOverride("pointer-events", f.Active ? "auto" : "none");

        bool hasScale = Math.Abs(f.Scale - 1.0) > 0.0008;
        bool hasShift = Math.Abs(f.ShiftX) > 0.05;
        if (hasScale && hasShift)
        {
            faceEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({f.ShiftX:0.##}px) scale({f.Scale:0.####})"));
        }
        else if (hasScale)
        {
            faceEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({f.Scale:0.####})"));
        }
        else if (hasShift)
        {
            faceEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({f.ShiftX:0.##}px)"));
        }
        else
        {
            faceEl.SetStyleOverride("transform", null);
        }

        faceEl.SetStyleOverride("filter", f.Blur > 0.05
            ? FormattableString.Invariant($"blur({f.Blur:0.##}px)")
            : null);
    }

    private void ApplyPendingFocus(IReadOnlyList<ShareSheetAccess> accessLevels)
    {
        if (_pendingFocusPanel)
        {
            _pendingFocusPanel = false;
            if (!string.IsNullOrEmpty(Link) && _copyBtnRef.Current is { } copyEl)
            {
                copyEl.Focus();
            }
            else if (_closeBtnRef.Current is { } closeEl)
            {
                closeEl.Focus();
            }
        }
        else if (_pendingFocusAccessList)
        {
            _pendingFocusAccessList = false;
            var chosen = ResolveChosenAccess(accessLevels);
            int targetIdx = 0;
            if (chosen is not null)
            {
                for (int i = 0; i < accessLevels.Count; i++)
                {
                    if (string.Equals(accessLevels[i].Value, chosen.Value, StringComparison.Ordinal))
                    {
                        targetIdx = i;
                        break;
                    }
                }
            }
            if (targetIdx >= 0 && targetIdx < _accessOptionRefs.Count)
            {
                _accessOptionRefs[targetIdx].Current?.Focus();
            }
        }
        else if (_pendingFocusAccessRow)
        {
            _pendingFocusAccessRow = false;
            _accessRowRef.Current?.Focus();
        }
        else if (_pendingFocusSentDone)
        {
            _pendingFocusSentDone = false;
            _doneBtnRef.Current?.Focus();
        }
        else if (_pendingFocusTrigger)
        {
            _pendingFocusTrigger = false;
            _triggerBtnRef.Current?.Focus();
        }
    }

    // ────────────────────────── DrawingSurface Callbacks ──────────────────────────

    private void PaintSurfaceLayer(DrawingSurfacePaintContext ctx)
    {
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        var tokens = ArcThemeManager.PeekTokens();
        ShareSheetPainter.PaintSurface(
            ctx.DrawingContext,
            rect,
            (float)_anim.Radius,
            _anim.FillCurrent,
            tokens.BorderSubtle,
            (float)_anim.ShadowElevation,
            tokens.IsDark);
    }

    private void PaintFlightsLayer(DrawingSurfacePaintContext ctx)
    {
        if (_anim.Flights.Count == 0)
        {
            return;
        }
        ShareSheetPainter.PaintFlights(ctx.DrawingContext, _anim.Flights.Values);
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfacePaintRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidatePersonAvatars()
    {
        for (int i = 0; i < _personAvatarRefs.Count; i++)
        {
            if (_personAvatarRefs[i].Current is DrawingSurfaceElement el)
            {
                el.InvalidatePaint();
            }
        }
    }

    private void InvalidateFlightsLayer()
    {
        if (_flightsLayerRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateSentAvatars()
    {
        if (_sentAvatarsRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    private void InvalidateSpinners()
    {
        if (_sendSpinnerRef.Current is DrawingSurfaceElement sendSpin)
        {
            sendSpin.InvalidatePaint();
        }
        for (int i = 0; i < _channelSpinnerRefs.Count; i++)
        {
            if (_channelSpinnerRefs[i].Current is DrawingSurfaceElement chSpin)
            {
                chSpin.InvalidatePaint();
            }
        }
    }

    // ────────────────────────── Utilities ──────────────────────────

    private void Announce(string message) => _announcement.Value = message;

    private void NotifyOpenChanged(bool open)
    {
        _syncingControlledOpen = true;
        try
        {
            OnOpenChanged?.Invoke(open);
        }
        finally
        {
            _syncingControlledOpen = false;
        }
    }

    private void RunOnUi(Action action)
    {
        IDispatcher? d = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (d is not null && !d.CheckAccess())
        {
            d.Post(action);
        }
        else
        {
            action();
        }
    }

    private static string FaceName(ShareSheetFaceKind face) => face switch
    {
        ShareSheetFaceKind.Panel => "panel",
        ShareSheetFaceKind.Sent => "sent",
        _ => "button",
    };

    private static int FindPersonIndex(IReadOnlyList<ShareSheetPerson> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static void EnsureRefCount(List<Ref<Element>> list, int count)
    {
        while (list.Count < count)
        {
            list.Add(new Ref<Element>());
        }
        if (list.Count > count)
        {
            list.RemoveRange(count, list.Count - count);
        }
    }

    private static bool IsDescendantOrSelf(Element node, Element ancestor)
    {
        for (Element? cur = node; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor))
            {
                return true;
            }
        }
        return false;
    }
}
