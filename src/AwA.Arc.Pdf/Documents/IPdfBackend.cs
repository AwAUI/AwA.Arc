using System;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Pdf;

/// <summary>Opens PDF documents for one platform; set <see cref="ArcPdf.Backend"/> to choose it.</summary>
public interface IPdfBackend
{
    /// <summary>A short name for diagnostics: <c>"pdfium"</c>, <c>"pdfjs"</c>, <c>"simulated"</c>, or <c>"none"</c>.</summary>
    string Name { get; }

    /// <summary>Whether the backend renders real PDF documents.</summary>
    bool IsReal { get; }

    /// <summary>
    /// Opens a document. Missing or incorrect passwords throw <see cref="PdfException"/> with
    /// <see cref="PdfErrorKind.PasswordRequired"/>.
    /// </summary>
    Task<PdfDocument> OpenAsync(PdfSource source, string? password, CancellationToken cancellationToken);
}

/// <summary>Extension point for registering a native PDFium backend implementation.</summary>
public interface INativePdfiumBackendFactory
{
    bool IsAvailable { get; }
    IPdfBackend Create();
}

/// <summary>Process-wide PDF backend registry. Native PDFium or browser packages replace the default at startup.</summary>
public static class ArcPdf
{
    private static IPdfBackend s_backend = NoPdfBackend.Instance;

    public static IPdfBackend Backend
    {
        get => s_backend;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(value, s_backend)) return;
            s_backend = value;
            BackendChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    public static event EventHandler? BackendChanged;

    /// <summary>Registers a native PDFium backend when available through the provided factory.</summary>
    public static bool TryUseNativePdfium(INativePdfiumBackendFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (!factory.IsAvailable) return false;
        Backend = factory.Create();
        return true;
    }

    /// <summary>Resets <see cref="Backend"/> back to the default unavailable backend.</summary>
    public static void ResetBackend()
    {
        Backend = NoPdfBackend.Instance;
    }
}

/// <summary>Default backend indicating no native/browser PDF renderer is registered yet.</summary>
internal sealed class NoPdfBackend : IPdfBackend
{
    public static readonly NoPdfBackend Instance = new();

    private NoPdfBackend() { }

    public string Name => "none";
    public bool IsReal => false;

    public Task<PdfDocument> OpenAsync(PdfSource source, string? password, CancellationToken cancellationToken)
        => Task.FromException<PdfDocument>(new PdfException(PdfErrorKind.BackendUnavailable));
}
