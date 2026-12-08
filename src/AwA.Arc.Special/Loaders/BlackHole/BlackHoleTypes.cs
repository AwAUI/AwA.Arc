using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>Which way a <see cref="BlackHole"/> transition runs.</summary>
public enum BlackHoleDirection
{
    /// <summary>The items spiral into the hole and stay hidden.</summary>
    Swallow,

    /// <summary>The items spiral back out of the hole into their places.</summary>
    Release,
}

/// <summary>Selectable list item for the built-in standalone mailbox mode of <see cref="BlackHole"/>.</summary>
public sealed record BlackHoleItem(string Id, string Title, string Subtitle, string Meta);

/// <summary>Options for one <see cref="BlackHole.SwallowAsync"/> or <see cref="BlackHole.ReleaseAsync"/> call.</summary>
public sealed record BlackHoleOptions
{
    /// <summary>
    /// Where the hole opens, in the black hole content host's own coordinates (DIP). When neither this nor
    /// <see cref="OriginElement"/> is set, the hole opens at the centre of the targets' combined bounds.
    /// </summary>
    public Point? Origin { get; init; }

    /// <summary>
    /// An element whose centre is where the hole opens (for example the delete button). Ignored when
    /// <see cref="Origin"/> is set.
    /// </summary>
    public Element? OriginElement { get; init; }

    /// <summary>
    /// Length of the swallow; the release runs <see cref="BlackHole.ReleaseSpeed"/> times as long.
    /// Null uses <see cref="BlackHole.Duration"/>.
    /// </summary>
    public TimeSpan? Duration { get; init; }
}

/// <summary>Data of the <see cref="BlackHole.TransitionStarted"/> and <see cref="BlackHole.TransitionCompleted"/> events.</summary>
public sealed class BlackHoleTransitionEventArgs : EventArgs
{
    /// <summary>Creates the event data.</summary>
    /// <param name="direction">Which way the transition runs.</param>
    /// <param name="count">How many items it moves.</param>
    public BlackHoleTransitionEventArgs(BlackHoleDirection direction, int count)
    {
        Direction = direction;
        Count = count;
    }

    /// <summary>Which way the transition runs.</summary>
    public BlackHoleDirection Direction { get; }

    /// <summary>How many items the transition moves.</summary>
    public int Count { get; }
}

/// <summary>An invented mailbox conversation for the <see cref="BlackHole"/> demos.</summary>
/// <param name="Id">Stable id of the conversation.</param>
/// <param name="Sender">Who wrote it (two words).</param>
/// <param name="Subject">Its subject line.</param>
/// <param name="Time">When it arrived, as shown ("10:05", "Yesterday").</param>
/// <param name="Hues">Two or three hues (degrees) the demo blends into the sender's avatar.</param>
public sealed record BlackHoleSampleMessage(string Id, string Sender, string Subject, string Time, IReadOnlyList<double> Hues);

/// <summary>
/// Invented sample data for the <see cref="BlackHole"/> demos: a five-conversation mailbox (fictional senders and
/// subjects, newest first), the two conversations the preview starts with selected, and the demo's own sentences.
/// </summary>
public static class BlackHoleSamples
{
    /// <summary>Title of the demo card.</summary>
    public const string Title = "Mailbox";

    /// <summary>The five conversations, newest first.</summary>
    public static IReadOnlyList<BlackHoleSampleMessage> Messages { get; } =
    [
        new("m1", "Lena Hart", "Draft for the launch notes", "10:05", [262, 28, 150]),
        new("m2", "Owen Price", "Monthly storage summary", "9:47", [160, 340, 10]),
        new("m3", "Priya Nair", "Sync shifted to Friday", "9:02", [130, 310]),
        new("m4", "Tomas Berg", "Receipt 4471 is available", "Yesterday", [285, 70, 300]),
        new("m5", "Mei Tanaka", "Roadmap review outline", "Yesterday", [48, 215, 230]),
    ];

    /// <summary>Ids of the conversations the preview starts with selected (the second and the fourth).</summary>
    public static IReadOnlyList<string> InitiallySelected { get; } = ["m2", "m4"];

    /// <summary>The delete button's label for <paramref name="count"/> selected conversations.</summary>
    public static string DeleteLabel(int count) => $"Delete {count}";

    /// <summary>The undo pill's sentence after <paramref name="count"/> conversations were removed.</summary>
    public static string RemovedLabel(int count) => count == 1 ? "1 message removed" : $"{count} messages removed";

    /// <summary>The undo button's label.</summary>
    public const string Undo = "Undo";
}
