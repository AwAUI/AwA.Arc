using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="RealtimeStream"/>, porting all official
/// <c>ArcGallery/Demos/AdvancedCharts/RealtimeStream/</c> examples (<c>ServiceLatency</c>,
/// <c>QueueDepth</c>, and <c>ControlledPause</c>), plus a multi-series SLA &amp; empty-state showcase,
/// an interactive playground, and full API reference.
/// </summary>
public static partial class RealtimeStreamDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("realtime-stream", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Service latency",
                "Official Arc preview (ServiceLatency): Larkspur checkout API p95 latency scrolling smoothly over a 30-second window, trailing one interval behind the newest reading, easing its Y-axis, popping diamond markers & non-overlapping pill chips for flagged anomalies, and holding still on hover.",
                _ => new ServiceLatencyDemo(),
                """
                using AwA.Arc.AdvancedCharts;

                var points = new ObservableCollection<RealtimeStreamPoint>();
                new RealtimeStream
                {
                    Label = "Larkspur checkout API, p95 latency",
                    Unit = " ms",
                    WindowDuration = TimeSpan.FromSeconds(30),
                    Interval = TimeSpan.FromSeconds(1),
                    Points = points,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Queue depth with fixed scale",
                "Official Arc QueueDepth demo: backed by an ObservableCollection<RealtimeStreamPoint> updating every 500 ms over a 60-second window with fixed Minimum = 0, Maximum = 500, backlog threshold at 420 jobs, and self-trimming collection history.",
                _ => new QueueDepthDemo(),
                """
                using AwA.Arc.AdvancedCharts;

                new RealtimeStream
                {
                    Label = "Thumbnail render queue",
                    Unit = " jobs",
                    Minimum = 0,
                    Maximum = 500,
                    Threshold = 420,
                    ThresholdLabel = "Backlog 420",
                    WindowDuration = TimeSpan.FromSeconds(60),
                    Interval = TimeSpan.FromMilliseconds(500),
                    PlotHeight = 160,
                    Points = queuePoints,
                };
                """),
            new ComponentDemoSection(
                "Controlled pause & hover behavior",
                "Official Arc ControlledPause demo: disables hover-pause (IsPauseOnHover = false) and binds IsPaused two-way to a Switch for incident review, logging every PausedChanged reason (Request, Keyboard) below the chart.",
                _ => new ControlledPauseDemo(),
                """
                using AwA.Arc.AdvancedCharts;

                new Switch
                {
                    Label = "Hold the chart for the incident review",
                    Checked = isPaused,
                    CheckedChanged = v => isPaused = v,
                };

                new RealtimeStream
                {
                    Label = "Greenhouse 3 soil moisture",
                    Unit = "%",
                    IsPauseOnHover = false,
                    IsPaused = isPaused,
                    IsPausedChanged = v => isPaused = v,
                    OnPausedChanged = e => statusLog = e.IsPaused ? $"Held ({e.Reason})." : "Following the feed.",
                    WindowDuration = TimeSpan.FromSeconds(20),
                    Interval = TimeSpan.FromSeconds(1),
                    PlotHeight = 150,
                    Points = moisturePoints,
                };
                """),
            new ComponentDemoSection(
                "Multi-series SLA band & empty state",
                "Compares p95 and p50 latency streams on a shared time axis with a target SLA band and alert threshold, alongside the resting empty state shown before the first reading arrives.",
                _ => new Div
                {
                    Class = "flex w-full flex-col gap-5",
                    Children =
                    [
                        new MultiSeriesSlaDemo(),
                        new RealtimeStream
                        {
                            Label = "EU-West ingest pipeline",
                            Unit = " req/s",
                            PlotHeight = 120,
                            ShowStats = false,
                            UseBuiltInFeed = false,
                            EmptyLabel = "Waiting for data",
                        },
                    ],
                },
                """
                new RealtimeStream
                {
                    Label = "Checkout gateway latency (p95 vs p50)",
                    Unit = " ms",
                    Threshold = 230,
                    ThresholdLabel = "SLA 230 ms",
                    ThresholdBandMin = 60,
                    ThresholdBandMax = 150,
                    Points = p95Points,
                    ExtraSeries = [new RealtimeStreamSeries("p50", "p50 median", p50Points)],
                };
                """),
        ],
        [
            new("Points", "IEnumerable<RealtimeStreamPoint>?", "null", "Readings in ascending time. Watches INotifyCollectionChanged (e.g. ObservableCollection) and appends new items without reloading."),
            new("Append / Clear", "void", "—", "Imperative zero-allocation feed methods: Append(DateTimeOffset, double, string?) and Clear()."),
            new("Label / Unit", "string? / string", "null / \"\"", "Metric title shown above the rolling odometer value and unit suffix for header, axis, and tooltip readouts."),
            new("WindowDuration / Interval", "TimeSpan / TimeSpan", "30s / 1s", "Visible rolling time span and expected sample cadence (the live edge trails the newest reading by Interval)."),
            new("Minimum / Maximum", "double? / double?", "null / null", "Optional fixed Y-axis bounds; null values auto-scale with 10% headroom and smooth exponential easing."),
            new("PlotHeight", "double", "200", "Height of the plot area in logical pixels excluding the 26px time axis."),
            new("IsPaused / IsPausedChanged", "bool / Action<bool>?", "false / null", "Two-way pause hold controlled by the status button, Space/Enter, or external state while incoming readings remain buffered."),
            new("IsPauseOnHover / PauseOnHover", "bool", "true", "Automatically freezes the rolling view while hovering the plot and glides smoothly back to live on leave."),
            new("IsHeld / PausedChanged", "bool / event", "false", "True when held by Request, Pointer, or Keyboard; raises RealtimeStreamPausedChangedEventArgs with the cause."),
            new("SmoothCurve", "bool", "true", "Draws a Fritsch-Carlson monotone cubic spline (zero spike overshoot) or crisp straight polyline with min-max decimation."),
            new("Threshold / ThresholdLabel", "double? / string?", "null / null", "Optional dashed alert reference line with pill label and danger-tinted head beacon on breach."),
            new("ThresholdBandMin / Max", "double? / double?", "null / null", "Optional translucent healthy/target horizontal reference band across the plot."),
            new("ExtraSeries", "IReadOnlyList<RealtimeStreamSeries>?", "null", "Optional secondary streams plotted behind the primary series and included in hover/keyboard tooltips."),
            new("ValueFormatter / TimeFormatter", "Func<...>", "en-US / HH:mm:ss", "Custom value and timestamp formatters for header, axes, and tooltips."),
            new("EmptyLabel / LiveLabel / PausedLabel", "string", "\"Waiting for data\" / \"Live\" / \"Paused\"", "Customizable empty-state and status-button labels."),
            new("ShowStats / Frameless", "bool / bool", "true / false", "Toggles the Current / Average / Peak tabular readout strip and outer card chrome."),
        ],
        Guidance: "Use RealtimeStream for continuously arriving telemetry (latency, queue depth, throughput, sensor streams) where operators need to watch motion at a glance, spot flagged anomalies, and freeze a window on hover or keyboard focus to inspect exact timestamps.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "RealtimeStream",
        [
            new PlaygroundKnob("WindowSeconds", PlaygroundKnobKind.Number, 30.0, Group: "Scale", Min: 10, Max: 60, Step: 5, IsInteger: true),
            new PlaygroundKnob("PlotHeight", PlaygroundKnobKind.Number, 200.0, Group: "Layout", Min: 120, Max: 280, Step: 20, IsInteger: true),
            new PlaygroundKnob("SmoothCurve", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("IsPauseOnHover", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new PlaygroundKnob("ShowThreshold", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
            new PlaygroundKnob("ShowStats", PlaygroundKnobKind.Switch, true, Group: "Layout"),
        ],
        (knobs, _) =>
        {
            int windowSec = knobs.TryGetValue("WindowSeconds", out var ws) ? Convert.ToInt32(ws, CultureInfo.InvariantCulture) : 30;
            double plotH = knobs.TryGetValue("PlotHeight", out var ph) ? Convert.ToDouble(ph, CultureInfo.InvariantCulture) : 200.0;
            bool smooth = !knobs.TryGetValue("SmoothCurve", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            bool pauseOnHover = !knobs.TryGetValue("IsPauseOnHover", out var poh) || Convert.ToBoolean(poh, CultureInfo.InvariantCulture);
            bool showThreshold = knobs.TryGetValue("ShowThreshold", out var st) && Convert.ToBoolean(st, CultureInfo.InvariantCulture);
            bool showStats = !knobs.TryGetValue("ShowStats", out var ss) || Convert.ToBoolean(ss, CultureInfo.InvariantCulture);

            return new ServiceLatencyDemo
            {
                WindowDuration = TimeSpan.FromSeconds(windowSec),
                PlotHeight = plotH,
                SmoothCurve = smooth,
                IsPauseOnHover = pauseOnHover,
                Threshold = showThreshold ? 230.0 : null,
                ThresholdLabel = showThreshold ? "SLA 230 ms" : null,
                ShowStats = showStats,
            };
        },
        knobs =>
        {
            int windowSec = knobs.TryGetValue("WindowSeconds", out var ws) ? Convert.ToInt32(ws, CultureInfo.InvariantCulture) : 30;
            double plotH = knobs.TryGetValue("PlotHeight", out var ph) ? Convert.ToDouble(ph, CultureInfo.InvariantCulture) : 200.0;
            bool smooth = !knobs.TryGetValue("SmoothCurve", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            bool pauseOnHover = !knobs.TryGetValue("IsPauseOnHover", out var poh) || Convert.ToBoolean(poh, CultureInfo.InvariantCulture);
            bool showThreshold = knobs.TryGetValue("ShowThreshold", out var st) && Convert.ToBoolean(st, CultureInfo.InvariantCulture);
            bool showStats = !knobs.TryGetValue("ShowStats", out var ss) || Convert.ToBoolean(ss, CultureInfo.InvariantCulture);

            return string.Create(
                CultureInfo.InvariantCulture,
                $"<RealtimeStream Label=\"Larkspur checkout API, p95 latency\" Unit=\" ms\" WindowDuration=\"0:0:{windowSec}\" PlotHeight=\"{plotH:0}\" SmoothCurve=\"{(smooth ? "true" : "false")}\" IsPauseOnHover=\"{(pauseOnHover ? "true" : "false")}\"{(showThreshold ? " Threshold=\"230\" ThresholdLabel=\"SLA 230 ms\"" : "")} ShowStats=\"{(showStats ? "true" : "false")}\" />");
        },
        knobs =>
        {
            int windowSec = knobs.TryGetValue("WindowSeconds", out var ws) ? Convert.ToInt32(ws, CultureInfo.InvariantCulture) : 30;
            double plotH = knobs.TryGetValue("PlotHeight", out var ph) ? Convert.ToDouble(ph, CultureInfo.InvariantCulture) : 200.0;
            bool smooth = !knobs.TryGetValue("SmoothCurve", out var sm) || Convert.ToBoolean(sm, CultureInfo.InvariantCulture);
            bool pauseOnHover = !knobs.TryGetValue("IsPauseOnHover", out var poh) || Convert.ToBoolean(poh, CultureInfo.InvariantCulture);
            bool showThreshold = knobs.TryGetValue("ShowThreshold", out var st) && Convert.ToBoolean(st, CultureInfo.InvariantCulture);
            bool showStats = !knobs.TryGetValue("ShowStats", out var ss) || Convert.ToBoolean(ss, CultureInfo.InvariantCulture);

            return FormattableString.Invariant(
                $$"""
                new RealtimeStream
                {
                    Label = "Larkspur checkout API, p95 latency",
                    Unit = " ms",
                    WindowDuration = TimeSpan.FromSeconds({{windowSec}}),
                    Interval = TimeSpan.FromSeconds(1),
                    PlotHeight = {{plotH:0}},
                    SmoothCurve = {{(smooth ? "true" : "false")}},
                    IsPauseOnHover = {{(pauseOnHover ? "true" : "false")}},{{(showThreshold ? "\n    Threshold = 230,\n    ThresholdLabel = \"SLA 230 ms\"," : "")}}
                    ShowStats = {{(showStats ? "true" : "false")}},
                };
                """);
        });

    /// <summary>Official ArcGallery ServiceLatency demo: Larkspur checkout API, p95 latency (seed 4817).</summary>
    public sealed partial class ServiceLatencyDemo : Component
    {
        private static readonly string[] s_causes = ["Cache flush", "Retry burst", "Slow replica", "Cold start"];

        private readonly ObservableCollection<RealtimeStreamPoint> _points = new();
        private readonly Random _random = new(4817);
        private double _phase;
        private DateTimeOffset _lastTime;
        private bool _seeded;
        private IDisposable? _timer;

        public TimeSpan WindowDuration { get; set; } = TimeSpan.FromSeconds(30);
        public double PlotHeight { get; set; } = 200.0;
        public bool SmoothCurve { get; set; } = true;
        public bool IsPauseOnHover { get; set; } = true;
        public double? Threshold { get; set; }
        public string? ThresholdLabel { get; set; }
        public bool ShowStats { get; set; } = true;
        public DateTimeOffset? AnchorTime { get; set; }

        private void EnsureSeeded()
        {
            if (_seeded) return;
            _seeded = true;
            var end = AnchorTime ?? RoundToSecond(DateTimeOffset.Now);
            var start = end.AddSeconds(-31);
            for (int i = 0; i < 32; i++)
            {
                _lastTime = start.AddSeconds(i);
                _points.Add(Generate(_lastTime));
            }
        }

        private RealtimeStreamPoint Generate(DateTimeOffset time)
        {
            _phase += 0.18;
            double latency = 142.0 + 26.0 * Math.Sin(_phase) + _random.NextDouble() * 18.0;
            string? anomaly = null;
            if (_random.Next(16) == 0)
            {
                latency += 90.0 + _random.NextDouble() * 70.0;
                anomaly = s_causes[_random.Next(s_causes.Length)];
            }
            return new RealtimeStreamPoint(time, Math.Round(latency), anomaly);
        }

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void EnsureFeedTimer()
        {
            if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
            void Schedule() => _timer = clock.Schedule(TimeSpan.FromSeconds(1), Tick);
            void Tick()
            {
                _timer = null;
                if (!IsMounted) return;
                _lastTime = _lastTime.AddSeconds(1);
                _points.Add(Generate(_lastTime));
                if (_points.Count > 180) _points.RemoveAt(0);
                Schedule();
            }
            Schedule();
        }

        protected override Node Build()
        {
            EnsureSeeded();
            UseEffect(() =>
            {
                EnsureFeedTimer();
                return null;
            });

            return new RealtimeStream
            {
                Label = "Larkspur checkout API, p95 latency",
                Unit = " ms",
                WindowDuration = WindowDuration,
                Interval = TimeSpan.FromSeconds(1),
                PlotHeight = PlotHeight,
                SmoothCurve = SmoothCurve,
                IsPauseOnHover = IsPauseOnHover,
                Threshold = Threshold,
                ThresholdLabel = ThresholdLabel,
                ShowStats = ShowStats,
                Points = _points,
            };
        }
    }

    /// <summary>Official ArcGallery QueueDepth demo: Thumbnail render queue, fixed 0..500 scale (seed 2093).</summary>
    public sealed partial class QueueDepthDemo : Component
    {
        private readonly ObservableCollection<RealtimeStreamPoint> _points = new();
        private readonly Random _random = new(2093);
        private double _depth = 180.0;
        private bool _backlog;
        private DateTimeOffset _lastTime;
        private bool _seeded;
        private IDisposable? _timer;

        public DateTimeOffset? AnchorTime { get; set; }

        private void EnsureSeeded()
        {
            if (_seeded) return;
            _seeded = true;
            var end = AnchorTime ?? RoundToSecond(DateTimeOffset.Now);
            var start = end.AddSeconds(-61);
            for (int i = 0; i < 123; i++)
            {
                _lastTime = start.AddMilliseconds(i * 500);
                _points.Add(Generate(_lastTime));
            }
        }

        private RealtimeStreamPoint Generate(DateTimeOffset time)
        {
            int arrivals = _random.Next(5) == 0 ? _random.Next(30, 110) : _random.Next(0, 22);
            _depth = Math.Clamp(_depth + arrivals - 16, 0, 500);
            bool crossed = _depth >= 420 && !_backlog;
            _backlog = _depth >= 420 || (_backlog && _depth > 300);
            return new RealtimeStreamPoint(time, Math.Round(_depth), crossed ? "Backlog" : null);
        }

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void EnsureFeedTimer()
        {
            if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
            void Schedule() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(500), Tick);
            void Tick()
            {
                _timer = null;
                if (!IsMounted) return;
                _lastTime = _lastTime.AddMilliseconds(500);
                _points.Add(Generate(_lastTime));
                if (_points.Count > 240) _points.RemoveAt(0);
                Schedule();
            }
            Schedule();
        }

        protected override Node Build()
        {
            EnsureSeeded();
            UseEffect(() =>
            {
                EnsureFeedTimer();
                return null;
            });

            return new RealtimeStream
            {
                Label = "Thumbnail render queue",
                Unit = " jobs",
                Minimum = 0,
                Maximum = 500,
                Threshold = 420,
                ThresholdLabel = "Backlog 420",
                WindowDuration = TimeSpan.FromSeconds(60),
                Interval = TimeSpan.FromMilliseconds(500),
                PlotHeight = 160,
                Points = _points,
            };
        }
    }

    /// <summary>Official ArcGallery ControlledPause demo: Greenhouse 3 soil moisture (seed 735).</summary>
    public sealed partial class ControlledPauseDemo : Component
    {
        private readonly State<bool> _held = new(false);
        private readonly State<string> _log = new("Following the feed.");
        private readonly ObservableCollection<RealtimeStreamPoint> _points = new();
        private readonly Random _random = new(735);
        private double _moisture = 41.5;
        private DateTimeOffset _lastTime;
        private bool _seeded;
        private IDisposable? _timer;

        public DateTimeOffset? AnchorTime { get; set; }

        private void EnsureSeeded()
        {
            if (_seeded) return;
            _seeded = true;
            var end = AnchorTime ?? RoundToSecond(DateTimeOffset.Now);
            var start = end.AddSeconds(-20);
            for (int i = 0; i < 20; i++)
            {
                _lastTime = start.AddSeconds(i);
                _points.Add(Generate(_lastTime));
            }
        }

        private RealtimeStreamPoint Generate(DateTimeOffset time)
        {
            _moisture += (_random.NextDouble() - 0.62) * 0.8;
            if (_moisture < 34.0)
            {
                _moisture += 9.0;
            }
            return new RealtimeStreamPoint(time, Math.Round(_moisture, 1));
        }

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void EnsureFeedTimer()
        {
            if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
            void Schedule() => _timer = clock.Schedule(TimeSpan.FromSeconds(1), Tick);
            void Tick()
            {
                _timer = null;
                if (!IsMounted) return;
                _lastTime = _lastTime.AddSeconds(1);
                _points.Add(Generate(_lastTime));
                if (_points.Count > 120) _points.RemoveAt(0);
                Schedule();
            }
            Schedule();
        }

        protected override Node Build()
        {
            EnsureSeeded();
            UseEffect(() =>
            {
                EnsureFeedTimer();
                return null;
            });

            bool held = _held.Value;
            string log = _log.Value;

            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    new Switch
                    {
                        Label = "Hold the chart for the incident review",
                        Checked = held,
                        CheckedChanged = v => _held.Value = v,
                    },
                    new RealtimeStream
                    {
                        Label = "Greenhouse 3 soil moisture",
                        Unit = "%",
                        IsPauseOnHover = false,
                        IsPaused = held,
                        IsPausedChanged = v => _held.Value = v,
                        OnPausedChanged = e => _log.Value = e.IsPaused ? $"Held ({e.Reason})." : "Following the feed.",
                        WindowDuration = TimeSpan.FromSeconds(20),
                        Interval = TimeSpan.FromSeconds(1),
                        PlotHeight = 150,
                        Points = _points,
                    },
                    new UIText(log) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    /// <summary>Multi-series SLA demo comparing p95 vs p50 latency with SLA band and threshold.</summary>
    public sealed partial class MultiSeriesSlaDemo : Component
    {
        private readonly ObservableCollection<RealtimeStreamPoint> _p95 = new();
        private readonly ObservableCollection<RealtimeStreamPoint> _p50 = new();
        private readonly RealtimeStreamSeries[] _extra;
        private readonly Random _random = new(9121);
        private double _phase;
        private DateTimeOffset _lastTime;
        private bool _seeded;
        private IDisposable? _timer;

        public MultiSeriesSlaDemo()
        {
            _extra = [new RealtimeStreamSeries("p50", "p50 median", _p50)];
        }

        public DateTimeOffset? AnchorTime { get; set; }

        private void EnsureSeeded()
        {
            if (_seeded) return;
            _seeded = true;
            var end = AnchorTime ?? RoundToSecond(DateTimeOffset.Now);
            var start = end.AddSeconds(-31);
            for (int i = 0; i < 32; i++)
            {
                _lastTime = start.AddSeconds(i);
                AddPair(_lastTime);
            }
        }

        private void AddPair(DateTimeOffset time)
        {
            _phase += 0.21;
            double p50 = 84.0 + 14.0 * Math.Sin(_phase * 0.8) + _random.NextDouble() * 8.0;
            double p95 = p50 + 58.0 + 18.0 * Math.Cos(_phase) + _random.NextDouble() * 14.0;
            string? anomaly = null;
            if (_random.Next(15) == 0)
            {
                p95 += 88.0 + _random.NextDouble() * 45.0;
                anomaly = "SLA breach";
            }
            _p50.Add(new RealtimeStreamPoint(time, Math.Round(p50)));
            _p95.Add(new RealtimeStreamPoint(time, Math.Round(p95), anomaly));
        }

        protected override void OnUnmount()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void EnsureFeedTimer()
        {
            if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
            void Schedule() => _timer = clock.Schedule(TimeSpan.FromSeconds(1), Tick);
            void Tick()
            {
                _timer = null;
                if (!IsMounted) return;
                _lastTime = _lastTime.AddSeconds(1);
                AddPair(_lastTime);
                if (_p95.Count > 180)
                {
                    _p95.RemoveAt(0);
                    _p50.RemoveAt(0);
                }
                Schedule();
            }
            Schedule();
        }

        protected override Node Build()
        {
            EnsureSeeded();
            UseEffect(() =>
            {
                EnsureFeedTimer();
                return null;
            });

            return new RealtimeStream
            {
                Label = "Checkout gateway latency (p95 vs p50)",
                Unit = " ms",
                Threshold = 230,
                ThresholdLabel = "SLA 230 ms",
                ThresholdBandMin = 60,
                ThresholdBandMax = 150,
                WindowDuration = TimeSpan.FromSeconds(30),
                Interval = TimeSpan.FromSeconds(1),
                PlotHeight = 170,
                Points = _p95,
                ExtraSeries = _extra,
            };
        }
    }

    private static DateTimeOffset RoundToSecond(DateTimeOffset dt)
        => new(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, dt.Second, dt.Offset);
}
