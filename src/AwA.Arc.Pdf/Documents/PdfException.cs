using System;

namespace AwA.Arc.Pdf;

/// <summary>Why a PDF could not be opened.</summary>
public enum PdfErrorKind
{
    BackendUnavailable,
    NotFound,
    Network,
    Corrupt,
    Unsupported,
    PasswordRequired,
    Aborted,
}

/// <summary>A failure to open a PDF. Its message never contains a password.</summary>
public sealed class PdfException : Exception
{
    public PdfException(PdfErrorKind kind, string? message = null, Exception? innerException = null)
        : base(message ?? DefaultMessage(kind), innerException)
    {
        Kind = kind;
    }

    public PdfErrorKind Kind { get; }

    private static string DefaultMessage(PdfErrorKind kind) => kind switch
    {
        PdfErrorKind.BackendUnavailable => "No PDF backend is configured. Register a native PDFium or browser backend via ArcPdf.Backend.",
        PdfErrorKind.NotFound => "The PDF was not found.",
        PdfErrorKind.Network => "The PDF could not be downloaded.",
        PdfErrorKind.Corrupt => "The file is damaged or is not a valid PDF.",
        PdfErrorKind.Unsupported => "The PDF uses a feature the backend does not support.",
        PdfErrorKind.PasswordRequired => "The PDF needs a password, or the provided password is incorrect.",
        _ => "Opening the PDF was aborted.",
    };
}
