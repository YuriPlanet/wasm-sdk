# VERA20K C# SDK and templates

Build C# Mods for VERA20K using NetWasm. Each Mod has a rules project for simulation and a UI project for client-side behavior.

Install `Vera20k.Templates` with `dotnet new install`, then run `dotnet new vera-mod -o MyMod` and `dotnet build MyMod/Mod.slnx -c Release`. The generated projects reference the matching `Vera20k.Sdk` package. The solution produces `MyMod/build/rules.wasm` and `MyMod/build/ui.wasm`.

Use .NET SDK 10 or newer and install the .NET 10 runtime for the file-based build tooling. The first build obtains NetWasm packages from NuGet and downloads a checksum-verified Binaryen tool, unless you supply `wasm-opt` via `VERA_WASM_OPT`.

See the [C# SDK documentation](https://github.com/YuriPlanet/wasm-sdk/blob/main/csharp/README.md) for examples, build settings, and runtime constraints.
