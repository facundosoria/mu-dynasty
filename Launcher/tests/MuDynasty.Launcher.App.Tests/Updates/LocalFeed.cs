// <copyright file="LocalFeed.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Tests.Updates;

using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using MuDynasty.Launcher.App.Tests.Composition;
using MuDynasty.Launcher.App.Updates;
using Velopack.Locators;
using Velopack.Sources;

/// <summary>
/// A feed folder in the layout of <c>vpk pack</c> and an installation which Velopack believes in, so that the real
/// updater runs without anything being installed.
/// </summary>
internal sealed class LocalFeed : IDisposable
{
    /// <summary>The package id.</summary>
    public const string AppId = "MuDynastyLauncher";

    private readonly TempFolder _folder = new();
    private readonly Dictionary<string, string> _releases = [];

    /// <summary>Initializes a new instance of the <see cref="LocalFeed"/> class.</summary>
    public LocalFeed()
    {
        this.Folder = this.Create("feed");
        this.PackagesFolder = this.Create(Path.Combine("installed", "packages"));
    }

    /// <summary>Gets the folder of the feed.</summary>
    public string Folder { get; }

    /// <summary>Gets the folder of the downloaded packages.</summary>
    public string PackagesFolder { get; }

    /// <summary>A package with the given entries.</summary>
    /// <param name="entries">The names and bytes.</param>
    /// <returns>The package.</returns>
    public static byte[] Package(params (string Name, byte[] Content)[] entries)
    {
        using var bytes = new MemoryStream();
        using (var archive = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var entry = archive.CreateEntry(name).Open();
                entry.Write(content);
            }
        }

        return bytes.ToArray();
    }

    /// <summary>A package with a launcher program which contains a marker.</summary>
    /// <param name="marker">Tells packages apart.</param>
    /// <returns>The package.</returns>
    public static byte[] LauncherPackage(string marker = "new launcher") => Package(
        ("lib/app/" + PackagePublisherCheck.MainExecutable, System.Text.Encoding.UTF8.GetBytes("MZ " + marker)));

    /// <summary>Adds a release to the feed, replacing one of the same version.</summary>
    /// <param name="version">The release version.</param>
    /// <param name="served">The bytes which the feed delivers.</param>
    /// <param name="announced">The bytes whose SHA-256 and size the feed announces; the served ones by default.</param>
    /// <param name="fileName">The announced file name.</param>
    /// <param name="withSha256">Whether the feed gives a SHA-256.</param>
    /// <returns>The path of the served file.</returns>
    public string Publish(string version, byte[] served, byte[]? announced = null, string? fileName = null, bool withSha256 = true)
    {
        var name = fileName ?? $"{AppId}-{version}-full.nupkg";
        var path = Path.Combine(this.Folder, $"{AppId}-{version}-full.nupkg");
        File.WriteAllBytes(path, served);
        var asset = new JsonObject
        {
            ["PackageId"] = AppId,
            ["Version"] = version,
            ["Type"] = "Full",
            ["FileName"] = name,

            // Velopack also knows the older hash; it describes the served bytes, so that only SHA-256 can object.
#pragma warning disable CA5350 // The format of the feed.
            ["SHA1"] = Convert.ToHexString(SHA1.HashData(served)),
#pragma warning restore CA5350
            ["Size"] = served.Length,
        };
        if (withSha256)
        {
            asset["SHA256"] = Convert.ToHexString(SHA256.HashData(announced ?? served));
        }

        this._releases[version] = asset.ToJsonString();
        var assets = this._releases.Values.Select(release => JsonNode.Parse(release)).ToArray();
        var feed = new JsonObject { ["Assets"] = new JsonArray(assets) };
        File.WriteAllText(Path.Combine(this.Folder, $"releases.{VelopackUpdateEngine.Channel}.json"), feed.ToJsonString());
        return path;
    }

    /// <summary>An installation of a version.</summary>
    /// <param name="version">The installed version.</param>
    /// <returns>The locator.</returns>
    public TestVelopackLocator Installation(string version) => new(
        AppId,
        version,
        this.PackagesFolder,
        this.Create(Path.Combine("installed", "current")),
        this.Create("installed"),
        Path.Combine(this._folder.Path, "installed", "Update.exe"),
        VelopackUpdateEngine.Channel);

    /// <summary>The real updater of an installation, on this feed.</summary>
    /// <param name="installedVersion">The installed version.</param>
    /// <param name="wantedVersion">The version of the manifest.</param>
    /// <returns>The updater.</returns>
    public IUpdateEngine Engine(string installedVersion, string wantedVersion) => new VelopackUpdateEngine(
        new SimpleFileSource(new DirectoryInfo(this.Folder)), wantedVersion, this.Installation(installedVersion));

    /// <summary>The package files which were downloaded.</summary>
    /// <returns>Their names.</returns>
    public IReadOnlyList<string> DownloadedFiles()
        => Directory.GetFiles(this.PackagesFolder).Select(path => Path.GetFileName(path))
            .Where(name => name.Contains(".nupkg", StringComparison.OrdinalIgnoreCase)).ToList();

    /// <inheritdoc />
    public void Dispose() => this._folder.Dispose();

    private string Create(string relative) => Directory.CreateDirectory(Path.Combine(this._folder.Path, relative)).FullName;
}
