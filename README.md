# Trysac.DotnetTrimAotReport

A publish with trimming can print hundreds of IL warnings in no useful order. This tool reads the build log, groups the warnings by the type that causes them and gives the usual fix for each code.

## Installation

The package is not published. Build the tool from the repository:

```bash
dotnet build src/Library.csproj -c Cli -p:OutputType=Exe -p:UseAppHost=false -o ./artifacts/tool
```

Run it with `dotnet`:

```bash
dotnet ./artifacts/tool/Trysac.DotnetTrimAotReport.dll publish.log
```

The project file is a class library and stays one; the executable is the same project built with the `Cli` configuration shown above. To produce a NuGet package from the repository:

```bash
dotnet pack src/Library.csproj -c Release -o ./artifacts/pkg
```

Installing it as a global tool would require `<PackAsTool>true</PackAsTool>` and `<ToolCommandName>trim-aot-report</ToolCommandName>` in `src/Library.csproj`; registry publishing is prepared (metadata, dry run) but is never uploaded.

## Usage

Public API example:

```csharp
using System;
using Trysac.DotnetTrimAotReport;

var log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'System.Reflection.MethodInfo' which has 'RequiresUnreferencedCodeAttribute' can break functionality when trimming application code.";
var report = TrimReport.Parse(log);
Console.WriteLine(report.Total);
foreach (var group in report.Types)
    Console.WriteLine($"{group.TypeName}: {group.TotalOccurrences}");
```

Command line:

```bash
dotnet ./artifacts/tool/Trysac.DotnetTrimAotReport.dll publish.log
cat publish.log | dotnet ./artifacts/tool/Trysac.DotnetTrimAotReport.dll -
dotnet ./artifacts/tool/Trysac.DotnetTrimAotReport.dll --format json publish.log
dotnet ./artifacts/tool/Trysac.DotnetTrimAotReport.dll --baseline baseline.json publish.log
```

Example log line:

```
Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'System.Reflection.MethodInfo' which has 'RequiresUnreferencedCodeAttribute' can break functionality when trimming application code.
```

Output:

```
App.Loader (1 warning)
  Program.cs(12): warning IL2026: App.Loader.Load(): Using member 'System.Reflection.MethodInfo' which has 'RequiresUnreferencedCodeAttribute' can break functionality when trimming application code.
```

## Public API

- `TrimReport.Parse(string logText)` returns a `TrimReport`; it throws `ArgumentNullException` when `logText` is `null`.
- `TrimReport.Warnings` is the list of distinct warnings, sorted by code, file and line. `TrimReport.Types` groups warnings by declaring type, ordered by total occurrences descending and then type name ascending. `TrimReport.Total` is the number of distinct warnings.
- `TrimReport.FromWarnings(IReadOnlyList<TrimWarning> warnings)` creates a report from an existing warning list. `TrimReport.GetSuggestions()` returns a mapping from warning code to suggested fix.
- `TrimWarning` exposes `Kind`, `Code`, `File`, `Line`, `Member`, `Message` and `Occurrences`. `TypeGroup` exposes `TypeName`, `Warnings` and `TotalOccurrences`. `WarningKind` has `Trimming`, `SingleFile` and `Aot`.
- `SuggestionCatalog.GetSuggestion(string code)` returns the default suggestion for `IL2026`, `IL2057`, `IL2067`, `IL2070`, `IL2075`, `IL2104` and `IL3050`; for any other code it returns `see https://learn.microsoft.com/dotnet/core/deploying/trimming/fixing-warnings`.
- `Cli.Run(string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr)` returns `0` on success or when there are no new warnings, `1` when a baseline is supplied and at least one new warning remains, and `2` on input or argument errors.
- CLI options: `--format json|text` (default `text`), `--baseline base.json`, and `-` to read the log from standard input. A missing file, a directory where a file is expected, an unknown option, multiple input files, an invalid format, a missing or invalid baseline JSON, an empty baseline, or a baseline missing `types` or `warnings` exits with code `2`.
- A log without warnings prints `No trimming or AOT warnings` and exits `0`; with a baseline and no new warnings it prints `No new trimming or AOT warnings` and exits `0`.
- Limits: the parser matches MSBuild warning lines of the form `file(line,column): warning ILxxxx: member: message`; codes `IL2xxx` are `Trimming`, `IL3000` to `IL3049` are `SingleFile`, and `IL3050` and above are `Aot`. Other codes such as `CS0168` are ignored. The tool does not change source code, run a publish, or perform size analysis. The library has no package dependencies.

Security notes: [docs/SECURITY.md](docs/SECURITY.md).

## How to verify

Run all tests:

```bash
dotnet test Library.sln
```

Build and run the tool manually:

```bash
dotnet build src/Library.csproj -c Cli -p:OutputType=Exe -p:UseAppHost=false -o ./artifacts/tool
dotnet ./artifacts/tool/Trysac.DotnetTrimAotReport.dll < logfile
```

The conformance test (`tests/ConformanceTests.cs`) runs a real `dotnet build` of a temporary fixture with `EnableTrimAnalyzer` and asserts that the build succeeds and reports `IL2026`. It is marked `[Trait("Category", "conformance")]` and needs the installed .NET SDK; it downloads nothing, so there is no external download checksum to pin. Because the local gates run the tests with `--filter Category!=conformance`, the conformance suite is not run locally; CI runs it with `FABRICA_CI=1 dotnet test Library.sln`.
