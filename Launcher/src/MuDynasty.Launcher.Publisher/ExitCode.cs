// <copyright file="ExitCode.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Publisher;

/// <summary>The exit codes of mud-publish.</summary>
internal enum ExitCode
{
    /// <summary>Everything went well.</summary>
    Success = 0,

    /// <summary>The command line or a local setting is wrong.</summary>
    Usage = 1,

    /// <summary>The publication gate refused the version.</summary>
    Rejected = 2,

    /// <summary>The store, the file system or the deployment failed.</summary>
    Store = 3,

    /// <summary>A key, a signature or a verification failed.</summary>
    Signature = 4,
}
