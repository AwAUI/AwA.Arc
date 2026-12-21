using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Zoom fit strategy for <see cref="PageViewer"/>.</summary>
public enum PageFitMode
{
    /// <summary>The zoom stays where it is set.</summary>
    None,

    /// <summary>Pages fill the viewport width (widest page/spread in continuous/two-page, current page in single).</summary>
    Width,

    /// <summary>Pages fill the viewport height (tallest page in continuous/two-page, current page in single).</summary>
    Height,

    /// <summary>A whole page (or two-page spread) fits inside the viewport.</summary>
    Page,
}

/// <summary>Page arrangement mode for <see cref="PageViewer"/>.</summary>
public enum PageLayoutMode
{
    /// <summary>Only the current page; moving between pages swaps it.</summary>
    Single,

    /// <summary>All pages in one vertical scrolling column.</summary>
    Continuous,

    /// <summary>Two pages side by side per spread row in a scrolling column.</summary>
    TwoPage,
}

/// <summary>Pointer drag behavior for <see cref="PageViewer"/>.</summary>
public enum PageInteractionMode
{
    /// <summary>Dragging goes to the page layers (such as text selection).</summary>
    Select,

    /// <summary>Dragging pans the view.</summary>
    Pan,
}

/// <summary>Discrete 90-degree page rotation values for <see cref="PageViewer"/>.</summary>
public enum PageRotation
{
    Rotate0 = 0,
    Rotate90 = 90,
    Rotate180 = 180,
    Rotate270 = 270,
}

/// <summary>Helpers for normalizing and stepping discrete 90° page rotations.</summary>
public static class PageRotationHelper
{
    /// <summary>Normalizes any degree angle to 0, 90, 180, or 270.</summary>
    public static int Normalize(int degrees)
    {
        int snapped = ((degrees % 360) + 360) % 360;
        int quadrant = (int)Math.Round(snapped / 90.0) % 4;
        return quadrant * 90;
    }

    /// <summary>Rotates clockwise by 90 degrees.</summary>
    public static int RotateClockwise(int degrees) => (Normalize(degrees) + 90) % 360;

    /// <summary>Rotates counter-clockwise by 90 degrees.</summary>
    public static int RotateCounterClockwise(int degrees) => (Normalize(degrees) + 270) % 360;

    /// <summary>True when width and height are swapped (90° or 270°).</summary>
    public static bool IsQuarterTurn(int degrees)
    {
        int norm = Normalize(degrees);
        return norm is 90 or 270;
    }

    /// <summary>Returns the effective page size after applying <paramref name="degrees"/> rotation.</summary>
    public static Size ApplyToSize(Size size, int degrees)
        => IsQuarterTurn(degrees) ? new Size(size.Height, size.Width) : size;
}

/// <summary>One document page displayed inside <see cref="PageViewer"/>.</summary>
public sealed record PageViewerPage(
    string Id,
    string? Title = null,
    float Width = 420f,
    float Height = 560f,
    Node? Content = null,
    Bitmap? Image = null);

/// <summary>Event data raised when <see cref="PageViewer"/> changes its current page.</summary>
public readonly record struct PageChangedEventArgs(int OldIndex, int NewIndex);

/// <summary>Integer pixel rectangle inside a rendered page target.</summary>
public readonly record struct PagePixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public bool Contains(PagePixelRect other)
        => other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;
}

/// <summary>What <see cref="IPageSource.RenderAsync"/> is asked to draw.</summary>
/// <param name="PageIndex">Zero-based page index.</param>
/// <param name="TargetSize">Whole-page target pixel size.</param>
/// <param name="Region">
/// Null draws the whole page into a bitmap of <paramref name="TargetSize"/>. Otherwise only this rectangle,
/// in the coordinates of <paramref name="TargetSize"/>, into a bitmap of the rectangle's size (detail layer at high zoom).
/// </param>
public readonly record struct PageRenderRequest(int PageIndex, PixelSize TargetSize, PagePixelRect? Region);

/// <summary>A rendered page bitmap returned by <see cref="IPageSource.RenderAsync"/>.</summary>
public sealed class PageImage
{
    /// <summary>Wraps a rendered bitmap.</summary>
    /// <param name="bitmap">The rendered pixels.</param>
    /// <param name="ownsBitmap">True hands ownership to the viewer, which disposes it after eviction.</param>
    public PageImage(Bitmap bitmap, bool ownsBitmap = true)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        Bitmap = bitmap;
        OwnsBitmap = ownsBitmap;
    }

    /// <summary>The rendered pixels.</summary>
    public Bitmap Bitmap { get; }

    /// <summary>True when the viewer disposes <see cref="Bitmap"/> after evicting it.</summary>
    public bool OwnsBitmap { get; }
}

/// <summary>
/// A set of pages a <see cref="PageViewer"/> shows and renders on demand. Sizes are in page DIPs: at zoom 1.0
/// a page renders at <see cref="GetPageSize"/>.
/// </summary>
public interface IPageSource
{
    /// <summary>How many pages there are.</summary>
    int PageCount { get; }

    /// <summary>The size of a page in page DIPs.</summary>
    Size GetPageSize(int pageIndex);

    /// <summary>
    /// Renders a page or a detail region of it. Return null when the page has no bitmap for now (the viewer
    /// keeps its placeholder), and throw <see cref="OperationCanceledException"/> when cancelled.
    /// </summary>
    ValueTask<PageImage?> RenderAsync(PageRenderRequest request, CancellationToken cancellationToken);

    /// <summary>Raised when the page count or any page size changes; the viewer drops cached bitmaps and re-queries.</summary>
    event EventHandler? PagesChanged;
}

/// <summary>
/// An <see cref="IPageSource"/> over a collection of pictures (<see cref="Bitmap"/>, <see cref="PageImage"/>, or
/// <see cref="PageViewerPage"/>). Follows <see cref="INotifyCollectionChanged"/> while <see cref="PagesChanged"/> has
/// subscribers. Owned externally (viewer does not dispose source bitmaps).
/// </summary>
public sealed class ImagePageSource : IPageSource
{
    private static readonly Size s_defaultPageSize = new(816f, 1056f);

    private readonly IEnumerable _images;
    private object[] _items = Array.Empty<object>();
    private Size? _firstKnownSize;
    private EventHandler? _pagesChanged;

    /// <summary>Wraps a collection of pictures or page descriptors.</summary>
    public ImagePageSource(IEnumerable images)
    {
        ArgumentNullException.ThrowIfNull(images);
        _images = images;
        Snapshot();
    }

    /// <inheritdoc />
    public int PageCount => _items.Length;

    /// <inheritdoc />
    public event EventHandler? PagesChanged
    {
        add
        {
            bool first = _pagesChanged is null;
            _pagesChanged += value;
            if (first && _images is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged += OnCollectionChanged;
                Snapshot();
            }
        }
        remove
        {
            _pagesChanged -= value;
            if (_pagesChanged is null && _images is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged -= OnCollectionChanged;
            }
        }
    }

    /// <inheritdoc />
    public Size GetPageSize(int pageIndex)
    {
        if ((uint)pageIndex >= (uint)_items.Length)
        {
            return s_defaultPageSize;
        }
        return KnownSize(_items[pageIndex]) ?? _firstKnownSize ?? s_defaultPageSize;
    }

    /// <inheritdoc />
    public ValueTask<PageImage?> RenderAsync(PageRenderRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Region is not null || (uint)request.PageIndex >= (uint)_items.Length)
        {
            return ValueTask.FromResult<PageImage?>(null);
        }

        object item = _items[request.PageIndex];
        if (item is Bitmap bitmap && !bitmap.IsDisposed)
        {
            return ValueTask.FromResult<PageImage?>(new PageImage(bitmap, ownsBitmap: false));
        }
        if (item is PageImage pageImage && !pageImage.Bitmap.IsDisposed)
        {
            return ValueTask.FromResult<PageImage?>(new PageImage(pageImage.Bitmap, ownsBitmap: false));
        }
        if (item is PageViewerPage { Image: { IsDisposed: false } pageBmp })
        {
            return ValueTask.FromResult<PageImage?>(new PageImage(pageBmp, ownsBitmap: false));
        }
        return ValueTask.FromResult<PageImage?>(null);
    }

    private static Size? KnownSize(object item) => item switch
    {
        Bitmap bmp when !bmp.IsDisposed => new Size(bmp.Width, bmp.Height),
        PageImage img when !img.Bitmap.IsDisposed => new Size(img.Bitmap.Width, img.Bitmap.Height),
        PageViewerPage page => new Size(MathF.Max(1f, page.Width), MathF.Max(1f, page.Height)),
        _ => null,
    };

    private void Snapshot()
    {
        var items = new List<object>();
        foreach (var item in _images)
        {
            if (item is not null)
            {
                items.Add(item);
            }
        }
        _items = items.ToArray();
        _firstKnownSize = null;
        foreach (var item in _items)
        {
            if (KnownSize(item) is { } size)
            {
                _firstKnownSize = size;
                break;
            }
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        Snapshot();
        _pagesChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>
/// Adapter exposing <see cref="PageViewer.Pages"/> through <see cref="IPageSource"/> so both declarative
/// <see cref="PageViewerPage"/> lists and on-demand <see cref="IPageSource"/> providers share the same
/// O(log n) virtualized layout and LRU render pipeline.
/// </summary>
internal sealed class PageViewerPageSource : IPageSource
{
    private IReadOnlyList<PageViewerPage> _pages;

    public PageViewerPageSource(IReadOnlyList<PageViewerPage> pages)
    {
        _pages = pages;
    }

    public IReadOnlyList<PageViewerPage> Pages => _pages;

    public int PageCount => _pages.Count;

    public event EventHandler? PagesChanged;

    public void Update(IReadOnlyList<PageViewerPage> pages)
    {
        _pages = pages;
        PagesChanged?.Invoke(this, EventArgs.Empty);
    }

    public Size GetPageSize(int pageIndex)
    {
        if ((uint)pageIndex >= (uint)_pages.Count)
        {
            return new Size(420f, 560f);
        }
        var p = _pages[pageIndex];
        return new Size(MathF.Max(1f, p.Width), MathF.Max(1f, p.Height));
    }

    public ValueTask<PageImage?> RenderAsync(PageRenderRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Region is not null || (uint)request.PageIndex >= (uint)_pages.Count)
        {
            return ValueTask.FromResult<PageImage?>(null);
        }
        var bmp = _pages[request.PageIndex].Image;
        if (bmp is not null && !bmp.IsDisposed)
        {
            return ValueTask.FromResult<PageImage?>(new PageImage(bmp, ownsBitmap: false));
        }
        return ValueTask.FromResult<PageImage?>(null);
    }
}

/// <summary>Where a <see cref="PageLayer"/> draws a page.</summary>
/// <param name="PageIndex">Zero-based page index.</param>
/// <param name="PageBounds">The page rectangle in presenter surface coordinates.</param>
/// <param name="Scale">Presenter DIPs per page DIP (current zoom).</param>
/// <param name="RotationDegrees">Current page rotation in degrees (0, 90, 180, or 270).</param>
public readonly record struct PageLayerContext(int PageIndex, Rect PageBounds, double Scale, int RotationDegrees = 0);

/// <summary>A pointer event on a page delivered to <see cref="PageLayer"/> instances.</summary>
public sealed class PageLayerPointerArgs
{
    internal PageLayerPointerArgs(int pageIndex, Point pointInPage, KeyModifiers modifiers, int clickCount)
    {
        PageIndex = pageIndex;
        PointInPage = pointInPage;
        Modifiers = modifiers;
        ClickCount = clickCount;
    }

    /// <summary>The page under the pointer; while a layer holds a drag, the nearest page.</summary>
    public int PageIndex { get; }

    /// <summary>The pointer in page DIPs from the top-left corner of the page.</summary>
    public Point PointInPage { get; }

    /// <summary>The modifier keys held.</summary>
    public KeyModifiers Modifiers { get; }

    /// <summary>Click count for presses (0 for moves and releases).</summary>
    public int ClickCount { get; }

    /// <summary>Set to true to stop propagation to earlier layers and claim pointer drag.</summary>
    public bool Handled { get; set; }
}

/// <summary>
/// Draws over pages and takes pointer input on them (<see cref="PageViewer.Layers"/>): highlights, selections,
/// links, annotations. Layers draw in list order over the page bitmap clipped to the page; pointer events go from
/// the last layer to the first until one sets <see cref="PageLayerPointerArgs.Handled"/>.
/// </summary>
public abstract class PageLayer
{
    internal event Action? InvalidateRequested;

    /// <summary>Text engine provided for the active paint pass (may be null outside a text-enabled render host).</summary>
    protected internal TextEngine? CurrentTextEngine { get; internal set; }

    /// <summary>Draws on one visible page. Do not mutate invalidating state inside Render.</summary>
    protected internal abstract void Render(DrawingContext context, in PageLayerContext page);

    /// <summary>Primary pointer press on a page.</summary>
    protected internal virtual void OnPointerPressed(PageLayerPointerArgs e)
    {
    }

    /// <summary>Pointer moved over a page or anywhere while a layer holds a drag.</summary>
    protected internal virtual void OnPointerMoved(PageLayerPointerArgs e)
    {
    }

    /// <summary>Pressed pointer released.</summary>
    protected internal virtual void OnPointerReleased(PageLayerPointerArgs e)
    {
    }

    /// <summary>A drag held by a layer ended without a release.</summary>
    protected internal virtual void OnPointerDragCancelled()
    {
    }

    /// <summary>Requests a redraw of the viewer surface without rebuilding the DOM.</summary>
    public void Invalidate() => InvalidateRequested?.Invoke();
}
