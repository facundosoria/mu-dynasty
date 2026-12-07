// <copyright file="ObjectUnavailableException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Transfer;

using MuDynasty.Launcher.Core.Manifest;

/// <summary>Every mirror failed or served wrong bytes for a file.</summary>
public sealed class ObjectUnavailableException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ObjectUnavailableException"/> class.</summary>
    /// <param name="file">The file.</param>
    /// <param name="innerException">The last failure.</param>
    public ObjectUnavailableException(ManifestFile file, Exception? innerException = null)
        : base($"No mirror provided '{file?.Path}'.", innerException)
    {
        ArgumentNullException.ThrowIfNull(file);
        this.File = file;
    }

    /// <summary>Gets the file.</summary>
    public ManifestFile File { get; }
}
