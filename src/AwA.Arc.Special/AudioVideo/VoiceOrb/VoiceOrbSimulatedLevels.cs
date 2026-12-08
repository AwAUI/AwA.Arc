using System;

namespace AwA.Arc.Special;

/// <summary>
/// Deterministic speech-like level envelope used by <see cref="VoiceOrb"/> when no explicit level or custom
/// <see cref="IVoiceOrbLevelSource"/> is supplied: a syllable pulse every 150–350 ms with a breath between phrases for
/// input, and a steadier envelope for output. Pure function of time; opens no microphone.
/// </summary>
public sealed class VoiceOrbSimulatedLevels : IVoiceOrbLevelSource
{
    private const double Attack = 0.04;
    private const double InputSlot = 0.24;
    private const double InputDecay = 0.13;
    private const double OutputSlot = 0.27;
    private const double OutputDecay = 0.22;

    /// <summary>Creates a source with the given <paramref name="seed"/>.</summary>
    public VoiceOrbSimulatedLevels(int seed = 7)
    {
        Seed = seed;
    }

    /// <summary>Seed producing a deterministic, repeatable voice envelope.</summary>
    public int Seed { get; }

    /// <summary>Shared default source.</summary>
    public static VoiceOrbSimulatedLevels Default { get; } = new();

    /// <inheritdoc />
    public double ReadInput(double seconds) => Envelope(seconds, (uint)Seed, InputSlot, InputDecay, 9);

    /// <inheritdoc />
    public double ReadOutput(double seconds) => Envelope(seconds, (uint)Seed * 2654435761u + 17u, OutputSlot, OutputDecay, 12);

    private static double Envelope(double t, uint seed, double slot, double decay, int phrase)
    {
        if (t <= 0 || double.IsNaN(t) || double.IsInfinity(t))
        {
            return 0.0;
        }
        long index = (long)Math.Floor(t / slot);
        double sum = 0.0;
        for (long i = index - 4; i <= index; i++)
        {
            if (i < 0)
            {
                continue;
            }
            int within = (int)(i % phrase);
            if (within >= phrase - 2)
            {
                continue;
            }
            double jitter = Hash(i, seed);
            double amplitude = 0.3 + 0.6 * Hash(i, seed ^ 0x9E3779B9u);
            if (Hash(i, seed ^ 0x85EBCA6Bu) < 0.18)
            {
                continue;
            }
            double onset = i * slot + jitter * 0.4 * slot;
            sum += amplitude * Pulse(t - onset, decay);
        }
        return Math.Clamp(sum, 0.0, 1.0);
    }

    private static double Pulse(double x, double decay)
    {
        if (x <= 0.0)
        {
            return 0.0;
        }
        if (x < Attack)
        {
            return x / Attack;
        }
        return Math.Exp(-(x - Attack) / decay);
    }

    private static double Hash(long i, uint seed)
    {
        unchecked
        {
            uint h = (uint)i * 0x27D4EB2Du ^ seed;
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            h *= 0x297A2D39u;
            h ^= h >> 15;
            return (h & 0xFFFFFF) / (double)0x1000000;
        }
    }
}
