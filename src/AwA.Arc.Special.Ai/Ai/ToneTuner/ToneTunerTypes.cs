using System;
using System.Collections.Generic;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>The voice a <see cref="ToneTuner"/> writes in.</summary>
public enum ToneVoice
{
    /// <summary>No particular voice: the draft's own.</summary>
    Neutral,

    /// <summary>Warm and approachable.</summary>
    Friendly,

    /// <summary>Direct and sure, without hedging.</summary>
    Confident,

    /// <summary>Acknowledges how the reader feels before the facts.</summary>
    Empathetic,
}

/// <summary>Where a <see cref="ToneTuner"/>'s message comes from right now.</summary>
public enum ToneTunerStatus
{
    /// <summary>The original draft, untouched (the tone is at its starting point).</summary>
    Original,

    /// <summary>A rewrite is waiting for the debounce or running.</summary>
    Rewriting,

    /// <summary>The latest rewrite has landed.</summary>
    Rewritten,

    /// <summary>The latest rewrite failed; Retry runs it again.</summary>
    Failed,
}

/// <summary>
/// Multi-axis tone configuration for <see cref="ToneTuner"/>: formality and detail on three levels each (0, 1, 2)
/// and a voice. Values outside 0–2 are clamped where they are used.
/// </summary>
/// <param name="Formality">0 casual, 1 balanced, 2 formal.</param>
/// <param name="Detail">0 brief, 1 standard, 2 detailed.</param>
/// <param name="Voice">The voice.</param>
public sealed record ToneSettings(int Formality, int Detail, ToneVoice Voice)
{
    /// <summary>The starting tone: balanced, standard, neutral. The original draft is shown at this tone.</summary>
    public static ToneSettings Default { get; } = new(1, 1, ToneVoice.Neutral);

    /// <summary>The same tone with another formality (clamped to 0–2).</summary>
    public ToneSettings WithFormality(int formality) => this with { Formality = Math.Clamp(formality, 0, 2) };

    /// <summary>The same tone with another detail (clamped to 0–2).</summary>
    public ToneSettings WithDetail(int detail) => this with { Detail = Math.Clamp(detail, 0, 2) };

    /// <summary>The same tone with another voice.</summary>
    public ToneSettings WithVoice(ToneVoice voice) => this with { Voice = voice };

    /// <summary>Formality clamped to 0–2.</summary>
    internal int F => Math.Clamp(Formality, 0, 2);

    /// <summary>Detail clamped to 0–2.</summary>
    internal int D => Math.Clamp(Detail, 0, 2);

    /// <summary>Normalized settings with clamped Formality and Detail.</summary>
    internal ToneSettings Clamped() => new(F, D, Voice);
}

/// <summary>
/// Quick-apply voice preset chip for <see cref="ToneTuner"/>: pressing it sets <see cref="Voice"/> and moves both
/// sliders to <see cref="Formality"/> and <see cref="Detail"/>; pressing it again returns to the neutral voice.
/// </summary>
public sealed record TonePreset(ToneVoice Voice, string Label, int Formality, int Detail)
{
    /// <summary>Optional 24 × 24 stroked glyph for the chip; null falls back to the default voice glyph.</summary>
    public SvgDocument? Icon { get; init; }

    /// <summary>The three chips the tuner shows by default: Friendly, Confident and Empathetic.</summary>
    public static IReadOnlyList<TonePreset> Defaults { get; } =
    [
        new(ToneVoice.Friendly, "Friendly", 0, 1) { Icon = ArcIcons.Smile },
        new(ToneVoice.Confident, "Confident", 1, 0) { Icon = ArcIcons.Zap },
        new(ToneVoice.Empathetic, "Empathetic", 1, 2) { Icon = ArcIcons.Heart },
    ];

    internal SvgDocument ResolvedIcon => Icon ?? Voice switch
    {
        ToneVoice.Friendly => ArcIcons.Smile,
        ToneVoice.Confident => ArcIcons.Zap,
        ToneVoice.Empathetic => ArcIcons.Heart,
        _ => ArcIcons.Sparkles,
    };
}

/// <summary>One rewritten version of a <see cref="ToneTunerSimulation"/>'s draft: the tone it is written in and its text.</summary>
/// <param name="Settings">The tone (formality and detail are compared after clamping to 0–2).</param>
/// <param name="Text">The draft rewritten in that tone, with the same paragraph breaks.</param>
public sealed record ToneTunerVersion(ToneSettings Settings, string Text);

/// <summary>What a <see cref="ToneTuner"/> asks its <see cref="ToneTuner.Rewrite"/> function for.</summary>
public sealed class ToneRewriteRequest
{
    /// <summary>The original draft, the source of every rewrite.</summary>
    public required string Text { get; init; }

    /// <summary>The tone asked for.</summary>
    public required ToneSettings Settings { get; init; }

    /// <summary>0 casual, 1 balanced, 2 formal.</summary>
    public int Formality => Settings.F;

    /// <summary>0 brief, 1 standard, 2 detailed.</summary>
    public int Detail => Settings.D;

    /// <summary>The voice asked for.</summary>
    public ToneVoice Voice => Settings.Voice;

    /// <summary>
    /// A ready-made instruction for the model: the tone in words, keep every fact, number and name, keep the paragraph
    /// breaks, return plain text only.
    /// </summary>
    public required string Instructions { get; init; }
}
