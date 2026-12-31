using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Kanti.Net;

/// <summary>
/// English text to speech using the native Kanti Tiny engine (https://github.com/kantiai/kanti-tts).
/// Audio is 24 kHz, 16-bit, mono.
/// </summary>
public static unsafe partial class KantiTts
{
    public const int SampleRate = 24000;
    public const uint DefaultSeed = 0x5EED1234u;

    private const int WavHeaderSize = 44;

    // The engine silently drops text which does not fit its phoneme buffer, so long text is spoken in pieces.
    private const int MaxPieceLength = 200;

    private const int InitialSampleCapacity = 5 * SampleRate;

    // The engine keeps its state in static buffers, so only one call may run at a time.
    private static readonly Lock EngineLock = new();

    /// <summary>Speaks the text and returns a complete WAV file in memory.</summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    /// <returns>A pooled buffer containing the WAV file. Dispose it after use.</returns>
    public static PooledBuffer<byte> SynthesizeWav(string text, uint seed = DefaultSeed)
    {
        using var pcm = SynthesizePcm(text, seed);
        var data = MemoryMarshal.AsBytes(pcm.Span);     // little-endian, as WAV needs: the engine is x64 only

        var wav = new PooledBuffer<byte>(WavHeaderSize + data.Length);
        WriteHeader(wav.Extend(WavHeaderSize), data.Length);
        data.CopyTo(wav.Extend(data.Length));
        return wav;
    }

    /// <summary>
    /// Speaks the text and writes a complete WAV file to the stream, at its current position.
    /// The stream does not need to be seekable, and it is left open and positioned after the WAV data.
    /// </summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="destination">The writable stream to receive the WAV file. Writing begins at its current position.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    public static void SynthesizeWavToStream(string text, Stream destination, uint seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(destination);

        using var pcm = SynthesizePcm(text, seed);
        var data = MemoryMarshal.AsBytes(pcm.Span);

        Span<byte> header = stackalloc byte[WavHeaderSize];
        WriteHeader(header, data.Length);
        destination.Write(header);
        destination.Write(data);
    }

    /// <summary>Speaks the text and returns the raw samples.</summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    /// <returns>A pooled buffer containing 16-bit mono PCM samples at 24 kHz. Dispose it after use.</returns>
    public static PooledBuffer<short> SynthesizePcm(string text, uint seed = DefaultSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var samples = new PooledBuffer<short>(InitialSampleCapacity);
        var handle = GCHandle.Alloc(samples);
        try
        {
            lock (EngineLock)
            {
                foreach (var piece in Split(text))
                {
                    Speak(piece, seed, GCHandle.ToIntPtr(handle));
                }
            }

            if (samples.Length == 0)
            {
                throw new ArgumentException("The text contains nothing which can be spoken.", nameof(text));
            }

            return samples;
        }
        catch
        {
            samples.Dispose();
            throw;
        }
        finally
        {
            handle.Free();
        }
    }

    private static void Speak(string text, uint seed, nint user)
    {
        var utf8 = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetByteCount(text) + 1);
        try
        {
            var length = Encoding.UTF8.GetBytes(text, utf8);
            utf8[length] = 0;

            fixed (byte* pointer = utf8)
            {
                var sampleCount = Say(pointer, seed, &Sink, user);
                if (sampleCount < 0)
                {
                    throw new ArgumentException("The text could not be synthesized by the Kanti engine.", nameof(text));
                }
            }
        }
        catch (DllNotFoundException exception)
        {
            var platform = OperatingSystem.IsWindows() ? "Windows" : "Linux";
            throw new DllNotFoundException($"The native Kanti engine could not be loaded. Add a reference to Stef.Kanti.Native.{platform}.", exception);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(utf8);
        }
    }

    private static IEnumerable<string> Split(string text)
    {
        var rest = text.Trim();
        while (rest.Length > MaxPieceLength)
        {
            var head = rest.AsSpan(0, MaxPieceLength);
            var cut = LastBreak(head, ".!?");
            if (cut <= 0)
            {
                cut = LastBreak(head, ",;:");
            }

            if (cut <= 0)
            {
                cut = head.LastIndexOfAny(' ', '\n', '\t');
            }

            if (cut <= 0)
            {
                cut = MaxPieceLength;
            }

            yield return rest[..cut].TrimEnd();
            rest = rest[cut..].TrimStart();
        }

        if (rest.Length > 0)
        {
            yield return rest;
        }
    }

    // Position after the last mark which is followed by white space, so that numbers like 1.5 stay whole.
    private static int LastBreak(ReadOnlySpan<char> text, string marks)
    {
        for (var i = text.Length - 2; i >= 0; i--)
        {
            if (marks.Contains(text[i]) && char.IsWhiteSpace(text[i + 1]))
            {
                return i + 1;
            }
        }

        return -1;
    }

    private static void WriteHeader(Span<byte> header, int dataLength)
    {
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], WavHeaderSize - 8 + dataLength);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);                          // size of the format block
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);                           // PCM
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);                           // channels
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], SampleRate);                  // Sample rate
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], SampleRate * sizeof(short));  // bytes per second
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], sizeof(short));               // bytes per frame
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);                          // bits per sample
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], dataLength);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Sink(short* pcm, int count, nint user)
    {
        var samples = (PooledBuffer<short>)GCHandle.FromIntPtr(user).Target!;
        new ReadOnlySpan<short>(pcm, count).CopyTo(samples.Extend(count));
    }

    [LibraryImport("kanti", EntryPoint = "kt_say")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    private static partial int Say(byte* text, uint seed, delegate* unmanaged[Cdecl]<short*, int, nint, void> sink, nint user);
}
