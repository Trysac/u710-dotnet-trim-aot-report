# Parse build logs with regex and group by declaring type

Status: accepted (generated, pending human review)

## Context

Need to extract trimming and AOT warnings from dotnet build output and present them in a useful order.

## Decision

Use a regular expression to parse MSBuild warning lines. Group warnings by the declaring type (with compiler-generated name reduction) and sort by total occurrences.

## Consequences

The regex is stable for the expected format. Grouping by type helps prioritize fixes. Baseline comparison enables CI gating on new warnings.
