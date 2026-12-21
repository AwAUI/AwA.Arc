using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcCheckbox = AwA.Arc.Checkbox;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Blocks;

/// <summary>Client record selectable in <see cref="InvoiceStudio"/>.</summary>
public sealed record InvoiceStudioClient(
    string Id,
    string Name,
    string Email,
    string Address,
    string Contact = "",
    string Tone = "sky",
    string Mark = "lens",
    string? AddressLine2 = null);

/// <summary>Editable line item inside <see cref="InvoiceStudio"/>.</summary>
public sealed record InvoiceStudioLine(
    string Id,
    string Description,
    int Quantity,
    double UnitPrice,
    double TaxRatePercent = 0);

/// <summary>Persisted lifecycle status of an invoice.</summary>
public enum InvoiceStatus
{
    Draft,
    Sent,
    Paid,
}

/// <summary>Computed display state of an invoice relative to today's date.</summary>
public enum InvoiceDisplayState
{
    Draft,
    Open,
    Overdue,
    Paid,
}

/// <summary>Accepted online and offline payment methods configured on an invoice.</summary>
public sealed record InvoicePaymentMethods(bool Card, bool ApplePay, bool GooglePay, bool Bank);

/// <summary>Timeline activity event recorded on an invoice.</summary>
public sealed record InvoiceActivityEvent(
    string Id,
    string Text,
    string When,
    string? AvatarInitials = null,
    string? AvatarTone = null);

/// <summary>Full invoice record managed by <see cref="InvoiceStudio"/>.</summary>
public sealed record InvoiceRecord(
    string Id,
    string Number,
    string ClientId,
    InvoiceStatus Status,
    DateOnly Issued,
    int TermsDays,
    double TaxRatePercent,
    IReadOnlyList<InvoiceStudioLine> Items,
    string Notes,
    InvoicePaymentMethods Methods,
    bool Reminders,
    IReadOnlyList<InvoiceActivityEvent> Activity,
    DateOnly? PaidOn = null,
    string? PaidWith = null,
    double DiscountPercent = 0);

/// <summary>
/// Full-page Invoice Studio screen (1:1 port of official <c>uiarc.dev/components/screens/invoice-studio</c>):
/// <para>
/// Features a multi-invoice billing workspace for Northstar Studio with sidebar navigation (All invoices,
/// Drafts, Open, Overdue, Paid), Receivables client ledger, Collected in November summary, a single retained
/// 60fps <see cref="DrawingSurface"/> Receivables &amp; Cashflow breakdown bar with spring-animated status segments
/// and 3-month collection trend sparkline, grouped searchable invoice list, inline-editable invoice paper
/// (add/edit/reorder/remove lines, notes, edit/preview mode toggle, live totals with tax &amp; discount),
/// docked right invoice details panel (client, payment terms, sales tax, discount, Stripe/Apple Pay/Google Pay/ACH
/// payment method toggles, automatic reminders, activity timeline), validated Send Invoice modal,
/// Record Payment / Send Reminder / Duplicate / Delete / CSV Export actions, and floating Undo toast with
/// zero root <see cref="Component.Build"/> rebuilds across all interactions.
/// </para>
/// </summary>
public sealed partial class InvoiceStudio : Component
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_sparkStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringStroke = new(1.5f);
    private static readonly Stroke s_thinBorderStroke = new(1f);

    private const string DefaultNotesText = "Thank you for working with us. Payment is due by the date above.";
    private const string DefaultTimestamp = "Today, 2:20 PM";
    private const string AccountName = "Emma Collins";
    private const string AccountEmail = "emma@northstar.studio";
    private const string AccountInitials = "EC";
    private const float CanvasHeight = 64f;

    // Official brand & status icons parsed once and cached
    private static readonly SvgDocument s_iconFiles = ParseStrokeIcon(
        "M15 2h-4a2 2 0 0 0-2 2v11a2 2 0 0 0 2 2h8a2 2 0 0 0 2-2V8 M16.706 2.706A2.4 2.4 0 0 0 15 2v5a1 1 0 0 0 1 1h5a2.4 2.4 0 0 0-.706-1.706z M5 7a2 2 0 0 0-2 2v11a2 2 0 0 0 2 2h8a2 2 0 0 0 1.732-1");
    private static readonly SvgDocument s_iconFilePen = ParseStrokeIcon(
        "M12.659 22H18a2 2 0 0 0 2-2V8a2.4 2.4 0 0 0-.706-1.706l-3.588-3.588A2.4 2.4 0 0 0 14 2H6a2 2 0 0 0-2 2v9.34 M14 2v5a1 1 0 0 0 1 1h5 M10.378 12.622a1 1 0 0 1 3 3.003L8.36 20.637a2 2 0 0 1-.854.506l-2.867.837a.5.5 0 0 1-.62-.62l.836-2.869a2 2 0 0 1 .506-.853z");
    private static readonly SvgDocument s_iconLandmark = ParseStrokeIcon(
        "M10 18v-7 M11.119 2.205a2 2 0 0 1 1.762 0l7.84 3.846A.5.5 0 0 1 20.5 7h-17a.5.5 0 0 1-.22-.949z M14 18v-7 M18 18v-7 M3 22h18 M6 18v-7");
    private static readonly SvgDocument s_iconBanknote = ParseStrokeIcon(
        "M4 6h16a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-16a2 2 0 0 1 -2 -2v-8a2 2 0 0 1 2 -2z M10 12a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z M6 12h.01 M18 12h.01");
    private static readonly SvgDocument s_iconWallet = ParseStrokeIcon(
        "M19 7V4a1 1 0 0 0-1-1H5a2 2 0 0 0 0 4h15a1 1 0 0 1 1 1v4h-3a2 2 0 0 0 0 4h3a1 1 0 0 0 1-1v-2a1 1 0 0 0-1-1 M3 5v14a2 2 0 0 0 2 2h15a1 1 0 0 0 1-1v-4");
    private static readonly SvgDocument s_iconCopyPlus = ParseStrokeIcon(
        "M15 12v6 M12 15h6 M10 8h10a2 2 0 0 1 2 2v10a2 2 0 0 1 -2 2h-10a2 2 0 0 1 -2 -2v-10a2 2 0 0 1 2 -2z M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2");
    private static readonly SvgDocument s_iconBellRing = ParseStrokeIcon(
        "M10.268 21a2 2 0 0 0 3.464 0 M22 8c0-2.3-.8-4.3-2-6 M3.262 15.326A1 1 0 0 0 4 17h16a1 1 0 0 0 .74-1.673C19.41 13.956 18 12.499 18 8A6 6 0 0 0 6 8c0 4.499-1.411 5.956-2.738 7.326 M4 2C2.8 3.7 2 5.7 2 8");

    // Payment brand marks from official InvoiceStudio chunk
    private static readonly SvgDocument s_brandStripe = ParseFilledIcon(
        "M13.976 9.15c-2.172-.806-3.356-1.426-3.356-2.409 0-.831.683-1.305 1.901-1.305 2.227 0 4.515.858 6.09 1.631l.89-5.494C18.252.975 15.697 0 12.165 0 9.667 0 7.589.654 6.104 1.872 4.56 3.147 3.757 4.992 3.757 7.218c0 4.039 2.467 5.76 6.476 7.219 2.585.92 3.445 1.574 3.445 2.583 0 .98-.84 1.545-2.354 1.545-1.875 0-4.965-.921-6.99-2.109l-.9 5.555C5.175 22.99 8.385 24 11.714 24c2.641 0 4.843-.624 6.328-1.813 1.664-1.305 2.525-3.236 2.525-5.732 0-4.128-2.524-5.851-6.594-7.305h.003z");
    private static readonly SvgDocument s_brandApplePay = ParseFilledIcon(
        "M12.152 6.896c-.948 0-2.415-1.078-3.96-1.04-2.04.027-3.91 1.183-4.961 3.014-2.117 3.675-.546 9.103 1.519 12.09 1.013 1.454 2.208 3.09 3.792 3.039 1.52-.065 2.09-.987 3.935-.987 1.831 0 2.35.987 3.96.948 1.637-.026 2.676-1.48 3.676-2.948 1.156-1.688 1.636-3.325 1.662-3.415-.039-.013-3.182-1.221-3.22-4.857-.026-3.04 2.48-4.494 2.597-4.559-1.429-2.09-3.623-2.324-4.39-2.376-2-.156-3.675 1.09-4.61 1.09zM15.53 3.83c.843-1.012 1.4-2.427 1.245-3.83-1.207.052-2.662.805-3.532 1.818-.78.896-1.454 2.338-1.273 3.714 1.338.104 2.715-.688 3.559-1.701");
    private static readonly SvgDocument s_brandGooglePay = ParseFilledIcon(
        "M12.48 10.92v3.28h7.84c-.24 1.84-.853 3.187-1.787 4.133-1.147 1.147-2.933 2.4-6.053 2.4-4.827 0-8.6-3.893-8.6-8.72s3.773-8.72 8.6-8.72c2.6 0 4.507 1.027 5.907 2.347l2.307-2.307C18.747 1.44 16.133 0 12.48 0 5.867 0 .307 5.387.307 12s5.56 12 12.173 12c3.573 0 6.267-1.173 8.373-3.36 2.16-2.16 2.84-5.213 2.84-7.667 0-.76-.053-1.467-.173-2.053H12.48z");

    private static readonly SegmentedOption[] s_termsOptions =
    [
        new("0", "On receipt"),
        new("15", "Net 15"),
        new("30", "Net 30"),
        new("45", "Net 45"),
    ];

    private static readonly SegmentedOption[] s_taxOptions =
    [
        new("0", "None"),
        new("6", "6%"),
        new("8.875", "8.875%"),
    ];

    private static readonly SegmentedOption[] s_discountOptions =
    [
        new("0", "None"),
        new("5", "5%"),
        new("10", "10%"),
        new("15", "15%"),
    ];

    private static readonly InvoiceDisplayState[] s_groupOrder =
    [
        InvoiceDisplayState.Overdue,
        InvoiceDisplayState.Open,
        InvoiceDisplayState.Draft,
        InvoiceDisplayState.Paid,
    ];

    private static readonly string[] s_paymentMethodKeys = ["card", "applePay", "googlePay", "bank"];

    private static readonly InvoicePaymentMethods s_methodsAll = new(true, true, true, true);
    private static readonly InvoicePaymentMethods s_methodsCardBank = new(true, false, false, true);
    private static readonly InvoicePaymentMethods s_methodsBankOnly = new(false, false, false, true);

    /// <summary>Official default "today" date matching uiarc.dev (<c>2026-11-12</c>).</summary>
    public static DateOnly DefaultToday { get; } = new(2026, 11, 12);

    /// <summary>Official 7 Northstar Studio clients.</summary>
    public static IReadOnlyList<InvoiceStudioClient> DefaultClients { get; } =
    [
        new("lumen", "Lumen Optics", "olivia@lumenoptics.com", "220 Kent Avenue", "Olivia Bennett", "sky", "lens", "Brooklyn, NY 11249"),
        new("kestrel", "Kestrel Analytics", "daniel@kestrel.io", "600 Congress Avenue", "Daniel Kim", "violet", "wedge", "Austin, TX 78701"),
        new("harbor", "Harbor & Pine", "sofia@harborandpine.co", "1 Ferry Building", "Sofia Ramirez", "green", "bridge", "San Francisco, CA 94111"),
        new("parallax", "Parallax Robotics", "nathan@parallaxrobotics.ai", "75 Binney Street", "Nathan Cole", "teal", "cube", "Cambridge, MA 02142"),
        new("cinder", "Cinder Labs", "chloe@cinderlabs.dev", "1201 2nd Avenue", "Chloe Nguyen", "rose", "drop", "Seattle, WA 98101"),
        new("sable", "Sable Audio", "mateo@sableaudio.com", "2110 Main Street", "Mateo Alvarez", "amber", "split", "Santa Monica, CA 90405"),
        new("arbor", "Arbor Pediatrics", "hannah@arborpeds.com", "400 Park Avenue South", "Hannah Walsh", "orchid", "seed", "New York, NY 10016"),
    ];

    /// <summary>Official 12 Northstar Studio invoices (NS-1049 down to NS-1038).</summary>
    public static IReadOnlyList<InvoiceRecord> DefaultInvoices { get; } = CreateDefaultInvoices();

    // ---- Isolated leaf states (NONE are read inside InvoiceStudio.Build()!) ----
    private readonly State<int> _sidebarVersion = new(0);
    private readonly State<int> _listVersion = new(0);
    private readonly State<int> _docVersion = new(0);
    private readonly State<int> _detailsVersion = new(0);
    private readonly State<int> _sendDialogVersion = new(0);
    private readonly State<int> _toastVersion = new(0);
    private State<string> _headerBreadcrumb = new("Northstar Studio");
    private State<string> _headerTitle = new("All invoices");
    private State<string> _headerMeta = new("12 invoices");
    private State<bool> _headerFiltered = new(false);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _searchInputRef = new();

    // ---- Cached delegates (zero per-build allocations) ----
    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly Action<PointerEvent> _pointerMoveDelegate;
    private readonly Action<PointerEvent> _pointerLeaveDelegate;
    private readonly Action<PointerEvent> _pointerDownDelegate;
    private readonly Action<KeyEvent> _rootKeyDownDelegate;
    private readonly Action<ArcThemeState> _themeChangedDelegate;
    private readonly Action _tickDelegate;

    // ---- Mutable screen model (never triggers InvoiceStudio.Build) ----
    private readonly List<InvoiceRecord> _invoices = new(DefaultInvoices);
    private readonly List<InvoiceStudioClient> _clients = new(DefaultClients);
    private readonly Dictionary<string, InvoiceStudioClient> _clientMap = new(StringComparer.Ordinal);
    private readonly List<string> _clientOrder = new(8);

    private DateOnly _today = DefaultToday;
    private string _selectedId = "ns-1049";
    private string _activeView = "all"; // "all", "drafts", "open", "overdue", "paid", "client:<id>"
    private string _searchQuery = "";
    private bool _isPreviewMode;
    private bool _showLineErrors;
    private bool _sendDialogOpen;
    private bool _detailsOpen = true;
    private bool _narrowSidebarOpen;
    private bool _narrowListOpen;
    private bool _narrowDetailsOpen;
    private string _saveState = "saved"; // "saved", "invalid"
    private bool _linkCopied;
    private string? _remindedInvoiceId;
    private ToastData? _toast;
    private int _nextIdSeq = 100;
    private string _lastExportedCsv = "";

    // ---- Cached aggregates & select options (zero per-paint / per-build allocations) ----
    private readonly SelectOption[] _clientSelectOptions;
    private SummaryMetrics _cachedSummary;
    private bool _summaryDirty = true;

    // ---- Retained DrawingSurface hit-test & 60Hz spring state ----
    private readonly List<SegmentHit> _segmentHits = new(8);
    private string? _hoveredSegmentKey;
    private readonly double[] _animFractions = new double[4]; // 0=overdue, 1=open, 2=drafts, 3=paid
    private readonly double[] _animVelocities = new double[4];
    private readonly double[] _targetFractions = new double[4];
    private bool _fractionsInitialized;

    private IDisposable? _frameSchedule;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;

    // ---- Cached TextLayouts & Sparkline DisplayList ----
    private readonly record struct SparklineCacheKey(
        int WidthTenths,
        int HeightTenths,
        bool IsDark,
        double Sep,
        double Oct,
        double Nov);

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(128);
    private readonly DrawingContext _sparkCacheDc = new(0);
    private SparklineCacheKey _sparkCacheKey;
    private DisplayList? _cachedSparkline;

    // ---- Diagnostics (for fidelity & perf tests) ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public InvoiceStudio()
    {
        _clientSelectOptions = new SelectOption[_clients.Count];
        for (int i = 0; i < _clients.Count; i++)
        {
            _clientMap[_clients[i].Id] = _clients[i];
            _clientSelectOptions[i] = new SelectOption(_clients[i].Id, _clients[i].Name);
        }

        _paintDelegate = PaintCashflowCanvas;
        _measureDelegate = MeasureCashflowCanvas;
        _pointerMoveDelegate = HandleCanvasPointerMove;
        _pointerLeaveDelegate = HandleCanvasPointerLeave;
        _pointerDownDelegate = HandleCanvasPointerDown;
        _rootKeyDownDelegate = HandleRootKeyDown;
        _themeChangedDelegate = HandleThemeChanged;
        _tickDelegate = OnTick;
    }

    // ---- Public properties (preserving existing public surface + extensions) ----
    public string Title { get; set; } = "Invoice studio";
    public string SenderName { get; set; } = "Northstar Studio";
    public string SenderAddress { get; set; } = "44 Hudson Street, New York, NY 10013";
    public string SenderEmail { get; set; } = "billing@northstar.studio";
    public string SenderBank { get; set; } = "Chase, routing 021000021, account ending 4821";
    public DateOnly? Today { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<InvoiceStudio>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Public read-only inspection properties ----
    public DateOnly CurrentToday => _today;
    public string ActiveView => _activeView;
    public string SearchQuery => _searchQuery;
    public string SelectedInvoiceId => _selectedId;
    public InvoiceRecord SelectedInvoice => FindInvoice(_selectedId) ?? _invoices[0];
    public IReadOnlyList<InvoiceRecord> Invoices => _invoices;
    public IReadOnlyList<InvoiceStudioClient> Clients => _clients;
    public bool IsPreviewMode => _isPreviewMode;
    public bool IsSendDialogOpen => _sendDialogOpen;
    public bool IsDetailsPanelOpen => _detailsOpen;
    public string SaveState => _saveState;
    public string? ToastMessage => _toast?.Message;
    public string? ToastTone => _toast?.Tone;
    public bool HasUndoToast => _toast?.UndoAction is not null;
    public string LastExportedCsv => _lastExportedCsv;
    public bool IsPaymentLinkCopied => _linkCopied;
    public bool IsReminderSentForSelected => string.Equals(_remindedInvoiceId, _selectedId, StringComparison.Ordinal);

    public double OpenTotal => ComputeSummary().Open;
    public double OverdueTotal => ComputeSummary().Overdue;
    public double DraftsTotal => ComputeSummary().Drafts;
    public double CollectedNovemberTotal => ComputeSummary().CollectedNov;
    public int CollectedNovemberCount => ComputeSummary().CollectedNovCount;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ----------------------------------------------------------------- Public Static Calculation & Formatting Helpers

    /// <summary>Computes the due date of an invoice from its issue date and net terms.</summary>
    public static DateOnly ComputeDueDate(InvoiceRecord invoice)
        => invoice.Issued.AddDays(Math.Max(0, invoice.TermsDays));

    /// <summary>Computes the display state (<c>Draft</c>, <c>Open</c>, <c>Overdue</c>, <c>Paid</c>) relative to <paramref name="today"/>.</summary>
    public static InvoiceDisplayState ComputeState(InvoiceRecord invoice, DateOnly today)
    {
        if (invoice.Status == InvoiceStatus.Draft) return InvoiceDisplayState.Draft;
        if (invoice.Status == InvoiceStatus.Paid) return InvoiceDisplayState.Paid;
        return ComputeDueDate(invoice) < today ? InvoiceDisplayState.Overdue : InvoiceDisplayState.Open;
    }

    /// <summary>Computes subtotal, discount, sales tax, and grand total for an invoice.</summary>
    public static (double Subtotal, double Discount, double Tax, double Total) ComputeTotals(InvoiceRecord invoice)
    {
        double subtotal = 0;
        for (int i = 0; i < invoice.Items.Count; i++)
        {
            var item = invoice.Items[i];
            subtotal += Math.Max(0, item.Quantity) * Math.Max(0, item.UnitPrice);
        }
        double discountRate = Math.Clamp(invoice.DiscountPercent, 0, 100);
        double discount = Math.Round(subtotal * discountRate, MidpointRounding.AwayFromZero) / 100.0;
        double taxable = Math.Max(0, subtotal - discount);
        double tax = Math.Round(taxable * Math.Max(0, invoice.TaxRatePercent), MidpointRounding.AwayFromZero) / 100.0;
        double total = Math.Round((taxable + tax) * 100.0, MidpointRounding.AwayFromZero) / 100.0;
        return (subtotal, discount, tax, total);
    }

    /// <summary>Formats USD currency with 2 decimal places using InvariantCulture (e.g. <c>$15,002.98</c>).</summary>
    public static string FormatCurrency(double amount)
    {
        string sign = amount < 0 ? "-" : "";
        return sign + "$" + Math.Abs(amount).ToString("N2", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats compact USD currency matching official <c>G()</c> (e.g. <c>$18.6k</c>, <c>$450</c>).</summary>
    public static string FormatCompactCurrency(double amount)
    {
        double abs = Math.Abs(amount);
        string sign = amount < 0 ? "-" : "";
        if (abs >= 1000.0)
        {
            string k = (abs / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);
            if (k.EndsWith(".0", StringComparison.Ordinal)) k = k[..^2];
            return sign + "$" + k + "k";
        }
        return sign + "$" + Math.Round(abs, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats payment terms matching official <c>Q()</c> (<c>Due on receipt</c> or <c>Net 30</c>).</summary>
    public static string FormatTerms(int termsDays)
        => termsDays == 0 ? "Due on receipt" : "Net " + termsDays.ToString(CultureInfo.InvariantCulture);

    /// <summary>Formats full date matching official <c>J()</c> (e.g. <c>Nov 12, 2026</c>).</summary>
    public static string FormatDate(DateOnly date)
        => date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

    /// <summary>Formats short date matching official <c>U()</c> (e.g. <c>Nov 10</c>).</summary>
    public static string FormatShortDate(DateOnly date)
        => date.ToString("MMM d", CultureInfo.InvariantCulture);

    /// <summary>Formats the row due/status string matching official InvoiceStudio.</summary>
    public static string FormatDueStatus(InvoiceRecord invoice, DateOnly today)
    {
        var state = ComputeState(invoice, today);
        if (state == InvoiceDisplayState.Paid)
        {
            return "Paid " + FormatShortDate(invoice.PaidOn ?? today);
        }
        int deltaDays = ComputeDueDate(invoice).DayNumber - today.DayNumber;
        if (state == InvoiceDisplayState.Overdue)
        {
            int late = -deltaDays;
            return late.ToString(CultureInfo.InvariantCulture) + (late == 1 ? " day overdue" : " days overdue");
        }
        if (state == InvoiceDisplayState.Draft)
        {
            return "Draft, " + FormatTerms(invoice.TermsDays).ToLowerInvariant();
        }
        return deltaDays switch
        {
            0 => "Due today",
            1 => "Due tomorrow",
            _ => "Due in " + deltaDays.ToString(CultureInfo.InvariantCulture) + " days",
        };
    }

    // ----------------------------------------------------------------- Public Interactive Actions (0 Root Rebuilds!)

    /// <summary>Switches active navigation or client filter (<c>all</c>, <c>drafts</c>, <c>open</c>, <c>overdue</c>, <c>paid</c>, or <c>client:&lt;id&gt;</c>).</summary>
    public void SetView(string view)
    {
        if (string.IsNullOrEmpty(view)) view = "all";
        if (string.Equals(_activeView, view, StringComparison.Ordinal)) return;

        _activeView = view;
        _narrowSidebarOpen = false;
        _narrowListOpen = false;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpList();
        InvalidateSurfacePaint();
        _announcement.Value = "Showing " + GetViewTitle(view);
    }

    /// <summary>Updates live search query across invoice number, client name, contact, amount, and line descriptions.</summary>
    public void SetSearchQuery(string query)
    {
        query ??= "";
        if (string.Equals(_searchQuery, query, StringComparison.Ordinal)) return;
        _searchQuery = query;
        UpdateHeaderBindings();
        BumpList();
    }

    /// <summary>Selects an invoice in the document workspace and right details panel.</summary>
    public void SelectInvoice(string invoiceId, bool closeNarrowList = true)
    {
        var inv = FindInvoice(invoiceId);
        if (inv is null) return;

        _selectedId = inv.Id;
        _showLineErrors = false;
        _linkCopied = false;
        _saveState = inv.Items.Any(i => string.IsNullOrWhiteSpace(i.Description)) ? "invalid" : "saved";
        if (closeNarrowList) _narrowListOpen = false;

        BumpList();
        BumpDoc();
        BumpDetails();
        _announcement.Value = "Opened invoice " + inv.Number;
    }

    /// <summary>Toggles between live inline editing and clean printed preview mode for draft invoices.</summary>
    public void SetPreviewMode(bool preview)
    {
        if (_isPreviewMode == preview) return;
        _isPreviewMode = preview;
        BumpDoc();
        _announcement.Value = preview ? "Switched to printed preview" : "Switched to live editor";
    }

    /// <summary>Toggles the docked right details panel on desktop.</summary>
    public void SetDetailsPanelOpen(bool open)
    {
        if (_detailsOpen == open) return;
        _detailsOpen = open;
        BumpDoc();
        BumpDetails();
    }

    /// <summary>Toggles the right overlay details drawer on narrow viewports.</summary>
    public void SetNarrowDetailsOpen(bool open)
    {
        if (_narrowDetailsOpen == open) return;
        _narrowDetailsOpen = open;
        BumpDoc();
        BumpDetails();
    }

    /// <summary>Toggles the narrow-viewport invoice list drawer.</summary>
    public void SetNarrowListOpen(bool open)
    {
        if (_narrowListOpen == open) return;
        _narrowListOpen = open;
        BumpList();
    }

    /// <summary>Toggles the narrow-viewport navigation sidebar drawer.</summary>
    public void SetNarrowSidebarOpen(bool open)
    {
        if (_narrowSidebarOpen == open) return;
        _narrowSidebarOpen = open;
        BumpSidebar();
    }

    /// <summary>Creates a new blank draft invoice, or duplicates <paramref name="template"/> if provided.</summary>
    public InvoiceRecord CreateNewInvoice(InvoiceRecord? template = null)
    {
        int nextNum = 1000;
        for (int i = 0; i < _invoices.Count; i++)
        {
            int n = ExtractInvoiceNumber(_invoices[i].Number);
            if (n > nextNum) nextNum = n;
        }
        nextNum++;

        string clientId = template?.ClientId
            ?? (_activeView.StartsWith("client:", StringComparison.Ordinal) ? _activeView[7..] : _clients[0].Id);

        List<InvoiceStudioLine> items;
        if (template is not null)
        {
            items = new List<InvoiceStudioLine>(template.Items.Count);
            for (int i = 0; i < template.Items.Count; i++)
            {
                var src = template.Items[i];
                items.Add(src with { Id = NextLocalId("n") });
            }
        }
        else
        {
            items = [new InvoiceStudioLine(NextLocalId("n"), "", 1, 0)];
        }

        string num = "NS-" + nextNum.ToString(CultureInfo.InvariantCulture);
        var created = new InvoiceRecord(
            Id: "ns-" + nextNum.ToString(CultureInfo.InvariantCulture),
            Number: num,
            ClientId: clientId,
            Status: InvoiceStatus.Draft,
            Issued: _today,
            TermsDays: template?.TermsDays ?? 30,
            TaxRatePercent: template?.TaxRatePercent ?? 0,
            Items: items,
            Notes: template?.Notes ?? DefaultNotesText,
            Methods: template?.Methods ?? s_methodsAll,
            Reminders: true,
            Activity:
            [
                new InvoiceActivityEvent(
                    NextLocalId("e"),
                    template is not null ? AccountName + " duplicated " + template.Number : AccountName + " created this draft",
                    DefaultTimestamp,
                    AccountInitials,
                    "violet"),
            ],
            DiscountPercent: template?.DiscountPercent ?? 0);

        _invoices.Insert(0, created);
        if (_activeView != "all" && _activeView != "drafts" && _activeView != "client:" + clientId)
        {
            _activeView = "drafts";
        }
        _searchQuery = "";
        _selectedId = created.Id;
        _isPreviewMode = false;
        _showLineErrors = false;
        _narrowListOpen = false;
        _saveState = template is not null ? "saved" : "saved";

        RefreshAfterInvoiceMutation(animateCanvas: true);
        ShowToast(new ToastData(template is not null ? num + " created from " + template.Number : num + " created"));
        return created;
    }

    /// <summary>Appends or inserts a new editable line item on the selected draft invoice.</summary>
    public InvoiceStudioLine? AddLineItem(string? afterLineId = null)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return null;

        var items = new List<InvoiceStudioLine>(inv.Items);
        var added = new InvoiceStudioLine(NextLocalId("n"), "", 1, 0);
        int insertAt = items.Count;
        if (!string.IsNullOrEmpty(afterLineId))
        {
            int idx = items.FindIndex(x => string.Equals(x.Id, afterLineId, StringComparison.Ordinal));
            if (idx >= 0) insertAt = idx + 1;
        }
        items.Insert(insertAt, added);
        ReplaceSelectedInvoice(inv with { Items = items }, animateCanvas: true);
        _announcement.Value = "Line item added";
        return added;
    }

    /// <summary>Removes a line item from the selected draft invoice (always keeps at least 1 line).</summary>
    public bool RemoveLineItem(string lineId)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft || inv.Items.Count <= 1) return false;

        var items = inv.Items.Where(x => !string.Equals(x.Id, lineId, StringComparison.Ordinal)).ToList();
        if (items.Count == inv.Items.Count) return false;
        ReplaceSelectedInvoice(inv with { Items = items }, animateCanvas: true);
        _announcement.Value = "Line removed";
        return true;
    }

    /// <summary>Updates description, quantity, and/or unit rate on a line item of the selected draft invoice.</summary>
    public void UpdateLineItem(string lineId, string? description = null, int? quantity = null, double? rate = null)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return;

        bool changed = false;
        var next = new List<InvoiceStudioLine>(inv.Items.Count);
        for (int i = 0; i < inv.Items.Count; i++)
        {
            var line = inv.Items[i];
            if (string.Equals(line.Id, lineId, StringComparison.Ordinal))
            {
                var updated = line with
                {
                    Description = description ?? line.Description,
                    Quantity = quantity.HasValue ? Math.Clamp(quantity.Value, 0, 999) : line.Quantity,
                    UnitPrice = rate.HasValue ? Math.Clamp(Math.Round(rate.Value * 100.0) / 100.0, 0, 1_000_000) : line.UnitPrice,
                };
                if (!updated.Equals(line)) changed = true;
                next.Add(updated);
            }
            else
            {
                next.Add(line);
            }
        }
        if (!changed) return;

        _saveState = next.Any(x => string.IsNullOrWhiteSpace(x.Description)) ? "invalid" : "saved";
        ReplaceSelectedInvoice(inv with { Items = next }, animateCanvas: true);
    }

    /// <summary>Moves a line item up (-1) or down (+1) on the selected draft invoice.</summary>
    public bool MoveLineItem(string lineId, int delta)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return false;

        var items = new List<InvoiceStudioLine>(inv.Items);
        int idx = items.FindIndex(x => string.Equals(x.Id, lineId, StringComparison.Ordinal));
        int target = idx + delta;
        if (idx < 0 || target < 0 || target >= items.Count) return false;

        (items[idx], items[target]) = (items[target], items[idx]);
        ReplaceSelectedInvoice(inv with { Items = items }, animateCanvas: false);
        _announcement.Value = "Moved to line " + (target + 1).ToString(CultureInfo.InvariantCulture) + " of " + items.Count.ToString(CultureInfo.InvariantCulture);
        return true;
    }

    /// <summary>Updates client notes on the selected draft invoice.</summary>
    public void UpdateNotes(string notes)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return;
        ReplaceSelectedInvoice(inv with { Notes = notes ?? "" }, animateCanvas: false);
    }

    /// <summary>Changes the billed client on the selected draft invoice.</summary>
    public void UpdateClient(string clientId)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft || !_clientMap.ContainsKey(clientId)) return;
        ReplaceSelectedInvoice(inv with { ClientId = clientId }, animateCanvas: false);
    }

    /// <summary>Changes payment terms (0, 15, 30, 45 days) on the selected draft invoice.</summary>
    public void UpdateTerms(int termsDays)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return;
        ReplaceSelectedInvoice(inv with { TermsDays = Math.Max(0, termsDays) }, animateCanvas: false);
    }

    /// <summary>Changes sales tax rate percentage on the selected draft invoice.</summary>
    public void UpdateTaxRate(double taxRatePercent)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return;
        ReplaceSelectedInvoice(inv with { TaxRatePercent = Math.Clamp(taxRatePercent, 0, 50) }, animateCanvas: true);
    }

    /// <summary>Changes discount percentage on the selected draft invoice.</summary>
    public void UpdateDiscountPercent(double discountPercent)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return;
        ReplaceSelectedInvoice(inv with { DiscountPercent = Math.Clamp(discountPercent, 0, 100) }, animateCanvas: true);
    }

    /// <summary>Toggles an accepted payment method on the selected draft invoice (disabling card also disables Apple/Google Pay).</summary>
    public void TogglePaymentMethod(string method, bool enabled)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return;

        var m = inv.Methods;
        InvoicePaymentMethods next = method switch
        {
            "card" => enabled
                ? m with { Card = true }
                : m with { Card = false, ApplePay = false, GooglePay = false },
            "applePay" => m.Card ? m with { ApplePay = enabled } : m,
            "googlePay" => m.Card ? m with { GooglePay = enabled } : m,
            "bank" => m with { Bank = enabled },
            _ => m,
        };
        if (next.Equals(m)) return;
        ReplaceSelectedInvoice(inv with { Methods = next }, animateCanvas: false);
    }

    /// <summary>Toggles automatic payment reminders on the selected non-paid invoice.</summary>
    public void ToggleReminders(bool enabled)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status == InvoiceStatus.Paid) return;
        ReplaceSelectedInvoice(inv with { Reminders = enabled }, animateCanvas: false);
    }

    /// <summary>Validates the selected draft and opens the Send Invoice dialog (or shows validation error toast).</summary>
    public bool OpenSendDialog()
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return false;

        if (inv.Items.Any(i => string.IsNullOrWhiteSpace(i.Description)))
        {
            _showLineErrors = true;
            _saveState = "invalid";
            BumpDoc();
            ShowToast(new ToastData("Describe every line before sending", Tone: "error"));
            return false;
        }
        if (ComputeTotals(inv).Total <= 0)
        {
            ShowToast(new ToastData("Add an amount before sending", Tone: "error"));
            return false;
        }

        _showLineErrors = false;
        _sendDialogOpen = true;
        BumpSendDialog();
        return true;
    }

    /// <summary>Closes the Send Invoice modal.</summary>
    public void CloseSendDialog()
    {
        if (!_sendDialogOpen) return;
        _sendDialogOpen = false;
        BumpSendDialog();
    }

    /// <summary>Completes sending the selected draft invoice with Undo support.</summary>
    public bool ConfirmSendInvoice(string toEmail, string message, bool attachPdf = true, bool copyMe = false)
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Draft) return false;

        string email = (toEmail ?? "").Trim();
        if (!IsValidEmail(email))
        {
            return false;
        }

        var snapshot = inv;
        var ev = new InvoiceActivityEvent(
            NextLocalId("e"),
            "Sent to " + email,
            DefaultTimestamp,
            AccountInitials,
            "violet");
        var activity = new List<InvoiceActivityEvent>(inv.Activity.Count + 1) { ev };
        activity.AddRange(inv.Activity);

        var updated = inv with
        {
            Status = InvoiceStatus.Sent,
            Issued = _today,
            Activity = activity,
        };

        ReplaceInvoiceById(inv.Id, updated);
        _sendDialogOpen = false;
        _saveState = "saved";
        BumpSendDialog();
        RefreshAfterInvoiceMutation(animateCanvas: true);

        ShowToast(new ToastData(
            inv.Number + " sent to " + email,
            UndoAction: () =>
            {
                ReplaceInvoiceById(snapshot.Id, snapshot);
                _selectedId = snapshot.Id;
                RefreshAfterInvoiceMutation(animateCanvas: true);
            }));
        return true;
    }

    /// <summary>Records a bank transfer payment on the selected open/overdue invoice with Undo support.</summary>
    public bool RecordPayment()
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Sent) return false;

        var snapshot = inv;
        var ev = new InvoiceActivityEvent(
            NextLocalId("e"),
            AccountName + " recorded a bank transfer",
            DefaultTimestamp,
            AccountInitials,
            "violet");
        var activity = new List<InvoiceActivityEvent>(inv.Activity.Count + 1) { ev };
        activity.AddRange(inv.Activity);

        var updated = inv with
        {
            Status = InvoiceStatus.Paid,
            PaidOn = _today,
            PaidWith = "bank",
            Activity = activity,
        };

        ReplaceInvoiceById(inv.Id, updated);
        RefreshAfterInvoiceMutation(animateCanvas: true);

        double total = ComputeTotals(inv).Total;
        ShowToast(new ToastData(
            FormatCurrency(total) + " recorded on " + inv.Number,
            UndoAction: () =>
            {
                ReplaceInvoiceById(snapshot.Id, snapshot);
                _selectedId = snapshot.Id;
                RefreshAfterInvoiceMutation(animateCanvas: true);
            }));
        return true;
    }

    /// <summary>Logs a simulated payment reminder on the selected open/overdue invoice.</summary>
    public bool SendReminder()
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || inv.Status != InvoiceStatus.Sent) return false;

        var client = GetClient(inv.ClientId);
        var ev = new InvoiceActivityEvent(
            NextLocalId("e"),
            "Reminder sent to " + client.Email,
            DefaultTimestamp,
            AccountInitials,
            "violet");
        var activity = new List<InvoiceActivityEvent>(inv.Activity.Count + 1) { ev };
        activity.AddRange(inv.Activity);

        ReplaceInvoiceById(inv.Id, inv with { Activity = activity });
        _remindedInvoiceId = inv.Id;
        BumpDoc();
        BumpDetails();
        ShowToast(new ToastData("Reminder sent to " + (string.IsNullOrEmpty(client.Contact) ? client.Name : client.Contact) + ". Sending is simulated."));
        return true;
    }

    /// <summary>Copies the selected invoice's online payment link and shows confirmation feedback.</summary>
    public void CopyPaymentLink()
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null) return;
        _linkCopied = true;
        BumpDoc();
        ShowToast(new ToastData("Copied pay.northstar.studio/" + inv.Number.ToLowerInvariant()));
    }

    /// <summary>Deletes the selected invoice with full Undo support.</summary>
    public bool DeleteSelectedInvoice()
    {
        var inv = FindInvoice(_selectedId);
        if (inv is null || _invoices.Count <= 1) return false;

        int rawIdx = _invoices.FindIndex(x => string.Equals(x.Id, inv.Id, StringComparison.Ordinal));
        var ordered = GetFilteredOrderedInvoices();
        int ordIdx = ordered.FindIndex(x => string.Equals(x.Id, inv.Id, StringComparison.Ordinal));
        InvoiceRecord? nextSel = ordIdx >= 0 && ordIdx + 1 < ordered.Count
            ? ordered[ordIdx + 1]
            : ordIdx > 0
                ? ordered[ordIdx - 1]
                : _invoices.FirstOrDefault(x => !string.Equals(x.Id, inv.Id, StringComparison.Ordinal));

        _invoices.RemoveAt(rawIdx);
        if (nextSel is not null) _selectedId = nextSel.Id;
        _narrowListOpen = false;
        RefreshAfterInvoiceMutation(animateCanvas: true);

        ShowToast(new ToastData(
            inv.Number + " deleted",
            UndoAction: () =>
            {
                int insertAt = Math.Clamp(rawIdx, 0, _invoices.Count);
                _invoices.Insert(insertAt, inv);
                _selectedId = inv.Id;
                RefreshAfterInvoiceMutation(animateCanvas: true);
            }));
        return true;
    }

    /// <summary>Exports the currently filtered invoice list to CSV and records it in <see cref="LastExportedCsv"/>.</summary>
    public string ExportCsv()
    {
        var ordered = GetFilteredOrderedInvoices();
        var sb = new StringBuilder();
        sb.AppendLine("\"Number\",\"Client\",\"Status\",\"Issued\",\"Due\",\"Total\"");
        for (int i = 0; i < ordered.Count; i++)
        {
            var inv = ordered[i];
            var client = GetClient(inv.ClientId);
            var state = ComputeState(inv, _today);
            var total = ComputeTotals(inv).Total;
            sb.Append('"').Append(inv.Number.Replace("\"", "\"\"")).Append("\",");
            sb.Append('"').Append(client.Name.Replace("\"", "\"\"")).Append("\",");
            sb.Append('"').Append(StateLabel(state)).Append("\",");
            sb.Append('"').Append(inv.Issued.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append("\",");
            sb.Append('"').Append(ComputeDueDate(inv).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append("\",");
            sb.Append('"').Append(total.ToString("0.00", CultureInfo.InvariantCulture)).Append('"').AppendLine();
        }
        _lastExportedCsv = sb.ToString();
        ShowToast(new ToastData("Exported " + ordered.Count.ToString(CultureInfo.InvariantCulture) + (ordered.Count == 1 ? " invoice" : " invoices") + " as CSV"));
        return _lastExportedCsv;
    }

    /// <summary>Executes the active toast's Undo callback if present and dismisses the toast.</summary>
    public void UndoLastAction()
    {
        if (_toast?.UndoAction is { } undo)
        {
            _toast = null;
            BumpToast();
            undo();
            _announcement.Value = "Undone";
        }
    }

    /// <summary>Dismisses the active floating toast.</summary>
    public void DismissToast()
    {
        if (_toast is null) return;
        _toast = null;
        BumpToast();
    }

    // ---- Internal hit-test helper for fidelity tests ----
    internal bool TryGetStatusSegmentRect(string viewKey, out Rect rect)
    {
        for (int i = 0; i < _segmentHits.Count; i++)
        {
            if (string.Equals(_segmentHits[i].ViewKey, viewKey, StringComparison.Ordinal))
            {
                rect = _segmentHits[i].Rect;
                return true;
            }
        }
        rect = default;
        return false;
    }

    // ----------------------------------------------------------------- Lifecycle & One-Time Shell Build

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

        // 1. Isolated Left Sidebar Leaf (Nav + Receivables Client Ledger + Collected in November + Account)
        var sidebarLeaf = new SidebarLeaf
        {
            Owner = this,
            Version = _sidebarVersion,
            OverlayOnly = false,
        };

        var narrowSidebarOverlayLeaf = new SidebarLeaf
        {
            Owner = this,
            Version = _sidebarVersion,
            OverlayOnly = true,
        };

        // 2. Top Header Bar with UIText.Bind live view title/meta + Export & New Invoice actions
        var topBar = BuildTopBar();

        // 3. Single Retained 60fps DrawingSurface: Receivables Breakdown Bar & 3-Month Cashflow Sparkline
        var cashflowSurface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            ClipToBounds = true,
            Class = "block w-full shrink-0 border-b border-border-subtle bg-surface select-none outline-none cursor-pointer",
            Style = "width: 100%; height: 64px;",
            Role = Role.Image,
            AriaLabel = "Receivables and collection overview",
            OnPointerMove = _pointerMoveDelegate,
            OnPointerLeave = _pointerLeaveDelegate,
            OnPointerDown = _pointerDownDelegate,
        };
        cashflowSurface.Attributes["data-slot"] = "arc-invoice-cashflow-canvas";

        // 4. Middle Split: Isolated Invoice List Leaf + Isolated Document Paper Leaf + Isolated Details Panel Leaf
        var listLeaf = new ListPaneLeaf
        {
            Owner = this,
            Version = _listVersion,
        };

        var docLeaf = new DocumentPaneLeaf
        {
            Owner = this,
            Version = _docVersion,
        };

        var detailsLeaf = new DetailsPanelLeaf
        {
            Owner = this,
            Version = _detailsVersion,
        };

        var narrowListOverlayLeaf = new ListPaneLeaf
        {
            Owner = this,
            Version = _listVersion,
            OverlayOnly = true,
        };

        var workspaceSplit = new Div
        {
            Class = "relative flex flex-1 flex-row min-w-0 min-h-0 overflow-hidden",
            Children = [listLeaf, docLeaf, detailsLeaf, narrowListOverlayLeaf],
        };

        var mainColumn = new Div
        {
            Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden bg-surface",
            Children = [topBar, cashflowSurface, workspaceSplit],
        };

        var shellRow = new Div
        {
            Class = "flex flex-row w-full flex-1 min-w-0 min-h-0 overflow-hidden",
            Children = [sidebarLeaf, mainColumn],
        };

        // 5. Floating Overlays (Send Dialog + Undo Toast + Screen-Reader Announcer)
        var sendDialogLeaf = new SendDialogLeaf
        {
            Owner = this,
            Version = _sendDialogVersion,
        };

        var toastLeaf = new ToastLeaf
        {
            Owner = this,
            Version = _toastVersion,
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
            TabIndex = 0,
            OnKeyDown = _rootKeyDownDelegate,
            Children = [shellRow, narrowSidebarOverlayLeaf, sendDialogLeaf, toastLeaf, announcer],
        };

        return BlockParts.Style(
            root,
            "arc-screen-invoice-studio",
            "@container relative flex flex-col w-full h-[760px] min-w-0 overflow-hidden rounded-[16px] border border-border bg-surface text-foreground shadow-resting outline-none",
            Class,
            Rest);
    }

    private Div BuildTopBar()
    {
        var menuBtn = new UIButton
        {
            Class = "inline-flex @[860px]:hidden! size-8 shrink-0 items-center justify-center rounded-[8px] border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            OnClick = _ => SetNarrowSidebarOpen(!_narrowSidebarOpen),
            Children = [BlockParts.Glyph(ArcIcons.Menu, "size-4")],
        };
        menuBtn.Attributes["type"] = "button";
        menuBtn.Attributes["aria-label"] = "Open navigation";
        menuBtn.Attributes["data-slot"] = "arc-invoice-menu-btn";

        var crumbBtn = new UIButton
        {
            Class = "inline-flex items-center text-[11px] font-medium text-muted hover:text-foreground cursor-pointer leading-none truncate",
            OnClick = _ => SetView("all"),
            Children = [UIText.Bind(() => _headerBreadcrumb.Value)],
        };
        crumbBtn.Attributes["type"] = "button";
        crumbBtn.Attributes["data-slot"] = "arc-invoice-breadcrumb";

        var titleRow = new Div
        {
            Class = "flex items-baseline gap-2 min-w-0",
            Children =
            [
                new Span
                {
                    Class = "text-[15px] font-semibold tracking-tight text-foreground truncate",
                    Children = [UIText.Bind(() => _headerTitle.Value)],
                },
                new Span
                {
                    Class = "hidden @[460px]:inline! text-xs text-muted tabular-nums whitespace-nowrap shrink-0",
                    Children = [UIText.Bind(() => _headerMeta.Value)],
                },
            ],
        };

        var leftGroup = new Div
        {
            Class = "flex flex-1 items-center gap-2 min-w-0",
            Children =
            [
                menuBtn,
                new Div
                {
                    Class = "flex flex-1 flex-col gap-0.5 min-w-0",
                    Children = [crumbBtn, titleRow],
                },
            ],
        };

        var exportBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] border border-transparent px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors shrink-0",
            OnClick = _ => ExportCsv(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Download, "size-3.5 shrink-0"),
                new Span { Class = "hidden @[520px]:inline! whitespace-nowrap", Children = [new UIText("Export")] },
            ],
        };
        exportBtn.Attributes["type"] = "button";
        exportBtn.Attributes["aria-label"] = "Export as CSV";
        exportBtn.Attributes["data-slot"] = "arc-invoice-export";

        var newBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1 rounded-[8px] bg-accent px-2.5 @[460px]:px-3! text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer transition-opacity whitespace-nowrap shrink-0",
            OnClick = _ => CreateNewInvoice(),
            Children =
            [
                BlockParts.Glyph(ArcIcons.Plus, "size-3.5 shrink-0"),
                new Span { Class = "whitespace-nowrap", Children = [new UIText("New")] },
                new Span { Class = "hidden @[460px]:inline! whitespace-nowrap", Children = [new UIText("invoice")] },
            ],
        };
        newBtn.Attributes["type"] = "button";
        newBtn.Attributes["data-slot"] = "arc-invoice-new";

        var rightActions = new Div
        {
            Class = "flex items-center gap-1.5 shrink-0",
            Children = [exportBtn, newBtn],
        };

        var bar = new Div
        {
            Class = "flex items-center justify-between gap-2.5 border-b border-border-subtle bg-surface px-3.5 py-2.5 shrink-0 min-w-0 overflow-hidden",
            Children = [leftGroup, rightActions],
        };
        bar.Attributes["data-slot"] = "arc-invoice-topbar";
        return bar;
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        if (Today.HasValue) _today = Today.Value;

        // Preserve initial Receivables client ordering (overdue desc, owed desc, name asc) matching official `eh`
        var balances = ComputeClientBalances();
        balances.Sort((a, b) =>
        {
            int cmp = b.Late.CompareTo(a.Late);
            if (cmp != 0) return cmp;
            cmp = b.Owed.CompareTo(a.Owed);
            if (cmp != 0) return cmp;
            return string.Compare(a.Client.Name, b.Client.Name, StringComparison.Ordinal);
        });
        _clientOrder.Clear();
        for (int i = 0; i < balances.Count; i++) _clientOrder.Add(balances[i].Client.Id);

        UpdateTargetFractions(snapImmediately: true);
        UpdateHeaderBindings(seed: true);
    }

    private void UpdateHeaderBindings(bool seed = false)
    {
        var ordered = GetFilteredOrderedInvoices();
        string breadcrumb = SenderName;
        string title = GetViewTitle(_activeView);
        string meta = ordered.Count.ToString(CultureInfo.InvariantCulture) + (ordered.Count == 1 ? " invoice" : " invoices");
        bool filtered = _activeView != "all";
        if (seed)
        {
            _headerBreadcrumb = new(breadcrumb);
            _headerTitle = new(title);
            _headerMeta = new(meta);
            _headerFiltered = new(filtered);
        }
        else
        {
            _headerBreadcrumb.Value = breadcrumb;
            _headerTitle.Value = title;
            _headerMeta.Value = meta;
            _headerFiltered.Value = filtered;
        }
    }

    // ----------------------------------------------------------------- 60Hz Animation Loop (Zero Idle Timers)

    private void UpdateTargetFractions(bool snapImmediately)
    {
        var s = ComputeSummary();
        double sum = s.Overdue + s.Open + s.Drafts + s.PaidAll;
        if (sum <= 0.01)
        {
            _targetFractions[0] = 0.25;
            _targetFractions[1] = 0.25;
            _targetFractions[2] = 0.25;
            _targetFractions[3] = 0.25;
        }
        else
        {
            _targetFractions[0] = s.Overdue / sum;
            _targetFractions[1] = s.Open / sum;
            _targetFractions[2] = s.Drafts / sum;
            _targetFractions[3] = s.PaidAll / sum;
        }

        if (!_fractionsInitialized || snapImmediately || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            _fractionsInitialized = true;
            for (int i = 0; i < 4; i++)
            {
                _animFractions[i] = _targetFractions[i];
                _animVelocities[i] = 0;
            }
            StopLoop();
            InvalidateSurfacePaint();
            return;
        }

        bool differs = false;
        for (int i = 0; i < 4; i++)
        {
            if (Math.Abs(_animFractions[i] - _targetFractions[i]) > 0.001)
            {
                differs = true;
                break;
            }
        }
        if (differs)
        {
            EnsureLoop();
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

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

        double rawDt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        double dt = rawDt <= 0.0 ? 0.016 : Math.Clamp(rawDt, 1.0 / 240.0, 0.05);

        FrameTickCount++;
        bool anyMoving = false;

        for (int i = 0; i < 4; i++)
        {
            double disp = _animFractions[i] - _targetFractions[i];
            if (Math.Abs(disp) > 0.001 || Math.Abs(_animVelocities[i]) > 0.005)
            {
                var (nextDisp, nextVel) = SpringSolver.Evaluate(ArcMotionPresets.Snappy, disp, _animVelocities[i], dt);
                if (Math.Abs(nextDisp) <= 0.001 && Math.Abs(nextVel) <= 0.005)
                {
                    _animFractions[i] = _targetFractions[i];
                    _animVelocities[i] = 0;
                }
                else
                {
                    _animFractions[i] = Math.Clamp(_targetFractions[i] + nextDisp, 0, 1);
                    _animVelocities[i] = nextVel;
                    anyMoving = true;
                }
            }
            else
            {
                _animFractions[i] = _targetFractions[i];
                _animVelocities[i] = 0;
            }
        }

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

    // ----------------------------------------------------------------- Retained DrawingSurface Rendering (Zero PushLayer)

    private static Size MeasureCashflowCanvas(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0
            ? ctx.AvailableWidth
            : 640f;
        return new Size(w, CanvasHeight);
    }

    private void PaintCashflowCanvas(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        var engine = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;

        EnsureTextEngine(engine);
        _segmentHits.Clear();

        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 4f || h <= 4f) return;

        dc.Save();
        dc.FillRect(bounds, tokens.Surface);

        var summary = ComputeSummary();
        bool showSparkline = w >= 680f;
        float padX = w < 480f ? 10f : 16f;
        float sparkWidth = showSparkline ? (w >= 820f ? 176f : 152f) : 0f;
        float leftWidth = MathF.Max(160f, w - padX * 2f - (showSparkline ? sparkWidth + 16f : 0f));

        Color cOverdue = tokens.Danger;
        Color cOpen = tokens.Accent;
        Color cDrafts = isDark ? Oklch.ToColor(0.62, 0.015, 250) : Oklch.ToColor(0.58, 0.015, 250);
        Color cPaid = tokens.Success;

        ReadOnlySpan<(string Key, string Label, double Amount, int Count, Color Col, double Frac)> segs =
        [
            ("overdue", "Overdue", summary.Overdue, summary.OverdueCount, cOverdue, _animFractions[0]),
            ("open", "Open", summary.Open, summary.OpenCount, cOpen, _animFractions[1]),
            ("drafts", "Drafts", summary.Drafts, summary.DraftCount, cDrafts, _animFractions[2]),
            ("paid", "Paid", summary.PaidAll, summary.PaidCount, cPaid, _animFractions[3]),
        ];

        var paintFg = new Paint(tokens.Foreground);
        var paintSec = new Paint(tokens.TextSecondary);
        var paintMuted = new Paint(tokens.TextMuted);

        // 1. Top row: 4 clickable metric chips (never clips "Overdue" to "Overd..." or drops amounts!)
        float chipY = bounds.Top + 8f;
        float chipH = 26f;
        float chipGap = w < 480f ? 4f : 6f;
        float chipW = MathF.Max(56f, (leftWidth - chipGap * 3f) / 4f);
        float chipFontSize = chipW < 116f ? 10.5f : 11.5f;
        float dotInset = chipW < 104f ? 6f : 9f;
        float textInset = chipW < 104f ? 12f : 17f;
        float rightInset = chipW < 104f ? 5f : 7f;

        Span<CircleInstance> chipDots = stackalloc CircleInstance[4];
        for (int i = 0; i < 4; i++)
        {
            var seg = segs[i];
            float cx = bounds.Left + padX + i * (chipW + chipGap);
            var chipRect = new Rect(cx, chipY, chipW, chipH);
            bool active = string.Equals(_activeView, seg.Key, StringComparison.Ordinal);
            bool hovered = string.Equals(_hoveredSegmentKey, seg.Key, StringComparison.Ordinal);

            if (active || hovered)
            {
                Color bg = active
                    ? ArcColor.LerpOklab(tokens.Surface, seg.Col, isDark ? 0.22 : 0.12)
                    : ArcColor.WithOpacity(tokens.Foreground, isDark ? 0.06 : 0.045);
                var rr = new RoundRect(chipRect, 7f);
                dc.FillRoundRect(rr, bg);
                if (active)
                {
                    dc.StrokeRoundRect(
                        new RoundRect(new Rect(cx + 0.5f, chipY + 0.5f, chipW - 1f, chipH - 1f), 7f),
                        ArcColor.WithOpacity(seg.Col, isDark ? 0.55 : 0.40),
                        s_thinBorderStroke);
                }
            }

            // Collect status color dot for single batched FillCircles call
            chipDots[i] = new CircleInstance(new Point(cx + dotInset, chipY + chipH * 0.5f), 2.75f, seg.Col);

            // Label + Amount: measure compact amount first so label uses exact remaining width
            string amtStr = FormatCompactCurrency(seg.Amount);
            float tx = cx + textInset;
            float avail = chipW - textInset - rightInset;
            if (avail >= 52f)
            {
                var valLayout = GetCachedText(engine, amtStr, chipFontSize, FontWeight.SemiBold, tabular: true, maxWidth: MathF.Max(28f, avail * 0.52f), ellipsis: false);
                float labelMaxW = avail - valLayout.Width - 4f;
                if (labelMaxW >= 26f)
                {
                    var lblLayout = GetCachedText(engine, seg.Label, chipFontSize, active ? FontWeight.SemiBold : FontWeight.Medium, tabular: false, maxWidth: labelMaxW, ellipsis: true);
                    lblLayout.Paint(dc, new Point(tx, chipY + (chipH - lblLayout.Height) * 0.5f), active ? paintFg : paintSec);
                    float vx = cx + chipW - rightInset - valLayout.Width;
                    valLayout.Paint(dc, new Point(vx, chipY + (chipH - valLayout.Height) * 0.5f), new Paint(active || (seg.Key == "overdue" && seg.Amount > 0) ? seg.Col : tokens.Foreground));
                }
                else
                {
                    valLayout.Paint(dc, new Point(tx, chipY + (chipH - valLayout.Height) * 0.5f), paintFg);
                }
            }
            else if (avail > 18f)
            {
                var valLayout = GetCachedText(engine, amtStr, 10.5f, FontWeight.SemiBold, tabular: true, maxWidth: avail, ellipsis: true);
                valLayout.Paint(dc, new Point(tx, chipY + (chipH - valLayout.Height) * 0.5f), paintFg);
            }

            _segmentHits.Add(new SegmentHit(seg.Key, new Rect(cx - bounds.Left, chipY - bounds.Top, chipW, chipH)));
        }
        dc.FillCircles(chipDots);

        // 2. Bottom row: Proportional spring-animated stacked receivables bar
        float barY = bounds.Top + 42f;
        float barH = 10f;
        float barX = bounds.Left + padX;
        float barGap = 3f;
        dc.FillRoundRect(new RoundRect(new Rect(barX, barY, leftWidth, barH), 5f), tokens.SurfaceMuted);

        double fracTotal = 0;
        int nonZeroCount = 0;
        for (int i = 0; i < 4; i++)
        {
            if (segs[i].Frac > 0.004)
            {
                fracTotal += segs[i].Frac;
                nonZeroCount++;
            }
        }

        if (fracTotal > 0.001)
        {
            float usableW = MathF.Max(16f, leftWidth - Math.Max(0, nonZeroCount - 1) * barGap);
            float cursorX = barX;
            for (int i = 0; i < 4; i++)
            {
                var seg = segs[i];
                if (seg.Frac <= 0.004) continue;

                float segW = MathF.Max(8f, (float)(seg.Frac / fracTotal) * usableW);
                if (cursorX + segW > barX + leftWidth) segW = MathF.Max(4f, barX + leftWidth - cursorX);

                bool active = string.Equals(_activeView, seg.Key, StringComparison.Ordinal);
                bool hovered = string.Equals(_hoveredSegmentKey, seg.Key, StringComparison.Ordinal);
                bool dimmed = _activeView != "all" && !_activeView.StartsWith("client:", StringComparison.Ordinal) && !active;

                float alpha = dimmed ? 0.28f : (active || hovered) ? 1f : 0.86f;
                var segRect = new Rect(cursorX, barY, segW, barH);
                dc.FillRoundRect(new RoundRect(segRect, 5f), ArcColor.WithOpacity(seg.Col, alpha));

                if (hovered && !active)
                {
                    dc.StrokeRoundRect(new RoundRect(new Rect(cursorX - 0.5f, barY - 0.5f, segW + 1f, barH + 1f), 5.5f), tokens.Foreground, s_thinBorderStroke);
                }

                // Also register bar segment in hit list so clicking bar filters too
                _segmentHits.Add(new SegmentHit(seg.Key, new Rect(cursorX - bounds.Left, barY - bounds.Top - 3f, segW, barH + 6f)));
                cursorX += segW + barGap;
            }
        }

        // 3. Right Side (wide): Cached 3-Month Collection Trend Sparkline DisplayList (Sep · Oct · Nov)
        if (showSparkline)
        {
            float divX = bounds.Left + padX + leftWidth + 8f;
            float sw = sparkWidth - 10f;
            var sparkKey = new SparklineCacheKey(
                (int)MathF.Round(sw * 10f),
                (int)MathF.Round(h * 10f),
                isDark,
                summary.CollectedSep,
                summary.CollectedOct,
                summary.CollectedNov);

            if (_cachedSparkline is null || _sparkCacheKey != sparkKey)
            {
                _sparkCacheDc.Reset(512);
                _sparkCacheDc.FillRect(new Rect(0f, 10f, 1f, h - 20f), tokens.BorderSubtle);

                float localSx = 10f;
                var hdr = GetCachedText(engine, "Collected (Sep-Nov)", 10.5f, FontWeight.Medium, tabular: false, maxWidth: sw, ellipsis: true);
                hdr.Paint(_sparkCacheDc, new Point(localSx, 8f), paintMuted);

                var novVal = GetCachedText(engine, FormatCompactCurrency(summary.CollectedNov), 11.5f, FontWeight.SemiBold, tabular: true, maxWidth: 64f, ellipsis: false);
                novVal.Paint(_sparkCacheDc, new Point(localSx + sw - novVal.Width, 7f), new Paint(tokens.Success));

                double sep = summary.CollectedSep;
                double oct = summary.CollectedOct;
                double nov = summary.CollectedNov;
                double maxM = Math.Max(1000.0, Math.Max(sep, Math.Max(oct, nov)));

                float plotTop = 26f;
                float plotH = 20f;
                float baseLineY = plotTop + plotH;

                ReadOnlySpan<(string Month, double Val)> months =
                [
                    ("Sep", sep),
                    ("Oct", oct),
                    ("Nov", nov),
                ];

                float stepX = (sw - 28f) / 2f;
                Span<Point> pts = stackalloc Point[3];
                Span<Rect> dimBars = stackalloc Rect[2];
                Span<CircleInstance> dots = stackalloc CircleInstance[3];
                for (int i = 0; i < 3; i++)
                {
                    float px = localSx + 14f + i * stepX;
                    float norm = (float)Math.Clamp(months[i].Val / maxM, 0.08, 1.0);
                    float py = baseLineY - norm * (plotH - 3f);
                    pts[i] = new Point(px, py);

                    float miniW = 14f;
                    float miniH = MathF.Max(3f, baseLineY - py);
                    var barRect = new Rect(px - miniW * 0.5f, py, miniW, miniH);
                    if (i < 2)
                    {
                        dimBars[i] = barRect;
                    }
                    else
                    {
                        _sparkCacheDc.FillRoundRect(new RoundRect(barRect, 3f), ArcColor.WithOpacity(tokens.Success, isDark ? 0.34 : 0.24));
                    }

                    dots[i] = new CircleInstance(pts[i], i == 2 ? 3.5f : 2.5f, tokens.Success);

                    var mLbl = GetCachedText(engine, months[i].Month, 9.5f, i == 2 ? FontWeight.SemiBold : FontWeight.Normal, tabular: false, maxWidth: 32f, ellipsis: false);
                    mLbl.Paint(_sparkCacheDc, new Point(px - mLbl.Width * 0.5f, baseLineY + 2f), i == 2 ? paintFg : paintMuted);
                }

                _sparkCacheDc.FillRoundRects(dimBars, 3f, ArcColor.WithOpacity(tokens.Success, isDark ? 0.16 : 0.12));
                _sparkCacheDc.DrawPolyline(pts, tokens.Success, s_sparkStroke);
                _sparkCacheDc.FillCircles(dots);
                _sparkCacheDc.StrokeRoundRect(new RoundRect(new Rect(pts[2].X - 5.5f, pts[2].Y - 5.5f, 11f, 11f), 5.5f), ArcColor.WithOpacity(tokens.Success, 0.35), s_ringStroke);

                _cachedSparkline = _sparkCacheDc.Finish();
                _sparkCacheKey = sparkKey;
            }

            dc.Save();
            dc.Translate(divX, bounds.Top);
            dc.DrawDisplayList(_cachedSparkline);
            dc.Restore();
        }

        dc.Restore();
    }

    // ----------------------------------------------------------------- Pointer & Keyboard Input

    private bool TryToSurfaceLocal(Point clientPos, out Point localPos)
    {
        if (_surfaceRef.Current is not { } el)
        {
            localPos = default;
            return false;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite) rect = el.GetBoundingClientRect();
        if (!rect.IsFinite)
        {
            localPos = default;
            return false;
        }
        localPos = new Point(clientPos.X - rect.X, clientPos.Y - rect.Y);
        return true;
    }

    private string? HitTestSegment(Point localPt)
    {
        for (int i = 0; i < _segmentHits.Count; i++)
        {
            if (_segmentHits[i].Rect.Contains(localPt))
            {
                return _segmentHits[i].ViewKey;
            }
        }
        return null;
    }

    private void HandleCanvasPointerMove(PointerEvent e)
    {
        if (!TryToSurfaceLocal(e.Position, out var pt)) return;
        string? hit = HitTestSegment(pt);
        if (!string.Equals(hit, _hoveredSegmentKey, StringComparison.Ordinal))
        {
            _hoveredSegmentKey = hit;
            InvalidateSurfacePaint();
        }
    }

    private void HandleCanvasPointerLeave(PointerEvent _)
    {
        if (_hoveredSegmentKey is not null)
        {
            _hoveredSegmentKey = null;
            InvalidateSurfacePaint();
        }
    }

    private void HandleCanvasPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        if (!TryToSurfaceLocal(e.Position, out var pt)) return;
        string? hit = HitTestSegment(pt);
        if (hit is not null)
        {
            SetView(string.Equals(_activeView, hit, StringComparison.Ordinal) ? "all" : hit);
        }
    }

    private void HandleRootKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            if (_sendDialogOpen)
            {
                e.PreventDefault();
                CloseSendDialog();
                return;
            }
            if (_narrowDetailsOpen)
            {
                e.PreventDefault();
                SetNarrowDetailsOpen(false);
                return;
            }
            if (_narrowListOpen)
            {
                e.PreventDefault();
                SetNarrowListOpen(false);
                return;
            }
            if (_narrowSidebarOpen)
            {
                e.PreventDefault();
                SetNarrowSidebarOpen(false);
                return;
            }
            if (_toast is not null)
            {
                e.PreventDefault();
                DismissToast();
                return;
            }
        }

        if (e.Modifiers != KeyModifiers.None || _sendDialogOpen) return;
        if (e.Target is Element el && (string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        if (e.Key == "/")
        {
            e.PreventDefault();
            _searchInputRef.Current?.Focus();
        }
        else if (e.Key is "n" or "N")
        {
            e.PreventDefault();
            CreateNewInvoice();
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        InvalidateSurfacePaint();
        BumpSidebar();
        BumpList();
        BumpDoc();
        BumpDetails();
    }

    // ----------------------------------------------------------------- Model Queries & Helpers

    private InvoiceRecord? FindInvoice(string id)
    {
        for (int i = 0; i < _invoices.Count; i++)
        {
            if (string.Equals(_invoices[i].Id, id, StringComparison.Ordinal)) return _invoices[i];
        }
        return null;
    }

    private void ReplaceInvoiceById(string id, InvoiceRecord updated)
    {
        for (int i = 0; i < _invoices.Count; i++)
        {
            if (string.Equals(_invoices[i].Id, id, StringComparison.Ordinal))
            {
                _invoices[i] = updated;
                return;
            }
        }
    }

    private void ReplaceSelectedInvoice(InvoiceRecord updated, bool animateCanvas)
    {
        ReplaceInvoiceById(updated.Id, updated);
        RefreshAfterInvoiceMutation(animateCanvas);
    }

    private void RefreshAfterInvoiceMutation(bool animateCanvas)
    {
        _summaryDirty = true;
        UpdateHeaderBindings();
        BumpSidebar();
        BumpList();
        BumpDoc();
        BumpDetails();
        UpdateTargetFractions(snapImmediately: !animateCanvas);
    }

    private InvoiceStudioClient GetClient(string clientId)
        => _clientMap.TryGetValue(clientId, out var c) ? c : _clients[0];

    private string GetViewTitle(string view)
    {
        if (view.StartsWith("client:", StringComparison.Ordinal))
        {
            return GetClient(view[7..]).Name;
        }
        return view switch
        {
            "drafts" => "Drafts",
            "open" => "Open",
            "overdue" => "Overdue",
            "paid" => "Paid",
            _ => "All invoices",
        };
    }

    private SummaryMetrics ComputeSummary()
    {
        if (!_summaryDirty) return _cachedSummary;

        double open = 0, overdue = 0, drafts = 0, paidAll = 0;
        double collectedSep = 0, collectedOct = 0, collectedNov = 0;
        int draftCount = 0, openCount = 0, overdueCount = 0, paidCount = 0, novPayments = 0;

        for (int i = 0; i < _invoices.Count; i++)
        {
            var inv = _invoices[i];
            var state = ComputeState(inv, _today);
            double total = ComputeTotals(inv).Total;
            switch (state)
            {
                case InvoiceDisplayState.Draft:
                    drafts += total;
                    draftCount++;
                    break;
                case InvoiceDisplayState.Open:
                    open += total;
                    openCount++;
                    break;
                case InvoiceDisplayState.Overdue:
                    overdue += total;
                    overdueCount++;
                    break;
                case InvoiceDisplayState.Paid:
                    paidAll += total;
                    paidCount++;
                    if (inv.PaidOn is { } paidOn)
                    {
                        if (paidOn.Year == _today.Year && paidOn.Month == _today.Month)
                        {
                            collectedNov += total;
                            novPayments++;
                        }
                        else if (paidOn.Year == _today.Year && paidOn.Month == _today.Month - 1)
                        {
                            collectedOct += total;
                        }
                        else if (paidOn.Year == _today.Year && paidOn.Month == _today.Month - 2)
                        {
                            collectedSep += total;
                        }
                    }
                    break;
            }
        }

        _cachedSummary = new SummaryMetrics(open, overdue, drafts, paidAll, collectedSep, collectedOct, collectedNov, draftCount, openCount, overdueCount, paidCount, novPayments);
        _summaryDirty = false;
        return _cachedSummary;
    }

    private List<ClientBalanceRow> ComputeClientBalances()
    {
        var result = new List<ClientBalanceRow>(_clients.Count);
        for (int i = 0; i < _clients.Count; i++)
        {
            var client = _clients[i];
            double owed = 0, late = 0;
            int drafts = 0;
            for (int j = 0; j < _invoices.Count; j++)
            {
                var inv = _invoices[j];
                if (!string.Equals(inv.ClientId, client.Id, StringComparison.Ordinal)) continue;
                var state = ComputeState(inv, _today);
                double total = ComputeTotals(inv).Total;
                if (state is InvoiceDisplayState.Open or InvoiceDisplayState.Overdue) owed += total;
                if (state == InvoiceDisplayState.Overdue) late += total;
                if (state == InvoiceDisplayState.Draft) drafts++;
            }
            result.Add(new ClientBalanceRow(client, owed, late, drafts));
        }

        if (_clientOrder.Count > 0)
        {
            result.Sort((a, b) =>
            {
                int ia = _clientOrder.IndexOf(a.Client.Id);
                int ib = _clientOrder.IndexOf(b.Client.Id);
                if (ia < 0) ia = _clientOrder.Count;
                if (ib < 0) ib = _clientOrder.Count;
                return ia.CompareTo(ib);
            });
        }
        return result;
    }

    private List<InvoiceGroup> GetFilteredGroups()
    {
        string[] tokens = string.IsNullOrWhiteSpace(_searchQuery)
            ? Array.Empty<string>()
            : _searchQuery.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var filtered = new List<InvoiceRecord>(_invoices.Count);
        for (int i = 0; i < _invoices.Count; i++)
        {
            var inv = _invoices[i];
            var state = ComputeState(inv, _today);

            if (_activeView.StartsWith("client:", StringComparison.Ordinal))
            {
                if (!string.Equals(inv.ClientId, _activeView[7..], StringComparison.Ordinal)) continue;
            }
            else if (_activeView != "all")
            {
                bool match = _activeView switch
                {
                    "drafts" => state == InvoiceDisplayState.Draft,
                    "open" => state == InvoiceDisplayState.Open,
                    "overdue" => state == InvoiceDisplayState.Overdue,
                    "paid" => state == InvoiceDisplayState.Paid,
                    _ => true,
                };
                if (!match) continue;
            }

            if (tokens.Length > 0)
            {
                var client = GetClient(inv.ClientId);
                var sb = new StringBuilder(128);
                sb.Append(inv.Number).Append(' ').Append(client.Name).Append(' ').Append(client.Contact).Append(' ').Append(FormatCurrency(ComputeTotals(inv).Total));
                for (int it = 0; it < inv.Items.Count; it++) sb.Append(' ').Append(inv.Items[it].Description);
                string hay = sb.ToString();
                bool ok = true;
                for (int t = 0; t < tokens.Length; t++)
                {
                    if (!hay.Contains(tokens[t], StringComparison.OrdinalIgnoreCase))
                    {
                        ok = false;
                        break;
                    }
                }
                if (!ok) continue;
            }

            filtered.Add(inv);
        }

        var groups = new List<InvoiceGroup>(4);
        for (int g = 0; g < s_groupOrder.Length; g++)
        {
            var st = s_groupOrder[g];
            var rows = new List<InvoiceRecord>();
            for (int f = 0; f < filtered.Count; f++)
            {
                if (ComputeState(filtered[f], _today) == st) rows.Add(filtered[f]);
            }
            if (rows.Count == 0) continue;

            rows.Sort((a, b) => st switch
            {
                InvoiceDisplayState.Paid => (b.PaidOn ?? DateOnly.MinValue).CompareTo(a.PaidOn ?? DateOnly.MinValue),
                InvoiceDisplayState.Draft => ExtractInvoiceNumber(b.Number).CompareTo(ExtractInvoiceNumber(a.Number)),
                _ => ComputeDueDate(a).CompareTo(ComputeDueDate(b)),
            });

            double sum = 0;
            for (int r = 0; r < rows.Count; r++) sum += ComputeTotals(rows[r]).Total;
            groups.Add(new InvoiceGroup(st, rows, sum));
        }

        return groups;
    }

    private List<InvoiceRecord> GetFilteredOrderedInvoices()
    {
        var groups = GetFilteredGroups();
        var list = new List<InvoiceRecord>(_invoices.Count);
        for (int i = 0; i < groups.Count; i++) list.AddRange(groups[i].Rows);
        return list;
    }

    private void ShowToast(ToastData toast)
    {
        _toast = toast;
        _announcement.Value = toast.Message;
        BumpToast();
    }

    private string NextLocalId(string prefix)
        => prefix + (++_nextIdSeq).ToString(CultureInfo.InvariantCulture);

    private void BumpSidebar() => _sidebarVersion.Value = _sidebarVersion.Peek() + 1;
    private void BumpList() => _listVersion.Value = _listVersion.Peek() + 1;
    private void BumpDoc() => _docVersion.Value = _docVersion.Peek() + 1;
    private void BumpDetails() => _detailsVersion.Value = _detailsVersion.Peek() + 1;
    private void BumpSendDialog() => _sendDialogVersion.Value = _sendDialogVersion.Peek() + 1;
    private void BumpToast() => _toastVersion.Value = _toastVersion.Peek() + 1;
    private void InvalidateSurfacePaint() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ----------------------------------------------------------------- Cached TextLayout Helpers

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetCachedText(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis)
    {
        int widthBucket = (int)MathF.Floor(maxWidth / 4f) * 4;
        var key = new TextCacheKey(text, widthBucket, (int)(fontSize * 10f), weight.GetHashCode(), tabular, ellipsis);
        if (_textCache.TryGetValue(key, out var cached)) return cached;
        if (_textCache.Count > 512) _textCache.Clear();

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
            MaxLines = 1,
            WhiteSpace = ellipsis ? WhiteSpace.NoWrap : WhiteSpace.Normal,
            Ellipsis = ellipsis ? "\u2026" : null,
        };
        var layout = engine.CreateLayout(text, para, MathF.Max(14f, maxWidth));
        _textCache[key] = layout;
        return layout;
    }

    // ----------------------------------------------------------------- Brand Marks & Visual Helpers

    private static Div BrandMarkBadge(string name, string tone, int sizePx)
    {
        bool isDark = ArcThemeManager.Appearance == ArcAppearance.Dark;
        Color fg = ResolveToneColor(tone, isDark);
        Color bg = ArcColor.LerpOklab(ArcThemeManager.PeekTokens().Surface, fg, isDark ? 0.24 : 0.14);
        string fgHex = Oklch.ToCssHex(fg);
        string bgHex = Oklch.ToCssHex(bg);
        int radius = sizePx <= 18 ? 5 : sizePx <= 24 ? 6 : 8;
        int fontSize = sizePx <= 18 ? 9 : sizePx <= 24 ? 10 : 12;

        return new Div
        {
            Class = "inline-flex shrink-0 items-center justify-center font-semibold select-none",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "width: {0}px; height: {0}px; border-radius: {1}px; background-color: {2}; color: {3}; font-size: {4}px;",
                sizePx,
                radius,
                bgHex,
                fgHex,
                fontSize),
            Children = [new UIText(BlockParts.InitialsOf(name))],
        };
    }

    private static Color ResolveToneColor(string tone, bool isDark) => tone switch
    {
        "sky" => isDark ? Oklch.ToColor(0.74, 0.14, 232) : Oklch.ToColor(0.54, 0.15, 232),
        "violet" => isDark ? Oklch.ToColor(0.73, 0.16, 290) : Oklch.ToColor(0.52, 0.17, 290),
        "green" => isDark ? Oklch.ToColor(0.73, 0.15, 152) : Oklch.ToColor(0.50, 0.15, 152),
        "teal" => isDark ? Oklch.ToColor(0.73, 0.13, 185) : Oklch.ToColor(0.50, 0.13, 185),
        "rose" => isDark ? Oklch.ToColor(0.73, 0.16, 12) : Oklch.ToColor(0.54, 0.17, 12),
        "amber" => isDark ? Oklch.ToColor(0.77, 0.15, 72) : Oklch.ToColor(0.58, 0.16, 72),
        "orchid" => isDark ? Oklch.ToColor(0.74, 0.16, 326) : Oklch.ToColor(0.54, 0.17, 326),
        _ => ArcThemeManager.PeekTokens().Accent,
    };

    private static string StateLabel(InvoiceDisplayState state) => state switch
    {
        InvoiceDisplayState.Draft => "Draft",
        InvoiceDisplayState.Open => "Open",
        InvoiceDisplayState.Overdue => "Overdue",
        InvoiceDisplayState.Paid => "Paid",
        _ => "Draft",
    };

    private static string GroupLabel(InvoiceDisplayState state) => state switch
    {
        InvoiceDisplayState.Draft => "Drafts",
        InvoiceDisplayState.Open => "Open",
        InvoiceDisplayState.Overdue => "Overdue",
        InvoiceDisplayState.Paid => "Paid",
        _ => "Drafts",
    };

    private static SvgDocument StateIcon(InvoiceDisplayState state) => state switch
    {
        InvoiceDisplayState.Draft => s_iconFilePen,
        InvoiceDisplayState.Open => ArcIcons.Clock3,
        InvoiceDisplayState.Overdue => ArcIcons.CircleAlert,
        InvoiceDisplayState.Paid => ArcIcons.CircleCheck,
        _ => s_iconFilePen,
    };

    private static BadgeVariant StateBadgeVariant(InvoiceDisplayState state) => state switch
    {
        InvoiceDisplayState.Draft => BadgeVariant.Default,
        InvoiceDisplayState.Open => BadgeVariant.Secondary,
        InvoiceDisplayState.Overdue => BadgeVariant.Danger,
        InvoiceDisplayState.Paid => BadgeVariant.Success,
        _ => BadgeVariant.Default,
    };

    private static string PaidWithLabel(string? method) => method switch
    {
        "card" => "card through Stripe",
        "check" => "check",
        _ => "bank transfer",
    };

    private static string MethodLabel(string key) => key switch
    {
        "card" => "Card through Stripe",
        "applePay" => "Apple Pay",
        "googlePay" => "Google Pay",
        "bank" => "Bank transfer",
        _ => key,
    };

    private static string MethodShortLabel(string key) => key switch
    {
        "card" => "Card",
        "applePay" => "Apple Pay",
        "googlePay" => "Google Pay",
        "bank" => "Bank transfer",
        _ => key,
    };

    private static string MethodFeeNote(string key) => key switch
    {
        "card" => "2.9% + 30\u00a2 per payment",
        "applePay" => "Through Stripe, no extra fee",
        "googlePay" => "Through Stripe, no extra fee",
        "bank" => "ACH, no fee",
        _ => "",
    };

    private static SvgDocument MethodIcon(string key) => key switch
    {
        "card" => s_brandStripe,
        "applePay" => s_brandApplePay,
        "googlePay" => s_brandGooglePay,
        _ => s_iconLandmark,
    };

    private static bool IsMethodEnabled(InvoicePaymentMethods m, string key) => key switch
    {
        "card" => m.Card,
        "applePay" => m.ApplePay,
        "googlePay" => m.GooglePay,
        "bank" => m.Bank,
        _ => false,
    };

    private static int ExtractInvoiceNumber(string number)
    {
        int val = 0;
        for (int i = 0; i < number.Length; i++)
        {
            char ch = number[i];
            if (ch >= '0' && ch <= '9') val = val * 10 + (ch - '0');
        }
        return val;
    }

    private static bool IsValidEmail(string email)
    {
        int at = email.IndexOf('@');
        if (at <= 0 || at >= email.Length - 3) return false;
        if (email.Contains(' ', StringComparison.Ordinal)) return false;
        int dot = email.IndexOf('.', at + 2);
        return dot > at + 1 && dot < email.Length - 1;
    }

    private static int ParseInt(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        var clean = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            if (char.IsDigit(raw[i])) clean.Append(raw[i]);
        }
        return int.TryParse(clean.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;
    }

    private static double ParseDouble(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        var clean = new StringBuilder(raw.Length);
        bool seenDot = false;
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (char.IsDigit(c)) clean.Append(c);
            else if (c == '.' && !seenDot) { seenDot = true; clean.Append(c); }
        }
        return double.TryParse(clean.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : 0;
    }

    private static SvgDocument ParseStrokeIcon(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");

    private static SvgDocument ParseFilledIcon(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"currentColor\"><path d=\"" + pathData + "\"/></svg>");

    private static List<InvoiceRecord> CreateDefaultInvoices() =>
    [
        new(
            "ns-1049", "NS-1049", "lumen", InvoiceStatus.Draft, new DateOnly(2026, 11, 12), 30, 8.875,
            [
                new("l1", "Brand strategy workshop", 1, 3200),
                new("l2", "Identity system", 1, 6800),
                new("l3", "Packaging templates", 4, 450),
                new("l4", "Production support, hours", 12, 165),
            ],
            "Covers the identity phase agreed in the October statement of work. " + DefaultNotesText,
            s_methodsCardBank,
            true,
            [new("a1", "Emma Collins created this draft", "Today, 9:40 AM", "EC", "violet")]),
        new(
            "ns-1048", "NS-1048", "cinder", InvoiceStatus.Draft, new DateOnly(2026, 11, 11), 15, 0,
            [
                new("l1", "Onboarding flow redesign", 1, 5400),
                new("l2", "Usability sessions", 6, 280),
            ],
            DefaultNotesText,
            s_methodsAll,
            true,
            [new("a1", "Emma Collins created this draft", "Yesterday, 4:12 PM", "EC", "violet")]),
        new(
            "ns-1047", "NS-1047", "kestrel", InvoiceStatus.Sent, new DateOnly(2026, 11, 6), 30, 0,
            [
                new("l1", "Dashboard design system", 1, 9600),
                new("l2", "Chart component library", 1, 4200),
            ],
            DefaultNotesText,
            s_methodsAll,
            true,
            [
                new("a3", "Daniel Kim viewed the invoice", "Nov 7, 10:05 AM", "DK", "violet"),
                new("a2", "Sent to daniel@kestrel.io", "Nov 6, 3:30 PM", "EC", "violet"),
                new("a1", "Emma Collins created this draft", "Nov 5, 11:18 AM", "EC", "violet"),
            ]),
        new(
            "ns-1046", "NS-1046", "harbor", InvoiceStatus.Sent, new DateOnly(2026, 11, 2), 15, 0,
            [
                new("l1", "Spring campaign art direction", 1, 4500),
                new("l2", "Photo retouching, images", 18, 85),
            ],
            DefaultNotesText,
            s_methodsCardBank,
            true,
            [
                new("a2", "Sent to sofia@harborandpine.co", "Nov 2, 9:12 AM", "EC", "violet"),
                new("a1", "Emma Collins created this draft", "Oct 30, 5:40 PM", "EC", "violet"),
            ]),
        new(
            "ns-1045", "NS-1045", "sable", InvoiceStatus.Sent, new DateOnly(2026, 10, 9), 30, 0,
            [
                new("l1", "App Store screenshots", 1, 2400),
                new("l2", "Launch film storyboard", 1, 3600),
            ],
            DefaultNotesText,
            s_methodsCardBank,
            true,
            [
                new("a4", "Automatic reminder sent", "Nov 9, 9:00 AM"),
                new("a3", "Mateo Alvarez viewed the invoice", "Oct 10, 8:47 AM", "MA", "amber"),
                new("a2", "Sent to mateo@sableaudio.com", "Oct 9, 2:02 PM", "EC", "violet"),
            ]),
        new(
            "ns-1044", "NS-1044", "parallax", InvoiceStatus.Sent, new DateOnly(2026, 10, 1), 30, 0,
            [
                new("l1", "Series B investor deck", 1, 5200),
                new("l2", "Pitch site design and build", 1, 7400),
            ],
            DefaultNotesText,
            s_methodsBankOnly,
            false,
            [
                new("a3", "Nathan Cole viewed the invoice", "Oct 3, 6:31 PM", "NC", "teal"),
                new("a2", "Sent to nathan@parallaxrobotics.ai", "Oct 1, 10:20 AM", "EC", "violet"),
            ]),
        new(
            "ns-1043", "NS-1043", "arbor", InvoiceStatus.Paid, new DateOnly(2026, 10, 20), 15, 8.875,
            [
                new("l1", "Patient portal wireframes", 1, 4800),
                new("l2", "Accessibility audit", 1, 2200),
            ],
            DefaultNotesText,
            s_methodsAll,
            true,
            [
                new("a3", "Paid by card through Stripe", "Nov 3, 1:14 PM", "HW", "orchid"),
                new("a2", "Sent to hannah@arborpeds.com", "Oct 20, 9:30 AM", "EC", "violet"),
            ],
            PaidOn: new DateOnly(2026, 11, 3),
            PaidWith: "card"),
        new(
            "ns-1042", "NS-1042", "lumen", InvoiceStatus.Paid, new DateOnly(2026, 10, 15), 30, 8.875,
            [
                new("l1", "Brand audit and positioning", 1, 3800),
            ],
            DefaultNotesText,
            s_methodsCardBank,
            true,
            [
                new("a3", "Bank transfer received", "Nov 10, 11:02 AM"),
                new("a2", "Sent to olivia@lumenoptics.com", "Oct 15, 4:45 PM", "EC", "violet"),
            ],
            PaidOn: new DateOnly(2026, 11, 10),
            PaidWith: "bank"),
        new(
            "ns-1041", "NS-1041", "kestrel", InvoiceStatus.Paid, new DateOnly(2026, 10, 2), 30, 0,
            [
                new("l1", "Discovery sprint", 1, 8400),
            ],
            DefaultNotesText,
            s_methodsAll,
            true,
            [
                new("a2", "Paid by card through Stripe", "Oct 28, 3:16 PM", "DK", "violet"),
                new("a1", "Sent to daniel@kestrel.io", "Oct 2, 10:00 AM", "EC", "violet"),
            ],
            PaidOn: new DateOnly(2026, 10, 28),
            PaidWith: "card"),
        new(
            "ns-1040", "NS-1040", "harbor", InvoiceStatus.Paid, new DateOnly(2026, 9, 28), 30, 0,
            [
                new("l1", "Autumn lookbook layout", 1, 3900),
            ],
            DefaultNotesText,
            s_methodsCardBank,
            true,
            [
                new("a2", "Bank transfer received", "Oct 21, 9:40 AM"),
                new("a1", "Sent to sofia@harborandpine.co", "Sep 28, 2:10 PM", "EC", "violet"),
            ],
            PaidOn: new DateOnly(2026, 10, 21),
            PaidWith: "bank"),
        new(
            "ns-1039", "NS-1039", "cinder", InvoiceStatus.Paid, new DateOnly(2026, 9, 15), 30, 0,
            [
                new("l1", "Design QA retainer, September", 1, 2500),
            ],
            DefaultNotesText,
            s_methodsAll,
            true,
            [
                new("a2", "Paid by card through Stripe", "Oct 9, 8:55 AM", "CN", "rose"),
                new("a1", "Sent to chloe@cinderlabs.dev", "Sep 15, 11:30 AM", "EC", "violet"),
            ],
            PaidOn: new DateOnly(2026, 10, 9),
            PaidWith: "card"),
        new(
            "ns-1038", "NS-1038", "sable", InvoiceStatus.Paid, new DateOnly(2026, 9, 4), 15, 0,
            [
                new("l1", "Podcast cover art series", 6, 350),
            ],
            DefaultNotesText,
            s_methodsBankOnly,
            true,
            [
                new("a2", "Check deposited", "Sep 17, 4:20 PM"),
                new("a1", "Sent to mateo@sableaudio.com", "Sep 4, 10:10 AM", "EC", "violet"),
            ],
            PaidOn: new DateOnly(2026, 9, 17),
            PaidWith: "check"),
    ];

    // ----------------------------------------------------------------- Internal Structs & Records

    private readonly record struct SummaryMetrics(
        double Open,
        double Overdue,
        double Drafts,
        double PaidAll,
        double CollectedSep,
        double CollectedOct,
        double CollectedNov,
        int DraftCount,
        int OpenCount,
        int OverdueCount,
        int PaidCount,
        int CollectedNovCount);

    private readonly record struct ClientBalanceRow(InvoiceStudioClient Client, double Owed, double Late, int Drafts);
    private readonly record struct InvoiceGroup(InvoiceDisplayState State, List<InvoiceRecord> Rows, double Sum);
    private readonly record struct SegmentHit(string ViewKey, Rect Rect);
    private readonly record struct TextCacheKey(string Text, int WidthBucket, int SizeTenths, int WeightHash, bool Tabular, bool Ellipsis);
    private sealed record ToastData(string Message, string? Tone = null, Action? UndoAction = null);

    // ----------------------------------------------------------------- Isolated Leaf Components (0 Root Rebuilds!)

    /// <summary>Isolated sidebar leaf: workspace identity, nav filters, receivables ledger, collected card, account.</summary>
    private sealed partial class SidebarLeaf : Component
    {
        public InvoiceStudio Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool OverlayOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (OverlayOnly && !owner._narrowSidebarOpen)
            {
                return new Fragment();
            }

            var summary = owner.ComputeSummary();
            var clientBalances = owner.ComputeClientBalances();

            // 1. Workspace Header
            var wsChildren = new NodeList
            {
                BrandMarkBadge(owner.SenderName, "violet", 24),
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new Span { Class = "text-[13px] font-semibold text-foreground truncate leading-tight", Children = [new UIText(owner.SenderName)] },
                        new Span { Class = "text-[11px] text-muted leading-tight", Children = [new UIText("Billing in USD")] },
                    ],
                },
            };
            if (OverlayOnly)
            {
                var closeNavBtn = new UIButton
                {
                    Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetNarrowSidebarOpen(false),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                };
                closeNavBtn.Attributes["type"] = "button";
                closeNavBtn.Attributes["aria-label"] = "Close navigation";
                wsChildren.Add(closeNavBtn);
            }

            var workspace = new Div
            {
                Class = "flex items-center gap-2.5 border-b border-border-subtle px-3 py-2.5 shrink-0",
                Children = wsChildren,
            };

            // 2. Navigation items
            var navList = new Div
            {
                Class = "flex flex-col gap-0.5 px-2 pt-2.5",
                Children =
                [
                    NavButton(owner, "all", "All invoices", s_iconFiles, owner._invoices.Count),
                    NavButton(owner, "drafts", "Drafts", s_iconFilePen, summary.DraftCount),
                    NavButton(owner, "open", "Open", ArcIcons.Clock3, summary.OpenCount),
                    NavButton(owner, "overdue", "Overdue", ArcIcons.CircleAlert, summary.OverdueCount, dangerCount: summary.OverdueCount > 0),
                    NavButton(owner, "paid", "Paid", ArcIcons.CircleCheck, summary.PaidCount),
                ],
            };

            // 3. Receivables Ledger Section
            double outstanding = summary.Open + summary.Overdue;
            var outstandingParts = new NodeList
            {
                new Span { Class = "whitespace-nowrap", Children = [new UIText("outstanding")] },
            };
            if (summary.Overdue > 0)
            {
                outstandingParts.Add(new Span
                {
                    Class = "text-danger font-medium tabular-nums whitespace-nowrap",
                    Children = [new UIText("\u00b7 " + FormatCompactCurrency(summary.Overdue) + " overdue")],
                });
            }

            var ledgerRows = new NodeList();
            for (int i = 0; i < clientBalances.Count; i++)
            {
                var row = clientBalances[i];
                string viewKey = "client:" + row.Client.Id;
                bool active = string.Equals(owner._activeView, viewKey, StringComparison.Ordinal);
                string amountText = row.Owed > 0
                    ? FormatCompactCurrency(row.Owed)
                    : row.Drafts > 0
                        ? row.Drafts.ToString(CultureInfo.InvariantCulture) + (row.Drafts == 1 ? " draft" : " drafts")
                        : "Settled";

                var amountChildren = new NodeList();
                if (row.Late > 0)
                {
                    amountChildren.Add(BlockParts.Glyph(ArcIcons.CircleAlert, "size-3 text-danger shrink-0"));
                }
                amountChildren.Add(new UIText(amountText));

                string amountClass = row.Late > 0
                    ? "inline-flex items-center gap-1 text-[11px] font-medium text-danger tabular-nums shrink-0"
                    : row.Owed > 0
                        ? "inline-flex items-center gap-1 text-[11px] text-secondary tabular-nums shrink-0"
                        : "inline-flex items-center gap-1 text-[11px] text-muted tabular-nums shrink-0";

                string cid = viewKey;
                var rowBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "flex w-full items-center gap-2 rounded-[8px] px-2 py-1.5 text-left text-[12.5px] cursor-pointer transition-colors",
                        active ? "bg-surface-muted font-medium text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                    OnClick = _ => owner.SetView(active ? "all" : cid),
                    Children =
                    [
                        BrandMarkBadge(row.Client.Name, row.Client.Tone, 16),
                        new Span { Class = "flex-1 min-w-0 truncate", Children = [new UIText(row.Client.Name)] },
                        new Span { Class = amountClass, Children = amountChildren },
                    ],
                };
                rowBtn.Attributes["type"] = "button";
                rowBtn.Attributes["aria-current"] = active ? "page" : null;
                rowBtn.Attributes["data-slot"] = "arc-invoice-client-" + row.Client.Id;
                ledgerRows.Add(rowBtn);
            }

            var receivablesSection = new Div
            {
                Class = "flex flex-col gap-1 px-2 pt-4 pb-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 px-2 text-[11px] font-semibold uppercase tracking-wider text-muted",
                        Children = [new UIText("Receivables")],
                    },
                    new Div
                    {
                        Class = "flex flex-col px-2 pb-1",
                        Children =
                        [
                            new Span { Class = "text-[14px] font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText(FormatCurrency(outstanding))] },
                            new Div { Class = "flex flex-wrap items-baseline gap-x-1.5 gap-y-0.5 text-[11px] text-muted leading-snug", Children = outstandingParts },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-0.5", Children = ledgerRows },
                ],
            };

            // 4. Collected in November card
            bool paidActive = string.Equals(owner._activeView, "paid", StringComparison.Ordinal);
            var collectedBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full flex-col gap-0.5 rounded-[10px] border px-2.5 py-2 text-left cursor-pointer transition-colors",
                    paidActive
                        ? "border-border bg-surface-muted text-foreground"
                        : "border-border-subtle bg-surface hover:bg-surface-muted"),
                OnClick = _ => owner.SetView("paid"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-[11px] font-medium text-secondary",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.CircleCheck, "size-3.5 text-success shrink-0"),
                            new Span { Class = "truncate", Children = [new UIText("Collected in November")] },
                        ],
                    },
                    new Span
                    {
                        Class = "pl-5 text-[16px] font-semibold tracking-tight text-foreground tabular-nums leading-snug",
                        Children = [new UIText("$" + Math.Round(summary.CollectedNov, MidpointRounding.AwayFromZero).ToString("N0", CultureInfo.InvariantCulture))],
                    },
                    new Span
                    {
                        Class = "pl-5 text-[11px] text-muted",
                        Children = [new UIText(summary.CollectedNovCount.ToString(CultureInfo.InvariantCulture) + (summary.CollectedNovCount == 1 ? " payment received" : " payments received"))],
                    },
                ],
            };
            collectedBtn.Attributes["type"] = "button";
            collectedBtn.Attributes["aria-current"] = paidActive ? "page" : null;
            collectedBtn.Attributes["data-slot"] = "arc-invoice-collected";

            // 5. Account footer
            var accountRow = new Div
            {
                Class = "flex items-center gap-2 px-1 pt-2",
                Children =
                [
                    new Avatar { Name = AccountName, Size = ControlSize.Small, Class = "size-6 text-[10px]" },
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText(AccountName)] },
                            new Span { Class = "text-[10.5px] text-muted truncate leading-tight", Children = [new UIText(AccountEmail)] },
                        ],
                    },
                ],
            };

            var footer = new Div
            {
                Class = "mt-auto flex flex-col border-t border-border-subtle p-2.5 shrink-0",
                Children = [collectedBtn, accountRow],
            };

            var scrollBody = new Div
            {
                Class = "flex flex-1 flex-col min-h-0 overflow-y-auto",
                Children = [navList, receivablesSection],
            };

            if (!OverlayOnly)
            {
                var aside = new Div
                {
                    Class = "hidden @[860px]:flex! w-[212px] shrink-0 flex-col border-r border-border-subtle bg-surface-raised/50 min-w-0 min-h-0 overflow-hidden",
                    Children = [workspace, scrollBody, footer],
                };
                aside.Attributes["data-slot"] = "arc-invoice-sidebar";
                return aside;
            }

            var drawer = new Div
            {
                Class = "absolute top-0 left-0 bottom-0 flex w-[240px] max-w-[calc(100%-48px)] flex-col border-r border-border bg-surface-raised shadow-floating overflow-hidden",
                OnPointerDown = e => e.StopPropagation(),
                Children = [workspace, scrollBody, footer],
            };
            drawer.Attributes["data-slot"] = "arc-invoice-sidebar-overlay";

            return new Div
            {
                Class = "@[860px]:hidden! absolute inset-0 z-30 bg-scrim",
                OnPointerDown = _ => owner.SetNarrowSidebarOpen(false),
                Children = [drawer],
            };
        }

        private static UIButton NavButton(InvoiceStudio owner, string id, string label, SvgDocument icon, int count, bool dangerCount = false)
        {
            bool active = string.Equals(owner._activeView, id, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-full items-center gap-2 rounded-[8px] px-2.5 py-1.5 text-left text-[13px] cursor-pointer transition-colors",
                    active ? "bg-surface-muted font-semibold text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => owner.SetView(id),
                Children =
                [
                    BlockParts.Glyph(icon, active ? "size-3.5 text-foreground shrink-0" : "size-3.5 text-muted shrink-0"),
                    new Span { Class = "flex-1 truncate", Children = [new UIText(label)] },
                    new Span
                    {
                        Class = BlockParts.Cn(
                            "text-[11px] tabular-nums",
                            dangerCount ? "font-semibold text-danger" : active ? "font-semibold text-foreground" : "text-muted"),
                        Children = [new UIText(count.ToString(CultureInfo.InvariantCulture))],
                    },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-current"] = active ? "page" : null;
            btn.Attributes["data-slot"] = "arc-invoice-nav-" + id;
            return btn;
        }
    }

    /// <summary>Isolated invoice list pane leaf (search + grouped invoice rows; overlays cleanly on narrow viewports).</summary>
    private sealed partial class ListPaneLeaf : Component
    {
        public InvoiceStudio Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;
        public bool OverlayOnly { get; set; }

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (OverlayOnly && !owner._narrowListOpen)
            {
                return new Div { Class = "hidden" };
            }
            if (!OverlayOnly && owner._narrowListOpen)
            {
                return new Div { Class = "hidden" };
            }
            var groups = owner.GetFilteredGroups();
            bool hasQuery = !string.IsNullOrWhiteSpace(owner._searchQuery);

            var searchInput = new UIInput
            {
                Ref = owner._searchInputRef,
                Value = owner._searchQuery,
                Placeholder = "Search invoices",
                Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none",
                OnInput = e => owner.SetSearchQuery(e.Value),
            };
            searchInput.Attributes["data-slot"] = "arc-invoice-search";
            searchInput.Attributes["aria-label"] = "Search invoices";

            var searchChildren = new NodeList
            {
                BlockParts.Glyph(ArcIcons.Search, "size-3.5 text-muted shrink-0"),
                searchInput,
            };
            if (hasQuery)
            {
                var clearBtn = new UIButton
                {
                    Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-[5px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                    OnClick = _ => owner.SetSearchQuery(""),
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-3")],
                };
                clearBtn.Attributes["type"] = "button";
                clearBtn.Attributes["aria-label"] = "Clear search";
                clearBtn.Attributes["data-slot"] = "arc-invoice-search-clear";
                searchChildren.Add(clearBtn);
            }

            var searchShell = new Div
            {
                Class = "flex h-8 w-full items-center gap-2 rounded-[8px] border border-border bg-background px-2.5 focus-within:border-border-strong",
                Children = searchChildren,
            };

            var listTopChildren = new NodeList { searchShell };
            if (owner._narrowListOpen)
            {
                var closeListBtn = new UIButton
                {
                    Class = "inline-flex h-8 shrink-0 items-center justify-center rounded-[8px] border border-border px-2.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer @[640px]:hidden!",
                    OnClick = _ => owner.SetNarrowListOpen(false),
                    Children = [new UIText("Done")],
                };
                closeListBtn.Attributes["type"] = "button";
                listTopChildren.Add(closeListBtn);
            }

            var listTop = new Div
            {
                Class = "flex items-center gap-2 border-b border-border-subtle px-3 py-2.5 shrink-0",
                Children = listTopChildren,
            };

            Node scrollContent;
            if (groups.Count == 0)
            {
                var emptyChildren = new NodeList
                {
                    new Span
                    {
                        Class = "text-xs text-secondary",
                        Children = [new UIText(hasQuery ? "No invoices match \u201c" + owner._searchQuery.Trim() + "\u201d" : "No invoices here yet")],
                    },
                };
                if (hasQuery)
                {
                    var resetBtn = new UIButton
                    {
                        Class = "rounded-[6px] px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ => owner.SetSearchQuery(""),
                        Children = [new UIText("Clear search")],
                    };
                    resetBtn.Attributes["type"] = "button";
                    emptyChildren.Add(resetBtn);
                }
                scrollContent = new Div
                {
                    Class = "flex flex-col items-center justify-center gap-2 px-5 py-12 text-center",
                    Children = emptyChildren,
                };
            }
            else
            {
                var groupNodes = new NodeList();
                for (int g = 0; g < groups.Count; g++)
                {
                    var grp = groups[g];
                    var rowNodes = new NodeList();
                    for (int r = 0; r < grp.Rows.Count; r++)
                    {
                        var inv = grp.Rows[r];
                        var client = owner.GetClient(inv.ClientId);
                        var state = ComputeState(inv, owner._today);
                        double total = ComputeTotals(inv).Total;
                        bool selected = string.Equals(inv.Id, owner._selectedId, StringComparison.Ordinal);

                        string dueColorClass = state switch
                        {
                            InvoiceDisplayState.Overdue => "text-danger font-medium",
                            InvoiceDisplayState.Paid => "text-success",
                            InvoiceDisplayState.Draft => "text-muted",
                            _ => "text-secondary",
                        };

                        string invId = inv.Id;
                        var rowBtn = new UIButton
                        {
                            Key = invId,
                            Class = BlockParts.Cn(
                                "flex w-full min-w-0 items-center gap-2.5 rounded-[8px] px-2.5 py-2 text-left cursor-pointer transition-colors",
                                selected ? "bg-surface-muted text-foreground" : "bg-transparent hover:bg-surface-muted/60 text-foreground"),
                            OnClick = _ => owner.SelectInvoice(invId, closeNarrowList: true),
                            Children =
                            [
                                BrandMarkBadge(client.Name, client.Tone, 28),
                                new Div
                                {
                                    Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-baseline justify-between gap-2 min-w-0",
                                            Children =
                                            [
                                                new Span { Class = "text-[12.5px] font-medium text-foreground truncate min-w-0", Children = [new UIText(client.Name)] },
                                                new Span { Class = "text-[12.5px] font-medium text-foreground tabular-nums shrink-0", Children = [new UIText(FormatCurrency(total))] },
                                            ],
                                        },
                                        new Div
                                        {
                                            Class = "flex items-baseline justify-between gap-2 min-w-0 text-[11.5px]",
                                            Children =
                                            [
                                                new Span { Class = "text-muted truncate min-w-0", Children = [new UIText(inv.Number)] },
                                                new Span { Class = BlockParts.Cn("whitespace-nowrap shrink-0", dueColorClass), Children = [new UIText(FormatDueStatus(inv, owner._today))] },
                                            ],
                                        },
                                    ],
                                },
                            ],
                        };
                        rowBtn.Attributes["type"] = "button";
                        rowBtn.Attributes["aria-selected"] = selected ? "true" : "false";
                        rowBtn.Attributes["data-slot"] = "arc-invoice-row-" + invId;
                        rowNodes.Add(rowBtn);
                    }

                    groupNodes.Add(new Div
                    {
                        Key = "grp-" + grp.State,
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-baseline gap-1.5 px-3 pt-2.5 pb-1 text-[11.5px] font-medium text-secondary",
                                Children =
                                [
                                    new UIText(GroupLabel(grp.State)),
                                    new Span { Class = "text-muted font-normal tabular-nums", Children = [new UIText(grp.Rows.Count.ToString(CultureInfo.InvariantCulture))] },
                                    new Span { Class = "ml-auto text-muted font-normal tabular-nums", Children = [new UIText(FormatCurrency(grp.Sum))] },
                                ],
                            },
                            new Div { Class = "flex flex-col gap-0.5 px-1.5", Children = rowNodes },
                        ],
                    });
                }

                scrollContent = new Div
                {
                    Class = "flex flex-col gap-1 pb-4",
                    Children = groupNodes,
                };
            }

            var listScroll = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto",
                Children = [scrollContent],
            };

            string paneClass = owner._narrowListOpen
                ? "absolute inset-0 z-20 flex flex-col bg-surface min-w-0 min-h-0"
                : "hidden @[640px]:flex! w-[236px] @[1120px]:w-[252px]! shrink-0 flex-col border-r border-border-subtle bg-surface min-w-0 min-h-0 overflow-hidden";

            var pane = new Div
            {
                Class = paneClass,
                Children = [listTop, listScroll],
            };
            pane.Attributes["data-slot"] = "arc-invoice-list";
            return pane;
        }
    }

    /// <summary>Isolated document paper pane leaf (doc action bar + inline-editable / printed invoice paper).</summary>
    private sealed partial class DocumentPaneLeaf : Component
    {
        public InvoiceStudio Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            var inv = owner.SelectedInvoice;
            var client = owner.GetClient(inv.ClientId);
            var state = ComputeState(inv, owner._today);
            var (subtotal, discount, tax, total) = ComputeTotals(inv);
            bool isDraft = inv.Status == InvoiceStatus.Draft;
            bool editable = isDraft && !owner._isPreviewMode;
            bool reminded = owner.IsReminderSentForSelected;

            // ---- 1. Document Action Bar ----
            var leftBar = new NodeList();

            var mobileListBtn = new UIButton
            {
                Class = "inline-flex @[640px]:hidden! size-7 shrink-0 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNarrowListOpen(true),
                Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-4")],
            };
            mobileListBtn.Attributes["type"] = "button";
            mobileListBtn.Attributes["aria-label"] = "Back to invoices";
            mobileListBtn.Attributes["data-slot"] = "arc-invoice-back-list";
            leftBar.Add(mobileListBtn);

            leftBar.Add(new Span
            {
                Class = "text-sm font-semibold text-foreground shrink-0 tabular-nums",
                Children = [new UIText(inv.Number)],
            });

            leftBar.Add(new Badge
            {
                Variant = StateBadgeVariant(state),
                Children =
                [
                    BlockParts.Glyph(StateIcon(state), "size-3"),
                    new UIText(StateLabel(state)),
                ],
            });

            if (isDraft)
            {
                bool invalid = owner._saveState == "invalid";
                leftBar.Add(new Span
                {
                    Class = BlockParts.Cn("hidden @[540px]:inline-flex! items-center gap-1 text-xs truncate", invalid ? "text-danger font-medium" : "text-muted"),
                    Children =
                    [
                        invalid ? BlockParts.Glyph(ArcIcons.CircleAlert, "size-3 shrink-0") : BlockParts.Glyph(ArcIcons.Check, "size-3 shrink-0"),
                        new UIText(invalid ? "Describe every line to save" : "Saved"),
                    ],
                });
            }

            var rightBar = new NodeList();

            // Edit / Preview toggle for drafts
            if (isDraft)
            {
                var modeBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-[7px] border border-border bg-surface px-2 text-[11.5px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                    OnClick = _ => owner.SetPreviewMode(!owner._isPreviewMode),
                    Children = [new UIText(owner._isPreviewMode ? "Edit" : "Preview")],
                };
                modeBtn.Attributes["type"] = "button";
                modeBtn.Attributes["data-slot"] = "arc-invoice-mode-toggle";
                rightBar.Add(modeBtn);
            }

            // Copy link
            var copyBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => owner.CopyPaymentLink(),
                Children = [BlockParts.Glyph(owner._linkCopied ? ArcIcons.Check : ArcIcons.Link, owner._linkCopied ? "size-3.5 text-success" : "size-3.5")],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["aria-label"] = owner._linkCopied ? "Payment link copied" : "Copy payment link";
            copyBtn.Attributes["data-slot"] = "arc-invoice-copy-link";
            rightBar.Add(copyBtn);

            // Duplicate
            var dupBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                OnClick = _ => owner.CreateNewInvoice(inv),
                Children = [BlockParts.Glyph(s_iconCopyPlus, "size-3.5")],
            };
            dupBtn.Attributes["type"] = "button";
            dupBtn.Attributes["aria-label"] = "Duplicate invoice";
            dupBtn.Attributes["data-slot"] = "arc-invoice-duplicate";
            rightBar.Add(dupBtn);

            // Delete draft
            if (isDraft)
            {
                var delBtn = new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-secondary hover:bg-surface-muted hover:text-danger cursor-pointer transition-colors",
                    OnClick = _ => owner.DeleteSelectedInvoice(),
                    Children = [BlockParts.Glyph(ArcIcons.Trash2, "size-3.5")],
                };
                delBtn.Attributes["type"] = "button";
                delBtn.Attributes["aria-label"] = "Delete draft";
                delBtn.Attributes["data-slot"] = "arc-invoice-delete";
                rightBar.Add(delBtn);
            }

            // Send reminder (Open / Overdue)
            if (state is InvoiceDisplayState.Open or InvoiceDisplayState.Overdue)
            {
                var remindBtn = new UIButton
                {
                    Disabled = reminded,
                    Class = BlockParts.Cn(
                        "inline-flex h-7 items-center gap-1.5 rounded-[7px] border border-border bg-surface px-2.5 text-xs font-medium transition-colors",
                        reminded ? "text-success opacity-80 cursor-default" : "text-foreground hover:bg-surface-muted cursor-pointer"),
                    OnClick = _ => owner.SendReminder(),
                    Children =
                    [
                        BlockParts.Glyph(reminded ? ArcIcons.Check : s_iconBellRing, "size-3.5"),
                        new Span { Class = "hidden @[560px]:inline!", Children = [new UIText(reminded ? "Reminder sent" : "Send reminder")] },
                    ],
                };
                remindBtn.Attributes["type"] = "button";
                remindBtn.Attributes["data-slot"] = "arc-invoice-remind";
                rightBar.Add(remindBtn);
            }

            // Primary CTA: Send invoice (Draft) or Record payment (Open / Overdue)
            if (isDraft)
            {
                var sendBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-[7px] bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer transition-opacity whitespace-nowrap",
                    OnClick = _ => owner.OpenSendDialog(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Send, "size-3.5 shrink-0"),
                        new Span { Class = "whitespace-nowrap", Children = [new UIText("Send")] },
                        new Span { Class = "hidden @[460px]:inline! whitespace-nowrap", Children = [new UIText("invoice")] },
                    ],
                };
                sendBtn.Attributes["type"] = "button";
                sendBtn.Attributes["data-slot"] = "arc-invoice-send";
                rightBar.Add(sendBtn);
            }
            else if (state is InvoiceDisplayState.Open or InvoiceDisplayState.Overdue)
            {
                var recordBtn = new UIButton
                {
                    Class = "inline-flex h-7 items-center gap-1 rounded-[7px] bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer transition-opacity whitespace-nowrap",
                    OnClick = _ => owner.RecordPayment(),
                    Children =
                    [
                        BlockParts.Glyph(s_iconWallet, "size-3.5 shrink-0"),
                        new Span { Class = "whitespace-nowrap", Children = [new UIText("Record")] },
                        new Span { Class = "hidden @[460px]:inline! whitespace-nowrap", Children = [new UIText("payment")] },
                    ],
                };
                recordBtn.Attributes["type"] = "button";
                recordBtn.Attributes["data-slot"] = "arc-invoice-record";
                rightBar.Add(recordBtn);
            }

            // Details panel toggles (desktop docked vs narrow overlay drawer)
            var detailsBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "hidden @[1040px]:inline-flex! size-7 items-center justify-center rounded-[7px] cursor-pointer transition-colors",
                    owner._detailsOpen ? "bg-surface-muted text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => owner.SetDetailsPanelOpen(!owner._detailsOpen),
                Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-3.5")],
            };
            detailsBtn.Attributes["type"] = "button";
            detailsBtn.Attributes["aria-label"] = "Toggle invoice details";
            detailsBtn.Attributes["data-slot"] = "arc-invoice-details-toggle";
            rightBar.Add(detailsBtn);

            var narrowDetailsBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "inline-flex @[1040px]:hidden! size-7 items-center justify-center rounded-[7px] cursor-pointer transition-colors",
                    owner._narrowDetailsOpen ? "bg-surface-muted text-foreground" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => owner.SetNarrowDetailsOpen(!owner._narrowDetailsOpen),
                Children = [BlockParts.Glyph(ArcIcons.PanelRight, "size-3.5")],
            };
            narrowDetailsBtn.Attributes["type"] = "button";
            narrowDetailsBtn.Attributes["aria-label"] = "Invoice details";
            narrowDetailsBtn.Attributes["data-slot"] = "arc-invoice-narrow-details-toggle";
            rightBar.Add(narrowDetailsBtn);

            var docBar = new Div
            {
                Class = "flex flex-wrap min-h-[46px] shrink-0 items-center justify-between gap-2 border-b border-border-subtle bg-surface px-3.5 py-1.5 min-w-0 overflow-hidden",
                Children =
                [
                    new Div { Class = "flex items-center gap-2 min-w-0", Children = leftBar },
                    new Div { Class = "flex flex-wrap items-center gap-1 min-w-0", Children = rightBar },
                ],
            };
            docBar.Attributes["data-slot"] = "arc-invoice-docbar";

            // ---- 2. Printed / Inline-Editable Invoice Paper ----
            var paperHead = new Div
            {
                Class = "flex items-start justify-between gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2.5 min-w-0",
                        Children =
                        [
                            BrandMarkBadge(owner.SenderName, "violet", 32),
                            new Div
                            {
                                Class = "flex flex-col min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-[13.5px] font-semibold text-foreground truncate", Children = [new UIText(owner.SenderName)] },
                                    new Span { Class = "text-[11.5px] text-muted truncate", Children = [new UIText(owner.SenderAddress)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 flex-col items-end",
                        Children =
                        [
                            new Span { Class = "text-[22px] font-normal tracking-tight text-foreground leading-none", Children = [new UIText("Invoice")] },
                            new Span { Class = "mt-1 text-xs text-muted tabular-nums", Children = [new UIText(inv.Number)] },
                        ],
                    },
                ],
            };

            // Billed To / Dates / Amount Due Meta Strip
            var billedToChildren = new NodeList
            {
                new Span { Class = "text-[11px] text-muted", Children = [new UIText("Billed to")] },
                new Span { Class = "text-[13px] font-medium text-foreground", Children = [new UIText(client.Name)] },
            };
            if (!string.IsNullOrEmpty(client.Contact))
            {
                billedToChildren.Add(new Span { Class = "text-xs text-foreground", Children = [new UIText(client.Contact)] });
            }
            billedToChildren.Add(new Span { Class = "text-xs text-muted", Children = [new UIText(client.Address)] });
            if (!string.IsNullOrEmpty(client.AddressLine2))
            {
                billedToChildren.Add(new Span { Class = "text-xs text-muted", Children = [new UIText(client.AddressLine2)] });
            }

            var amountChildren = new NodeList
            {
                new Span { Class = "text-[11px] text-muted", Children = [new UIText(state == InvoiceDisplayState.Paid ? "Amount paid" : "Amount due")] },
                new Span { Class = "text-[22px] font-semibold tracking-tight text-foreground tabular-nums leading-tight", Children = [new UIText(FormatCurrency(total))] },
            };
            if (state == InvoiceDisplayState.Paid && inv.PaidOn is { } paidOn)
            {
                amountChildren.Add(new Span
                {
                    Class = "mt-1 text-[11px] font-medium text-success",
                    Children = [new UIText("Paid " + FormatDate(paidOn) + " by " + PaidWithLabel(inv.PaidWith))],
                });
            }

            var paperMeta = new Div
            {
                Class = "mt-5 flex flex-wrap items-start justify-between gap-4 border-b border-border-subtle pb-4",
                Children =
                [
                    new Div { Class = "flex min-w-[140px] flex-1 flex-col gap-0.5", Children = billedToChildren },
                    new Div
                    {
                        Class = "flex shrink-0 flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("Issued")] },
                            new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(FormatDate(inv.Issued))] },
                            new Span { Class = "mt-2 text-[11px] text-muted", Children = [new UIText("Due")] },
                            new Span { Class = "text-xs font-medium text-foreground tabular-nums", Children = [new UIText(FormatDate(ComputeDueDate(inv)))] },
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText(FormatTerms(inv.TermsDays))] },
                        ],
                    },
                    new Div { Class = "flex shrink-0 flex-col items-end text-right", Children = amountChildren },
                ],
            };

            // Line Items Table
            var linesSection = BuildLinesSection(owner, inv, editable);

            // Paper Bottom: Notes + Totals
            Node notesControl = editable
                ? new UITextArea
                {
                    Value = inv.Notes,
                    Class = "w-full min-h-[60px] rounded-[8px] border border-transparent bg-transparent p-1.5 -ml-1.5 text-xs text-secondary leading-relaxed outline-none hover:bg-surface-muted/60 focus:border-border-strong focus:bg-background focus:text-foreground",
                    OnInput = e => owner.UpdateNotes(e.Value),
                }
                : new Span
                {
                    Class = "text-xs text-secondary leading-relaxed",
                    Children = [new UIText(inv.Notes)],
                };

            var totalsRows = new NodeList
            {
                TotalRow("Subtotal", FormatCurrency(subtotal)),
            };
            if (discount > 0)
            {
                totalsRows.Add(TotalRow(
                    "Discount " + inv.DiscountPercent.ToString("0.#", CultureInfo.InvariantCulture) + "%",
                    "-" + FormatCurrency(discount),
                    "text-success"));
            }
            totalsRows.Add(TotalRow(
                inv.TaxRatePercent > 0
                    ? "Sales tax " + inv.TaxRatePercent.ToString("0.###", CultureInfo.InvariantCulture) + "%"
                    : "No sales tax",
                FormatCurrency(tax)));
            totalsRows.Add(new Div
            {
                Class = "mt-1 flex items-baseline justify-between gap-4 border-t border-border pt-2.5",
                Children =
                [
                    new Span { Class = "text-[13px] font-semibold text-foreground", Children = [new UIText("Total")] },
                    new Span { Class = "text-[15px] font-semibold text-foreground tabular-nums", Children = [new UIText(FormatCurrency(total))] },
                ],
            });

            var paperBottom = new Div
            {
                Class = "mt-4 flex flex-wrap items-start justify-between gap-5",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-[180px] flex-1 flex-col gap-1",
                        Children =
                        [
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("Notes")] },
                            notesControl,
                        ],
                    },
                    new Div
                    {
                        Class = "flex w-[224px] max-w-full shrink-0 flex-col gap-1.5",
                        Children = totalsRows,
                    },
                ],
            };

            // Paper Footer: Online pay badges + Bank transfer + Questions email
            var enabledOnline = new List<string>(3);
            if (inv.Methods.Card) enabledOnline.Add("card");
            if (inv.Methods.ApplePay) enabledOnline.Add("applePay");
            if (inv.Methods.GooglePay) enabledOnline.Add("googlePay");
            bool anyMethod = enabledOnline.Count > 0 || inv.Methods.Bank;

            var footRows = new NodeList();
            if (enabledOnline.Count > 0)
            {
                var badges = new NodeList();
                for (int i = 0; i < enabledOnline.Count; i++)
                {
                    string key = enabledOnline[i];
                    badges.Add(new Span
                    {
                        Class = "inline-flex h-[22px] items-center gap-1 rounded-[6px] border border-border px-1.5 text-[11px] text-foreground",
                        Children =
                        [
                            BlockParts.Glyph(MethodIcon(key), "size-3 shrink-0"),
                            new UIText(MethodShortLabel(key)),
                        ],
                    });
                }

                footRows.Add(new Div
                {
                    Class = "flex flex-wrap items-center gap-2 text-[11.5px]",
                    Children =
                    [
                        new Span { Class = "text-secondary", Children = [new UIText("Pay online")] },
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = badges },
                        new Span { Class = "ml-auto text-muted tabular-nums", Children = [new UIText("pay.northstar.studio/" + inv.Number.ToLowerInvariant())] },
                    ],
                });
            }
            if (inv.Methods.Bank)
            {
                footRows.Add(new Div
                {
                    Class = "flex flex-wrap items-center gap-2 text-[11.5px]",
                    Children =
                    [
                        new Span { Class = "text-secondary", Children = [new UIText("Bank transfer")] },
                        new Span { Class = "text-muted", Children = [new UIText(owner.SenderBank)] },
                    ],
                });
            }
            if (!anyMethod)
            {
                footRows.Add(new Span { Class = "text-[11.5px] text-muted", Children = [new UIText("Payment details follow by email.")] });
            }
            footRows.Add(new Span { Class = "text-[11.5px] text-muted", Children = [new UIText("Questions about this invoice: " + owner.SenderEmail)] });

            var paperFoot = new Div
            {
                Class = "mt-5 flex flex-col gap-1.5 border-t border-border-subtle pt-3.5",
                Children = footRows,
            };

            var paper = new Div
            {
                Class = "w-full max-w-[700px] mx-auto rounded-[12px] border border-border bg-surface p-4 shadow-resting",
                Children = [paperHead, paperMeta, linesSection, paperBottom, paperFoot],
            };
            paper.Attributes["data-slot"] = "arc-invoice-paper";
            paper.Attributes["data-editable"] = editable ? "true" : "false";

            string captionText = isDraft
                ? "Edit the page directly. Issued " + FormatDate(inv.Issued) + " once sent."
                : "Issued " + FormatDate(inv.Issued) + ", due " + FormatDate(ComputeDueDate(inv));

            var paperCaption = new Div
            {
                Class = "mt-2.5 text-center text-[11.5px] text-muted",
                Children = [new UIText(captionText)],
            };

            var docScroll = new Div
            {
                Class = "flex-1 min-h-0 overflow-y-auto px-3 pt-3 pb-16",
                Children = [paper, paperCaption],
            };

            var docPane = new Div
            {
                Class = "flex flex-1 flex-col min-w-0 min-h-0 overflow-hidden bg-surface-muted/45",
                Children = [docBar, docScroll],
            };
            docPane.Attributes["data-slot"] = "arc-invoice-doc";
            return docPane;
        }

        private static Div BuildLinesSection(InvoiceStudio owner, InvoiceRecord inv, bool editable)
        {
            var rows = new NodeList();
            int count = inv.Items.Count;

            if (editable)
            {
                var head = new Div
                {
                    Class = "grid grid-cols-[16px_minmax(0,1fr)_38px_66px_74px_22px] items-center gap-1 border-b border-border-subtle pb-1.5 text-[11px] font-medium text-muted",
                    Children =
                    [
                        new Span(),
                        new Span { Class = "pl-1.5", Children = [new UIText("Description")] },
                        new Span { Class = "text-right pr-1.5", Children = [new UIText("Qty")] },
                        new Span { Class = "text-right pr-1.5", Children = [new UIText("Rate")] },
                        new Span { Class = "text-right pr-1", Children = [new UIText("Amount")] },
                        new Span(),
                    ],
                };
                rows.Add(head);

                for (int i = 0; i < count; i++)
                {
                    var line = inv.Items[i];
                    string lineId = line.Id;
                    int idx = i;
                    bool invalid = owner._showLineErrors && string.IsNullOrWhiteSpace(line.Description);
                    double lineAmt = Math.Max(0, line.Quantity) * Math.Max(0, line.UnitPrice);

                    var handleBtn = new UIButton
                    {
                        Class = "inline-flex h-7 w-[18px] items-center justify-center rounded-[5px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                        OnClick = _ => owner.MoveLineItem(lineId, idx < count - 1 ? 1 : -1),
                        Children = [BlockParts.Glyph(ArcIcons.GripVertical, "size-3.5")],
                    };
                    handleBtn.Attributes["type"] = "button";
                    handleBtn.Attributes["aria-label"] = "Reorder line " + (idx + 1).ToString(CultureInfo.InvariantCulture);

                    var descInput = new UIInput
                    {
                        Value = line.Description,
                        Placeholder = "Describe the work",
                        Class = BlockParts.Cn(
                            "h-7 w-full min-w-0 rounded-[7px] border bg-transparent px-1.5 text-[12.5px] text-foreground placeholder:text-muted outline-none hover:bg-surface-muted/60 focus:border-border-strong focus:bg-background",
                            invalid ? "border-danger" : "border-transparent"),
                        OnInput = e => owner.UpdateLineItem(lineId, description: e.Value),
                    };
                    descInput.Attributes["data-slot"] = "arc-invoice-line-desc-" + lineId;
                    descInput.Attributes["aria-label"] = "Line " + (idx + 1).ToString(CultureInfo.InvariantCulture) + " description";

                    var qtyInput = new UIInput
                    {
                        Value = line.Quantity.ToString(CultureInfo.InvariantCulture),
                        Class = "h-7 w-full min-w-0 rounded-[7px] border border-transparent bg-transparent px-1.5 text-right text-[12.5px] text-foreground tabular-nums outline-none hover:bg-surface-muted/60 focus:border-border-strong focus:bg-background",
                        OnInput = e => owner.UpdateLineItem(lineId, quantity: ParseInt(e.Value)),
                    };
                    qtyInput.Attributes["data-slot"] = "arc-invoice-line-qty-" + lineId;
                    qtyInput.Attributes["aria-label"] = "Line " + (idx + 1).ToString(CultureInfo.InvariantCulture) + " quantity";

                    var rateInput = new UIInput
                    {
                        Value = line.UnitPrice.ToString("0.##", CultureInfo.InvariantCulture),
                        Class = "h-7 w-full min-w-0 rounded-[7px] border border-transparent bg-transparent px-1.5 text-right text-[12.5px] text-foreground tabular-nums outline-none hover:bg-surface-muted/60 focus:border-border-strong focus:bg-background",
                        OnInput = e => owner.UpdateLineItem(lineId, rate: ParseDouble(e.Value)),
                    };
                    rateInput.Attributes["data-slot"] = "arc-invoice-line-rate-" + lineId;
                    rateInput.Attributes["aria-label"] = "Line " + (idx + 1).ToString(CultureInfo.InvariantCulture) + " rate";

                    var removeBtn = new UIButton
                    {
                        Disabled = count <= 1,
                        Class = "inline-flex size-6 items-center justify-center rounded-[6px] text-muted hover:bg-surface-muted hover:text-danger cursor-pointer disabled:opacity-30 disabled:cursor-default",
                        OnClick = _ => owner.RemoveLineItem(lineId),
                        Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
                    };
                    removeBtn.Attributes["type"] = "button";
                    removeBtn.Attributes["aria-label"] = "Remove line " + (idx + 1).ToString(CultureInfo.InvariantCulture);
                    removeBtn.Attributes["data-slot"] = "arc-invoice-line-remove-" + lineId;

                    var row = new Div
                    {
                        Key = lineId,
                        Class = "grid grid-cols-[16px_minmax(0,1fr)_38px_66px_74px_22px] items-center gap-1 border-b border-border-subtle py-1.5",
                        Children =
                        [
                            handleBtn,
                            descInput,
                            qtyInput,
                            rateInput,
                            new Span { Class = "pr-1 text-right text-[12.5px] font-medium text-foreground tabular-nums truncate", Children = [new UIText(FormatCurrency(lineAmt))] },
                            removeBtn,
                        ],
                    };
                    row.Attributes["data-slot"] = "arc-invoice-line-" + lineId;
                    rows.Add(row);
                }

                var addLineBtn = new UIButton
                {
                    Class = "mt-2 inline-flex h-7 items-center gap-1.5 self-start rounded-[7px] px-2 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
                    OnClick = _ => owner.AddLineItem(),
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.Plus, "size-3.5"),
                        new UIText("Add line"),
                    ],
                };
                addLineBtn.Attributes["type"] = "button";
                addLineBtn.Attributes["data-slot"] = "arc-invoice-add-line";
                rows.Add(addLineBtn);
            }
            else
            {
                var head = new Div
                {
                    Class = "grid grid-cols-[minmax(0,1fr)_36px_68px_78px] items-center gap-1.5 border-b border-border-subtle pb-1.5 text-[11px] font-medium text-muted",
                    Children =
                    [
                        new Span { Children = [new UIText("Description")] },
                        new Span { Class = "text-right", Children = [new UIText("Qty")] },
                        new Span { Class = "text-right", Children = [new UIText("Rate")] },
                        new Span { Class = "text-right", Children = [new UIText("Amount")] },
                    ],
                };
                rows.Add(head);

                for (int i = 0; i < count; i++)
                {
                    var line = inv.Items[i];
                    double lineAmt = Math.Max(0, line.Quantity) * Math.Max(0, line.UnitPrice);
                    rows.Add(new Div
                    {
                        Key = "ro-" + line.Id,
                        Class = "grid grid-cols-[minmax(0,1fr)_36px_68px_78px] items-center gap-1.5 border-b border-border-subtle py-2 text-[12.5px]",
                        Children =
                        [
                            new Span { Class = "min-w-0 truncate text-foreground", Children = [new UIText(string.IsNullOrWhiteSpace(line.Description) ? "Untitled line" : line.Description)] },
                            new Span { Class = "text-right text-secondary tabular-nums", Children = [new UIText(line.Quantity.ToString(CultureInfo.InvariantCulture))] },
                            new Span { Class = "text-right text-secondary tabular-nums", Children = [new UIText(FormatCurrency(line.UnitPrice))] },
                            new Span { Class = "text-right font-medium text-foreground tabular-nums", Children = [new UIText(FormatCurrency(lineAmt))] },
                        ],
                    });
                }
            }

            return new Div
            {
                Class = "mt-4 flex flex-col",
                Children = rows,
            };
        }

        private static Div TotalRow(string label, string value, string? valueClass = null) => new()
        {
            Class = "flex items-baseline justify-between gap-4 text-xs",
            Children =
            [
                new Span { Class = "text-secondary", Children = [new UIText(label)] },
                new Span { Class = BlockParts.Cn("tabular-nums text-foreground", valueClass), Children = [new UIText(value)] },
            ],
        };
    }

    /// <summary>Isolated right invoice details panel leaf (client, payment card, terms, tax, discount, payment methods, reminders, activity timeline).</summary>
    private sealed partial class DetailsPanelLeaf : Component
    {
        public InvoiceStudio Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var owner = Owner;
            if (!owner._detailsOpen && !owner._narrowDetailsOpen) return new Fragment();

            var inv = owner.SelectedInvoice;
            var client = owner.GetClient(inv.ClientId);
            var state = ComputeState(inv, owner._today);
            var (subtotal, _, _, total) = ComputeTotals(inv);
            bool isDraft = inv.Status == InvoiceStatus.Draft;

            var sections = new NodeList();

            // 1. Panel Header
            string subStatus = isDraft
                ? "Draft, not sent yet"
                : state == InvoiceDisplayState.Paid
                    ? "Paid " + FormatDate(inv.PaidOn ?? inv.Issued)
                    : "Sent " + FormatDate(inv.Issued);

            var closeNarrowBtn = new UIButton
            {
                Class = "inline-flex @[1040px]:hidden! size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.SetNarrowDetailsOpen(false),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeNarrowBtn.Attributes["type"] = "button";
            closeNarrowBtn.Attributes["aria-label"] = "Close details";

            sections.Add(new Div
            {
                Class = "flex items-start justify-between gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(inv.Number)] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText(subStatus)] },
                        ],
                    },
                    closeNarrowBtn,
                ],
            });

            // 2. Client selector (draft) or static card (sent/paid)
            if (isDraft)
            {
                sections.Add(DetailSection(
                    "Client",
                    new Select
                    {
                        Options = owner._clientSelectOptions,
                        Value = client.Id,
                        ValueChanged = owner.UpdateClient,
                        Size = ControlSize.Small,
                    },
                    (string.IsNullOrEmpty(client.Contact) ? "" : client.Contact + ", ") + client.Email));
            }
            else
            {
                sections.Add(DetailSection(
                    "Client",
                    new Div
                    {
                        Class = "flex items-center gap-2.5 rounded-[10px] border border-border bg-background px-2.5 py-2",
                        Children =
                        [
                            BrandMarkBadge(client.Name, client.Tone, 26),
                            new Div
                            {
                                Class = "flex min-w-0 flex-1 flex-col",
                                Children =
                                [
                                    new Span { Class = "text-xs font-medium text-foreground truncate", Children = [new UIText(client.Name)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText((string.IsNullOrEmpty(client.Contact) ? "" : client.Contact + ", ") + client.Email)] },
                                ],
                            },
                        ],
                    }));
            }

            // 3. Payment summary card (only when Paid)
            if (state == InvoiceDisplayState.Paid && inv.PaidOn is { } paidOn)
            {
                sections.Add(DetailSection(
                    "Payment",
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 rounded-[10px] border border-border bg-background p-3",
                        Children =
                        [
                            new Span { Class = "text-base font-semibold text-foreground tabular-nums", Children = [new UIText(FormatCurrency(total))] },
                            new Span { Class = "text-xs text-muted", Children = [new UIText("Received " + FormatDate(paidOn) + " by " + PaidWithLabel(inv.PaidWith))] },
                        ],
                    }));
            }

            // 4. Payment terms
            string dueNote = isDraft
                ? "Due " + FormatDate(ComputeDueDate(inv))
                : FormatTerms(inv.TermsDays) + ", due " + FormatDate(ComputeDueDate(inv));

            sections.Add(DetailSection(
                "Payment terms",
                isDraft
                    ? new SegmentedControl
                    {
                        Options = s_termsOptions,
                        Value = inv.TermsDays.ToString(CultureInfo.InvariantCulture),
                        ValueChanged = v => owner.UpdateTerms(ParseInt(v)),
                        Size = ControlSize.Small,
                        FullWidth = true,
                    }
                    : null,
                dueNote));

            // 5. Sales tax
            sections.Add(DetailSection(
                "Sales tax",
                isDraft
                    ? new SegmentedControl
                    {
                        Options = s_taxOptions,
                        Value = inv.TaxRatePercent.ToString("0.###", CultureInfo.InvariantCulture),
                        ValueChanged = v => owner.UpdateTaxRate(ParseDouble(v)),
                        Size = ControlSize.Small,
                        FullWidth = true,
                    }
                    : null,
                isDraft
                    ? null
                    : inv.TaxRatePercent > 0
                        ? inv.TaxRatePercent.ToString("0.###", CultureInfo.InvariantCulture) + "% on " + FormatCurrency(subtotal)
                        : "No sales tax"));

            // 6. Discount (editable for drafts, or shown if applied)
            if (isDraft || inv.DiscountPercent > 0)
            {
                sections.Add(DetailSection(
                    "Discount",
                    isDraft
                        ? new SegmentedControl
                        {
                            Options = s_discountOptions,
                            Value = inv.DiscountPercent.ToString("0.#", CultureInfo.InvariantCulture),
                            ValueChanged = v => owner.UpdateDiscountPercent(ParseDouble(v)),
                            Size = ControlSize.Small,
                            FullWidth = true,
                        }
                        : null,
                    isDraft ? null : inv.DiscountPercent.ToString("0.#", CultureInfo.InvariantCulture) + "% applied"));
            }

            // 7. Accept payments
            var methodRows = new NodeList();
            for (int i = 0; i < s_paymentMethodKeys.Length; i++)
            {
                string key = s_paymentMethodKeys[i];
                bool enabled = IsMethodEnabled(inv.Methods, key);
                if (!isDraft && !enabled) continue;

                bool needsCard = (key == "applePay" || key == "googlePay") && !inv.Methods.Card;
                string mKey = key;

                var rowChildren = new NodeList
                {
                    new Span
                    {
                        Class = BlockParts.Cn("inline-flex size-4 shrink-0 items-center justify-center", enabled ? "text-foreground" : "text-muted"),
                        Children = [BlockParts.Glyph(MethodIcon(key), "size-3.5")],
                    },
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children =
                        [
                            new Span { Class = "text-xs font-medium text-foreground truncate leading-tight", Children = [new UIText(MethodLabel(key))] },
                            new Span { Class = "text-[11px] text-muted truncate leading-tight", Children = [new UIText(needsCard ? "Turn on card payments first" : MethodFeeNote(key))] },
                        ],
                    },
                };

                if (isDraft)
                {
                    rowChildren.Add(new Switch
                    {
                        Checked = enabled,
                        Disabled = needsCard,
                        CheckedChanged = on => owner.TogglePaymentMethod(mKey, on),
                        Rest = new AttributeDictionary { ["aria-label"] = MethodLabel(key) },
                    });
                }

                methodRows.Add(new Div
                {
                    Key = "pm-" + key,
                    Class = BlockParts.Cn(
                        "flex items-center gap-2.5 px-2.5 py-2",
                        methodRows.Count > 0 ? "border-t border-border-subtle" : null),
                    Children = rowChildren,
                });
            }

            sections.Add(DetailSection(
                "Accept payments",
                methodRows.Count > 0
                    ? new Div { Class = "flex flex-col overflow-hidden rounded-[10px] border border-border bg-background", Children = methodRows }
                    : null,
                methodRows.Count == 0 ? "Payment details sent by email" : null));

            // 8. Automatic reminders (non-paid invoices)
            if (state != InvoiceDisplayState.Paid)
            {
                sections.Add(new Div
                {
                    Class = "flex items-center gap-2.5 rounded-[10px] border border-border bg-background px-2.5 py-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col",
                            Children =
                            [
                                new Span { Class = "text-xs font-medium text-foreground leading-tight", Children = [new UIText("Automatic reminders")] },
                                new Span { Class = "text-[11px] text-muted leading-tight", Children = [new UIText("3 days before and on the due date")] },
                            ],
                        },
                        new Switch
                        {
                            Checked = inv.Reminders,
                            CheckedChanged = owner.ToggleReminders,
                            Rest = new AttributeDictionary { ["aria-label"] = "Automatic reminders" },
                        },
                    ],
                });
            }

            // 9. Activity timeline
            var timelineRows = new NodeList();
            for (int i = 0; i < inv.Activity.Count; i++)
            {
                var ev = inv.Activity[i];
                Node leading;
                if (!string.IsNullOrEmpty(ev.AvatarInitials))
                {
                    leading = BrandMarkBadge(ev.AvatarInitials, ev.AvatarTone ?? "violet", 20);
                }
                else
                {
                    SvgDocument glyph = ev.Text.Contains("reminder", StringComparison.OrdinalIgnoreCase)
                        ? s_iconBellRing
                        : ev.Text.Contains("bank transfer", StringComparison.OrdinalIgnoreCase)
                            ? s_iconLandmark
                            : ev.Text.Contains("check", StringComparison.OrdinalIgnoreCase)
                                ? s_iconBanknote
                                : ArcIcons.Clock3;
                    leading = new Span
                    {
                        Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill bg-surface-muted text-muted",
                        Children = [BlockParts.Glyph(glyph, "size-3")],
                    };
                }

                timelineRows.Add(new Div
                {
                    Key = ev.Id,
                    Class = "flex items-start gap-2.5 py-1.5",
                    Children =
                    [
                        leading,
                        new Div
                        {
                            Class = "flex min-w-0 flex-1 flex-col",
                            Children =
                            [
                                new Span { Class = "text-xs text-foreground leading-snug", Children = [new UIText(ev.Text)] },
                                new Span { Class = "text-[11px] text-muted leading-snug", Children = [new UIText(ev.When)] },
                            ],
                        },
                    ],
                });
            }

            sections.Add(DetailSection(
                "Activity",
                new Div { Class = "flex flex-col", Children = timelineRows }));

            string panelClass = owner._narrowDetailsOpen
                ? "absolute top-0 right-0 bottom-0 z-20 flex w-[300px] max-w-full flex-col border-l border-border bg-surface shadow-floating overflow-y-auto"
                : "hidden @[1040px]:flex! w-[268px] shrink-0 flex-col border-l border-border-subtle bg-surface overflow-y-auto min-w-0 min-h-0";

            var aside = new Div
            {
                Class = panelClass,
                Children =
                [
                    new Div { Class = "flex flex-col gap-4 p-4 pb-8", Children = sections },
                ],
            };
            aside.Attributes["data-slot"] = "arc-invoice-details";
            return aside;
        }

        private static Div DetailSection(string label, Node? control, string? note = null)
        {
            var children = new NodeList
            {
                new Span { Class = "text-[11.5px] font-medium text-secondary", Children = [new UIText(label)] },
            };
            if (control is not null) children.Add(control);
            if (!string.IsNullOrEmpty(note))
            {
                children.Add(new Span { Class = "text-[11.5px] text-muted tabular-nums", Children = [new UIText(note)] });
            }
            return new Div { Class = "flex flex-col gap-1.5 min-w-0", Children = children };
        }
    }

    /// <summary>Isolated Send Invoice modal dialog leaf (matching official eH dialog).</summary>
    private sealed partial class SendDialogLeaf : Component
    {
        private readonly State<int> _localRev = new(0);
        private static int s_nextId;
        private readonly string _idBase = "arc-invoice-send-dialog-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
        private string? _seededInvoiceId;
        private string _toEmail = "";
        private string _message = "";
        private bool _attachPdf = true;
        private bool _copyMe;
        private string? _emailError;

        public InvoiceStudio Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        private void Touch() => _localRev.Value = _localRev.Peek() + 1;

        protected override Node Build()
        {
            _ = Version.Value;
            _ = _localRev.Value;
            var owner = Owner;
            if (!owner._sendDialogOpen)
            {
                _seededInvoiceId = null;
                return new Fragment();
            }

            var inv = owner.SelectedInvoice;
            var client = owner.GetClient(inv.ClientId);
            double total = ComputeTotals(inv).Total;

            if (!string.Equals(_seededInvoiceId, inv.Id, StringComparison.Ordinal))
            {
                _seededInvoiceId = inv.Id;
                _toEmail = client.Email;
                string firstName = string.IsNullOrWhiteSpace(client.Contact)
                    ? client.Name
                    : client.Contact.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
                _message = "Hi " + firstName + ",\n\nHere is invoice " + inv.Number + " for " + FormatCurrency(total) +
                    ", due " + FormatDate(ComputeDueDate(inv)) + ". You can pay online from the link in this email.\n\nThanks,\nEmma";
                _attachPdf = true;
                _copyMe = false;
                _emailError = null;
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ => owner.CloseSendDialog(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Close";

            var bodyChildren = new NodeList
            {
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("To")] },
                        new ArcInput
                        {
                            Value = _toEmail,
                            Invalid = !string.IsNullOrEmpty(_emailError),
                            Size = ControlSize.Small,
                            ValueChanged = v => { _toEmail = v; _emailError = null; Touch(); },
                            Rest = new AttributeDictionary { ["data-slot"] = "arc-invoice-send-to" },
                        },
                        !string.IsNullOrEmpty(_emailError)
                            ? new Span { Class = "text-xs font-medium text-danger", Children = [new UIText(_emailError)] }
                            : new Fragment(),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Subject")] },
                        new Span { Class = "text-[13px] text-foreground", Children = [new UIText("Invoice " + inv.Number + " from " + owner.SenderName + ", " + FormatCurrency(total))] },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText("Message")] },
                        new Textarea
                        {
                            Value = _message,
                            Rows = 5,
                            ValueChanged = v => { _message = v; Touch(); },
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-4 pt-1",
                    Children =
                    [
                        new ArcCheckbox
                        {
                            Label = "Attach a PDF copy",
                            Checked = _attachPdf,
                            CheckedChanged = v => { _attachPdf = v; Touch(); },
                        },
                        new ArcCheckbox
                        {
                            Label = "Send me a copy",
                            Checked = _copyMe,
                            CheckedChanged = v => { _copyMe = v; Touch(); },
                        },
                    ],
                },
            };

            var cancelBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center justify-center rounded-[8px] border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => owner.CloseSendDialog(),
                Children = [new UIText("Cancel")],
            };
            cancelBtn.Attributes["type"] = "button";

            var confirmBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-[8px] bg-accent px-3.5 text-xs font-medium text-accent-foreground hover:opacity-95 cursor-pointer",
                OnClick = _ =>
                {
                    if (!owner.ConfirmSendInvoice(_toEmail, _message, _attachPdf, _copyMe))
                    {
                        _emailError = "Enter a valid email address";
                        Touch();
                    }
                },
                Children =
                [
                    BlockParts.Glyph(ArcIcons.Send, "size-3.5"),
                    new UIText("Send invoice"),
                ],
            };
            confirmBtn.Attributes["type"] = "button";
            confirmBtn.Attributes["data-slot"] = "arc-invoice-confirm-send";

            string titleId = _idBase + "-title";
            string descId = _idBase + "-desc";
            var titleNode = new Span { Class = "text-[15px] font-semibold text-foreground", Children = [new UIText("Send " + inv.Number)] };
            titleNode.Attributes["id"] = titleId;
            var descNode = new Span { Class = "flex-1 text-xs text-muted truncate", Children = [new UIText("Sending is simulated in this preview.")] };
            descNode.Attributes["id"] = descId;

            var dialog = new Div
            {
                Class = "flex w-[480px] max-w-[calc(100%-16px)] max-h-full flex-col overflow-hidden rounded-[14px] border border-border bg-surface-raised shadow-floating",
                OnPointerDown = e => e.StopPropagation(),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between border-b border-border-subtle px-5 py-3.5",
                        Children =
                        [
                            titleNode,
                            closeBtn,
                        ],
                    },
                    new Div { Class = "flex flex-col gap-3 overflow-y-auto px-5 py-4", Children = bodyChildren },
                    new Div
                    {
                        Class = "flex items-center gap-2 border-t border-border-subtle px-5 py-3",
                        Children =
                        [
                            descNode,
                            cancelBtn,
                            confirmBtn,
                        ],
                    },
                ],
            };
            dialog.Attributes["role"] = "dialog";
            dialog.Attributes["aria-modal"] = "true";
            dialog.Attributes["aria-labelledby"] = titleId;
            dialog.Attributes["aria-describedby"] = descId;
            dialog.Attributes["data-slot"] = "arc-invoice-send-dialog";

            var backdrop = new Div
            {
                Class = "absolute inset-0 z-30 flex items-center justify-center bg-scrim p-4",
                OnPointerDown = _ => owner.CloseSendDialog(),
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape")
                    {
                        e.PreventDefault();
                        owner.CloseSendDialog();
                    }
                },
                Children = [dialog],
            };

            return new FocusScope
            {
                Active = true,
                Loop = true,
                Trapped = true,
                Children = [backdrop],
            };
        }
    }

    /// <summary>Isolated floating Undo / status toast leaf (centered via flex wrapper, never -translate-x-1/2).</summary>
    private sealed partial class ToastLeaf : Component
    {
        public InvoiceStudio Owner { get; set; } = null!;
        public State<int> Version { get; set; } = null!;

        protected override Node Build()
        {
            _ = Version.Value;
            var toast = Owner._toast;
            if (toast is null) return new Fragment();

            bool isError = string.Equals(toast.Tone, "error", StringComparison.Ordinal);
            var children = new NodeList
            {
                BlockParts.Glyph(isError ? ArcIcons.CircleAlert : ArcIcons.Check, BlockParts.Cn("size-3.5 shrink-0", isError ? "text-danger" : "text-success")),
                new Span { Class = "truncate pr-1.5 text-xs font-medium", Children = [new UIText(toast.Message)] },
            };

            if (toast.UndoAction is not null)
            {
                var undoBtn = new UIButton
                {
                    Class = "shrink-0 rounded-[7px] bg-background/15 px-2 py-1 text-xs font-semibold text-background hover:bg-background/25 cursor-pointer",
                    OnClick = _ => Owner.UndoLastAction(),
                    Children = [new UIText("Undo")],
                };
                undoBtn.Attributes["type"] = "button";
                undoBtn.Attributes["data-slot"] = "arc-invoice-toast-undo";
                children.Add(undoBtn);
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-[7px] text-background/75 hover:bg-background/15 hover:text-background cursor-pointer",
                OnClick = _ => Owner.DismissToast(),
                Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = "Dismiss";
            closeBtn.Attributes["data-slot"] = "arc-invoice-toast-close";
            children.Add(closeBtn);

            var pill = new Div
            {
                Class = "pointer-events-auto flex max-w-[calc(100%-32px)] items-center gap-1.5 rounded-[10px] bg-foreground pl-3 pr-1.5 py-1.5 text-background shadow-floating",
                Children = children,
            };
            pill.Attributes["role"] = "status";
            pill.Attributes["data-slot"] = "arc-invoice-toast";

            return new Div
            {
                Class = "pointer-events-none absolute inset-x-0 bottom-4 z-40 flex justify-center",
                Children = [pill],
            };
        }
    }
}
