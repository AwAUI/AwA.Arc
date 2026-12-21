using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>What a voice assistant is currently doing inside <see cref="VoiceOrb"/>.</summary>
public enum VoiceOrbState
{
    /// <summary>No conversation: the orb breathes slowly.</summary>
    Idle,

    /// <summary>The assistant hears the user: the orb swells with the input level and sends out ripples.</summary>
    Listening,

    /// <summary>The assistant works on an answer: the orb draws in and a bright band runs around its rim.</summary>
    Thinking,

    /// <summary>The assistant talks: the orb grows, turns lumpier and pulses with the output level.</summary>
    Speaking,
}

/// <summary>Who a line of a <see cref="VoiceTranscript"/> belongs to, which sets its size and color.</summary>
public enum VoiceTranscriptSpeaker
{
    /// <summary>The assistant's words: base size in the foreground color.</summary>
    Assistant,

    /// <summary>The user's words: base size in the secondary text color.</summary>
    User,

    /// <summary>A hint or notice from the app: one step smaller, in the muted text color.</summary>
    System,
}

/// <summary>A source of live levels for a <see cref="VoiceOrb"/> (e.g. microphone meter or speech synthesizer envelope).</summary>
public interface IVoiceOrbLevelSource
{
    /// <summary>The input level (the user's voice, 0 to 1) at <paramref name="seconds"/> of the orb's clock.</summary>
    double ReadInput(double seconds);

    /// <summary>The output level (the assistant's voice, 0 to 1) at <paramref name="seconds"/> of the orb's clock.</summary>
    double ReadOutput(double seconds);
}

/// <summary>
/// The accessible names a <see cref="VoiceOrb"/> gives itself, one per state (English defaults).
/// </summary>
public sealed class VoiceOrbLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static VoiceOrbLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static VoiceOrbLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static VoiceOrbLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new VoiceOrbLabels();
        return new VoiceOrbLabels
        {
            Idle = ArcLocalization.Text(localization, "arc.VoiceOrb.Idle", d.Idle),
            Listening = ArcLocalization.Text(localization, "arc.VoiceOrb.Listening", d.Listening),
            Thinking = ArcLocalization.Text(localization, "arc.VoiceOrb.Thinking", d.Thinking),
            Speaking = ArcLocalization.Text(localization, "arc.VoiceOrb.Speaking", d.Speaking),
            Muted = ArcLocalization.Text(localization, "arc.VoiceOrb.Muted", d.Muted),
        };
    }

    /// <summary>The name while idle.</summary>
    public string Idle { get; init; } = "Voice assistant is idle";

    /// <summary>The name while listening.</summary>
    public string Listening { get; init; } = "Listening";

    /// <summary>The name while thinking.</summary>
    public string Thinking { get; init; } = "Thinking";

    /// <summary>The name while speaking.</summary>
    public string Speaking { get; init; } = "Speaking";

    /// <summary>The name while listening with the microphone muted.</summary>
    public string Muted { get; init; } = "Muted";

    /// <summary>The name for <paramref name="state"/>, or <see cref="Muted"/> when muted while listening.</summary>
    public string For(VoiceOrbState state, bool isMuted) => state switch
    {
        VoiceOrbState.Listening => isMuted ? Muted : Listening,
        VoiceOrbState.Thinking => Thinking,
        VoiceOrbState.Speaking => Speaking,
        _ => Idle,
    };
}

/// <summary>
/// The text and accessible names of a <see cref="VoiceControls"/> bar (English defaults).
/// </summary>
public sealed class VoiceControlsLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static VoiceControlsLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static VoiceControlsLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static VoiceControlsLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new VoiceControlsLabels();
        return new VoiceControlsLabels
        {
            Start = ArcLocalization.Text(localization, "arc.VoiceControls.Start", d.Start),
            Mute = ArcLocalization.Text(localization, "arc.VoiceControls.Mute", d.Mute),
            Unmute = ArcLocalization.Text(localization, "arc.VoiceControls.Unmute", d.Unmute),
            End = ArcLocalization.Text(localization, "arc.VoiceControls.End", d.End),
            ClockName = (minutes, seconds) =>
            {
                string s = seconds == 1
                    ? ArcLocalization.Text(localization, "arc.VoiceControls.ClockSecondsOne", "1 second")
                    : ArcLocalization.Text(localization, "arc.VoiceControls.ClockSeconds", "{0} seconds", seconds);
                if (minutes == 0) return s;
                string m = minutes == 1
                    ? ArcLocalization.Text(localization, "arc.VoiceControls.ClockMinutesOne", "1 minute")
                    : ArcLocalization.Text(localization, "arc.VoiceControls.ClockMinutes", "{0} minutes", minutes);
                return ArcLocalization.Text(localization, "arc.VoiceControls.ClockName", "{0} {1}", m, s);
            },
        };
    }

    /// <summary>The start button's text and accessible name.</summary>
    public string Start { get; init; } = "Start voice chat";

    /// <summary>The mute button's name while the microphone is on.</summary>
    public string Mute { get; init; } = "Mute microphone";

    /// <summary>The mute button's name while the microphone is muted.</summary>
    public string Unmute { get; init; } = "Unmute microphone";

    /// <summary>The end button's accessible name.</summary>
    public string End { get; init; } = "End voice chat";

    /// <summary>Spoken clock name for whole minutes and seconds.</summary>
    public Func<int, int, string> ClockName { get; init; } = DefaultClockName;

    /// <summary>Formats elapsed time as <c>m:ss</c> ("0:07", "12:30") or <c>h:mm:ss</c> from one hour.</summary>
    public static string FormatClock(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }
        long total = (long)Math.Floor(elapsed.TotalSeconds);
        long hours = total / 3600;
        long minutes = (total / 60) % 60;
        long seconds = total % 60;
        return hours > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", hours, minutes, seconds)
            : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", total / 60, seconds);
    }

    private static string DefaultClockName(int minutes, int seconds)
    {
        string s = seconds == 1 ? "1 second" : string.Format(CultureInfo.InvariantCulture, "{0} seconds", seconds);
        if (minutes == 0)
        {
            return s;
        }
        string m = minutes == 1 ? "1 minute" : string.Format(CultureInfo.InvariantCulture, "{0} minutes", minutes);
        return m + " " + s;
    }
}

/// <summary>One conversational turn for a <see cref="VoiceOrb"/> demo script.</summary>
/// <param name="User">The user's sentence, revealed word by word while the orb listens.</param>
/// <param name="Assistant">The assistant's answer, revealed word by word while the orb speaks.</param>
public sealed record VoiceOrbScriptTurn(string User, string Assistant);

/// <summary>
/// The conversation a <see cref="VoiceOrbSession"/> plays: an intro hint, looping exchanges, and an ended caption.
/// Implements <see cref="IReadOnlyList{T}"/> of <see cref="VoiceOrbScriptTurn"/> for backwards compatibility.
/// </summary>
public sealed class VoiceOrbScript : IReadOnlyList<VoiceOrbScriptTurn>
{
    /// <summary>Creates a script with <paramref name="intro"/> and <paramref name="turns"/>.</summary>
    public VoiceOrbScript(string intro, IReadOnlyList<VoiceOrbScriptTurn> turns)
    {
        Intro = intro ?? "";
        Turns = turns ?? Array.Empty<VoiceOrbScriptTurn>();
    }

    /// <summary>The system line shown before a session starts.</summary>
    public string Intro { get; }

    /// <summary>The exchanges, played in order and then from the start again.</summary>
    public IReadOnlyList<VoiceOrbScriptTurn> Turns { get; }

    /// <summary>The system line shown when the call ends.</summary>
    public Func<TimeSpan, string> Ended { get; init; } = d => $"Call ended after {VoiceControlsLabels.FormatClock(d)}.";

    /// <inheritdoc />
    public int Count => Turns.Count;

    /// <inheritdoc />
    public VoiceOrbScriptTurn this[int index] => Turns[index];

    /// <inheritdoc />
    public IEnumerator<VoiceOrbScriptTurn> GetEnumerator() => Turns.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => Turns.GetEnumerator();
}

/// <summary>Curated demo transcript for <see cref="VoiceOrb"/>.</summary>
public static class VoiceOrbSamples
{
    /// <summary>Three weekend-trip voice exchanges with an intro hint.</summary>
    public static VoiceOrbScript WeekendTrip { get; } = new(
        "Tap the orb and plan a weekend trip.",
        [
            new VoiceOrbScriptTurn(
                "Could you book a table for four near the harbor tonight?",
                "Booked. A table for four at 7:45, and Priya has the details."),
            new VoiceOrbScriptTurn(
                "What is the weather going to be like there?",
                "Mild and clear, 18 degrees. A light jacket should do after sunset."),
            new VoiceOrbScriptTurn(
                "Remind me to pick up the tickets before we go.",
                "Sure. I'll remind you at six to pick up the tickets."),
        ]);
}

/// <summary>Lucide glyphs needed by <see cref="VoiceControls"/> beyond <see cref="ArcIcons"/> (ISC, Lucide 1.59.0).</summary>
internal static class VoiceControlsIcons
{
    private const string MicOffPath =
        "M12 19v3 M15 9.34V5a3 3 0 0 0-5.68-1.33 M16.95 16.95A7 7 0 0 1 5 12v-2 M18.89 13.23A7 7 0 0 0 19 12v-2 M2 2l20 20 M9 9v3a3 3 0 0 0 5.12 2.12";

    private const string PhoneOffPath =
        "M10.1 13.9a14 14 0 0 0 3.732 2.668 1 1 0 0 0 1.213-.303l.355-.465A2 2 0 0 1 17 15h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2 18 18 0 0 1-12.728-5.272 M22 2 2 22 M4.76 13.582A18 18 0 0 1 2 4a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v3a2 2 0 0 1-.8 1.6l-.468.351a1 1 0 0 0-.292 1.233 14 14 0 0 0 .244.473";

    public static SvgDocument MicOff { get; } = ParseIcon(MicOffPath);

    public static SvgDocument PhoneOff { get; } = ParseIcon(PhoneOffPath);

    private static SvgDocument ParseIcon(string pathData) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + pathData + "\"/></svg>");
}
