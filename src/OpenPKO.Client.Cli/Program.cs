using System;
using System.IO;
using System.Linq;
using System.Reflection;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.LegacyBridge;
using OpenPKO.Logging;

namespace OpenPKO.Client.Cli;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args is ["--help"] or ["-h"])
        {
            Console.Write(Arguments.Usage);
            Console.WriteLine();
            StepExecutor.WriteStepHelp(Console.Out);

            return ExitCode.Success;
        }

        if (!Arguments.TryParse(args, out var arguments, out var error))
        {
            return ReportBadArguments(error);
        }

        if (!arguments.IsLive && !File.Exists(arguments.ScenarioPath))
        {
            return ReportBadArguments($"no scenario file at '{Path.GetFullPath(arguments.ScenarioPath)}'");
        }

        Log.Writer = new ConsoleLog();

        var packets = new PacketLog();

        using var executor = new StepExecutor(new ServerConnection(packets), packets, arguments.Account,
            arguments.SayInterval, ReadContentFolder());

        return arguments.IsLive
            ? new LiveListener(executor, arguments.LivePort, Console.Out).RunAsync().GetAwaiter().GetResult()
            : ScenarioRunner.Run(File.ReadAllText(arguments.ScenarioPath), executor, Console.Out);
    }

    private static string ReadContentFolder()
    {
        return typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(attribute => attribute.Key == "ContentFolder").Value!;
    }

    private static int ReportBadArguments(string error)
    {
        Console.Error.WriteLine(error);
        Console.Error.WriteLine();
        Console.Error.Write(Arguments.Usage);

        return ExitCode.BadArguments;
    }
}
