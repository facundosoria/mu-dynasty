// <copyright file="ManifestUnavailableException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Sources;

/// <summary>No source gave a valid manifest.</summary>
public sealed class ManifestUnavailableException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ManifestUnavailableException"/> class.</summary>
    /// <param name="attempts">What happened with each source.</param>
    public ManifestUnavailableException(IReadOnlyList<(Uri Source, ManifestFetchFailure Failure, Exception? Error)> attempts)
        : base(Describe(attempts), attempts?.Select(attempt => attempt.Error).LastOrDefault(error => error is not null))
    {
        ArgumentNullException.ThrowIfNull(attempts);
        this.Attempts = attempts;
    }

    /// <summary>Gets what happened with each source.</summary>
    public IReadOnlyList<(Uri Source, ManifestFetchFailure Failure, Exception? Error)> Attempts { get; }

    private static string Describe(IReadOnlyList<(Uri Source, ManifestFetchFailure Failure, Exception? Error)>? attempts)
    {
        var failures = attempts?.Select(attempt => $"{attempt.Source.Host}: {attempt.Failure}") ?? [];
        return $"No source gave a valid manifest ({string.Join(", ", failures)}).";
    }
}
