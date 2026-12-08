namespace StreamMark.AwAUI.Rendering;

/// <summary>文档的流式显示状态：是否仍在流式输出（显示光标）、最近显示的字符何时出现（渐显）。</summary>
public sealed class StreamingState
{
    private readonly Lock _lock = new();
    private readonly Queue<(long End, TimeSpan Time)> _reveals = new();
    private long _revealed;
    private long _trimmed;
    private volatile bool _showCaret = true;

    public StreamingState(TimeSpan fadeDuration) => FadeDuration = fadeDuration;

    public TimeSpan FadeDuration { get; }
    public bool IsActive { get; internal set; }

    public bool ShowCaret
    {
        get => _showCaret;
        init => _showCaret = value;
    }

    public bool FadeEnabled { get; init; } = true;

    internal event Action? CaretVisibilityChanged;

    internal void SetShowCaret(bool value)
    {
        bool changed;
        lock (_lock)
        {
            changed = _showCaret != value;
            _showCaret = value;
        }
        if (changed) CaretVisibilityChanged?.Invoke();
    }

    internal void RecordReveal(int count, TimeSpan now)
    {
        if (count <= 0) return;
        lock (_lock)
        {
            _revealed += count;
            _reveals.Enqueue((_revealed, now));
            while (_reveals.Count > 0 && now - _reveals.Peek().Time > FadeDuration && _reveals.Count > 1)
            {
                _trimmed = _reveals.Dequeue().End;
            }
        }
    }

    internal void Reset()
    {
        lock (_lock)
        {
            _reveals.Clear();
            _revealed = 0;
            _trimmed = 0;
        }
    }

    internal void GetFadingBatches(TimeSpan now, List<(long FromEnd, int Length, TimeSpan Time)> result)
    {
        result.Clear();
        if (!FadeEnabled) return;
        lock (_lock)
        {
            var previousEnd = _trimmed;
            foreach (var (end, time) in _reveals)
            {
                if (now - time < FadeDuration)
                {
                    result.Add((_revealed - previousEnd, (int)(end - previousEnd), time));
                }
                previousEnd = end;
            }
        }
    }

    public (int Count, double OldestOpacity, double NewestOpacity) GetFadingTail(TimeSpan now)
    {
        if (!FadeEnabled) return (0, 1, 1);
        lock (_lock)
        {
            long fadingFrom = -1;
            TimeSpan oldest = default, newest = default;
            var previousEnd = _trimmed;
            foreach (var (end, time) in _reveals)
            {
                if (now - time < FadeDuration)
                {
                    if (fadingFrom < 0)
                    {
                        fadingFrom = previousEnd;
                        oldest = time;
                    }
                    newest = time;
                }
                previousEnd = end;
            }
            if (fadingFrom < 0) return (0, 1, 1);
            var d = FadeDuration.TotalMilliseconds;
            if (d <= 0) return (0, 1, 1);
            return ((int)(_revealed - fadingFrom),
                Math.Clamp((now - oldest).TotalMilliseconds / d, 0, 1),
                Math.Clamp((now - newest).TotalMilliseconds / d, 0, 1));
        }
    }
}
