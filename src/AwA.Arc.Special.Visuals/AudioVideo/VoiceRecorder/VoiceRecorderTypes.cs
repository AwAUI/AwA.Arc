using System;
using System.Collections.Generic;
using AwAUI.Graphics;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>Current composer phase of <see cref="VoiceRecorder"/>.</summary>
public enum VoiceRecorderPhase
{
    /// <summary>The hint and the mic button.</summary>
    Idle,

    /// <summary>Recording: discard, the live bar with its timer and waveform, and stop.</summary>
    Recording,

    /// <summary>Reviewing the take: discard, playback with a scrubbable waveform, and send.</summary>
    Review,
}

/// <summary>Framing variant of <see cref="VoiceRecorder"/>.</summary>
public enum VoiceRecorderVariant
{
    /// <summary>A bordered, rounded card on the surface color.</summary>
    Card,

    /// <summary>No border, corner or background, to sit inside a page or a phone-sized column.</summary>
    Plain,
}

/// <summary>
/// Supplies the input level while recording: called once for every 90ms sample with the take number (the number of
/// messages in the thread plus one when the take started) and the sample's index from 0. Return 0 to 1; values are kept
/// at 0.12 or more, which reads as silence.
/// </summary>
/// <param name="take">The take number; the same take number gives the built-in simulation the same voice.</param>
/// <param name="sample">The index of the sample (each covers 90ms).</param>
public delegate double VoiceRecorderLevelSource(int take, int sample);

/// <summary>
/// One voice note in a <see cref="VoiceRecorder"/> conversation thread: its length, its waveform and, for messages
/// from someone else, who sent it. A message with a <see cref="From"/> name or an <see cref="Avatar"/> is incoming
/// (left, muted bubble); one without is yours (right, dark bubble).
/// </summary>
public sealed record VoiceRecorderMessage(
    string Id,
    TimeSpan Duration,
    IReadOnlyList<double> Peaks,
    string? From = null,
    string? Meta = null)
{
    /// <summary>Parameterless constructor for object-initializer usage matching official Arc.</summary>
    public VoiceRecorderMessage()
        : this(string.Empty, TimeSpan.Zero, Array.Empty<double>(), null, null)
    {
    }

    /// <summary>Optional sender picture, drawn in a 28px circle; null shows the initials of <see cref="From"/>.</summary>
    public Bitmap? Avatar { get; init; }

    /// <summary>True when sent by someone else (has <see cref="From"/> or <see cref="Avatar"/>).</summary>
    public bool IsIncoming => !string.IsNullOrEmpty(From) || Avatar is not null;
}

/// <summary>
/// Every word <see cref="VoiceRecorder"/> shows or says, in English by default. Replace the whole object to localize or
/// reword; sentences with a time or a name are format functions (times arrive as m:ss text).
/// </summary>
public sealed class VoiceRecorderLabels
{
    /// <summary>The English defaults.</summary>
    public static VoiceRecorderLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static VoiceRecorderLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static VoiceRecorderLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static VoiceRecorderLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new VoiceRecorderLabels
        {
            Hint = ArcLocalization.Text(localization, "arc.VoiceRecorder.Hint", d.Hint),
            Record = ArcLocalization.Text(localization, "arc.VoiceRecorder.Record", d.Record),
            StopAt = time => ArcLocalization.Text(localization, "arc.VoiceRecorder.StopAt", "Stop recording at {0}", time),
            Discard = ArcLocalization.Text(localization, "arc.VoiceRecorder.Discard", d.Discard),
            Send = ArcLocalization.Text(localization, "arc.VoiceRecorder.Send", d.Send),
            PlayPreview = ArcLocalization.Text(localization, "arc.VoiceRecorder.PlayPreview", d.PlayPreview),
            PausePreview = ArcLocalization.Text(localization, "arc.VoiceRecorder.PausePreview", d.PausePreview),
            PlayIncoming = (from, time) => ArcLocalization.Text(
                localization, "arc.VoiceRecorder.PlayIncoming", "Play voice message from {0}, {1}", from, time),
            PauseIncoming = (from, time) => ArcLocalization.Text(
                localization, "arc.VoiceRecorder.PauseIncoming", "Pause voice message from {0}, {1}", from, time),
            PlayOwn = time => ArcLocalization.Text(localization, "arc.VoiceRecorder.PlayOwn", "Play voice message, {0}", time),
            PauseOwn = time => ArcLocalization.Text(localization, "arc.VoiceRecorder.PauseOwn", "Pause voice message, {0}", time),
            MessagesList = ArcLocalization.Text(localization, "arc.VoiceRecorder.MessagesList", d.MessagesList),
            AnnounceRecording = ArcLocalization.Text(localization, "arc.VoiceRecorder.AnnounceRecording", d.AnnounceRecording),
            AnnounceRecorded = time => ArcLocalization.Text(
                localization, "arc.VoiceRecorder.AnnounceRecorded", "Recorded {0}. Play it back or send it.", time),
            AnnounceSent = ArcLocalization.Text(localization, "arc.VoiceRecorder.AnnounceSent", d.AnnounceSent),
            AnnounceDiscarded = ArcLocalization.Text(localization, "arc.VoiceRecorder.AnnounceDiscarded", d.AnnounceDiscarded),
        };
    }

    /// <summary>The hint next to the mic while nothing is recorded.</summary>
    public string Hint { get; init; } = "Tap the mic to leave a voice note";

    /// <summary>Accessible name of the mic button.</summary>
    public string Record { get; init; } = "Record voice note";

    /// <summary>Accessible name of the stop button, with the time recorded so far (updated every second).</summary>
    public Func<string, string> StopAt { get; init; } = static time => $"Stop recording at {time}";

    /// <summary>Accessible name of the trash button while recording or reviewing.</summary>
    public string Discard { get; init; } = "Discard voice note";

    /// <summary>Accessible name of the send button.</summary>
    public string Send { get; init; } = "Send voice note";

    /// <summary>Accessible name of the review's play button.</summary>
    public string PlayPreview { get; init; } = "Play preview";

    /// <summary>Accessible name of the review's play button while the take plays.</summary>
    public string PausePreview { get; init; } = "Pause preview";

    /// <summary>Accessible name of an incoming bubble's play button: the sender and the length.</summary>
    public Func<string, string, string> PlayIncoming { get; init; } = static (from, time) => $"Play voice message from {from}, {time}";

    /// <summary>Accessible name of an incoming bubble's play button while it plays.</summary>
    public Func<string, string, string> PauseIncoming { get; init; } = static (from, time) => $"Pause voice message from {from}, {time}";

    /// <summary>Accessible name of your own bubble's play button: the length.</summary>
    public Func<string, string> PlayOwn { get; init; } = static time => $"Play voice message, {time}";

    /// <summary>Accessible name of your own bubble's play button while it plays.</summary>
    public Func<string, string> PauseOwn { get; init; } = static time => $"Pause voice message, {time}";

    /// <summary>Accessible name of the message list.</summary>
    public string MessagesList { get; init; } = "Messages";

    /// <summary>Said when recording starts.</summary>
    public string AnnounceRecording { get; init; } = "Recording";

    /// <summary>Said when recording stops (by hand or at the time limit), with the take's length.</summary>
    public Func<string, string> AnnounceRecorded { get; init; } = static time => $"Recorded {time}. Play it back or send it.";

    /// <summary>Said when a take is sent.</summary>
    public string AnnounceSent { get; init; } = "Voice note sent";

    /// <summary>Said when a take is discarded.</summary>
    public string AnnounceDiscarded { get; init; } = "Voice note discarded";
}
