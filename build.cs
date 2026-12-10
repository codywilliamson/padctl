#:property RestorePackagesWithLockFile=false
#:property PublishAot=false

// every dev step: dotnet build.cs <restore|build|test|publish|e2e|ci>
using System.Diagnostics;

const string SOLUTION = "padctl.slnx";
const string CLI = "src/Padctl";
const string UNIT_TESTS = "tests/Padctl.Tests";
const string WIDGET = "src/Padctl.Widget";
const string PUBLISH_DIR = "artifacts/publish";
const string WIDGET_DIR = "artifacts/widget";
const string CONFIGURATION = "Release";
const int EXIT_USAGE = 2;

// process start doesn't resolve a relative exe path against the working directory
var EXE = Path.GetFullPath(Path.Combine(PUBLISH_DIR, "padctl.exe"));

Step[] restore = [new("restore", "dotnet", ["restore", SOLUTION, "--locked-mode"])];
Step[] build = [new("build", "dotnet", ["build", SOLUTION, "-c", CONFIGURATION, "--no-restore", "-nologo"])];
Step[] test = [new("test", "dotnet", ["test", "--project", UNIT_TESTS, "-c", CONFIGURATION, "--no-build"])];
Step[] publish =
[
    new("publish", "dotnet", ["publish", CLI, "-c", CONFIGURATION, "-o", PUBLISH_DIR, "-nologo"]),
    new("publish widget", "dotnet", ["publish", WIDGET, "-c", CONFIGURATION, "-o", WIDGET_DIR, "-nologo"]),
];

// drives the native exe. none of these need a keypad plugged in
Step[] e2e =
[
    new("e2e help", EXE, ["--help"], Expect: "padctl apply layout.json --yes"),
    new("e2e version", EXE, ["--version"]),
    new("e2e apply help", EXE, ["apply", "--help"], Expect: "--yes"),
    new("e2e missing layout", EXE, ["apply", "no-such-layout.json"], ExitCode: EXIT_USAGE, Expect: "can't read layout file"),
    new("e2e show layout", EXE, ["show", "examples/mute.json"], Expect: "win+alt+k"),
    new("e2e no layout", EXE, ["apply"], ExitCode: EXIT_USAGE, Expect: "Missing required argument"),
    new("e2e unknown command", EXE, ["frobnicate"], ExitCode: EXIT_USAGE),
];

var targets = new Dictionary<string, Step[]>
{
    ["restore"] = restore,
    ["build"] = [.. restore, .. build],
    ["test"] = [.. restore, .. build, .. test],
    ["publish"] = publish,
    ["e2e"] = [.. publish, .. e2e],
    ["ci"] = [.. restore, .. build, .. test, .. publish, .. e2e],
};

if (args.Length != 1 || !targets.TryGetValue(args[0], out var steps))
{
    Console.Error.WriteLine($"usage: dotnet build.cs <{string.Join('|', targets.Keys)}>");
    return EXIT_USAGE;
}

foreach (var step in steps)
{
    var watch = Stopwatch.StartNew();
    var failure = Run(step);
    Console.WriteLine($"{(failure is null ? "ok  " : "FAIL")} {step.Name} ({watch.Elapsed.TotalSeconds:0.0}s)");
    if (failure is not null)
    {
        Console.Error.WriteLine($"  {step.File} {string.Join(' ', step.Args)}");
        Console.Error.WriteLine($"  {failure}");
        return 1;
    }
}

return 0;

// null when the step did what it should, else why not
static string? Run(Step step)
{
    var capture = step.Expect is not null;
    var start = new ProcessStartInfo(step.File) { RedirectStandardOutput = capture, RedirectStandardError = capture };
    foreach (var arg in step.Args)
    {
        start.ArgumentList.Add(arg);
    }

    // nativeaot linking finds the msvc tools through vswhere
    var installer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer");
    start.Environment["PATH"] = $"{Environment.GetEnvironmentVariable("PATH")}{Path.PathSeparator}{installer}";

    using var process = Process.Start(start)!;
    var output = "";
    if (capture)
    {
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        output = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
    }

    process.WaitForExit();
    if (process.ExitCode != step.ExitCode)
    {
        return $"exit code {process.ExitCode}, expected {step.ExitCode}\n{output}";
    }

    return step.Expect is null || output.Contains(step.Expect, StringComparison.Ordinal)
        ? null
        : $"output is missing \"{step.Expect}\"\n{output}";
}

sealed record Step(string Name, string File, string[] Args, int ExitCode = 0, string? Expect = null);
