// <copyright file="TempFolder.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Composition;

using System.IO;

/// <summary>A folder which stands for the local application data of the player and is removed afterwards.</summary>
internal sealed class TempFolder : IDisposable
{
    /// <summary>Gets the full path.</summary>
    public string Path { get; } = Directory.CreateTempSubdirectory("mud-app-").FullName;

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(this.Path, recursive: true);
}
