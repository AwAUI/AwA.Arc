using System;
using AwAUI.UI;

namespace AwA.Arc.Motion;

/// <summary>
/// Coalesces continuous animation and streaming ticks across components mounted on the same <see cref="UIRoot"/>.
/// Delegates directly to <see cref="UICoalescedClock"/> in <c>AwAUI.UI</c> so Arc animations and
/// <c>AwAUI.Markdown</c> streams share one synchronized frame hub per root.
/// </summary>
public static class ArcCoalescedClock
{
    /// <summary>Returns the number of currently active stream-load subscribers/pending ticks on <paramref name="root"/>.</summary>
    public static int GetActiveStreamCount(UIRoot? root) =>
        UICoalescedClock.GetActiveStreamCount(root);

    /// <summary>Subscribes a recurring tick callback to <paramref name="root"/>'s coalesced frame hub.</summary>
    public static IDisposable? Subscribe(UIRoot? root, Action callback, bool isStreamLoad = false) =>
        UICoalescedClock.Subscribe(root, callback, isStreamLoad);

    /// <summary>Schedules a one-shot callback to execute on <paramref name="root"/>'s next coalesced frame tick.</summary>
    public static IDisposable? ScheduleOnce(UIRoot? root, Action callback, bool isStreamLoad = false) =>
        UICoalescedClock.ScheduleOnce(root, callback, isStreamLoad);
}
