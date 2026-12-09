using System;
using System.IO;
using System.Text;
using AwA.Arc.Audio;
using AwA.Arc.Video;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;

namespace AwA.Arc.Gallery.Catalog;

internal sealed record AudioDemoTrack(
    string Id,
    string Title,
    string Artist,
    string Album,
    string Description,
    TimeSpan Duration,
    byte[] WavBytes,
    AudioSource Source,
    Action<DrawingContext, Rect> DrawCover);

/// <summary>
/// Real video clips, WebP posters, multi-language WebVTT captions/chapters, and synthesized musical loops
/// ported directly from TKCode.Arc.Gallery's VideoDemoMedia and MediaPlayerDemoData.
/// </summary>
internal static class MediaDemoAssets
{
    private const int SampleRate = 22050;
    private const double LoopSeconds = 24.0;

    private static readonly Lazy<Bitmap?> s_auroraPoster = new(() => DecodeEmbeddedPoster("aurora-poster.webp"));
    private static readonly Lazy<Bitmap?> s_sintelPoster = new(() => DecodeEmbeddedPoster("sintel-poster.webp"));
    private static readonly Lazy<Bitmap?> s_bunnyPoster = new(() => DecodeEmbeddedPoster("big-buck-bunny-poster.webp"));

    private static readonly Lazy<VideoTextTrack> s_auroraEn = new(() => LoadVttTrack("aurora.en-US.vtt", VideoTextTrackKind.Captions, "English", "en-US", isDefault: false));
    private static readonly Lazy<VideoTextTrack> s_auroraEnDefault = new(() => LoadVttTrack("aurora.en-US.vtt", VideoTextTrackKind.Captions, "English", "en-US", isDefault: true));
    private static readonly Lazy<VideoTextTrack> s_auroraZhCn = new(() => LoadVttTrack("aurora.zh-CN.vtt", VideoTextTrackKind.Captions, "简体中文", "zh-CN", isDefault: false));
    private static readonly Lazy<VideoTextTrack> s_auroraZhTw = new(() => LoadVttTrack("aurora.zh-TW.vtt", VideoTextTrackKind.Captions, "繁體中文", "zh-TW", isDefault: false));
    private static readonly Lazy<VideoTextTrack> s_auroraChapters = new(() => LoadVttTrack("aurora.chapters.vtt", VideoTextTrackKind.Chapters, "Chapters", "en-US", isDefault: false));

    private static readonly Lazy<VideoSource> s_auroraVideo = new(() => ResolveVideo("aurora.mp4", "Aurora"));
    private static readonly Lazy<VideoSource> s_sintelVideo = new(() => ResolveVideo("sintel.mp4", "Sintel"));
    private static readonly Lazy<VideoSource> s_bunnyVideo = new(() => ResolveVideo("big-buck-bunny.mp4", "Big Buck Bunny"));

    private static readonly Lazy<byte[]> s_harborWav = new(() => Synthesize(HarborLights));
    private static readonly Lazy<byte[]> s_kitesWav = new(() => Synthesize(PaperKites));
    private static readonly Lazy<byte[]> s_orbitWav = new(() => Synthesize(SlowOrbit));

    private static readonly Lazy<AudioSource> s_harborSource = new(() => AudioSource.FromBytes(s_harborWav.Value, "audio/wav"));
    private static readonly Lazy<AudioSource> s_kitesSource = new(() => AudioSource.FromBytes(s_kitesWav.Value, "audio/wav"));
    private static readonly Lazy<AudioSource> s_orbitSource = new(() => AudioSource.FromBytes(s_orbitWav.Value, "audio/wav"));

    public static VideoSource Aurora => s_auroraVideo.Value;
    public static VideoSource Sintel => s_sintelVideo.Value;
    public static VideoSource BigBuckBunny => s_bunnyVideo.Value;

    public static Bitmap? AuroraPoster => s_auroraPoster.Value;
    public static Bitmap? SintelPoster => s_sintelPoster.Value;
    public static Bitmap? BigBuckBunnyPoster => s_bunnyPoster.Value;

    public static VideoTextTrack AuroraCaptionsEn => s_auroraEn.Value;
    public static VideoTextTrack AuroraCaptionsEnDefault => s_auroraEnDefault.Value;
    public static VideoTextTrack AuroraCaptionsZhCn => s_auroraZhCn.Value;
    public static VideoTextTrack AuroraCaptionsZhTw => s_auroraZhTw.Value;
    public static VideoTextTrack AuroraChapters => s_auroraChapters.Value;

    public static AudioDemoTrack[] CreateAudioPlaylist() =>
    [
        new(
            "harbor",
            "Harbor lights",
            "Low Static",
            "Night ferry",
            "Minor arpeggio over a warm drone · 90 BPM · 22 kHz PCM WAV",
            TimeSpan.FromSeconds(LoopSeconds),
            s_harborWav.Value,
            s_harborSource.Value,
            DrawHarborCover),
        new(
            "kites",
            "Paper kites",
            "Low Static",
            "Night ferry",
            "Strummed I–V–vi–IV major chords · 104 BPM · 22 kHz PCM WAV",
            TimeSpan.FromSeconds(LoopSeconds),
            s_kitesWav.Value,
            s_kitesSource.Value,
            DrawKitesCover),
        new(
            "orbit",
            "Slow orbit",
            "Low Static",
            "Night ferry",
            "Held D minor pad with slow bell motif · 22 kHz PCM WAV",
            TimeSpan.FromSeconds(LoopSeconds),
            s_orbitWav.Value,
            s_orbitSource.Value,
            DrawOrbitCover),
    ];

    private static VideoSource ResolveVideo(string fileName, string displayName)
    {
        string direct = Path.Combine(AppContext.BaseDirectory, "Assets", "Video", fileName);
        if (File.Exists(direct))
        {
            return VideoSource.FromFile(direct, displayName);
        }

        // Walk upward for test / dev runs where cwd differs from bin output.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            string candidate = Path.Combine(dir.FullName, "samples", "AwA.Arc.Gallery", "Assets", "Video", fileName);
            if (File.Exists(candidate))
            {
                return VideoSource.FromFile(candidate, displayName);
            }
            dir = dir.Parent;
        }

        return VideoSource.FromBytes(new byte[] { 0, 1, 2, 3 }, "video/mp4", displayName);
    }

    private static Bitmap? DecodeEmbeddedPoster(string fileName)
    {
        var asm = typeof(MediaDemoAssets).Assembly;
        using var stream = asm.GetManifestResourceStream($"AwA.Arc.Gallery.Assets.Video.{fileName}");
        if (stream is null) return null;
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        try
        {
            return ImageDecoder.Decode(ms.ToArray());
        }
        catch
        {
            return null;
        }
    }

    private static VideoTextTrack LoadVttTrack(string fileName, VideoTextTrackKind kind, string label, string language, bool isDefault)
    {
        var asm = typeof(MediaDemoAssets).Assembly;
        using var stream = asm.GetManifestResourceStream($"AwA.Arc.Gallery.Assets.Video.{fileName}");
        if (stream is null)
        {
            return VideoTextTrack.FromText("WEBVTT\n", kind, label, language, isDefault);
        }
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return VideoTextTrack.FromText(reader.ReadToEnd(), kind, label, language, isDefault);
    }

    // ---- Synthesized 24-second musical loops (from TKCode.Arc.Gallery MediaPlayerDemoData) ----

    private delegate void Score(float[] samples);

    private static byte[] Synthesize(Score score)
    {
        var samples = new float[(int)(SampleRate * LoopSeconds)];
        score(samples);
        float peak = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float abs = MathF.Abs(samples[i]);
            if (abs > peak) peak = abs;
        }
        if (peak > 0f)
        {
            float gain = 0.6f / peak;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] *= gain;
            }
        }
        return WavFile.Encode(samples, SampleRate);
    }

    private static double Note(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

    private static void Pluck(float[] samples, double start, double frequency, double length, double level, double decay = 3.0)
    {
        int first = (int)(start * SampleRate);
        int count = (int)(length * SampleRate);
        for (int i = 0; i < count && first + i < samples.Length; i++)
        {
            double t = i / (double)SampleRate;
            double envelope = Math.Min(1.0, t / 0.005) * Math.Exp(-decay * t);
            double phase = 2.0 * Math.PI * frequency * t;
            double tone = Math.Sin(phase) + 0.3 * Math.Sin(2.0 * phase) + 0.12 * Math.Sin(3.0 * phase);
            samples[first + i] += (float)(level * envelope * tone);
        }
    }

    private static void Pad(float[] samples, double start, double frequency, double length, double level)
    {
        int first = (int)(start * SampleRate);
        int count = (int)(length * SampleRate);
        for (int i = 0; i < count && first + i < samples.Length; i++)
        {
            double t = i / (double)SampleRate;
            double envelope = Math.Min(1.0, t / 1.5) * Math.Min(1.0, (length - t) / 1.5);
            double wobble = 1.0 + 0.003 * Math.Sin(2.0 * Math.PI * 0.4 * t);
            double phase = 2.0 * Math.PI * frequency * wobble * t;
            samples[first + i] += (float)(level * envelope * (Math.Sin(phase) + 0.2 * Math.Sin(2.0 * phase)));
        }
    }

    private static void HarborLights(float[] samples)
    {
        int[][] chords = [[57, 60, 64, 69], [53, 57, 60, 65], [48, 52, 55, 60], [55, 59, 62, 67]];
        double step = 60.0 / 90.0 / 2.0;
        double bar = step * 8.0;
        for (int b = 0; b * bar < LoopSeconds; b++)
        {
            var chord = chords[b % chords.Length];
            Pad(samples, b * bar, Note(chord[0] - 12), bar, 0.18);
            for (int n = 0; n < 8; n++)
            {
                int pitch = chord[n < 4 ? n : 7 - n];
                Pluck(samples, b * bar + n * step, Note(pitch), 1.2, 0.32);
            }
        }
    }

    private static void PaperKites(float[] samples)
    {
        int[][] chords = [[60, 64, 67], [55, 59, 62], [57, 60, 64], [53, 57, 60]];
        double beat = 60.0 / 104.0;
        double bar = beat * 4.0;
        for (int b = 0; b * bar < LoopSeconds; b++)
        {
            var chord = chords[b % chords.Length];
            Pluck(samples, b * bar, Note(chord[0] - 24), bar, 0.4, 1.2);
            for (int n = 0; n < 4; n++)
            {
                double level = n == 0 ? 0.26 : 0.18;
                for (int k = 0; k < chord.Length; k++)
                {
                    Pluck(samples, b * bar + n * beat + k * 0.012, Note(chord[k] + 12), 0.9, level, 4.0);
                }
            }
        }
    }

    private static void SlowOrbit(float[] samples)
    {
        foreach (int pitch in new[] { 38, 50, 53, 57 })
        {
            Pad(samples, 0, Note(pitch), LoopSeconds, 0.12);
        }
        int[] bells = [74, 77, 81, 79, 77, 72];
        for (int i = 0; i * 2.0 < LoopSeconds; i++)
        {
            Pluck(samples, i * 2.0 + 0.5, Note(bells[i % bells.Length]), 2.2, 0.22, 1.6);
        }
    }

    // ---- Custom vector covers (ported from TKCode.Arc.Gallery MediaPlayerDemoData) ----

    private static Color Hex(uint rgb, float alpha = 1f) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

    private static void DrawHarborCover(DrawingContext dc, Rect b)
    {
        // Dusk sky gradient bands + dark harbor water + shoreline lamps with water reflections
        dc.FillRect(b, Hex(0x2B3350));
        dc.FillRect(new Rect(b.Left, b.Top + b.Height * 0.32f, b.Width, b.Height * 0.34f), Hex(0x7A5A6E));
        dc.FillRect(new Rect(b.Left, b.Top + b.Height * 0.52f, b.Width, b.Height * 0.16f), Hex(0xD99A7A));
        dc.FillRect(new Rect(b.Left, b.Top + b.Height * 0.64f, b.Width, b.Height * 0.36f), Hex(0x182032));
        dc.FillRect(new Rect(b.Left, b.Top + b.Height * 0.60f, b.Width, b.Height * 0.07f), Hex(0x2A2F45));
        float[] xs = [0.64f, 0.71f, 0.78f, 0.85f];
        foreach (float fx in xs)
        {
            float x = b.Left + b.Width * fx;
            dc.FillRect(new Rect(x - 1f, b.Top + b.Height * 0.68f, 2f, b.Height * 0.22f), Hex(0xF2C27A, 0.45f));
            dc.FillCircle(new Point(x, b.Top + b.Height * 0.60f), MathF.Max(1.6f, b.Width * 0.03f), Hex(0xFFD79A));
        }
    }

    private static void DrawKitesCover(DrawingContext dc, Rect b)
    {
        // Pale morning sky, sun, green field, and three colorful diamond kites
        dc.FillRect(b, Hex(0xBFD8EC));
        dc.FillRect(new Rect(b.Left, b.Top + b.Height * 0.45f, b.Width, b.Height * 0.40f), Hex(0xEAF1F4));
        dc.FillRect(new Rect(b.Left, b.Top + b.Height * 0.78f, b.Width, b.Height * 0.22f), Hex(0xA7C49A));
        dc.FillCircle(new Point(b.Left + b.Width * 0.80f, b.Top + b.Height * 0.24f), b.Height * 0.16f, Hex(0xFFF4D6));

        (float fx, float fy, uint color)[] kites =
        [
            (0.24f, 0.44f, 0xE0654F),
            (0.48f, 0.28f, 0xF2B33D),
            (0.68f, 0.50f, 0x3F7FBF),
        ];
        foreach (var (fx, fy, col) in kites)
        {
            float cx = b.Left + b.Width * fx;
            float cy = b.Top + b.Height * fy;
            float r = MathF.Max(4f, b.Height * 0.12f);
            dc.DrawLine(new Point(cx, cy + r), new Point(cx + r * 0.3f, b.Top + b.Height * 0.86f), Hex(0x6D7C8A), new Stroke(1f));
            var diamond = new PathBuilder();
            diamond.MoveTo(cx, cy - r);
            diamond.LineTo(cx + r * 0.72f, cy);
            diamond.LineTo(cx, cy + r * 1.25f);
            diamond.LineTo(cx - r * 0.72f, cy);
            diamond.Close();
            dc.FillPath(diamond.ToPath(), Hex(col));
        }
    }

    private static void DrawOrbitCover(DrawingContext dc, Rect b)
    {
        // Deep blue space with stars, ringed warm planet, and small pale moon
        dc.FillRect(b, Hex(0x11173A));
        (float sx, float sy)[] stars =
        [
            (0.14f, 0.18f), (0.28f, 0.76f), (0.82f, 0.22f), (0.88f, 0.68f), (0.18f, 0.52f), (0.64f, 0.15f),
        ];
        foreach (var (sx, sy) in stars)
        {
            dc.FillCircle(new Point(b.Left + b.Width * sx, b.Top + b.Height * sy), 1.3f, Hex(0xFFFFFF, 0.75f));
        }
        float cx = b.Left + b.Width * 0.5f;
        float cy = b.Top + b.Height * 0.52f;
        float pr = MathF.Min(b.Width, b.Height) * 0.28f;
        dc.FillCircle(new Point(cx, cy), pr, Hex(0xD97D70));
        dc.DrawLine(new Point(cx - pr * 1.55f, cy + pr * 0.18f), new Point(cx + pr * 1.55f, cy - pr * 0.18f), Hex(0xF5D9B8, 0.85f), new Stroke(MathF.Max(1.8f, pr * 0.18f)));
        dc.FillCircle(new Point(b.Left + b.Width * 0.78f, b.Top + b.Height * 0.28f), pr * 0.24f, Hex(0xC9D2F0));
    }
}
