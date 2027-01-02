#:project ../Kanti.Net/Kanti.Net.csproj
#:project ../Kanti.Native.Windows/Kanti.Native.Windows.csproj
#:project ../Kanti.Native.Linux/Kanti.Native.Linux.csproj
#:package NAudio@3.4.0

// Checks that the native library of this OS loads and speaks. Needs no audio device.
using System;
using Kanti.Net;
using NAudio.Wave;

const string text = "Your coffee is ready.";

TestVersion();
TestWav(text);
TestSpeed(text);
await TestSpeedIsolationAsync(text);

static void TestVersion()
{
    var version = KantiTts.Version();
    if (string.IsNullOrEmpty(version))
    {
        throw new InvalidOperationException("The Kanti engine returned a null or empty version.");
    }

    Console.WriteLine($"Kanti TTS version: {version}");
}

static void TestWav(string text)
{
    using var wav = KantiTts.SynthesizeWav(text);
    if (wav.Length <= KantiTts.SampleRate)
    {
        throw new InvalidOperationException($"The WAV is too short: {wav.Length} bytes.");
    }

    using var wavStream = new MemoryStream(wav.Segment.Array!, wav.Segment.Offset, wav.Segment.Count, writable: false);
    using var reader = new WaveFileReader(wavStream);
    var format = reader.WaveFormat;
    if (format.Encoding != WaveFormatEncoding.Pcm || format.Channels != 1 || format.BitsPerSample != 16 ||
        format.SampleRate != KantiTts.SampleRate || format.Channels != KantiTts.Channels ||
        format.BitsPerSample != KantiTts.BitsPerSample ||
        format.AverageBytesPerSecond != KantiTts.SampleRate * KantiTts.Channels * KantiTts.BitsPerSample / 8 ||
        format.BlockAlign != KantiTts.Channels * KantiTts.BitsPerSample / 8 || reader.Length != wav.Length - 44)
    {
        throw new InvalidOperationException("The WAV format does not match the advertised audio format.");
    }

    Console.WriteLine($"OK: {wav.Length} bytes");
}

static void TestSpeed(string text)
{
    using var normal = KantiTts.SynthesizePcm(text);
    using var slow = KantiTts.SynthesizePcm(text, speed: 0.5f);
    using var fast = KantiTts.SynthesizePcm(text, speed: 2f);
    using var normalAfterFast = KantiTts.SynthesizePcm(text);
    if (slow.Length <= normal.Length || fast.Length >= normal.Length || !normal.Span.SequenceEqual(normalAfterFast.Span))
    {
        throw new InvalidOperationException("Speaking speed or default speed isolation failed.");
    }

    using var belowMinimum = KantiTts.SynthesizePcm(text, speed: 0.1f);
    using var aboveMaximum = KantiTts.SynthesizePcm(text, speed: 3f);
    using var nonPositive = KantiTts.SynthesizePcm(text, speed: 0f);
    using var negative = KantiTts.SynthesizePcm(text, speed: -1f);
    if (!slow.Span.SequenceEqual(belowMinimum.Span) || !fast.Span.SequenceEqual(aboveMaximum.Span) ||
        !normal.Span.SequenceEqual(nonPositive.Span) || !normal.Span.SequenceEqual(negative.Span))
    {
        throw new InvalidOperationException("Speaking speed clamping failed.");
    }

    using var seeded = KantiTts.SynthesizePcm(text, 123);
    using var explicitSeeded = KantiTts.SynthesizePcm(text, speed: 1f, seed: 123);
    if (!seeded.Span.SequenceEqual(explicitSeeded.Span))
    {
        throw new InvalidOperationException("The existing positional seed overload changed behavior.");
    }

    using var fastWav = KantiTts.SynthesizeWav(text, speed: 2f);
    using var stream = new MemoryStream();
    KantiTts.SynthesizeWavToStream(text, stream, speed: 2f);
    if (!fastWav.Span.SequenceEqual(stream.ToArray()) || fastWav.Length != 44 + fast.Length * sizeof(short))
    {
        throw new InvalidOperationException("WAV and stream synthesis did not use the requested speed.");
    }

    Console.WriteLine("OK: speaking speed");
}

static async Task TestSpeedIsolationAsync(string text)
{
    var longText = string.Join(' ', Enumerable.Repeat(text, 5));
    using var longSlow = KantiTts.SynthesizePcm(longText, speed: 0.5f);
    using var longFast = KantiTts.SynthesizePcm(longText, speed: 2f);
    var concurrentSlow = Task.Run(() => KantiTts.SynthesizePcm(longText, speed: 0.5f));
    var concurrentFast = Task.Run(() => KantiTts.SynthesizePcm(longText, speed: 2f));
    await Task.WhenAll(concurrentSlow, concurrentFast);
    using var concurrentSlowResult = concurrentSlow.Result;
    using var concurrentFastResult = concurrentFast.Result;
    if (longSlow.Length <= longFast.Length || !longSlow.Span.SequenceEqual(concurrentSlowResult.Span) ||
        !longFast.Span.SequenceEqual(concurrentFastResult.Span))
    {
        throw new InvalidOperationException("Speaking speed was not isolated across concurrent or multi-piece calls.");
    }

    Console.WriteLine("OK: speaking speed isolation");
}