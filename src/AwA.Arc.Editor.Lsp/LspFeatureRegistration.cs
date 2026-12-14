// The server's features as language feature providers: one registration per registry set (an editor's
// LanguageFeatures) and language, shared by the attached documents that use it, registering only what the server's
// capabilities announce (and refreshing when client/registerCapability or client/unregisterCapability updates them).

using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Lsp.Protocol;

namespace AwA.Arc.Editor.Lsp;

internal sealed class LspFeatureRegistration
{
    private readonly LspServerCapabilities _capabilities;
    private readonly List<IDisposable> _registrations = new();
    private int _references;
    private bool _disposed;

    public LspFeatureRegistration(LanguageClient client, LanguageFeatures features, string languageId, LspServerCapabilities capabilities)
    {
        Features = features;
        LanguageId = languageId;
        _capabilities = capabilities;
        Providers = new LspProviders(client, capabilities);
        RegisterAll();
    }

    public LanguageFeatures Features { get; }

    public string LanguageId { get; }

    public LspProviders Providers { get; }

    /// <summary>How many providers are registered (for tests).</summary>
    public int Count => _registrations.Count;

    public void AddReference() => _references++;

    /// <summary>Refreshes registered providers after dynamic capability registration or unregistration.</summary>
    public void Refresh()
    {
        if (_disposed)
        {
            return;
        }
        DisposeRegistrations();
        Providers.RefreshCapabilities();
        RegisterAll();
    }

    /// <summary>Drops a reference; true (and the providers are unregistered) when it was the last.</summary>
    public bool Release()
    {
        if (--_references > 0)
        {
            return false;
        }
        _disposed = true;
        DisposeRegistrations();
        return true;
    }

    private void RegisterAll()
    {
        LanguageSelector selector = LanguageId;
        var p = Providers;
        var c = _capabilities;

        Add(c.Completion, () => Features.CompletionProvider.Register(selector, p));
        Add(c.Hover, () => Features.HoverProvider.Register(selector, p));
        Add(c.SignatureHelp, () => Features.SignatureHelpProvider.Register(selector, p));
        Add(c.Definition, () => Features.DefinitionProvider.Register(selector, p));
        Add(c.Declaration, () => Features.DeclarationProvider.Register(selector, p));
        Add(c.Implementation, () => Features.ImplementationProvider.Register(selector, p));
        Add(c.TypeDefinition, () => Features.TypeDefinitionProvider.Register(selector, p));
        Add(c.References, () => Features.ReferenceProvider.Register(selector, p));
        Add(c.DocumentHighlight, () => Features.DocumentHighlightProvider.Register(selector, p));
        Add(c.Rename, () => Features.RenameProvider.Register(selector, p));
        Add(c.CodeAction, () => Features.CodeActionProvider.Register(selector, p));
        Add(c.CodeLens, () => Features.CodeLensProvider.Register(selector, p));
        Add(c.DocumentFormatting, () => Features.DocumentFormattingEditProvider.Register(selector, p));
        Add(c.DocumentRangeFormatting, () => Features.DocumentRangeFormattingEditProvider.Register(selector, p));
        Add(c.OnTypeFormattingTriggerCharacters is { Count: > 0 }, () => Features.OnTypeFormattingEditProvider.Register(selector, p));
        Add(c.DocumentSymbol, () => Features.DocumentSymbolProvider.Register(selector, p));
        Add(c.FoldingRange, () => Features.FoldingRangeProvider.Register(selector, p));
        Add(c.SelectionRange, () => Features.SelectionRangeProvider.Register(selector, p));
        Add(c.SemanticTokensLegend is not null && c.SemanticTokensFull, () => Features.DocumentSemanticTokensProvider.Register(selector, p));
        Add(c.SemanticTokensLegend is not null && c.SemanticTokensRange, () => Features.DocumentRangeSemanticTokensProvider.Register(selector, p));
        Add(c.InlayHint, () => Features.InlayHintsProvider.Register(selector, p));
        Add(c.Color, () => Features.ColorProvider.Register(selector, p));
        Add(c.LinkedEditingRange, () => Features.LinkedEditingRangeProvider.Register(selector, p));
    }

    private void DisposeRegistrations()
    {
        for (var i = _registrations.Count - 1; i >= 0; i--)
        {
            _registrations[i].Dispose();
        }
        _registrations.Clear();
    }

    private void Add(bool announced, Func<IDisposable> register)
    {
        if (announced)
        {
            _registrations.Add(register());
        }
    }
}
