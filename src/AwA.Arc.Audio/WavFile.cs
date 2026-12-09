using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Buffers.Binary;

namespace AwA.Arc.Audio;

/// <summary>Reads the length of a RIFF WAVE file and writes 16-bit PCM WAVE files (for generated demo audio).</summary>
public static class WavFile
{
    /// <summary>The playing time of a PCM WAVE file, or null when <paramref name="data"/> is not one.</summary>
    public static TimeSpan? TryGetDuration(ReadOnlySpan<byte> data)
    {
        if (data.Length < 12 || !data[..4].SequenceEqual("RIFF"u8) || !data.Slice(8, 4).SequenceEqual("WAVE"u8))
        {
            return null;
        }
        var byteRate = 0;
        var offset = 12;
        while (offset + 8 <= data.Length)
        {
            var id = data.Slice(offset, 4);
            var size = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset + 4, 4)), int.MaxValue);
            var body = offset + 8;
            if (id.SequenceEqual("fmt "u8) && body + 12 <= data.Length)
            {
                byteRate = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(body + 8, 4));
            }
            else if (id.SequenceEqual("data"u8))
            {
                if (byteRate <= 0)
                {
                    return null;
                }
                var length = Math.Min(size, data.Length - body);
                return TimeSpan.FromSeconds((double)length / byteRate);
            }
            offset = body + size + (size & 1);
        }
        return null;
    }

    /// <summary>Encodes samples in -1..1 (interleaved when <paramref name="channels"/> is above 1) as a 16-bit PCM WAVE file.</summary>
    public static byte[] Encode(ReadOnlySpan<float> samples, int sampleRate, int channels = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(channels, 1);
        var dataLength = samples.Length * 2;
        var bytes = new byte[44 + dataLength];
        var span = bytes.AsSpan();
        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], 36 + dataLength);
        "WAVE"u8.CopyTo(span[8..]);
        "fmt "u8.CopyTo(span[12..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], (short)channels);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], sampleRate * channels * 2);
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], (short)(channels * 2));
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataLength);
        for (var i = 0; i < samples.Length; i++)
        {
            var value = Math.Clamp(samples[i], -1f, 1f);
            BinaryPrimitives.WriteInt16LittleEndian(span[(44 + i * 2)..], (short)Math.Round(value * short.MaxValue));
        }
        return bytes;
    }

    /// <summary>
    /// Computes normalized RMS/peak envelope bars (0..1) across a 16-bit PCM WAVE buffer
    /// for rendering an authentic waveform scrubber. Returns null if <paramref name="data"/> is not 16-bit PCM WAV.
    /// </summary>
    public static float[]? ComputePeaks(ReadOnlySpan<byte> data, int barCount = 48)
    {
        if (barCount <= 0 || data.Length < 44 || !data[..4].SequenceEqual("RIFF"u8) || !data.Slice(8, 4).SequenceEqual("WAVE"u8))
        {
            return null;
        }

        short bitsPerSample = 0;
        int offset = 12;
        ReadOnlySpan<byte> pcm = default;
        while (offset + 8 <= data.Length)
        {
            var id = data.Slice(offset, 4);
            int size = (int)Math.Min(BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset + 4, 4)), int.MaxValue);
            int body = offset + 8;
            if (id.SequenceEqual("fmt "u8) && body + 16 <= data.Length)
            {
                bitsPerSample = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(body + 14, 2));
            }
            else if (id.SequenceEqual("data"u8))
            {
                int len = Math.Min(size, data.Length - body);
                if (len > 0) pcm = data.Slice(body, len);
                break;
            }
            offset = body + size + (size & 1);
        }

        if (bitsPerSample != 16 || pcm.Length < 2)
        {
            return null;
        }

        int totalSamples = pcm.Length / 2;
        var peaks = new float[barCount];
        float maxPeak = 1e-4f;
        for (int b = 0; b < barCount; b++)
        {
            int start = (int)((long)b * totalSamples / barCount);
            int end = (int)((long)(b + 1) * totalSamples / barCount);
            if (end <= start) end = Math.Min(start + 1, totalSamples);
            int step = Math.Max(1, (end - start) / 64);
            double sumSq = 0;
            int count = 0;
            float localMax = 0f;
            for (int i = start; i < end; i += step)
            {
                float s = MathF.Abs(BinaryPrimitives.ReadInt16LittleEndian(pcm.Slice(i * 2, 2)) / 32768f);
                sumSq += s * s;
                if (s > localMax) localMax = s;
                count++;
            }
            float rms = count > 0 ? MathF.Sqrt((float)(sumSq / count)) : 0f;
            float val = rms * 0.65f + localMax * 0.35f;
            peaks[b] = val;
            if (val > maxPeak) maxPeak = val;
        }

        for (int b = 0; b < barCount; b++)
        {
            peaks[b] = Math.Clamp(peaks[b] / maxPeak, 0.12f, 1f);
        }
        return peaks;
    }
}
