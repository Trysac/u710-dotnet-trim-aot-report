using Xunit;

namespace Trysac.DotnetTrimAotReport.Tests;

public class TrimReportTests
{
    [Fact]
    public void ParsesSingleWarning()
    {
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'System.Reflection.MethodInfo' which has 'RequiresUnreferencedCodeAttribute' can break functionality when trimming application code.\n";
        var report = TrimReport.Parse(log);
        Assert.Equal(1, report.Total);
        var warning = Assert.Single(report.Warnings);
        Assert.Equal(WarningKind.Trimming, warning.Kind);
        Assert.Equal("IL2026", warning.Code);
        Assert.Equal("Program.cs", warning.File);
        Assert.Equal(12, warning.Line);
        Assert.Equal("App.Loader.Load()", warning.Member);
        Assert.Contains("Using member", warning.Message);
        Assert.Equal(1, warning.Occurrences);
    }

    [Fact]
    public void AggregatesIdenticalWarnings()
    {
        string log = @"Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'X'
Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'X'
";
        var report = TrimReport.Parse(log);
        Assert.Equal(1, report.Total);
        Assert.Equal(2, report.Warnings[0].Occurrences);
    }

    [Fact]
    public void GroupsByDeclaringTypeAndSortsByCount()
    {
        string log = @"Program.cs(1,1): warning IL2026: App.Loader.Load(): msg
Program.cs(2,1): warning IL2026: App.Loader.Load2(): msg
Program.cs(3,1): warning IL2026: App.Cache.Get(): msg
Program.cs(4,1): warning IL2026: App.Loader.Load3(): msg
";
        var report = TrimReport.Parse(log);
        Assert.Equal(2, report.Types.Count);
        Assert.Equal("App.Loader", report.Types[0].TypeName);
        Assert.Equal(3, report.Types[0].TotalOccurrences);
        Assert.Equal("App.Cache", report.Types[1].TypeName);
        Assert.Equal(1, report.Types[1].TotalOccurrences);
    }

    [Fact]
    public void ReducesCompilerGeneratedNames()
    {
        string log = "Program.cs(1,1): warning IL2026: App.Loader.<LoadAsync>d__3.MoveNext(): msg\n";
        var report = TrimReport.Parse(log);
        Assert.Single(report.Types);
        Assert.Equal("App.Loader", report.Types[0].TypeName);
    }

    [Fact]
    public void IgnoresNonILCodesAndGarbageLines()
    {
        string log = @"Program.cs(1,1): warning CS0168: The variable 'x' is declared but never used
This is not a warning line
Program.cs(2,1): warning IL2026: App.Loader.Load(): msg
";
        var report = TrimReport.Parse(log);
        Assert.Equal(1, report.Total);
        Assert.Equal("IL2026", report.Warnings[0].Code);
    }

    [Fact]
    public void ParsesWarningWithoutMemberPrefixAndBracketedProjectPath()
    {
        // Real compiler output: no "Member: " prefix, and the project path has a drive colon on Windows only.
        string log = "/tmp/app/Program.cs(9,36): warning IL2026: Using member 'T.M()' which has 'RequiresUnreferencedCodeAttribute' can break functionality. Test. [/tmp/app/Test.csproj]\n"
            + "C:\\app\\Program.cs(9,36): warning IL2026: Using member 'T.M()' which has 'RequiresUnreferencedCodeAttribute' can break functionality. Test. [C:\\app\\Test.csproj]\n";
        var report = TrimReport.Parse(log);
        Assert.Equal(2, report.Total);
        Assert.All(report.Warnings, w => Assert.Equal("IL2026", w.Code));
        Assert.All(report.Warnings, w => Assert.Equal(9, w.Line));
    }

    [Fact]
    public void ParsesAcceptanceExampleLine()
    {
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member ...\n";
        var report = TrimReport.Parse(log);
        var warning = Assert.Single(report.Warnings);
        Assert.Equal("Program.cs", warning.File);
        Assert.Equal(12, warning.Line);
        Assert.Equal("App.Loader.Load()", warning.Member);
        Assert.Equal("Using member ...", warning.Message);
        Assert.Equal(WarningKind.Trimming, warning.Kind);
    }

    [Theory]
    [InlineData("IL2001", WarningKind.Trimming)] // IL2xxx codes are trimming warnings
    [InlineData("IL3000", WarningKind.SingleFile)]
    [InlineData("IL3049", WarningKind.SingleFile)]
    [InlineData("IL3050", WarningKind.Aot)]
    [InlineData("IL3100", WarningKind.Aot)]
    public void KindDependsOnCodeRange(string code, WarningKind expected)
    {
        string log = $"Program.cs(1,1): warning {code}: App.Loader.Load(): msg\n";
        var report = TrimReport.Parse(log);
        var warning = Assert.Single(report.Warnings);
        Assert.Equal(expected, warning.Kind);
    }

    [Fact]
    public void ReducesGenericTypeNames()
    {
        string log = "Program.cs(1,1): warning IL2026: App.Cache<T>.Get(): msg\n";
        var report = TrimReport.Parse(log);
        Assert.Equal("App.Cache", Assert.Single(report.Types).TypeName);
    }

    [Fact]
    public void GetSuggestionsReturnsMapping()
    {
        string log = "Program.cs(1,1): warning IL2026: App.Loader.Load(): msg\nProgram.cs(2,1): warning IL2072: App.Loader.Load2(): msg\n";
        var report = TrimReport.Parse(log);
        var suggestions = report.GetSuggestions();
        Assert.Equal(2, suggestions.Count);
        Assert.Contains("IL2026", suggestions);
        Assert.Contains("IL2072", suggestions);
        Assert.Contains("DynamicallyAccessedMembers", suggestions["IL2026"]);
        Assert.Contains("learn.microsoft.com", suggestions["IL2072"]);
    }

    [Fact]
    public void ReducesCompilerGeneratedNestedTypeNames()
    {
        string log = @"Program.cs(1,1): warning IL2026: App.Loader+<>c.<Load>b__0(): msg
Program.cs(2,1): warning IL2026: App.Loader+<>c__DisplayClass0_0.<Load>b__0(): msg
Program.cs(3,1): warning IL2026: App.Loader.<LoadAsync>d__3+<>c.<Move>b__0(): msg
";
        var report = TrimReport.Parse(log);
        Assert.Equal("App.Loader", Assert.Single(report.Types).TypeName);
    }

    [Fact]
    public void KeepsDistinctMessagesOnTheSameLine()
    {
        string log = @"Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'A'
Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'B'
";
        var report = TrimReport.Parse(log);
        Assert.Equal(2, report.Total);
        Assert.Contains(report.Warnings, w => w.Message.Contains("'A'"));
        Assert.Contains(report.Warnings, w => w.Message.Contains("'B'"));
    }

    [Theory]
    [InlineData("Program.cs(99999999999999999999,5): warning IL2026: App.Loader.Load(): msg")]
    [InlineData("Program.cs(12,5): warning IL399999999999999: App.Loader.Load(): msg")]
    [InlineData("Program.cs(12,5): warning IL999999999999: App.Loader.Load(): msg")]
    public void IgnoresLinesWithOversizedNumbers(string logLine)
    {
        var exception = Record.Exception(() => TrimReport.Parse(logLine + "\n"));
        Assert.Null(exception);
        Assert.Equal(0, TrimReport.Parse(logLine + "\n").Total);
    }

    [Theory]
    [InlineData("IL1000")]
    [InlineData("IL1999")]
    [InlineData("IL0001")]
    public void IgnoresCodesOutsideTrimmingRanges(string code)
    {
        string log = $"Program.cs(1,1): warning {code}: App.Loader.Load(): msg\n";
        var report = TrimReport.Parse(log);
        Assert.Equal(0, report.Total);
    }

    [Fact]
    public void ClassifiesHighCodesAsAot()
    {
        string log = "Program.cs(1,1): warning IL4000: App.Loader.Load(): msg\n";
        var report = TrimReport.Parse(log);
        var warning = Assert.Single(report.Warnings);
        Assert.Equal(WarningKind.Aot, warning.Kind);
    }
}
