using System.Globalization;
using System.Text.RegularExpressions;

namespace Trysac.DotnetTrimAotReport;

/// <summary>A parsed report of trimming and AOT warnings from a build log.</summary>
public sealed class TrimReport
{
    private static readonly char[] LineSeparators = { '\r', '\n' };

    private static readonly Regex WarningLineRegex = new(
        @"^\s*(?<file>.+?)\((?<line>\d+),\d+\):\s*warning\s+(?<code>IL\d{4,}):\s*(?:(?<member>[^:\[]+?):\s*)?(?<message>.*)$",
        RegexOptions.Compiled);

    private TrimReport(IReadOnlyList<TrimWarning> warnings, IReadOnlyList<TypeGroup> types)
    {
        Warnings = warnings;
        Types = types;
    }

    /// <summary>All distinct warnings, sorted by code, file and line.</summary>
    public IReadOnlyList<TrimWarning> Warnings { get; }

    /// <summary>Warnings grouped by declaring type, sorted by occurrence count descending, then type name ascending.</summary>
    public IReadOnlyList<TypeGroup> Types { get; }

    /// <summary>Total number of distinct warnings.</summary>
    public int Total => Warnings.Count;

    /// <summary>Parses a build log text and produces a report.</summary>
    /// <param name="logText">The full text of the build log.</param>
    /// <returns>A <see cref="TrimReport"/> containing the parsed warnings.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="logText"/> is null.</exception>
    public static TrimReport Parse(string logText)
    {
        ArgumentNullException.ThrowIfNull(logText);

        var aggregatedWarnings = new Dictionary<WarningKey, TrimWarning>();

        foreach (var line in logText.Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            var match = WarningLineRegex.Match(line);
            if (!match.Success)
            {
                continue;
            }

            var code = match.Groups["code"].Value;
            var kind = GetKind(code);
            if (kind is null)
            {
                continue;
            }

            if (!int.TryParse(match.Groups["line"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var lineNumber))
            {
                continue;
            }

            var file = match.Groups["file"].Value;
            var member = match.Groups["member"].Value;
            var message = match.Groups["message"].Value;

            var key = new WarningKey(kind.Value, code, file, lineNumber, member, message);
            if (aggregatedWarnings.TryGetValue(key, out var existing))
            {
                existing.Occurrences++;
            }
            else
            {
                aggregatedWarnings[key] = new TrimWarning
                {
                    Kind = kind.Value,
                    Code = code,
                    File = file,
                    Line = lineNumber,
                    Member = member,
                    Message = message
                };
            }
        }

        var warnings = aggregatedWarnings.Values
            .OrderBy(w => w.Code)
            .ThenBy(w => w.File)
            .ThenBy(w => w.Line)
            .ToList();

        var types = warnings
            .GroupBy(w => ExtractDeclaringType(w.Member))
            .Select(g => new TypeGroup
            {
                TypeName = g.Key,
                Warnings = g.OrderBy(w => w.Code).ThenBy(w => w.File).ThenBy(w => w.Line).ToList()
            })
            .OrderByDescending(g => g.TotalOccurrences)
            .ThenBy(g => g.TypeName, StringComparer.Ordinal)
            .ToList();

        return new TrimReport(warnings, types);
    }

    /// <summary>Creates a report from a list of warnings (used for baseline filtering).</summary>
    public static TrimReport FromWarnings(IReadOnlyList<TrimWarning> warnings)
    {
        ArgumentNullException.ThrowIfNull(warnings);
        var sortedWarnings = warnings.OrderBy(w => w.Code).ThenBy(w => w.File).ThenBy(w => w.Line).ToList();
        var types = sortedWarnings
            .GroupBy(w => ExtractDeclaringType(w.Member))
            .Select(g => new TypeGroup
            {
                TypeName = g.Key,
                Warnings = g.OrderBy(w => w.Code).ThenBy(w => w.File).ThenBy(w => w.Line).ToList()
            })
            .OrderByDescending(g => g.TotalOccurrences)
            .ThenBy(g => g.TypeName, StringComparer.Ordinal)
            .ToList();
        return new TrimReport(sortedWarnings, types);
    }

    /// <summary>Returns a mapping from warning code to the suggested fix.</summary>
    public IReadOnlyDictionary<string, string> GetSuggestions()
    {
        var codes = Warnings.Select(w => w.Code).Distinct();
        var result = new Dictionary<string, string>();
        foreach (var code in codes)
        {
            result[code] = SuggestionCatalog.GetSuggestion(code);
        }
        return result;
    }

    private static WarningKind? GetKind(string code)
    {
        if (code.Length < 2 || code.Length > 6)
        {
            return null;
        }

        if (!int.TryParse(code.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out int numeric))
        {
            return null;
        }

        if (numeric is >= 2000 and <= 2999)
        {
            return WarningKind.Trimming;
        }

        if (numeric is >= 3000 and <= 3049)
        {
            return WarningKind.SingleFile;
        }

        if (numeric >= 3050)
        {
            return WarningKind.Aot;
        }

        return null;
    }

    private static string ExtractDeclaringType(string member)
    {
        int parenIndex = member.IndexOf('(');
        int searchEnd = parenIndex >= 0 ? parenIndex : member.Length;
        int lastDot = member.LastIndexOf('.', searchEnd > 0 ? searchEnd - 1 : member.Length - 1);
        if (lastDot < 0)
        {
            return member;
        }

        string type = member.Substring(0, lastDot);

        int dotAngle = type.IndexOf(".<", StringComparison.Ordinal);
        int plusAngle = type.IndexOf("+<", StringComparison.Ordinal);
        int cut = -1;
        if (dotAngle >= 0 && plusAngle >= 0)
        {
            cut = Math.Min(dotAngle, plusAngle);
        }
        else if (dotAngle >= 0)
        {
            cut = dotAngle;
        }
        else if (plusAngle >= 0)
        {
            cut = plusAngle;
        }

        if (cut >= 0)
        {
            type = type.Substring(0, cut);
        }

        return StripGenericArguments(type);
    }

    private static string StripGenericArguments(string typeName)
    {
        int firstAngle = typeName.IndexOf('<');
        if (firstAngle < 0)
        {
            return typeName;
        }

        var builder = new System.Text.StringBuilder(typeName.Length);
        int depth = 0;
        foreach (char c in typeName)
        {
            if (c == '<')
            {
                depth++;
            }
            else if (c == '>' && depth > 0)
            {
                depth--;
            }
            else if (depth == 0)
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private readonly record struct WarningKey(WarningKind Kind, string Code, string File, int Line, string Member, string Message);
}
