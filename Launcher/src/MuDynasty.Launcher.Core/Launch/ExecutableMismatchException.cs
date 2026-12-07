// <copyright file="ExecutableMismatchException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Launch;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>An executable differs from the manifest, so nothing is started.</summary>
public sealed class ExecutableMismatchException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ExecutableMismatchException"/> class.</summary>
    /// <param name="path">The executable.</param>
    public ExecutableMismatchException(ManifestPath path)
        : base($"The executable '{path}' does not match the manifest.")
    {
        this.Path = path;
    }

    /// <summary>Gets the executable.</summary>
    public ManifestPath Path { get; }
}
