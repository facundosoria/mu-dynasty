// <copyright file="LauncherPackageRejectedException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Updates;

/// <summary>A downloaded launcher package, or the feed entry which names it, fails a check.</summary>
public sealed class LauncherPackageRejectedException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="LauncherPackageRejectedException"/> class.</summary>
    public LauncherPackageRejectedException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LauncherPackageRejectedException"/> class.</summary>
    /// <param name="message">What failed.</param>
    public LauncherPackageRejectedException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LauncherPackageRejectedException"/> class.</summary>
    /// <param name="message">What failed.</param>
    /// <param name="innerException">The cause.</param>
    public LauncherPackageRejectedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
