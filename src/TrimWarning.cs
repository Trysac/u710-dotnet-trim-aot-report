namespace Trysac.DotnetTrimAotReport;

/// <summary>A single trimming or AOT warning, aggregated across occurrences.</summary>
public sealed class TrimWarning
{
    /// <summary>The warning kind derived from the code.</summary>
    public required WarningKind Kind { get; init; }

    /// <summary>The warning code, e.g. "IL2026".</summary>
    public required string Code { get; init; }

    /// <summary>The source file path from the build log.</summary>
    public required string File { get; init; }

    /// <summary>The line number in the source file.</summary>
    public required int Line { get; init; }

    /// <summary>The member (type and method) that triggered the warning.</summary>
    public required string Member { get; init; }

    /// <summary>The warning message text.</summary>
    public required string Message { get; init; }

    /// <summary>The number of times this identical warning appeared in the log.</summary>
    public int Occurrences { get; internal set; } = 1;
}
