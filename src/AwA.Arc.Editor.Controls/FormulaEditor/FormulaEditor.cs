using System.Globalization;
using AwA.Arc.Editor;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Reusable Excel-style formula editor control built on <see cref="CodeEditor"/> and the pure-C#
/// <see cref="FormulaEngine"/>. Provides Monarch syntax highlighting (<c>"formula"</c>), bracket matching,
/// variable &amp; function autocomplete, function signature help, real-time error diagnostic squiggles
/// via <see cref="EditorDocument.SetDiagnostics"/>, error message bar, filterable variable/function
/// insertion picker panel, and live evaluation preview bar.
/// </summary>
public sealed partial class FormulaEditor : Component
{
    public const string DiagnosticsOwner = "formula-editor";

    private static int s_nextDocId;

    private readonly State<int> _revision = new(0);
    private readonly State<string> _pickerTab = new("functions");
    private readonly State<string> _pickerFilter = new(string.Empty);
    private readonly State<int> _caretOffset = new(0);

    private EditorDocument? _document;
    private CodeEditor? _editor;
    private IDisposable? _completionRegistration;
    private IDisposable? _signatureRegistration;
    private bool _documentWired;
    private bool _suppressDocSync;
    private string? _lastAppliedPropValue;
    private string _lastContextKey = string.Empty;
    private FormulaEvaluationResult _lastEvaluation = FormulaEngine.Evaluate(string.Empty);

    /// <summary>Controlled formula expression text (when non-null).</summary>
    public string? Value { get; set; }

    /// <summary>Initial uncontrolled formula expression text.</summary>
    public string DefaultValue { get; set; } = string.Empty;

    /// <summary>Invoked whenever the formula text changes.</summary>
    public Action<string>? OnValueChange { get; set; }

    /// <summary>Invoked whenever the formula evaluation result updates.</summary>
    public Action<FormulaEvaluationResult>? OnEvaluationChange { get; set; }

    /// <summary>Variable metadata catalog used by autocomplete, type-checking, and the insertion picker.</summary>
    public IReadOnlyList<FormulaVariable>? Variables { get; set; }

    /// <summary>Sample/context variable values used for live preview evaluation.</summary>
    public IReadOnlyDictionary<string, FormulaValue>? SampleValues { get; set; }

    /// <summary>When true, identifiers missing from <see cref="Variables"/> / <see cref="SampleValues"/> do not emit errors.</summary>
    public bool AllowUnknownVariables { get; set; }

    /// <summary>Shows the variable &amp; function insertion picker panel (default <c>true</c>).</summary>
    public bool ShowPickerPanel { get; set; } = true;

    /// <summary>Shows the live evaluation preview bar (default <c>true</c>).</summary>
    public bool ShowPreviewBar { get; set; } = true;

    /// <summary>Shows the diagnostic error message bar when errors/warnings exist (default <c>true</c>).</summary>
    public bool ShowErrorBar { get; set; } = true;

    /// <summary>When true, prevents editing formula text or inserting from the picker.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Optional accessible label for the formula editor region.</summary>
    public string AriaLabel { get; set; } = "Formula editor";

    /// <summary>Optional height (CSS length) for the embedded <see cref="CodeEditor"/> surface (default <c>"84px"</c>).</summary>
    public string EditorHeight { get; set; } = "84px";

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Most recent parse/type-check/evaluation result.</summary>
    public FormulaEvaluationResult LastEvaluation => _lastEvaluation;

    /// <summary>Underlying document backing the embedded <see cref="CodeEditor"/>.</summary>
    public EditorDocument? Document => _document;

    /// <summary>Current formula text in the editor.</summary>
    public string CurrentText => _document is { IsDisposed: false } doc ? doc.GetText() : (Value ?? DefaultValue);

    /// <summary>Returns all autocomplete items (functions and variables) matching the token prefix at <paramref name="offset"/>.</summary>
    public IReadOnlyList<CodeEditorCompletionItem> GetCompletionsAt(int offset)
        => BuildCompletions(CurrentText, offset);

    /// <summary>Returns signature help for the enclosing function call at <paramref name="offset"/>, if any.</summary>
    public CodeEditorSignatureHelp? GetSignatureHelpAt(int offset)
        => BuildSignatureHelp(CurrentText, offset);

    /// <summary>Returns the matching bracket pair touching <paramref name="offset"/>, if any.</summary>
    public FormulaBracketPair? GetMatchingBracketAt(int offset)
        => FormulaEngine.FindMatchingBracket(CurrentText, offset);

    /// <summary>Inserts a variable name or function snippet at the active caret (or end of text when unmounted).</summary>
    public void InsertToken(string text)
    {
        if (ReadOnly || string.IsNullOrEmpty(text))
        {
            return;
        }
        var doc = EnsureDocument();
        var model = doc.Model;
        int offset = Math.Clamp(_caretOffset.Peek(), 0, model.GetValueLength());
        if (_editor?.GetPosition() is { } curPos)
        {
            offset = model.GetOffsetAt(curPos);
        }
        var insertPos = model.GetPositionAt(offset);
        var result = doc.ApplyEdits(new EditorDocumentEditBatch(
            doc.Version,
            [new EditorDocumentEdit(insertPos, insertPos, text)]));
        if (result.Applied)
        {
            int nextOff = Math.Clamp(offset + text.Length, 0, model.GetValueLength());
            _caretOffset.Value = nextOff;
            if (_editor is not null)
            {
                _editor.SetPosition(model.GetPositionAt(nextOff));
            }
        }
    }

    /// <summary>Forces re-evaluation and diagnostic synchronization against the current text and variables.</summary>
    public FormulaEvaluationResult EvaluateNow()
    {
        var doc = EnsureDocument();
        return EvaluateAndApplyDiagnostics(doc, doc.GetText());
    }

    protected override void OnMount()
    {
        var doc = EnsureDocument();
        WireDocument(doc);
        EvaluateAndApplyDiagnostics(doc, doc.GetText());
    }

    protected override void OnUnmount()
    {
        UnwireDocument();
        _completionRegistration?.Dispose();
        _completionRegistration = null;
        _signatureRegistration?.Dispose();
        _signatureRegistration = null;
        _editor = null;
        _document?.Dispose();
        _document = null;
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var doc = EnsureDocument();
        WireDocument(doc);

        string contextKey = ComputeContextKey();
        string? propValue = Value;

        UseEffect(() =>
        {
            bool needsEval = false;
            if (propValue is not null && !string.Equals(propValue, _lastAppliedPropValue, StringComparison.Ordinal))
            {
                _lastAppliedPropValue = propValue;
                if (!string.Equals(doc.GetText(), propValue, StringComparison.Ordinal))
                {
                    _suppressDocSync = true;
                    try
                    {
                        var endPos = doc.Model.GetPositionAt(doc.Model.GetValueLength());
                        doc.ApplyEdits(new EditorDocumentEditBatch(
                            doc.Version,
                            [new EditorDocumentEdit(new TextPosition(1, 1), endPos, propValue)]));
                    }
                    finally
                    {
                        _suppressDocSync = false;
                    }
                }
                needsEval = true;
            }
            if (!string.Equals(contextKey, _lastContextKey, StringComparison.Ordinal))
            {
                _lastContextKey = contextKey;
                needsEval = true;
            }
            if (needsEval)
            {
                EvaluateAndApplyDiagnostics(doc, doc.GetText());
                _revision.Value = _revision.Peek() + 1;
            }
            return null;
        }, propValue, contextKey);

        doc.IsReadOnly = ReadOnly;
        var eval = _lastEvaluation;
        int caret = _caretOffset.Value;
        string currentText = doc.GetText();
        var activeBracket = FormulaEngine.FindMatchingBracket(currentText, caret);
        var activeCall = FormulaEngine.GetActiveCall(currentText, caret);

        var children = new NodeList(5);

        // 1. Header bar with fx badge + active signature hint + bracket match indicator
        children.Add(BuildHeaderBar(activeCall, activeBracket));

        // 2. Embedded CodeEditor with Monarch "formula" highlighting + real-time diagnostics squiggles
        var editor = EnsureEditor(doc);
        editor.IsReadOnly = ReadOnly;
        var editorFrame = new Div
        {
            Class = ArcFormulaParts.Cn(
                "relative w-full overflow-hidden border-y border-border bg-background",
                !eval.Success ? "border-b-danger/60" : null),
            Style = $"height: {EditorHeight}; min-height: 56px;",
            Children = [editor],
        };
        editorFrame.Attributes["data-slot"] = "arc-formula-editor-surface";
        children.Add(editorFrame);

        // 3. Error message bar
        if (ShowErrorBar && eval.Diagnostics.Count > 0)
        {
            children.Add(BuildErrorBar(doc, eval.Diagnostics));
        }

        // 4. Live evaluation preview bar
        if (ShowPreviewBar)
        {
            children.Add(BuildPreviewBar(eval));
        }

        // 5. Variable & Function insertion picker panel
        if (ShowPickerPanel)
        {
            children.Add(BuildPickerPanel());
        }

        var root = new Div
        {
            Role = Role.Group,
            Class = ArcFormulaParts.Cn(
                "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting",
                Class),
            Children = children,
        };
        if (Rest is { Count: > 0 })
        {
            root.MergeAttributes(Rest);
        }
        root.Attributes["data-slot"] = "arc-formula-editor";
        root.Attributes["aria-label"] = AriaLabel;
        root.Attributes["aria-invalid"] = eval.Success ? "false" : "true";
        root.Attributes["data-valid"] = eval.Success ? "true" : "false";
        root.Attributes["data-readonly"] = ReadOnly ? "true" : "false";
        return root;
    }

    private Node BuildHeaderBar(FormulaActiveCall? activeCall, FormulaBracketPair? activeBracket)
    {
        var left = new NodeList(2)
        {
            new Span("fx")
            {
                Class = "inline-flex h-5 items-center justify-center rounded-control bg-accent-subtle px-1.5 font-mono text-xs font-bold italic text-accent",
            },
            new UIText("Formula")
            {
                Class = "text-xs font-semibold text-foreground",
            },
        };

        var right = new NodeList(2);
        if (activeCall is { } call && FormulaFunctions.TryGet(call.FunctionName, out var fnInfo))
        {
            var sigBadge = new Span(fnInfo.Signature)
            {
                Class = "truncate rounded-control border border-border-subtle bg-surface px-2 py-0.5 font-mono text-[11px] text-secondary",
            };
            sigBadge.Attributes["data-slot"] = "arc-formula-signature-bar";
            sigBadge.Attributes["data-function"] = fnInfo.Name;
            sigBadge.Attributes["data-active-param"] = call.ActiveParameter.ToString(CultureInfo.InvariantCulture);
            right.Add(sigBadge);
        }

        if (activeBracket is { } bp)
        {
            var matchBadge = new Span($"( ) {bp.OpenIndex}..{bp.CloseIndex}")
            {
                Class = "shrink-0 rounded-control border border-accent/40 bg-accent-subtle px-1.5 py-0.5 font-mono text-[10px] font-medium text-accent",
            };
            matchBadge.Attributes["data-slot"] = "arc-formula-bracket-match";
            matchBadge.Attributes["data-open"] = bp.OpenIndex.ToString(CultureInfo.InvariantCulture);
            matchBadge.Attributes["data-close"] = bp.CloseIndex.ToString(CultureInfo.InvariantCulture);
            right.Add(matchBadge);
        }

        var header = new Div
        {
            Class = "flex h-8 shrink-0 items-center justify-between gap-2 bg-surface-muted/70 px-2.5",
            Children =
            [
                new Div { Class = "flex items-center gap-2 shrink-0", Children = left },
                new Div { Class = "flex min-w-0 items-center gap-1.5", Children = right },
            ],
        };
        header.Attributes["data-slot"] = "arc-formula-header";
        return header;
    }

    private Node BuildErrorBar(EditorDocument doc, IReadOnlyList<FormulaDiagnostic> diagnostics)
    {
        var items = new NodeList(diagnostics.Count);
        for (int i = 0; i < diagnostics.Count; i++)
        {
            var d = diagnostics[i];
            int safeOff = Math.Clamp(d.Start, 0, doc.Model.GetValueLength());
            var pos = doc.Model.GetPositionAt(safeOff);
            bool isErr = d.Severity == CodeEditorDiagnosticSeverity.Error;

            var row = new Div
            {
                Key = "diag-" + i.ToString(CultureInfo.InvariantCulture),
                Class = ArcFormulaParts.Cn(
                    "flex items-center gap-2 text-xs",
                    isErr ? "text-danger" : "text-warning"),
                Children =
                [
                    new Span($"L{pos.LineNumber}:{pos.Column}")
                    {
                        Class = "shrink-0 font-mono text-[10px] font-semibold opacity-80",
                    },
                    new UIText(d.Message) { Class = "min-w-0 flex-1 truncate" },
                    !string.IsNullOrEmpty(d.Code)
                        ? new Span(d.Code) { Class = "shrink-0 rounded-[4px] border border-current/30 px-1 py-px font-mono text-[9px] font-medium" }
                        : new Span(string.Empty),
                ],
            };
            row.Attributes["data-slot"] = "arc-formula-diagnostic";
            row.Attributes["data-severity"] = d.Severity.ToString().ToLowerInvariant();
            items.Add(row);
        }

        var bar = new Div
        {
            Role = Role.Alert,
            Class = "flex flex-col gap-1 border-b border-border bg-danger-subtle/50 px-3 py-1.5",
            Children = items,
        };
        bar.Attributes["data-slot"] = "arc-formula-error-bar";
        bar.Attributes["aria-live"] = "polite";
        return bar;
    }

    private Node BuildPreviewBar(FormulaEvaluationResult eval)
    {
        bool isError = !eval.Success || eval.Value.IsError;
        string displayValue = isError ? eval.Value.TextValue : eval.Value.ToDisplayString();
        string typeName = eval.InferredType.ToString();

        var preview = new Div
        {
            Role = Role.Status,
            Class = ArcFormulaParts.Cn(
                "flex min-h-[30px] items-center justify-between gap-3 px-3 py-1 text-xs",
                isError ? "bg-danger-subtle/30 text-danger" : "bg-surface-muted/40 text-foreground"),
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-2",
                    Children =
                    [
                        new Span("Preview")
                        {
                            Class = "shrink-0 text-[10px] font-semibold uppercase tracking-wide text-muted",
                        },
                        new Span(displayValue)
                        {
                            Class = "truncate font-mono text-xs font-medium",
                        },
                    ],
                },
                new Span(typeName)
                {
                    Class = ArcFormulaParts.Cn(
                        "shrink-0 rounded-pill border px-2 py-0.5 font-mono text-[10px] font-semibold",
                        isError
                            ? "border-danger/40 bg-danger-subtle text-danger"
                            : "border-border-subtle bg-surface text-secondary"),
                },
            ],
        };
        preview.Attributes["data-slot"] = "arc-formula-preview";
        preview.Attributes["data-value"] = eval.Value.AsString();
        preview.Attributes["data-type"] = typeName.ToLowerInvariant();
        preview.Attributes["aria-live"] = "polite";
        return preview;
    }

    private Node BuildPickerPanel()
    {
        string activeTab = _pickerTab.Value;
        string filter = _pickerFilter.Value.Trim();

        var tabBar = new Div
        {
            Role = Role.TabList,
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-2 py-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1",
                    Children =
                    [
                        PickerTabButton("Functions", "functions", activeTab == "functions"),
                        PickerTabButton("Variables", "variables", activeTab == "variables"),
                    ],
                },
                new Input
                {
                    Value = _pickerFilter.Value,
                    Placeholder = activeTab == "functions" ? "Filter functions..." : "Filter variables...",
                    Class = "h-6 w-[160px] rounded-control border border-border bg-background px-2 text-[11px] text-foreground outline-none focus-visible:ring-1 focus-visible:ring-focus-ring",
                    OnInput = e => _pickerFilter.Value = e.Value ?? string.Empty,
                },
            ],
        };

        var items = new NodeList();
        if (activeTab == "variables")
        {
            var vars = GetEffectiveVariables();
            for (int i = 0; i < vars.Count; i++)
            {
                var v = vars[i];
                if (!string.IsNullOrEmpty(filter)
                    && !v.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    && (v.Description is null || !v.Description.Contains(filter, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }
                string insertName = v.Name;
                string sampleText = SampleValues is not null && SampleValues.TryGetValue(v.Name, out var sv)
                    ? sv.ToDisplayString()
                    : v.SampleValue is { } defVal ? defVal.ToDisplayString() : v.Type.ToString();

                var btn = new UIButton
                {
                    Key = "var-" + v.Name,
                    Disabled = ReadOnly,
                    Class = "inline-flex items-center gap-1.5 rounded-control border border-border-subtle bg-background px-2 py-1 text-[11px] text-foreground transition-colors cursor-pointer hover:border-accent hover:bg-accent-subtle/40 focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                    OnClick = e =>
                    {
                        if (e.DefaultPrevented || ReadOnly) return;
                        InsertToken(insertName);
                    },
                    Children =
                    [
                        new Span(v.Name) { Class = "font-mono font-semibold text-foreground" },
                        new Span(sampleText) { Class = "font-mono text-[10px] text-muted" },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-formula-picker-item";
                btn.Attributes["data-picker-kind"] = "variable";
                btn.Attributes["data-token"] = insertName;
                btn.Attributes["aria-label"] = $"Insert variable {v.Name}";
                items.Add(btn);
            }
            if (items.Count == 0)
            {
                items.Add(new UIText("No variables available") { Class = "text-[11px] text-muted px-1" });
            }
        }
        else
        {
            var fns = FormulaFunctions.All;
            for (int i = 0; i < fns.Count; i++)
            {
                var fn = fns[i];
                if (!string.IsNullOrEmpty(filter)
                    && !fn.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    && !fn.Summary.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    && !fn.Category.Contains(filter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string insertSnippet = fn.Name + "(";
                var btn = new UIButton
                {
                    Key = "fn-" + fn.Name,
                    Disabled = ReadOnly,
                    Class = "inline-flex items-center gap-1.5 rounded-control border border-border-subtle bg-background px-2 py-1 text-[11px] text-foreground transition-colors cursor-pointer hover:border-accent hover:bg-accent-subtle/40 focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                    OnClick = e =>
                    {
                        if (e.DefaultPrevented || ReadOnly) return;
                        InsertToken(insertSnippet);
                    },
                    Children =
                    [
                        new Span(fn.Name) { Class = "font-mono font-semibold text-accent" },
                        new Span(fn.Category) { Class = "text-[10px] text-muted" },
                    ],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["title"] = $"{fn.Signature} — {fn.Summary}";
                btn.Attributes["data-slot"] = "arc-formula-picker-item";
                btn.Attributes["data-picker-kind"] = "function";
                btn.Attributes["data-token"] = fn.Name;
                btn.Attributes["aria-label"] = $"Insert function {fn.Name}";
                items.Add(btn);
            }
        }

        var panel = new Div
        {
            Role = Role.Region,
            Class = "flex flex-col border-t border-border bg-surface",
            Children =
            [
                tabBar,
                new Div
                {
                    Role = Role.TabPanel,
                    Class = "flex max-h-[112px] flex-wrap items-center gap-1.5 overflow-y-auto p-2",
                    Children = items,
                },
            ],
        };
        panel.Attributes["data-slot"] = "arc-formula-picker";
        panel.Attributes["aria-label"] = "Formula function and variable picker";
        return panel;
    }

    private Node PickerTabButton(string label, string id, bool selected)
    {
        var btn = new UIButton
        {
            Role = Role.Tab,
            Class = ArcFormulaParts.Cn(
                "inline-flex h-6 items-center rounded-control border px-2 text-[11px] font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                selected
                    ? "border-accent/40 bg-accent-subtle text-accent font-semibold"
                    : "border-transparent bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground"),
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                _pickerTab.Value = id;
            },
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-selected"] = selected ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-formula-picker-tab";
        btn.Attributes["data-tab"] = id;
        return btn;
    }

    private EditorDocument EnsureDocument()
    {
        if (_document is { IsDisposed: false } existing)
        {
            return existing;
        }

        string initial = Value ?? DefaultValue;
        _lastAppliedPropValue = Value;
        int id = Interlocked.Increment(ref s_nextDocId);
        var doc = new EditorDocument(new Uri($"inmemory://formula/{id}.fx"), initial, "formula");
        doc.IsReadOnly = ReadOnly;
        _document = doc;
        _lastEvaluation = FormulaEngine.Evaluate(initial, SampleValues, Variables, AllowUnknownVariables);
        _lastContextKey = ComputeContextKey();
        return doc;
    }

    private CodeEditor EnsureEditor(EditorDocument doc)
    {
        if (_editor is not null)
        {
            return _editor;
        }

        var editor = new CodeEditor(doc)
        {
            ShowMinimap = false,
            ShowLineNumbers = false,
            WordWrap = true,
            IsReadOnly = ReadOnly,
            BracketPairColorizationEnabled = true,
            QuickSuggestions = true,
            SuggestOnTriggerCharacters = true,
            TabSize = 2,
            Class = "w-full h-full",
            OnCursorPositionChanged = args =>
            {
                if (_document is { IsDisposed: false } d)
                {
                    int off = d.Model.GetOffsetAt(args.Position);
                    if (_caretOffset.Peek() != off)
                    {
                        _caretOffset.Value = off;
                    }
                }
            },
        };
        _editor = editor;
        return editor;
    }

    private void WireDocument(EditorDocument doc)
    {
        if (_documentWired) return;
        _documentWired = true;
        doc.ContentChanged += HandleDocumentContentChanged;
        _completionRegistration = doc.RegisterCompletionProvider(new FormulaCompletionProvider(this), "formula");
        _signatureRegistration = doc.RegisterSignatureHelpProvider(new FormulaSignatureHelpProvider(this));
    }

    private void UnwireDocument()
    {
        if (!_documentWired) return;
        _documentWired = false;
        if (_document is { IsDisposed: false } doc)
        {
            doc.ContentChanged -= HandleDocumentContentChanged;
        }
    }

    private void HandleDocumentContentChanged(EditorDocumentContentChangedEvent _)
    {
        if (_document is not { IsDisposed: false } doc) return;
        string text = doc.GetText();
        EvaluateAndApplyDiagnostics(doc, text);
        if (!_suppressDocSync)
        {
            OnValueChange?.Invoke(text);
        }
        if (IsMounted)
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    private FormulaEvaluationResult EvaluateAndApplyDiagnostics(EditorDocument doc, string text)
    {
        var result = FormulaEngine.Evaluate(text, SampleValues, Variables, AllowUnknownVariables);
        _lastEvaluation = result;

        if (result.Diagnostics.Count == 0)
        {
            doc.ClearDiagnostics(DiagnosticsOwner);
        }
        else
        {
            var mapped = new List<CodeEditorDiagnostic>(result.Diagnostics.Count);
            int maxLen = doc.Model.GetValueLength();
            for (int i = 0; i < result.Diagnostics.Count; i++)
            {
                var d = result.Diagnostics[i];
                int startOff = Math.Clamp(d.Start, 0, maxLen);
                int endOff = Math.Clamp(d.Start + Math.Max(1, d.Length), startOff, maxLen);
                var startPos = doc.Model.GetPositionAt(startOff);
                var endPos = doc.Model.GetPositionAt(endOff);
                if (endPos == startPos && endPos.Column == startPos.Column)
                {
                    endPos = new TextPosition(startPos.LineNumber, startPos.Column + 1);
                }
                mapped.Add(new CodeEditorDiagnostic(
                    new TextRange(startPos, endPos),
                    d.Message,
                    d.Severity,
                    d.Code,
                    "formula"));
            }
            doc.SetDiagnostics(mapped, DiagnosticsOwner);
        }

        OnEvaluationChange?.Invoke(result);
        return result;
    }

    private List<FormulaVariable> GetEffectiveVariables()
    {
        var result = new List<FormulaVariable>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (Variables is not null)
        {
            for (int i = 0; i < Variables.Count; i++)
            {
                var v = Variables[i];
                if (!string.IsNullOrWhiteSpace(v.Name) && seen.Add(v.Name))
                {
                    result.Add(v);
                }
            }
        }
        if (SampleValues is not null)
        {
            foreach (var kv in SampleValues)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key) && seen.Add(kv.Key))
                {
                    result.Add(new FormulaVariable(kv.Key, kv.Value.Kind, SampleValue: kv.Value));
                }
            }
        }
        return result;
    }

    private IReadOnlyList<CodeEditorCompletionItem> BuildCompletions(string text, int offset)
    {
        int safeOff = Math.Clamp(offset, 0, text.Length);
        int wordStart = safeOff;
        while (wordStart > 0 && (char.IsLetterOrDigit(text[wordStart - 1]) || text[wordStart - 1] is '_' or '$' or '.'))
        {
            wordStart--;
        }
        string prefix = wordStart < safeOff ? text.Substring(wordStart, safeOff - wordStart) : string.Empty;

        var items = new List<CodeEditorCompletionItem>();

        var vars = GetEffectiveVariables();
        for (int i = 0; i < vars.Count; i++)
        {
            var v = vars[i];
            if (prefix.Length > 0 && !v.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && !v.Name.Contains(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            string detail = SampleValues is not null && SampleValues.TryGetValue(v.Name, out var sv)
                ? $"{v.Type} = {sv.ToDisplayString()}"
                : v.Type.ToString();
            items.Add(new CodeEditorCompletionItem
            {
                Label = v.Name,
                InsertText = v.Name,
                Kind = CodeEditorCompletionKind.Variable,
                Detail = detail,
                Documentation = v.Description,
                SourceTag = CodeEditorCompletionSources.Local,
            });
        }

        var fns = FormulaFunctions.All;
        for (int i = 0; i < fns.Count; i++)
        {
            var fn = fns[i];
            if (prefix.Length > 0 && !fn.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            items.Add(new CodeEditorCompletionItem
            {
                Label = fn.Name,
                InsertText = fn.Name + "(",
                Kind = CodeEditorCompletionKind.Function,
                Detail = fn.Signature,
                Documentation = fn.Summary,
                SourceTag = CodeEditorCompletionSources.Local,
            });
        }

        return items;
    }

    private static CodeEditorSignatureHelp? BuildSignatureHelp(string text, int offset)
    {
        if (FormulaEngine.GetActiveCall(text, offset) is not { } call)
        {
            return null;
        }
        if (!FormulaFunctions.TryGet(call.FunctionName, out var info))
        {
            return null;
        }

        var paramInfos = new List<CodeEditorParameterInformation>(info.Parameters.Count);
        for (int i = 0; i < info.Parameters.Count; i++)
        {
            var p = info.Parameters[i];
            paramInfos.Add(new CodeEditorParameterInformation($"{p.Name}: {p.Type}", p.Description));
        }
        int activeParam = info.Parameters.Count == 0
            ? 0
            : Math.Clamp(call.ActiveParameter, 0, info.Parameters.Count - 1);

        var sig = new CodeEditorSignatureInformation(
            info.Signature,
            info.Summary,
            paramInfos,
            activeParam);
        return new CodeEditorSignatureHelp([sig], ActiveSignature: 0, ActiveParameter: activeParam);
    }

    private string ComputeContextKey()
    {
        int hash = AllowUnknownVariables ? 1 : 0;
        if (Variables is not null)
        {
            for (int i = 0; i < Variables.Count; i++)
            {
                hash = HashCode.Combine(hash, Variables[i].Name, Variables[i].Type);
            }
        }
        if (SampleValues is not null)
        {
            foreach (var kv in SampleValues)
            {
                hash = HashCode.Combine(hash, kv.Key, kv.Value);
            }
        }
        return hash.ToString(CultureInfo.InvariantCulture);
    }

    private sealed class FormulaCompletionProvider(FormulaEditor owner) : ICodeEditorCompletionProvider
    {
        public string ProviderId => "formula-completion";
        public IReadOnlyList<string> TriggerCharacters { get; } = ["(", ",", ".", "="];

        public ValueTask<IReadOnlyList<CodeEditorCompletionItem>?> ProvideCompletionsAsync(
            EditorDocument document,
            CodeEditorCompletionContext context,
            CancellationToken cancellationToken)
        {
            int offset = document.Model.GetOffsetAt(context.Position);
            return ValueTask.FromResult<IReadOnlyList<CodeEditorCompletionItem>?>(owner.BuildCompletions(document.GetText(), offset));
        }
    }

    private sealed class FormulaSignatureHelpProvider(FormulaEditor owner) : ICodeEditorSignatureHelpProvider
    {
        public IReadOnlyList<string> TriggerCharacters { get; } = ["(", ","];
        public IReadOnlyList<string> RetriggerCharacters { get; } = [","];

        public ValueTask<CodeEditorSignatureHelp?> ProvideSignatureHelpAsync(
            EditorDocument document,
            TextPosition position,
            string? triggerCharacter,
            bool isRetrigger,
            CancellationToken cancellationToken)
        {
            int offset = document.Model.GetOffsetAt(position);
            return ValueTask.FromResult(owner.GetSignatureHelpAt(offset));
        }
    }
}

internal static class ArcFormulaParts
{
    public static string Cn(string? a, string? b = null, string? c = null)
    {
        if (string.IsNullOrEmpty(b) && string.IsNullOrEmpty(c)) return a ?? string.Empty;
        if (string.IsNullOrEmpty(c)) return string.IsNullOrEmpty(a) ? b! : a + " " + b;
        return AwAUI.Tailwind.TailwindMerge.Cn(a, b, c);
    }
}
