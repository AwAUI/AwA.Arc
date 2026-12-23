using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Runs callbacks after every layout pass of a <see cref="UIRoot"/> through one shared
/// <see cref="UIRoot.LayoutCompleted"/> subscription. Components that re-measure after layout (sliding thumbs,
/// indicators) subscribe here instead of each adding its own handler to the root event, which copies the
/// whole handler list on every mount and unmount.
/// </summary>
internal static class ArcLayoutWatch
{
    private static readonly ConditionalWeakTable<UIRoot, Hub> s_hubs = new();

    /// <summary>Calls <paramref name="callback"/> after each layout pass of <paramref name="root"/> until the handle is disposed.</summary>
    public static IDisposable Subscribe(UIRoot root, Action callback)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(callback);
        return s_hubs.GetValue(root, static r => new Hub(r)).Add(callback);
    }

    internal static int GetWatcherCount(UIRoot root)
        => s_hubs.TryGetValue(root, out var hub) ? hub.Count : 0;

    private sealed class Hub
    {
        private readonly UIRoot _root;
        private readonly List<Watcher> _watchers = [];
        private readonly Action<UIRoot> _onLayout;
        private bool _subscribed;
        private bool _dispatching;
        private bool _removedWhileDispatching;

        public Hub(UIRoot root)
        {
            _root = root;
            _onLayout = OnLayout;
        }

        public int Count => _watchers.Count;

        public IDisposable Add(Action callback)
        {
            var watcher = new Watcher(this, callback) { Index = _watchers.Count };
            _watchers.Add(watcher);
            if (!_subscribed)
            {
                _subscribed = true;
                _root.LayoutCompleted += _onLayout;
            }
            return watcher;
        }

        public void Remove(Watcher watcher)
        {
            if (_dispatching)
            {
                _removedWhileDispatching = true;
                return;
            }

            // Order does not matter: move the last watcher into the freed slot
            int last = _watchers.Count - 1;
            if (watcher.Index != last)
            {
                var moved = _watchers[last];
                moved.Index = watcher.Index;
                _watchers[watcher.Index] = moved;
            }
            _watchers.RemoveAt(last);
            Unsubscribe();
        }

        private void OnLayout(UIRoot root)
        {
            _dispatching = true;
            try
            {
                // Watchers added by a callback wait for the next pass
                int count = _watchers.Count;
                for (int i = 0; i < count; i++)
                {
                    _watchers[i].Callback?.Invoke();
                }
            }
            finally
            {
                _dispatching = false;
                if (_removedWhileDispatching)
                {
                    _removedWhileDispatching = false;
                    _watchers.RemoveAll(static w => w.Callback is null);
                    for (int i = 0; i < _watchers.Count; i++) _watchers[i].Index = i;
                    Unsubscribe();
                }
            }
        }

        private void Unsubscribe()
        {
            if (_watchers.Count == 0 && _subscribed)
            {
                _subscribed = false;
                _root.LayoutCompleted -= _onLayout;
            }
        }
    }

    private sealed class Watcher(Hub hub, Action callback) : IDisposable
    {
        public Action? Callback { get; private set; } = callback;
        public int Index { get; set; }

        public void Dispose()
        {
            if (Callback is null)
            {
                return;
            }
            Callback = null;
            hub.Remove(this);
        }
    }
}
