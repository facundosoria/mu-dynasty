// <copyright file="PublisherEnvironment.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

using MuDynasty.Launcher.Core.Configuration;
using MuDynasty.Launcher.Core.Security;
using MuDynasty.Launcher.Publisher.Signing;
using MuDynasty.Launcher.Publisher.Storage;

/// <summary>Everything outside the publisher which a command uses, so that tests can replace it.</summary>
internal sealed record PublisherEnvironment
{
    /// <summary>Gets the console.</summary>
    public required IPublisherConsole Console { get; init; }

    /// <summary>Gets the clock.</summary>
    public required TimeProvider Time { get; init; }

    /// <summary>Gets the runner of external programs.</summary>
    public required IProcessRunner Processes { get; init; }

    /// <summary>Gets the Authenticode verifier, used only while a publisher is pinned.</summary>
    public required IAuthenticodeVerifier Authenticode { get; init; }

    /// <summary>Gets the reader of environment variables.</summary>
    public required Func<string, string?> GetVariable { get; init; }

    /// <summary>Gets the folder which relative paths start from.</summary>
    public required string WorkingDirectory { get; init; }

    /// <summary>Gets the root keys which are used when no roots file exists.</summary>
    public required TrustedKeyRing DefaultRoots { get; init; }

    /// <summary>Gets the PBKDF2 iterations of new private key files.</summary>
    public int KeyDerivationIterations { get; init; } = PrivateKeyFile.DefaultIterations;

    /// <summary>Gets the opener of a site folder.</summary>
    public Func<string, IObjectStore> OpenStore { get; init; } = static folder => new LocalFolderObjectStore(folder);

    /// <summary>Gets the largest manifest envelope which may be published: what launchers accept.</summary>
    public long MaxEnvelopeBytes { get; init; } = new LauncherLimits().MaxEnvelopeBytes;

    /// <summary>The environment of the real program.</summary>
    /// <returns>The environment.</returns>
    public static PublisherEnvironment CreateSystem() => new()
    {
        Console = new SystemPublisherConsole(),
        Time = TimeProvider.System,
        Processes = new SystemProcessRunner(),
        Authenticode = new AuthenticodeVerifier(checkRevocation: true),
        GetVariable = Environment.GetEnvironmentVariable,
        WorkingDirectory = Environment.CurrentDirectory,
        DefaultRoots = TrustedKeyRing.Production,
    };

    /// <summary>A path given on the command line, made absolute.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The full path.</returns>
    public string Resolve(string path) => Path.GetFullPath(path, this.WorkingDirectory);
}
