using AwA.Arc.Editor.Lsp;

namespace AwA.Arc;

/// <summary>Connects a <see cref="CodeEditor"/> to a language server through a <see cref="LanguageClient"/>.</summary>
public static class CodeEditorLanguageClientExtensions
{
    public static IDisposable AttachLanguageClient(this CodeEditor editor, LanguageClient client, Uri documentUri, string? languageId = null)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(documentUri);
        return client.Attach(editor.Model, editor.LanguageFeatures, editor.MarkerService, documentUri, languageId);
    }
}
