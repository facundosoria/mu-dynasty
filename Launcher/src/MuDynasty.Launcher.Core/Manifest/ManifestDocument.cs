// <copyright file="ManifestDocument.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.Core.Manifest;

using System.Text.Json.Serialization;

// The members mirror the properties of the JSON contract, see Launcher/contracts.
#pragma warning disable SA1600

/// <summary>The JSON shape of a manifest payload. Unknown properties are ignored.</summary>
internal static class ManifestDocument
{
    internal sealed class Root
    {
        public required string Version { get; init; }

        public required long Sequence { get; init; }

        public required string PublishedAt { get; init; }

        public required string ExpiresAt { get; init; }

        public required string MinLauncherVersion { get; init; }

        public required Server Server { get; init; }

        public required Client Client { get; init; }

        public required List<string> BaseUrls { get; init; }

        public required List<Pack> Packs { get; init; }

        public required List<File> Files { get; init; }

        public required Integrity Integrity { get; init; }

        public FullPackage? FullPackage { get; init; }

        public Launcher? Launcher { get; init; }
    }

    internal sealed class Server
    {
        public required string Host { get; init; }

        public required int Port { get; init; }
    }

    internal sealed class Client
    {
        public required string Entry { get; init; }

        public required string UserFolderName { get; init; }

        public string? ProtocolVersion { get; init; }
    }

    internal sealed class Pack
    {
        public required string Sha256 { get; init; }

        public required long Size { get; init; }
    }

    internal sealed class File
    {
        public required string Path { get; init; }

        public required long Size { get; init; }

        public required string Sha256 { get; init; }

        public required string Kind { get; init; }

        public required StoredObject Object { get; init; }
    }

    internal sealed class StoredObject
    {
        [JsonPropertyName("pack")]
        public required string Pack { get; init; }

        public required long Offset { get; init; }

        public required long PackedSize { get; init; }

        public required string PackedSha256 { get; init; }

        public required string Encoding { get; init; }
    }

    internal sealed class Integrity
    {
        public required List<string> AllowedExtraFiles { get; init; }

        public required List<string> BlockedExtraPatterns { get; init; }

        public required List<string> QuarantineExtraPatterns { get; init; }

        public required List<Process> ProcessBlocklist { get; init; }

        public required int FullCheckIntervalDays { get; init; }
    }

    internal sealed class Process
    {
        public string? Image { get; init; }

        public string? WindowTitle { get; init; }
    }

    internal sealed class FullPackage
    {
        public required string Url { get; init; }

        public required long Size { get; init; }

        public required string Sha256 { get; init; }
    }

    internal sealed class Launcher
    {
        public required string Version { get; init; }

        public required string Feed { get; init; }

        public required string PackageSha256 { get; init; }
    }
}
