namespace AwA.Arc;

/// <summary>What <see cref="DiffEditor.DiffComputed"/> reports: the size of the diff that was just computed.</summary>
public sealed class DiffComputedEventArgs(
    int changeCount,
    int insertedLineCount,
    int removedLineCount,
    int movedBlockCount,
    bool isIdentical,
    bool hitTimeout) : EventArgs
{
    /// <summary>The number of changes (runs of changed lines).</summary>
    public int ChangeCount { get; } = changeCount;

    /// <summary>The number of lines of the modified text that are new or changed.</summary>
    public int InsertedLineCount { get; } = insertedLineCount;

    /// <summary>The number of lines of the original text that were removed or changed.</summary>
    public int RemovedLineCount { get; } = removedLineCount;

    /// <summary>The number of blocks of lines that moved.</summary>
    public int MovedBlockCount { get; } = movedBlockCount;

    /// <summary>Whether the two texts are the same, character for character.</summary>
    public bool IsIdentical { get; } = isIdentical;

    /// <summary>Whether the computation ran out of time; the diff is then an approximation.</summary>
    public bool HitTimeout { get; } = hitTimeout;
}
