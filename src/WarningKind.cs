using System.Text.Json.Serialization;

namespace Trysac.DotnetTrimAotReport;

/// <summary>Category of a trimming or AOT warning.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WarningKind
{
    /// <summary>Trimming analysis warning (IL2xxx).</summary>
    Trimming,
    /// <summary>Single-file deployment warning (IL3000-IL3049).</summary>
    SingleFile,
    /// <summary>Native AOT warning (IL3050 and above).</summary>
    Aot
}
