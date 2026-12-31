#:project ../Kanti.Net/Kanti.Net.csproj
#:project ../Kanti.Native.Windows/Kanti.Native.Windows.csproj
#:project ../Kanti.Native.Linux/Kanti.Native.Linux.csproj

// Checks that the native library of this OS loads and speaks. Needs no audio device.
using Kanti.Net;

using var wav = KantiTts.SynthesizeWav("Your coffee is ready.");
if (wav.Length <= KantiTts.SampleRate)
{
    throw new InvalidOperationException($"The WAV is too short: {wav.Length} bytes.");
}

Console.WriteLine($"OK: {wav.Length} bytes");
