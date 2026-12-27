# Project record

## Objective

Turns trimming and Native AOT warnings from a dotnet publish log into a report by type with a suggestion for each warning code.

## Scope

In scope:

- The public API documented in [README.md](../README.md): `TrimReport`, `TrimWarning`, `TypeGroup`, `WarningKind`, `SuggestionCatalog`, `Cli.Run` and `Program.Main`.
- Parsing MSBuild warning lines from a `dotnet build`/`publish` log, classifying `IL2xxx`, `IL3000`-`IL3049` and `IL3050+` warnings, deduplicating identical warnings while counting `Occurrences`, and grouping by declaring type.
- Suggestions for known warning codes and the documented fallback link for unknown codes.
- Text and JSON output, reading from a file or standard input, and baseline comparison with exit codes `0`, `1` and `2`.
- Tests in `tests/`, including the process test that builds and starts the executable and the conformance test that runs a real `dotnet build` with `EnableTrimAnalyzer`.
- The project remains a class library; `src/Program.cs` provides the entry point and the executable is the same project built with the `Cli` configuration.

Out of scope:

- Changing the code, running the publish, and size analysis of the result.
- A NuGet package as a global tool (the project file is not configured with `PackAsTool`).

## Timeline

| Date | Event                                                 |
| ---- | ----------------------------------------------------- |
| 2026 | Repository created from the factory utility template. |

## Effort metrics

Measured values only; a value that has not been measured stays "pending measurement".

| Metric                  | Value               |
| ----------------------- | ------------------- |
| Tokens (input / output) | 2905929 / 149568    |
| Hours (human)           | pending measurement |
| Cost (USD)              | 0.2170              |
