using AwAUI;
using AwAUI.UI;

namespace StreamMark.AwAUI.Selection;

/// <summary>
/// 拖选到滚动容器边缘时自动滚动，并在滚动后的几何上重新扩展选区。
/// 指针停在边缘时按帧继续滚动；指针抬起后停止。
/// </summary>
internal sealed class SelectionDragAutoScroll
{
    private const float EdgeSize = 28f;
    private const float MinStep = 6f;
    private const float MaxStep = 28f;
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(16);

    private readonly UIRoot _root;
    private readonly Func<ScrollController?> _scroller;
    private readonly Action<Point> _extend;
    private Point _last;
    private IDisposable? _timer;
    private int _generation;
    private bool _active;
    private bool _followUpQueued;

    public SelectionDragAutoScroll(UIRoot root, Func<ScrollController?> scroller, Action<Point> extend)
    {
        _root = root;
        _scroller = scroller;
        _extend = extend;
    }

    public void Update(Point pointer)
    {
        _last = pointer;
        _active = true;
        if (ScrollOnce() || NeedsScroll())
        {
            Schedule();
        }
        else
        {
            StopTimer();
        }
    }

    public void Stop()
    {
        _generation++;
        _active = false;
        _followUpQueued = false;
        StopTimer();
    }

    private void Tick()
    {
        _timer = null;
        if (!_active)
        {
            return;
        }

        _extend(_last);
        if (ScrollOnce() || NeedsScroll())
        {
            Schedule();
        }
    }

    private void Schedule()
    {
        if (!_active)
        {
            return;
        }

        int generation = _generation;
        if (_root.Clock is { } clock)
        {
            if (_timer is not null)
            {
                return;
            }

            _timer = clock.Schedule(Interval, () =>
            {
                if (generation != _generation)
                {
                    return;
                }

                Tick();
            });
            return;
        }

        if (_followUpQueued)
        {
            return;
        }

        _followUpQueued = true;
        _root.RequestAfterLayout(() =>
        {
            _followUpQueued = false;
            if (generation != _generation || !_active)
            {
                return;
            }

            Tick();
        });
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private bool NeedsScroll() => TryDelta(out _, out _, out _);

    private bool ScrollOnce()
    {
        if (!TryDelta(out var scroller, out float dx, out float dy) || scroller is null)
        {
            return false;
        }

        double nextX = scroller.OffsetX + dx;
        double nextY = scroller.OffsetY + dy;
        if (Math.Abs(nextX - scroller.OffsetX) < 0.01 && Math.Abs(nextY - scroller.OffsetY) < 0.01)
        {
            return false;
        }

        scroller.JumpTo(nextX, nextY);
        return true;
    }

    private bool TryDelta(out ScrollController? scroller, out float dx, out float dy)
    {
        scroller = _scroller();
        dx = 0;
        dy = 0;
        if (scroller?.Element is not { } element)
        {
            return false;
        }

        Rect viewport = ViewportOf(element);
        if (viewport.Width <= 0 || viewport.Height <= 0)
        {
            return false;
        }

        dx = EdgeDelta(_last.X, viewport.Left, viewport.Right);
        dy = EdgeDelta(_last.Y, viewport.Top, viewport.Bottom);
        if (dx != 0 && !CanScroll(scroller, dx, horizontal: true))
        {
            dx = 0;
        }

        if (dy != 0 && !CanScroll(scroller, dy, horizontal: false))
        {
            dy = 0;
        }

        return dx != 0 || dy != 0;
    }

    private Rect ViewportOf(Element element)
    {
        if (element.Parent is null)
        {
            var size = _root.ViewportSize;
            return new Rect(0, 0, size.Width, size.Height);
        }

        var rect = element.GetBoundingClientRect();
        return rect.Width > 0 && rect.Height > 0 ? rect : element.BoundingRect;
    }

    private static bool CanScroll(ScrollController controller, float delta, bool horizontal)
    {
        double offset = horizontal ? controller.OffsetX : controller.OffsetY;
        double max = horizontal ? controller.MaxOffset.X : controller.MaxOffset.Y;
        return delta < 0 ? offset > 0.01 : offset < max - 0.01;
    }

    private static float EdgeDelta(float pointer, float start, float end)
    {
        if (end - start <= EdgeSize * 2)
        {
            return 0;
        }

        if (pointer < start + EdgeSize)
        {
            return -Step(start + EdgeSize - pointer);
        }

        if (pointer > end - EdgeSize)
        {
            return Step(pointer - (end - EdgeSize));
        }

        return 0;
    }

    private static float Step(float depth)
    {
        float t = Math.Clamp(depth / EdgeSize, 0f, 2f);
        return MinStep + (MaxStep - MinStep) * Math.Min(t, 1f) + Math.Max(0, t - 1f) * MaxStep;
    }
}
