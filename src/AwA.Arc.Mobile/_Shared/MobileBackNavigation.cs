using System;
using System.Collections.Generic;

namespace AwA.Arc.Mobile;

/// <summary>
/// Priority tier for mobile system back handling: modal overlays intercept before navigation stacks
/// so hardware/gesture back dismisses a dialog, action sheet, drawer, or bottom sheet first.
/// </summary>
public enum MobileBackPriority
{
    Navigation = 0,
    Overlay = 1,
}

/// <summary>
/// Coordinates system back navigation across mobile overlays (<see cref="Dialog"/>, <see cref="Sheet"/>,
/// <see cref="ActionSheet"/>, <see cref="ModalPage"/>, <see cref="SideDrawer"/>) and <see cref="NavigationStack"/>.
/// Higher priority tier runs first (<see cref="MobileBackPriority.Overlay"/> before <see cref="MobileBackPriority.Navigation"/>);
/// within each tier, handlers run in LIFO order (most recently registered first).
/// </summary>
public static class MobileBackNavigation
{
    private static readonly object s_gate = new();
    private static readonly List<Entry> s_entries = new();

    /// <summary>Number of currently registered active back handlers.</summary>
    public static int Count
    {
        get
        {
            lock (s_gate)
            {
                return s_entries.Count;
            }
        }
    }

    /// <summary>
    /// Registers <paramref name="handler"/> in <paramref name="priority"/> tier.
    /// Disposing the returned handle unregisters it cleanly.
    /// </summary>
    public static IDisposable Register(MobileBackPriority priority, Func<bool> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var entry = new Entry(priority, handler);
        lock (s_gate)
        {
            s_entries.Add(entry);
        }
        return entry;
    }

    /// <summary>
    /// Dispatches a system back request, checking <see cref="MobileBackPriority.Overlay"/> LIFO first,
    /// then <see cref="MobileBackPriority.Navigation"/> LIFO. Returns true if any handler handled it.
    /// </summary>
    public static bool DispatchBack()
    {
        Entry[] snapshot;
        lock (s_gate)
        {
            if (s_entries.Count == 0)
            {
                return false;
            }
            snapshot = s_entries.ToArray();
        }

        return TryDispatchTier(snapshot, MobileBackPriority.Overlay)
            || TryDispatchTier(snapshot, MobileBackPriority.Navigation);
    }

    /// <summary>Removes all registered handlers (intended for test cleanup).</summary>
    internal static void Clear()
    {
        lock (s_gate)
        {
            for (int i = 0; i < s_entries.Count; i++)
            {
                s_entries[i].MarkDisposed();
            }
            s_entries.Clear();
        }
    }

    private static bool TryDispatchTier(Entry[] snapshot, MobileBackPriority tier)
    {
        for (int i = snapshot.Length - 1; i >= 0; i--)
        {
            var entry = snapshot[i];
            if (entry.Priority == tier && !entry.Disposed && entry.Handler())
            {
                return true;
            }
        }
        return false;
    }

    private static void Remove(Entry entry)
    {
        lock (s_gate)
        {
            s_entries.Remove(entry);
        }
    }

    private sealed class Entry(MobileBackPriority priority, Func<bool> handler) : IDisposable
    {
        public MobileBackPriority Priority { get; } = priority;
        public Func<bool> Handler { get; } = handler;
        public bool Disposed { get; private set; }

        public void MarkDisposed() => Disposed = true;

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            Disposed = true;
            Remove(this);
        }
    }
}
