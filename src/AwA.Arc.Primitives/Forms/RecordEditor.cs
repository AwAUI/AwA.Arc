using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Reusable master-detail record editor container with header fields, editable detail lines
/// (insert/delete/duplicate/lookup), live dependency-ordered recalculation &amp; totals summary,
/// status bar, action bar, Create/Edit/View modes, dirty tracking, unsaved-changes confirmation guard,
/// validation error summary with jump-to-first-error, async save lifecycle, custom templates,
/// and reflection-free binding to ordinary objects or <see cref="IDictionary{TKey, TValue}"/>.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Active save CancellationTokenSource is disposed in OnUnmount.")]
public sealed partial class RecordEditor : Component
{
    private readonly ControllableState<RecordEditorMode> _mode = new();
    private readonly State<int> _revision = new(0);
    private readonly State<RecordSaveState> _saveState = new(RecordSaveState.Idle);
    private readonly State<string?> _saveMessage = new((string?)null);
    private readonly State<IReadOnlyList<RecordValidationError>> _errors = new(() => Array.Empty<RecordValidationError>());
    private readonly State<bool> _unsavedPromptOpen = new(false);

    private readonly Dictionary<string, Ref<Element>> _fieldRefs = new(StringComparer.Ordinal);
    private RecordDocument? _lastDocument;
    private RecordDocumentSnapshot? _baseline;
    private RecordEditorMode _lastMode = RecordEditorMode.Edit;
    private bool _lastDirty;
    private Action? _pendingGuardAction;
    private string _pendingGuardLabel = "continue";
    private CancellationTokenSource? _saveCts;
    private long _saveVersion;
    private bool _readyNotified;

    /// <summary>Bound master-detail document (dictionary- or typed-object-backed, zero reflection).</summary>
    public RecordDocument? Document { get; set; }

    /// <summary>Title displayed in the editor header bar.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle or document code shown beside the title.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Header / master field definitions.</summary>
    public IReadOnlyList<RecordFieldDefinition> HeaderFields { get; set; } = Array.Empty<RecordFieldDefinition>();

    /// <summary>Number of grid columns for header fields (1..4, default 2).</summary>
    public int HeaderColumns { get; set; } = 2;

    /// <summary>Detail line column definitions.</summary>
    public IReadOnlyList<RecordDetailColumnDefinition> DetailColumns { get; set; } = Array.Empty<RecordDetailColumnDefinition>();

    /// <summary>Optional summary total definitions.</summary>
    public IReadOnlyList<RecordTotalDefinition> Totals { get; set; } = Array.Empty<RecordTotalDefinition>();

    /// <summary>Optional title for the detail lines section.</summary>
    public string DetailTitle { get; set; } = "Line Items";

    /// <summary>Controlled editor mode (Create, Edit, View).</summary>
    public RecordEditorMode? Mode { get; set; }

    /// <summary>Initial mode when uncontrolled (default Edit).</summary>
    public RecordEditorMode DefaultMode { get; set; } = RecordEditorMode.Edit;

    /// <summary>Callback invoked when editor mode changes.</summary>
    public Action<RecordEditorMode>? ModeChanged { get; set; }

    /// <summary>Shows an Edit / View toggle button in the action bar (default true).</summary>
    public bool AllowModeToggle { get; set; } = true;

    /// <summary>Enables Prev/Next record navigation buttons.</summary>
    public bool CanNavigatePrev { get; set; }

    /// <summary>Enables Next record navigation button.</summary>
    public bool CanNavigateNext { get; set; }

    /// <summary>Shows the Close button in the action bar (default true).</summary>
    public bool ShowCloseButton { get; set; } = true;

    /// <summary>Shows the Detail lines section (default true when columns or template are supplied).</summary>
    public bool ShowDetailSection { get; set; } = true;

    /// <summary>Factory invoked when inserting a new detail line.</summary>
    public Func<IRecordData>? LineFactory { get; set; }

    /// <summary>Cloner invoked when duplicating an existing detail line.</summary>
    public Func<IRecordData, IRecordData>? LineCloner { get; set; }

    /// <summary>Optional dependency-ordered calculation engine run against each line on edit.</summary>
    public CalculatedFieldsEngine? LineCalculations { get; set; }

    /// <summary>Optional dependency-ordered calculation engine run against the header on edit.</summary>
    public CalculatedFieldsEngine? HeaderCalculations { get; set; }

    /// <summary>Optional custom recalculation callback invoked after any header/line mutation.</summary>
    public Action<RecordDocument>? OnRecalculate { get; set; }

    /// <summary>Optional document-level validation callback returning additional errors.</summary>
    public Func<RecordDocument, IReadOnlyList<RecordValidationError>>? ValidateRecord { get; set; }

    /// <summary>Optional guard callback invoked before <see cref="OnSaveAsync"/>; returning false cancels saving.</summary>
    public Func<RecordDocument, CancellationToken, Task<bool>>? OnBeforeSave { get; set; }

    /// <summary>Async save callback invoked on Save.</summary>
    public Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>? OnSaveAsync { get; set; }

    /// <summary>Lifecycle hook invoked after a save completes successfully.</summary>
    public Action<RecordDocument, RecordSaveResult>? OnAfterSave { get; set; }

    /// <summary>Lifecycle hook invoked when dirty state toggles.</summary>
    public Action<bool>? OnDirtyChanged { get; set; }

    /// <summary>Lifecycle hook invoked when a new line is inserted (index, line).</summary>
    public Action<int, IRecordData>? OnLineInserted { get; set; }

    /// <summary>Lifecycle hook invoked when a line is deleted (index, line).</summary>
    public Action<int, IRecordData>? OnLineDeleted { get; set; }

    /// <summary>Lifecycle hook invoked when a line is duplicated (newIndex, copy).</summary>
    public Action<int, IRecordData>? OnLineDuplicated { get; set; }

    /// <summary>Lifecycle hook invoked when a lookup item is chosen for a detail line.</summary>
    public Action<IRecordData, int, string, LookupItem>? OnLineLookupSelected { get; set; }

    /// <summary>Optional callback invoked after Prev navigation passes the unsaved-changes guard.</summary>
    public Action? OnNavigatePrev { get; set; }

    /// <summary>Optional callback invoked after Next navigation passes the unsaved-changes guard.</summary>
    public Action? OnNavigateNext { get; set; }

    /// <summary>Optional callback invoked after Cancel passes the unsaved-changes guard.</summary>
    public Action? OnCancel { get; set; }

    /// <summary>Optional callback invoked after Close passes the unsaved-changes guard.</summary>
    public Action? OnClose { get; set; }

    /// <summary>Optional custom header fields template.</summary>
    public Func<RecordDocument, RecordEditorMode, Node>? HeaderTemplate { get; set; }

    /// <summary>Optional custom detail lines template.</summary>
    public Func<RecordEditorDetailContext, Node>? DetailTemplate { get; set; }

    /// <summary>Optional custom totals summary template.</summary>
    public Func<RecordEditorTotalsContext, Node>? TotalsTemplate { get; set; }

    /// <summary>Optional custom status bar template.</summary>
    public Func<RecordEditorStatusContext, Node>? StatusBarTemplate { get; set; }

    /// <summary>Optional custom action bar template.</summary>
    public Func<RecordEditorActionsContext, Node>? ActionBarTemplate { get; set; }

    /// <summary>Optional callback invoked once mounted and ready.</summary>
    public Action<RecordEditor>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True when header or detail lines differ from the last clean snapshot.</summary>
    public bool IsDirty => Document is { } doc && _baseline is not null && doc.DiffersFrom(_baseline);

    /// <summary>Current async save state.</summary>
    public RecordSaveState SaveState => _saveState.Peek();

    /// <summary>Most recently computed validation errors.</summary>
    public IReadOnlyList<RecordValidationError> Errors => _errors.Peek();

    /// <summary>True while the unsaved-changes confirmation dialog is open.</summary>
    public bool IsUnsavedPromptOpen => _unsavedPromptOpen.Peek();

    /// <summary>Marks the current document state as clean (resets dirty baseline).</summary>
    public void MarkClean()
    {
        if (Document is not { } doc) return;
        _baseline = doc.CaptureSnapshot();
        NotifyDirtyIfChanged(false);
        _revision.Update(r => r + 1);
    }

    /// <summary>Updates a header field value, runs calculations, updates dirty tracking, and refreshes the view.</summary>
    public void SetHeaderValue(string key, object? value)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return;
        EnsureBaseline(doc);
        doc.Header.SetValue(key, value);
        HeaderCalculations?.Recalculate(doc.Header, key);
        OnRecalculate?.Invoke(doc);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        if (_saveState.Peek() == RecordSaveState.Saved) _saveState.Value = RecordSaveState.Idle;
        _revision.Update(r => r + 1);
    }

    /// <summary>Updates a detail line column value, runs line &amp; header calculations, and refreshes the view.</summary>
    public void SetLineValue(int lineIndex, string columnKey, object? value)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return;
        if ((uint)lineIndex >= (uint)doc.Lines.Count) return;
        EnsureBaseline(doc);
        var line = doc.Lines[lineIndex];
        line.SetValue(columnKey, value);
        LineCalculations?.Recalculate(line, columnKey);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        if (_saveState.Peek() == RecordSaveState.Saved) _saveState.Value = RecordSaveState.Idle;
        _revision.Update(r => r + 1);
    }

    /// <summary>Inserts a new detail line at <paramref name="index"/> (or appends when null).</summary>
    public IRecordData? InsertLine(int? index = null)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return null;
        EnsureBaseline(doc);
        var line = CreateDefaultLine();
        int targetIndex = index.HasValue ? Math.Clamp(index.Value, 0, doc.Lines.Count) : doc.Lines.Count;
        doc.Lines.Insert(targetIndex, line);
        LineCalculations?.Recalculate(line);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        OnLineInserted?.Invoke(targetIndex, line);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        _revision.Update(r => r + 1);
        return line;
    }

    /// <summary>Deletes the detail line at <paramref name="index"/>.</summary>
    public bool DeleteLine(int index)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return false;
        if ((uint)index >= (uint)doc.Lines.Count) return false;
        EnsureBaseline(doc);
        var removed = doc.Lines[index];
        doc.Lines.RemoveAt(index);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        OnLineDeleted?.Invoke(index, removed);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        _revision.Update(r => r + 1);
        return true;
    }

    /// <summary>Duplicates the detail line at <paramref name="index"/> immediately below it.</summary>
    public IRecordData? DuplicateLine(int index)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return null;
        if ((uint)index >= (uint)doc.Lines.Count) return null;
        EnsureBaseline(doc);
        var copy = CloneLine(doc.Lines[index]);
        int newIdx = index + 1;
        doc.Lines.Insert(newIdx, copy);
        LineCalculations?.Recalculate(copy);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        OnLineDuplicated?.Invoke(newIdx, copy);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        _revision.Update(r => r + 1);
        return copy;
    }

    /// <summary>Reverts header and detail lines back to the last clean snapshot.</summary>
    public void Revert()
    {
        if (Document is not { } doc || _baseline is null) return;
        doc.Header.RestoreSnapshot(_baseline.Header);
        doc.Lines.Clear();
        for (int i = 0; i < _baseline.Lines.Count; i++)
        {
            var line = CreateDefaultLine();
            line.RestoreSnapshot(_baseline.Lines[i]);
            doc.Lines.Add(line);
        }
        _errors.Value = Array.Empty<RecordValidationError>();
        _saveState.Value = RecordSaveState.Idle;
        _saveMessage.Value = null;
        NotifyDirtyIfChanged(false);
        OnRecalculate?.Invoke(doc);
        _revision.Update(r => r + 1);
    }

    /// <summary>Runs declarative, field, column, and document validation and updates the error summary panel.</summary>
    public IReadOnlyList<RecordValidationError> Validate()
    {
        if (Document is not { } doc)
        {
            _errors.Value = Array.Empty<RecordValidationError>();
            return Array.Empty<RecordValidationError>();
        }

        var list = new List<RecordValidationError>();
        for (int i = 0; i < HeaderFields.Count; i++)
        {
            var f = HeaderFields[i];
            object? val = doc.Header.GetValue(f.Key);
            string? err = ValidateValue(f.Label, f.Type, f.Required, f.Min, f.Max, val)
                ?? f.Validator?.Invoke(val, doc);
            if (!string.IsNullOrEmpty(err))
            {
                list.Add(new RecordValidationError(f.Key, err, f.Label));
            }
        }

        for (int r = 0; r < doc.Lines.Count; r++)
        {
            var line = doc.Lines[r];
            for (int c = 0; c < DetailColumns.Count; c++)
            {
                var col = DetailColumns[c];
                object? val = line.GetValue(col.Key);
                string? err = ValidateValue(col.Header, col.Type, col.Required, col.Min, col.Max, val)
                    ?? col.Validator?.Invoke(val, line, r, doc);
                if (!string.IsNullOrEmpty(err))
                {
                    list.Add(new RecordValidationError(
                        col.Key,
                        err,
                        $"Row {(r + 1).ToString(CultureInfo.InvariantCulture)} · {col.Header}",
                        LineIndex: r,
                        ColumnKey: col.Key));
                }
            }
        }

        if (ValidateRecord is not null)
        {
            var extra = ValidateRecord(doc);
            if (extra is { Count: > 0 })
            {
                for (int i = 0; i < extra.Count; i++) list.Add(extra[i]);
            }
        }

        _errors.Value = list;
        return list;
    }

    /// <summary>Focuses the input corresponding to <paramref name="error"/> (or the first error when null).</summary>
    public bool FocusError(RecordValidationError? error = null)
    {
        var list = _errors.Peek();
        var target = error ?? (list.Count > 0 ? list[0] : null);
        if (target is null) return false;
        if (_fieldRefs.TryGetValue(target.FocusKey, out var r) && r.Current is { } el)
        {
            el.Focus();
            return true;
        }
        return false;
    }

    /// <summary>Validates, invokes lifecycle hooks, runs <see cref="OnSaveAsync"/>, and updates save feedback state.</summary>
    public async Task<bool> SaveAsync()
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return false;
        EnsureBaseline(doc);
        if (LineCalculations is not null) LineCalculations.RecalculateAll(doc.Lines);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);

        var validationErrors = Validate();
        if (validationErrors.Count > 0)
        {
            _saveState.Value = RecordSaveState.Error;
            _saveMessage.Value = $"{validationErrors.Count.ToString(CultureInfo.InvariantCulture)} validation error(s) found.";
            return false;
        }

        CancelPendingSave();
        long version = ++_saveVersion;
        var cts = new CancellationTokenSource();
        _saveCts = cts;

        try
        {
            if (OnBeforeSave is { } before && !await before(doc, cts.Token).ConfigureAwait(true))
            {
                return false;
            }
            if (!IsCurrentSave(version)) return false;

            _saveState.Value = RecordSaveState.Saving;
            _saveMessage.Value = "Saving...";

            RecordSaveResult result;
            if (OnSaveAsync is { } saver)
            {
                result = await saver(doc, cts.Token).ConfigureAwait(true);
            }
            else
            {
                result = new RecordSaveResult(true, SavedTimestamp: DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }

            if (!IsCurrentSave(version)) return false;

            if (!result.Success)
            {
                _saveState.Value = RecordSaveState.Error;
                _saveMessage.Value = string.IsNullOrEmpty(result.ErrorMessage) ? "Failed to save record." : result.ErrorMessage;
                return false;
            }

            _baseline = doc.CaptureSnapshot();
            _saveState.Value = RecordSaveState.Saved;
            _saveMessage.Value = string.IsNullOrEmpty(result.SavedTimestamp) ? "Saved" : "Saved at " + result.SavedTimestamp;
            NotifyDirtyIfChanged(false);
            OnAfterSave?.Invoke(doc, result);
            _revision.Update(r => r + 1);
            return true;
        }
        catch (OperationCanceledException)
        {
            if (IsCurrentSave(version))
            {
                _saveState.Value = RecordSaveState.Idle;
                _saveMessage.Value = null;
            }
            return false;
        }
        catch (Exception ex)
        {
            if (IsCurrentSave(version))
            {
                _saveState.Value = RecordSaveState.Error;
                _saveMessage.Value = ex.Message;
            }
            return false;
        }
        finally
        {
            if (_saveVersion == version && ReferenceEquals(_saveCts, cts))
            {
                _saveCts = null;
            }
            cts.Dispose();
        }
    }

    /// <summary>Requests switching to the previous record, prompting if dirty.</summary>
    public void RequestNavigatePrev()
        => RunGuarded("move to the previous record", () => OnNavigatePrev?.Invoke());

    /// <summary>Requests switching to the next record, prompting if dirty.</summary>
    public void RequestNavigateNext()
        => RunGuarded("move to the next record", () => OnNavigateNext?.Invoke());

    /// <summary>Requests closing the editor, prompting if dirty.</summary>
    public void RequestClose()
        => RunGuarded("close", () => OnClose?.Invoke());

    /// <summary>Requests cancelling edits, prompting if dirty.</summary>
    public void RequestCancel()
        => RunGuarded("cancel", () =>
        {
            Revert();
            OnCancel?.Invoke();
        });

    /// <summary>Requests switching to another record via <paramref name="switchAction"/>, prompting if dirty.</summary>
    public void RequestSwitchRecord(Action switchAction)
    {
        ArgumentNullException.ThrowIfNull(switchAction);
        RunGuarded("switch records", switchAction);
    }

    /// <summary>Confirms discarding unsaved changes and executes the pending guarded action.</summary>
    public void ConfirmDiscardAndContinue()
    {
        var action = _pendingGuardAction;
        _pendingGuardAction = null;
        _unsavedPromptOpen.Value = false;
        Revert();
        action?.Invoke();
    }

    /// <summary>Saves changes and, if valid and saved, executes the pending guarded action.</summary>
    public async Task<bool> ConfirmSaveAndContinueAsync()
    {
        var action = _pendingGuardAction;
        bool saved = await SaveAsync().ConfigureAwait(true);
        if (!saved) return false;
        _pendingGuardAction = null;
        _unsavedPromptOpen.Value = false;
        action?.Invoke();
        return true;
    }

    /// <summary>Dismisses the unsaved-changes confirmation dialog and keeps editing.</summary>
    public void DismissUnsavedPrompt()
    {
        _pendingGuardAction = null;
        _unsavedPromptOpen.Value = false;
    }

    protected override void OnUnmount()
    {
        CancelPendingSave();
    }

    protected override Node Build()
    {
        _ = _revision.Value; // subscribe to local document mutation ticks
        var doc = Document;
        if (!ReferenceEquals(doc, _lastDocument))
        {
            _lastDocument = doc;
            _baseline = doc?.CaptureSnapshot();
            _lastDirty = false;
        }

        var mode = _mode.Sync(Mode.HasValue, Mode ?? DefaultMode, DefaultMode, ModeChanged);
        _lastMode = mode;
        bool isReadOnly = mode == RecordEditorMode.View;
        bool isDirty = doc is not null && _baseline is not null && doc.DiffersFrom(_baseline);
        var saveState = _saveState.Value;
        string? saveMessage = _saveMessage.Value;
        var errors = _errors.Value;
        bool promptOpen = _unsavedPromptOpen.Value;

        UseEffect(() =>
        {
            if (!_readyNotified)
            {
                _readyNotified = true;
                OnReady?.Invoke(this);
            }
            return null;
        });

        _fieldRefs.Clear();

        if (doc is null)
        {
            return ArcParts.Style(
                new Div { Children = [new UIText("No record loaded.") { Class = "py-8 text-center text-sm text-muted" }] },
                "arc-record-editor",
                "flex w-full flex-col rounded-surface border border-border bg-surface p-6 text-foreground",
                Class,
                Rest);
        }

        var errorByKey = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < errors.Count; i++)
        {
            errorByKey.TryAdd(errors[i].FocusKey, errors[i].Message);
        }

        var rootChildren = new NodeList();

        // 1. Action bar (header title + navigation + mode toggle + save/revert/close)
        rootChildren.Add(BuildActionBar(mode, isDirty, saveState));

        // 2. Error summary panel
        if (errors.Count > 0)
        {
            rootChildren.Add(BuildErrorSummary(errors));
        }

        // 3. Header / master fields
        if (HeaderTemplate is not null)
        {
            var customHeader = new Div { Class = "px-5 py-4", Children = [HeaderTemplate(doc, mode)] };
            customHeader.Attributes["data-slot"] = "arc-record-editor-header";
            rootChildren.Add(customHeader);
        }
        else if (HeaderFields.Count > 0)
        {
            rootChildren.Add(BuildHeaderFields(doc, mode, isReadOnly, errorByKey));
        }

        // 4. Detail lines section
        if (ShowDetailSection && (DetailTemplate is not null || DetailColumns.Count > 0))
        {
            if (DetailTemplate is not null)
            {
                var ctx = new RecordEditorDetailContext(
                    doc,
                    mode,
                    isReadOnly,
                    idx => InsertLine(idx),
                    idx => DeleteLine(idx),
                    idx => DuplicateLine(idx));
                var customDetail = new Div { Class = "border-t border-border-subtle px-5 py-4", Children = [DetailTemplate(ctx)] };
                customDetail.Attributes["data-slot"] = "arc-record-editor-details";
                rootChildren.Add(customDetail);
            }
            else
            {
                rootChildren.Add(BuildDetailSection(doc, mode, isReadOnly, errorByKey));
            }
        }

        // 5. Totals summary
        if (TotalsTemplate is not null || Totals.Count > 0)
        {
            var computed = new (RecordTotalDefinition Definition, decimal Value)[Totals.Count];
            for (int i = 0; i < Totals.Count; i++)
            {
                computed[i] = (Totals[i], Totals[i].Compute(doc));
            }
            if (TotalsTemplate is not null)
            {
                var customTotals = new Div { Class = "border-t border-border-subtle px-5 py-3.5", Children = [TotalsTemplate(new RecordEditorTotalsContext(doc, computed))] };
                customTotals.Attributes["data-slot"] = "arc-record-editor-totals";
                rootChildren.Add(customTotals);
            }
            else
            {
                rootChildren.Add(BuildTotalsSection(computed));
            }
        }

        // 6. Status bar
        if (StatusBarTemplate is not null)
        {
            var statusCtx = new RecordEditorStatusContext(mode, isDirty, saveState, saveMessage, doc.Lines.Count, errors.Count);
            var customStatus = new Div { Class = "border-t border-border-subtle bg-surface-muted/40 px-5 py-2", Children = [StatusBarTemplate(statusCtx)] };
            customStatus.Attributes["data-slot"] = "arc-record-editor-status";
            rootChildren.Add(customStatus);
        }
        else
        {
            rootChildren.Add(BuildStatusBar(mode, isDirty, saveState, saveMessage, doc.Lines.Count));
        }

        // 7. Unsaved-changes confirmation dialog
        if (promptOpen)
        {
            rootChildren.Add(BuildUnsavedDialog(saveState));
        }

        var root = ArcParts.Style(
            new Div
            {
                Role = Role.Region,
                OnKeyDown = e =>
                {
                    if (!isReadOnly &&
                        string.Equals(e.Key, "s", StringComparison.OrdinalIgnoreCase) &&
                        (e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta)))
                    {
                        e.PreventDefault();
                        _ = SaveAsync();
                    }
                },
                Children = rootChildren,
            },
            "arc-record-editor",
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
        root.Attributes["aria-label"] = Title ?? "Record editor";
        root.Attributes["data-mode"] = mode.ToString().ToLowerInvariant();
        root.Attributes["data-dirty"] = isDirty ? "true" : "false";
        root.Attributes["data-save-state"] = saveState.ToString().ToLowerInvariant();
        return root;
    }

    private Node BuildActionBar(RecordEditorMode mode, bool isDirty, RecordSaveState saveState)
    {
        if (ActionBarTemplate is not null)
        {
            var ctx = new RecordEditorActionsContext(
                mode,
                isDirty,
                saveState,
                CanNavigatePrev,
                CanNavigateNext,
                Save: () => _ = SaveAsync(),
                Revert: Revert,
                Cancel: RequestCancel,
                Close: RequestClose,
                Prev: RequestNavigatePrev,
                Next: RequestNavigateNext,
                SetMode: next => _mode.Set(next));
            var custom = new Div { Class = "border-b border-border-subtle px-5 py-3", Children = [ActionBarTemplate(ctx)] };
            custom.Attributes["data-slot"] = "arc-record-editor-actions";
            return custom;
        }

        bool isReadOnly = mode == RecordEditorMode.View;
        bool saving = saveState == RecordSaveState.Saving;

        var titleArea = new Div { Class = "flex min-w-0 flex-wrap items-baseline gap-2" };
        if (!string.IsNullOrEmpty(Title))
        {
            titleArea.Children.Add(new UIText(Title) { Class = "truncate text-base font-semibold text-foreground" });
        }
        if (!string.IsNullOrEmpty(Subtitle))
        {
            titleArea.Children.Add(new Span(Subtitle) { Class = "text-xs font-medium tabular-nums text-muted" });
        }
        if (isDirty)
        {
            var dot = new Span("Unsaved")
            {
                Class = "inline-flex items-center rounded-pill bg-warning-subtle px-2 py-0.5 text-[11px] font-medium text-warning",
            };
            dot.Attributes["data-slot"] = "arc-record-editor-dirty-badge";
            titleArea.Children.Add(dot);
        }

        var actions = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        if (OnNavigatePrev is not null || CanNavigatePrev)
        {
            var prevBtn = ArcParts.IconButton(ArcIcons.ChevronLeft, "Previous record", _ => RequestNavigatePrev(), "size-8 rounded-control border border-border bg-surface", disabled: !CanNavigatePrev || saving);
            prevBtn.Attributes["data-slot"] = "arc-record-editor-prev";
            actions.Children.Add(prevBtn);
        }
        if (OnNavigateNext is not null || CanNavigateNext)
        {
            var nextBtn = ArcParts.IconButton(ArcIcons.ChevronRight, "Next record", _ => RequestNavigateNext(), "size-8 rounded-control border border-border bg-surface", disabled: !CanNavigateNext || saving);
            nextBtn.Attributes["data-slot"] = "arc-record-editor-next";
            actions.Children.Add(nextBtn);
        }
        if (AllowModeToggle)
        {
            var modeBtn = SmallButton(
                isReadOnly ? "Edit" : "View",
                primary: false,
                disabled: saving,
                slot: "arc-record-editor-mode-toggle",
                onClick: _ => _mode.Set(isReadOnly ? RecordEditorMode.Edit : RecordEditorMode.View));
            actions.Children.Add(modeBtn);
        }
        if (!isReadOnly)
        {
            var revertBtn = SmallButton("Revert", primary: false, disabled: !isDirty || saving, slot: "arc-record-editor-revert", onClick: _ => Revert());
            actions.Children.Add(revertBtn);

            var saveBtn = SmallButton(saving ? "Saving..." : "Save", primary: true, disabled: saving, slot: "arc-record-editor-save", onClick: e => { _ = SaveAsync(); });
            if (saving) saveBtn.Attributes["aria-busy"] = "true";
            actions.Children.Add(saveBtn);
        }
        if (ShowCloseButton)
        {
            var closeBtn = ArcParts.IconButton(ArcIcons.X, "Close editor", _ => RequestClose(), "size-8 rounded-pill", disabled: saving);
            closeBtn.Attributes["data-slot"] = "arc-record-editor-close";
            actions.Children.Add(closeBtn);
        }

        var bar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3 border-b border-border-subtle px-5 py-3",
            Children = [titleArea, actions],
        };
        bar.Attributes["data-slot"] = "arc-record-editor-actions";
        return bar;
    }

    private Node BuildErrorSummary(IReadOnlyList<RecordValidationError> errors)
    {
        var jumpBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-control border border-danger/40 bg-surface px-2.5 text-xs font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ => FocusError(errors[0]),
            Children = [new UIText("Jump to first error")],
        };
        jumpBtn.Attributes["type"] = "button";
        jumpBtn.Attributes["data-slot"] = "arc-record-editor-jump-error";

        var items = new NodeList(errors.Count);
        for (int i = 0; i < errors.Count; i++)
        {
            var err = errors[i];
            var link = new UIButton
            {
                Class = "text-left text-xs text-danger underline-offset-2 hover:underline cursor-pointer",
                OnClick = _ => FocusError(err),
                Children = [new UIText(string.IsNullOrEmpty(err.Label) ? err.Message : $"{err.Label}: {err.Message}")],
            };
            link.Attributes["type"] = "button";
            link.Attributes["data-slot"] = "arc-record-editor-error-item";
            items.Add(link);
        }

        var panel = new Div
        {
            Role = Role.Alert,
            Class = "mx-5 mt-4 flex flex-col gap-2 rounded-control border border-danger/40 bg-danger-subtle px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 text-xs font-semibold text-danger",
                            Children =
                            [
                                ArcParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 pointer-events-none"),
                                new UIText($"{errors.Count.ToString(CultureInfo.InvariantCulture)} validation error(s)"),
                            ],
                        },
                        jumpBtn,
                    ],
                },
                new Div { Class = "flex flex-col gap-1 pl-6", Children = items },
            ],
        };
        panel.Attributes["data-slot"] = "arc-record-editor-error-summary";
        return panel;
    }

    private Node BuildHeaderFields(
        RecordDocument doc,
        RecordEditorMode mode,
        bool isReadOnly,
        Dictionary<string, string> errorByKey)
    {
        int cols = Math.Clamp(HeaderColumns, 1, 4);
        var grid = new Div
        {
            Class = "grid gap-4 px-5 py-4",
            Style = "grid-template-columns: repeat(" + cols.ToString(CultureInfo.InvariantCulture) + ", minmax(0, 1fr));",
        };
        grid.Attributes["data-slot"] = "arc-record-editor-header";

        for (int i = 0; i < HeaderFields.Count; i++)
        {
            var f = HeaderFields[i];
            string focusKey = "header:" + f.Key;
            errorByKey.TryGetValue(focusKey, out var err);
            bool fieldRo = isReadOnly || f.ReadOnly;
            object? value = doc.Header.GetValue(f.Key);

            Node editor;
            if (f.CustomTemplate is not null)
            {
                editor = f.CustomTemplate(new RecordFieldContext(f, doc.Header, doc, mode, fieldRo, err, next => SetHeaderValue(f.Key, next)));
            }
            else
            {
                editor = BuildEditorControl(
                    focusKey,
                    f.Type,
                    value,
                    fieldRo,
                    f.Placeholder,
                    f.Options,
                    f.LookupItems,
                    f.LookupColumns,
                    f.LookupLoader,
                    f.Currency,
                    f.DisplayDigits,
                    f.StorageDigits,
                    f.Precision,
                    f.Min,
                    f.Max,
                    f.Step,
                    f.AllowNegative,
                    f.Unit,
                    onValueChanged: next => SetHeaderValue(f.Key, next),
                    onLookupPicked: item =>
                    {
                        SetHeaderValue(f.Key, item?.Key ?? "");
                        if (item is not null) f.OnLookupSelected?.Invoke(doc.Header, item);
                    });
            }

            var wrapper = new Div
            {
                Class = "flex min-w-0 flex-col gap-1.5",
                Style = f.Span > 1 ? "grid-column: span " + Math.Min(cols, f.Span).ToString(CultureInfo.InvariantCulture) + " / span " + Math.Min(cols, f.Span).ToString(CultureInfo.InvariantCulture) + ";" : null,
                Children =
                [
                    new Div
                    {
                        Class = "inline-flex items-center gap-1 text-xs font-medium text-secondary",
                        Children = f.Required
                            ? [new UIText(f.Label), new Span("*") { Class = "text-danger" }]
                            : [new UIText(f.Label)],
                    },
                    editor,
                ],
            };
            if (!string.IsNullOrEmpty(err))
            {
                var errNode = new UIText(err) { Class = "text-[11px] font-medium text-danger" };
                errNode.Attributes["data-slot"] = "arc-record-editor-field-error";
                wrapper.Children.Add(errNode);
            }
            else if (!string.IsNullOrEmpty(f.Description))
            {
                wrapper.Children.Add(new UIText(f.Description) { Class = "text-[11px] text-muted" });
            }
            grid.Children.Add(wrapper);
        }

        return grid;
    }

    private Node BuildDetailSection(
        RecordDocument doc,
        RecordEditorMode mode,
        bool isReadOnly,
        Dictionary<string, string> errorByKey)
    {
        var headerRow = new NodeList
        {
            new UIText(DetailTitle) { Class = "text-sm font-semibold text-foreground" },
        };
        if (!isReadOnly)
        {
            var addBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center justify-center gap-1 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => InsertLine(null),
                Children = [ArcParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none"), new UIText("Add line")],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-record-editor-add-line";
            headerRow.Add(addBtn);
        }

        var tableChildren = new NodeList();
        var rowNumHdr = new Div { Class = "w-10 shrink-0 text-center text-xs font-semibold text-muted", Children = [new UIText("#")] };
        rowNumHdr.Attributes["role"] = "columnheader";
        var colHeaders = new NodeList { rowNumHdr };
        for (int c = 0; c < DetailColumns.Count; c++)
        {
            var col = DetailColumns[c];
            var colHdr = new Div
            {
                Class = ArcParts.Cn(
                    "truncate text-xs font-semibold text-muted",
                    col.Width is null ? "min-w-0 flex-1" : "shrink-0",
                    col.AlignEnd ? "text-right" : "text-left"),
                Style = col.Width is not null ? "width: " + col.Width + ";" : null,
                Children = [new UIText(col.Header)],
            };
            colHdr.Attributes["role"] = "columnheader";
            colHeaders.Add(colHdr);
        }
        if (!isReadOnly)
        {
            var actionsHdr = new Div { Class = "w-24 shrink-0 text-right text-xs font-semibold text-muted", Children = [new UIText("Actions")] };
            actionsHdr.Attributes["role"] = "columnheader";
            colHeaders.Add(actionsHdr);
        }
        tableChildren.Add(new Div { Role = Role.Row, Class = "flex items-center gap-2 border-b border-border-subtle bg-surface-muted/60 px-3 py-2", Children = colHeaders });

        if (doc.Lines.Count == 0)
        {
            var empty = new Div
            {
                Class = "py-6 text-center text-xs text-muted",
                Children = [new UIText("No detail lines yet.")],
            };
            empty.Attributes["data-slot"] = "arc-record-editor-lines-empty";
            tableChildren.Add(empty);
        }
        else
        {
            for (int r = 0; r < doc.Lines.Count; r++)
            {
                int rowIdx = r;
                var line = doc.Lines[r];
                var rowNumCell = new Div { Class = "w-10 shrink-0 text-center text-xs tabular-nums text-muted", Children = [new UIText((r + 1).ToString(CultureInfo.InvariantCulture))] };
                rowNumCell.Attributes["role"] = "gridcell";
                var cells = new NodeList { rowNumCell };

                for (int c = 0; c < DetailColumns.Count; c++)
                {
                    var col = DetailColumns[c];
                    string focusKey = $"line:{r.ToString(CultureInfo.InvariantCulture)}:{col.Key}";
                    errorByKey.TryGetValue(focusKey, out var err);
                    bool cellRo = isReadOnly || col.ReadOnly;
                    object? val = line.GetValue(col.Key);

                    Node editor = col.CustomTemplate is not null
                        ? col.CustomTemplate(new RecordDetailCellContext(col, line, rowIdx, doc, mode, cellRo, err, next => SetLineValue(rowIdx, col.Key, next)))
                        : BuildEditorControl(
                            focusKey,
                            col.Type,
                            val,
                            cellRo,
                            null,
                            col.Options,
                            col.LookupItems,
                            col.LookupColumns,
                            col.LookupLoader,
                            col.Currency,
                            col.DisplayDigits,
                            col.StorageDigits,
                            col.Precision,
                            col.Min,
                            col.Max,
                            col.Step,
                            col.AllowNegative,
                            col.Unit,
                            onValueChanged: next => SetLineValue(rowIdx, col.Key, next),
                            onLookupPicked: item =>
                            {
                                SetLineValue(rowIdx, col.Key, item?.Key ?? "");
                                if (item is not null)
                                {
                                    col.OnLookupSelected?.Invoke(line, item);
                                    OnLineLookupSelected?.Invoke(line, rowIdx, col.Key, item);
                                    LineCalculations?.Recalculate(line);
                                    HeaderCalculations?.Recalculate(doc.Header);
                                    OnRecalculate?.Invoke(doc);
                                    _revision.Update(x => x + 1);
                                }
                            });

                    var cellWrap = new Div
                    {
                        Class = ArcParts.Cn(
                            "flex min-w-0 flex-col gap-0.5",
                            col.Width is null ? "flex-1" : "shrink-0"),
                        Style = col.Width is not null ? "width: " + col.Width + ";" : null,
                        Children = [editor],
                    };
                    cellWrap.Attributes["role"] = "gridcell";
                    if (!string.IsNullOrEmpty(err))
                    {
                        cellWrap.Children.Add(new Span(err) { Class = "text-[10px] font-medium text-danger" });
                    }
                    cells.Add(cellWrap);
                }

                if (!isReadOnly)
                {
                    var insertBtn = ArcParts.IconButton(ArcIcons.Plus, "Insert line below", _ => InsertLine(rowIdx + 1), "size-7 rounded-control");
                    insertBtn.Attributes["data-slot"] = "arc-record-editor-line-insert";

                    var dupBtn = ArcParts.IconButton(ArcIcons.Copy, "Duplicate line", _ => DuplicateLine(rowIdx), "size-7 rounded-control");
                    dupBtn.Attributes["data-slot"] = "arc-record-editor-line-duplicate";

                    var delBtn = ArcParts.IconButton(ArcIcons.Trash2, "Delete line", _ => DeleteLine(rowIdx), "size-7 rounded-control text-danger hover:text-danger");
                    delBtn.Attributes["data-slot"] = "arc-record-editor-line-delete";

                    var actionCell = new Div { Class = "flex w-24 shrink-0 items-center justify-end gap-0.5", Children = [insertBtn, dupBtn, delBtn] };
                    actionCell.Attributes["role"] = "gridcell";
                    cells.Add(actionCell);
                }

                var row = new Div
                {
                    Key = "line-row-" + r.ToString(CultureInfo.InvariantCulture),
                    Role = Role.Row,
                    Class = "flex items-center gap-2 border-b border-border-subtle px-3 py-2 last:border-b-0",
                    Children = cells,
                };
                row.Attributes["data-slot"] = "arc-record-editor-line";
                row.Attributes["data-line-index"] = r.ToString(CultureInfo.InvariantCulture);
                tableChildren.Add(row);
            }
        }

        var grid = new Div
        {
            Role = Role.Grid,
            Class = "overflow-x-auto rounded-control border border-border-subtle bg-surface",
            Children = tableChildren,
        };
        grid.Attributes["data-slot"] = "arc-record-editor-lines-grid";

        var section = new Div
        {
            Class = "flex flex-col gap-3 border-t border-border-subtle px-5 py-4",
            Children =
            [
                new Div { Class = "flex items-center justify-between gap-2", Children = headerRow },
                grid,
            ],
        };
        section.Attributes["data-slot"] = "arc-record-editor-details";
        return section;
    }

    private Node BuildEditorControl(
        string focusKey,
        RecordFieldType type,
        object? value,
        bool isReadOnly,
        string? placeholder,
        IReadOnlyList<SelectOption>? options,
        IReadOnlyList<LookupItem>? lookupItems,
        IReadOnlyList<LookupColumn>? lookupColumns,
        LookupAsyncLoader? lookupLoader,
        string currency,
        int? displayDigits,
        int? storageDigits,
        int? precision,
        double? min,
        double? max,
        double step,
        bool allowNegative,
        string? unit,
        Action<object?> onValueChanged,
        Action<LookupItem?> onLookupPicked)
    {
        var elRef = new Ref<Element>();
        _fieldRefs[focusKey] = elRef;

        switch (type)
        {
            case RecordFieldType.Multiline:
                return new TextArea
                {
                    Ref = elRef,
                    Value = RecordValueConvert.ToDisplayString(value),
                    Placeholder = placeholder,
                    ReadOnly = isReadOnly,
                    Class = "min-h-[68px] w-full rounded-control border border-border bg-surface px-3 py-2 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnInput = e => onValueChanged(e.Value),
                };
            case RecordFieldType.Number:
                return new NumberField
                {
                    Value = RecordValueConvert.ToDouble(value) ?? 0,
                    Min = min,
                    Max = max,
                    Step = step,
                    Precision = precision,
                    Unit = unit,
                    AllowNegative = allowNegative,
                    Size = ControlSize.Small,
                    ShowSteppers = false,
                    Disabled = isReadOnly,
                    ValueChanged = next => onValueChanged(next),
                };
            case RecordFieldType.Money:
                return new MoneyInput
                {
                    Value = RecordValueConvert.ToDecimal(value),
                    DefaultCurrency = currency,
                    Currencies = [currency],
                    DisplayDigits = displayDigits,
                    StorageDigits = storageDigits,
                    AllowNegative = allowNegative,
                    QuickAddAmounts = Array.Empty<decimal>(),
                    Size = ControlSize.Small,
                    ReadOnly = isReadOnly,
                    ValueChanged = next => onValueChanged(next),
                };
            case RecordFieldType.Date:
                return new DatePicker
                {
                    SelectedDate = RecordValueConvert.ToDateOnly(value),
                    Size = ControlSize.Small,
                    Disabled = isReadOnly,
                    SelectedDateChanged = next => onValueChanged(next),
                };
            case RecordFieldType.Select:
                return new Select
                {
                    Options = options ?? Array.Empty<SelectOption>(),
                    Value = RecordValueConvert.ToDisplayString(value),
                    Size = ControlSize.Small,
                    Disabled = isReadOnly,
                    ValueChanged = next => onValueChanged(next),
                };
            case RecordFieldType.Boolean:
                bool checkedVal = RecordValueConvert.ToBoolean(value);
                var toggle = new Checkbox
                {
                    Checked = checkedVal,
                    Disabled = isReadOnly,
                    CheckedChanged = next => onValueChanged(next),
                };
                return toggle;
            case RecordFieldType.Lookup:
                return new Lookup
                {
                    Items = lookupItems ?? Array.Empty<LookupItem>(),
                    Columns = lookupColumns,
                    LoadAsync = lookupLoader,
                    Value = RecordValueConvert.ToDisplayString(value),
                    Mode = LookupMode.Modal,
                    Size = ControlSize.Small,
                    Disabled = isReadOnly,
                    ItemSelected = onLookupPicked,
                    ValueChanged = key =>
                    {
                        if (string.IsNullOrEmpty(key)) onLookupPicked(null);
                    },
                };
            default:
                var input = new UIInput
                {
                    Ref = elRef,
                    Value = RecordValueConvert.ToDisplayString(value),
                    Placeholder = placeholder,
                    ReadOnly = isReadOnly,
                    Class = "h-[var(--arc-control-sm)] w-full min-w-0 rounded-control border border-border bg-surface px-2.5 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnInput = e => onValueChanged(e.Value),
                };
                input.Attributes["data-focus-key"] = focusKey;
                return input;
        }
    }

    private Node BuildTotalsSection(IReadOnlyList<(RecordTotalDefinition Definition, decimal Value)> computed)
    {
        var rows = new NodeList(computed.Count);
        for (int i = 0; i < computed.Count; i++)
        {
            var (def, val) = computed[i];
            string formatted = !string.IsNullOrEmpty(def.Currency)
                ? MoneyCurrencies.Format(val, def.Currency)
                : !string.IsNullOrEmpty(def.Format)
                    ? val.ToString(def.Format, CultureInfo.InvariantCulture)
                    : val.ToString("N2", CultureInfo.InvariantCulture);

            var row = new Div
            {
                Class = ArcParts.Cn(
                    "flex flex-wrap items-baseline justify-end gap-4",
                    def.IsGrandTotal ? "border-t border-border-subtle pt-2 text-base font-semibold text-foreground" : "text-sm text-secondary"),
                Children =
                [
                    new UIText(def.Label),
                    new UIText(formatted) { Class = "min-w-[112px] text-right tabular-nums text-foreground" },
                ],
            };
            row.Attributes["data-slot"] = "arc-record-editor-total";
            row.Attributes["data-total-key"] = def.Key;
            rows.Add(row);

            if (def.ShowChineseUppercase)
            {
                var cnRow = new Div
                {
                    Class = "flex justify-end",
                    Children = [new ChineseCurrencyDisplay { Amount = val, Label = "大写：", Class = "text-xs text-muted" }],
                };
                rows.Add(cnRow);
            }
        }

        var panel = new Div
        {
            Class = "flex flex-col gap-1.5 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5",
            Children = rows,
        };
        panel.Attributes["data-slot"] = "arc-record-editor-totals";
        return panel;
    }

    private Node BuildStatusBar(
        RecordEditorMode mode,
        bool isDirty,
        RecordSaveState saveState,
        string? saveMessage,
        int lineCount)
    {
        var left = new Div
        {
            Class = "flex items-center gap-3 text-xs text-secondary",
            Children =
            [
                new Span("Mode: " + mode.ToString()) { Class = "font-medium text-foreground" },
                new Span(isDirty ? "Unsaved changes" : "All changes saved") { Class = isDirty ? "font-medium text-warning" : "text-muted" },
                new Span(lineCount.ToString(CultureInfo.InvariantCulture) + " line(s)") { Class = "tabular-nums text-muted" },
            ],
        };

        var right = new Div { Class = "flex items-center gap-1.5 text-xs" };
        if (saveState == RecordSaveState.Saving)
        {
            right.Children.Add(ArcParts.Glyph(ArcIcons.LoaderCircle, "size-3.5 animate-spin text-accent pointer-events-none"));
            right.Children.Add(new UIText(saveMessage ?? "Saving...") { Class = "text-accent" });
        }
        else if (saveState == RecordSaveState.Saved)
        {
            right.Children.Add(ArcParts.Glyph(ArcIcons.CircleCheck, "size-3.5 text-success pointer-events-none"));
            right.Children.Add(new UIText(saveMessage ?? "Saved") { Class = "text-success" });
        }
        else if (saveState == RecordSaveState.Error)
        {
            right.Children.Add(ArcParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-danger pointer-events-none"));
            right.Children.Add(new UIText(saveMessage ?? "Save failed") { Class = "text-danger" });
        }

        var bar = new Div
        {
            Role = Role.Status,
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/40 px-5 py-2",
            Children = [left, right],
        };
        bar.Attributes["data-slot"] = "arc-record-editor-status";
        bar.Attributes["aria-live"] = "polite";
        return bar;
    }

    private Node BuildUnsavedDialog(RecordSaveState saveState)
    {
        bool saving = saveState == RecordSaveState.Saving;
        return new DialogPrimitive.Root
        {
            Open = true,
            Modal = true,
            OnOpenChange = next => { if (!next && !saving) DismissUnsavedPrompt(); },
            Children =
            [
                new DialogPrimitive.Portal
                {
                    Children =
                    [
                        new DialogPrimitive.Overlay
                        {
                            Attributes = ArcParts.AttributesFor("arc-record-editor-unsaved-backdrop", "fixed inset-0 z-50 bg-scrim", null, null),
                        },
                        new DialogPrimitive.Content
                        {
                            Attributes = ArcParts.AttributesFor(
                                "arc-record-editor-unsaved-dialog",
                                "fixed top-1/2 left-1/2 z-50 flex w-full max-w-[min(420px,calc(100%-2rem))] -translate-x-1/2 -translate-y-1/2 " +
                                "flex-col gap-4 rounded-surface border border-border bg-surface-raised p-6 text-foreground shadow-floating outline-none",
                                null,
                                null),
                            Children =
                            [
                                new DialogPrimitive.Title
                                {
                                    Attributes = ArcParts.AttributesFor("arc-record-editor-unsaved-title", "text-base font-semibold text-foreground", null, null),
                                    Children = [new UIText("Unsaved changes")],
                                },
                                new DialogPrimitive.Description
                                {
                                    Attributes = ArcParts.AttributesFor("arc-record-editor-unsaved-desc", "text-sm text-secondary", null, null),
                                    Children = [new UIText($"You have unsaved changes. Save before you {_pendingGuardLabel}?")],
                                },
                                new Div
                                {
                                    Class = "flex flex-wrap items-center justify-end gap-2 pt-1",
                                    Children =
                                    [
                                        SmallButton("Keep editing", primary: false, disabled: saving, slot: "arc-record-editor-unsaved-cancel", onClick: _ => DismissUnsavedPrompt()),
                                        SmallButton("Discard", primary: false, disabled: saving, slot: "arc-record-editor-unsaved-discard", onClick: _ => ConfirmDiscardAndContinue()),
                                        SmallButton(saving ? "Saving..." : "Save & continue", primary: true, disabled: saving, slot: "arc-record-editor-unsaved-save", onClick: e => { _ = ConfirmSaveAndContinueAsync(); }),
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private void RunGuarded(string verb, Action action)
    {
        if (IsDirty)
        {
            _pendingGuardLabel = verb;
            _pendingGuardAction = action;
            _unsavedPromptOpen.Value = true;
            return;
        }
        action();
    }

    private void EnsureBaseline(RecordDocument doc)
    {
        _baseline ??= doc.CaptureSnapshot();
    }

    private void NotifyDirtyIfChanged(bool dirty)
    {
        if (_lastDirty == dirty) return;
        _lastDirty = dirty;
        OnDirtyChanged?.Invoke(dirty);
    }

    private bool IsCurrentReadOnly()
        => _lastMode == RecordEditorMode.View;

    private bool IsCurrentSave(long version)
        => IsMounted && _saveVersion == version;

    private void CancelPendingSave()
    {
        _saveVersion++;
        var cts = _saveCts;
        _saveCts = null;
        if (cts is not null)
        {
            try { cts.Cancel(); }
            finally { cts.Dispose(); }
        }
    }

    private IRecordData CreateDefaultLine()
    {
        if (LineFactory is not null) return LineFactory();
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        for (int i = 0; i < DetailColumns.Count; i++)
        {
            var col = DetailColumns[i];
            dict[col.Key] = col.DefaultValue;
        }
        return new DictionaryRecordData(dict);
    }

    private IRecordData CloneLine(IRecordData source)
    {
        if (LineCloner is not null) return LineCloner(source);
        var copy = CreateDefaultLine();
        copy.RestoreSnapshot(source.CreateSnapshot());
        return copy;
    }

    private static string? ValidateValue(
        string label,
        RecordFieldType type,
        bool required,
        double? min,
        double? max,
        object? value)
    {
        if (required)
        {
            bool empty = value is null || (value is string s && string.IsNullOrWhiteSpace(s));
            if (empty) return $"{label} is required.";
        }
        if (value is not null && type is RecordFieldType.Number or RecordFieldType.Money)
        {
            var num = RecordValueConvert.ToDouble(value);
            if (num.HasValue)
            {
                if (min.HasValue && num.Value < min.Value) return $"{label} must be at least {min.Value.ToString("G", CultureInfo.InvariantCulture)}.";
                if (max.HasValue && num.Value > max.Value) return $"{label} must be at most {max.Value.ToString("G", CultureInfo.InvariantCulture)}.";
            }
        }
        return null;
    }

    private static UIButton SmallButton(
        string label,
        bool primary,
        bool disabled,
        string slot,
        Action<PointerEvent> onClick)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = primary
                ? "inline-flex h-8 items-center justify-center rounded-control bg-foreground px-3 text-xs font-medium text-background transition-opacity hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer"
                : "inline-flex h-8 items-center justify-center rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer",
            OnClick = onClick,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
