// <copyright file="Program.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

using System.Reflection;
using MuDynasty.Launcher.Publisher.Commands;

/// <summary>The entry point of the publisher.</summary>
internal static class Program
{
    /// <summary>Runs a command. Without arguments it prints the version.</summary>
    /// <param name="args">The command line.</param>
    /// <returns>The exit code.</returns>
    public static int Main(params string[] args)
    {
        if (args.Length == 0)
        {
            var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            Console.WriteLine($"mud-publish {version}");
            Console.WriteLine("Run 'mud-publish --help' for the commands.");
            return (int)ExitCode.Success;
        }

        return CommandLine.Run(PublisherEnvironment.CreateSystem(), args);
    }
}
