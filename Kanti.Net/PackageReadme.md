# Stef.Kanti.Net

.NET wrapper for the [Kanti Tiny](https://github.com/kantiai/kanti-tts) English text-to-speech engine. It produces 24 kHz, 16-bit mono audio.

## Usage

Install `Stef.Kanti.Net` and the native package for your platform: `Stef.Kanti.Native.Windows` for Windows x64, `Stef.Kanti.Native.Linux` for Linux x64 and ARM64 (glibc), or both. These are community packages, not official Kanti AI packages.

```csharp
using System.IO;
using Kanti.Net;

using var wav = KantiTts.SynthesizeWav("Your coffee is ready.");
using var output = File.Create("coffee.wav");
output.Write(wav.Span);
```

The returned buffer is pooled; dispose it when finished and do not use its contents afterward. To write directly to a stream instead:

```csharp
using var file = File.Create("coffee.wav");
KantiTts.SynthesizeWavToStream("Your coffee is ready.", file, speed: 1.25f);
```

All synthesis methods accept an optional per-call speed multiplier. Normal speed is `1.0f`; positive values are clamped to `0.5f`–`2.0f`, and zero or negative values use normal speed. Non-finite values are rejected.

## License

Apache-2.0. See the [project](https://github.com/StefH/Kanti-Net) for source and license information. The native packages include the upstream notices and CMU dictionary license.


## Sponsors

[Entity Framework Extensions](https://entityframework-extensions.net/?utm_source=StefH) and [Dapper Plus](https://dapper-plus.net/?utm_source=StefH) are major sponsors and proud to contribute to the development of **Stef.Kanti.Net**.

[![Entity Framework Extensions](https://raw.githubusercontent.com/StefH/resources/main/sponsor/entity-framework-extensions-sponsor.png)](https://entityframework-extensions.net/bulk-insert?utm_source=StefH)

[![Dapper Plus](https://raw.githubusercontent.com/StefH/resources/main/sponsor/dapper-plus-sponsor.png)](https://dapper-plus.net/bulk-insert?utm_source=StefH)
