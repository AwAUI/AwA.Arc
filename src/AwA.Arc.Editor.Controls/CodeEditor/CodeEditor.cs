using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Commands;
using AwA.Arc.Editor.Config;
using AwA.Arc.Editor.Contrib;
using AwA.Arc.Editor.Cursor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.Services;
using AwA.Arc.Editor.Standalone;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditCommand = AwA.Arc.Editor.Commands.ICommand;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;
using PlatformCommand = AwA.Arc.Editor.Platform.Command;

namespace AwA.Arc;

/// <summary>
/// Full Monaco-architecture code editor control for AwAUI: piece tree buffer with undo/redo, 89 built-in Monarch
/// languages, multi-cursor, auto-closing pairs &amp; auto-indent, word wrap, 5-layer self-drawn viewport with ASCII
/// <c>GlyphRun</c> fast path, Wave 0 IME composition, minimap, overview ruler, sticky scroll, folding, find/replace,
/// snippets, language feature overlays, and LSP integration.
/// </summary>
public sealed partial class CodeEditor : Component, IEditorActionHost, IContextKeyServiceProvider, ICodeEditorService, IServicesAccessor
{
    private static readonly MonospaceLineBreaksComputerFactory s_sharedLineBreaksFactory = new(
        WrappingOptions.WordWrapBreakBeforeCharacters,
        WrappingOptions.WordWrapBreakAfterCharacters);
    private static readonly IReadOnlyList<string> s_defaultMonoFonts =
        ["JetBrains Mono", "SF Mono", "Menlo", "Cascadia Code", "Consolas", "monospace"];
    private static int s_nextEditorId;

    private readonly int _editorId = Interlocked.Increment(ref s_nextEditorId);
    private readonly State<int> _overlayVersion = new(0);
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _bgRef = new();
    private readonly Ref<Element> _selRef = new();
    private readonly Ref<Element> _textRef = new();
    private readonly Ref<Element> _decoRef = new();
    private readonly Ref<Element> _cursorRef = new();
    private readonly Ref<Element> _gutterRef = new();
    private readonly Ref<Element> _minimapRef = new();
    private readonly Ref<Element> _overviewRef = new();
    private readonly Ref<Element> _scrollRef = new();

    private readonly Dictionary<string, Func<Node?>> _overlaySlots = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CodeEditorAction> _actions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EditorCommand> _editorCommands = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EditorContributionDescription> _pendingContributions = new(StringComparer.Ordinal);
    private readonly List<(string Id, ICodeEditorContribution Instance)> _contributionInstances = [];
    private readonly bool[] _finishedInstantiation = new bool[4];

    private readonly Emitter<string> _onWillType = new();
    private readonly Emitter<string> _onDidType = new();
    private readonly Emitter<TextRange> _onDidPaste = new();
    private readonly Emitter<CursorStateChangedEvent> _onDidChangeCursorSelection = new();
    private readonly Emitter<ScrollChangedEvent> _onDidScrollChange = new();
    private readonly Emitter<ModelContentChangedEvent> _onDidChangeModelContent = new();
    private readonly Emitter<ModelDecorationsChangedEvent> _onDidChangeModelDecorations = new();
    private readonly Emitter<ModelLanguageChangedEvent> _onDidChangeModelLanguage = new();
    private readonly Emitter<ModelOptionsChangedEvent> _onDidChangeModelOptions = new();
    private readonly Emitter<ModelTokensChangedEvent> _onDidChangeModelTokens = new();
    private readonly Emitter<ContentSizeChangedEvent> _onDidContentSizeChange = new();
    private readonly Emitter<bool> _onDidChangeTextFocus = new();
    private readonly Emitter<EditorViewModel> _onDidChangeViewModel = new();
    private readonly Emitter<Size> _onDidLayoutChange = new();
    private readonly Emitter<object?> _onDidChangeViewZones = new();
    private readonly Emitter<object?> _onDidChangeHiddenAreas = new();
    private readonly Emitter<CodeEditorMouseEvent> _onMouseDown = new();
    private readonly Emitter<CodeEditorMouseEvent> _onMouseUp = new();
    private readonly Emitter<CodeEditorMouseEvent> _onMouseMove = new();
    private readonly Emitter<PointerEvent> _onMouseLeave = new();
    private readonly Emitter<KeyEvent> _onKeyDown = new();
    private readonly Emitter<object?> _onPointerDragEnded = new();

    private readonly IDisposable? _markerDecorationsRegistration;
    private CodeEditorModeContext? _modeContext;
    private readonly CodeEditorSurface _surface;
    private readonly IContextKey<bool> _editorTextFocusKey;
    private readonly IContextKey<bool> _textInputFocusKey;
    private readonly IContextKey<bool> _editorFocusKey;
    private readonly IContextKey<bool> _editorReadOnlyKey;
    private readonly IContextKey<bool> _editorHasSelectionKey;
    private readonly IContextKey<bool> _editorHasMultipleSelectionsKey;

    private readonly HashSet<string> _registeredBuiltInLanguages = new(StringComparer.OrdinalIgnoreCase);
    private IAttachedView? _attachedView;
    private ViewEventHandler? _revealHandler;
    private CommandService? _commandService;
    private bool _syncingText;
    private bool _textDirty;
    private string _text = string.Empty;
    private bool _attached;
    private bool _contributionsInitialized;
    private bool _textFocused;
    private bool _canUndo;
    private bool _canRedo;
    private int _lastPrimaryLine = -1;
    private string _lastPropText = string.Empty;
    private string _lastPropLang = LanguageIds.PlaintextLanguageId;
    private bool _lastPropReadOnly;
    private int _lastPropTabSize = 4;
    private bool _lastPropInsertSpaces = true;
    private bool _lastPropWordWrap;
    private bool _lastPropShowLineNumbers = true;
    private bool _lastPropShowMinimap = true;
    private bool _lastPropShowIndentGuides = true;
    private bool _lastPropSmoothScrolling;
    private ArcDesignTokens? _lastTokens;

    internal static UndoRedoService CreateDocumentHistory() => new(new NoDialogs(), new NoNotifications());

    public EditorDocument? Document { get; }

    public CodeEditor() : this(null) { }

    /// <summary>Creates an independent view over a caller-owned document, or a standalone editor for null.</summary>
    public CodeEditor(EditorDocument? document)
    {
        document?.EnsureOpen();
        Document = document;
        LanguageServices = document?.Services ?? new LanguageServices();

        UpdateTokenTheme(ArcThemeManager.Peek().Appearance == ArcAppearance.Dark);

        CommandsRegistry = new CommandsRegistry();
        KeybindingsRegistry = new KeybindingsRegistry(CommandsRegistry);
        CoreCommandsRegistration.Register(CommandsRegistry, KeybindingsRegistry);
        ContextKeyService = new ContextKeyService();

        _editorTextFocusKey = EditorContextKeys.EditorTextFocus.BindTo(ContextKeyService);
        _textInputFocusKey = EditorContextKeys.TextInputFocus.BindTo(ContextKeyService);
        _editorFocusKey = EditorContextKeys.Focus.BindTo(ContextKeyService);
        _editorReadOnlyKey = EditorContextKeys.ReadOnly.BindTo(ContextKeyService);
        _editorHasSelectionKey = EditorContextKeys.HasNonEmptySelection.BindTo(ContextKeyService);
        _editorHasMultipleSelectionsKey = EditorContextKeys.HasMultipleSelections.BindTo(ContextKeyService);

        if (document is null)
        {
            var idleScheduler = new IdleScheduler(
                runWhenIdle: callback => ScheduleIdleCallback(TimeSpan.FromMilliseconds(1), callback),
                runAfter: ScheduleIdleCallback);
            Model = new TextModel(string.Empty, LanguageIds.PlaintextLanguageId,
                TextModelCreationOptions.Default, CreateDocumentHistory(),
                associatedResource: new Uri($"inmemory://model/{_editorId}"),
                languageIdCodec: LanguageServices.LanguageService.Codec,
                tokenizationRegistry: LanguageServices.TokenizationRegistry, scheduler: idleScheduler);
            MarkerService = new MarkerService();
            MarkerDecorationsService = new MarkerDecorationsService(MarkerService, LanguageConfigurationService);
            _markerDecorationsRegistration = MarkerDecorationsService.AddModel(Model);
            SubscribeToModel();
        }
        else
        {
            Model = document.Model;
            MarkerService = document.Markers;
            MarkerDecorationsService = document.Decorations;
            _registeredBuiltInLanguages = document.RegisteredLanguages;
            LanguageId = document.LanguageId;
            _textDirty = true;
        }
        _onDidChangeCursorSelection.Add(RaiseCursorEvents);

        DecorationStyles.Changed += () => _surface?.InvalidateLayers(CodeEditorLayers.Background | CodeEditorLayers.Text | CodeEditorLayers.Decorations | CodeEditorLayers.Gutter);
        Gutter.LayoutChanged += () => { if (_attached || Document is null) _surface?.UpdateConfiguration(); };
        Gutter.Invalidated += () => _surface?.InvalidateLayers(CodeEditorLayers.Gutter);
        InitializeDebugGutter();

        _surface = new CodeEditorSurface(this);
        if (document is null) _surface.UpdateConfiguration();
        RegisterEditorCommands(CodeEditorContributions.EditorCommands);
    }

    private void SubscribeToModel()
    {
        Model.DidChangeContent += OnModelContentChanged;
        Model.DidChangeLanguage += OnModelLanguageChanged;
        _modeContext = new CodeEditorModeContext(Model, ContextKeyService, LanguageFeatures);
    }

    // ---- Public Props (100% parity with TKCode.Arc.CodeEditor) ----

    public string Text
    {
        get
        {
            if (_textDirty && !Model.IsDisposed())
            {
                _text = Model.GetValue();
                _textDirty = false;
            }
            return _text;
        }
        set
        {
            if (Document is not null) throw new InvalidOperationException("A document-bound view cannot bind Text.");
            _text = value ?? string.Empty;
            _textDirty = false;
        }
    }
    public string LanguageId { get; set; } = LanguageIds.PlaintextLanguageId;
    public bool IsReadOnly { get; set; }
    public int TabSize { get; set; } = 4;
    public bool InsertSpaces { get; set; } = true;
    public bool WordWrap { get; set; }
    public bool ShowLineNumbers { get; set; } = true;
    public bool ShowMinimap { get; set; } = true;
    public bool ShowIndentGuides { get; set; } = true;
    public bool SmoothScrolling { get; set; }
    public bool StickyScroll { get; set; } = true;
    public int StickyScrollMaxLineCount { get; set; } = 5;
    public bool ColorDecorators { get; set; } = true;
    public bool FormatOnType { get; set; }
    public bool FormatOnPaste { get; set; }
    public bool LinkedEditing { get; set; }
    public bool SemanticHighlighting { get; set; } = true;
    public double FontSize { get; set; } = 13.5;
    public IReadOnlyList<string>? FontFamily { get; set; }
    public string? Class { get; set; }
    public string? InlineStyle { get; set; }

    public Action<CodeEditor>? OnReady { get; set; }
    public Action<string>? OnTextChanged { get; set; }
    public Action<CodeEditorCursorPositionChangedEventArgs>? OnCursorPositionChanged { get; set; }
    public Action<CodeEditorCursorSelectionChangedEventArgs>? OnCursorSelectionChanged { get; set; }
    public Action? OnUndoRedoStateChanged { get; set; }

    /// <summary>
    /// Optional host handler for multi-file workspace edits produced by code actions or symbol rename.
    /// When set, replaces the editor's local single-document fallback applier.
    /// </summary>
    public Func<CodeEditorWorkspaceEdit, string, CancellationToken, Task<bool>>? ExternalWorkspaceEditHandler { get; set; }

    /// <summary>
    /// Optional host handler for commands attached to code actions.
    /// When set, replaces the editor's local command dispatch for code action commands.
    /// </summary>
    public Func<CodeEditorCommand, CancellationToken, Task<bool>>? ExternalCommandHandler { get; set; }

    /// <summary>True while the code action quick-fix menu is currently open in this view.</summary>
    public bool IsCodeActionOpen => GetContribution<CodeActionController>(CodeActionController.Id)?.IsOpen == true;

    /// <summary>True while the inline symbol rename input is currently open in this view.</summary>
    public bool IsRenameOpen => GetContribution<RenameController>(RenameController.Id)?.IsOpen == true;

    /// <summary>Triggers the code action menu (equivalent to Ctrl+. / Quick Fix).</summary>
    public Task TriggerCodeActionAsync()
    {
        if (!_attached || IsEffectiveReadOnly) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<CodeActionController>(CodeActionController.Id)?.ShowAsync(CodeActionTriggerType.Invoke)
            ?? Task.CompletedTask;
    }

    /// <summary>Closes the code action menu if currently open.</summary>
    public void HideCodeAction() => GetContribution<CodeActionController>(CodeActionController.Id)?.Hide();

    /// <summary>Applies the open code action at <paramref name="index"/>.</summary>
    public Task<bool> ApplyCodeActionAsync(int index) =>
        GetContribution<CodeActionController>(CodeActionController.Id)?.ApplyIndexAsync(index)
        ?? Task.FromResult(false);

    /// <summary>Triggers inline symbol rename at the primary cursor (equivalent to F2).</summary>
    public Task TriggerRenameAsync()
    {
        if (!_attached || IsEffectiveReadOnly) return Task.CompletedTask;
        OnBeforeInteractionEvent();
        return GetContribution<RenameController>(RenameController.Id)?.StartAsync()
            ?? Task.CompletedTask;
    }

    /// <summary>Commits the active inline symbol rename with <paramref name="newName"/> (or the current input text).</summary>
    public Task<bool> CommitRenameAsync(string? newName = null) =>
        GetContribution<RenameController>(RenameController.Id)?.CommitAsync(newName)
        ?? Task.FromResult(false);

    /// <summary>Cancels the active inline symbol rename if open.</summary>
    public void CancelRename() => GetContribution<RenameController>(RenameController.Id)?.Cancel();

    public event EventHandler? TextChanged;
    public event EventHandler<CodeEditorCursorPositionChangedEventArgs>? CursorPositionChanged;
    public event EventHandler<CodeEditorCursorSelectionChangedEventArgs>? CursorSelectionChanged;
    public event EventHandler? UndoRedoStateChanged;

    public bool CanUndo => _canUndo;
    public bool CanRedo => _canRedo;

    internal IReadOnlyList<string> EffectiveFontFamilies => FontFamily is { Count: > 0 } f ? f : s_defaultMonoFonts;
    internal TextModel Model { get; }
    internal EditorViewModel? ViewModel { get; private set; }
    internal ViewModelConfiguration? Configuration { get; private set; }
    internal CodeEditorSurface Surface => _surface;
    internal LanguageServices LanguageServices { get; }
    internal LanguageConfigurationService LanguageConfigurationService => LanguageServices.LanguageConfigurationService;
    internal LanguageIdCodec LanguageIdCodec => LanguageServices.LanguageService.Codec;
    internal TokenizationRegistry<ITokenizationSupport> TokenizationRegistry => LanguageServices.TokenizationRegistry;
    internal CommandsRegistry CommandsRegistry { get; }
    internal KeybindingsRegistry KeybindingsRegistry { get; }
    internal ContextKeyService ContextKeyService { get; }
    internal LanguageFeatures LanguageFeatures => LanguageServices.LanguageFeatures;
    internal MarkerService MarkerService { get; }
    internal MarkerDecorationsService MarkerDecorationsService { get; }
    internal CodeEditorDecorationStyles DecorationStyles { get; } = new();
    internal CodeEditorGutter Gutter { get; } = new();
    internal CommandService CommandService => _commandService ??= new CommandService(CommandsRegistry, this);
    internal bool IsTextFocused => _textFocused;
    internal bool IsEffectiveReadOnly => IsReadOnly || Document?.IsReadOnly == true;
    internal bool IsPointerDragging => _surface.IsPointerDragging;

    // ---- Internal Events for Contributions ----

    internal event Action<string>? WillType { add => _onWillType.Add(value!); remove => _onWillType.Remove(value); }
    internal event Action<string>? DidType { add => _onDidType.Add(value!); remove => _onDidType.Remove(value); }
    internal event Action<TextRange>? DidPaste { add => _onDidPaste.Add(value!); remove => _onDidPaste.Remove(value); }
    internal event Action<CursorStateChangedEvent>? DidChangeCursorSelection { add => _onDidChangeCursorSelection.Add(value!); remove => _onDidChangeCursorSelection.Remove(value); }
    internal event Action<ScrollChangedEvent>? DidScrollChange { add => _onDidScrollChange.Add(value!); remove => _onDidScrollChange.Remove(value); }
    internal event Action<ModelContentChangedEvent>? DidChangeModelContent { add => _onDidChangeModelContent.Add(value!); remove => _onDidChangeModelContent.Remove(value); }
    internal event Action<ModelDecorationsChangedEvent>? DidChangeModelDecorations { add => _onDidChangeModelDecorations.Add(value!); remove => _onDidChangeModelDecorations.Remove(value); }
    internal event Action<ModelLanguageChangedEvent>? DidChangeModelLanguage { add => _onDidChangeModelLanguage.Add(value!); remove => _onDidChangeModelLanguage.Remove(value); }
    internal event Action<ModelOptionsChangedEvent>? DidChangeModelOptions { add => _onDidChangeModelOptions.Add(value!); remove => _onDidChangeModelOptions.Remove(value); }
    internal event Action<ModelTokensChangedEvent>? DidChangeModelTokens { add => _onDidChangeModelTokens.Add(value!); remove => _onDidChangeModelTokens.Remove(value); }
    internal event Action<ContentSizeChangedEvent>? DidContentSizeChange { add => _onDidContentSizeChange.Add(value!); remove => _onDidContentSizeChange.Remove(value); }
    internal event Action<bool>? DidChangeTextFocus { add => _onDidChangeTextFocus.Add(value!); remove => _onDidChangeTextFocus.Remove(value); }
    internal event Action<EditorViewModel>? DidChangeViewModel { add => _onDidChangeViewModel.Add(value!); remove => _onDidChangeViewModel.Remove(value); }
    internal event Action<Size>? DidLayoutChange { add => _onDidLayoutChange.Add(value!); remove => _onDidLayoutChange.Remove(value); }
    internal event Action<object?>? DidChangeViewZones { add => _onDidChangeViewZones.Add(value!); remove => _onDidChangeViewZones.Remove(value); }
    internal event Action<object?>? DidChangeHiddenAreas { add => _onDidChangeHiddenAreas.Add(value!); remove => _onDidChangeHiddenAreas.Remove(value); }
    internal event Action<CodeEditorMouseEvent>? MouseDown { add => _onMouseDown.Add(value!); remove => _onMouseDown.Remove(value); }
    internal event Action<CodeEditorMouseEvent>? MouseUp { add => _onMouseUp.Add(value!); remove => _onMouseUp.Remove(value); }
    internal event Action<CodeEditorMouseEvent>? MouseMove { add => _onMouseMove.Add(value!); remove => _onMouseMove.Remove(value); }
    internal event Action<PointerEvent>? MouseLeave { add => _onMouseLeave.Add(value!); remove => _onMouseLeave.Remove(value); }
    internal event Action<KeyEvent>? EditorKeyDown { add => _onKeyDown.Add(value!); remove => _onKeyDown.Remove(value); }
    internal event Action<object?>? PointerDragEnded { add => _onPointerDragEnded.Add(value!); remove => _onPointerDragEnded.Remove(value); }

    internal void RaiseMouseDown(CodeEditorMouseEvent e) => _onMouseDown.Fire(e);
    internal void RaiseMouseUp(CodeEditorMouseEvent e) => _onMouseUp.Fire(e);
    internal void RaiseMouseMove(CodeEditorMouseEvent e) => _onMouseMove.Fire(e);
    internal void RaiseMouseLeave(PointerEvent e) => _onMouseLeave.Fire(e);
    internal void RaiseKeyDown(KeyEvent e) => _onKeyDown.Fire(e);
    internal void RaiseLayoutChange(Size size) => _onDidLayoutChange.Fire(size);
    internal void RaisePointerDragEnded() => _onPointerDragEnded.Fire(null);

    internal void SetTextFocused(bool focused)
    {
        if (_textFocused == focused) return;
        _textFocused = focused;
        _editorTextFocusKey.Set(focused);
        _textInputFocusKey.Set(focused);
        _editorFocusKey.Set(focused);
        ViewModel?.SetHasFocus(focused);
        _onDidChangeTextFocus.Fire(focused);
    }

    // ---- Overlay Widget Hosting (Find, Suggest, Hover, ParameterHints, Rename, CodeAction, Peek, StickyScroll, ColorPicker, MarkerNav) ----

    internal void SetOverlay(string id, Func<Node?>? renderer)
    {
        if (renderer is null) _overlaySlots.Remove(id);
        else _overlaySlots[id] = renderer;
        InvalidateOverlays();
    }

    internal void InvalidateOverlays()
    {
        if (_attached) _overlayVersion.Value = _overlayVersion.Peek() + 1;
    }

    // ---- Public Monaco Editor API ----

    public string GetText() => Model.GetValue();

    public void SetText(string value)
    {
        value ??= string.Empty;
        _syncingText = true;
        try
        {
            _text = value;
            _textDirty = false;
            _lastPropText = value;
            Model.SetValue(value);
        }
        finally
        {
            _syncingText = false;
        }
        UpdateUndoRedoState();
        _surface.UpdateConfiguration();
    }

    public void FocusEditor() => _viewportRef.Current?.Focus();

    public TextPosition? GetPosition() => ViewModel?.GetPosition();
    public TextSelection? GetSelection() => ViewModel?.GetSelection();
    public IReadOnlyList<TextSelection> GetSelections() => ViewModel?.GetSelections() ?? [];

    public void SetPosition(TextPosition position, string source = "api") =>
        SetSelections([new TextSelection(position.LineNumber, position.Column, position.LineNumber, position.Column)], source);

    public void SetSelection(TextSelection selection, string source = "api") => SetSelections([selection], source);

    public void SetSelections(IReadOnlyList<TextSelection> selections, string source = "api") =>
        SetSelections(selections, source, CursorChangeReason.NotSet);

    internal void SetSelections(IReadOnlyList<TextSelection> selections, string source, CursorChangeReason reason) =>
        ViewModel?.SetSelections(source, selections, reason);

    public void RevealLine(int lineNumber) => RevealLine(lineNumber, VerticalRevealType.Simple, ScrollType.Smooth);
    public void RevealLineInCenter(int lineNumber) => RevealLine(lineNumber, VerticalRevealType.Center, ScrollType.Smooth);
    public void RevealLineInCenterIfOutsideViewport(int lineNumber) => RevealLine(lineNumber, VerticalRevealType.CenterIfOutsideViewport, ScrollType.Smooth);
    public void RevealPosition(TextPosition position) => RevealRange(new TextRange(position), VerticalRevealType.Simple, ScrollType.Smooth);
    public void RevealPositionInCenter(TextPosition position) => RevealRange(new TextRange(position), VerticalRevealType.Center, ScrollType.Smooth);
    public void RevealPositionInCenterIfOutsideViewport(TextPosition position) => RevealRange(new TextRange(position), VerticalRevealType.CenterIfOutsideViewport, ScrollType.Smooth);
    public void RevealRange(TextRange range) => RevealRange(range, VerticalRevealType.Simple, ScrollType.Smooth, revealHorizontal: true);
    public void RevealRangeInCenter(TextRange range) => RevealRange(range, VerticalRevealType.Center, ScrollType.Smooth, revealHorizontal: true);
    public void RevealRangeInCenterIfOutsideViewport(TextRange range) => RevealRange(range, VerticalRevealType.CenterIfOutsideViewport, ScrollType.Smooth, revealHorizontal: true);
    public void RevealRangeAtTop(TextRange range) => RevealRange(range, VerticalRevealType.Top, ScrollType.Smooth, revealHorizontal: true);

    internal void RevealRange(TextRange range, VerticalRevealType verticalType, ScrollType scrollType = ScrollType.Smooth, bool revealHorizontal = true)
    {
        if (ViewModel is not { } vm) return;
        var viewRange = vm.CoordinatesConverter.ConvertModelRangeToViewRange(Model.ValidateRange(range));
        vm.RevealRange("api", revealHorizontal, viewRange, verticalType, scrollType);
    }

    internal void RevealLine(int lineNumber, VerticalRevealType verticalType, ScrollType scrollType = ScrollType.Smooth) =>
        RevealRange(new TextRange(lineNumber, 1, lineNumber, 1), verticalType, scrollType, revealHorizontal: false);

    public bool Undo()
    {
        if (IsEffectiveReadOnly || !Model.CanUndo()) return false;
        Model.Undo();
        UpdateUndoRedoState();
        return true;
    }

    public bool Redo()
    {
        if (IsEffectiveReadOnly || !Model.CanRedo()) return false;
        Model.Redo();
        UpdateUndoRedoState();
        return true;
    }

    public bool PushUndoStop()
    {
        if (IsEffectiveReadOnly) return false;
        Model.PushStackElement();
        return true;
    }

    internal bool ExecuteEdits(string? source, IReadOnlyList<SingleEditOperation> edits, IReadOnlyList<TextSelection>? endCursorState = null) =>
        ExecuteEdits(source, edits, endCursorState is null ? static _ => null : _ => endCursorState);

    internal bool ExecuteEdits(string? source, IReadOnlyList<SingleEditOperation> edits, CursorStateComputer cursorStateComputer)
    {
        if (ViewModel is not { } vm || IsEffectiveReadOnly) return false;
        vm.ExecuteEdits(source, edits, cursorStateComputer, EditSources.Unknown(source));
        return true;
    }

    internal (double Top, double Left, double Height)? GetScrolledVisiblePosition(TextPosition position)
    {
        if (ViewModel is not { } vm) return null;
        var vpPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(Model.ValidatePosition(position));
        var vp = vm.ViewLayout.GetLinesViewportData();
        if (vpPos.LineNumber < vp.StartLineNumber || vpPos.LineNumber > vp.EndLineNumber) return null;
        return (_surface.GetY(vpPos.LineNumber), _surface.GetX(vpPos.LineNumber, vpPos.Column), vm.ViewLayout.GetLineHeightForLineNumber(vpPos.LineNumber));
    }

    public bool ShowFind() => GetContribution<FindController>(FindController.Id)?.Open(replace: false) ?? false;
    public bool ShowFindReplace() => !IsEffectiveReadOnly && (GetContribution<FindController>(FindController.Id)?.Open(replace: true) ?? false);
    public void CloseFind() => GetContribution<FindController>(FindController.Id)?.Close();

    public void InsertSnippet(string template)
    {
        if (IsEffectiveReadOnly || string.IsNullOrEmpty(template)) return;
        GetContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id)?.Insert(template);
    }

    public Task<object?> ExecuteCommand(string commandId, object? args = null) => CommandService.ExecuteCommand(commandId, args);

    internal IContextKey<T> CreateContextKey<T>(RawContextKey<T> key) => key.BindTo(ContextKeyService);

    internal T? GetContribution<T>(string id) where T : class, ICodeEditorContribution
    {
        InstantiateById(id);
        foreach (var (instanceId, instance) in _contributionInstances)
        {
            if (instanceId == id) return instance as T;
        }
        return null;
    }

    internal CodeEditorAction? GetAction(string id) => _actions.GetValueOrDefault(id);

    internal void Trigger(string? source, string handlerId, object? payload)
    {
        var vm = ViewModel;
        switch (handlerId)
        {
            case EditorHandler.CompositionStart:
                GetContribution<SuggestController>(SuggestController.Id)?.Hide();
                vm?.StartComposition();
                return;
            case EditorHandler.CompositionEnd: vm?.EndComposition(source); return;
            case EditorHandler.Type:
                if (vm is not null && payload is TypePayload { Text.Length: > 0 } t) TypeText(source, t.Text);
                return;
            case EditorHandler.ReplacePreviousChar:
                if (payload is ReplacePreviousCharPayload rep) vm?.CompositionType(rep.Text, rep.ReplaceCharCnt, 0, 0, source);
                return;
            case EditorHandler.CompositionType:
                if (payload is CompositionTypePayload comp) vm?.CompositionType(comp.Text, comp.ReplacePrevCharCnt, comp.ReplaceNextCharCnt, comp.PositionDelta, source);
                return;
            case EditorHandler.Paste:
                if (vm is not null && payload is PastePayload paste) PasteText(source, paste.Text, paste.PasteOnNewLine, paste.MulticursorText, paste.IsBlock);
                return;
            case EditorHandler.Cut:
                vm?.Cut(source);
                return;
        }

        if (GetAction(handlerId) is { } action) { _ = action.Run(payload); return; }
        if (_editorCommands.TryGetValue(handlerId, out var cmd)) { _ = RunEditorCommand(cmd, payload); return; }
        _ = ExecuteCommand(handlerId, payload);
    }

    internal void TypeText(string? source, string text)
    {
        if (ViewModel is not { } vm || text.Length == 0 || IsEffectiveReadOnly) return;
        var kb = source == "keyboard";
        if (kb)
        {
            OnBeforeInteractionEvent();
            _onWillType.Fire(text);
        }
        vm.Type(text, source);
        if (kb) _onDidType.Fire(text);
    }

    internal void PasteText(string? source, string text, bool pasteOnNewLine, IReadOnlyList<string>? multicursorText, bool isBlock = false)
    {
        if (ViewModel is not { } vm || IsEffectiveReadOnly) return;
        var start = vm.GetSelection().Range.Start;
        vm.Paste(text, pasteOnNewLine, multicursorText, source, isBlock);
        var end = vm.GetSelection().Range.Start;
        if (source == "keyboard") _onDidPaste.Fire(new TextRange(start.LineNumber, start.Column, end.LineNumber, end.Column));
    }

    // ---- ViewModel Lifecycle ----

    internal void ApplyViewModelOptions(ViewModelOptions options)
    {
        if (Configuration is null)
        {
            Configuration = new ViewModelConfiguration(options);
            _attachedView = Model.OnBeforeAttached();
            ViewModel = new EditorViewModel(
                _editorId,
                Configuration,
                Model,
                s_sharedLineBreaksFactory,
                s_sharedLineBreaksFactory,
                ScheduleAnimationFrame,
                LanguageConfigurationService,
                attachedView: _attachedView);
            ViewModel.OutgoingEvent += OnOutgoingViewModelEvent;
            _revealHandler = new RevealHandler(this);
            ViewModel.AddViewEventHandler(_revealHandler);
            ViewModel.SetHasFocus(_textFocused);
            _onDidChangeViewModel.Fire(ViewModel);
        }
        else
        {
            Configuration.UpdateOptions(options);
        }
    }

    private IDisposable ScheduleAnimationFrame(Action callback)
    {
        if (Root?.Clock is { } clock)
        {
            return clock.Schedule(TimeSpan.FromMilliseconds(16), callback);
        }
        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (dispatcher is not null) dispatcher.Post(callback);
        else callback();
        return RegistrationDisposable.ToDisposable(static () => { });
    }

    private IDisposable ScheduleIdleCallback(TimeSpan delay, Action callback)
    {
        var cancelled = false;
        if (_attached && Root?.Clock is { } clock)
        {
            var ms = Math.Max(1.0, delay.TotalMilliseconds);
            var handle = clock.Schedule(TimeSpan.FromMilliseconds(ms), () =>
            {
                if (!cancelled && !Model.IsDisposed()) callback();
            });
            return RegistrationDisposable.ToDisposable(() =>
            {
                cancelled = true;
                handle.Dispose();
            });
        }

        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (dispatcher is not null)
        {
            dispatcher.Post(() =>
            {
                if (!cancelled && !Model.IsDisposed()) callback();
            });
            return RegistrationDisposable.ToDisposable(() => cancelled = true);
        }

        return RegistrationDisposable.ToDisposable(static () => { });
    }

    private void OnOutgoingViewModelEvent(OutgoingViewModelEvent e)
    {
        switch (e)
        {
            case CursorStateChangedEvent cursor:
                UpdateSelectionContextKeys(cursor.Selections);
                _onDidChangeCursorSelection.Fire(cursor);
                if (!_surface.IsPointerDragging) _surface.NotifyImeStateChanged();
                var primaryLine = cursor.Selections.Count > 0 ? cursor.Selections[0].PositionLineNumber : -1;
                var cursorLayers = CodeEditorLayers.Selection | CodeEditorLayers.Cursors;
                if (primaryLine != _lastPrimaryLine)
                {
                    _lastPrimaryLine = primaryLine;
                    cursorLayers |= CodeEditorLayers.Background | CodeEditorLayers.Gutter | CodeEditorLayers.OverviewRuler;
                }
                _surface.InvalidateLayers(cursorLayers);
                break;
            case ScrollChangedEvent scroll:
                _onDidScrollChange.Fire(scroll);
                if (scroll.ScrollTopChanged)
                {
                    _surface.UpdateMaxLineWidth(reset: false);
                    _surface.ScheduleVisibleLinesStabilized();
                    _surface.InvalidateLayers(CodeEditorLayers.All);
                }
                else if (scroll.ScrollLeftChanged)
                {
                    _surface.InvalidateLayers(
                        CodeEditorLayers.Background | CodeEditorLayers.Selection | CodeEditorLayers.Text |
                        CodeEditorLayers.Decorations | CodeEditorLayers.Cursors | CodeEditorLayers.ScrollBars);
                }
                else
                {
                    _surface.InvalidateLayers(CodeEditorLayers.ScrollBars);
                }
                break;
            case ContentSizeChangedEvent size:
                _onDidContentSizeChange.Fire(size);
                _surface.InvalidateLayers(size.ContentHeightChanged
                    ? CodeEditorLayers.Minimap | CodeEditorLayers.ScrollBars
                    : CodeEditorLayers.ScrollBars);
                break;
            case OutgoingModelContentChangedEvent content:
                _onDidChangeModelContent.Fire(content.Event);
                if (content.Event.IsFlush)
                {
                    _surface.InvalidateLineCache();
                    if (!_surface.SyncGutterWidthIfNeeded())
                    {
                        _surface.UpdateMaxLineWidth(reset: true);
                    }
                    ViewModel?.VisibleLinesStabilized();
                }
                else
                {
                    _surface.InvalidateLineCacheForContentChange(content.Event);
                    if (!_surface.SyncGutterWidthIfNeeded())
                    {
                        _surface.UpdateMaxLineWidth(reset: false);
                    }
                }
                var repaintMinimap = _surface.UpdateMinimapForEdit(content.Event);
                _surface.InvalidateLayers(repaintMinimap ? CodeEditorLayers.All : CodeEditorLayers.All & ~CodeEditorLayers.Minimap);
                break;
            case OutgoingModelDecorationsChangedEvent dec:
                _onDidChangeModelDecorations.Fire(dec.Event);
                var decoLayers = CodeEditorLayers.Background | CodeEditorLayers.Decorations;
                if (dec.Event.AffectsInlineText)
                {
                    _surface.InvalidateLineCache();
                    decoLayers |= CodeEditorLayers.Text;
                }
                if (dec.Event.AffectsGlyphMargin || dec.Event.AffectsLineNumber) decoLayers |= CodeEditorLayers.Gutter;
                if (dec.Event.AffectsOverviewRuler) decoLayers |= CodeEditorLayers.OverviewRuler;
                if (dec.Event.AffectsInlineText && _surface.MinimapUsesProjection)
                {
                    _surface.ResetMinimap();
                    decoLayers |= CodeEditorLayers.Minimap;
                }
                _surface.InvalidateLayers(decoLayers);
                break;
            case OutgoingModelOptionsChangedEvent opts:
                _onDidChangeModelOptions.Fire(opts.Event);
                _surface.InvalidateLineCache();
                _surface.ResetMinimap();
                _surface.InvalidateLayers(CodeEditorLayers.Text | CodeEditorLayers.Background | CodeEditorLayers.Selection | CodeEditorLayers.Cursors | CodeEditorLayers.Minimap);
                break;
            case OutgoingModelTokensChangedEvent tokens:
                _onDidChangeModelTokens.Fire(tokens.Event);
                _surface.InvalidateLineCacheForTokenRanges(tokens.Event.Ranges);
                // The minimap uses indentation and line length, not token colors.
                _surface.InvalidateLayers(CodeEditorLayers.Text);
                break;
            case OutgoingViewZonesChangedEvent:
                _onDidChangeViewZones.Fire(null);
                _surface.InvalidateLayers(CodeEditorLayers.All);
                break;
            case HiddenAreasChangedEvent:
                _onDidChangeHiddenAreas.Fire(null);
                _surface.ResetMinimap();
                _surface.InvalidateLayers(CodeEditorLayers.All);
                break;
        }
    }

    private void UpdateSelectionContextKeys(IReadOnlyList<TextSelection> selections)
    {
        _editorHasSelectionKey.Set(selections.Any(static s => !s.IsEmpty));
        _editorHasMultipleSelectionsKey.Set(selections.Count > 1);
    }

    private void OnModelContentChanged(ModelContentChangedEvent _)
    {
        if (!_syncingText)
        {
            if (OnTextChanged is not null || TextChanged is not null)
            {
                var value = Model.GetValue();
                _syncingText = true;
                try
                {
                    _text = value;
                    _textDirty = false;
                    _lastPropText = value;
                }
                finally
                {
                    _syncingText = false;
                }
                OnTextChanged?.Invoke(value);
                TextChanged?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                // Avoid O(N) piece-tree flattening on every keystroke when no listener observes Text
                _textDirty = true;
            }
        }
        UpdateUndoRedoState();
    }

    private void OnModelLanguageChanged(ModelLanguageChangedEvent e)
    {
        _lastPropLang = e.NewLanguage;
        _onDidChangeModelLanguage.Fire(e);
        _surface.InvalidateLineCache();
        ViewModel?.VisibleLinesStabilized();
        _surface.InvalidateLayers(CodeEditorLayers.Text | CodeEditorLayers.Minimap);
    }

    private void UpdateUndoRedoState()
    {
        var canUndo = Model.CanUndo();
        var canRedo = Model.CanRedo();
        if (canUndo == _canUndo && canRedo == _canRedo) return;
        _canUndo = canUndo;
        _canRedo = canRedo;
        OnUndoRedoStateChanged?.Invoke();
        UndoRedoStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void RaiseCursorEvents(CursorStateChangedEvent e)
    {
        if (e.Selections.Count == 0) return;
        var hasPos = OnCursorPositionChanged is not null || CursorPositionChanged is not null;
        var hasSel = OnCursorSelectionChanged is not null || CursorSelectionChanged is not null;
        if (!hasPos && !hasSel) return;

        var reason = CodeEditorCursorPositionChangedEventArgs.Convert(e.Reason);
        if (hasPos)
        {
            IReadOnlyList<TextPosition> secondaryPositions = e.Selections.Count <= 1
                ? Array.Empty<TextPosition>()
                : e.Selections.Skip(1).Select(static s => s.Position).ToList();
            var posArgs = new CodeEditorCursorPositionChangedEventArgs(e.Selections[0].Position, secondaryPositions, e.Source, reason);
            OnCursorPositionChanged?.Invoke(posArgs);
            CursorPositionChanged?.Invoke(this, posArgs);
        }
        if (hasSel)
        {
            IReadOnlyList<TextSelection> secondarySelections = e.Selections.Count <= 1
                ? Array.Empty<TextSelection>()
                : e.Selections.Skip(1).ToList();
            var selArgs = new CodeEditorCursorSelectionChangedEventArgs(e.Selections[0], secondarySelections, e.OldSelections, e.Source, reason);
            OnCursorSelectionChanged?.Invoke(selArgs);
            CursorSelectionChanged?.Invoke(this, selArgs);
        }
    }

    private void UpdateTokenTheme(bool isDark)
    {
        LanguageServices.ThemeService.SetTheme(isDark ? "vs-dark" : "vs");
    }

    private string ResolveLanguageId(string? idOrName) =>
        BuiltInLanguageSupport.EnsureRegistered(LanguageServices, _registeredBuiltInLanguages, idOrName);

    // ---- Contributions & Commands ----

    private void RegisterEditorCommands(IReadOnlyList<EditorCommand> commands)
    {
        foreach (var command in commands)
        {
            if (_editorCommands.ContainsKey(command.Id) || CommandsRegistry.GetCommand(command.Id) is not null) continue;
            _editorCommands[command.Id] = command;
            var captured = command;
            CommandsRegistry.RegisterCommand(new PlatformCommand(
                command.Id,
                (_, args) => RunEditorCommand(captured, args.Length > 0 ? args[0] : null)));

            foreach (var kb in command.Keybindings)
            {
                var when = command.Precondition is null ? kb.When : kb.When is null ? command.Precondition : ContextKeyExpr.And(kb.When, command.Precondition);
                KeybindingsRegistry.RegisterKeybindingRule(new KeybindingRule
                {
                    Id = command.Id,
                    Weight = kb.Weight,
                    Args = kb.Args,
                    When = when,
                    Primary = kb.Primary,
                    Secondary = kb.Secondary,
                    Win = kb.Win,
                    Linux = kb.Linux,
                    Mac = kb.Mac,
                });
            }

            if (command is EditorAction action)
            {
                _actions[action.Id] = new CodeEditorAction(this, action);
            }
        }
        _surface.InvalidateKeybindings();
    }

    private Task RunEditorCommand(EditorCommand command, object? args) =>
        ContextKeyService.ContextMatchesRules(command.Precondition)
            ? command.RunEditorCommand(this, args)
            : Task.CompletedTask;

    private void InitializeContributions()
    {
        if (_contributionsInitialized || ViewModel is null) return;
        _contributionsInitialized = true;
        Array.Clear(_finishedInstantiation);
        _pendingContributions.Clear();
        foreach (var desc in CodeEditorContributions.Contributions)
        {
            _pendingContributions.TryAdd(desc.Id, desc);
        }
        InstantiateSome(EditorContributionInstantiation.Eager);
        InstantiateSome(EditorContributionInstantiation.AfterFirstRender);
    }

    internal void OnBeforeInteractionEvent() => InstantiateSome(EditorContributionInstantiation.BeforeFirstInteraction);

    private void InstantiateSome(EditorContributionInstantiation kind)
    {
        if (!_contributionsInitialized || _finishedInstantiation[(int)kind]) return;
        _finishedInstantiation[(int)kind] = true;
        foreach (var desc in CodeEditorContributions.Contributions)
        {
            if (desc.Instantiation == kind) InstantiateById(desc.Id);
        }
    }

    private void InstantiateById(string id)
    {
        if (!_pendingContributions.Remove(id, out var desc)) return;
        try
        {
            var inst = desc.Create(this);
            _contributionInstances.Add((desc.Id, inst));
        }
        catch (Exception ex)
        {
            UnexpectedErrors.Report(ex);
        }
    }

    private void DisposeContributions()
    {
        for (var i = _contributionInstances.Count - 1; i >= 0; i--)
        {
            try { _contributionInstances[i].Instance.Dispose(); }
            catch { }
        }
        _contributionInstances.Clear();
        _pendingContributions.Clear();
        _contributionsInitialized = false;
    }

    // ---- Component Lifecycle & Rendering ----

    protected override bool CanAdoptProps(Component other) =>
        other is CodeEditor editor && ReferenceEquals(Document, editor.Document);

    protected override bool PropsEqual(Component other) =>
        other is CodeEditor o
        && (Document is not null || string.Equals(_lastPropText, o._text, StringComparison.Ordinal))
        && string.Equals(LanguageId, o.LanguageId, StringComparison.Ordinal)
        && IsReadOnly == o.IsReadOnly
        && TabSize == o.TabSize
        && InsertSpaces == o.InsertSpaces
        && WordWrap == o.WordWrap
        && ShowLineNumbers == o.ShowLineNumbers
        && ShowGlyphMargin == o.ShowGlyphMargin
        && ShowMinimap == o.ShowMinimap
        && ShowIndentGuides == o.ShowIndentGuides
        && SmoothScrolling == o.SmoothScrolling
        && StickyScroll == o.StickyScroll
        && StickyScrollMaxLineCount == o.StickyScrollMaxLineCount
        && ColorDecorators == o.ColorDecorators
        && FormatOnType == o.FormatOnType
        && FormatOnPaste == o.FormatOnPaste
        && LinkedEditing == o.LinkedEditing
        && SemanticHighlighting == o.SemanticHighlighting
        && FontSize.Equals(o.FontSize)
        && ReferenceEquals(FontFamily, o.FontFamily)
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && string.Equals(InlineStyle, o.InlineStyle, StringComparison.Ordinal);

    protected override void AdoptProps(Component other)
    {
        var o = (CodeEditor)other;
        if (Document is null && !string.Equals(_lastPropText, o._text, StringComparison.Ordinal))
        {
            _text = o._text;
            _textDirty = false;
        }
        LanguageId = o.LanguageId;
        IsReadOnly = o.IsReadOnly;
        TabSize = Math.Max(1, o.TabSize);
        InsertSpaces = o.InsertSpaces;
        WordWrap = o.WordWrap;
        ShowLineNumbers = o.ShowLineNumbers;
        ShowGlyphMargin = o.ShowGlyphMargin;
        ShowMinimap = o.ShowMinimap;
        ShowIndentGuides = o.ShowIndentGuides;
        SmoothScrolling = o.SmoothScrolling;
        StickyScroll = o.StickyScroll;
        StickyScrollMaxLineCount = Math.Clamp(o.StickyScrollMaxLineCount, 1, 20);
        ColorDecorators = o.ColorDecorators;
        FormatOnType = o.FormatOnType;
        FormatOnPaste = o.FormatOnPaste;
        LinkedEditing = o.LinkedEditing;
        SemanticHighlighting = o.SemanticHighlighting;
        FontSize = o.FontSize;
        FontFamily = o.FontFamily;
        Class = o.Class;
        InlineStyle = o.InlineStyle;
        OnReady = o.OnReady;
        OnTextChanged = o.OnTextChanged;
        OnCursorPositionChanged = o.OnCursorPositionChanged;
        OnCursorSelectionChanged = o.OnCursorSelectionChanged;
        OnUndoRedoStateChanged = o.OnUndoRedoStateChanged;
        SuppressSuggestPredicate = o.SuppressSuggestPredicate;
        ExternalWorkspaceEditHandler = o.ExternalWorkspaceEditHandler;
        ExternalCommandHandler = o.ExternalCommandHandler;
        SyncProps(initial: false);
    }

    private void SyncProps(bool initial)
    {
        var lang = ResolveLanguageId(Document?.LanguageId ?? LanguageId);
        if (initial || lang != _lastPropLang)
        {
            _lastPropLang = lang;
            LanguageIdCodec.Register(lang);
            BuiltInLanguageSupport.EnsureTokenizerReady(LanguageServices, lang);
            if (!string.Equals(Model.GetLanguageId(), lang, StringComparison.Ordinal))
            {
                Model.SetLanguage(lang);
            }
            else if (initial)
            {
                Model.Tokenization.ResetTokenization();
            }
        }

        if (Document is null && (initial || (!_textDirty && _text != _lastPropText && !_syncingText)))
        {
            _syncingText = true;
            try
            {
                _lastPropText = _text ?? string.Empty;
                Model.SetValue(_lastPropText);
            }
            finally
            {
                _syncingText = false;
            }
            UpdateUndoRedoState();
        }

        if (initial || TabSize != _lastPropTabSize || InsertSpaces != _lastPropInsertSpaces)
        {
            _lastPropTabSize = Math.Max(1, TabSize);
            _lastPropInsertSpaces = InsertSpaces;
            Model.UpdateOptions(new TextModelUpdateOptions { TabSize = _lastPropTabSize, IndentSizeIsTabSize = true, InsertSpaces = _lastPropInsertSpaces });
        }

        var effectiveReadOnly = IsEffectiveReadOnly;
        var configDirty = initial
            || effectiveReadOnly != _lastPropReadOnly
            || WordWrap != _lastPropWordWrap
            || ShowLineNumbers != _lastPropShowLineNumbers
            || ShowMinimap != _lastPropShowMinimap
            || ShowIndentGuides != _lastPropShowIndentGuides
            || SmoothScrolling != _lastPropSmoothScrolling;

        _lastPropReadOnly = effectiveReadOnly;
        _lastPropWordWrap = WordWrap;
        _lastPropShowLineNumbers = ShowLineNumbers;
        _lastPropShowMinimap = ShowMinimap;
        _lastPropShowIndentGuides = ShowIndentGuides;
        _lastPropSmoothScrolling = SmoothScrolling;
        _editorReadOnlyKey.Set(effectiveReadOnly);

        _surface.UpdateFont();
        if (configDirty) _surface.UpdateConfiguration();
    }

    protected override void OnMount()
    {
        _attached = true;
        // Fresh component descriptions that are only used for reconciliation never subscribe.
        if (Document is not null)
        {
            Document.EnsureOpen();
            SubscribeToModel();
            _surface.UpdateConfiguration();
            UpdateUndoRedoState();
        }
        _surface.BindLayerRefs(
            _bgRef.Current as DrawingSurfaceElement,
            _selRef.Current as DrawingSurfaceElement,
            _textRef.Current as DrawingSurfaceElement,
            _decoRef.Current as DrawingSurfaceElement,
            _cursorRef.Current as DrawingSurfaceElement,
            _gutterRef.Current as DrawingSurfaceElement,
            _minimapRef.Current as DrawingSurfaceElement,
            _overviewRef.Current as DrawingSurfaceElement,
            _scrollRef.Current as DrawingSurfaceElement);
        _surface.Attach(Root, _viewportRef.Current);
        SyncProps(initial: true);
        ViewModel?.VisibleLinesStabilized();
        InitializeContributions();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _attached = false;
        ResetDebugGutterTransientState();
        DisposeContributions();
        _surface.Detach();
        _modeContext?.Dispose();
        _markerDecorationsRegistration?.Dispose();
        if (ViewModel is not null)
        {
            ViewModel.OutgoingEvent -= OnOutgoingViewModelEvent;
            if (_revealHandler is not null)
            {
                ViewModel.RemoveViewEventHandler(_revealHandler);
                _revealHandler.Dispose();
                _revealHandler = null;
            }
            ViewModel.Dispose();
            ViewModel = null;
        }
        if (_attachedView is not null)
        {
            Model.OnBeforeDetached(_attachedView);
            _attachedView = null;
        }
        Model.DidChangeContent -= OnModelContentChanged;
        Model.DidChangeLanguage -= OnModelLanguageChanged;
        if (Document is null) Model.Dispose();
        else Document.ReleaseIfClosed();
        _surface.Dispose();
    }

    protected override Node Build()
    {
        _ = _overlayVersion.Value;
        var tokens = ArcThemeManager.Tokens;
        if (!ReferenceEquals(tokens, _lastTokens))
        {
            var appearanceChanged = _lastTokens is null || _lastTokens.IsDark != tokens.IsDark;
            _lastTokens = tokens;
            if (appearanceChanged) UpdateTokenTheme(tokens.IsDark);
            _surface.UpdateTheme(tokens);
        }

        const string layerStyle = "position:absolute;inset:0;width:100%;height:100%;pointer-events:none;";

        var children = new NodeList(11 + _overlaySlots.Count)
        {
            new DrawingSurface { Key = "bg", Ref = _bgRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderBackground },
            new DrawingSurface { Key = "sel", Ref = _selRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderSelection },
            new DrawingSurface { Key = "text", Ref = _textRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderText },
            new DrawingSurface { Key = "deco", Ref = _decoRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderDecorations },
            new DrawingSurface { Key = "cursor", Ref = _cursorRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderCursors },
            new DrawingSurface { Key = "gutter", Ref = _gutterRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderGutter },
            new DrawingSurface { Key = "minimap", Ref = _minimapRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderMinimap },
            new DrawingSurface { Key = "overview", Ref = _overviewRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderOverviewRuler },
            new DrawingSurface { Key = "scroll", Ref = _scrollRef, Style = layerStyle, ClipToBounds = true, Draw = _surface.RenderScrollBars },
        };

        foreach (var (id, factory) in _overlaySlots)
        {
            if (factory() is { } node)
            {
                node.Key = "ov-" + id;
                children.Add(node);
            }
        }

        var root = new Div
        {
            Ref = _viewportRef,
            TabIndex = 0,
            Class = ArcParts.Cn("relative w-full h-full min-h-[160px] overflow-hidden rounded-panel border border-border bg-surface outline-none select-none cursor-text", Class),
            Style = InlineStyle,
            OnPointerDown = _surface.HandlePointerDown,
            OnPointerMove = _surface.HandlePointerMove,
            OnPointerUp = _surface.HandlePointerUp,
            OnPointerLeave = _surface.HandlePointerLeave,
            OnWheel = _surface.HandleWheel,
            OnKeyDown = _surface.HandleKeyDown,
            OnFocus = _ => _surface.HandleFocus(),
            OnBlur = _ => _surface.HandleBlur(),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-code-editor";
        root.Attributes["role"] = "textbox";
        root.Attributes["aria-multiline"] = "true";
        return root;
    }

    // ---- IEditorActionHost / ICoreCommandsCodeEditor / IContextKeyServiceProvider / ICodeEditorService / IServicesAccessor ----

    IContextKeyService IContextKeyServiceProvider.ContextKeyService => ContextKeyService;
    bool ICoreCommandsCodeEditor.IsReadOnly => IsEffectiveReadOnly;
    IViewModel? ICoreCommandsCodeEditor.GetViewModel() => ViewModel;
    TextModel? ICoreCommandsCodeEditor.GetModel() => Model;
    bool ICoreCommandsCodeEditor.PushUndoStop() => PushUndoStop();
    void ICoreCommandsCodeEditor.ExecuteCommands(string? source, IReadOnlyList<EditCommand?> commands) => ViewModel?.ExecuteCommands(commands, source);
    bool IEditorActionHost.ExecuteEdits(string? source, IReadOnlyList<SingleEditOperation> edits, IReadOnlyList<TextSelection>? endCursorState) =>
        ExecuteEdits(source, edits, endCursorState);
    LanguageConfigurationService IEditorActionHost.LanguageConfigurationService => LanguageConfigurationService;
    LanguageFeatures? IEditorActionHost.LanguageFeatures => LanguageFeatures;
    ICoreCommandsCodeEditor? ICodeEditorService.GetFocusedCodeEditor() => this;
    ICoreCommandsCodeEditor? ICodeEditorService.GetActiveCodeEditor() => this;
    T IServicesAccessor.Get<T>() => this as T ?? throw new InvalidOperationException($"Unknown service '{typeof(T).Name}'.");

    private sealed class NoDialogs : IUndoRedoDialogService
    {
        public ValueTask<UndoChoice> PromptAsync(UndoRedoPromptOptions options) => ValueTask.FromResult(UndoChoice.All);
        public ValueTask<bool> ConfirmAsync(UndoRedoConfirmOptions options) => ValueTask.FromResult(true);
    }

    private sealed class NoNotifications : IUndoRedoNotificationService
    {
        public void Warn(string message) { }
        public void Error(Exception error) { }
    }
}
