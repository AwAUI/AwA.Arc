using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Pdf;

/// <summary>Request parameters for rasterizing a PDF page or thumbnail into a <see cref="PdfPageImage"/>.</summary>
public readonly record struct PdfPageRenderRequest(
    int PageIndex,
    int PixelWidth,
    int PixelHeight,
    int RotationDegrees = 0,
    bool IsThumbnail = false);

/// <summary>Rendered RGBA bitmap for a PDF page; owns the underlying <see cref="Bitmap"/>.</summary>
public sealed class PdfPageImage : IDisposable
{
    public PdfPageImage(Bitmap bitmap)
    {
        Bitmap = bitmap ?? throw new ArgumentNullException(nameof(bitmap));
    }

    public Bitmap Bitmap { get; }
    public int Width => Bitmap.Width;
    public int Height => Bitmap.Height;

    public void Dispose() => Bitmap.Dispose();
}

/// <summary>An open PDF document providing page sizes, raster rendering, labels, outline, text extraction, and links.</summary>
public abstract class PdfDocument : IDisposable
{
    public abstract int PageCount { get; }
    public abstract PdfDocumentInfo Info { get; }
    public abstract Size GetPageSize(int pageIndex);
    public abstract ValueTask<PdfPageImage?> RenderAsync(PdfPageRenderRequest request, CancellationToken cancellationToken);
    public abstract string? GetPageLabel(int pageIndex);
    public abstract Task<IReadOnlyList<PdfOutlineItem>> GetOutlineAsync(CancellationToken cancellationToken);
    public abstract Task<PdfPageText> GetPageTextAsync(int pageIndex, CancellationToken cancellationToken);
    public abstract Task<IReadOnlyList<PdfLink>> GetLinksAsync(int pageIndex, CancellationToken cancellationToken);
    public abstract void Dispose();

    public event EventHandler? PagesChanged;
    public event EventHandler? PageLabelsChanged;

    protected void RaisePagesChanged() => PagesChanged?.Invoke(this, EventArgs.Empty);
    protected void RaisePageLabelsChanged() => PageLabelsChanged?.Invoke(this, EventArgs.Empty);
}

public sealed record PdfDocumentInfo
{
    public string? Title { get; init; }
    public string? Author { get; init; }
    public string? Subject { get; init; }
    public string? Keywords { get; init; }
    public string? Creator { get; init; }
    public string? Producer { get; init; }
    public DateTimeOffset? Created { get; init; }
    public DateTimeOffset? Modified { get; init; }
}

public sealed class PdfOutlineItem
{
    public PdfOutlineItem(string title, PdfDestination? destination = null, IReadOnlyList<PdfOutlineItem>? children = null)
    {
        Title = title;
        Destination = destination;
        Children = children ?? [];
    }

    public string Title { get; }
    public PdfDestination? Destination { get; }
    public IReadOnlyList<PdfOutlineItem> Children { get; }
}

public sealed record PdfDestination(int PageIndex, Point? PointInPage = null);

public sealed record PdfLink(Rect Bounds, PdfDestination? Destination, Uri? Uri);
