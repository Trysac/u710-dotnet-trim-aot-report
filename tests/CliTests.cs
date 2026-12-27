using System.Diagnostics;
using Xunit;

namespace Trysac.DotnetTrimAotReport.Tests;

public class CliTests
{
    private static readonly string[] StdinOnlyArgs = { "-" };
    private static readonly string[] JsonArgs = { "--format", "json", "-" };
    private static readonly string[] InvalidFormatArgs = { "--format", "xml", "-" };
    private static readonly string[] MissingFileArgs = { "nonexistent.log" };
    private static readonly string[] UnknownOptionArgs = { "--unknown" };
    private static readonly string[] MultipleInputArgs = { "a.log", "b.log" };
    private static readonly string[] MissingBaselineArgs = { "--baseline", "no-such-baseline.json", "-" };

    private static (int exitCode, string stdout, string stderr) RunCli(string[] args, string stdinText = "")
    {
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        using var stdin = new StringReader(stdinText);
        int code = Cli.Run(args, stdin, stdout, stderr);
        return (code, stdout.ToString(), stderr.ToString());
    }

    [Fact]
    public void TextOutputPrintsGroups()
    {
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'X'\n";
        var (code, stdout, _) = RunCli(StdinOnlyArgs, log);
        Assert.Equal(0, code);
        Assert.Contains("App.Loader (1 warning)", stdout);
        Assert.Contains("Program.cs(12): warning IL2026: App.Loader.Load(): Using member 'X'", stdout);
    }

    [Fact]
    public void TextOutputPluralizesWarningCount()
    {
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): m1\nProgram.cs(13,5): warning IL2026: App.Loader.Load(): m2\n";
        var (code, stdout, _) = RunCli(StdinOnlyArgs, log);
        Assert.Equal(0, code);
        Assert.Contains("App.Loader (2 warnings)", stdout);
    }

    [Fact]
    public void JsonOutputContainsExpectedFields()
    {
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'X'\n";
        var (code, stdout, _) = RunCli(JsonArgs, log);
        Assert.Equal(0, code);
        Assert.Contains("\"total\": 1", stdout);
        Assert.Contains("\"types\":", stdout);
        Assert.Contains("\"suggestions\":", stdout);
        Assert.Contains("\"typeName\": \"App.Loader\"", stdout);
    }

    [Fact]
    public void MissingFileReturnsExitCode2()
    {
        var (code, _, stderr) = RunCli(MissingFileArgs);
        Assert.Equal(2, code);
        Assert.Contains("not found", stderr);
    }

    [Fact]
    public void NoWarningsPrintsMessageAndExit0()
    {
        var (code, stdout, _) = RunCli(StdinOnlyArgs, "no warnings here\n");
        Assert.Equal(0, code);
        Assert.Equal("No trimming or AOT warnings", stdout.Trim());
    }

    [Fact]
    public void UsageListsDocumentedCommands()
    {
        var (code, _, stderr) = RunCli(UnknownOptionArgs);
        Assert.Equal(2, code);
        Assert.Contains("trim-aot-report publish.log", stderr);
        Assert.Contains("--format json", stderr);
        Assert.Contains("--baseline base.json", stderr);
    }

    [Theory]
    [InlineData("--format")]
    [InlineData("--baseline")]
    public void MissingOptionValueReturnsExitCode2(string option)
    {
        var (code, _, stderr) = RunCli(new[] { option });
        Assert.Equal(2, code);
        Assert.Contains("trim-aot-report publish.log", stderr);
    }

    [Fact]
    public void InvalidFormatReturnsExitCode2()
    {
        var (code, _, stderr) = RunCli(InvalidFormatArgs);
        Assert.Equal(2, code);
        Assert.Contains("Invalid format", stderr);
    }

    [Fact]
    public void MultipleInputsReturnExitCode2()
    {
        var (code, _, stderr) = RunCli(MultipleInputArgs);
        Assert.Equal(2, code);
        Assert.Contains("Multiple input files", stderr);
    }

    [Fact]
    public void DirectoryInputReturnsExitCode2WithItsOwnMessage()
    {
        string dir = Path.Combine(Path.GetTempPath(), "trim-aot-report-dir", Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        try
        {
            var (code, _, stderr) = RunCli(new[] { dir });
            Assert.Equal(2, code);
            Assert.Contains("directory", stderr);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void NoArgumentsReadsStandardInput()
    {
        string log = "Program.cs(1,1): warning IL2026: App.Loader.Load(): m\n";
        var (code, stdout, _) = RunCli(Array.Empty<string>(), log);
        Assert.Equal(0, code);
        Assert.Contains("App.Loader (1 warning)", stdout);
    }

    [Fact]
    public void MissingBaselineFileReturnsExitCode2()
    {
        string log = "Program.cs(1,1): warning IL2026: App.Loader.Load(): m\n";
        var (code, _, stderr) = RunCli(MissingBaselineArgs, log);
        Assert.Equal(2, code);
        Assert.Contains("not found", stderr);
    }

    [Theory]
    [InlineData("{ not json", "invalid baseline JSON")]
    [InlineData("null", "empty")]
    [InlineData("{}", "missing 'types'")]
    [InlineData("{\"types\":null}", "missing 'types'")]
    [InlineData("{\"types\":[null]}", "missing 'warnings'")]
    [InlineData("{\"types\":[{\"warnings\":null}]}", "missing 'warnings'")]
    public void BadBaselineJsonReturnsExitCode2(string baselineText, string expectedMessage)
    {
        string log = "Program.cs(1,1): warning IL2026: App.Loader.Load(): m\n";
        string tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, baselineText);
        try
        {
            var (code, _, stderr) = RunCli(new[] { "--baseline", tempFile, "-" }, log);
            Assert.Equal(2, code);
            Assert.Contains(expectedMessage, stderr);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void BaselineKeepsDistinctMessagesOnTheSameLine()
    {
        string baselineJson = @"{
            ""total"": 1,
            ""types"": [{
                ""typeName"": ""App.Loader"",
                ""warnings"": [{
                    ""kind"": ""Trimming"",
                    ""code"": ""IL2026"",
                    ""file"": ""Program.cs"",
                    ""line"": 12,
                    ""member"": ""App.Loader.Load()"",
                    ""message"": ""Using member 'A'"",
                    ""occurrences"": 1
                }]
            }],
            ""suggestions"": { ""IL2026"": ""some suggestion"" }
        }";
        string log = @"Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'A'
Program.cs(12,5): warning IL2026: App.Loader.Load(): Using member 'B'
";
        string tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, baselineJson);
        try
        {
            var (code, stdout, _) = RunCli(new[] { "--baseline", tempFile, "-" }, log);
            Assert.Equal(1, code);
            Assert.Contains("Using member 'B'", stdout);
            Assert.DoesNotContain("Using member 'A'", stdout);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void BaselineWithNullWarningEntryIsTolerated()
    {
        string baselineJson = "{\"types\":[{\"warnings\":[null]}]}";
        string log = "Program.cs(1,1): warning IL2026: App.Loader.Load(): m\n";
        string tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, baselineJson);
        try
        {
            var (code, stdout, _) = RunCli(new[] { "--baseline", tempFile, "-" }, log);
            Assert.Equal(1, code);
            Assert.Contains("App.Loader (1 warning)", stdout);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void BaselineWithNewWarningsReturns1AndReportsOnlyNew()
    {
        string baselineJson = @"{
            ""total"": 1,
            ""types"": [{
                ""typeName"": ""App.Loader"",
                ""warnings"": [{
                    ""kind"": ""Trimming"",
                    ""code"": ""IL2026"",
                    ""file"": ""Program.cs"",
                    ""line"": 12,
                    ""member"": ""App.Loader.Load()"",
                    ""message"": ""old"",
                    ""occurrences"": 1
                }]
            }],
            ""suggestions"": { ""IL2026"": ""some suggestion"" }
        }";
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): old\nProgram.cs(13,5): warning IL2026: App.Loader.Load(): new\n";
        string tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, baselineJson);
        try
        {
            var (code, stdout, _) = RunCli(new[] { "--baseline", tempFile, "-" }, log);
            Assert.Equal(1, code);
            Assert.DoesNotContain("Program.cs(12)", stdout);
            Assert.Contains("Program.cs(13)", stdout);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void BaselineWithNoNewWarningsReturns0()
    {
        string baselineJson = @"{
            ""total"": 1,
            ""types"": [{
                ""typeName"": ""App.Loader"",
                ""warnings"": [{
                    ""kind"": ""Trimming"",
                    ""code"": ""IL2026"",
                    ""file"": ""Program.cs"",
                    ""line"": 12,
                    ""member"": ""App.Loader.Load()"",
                    ""message"": ""same"",
                    ""occurrences"": 1
                }]
            }],
            ""suggestions"": { ""IL2026"": ""some suggestion"" }
        }";
        string log = "Program.cs(12,5): warning IL2026: App.Loader.Load(): same\n";
        string tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, baselineJson);
        try
        {
            var (code, stdout, _) = RunCli(new[] { "--baseline", tempFile, "-" }, log);
            Assert.Equal(0, code);
            Assert.Equal("No new trimming or AOT warnings", stdout.Trim());
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void ProcessRunsBuiltExecutable()
    {
        string srcDir = FindSourceDirectory();
        string outputDir = Path.Combine(Path.GetTempPath(), "trim-aot-report-test", Guid.NewGuid().ToString());
        Directory.CreateDirectory(outputDir);
        string projectPath = Path.Combine(srcDir, "src", "Library.csproj");
        using var buildProcess = new Process();
        buildProcess.StartInfo.FileName = "dotnet";
        buildProcess.StartInfo.Arguments = $"build \"{projectPath}\" -c Cli -p:OutputType=Exe -p:UseAppHost=false -o \"{outputDir}\"";
        buildProcess.StartInfo.RedirectStandardOutput = true;
        buildProcess.StartInfo.RedirectStandardError = true;
        buildProcess.StartInfo.UseShellExecute = false;
        if (!buildProcess.Start())
        {
            throw new InvalidOperationException("Failed to start dotnet build.");
        }
        buildProcess.WaitForExit();
        string buildOutput = buildProcess.StandardOutput.ReadToEnd() + buildProcess.StandardError.ReadToEnd();
        if (buildProcess.ExitCode != 0)
        {
            throw new InvalidOperationException($"Build failed: {buildOutput}");
        }
        string dllPath = Path.Combine(outputDir, "Trysac.DotnetTrimAotReport.dll");
        Assert.True(File.Exists(dllPath), "Built DLL not found.");

        string logFile = Path.Combine(Path.GetTempPath(), "sample.log");
        File.WriteAllText(logFile, "Program.cs(1,1): warning IL2026: App.Loader.Load(): test\n");

        using var runProcess = new Process();
        runProcess.StartInfo.FileName = "dotnet";
        runProcess.StartInfo.Arguments = $"\"{dllPath}\" \"{logFile}\"";
        runProcess.StartInfo.RedirectStandardOutput = true;
        runProcess.StartInfo.RedirectStandardError = true;
        runProcess.StartInfo.UseShellExecute = false;
        runProcess.Start();
        runProcess.WaitForExit();
        string stdout = runProcess.StandardOutput.ReadToEnd();
        string stderr = runProcess.StandardError.ReadToEnd();
        Assert.Equal(0, runProcess.ExitCode);
        Assert.Contains("App.Loader (1 warning)", stdout);
        Assert.Empty(stderr);
    }

    private static string FindSourceDirectory()
    {
        var assemblyLocation = typeof(CliTests).Assembly.Location;
        var dir = new DirectoryInfo(Path.GetDirectoryName(assemblyLocation)!);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Library.sln")))
        {
            dir = dir.Parent;
        }
        if (dir == null)
        {
            throw new InvalidOperationException("Could not find repository root.");
        }

        return dir.FullName;
    }
}
