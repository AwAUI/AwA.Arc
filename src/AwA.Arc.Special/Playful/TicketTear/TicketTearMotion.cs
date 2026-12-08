using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Lifecycle phase of a <see cref="TicketTear"/> stub.</summary>
public enum TicketTearPhase
{
    /// <summary>On the ticket, nobody holding it. It may already be partially torn.</summary>
    Attached,

    /// <summary>A pointer is actively pulling it.</summary>
    Held,

    /// <summary>The rest of the perforation is ripping automatically.</summary>
    Ripping,

    /// <summary>Detached from the ticket, popping, falling, spinning, and fading.</summary>
    Falling,

    /// <summary>Gone from the ticket.</summary>
    Gone,
}

/// <summary>
/// Hand-integrated perforation-tear &amp; flap/fall physics for <see cref="TicketTear"/> (1:1 port of official Arc
/// <c>TicketTearMotion</c>). Tear progress is strictly monotonic (never reverses); the loose flap bends on a spring
/// with a small jolt as each perforation hole gives way; releasing early springs back to <see cref="RestFraction"/>;
/// flicking above <see cref="FlickSpeed"/> or invoking <see cref="Rip"/> accelerates down the seam; once free the stub
/// pops, falls under gravity, drifts with fling velocity, spins on a spring, and fades quadratically over <see cref="FallDuration"/>.
/// </summary>
internal sealed class TicketTearMotion
{
    /// <summary>Maximum flap bend in radians (24°).</summary>
    public const double MaxAngle = 24.0 * Math.PI / 180.0;

    /// <summary>Release velocity threshold (px/s down or away) that finishes the tear.</summary>
    public const double FlickSpeed = 700.0;

    /// <summary>Free-fall fade duration in seconds (Full motion).</summary>
    public const double FallDuration = 0.5;

    /// <summary>In-place fade duration in seconds (Reduced motion).</summary>
    public const double FadeDuration = 0.16;

    /// <summary>Fresh stub fade-in duration in seconds on reset.</summary>
    public const double FreshDuration = 0.18;

    /// <summary>Fraction of bend kept when released early (returns most of the way, not all).</summary>
    public const double RestFraction = 0.18;

    private const double RipStartSpeed = 420.0;
    private const double RipAcceleration = 2600.0;
    private const double HoleGiveWay = 1.08;
    private const double HoleJolt = 0.7;
    private const double AngleStiffness = 320.0;
    private const double AngleDamping = 24.0;
    private const double SpinStiffness = 70.0;
    private const double SpinDamping = 8.0;
    private const double Gravity = 2200.0;
    private const double PopSpeed = 260.0;
    private const double SpinAngle = 34.0 * Math.PI / 180.0;
    private const double MaxStep = 1.0 / 30.0;

    private IReadOnlyList<double> _holes = [];
    private double _start;
    private double _span = 1.0;
    private double _height;
    private double _grabProgress;
    private double _ripSpeed;
    private double _angleVelocity;
    private double _fallVelX;
    private double _fallVelY;
    private double _spinTarget;
    private double _spinVelocity;
    private double _fallTime;
    private double _lastVelX;
    private double _lastVelY;

    public TicketTearPhase Phase { get; private set; } = TicketTearPhase.Attached;

    /// <summary>Whether full motion is enabled. When false, no bend/fall/fibers — stub fades in place.</summary>
    public bool CanMove { get; set; } = true;

    /// <summary>Monotonic tear progress in [0, 1]. Never decreases.</summary>
    public double Progress { get; private set; }

    /// <summary>Y-coordinate of the tear front from the top of the ticket.</summary>
    public double Front => Phase is TicketTearPhase.Falling or TicketTearPhase.Gone ? _height : _start + Progress * _span;

    /// <summary>Number of perforation holes passed by the tear front.</summary>
    public int HolesTorn { get; private set; }

    /// <summary>Current flap bend in radians.</summary>
    public double Angle { get; private set; }

    /// <summary>Target flap bend in radians.</summary>
    public double AngleTarget { get; private set; }

    /// <summary>Falling stub X offset from its attached position.</summary>
    public double FallOffsetX { get; private set; }

    /// <summary>Falling stub Y offset from its attached position.</summary>
    public double FallOffsetY { get; private set; }

    /// <summary>Falling stub rotation in radians.</summary>
    public double FallRotation { get; private set; }

    /// <summary>Falling stub opacity in [0, 1].</summary>
    public double FallOpacity { get; private set; } = 1.0;

    /// <summary>Newly restored stub fade-in opacity in [0, 1].</summary>
    public double FreshOpacity { get; private set; } = 1.0;

    /// <summary>Raised once when the stub detaches from the ticket.</summary>
    public event Action? Freed;

    /// <summary>Raised once when the falling/fading stub has finished leaving.</summary>
    public event Action? Finished;

    public void Configure(double height, double notch, IReadOnlyList<double> holes)
    {
        _height = height;
        _start = notch;
        _span = Math.Max(1.0, height - 2.0 * notch);
        _holes = holes;
        HolesTorn = 0;
        CountHoles(felt: false);
    }

    public void Grab()
    {
        if (Phase is TicketTearPhase.Attached)
        {
            Phase = TicketTearPhase.Held;
            _grabProgress = Progress;
        }
    }

    public void Drag(double pullX, double pullY, double velX, double velY)
    {
        if (Phase is not TicketTearPhase.Held)
        {
            return;
        }
        _lastVelX = velX;
        _lastVelY = velY;
        // Down or away from the body both tear 1:1; whichever the hand has moved further leads.
        double along = Math.Max(0.0, Math.Max(pullX, pullY));
        Advance(_grabProgress + along / _span);
        if (Phase is not TicketTearPhase.Held)
        {
            return;
        }
        AngleTarget = CanMove ? BendFor(pullX, pullY) : 0.0;
    }

    public void Release(double velX, double velY)
    {
        if (Phase is not TicketTearPhase.Held)
        {
            return;
        }
        double speed = Math.Max(velX, velY);
        if (speed >= FlickSpeed && Progress > 0.0)
        {
            Rip(velX, velY);
            return;
        }
        Phase = TicketTearPhase.Attached;
        AngleTarget = CanMove ? Angle * RestFraction : 0.0;
    }

    public void Rip(double velX = 0.0, double velY = 0.0)
    {
        if (Phase is TicketTearPhase.Falling or TicketTearPhase.Gone or TicketTearPhase.Ripping)
        {
            return;
        }
        _lastVelX = velX;
        _lastVelY = velY;
        if (!CanMove)
        {
            Advance(1.0);
            return;
        }
        _ripSpeed = Math.Max(RipStartSpeed, Math.Max(velX, velY));
        Phase = TicketTearPhase.Ripping;
    }

    public bool Step(double dt)
    {
        dt = Math.Min(dt, MaxStep);
        if (FreshOpacity < 1.0)
        {
            FreshOpacity = Math.Min(1.0, FreshOpacity + dt / FreshDuration);
        }
        if (Phase is TicketTearPhase.Ripping)
        {
            _ripSpeed += RipAcceleration * dt;
            Advance(Progress + _ripSpeed * dt / _span);
            if (Phase is TicketTearPhase.Ripping)
            {
                AngleTarget = Math.Max(AngleTarget, MaxAngle * (0.35 + 0.45 * Progress));
            }
        }
        if (Phase is TicketTearPhase.Falling)
        {
            StepFall(dt);
        }
        if (Phase is TicketTearPhase.Gone)
        {
            return FreshOpacity < 1.0;
        }
        bool angleMoving = StepAngle(dt);
        return Phase is TicketTearPhase.Ripping or TicketTearPhase.Falling || angleMoving || FreshOpacity < 1.0;
    }

    public void Snap()
    {
        FreshOpacity = 1.0;
        Angle = AngleTarget = 0.0;
        _angleVelocity = 0.0;
        if (Phase is TicketTearPhase.Ripping)
        {
            Advance(1.0);
        }
        if (Phase is TicketTearPhase.Falling)
        {
            Finish();
        }
    }

    /// <summary>Starts torn with no animation and no events.</summary>
    public void JumpGone()
    {
        Progress = 1.0;
        Phase = TicketTearPhase.Gone;
        Angle = AngleTarget = 0.0;
        _angleVelocity = 0.0;
        FallOpacity = 0.0;
        FreshOpacity = 1.0;
        CountHoles(felt: false);
    }

    public void Reset(bool fade)
    {
        Phase = TicketTearPhase.Attached;
        Progress = 0.0;
        HolesTorn = 0;
        Angle = AngleTarget = 0.0;
        _angleVelocity = 0.0;
        _ripSpeed = 0.0;
        FallOffsetX = 0.0;
        FallOffsetY = 0.0;
        _fallVelX = 0.0;
        _fallVelY = 0.0;
        FallRotation = 0.0;
        _spinVelocity = 0.0;
        _fallTime = 0.0;
        FallOpacity = 1.0;
        FreshOpacity = fade ? 0.0 : 1.0;
    }

    private static double BendFor(double pullX, double pullY)
    {
        double away = Math.Max(0.0, pullX) * 0.8 + Math.Max(0.0, pullY) * 0.25;
        return MaxAngle * (1.0 - Math.Exp(-away / 70.0));
    }

    private void Advance(double progress)
    {
        progress = Math.Min(progress, 1.0);
        if (progress <= Progress)
        {
            return;
        }
        Progress = progress;
        CountHoles(felt: true);
        if (Progress >= 1.0)
        {
            Free();
        }
    }

    private void CountHoles(bool felt)
    {
        double front = _start + Progress * _span;
        while (HolesTorn < _holes.Count && front >= _holes[HolesTorn])
        {
            HolesTorn++;
            if (!felt)
            {
                continue;
            }
            _ripSpeed *= HoleGiveWay;
            if (CanMove)
            {
                _angleVelocity += HoleJolt;
            }
        }
    }

    private void Free()
    {
        Phase = TicketTearPhase.Falling;
        _fallTime = 0.0;
        FallOpacity = 1.0;
        if (CanMove)
        {
            _fallVelX = Math.Clamp(_lastVelX * 0.35, -520.0, 520.0);
            _fallVelY = -PopSpeed + Math.Clamp(_lastVelY * 0.12, 0.0, 160.0);
            _spinTarget = (_lastVelX < -20.0 ? -1.0 : 1.0) * SpinAngle;
            _spinVelocity = _spinTarget * 2.0;
            AngleTarget = MaxAngle * 0.3;
        }
        Freed?.Invoke();
    }

    private void StepFall(double dt)
    {
        _fallTime += dt;
        if (CanMove)
        {
            _fallVelY += Gravity * dt;
            FallOffsetX += _fallVelX * dt;
            FallOffsetY += _fallVelY * dt;
            _spinVelocity += (SpinStiffness * (_spinTarget - FallRotation) - SpinDamping * _spinVelocity) * dt;
            FallRotation += _spinVelocity * dt;
            double u = _fallTime / FallDuration;
            FallOpacity = Math.Max(0.0, 1.0 - u * u);
            if (u >= 1.0)
            {
                Finish();
            }
        }
        else
        {
            FallOpacity = Math.Max(0.0, 1.0 - _fallTime / FadeDuration);
            if (_fallTime >= FadeDuration)
            {
                Finish();
            }
        }
    }

    private void Finish()
    {
        Phase = TicketTearPhase.Gone;
        FallOpacity = 0.0;
        Finished?.Invoke();
    }

    private bool StepAngle(double dt)
    {
        if (!CanMove)
        {
            Angle = AngleTarget = 0.0;
            _angleVelocity = 0.0;
            return false;
        }
        _angleVelocity += (AngleStiffness * (AngleTarget - Angle) - AngleDamping * _angleVelocity) * dt;
        Angle = Math.Max(0.0, Angle + _angleVelocity * dt);
        if (Math.Abs(AngleTarget - Angle) < 1e-3 && Math.Abs(_angleVelocity) < 1e-2)
        {
            Angle = AngleTarget;
            _angleVelocity = 0.0;
            return false;
        }
        return true;
    }
}

/// <summary>Sliding 100 ms pointer velocity tracker for flick detection on stub release.</summary>
internal sealed class TicketTearVelocityTracker
{
    private const int Capacity = 16;
    private static readonly TimeSpan Window = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan StaleThreshold = TimeSpan.FromMilliseconds(50);

    private readonly Sample[] _samples = new Sample[Capacity];
    private int _count;
    private int _head;

    private readonly record struct Sample(double X, double Y, TimeSpan Time);

    public void Reset()
    {
        _count = 0;
        _head = 0;
    }

    public void AddSample(Point p, TimeSpan time)
    {
        _samples[_head] = new Sample(p.X, p.Y, time);
        _head = (_head + 1) % Capacity;
        if (_count < Capacity) _count++;
    }

    public (double Vx, double Vy) GetVelocity(TimeSpan now)
    {
        if (_count < 2) return (0.0, 0.0);

        int newestIdx = (_head - 1 + Capacity) % Capacity;
        Sample newest = _samples[newestIdx];
        if (now - newest.Time > StaleThreshold)
        {
            return (0.0, 0.0);
        }

        Sample oldest = newest;
        for (int i = 1; i < _count; i++)
        {
            int idx = (_head - 1 - i + Capacity * 2) % Capacity;
            Sample s = _samples[idx];
            if (newest.Time - s.Time > Window) break;
            oldest = s;
        }

        double dt = (newest.Time - oldest.Time).TotalSeconds;
        if (dt < 0.004) return (0.0, 0.0);
        return ((newest.X - oldest.X) / dt, (newest.Y - oldest.Y) / dt);
    }
}
