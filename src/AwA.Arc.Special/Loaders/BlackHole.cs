using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Gravitational delete transition matching official Arc <c>BlackHole</c> 1:1.
/// <para>
/// In wrapper mode (when <see cref="Child"/> or <see cref="Children"/> is provided), wraps any arbitrary AwAUI
/// list, grid, or card: <see cref="SwallowAsync"/> captures real live snapshots via <see cref="Element.CaptureSnapshot"/>,
/// pulls the chosen target elements into a black core along a logarithmic spiral (<c>θ = θ0 − k·ln(r / r0)</c>)
/// while the remaining content bends around it under point-mass gravitational lensing (<c>β = θ − θE²/θ</c>),
/// then collapses with a soft shockwave; <see cref="ReleaseAsync"/> plays the exact curves backwards to put items back.
/// Calls queue, and reduced motion fades items over 200 ms instead.
/// </para>
/// <para>
/// When mounted with no <see cref="Child"/>/<see cref="Children"/> (e.g. <c>new BlackHole()</c>), renders the
/// official Arc interactive Mailbox showcase backed by the same real snapshot + pixel-warp engine.
/// </para>
/// </summary>
public sealed partial class BlackHole : Component
{
    /// <summary>The fade used instead of the effect under reduced motion (official Arc: 200 ms).</summary>
    internal static readonly TimeSpan ReducedFade = TimeSpan.FromMilliseconds(200);

    /// <summary>How long a release waits at most for restored items to settle in layout.</summary>
    internal static readonly TimeSpan SettleTimeout = TimeSpan.FromMilliseconds(1500);

    /// <summary>Snapshots are taken at the screen's scaling, capped at 2.</summary>
    internal const double MaxScale = 2.0;

    private static readonly IReadOnlyList<BlackHoleItem> DefaultItems =
    [
        new("m1", "Lena Hart", "Draft for the launch notes", "10:05"),
        new("m2", "Owen Price", "Monthly storage summary", "9:47"),
        new("m3", "Priya Nair", "Sync shifted to Friday", "9:02"),
        new("m4", "Tomas Berg", "Receipt 4471 is available", "Yesterday"),
        new("m5", "Mei Tanaka", "Roadmap review outline", "Yesterday"),
    ];

    private static readonly double[][] DefaultHues =
    [
        [262, 28, 150],
        [160, 340, 10],
        [130, 310],
        [285, 70, 300],
        [48, 215, 230],
    ];

    private readonly Ref<Element> _contentRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly BlackHoleQueue _queue = new();
    private readonly ConditionalWeakTable<Element, StrongBox<string?>> _savedOpacity = new();
    private readonly Dictionary<string, BlackHoleCachedSprite> _spriteByKey = new(StringComparer.Ordinal);
    private readonly ConditionalWeakTable<Element, BlackHoleCachedSprite> _spriteByElement = new();
    private readonly Action<DrawingSurfacePaintContext> _drawStage;

    // Standalone built-in Mailbox state (used only when Child & Children are not supplied)
    private readonly State<HashSet<string>> _selectedIds = new(() => new HashSet<string>(StringComparer.Ordinal) { "m2", "m4" });
    private readonly State<HashSet<string>> _removedIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _releasingIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<int> _lastRemovedCount = new(0);
    private readonly Dictionary<string, Ref<Element>> _rowRefs = new(StringComparer.Ordinal);
    private List<string> _lastBatchIds = new();
    private bool _standaloneBusy;

    // Active pixel-warp stage state (never triggers DOM rebuilds!)
    private Bitmap? _stageBitmap;
    private bool _stageActive;
    private Action? _abort;
    private bool _isRunning;

    public BlackHole()
    {
        _drawStage = DrawStage;
    }

    // ------------------------------------------------------------------ Public API (Official Arc + Backwards-Compat)

    /// <summary>Single arbitrary AwAUI child node to wrap with the black hole stage.</summary>
    public Node? Child { get; set; }

    /// <summary>Multiple arbitrary AwAUI child nodes to wrap with the black hole stage.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Length of a swallow (default 1.3 s, as measured in official Arc); release runs <see cref="ReleaseSpeed"/> times as long.</summary>
    public TimeSpan? Duration { get; set; }

    /// <summary>Length of a swallow in milliseconds when <see cref="Duration"/> is not set (default 1300 ms).</summary>
    public int DurationMs { get; set; } = 1300;

    private TimeSpan EffectiveDuration => Duration ?? TimeSpan.FromMilliseconds(Math.Max(1, DurationMs));

    /// <summary>Length of a release as a fraction of <see cref="Duration"/> (default 0.92: reverse runs slightly faster).</summary>
    public double ReleaseSpeed { get; set; } = 0.92;

    /// <summary>Resting radius of the black core in DIP (default 5.5; grows +40% to 7.7 while eating). The lens scales with it.</summary>
    public float HoleRadius { get; set; } = 5.5f;

    /// <summary>How far the shockwave ring travels after the hole collapses, in DIP (default 90).</summary>
    public double ShockwaveRadius { get; set; } = 90.0;

    /// <summary>Optional per-instance motion level override (e.g. for Reduced Motion demos without changing global theme).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Whether to render frames on a dedicated background worker thread during live playback (default true; synchronous under manual clock).</summary>
    public bool UseWorkerThread { get; set; } = true;

    /// <summary>Invoked when the component mounts so callers can retain a reference to call <see cref="SwallowAsync"/> and <see cref="ReleaseAsync"/>.</summary>
    public Action<BlackHole>? OnReady { get; set; }

    /// <summary>True while a transition (or reduced-motion fade) is running or queued.</summary>
    public bool IsRunning => _isRunning;

    /// <summary>Raised when a queued transition starts.</summary>
    public event EventHandler<BlackHoleTransitionEventArgs>? TransitionStarted;

    /// <summary>Raised when a transition has finished and the content is back in place.</summary>
    public event EventHandler<BlackHoleTransitionEventArgs>? TransitionCompleted;

    // Backwards-compatible standalone Mailbox properties
    public string Title { get; set; } = BlackHoleSamples.Title;
    public IReadOnlyList<BlackHoleItem>? Items { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<IReadOnlyList<BlackHoleItem>>? OnSwallowed { get; set; }
    public Action<IReadOnlyList<BlackHoleItem>>? OnRestored { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // Internal diagnostics / testing hooks
    internal BlackHoleRenderer? Renderer { get; private set; }
    internal BlackHoleFrameWorker? Worker { get; private set; }
    internal double Elapsed { get; private set; }
    internal int StageFrames { get; private set; }
    internal int PendingTransitions => _queue.Pending;
    internal bool StageActive => _stageActive;
    internal Element? ContentHost => _contentRef.Current;
    internal DrawingSurfaceElement? StageSurface => _stageRef.Current as DrawingSurfaceElement;

    private bool IsWrapperMode => Child is not null || Children is { Count: > 0 };

    protected override void OnMount()
    {
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        _abort?.Invoke();
        DisposeStageBitmap();
    }

    // ------------------------------------------------------------------ Public Transition API

    /// <summary>
    /// Pulls <paramref name="targets"/> (elements inside this <see cref="BlackHole"/>) into the hole.
    /// They stay hidden (<c>opacity: 0</c>) afterwards: remove them from your data when the task completes.
    /// </summary>
    public Task SwallowAsync(IReadOnlyList<Element> targets, BlackHoleOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(targets);
        var list = targets.ToArray();
        return _queue.Enqueue(() => RunAsync(BlackHoleDirection.Swallow, () => list, options, preHidden: false));
    }

    /// <summary>
    /// The reverse of <see cref="SwallowAsync"/>. Call it right after the items are back in the content: they are hidden
    /// at once, the black hole waits until they stop moving, then they spiral out into place.
    /// </summary>
    public Task ReleaseAsync(IReadOnlyList<Element> targets, BlackHoleOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(targets);
        var list = targets.ToArray();
        foreach (var target in list)
        {
            HideElement(target);
        }
        return _queue.Enqueue(() => RunAsync(BlackHoleDirection.Release, () => list, options, preHidden: true));
    }

    /// <summary>
    /// Declarative AwAUI helper for <see cref="ReleaseAsync(IReadOnlyList{Element}, BlackHoleOptions?)"/>:
    /// waits for newly re-inserted elements to mount and settle in layout, resolves them via
    /// <paramref name="resolveTargets"/>, and spirals them back out of the black hole.
    /// </summary>
    public Task ReleaseAsync(Func<IReadOnlyList<Element>> resolveTargets, BlackHoleOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(resolveTargets);
        return _queue.Enqueue(() => RunAsync(BlackHoleDirection.Release, resolveTargets, options, preHidden: false));
    }

    // ------------------------------------------------------------------ Transition Orchestration

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private async Task RunAsync(
        BlackHoleDirection direction,
        Func<IReadOnlyList<Element>> resolveTargets,
        BlackHoleOptions? options,
        bool preHidden)
    {
        var host = _contentRef.Current;
        if (host is null || !IsMounted)
        {
            return;
        }

        var level = EffectiveMotionLevel;

        // On declarative Release, wait one frame first if targets have not mounted yet.
        Element[] resolved = ResolveLiveTargets(host, resolveTargets());
        if (direction == BlackHoleDirection.Release && resolved.Length == 0 && Root?.Clock is not null)
        {
            await DelayTickAsync(16);
            host = _contentRef.Current;
            if (host is null || !IsMounted) return;
            resolved = ResolveLiveTargets(host, resolveTargets());
        }

        if (resolved.Length == 0)
        {
            return;
        }

        if (direction == BlackHoleDirection.Release && !preHidden)
        {
            foreach (var target in resolved)
            {
                HideElement(target);
            }
        }

        var args = new BlackHoleTransitionEventArgs(direction, resolved.Length);
        _isRunning = true;
        TransitionStarted?.Invoke(this, args);

        try
        {
            var duration = options?.Duration ?? EffectiveDuration;
            if (duration <= TimeSpan.Zero)
            {
                duration = TimeSpan.FromMilliseconds(1);
            }

            if (direction == BlackHoleDirection.Swallow)
            {
                if (level == ArcMotionLevel.Full && TryPrepare(direction, resolved, options) is { } run)
                {
                    await PlayAsync(run, duration.TotalMilliseconds);
                }
                else if (level == ArcMotionLevel.Reduced)
                {
                    await FadeAsync(resolved, 1.0, 0.0);
                }

                foreach (var target in resolved)
                {
                    HideElement(target);
                }
            }
            else
            {
                if (level != ArcMotionLevel.Off)
                {
                    await SettleAsync(host, resolved);
                }

                // Re-resolve in case layout settled; keep only live descendants
                host = _contentRef.Current;
                if (host is not null && IsMounted)
                {
                    resolved = ResolveLiveTargets(host, resolved);
                    if (resolved.Length > 0)
                    {
                        if (level == ArcMotionLevel.Full)
                        {
                            // If no cached sprites match the current theme, capture them cleanly on 1 tick.
                            if (!AllHaveCachedSprites(resolved, ArcThemeManager.Peek().Appearance == ArcAppearance.Dark))
                            {
                                await CaptureSpritesForReleaseAsync(host, resolved);
                            }

                            if (TryPrepare(direction, resolved, options) is { } run)
                            {
                                await PlayAsync(run, duration.TotalMilliseconds * Math.Max(0.05, ReleaseSpeed));
                            }
                        }
                        else if (level == ArcMotionLevel.Reduced)
                        {
                            await FadeAsync(resolved, 0.0, 1.0);
                        }
                    }
                }

                foreach (var target in resolved)
                {
                    ShowElement(target);
                }
            }
        }
        finally
        {
            _isRunning = _queue.Pending > 1;
            TransitionCompleted?.Invoke(this, args);
        }
    }

    private static Element[] ResolveLiveTargets(Element host, IReadOnlyList<Element> candidates)
    {
        var live = new List<Element>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            var el = candidates[i];
            if (el is not null && IsDescendantOf(el, host))
            {
                live.Add(el);
            }
        }
        return live.ToArray();
    }

    private static bool IsDescendantOf(Element element, Element ancestor)
    {
        var cur = element;
        int guard = 0;
        while (cur is not null && guard++ < 512)
        {
            if (ReferenceEquals(cur, ancestor)) return true;
            cur = cur.Parent;
        }
        return false;
    }

    private void HideElement(Element target)
    {
        if (!_savedOpacity.TryGetValue(target, out _))
        {
            _savedOpacity.Add(target, new StrongBox<string?>(target.GetStyleOverride("opacity")));
        }
        target.SetStyleOverride("opacity", "0");
    }

    private void ShowElement(Element target)
    {
        if (_savedOpacity.TryGetValue(target, out var saved))
        {
            target.SetStyleOverride("opacity", saved.Value);
            _savedOpacity.Remove(target);
        }
        else
        {
            target.SetStyleOverride("opacity", null);
        }
    }

    private bool AllHaveCachedSprites(Element[] targets, bool isDarkMode)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (TryGetCachedSprite(targets[i], isDarkMode) is null)
            {
                return false;
            }
        }
        return true;
    }

    private BlackHoleCachedSprite? TryGetCachedSprite(Element target, bool isDarkMode)
    {
        string? key = target.GetAttribute("data-black-hole-key") ?? target.Id;
        if (!string.IsNullOrEmpty(key)
            && _spriteByKey.TryGetValue(key, out var keyed)
            && keyed.IsDarkMode == isDarkMode)
        {
            return keyed;
        }
        if (_spriteByElement.TryGetValue(target, out var byEl) && byEl.IsDarkMode == isDarkMode)
        {
            return byEl;
        }
        return null;
    }

    private void StoreCachedSprite(Element target, BlackHoleCachedSprite sprite)
    {
        string? key = target.GetAttribute("data-black-hole-key") ?? target.Id;
        if (!string.IsNullOrEmpty(key))
        {
            _spriteByKey[key] = sprite;
        }
        _spriteByElement.AddOrUpdate(target, sprite);
    }

    private async Task CaptureSpritesForReleaseAsync(Element host, Element[] targets)
    {
        if (Root?.Clock is null) return;
        foreach (var target in targets)
        {
            target.SetStyleOverride("opacity", "1");
        }
        await DelayTickAsync(16);
        if (!IsMounted) return;

        var hostRect = host.GetBoundingClientRect();
        if (hostRect.IsFinite && !hostRect.IsEmpty)
        {
            double scale = ResolveCaptureScale();
            using var snap = host.CaptureSnapshot((float)scale);
            if (snap is not null)
            {
                bool redFirst = snap.Format == PixelFormat.Rgba8888;
                bool isDark = ArcThemeManager.Peek().Appearance == ArcAppearance.Dark;
                var temp = new BlackHoleRenderer(snap.Width, snap.Height, scale, redFirst);
                var full = new uint[snap.Width * snap.Height];
                BlackHoleRenderer.ReadBitmap(snap, full, snap.Width, snap.Height);

                foreach (var target in targets)
                {
                    var tr = target.GetBoundingClientRect();
                    if (!tr.IsFinite || tr.IsEmpty) continue;
                    var rel = new Rect(tr.X - hostRect.X, tr.Y - hostRect.Y, tr.Width, tr.Height);
                    float radius = ExtractCornerRadius(target, rel);
                    var sprite = temp.ExtractItemFromFull(full, rel, radius, isDark);
                    StoreCachedSprite(target, sprite);
                }
            }
        }

        foreach (var target in targets)
        {
            target.SetStyleOverride("opacity", "0");
        }
        await DelayTickAsync(16);
    }

    // ------------------------------------------------------------------ Prepare & Pixel Separation

    private sealed record Prepared(BlackHoleRenderer Renderer, BlackHoleDirection Direction);

    private double ResolveCaptureScale()
    {
        double s = (Root?.Pipeline as RenderPipeline)?.Scale ?? 1.0;
        return Math.Clamp(s, 1.0, MaxScale);
    }

    private static float ExtractCornerRadius(Element target, Rect relRect)
    {
        var cs = target.ComputedStyle;
        if (cs is null) return 0f;
        var tl = cs.BorderTopLeftRadius;
        if (tl.IsZero) return 0f;
        return Math.Max(0f, tl.Horizontal.Resolve(relRect.Width));
    }

    private Prepared? TryPrepare(BlackHoleDirection direction, Element[] targets, BlackHoleOptions? options)
    {
        var host = _contentRef.Current;
        if (host is null || _stageRef.Current is not DrawingSurfaceElement)
        {
            return null;
        }

        var hostRect = host.GetBoundingClientRect();
        if (!hostRect.IsFinite || hostRect.Width < 1f || hostRect.Height < 1f)
        {
            return null;
        }

        var rects = new List<Rect>(targets.Length);
        var validTargets = new List<Element>(targets.Length);
        for (int i = 0; i < targets.Length; i++)
        {
            var tr = targets[i].GetBoundingClientRect();
            if (!tr.IsFinite || tr.Width < 1f || tr.Height < 1f) continue;
            var rel = new Rect(tr.X - hostRect.X, tr.Y - hostRect.Y, tr.Width, tr.Height);
            rects.Add(rel);
            validTargets.Add(targets[i]);
        }

        if (rects.Count == 0)
        {
            return null;
        }

        double scale = ResolveCaptureScale();
        using var snapshot = host.CaptureSnapshot((float)scale);
        if (snapshot is null || snapshot.Width < 1 || snapshot.Height < 1)
        {
            return null;
        }

        bool redFirst = snapshot.Format == PixelFormat.Rgba8888;
        var tokens = ArcThemeManager.Tokens;
        bool isDark = tokens.IsDark;
        var renderer = new BlackHoleRenderer(snapshot.Width, snapshot.Height, scale, redFirst);
        var full = new uint[snapshot.Width * snapshot.Height];
        BlackHoleRenderer.ReadBitmap(snapshot, full, snapshot.Width, snapshot.Height);

        if (direction == BlackHoleDirection.Swallow)
        {
            Array.Copy(full, renderer.Rest, full.Length);
            for (int i = 0; i < validTargets.Count; i++)
            {
                var target = validTargets[i];
                var rel = rects[i];
                float cornerRadius = ExtractCornerRadius(target, rel);
                var sprite = renderer.ExtractItemFromFull(full, rel, cornerRadius, isDark);
                StoreCachedSprite(target, sprite);
                renderer.ClearTargetInRest(full, rel, rects, tokens.Surface);
            }
        }
        else
        {
            // During Release, the restored targets are hidden (opacity: 0), so snapshot IS the exact Rest layer!
            Array.Copy(full, renderer.Rest, full.Length);
            for (int i = 0; i < validTargets.Count; i++)
            {
                var target = validTargets[i];
                var rel = rects[i];
                if (TryGetCachedSprite(target, isDark) is { } sprite)
                {
                    renderer.BlitCachedSpriteIntoItems(sprite, rel);
                }
            }
        }

        var center = ResolveOrigin(options, hostRect, rects);
        var look = BlackHoleLook.FromTheme(isDark, HoleRadius, ShockwaveRadius);
        renderer.BuildMesh(rects, center, look);
        return new Prepared(renderer, direction);
    }

    private static Point ResolveOrigin(BlackHoleOptions? options, Rect hostRect, List<Rect> rects)
    {
        if (options?.Origin is { } explicitOrigin)
        {
            return explicitOrigin;
        }

        if (options?.OriginElement is { } originEl)
        {
            var elRect = originEl.GetBoundingClientRect();
            if (elRect.IsFinite && !elRect.IsEmpty)
            {
                return new Point(elRect.Center.X - hostRect.X, elRect.Center.Y - hostRect.Y);
            }
        }

        var union = rects[0];
        for (int i = 1; i < rects.Count; i++)
        {
            union = union.Union(rects[i]);
        }
        return union.Center;
    }

    // ------------------------------------------------------------------ Playback (Zero-DOM-Rebuild)

    private Task PlayAsync(Prepared run, double lengthMs)
    {
        var host = _contentRef.Current;
        var stage = _stageRef.Current as DrawingSurfaceElement;
        var clock = Root?.Clock;
        if (host is null || stage is null || clock is null)
        {
            return Task.CompletedTask;
        }

        var renderer = run.Renderer;
        bool swallow = run.Direction == BlackHoleDirection.Swallow;
        double reference = BlackHoleMath.ReferenceDuration;
        double swallowLength = swallow ? lengthMs : lengthMs / Math.Max(0.05, ReleaseSpeed);
        var done = new TaskCompletionSource();
        IDisposable? timer = null;
        BlackHoleFrameWorker? worker = null;
        string? savedHostOpacity = host.GetStyleOverride("opacity");
        TimeSpan lastTick = clock.Now;
        double lastStep = 1000.0 / 60.0;
        bool useWorker = UseWorkerThread && clock is not ManualUIClock;

        Renderer = renderer;
        Elapsed = 0;

        double TimeAt(double e) => swallow
            ? Math.Min(reference, e / swallowLength * reference)
            : BlackHoleMath.SwallowTimeForRelease(e, swallowLength, ReleaseSpeed) / swallowLength * reference;

        void Finish()
        {
            if (done.Task.IsCompleted) return;
            _abort = null;
            timer?.Dispose();
            timer = null;
            worker?.Dispose();
            Worker = null;
            EndStage();
            host.SetStyleOverride("opacity", savedHostOpacity);
            Renderer = null;
            done.TrySetResult();
        }

        // First frame rendered synchronously so the stage never shows an empty bitmap.
        BeginStage(renderer.Width, renderer.Height, renderer.RedFirst);
        renderer.Render(TimeAt(0));
        PresentStage(renderer, renderer.Output);
        host.SetStyleOverride("opacity", "0");
        _abort = Finish;

        if (useWorker)
        {
            try
            {
                worker = new BlackHoleFrameWorker(renderer);
                Worker = worker;
                worker.Start(TimeAt(lastStep));
            }
            catch (Exception)
            {
                worker = null;
            }
        }

        void ScheduleNext()
        {
            if (done.Task.IsCompleted || !IsMounted)
            {
                Finish();
                return;
            }
            timer = clock.Schedule(TimeSpan.FromMilliseconds(16), OnTick);
        }

        void OnTick()
        {
            timer = null;
            if (done.Task.IsCompleted || !IsMounted)
            {
                Finish();
                return;
            }

            var now = clock.Now;
            double step = (now - lastTick).TotalMilliseconds;
            if (step <= 0) step = 16.0;
            lastTick = now;
            Elapsed += step;

            if (Elapsed >= lengthMs)
            {
                Finish();
                return;
            }

            if (worker is null)
            {
                renderer.Render(TimeAt(Elapsed));
                PresentStage(renderer, renderer.Output);
            }
            else
            {
                if (!worker.Wait())
                {
                    Finish();
                    return;
                }
                lastStep = step > 0 ? step : lastStep;
                var frame = renderer.Output;
                worker.Start(TimeAt(Elapsed + lastStep));
                PresentStage(renderer, frame);
            }

            ScheduleNext();
        }

        ScheduleNext();
        return done.Task;
    }

    private Task FadeAsync(Element[] targets, double from, double to)
    {
        var clock = Root?.Clock;
        if (clock is null)
        {
            return Task.CompletedTask;
        }

        var done = new TaskCompletionSource();
        double elapsed = 0.0;
        TimeSpan lastTick = clock.Now;
        IDisposable? timer = null;

        void Apply(double p)
        {
            double k = Math.Clamp(from + (to - from) * p, 0.0, 1.0);
            string val = k.ToString("0.###", CultureInfo.InvariantCulture);
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i].SetStyleOverride("opacity", val);
            }
        }

        void Finish()
        {
            if (done.Task.IsCompleted) return;
            _abort = null;
            timer?.Dispose();
            timer = null;
            Apply(1.0);
            done.TrySetResult();
        }

        void ScheduleNext()
        {
            if (done.Task.IsCompleted || !IsMounted)
            {
                Finish();
                return;
            }
            timer = clock.Schedule(TimeSpan.FromMilliseconds(16), OnTick);
        }

        void OnTick()
        {
            timer = null;
            if (done.Task.IsCompleted || !IsMounted)
            {
                Finish();
                return;
            }
            var now = clock.Now;
            double step = (now - lastTick).TotalMilliseconds;
            if (step <= 0) step = 16.0;
            lastTick = now;
            elapsed += step;
            if (elapsed >= ReducedFade.TotalMilliseconds)
            {
                Finish();
                return;
            }
            Apply(elapsed / ReducedFade.TotalMilliseconds);
            ScheduleNext();
        }

        Apply(0.0);
        _abort = Finish;
        ScheduleNext();
        return done.Task;
    }

    private Task SettleAsync(Element host, Element[] targets)
    {
        var clock = Root?.Clock;
        if (clock is null)
        {
            return Task.CompletedTask;
        }

        var done = new TaskCompletionSource();
        var last = new Rect[targets.Length];
        double elapsed = 0.0;
        int still = 0;
        int frames = 0;
        TimeSpan lastTick = clock.Now;
        IDisposable? timer = null;

        bool MeasureMoved()
        {
            var hostRect = host.GetBoundingClientRect();
            bool moved = false;
            for (int i = 0; i < targets.Length; i++)
            {
                var tr = targets[i].GetBoundingClientRect();
                var rect = tr.IsFinite ? new Rect(tr.X - hostRect.X, tr.Y - hostRect.Y, tr.Width, tr.Height) : default;
                var prev = last[i];
                if (Math.Abs(rect.X - prev.X) > 0.05f || Math.Abs(rect.Y - prev.Y) > 0.05f ||
                    Math.Abs(rect.Width - prev.Width) > 0.05f || Math.Abs(rect.Height - prev.Height) > 0.05f)
                {
                    moved = true;
                }
                last[i] = rect;
            }
            return moved;
        }

        void Finish()
        {
            if (done.Task.IsCompleted) return;
            _abort = null;
            timer?.Dispose();
            timer = null;
            done.TrySetResult();
        }

        void ScheduleNext()
        {
            if (done.Task.IsCompleted || !IsMounted)
            {
                Finish();
                return;
            }
            timer = clock.Schedule(TimeSpan.FromMilliseconds(16), OnTick);
        }

        void OnTick()
        {
            timer = null;
            if (done.Task.IsCompleted || !IsMounted)
            {
                Finish();
                return;
            }
            var now = clock.Now;
            double step = (now - lastTick).TotalMilliseconds;
            if (step <= 0) step = 16.0;
            lastTick = now;
            elapsed += step;
            frames++;
            still = MeasureMoved() ? 0 : still + 1;
            if ((still >= 2 && frames >= 2) || elapsed >= SettleTimeout.TotalMilliseconds)
            {
                Finish();
                return;
            }
            ScheduleNext();
        }

        MeasureMoved();
        _abort = Finish;
        ScheduleNext();
        return done.Task;
    }

    private Task DelayTickAsync(double ms)
    {
        var clock = Root?.Clock;
        if (clock is null) return Task.CompletedTask;
        var tcs = new TaskCompletionSource();
        clock.Schedule(TimeSpan.FromMilliseconds(ms), () => tcs.TrySetResult());
        return tcs.Task;
    }

    // ------------------------------------------------------------------ Stage Surface Painting

    private void BeginStage(int width, int height, bool redFirst)
    {
        var fmt = redFirst ? PixelFormat.Rgba8888 : PixelFormat.Bgra8888;
        if (_stageBitmap is null || _stageBitmap.IsDisposed || _stageBitmap.Width != width || _stageBitmap.Height != height || _stageBitmap.Format != fmt)
        {
            DisposeStageBitmap();
            _stageBitmap = new Bitmap(new PixelSize(width, height), fmt);
        }
        _stageActive = true;
    }

    private void PresentStage(BlackHoleRenderer renderer, uint[] pixels)
    {
        if (_stageBitmap is null || _stageBitmap.IsDisposed) return;
        renderer.CopyOutputToBitmap(_stageBitmap, pixels);
        StageFrames++;
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void EndStage()
    {
        _stageActive = false;
        DisposeStageBitmap();
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void DisposeStageBitmap()
    {
        if (_stageBitmap is not null)
        {
            _stageBitmap.Dispose();
            _stageBitmap = null;
        }
    }

    private void DrawStage(DrawingSurfacePaintContext ctx)
    {
        if (!_stageActive || _stageBitmap is null || _stageBitmap.IsDisposed)
        {
            return;
        }
        if (ctx.ContentBox.Width <= 0f || ctx.ContentBox.Height <= 0f)
        {
            return;
        }
        ctx.DrawingContext.DrawImage(_stageBitmap, ctx.ContentBox, ImageSampling.Linear, 1f);
    }

    // ------------------------------------------------------------------ Standalone Built-in Mailbox Helpers

    private IReadOnlyList<BlackHoleItem> GetStandaloneItems() => Items is { Count: > 0 } custom ? custom : DefaultItems;

    private Ref<Element> GetRowRef(string id)
    {
        if (!_rowRefs.TryGetValue(id, out var r))
        {
            r = new Ref<Element>();
            _rowRefs[id] = r;
        }
        return r;
    }

    private void ToggleStandaloneItem(string id)
    {
        if (_standaloneBusy || IsRunning) return;
        var next = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        _selectedIds.Value = next;
    }

    private async Task DeleteStandaloneAsync()
    {
        if (_standaloneBusy || IsRunning) return;
        var selected = _selectedIds.Peek();
        var removed = _removedIds.Peek();
        var all = GetStandaloneItems();
        var batch = new List<BlackHoleItem>();
        var targetEls = new List<Element>();
        for (int i = 0; i < all.Count; i++)
        {
            var item = all[i];
            if (removed.Contains(item.Id) || !selected.Contains(item.Id)) continue;
            batch.Add(item);
            if (_rowRefs.TryGetValue(item.Id, out var r) && r.Current is { } el)
            {
                targetEls.Add(el);
            }
        }
        if (batch.Count == 0) return;

        _standaloneBusy = true;
        try
        {
            if (targetEls.Count > 0)
            {
                await SwallowAsync(targetEls);
            }

            var nextRemoved = new HashSet<string>(_removedIds.Peek(), StringComparer.Ordinal);
            var nextSelected = new HashSet<string>(_selectedIds.Peek(), StringComparer.Ordinal);
            _lastBatchIds = new List<string>(batch.Count);
            for (int i = 0; i < batch.Count; i++)
            {
                nextRemoved.Add(batch[i].Id);
                nextSelected.Remove(batch[i].Id);
                _lastBatchIds.Add(batch[i].Id);
            }
            _removedIds.Value = nextRemoved;
            _selectedIds.Value = nextSelected;
            _lastRemovedCount.Value = batch.Count;
            OnSwallowed?.Invoke(batch);
        }
        finally
        {
            _standaloneBusy = false;
        }
    }

    private async Task UndoStandaloneAsync()
    {
        if (_standaloneBusy || IsRunning) return;
        var removed = _removedIds.Peek();
        var batchIds = _lastBatchIds.Count > 0
            ? _lastBatchIds.Where(removed.Contains).ToList()
            : removed.ToList();
        if (batchIds.Count == 0) return;

        var all = GetStandaloneItems();
        var batchItems = all.Where(it => batchIds.Contains(it.Id)).ToList();

        _standaloneBusy = true;
        _lastBatchIds = new List<string>();
        try
        {
            // Restore rows into the DOM hidden (opacity: 0 via _releasingIds) so they never flash before reverse spiral.
            var nextRemoved = new HashSet<string>(removed, StringComparer.Ordinal);
            var nextReleasing = new HashSet<string>(batchIds, StringComparer.Ordinal);
            for (int i = 0; i < batchIds.Count; i++)
            {
                nextRemoved.Remove(batchIds[i]);
            }
            _releasingIds.Value = nextReleasing;
            _removedIds.Value = nextRemoved;
            _lastRemovedCount.Value = nextRemoved.Count;

            await ReleaseAsync(() =>
            {
                var els = new List<Element>(batchIds.Count);
                for (int i = 0; i < batchIds.Count; i++)
                {
                    if (_rowRefs.TryGetValue(batchIds[i], out var r) && r.Current is { } el)
                    {
                        els.Add(el);
                    }
                }
                return els;
            });

            _releasingIds.Value = new HashSet<string>(StringComparer.Ordinal);
            OnRestored?.Invoke(batchItems);
        }
        finally
        {
            _standaloneBusy = false;
        }
    }

    // ------------------------------------------------------------------ Build

    protected override Node Build()
    {
        if (IsWrapperMode)
        {
            return BuildWrapper();
        }
        return BuildStandaloneMailbox();
    }

    private Node BuildWrapper()
    {
        var contentChildren = new NodeList();
        if (Child is not null) contentChildren.Add(Child);
        if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                contentChildren.Add(Children[i]);
            }
        }

        var stage = BuildStageSurface();
        var host = new Div
        {
            Ref = _contentRef,
            Class = "relative w-full",
            Children = contentChildren,
        };
        host.Attributes["data-slot"] = "arc-black-hole-content";

        var root = new Div
        {
            Children = [host, stage],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-black-hole",
            "relative block w-full",
            Class,
            Rest);
    }

    private DrawingSurface BuildStageSurface()
    {
        var stage = new DrawingSurface(_drawStage)
        {
            Ref = _stageRef,
            Style = "position: absolute; inset: 0; width: 100%; height: 100%; pointer-events: none; z-index: 20;",
            Class = "block",
        };
        stage.Attributes["data-slot"] = "arc-black-hole-stage";
        stage.Attributes["aria-hidden"] = "true";
        return stage;
    }

    private Node BuildStandaloneMailbox()
    {
        var all = GetStandaloneItems();
        var selected = _selectedIds.Value;
        var removed = _removedIds.Value;
        var releasing = _releasingIds.Value;
        int removedCount = _lastRemovedCount.Value > 0 ? _lastRemovedCount.Value : removed.Count;

        int selectedPresentCount = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (!removed.Contains(all[i].Id) && selected.Contains(all[i].Id))
            {
                selectedPresentCount++;
            }
        }

        // Header: "Mailbox" + Delete N secondary button
        var deleteBtn = new UIButton
        {
            Disabled = _standaloneBusy || IsRunning || selectedPresentCount == 0,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-2 rounded-control border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted transition-all cursor-pointer",
                selectedPresentCount > 0 ? "opacity-100" : "opacity-0 pointer-events-none"),
            Style = "height: 32px;",
            OnClick = ev => { _ = DeleteStandaloneAsync(); },
            Children =
            [
                ArcSpecialParts.Glyph(ArcIcons.Trash2, "size-4 shrink-0"),
                new UIText(selectedPresentCount > 0 ? BlackHoleSamples.DeleteLabel(selectedPresentCount) : "Delete"),
            ],
        };
        deleteBtn.Attributes["type"] = "button";
        deleteBtn.Attributes["data-slot"] = "arc-black-hole-swallow";

        var header = new Div
        {
            Class = "flex items-center justify-between border-b border-border-subtle",
            Style = "height: 60px; padding: 8px 12px 8px 18px;",
            Children =
            [
                new UIText(Title)
                {
                    Class = "text-foreground font-medium",
                    Style = "font-size: 16px; letter-spacing: -0.16px;",
                },
                deleteBtn,
            ],
        };

        // Rows list wrapped in the real BlackHole stage
        var rows = new NodeList(all.Count);
        for (int i = 0; i < all.Count; i++)
        {
            var item = all[i];
            if (removed.Contains(item.Id)) continue;
            bool isSel = selected.Contains(item.Id);
            bool isRel = releasing.Contains(item.Id);
            string id = item.Id;
            var hues = DefaultHues[i % DefaultHues.Length];

            var row = new UIButton
            {
                Ref = GetRowRef(id),
                Key = id,
                Class = ArcSpecialParts.Cn(
                    "flex w-full items-center gap-3 text-left cursor-pointer transition-colors",
                    isSel ? "bg-surface-muted" : "bg-surface hover:bg-surface-muted"),
                Style = isRel
                    ? "padding: 10px 12px; border-radius: 20px; min-height: 60px; opacity: 0;"
                    : "padding: 10px 12px; border-radius: 20px; min-height: 60px;",
                OnClick = _ => ToggleStandaloneItem(id),
                Children =
                [
                    // Circular selection checkbox (18x18)
                    new Div
                    {
                        Class = ArcSpecialParts.Cn(
                            "flex items-center justify-center shrink-0 rounded-full border",
                            isSel ? "border-foreground bg-foreground text-surface" : "border-border-strong bg-transparent"),
                        Style = "width: 18px; height: 18px;",
                        Children = isSel ? [ArcSpecialParts.Glyph(ArcIcons.Check, "size-3")] : [],
                    },
                    // Official dual-layer HSL gradient avatar (32x32)
                    BuildHslAvatar(hues),
                    // Sender + Subject
                    new Div
                    {
                        Class = "flex flex-col min-w-0 flex-1",
                        Children =
                        [
                            new UIText(item.Title)
                            {
                                Class = "text-foreground font-medium truncate",
                                Style = "font-size: 14px; line-height: 19.6px;",
                            },
                            new UIText(item.Subtitle)
                            {
                                Class = "text-secondary truncate",
                                Style = "font-size: 14px; line-height: 19.6px; margin-top: 1px;",
                            },
                        ],
                    },
                    // Tabular-nums timestamp
                    new Span(item.Meta)
                    {
                        Class = "text-muted shrink-0",
                        Style = "font-size: 12px; line-height: 16.8px; font-variant-numeric: tabular-nums;",
                    },
                ],
            };
            row.Attributes["type"] = "button";
            row.Attributes["data-slot"] = "arc-black-hole-item";
            row.Attributes["data-black-hole-key"] = id;
            rows.Add(row);
        }

        double minListHeight = all.Count * 60.2 + 12.0;
        var listStageHost = new Div
        {
            Class = "relative w-full",
            Style = FormattableString.Invariant($"min-height: {minListHeight:0.#}px;"),
            Children =
            [
                new Div
                {
                    Ref = _contentRef,
                    Class = "relative flex flex-col w-full",
                    Style = FormattableString.Invariant($"padding: 6px; min-height: {minListHeight:0.#}px;"),
                    Children = rows,
                },
                BuildStageSurface(),
            ],
        };

        var card = new Div
        {
            Class = "w-full rounded-surface border border-border bg-surface overflow-hidden",
            Children = [header, listStageHost],
        };

        // Floating Undo pill under the card
        var undoBtn = new UIButton
        {
            Disabled = _standaloneBusy || IsRunning || removed.Count == 0,
            Class = "inline-flex items-center justify-center rounded-pill px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            Style = "height: 30px;",
            OnClick = ev => { _ = UndoStandaloneAsync(); },
            Children = [new UIText(BlackHoleSamples.Undo)],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-black-hole-release";

        var toastPill = new Div
        {
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center gap-1 rounded-pill border border-border bg-surface shadow-resting transition-opacity",
                removed.Count > 0 ? "opacity-100" : "opacity-0 pointer-events-none"),
            Style = "height: 38px; padding: 0 4px 0 14px;",
            Children =
            [
                new UIText(BlackHoleSamples.RemovedLabel(Math.Max(1, removedCount)))
                {
                    Class = "text-secondary",
                    Style = "font-size: 14px;",
                },
                undoBtn,
            ],
        };

        var root = new Div
        {
            Children =
            [
                card,
                new Div
                {
                    Class = "flex items-center justify-center w-full",
                    Style = "height: 40px;",
                    Children = [toastPill],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-black-hole",
            "flex flex-col gap-4 w-full max-w-[480px]",
            Class,
            Rest);
    }

    /// <summary>
    /// Builds the official Arc 32×32 dual-layer HSL gradient avatar (linear base + upper-right radial glow),
    /// matching <c>BlackHoleMailbox.BuildAvatar</c> 1:1.
    /// </summary>
    public static Node BuildHslAvatar(IReadOnlyList<double> hues)
    {
        if (hues.Count == 0) hues = DefaultHues[0];
        string c0 = HslToCss(hues[0], 0.78, 0.62);
        string c1 = HslToCss(hues[1 % hues.Count], 0.78, 0.60);
        string c2 = HslToCss(hues[hues.Count > 2 ? 2 : 0], 0.78, 0.66);

        return new Div
        {
            Class = "relative shrink-0 rounded-full overflow-hidden",
            Style = "width: 32px; height: 32px;",
            Children =
            [
                new Div
                {
                    Class = "absolute inset-0 rounded-full",
                    Style = $"background: linear-gradient(142deg, {c0} 0%, {c1} 100%);",
                },
                new Div
                {
                    Class = "absolute inset-0 rounded-full",
                    Style = $"background: radial-gradient(circle at 72% 30%, {c2} 0%, rgba(255,255,255,0) 68%);",
                },
            ],
        };
    }

    private static string HslToCss(double hDeg, double s, double l)
    {
        double h = ((hDeg % 360.0) + 360.0) % 360.0 / 360.0;
        double q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
        double p = 2.0 * l - q;
        static double Channel(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
            if (t < 0.5) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
            return p;
        }
        int r = (int)Math.Round(Channel(p, q, h + 1.0 / 3.0) * 255.0);
        int g = (int)Math.Round(Channel(p, q, h) * 255.0);
        int b = (int)Math.Round(Channel(p, q, h - 1.0 / 3.0) * 255.0);
        return FormattableString.Invariant($"rgb({r},{g},{b})");
    }
}
