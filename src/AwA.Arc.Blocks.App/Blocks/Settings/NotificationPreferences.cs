using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI.UI;
using ArcAvatar = AwA.Arc.Avatar;
using ArcButton = AwA.Arc.Button;
using ArcDrawer = AwA.Arc.Drawer;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Delivery channel identifier in <see cref="NotificationPreferences"/>.</summary>
public enum NotificationChannelId
{
    Email,
    Push,
    Slack,
    InApp,
}

/// <summary>Column definition for a delivery channel: id, full label and a short label for narrow layouts.</summary>
public sealed record NotificationChannelDef(NotificationChannelId Id, string Label, string ShortLabel);

/// <summary>Per-channel preview copy for a notification event.</summary>
public sealed record NotificationPreviewCopy(
    string EmailSubject,
    string EmailPreheader,
    string PushTitle,
    string PushBody,
    string SlackLead,
    string SlackDetail,
    string InAppText,
    string InAppContext);

/// <summary>
/// One routable notification event row. <see cref="ActorName"/>/<see cref="ActorPhoto"/> identify the person who
/// triggers it (system events leave them null and show the app mark); <see cref="LockedChannels"/> are always on
/// for the <see cref="LockReason"/>; a non-null <see cref="UnmutableReason"/> prevents muting.
/// </summary>
public sealed record NotificationEventDef(
    string Id,
    string Label,
    NotificationPreviewCopy Preview,
    string? ActorName = null,
    string? ActorInitials = null,
    IReadOnlySet<NotificationChannelId>? LockedChannels = null,
    string? LockReason = null,
    string? UnmutableReason = null,
    string? ActorPhoto = null);

/// <summary>Category grouping notification events in <see cref="NotificationPreferences"/>.</summary>
public sealed record NotificationCategoryDef(string Id, string Title, IReadOnlyList<NotificationEventDef> Events);

/// <summary>Project that can override the workspace default notification routing.</summary>
public sealed record NotificationProjectDef(string Id, string Name, string Lead);

/// <summary>Who the preview is addressed to: the email destination and the sender name on every channel.</summary>
public sealed record NotificationRecipient(string Name, string Email, string Workspace);

/// <summary>Full routing state passed to <see cref="NotificationPreferences.OnChange"/>.</summary>
public sealed record NotificationPreferencesState(
    IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>> Routing,
    IReadOnlyList<string> Muted,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>> Overrides);

/// <summary>
/// A notification routing matrix. Events grouped by category are rows, channels are columns of compact checkboxes,
/// and a live preview shows exactly what the selected event looks like in every enabled channel. Every change
/// autosaves with a tick on the changed cell and an undo toast; project overrides open in a drawer that marks and
/// resets each cell that differs from the default.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Timers are disposed in Component.OnUnmount.")]
public sealed partial class NotificationPreferences : Component
{
    private enum SaveState { Idle, Saving, Saved, Failed }

    private sealed record UndoSnapshot(
        Dictionary<string, Dictionary<NotificationChannelId, bool>> Routing,
        HashSet<string> Muted,
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> Overrides,
        string Label);

    private sealed record ToastInfo(int Id, string Text, bool Undoable);

    private sealed class RenderCtx
    {
        public required IReadOnlyList<NotificationChannelDef> Channels { get; init; }
        public required Dictionary<string, Dictionary<NotificationChannelId, bool>> Routing { get; init; }
        public required HashSet<string> Muted { get; init; }
        public required HashSet<string> Ticks { get; init; }
        public required bool TicksFading { get; init; }
        public required Dictionary<string, int> Ripple { get; init; }
        public required ArcMotionLevel Motion { get; init; }
        public required (int Row, int Col) FocusPos { get; init; }
        public required string SelectedId { get; init; }
    }

    private const double DebounceMs = 380;
    private const double SimulatedSaveMs = 520;
    private const double RippleStaggerMs = 45;
    private const double TickHoldMs = 1150;
    private const double TickFadeMs = 320;
    private const double ToastHoldMs = 5000;
    private const double ToastFadeMs = 200;
    private const double CrossfadeMs = 200;
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);

    private static readonly string[] s_statusLabels = ["Autosave on", "Saving…", "Saved", "Couldn't save"];

    private static readonly SvgDocument s_slackMark = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\">" +
        "<path fill=\"#E01E5A\" d=\"M5.04 15.17a2.53 2.53 0 1 1-2.52-2.53h2.52v2.53zm1.27 0a2.53 2.53 0 0 1 5.05 0v6.31a2.53 2.53 0 1 1-5.05 0v-6.31z\"/>" +
        "<path fill=\"#36C5F0\" d=\"M8.83 5.04a2.53 2.53 0 1 1 2.53-2.52v2.52H8.83zm0 1.27a2.53 2.53 0 0 1 0 5.05H2.52a2.53 2.53 0 0 1 0-5.05h6.31z\"/>" +
        "<path fill=\"#2EB67D\" d=\"M18.96 8.83a2.53 2.53 0 1 1 2.52 2.53h-2.52V8.83zm-1.27 0a2.53 2.53 0 0 1-5.05 0V2.52a2.53 2.53 0 1 1 5.05 0v6.31z\"/>" +
        "<path fill=\"#ECB22E\" d=\"M15.17 18.96a2.53 2.53 0 1 1-2.53 2.52v-2.52h2.53zm0-1.27a2.53 2.53 0 0 1 0-5.05h6.31a2.53 2.53 0 1 1 0 5.05h-6.31z\"/></svg>");

    private static readonly NotificationChannelDef[] s_defaultChannels =
    [
        new(NotificationChannelId.Email, "Email", "Mail"),
        new(NotificationChannelId.Push, "Push", "Push"),
        new(NotificationChannelId.Slack, "Slack", "Slack"),
        new(NotificationChannelId.InApp, "In-app", "App"),
    ];

    private static readonly NotificationCategoryDef[] s_defaultCategories =
    [
        new("activity", "Activity",
        [
            new("mentions", "Mentions & replies",
                new("Noah mentioned you in Launch Checklist",
                    "\"@emma can you verify the migration notes before 4pm?\"",
                    "Noah Lin mentioned you",
                    "Can you verify the migration notes before 4pm?",
                    "Noah Lin mentioned you in #product-launch",
                    "\"@emma can you verify the migration notes before 4pm?\"",
                    "Noah Lin mentioned you in Launch Checklist",
                    "Just now · Core Platform"),
                ActorName: "Noah Lin", ActorInitials: "NL"),
            new("assigned", "Assigned to you",
                new("Assigned: Audit billing webhook retries",
                    "Priya Nair assigned ARC-418 to you · High priority · due Friday.",
                    "New task assigned",
                    "Priya assigned ARC-418: Audit billing webhook retries.",
                    "Priya Nair assigned you ARC-418",
                    "Audit billing webhook retries · High priority · due Friday",
                    "Priya Nair assigned ARC-418 to you",
                    "2m ago · Billing API"),
                ActorName: "Priya Nair", ActorInitials: "PN"),
            new("status", "Status changes",
                new("ARC-402 moved to Ready for review",
                    "Maya Chen moved it from In progress to Ready for review.",
                    "ARC-402 is ready for review",
                    "Maya Chen moved Offline sync for drafts to Ready for review.",
                    "Maya Chen updated ARC-402",
                    "In progress → Ready for review · Offline sync for drafts",
                    "ARC-402 moved to Ready for review",
                    "12m ago · Mobile App"),
                ActorName: "Maya Chen", ActorInitials: "MC"),
        ]),
        new("releases", "Releases",
        [
            new("deploy", "Deploy succeeded",
                new("Production deploy v2.14.0 succeeded",
                    "All 6 regions healthy · 0 errors · 48s rollout.",
                    "Deploy v2.14.0 is live",
                    "Production rollout completed across 6 regions in 48s.",
                    "v2.14.0 deployed to production",
                    "6 regions healthy · 0 errors · 48s rollout",
                    "Production deploy v2.14.0 succeeded",
                    "5m ago · Core Platform")),
            new("build-fail", "Build failed",
                new("Build #1842 failed on main",
                    "2 integration tests failed in Billing.WebhookTests · commit 9f41a2c.",
                    "Build #1842 failed on main",
                    "2 tests failed in Billing.WebhookTests.",
                    "Build #1842 failed on main",
                    "2 tests failed in Billing.WebhookTests · commit 9f41a2c",
                    "Build #1842 failed on main",
                    "1m ago · Billing API")),
        ]),
        new("security", "Security",
        [
            new("signin", "New sign-in",
                new("New sign-in from Zurich, Switzerland",
                    "Chrome on macOS · If this wasn't you, revoke the session now.",
                    "New sign-in to Northwind",
                    "Chrome on macOS from Zurich, Switzerland.",
                    "New sign-in to your account",
                    "Chrome on macOS · Zurich, Switzerland · Review sessions in Settings",
                    "New sign-in from Zurich, Switzerland",
                    "Just now · Security"),
                LockedChannels: new HashSet<NotificationChannelId> { NotificationChannelId.Email },
                LockReason: "Sign-in alerts always go to email",
                UnmutableReason: "Security alerts can't be muted"),
        ]),
    ];

    private static readonly NotificationProjectDef[] s_defaultProjects =
    [
        new("core", "Core Platform", "Noah Lin"),
        new("mobile", "Mobile App", "Priya Nair"),
        new("billing", "Billing API", "Maya Chen"),
    ];

    private State<Dictionary<string, Dictionary<NotificationChannelId, bool>>> _routing = null!;
    private State<HashSet<string>> _muted = null!;
    private State<Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>>> _overrides = null!;
    private State<string> _selectedEventId = null!;
    private readonly State<string?> _outgoingEventId = new((string?)null);
    private readonly State<int> _previewGen = new(0);
    private readonly State<SaveState> _saveState = new(SaveState.Idle);
    private readonly State<ToastInfo?> _toast = new((ToastInfo?)null);
    private readonly State<bool> _toastLeaving = new(false);
    private readonly State<HashSet<string>> _ticks = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<bool> _ticksFading = new(false);
    private readonly State<Dictionary<string, int>> _ripple = new(() => new Dictionary<string, int>(StringComparer.Ordinal));
    private readonly State<bool> _drawerOpen = new(false);
    private readonly State<DrawerSide> _drawerSide = new(DrawerSide.Right);
    private State<string> _drawerProjectId = null!;
    private readonly State<string> _announcement = new("");
    private readonly State<(int Row, int Col)> _focusPos = new((1, 0));
    private readonly State<bool> _barReady = new(false);

    private readonly Stack<UndoSnapshot> _undoStack = new();
    private readonly HashSet<string> _pendingTickKeys = new(StringComparer.Ordinal);
    private readonly Dictionary<int, Ref<Element>> _gridRefs = new();
    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Ref<Element>> _ringRefs = new(StringComparer.Ordinal);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly Ref<Element> _barRef = new();
    private readonly Ref<Element> _triggerRef = new();
    private readonly Action _rippleFrame;

    private bool _initialized;
    private bool _unmounted;
    private int _changeVersion;
    private int _tickGen;
    private int _toastId;
    private int _rippleRun;
    private TimeSpan _rippleStart;
    private double _barTop;
    private double _barHeight;
    private IDisposable? _saveDebounceTimer;
    private IDisposable? _simulatedSaveTimer;
    private IDisposable? _tickTimer;
    private IDisposable? _toastTimer;
    private IDisposable? _rippleTimer;
    private IDisposable? _crossfadeTimer;

    public NotificationPreferences()
    {
        _rippleFrame = RippleFrame;
    }

    /// <summary>Block heading. Default <c>"Notifications"</c>.</summary>
    public string Title { get; set; } = "Notifications";

    /// <summary>Line under the heading. Pass an empty string to hide it.</summary>
    public string Description { get; set; } = "Choose where each event reaches you. Changes save as you go.";

    /// <summary>Event groups in display order. Defaults to the built-in sample categories.</summary>
    public IReadOnlyList<NotificationCategoryDef>? Categories { get; set; }

    /// <summary>Channel columns (email, push, slack, in-app by default).</summary>
    public IReadOnlyList<NotificationChannelDef>? Channels { get; set; }

    /// <summary>Initial workspace default: which channels each event goes to.</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>? Routing { get; set; }

    /// <summary>Event ids that start muted (default <c>["status"]</c>). A muted event keeps its channel choices but sends nothing.</summary>
    public IReadOnlyList<string>? Muted { get; set; }

    /// <summary>Projects that can override the default, each with an id, name and lead.</summary>
    public IReadOnlyList<NotificationProjectDef>? Projects { get; set; }

    /// <summary>
    /// Initial per-project cells, keyed by project then event. Only cells that differ from the default count as overrides.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>? Overrides { get; set; }

    /// <summary>Who the preview is addressed to (default Emma Collins at Northwind).</summary>
    public NotificationRecipient Recipient { get; set; } = new("Emma Collins", "emma@northwind.co", "Northwind");

    /// <summary>Event shown in the preview on first render. Defaults to the first event.</summary>
    public string? DefaultEvent { get; set; }

    /// <summary>
    /// Called once changes settle (debounced about 380 ms) with the full routing, muted list and overrides. Return a
    /// task: while it runs the status reads Saving, when it completes the changed cells show a saved tick, and a fault
    /// shows Couldn't save with a retry. Returning <c>null</c> counts as an immediate success. Without it, saving is simulated.
    /// </summary>
    public Func<NotificationPreferencesState, Task?>? OnChange { get; set; }

    /// <summary>Class on the root section.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Inspection hooks for tests
    internal int UndoDepth => _undoStack.Count;
    internal int TotalOverrideCount => CountOverrides(_overrides.Peek(), _routing.Peek(), null);

    protected override void OnUnmount()
    {
        _unmounted = true;
        _saveDebounceTimer?.Dispose();
        _simulatedSaveTimer?.Dispose();
        _tickTimer?.Dispose();
        _toastTimer?.Dispose();
        _rippleTimer?.Dispose();
        _crossfadeTimer?.Dispose();
    }

    protected override Node Build()
    {
        var categories = Categories is { Count: > 0 } ? Categories : s_defaultCategories;
        var channels = Channels is { Count: > 0 } ? Channels : s_defaultChannels;
        var projects = Projects is { Count: > 0 } ? Projects : s_defaultProjects;
        var events = FlattenEvents(categories);

        if (!_initialized)
        {
            _initialized = true;
            ApplyInitialProps(events, projects);
        }

        var routing = _routing.Value;
        var muted = _muted.Value;
        var overrides = _overrides.Value;
        var motion = ArcThemeManager.MotionLevel;
        string selectedId = _selectedEventId.Value;
        if (!events.Any(e => string.Equals(e.Id, selectedId, StringComparison.Ordinal)) && events.Count > 0)
        {
            selectedId = events[0].Id;
        }

        var focusPos = ClampFocus(_focusPos.Value, events.Count, channels.Count);
        var ctx = new RenderCtx
        {
            Channels = channels,
            Routing = routing,
            Muted = muted,
            Ticks = _ticks.Value,
            TicksFading = _ticksFading.Value,
            Ripple = _ripple.Value,
            Motion = motion,
            FocusPos = focusPos,
            SelectedId = selectedId,
        };

        int overrideCount = CountOverrides(overrides, routing, null);

        // ---- Header: title, save status, overrides trigger
        var trigger = new ArcButton
        {
            Ref = _triggerRef,
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => OpenDrawer(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Layers, "size-3.5 shrink-0 pointer-events-none"),
                new UIText("Project overrides"),
                overrideCount > 0
                    ? new Span(overrideCount.ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "ml-0.5 inline-flex min-w-[18px] items-center justify-center rounded-pill bg-accent-subtle px-1.5 text-[11px] font-semibold text-accent",
                    }
                    : new Fragment(),
            ],
            Rest = new AttributeDictionary
            {
                ["aria-haspopup"] = "dialog",
                ["aria-expanded"] = _drawerOpen.Value ? "true" : "false",
                ["data-slot"] = "arc-notif-overrides-trigger",
            },
        };

        var headerActions = new Div
        {
            Class = "flex flex-wrap items-center gap-2.5",
            Children = [BuildSaveStatus(_saveState.Value), trigger],
        };

        var headerBar = BlockParts.HeaderBar(
            Title,
            string.IsNullOrEmpty(Description) ? null : Description,
            headerActions,
            ArcIcons.Bell);

        // ---- Matrix
        var matrix = BuildMatrix(categories, events, ctx);

        // ---- Preview
        var preview = BuildPreview(events, ctx);

        // Late package stylesheets can reintroduce plain utilities. Keep the
        // container overrides local to this block regardless of registration order.
        var body = new Div
        {
            Class = "flex flex-col gap-5 p-5 @max-[560px]:p-3! @[880px]:flex-row! @[880px]:items-start",
            Children = [matrix, preview],
        };

        var children = new NodeList { headerBar, body };

        if (_toast.Value is { } toast)
        {
            children.Add(BuildToast(toast, _toastLeaving.Value, motion));
        }

        children.Add(BuildOverridesDrawer(projects, categories, channels, routing, overrides, ctx));
        children.Add(new BlockAnnouncer { Message = _announcement.Value });

        // Selected-event bar measurement (glides on the shared morph spring).
        UseEffect(() =>
        {
            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => MeasureSelectedBar();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(MeasureSelectedBar);
                return () => root.LayoutCompleted -= onLayout;
            }
            return null;
        }, selectedId, events.Count);

        return BlockParts.Style(
            new Div
            {
                Ref = _rootRef,
                OnKeyDown = HandleUndoKey,
                Children = children,
            },
            "arc-block-notification-preferences",
            "@container relative flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ------------------------------------------------------------------ initial props

    private void ApplyInitialProps(List<NotificationEventDef> events, IReadOnlyList<NotificationProjectDef> projects)
    {
        if (Routing is not null)
        {
            var copy = new Dictionary<string, Dictionary<NotificationChannelId, bool>>(StringComparer.Ordinal);
            foreach (var kv in Routing)
            {
                copy[kv.Key] = new Dictionary<NotificationChannelId, bool>(kv.Value);
            }
            _routing = new(copy);
        }
        else
        {
            _routing = new(BuildDefaultRouting());
        }

        _muted = new(Muted is null
            ? new HashSet<string>(StringComparer.Ordinal) { "status" }
            : new HashSet<string>(Muted, StringComparer.Ordinal));

        if (Overrides is not null)
        {
            var copy = new Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>>(StringComparer.Ordinal);
            foreach (var pkv in Overrides)
            {
                var inner = new Dictionary<string, Dictionary<NotificationChannelId, bool>>(StringComparer.Ordinal);
                foreach (var ekv in pkv.Value)
                {
                    inner[ekv.Key] = new Dictionary<NotificationChannelId, bool>(ekv.Value);
                }
                copy[pkv.Key] = inner;
            }
            _overrides = new(copy);
        }
        else
        {
            _overrides = new(BuildDefaultOverrides());
        }

        string? initial = !string.IsNullOrEmpty(DefaultEvent) && events.Any(e => string.Equals(e.Id, DefaultEvent, StringComparison.Ordinal))
            ? DefaultEvent
            : events.Count > 0 ? events[0].Id : null;
        _selectedEventId = new(initial ?? "");

        _drawerProjectId = new(projects.Count > 0 ? projects[0].Id : "");
    }

    // ------------------------------------------------------------------ matrix

    private Node BuildMatrix(IReadOnlyList<NotificationCategoryDef> categories, List<NotificationEventDef> events, RenderCtx ctx)
    {
        var channels = ctx.Channels;

        // Header row (row 0): Event label, tri-state column headers, Mute label.
        var colHeaders = new NodeList();
        for (int c = 0; c < channels.Count; c++)
        {
            colHeaders.Add(BuildColumnHeader(events, channels[c], c + 1, ctx));
        }

        var eventHeader = new Div
        {
            Class = "flex min-w-[140px] flex-1 items-center pl-3 text-xs font-medium text-muted @max-[560px]:hidden",
            Children = [new UIText("Event")],
        };
        eventHeader.Attributes["role"] = "columnheader";

        var colHeaderGroup = new Div
        {
            Class = "flex shrink-0 gap-1 @max-[560px]:flex-1 @max-[560px]:basis-full",
            Children = colHeaders,
        };
        colHeaderGroup.Attributes["role"] = "none";

        var muteHeader = new Div
        {
            Class = "flex w-11 shrink-0 items-center justify-center text-[11px] font-medium text-muted @max-[560px]:hidden",
            Children = [new UIText("Mute")],
        };
        muteHeader.Attributes["role"] = "columnheader";

        var headerRow = new Div
        {
            Class = "flex items-center gap-1 px-2 py-1 @max-[560px]:px-1.5",
            Children = [eventHeader, colHeaderGroup, muteHeader],
        };
        headerRow.Attributes["role"] = "row";

        var headerGroup = new Div
        {
            Class = "border-b border-border bg-surface-muted/40",
            Children = [headerRow],
        };
        headerGroup.Attributes["role"] = "rowgroup";

        // Body: category row groups with a gliding selected-event tile behind the rows.
        var bodyChildren = new NodeList();
        if (_barReady.Value)
        {
            string barMotion = ctx.Motion == ArcMotionLevel.Full
                ? "transition-[transform,height] duration-[733ms] ease-[var(--ease-arc-morph)]"
                : "";
            var bar = new Div
            {
                Key = "__selected-bar",
                Ref = _barRef,
                Class = BlockParts.Cn("pointer-events-none absolute left-1 right-1 top-0 z-0 rounded-[10px] bg-accent-subtle/55", barMotion),
                Style = BarStyle(_barTop, _barHeight),
                Children =
                [
                    new Span { Class = "absolute left-0 top-1/2 h-5 w-[3px] -translate-y-1/2 rounded-full bg-accent" },
                ],
            };
            bar.Attributes["aria-hidden"] = "true";
            bar.Attributes["data-slot"] = "arc-notif-selected-bar";
            bodyChildren.Add(bar);
        }

        int rowIndex = 0;
        foreach (var cat in categories)
        {
            var groupChildren = new NodeList
            {
                BuildCategoryTitle(cat.Title),
            };

            foreach (var ev in cat.Events)
            {
                rowIndex++;
                groupChildren.Add(BuildEventRow(ev, rowIndex, ctx));
            }

            var group = new Div
            {
                Key = "cat-" + cat.Id,
                Class = "relative z-10 border-b border-border-subtle last:border-b-0",
                Children = groupChildren,
            };
            group.Attributes["role"] = "rowgroup";
            group.Attributes["aria-label"] = cat.Title;
            bodyChildren.Add(group);
        }

        var bodyGroup = new Div
        {
            Ref = _bodyRef,
            Class = "relative",
            Children = bodyChildren,
        };
        bodyGroup.Attributes["role"] = "none";

        var grid = new Div
        {
            Class = "min-w-0 overflow-hidden rounded-[12px] border border-border bg-surface @[880px]:flex-1",
            OnKeyDown = e => HandleGridKey(e, events.Count, channels.Count),
            Children = [headerGroup, bodyGroup],
        };
        grid.Attributes["role"] = "grid";
        grid.Attributes["aria-label"] = "Notification routing";
        grid.Attributes["data-slot"] = "arc-notif-matrix";
        return grid;
    }

    private static Div BuildCategoryTitle(string title)
    {
        var node = new Div
        {
            Class = "px-3 pb-1 pt-3 text-[11px] font-semibold uppercase tracking-wider text-muted",
            Children = [new UIText(title)],
        };
        node.Attributes["aria-hidden"] = "true";
        return node;
    }

    private Node BuildColumnHeader(List<NotificationEventDef> events, NotificationChannelDef ch, int col, RenderCtx ctx)
    {
        var (allOn, someOn) = GetColumnTriState(events, ctx.Routing, ch.Id);
        bool isStop = ctx.FocusPos == (0, col);

        var btn = new UIButton
        {
            Ref = GridRef(0, col),
            TabIndex = isStop ? 0 : -1,
            Class = "flex h-11 w-full min-w-11 flex-col items-center justify-center gap-1 rounded-[10px] text-secondary outline-none cursor-pointer transition-colors " +
                    "hover:bg-surface-muted hover:text-foreground focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnFocus = _ => SetFocusPos(0, col),
            OnClick = _ => ToggleColumn(events, ch, !allOn),
            Children =
            [
                new Span(ch.Label) { Class = "text-[11px] font-medium leading-none @max-[560px]:hidden" },
                new Span(ch.ShortLabel) { Class = "hidden text-[11px] font-medium leading-none @max-[560px]:inline" },
                BuildCheckGlyph(allOn, someOn && !allOn, locked: false, ctx.Motion, delayMs: 0),
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "checkbox";
        btn.Attributes["aria-checked"] = allOn ? "true" : someOn ? "mixed" : "false";
        btn.Attributes["aria-label"] = $"{ch.Label} for all events";
        btn.Attributes["data-slot"] = "arc-notif-col-" + ChannelSlug(ch.Id);

        var cell = new Div
        {
            Key = "col-" + ChannelSlug(ch.Id),
            Class = "flex w-[70px] shrink-0 items-center justify-center @max-[560px]:w-auto @max-[560px]:flex-1",
            Children = [btn],
        };
        cell.Attributes["role"] = "columnheader";
        return cell;
    }

    private Node BuildEventRow(NotificationEventDef ev, int row, RenderCtx ctx)
    {
        var channels = ctx.Channels;
        bool isSelected = string.Equals(ev.Id, ctx.SelectedId, StringComparison.Ordinal);
        bool isMuted = ctx.Muted.Contains(ev.Id);
        bool unmutable = !string.IsNullOrEmpty(ev.UnmutableReason);
        int muteCol = channels.Count + 1;

        // Row header: event name (Space / Enter shows it in the preview).
        var nameBtn = new UIButton
        {
            Ref = GridRef(row, 0),
            TabIndex = ctx.FocusPos == (row, 0) ? 0 : -1,
            Class = BlockParts.Cn(
                "flex h-11 w-full min-w-0 items-center gap-2 rounded-[10px] pl-3.5 pr-2 text-left text-[13px] outline-none cursor-pointer transition-colors " +
                "focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                isSelected ? "font-medium text-foreground" : "text-secondary hover:text-foreground"),
            OnFocus = _ => SetFocusPos(row, 0),
            OnClick = _ => SelectEvent(ev.Id),
            Children =
            [
                new Span(ev.Label) { Class = BlockParts.Cn("min-w-0 truncate", isMuted ? "opacity-60" : null) },
                isMuted
                    ? new Span("Muted") { Class = "ml-auto shrink-0 rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-muted" }
                    : new Fragment(),
            ],
        };
        nameBtn.Attributes["type"] = "button";
        nameBtn.Attributes["aria-current"] = isSelected ? "true" : "false";
        nameBtn.Attributes["aria-label"] = isMuted ? $"{ev.Label}, muted. Show in preview" : $"{ev.Label}. Show in preview";
        nameBtn.Attributes["data-slot"] = "arc-notif-event-" + ev.Id;

        var nameCell = new Div
        {
            Class = "flex min-w-[140px] flex-1 items-center @max-[560px]:order-1 @max-[560px]:min-w-0",
            Children = [nameBtn],
        };
        nameCell.Attributes["role"] = "rowheader";

        // Channel cells.
        var cells = new NodeList();
        for (int c = 0; c < channels.Count; c++)
        {
            cells.Add(BuildChannelCell(ev, channels[c], row, c + 1, isMuted, ctx));
        }
        var cellGroup = new Div
        {
            Class = "flex shrink-0 gap-1 @max-[560px]:order-3 @max-[560px]:basis-full",
            Children = cells,
        };
        cellGroup.Attributes["role"] = "none";

        // Mute toggle.
        var muteBtn = new UIButton
        {
            Ref = GridRef(row, muteCol),
            TabIndex = ctx.FocusPos == (row, muteCol) ? 0 : -1,
            Class = BlockParts.Cn(
                "flex size-11 shrink-0 items-center justify-center rounded-[10px] outline-none transition-colors " +
                "focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                unmutable
                    ? "cursor-not-allowed text-muted/45"
                    : isMuted
                        ? "cursor-pointer bg-surface-muted text-foreground hover:bg-surface-muted/70"
                        : "cursor-pointer text-muted hover:bg-surface-muted hover:text-foreground"),
            OnFocus = _ => SetFocusPos(row, muteCol),
            OnClick = _ =>
            {
                if (unmutable)
                {
                    Announce(ev.UnmutableReason!);
                    return;
                }
                ToggleMute(ev);
            },
            Children = [BlockParts.Glyph(isMuted ? ArcIcons.BellOff : ArcIcons.Bell, "size-4 shrink-0 pointer-events-none")],
        };
        muteBtn.Attributes["type"] = "button";
        muteBtn.Attributes["aria-pressed"] = isMuted ? "true" : "false";
        muteBtn.Attributes["aria-label"] = unmutable ? $"Mute {ev.Label}. {ev.UnmutableReason}" : $"Mute {ev.Label}";
        if (unmutable)
        {
            muteBtn.Attributes["aria-disabled"] = "true";
        }
        muteBtn.Attributes["data-slot"] = "arc-notif-mute-" + ev.Id;

        var muteCell = new Div
        {
            Class = "flex w-11 shrink-0 items-center justify-center @max-[560px]:order-2",
            Children = [muteBtn],
        };
        muteCell.Attributes["role"] = "gridcell";

        var rowNode = new Div
        {
            Key = "ev-" + ev.Id,
            Ref = RowRef(ev.Id),
            Class = "relative flex items-center gap-1 rounded-[10px] px-1 py-0.5 transition-colors has-[:focus-visible]:bg-surface-muted/60 @max-[560px]:flex-wrap @max-[560px]:gap-y-0!",
            Children = [nameCell, cellGroup, muteCell],
        };
        rowNode.Attributes["role"] = "row";
        rowNode.Attributes["aria-selected"] = isSelected ? "true" : "false";
        rowNode.Attributes["data-muted"] = isMuted ? "true" : "false";
        return rowNode;
    }

    private Node BuildChannelCell(NotificationEventDef ev, NotificationChannelDef ch, int row, int col, bool rowMuted, RenderCtx ctx)
    {
        bool locked = IsLocked(ev, ch.Id);
        bool isOn = locked || GetCell(ctx.Routing, ev.Id, ch.Id);
        string key = CellKey(ev.Id, ch.Id);
        int delayMs = ctx.Ripple.TryGetValue(key, out int order) ? (int)(order * RippleStaggerMs) : 0;

        var content = new NodeList
        {
            BuildCheckGlyph(isOn, mixed: false, locked, ctx.Motion, delayMs),
        };

        if (ctx.Ripple.ContainsKey(key))
        {
            var ring = new Span
            {
                Key = "ring-" + _rippleRun.ToString(CultureInfo.InvariantCulture),
                Ref = RingRef(key),
                Class = "pointer-events-none absolute inset-1 rounded-[10px] border-2 border-accent/60",
                Style = "opacity: 0; transform: scale(0.55);",
            };
            ring.Attributes["aria-hidden"] = "true";
            content.Add(ring);
        }

        if (ctx.Ticks.Contains(key))
        {
            content.Add(BuildTick(ctx));
        }

        var btn = new UIButton
        {
            Ref = GridRef(row, col),
            TabIndex = ctx.FocusPos == (row, col) ? 0 : -1,
            Class = BlockParts.Cn(
                "relative flex h-11 w-full min-w-11 items-center justify-center rounded-[10px] outline-none transition-colors " +
                "focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                locked ? "cursor-not-allowed" : "cursor-pointer hover:bg-surface-muted/70",
                rowMuted ? "opacity-45" : null),
            OnFocus = _ => SetFocusPos(row, col),
            OnClick = _ =>
            {
                if (locked)
                {
                    Announce(ev.LockReason ?? $"{ch.Label} is always on for {ev.Label}");
                    return;
                }
                ToggleCell(ev, ch);
            },
            Children = content,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "checkbox";
        btn.Attributes["aria-checked"] = isOn ? "true" : "false";
        btn.Attributes["aria-label"] = locked
            ? $"{ev.Label} by {ch.Label}, always on. {ev.LockReason ?? "Required"}"
            : $"{ev.Label} by {ch.Label}";
        if (locked)
        {
            btn.Attributes["aria-disabled"] = "true";
        }
        btn.Attributes["data-slot"] = "arc-notif-cell";
        btn.Attributes["data-event"] = ev.Id;
        btn.Attributes["data-channel"] = ChannelSlug(ch.Id);

        var cell = new Div
        {
            Key = key,
            Class = "flex w-[70px] shrink-0 items-center justify-center @max-[560px]:w-auto @max-[560px]:flex-1",
            Children = [btn],
        };
        cell.Attributes["role"] = "gridcell";
        return cell;
    }

    private Node BuildTick(RenderCtx ctx)
    {
        bool full = ctx.Motion == ArcMotionLevel.Full;
        string motionClass = ctx.Motion switch
        {
            ArcMotionLevel.Off => "",
            _ when ctx.TicksFading => full
                ? "opacity-0 scale-90 transition-[opacity,transform] duration-[320ms] ease-[var(--ease-arc-standard)]"
                : "opacity-0 transition-opacity duration-[120ms]",
            _ => full
                ? "opacity-100 scale-100 transition-[opacity,transform] duration-[467ms] ease-[var(--ease-arc-snappy)] starting:opacity-0 starting:scale-50"
                : "opacity-100 transition-opacity duration-[120ms] starting:opacity-0",
        };
        if (ctx.Motion == ArcMotionLevel.Off && ctx.TicksFading)
        {
            motionClass = "opacity-0";
        }

        var tick = new Span
        {
            Key = "tick-" + _tickGen.ToString(CultureInfo.InvariantCulture),
            Class = BlockParts.Cn(
                "pointer-events-none absolute right-0.5 top-0.5 inline-flex size-4 items-center justify-center rounded-full bg-success text-white shadow-resting",
                motionClass),
            Children = [BlockParts.Glyph(ArcIcons.Check, "size-2.5 shrink-0 pointer-events-none")],
        };
        tick.Attributes["aria-hidden"] = "true";
        tick.Attributes["data-slot"] = "arc-notif-saved-tick";
        return tick;
    }

    private static Node BuildCheckGlyph(bool on, bool mixed, bool locked, ArcMotionLevel motion, int delayMs)
    {
        bool filled = on || mixed;
        string? delay = delayMs > 0 ? FormattableString.Invariant($"transition-delay: {delayMs}ms;") : null;

        string fillMotion = motion switch
        {
            ArcMotionLevel.Full => "transition-[transform,opacity] duration-[717ms] ease-[var(--ease-arc-smooth)]",
            ArcMotionLevel.Reduced => "transition-opacity duration-[120ms]",
            _ => "",
        };
        string fadeMotion = motion == ArcMotionLevel.Off ? "" : "transition-opacity duration-[160ms] ease-[var(--ease-arc-standard)]";
        string borderMotion = motion == ArcMotionLevel.Off ? "" : "transition-colors duration-[160ms] ease-[var(--ease-arc-standard)]";

        var fill = new Span
        {
            Class = BlockParts.Cn(
                "pointer-events-none absolute -inset-px rounded-[5px] bg-accent",
                fillMotion,
                filled ? "opacity-100 scale-100" : motion == ArcMotionLevel.Full ? "opacity-0 scale-[0.35]" : "opacity-0"),
            Style = delay,
        };

        var glyphDoc = locked ? ArcIcons.Lock : mixed ? ArcIcons.Minus : ArcIcons.Check;
        var mark = new Span
        {
            Class = BlockParts.Cn("pointer-events-none relative inline-flex text-accent-foreground", fadeMotion, filled ? "opacity-100" : "opacity-0"),
            Style = delay,
            Children = [BlockParts.Glyph(glyphDoc, locked ? "size-2.5 shrink-0" : "size-3 shrink-0")],
        };

        var box = new Span
        {
            Class = BlockParts.Cn(
                "relative inline-flex size-[18px] shrink-0 items-center justify-center rounded-[5px] border bg-surface",
                borderMotion,
                filled ? "border-accent" : "border-border-strong"),
            Style = delay,
            Children = [fill, mark],
        };
        box.Attributes["aria-hidden"] = "true";
        return box;
    }

    // ------------------------------------------------------------------ save status

    private static Node BuildSaveStatus(SaveState state)
    {
        int idx = (int)state;
        string tone = state switch
        {
            SaveState.Saved => "text-success",
            SaveState.Failed => "text-danger",
            _ => "text-muted",
        };

        // Every label stacked invisibly in one grid cell so the status never changes width.
        var stack = new NodeList();
        foreach (var label in s_statusLabels)
        {
            var sizer = new Span(label) { Class = "invisible col-start-1 row-start-1 whitespace-nowrap text-right" };
            sizer.Attributes["aria-hidden"] = "true";
            stack.Add(sizer);
        }
        stack.Add(new ArcBlurSwap
        {
            ContentKey = state.ToString(),
            Mode = ArcSwapMode.BlurSwap,
            Class = "col-start-1 row-start-1 justify-self-end",
            Content = new Span(s_statusLabels[idx]) { Class = BlockParts.Cn("whitespace-nowrap", tone) },
        });
        var children = new NodeList
        {
            new Span { Class = "inline-grid text-xs font-medium", Children = stack },
        };

        var root = new Div
        {
            Class = "inline-flex items-center gap-1.5",
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-notif-save-status";
        root.Attributes["data-state"] = state.ToString().ToLowerInvariant();
        return root;
    }

    // ------------------------------------------------------------------ toast

    private Node BuildToast(ToastInfo toast, bool leaving, ArcMotionLevel motion)
    {
        string motionClass = motion switch
        {
            ArcMotionLevel.Off => leaving ? "opacity-0" : "",
            ArcMotionLevel.Reduced => leaving
                ? "opacity-0 transition-opacity duration-[120ms]"
                : "opacity-100 transition-opacity duration-[120ms] starting:opacity-0",
            _ => leaving
                ? "opacity-0 translate-y-1 transition-[opacity,transform] duration-[200ms] ease-[var(--ease-arc-standard)]"
                : "opacity-100 translate-y-0 transition-[opacity,transform] duration-[467ms] ease-[var(--ease-arc-snappy)] starting:opacity-0 starting:translate-y-3",
        };

        bool failed = _saveState.Value == SaveState.Failed;
        var children = new NodeList
        {
            new Span(toast.Text) { Class = "min-w-0 truncate text-xs text-foreground" },
        };

        if (failed)
        {
            children.Add(new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => RetrySave(),
                Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"), new UIText("Retry")],
                Rest = new AttributeDictionary { ["data-slot"] = "arc-notif-retry" },
            });
        }

        if (toast.Undoable && _undoStack.Count > 0)
        {
            children.Add(new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                OnClick = _ => PerformUndo(),
                Children = [BlockParts.Glyph(ArcIcons.Undo2, "size-3.5 shrink-0 pointer-events-none"), new UIText("Undo")],
                Rest = new AttributeDictionary { ["aria-keyshortcuts"] = "Meta+Z Control+Z", ["data-slot"] = "arc-notif-undo" },
            });
        }

        var node = new Div
        {
            Key = "toast-" + toast.Id.ToString(CultureInfo.InvariantCulture),
            Class = BlockParts.Cn(
                "absolute bottom-4 left-1/2 z-20 flex w-max max-w-[calc(100%-2rem)] -translate-x-1/2 items-center gap-1.5 rounded-[12px] border border-border bg-surface-raised py-1.5 pl-3.5 pr-1.5 shadow-floating",
                motionClass),
            Children = children,
        };
        node.Attributes["role"] = "status";
        node.Attributes["aria-live"] = "polite";
        node.Attributes["data-slot"] = "arc-notif-toast";
        return node;
    }

    // ------------------------------------------------------------------ preview

    private Node BuildPreview(List<NotificationEventDef> events, RenderCtx ctx)
    {
        var selected = events.FirstOrDefault(e => string.Equals(e.Id, ctx.SelectedId, StringComparison.Ordinal));
        var layers = new NodeList();
        int gen = _previewGen.Value;

        string? outgoingId = ctx.Motion == ArcMotionLevel.Off ? null : _outgoingEventId.Value;
        var outgoing = outgoingId is null ? null : events.FirstOrDefault(e => string.Equals(e.Id, outgoingId, StringComparison.Ordinal));
        if (outgoing is not null && !ReferenceEquals(outgoing, selected))
        {
            var outNode = new Div
            {
                Key = FormattableString.Invariant($"pv-out-{gen}-{outgoing.Id}"),
                Class = "pointer-events-none absolute inset-x-0 top-0 opacity-0 transition-opacity duration-[180ms] ease-[var(--ease-arc-standard)] starting:opacity-100",
                Children = [BuildPreviewBody(outgoing, ctx)],
            };
            outNode.Attributes["aria-hidden"] = "true";
            layers.Add(outNode);
        }

        if (selected is not null)
        {
            layers.Add(new Div
            {
                Key = FormattableString.Invariant($"pv-{gen}-{selected.Id}"),
                Class = BlockParts.Cn(
                    "relative",
                    gen > 0 && ctx.Motion != ArcMotionLevel.Off
                        ? "opacity-100 transition-opacity duration-[240ms] ease-[var(--ease-arc-standard)] starting:opacity-0"
                        : null),
                Children = [BuildPreviewBody(selected, ctx)],
            });
        }

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 pb-2.5",
            Children =
            [
                new Span("Preview") { Class = "text-[11px] font-semibold uppercase tracking-wider text-muted" },
                new Span(selected?.Label ?? "") { Class = "min-w-0 truncate text-xs font-medium text-foreground" },
            ],
        };

        var aside = new Div
        {
            Class = "flex w-full shrink-0 flex-col rounded-[12px] border border-border bg-surface-muted/30 p-4 @[880px]:w-[320px]!",
            Children =
            [
                header,
                new Div { Class = "relative", Children = layers },
            ],
        };
        aside.Attributes["role"] = "region";
        aside.Attributes["aria-label"] = selected is null ? "Preview" : $"Preview of {selected.Label}";
        aside.Attributes["data-slot"] = "arc-notif-preview";
        return aside;
    }

    private Node BuildPreviewBody(NotificationEventDef ev, RenderCtx ctx)
    {
        if (ctx.Muted.Contains(ev.Id))
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-2 rounded-[12px] border border-dashed border-border bg-surface px-4 py-6 text-center",
                Children =
                [
                    BlockParts.Glyph(ArcIcons.BellOff, "size-5 shrink-0 text-muted"),
                    new Span($"{ev.Label} is muted") { Class = "text-sm font-medium text-foreground" },
                    new Span("Your channel choices are kept, but nothing is sent until you unmute it.") { Class = "text-xs leading-relaxed text-secondary" },
                ],
            };
        }

        var stack = new NodeList();
        int enabled = 0;
        foreach (var ch in ctx.Channels)
        {
            bool on = IsLocked(ev, ch.Id) || GetCell(ctx.Routing, ev.Id, ch.Id);
            if (on) enabled++;
            stack.Add(new ArcSpringDisclosure
            {
                Key = "prev-" + ChannelSlug(ch.Id),
                IsOpen = on,
                Spring = ArcSpring.Smooth,
                Children = [new Div { Class = "pb-2.5", Children = [BuildChannelPreviewCard(ev, ch)] }],
            });
        }

        stack.Add(new ArcSpringDisclosure
        {
            Key = "prev-empty",
            IsOpen = enabled == 0,
            Spring = ArcSpring.Smooth,
            Children =
            [
                new Div
                {
                    Class = "rounded-[12px] border border-dashed border-border bg-surface px-4 py-6 text-center text-xs text-muted",
                    Children = [new UIText("Every channel is off for this event. Nothing is sent.")],
                },
            ],
        });

        return new Div { Class = "flex flex-col", Children = stack };
    }

    private Node BuildChannelPreviewCard(NotificationEventDef ev, NotificationChannelDef ch)
    {
        var p = ev.Preview;
        string sender = Recipient.Workspace;
        const string Card = "rounded-[10px] border border-border bg-surface p-3 shadow-resting";

        Node ChannelLabel(Node icon, string text, string? trailing) => new Div
        {
            Class = "mb-1.5 flex items-center justify-between gap-2 text-[11px] text-muted",
            Children =
            [
                new Span { Class = "inline-flex min-w-0 items-center gap-1.5 font-medium text-secondary", Children = [icon, new Span(text) { Class = "truncate" }] },
                trailing is null ? new Fragment() : new Span(trailing) { Class = "shrink-0" },
            ],
        };

        Node card = ch.Id switch
        {
            NotificationChannelId.Email => new Div
            {
                Class = Card,
                Children =
                [
                    ChannelLabel(BlockParts.Glyph(ArcIcons.Mail, "size-3 shrink-0"), ch.Label, null),
                    new Div
                    {
                        Class = "mb-2 flex flex-col gap-0.5 border-b border-border-subtle pb-2 text-[11px] text-muted",
                        Children =
                        [
                            new Span($"From {sender}") { Class = "truncate" },
                            new Span($"To {Recipient.Name} <{Recipient.Email}>") { Class = "truncate" },
                        ],
                    },
                    new Div { Class = "text-[13px] font-semibold leading-snug text-foreground", Children = [new UIText(p.EmailSubject)] },
                    new Div { Class = "mt-0.5 text-xs leading-relaxed text-secondary", Children = [new UIText(p.EmailPreheader)] },
                ],
            },
            NotificationChannelId.Push => new Div
            {
                Class = "rounded-[14px] border border-border bg-surface-raised p-3 shadow-raised",
                Children =
                [
                    ChannelLabel(BlockParts.Glyph(ArcIcons.Smartphone, "size-3 shrink-0"), $"{sender} · {ch.Label}", "now"),
                    new Div
                    {
                        Class = "flex items-start gap-2.5",
                        Children =
                        [
                            AppMark("size-7 rounded-[8px] text-xs"),
                            new Div
                            {
                                Class = "min-w-0 flex-1",
                                Children =
                                [
                                    new Div { Class = "text-[13px] font-semibold text-foreground", Children = [new UIText(p.PushTitle)] },
                                    new Div { Class = "mt-0.5 text-xs leading-snug text-secondary", Children = [new UIText(p.PushBody)] },
                                ],
                            },
                        ],
                    },
                ],
            },
            NotificationChannelId.Slack => new Div
            {
                Class = Card,
                Children =
                [
                    ChannelLabel(BlockParts.Glyph(s_slackMark, "size-3 shrink-0"), ch.Label, null),
                    new Div
                    {
                        Class = "flex items-start gap-2.5",
                        Children =
                        [
                            AppMark("size-8 rounded-[8px] text-xs"),
                            new Div
                            {
                                Class = "min-w-0 flex-1",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5",
                                        Children =
                                        [
                                            new Span(sender) { Class = "text-[13px] font-bold text-foreground" },
                                            new Span("APP") { Class = "rounded-[3px] bg-surface-muted px-1 text-[9px] font-semibold text-muted" },
                                            new Span("now") { Class = "text-[11px] text-muted" },
                                        ],
                                    },
                                    new Div { Class = "mt-0.5 text-xs font-medium text-foreground", Children = [new UIText(p.SlackLead)] },
                                    new Div
                                    {
                                        Class = "mt-1 border-l-[3px] border-border-strong pl-2 text-xs leading-relaxed text-secondary",
                                        Children = [new UIText(p.SlackDetail)],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            _ => new Div
            {
                Class = Card,
                Children =
                [
                    ChannelLabel(BlockParts.Glyph(ArcIcons.Inbox, "size-3 shrink-0"), ch.Label, null),
                    new Div
                    {
                        Class = "flex items-start gap-2.5",
                        Children =
                        [
                            ev.ActorName is not null
                                ? new ArcAvatar { Name = ev.ActorName, Initials = ev.ActorInitials, Src = ev.ActorPhoto, Size = ControlSize.Small }
                                : AppMark("size-7 rounded-full text-xs"),
                            new Div
                            {
                                Class = "min-w-0 flex-1",
                                Children =
                                [
                                    new Div { Class = "text-xs font-medium leading-snug text-foreground", Children = [new UIText(p.InAppText)] },
                                    new Div { Class = "mt-0.5 text-[11px] text-muted", Children = [new UIText(p.InAppContext)] },
                                ],
                            },
                            new Span { Class = "mt-1 size-2 shrink-0 rounded-full bg-accent" },
                        ],
                    },
                ],
            },
        };

        if (card is Div div)
        {
            div.Attributes["data-slot"] = "arc-notif-preview-" + ChannelSlug(ch.Id);
        }
        return card;
    }

    private Node AppMark(string sizeClass)
    {
        string letter = string.IsNullOrEmpty(Recipient.Workspace) ? "A" : Recipient.Workspace[..1].ToUpperInvariant();
        var mark = new Span
        {
            Class = BlockParts.Cn("inline-flex shrink-0 items-center justify-center bg-accent font-semibold text-accent-foreground", sizeClass),
            Children = [new UIText(letter)],
        };
        mark.Attributes["aria-hidden"] = "true";
        return mark;
    }

    // ------------------------------------------------------------------ overrides drawer

    private Node BuildOverridesDrawer(
        IReadOnlyList<NotificationProjectDef> projects,
        IReadOnlyList<NotificationCategoryDef> categories,
        IReadOnlyList<NotificationChannelDef> channels,
        Dictionary<string, Dictionary<NotificationChannelId, bool>> routing,
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> overrides,
        RenderCtx ctx)
    {
        string projId = _drawerProjectId.Value;
        var project = projects.FirstOrDefault(p => string.Equals(p.Id, projId, StringComparison.Ordinal)) ?? (projects.Count > 0 ? projects[0] : null);
        projId = project?.Id ?? "";
        int projOverrideCount = CountOverrides(overrides, routing, projId);

        var projectOptions = projects.Select(p =>
        {
            int n = CountOverrides(overrides, routing, p.Id);
            string desc = n == 0 ? $"Lead: {p.Lead}" : $"Lead: {p.Lead} · {n} override{(n == 1 ? "" : "s")}";
            return new SelectOption(p.Id, p.Name, desc);
        }).ToArray();

        // Column header for the override grid.
        var headCells = new NodeList
        {
            new Div { Class = "min-w-0 flex-1 text-[11px] font-medium text-muted", Children = [new UIText("Event")] },
        };
        foreach (var ch in channels)
        {
            headCells.Add(new Div { Class = "w-11 shrink-0 text-center text-[11px] font-medium text-muted", Children = [new UIText(ch.ShortLabel)] });
        }
        headCells.Add(new Div { Class = "w-11 shrink-0" });

        var rows = new NodeList
        {
            new Div { Class = "flex items-center gap-1 border-b border-border pb-1.5", Children = headCells },
        };

        foreach (var cat in categories)
        {
            rows.Add(new Div
            {
                Class = "pt-2.5 pb-0.5 text-[10px] font-semibold uppercase tracking-wider text-muted",
                Children = [new UIText(cat.Title)],
            });

            foreach (var ev in cat.Events)
            {
                var rowCells = new NodeList
                {
                    new Div { Class = "min-w-0 flex-1 truncate text-xs font-medium text-foreground", Children = [new UIText(ev.Label)] },
                };

                bool rowHasOverride = false;
                foreach (var ch in channels)
                {
                    bool locked = IsLocked(ev, ch.Id);
                    bool defVal = locked || GetCell(routing, ev.Id, ch.Id);
                    bool hasOv = !locked && TryGetOverride(overrides, projId, ev.Id, ch.Id, out bool ovVal) && ovVal != defVal;
                    bool effective = locked || (hasOv ? !defVal : defVal);
                    rowHasOverride |= hasOv;
                    string tickKey = OverrideKey(projId, ev.Id, ch.Id);

                    var cellChildren = new NodeList
                    {
                        BuildCheckGlyph(effective, mixed: false, locked, ctx.Motion, delayMs: 0),
                    };
                    if (hasOv)
                    {
                        var dot = new Span { Class = "pointer-events-none absolute left-1 top-1 size-1.5 rounded-full bg-warning" };
                        dot.Attributes["aria-hidden"] = "true";
                        cellChildren.Add(dot);
                    }
                    if (ctx.Ticks.Contains(tickKey))
                    {
                        cellChildren.Add(BuildTick(ctx));
                    }

                    var btn = new UIButton
                    {
                        Key = "ov-" + ev.Id + "-" + ChannelSlug(ch.Id),
                        Class = BlockParts.Cn(
                            "relative flex size-11 shrink-0 items-center justify-center rounded-[10px] outline-none transition-colors " +
                            "focus-visible:ring-2 focus-visible:ring-focus-ring",
                            locked ? "cursor-not-allowed" : "cursor-pointer hover:bg-surface-muted",
                            hasOv ? "bg-warning-subtle/60" : null),
                        OnClick = _ =>
                        {
                            if (locked)
                            {
                                Announce(ev.LockReason ?? $"{ch.Label} is always on for {ev.Label}");
                                return;
                            }
                            ToggleProjectOverride(project!, ev, ch, !effective, defVal);
                        },
                        Children = cellChildren,
                    };
                    btn.Attributes["type"] = "button";
                    btn.Attributes["role"] = "checkbox";
                    btn.Attributes["aria-checked"] = effective ? "true" : "false";
                    btn.Attributes["aria-label"] = locked
                        ? $"{ev.Label} by {ch.Label} in {project?.Name}, always on. {ev.LockReason ?? "Required"}"
                        : hasOv
                            ? $"{ev.Label} by {ch.Label} in {project?.Name}, overrides the default"
                            : $"{ev.Label} by {ch.Label} in {project?.Name}, same as default";
                    if (locked)
                    {
                        btn.Attributes["aria-disabled"] = "true";
                    }
                    rowCells.Add(btn);
                }

                var resetBtn = new UIButton
                {
                    Disabled = !rowHasOverride,
                    Class = "flex size-11 shrink-0 items-center justify-center rounded-[10px] text-muted outline-none transition-colors cursor-pointer " +
                            "hover:bg-surface-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-0",
                    OnClick = _ => ResetProjectRow(project!, ev),
                    Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none")],
                };
                resetBtn.Attributes["type"] = "button";
                resetBtn.Attributes["aria-label"] = $"Reset {ev.Label} in {project?.Name} to the default";
                rowCells.Add(resetBtn);

                rows.Add(new Div
                {
                    Key = "ovrow-" + ev.Id,
                    Class = "flex items-center gap-1 border-b border-border-subtle last:border-b-0",
                    Children = rowCells,
                });
            }
        }

        var closeBtn = new DrawerClose
        {
            Class = "inline-flex size-11 shrink-0 items-center justify-center rounded-pill text-secondary outline-none cursor-pointer transition-colors " +
                    "hover:bg-surface-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring",
            Rest = new AttributeDictionary { ["type"] = "button", ["aria-label"] = "Close project overrides" },
            Children = [BlockParts.Glyph(ArcIcons.X, "size-4 shrink-0 pointer-events-none")],
        };

        var projectBar = new Div
        {
            Class = "flex items-center gap-2.5",
            Children =
            [
                project is null
                    ? new Fragment()
                    : new ArcAvatar { Name = project.Lead, Initials = BlockParts.InitialsOf(project.Lead), Size = ControlSize.Small },
                new ArcSelect
                {
                    Options = projectOptions,
                    Value = projId,
                    ValueChanged = v => _drawerProjectId.Value = v,
                    Size = ControlSize.Medium,
                    Class = "min-w-0 flex-1",
                    Rest = new AttributeDictionary { ["aria-label"] = "Project" },
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Ghost,
                    Size = ControlSize.Small,
                    Disabled = projOverrideCount == 0,
                    OnClick = _ => ResetProject(project!),
                    Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0 pointer-events-none"), new UIText("Reset all")],
                },
            ],
        };

        var summary = new Div
        {
            Class = "text-xs text-secondary",
            Children =
            [
                new UIText(projOverrideCount == 0
                    ? $"{project?.Name} follows your default for every event."
                    : $"{projOverrideCount} cell{(projOverrideCount == 1 ? "" : "s")} in {project?.Name} differ from your default."),
            ],
        };

        var panel = new Div
        {
            Class = "flex min-h-0 flex-1 flex-col gap-4",
            OnKeyDown = HandleUndoKey,
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-3",
                    Children =
                    [
                        new DrawerHeader
                        {
                            Children =
                            [
                                new DrawerTitle { Children = [new UIText("Project overrides")] },
                                new DrawerDescription { Children = [new UIText("Change a cell to differ from your default for one project. Changed cells are marked and can be reset.")] },
                            ],
                        },
                        closeBtn,
                    ],
                },
                projectBar,
                summary,
                new Div
                {
                    Class = "min-h-0 flex-1 overflow-y-auto rounded-[12px] border border-border bg-surface px-3 py-2",
                    Children = rows,
                },
            ],
        };

        return new ArcDrawer
        {
            Open = _drawerOpen.Value,
            OpenChanged = o => _drawerOpen.Value = o,
            Children =
            [
                new DrawerContent
                {
                    Side = _drawerSide.Value,
                    ShowCloseButton = false,
                    Class = _drawerSide.Value == DrawerSide.Bottom ? "max-h-[85vh]" : "w-full sm:max-w-[460px]",
                    OnCloseAutoFocus = e =>
                    {
                        e.PreventDefault();
                        _triggerRef.Current?.Focus();
                    },
                    Children = [panel],
                },
            ],
        };
    }

    private void OpenDrawer()
    {
        double width = _rootRef.Current is { IsAttached: true } el ? el.BoundingRect.Width : 1024;
        _drawerSide.Value = width > 0 && width < 560 ? DrawerSide.Bottom : DrawerSide.Right;
        _drawerOpen.Value = true;
    }

    // ------------------------------------------------------------------ keyboard

    private void HandleUndoKey(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        bool primary = (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0;
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (primary && !shift && string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase))
        {
            e.PreventDefault();
            e.StopPropagation();
            if (_undoStack.Count > 0)
            {
                PerformUndo();
            }
            else
            {
                Announce("Nothing to undo");
            }
        }
    }

    private void HandleGridKey(KeyEvent e, int eventCount, int channelCount)
    {
        if (e.DefaultPrevented) return;
        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        var cur = ClampFocus(_focusPos.Peek(), eventCount, channelCount);
        int lastCol = channelCount + 1;
        (int Row, int Col)? next = e.Key switch
        {
            "ArrowRight" => StepInRow(cur, +1, channelCount),
            "ArrowLeft" => StepInRow(cur, -1, channelCount),
            "ArrowDown" => cur.Row < eventCount ? (cur.Row + 1, cur.Col) : cur,
            "ArrowUp" => cur.Row > 1 ? (cur.Row - 1, cur.Col)
                : cur.Row == 1 && channelCount > 0 ? (0, Math.Clamp(cur.Col, 1, channelCount))
                : cur,
            "Home" => ctrl ? FirstInTable(channelCount) : (cur.Row, cur.Row == 0 ? 1 : 0),
            "End" => ctrl ? (eventCount, lastCol) : (cur.Row, cur.Row == 0 ? channelCount : lastCol),
            _ => null,
        };

        if (next is not { } target) return;
        e.PreventDefault();
        BlockFocusModality.MarkKeyboard();
        FocusCell(target);
    }

    private static (int Row, int Col) StepInRow((int Row, int Col) cur, int dir, int channelCount)
    {
        int min = cur.Row == 0 ? 1 : 0;
        int max = cur.Row == 0 ? channelCount : channelCount + 1;
        return (cur.Row, Math.Clamp(cur.Col + dir, min, max));
    }

    private static (int Row, int Col) FirstInTable(int channelCount) => channelCount > 0 ? (0, 1) : (1, 0);

    private static (int Row, int Col) ClampFocus((int Row, int Col) pos, int eventCount, int channelCount)
    {
        if (eventCount == 0) return (0, Math.Max(1, Math.Min(pos.Col, channelCount)));
        int row = Math.Clamp(pos.Row, channelCount > 0 ? 0 : 1, eventCount);
        int col = row == 0 ? Math.Clamp(pos.Col, 1, channelCount) : Math.Clamp(pos.Col, 0, channelCount + 1);
        return (row, col);
    }

    private void FocusCell((int Row, int Col) pos)
    {
        if (_focusPos.Peek() != pos)
        {
            _focusPos.Value = pos;
        }
        if (_gridRefs.TryGetValue(GridKey(pos.Row, pos.Col), out var r) && r.Current is { IsAttached: true } el)
        {
            el.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
        }
    }

    private void SetFocusPos(int row, int col)
    {
        if (_focusPos.Peek() != (row, col))
        {
            _focusPos.Value = (row, col);
        }
    }

    private static int GridKey(int row, int col) => (row * 64) + col;

    private Ref<Element> GridRef(int row, int col)
    {
        int key = GridKey(row, col);
        if (!_gridRefs.TryGetValue(key, out var r))
        {
            r = new Ref<Element>();
            _gridRefs[key] = r;
        }
        return r;
    }

    private Ref<Element> RowRef(string eventId)
    {
        if (!_rowRefs.TryGetValue(eventId, out var r))
        {
            r = new Ref<Element>();
            _rowRefs[eventId] = r;
        }
        return r;
    }

    private Ref<Element> RingRef(string key)
    {
        if (!_ringRefs.TryGetValue(key, out var r))
        {
            r = new Ref<Element>();
            _ringRefs[key] = r;
        }
        return r;
    }

    // ------------------------------------------------------------------ selected bar glide

    private void MeasureSelectedBar()
    {
        if (!IsMounted || _unmounted) return;
        if (_bodyRef.Current is not { IsAttached: true } bodyEl) return;
        string id = _selectedEventId.Peek();
        if (!_rowRefs.TryGetValue(id, out var rowRef) || rowRef.Current is not { IsAttached: true } rowEl) return;

        var bodyRect = bodyEl.BoundingRect;
        var rowRect = rowEl.BoundingRect;
        if (!bodyRect.IsFinite || !rowRect.IsFinite || rowRect.Height <= 0f) return;

        double top = rowRect.Top - bodyRect.Top;
        double height = rowRect.Height;
        bool ready = _barReady.Peek();
        if (ready && Math.Abs(top - _barTop) <= 0.5 && Math.Abs(height - _barHeight) <= 0.5) return;

        _barTop = top;
        _barHeight = height;
        if (ready && _barRef.Current is { IsAttached: true } barEl)
        {
            string transform = FormattableString.Invariant($"translateY({top:0.##}px)");
            string h = FormattableString.Invariant($"{height:0.##}px");
            barEl.SetStyleOverrides([new("transform", transform), new("height", h)]);
            barEl.SetAttributeOverride("style", BarStyle(top, height));
        }
        else
        {
            _barReady.Value = true;
        }
    }

    private static string BarStyle(double top, double height) =>
        FormattableString.Invariant($"transform: translateY({top:0.##}px); height: {height:0.##}px;");

    // ------------------------------------------------------------------ ripple

    private void StartRipple(Dictionary<string, int> order)
    {
        _rippleTimer?.Dispose();
        _rippleTimer = null;
        _rippleRun++;
        _ripple.Value = order;
        if (order.Count == 0) return;

        int run = _rippleRun;
        if (Root is { } root && root.Clock is { } clock)
        {
            root.RequestAfterLayout(() =>
            {
                if (run != _rippleRun || !IsMounted || _unmounted) return;
                _rippleStart = clock.Now;
                RippleFrame();
            });
        }
        else
        {
            _ripple.Value = new Dictionary<string, int>(StringComparer.Ordinal);
        }
    }

    private void RippleFrame()
    {
        _rippleTimer = null;
        if (!IsMounted || _unmounted || Root?.Clock is not { } clock) return;

        var curve = ArcSpringCurve.For(ArcSpring.Smooth);
        double durationMs = Math.Max(240.0, curve.SettleDuration.TotalMilliseconds);
        double elapsed = (clock.Now - _rippleStart).TotalMilliseconds;
        int maxOrder = 0;

        foreach (var kv in _ripple.Peek())
        {
            maxOrder = Math.Max(maxOrder, kv.Value);
            if (!_ringRefs.TryGetValue(kv.Key, out var r) || r.Current is not { IsAttached: true } el) continue;
            double t = elapsed - (kv.Value * RippleStaggerMs);
            double p = t <= 0 ? 0 : curve.Evaluate(t / durationMs);
            double opacity = t <= 0 ? 0 : 0.6 * (1.0 - p);
            double scale = 0.55 + (0.8 * p);
            el.SetStyleOverrides(
            [
                new("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture)),
                new("transform", FormattableString.Invariant($"scale({scale:0.###})")),
            ]);
        }

        if (elapsed >= (maxOrder * RippleStaggerMs) + durationMs + 40)
        {
            _ripple.Value = new Dictionary<string, int>(StringComparer.Ordinal);
            return;
        }

        _rippleTimer = clock.Schedule(FrameStep, _rippleFrame);
    }

    // ------------------------------------------------------------------ mutations

    private void SelectEvent(string eventId)
    {
        string prev = _selectedEventId.Peek();
        if (string.Equals(prev, eventId, StringComparison.Ordinal)) return;
        _selectedEventId.Value = eventId;

        if (ArcThemeManager.MotionLevel != ArcMotionLevel.Off && !string.IsNullOrEmpty(prev) && Root?.Clock is { } clock)
        {
            _outgoingEventId.Value = prev;
            _previewGen.Value = _previewGen.Peek() + 1;
            int gen = _previewGen.Peek();
            _crossfadeTimer?.Dispose();
            _crossfadeTimer = clock.Schedule(TimeSpan.FromMilliseconds(CrossfadeMs), () =>
            {
                _crossfadeTimer = null;
                if (!_unmounted && _previewGen.Peek() == gen)
                {
                    _outgoingEventId.Value = null;
                }
            });
        }
    }

    private void ToggleCell(NotificationEventDef ev, NotificationChannelDef ch)
    {
        bool next = !GetCell(_routing.Peek(), ev.Id, ch.Id);
        string label = $"{ch.Label} {(next ? "on" : "off")} for {ev.Label}";
        PushUndo(label);

        var routing = CloneRouting(_routing.Peek());
        RowOf(routing, ev.Id)[ch.Id] = next;
        _routing.Value = routing;

        SelectEvent(ev.Id);
        _pendingTickKeys.Add(CellKey(ev.Id, ch.Id));
        CommitChange(label);
    }

    private void ToggleColumn(List<NotificationEventDef> events, NotificationChannelDef ch, bool turnOn)
    {
        var routing = CloneRouting(_routing.Peek());
        var order = new Dictionary<string, int>(StringComparer.Ordinal);
        var changedKeys = new List<string>();
        int idx = 0;

        foreach (var ev in events)
        {
            if (IsLocked(ev, ch.Id)) continue;
            var row = RowOf(routing, ev.Id);
            if (row.GetValueOrDefault(ch.Id) == turnOn) continue;
            row[ch.Id] = turnOn;
            string key = CellKey(ev.Id, ch.Id);
            changedKeys.Add(key);
            order[key] = idx++;
        }

        if (changedKeys.Count == 0)
        {
            Announce($"{ch.Label} is already {(turnOn ? "on" : "off")} for every event");
            return;
        }

        string label = $"{ch.Label} {(turnOn ? "on" : "off")} for all events";
        PushUndo(label);
        _routing.Value = routing;
        foreach (var k in changedKeys) _pendingTickKeys.Add(k);

        if (ArcThemeManager.MotionLevel == ArcMotionLevel.Full)
        {
            StartRipple(order);
        }

        CommitChange(label);
    }

    private void ToggleMute(NotificationEventDef ev)
    {
        var muted = new HashSet<string>(_muted.Peek(), StringComparer.Ordinal);
        bool nowMuted = !muted.Remove(ev.Id);
        if (nowMuted) muted.Add(ev.Id);

        string label = nowMuted ? $"Muted {ev.Label}" : $"Unmuted {ev.Label}";
        PushUndo(label);
        _muted.Value = muted;
        CommitChange(label);
    }

    private void ToggleProjectOverride(NotificationProjectDef project, NotificationEventDef ev, NotificationChannelDef ch, bool nextVal, bool defaultVal)
    {
        string label = $"{project.Name}: {ch.Label} {(nextVal ? "on" : "off")} for {ev.Label}";
        PushUndo(label);

        var next = CloneOverrides(_overrides.Peek());
        if (nextVal == defaultVal)
        {
            if (next.TryGetValue(project.Id, out var pMap) && pMap.TryGetValue(ev.Id, out var eMap))
            {
                eMap.Remove(ch.Id);
                if (eMap.Count == 0) pMap.Remove(ev.Id);
                if (pMap.Count == 0) next.Remove(project.Id);
            }
        }
        else
        {
            if (!next.TryGetValue(project.Id, out var pMap))
            {
                pMap = new Dictionary<string, Dictionary<NotificationChannelId, bool>>(StringComparer.Ordinal);
                next[project.Id] = pMap;
            }
            if (!pMap.TryGetValue(ev.Id, out var eMap))
            {
                eMap = new Dictionary<NotificationChannelId, bool>();
                pMap[ev.Id] = eMap;
            }
            eMap[ch.Id] = nextVal;
        }

        _overrides.Value = next;
        _pendingTickKeys.Add(OverrideKey(project.Id, ev.Id, ch.Id));
        CommitChange(label);
    }

    private void ResetProjectRow(NotificationProjectDef project, NotificationEventDef ev)
    {
        var current = _overrides.Peek();
        if (!current.TryGetValue(project.Id, out var pMap) || !pMap.TryGetValue(ev.Id, out var eMap)) return;

        string label = $"{project.Name}: {ev.Label} reset to default";
        PushUndo(label);
        foreach (var ch in eMap.Keys) _pendingTickKeys.Add(OverrideKey(project.Id, ev.Id, ch));

        var next = CloneOverrides(current);
        next[project.Id].Remove(ev.Id);
        if (next[project.Id].Count == 0) next.Remove(project.Id);
        _overrides.Value = next;
        CommitChange(label);
    }

    private void ResetProject(NotificationProjectDef project)
    {
        var current = _overrides.Peek();
        if (!current.TryGetValue(project.Id, out var pMap)) return;

        string label = $"{project.Name} reset to default";
        PushUndo(label);
        foreach (var ekv in pMap)
        {
            foreach (var ch in ekv.Value.Keys) _pendingTickKeys.Add(OverrideKey(project.Id, ekv.Key, ch));
        }

        var next = CloneOverrides(current);
        next.Remove(project.Id);
        _overrides.Value = next;
        CommitChange(label);
    }

    private void PushUndo(string label)
    {
        _undoStack.Push(new UndoSnapshot(
            CloneRouting(_routing.Peek()),
            new HashSet<string>(_muted.Peek(), StringComparer.Ordinal),
            CloneOverrides(_overrides.Peek()),
            label));
    }

    private void PerformUndo()
    {
        if (_undoStack.Count == 0) return;
        var snap = _undoStack.Pop();

        // Tick every cell the undo changes back.
        var curRouting = _routing.Peek();
        foreach (var key in curRouting.Keys.Union(snap.Routing.Keys, StringComparer.Ordinal))
        {
            foreach (NotificationChannelId ch in Enum.GetValues<NotificationChannelId>())
            {
                if (GetCell(curRouting, key, ch) != GetCell(snap.Routing, key, ch))
                {
                    _pendingTickKeys.Add(CellKey(key, ch));
                }
            }
        }
        CollectOverrideDiff(_overrides.Peek(), snap.Overrides, _pendingTickKeys);

        _ripple.Value = new Dictionary<string, int>(StringComparer.Ordinal);
        _routing.Value = snap.Routing;
        _muted.Value = snap.Muted;
        _overrides.Value = snap.Overrides;
        CommitChange($"Undid: {snap.Label}");
    }

    private void CommitChange(string label)
    {
        Announce(label);
        ShowToast(label, undoable: _undoStack.Count > 0);
        ScheduleDebouncedSave();
    }

    private void Announce(string message) => _announcement.Value = message;

    private void ShowToast(string text, bool undoable)
    {
        _toastId++;
        _toast.Value = new ToastInfo(_toastId, text, undoable);
        _toastLeaving.Value = false;
        ScheduleToastDismiss();
    }

    private void ScheduleToastDismiss()
    {
        _toastTimer?.Dispose();
        _toastTimer = null;
        if (Root?.Clock is not { } clock) return;
        int id = _toastId;
        _toastTimer = clock.Schedule(TimeSpan.FromMilliseconds(ToastHoldMs), () =>
        {
            _toastTimer = null;
            if (_unmounted || id != _toastId) return;
            if (_saveState.Peek() == SaveState.Failed)
            {
                // Keep the retry reachable while the save is failing.
                return;
            }
            _toastLeaving.Value = true;
            _toastTimer = clock.Schedule(TimeSpan.FromMilliseconds(ToastFadeMs), () =>
            {
                _toastTimer = null;
                if (!_unmounted && id == _toastId)
                {
                    _toast.Value = null;
                    _toastLeaving.Value = false;
                }
            });
        });
    }

    // ------------------------------------------------------------------ autosave

    private void ScheduleDebouncedSave()
    {
        _changeVersion++;
        _saveDebounceTimer?.Dispose();
        _saveDebounceTimer = null;
        _saveState.Value = SaveState.Saving;
        if (Root?.Clock is { } clock)
        {
            _saveDebounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(DebounceMs), () =>
            {
                _saveDebounceTimer = null;
                TriggerSave();
            });
        }
        else
        {
            TriggerSave();
        }
    }

    private void RetrySave()
    {
        _saveState.Value = SaveState.Saving;
        Announce("Retrying save");
        TriggerSave();
    }

    private void TriggerSave()
    {
        if (_unmounted) return;
        int version = _changeVersion;
        var keys = _pendingTickKeys.ToArray();
        _pendingTickKeys.Clear();
        var state = SnapshotState();

        if (OnChange is not { } onChange)
        {
            _simulatedSaveTimer?.Dispose();
            if (Root?.Clock is { } clock)
            {
                _simulatedSaveTimer = clock.Schedule(TimeSpan.FromMilliseconds(SimulatedSaveMs), () =>
                {
                    _simulatedSaveTimer = null;
                    CompleteSave(version, keys, success: true);
                });
            }
            else
            {
                CompleteSave(version, keys, success: true);
            }
            return;
        }

        IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        _ = RunSaveAsync(onChange, state, version, keys, dispatcher);
    }

    private async Task RunSaveAsync(
        Func<NotificationPreferencesState, Task?> onChange,
        NotificationPreferencesState state,
        int version,
        string[] keys,
        IDispatcher? dispatcher)
    {
        bool success;
#pragma warning disable CA1031 // Any failure of the consumer's save maps to the "Couldn't save" state.
        try
        {
            if (onChange(state) is { } task)
            {
                await task.ConfigureAwait(false);
            }
            success = true;
        }
        catch (Exception)
        {
            success = false;
        }
#pragma warning restore CA1031

        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(() => CompleteSave(version, keys, success));
        }
        else
        {
            CompleteSave(version, keys, success);
        }
    }

    private void CompleteSave(int version, string[] keys, bool success)
    {
        if (_unmounted) return;
        bool latest = version == _changeVersion && _saveDebounceTimer is null;

        if (success)
        {
            ShowTicks(keys);
            if (latest)
            {
                _saveState.Value = SaveState.Saved;
            }
            return;
        }

        // Keep the failed cells pending so a retry (or the next save) ticks them.
        foreach (var k in keys) _pendingTickKeys.Add(k);
        if (!latest) return;

        _saveState.Value = SaveState.Failed;
        Announce("Couldn't save your notification settings. Use Retry to try again.");
        _toastId++;
        _toast.Value = new ToastInfo(_toastId, "Couldn't save changes", _undoStack.Count > 0);
        _toastLeaving.Value = false;
        _toastTimer?.Dispose();
        _toastTimer = null;
    }

    private void ShowTicks(IReadOnlyCollection<string> keys)
    {
        if (keys.Count == 0) return;
        _tickGen++;
        _ticks.Value = new HashSet<string>(keys, StringComparer.Ordinal);
        _ticksFading.Value = false;

        _tickTimer?.Dispose();
        _tickTimer = null;
        if (Root?.Clock is not { } clock) return;
        int gen = _tickGen;
        _tickTimer = clock.Schedule(TimeSpan.FromMilliseconds(TickHoldMs), () =>
        {
            _tickTimer = null;
            if (_unmounted || gen != _tickGen) return;
            _ticksFading.Value = true;
            _tickTimer = clock.Schedule(TimeSpan.FromMilliseconds(TickFadeMs), () =>
            {
                _tickTimer = null;
                if (!_unmounted && gen == _tickGen)
                {
                    _ticks.Value = new HashSet<string>(StringComparer.Ordinal);
                    _ticksFading.Value = false;
                }
            });
        });
    }

    private NotificationPreferencesState SnapshotState()
    {
        var rOut = new Dictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>(StringComparer.Ordinal);
        foreach (var kv in _routing.Peek()) rOut[kv.Key] = new Dictionary<NotificationChannelId, bool>(kv.Value);

        var oOut = new Dictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>(StringComparer.Ordinal);
        foreach (var pkv in _overrides.Peek())
        {
            var inner = new Dictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>(StringComparer.Ordinal);
            foreach (var ekv in pkv.Value) inner[ekv.Key] = new Dictionary<NotificationChannelId, bool>(ekv.Value);
            oOut[pkv.Key] = inner;
        }

        return new NotificationPreferencesState(rOut, _muted.Peek().ToArray(), oOut);
    }

    // ------------------------------------------------------------------ helpers

    private static string CellKey(string eventId, NotificationChannelId ch) => eventId + ":" + ChannelSlug(ch);

    private static string OverrideKey(string projectId, string eventId, NotificationChannelId ch) => "ov:" + projectId + ":" + eventId + ":" + ChannelSlug(ch);

    private static string ChannelSlug(NotificationChannelId id) => id switch
    {
        NotificationChannelId.Email => "email",
        NotificationChannelId.Push => "push",
        NotificationChannelId.Slack => "slack",
        _ => "in-app",
    };

    private static bool IsLocked(NotificationEventDef ev, NotificationChannelId ch) =>
        ev.LockedChannels is not null && ev.LockedChannels.Contains(ch);

    private static List<NotificationEventDef> FlattenEvents(IReadOnlyList<NotificationCategoryDef> cats)
    {
        var list = new List<NotificationEventDef>();
        foreach (var cat in cats)
        {
            list.AddRange(cat.Events);
        }
        return list;
    }

    private static (bool AllOn, bool SomeOn) GetColumnTriState(
        List<NotificationEventDef> events,
        Dictionary<string, Dictionary<NotificationChannelId, bool>> routing,
        NotificationChannelId channel)
    {
        int on = 0;
        foreach (var ev in events)
        {
            if (IsLocked(ev, channel) || GetCell(routing, ev.Id, channel)) on++;
        }
        return (on == events.Count && events.Count > 0, on > 0);
    }

    private static bool GetCell(Dictionary<string, Dictionary<NotificationChannelId, bool>> routing, string eventId, NotificationChannelId channel) =>
        routing.TryGetValue(eventId, out var row) && row.GetValueOrDefault(channel);

    private static Dictionary<NotificationChannelId, bool> RowOf(Dictionary<string, Dictionary<NotificationChannelId, bool>> routing, string eventId)
    {
        if (!routing.TryGetValue(eventId, out var row))
        {
            row = new Dictionary<NotificationChannelId, bool>();
            routing[eventId] = row;
        }
        return row;
    }

    private static bool TryGetOverride(
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> overrides,
        string projectId,
        string eventId,
        NotificationChannelId channel,
        out bool value)
    {
        if (overrides.TryGetValue(projectId, out var p) && p.TryGetValue(eventId, out var e) && e.TryGetValue(channel, out value))
        {
            return true;
        }
        value = false;
        return false;
    }

    /// <summary>Counts override cells that differ from the default, for one project or (when <paramref name="projectId"/> is null) all.</summary>
    private static int CountOverrides(
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> overrides,
        Dictionary<string, Dictionary<NotificationChannelId, bool>> routing,
        string? projectId)
    {
        int count = 0;
        foreach (var pkv in overrides)
        {
            if (projectId is not null && !string.Equals(pkv.Key, projectId, StringComparison.Ordinal)) continue;
            foreach (var ekv in pkv.Value)
            {
                foreach (var ckv in ekv.Value)
                {
                    if (ckv.Value != GetCell(routing, ekv.Key, ckv.Key)) count++;
                }
            }
        }
        return count;
    }

    private static void CollectOverrideDiff(
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> a,
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> b,
        HashSet<string> into)
    {
        void Walk(Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> x, Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> y)
        {
            foreach (var pkv in x)
            {
                foreach (var ekv in pkv.Value)
                {
                    foreach (var ckv in ekv.Value)
                    {
                        bool same = TryGetOverride(y, pkv.Key, ekv.Key, ckv.Key, out bool other) && other == ckv.Value;
                        if (!same) into.Add(OverrideKey(pkv.Key, ekv.Key, ckv.Key));
                    }
                }
            }
        }

        Walk(a, b);
        Walk(b, a);
    }

    private static Dictionary<string, Dictionary<NotificationChannelId, bool>> CloneRouting(Dictionary<string, Dictionary<NotificationChannelId, bool>> src)
    {
        var copy = new Dictionary<string, Dictionary<NotificationChannelId, bool>>(src.Count, StringComparer.Ordinal);
        foreach (var kv in src) copy[kv.Key] = new Dictionary<NotificationChannelId, bool>(kv.Value);
        return copy;
    }

    private static Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> CloneOverrides(
        Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> src)
    {
        var copy = new Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>>(src.Count, StringComparer.Ordinal);
        foreach (var pkv in src)
        {
            var inner = new Dictionary<string, Dictionary<NotificationChannelId, bool>>(pkv.Value.Count, StringComparer.Ordinal);
            foreach (var ekv in pkv.Value) inner[ekv.Key] = new Dictionary<NotificationChannelId, bool>(ekv.Value);
            copy[pkv.Key] = inner;
        }
        return copy;
    }

    private static Dictionary<string, Dictionary<NotificationChannelId, bool>> BuildDefaultRouting() =>
        new(StringComparer.Ordinal)
        {
            ["mentions"] = new() { [NotificationChannelId.Email] = true, [NotificationChannelId.Push] = true, [NotificationChannelId.Slack] = true, [NotificationChannelId.InApp] = true },
            ["assigned"] = new() { [NotificationChannelId.Email] = true, [NotificationChannelId.Push] = false, [NotificationChannelId.Slack] = true, [NotificationChannelId.InApp] = true },
            ["status"] = new() { [NotificationChannelId.Email] = false, [NotificationChannelId.Push] = false, [NotificationChannelId.Slack] = false, [NotificationChannelId.InApp] = true },
            ["deploy"] = new() { [NotificationChannelId.Email] = false, [NotificationChannelId.Push] = false, [NotificationChannelId.Slack] = true, [NotificationChannelId.InApp] = true },
            ["build-fail"] = new() { [NotificationChannelId.Email] = true, [NotificationChannelId.Push] = true, [NotificationChannelId.Slack] = true, [NotificationChannelId.InApp] = true },
            ["signin"] = new() { [NotificationChannelId.Email] = true, [NotificationChannelId.Push] = true, [NotificationChannelId.Slack] = false, [NotificationChannelId.InApp] = true },
        };

    private static Dictionary<string, Dictionary<string, Dictionary<NotificationChannelId, bool>>> BuildDefaultOverrides() =>
        new(StringComparer.Ordinal)
        {
            ["billing"] = new(StringComparer.Ordinal)
            {
                ["deploy"] = new() { [NotificationChannelId.Push] = true },
                ["build-fail"] = new() { [NotificationChannelId.Slack] = false },
            },
            ["mobile"] = new(StringComparer.Ordinal)
            {
                ["status"] = new() { [NotificationChannelId.Push] = true },
            },
        };
}
