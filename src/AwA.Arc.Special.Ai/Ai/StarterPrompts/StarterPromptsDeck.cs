using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The pure logic behind <see cref="StarterPrompts"/>: which tabs show, which starters each tab holds and which of them are
/// on screen, and what a shuffle brings next. A tab starts on its first page in the given order; a shuffle moves to the
/// next unseen page of a shuffled order, and when the pool runs out it reshuffles with the cards on screen placed last, so
/// a shuffle always shows something new while the pool holds more than one page.
/// 1:1 port of <c>TKCode.Arc.StarterPromptsDeck</c>.
/// </summary>
internal sealed class StarterPromptsDeck
{
    /// <summary>The id of the All tab.</summary>
    public const string AllId = "all";

    private readonly Random _random;
    private readonly Dictionary<string, Pool> _pools = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<StarterPrompt> _prompts = [];
    private IReadOnlyList<StarterPromptCategory> _categories = [];
    private readonly List<StarterPromptCategory> _tabs = [];

    public StarterPromptsDeck(int? seed = null)
    {
        _random = seed is { } s ? new Random(s) : new Random();
    }

    /// <summary>The tabs after All, in order: the categories that hold at least one starter.</summary>
    public IReadOnlyList<StarterPromptCategory> Tabs => _tabs;

    /// <summary>Replaces the starters and the categories; every tab goes back to its first page.</summary>
    public void Reset(IReadOnlyList<StarterPrompt> prompts, IReadOnlyList<StarterPromptCategory> categories)
    {
        _prompts = prompts ?? [];
        _categories = categories ?? [];
        _pools.Clear();
        _tabs.Clear();

        for (int i = 0; i < _categories.Count; i++)
        {
            var cat = _categories[i];
            if (string.Equals(cat.Id, AllId, StringComparison.OrdinalIgnoreCase)) continue;
            bool hasPrompt = false;
            for (int j = 0; j < _prompts.Count; j++)
            {
                if (string.Equals(_prompts[j].Category, cat.Id, StringComparison.OrdinalIgnoreCase))
                {
                    hasPrompt = true;
                    break;
                }
            }
            if (hasPrompt)
            {
                _tabs.Add(cat);
            }
        }
    }

    /// <summary>Whether <paramref name="id"/> is a tab on screen (All always is).</summary>
    public bool HasTab(string? id)
    {
        if (string.Equals(id, AllId, StringComparison.OrdinalIgnoreCase)) return true;
        if (string.IsNullOrEmpty(id)) return false;
        for (int i = 0; i < _tabs.Count; i++)
        {
            if (string.Equals(_tabs[i].Id, id, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    /// <summary>The category a starter belongs to, or null when no tab holds it.</summary>
    public StarterPromptCategory? CategoryOf(StarterPrompt prompt)
    {
        for (int i = 0; i < _categories.Count; i++)
        {
            if (string.Equals(_categories[i].Id, prompt.Category, StringComparison.OrdinalIgnoreCase))
            {
                return _categories[i];
            }
        }
        return null;
    }

    /// <summary>
    /// The starters of a tab in their first order. All interleaves the categories (one of each in turn) so its first page
    /// shows the range; starters in no category follow.
    /// </summary>
    public IReadOnlyList<StarterPrompt> PoolOf(string tab) => GetPool(tab).Items;

    /// <summary>The starters on screen for a tab: up to <paramref name="count"/> of them.</summary>
    public IReadOnlyList<StarterPrompt> Page(string tab, int count)
    {
        var pool = GetPool(tab);
        int take = Math.Min(Math.Max(0, count), pool.Order.Count);
        var page = new List<StarterPrompt>(take);
        for (int i = 0; i < take; i++)
        {
            page.Add(pool.Order[(pool.Cursor + i) % pool.Order.Count]);
        }
        return page;
    }

    /// <summary>Whether a shuffle of the tab can bring a card that is not on screen.</summary>
    public bool CanShuffle(string tab, int count) => GetPool(tab).Items.Count > Math.Max(0, count);

    /// <summary>Moves the tab to its next page and returns it. Does nothing when <see cref="CanShuffle"/> is false.</summary>
    public IReadOnlyList<StarterPrompt> Shuffle(string tab, int count)
    {
        var pool = GetPool(tab);
        if (!CanShuffle(tab, count))
        {
            return Page(tab, count);
        }

        if (!pool.Shuffled || pool.Cursor + 2 * count > pool.Order.Count)
        {
            // A fresh order: the unseen starters first in random order, the ones on screen last.
            var currentPage = Page(tab, count);
            var onScreen = new HashSet<StarterPrompt>(currentPage);
            var rest = new List<StarterPrompt>(pool.Items.Count);
            for (int i = 0; i < pool.Items.Count; i++)
            {
                if (!onScreen.Contains(pool.Items[i]))
                {
                    rest.Add(pool.Items[i]);
                }
            }
            Mix(rest);

            var shown = new List<StarterPrompt>(onScreen);
            Mix(shown);

            var nextOrder = new List<StarterPrompt>(rest.Count + shown.Count);
            nextOrder.AddRange(rest);
            nextOrder.AddRange(shown);

            pool.Order = nextOrder;
            pool.Cursor = 0;
            pool.Shuffled = true;
        }
        else
        {
            pool.Cursor += count;
        }

        return Page(tab, count);
    }

    private void Mix(List<StarterPrompt> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private Pool GetPool(string tab)
    {
        string key = string.IsNullOrEmpty(tab) ? AllId : tab;
        if (_pools.TryGetValue(key, out var pool))
        {
            return pool;
        }

        List<StarterPrompt> items;
        if (string.Equals(key, AllId, StringComparison.OrdinalIgnoreCase))
        {
            items = Interleave();
        }
        else
        {
            items = new List<StarterPrompt>(_prompts.Count);
            for (int i = 0; i < _prompts.Count; i++)
            {
                if (string.Equals(_prompts[i].Category, key, StringComparison.OrdinalIgnoreCase))
                {
                    items.Add(_prompts[i]);
                }
            }
        }

        pool = new Pool(items);
        _pools[key] = pool;
        return pool;
    }

    private List<StarterPrompt> Interleave()
    {
        var queues = new List<Queue<StarterPrompt>>(_tabs.Count);
        for (int i = 0; i < _tabs.Count; i++)
        {
            var q = new Queue<StarterPrompt>();
            string tabId = _tabs[i].Id;
            for (int j = 0; j < _prompts.Count; j++)
            {
                if (string.Equals(_prompts[j].Category, tabId, StringComparison.OrdinalIgnoreCase))
                {
                    q.Enqueue(_prompts[j]);
                }
            }
            queues.Add(q);
        }

        var result = new List<StarterPrompt>(_prompts.Count);
        bool any = true;
        while (any)
        {
            any = false;
            for (int i = 0; i < queues.Count; i++)
            {
                if (queues[i].Count > 0)
                {
                    result.Add(queues[i].Dequeue());
                    any = true;
                }
            }
        }

        var placed = new HashSet<StarterPrompt>(result);
        for (int i = 0; i < _prompts.Count; i++)
        {
            if (!placed.Contains(_prompts[i]))
            {
                result.Add(_prompts[i]);
            }
        }

        return result;
    }

    private sealed class Pool(List<StarterPrompt> items)
    {
        public List<StarterPrompt> Items { get; } = items;
        public List<StarterPrompt> Order { get; set; } = [.. items];
        public int Cursor { get; set; }
        public bool Shuffled { get; set; }
    }
}
