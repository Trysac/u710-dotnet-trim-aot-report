# Testing

## Running

```sh
dotnet test Library.sln                # xUnit and FsCheck tests
dotnet run --project scripts/Check --  # every gate, as CI and the factory run it
```

## Policy

- Line coverage of the library (measured by coverlet) must stay at or above 80 %; the gate fails below it. Files that a source generator writes (`*.g.cs`, `*.generated.cs`) do not count.
- Tests exercise the public API. They assert returned values, thrown exceptions and their messages.
- Each bug fix starts with a failing test that reproduces it.
- Tests are deterministic: no network, no wall clock, no dependence on test order.

## Tiers

- Local tier (every gate run, coverage measured here): `CliTests.cs`, `TrimReportTests.cs` and `SuggestionCatalogTests.cs`.
- CI tier: `ConformanceTests.cs` runs a real `dotnet build` of a temporary fixture with `EnableTrimAnalyzer` and asserts that the build succeeds and reports `IL2026`. It is marked `[Trait("Category", "conformance")]`; the tests gate filters the trait out (`Category!=conformance`) unless `scripts/Check` runs with `FABRICA_CI=1`, while the lint gate always compiles it. The CI `conformance` job sets `FABRICA_CI=1` and runs the full suite. The conformance test needs the installed .NET SDK and downloads nothing.

## Layout

Tests live in `tests/` in the namespace `Trysac.DotnetTrimAotReport.Tests`:

- `tests/TrimReportTests.cs` covers `TrimReport.Parse`, warning classification, deduplication with `Occurrences`, grouping and ordering by declaring type, declaring-type extraction for nested, generic and compiler-generated names, `FromWarnings`, `Total` and `GetSuggestions`.
- `tests/SuggestionCatalogTests.cs` covers the known suggestions for `IL2026`, `IL2057`, `IL2067`, `IL2070`, `IL2075`, `IL2104` and `IL3050`, and the fallback link for unknown codes.
- `tests/CliTests.cs` covers argument parsing, text and JSON output, standard input with `-`, baseline filtering and exit codes, error cases, and a process test that builds `src` with `dotnet build src -c Cli -p:OutputType=Exe -p:UseAppHost=false -o <temporary folder>` and starts the resulting DLL with `dotnet`, asserting exit code and output.
- `tests/ConformanceTests.cs` covers the real build fixture described above.

Conformance fixture projects are written to a temporary folder outside the repository and are not committed.
