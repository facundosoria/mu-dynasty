// <copyright file="KeygenCommand.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher.Commands;

using System.CommandLine;
using System.Text.RegularExpressions;
using MuDynasty.Launcher.Publisher.Signing;

/// <summary><c>mud-publish keygen</c>: creates an encrypted Ed25519 key.</summary>
internal static partial class KeygenCommand
{
    /// <summary>The environment variable which may hold the password of a new key, for automation.</summary>
    public const string PasswordVariable = "MUD_KEY_PASSWORD";

    /// <summary>Creates the command.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The command.</returns>
    public static Command Create(PublisherEnvironment environment)
    {
        var output = CommandLine.Required("--out", "The new private key file (*.p8).");
        var keyId = CommandLine.Required("--key-id", "The id of the key, for example pub-stable-2026.");
        var command = new Command("keygen", "Creates an Ed25519 key in an encrypted PKCS#8 file.") { output, keyId };
        return command.WithAction(environment, (result, _) =>
        {
            Run(environment, result.GetRequiredValue(output), result.GetRequiredValue(keyId));
            return Task.CompletedTask;
        });
    }

    /// <summary>Checks a key id.</summary>
    /// <param name="keyId">The id.</param>
    public static void RequireKeyId(string keyId)
    {
        if (!KeyIdPattern().IsMatch(keyId))
        {
            throw PublisherException.Usage($"'{keyId}' is not a key id: 2 to 32 lowercase letters, digits and '-'.");
        }
    }

    private static void Run(PublisherEnvironment environment, string output, string keyId)
    {
        RequireKeyId(keyId);
        var path = environment.Resolve(output);
        var publicPath = Path.ChangeExtension(path, ".pub");
        if (File.Exists(path) || File.Exists(publicPath) || path.Equals(publicPath, StringComparison.OrdinalIgnoreCase))
        {
            throw PublisherException.Usage($"The key file or its .pub file exists already: {path}");
        }

        var password = ReadNewPassword(environment, keyId);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var key = PrivateKeyFile.Create(path, keyId, password, environment.KeyDerivationIterations);
            var publicKey = Convert.ToBase64String(key.PublicKey.Span);
            File.WriteAllText(publicPath, publicKey + "\r\n");
            environment.Console.Out.WriteLine($"Private key: {path}");
            environment.Console.Out.WriteLine($"Public key of {keyId}: {publicKey}");
        }
        finally
        {
            Array.Clear(password);
        }
    }

    private static char[] ReadNewPassword(PublisherEnvironment environment, string keyId)
    {
        if (environment.GetVariable(PasswordVariable) is { Length: > 0 } variable)
        {
            return variable.ToCharArray();
        }

        var first = environment.Console.ReadSecret($"New password of the key '{keyId}'");
        var second = environment.Console.ReadSecret("Repeat the password");
        var equal = first.AsSpan().SequenceEqual(second);
        Array.Clear(second);
        if (!equal)
        {
            Array.Clear(first);
            throw PublisherException.Usage("The two passwords differ.");
        }

        return first;
    }

    [GeneratedRegex(@"^[a-z0-9][a-z0-9-]{1,31}\z")]
    private static partial Regex KeyIdPattern();
}
