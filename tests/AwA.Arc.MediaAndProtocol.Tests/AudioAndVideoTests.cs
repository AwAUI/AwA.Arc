using System.Text;
using AwA.Arc.Audio;
using AwA.Arc.Video;
using AwAUI;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class AudioAndVideoTests
{
    [Fact]
    public async Task WavFileAndSimulatedAudioPlayer_RoundTripDurationAndPlayback()
    {
        const int sampleRate = 16000;
        var samples = new float[sampleRate * 2]; // 2 seconds mono
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = MathF.Sin(2f * MathF.PI * 440f * i / sampleRate) * 0.5f;
        }

        byte[] wav = WavFile.Encode(samples, sampleRate, channels: 1);
        var duration = WavFile.TryGetDuration(wav);
        Assert.NotNull(duration);
        Assert.InRange(duration!.Value.TotalSeconds, 1.99, 2.01);

        using var player = ArcAudio.CreatePlayer();
        Assert.Equal(AudioPlaybackState.Idle, player.State);

        await player.LoadAsync(AudioSource.FromBytes(wav));
        Assert.Equal(AudioPlaybackState.Paused, player.State);
        Assert.InRange(player.Duration.TotalSeconds, 1.99, 2.01);

        player.Volume = 0.75;
        player.IsMuted = true;
        player.Seek(TimeSpan.FromSeconds(1.25));
        Assert.InRange(player.Position.TotalSeconds, 1.24, 1.26);

        player.Play();
        Assert.Equal(AudioPlaybackState.Playing, player.State);
        player.Pause();
        Assert.Equal(AudioPlaybackState.Paused, player.State);
    }

    [Fact]
    public void AudioPlayerControl_HeadlessRenderAndToggleControls()
    {
        byte[] wav = WavFile.Encode(new float[8000], 8000);
        using var host = new MediaProtocolHost(640f, 300f);
        var playerControl = new AudioPlayer
        {
            Source = AudioSource.FromBytes(wav),
            Title = "Demo Tone",
            Subtitle = "440 Hz PCM",
            Width = 460f,
        };
        host.Mount(playerControl);

        Assert.NotNull(host.FindBySlot("arc-audio-player"));
        var playBtn = host.FindBySlot("arc-audio-play");
        Assert.NotNull(playBtn);
        host.Click(playBtn!);
        Assert.Equal(AudioPlaybackState.Playing, playerControl.ActivePlayer.State);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void VideoCaptionParserAndChapters_ParseWebVttSrtAndNavigate()
    {
        const string vtt = """
        WEBVTT

        00:00:01.000 --> 00:00:04.500 align:start
        <b>Hello</b> <i>World</i>

        00:00:05.000 --> 00:00:09.000
        <v Narrator>Second cue
        """;

        var vttResult = VideoCaptionParser.Parse(vtt);
        Assert.Equal(2, vttResult.Cues.Count);
        Assert.Equal("Hello World", vttResult.Cues[0].Text);
        Assert.Equal(VideoCueAlign.Start, vttResult.Cues[0].Align);
        Assert.Contains(vttResult.Cues[0].Runs, r => r.IsBold && r.Text == "Hello");
        Assert.Contains(vttResult.Cues[1].Runs, r => r.Voice == "Narrator");

        const string srt = """
        1
        00:00:00,000 --> 00:00:15,000
        Intro

        2
        00:00:15,000 --> 00:00:40,000
        Architecture

        3
        00:00:40,000 --> 00:01:00,000
        Summary
        """;

        var srtResult = VideoCaptionParser.Parse(srt);
        Assert.Equal(3, srtResult.Cues.Count);
        Assert.Equal("Architecture", VideoChapters.At(srtResult.Cues, TimeSpan.FromSeconds(20))?.Text);
        Assert.Equal(TimeSpan.FromSeconds(40), VideoChapters.NextStart(srtResult.Cues, TimeSpan.FromSeconds(20)));
        Assert.Equal(TimeSpan.FromSeconds(15), VideoChapters.PreviousStart(srtResult.Cues, TimeSpan.FromSeconds(20)));
        Assert.Equal(TimeSpan.FromSeconds(0), VideoChapters.PreviousStart(srtResult.Cues, TimeSpan.FromSeconds(15.5)));

        // UTF-8 BOM decoding
        byte[] bomBytes = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("WEBVTT\n\n00:00:00.000 --> 00:00:02.000\nOK")];
        Assert.Single(VideoCaptionParser.Parse(VideoCaptionParser.Decode(bomBytes)).Cues);
    }

    [Fact]
    public async Task VideoPlayerAndSurface_HeadlessSoftwareRenderWithCaptionsAndChapters()
    {
        var captionTrack = VideoTextTrack.FromText(
            "WEBVTT\n\n00:00:00.000 --> 00:00:10.000\n<b>Welcome</b> to AwA.Arc.Video",
            VideoTextTrackKind.Captions,
            label: "English",
            language: "en",
            isDefault: true);

        var chapterTrack = VideoTextTrack.FromText(
            "1\n00:00:00,000 --> 00:00:25,000\nOpening\n\n2\n00:00:25,000 --> 00:01:00,000\nDeep Dive",
            VideoTextTrackKind.Chapters,
            label: "Chapters");

        using var simPlayer = ArcVideo.CreatePlayer();
        await simPlayer.LoadAsync(VideoSource.FromBytes(new byte[] { 0, 1, 2, 3 }, "video/mp4", "demo.mp4"));
        simPlayer.Seek(TimeSpan.FromSeconds(5));

        var control = new VideoPlayer
        {
            Player = simPlayer,
            TextTracks = [captionTrack, chapterTrack],
            Width = 640f,
            Height = 360f,
        };

        using var host = new MediaProtocolHost(800f, 520f);
        host.Mount(control);

        Assert.NotNull(host.FindBySlot("arc-video-player"));
        Assert.NotNull(host.FindBySlot("arc-video-surface"));
        Assert.NotNull(host.FindBySlot("arc-video-captions"));
        Assert.Equal("Opening", control.CurrentChapter?.Text);

        control.NextChapter();
        host.Frame();
        Assert.Equal("Deep Dive", control.CurrentChapter?.Text);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 100000);
    }
}
