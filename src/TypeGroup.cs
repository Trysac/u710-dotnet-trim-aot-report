namespace Trysac.DotnetTrimAotReport;

/// <summary>A group of warnings attributed to the same declaring type.</summary>
public sealed class TypeGroup
{
    /// <summary>The declaring type name.</summary>
    public required string TypeName { get; init; }

    /// <summary>The warnings that belong to this type.</summary>
    public required IReadOnlyList<TrimWarning> Warnings { get; init; }

    /// <summary>Total number of occurrences across all warnings in this group.</summary>
    public int TotalOccurrences => Warnings.Sum(w => w.Occurrences);
}
