using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UILabel = AwAUI.UI.Label;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Detected payment card network for <see cref="CardMirrorForm"/>.</summary>
public enum CardBrand
{
    Unknown,
    Visa,
    Mastercard,
    Amex,
    Discover,
}

/// <summary>
/// Initial values for <see cref="CardMirrorForm"/>. Every member is optional. Spaces in the number are ignored;
/// the expiry accepts MMYY digits or <c>"MM / YY"</c>.
/// </summary>
public sealed record CardMirrorValues(
    string Number = "",
    string Name = "",
    string Expiry = "",
    string Cvc = "");

/// <summary>Validated card payload delivered to <see cref="CardMirrorForm.OnSubmit"/>.</summary>
/// <param name="Number">Card number digits without separators.</param>
/// <param name="Name">Trimmed cardholder name.</param>
/// <param name="Month">Expiry month, 1-12.</param>
/// <param name="Year">Four-digit expiry year (2000 + YY).</param>
/// <param name="Cvc">Security code digits.</param>
/// <param name="Brand">Detected card network.</param>
/// <param name="Last4">Last four digits of the number.</param>
public sealed record CardMirrorSubmit(
    string Number,
    string Name,
    int Month,
    int Year,
    string Cvc,
    CardBrand Brand,
    string Last4);

/// <summary>A sample card offered as a button under the fields of <see cref="CardMirrorForm"/> (test mode and demos only).</summary>
/// <param name="Label">Button text.</param>
/// <param name="Number">Card number (spaces ignored).</param>
/// <param name="Name">Cardholder name typed after the number.</param>
/// <param name="Expiry">Expiry as MMYY digits or <c>"MM / YY"</c>.</param>
/// <param name="Cvc">Security code.</param>
public sealed record CardMirrorTestCard(
    string Label,
    string Number,
    string Name = "",
    string Expiry = "",
    string Cvc = "");

/// <summary>
/// A card payment form mirrored live onto a realistic ID-1 card. Each digit drops into its slot as it is typed and the
/// number regroups itself when the network changes (4 4 4 4 for Visa, 4 6 5 for American Express). Brand detection wipes a
/// new material across the card from the logo corner (ink blue for Visa, warm black for Mastercard, brushed platinum for
/// American Express, paper white for Discover) while the network logo springs in. A glass lens glides between the printed
/// fields as focus moves, and the card flips to its back for the security code, or stays on the front and frames the four
/// digit code for American Express. Hover tilts the card toward the pointer, dragging spins it and lands on the nearer
/// face, and tapping a printed field focuses its input.
/// </summary>
/// <remarks>
/// The card is painted on one retained <see cref="DrawingSurface"/> through real 4x4 perspective layers. A single clock loop
/// steps every spring and only repaints when a value moved; the component rebuilds once per keystroke, never per frame.
/// </remarks>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation, typing and submit timers are disposed in Component.OnUnmount.")]
public sealed partial class CardMirrorForm : Component
{
    private enum FocusedField { None, Number, Name, Expiry, Cvc }
    private enum SubmitStatus { Idle, Pending, Success, Error }
    private enum CardFont : byte { Ui, UiSemibold, UiBoldItalic, UiBold, Mono }
    private enum PointerGesture : byte { None, Pending, Spin }

    private sealed record BrandMaterial(Color A, Color B, Color C, Color Glow, Color Ink, Color Muted, bool Brushed);

    // ---- Geometry (all printed sizes are in card-width units so the print keeps its layout from 280 to 440 px) ----
    private const float CardAspect = 1.586f;
    private const float Hn = 1f / CardAspect;
    private const float MinCardWidth = 280f;
    private const float MaxCardWidth = 440f;
    private const float StageScaleX = 1.14f;
    private const float StagePadTop = 0.07f;
    private const float StagePadBottom = 0.16f;
    private const float Pad = 0.075f;

    private const float NumFont = 0.062f;
    private const float NumCell = NumFont * 0.70f;
    private const float NumGapCells = 0.55f;
    private const float NumCY = 0.575f * Hn;

    private const float LabelFont = 0.021f;
    private const float LabelY = 0.745f * Hn;
    private const float ValueFont = 0.042f;
    private const float ValueCY = 0.835f * Hn;
    private const float NameMaxWidth = 0.58f;

    private const float ExpFont = 0.045f;
    private const float ExpCell = ExpFont * 0.68f;
    private const float ExpSlash = ExpCell * 0.9f;
    private const float ExpWidth = 4f * ExpCell + ExpSlash;
    private const float ExpX = 1f - Pad - ExpWidth;

    private const float CidFont = 0.040f;
    private const float CidCell = CidFont * 0.70f;
    private const float CidX = 1f - Pad - 4f * CidCell;
    private const float CidCY = 0.40f * Hn;

    private const float BackPanelY = 0.40f * Hn;
    private const float BackPanelH = 0.155f * Hn;
    private const float BackSigW = 0.60f;
    private const float BackCvcX = Pad + BackSigW + 0.015f;
    private const float BackCvcW = 1f - Pad - BackCvcX;
    private const float CvcFont = 0.045f;
    private const float CvcCell = CvcFont * 0.68f;

    private const float LogoH = 0.075f;
    private const float LogoCY = Pad + LogoH * 0.5f;

    private const double MaxTiltX = 6.0;
    private const double MaxTiltY = 8.0;

    // ---- Springs ----
    private static readonly SpringSpec s_flipSpring = SpringSpec.FromPhysical(110.0, 17.0);      // slight overshoot
    private static readonly SpringSpec s_tiltSpring = SpringSpec.FromPhysical(210.0, 26.0);
    private static readonly SpringSpec s_lightSpring = SpringSpec.FromPhysical(120.0, 20.0);
    private static readonly SpringSpec s_dropSpring = SpringSpec.FromVisual(0.36, 0.3);          // digits drop with a little give
    private static readonly SpringSpec s_rollSpring = SpringSpec.FromVisual(0.32, 0.08);
    private static readonly SpringSpec s_morphSpring = ArcMotionPresets.Morph;
    private static readonly SpringSpec s_fadeSpring = SpringSpec.FromVisual(0.22, 0.0);
    private static readonly SpringSpec s_wipeSpring = SpringSpec.FromVisual(0.6, 0.0);
    private static readonly SpringSpec s_inkSpring = SpringSpec.FromVisual(0.5, 0.0);
    private static readonly SpringSpec s_logoSpring = SpringSpec.FromVisual(0.5, 0.32);
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "SF Mono", "JetBrains Mono", "Consolas", "monospace"];
    private static readonly char[] s_expiryPlaceholder = ['M', 'M', 'Y', 'Y'];

    private static readonly BrandMaterial[] s_materials =
    [
        // Unknown: neutral graphite
        new(Hex(0x3A3D45), Hex(0x25272D), Hex(0x1A1C21), Hex(0x6B7180), Hex(0xF2F3F5), Hex(0x9EA2AB), false),
        // Visa: ink blue
        new(Hex(0x24409A), Hex(0x172C72), Hex(0x0C1A4C), Hex(0x4C74E0), Hex(0xF4F7FF), Hex(0xA9B8E8), false),
        // Mastercard: warm black
        new(Hex(0x2C2724), Hex(0x1B1816), Hex(0x100E0D), Hex(0x6A4426), Hex(0xF6EFE6), Hex(0xB5A694), false),
        // American Express: brushed platinum
        new(Hex(0xEDEDEA), Hex(0xCFD0CD), Hex(0xE0E1DE), Hex(0xFFFFFF), Hex(0x2B2C30), Hex(0x6B6D72), true),
        // Discover: paper white
        new(Hex(0xFBFAF6), Hex(0xF2F0EA), Hex(0xE9E6DE), Hex(0xF58220), Hex(0x1F2023), Hex(0x76787E), false),
    ];

    // ---- Reactive render trigger (one rebuild per keystroke / focus change) ----
    private readonly State<int> _rev = new(0);

    private readonly Ref<Element> _cardSurfaceRef = new();
    private readonly Ref<Element> _numberInputRef = new();
    private readonly Ref<Element> _nameInputRef = new();
    private readonly Ref<Element> _expiryInputRef = new();
    private readonly Ref<Element> _cvcInputRef = new();

    private readonly Action<DrawingSurfacePaintContext> _paintDelegate;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureDelegate;
    private readonly string _idBase;

    // ---- Form values (plain fields; every mutation bumps _rev) ----
    private bool _initialized;
    private string _numberDigits = "";
    private string _numberText = "";
    private string _name = "";
    private string _expiryDigits = "";
    private string _expiryText = "";
    private string _cvc = "";
    private FocusedField _focused = FocusedField.None;
    private bool _keyboardRing;
    private SubmitStatus _status = SubmitStatus.Idle;
    private string? _submitError;
    private readonly string?[] _errors = new string?[5];
    private string _announcement = "";
    private bool _forwardDelete;

    private Ref<Element>? _pendingCaretRef;
    private int _pendingCaret;
    private Ref<Element>? _pendingAdvance;

    // ---- Brand / material ----
    private CardBrand _activeBrand = CardBrand.Unknown;
    private CardBrand _fromBrand = CardBrand.Unknown;
    private double _wipe = 1.0, _wipeV;
    private double _ink = 1.0, _inkV;
    private double _logo = 1.0, _logoV;

    // ---- Printed slots ----
    private readonly PrintSlot[] _numSlots = CreateSlots(16);
    private readonly PrintSlot[] _expSlots = CreateSlots(4);
    private readonly PrintSlot[] _cvcSlots = CreateSlots(4);
    private double _nameShown, _nameShownV;
    private string _nameDisplay = "";

    // ---- 3D flip, drag-to-spin, hover tilt ----
    private double _flipAngle, _flipTarget, _flipVel;
    private bool _holdFace;
    private FocusedField _holdField;
    private bool _dragging;
    private PointerGesture _gesture;
    private long _pointerId = -1;
    private Point _downPos;
    private double _dragStartAngle;
    private double _dragVel;
    private TimeSpan _lastMoveTime;
    private double _lastMoveAngle;

    private double _tiltX, _tiltXV, _tiltXTarget;
    private double _tiltY, _tiltYV, _tiltYTarget;
    private double _lightX = 0.5, _lightXV, _lightXTarget = 0.5;
    private double _lightY = 0.3, _lightYV, _lightYTarget = 0.3;
    private double _hover, _hoverV, _hoverTarget;

    // ---- Lens (card-width units) ----
    private double _lensX, _lensXV, _lensXT;
    private double _lensY, _lensYV, _lensYT;
    private double _lensW, _lensWV, _lensWT;
    private double _lensH, _lensHV, _lensHT;
    private double _lensOp, _lensOpV, _lensOpT;
    private bool _lensOnBack;

    // ---- Loop + paint state ----
    private IDisposable? _animTimer;
    private IDisposable? _typeTimer;
    private IDisposable? _simSubmitTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private int _paintVersion;
    private int _submitVersion;
    private bool _typing;

    private TextEngine? _textEngine;
    private float _layoutCardW;
    private readonly Dictionary<(string Text, int Size, CardFont Font), TextLayout> _layouts = new();
    private Matrix4x4 _frontMatrix = Matrix4x4.Identity;
    private Matrix4x4 _backMatrix = Matrix4x4.Identity;
    private bool _backVisible;
    private float _paintedCardW;
    private Rect _paintedCardRect;

    public CardMirrorForm()
    {
        _paintDelegate = PaintStage;
        _measureDelegate = MeasureStage;
        _idBase = ArcSpecialParts.NextId("arc-cmf");
    }

    /// <summary>Heading above the fields (default <c>"Pay with card"</c>). Pass an empty string to leave it out; the form is then named "Card details".</summary>
    public string Title { get; set; } = "Pay with card";

    /// <summary>Printed top left on the front and bottom left on the back of the card (default <c>"Fieldnote"</c>).</summary>
    public string Issuer { get; set; } = "Fieldnote";

    /// <summary>Submit button text (default <c>"Pay $48.00"</c>). Put the amount in it.</summary>
    public string SubmitLabel { get; set; } = "Pay $48.00";

    /// <summary>Shown with a spinner and announced while the task returned from <see cref="OnSubmit"/> is pending (default <c>"Processing"</c>).</summary>
    public string PendingLabel { get; set; } = "Processing";

    /// <summary>Shown with a check and announced with the brand and last four digits once the payment succeeds (default <c>"Paid"</c>).</summary>
    public string SuccessLabel { get; set; } = "Paid";

    /// <summary>Printed on the card until a name is typed (default <c>"Your name"</c>).</summary>
    public string NamePlaceholder { get; set; } = "Your name";

    /// <summary>Initial values, applied once on first build. Spaces in the number are ignored; expiry takes MMYY digits or "MM / YY".</summary>
    public CardMirrorValues? DefaultValues { get; set; }

    /// <summary>
    /// Called with the validated card. Return a task to show the pending, success and error states; a faulted task shows its
    /// message under the button. Returning <c>null</c> succeeds immediately. Without a handler a simulated payment resolves after 1.2 s.
    /// </summary>
    public Func<CardMirrorSubmit, Task?>? OnSubmit { get; set; }

    /// <summary>Called when the detected network changes (including back to <see cref="CardBrand.Unknown"/>).</summary>
    public Action<CardBrand>? OnBrandChange { get; set; }

    /// <summary>
    /// Sample cards shown as buttons under the fields. Choosing one types it into the form a digit at a time, moving focus field
    /// by field, so every animation plays. For test mode and demos only.
    /// </summary>
    public IReadOnlyList<CardMirrorTestCard>? TestCards { get; set; }

    /// <summary>Rolls the middle digits on the card into dots while the number field is not focused (default true). The input keeps the full number.</summary>
    public bool MaskNumber { get; set; } = true;

    /// <summary>Tilts the card toward a mouse pointer and moves the light across it (default true). Off with reduced motion.</summary>
    public bool Tilt { get; set; } = true;

    /// <summary>Typing speed multiplier for test cards (default 1).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Color of the lens around the focused field, mixed with the card ink so it reads on every material. Defaults to the theme accent.</summary>
    public Color? Accent { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to the theme motion level).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Extra Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Inline styles applied to the root element.</summary>
    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Inspection hooks for tests
    internal CardBrand DetectedBrand => _activeBrand;
    internal double FlipAngle => _flipAngle;
    internal bool IsShowingBack => Math.Cos(_flipAngle * Math.PI / 180.0) < 0.0;

    private string NumberId => _idBase + "-number";
    private string NameId => _idBase + "-name";
    private string ExpiryId => _idBase + "-expiry";
    private string CvcId => _idBase + "-cvc";
    private string TitleId => _idBase + "-title";
    private int MaxCvc => _activeBrand == CardBrand.Amex ? 4 : 3;
    private int MaxNumber => _activeBrand == CardBrand.Amex ? 15 : 16;

    private ArcMotionLevel EffectiveMotion => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsFullMotion => EffectiveMotion == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopLoop();
        _typeTimer?.Dispose();
        _typeTimer = null;
        _simSubmitTimer?.Dispose();
        _simSubmitTimer = null;
        _submitVersion++;
        _layouts.Clear();
    }

    // =====================================================================================================
    // Build
    // =====================================================================================================

    protected override Node Build()
    {
        _ = _rev.Value;
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        _ = ArcThemeManager.Tokens; // repaint on theme change

        if (!_initialized)
        {
            _initialized = true;
            ApplyDefaults();
            SyncPrintTargets();
            SnapAll();
        }

        if (motion != ArcMotionLevel.Full)
        {
            ResetTiltTargets();
            SnapAll();
        }

        UseEffect(() =>
        {
            ApplyPendingCaret();
            return null;
        }, _rev.Peek());

        var status = _status;
        bool hasTitle = !string.IsNullOrEmpty(Title);

        // ---- Card preview (visual mirror, hidden from assistive technology) ----
        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _cardSurfaceRef,
            Measure = _measureDelegate,
            PaintVersion = ++_paintVersion,
            ClipToBounds = false,
            Class = "mx-auto block select-none touch-pan-y cursor-grab active:cursor-grabbing",
            OnPointerDown = HandlePointerDown,
            OnPointerMove = HandlePointerMove,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
            OnPointerLeave = HandlePointerLeave,
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-slot"] = "arc-card-mirror-card";
        surface.Attributes["data-brand"] = BrandKey(_activeBrand);
        surface.Attributes["data-face"] = IsBackTarget() ? "back" : "front";

        var cardColumn = new Div
        {
            Class = "w-full min-w-0 @min-[720px]:w-[52%] @min-[720px]:shrink-0",
            Children = [surface],
        };

        // ---- Fields ----
        var fields = new NodeList();
        if (hasTitle)
        {
            var heading = new UIText(Title)
            {
                Id = TitleId,
                Class = "text-lg font-semibold tracking-tight text-foreground",
            };
            heading.Attributes["role"] = "heading";
            heading.Attributes["aria-level"] = "2";
            fields.Add(heading);
        }

        fields.Add(BuildField(FocusedField.Number, NumberId, "Card number", _errors[(int)FocusedField.Number], new UIInput
        {
            Id = NumberId,
            Ref = _numberInputRef,
            Value = _numberText,
            Placeholder = _activeBrand == CardBrand.Amex ? "1234 123456 12345" : "1234 1234 1234 1234",
            InputMode = "numeric",
            AutoCorrect = "off",
            ShowSuggestions = false,
            EnterKeyHint = "next",
            Class = InputClass(FocusedField.Number) + " font-mono tabular-nums",
            OnFocus = e => HandleFocus(FocusedField.Number, e),
            OnBlur = _ => HandleBlur(FocusedField.Number),
            OnKeyDown = TrackDeleteKey,
            OnInput = HandleNumberInput,
            OnSubmit = _ => HandleSubmit(),
        }, "cc-number"));

        fields.Add(BuildField(FocusedField.Name, NameId, "Name on card", _errors[(int)FocusedField.Name], new UIInput
        {
            Id = NameId,
            Ref = _nameInputRef,
            Value = _name,
            Placeholder = NamePlaceholder,
            AutoCapitalize = "words",
            AutoCorrect = "off",
            EnterKeyHint = "next",
            Class = InputClass(FocusedField.Name),
            OnFocus = e => HandleFocus(FocusedField.Name, e),
            OnBlur = _ => HandleBlur(FocusedField.Name),
            OnInput = HandleNameInput,
            OnSubmit = _ => HandleSubmit(),
        }, "cc-name"));

        fields.Add(new Div
        {
            Class = "grid grid-cols-2 gap-3",
            Children =
            [
                BuildField(FocusedField.Expiry, ExpiryId, "Expiry", _errors[(int)FocusedField.Expiry], new UIInput
                {
                    Id = ExpiryId,
                    Ref = _expiryInputRef,
                    Value = _expiryText,
                    Placeholder = "MM / YY",
                    InputMode = "numeric",
                    AutoCorrect = "off",
                    ShowSuggestions = false,
                    EnterKeyHint = "next",
                    Class = InputClass(FocusedField.Expiry) + " font-mono tabular-nums",
                    OnFocus = e => HandleFocus(FocusedField.Expiry, e),
                    OnBlur = _ => HandleBlur(FocusedField.Expiry),
                    OnKeyDown = TrackDeleteKey,
                    OnInput = HandleExpiryInput,
                    OnSubmit = _ => HandleSubmit(),
                }, "cc-exp"),
                BuildField(FocusedField.Cvc, CvcId, "Security code", _errors[(int)FocusedField.Cvc], new UIInput
                {
                    Id = CvcId,
                    Ref = _cvcInputRef,
                    Value = _cvc,
                    Placeholder = _activeBrand == CardBrand.Amex ? "4 digits" : "3 digits",
                    InputMode = "numeric",
                    AutoCorrect = "off",
                    ShowSuggestions = false,
                    EnterKeyHint = "go",
                    Class = InputClass(FocusedField.Cvc) + " font-mono tabular-nums",
                    OnFocus = e => HandleFocus(FocusedField.Cvc, e),
                    OnBlur = _ => HandleBlur(FocusedField.Cvc),
                    OnInput = HandleCvcInput,
                    OnSubmit = _ => HandleSubmit(),
                }, "cc-csc"),
            ],
        });

        if (TestCards is { Count: > 0 } testCards)
        {
            var pills = new NodeList();
            for (int i = 0; i < testCards.Count; i++)
            {
                var tc = testCards[i];
                var pill = new UIButton
                {
                    Key = $"tc-{i}",
                    Class = "inline-flex h-7 items-center gap-1.5 rounded-full border border-border bg-surface px-2.5 text-[12px] font-medium text-secondary transition-colors hover:border-border-strong hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
                    OnClick = _ => StartTypingTestCard(tc),
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.CreditCard, "size-3.5 shrink-0 opacity-70 pointer-events-none"),
                        new Span(tc.Label),
                    ],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["data-slot"] = "arc-card-mirror-test-card";
                pills.Add(pill);
            }

            var testRow = new Div
            {
                Class = "flex flex-wrap items-center gap-1.5",
                Children = [new Span("Test cards") { Class = "mr-1 text-[12px] text-muted" }, .. pills],
            };
            testRow.Attributes["data-slot"] = "arc-card-mirror-test-cards";
            fields.Add(testRow);
        }

        fields.Add(BuildSubmitButton(status, motion));

        if (status == SubmitStatus.Error && !string.IsNullOrEmpty(_submitError))
        {
            var errEl = new Div
            {
                Class = "flex items-center gap-1.5 text-[13px] text-danger",
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.CircleAlert, "size-3.5 shrink-0 text-danger pointer-events-none"),
                    new Span(_submitError),
                ],
            };
            errEl.Attributes["role"] = "alert";
            errEl.Attributes["data-slot"] = "arc-card-mirror-error";
            fields.Add(errEl);
        }

        var live = new Span(_announcement) { Class = "sr-only" };
        live.Attributes["aria-live"] = "polite";
        live.Attributes["aria-atomic"] = "true";
        live.Attributes["role"] = "status";
        fields.Add(live);

        var formColumn = new Div
        {
            Class = "flex w-full min-w-0 flex-col gap-3 @min-[720px]:flex-1",
            Children = fields,
        };

        var layout = new Div
        {
            Class = "flex flex-col gap-6 @min-[720px]:flex-row @min-[720px]:items-center",
            Children = [cardColumn, formColumn],
        };

        var root = ArcSpecialParts.Style(
            new Div { Children = [layout] },
            "arc-card-mirror-form",
            "@container w-full rounded-[16px] border border-border bg-surface p-6 text-foreground",
            Class,
            Rest);
        root.Attributes["role"] = "form";
        if (hasTitle)
        {
            root.Attributes["aria-labelledby"] = TitleId;
        }
        else
        {
            root.Attributes["aria-label"] = "Card details";
        }
        root.Attributes["data-status"] = status.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(Style))
        {
            root.Style = Style;
        }
        return root;
    }

    private Node BuildField(FocusedField field, string id, string label, string? error, UIInput input, string autocomplete)
    {
        string errorId = id + "-error";
        input.Attributes["autocomplete"] = autocomplete;
        input.Attributes["name"] = autocomplete;
        input.Attributes["data-slot"] = "arc-card-mirror-input";
        input.Attributes["data-field"] = field.ToString().ToLowerInvariant();

        var labelRow = new NodeList
        {
            new UILabel { For = id, Class = "text-[13px] font-medium text-secondary select-none", Children = [new UIText(label)] },
        };
        if (!string.IsNullOrEmpty(error))
        {
            input.Attributes["aria-invalid"] = "true";
            input.Attributes["aria-describedby"] = errorId;
            labelRow.Add(new Span(error) { Id = errorId, Class = "truncate text-[12px] font-medium text-danger" });
        }

        return new Div
        {
            Class = "flex min-w-0 flex-col gap-1.5",
            Children =
            [
                new Div { Class = "flex h-[18px] items-baseline justify-between gap-2", Children = labelRow },
                input,
            ],
        };
    }

    private string InputClass(FocusedField field)
    {
        bool focused = _focused == field;
        bool invalid = _errors[(int)field] is not null;
        return ArcSpecialParts.Cn(
            "h-10 w-full min-w-0 rounded-[10px] border bg-surface px-3 text-sm text-foreground placeholder:text-muted outline-none transition-[border-color,box-shadow] duration-150",
            invalid
                ? (focused ? "border-danger border-[1.5px]" : "border-danger")
                : focused
                    ? "border-foreground border-[1.5px]"
                    : "border-border hover:border-border-strong",
            focused && _keyboardRing ? "ring-2 ring-focus-ring ring-offset-2 ring-offset-surface" : null);
    }

    private Node BuildSubmitButton(SubmitStatus status, ArcMotionLevel motion)
    {
        string text = status switch
        {
            SubmitStatus.Pending => PendingLabel,
            SubmitStatus.Success => SuccessLabel,
            _ => SubmitLabel,
        };

        Node glyph = status switch
        {
            SubmitStatus.Pending => motion == ArcMotionLevel.Full
                ? new ArcSpinner { Class = "size-4 shrink-0 pointer-events-none" }
                : ArcSpecialParts.Glyph(ArcIcons.LoaderCircle, "size-4 shrink-0 pointer-events-none"),
            SubmitStatus.Success => ArcSpecialParts.Glyph(ArcIcons.Check, "size-4 shrink-0 pointer-events-none"),
            _ => ArcSpecialParts.Glyph(ArcIcons.Lock, "size-3.5 shrink-0 opacity-80 pointer-events-none"),
        };

        var button = new UIButton
        {
            Disabled = status == SubmitStatus.Pending,
            Class = ArcSpecialParts.Cn(
                "inline-flex h-10 w-full items-center justify-center gap-2 rounded-[10px] text-sm font-medium select-none outline-none transition-colors cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface",
                status == SubmitStatus.Success
                    ? "bg-success text-white"
                    : "bg-foreground text-background hover:opacity-90",
                status == SubmitStatus.Pending ? "cursor-progress opacity-80" : null),
            OnClick = _ => HandleSubmit(),
            Children =
            [
                glyph,
                new ArcBlurSwap
                {
                    ContentKey = status == SubmitStatus.Error ? nameof(SubmitStatus.Idle) : status.ToString(),
                    Mode = ArcSwapMode.BlurSwap,
                    Content = new Span(text),
                },
            ],
        };
        button.Attributes["type"] = "submit";
        button.Attributes["data-slot"] = "arc-card-mirror-submit";
        if (status == SubmitStatus.Pending)
        {
            button.Attributes["aria-busy"] = "true";
        }
        return button;
    }

    private void ApplyDefaults()
    {
        if (DefaultValues is not { } dv)
        {
            return;
        }

        string digits = ExtractDigits(dv.Number, 19);
        var brand = DetectBrand(digits);
        int max = brand == CardBrand.Amex ? 15 : 16;
        if (digits.Length > max) digits = digits[..max];
        _activeBrand = brand;
        _fromBrand = brand;
        _numberDigits = digits;
        _numberText = FormatCardNumber(digits, brand);
        _name = dv.Name ?? "";
        _expiryDigits = ExtractDigits(dv.Expiry, 4);
        _expiryText = FormatExpiry(_expiryDigits);
        _cvc = ExtractDigits(dv.Cvc, brand == CardBrand.Amex ? 4 : 3);
    }

    private void Rebuild() => _rev.Value = _rev.Peek() + 1;

    // =====================================================================================================
    // Input handling
    // =====================================================================================================

    private void TrackDeleteKey(KeyEvent e) =>
        _forwardDelete = string.Equals(e.Key, "Delete", StringComparison.Ordinal);

    private void HandleFocus(FocusedField field, FocusEvent e)
    {
        bool keyboard = e.Origin == FocusOrigin.Keyboard
            || (e.Origin == FocusOrigin.Programmatic && Root?.FocusManager.LastInteractionWasKeyboard == true);
        SetFocus(field, keyboard);
    }

    private void HandleBlur(FocusedField field)
    {
        if (_focused == field)
        {
            _focused = FocusedField.None;
            _keyboardRing = false;
            RetargetFlip();
            SyncPrintTargets();
            Kick();
        }

        // Errors appear once a field is left.
        Validate(field, showError: true);
        Rebuild();
    }

    private void SetFocus(FocusedField field, bool keyboardRing)
    {
        if (_holdFace && field != FocusedField.None && field != _holdField)
        {
            _holdFace = false;
        }

        _focused = field;
        _keyboardRing = keyboardRing;
        RetargetFlip();
        SyncPrintTargets();
        Kick();
        Rebuild();
    }

    private void HandleNumberInput(InputEvent e)
    {
        CancelTyping();
        string raw = e.Value ?? "";
        int caret = CaretOf(_numberInputRef, raw.Length);
        int before = CountDigits(raw, caret);
        string digits = ExtractDigits(raw, 19);

        // A separator was deleted: remove the digit next to it instead, so the caret does not get stuck.
        if (string.Equals(digits, _numberDigits, StringComparison.Ordinal) && raw.Length < _numberText.Length)
        {
            if (_forwardDelete && before < digits.Length)
            {
                digits = digits.Remove(before, 1);
            }
            else if (!_forwardDelete && before > 0)
            {
                digits = digits.Remove(before - 1, 1);
                before--;
            }
        }
        _forwardDelete = false;

        ApplyNumber(digits);
        before = Math.Min(before, _numberDigits.Length);
        RequestCaret(_numberInputRef, PositionAfterDigits(_numberText, before));

        if (before == _numberDigits.Length && _numberDigits.Length == MaxNumber && PassesLuhn(_numberDigits))
        {
            _pendingAdvance = _nameInputRef; // complete and valid: advance to the next field
        }
        Rebuild();
    }

    private void HandleNameInput(InputEvent e)
    {
        CancelTyping();
        ApplyName(e.Value ?? "");
        Rebuild();
    }

    private void HandleExpiryInput(InputEvent e)
    {
        CancelTyping();
        string raw = e.Value ?? "";
        int caret = CaretOf(_expiryInputRef, raw.Length);
        int before = CountDigits(raw, caret);
        string digits = ExtractDigits(raw, 4);

        if (string.Equals(digits, _expiryDigits, StringComparison.Ordinal) && raw.Length < _expiryText.Length)
        {
            if (_forwardDelete && before < digits.Length)
            {
                digits = digits.Remove(before, 1);
            }
            else if (!_forwardDelete && before > 0)
            {
                digits = digits.Remove(before - 1, 1);
                before--;
            }
        }
        _forwardDelete = false;

        // A leading 2-9 can only be a single-digit month: pad it ("4" -> "04").
        if (digits.Length > 0 && digits[0] > '1')
        {
            digits = "0" + digits;
            if (digits.Length > 4) digits = digits[..4];
            before++;
        }

        ApplyExpiry(digits);
        before = Math.Min(before, _expiryDigits.Length);
        RequestCaret(_expiryInputRef, PositionAfterDigits(_expiryText, before));

        if (before == _expiryDigits.Length && _expiryDigits.Length == 4 && ExpiryError(_expiryDigits) is null)
        {
            _pendingAdvance = _cvcInputRef;
        }
        Rebuild();
    }

    private void HandleCvcInput(InputEvent e)
    {
        CancelTyping();
        string raw = e.Value ?? "";
        int caret = CaretOf(_cvcInputRef, raw.Length);
        int before = CountDigits(raw, caret);
        ApplyCvc(ExtractDigits(raw, MaxCvc));
        RequestCaret(_cvcInputRef, Math.Min(before, _cvc.Length));
        Rebuild();
    }

    private void ApplyNumber(string digits)
    {
        var brand = DetectBrand(digits);
        int max = brand == CardBrand.Amex ? 15 : 16;
        if (digits.Length > max) digits = digits[..max];
        if (brand != _activeBrand)
        {
            BeginBrandChange(brand);
        }

        _numberDigits = digits;
        _numberText = FormatCardNumber(digits, brand);
        if (_cvc.Length > MaxCvc)
        {
            _cvc = _cvc[..MaxCvc];
        }

        AfterEdit(FocusedField.Number);
    }

    private void ApplyName(string name)
    {
        _name = name;
        AfterEdit(FocusedField.Name);
    }

    private void ApplyExpiry(string digits)
    {
        _expiryDigits = digits;
        _expiryText = FormatExpiry(digits);
        AfterEdit(FocusedField.Expiry);
    }

    private void ApplyCvc(string digits)
    {
        _cvc = digits;
        AfterEdit(FocusedField.Cvc);
    }

    private void AfterEdit(FocusedField field)
    {
        if (_errors[(int)field] is not null)
        {
            Validate(field, showError: true);
        }
        if (_status is SubmitStatus.Success or SubmitStatus.Error)
        {
            _status = SubmitStatus.Idle;
            _submitError = null;
        }
        SyncPrintTargets();
        Kick();
    }

    private void BeginBrandChange(CardBrand brand)
    {
        _fromBrand = _activeBrand;
        _activeBrand = brand;
        _wipe = 0.0;
        _wipeV = 0.0;
        _ink = 0.0;
        _inkV = 0.0;
        _logo = 0.0;
        _logoV = 0.0;
        OnBrandChange?.Invoke(brand);
        if (brand != CardBrand.Unknown)
        {
            Announce(BrandLabel(brand) + " detected");
        }
        RetargetFlip();
    }

    private void Announce(string text)
    {
        // Toggle a trailing non-breaking space so repeating the same message is still announced.
        _announcement = string.Equals(_announcement, text, StringComparison.Ordinal) ? text + " " : text;
    }

    private void RequestCaret(Ref<Element> input, int position)
    {
        _pendingCaretRef = input;
        _pendingCaret = position;
    }

    private void ApplyPendingCaret()
    {
        if (_pendingCaretRef is { } r)
        {
            _pendingCaretRef = null;
            if (r.Current is InputElement el && el.IsFocused)
            {
                int pos = Math.Clamp(_pendingCaret, 0, el.Value.Length);
                el.SetSelectionRange(pos, pos);
            }
        }

        if (_pendingAdvance is { } next)
        {
            _pendingAdvance = null;
            next.Current?.Focus();
        }
    }

    private static int CaretOf(Ref<Element> r, int fallback) =>
        r.Current is InputElement el ? Math.Clamp(el.SelectionEnd, 0, fallback) : fallback;

    // =====================================================================================================
    // Validation + submit
    // =====================================================================================================

    private bool Validate(FocusedField field, bool showError)
    {
        string? error = field switch
        {
            FocusedField.Number => NumberError(),
            FocusedField.Name => string.IsNullOrWhiteSpace(_name) ? "Required" : null,
            FocusedField.Expiry => ExpiryError(_expiryDigits),
            FocusedField.Cvc => _cvc.Length == 0 ? "Required" : _cvc.Length != MaxCvc ? $"{MaxCvc} digits" : null,
            _ => null,
        };
        if (showError)
        {
            _errors[(int)field] = error;
        }
        return error is null;
    }

    private string? NumberError()
    {
        if (_numberDigits.Length == 0) return "Required";
        if (_numberDigits.Length < MaxNumber) return "Incomplete";
        return PassesLuhn(_numberDigits) ? null : "Invalid number";
    }

    private static string? ExpiryError(string digits)
    {
        if (digits.Length == 0) return "Required";
        if (digits.Length < 4) return "Incomplete";
        int month = (digits[0] - '0') * 10 + (digits[1] - '0');
        int year = 2000 + (digits[2] - '0') * 10 + (digits[3] - '0');
        if (month is < 1 or > 12) return "Invalid month";
        var now = DateTime.Now;
        if (year < now.Year || (year == now.Year && month < now.Month)) return "Expired";
        return null;
    }

    private void HandleSubmit()
    {
        if (_status == SubmitStatus.Pending)
        {
            return;
        }

        CancelTyping();
        bool okNum = Validate(FocusedField.Number, true);
        bool okName = Validate(FocusedField.Name, true);
        bool okExp = Validate(FocusedField.Expiry, true);
        bool okCvc = Validate(FocusedField.Cvc, true);
        if (!okNum || !okName || !okExp || !okCvc)
        {
            Rebuild();
            var first = !okNum ? _numberInputRef : !okName ? _nameInputRef : !okExp ? _expiryInputRef : _cvcInputRef;
            first.Current?.Focus();
            return;
        }

        int month = (_expiryDigits[0] - '0') * 10 + (_expiryDigits[1] - '0');
        int year = 2000 + (_expiryDigits[2] - '0') * 10 + (_expiryDigits[3] - '0');
        string last4 = _numberDigits[^4..];
        var brand = _activeBrand;
        var payload = new CardMirrorSubmit(_numberDigits, _name.Trim(), month, year, _cvc, brand, last4);

        _submitError = null;
        _status = SubmitStatus.Pending;
        Announce(PendingLabel);
        int version = ++_submitVersion;
        Rebuild();

        if (OnSubmit is not { } handler)
        {
            _simSubmitTimer?.Dispose();
            if (Root?.Clock is { } clock)
            {
                _simSubmitTimer = clock.Schedule(TimeSpan.FromMilliseconds(1200), () =>
                {
                    _simSubmitTimer = null;
                    CompleteSubmit(version, null, brand, last4);
                });
            }
            else
            {
                CompleteSubmit(version, null, brand, last4);
            }
            return;
        }

        Task? task;
        try
        {
            task = handler(payload);
        }
        catch (Exception ex)
        {
            CompleteSubmit(version, ex, brand, last4);
            return;
        }

        if (task is null)
        {
            CompleteSubmit(version, null, brand, last4);
            return;
        }

        _ = AwaitSubmitAsync(task, version, brand, last4);
    }

    private async Task AwaitSubmitAsync(Task task, int version, CardBrand brand, string last4)
    {
        Exception? failure = null;
        try
        {
            await task;
        }
        catch (Exception ex)
        {
            failure = ex;
        }
        CompleteSubmit(version, failure, brand, last4);
    }

    private void CompleteSubmit(int version, Exception? failure, CardBrand brand, string last4)
    {
        if (!IsMounted || version != _submitVersion || _status != SubmitStatus.Pending)
        {
            return;
        }

        if (failure is null)
        {
            _status = SubmitStatus.Success;
            string who = brand == CardBrand.Unknown ? "Card" : BrandLabel(brand);
            Announce($"{SuccessLabel}. {who} ending in {last4}");
        }
        else
        {
            var inner = failure is AggregateException { InnerException: { } ie } ? ie : failure;
            _status = SubmitStatus.Error;
            _submitError = string.IsNullOrWhiteSpace(inner.Message) ? "Payment declined" : inner.Message;
            // The decline is announced by the role="alert" message; keep the polite region quiet.
            _announcement = "";
        }
        Rebuild();
    }

    // =====================================================================================================
    // Test cards: type a card in a digit at a time, field by field
    // =====================================================================================================

    private void CancelTyping()
    {
        _typeTimer?.Dispose();
        _typeTimer = null;
        _typing = false;
    }

    private void StartTypingTestCard(CardMirrorTestCard card)
    {
        CancelTyping();
        _submitVersion++;
        _simSubmitTimer?.Dispose();
        _simSubmitTimer = null;
        _status = SubmitStatus.Idle;
        _submitError = null;
        Array.Clear(_errors);

        string numDigits = ExtractDigits(card.Number, 19);
        string name = card.Name ?? "";
        string expDigits = ExtractDigits(card.Expiry, 4);
        string cvcDigits = ExtractDigits(card.Cvc, 4);

        if (!IsFullMotion || Root?.Clock is null)
        {
            // Reduced motion: show the final state immediately.
            ApplyNumber(numDigits);
            ApplyName(name);
            ApplyExpiry(expDigits);
            ApplyCvc(ExtractDigits(cvcDigits, MaxCvc));
            Rebuild();
            return;
        }

        ApplyNumber("");
        ApplyName("");
        ApplyExpiry("");
        ApplyCvc("");
        Rebuild();

        double speed = double.IsFinite(Speed) && Speed > 0.05 ? Speed : 1.0;
        double charMs = Math.Clamp(70.0 / speed, 8.0, 600.0);
        double fieldMs = Math.Clamp(280.0 / speed, 30.0, 2000.0);

        var steps = new Queue<(Action Run, double DelayAfter)>();
        steps.Enqueue((() => _numberInputRef.Current?.Focus(), fieldMs * 0.6));
        for (int i = 1; i <= numDigits.Length; i++)
        {
            string snap = numDigits[..i];
            steps.Enqueue((() => { ApplyNumber(snap); Rebuild(); }, charMs));
        }

        if (name.Length > 0)
        {
            steps.Enqueue((() => _nameInputRef.Current?.Focus(), fieldMs));
            for (int i = 1; i <= name.Length; i++)
            {
                string snap = name[..i];
                steps.Enqueue((() => { ApplyName(snap); Rebuild(); }, charMs * 0.8));
            }
        }

        if (expDigits.Length > 0)
        {
            steps.Enqueue((() => _expiryInputRef.Current?.Focus(), fieldMs));
            for (int i = 1; i <= expDigits.Length; i++)
            {
                string snap = expDigits[..i];
                steps.Enqueue((() => { ApplyExpiry(snap); Rebuild(); }, charMs * 1.2));
            }
        }

        if (cvcDigits.Length > 0)
        {
            steps.Enqueue((() => _cvcInputRef.Current?.Focus(), fieldMs * 1.6)); // let the flip land first
            for (int i = 1; i <= cvcDigits.Length; i++)
            {
                string snap = cvcDigits[..i];
                steps.Enqueue((() => { ApplyCvc(ExtractDigits(snap, MaxCvc)); Rebuild(); }, charMs * 1.4));
            }
        }

        _typing = true;
        void RunNext()
        {
            _typeTimer = null;
            if (!_typing || !IsMounted || Root?.Clock is not { } clk || steps.Count == 0)
            {
                _typing = false;
                return;
            }

            var (run, delay) = steps.Dequeue();
            run();
            if (steps.Count > 0)
            {
                _typeTimer = clk.Schedule(TimeSpan.FromMilliseconds(delay), RunNext);
            }
            else
            {
                _typing = false;
            }
        }

        RunNext();
    }

    // =====================================================================================================
    // Targets (what the springs move toward)
    // =====================================================================================================

    private bool IsBackTarget() => Math.Cos(_flipTarget * Math.PI / 180.0) < 0.0;

    private void RetargetFlip()
    {
        if (_holdFace || _dragging)
        {
            return;
        }

        bool back = _focused == FocusedField.Cvc && _activeBrand != CardBrand.Amex;
        _flipTarget = NearestFace(_flipAngle, back);
    }

    private static double NearestFace(double current, bool back)
    {
        double baseAngle = back ? 180.0 : 0.0;
        double k = Math.Round((current - baseAngle) / 360.0);
        return baseAngle + k * 360.0;
    }

    private void SyncPrintTargets()
    {
        bool amex = _activeBrand == CardBrand.Amex;
        int total = amex ? 15 : 16;
        bool mask = MaskNumber && _focused != FocusedField.Number;

        for (int i = 0; i < _numSlots.Length; i++)
        {
            var s = _numSlots[i];
            s.PresentTarget = i < total ? 1.0 : 0.0;
            s.XTarget = i + GroupIndex(i, amex) * NumGapCells;
            bool has = i < _numberDigits.Length;
            if (has) s.Glyph = _numberDigits[i];
            s.FillTarget = has ? 1.0 : 0.0;
            s.RollTarget = has && mask && i >= 4 && i < total - 4 ? 1.0 : 0.0;
        }

        for (int i = 0; i < 4; i++)
        {
            var s = _expSlots[i];
            bool has = i < _expiryDigits.Length;
            if (has) s.Glyph = _expiryDigits[i];
            s.FillTarget = has ? 1.0 : 0.0;
            s.XTarget = i;
        }

        int maxCvc = MaxCvc;
        for (int i = 0; i < 4; i++)
        {
            var s = _cvcSlots[i];
            bool has = i < _cvc.Length;
            if (has) s.Glyph = _cvc[i];
            s.FillTarget = has ? 1.0 : 0.0;
            s.PresentTarget = i < maxCvc ? 1.0 : 0.0;
            s.XTarget = i;
        }

        string trimmed = _name.Trim();
        if (trimmed.Length > 0)
        {
            _nameDisplay = trimmed.ToUpperInvariant();
        }
        // Keep the last value while it fades out.

        // Lens
        var field = _focused;
        _lensOpT = field == FocusedField.None ? 0.0 : 1.0;
        if (field != FocusedField.None)
        {
            Rect target = FieldRect(field, out bool onBack);
            _lensXT = target.X;
            _lensYT = target.Y;
            _lensWT = target.Width;
            _lensHT = target.Height;
            if (_lensOp < 0.05 || onBack != _lensOnBack && _lensOp < 0.5)
            {
                _lensX = _lensXT; _lensXV = 0;
                _lensY = _lensYT; _lensYV = 0;
                _lensW = _lensWT; _lensWV = 0;
                _lensH = _lensHT; _lensHV = 0;
            }
            _lensOnBack = onBack;
        }
    }

    private double NameTarget => _name.Trim().Length > 0 ? 1.0 : 0.0;

    private static int GroupIndex(int i, bool amex) => amex
        ? (i < 4 ? 0 : i < 10 ? 1 : 2)
        : i / 4;

    /// <summary>Lens / hit rectangle of a printed field in card-width units on its face.</summary>
    private Rect FieldRect(FocusedField field, out bool onBack)
    {
        onBack = false;
        switch (field)
        {
            case FocusedField.Number:
            {
                bool amex = _activeBrand == CardBrand.Amex;
                float cells = amex ? 15f + 2f * NumGapCells : 16f + 3f * NumGapCells;
                return new Rect(Pad - 0.022f, NumCY - 0.052f, cells * NumCell + 0.044f, 0.104f);
            }
            case FocusedField.Name:
                return new Rect(Pad - 0.022f, LabelY - 0.018f, NameMaxWidth + 0.044f, ValueCY + 0.036f - (LabelY - 0.018f));
            case FocusedField.Expiry:
                return new Rect(ExpX - 0.022f, LabelY - 0.018f, ExpWidth + 0.044f, ValueCY + 0.036f - (LabelY - 0.018f));
            case FocusedField.Cvc when _activeBrand == CardBrand.Amex:
                return new Rect(CidX - 0.016f, CidCY - 0.034f, 4f * CidCell + 0.032f, 0.068f);
            case FocusedField.Cvc:
                onBack = true;
                return new Rect(BackCvcX - 0.012f, BackPanelY - 0.012f, BackCvcW + 0.024f, BackPanelH + 0.024f);
            default:
                return default;
        }
    }

    // =====================================================================================================
    // Animation loop
    // =====================================================================================================

    private void Kick()
    {
        if (!IsFullMotion || Root?.Clock is null)
        {
            SnapAll();
            InvalidateCard();
            return;
        }

        InvalidateCard();
        EnsureLoop();
    }

    private void EnsureLoop()
    {
        if (_animTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        _animTimer = clock.Schedule(s_frameStep, OnTick);
    }

    private void StopLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasClock = false;
    }

    private void OnTick()
    {
        _animTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }

        // Reduced motion, hidden window, or scrolled off screen: jump to the settled state and sleep.
        if (!IsFullMotion || IsHiddenOrOffscreen())
        {
            SnapAll();
            InvalidateCard();
            _hasClock = false;
            return;
        }

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : 1.0 / 60.0;
        _lastClock = clock.Now;
        _hasClock = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        bool active = StepAll(dt);
        if (active)
        {
            InvalidateCard();
            _animTimer = clock.Schedule(s_frameStep, OnTick);
        }
        else
        {
            InvalidateCard();
            _hasClock = false;
        }
    }

    private bool StepAll(double dt)
    {
        bool a = false;
        if (!_dragging)
        {
            a |= Spring(ref _flipAngle, ref _flipVel, _flipTarget, dt, s_flipSpring, 0.05, 0.2);
        }

        a |= Spring(ref _tiltX, ref _tiltXV, _tiltXTarget, dt, s_tiltSpring, 0.01, 0.05);
        a |= Spring(ref _tiltY, ref _tiltYV, _tiltYTarget, dt, s_tiltSpring, 0.01, 0.05);
        a |= Spring(ref _lightX, ref _lightXV, _lightXTarget, dt, s_lightSpring, 0.001, 0.005);
        a |= Spring(ref _lightY, ref _lightYV, _lightYTarget, dt, s_lightSpring, 0.001, 0.005);
        a |= Spring(ref _hover, ref _hoverV, _hoverTarget, dt, s_lightSpring, 0.002, 0.01);

        a |= Spring(ref _wipe, ref _wipeV, 1.0, dt, s_wipeSpring, 0.002, 0.01);
        a |= Spring(ref _ink, ref _inkV, 1.0, dt, s_inkSpring, 0.002, 0.01);
        a |= Spring(ref _logo, ref _logoV, 1.0, dt, s_logoSpring, 0.002, 0.01);

        a |= Spring(ref _lensX, ref _lensXV, _lensXT, dt, s_morphSpring, 0.0005, 0.003);
        a |= Spring(ref _lensY, ref _lensYV, _lensYT, dt, s_morphSpring, 0.0005, 0.003);
        a |= Spring(ref _lensW, ref _lensWV, _lensWT, dt, s_morphSpring, 0.0005, 0.003);
        a |= Spring(ref _lensH, ref _lensHV, _lensHT, dt, s_morphSpring, 0.0005, 0.003);
        a |= Spring(ref _lensOp, ref _lensOpV, _lensOpT, dt, s_fadeSpring, 0.002, 0.01);

        a |= Spring(ref _nameShown, ref _nameShownV, NameTarget, dt, s_fadeSpring, 0.002, 0.01);

        foreach (var s in _numSlots) a |= s.Step(dt);
        foreach (var s in _expSlots) a |= s.Step(dt);
        foreach (var s in _cvcSlots) a |= s.Step(dt);
        return a;
    }

    private void SnapAll()
    {
        if (!_dragging)
        {
            _flipAngle = _flipTarget;
            _flipVel = 0;
        }
        _tiltX = _tiltXTarget; _tiltXV = 0;
        _tiltY = _tiltYTarget; _tiltYV = 0;
        _lightX = _lightXTarget; _lightXV = 0;
        _lightY = _lightYTarget; _lightYV = 0;
        _hover = _hoverTarget; _hoverV = 0;
        _wipe = 1; _wipeV = 0;
        _ink = 1; _inkV = 0;
        _logo = 1; _logoV = 0;
        _lensX = _lensXT; _lensXV = 0;
        _lensY = _lensYT; _lensYV = 0;
        _lensW = _lensWT; _lensWV = 0;
        _lensH = _lensHT; _lensHV = 0;
        _lensOp = _lensOpT; _lensOpV = 0;
        _nameShown = NameTarget; _nameShownV = 0;
        foreach (var s in _numSlots) s.Snap();
        foreach (var s in _expSlots) s.Snap();
        foreach (var s in _cvcSlots) s.Snap();
    }

    private void ResetTiltTargets()
    {
        _tiltXTarget = 0;
        _tiltYTarget = 0;
        _lightXTarget = 0.5;
        _lightYTarget = 0.3;
        _hoverTarget = 0;
    }

    private bool IsHiddenOrOffscreen()
    {
        if (HostWindow is { } window && (!window.IsVisible || window.WindowState == WindowState.Minimized))
        {
            return true;
        }

        if (_dragging || _cardSurfaceRef.Current is not { } el || Root is not { } root)
        {
            return false;
        }

        var viewport = root.ViewportSize;
        if (viewport.Width <= 0f || viewport.Height <= 0f)
        {
            return false;
        }

        var r = el.GetBoundingClientRect();
        if (!r.IsFinite || r.Width <= 0f)
        {
            return false;
        }
        return r.Right < 0f || r.Bottom < 0f || r.X > viewport.Width || r.Y > viewport.Height;
    }

    private void InvalidateCard()
    {
        _paintVersion++;
        (_cardSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private static bool Spring(ref double value, ref double velocity, double target, double dt, in SpringSpec spec, double epsPos, double epsVel)
    {
        double dx = value - target;
        if (Math.Abs(dx) < epsPos && Math.Abs(velocity) < epsVel)
        {
            if (dx != 0.0 || velocity != 0.0)
            {
                value = target;
                velocity = 0.0;
                return true; // one final write at the exact target
            }
            return false;
        }

        var (nextDx, nextV) = SpringSolver.Evaluate(spec, dx, velocity, dt);
        value = target + nextDx;
        velocity = nextV;
        return true;
    }

    // =====================================================================================================
    // Pointer: hover tilt, drag to spin, tap to focus
    // =====================================================================================================

    private Point ToLocal(PointerEvent e)
    {
        if (_cardSurfaceRef.Current is { } el)
        {
            var r = el.GetBoundingClientRect();
            return new Point(e.Position.X - r.X, e.Position.Y - r.Y);
        }
        return e.Position;
    }

    private void HandlePointerDown(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }

        var local = ToLocal(e);
        if (!_paintedCardRect.Inflate(8f).Contains(local))
        {
            return;
        }

        _pointerId = e.PointerId;
        _downPos = local;
        _gesture = PointerGesture.Pending;
        _dragStartAngle = _flipAngle;
        _dragVel = 0;
        _lastMoveAngle = _flipAngle;
        _lastMoveTime = Root?.Clock?.Now ?? TimeSpan.Zero;

        if (e.PointerType != PointerType.Touch)
        {
            // Keep the focused input focused while the card is pressed or spun.
            e.PreventDefault();
        }
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var local = ToLocal(e);

        if (_gesture != PointerGesture.None && e.PointerId == _pointerId)
        {
            float dx = local.X - _downPos.X;
            float dy = local.Y - _downPos.Y;
            if (_gesture == PointerGesture.Pending)
            {
                if (MathF.Abs(dx) > 6f && MathF.Abs(dx) > MathF.Abs(dy) * 1.2f)
                {
                    // Only horizontal drags spin the card; vertical ones are left to page scroll.
                    _gesture = PointerGesture.Spin;
                    _dragging = true;
                    _flipVel = 0;
                    _cardSurfaceRef.Current?.SetPointerCapture(e.PointerId);
                    ResetTiltTargets();
                    EnsureLoop();
                }
                else if (MathF.Abs(dy) > 8f)
                {
                    _gesture = PointerGesture.None;
                    _pointerId = -1;
                    return;
                }
            }

            if (_gesture == PointerGesture.Spin)
            {
                float cardW = _paintedCardW > 1f ? _paintedCardW : MaxCardWidth;
                double angle = _dragStartAngle + dx / cardW * 180.0;
                var now = Root?.Clock?.Now ?? TimeSpan.Zero;
                double dt = (now - _lastMoveTime).TotalSeconds;
                if (dt > 0.0005)
                {
                    double inst = (angle - _lastMoveAngle) / dt;
                    _dragVel = _dragVel * 0.35 + inst * 0.65;
                    _lastMoveAngle = angle;
                    _lastMoveTime = now;
                }
                _flipAngle = angle;
                _flipTarget = angle;
                InvalidateCard();
            }
            return;
        }

        if (e.PointerType != PointerType.Mouse || !Tilt || !IsFullMotion || _dragging)
        {
            return;
        }

        var card = _paintedCardRect;
        if (card.Width <= 1f || !card.Inflate(4f).Contains(local))
        {
            ResetTiltTargets();
            EnsureLoop();
            return;
        }

        double nx = Math.Clamp((local.X - card.X) / card.Width, 0.0, 1.0);
        double ny = Math.Clamp((local.Y - card.Y) / card.Height, 0.0, 1.0);
        _tiltXTarget = (0.5 - ny) * 2.0 * MaxTiltX;
        _tiltYTarget = (nx - 0.5) * 2.0 * MaxTiltY;
        _lightXTarget = nx;
        _lightYTarget = ny;
        _hoverTarget = 1.0;
        EnsureLoop();
    }

    private void HandlePointerUp(PointerEvent e)
    {
        if (e.PointerId != _pointerId || _gesture == PointerGesture.None)
        {
            return;
        }

        var gesture = _gesture;
        _gesture = PointerGesture.None;
        _pointerId = -1;
        _cardSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);

        if (gesture == PointerGesture.Spin)
        {
            EndSpin(throwVelocity: true);
            return;
        }

        TapAt(ToLocal(e));
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (e.PointerId != _pointerId)
        {
            return;
        }

        var gesture = _gesture;
        _gesture = PointerGesture.None;
        _pointerId = -1;
        _cardSurfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        if (gesture == PointerGesture.Spin)
        {
            EndSpin(throwVelocity: false);
        }
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (_gesture == PointerGesture.Spin)
        {
            return;
        }
        ResetTiltTargets();
        EnsureLoop();
    }

    private void EndSpin(bool throwVelocity)
    {
        _dragging = false;
        double vel = throwVelocity ? Math.Clamp(_dragVel, -2400.0, 2400.0) : 0.0;
        double projected = _flipAngle + vel * 0.12;
        _flipTarget = Math.Round(projected / 180.0) * 180.0;
        _flipVel = vel;

        // The landed face holds until focus moves to another field.
        _holdFace = true;
        _holdField = _focused;
        Kick();
        Rebuild();
    }

    private void TapAt(Point stagePoint)
    {
        var matrix = _backVisible ? _backMatrix : _frontMatrix;
        if (_paintedCardW <= 1f || !TryUnproject(matrix, stagePoint, out var lp))
        {
            return;
        }

        var p = new Point(lp.X / _paintedCardW, lp.Y / _paintedCardW);
        Ref<Element>? target = null;
        if (_backVisible)
        {
            if (_activeBrand != CardBrand.Amex && FieldRect(FocusedField.Cvc, out _).Contains(p))
            {
                target = _cvcInputRef;
            }
        }
        else if (FieldRect(FocusedField.Number, out _).Contains(p))
        {
            target = _numberInputRef;
        }
        else if (FieldRect(FocusedField.Name, out _).Contains(p))
        {
            target = _nameInputRef;
        }
        else if (FieldRect(FocusedField.Expiry, out _).Contains(p))
        {
            target = _expiryInputRef;
        }
        else if (_activeBrand == CardBrand.Amex && FieldRect(FocusedField.Cvc, out _).Contains(p))
        {
            target = _cvcInputRef;
        }

        target?.Current?.Focus();
    }

    // =====================================================================================================
    // Measure + paint
    // =====================================================================================================

    private Size MeasureStage(DrawingSurfaceMeasureContext mc)
    {
        float avail = mc.AvailableWidth;
        float cardW;
        if (float.IsPositiveInfinity(avail) || float.IsNaN(avail))
        {
            cardW = MaxCardWidth;
        }
        else if (avail <= 0f)
        {
            cardW = MinCardWidth;
        }
        else
        {
            float fit = avail / StageScaleX;
            cardW = Math.Clamp(fit, MathF.Min(MinCardWidth, fit), MaxCardWidth);
        }

        return new Size(cardW * StageScaleX, cardW / CardAspect + cardW * (StagePadTop + StagePadBottom));
    }

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width < 60f || box.Height < 40f)
        {
            return;
        }

        _textEngine = ctx.TextEngine;
        float cardW = MathF.Min(box.Width / StageScaleX, (box.Height) / (1f / CardAspect + StagePadTop + StagePadBottom));
        float cardH = cardW / CardAspect;
        if (MathF.Abs(cardW - _layoutCardW) > 0.5f || _layouts.Count > 400)
        {
            _layouts.Clear();
            _layoutCardW = cardW;
        }

        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + cardW * StagePadTop + cardH * 0.5f;
        _paintedCardW = cardW;
        _paintedCardRect = new Rect(cx - cardW * 0.5f, cy - cardH * 0.5f, cardW, cardH);

        double flipRad = _flipAngle * Math.PI / 180.0;
        double yaw = _flipAngle + _tiltY;
        double pitch = _tiltX;
        double edge = Math.Abs(Math.Sin(flipRad));
        double lift = cardW * 0.11 * edge;
        double perspective = cardW * 3.4;

        // Contact shadow: narrows with the projected width and softens as the card lifts.
        float projected = cardW * (float)Math.Max(0.06, Math.Abs(Math.Cos(flipRad)));
        float shadowW = projected * 0.9f;
        float shadowH = cardH * 0.45f;
        float lifted = (float)edge;
        var shadowRect = new Rect(
            cx - shadowW * 0.5f + (float)(_tiltY * cardW * 0.002),
            cy + cardH * 0.5f - shadowH,
            shadowW,
            shadowH);
        bool dark = ArcThemeManager.PeekTokens().IsDark;
        dc.DrawBoxShadow(
            new RoundRect(shadowRect, cardW * 0.04f),
            new BoxShadow(0f, cardW * (0.045f + 0.03f * lifted), cardW * (0.06f + 0.04f * lifted), -cardW * 0.01f,
                new Color(0f, 0f, 0f, (dark ? 0.55f : 0.32f) * (1f - 0.35f * lifted))));

        _frontMatrix = FaceMatrix(cardW, cardH, cx, cy, yaw, pitch, lift, perspective);
        _backMatrix = FaceMatrix(cardW, cardH, cx, cy, yaw + 180.0, pitch, lift, perspective);
        _backVisible = Math.Cos(yaw * Math.PI / 180.0) * Math.Cos(pitch * Math.PI / 180.0) < 0.0;

        var bounds = new Rect(0f, 0f, cardW, cardH);
        dc.PushPerspectiveLayer(_backVisible ? _backMatrix : _frontMatrix, new LayerOptions(1f, BlendMode.SrcOver, bounds), backfaceHidden: false);
        PaintFace(dc, cardW, cardH, _backVisible);
        dc.PopLayer();
    }

    private void PaintFace(DrawingContext dc, float w, float h, bool back)
    {
        var shape = new RoundRect(new Rect(0f, 0f, w, h), w * 0.045f);
        var mat = s_materials[(int)_activeBrand];
        var fromMat = s_materials[(int)_fromBrand];
        float inkT = (float)Math.Clamp(_ink, 0.0, 1.0);
        Color ink = ArcSpecialParts.LerpColor(fromMat.Ink, mat.Ink, inkT);
        Color muted = ArcSpecialParts.LerpColor(fromMat.Muted, mat.Muted, inkT);

        dc.Save();
        dc.ClipRoundRect(in shape);

        // Material, with the new one wiping in as a circle growing from the logo corner.
        float wipe = (float)Math.Clamp(_wipe, 0.0, 1.0);
        if (wipe >= 0.999f || _fromBrand == _activeBrand)
        {
            FillMaterial(dc, w, h, mat);
        }
        else
        {
            FillMaterial(dc, w, h, fromMat);
            var origin = back
                ? new Point(Pad * w + w * 0.05f, h - Pad * w)
                : new Point(w * (1f - Pad - 0.05f), w * LogoCY);
            float far = MathF.Max(
                MathF.Max(Distance(origin, new Point(0f, 0f)), Distance(origin, new Point(w, 0f))),
                MathF.Max(Distance(origin, new Point(0f, h)), Distance(origin, new Point(w, h))));
            float radius = far * 1.02f * wipe;
            if (radius > 0.5f)
            {
                var circle = new PathBuilder().AddCircle(origin, radius).ToPath();
                dc.Save();
                dc.ClipPath(circle);
                FillMaterial(dc, w, h, mat);
                dc.Restore();
                dc.StrokePath(circle, new Color(1f, 1f, 1f, 0.22f * (1f - wipe)), new Stroke(w * 0.006f));
            }
        }

        // Soft light that follows the pointer while hovering.
        float hover = (float)Math.Clamp(_hover, 0.0, 1.0);
        if (hover > 0.01f)
        {
            var center = new Point((float)_lightX * w, (float)_lightY * h);
            var brush = new RadialGradientBrush(center, w * 0.75f,
            [
                new GradientStop(0f, new Color(1f, 1f, 1f, 0.20f * hover)),
                new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
            ]);
            dc.FillRect(new Rect(0f, 0f, w, h), new Paint(brush));
        }

        if (back)
        {
            PaintBack(dc, w, h, ink, muted);
        }
        else
        {
            PaintFront(dc, w, h, ink, muted);
        }

        if (_lensOnBack == back)
        {
            PaintLens(dc, w, ink);
        }

        dc.Restore();
        dc.StrokeRoundRect(in shape, ArcSpecialParts.WithAlpha(ink, 0.16f), new Stroke(1f));
    }

    private static void FillMaterial(DrawingContext dc, float w, float h, BrandMaterial m)
    {
        var rect = new Rect(0f, 0f, w, h);
        var linear = new LinearGradientBrush(new Point(0f, 0f), new Point(w, h),
        [
            new GradientStop(0f, m.A),
            new GradientStop(0.55f, m.B),
            new GradientStop(1f, m.C),
        ]);
        dc.FillRect(rect, new Paint(linear));

        var glow = new RadialGradientBrush(new Point(w * 0.82f, h * 0.12f), w * 0.7f,
        [
            new GradientStop(0f, ArcSpecialParts.WithAlpha(m.Glow, 0.35f)),
            new GradientStop(1f, ArcSpecialParts.WithAlpha(m.Glow, 0f)),
        ]);
        dc.FillRect(rect, new Paint(glow));

        if (m.Brushed)
        {
            // Brushed metal: fine horizontal grain.
            float step = MathF.Max(2f, w * 0.008f);
            int i = 0;
            for (float y = 0f; y < h; y += step, i++)
            {
                var c = (i % 3) switch
                {
                    0 => new Color(1f, 1f, 1f, 0.22f),
                    1 => new Color(0f, 0f, 0f, 0.035f),
                    _ => new Color(1f, 1f, 1f, 0.08f),
                };
                dc.FillRect(new Rect(0f, y, w, MathF.Max(0.6f, step * 0.35f)), c);
            }
        }

        // Static sheen across the top-left.
        var sheen = new LinearGradientBrush(new Point(0f, 0f), new Point(w * 0.6f, h),
        [
            new GradientStop(0f, new Color(1f, 1f, 1f, 0.10f)),
            new GradientStop(0.5f, new Color(1f, 1f, 1f, 0f)),
        ]);
        dc.FillRect(rect, new Paint(sheen));
    }

    private void PaintFront(DrawingContext dc, float w, float h, Color ink, Color muted)
    {
        float pad = Pad * w;

        // Issuer, top left.
        DrawText(dc, Issuer, pad, pad * 0.9f, w * 0.047f, CardFont.UiSemibold, ink, maxWidth: w * 0.5f);

        // Network logo, top right: the new one rises and scales in while the old one sinks away.
        float p = (float)_logo;
        if (_fromBrand != _activeBrand && p < 0.6f)
        {
            float q = Math.Clamp(p * 1.8f, 0f, 1f);
            PaintLogo(dc, _fromBrand, w, w * (1f - Pad), w * LogoCY + q * w * 0.03f, 1f - 0.2f * q, 1f - q);
        }
        PaintLogo(dc, _activeBrand, w, w * (1f - Pad), w * LogoCY + (1f - p) * w * 0.05f, 0.55f + 0.45f * p, Math.Clamp(p * 1.5f, 0f, 1f));

        // EMV chip + contactless mark.
        var chip = new Rect(pad, h * 0.30f, w * 0.135f, w * 0.103f);
        PaintChip(dc, chip, w);
        PaintContactless(dc, new Point(chip.Right + w * 0.05f, chip.Y + chip.Height * 0.5f), w, ArcSpecialParts.WithAlpha(ink, 0.75f));

        // American Express prints its four digit code on the front.
        if (_activeBrand == CardBrand.Amex || _cvcSlots[3].Present > 0.01 && _fromBrand == CardBrand.Amex && _ink < 1.0)
        {
            float a = _activeBrand == CardBrand.Amex ? Math.Clamp((float)_ink, 0f, 1f) : 1f - (float)_ink;
            PaintSlotRow(dc, _cvcSlots, w * CidX, w * CidCY, w * CidCell, w * CidFont, ink, muted, a, placeholder: '•', emboss: false);
        }

        // Card number.
        float emboss = ink.R + ink.G + ink.B > 1.5f ? 1f : 0f;
        PaintNumber(dc, w, ink, muted, emboss);

        // Bottom row: cardholder + expiry.
        DrawText(dc, "CARDHOLDER", pad, w * LabelY, w * LabelFont, CardFont.UiSemibold, muted);
        DrawText(dc, "VALID THRU", w * ExpX, w * LabelY, w * LabelFont, CardFont.UiSemibold, muted);

        float shown = (float)Math.Clamp(_nameShown, 0.0, 1.0);
        float valueTop = w * ValueCY;
        if (shown < 0.999f)
        {
            DrawText(dc, NamePlaceholder.ToUpperInvariant(), pad, valueTop, w * ValueFont, CardFont.Ui,
                ArcSpecialParts.WithAlpha(muted, muted.A * (1f - shown)), maxWidth: w * NameMaxWidth, centerY: true);
        }
        if (shown > 0.001f && _nameDisplay.Length > 0)
        {
            DrawText(dc, _nameDisplay, pad, valueTop - (1f - shown) * w * 0.02f, w * ValueFont, CardFont.Ui,
                ArcSpecialParts.WithAlpha(ink, ink.A * shown), maxWidth: w * NameMaxWidth, centerY: true);
        }

        float ex = w * ExpX;
        float cell = w * ExpCell;
        for (int i = 0; i < 4; i++)
        {
            float x = ex + i * cell + (i >= 2 ? w * ExpSlash : 0f);
            PaintSlot(dc, _expSlots[i], x, valueTop, cell, w * ExpFont, ink, muted, 1f, s_expiryPlaceholder[i], emboss: false);
        }
        bool anyExp = _expiryDigits.Length > 0;
        DrawText(dc, "/", ex + 2f * cell + w * ExpSlash * 0.5f, valueTop, w * ExpFont, CardFont.Mono,
            anyExp ? ink : muted, centerX: true, centerY: true);
    }

    private void PaintNumber(DrawingContext dc, float w, Color ink, Color muted, float emboss)
    {
        float left = Pad * w;
        float cy = w * NumCY;
        float cell = w * NumCell;
        float font = w * NumFont;
        foreach (var s in _numSlots)
        {
            if (s.Present <= 0.01)
            {
                continue;
            }
            PaintSlot(dc, s, left + (float)s.X * cell, cy, cell, font, ink, muted, (float)Math.Clamp(s.Present, 0.0, 1.0), '•', emboss > 0.5f);
        }
    }

    private void PaintSlotRow(DrawingContext dc, PrintSlot[] slots, float left, float cy, float cell, float font, Color ink, Color muted, float alpha, char placeholder, bool emboss)
    {
        foreach (var s in slots)
        {
            float present = (float)Math.Clamp(s.Present, 0.0, 1.0) * alpha;
            if (present <= 0.01f)
            {
                continue;
            }
            PaintSlot(dc, s, left + (float)s.X * cell, cy, cell, font, ink, muted, present, placeholder, emboss);
        }
    }

    /// <summary>
    /// One printed character slot: the digit drops in from above with a little give while the placeholder sinks away;
    /// <see cref="PrintSlot.Roll"/> rolls the digit up and out while a mask dot rolls in from below.
    /// </summary>
    private void PaintSlot(DrawingContext dc, PrintSlot s, float x, float cy, float cell, float font, Color ink, Color muted, float present, char placeholder, bool emboss)
    {
        float fill = (float)s.Fill;
        float fill01 = Math.Clamp(fill, 0f, 1f);
        float roll = Math.Clamp((float)s.Roll, 0f, 1f);
        float cx = x + cell * 0.5f;

        float placeholderA = (1f - fill01) * present;
        if (placeholderA > 0.01f)
        {
            float py = cy + fill01 * font * 0.4f;
            if (placeholder == '•')
            {
                dc.FillCircle(new Point(cx, py), font * 0.09f, ArcSpecialParts.WithAlpha(muted, muted.A * placeholderA));
            }
            else
            {
                DrawText(dc, placeholder.ToString(), cx, py, font, CardFont.Mono,
                    ArcSpecialParts.WithAlpha(muted, muted.A * placeholderA), centerX: true, centerY: true);
            }
        }

        float digitA = Math.Clamp(fill * 1.4f, 0f, 1f) * (1f - roll) * present;
        if (digitA > 0.01f)
        {
            float dy = cy - (1f - fill) * font * 0.6f - roll * font * 0.55f;
            string glyph = s.Glyph.ToString();
            if (emboss)
            {
                DrawText(dc, glyph, cx, dy + font * 0.04f, font, CardFont.Mono, new Color(0f, 0f, 0f, 0.35f * digitA), centerX: true, centerY: true);
            }
            DrawText(dc, glyph, cx, dy, font, CardFont.Mono, ArcSpecialParts.WithAlpha(ink, ink.A * digitA), centerX: true, centerY: true);
        }

        float maskA = roll * fill01 * present;
        if (maskA > 0.01f)
        {
            float my = cy + (1f - roll) * font * 0.55f;
            dc.FillCircle(new Point(cx, my), font * 0.1f, ArcSpecialParts.WithAlpha(ink, ink.A * maskA));
        }
    }

    private void PaintBack(DrawingContext dc, float w, float h, Color ink, Color muted)
    {
        float pad = Pad * w;

        // Magnetic stripe.
        dc.FillRect(new Rect(0f, h * 0.09f, w, h * 0.19f), new Color(0.06f, 0.06f, 0.07f, 0.94f));

        // Signature panel with a faint security pattern.
        float panelY = w * BackPanelY;
        float panelH = w * BackPanelH;
        var sig = new Rect(pad, panelY, w * BackSigW, panelH);
        dc.FillRect(sig, new Color(0.93f, 0.92f, 0.89f, 1f));
        dc.Save();
        dc.ClipRect(sig);
        float stripe = MathF.Max(3f, w * 0.012f);
        for (float x = sig.X - sig.Height; x < sig.Right; x += stripe * 2f)
        {
            dc.DrawLine(new Point(x, sig.Bottom), new Point(x + sig.Height, sig.Y), new Color(0.55f, 0.52f, 0.46f, 0.12f), new Stroke(stripe * 0.5f));
        }
        dc.Restore();

        // Security code box.
        var box = new Rect(w * BackCvcX, panelY, w * BackCvcW, panelH);
        dc.FillRoundRect(new RoundRect(box, w * 0.008f), Color.White);
        DrawText(dc, "SECURITY CODE", box.X, panelY - w * 0.035f, w * 0.018f, CardFont.UiSemibold, muted);

        int maxCvc = MaxCvc;
        float cell = w * CvcCell;
        float rowW = maxCvc * cell;
        float left = box.X + (box.Width - rowW) * 0.5f;
        var codeInk = new Color(0.09f, 0.09f, 0.11f, 1f);
        var codeMuted = new Color(0.55f, 0.55f, 0.58f, 1f);
        PaintSlotRow(dc, _cvcSlots, left, panelY + panelH * 0.5f, cell, w * CvcFont, codeInk, codeMuted, 1f, '•', emboss: false);

        DrawText(dc, "Authorized signature. Not valid unless signed.", pad, sig.Bottom + w * 0.018f, w * 0.017f, CardFont.Ui, muted, maxWidth: w * 0.7f);

        // Issuer, bottom left; network mark, bottom right.
        DrawText(dc, Issuer, pad, h - pad * 0.9f, w * 0.042f, CardFont.UiSemibold, ink, maxWidth: w * 0.5f, centerY: true);
        float p = (float)_logo;
        PaintLogo(dc, _activeBrand, w, w * (1f - Pad), h - pad * 0.9f, 0.7f, Math.Clamp(p * 1.5f, 0f, 1f));
    }

    private void PaintLens(DrawingContext dc, float w, Color ink)
    {
        float op = (float)Math.Clamp(_lensOp, 0.0, 1.0);
        if (op <= 0.01f || _lensW <= 0.001)
        {
            return;
        }

        var accent = Accent ?? ArcThemeManager.PeekTokens().Accent;
        Color mixed = ArcSpecialParts.LerpColor(accent, ink, 0.35f);
        var rect = new Rect((float)_lensX * w, (float)_lensY * w, (float)_lensW * w, (float)_lensH * w);
        var rr = new RoundRect(rect, w * 0.022f);

        var glass = new LinearGradientBrush(new Point(rect.X, rect.Y), new Point(rect.X, rect.Bottom),
        [
            new GradientStop(0f, new Color(1f, 1f, 1f, 0.16f * op)),
            new GradientStop(1f, new Color(1f, 1f, 1f, 0.04f * op)),
        ]);
        dc.FillRoundRect(in rr, new Paint(glass));
        dc.FillRoundRect(in rr, ArcSpecialParts.WithAlpha(mixed, 0.08f * op));
        dc.StrokeRoundRect(in rr, ArcSpecialParts.WithAlpha(mixed, 0.9f * op), new Stroke(MathF.Max(1.25f, w * 0.0045f)));
        float r = w * 0.022f;
        dc.DrawLine(
            new Point(rect.X + r, rect.Y + 1.5f),
            new Point(rect.Right - r, rect.Y + 1.5f),
            new Color(1f, 1f, 1f, 0.35f * op),
            new Stroke(1f));
    }

    private static void PaintChip(DrawingContext dc, Rect chip, float w)
    {
        var rr = new RoundRect(chip, w * 0.014f);
        var gold = new LinearGradientBrush(new Point(chip.X, chip.Y), new Point(chip.Right, chip.Bottom),
        [
            new GradientStop(0f, Hex(0xEBD8A0)),
            new GradientStop(0.5f, Hex(0xC9A85C)),
            new GradientStop(1f, Hex(0xE6CF8E)),
        ]);
        dc.FillRoundRect(in rr, new Paint(gold));
        var line = new Color(0.45f, 0.35f, 0.16f, 0.55f);
        var stroke = new Stroke(MathF.Max(0.7f, w * 0.0022f));
        dc.StrokeRoundRect(in rr, line, stroke);
        float x1 = chip.X + chip.Width * 0.33f;
        float x2 = chip.X + chip.Width * 0.67f;
        float y1 = chip.Y + chip.Height * 0.33f;
        float y2 = chip.Y + chip.Height * 0.67f;
        dc.DrawLine(new Point(chip.X, y1), new Point(x1, y1), line, stroke);
        dc.DrawLine(new Point(chip.X, y2), new Point(x1, y2), line, stroke);
        dc.DrawLine(new Point(x2, y1), new Point(chip.Right, y1), line, stroke);
        dc.DrawLine(new Point(x2, y2), new Point(chip.Right, y2), line, stroke);
        dc.StrokeRoundRect(new RoundRect(new Rect(x1, chip.Y + chip.Height * 0.18f, x2 - x1, chip.Height * 0.64f), w * 0.008f), line, stroke);
    }

    private static void PaintContactless(DrawingContext dc, Point center, float w, Color color)
    {
        var stroke = new Stroke(MathF.Max(1f, w * 0.0055f), StrokeCap.Round);
        for (int i = 0; i < 3; i++)
        {
            float r = w * (0.012f + i * 0.011f);
            var arc = new PathBuilder().AddArc(new Point(center.X - w * 0.02f, center.Y), r, r, -0.85f, 1.7f).ToPath();
            dc.StrokePath(arc, color, stroke);
        }
    }

    /// <summary>Network mark right-aligned at <paramref name="right"/>, vertically centred on <paramref name="cy"/>.</summary>
    private void PaintLogo(DrawingContext dc, CardBrand brand, float w, float right, float cy, float scale, float alpha)
    {
        if (brand == CardBrand.Unknown || alpha <= 0.01f || scale <= 0.01f)
        {
            return;
        }

        float lh = w * LogoH;
        float logoW = brand switch
        {
            CardBrand.Visa => MeasureText("VISA", w * 0.072f, CardFont.UiBoldItalic),
            CardBrand.Mastercard => lh * 1.55f,
            CardBrand.Amex => lh * 1.3f,
            _ => MeasureText("DISC", w * 0.036f, CardFont.UiBold) + MeasureText("VER", w * 0.036f, CardFont.UiBold) + w * 0.036f,
        };
        float cx = right - logoW * 0.5f;

        dc.Save();
        var xf = Matrix3x2.CreateTranslation(-cx, -cy) * Matrix3x2.CreateScale(scale) * Matrix3x2.CreateTranslation(cx, cy);
        dc.Transform(in xf);
        float left = right - logoW;
        switch (brand)
        {
            case CardBrand.Visa:
            {
                var c = s_materials[(int)CardBrand.Visa].Ink;
                DrawText(dc, "VISA", left, cy, w * 0.072f, CardFont.UiBoldItalic, ArcSpecialParts.WithAlpha(c, alpha), centerY: true);
                break;
            }
            case CardBrand.Mastercard:
            {
                float r = lh * 0.48f;
                var c1 = new Point(left + r, cy);
                var c2 = new Point(right - r, cy);
                dc.FillCircle(c1, r, new Color(0.92f, 0f, 0.106f, alpha));
                dc.FillCircle(c2, r, new Color(0.969f, 0.62f, 0.106f, alpha));
                dc.Save();
                dc.ClipPath(new PathBuilder().AddCircle(c1, r).ToPath());
                dc.FillCircle(c2, r, new Color(1f, 0.373f, 0f, alpha));
                dc.Restore();
                break;
            }
            case CardBrand.Amex:
            {
                var boxRect = new Rect(left, cy - lh * 0.5f, logoW, lh);
                dc.FillRoundRect(new RoundRect(boxRect, w * 0.006f), new Color(0.12f, 0.44f, 0.76f, alpha));
                DrawText(dc, "AMERICAN", boxRect.X + boxRect.Width * 0.5f, cy - lh * 0.17f, w * 0.0175f, CardFont.UiBold, new Color(1f, 1f, 1f, alpha), centerX: true, centerY: true);
                DrawText(dc, "EXPRESS", boxRect.X + boxRect.Width * 0.5f, cy + lh * 0.17f, w * 0.0175f, CardFont.UiBold, new Color(1f, 1f, 1f, alpha), centerX: true, centerY: true);
                break;
            }
            default:
            {
                var ink = s_materials[(int)CardBrand.Discover].Ink;
                float size = w * 0.036f;
                float a = MeasureText("DISC", size, CardFont.UiBold);
                DrawText(dc, "DISC", left, cy, size, CardFont.UiBold, ArcSpecialParts.WithAlpha(ink, alpha), centerY: true);
                dc.FillCircle(new Point(left + a + size * 0.5f, cy), size * 0.4f, new Color(0.96f, 0.51f, 0.125f, alpha));
                DrawText(dc, "VER", left + a + size, cy, size, CardFont.UiBold, ArcSpecialParts.WithAlpha(ink, alpha), centerY: true);
                break;
            }
        }
        dc.Restore();
    }

    // =====================================================================================================
    // Text (layouts cached per string, size and font; painted with a colour override)
    // =====================================================================================================

    private TextLayout? GetLayout(string text, float size, CardFont font)
    {
        if (_textEngine is not { } engine || string.IsNullOrEmpty(text) || size <= 0.5f)
        {
            return null;
        }

        var key = (text, (int)MathF.Round(size * 8f), font);
        if (_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        bool mono = font == CardFont.Mono;
        var style = new TextStyle
        {
            FontFamilies = mono ? s_monoFonts : s_uiFonts,
            FontSize = size,
            FontWeight = font switch
            {
                CardFont.UiSemibold => FontWeight.SemiBold,
                CardFont.UiBold or CardFont.UiBoldItalic => FontWeight.Bold,
                CardFont.Mono => FontWeight.Medium,
                _ => FontWeight.Medium,
            },
            FontStyle = font == CardFont.UiBoldItalic ? FontStyle.Italic : FontStyle.Normal,
            LetterSpacing = font == CardFont.UiSemibold && text.Length > 1 && text == text.ToUpperInvariant() ? size * 0.08f : 0f,
            Color = Color.Black,
            Features = mono ? s_tabular : null,
        };
        var layout = engine.CreateLayout(text, new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        });
        _layouts[key] = layout;
        return layout;
    }

    private float MeasureText(string text, float size, CardFont font) => GetLayout(text, size, font)?.Width ?? text.Length * size * 0.6f;

    private void DrawText(DrawingContext dc, string text, float x, float y, float size, CardFont font, Color color,
        float maxWidth = float.PositiveInfinity, bool centerX = false, bool centerY = false)
    {
        if (color.A <= 0.004f)
        {
            return;
        }

        var layout = GetLayout(text, size, font);
        if (layout is null)
        {
            return;
        }

        if (layout.Width > maxWidth && maxWidth > 1f)
        {
            float fitted = size * maxWidth / layout.Width;
            layout = GetLayout(text, MathF.Max(size * 0.55f, fitted), font) ?? layout;
        }

        float dx = centerX ? -layout.Width * 0.5f : 0f;
        float dy = centerY ? -layout.Height * 0.5f : 0f;
        layout.Paint(dc, new Point(x + dx, y + dy), new Paint(color));
    }

    // =====================================================================================================
    // Projection
    // =====================================================================================================

    /// <summary>
    /// Row-vector 4x4 homography (for <see cref="DrawingContext.PushPerspectiveLayer"/>) mapping the face plane
    /// <c>(0..w, 0..h)</c> rotated by <paramref name="yawDeg"/> around Y then <paramref name="pitchDeg"/> around X about its
    /// centre, lifted by <paramref name="lift"/> toward the viewer, and projected through a pinhole <paramref name="d"/> px away.
    /// </summary>
    private static Matrix4x4 FaceMatrix(double w, double h, double destX, double destY, double yawDeg, double pitchDeg, double lift, double d)
    {
        double phi = yawDeg * Math.PI / 180.0;
        double theta = pitchDeg * Math.PI / 180.0;
        double cp = Math.Cos(phi), sp = Math.Sin(phi);
        double ct = Math.Cos(theta), st = Math.Sin(theta);
        double cx = w * 0.5, cy = h * 0.5;

        // X = cp*(u-cx); Y = ct*(v-cy) + sp*st*(u-cx); Z = st*(v-cy) - sp*ct*(u-cx) + lift; W = d - Z.
        double xu = cp, x1 = -cp * cx;
        double yu = sp * st, yv = ct, y1 = -yu * cx - yv * cy;
        double wu = sp * ct, wv = -st, w1 = d - lift - wu * cx - wv * cy;

        double sxu = destX * wu + d * xu;
        double sxv = destX * wv;
        double sx1 = destX * w1 + d * x1;
        double syu = destY * wu + d * yu;
        double syv = destY * wv + d * yv;
        double sy1 = destY * w1 + d * y1;
        double k = 1.0 / w1;

        return new Matrix4x4(
            (float)(sxu * k), (float)(syu * k), 0f, (float)(wu * k),
            (float)(sxv * k), (float)(syv * k), 0f, (float)(wv * k),
            0f, 0f, 1f, 0f,
            (float)(sx1 * k), (float)(sy1 * k), 0f, 1f);
    }

    private static bool TryUnproject(in Matrix4x4 m, Point screen, out Point local)
    {
        double a = m.M11, b = m.M12, c = m.M14;
        double d = m.M21, e = m.M22, f = m.M24;
        double g = m.M41, h = m.M42, i = m.M44;
        double det = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
        if (Math.Abs(det) < 1e-12 || !double.IsFinite(det))
        {
            local = default;
            return false;
        }

        // Inverse of the 3x3 (row-vector) homography via the adjugate.
        double i11 = (e * i - f * h) / det, i12 = (c * h - b * i) / det, i13 = (b * f - c * e) / det;
        double i21 = (f * g - d * i) / det, i22 = (a * i - c * g) / det, i23 = (c * d - a * f) / det;
        double i31 = (d * h - e * g) / det, i32 = (b * g - a * h) / det, i33 = (a * e - b * d) / det;

        double sx = screen.X, sy = screen.Y;
        double u = sx * i11 + sy * i21 + i31;
        double v = sx * i12 + sy * i22 + i32;
        double ww = sx * i13 + sy * i23 + i33;
        if (Math.Abs(ww) < 1e-12)
        {
            local = default;
            return false;
        }
        local = new Point((float)(u / ww), (float)(v / ww));
        return true;
    }

    // =====================================================================================================
    // Helpers
    // =====================================================================================================

    /// <summary>Detects Visa, Mastercard, American Express or Discover from the leading digits of a card number.</summary>
    public static CardBrand DetectBrand(string digits)
    {
        if (string.IsNullOrEmpty(digits)) return CardBrand.Unknown;
        if (digits[0] == '4') return CardBrand.Visa;
        if (digits.StartsWith("34", StringComparison.Ordinal) || digits.StartsWith("37", StringComparison.Ordinal)) return CardBrand.Amex;
        if (digits.StartsWith("6011", StringComparison.Ordinal) || digits.StartsWith("65", StringComparison.Ordinal)) return CardBrand.Discover;
        if (digits.Length >= 3 && int.TryParse(digits.AsSpan(0, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int p3) && p3 is >= 644 and <= 649) return CardBrand.Discover;
        if (digits.Length >= 2 && int.TryParse(digits.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture, out int p2) && p2 is >= 51 and <= 55) return CardBrand.Mastercard;
        if (digits.Length >= 4 && int.TryParse(digits.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out int p4) && p4 is >= 2221 and <= 2720) return CardBrand.Mastercard;
        return CardBrand.Unknown;
    }

    /// <summary>Groups card number digits 4 4 4 4, or 4 6 5 for American Express.</summary>
    public static string FormatCardNumber(string digits, CardBrand brand)
    {
        var sb = new StringBuilder(digits.Length + 4);
        bool amex = brand == CardBrand.Amex;
        for (int i = 0; i < digits.Length; i++)
        {
            if (i > 0 && (amex ? i is 4 or 10 : i % 4 == 0))
            {
                sb.Append(' ');
            }
            sb.Append(digits[i]);
        }
        return sb.ToString();
    }

    private static string BrandLabel(CardBrand brand) => brand switch
    {
        CardBrand.Visa => "Visa",
        CardBrand.Mastercard => "Mastercard",
        CardBrand.Amex => "American Express",
        CardBrand.Discover => "Discover",
        _ => "Card",
    };

    private static string BrandKey(CardBrand brand) => brand switch
    {
        CardBrand.Visa => "visa",
        CardBrand.Mastercard => "mastercard",
        CardBrand.Amex => "amex",
        CardBrand.Discover => "discover",
        _ => "unknown",
    };

    private static string FormatExpiry(string digits) =>
        digits.Length <= 2 ? digits : $"{digits[..2]} / {digits[2..]}";

    private static string ExtractDigits(string? input, int max)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var sb = new StringBuilder(Math.Min(input.Length, max));
        for (int i = 0; i < input.Length && sb.Length < max; i++)
        {
            if (char.IsAsciiDigit(input[i])) sb.Append(input[i]);
        }
        return sb.ToString();
    }

    private static int CountDigits(string text, int end)
    {
        int n = 0;
        end = Math.Clamp(end, 0, text.Length);
        for (int i = 0; i < end; i++)
        {
            if (char.IsAsciiDigit(text[i])) n++;
        }
        return n;
    }

    private static int PositionAfterDigits(string formatted, int digitCount)
    {
        if (digitCount <= 0) return 0;
        int n = 0;
        for (int i = 0; i < formatted.Length; i++)
        {
            if (char.IsAsciiDigit(formatted[i]) && ++n == digitCount)
            {
                return i + 1;
            }
        }
        return formatted.Length;
    }

    private static bool PassesLuhn(string digits)
    {
        int sum = 0;
        bool dbl = false;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if (dbl)
            {
                d *= 2;
                if (d > 9) d -= 9;
            }
            sum += d;
            dbl = !dbl;
        }
        return digits.Length > 0 && sum % 10 == 0;
    }

    private static float Distance(Point a, Point b)
    {
        float dx = a.X - b.X;
        float dy = a.Y - b.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static Color Hex(uint rgb) => new(
        ((rgb >> 16) & 0xFF) / 255f,
        ((rgb >> 8) & 0xFF) / 255f,
        (rgb & 0xFF) / 255f,
        1f);

    private static PrintSlot[] CreateSlots(int count)
    {
        var slots = new PrintSlot[count];
        for (int i = 0; i < count; i++)
        {
            slots[i] = new PrintSlot { X = i, XTarget = i };
        }
        return slots;
    }

    /// <summary>Spring state of one printed character: drop-in fill, mask roll, group position and presence.</summary>
    private sealed class PrintSlot
    {
        public char Glyph = '0';
        public double Fill, FillV, FillTarget;
        public double Roll, RollV, RollTarget;
        public double X, XV, XTarget;
        public double Present = 1.0, PresentV, PresentTarget = 1.0;

        public bool Step(double dt)
        {
            bool a = Spring(ref Fill, ref FillV, FillTarget, dt, s_dropSpring, 0.002, 0.01);
            a |= Spring(ref Roll, ref RollV, RollTarget, dt, s_rollSpring, 0.002, 0.01);
            a |= Spring(ref X, ref XV, XTarget, dt, s_morphSpring, 0.002, 0.01);
            a |= Spring(ref Present, ref PresentV, PresentTarget, dt, s_fadeSpring, 0.002, 0.01);
            return a;
        }

        public void Snap()
        {
            Fill = FillTarget; FillV = 0;
            Roll = RollTarget; RollV = 0;
            X = XTarget; XV = 0;
            Present = PresentTarget; PresentV = 0;
        }
    }
}
