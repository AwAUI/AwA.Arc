using System;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>Generation reveal lifecycle state for <see cref="ImageReveal"/>.</summary>
public enum ImageRevealStatus
{
    /// <summary>Calm idle resting state with no active job or shimmer.</summary>
    Idle = 0,

    /// <summary>Waiting to start: the calm surface tone with one broad, soft shimmer and a Queued chip.</summary>
    Queued = 1,

    /// <summary>The model is working: the soft preview sharpens top to bottom behind a soft-edged band.</summary>
    Generating = 2,

    /// <summary>The image is finished and crisp; the pill fades out after one soft sheen.</summary>
    Complete = 3,

    /// <summary>Official Arc alias for <see cref="Complete"/>: the image is finished and crisp.</summary>
    Done = Complete,

    /// <summary>The job failed: the sharp layers blur back out and an alert, the message and Retry show.</summary>
    Error = 4,
}

/// <summary>
/// One progress report from an <see cref="ImageRevealGenerator"/>: how far the job is (0 to 1) and, when the service has
/// one, the image so far (the soft preview is sampled from it, so pass it as soon as it exists).
/// </summary>
/// <param name="Progress">How far the job is, from 0 to 1.</param>
/// <param name="Image">A preview or the final <see cref="Bitmap"/>, when there is one.</param>
public readonly record struct ImageRevealProgress(double Progress, Bitmap? Image = null);

/// <summary>
/// Runs one image job for <see cref="ImageReveal.Generator"/>: report progress (and the image as soon as you have it)
/// through <paramref name="progress"/> and return the final image. Throwing shows the error state; cancellation comes
/// through <paramref name="cancellationToken"/> when the run is restarted, the generator is replaced or the app takes over
/// <see cref="ImageReveal.Status"/>.
/// </summary>
/// <param name="progress">Takes progress reports; they are smoothed into one continuous reveal.</param>
/// <param name="cancellationToken">Cancelled when this run is no longer wanted.</param>
/// <returns>The final <see cref="Bitmap"/>.</returns>
public delegate Task<Bitmap?> ImageRevealGenerator(IProgress<ImageRevealProgress> progress, CancellationToken cancellationToken);

/// <summary>Event arguments for <see cref="ImageReveal.StatusChanged"/>.</summary>
public sealed class ImageRevealStatusChangedEventArgs(ImageRevealStatus oldStatus, ImageRevealStatus newStatus) : EventArgs
{
    /// <summary>The status shown before.</summary>
    public ImageRevealStatus OldStatus { get; } = oldStatus;

    /// <summary>The status shown now.</summary>
    public ImageRevealStatus NewStatus { get; } = newStatus;
}
