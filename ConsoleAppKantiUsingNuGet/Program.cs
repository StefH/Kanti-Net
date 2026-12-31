using System.ComponentModel;
using System.Diagnostics;
using CSCore;
using CSCore.Codecs.WAV;
using CSCore.SoundOut;
using Kanti.Net;

// Console.WriteLine($"Kanti TTS version: {KantiTts.Version()}");

var text = args.Length > 0 ? string.Join(' ', args) : "Hello, I am Kanti, a tiny voice that lives on a chip.";

if (OperatingSystem.IsWindows())
{
    await PlayOnWindowsAsync(text);
}
else
{
    PlayOnLinux(text);
}

static async Task PlayOnWindowsAsync(string text)
{
    using var wav = KantiTts.SynthesizeWav(text);
    using var stream = new MemoryStream(wav.Segment.Array!, wav.Segment.Offset, wav.Segment.Count, writable: false);
    using var waveSource = new WaveFileReader(stream);

    using ISoundOut soundOut = WasapiOut.IsSupportedOnCurrentPlatform ? new WasapiOut() : new DirectSoundOut();

    Console.WriteLine("Length = {0}", waveSource.GetLength());

    soundOut.Initialize(waveSource);
    soundOut.Play();

    while (soundOut.PlaybackState == PlaybackState.Playing)
    {
        Console.WriteLine("GetPosition = {0}", waveSource.GetPosition());
        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    soundOut.WaitForStopped();
}

// CSCore is Windows only, so on Linux the WAV is piped to ALSA's aplay.
static void PlayOnLinux(string text)
{
    using var wav = new MemoryStream();
    KantiTts.SynthesizeWavToStream(text, wav);
    wav.Position = 0;

    try
    {
        using var player = Process.Start(new ProcessStartInfo("aplay", ["-q", "-"]) { RedirectStandardInput = true })!;
        wav.CopyTo(player.StandardInput.BaseStream);
        player.StandardInput.Close();
        player.WaitForExit();
    }
    catch (Win32Exception)
    {
        File.WriteAllBytes("kanti.wav", wav.ToArray());
        Console.WriteLine("aplay is not installed (package alsa-utils), so the audio is saved to kanti.wav.");
    }
}
