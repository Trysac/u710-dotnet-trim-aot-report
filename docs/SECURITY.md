# Security notes

## Threat model

`Trysac.DotnetTrimAotReport` is a library and a command-line tool. It reads a build log from a file or standard input and optionally reads a baseline JSON file; it writes a text or JSON report to a stream.

Defended:

- **Supply chain**: the library project has no package references; package lock files are committed (`src/packages.lock.json`, `tests/packages.lock.json`) and restored in locked mode. The repository gates run `dotnet list package --vulnerable` and OSV-Scanner over the lock files, Dependabot updates dependencies weekly, GitHub Actions are pinned by commit SHA with minimal permissions, and the SDK is pinned in `global.json`.
- **Leaked secrets**: `gitleaks` runs in the local gates and in CI, and `.env` files are git-ignored. Publishing to nuget.org needs an account and API key that are never stored in the repository.
- **Insecure code**: the .NET analyzers (`latest-recommended`, including the security rules) and nullable warnings are errors; the factory's Semgrep rules (`.semgrep/factory-rules.yml`, with `nosemgrep` ignored) run in the gates.
- **Untrusted input**: the CLI does not execute log contents or start a shell. It reports explicit errors for a missing file, a directory passed as a file, an unknown option, multiple input files, an invalid format, and an empty or invalid baseline JSON, including a baseline missing `types` or `warnings`. Baseline JSON is deserialized with `System.Text.Json` into typed objects with case-insensitive property names; `BinaryFormatter` is not used.

Not defended:

- The log parser is a regular-expression parser over the whole log text. There is no size, line-length or time limit; a very large log or baseline JSON can consume memory and CPU.
- The baseline file is not authenticated and has no integrity check. Anyone who can write the baseline can suppress warnings.
- The tool does not validate that file paths, types or members in the log are true; it only parses the text and prints it.
- There is no network service, authentication or authorization layer.

## Publishing

Releases are git tags; publishing to nuget.org needs an account and an API key, which are never stored in the repository. Registry publishing is prepared (metadata, dry run) but is never uploaded.

To report a vulnerability, see [SECURITY.md](../SECURITY.md).
