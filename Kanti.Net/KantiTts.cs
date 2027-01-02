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
    /// <summary>
    /// The sample rate (24 kHz) used for audio processing.
    /// </summary>
    public const int SampleRate = 24000;

    /// <summary>
    /// The number of channels in the synthesized audio.
    /// </summary>
    public const int Channels = 1;

    /// <summary>
    /// The number of bits in each PCM sample.
    /// </summary>
    public const int BitsPerSample = 16;

    /// <summary>
    /// The engine's default random seed, which influences the generated audio.
    /// </summary>
    public const uint DefaultSeed = 0x5EED1234u;

    /// <summary>The default speaking speed multiplier.</summary>
    public const float DefaultSpeed = 1.0f;

    // The size, in bytes, of the WAVE file header.
    private const int WavHeaderSize = 44;

    // Long text is spoken in pieces to stay within the engine's phoneme buffer.
    private const int MaxPieceLength = 200;

    // The engine's internal buffers are pooled, so the first call may allocate more memory than subsequent calls.
    private const int InitialSampleCapacity = 5 * SampleRate;

    // The name of the native library containing the Kanti engine.
    private const string LibraryName = "kanti";

    // The engine keeps its state in static buffers, so only one call may run at a time.
    private static readonly Lock EngineLock = new();

    /// <summary>
    /// Retrieves the Kanti TTS library version.
    /// </summary>
    /// <returns>The Kanti TTS library version.</returns>
    public static string Version() => Marshal.PtrToStringUTF8(KantiVersion())
        ?? throw new InvalidOperationException("The native Kanti engine returned a null version.");

    /// <summary>Speaks the text and returns a complete WAV file in memory.</summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    /// <returns>A pooled buffer containing the WAV file. Dispose it after use.</returns>
    public static PooledBuffer<byte> SynthesizeWav(string text, uint seed = DefaultSeed) => SynthesizeWav(text, DefaultSpeed, seed);

    /// <summary>Speaks the text at the specified speed and returns a complete WAV file in memory.</summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="speed">A finite speed multiplier: 1 is normal, positive values are clamped to 0.5–2, and zero or less means normal speed.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    /// <returns>A pooled buffer containing the WAV file. Dispose it after use.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="speed"/> is not finite.</exception>
    public static PooledBuffer<byte> SynthesizeWav(string text, float speed, uint seed = DefaultSeed)
    {
        using var pcm = SynthesizePcm(text, speed, seed);
        var data = MemoryMarshal.AsBytes(pcm.Span); // little-endian, as WAV needs: the engine is x64 only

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
    public static void SynthesizeWavToStream(string text, Stream destination, uint seed = DefaultSeed) =>
        SynthesizeWavToStream(text, destination, DefaultSpeed, seed);

    /// <summary>Speaks the text at the specified speed and writes a complete WAV file to the stream.</summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="destination">The writable stream to receive the WAV file at its current position. It is left open and need not be seekable.</param>
    /// <param name="speed">A finite speed multiplier: 1 is normal, positive values are clamped to 0.5–2, and zero or less means normal speed.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="speed"/> is not finite.</exception>
    public static void SynthesizeWavToStream(string text, Stream destination, float speed, uint seed = DefaultSeed)
    {
        ArgumentNullException.ThrowIfNull(destination);

        using var pcm = SynthesizePcm(text, speed, seed);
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
    public static PooledBuffer<short> SynthesizePcm(string text, uint seed = DefaultSeed) => SynthesizePcm(text, DefaultSpeed, seed);

    /// <summary>Speaks the text at the specified speed and returns the raw samples.</summary>
    /// <param name="text">The English text to synthesize. It must not be null, empty, or whitespace.</param>
    /// <param name="speed">A finite speed multiplier: 1 is normal, positive values are clamped to 0.5–2, and zero or less means normal speed.</param>
    /// <param name="seed">The engine's random seed, which influences the generated audio. Defaults to <see cref="DefaultSeed"/>.</param>
    /// <returns>A pooled buffer containing 16-bit mono PCM samples at 24 kHz. Dispose it after use.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="speed"/> is not finite.</exception>
    public static PooledBuffer<short> SynthesizePcm(string text, float speed, uint seed = DefaultSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        if (!float.IsFinite(speed))
        {
            throw new ArgumentOutOfRangeException(nameof(speed), speed, "Speed must be finite.");
        }

        var samples = new PooledBuffer<short>(InitialSampleCapacity);
        var handle = GCHandle.Alloc(samples);
        try
        {
            lock (EngineLock)
            {
                var rest = text.AsSpan().Trim();
                var user = GCHandle.ToIntPtr(handle);

                while (!rest.IsEmpty)
                {
                    Speak(NextPiece(ref rest), speed, seed, user);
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

    private static void Speak(ReadOnlySpan<char> text, float speed, uint seed, nint user)
    {
        var utf8 = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetByteCount(text) + 1);
        try
        {
            KantiSpeed(speed);
            var length = Encoding.UTF8.GetBytes(text, utf8);
            utf8[length] = 0;

            fixed (byte* pointer = utf8)
            {
                var sampleCount = KantiSay(pointer, seed, &Sink, user);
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

    internal static ReadOnlySpan<char> NextPiece(ref ReadOnlySpan<char> rest)
    {
        if (rest.Length <= MaxPieceLength)
        {
            var last = rest;
            rest = [];
            return last;
        }

        var head = rest[..MaxPieceLength];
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

        var piece = rest[..cut].TrimEnd();
        rest = rest[cut..].TrimStart();
        return piece;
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
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16); // size of the format block
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], Channels); // channels
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], SampleRate); // sample rate
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], SampleRate * Channels * BitsPerSample / 8); // bytes per second
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], Channels * BitsPerSample / 8); // bytes per frame
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], BitsPerSample); // bits per sample
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], dataLength);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void Sink(short* pcm, int count, nint user)
    {
        var samples = (PooledBuffer<short>)GCHandle.FromIntPtr(user).Target!;
        new ReadOnlySpan<short>(pcm, count).CopyTo(samples.Extend(count));
    }

    [LibraryImport(LibraryName, EntryPoint = "kt_say")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    private static partial int KantiSay(byte* text, uint seed, delegate* unmanaged[Cdecl]<short*, int, nint, void> sink, nint user);

    [LibraryImport(LibraryName, EntryPoint = "kt_speed")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    private static partial void KantiSpeed(float speed);

    [LibraryImport(LibraryName, EntryPoint = "kanti_net_version")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    private static partial IntPtr KantiVersion();
}