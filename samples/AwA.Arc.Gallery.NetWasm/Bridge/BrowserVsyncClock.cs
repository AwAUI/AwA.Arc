using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices.JavaScript;
using AwAUI.Browser.Interop;
using AwAUI.UI;

namespace AwA.Arc.Gallery.NetWasm.Bridge;

/// <summary>
/// 浏览器 vsync 对齐的 <see cref="UIClock"/>：
/// <list type="bullet">
/// <item>动画帧级回调（<c>delay &lt;= 20ms</c>，例如 <c>MotionValue</c> 与 30+ 个 Arc 动画组件的 16ms 步进）
/// 直接合批到浏览器的下一次 <c>requestAnimationFrame</c> 中执行，彻底消除 <c>setTimeout(16)</c> 与屏幕刷新失步导致的 30fps 抖动，
/// 并在 120Hz 高刷屏上原生跑满 120fps。</item>
/// <item>长延迟定时回调（<c>delay &gt; 20ms</c>）经轻量 JS <c>setTimeout</c> 调度，不创建 .NET 线程池定时器，零额外宏任务跳数。</item>
/// </list>
/// </summary>
internal sealed class BrowserVsyncClock : UIClock, IDisposable
{
    static readonly TimeSpan AnimationFrameThreshold = TimeSpan.FromMilliseconds(20);
    static BrowserVsyncClock? s_active;

    readonly Stopwatch _watch = Stopwatch.StartNew();
    readonly List<RafEntry> _rafPending = new(32);
    readonly List<RafEntry> _rafFiring = new(32);
    readonly Dictionary<int, TimerEntry> _timers = new();
    int _nextTimerId = 1;
    bool _rafScheduled;
    bool _disposed;

    public BrowserVsyncClock()
    {
        s_active = this;
    }

    public override TimeSpan Now => _watch.Elapsed;

    public override IDisposable Schedule(TimeSpan delay, Action callback)
    {
        if (callback is null) throw new ArgumentNullException(nameof(callback));
        if (_disposed) return EmptyDisposable.Instance;

        if (delay <= AnimationFrameThreshold)
        {
            var entry = new RafEntry(callback);
            _rafPending.Add(entry);
            if (!_rafScheduled)
            {
                _rafScheduled = true;
                BrowserInterop.ScheduleClockRaf();
            }
            return entry;
        }

        int id = _nextTimerId++;
        int ms = (int)Math.Ceiling(Math.Min(delay.TotalMilliseconds, int.MaxValue - 1));
        var timer = new TimerEntry(this, id, callback);
        _timers[id] = timer;
        BrowserInterop.ScheduleClockTimer(id, ms);
        return timer;
    }

    internal static void DispatchRaf()
    {
        s_active?.FlushRaf();
    }

    internal static void DispatchTimer(int id)
    {
        s_active?.FireTimer(id);
    }

    void FlushRaf()
    {
        _rafScheduled = false;
        if (_disposed || _rafPending.Count == 0) return;

        _rafFiring.Clear();
        for (int i = 0; i < _rafPending.Count; i++)
            _rafFiring.Add(_rafPending[i]);
        _rafPending.Clear();

        for (int i = 0; i < _rafFiring.Count; i++)
        {
            if (_disposed) break;
            var entry = _rafFiring[i];
            if (entry.Cancelled) continue;
            entry.Callback();
        }
        _rafFiring.Clear();
    }

    void FireTimer(int id)
    {
        if (_disposed) return;
        if (!_timers.Remove(id, out var entry) || entry.Cancelled) return;
        entry.Callback();
    }

    void CancelTimer(int id)
    {
        if (_timers.Remove(id))
        {
            BrowserInterop.CancelClockTimer(id);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (ReferenceEquals(s_active, this)) s_active = null;
        _rafPending.Clear();
        _rafFiring.Clear();
        foreach (int id in _timers.Keys)
            BrowserInterop.CancelClockTimer(id);
        _timers.Clear();
        BrowserInterop.CancelClockRaf();
    }

    sealed class RafEntry : IDisposable
    {
        public readonly Action Callback;
        public bool Cancelled;
        public RafEntry(Action callback) => Callback = callback;
        public void Dispose() => Cancelled = true;
    }

    sealed class TimerEntry : IDisposable
    {
        readonly BrowserVsyncClock _owner;
        readonly int _id;
        public readonly Action Callback;
        public bool Cancelled;

        public TimerEntry(BrowserVsyncClock owner, int id, Action callback)
        {
            _owner = owner;
            _id = id;
            Callback = callback;
        }

        public void Dispose()
        {
            if (Cancelled) return;
            Cancelled = true;
            _owner.CancelTimer(_id);
        }
    }

    sealed class EmptyDisposable : IDisposable
    {
        public static readonly EmptyDisposable Instance = new();
        public void Dispose() { }
    }
}
