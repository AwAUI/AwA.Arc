using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Hardware faceplate type of a unit in a <see cref="ServerRack"/>.
/// </summary>
public enum ServerRackUnitKind
{
    /// <summary>A 1U server with horizontal vent slots or a 2U server with spinning fans behind a hex grille.</summary>
    Server,

    /// <summary>A top-of-rack network switch with 24 RJ45 ports and per-port activity lights.</summary>
    Switch,

    /// <summary>A storage shelf with 12 hot-swap drive bays and per-drive activity lights.</summary>
    Storage,
}

/// <summary>
/// Operational health state of a unit in a <see cref="ServerRack"/>.
/// </summary>
public enum ServerRackUnitStatus
{
    /// <summary>The unit is operating normally.</summary>
    Healthy,

    /// <summary>The unit reports a fault: its health light pulses amber and its lid displays the issue.</summary>
    Error,

    /// <summary>The unit is mid-power-cycle (shutdown, off, lamp test and boot).</summary>
    Restarting,
}

/// <summary>
/// One rack-mounted device in a <see cref="ServerRack"/> (a 1U or 2U server, top-of-rack switch, or storage shelf).
/// Property mutations dynamically notify any mounted <see cref="ServerRack"/> observing this unit.
/// </summary>
public sealed class ServerRackUnit
{
    private string _id = string.Empty;
    private string _name = string.Empty;
    private string? _role;
    private ServerRackUnitKind _kind = ServerRackUnitKind.Server;
    private int _size = 1;
    private double _load = 0.4;
    private double _memory = 0.5;
    private double _network = 2.0;
    private ServerRackUnitStatus _status = ServerRackUnitStatus.Healthy;
    private string? _issue;
    private double _uptimeDays = 30.0;

    internal event Action<ServerRackUnit, string, ServerRackUnitStatus>? PropertyChanged;

    /// <summary>Unique identifier of the unit within the rack. Falls back to <see cref="Name"/> when empty.</summary>
    public string Id
    {
        get => _id;
        set
        {
            string next = value ?? string.Empty;
            if (!string.Equals(_id, next, StringComparison.Ordinal))
            {
                _id = next;
                PropertyChanged?.Invoke(this, nameof(Id), _status);
            }
        }
    }

    /// <summary>Short hostname displayed on the faceplate, such as <c>api-03</c>.</summary>
    public string Name
    {
        get => _name;
        set
        {
            string next = value ?? string.Empty;
            if (!string.Equals(_name, next, StringComparison.Ordinal))
            {
                _name = next;
                PropertyChanged?.Invoke(this, nameof(Name), _status);
            }
        }
    }

    /// <summary>Short description of the unit's job, shown under <see cref="Name"/>.</summary>
    public string? Role
    {
        get => _role;
        set
        {
            if (!string.Equals(_role, value, StringComparison.Ordinal))
            {
                _role = value;
                PropertyChanged?.Invoke(this, nameof(Role), _status);
            }
        }
    }

    /// <summary>Hardware faceplate layout: server, switch or storage shelf. Default <see cref="ServerRackUnitKind.Server"/>.</summary>
    public ServerRackUnitKind Kind
    {
        get => _kind;
        set
        {
            if (_kind != value)
            {
                _kind = value;
                PropertyChanged?.Invoke(this, nameof(Kind), _status);
            }
        }
    }

    /// <summary>Rack height in U: <c>1</c> (1U) or <c>2</c> (2U). Default <c>1</c>.</summary>
    public int Size
    {
        get => _size;
        set
        {
            int next = value == 2 ? 2 : 1;
            if (_size != next)
            {
                _size = next;
                PropertyChanged?.Invoke(this, nameof(Size), _status);
            }
        }
    }

    /// <summary>Typical CPU load from 0 to 1. Default 0.4.</summary>
    public double Load
    {
        get => _load;
        set
        {
            double next = double.IsNaN(value) ? 0.4 : Math.Clamp(value, 0.02, 0.96);
            if (_load != next)
            {
                _load = next;
                PropertyChanged?.Invoke(this, nameof(Load), _status);
            }
        }
    }

    /// <summary>Typical memory utilization from 0 to 1. Default 0.5.</summary>
    public double Memory
    {
        get => _memory;
        set
        {
            double next = double.IsNaN(value) ? 0.5 : Math.Clamp(value, 0.05, 0.95);
            if (_memory != next)
            {
                _memory = next;
                PropertyChanged?.Invoke(this, nameof(Memory), _status);
            }
        }
    }

    /// <summary>Typical network throughput in Gb/s. Default 2.0.</summary>
    public double Network
    {
        get => _network;
        set
        {
            double next = double.IsNaN(value) ? 2.0 : Math.Max(0.05, value);
            if (_network != next)
            {
                _network = next;
                PropertyChanged?.Invoke(this, nameof(Network), _status);
            }
        }
    }

    /// <summary>Current reported status of the unit. Set to <see cref="ServerRackUnitStatus.Error"/> to raise a fault.</summary>
    public ServerRackUnitStatus Status
    {
        get => _status;
        set
        {
            if (_status != value)
            {
                var prev = _status;
                _status = value;
                PropertyChanged?.Invoke(this, nameof(Status), prev);
            }
        }
    }

    /// <summary>Fault summary displayed on the lid when <see cref="Status"/> is <see cref="ServerRackUnitStatus.Error"/>.</summary>
    public string? Issue
    {
        get => _issue;
        set
        {
            if (!string.Equals(_issue, value, StringComparison.Ordinal))
            {
                _issue = value;
                PropertyChanged?.Invoke(this, nameof(Issue), _status);
            }
        }
    }

    /// <summary>Initial uptime in days when the rack first mounts. Default 30.</summary>
    public double UptimeDays
    {
        get => _uptimeDays;
        set
        {
            double next = double.IsNaN(value) ? 30.0 : Math.Max(0.0, value);
            if (_uptimeDays != next)
            {
                _uptimeDays = next;
                PropertyChanged?.Invoke(this, nameof(UptimeDays), _status);
            }
        }
    }

    internal string EffectiveId => !string.IsNullOrEmpty(_id) ? _id : _name;

    internal void SetStatusQuietly(ServerRackUnitStatus status) => _status = status;
}

/// <summary>
/// Event arguments raised when the open drawer in a <see cref="ServerRack"/> changes.
/// </summary>
public sealed class ServerRackOpenUnitChangedEventArgs : EventArgs
{
    public ServerRackOpenUnitChangedEventArgs(string? oldUnitId, string? newUnitId)
    {
        OldUnitId = oldUnitId;
        NewUnitId = newUnitId;
    }

    /// <summary>Identifier of the previously open unit, or null if all drawers were closed.</summary>
    public string? OldUnitId { get; }

    /// <summary>Identifier of the newly open unit, or null if all drawers are now closed.</summary>
    public string? NewUnitId { get; }
}

/// <summary>
/// Event arguments raised when a unit in a <see cref="ServerRack"/> begins a power cycle.
/// </summary>
public sealed class ServerRackPowerCycleEventArgs : EventArgs
{
    public ServerRackPowerCycleEventArgs(ServerRackUnit unit)
    {
        Unit = unit;
    }

    /// <summary>The unit that was asked to power cycle.</summary>
    public ServerRackUnit Unit { get; }
}

/// <summary>
/// Event arguments raised when a unit in a <see cref="ServerRack"/> transitions between operational states.
/// </summary>
public sealed class ServerRackUnitStatusChangedEventArgs : EventArgs
{
    public ServerRackUnitStatusChangedEventArgs(
        string unitId,
        ServerRackUnit unit,
        ServerRackUnitStatus oldStatus,
        ServerRackUnitStatus newStatus)
    {
        UnitId = unitId;
        Unit = unit;
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }

    /// <summary>Identifier of the unit whose status changed.</summary>
    public string UnitId { get; }

    /// <summary>The unit whose status changed.</summary>
    public ServerRackUnit Unit { get; }

    /// <summary>Previous operational status.</summary>
    public ServerRackUnitStatus OldStatus { get; }

    /// <summary>New operational status.</summary>
    public ServerRackUnitStatus NewStatus { get; }
}

/// <summary>
/// Hardware surface colors and semantic tokens of <see cref="ServerRack"/>, computed 1:1 from
/// official <c>ServerRackToken.CalculateTokenValues</c> for both Light and Dark themes.
/// </summary>
internal readonly record struct ServerRackPalette(
    Color FrameHi,
    Color Frame,
    Color FrameLo,
    Color Cavity,
    Color MetalHi,
    Color Metal,
    Color MetalLo,
    Color Top,
    Color Bottom,
    Color EnvHi,
    Color EnvLo,
    Color BevelHi,
    Color BevelLo,
    Color BevelSide,
    Color CreaseHi,
    Color CreaseLo,
    Color Ink,
    Color InkSoft,
    Color Emboss,
    double EmbossOffsetY,
    Color Hole,
    Color SlotEdge,
    Color Spec,
    Color SpecSoft,
    Color ScrewHi,
    Color Screw,
    Color ScrewLo,
    Color Slot,
    Color Bezel,
    Color Drop,
    Color Veil,
    Color Floor,
    Color Accent,
    Color Success,
    Color Warning,
    Color FocusRing,
    Color Surface)
{
    public Color LedOk => Oklch.MixOklab(Success, Color.White, 0.30);
    public Color LedWarn => Oklch.MixOklab(Warning, Color.White, 0.18);
    public Color LedAct => Oklch.MixOklab(Accent, Color.White, 0.28);
    public Color Spark => Oklch.MixOklab(Accent, Color.White, 0.22);
    public Color SparkWarn => Oklch.MixOklab(Warning, Color.White, 0.20);
    public Color LcdOk => Oklch.MixOklab(Accent, Color.White, 0.48);
    public Color LcdBoot => Oklch.ToColor(0.93, 0, 0);
    public Color GlintTint => Oklch.MixOklab(Oklch.ToColor(1.0, 0, 0, 0.85), LedOk, 0.25);

    public static ServerRackPalette Resolve(ArcDesignTokens tokens, Color? accentOverride)
    {
        var accent = accentOverride ?? tokens.Series1;
        var success = tokens.Success;
        var warning = tokens.Warning;
        var focusRing = tokens.FocusRing;
        var surface = tokens.Surface;

        if (tokens.IsDark)
        {
            return new ServerRackPalette(
                FrameHi: Oklch.ToColor(0.25, 0, 0),
                Frame: Oklch.ToColor(0.17, 0, 0),
                FrameLo: Oklch.ToColor(0.125, 0, 0),
                Cavity: Oklch.ToColor(0.07, 0, 0),
                MetalHi: Oklch.ToColor(0.52, 0, 0),
                Metal: Oklch.ToColor(0.41, 0, 0),
                MetalLo: Oklch.ToColor(0.32, 0, 0),
                Top: Oklch.ToColor(1.0, 0, 0, 0.10),
                Bottom: Oklch.ToColor(0.0, 0, 0, 0.20),
                EnvHi: Oklch.ToColor(1.0, 0, 0, 0.07),
                EnvLo: Oklch.ToColor(0.0, 0, 0, 0.10),
                BevelHi: Oklch.ToColor(1.0, 0, 0, 0.22),
                BevelLo: Oklch.ToColor(0.0, 0, 0, 0.55),
                BevelSide: Oklch.ToColor(1.0, 0, 0, 0.10),
                CreaseHi: Oklch.ToColor(1.0, 0, 0, 0.14),
                CreaseLo: Oklch.ToColor(0.0, 0, 0, 0.40),
                Ink: Oklch.ToColor(0.94, 0, 0),
                InkSoft: Oklch.ToColor(0.76, 0, 0),
                Emboss: Oklch.ToColor(0.0, 0, 0, 0.50),
                EmbossOffsetY: -1.0,
                Hole: Oklch.ToColor(0.10, 0, 0),
                SlotEdge: Oklch.ToColor(1.0, 0, 0, 0.12),
                Spec: Oklch.ToColor(1.0, 0, 0, 0.24),
                SpecSoft: Oklch.ToColor(1.0, 0, 0, 0.09),
                ScrewHi: Oklch.ToColor(0.80, 0, 0),
                Screw: Oklch.ToColor(0.55, 0, 0),
                ScrewLo: Oklch.ToColor(0.32, 0, 0),
                Slot: Oklch.ToColor(0.10, 0, 0, 0.85),
                Bezel: Oklch.ToColor(0.22, 0, 0),
                Drop: Oklch.ToColor(0.0, 0, 0, 0.62),
                Veil: Oklch.ToColor(0.05, 0, 0, 0.52),
                Floor: Oklch.ToColor(0.0, 0, 0, 0.55),
                Accent: accent,
                Success: success,
                Warning: warning,
                FocusRing: focusRing,
                Surface: surface);
        }

        return new ServerRackPalette(
            FrameHi: Oklch.ToColor(0.33, 0, 0),
            Frame: Oklch.ToColor(0.25, 0, 0),
            FrameLo: Oklch.ToColor(0.19, 0, 0),
            Cavity: Oklch.ToColor(0.11, 0, 0),
            MetalHi: Oklch.ToColor(0.955, 0, 0),
            Metal: Oklch.ToColor(0.88, 0, 0),
            MetalLo: Oklch.ToColor(0.785, 0, 0),
            Top: Oklch.ToColor(1.0, 0, 0, 0.34),
            Bottom: Oklch.ToColor(0.0, 0, 0, 0.08),
            EnvHi: Oklch.ToColor(1.0, 0, 0, 0.18),
            EnvLo: Oklch.ToColor(0.0, 0, 0, 0.05),
            BevelHi: Oklch.ToColor(1.0, 0, 0, 0.85),
            BevelLo: Oklch.ToColor(0.0, 0, 0, 0.30),
            BevelSide: Oklch.ToColor(1.0, 0, 0, 0.40),
            CreaseHi: Oklch.ToColor(1.0, 0, 0, 0.50),
            CreaseLo: Oklch.ToColor(0.0, 0, 0, 0.16),
            Ink: Oklch.ToColor(0.29, 0, 0),
            InkSoft: Oklch.ToColor(0.46, 0, 0),
            Emboss: Oklch.ToColor(1.0, 0, 0, 0.65),
            EmbossOffsetY: 1.0,
            Hole: Oklch.ToColor(0.19, 0, 0),
            SlotEdge: Oklch.ToColor(1.0, 0, 0, 0.45),
            Spec: Oklch.ToColor(1.0, 0, 0, 0.70),
            SpecSoft: Oklch.ToColor(1.0, 0, 0, 0.28),
            ScrewHi: Oklch.ToColor(0.98, 0, 0),
            Screw: Oklch.ToColor(0.83, 0, 0),
            ScrewLo: Oklch.ToColor(0.60, 0, 0),
            Slot: Oklch.ToColor(0.25, 0, 0, 0.85),
            Bezel: Oklch.ToColor(0.55, 0, 0),
            Drop: Oklch.ToColor(0.0, 0, 0, 0.40),
            Veil: Oklch.ToColor(0.14, 0, 0, 0.38),
            Floor: Oklch.ToColor(0.0, 0, 0, 0.30),
            Accent: accent,
            Success: success,
            Warning: warning,
            FocusRing: focusRing,
            Surface: surface);
    }
}
