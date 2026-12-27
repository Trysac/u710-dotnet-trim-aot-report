# Architecture

## Overview

`Trysac.DotnetTrimAotReport` reads a `dotnet build`/`publish` log, extracts trimming and Native AOT warnings, deduplicates them, and groups them by declaring type so the warnings can be fixed by priority. It is a class library with a command-line entry point; `src/Program.cs` calls `Cli.Run`.

## Components

- **`TrimReport`**: static entry point for parsing log text (`Parse`), creating a report from a warning list (`FromWarnings`), and returning suggestions (`GetSuggestions`). Exposes `Warnings`, `Types` and `Total`.
- **`TrimWarning`**: immutable record of a single warning with `Kind`, `Code`, `File`, `Line`, `Member`, `Message` and `Occurrences`.
- **`TypeGroup`**: groups warnings by declaring type with `TypeName`, `Warnings` and `TotalOccurrences`; groups are sorted by total occurrences descending and then by type name.
- **`WarningKind`**: `Trimming` for `IL2xxx`, `SingleFile` for `IL3000`-`IL3049`, and `Aot` for `IL3050` and above.
- **`SuggestionCatalog`**: provides default suggestions for known warning codes and a documentation link for unknown codes.
- **`Cli`**: parses arguments (`--format`, `--baseline`, `-`), reads a log file or standard input, applies baseline filtering, writes text or JSON, and returns exit codes `0`, `1` or `2`.
- **`Program`**: entry point that calls `Cli.Run(args, Console.In, Console.Out, Console.Error)`.

## Key decisions

- **Single regex for warning lines**: MSBuild warning lines are parsed with a regex capturing file, line, column, code, member and message.
- **Deduplication**: warnings are identical when `Kind`, `Code`, `File`, `Line`, `Member` and `Message` match; `Occurrences` stores the count.
- **Declaring type extraction**: the member string is reduced to the user declaring type; nested, generic and compiler-generated names such as `App.Loader.<LoadAsync>d__3.MoveNext()` belong to `App.Loader`.
- **Baseline comparison**: baseline JSON is deserialized case-insensitively into a set of warning keys; new warnings are those not in the baseline, and exit code `1` indicates at least one new warning.
- **Output**: text output groups by type; JSON output contains `total`, `types` and `suggestions`. Numbers and dates use the invariant culture.
