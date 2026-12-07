// <copyright file="Sources.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Themes;

using System.IO;
using System.Xml.Linq;
using MuDynasty.Launcher.TestKit;

/// <summary>Reads the source files of the application.</summary>
internal static class Sources
{
    /// <summary>The namespace of XAML keys.</summary>
    internal static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>Gets the folder of the application.</summary>
    internal static string App => Path.Combine(RepositoryPaths.LauncherRoot, "src", "MuDynasty.Launcher.App");

    /// <summary>Lists source files.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The files.</returns>
    internal static IEnumerable<string> Files(string folder, string pattern) =>
        Directory.EnumerateFiles(Path.Combine(App, folder), pattern, SearchOption.AllDirectories);

    /// <summary>Loads an XML source file.</summary>
    /// <param name="path">The path below the application.</param>
    /// <returns>The document.</returns>
    internal static XDocument Load(params string[] path) => XDocument.Load(Path.Combine([App, .. path]));
}
