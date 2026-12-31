# Stef.Kanti.Native.Linux

Community native [Kanti Tiny](https://github.com/kantiai/kanti-tts) engine for Linux x64 (glibc), used by the `Stef.Kanti.Net` text-to-speech library.

## Usage

Install this community package alongside `Stef.Kanti.Net` in your application. For an example, see the [Kanti.Net project](https://github.com/StefH/Kanti-Net).

## License

This project and its NuGet packages are licensed under [Apache-2.0](../LICENSE).

`native\engine` is an unmodified copy of `engine` from kanti-tts.
It is licensed under Apache-2.0; ship `native\LICENSE`, `native\NOTICE` and `native\CMUDICT-LICENSE` with your product
(the build copies them to `licenses\<native project name>` in the output folder).
