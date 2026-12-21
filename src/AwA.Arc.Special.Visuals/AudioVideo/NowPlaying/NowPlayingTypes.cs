using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Graphics;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>Abstract vector cover artwork presets for <see cref="NowPlayingTrack"/>.</summary>
public enum NowPlayingArtworkKind
{
    LowOrbit,
    Saltwind,
    Lanterns,
    Facets,
    Riverglass,
}

/// <summary>Which way the queue moved: decides the side the new artwork slides in from.</summary>
public enum NowPlayingSkipDirection
{
    /// <summary>To the next track: the old cover leaves to the left and the new one comes in from the right.</summary>
    Forward,

    /// <summary>To the previous track: the old cover leaves to the right and the new one comes in from the left.</summary>
    Backward,
}

/// <summary>Why the current track changed.</summary>
public enum NowPlayingIndexChangeReason
{
    /// <summary>Next or Previous (a button, a key, or a method call).</summary>
    Skip,

    /// <summary>The track played to its end and the next one started.</summary>
    Ended,
}

/// <summary>What asked for a new playback position.</summary>
public enum NowPlayingSeekReason
{
    /// <summary>A press or drag on the waveform ended (the position where it was released).</summary>
    Drag,

    /// <summary>An arrow, Page Up / Page Down, Home or End key on the waveform.</summary>
    Keyboard,

    /// <summary>Previous restarted the track because more than the restart threshold had played (always zero).</summary>
    Restart,

    /// <summary>A call to <see cref="NowPlaying.SeekTo"/>.</summary>
    Method,
}

/// <summary>
/// One track in a <see cref="NowPlaying"/> queue: id, title, artist, length, artwork preset (or optional bitmap),
/// accessible artwork description, and optional custom waveform peaks.
/// </summary>
public sealed record NowPlayingTrack(
    string Id,
    string Title,
    string Artist,
    TimeSpan Duration,
    NowPlayingArtworkKind Artwork = NowPlayingArtworkKind.LowOrbit,
    IReadOnlyList<double>? Peaks = null)
{
    /// <summary>Optional description of the cover for assistive tech; null makes the cover decorative.</summary>
    public string? ArtworkAlt { get; init; }

    /// <summary>Optional custom cover bitmap (square center-cropped); when null, renders <see cref="Artwork"/>.</summary>
    public Bitmap? ArtworkBitmap { get; init; }
}

/// <summary>Arguments describing a track index change in <see cref="NowPlaying"/>.</summary>
public sealed class NowPlayingIndexChangedEventArgs : EventArgs
{
    public NowPlayingIndexChangedEventArgs(
        int oldIndex,
        int newIndex,
        NowPlayingSkipDirection direction,
        NowPlayingIndexChangeReason reason)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
        Direction = direction;
        Reason = reason;
    }

    /// <summary>The index before the change.</summary>
    public int OldIndex { get; }

    /// <summary>The index of the track that is now current.</summary>
    public int NewIndex { get; }

    /// <summary>Which way the queue moved (wrapping at both ends).</summary>
    public NowPlayingSkipDirection Direction { get; }

    /// <summary>Whether a skip or the end of a track caused the change.</summary>
    public NowPlayingIndexChangeReason Reason { get; }
}

/// <summary>Arguments describing a seek request in <see cref="NowPlaying"/>.</summary>
public sealed class NowPlayingSeekEventArgs : EventArgs
{
    public NowPlayingSeekEventArgs(TimeSpan position, NowPlayingSeekReason reason)
    {
        Position = position;
        Reason = reason;
    }

    /// <summary>The requested playback position from the start of the track.</summary>
    public TimeSpan Position { get; }

    /// <summary>What requested the seek.</summary>
    public NowPlayingSeekReason Reason { get; }
}

/// <summary>Arguments describing a play/pause state change in <see cref="NowPlaying"/>.</summary>
public sealed class NowPlayingPlayingChangedEventArgs : EventArgs
{
    public NowPlayingPlayingChangedEventArgs(bool isPlaying)
    {
        IsPlaying = isPlaying;
    }

    /// <summary>True when playback started, false when it paused.</summary>
    public bool IsPlaying { get; }
}

/// <summary>Arguments describing an expand/collapse state change in <see cref="NowPlaying"/>.</summary>
public sealed class NowPlayingExpandedChangedEventArgs : EventArgs
{
    public NowPlayingExpandedChangedEventArgs(bool isExpanded)
    {
        IsExpanded = isExpanded;
    }

    /// <summary>True when the full player opens, false when it folds back into the mini bar.</summary>
    public bool IsExpanded { get; }
}

/// <summary>
/// Every word <see cref="NowPlaying"/> shows or announces, with English defaults matching official Arc
/// <c>NowPlayingLabels</c>.
/// </summary>
public sealed class NowPlayingLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static NowPlayingLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static NowPlayingLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static NowPlayingLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new NowPlayingLabels();
        return new NowPlayingLabels
        {
            ExpandButton = ArcLocalization.Text(localization, "arc.NowPlaying.ExpandButton", d.ExpandButton),
            CollapseButton = ArcLocalization.Text(localization, "arc.NowPlaying.CollapseButton", d.CollapseButton),
            PlayButton = ArcLocalization.Text(localization, "arc.NowPlaying.PlayButton", d.PlayButton),
            PauseButton = ArcLocalization.Text(localization, "arc.NowPlaying.PauseButton", d.PauseButton),
            NextButton = ArcLocalization.Text(localization, "arc.NowPlaying.NextButton", d.NextButton),
            PreviousButton = ArcLocalization.Text(localization, "arc.NowPlaying.PreviousButton", d.PreviousButton),
            Position = ArcLocalization.Text(localization, "arc.NowPlaying.Position", d.Position),
            PositionValue = ArcLocalization.Text(localization, "arc.NowPlaying.PositionValue", d.PositionValue),
            Announcement = ArcLocalization.Text(localization, "arc.NowPlaying.Announcement", d.Announcement),
            Playing = ArcLocalization.Text(localization, "arc.NowPlaying.Playing", d.Playing),
            Paused = ArcLocalization.Text(localization, "arc.NowPlaying.Paused", d.Paused),
            RemainingSign = ArcLocalization.Text(localization, "arc.NowPlaying.RemainingSign", d.RemainingSign),
        };
    }

    /// <summary>The mini bar's main button, which opens the full player: <c>{0}</c> title, <c>{1}</c> artist.</summary>
    public string ExpandButton { get; set; } = "Expand player, {0} by {1}";

    /// <summary>The round button on the artwork that folds the player back.</summary>
    public string CollapseButton { get; set; } = "Collapse player";

    /// <summary>The play button while paused: <c>{0}</c> title.</summary>
    public string PlayButton { get; set; } = "Play {0}";

    /// <summary>The play button while playing: <c>{0}</c> title.</summary>
    public string PauseButton { get; set; } = "Pause {0}";

    /// <summary>The next button.</summary>
    public string NextButton { get; set; } = "Next track";

    /// <summary>The previous button.</summary>
    public string PreviousButton { get; set; } = "Previous track";

    /// <summary>The waveform slider's accessible name.</summary>
    public string Position { get; set; } = "Position";

    /// <summary>The waveform slider's spoken value: <c>{0}</c> elapsed, <c>{1}</c> length, both m:ss.</summary>
    public string PositionValue { get; set; } = "{0} of {1}";

    /// <summary>What the live region announces on track change, play and pause: <c>{0}</c> title, <c>{1}</c> artist, <c>{2}</c> state.</summary>
    public string Announcement { get; set; } = "{0} by {1}, {2}";

    /// <summary>The state word while playing.</summary>
    public string Playing { get; set; } = "playing";

    /// <summary>The state word while paused.</summary>
    public string Paused { get; set; } = "paused";

    /// <summary>The sign before the remaining time at the right of the time row (U+2212 minus).</summary>
    public string RemainingSign { get; set; } = "\u2212";

    internal static string Format(string pattern, params object?[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, pattern, args);
        }
        catch (FormatException)
        {
            return pattern;
        }
    }
}

/// <summary>
/// Curated sample queue for <see cref="NowPlaying"/> matching official Arc <c>NowPlayingSamples</c>:
/// five fictional tracks with code-drawn abstract vector covers and accessible descriptions.
/// </summary>
public static class NowPlayingSamples
{
    private static readonly NowPlayingTrack[] s_tracks =
    [
        new("low-orbit", "Low Orbit", "Mara Quell", TimeSpan.FromSeconds(206), NowPlayingArtworkKind.LowOrbit)
        {
            ArtworkAlt = "Amber light curving over a dark horizon",
        },
        new("saltwind-road", "Saltwind Road", "The Copper Fields", TimeSpan.FromSeconds(242), NowPlayingArtworkKind.Saltwind)
        {
            ArtworkAlt = "Layered dunes under a pale sky",
        },
        new("paper-lanterns", "Paper, lanterns", "Iris Navarro", TimeSpan.FromSeconds(192), NowPlayingArtworkKind.Lanterns)
        {
            ArtworkAlt = "A ring of warm light in the dark",
        },
        new("steel-and-fern", "Steel and fern", "Okafor & Lund", TimeSpan.FromSeconds(227), NowPlayingArtworkKind.Facets)
        {
            ArtworkAlt = "Sharp grey facets in hard light",
        },
        new("riverglass", "Riverglass", "Mara Quell", TimeSpan.FromSeconds(184), NowPlayingArtworkKind.Riverglass)
        {
            ArtworkAlt = "Teal currents swirling in deep water",
        },
    ];

    /// <summary>Returns the five sample tracks with abstract vector cover scenes.</summary>
    public static IReadOnlyList<NowPlayingTrack> CreateTracks() => s_tracks;

    /// <summary>Returns the cover preset for sample track <paramref name="index"/> (0 to 4).</summary>
    public static NowPlayingArtworkKind CoverKind(int index) => index switch
    {
        0 => NowPlayingArtworkKind.LowOrbit,
        1 => NowPlayingArtworkKind.Saltwind,
        2 => NowPlayingArtworkKind.Lanterns,
        3 => NowPlayingArtworkKind.Facets,
        _ => NowPlayingArtworkKind.Riverglass,
    };
}
