using System;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A speech source for <see cref="DictationControl"/> and <see cref="DictationButton"/>: the app's adapter for a platform
/// recognizer or a speech service. The control records nothing itself; the recognizer supplies audio levels and words.
/// <para>
/// <see cref="StartAsync"/> completes once audio flows (throw a <see cref="DictationException"/> with
/// <see cref="DictationErrorCode.NotAllowed"/> for a blocked microphone). While it runs, report through
/// <see cref="DictationHandlers"/>: the cumulative transcript, the input level (0 to 1, as often as you like), the end of an
/// utterance, and errors. Cancel <paramref name="cancellationToken"/> when the user cancels; call
/// <see cref="IDictationSession.StopAsync"/> to settle the final words and commit.
/// </para>
/// </summary>
public interface IDictationRecognizer
{
    /// <summary>Starts listening. Completes once audio flows; cancel <paramref name="cancellationToken"/> to abort.</summary>
    Task<IDictationSession> StartAsync(DictationHandlers handlers, CancellationToken cancellationToken);

    /// <summary>True for a recognizer that only simulates speech (the control announces that nothing is recorded).</summary>
    bool IsSimulated => false;
}

/// <summary>A running dictation session returned by <see cref="IDictationRecognizer.StartAsync"/>.</summary>
public interface IDictationSession
{
    /// <summary>Stops listening, lets the recognizer settle the last words, and returns the final text of the session.</summary>
    Task<string> StopAsync();
}

/// <summary>
/// The callbacks an <see cref="IDictationRecognizer"/> reports through. Calls that arrive after the session ended are ignored.
/// </summary>
public sealed class DictationHandlers
{
    private readonly Action<DictationTranscript> _transcript;
    private readonly Action<double> _level;
    private readonly Action _speechEnd;
    private readonly Action<DictationErrorCode> _error;
    private readonly Action<Action>? _dispatch;

    /// <summary>Creates handlers forwarding to the given callbacks (with an optional UI-thread dispatcher).</summary>
    public DictationHandlers(
        Action<DictationTranscript> transcript,
        Action<double> level,
        Action speechEnd,
        Action<DictationErrorCode> error,
        Action<Action>? dispatch = null)
    {
        _transcript = transcript;
        _level = level;
        _speechEnd = speechEnd;
        _error = error;
        _dispatch = dispatch;
    }

    /// <summary>Reports the cumulative transcript of this session: the settled words and the current guess after them.</summary>
    public void OnTranscript(string final, string interim)
        => Dispatch(() => _transcript(new DictationTranscript(final ?? string.Empty, interim ?? string.Empty)));

    /// <summary>Reports the input level, 0 (silence) to 1 (loud). Cheap: stores a scalar read per frame by the waveform.</summary>
    public void OnLevel(double level)
        => _level(double.IsFinite(level) ? Math.Clamp(level, 0.0, 1.0) : 0.0);

    /// <summary>Reports that the recognizer detected the end of an utterance.</summary>
    public void OnSpeechEnd() => Dispatch(_speechEnd);

    /// <summary>Reports a failure while listening; the dictation stops and shows the error.</summary>
    public void OnError(DictationErrorCode code) => Dispatch(() => _error(code));

    private void Dispatch(Action action)
    {
        if (_dispatch is not null)
        {
            _dispatch(action);
        }
        else
        {
            action();
        }
    }
}

/// <summary>
/// The fallback speech source when neither a recognizer nor a simulation is configured: every start fails with
/// <see cref="DictationErrorCode.Unsupported"/>.
/// </summary>
internal sealed class DictationUnavailableRecognizer : IDictationRecognizer
{
    public static DictationUnavailableRecognizer Instance { get; } = new();

    public Task<IDictationSession> StartAsync(DictationHandlers handlers, CancellationToken cancellationToken) =>
        Task.FromException<IDictationSession>(new DictationException(DictationErrorCode.Unsupported));
}
