using System;
using AwAUI;

namespace AwA.Arc;

/// <summary>A point on a page that stays anchored under a viewport point across zoom or resize.</summary>
public readonly record struct PageAnchor(Point ViewportPoint, int PageIndex, Point PointInPage);

/// <summary>
/// Pure O(log n) page geometry engine for <see cref="PageViewer"/> (1:1 port of <c>TKCode.Arc/Media/PageViewer/PageLayoutEngine.cs</c>
/// extended with <see cref="PageLayoutMode.TwoPage"/> two-page spreads and 0°/90°/180°/270° page rotation).
/// </summary>
public sealed class PageLayoutEngine
{
    /// <summary>Standard zoom steps for ZoomIn / ZoomOut and the zoom preset menu.</summary>
    public static readonly double[] ZoomSteps = [0.1, 0.25, 0.5, 0.75, 1.0, 1.25, 1.5, 2.0, 3.0, 4.0, 6.0, 8.0];

    private const double StepEpsilon = 1e-3;

    private double[] _rawWidths = Array.Empty<double>();
    private double[] _rawHeights = Array.Empty<double>();
    private double[] _widths = Array.Empty<double>();
    private double[] _heights = Array.Empty<double>();
    private double[] _cumulative = [0.0];
    private double[] _spreadRowHeights = Array.Empty<double>();
    private double[] _spreadCumulative = [0.0];
    private double _maxWidth;
    private double _maxHeight;
    private double _maxSpreadWidth;
    private int _rotationDegrees;

    /// <summary>Total number of pages.</summary>
    public int PageCount => _widths.Length;

    /// <summary>Current zoom factor (content DIPs per page DIP).</summary>
    public double Zoom { get; set; } = 1.0;

    /// <summary>Gap between adjacent pages (and between spread pairs) in DIPs; does not scale with zoom.</summary>
    public double Spacing { get; set; } = PageViewerTokens.PageSpacing;

    /// <summary>Canvas padding around the pages in DIPs.</summary>
    public double Padding { get; set; } = PageViewerTokens.CanvasPadding;

    /// <summary>Current page layout mode.</summary>
    public PageLayoutMode Mode { get; set; } = PageLayoutMode.Single;

    /// <summary>Active page index used in <see cref="PageLayoutMode.Single"/>.</summary>
    public int SingleIndex { get; set; }

    /// <summary>Current discrete rotation in degrees (0, 90, 180, or 270).</summary>
    public int RotationDegrees
    {
        get => _rotationDegrees;
        set
        {
            int normalized = PageRotationHelper.Normalize(value);
            if (normalized == _rotationDegrees)
            {
                return;
            }
            bool oldSwapped = PageRotationHelper.IsQuarterTurn(_rotationDegrees);
            bool newSwapped = PageRotationHelper.IsQuarterTurn(normalized);
            _rotationDegrees = normalized;
            if (oldSwapped != newSwapped)
            {
                RebuildDerivedMetrics();
            }
        }
    }

    /// <summary>Loads page sizes in O(n) once per document or size change.</summary>
    public void SetPages(int count, Func<int, Size> pageSize)
    {
        ArgumentNullException.ThrowIfNull(pageSize);
        if (count <= 0)
        {
            _rawWidths = Array.Empty<double>();
            _rawHeights = Array.Empty<double>();
            _widths = Array.Empty<double>();
            _heights = Array.Empty<double>();
            _cumulative = [0.0];
            _spreadRowHeights = Array.Empty<double>();
            _spreadCumulative = [0.0];
            _maxWidth = 0.0;
            _maxHeight = 0.0;
            _maxSpreadWidth = 0.0;
            return;
        }

        var rawW = new double[count];
        var rawH = new double[count];
        for (int i = 0; i < count; i++)
        {
            var s = pageSize(i);
            rawW[i] = Math.Max(1.0, s.Width);
            rawH[i] = Math.Max(1.0, s.Height);
        }

        _rawWidths = rawW;
        _rawHeights = rawH;
        RebuildDerivedMetrics();
    }

    /// <summary>Effective (rotation-applied) page size in page DIPs.</summary>
    public Size GetPageSize(int index)
    {
        if ((uint)index >= (uint)_widths.Length)
        {
            return new Size(420f, 560f);
        }
        return new Size((float)_widths[index], (float)_heights[index]);
    }

    /// <summary>Unrotated raw page size in page DIPs.</summary>
    public Size GetRawPageSize(int index)
    {
        if ((uint)index >= (uint)_rawWidths.Length)
        {
            return new Size(420f, 560f);
        }
        return new Size((float)_rawWidths[index], (float)_rawHeights[index]);
    }

    /// <summary>Total virtual content size including canvas padding.</summary>
    public Size ContentSize
    {
        get
        {
            if (PageCount == 0)
            {
                return default;
            }
            if (Mode == PageLayoutMode.Single)
            {
                int idx = ClampIndex(SingleIndex);
                return new Size(
                    (float)(_widths[idx] * Zoom + 2.0 * Padding),
                    (float)(_heights[idx] * Zoom + 2.0 * Padding));
            }
            if (Mode == PageLayoutMode.TwoPage)
            {
                int rowCount = _spreadRowHeights.Length;
                double totalW = _maxSpreadWidth * Zoom + (PageCount > 1 ? Spacing : 0.0) + 2.0 * Padding;
                double totalH = _spreadCumulative[rowCount] * Zoom + Math.Max(0, rowCount - 1) * Spacing + 2.0 * Padding;
                return new Size((float)totalW, (float)totalH);
            }
            return new Size(
                (float)(_maxWidth * Zoom + 2.0 * Padding),
                (float)(_cumulative[PageCount] * Zoom + (PageCount - 1) * Spacing + 2.0 * Padding));
        }
    }

    /// <summary>
    /// Computes the content-space rectangle for page <paramref name="index"/> (horizontally centered,
    /// vertically centered when content is shorter than the viewport).
    /// </summary>
    public Rect GetPageRect(int index, Size viewport)
    {
        if (PageCount == 0)
        {
            return default;
        }
        index = ClampIndex(index);
        var content = ContentSize;
        double width = _widths[index] * Zoom;
        double height = _heights[index] * Zoom;
        double origin = Origin(viewport.Height, content.Height);

        if (Mode == PageLayoutMode.Single)
        {
            double x = (Math.Max(viewport.Width, content.Width) - width) / 2.0;
            return new Rect((float)x, (float)origin, (float)width, (float)height);
        }

        if (Mode == PageLayoutMode.TwoPage)
        {
            int row = index >> 1;
            int leftIdx = row << 1;
            int rightIdx = leftIdx + 1;
            double rowTop = SpreadRowTop(row, origin);
            double rowHeight = _spreadRowHeights[row] * Zoom;
            double leftW = _widths[leftIdx] * Zoom;
            double rowTotalW = rightIdx < PageCount
                ? leftW + Spacing + _widths[rightIdx] * Zoom
                : leftW;
            double rowLeft = (Math.Max(viewport.Width, content.Width) - rowTotalW) / 2.0;
            double x = (index == leftIdx) ? rowLeft : rowLeft + leftW + Spacing;
            double y = rowTop + (rowHeight - height) / 2.0;
            return new Rect((float)x, (float)y, (float)width, (float)height);
        }

        double colX = (Math.Max(viewport.Width, content.Width) - width) / 2.0;
        return new Rect((float)colX, (float)PageTop(index, origin), (float)width, (float)height);
    }

    /// <summary>
    /// Returns the inclusive range of pages intersecting the vertical band <c>[top, bottom]</c>.
    /// Returns <c>(0, -1)</c> when empty. Runs in O(log n).
    /// </summary>
    public (int First, int Last) GetVisibleRange(double top, double bottom, double viewportHeight)
    {
        if (PageCount == 0)
        {
            return (0, -1);
        }
        if (Mode == PageLayoutMode.Single)
        {
            int idx = ClampIndex(SingleIndex);
            return (idx, idx);
        }

        double origin = Origin(viewportHeight, ContentSize.Height);

        if (Mode == PageLayoutMode.TwoPage)
        {
            int rowCount = _spreadRowHeights.Length;
            int firstRow = FirstSpreadRowEndingAfter(top, origin, 0.0);
            if (firstRow >= rowCount)
            {
                return (0, -1);
            }
            int low = firstRow;
            int high = rowCount - 1;
            int lastRow = firstRow - 1;
            while (low <= high)
            {
                int mid = low + ((high - low) >> 1);
                if (SpreadRowTop(mid, origin) < bottom)
                {
                    lastRow = mid;
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }
            if (lastRow < firstRow)
            {
                return (0, -1);
            }
            int firstPage = firstRow << 1;
            int lastPage = Math.Min(PageCount - 1, (lastRow << 1) + 1);
            return (firstPage, lastPage);
        }

        int first = FirstPageEndingAfter(top, origin, 0.0);
        int lo = first;
        int hi = PageCount - 1;
        int last = first - 1;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (PageTop(mid, origin) < bottom)
            {
                last = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return (first, last);
    }

    /// <summary>Returns the page index at content vertical coordinate <paramref name="y"/> in O(log n).</summary>
    public int PageIndexAt(double y, double viewportHeight)
    {
        if (PageCount == 0)
        {
            return 0;
        }
        if (Mode == PageLayoutMode.Single)
        {
            return ClampIndex(SingleIndex);
        }
        double origin = Origin(viewportHeight, ContentSize.Height);
        if (Mode == PageLayoutMode.TwoPage)
        {
            int rowCount = _spreadRowHeights.Length;
            int row = Math.Min(rowCount - 1, FirstSpreadRowEndingAfter(y, origin, Spacing / 2.0));
            return Math.Min(PageCount - 1, row << 1);
        }
        return Math.Min(PageCount - 1, FirstPageEndingAfter(y, origin, Spacing / 2.0));
    }

    /// <summary>Hit-tests a content-space point against visible pages in O(log n).</summary>
    public bool HitTest(Point content, Size viewport, out int pageIndex, out Point pointInPage)
    {
        pageIndex = -1;
        pointInPage = default;
        if (PageCount == 0 || Zoom <= 0.0)
        {
            return false;
        }

        int candidate = PageIndexAt(content.Y, viewport.Height);
        if (TryHitPage(candidate, content, viewport, out pointInPage))
        {
            pageIndex = candidate;
            return true;
        }

        // In TwoPage mode, check the right-hand sibling page on the same spread row
        if (Mode == PageLayoutMode.TwoPage && candidate + 1 < PageCount)
        {
            if (TryHitPage(candidate + 1, content, viewport, out pointInPage))
            {
                pageIndex = candidate + 1;
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns the nearest page to a content point and the point in its page DIPs.</summary>
    public (int PageIndex, Point PointInPage) Locate(Point content, Size viewport)
    {
        int index = PageIndexAt(content.Y, viewport.Height);
        if (PageCount == 0 || Zoom <= 0.0)
        {
            return (index, default);
        }
        if (Mode == PageLayoutMode.TwoPage && index + 1 < PageCount)
        {
            var leftRect = GetPageRect(index, viewport);
            var rightRect = GetPageRect(index + 1, viewport);
            if (Math.Abs(content.X - (rightRect.X + rightRect.Width / 2f)) < Math.Abs(content.X - (leftRect.X + leftRect.Width / 2f)))
            {
                index++;
            }
        }
        var rect = GetPageRect(index, viewport);
        return (index, new Point((float)((content.X - rect.X) / Zoom), (float)((content.Y - rect.Y) / Zoom)));
    }

    /// <summary>Converts a point in page DIPs to content coordinates.</summary>
    public Point ToContent(int pageIndex, Point pointInPage, Size viewport)
    {
        if (PageCount == 0)
        {
            return default;
        }
        var rect = GetPageRect(ClampIndex(pageIndex), viewport);
        return new Point((float)(rect.X + pointInPage.X * Zoom), (float)(rect.Y + pointInPage.Y * Zoom));
    }

    /// <summary>Computes the zoom factor requested by <paramref name="mode"/> for <paramref name="viewport"/>.</summary>
    public double? GetFitZoom(PageFitMode mode, Size viewport)
    {
        if (mode == PageFitMode.None || PageCount == 0)
        {
            return null;
        }
        int index = ClampIndex(SingleIndex);
        double pageWidth;
        double pageHeight;
        double extraHorizontalGap = 0.0;

        if (Mode == PageLayoutMode.Single)
        {
            pageWidth = _widths[index];
            pageHeight = _heights[index];
        }
        else if (Mode == PageLayoutMode.TwoPage)
        {
            pageWidth = _maxSpreadWidth;
            pageHeight = _maxHeight;
            extraHorizontalGap = PageCount > 1 ? Spacing : 0.0;
        }
        else
        {
            pageWidth = _maxWidth;
            pageHeight = _maxHeight;
        }

        double availableWidth = viewport.Width - 2.0 * Padding - extraHorizontalGap;
        double availableHeight = viewport.Height - 2.0 * Padding;
        if (pageWidth <= 0.0 || pageHeight <= 0.0 || availableWidth <= 0.0 || availableHeight <= 0.0)
        {
            return null;
        }

        return mode switch
        {
            PageFitMode.Width => availableWidth / pageWidth,
            PageFitMode.Height => availableHeight / pageHeight,
            _ => Math.Min(availableWidth / pageWidth, availableHeight / pageHeight),
        };
    }

    /// <summary>First zoom step strictly above <paramref name="zoom"/>, or the last step.</summary>
    public static double NextZoomStep(double zoom)
    {
        for (int i = 0; i < ZoomSteps.Length; i++)
        {
            if (ZoomSteps[i] > zoom + StepEpsilon)
            {
                return ZoomSteps[i];
            }
        }
        return ZoomSteps[^1];
    }

    /// <summary>First zoom step strictly below <paramref name="zoom"/>, or the first step.</summary>
    public static double PreviousZoomStep(double zoom)
    {
        for (int i = ZoomSteps.Length - 1; i >= 0; i--)
        {
            if (ZoomSteps[i] < zoom - StepEpsilon)
            {
                return ZoomSteps[i];
            }
        }
        return ZoomSteps[0];
    }

    private void RebuildDerivedMetrics()
    {
        int count = _rawWidths.Length;
        if (count == 0)
        {
            return;
        }

        bool swapped = PageRotationHelper.IsQuarterTurn(_rotationDegrees);
        var widths = new double[count];
        var heights = new double[count];
        var cumulative = new double[count + 1];
        double maxW = 0.0;
        double maxH = 0.0;

        for (int i = 0; i < count; i++)
        {
            double w = swapped ? _rawHeights[i] : _rawWidths[i];
            double h = swapped ? _rawWidths[i] : _rawHeights[i];
            widths[i] = w;
            heights[i] = h;
            cumulative[i + 1] = cumulative[i] + h;
            if (w > maxW) maxW = w;
            if (h > maxH) maxH = h;
        }

        int rowCount = (count + 1) >> 1;
        var spreadHeights = new double[rowCount];
        var spreadCum = new double[rowCount + 1];
        double maxSpreadW = 0.0;

        for (int r = 0; r < rowCount; r++)
        {
            int left = r << 1;
            int right = left + 1;
            double rowW = right < count ? widths[left] + widths[right] : widths[left];
            double rowH = right < count ? Math.Max(heights[left], heights[right]) : heights[left];
            spreadHeights[r] = rowH;
            spreadCum[r + 1] = spreadCum[r] + rowH;
            if (rowW > maxSpreadW) maxSpreadW = rowW;
        }

        _widths = widths;
        _heights = heights;
        _cumulative = cumulative;
        _spreadRowHeights = spreadHeights;
        _spreadCumulative = spreadCum;
        _maxWidth = maxW;
        _maxHeight = maxH;
        _maxSpreadWidth = maxSpreadW;
    }

    private bool TryHitPage(int index, Point content, Size viewport, out Point pointInPage)
    {
        var rect = GetPageRect(index, viewport);
        if (content.X >= rect.X && content.X <= rect.Right && content.Y >= rect.Y && content.Y <= rect.Bottom)
        {
            pointInPage = new Point((float)((content.X - rect.X) / Zoom), (float)((content.Y - rect.Y) / Zoom));
            return true;
        }
        pointInPage = default;
        return false;
    }

    private int ClampIndex(int index) => Math.Clamp(index, 0, Math.Max(0, PageCount - 1));

    private double Origin(double viewportHeight, double contentHeight)
        => Padding + Math.Max(0.0, (viewportHeight - contentHeight) / 2.0);

    private double PageTop(int index, double origin)
        => origin + _cumulative[index] * Zoom + index * Spacing;

    private double PageBottom(int index, double origin)
        => origin + _cumulative[index + 1] * Zoom + index * Spacing;

    private double SpreadRowTop(int row, double origin)
        => origin + _spreadCumulative[row] * Zoom + row * Spacing;

    private double SpreadRowBottom(int row, double origin)
        => origin + _spreadCumulative[row + 1] * Zoom + row * Spacing;

    private int FirstPageEndingAfter(double y, double origin, double slack)
    {
        int low = 0;
        int high = PageCount;
        while (low < high)
        {
            int mid = low + ((high - low) >> 1);
            if (PageBottom(mid, origin) + slack > y)
            {
                high = mid;
            }
            else
            {
                low = mid + 1;
            }
        }
        return low;
    }

    private int FirstSpreadRowEndingAfter(double y, double origin, double slack)
    {
        int low = 0;
        int high = _spreadRowHeights.Length;
        while (low < high)
        {
            int mid = low + ((high - low) >> 1);
            if (SpreadRowBottom(mid, origin) + slack > y)
            {
                high = mid;
            }
            else
            {
                low = mid + 1;
            }
        }
        return low;
    }
}
