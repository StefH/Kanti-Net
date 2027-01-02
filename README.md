# Stef.Kanti.Net

![Logo](resources/logo.png)

A community .NET wrapper around the [Kanti Tiny](https://github.com/kantiai/kanti-tts) text-to-speech engine (English only).


## Examples
```csharp
using var wav = KantiTts.SynthesizeWav("Your coffee is ready."); // 24 kHz, 16-bit, mono WAV
using var pcm = KantiTts.SynthesizePcm("Your coffee is ready."); // raw samples
using var faster = KantiTts.SynthesizeWav("Your coffee is ready.", speed: 1.25f);
```

The optional speed multiplier is available on WAV, PCM and stream synthesis. `1.0f` is normal speed;
positive values are clamped to `0.5f`–`2.0f`, and zero or negative values use normal speed. Non-finite values are rejected.
Speed is applied per call and does not change the default for later calls.

The buffers are rented from `ArrayPool<T>.Shared`. Read them through `Span`, `Memory` or `Segment` and dispose them
when done. Do not use the underlying array beyond `Length`, or after disposing.

To write the WAV directly to a stream, for example a file:

```csharp
using var file = File.Create("coffee.wav");
KantiTts.SynthesizeWavToStream("Your coffee is ready.", file);
```

## Platforms

`Kanti.Net.Kanti.Net` contains only managed code. Install the native package(s) for the platforms you target; these are community packages and can be used together.

```bash
dotnet add package Stef.Kanti.Net
dotnet add package Stef.Kanti.Native.Windows   # Windows x64
dotnet add package Stef.Kanti.Native.Linux     # Linux x64 and ARM64 (glibc)
```

| Name | NuGet | Platform | Native library |
|:-----|:------|:---------|:---------------|
| `Stef.Kanti.Net` | [![NuGet](https://img.shields.io/nuget/v/Stef.Kanti.Net)](https://www.nuget.org/packages/Stef.Kanti.Net) | Managed wrapper | — |
| `Stef.Kanti.Native.Windows` | [![NuGet](https://img.shields.io/nuget/v/Stef.Kanti.Native.Windows)](https://www.nuget.org/packages/Stef.Kanti.Native.Windows) | Windows x64 | `runtimes/win-x64/native/kanti.dll` |
| `Stef.Kanti.Native.Linux` | [![NuGet](https://img.shields.io/nuget/v/Stef.Kanti.Native.Linux)](https://www.nuget.org/packages/Stef.Kanti.Native.Linux) | Linux x64 and ARM64 (glibc) | `runtimes/linux-x64/native/libkanti.so`, `runtimes/linux-arm64/native/libkanti.so` |


## Running the sample

From the solution folder, on Windows:

```bash
dotnet run --project ConsoleAppKanti -- "Your coffee is ready."
```

On Linux through WSL:

```bash
wsl -e dotnet run --project ConsoleAppKanti -- "Hello from Linux."
```

`ConsoleAppKantiUsingNuGet` is the equivalent example using the latest NuGet packages instead of project references.

```bash
dotnet run --project ConsoleAppKantiUsingNuGet -- "Your coffee is ready."
```

The NuGet example is kept outside the solution so solution builds do not depend on packages that have not yet been published.

Linux needs the .NET 10 SDK and `aplay` (`sudo apt install dotnet-sdk-10.0 alsa-utils` on Ubuntu 24.04); without
`aplay` the audio is saved to `kanti.wav`. WSL has no sound card, so to hear it also run
`sudo apt install libasound2-plugins` and put these lines in `/etc/asound.conf`:

```
pcm.!default { type pulse }
ctl.!default { type pulse }
```


## Building

The native projects compile `native\engine`:

- `Kanti.Native.Windows` can only be built on Windows, with the MSVC C++ build tools
  (Visual Studio workload "Desktop development with C++").
- `Kanti.Native.Linux` builds the x64 library using a glibc GCC compiler. On Windows it uses the default WSL distribution.
  The ARM64 library is built only by GitHub Actions on Linux; it is skipped on Windows and during local Linux builds.
  Linux CI needs compilers for both architectures: `gcc` and `gcc-aarch64-linux-gnu` on Ubuntu x64, or
  `gcc` and `gcc-x86-64-linux-gnu` on Ubuntu ARM64. Packing the Linux package requires Linux GitHub Actions
  and both native libraries; local builds do not produce an ARM64 library for project references.

When a machine cannot build a required library, the build warns and leaves it out. `dotnet pack` fails if a required library is unavailable.
The Linux libraries require a glibc at least as new as the functions used from the compiler's target sysroot, so build
releases with a sysroot compatible with the oldest distribution you support.


## Updating the native engine

`native\update.cmd` (Windows) or `native/update.sh` (Linux) fetches the engine sources and license files from GitHub (needs `git`) and writes the commit
they come from to `native\COMMIT`. Rebuild afterwards.


## License

This project and its NuGet packages are licensed under [Apache-2.0](../LICENSE).

`native\engine` is an unmodified copy of `engine` from kanti-tts.
It is licensed under Apache-2.0; ship `native\LICENSE`, `native\NOTICE` and `native\CMUDICT-LICENSE` with your product
(the build copies them to `licenses\<native project name>` in the output folder).


## Sponsors

[Entity Framework Extensions](https://entityframework-extensions.net/?utm_source=StefH) and [Dapper Plus](https://dapper-plus.net/?utm_source=StefH) are major sponsors and proud to contribute to the development of **Stef.Kanti.Net**.

[![Entity Framework Extensions](https://raw.githubusercontent.com/StefH/resources/main/sponsor/entity-framework-extensions-sponsor.png)](https://entityframework-extensions.net/bulk-insert?utm_source=StefH)

[![Dapper Plus](https://raw.githubusercontent.com/StefH/resources/main/sponsor/dapper-plus-sponsor.png)](https://dapper-plus.net/bulk-insert?utm_source=StefH)
