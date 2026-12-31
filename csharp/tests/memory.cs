#:property TargetFramework=net10.0
#:property Nullable=enable
using System.Diagnostics;
using System.Runtime.CompilerServices;

// Builds and executes real finalized modules. No SDK reference or Git commands.
string root = Root();
string tool = Path.Combine(root, "csharp/tools/vera.cs");
string fixture = Path.Combine(root, "csharp/tests/fixtures/GapApi");
string output = Path.Combine(root, "artifacts/csharp-engine-gap/memory-tests");
Directory.CreateDirectory(output);
try
{
    // Policy cases include the engine's enlarged seat count and source/world restrictions.
    string[][] allowed = [
        ["rules", "map", "0", "16"], ["ui", "map", "0", "16"],
        ["rules", "mod", "0", "32"], ["ui", "mod", "0", "32"],
        ["copilot", "map", "0", "32"], ["decoder", "map", "0", "64"],
        ["net", "mod", "0", "128"],
        ["bot", "map", "0", "32"], ["rules", "mod", "1", "40"],
        ["rules", "mod", "120", "992"], ["rules", "mod", "1", "16"]
    ];
    (string[] Values, string Diagnostic)[] refused = [
        (["net", "mod", "0", "129"], "VeraMemoryMiB must be an integer from 1 to 128"),
        (["net", "mod", "1", "32"], "VeraModAiSeats applies only to Mod rules modules."),
        (["copilot", "map", "0", "33"], "VeraMemoryMiB must be an integer from 1 to 32"),
        (["decoder", "map", "0", "65"], "VeraMemoryMiB must be an integer from 1 to 64"),
        (["rules", "map", "0", "17"], "VeraMemoryMiB must be an integer from 1 to 16"),
        (["ui", "mod", "0", "33"], "VeraMemoryMiB must be an integer from 1 to 32"),
        (["bot", "mod", "0", "33"], "VeraMemoryMiB must be an integer from 1 to 32"),
        (["rules", "mod", "1", "41"], "VeraMemoryMiB must be an integer from 1 to 40"),
        (["rules", "map", "1", "16"], "VeraModAiSeats applies only to Mod rules modules."),
        (["ui", "mod", "1", "32"], "VeraModAiSeats applies only to Mod rules modules."),
        (["bot", "mod", "1", "32"], "VeraModAiSeats applies only to Mod rules modules."),
        (["rules", "mod", "121", "32"], "VeraModAiSeats must be an integer from 0 to 120."),
        (["rules", "mod", "-1", "32"], "VeraModAiSeats must be an integer from 0 to 120."),
        (["rules", "other", "0", "16"], "VeraModuleSource must be map or mod."),
        (["other", "mod", "0", "16"], "VeraWorld must be rules, ui, bot, copilot, decoder or net."),
        (["rules", "mod", "0", "0"], "VeraMemoryMiB must be an integer from 1 to 32"),
        (["rules", "mod", "0", "1.5"], "VeraMemoryMiB must be an integer from 1 to 32")
    ];
    bool rejectedWrongReason = false;
    try { ValidateResult(1, "Could not find input.wasm", "memory maximum exceeds 32 MiB"); }
    catch (InvalidDataException) { rejectedWrongReason = true; }
    if (!rejectedWrongReason) throw new InvalidDataException("Unrelated failure was accepted.");
    foreach (var values in allowed) Run(null, ["run", "--file", tool, "--", "memory-check", .. values]);
    foreach (var item in refused) Run(item.Diagnostic, ["run", "--file", tool, "--", "memory-check", .. item.Values]);
    foreach (string source in new[] { "map", "mod" })
    {
        string destination = Path.Combine(output, source);
        Run(null, "build", Path.Combine(fixture, "Mod.slnx"), "-c", "Release", "-m:1",
            "-p:VeraModuleSource=" + source, "-p:VeraOutputDirectory=" + destination);
        Run(null, "run", "--file", Path.Combine(root, "csharp/tests/wasm.cs"), "--no-cache", "--", "gaps", destination,
            source == "map" ? "256" : "512");
    }
    string mod = Path.Combine(output, "mod");
    Run(null, "build", Path.Combine(fixture, "Rules/Rules.csproj"), "-c", "Release", "-m:1",
        "-p:VeraModuleSource=mod", "-p:VeraModAiSeats=1", "-p:VeraOutputDirectory=" + mod);
    Run(null, "run", "--file", Path.Combine(root, "csharp/tests/wasm.cs"), "--no-cache", "--", "gaps", mod, "640");

    // The 40 MiB raw module must fail finalization under a 32 MiB policy.
    string bin = Path.Combine(fixture, "Rules/bin/Release/net10.0-netwasm");
    string raw = Path.Combine(bin, "Rules.wasm"), interop = Path.Combine(bin, "interop.json"),
        layout = Path.Combine(bin, "runtime-layout.json.vera.json"), config = Path.Combine(fixture, "vera.json");
    foreach (string input in new[] { raw, interop, layout, config })
        if (!File.Exists(input)) throw new FileNotFoundException("Missing finalizer test input", input);
    string rejectedOutput = Path.Combine(output, "must-not-finalize-" + Guid.NewGuid().ToString("N") + ".wasm");
    Run("Invalid delivery memory or memory maximum exceeds 32 MiB.", "run", "--file", tool, "--", "finalize", raw,
        interop, layout, config, "rules", rejectedOutput, "", "mod", "0", "32");
    if (File.Exists(rejectedOutput)) throw new InvalidDataException("Rejected finalization wrote an output module.");
    Run("VeraMemoryMiB must be an integer from 1 to 16 for this module.", "build", Path.Combine(fixture, "Rules/Rules.csproj"), "-c", "Release", "-m:1",
        "-p:VeraModuleSource=map", "-p:VeraMemoryMiB=17");
    Console.WriteLine($"PASS memory: {allowed.Length} valid / {refused.Length} rejected policies, Map/Mod/seat Wasm maxima, expected rejection diagnostics and no rejected output");
    return 0;
}
catch (Exception error) { Console.Error.WriteLine(error); return 1; }

void Run(string? expectedDiagnostic, params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, UseShellExecute = false,
        RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (string argument in arguments) start.ArgumentList.Add(argument);
    using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start");
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    process.WaitForExit();
    string diagnostic = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
    Console.Write(diagnostic);
    ValidateResult(process.ExitCode, diagnostic, expectedDiagnostic);
}
static void ValidateResult(int exitCode, string diagnostic, string? expectedDiagnostic)
{
    if (expectedDiagnostic == null ? exitCode != 0 : exitCode == 0 || !diagnostic.Contains(expectedDiagnostic, StringComparison.Ordinal))
        throw new InvalidDataException($"Unexpected exit/diagnostic ({exitCode}); expected {expectedDiagnostic ?? "success"}:\n{diagnostic}");
}
static string Root([CallerFilePath] string source = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "../.."));
