// <copyright file="UnsafePathException.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Storage;

/// <summary>A file operation would leave the installation, for example through a junction, a symbolic link or a cloud placeholder (OneDrive files on demand).</summary>
public sealed class UnsafePathException : IOException
{
    /// <summary>Initializes a new instance of the <see cref="UnsafePathException"/> class.</summary>
    /// <param name="relativePath">The offending path, relative to the install root.</param>
    /// <param name="problem">What is wrong with it.</param>
    public UnsafePathException(string relativePath, string problem)
        : base($"The path '{relativePath}' {problem}.")
    {
        this.RelativePath = relativePath;
    }

    /// <summary>Gets the offending path, relative to the install root.</summary>
    public string RelativePath { get; }
}
