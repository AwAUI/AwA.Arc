using AwAUI;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.Services;

namespace AwA.Arc;

/// <summary>
/// UI-thread-owned buffer and undo history. Pass the same document to multiple CodeEditor
/// views; dispose it when the last owner closes, not when an individual view unmounts.
/// </summary>
public sealed partial class EditorDocument : IDisposable
{
    private readonly UndoRedoService history;
    private readonly IDisposable markers;
    private bool closing;

    public EditorDocument(Uri resource, string text, string languageId = "plaintext")
    {
        ArgumentNullException.ThrowIfNull(resource);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrEmpty(languageId);
        Services.ThemeService.SetTheme(ArcThemeManager.Peek().Appearance == ArcAppearance.Dark ? "vs-dark" : "vs");
        LanguageId = BuiltInLanguageSupport.EnsureRegistered(Services, RegisteredLanguages, languageId);
        history = CodeEditor.CreateDocumentHistory();
        Services.LanguageService.Codec.Register(LanguageId);
        var idleScheduler = new IdleScheduler(
            runWhenIdle: callback => ScheduleDocumentIdle(callback),
            runAfter: (_, callback) => ScheduleDocumentIdle(callback));
        Model = new TextModel(text, LanguageId, TextModelCreationOptions.Default,
            history, associatedResource: resource,
            languageIdCodec: Services.LanguageService.Codec,
            tokenizationRegistry: Services.TokenizationRegistry,
            scheduler: idleScheduler);
        BuiltInLanguageSupport.EnsureTokenizerReady(Services, LanguageId);
        Decorations = new MarkerDecorationsService(Markers, Services.LanguageConfigurationService);
        markers = Decorations.AddModel(Model);
        Model.DidChangeContent += Notify;
        CodeEditorLanguages.Changed += OnCustomLanguageChanged;
    }

    private void OnCustomLanguageChanged(string? affectedLanguageId)
    {
        if (closing || Model.IsDisposed()) return;
        if (affectedLanguageId is not null &&
            !string.Equals(affectedLanguageId, LanguageId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(() => RefreshCustomLanguageOnUi(affectedLanguageId));
            return;
        }

        RefreshCustomLanguageOnUi(affectedLanguageId);
    }

    private void RefreshCustomLanguageOnUi(string? affectedLanguageId)
    {
        if (closing || Model.IsDisposed()) return;
        if (affectedLanguageId is not null &&
            !string.Equals(affectedLanguageId, LanguageId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (CodeEditorLanguages.TryApplyTo(Services, RegisteredLanguages, LanguageId, forceRebind: true))
        {
            BuiltInLanguageSupport.EnsureTokenizerReady(Services, LanguageId);
            Model.Tokenization.ResetTokenization();
        }
    }

    private IDisposable ScheduleDocumentIdle(Action callback)
    {
        var cancelled = false;
        var dispatcher = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (dispatcher is not null)
        {
            dispatcher.Post(() =>
            {
                if (!cancelled && !closing && !Model.IsDisposed()) callback();
            });
            return RegistrationDisposable.ToDisposable(() => cancelled = true);
        }
        return RegistrationDisposable.ToDisposable(static () => { });
    }

    internal TextModel Model { get; }
    internal LanguageServices Services { get; } = new();
    internal MarkerService Markers { get; } = new();
    internal MarkerDecorationsService Decorations { get; }
    internal HashSet<string> RegisteredLanguages { get; } = new(StringComparer.OrdinalIgnoreCase);
    internal void EnsureOpen() => ObjectDisposedException.ThrowIf(closing || Model.IsDisposed(), this);

    public Uri Resource => Model.Uri;
    public string LanguageId { get; private set; }
    public bool IsDisposed => closing || Model.IsDisposed();
    public bool IsReadOnly { get; set; }
    public int ViewCount => Model.GetAttachedEditorCount();
    public int Version => Model.GetVersionId();
    public int AlternativeVersion => Model.GetAlternativeVersionId();
    public int LineCount
    {
        get
        {
            EnsureOpen();
            return Model.GetLineCount();
        }
    }

    public int Length
    {
        get
        {
            EnsureOpen();
            return Model.GetValueLength();
        }
    }

    public string EndOfLine
    {
        get
        {
            EnsureOpen();
            return Model.GetEOL();
        }
    }

    public EndOfLineSequence EndOfLineSequence
    {
        get
        {
            EnsureOpen();
            return Model.GetEndOfLineSequence();
        }
    }

    public bool CanUndo => !IsDisposed && Model.CanUndo();
    public bool CanRedo => !IsDisposed && Model.CanRedo();

    public string GetText()
    {
        EnsureOpen();
        return Model.GetValue();
    }

    /// <summary>Captures the current text without joining the pieces. Valid after subsequent edits and disposal.</summary>
    public EditorDocumentSnapshot CaptureTextSnapshot()
    {
        EnsureOpen();
        return new EditorDocumentSnapshot(Model.CreateTextSnapshot());
    }

    public int GetLineLength(int lineNumber)
    {
        EnsureOpen();
        return Model.GetLineLength(lineNumber);
    }

    public int GetLineMaxColumn(int lineNumber)
    {
        EnsureOpen();
        return Model.GetLineMaxColumn(lineNumber);
    }

    public string GetLineContent(int lineNumber)
    {
        EnsureOpen();
        return Model.GetLineContent(lineNumber);
    }

    public event Action? Changed;
    public event Action<EditorDocumentContentChangedEvent>? ContentChanged;

    public void Dispose()
    {
        closing = true;
        CodeEditorLanguages.Changed -= OnCustomLanguageChanged;
        ReleaseIfClosed();
    }

    internal void ReleaseIfClosed()
    {
        // Closing a tab can precede the renderer's unmount phase by a frame.
        if (!closing || Model.IsDisposed() || ViewCount != 0) return;
        CodeEditorLanguages.Changed -= OnCustomLanguageChanged;
        Model.DidChangeContent -= Notify;
        Changed = null;
        ContentChanged = null;
        LanguageChanged = null;
        markers.Dispose();
        Decorations.Dispose();
        Model.Dispose();
        Services.Dispose();
    }
}
