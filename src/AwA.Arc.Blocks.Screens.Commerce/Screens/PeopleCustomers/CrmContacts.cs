using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Full-page Vela CRM Contacts screen (1:1 port of official <c>uiarc.dev/components/screens/crm-contacts</c>):
/// <para>
/// Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline,
/// Status &amp; Owner filters, column visibility menu, sortable &amp; resizable columns, row checkboxes with
/// same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo),
/// right-side edge-resizable person record panel (docked at &gt;= 1080px, slide-over sheet below 1080px)
/// with quick actions, editable Status &amp; Owner, day-grouped timeline, interactive deal stage tracks, and
/// note composer; plus live Companies, Deals (with monthly target progress &amp; rolling counters), and Tasks
/// pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes,
/// and reduced/off motion support.
/// </para>
/// </summary>
public sealed partial class CrmContacts : Component
{
    private const int RecordDefaultWidth = 376;
    private const int RecordMinWidth = 300;
    private const int RecordMaxWidth = 540;

    private static readonly IReadOnlyList<CrmOwner> s_defaultOwners = CrmContactsSampleData.CreateDefaultOwners();
    private static readonly string[] s_savedViewOrder = ["all", "mine", "starred", "cold"];

    private static readonly CrmColumnDef[] s_columns =
    [
        new("name", "Person", "name", 206, 150, 340, AlwaysVisible: true),
        new("company", "Company", "company", 142, 104, 240),
        new("status", "Status", "status", 112, 92, 180),
        new("owner", "Owner", "owner", 138, 100, 220),
        new("pipeline", "Pipeline", "pipeline", 118, 90, 200),
        new("lastContact", "Last contact", "lastContact", 144, 106, 220),
        new("source", "Source", "source", 124, 90, 200),
    ];

    // Isolated reactive leaf states (NEVER written inside Build() -> 0 root rebuilds, 0 AW1005!)
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _headerVersion = new(0);
    private readonly State<int> _toolbarVersion = new(0);
    private readonly State<int> _tableVersion = new(0);
    private readonly State<int> _pagesVersion = new(0);
    private readonly State<int> _recordVersion = new(0);
    private readonly State<int> _modalVersion = new(0);
    private readonly State<int> _toastVersion = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _searchInputRef = new();
    private readonly Ref<Element> _gridRef = new();
    private readonly Ref<Element> _noteTextareaRef = new();
    private readonly Ref<Element> _statusFilterTriggerRef = new();
    private readonly Ref<Element> _ownerFilterTriggerRef = new();
    private readonly Ref<Element> _columnsTriggerRef = new();
    private readonly Ref<Element> _bulkStatusTriggerRef = new();
    private readonly Ref<Element> _bulkOwnerTriggerRef = new();
    private readonly Ref<Element> _recordStatusTriggerRef = new();
    private readonly Ref<Element> _recordOwnerTriggerRef = new();

    private readonly HashSet<string> _checkedIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hiddenColumns = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _columnWidths = new(StringComparer.Ordinal);

    private List<CrmContact> _contacts = [];
    private List<CrmTask> _tasks = [];

    private string _activePage = "people";
    private string _activeView = "all";
    private string _recordTab = "overview";
    private string _statusFilter = "all";
    private string _ownerFilter = "all";
    private string _searchQuery = "";
    private string _sortKey = "lastContact";
    private int _sortDir = -1; // newest touch first by default

    private string? _selectedId;
    private string? _focusedContactId;
    private bool _sidebarOpenNarrow;
    private bool _recordSheetOpen;
    private int _recordWidth = RecordDefaultWidth;

    private string? _openMenu;
    private string? _openRecordMenu;
    private string? _copiedEmailContactId;
    private string? _lastAddedActivityId;
    private string _noteDraft = "";
    private string _newTaskTitle = "";
    private string _newTaskContactId = "";

    // New person modal draft fields
    private bool _newPersonOpen;
    private string _draftName = "";
    private string _draftRole = "";
    private string _draftCompany = "";
    private string _draftEmail = "";
    private string _draftPhone = "";
    private string _draftLocation = "";
    private string _draftSource = "Inbound web";
    private string _draftTag = "Lead";
    private string _draftOwner = "Ryan Sullivan";
    private string? _draftError;

    // Toast + undo
    private string? _toastText;
    private Action? _toastUndo;
    private string? _lastCopiedCsv;
    private string? _lastCopiedEmail;

    // Column / record resize drag tracking
    private string? _resizingColId;
    private bool _resizingRecord;
    private float _resizeStartX;
    private int _resizeStartWidth;
    private long _resizePointerId = -1;

    private int _idSeq = 100;
    private bool _initialized;
    private bool _readyFired;

    /// <summary>Creates a new <see cref="CrmContacts"/> full-page screen.</summary>
    public CrmContacts()
    {
    }

    // ---- Official Public API ----

    /// <summary>Controlled contacts list. Pair with <see cref="OnContactsChange"/>.</summary>
    public IReadOnlyList<CrmContact>? Contacts { get; set; }

    /// <summary>Initial contacts when uncontrolled (defaults to Vela sample contacts).</summary>
    public IReadOnlyList<CrmContact>? DefaultContacts { get; set; }

    /// <summary>Called with the full updated list after any contact mutation.</summary>
    public Action<IReadOnlyList<CrmContact>>? OnContactsChange { get; set; }

    /// <summary>Deal pipeline stages in order. The last stage counts as closed won.</summary>
    public IReadOnlyList<string> Stages { get; set; } = ["Qualified", "Proposal", "Negotiation", "Won"];

    /// <summary>Controlled ID of the selected contact displayed in the record panel.</summary>
    public string? SelectedId { get; set; }

    /// <summary>Initial selected contact ID when uncontrolled (defaults to the first contact).</summary>
    public string? DefaultSelectedId { get; set; }

    /// <summary>Called when the selected person changes.</summary>
    public Action<string>? OnSelectedChange { get; set; }

    /// <summary>Signed-in user (author of calls/notes, owner for My contacts, sidebar footer).</summary>
    public string CurrentUser { get; set; } = "Ryan Sullivan";

    /// <summary>Email address shown on the second line of the sidebar account footer.</summary>
    public string CurrentUserEmail { get; set; } = "ryan@vela.so";

    /// <summary>Available account owners for filters, menus, and avatars.</summary>
    public IReadOnlyList<CrmOwner>? Owners { get; set; }

    /// <summary>Initial follow-up tasks shown on the Tasks page and sidebar Follow ups widget.</summary>
    public IReadOnlyList<CrmTask>? DefaultTasks { get; set; }

    /// <summary>Called whenever a follow-up task is added or toggled done/undone.</summary>
    public Action<IReadOnlyList<CrmTask>>? OnTasksChange { get; set; }

    /// <summary>ISO day (<c>yyyy-MM-dd</c>) from which relative dates, Going cold, and overdue tasks are computed.</summary>
    public string Today { get; set; } = "2026-11-12";

    /// <summary>Workspace name displayed in the sidebar and breadcrumbs.</summary>
    public string Workspace { get; set; } = "Vela";

    /// <summary>Monthly closed-won target displayed on the Deals page.</summary>
    public decimal MonthlyTarget { get; set; } = 250000m;

    /// <summary>Initial saved view (<c>"all"</c>, <c>"mine"</c>, <c>"starred"</c>, or <c>"cold"</c>).</summary>
    public string DefaultView { get; set; } = "all";

    /// <summary>Initial page (<c>"people"</c>, <c>"companies"</c>, <c>"deals"</c>, or <c>"tasks"</c>).</summary>
    public string DefaultPage { get; set; } = "people";

    /// <summary>ISO currency code for deal amounts and totals (default <c>"USD"</c>).</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>Locale used for number formatting (default <c>"en-US"</c>).</summary>
    public string Locale { get; set; } = "en-US";

    /// <summary>Title of the People page and its primary sidebar navigation item.</summary>
    public string Title { get; set; } = "People";

    /// <summary>Optional local motion level override (defaults to <see cref="ArcThemeManager"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked once on mount for programmatic inspection or integration.</summary>
    public Action<CrmContacts>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the outer root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the outer root element.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- Inspection Properties ----

    internal int BuildCount { get; private set; }
    public string ActivePage => _activePage;
    public string ActiveView => _activeView;
    public string ActiveRecordTab => _recordTab;
    public string StatusFilter => _statusFilter;
    public string OwnerFilter => _ownerFilter;
    public string SearchQuery => _searchQuery;
    public string SortKey => _sortKey;
    public int SortDir => _sortDir;
    public int RecordPanelWidth => _recordWidth;
    public bool RecordSheetOpen => _recordSheetOpen;
    public bool NarrowSidebarOpen => _sidebarOpenNarrow;
    public bool NewPersonModalOpen => _newPersonOpen;
    public string? LastCopiedCsv => _lastCopiedCsv;
    public string? LastCopiedEmail => _lastCopiedEmail;
    public string? ToastText => _toastText;
    public IReadOnlyCollection<string> CheckedIds => _checkedIds;
    public IReadOnlyList<CrmContact> CurrentContacts => EffectiveContacts;
    public IReadOnlyList<CrmTask> CurrentTasks => _tasks;
    public string? CurrentSelectedId => EffectiveSelectedId;

    internal IReadOnlyList<CrmContact> EffectiveContacts => Contacts ?? _contacts;

    internal IReadOnlyList<CrmOwner> EffectiveOwners => Owners is { Count: > 0 } ? Owners : s_defaultOwners;

    internal string? EffectiveSelectedId
    {
        get
        {
            if (SelectedId is not null) return SelectedId;
            if (!string.IsNullOrEmpty(_selectedId) && FindContact(_selectedId) is not null) return _selectedId;
            var list = EffectiveContacts;
            return list.Count > 0 ? list[0].Id : null;
        }
    }

    internal ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    internal bool HasActiveFilters =>
        _statusFilter != "all" || _ownerFilter != "all" || _searchQuery.Length > 0 || _activeView != "all";

    // ----------------------------------------------------------------- Lifecycle & Root Build

    protected override void OnMount()
    {
        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override Node Build()
    {
        BuildCount++;
        EnsureInitialized();

        var sidebar = new SidebarLeaf { Owner = this, Version = _sidebarVersion, OverlayOnly = false };
        var narrowSidebarOverlay = new SidebarLeaf { Owner = this, Version = _sidebarVersion, OverlayOnly = true };

        var header = new HeaderLeaf { Owner = this, Version = _headerVersion };
        var toolbar = new ToolbarLeaf { Owner = this, Version = _toolbarVersion };
        var peopleTable = new PeopleTableLeaf { Owner = this, Version = _tableVersion };
        var secondaryPages = new SecondaryPagesLeaf { Owner = this, Version = _pagesVersion };
        var recordPanel = new RecordPanelLeaf { Owner = this, Version = _recordVersion, SheetOnly = false };
        var recordSheet = new RecordPanelLeaf { Owner = this, Version = _recordVersion, SheetOnly = true };
        var newPersonModal = new NewPersonModalLeaf { Owner = this, Version = _modalVersion };
        var toast = new ToastLeaf { Owner = this, Version = _toastVersion };

        var mainWorkspace = new Div
        {
            Class = "relative flex flex-1 min-w-0 min-h-0 flex-col bg-surface overflow-hidden",
            Children = [header, toolbar, peopleTable, secondaryPages, toast],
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
            Ref = _rootRef,
            OnKeyDown = HandleRootKeyDown,
            Children =
            [
                sidebar,
                mainWorkspace,
                recordPanel,
                narrowSidebarOverlay,
                recordSheet,
                newPersonModal,
                announcer,
            ],
        };

        return BlockParts.Style(
            root,
            "arc-screen-crm-contacts",
            "@container relative flex w-full h-full min-h-[600px] min-w-0 flex-row overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;

        _contacts = DefaultContacts is not null
            ? new List<CrmContact>(DefaultContacts)
            : CrmContactsSampleData.CreateDefaultContacts();

        _tasks = DefaultTasks is not null
            ? new List<CrmTask>(DefaultTasks)
            : CrmContactsSampleData.CreateDefaultTasks();

        _activePage = DefaultPage is "companies" or "deals" or "tasks" ? DefaultPage : "people";
        _activeView = DefaultView is "mine" or "starred" or "cold" ? DefaultView : "all";

        for (int i = 0; i < s_columns.Length; i++)
        {
            _columnWidths[s_columns[i].Id] = s_columns[i].DefaultWidth;
        }

        var list = EffectiveContacts;
        if (!string.IsNullOrEmpty(DefaultSelectedId) && FindContact(DefaultSelectedId) is not null)
        {
            _selectedId = DefaultSelectedId;
        }
        else if (list.Count > 0)
        {
            _selectedId = list[0].Id;
        }

        _focusedContactId = EffectiveSelectedId;
        _draftOwner = CurrentUser;
        _newTaskContactId = EffectiveSelectedId ?? "";
    }

    // ----------------------------------------------------------------- Public & Internal Actions

    public void SetPage(string page)
    {
        EnsureInitialized();
        string normalized = page is "companies" or "deals" or "tasks" or "people" ? page : "people";
        if (string.Equals(_activePage, normalized, StringComparison.Ordinal)) return;

        _activePage = normalized;
        _openMenu = null;
        _sidebarOpenNarrow = false;
        BumpAllMainViews();
        Announce("Switched to " + normalized);
    }

    public void SetView(string view)
    {
        EnsureInitialized();
        string normalized = view is "mine" or "starred" or "cold" or "all" ? view : "all";
        if (string.Equals(_activeView, normalized, StringComparison.Ordinal)) return;

        _activeView = normalized;
        _openMenu = null;
        BumpHeader();
        BumpToolbar();
        BumpTable();
        Announce("Showing view " + normalized);
    }

    public void SetRecordTab(string tab)
    {
        EnsureInitialized();
        string normalized = tab is "overview" or "timeline" or "deals" or "notes" ? tab : "overview";
        if (string.Equals(_recordTab, normalized, StringComparison.Ordinal)) return;

        _recordTab = normalized;
        _openRecordMenu = null;
        BumpRecord();
    }

    public void SetSearchQuery(string query)
    {
        EnsureInitialized();
        string next = query ?? "";
        if (string.Equals(_searchQuery, next, StringComparison.Ordinal)) return;

        _searchQuery = next;
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        BumpTable();
        BumpPages();
    }

    public void SetStatusFilter(string status)
    {
        EnsureInitialized();
        _statusFilter = string.IsNullOrWhiteSpace(status) ? "all" : status;
        CloseToolbarMenu(restoreFocus: true);
        BumpHeader();
        BumpToolbar();
        BumpTable();
        Announce(_statusFilter == "all" ? "Cleared status filter" : "Filtered status to " + _statusFilter);
    }

    public void SetOwnerFilter(string owner)
    {
        EnsureInitialized();
        _ownerFilter = string.IsNullOrWhiteSpace(owner) ? "all" : owner;
        CloseToolbarMenu(restoreFocus: true);
        BumpHeader();
        BumpToolbar();
        BumpTable();
        Announce(_ownerFilter == "all" ? "Cleared owner filter" : "Filtered owner to " + _ownerFilter);
    }

    public void ClearFilters()
    {
        EnsureInitialized();
        _activeView = "all";
        _statusFilter = "all";
        _ownerFilter = "all";
        _searchQuery = "";
        _openMenu = null;
        BumpAllMainViews();
        Announce("Reset all filters");
    }

    public void ToggleColumnVisibility(string colId)
    {
        EnsureInitialized();
        if (colId == "name") return;
        if (!_hiddenColumns.Add(colId))
        {
            _hiddenColumns.Remove(colId);
        }
        BumpToolbar();
        BumpTable();
    }

    public void ToggleSort(string key)
    {
        EnsureInitialized();
        if (string.Equals(_sortKey, key, StringComparison.Ordinal))
        {
            _sortDir = -_sortDir;
        }
        else
        {
            _sortKey = key;
            _sortDir = key == "lastContact" || key == "pipeline" ? -1 : 1;
        }
        BumpTable();
        Announce("Sorted by " + key + (_sortDir > 0 ? " ascending" : " descending"));
    }

    public void SelectContact(string contactId, bool openSheetOnNarrow = false)
    {
        EnsureInitialized();
        var contact = FindContact(contactId);
        if (contact is null) return;

        bool changed = !string.Equals(EffectiveSelectedId, contact.Id, StringComparison.Ordinal);
        if (SelectedId is null)
        {
            _selectedId = contact.Id;
        }
        _focusedContactId = contact.Id;
        _openRecordMenu = null;
        if (changed)
        {
            _noteDraft = "";
            _copiedEmailContactId = null;
        }
        if (openSheetOnNarrow && IsNarrowRecordViewport())
        {
            _recordSheetOpen = true;
        }

        OnSelectedChange?.Invoke(contact.Id);
        BumpTable();
        BumpRecord();
    }

    private bool IsNarrowRecordViewport()
    {
        if (_rootRef.Current is { IsAttached: true } el && el.BoundingRect.IsFinite && el.BoundingRect.Width > 0f)
        {
            return el.BoundingRect.Width < 1080f;
        }
        return false;
    }

    public void OpenContactFromFollowUp(string contactId)
    {
        EnsureInitialized();
        if (_activePage != "people")
        {
            _activePage = "people";
            BumpAllMainViews();
        }
        SelectContact(contactId, openSheetOnNarrow: true);
    }

    public void OpenRecordSheet()
    {
        EnsureInitialized();
        _recordSheetOpen = true;
        BumpRecord();
    }

    public void CloseRecordSheet()
    {
        if (!_recordSheetOpen) return;
        _recordSheetOpen = false;
        _openRecordMenu = null;
        BumpRecord();
    }

    public void ToggleNarrowSidebar()
    {
        EnsureInitialized();
        _sidebarOpenNarrow = !_sidebarOpenNarrow;
        BumpSidebar();
    }

    public void CloseNarrowSidebar()
    {
        if (!_sidebarOpenNarrow) return;
        _sidebarOpenNarrow = false;
        BumpSidebar();
    }

    public void ToggleRowChecked(string contactId)
    {
        EnsureInitialized();
        if (!_checkedIds.Add(contactId))
        {
            _checkedIds.Remove(contactId);
        }
        _openMenu = null;
        BumpToolbar();
        BumpTable();
    }

    public void ClearCheckedRows()
    {
        if (_checkedIds.Count == 0) return;
        _checkedIds.Clear();
        _openMenu = null;
        BumpToolbar();
        BumpTable();
    }

    internal void ToggleSelectAllVisible(IReadOnlyList<CrmContact> visible)
    {
        EnsureInitialized();
        bool allChecked = visible.Count > 0;
        for (int i = 0; i < visible.Count; i++)
        {
            if (!_checkedIds.Contains(visible[i].Id))
            {
                allChecked = false;
                break;
            }
        }

        if (allChecked)
        {
            for (int i = 0; i < visible.Count; i++) _checkedIds.Remove(visible[i].Id);
        }
        else
        {
            for (int i = 0; i < visible.Count; i++) _checkedIds.Add(visible[i].Id);
        }
        _openMenu = null;
        BumpToolbar();
        BumpTable();
    }

    public void ToggleStarred(string contactId)
    {
        EnsureInitialized();
        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        string? name = null;
        bool nextStar = false;

        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (string.Equals(c.Id, contactId, StringComparison.Ordinal))
            {
                nextStar = !c.Starred;
                name = c.Name;
                next.Add(c with { Starred = nextStar });
            }
            else
            {
                next.Add(c);
            }
        }

        if (name is null) return;
        CommitContacts(next);
        Announce(nextStar ? "Added " + name + " to favorites" : "Removed " + name + " from favorites");
    }

    public void UpdateContactStatus(string contactId, string newStatus)
    {
        EnsureInitialized();
        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        string? name = null;

        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (string.Equals(c.Id, contactId, StringComparison.Ordinal))
            {
                name = c.Name;
                next.Add(c with { Tag = newStatus });
            }
            else
            {
                next.Add(c);
            }
        }

        if (name is null) return;
        CloseRecordMenu(restoreFocus: true);
        CommitContacts(next);
        Announce("Updated " + name + " status to " + newStatus);
    }

    public void UpdateContactOwner(string contactId, string newOwner)
    {
        EnsureInitialized();
        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        string? name = null;

        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (string.Equals(c.Id, contactId, StringComparison.Ordinal))
            {
                name = c.Name;
                next.Add(c with { Owner = newOwner });
            }
            else
            {
                next.Add(c);
            }
        }

        if (name is null) return;
        CloseRecordMenu(restoreFocus: true);
        CommitContacts(next);
        Announce("Assigned " + name + " to " + newOwner);
    }

    internal void CycleOrOpenRowStatus(string contactId)
    {
        var c = FindContact(contactId);
        if (c is null) return;
        var statuses = CrmContactsSampleData.AllStatuses;
        int cur = Array.FindIndex(statuses, s => string.Equals(s, c.Tag, StringComparison.OrdinalIgnoreCase));
        string next = statuses[(cur + 1) % statuses.Length];
        UpdateContactStatus(contactId, next);
    }

    public void BulkSetStatus(string newStatus)
    {
        EnsureInitialized();
        if (_checkedIds.Count == 0) return;

        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        int updated = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (_checkedIds.Contains(c.Id))
            {
                next.Add(c with { Tag = newStatus });
                updated++;
            }
            else
            {
                next.Add(c);
            }
        }

        _openMenu = null;
        CommitContacts(next);
        ShowToast("Updated status to " + newStatus + " for " + updated.ToString(CultureInfo.InvariantCulture) + (updated == 1 ? " person" : " people"), undo: null);
    }

    public void BulkSetOwner(string newOwner)
    {
        EnsureInitialized();
        if (_checkedIds.Count == 0) return;

        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        int updated = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (_checkedIds.Contains(c.Id))
            {
                next.Add(c with { Owner = newOwner });
                updated++;
            }
            else
            {
                next.Add(c);
            }
        }

        _openMenu = null;
        CommitContacts(next);
        ShowToast("Assigned " + updated.ToString(CultureInfo.InvariantCulture) + (updated == 1 ? " person" : " people") + " to " + newOwner, undo: null);
    }

    public void CopyCheckedAsCsv()
    {
        EnsureInitialized();
        if (_checkedIds.Count == 0) return;

        var list = EffectiveContacts;
        var selected = new List<CrmContact>(_checkedIds.Count);
        for (int i = 0; i < list.Count; i++)
        {
            if (_checkedIds.Contains(list[i].Id)) selected.Add(list[i]);
        }

        _lastCopiedCsv = CrmFormatting.BuildCsv(selected);
        _openMenu = null;
        ShowToast("Copied CSV for " + selected.Count.ToString(CultureInfo.InvariantCulture) + (selected.Count == 1 ? " person" : " people"), undo: null);
    }

    public void DeleteCheckedContacts()
    {
        EnsureInitialized();
        if (_checkedIds.Count == 0) return;

        var snapshot = new List<CrmContact>(EffectiveContacts);
        var next = new List<CrmContact>(snapshot.Count);
        int removed = 0;
        for (int i = 0; i < snapshot.Count; i++)
        {
            if (_checkedIds.Contains(snapshot[i].Id)) removed++;
            else next.Add(snapshot[i]);
        }

        if (removed == 0) return;
        string? prevSelected = _selectedId;
        _checkedIds.Clear();
        _openMenu = null;

        if (SelectedId is null && (_selectedId is null || !next.Exists(c => string.Equals(c.Id, _selectedId, StringComparison.Ordinal))))
        {
            _selectedId = next.Count > 0 ? next[0].Id : null;
            _focusedContactId = _selectedId;
            if (_selectedId is not null) OnSelectedChange?.Invoke(_selectedId);
        }

        CommitContacts(next);
        ShowToast(
            "Deleted " + removed.ToString(CultureInfo.InvariantCulture) + (removed == 1 ? " contact" : " contacts"),
            undo: () =>
            {
                if (SelectedId is null) _selectedId = prevSelected;
                CommitContacts(new List<CrmContact>(snapshot));
                Announce("Restored deleted contacts");
            });
    }

    public void CopyContactEmail(string contactId)
    {
        EnsureInitialized();
        var contact = FindContact(contactId);
        if (contact is null) return;

        _copiedEmailContactId = contact.Id;
        _lastCopiedEmail = contact.Email;
        BumpRecord();
        ShowToast("Copied " + contact.Email, undo: null);
    }

    public void LogCall(string contactId, string? summary = null)
    {
        EnsureInitialized();
        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        string? name = null;
        string actId = "act-" + (++_idSeq).ToString(CultureInfo.InvariantCulture);

        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (string.Equals(c.Id, contactId, StringComparison.Ordinal))
            {
                name = c.Name;
                var newAct = new CrmActivity(
                    Id: actId,
                    Kind: "call",
                    Title: string.IsNullOrWhiteSpace(summary) ? "Logged call with " + c.Name : summary.Trim(),
                    At: "Just now",
                    Body: "Outbound check-in logged from Vela CRM.",
                    Author: CurrentUser,
                    Date: Today,
                    Via: "Phone");

                var activities = new List<CrmActivity>(c.Activity.Count + 1) { newAct };
                activities.AddRange(c.Activity);
                next.Add(c with { Activity = activities, LastContact = "Today", LastContactAt = Today });
            }
            else
            {
                next.Add(c);
            }
        }

        if (name is null) return;
        _lastAddedActivityId = actId;
        _recordTab = "timeline";
        CommitContacts(next);
        ShowToast("Logged call with " + name, undo: null);
    }

    public void StartAddNote(string contactId)
    {
        EnsureInitialized();
        SelectContact(contactId, openSheetOnNarrow: true);
        _recordTab = "notes";
        BumpRecord();
        _noteTextareaRef.Current?.Focus();
    }

    public void SetNoteDraft(string text)
    {
        EnsureInitialized();
        _noteDraft = text ?? "";
        BumpRecord();
    }

    public void SaveNote(string contactId, string? explicitBody = null)
    {
        EnsureInitialized();
        string body = (explicitBody ?? _noteDraft).Trim();
        if (body.Length == 0) return;

        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        string? name = null;
        string actId = "act-" + (++_idSeq).ToString(CultureInfo.InvariantCulture);

        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (string.Equals(c.Id, contactId, StringComparison.Ordinal))
            {
                name = c.Name;
                var newAct = new CrmActivity(
                    Id: actId,
                    Kind: "note",
                    Title: "Note added",
                    At: "Just now",
                    Body: body,
                    Author: CurrentUser,
                    Date: Today,
                    Via: Workspace);

                var activities = new List<CrmActivity>(c.Activity.Count + 1) { newAct };
                activities.AddRange(c.Activity);
                next.Add(c with { Activity = activities, LastContact = "Today", LastContactAt = Today });
            }
            else
            {
                next.Add(c);
            }
        }

        if (name is null) return;
        _noteDraft = "";
        _lastAddedActivityId = actId;
        CommitContacts(next);
        ShowToast("Saved note for " + name, undo: null);
    }

    public void MoveDealStage(string contactId, string dealId, int newStage)
    {
        EnsureInitialized();
        int maxStage = Math.Max(0, Stages.Count - 1);
        int clamped = Math.Clamp(newStage, 0, maxStage);
        string stageName = Stages.Count > 0 ? Stages[clamped] : "Stage";

        var list = EffectiveContacts;
        var next = new List<CrmContact>(list.Count);
        string? dealName = null;
        string actId = "act-" + (++_idSeq).ToString(CultureInfo.InvariantCulture);

        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (!string.Equals(c.Id, contactId, StringComparison.Ordinal))
            {
                next.Add(c);
                continue;
            }

            var nextDeals = new List<CrmDeal>(c.Deals.Count);
            bool changed = false;
            for (int d = 0; d < c.Deals.Count; d++)
            {
                var deal = c.Deals[d];
                if (string.Equals(deal.Id, dealId, StringComparison.Ordinal))
                {
                    if (deal.Stage != clamped)
                    {
                        dealName = deal.Name;
                        changed = true;
                        nextDeals.Add(deal with { Stage = clamped });
                    }
                    else
                    {
                        nextDeals.Add(deal);
                    }
                }
                else
                {
                    nextDeals.Add(deal);
                }
            }

            if (changed && dealName is not null)
            {
                var dealAct = new CrmActivity(
                    Id: actId,
                    Kind: "deal",
                    Title: "Moved " + dealName + " to " + stageName,
                    At: "Just now",
                    Body: null,
                    Author: CurrentUser,
                    Date: Today,
                    Via: Workspace);

                var activities = new List<CrmActivity>(c.Activity.Count + 1) { dealAct };
                activities.AddRange(c.Activity);
                next.Add(c with { Deals = nextDeals, Activity = activities, LastContact = "Today", LastContactAt = Today });
            }
            else
            {
                next.Add(c);
            }
        }

        if (dealName is null) return;
        _lastAddedActivityId = actId;
        CommitContacts(next);
        ShowToast("Moved " + dealName + " to " + stageName, undo: null);
    }

    public void ToggleTaskDone(string taskId)
    {
        EnsureInitialized();
        var next = new List<CrmTask>(_tasks.Count);
        string? title = null;
        bool nowDone = false;

        for (int i = 0; i < _tasks.Count; i++)
        {
            var t = _tasks[i];
            if (string.Equals(t.Id, taskId, StringComparison.Ordinal))
            {
                nowDone = !t.Done;
                title = t.Title;
                next.Add(t with { Done = nowDone });
            }
            else
            {
                next.Add(t);
            }
        }

        if (title is null) return;
        CommitTasks(next);
        Announce(nowDone ? "Completed task " + title : "Reopened task " + title);
    }

    public void SetNewTaskTitle(string title)
    {
        EnsureInitialized();
        _newTaskTitle = title ?? "";
        BumpPages();
    }

    internal void CycleNewTaskContact()
    {
        EnsureInitialized();
        var contacts = EffectiveContacts;
        if (contacts.Count == 0) return;

        int idx = -1;
        for (int i = 0; i < contacts.Count; i++)
        {
            if (string.Equals(contacts[i].Id, _newTaskContactId, StringComparison.Ordinal))
            {
                idx = i;
                break;
            }
        }
        _newTaskContactId = contacts[(idx + 1) % contacts.Count].Id;
        BumpPages();
    }

    public void AddNewTask(string? explicitTitle = null, string? explicitContactId = null, string? explicitDue = null)
    {
        EnsureInitialized();
        string title = (explicitTitle ?? _newTaskTitle).Trim();
        if (title.Length == 0) return;

        var contacts = EffectiveContacts;
        string contactId = explicitContactId
            ?? (!string.IsNullOrEmpty(_newTaskContactId) && FindContact(_newTaskContactId) is not null
                ? _newTaskContactId
                : (EffectiveSelectedId ?? (contacts.Count > 0 ? contacts[0].Id : "")));
        string due = string.IsNullOrWhiteSpace(explicitDue) ? Today : explicitDue.Trim();

        var task = new CrmTask("t-" + (++_idSeq).ToString(CultureInfo.InvariantCulture), title, contactId, due, Done: false);
        var next = new List<CrmTask>(_tasks.Count + 1) { task };
        next.AddRange(_tasks);
        _newTaskTitle = "";
        CommitTasks(next);
        ShowToast("Added task: " + title, undo: null);
    }

    // ---- New Person Modal ----

    public void OpenNewPersonModal()
    {
        EnsureInitialized();
        _newPersonOpen = true;
        _openMenu = null;
        _openRecordMenu = null;
        _draftName = "";
        _draftRole = "";
        _draftCompany = "";
        _draftEmail = "";
        _draftPhone = "";
        _draftLocation = "";
        _draftSource = "Inbound web";
        _draftTag = "Lead";
        _draftOwner = CurrentUser;
        _draftError = null;
        BumpModal();
        BumpToolbar();
    }

    public void CloseNewPersonModal()
    {
        if (!_newPersonOpen) return;
        _newPersonOpen = false;
        _draftError = null;
        BumpModal();
    }

    internal void SetDraftField(string field, string value)
    {
        switch (field)
        {
            case "name": _draftName = value ?? ""; _draftError = null; break;
            case "role": _draftRole = value ?? ""; break;
            case "company": _draftCompany = value ?? ""; break;
            case "email": _draftEmail = value ?? ""; break;
            case "phone": _draftPhone = value ?? ""; break;
            case "location": _draftLocation = value ?? ""; break;
            case "source": _draftSource = value ?? ""; break;
            case "tag": _draftTag = value ?? "Lead"; break;
            case "owner": _draftOwner = value ?? CurrentUser; break;
        }
        BumpModal();
    }

    public void SubmitNewPerson()
    {
        EnsureInitialized();
        string name = _draftName.Trim();
        if (name.Length == 0)
        {
            _draftError = "Please enter a name.";
            BumpModal();
            return;
        }

        string id = "person-" + (++_idSeq).ToString(CultureInfo.InvariantCulture);
        string company = _draftCompany.Trim();
        string email = string.IsNullOrWhiteSpace(_draftEmail)
            ? name.ToLowerInvariant().Replace(' ', '.') + "@example.com"
            : _draftEmail.Trim();

        var newContact = new CrmContact(
            Id: id,
            Name: name,
            Role: string.IsNullOrWhiteSpace(_draftRole) ? "Contact" : _draftRole.Trim(),
            Company: company,
            Email: email,
            Phone: string.IsNullOrWhiteSpace(_draftPhone) ? "—" : _draftPhone.Trim(),
            Location: string.IsNullOrWhiteSpace(_draftLocation) ? "Remote" : _draftLocation.Trim(),
            Owner: string.IsNullOrWhiteSpace(_draftOwner) ? CurrentUser : _draftOwner.Trim(),
            Tag: string.IsNullOrWhiteSpace(_draftTag) ? "Lead" : _draftTag.Trim(),
            LastContact: "Today",
            Deals: [],
            Activity:
            [
                new("act-" + (++_idSeq).ToString(CultureInfo.InvariantCulture), "note", "Person created", "Just now",
                    Body: "Added to " + Workspace + " CRM.", Author: CurrentUser, Date: Today, Via: Workspace),
            ],
            LastContactAt: Today,
            Starred: false,
            Brand: company.Length > 0 ? company : null,
            Domain: null,
            Source: string.IsNullOrWhiteSpace(_draftSource) ? "Inbound web" : _draftSource.Trim());

        var next = new List<CrmContact>(EffectiveContacts.Count + 1) { newContact };
        next.AddRange(EffectiveContacts);

        _newPersonOpen = false;
        _draftError = null;
        if (SelectedId is null) _selectedId = newContact.Id;
        _focusedContactId = newContact.Id;

        CommitContacts(next);
        OnSelectedChange?.Invoke(newContact.Id);
        BumpModal();
        ShowToast("Added " + newContact.Name, undo: null);
    }

    // ---- Menus & Toast ----

    internal void ToggleMenu(string menuId)
    {
        _openMenu = string.Equals(_openMenu, menuId, StringComparison.Ordinal) ? null : menuId;
        BumpToolbar();
    }

    internal void ToggleRecordMenu(string menuId)
    {
        _openRecordMenu = string.Equals(_openRecordMenu, menuId, StringComparison.Ordinal) ? null : menuId;
        BumpRecord();
    }

    private void CloseToolbarMenu(bool restoreFocus)
    {
        string? prev = _openMenu;
        _openMenu = null;
        if (!restoreFocus || prev is null) return;
        Ref<Element>? trigger = prev switch
        {
            "status" => _statusFilterTriggerRef,
            "owner" => _ownerFilterTriggerRef,
            "columns" => _columnsTriggerRef,
            "bulk-status" => _bulkStatusTriggerRef,
            "bulk-owner" => _bulkOwnerTriggerRef,
            _ => null,
        };
        trigger?.Current?.Focus();
    }

    private void CloseRecordMenu(bool restoreFocus)
    {
        string? prev = _openRecordMenu;
        _openRecordMenu = null;
        if (!restoreFocus || prev is null) return;
        Ref<Element>? trigger = prev switch
        {
            "record-status" => _recordStatusTriggerRef,
            "record-owner" => _recordOwnerTriggerRef,
            _ => null,
        };
        trigger?.Current?.Focus();
    }

    internal void InvokeToastUndo()
    {
        var action = _toastUndo;
        _toastText = null;
        _toastUndo = null;
        BumpToast();
        action?.Invoke();
    }

    internal void DismissToast()
    {
        _toastText = null;
        _toastUndo = null;
        BumpToast();
    }

    private void ShowToast(string text, Action? undo)
    {
        _toastText = text;
        _toastUndo = undo;
        Announce(text);
        BumpToast();
    }

    // ---- Column & Record Resizing ----

    public int GetColumnWidth(string colId)
    {
        if (_columnWidths.TryGetValue(colId, out int w)) return w;
        for (int i = 0; i < s_columns.Length; i++)
        {
            if (string.Equals(s_columns[i].Id, colId, StringComparison.Ordinal)) return s_columns[i].DefaultWidth;
        }
        return 120;
    }

    public void AdjustColumnWidth(string colId, int delta)
    {
        EnsureInitialized();
        for (int i = 0; i < s_columns.Length; i++)
        {
            if (string.Equals(s_columns[i].Id, colId, StringComparison.Ordinal))
            {
                int next = Math.Clamp(GetColumnWidth(colId) + delta, s_columns[i].MinWidth, s_columns[i].MaxWidth);
                if (next != GetColumnWidth(colId))
                {
                    _columnWidths[colId] = next;
                    BumpTable();
                }
                return;
            }
        }
    }

    public void AdjustRecordWidth(int delta)
    {
        EnsureInitialized();
        int next = Math.Clamp(_recordWidth + delta, RecordMinWidth, RecordMaxWidth);
        if (next != _recordWidth)
        {
            _recordWidth = next;
            BumpRecord();
        }
    }

    internal void BeginColumnResize(string colId, PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        _resizingColId = colId;
        _resizeStartX = e.Position.X;
        _resizeStartWidth = GetColumnWidth(colId);
        _resizePointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
    }

    internal void MoveColumnResize(PointerEvent e)
    {
        if (_resizingColId is null || e.PointerId != _resizePointerId) return;
        int delta = (int)MathF.Round(e.Position.X - _resizeStartX);
        for (int i = 0; i < s_columns.Length; i++)
        {
            if (string.Equals(s_columns[i].Id, _resizingColId, StringComparison.Ordinal))
            {
                int next = Math.Clamp(_resizeStartWidth + delta, s_columns[i].MinWidth, s_columns[i].MaxWidth);
                if (next != GetColumnWidth(_resizingColId))
                {
                    _columnWidths[_resizingColId] = next;
                    BumpTable();
                }
                break;
            }
        }
    }

    internal void EndColumnResize(PointerEvent e)
    {
        if (_resizingColId is null || e.PointerId != _resizePointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _resizingColId = null;
        _resizePointerId = -1;
    }

    internal void BeginRecordResize(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        _resizingRecord = true;
        _resizeStartX = e.Position.X;
        _resizeStartWidth = _recordWidth;
        _resizePointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
    }

    internal void MoveRecordResize(PointerEvent e)
    {
        if (!_resizingRecord || e.PointerId != _resizePointerId) return;
        int delta = (int)MathF.Round(_resizeStartX - e.Position.X);
        int next = Math.Clamp(_resizeStartWidth + delta, RecordMinWidth, RecordMaxWidth);
        if (next != _recordWidth)
        {
            _recordWidth = next;
            BumpRecord();
        }
    }

    internal void EndRecordResize(PointerEvent e)
    {
        if (!_resizingRecord || e.PointerId != _resizePointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _resizingRecord = false;
        _resizePointerId = -1;
    }

    // ----------------------------------------------------------------- Keyboard Shortcuts

    private void HandleRootKeyDown(KeyEvent e)
    {
        bool mod = (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control)) != 0;

        if (mod && (e.Key == "k" || e.Key == "K"))
        {
            e.PreventDefault();
            e.StopPropagation();
            _searchInputRef.Current?.Focus();
            return;
        }

        if (e.Key == "Escape")
        {
            if (_newPersonOpen)
            {
                e.PreventDefault();
                CloseNewPersonModal();
                return;
            }
            if (_openMenu is not null)
            {
                e.PreventDefault();
                CloseToolbarMenu(restoreFocus: true);
                BumpToolbar();
                return;
            }
            if (_openRecordMenu is not null)
            {
                e.PreventDefault();
                CloseRecordMenu(restoreFocus: true);
                BumpRecord();
                return;
            }
            if (_searchQuery.Length > 0)
            {
                e.PreventDefault();
                SetSearchQuery("");
                return;
            }
            if (_recordSheetOpen)
            {
                e.PreventDefault();
                CloseRecordSheet();
                return;
            }
            if (_sidebarOpenNarrow)
            {
                e.PreventDefault();
                CloseNarrowSidebar();
            }
        }
    }

    internal void HandleGridKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;

        var rows = GetFilteredContacts();
        if (rows.Count == 0) return;

        string? curId = _focusedContactId ?? EffectiveSelectedId;
        int curIdx = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            if (string.Equals(rows[i].Id, curId, StringComparison.Ordinal))
            {
                curIdx = i;
                break;
            }
        }

        if (e.Key is "ArrowDown" or "j" or "J")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            int nextIdx = Math.Min(rows.Count - 1, curIdx + 1);
            SelectContact(rows[nextIdx].Id, openSheetOnNarrow: false);
            return;
        }

        if (e.Key is "ArrowUp" or "k" or "K")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            int prevIdx = Math.Max(0, curIdx - 1);
            SelectContact(rows[prevIdx].Id, openSheetOnNarrow: false);
            return;
        }

        if (e.Key == "Home")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            SelectContact(rows[0].Id, openSheetOnNarrow: false);
            return;
        }

        if (e.Key == "End")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            SelectContact(rows[^1].Id, openSheetOnNarrow: false);
            return;
        }

        if (e.Key == "Enter")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            SelectContact(rows[curIdx].Id, openSheetOnNarrow: true);
            return;
        }

        if (e.Key is " " or "x" or "X")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            ToggleRowChecked(rows[curIdx].Id);
            return;
        }

        if (e.Key is "s" or "S")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            ToggleStarred(rows[curIdx].Id);
            return;
        }

        if (e.Key == "ArrowRight" || e.Key == "ArrowLeft")
        {
            e.PreventDefault();
            BlockFocusModality.MarkKeyboard();
            int vIdx = Array.IndexOf(s_savedViewOrder, _activeView);
            if (vIdx < 0) vIdx = 0;
            int step = e.Key == "ArrowRight" ? 1 : -1;
            int nextV = (vIdx + step + s_savedViewOrder.Length) % s_savedViewOrder.Length;
            SetView(s_savedViewOrder[nextV]);
        }
    }

    // ----------------------------------------------------------------- Queries & Derivations

    internal CrmContact? FindContact(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var list = EffectiveContacts;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal)) return list[i];
        }
        return null;
    }

    internal CrmContact? GetSelectedContact() => FindContact(EffectiveSelectedId);

    internal string? ResolveOwnerAvatar(string ownerName)
    {
        var owners = EffectiveOwners;
        for (int i = 0; i < owners.Count; i++)
        {
            if (string.Equals(owners[i].Name, ownerName, StringComparison.OrdinalIgnoreCase))
            {
                return owners[i].Avatar;
            }
        }
        return null;
    }

    public IReadOnlyList<CrmContact> GetFilteredContacts()
    {
        EnsureInitialized();
        var all = EffectiveContacts;
        var result = new List<CrmContact>(all.Count);
        string q = _searchQuery.Trim();

        for (int i = 0; i < all.Count; i++)
        {
            var c = all[i];

            if (_activeView == "mine" && !string.Equals(c.Owner, CurrentUser, StringComparison.OrdinalIgnoreCase)) continue;
            if (_activeView == "starred" && !c.Starred) continue;
            if (_activeView == "cold" && !CrmFormatting.IsGoingCold(c, Today)) continue;

            if (_statusFilter != "all" && !string.Equals(c.Tag, _statusFilter, StringComparison.OrdinalIgnoreCase)) continue;
            if (_ownerFilter != "all" && !string.Equals(c.Owner, _ownerFilter, StringComparison.OrdinalIgnoreCase)) continue;

            if (q.Length > 0 && !MatchesQuery(c, q)) continue;

            result.Add(c);
        }

        string sortKey = _sortKey;
        int dir = _sortDir;
        result.Sort((a, b) => CompareContacts(a, b, sortKey) * dir);
        return result;
    }

    private static bool MatchesQuery(CrmContact c, string q)
        => c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
           || c.Company.Contains(q, StringComparison.OrdinalIgnoreCase)
           || c.Role.Contains(q, StringComparison.OrdinalIgnoreCase)
           || c.Email.Contains(q, StringComparison.OrdinalIgnoreCase)
           || c.Owner.Contains(q, StringComparison.OrdinalIgnoreCase)
           || c.Tag.Contains(q, StringComparison.OrdinalIgnoreCase)
           || (c.Location?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);

    private static int CompareContacts(CrmContact a, CrmContact b, string key)
    {
        int cmp = key switch
        {
            "company" => StringComparer.OrdinalIgnoreCase.Compare(CrmFormatting.DisplayCompany(a.Company), CrmFormatting.DisplayCompany(b.Company)),
            "status" => StringComparer.OrdinalIgnoreCase.Compare(a.Tag, b.Tag),
            "owner" => StringComparer.OrdinalIgnoreCase.Compare(a.Owner, b.Owner),
            "pipeline" => CrmFormatting.ContactPipelineTotal(a).CompareTo(CrmFormatting.ContactPipelineTotal(b)),
            "lastContact" => CompareIsoDate(a.LastContactAt, b.LastContactAt),
            "source" => StringComparer.OrdinalIgnoreCase.Compare(a.Source ?? "", b.Source ?? ""),
            _ => StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name),
        };
        return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
    }

    private static int CompareIsoDate(string? a, string? b)
    {
        bool ha = CrmFormatting.TryParseIsoDay(a, out var da);
        bool hb = CrmFormatting.TryParseIsoDay(b, out var db);
        if (ha && hb) return da.DayNumber.CompareTo(db.DayNumber);
        if (ha) return 1;
        if (hb) return -1;
        return 0;
    }

    internal List<CrmCompanySummary> BuildCompanySummaries()
    {
        var all = EffectiveContacts;
        var map = new Dictionary<string, List<CrmContact>>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        string q = _searchQuery.Trim();

        for (int i = 0; i < all.Count; i++)
        {
            var c = all[i];
            string compName = CrmFormatting.DisplayCompany(c.Company);
            if (q.Length > 0 && !compName.Contains(q, StringComparison.OrdinalIgnoreCase) && !MatchesQuery(c, q))
            {
                continue;
            }
            if (!map.TryGetValue(compName, out var list))
            {
                list = new List<CrmContact>();
                map[compName] = list;
                order.Add(compName);
            }
            list.Add(c);
        }

        int wonIdx = Math.Max(0, Stages.Count - 1);
        var summaries = new List<CrmCompanySummary>(order.Count);
        for (int i = 0; i < order.Count; i++)
        {
            string name = order[i];
            var members = map[name];
            decimal pipeline = 0m;
            decimal won = 0m;
            int deals = 0;
            string? brand = null;
            string? domain = null;
            var owners = new List<string>();

            for (int m = 0; m < members.Count; m++)
            {
                var p = members[m];
                brand ??= p.Brand;
                domain ??= p.Domain;
                pipeline += CrmFormatting.ContactPipelineTotal(p);
                won += CrmFormatting.ContactWonTotal(p, wonIdx);
                deals += p.Deals.Count;
                if (!owners.Contains(p.Owner)) owners.Add(p.Owner);
            }

            summaries.Add(new CrmCompanySummary(name, brand, domain, members, pipeline, won, deals, owners));
        }

        summaries.Sort(static (a, b) =>
        {
            int cmp = b.PipelineTotal.CompareTo(a.PipelineTotal);
            return cmp != 0 ? cmp : StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
        });
        return summaries;
    }

    internal List<CrmDealRow> GetAllDealRows()
    {
        var all = EffectiveContacts;
        var rows = new List<CrmDealRow>();
        string q = _searchQuery.Trim();
        for (int i = 0; i < all.Count; i++)
        {
            var c = all[i];
            for (int d = 0; d < c.Deals.Count; d++)
            {
                var deal = c.Deals[d];
                if (q.Length > 0 && !deal.Name.Contains(q, StringComparison.OrdinalIgnoreCase) && !MatchesQuery(c, q))
                {
                    continue;
                }
                rows.Add(new CrmDealRow(c, deal, d));
            }
        }
        return rows;
    }

    internal int CountAllDeals()
    {
        int total = 0;
        var all = EffectiveContacts;
        for (int i = 0; i < all.Count; i++) total += all[i].Deals.Count;
        return total;
    }

    internal int CountOpenTasks()
    {
        int total = 0;
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (!_tasks[i].Done) total++;
        }
        return total;
    }

    internal List<CrmTask> GetUpcomingOpenTasks(int maxCount)
    {
        var open = new List<CrmTask>();
        for (int i = 0; i < _tasks.Count; i++)
        {
            if (!_tasks[i].Done) open.Add(_tasks[i]);
        }

        open.Sort((a, b) => CompareIsoDate(a.Due, b.Due));
        if (open.Count > maxCount)
        {
            open.RemoveRange(maxCount, open.Count - maxCount);
        }
        return open;
    }

    // ----------------------------------------------------------------- State Commit & Leaf Bumps

    private void CommitContacts(List<CrmContact> next)
    {
        if (Contacts is null)
        {
            _contacts = next;
        }
        OnContactsChange?.Invoke(next);
        BumpAllMainViews();
        BumpRecord();
    }

    private void CommitTasks(List<CrmTask> next)
    {
        _tasks = next;
        OnTasksChange?.Invoke(next);
        BumpSidebar();
        BumpHeader();
        BumpPages();
    }

    private void Announce(string text) => _announcement.Value = text;

    private void BumpAllMainViews()
    {
        BumpSidebar();
        BumpHeader();
        BumpToolbar();
        BumpTable();
        BumpPages();
    }

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpHeader() => _headerVersion.Value = _headerVersion.Peek() + 1;
    private void BumpToolbar() => _toolbarVersion.Value = _toolbarVersion.Peek() + 1;
    private void BumpTable() => _tableVersion.Value = _tableVersion.Peek() + 1;
    private void BumpPages() => _pagesVersion.Value = _pagesVersion.Peek() + 1;
    private void BumpRecord() => _recordVersion.Value = _recordVersion.Peek() + 1;
    private void BumpModal() => _modalVersion.Value = _modalVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;
}
