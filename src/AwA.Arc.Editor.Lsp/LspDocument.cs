// Document sync of one text model (textDocument/didOpen, didChange, didClose, didSave; specification 3.17),
// multi-identifier pull diagnostics scheduling (textDocument/diagnostic), and the markers of its diagnostics.

using System.Text.Json;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Lsp.JsonRpc;
using AwA.Arc.Editor.Lsp.Protocol;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;

namespace AwA.Arc.Editor.Lsp;

/// <summary>Deduplication key for merged diagnostics across multiple pull diagnostic identifiers.</summary>
internal readonly record struct DiagnosticDedupKey(
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn,
    MarkerSeverity Severity,
    string? Code,
    string? Message);

/// <summary>Per-identifier cached pull diagnostic state (<c>resultId</c> + last full diagnostic items).</summary>
internal sealed class PullDiagnosticBucket
{
    public string? ResultId { get; set; }

    public IReadOnlyList<LspPublishedDiagnostic> Items { get; set; } = [];
}

/// <summary>A text model attached to a <see cref="LanguageClient"/>; disposing it closes the document on the server.</summary>
internal sealed class LspDocument : ILspDocumentBinding
{
    private static readonly LspJsonContext s_json = LspJsonContext.Default;

    private readonly LanguageClient _client;
    private readonly string? _languageIdOverride;
    private readonly Lock _pullLock = new();
    private readonly CancellationTokenSource _detachCts = new();
    private readonly Dictionary<string, PullDiagnosticBucket> _pullBuckets = new(StringComparer.Ordinal);
    private CancellationTokenSource? _pullCts;
    private LspFeatureRegistration? _registration;
    private LspPublishedDiagnostics? _diagnostics;
    private bool _subscribed;
    private bool _detached;

    public LspDocument(LanguageClient client, TextModel model, LanguageFeatures features, MarkerService markers, Uri uri, string? languageId)
    {
        _client = client;
        Model = model;
        Features = features;
        Markers = markers;
        DocumentUri = uri;
        Uri = LspConvert.FromUri(uri);
        UriKey = LspConvert.UriKey(Uri);
        _languageIdOverride = languageId;
        LanguageId = languageId ?? model.GetLanguageId();
    }

    public TextModel Model { get; }

    public LanguageFeatures Features { get; }

    public MarkerService Markers { get; }

    public Uri DocumentUri { get; }

    /// <summary>The URI the server knows the document by.</summary>
    public string Uri { get; }

    public string UriKey { get; }

    /// <summary>The server's language id of the document.</summary>
    public string LanguageId { get; private set; }

    /// <summary>Whether the server has the document (didOpen sent, or the server does not sync yet and the features apply).</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether <c>textDocument/didOpen</c> has actually been sent for the current open lifecycle.</summary>
    public bool DidOpenSent { get; private set; }

    /// <summary>The version the server last got.</summary>
    public int Version { get; private set; }

    public bool IsDetached => _detached;

    public CancellationToken DetachToken => _detachCts.Token;

    public TextDocumentIdentifier Identifier => new(Uri);

    /// <summary>
    /// Backward-compatible accessor for the default/primary <c>resultId</c> returned by <c>textDocument/diagnostic</c>.
    /// </summary>
    public string? LastDiagnosticResultId
    {
        get
        {
            lock (_pullLock)
            {
                if (_pullBuckets.Count == 0)
                {
                    return null;
                }
                if (_pullBuckets.TryGetValue(string.Empty, out var defaultBucket) && defaultBucket.ResultId is not null)
                {
                    return defaultBucket.ResultId;
                }
                foreach (var bucket in _pullBuckets.Values)
                {
                    if (bucket.ResultId is not null)
                    {
                        return bucket.ResultId;
                    }
                }
                return null;
            }
        }
        set
        {
            lock (_pullLock)
            {
                if (value is null)
                {
                    _pullBuckets.Clear();
                    return;
                }
                if (!_pullBuckets.TryGetValue(string.Empty, out var bucket))
                {
                    bucket = new PullDiagnosticBucket();
                    _pullBuckets[string.Empty] = bucket;
                }
                bucket.ResultId = value;
            }
        }
    }

    /// <summary>The diagnostics currently applied to this document, if any.</summary>
    public IReadOnlyList<LspPublishedDiagnostic> CurrentDiagnostics => _diagnostics?.Items ?? [];

    public string? GetDiagnosticResultId(string? identifier)
    {
        lock (_pullLock)
        {
            return _pullBuckets.TryGetValue(BucketKey(identifier), out var bucket) ? bucket.ResultId : null;
        }
    }

    public void UpdateDiagnosticBucketFull(string? identifier, string? resultId, IReadOnlyList<LspPublishedDiagnostic> items)
    {
        lock (_pullLock)
        {
            var key = BucketKey(identifier);
            if (!_pullBuckets.TryGetValue(key, out var bucket))
            {
                bucket = new PullDiagnosticBucket();
                _pullBuckets[key] = bucket;
            }
            bucket.ResultId = resultId;
            bucket.Items = items;
        }
    }

    public void UpdateDiagnosticBucketUnchanged(string? identifier, string? resultId)
    {
        lock (_pullLock)
        {
            var key = BucketKey(identifier);
            if (!_pullBuckets.TryGetValue(key, out var bucket))
            {
                bucket = new PullDiagnosticBucket();
                _pullBuckets[key] = bucket;
            }
            if (!string.IsNullOrEmpty(resultId))
            {
                bucket.ResultId = resultId;
            }
        }
    }

    public void PrunePullDiagnosticBuckets(IReadOnlyList<string?> activeIdentifiers)
    {
        lock (_pullLock)
        {
            if (_pullBuckets.Count == 0)
            {
                return;
            }
            var allowed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var identifier in activeIdentifiers)
            {
                allowed.Add(BucketKey(identifier));
            }
            List<string>? toRemove = null;
            foreach (var key in _pullBuckets.Keys)
            {
                if (!allowed.Contains(key))
                {
                    (toRemove ??= []).Add(key);
                }
            }
            if (toRemove is not null)
            {
                foreach (var key in toRemove)
                {
                    _pullBuckets.Remove(key);
                }
            }
        }
    }

    public void ClearPullDiagnosticBuckets()
    {
        lock (_pullLock)
        {
            _pullBuckets.Clear();
        }
    }

    public IReadOnlyList<LspPublishedDiagnostic> BuildMergedPullDiagnostics(IReadOnlyList<string?>? preferredOrder = null)
    {
        lock (_pullLock)
        {
            if (_pullBuckets.Count == 0)
            {
                return [];
            }
            var merged = new List<LspPublishedDiagnostic>();
            var seen = new HashSet<DiagnosticDedupKey>();
            var visitedBuckets = new HashSet<string>(StringComparer.Ordinal);

            if (preferredOrder is not null)
            {
                foreach (var identifier in preferredOrder)
                {
                    var key = BucketKey(identifier);
                    if (visitedBuckets.Add(key) && _pullBuckets.TryGetValue(key, out var bucket))
                    {
                        AppendDeduplicated(bucket.Items, merged, seen);
                    }
                }
            }

            foreach (var (key, bucket) in _pullBuckets)
            {
                if (visitedBuckets.Add(key))
                {
                    AppendDeduplicated(bucket.Items, merged, seen);
                }
            }

            return merged;
        }
    }

    internal static void AppendDeduplicated(
        IReadOnlyList<LspPublishedDiagnostic> source,
        List<LspPublishedDiagnostic> destination,
        HashSet<DiagnosticDedupKey> seen)
    {
        foreach (var item in source)
        {
            var m = item.Marker;
            var key = new DiagnosticDedupKey(
                m.StartLineNumber,
                m.StartColumn,
                m.EndLineNumber,
                m.EndColumn,
                m.Severity,
                m.Code,
                m.Message);
            if (seen.Add(key))
            {
                destination.Add(item);
            }
        }
    }

    private static string BucketKey(string? identifier) => string.IsNullOrEmpty(identifier) ? string.Empty : identifier;

    /// <summary>Opens the document: didOpen (when the server wants it), the model's events, the providers.</summary>
    public void Open()
    {
        if (IsOpen || _detached || Model.IsDisposed())
        {
            return;
        }
        if (!_subscribed)
        {
            Model.DidChangeContent += OnDidChangeContent;
            Model.DidChangeLanguage += OnDidChangeLanguage;
            Model.WillDispose += OnWillDispose;
            _subscribed = true;
        }
        SendOpen();
        _registration = _client.AcquireRegistration(Features, LanguageId);
        if (_client.Capabilities is { DiagnosticProvider: true })
        {
            SchedulePullDiagnostics(debounced: false);
        }
    }

    /// <summary>
    /// Sends <c>textDocument/didOpen</c> retroactively when a server (such as <c>csharp-ls</c>) dynamically registers
    /// <c>textDocument/didOpen</c> after this document was already attached.
    /// </summary>
    public void EnsureDidOpenSent()
    {
        if (_detached || !IsOpen || DidOpenSent || !SyncsOpenClose || Model.IsDisposed()
            || _client.Connection is not { IsClosed: false } connection)
        {
            return;
        }
        Version = Model.GetVersionId();
        SendDidOpenNotification(connection);
    }

    public void Dispose()
    {
        Detach(sendClose: true);
        _client.RemoveDocument(this);
    }

    /// <summary>Stops syncing: unsubscribes, releases the providers, removes the markers and (if asked) sends didClose.</summary>
    public void Detach(bool sendClose)
    {
        if (_detached)
        {
            return;
        }
        _detached = true;
        CancelPendingPullDiagnostics();
        ClearPullDiagnosticBuckets();
        try
        {
            _detachCts.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
        if (_subscribed)
        {
            Model.DidChangeContent -= OnDidChangeContent;
            Model.DidChangeLanguage -= OnDidChangeLanguage;
            Model.WillDispose -= OnWillDispose;
            _subscribed = false;
        }
        if (_registration is not null)
        {
            _client.ReleaseRegistration(_registration);
            _registration = null;
        }
        if (_diagnostics is not null)
        {
            Markers.Remove(_client.MarkerOwner, [Model.Uri]);
            _diagnostics = null;
        }
        if (IsOpen && sendClose)
        {
            SendClose();
        }
        IsOpen = false;
        DidOpenSent = false;
        _detachCts.Dispose();
    }

    /// <summary>Sends <c>textDocument/didSave</c> when negotiated by the server, and triggers pull diagnostics if supported.</summary>
    public void NotifyDidSave(string? savedText = null)
    {
        if (_detached || !IsOpen || !_client.IsRunning || _client.Connection is not { IsClosed: false } connection
            || _client.Capabilities is not { } capabilities)
        {
            return;
        }
        if (capabilities.Save)
        {
            var parameters = new DidSaveTextDocumentParams(Identifier)
            {
                Text = capabilities.SaveIncludeText ? (savedText ?? (Model.IsDisposed() ? null : Model.GetValue())) : null,
            };
            connection.SendNotification("textDocument/didSave", parameters, s_json.DidSaveTextDocumentParams);
            _client.NotifyProtocolEvent(LanguageClientProtocolEventKind.DidSave, DocumentUri, Version);
        }
        if (capabilities.DiagnosticProvider)
        {
            SchedulePullDiagnostics(debounced: false);
        }
    }

    /// <summary>Cancels any pending automatic pull diagnostics request for this document.</summary>
    public void CancelPendingPullDiagnostics()
    {
        CancellationTokenSource? previous;
        lock (_pullLock)
        {
            previous = _pullCts;
            _pullCts = null;
        }
        if (previous is not null)
        {
            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            previous.Dispose();
        }
    }

    /// <summary>
    /// Schedules an automatic <c>textDocument/diagnostic</c> pull for this document, cancelling any prior pending or
    /// in-flight pull.
    /// </summary>
    public void SchedulePullDiagnostics(bool debounced)
    {
        if (_detached || !IsOpen || !_client.IsRunning || Model.IsDisposed() || _client.Capabilities is not { DiagnosticProvider: true })
        {
            return;
        }
        var expectedVersion = Model.GetVersionId();
        CancellationTokenSource? previous;
        CancellationTokenSource next;
        lock (_pullLock)
        {
            if (_detached)
            {
                return;
            }
            previous = _pullCts;
            try
            {
                next = CancellationTokenSource.CreateLinkedTokenSource(_detachCts.Token);
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            _pullCts = next;
        }
        if (previous is not null)
        {
            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            previous.Dispose();
        }
        _ = _client.RunScheduledPullDiagnosticsAsync(this, debounced, expectedVersion, next.Token);
    }

    /// <summary>Shows the published diagnostics as markers on the model; returns false if detached or stale.</summary>
    public bool ApplyDiagnostics(LspPublishedDiagnostics diagnostics)
    {
        if (_detached || Model.IsDisposed())
        {
            return false;
        }
        if (diagnostics.Version is { } publishedVersion && publishedVersion < Model.GetVersionId())
        {
            return false;
        }
        _diagnostics = diagnostics.Items.Count == 0 ? null : diagnostics;
        Markers.ChangeOne(_client.MarkerOwner, Model.Uri, diagnostics.Items.Select(static item => item.Marker).ToList());
        return true;
    }

    /// <summary>The protocol values of the published diagnostics that touch a range (a code action's context).</summary>
    public IReadOnlyList<JsonElement> GetDiagnosticsIn(TextRange range)
    {
        if (_diagnostics is null)
        {
            return [];
        }
        var result = new List<JsonElement>();
        foreach (var item in _diagnostics.Items)
        {
            var marker = item.Marker;
            var markerRange = new TextRange(marker.StartLineNumber, marker.StartColumn, marker.EndLineNumber, marker.EndColumn);
            if (TextRange.AreIntersectingOrTouching(markerRange, range))
            {
                result.Add(item.Raw);
            }
        }
        return result;
    }

    private bool SyncsOpenClose => _client.Capabilities is { OpenClose: true };

    private void SendOpen()
    {
        IsOpen = true;
        Version = Model.GetVersionId();
        if (!SyncsOpenClose || _client.Connection is not { } connection)
        {
            return;
        }
        SendDidOpenNotification(connection);
    }

    private void SendDidOpenNotification(JsonRpcConnection connection)
    {
        DidOpenSent = true;
        var item = new TextDocumentItem(Uri, LanguageId, Version, Model.GetValue());
        connection.SendNotification("textDocument/didOpen", new DidOpenTextDocumentParams(item), s_json.DidOpenTextDocumentParams);
        _client.NotifyProtocolEvent(LanguageClientProtocolEventKind.DidOpen, DocumentUri, Version);
    }

    private void SendClose()
    {
        if (!DidOpenSent || !SyncsOpenClose || _client.Connection is not { } connection)
        {
            DidOpenSent = false;
            return;
        }
        DidOpenSent = false;
        connection.SendNotification("textDocument/didClose", new DidCloseTextDocumentParams(Identifier), s_json.DidCloseTextDocumentParams);
        _client.NotifyProtocolEvent(LanguageClientProtocolEventKind.DidClose, DocumentUri, Version);
    }

    private void OnDidChangeContent(ModelContentChangedEvent e)
    {
        if (!IsOpen || _client.Connection is not { } connection || _client.Capabilities is not { } capabilities)
        {
            return;
        }
        Version = e.VersionId;
        TextDocumentContentChangeEvent[] changes;
        switch (capabilities.SyncKind)
        {
            case LspTextDocumentSyncKind.Incremental when !e.IsFlush && !e.IsEolChange:
                // The model's changes of one edit all refer to the text before it and come last-in-document first, so the
                // server can apply them in order (as vscode's language client sends them).
                changes = new TextDocumentContentChangeEvent[e.Changes.Count];
                for (var i = 0; i < e.Changes.Count; i++)
                {
                    var change = e.Changes[i];
                    changes[i] = new TextDocumentContentChangeEvent(change.Text)
                    {
                        Range = LspConvert.FromRange(change.Range),
                        RangeLength = change.RangeLength,
                    };
                }
                break;
            case LspTextDocumentSyncKind.Incremental:
            case LspTextDocumentSyncKind.Full:
                changes = [new TextDocumentContentChangeEvent(Model.GetValue())];
                break;
            default:
                return;
        }
        var parameters = new DidChangeTextDocumentParams(new VersionedTextDocumentIdentifier(Uri, e.VersionId), changes);
        connection.SendNotification("textDocument/didChange", parameters, s_json.DidChangeTextDocumentParams);
        _client.NotifyProtocolEvent(LanguageClientProtocolEventKind.DidChange, DocumentUri, e.VersionId);
        if (capabilities.DiagnosticProvider)
        {
            SchedulePullDiagnostics(debounced: true);
        }
    }

    private void OnDidChangeLanguage(ModelLanguageChangedEvent e)
    {
        if (_languageIdOverride is not null || !IsOpen)
        {
            return;
        }
        // The server sees a language change as a close and an open (as vscode's language client); the providers move to
        // the new language.
        CancelPendingPullDiagnostics();
        ClearPullDiagnosticBuckets();
        SendClose();
        if (_registration is not null)
        {
            _client.ReleaseRegistration(_registration);
            _registration = null;
        }
        IsOpen = false;
        LanguageId = e.NewLanguage;
        SendOpen();
        _registration = _client.AcquireRegistration(Features, LanguageId);
        if (_client.Capabilities is { DiagnosticProvider: true })
        {
            SchedulePullDiagnostics(debounced: false);
        }
    }

    private void OnWillDispose() => Dispose();
}
