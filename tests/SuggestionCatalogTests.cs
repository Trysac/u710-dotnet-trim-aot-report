using Xunit;

namespace Trysac.DotnetTrimAotReport.Tests;

public class SuggestionCatalogTests
{
    [Theory]
    [InlineData("IL2026", "DynamicallyAccessedMembers")]
    [InlineData("IL2057", "DynamicallyAccessedMembers")]
    [InlineData("IL2067", "reflection")]
    [InlineData("IL2070", "overload")]
    [InlineData("IL2075", "overload")]
    [InlineData("IL2104", "MakeGenericType")]
    [InlineData("IL3050", "Native AOT")]
    public void KnownCodesHaveSpecificSuggestions(string code, string expectedSubstring)
    {
        var suggestion = SuggestionCatalog.GetSuggestion(code);
        Assert.Contains(expectedSubstring, suggestion);
    }

    [Fact]
    public void UnknownCodeReturnsGenericLink()
    {
        var suggestion = SuggestionCatalog.GetSuggestion("IL2072");
        Assert.Equal("see https://learn.microsoft.com/dotnet/core/deploying/trimming/fixing-warnings", suggestion);
    }
}
