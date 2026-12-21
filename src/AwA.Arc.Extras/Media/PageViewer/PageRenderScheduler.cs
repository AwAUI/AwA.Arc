using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>Snapshot of the visible viewport fed into <see cref="PageRenderScheduler"/>.</summary>
public readonly record struct PageViewState(int First, int Last, double Zoom, double Scale, Rect Viewport);

/// <summary>A cached rendered bitmap entry managed by <see cref="PageRenderScheduler"/>.</summary>
public sealed class PageBitmapEntry
{
    public PageBitmapEntry(int page, PixelSize targetSize, PagePixelRect? region, Bitmap bitmap, bool ownsBitmap)
    {
        Page = page;
        TargetSize = targetSize;
        Region = region;
        Bitmap = bitmap;
        OwnsBitmap = ownsBitmap;
        Bytes = ownsBitmap ? (long)bitmap.Width * bitmap.Height * 4L : 0L;
    }

    public int Page { get; }
    public PixelSize TargetSize { get; }
    public PagePixelRect? Region { get; }
    public Bitmap Bitmap { get; }
    public bool OwnsBitmap { get; }
    public long Bytes { get; }
    internal LinkedListNode<PageBitmapEntry>? Node { get; set; }
}

/// <summary>
/// Viewport-virtualized LRU render scheduler for <see cref="PageViewer"/> (1:1 port of
/// <c>TKCode.Arc/Media/PageViewer/PageRenderScheduler.cs</c>):
/// <list type="bullet">
/// <item>Requests only visible pages ± 1, prioritized nearest to the viewport center.</item>
/// <item>Caps whole-page base bitmaps at <see cref="MaxBasePixels"/> (16 MP) and requests a viewport detail region at high zoom.</item>
/// <item>Defers high-resolution re-renders during active zoom/scroll for <see cref="SettleDelay"/> (120 ms) while stretching cached bitmaps.</item>
/// <item>Maintains a strict byte-budgeted LRU cache that never evicts bitmaps currently drawn on visible pages.</item>
/// <item>Zero idle timers: settle timers run strictly as one-shots during active zoom/detail-scroll and auto-cancel on Reset.</item>
/// </list>
/// </summary>
public sealed class PageRenderScheduler
{
    /// <summary>Maximum pixels for a whole-page base bitmap (16 MP).</summary>
    public const long MaxBasePixels = PageViewerTokens.MaxBasePixels;

    private const int MaxRunning = 4;
    private const double DetailRank = 1e9;
    private const double AuxiliaryRank = 1e12;
    private const double RegionMargin = 0.25;
    private const int RegionGrid = 64;

    private readonly record struct CacheKey(int Page, PixelSize Size, PagePixelRect? Region, bool IsThumbnail = false);

    private sealed class Request
    {
        public required CacheKey Key { get; init; }
        public required bool IsAuxiliary { get; init; }
        public double Rank { get; set; }
        public int Generation { get; init; }
        public CancellationTokenSource? Cancellation { get; set; }
    }

    private sealed class PageState
    {
        public readonly List<PageBitmapEntry> Bases = new(2);
        public PageBitmapEntry? Thumbnail;
        public PageBitmapEntry? Detail;
        public PageBitmapEntry? BestBase;
        public PageBitmapEntry? BestDetail;
        public Request? Running;
    }

    private readonly PageLayoutEngine _layout;
    private readonly Dictionary<int, PageState> _pages = new();
    private readonly Dictionary<CacheKey, PageBitmapEntry> _cache = new();
    private readonly LinkedList<PageBitmapEntry> _lru = new();
    private readonly HashSet<CacheKey> _finishedEmpty = new();
    private readonly HashSet<CacheKey> _failedKeys = new();
    private readonly Dictionary<int, string> _failedPages = new();
    private readonly List<Request> _queue = new();
    private readonly List<Request> _running = new();
    private readonly HashSet<CacheKey> _wanted = new();
    private readonly List<Bitmap> _toDispose = new();

    private IPageSource? _source;
    private IDisposable? _settleTimerHandle;
    private PageViewState _view;
    private bool _hasView;
    private bool _zoomSettling;
    private bool _scrollSettling;
    private bool _pumping;
    private bool _isLoading;
    private int _generation;
    private long _bytes;
    private long _budget = PageViewerTokens.DefaultRenderCacheBytes;
    private string? _lastErrorMessage;

    public PageRenderScheduler(PageLayoutEngine layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        _layout = layout;
    }

    /// <summary>Optional one-shot timer scheduler (wired to UIClock when mounted; null settles immediately).</summary>
    internal Func<TimeSpan, Action, IDisposable>? ScheduleOnce { get; set; }

    /// <summary>Optional UI-thread marshaller for async completions.</summary>
    internal Action<Action>? PostToUi { get; set; }

    /// <summary>Settle delay before requesting sharper bitmaps after zoom/detail-scroll stops (default 120 ms).</summary>
    public TimeSpan SettleDelay { get; set; } = TimeSpan.FromMilliseconds(PageViewerTokens.SettleDelayMs);

    /// <summary>Raised when a bitmap arrives or is evicted so the presenter can repaint.</summary>
    public event Action? Changed;

    /// <summary>Raised when <see cref="IsLoading"/> transitions.</summary>
    public event Action? LoadingChanged;

    /// <summary>Raised when an auxiliary thumbnail bitmap finishes rendering.</summary>
    public event Action<int, PixelSize>? AuxiliaryReady;

    /// <summary>Raised when page render failure state changes.</summary>
    public event Action? FailureChanged;

    /// <summary>When true (or when <see cref="ThumbnailLoader"/> is set), fetches low-res progressive thumbnails before full-res pages.</summary>
    public bool EnableProgressiveThumbnails { get; set; }

    /// <summary>Maximum pixel dimension for progressive downsampled thumbnails (default 256).</summary>
    public int ThumbnailMaxDimension { get; set; } = 256;

    /// <summary>Optional custom progressive thumbnail loader hook invoked before full page renders.</summary>
    public Func<int, PixelSize, CancellationToken, ValueTask<PageImage?>>? ThumbnailLoader { get; set; }

    /// <summary>True when one or more pages failed to render.</summary>
    public bool HasError => _failedPages.Count > 0;

    /// <summary>Number of pages currently in a failed state.</summary>
    public int FailedPageCount => _failedPages.Count;

    /// <summary>Most recent render failure message, if any.</summary>
    public string? LastErrorMessage => _lastErrorMessage;

    /// <summary>Returns true when <paramref name="pageIndex"/> is currently in a failed state.</summary>
    public bool IsPageFailed(int pageIndex) => _failedPages.ContainsKey(pageIndex);

    /// <summary>True while any visible page is still waiting for its first bitmap.</summary>
    public bool IsLoading => _isLoading;

    /// <summary>Total bytes of owned bitmaps currently cached.</summary>
    public long CachedBytes => _bytes;

    /// <summary>Total number of cached bitmap entries.</summary>
    public int CachedCount => _cache.Count;

    /// <summary>Number of in-flight render requests.</summary>
    public int RunningCount => _running.Count;

    /// <summary>Number of queued render requests.</summary>
    public int QueuedCount => _queue.Count;

    /// <summary>Total completed renders for diagnostics/testing.</summary>
    public int CompletedRenderCount { get; private set; }

    /// <summary>Byte budget for owned bitmaps in the LRU cache.</summary>
    public long Budget
    {
        get => _budget;
        set
        {
            _budget = Math.Max(0L, value);
            Trim();
        }
    }

    /// <summary>Computes the full target pixel size for a page at the given zoom and DPI scale.</summary>
    public static PixelSize FullSize(Size page, double zoom, double scale) => new(
        Math.Max(1, (int)Math.Round(page.Width * zoom * scale)),
        Math.Max(1, (int)Math.Round(page.Height * zoom * scale)));

    /// <summary>Caps a full pixel size to <see cref="MaxBasePixels"/> preserving aspect ratio.</summary>
    public static PixelSize CapSize(PixelSize full)
    {
        double pixels = (double)full.Width * full.Height;
        if (pixels <= MaxBasePixels)
        {
            return full;
        }
        double k = Math.Sqrt(MaxBasePixels / pixels);
        return new PixelSize(Math.Max(1, (int)(full.Width * k)), Math.Max(1, (int)(full.Height * k)));
    }

    /// <summary>Replaces the active page source, cancelling and evicting all prior state.</summary>
    public void SetSource(IPageSource? source)
    {
        _source = source;
        Reset();
    }

    /// <summary>Cancels all running/queued requests and clears all cached bitmaps.</summary>
    public void Reset()
    {
        _generation++;
        CancelSettleTimer();
        _zoomSettling = false;
        _scrollSettling = false;
        _hasView = false;
        _queue.Clear();
        CancelRunning(static _ => true);

        foreach (var entry in _cache.Values)
        {
            ScheduleDispose(entry);
        }
        _cache.Clear();
        _lru.Clear();
        _bytes = 0L;
        _finishedEmpty.Clear();
        bool hadFailure = _failedPages.Count > 0;
        _failedKeys.Clear();
        _failedPages.Clear();
        _lastErrorMessage = null;
        foreach (var state in _pages.Values)
        {
            state.Bases.Clear();
            state.Thumbnail = null;
            state.Detail = null;
            state.BestBase = null;
            state.BestDetail = null;
        }
        FlushDisposals();
        SetLoading(false);
        if (hadFailure)
        {
            FailureChanged?.Invoke();
        }
    }

    /// <summary>Clears failed page markers and re-queues failed visible pages.</summary>
    public void RetryFailed()
    {
        if (_failedKeys.Count == 0 && _failedPages.Count == 0)
        {
            Refresh();
            return;
        }
        foreach (var key in _failedKeys)
        {
            _finishedEmpty.Remove(key);
        }
        _failedKeys.Clear();
        _failedPages.Clear();
        _lastErrorMessage = null;
        FailureChanged?.Invoke();
        Refresh();
    }

    /// <summary>Updates the visible viewport state and schedules/cancels page renders accordingly.</summary>
    public void Update(in PageViewState view)
    {
        bool zoomMoved = _hasView && (Math.Abs(view.Zoom - _view.Zoom) > 1e-6 || Math.Abs(view.Scale - _view.Scale) > 1e-6);
        bool scrolled = _hasView && view.Viewport != _view.Viewport;
        _view = view;
        _hasView = true;

        if (zoomMoved && SettleDelay > TimeSpan.Zero && ScheduleOnce is not null)
        {
            _zoomSettling = true;
            RestartSettle();
        }
        else if (scrolled && NeedsDetail() && SettleDelay > TimeSpan.Zero && ScheduleOnce is not null)
        {
            _scrollSettling = true;
            RestartSettle();
        }

        Refresh();
    }

    /// <summary>Immediately completes any pending zoom/scroll settle delay.</summary>
    public void SettleNow()
    {
        CancelSettleTimer();
        if (!_zoomSettling && !_scrollSettling)
        {
            return;
        }
        _zoomSettling = false;
        _scrollSettling = false;
        Refresh();
    }

    /// <summary>Returns the best cached base and detail bitmaps for <paramref name="page"/> (zero allocation).</summary>
    public void GetBitmaps(int page, out PageBitmapEntry? baseEntry, out PageBitmapEntry? detail)
    {
        if (_pages.TryGetValue(page, out var state))
        {
            baseEntry = state.BestBase;
            detail = state.BestDetail;
        }
        else
        {
            baseEntry = null;
            detail = null;
        }
    }

    /// <summary>Returns the best cached base, detail, and progressive thumbnail bitmaps for <paramref name="page"/>.</summary>
    public void GetBitmaps(int page, out PageBitmapEntry? baseEntry, out PageBitmapEntry? detail, out PageBitmapEntry? thumbnail)
    {
        if (_pages.TryGetValue(page, out var state))
        {
            baseEntry = state.BestBase;
            detail = state.BestDetail;
            thumbnail = state.Thumbnail;
        }
        else
        {
            baseEntry = null;
            detail = null;
            thumbnail = null;
        }
    }

    /// <summary>Computes a downsampled thumbnail size preserving aspect ratio within <paramref name="maxDim"/>.</summary>
    public static PixelSize FitMaxDimension(PixelSize full, int maxDim)
    {
        int cap = Math.Max(16, maxDim);
        int largest = Math.Max(full.Width, full.Height);
        if (largest <= cap)
        {
            return full;
        }
        double scale = cap / (double)largest;
        return new PixelSize(
            Math.Max(1, (int)Math.Round(full.Width * scale)),
            Math.Max(1, (int)Math.Round(full.Height * scale)));
    }

    /// <summary>Gets or queues an auxiliary bitmap (e.g. thumbnail) sharing the same LRU cache and budget.</summary>
    public Bitmap? GetAuxiliaryBitmap(int page, PixelSize size)
    {
        var key = new CacheKey(page, size, null);
        if (_cache.TryGetValue(key, out var entry))
        {
            Touch(entry);
            return entry.Bitmap;
        }
        if (_source is null || page < 0 || page >= _source.PageCount || _finishedEmpty.Contains(key) || IsScheduled(key))
        {
            return null;
        }
        _queue.Add(new Request { Key = key, IsAuxiliary = true, Rank = AuxiliaryRank, Generation = _generation });
        Pump();
        return null;
    }

    /// <summary>Peeks an auxiliary bitmap from cache without queuing work (safe inside a paint pass).</summary>
    public Bitmap? PeekAuxiliaryBitmap(int page, PixelSize size)
    {
        if (_cache.TryGetValue(new CacheKey(page, size, null), out var entry))
        {
            Touch(entry);
            return entry.Bitmap;
        }
        return null;
    }

    /// <summary>Cancels a queued auxiliary request that has not started yet.</summary>
    public void DropQueuedAuxiliary(int page, PixelSize size)
    {
        var key = new CacheKey(page, size, null);
        _queue.RemoveAll(r => r.IsAuxiliary && r.Key == key);
    }

    /// <summary>Cancels all queued and running auxiliary requests.</summary>
    public void CancelAuxiliary()
    {
        _queue.RemoveAll(static r => r.IsAuxiliary);
        CancelRunning(static r => r.IsAuxiliary);
    }

    private void CancelRunning(Func<Request, bool> predicate)
    {
        if (_running.Count == 0)
        {
            return;
        }
        var snapshot = _running.ToArray();
        for (int i = 0; i < snapshot.Length; i++)
        {
            if (predicate(snapshot[i]))
            {
                snapshot[i].Cancellation?.Cancel();
            }
        }
    }

    private void Refresh()
    {
        if (_source is null || !_hasView)
        {
            return;
        }
        CollectWanted();
        _queue.RemoveAll(r => !r.IsAuxiliary && !_wanted.Contains(r.Key));
        CancelRunning(r => !r.IsAuxiliary && !_wanted.Contains(r.Key));
        for (int page = _view.First; page <= _view.Last; page++)
        {
            ChooseBest(page);
        }
        Pump();
        Trim();
        FlushDisposals();
        UpdateLoading();
    }

    private void CollectWanted()
    {
        _wanted.Clear();
        if (_zoomSettling || _layout.PageCount == 0 || _view.Last < _view.First)
        {
            return;
        }

        int first = Math.Max(0, _view.First - 1);
        int last = Math.Min(_layout.PageCount - 1, _view.Last + 1);

        long keptBytes = 0L;
        for (int page = _view.First; page <= _view.Last; page++)
        {
            var cappedVis = CapSize(FullSize(_layout.GetPageSize(page), _view.Zoom, _view.Scale));
            keptBytes += (long)cappedVis.Width * cappedVis.Height * 4L;
        }

        for (int page = first; page <= last; page++)
        {
            bool visible = page >= _view.First && page <= _view.Last;
            var full = FullSize(_layout.GetPageSize(page), _view.Zoom, _view.Scale);
            var capped = CapSize(full);
            if (!visible)
            {
                long bytes = (long)capped.Width * capped.Height * 4L;
                if (keptBytes + bytes > _budget)
                {
                    continue;
                }
                keptBytes += bytes;
            }

            var key = new CacheKey(page, capped, null);
            bool useThumbs = (EnableProgressiveThumbnails || ThumbnailLoader is not null) && !_cache.ContainsKey(key);
            if (visible && useThumbs)
            {
                var thumbSize = FitMaxDimension(capped, ThumbnailMaxDimension);
                if (thumbSize != capped)
                {
                    var thumbKey = new CacheKey(page, thumbSize, null, IsThumbnail: true);
                    Want(thumbKey, Rank(page) - 1000.0);
                }
            }
            Want(key, Rank(page));

            if (visible && capped != full && !_scrollSettling && _cache.ContainsKey(key) && !BaseCovers(key, full))
            {
                WantDetail(page, full);
            }
        }
    }

    private void Want(CacheKey key, double rank)
    {
        if (_cache.TryGetValue(key, out var entry))
        {
            Touch(entry);
            return;
        }
        if (_finishedEmpty.Contains(key))
        {
            return;
        }
        _wanted.Add(key);
        for (int i = 0; i < _queue.Count; i++)
        {
            if (_queue[i].Key == key)
            {
                _queue[i].Rank = rank;
                return;
            }
        }
        for (int i = 0; i < _running.Count; i++)
        {
            if (_running[i].Key == key)
            {
                return;
            }
        }
        _queue.Add(new Request { Key = key, IsAuxiliary = false, Rank = rank, Generation = _generation });
    }

    private void WantDetail(int page, PixelSize full)
    {
        if (ViewportRegion(page, full, RegionMargin) is not { } region || ViewportRegion(page, full, 0.0) is not { } needed)
        {
            return;
        }
        if (_pages.TryGetValue(page, out var state))
        {
            if (state.Detail is { Region: { } held } detail && detail.TargetSize == full && held.Contains(needed))
            {
                Touch(detail);
                return;
            }
            if (state.Running is { Key.Region: { } running } current && current.Key.Size == full && running.Contains(needed))
            {
                _wanted.Add(current.Key);
                return;
            }
        }
        Want(new CacheKey(page, full, region), DetailRank + Rank(page));
    }

    private bool BaseCovers(CacheKey key, PixelSize full) =>
        _cache.TryGetValue(key, out var entry)
        && entry.Bitmap.Width >= full.Width - 1
        && entry.Bitmap.Height >= full.Height - 1;

    private PagePixelRect? ViewportRegion(int page, PixelSize full, double margin)
    {
        var rect = _layout.GetPageRect(page, _view.Viewport.Size);
        float interLeft = MathF.Max(rect.X, _view.Viewport.X);
        float interTop = MathF.Max(rect.Y, _view.Viewport.Y);
        float interRight = MathF.Min(rect.Right, _view.Viewport.Right);
        float interBottom = MathF.Min(rect.Bottom, _view.Viewport.Bottom);
        float interW = interRight - interLeft;
        float interH = interBottom - interTop;
        if (interW <= 0f || interH <= 0f || rect.Width <= 0f || rect.Height <= 0f)
        {
            return null;
        }

        double kx = full.Width / (double)rect.Width;
        double ky = full.Height / (double)rect.Height;
        double left = (interLeft - rect.X - interW * margin) * kx;
        double top = (interTop - rect.Y - interH * margin) * ky;
        double right = (interRight - rect.X + interW * margin) * kx;
        double bottom = (interBottom - rect.Y + interH * margin) * ky;

        int x0 = margin > 0.0 ? (int)Math.Floor(left / RegionGrid) * RegionGrid : (int)Math.Floor(left);
        int y0 = margin > 0.0 ? (int)Math.Floor(top / RegionGrid) * RegionGrid : (int)Math.Floor(top);
        int x1 = margin > 0.0 ? (int)Math.Ceiling(right / RegionGrid) * RegionGrid : (int)Math.Ceiling(right);
        int y1 = margin > 0.0 ? (int)Math.Ceiling(bottom / RegionGrid) * RegionGrid : (int)Math.Ceiling(bottom);

        x0 = Math.Clamp(x0, 0, full.Width);
        y0 = Math.Clamp(y0, 0, full.Height);
        x1 = Math.Clamp(x1, x0, full.Width);
        y1 = Math.Clamp(y1, y0, full.Height);
        return x1 > x0 && y1 > y0 ? new PagePixelRect(x0, y0, x1 - x0, y1 - y0) : null;
    }

    private double Rank(int page)
    {
        if (_layout.Mode == PageLayoutMode.Single)
        {
            return Math.Abs(page - _layout.SingleIndex);
        }
        var rect = _layout.GetPageRect(page, _view.Viewport.Size);
        double pageCenterY = rect.Y + rect.Height * 0.5;
        double viewCenterY = _view.Viewport.Y + _view.Viewport.Height * 0.5;
        return Math.Abs(pageCenterY - viewCenterY);
    }

    private bool NeedsDetail()
    {
        for (int page = _view.First; page <= _view.Last; page++)
        {
            var full = FullSize(_layout.GetPageSize(page), _view.Zoom, _view.Scale);
            if ((long)full.Width * full.Height > MaxBasePixels)
            {
                return true;
            }
        }
        return false;
    }

    private bool IsScheduled(CacheKey key)
    {
        for (int i = 0; i < _queue.Count; i++)
        {
            if (_queue[i].Key == key) return true;
        }
        for (int i = 0; i < _running.Count; i++)
        {
            if (_running[i].Key == key) return true;
        }
        return false;
    }

    private void Pump()
    {
        if (_pumping || _source is null)
        {
            return;
        }
        _pumping = true;
        try
        {
            while (_running.Count < MaxRunning)
            {
                Request? next = null;
                for (int i = 0; i < _queue.Count; i++)
                {
                    var candidate = _queue[i];
                    if ((next is null || candidate.Rank < next.Rank) && !IsPageBusy(candidate.Key.Page))
                    {
                        next = candidate;
                    }
                }
                if (next is null)
                {
                    break;
                }
                _queue.Remove(next);
                Start(next);
            }
        }
        finally
        {
            _pumping = false;
        }
    }

    private bool IsPageBusy(int page) => _pages.TryGetValue(page, out var state) && state.Running is not null;

    private PageState StateOf(int page)
    {
        if (!_pages.TryGetValue(page, out var state))
        {
            state = new PageState();
            _pages[page] = state;
        }
        return state;
    }

    private void Start(Request request)
    {
        request.Cancellation = new CancellationTokenSource();
        StateOf(request.Key.Page).Running = request;
        _running.Add(request);

        var source = _source!;
        var token = request.Cancellation.Token;
        var renderReq = new PageRenderRequest(request.Key.Page, request.Key.Size, request.Key.Region);

        ValueTask<PageImage?> vt;
        try
        {
            if (request.Key.IsThumbnail && ThumbnailLoader is { } thumbLoader)
            {
                vt = thumbLoader(request.Key.Page, request.Key.Size, token);
            }
            else
            {
                vt = source.RenderAsync(renderReq, token);
            }
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested && request.Generation == _generation && ex is not OperationCanceledException)
            {
                RecordFailure(request.Key, ex.Message);
            }
            Finish(request, null, failed: true, cancelled: token.IsCancellationRequested || ex is OperationCanceledException);
            return;
        }

        if (vt.IsCompletedSuccessfully)
        {
            Finish(request, vt.Result, failed: false, cancelled: token.IsCancellationRequested);
            return;
        }

        _ = AwaitRenderAsync(request, vt, token);
    }

    private async Task AwaitRenderAsync(Request request, ValueTask<PageImage?> vt, CancellationToken token)
    {
        PageImage? image = null;
        bool failed = false;
        string? error = null;
        bool canceled = false;
        try
        {
            image = await vt.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            canceled = true;
        }
        catch (Exception ex)
        {
            failed = true;
            error = ex.Message;
        }

        void Complete()
        {
            bool effCancel = canceled || token.IsCancellationRequested;
            if (failed && !effCancel && request.Generation == _generation)
            {
                RecordFailure(request.Key, error ?? "Failed to render page.");
            }
            Finish(request, image, failed, effCancel);
        }

        if (PostToUi is { } post)
        {
            post(Complete);
        }
        else
        {
            Complete();
        }
    }

    private void RecordFailure(CacheKey key, string message)
    {
        _finishedEmpty.Add(key);
        if (key.IsThumbnail)
        {
            return;
        }
        _failedKeys.Add(key);
        bool isNew = !_failedPages.ContainsKey(key.Page);
        _failedPages[key.Page] = string.IsNullOrWhiteSpace(message) ? "Failed to render page." : message;
        _lastErrorMessage = _failedPages[key.Page];
        if (isNew)
        {
            FailureChanged?.Invoke();
        }
    }

    private void Finish(Request request, PageImage? image, bool failed, bool cancelled)
    {
        _running.Remove(request);
        var state = StateOf(request.Key.Page);
        if (ReferenceEquals(state.Running, request))
        {
            state.Running = null;
        }
        request.Cancellation = null;

        bool current = request.Generation == _generation;
        if (!current || cancelled)
        {
            if (image is { OwnsBitmap: true })
            {
                _toDispose.Add(image.Bitmap);
            }
        }
        else if (!failed)
        {
            CompletedRenderCount++;
            if (image is null)
            {
                _finishedEmpty.Add(request.Key);
            }
            else
            {
                Store(request, image);
            }
        }

        if (current && request.IsAuxiliary && !cancelled)
        {
            AuxiliaryReady?.Invoke(request.Key.Page, request.Key.Size);
        }

        Pump();
        if (current)
        {
            ChooseBest(request.Key.Page);
            Refresh();
            Trim();
            FlushDisposals();
            Changed?.Invoke();
        }
    }

    private void Store(Request request, PageImage image)
    {
        var state = StateOf(request.Key.Page);
        var entry = new PageBitmapEntry(request.Key.Page, request.Key.Size, request.Key.Region, image.Bitmap, image.OwnsBitmap);
        if (_cache.TryGetValue(request.Key, out var replaced))
        {
            Remove(replaced);
        }
        _cache[request.Key] = entry;
        entry.Node = _lru.AddFirst(entry);
        _bytes += entry.Bytes;

        if (request.Key.IsThumbnail)
        {
            if (state.Thumbnail is { } oldThumb)
            {
                Remove(oldThumb);
            }
            state.Thumbnail = entry;
        }
        else if (request.Key.Region is null)
        {
            state.Bases.Add(entry);
            if (_failedPages.Remove(request.Key.Page))
            {
                _failedKeys.Remove(request.Key);
                if (_failedPages.Count == 0) _lastErrorMessage = null;
                FailureChanged?.Invoke();
            }
        }
        else
        {
            if (state.Detail is { } old)
            {
                Remove(old);
            }
            state.Detail = entry;
        }
    }

    private void ChooseBest(int page)
    {
        if (!_pages.TryGetValue(page, out var state))
        {
            return;
        }
        var full = FullSize(_layout.GetPageSize(page), _view.Zoom, _view.Scale);
        var capped = CapSize(full);
        PageBitmapEntry? best = null;

        for (int i = 0; i < state.Bases.Count; i++)
        {
            var entry = state.Bases[i];
            if (entry.TargetSize == capped)
            {
                best = entry;
                break;
            }
            if (best is null || (long)entry.Bitmap.Width * entry.Bitmap.Height > (long)best.Bitmap.Width * best.Bitmap.Height)
            {
                best = entry;
            }
        }

        var nextDetail = capped != full ? state.Detail : null;
        bool detailChanged = !ReferenceEquals(state.BestDetail, nextDetail);
        bool baseChanged = !ReferenceEquals(state.BestBase, best);
        state.BestBase = best;
        state.BestDetail = nextDetail;

        if (baseChanged || detailChanged)
        {
            Changed?.Invoke();
        }
    }

    private void Touch(PageBitmapEntry entry)
    {
        if (entry.Node is { } node && !ReferenceEquals(_lru.First, node))
        {
            _lru.Remove(node);
            _lru.AddFirst(node);
        }
    }

    private void Trim()
    {
        var node = _lru.Last;
        while (_bytes > _budget && node is not null)
        {
            var prev = node.Previous;
            if (!IsDrawn(node.Value))
            {
                Remove(node.Value);
            }
            node = prev;
        }
    }

    private bool IsDrawn(PageBitmapEntry entry)
    {
        if (!_hasView || entry.Page < _view.First || entry.Page > _view.Last || !_pages.TryGetValue(entry.Page, out var state))
        {
            return false;
        }
        return ReferenceEquals(state.BestBase, entry)
            || ReferenceEquals(state.BestDetail, entry)
            || (state.BestBase is null && ReferenceEquals(state.Thumbnail, entry));
    }

    private void Remove(PageBitmapEntry entry)
    {
        bool removed = _cache.Remove(new CacheKey(entry.Page, entry.TargetSize, entry.Region, IsThumbnail: false));
        if (!removed)
        {
            _cache.Remove(new CacheKey(entry.Page, entry.TargetSize, entry.Region, IsThumbnail: true));
        }
        if (entry.Node is { } node)
        {
            _lru.Remove(node);
            entry.Node = null;
        }
        _bytes -= entry.Bytes;

        if (_pages.TryGetValue(entry.Page, out var state))
        {
            state.Bases.Remove(entry);
            if (ReferenceEquals(state.Thumbnail, entry))
            {
                state.Thumbnail = null;
            }
            if (ReferenceEquals(state.Detail, entry))
            {
                state.Detail = null;
            }
            if (ReferenceEquals(state.BestDetail, entry))
            {
                state.BestDetail = null;
            }
            if (ReferenceEquals(state.BestBase, entry))
            {
                state.BestBase = null;
                ChooseBest(entry.Page);
            }
        }
        ScheduleDispose(entry);
    }

    private void ScheduleDispose(PageBitmapEntry entry)
    {
        if (entry.OwnsBitmap)
        {
            _toDispose.Add(entry.Bitmap);
        }
    }

    private void FlushDisposals()
    {
        if (_toDispose.Count == 0)
        {
            return;
        }
        for (int i = 0; i < _toDispose.Count; i++)
        {
            if (!_toDispose[i].IsDisposed)
            {
                _toDispose[i].Dispose();
            }
        }
        _toDispose.Clear();
    }

    private void RestartSettle()
    {
        CancelSettleTimer();
        if (ScheduleOnce is { } schedule)
        {
            _settleTimerHandle = schedule(SettleDelay, SettleNow);
        }
    }

    private void CancelSettleTimer()
    {
        _settleTimerHandle?.Dispose();
        _settleTimerHandle = null;
    }

    private void UpdateLoading()
    {
        bool loading = false;
        if (_source is not null && _hasView)
        {
            for (int page = _view.First; page <= _view.Last && !loading; page++)
            {
                if (_pages.TryGetValue(page, out var state) && (state.BestBase is not null || state.BestDetail is not null))
                {
                    continue;
                }
                var key = new CacheKey(page, CapSize(FullSize(_layout.GetPageSize(page), _view.Zoom, _view.Scale)), null);
                loading = !_finishedEmpty.Contains(key);
            }
        }
        SetLoading(loading);
    }

    private void SetLoading(bool value)
    {
        if (_isLoading != value)
        {
            _isLoading = value;
            LoadingChanged?.Invoke();
        }
    }
}
