using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Lifecycle state of <see cref="DictationButton"/> and <see cref="DictationControl"/>:
/// idle, starting, listening, processing (aliased as <see cref="Finalizing"/> for backward compatibility),
/// then idle again, or denied and error.
/// </summary>
public enum DictationStatus
{
    /// <summary>Nothing is recorded; the mic waits.</summary>
    Idle = 0,

    /// <summary>The recognizer is starting (asking for the microphone).</summary>
    Starting = 1,

    /// <summary>Audio flows: the pill shows the waveform and the timer, words stream in.</summary>
    Listening = 2,

    /// <summary>Listening stopped; the recognizer settles the last words before they are inserted.</summary>
    Processing = 3,

    /// <summary>Backward-compatible alias for <see cref="Processing"/>.</summary>
    Finalizing = Processing,

    /// <summary>Dictation failed for another reason; see <see cref="DictationErrorCode"/>.</summary>
    Error = 4,

    /// <summary>The microphone is blocked (<see cref="DictationErrorCode.NotAllowed"/>).</summary>
    Denied = 5,
}

/// <summary>Why a dictation could not start or stopped early.</summary>
public enum DictationErrorCode
{
    /// <summary>The person or the system blocked the microphone. The status becomes <see cref="DictationStatus.Denied"/>.</summary>
    NotAllowed = 0,

    /// <summary>Speech recognition is not available on this platform or in this app.</summary>
    Unsupported = 1,

    /// <summary>The recognizer heard no speech.</summary>
    NoSpeech = 2,

    /// <summary>No microphone was found, or it could not be opened.</summary>
    AudioCapture = 3,

    /// <summary>The speech service could not be reached.</summary>
    Network = 4,

    /// <summary>Any other failure.</summary>
    Failed = 5,
}

/// <summary>
/// One phrase of a scripted dictation: the words the simulated recognizer settles on, and optionally the guess it shows
/// first (a misheard word that it then corrects, the way a real recognizer revises its interim results).
/// </summary>
/// <param name="Text">The settled words.</param>
/// <param name="Guess">The interim guess streamed before the correction, or null to stream <paramref name="Text"/> as is.</param>
public sealed record DictationPhrase(string Text, string? Guess = null);

/// <summary>
/// The live transcript of the current dictation: <see cref="Final"/> holds the words the recognizer has settled,
/// <see cref="Interim"/> its current guess for the words after them (shown muted; it may still change).
/// </summary>
/// <param name="Final">The settled words of this session, in order.</param>
/// <param name="Interim">The words the recognizer is still guessing.</param>
public readonly record struct DictationTranscript(string Final, string Interim)
{
    /// <summary>No words yet.</summary>
    public static DictationTranscript Empty { get; } = new(string.Empty, string.Empty);

    /// <summary>True when neither part has text.</summary>
    public bool IsEmpty => string.IsNullOrWhiteSpace(Final) && string.IsNullOrWhiteSpace(Interim);

    /// <summary>Both parts joined by a space, trimmed.</summary>
    public string Text => DictationText.Join(Final, Interim);
}

/// <summary>
/// Throw from <see cref="IDictationRecognizer.StartAsync"/> to report why dictation could not start
/// (<see cref="DictationErrorCode.NotAllowed"/> for a blocked microphone).
/// </summary>
public sealed class DictationException : Exception
{
    /// <summary>Creates the exception.</summary>
    public DictationException(DictationErrorCode code, string? message = null, Exception? innerException = null)
        : base(message ?? code.ToString(), innerException)
    {
        Code = code;
    }

    /// <summary>Why dictation failed.</summary>
    public DictationErrorCode Code { get; }
}

/// <summary>The model label at the start of the <see cref="DictationButton"/> toolbar: a mark and a name.</summary>
public sealed class DictationModel
{
    /// <summary>Creates an empty label; set <see cref="Name"/>.</summary>
    public DictationModel()
    {
    }

    /// <summary>Creates a label.</summary>
    public DictationModel(string name, SvgDocument? mark = null)
    {
        Name = name;
        Mark = mark;
    }

    /// <summary>The model's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>A 24 × 24 stroked glyph before the name; defaults to <see cref="ArcIcons.Sparkles"/> when null.</summary>
    public SvgDocument? Mark { get; set; }
}

/// <summary>Arguments for live transcript updates.</summary>
public sealed class DictationTranscriptEventArgs : EventArgs
{
    public DictationTranscriptEventArgs(DictationTranscript transcript)
    {
        Transcript = transcript;
    }

    /// <summary>The cumulative transcript so far.</summary>
    public DictationTranscript Transcript { get; }

    /// <summary>The settled words.</summary>
    public string Final => Transcript.Final;

    /// <summary>The words still being guessed (shown muted).</summary>
    public string Interim => Transcript.Interim;
}

/// <summary>Arguments for committed dictation text.</summary>
public sealed class DictationCommittedEventArgs : EventArgs
{
    public DictationCommittedEventArgs(string text)
    {
        Text = text;
    }

    /// <summary>The final text, trimmed.</summary>
    public string Text { get; }

    /// <summary>How many words it contains.</summary>
    public int WordCount => DictationText.CountWords(Text);
}

/// <summary>Arguments for status transitions, carrying the error code for denied/error states.</summary>
public sealed class DictationStatusChangedEventArgs : EventArgs
{
    public DictationStatusChangedEventArgs(DictationStatus status, DictationErrorCode? error)
    {
        Status = status;
        Error = error;
    }

    /// <summary>The current status.</summary>
    public DictationStatus Status { get; }

    /// <summary>The error code for <see cref="DictationStatus.Denied"/> and <see cref="DictationStatus.Error"/>, otherwise null.</summary>
    public DictationErrorCode? Error { get; }
}

/// <summary>
/// Arguments for <see cref="DictationButton.OnSendRequested"/>. Set <see cref="Completion"/> to the sending task:
/// the send button shows a spinner until it finishes and clears the field on success. When neither <see cref="Completion"/>
/// nor <see cref="Handled"/> is set (and no legacy <see cref="DictationButton.OnSend"/> handler is attached), sending is simulated.
/// </summary>
public sealed class DictationSendEventArgs : EventArgs
{
    public DictationSendEventArgs(string text)
    {
        Text = text;
    }

    /// <summary>The message to send.</summary>
    public string Text { get; }

    /// <summary>The sending task; the field clears when it completes without an exception.</summary>
    public Task? Completion { get; set; }

    /// <summary>Set true if the handler completed synchronously without supplying a <see cref="Completion"/> task.</summary>
    public bool Handled { get; set; }
}

/// <summary>Word helpers shared by the dictation parts, matching official <c>TKCode.Arc.DictationText</c> 1:1.</summary>
internal static class DictationText
{
    /// <summary>Joins two pieces of text with one space, skipping empty ones, trimmed.</summary>
    public static string Join(string? first, string? second)
    {
        var a = first?.Trim() ?? string.Empty;
        var b = second?.Trim() ?? string.Empty;
        if (a.Length == 0)
        {
            return b;
        }
        return b.Length == 0 ? a : a + " " + b;
    }

    /// <summary>Counts the words (runs of non-space characters).</summary>
    public static int CountWords(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }
        var count = 0;
        var inWord = false;
        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                count++;
            }
        }
        return count;
    }

    /// <summary>The words of <paramref name="text"/> (split on white space), appended to <paramref name="into"/>.</summary>
    public static void SplitWords(string? text, List<string> into)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        var start = -1;
        for (var i = 0; i <= text.Length; i++)
        {
            var space = i == text.Length || char.IsWhiteSpace(text[i]);
            if (space)
            {
                if (start >= 0)
                {
                    into.Add(text.Substring(start, i - start));
                    start = -1;
                }
            }
            else if (start < 0)
            {
                start = i;
            }
        }
    }
}

/// <summary>
/// Pre-built 24×24 Lucide SVG and <see cref="VectorPath"/> glyphs for zero-allocation retained
/// <see cref="DrawingSurface"/> rendering across <see cref="DictationButton"/> and <see cref="DictationControl"/>.
/// </summary>
internal static class DictationIcons
{
    internal const string MicOffPathData =
        "M2 2l20 20 M18.89 13.23A7.12 7.12 0 0 0 19 12v-2 M5 10v2a7 7 0 0 0 12 5 M15 9.34V5a3 3 0 0 0-5.68-1.33 M9 9v3a3 3 0 0 0 5.12 2.12 M12 19v3";

    /// <summary>Lucide <c>mic-off</c> SVG document.</summary>
    public static SvgDocument MicOff { get; } = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + MicOffPathData + "\"/></svg>");

    /// <summary>Lucide 24×24 <c>mic</c> vector path.</summary>
    public static VectorPath MicPath { get; } = BuildMicPath();

    /// <summary>Lucide 24×24 <c>mic-off</c> vector path.</summary>
    public static VectorPath MicOffPath { get; } = BuildMicOffPath();

    /// <summary>Lucide 24×24 <c>x</c> vector path.</summary>
    public static VectorPath XPath { get; } = BuildXPath();

    /// <summary>Lucide 24×24 <c>check</c> vector path.</summary>
    public static VectorPath CheckPath { get; } = BuildCheckPath();

    /// <summary>Lucide 24×24 <c>arrow-up</c> vector path.</summary>
    public static VectorPath ArrowUpPath { get; } = BuildArrowUpPath();

    /// <summary>Lucide 24×24 <c>circle-alert</c> vector path.</summary>
    public static VectorPath CircleAlertPath { get; } = BuildCircleAlertPath();

    /// <summary>Unit-radius 270° spinner arc for zero-allocation rotation.</summary>
    public static VectorPath SpinnerArcPath { get; } = BuildSpinnerArcPath();

    /// <summary>Full unit circle for subtle spinner track.</summary>
    public static VectorPath UnitCirclePath { get; } = VectorPath.FromEllipse(new Rect(-1f, -1f, 2f, 2f));

    private static VectorPath BuildMicPath()
    {
        var pb = new PathBuilder();
        // Capsule: x in [9, 15], y in [2, 15], rx = 3
        pb.AddRoundRect(new RoundRect(new Rect(9f, 2f, 6f, 13f), 3f));
        // Cradle arc: M19 10 v2 a7 7 0 0 1 -14 0 v-2
        pb.MoveTo(19f, 10f);
        pb.LineTo(19f, 12f);
        AddArc(pb, 12f, 12f, 7f, 0f, MathF.PI, 16);
        pb.LineTo(5f, 10f);
        // Stem: M12 19 v3
        pb.MoveTo(12f, 19f);
        pb.LineTo(12f, 22f);
        return pb.ToPath();
    }

    private static VectorPath BuildMicOffPath()
    {
        var pb = new PathBuilder();
        // Slash: M2 2 l20 20
        pb.MoveTo(2f, 2f);
        pb.LineTo(22f, 22f);
        // Upper capsule top arc & right side: (9.32, 3.67) -> top -> (15, 9.34)
        pb.MoveTo(15f, 9.34f);
        pb.LineTo(15f, 5f);
        AddArc(pb, 12f, 5f, 3f, 0f, -MathF.PI * 0.85f, 10);
        // Lower capsule left side & bottom arc: (9, 9) -> (9, 12) -> bottom
        pb.MoveTo(9f, 9f);
        pb.LineTo(9f, 12f);
        AddArc(pb, 12f, 12f, 3f, MathF.PI, MathF.PI * 0.25f, 10);
        // Cradle right tip: (19, 10) -> (19, 12) -> (18.89, 13.23)
        pb.MoveTo(19f, 10f);
        pb.LineTo(19f, 12f);
        AddArc(pb, 12f, 12f, 7f, 0f, 0.18f, 4);
        // Cradle left & bottom: (5, 10) -> (5, 12) -> (17, 17)
        pb.MoveTo(5f, 10f);
        pb.LineTo(5f, 12f);
        AddArc(pb, 12f, 12f, 7f, MathF.PI, MathF.PI * 0.24f, 12);
        // Stem: M12 19 v3
        pb.MoveTo(12f, 19f);
        pb.LineTo(12f, 22f);
        return pb.ToPath();
    }

    private static VectorPath BuildXPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(18f, 6f);
        pb.LineTo(6f, 18f);
        pb.MoveTo(6f, 6f);
        pb.LineTo(18f, 18f);
        return pb.ToPath();
    }

    private static VectorPath BuildCheckPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(20f, 6f);
        pb.LineTo(9f, 17f);
        pb.LineTo(4f, 12f);
        return pb.ToPath();
    }

    private static VectorPath BuildArrowUpPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(5f, 12f);
        pb.LineTo(12f, 5f);
        pb.LineTo(19f, 12f);
        pb.MoveTo(12f, 19f);
        pb.LineTo(12f, 5f);
        return pb.ToPath();
    }

    private static VectorPath BuildCircleAlertPath()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(12f, 8f);
        pb.LineTo(12f, 12f);
        pb.MoveTo(12f, 16f);
        pb.LineTo(12.01f, 16f);
        return pb.ToPath();
    }

    private static VectorPath BuildSpinnerArcPath()
    {
        var pb = new PathBuilder();
        const int segments = 24;
        const float sweep = MathF.PI * 1.45f; // ~260 deg arc
        for (int i = 0; i <= segments; i++)
        {
            float a = -MathF.PI * 0.5f + sweep * (i / (float)segments);
            float x = MathF.Cos(a);
            float y = MathF.Sin(a);
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    private static void AddArc(PathBuilder pb, float cx, float cy, float r, float startAngle, float endAngle, int segments)
    {
        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            float a = startAngle + (endAngle - startAngle) * t;
            pb.LineTo(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
        }
    }
}
