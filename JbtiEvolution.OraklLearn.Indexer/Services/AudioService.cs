using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Buffers.Binary;

namespace JbtiEvolution.OraklLearn.Indexer.Services;

/// <summary>
/// Downloads audiobook MP3 content and extracts duration metadata without storing the file on disk.
/// </summary>
public sealed class AudioService(ILogger<AudioService> logger, CatalogStorageService storage)
{
    /// <summary>
    /// Downloads an MP3 from a URL and returns its calculated duration when frames can be parsed.
    /// </summary>
    public async Task<TimeSpan?> GetMp3DurationAsync(LogTracer tracer, string audioUrl)
    {
        if (string.IsNullOrWhiteSpace(audioUrl))
            return null;

        await using Stream stream = storage.ReadAudio(tracer, audioUrl);
        using MemoryStream memory = new();

        await stream.CopyToAsync(memory);
        memory.Position = 0;

        TimeSpan? duration = CalculateMp3Duration(memory);

        if (duration == null)
            logger.LogWarning("Audio duration could not be calculated for {AudioUrl}", audioUrl);

        return duration;
    }


    /// <summary>
    /// Calculates MP3 duration by summing the duration of parsed audio frames.
    /// </summary>
    private static TimeSpan? CalculateMp3Duration(Stream stream)
    {
        SkipId3v2Tag(stream);

        long totalMilliseconds = 0;
        byte[] headerBuffer = new byte[4];

        while (ReadExactlyOrEnd(stream, headerBuffer, 0, headerBuffer.Length) == headerBuffer.Length)
        {
            if (!IsMp3FrameHeader(headerBuffer))
            {
                ShiftLeft(headerBuffer);
                int next = stream.ReadByte();

                if (next < 0)
                    break;

                headerBuffer[3] = (byte)next;
                continue;
            }

            Mp3FrameInfo? frame = TryReadFrameInfo(headerBuffer);
            if (frame == null)
            {
                ShiftLeft(headerBuffer);
                int next = stream.ReadByte();

                if (next < 0)
                    break;

                headerBuffer[3] = (byte)next;
                continue;
            }

            totalMilliseconds += frame.DurationMilliseconds;
            int bytesToSkip = frame.FrameLength - headerBuffer.Length;

            if (bytesToSkip <= 0 || !SkipBytes(stream, bytesToSkip))
                break;
        }

        return totalMilliseconds > 0 ? TimeSpan.FromMilliseconds(totalMilliseconds) : null;
    }


    /// <summary>
    /// Skips an ID3v2 metadata tag when the MP3 stream starts with one.
    /// </summary>
    private static void SkipId3v2Tag(Stream stream)
    {
        byte[] header = new byte[10];
        int bytesRead = ReadExactlyOrEnd(stream, header, 0, header.Length);

        if (bytesRead < header.Length)
            return;

        if (header[0] != 'I' || header[1] != 'D' || header[2] != '3')
        {
            if (stream.CanSeek)
                stream.Position = 0;

            return;
        }

        int tagSize =
            ((header[6] & 0x7F) << 21) |
            ((header[7] & 0x7F) << 14) |
            ((header[8] & 0x7F) << 7) |
            (header[9] & 0x7F);

        bool hasFooter = (header[5] & 0x10) != 0;
        int bytesToSkip = tagSize + (hasFooter ? 10 : 0);
        SkipBytes(stream, bytesToSkip);
    }


    /// <summary>
    /// Parses an MP3 frame header into frame length and frame duration.
    /// </summary>
    private static Mp3FrameInfo? TryReadFrameInfo(byte[] header)
    {
        uint value = BinaryPrimitives.ReadUInt32BigEndian(header);

        int versionBits = (int)((value >> 19) & 0x3);
        int layerBits = (int)((value >> 17) & 0x3);
        int bitrateIndex = (int)((value >> 12) & 0xF);
        int sampleRateIndex = (int)((value >> 10) & 0x3);
        int padding = (int)((value >> 9) & 0x1);

        if (versionBits == 1 || layerBits == 0 || bitrateIndex is 0 or 15 || sampleRateIndex == 3)
            return null;

        MpegVersion version = versionBits switch
        {
            3 => MpegVersion.Version1,
            2 => MpegVersion.Version2,
            0 => MpegVersion.Version25,
            _ => MpegVersion.Version1
        };

        MpegLayer layer = layerBits switch
        {
            3 => MpegLayer.Layer1,
            2 => MpegLayer.Layer2,
            1 => MpegLayer.Layer3,
            _ => MpegLayer.Layer3
        };

        int bitrateKbps = GetBitrateKbps(version, layer, bitrateIndex);
        int sampleRate = GetSampleRate(version, sampleRateIndex);

        if (bitrateKbps <= 0 || sampleRate <= 0)
            return null;

        int samplesPerFrame = GetSamplesPerFrame(version, layer);
        int frameLength = GetFrameLength(version, layer, bitrateKbps, sampleRate, padding);
        long durationMilliseconds = (long)Math.Round(samplesPerFrame * 1000d / sampleRate);

        return frameLength > 0 ? new Mp3FrameInfo(frameLength, durationMilliseconds) : null;
    }


    /// <summary>
    /// Returns the MPEG bitrate in kilobits per second from version, layer, and bitrate index.
    /// </summary>
    private static int GetBitrateKbps(MpegVersion version, MpegLayer layer, int index)
    {
        int[] version1Layer1 = [0, 32, 64, 96, 128, 160, 192, 224, 256, 288, 320, 352, 384, 416, 448];
        int[] version1Layer2 = [0, 32, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384];
        int[] version1Layer3 = [0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320];
        int[] version2Layer1 = [0, 32, 48, 56, 64, 80, 96, 112, 128, 144, 160, 176, 192, 224, 256];
        int[] version2Layer23 = [0, 8, 16, 24, 32, 40, 48, 56, 64, 80, 96, 112, 128, 144, 160];

        return (version, layer) switch
        {
            (MpegVersion.Version1, MpegLayer.Layer1) => version1Layer1[index],
            (MpegVersion.Version1, MpegLayer.Layer2) => version1Layer2[index],
            (MpegVersion.Version1, MpegLayer.Layer3) => version1Layer3[index],
            (_, MpegLayer.Layer1) => version2Layer1[index],
            _ => version2Layer23[index]
        };
    }


    /// <summary>
    /// Returns the MPEG sample rate in hertz from version and sample-rate index.
    /// </summary>
    private static int GetSampleRate(MpegVersion version, int index)
    {
        int[] version1 = [44100, 48000, 32000];
        int[] version2 = [22050, 24000, 16000];
        int[] version25 = [11025, 12000, 8000];

        return version switch
        {
            MpegVersion.Version1 => version1[index],
            MpegVersion.Version2 => version2[index],
            _ => version25[index]
        };
    }


    /// <summary>
    /// Returns the number of PCM samples represented by one MPEG frame.
    /// </summary>
    private static int GetSamplesPerFrame(MpegVersion version, MpegLayer layer)
    {
        return layer switch
        {
            MpegLayer.Layer1 => 384,
            MpegLayer.Layer2 => 1152,
            MpegLayer.Layer3 when version == MpegVersion.Version1 => 1152,
            _ => 576
        };
    }


    /// <summary>
    /// Calculates the MPEG frame length in bytes.
    /// </summary>
    private static int GetFrameLength(MpegVersion version, MpegLayer layer, int bitrateKbps, int sampleRate, int padding)
    {
        int bitrate = bitrateKbps * 1000;

        if (layer == MpegLayer.Layer1)
            return ((12 * bitrate / sampleRate) + padding) * 4;

        int coefficient = layer == MpegLayer.Layer3 && version != MpegVersion.Version1 ? 72 : 144;
        return (coefficient * bitrate / sampleRate) + padding;
    }


    /// <summary>
    /// Returns whether four bytes look like the beginning of an MP3 frame header.
    /// </summary>
    private static bool IsMp3FrameHeader(byte[] header)
    {
        return header[0] == 0xFF && (header[1] & 0xE0) == 0xE0;
    }


    /// <summary>
    /// Shifts a four-byte sliding header buffer left by one byte.
    /// </summary>
    private static void ShiftLeft(byte[] buffer)
    {
        buffer[0] = buffer[1];
        buffer[1] = buffer[2];
        buffer[2] = buffer[3];
    }


    /// <summary>
    /// Reads and discards a fixed number of bytes from a stream.
    /// </summary>
    private static bool SkipBytes(Stream stream, int bytesToSkip)
    {
        byte[] buffer = new byte[Math.Min(bytesToSkip, 8192)];
        int remaining = bytesToSkip;

        while (remaining > 0)
        {
            int read = stream.Read(buffer, 0, Math.Min(buffer.Length, remaining));
            if (read == 0)
                return false;

            remaining -= read;
        }

        return true;
    }


    /// <summary>
    /// Reads exactly the requested byte count unless the stream ends first.
    /// </summary>
    private static int ReadExactlyOrEnd(Stream stream, byte[] buffer, int offset, int count)
    {
        int totalRead = 0;

        while (totalRead < count)
        {
            int read = stream.Read(buffer, offset + totalRead, count - totalRead);
            if (read == 0)
                break;

            totalRead += read;
        }

        return totalRead;
    }


    /// <summary>
    /// Parsed MP3 frame size and duration.
    /// </summary>
    private sealed record Mp3FrameInfo(int FrameLength, long DurationMilliseconds);


    /// <summary>
    /// Supported MPEG audio versions.
    /// </summary>
    private enum MpegVersion
    {
        Version1,
        Version2,
        Version25
    }

    /// <summary>
    /// Supported MPEG audio layers.
    /// </summary>
    private enum MpegLayer
    {
        Layer1,
        Layer2,
        Layer3
    }
}
