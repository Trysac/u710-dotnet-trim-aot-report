namespace Trysac.DotnetTrimAotReport;

/// <summary>Provides default suggestions for known trimming and AOT warning codes.</summary>
public static class SuggestionCatalog
{
    private static readonly Dictionary<string, string> Suggestions = new()
    {
        ["IL2026"] = "Use the overload that takes a DynamicallyAccessedMembers attribute, or suppress with UnconditionalSuppressMessage.",
        ["IL2057"] = "Ensure the type is annotated with DynamicallyAccessedMembers or is not trimmed.",
        ["IL2067"] = "Avoid using reflection to access members of potentially trimmed types.",
        ["IL2070"] = "Use the appropriate overload or annotate the target parameter.",
        ["IL2075"] = "Use the appropriate overload or annotate the target parameter.",
        ["IL2104"] = "Avoid using MakeGenericType with potentially trimmed types.",
        ["IL3050"] = "Use the appropriate overload or annotate the target parameter for Native AOT compatibility."
    };

    /// <summary>Gets the suggestion for a warning code, or a generic documentation link for unknown codes.</summary>
    /// <param name="code">The warning code, e.g. "IL2026".</param>
    /// <returns>The suggestion text.</returns>
    public static string GetSuggestion(string code)
    {
        if (Suggestions.TryGetValue(code, out var suggestion))
        {
            return suggestion;
        }
        return "see https://learn.microsoft.com/dotnet/core/deploying/trimming/fixing-warnings";
    }
}
