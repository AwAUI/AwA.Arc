using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special;

/// <summary>The bottom corner that holds an <see cref="ActionMorph"/>'s button; the surface opens upward and away from it.</summary>
public enum ActionMorphCorner
{
    /// <summary>Bottom-right (default): the surface grows up and to the left.</summary>
    End,

    /// <summary>Bottom-left: the surface grows up and to the right.</summary>
    Start,
}

/// <summary>Optional explicit anchor alignment for <see cref="ActionMorph"/>'s expanding surface.</summary>
public enum ActionMorphAnchor
{
    /// <summary>Follows <see cref="ActionMorph.Corner"/> (<see cref="ActionMorphCorner.End"/> = bottom-right, <see cref="ActionMorphCorner.Start"/> = bottom-left).</summary>
    Auto,

    /// <summary>Pinned to bottom-right; grows upward and leftward.</summary>
    BottomRight,

    /// <summary>Pinned to bottom-left; grows upward and rightward.</summary>
    BottomLeft,

    /// <summary>Pinned to top-right; grows downward and leftward.</summary>
    TopRight,

    /// <summary>Pinned to top-left; grows downward and rightward.</summary>
    TopLeft,

    /// <summary>Centered on the trigger; expands symmetrically in all directions.</summary>
    Center,
}

/// <summary>What an <see cref="ActionMorph"/>'s surface currently shows.</summary>
public enum ActionMorphView
{
    /// <summary>The 56 × 56 round button (plus, or animated checkmark after submit).</summary>
    Button,

    /// <summary>The quick-action menu with gliding highlight and shortcut keycaps.</summary>
    Menu,

    /// <summary>The inline composer form of one action.</summary>
    Composer,
}

/// <summary>One quick action row and its inline composer configuration in <see cref="ActionMorph"/>.</summary>
public sealed class ActionMorphAction
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public SvgDocument? Glyph { get; set; }
    public string? Shortcut { get; set; }
    public string? Title { get; set; }
    public string? Placeholder { get; set; }
    public bool IsMultiline { get; set; }
    public string? ChoicesLabel { get; set; }
    public IReadOnlyList<string> Choices { get; set; } = Array.Empty<string>();
    public string? DefaultChoice { get; set; }
    public string SubmitLabel { get; set; } = "Save";
    public string SuccessLabel { get; set; } = "Saved";
    public string? EmptyHint { get; set; }
    public object? Tag { get; set; }

    internal string EffectiveTitle => !string.IsNullOrEmpty(Title) ? Title : Label;
    internal string EffectiveSubmitLabel => !string.IsNullOrEmpty(SubmitLabel) ? SubmitLabel : "Save";
    internal string EffectiveSuccessLabel => !string.IsNullOrEmpty(SuccessLabel) ? SuccessLabel : "Saved";

    internal string? EffectiveDefaultChoice
    {
        get
        {
            if (Choices.Count == 0) return null;
            if (!string.IsNullOrEmpty(DefaultChoice))
            {
                for (int i = 0; i < Choices.Count; i++)
                {
                    if (string.Equals(Choices[i], DefaultChoice, StringComparison.Ordinal))
                    {
                        return DefaultChoice;
                    }
                }
            }
            return Choices[0];
        }
    }

    internal bool Matches(string? symbol) =>
        !string.IsNullOrEmpty(Shortcut)
        && !string.IsNullOrEmpty(symbol)
        && string.Equals(Shortcut.Trim(), symbol.Trim(), StringComparison.OrdinalIgnoreCase);

    public override string ToString() => !string.IsNullOrEmpty(Label) ? Label : Id;
}

/// <summary>Payload emitted when an <see cref="ActionMorph"/> composer submits.</summary>
public sealed record ActionMorphSubmission(ActionMorphAction Action, string Text, string? Choice);

/// <summary>
/// A corner quick-entry button matching official Arc <c>ActionMorph</c> 1:1: a 56 × 56 round button that springs into
/// a 256 px quick-action menu with a gliding highlight and staggered row reveal, reshapes into a 320 px inline composer
/// (preserving per-action drafts, single-line or multiline input, gliding radio choices, async busy spinner, and
/// stiff-spring validation shake), and folds back into the button with a progressive stroke-drawn checkmark.
/// All continuous animations run via <see cref="DrawingSurface"/> + <see cref="Element.SetStyleOverride"/> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class ActionMorph : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly IReadOnlyList<ActionMorphAction> s_defaultActions =
    [
        new ActionMorphAction
        {
            Id = "todo",
            Label = "To-do",
            Description = "Something to finish",
            Glyph = ArcIcons.ListTodo,
            Shortcut = "d",
            Title = "New to-do",
            Placeholder = "What needs to get done?",
            ChoicesLabel = "When",
            Choices = ["Today", "This week", "Someday"],
            DefaultChoice = "Today",
            SubmitLabel = "Add to-do",
            SuccessLabel = "To-do added",
            EmptyHint = "Name the to-do first",
        },
        new ActionMorphAction
        {
            Id = "note",
            Label = "Note",
            Description = "Only you can see it",
            Glyph = ArcIcons.FileText,
            Shortcut = "n",
            Title = "New note",
            Placeholder = "Jot it down",
            IsMultiline = true,
            SubmitLabel = "Save note",
            SuccessLabel = "Note saved",
            EmptyHint = "Nothing to save yet",
        },
        new ActionMorphAction
        {
            Id = "event",
            Label = "Event",
            Description = "Put it on the calendar",
            Glyph = ArcIcons.Calendar,
            Shortcut = "e",
            Title = "New event",
            Placeholder = "What's happening?",
            ChoicesLabel = "Starts",
            Choices = ["9:00 AM", "Noon", "6:30 PM"],
            DefaultChoice = "Noon",
            SubmitLabel = "Add event",
            SuccessLabel = "Event added",
            EmptyHint = "Give the event a name",
        },
    ];

    // Discrete state (mutated ONLY on user actions / async completion, NEVER inside animation frames)
    private readonly State<ActionMorphView> _view = new(ActionMorphView.Button);
    private readonly State<int> _actionIndex = new(0);
    private readonly State<bool> _isSubmitting = new(false);
    private readonly State<bool> _isSuccess = new(false);
    private readonly State<string?> _successLabel = new((string?)null);
    private readonly State<string?> _errorText = new((string?)null);
    private readonly State<int> _draftTick = new(0);

    // Per-action preserved drafts
    private readonly Dictionary<string, string> _draftTexts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _draftChoices = new(StringComparer.Ordinal);
    private readonly HashSet<string> _needsReset = new(StringComparer.Ordinal);

    // Motion engine & timers
    private readonly ActionMorphAnimator _anim = new();
    private IDisposable? _animTimer;
    private IDisposable? _resetTimer;
    private IDisposable? _clearMessageTimer;
    private TimeSpan? _lastAnimClock;
    private CancellationTokenSource? _submitCts;

    // Element refs for zero-DOM-rebuild imperative updates & DrawingSurface repaints
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _surfacePaintRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _triggerFaceRef = new();
    private readonly Ref<Element> _triggerBtnRef = new();
    private readonly Ref<Element> _triggerGlyphRef = new();
    private readonly Ref<Element> _menuFaceRef = new();
    private readonly Ref<Element> _menuHeaderRef = new();
    private readonly Ref<Element> _menuRowsWrapRef = new();
    private readonly Ref<Element> _menuHighlightRef = new();
    private readonly Ref<Element> _menuCloseRef = new();
    private readonly Ref<Element> _composerFaceRef = new();
    private readonly Ref<Element> _composerHeaderRef = new();
    private readonly Ref<Element> _composerBackRef = new();
    private readonly Ref<Element> _composerCloseRef = new();
    private readonly Ref<Element> _fieldHostRef = new();
    private readonly Ref<Element> _fieldRef = new();
    private readonly Ref<Element> _choicesTrackRef = new();
    private readonly Ref<Element> _choicesThumbRef = new();
    private readonly Ref<Element> _messageRef = new();
    private readonly Ref<Element> _submitBtnRef = new();
    private readonly Ref<Element> _submitLabelRef = new();
    private readonly Ref<Element> _submitBusyRef = new();
    private readonly Ref<Element> _spinnerRef = new();

    private readonly List<Ref<Element>> _menuRowRefs = new();
    private readonly List<Ref<Element>> _menuGlyphRefs = new();
    private readonly List<Ref<Element>> _choiceRefs = new();

    private UIRoot? _subscribedRoot;
    private int _activeMenuRow = -1;
    private int _lastActionIndexForReturn = -1;
    private bool _triggerHovered;
    private bool _triggerPressed;
    private bool _submitHovered;
    private bool _submitPressed;
    private bool _fieldFocused;
    private bool _hasMounted;
    private bool? _lastControlledExpanded;
    private bool _syncingControlledExpanded;
    private bool _pendingFocusMenu;
    private bool _pendingFocusComposer;
    private bool _pendingFocusTrigger;
    private bool _unmounted;
    private int _messageToken;
    private string _displayedMessage = "";
    private ActionMorphAnchor _resolvedAnchor = ActionMorphAnchor.BottomRight;

    /// <summary>The actions shown as menu rows; defaults to a 3-action planner set when null or empty.</summary>
    public IReadOnlyList<ActionMorphAction>? Actions { get; set; }

    /// <summary>The button's accessible name and the menu's title (default <c>"Create"</c>).</summary>
    public string Label { get; set; } = "Create";

    /// <summary>The bottom corner holding the button (<see cref="ActionMorphCorner.End"/> = bottom-right, <see cref="ActionMorphCorner.Start"/> = bottom-left).</summary>
    public ActionMorphCorner Corner { get; set; } = ActionMorphCorner.End;

    /// <summary>Optional explicit anchor alignment overriding <see cref="Corner"/>.</summary>
    public ActionMorphAnchor Anchor { get; set; } = ActionMorphAnchor.Auto;

    /// <summary>Milliseconds the success checkmark stays on the button before returning to <c>+</c> (default 1600 ms).</summary>
    public int ResetAfterMs { get; set; } = 1600;

    /// <summary>Optional <see cref="TimeSpan"/> override for <see cref="ResetAfterMs"/> (mirrors official <c>ResetAfter</c>).</summary>
    public TimeSpan? ResetAfter { get; set; }

    /// <summary>
    /// Optional async save handler. While running, the submit button swaps to a spinner and <see cref="BusyLabel"/>;
    /// throwing keeps the composer open with its draft and displays <see cref="ErrorMessage"/> with a shake.
    /// Going back or collapsing cancels the token.
    /// </summary>
    public Func<ActionMorphSubmission, CancellationToken, Task>? SubmitHandler { get; set; }

    /// <summary>Optional controlled expanded state.</summary>
    public bool? IsExpanded { get; set; }

    /// <summary>Accessible name of the close buttons (default <c>"Close"</c>).</summary>
    public string CloseLabel { get; set; } = "Close";

    /// <summary>Accessible name of the composer's back button (default <c>"Back"</c>).</summary>
    public string BackLabel { get; set; } = "Back";

    /// <summary>Text shown beside the spinner while <see cref="SubmitHandler"/> runs (default <c>"Saving"</c>).</summary>
    public string BusyLabel { get; set; } = "Saving";

    /// <summary>Shown under the field when <see cref="SubmitHandler"/> throws (default <c>"Not saved. Try again."</c>).</summary>
    public string ErrorMessage { get; set; } = "Not saved. Try again.";

    /// <summary>Shown under an empty field on submit when the action specifies no <see cref="ActionMorphAction.EmptyHint"/>.</summary>
    public string EmptyHint { get; set; } = "Write something first";

    /// <summary>Whether clicking outside the expanded surface collapses it (default <c>true</c>).</summary>
    public bool CloseOnOutsideClick { get; set; } = true;

    /// <summary>Optional per-instance motion level override (defaults to theme <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked after a submission is accepted.</summary>
    public Action<ActionMorphSubmission>? OnSubmit { get; set; }

    /// <summary>Invoked whenever the expanded state changes (<c>true</c> on expand, <c>false</c> on collapse).</summary>
    public Action<bool>? OnExpandedChange { get; set; }

    /// <summary>Invoked when the surface expands from the button.</summary>
    public Action? OnExpanded { get; set; }

    /// <summary>Invoked when the surface folds back into the button.</summary>
    public Action? OnCollapsed { get; set; }

    /// <summary>Invoked with this component instance on mount for imperative control.</summary>
    public Action<ActionMorph>? OnReady { get; set; }

    /// <summary>Additional classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current face shown by this control.</summary>
    public ActionMorphView View => _view.Peek();

    /// <summary>Currently open composer action, or null when not in composer view.</summary>
    public ActionMorphAction? CurrentAction
    {
        get
        {
            if (_view.Peek() != ActionMorphView.Composer) return null;
            var actions = EffectiveActions();
            int idx = _actionIndex.Peek();
            return idx >= 0 && idx < actions.Count ? actions[idx] : null;
        }
    }

    /// <summary>Whether an async <see cref="SubmitHandler"/> is currently running.</summary>
    public bool IsSubmitting => _isSubmitting.Peek();

    /// <summary>Whether the button is currently showing the post-submit success checkmark.</summary>
    public bool IsSuccess => _isSuccess.Peek();

    /// <summary>Current animated surface size (exposed internally for fidelity tests).</summary>
    internal Size CurrentSurfaceSize => new((float)_anim.Width, (float)_anim.Height);

    /// <summary>Current animated surface corner radius (exposed internally for fidelity tests).</summary>
    internal double CurrentSurfaceRadius => _anim.Radius;

    /// <summary>Current animated shadow elevation 0..1 (exposed internally for fidelity tests).</summary>
    internal double CurrentShadowElevation => _anim.ShadowElevation;

    /// <summary>Current field shake offset in px (exposed internally for fidelity tests).</summary>
    internal double CurrentShakeX => _anim.ShakeX;

    /// <summary>Current trigger check stroke draw progress 0..1 (exposed internally for fidelity tests).</summary>
    internal double CurrentCheckDrawProgress => _anim.CheckDrawProgress;

    /// <summary>Current entering/exiting face opacity &amp; blur snapshot (exposed internally for fidelity tests).</summary>
    internal (double Opacity, double Blur, double Scale, double OffsetX) FaceSnapshot(ActionMorphView view)
    {
        var f = _anim.FaceFor(view);
        return (f.Opacity, f.Blur, f.Scale, f.OffsetX);
    }

    /// <summary>Expands the button into the quick-action menu.</summary>
    public void Expand()
    {
        if (_view.Peek() == ActionMorphView.Button)
        {
            GoTo(ActionMorphView.Menu, -1, ActionMorphFaceEntry.Scale, ActionMorphTokens.GrowSpring);
        }
    }

    /// <summary>Folds the menu or composer back into the round button (preserving any drafts).</summary>
    public void Collapse()
    {
        if (_view.Peek() != ActionMorphView.Button)
        {
            CancelSubmit();
            GoTo(ActionMorphView.Button, -1, ActionMorphFaceEntry.Scale, ActionMorphTokens.FoldSpring);
        }
    }

    /// <summary>Opens the inline composer for <paramref name="action"/>.</summary>
    public void OpenComposer(ActionMorphAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        var actions = EffectiveActions();
        for (int i = 0; i < actions.Count; i++)
        {
            if (ReferenceEquals(actions[i], action)
                || (!string.IsNullOrEmpty(action.Id) && string.Equals(actions[i].Id, action.Id, StringComparison.Ordinal)))
            {
                OpenComposer(i);
                return;
            }
        }
    }

    /// <summary>Opens the inline composer for the action at <paramref name="index"/>.</summary>
    public void OpenComposer(int index)
    {
        var actions = EffectiveActions();
        if (index < 0 || index >= actions.Count)
        {
            return;
        }
        var currentView = _view.Peek();
        if (currentView == ActionMorphView.Composer && _actionIndex.Peek() == index)
        {
            return;
        }
        CancelSubmit();
        var entry = currentView == ActionMorphView.Button
            ? ActionMorphFaceEntry.Scale
            : ActionMorphFaceEntry.Forward;
        GoTo(ActionMorphView.Composer, index, entry, ActionMorphTokens.GrowSpring);
    }

    /// <summary>Climbs one level: Composer → Menu, Menu → Button.</summary>
    public void Back()
    {
        var view = _view.Peek();
        if (view == ActionMorphView.Composer)
        {
            CancelSubmit();
            GoTo(ActionMorphView.Menu, -1, ActionMorphFaceEntry.Back, ActionMorphTokens.FoldSpring);
        }
        else if (view == ActionMorphView.Menu)
        {
            Collapse();
        }
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        UnsubscribeRootInput();
        CancelSubmit();
        StopAnimTimer();
        _resetTimer?.Dispose();
        _resetTimer = null;
        _clearMessageTimer?.Dispose();
        _clearMessageTimer = null;
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private IReadOnlyList<ActionMorphAction> EffectiveActions() =>
        Actions is { Count: > 0 } custom ? custom : s_defaultActions;

    private TimeSpan EffectiveResetAfter()
    {
        if (ResetAfter is { } span)
        {
            return span > TimeSpan.Zero ? span : TimeSpan.FromMilliseconds(1);
        }
        return TimeSpan.FromMilliseconds(Math.Max(1, ResetAfterMs));
    }

    protected override Node Build()
    {
        var actions = EffectiveActions();
        var tokens = ArcThemeManager.Tokens;
        var palette = ActionMorphTokens.ResolvePalette(tokens);
        var motion = MotionLevel ?? tokens.MotionLevel;

        var view = _view.Value;
        int rawIdx = _actionIndex.Value;
        int clampedIdx = actions.Count > 0 ? Math.Clamp(rawIdx, 0, actions.Count - 1) : 0;
        bool submitting = _isSubmitting.Value;
        bool success = _isSuccess.Value;
        string? successText = _successLabel.Value;
        string? error = _errorText.Value;
        _ = _draftTick.Value;

        var activeAction = actions.Count > 0 ? actions[clampedIdx] : null;
        string activeKey = activeAction is not null ? ActionKey(activeAction, clampedIdx) : "0";

        // Ensure per-row and per-choice ref lists match counts without recreating existing refs
        EnsureRefCount(_menuRowRefs, actions.Count);
        EnsureRefCount(_menuGlyphRefs, actions.Count);
        int choiceCount = activeAction?.Choices.Count ?? 0;
        EnsureRefCount(_choiceRefs, choiceCount);
        _anim.EnsureRowCount(actions.Count);

        // Sync controlled IsExpanded
        if (IsExpanded is { } controlled && (!_lastControlledExpanded.HasValue || _lastControlledExpanded.Value != controlled))
        {
            _lastControlledExpanded = controlled;
            if (!_syncingControlledExpanded && _hasMounted)
            {
                bool currentlyExpanded = view != ActionMorphView.Button;
                if (controlled && !currentlyExpanded)
                {
                    Expand();
                    view = _view.Peek();
                }
                else if (!controlled && currentlyExpanded)
                {
                    Collapse();
                    view = _view.Peek();
                }
            }
        }

        // First-mount initialization
        if (!_hasMounted)
        {
            _hasMounted = true;
            if (IsExpanded == true && view == ActionMorphView.Button)
            {
                _view.Value = ActionMorphView.Menu;
                view = ActionMorphView.Menu;
            }
            var initialTarget = MeasureOrEstimateTargetSize(view, actions, activeAction, tokens);
            _anim.SyncSurfaceTarget(
                initialTarget.Width,
                initialTarget.Height,
                view == ActionMorphView.Button ? ActionMorphTokens.ButtonRadius : ActionMorphTokens.PanelRadius,
                ActionMorphTokens.GrowSpring,
                motion,
                jump: true);
            _anim.SyncSurfaceAppearance(ResolveSurfaceFill(tokens, view, success), view != ActionMorphView.Button, motion, jump: true);
            _anim.TriggerFace.JumpRest(view == ActionMorphView.Button);
            _anim.MenuFace.JumpRest(view == ActionMorphView.Menu);
            _anim.ComposerFace.JumpRest(view == ActionMorphView.Composer);
            if (view == ActionMorphView.Menu && actions.Count > 0)
            {
                _activeMenuRow = 0;
            }
        }

        double maxAllowedW = ResolveMaxFaceWidth();
        double menuWidth = Math.Min(ActionMorphTokens.MenuWidth, maxAllowedW);
        double composerWidth = Math.Min(ActionMorphTokens.ComposerWidth, maxAllowedW);

        // Build all 3 persistent faces (stay mounted for zero-DOM-rebuild crossfades)
        Node triggerFace = BuildTriggerFace(success, successText);
        Node menuFace = BuildMenuFace(actions, menuWidth, tokens, palette);
        Node composerFace = activeAction is not null
            ? BuildComposerFace(activeAction, activeKey, composerWidth, submitting, error, tokens, palette)
            : new Div { Ref = _composerFaceRef, Style = "position:absolute;visibility:hidden;pointer-events:none;" };

        // Paint surface DrawingSurface (ClipToBounds=false so Raised<->Floating shadows never clip)
        var surfacePaint = new DrawingSurface(PaintSurfaceLayer)
        {
            Ref = _surfacePaintRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        surfacePaint.Attributes["aria-hidden"] = "true";

        // Stage holding the 3 faces
        var stage = new Div
        {
            Ref = _stageRef,
            Style = "position:absolute;inset:0;overflow:visible;",
            Children = [triggerFace, menuFace, composerFace],
        };

        string viewName = view switch
        {
            ActionMorphView.Menu => "menu",
            ActionMorphView.Composer => "composer",
            _ => "button",
        };

        var surface = new Div
        {
            Ref = _surfaceRef,
            Style = BuildSurfaceBaseStyle(),
            OnKeyDown = HandleLocalKeyDown,
            Children = [surfacePaint, stage],
        };
        surface.Attributes["data-slot"] = "arc-action-morph-surface";
        surface.Attributes["data-view"] = viewName;

        // Live announcement node (screen-reader polite status)
        var liveStatus = new UIText(success && !string.IsNullOrEmpty(successText) ? successText : "")
        {
            Style = "position:absolute;width:1px;height:1px;opacity:0;overflow:hidden;pointer-events:none;",
        };
        liveStatus.Attributes["aria-live"] = "polite";
        liveStatus.Attributes["data-slot"] = "arc-action-morph-status";

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant(
                $"position:relative;display:inline-block;width:{ActionMorphTokens.ButtonSize:0}px;height:{ActionMorphTokens.ButtonSize:0}px;overflow:visible;"),
            Children = [surface, liveStatus],
        };

        var styled = ArcSpecialParts.Style(root, "arc-action-morph", null, Class, Rest);
        styled.Attributes["data-view"] = viewName;
        styled.Attributes["data-corner"] = Corner == ActionMorphCorner.Start ? "start" : "end";
        styled.Attributes["data-expanded"] = view != ActionMorphView.Button ? "true" : "false";
        styled.Attributes["data-success"] = success ? "true" : "false";
        styled.Attributes["data-submitting"] = submitting ? "true" : "false";

        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            return null;
        });

        UseEffect(() =>
        {
            SyncRootSubscriptions(view != ActionMorphView.Button);
            ResolveEffectiveAnchor(actions, activeAction, tokens);
            SyncTargetGeometryAndAppearance(view, actions, activeAction, tokens, motion, jump: false);
            SyncMenuHighlightPosition(animate: false);
            SyncChoiceThumbPosition(activeAction, activeKey, animate: false);
            ApplyAnimVisuals();
            ApplyPendingFocus();
            return null;
        }, view, clampedIdx, submitting, success, Corner, Anchor, tokens.IsDark, tokens.AccentPreset, motion, actions.Count, choiceCount, error, _draftTick.Value);

        return styled;
    }

    private Node BuildTriggerFace(bool success, string? successText)
    {
        var glyphSurface = new DrawingSurface(PaintTriggerGlyphLayer)
        {
            Ref = _triggerGlyphRef,
            Width = (float)ActionMorphTokens.ButtonSize,
            Height = (float)ActionMorphTokens.ButtonSize,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:{ActionMorphTokens.ButtonSize:0}px;height:{ActionMorphTokens.ButtonSize:0}px;"),
        };
        glyphSurface.Attributes["aria-hidden"] = "true";

        var btn = new UIButton
        {
            Ref = _triggerBtnRef,
            Class = "flex items-center justify-center rounded-pill bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = FormattableString.Invariant(
                $"width:{ActionMorphTokens.ButtonSize:0}px;height:{ActionMorphTokens.ButtonSize:0}px;border:none;background:transparent;"),
            OnClick = _ => Expand(),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _triggerHovered = true;
                    UpdateSurfaceHoverAppearance();
                }
            },
            OnPointerLeave = _ =>
            {
                if (_triggerHovered || _triggerPressed)
                {
                    _triggerHovered = false;
                    _triggerPressed = false;
                    _anim.SetTriggerPressed(false, EffectiveMotionLevel);
                    UpdateSurfaceHoverAppearance();
                }
            },
            OnPointerDown = _ =>
            {
                _triggerPressed = true;
                _anim.SetTriggerPressed(true, EffectiveMotionLevel);
                EnsureAnimRunning();
            },
            OnPointerUp = _ =>
            {
                if (_triggerPressed)
                {
                    _triggerPressed = false;
                    _anim.SetTriggerPressed(false, EffectiveMotionLevel);
                    EnsureAnimRunning();
                }
            },
            Children = [glyphSurface],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = success && !string.IsNullOrEmpty(successText)
            ? $"{Label}. {successText}"
            : Label;
        btn.Attributes["aria-expanded"] = _view.Peek() != ActionMorphView.Button ? "true" : "false";
        btn.Attributes["aria-haspopup"] = "menu";
        btn.Attributes["data-slot"] = "arc-action-morph-trigger";

        var face = new Div
        {
            Ref = _triggerFaceRef,
            Style = BuildFacePositionStyle(ActionMorphTokens.ButtonSize, ActionMorphTokens.ButtonSize),
            Children = [btn],
        };
        face.Attributes["data-face"] = "button";
        return face;
    }

    private Node BuildMenuFace(
        IReadOnlyList<ActionMorphAction> actions,
        double menuWidth,
        ArcDesignTokens tokens,
        ActionMorphPalette palette)
    {
        var closeBtn = BuildIconButton(
            ArcIcons.X,
            CloseLabel,
            "arc-action-morph-close",
            _menuCloseRef,
            palette,
            tokens,
            Collapse);

        var header = new Div
        {
            Ref = _menuHeaderRef,
            Class = "flex items-center justify-between",
            Style = FormattableString.Invariant($"height:{ActionMorphTokens.HeaderHeight:0}px;"),
            Children =
            [
                new UIText(Label)
                {
                    Class = "text-foreground truncate select-none",
                    Style = FormattableString.Invariant(
                        $"padding-left:{ActionMorphTokens.MenuTitlePaddingLeft:0}px;font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:{ActionMorphTokens.LabelLineHeight:0.##}px;"),
                },
                closeBtn,
            ],
        };

        var highlightSurface = new DrawingSurface(PaintMenuHighlightLayer)
        {
            Ref = _menuHighlightRef,
            ClipToBounds = false,
            Class = "pointer-events-none",
            Style = "position:absolute;inset:0;width:100%;height:100%;",
        };
        highlightSurface.Attributes["aria-hidden"] = "true";

        var rows = new NodeList(actions.Count);
        for (int i = 0; i < actions.Count; i++)
        {
            int idx = i;
            var action = actions[i];
            string? shortcut = !string.IsNullOrWhiteSpace(action.Shortcut)
                ? action.Shortcut.Trim().ToUpperInvariant()
                : null;
            bool isActive = _activeMenuRow == idx;

            var glyphWrap = new Div
            {
                Ref = _menuGlyphRefs[i],
                Class = "flex items-center justify-center shrink-0 pointer-events-none",
                Style = FormattableString.Invariant(
                    $"width:{ActionMorphTokens.RowGlyphBox:0}px;height:{ActionMorphTokens.RowGlyphBox:0}px;color:{ArcSpecialParts.CssColor(isActive ? tokens.Foreground : tokens.TextSecondary)};"),
                Children = [StyledGlyph(action.Glyph ?? ArcIcons.Sparkles, ActionMorphTokens.RowGlyphSize)],
            };

            var textChildren = new NodeList(2);
            textChildren.Add(new UIText(action.Label)
            {
                Class = "text-foreground truncate",
                Style = FormattableString.Invariant(
                    $"font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:{ActionMorphTokens.LabelLineHeight:0.##}px;"),
            });
            if (!string.IsNullOrEmpty(action.Description))
            {
                textChildren.Add(new UIText(action.Description)
                {
                    Class = "text-secondary truncate",
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeXS:0.##}px;line-height:{ActionMorphTokens.SmallLineHeight:0.##}px;"),
                });
            }

            var textCol = new Div
            {
                Class = "flex flex-col min-w-0 flex-1 text-left",
                Style = FormattableString.Invariant($"gap:{ActionMorphTokens.RowTextGap:0}px;"),
                Children = textChildren,
            };

            var rowChildren = new NodeList(3);
            rowChildren.Add(glyphWrap);
            rowChildren.Add(textCol);

            if (!string.IsNullOrEmpty(shortcut))
            {
                var keyCap = new Div
                {
                    Class = "flex items-center justify-center shrink-0 select-none",
                    Style = FormattableString.Invariant(
                        $"min-width:{ActionMorphTokens.KeySize:0}px;height:{ActionMorphTokens.KeySize:0}px;padding:0 {ActionMorphTokens.KeyPaddingX:0}px;border-radius:{ActionMorphTokens.KeyRadius:0}px;border:1px solid {ArcSpecialParts.CssColor(tokens.Border)};font-size:{tokens.TypeXS:0.##}px;color:{ArcSpecialParts.CssColor(tokens.TextMuted)};"),
                    Children = [new UIText(shortcut)],
                };
                rowChildren.Add(keyCap);
            }

            var itemBtn = new UIButton
            {
                Ref = _menuRowRefs[i],
                Class = "flex w-full items-center bg-transparent cursor-pointer outline-none select-none",
                Style = FormattableString.Invariant(
                    $"padding:{ActionMorphTokens.RowPaddingY:0}px {ActionMorphTokens.RowPaddingX:0}px;gap:{ActionMorphTokens.RowSpacing:0}px;border-radius:{tokens.RadiusControl:0.##}px;border:none;background:transparent;"),
                OnClick = _ => OpenComposer(idx),
                OnPointerEnter = e =>
                {
                    if (e.PointerType != PointerType.Touch)
                    {
                        SetActiveMenuRow(idx, animate: true);
                    }
                },
                OnFocus = _ => SetActiveMenuRow(idx, animate: true),
                OnKeyDown = e => HandleMenuKeyDown(e, actions),
                Children = rowChildren,
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["role"] = "menuitem";
            itemBtn.Attributes["aria-label"] = action.Label;
            itemBtn.Attributes["data-slot"] = "arc-action-morph-action";
            itemBtn.Attributes["data-action-id"] = action.Id;
            rows.Add(itemBtn);
        }

        var itemsStack = new Div
        {
            Class = "relative flex flex-col",
            Style = FormattableString.Invariant($"gap:{ActionMorphTokens.RowGap:0}px;"),
            Children = rows,
        };

        var rowsContainer = new Div
        {
            Ref = _menuRowsWrapRef,
            Class = "relative",
            OnPointerLeave = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    SetActiveMenuRow(-1, animate: true);
                }
            },
            Children = [highlightSurface, itemsStack],
        };
        rowsContainer.Attributes["role"] = "menu";
        rowsContainer.Attributes["aria-label"] = Label;
        rowsContainer.Attributes["data-slot"] = "arc-action-morph-menu";

        var face = new Div
        {
            Ref = _menuFaceRef,
            Class = "flex flex-col",
            Style = BuildFacePositionStyle(menuWidth, null)
                + FormattableString.Invariant($"padding:{ActionMorphTokens.PanelPadding:0}px;gap:{ActionMorphTokens.RowGap:0}px;"),
            Children = [header, rowsContainer],
        };
        face.Attributes["data-face"] = "menu";
        return face;
    }

    private Node BuildComposerFace(
        ActionMorphAction action,
        string actionKey,
        double composerWidth,
        bool submitting,
        string? error,
        ArcDesignTokens tokens,
        ActionMorphPalette palette)
    {
        string text = _draftTexts.TryGetValue(actionKey, out var existing) ? existing : "";
        string? choice = _draftChoices.TryGetValue(actionKey, out var savedChoice)
            ? savedChoice
            : action.EffectiveDefaultChoice;
        bool invalid = !string.IsNullOrEmpty(error);

        var backBtn = BuildIconButton(
            ArcIcons.ArrowLeft,
            BackLabel,
            "arc-action-morph-back",
            _composerBackRef,
            palette,
            tokens,
            Back);

        var closeBtn = BuildIconButton(
            ArcIcons.X,
            CloseLabel,
            "arc-action-morph-close",
            _composerCloseRef,
            palette,
            tokens,
            Collapse);

        var header = new Div
        {
            Ref = _composerHeaderRef,
            Class = "flex items-center",
            Style = FormattableString.Invariant($"height:{ActionMorphTokens.HeaderHeight:0}px;gap:{ActionMorphTokens.ComposerTitleGap:0}px;"),
            Children =
            [
                backBtn,
                new UIText(action.EffectiveTitle)
                {
                    Class = "flex-1 min-w-0 text-foreground truncate select-none",
                    Style = FormattableString.Invariant(
                        $"padding-left:{ActionMorphTokens.ComposerTitlePaddingLeft:0}px;font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:{ActionMorphTokens.LabelLineHeight:0.##}px;"),
                },
                closeBtn,
            ],
        };

        // Field (single-line Input or multiline TextArea)
        Color fieldBorder = invalid
            ? palette.FieldInvalidStroke
            : _fieldFocused ? tokens.BorderStrong : tokens.BorderSubtle;
        string fieldStyle = FormattableString.Invariant(
            $"width:100%;background:{ArcSpecialParts.CssColor(palette.FieldFill)};border:1px solid {ArcSpecialParts.CssColor(fieldBorder)};border-radius:{tokens.RadiusControl:0.##}px;padding:{ActionMorphTokens.FieldPaddingY:0}px {ActionMorphTokens.FieldPaddingX:0}px;font-size:{tokens.TypeBase:0.##}px;line-height:{ActionMorphTokens.FieldLineHeight:0.##}px;color:{ArcSpecialParts.CssColor(tokens.Foreground)};outline:none;")
            + (action.IsMultiline
                ? FormattableString.Invariant($"height:{ActionMorphTokens.MultilineHeight:0}px;")
                : "");

        ElementNode fieldNode;
        if (action.IsMultiline)
        {
            var area = new UITextArea
            {
                Key = "am-field-multi-" + actionKey,
                Ref = _fieldRef,
                Value = text,
                Placeholder = action.Placeholder ?? "",
                ReadOnly = submitting,
                Class = "w-full placeholder:text-muted",
                Style = fieldStyle,
                OnInput = e => HandleFieldInput(actionKey, e.Value),
                OnFocus = _ => HandleFieldFocusChange(true, tokens, palette),
                OnBlur = _ => HandleFieldFocusChange(false, tokens, palette),
                OnKeyDown = e => HandleFieldKeyDown(e, action, actionKey),
            };
            fieldNode = area;
        }
        else
        {
            var input = new UIInput
            {
                Key = "am-field-single-" + actionKey,
                Ref = _fieldRef,
                Value = text,
                Placeholder = action.Placeholder ?? "",
                ReadOnly = submitting,
                Class = "w-full placeholder:text-muted",
                Style = fieldStyle,
                OnInput = e => HandleFieldInput(actionKey, e.Value),
                OnSubmit = _ => SubmitComposer(action, actionKey),
                OnFocus = _ => HandleFieldFocusChange(true, tokens, palette),
                OnBlur = _ => HandleFieldFocusChange(false, tokens, palette),
                OnKeyDown = e => HandleFieldKeyDown(e, action, actionKey),
            };
            fieldNode = input;
        }
        fieldNode.Attributes["aria-label"] = action.EffectiveTitle;
        fieldNode.Attributes["data-slot"] = "arc-action-morph-input";
        if (invalid)
        {
            fieldNode.Attributes["aria-invalid"] = "true";
            fieldNode.Attributes["data-invalid"] = "true";
        }

        var fieldHost = new Div
        {
            Ref = _fieldHostRef,
            Class = "w-full",
            Children = [fieldNode],
        };

        var bodyChildren = new NodeList(4);
        bodyChildren.Add(header);
        bodyChildren.Add(fieldHost);

        // Optional radio choices group with gliding pill thumb
        if (action.Choices.Count > 0)
        {
            var thumbSurface = new DrawingSurface(PaintChoicesThumbLayer)
            {
                Ref = _choicesThumbRef,
                ClipToBounds = false,
                Class = "pointer-events-none",
                Style = "position:absolute;inset:0;width:100%;height:100%;",
            };
            thumbSurface.Attributes["aria-hidden"] = "true";

            var choiceButtons = new NodeList(action.Choices.Count);
            for (int i = 0; i < action.Choices.Count; i++)
            {
                int optIdx = i;
                string opt = action.Choices[i];
                bool selected = string.Equals(opt, choice, StringComparison.Ordinal);

                var optBtn = new UIButton
                {
                    Ref = _choiceRefs[i],
                    Class = "relative flex flex-1 min-w-0 items-center justify-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring select-none",
                    Style = FormattableString.Invariant(
                        $"height:100%;padding:0 {ActionMorphTokens.ChoicePaddingX:0}px;border:none;background:transparent;font-size:{tokens.TypeXS:0.##}px;font-weight:500;line-height:{ActionMorphTokens.SmallLineHeight:0.##}px;color:{ArcSpecialParts.CssColor(selected ? tokens.Foreground : tokens.TextSecondary)};"),
                    OnClick = _ => SelectChoice(action, actionKey, opt, optIdx),
                    OnKeyDown = e => HandleChoicesKeyDown(e, action, actionKey, optIdx),
                    Children = [new UIText(opt) { Class = "truncate" }],
                };
                optBtn.Attributes["type"] = "button";
                optBtn.Attributes["role"] = "radio";
                optBtn.Attributes["aria-checked"] = selected ? "true" : "false";
                optBtn.Attributes["data-slot"] = "arc-action-morph-choice";
                choiceButtons.Add(optBtn);
            }

            var track = new Div
            {
                Ref = _choicesTrackRef,
                Class = "relative flex items-center w-full rounded-pill",
                Style = FormattableString.Invariant(
                    $"height:{ActionMorphTokens.ChoicesHeight:0}px;padding:{ActionMorphTokens.ChoicesPadding:0}px;background:{ArcSpecialParts.CssColor(palette.ChoicesTrackFill)};"),
                Children =
                [
                    thumbSurface,
                    new Div
                    {
                        Class = "relative flex w-full h-full items-center",
                        Children = choiceButtons,
                    },
                ],
            };
            track.Attributes["role"] = "radiogroup";
            if (!string.IsNullOrEmpty(action.ChoicesLabel))
            {
                track.Attributes["aria-label"] = action.ChoicesLabel;
            }
            track.Attributes["data-slot"] = "arc-action-morph-choices";

            var choicesBlockChildren = new NodeList(2);
            if (!string.IsNullOrEmpty(action.ChoicesLabel))
            {
                choicesBlockChildren.Add(new UIText(action.ChoicesLabel)
                {
                    Class = "text-muted select-none",
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeXS:0.##}px;line-height:{ActionMorphTokens.SmallLineHeight:0.##}px;"),
                });
            }
            choicesBlockChildren.Add(track);

            bodyChildren.Add(new Div
            {
                Class = "flex flex-col",
                Style = FormattableString.Invariant(
                    $"margin:0 {ActionMorphTokens.ChoicesInsetX:0}px;gap:{ActionMorphTokens.ChoicesLabelGap:0}px;"),
                Children = choicesBlockChildren,
            });
        }

        // Footer: error message (left) + pill submit button with Enter glyph / busy spinner swap (right)
        string msgText = error ?? _displayedMessage;
        var messageRow = new Div
        {
            Ref = _messageRef,
            Class = "flex flex-1 min-w-0 items-center",
            Style = FormattableString.Invariant(
                $"gap:{ActionMorphTokens.SmallGlyphGap:0}px;opacity:{_anim.MessageOpacity:0.###};visibility:{(_anim.MessageOpacity > 0.002 ? "visible" : "hidden")};"),
            Children =
            [
                StyledGlyph(ArcIcons.CircleAlert, ActionMorphTokens.SmallGlyphSize, ArcSpecialParts.CssColor(tokens.Danger)),
                new UIText(msgText)
                {
                    Class = "truncate",
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeXS:0.##}px;line-height:{ActionMorphTokens.SmallLineHeight:0.##}px;color:{ArcSpecialParts.CssColor(tokens.Danger)};"),
                },
            ],
        };
        messageRow.Attributes["aria-live"] = "polite";
        messageRow.Attributes["data-slot"] = "arc-action-morph-error";

        // Submit button with swap panel (normal label + CornerDownLeft vs spinner + BusyLabel)
        var labelLayer = new Div
        {
            Ref = _submitLabelRef,
            Class = "flex items-center justify-center whitespace-nowrap",
            Style = FormattableString.Invariant($"gap:{ActionMorphTokens.SmallGlyphGap:0}px;"),
            Children =
            [
                new UIText(action.EffectiveSubmitLabel)
                {
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:{ActionMorphTokens.LabelLineHeight:0.##}px;color:{ArcSpecialParts.CssColor(tokens.AccentForeground)};"),
                },
                StyledGlyph(ArcIcons.CornerDownLeft, ActionMorphTokens.SmallGlyphSize, ArcSpecialParts.CssColor(tokens.AccentForeground)),
            ],
        };

        var spinner = new DrawingSurface(PaintSubmitSpinnerLayer)
        {
            Ref = _spinnerRef,
            Width = (float)ActionMorphTokens.SmallGlyphSize,
            Height = (float)ActionMorphTokens.SmallGlyphSize,
            Class = "block shrink-0 pointer-events-none",
            Style = FormattableString.Invariant(
                $"width:{ActionMorphTokens.SmallGlyphSize:0}px;height:{ActionMorphTokens.SmallGlyphSize:0}px;"),
        };
        spinner.Attributes["aria-hidden"] = "true";

        var busyLayer = new Div
        {
            Ref = _submitBusyRef,
            Class = "flex items-center justify-center whitespace-nowrap pointer-events-none",
            Style = FormattableString.Invariant(
                $"position:absolute;inset:0;gap:{ActionMorphTokens.SmallGlyphGap:0}px;opacity:0;visibility:hidden;"),
            Children =
            [
                spinner,
                new UIText(BusyLabel)
                {
                    Style = FormattableString.Invariant(
                        $"font-size:{tokens.TypeSM:0.##}px;font-weight:500;line-height:{ActionMorphTokens.LabelLineHeight:0.##}px;color:{ArcSpecialParts.CssColor(tokens.AccentForeground)};"),
                },
            ],
        };

        Color submitBg = _submitHovered ? tokens.AccentStrong : tokens.Accent;
        var submitBtn = new UIButton
        {
            Ref = _submitBtnRef,
            Class = "relative inline-flex shrink-0 items-center justify-center rounded-pill cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 select-none",
            Style = FormattableString.Invariant(
                $"height:{ActionMorphTokens.FooterHeight:0}px;padding:0 {ActionMorphTokens.SubmitPaddingX:0}px;border:none;background:{ArcSpecialParts.CssColor(submitBg)};color:{ArcSpecialParts.CssColor(tokens.AccentForeground)};"),
            OnClick = _ => SubmitComposer(action, actionKey),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch)
                {
                    _submitHovered = true;
                    _submitBtnRef.Current?.SetStyleOverride("background-color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().AccentStrong));
                }
            },
            OnPointerLeave = _ =>
            {
                _submitHovered = false;
                _submitPressed = false;
                _submitBtnRef.Current?.SetStyleOverride("background-color", ArcSpecialParts.CssColor(ArcThemeManager.PeekTokens().Accent));
                _anim.SetSubmitPressed(false, EffectiveMotionLevel);
                EnsureAnimRunning();
            },
            OnPointerDown = _ =>
            {
                _submitPressed = true;
                _anim.SetSubmitPressed(true, EffectiveMotionLevel);
                EnsureAnimRunning();
            },
            OnPointerUp = _ =>
            {
                if (_submitPressed)
                {
                    _submitPressed = false;
                    _anim.SetSubmitPressed(false, EffectiveMotionLevel);
                    EnsureAnimRunning();
                }
            },
            Children =
            [
                new Div
                {
                    Class = "relative flex items-center justify-center",
                    Children = [labelLayer, busyLayer],
                },
            ],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = "arc-action-morph-submit";
        submitBtn.Attributes["data-busy"] = submitting ? "true" : "false";

        var footer = new Div
        {
            Class = "flex items-center justify-between",
            Style = FormattableString.Invariant(
                $"height:{ActionMorphTokens.FooterHeight:0}px;padding-left:{ActionMorphTokens.FooterPaddingLeft:0}px;gap:{ActionMorphTokens.ComposerSpacing:0}px;"),
            Children = [messageRow, submitBtn],
        };

        bodyChildren.Add(footer);

        var face = new Div
        {
            Ref = _composerFaceRef,
            Class = "flex flex-col",
            Style = BuildFacePositionStyle(composerWidth, null)
                + FormattableString.Invariant($"padding:{ActionMorphTokens.PanelPadding:0}px;gap:{ActionMorphTokens.ComposerSpacing:0}px;"),
            Children = bodyChildren,
        };
        face.Attributes["role"] = "group";
        face.Attributes["aria-label"] = action.EffectiveTitle;
        face.Attributes["data-face"] = "composer";
        face.Attributes["data-slot"] = "arc-action-morph-composer";
        face.Attributes["data-action-id"] = action.Id;
        return face;
    }

    private static UIButton BuildIconButton(
        SvgDocument glyph,
        string ariaLabel,
        string slot,
        Ref<Element> btnRef,
        ActionMorphPalette palette,
        ArcDesignTokens tokens,
        Action onClick)
    {
        var btn = new UIButton
        {
            Ref = btnRef,
            Class = "flex shrink-0 items-center justify-center rounded-pill bg-transparent cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring select-none",
            Style = FormattableString.Invariant(
                $"width:{ActionMorphTokens.IconButtonSize:0}px;height:{ActionMorphTokens.IconButtonSize:0}px;border:none;background:transparent;color:{ArcSpecialParts.CssColor(tokens.TextSecondary)};"),
            OnClick = _ => onClick(),
            OnPointerEnter = e =>
            {
                if (e.PointerType != PointerType.Touch && btnRef.Current is { } el)
                {
                    var curTokens = ArcThemeManager.PeekTokens();
                    var curPal = ActionMorphTokens.ResolvePalette(curTokens);
                    el.SetStyleOverride("background-color", ArcSpecialParts.CssColor(curPal.IconButtonHoverFill));
                    el.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.Foreground));
                }
            },
            OnPointerLeave = _ =>
            {
                if (btnRef.Current is { } el)
                {
                    var curTokens = ArcThemeManager.PeekTokens();
                    el.SetStyleOverride("background-color", "transparent");
                    el.SetStyleOverride("color", ArcSpecialParts.CssColor(curTokens.TextSecondary));
                }
            },
            Children = [StyledGlyph(glyph, ActionMorphTokens.IconButtonGlyphSize)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    // ────────────────────────── Navigation & State Machine ──────────────────────────

    private void GoTo(ActionMorphView nextView, int actionIndex, ActionMorphFaceEntry entry, SpringSpec spring)
    {
        var prevView = _view.Peek();
        bool wasExpanded = prevView != ActionMorphView.Button;
        bool nextExpanded = nextView != ActionMorphView.Button;
        var actions = EffectiveActions();
        var motion = EffectiveMotionLevel;
        var tokens = ArcThemeManager.PeekTokens();

        if (nextExpanded && _isSuccess.Peek())
        {
            EndSuccess(animate: false);
        }

        if (prevView == ActionMorphView.Composer)
        {
            _lastActionIndexForReturn = _actionIndex.Peek();
        }

        if (nextView == ActionMorphView.Composer && actionIndex >= 0 && actionIndex < actions.Count)
        {
            var action = actions[actionIndex];
            string key = ActionKey(action, actionIndex);
            if (_needsReset.Remove(key))
            {
                _draftTexts.Remove(key);
                _draftChoices[key] = action.EffectiveDefaultChoice;
            }
            else if (!_draftChoices.ContainsKey(key))
            {
                _draftChoices[key] = action.EffectiveDefaultChoice;
            }
            _actionIndex.Value = actionIndex;
            _anim.ResetChoiceThumb();
        }

        _errorText.Value = null;
        _anim.ClearMessage(animate: false, motion);
        _view.Value = nextView;

        var targetAction = nextView == ActionMorphView.Composer
            ? actions[Math.Clamp(_actionIndex.Peek(), 0, Math.Max(0, actions.Count - 1))]
            : null;

        ResolveEffectiveAnchor(actions, targetAction, tokens);
        var targetSize = MeasureOrEstimateTargetSize(nextView, actions, targetAction, tokens);
        double targetRadius = nextView == ActionMorphView.Button
            ? ActionMorphTokens.ButtonRadius
            : ActionMorphTokens.PanelRadius;

        _anim.SyncSurfaceTarget(targetSize.Width, targetSize.Height, targetRadius, spring, motion, jump: false);
        _anim.SyncSurfaceAppearance(ResolveSurfaceFill(tokens, nextView, _isSuccess.Peek()), nextExpanded, motion, jump: false);
        _anim.TransitionView(prevView, nextView, entry, motion, actions.Count);

        if (nextView == ActionMorphView.Menu)
        {
            int preferredRow = prevView == ActionMorphView.Composer && _lastActionIndexForReturn >= 0 && _lastActionIndexForReturn < actions.Count
                ? _lastActionIndexForReturn
                : (actions.Count > 0 ? 0 : -1);
            _activeMenuRow = preferredRow;
            _pendingFocusMenu = true;
            _pendingFocusComposer = false;
            _pendingFocusTrigger = false;
        }
        else if (nextView == ActionMorphView.Composer)
        {
            _pendingFocusComposer = true;
            _pendingFocusMenu = false;
            _pendingFocusTrigger = false;
        }
        else
        {
            _activeMenuRow = -1;
            _anim.HideMenuHighlight(animate: false, motion);
            _pendingFocusTrigger = wasExpanded && FocusIsInside();
            _pendingFocusMenu = false;
            _pendingFocusComposer = false;
        }

        SyncRootSubscriptions(nextExpanded);
        ApplyAnimVisuals();
        EnsureAnimRunning();

        if (nextExpanded != wasExpanded)
        {
            _syncingControlledExpanded = true;
            try
            {
                OnExpandedChange?.Invoke(nextExpanded);
                if (nextExpanded) OnExpanded?.Invoke();
                else OnCollapsed?.Invoke();
            }
            finally
            {
                _syncingControlledExpanded = false;
            }
        }
    }

    private void HandleFieldInput(string actionKey, string value)
    {
        _draftTexts[actionKey] = value;
        if (!string.IsNullOrEmpty(_errorText.Peek()))
        {
            ClearComposerError(animate: true);
        }
        _draftTick.Update(v => v + 1);
    }

    private void HandleFieldFocusChange(bool focused, ArcDesignTokens _, ActionMorphPalette __)
    {
        _fieldFocused = focused;
        if (_fieldRef.Current is { } el)
        {
            var tokens = ArcThemeManager.PeekTokens();
            var pal = ActionMorphTokens.ResolvePalette(tokens);
            bool invalid = !string.IsNullOrEmpty(_errorText.Peek());
            Color border = invalid ? pal.FieldInvalidStroke : focused ? tokens.BorderStrong : tokens.BorderSubtle;
            el.SetStyleOverride("border-color", ArcSpecialParts.CssColor(border));
        }
    }

    private void SelectChoice(ActionMorphAction action, string actionKey, string option, int optIndex)
    {
        string? prev = _draftChoices.TryGetValue(actionKey, out var existing) ? existing : action.EffectiveDefaultChoice;
        if (string.Equals(prev, option, StringComparison.Ordinal))
        {
            return;
        }
        _draftChoices[actionKey] = option;
        _draftTick.Update(v => v + 1);
        SyncChoiceThumbPosition(action, actionKey, animate: true, overrideIndex: optIndex);
        EnsureAnimRunning();
    }

    private void SubmitComposer(ActionMorphAction action, string actionKey)
    {
        if (_isSubmitting.Peek() || _view.Peek() != ActionMorphView.Composer)
        {
            return;
        }

        string raw = _draftTexts.TryGetValue(actionKey, out var t) ? t.Trim() : "";
        if (raw.Length == 0)
        {
            ShowComposerError(!string.IsNullOrEmpty(action.EmptyHint) ? action.EmptyHint : EmptyHint);
            return;
        }

        string? choice = action.Choices.Count > 0
            ? (_draftChoices.TryGetValue(actionKey, out var c) ? c : action.EffectiveDefaultChoice)
            : null;
        var submission = new ActionMorphSubmission(action, raw, choice);

        if (SubmitHandler is { } handler)
        {
            var cts = new CancellationTokenSource();
            _submitCts = cts;
            SetSubmittingState(true);
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            _ = RunSubmitAsync(handler, submission, actionKey, cts, dispatcher);
            return;
        }

        Succeed(actionKey, submission);
    }

    private async Task RunSubmitAsync(
        Func<ActionMorphSubmission, CancellationToken, Task> handler,
        ActionMorphSubmission submission,
        string actionKey,
        CancellationTokenSource cts,
        IDispatcher? dispatcher)
    {
        bool succeeded = false;
        bool cancelled = false;
#pragma warning disable CA1031
        try
        {
            await handler(submission, cts.Token).ConfigureAwait(false);
            succeeded = true;
        }
        catch (OperationCanceledException)
        {
            cancelled = true;
        }
        catch (Exception)
        {
            succeeded = false;
        }
#pragma warning restore CA1031

        void Complete()
        {
            bool isCurrent = ReferenceEquals(_submitCts, cts) && !cts.IsCancellationRequested && !_unmounted;
            if (ReferenceEquals(_submitCts, cts))
            {
                _submitCts = null;
                SetSubmittingState(false);
            }
            cts.Dispose();

            if (!isCurrent || cancelled)
            {
                return;
            }

            if (succeeded)
            {
                Succeed(actionKey, submission);
            }
            else
            {
                ShowComposerError(ErrorMessage);
            }
        }

        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(Complete);
        }
        else
        {
            Complete();
        }
    }

    private void SetSubmittingState(bool busy)
    {
        _isSubmitting.Value = busy;
        _anim.SetSubmitBusy(busy, EffectiveMotionLevel);
        ApplyAnimVisuals();
        EnsureAnimRunning();
    }

    private void CancelSubmit()
    {
        if (_submitCts is not { } cts)
        {
            return;
        }
        _submitCts = null;
        cts.Cancel();
        SetSubmittingState(false);
    }

    private void Succeed(string actionKey, ActionMorphSubmission submission)
    {
        _needsReset.Add(actionKey);
        _draftTexts.Remove(actionKey);
        OnSubmit?.Invoke(submission);

        if (_unmounted || _view.Peek() != ActionMorphView.Composer)
        {
            return;
        }

        var motion = EffectiveMotionLevel;
        _isSuccess.Value = true;
        _successLabel.Value = submission.Action.EffectiveSuccessLabel;
        _anim.SetSuccess(true, animate: true, motion);

        GoTo(ActionMorphView.Button, -1, ActionMorphFaceEntry.Scale, ActionMorphTokens.FoldSpring);

        _resetTimer?.Dispose();
        _resetTimer = Root?.Clock?.Schedule(EffectiveResetAfter(), () =>
        {
            _resetTimer = null;
            if (!_unmounted)
            {
                EndSuccess(animate: true);
            }
        });
    }

    internal void EndSuccess(bool animate)
    {
        _resetTimer?.Dispose();
        _resetTimer = null;
        if (!_isSuccess.Peek())
        {
            return;
        }
        var motion = EffectiveMotionLevel;
        _isSuccess.Value = false;
        _successLabel.Value = null;
        _anim.SetSuccess(false, animate, motion);
        _anim.SyncSurfaceAppearance(
            ResolveSurfaceFill(ArcThemeManager.PeekTokens(), _view.Peek(), false),
            _view.Peek() != ActionMorphView.Button,
            motion,
            jump: !animate);
        ApplyAnimVisuals();
        EnsureAnimRunning();
    }

    private void ShowComposerError(string words)
    {
        _messageToken++;
        _clearMessageTimer?.Dispose();
        _clearMessageTimer = null;
        _displayedMessage = words;
        _errorText.Value = words;
        if (_fieldRef.Current is { } fieldEl)
        {
            var pal = ActionMorphTokens.ResolvePalette(ArcThemeManager.PeekTokens());
            fieldEl.SetStyleOverride("border-color", ArcSpecialParts.CssColor(pal.FieldInvalidStroke));
        }
        _anim.TriggerErrorShakeAndMessage(EffectiveMotionLevel);
        ApplyAnimVisuals();
        EnsureAnimRunning();
    }

    private void ClearComposerError(bool animate)
    {
        int token = ++_messageToken;
        _errorText.Value = null;
        if (_fieldRef.Current is { } fieldEl)
        {
            var tokens = ArcThemeManager.PeekTokens();
            fieldEl.SetStyleOverride("border-color", ArcSpecialParts.CssColor(_fieldFocused ? tokens.BorderStrong : tokens.BorderSubtle));
        }
        var motion = EffectiveMotionLevel;
        _anim.ClearMessage(animate, motion);
        if (!animate || motion == ArcMotionLevel.Off)
        {
            _displayedMessage = "";
            ApplyAnimVisuals();
            return;
        }
        EnsureAnimRunning();
        _clearMessageTimer?.Dispose();
        _clearMessageTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(110), () =>
        {
            if (token == _messageToken && string.IsNullOrEmpty(_errorText.Peek()))
            {
                _displayedMessage = "";
            }
        });
    }

    // ────────────────────────── Keyboard & Outside Click ──────────────────────────

    private void SyncRootSubscriptions(bool expanded)
    {
        var root = Root;
        if (!expanded || root is null)
        {
            UnsubscribeRootInput();
            return;
        }
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        UnsubscribeRootInput();
        _subscribedRoot = root;
        _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        _subscribedRoot.Input.PreviewKeyDown += OnRootPreviewKeyDown;
    }

    private void UnsubscribeRootInput()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot.Input.PreviewKeyDown -= OnRootPreviewKeyDown;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (!CloseOnOutsideClick || _view.Peek() == ActionMorphView.Button)
        {
            return;
        }
        if (IsInsideElement(e.Target, _rootRef.Current))
        {
            return;
        }
        Collapse();
    }

    private void OnRootPreviewKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || _view.Peek() == ActionMorphView.Button)
        {
            return;
        }
        HandleEscapeAndShortcuts(e);
    }

    private void HandleLocalKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented)
        {
            return;
        }
        HandleEscapeAndShortcuts(e);
    }

    private void HandleEscapeAndShortcuts(KeyEvent e)
    {
        var view = _view.Peek();
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && e.Modifiers == KeyModifiers.None)
        {
            if (view == ActionMorphView.Composer)
            {
                e.PreventDefault();
                Back();
                return;
            }
            if (view == ActionMorphView.Menu)
            {
                e.PreventDefault();
                Collapse();
                return;
            }
        }

        if (view == ActionMorphView.Menu
            && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0
            && e.Key is { Length: 1 } keyChar
            && char.IsLetterOrDigit(keyChar[0]))
        {
            var actions = EffectiveActions();
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i].Matches(keyChar))
                {
                    e.PreventDefault();
                    OpenComposer(i);
                    return;
                }
            }
        }
    }

    private void HandleMenuKeyDown(KeyEvent e, IReadOnlyList<ActionMorphAction> actions)
    {
        if (actions.Count == 0 || e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        int focused = -1;
        var currentFocus = Root?.FocusManager.FocusedElement;
        for (int i = 0; i < _menuRowRefs.Count && i < actions.Count; i++)
        {
            if (ReferenceEquals(_menuRowRefs[i].Current, currentFocus))
            {
                focused = i;
                break;
            }
        }
        if (focused < 0) focused = _activeMenuRow;

        int target;
        switch (e.Key)
        {
            case "ArrowDown":
                target = focused < 0 ? 0 : (focused + 1) % actions.Count;
                break;
            case "ArrowUp":
                target = focused < 0 ? actions.Count - 1 : (focused - 1 + actions.Count) % actions.Count;
                break;
            case "Home":
                target = 0;
                break;
            case "End":
                target = actions.Count - 1;
                break;
            default:
                return;
        }

        e.PreventDefault();
        if (target >= 0 && target < _menuRowRefs.Count)
        {
            _menuRowRefs[target].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
            SetActiveMenuRow(target, animate: true);
        }
    }

    private void HandleFieldKeyDown(KeyEvent e, ActionMorphAction action, string actionKey)
    {
        if (!string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            return;
        }
        bool command = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (action.IsMultiline ? command : e.Modifiers == KeyModifiers.None)
        {
            e.PreventDefault();
            SubmitComposer(action, actionKey);
        }
    }

    private void HandleChoicesKeyDown(KeyEvent e, ActionMorphAction action, string actionKey, int currentIdx)
    {
        if (action.Choices.Count == 0 || e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        int step = e.Key switch
        {
            "ArrowLeft" or "ArrowUp" => -1,
            "ArrowRight" or "ArrowDown" => 1,
            _ => 0,
        };
        if (step == 0)
        {
            return;
        }
        e.PreventDefault();
        int next = (currentIdx + step + action.Choices.Count) % action.Choices.Count;
        if (next < _choiceRefs.Count)
        {
            _choiceRefs[next].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard, FocusVisible = true });
        }
        SelectChoice(action, actionKey, action.Choices[next], next);
    }

    private void SetActiveMenuRow(int rowIndex, bool animate)
    {
        if (_activeMenuRow == rowIndex && rowIndex >= 0)
        {
            return;
        }
        int prev = _activeMenuRow;
        _activeMenuRow = rowIndex;

        var tokens = ArcThemeManager.PeekTokens();
        if (prev >= 0 && prev < _menuGlyphRefs.Count && _menuGlyphRefs[prev].Current is { } prevGlyph)
        {
            prevGlyph.SetStyleOverride("color", ArcSpecialParts.CssColor(tokens.TextSecondary));
        }
        if (rowIndex >= 0 && rowIndex < _menuGlyphRefs.Count && _menuGlyphRefs[rowIndex].Current is { } nextGlyph)
        {
            nextGlyph.SetStyleOverride("color", ArcSpecialParts.CssColor(tokens.Foreground));
        }

        if (rowIndex < 0)
        {
            _anim.HideMenuHighlight(animate, EffectiveMotionLevel);
        }
        else
        {
            SyncMenuHighlightPosition(animate);
        }

        InvalidateMenuHighlight();
        EnsureAnimRunning();
    }

    // ────────────────────────── Layout Measurement & Anchor ──────────────────────────

    private void ResolveEffectiveAnchor(
        IReadOnlyList<ActionMorphAction> actions,
        ActionMorphAction? activeAction,
        ArcDesignTokens tokens)
    {
        if (Anchor != ActionMorphAnchor.Auto)
        {
            _resolvedAnchor = Anchor;
            return;
        }

        bool isStart = Corner == ActionMorphCorner.Start;
        bool growUp = true;
        bool growRight = isStart;

        if (_rootRef.Current is { } rootEl && Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            var r = rootEl.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 0 && r.IsFinite && r.Width > 0)
            {
                // Auto viewport safety: only flip away from bottom-corner upward growth when the root
                // is mounted right at the top/left edge (e.g., standalone root in a test host at 0,0).
                if (r.Bottom < 180f && vp.Height - r.Top > r.Bottom)
                {
                    growUp = false;
                }
                if (!isStart && r.Right < ActionMorphTokens.MenuWidth && vp.Width - r.Left > r.Right)
                {
                    growRight = true;
                }
                else if (isStart && vp.Width - r.Left < ActionMorphTokens.MenuWidth && r.Right > vp.Width - r.Left)
                {
                    growRight = false;
                }
            }
        }

        _resolvedAnchor = (growUp, growRight) switch
        {
            (true, false) => ActionMorphAnchor.BottomRight,
            (true, true) => ActionMorphAnchor.BottomLeft,
            (false, false) => ActionMorphAnchor.TopRight,
            (false, true) => ActionMorphAnchor.TopLeft,
        };
    }

    private double ResolveMaxFaceWidth()
    {
        if (Root?.RootElement is { } hostRoot)
        {
            var vp = hostRoot.GetBoundingClientRect();
            if (vp.IsFinite && vp.Width > 0)
            {
                return Math.Max(ActionMorphTokens.ButtonSize, vp.Width - 2.0 * ActionMorphTokens.ViewportMargin);
            }
        }
        return ActionMorphTokens.ComposerWidth;
    }

    private Size MeasureOrEstimateTargetSize(
        ActionMorphView view,
        IReadOnlyList<ActionMorphAction> actions,
        ActionMorphAction? activeAction,
        ArcDesignTokens tokens)
    {
        if (view == ActionMorphView.Button)
        {
            return new Size((float)ActionMorphTokens.ButtonSize, (float)ActionMorphTokens.ButtonSize);
        }

        double maxW = ResolveMaxFaceWidth();
        if (view == ActionMorphView.Menu)
        {
            double w = Math.Min(ActionMorphTokens.MenuWidth, maxW);
            if (_menuFaceRef.Current is { } menuEl)
            {
                var r = menuEl.GetBoundingClientRect();
                if (r.IsFinite && r.Height > 40f)
                {
                    return new Size((float)w, r.Height);
                }
            }
            double h = ActionMorphTokens.PanelPadding * 2.0
                + ActionMorphTokens.HeaderHeight
                + ActionMorphTokens.RowGap;
            for (int i = 0; i < actions.Count; i++)
            {
                if (i > 0) h += ActionMorphTokens.RowGap;
                bool hasDesc = !string.IsNullOrEmpty(actions[i].Description);
                h += ActionMorphTokens.RowPaddingY * 2.0
                    + ActionMorphTokens.LabelLineHeight
                    + (hasDesc ? ActionMorphTokens.RowTextGap + ActionMorphTokens.SmallLineHeight : 0.0);
            }
            return new Size((float)w, (float)h);
        }

        double cw = Math.Min(ActionMorphTokens.ComposerWidth, maxW);
        if (_composerFaceRef.Current is { } compEl)
        {
            var r = compEl.GetBoundingClientRect();
            if (r.IsFinite && r.Height > 80f)
            {
                return new Size((float)cw, r.Height);
            }
        }
        double fieldH = activeAction?.IsMultiline == true
            ? ActionMorphTokens.MultilineHeight
            : ActionMorphTokens.FieldPaddingY * 2.0 + ActionMorphTokens.FieldLineHeight + 2.0;
        double ch = ActionMorphTokens.PanelPadding * 2.0
            + ActionMorphTokens.HeaderHeight
            + ActionMorphTokens.ComposerSpacing
            + fieldH
            + ActionMorphTokens.ComposerSpacing
            + ActionMorphTokens.FooterHeight;
        if (activeAction is { Choices.Count: > 0 })
        {
            ch += ActionMorphTokens.ComposerSpacing + ActionMorphTokens.ChoicesHeight;
            if (!string.IsNullOrEmpty(activeAction.ChoicesLabel))
            {
                ch += ActionMorphTokens.SmallLineHeight + ActionMorphTokens.ChoicesLabelGap;
            }
        }
        return new Size((float)cw, (float)ch);
    }

    private void SyncTargetGeometryAndAppearance(
        ActionMorphView view,
        IReadOnlyList<ActionMorphAction> actions,
        ActionMorphAction? activeAction,
        ArcDesignTokens tokens,
        ArcMotionLevel motion,
        bool jump)
    {
        var target = MeasureOrEstimateTargetSize(view, actions, activeAction, tokens);
        double targetR = view == ActionMorphView.Button ? ActionMorphTokens.ButtonRadius : ActionMorphTokens.PanelRadius;
        _anim.SyncSurfaceTarget(target.Width, target.Height, targetR, _anim.SurfaceSpring, motion, jump);
        _anim.SyncSurfaceAppearance(ResolveSurfaceFill(tokens, view, _isSuccess.Peek()), view != ActionMorphView.Button, motion, jump);
        if (_anim.SurfaceMoving || _anim.FillDuration > 0 || _anim.BorderDuration > 0 || _anim.ShadowDuration > 0)
        {
            EnsureAnimRunning();
        }
    }

    private void SyncMenuHighlightPosition(bool animate)
    {
        if (_activeMenuRow < 0 || _activeMenuRow >= _menuRowRefs.Count)
        {
            return;
        }
        var wrapEl = _menuRowsWrapRef.Current;
        var rowEl = _menuRowRefs[_activeMenuRow].Current;
        if (wrapEl is null || rowEl is null)
        {
            return;
        }
        var wr = wrapEl.GetBoundingClientRect();
        var rr = rowEl.GetBoundingClientRect();
        if (!wr.IsFinite || !rr.IsFinite || rr.Width <= 0 || rr.Height <= 0)
        {
            return;
        }
        // Compensate for row stagger translateY so highlight stays on the row's layout box
        double rowStaggerY = _activeMenuRow < _anim.RowAnims.Count ? _anim.RowAnims[_activeMenuRow].Y : 0.0;
        double rx = rr.X - wr.X;
        double ry = (rr.Y - wr.Y) - rowStaggerY;
        _anim.MoveMenuHighlight(rx, ry, rr.Width, rr.Height, animate, EffectiveMotionLevel);
    }

    private void SyncChoiceThumbPosition(ActionMorphAction? action, string actionKey, bool animate, int? overrideIndex = null)
    {
        if (action is null || action.Choices.Count == 0)
        {
            return;
        }
        int idx = overrideIndex ?? -1;
        if (idx < 0)
        {
            string? selected = _draftChoices.TryGetValue(actionKey, out var c) ? c : action.EffectiveDefaultChoice;
            for (int i = 0; i < action.Choices.Count; i++)
            {
                if (string.Equals(action.Choices[i], selected, StringComparison.Ordinal))
                {
                    idx = i;
                    break;
                }
            }
        }
        if (idx < 0 || idx >= _choiceRefs.Count)
        {
            return;
        }
        var trackEl = _choicesTrackRef.Current;
        var optEl = _choiceRefs[idx].Current;
        if (trackEl is null || optEl is null)
        {
            return;
        }
        var tr = trackEl.GetBoundingClientRect();
        var or = optEl.GetBoundingClientRect();
        if (!tr.IsFinite || !or.IsFinite || or.Width <= 0)
        {
            return;
        }
        _anim.MoveChoiceThumb(or.X - tr.X, or.Width, animate, EffectiveMotionLevel);
    }

    private void ApplyPendingFocus()
    {
        if (_pendingFocusMenu)
        {
            _pendingFocusMenu = false;
            if (_activeMenuRow >= 0 && _activeMenuRow < _menuRowRefs.Count && _menuRowRefs[_activeMenuRow].Current is { } rowEl)
            {
                rowEl.Focus();
            }
            else
            {
                _menuCloseRef.Current?.Focus();
            }
        }
        else if (_pendingFocusComposer)
        {
            _pendingFocusComposer = false;
            _fieldRef.Current?.Focus();
        }
        else if (_pendingFocusTrigger)
        {
            _pendingFocusTrigger = false;
            _triggerBtnRef.Current?.Focus();
        }
    }

    // ────────────────────────── Imperative Animation Loop (Zero DOM Rebuilds) ──────────────────────────

    private void UpdateSurfaceHoverAppearance()
    {
        var tokens = ArcThemeManager.PeekTokens();
        var view = _view.Peek();
        _anim.SyncSurfaceAppearance(ResolveSurfaceFill(tokens, view, _isSuccess.Peek()), view != ActionMorphView.Button, EffectiveMotionLevel, jump: false);
        ApplyAnimVisuals();
        EnsureAnimRunning();
    }

    private Color ResolveSurfaceFill(ArcDesignTokens tokens, ActionMorphView view, bool success)
    {
        if (view != ActionMorphView.Button) return tokens.SurfaceRaised;
        if (success) return tokens.Success;
        return _triggerHovered ? tokens.AccentStrong : tokens.Accent;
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
        ApplyAnimVisuals();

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
        // 1. Surface geometry, anchor position, & press scale
        if (_surfaceRef.Current is { } surfEl)
        {
            surfEl.SetStyleOverride("width", FormattableString.Invariant($"{_anim.Width:0.##}px"));
            surfEl.SetStyleOverride("height", FormattableString.Invariant($"{_anim.Height:0.##}px"));
            ApplyAnchorOverrides(surfEl, _anim.Width, _anim.Height);
            surfEl.SetStyleOverride(
                "transform",
                Math.Abs(_anim.PressScale - 1.0) > 0.0008
                    ? FormattableString.Invariant($"scale({_anim.PressScale:0.####})")
                    : null);
        }

        // 2. Stage clip during active morphing (unclipped at rest & at TransitionElapsed == 0)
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

        // 3. Three persistent face channels (opacity, blur, scale, horizontal slide, corner pin)
        ApplyFaceChannel(_triggerFaceRef.Current, _anim.TriggerFace);
        ApplyFaceChannel(_menuFaceRef.Current, _anim.MenuFace);
        ApplyFaceChannel(_composerFaceRef.Current, _anim.ComposerFace);

        // 4. Menu header & staggered rows
        if (_menuHeaderRef.Current is { } mhEl)
        {
            mhEl.SetStyleOverride("opacity", _anim.MenuHeaderOpacity < 0.999
                ? _anim.MenuHeaderOpacity.ToString("0.###", CultureInfo.InvariantCulture)
                : null);
        }
        for (int i = 0; i < _menuRowRefs.Count && i < _anim.RowAnims.Count; i++)
        {
            if (_menuRowRefs[i].Current is not { } rowEl) continue;
            var ra = _anim.RowAnims[i];
            rowEl.SetStyleOverride("opacity", ra.Opacity < 0.999 ? ra.Opacity.ToString("0.###", CultureInfo.InvariantCulture) : null);
            rowEl.SetStyleOverride("transform", Math.Abs(ra.Y) > 0.05 ? FormattableString.Invariant($"translateY({ra.Y:0.##}px)") : null);
        }

        // 5. Composer header, field shake, error message lift/fade
        if (_composerHeaderRef.Current is { } chEl)
        {
            chEl.SetStyleOverride("opacity", _anim.ComposerHeaderOpacity < 0.999
                ? _anim.ComposerHeaderOpacity.ToString("0.###", CultureInfo.InvariantCulture)
                : null);
        }
        if (_fieldHostRef.Current is { } fhEl)
        {
            fhEl.SetStyleOverride("transform", Math.Abs(_anim.ShakeX) > 0.04
                ? FormattableString.Invariant($"translateX({_anim.ShakeX:0.##}px)")
                : null);
        }
        if (_messageRef.Current is { } msgEl)
        {
            double mo = Math.Clamp(_anim.MessageOpacity, 0.0, 1.0);
            msgEl.SetStyleOverride("opacity", mo.ToString("0.###", CultureInfo.InvariantCulture));
            msgEl.SetStyleOverride("visibility", mo <= 0.002 ? "hidden" : "visible");
            msgEl.SetStyleOverride("transform", Math.Abs(_anim.MessageY) > 0.04
                ? FormattableString.Invariant($"translateY({_anim.MessageY:0.##}px)")
                : null);
        }

        // 6. Submit press scale & busy swap layers
        if (_submitBtnRef.Current is { } sbEl)
        {
            sbEl.SetStyleOverride(
                "transform",
                Math.Abs(_anim.SubmitPressScale - 1.0) > 0.0008
                    ? FormattableString.Invariant($"scale({_anim.SubmitPressScale:0.####})")
                    : null);
        }
        if (_submitLabelRef.Current is { } slEl && _submitBusyRef.Current is { } sbyEl)
        {
            double bOp = Math.Clamp(_anim.SubmitBusyOpacity, 0.0, 1.0);
            double bDrop = Math.Clamp(_anim.SubmitBusyDrop, 0.0, 1.0);
            bool full = EffectiveMotionLevel == ArcMotionLevel.Full;

            double labelOp = Math.Clamp(1.0 - bOp, 0.0, 1.0);
            slEl.SetStyleOverride("opacity", labelOp.ToString("0.###", CultureInfo.InvariantCulture));
            if (full)
            {
                double ly = ActionMorphTokens.SubmitBusyDrop * bDrop;
                double lBlur = ActionMorphTokens.SubmitBusyBlur * bOp;
                slEl.SetStyleOverride("transform", ly > 0.04 ? FormattableString.Invariant($"translateY({ly:0.##}px)") : null);
                slEl.SetStyleOverride("filter", lBlur > 0.05 ? FormattableString.Invariant($"blur({lBlur:0.##}px)") : null);
            }
            else
            {
                slEl.SetStyleOverride("transform", null);
                slEl.SetStyleOverride("filter", null);
            }

            sbyEl.SetStyleOverride("opacity", bOp.ToString("0.###", CultureInfo.InvariantCulture));
            sbyEl.SetStyleOverride("visibility", bOp <= 0.002 ? "hidden" : "visible");
            if (full)
            {
                double by = ActionMorphTokens.SubmitBusyDrop * (1.0 - bDrop);
                double bBlur = ActionMorphTokens.SubmitBusyBlur * (1.0 - bOp);
                sbyEl.SetStyleOverride("transform", by > 0.04 ? FormattableString.Invariant($"translateY({by:0.##}px)") : null);
                sbyEl.SetStyleOverride("filter", bBlur > 0.05 ? FormattableString.Invariant($"blur({bBlur:0.##}px)") : null);
            }
            else
            {
                sbyEl.SetStyleOverride("transform", null);
                sbyEl.SetStyleOverride("filter", null);
            }
        }

        // 7. Repaint DrawingSurfaces (zero DOM rebuilds)
        InvalidateSurfacePaint();
        InvalidateTriggerGlyph();
        InvalidateMenuHighlight();
        InvalidateChoicesThumb();
        if (_anim.IsSubmitBusy || _anim.SubmitBusyOpacity > 0.01)
        {
            InvalidateSpinner();
        }
    }

    private void ApplyFaceChannel(Element? faceEl, ActionMorphFaceAnim f)
    {
        if (faceEl is null) return;

        ApplyFaceAnchorOverrides(faceEl);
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
        bool hasOffset = Math.Abs(f.OffsetX) > 0.05;
        if (hasScale && hasOffset)
        {
            faceEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({f.OffsetX:0.##}px) scale({f.Scale:0.####})"));
        }
        else if (hasScale)
        {
            faceEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({f.Scale:0.####})"));
        }
        else if (hasOffset)
        {
            faceEl.SetStyleOverride("transform", FormattableString.Invariant($"translateX({f.OffsetX:0.##}px)"));
        }
        else
        {
            faceEl.SetStyleOverride("transform", null);
        }

        faceEl.SetStyleOverride("filter", f.Blur > 0.05
            ? FormattableString.Invariant($"blur({f.Blur:0.##}px)")
            : null);
    }

    private string BuildSurfaceBaseStyle()
    {
        string anchorCss = _resolvedAnchor switch
        {
            ActionMorphAnchor.BottomLeft => "left:0;bottom:0;transform-origin:0% 100%;",
            ActionMorphAnchor.TopRight => "right:0;top:0;transform-origin:100% 0%;",
            ActionMorphAnchor.TopLeft => "left:0;top:0;transform-origin:0% 0%;",
            ActionMorphAnchor.Center => "left:50%;top:50%;transform-origin:50% 50%;",
            _ => "right:0;bottom:0;transform-origin:100% 100%;",
        };
        return FormattableString.Invariant(
            $"position:absolute;z-index:20;width:{_anim.Width:0.##}px;height:{_anim.Height:0.##}px;{anchorCss}");
    }

    private string BuildFacePositionStyle(double width, double? height)
    {
        string anchorCss = _resolvedAnchor switch
        {
            ActionMorphAnchor.BottomLeft => "left:0;bottom:0;transform-origin:0% 100%;",
            ActionMorphAnchor.TopRight => "right:0;top:0;transform-origin:100% 0%;",
            ActionMorphAnchor.TopLeft => "left:0;top:0;transform-origin:0% 0%;",
            ActionMorphAnchor.Center => "left:0;top:0;transform-origin:50% 50%;",
            _ => "right:0;bottom:0;transform-origin:100% 100%;",
        };
        string hCss = height.HasValue ? FormattableString.Invariant($"height:{height.Value:0.##}px;") : "";
        return FormattableString.Invariant($"position:absolute;width:{width:0.##}px;{hCss}{anchorCss}");
    }

    private void ApplyAnchorOverrides(Element surfEl, double w, double h)
    {
        switch (_resolvedAnchor)
        {
            case ActionMorphAnchor.BottomLeft:
                surfEl.SetStyleOverride("left", "0px");
                surfEl.SetStyleOverride("right", null);
                surfEl.SetStyleOverride("bottom", "0px");
                surfEl.SetStyleOverride("top", null);
                surfEl.SetStyleOverride("margin-left", null);
                surfEl.SetStyleOverride("margin-top", null);
                surfEl.SetStyleOverride("transform-origin", "0% 100%");
                break;
            case ActionMorphAnchor.TopRight:
                surfEl.SetStyleOverride("right", "0px");
                surfEl.SetStyleOverride("left", null);
                surfEl.SetStyleOverride("top", "0px");
                surfEl.SetStyleOverride("bottom", null);
                surfEl.SetStyleOverride("margin-left", null);
                surfEl.SetStyleOverride("margin-top", null);
                surfEl.SetStyleOverride("transform-origin", "100% 0%");
                break;
            case ActionMorphAnchor.TopLeft:
                surfEl.SetStyleOverride("left", "0px");
                surfEl.SetStyleOverride("right", null);
                surfEl.SetStyleOverride("top", "0px");
                surfEl.SetStyleOverride("bottom", null);
                surfEl.SetStyleOverride("margin-left", null);
                surfEl.SetStyleOverride("margin-top", null);
                surfEl.SetStyleOverride("transform-origin", "0% 0%");
                break;
            case ActionMorphAnchor.Center:
                surfEl.SetStyleOverride("left", FormattableString.Invariant($"{(ActionMorphTokens.ButtonSize - w) * 0.5:0.##}px"));
                surfEl.SetStyleOverride("right", null);
                surfEl.SetStyleOverride("top", FormattableString.Invariant($"{(ActionMorphTokens.ButtonSize - h) * 0.5:0.##}px"));
                surfEl.SetStyleOverride("bottom", null);
                surfEl.SetStyleOverride("margin-left", null);
                surfEl.SetStyleOverride("margin-top", null);
                surfEl.SetStyleOverride("transform-origin", "50% 50%");
                break;
            default: // BottomRight
                surfEl.SetStyleOverride("right", "0px");
                surfEl.SetStyleOverride("left", null);
                surfEl.SetStyleOverride("bottom", "0px");
                surfEl.SetStyleOverride("top", null);
                surfEl.SetStyleOverride("margin-left", null);
                surfEl.SetStyleOverride("margin-top", null);
                surfEl.SetStyleOverride("transform-origin", "100% 100%");
                break;
        }
    }

    private void ApplyFaceAnchorOverrides(Element faceEl)
    {
        switch (_resolvedAnchor)
        {
            case ActionMorphAnchor.BottomLeft:
                faceEl.SetStyleOverride("left", "0px");
                faceEl.SetStyleOverride("right", null);
                faceEl.SetStyleOverride("bottom", "0px");
                faceEl.SetStyleOverride("top", null);
                faceEl.SetStyleOverride("transform-origin", "0% 100%");
                break;
            case ActionMorphAnchor.TopRight:
                faceEl.SetStyleOverride("right", "0px");
                faceEl.SetStyleOverride("left", null);
                faceEl.SetStyleOverride("top", "0px");
                faceEl.SetStyleOverride("bottom", null);
                faceEl.SetStyleOverride("transform-origin", "100% 0%");
                break;
            case ActionMorphAnchor.TopLeft:
                faceEl.SetStyleOverride("left", "0px");
                faceEl.SetStyleOverride("right", null);
                faceEl.SetStyleOverride("top", "0px");
                faceEl.SetStyleOverride("bottom", null);
                faceEl.SetStyleOverride("transform-origin", "0% 0%");
                break;
            case ActionMorphAnchor.Center:
                faceEl.SetStyleOverride("left", "0px");
                faceEl.SetStyleOverride("right", null);
                faceEl.SetStyleOverride("top", "0px");
                faceEl.SetStyleOverride("bottom", null);
                faceEl.SetStyleOverride("transform-origin", "50% 50%");
                break;
            default:
                faceEl.SetStyleOverride("right", "0px");
                faceEl.SetStyleOverride("left", null);
                faceEl.SetStyleOverride("bottom", "0px");
                faceEl.SetStyleOverride("top", null);
                faceEl.SetStyleOverride("transform-origin", "100% 100%");
                break;
        }
    }

    // ────────────────────────── DrawingSurface Callbacks ──────────────────────────

    private void PaintSurfaceLayer(DrawingSurfacePaintContext ctx)
    {
        var rect = ctx.ContentBox;
        if (rect.Width <= 0f || rect.Height <= 0f) return;
        var tokens = ArcThemeManager.PeekTokens();
        Color border = ArcSpecialParts.WithAlpha(tokens.Border, (float)(tokens.Border.A * Math.Clamp(_anim.BorderAlpha, 0.0, 1.0)));
        ActionMorphPainter.PaintSurface(
            ctx.DrawingContext,
            rect,
            (float)_anim.Radius,
            _anim.FillCurrent,
            border,
            (float)_anim.ShadowElevation,
            tokens.IsDark);
    }

    private void PaintTriggerGlyphLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var pal = ActionMorphTokens.ResolvePalette(tokens);
        ActionMorphPainter.PaintTriggerGlyphs(
            ctx.DrawingContext,
            ctx.ContentBox,
            (float)_anim.PlusProgress,
            (float)_anim.CheckProgress,
            (float)_anim.CheckDrawProgress,
            tokens.AccentForeground,
            pal.SuccessGlyph);
    }

    private void PaintMenuHighlightLayer(DrawingSurfacePaintContext ctx)
    {
        if (!_anim.HighlightPlaced || _anim.HighlightOpacity <= 0.002)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        var pal = ActionMorphTokens.ResolvePalette(tokens);
        var rect = new Rect(
            (float)_anim.HighlightX,
            (float)_anim.HighlightY,
            (float)_anim.HighlightW,
            (float)_anim.HighlightH);
        ActionMorphPainter.PaintGlidingHighlight(
            ctx.DrawingContext,
            rect,
            (float)tokens.RadiusControl,
            (float)_anim.HighlightOpacity,
            pal.HighlightFill);
    }

    private void PaintChoicesThumbLayer(DrawingSurfacePaintContext ctx)
    {
        if (!_anim.ChoiceThumbPlaced || _anim.ChoiceThumbW <= 1.0)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        float pad = (float)ActionMorphTokens.ChoicesPadding;
        float h = MathF.Max(0f, ctx.ContentBox.Height - pad * 2f);
        var rect = new Rect((float)_anim.ChoiceThumbX, pad, (float)_anim.ChoiceThumbW, h);
        ActionMorphPainter.PaintChoicesThumb(
            ctx.DrawingContext,
            rect,
            tokens.SurfaceRaised,
            tokens.Border,
            tokens.IsDark);
    }

    private void PaintSubmitSpinnerLayer(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        ActionMorphPainter.PaintSubmitSpinner(
            ctx.DrawingContext,
            ctx.ContentBox,
            _anim.SpinnerAngleRad,
            tokens.AccentForeground);
    }

    private void InvalidateSurfacePaint() => (_surfacePaintRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateTriggerGlyph() => (_triggerGlyphRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateMenuHighlight() => (_menuHighlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateChoicesThumb() => (_choicesThumbRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    private void InvalidateSpinner() => (_spinnerRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ────────────────────────── Helpers ──────────────────────────

    private bool FocusIsInside()
    {
        var focused = Root?.FocusManager.FocusedElement;
        return IsInsideElement(focused, _rootRef.Current);
    }

    private static bool IsInsideElement(Element? target, Element? ancestor)
    {
        if (target is null || ancestor is null) return false;
        for (Element? cur = target; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor)) return true;
        }
        return false;
    }

    private static void EnsureRefCount(List<Ref<Element>> list, int count)
    {
        while (list.Count < count) list.Add(new Ref<Element>());
        while (list.Count > count) list.RemoveAt(list.Count - 1);
    }

    private static AwAUI.UI.Svg StyledGlyph(SvgDocument doc, double sizePx, string? colorCss = null)
    {
        var svg = ArcSpecialParts.Glyph(doc, "shrink-0 pointer-events-none");
        svg.Style = colorCss is not null
            ? FormattableString.Invariant($"width:{sizePx:0.##}px;height:{sizePx:0.##}px;color:{colorCss};")
            : FormattableString.Invariant($"width:{sizePx:0.##}px;height:{sizePx:0.##}px;");
        return svg;
    }

    private static string ActionKey(ActionMorphAction action, int index) =>
        !string.IsNullOrEmpty(action.Id) ? action.Id : index.ToString(CultureInfo.InvariantCulture);
}
