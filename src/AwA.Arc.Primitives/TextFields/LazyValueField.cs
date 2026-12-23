using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Built-in editor flavor lazily mounted by <see cref="LazyValueField"/> on activation.</summary>
public enum LazyValueFieldEditKind
{
    /// <summary>Standard single-line text editor.</summary>
    Text,

    /// <summary>Unsigned decimal numeric editor with range validation and numeric keypad metadata.</summary>
    Numeric,

    /// <summary>Signed decimal numeric editor with range validation and signed-numeric keypad metadata.</summary>
    SignedNumeric,

    /// <summary>Integer/digits-only editor with digits keypad metadata.</summary>
    Digits,
}

/// <summary>Context passed to <see cref="LazyValueField.EditorBuilder"/> when rendering a custom editor.</summary>
public sealed class LazyValueFieldEditorContext
{
    internal LazyValueFieldEditorContext(
        string draft,
        string initialValue,
        bool isDirty,
        string? validationError,
        Ref<Element> inputRef,
        Action<string> setDraft,
        Func<bool> commit,
        Action cancel)
    {
        Draft = draft;
        InitialValue = initialValue;
        IsDirty = isDirty;
        ValidationError = validationError;
        InputRef = inputRef;
        SetDraft = setDraft;
        Commit = commit;
        Cancel = cancel;
    }

    /// <summary>Current uncommitted draft text.</summary>
    public string Draft { get; }

    /// <summary>Value snapshot captured when editing began.</summary>
    public string InitialValue { get; }

    /// <summary>True when <see cref="Draft"/> differs from <see cref="InitialValue"/>.</summary>
    public bool IsDirty { get; }

    /// <summary>Validation error message for the current draft, or null when valid.</summary>
    public string? ValidationError { get; }

    /// <summary>True when <see cref="ValidationError"/> is non-empty.</summary>
    public bool IsInvalid => !string.IsNullOrEmpty(ValidationError);

    /// <summary>Element ref attached to the focusable editor input (used for auto-focus and OSK targeting).</summary>
    public Ref<Element> InputRef { get; }

    /// <summary>Updates the draft value and re-runs validation.</summary>
    public Action<string> SetDraft { get; }

    /// <summary>Validates and commits the draft. Returns false if validation fails.</summary>
    public Func<bool> Commit { get; }

    /// <summary>Discards the draft and exits edit mode.</summary>
    public Action Cancel { get; }
}

/// <summary>
/// Imperative controller for <see cref="LazyValueField"/> enabling programmatic activation,
/// draft updates, and commit/cancel orchestration from external touch keypads or toolbars.
/// </summary>
public sealed class LazyValueFieldController
{
    private LazyValueField? _field;

    internal void Attach(LazyValueField field) => _field = field;

    internal void Detach(LazyValueField field)
    {
        if (ReferenceEquals(_field, field))
        {
            _field = null;
        }
    }

    /// <summary>Whether the attached field is currently in edit mode.</summary>
    public bool IsEditing => _field?.CurrentIsEditing ?? false;

    /// <summary>Whether the current draft differs from the initial value captured on edit start.</summary>
    public bool IsDirty => _field?.CurrentIsDirty ?? false;

    /// <summary>Whether the current draft has a validation error.</summary>
    public bool IsInvalid => !string.IsNullOrEmpty(_field?.CurrentValidationError);

    /// <summary>Current draft value while editing, or committed value while idle.</summary>
    public string Draft => _field?.CurrentDraft ?? "";

    /// <summary>Current validation error, if any.</summary>
    public string? ValidationError => _field?.CurrentValidationError;

    /// <summary>Mounted editor input element while editing (null while idle).</summary>
    public Element? InputElement => _field?.MountedInputElement;

    /// <summary>Enters edit mode if the field is writable and enabled.</summary>
    public bool BeginEdit(string? initialDraft = null) => _field?.BeginEdit(initialDraft) ?? false;

    /// <summary>Updates the active draft text and re-runs validation.</summary>
    public void SetDraft(string value) => _field?.SetDraft(value);

    /// <summary>Validates and commits the active edit session. Returns false if validation fails.</summary>
    public bool Commit() => _field?.Commit() ?? false;

    /// <summary>Cancels the active edit session and discards uncommitted edits.</summary>
    public void Cancel() => _field?.Cancel();
}

/// <summary>
/// High-density parameter value field with a zero-editor-overhead idle fast path.
/// In idle/read-only state, renders only lightweight text (and optional engineering unit) with no
/// input control tree; lazily mounts the underlying editor only when activated for editing, and
/// exposes explicit lifecycle, dirty/validation state, and external touch keypad integration.
/// </summary>
public sealed partial class LazyValueField : Component
{
    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private ControllableState<bool> _editing => field ??= new();
    private State<string> _draft => field ??= new("");
    private State<string?> _validationError => field ??= new((string?)null);
    private Ref<Element> _inputRef => field ??= new();

    private string _currentCommitted = "";
    private string _initialValue = "";
    private bool _wasEditing;
    private bool _cancelled;
    private LazyValueFieldController? _attachedController;

    /// <summary>Controlled committed value (safe to update at high frequency while idle or editing).</summary>
    public string? Value { get; set; }

    /// <summary>Initial uncontrolled value when <see cref="Value"/> is null.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Invoked when a valid value is committed.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Optional controlled editing state.</summary>
    public bool? IsEditing { get; set; }

    /// <summary>Invoked when editing state changes.</summary>
    public Action<bool>? IsEditingChanged { get; set; }

    /// <summary>Marks the field read-only: renders pure lightweight display text and never mounts an editor.</summary>
    public bool IsReadOnly { get; set; }

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Built-in editor flavor mounted on activation (default <see cref="LazyValueFieldEditKind.Text"/>).</summary>
    public LazyValueFieldEditKind EditKind { get; set; } = LazyValueFieldEditKind.Text;

    /// <summary>Optional accessible label / field title (also surfaced to <see cref="OnScreenKeyboardHost"/>).</summary>
    public string? Label { get; set; }

    /// <summary>Optional engineering unit suffix (e.g. "°C", "bar", "RPM").</summary>
    public string? Unit { get; set; }

    /// <summary>Placeholder shown when empty.</summary>
    public string? Placeholder { get; set; }

    /// <summary>Optional minimum numeric value for built-in validation and keypad range hints.</summary>
    public double? Min { get; set; }

    /// <summary>Optional maximum numeric value for built-in validation and keypad range hints.</summary>
    public double? Max { get; set; }

    /// <summary>Optional custom validator returning null when valid, or an error message when invalid.</summary>
    public Func<string, string?>? Validator { get; set; }

    /// <summary>
    /// Whether blurring the mounted editor commits the draft (default true).
    /// Set to false when driving commit/cancel explicitly via an external touch keypad or action bar.
    /// </summary>
    public bool CommitOnBlur { get; set; } = true;

    /// <summary>Selects all text when the editor mounts and focuses (default true).</summary>
    public bool SelectAllOnEdit { get; set; } = true;

    /// <summary>Displays a subtle accent dot while the draft differs from the initial value (default true).</summary>
    public bool ShowDirtyIndicator { get; set; } = true;

    /// <summary>Visual size scale (default <see cref="ControlSize.Small"/> for dense grids).</summary>
    public ControlSize Size { get; set; } = ControlSize.Small;

    /// <summary>Optional display formatter applied only in idle state.</summary>
    public Func<string, string>? DisplayFormatter { get; set; }

    /// <summary>Optional custom lightweight idle renderer (must avoid mounting editors).</summary>
    public Func<string, Node>? IdleBuilder { get; set; }

    /// <summary>Optional custom editor renderer lazily invoked only while editing.</summary>
    public Func<LazyValueFieldEditorContext, Node>? EditorBuilder { get; set; }

    /// <summary>Optional imperative controller for programmatic edit/commit/cancel.</summary>
    public LazyValueFieldController? Controller { get; set; }

    /// <summary>Fired when an edit session starts, passing the initial value.</summary>
    public Action<string>? EditStarted { get; set; }

    /// <summary>Fired when an edit session commits a valid value.</summary>
    public Action<string>? Committed { get; set; }

    /// <summary>Fired when an edit session is canceled, passing the original value.</summary>
    public Action<string>? Canceled { get; set; }

    /// <summary>Fired when validation state changes during editing.</summary>
    public Action<string, string?>? ValidationChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root node.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal bool CurrentIsEditing => _editing.Value && !IsReadOnly && !Disabled;
    internal bool CurrentIsDirty => CurrentIsEditing && !string.Equals(_draft.Peek(), _initialValue, StringComparison.Ordinal);
    internal string CurrentDraft => CurrentIsEditing ? _draft.Peek() : _currentCommitted;
    internal string? CurrentValidationError => CurrentIsEditing ? _validationError.Peek() : null;
    internal Element? MountedInputElement => CurrentIsEditing ? _inputRef.Current : null;

    /// <summary>Enters edit mode programmatically if writable and enabled.</summary>
    public bool BeginEdit(string? initialDraft = null)
    {
        if (IsReadOnly || Disabled)
        {
            return false;
        }
        if (_editing.Value)
        {
            if (initialDraft is not null)
            {
                SetDraft(initialDraft);
            }
            return true;
        }

        _cancelled = false;
        _initialValue = _currentCommitted;
        string draft = initialDraft ?? _currentCommitted;
        _draft.Value = draft;
        string? error = ValidateDraft(draft);
        _validationError.Value = error;
        _wasEditing = true;
        _editing.Set(true);
        EditStarted?.Invoke(_initialValue);
        return true;
    }

    /// <summary>Updates the draft value while editing and re-evaluates validation.</summary>
    public void SetDraft(string value)
    {
        string next = value ?? "";
        _draft.Value = next;
        string? prevError = _validationError.Peek();
        string? nextError = ValidateDraft(next);
        if (!string.Equals(prevError, nextError, StringComparison.Ordinal))
        {
            _validationError.Value = nextError;
            ValidationChanged?.Invoke(next, nextError);
        }
    }

    /// <summary>Validates and commits the current draft. Returns false if validation fails.</summary>
    public bool Commit()
    {
        if (!_editing.Value)
        {
            return false;
        }

        string next = _draft.Peek();
        string? error = ValidateDraft(next);
        if (!string.IsNullOrEmpty(error))
        {
            if (!string.Equals(_validationError.Peek(), error, StringComparison.Ordinal))
            {
                _validationError.Value = error;
                ValidationChanged?.Invoke(next, error);
            }
            return false;
        }

        _validationError.Value = null;
        _wasEditing = false;
        _editing.Set(false);
        _currentCommitted = next;
        _value.Set(next);
        Committed?.Invoke(next);
        return true;
    }

    /// <summary>Cancels the active edit session and discards any uncommitted draft.</summary>
    public void Cancel()
    {
        if (!_editing.Value)
        {
            return;
        }

        _cancelled = true;
        _validationError.Value = null;
        _wasEditing = false;
        _editing.Set(false);
        Canceled?.Invoke(_initialValue);
    }

    protected override void OnUnmount()
    {
        _attachedController?.Detach(this);
        _attachedController = null;
    }

    protected override Node Build()
    {
        if (!ReferenceEquals(_attachedController, Controller))
        {
            _attachedController?.Detach(this);
            _attachedController = Controller;
            _attachedController?.Attach(this);
        }

        string current = _value.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        _currentCommitted = current;

        bool rawEditing = _editing.Sync(IsEditing.HasValue, IsEditing ?? false, false, IsEditingChanged);
        bool editing = rawEditing && !IsReadOnly && !Disabled;

        // Handle external controlled transition into edit mode (IsEditing flipped false -> true)
        if (editing && !_wasEditing)
        {
            _cancelled = false;
            _initialValue = current;
            _draft.Value = current;
            _validationError.Value = ValidateDraft(current);
            _wasEditing = true;
            EditStarted?.Invoke(_initialValue);
        }
        else if (!editing && _wasEditing)
        {
            _wasEditing = false;
        }

        UseEffect(() =>
        {
            if (editing && _inputRef.Current is { IsAttached: true } inputEl)
            {
                inputEl.Focus(new FocusOptions { SelectText = SelectAllOnEdit });
            }
            return null;
        }, editing, SelectAllOnEdit);

        if (editing)
        {
            return BuildEditNode();
        }

        return BuildIdleNode(current);
    }

    private Node BuildIdleNode(string current)
    {
        bool isEmpty = string.IsNullOrEmpty(current);
        string formatted = isEmpty
            ? (Placeholder ?? "")
            : (DisplayFormatter is not null ? DisplayFormatter(current) : current);

        string heightClass = Size switch
        {
            ControlSize.Large => "min-h-[var(--arc-control-lg)] px-3 text-[15px]",
            ControlSize.Medium => "min-h-[var(--arc-control-md)] px-2.5 text-sm",
            _ => "min-h-[var(--arc-control-sm)] px-2 text-[13px]",
        };

        var children = new NodeList(2);
        if (IdleBuilder is not null)
        {
            children.Add(IdleBuilder(current));
        }
        else
        {
            var text = new UIText(formatted)
            {
                Class = ArcParts.Cn(
                    "min-w-0 truncate tabular-nums",
                    isEmpty ? "text-muted" : "text-foreground"),
            };
            children.Add(text);
        }

        if (!string.IsNullOrEmpty(Unit))
        {
            var unitSpan = new Span(Unit)
            {
                Class = "shrink-0 text-xs text-muted select-none",
            };
            unitSpan.Attributes["data-slot"] = "arc-lazy-value-unit";
            children.Add(unitSpan);
        }

        bool interactive = !IsReadOnly && !Disabled;

        var idle = new Div
        {
            TabIndex = interactive ? 0 : null,
            Children = children,
        };

        if (interactive)
        {
            idle.Attributes["role"] = "button";
            idle.OnClick = _ => BeginEdit();
            idle.OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal)
                    || string.Equals(e.Key, "F2", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    BeginEdit();
                }
            };
        }

        if (!string.IsNullOrEmpty(Label))
        {
            idle.Attributes["aria-label"] = Label;
        }
        idle.Attributes["data-state"] = "idle";
        idle.Attributes["data-readonly"] = IsReadOnly ? "true" : "false";
        idle.Attributes["data-dirty"] = "false";
        if (Disabled)
        {
            idle.Attributes["data-disabled"] = "true";
        }

        string baseClass = interactive
            ? ArcParts.Cn(
                "inline-flex w-full min-w-0 items-center justify-between gap-1.5 rounded-control border border-transparent transition-colors outline-none " +
                "hover:border-border hover:bg-surface-muted/70 focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                heightClass)
            : ArcParts.Cn(
                "inline-flex w-full min-w-0 items-center justify-between gap-1.5 rounded-control border border-transparent",
                heightClass,
                Disabled ? "opacity-50" : null);

        return ArcParts.Style(idle, "arc-lazy-value-field", baseClass, Class, Rest);
    }

    private Node BuildEditNode()
    {
        string draft = _draft.Value;
        string? error = _validationError.Value;
        bool isInvalid = !string.IsNullOrEmpty(error);
        bool isDirty = !string.Equals(draft, _initialValue, StringComparison.Ordinal);

        string heightClass = Size switch
        {
            ControlSize.Large => "h-[var(--arc-control-lg)] px-3 text-[15px]",
            ControlSize.Medium => "h-[var(--arc-control-md)] px-2.5 text-sm",
            _ => "h-[var(--arc-control-sm)] px-2 text-[13px]",
        };

        Node editorNode;
        if (EditorBuilder is not null)
        {
            var ctx = new LazyValueFieldEditorContext(
                draft,
                _initialValue,
                isDirty,
                error,
                _inputRef,
                SetDraft,
                Commit,
                Cancel);
            editorNode = EditorBuilder(ctx);
        }
        else
        {
            var input = new UIInput
            {
                Value = draft,
                Placeholder = Placeholder,
                InputMode = ResolveInputMode(EditKind),
                Ref = _inputRef,
                Class = "h-full min-w-0 flex-1 border-0 bg-transparent tabular-nums text-foreground placeholder:text-muted outline-none",
                OnInput = e => SetDraft(e.Value),
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Enter", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        Commit();
                    }
                    else if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
                    {
                        e.PreventDefault();
                        Cancel();
                    }
                },
                OnSubmit = _ => Commit(),
                OnBlur = _ =>
                {
                    if (CommitOnBlur && !_cancelled)
                    {
                        Commit();
                    }
                },
            };
            input.Attributes["data-slot"] = "arc-lazy-value-input";
            input.Attributes["data-arc-osk-preset"] = ResolveOskPresetToken(EditKind);
            if (Min.HasValue)
            {
                string minStr = Min.Value.ToString("R", CultureInfo.InvariantCulture);
                input.Attributes["aria-valuemin"] = minStr;
                input.Attributes["data-arc-osk-min"] = minStr;
            }
            if (Max.HasValue)
            {
                string maxStr = Max.Value.ToString("R", CultureInfo.InvariantCulture);
                input.Attributes["aria-valuemax"] = maxStr;
                input.Attributes["data-arc-osk-max"] = maxStr;
            }
            if (!string.IsNullOrEmpty(Unit))
            {
                input.Attributes["data-arc-osk-unit"] = Unit;
            }
            if (!string.IsNullOrEmpty(Label))
            {
                input.Attributes["aria-label"] = Label;
                input.Attributes["data-arc-osk-label"] = Label;
            }
            if (isInvalid)
            {
                input.Attributes["aria-invalid"] = "true";
            }
            editorNode = input;
        }

        var rowChildren = new NodeList(3) { editorNode };

        if (ShowDirtyIndicator && isDirty)
        {
            var dot = new Span
            {
                Class = ArcParts.Cn(
                    "size-1.5 shrink-0 rounded-full",
                    isInvalid ? "bg-danger" : "bg-accent"),
            };
            dot.Attributes["data-slot"] = "arc-lazy-value-dirty";
            dot.Attributes["aria-hidden"] = "true";
            rowChildren.Add(dot);
        }

        if (!string.IsNullOrEmpty(Unit))
        {
            var unitSpan = new Span(Unit)
            {
                Class = "shrink-0 text-xs text-muted select-none",
            };
            unitSpan.Attributes["data-slot"] = "arc-lazy-value-unit";
            rowChildren.Add(unitSpan);
        }

        var container = new Div { Children = rowChildren };
        container.Attributes["data-state"] = "editing";
        container.Attributes["data-readonly"] = "false";
        container.Attributes["data-dirty"] = isDirty ? "true" : "false";
        container.Attributes["data-invalid"] = isInvalid ? "true" : "false";
        if (isInvalid)
        {
            container.Attributes["data-validation-error"] = error;
        }

        string editClass = ArcParts.Cn(
            "inline-flex w-full min-w-0 items-center gap-1.5 rounded-control border bg-surface outline-none ring-2",
            isInvalid
                ? "border-danger ring-danger/30"
                : "border-border-strong ring-focus-ring",
            heightClass);

        return ArcParts.Style(container, "arc-lazy-value-field", editClass, Class, Rest);
    }

    private string? ValidateDraft(string draft)
    {
        if (EditKind is LazyValueFieldEditKind.Numeric or LazyValueFieldEditKind.SignedNumeric or LazyValueFieldEditKind.Digits)
        {
            string trimmed = draft.Trim();
            if (trimmed.Length == 0)
            {
                return "Value is required.";
            }

            if (EditKind == LazyValueFieldEditKind.Digits)
            {
                if (!long.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out long digits))
                {
                    return "Enter digits only.";
                }
                if (Min.HasValue && digits < Min.Value)
                {
                    return FormatRangeError(Min, Max, Unit);
                }
                if (Max.HasValue && digits > Max.Value)
                {
                    return FormatRangeError(Min, Max, Unit);
                }
            }
            else
            {
                if (!double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double num) || !double.IsFinite(num))
                {
                    return "Enter a valid number.";
                }
                if (EditKind == LazyValueFieldEditKind.Numeric && num < 0)
                {
                    return "Value must be non-negative.";
                }
                if (Min.HasValue && num < Min.Value)
                {
                    return FormatRangeError(Min, Max, Unit);
                }
                if (Max.HasValue && num > Max.Value)
                {
                    return FormatRangeError(Min, Max, Unit);
                }
            }
        }

        return Validator?.Invoke(draft);
    }

    private static string FormatRangeError(double? min, double? max, string? unit)
    {
        string suffix = string.IsNullOrEmpty(unit) ? "" : " " + unit;
        if (min.HasValue && max.HasValue)
        {
            return FormattableString.Invariant($"Value must be between {min.Value:0.####} and {max.Value:0.####}{suffix}.");
        }
        if (min.HasValue)
        {
            return FormattableString.Invariant($"Value must be >= {min.Value:0.####}{suffix}.");
        }
        if (max.HasValue)
        {
            return FormattableString.Invariant($"Value must be <= {max.Value:0.####}{suffix}.");
        }
        return "Value is out of range.";
    }

    private static string? ResolveInputMode(LazyValueFieldEditKind kind) => kind switch
    {
        LazyValueFieldEditKind.Numeric or LazyValueFieldEditKind.SignedNumeric => "decimal",
        LazyValueFieldEditKind.Digits => "numeric",
        _ => null,
    };

    private static string ResolveOskPresetToken(LazyValueFieldEditKind kind) => kind switch
    {
        LazyValueFieldEditKind.Numeric => "numeric",
        LazyValueFieldEditKind.SignedNumeric => "signed-numeric",
        LazyValueFieldEditKind.Digits => "digits",
        _ => "qwerty",
    };
}
