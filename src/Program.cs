namespace Trysac.DotnetTrimAotReport;

/// <summary>Entry point for the trim-aot-report CLI.</summary>
public static class Program
{
    /// <summary>Main entry point.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code.</returns>
    public static int Main(string[] args)
    {
        return Cli.Run(args, Console.In, Console.Out, Console.Error);
    }
}
