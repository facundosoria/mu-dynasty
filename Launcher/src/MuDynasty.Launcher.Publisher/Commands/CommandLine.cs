// <copyright file="CommandLine.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;

/// <summary>The command line of mud-publish.</summary>
internal static class CommandLine
{
    /// <summary>Parses and runs a command line.</summary>
    /// <param name="environment">The environment.</param>
    /// <param name="args">The command line.</param>
    /// <returns>The exit code.</returns>
    public static int Run(PublisherEnvironment environment, IReadOnlyList<string> args)
    {
        var root = new RootCommand("Publishes versions of the MU Dynasty client.")
        {
            KeygenCommand.Create(environment),
            KeysCommand.Create(environment),
            PlanCommand.Create(environment),
            PublishCommand.Create(environment),
            VerifyCommand.Create(environment),
            AuditCommand.Create(environment),
            DeployCommand.Create(environment),
        };
        var configuration = new InvocationConfiguration
        {
            Output = environment.Console.Out,
            Error = environment.Console.Error,
        };
        return root.Parse(args).Invoke(configuration);
    }

    /// <summary>Sets what a command does and turns its failures into exit codes.</summary>
    /// <param name="command">The command.</param>
    /// <param name="environment">The environment.</param>
    /// <param name="action">What the command does.</param>
    /// <returns>The same command, ready to be added.</returns>
    public static Command WithAction(
        this Command command,
        PublisherEnvironment environment,
        Func<ParseResult, CancellationToken, Task> action)
    {
        command.SetAction(async (result, cancellationToken) =>
        {
            try
            {
                await action(result, cancellationToken).ConfigureAwait(false);
                return (int)ExitCode.Success;
            }
            catch (PublisherException exception)
            {
                await environment.Console.Error.WriteLineAsync($"error: {exception.Message}").ConfigureAwait(false);
                return (int)exception.Code;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or HttpRequestException)
            {
                await environment.Console.Error.WriteLineAsync($"error: {exception.Message}").ConfigureAwait(false);
                return (int)ExitCode.Store;
            }
        });
        return command;
    }

    /// <summary>A mandatory option.</summary>
    /// <param name="name">The name.</param>
    /// <param name="description">The help text.</param>
    /// <returns>The option.</returns>
    public static Option<string> Required(string name, string description) => new(name) { Description = description, Required = true };

    /// <summary>An optional text option.</summary>
    /// <param name="name">The name of the option.</param>
    /// <param name="description">What it does.</param>
    /// <returns>The new option.</returns>
    public static Option<string?> Optional(string name, string description) => new(name) { Description = description };

    /// <summary>A switch.</summary>
    /// <param name="name">The name of the switch.</param>
    /// <param name="description">What it turns on.</param>
    /// <returns>The new switch.</returns>
    public static Option<bool> Switch(string name, string description) => new(name) { Description = description };
}
