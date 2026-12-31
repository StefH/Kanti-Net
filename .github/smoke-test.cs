#:project ../Kanti.Net/Kanti.Net.csproj
#:project ../Kanti.Native.Windows/Kanti.Native.Windows.csproj
#:project ../Kanti.Native.Linux/Kanti.Native.Linux.csproj

// Checks that the native library of this OS loads and speaks. Needs no audio device.
using System.Buffers.Binary;
using Kanti.Net;

var version = KantiTts.Version();
if (string.IsNullOrEmpty(version))
{
    throw new InvalidOperationException("The Kanti engine returned a null or empty version.");
}

Console.WriteLine($"Kanti TTS version: {version}");
using var wav = KantiTts.SynthesizeWav("Your coffee is ready.");
if (wav.Length <= KantiTts.SampleRate)
{
    throw new InvalidOperationException($"The WAV is too short: {wav.Length} bytes.");
}

var header = wav.Span;
if (KantiTts.Channels != 1 || KantiTts.BitsPerSample != 16 ||
    BinaryPrimitives.ReadInt16LittleEndian(header[22..]) != KantiTts.Channels ||
    BinaryPrimitives.ReadInt32LittleEndian(header[24..]) != KantiTts.SampleRate ||
    BinaryPrimitives.ReadInt32LittleEndian(header[28..]) != KantiTts.SampleRate * KantiTts.Channels * KantiTts.BitsPerSample / 8 ||
    BinaryPrimitives.ReadInt16LittleEndian(header[32..]) != KantiTts.Channels * KantiTts.BitsPerSample / 8 ||
    BinaryPrimitives.ReadInt16LittleEndian(header[34..]) != KantiTts.BitsPerSample)
{
    throw new InvalidOperationException("The WAV format does not match the advertised audio format.");
}

Console.WriteLine($"OK: {wav.Length} bytes");