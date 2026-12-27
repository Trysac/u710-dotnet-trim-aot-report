using System.Text.Json;

namespace Trysac.DotnetTrimAotReport;

/// <summary>Command-line interface for the trim-aot-report tool.</summary>
public static class Cli
{
    private const string Usage = "Usage: trim-aot-report publish.log [--format json|text] [--baseline base.json] [-]";

    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    private static readonly JsonSerializerOptions BaselineJson = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Runs the CLI with the given arguments and I/O streams.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <param name="stdin">Standard input stream.</param>
    /// <param name="stdout">Standard output stream.</param>
    /// <param name="stderr">Standard error stream.</param>
    /// <returns>Exit code: 0 for success/no new warnings, 1 for new warnings with baseline, 2 for errors.</returns>
    public static int Run(string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr)
    {
        string? format = "text";
        string? baselinePath = null;
        string? inputPath = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--format":
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine(Usage);
                        return 2;
                    }
                    format = args[++i].ToLowerInvariant();
                    if (format != "json" && format != "text")
                    {
                        stderr.WriteLine($"Invalid format '{format}'. Must be 'json' or 'text'.");
                        stderr.WriteLine(Usage);
                        return 2;
                    }
                    break;
                case "--baseline":
                    if (i + 1 >= args.Length)
                    {
                        stderr.WriteLine(Usage);
                        return 2;
                    }
                    baselinePath = args[++i];
                    break;
                default:
                    if (args[i].StartsWith("--", StringComparison.Ordinal))
                    {
                        stderr.WriteLine($"Unknown option '{args[i]}'.");
                        stderr.WriteLine(Usage);
                        return 2;
                    }
                    if (inputPath != null)
                    {
                        stderr.WriteLine("Multiple input files specified.");
                        stderr.WriteLine(Usage);
                        return 2;
                    }
                    inputPath = args[i];
                    break;
            }
        }

        string logText;
        if (inputPath == null || inputPath == "-")
        {
            logText = stdin.ReadToEnd();
        }
        else
        {
            if (Directory.Exists(inputPath))
            {
                stderr.WriteLine($"Error: '{inputPath}' is a directory, not a file.");
                return 2;
            }
            if (!File.Exists(inputPath))
            {
                stderr.WriteLine($"Error: file '{inputPath}' not found.");
                return 2;
            }
            logText = File.ReadAllText(inputPath);
        }

        var report = TrimReport.Parse(logText);

        if (report.Total == 0)
        {
            stdout.WriteLine("No trimming or AOT warnings");
            return 0;
        }

        if (baselinePath != null)
        {
            if (Directory.Exists(baselinePath))
            {
                stderr.WriteLine($"Error: baseline '{baselinePath}' is a directory, not a file.");
                return 2;
            }
            if (!File.Exists(baselinePath))
            {
                stderr.WriteLine($"Error: baseline file '{baselinePath}' not found.");
                return 2;
            }

            string baselineJson = File.ReadAllText(baselinePath);
            BaselineReport? baseline = null;
            try
            {
                baseline = JsonSerializer.Deserialize<BaselineReport>(baselineJson, BaselineJson);
            }
            catch (JsonException ex)
            {
                stderr.WriteLine($"Error: invalid baseline JSON: {ex.Message}");
                return 2;
            }

            if (baseline == null)
            {
                stderr.WriteLine("Error: baseline JSON is empty.");
                return 2;
            }

            if (baseline.Types == null)
            {
                stderr.WriteLine("Error: invalid baseline JSON: missing 'types'.");
                return 2;
            }

            var baselineKeys = new HashSet<WarningKey>();
            foreach (var type in baseline.Types)
            {
                if (type is null || type.Warnings is null)
                {
                    stderr.WriteLine("Error: invalid baseline JSON: missing 'warnings'.");
                    return 2;
                }

                foreach (var warn in type.Warnings)
                {
                    if (warn == null)
                    {
                        continue;
                    }

                    baselineKeys.Add(new WarningKey(warn.Kind, warn.Code, warn.File, warn.Line, warn.Member, warn.Message));
                }
            }

            var newWarnings = report.Warnings.Where(w => !baselineKeys.Contains(new WarningKey(w.Kind, w.Code, w.File, w.Line, w.Member, w.Message))).ToList();

            if (newWarnings.Count == 0)
            {
                stdout.WriteLine("No new trimming or AOT warnings");
                return 0;
            }

            var newReport = TrimReport.FromWarnings(newWarnings);
            WriteReport(newReport, format, stdout);
            return 1;
        }

        WriteReport(report, format, stdout);
        return 0;
    }

    private static void WriteReport(TrimReport report, string format, TextWriter stdout)
    {
        if (format == "json")
        {
            var types = report.Types.Select(t => new
            {
                typeName = t.TypeName,
                warnings = t.Warnings.Select(w => new
                {
                    kind = w.Kind.ToString(),
                    code = w.Code,
                    file = w.File,
                    line = w.Line,
                    member = w.Member,
                    message = w.Message,
                    occurrences = w.Occurrences
                }).ToArray()
            }).ToArray();

            var suggestions = report.GetSuggestions().ToDictionary(kvp => kvp.Key, kvp => kvp.Value);

            var outputObj = new
            {
                total = report.Total,
                types = types,
                suggestions = suggestions
            };

            stdout.WriteLine(JsonSerializer.Serialize(outputObj, IndentedJson));
        }
        else
        {
            foreach (var type in report.Types)
            {
                stdout.WriteLine($"{type.TypeName} ({type.TotalOccurrences} {(type.TotalOccurrences == 1 ? "warning" : "warnings")})");
                foreach (var warning in type.Warnings)
                {
                    string occurrenceSuffix = warning.Occurrences > 1 ? $" (x{warning.Occurrences})" : "";
                    stdout.WriteLine($"  {warning.File}({warning.Line}): warning {warning.Code}: {warning.Member}: {warning.Message}{occurrenceSuffix}");
                }
                stdout.WriteLine();
            }
        }
    }

    private sealed class BaselineReport
    {
        public List<BaselineTypeGroup>? Types { get; set; }
    }
    private sealed class BaselineTypeGroup
    {
        public string TypeName { get; set; } = string.Empty;
        public List<BaselineWarning>? Warnings { get; set; }
    }
    private sealed class BaselineWarning
    {
        public WarningKind Kind { get; set; }
        public string Code { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public int Line { get; set; }
        public string Member { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int Occurrences { get; set; }
    }

    private readonly record struct WarningKey(WarningKind Kind, string Code, string File, int Line, string Member, string Message);
}
