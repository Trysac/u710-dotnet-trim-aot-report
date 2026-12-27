using System.Diagnostics;
using Xunit;

namespace Trysac.DotnetTrimAotReport.Tests;

[Trait("Category", "conformance")]
public class ConformanceTests
{
    [Fact]
    public async Task RealBuildWithTrimAnalyzerProducesIL2026()
    {
        if (!IsDotnetAvailable())
        {
            throw new InvalidOperationException("dotnet SDK not found: the conformance test needs the local SDK.");
        }

        string tempDir = Path.Combine(Path.GetTempPath(), "trim-aot-report-conformance", Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            string targetFramework = $"net{Environment.Version.Major}.0";
            File.WriteAllText(Path.Combine(tempDir, "Test.csproj"), $@"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>{targetFramework}</TargetFramework>
    <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
    <IsTrimmable>true</IsTrimmable>
  </PropertyGroup>
</Project>");
            File.WriteAllText(Path.Combine(tempDir, "Program.cs"), @"
using System.Diagnostics.CodeAnalysis;

public static class TestProgram
{
    [RequiresUnreferencedCode(""Test"")]
    public static void AnnotatedMethod() { }

    public static void Caller() => AnnotatedMethod();

    public static void Main() => Caller();
}
");

            using var buildProcess = new Process();
            buildProcess.StartInfo.FileName = "dotnet";
            buildProcess.StartInfo.Arguments = "build -tl:off -v:m";
            buildProcess.StartInfo.WorkingDirectory = tempDir;
            buildProcess.StartInfo.RedirectStandardOutput = true;
            buildProcess.StartInfo.RedirectStandardError = true;
            buildProcess.StartInfo.UseShellExecute = false;
            buildProcess.Start();
            var stdoutTask = buildProcess.StandardOutput.ReadToEndAsync();
            var stderrTask = buildProcess.StandardError.ReadToEndAsync();
            await buildProcess.WaitForExitAsync();
            string buildStdout = await stdoutTask;
            string buildStderr = await stderrTask;
            string output = buildStdout + buildStderr;

            Assert.True(buildProcess.ExitCode == 0, output);

            var report = TrimReport.Parse(output);
            Assert.True(
                report.Warnings.Any(w => w.Code == "IL2026"),
                "No IL2026 parsed from the fixture build output:\n" + output);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    private static bool IsDotnetAvailable()
    {
        try
        {
            using var process = new Process();
            process.StartInfo.FileName = "dotnet";
            process.StartInfo.Arguments = "--version";
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.UseShellExecute = false;
            process.Start();
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
